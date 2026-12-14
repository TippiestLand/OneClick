using System.Windows;
using System.Windows.Input;
using OneClick.Services;

namespace OneClick;

public partial class PositionPickerWindow : Window
{
    public PositionPickerWindow()
    {
        InitializeComponent();

        Left = SystemParameters.VirtualScreenLeft;
        Top = SystemParameters.VirtualScreenTop;
        Width = SystemParameters.VirtualScreenWidth;
        Height = SystemParameters.VirtualScreenHeight;

        Loaded += (_, _) =>
        {
            UpdateCoordinates();
            Activate();
            Focus();
        };
    }

    public (int X, int Y)? Selected { get; private set; }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        var point = e.GetPosition(this);
        HorizontalLine.X1 = 0;
        HorizontalLine.X2 = ActualWidth;
        HorizontalLine.Y1 = point.Y;
        HorizontalLine.Y2 = point.Y;
        VerticalLine.Y1 = 0;
        VerticalLine.Y2 = ActualHeight;
        VerticalLine.X1 = point.X;
        VerticalLine.X2 = point.X;
        UpdateCoordinates();
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (NativeInput.GetCursorPos(out var point))
        {
            Selected = (point.X, point.Y);
        }

        DialogResult = true;
    }

    private void UpdateCoordinates()
    {
        if (NativeInput.GetCursorPos(out var point))
        {
            Coordinates.Text = $"{point.X} × {point.Y}";
        }
    }
}
