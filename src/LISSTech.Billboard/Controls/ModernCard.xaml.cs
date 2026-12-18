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
    private ModernPalette? _palette;
    private Brush? _mutedBrush;
    private System.Windows.Threading.DispatcherTimer? _debounce;
    private DateTime? _validWhen;

    private ThemeMode _theme = ThemeMode.Light;

    public event EventHandler<ButtonClickedEventArgs>? ButtonClicked;
    public event EventHandler? CloseClicked;

    public ModernCard()
    {
        InitializeComponent();

        // A dialog with an input opens with the prefilled text selected, ready to be typed over.
        Loaded += (_, _) =>
        {
            if (IsModal && _config?.Input != null)
                Dispatcher.BeginInvoke(new Action(() => InputBox.Focus()), System.Windows.Threading.DispatcherPriority.Input);
        };
    }

    public bool IsModal { get; set; }

    /// <summary>
    /// True when the card must draw its own 1 px outline (the window frame is not native-rounded).
    /// The card itself is always square: DWM rounds and outlines the window on Windows 11.
    /// </summary>
    public bool DrawsBorder { get; set; } = true;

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

    /// <summary>For a RestartTime input, the validated time as ISO 8601 local (null otherwise).</summary>
    public string? RestartAt => IsRestartInput && _validWhen.HasValue ? RestartTimeParser.ToIsoLocal(_validWhen.Value) : null;

    private bool IsRestartInput => IsModal && _config?.Input?.Kind == InputKind.RestartTime;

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
        if (IsRestartInput)
            ValidateNow();        // Enter right after typing: do not wait for the debounce
        if (!button.IsEnabled)
            return true;          // an invalid time: the message is showing, Enter does nothing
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
        var dark = ThemeService.IsDark(Theme);
        var palette = ModernPalette.For(dark, config.Type);
        _palette = palette;
        var modal = IsModal;

        // Every surface is a fixed, fully opaque colour (see ModernPalette); the window itself is
        // see-through only at its rounded corners.
        Root.Background = Solid(palette.Surface);
        Root.CornerRadius = new CornerRadius(0);
        Root.BorderThickness = DrawsBorder ? new Thickness(1) : new Thickness(0);
        Root.BorderBrush = Solid(palette.CardBorder);
        var divider = Solid(palette.Divider);
        var body = Solid(palette.Body);
        var muted = Solid(palette.Muted);

        ContentHost.MaxWidth = modal ? ModalTextWidth : ToastTextWidth;
        if (modal)
            ContentHost.Width = ModalTextWidth;

        // Header
        BrandLabel.Text = !string.IsNullOrWhiteSpace(config.HeaderLabel)
            ? config.HeaderLabel
            : string.IsNullOrWhiteSpace(config.Branding?.Name) ? AppIdentity.DefaultBrand : config.Branding!.Name;
        BrandLabel.Foreground = Solid(palette.Brand);
        HeaderBorder.Padding = modal ? new Thickness(28, 12, 14, 12) : new Thickness(18, 12, 10, 6);
        HeaderBorder.BorderThickness = modal ? new Thickness(0, 0, 0, 1) : new Thickness(0);
        HeaderBorder.BorderBrush = divider;
        HeaderBorder.Background = Solid(modal ? palette.HeaderSurface : palette.Surface);
        ApplyBrandLogo(config.Branding?.Logo);
        var headerColor = modal ? palette.HeaderSurface : palette.Surface;
        CloseButton.Style = BuildStyle(new ButtonColors(headerColor, palette.HoverTint, palette.PressedTint, headerColor,
            palette.Body, palette.Body, palette.Body, palette.DisabledFill, palette.DisabledBorder, palette.DisabledText, palette.FocusRing));
        CloseButton.Padding = new Thickness(0);
        if (CloseButton.Content is System.Windows.Shapes.Path closePath)
            closePath.Stroke = body;

        // Title
        TitleBlock.Text = TextFlow.Apply(config.Title);
        TitleBlock.Foreground = Solid(palette.Title);
        TitleBlock.FontFamily = modal ? (FontFamily)FindResource("DisplayFont") : (FontFamily)FindResource("UiFont");
        TitleBlock.FontSize = modal ? 24 : 17;
        TitleBlock.FlowDirection = TextDirectionService.GetFlowDirection(config.Title);
        TitleBlock.Language = TextDirectionService.GetLanguage(config.Title);
        AsideBlock.Text = TextFlow.Apply(config.TitleAside);
        AsideBlock.Visibility = string.IsNullOrWhiteSpace(config.TitleAside) ? Visibility.Collapsed : Visibility.Visible;
        AsideBlock.Foreground = muted;

        // Body geometry
        BodyGrid.Margin = modal ? new Thickness(28, 14, 28, 6) : new Thickness(18, 6, 18, config.Buttons.Count > 0 ? 12 : 14);
        MessageViewer.Margin = new Thickness(0, modal ? 12 : 8, 0, 0);
        MessageViewer.MaxHeight = double.PositiveInfinity;
        ApplyMessage(config.Message);

        // Hint / note
        _mutedBrush = muted;
        SetMuted(HintBlock, config.Hint, muted);
        SetMuted(ModalNoteBlock, modal ? config.Note : null, muted);
        SetMuted(ToastNoteBlock, modal ? null : (config.Buttons.Count > 0 ? config.Note : null), muted);
        if (!modal && config.Buttons.Count == 0)
            SetMuted(ModalNoteBlock, config.Note, muted);

        ApplyInput(config.Input, palette);
        ApplyVisual(config, palette);
        ApplyButtons(config, palette);
        ApplyFooter(config, modal, palette);
        if (IsRestartInput)
            ValidateNow();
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
        var direction = TextDirectionService.GetFlowDirection(message);
        var modal = IsModal;
        var palette = _palette ?? ModernPalette.For(ThemeService.IsDark(Theme), _config?.Type ?? NotificationType.Info);
        var doc = new FlowDocument
        {
            FontFamily = (FontFamily)FindResource("UiFont"),
            FontSize = modal ? 15 : 13.5,
            LineHeight = modal ? 22 : 19,
            Foreground = Solid(palette.Body),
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

    private void ApplyVisual(BillboardConfig config, ModernPalette palette)
    {
        var modal = IsModal;
        var ring = config.CountdownRing && config.CountdownTo.HasValue && !modal;

        if (ring)
        {
            RingHost.Visibility = Visibility.Visible;
            VisualImage.Visibility = Visibility.Collapsed;
            VisualHost.Visibility = Visibility.Visible;
            VisualHost.Width = 64;
            VisualHost.Margin = new Thickness(0, 2, 14, 0);
            VisualHost.VerticalAlignment = VerticalAlignment.Top;
            RingTrack.Width = RingTrack.Height = 63;   // the stroke sits inside the bounds: radius 29 like the arc
            RingTrack.Stroke = Solid(palette.RingTrack);
            RingArc.Stroke = Solid(palette.RingArc);
            RingText.Foreground = Solid(palette.RingText);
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

        var tile = Solid(palette.Disc);
        var stroke = Solid(palette.Glyph);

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
        LoadIllustration(source!, ThemeService.IsDark(Theme) ? "Dark" : "Light", config);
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

    private void ApplyInput(InputDefinition? input, ModernPalette palette)
    {
        if (input == null || !IsModal)
        {
            InputPanel.Visibility = Visibility.Collapsed;
            InputBox.Text = "";
            return;
        }

        InputPanel.Visibility = Visibility.Visible;
        InputLabel.Text = input.Required ? $"{input.Label} *" : input.Label;
        InputLabel.Foreground = Solid(palette.Title);
        InputPlaceholder.Text = input.Placeholder ?? "";
        InputPlaceholder.Foreground = Solid(palette.Placeholder);
        InputBox.MaxLength = input.MaxLength;
        InputBox.AcceptsReturn = input.Multiline;
        System.Windows.Controls.SpellCheck.SetIsEnabled(InputBox, input.Kind != InputKind.RestartTime);   // "tue", "7:30" are not typos
        InputBox.TextWrapping = input.Multiline ? TextWrapping.Wrap : TextWrapping.NoWrap;
        ScrollViewer.SetVerticalScrollBarVisibility(InputBox, input.Multiline ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
        InputBox.MinHeight = input.Multiline ? 94 : 38;
        InputBox.MaxHeight = input.Multiline ? 178 : 38;
        InputBox.Padding = input.Multiline ? new Thickness(11, 8, 11, 8) : new Thickness(11, 0, 11, 0);
        InputBox.VerticalContentAlignment = input.Multiline ? VerticalAlignment.Top : VerticalAlignment.Center;
        InputBox.Text = input.DefaultValue ?? (input.Kind == InputKind.RestartTime
            ? RestartTimeParser.SuggestText(DateTime.Now, input.DefaultHour) : "");
        InputBox.Foreground = Solid(palette.Title);
        InputBox.CaretBrush = Solid(palette.Title);
        InputBox.Background = Brushes.Transparent;   // the rounded frame behind it is the opaque surface
        InputFrame.Background = Solid(palette.InputSurface);
        InputFrame.BorderBrush = Solid(palette.InputBorder);
        InputRing.BorderBrush = null;
        InputValidation.Foreground = Solid(palette.Error);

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

        // A restart time is checked as it is typed: a confirmation line while valid, the error in place of
        // the hint otherwise. The dialog grows or shrinks downwards with the message.
        var restart = input.Kind == InputKind.RestartTime;
        InputFeedback.Visibility = Visibility.Collapsed;   // shown by ValidateNow while the time is valid
        InputFeedbackText.Text = "";
        InputFeedbackCheck.Visibility = Visibility.Hidden;
        InputFeedbackText.Foreground = Solid(palette.Body);
        InputFeedbackCheck.Stroke = Solid(palette.Body);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(InputFeedbackText, System.Windows.Automation.AutomationLiveSetting.Polite);
        System.Windows.Automation.AutomationProperties.SetLiveSetting(HintBlock, restart ? System.Windows.Automation.AutomationLiveSetting.Polite : System.Windows.Automation.AutomationLiveSetting.Off);
        _validWhen = null;
    }

    // ── Restart-time validation ──────────────────────────────────────────────

    /// <summary>Parses the box now: confirmation or error text, and the primary buttons enabled only when valid.</summary>
    private void ValidateNow()
    {
        _debounce?.Stop();
        if (!IsRestartInput || _config?.Input is not { } input || _palette == null)
            return;

        var now = DateTime.Now;
        var text = InputBox.Text;
        var empty = string.IsNullOrWhiteSpace(text);
        var result = RestartTimeParser.Parse(text, now, input.MinLeadMinutes, input.MaxDays);
        _validWhen = result.Ok ? result.When : null;
        InputFeedback.Visibility = result.Ok ? Visibility.Visible : Visibility.Collapsed;

        if (result.Ok)
        {
            InputFeedbackText.Text = TextFlow.Apply("Restarts " + RestartTimeParser.FormatWhen(result.When, now));
            InputFeedbackCheck.Visibility = Visibility.Visible;
            SetMuted(HintBlock, _config.Hint, _mutedBrush ?? Solid(_palette.Body));
        }
        else
        {
            InputFeedbackText.Text = "";
            InputFeedbackCheck.Visibility = Visibility.Hidden;
            if (empty)
                SetMuted(HintBlock, _config.Hint, _mutedBrush ?? Solid(_palette.Body));   // nothing typed yet: no scolding
            else
            {
                SetMuted(HintBlock, result.Error, Solid(_palette.Error));
                HintBlock.FontWeight = FontWeights.SemiBold;
                InputFrame.BorderBrush = Solid(_palette.Error);
            }
        }
        if (result.Ok || empty)
            HintBlock.FontWeight = FontWeights.Normal;
        if (!InputBox.IsKeyboardFocused)
            InputFrame.BorderBrush = Solid(!result.Ok && !empty ? _palette.Error : _palette.InputBorder);

        foreach (var button in AllButtons())
            if (button.Tag is int index && _config.Buttons[index].Style == ButtonStyle.Primary)
                button.IsEnabled = result.Ok;
    }

    private void QueueValidation()
    {
        if (!IsRestartInput)
            return;
        if (_debounce == null)
        {
            _debounce = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
            _debounce.Tick += (_, _) => ValidateNow();
        }
        _debounce.Stop();
        _debounce.Start();
    }

    private void ApplyButtons(BillboardConfig config, ModernPalette palette)
    {
        ToastButtons.Children.Clear();
        ToastLinks.Children.Clear();
        FooterButtons.Children.Clear();

        var buttons = new List<(Button Button, ButtonStyle Style)>();
        for (var i = 0; i < config.Buttons.Count; i++)
            buttons.Add((CreateButton(config.Buttons[i], i, palette), config.Buttons[i].Style));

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

    private void ApplyFooter(BillboardConfig config, bool modal, ModernPalette palette)
    {
        var hasFooterText = !string.IsNullOrWhiteSpace(config.FooterText);
        FooterBlock.Text = TextFlow.Apply(config.FooterText);
        FooterBlock.Foreground = Solid(palette.Muted);
        FooterBlock.Visibility = hasFooterText ? Visibility.Visible : Visibility.Collapsed;
        FooterBorder.BorderBrush = Solid(palette.Divider);
        FooterBorder.Background = Solid(palette.Surface);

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

    private Button CreateButton(ButtonDefinition definition, int index, ModernPalette palette)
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
            Style = BuildStyle(definition.Style switch
            {
                ButtonStyle.Primary => Filled(palette, palette.PrimaryFill, palette.PrimaryHover, palette.PrimaryPressed, palette.PrimaryBorder, palette.PrimaryText),
                ButtonStyle.Danger => Filled(palette, palette.DangerFill, palette.DangerHover, palette.DangerPressed, palette.DangerBorder, palette.DangerText),
                ButtonStyle.Link => LinkColors(palette),
                _ => Outlined(palette)
            })
        };
        button.Click += OnButtonClick;
        return button;
    }

    private static Style FocusRingStyle(Color color)
    {
        var ring = new FrameworkElementFactory(typeof(System.Windows.Shapes.Rectangle));
        ring.SetValue(System.Windows.Shapes.Shape.StrokeProperty, Solid(color));
        ring.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 2.0);
        ring.SetValue(System.Windows.Shapes.Rectangle.RadiusXProperty, 9.0);
        ring.SetValue(System.Windows.Shapes.Rectangle.RadiusYProperty, 9.0);
        ring.SetValue(FrameworkElement.MarginProperty, new Thickness(-4));
        ring.SetValue(UIElement.IsHitTestVisibleProperty, false);
        ring.SetValue(FrameworkElement.SnapsToDevicePixelsProperty, true);
        var style = new Style(typeof(Control));
        style.Setters.Add(new Setter(Control.TemplateProperty, new ControlTemplate(typeof(Control)) { VisualTree = ring }));
        return style;
    }

    private static SolidColorBrush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Colours of every button state. States change colour only: never size, padding or border thickness.</summary>
    private readonly struct ButtonColors
    {
        public ButtonColors(Color bg, Color hoverBg, Color pressedBg, Color border, Color fg, Color hoverFg, Color pressedFg,
            Color disabledBg, Color disabledBorder, Color disabledFg, Color focusRing)
        {
            Bg = bg; HoverBg = hoverBg; PressedBg = pressedBg; Border = border; Fg = fg; HoverFg = hoverFg;
            PressedFg = pressedFg; DisabledBg = disabledBg; DisabledBorder = disabledBorder; DisabledFg = disabledFg;
            FocusRing = focusRing;
        }

        public Color Bg { get; }
        public Color HoverBg { get; }
        public Color PressedBg { get; }
        public Color Border { get; }
        public Color Fg { get; }
        public Color HoverFg { get; }
        public Color PressedFg { get; }
        public Color DisabledBg { get; }
        public Color DisabledBorder { get; }
        public Color DisabledFg { get; }
        public Color FocusRing { get; }
    }

    private static ButtonColors Filled(ModernPalette p, Color fill, Color hover, Color pressed, Color border, Color text) =>
        new ButtonColors(fill, hover, pressed, border, text, text, text, p.DisabledFill, p.DisabledBorder, p.DisabledText, p.FocusRing);

    private static ButtonColors Outlined(ModernPalette p) =>
        new ButtonColors(p.Surface, p.HoverTint, p.PressedTint, p.OutlineBorder, p.OutlineText, p.OutlineText, p.OutlineText,
            p.DisabledFill, p.DisabledBorder, p.DisabledText, p.FocusRing);

    // Links keep their background; the text itself gets darker (lighter on the dark theme).
    private static ButtonColors LinkColors(ModernPalette p) =>
        new ButtonColors(p.Surface, p.Surface, p.Surface, p.Surface, p.Link, p.LinkHover, p.LinkPressed,
            p.Surface, p.Surface, p.DisabledText, p.FocusRing);

    private static Style BuildStyle(ButtonColors c)
    {
        var style = new Style(typeof(Button));
        // Keyboard focus: a 2 px ring drawn by the adorner layer outside the button, so no state ever
        // changes the button's size, padding, border thickness or position.
        style.Setters.Add(new Setter(Control.FocusVisualStyleProperty, FocusRingStyle(c.FocusRing)));

        var root = new FrameworkElementFactory(typeof(Border)) { Name = "Root" };
        root.SetValue(Border.BackgroundProperty, Solid(c.Bg));
        root.SetValue(Border.BorderBrushProperty, Solid(c.Border));
        root.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        root.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        root.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        root.SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI Variable Text, Segoe UI, Tahoma"));
        root.SetValue(TextElement.FontWeightProperty, FontWeights.SemiBold);
        root.SetValue(TextElement.FontSizeProperty, 13.5);
        root.SetValue(TextElement.ForegroundProperty, Solid(c.Fg));

        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        root.AppendChild(content);

        var template = new ControlTemplate(typeof(Button)) { VisualTree = root };

        var over = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        over.Setters.Add(new Setter(Border.BackgroundProperty, Solid(c.HoverBg), "Root"));
        over.Setters.Add(new Setter(TextElement.ForegroundProperty, Solid(c.HoverFg), "Root"));
        template.Triggers.Add(over);

        var down = new Trigger { Property = System.Windows.Controls.Primitives.ButtonBase.IsPressedProperty, Value = true };
        down.Setters.Add(new Setter(Border.BackgroundProperty, Solid(c.PressedBg), "Root"));
        down.Setters.Add(new Setter(TextElement.ForegroundProperty, Solid(c.PressedFg), "Root"));
        template.Triggers.Add(down);

        var off = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        off.Setters.Add(new Setter(Border.BackgroundProperty, Solid(c.DisabledBg), "Root"));
        off.Setters.Add(new Setter(Border.BorderBrushProperty, Solid(c.DisabledBorder), "Root"));
        off.Setters.Add(new Setter(TextElement.ForegroundProperty, Solid(c.DisabledFg), "Root"));
        template.Triggers.Add(off);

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
        if (IsRestartInput)
        {
            ValidateNow();     // the time is judged at the moment of the click, not at the last keystroke
            if (_config.Buttons[index].Style == ButtonStyle.Primary && !_validWhen.HasValue)
            {
                InputBox.Focus();
                return;
            }
        }
        ButtonClicked?.Invoke(this, new ButtonClickedEventArgs(_config.Buttons[index], index));
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => CloseClicked?.Invoke(this, EventArgs.Empty);

    // First click: focus the box and select everything (the click must not just place the caret).
    // Once the box has focus, clicks place the caret as usual.
    private void OnInputPreviewMouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (InputBox.IsKeyboardFocusWithin)
            return;
        InputBox.Focus();
        InputBox.SelectAll();
        e.Handled = true;
    }

    // Tab, the initial focus and the "response required" refocus all select the whole text too.
    private void OnInputGotKeyboardFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
    {
        OnInputFocusChanged(sender, e);
        Dispatcher.BeginInvoke(new Action(InputBox.SelectAll), System.Windows.Threading.DispatcherPriority.Input);
    }

    private void OnInputFocusChanged(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
    {
        // Colour and an outside ring only: the frame keeps its 1 px border so the text never moves.
        if (_palette == null)
            return;
        var focused = InputBox.IsKeyboardFocused;
        var invalid = IsRestartInput && !_validWhen.HasValue && !string.IsNullOrWhiteSpace(InputBox.Text);
        InputFrame.BorderBrush = Solid(focused ? _palette.FocusRing : invalid ? _palette.Error : _palette.InputBorder);
        InputRing.BorderBrush = focused ? Solid(_palette.FocusRing) : null;
    }

    private void OnInputTextChanged(object sender, TextChangedEventArgs e)
    {
        if (InputPlaceholder == null)
            return;
        InputPlaceholder.Visibility = InputBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (InputBox.Text.Length > 0)
            InputValidation.Visibility = Visibility.Collapsed;
        QueueValidation();
    }

}
