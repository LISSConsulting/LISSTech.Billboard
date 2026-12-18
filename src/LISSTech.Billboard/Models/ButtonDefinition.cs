using System;

namespace LISSTech.Billboard.Models;

public enum ButtonStyle
{
    Ghost,
    Primary,
    Danger,
    /// <summary>Text link in the accent colour (Modern design; rendered as Ghost in Classic).</summary>
    Link
}

public sealed class ButtonDefinition
{
    public string Label { get; init; } = "";
    public string Value { get; init; } = "";
    public ButtonStyle Style { get; init; } = ButtonStyle.Ghost;
    public TimeSpan? Defer { get; init; }
}
