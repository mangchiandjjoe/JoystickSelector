using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using JoyOrder.App.Models;
using JoyOrder.App.Services;

namespace JoyOrder.App.Views;

public partial class LogViewerWindow : Window
{
    private sealed record LogSourceItem(string Label, string FilePath, bool IsProxyLog)
    {
        public override string ToString() => Label;
    }

    private readonly AppProfile? _profile;
    private readonly Action? _enableDebugCallback;
    private readonly string _appErrorLogPath;
    private readonly DispatcherTimer _refreshTimer;
    private string _lastContent = string.Empty;

    public LogViewerWindow(AppProfile? profile, string appSettingsDir, Action? enableDebugCallback)
    {
        InitializeComponent();
        _profile = profile;
        _enableDebugCallback = enableDebugCallback;
        _appErrorLogPath = Path.Combine(appSettingsDir, "error.log");

        try
        {
            using var icon = TrayIconGenerator.LoadWindowIcon();
            Icon = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }
        catch { }

        PopulateSources();

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _refreshTimer.Tick += (_, _) => LoadLogContent(scrollToEndIfChanged: true);
        _refreshTimer.Start();

        LocalizationService.Instance.LanguageChanged += OnLanguageChanged;
        Closed += (_, _) =>
        {
            _refreshTimer.Stop();
            LocalizationService.Instance.LanguageChanged -= OnLanguageChanged;
        };

        LoadLogContent(scrollToEndIfChanged: true);
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        int prevIdx = LogSourceCombo.SelectedIndex;
        PopulateSources();
        if (prevIdx >= 0 && prevIdx < LogSourceCombo.Items.Count)
            LogSourceCombo.SelectedIndex = prevIdx;
        LoadLogContent(scrollToEndIfChanged: false);
    }

    private void PopulateSources()
    {
        var loc = LocalizationService.Instance;
        LogSourceCombo.Items.Clear();

        if (_profile != null && !string.IsNullOrWhiteSpace(_profile.DirectoryPath))
        {
            string proxyLogPath = Path.Combine(_profile.DirectoryPath, "joyorder_debug.log");
            LogSourceCombo.Items.Add(new LogSourceItem(
                $"{loc["LogSourceProxy"]} — {_profile.ExeName}",
                proxyLogPath,
                IsProxyLog: true));
        }

        LogSourceCombo.Items.Add(new LogSourceItem(
            loc["LogSourceApp"],
            _appErrorLogPath,
            IsProxyLog: false));

        if (LogSourceCombo.Items.Count > 0)
        {
            LogSourceCombo.SelectedIndex = 0;
        }
    }

    private LogSourceItem? CurrentSource => LogSourceCombo.SelectedItem as LogSourceItem;

    private void LoadLogContent(bool scrollToEndIfChanged)
    {
        var loc = LocalizationService.Instance;
        var src = CurrentSource;
        if (src == null) return;

        LogPathText.Text = src.FilePath;
        DebugDisabledBanner.Visibility = (src.IsProxyLog && _profile != null && !_profile.EnableDebugLog)
            ? Visibility.Visible
            : Visibility.Collapsed;

        string text;
        int lineCount = 0;
        try
        {
            if (File.Exists(src.FilePath))
            {
                using var fs = new FileStream(src.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var sr = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                text = sr.ReadToEnd();
                lineCount = string.IsNullOrEmpty(text) ? 0 : text.Split('\n').Length;
            }
            else
            {
                text = loc["LogEmptyText"];
            }
        }
        catch (Exception ex)
        {
            text = $"Failed to read log file: {ex.Message}";
        }

        if (!string.Equals(text, _lastContent, StringComparison.Ordinal))
        {
            _lastContent = text;
            LogTextBox.Text = text;
            if (scrollToEndIfChanged)
            {
                LogTextBox.ScrollToEnd();
            }
        }

        FooterStatusText.Text = loc.Format("LogLinesFmt", lineCount, DateTime.Now.ToString("HH:mm:ss"));
    }

    private void LogSourceCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        _lastContent = string.Empty;
        LoadLogContent(scrollToEndIfChanged: true);
    }

    private void AutoRefreshCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_refreshTimer == null) return;
        if (AutoRefreshCheck.IsChecked == true)
            _refreshTimer.Start();
        else
            _refreshTimer.Stop();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        _lastContent = string.Empty;
        LoadLogContent(scrollToEndIfChanged: true);
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Windows.Clipboard.SetText(LogTextBox.Text ?? string.Empty);
            FooterStatusText.Text = LocalizationService.Instance["LogCopiedMsg"];
        }
        catch { }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        var src = CurrentSource;
        if (src == null) return;
        try
        {
            if (File.Exists(src.FilePath))
            {
                using var fs = new FileStream(src.FilePath, FileMode.Truncate, FileAccess.Write, FileShare.ReadWrite);
            }
            _lastContent = string.Empty;
            LoadLogContent(scrollToEndIfChanged: false);
            FooterStatusText.Text = LocalizationService.Instance["LogClearedMsg"];
        }
        catch (Exception ex)
        {
            FooterStatusText.Text = ex.Message;
        }
    }

    private void OpenFolderButton_Click(object sender, RoutedEventArgs e)
    {
        var src = CurrentSource;
        if (src == null) return;
        string? dir = Path.GetDirectoryName(src.FilePath);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
            }
            catch { }
        }
    }

    private void EnableDebugLogButton_Click(object sender, RoutedEventArgs e)
    {
        _enableDebugCallback?.Invoke();
        LoadLogContent(scrollToEndIfChanged: false);
    }
}
