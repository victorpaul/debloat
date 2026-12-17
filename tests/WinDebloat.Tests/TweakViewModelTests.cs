using WinDebloat.Core.Tweaks;
using WinDebloat.Tests.Fakes;
using WinDebloat.ViewModels;

namespace WinDebloat.Tests;

public class TweakViewModelTests
{
    private static TweakViewModel Row(bool canUndo = true) =>
        new(new Tweak("id", TweakGroup.Telemetry, "Name", "Description", [new FakeAction(ActionState.NotApplied) { CanUndo = canUndo }]));

    private static TweakViewModel RowWithState(TweakState state, bool canUndo = true)
    {
        var row = Row(canUndo);
        row.ShowStatus(new TweakStatus(state, ""));
        return row;
    }

    [Theory]
    [InlineData(TweakState.NotApplied, "Apply", true)]
    [InlineData(TweakState.PartlyApplied, "Apply", true)]
    [InlineData(TweakState.Error, "Apply", true)]
    [InlineData(TweakState.Applied, "Rollback", true)]
    [InlineData(TweakState.NotPresent, "Not installed", false)]
    public void Button_follows_the_tweak_state(TweakState state, string expectedText, bool expectedClickable)
    {
        var row = RowWithState(state);

        Assert.Equal(expectedText, row.ButtonText);
        Assert.Equal(expectedClickable, row.CanClick);
    }

    [Fact]
    public void Button_is_not_clickable_before_the_first_check()
    {
        var row = Row();

        Assert.Equal("Checking...", row.ButtonText);
        Assert.False(row.CanClick);
    }

    [Fact]
    public void Button_shows_applying_while_the_tweak_is_applied()
    {
        var row = RowWithState(TweakState.NotApplied);

        row.BeginWork();

        Assert.Equal("Applying...", row.ButtonText);
        Assert.False(row.CanClick);
    }

    [Fact]
    public void Button_shows_rolling_back_while_the_tweak_is_undone()
    {
        var row = RowWithState(TweakState.Applied);

        row.BeginWork();

        Assert.Equal("Rolling back...", row.ButtonText);
        Assert.False(row.CanClick);
    }

    [Fact]
    public void Button_is_clickable_again_after_work_ends()
    {
        var row = RowWithState(TweakState.NotApplied);
        row.BeginWork();
        row.ShowStatus(new TweakStatus(TweakState.Applied, ""));

        row.EndWork();

        Assert.Equal("Rollback", row.ButtonText);
        Assert.True(row.CanClick);
    }

    [Fact]
    public void App_removal_says_remove_and_removing()
    {
        var row = RowWithState(TweakState.NotApplied, canUndo: false);
        Assert.Equal("Remove", row.ButtonText);

        row.BeginWork();

        Assert.Equal("Removing...", row.ButtonText);
    }

    [Fact]
    public void Button_and_group_texts_follow_the_display_language()
    {
        using var language = new DisplayLanguage("pl-PL");

        var row = RowWithState(TweakState.Applied);

        Assert.Equal("Wycofaj", row.ButtonText);
        Assert.Equal("Telemetria", row.GroupName);
    }
}
