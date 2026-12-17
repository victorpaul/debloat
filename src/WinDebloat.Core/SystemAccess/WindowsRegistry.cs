using Microsoft.Win32;

namespace WinDebloat.Core.SystemAccess;

public sealed class WindowsRegistry : ISystemRegistry
{
    public int? GetDword(RegistryHive hive, string keyPath, string valueName)
    {
        using var key = OpenBaseKey(hive).OpenSubKey(keyPath);
        if (key is null) return null;
        var value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return value switch
        {
            null => null,
            int dword => dword,
            _ => throw new InvalidOperationException($"{hive}\\{keyPath}\\{valueName} is {key.GetValueKind(valueName)}, expected DWORD. Left unchanged.")
        };
    }

    public void SetDword(RegistryHive hive, string keyPath, string valueName, int value)
    {
        using var key = OpenBaseKey(hive).CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, value, RegistryValueKind.DWord);
    }

    public string? GetString(RegistryHive hive, string keyPath, string valueName)
    {
        using var key = OpenBaseKey(hive).OpenSubKey(keyPath);
        if (key is null) return null;
        var value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return value switch
        {
            null => null,
            string text => text,
            _ => throw new InvalidOperationException($"{hive}\\{keyPath}\\{valueName} is {key.GetValueKind(valueName)}, expected String. Left unchanged.")
        };
    }

    public void SetString(RegistryHive hive, string keyPath, string valueName, string value)
    {
        using var key = OpenBaseKey(hive).CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, value, RegistryValueKind.String);
    }

    public void DeleteValue(RegistryHive hive, string keyPath, string valueName)
    {
        using var key = OpenBaseKey(hive).OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }

    public bool KeyExists(RegistryHive hive, string keyPath)
    {
        using var key = OpenBaseKey(hive).OpenSubKey(keyPath);
        return key is not null;
    }

    private static RegistryKey OpenBaseKey(RegistryHive hive) => RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
}
