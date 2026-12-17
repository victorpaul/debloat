using System.Text.Json;

namespace WinDebloat.Core.State;

/// <summary>Original values saved before changes, and the tweaks the user applied. Written to disk on every change.</summary>
public sealed class TweakStateStore
{
    private readonly string filePath;
    private readonly StateFile state;

    public TweakStateStore(string filePath)
    {
        this.filePath = filePath;
        state = File.Exists(filePath)
            ? JsonSerializer.Deserialize<StateFile>(File.ReadAllText(filePath)) ?? new StateFile()
            : new StateFile();
    }

    public static string DefaultFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WinDebloat", "state.json");

    public IReadOnlyCollection<string> AppliedTweakIds => state.AppliedTweakIds;

    public string? GetBackup(string key) => state.Backups.GetValueOrDefault(key);

    public void SaveBackupIfMissing(string key, string value)
    {
        if (state.Backups.TryAdd(key, value)) Save();
    }

    public void RemoveBackup(string key)
    {
        if (state.Backups.Remove(key)) Save();
    }

    public void MarkApplied(string tweakId)
    {
        if (state.AppliedTweakIds.Add(tweakId)) Save();
    }

    public void MarkUndone(string tweakId)
    {
        if (state.AppliedTweakIds.Remove(tweakId)) Save();
    }

    private void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        var temporaryPath = filePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporaryPath, filePath, overwrite: true);
    }

    private sealed class StateFile
    {
        public Dictionary<string, string> Backups { get; set; } = [];
        public HashSet<string> AppliedTweakIds { get; set; } = [];
    }
}
