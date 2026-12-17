using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class RegistryDwordActionTests : IDisposable
{
    private const string KeyPath = @"SOFTWARE\Test";
    private readonly TemporaryFolder folder = new();
    private readonly FakeRegistry registry = new();
    private readonly TweakStateStore store;
    private readonly RegistryDwordAction action;

    public RegistryDwordActionTests()
    {
        store = new TweakStateStore(folder.File("state.json"));
        action = new RegistryDwordAction(registry, store, RegistryHive.LocalMachine, KeyPath, "Value", 0);
    }

    public void Dispose() => folder.Dispose();

    [Fact]
    public void Check_reports_not_applied_when_value_is_missing()
    {
        Assert.Equal(ActionState.NotApplied, action.Check().State);
    }

    [Fact]
    public void Apply_sets_the_desired_value()
    {
        action.Apply();

        Assert.Equal(0, registry.GetDword(RegistryHive.LocalMachine, KeyPath, "Value"));
        Assert.Equal(ActionState.Applied, action.Check().State);
    }

    [Fact]
    public void Undo_restores_the_previous_value()
    {
        registry.SetDword(RegistryHive.LocalMachine, KeyPath, "Value", 3);

        action.Apply();
        action.Undo();

        Assert.Equal(3, registry.GetDword(RegistryHive.LocalMachine, KeyPath, "Value"));
    }

    [Fact]
    public void Undo_deletes_a_value_that_did_not_exist_before()
    {
        action.Apply();
        action.Undo();

        Assert.Null(registry.GetDword(RegistryHive.LocalMachine, KeyPath, "Value"));
    }

    [Fact]
    public void Applying_twice_keeps_the_original_backup()
    {
        registry.SetDword(RegistryHive.LocalMachine, KeyPath, "Value", 3);

        action.Apply();
        action.Apply();
        action.Undo();

        Assert.Equal(3, registry.GetDword(RegistryHive.LocalMachine, KeyPath, "Value"));
    }

    [Fact]
    public void Undo_without_backup_throws_and_leaves_value()
    {
        registry.SetDword(RegistryHive.LocalMachine, KeyPath, "Value", 0);

        Assert.Throws<InvalidOperationException>(action.Undo);
        Assert.Equal(0, registry.GetDword(RegistryHive.LocalMachine, KeyPath, "Value"));
    }
}
