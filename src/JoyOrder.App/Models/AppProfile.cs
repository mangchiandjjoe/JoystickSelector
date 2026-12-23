using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using JoyOrder.App.Services;

namespace JoyOrder.App.Models;

public enum BinaryArchitecture
{
    Unknown = 0,
    X64 = 1,
    X86 = 2
}

public sealed class AppProfile : INotifyPropertyChanged
{
    private string _exePath = string.Empty;
    private bool _enabled = true;
    private bool _enableDirectInput = true;
    private bool _enableWinMm = true;
    private bool _enableXInput = true;
    private bool _hideUnlisted = true;
    private bool _enableDebugLog = false;
    private bool _hasCustomOrder = false;
    private BinaryArchitecture _architecture = BinaryArchitecture.Unknown;
    private bool _isDeployed;
    private DateTime? _lastAppliedUtc;

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string ExePath
    {
        get => _exePath;
        set
        {
            if (SetField(ref _exePath, value))
            {
                OnPropertyChanged(nameof(ExeName));
                OnPropertyChanged(nameof(DirectoryPath));
                OnPropertyChanged(nameof(ExeExists));
            }
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            if (SetField(ref _enabled, value))
            {
                OnPropertyChanged(nameof(StatusSummary));
            }
        }
    }

    public bool EnableDirectInput
    {
        get => _enableDirectInput;
        set => SetField(ref _enableDirectInput, value);
    }

    public bool EnableWinMm
    {
        get => _enableWinMm;
        set => SetField(ref _enableWinMm, value);
    }

    public bool EnableXInput
    {
        get => _enableXInput;
        set => SetField(ref _enableXInput, value);
    }

    public bool HideUnlisted
    {
        get => _hideUnlisted;
        set => SetField(ref _hideUnlisted, value);
    }

    public bool EnableDebugLog
    {
        get => _enableDebugLog;
        set => SetField(ref _enableDebugLog, value);
    }

    public bool HasCustomOrder
    {
        get => _hasCustomOrder;
        set => SetField(ref _hasCustomOrder, value);
    }

    public BinaryArchitecture Architecture
    {
        get => _architecture;
        set
        {
            if (SetField(ref _architecture, value))
            {
                OnPropertyChanged(nameof(ArchitectureText));
            }
        }
    }

    public ObservableCollection<JoystickDeviceEntry> Devices { get; set; } = [];

    [JsonIgnore]
    public bool IsDeployed
    {
        get => _isDeployed;
        set
        {
            if (SetField(ref _isDeployed, value))
            {
                OnPropertyChanged(nameof(StatusSummary));
            }
        }
    }

    public DateTime? LastAppliedUtc
    {
        get => _lastAppliedUtc;
        set => SetField(ref _lastAppliedUtc, value);
    }

    [JsonIgnore]
    public string ExeName => string.IsNullOrWhiteSpace(ExePath) ? "(미선택)" : Path.GetFileName(ExePath);

    [JsonIgnore]
    public string DirectoryPath => string.IsNullOrWhiteSpace(ExePath) ? string.Empty : (Path.GetDirectoryName(ExePath) ?? string.Empty);

    [JsonIgnore]
    public bool ExeExists => !string.IsNullOrWhiteSpace(ExePath) && File.Exists(ExePath);

    [JsonIgnore]
    public string ArchitectureText => Architecture switch
    {
        BinaryArchitecture.X64 => "x64 (64-bit)",
        BinaryArchitecture.X86 => "x86 (32-bit)",
        _ => LocalizationService.Instance["StatusArchUnknown"]
    };

    [JsonIgnore]
    public string StatusSummary
    {
        get
        {
            var loc = LocalizationService.Instance;
            int selected = Devices.Count(d => d.IsSelected);
            string state = !Enabled ? loc["StatusDisabled"] : (IsDeployed ? loc["StatusDeployed"] : loc["StatusPendingSave"]);
            return loc.Format("ProfileSummaryFmt", state, selected);
        }
    }

    public void NotifyLocalizedPropertiesChanged()
    {
        OnPropertyChanged(nameof(ArchitectureText));
        OnPropertyChanged(nameof(StatusSummary));
        foreach (var d in Devices)
        {
            d.NotifyLocalizedPropertiesChanged();
        }
    }

    public void RefreshDisplayOrders()
    {
        int order = 0;
        foreach (var d in Devices)
        {
            d.DisplayOrder = d.IsSelected ? order++ : -1;
        }
        OnPropertyChanged(nameof(StatusSummary));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propName);
        return true;
    }

    public void OnPropertyChanged([CallerMemberName] string? propName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
}

public sealed class WindowBounds
{
    public double Left { get; set; }
    public double Top { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public bool IsMaximized { get; set; }
}

public sealed class AppSettings
{
    public int Version { get; set; } = 1;
    public string Language { get; set; } = "en";
    public string StorageFormat { get; set; } = "json";
    public string? LastSelectedProfileId { get; set; }
    public bool StartMinimizedToTray { get; set; } = false;
    public WindowBounds? MainWindowBounds { get; set; }
    public List<AppProfile> Profiles { get; set; } = [];
}
