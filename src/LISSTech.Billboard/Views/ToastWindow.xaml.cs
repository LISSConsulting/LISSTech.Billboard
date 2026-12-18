using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using LISSTech.Billboard.Controls;
using LISSTech.Billboard.Helpers;
using LISSTech.Billboard.Services;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Views;

public partial class ToastWindow : Window
{
    private readonly BillboardConfig _config;
    private readonly IBillboardCard Card;
    private TimeSpan _countdownTotal = TimeSpan.FromSeconds(1);
    private const double ScreenMargin = 16;
    private readonly DispatcherTimer? _timer;
    private DispatcherTimer? _releaseTopmostTimer;
    private DispatcherTimer? _raiseTopmostTimer;
    private DispatcherTimer? _countdownTimer;
    private ToastBehavior.TopmostPlan _topmostPlan;
    private NativeMethods.WinEventDelegate? _foregroundCallback;
    private IntPtr _foregroundHook;
    private string? _lastCountdownText;
    private double _anchorBottom = double.NaN;
    private bool _raised;
    private readonly bool _modern;
    private Color _frameBorder;
    private readonly uint _ownProcessId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    private BillboardResult? _result;
    private bool _closing;

    public BillboardResult Result => _result ?? BillboardResult.FromDismiss();

    public ToastWindow(BillboardConfig config, ThemeMode theme = ThemeMode.Dark)
    {
        InitializeComponent();
        _config = config;

        var modern = config.Design == BillboardDesign.Modern;
        Card = modern ? new ModernCard() : new NotificationCard { IsModal = false };
        CardBorder.Child = (UIElement)Card;

        var isDark = ThemeService.IsDark(theme);
        _modern = modern;
        if (modern)
        {
            // Modern is a solid, opaque window: no see-through layered window, no custom rounding.
            // DWM rounds the corners and draws the border and shadow (Windows 11); Windows 10 stays square
            // with a 1 px border drawn by the card.
            var palette = ModernPalette.For(isDark, config.Type);
            _frameBorder = palette.CardBorder;
            AllowsTransparency = false;
            Background = new SolidColorBrush(palette.Surface);
            CardBorder.CornerRadius = new CornerRadius(0);
            CardBorder.Background = new SolidColorBrush(palette.Surface);
            ((ModernCard)Card).DrawsBorder = !NativeFrame.SupportsRoundedCorners;
        }
        else
        {
            CardBorder.Background = FindResource($"Card.Background.{theme}") as Brush ??
                (isDark
                    ? new SolidColorBrush(Color.FromArgb(0xEB, 0x1C, 0x1C, 0x26))
                    : new SolidColorBrush(Color.FromArgb(0xE0, 0xFF, 0xFF, 0xFF)));
        }

        Card.Config = config;
        Card.Theme = theme;

        Width = config.Width;
        // Content may grow up to the work area; the message scrolls only as a last resort.
        MaxHeight = ScreenHelper.GetPrimaryWorkArea().Height - 2 * ScreenMargin;
        ShowInTaskbar = config.ShowInTaskbar;
        Title = AppIdentity.WindowTitle(config);
        Icon = AppIdentity.WindowIconFor(config);

        _topmostPlan = ToastBehavior.PlanTopmost(config.TopmostSeconds, config.TopmostFrom, DateTime.UtcNow);
        Topmost = _topmostPlan.InitialTopmost;
        _raised = _topmostPlan.RaisedAtShow;

        if (config.CountdownTo.HasValue)
        {
            var left = ToastBehavior.ToUtc(config.CountdownTo.Value) - DateTime.UtcNow;
            if (left > _countdownTotal)
                _countdownTotal = left;
            UpdateCountdown();
        }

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

        // Position off-screen initially, then slide in
        Left = 10000; // Off-screen
        ContentRendered += (_, _) =>
        {
            if (config.Monitor == ToastMonitor.Foreground)
                _anchorBottom = ScreenHelper.PositionBottomRight(this, ScreenHelper.GetForegroundWorkArea(this));
            else
            {
                ScreenHelper.PositionBottomRight(this);
                _anchorBottom = ScreenHelper.GetPrimaryWorkArea().Bottom - ScreenMargin;
            }
            AnimateIn();
            StartTopmostBehavior();
            StartCountdown();
            if (config.FlashTaskbar)
                Flash(NativeMethods.FLASHW_TRAY, FlashCount);
        };

        // Growing or shrinking content (e.g. m:ss reflow) keeps the bottom edge anchored
        // when the toast was placed on a specific monitor.
        SizeChanged += (_, e) =>
        {
            if (!double.IsNaN(_anchorBottom) && e.HeightChanged && !_closing)
                Top = _anchorBottom - ActualHeight;
        };

        PreviewMouseDown += (_, _) => Flash(NativeMethods.FLASHW_STOP, 0);
        Closed += (_, _) => StopBehaviors();

        // Prevent toast from stealing focus via WS_EX_NOACTIVATE
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            AppIdentity.ApplyToWindow(hwnd);
            if (_modern)
                NativeFrame.Apply(hwnd, _frameBorder);
            if (config.Monitor == ToastMonitor.Foreground)
                MaxHeight = ScreenHelper.GetForegroundWorkArea(this).Height - 2 * ScreenMargin;
            var exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle | NativeMethods.WS_EX_NOACTIVATE);
        };

        // Keyboard accessibility
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void StartTopmostBehavior()
    {
        if (_topmostPlan.ReleaseAfter is { } releaseAfter)
            _releaseTopmostTimer = StartOneShot(releaseAfter, () => Topmost = false);

        if (_topmostPlan.RaiseAfter is { } raiseAfter)
            _raiseTopmostTimer = StartOneShot(raiseAfter, () =>
            {
                _raised = true;
                _releaseTopmostTimer?.Stop();
                Topmost = true;
                if (_config.FlashTaskbar)
                    Flash(NativeMethods.FLASHW_TRAY, FlashCount);
            });

        if (_config.ReleaseTopmostOnForeground)
        {
            // Keep the delegate rooted for the lifetime of the hook.
            _foregroundCallback = OnForegroundChanged;
            _foregroundHook = NativeMethods.SetWinEventHook(
                NativeMethods.EVENT_SYSTEM_FOREGROUND, NativeMethods.EVENT_SYSTEM_FOREGROUND,
                IntPtr.Zero, _foregroundCallback, 0, 0, NativeMethods.WINEVENT_OUTOFCONTEXT);
        }
    }

    private static DispatcherTimer StartOneShot(TimeSpan delay, Action action)
    {
        // DispatcherTimer intervals are limited to int.MaxValue milliseconds.
        var interval = delay.TotalMilliseconds > int.MaxValue ? TimeSpan.FromMilliseconds(int.MaxValue) : delay;
        var timer = new DispatcherTimer { Interval = interval };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            action();
        };
        timer.Start();
        return timer;
    }

    private void OnForegroundChanged(
        IntPtr hook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint thread, uint time)
    {
        if (_closing || hwnd == IntPtr.Zero)
            return;
        NativeMethods.GetWindowThreadProcessId(hwnd, out var processId);
        if (ToastBehavior.ShouldReleaseOnForeground(
                _config.ReleaseTopmostOnForeground, _raised, processId, _ownProcessId))
            Topmost = false;
    }

    private void StartCountdown()
    {
        if (!_config.CountdownTo.HasValue)
            return;
        // Poll faster than once a second and repaint only when the m:ss text changes,
        // so the display never drifts from the target instant.
        _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _countdownTimer.Tick += (_, _) => UpdateCountdown();
        _countdownTimer.Start();
    }

    private void UpdateCountdown()
    {
        var remaining = ToastBehavior.ToUtc(_config.CountdownTo!.Value) - DateTime.UtcNow;
        var text = ToastBehavior.FormatRemaining(remaining);
        if (text == _lastCountdownText)
            return;
        _lastCountdownText = text;
        Card.SetMessage(ToastBehavior.ApplyCountdown(_config.Message, remaining));
        Card.SetCountdown(text, ToastBehavior.RingFraction(remaining, _countdownTotal));
    }

    // Flash a few times, then leave the button highlighted until the user acts.
    private const uint FlashCount = 4;

    private void Flash(uint flags, uint count)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
            return;
        var info = new NativeMethods.FLASHWINFO
        {
            cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.FLASHWINFO)),
            hwnd = hwnd,
            dwFlags = flags,
            uCount = count,
            dwTimeout = 0
        };
        NativeMethods.FlashWindowEx(ref info);
    }

    private void StopBehaviors()
    {
        _releaseTopmostTimer?.Stop();
        _raiseTopmostTimer?.Stop();
        _countdownTimer?.Stop();
        if (_foregroundHook != IntPtr.Zero)
        {
            NativeMethods.UnhookWinEvent(_foregroundHook);
            _foregroundHook = IntPtr.Zero;
        }
    }

    private void OnPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Escape)
        {
            _result = BillboardResult.FromDismiss();
            AnimateOut();
            e.Handled = true;
        }
    }

    private void AnimateIn()
    {
        var targetLeft = Left;
        Left = targetLeft + 120;
        if (!_modern)
            Opacity = 0;   // the opaque Modern window cannot fade; it only slides

        var slideIn = new DoubleAnimation
        {
            To = targetLeft,
            Duration = TimeSpan.FromMilliseconds(400),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        slideIn.Completed += (_, _) => { if (!_closing) _timer?.Start(); };
        var fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(300));

        BeginAnimation(LeftProperty, slideIn);
        if (!_modern)
            BeginAnimation(OpacityProperty, fadeIn);
    }

    private void AnimateOut()
    {
        _closing = true;
        _timer?.Stop();

        var slideOut = new DoubleAnimation
        {
            To = Left + 120,
            Duration = TimeSpan.FromMilliseconds(300),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(250));
        if (_modern)
        {
            slideOut.Completed += (_, _) => Close();
            BeginAnimation(LeftProperty, slideOut);
            return;
        }

        fadeOut.Completed += (_, _) => Close();
        BeginAnimation(LeftProperty, slideOut);
        BeginAnimation(OpacityProperty, fadeOut);
    }
}
