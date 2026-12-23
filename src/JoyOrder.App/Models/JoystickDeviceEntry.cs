using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using JoyOrder.App.Services;

namespace JoyOrder.App.Models;

public sealed class JoystickDeviceEntry : INotifyPropertyChanged
{
    private bool _isSelected = true;
    private bool _isConnected;
    private int _displayOrder = -1;
    private string _name = string.Empty;
    private int _winMmId = -1;
    private int _xInputSlot = -1;

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public string InstanceGuid { get; set; } = string.Empty;
    public string ProductGuid { get; set; } = string.Empty;
    public ushort VendorId { get; set; }
    public ushort ProductId { get; set; }

    public int WinMmId
    {
        get => _winMmId;
        set
        {
            if (SetField(ref _winMmId, value))
                OnPropertyChanged(nameof(ApiBadgesText));
        }
    }

    public int XInputSlot
    {
        get => _xInputSlot;
        set
        {
            if (SetField(ref _xInputSlot, value))
                OnPropertyChanged(nameof(ApiBadgesText));
        }
    }
    public bool SupportsDirectInput { get; set; }
    public bool SupportsWinMm { get; set; }
    public bool SupportsXInput { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetField(ref _isSelected, value))
            {
                OnPropertyChanged(nameof(StatusBadgeText));
            }
        }
    }

    [JsonIgnore]
    public bool IsConnected
    {
        get => _isConnected;
        set
        {
            if (SetField(ref _isConnected, value))
            {
                OnPropertyChanged(nameof(ConnectionStatusText));
            }
        }
    }

    [JsonIgnore]
    public int DisplayOrder
    {
        get => _displayOrder;
        set
        {
            if (SetField(ref _displayOrder, value))
            {
                OnPropertyChanged(nameof(StatusBadgeText));
            }
        }
    }

    [JsonIgnore]
    public string StatusBadgeText => IsSelected
        ? LocalizationService.Instance["BadgeActive"]
        : LocalizationService.Instance["BadgeHidden"];

    [JsonIgnore]
    public string ConnectionStatusText => IsConnected
        ? LocalizationService.Instance["StatusConnected"]
        : LocalizationService.Instance["StatusDisconnected"];

    [JsonIgnore]
    public string VidPidText => (VendorId != 0 || ProductId != 0)
        ? $"VID:{VendorId:X4} PID:{ProductId:X4}"
        : (XInputSlot >= 0 ? LocalizationService.Instance.Format("XInputSlotFmt", XInputSlot) : LocalizationService.Instance["StatusNoId"]);

    [JsonIgnore]
    public string ApiBadgesText
    {
        get
        {
            var parts = new List<string>(3);
            if (SupportsDirectInput) parts.Add("DirectInput");
            if (SupportsWinMm) parts.Add($"WinMM#{WinMmId}");
            if (SupportsXInput) parts.Add($"XInput#{XInputSlot}");
            return parts.Count > 0 ? string.Join(" · ", parts) : LocalizationService.Instance["StatusSavedDevice"];
        }
    }

    public void NotifyLocalizedPropertiesChanged()
    {
        OnPropertyChanged(nameof(StatusBadgeText));
        OnPropertyChanged(nameof(ConnectionStatusText));
        OnPropertyChanged(nameof(VidPidText));
        OnPropertyChanged(nameof(ApiBadgesText));
    }

    public string StableKey()
    {
        if (!string.IsNullOrWhiteSpace(InstanceGuid))
            return "di:" + InstanceGuid.ToLowerInvariant();
        if (SupportsXInput && XInputSlot >= 0)
            return $"xi:{XInputSlot}";
        if (SupportsWinMm && WinMmId >= 0)
            return $"wm:{WinMmId}:{VendorId:X4}:{ProductId:X4}";
        return $"name:{Name.ToLowerInvariant()}:{VendorId:X4}:{ProductId:X4}";
    }

    public JoystickDeviceEntry Clone() => new()
    {
        Name = Name,
        InstanceGuid = InstanceGuid,
        ProductGuid = ProductGuid,
        VendorId = VendorId,
        ProductId = ProductId,
        WinMmId = WinMmId,
        XInputSlot = XInputSlot,
        SupportsDirectInput = SupportsDirectInput,
        SupportsWinMm = SupportsWinMm,
        SupportsXInput = SupportsXInput,
        IsSelected = IsSelected,
        IsConnected = IsConnected,
        DisplayOrder = DisplayOrder
    };

    public event PropertyChangedEventHandler? PropertyChanged;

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
