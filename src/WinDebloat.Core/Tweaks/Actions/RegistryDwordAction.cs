using System.Globalization;
using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

public sealed class RegistryDwordAction(ISystemRegistry registry, TweakStateStore store, RegistryHive hive, string keyPath, string valueName, int desiredValue) : ITweakAction
{
    private const string AbsentMarker = "absent";

    public string Description => $"{HiveName}\\{keyPath}\\{valueName} = {desiredValue}";
    public bool CanUndo => true;

    private string HiveName => hive == RegistryHive.LocalMachine ? "HKLM" : hive == RegistryHive.CurrentUser ? "HKCU" : hive.ToString();
    private string BackupKey => $"registry:{HiveName}\\{keyPath}\\{valueName}";

    public ActionCheckResult Check()
    {
        var current = registry.GetDword(hive, keyPath, valueName);
        return current == desiredValue
            ? new ActionCheckResult(ActionState.Applied, "")
            : new ActionCheckResult(ActionState.NotApplied, $"(current: {current?.ToString(CultureInfo.InvariantCulture) ?? "missing"})");
    }

    public void Apply()
    {
        var current = registry.GetDword(hive, keyPath, valueName);
        store.SaveBackupIfMissing(BackupKey, current?.ToString(CultureInfo.InvariantCulture) ?? AbsentMarker);
        registry.SetDword(hive, keyPath, valueName, desiredValue);
    }

    public void Undo()
    {
        var backup = store.GetBackup(BackupKey) ?? throw new InvalidOperationException("No backup found, value left unchanged.");
        if (backup == AbsentMarker) registry.DeleteValue(hive, keyPath, valueName);
        else registry.SetDword(hive, keyPath, valueName, int.Parse(backup, CultureInfo.InvariantCulture));
        store.RemoveBackup(BackupKey);
    }
}
