using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using JoyOrder.App.Services;
using JoyOrder.App.ViewModels;
using JoyOrder.App.Views;
using Forms = System.Windows.Forms;

namespace JoyOrder.App;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Local\JoystickSelector_SingleInstance_Mutex_v1";
    private const string WakeEventName = @"Local\JoystickSelector_ShowWindow_Event_v1";

    private Mutex? _singleInstanceMutex;
    private EventWaitHandle? _wakeEvent;
    private CancellationTokenSource? _wakeCts;

    private Win32TrayIcon? _trayIcon;
    private Forms.ContextMenuStrip? _trayMenu;
    private DispatcherTimer? _trayRetryTimer;
    private MainViewModel? _viewModel;
    private MainWindow? _mainWindow;
    private LogViewerWindow? _logViewerWindow;
    private bool _shownTrayBalloonOnce;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        Forms.Application.EnableVisualStyles();

        DispatcherUnhandledException += (_, exArgs) =>
        {
            ReportFatalError("UI Error", exArgs.Exception);
            exArgs.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, exArgs) =>
        {
            if (exArgs.ExceptionObject is Exception ex)
                ReportFatalError("Fatal Error", ex);
        };

        try
        {
            InitializeApplication(e.Args);
        }
        catch (Exception ex)
        {
            ReportFatalError("JoystickSelector Startup Error", ex);
            Shutdown(1);
        }
    }

    private void InitializeApplication(string[] args)
    {
        _singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            try
            {
                using var ev = EventWaitHandle.OpenExisting(WakeEventName);
                ev.Set();
            }
            catch { }
            Shutdown();
            return;
        }

        _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, WakeEventName);
        _wakeCts = new CancellationTokenSource();
        StartWakeListener(_wakeCts.Token);

        var profileStore = new ProfileStore();
        var enumerator = new JoystickEnumerator();
        var deploymentService = new ProxyDeploymentService();

        _viewModel = new MainViewModel(profileStore, enumerator, deploymentService);
        _viewModel.LoadAndInitialize();
        _viewModel.RequestOpenLogViewer += (_, _) => Dispatcher.Invoke(ShowLogViewerWindow);
        _viewModel.RequestElevateAsAdmin += (_, targetDir) => Dispatcher.Invoke(() => PromptRestartAsAdmin(targetDir));

        _mainWindow = new MainWindow(_viewModel);
        _mainWindow.MinimizedToTray += (_, _) =>
        {
            if (!_shownTrayBalloonOnce && _trayIcon != null && _trayIcon.IsRegistered)
            {
                _shownTrayBalloonOnce = true;
                var loc = LocalizationService.Instance;
                _trayIcon.ShowBalloon(loc["TrayBalloonTitle"], loc["TrayBalloonBody"]);
            }
        };

        InitializeSystemTray();
        _viewModel.ProfilesChanged += (_, _) => Dispatcher.Invoke(() =>
        {
            RebuildTrayMenu();
            UpdateTrayStatusText();
        });
        LocalizationService.Instance.LanguageChanged += (_, _) => Dispatcher.Invoke(() =>
        {
            RebuildTrayMenu();
            UpdateTrayStatusText();
            _trayIcon?.UpdateTooltip(LocalizationService.Instance["TrayTooltip"]);
        });

        bool startMinimized = args.Any(a =>
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-m", StringComparison.OrdinalIgnoreCase));

        if (!startMinimized)
        {
            ShowMainWindow();
        }
    }

    private void InitializeSystemTray()
    {
        _trayMenu = new Forms.ContextMenuStrip();
        RebuildTrayMenu();

        var icon = TrayIconGenerator.LoadTrayIcon();
        _trayIcon = new Win32TrayIcon(icon, LocalizationService.Instance["TrayTooltip"])
        {
            ContextMenu = _trayMenu
        };
        _trayIcon.DoubleClicked += (_, _) => Dispatcher.Invoke(ShowMainWindow);

        UpdateTrayStatusText();

        if (!_trayIcon.IsRegistered)
        {
            _trayRetryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            _trayRetryTimer.Tick += (_, _) =>
            {
                if (_trayIcon != null && _trayIcon.RegisterIcon())
                {
                    _trayRetryTimer.Stop();
                    UpdateTrayStatusText();
                }
            };
            _trayRetryTimer.Start();
        }
    }

    private void UpdateTrayStatusText()
    {
        if (_viewModel == null || _trayIcon == null) return;
        var loc = LocalizationService.Instance;
        _viewModel.TrayStatusText = _trayIcon.IsRegistered
            ? loc["TrayStatusRegistered"]
            : loc.Format("TrayStatusRetryingFmt", _trayIcon.LastWin32Error);
    }

    private void RebuildTrayMenu()
    {
        if (_trayMenu == null || _viewModel == null) return;
        var loc = LocalizationService.Instance;

        _trayMenu.Items.Clear();

        var openItem = new Forms.ToolStripMenuItem(loc["TrayMenuOpen"])
        {
            Font = new Font(_trayMenu.Font, System.Drawing.FontStyle.Bold)
        };
        openItem.Click += (_, _) => Dispatcher.Invoke(ShowMainWindow);
        _trayMenu.Items.Add(openItem);

        var addItem = new Forms.ToolStripMenuItem(loc["TrayMenuAddExe"]);
        addItem.Click += (_, _) => Dispatcher.Invoke(() =>
        {
            ShowMainWindow();
            _viewModel.AddBinaryCommand.Execute(null);
        });
        _trayMenu.Items.Add(addItem);

        _trayMenu.Items.Add(new Forms.ToolStripSeparator());

        var appsMenu = new Forms.ToolStripMenuItem(loc.Format("TrayMenuAppsFmt", _viewModel.Profiles.Count));
        if (_viewModel.Profiles.Count == 0)
        {
            var emptyItem = new Forms.ToolStripMenuItem(loc["TrayMenuNoApps"]) { Enabled = false };
            appsMenu.DropDownItems.Add(emptyItem);
        }
        else
        {
            foreach (var profile in _viewModel.Profiles)
            {
                var p = profile;
                var appItem = new Forms.ToolStripMenuItem($"{p.ExeName} ({p.StatusSummary})");

                var toggleItem = new Forms.ToolStripMenuItem(p.Enabled ? loc["TrayMenuDisable"] : loc["TrayMenuEnable"])
                {
                    Checked = p.Enabled
                };
                toggleItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.ToggleProfileEnabled(p));
                appItem.DropDownItems.Add(toggleItem);

                var launchItem = new Forms.ToolStripMenuItem(loc["TrayMenuLaunch"])
                {
                    Enabled = p.ExeExists
                };
                launchItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.LaunchProfile(p));
                appItem.DropDownItems.Add(launchItem);

                var editItem = new Forms.ToolStripMenuItem(loc["TrayMenuEdit"]);
                editItem.Click += (_, _) => Dispatcher.Invoke(() =>
                {
                    _viewModel.SelectedProfile = p;
                    ShowMainWindow();
                });
                appItem.DropDownItems.Add(editItem);

                appsMenu.DropDownItems.Add(appItem);
            }
        }
        _trayMenu.Items.Add(appsMenu);

        var refreshItem = new Forms.ToolStripMenuItem(loc["TrayMenuRefresh"]);
        refreshItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.RefreshConnectedDevices(showStatus: true));
        _trayMenu.Items.Add(refreshItem);

        var logItem = new Forms.ToolStripMenuItem(loc["TrayMenuViewLog"]);
        logItem.Click += (_, _) => Dispatcher.Invoke(ShowLogViewerWindow);
        _trayMenu.Items.Add(logItem);

        _trayMenu.Items.Add(new Forms.ToolStripSeparator());

        var backupItem = new Forms.ToolStripMenuItem(loc["TrayMenuBackup"]);
        backupItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.ExportBackupDialog());
        _trayMenu.Items.Add(backupItem);

        var restoreItem = new Forms.ToolStripMenuItem(loc["TrayMenuRestore"]);
        restoreItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.ImportBackupDialog());
        _trayMenu.Items.Add(restoreItem);

        // Language submenu
        var langMenu = new Forms.ToolStripMenuItem(loc["TrayMenuLanguage"]);
        foreach (var lang in _viewModel.AvailableLanguages)
        {
            var l = lang;
            var langItem = new Forms.ToolStripMenuItem(l.DisplayName)
            {
                Checked = string.Equals(l.Code, LocalizationService.Instance.CurrentLanguage, StringComparison.OrdinalIgnoreCase)
            };
            langItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.SetLanguageByCode(l.Code));
            langMenu.DropDownItems.Add(langItem);
        }
        _trayMenu.Items.Add(langMenu);

        var startupItem = new Forms.ToolStripMenuItem(loc["TrayMenuStartup"])
        {
            Checked = _viewModel.RunAtStartup
        };
        startupItem.Click += (_, _) => Dispatcher.Invoke(() => _viewModel.RunAtStartup = !_viewModel.RunAtStartup);
        _trayMenu.Items.Add(startupItem);

        _trayMenu.Items.Add(new Forms.ToolStripSeparator());

        var exitItem = new Forms.ToolStripMenuItem(loc["TrayMenuExit"]);
        exitItem.Click += (_, _) => Dispatcher.Invoke(ExitApplication);
        _trayMenu.Items.Add(exitItem);
    }

    private void ShowMainWindow()
    {
        if (_mainWindow == null) return;
        if (!_mainWindow.IsVisible)
        {
            _mainWindow.Show();
        }
        if (_mainWindow.WindowState == WindowState.Minimized)
        {
            _mainWindow.WindowState = WindowState.Normal;
        }
        _mainWindow.Activate();
        _mainWindow.Topmost = true;
        _mainWindow.Topmost = false;
        _mainWindow.Focus();
    }

    private void ShowLogViewerWindow()
    {
        if (_viewModel == null) return;

        if (_logViewerWindow != null)
        {
            _logViewerWindow.Close();
            _logViewerWindow = null;
        }

        _logViewerWindow = new LogViewerWindow(
            _viewModel.SelectedProfile,
            _viewModel.SettingsDirectory,
            () => _viewModel.EnableDebugLogAndApplyForSelected());

        if (_mainWindow != null && _mainWindow.IsVisible)
        {
            _logViewerWindow.Owner = _mainWindow;
        }
        _logViewerWindow.Closed += (_, _) => _logViewerWindow = null;
        _logViewerWindow.Show();
        _logViewerWindow.Activate();
    }

    private void PromptRestartAsAdmin(string targetDir)
    {
        var loc = LocalizationService.Instance;
        var choice = System.Windows.MessageBox.Show(
            loc.Format("PromptElevateBody", targetDir),
            loc["PromptElevateTitle"],
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (choice != MessageBoxResult.Yes)
            return;

        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath))
            return;

        try
        {
            _viewModel?.SaveSettingsOnly();
            try
            {
                _singleInstanceMutex?.ReleaseMutex();
                _singleInstanceMutex?.Dispose();
                _singleInstanceMutex = null;
            }
            catch { }

            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = true,
                Verb = "runas"
            };
            System.Diagnostics.Process.Start(psi);
            ExitApplication();
        }
        catch { }
    }

    private void ExitApplication()
    {
        _viewModel?.SaveSettingsOnly();
        if (_logViewerWindow != null)
        {
            _logViewerWindow.Close();
            _logViewerWindow = null;
        }
        if (_mainWindow != null)
        {
            _mainWindow.AllowClose = true;
            _mainWindow.Close();
        }
        Shutdown();
    }

    private void StartWakeListener(CancellationToken token)
    {
        Task.Run(() =>
        {
            var handles = new WaitHandle[] { _wakeEvent!, token.WaitHandle };
            while (!token.IsCancellationRequested)
            {
                int signaled = WaitHandle.WaitAny(handles);
                if (signaled == 0)
                {
                    Dispatcher.Invoke(ShowMainWindow);
                }
                else
                {
                    break;
                }
            }
        }, token);
    }

    private static void ReportFatalError(string title, Exception ex)
    {
        try
        {
            string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JoyOrder");
            Directory.CreateDirectory(logDir);
            File.AppendAllText(Path.Combine(logDir, "error.log"), $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {title}\r\n{ex}\r\n\r\n");
        }
        catch { }

        try
        {
            System.Windows.MessageBox.Show(
                $"{title}\n\n{ex.Message}",
                "JoystickSelector Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch { }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _trayRetryTimer?.Stop();
            _wakeCts?.Cancel();
            _wakeEvent?.Dispose();
            _trayIcon?.Dispose();
            _trayMenu?.Dispose();
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();
        }
        catch { }

        base.OnExit(e);
    }
}
