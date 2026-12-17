using CommunityToolkit.Mvvm.ComponentModel;
using WinDebloat.Core.Tweaks;
using WinDebloat.Localization;

namespace WinDebloat.ViewModels;

public sealed partial class TweakViewModel(Tweak tweak) : ObservableObject
{
    public Tweak Tweak { get; } = tweak;
    public string Name => Tweak.Name;
    public string Description => Tweak.Description;
    public string GroupName => Tweak.Group switch
    {
        TweakGroup.Telemetry => Texts.Ui.Get("GroupTelemetry"),
        TweakGroup.PopupsAndAds => Texts.Ui.Get("GroupPopupsAndAds"),
        TweakGroup.Bloatware => Texts.Ui.Get("GroupBloatware"),
        TweakGroup.Performance => Texts.Ui.Get("GroupPerformance"),
        _ => Tweak.Group.ToString(),
    };
    public string UndoText => Texts.Ui.Get(Tweak.CanUndo ? "Yes" : "No");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StateText), nameof(ButtonText), nameof(CanClick))]
    private TweakState? state;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText), nameof(CanClick))]
    private bool isWorking;

    [ObservableProperty] private string details = Texts.Ui.Get("NotCheckedYet");

    /// <summary>The direction of the running or next click: true applies the tweak, false undoes it.</summary>
    private bool workEnables;

    /// <summary>True when a click applies the tweak, false when it undoes it.</summary>
    public bool ClickEnables => State != TweakState.Applied;

    public string StateText => State switch
    {
        null => "...",
        TweakState.Applied => Texts.Ui.Get("StateApplied"),
        TweakState.PartlyApplied => Texts.Ui.Get("StatePartlyApplied"),
        TweakState.NotApplied => Texts.Ui.Get("StateNotApplied"),
        TweakState.NotPresent => Texts.Ui.Get("StateNotInstalled"),
        TweakState.Error => Texts.Ui.Get("StateError"),
        _ => State.ToString()!,
    };

    public string ButtonText
    {
        get
        {
            if (IsWorking) return Texts.Ui.Get(workEnables ? (Tweak.CanUndo ? "ButtonApplying" : "ButtonRemoving") : "ButtonRollingBack");
            return Texts.Ui.Get(State switch
            {
                null => "ButtonChecking",
                TweakState.NotPresent => "StateNotInstalled",
                TweakState.Applied => "ButtonRollback",
                _ => Tweak.CanUndo ? "ButtonApply" : "ButtonRemove",
            });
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
