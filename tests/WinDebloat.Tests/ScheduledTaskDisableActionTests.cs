using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class ScheduledTaskDisableActionTests : IDisposable
{
    private const string TaskPath = @"\Microsoft\Windows\Test\Task";
    private readonly TemporaryFolder folder = new();
    private readonly FakeCommandRunner runner = new();
    private readonly ScheduledTaskDisableAction action;

    public ScheduledTaskDisableActionTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        action = new ScheduledTaskDisableAction(runner, store, TaskPath);
    }

    public void Dispose() => folder.Dispose();

    private static string TaskXml(string settingsInner) => $"""
        <?xml version="1.0" encoding="UTF-16"?>
        <Task version="1.6" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
          <Settings>{settingsInner}</Settings>
        </Task>
        """;

    private void TaskIsEnabled() => runner.RespondTo("/Query", new CommandResult(0, TaskXml("<StartWhenAvailable>true</StartWhenAvailable>"), ""));

    private void TaskIsMissing() => runner.RespondTo("/Query", new CommandResult(1, "", "ERROR: The system cannot find the file specified."));

    private void TaskIsDisabled() => runner.RespondTo("/Query", new CommandResult(0, TaskXml("<Enabled>false</Enabled>"), ""));

    [Fact]
    public void Check_reports_not_present_when_query_fails()
    {
        runner.RespondTo("/Query", new CommandResult(1, "", "ERROR: The system cannot find the file specified."));

        Assert.Equal(ActionState.NotPresent, action.Check().State);
    }

    [Fact]
    public void Check_treats_missing_enabled_element_as_enabled()
    {
        TaskIsEnabled();

        Assert.Equal(ActionState.NotApplied, action.Check().State);
    }

    [Fact]
    public void Check_reports_applied_when_task_is_disabled()
    {
        TaskIsDisabled();

        Assert.Equal(ActionState.Applied, action.Check().State);
    }

    [Fact]
    public void Apply_disables_the_task()
    {
        TaskIsEnabled();

        action.Apply();

        Assert.Contains(runner.Calls, call => call == $"schtasks.exe /Change /TN {TaskPath} /Disable");
    }

    [Fact]
    public void Apply_throws_with_tool_output_when_change_fails()
    {
        TaskIsEnabled();
        runner.RespondTo("/Change", new CommandResult(1, "", "ERROR: Access is denied."));

        var error = Assert.Throws<InvalidOperationException>(action.Apply);
        Assert.Contains("Access is denied", error.Message);
    }

    [Fact]
    public void Undo_enables_a_task_that_was_enabled_before()
    {
        TaskIsEnabled();
        action.Apply();

        action.Undo();

        Assert.Contains(runner.Calls, call => call == $"schtasks.exe /Change /TN {TaskPath} /Enable");
    }

    [Fact]
    public void Undo_does_not_enable_a_task_that_was_already_disabled()
    {
        TaskIsDisabled();
        action.Apply();

        action.Undo();

        Assert.DoesNotContain(runner.Calls, call => call.EndsWith("/Enable"));
    }

    [Fact]
    public void Undo_does_nothing_when_the_task_does_not_exist()
    {
        runner.RespondTo("/Query", new CommandResult(1, "", "ERROR: The system cannot find the file specified."));
        action.Apply();

        action.Undo();

        Assert.DoesNotContain(runner.Calls, call => call.Contains("/Change"));
    }

    [Fact]
    public void Undo_of_a_missing_task_forgets_its_backup_so_a_new_task_with_that_name_starts_clean()
    {
        TaskIsEnabled();
        action.Apply();
        TaskIsMissing();
        action.Undo();
        TaskIsDisabled();
        action.Apply();

        action.Undo();

        Assert.DoesNotContain(runner.Calls, call => call.EndsWith("/Enable"));
    }
}
