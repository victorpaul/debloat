using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class UltimatePowerPlanActionTests : IDisposable
{
    private const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
    private const string CreatedGuid = "11111111-2222-3333-4444-555555555555";
    private readonly TemporaryFolder folder = new();
    private readonly FakeCommandRunner runner = new();
    private readonly UltimatePowerPlanAction action;

    public UltimatePowerPlanActionTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        action = new UltimatePowerPlanAction(runner, store);
        ActivePlanIs(BalancedGuid, "Balanced");
        runner.RespondTo("-duplicatescheme", new CommandResult(0, $"Power Scheme GUID: {CreatedGuid}  (Ultimate Performance)", ""));
    }

    public void Dispose() => folder.Dispose();

    private void ActivePlanIs(string guid, string name) =>
        runner.RespondTo("/getactivescheme", new CommandResult(0, $"Power Scheme GUID: {guid}  ({name})", ""));

    [Fact]
    public void Check_reports_not_applied_for_balanced_plan()
    {
        Assert.Equal(ActionState.NotApplied, action.Check().State);
    }

    [Fact]
    public void Apply_creates_and_activates_the_ultimate_plan()
    {
        action.Apply();
        ActivePlanIs(CreatedGuid, "Ultimate Performance");

        Assert.Contains(runner.Calls, call => call == $"powercfg.exe /setactive {CreatedGuid}");
        Assert.Equal(ActionState.Applied, action.Check().State);
    }

    [Fact]
    public void Undo_reactivates_previous_plan_and_deletes_created_plan()
    {
        action.Apply();

        action.Undo();

        Assert.Contains(runner.Calls, call => call == $"powercfg.exe /setactive {BalancedGuid}");
        Assert.Contains(runner.Calls, call => call == $"powercfg.exe /delete {CreatedGuid}");
    }

    [Fact]
    public void Applying_twice_creates_the_plan_once()
    {
        action.Apply();
        action.Apply();

        Assert.Single(runner.Calls, call => call.Contains("-duplicatescheme"));
    }
}
