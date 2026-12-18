using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LISSTech.Billboard.Helpers;
using LISSTech.Billboard.Models;
using LISSTech.Billboard.Services;

namespace LISSTech.Billboard.Controls;

/// <summary>
/// Modern card: UI-font type scale, capped text column, leading icon/illustration/ring,
/// sentence-case content-sized buttons (filled / outlined / link) and a divider footer row on modals.
/// </summary>
public partial class ModernCard : UserControl, IBillboardCard
{
    private const double ModalTextWidth = 410;
    private const double ToastTextWidth = 300;

    private BillboardConfig? _config;
    private ThemeMode _theme = ThemeMode.Light;

    public event EventHandler<ButtonClickedEventArgs>? ButtonClicked;
    public event EventHandler? CloseClicked;

    public ModernCard()
    {
        InitializeComponent();
    }

    public bool IsModal { get; set; }

    public BillboardConfig? Config
    {
        get => _config;
        set
        {
            _config = value;
            if (_config != null)
                Apply(_config);
        }
    }

    public ThemeMode Theme
    {
        get => _theme;
        set
        {
            _theme = value;
            if (_config != null)
                Apply(_config);
        }
    }

    public string? InputText => _config?.Input == null ? null : InputBox.Text;

    public void SetMessage(string message) => ApplyMessage(message);

    public void SetCountdown(string text, double fraction)
    {
        RingText.Text = text;
        RingText.FontSize = text.Length > 4 ? 16 : 20;
        RingArc.Data = GlyphFactory.RingArc(fraction, 29, 32);
    }

    public bool ActivatePrimary()
    {
        var button = AllButtons().FirstOrDefault(b => b.Tag is int index && index == 0);
        if (button == null)
            return false;
        button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        return true;
    }

    // Toast rows below the body (buttons, links, note, footer) line up with the text column.
    private double TextIndent =>
        !IsModal && VisualHost.Visibility == Visibility.Visible ? VisualHost.Width + VisualHost.Margin.Right : 0;

    private IEnumerable<Button> AllButtons() =>
        ToastButtons.Children.OfType<Button>()
            .Concat(ToastLinks.Children.OfType<Button>())
            .Concat(FooterButtons.Children.OfType<Button>());

    // ── Rendering ────────────────────────────────────────────────────────────

    private void Apply(BillboardConfig config)
    {
        var themeName = Theme.ToString();
        var dark = ThemeService.IsDark(Theme);
        var artistic = ThemeService.IsArtistic(Theme);
        var contrast = ThemeService.ContrastVariant(Theme);
        var type = config.Type.ToString();

        var text = BrushOf($"Text.Primary.{themeName}", dark ? Colors.White : Color.FromRgb(0x11, 0x11, 0x11));
        var body = BrushOf($"Text.Body.{themeName}", dark ? Color.FromRgb(0xC8, 0xCC, 0xD8) : Color.FromRgb(0x44, 0x44, 0x44));
        var accent = ColorOf(artistic ? $"Theme.Accent.{themeName}" : $"{type}.Accent", Color.FromRgb(0x2E, 0x71, 0xB8));
        var label = artistic ? accent : ColorOf($"{type}.Label.{themeName}", accent);
        var divider = new SolidColorBrush(dark ? Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x24, 0x00, 0x00, 0x00));
        divider.Freeze();

        Root.Background = (artistic
                ? TryFindResource($"Card.Background.{themeName}")
                : TryFindResource($"{type}.CardBg.{themeName}") ?? TryFindResource($"Card.Background.{themeName}")) as Brush
            ?? new SolidColorBrush(dark ? Color.FromRgb(0x1C, 0x20, 0x30) : Colors.White);
        Root.BorderBrush = (artistic
            ? TryFindResource($"Theme.Border.{themeName}")
            : TryFindResource($"{type}.Border.{themeName}")) as Brush ?? divider;

        var modal = IsModal;
        ContentHost.MaxWidth = modal ? ModalTextWidth : ToastTextWidth;
        if (modal)
            ContentHost.Width = ModalTextWidth;

        // Header
        BrandLabel.Text = !string.IsNullOrWhiteSpace(config.HeaderLabel)
            ? config.HeaderLabel
            : string.IsNullOrWhiteSpace(config.Branding?.Name) ? AppIdentity.DefaultBrand : config.Branding!.Name;
        BrandLabel.Foreground = body;
        HeaderBorder.Padding = modal ? new Thickness(28, 12, 14, 12) : new Thickness(18, 12, 10, 6);
        HeaderBorder.BorderThickness = modal ? new Thickness(0, 0, 0, 1) : new Thickness(0);
        HeaderBorder.BorderBrush = divider;
        HeaderBorder.Background = modal
            ? new SolidColorBrush(dark ? Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x0A, 0x00, 0x00, 0x00))
            : Brushes.Transparent;
        ApplyBrandLogo(config.Branding?.Logo);
        CloseButton.Style = (Style?)TryFindResource($"CloseButton.{contrast}");
        if (CloseButton.Content is System.Windows.Shapes.Path closePath)
            closePath.Stroke = body;

        // Title
        TitleBlock.Text = TextFlow.Apply(config.Title);
        TitleBlock.Foreground = text;
        TitleBlock.FontFamily = modal ? (FontFamily)FindResource("DisplayFont") : (FontFamily)FindResource("UiFont");
        TitleBlock.FontSize = modal ? 24 : 17;
        TitleBlock.FlowDirection = TextDirectionService.GetFlowDirection(config.Title);
        TitleBlock.Language = TextDirectionService.GetLanguage(config.Title);
        AsideBlock.Text = TextFlow.Apply(config.TitleAside);
        AsideBlock.Visibility = string.IsNullOrWhiteSpace(config.TitleAside) ? Visibility.Collapsed : Visibility.Visible;
        AsideBlock.Foreground = body;

        // Body geometry
        BodyGrid.Margin = modal ? new Thickness(28, 14, 28, 6) : new Thickness(18, 6, 18, config.Buttons.Count > 0 ? 12 : 14);
        MessageViewer.Margin = new Thickness(0, modal ? 12 : 8, 0, 0);
        MessageViewer.MaxHeight = double.PositiveInfinity;
        ApplyMessage(config.Message);

        // Hint / note
        SetMuted(HintBlock, config.Hint, body);
        SetMuted(ModalNoteBlock, modal ? config.Note : null, body);
        SetMuted(ToastNoteBlock, modal ? null : (config.Buttons.Count > 0 ? config.Note : null), body);
        if (!modal && config.Buttons.Count == 0)
            SetMuted(ModalNoteBlock, config.Note, body);

        ApplyInput(config.Input, themeName, dark, text, body);
        ApplyVisual(config, themeName, contrast, dark, accent, label, body, text);
        ApplyButtons(config, dark, artistic, type, themeName, accent, label, text, divider);
        ApplyFooter(config, modal, divider, body);
    }

    private static void SetMuted(TextBlock block, string? value, Brush foreground)
    {
        block.Text = TextFlow.Apply(value);
        block.Foreground = foreground;
        block.Visibility = string.IsNullOrWhiteSpace(value) ? Visibility.Collapsed : Visibility.Visible;
        if (!string.IsNullOrWhiteSpace(value))
        {
            block.FlowDirection = TextDirectionService.GetFlowDirection(value);
            block.Language = TextDirectionService.GetLanguage(value);
        }
    }

    private void ApplyMessage(string message)
    {
        var themeName = Theme.ToString();
        var direction = TextDirectionService.GetFlowDirection(message);
        var modal = IsModal;
        var doc = new FlowDocument
        {
            FontFamily = (FontFamily)FindResource("UiFont"),
            FontSize = modal ? 15 : 13.5,
            LineHeight = modal ? 22 : 19,
            Foreground = BrushOf($"Text.Body.{themeName}", Colors.Gray),
            PagePadding = new Thickness(0),
            FlowDirection = direction,
            Language = TextDirectionService.GetLanguage(message),
            TextAlignment = direction == FlowDirection.RightToLeft ? TextAlignment.Right : TextAlignment.Left
        };

        // Paragraphs are separated by spacing, never by blank lines.
        var gap = modal ? 10 : 8;
        var blocks = MarkdownParser.ParseBlocks(TextFlow.ApplyMarkdown(message)).ToList();
        for (var i = 0; i < blocks.Count; i++)
        {
            blocks[i].Margin = new Thickness(0, 0, 0, i < blocks.Count - 1 ? gap : 0);
            doc.Blocks.Add(blocks[i]);
        }

        MessageViewer.FlowDirection = direction;
        MessageViewer.Document = doc;
    }

    private void ApplyBrandLogo(string? logoPath)
    {
        var fallback = new BitmapImage(new Uri(
            "pack://application:,,,/LISSTech.Billboard;component/Assets/Brand/liss-logo.png", UriKind.Absolute));
        BrandLogo.Source = fallback;
        if (string.IsNullOrWhiteSpace(logoPath))
            return;

        var image = ImageService.LoadImage(logoPath, 96);
        if (image != null)
        {
            BrandLogo.Source = image;
            return;
        }
        ImageService.DownloadAndCacheAsync(logoPath!, 96, loaded => BrandLogo.Source = loaded);
    }

    private void ApplyVisual(
        BillboardConfig config, string themeName, string contrast, bool dark,
        Color accent, Color label, Brush body, Brush text)
    {
        var modal = IsModal;
        var ring = config.CountdownRing && config.CountdownTo.HasValue && !modal;

        if (ring)
        {
            var warn = ColorOf("Warn.Accent", Color.FromRgb(0xC4, 0x9A, 0x2A));
            RingHost.Visibility = Visibility.Visible;
            VisualImage.Visibility = Visibility.Collapsed;
            VisualHost.Visibility = Visibility.Visible;
            VisualHost.Width = 64;
            VisualHost.Margin = new Thickness(0, 2, 14, 0);
            VisualHost.VerticalAlignment = VerticalAlignment.Top;
            RingTrack.Width = RingTrack.Height = 58;
            RingTrack.Stroke = new SolidColorBrush(Color.FromArgb(0x33, warn.R, warn.G, warn.B));
            RingArc.Stroke = new SolidColorBrush(warn);
            RingText.Foreground = text;
            SetCountdown(ToastBehavior.FormatRemaining(ToastBehavior.ToUtc(config.CountdownTo!.Value) - DateTime.UtcNow), 1);
            return;
        }

        RingHost.Visibility = Visibility.Collapsed;
        VisualImage.Visibility = Visibility.Visible;

        var source = config.Illustration;
        if (source != null && source.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            VisualHost.Visibility = Visibility.Collapsed;
            return;
        }

        var size = modal ? 96.0 : 46.0;
        VisualHost.Visibility = Visibility.Visible;
        VisualHost.Width = modal ? 120 : 46;
        VisualHost.Margin = modal ? new Thickness(0, 0, 8, 0) : new Thickness(0, 2, 14, 0);
        VisualHost.VerticalAlignment = modal ? VerticalAlignment.Center : VerticalAlignment.Top;
        VisualImage.Width = VisualImage.Height = size;

        var tile = new SolidColorBrush(Color.FromArgb(dark ? (byte)0x33 : (byte)0x1F, accent.R, accent.G, accent.B));
        var stroke = new SolidColorBrush(label);
        tile.Freeze();
        stroke.Freeze();

        if (string.IsNullOrWhiteSpace(source))
        {
            var icon = TryFindResource(TypeIconKey(config.Type)) as Geometry;
            VisualImage.Source = icon != null ? GlyphFactory.TypeGlyph(icon, tile, stroke) : GlyphFactory.Restart(tile, stroke);
            return;
        }
        if (source.Equals(GlyphFactory.RestartName, StringComparison.OrdinalIgnoreCase))
        {
            VisualImage.Source = GlyphFactory.Restart(tile, stroke);
            return;
        }
        LoadIllustration(source!, contrast, config);
    }

    private static string TypeIconKey(NotificationType type) => type switch
    {
        NotificationType.Info => "Icon.Info",
        NotificationType.Warn => "Icon.TriangleAlert",
        NotificationType.Alert => "Icon.BellRing",
        NotificationType.Critical => "Icon.OctagonX",
        _ => "Icon.CircleHelp"
    };

    private void LoadIllustration(string source, string contrast, BillboardConfig config)
    {
        try
        {
            var isRemote = Uri.TryCreate(source, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
            var isLocal = System.IO.Path.IsPathRooted(source) || System.IO.File.Exists(source);
            if (isRemote || isLocal)
            {
                VisualImage.Source = ImageService.LoadImage(source, 360);
                if (isRemote)
                {
                    ImageService.DownloadAndCacheAsync(source, 360, loaded =>
                    {
                        if (ReferenceEquals(_config, config))
                            VisualImage.Source = loaded;
                    });
                }
                return;
            }

            var suffix = contrast == "Light" ? "-light" : "";
            var themed = new Uri(
                $"pack://application:,,,/LISSTech.Billboard;component/Assets/Illustrations/{source}{suffix}.png", UriKind.Absolute);
            var info = Application.GetResourceStream(themed);
            if (info != null)
                info.Stream.Dispose();
            VisualImage.Source = new BitmapImage(info != null
                ? themed
                : new Uri($"pack://application:,,,/LISSTech.Billboard;component/Assets/Illustrations/{source}.png", UriKind.Absolute));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Billboard: failed to load illustration: {ex.Message}");
            VisualHost.Visibility = Visibility.Collapsed;
        }
    }

    private void ApplyInput(InputDefinition? input, string themeName, bool dark, Brush text, Brush body)
    {
        if (input == null || !IsModal)
        {
            InputPanel.Visibility = Visibility.Collapsed;
            InputBox.Text = "";
            return;
        }

        InputPanel.Visibility = Visibility.Visible;
        InputLabel.Text = input.Required ? $"{input.Label} *" : input.Label;
        InputLabel.Foreground = text;
        InputPlaceholder.Text = input.Placeholder ?? "";
        InputPlaceholder.Foreground = body;
        InputBox.MaxLength = input.MaxLength;
        InputBox.AcceptsReturn = input.Multiline;
        InputBox.TextWrapping = input.Multiline ? TextWrapping.Wrap : TextWrapping.NoWrap;
        ScrollViewer.SetVerticalScrollBarVisibility(InputBox, input.Multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
        InputBox.MinHeight = input.Multiline ? 94 : 38;
        InputBox.MaxHeight = input.Multiline ? 178 : 38;
        InputBox.Padding = input.Multiline ? new Thickness(11, 8, 11, 8) : new Thickness(11, 0, 11, 0);
        InputBox.VerticalContentAlignment = input.Multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
        InputBox.Text = input.DefaultValue ?? "";
        InputBox.Foreground = text;
        InputBox.CaretBrush = text;
        InputFrame.Background = TryFindResource($"Input.Background.{themeName}") as Brush
            ?? new SolidColorBrush(dark ? Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF) : Colors.White);
        InputFrame.BorderBrush = new SolidColorBrush(OutlineColor(dark));
        InputFrame.BorderThickness = new Thickness(1);

        var sample = input.DefaultValue ?? input.Placeholder ?? input.Label;
        var direction = TextDirectionService.GetFlowDirection(sample);
        var language = TextDirectionService.GetLanguage(sample);
        foreach (var element in new FrameworkElement[] { InputLabel, InputBox, InputPlaceholder })
        {
            element.FlowDirection = direction;
            element.Language = language;
        }
        InputValidation.Visibility = Visibility.Collapsed;
        InputPlaceholder.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyButtons(
        BillboardConfig config, bool dark, bool artistic, string type, string themeName,
        Color accent, Color label, Brush text, Brush divider)
    {
        ToastButtons.Children.Clear();
        ToastLinks.Children.Clear();
        FooterButtons.Children.Clear();

        var buttons = new List<(Button Button, ButtonStyle Style)>();
        for (var i = 0; i < config.Buttons.Count; i++)
            buttons.Add((CreateButton(config.Buttons[i], i, dark, artistic, type, themeName, accent, label, text), config.Buttons[i].Style));

        if (IsModal)
        {
            // Links on the far left of the cluster, outlined next, the filled primary last (bottom-right).
            var ordered = buttons.OrderBy(b => b.Style == ButtonStyle.Link ? 0 : b.Style == ButtonStyle.Ghost ? 1 : 2).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                ordered[i].Button.Margin = new Thickness(i > 0 ? 8 : 0, 0, 0, 0);
                FooterButtons.Children.Add(ordered[i].Button);
            }
            ToastButtonArea.Visibility = Visibility.Collapsed;
            return;
        }

        foreach (var (button, style) in buttons)
        {
            if (style == ButtonStyle.Link)
            {
                button.Margin = new Thickness(0, 0, 10, 0);
                ToastLinks.Children.Add(button);
            }
            else
            {
                button.Margin = new Thickness(0, 0, 8, 8);
                ToastButtons.Children.Add(button);
            }
        }
        ToastButtonArea.Visibility = buttons.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        // The button area closes the card unless a note or footer follows it.
        var closesCard = string.IsNullOrWhiteSpace(config.Note) && string.IsNullOrWhiteSpace(config.FooterText);
        ToastButtonArea.Margin = new Thickness(18 + TextIndent, 0, 18, closesCard ? 6 : 0);
        ToastNoteBlock.Margin = new Thickness(18 + TextIndent, 4, 18, 14);
        // The link's own 4 px padding is pulled back so its text lines up with the title and body.
        ToastLinks.Margin = new Thickness(-4, ToastButtons.Children.Count > 0 ? -2 : 0, 0, 0);
    }

    private void ApplyFooter(BillboardConfig config, bool modal, Brush divider, Brush body)
    {
        var hasFooterText = !string.IsNullOrWhiteSpace(config.FooterText);
        FooterBlock.Text = TextFlow.Apply(config.FooterText);
        FooterBlock.Foreground = body;
        FooterBlock.Visibility = hasFooterText ? Visibility.Visible : Visibility.Collapsed;
        FooterBorder.BorderBrush = divider;

        if (modal)
        {
            var any = hasFooterText || FooterButtons.Children.Count > 0;
            FooterBorder.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
            FooterBorder.BorderThickness = new Thickness(0, 1, 0, 0);
            FooterBorder.Padding = new Thickness(28, 14, 28, 16);
            FooterBorder.Margin = new Thickness(0, 18, 0, 0);
        }
        else
        {
            FooterBorder.Visibility = hasFooterText ? Visibility.Visible : Visibility.Collapsed;
            FooterBorder.BorderThickness = new Thickness(0);
            FooterBorder.Padding = new Thickness(18 + TextIndent, 4, 18, 14);
            FooterBorder.Margin = new Thickness(0);
        }
    }

    // ── Buttons ──────────────────────────────────────────────────────────────

    private Button CreateButton(
        ButtonDefinition definition, int index, bool dark, bool artistic, string type, string themeName,
        Color accent, Color label, Brush text)
    {
        var direction = TextDirectionService.GetFlowDirection(definition.Label);
        var button = new Button
        {
            Content = definition.Label,   // sentence case as written, never uppercased
            Tag = index,
            FlowDirection = direction,
            Language = TextDirectionService.GetLanguage(definition.Label),
            Cursor = System.Windows.Input.Cursors.Hand,
            Padding = definition.Style == ButtonStyle.Link ? new Thickness(4, 7, 4, 7) : new Thickness(16, 7, 16, 7),
            Style = definition.Style switch
            {
                ButtonStyle.Primary => FilledStyle(
                    accent,
                    ColorOf(artistic ? $"Theme.AccentHover.{themeName}" : $"{type}.AccentHover", accent),
                    ColorOf(artistic ? $"Theme.AccentPressed.{themeName}" : $"{type}.AccentPressed", accent),
                    ColorOf(artistic ? $"Theme.Border.{themeName}" : $"{type}.AccentBorder", accent)),
                ButtonStyle.Danger => FilledStyle(
                    ColorOf("Critical.Accent", Color.FromRgb(0xDA, 0x56, 0x57)),
                    ColorOf("Critical.AccentHover", Color.FromRgb(0xE0, 0x6A, 0x6B)),
                    ColorOf("Critical.AccentPressed", Color.FromRgb(0xB8, 0x3A, 0x3B)),
                    ColorOf("Critical.AccentBorder", Color.FromRgb(0xB8, 0x3A, 0x3B))),
                ButtonStyle.Link => LinkStyle(label, dark),
                _ => OutlineStyle(dark, text)
            }
        };
        button.Click += OnButtonClick;
        return button;
    }

    private static Color OutlineColor(bool dark) =>
        dark ? Color.FromRgb(0x84, 0x8B, 0x9C) : Color.FromRgb(0x87, 0x8D, 0x96);

    private static Style FilledStyle(Color bg, Color hover, Color pressed, Color border)
    {
        var luminance = 0.299 * bg.R + 0.587 * bg.G + 0.114 * bg.B;
        var fg = luminance > 128 ? Color.FromRgb(0x1A, 0x1A, 0x1A) : Colors.White;
        return BuildStyle(bg, hover, pressed, border, fg);
    }

    private static Style OutlineStyle(bool dark, Brush text)
    {
        var fg = text is SolidColorBrush solid ? solid.Color : (dark ? Colors.White : Colors.Black);
        var tint = Color.FromArgb(dark ? (byte)0x1F : (byte)0x14, fg.R, fg.G, fg.B);
        var press = Color.FromArgb(dark ? (byte)0x33 : (byte)0x24, fg.R, fg.G, fg.B);
        return BuildStyle(Colors.Transparent, tint, press, OutlineColor(dark), fg);
    }

    private static Style LinkStyle(Color label, bool dark)
    {
        var tint = Color.FromArgb(0x1A, label.R, label.G, label.B);
        var press = Color.FromArgb(0x2E, label.R, label.G, label.B);
        return BuildStyle(Colors.Transparent, tint, press, Colors.Transparent, label);
    }

    private static Style BuildStyle(Color bg, Color hover, Color pressed, Color border, Color fg)
    {
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.FocusVisualStyleProperty, null));

        var root = new FrameworkElementFactory(typeof(Border)) { Name = "Root" };
        root.SetValue(Border.BackgroundProperty, new SolidColorBrush(bg));
        root.SetValue(Border.BorderBrushProperty, new SolidColorBrush(border));
        root.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        root.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        root.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        root.SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI Variable Text, Segoe UI, Tahoma"));
        root.SetValue(TextElement.FontWeightProperty, FontWeights.SemiBold);
        root.SetValue(TextElement.FontSizeProperty, 13.5);
        root.SetValue(TextElement.ForegroundProperty, new SolidColorBrush(fg));

        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        root.AppendChild(content);

        var template = new ControlTemplate(typeof(Button)) { VisualTree = root };

        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(hover), "Root"));
        template.Triggers.Add(over);

        var down = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Border.BackgroundProperty, new SolidColorBrush(pressed), "Root"));
        template.Triggers.Add(down);

        var focus = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        focus.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(2), "Root"));
        focus.Setters.Add(new Setter(Border.PaddingProperty, new Thickness(0), "Root"));
        template.Triggers.Add(focus);

        style.Setters.Add(new Setter(Control.TemplateProperty, template));
        return style;
    }

    // ── Events ───────────────────────────────────────────────────────────────

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not int index || _config == null)
            return;

        if (_config.Input?.Required == true && string.IsNullOrWhiteSpace(InputBox.Text))
        {
            InputValidation.Visibility = Visibility.Visible;
            InputBox.Focus();
            return;
        }
        ButtonClicked?.Invoke(this, new ButtonClickedEventArgs(_config.Buttons[index], index));
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseClicked?.Invoke(this, EventArgs.Empty);

    private void OnInputFocusChanged(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e) =>
        InputFrame.BorderThickness = new Thickness(InputBox.IsKeyboardFocused ? 2 : 1);

    private void OnInputTextChanged(object sender, TextChangedEventArgs e)
    {
        if (InputPlaceholder == null)
            return;
        InputPlaceholder.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (InputBox.Text.Length > 0)
            InputValidation.Visibility = Visibility.Collapsed;
    }

    // ── Resources ────────────────────────────────────────────────────────────

    private Brush BrushOf(string key, Color fallback) =>
        TryFindResource(key) as Brush ?? new SolidColorBrush(fallback);

    private Color ColorOf(string key, Color fallback) =>
        (TryFindResource(key) as SolidColorBrush)?.Color ?? fallback;
}
