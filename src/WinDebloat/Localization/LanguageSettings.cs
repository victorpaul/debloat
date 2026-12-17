using System.Globalization;
using System.IO;

namespace WinDebloat.Localization;

public sealed record Language(string CultureName, string NativeName);

/// <summary>The language the user chose in the window. Without a choice, the Windows display language is used, or English.</summary>
public sealed class LanguageSettings(string filePath)
{
    public static Language English { get; } = new("en", "English");

    public static IReadOnlyList<Language> Supported { get; } =
        [English, new("uk", "Українська"), new("pl", "Polski"), new("lt", "Lietuvių")];

    public static string DefaultFilePath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WinDebloat", "language.txt");

    public Language Load(CultureInfo windowsLanguage) =>
        Find(SavedCultureName()) ?? Find(windowsLanguage.TwoLetterISOLanguageName) ?? English;

    public void Save(Language language)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        File.WriteAllText(filePath, language.CultureName);
    }

    /// <summary>Makes all new texts use this language.</summary>
    public static void Use(Language language)
    {
        var culture = CultureInfo.GetCultureInfo(language.CultureName);
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    private string? SavedCultureName() => File.Exists(filePath) ? File.ReadAllText(filePath).Trim() : null;

    private static Language? Find(string? cultureName) =>
        Supported.FirstOrDefault(language => string.Equals(language.CultureName, cultureName, StringComparison.OrdinalIgnoreCase));
}
