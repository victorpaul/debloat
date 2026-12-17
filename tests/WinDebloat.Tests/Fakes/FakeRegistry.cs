using Microsoft.Win32;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Tests.Fakes;

public sealed class FakeRegistry : ISystemRegistry
{
    private readonly Dictionary<string, int> dwordValues = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> stringValues = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> keys = new(StringComparer.OrdinalIgnoreCase);

    public void AddKey(RegistryHive hive, string keyPath) => keys.Add(KeyId(hive, keyPath));

    public int? GetDword(RegistryHive hive, string keyPath, string valueName) =>
        dwordValues.TryGetValue(ValueId(hive, keyPath, valueName), out var value) ? value : null;

    public void SetDword(RegistryHive hive, string keyPath, string valueName, int value)
    {
        AddKey(hive, keyPath);
        dwordValues[ValueId(hive, keyPath, valueName)] = value;
    }

    public string? GetString(RegistryHive hive, string keyPath, string valueName) =>
        stringValues.GetValueOrDefault(ValueId(hive, keyPath, valueName));

    public void SetString(RegistryHive hive, string keyPath, string valueName, string value)
    {
        AddKey(hive, keyPath);
        stringValues[ValueId(hive, keyPath, valueName)] = value;
    }

    public void DeleteValue(RegistryHive hive, string keyPath, string valueName)
    {
        dwordValues.Remove(ValueId(hive, keyPath, valueName));
        stringValues.Remove(ValueId(hive, keyPath, valueName));
    }

    public bool KeyExists(RegistryHive hive, string keyPath) => keys.Contains(KeyId(hive, keyPath));

    private static string KeyId(RegistryHive hive, string keyPath) => $"{hive}\\{keyPath}";

    private static string ValueId(RegistryHive hive, string keyPath, string valueName) =>
        $"{KeyId(hive, keyPath)}::{valueName}";
}
