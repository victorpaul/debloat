using WinDebloat.Core.Safety;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class RestorePointCreatorTests
{
    private readonly FakeCommandRunner runner = new();

    [Fact]
    public void Create_makes_a_restore_point_with_the_description()
    {
        var result = new RestorePointCreator(runner).Create("Before tweaks");

        Assert.True(result.Succeeded);
        Assert.Contains("Checkpoint-Computer -Description 'Before tweaks'", Assert.Single(runner.Calls));
    }

    [Fact]
    public void Create_returns_the_failure_instead_of_throwing()
    {
        runner.RespondTo("Checkpoint-Computer", new CommandResult(1, "", "The service cannot be started."));

        var result = new RestorePointCreator(runner).Create("Before tweaks");

        Assert.False(result.Succeeded);
        Assert.Contains("The service cannot be started.", result.CombinedText);
    }

    [Fact]
    public void EnableSystemProtection_turns_on_restore_for_the_system_drive()
    {
        new RestorePointCreator(runner).EnableSystemProtection();

        var call = Assert.Single(runner.Calls);
        Assert.Contains($"Enable-ComputerRestore -Drive '{Path.GetPathRoot(Environment.SystemDirectory)}'", call);
    }

    [Fact]
    public void EnableSystemProtection_throws_with_tool_output_on_failure()
    {
        runner.RespondTo("Enable-ComputerRestore", new CommandResult(1, "", "Access is denied."));

        var error = Assert.Throws<InvalidOperationException>(new RestorePointCreator(runner).EnableSystemProtection);
        Assert.Contains("Access is denied", error.Message);
    }
}
