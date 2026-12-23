#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <xinput.h>

#include <array>
#include <string>

#include "../common/config.h"
#include "../common/win_utils.h"

namespace {

HMODULE g_selfModule = nullptr;
HMODULE g_realXInput = nullptr;
INIT_ONCE g_initOnce = INIT_ONCE_STATIC_INIT;
joyorder::ProxyConfig g_config;
std::array<int, 4> g_logicalToPhysical = {0, 1, 2, 3};

using XInputGetStateFn = DWORD(WINAPI*)(DWORD, XINPUT_STATE*);
using XInputSetStateFn = DWORD(WINAPI*)(DWORD, XINPUT_VIBRATION*);
using XInputGetCapabilitiesFn = DWORD(WINAPI*)(DWORD, DWORD, XINPUT_CAPABILITIES*);
using XInputEnableFn = void(WINAPI*)(BOOL);
using XInputGetBatteryInformationFn = DWORD(WINAPI*)(DWORD, BYTE, XINPUT_BATTERY_INFORMATION*);
using XInputGetKeystrokeFn = DWORD(WINAPI*)(DWORD, DWORD, PXINPUT_KEYSTROKE);
using XInputGetAudioDeviceIdsFn = DWORD(WINAPI*)(DWORD, LPWSTR, UINT*, LPWSTR, UINT*);
using XInputGetDSoundAudioDeviceGuidsFn = DWORD(WINAPI*)(DWORD, GUID*, GUID*);
using XInputWaitForGuideButtonFn = DWORD(WINAPI*)(DWORD, DWORD, LPVOID);
using XInputCancelGuideButtonWaitFn = DWORD(WINAPI*)(DWORD);
using XInputPowerOffControllerFn = DWORD(WINAPI*)(DWORD);

XInputGetStateFn g_realGetState = nullptr;
XInputGetStateFn g_realGetStateEx = nullptr;
XInputSetStateFn g_realSetState = nullptr;
XInputGetCapabilitiesFn g_realGetCapabilities = nullptr;
XInputEnableFn g_realEnable = nullptr;
XInputGetBatteryInformationFn g_realGetBattery = nullptr;
XInputGetKeystrokeFn g_realGetKeystroke = nullptr;
XInputGetAudioDeviceIdsFn g_realGetAudioIds = nullptr;
XInputGetDSoundAudioDeviceGuidsFn g_realGetDSoundGuids = nullptr;
XInputWaitForGuideButtonFn g_realWaitGuide = nullptr;
XInputCancelGuideButtonWaitFn g_realCancelGuide = nullptr;
XInputPowerOffControllerFn g_realPowerOff = nullptr;

std::wstring GetSelfFileName() {
    wchar_t buf[MAX_PATH] = {};
    DWORD len = GetModuleFileNameW(g_selfModule, buf, MAX_PATH);
    if (len == 0 || len >= MAX_PATH) return L"xinput1_4.dll";
    std::wstring path(buf, len);
    size_t slash = path.find_last_of(L"\\/");
    return (slash == std::wstring::npos) ? path : path.substr(slash + 1);
}

void BuildSlotMap() {
    if (!g_config.found || !g_config.enabled || !g_config.enableXInput) {
        g_logicalToPhysical = {0, 1, 2, 3};
        return;
    }

    g_logicalToPhysical = {-1, -1, -1, -1};
    bool used[4] = {false, false, false, false};
    int nextLogical = 0;

    for (const auto& dev : g_config.devices) {
        if (dev.xinputSlot >= 0 && dev.xinputSlot < 4 && !used[dev.xinputSlot] && nextLogical < 4) {
            g_logicalToPhysical[nextLogical++] = dev.xinputSlot;
            used[dev.xinputSlot] = true;
        }
    }

    if (!g_config.hideUnlisted) {
        for (int phys = 0; phys < 4 && nextLogical < 4; ++phys) {
            if (!used[phys]) {
                g_logicalToPhysical[nextLogical++] = phys;
                used[phys] = true;
            }
        }
    }
}

BOOL CALLBACK InitOnceCallback(PINIT_ONCE, PVOID, PVOID*) {
    g_config = joyorder::LoadProxyConfig(g_selfModule);
    BuildSlotMap();

    std::wstring dllName = GetSelfFileName();
    g_realXInput = joyorder::LoadRealSystemDll(dllName.c_str());
    if (!g_realXInput) {
        g_realXInput = joyorder::LoadRealSystemDll(L"xinput1_4.dll");
    }
    if (!g_realXInput) {
        g_realXInput = joyorder::LoadRealSystemDll(L"xinput9_1_0.dll");
    }

    if (g_realXInput) {
        g_realGetState = reinterpret_cast<XInputGetStateFn>(GetProcAddress(g_realXInput, "XInputGetState"));
        g_realSetState = reinterpret_cast<XInputSetStateFn>(GetProcAddress(g_realXInput, "XInputSetState"));
        g_realGetCapabilities = reinterpret_cast<XInputGetCapabilitiesFn>(GetProcAddress(g_realXInput, "XInputGetCapabilities"));
        g_realEnable = reinterpret_cast<XInputEnableFn>(GetProcAddress(g_realXInput, "XInputEnable"));
        g_realGetBattery = reinterpret_cast<XInputGetBatteryInformationFn>(GetProcAddress(g_realXInput, "XInputGetBatteryInformation"));
        g_realGetKeystroke = reinterpret_cast<XInputGetKeystrokeFn>(GetProcAddress(g_realXInput, "XInputGetKeystroke"));
        g_realGetAudioIds = reinterpret_cast<XInputGetAudioDeviceIdsFn>(GetProcAddress(g_realXInput, "XInputGetAudioDeviceIds"));
        g_realGetDSoundGuids = reinterpret_cast<XInputGetDSoundAudioDeviceGuidsFn>(GetProcAddress(g_realXInput, "XInputGetDSoundAudioDeviceGuids"));
        g_realGetStateEx = reinterpret_cast<XInputGetStateFn>(GetProcAddress(g_realXInput, MAKEINTRESOURCEA(100)));
        g_realWaitGuide = reinterpret_cast<XInputWaitForGuideButtonFn>(GetProcAddress(g_realXInput, MAKEINTRESOURCEA(101)));
        g_realCancelGuide = reinterpret_cast<XInputCancelGuideButtonWaitFn>(GetProcAddress(g_realXInput, MAKEINTRESOURCEA(102)));
        g_realPowerOff = reinterpret_cast<XInputPowerOffControllerFn>(GetProcAddress(g_realXInput, MAKEINTRESOURCEA(103)));
    }

    joyorder::LogDebug(g_config, "xinput", "Initialized (%s): map=[%d,%d,%d,%d]",
                       joyorder::WideToUtf8(dllName).c_str(),
                       g_logicalToPhysical[0], g_logicalToPhysical[1],
                       g_logicalToPhysical[2], g_logicalToPhysical[3]);
    return TRUE;
}

void EnsureInitialized() {
    InitOnceExecuteOnce(&g_initOnce, InitOnceCallback, nullptr, nullptr);
}

int MapSlot(DWORD logicalSlot) {
    if (logicalSlot >= 4) return -1;
    return g_logicalToPhysical[logicalSlot];
}

} // namespace

extern "C" {

BOOL WINAPI DllMain(HINSTANCE hinstDLL, DWORD fdwReason, LPVOID) {
    if (fdwReason == DLL_PROCESS_ATTACH) {
        g_selfModule = hinstDLL;
        DisableThreadLibraryCalls(hinstDLL);
    }
    return TRUE;
}

DWORD WINAPI Proxy_XInputGetState(DWORD dwUserIndex, XINPUT_STATE* pState) {
    EnsureInitialized();
    if (!g_realGetState) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realGetState(static_cast<DWORD>(phys), pState);
}

DWORD WINAPI Proxy_XInputSetState(DWORD dwUserIndex, XINPUT_VIBRATION* pVibration) {
    EnsureInitialized();
    if (!g_realSetState) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realSetState(static_cast<DWORD>(phys), pVibration);
}

DWORD WINAPI Proxy_XInputGetCapabilities(DWORD dwUserIndex, DWORD dwFlags, XINPUT_CAPABILITIES* pCapabilities) {
    EnsureInitialized();
    if (!g_realGetCapabilities) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realGetCapabilities(static_cast<DWORD>(phys), dwFlags, pCapabilities);
}

void WINAPI Proxy_XInputEnable(BOOL enable) {
    EnsureInitialized();
    if (g_realEnable) {
        g_realEnable(enable);
    }
}

DWORD WINAPI Proxy_XInputGetBatteryInformation(DWORD dwUserIndex, BYTE devType, XINPUT_BATTERY_INFORMATION* pBatteryInformation) {
    EnsureInitialized();
    if (!g_realGetBattery) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realGetBattery(static_cast<DWORD>(phys), devType, pBatteryInformation);
}

DWORD WINAPI Proxy_XInputGetKeystroke(DWORD dwUserIndex, DWORD dwReserved, PXINPUT_KEYSTROKE pKeystroke) {
    EnsureInitialized();
    if (!g_realGetKeystroke) return ERROR_DEVICE_NOT_CONNECTED;
    if (dwUserIndex == XUSER_INDEX_ANY) {
        for (DWORD logical = 0; logical < 4; ++logical) {
            int phys = MapSlot(logical);
            if (phys < 0) continue;
            DWORD res = g_realGetKeystroke(static_cast<DWORD>(phys), dwReserved, pKeystroke);
            if (res == ERROR_SUCCESS) {
                if (pKeystroke) pKeystroke->UserIndex = static_cast<BYTE>(logical);
                return ERROR_SUCCESS;
            }
        }
        return ERROR_EMPTY;
    }
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    DWORD res = g_realGetKeystroke(static_cast<DWORD>(phys), dwReserved, pKeystroke);
    if (res == ERROR_SUCCESS && pKeystroke) {
        pKeystroke->UserIndex = static_cast<BYTE>(dwUserIndex);
    }
    return res;
}

DWORD WINAPI Proxy_XInputGetAudioDeviceIds(DWORD dwUserIndex, LPWSTR pRenderDeviceId, UINT* pRenderCount,
                                           LPWSTR pCaptureDeviceId, UINT* pCaptureCount) {
    EnsureInitialized();
    if (!g_realGetAudioIds) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realGetAudioIds(static_cast<DWORD>(phys), pRenderDeviceId, pRenderCount, pCaptureDeviceId, pCaptureCount);
}

DWORD WINAPI Proxy_XInputGetDSoundAudioDeviceGuids(DWORD dwUserIndex, GUID* pDSoundRenderGuid, GUID* pDSoundCaptureGuid) {
    EnsureInitialized();
    if (!g_realGetDSoundGuids) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realGetDSoundGuids(static_cast<DWORD>(phys), pDSoundRenderGuid, pDSoundCaptureGuid);
}

DWORD WINAPI Proxy_XInputGetStateEx(DWORD dwUserIndex, XINPUT_STATE* pState) {
    EnsureInitialized();
    XInputGetStateFn fn = g_realGetStateEx ? g_realGetStateEx : g_realGetState;
    if (!fn) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return fn(static_cast<DWORD>(phys), pState);
}

DWORD WINAPI Proxy_XInputWaitForGuideButton(DWORD dwUserIndex, DWORD dwFlag, LPVOID pVoid) {
    EnsureInitialized();
    if (!g_realWaitGuide) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realWaitGuide(static_cast<DWORD>(phys), dwFlag, pVoid);
}

DWORD WINAPI Proxy_XInputCancelGuideButtonWait(DWORD dwUserIndex) {
    EnsureInitialized();
    if (!g_realCancelGuide) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realCancelGuide(static_cast<DWORD>(phys));
}

DWORD WINAPI Proxy_XInputPowerOffController(DWORD dwUserIndex) {
    EnsureInitialized();
    if (!g_realPowerOff) return ERROR_DEVICE_NOT_CONNECTED;
    int phys = MapSlot(dwUserIndex);
    if (phys < 0) return ERROR_DEVICE_NOT_CONNECTED;
    return g_realPowerOff(static_cast<DWORD>(phys));
}

const char* WINAPI JoyOrder_GetProxySignature() {
    return "JOYORDER_PROXY_XINPUT_V1";
}

} // extern "C"
