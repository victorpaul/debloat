using WinDebloat.Core.SystemAccess;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class AppxRemovalActionTests
{
    private readonly FakeCommandRunner runner = new();
    private readonly AppxPackageInventory inventory;

    public AppxRemovalActionTests()
    {
        inventory = new AppxPackageInventory(runner);
        runner.RespondTo("Get-AppxProvisionedPackage -Online).DisplayName", new CommandResult(0, "Clipchamp.Clipchamp\r\nMicrosoft.GamingApp\r\n", ""));
    }

    [Theory]
    [InlineData("Microsoft.GamingApp")]
    [InlineData("Microsoft.GamingServices")]
    [InlineData("Microsoft.WindowsStore")]
    [InlineData("Microsoft.XboxIdentityProvider")]
    [InlineData("Microsoft.DesktopAppInstaller")]
    public void Refuses_to_target_protected_packages(string packageName)
    {
        Assert.Throws<ArgumentException>(() => new AppxRemovalAction(inventory, runner, packageName));
    }

    [Fact]
    public void Check_reports_not_applied_when_package_is_installed()
    {
        var action = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");

        Assert.Equal(ActionState.NotApplied, action.Check().State);
    }

    [Fact]
    public void Check_ignores_the_case_of_the_package_name()
    {
        var action = new AppxRemovalAction(inventory, runner, "clipchamp.clipchamp");

        Assert.Equal(ActionState.NotApplied, action.Check().State);
    }

    [Fact]
    public void Check_reports_not_present_when_package_is_missing()
    {
        var action = new AppxRemovalAction(inventory, runner, "Microsoft.BingNews");

        Assert.Equal(ActionState.NotPresent, action.Check().State);
    }

    [Fact]
    public void Inventory_is_loaded_once_until_refreshed()
    {
        var first = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");
        var second = new AppxRemovalAction(inventory, runner, "Microsoft.BingNews");

        first.Check();
        second.Check();

        Assert.Single(runner.Calls);
    }

    [Fact]
    public void Failed_inventory_load_is_not_retried_until_refresh()
    {
        runner.RespondTo("Get-AppxProvisionedPackage -Online).DisplayName", new CommandResult(1, "", "Access is denied."));
        var action = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");

        Assert.Throws<InvalidOperationException>(action.Check);
        Assert.Throws<InvalidOperationException>(action.Check);
        Assert.Single(runner.Calls);

        inventory.Refresh();
        Assert.Throws<InvalidOperationException>(action.Check);
        Assert.Equal(2, runner.Calls.Count);
    }

    [Fact]
    public void Apply_removes_installed_and_provisioned_package()
    {
        var action = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");

        action.Apply();

        var call = runner.Calls.Last();
        Assert.Contains("Remove-AppxPackage", call);
        Assert.Contains("Remove-AppxProvisionedPackage", call);
        Assert.Contains("'Clipchamp.Clipchamp'", call);
    }

    [Fact]
    public void Apply_throws_when_powershell_fails()
    {
        runner.RespondTo("Remove-AppxPackage", new CommandResult(1, "", "Removal failed"));
        var action = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");

        var error = Assert.Throws<InvalidOperationException>(action.Apply);
        Assert.Contains("Removal failed", error.Message);
    }

    [Fact]
    public void Undo_is_not_supported()
    {
        var action = new AppxRemovalAction(inventory, runner, "Clipchamp.Clipchamp");

        Assert.False(action.CanUndo);
        Assert.Throws<NotSupportedException>(action.Undo);
    }
}
