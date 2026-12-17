using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Startup;

/// <summary>A Task Scheduler task that starts the app elevated at logon, without a UAC prompt.</summary>
public sealed class StartupTaskManager(ICommandRunner runner, string executablePath)
{
    public const string TaskName = "WinDebloat";
    public const string StartupArgument = "--startup";

    public bool IsEnabled() => runner.Run("schtasks.exe", ["/Query", "/TN", TaskName]).Succeeded;

    public void Enable() => RunSchtasks(
        "/Create", "/TN", TaskName,
        "/TR", $"\"{executablePath}\" {StartupArgument}",
        "/SC", "ONLOGON", "/DELAY", "0001:00", "/RL", "HIGHEST", "/F");

    public void Disable() => RunSchtasks("/Delete", "/TN", TaskName, "/F");

    private void RunSchtasks(params string[] arguments)
    {
        var result = runner.Run("schtasks.exe", arguments);
        if (!result.Succeeded) throw new InvalidOperationException(result.CombinedText);
    }
}
