using WinDebloat.Core.Tweaks;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class TweakTests
{
    private static Tweak TweakWith(params ITweakAction[] actions) =>
        new("test.tweak", TweakGroup.Telemetry, "Test", "Test tweak", actions);

    [Theory]
    [InlineData(ActionState.Applied, ActionState.Applied, TweakState.Applied)]
    [InlineData(ActionState.Applied, ActionState.NotPresent, TweakState.Applied)]
    [InlineData(ActionState.NotPresent, ActionState.NotPresent, TweakState.NotPresent)]
    [InlineData(ActionState.NotApplied, ActionState.NotApplied, TweakState.NotApplied)]
    [InlineData(ActionState.NotApplied, ActionState.NotPresent, TweakState.NotApplied)]
    [InlineData(ActionState.Applied, ActionState.NotApplied, TweakState.PartlyApplied)]
    [InlineData(ActionState.Applied, ActionState.Error, TweakState.Error)]
    public void Check_combines_action_states(ActionState first, ActionState second, TweakState expected)
    {
        var tweak = TweakWith(new FakeAction(first), new FakeAction(second));

        Assert.Equal(expected, tweak.Check().State);
    }

    [Fact]
    public void Check_turns_an_action_exception_into_error()
    {
        var tweak = TweakWith(new ThrowingCheckAction());

        var status = tweak.Check();

        Assert.Equal(TweakState.Error, status.State);
        Assert.Contains("boom", status.Details);
    }

    [Fact]
    public void Apply_runs_every_action_even_after_a_failure()
    {
        var failing = new FakeAction(ActionState.NotApplied) { ErrorOnApply = new InvalidOperationException("denied") };
        var working = new FakeAction(ActionState.NotApplied);
        var tweak = TweakWith(failing, working);

        var outcomes = tweak.Apply();

        Assert.Equal(ActionState.Applied, working.State);
        Assert.False(outcomes[0].Succeeded);
        Assert.Contains("denied", outcomes[0].Message);
        Assert.True(outcomes[1].Succeeded);
    }

    [Fact]
    public void CanUndo_is_false_when_any_action_cannot_undo()
    {
        var tweak = TweakWith(new FakeAction(ActionState.NotApplied), new FakeAction(ActionState.NotApplied) { CanUndo = false });

        Assert.False(tweak.CanUndo);
    }

    private sealed class ThrowingCheckAction : ITweakAction
    {
        public string Description => "throws";
        public bool CanUndo => true;
        public ActionCheckResult Check() => throw new InvalidOperationException("boom");
        public void Apply() { }
        public void Undo() { }
    }
}
