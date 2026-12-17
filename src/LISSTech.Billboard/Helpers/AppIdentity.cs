using System;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Helpers;

/// <summary>
/// Taskbar identity: LISS icon, a stable AppUserModelID so buttons group under
/// "LISSTech.Billboard" (not ServiceUI, the console, or the hosting PowerShell), and the window title.
/// </summary>
internal static class AppIdentity
{
    public const string AppUserModelId = "LISSTech.Billboard";
    public const string DefaultBrand = "LISS Technologies";

    private static ImageSource? _icon;

    /// <summary>Caller-supplied icon when AppIconPath loads, otherwise the built-in LISS mark.</summary>
    public static ImageSource? WindowIconFor(BillboardConfig config)
    {
        if (!string.IsNullOrWhiteSpace(config.AppIconPath) && System.IO.File.Exists(config.AppIconPath))
        {
            try
            {
                var frame = BitmapFrame.Create(
                    new Uri(System.IO.Path.GetFullPath(config.AppIconPath), UriKind.Absolute),
                    BitmapCreateOptions.None,
                    BitmapCacheOption.OnLoad);
                frame.Freeze();
                return frame;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Billboard: failed to load app icon: {ex.Message}");
            }
        }
        return WindowIcon;
    }

    /// <summary>Multi-size (16-256 px) LISS mark for Window.Icon.</summary>
    public static ImageSource? WindowIcon
    {
        get
        {
            if (_icon != null)
                return _icon;
            try
            {
                var frame = BitmapFrame.Create(
                    new Uri("pack://application:,,,/LISSTech.Billboard;component/Assets/Brand/billboard.ico", UriKind.Absolute),
                    BitmapCreateOptions.None,
                    BitmapCacheOption.OnLoad);
                frame.Freeze();
                _icon = frame;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Billboard: failed to load window icon: {ex.Message}");
            }
            return _icon;
        }
    }

    /// <summary>Taskbar/Alt+Tab title, e.g. "LISS Technologies – Restart".</summary>
    public static string WindowTitle(BillboardConfig config) =>
        $"{(string.IsNullOrWhiteSpace(config.Branding?.Name) ? DefaultBrand : config.Branding!.Name)} \u2013 {config.Title}";

    /// <summary>Sets the process AppUserModelID. Safe to call once at host startup.</summary>
    public static void SetProcessAppUserModelId()
    {
        try { SetCurrentProcessExplicitAppUserModelID(AppUserModelId); }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Billboard: AppUserModelID failed: {ex.Message}"); }
    }

    /// <summary>
    /// Sets the AppUserModelID on one window, so in-process use (PowerShell module) groups under
    /// LISSTech.Billboard without changing the identity of the hosting process.
    /// </summary>
    public static void ApplyToWindow(IntPtr hwnd)
    {
        IntPtr value = IntPtr.Zero;
        IPropertyStore? store = null;
        try
        {
            var iid = typeof(IPropertyStore).GUID;
            if (SHGetPropertyStoreForWindow(hwnd, ref iid, out store) != 0 || store == null)
                return;

            value = Marshal.StringToCoTaskMemUni(AppUserModelId);
            var key = new PropertyKey { FormatId = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), PropertyId = 5 };
            var variant = new PropVariant { VarType = 31 /* VT_LPWSTR */, Pointer = value };
            store.SetValue(ref key, ref variant);
            store.Commit();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Billboard: window AppUserModelID failed: {ex.Message}");
        }
        finally
        {
            if (value != IntPtr.Zero)
                Marshal.FreeCoTaskMem(value);
            if (store != null)
                Marshal.ReleaseComObject(store);
        }
    }

    [DllImport("shell32.dll", SetLastError = false)]
    private static extern void SetCurrentProcessExplicitAppUserModelID(
        [MarshalAs(UnmanagedType.LPWStr)] string appId);

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(
        IntPtr hwnd, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore propertyStore);

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort VarType;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public IntPtr Pointer;
        public IntPtr Pointer2;
    }

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint count);
        void GetAt(uint index, out PropertyKey key);
        void GetValue(ref PropertyKey key, out PropVariant value);
        void SetValue(ref PropertyKey key, ref PropVariant value);
        void Commit();
    }
}
