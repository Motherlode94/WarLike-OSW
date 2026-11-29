using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WarLikeOSW.Core;

namespace WarLikeOSW;

/// <summary>
/// Fournit l'icône Windows d'un raccourci. Sans paramètre : l'image (ou rien).
/// Avec un paramètre : la visibilité de la pastille de remplacement (visible s'il n'y a pas d'icône).
/// Les icônes sont lues à la demande, uniquement pour les lignes affichées, puis gardées en mémoire.
/// </summary>
public sealed class IconConverter : IValueConverter
{
    private static readonly Dictionary<string, ImageSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static void ClearCache() => Cache.Clear();

    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        ImageSource? icon = value is string target ? Load(target) : null;
        if (parameter is null) return icon;
        return icon is null ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => Binding.DoNothing;

    private static ImageSource? Load(string target)
    {
        if (Cache.TryGetValue(target, out ImageSource? cached)) return cached;
        ImageSource? icon = null;
        try
        {
            if (StartMenuScanner.IsShortcut(target) && File.Exists(target)) icon = Extract(target);
        }
        catch (Exception)
        {
            icon = null; // une icône illisible ne doit jamais empêcher l'affichage de la liste
        }
        Cache[target] = icon;
        return icon;
    }

    private static ImageSource? Extract(string path)
    {
        var info = new SHFILEINFO();
        IntPtr result = SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), SHGFI_ICON | SHGFI_LARGEICON);
        if (result == IntPtr.Zero || info.hIcon == IntPtr.Zero) return null;
        try
        {
            BitmapSource source = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DestroyIcon(info.hIcon);
        }
    }

    private const uint SHGFI_ICON = 0x100;
    private const uint SHGFI_LARGEICON = 0x0;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
