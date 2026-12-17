using System.Xml.Linq;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

public sealed class ScheduledTaskDisableAction(ICommandRunner runner, TweakStateStore store, string taskPath) : ITweakAction
{
    private const string WasEnabled = "enabled";
    private const string WasDisabled = "disabled";

    public string Description => $"Scheduled task {taskPath} disabled";
    public bool CanUndo => true;

    private string BackupKey => $"task:{taskPath}";

    public ActionCheckResult Check() => QueryEnabled() switch
    {
        null => new ActionCheckResult(ActionState.NotPresent, "(task not found)"),
        true => new ActionCheckResult(ActionState.NotApplied, "(enabled)"),
        false => new ActionCheckResult(ActionState.Applied, ""),
    };

    public void Apply()
    {
        var enabled = QueryEnabled();
        if (enabled is null) return;
        store.SaveBackupIfMissing(BackupKey, enabled.Value ? WasEnabled : WasDisabled);
        ChangeTask("/Disable");
    }

    public void Undo()
    {
        if (QueryEnabled() is null)
        {
            store.RemoveBackup(BackupKey);
            return;
        }
        var backup = store.GetBackup(BackupKey) ?? throw new InvalidOperationException("No backup found, task left unchanged.");
        if (backup == WasEnabled) ChangeTask("/Enable");
        store.RemoveBackup(BackupKey);
    }

    /// <summary>Returns null when the task does not exist. Reads the task XML because its text is not localized.</summary>
    private bool? QueryEnabled()
    {
        var result = runner.Run("schtasks.exe", ["/Query", "/TN", taskPath, "/XML"]);
        if (!result.Succeeded) return null;
        var document = XDocument.Parse(result.Output.Trim());
        var enabledElement = document.Descendants().FirstOrDefault(element => element.Name.LocalName == "Enabled" && element.Parent?.Name.LocalName == "Settings");
        return enabledElement is null || bool.Parse(enabledElement.Value);
    }

    private void ChangeTask(string enableOrDisable)
    {
        var result = runner.Run("schtasks.exe", ["/Change", "/TN", taskPath, enableOrDisable]);
        if (!result.Succeeded) throw new InvalidOperationException(result.CombinedText);
    }
}
