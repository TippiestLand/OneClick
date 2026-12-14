using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using OneClick.Models;

namespace OneClick.Controls;

/// <summary>
/// Click-to-record hotkey field. The value is written back through the
/// two-way binding when the user presses a key combination.
/// </summary>
public sealed class HotkeyBox : ContentControl
{
    public static readonly DependencyProperty BindingProperty = DependencyProperty.Register(
        nameof(Binding),
        typeof(HotkeyBinding),
        typeof(HotkeyBox),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnBindingChanged));

    public static readonly DependencyProperty IsCapturingProperty = DependencyProperty.Register(
        nameof(IsCapturing),
        typeof(bool),
        typeof(HotkeyBox),
        new FrameworkPropertyMetadata(false, OnCapturingChanged));

    public HotkeyBox()
    {
        Focusable = true;
        IsTabStop = true;
        Cursor = Cursors.Hand;
        FontFamily = (FontFamily)Application.Current.Resources["UiFont"];
        FontSize = 13;
        UpdateContent();
    }

    public HotkeyBinding? Binding
    {
        get => (HotkeyBinding?)GetValue(BindingProperty);
        set => SetValue(BindingProperty, value);
    }

    public bool IsCapturing
    {
        get => (bool)GetValue(IsCapturingProperty);
        set => SetValue(IsCapturingProperty, value);
    }

    private static void OnBindingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((HotkeyBox)d).UpdateContent();

    private static void OnCapturingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((HotkeyBox)d).UpdateContent();

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        IsCapturing = true;
        e.Handled = true;
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        IsCapturing = false;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (!IsCapturing)
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt
            or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin or Key.None)
        {
            return;
        }

        e.Handled = true;

        if (key == Key.Escape)
        {
            IsCapturing = false;
            return;
        }

        if (key is Key.Back or Key.Delete)
        {
            SetCurrentValue(BindingProperty, new HotkeyBinding());
            IsCapturing = false;
            return;
        }

        SetCurrentValue(BindingProperty, HotkeyBinding.FromKey(key, Keyboard.Modifiers));
        IsCapturing = false;
        Keyboard.ClearFocus();
    }

    private void UpdateContent()
    {
        Content = IsCapturing
            ? "Нажмите клавиши…"
            : Binding?.Display ?? "не назначено";
        Foreground = IsCapturing
            ? (Brush)Application.Current.Resources["Accent"]
            : (Brush)Application.Current.Resources["Fg"];
    }
}
