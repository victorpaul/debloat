using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;
using WinDebloat.Localization;
using WinDebloat.ViewModels;

namespace WinDebloat.Tests;

public class MainViewModelTweakToggleTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly FakeCommandRunner runner = new();
    private readonly FakeDialogs dialogs = new();
    private readonly FakeAction settingAction = new(ActionState.NotApplied);
    private readonly FakeAction otherSettingAction = new(ActionState.NotApplied);
    private readonly FakeAction appAction = new(ActionState.NotApplied) { CanUndo = false };
    private readonly MainViewModel viewModel;

    public MainViewModelTweakToggleTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        Tweak[] tweaks =
        [
            new("setting", TweakGroup.Telemetry, "Setting", "", [settingAction]),
            new("other", TweakGroup.Telemetry, "Other setting", "", [otherSettingAction]),
            new("app", TweakGroup.Bloatware, "App", "", [appAction]),
        ];
        viewModel = new MainViewModel(
            new TweakManager(tweaks, store),
            new AppxPackageInventory(runner),
            new RestorePointCreator(runner),
            new StartupTaskManager(runner, @"C:\App\WinDebloat.exe"),
            new LanguageSettings(folder.File("language.txt")),
            LanguageSettings.English,
            dialogs);
    }

    public void Dispose() => folder.Dispose();

    private sealed class FakeDialogs : IDialogs
    {
        public bool Answer { get; set; } = true;
        public int ConfirmCount { get; private set; }

        public bool Confirm(string title, string message)
        {
            ConfirmCount++;
            return Answer;
        }
    }

    private TweakViewModel RowOf(string id) => viewModel.Tweaks.Single(row => row.Tweak.Id == id);

    private async Task<TweakViewModel> CheckedRow(string id)
    {
        await viewModel.RefreshAsync();
        return RowOf(id);
    }

    private int RestorePointCount => runner.Calls.Count(call => call.Contains("Checkpoint-Computer"));

    [Fact]
    public async Task Clicking_a_not_applied_tweak_applies_it()
    {
        var row = await CheckedRow("setting");

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Equal(ActionState.Applied, settingAction.State);
        Assert.Equal(TweakState.Applied, row.State);
        Assert.Equal("Rollback", row.ButtonText);
    }

    [Fact]
    public async Task Clicking_an_applied_tweak_undoes_it()
    {
        settingAction.State = ActionState.Applied;
        var row = await CheckedRow("setting");

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Equal(ActionState.NotApplied, settingAction.State);
        Assert.Equal("Apply", row.ButtonText);
    }

    [Fact]
    public async Task A_restore_point_is_created_only_before_the_first_change()
    {
        await viewModel.RefreshAsync();

        await viewModel.ToggleTweakCommand.ExecuteAsync(RowOf("setting"));
        await viewModel.ToggleTweakCommand.ExecuteAsync(RowOf("other"));

        Assert.Equal(1, RestorePointCount);
    }

    [Fact]
    public async Task App_removal_asks_first_and_does_nothing_when_declined()
    {
        dialogs.Answer = false;
        var row = await CheckedRow("app");

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Equal(1, dialogs.ConfirmCount);
        Assert.Equal(ActionState.NotApplied, appAction.State);
        Assert.Equal("Remove", row.ButtonText);
    }

    [Fact]
    public async Task A_failed_apply_shows_the_error_and_keeps_the_button_clickable()
    {
        settingAction.ErrorOnApply = new InvalidOperationException("Access is denied.");
        var row = await CheckedRow("setting");

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Contains(viewModel.Log, line => line.Contains("Access is denied."));
        Assert.Equal("Apply", row.ButtonText);
        Assert.True(row.CanClick);
    }

    [Fact]
    public async Task When_the_restore_point_fails_and_the_user_cancels_nothing_changes_and_the_next_click_tries_again()
    {
        runner.RespondTo("Checkpoint-Computer", new CommandResult(1, "", "The service cannot be started."));
        dialogs.Answer = false;
        var row = await CheckedRow("setting");

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Equal(ActionState.NotApplied, settingAction.State);
        Assert.Contains(viewModel.Log, line => line.Contains("Cancelled: Setting"));

        await viewModel.ToggleTweakCommand.ExecuteAsync(row);

        Assert.Equal(2, RestorePointCount);
    }

    [Fact]
    public async Task A_second_click_waits_until_the_first_change_is_finished()
    {
        await viewModel.RefreshAsync();
        settingAction.ApplyGate = new ManualResetEventSlim();
        var firstClick = viewModel.ToggleTweakCommand.ExecuteAsync(RowOf("setting"));
        Assert.True(settingAction.ApplyStarted.Wait(TimeSpan.FromSeconds(10)));

        var secondClick = viewModel.ToggleTweakCommand.ExecuteAsync(RowOf("other"));

        Assert.Equal("Applying...", RowOf("other").ButtonText);
        Assert.False(otherSettingAction.ApplyStarted.Wait(TimeSpan.FromMilliseconds(300)));
        settingAction.ApplyGate.Set();
        await Task.WhenAll(firstClick, secondClick);
        Assert.Equal(ActionState.Applied, settingAction.State);
        Assert.Equal(ActionState.Applied, otherSettingAction.State);
    }

    [Fact]
    public async Task Reverted_tweaks_show_a_banner_and_the_first_one_is_selected()
    {
        await viewModel.ToggleTweakCommand.ExecuteAsync(await CheckedRow("setting"));
        settingAction.State = ActionState.NotApplied;

        var revertedCount = await viewModel.CheckForRevertedTweaksAsync();

        Assert.Equal(1, revertedCount);
        Assert.Contains("Setting", viewModel.BannerText);
        Assert.Same(RowOf("setting"), viewModel.SelectedTweak);
    }

    [Fact]
    public async Task No_banner_when_windows_changed_nothing_back()
    {
        await viewModel.ToggleTweakCommand.ExecuteAsync(await CheckedRow("setting"));

        var revertedCount = await viewModel.CheckForRevertedTweaksAsync();

        Assert.Equal(0, revertedCount);
        Assert.Equal("", viewModel.BannerText);
        Assert.Null(viewModel.SelectedTweak);
    }

    private static Language LanguageNamed(string cultureName) => LanguageSettings.Supported.Single(language => language.CultureName == cultureName);

    [Fact]
    public void Choosing_another_language_saves_it_and_asks_to_reload_the_window()
    {
        Language? reloadedIn = null;
        viewModel.LanguageChanged += language => reloadedIn = language;

        viewModel.SelectedLanguage = LanguageNamed("pl");

        Assert.Equal("pl", reloadedIn?.CultureName);
        Assert.Equal("pl", new LanguageSettings(folder.File("language.txt")).Load(System.Globalization.CultureInfo.GetCultureInfo("en-US")).CultureName);
    }

    [Fact]
    public void Choosing_the_current_language_does_nothing()
    {
        var reloads = 0;
        viewModel.LanguageChanged += _ => reloads++;

        viewModel.SelectedLanguage = LanguageNamed("en");

        Assert.Equal(0, reloads);
        Assert.False(File.Exists(folder.File("language.txt")));
    }

    [Fact]
    public async Task The_language_cannot_be_changed_while_a_tweak_is_changing()
    {
        await viewModel.RefreshAsync();
        Assert.True(viewModel.CanChangeLanguage);
        settingAction.ApplyGate = new ManualResetEventSlim();

        var click = viewModel.ToggleTweakCommand.ExecuteAsync(RowOf("setting"));
        Assert.True(settingAction.ApplyStarted.Wait(TimeSpan.FromSeconds(10)));

        Assert.False(viewModel.CanChangeLanguage);
        settingAction.ApplyGate.Set();
        await click;
        Assert.True(viewModel.CanChangeLanguage);
    }
}
