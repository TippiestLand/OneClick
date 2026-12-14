using System.Text.Json.Serialization;
using System.Windows.Input;

namespace OneClick.Models;

/// <summary>
/// A global hotkey: a virtual-key code plus Win32 modifier flags.
/// </summary>
public sealed class HotkeyBinding
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;

    public int VirtualKey { get; set; }

    public uint Modifiers { get; set; }

    [JsonIgnore]
    public bool IsSet => VirtualKey != 0;

    public static HotkeyBinding FromKey(Key key, ModifierKeys modifiers) => new()
    {
        VirtualKey = KeyInterop.VirtualKeyFromKey(key),
        Modifiers = ToWin32(modifiers)
    };

    public static uint ToWin32(ModifierKeys modifiers)
    {
        uint value = 0;
        if (modifiers.HasFlag(ModifierKeys.Alt)) value |= ModAlt;
        if (modifiers.HasFlag(ModifierKeys.Control)) value |= ModControl;
        if (modifiers.HasFlag(ModifierKeys.Shift)) value |= ModShift;
        if (modifiers.HasFlag(ModifierKeys.Windows)) value |= ModWin;
        return value;
    }

    public ModifierKeys ToModifierKeys()
    {
        var value = ModifierKeys.None;
        if ((Modifiers & ModAlt) != 0) value |= ModifierKeys.Alt;
        if ((Modifiers & ModControl) != 0) value |= ModifierKeys.Control;
        if ((Modifiers & ModShift) != 0) value |= ModifierKeys.Shift;
        if ((Modifiers & ModWin) != 0) value |= ModifierKeys.Windows;
        return value;
    }

    public Key ToKey()
    {
        if (VirtualKey == 0) return System.Windows.Input.Key.None;
        return KeyInterop.KeyFromVirtualKey(VirtualKey);
    }

    [JsonIgnore]
    public string Display
    {
        get
        {
            if (!IsSet) return "не назначено";
            var parts = new List<string>(5);
            if ((Modifiers & ModControl) != 0) parts.Add("Ctrl");
            if ((Modifiers & ModAlt) != 0) parts.Add("Alt");
            if ((Modifiers & ModShift) != 0) parts.Add("Shift");
            if ((Modifiers & ModWin) != 0) parts.Add("Win");
            parts.Add(FormatKey(ToKey()));
            return string.Join(" + ", parts);
        }
    }

    private static string FormatKey(Key key) => key switch
    {
        Key.None => "—",
        Key.D0 => "0",
        Key.D1 => "1",
        Key.D2 => "2",
        Key.D3 => "3",
        Key.D4 => "4",
        Key.D5 => "5",
        Key.D6 => "6",
        Key.D7 => "7",
        Key.D8 => "8",
        Key.D9 => "9",
        Key.OemPlus => "+",
        Key.OemMinus => "-",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.OemQuestion => "/",
        Key.Space => "Space",
        _ => key.ToString()
    };

    public HotkeyBinding Clone() => new() { VirtualKey = VirtualKey, Modifiers = Modifiers };
}
