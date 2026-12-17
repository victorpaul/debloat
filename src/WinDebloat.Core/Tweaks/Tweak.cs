namespace WinDebloat.Core.Tweaks;

public enum TweakGroup { Telemetry, PopupsAndAds, Bloatware, Performance }

public enum TweakState { Applied, PartlyApplied, NotApplied, NotPresent, Error }

public sealed record TweakStatus(TweakState State, string Details);

public sealed record ActionOutcome(string ActionDescription, bool Succeeded, string Message);

public sealed class Tweak(string id, TweakGroup group, string name, string description, IReadOnlyList<ITweakAction> actions)
{
    public string Id { get; } = id;
    public TweakGroup Group { get; } = group;
    public string Name { get; } = name;
    public string Description { get; } = description;
    public IReadOnlyList<ITweakAction> Actions { get; } = actions;
    public bool CanUndo => Actions.All(action => action.CanUndo);

    public TweakStatus Check()
    {
        var results = Actions.Select(CheckSafely).ToList();
        var details = string.Join(Environment.NewLine, results.Select((result, index) => $"{Actions[index].Description}: {result.State} {result.Details}".TrimEnd()));
        return new TweakStatus(CombineStates(results.Select(result => result.State).ToList()), details);
    }

    public IReadOnlyList<ActionOutcome> Apply() => Actions.Select(action => RunSafely(action, action.Apply)).ToList();

    public IReadOnlyList<ActionOutcome> Undo() => Actions.Select(action => RunSafely(action, action.Undo)).ToList();

    private static ActionCheckResult CheckSafely(ITweakAction action)
    {
        try { return action.Check(); }
        catch (Exception error) { return new ActionCheckResult(ActionState.Error, error.Message); }
    }

    private static ActionOutcome RunSafely(ITweakAction action, Action operation)
    {
        try
        {
            operation();
            return new ActionOutcome(action.Description, true, "OK");
        }
        catch (Exception error)
        {
            return new ActionOutcome(action.Description, false, error.Message);
        }
    }

    private static TweakState CombineStates(IReadOnlyList<ActionState> states)
    {
        if (states.Contains(ActionState.Error)) return TweakState.Error;
        if (states.All(state => state == ActionState.NotPresent)) return TweakState.NotPresent;
        var relevant = states.Where(state => state != ActionState.NotPresent).ToList();
        if (relevant.All(state => state == ActionState.Applied)) return TweakState.Applied;
        if (relevant.All(state => state == ActionState.NotApplied)) return TweakState.NotApplied;
        return TweakState.PartlyApplied;
    }
}
