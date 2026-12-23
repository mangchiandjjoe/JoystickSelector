using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using JoyOrder.App.Models;
using JoyOrder.App.Services;
using JoyOrder.App.ViewModels;

namespace JoyOrder.App.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _boundsSaveTimer;
    private bool _pendingMaximize;
    private bool _isLoaded;

    public bool AllowClose { get; set; }
    public event EventHandler? MinimizedToTray;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;

        _boundsSaveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
        _boundsSaveTimer.Tick += (_, _) =>
        {
            _boundsSaveTimer.Stop();
            SaveWindowBounds();
        };

        try
        {
            using var icon = TrayIconGenerator.LoadWindowIcon();
            Icon = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }
        catch { }

        UpdateWindowTitle();
        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
        Closed += (_, _) => LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;

        RestoreWindowBounds(_viewModel.MainWindowBounds);

        Loaded += (_, _) =>
        {
            _isLoaded = true;
            if (_pendingMaximize)
            {
                _pendingMaximize = false;
                WindowState = WindowState.Maximized;
            }
        };

        LocationChanged += (_, _) => ScheduleBoundsSave();
        SizeChanged += (_, _) => ScheduleBoundsSave();
        StateChanged += (_, _) => ScheduleBoundsSave();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => UpdateWindowTitle();

    private void UpdateWindowTitle()
    {
        var ver = Assembly.GetExecutingAssembly().GetName().Version;
        string verText = ver != null ? $"v{ver.Major}.{ver.Minor}.{Math.Max(0, ver.Build)}" : string.Empty;
        string rawTitle = LocalizationService.Instance["AppTitle"];
        if (!string.IsNullOrEmpty(verText) && rawTitle.StartsWith("JoystickSelector ", StringComparison.Ordinal))
        {
            Title = $"JoystickSelector {verText} {rawTitle["JoystickSelector ".Length..]}";
        }
        else if (!string.IsNullOrEmpty(verText))
        {
            Title = $"{rawTitle} ({verText})";
        }
        else
        {
            Title = rawTitle;
        }
    }

    private void RestoreWindowBounds(WindowBounds? bounds)
    {
        if (bounds == null) return;
        if (!IsFinite(bounds.Left) || !IsFinite(bounds.Top) || !IsFinite(bounds.Width) || !IsFinite(bounds.Height))
            return;

        double width = Math.Max(MinWidth, bounds.Width > 0 ? bounds.Width : Width);
        double height = Math.Max(MinHeight, bounds.Height > 0 ? bounds.Height : Height);

        double vsLeft = SystemParameters.VirtualScreenLeft;
        double vsTop = SystemParameters.VirtualScreenTop;
        double vsRight = vsLeft + SystemParameters.VirtualScreenWidth;
        double vsBottom = vsTop + SystemParameters.VirtualScreenHeight;

        // Ensure a reasonable portion of the window (especially title bar) is visible on a connected monitor
        bool isVisible =
            bounds.Left >= vsLeft - width + 120 &&
            bounds.Left <= vsRight - 120 &&
            bounds.Top >= vsTop - 20 &&
            bounds.Top <= vsBottom - 80;

        if (!isVisible)
        {
            // Keep restored size but re-center on primary screen if monitor layout changed
            Width = width;
            Height = height;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            _pendingMaximize = bounds.IsMaximized;
            return;
        }

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = bounds.Left;
        Top = bounds.Top;
        Width = width;
        Height = height;
        _pendingMaximize = bounds.IsMaximized;
    }

    private void ScheduleBoundsSave()
    {
        if (!_isLoaded || !IsVisible) return;
        if (WindowState == WindowState.Minimized) return;
        _boundsSaveTimer.Stop();
        _boundsSaveTimer.Start();
    }

    private void SaveWindowBounds()
    {
        if (!_isLoaded) return;

        bool isMaximized = WindowState == WindowState.Maximized;
        Rect rect = (WindowState == WindowState.Normal)
            ? new Rect(Left, Top, Width, Height)
            : RestoreBounds;

        if (rect.IsEmpty || !IsFinite(rect.Left) || !IsFinite(rect.Top) || !IsFinite(rect.Width) || !IsFinite(rect.Height))
            return;
        if (rect.Width <= 0 || rect.Height <= 0)
            return;

        _viewModel.MainWindowBounds = new WindowBounds
        {
            Left = rect.Left,
            Top = rect.Top,
            Width = rect.Width,
            Height = rect.Height,
            IsMaximized = isMaximized
        };
        _viewModel.SaveSettingsOnly();
    }

    private static bool IsFinite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);

    protected override void OnClosing(CancelEventArgs e)
    {
        _boundsSaveTimer.Stop();
        SaveWindowBounds();

        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            MinimizedToTray?.Invoke(this, EventArgs.Empty);
            return;
        }
        base.OnClosing(e);
    }

    private void Window_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop))
        {
            var files = e.Data.GetData(System.Windows.DataFormats.FileDrop) as string[];
            if (files != null && files.Any(f => string.Equals(Path.GetExtension(f), ".exe", StringComparison.OrdinalIgnoreCase)))
            {
                e.Effects = System.Windows.DragDropEffects.Copy;
                e.Handled = true;
                return;
            }
        }
        e.Effects = System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) return;
        var files = e.Data.GetData(System.Windows.DataFormats.FileDrop) as string[];
        if (files == null) return;

        foreach (var file in files)
        {
            if (string.Equals(Path.GetExtension(file), ".exe", StringComparison.OrdinalIgnoreCase))
            {
                _viewModel.AddOrSelectBinary(file);
            }
        }
    }
}
