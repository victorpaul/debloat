using System.Text.RegularExpressions;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;

namespace WinDebloat.Core.Tweaks.Actions;

/// <summary>Creates a copy of the hidden Ultimate Performance plan and makes it active.</summary>
public sealed partial class UltimatePowerPlanAction(ICommandRunner runner, TweakStateStore store) : ITweakAction
{
    private const string UltimateTemplateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
    private const string PreviousPlanKey = "powerplan:previous";
    private const string CreatedPlanKey = "powerplan:created";

    public string Description => "Ultimate Performance power plan active";
    public bool CanUndo => true;

    public ActionCheckResult Check()
    {
        var active = ActivePlanGuid();
        var created = store.GetBackup(CreatedPlanKey);
        return active == created || active == UltimateTemplateGuid
            ? new ActionCheckResult(ActionState.Applied, "")
            : new ActionCheckResult(ActionState.NotApplied, $"(active plan: {active})");
    }

    public void Apply()
    {
        store.SaveBackupIfMissing(PreviousPlanKey, ActivePlanGuid());
        var created = store.GetBackup(CreatedPlanKey) ?? CreateUltimatePlan();
        RunPowerCfg("/setactive", created);
    }

    public void Undo()
    {
        var previous = store.GetBackup(PreviousPlanKey) ?? throw new InvalidOperationException("No backup found, power plan left unchanged.");
        RunPowerCfg("/setactive", previous);
        var created = store.GetBackup(CreatedPlanKey);
        if (created is not null) RunPowerCfg("/delete", created);
        store.RemoveBackup(CreatedPlanKey);
        store.RemoveBackup(PreviousPlanKey);
    }

    private string CreateUltimatePlan()
    {
        var created = ParseGuid(RunPowerCfg("-duplicatescheme", UltimateTemplateGuid));
        store.SaveBackupIfMissing(CreatedPlanKey, created);
        return created;
    }

    private string ActivePlanGuid() => ParseGuid(RunPowerCfg("/getactivescheme"));

    private string RunPowerCfg(params string[] arguments)
    {
        var result = runner.Run("powercfg.exe", arguments);
        if (!result.Succeeded) throw new InvalidOperationException(result.CombinedText);
        return result.Output;
    }

    private static string ParseGuid(string output)
    {
        var match = GuidPattern().Match(output);
        if (!match.Success) throw new InvalidOperationException($"No plan GUID in powercfg output: {output.Trim()}");
        return match.Value.ToLowerInvariant();
    }

    [GeneratedRegex("[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();
}
