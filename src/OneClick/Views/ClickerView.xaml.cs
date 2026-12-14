using System.Windows;
using System.Windows.Controls;
using OneClick.ViewModels;

namespace OneClick.Views;

public partial class ClickerView : UserControl
{
    public ClickerView() => InitializeComponent();

    private void StartStop_Click(object sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.Toggle();

    private void PickPosition_Click(object sender, RoutedEventArgs e) =>
        (DataContext as MainViewModel)?.PickPositionCommand.Execute(null);
}
