using System.Globalization;
using WinDebloat.Localization;

namespace WinDebloat.Tests;

public class LanguageSettingsTests : IDisposable
{
    private readonly TemporaryFolder folder = new();
    private readonly LanguageSettings settings;

    public LanguageSettingsTests() => settings = new LanguageSettings(folder.File(@"data\language.txt"));

    public void Dispose() => folder.Dispose();

    private static CultureInfo Windows(string name) => CultureInfo.GetCultureInfo(name);

    [Fact]
    public void Each_language_is_written_in_its_own_language()
    {
        Assert.Equal(["English", "Українська", "Polski", "Lietuvių"], LanguageSettings.Supported.Select(language => language.NativeName));
    }

    [Fact]
    public void Without_a_saved_choice_the_windows_language_is_used()
    {
        Assert.Equal("uk", settings.Load(Windows("uk-UA")).CultureName);
    }

    [Fact]
    public void An_unsupported_windows_language_falls_back_to_english()
    {
        Assert.Equal("en", settings.Load(Windows("de-DE")).CultureName);
    }

    [Fact]
    public void A_saved_choice_wins_over_the_windows_language()
    {
        settings.Save(LanguageSettings.Supported.Single(language => language.CultureName == "lt"));

        Assert.Equal("lt", settings.Load(Windows("uk-UA")).CultureName);
    }

    [Fact]
    public void An_unknown_saved_value_is_ignored()
    {
        Directory.CreateDirectory(folder.File("data"));
        File.WriteAllText(folder.File(@"data\language.txt"), "xx");

        Assert.Equal("pl", settings.Load(Windows("pl-PL")).CultureName);
    }
}
