using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Safety;

public sealed class RestorePointCreator(ICommandRunner runner)
{
    public static string SystemDrive => Path.GetPathRoot(Environment.SystemDirectory)!;

    /// <summary>Windows skips the restore point, with a warning, when one was created in the last 24 hours.</summary>
    public CommandResult Create(string description) =>
        runner.Run(PowerShell.FileName, PowerShell.Arguments($"Checkpoint-Computer -Description {PowerShell.Quote(description)} -RestorePointType MODIFY_SETTINGS"));

    /// <summary>Turns on System Protection for the Windows drive, so restore points can be created.</summary>
    public void EnableSystemProtection()
    {
        var result = runner.Run(PowerShell.FileName, PowerShell.Arguments($"Enable-ComputerRestore -Drive {PowerShell.Quote(SystemDrive)}"));
        if (!result.Succeeded) throw new InvalidOperationException(result.CombinedText);
    }
}
