using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class ServiceDisableActionTests : IDisposable
{
    private const string ServiceKey = @"SYSTEM\CurrentControlSet\Services\DiagTrack";
    private readonly TemporaryFolder folder = new();
    private readonly FakeRegistry registry = new();
    private readonly FakeCommandRunner runner = new();
    private readonly ServiceDisableAction action;

    public ServiceDisableActionTests()
    {
        var store = new TweakStateStore(folder.File("state.json"));
        action = new ServiceDisableAction(registry, runner, store, "DiagTrack");
    }

    public void Dispose() => folder.Dispose();

    [Fact]
    public void Check_reports_not_present_when_service_is_missing()
    {
        Assert.Equal(ActionState.NotPresent, action.Check().State);
    }

    [Fact]
    public void Apply_sets_start_to_disabled_and_stops_the_service()
    {
        registry.SetDword(RegistryHive.LocalMachine, ServiceKey, "Start", 2);

        action.Apply();

        Assert.Equal(4, registry.GetDword(RegistryHive.LocalMachine, ServiceKey, "Start"));
        Assert.Contains(runner.Calls, call => call == "sc.exe stop DiagTrack");
        Assert.Equal(ActionState.Applied, action.Check().State);
    }

    [Fact]
    public void Undo_restores_the_original_start_type()
    {
        registry.SetDword(RegistryHive.LocalMachine, ServiceKey, "Start", 2);

        action.Apply();
        action.Undo();

        Assert.Equal(2, registry.GetDword(RegistryHive.LocalMachine, ServiceKey, "Start"));
    }

    [Fact]
    public void Apply_on_missing_service_does_not_create_it()
    {
        action.Apply();

        Assert.False(registry.KeyExists(RegistryHive.LocalMachine, ServiceKey));
    }
}
