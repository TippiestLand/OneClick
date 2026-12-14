namespace OneClick.Models;

/// <summary>A named color palette. All colors are plain #RRGGBB strings.</summary>
public sealed class ThemeDefinition
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public bool IsDark { get; init; }

    public required string Bg { get; init; }

    public required string BgAlt { get; init; }

    public required string Surface { get; init; }

    public required string SurfaceAlt { get; init; }

    public required string Stroke { get; init; }

    public required string Fg { get; init; }

    public required string FgMuted { get; init; }

    public required string Accent { get; init; }

    public required string AccentAlt { get; init; }

    public string OnAccent => IsDark ? "#0B0D12" : "#FFFFFF";

    /// <summary>Colors used for the little swatch row on the theme card.</summary>
    public string[] Swatches => [Bg, Surface, SurfaceAlt, Accent, AccentAlt];
}
