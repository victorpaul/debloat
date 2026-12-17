using System.Globalization;
using System.Resources;

namespace WinDebloat.Core.Localization;

/// <summary>Texts in the Windows display language (CurrentUICulture). English is the fallback.</summary>
public sealed class LocalizedTexts(ResourceManager resources)
{
    /// <summary>Tweak names and descriptions.</summary>
    public static LocalizedTexts Tweaks { get; } =
        new(new ResourceManager("WinDebloat.Core.Localization.TweakTexts", typeof(LocalizedTexts).Assembly));

    public ResourceManager Resources { get; } = resources;

    public string Get(string key) => Resources.GetString(key) ?? throw new KeyNotFoundException($"Missing text '{key}'.");

    public string Format(string key, params object[] arguments) => string.Format(CultureInfo.CurrentCulture, Get(key), arguments);
}
