using System.Windows;

namespace WinDebloat;

public interface IDialogs
{
    bool Confirm(string title, string message);
}

public sealed class MessageBoxDialogs : IDialogs
{
    public bool Confirm(string title, string message) =>
        MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
}
