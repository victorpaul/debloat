using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class TweakManagerTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly TweakStateStore store;

    public TweakManagerTests() => store = new TweakStateStore(folder.File("state.json"));

    public void Dispose() => folder.Dispose();

    private static Tweak TweakWith(string id, FakeAction action) => new(id, TweakGroup.Telemetry, id, id, [action]);

    [Fact]
    public void Successful_apply_is_remembered()
    {
        var tweak = TweakWith("a", new FakeAction(ActionState.NotApplied));
        var manager = new TweakManager([tweak], store);

        manager.Apply(tweak);

        Assert.Contains("a", store.AppliedTweakIds);
    }

    [Fact]
    public void Failed_apply_is_not_remembered()
    {
        var tweak = TweakWith("a", new FakeAction(ActionState.NotApplied) { ErrorOnApply = new InvalidOperationException("x") });
        var manager = new TweakManager([tweak], store);

        manager.Apply(tweak);

        Assert.DoesNotContain("a", store.AppliedTweakIds);
    }

    [Fact]
    public void Undo_rolls_back_the_action_and_forgets_the_tweak()
    {
        var action = new FakeAction(ActionState.NotApplied);
        var tweak = TweakWith("a", action);
        var manager = new TweakManager([tweak], store);
        manager.Apply(tweak);

        manager.Undo(tweak);

        Assert.Equal(ActionState.NotApplied, action.State);
        Assert.DoesNotContain("a", store.AppliedTweakIds);
    }

    [Fact]
    public void FindRevertedTweaks_returns_applied_tweaks_that_windows_changed_back()
    {
        var revertedAction = new FakeAction(ActionState.NotApplied);
        var reverted = TweakWith("reverted", revertedAction);
        var kept = TweakWith("kept", new FakeAction(ActionState.NotApplied));
        var neverApplied = TweakWith("never", new FakeAction(ActionState.NotApplied));
        var manager = new TweakManager([reverted, kept, neverApplied], store);
        manager.Apply(reverted);
        manager.Apply(kept);

        revertedAction.State = ActionState.NotApplied;

        Assert.Equal(["reverted"], manager.FindRevertedTweaks().Select(tweak => tweak.Id));
    }
}
