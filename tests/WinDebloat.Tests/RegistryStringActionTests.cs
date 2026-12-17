using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class RegistryStringActionTests : IDisposable
{
    private const string KeyPath = @"SYSTEM\Test";
    private readonly TemporaryFolder folder = new();
    private readonly FakeRegistry registry = new();
    private readonly RegistryStringAction action;

    public RegistryStringActionTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        action = new RegistryStringAction(registry, store, RegistryHive.LocalMachine, KeyPath, "Name", "1");
    }

    public void Dispose() => folder.Dispose();

    [Fact]
    public void Apply_sets_the_desired_text()
    {
        Assert.Equal(ActionState.NotApplied, action.Check().State);

        action.Apply();

        Assert.Equal("1", registry.GetString(RegistryHive.LocalMachine, KeyPath, "Name"));
        Assert.Equal(ActionState.Applied, action.Check().State);
    }

    [Fact]
    public void Undo_restores_the_previous_text()
    {
        registry.SetString(RegistryHive.LocalMachine, KeyPath, "Name", "0");

        action.Apply();
        action.Undo();

        Assert.Equal("0", registry.GetString(RegistryHive.LocalMachine, KeyPath, "Name"));
    }

    [Fact]
    public void Undo_deletes_a_value_that_did_not_exist_before()
    {
        action.Apply();
        action.Undo();

        Assert.Null(registry.GetString(RegistryHive.LocalMachine, KeyPath, "Name"));
    }

    [Fact]
    public void Applying_twice_keeps_the_original_backup()
    {
        registry.SetString(RegistryHive.LocalMachine, KeyPath, "Name", "0");

        action.Apply();
        action.Apply();
        action.Undo();

        Assert.Equal("0", registry.GetString(RegistryHive.LocalMachine, KeyPath, "Name"));
    }

    [Fact]
    public void Undo_without_backup_throws()
    {
        Assert.Throws<InvalidOperationException>(action.Undo);
    }
}
