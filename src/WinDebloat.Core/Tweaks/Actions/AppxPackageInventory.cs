using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

/// <summary>Installed and provisioned Store app names. Loaded once, because each PowerShell call takes about a second.</summary>
public sealed class AppxPackageInventory(ICommandRunner runner)
{
    private const string ListScript =
        "$names = @(); $names += (Get-AppxPackage -AllUsers).Name; $names += (Get-AppxProvisionedPackage -Online).DisplayName; $names | Sort-Object -Unique";

    private HashSet<string>? packageNames;
    private string? loadError;

    public bool IsInstalled(string packageName)
    {
        if (packageNames is null && loadError is null) Load();
        if (loadError is not null) throw new InvalidOperationException(loadError);
        return packageNames!.Contains(packageName);
    }

    public void Refresh()
    {
        packageNames = null;
        loadError = null;
    }

    private void Load()
    {
        var result = runner.Run(PowerShell.FileName, PowerShell.Arguments(ListScript));
        if (result.Succeeded) packageNames = ParseNames(result.Output);
        else loadError = "Could not list Store apps: " + result.CombinedText;
    }

    private static HashSet<string> ParseNames(string output)
    {
        return output
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
