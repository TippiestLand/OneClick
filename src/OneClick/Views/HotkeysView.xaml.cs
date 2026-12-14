using System.Windows;
using System.Windows.Controls;
using OneClick.Models;
using OneClick.ViewModels;

namespace OneClick.Views;

public partial class HotkeysView : UserControl
{
    public HotkeysView() => InitializeComponent();

    private void ResetStart_Click(object sender, RoutedEventArgs e) => Reset(binding => binding.StartStopHotkey = new HotkeyBinding { VirtualKey = 0x75 });

    private void ResetPanic_Click(object sender, RoutedEventArgs e) => Reset(binding => binding.PanicHotkey = new HotkeyBinding { VirtualKey = 0x77 });

    private void ResetPick_Click(object sender, RoutedEventArgs e) => Reset(binding => binding.PickHotkey = new HotkeyBinding { VirtualKey = 0x76 });

    private void Reset(Action<AppSettings> apply)
    {
        if (DataContext is MainViewModel viewModel) apply(viewModel.Settings);
    }
}
