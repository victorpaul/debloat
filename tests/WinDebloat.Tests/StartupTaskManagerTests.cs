using WinDebloat.Core.Startup;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class StartupTaskManagerTests
{
    private readonly FakeCommandRunner runner = new();
    private readonly StartupTaskManager manager;

    public StartupTaskManagerTests() => manager = new StartupTaskManager(runner, @"C:\Tools\WinDebloat.exe");

    [Fact]
    public void IsEnabled_is_true_when_task_query_succeeds()
    {
        runner.RespondTo("/Query", new CommandResult(0, "", ""));

        Assert.True(manager.IsEnabled());
    }

    [Fact]
    public void IsEnabled_is_false_when_task_query_fails()
    {
        runner.RespondTo("/Query", new CommandResult(1, "", "not found"));

        Assert.False(manager.IsEnabled());
    }

    [Fact]
    public void Enable_creates_an_elevated_logon_task_with_startup_flag()
    {
        manager.Enable();

        var call = Assert.Single(runner.Calls);
        Assert.Contains("/Create", call);
        Assert.Contains("/SC ONLOGON", call);
        Assert.Contains("/RL HIGHEST", call);
        Assert.Contains("\"C:\\Tools\\WinDebloat.exe\" --startup", call);
    }

    [Fact]
    public void Enable_throws_with_tool_output_on_failure()
    {
        runner.RespondTo("/Create", new CommandResult(1, "", "ERROR: Access is denied."));

        var error = Assert.Throws<InvalidOperationException>(manager.Enable);
        Assert.Contains("Access is denied", error.Message);
    }

    [Fact]
    public void Disable_deletes_the_task()
    {
        manager.Disable();

        Assert.Contains("/Delete /TN WinDebloat /F", Assert.Single(runner.Calls));
    }
}
