using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using JoyOrder.App.Models;
using JoyOrder.App.Services;

namespace JoyOrder.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly ProfileStore _profileStore;
    private readonly JoystickEnumerator _enumerator;
    private readonly ProxyDeploymentService _deploymentService;

    private AppProfile? _selectedProfile;
    private JoystickDeviceEntry? _selectedDevice;
    private LanguageOption? _selectedLanguage;
    private string _selectedStorageFormat = "JSON";
    private string _statusMessage;
    private string _trayStatusText;
    private bool _hasUnsavedChanges;
    private bool _runAtStartup;
    private bool _suppressFormatSave;
    private bool _suppressEnabledSync;
    private List<JoystickDeviceEntry> _lastConnectedDevices = [];

    public ObservableCollection<AppProfile> Profiles { get; } = [];
    public IReadOnlyList<LanguageOption> AvailableLanguages => LocalizationService.Instance.AvailableLanguages;
    public IReadOnlyList<string> StorageFormats { get; } = ["JSON", "YAML"];

    public LanguageOption? SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value == null || Equals(_selectedLanguage, value)) return;
            _selectedLanguage = value;
            OnPropertyChanged();
            ApplyLanguage(value.Code, saveSettings: !_suppressFormatSave);
        }
    }

    public string SelectedStorageFormat
    {
        get => _selectedStorageFormat;
        set
        {
            string norm = string.Equals(value, "YAML", StringComparison.OrdinalIgnoreCase) ? "YAML" : "JSON";
            if (SetField(ref _selectedStorageFormat, norm) && !_suppressFormatSave)
            {
                SaveSettingsOnly(createAutoBackup: true);
                StatusMessage = LocalizationService.Instance.Format("MsgStorageFormatChangedFmt", norm);
                OnPropertyChanged(nameof(ConfigFilePath));
            }
        }
    }

    public AppProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            if (SetField(ref _selectedProfile, value))
            {
                SelectedDevice = null;
                if (value != null)
                {
                    MergeConnectedDevicesIntoProfile(value);
                    value.IsDeployed = _deploymentService.IsProfileDeployed(value);
                    value.RefreshDisplayOrders();
                }
                OnPropertyChanged(nameof(HasSelectedProfile));
                OnPropertyChanged(nameof(SelectedProfileDeviceCountText));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public JoystickDeviceEntry? SelectedDevice
    {
        get => _selectedDevice;
        set
        {
            if (SetField(ref _selectedDevice, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool HasSelectedProfile => SelectedProfile != null;

    public string SelectedProfileDeviceCountText => SelectedProfile == null
        ? string.Empty
        : LocalizationService.Instance.Format("DeviceCountFmt",
            SelectedProfile.Devices.Count,
            SelectedProfile.Devices.Count(d => d.IsSelected));

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetField(ref _statusMessage, value);
    }

    public string TrayStatusText
    {
        get => _trayStatusText;
        set => SetField(ref _trayStatusText, value);
    }

    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        set => SetField(ref _hasUnsavedChanges, value);
    }

    public bool RunAtStartup
    {
        get => _runAtStartup;
        set
        {
            if (SetField(ref _runAtStartup, value))
            {
                StartupService.SetRunAtStartup(value);
                StatusMessage = value
                    ? LocalizationService.Instance["MsgStartupOn"]
                    : LocalizationService.Instance["MsgStartupOff"];
                ProfilesChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public string SettingsDirectory => _profileStore.SettingsDirectory;
    public string ConfigFilePath => _profileStore.SettingsPath;
    public WindowBounds? MainWindowBounds { get; set; }

    public ICommand AddBinaryCommand { get; }
    public ICommand RemoveProfileCommand { get; }
    public ICommand RefreshDevicesCommand { get; }
    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }
    public ICommand SelectAllDevicesCommand { get; }
    public ICommand UnselectAllDevicesCommand { get; }
    public ICommand RemoveDisconnectedDevicesCommand { get; }
    public ICommand SaveAndApplyCommand { get; }
    public ICommand UndeployProfileCommand { get; }
    public ICommand ToggleProfileEnabledCommand { get; }
    public ICommand LaunchAppCommand { get; }
    public ICommand OpenFolderCommand { get; }
    public ICommand BackupSettingsCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand OpenBackupsFolderCommand { get; }
    public ICommand ViewDebugLogCommand { get; }

    public event EventHandler? ProfilesChanged;
    public event EventHandler? RequestOpenLogViewer;
    public event EventHandler<string>? RequestElevateAsAdmin;
    public event PropertyChangedEventHandler? PropertyChanged;

    public MainViewModel(
        ProfileStore profileStore,
        JoystickEnumerator enumerator,
        ProxyDeploymentService deploymentService)
    {
        _profileStore = profileStore;
        _enumerator = enumerator;
        _deploymentService = deploymentService;
        _runAtStartup = StartupService.IsRunAtStartupEnabled();
        _statusMessage = LocalizationService.Instance["StatusReady"];
        _trayStatusText = string.Empty;

        AddBinaryCommand = new RelayCommand(BrowseAndAddBinary);
        RemoveProfileCommand = new RelayCommand(RemoveSelectedProfile, () => SelectedProfile != null);
        RefreshDevicesCommand = new RelayCommand(() => RefreshConnectedDevices(showStatus: true));
        MoveUpCommand = new RelayCommand(MoveDeviceUp, CanMoveDeviceUp);
        MoveDownCommand = new RelayCommand(MoveDeviceDown, CanMoveDeviceDown);
        SelectAllDevicesCommand = new RelayCommand(() => SetAllDevicesSelected(true), () => SelectedProfile != null && SelectedProfile.Devices.Count > 0);
        UnselectAllDevicesCommand = new RelayCommand(() => SetAllDevicesSelected(false), () => SelectedProfile != null && SelectedProfile.Devices.Count > 0);
        RemoveDisconnectedDevicesCommand = new RelayCommand(RemoveDisconnectedDevices, () => SelectedProfile != null && SelectedProfile.Devices.Any(d => !d.IsConnected));
        SaveAndApplyCommand = new RelayCommand(SaveAndApplySelectedProfile, () => SelectedProfile != null);
        UndeployProfileCommand = new RelayCommand(UndeploySelectedProfile, () => SelectedProfile != null);
        ToggleProfileEnabledCommand = new RelayCommand(() =>
        {
            if (SelectedProfile != null)
            {
                ToggleProfileEnabled(SelectedProfile);
            }
        }, () => SelectedProfile != null);
        LaunchAppCommand = new RelayCommand(LaunchSelectedProfile, () => SelectedProfile != null && SelectedProfile.ExeExists);
        OpenFolderCommand = new RelayCommand(OpenSelectedProfileFolder, () => SelectedProfile != null && Directory.Exists(SelectedProfile.DirectoryPath));
        BackupSettingsCommand = new RelayCommand(ExportBackupDialog);
        RestoreBackupCommand = new RelayCommand(ImportBackupDialog);
        OpenBackupsFolderCommand = new RelayCommand(OpenBackupsFolder);
        ViewDebugLogCommand = new RelayCommand(() => RequestOpenLogViewer?.Invoke(this, EventArgs.Empty));
    }

    public void LoadAndInitialize()
    {
        var settings = _profileStore.Load();
        ApplySettingsToState(settings);

        StatusMessage = Profiles.Count > 0
            ? LocalizationService.Instance.Format("MsgLoadedFmt", Profiles.Count, _lastConnectedDevices.Count)
            : LocalizationService.Instance.Format("MsgNoProfilesFmt", _lastConnectedDevices.Count);

        HasUnsavedChanges = false;
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetLanguageByCode(string code)
    {
        var match = AvailableLanguages.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase))
                    ?? AvailableLanguages.FirstOrDefault();
        if (match != null)
        {
            SelectedLanguage = match;
        }
    }

    public void AddOrSelectBinary(string exePath)
    {
        var loc = LocalizationService.Instance;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
        {
            StatusMessage = loc["MsgInvalidExe"];
            return;
        }

        string fullPath = Path.GetFullPath(exePath);
        var existing = Profiles.FirstOrDefault(p => string.Equals(p.ExePath, fullPath, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            SelectedProfile = existing;
            StatusMessage = loc.Format("MsgAlreadyAddedFmt", existing.ExeName);
            return;
        }

        var arch = PeHeaderInspector.DetectArchitecture(fullPath);
        var profile = new AppProfile
        {
            ExePath = fullPath,
            Architecture = arch,
            Enabled = true,
            EnableDirectInput = true,
            EnableWinMm = true,
            EnableXInput = true,
            HideUnlisted = true
        };

        AttachDeviceHandlers(profile);
        Profiles.Add(profile);
        RefreshConnectedDevices(showStatus: false);
        SelectedProfile = profile;
        SaveSettingsOnly(createAutoBackup: true);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);

        StatusMessage = loc.Format("MsgAddedFmt", profile.ExeName, profile.ArchitectureText);
        HasUnsavedChanges = true;
    }

    public void RefreshConnectedDevices(bool showStatus)
    {
        _lastConnectedDevices = _enumerator.EnumerateConnectedDevices();

        foreach (var profile in Profiles)
        {
            MergeConnectedDevicesIntoProfile(profile);
        }

        OnPropertyChanged(nameof(SelectedProfileDeviceCountText));
        CommandManager.InvalidateRequerySuggested();

        if (showStatus)
        {
            StatusMessage = LocalizationService.Instance.Format("MsgRefreshedFmt", _lastConnectedDevices.Count);
        }
    }

    public void ToggleProfileEnabled(AppProfile profile)
    {
        _suppressEnabledSync = true;
        try
        {
            profile.Enabled = !profile.Enabled;
        }
        finally
        {
            _suppressEnabledSync = false;
        }
        ApplyProfileEnabledChange(profile);
    }

    private void ApplyProfileEnabledChange(AppProfile profile)
    {
        var loc = LocalizationService.Instance;
        SaveSettingsOnly(createAutoBackup: true);
        var res = _deploymentService.SyncDirectory(profile.DirectoryPath, Profiles);
        HasUnsavedChanges = !res.Success && profile.Enabled;
        StatusMessage = loc.Format("MsgToggleFmt",
            profile.ExeName,
            profile.Enabled ? loc["MsgEnabled"] : loc["MsgDisabled"],
            res.Message);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);

        if (!res.Success && res.RequiresElevation && profile.Enabled)
        {
            RequestElevateAsAdmin?.Invoke(this, profile.DirectoryPath);
        }
    }

    public void LaunchProfile(AppProfile profile)
    {
        var loc = LocalizationService.Instance;
        if (!profile.ExeExists)
        {
            StatusMessage = loc.Format("MsgExeNotFoundFmt", profile.ExePath);
            return;
        }

        if (profile.Enabled)
        {
            SaveSettingsOnly();
            var res = _deploymentService.SyncDirectory(profile.DirectoryPath, Profiles);
            if (!res.Success)
            {
                StatusMessage = res.Message;
                return;
            }
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = profile.ExePath,
                WorkingDirectory = profile.DirectoryPath,
                UseShellExecute = true
            };
            Process.Start(psi);
            StatusMessage = loc.Format("MsgLaunchedFmt", profile.ExeName);
        }
        catch (Exception ex)
        {
            StatusMessage = loc.Format("MsgLaunchFailedFmt", ex.Message);
        }
    }

    public void SaveAndApplySelectedProfile()
    {
        if (SelectedProfile == null) return;

        SelectedProfile.RefreshDisplayOrders();
        SaveSettingsOnly(createAutoBackup: true);

        var res = _deploymentService.SyncDirectory(SelectedProfile.DirectoryPath, Profiles);
        StatusMessage = res.Success
            ? LocalizationService.Instance.Format("MsgSavedAppliedFmt", SelectedProfile.ExeName, res.Message)
            : $"[{SelectedProfile.ExeName}] {res.Message}";
        HasUnsavedChanges = !res.Success;
        ProfilesChanged?.Invoke(this, EventArgs.Empty);

        if (!res.Success && res.RequiresElevation)
        {
            RequestElevateAsAdmin?.Invoke(this, SelectedProfile.DirectoryPath);
        }
    }

    public void EnableDebugLogAndApplyForSelected()
    {
        if (SelectedProfile == null) return;
        SelectedProfile.EnableDebugLog = true;
        SaveAndApplySelectedProfile();
    }

    public void SaveSettingsOnly(bool createAutoBackup = false)
    {
        var settings = BuildCurrentSettings();
        _profileStore.Save(settings, createAutoBackup);
    }

    public void ExportBackupDialog()
    {
        var loc = LocalizationService.Instance;
        bool isYaml = string.Equals(SelectedStorageFormat, "YAML", StringComparison.OrdinalIgnoreCase);
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = loc["DlgBackupTitle"],
            Filter = loc["DlgBackupFilter"],
            FilterIndex = isYaml ? 2 : 1,
            FileName = $"joyorder_backup_{DateTime.Now:yyyyMMdd_HHmmss}.{(isYaml ? "yaml" : "json")}",
            InitialDirectory = Directory.Exists(_profileStore.BackupsDirectory)
                ? _profileStore.BackupsDirectory
                : _profileStore.SettingsDirectory
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                _profileStore.ExportBackup(BuildCurrentSettings(), dlg.FileName);
                StatusMessage = loc.Format("MsgBackupSavedFmt", dlg.FileName);
            }
            catch (Exception ex)
            {
                StatusMessage = loc.Format("MsgBackupFailedFmt", ex.Message);
            }
        }
    }

    public void ImportBackupDialog()
    {
        var loc = LocalizationService.Instance;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = loc["DlgRestoreTitle"],
            Filter = loc["DlgRestoreFilter"],
            CheckFileExists = true,
            InitialDirectory = Directory.Exists(_profileStore.BackupsDirectory)
                ? _profileStore.BackupsDirectory
                : _profileStore.SettingsDirectory
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                // Auto-backup current state before overwriting
                SaveSettingsOnly(createAutoBackup: true);
                var restored = _profileStore.ImportBackup(dlg.FileName);
                ApplySettingsToState(restored);
                SaveSettingsOnly(createAutoBackup: false);
                StatusMessage = loc.Format("MsgBackupRestoredFmt", Profiles.Count, Path.GetFileName(dlg.FileName));
                ProfilesChanged?.Invoke(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                StatusMessage = loc.Format("MsgRestoreFailedFmt", ex.Message);
            }
        }
    }

    public void MoveDeviceUp(object? param)
    {
        if (SelectedProfile == null) return;
        var item = param as JoystickDeviceEntry ?? SelectedDevice;
        if (item == null) return;

        int idx = SelectedProfile.Devices.IndexOf(item);
        if (idx <= 0) return;

        SelectedProfile.Devices.Move(idx, idx - 1);
        SelectedProfile.HasCustomOrder = true;
        SelectedDevice = item;
        OnDeviceSelectionChanged(SelectedProfile);
    }

    public void MoveDeviceDown(object? param)
    {
        if (SelectedProfile == null) return;
        var item = param as JoystickDeviceEntry ?? SelectedDevice;
        if (item == null) return;

        int idx = SelectedProfile.Devices.IndexOf(item);
        if (idx < 0 || idx >= SelectedProfile.Devices.Count - 1) return;

        SelectedProfile.Devices.Move(idx, idx + 1);
        SelectedProfile.HasCustomOrder = true;
        SelectedDevice = item;
        OnDeviceSelectionChanged(SelectedProfile);
    }

    private bool CanMoveDeviceUp(object? param)
    {
        if (SelectedProfile == null) return false;
        var item = param as JoystickDeviceEntry ?? SelectedDevice;
        return item != null && SelectedProfile.Devices.IndexOf(item) > 0;
    }

    private bool CanMoveDeviceDown(object? param)
    {
        if (SelectedProfile == null) return false;
        var item = param as JoystickDeviceEntry ?? SelectedDevice;
        if (item == null) return false;
        int idx = SelectedProfile.Devices.IndexOf(item);
        return idx >= 0 && idx < SelectedProfile.Devices.Count - 1;
    }

    private void OnDeviceSelectionChanged(AppProfile profile)
    {
        profile.RefreshDisplayOrders();
        if (ReferenceEquals(profile, SelectedProfile))
        {
            OnPropertyChanged(nameof(SelectedProfileDeviceCountText));
        }

        // Always persist settings immediately whenever a joystick checkbox changes
        SaveSettingsOnly(createAutoBackup: false);

        if (profile.Enabled && Directory.Exists(profile.DirectoryPath))
        {
            var res = _deploymentService.SyncDirectory(profile.DirectoryPath, Profiles);
            HasUnsavedChanges = !res.Success;
            StatusMessage = res.Success
                ? LocalizationService.Instance.Format("MsgSelectionAppliedLiveFmt", profile.ExeName)
                : $"[{profile.ExeName}] {res.Message}";
        }
        else
        {
            HasUnsavedChanges = false;
            StatusMessage = LocalizationService.Instance.Format("MsgSelectionAppliedLiveFmt", profile.ExeName);
        }

        ProfilesChanged?.Invoke(this, EventArgs.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    private void BrowseAndAddBinary()
    {
        var loc = LocalizationService.Instance;
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = loc["DlgSelectExeTitle"],
            Filter = loc["DlgSelectExeFilter"],
            CheckFileExists = true
        };
        if (dlg.ShowDialog() == true)
        {
            AddOrSelectBinary(dlg.FileName);
        }
    }

    private void RemoveSelectedProfile()
    {
        if (SelectedProfile == null) return;
        var toRemove = SelectedProfile;
        string dir = toRemove.DirectoryPath;
        int idx = Profiles.IndexOf(toRemove);

        Profiles.Remove(toRemove);
        SaveSettingsOnly(createAutoBackup: true);

        if (Directory.Exists(dir))
        {
            _deploymentService.SyncDirectory(dir, Profiles);
        }

        SelectedProfile = Profiles.Count > 0 ? Profiles[Math.Clamp(idx, 0, Profiles.Count - 1)] : null;
        StatusMessage = LocalizationService.Instance.Format("MsgRemovedProfileFmt", toRemove.ExeName);
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void UndeploySelectedProfile()
    {
        if (SelectedProfile == null) return;
        _suppressEnabledSync = true;
        try
        {
            SelectedProfile.Enabled = false;
        }
        finally
        {
            _suppressEnabledSync = false;
        }
        SaveSettingsOnly(createAutoBackup: true);
        var res = _deploymentService.SyncDirectory(SelectedProfile.DirectoryPath, Profiles);
        StatusMessage = LocalizationService.Instance.Format("MsgUndeployedFmt", SelectedProfile.ExeName, res.Message);
        HasUnsavedChanges = false;
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private void LaunchSelectedProfile()
    {
        if (SelectedProfile != null)
        {
            LaunchProfile(SelectedProfile);
        }
    }

    private void OpenSelectedProfileFolder()
    {
        if (SelectedProfile == null || !Directory.Exists(SelectedProfile.DirectoryPath)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = SelectedProfile.DirectoryPath,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void OpenBackupsFolder()
    {
        try
        {
            Directory.CreateDirectory(_profileStore.BackupsDirectory);
            Process.Start(new ProcessStartInfo
            {
                FileName = _profileStore.BackupsDirectory,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void SetAllDevicesSelected(bool selected)
    {
        if (SelectedProfile == null) return;
        foreach (var d in SelectedProfile.Devices)
        {
            d.IsSelected = selected;
        }
        OnDeviceSelectionChanged(SelectedProfile);
    }

    private void RemoveDisconnectedDevices()
    {
        if (SelectedProfile == null) return;
        var toRemove = SelectedProfile.Devices.Where(d => !d.IsConnected).ToList();
        foreach (var d in toRemove)
        {
            SelectedProfile.Devices.Remove(d);
        }
        OnDeviceSelectionChanged(SelectedProfile);
        StatusMessage = LocalizationService.Instance.Format("MsgCleanedDisconnectedFmt", toRemove.Count);
    }

    private void ApplySettingsToState(AppSettings settings)
    {
        _suppressFormatSave = true;
        try
        {
            string langCode = string.IsNullOrWhiteSpace(settings.Language) ? "en" : settings.Language;
            var langOpt = AvailableLanguages.FirstOrDefault(l => string.Equals(l.Code, langCode, StringComparison.OrdinalIgnoreCase))
                          ?? AvailableLanguages.FirstOrDefault();
            _selectedLanguage = langOpt;
            OnPropertyChanged(nameof(SelectedLanguage));
            ApplyLanguage(langOpt?.Code ?? "en", saveSettings: false);

            _selectedStorageFormat = string.Equals(settings.StorageFormat, "yaml", StringComparison.OrdinalIgnoreCase)
                ? "YAML"
                : "JSON";
            OnPropertyChanged(nameof(SelectedStorageFormat));

            MainWindowBounds = settings.MainWindowBounds;
        }
        finally
        {
            _suppressFormatSave = false;
        }

        Profiles.Clear();
        foreach (var profile in settings.Profiles)
        {
            AttachDeviceHandlers(profile);
            profile.IsDeployed = _deploymentService.IsProfileDeployed(profile);
            Profiles.Add(profile);
        }

        RefreshConnectedDevices(showStatus: false);

        var syncedDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var profile in Profiles)
        {
            if (profile.Enabled && Directory.Exists(profile.DirectoryPath) && syncedDirs.Add(profile.DirectoryPath))
            {
                _deploymentService.SyncDirectory(profile.DirectoryPath, Profiles);
            }
        }

        AppProfile? toSelect = null;
        if (!string.IsNullOrWhiteSpace(settings.LastSelectedProfileId))
        {
            toSelect = Profiles.FirstOrDefault(p => p.Id == settings.LastSelectedProfileId);
        }
        SelectedProfile = toSelect ?? Profiles.FirstOrDefault();
    }

    private void ApplyLanguage(string code, bool saveSettings)
    {
        LocalizationService.Instance.SetLanguage(code);
        foreach (var p in Profiles)
        {
            p.NotifyLocalizedPropertiesChanged();
        }
        OnPropertyChanged(nameof(SelectedProfileDeviceCountText));
        if (saveSettings)
        {
            SaveSettingsOnly();
        }
        ProfilesChanged?.Invoke(this, EventArgs.Empty);
    }

    private AppSettings BuildCurrentSettings() => new()
    {
        Version = 1,
        Language = SelectedLanguage?.Code ?? LocalizationService.Instance.CurrentLanguage,
        StorageFormat = string.Equals(SelectedStorageFormat, "YAML", StringComparison.OrdinalIgnoreCase) ? "yaml" : "json",
        LastSelectedProfileId = SelectedProfile?.Id,
        MainWindowBounds = MainWindowBounds,
        Profiles = Profiles.ToList()
    };

    private void MergeConnectedDevicesIntoProfile(AppProfile profile)
    {
        bool isBrandNewProfile = profile.Devices.Count == 0;

        foreach (var saved in profile.Devices)
        {
            saved.IsConnected = false;
        }

        foreach (var live in _lastConnectedDevices)
        {
            string liveKey = live.StableKey();
            var match = profile.Devices.FirstOrDefault(s =>
                string.Equals(s.StableKey(), liveKey, StringComparison.OrdinalIgnoreCase) ||
                (!string.IsNullOrWhiteSpace(live.InstanceGuid) &&
                 string.Equals(s.InstanceGuid, live.InstanceGuid, StringComparison.OrdinalIgnoreCase)));

            if (match != null)
            {
                match.Name = live.Name;
                match.InstanceGuid = live.InstanceGuid;
                match.ProductGuid = live.ProductGuid;
                match.VendorId = live.VendorId;
                match.ProductId = live.ProductId;
                match.WinMmId = live.WinMmId;
                match.XInputSlot = live.XInputSlot;
                match.SupportsDirectInput = live.SupportsDirectInput;
                match.SupportsWinMm = live.SupportsWinMm;
                match.SupportsXInput = live.SupportsXInput;
                match.IsConnected = true;
            }
            else
            {
                var added = live.Clone();
                added.IsSelected = isBrandNewProfile || !profile.IsDeployed;
                HookSingleDevice(profile, added);
                profile.Devices.Add(added);
            }
        }

        if (!profile.HasCustomOrder)
        {
            SortDevicesAlphabetically(profile);
        }
        profile.RefreshDisplayOrders();
    }

    private static void SortDevicesAlphabetically(AppProfile profile)
    {
        var sorted = profile.Devices
            .OrderBy(d => d.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.StableKey(), StringComparer.OrdinalIgnoreCase)
            .ToList();

        for (int targetIdx = 0; targetIdx < sorted.Count; targetIdx++)
        {
            int currentIdx = profile.Devices.IndexOf(sorted[targetIdx]);
            if (currentIdx != targetIdx && currentIdx >= 0)
            {
                profile.Devices.Move(currentIdx, targetIdx);
            }
        }
    }

    private void AttachDeviceHandlers(AppProfile profile)
    {
        profile.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppProfile.Enabled) && !_suppressEnabledSync)
            {
                ApplyProfileEnabledChange(profile);
            }
        };

        foreach (var d in profile.Devices)
        {
            HookSingleDevice(profile, d);
        }
    }

    private void HookSingleDevice(AppProfile profile, JoystickDeviceEntry device)
    {
        device.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(JoystickDeviceEntry.IsSelected))
            {
                OnDeviceSelectionChanged(profile);
            }
        };
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
}
