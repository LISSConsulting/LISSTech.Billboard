using System;
using System.Runtime.InteropServices;
using System.Windows.Media;

namespace LISSTech.Billboard.Helpers;

/// <summary>
/// Lets DWM draw the window frame of Modern surfaces: native rounded corners, border and shadow on
/// Windows 11. Windows 10 keeps square corners, with a 1 px border drawn by the card.
/// </summary>
internal static class NativeFrame
{
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWCP_ROUND = 2;
    private const int Windows11FirstBuild = 22000;

    private static bool? _rounded;

    /// <summary>True when DWM can round the corners of a top-level window (Windows 11, build 22000+).</summary>
    public static bool SupportsRoundedCorners => _rounded ??= IsRoundedCornersBuild(ReadBuildNumber());

    public static bool IsRoundedCornersBuild(int build) => build >= Windows11FirstBuild;

    public static void Apply(IntPtr hwnd, Color border)
    {
        if (hwnd == IntPtr.Zero)
            return;
        try
        {
            if (SupportsRoundedCorners)
            {
                var corners = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref corners, sizeof(int));

                // COLORREF is 0x00BBGGRR
                var colorRef = border.R | (border.G << 8) | (border.B << 16);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
            }

            // A 1 px frame extension is what gives a borderless top-level window the native shadow.
            var margins = new Margins { Left = 1, Right = 1, Top = 1, Bottom = 1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            System.Diagnostics.Debug.WriteLine($"Billboard: DWM frame unavailable: {ex.Message}");
        }
    }

    private static int ReadBuildNumber()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            return int.TryParse(key?.GetValue("CurrentBuildNumber") as string, out var build) ? build : 0;
        }
        catch
        {
            return 0;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Margins
    {
        public int Left, Right, Top, Bottom;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("dwmapi.dll")]
    private static extern int DwmExtendFrameIntoClientArea(IntPtr hwnd, ref Margins margins);
}
