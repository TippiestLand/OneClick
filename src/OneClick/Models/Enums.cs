namespace OneClick.Models;

/// <summary>How the delay between clicks is specified.</summary>
public enum ClickMode
{
    /// <summary>Fixed/randomized interval in milliseconds.</summary>
    Interval,

    /// <summary>Clicks per second.</summary>
    Cps
}

public enum MouseButtonKind
{
    Left,
    Right,
    Middle
}

public enum ClickKind
{
    Single,
    Double
}

public enum PositionMode
{
    /// <summary>Click wherever the cursor currently is.</summary>
    Cursor,

    /// <summary>Click a fixed screen point.</summary>
    Fixed
}
