using System;
using System.Windows;
using System.Windows.Interop;
using LISSTech.Billboard.Services;

namespace LISSTech.Billboard.Helpers;

public static class ScreenHelper
{
    public static Rect GetPrimaryWorkArea()
    {
        // SystemParameters.WorkArea is already in DIPs — no manual DPI conversion needed
        return SystemParameters.WorkArea;
    }

    public static void PositionBottomRight(Window window, double margin = 16)
    {
        var work = GetPrimaryWorkArea();
        window.Left = work.Right - window.Width - margin;
        window.Top = work.Bottom - window.Height - margin;
    }

    /// <summary>
    /// Work area (DIPs) of the monitor that currently holds the foreground window,
    /// or the primary work area when there is no foreground window or lookup fails.
    /// </summary>
    internal static Rect GetForegroundWorkArea(Window window)
    {
        var foreground = NativeMethods.GetForegroundWindow();
        if (foreground == IntPtr.Zero)
            return GetPrimaryWorkArea();

        var monitor = NativeMethods.MonitorFromWindow(foreground, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var info = new NativeMethods.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.MONITORINFO)) };
        if (monitor == IntPtr.Zero || !NativeMethods.GetMonitorInfo(monitor, ref info))
            return GetPrimaryWorkArea();

        var source = PresentationSource.FromVisual(window);
        var fromDevice = source?.CompositionTarget?.TransformFromDevice;
        if (fromDevice == null)
            return GetPrimaryWorkArea();

        var topLeft = fromDevice.Value.Transform(new Point(info.rcWork.Left, info.rcWork.Top));
        var bottomRight = fromDevice.Value.Transform(new Point(info.rcWork.Right, info.rcWork.Bottom));
        return new Rect(topLeft, bottomRight);
    }

    /// <summary>Bottom-right of the given work area; returns the bottom edge used as the vertical anchor.</summary>
    internal static double PositionBottomRight(Window window, Rect work, double margin = 16)
    {
        var (left, top) = ToastBehavior.BottomRight(work.Right, work.Bottom, window.ActualWidth, window.ActualHeight, margin);
        window.Left = left;
        window.Top = top;
        return work.Bottom - margin;
    }
}
