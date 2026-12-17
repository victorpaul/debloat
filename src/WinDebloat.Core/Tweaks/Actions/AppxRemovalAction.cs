using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

/// <summary>Removes a Store app for all users and its provisioned copy, so new user profiles don't get it again.</summary>
public sealed class AppxRemovalAction : ITweakAction
{
    /// <summary>Needed for Game Pass, the Store and winget. Never removed.</summary>
    public static readonly IReadOnlySet<string> ProtectedPackages = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Microsoft.GamingApp",
        "Microsoft.GamingServices",
        "Microsoft.XboxIdentityProvider",
        "Microsoft.XboxGamingOverlay",
        "Microsoft.Xbox.TCUI",
        "Microsoft.XboxSpeechToTextOverlay",
        "Microsoft.WindowsStore",
        "Microsoft.StorePurchaseApp",
        "Microsoft.DesktopAppInstaller",
        "Microsoft.SecHealthUI",
    };

    private readonly AppxPackageInventory inventory;
    private readonly ICommandRunner runner;
    private readonly string packageName;

    public AppxRemovalAction(AppxPackageInventory inventory, ICommandRunner runner, string packageName)
    {
        if (ProtectedPackages.Contains(packageName)) throw new ArgumentException($"{packageName} is protected and must not be removed.", nameof(packageName));
        this.inventory = inventory;
        this.runner = runner;
        this.packageName = packageName;
    }

    public string Description => $"App {packageName} removed";
    public bool CanUndo => false;

    public ActionCheckResult Check() => inventory.IsInstalled(packageName)
        ? new ActionCheckResult(ActionState.NotApplied, "(installed)")
        : new ActionCheckResult(ActionState.NotPresent, "(not installed)");

    public void Apply()
    {
        var name = PowerShell.Quote(packageName);
        var script =
            $"Get-AppxPackage -AllUsers -Name {name} | Remove-AppxPackage -AllUsers; " +
            $"Get-AppxProvisionedPackage -Online | Where-Object DisplayName -eq {name} | Remove-AppxProvisionedPackage -Online | Out-Null";
        var result = runner.Run(PowerShell.FileName, PowerShell.Arguments(script));
        if (!result.Succeeded) throw new InvalidOperationException(result.CombinedText);
    }

    public void Undo() => throw new NotSupportedException("Removed apps can't be restored here. Reinstall them from the Microsoft Store.");
}
