using WinDebloat.Core.Tweaks;

namespace WinDebloat.Tests.Fakes;

public sealed class FakeAction(ActionState state) : ITweakAction
{
    public ActionState State { get; set; } = state;
    public Exception? ErrorOnApply { get; set; }
    public bool CanUndo { get; set; } = true;
    public string Description => "fake action";

    public ActionCheckResult Check() => new(State, "");

    /// <summary>When set, Apply waits until the test sets this gate. Lets a test hold one apply in progress.</summary>
    public ManualResetEventSlim? ApplyGate { get; set; }
    public ManualResetEventSlim ApplyStarted { get; } = new();

    public void Apply()
    {
        ApplyStarted.Set();
        if (ApplyGate is not null && !ApplyGate.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("Test never opened the apply gate.");
        if (ErrorOnApply is not null) throw ErrorOnApply;
        State = ActionState.Applied;
    }

    public void Undo() => State = ActionState.NotApplied;
}
