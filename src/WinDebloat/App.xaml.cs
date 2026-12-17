using System.Windows;
using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.ViewModels;

namespace WinDebloat;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var viewModel = CreateMainViewModel();
        var startedAtLogon = e.Args.Contains(StartupTaskManager.StartupArgument);

        if (startedAtLogon)
        {
            var revertedCount = await viewModel.CheckForRevertedTweaksAsync();
            if (revertedCount == 0)
            {
                Shutdown();
                return;
            }
        }

        MainWindow = new MainWindow { DataContext = viewModel };
        MainWindow.Show();
        if (!startedAtLogon) await viewModel.RefreshAsync();
    }

    private static MainViewModel CreateMainViewModel()
    {
        var runner = new ProcessCommandRunner();
        var store = new TweakStateStore(TweakStateStore.DefaultFilePath);
        var inventory = new AppxPackageInventory(runner);
        var tweaks = TweakCatalog.Create(new WindowsRegistry(), runner, store, inventory);
        return new MainViewModel(
            new TweakManager(tweaks, store),
            inventory,
            new RestorePointCreator(runner),
            new StartupTaskManager(runner, Environment.ProcessPath!),
            new MessageBoxDialogs());
    }
}
