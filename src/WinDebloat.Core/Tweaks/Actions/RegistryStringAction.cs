using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

public sealed class RegistryStringAction(ISystemRegistry registry, TweakStateStore store, RegistryHive hive, string keyPath, string valueName, string desiredValue) : ITweakAction
{
    /// <summary>Starts with a NUL character, so no real saved text can be equal to it.</summary>
    private const string AbsentMarker = "\0absent";

    public string Description => $"{HiveName}\\{keyPath}\\{valueName} = \"{desiredValue}\"";
    public bool CanUndo => true;

    private string HiveName => hive == RegistryHive.LocalMachine ? "HKLM" : hive == RegistryHive.CurrentUser ? "HKCU" : hive.ToString();
    private string BackupKey => $"registry:{HiveName}\\{keyPath}\\{valueName}";

    public ActionCheckResult Check()
    {
        var current = registry.GetString(hive, keyPath, valueName);
        return current == desiredValue
            ? new ActionCheckResult(ActionState.Applied, "")
            : new ActionCheckResult(ActionState.NotApplied, $"(current: {current ?? "missing"})");
    }

    public void Apply()
    {
        store.SaveBackupIfMissing(BackupKey, registry.GetString(hive, keyPath, valueName) ?? AbsentMarker);
        registry.SetString(hive, keyPath, valueName, desiredValue);
    }

    public void Undo()
    {
        var backup = store.GetBackup(BackupKey) ?? throw new InvalidOperationException("No backup found, value left unchanged.");
        if (backup == AbsentMarker) registry.DeleteValue(hive, keyPath, valueName);
        else registry.SetString(hive, keyPath, valueName, backup);
        store.RemoveBackup(BackupKey);
    }
}
