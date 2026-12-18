using System;
using System.Collections.Generic;
using System.Windows.Media;
using LISSTech.Billboard.Helpers;
using LISSTech.Billboard.Models;
using Xunit;

namespace LISSTech.Billboard.Tests;

public class ModernPaletteTests
{
    public static IEnumerable<object[]> Variants()
    {
        foreach (var dark in new[] { false, true })
            foreach (NotificationType type in Enum.GetValues(typeof(NotificationType)))
                yield return new object[] { dark, type };
    }

    private static void AtLeast(double minimum, string token, Color foreground, Color background)
    {
        var ratio = ModernPalette.Contrast(foreground, background);
        Assert.True(ratio >= minimum, $"{token}: {foreground} on {background} is {ratio:0.00}:1, needs {minimum}:1");
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Palette_MeetsTheContrastMinimums(bool dark, NotificationType type)
    {
        var p = ModernPalette.For(dark, type);

        // Text on the card and header surfaces
        AtLeast(12, "title", p.Title, p.Surface);
        AtLeast(12, "body", p.Body, p.Surface);
        AtLeast(12, "brand label", p.Brand, p.HeaderSurface);
        AtLeast(7, "muted on surface", p.Muted, p.Surface);
        AtLeast(7, "muted on header", p.Muted, p.HeaderSurface);
        AtLeast(4.5, "error", p.Error, p.Surface);
        AtLeast(4.5, "error on input", p.Error, p.InputSurface);

        // Buttons
        AtLeast(4.5, "primary text", p.PrimaryText, p.PrimaryFill);
        AtLeast(4.5, "primary text (hover)", p.PrimaryText, p.PrimaryHover);
        AtLeast(4.5, "primary text (pressed)", p.PrimaryText, p.PrimaryPressed);
        AtLeast(4.5, "danger text", p.DangerText, p.DangerFill);
        AtLeast(4.5, "danger text (hover)", p.DangerText, p.DangerHover);
        AtLeast(3, "outline border", p.OutlineBorder, p.Surface);
        AtLeast(12, "outline text", p.OutlineText, p.Surface);
        AtLeast(12, "outline text (hover)", p.OutlineText, p.HoverTint);
        AtLeast(12, "outline text (pressed)", p.OutlineText, p.PressedTint);
        AtLeast(4.5, "link", p.Link, p.Surface);
        AtLeast(4.5, "link (hover)", p.Link, p.HoverTint);
        AtLeast(4.5, "link (pressed)", p.Link, p.PressedTint);

        // Illustration and ring
        AtLeast(4.5, "glyph on disc", p.Glyph, p.Disc);
        AtLeast(3, "ring track", p.RingTrack, p.Surface);
        AtLeast(3, "ring arc", p.RingArc, p.Surface);
        AtLeast(12, "ring text", p.RingText, p.Surface);

        // Input
        AtLeast(12, "input text", p.Title, p.InputSurface);
        AtLeast(3, "input border", p.InputBorder, p.Surface);
        AtLeast(4.5, "placeholder", p.Placeholder, p.InputSurface);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Palette_SurfacesAreOpaque(bool dark, NotificationType type)
    {
        var p = ModernPalette.For(dark, type);
        foreach (var color in new[]
        {
            p.Surface, p.HeaderSurface, p.CardBorder, p.Divider, p.PrimaryFill, p.PrimaryHover, p.PrimaryPressed,
            p.DangerFill, p.HoverTint, p.PressedTint, p.Disc, p.RingTrack, p.InputSurface
        })
        {
            Assert.Equal(255, color.A);
        }
    }

    [Fact]
    public void LightSurface_IsSolidNearWhite_AndTextIsNeverMidGrey()
    {
        var p = ModernPalette.For(dark: false, NotificationType.Question);
        Assert.Equal(Color.FromRgb(0xFF, 0xFF, 0xFF), p.Surface);
        Assert.True(p.Body.R <= 0x1A && p.Title.R <= 0x11 && p.Muted.R <= 0x4A);
    }

    [Fact]
    public void Contrast_MatchesTheWcagReferenceValues()
    {
        Assert.Equal(21.0, ModernPalette.Contrast(Colors.Black, Colors.White), 2);
        Assert.Equal(1.0, ModernPalette.Contrast(Colors.White, Colors.White), 2);
        // #767676 on white is the classic 4.54:1 boundary.
        Assert.Equal(4.54, ModernPalette.Contrast(Color.FromRgb(0x76, 0x76, 0x76), Colors.White), 2);
    }
}
