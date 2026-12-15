using System.Text.Json.Serialization;

namespace OneClick.Models;

/// <summary>A click coordinate remembered between runs.</summary>
public sealed class SavedPoint
{
    public int X { get; set; }

    public int Y { get; set; }

    [JsonIgnore]
    public string Label => $"{X} × {Y}";
}
