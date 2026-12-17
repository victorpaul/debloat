using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;

namespace WinDebloat.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly TweakManager tweakManager;
    private readonly AppxPackageInventory appxInventory;
    private readonly RestorePointCreator restorePointCreator;
    private readonly StartupTaskManager startupTaskManager;
    private readonly IDialogs dialogs;
    /// <summary>Tweak changes and checks run one at a time: the state file and the Store app list are not thread safe.</summary>
    private readonly SemaphoreSlim tweakWorkLock = new(1, 1);
    private bool restorePointHandled;

    public MainViewModel(TweakManager tweakManager, AppxPackageInventory appxInventory, RestorePointCreator restorePointCreator,
        StartupTaskManager startupTaskManager, IDialogs dialogs)
    {
        this.tweakManager = tweakManager;
        this.appxInventory = appxInventory;
        this.restorePointCreator = restorePointCreator;
        this.startupTaskManager = startupTaskManager;
        this.dialogs = dialogs;
        Tweaks = new ObservableCollection<TweakViewModel>(tweakManager.Tweaks.Select(tweak => new TweakViewModel(tweak)));
    }

    public ObservableCollection<TweakViewModel> Tweaks { get; }
    public ObservableCollection<string> Log { get; } = [];
    public string DataFolder => System.IO.Path.GetDirectoryName(TweakStateStore.DefaultFilePath)!;

    [ObservableProperty] [NotifyCanExecuteChangedFor(nameof(RefreshCommand), nameof(ToggleTweakCommand), nameof(ApplyStartupSettingCommand), nameof(EnableSystemProtectionCommand))]
    private bool isBusy;

    [ObservableProperty] private string statusText = "Ready";
    [ObservableProperty] private string bannerText = "";
    [ObservableProperty] private bool startupEnabled;
    [ObservableProperty] private TweakViewModel? selectedTweak;

    private bool CanRun() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanRun))]
    public Task RefreshAsync() => RunBusyAsync("Checking tweaks...", async () =>
    {
        await tweakWorkLock.WaitAsync();
        try { await CheckAllTweaksAsync(); }
        finally { tweakWorkLock.Release(); }
        StartupEnabled = await Task.Run(startupTaskManager.IsEnabled);
        AddLog($"Checked {Tweaks.Count} tweaks. Auto start is {(StartupEnabled ? "on" : "off")}.");
    });

    /// <summary>Used at logon. Returns how many tweaks Windows changed back.</summary>
    public async Task<int> CheckForRevertedTweaksAsync()
    {
        var reverted = await Task.Run(tweakManager.FindRevertedTweaks);
        if (reverted.Count > 0)
        {
            BannerText = $"Windows changed back {reverted.Count} tweak(s): {string.Join(", ", reverted.Select(tweak => tweak.Name))}. Click 'Apply' on them to apply them again.";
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
        if (enable && !row.Tweak.CanUndo && !ConfirmRemoval(row)) { AddLog($"Cancelled: {row.Name}"); return; }
        row.BeginWork();
        await tweakWorkLock.WaitAsync();
        try
        {
            if (enable && !await EnsureRestorePointAsync()) { AddLog($"Cancelled: {row.Name}"); return; }
            await ApplyOrUndoAsync(row, enable);
        }
        catch (Exception error)
        {
            AddLog($"ERROR '{row.Name}': {error.Message}");
        }
        finally
        {
            row.EndWork();
            tweakWorkLock.Release();
        }
    }

    /// <summary>Runs after the checkbox changed StartupEnabled. Afterwards StartupEnabled shows the real task state, so a failed change unchecks or checks the box again.</summary>
    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task ApplyStartupSettingAsync() => RunBusyAsync("Changing auto start...", async () =>
    {
        try
        {
            if (StartupEnabled) await Task.Run(startupTaskManager.Enable);
            else await Task.Run(startupTaskManager.Disable);
        }
        catch (Exception error)
        {
            AddLog($"ERROR auto start: {error.Message}");
        }
        StartupEnabled = await Task.Run(startupTaskManager.IsEnabled);
        AddLog($"Auto start is {(StartupEnabled ? "on" : "off")}.");
    });

    [RelayCommand(CanExecute = nameof(CanRun))]
    private Task EnableSystemProtectionAsync() => RunBusyAsync("Turning on System Protection...", async () =>
    {
        try
        {
            await Task.Run(restorePointCreator.EnableSystemProtection);
            AddLog($"System Protection is on for {RestorePointCreator.SystemDrive}");
        }
        catch (Exception error)
        {
            AddLog($"ERROR System Protection: {error.Message}");
        }
    });

    private async Task CheckAllTweaksAsync()
    {
        appxInventory.Refresh();
        var statuses = await Task.Run(() => Tweaks.Select(tweak => tweak.Tweak.Check()).ToList());
        for (var index = 0; index < Tweaks.Count; index++) Tweaks[index].ShowStatus(statuses[index]);
        var errors = Tweaks.Where(tweak => tweak.State == TweakState.Error).ToList();
        foreach (var tweak in errors) AddLog($"ERROR checking '{tweak.Name}': {tweak.Details}");
    }

    private async Task ApplyOrUndoAsync(TweakViewModel row, bool enable)
    {
        var outcomes = await Task.Run(() => enable ? tweakManager.Apply(row.Tweak) : tweakManager.Undo(row.Tweak));
        LogOutcomes(enable ? "Apply" : "Rollback", row, outcomes);
        if (!row.Tweak.CanUndo) appxInventory.Refresh();
        row.ShowStatus(await Task.Run(row.Tweak.Check));
    }

    private bool ConfirmRemoval(TweakViewModel row) => dialogs.Confirm("Remove app",
        $"'{row.Name}' will be removed. This can't be undone here; you can reinstall it from the Microsoft Store.\n\nContinue?");

    /// <summary>Creates a restore point before the first change of this session. Returns false when the user cancels.</summary>
    private async Task<bool> EnsureRestorePointAsync()
    {
        if (restorePointHandled) return true;
        StatusText = "Creating a restore point...";
        var result = await Task.Run(() => restorePointCreator.Create("WinDebloat before tweaks"));
        StatusText = "Ready";
        if (result.Succeeded)
        {
            AddLog("Restore point step finished." + (result.CombinedText.Length > 0 ? " " + result.CombinedText : ""));
            restorePointHandled = true;
            return true;
        }
        AddLog($"ERROR restore point: {result.CombinedText}");
        AddLog("Tip: Settings tab > 'Turn on System Protection' lets Windows create restore points.");
        restorePointHandled = dialogs.Confirm("Restore point failed", $"Windows could not create a restore point:\n\n{result.CombinedText}\n\nChange settings anyway?");
        return restorePointHandled;
    }

    private void LogOutcomes(string verb, TweakViewModel tweak, IReadOnlyList<ActionOutcome> outcomes)
    {
        var failures = outcomes.Where(outcome => !outcome.Succeeded).ToList();
        if (failures.Count == 0) { AddLog($"{verb} OK: {tweak.Name}"); return; }
        foreach (var failure in failures) AddLog($"ERROR {verb} '{tweak.Name}' - {failure.ActionDescription}: {failure.Message}");
    }

    private async Task RunBusyAsync(string status, Func<Task> operation)
    {
        IsBusy = true;
        StatusText = status;
        try { await operation(); }
        catch (Exception error) { AddLog($"ERROR: {error.Message}"); }
        finally
        {
            IsBusy = false;
            StatusText = "Ready";
        }
    }

    private void AddLog(string message) => Log.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
}
