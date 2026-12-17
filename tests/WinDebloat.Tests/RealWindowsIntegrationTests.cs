using System.Xml.Linq;
using Microsoft.Win32;
using WinDebloat.Core.State;
using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;

namespace WinDebloat.Tests;

/// <summary>Runs the real classes against real Windows tools. Needs no admin rights; changes only a test key and a temporary task.</summary>
[Trait("Category", "Integration")]
public class RealWindowsIntegrationTests : IDisposable
{
    private const string TestKeyPath = @"Software\WinDebloatIntegrationTest";
    private readonly TemporaryFolder folder = new();
    private readonly ProcessCommandRunner runner = new();
    private readonly TweakStateStore store;

    public RealWindowsIntegrationTests() => store = new TweakStateStore(folder.File("state.json"));

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(TestKeyPath, throwOnMissingSubKey: false);
        folder.Dispose();
    }

    [Fact]
    public void Registry_action_applies_and_undoes_on_the_real_registry()
    {
        var registry = new WindowsRegistry();
        registry.SetDword(RegistryHive.CurrentUser, TestKeyPath, "Value", 7);
        var action = new RegistryDwordAction(registry, store, RegistryHive.CurrentUser, TestKeyPath, "Value", 0);

        action.Apply();
        Assert.Equal(ActionState.Applied, action.Check().State);
        action.Undo();

        Assert.Equal(7, registry.GetDword(RegistryHive.CurrentUser, TestKeyPath, "Value"));
    }

    [Fact]
    public void Registry_string_action_applies_and_undoes_on_the_real_registry()
    {
        var registry = new WindowsRegistry();
        var action = new RegistryStringAction(registry, store, RegistryHive.CurrentUser, TestKeyPath, "Text", "1");

        action.Apply();
        Assert.Equal("1", registry.GetString(RegistryHive.CurrentUser, TestKeyPath, "Text"));
        action.Undo();

        Assert.Null(registry.GetString(RegistryHive.CurrentUser, TestKeyPath, "Text"));
    }

    [Fact]
    public void Registry_refuses_to_read_a_dword_as_text()
    {
        new WindowsRegistry().SetDword(RegistryHive.CurrentUser, TestKeyPath, "Number", 1);

        Assert.Throws<InvalidOperationException>(() => new WindowsRegistry().GetString(RegistryHive.CurrentUser, TestKeyPath, "Number"));
    }

    [Fact]
    public void Registry_refuses_to_read_a_non_dword_value()
    {
        using (var key = Registry.CurrentUser.CreateSubKey(TestKeyPath)) key.SetValue("Text", "hello");

        Assert.Throws<InvalidOperationException>(() => new WindowsRegistry().GetDword(RegistryHive.CurrentUser, TestKeyPath, "Text"));
    }

    [Fact]
    public void Scheduled_task_check_parses_real_schtasks_output()
    {
        var existing = new ScheduledTaskDisableAction(runner, store, @"\Microsoft\Windows\Customer Experience Improvement Program\Consolidator");
        var missing = new ScheduledTaskDisableAction(runner, store, @"\WinDebloat\DoesNotExist");

        Assert.Contains(existing.Check().State, new[] { ActionState.Applied, ActionState.NotApplied });
        Assert.Equal(ActionState.NotPresent, missing.Check().State);
    }

    [Fact]
    public void Power_plan_check_parses_real_powercfg_output()
    {
        var state = new UltimatePowerPlanAction(runner, store).Check().State;

        Assert.Contains(state, new[] { ActionState.Applied, ActionState.NotApplied });
    }

    [Fact]
    public void Startup_task_command_quoting_survives_schtasks()
    {
        const string taskName = "WinDebloatQuotingTest";
        const string executable = @"C:\Program Files\Win Debloat\WinDebloat.exe";
        try
        {
            // A one-time task: logon tasks need admin, and /TR quoting is the same for both.
            var create = runner.Run("schtasks.exe", ["/Create", "/TN", taskName, "/TR", $"\"{executable}\" --startup", "/SC", "ONCE", "/ST", "23:59", "/F"]);
            Assert.True(create.Succeeded, create.CombinedText);

            var xml = XDocument.Parse(runner.Run("schtasks.exe", ["/Query", "/TN", taskName, "/XML"]).Output.Trim());
            var exec = xml.Descendants().Single(element => element.Name.LocalName == "Exec");
            Assert.Equal(executable, exec.Elements().Single(element => element.Name.LocalName == "Command").Value.Trim('"'));
            Assert.Equal("--startup", exec.Elements().Single(element => element.Name.LocalName == "Arguments").Value);
        }
        finally
        {
            runner.Run("schtasks.exe", ["/Delete", "/TN", taskName, "/F"]);
        }
    }
}
