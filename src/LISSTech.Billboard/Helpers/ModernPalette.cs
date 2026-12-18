using System;
using System.Windows.Media;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Helpers;

/// <summary>
/// Fixed, fully opaque colour tokens for the Modern design. Every foreground/background pair is
/// chosen to meet a minimum contrast (see the unit tests): body text >= 12:1, muted text >= 7:1,
/// primary button text >= 4.5:1, outline and ring >= 3:1, links >= 4.5:1, glyph >= 4.5:1.
/// </summary>
internal sealed class ModernPalette
{
    // Surfaces
    public Color Surface { get; init; }
    public Color HeaderSurface { get; init; }
    public Color CardBorder { get; init; }
    public Color Divider { get; init; }

    // Text
    public Color Title { get; init; }
    public Color Body { get; init; }
    public Color Muted { get; init; }
    public Color Brand { get; init; }
    public Color Error { get; init; }

    // Primary (filled) button, per notification type
    public Color PrimaryFill { get; init; }
    public Color PrimaryHover { get; init; }
    public Color PrimaryPressed { get; init; }
    public Color PrimaryBorder { get; init; }
    public Color PrimaryText { get; init; }

    // Danger (filled) button
    public Color DangerFill { get; init; }
    public Color DangerHover { get; init; }
    public Color DangerPressed { get; init; }
    public Color DangerBorder { get; init; }
    public Color DangerText { get; init; }

    // Outlined (secondary) button and the hover tints shared with links and the close button
    public Color OutlineBorder { get; init; }
    public Color OutlineText { get; init; }
    public Color HoverTint { get; init; }
    public Color PressedTint { get; init; }

    // Link
    public Color Link { get; init; }

    // Leading illustration: soft disc, strong glyph
    public Color Disc { get; init; }
    public Color Glyph { get; init; }

    // Countdown ring (always the warning colour)
    public Color RingArc { get; init; }
    public Color RingTrack { get; init; }
    public Color RingText { get; init; }

    // Input
    public Color InputSurface { get; init; }
    public Color InputBorder { get; init; }
    public Color Placeholder { get; init; }

    public static ModernPalette For(bool dark, NotificationType type) => dark ? Dark(type) : Light(type);

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private static ModernPalette Light(NotificationType type)
    {
        string fill, hover, pressed, border, text, link, disc, glyph;
        switch (type)
        {
            case NotificationType.Warn:
                fill = "#FFC83D"; hover = "#FFD360"; pressed = "#EDB000"; border = "#8A5F00"; text = "#1A1A1A";
                link = "#7A4F00"; disc = "#FFF1CC"; glyph = "#7A4F00";
                break;
            case NotificationType.Alert:
                fill = "#B5460F"; hover = "#9C3B0B"; pressed = "#843109"; border = "#843109"; text = "#FFFFFF";
                link = "#A33C0C"; disc = "#FDEBDD"; glyph = "#A33C0C";
                break;
            case NotificationType.Critical:
                fill = "#B3261E"; hover = "#9A1F18"; pressed = "#821912"; border = "#821912"; text = "#FFFFFF";
                link = "#B3261E"; disc = "#FBE6E4"; glyph = "#B3261E";
                break;
            default: // Info, Question
                fill = "#0B5CAD"; hover = "#094E93"; pressed = "#073F78"; border = "#073F78"; text = "#FFFFFF";
                link = "#0B5CAD"; disc = "#E3EEF9"; glyph = "#0B5CAD";
                break;
        }

        return new ModernPalette
        {
            Surface = C("#FFFFFF"), HeaderSurface = C("#F5F6F8"), CardBorder = C("#C4CAD3"), Divider = C("#D9DDE3"),
            Title = C("#111111"), Body = C("#1A1A1A"), Muted = C("#4A4A4A"), Brand = C("#1A1A1A"), Error = C("#B3261E"),
            PrimaryFill = C(fill), PrimaryHover = C(hover), PrimaryPressed = C(pressed), PrimaryBorder = C(border), PrimaryText = C(text),
            DangerFill = C("#B3261E"), DangerHover = C("#9A1F18"), DangerPressed = C("#821912"), DangerBorder = C("#821912"), DangerText = C("#FFFFFF"),
            OutlineBorder = C("#6B6B6B"), OutlineText = C("#1A1A1A"), HoverTint = C("#F0F1F3"), PressedTint = C("#E2E4E8"),
            Link = C(link), Disc = C(disc), Glyph = C(glyph),
            RingArc = C("#8A5F00"), RingTrack = C("#8F8672"), RingText = C("#111111"),
            InputSurface = C("#FFFFFF"), InputBorder = C("#6B6B6B"), Placeholder = C("#5F5F5F")
        };
    }

    private static ModernPalette Dark(NotificationType type)
    {
        string fill, hover, pressed, border, text, link, disc, glyph;
        switch (type)
        {
            case NotificationType.Warn:
                fill = "#FFC83D"; hover = "#FFD360"; pressed = "#EDB000"; border = "#FFE08A"; text = "#1A1A1A";
                link = "#FFD66B"; disc = "#3B3322"; glyph = "#FFD66B";
                break;
            case NotificationType.Alert:
                fill = "#F28A4B"; hover = "#F59B63"; pressed = "#E97A38"; border = "#F7B08A"; text = "#1A1A1A";
                link = "#F7A06C"; disc = "#3B2A20"; glyph = "#F7A06C";
                break;
            case NotificationType.Critical:
                fill = "#F07A7A"; hover = "#F38D8D"; pressed = "#E96767"; border = "#F5A3A3"; text = "#1A1A1A";
                link = "#FF9C9C"; disc = "#3B2325"; glyph = "#FF9C9C";
                break;
            default:
                fill = "#5AA2F0"; hover = "#7AB5F4"; pressed = "#4A92E0"; border = "#8CBFFF"; text = "#0A0A0A";
                link = "#8CBFFF"; disc = "#25344B"; glyph = "#8CBFFF";
                break;
        }

        return new ModernPalette
        {
            Surface = C("#1B1D24"), HeaderSurface = C("#232630"), CardBorder = C("#4A4F5E"), Divider = C("#3A3F4C"),
            Title = C("#FFFFFF"), Body = C("#F2F2F2"), Muted = C("#C9CBD2"), Brand = C("#F2F2F2"), Error = C("#FF8A80"),
            PrimaryFill = C(fill), PrimaryHover = C(hover), PrimaryPressed = C(pressed), PrimaryBorder = C(border), PrimaryText = C(text),
            DangerFill = C("#F07A7A"), DangerHover = C("#F38D8D"), DangerPressed = C("#E96767"), DangerBorder = C("#F5A3A3"), DangerText = C("#1A1A1A"),
            OutlineBorder = C("#9AA0AE"), OutlineText = C("#F2F2F2"), HoverTint = C("#252830"), PressedTint = C("#2B2E37"),
            Link = C(link), Disc = C(disc), Glyph = C(glyph),
            RingArc = C("#FFC83D"), RingTrack = C("#8E8A7A"), RingText = C("#FFFFFF"),
            InputSurface = C("#12141A"), InputBorder = C("#9AA0AE"), Placeholder = C("#B4B8C2")
        };
    }

    /// <summary>WCAG 2.x contrast ratio between two opaque colours (1 to 21).</summary>
    public static double Contrast(Color a, Color b)
    {
        var la = Luminance(a);
        var lb = Luminance(b);
        var hi = Math.Max(la, lb);
        var lo = Math.Min(la, lb);
        return (hi + 0.05) / (lo + 0.05);
    }

    private static double Luminance(Color c)
    {
        double Lin(byte v)
        {
            var s = v / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }
}
