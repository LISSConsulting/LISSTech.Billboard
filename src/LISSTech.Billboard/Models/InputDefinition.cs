namespace LISSTech.Billboard.Models;

public enum InputKind
{
    /// <summary>Free text (default).</summary>
    Text,
    /// <summary>A restart day and time, validated inline as the user types (Modern design).</summary>
    RestartTime
}

public sealed class InputDefinition
{
    public string Label { get; init; } = "Response";
    public string? Placeholder { get; init; }
    public string? DefaultValue { get; init; }
    public bool Required { get; init; }
    public bool Multiline { get; init; }
    public int MaxLength { get; init; } = 1024;

    // RestartTime input
    public InputKind Kind { get; init; } = InputKind.Text;
    public int MinLeadMinutes { get; init; } = 15;
    public int MaxDays { get; init; } = 7;
    public int DefaultHour { get; init; } = 20;
}
