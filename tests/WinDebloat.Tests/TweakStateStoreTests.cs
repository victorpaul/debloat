using WinDebloat.Core.State;

namespace WinDebloat.Tests;

public class TweakStateStoreTests
{
    [Fact]
    public void SaveBackupIfMissing_keeps_the_first_value()
    {
        using var folder = new TemporaryFolder();
        var store = new TweakStateStore(folder.File("state.json"));

        store.SaveBackupIfMissing("key", "original");
        store.SaveBackupIfMissing("key", "second");

        Assert.Equal("original", store.GetBackup("key"));
    }

    [Fact]
    public void Backups_and_applied_tweaks_survive_reload()
    {
        using var folder = new TemporaryFolder();
        var path = folder.File("sub/state.json");
        var store = new TweakStateStore(path);
        store.SaveBackupIfMissing("key", "value");
        store.MarkApplied("tweak.a");

        var reloaded = new TweakStateStore(path);

        Assert.Equal("value", reloaded.GetBackup("key"));
        Assert.Contains("tweak.a", reloaded.AppliedTweakIds);
    }

    [Fact]
    public void RemoveBackup_and_MarkUndone_forget_entries()
    {
        using var folder = new TemporaryFolder();
        var store = new TweakStateStore(folder.File("state.json"));
        store.SaveBackupIfMissing("key", "value");
        store.MarkApplied("tweak.a");

        store.RemoveBackup("key");
        store.MarkUndone("tweak.a");

        var reloaded = new TweakStateStore(folder.File("state.json"));
        Assert.Null(reloaded.GetBackup("key"));
        Assert.Empty(reloaded.AppliedTweakIds);
    }
}
