using System;
using System.Collections.Generic;

namespace LISSTech.Billboard.Models;

public enum NotificationType
{
    Info,
    Warn,
    Alert,
    Critical,
    Question
}

public enum ThemeMode
{
    Auto,
    Light,
    Dark,
    StarryNight,
    WaterLilies,
    GreatWave
}

public enum ToastMonitor
{
    Primary,
    Foreground
}

public sealed class BillboardConfig
{
    public NotificationType Type { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public int? Timeout { get; init; }
    public bool Modal { get; init; }
    public ThemeMode Theme { get; init; } = ThemeMode.Auto;
    public List<ButtonDefinition> Buttons { get; init; } = new();
    public string? Illustration { get; init; }
    public BrandingConfig? Branding { get; init; }
    public InputDefinition? Input { get; init; }

    // Toast-only options (ignored for modal billboards). Defaults match the original toast behaviour.

    /// <summary>Toast width in device-independent pixels.</summary>
    public int Width { get; init; } = DefaultToastWidth;

    /// <summary>Show a taskbar button for the toast.</summary>
    public bool ShowInTaskbar { get; init; }

    /// <summary>Flash the taskbar button when the toast appears (and when TopmostFrom is reached).</summary>
    public bool FlashTaskbar { get; init; }

    /// <summary>-1 = topmost until closed; 0 = never topmost; N &gt; 0 = topmost for N seconds.</summary>
    public int TopmostSeconds { get; init; } = -1;

    /// <summary>Drop topmost when another process takes the foreground.</summary>
    public bool ReleaseTopmostOnForeground { get; init; }

    /// <summary>Monitor the toast appears on.</summary>
    public ToastMonitor Monitor { get; init; } = ToastMonitor.Primary;

    /// <summary>Instant the {remaining} placeholder in Message counts down to.</summary>
    public DateTime? CountdownTo { get; init; }

    /// <summary>Instant at which the toast becomes topmost again.</summary>
    public DateTime? TopmostFrom { get; init; }

    public const int DefaultToastWidth = 420;
    public const int MinToastWidth = 240;
    public const int MaxToastWidth = 1200;

    // Used by exe host for pipe IPC — not part of public API
    internal string? PipeName { get; set; }

    public int EffectiveTimeout => Timeout ?? Type switch
    {
        NotificationType.Info => 10,
        NotificationType.Warn => 10,
        NotificationType.Alert => 15,
        NotificationType.Critical => 0,
        NotificationType.Question => 0,
        _ => 10
    };
}
