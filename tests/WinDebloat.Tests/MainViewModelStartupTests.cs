using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;
using WinDebloat.Localization;
using WinDebloat.ViewModels;

namespace WinDebloat.Tests;

public class MainViewModelStartupTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly FakeCommandRunner runner = new();
    private readonly MainViewModel viewModel;

    public MainViewModelStartupTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        viewModel = new MainViewModel(
            new TweakManager([], store),
            new AppxPackageInventory(runner),
            new RestorePointCreator(runner),
            new StartupTaskManager(runner, @"C:\App\WinDebloat.exe"),
            new LanguageSettings(folder.File("language.txt")),
            LanguageSettings.English,
            new AlwaysYesDialogs());
    }

    public void Dispose() => folder.Dispose();

    private sealed class AlwaysYesDialogs : IDialogs
    {
        public bool Confirm(string title, string message) => true;
    }

    [Fact]
    public async Task Checking_auto_start_creates_the_task_and_stays_checked()
    {
        viewModel.StartupEnabled = true;

        await viewModel.ApplyStartupSettingCommand.ExecuteAsync(null);

        Assert.Contains(runner.Calls, call => call.StartsWith("schtasks.exe /Create"));
        Assert.True(viewModel.StartupEnabled);
    }

    [Fact]
    public async Task Checking_auto_start_unchecks_it_when_the_task_can_not_be_created()
    {
        runner.RespondTo("/Create", new CommandResult(1, "", "ERROR: Access is denied."));
        runner.RespondTo("/Query", new CommandResult(1, "", "ERROR: The system cannot find the file specified."));
        viewModel.StartupEnabled = true;

        await viewModel.ApplyStartupSettingCommand.ExecuteAsync(null);

        Assert.False(viewModel.StartupEnabled);
        Assert.Contains(viewModel.Log, line => line.Contains("Access is denied"));
    }

    [Fact]
    public async Task Unchecking_auto_start_deletes_the_task()
    {
        runner.RespondTo("/Query", new CommandResult(1, "", "ERROR: The system cannot find the file specified."));
        viewModel.StartupEnabled = false;

        await viewModel.ApplyStartupSettingCommand.ExecuteAsync(null);

        Assert.Contains(runner.Calls, call => call.StartsWith("schtasks.exe /Delete"));
        Assert.False(viewModel.StartupEnabled);
    }
}
