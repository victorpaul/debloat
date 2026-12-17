using Microsoft.Win32;

namespace WinDebloat.Core.SystemAccess;

public interface ISystemRegistry
{
    /// <summary>Returns null when the value is missing. Throws when the value exists but is not a DWORD.</summary>
    int? GetDword(RegistryHive hive, string keyPath, string valueName);

    /// <summary>Creates the key when it does not exist.</summary>
    void SetDword(RegistryHive hive, string keyPath, string valueName, int value);

    /// <summary>Returns null when the value is missing. Throws when the value exists but is not a string.</summary>
    string? GetString(RegistryHive hive, string keyPath, string valueName);

    /// <summary>Creates the key when it does not exist.</summary>
    void SetString(RegistryHive hive, string keyPath, string valueName, string value);

    void DeleteValue(RegistryHive hive, string keyPath, string valueName);

    bool KeyExists(RegistryHive hive, string keyPath);
}
