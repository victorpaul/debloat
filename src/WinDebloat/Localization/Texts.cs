using System.Resources;
using System.Windows.Markup;
using WinDebloat.Core.Localization;

namespace WinDebloat.Localization;

public static class Texts
{
    /// <summary>Texts of the window, buttons, log and dialogs.</summary>
    public static LocalizedTexts Ui { get; } = new(new ResourceManager("WinDebloat.Localization.UiTexts", typeof(Texts).Assembly));
}

/// <summary>XAML: Text="{l:Text CheckAgain}". The language is chosen once at start, so a plain string is enough.</summary>
public sealed class TextExtension(string key) : MarkupExtension
{
    public string Key { get; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => Texts.Ui.Get(Key);
}
