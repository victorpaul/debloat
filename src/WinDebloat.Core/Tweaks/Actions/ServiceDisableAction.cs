using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

/// <summary>Sets the service start type to Disabled (4) and stops the service.</summary>
public sealed class ServiceDisableAction : ITweakAction
{
    private const int DisabledStartType = 4;
    private readonly ISystemRegistry registry;
    private readonly ICommandRunner runner;
    private readonly string serviceName;
    private readonly string serviceKeyPath;
    private readonly RegistryDwordAction startTypeAction;

    public ServiceDisableAction(ISystemRegistry registry, ICommandRunner runner, TweakStateStore store, string serviceName)
    {
        this.registry = registry;
        this.runner = runner;
        this.serviceName = serviceName;
        serviceKeyPath = $@"SYSTEM\CurrentControlSet\Services\{serviceName}";
        startTypeAction = new RegistryDwordAction(registry, store, RegistryHive.LocalMachine, serviceKeyPath, "Start", DisabledStartType);
    }

    public string Description => $"Service {serviceName} disabled";
    public bool CanUndo => true;

    public ActionCheckResult Check() =>
        ServiceExists() ? startTypeAction.Check() : new ActionCheckResult(ActionState.NotPresent, "(service not installed)");

    public void Apply()
    {
        if (!ServiceExists()) return;
        startTypeAction.Apply();
        runner.Run("sc.exe", ["stop", serviceName]);
    }

    public void Undo()
    {
        if (!ServiceExists()) return;
        startTypeAction.Undo();
    }

    private bool ServiceExists() => registry.KeyExists(RegistryHive.LocalMachine, serviceKeyPath);
}
