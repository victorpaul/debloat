using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WinDebloat;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    /// <summary>A click on the row's button also selects the row, so its description shows on the right.</summary>
    private void TweakRow_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e) => ((ListBoxItem)sender).IsSelected = true;
}
