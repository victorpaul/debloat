using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Localization;

namespace WinDebloat.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly TweakManager tweakManager;
    private readonly AppxPackageInventory appxInventory;
    private readonly RestorePointCreator restorePointCreator;
    private readonly StartupTaskManager startupTaskManager;
    private readonly IDialogs dialogs;
    private readonly LanguageSettings languageSettings;
    private readonly Language activeLanguage;
    /// <summary>Tweak changes and checks run one at a time: the state file and the Store app list are not thread safe.</summary>
    private readonly SemaphoreSlim tweakWorkLock = new(1, 1);
    private bool restorePointHandled;
    private int runningTweakClicks;

    public MainViewModel(TweakManager tweakManager, AppxPackageInventory appxInventory, RestorePointCreator restorePointCreator,
        StartupTaskManager startupTaskManager, LanguageSettings languageSettings, Language activeLanguage, IDialogs dialogs)
    {
        this.tweakManager = tweakManager;
        this.appxInventory = appxInventory;
        this.restorePointCreator = restorePointCreator;
        this.startupTaskManager = startupTaskManager;
        this.dialogs = dialogs;
        this.languageSettings = languageSettings;
        this.activeLanguage = activeLanguage;
        SelectedLanguage = activeLanguage;
        Tweaks = new ObservableCollection<TweakViewModel>(tweakManager.Tweaks.Select(tweak => new TweakViewModel(tweak)));
    }

    public ObservableCollection<TweakViewModel> Tweaks { get; }
    public ObservableCollection<string> Log { get; } = [];
    public IReadOnlyList<Language> Languages => LanguageSettings.Supported;

    /// <summary>Raised after the user chose another language. The window must be built again to show it.</summary>
    public event Action<Language>? LanguageChanged;

    /// <summary>The window is rebuilt for a new language, so nothing may be running at that moment.</summary>
    public bool CanChangeLanguage => !IsBusy && runningTweakClicks == 0;

    public string DataFolder => System.IO.Path.GetDirectoryName(TweakStateStore.DefaultFilePath)!;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(RefreshCommand), nameof(ToggleTweakCommand), nameof(ApplyStartupSettingCommand), nameof(EnableSystemProtectionCommand))]
    [NotifyPropertyChangedFor(nameof(CanChangeLanguage))]
    private bool isBusy;

    [ObservableProperty] private Language selectedLanguage;

    [ObservableProperty] private string statusText = Texts.Ui.Get("StatusReady");
    [ObservableProperty] private string bannerText = "";
    [ObservableProperty] private bool startupEnabled;
    [ObservableProperty] private TweakViewModel? selectedTweak;

    private bool CanRun() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRun))]
    public Task RefreshAsync() => RunBusyAsync(Texts.Ui.Get("StatusCheckingTweaks"), async () =>
    {
        await tweakWorkLock.WaitAsync();
        try { await CheckAllTweaksAsync(); }
        finally { tweakWorkLock.Release(); }
        StartupEnabled = await Task.Run(startupTaskManager.IsEnabled);
        AddLog(Texts.Ui.Format("LogChecked", Tweaks.Count) + " " + AutoStartText());
    });

    /// <summary>Used at logon. Returns how many tweaks Windows changed back.</summary>
    public async Task<int> CheckForRevertedTweaksAsync()
    {
        var reverted = await Task.Run(tweakManager.FindRevertedTweaks);
        if (reverted.Count > 0)
        {
            BannerText = Texts.Ui.Format("Banner", reverted.Count, string.Join(", ", reverted.Select(tweak => tweak.Name)));
            await RefreshAsync();
            SelectedTweak = Tweaks.First(row => reverted.Contains(row.Tweak));
        }
        return reverted.Count;
    }

    /// <summary>Applies or undoes one tweak in place. Clicks on other rows wait for their turn and show it on their button.</summary>
    [RelayCommand(CanExecute = nameof(CanRun), AllowConcurrentExecutions = true)]
    private async Task ToggleTweakAsync(TweakViewModel row)
    {
        if (!row.CanClick) return;
        var enable = row.ClickEnables;
        if (enable && !row.Tweak.CanUndo && !ConfirmRemoval(row)) { AddLog(Texts.Ui.Format("LogCancelled", row.Name)); return; }
        row.BeginWork();
        ChangeRunningTweakClicks(+1);
        await tweakWorkLock.WaitAsync();
        try
        {
            if (enable && !await EnsureRestorePointAsync()) { AddLog(Texts.Ui.Format("LogCancelled", row.Name)); return; }
            await ApplyOrUndoAsync(row, enable);
        }
        catch (Exception error)
        {
            AddLog(Texts.Ui.Format("LogTweakError", row.Name, error.Message));
        }
        finally
        {
            row.EndWork();
            tweakWorkLock.Release();
            ChangeRunningTweakClicks(-1);
        }
    }

    partial void OnSelectedLanguageChanged(Language value)
    {
        if (value == activeLanguage) return;
        languageSettings.Save(value);
        LanguageChanged?.Invoke(value);
    }

    private void ChangeRunningTweakClicks(int change)
    {
        runningTweakClicks += change;
        OnPropertyChanged(nameof(CanChangeLanguage));
    }

    /// <summary>Runs after the checkbox changed StartupEnabled. Afterwards StartupEnabled shows the real task state, so a failed change unchecks or checks the box again.</summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task ApplyStartupSettingAsync() => RunBusyAsync(Texts.Ui.Get("StatusChangingAutoStart"), async () =>
    {
        try
        {
            if (StartupEnabled) await Task.Run(startupTaskManager.Enable);
            else await Task.Run(startupTaskManager.Disable);
        }
        catch (Exception error)
        {
            AddLog(Texts.Ui.Format("LogAutoStartError", error.Message));
        }
        StartupEnabled = await Task.Run(startupTaskManager.IsEnabled);
        AddLog(AutoStartText());
    });

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task EnableSystemProtectionAsync() => RunBusyAsync(Texts.Ui.Get("StatusTurningOnSystemProtection"), async () =>
    {
        try
        {
            await Task.Run(restorePointCreator.EnableSystemProtection);
            AddLog(Texts.Ui.Format("LogSystemProtectionOn", RestorePointCreator.SystemDrive));
        }
        catch (Exception error)
        {
            AddLog(Texts.Ui.Format("LogSystemProtectionError", error.Message));
        }
    });

    private async Task CheckAllTweaksAsync()
    {
        appxInventory.Refresh();
        var statuses = await Task.Run(() => Tweaks.Select(tweak => tweak.Tweak.Check()).ToList());
        for (var index = 0; index < Tweaks.Count; index++) Tweaks[index].ShowStatus(statuses[index]);
        var errors = Tweaks.Where(tweak => tweak.State == TweakState.Error).ToList();
        foreach (var tweak in errors) AddLog(Texts.Ui.Format("LogCheckError", tweak.Name, tweak.Details));
    }

    private async Task ApplyOrUndoAsync(TweakViewModel row, bool enable)
    {
        var outcomes = await Task.Run(() => enable ? tweakManager.Apply(row.Tweak) : tweakManager.Undo(row.Tweak));
        LogOutcomes(enable, row, outcomes);
        if (!row.Tweak.CanUndo) appxInventory.Refresh();
        row.ShowStatus(await Task.Run(row.Tweak.Check));
    }

    private bool ConfirmRemoval(TweakViewModel row) =>
        dialogs.Confirm(Texts.Ui.Get("RemoveAppTitle"), Texts.Ui.Format("RemoveAppQuestion", row.Name));

    private string AutoStartText() => Texts.Ui.Get(StartupEnabled ? "LogAutoStartOn" : "LogAutoStartOff");

    /// <summary>Creates a restore point before the first change of this session. Returns false when the user cancels.</summary>
    private async Task<bool> EnsureRestorePointAsync()
    {
        if (restorePointHandled) return true;
        StatusText = Texts.Ui.Get("StatusCreatingRestorePoint");
        var result = await Task.Run(() => restorePointCreator.Create("WinDebloat before tweaks"));
        StatusText = Texts.Ui.Get("StatusReady");
        if (result.Succeeded)
        {
            AddLog(Texts.Ui.Get("LogRestorePointDone") + (result.CombinedText.Length > 0 ? " " + result.CombinedText : ""));
            restorePointHandled = true;
            return true;
        }
        AddLog(Texts.Ui.Format("LogRestorePointError", result.CombinedText));
        AddLog(Texts.Ui.Get("LogRestorePointTip"));
        restorePointHandled = dialogs.Confirm(Texts.Ui.Get("RestorePointFailedTitle"), Texts.Ui.Format("RestorePointFailedQuestion", result.CombinedText));
        return restorePointHandled;
    }

    private void LogOutcomes(bool applied, TweakViewModel tweak, IReadOnlyList<ActionOutcome> outcomes)
    {
        var failures = outcomes.Where(outcome => !outcome.Succeeded).ToList();
        if (failures.Count == 0) { AddLog(Texts.Ui.Format(applied ? "LogApplyOk" : "LogRollbackOk", tweak.Name)); return; }
        foreach (var failure in failures)
            AddLog(Texts.Ui.Format(applied ? "LogApplyError" : "LogRollbackError", tweak.Name, failure.ActionDescription, failure.Message));
    }

    private async Task RunBusyAsync(string status, Func<Task> operation)
    {
        IsBusy = true;
        StatusText = status;
        try { await operation(); }
        catch (Exception error) { AddLog(Texts.Ui.Format("LogError", error.Message)); }
        finally
        {
            IsBusy = false;
            StatusText = Texts.Ui.Get("StatusReady");
        }
    }

    private void AddLog(string message) => Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
}
