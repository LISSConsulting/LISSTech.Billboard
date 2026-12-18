using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using LISSTech.Billboard.Controls;
using LISSTech.Billboard.Helpers;
using LISSTech.Billboard.Services;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Views;

public partial class ModalWindow : Window
{
    private readonly BillboardConfig _config;
    private readonly IBillboardCard Card;
    private readonly DispatcherTimer? _timer;
    private BillboardResult? _result;
    private bool _closing;
    private readonly bool _modern;
    private Window? _scrim;
    private Color _frameBorder;

    public BillboardResult Result => _result ?? BillboardResult.FromDismiss();

    public ModalWindow(BillboardConfig config, ThemeMode theme = ThemeMode.Dark)
    {
        InitializeComponent();
        _config = config;
        Title = AppIdentity.WindowTitle(config);
        Icon = AppIdentity.WindowIconFor(config);
        SourceInitialized += (_, _) => AppIdentity.ApplyToWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);

        var modern = config.Design == BillboardDesign.Modern;
        _modern = modern;
        Card = modern ? new ModernCard() : new NotificationCard();
        Card.IsModal = true;
        if (modern)
            ((ModernCard)Card).DrawsBorder = !NativeFrame.SupportsRoundedCorners;
        ModalContainer.Child = (UIElement)Card;

        var isDark = ThemeService.IsDark(theme);
        if (modern)
        {
            // Modern: the dialog is its own small, opaque window (DWM rounds it and draws the border and
            // shadow on Windows 11). The dimming scrim is a separate see-through window behind it.
            var palette = ModernPalette.For(isDark, config.Type);
            _frameBorder = palette.CardBorder;
            AllowsTransparency = false;
            Background = new SolidColorBrush(palette.Surface);
            SizeToContent = SizeToContent.WidthAndHeight;
            Backdrop.Visibility = Visibility.Collapsed;
            ModalContainer.Width = 640;
            ModalContainer.CornerRadius = new CornerRadius(0);
            ModalContainer.Background = new SolidColorBrush(palette.Surface);
            ModalContainer.ClipToBounds = false;
        }
        else
        {
            ModalContainer.Background = FindResource($"Card.Background.{theme}") as Brush ??
                (isDark ? Brushes.Black : Brushes.White);
        }

        Card.Config = config;
        Card.Theme = theme;

        Card.ButtonClicked += (_, e) =>
        {
            _result = BillboardResult.FromButton(e.Button, e.Index, Card.InputText, Card.RestartAt);
            AnimateOut();
        };

        Card.CloseClicked += (_, _) =>
        {
            _result = BillboardResult.FromDismiss();
            AnimateOut();
        };

        if (config.EffectiveTimeout > 0)
        {
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(config.EffectiveTimeout)
            };
            _timer.Tick += (_, _) =>
            {
                _timer.Stop();
                _result = BillboardResult.FromTimeout();
                AnimateOut();
            };
        }

        var work = ScreenHelper.GetPrimaryWorkArea();
        if (modern)
        {
            ShowScrim(work);
            SourceInitialized += (_, _) =>
                NativeFrame.Apply(new System.Windows.Interop.WindowInteropHelper(this).Handle, _frameBorder);
            // Centre until the first frame; later size changes (an inline message wrapping) grow the dialog
            // downwards instead of making it jump, and only keep its bottom edge on screen.
            var shown = false;
            SizeChanged += (_, _) =>
            {
                Left = work.Left + (work.Width - ActualWidth) / 2;
                Top = shown
                    ? Math.Max(work.Top, Math.Min(Top, work.Bottom - ActualHeight))
                    : work.Top + (work.Height - ActualHeight) / 2;
            };
            Closed += (_, _) => _scrim?.Close();
            ContentRendered += (_, _) =>
            {
                shown = true;
                _timer?.Start();
            };
        }
        else
        {
            // Hide all content before the window is positioned
            Backdrop.Opacity = 0;
            ModalContainer.Opacity = 0;

            // Size to work area immediately (avoids resize flash)
            Left = work.Left;
            Top = work.Top;
            Width = work.Width;
            Height = work.Height;

            // Animate in once layout is done; start timeout after animation completes
            ContentRendered += (_, _) => AnimateIn();
        }

        // Keyboard accessibility
        PreviewKeyDown += OnPreviewKeyDown;
    }

    // A separate window dims the desktop (and a click on it dismisses), so the dialog itself stays opaque.
    private void ShowScrim(Rect work)
    {
        _scrim = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = new SolidColorBrush(Color.FromArgb(0x40, 0, 0, 0)),
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            ResizeMode = ResizeMode.NoResize,
            Left = work.Left,
            Top = work.Top,
            Width = work.Width,
            Height = work.Height,
            Opacity = 0
        };
        _scrim.MouseDown += (_, _) =>
        {
            _result = BillboardResult.FromDismiss();
            AnimateOut();
        };
        _scrim.Show();
        _scrim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(250)));
        Owner = _scrim;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _result = BillboardResult.FromDismiss();
            AnimateOut();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            // Activate the primary button (Tag=0) if one exists
            if (Card.ActivatePrimary())
                e.Handled = true;
        }
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        // Click on backdrop (outside modal card) dismisses
        var hit = e.OriginalSource as DependencyObject;
        if (hit != null && !IsDescendantOf(hit, ModalContainer))
        {
            _result = BillboardResult.FromDismiss();
            AnimateOut();
        }
    }

    private static bool IsDescendantOf(DependencyObject child, DependencyObject parent)
    {
        var current = child;
        while (current != null)
        {
            if (current == parent) return true;
            current = VisualTreeHelper.GetParent(current);
        }
        return false;
    }

    private void AnimateIn()
    {
        // Fade in backdrop (already at Opacity=0 from constructor)
        var backdropFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));
        Backdrop.BeginAnimation(OpacityProperty, backdropFade);

        // Scale in card (already at Opacity=0 from constructor)
        var scaleTransform = new ScaleTransform(0.92, 0.92);
        ModalContainer.RenderTransform = scaleTransform;
        ModalContainer.RenderTransformOrigin = new Point(0.5, 0.5);

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(350);

        var scaleX = new DoubleAnimation(0.92, 1, duration) { EasingFunction = ease };
        var scaleY = new DoubleAnimation(0.92, 1, duration) { EasingFunction = ease };
        var cardFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));

        scaleX.Completed += (_, _) => { if (!_closing) _timer?.Start(); };
        scaleTransform.BeginAnimation(ScaleTransform.ScaleXProperty, scaleX);
        scaleTransform.BeginAnimation(ScaleTransform.ScaleYProperty, scaleY);
        ModalContainer.BeginAnimation(OpacityProperty, cardFade);
    }

    private void AnimateOut()
    {
        _closing = true;
        _timer?.Stop();
        if (_modern)
        {
            Close();
            return;
        }

        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
        fadeOut.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fadeOut);
    }
}
