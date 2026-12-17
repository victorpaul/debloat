using CommunityToolkit.Mvvm.ComponentModel;
using WinDebloat.Core.Tweaks;

namespace WinDebloat.ViewModels;

public sealed partial class TweakViewModel(Tweak tweak) : ObservableObject
{
    public Tweak Tweak { get; } = tweak;
    public string Name => Tweak.Name;
    public string Description => Tweak.Description;
    public string GroupName => Tweak.Group switch
    {
        TweakGroup.Telemetry => "Telemetry",
        TweakGroup.PopupsAndAds => "Popups and ads",
        TweakGroup.Bloatware => "Bloatware",
        TweakGroup.Performance => "Performance",
        _ => Tweak.Group.ToString(),
    };
    public string UndoText => Tweak.CanUndo ? "Yes" : "No";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(ButtonText), nameof(CanClick))]
    private TweakState? state;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText), nameof(CanClick))]
    private bool isWorking;

    [ObservableProperty] private string details = "Not checked yet.";

    /// <summary>The direction of the running or next click: true applies the tweak, false undoes it.</summary>
    private bool workEnables;

    /// <summary>True when a click applies the tweak, false when it undoes it.</summary>
    public bool ClickEnables => State != TweakState.Applied;

    public string StateText => State switch
    {
        null => "...",
        TweakState.Applied => "Applied",
        TweakState.PartlyApplied => "Partly applied",
        TweakState.NotApplied => "Not applied",
        TweakState.NotPresent => "Not installed",
        TweakState.Error => "Error",
        _ => State.ToString()!,
    };

    public string ButtonText
    {
        get
        {
            if (IsWorking) return workEnables ? (Tweak.CanUndo ? "Applying..." : "Removing...") : "Rolling back...";
            return State switch
            {
                null => "Checking...",
                TweakState.NotPresent => "Not installed",
                TweakState.Applied => "Rollback",
                _ => Tweak.CanUndo ? "Apply" : "Remove",
            };
        }
    }

    public bool CanClick => !IsWorking && State is not (null or TweakState.NotPresent) && (ClickEnables || Tweak.CanUndo);

    public void BeginWork()
    {
        workEnables = ClickEnables;
        IsWorking = true;
    }

    public void EndWork() => IsWorking = false;

    public void ShowStatus(TweakStatus status)
    {
        State = status.State;
        Details = status.Details;
    }
}
