using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using LISSTech.Billboard.Controls;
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

        // Reading text: near-black / near-white
        AtLeast(12, "title", p.Title, p.Surface);
        AtLeast(12, "body", p.Body, p.Surface);
        AtLeast(12, "brand label", p.Brand, p.HeaderSurface);
        AtLeast(12, "hint / note / footer / aside", p.Muted, p.Surface);
        AtLeast(12, "hint / note / footer / aside on header strip", p.Muted, p.HeaderSurface);
        AtLeast(12, "input text", p.Title, p.InputSurface);
        AtLeast(12, "ring text", p.RingText, p.Surface);
        AtLeast(12, "outline text", p.OutlineText, p.Surface);

        // Every other text token, in every state, is AAA (>= 7:1)
        AtLeast(7, "placeholder", p.Placeholder, p.InputSurface);
        AtLeast(7, "error", p.Error, p.Surface);
        AtLeast(7, "error on input", p.Error, p.InputSurface);
        AtLeast(7, "primary text (rest)", p.PrimaryText, p.PrimaryFill);
        AtLeast(7, "primary text (hover)", p.PrimaryText, p.PrimaryHover);
        AtLeast(7, "primary text (pressed)", p.PrimaryText, p.PrimaryPressed);
        AtLeast(7, "danger text (rest)", p.DangerText, p.DangerFill);
        AtLeast(7, "danger text (hover)", p.DangerText, p.DangerHover);
        AtLeast(7, "danger text (pressed)", p.DangerText, p.DangerPressed);
        AtLeast(7, "outline text (hover)", p.OutlineText, p.HoverTint);
        AtLeast(7, "outline text (pressed)", p.OutlineText, p.PressedTint);
        AtLeast(7, "outline text (disabled)", p.DisabledText, p.DisabledFill);
        AtLeast(7, "link (rest)", p.Link, p.Surface);
        AtLeast(7, "link (hover)", p.LinkHover, p.Surface);
        AtLeast(7, "link (pressed)", p.LinkPressed, p.Surface);
        AtLeast(7, "close button glyph (hover)", p.Body, p.HoverTint);
        AtLeast(7, "close button glyph (pressed)", p.Body, p.PressedTint);
        AtLeast(7, "close button glyph on header", p.Body, p.HeaderSurface);

        // Non-text: borders, ring, focus, illustration glyph
        AtLeast(3, "outline border", p.OutlineBorder, p.Surface);
        AtLeast(3, "input border", p.InputBorder, p.Surface);
        AtLeast(3, "ring track", p.RingTrack, p.Surface);
        AtLeast(3, "ring arc", p.RingArc, p.Surface);
        AtLeast(3, "focus ring on surface", p.FocusRing, p.Surface);
        AtLeast(3, "focus ring on header", p.FocusRing, p.HeaderSurface);
        AtLeast(3, "primary border vs surface", p.PrimaryBorder, p.Surface);
        AtLeast(4.5, "glyph on disc", p.Glyph, p.Disc);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void Palette_SurfacesAreOpaque(bool dark, NotificationType type)
    {
        var p = ModernPalette.For(dark, type);
        foreach (var color in new[]
        {
            p.Surface, p.HeaderSurface, p.CardBorder, p.Divider, p.PrimaryFill, p.PrimaryHover, p.PrimaryPressed,
            p.DangerFill, p.DangerHover, p.DangerPressed, p.HoverTint, p.PressedTint, p.DisabledFill, p.Disc, p.RingTrack, p.InputSurface, p.FocusRing, p.Link, p.LinkHover, p.LinkPressed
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
        Assert.True(p.Body.R <= 0x1A && p.Title.R <= 0x11 && p.Muted.R <= 0x33);
    }

    [Fact]
    public void Contrast_MatchesTheWcagReferenceValues()
    {
        Assert.Equal(21.0, ModernPalette.Contrast(Colors.Black, Colors.White), 2);
        Assert.Equal(1.0, ModernPalette.Contrast(Colors.White, Colors.White), 2);
        // #767676 on white is the classic 4.54:1 boundary.
        Assert.Equal(4.54, ModernPalette.Contrast(Color.FromRgb(0x76, 0x76, 0x76), Colors.White), 2);
    }

    [Fact]
    public void Hover_IsAbout8PercentDarker_AndPressedAbout15PercentDarker()
    {
        var p = ModernPalette.For(dark: false, NotificationType.Question);
        Assert.Equal(ModernPalette.Darken(p.PrimaryFill, 0.08), p.PrimaryHover);
        Assert.Equal(ModernPalette.Darken(p.PrimaryFill, 0.15), p.PrimaryPressed);
        Assert.Equal(ModernPalette.Darken(p.Surface, 0.08), p.HoverTint);
        Assert.Equal(ModernPalette.Darken(p.Surface, 0.15), p.PressedTint);
    }

    // A pressed or hovered button must keep its size and position: states may only change colours.
    [StaFact]
    public void ButtonStates_ChangeColourOnly()
    {
        typeof(BillboardService).GetMethod("EnsureApplication", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, null);

        var config = new BillboardConfig
        {
            Type = NotificationType.Question,
            Title = "T",
            Message = "M",
            Design = BillboardDesign.Modern,
            Buttons =
            {
                new ButtonDefinition { Label = "Go", Value = "go", Style = ButtonStyle.Primary },
                new ButtonDefinition { Label = "Later", Value = "later", Style = ButtonStyle.Ghost },
                new ButtonDefinition { Label = "Link", Value = "link", Style = ButtonStyle.Link },
                new ButtonDefinition { Label = "Delete", Value = "del", Style = ButtonStyle.Danger }
            }
        };
        var card = new ModernCard { IsModal = false };
        card.Config = config;

        var buttons = new List<Button>();
        buttons.AddRange(((Panel)card.FindName("ToastButtons")).Children.OfType<Button>());
        buttons.AddRange(((Panel)card.FindName("ToastLinks")).Children.OfType<Button>());
        buttons.Add((Button)card.FindName("CloseButton"));
        Assert.True(buttons.Count >= 5);

        var allowedTriggerProperties = new HashSet<DependencyProperty>
        {
            Border.BackgroundProperty, Border.BorderBrushProperty, System.Windows.Documents.TextElement.ForegroundProperty
        };
        foreach (var button in buttons)
        {
            var template = (ControlTemplate)button.Style.Setters.OfType<Setter>()
                .First(x => x.Property == Control.TemplateProperty).Value;
            Assert.NotEmpty(template.Triggers);
            foreach (var trigger in template.Triggers.OfType<Trigger>())
                foreach (var setter in trigger.Setters.OfType<Setter>())
                    Assert.Contains(setter.Property, allowedTriggerProperties);

            // The style itself never carries a transform, margin, padding, size or border-thickness change.
            foreach (var setter in button.Style.Setters.OfType<Setter>())
                Assert.True(setter.Property == Control.TemplateProperty || setter.Property == Control.FocusVisualStyleProperty,
                    $"unexpected style setter {setter.Property.Name}");
        }
    }

    private static ModernCard CardWithInput()
    {
        typeof(BillboardService).GetMethod("EnsureApplication", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, null);
        var card = new ModernCard { IsModal = true };
        card.Config = new BillboardConfig
        {
            Type = NotificationType.Question,
            Title = "T",
            Message = "M",
            Design = BillboardDesign.Modern,
            Input = new InputDefinition { Label = "Restart time", DefaultValue = "Tonight 8:00 PM", MaxLength = 60 }
        };
        return card;
    }

    private static void Invoke(ModernCard card, string method, params object?[] args) =>
        typeof(ModernCard).GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(card, args);

    private static void Pump() =>
        System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);

    [StaFact]
    public void Input_FirstClick_SelectsAllAndSwallowsTheClick()
    {
        var card = CardWithInput();
        var box = (TextBox)card.FindName("InputBox");
        var click = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent
        };

        Invoke(card, "OnInputPreviewMouseDown", box, click);

        Assert.True(click.Handled);                         // no caret placement on the first click
        Assert.Equal("Tonight 8:00 PM", box.SelectedText);  // everything selected, ready to type over
    }

    [StaFact]
    public void Input_KeyboardFocus_SelectsAllText()
    {
        var card = CardWithInput();
        var box = (TextBox)card.FindName("InputBox");
        box.Select(3, 0);

        Invoke(card, "OnInputGotKeyboardFocus", box, null);
        Pump();

        Assert.Equal("Tonight 8:00 PM", box.SelectedText);
    }

    private static ModernCard RestartCard(string defaultValue, out List<ButtonClickedEventArgs> clicks)
    {
        typeof(BillboardService).GetMethod("EnsureApplication", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, null);
        var card = new ModernCard { IsModal = true };
        card.Config = new BillboardConfig
        {
            Type = NotificationType.Question,
            Title = "T",
            Message = "M",
            Design = BillboardDesign.Modern,
            Hint = "Type a day and time",
            Input = new InputDefinition { Label = "Restart time", DefaultValue = defaultValue, Kind = InputKind.RestartTime },
            Buttons =
            {
                new ButtonDefinition { Label = "Schedule restart", Value = "schedule", Style = ButtonStyle.Primary },
                new ButtonDefinition { Label = "Restart now", Value = "now", Style = ButtonStyle.Ghost }
            }
        };
        var list = new List<ButtonClickedEventArgs>();
        card.ButtonClicked += (_, e) => list.Add(e);
        clicks = list;
        return card;
    }

    private static Button PrimaryButton(ModernCard card) =>
        ((IEnumerable<Button>)typeof(ModernCard).GetMethod("AllButtons", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(card, null)!).First(b => (int)b.Tag == 0);

    private static void Type(ModernCard card, string text)
    {
        ((TextBox)card.FindName("InputBox")).Text = text;
        Invoke(card, "ValidateNow");
    }

    [StaFact]
    public void RestartInput_TheDefaultValidatesImmediately()
    {
        var card = RestartCard("in 2 hours", out _);

        Assert.True(PrimaryButton(card).IsEnabled);
        Assert.StartsWith("Restarts ", ((TextBlock)card.FindName("InputFeedbackText")).Text);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}$", card.RestartAt);
    }

    [StaFact]
    public void RestartInput_AnUnreadableTimeShowsTheErrorAndDisablesThePrimaryButton()
    {
        var card = RestartCard("in 2 hours", out _);

        Type(card, "garbage");

        Assert.False(PrimaryButton(card).IsEnabled);
        Assert.Null(card.RestartAt);
        var hint = (TextBlock)card.FindName("HintBlock");
        Assert.Contains("We couldn't read \"garbage\"", hint.Text);
        Assert.Equal(FontWeights.Normal, hint.FontWeight);   // regular weight, never a bold full-width line
        Assert.Equal("", ((TextBlock)card.FindName("InputFeedbackText")).Text);
    }

    [StaFact]
    public void RestartInput_NothingTypedYetShowsTheHintNotAnError()
    {
        var card = RestartCard("in 2 hours", out _);

        Type(card, "");

        Assert.False(PrimaryButton(card).IsEnabled);
        Assert.Equal(LISSTech.Billboard.Services.TextFlow.Apply("Type a day and time"), ((TextBlock)card.FindName("HintBlock")).Text);
    }

    [StaFact]
    public void RestartInput_FixingTheTextRestoresTheHintAndEnablesTheButton()
    {
        var card = RestartCard("in 2 hours", out _);
        Type(card, "garbage");

        Type(card, "in 3 hours");

        Assert.True(PrimaryButton(card).IsEnabled);
        Assert.Equal(LISSTech.Billboard.Services.TextFlow.Apply("Type a day and time"), ((TextBlock)card.FindName("HintBlock")).Text);
        Assert.NotNull(card.RestartAt);
    }

    [StaFact]
    public void RestartInput_EnterDoesNothingWhileInvalidAndSubmitsTheParsedTimeWhenValid()
    {
        var card = RestartCard("in 2 hours", out var clicks);

        ((TextBox)card.FindName("InputBox")).Text = "garbage";   // no debounce wait: Enter validates first
        Assert.True(((IBillboardCard)card).ActivatePrimary());
        Assert.Empty(clicks);

        ((TextBox)card.FindName("InputBox")).Text = "in 3 hours";
        Assert.True(((IBillboardCard)card).ActivatePrimary());
        Assert.Single(clicks);
        Assert.Equal("schedule", clicks[0].Button.Value);
        Assert.NotNull(card.RestartAt);
    }

    [StaFact]
    public void RestartInput_OnlyPrimaryButtonsWaitForAValidTime()
    {
        var card = RestartCard("in 2 hours", out _);
        Type(card, "garbage");

        var other = ((IEnumerable<Button>)typeof(ModernCard).GetMethod("AllButtons", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(card, null)!).First(b => (int)b.Tag == 1);
        Assert.True(other.IsEnabled);   // "Restart now" never needs a time
    }

    private static Brush FrameBrush(ModernCard card) => ((Border)card.FindName("InputFrame")).BorderBrush;

    [StaFact]
    public void RestartInput_TheErrorBorderClearsWhenTheTimeBecomesValid()
    {
        var card = RestartCard("in 2 hours", out _);
        var valid = ((SolidColorBrush)FrameBrush(card)).Color;

        Type(card, "garbage");
        var error = ((SolidColorBrush)FrameBrush(card)).Color;
        Assert.NotEqual(valid, error);

        Type(card, "in 3 hours");
        Assert.Equal(valid, ((SolidColorBrush)FrameBrush(card)).Color);   // no red border next to the check line
        Assert.Equal(Visibility.Visible, ((FrameworkElement)card.FindName("InputFeedback")).Visibility);
    }

    [StaFact]
    public void RestartInput_LabelCanBeSetExplicitly()
    {
        var card = RestartCard("in 2 hours", out _);
        Assert.Equal("Restart time", ((TextBlock)card.FindName("InputLabel")).Text);
    }

    [StaFact]
    public void RestartInput_TheDisabledPrimaryButtonKeepsAAAContrast()
    {
        var card = RestartCard("in 2 hours", out _);
        Type(card, "garbage");
        var button = PrimaryButton(card);
        Assert.False(button.IsEnabled);

        // the colours the button's disabled state really applies (not just the palette tokens)
        var template = (ControlTemplate)button.Style.Setters.OfType<Setter>().First(x => x.Property == Control.TemplateProperty).Value;
        var off = template.Triggers.OfType<Trigger>().First(t => t.Property == UIElement.IsEnabledProperty && Equals(t.Value, false));
        var background = ((SolidColorBrush)off.Setters.OfType<Setter>().First(x => x.Property == Border.BackgroundProperty).Value).Color;
        var text = ((SolidColorBrush)off.Setters.OfType<Setter>().First(x => x.Property == TextElement.ForegroundProperty).Value).Color;

        AtLeast(7, "disabled primary text", text, background);
    }
}
