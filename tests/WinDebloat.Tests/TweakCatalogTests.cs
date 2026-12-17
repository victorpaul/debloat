using WinDebloat.Core.State;
using WinDebloat.Core.Tweaks;
using WinDebloat.Core.Tweaks.Actions;
using WinDebloat.Tests.Fakes;

namespace WinDebloat.Tests;

public class TweakCatalogTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly IReadOnlyList<Tweak> tweaks;

    public TweakCatalogTests()
    {
        var runner = new FakeCommandRunner();
        tweaks = TweakCatalog.Create(new FakeRegistry(), runner, new TweakStateStore(folder.File("state.json")), new AppxPackageInventory(runner));
    }

    public void Dispose() => folder.Dispose();

    [Fact]
    public void Tweak_ids_are_unique()
    {
        Assert.Equal(tweaks.Count, tweaks.Select(tweak => tweak.Id).Distinct().Count());
    }

    [Fact]
    public void Every_group_has_tweaks_and_every_tweak_has_actions()
    {
        Assert.All(Enum.GetValues<TweakGroup>(), group => Assert.Contains(tweaks, tweak => tweak.Group == group));
        Assert.All(tweaks, tweak => Assert.NotEmpty(tweak.Actions));
    }

    [Theory]
    [InlineData("telemetry.inking-typing")]
    [InlineData("telemetry.online-speech")]
    [InlineData("telemetry.app-launch-tracking")]
    [InlineData("telemetry.app-compat")]
    [InlineData("telemetry.edge")]
    [InlineData("telemetry.defender-samples")]
    [InlineData("telemetry.powershell")]
    [InlineData("telemetry.error-reporting")]
    public void Catalog_contains_the_telemetry_tweaks(string tweakId)
    {
        Assert.Contains(tweaks, tweak => tweak.Id == tweakId && tweak.Group == TweakGroup.Telemetry);
    }
}
