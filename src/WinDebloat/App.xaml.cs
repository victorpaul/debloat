using System.Windows;
using WinDebloat.Core.Safety;
using WinDebloat.Core.Startup;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using System.Globalization;
using WinDebloat.Localization;
using WinDebloat.ViewModels;

namespace WinDebloat;

public partial class App : Application
{
    private readonly LanguageSettings languageSettings = new(LanguageSettings.DefaultFilePath);

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var language = languageSettings.Load(CultureInfo.CurrentUICulture);
        LanguageSettings.Use(language);
        var viewModel = CreateMainViewModel(language);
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

        MainWindow = CreateMainWindow(viewModel);
        MainWindow.Show();
        if (!startedAtLogon) await viewModel.RefreshAsync();
    }

    private MainWindow CreateMainWindow(MainViewModel viewModel)
    {
        // Deferred: the change comes from the old window's language list, which must finish its own event first.
        viewModel.LanguageChanged += language => Dispatcher.InvokeAsync(() => ReloadInLanguageAsync(language));
        return new MainWindow { DataContext = viewModel };
    }

    /// <summary>Texts are read when the window is built, so a new language needs a new window. It opens where the old one was.</summary>
    private async Task ReloadInLanguageAsync(Language language)
    {
        LanguageSettings.Use(language);
        var oldWindow = MainWindow;
        var viewModel = CreateMainViewModel(language);
        var newWindow = CreateMainWindow(viewModel);
        newWindow.WindowStartupLocation = WindowStartupLocation.Manual;
        newWindow.Left = oldWindow.Left;
        newWindow.Top = oldWindow.Top;
        newWindow.Width = oldWindow.Width;
        newWindow.Height = oldWindow.Height;
        newWindow.WindowState = oldWindow.WindowState;
        MainWindow = newWindow;
        newWindow.Show();
        oldWindow.Close();
        await viewModel.RefreshAsync();
    }

    private MainViewModel CreateMainViewModel(Language language)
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
            languageSettings,
            language,
            new MessageBoxDialogs());
    }
}
