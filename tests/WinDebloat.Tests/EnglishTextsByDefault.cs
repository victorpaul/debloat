using System.Globalization;
using System.Runtime.CompilerServices;

namespace WinDebloat.Tests;

/// <summary>Tests check English texts, so they must not depend on the display language of the PC that runs them.</summary>
internal static class EnglishTextsByDefault
{
    [ModuleInitializer]
    internal static void UseEnglish()
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
    }
}

/// <summary>Switches the display language for one test and switches it back afterwards.</summary>
internal sealed class DisplayLanguage : IDisposable
{
    private readonly CultureInfo previous = CultureInfo.CurrentUICulture;

    public DisplayLanguage(string cultureName) => CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);

    public void Dispose() => CultureInfo.CurrentUICulture = previous;
}
