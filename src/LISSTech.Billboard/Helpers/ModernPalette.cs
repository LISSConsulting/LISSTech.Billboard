using System;
using System.Windows.Media;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Helpers;

/// <summary>
/// Fixed, fully opaque colour tokens for the Modern design. Every foreground/background pair is
/// chosen to meet a minimum contrast (see the unit tests): every text token in every state is >= 7:1
/// (WCAG AAA), titles, body, outline text and muted text are >= 12:1, outline/ring/focus >= 3:1, glyph >= 4.5:1.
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

    /// <summary>2 px keyboard focus ring drawn outside the control (no layout shift).</summary>
    public Color FocusRing { get; init; }

    // Link
    public Color Link { get; init; }
    public Color LinkHover { get; init; }
    public Color LinkPressed { get; init; }

    // Disabled buttons: flat tint, muted (still AAA) text
    public Color DisabledFill { get; init; }
    public Color DisabledBorder { get; init; }
    public Color DisabledText { get; init; }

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

    /// <summary>Hover is about 8% darker than rest, pressed about 15% darker (colour only, never size).</summary>
    public const double HoverShade = 0.08;
    public const double PressedShade = 0.15;

    // On the dark surface tints and light text are lifted toward white instead of darkened.

    public static Color Darken(Color c, double amount) => Color.FromRgb(
        (byte)Math.Round(c.R * (1 - amount)), (byte)Math.Round(c.G * (1 - amount)), (byte)Math.Round(c.B * (1 - amount)));

    public static Color Lighten(Color c, double amount) => Color.FromRgb(
        (byte)Math.Round(c.R + (255 - c.R) * amount), (byte)Math.Round(c.G + (255 - c.G) * amount), (byte)Math.Round(c.B + (255 - c.B) * amount));

    private static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);

    private static ModernPalette Light(NotificationType type)
    {
        string fill, border, text, link, disc, glyph;
        switch (type)
        {
            case NotificationType.Warn:
                fill = "#FFC83D"; border = "#8A5F00"; text = "#1A1A1A";
                link = "#7A4F00"; disc = "#FFF1CC"; glyph = "#7A4F00";
                break;
            case NotificationType.Alert:
                fill = "#9A360A"; border = "#7A2B08"; text = "#FFFFFF";
                link = "#9A360A"; disc = "#FDEBDD"; glyph = "#9A360A";
                break;
            case NotificationType.Critical:
                fill = "#A12119"; border = "#7F1913"; text = "#FFFFFF";
                link = "#A12119"; disc = "#FBE6E4"; glyph = "#A12119";
                break;
            default: // Info, Question
                fill = "#0A58A5"; border = "#06396F"; text = "#FFFFFF";
                link = "#0A58A5"; disc = "#E3EEF9"; glyph = "#0A58A5";
                break;
        }

        return new ModernPalette
        {
            Surface = C("#FFFFFF"), HeaderSurface = C("#FAFAFA"), CardBorder = C("#C4CAD3"), Divider = C("#D9DDE3"),
            Title = C("#111111"), Body = C("#1A1A1A"), Muted = C("#333333"), Brand = C("#1A1A1A"), Error = C("#9B1C14"),
            PrimaryFill = C(fill), PrimaryHover = Darken(C(fill), HoverShade), PrimaryPressed = Darken(C(fill), PressedShade), PrimaryBorder = C(border), PrimaryText = C(text),
            DangerFill = C("#A12119"), DangerHover = Darken(C("#A12119"), HoverShade), DangerPressed = Darken(C("#A12119"), PressedShade), DangerBorder = C("#7F1913"), DangerText = C("#FFFFFF"),
            OutlineBorder = C("#6B6B6B"), OutlineText = C("#1A1A1A"), HoverTint = Darken(C("#FFFFFF"), HoverShade), PressedTint = Darken(C("#FFFFFF"), PressedShade), FocusRing = C("#0B5CAD"),
            Link = C(link), LinkHover = Darken(C(link), HoverShade), LinkPressed = Darken(C(link), PressedShade),
            DisabledFill = Darken(C("#FFFFFF"), HoverShade), DisabledBorder = C("#6B6B6B"), DisabledText = C("#333333"),
            Disc = C(disc), Glyph = C(glyph),
            RingArc = C("#8A5F00"), RingTrack = C("#8F8672"), RingText = C("#111111"),
            InputSurface = C("#FFFFFF"), InputBorder = C("#6B6B6B"), Placeholder = C("#4F4F4F")
        };
    }

    private static ModernPalette Dark(NotificationType type)
    {
        string fill, border, text, link, disc, glyph;
        switch (type)
        {
            case NotificationType.Warn:
                fill = "#FFC83D"; border = "#FFE08A"; text = "#0A0A0A";
                link = "#FFD66B"; disc = "#3B3322"; glyph = "#FFD66B";
                break;
            case NotificationType.Alert:
                fill = "#F9AE82"; border = "#FBC9AB"; text = "#0A0A0A";
                link = "#F9AE82"; disc = "#3B2A20"; glyph = "#F9AE82";
                break;
            case NotificationType.Critical:
                fill = "#FFB0B0"; border = "#FFD0D0"; text = "#0A0A0A";
                link = "#FFB0B0"; disc = "#3B2325"; glyph = "#FFB0B0";
                break;
            default:
                fill = "#8CBFFF"; border = "#B8D8FF"; text = "#0A0A0A";
                link = "#8CBFFF"; disc = "#25344B"; glyph = "#8CBFFF";
                break;
        }

        return new ModernPalette
        {
            Surface = C("#1B1D24"), HeaderSurface = C("#232630"), CardBorder = C("#4A4F5E"), Divider = C("#3A3F4C"),
            Title = C("#FFFFFF"), Body = C("#F2F2F2"), Muted = C("#E8EAEE"), Brand = C("#F2F2F2"), Error = C("#FF8A80"),
            PrimaryFill = C(fill), PrimaryHover = Darken(C(fill), HoverShade), PrimaryPressed = Darken(C(fill), PressedShade), PrimaryBorder = C(border), PrimaryText = C(text),
            DangerFill = C("#FFB0B0"), DangerHover = Darken(C("#FFB0B0"), HoverShade), DangerPressed = Darken(C("#FFB0B0"), PressedShade), DangerBorder = C("#FFD0D0"), DangerText = C("#0A0A0A"),
            OutlineBorder = C("#9AA0AE"), OutlineText = C("#FFFFFF"), HoverTint = Lighten(C("#1B1D24"), HoverShade), PressedTint = Lighten(C("#1B1D24"), PressedShade), FocusRing = C("#8CBFFF"),
            Link = C(link), LinkHover = Lighten(C(link), HoverShade), LinkPressed = Lighten(C(link), PressedShade),
            DisabledFill = Lighten(C("#1B1D24"), HoverShade), DisabledBorder = C("#9AA0AE"), DisabledText = C("#E8EAEE"),
            Disc = C(disc), Glyph = C(glyph),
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
