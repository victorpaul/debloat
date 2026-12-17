using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using WinDebloat.Core.Localization;
using WinDebloat.Localization;

namespace WinDebloat.Tests;

public class TranslationTests
{
    public static TheoryData<string, string> TextSetsAndLanguages()
    {
        var data = new TheoryData<string, string>();
        foreach (var textSet in new[] { "tweaks", "ui" })
        foreach (var language in new[] { "uk", "pl", "lt" })
            data.Add(textSet, language);
        return data;
    }

    private static ResourceManager Resources(string textSet) => textSet == "tweaks" ? LocalizedTexts.Tweaks.Resources : Texts.Ui.Resources;

    private static Dictionary<string, string> TextsIn(ResourceManager resources, CultureInfo culture)
    {
        var set = resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)
                  ?? throw new InvalidOperationException($"No texts for '{culture.Name}'.");
        return set.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);
    }

    private static string Placeholders(string text) => string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(match => match.Value).Order());

    [Theory]
    [MemberData(nameof(TextSetsAndLanguages))]
    public void Every_english_text_has_a_translation_with_the_same_placeholders(string textSet, string language)
    {
        var english = TextsIn(Resources(textSet), CultureInfo.InvariantCulture);
        var translated = TextsIn(Resources(textSet), CultureInfo.GetCultureInfo(language));

        Assert.Equal(english.Keys.Order(), translated.Keys.Order());
        Assert.All(english, entry =>
        {
            Assert.False(string.IsNullOrWhiteSpace(translated[entry.Key]), $"Empty text '{entry.Key}'");
            Assert.Equal(Placeholders(entry.Value), Placeholders(translated[entry.Key]));
        });
    }

    [Fact]
    public void A_missing_text_is_an_error_not_an_empty_label()
    {
        Assert.Throws<KeyNotFoundException>(() => Texts.Ui.Get("NoSuchText"));
    }

    [Theory]
    [InlineData("uk-UA", "Застосувати")]
    [InlineData("pl-PL", "Zastosuj")]
    [InlineData("lt-LT", "Taikyti")]
    [InlineData("de-DE", "Apply")]
    public void Texts_follow_the_display_language_and_fall_back_to_english(string culture, string expectedApplyText)
    {
        using var language = new DisplayLanguage(culture);

        Assert.Equal(expectedApplyText, Texts.Ui.Get("ButtonApply"));
    }
}
