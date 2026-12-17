using WinDebloat.Core.State;

namespace WinDebloat.Core.Tweaks;

public sealed class TweakManager(IReadOnlyList<Tweak> tweaks, TweakStateStore store)
{
    public IReadOnlyList<Tweak> Tweaks { get; } = tweaks;

    public IReadOnlyList<ActionOutcome> Apply(Tweak tweak)
    {
        var outcomes = tweak.Apply();
        if (outcomes.All(outcome => outcome.Succeeded)) store.MarkApplied(tweak.Id);
        return outcomes;
    }

    public IReadOnlyList<ActionOutcome> Undo(Tweak tweak)
    {
        var outcomes = tweak.Undo();
        if (outcomes.All(outcome => outcome.Succeeded)) store.MarkUndone(tweak.Id);
        return outcomes;
    }

    public IReadOnlyList<Tweak> FindRevertedTweaks() =>
        Tweaks.Where(tweak => store.AppliedTweakIds.Contains(tweak.Id))
              .Where(tweak => tweak.Check().State is not (TweakState.Applied or TweakState.NotPresent))
              .ToList();
}
