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

    public BillboardResult Result => _result ?? BillboardResult.FromDismiss();

    public ModalWindow(BillboardConfig config, ThemeMode theme = ThemeMode.Dark)
    {
        InitializeComponent();
        _config = config;
        Title = AppIdentity.WindowTitle(config);
        Icon = AppIdentity.WindowIconFor(config);
        SourceInitialized += (_, _) => AppIdentity.ApplyToWindow(new System.Windows.Interop.WindowInteropHelper(this).Handle);

        var modern = config.Design == BillboardDesign.Modern;
        Card = modern ? new ModernCard() : new NotificationCard();
        Card.IsModal = true;
        ModalContainer.Child = (UIElement)Card;

        var isDark = ThemeService.IsDark(theme);
        if (modern)
        {
            // The Modern card paints its own surface; it is a compact dialog, not the 1000 px classic card.
            ModalContainer.Width = 640;
            ModalContainer.CornerRadius = new CornerRadius(12);
            ModalContainer.Background = Brushes.Transparent;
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
            _result = BillboardResult.FromButton(e.Button, e.Index, Card.InputText);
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

        // Hide all content before the window is positioned
        Backdrop.Opacity = 0;
        ModalContainer.Opacity = 0;

        // Size to work area immediately (avoids resize flash)
        var work = ScreenHelper.GetPrimaryWorkArea();
        Left = work.Left;
        Top = work.Top;
        Width = work.Width;
        Height = work.Height;

        // Animate in once layout is done; start timeout after animation completes
        ContentRendered += (_, _) => AnimateIn();

        // Keyboard accessibility
        PreviewKeyDown += OnPreviewKeyDown;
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

        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(200));
        fadeOut.Completed += (_, _) => Close();
        BeginAnimation(OpacityProperty, fadeOut);
    }
}
