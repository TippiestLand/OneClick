using System.Windows;
using System.Windows.Controls;
using OneClick.ViewModels;

namespace OneClick.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    private void SetClicks_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && int.TryParse(tag, out var value) &&
            DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.MaxClicks = value;
        }
    }

    private void SetSeconds_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string tag } && int.TryParse(tag, out var value) &&
            DataContext is MainViewModel viewModel)
        {
            viewModel.Settings.MaxSeconds = value;
        }
    }
}
