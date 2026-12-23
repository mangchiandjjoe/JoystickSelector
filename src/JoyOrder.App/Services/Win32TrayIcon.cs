using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace JoyOrder.App.Services;

/// <summary>
/// Direct Win32 Shell_NotifyIconW tray icon host using a non-message-only hidden WPF HwndSource
/// so TaskbarCreated broadcasts work, multi-DPI .ico icons render crisply, and Shell_NotifyIconW
/// success/failure is verified rather than silently swallowed.
/// </summary>
public sealed class Win32TrayIcon : IDisposable
{
    private const int WM_USER = 0x0400;
    private const int WM_TRAYCALLBACK = WM_USER + 0x101;
    private const int WM_LBUTTONDBLCLK = 0x0203;
    private const int WM_RBUTTONUP = 0x0205;
    private const int WM_CONTEXTMENU = 0x007B;

    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;

    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;
    private const uint NIF_INFO = 0x00000010;

    private const uint NIIF_INFO = 0x00000001;

    private const uint TrayIconId = 1;

    private readonly HwndSource _hwndSource;
    private readonly uint _taskbarCreatedMsg;
    private Icon _icon;
    private string _tooltip;
    private bool _disposed;

    public bool IsRegistered { get; private set; }
    public int LastWin32Error { get; private set; }
    public Forms.ContextMenuStrip? ContextMenu { get; set; }

    public event EventHandler? DoubleClicked;

    public Win32TrayIcon(Icon icon, string tooltip)
    {
        _icon = icon;
        _tooltip = Truncate(tooltip, 127);

        // Must be a top-level (Parent = IntPtr.Zero), NOT HWND_MESSAGE, to receive TaskbarCreated broadcasts
        var parameters = new HwndSourceParameters("JoystickSelectorTrayHost")
        {
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
            WindowStyle = 0,
            ExtendedWindowStyle = 0x00000080, // WS_EX_TOOLWINDOW
            ParentWindow = IntPtr.Zero
        };
        _hwndSource = new HwndSource(parameters);
        _hwndSource.AddHook(WndProc);

        _taskbarCreatedMsg = RegisterWindowMessageW("TaskbarCreated");

        RegisterIcon();
    }

    public bool RegisterIcon()
    {
        if (_disposed) return false;

        var data = CreateData(NIF_MESSAGE | NIF_ICON | NIF_TIP);
        bool ok = Shell_NotifyIconW(NIM_ADD, ref data);
        if (!ok)
        {
            // If already registered (e.g., after partial recovery), try NIM_MODIFY
            ok = Shell_NotifyIconW(NIM_MODIFY, ref data);
        }
        LastWin32Error = ok ? 0 : Marshal.GetLastWin32Error();
        IsRegistered = ok;
        return ok;
    }

    public void UpdateTooltip(string tooltip)
    {
        if (_disposed) return;
        _tooltip = Truncate(tooltip, 127);
        if (!IsRegistered) return;
        var data = CreateData(NIF_TIP);
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    public void ShowBalloon(string title, string message)
    {
        if (_disposed || !IsRegistered) return;
        var data = CreateData(NIF_INFO);
        data.szInfoTitle = Truncate(title, 63);
        data.szInfo = Truncate(message, 255);
        data.dwInfoFlags = NIIF_INFO;
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    private NOTIFYICONDATAW CreateData(uint flags)
    {
        return new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _hwndSource.Handle,
            uID = TrayIconId,
            uFlags = flags,
            uCallbackMessage = WM_TRAYCALLBACK,
            hIcon = _icon.Handle,
            szTip = _tooltip,
            szInfo = string.Empty,
            szInfoTitle = string.Empty
        };
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_taskbarCreatedMsg != 0 && (uint)msg == _taskbarCreatedMsg)
        {
            RegisterIcon();
            handled = true;
            return IntPtr.Zero;
        }

        if (msg == WM_TRAYCALLBACK)
        {
            int mouseMsg = (int)(lParam.ToInt64() & 0xFFFF);
            if (mouseMsg == WM_RBUTTONUP || mouseMsg == WM_CONTEXTMENU)
            {
                ShowContextMenuAtCursor();
                handled = true;
            }
            else if (mouseMsg == WM_LBUTTONDBLCLK)
            {
                DoubleClicked?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    private void ShowContextMenuAtCursor()
    {
        if (ContextMenu == null) return;

        // Required by Windows so clicking outside the popup closes it cleanly
        SetForegroundWindow(_hwndSource.Handle);

        if (GetCursorPos(out var pt))
        {
            ContextMenu.Show(pt.X, pt.Y);
        }
        else
        {
            ContextMenu.Show(Forms.Control.MousePosition);
        }

        // Per MSDN Q135788: post a benign message after showing context menu from tray
        PostMessageW(_hwndSource.Handle, 0, IntPtr.Zero, IntPtr.Zero);
    }

    private static string Truncate(string s, int maxLen) =>
        string.IsNullOrEmpty(s) ? string.Empty : (s.Length <= maxLen ? s : s[..maxLen]);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (IsRegistered)
        {
            var data = CreateData(0);
            Shell_NotifyIconW(NIM_DELETE, ref data);
            IsRegistered = false;
        }

        _hwndSource.RemoveHook(WndProc);
        _hwndSource.Dispose();
        _icon.Dispose();
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;
        public uint dwState;
        public uint dwStateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;
        public uint uTimeoutOrVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
