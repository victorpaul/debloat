namespace WinDebloat.Core.Tweaks;

public enum ActionState { Applied, NotApplied, NotPresent, Error }

public sealed record ActionCheckResult(ActionState State, string Details);

public interface ITweakAction
{
    string Description { get; }
    bool CanUndo { get; }
    ActionCheckResult Check();
    void Apply();
    void Undo();
}
