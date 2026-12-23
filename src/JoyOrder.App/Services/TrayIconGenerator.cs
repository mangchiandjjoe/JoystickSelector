using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace JoyOrder.App.Services;

public static class TrayIconGenerator
{
    private const string EmbeddedIconResource = "JoyOrder.Assets.joyorder.ico";

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    private const int SM_CXSMICON = 49;
    private const int SM_CYSMICON = 50;

    /// <summary>
    /// Loads the embedded multi-resolution joyorder.ico at the exact OS system-tray small-icon DPI size.
    /// </summary>
    public static Icon LoadTrayIcon()
    {
        int cx = Math.Max(16, GetSystemMetrics(SM_CXSMICON));
        int cy = Math.Max(16, GetSystemMetrics(SM_CYSMICON));
        return LoadEmbeddedIcon(cx, cy);
    }

    public static Icon LoadWindowIcon()
    {
        return LoadEmbeddedIcon(32, 32);
    }

    public static Icon LoadEmbeddedIcon(int width, int height)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedIconResource);
        if (stream != null)
        {
            using var baseIcon = new Icon(stream);
            return new Icon(baseIcon, new Size(width, height));
        }

        // Fallback if resource somehow missing in tests
        return (Icon)SystemIcons.Application.Clone();
    }
}
