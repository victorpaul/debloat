using WinDebloat.Core.Tweaks;

namespace WinDebloat.Tests.Fakes;

public sealed class FakeAction(ActionState state) : ITweakAction
{
    public ActionState State { get; set; } = state;
    public Exception? ErrorOnApply { get; set; }
    public bool CanUndo { get; set; } = true;
    public string Description => "fake action";

    public ActionCheckResult Check() => new(State, "");

    public void Apply()
    {
        if (ErrorOnApply is not null) throw ErrorOnApply;
        State = ActionState.Applied;
    }

    public void Undo() => State = ActionState.NotApplied;
}
