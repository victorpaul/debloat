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

    [Fact]
    public void Catalog_contains_exactly_these_telemetry_tweaks()
    {
        string[] expected =
        [
            "telemetry.policy", "telemetry.services", "telemetry.tasks", "telemetry.advertising-id",
            "telemetry.activity-history", "telemetry.tailored-experiences", "telemetry.recall", "telemetry.inking-typing",
            "telemetry.online-speech", "telemetry.app-launch-tracking", "telemetry.app-compat", "telemetry.edge",
            "telemetry.defender-samples", "telemetry.powershell", "telemetry.error-reporting",
        ];

        var actual = tweaks.Where(tweak => tweak.Group == TweakGroup.Telemetry).Select(tweak => tweak.Id);

        Assert.Equal(expected.Order(), actual.Order());
    }

    [Fact]
    public void Tweak_names_and_descriptions_follow_the_display_language()
    {
        var englishName = tweaks.Single(tweak => tweak.Id == "telemetry.policy").Name;
        using var language = new DisplayLanguage("uk-UA");
        var runner = new FakeCommandRunner();

        var ukrainian = TweakCatalog.Create(new FakeRegistry(), runner, new TweakStateStore(folder.File("uk.json")), new AppxPackageInventory(runner));

        Assert.NotEqual(englishName, ukrainian.Single(tweak => tweak.Id == "telemetry.policy").Name);
        Assert.Contains("Clipchamp.Clipchamp", ukrainian.Single(tweak => tweak.Id == "bloat.Clipchamp.Clipchamp").Description);
    }
}
