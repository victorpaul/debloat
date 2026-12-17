using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;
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
}
