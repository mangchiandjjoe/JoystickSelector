using System.Runtime.InteropServices;
using JoyOrder.App.Models;

namespace JoyOrder.App.Services;

public sealed class JoystickEnumerator
{
    public List<JoystickDeviceEntry> EnumerateConnectedDevices()
    {
        var diDevices = EnumerateDirectInput8();
        var winmmDevices = EnumerateWinMm();
        var xinputSlots = EnumerateXInput();

        var unified = new List<JoystickDeviceEntry>();
        var usedWinMm = new HashSet<int>();
        var usedXInput = new HashSet<int>();

        // 1. Start with DirectInput8 devices (each has a unique InstanceGuid and exact DIPROP_JOYSTICKID)
        foreach (var di in diDevices)
        {
            var entry = new JoystickDeviceEntry
            {
                Name = di.Name,
                InstanceGuid = di.InstanceGuid.ToString("B").ToLowerInvariant(),
                ProductGuid = di.ProductGuid.ToString("B").ToLowerInvariant(),
                VendorId = di.VendorId,
                ProductId = di.ProductId,
                WinMmId = di.JoystickId,
                SupportsDirectInput = true,
                IsConnected = true,
                IsSelected = true
            };

            // Pass 1: exact WinMM match using DirectInput's authoritative DIPROP_JOYSTICKID
            if (di.JoystickId >= 0)
            {
                var exactWm = winmmDevices.FirstOrDefault(w => w.Id == di.JoystickId && !usedWinMm.Contains(w.Id));
                if (exactWm != null)
                {
                    entry.WinMmId = exactWm.Id;
                    entry.SupportsWinMm = true;
                    usedWinMm.Add(exactWm.Id);
                }
            }

            // Pass 2: fallback VID/PID match only if DIPROP_JOYSTICKID was unavailable
            if (!entry.SupportsWinMm && di.JoystickId < 0)
            {
                foreach (var wm in winmmDevices)
                {
                    if (usedWinMm.Contains(wm.Id)) continue;
                    if (wm.Mid != 0 && wm.Pid != 0 && wm.Mid == di.VendorId && wm.Pid == di.ProductId)
                    {
                        entry.WinMmId = wm.Id;
                        entry.SupportsWinMm = true;
                        usedWinMm.Add(wm.Id);
                        break;
                    }
                }
            }

            // Match XInput slot if this device is an XInput HID interface (IG_xx) or Xbox controller
            if (di.IsLikelyXInput)
            {
                foreach (var xi in xinputSlots)
                {
                    if (usedXInput.Contains(xi)) continue;
                    entry.XInputSlot = xi;
                    entry.SupportsXInput = true;
                    usedXInput.Add(xi);
                    break;
                }
            }

            unified.Add(entry);
        }

        // 2. Add any remaining unmatched WinMM devices
        foreach (var wm in winmmDevices)
        {
            if (usedWinMm.Contains(wm.Id)) continue;
            unified.Add(new JoystickDeviceEntry
            {
                Name = string.IsNullOrWhiteSpace(wm.Name) ? $"WinMM Joystick #{wm.Id}" : wm.Name,
                VendorId = wm.Mid,
                ProductId = wm.Pid,
                WinMmId = wm.Id,
                SupportsWinMm = true,
                IsConnected = true,
                IsSelected = true
            });
        }

        // 3. Add any remaining unmatched XInput slots
        foreach (var xi in xinputSlots)
        {
            if (usedXInput.Contains(xi)) continue;
            unified.Add(new JoystickDeviceEntry
            {
                Name = $"XInput Controller #{xi}",
                XInputSlot = xi,
                SupportsXInput = true,
                IsConnected = true,
                IsSelected = true
            });
        }

        return unified;
    }

    #region DirectInput8 Enumeration

    private const uint DirectInputVersion = 0x0800;
    private const uint Di8DevClassGameCtrl = 4;
    private const uint DiEdflAttachedOnly = 0x00000001;
    private const int DiEnumContinue = 1;
    private const uint DiPhDevice = 0;
    private static readonly IntPtr DipropGuidAndPath = (IntPtr)12;
    private static readonly IntPtr DipropJoystickId = (IntPtr)15;
    private static readonly Guid IidIDirectInput8W = new("BF798031-483A-4DA2-AA99-5D64ED369700");

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DiDeviceInstanceW
    {
        public uint dwSize;
        public Guid guidInstance;
        public Guid guidProduct;
        public uint dwDevType;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string tszInstanceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string tszProductName;
        public Guid guidFFDriver;
        public ushort wUsagePage;
        public ushort wUsage;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DiPropHeader
    {
        public uint dwSize;
        public uint dwHeaderSize;
        public uint dwObj;
        public uint dwHow;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DiPropDword
    {
        public DiPropHeader diph;
        public uint dwData;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DiPropGuidAndPath
    {
        public DiPropHeader diph;
        public Guid guidClass;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string wszPath;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumDevicesCallbackW(ref DiDeviceInstanceW lpddi, IntPtr pvRef);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CreateDeviceFn(IntPtr pThis, ref Guid rguid, out IntPtr lplpDirectInputDevice, IntPtr pUnkOuter);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int EnumDevicesFn(IntPtr pThis, uint dwDevType, EnumDevicesCallbackW lpCallback, IntPtr pvRef, uint dwFlags);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetPropertyDwordFn(IntPtr pThis, IntPtr rguidProp, ref DiPropDword pdiph);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetPropertyGuidAndPathFn(IntPtr pThis, IntPtr rguidProp, ref DiPropGuidAndPath pdiph);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint ReleaseFn(IntPtr pThis);

    [DllImport("dinput8.dll", ExactSpelling = true)]
    private static extern int DirectInput8Create(
        IntPtr hinst,
        uint dwVersion,
        ref Guid riidltf,
        out IntPtr ppvOut,
        IntPtr punkOuter);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandleW(string? lpModuleName);

    private sealed record DiRawDevice(
        string Name,
        Guid InstanceGuid,
        Guid ProductGuid,
        ushort VendorId,
        ushort ProductId,
        int JoystickId,
        bool IsLikelyXInput);

    private static List<DiRawDevice> EnumerateDirectInput8()
    {
        var results = new List<DiRawDevice>();
        IntPtr pDi = IntPtr.Zero;
        try
        {
            var iid = IidIDirectInput8W;
            int hr = DirectInput8Create(GetModuleHandleW(null), DirectInputVersion, ref iid, out pDi, IntPtr.Zero);
            if (hr < 0 || pDi == IntPtr.Zero)
                return results;

            IntPtr vtable = Marshal.ReadIntPtr(pDi);
            // IDirectInput8W vtable: 0=QI, 1=AddRef, 2=Release, 3=CreateDevice, 4=EnumDevices
            var createDevice = Marshal.GetDelegateForFunctionPointer<CreateDeviceFn>(Marshal.ReadIntPtr(vtable, 3 * IntPtr.Size));
            var enumDevices = Marshal.GetDelegateForFunctionPointer<EnumDevicesFn>(Marshal.ReadIntPtr(vtable, 4 * IntPtr.Size));

            EnumDevicesCallbackW cb = (ref DiDeviceInstanceW ddi, IntPtr _) =>
            {
                byte[] prodBytes = ddi.guidProduct.ToByteArray();
                uint data1 = BitConverter.ToUInt32(prodBytes, 0);
                ushort vid = (ushort)(data1 & 0xFFFF);
                ushort pid = (ushort)((data1 >> 16) & 0xFFFF);

                string name = !string.IsNullOrWhiteSpace(ddi.tszInstanceName)
                    ? ddi.tszInstanceName.Trim()
                    : ddi.tszProductName?.Trim() ?? "DirectInput Controller";

                int joyId = -1;
                bool hasIgPath = false;

                // Query exact DIPROP_JOYSTICKID and DIPROP_GUIDANDPATH from IDirectInputDevice8W
                IntPtr pDev = IntPtr.Zero;
                try
                {
                    Guid instGuid = ddi.guidInstance;
                    if (createDevice(pDi, ref instGuid, out pDev, IntPtr.Zero) >= 0 && pDev != IntPtr.Zero)
                    {
                        IntPtr devVtable = Marshal.ReadIntPtr(pDev);
                        // IDirectInputDevice8W vtable: 0=QI, 1=AddRef, 2=Release, 3=GetCapabilities, 4=EnumObjects, 5=GetProperty
                        IntPtr getPropPtr = Marshal.ReadIntPtr(devVtable, 5 * IntPtr.Size);

                        var getPropDword = Marshal.GetDelegateForFunctionPointer<GetPropertyDwordFn>(getPropPtr);
                        var propJoy = new DiPropDword
                        {
                            diph = new DiPropHeader
                            {
                                dwSize = (uint)Marshal.SizeOf<DiPropDword>(),
                                dwHeaderSize = (uint)Marshal.SizeOf<DiPropHeader>(),
                                dwObj = 0,
                                dwHow = DiPhDevice
                            }
                        };
                        if (getPropDword(pDev, DipropJoystickId, ref propJoy) >= 0)
                        {
                            joyId = (int)propJoy.dwData;
                        }

                        var getPropPath = Marshal.GetDelegateForFunctionPointer<GetPropertyGuidAndPathFn>(getPropPtr);
                        var propPath = new DiPropGuidAndPath
                        {
                            diph = new DiPropHeader
                            {
                                dwSize = (uint)Marshal.SizeOf<DiPropGuidAndPath>(),
                                dwHeaderSize = (uint)Marshal.SizeOf<DiPropHeader>(),
                                dwObj = 0,
                                dwHow = DiPhDevice
                            },
                            wszPath = string.Empty
                        };
                        if (getPropPath(pDev, DipropGuidAndPath, ref propPath) >= 0 &&
                            !string.IsNullOrEmpty(propPath.wszPath) &&
                            propPath.wszPath.Contains("IG_", StringComparison.OrdinalIgnoreCase))
                        {
                            hasIgPath = true;
                        }
                    }
                }
                catch { }
                finally
                {
                    if (pDev != IntPtr.Zero)
                    {
                        try
                        {
                            IntPtr devVtable = Marshal.ReadIntPtr(pDev);
                            var devRelease = Marshal.GetDelegateForFunctionPointer<ReleaseFn>(Marshal.ReadIntPtr(devVtable, 2 * IntPtr.Size));
                            devRelease(pDev);
                        }
                        catch { }
                    }
                }

                string lower = name.ToLowerInvariant();
                bool likelyXInput =
                    hasIgPath ||
                    vid == 0x045E ||
                    lower.Contains("xbox") ||
                    lower.Contains("xinput") ||
                    lower.Contains("x-box");

                results.Add(new DiRawDevice(name, ddi.guidInstance, ddi.guidProduct, vid, pid, joyId, likelyXInput));
                return DiEnumContinue;
            };

            enumDevices(pDi, Di8DevClassGameCtrl, cb, IntPtr.Zero, DiEdflAttachedOnly);
            GC.KeepAlive(cb);
        }
        catch
        {
            // DirectInput8 unavailable or failed
        }
        finally
        {
            if (pDi != IntPtr.Zero)
            {
                try
                {
                    IntPtr vtable = Marshal.ReadIntPtr(pDi);
                    IntPtr releasePtr = Marshal.ReadIntPtr(vtable, 2 * IntPtr.Size);
                    var release = Marshal.GetDelegateForFunctionPointer<ReleaseFn>(releasePtr);
                    release(pDi);
                }
                catch { }
            }
        }
        return results;
    }

    #endregion

    #region WinMM Enumeration

    private const uint JoyErrNoError = 0;
    private const uint JoyReturnAll = 0x000000FF;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    private struct JoyCapsW
    {
        public ushort wMid;
        public ushort wPid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szPname;
        public uint wXmin, wXmax, wYmin, wYmax, wZmin, wZmax;
        public uint wNumButtons;
        public uint wPeriodMin, wPeriodMax;
        public uint wRmin, wRmax, wUmin, wUmax, wVmin, wVmax;
        public uint wCaps, wMaxAxes, wNumAxes, wMaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szRegKey;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szOEMVxD;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JoyInfoEx
    {
        public uint dwSize;
        public uint dwFlags;
        public uint dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos;
        public uint dwButtons, dwButtonNumber, dwPOV, dwReserved1, dwReserved2;
    }

    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint joyGetNumDevs();

    [DllImport("winmm.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
    private static extern uint joyGetDevCapsW(nuint uJoyID, out JoyCapsW pjc, uint cbjc);

    [DllImport("winmm.dll", ExactSpelling = true)]
    private static extern uint joyGetPosEx(uint uJoyID, ref JoyInfoEx pji);

    private sealed record WinMmRawDevice(int Id, ushort Mid, ushort Pid, string Name);

    private static List<WinMmRawDevice> EnumerateWinMm()
    {
        var results = new List<WinMmRawDevice>();
        try
        {
            uint maxDevs = Math.Min(joyGetNumDevs(), 16u);
            uint capsSize = (uint)Marshal.SizeOf<JoyCapsW>();
            uint infoSize = (uint)Marshal.SizeOf<JoyInfoEx>();

            for (uint id = 0; id < maxDevs; id++)
            {
                var ji = new JoyInfoEx { dwSize = infoSize, dwFlags = JoyReturnAll };
                if (joyGetPosEx(id, ref ji) != JoyErrNoError)
                    continue;

                if (joyGetDevCapsW(id, out var caps, capsSize) == JoyErrNoError)
                {
                    results.Add(new WinMmRawDevice((int)id, caps.wMid, caps.wPid, caps.szPname?.Trim() ?? string.Empty));
                }
            }
        }
        catch { }
        return results;
    }

    #endregion

    #region XInput Enumeration

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX, sThumbLY, sThumbRX, sThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint dwPacketNumber;
        public XInputGamepad Gamepad;
    }

    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState", ExactSpelling = true)]
    private static extern uint XInputGetState_14(uint dwUserIndex, out XInputState pState);

    [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState", ExactSpelling = true)]
    private static extern uint XInputGetState_910(uint dwUserIndex, out XInputState pState);

    private static List<int> EnumerateXInput()
    {
        var slots = new List<int>();
        for (uint i = 0; i < 4; i++)
        {
            try
            {
                uint res;
                try
                {
                    res = XInputGetState_14(i, out _);
                }
                catch (DllNotFoundException)
                {
                    res = XInputGetState_910(i, out _);
                }
                if (res == 0) // ERROR_SUCCESS
                {
                    slots.Add((int)i);
                }
            }
            catch { }
        }
        return slots;
    }

    #endregion
}
