#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <initguid.h>
#include <dinput.h>
#include <unknwn.h>

#include <atomic>
#include <mutex>
#include <vector>
#include <string>
#include <algorithm>
#include <cstring>

#include "../common/config.h"
#include "../common/win_utils.h"

namespace {

HMODULE g_selfModule = nullptr;
HMODULE g_realDInput8 = nullptr;
INIT_ONCE g_initOnce = INIT_ONCE_STATIC_INIT;
joyorder::ProxyConfig g_config;

using DirectInput8CreateFn = HRESULT(WINAPI*)(HINSTANCE, DWORD, REFIID, LPVOID*, LPUNKNOWN);
using DllCanUnloadNowFn = HRESULT(WINAPI*)();
using DllGetClassObjectFn = HRESULT(WINAPI*)(REFCLSID, REFIID, LPVOID*);
using DllRegisterServerFn = HRESULT(WINAPI*)();
using DllUnregisterServerFn = HRESULT(WINAPI*)();
using GetdfDIJoystickFn = LPCDIDATAFORMAT(WINAPI*)();

DirectInput8CreateFn g_realDirectInput8Create = nullptr;
DllCanUnloadNowFn g_realDllCanUnloadNow = nullptr;
DllGetClassObjectFn g_realDllGetClassObject = nullptr;
DllRegisterServerFn g_realDllRegisterServer = nullptr;
DllUnregisterServerFn g_realDllUnregisterServer = nullptr;
GetdfDIJoystickFn g_realGetdfDIJoystick = nullptr;

BOOL CALLBACK InitOnceCallback(PINIT_ONCE, PVOID, PVOID*) {
    g_config = joyorder::LoadProxyConfig(g_selfModule);
    g_realDInput8 = joyorder::LoadRealSystemDll(L"dinput8.dll");
    if (g_realDInput8) {
        g_realDirectInput8Create = reinterpret_cast<DirectInput8CreateFn>(GetProcAddress(g_realDInput8, "DirectInput8Create"));
        g_realDllCanUnloadNow = reinterpret_cast<DllCanUnloadNowFn>(GetProcAddress(g_realDInput8, "DllCanUnloadNow"));
        g_realDllGetClassObject = reinterpret_cast<DllGetClassObjectFn>(GetProcAddress(g_realDInput8, "DllGetClassObject"));
        g_realDllRegisterServer = reinterpret_cast<DllRegisterServerFn>(GetProcAddress(g_realDInput8, "DllRegisterServer"));
        g_realDllUnregisterServer = reinterpret_cast<DllUnregisterServerFn>(GetProcAddress(g_realDInput8, "DllUnregisterServer"));
        g_realGetdfDIJoystick = reinterpret_cast<GetdfDIJoystickFn>(GetProcAddress(g_realDInput8, "GetdfDIJoystick"));
    }
    joyorder::LogDebug(g_config, "dinput8", "Initialized: found=%d enabled=%d dinput=%d devices=%zu",
                       g_config.found ? 1 : 0, g_config.enabled ? 1 : 0,
                       g_config.enableDInput ? 1 : 0, g_config.devices.size());
    return TRUE;
}

void EnsureInitialized() {
    InitOnceExecuteOnce(&g_initOnce, InitOnceCallback, nullptr, nullptr);
}

bool IsActive() {
    return g_config.found && g_config.enabled && g_config.enableDInput;
}

bool IsGameControllerDevType(DWORD dwDevType) {
    BYTE primary = static_cast<BYTE>(dwDevType & 0xFF);
    if (primary == DI8DEVTYPE_MOUSE || primary == DI8DEVTYPE_KEYBOARD || primary == DI8DEVTYPE_SCREENPOINTER) {
        return false;
    }
    return primary >= DI8DEVTYPE_JOYSTICK;
}

bool IsSystemMouseOrKeyboardGuid(REFGUID g) {
    return IsEqualGUID(g, GUID_SysMouse) ||
           IsEqualGUID(g, GUID_SysKeyboard) ||
           IsEqualGUID(g, GUID_SysMouseEm) ||
           IsEqualGUID(g, GUID_SysMouseEm2) ||
           IsEqualGUID(g, GUID_SysKeyboardEm) ||
           IsEqualGUID(g, GUID_SysKeyboardEm2);
}

__attribute__((noinline))
bool IsDipropJoystickId(REFGUID rguidProp) {
    // DIPROP_JOYSTICKID is MAKEDIPROP(15) — a sentinel address (15 % 4 != 0).
    // The inline-asm barrier prevents Clang -O2 from folding (&rguidProp == 15) to false
    // based on C++ reference alignment assumptions (alignof(GUID) == 4).
    uintptr_t addr = reinterpret_cast<uintptr_t>(&rguidProp);
    asm volatile("" : "+r"(addr));
    return addr == 15;
}

std::wstring AnsiToWide(const char* s) {
    if (!s || !*s) return L"";
    int len = MultiByteToWideChar(CP_ACP, 0, s, -1, nullptr, 0);
    if (len <= 1) return L"";
    std::wstring out(static_cast<size_t>(len - 1), L'\0');
    MultiByteToWideChar(CP_ACP, 0, s, -1, &out[0], len);
    return out;
}

struct GuidOrderEntry {
    GUID guidInstance;
    int logicalId;
};

struct EnumEntryA {
    DIDEVICEINSTANCEA inst;
    bool isGameCtrl;
};

struct EnumEntryW {
    DIDEVICEINSTANCEW inst;
    bool isGameCtrl;
};

struct SemanticsEntryW {
    DIDEVICEINSTANCEW inst;
    IDirectInputDevice8W* dev;
    DWORD dwFlags;
    bool isGameCtrl;
};

struct SemanticsEntryA {
    DIDEVICEINSTANCEA inst;
    IDirectInputDevice8A* dev;
    DWORD dwFlags;
    bool isGameCtrl;
};

template <typename EntryT>
std::wstring GetInstanceNameW(const EntryT& e);

template <>
std::wstring GetInstanceNameW<EnumEntryA>(const EnumEntryA& e) { return AnsiToWide(e.inst.tszInstanceName); }
template <>
std::wstring GetInstanceNameW<EnumEntryW>(const EnumEntryW& e) { return std::wstring(e.inst.tszInstanceName); }
template <>
std::wstring GetInstanceNameW<SemanticsEntryA>(const SemanticsEntryA& e) { return AnsiToWide(e.inst.tszInstanceName); }
template <>
std::wstring GetInstanceNameW<SemanticsEntryW>(const SemanticsEntryW& e) { return std::wstring(e.inst.tszInstanceName); }

template <typename EntryT>
std::wstring GetProductNameW(const EntryT& e);

template <>
std::wstring GetProductNameW<EnumEntryA>(const EnumEntryA& e) { return AnsiToWide(e.inst.tszProductName); }
template <>
std::wstring GetProductNameW<EnumEntryW>(const EnumEntryW& e) { return std::wstring(e.inst.tszProductName); }
template <>
std::wstring GetProductNameW<SemanticsEntryA>(const SemanticsEntryA& e) { return AnsiToWide(e.inst.tszProductName); }
template <>
std::wstring GetProductNameW<SemanticsEntryW>(const SemanticsEntryW& e) { return std::wstring(e.inst.tszProductName); }

template <typename EntryT>
std::vector<EntryT> FilterAndOrderControllers(const std::vector<EntryT>& allEntries) {
    std::vector<EntryT> nonControllers;
    std::vector<EntryT> controllers;
    for (const auto& e : allEntries) {
        if (e.isGameCtrl) {
            controllers.push_back(e);
        } else {
            nonControllers.push_back(e);
        }
    }

    const size_t cfgCount = g_config.devices.size();
    const size_t devCount = controllers.size();
    std::vector<int> devToSlot(devCount, -1);
    std::vector<bool> slotUsed(cfgCount, false);

    // Pass 1: exact instance GUID match
    for (size_t d = 0; d < devCount; ++d) {
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            if (g_config.devices[s].hasInstanceGuid &&
                IsEqualGUID(controllers[d].inst.guidInstance, g_config.devices[s].instanceGuid)) {
                devToSlot[d] = static_cast<int>(s);
                slotUsed[s] = true;
                break;
            }
        }
    }

    // Pass 2: product GUID + name match (fallback if USB port changed)
    for (size_t d = 0; d < devCount; ++d) {
        if (devToSlot[d] >= 0) continue;
        std::wstring instNameLower = joyorder::ToLowerW(GetInstanceNameW(controllers[d]));
        std::wstring prodNameLower = joyorder::ToLowerW(GetProductNameW(controllers[d]));
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            const auto& c = g_config.devices[s];
            if (c.hasProductGuid && IsEqualGUID(controllers[d].inst.guidProduct, c.productGuid)) {
                std::wstring cfgNameLower = joyorder::ToLowerW(c.name);
                if (cfgNameLower.empty() || cfgNameLower == instNameLower || cfgNameLower == prodNameLower) {
                    devToSlot[d] = static_cast<int>(s);
                    slotUsed[s] = true;
                    break;
                }
            }
        }
    }

    // Pass 3: VID/PID or name fallback
    for (size_t d = 0; d < devCount; ++d) {
        if (devToSlot[d] >= 0) continue;
        uint16_t vid = static_cast<uint16_t>(controllers[d].inst.guidProduct.Data1 & 0xFFFF);
        uint16_t pid = static_cast<uint16_t>((controllers[d].inst.guidProduct.Data1 >> 16) & 0xFFFF);
        std::wstring instNameLower = joyorder::ToLowerW(GetInstanceNameW(controllers[d]));
        std::wstring prodNameLower = joyorder::ToLowerW(GetProductNameW(controllers[d]));
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            const auto& c = g_config.devices[s];
            bool vidPidMatch = (c.vid != 0 && c.pid != 0 && c.vid == vid && c.pid == pid);
            std::wstring cfgNameLower = joyorder::ToLowerW(c.name);
            bool nameMatch = !cfgNameLower.empty() && (cfgNameLower == instNameLower || cfgNameLower == prodNameLower);
            if (vidPidMatch || nameMatch) {
                devToSlot[d] = static_cast<int>(s);
                slotUsed[s] = true;
                break;
            }
        }
    }

    std::vector<EntryT> result = std::move(nonControllers);

    // Emit matched controllers in exact configured order (0, 1, 2, ...)
    for (size_t s = 0; s < cfgCount; ++s) {
        for (size_t d = 0; d < devCount; ++d) {
            if (devToSlot[d] == static_cast<int>(s)) {
                result.push_back(controllers[d]);
                break;
            }
        }
    }

    // If hideUnlisted is false, append remaining controllers afterwards
    if (!g_config.hideUnlisted) {
        for (size_t d = 0; d < devCount; ++d) {
            if (devToSlot[d] < 0) {
                result.push_back(controllers[d]);
            }
        }
    }

    return result;
}

// ============================================================================
// IDirectInputDevice8W / IDirectInputDevice8A Wrappers
// Intercepts GetProperty(DIPROP_JOYSTICKID) so apps assign joystick numbers
// strictly in the configured logical order (0, 1, 2, ...).
// ============================================================================

class ProxyDirectInputDevice8W;
class ProxyDirectInputDevice8A;

class ProxyDirectInputDevice8W final : public IDirectInputDevice8W {
public:
    ProxyDirectInputDevice8W(IDirectInputDevice8W* real, int logicalJoyId)
        : m_real(real), m_logicalJoyId(logicalJoyId), m_refCount(1) {}

    ~ProxyDirectInputDevice8W() {
        if (m_real) {
            m_real->Release();
            m_real = nullptr;
        }
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, LPVOID* ppvObj) override {
        if (!ppvObj) return E_POINTER;
        *ppvObj = nullptr;
        if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IDirectInputDevice8W)) {
            AddRef();
            *ppvObj = static_cast<IDirectInputDevice8W*>(this);
            return S_OK;
        }
        if (IsEqualIID(riid, IID_IDirectInputDevice8A)) {
            IDirectInputDevice8A* realA = nullptr;
            HRESULT hr = m_real->QueryInterface(IID_IDirectInputDevice8A, reinterpret_cast<void**>(&realA));
            if (SUCCEEDED(hr) && realA) {
                *ppvObj = WrapDeviceA(realA, m_logicalJoyId);
                return S_OK;
            }
            return hr;
        }
        return m_real->QueryInterface(riid, ppvObj);
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return ++m_refCount; }
    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = --m_refCount;
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE GetCapabilities(LPDIDEVCAPS lpDIDevCaps) override { return m_real->GetCapabilities(lpDIDevCaps); }
    HRESULT STDMETHODCALLTYPE EnumObjects(LPDIENUMDEVICEOBJECTSCALLBACKW lpCallback, LPVOID pvRef, DWORD dwFlags) override { return m_real->EnumObjects(lpCallback, pvRef, dwFlags); }

    HRESULT STDMETHODCALLTYPE GetProperty(REFGUID rguidProp, LPDIPROPHEADER pdiph) override {
        if (IsActive() && m_logicalJoyId >= 0 && IsDipropJoystickId(rguidProp)) {
            if (pdiph && pdiph->dwSize >= sizeof(DIPROPDWORD)) {
                reinterpret_cast<LPDIPROPDWORD>(pdiph)->dwData = static_cast<DWORD>(m_logicalJoyId);
                joyorder::LogDebug(g_config, "dinput8", "GetProperty(W, DIPROP_JOYSTICKID) => %d", m_logicalJoyId);
                return DI_OK;
            }
        }
        return m_real->GetProperty(rguidProp, pdiph);
    }

    HRESULT STDMETHODCALLTYPE SetProperty(REFGUID rguidProp, LPCDIPROPHEADER pdiph) override { return m_real->SetProperty(rguidProp, pdiph); }
    HRESULT STDMETHODCALLTYPE Acquire() override { return m_real->Acquire(); }
    HRESULT STDMETHODCALLTYPE Unacquire() override { return m_real->Unacquire(); }
    HRESULT STDMETHODCALLTYPE GetDeviceState(DWORD cbData, LPVOID lpvData) override { return m_real->GetDeviceState(cbData, lpvData); }
    HRESULT STDMETHODCALLTYPE GetDeviceData(DWORD cbObjectData, LPDIDEVICEOBJECTDATA rgdod, LPDWORD pdwInOut, DWORD dwFlags) override { return m_real->GetDeviceData(cbObjectData, rgdod, pdwInOut, dwFlags); }
    HRESULT STDMETHODCALLTYPE SetDataFormat(LPCDIDATAFORMAT lpdf) override { return m_real->SetDataFormat(lpdf); }
    HRESULT STDMETHODCALLTYPE SetEventNotification(HANDLE hEvent) override { return m_real->SetEventNotification(hEvent); }
    HRESULT STDMETHODCALLTYPE SetCooperativeLevel(HWND hwnd, DWORD dwFlags) override { return m_real->SetCooperativeLevel(hwnd, dwFlags); }
    HRESULT STDMETHODCALLTYPE GetObjectInfo(LPDIDEVICEOBJECTINSTANCEW pdidoi, DWORD dwObj, DWORD dwHow) override { return m_real->GetObjectInfo(pdidoi, dwObj, dwHow); }
    HRESULT STDMETHODCALLTYPE GetDeviceInfo(LPDIDEVICEINSTANCEW pdidi) override { return m_real->GetDeviceInfo(pdidi); }
    HRESULT STDMETHODCALLTYPE RunControlPanel(HWND hwndOwner, DWORD dwFlags) override { return m_real->RunControlPanel(hwndOwner, dwFlags); }
    HRESULT STDMETHODCALLTYPE Initialize(HINSTANCE hinst, DWORD dwVersion, REFGUID rguid) override { return m_real->Initialize(hinst, dwVersion, rguid); }
    HRESULT STDMETHODCALLTYPE CreateEffect(REFGUID rguid, LPCDIEFFECT lpeff, LPDIRECTINPUTEFFECT* ppdeff, LPUNKNOWN punkOuter) override { return m_real->CreateEffect(rguid, lpeff, ppdeff, punkOuter); }
    HRESULT STDMETHODCALLTYPE EnumEffects(LPDIENUMEFFECTSCALLBACKW lpCallback, LPVOID pvRef, DWORD dwEffType) override { return m_real->EnumEffects(lpCallback, pvRef, dwEffType); }
    HRESULT STDMETHODCALLTYPE GetEffectInfo(LPDIEFFECTINFOW pdei, REFGUID rguid) override { return m_real->GetEffectInfo(pdei, rguid); }
    HRESULT STDMETHODCALLTYPE GetForceFeedbackState(LPDWORD pdwOut) override { return m_real->GetForceFeedbackState(pdwOut); }
    HRESULT STDMETHODCALLTYPE SendForceFeedbackCommand(DWORD dwFlags) override { return m_real->SendForceFeedbackCommand(dwFlags); }
    HRESULT STDMETHODCALLTYPE EnumCreatedEffectObjects(LPDIENUMCREATEDEFFECTOBJECTSCALLBACK lpCallback, LPVOID pvRef, DWORD fl) override { return m_real->EnumCreatedEffectObjects(lpCallback, pvRef, fl); }
    HRESULT STDMETHODCALLTYPE Escape(LPDIEFFESCAPE pesc) override { return m_real->Escape(pesc); }
    HRESULT STDMETHODCALLTYPE Poll() override { return m_real->Poll(); }
    HRESULT STDMETHODCALLTYPE SendDeviceData(DWORD cbObjectData, LPCDIDEVICEOBJECTDATA rgdod, LPDWORD pdwInOut, DWORD fl) override { return m_real->SendDeviceData(cbObjectData, rgdod, pdwInOut, fl); }
    HRESULT STDMETHODCALLTYPE EnumEffectsInFile(LPCWSTR lpszFileName, LPDIENUMEFFECTSINFILECALLBACK pec, LPVOID pvRef, DWORD dwFlags) override { return m_real->EnumEffectsInFile(lpszFileName, pec, pvRef, dwFlags); }
    HRESULT STDMETHODCALLTYPE WriteEffectToFile(LPCWSTR lpszFileName, DWORD dwEntries, LPDIFILEEFFECT rgDiFileEft, DWORD dwFlags) override { return m_real->WriteEffectToFile(lpszFileName, dwEntries, rgDiFileEft, dwFlags); }
    HRESULT STDMETHODCALLTYPE BuildActionMap(LPDIACTIONFORMATW lpdiaf, LPCWSTR lpszUserName, DWORD dwFlags) override { return m_real->BuildActionMap(lpdiaf, lpszUserName, dwFlags); }
    HRESULT STDMETHODCALLTYPE SetActionMap(LPDIACTIONFORMATW lpdiaf, LPCWSTR lpszUserName, DWORD dwFlags) override { return m_real->SetActionMap(lpdiaf, lpszUserName, dwFlags); }
    HRESULT STDMETHODCALLTYPE GetImageInfo(LPDIDEVICEIMAGEINFOHEADERW lpdiDevImageInfoHeader) override { return m_real->GetImageInfo(lpdiDevImageInfoHeader); }

private:
    static IDirectInputDevice8A* WrapDeviceA(IDirectInputDevice8A* realA, int logicalJoyId);

    IDirectInputDevice8W* m_real;
    int m_logicalJoyId;
    std::atomic<ULONG> m_refCount;
};

class ProxyDirectInputDevice8A final : public IDirectInputDevice8A {
public:
    ProxyDirectInputDevice8A(IDirectInputDevice8A* real, int logicalJoyId)
        : m_real(real), m_logicalJoyId(logicalJoyId), m_refCount(1) {}

    ~ProxyDirectInputDevice8A() {
        if (m_real) {
            m_real->Release();
            m_real = nullptr;
        }
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, LPVOID* ppvObj) override {
        if (!ppvObj) return E_POINTER;
        *ppvObj = nullptr;
        if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IDirectInputDevice8A)) {
            AddRef();
            *ppvObj = static_cast<IDirectInputDevice8A*>(this);
            return S_OK;
        }
        if (IsEqualIID(riid, IID_IDirectInputDevice8W)) {
            IDirectInputDevice8W* realW = nullptr;
            HRESULT hr = m_real->QueryInterface(IID_IDirectInputDevice8W, reinterpret_cast<void**>(&realW));
            if (SUCCEEDED(hr) && realW) {
                *ppvObj = new ProxyDirectInputDevice8W(realW, m_logicalJoyId);
                return S_OK;
            }
            return hr;
        }
        return m_real->QueryInterface(riid, ppvObj);
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return ++m_refCount; }
    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = --m_refCount;
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE GetCapabilities(LPDIDEVCAPS lpDIDevCaps) override { return m_real->GetCapabilities(lpDIDevCaps); }
    HRESULT STDMETHODCALLTYPE EnumObjects(LPDIENUMDEVICEOBJECTSCALLBACKA lpCallback, LPVOID pvRef, DWORD dwFlags) override { return m_real->EnumObjects(lpCallback, pvRef, dwFlags); }

    HRESULT STDMETHODCALLTYPE GetProperty(REFGUID rguidProp, LPDIPROPHEADER pdiph) override {
        if (IsActive() && m_logicalJoyId >= 0 && IsDipropJoystickId(rguidProp)) {
            if (pdiph && pdiph->dwSize >= sizeof(DIPROPDWORD)) {
                reinterpret_cast<LPDIPROPDWORD>(pdiph)->dwData = static_cast<DWORD>(m_logicalJoyId);
                joyorder::LogDebug(g_config, "dinput8", "GetProperty(A, DIPROP_JOYSTICKID) => %d", m_logicalJoyId);
                return DI_OK;
            }
        }
        return m_real->GetProperty(rguidProp, pdiph);
    }

    HRESULT STDMETHODCALLTYPE SetProperty(REFGUID rguidProp, LPCDIPROPHEADER pdiph) override { return m_real->SetProperty(rguidProp, pdiph); }
    HRESULT STDMETHODCALLTYPE Acquire() override { return m_real->Acquire(); }
    HRESULT STDMETHODCALLTYPE Unacquire() override { return m_real->Unacquire(); }
    HRESULT STDMETHODCALLTYPE GetDeviceState(DWORD cbData, LPVOID lpvData) override { return m_real->GetDeviceState(cbData, lpvData); }
    HRESULT STDMETHODCALLTYPE GetDeviceData(DWORD cbObjectData, LPDIDEVICEOBJECTDATA rgdod, LPDWORD pdwInOut, DWORD dwFlags) override { return m_real->GetDeviceData(cbObjectData, rgdod, pdwInOut, dwFlags); }
    HRESULT STDMETHODCALLTYPE SetDataFormat(LPCDIDATAFORMAT lpdf) override { return m_real->SetDataFormat(lpdf); }
    HRESULT STDMETHODCALLTYPE SetEventNotification(HANDLE hEvent) override { return m_real->SetEventNotification(hEvent); }
    HRESULT STDMETHODCALLTYPE SetCooperativeLevel(HWND hwnd, DWORD dwFlags) override { return m_real->SetCooperativeLevel(hwnd, dwFlags); }
    HRESULT STDMETHODCALLTYPE GetObjectInfo(LPDIDEVICEOBJECTINSTANCEA pdidoi, DWORD dwObj, DWORD dwHow) override { return m_real->GetObjectInfo(pdidoi, dwObj, dwHow); }
    HRESULT STDMETHODCALLTYPE GetDeviceInfo(LPDIDEVICEINSTANCEA pdidi) override { return m_real->GetDeviceInfo(pdidi); }
    HRESULT STDMETHODCALLTYPE RunControlPanel(HWND hwndOwner, DWORD dwFlags) override { return m_real->RunControlPanel(hwndOwner, dwFlags); }
    HRESULT STDMETHODCALLTYPE Initialize(HINSTANCE hinst, DWORD dwVersion, REFGUID rguid) override { return m_real->Initialize(hinst, dwVersion, rguid); }
    HRESULT STDMETHODCALLTYPE CreateEffect(REFGUID rguid, LPCDIEFFECT lpeff, LPDIRECTINPUTEFFECT* ppdeff, LPUNKNOWN punkOuter) override { return m_real->CreateEffect(rguid, lpeff, ppdeff, punkOuter); }
    HRESULT STDMETHODCALLTYPE EnumEffects(LPDIENUMEFFECTSCALLBACKA lpCallback, LPVOID pvRef, DWORD dwEffType) override { return m_real->EnumEffects(lpCallback, pvRef, dwEffType); }
    HRESULT STDMETHODCALLTYPE GetEffectInfo(LPDIEFFECTINFOA pdei, REFGUID rguid) override { return m_real->GetEffectInfo(pdei, rguid); }
    HRESULT STDMETHODCALLTYPE GetForceFeedbackState(LPDWORD pdwOut) override { return m_real->GetForceFeedbackState(pdwOut); }
    HRESULT STDMETHODCALLTYPE SendForceFeedbackCommand(DWORD dwFlags) override { return m_real->SendForceFeedbackCommand(dwFlags); }
    HRESULT STDMETHODCALLTYPE EnumCreatedEffectObjects(LPDIENUMCREATEDEFFECTOBJECTSCALLBACK lpCallback, LPVOID pvRef, DWORD fl) override { return m_real->EnumCreatedEffectObjects(lpCallback, pvRef, fl); }
    HRESULT STDMETHODCALLTYPE Escape(LPDIEFFESCAPE pesc) override { return m_real->Escape(pesc); }
    HRESULT STDMETHODCALLTYPE Poll() override { return m_real->Poll(); }
    HRESULT STDMETHODCALLTYPE SendDeviceData(DWORD cbObjectData, LPCDIDEVICEOBJECTDATA rgdod, LPDWORD pdwInOut, DWORD fl) override { return m_real->SendDeviceData(cbObjectData, rgdod, pdwInOut, fl); }
    HRESULT STDMETHODCALLTYPE EnumEffectsInFile(LPCSTR lpszFileName, LPDIENUMEFFECTSINFILECALLBACK pec, LPVOID pvRef, DWORD dwFlags) override { return m_real->EnumEffectsInFile(lpszFileName, pec, pvRef, dwFlags); }
    HRESULT STDMETHODCALLTYPE WriteEffectToFile(LPCSTR lpszFileName, DWORD dwEntries, LPDIFILEEFFECT rgDiFileEft, DWORD dwFlags) override { return m_real->WriteEffectToFile(lpszFileName, dwEntries, rgDiFileEft, dwFlags); }
    HRESULT STDMETHODCALLTYPE BuildActionMap(LPDIACTIONFORMATA lpdiaf, LPCSTR lpszUserName, DWORD dwFlags) override { return m_real->BuildActionMap(lpdiaf, lpszUserName, dwFlags); }
    HRESULT STDMETHODCALLTYPE SetActionMap(LPDIACTIONFORMATA lpdiaf, LPCSTR lpszUserName, DWORD dwFlags) override { return m_real->SetActionMap(lpdiaf, lpszUserName, dwFlags); }
    HRESULT STDMETHODCALLTYPE GetImageInfo(LPDIDEVICEIMAGEINFOHEADERA lpdiDevImageInfoHeader) override { return m_real->GetImageInfo(lpdiDevImageInfoHeader); }

private:
    IDirectInputDevice8A* m_real;
    int m_logicalJoyId;
    std::atomic<ULONG> m_refCount;
};

IDirectInputDevice8A* ProxyDirectInputDevice8W::WrapDeviceA(IDirectInputDevice8A* realA, int logicalJoyId) {
    return new ProxyDirectInputDevice8A(realA, logicalJoyId);
}

// ============================================================================
// Static __stdcall callbacks for x86 + x64 compatibility
// ============================================================================

static BOOL CALLBACK CollectEnumEntryWCb(LPCDIDEVICEINSTANCEW lpddi, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<EnumEntryW>*>(pv);
    EnumEntryW entry{};
    entry.inst = *lpddi;
    entry.isGameCtrl = IsGameControllerDevType(lpddi->dwDevType);
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK CollectEnumEntryWAllCtrlCb(LPCDIDEVICEINSTANCEW lpddi, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<EnumEntryW>*>(pv);
    EnumEntryW entry{};
    entry.inst = *lpddi;
    entry.isGameCtrl = true;
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK CollectEnumEntryACb(LPCDIDEVICEINSTANCEA lpddi, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<EnumEntryA>*>(pv);
    EnumEntryA entry{};
    entry.inst = *lpddi;
    entry.isGameCtrl = IsGameControllerDevType(lpddi->dwDevType);
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK CollectEnumEntryAAllCtrlCb(LPCDIDEVICEINSTANCEA lpddi, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<EnumEntryA>*>(pv);
    EnumEntryA entry{};
    entry.inst = *lpddi;
    entry.isGameCtrl = true;
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK CollectSemanticsWCb(LPCDIDEVICEINSTANCEW lpddi, LPDIRECTINPUTDEVICE8W lpdid, DWORD dwFlags, DWORD, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<SemanticsEntryW>*>(pv);
    SemanticsEntryW entry{};
    entry.inst = *lpddi;
    entry.dev = lpdid;
    if (entry.dev) entry.dev->AddRef();
    entry.dwFlags = dwFlags;
    entry.isGameCtrl = IsGameControllerDevType(lpddi->dwDevType);
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK CollectSemanticsACb(LPCDIDEVICEINSTANCEA lpddi, LPDIRECTINPUTDEVICE8A lpdid, DWORD dwFlags, DWORD, LPVOID pv) {
    auto* vec = reinterpret_cast<std::vector<SemanticsEntryA>*>(pv);
    SemanticsEntryA entry{};
    entry.inst = *lpddi;
    entry.dev = lpdid;
    if (entry.dev) entry.dev->AddRef();
    entry.dwFlags = dwFlags;
    entry.isGameCtrl = IsGameControllerDevType(lpddi->dwDevType);
    vec->push_back(entry);
    return DIENUM_CONTINUE;
}

// Forward declarations
class ProxyDirectInput8A;
class ProxyDirectInput8W;

class ProxyDirectInput8W final : public IDirectInput8W {
public:
    explicit ProxyDirectInput8W(IDirectInput8W* real) : m_real(real), m_refCount(1) {}
    ~ProxyDirectInput8W() {
        if (m_real) {
            m_real->Release();
            m_real = nullptr;
        }
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, LPVOID* ppvObj) override {
        if (!ppvObj) return E_POINTER;
        *ppvObj = nullptr;
        if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IDirectInput8W)) {
            AddRef();
            *ppvObj = static_cast<IDirectInput8W*>(this);
            return S_OK;
        }
        if (IsEqualIID(riid, IID_IDirectInput8A)) {
            IDirectInput8A* realA = nullptr;
            HRESULT hr = m_real->QueryInterface(IID_IDirectInput8A, reinterpret_cast<void**>(&realA));
            if (SUCCEEDED(hr) && realA) {
                *ppvObj = WrapA(realA);
                return S_OK;
            }
            return hr;
        }
        return m_real->QueryInterface(riid, ppvObj);
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return ++m_refCount; }
    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = --m_refCount;
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE CreateDevice(REFGUID rguid, LPDIRECTINPUTDEVICE8W* lplpDirectInputDevice, LPUNKNOWN pUnkOuter) override {
        if (IsActive() && !IsSystemMouseOrKeyboardGuid(rguid)) {
            EnsureCachePopulated();
            if (g_config.hideUnlisted && IsHiddenLocked(rguid)) {
                joyorder::LogDebug(g_config, "dinput8", "Blocked CreateDevice(W) for hidden controller %s",
                                   joyorder::GuidToString(rguid).c_str());
                if (lplpDirectInputDevice) *lplpDirectInputDevice = nullptr;
                return DIERR_DEVICENOTREG;
            }
            int logicalId = GetLogicalIdLocked(rguid);
            IDirectInputDevice8W* realDev = nullptr;
            HRESULT hr = m_real->CreateDevice(rguid, &realDev, pUnkOuter);
            if (SUCCEEDED(hr) && realDev && lplpDirectInputDevice) {
                if (logicalId >= 0) {
                    *lplpDirectInputDevice = new ProxyDirectInputDevice8W(realDev, logicalId);
                } else {
                    *lplpDirectInputDevice = realDev;
                }
            }
            return hr;
        }
        return m_real->CreateDevice(rguid, lplpDirectInputDevice, pUnkOuter);
    }

    HRESULT STDMETHODCALLTYPE EnumDevices(DWORD dwDevType, LPDIENUMDEVICESCALLBACKW lpCallback, LPVOID pvRef, DWORD dwFlags) override {
        if (!IsActive() || !lpCallback) {
            return m_real->EnumDevices(dwDevType, lpCallback, pvRef, dwFlags);
        }

        std::vector<EnumEntryW> collected;
        HRESULT hr = m_real->EnumDevices(dwDevType, CollectEnumEntryWCb, &collected, dwFlags);
        if (FAILED(hr)) {
            return hr;
        }

        std::vector<EnumEntryW> ordered = FilterAndOrderControllers(collected);
        UpdateCache(collected, ordered);

        joyorder::LogDebug(g_config, "dinput8", "EnumDevices(W) dwDevType=%lu: raw=%zu -> filtered=%zu",
                           static_cast<unsigned long>(dwDevType), collected.size(), ordered.size());

        int logIdx = 0;
        for (const auto& e : ordered) {
            if (e.isGameCtrl) {
                joyorder::LogDebug(g_config, "dinput8", "  -> #%d: %s (%s)",
                                   logIdx++,
                                   joyorder::WideToUtf8(e.inst.tszInstanceName).c_str(),
                                   joyorder::GuidToString(e.inst.guidInstance).c_str());
            }
            if (lpCallback(&e.inst, pvRef) == DIENUM_STOP) {
                break;
            }
        }
        return DI_OK;
    }

    HRESULT STDMETHODCALLTYPE GetDeviceStatus(REFGUID rguidInstance) override {
        if (IsActive() && g_config.hideUnlisted && !IsSystemMouseOrKeyboardGuid(rguidInstance)) {
            EnsureCachePopulated();
            if (IsHiddenLocked(rguidInstance)) {
                return DIERR_DEVICENOTREG;
            }
        }
        return m_real->GetDeviceStatus(rguidInstance);
    }

    HRESULT STDMETHODCALLTYPE RunControlPanel(HWND hwndOwner, DWORD dwFlags) override { return m_real->RunControlPanel(hwndOwner, dwFlags); }
    HRESULT STDMETHODCALLTYPE Initialize(HINSTANCE hinst, DWORD dwVersion) override { return m_real->Initialize(hinst, dwVersion); }
    HRESULT STDMETHODCALLTYPE FindDevice(REFGUID rguidClass, LPCWSTR ptszName, LPGUID pguidInstance) override { return m_real->FindDevice(rguidClass, ptszName, pguidInstance); }

    HRESULT STDMETHODCALLTYPE EnumDevicesBySemantics(LPCWSTR ptszUserName, LPDIACTIONFORMATW lpdiActionFormat,
                                                     LPDIENUMDEVICESBYSEMANTICSCBW lpCallback, LPVOID pvRef, DWORD dwFlags) override {
        if (!IsActive() || !lpCallback) {
            return m_real->EnumDevicesBySemantics(ptszUserName, lpdiActionFormat, lpCallback, pvRef, dwFlags);
        }

        std::vector<SemanticsEntryW> collected;
        HRESULT hr = m_real->EnumDevicesBySemantics(ptszUserName, lpdiActionFormat, CollectSemanticsWCb, &collected, dwFlags);
        if (FAILED(hr)) {
            for (auto& e : collected) { if (e.dev) e.dev->Release(); }
            return hr;
        }

        std::vector<SemanticsEntryW> ordered = FilterAndOrderControllers(collected);

        int nextLogicalId = 0;
        const size_t total = ordered.size();
        for (size_t i = 0; i < total; ++i) {
            DWORD remaining = static_cast<DWORD>(total - 1 - i);
            IDirectInputDevice8W* passDev = ordered[i].dev;
            ProxyDirectInputDevice8W* wrapped = nullptr;
            if (ordered[i].isGameCtrl && passDev) {
                passDev->AddRef();
                wrapped = new ProxyDirectInputDevice8W(passDev, nextLogicalId++);
                passDev = wrapped;
            }
            BOOL cont = lpCallback(&ordered[i].inst, passDev, ordered[i].dwFlags, remaining, pvRef);
            if (wrapped) wrapped->Release();
            if (cont == DIENUM_STOP) break;
        }

        for (auto& e : collected) {
            if (e.dev) e.dev->Release();
        }
        return DI_OK;
    }

    HRESULT STDMETHODCALLTYPE ConfigureDevices(LPDICONFIGUREDEVICESCALLBACK lpdiCallback, LPDICONFIGUREDEVICESPARAMSW lpdiCDParams,
                                               DWORD dwFlags, LPVOID pvRefData) override {
        return m_real->ConfigureDevices(lpdiCallback, lpdiCDParams, dwFlags, pvRefData);
    }

private:
    static IDirectInput8A* WrapA(IDirectInput8A* realA);

    void UpdateCache(const std::vector<EnumEntryW>& raw, const std::vector<EnumEntryW>& allowed) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        m_hiddenGuids.clear();
        m_guidOrder.clear();

        int logicalIdx = 0;
        for (const auto& a : allowed) {
            if (a.isGameCtrl) {
                m_guidOrder.push_back({a.inst.guidInstance, logicalIdx++});
            }
        }
        for (const auto& r : raw) {
            if (!r.isGameCtrl) continue;
            bool isAllowed = false;
            for (const auto& a : allowed) {
                if (IsEqualGUID(a.inst.guidInstance, r.inst.guidInstance)) {
                    isAllowed = true;
                    break;
                }
            }
            if (!isAllowed) {
                m_hiddenGuids.push_back(r.inst.guidInstance);
            }
        }
        m_cachePopulated = true;
    }

    void EnsureCachePopulated() {
        {
            std::lock_guard<std::mutex> lk(m_cacheMutex);
            if (m_cachePopulated) return;
        }
        std::vector<EnumEntryW> collected;
        if (SUCCEEDED(m_real->EnumDevices(DI8DEVCLASS_GAMECTRL, CollectEnumEntryWAllCtrlCb, &collected, DIEDFL_ATTACHEDONLY))) {
            std::vector<EnumEntryW> ordered = FilterAndOrderControllers(collected);
            UpdateCache(collected, ordered);
        }
    }

    bool IsHiddenLocked(REFGUID guid) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        for (const auto& h : m_hiddenGuids) {
            if (IsEqualGUID(h, guid)) return true;
        }
        return false;
    }

    int GetLogicalIdLocked(REFGUID guid) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        for (const auto& o : m_guidOrder) {
            if (IsEqualGUID(o.guidInstance, guid)) return o.logicalId;
        }
        return -1;
    }

    IDirectInput8W* m_real;
    std::atomic<ULONG> m_refCount;
    std::mutex m_cacheMutex;
    bool m_cachePopulated = false;
    std::vector<GUID> m_hiddenGuids;
    std::vector<GuidOrderEntry> m_guidOrder;
};

class ProxyDirectInput8A final : public IDirectInput8A {
public:
    explicit ProxyDirectInput8A(IDirectInput8A* real) : m_real(real), m_refCount(1) {}
    ~ProxyDirectInput8A() {
        if (m_real) {
            m_real->Release();
            m_real = nullptr;
        }
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, LPVOID* ppvObj) override {
        if (!ppvObj) return E_POINTER;
        *ppvObj = nullptr;
        if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IDirectInput8A)) {
            AddRef();
            *ppvObj = static_cast<IDirectInput8A*>(this);
            return S_OK;
        }
        if (IsEqualIID(riid, IID_IDirectInput8W)) {
            IDirectInput8W* realW = nullptr;
            HRESULT hr = m_real->QueryInterface(IID_IDirectInput8W, reinterpret_cast<void**>(&realW));
            if (SUCCEEDED(hr) && realW) {
                *ppvObj = new ProxyDirectInput8W(realW);
                return S_OK;
            }
            return hr;
        }
        return m_real->QueryInterface(riid, ppvObj);
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return ++m_refCount; }
    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = --m_refCount;
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE CreateDevice(REFGUID rguid, LPDIRECTINPUTDEVICE8A* lplpDirectInputDevice, LPUNKNOWN pUnkOuter) override {
        if (IsActive() && !IsSystemMouseOrKeyboardGuid(rguid)) {
            EnsureCachePopulated();
            if (g_config.hideUnlisted && IsHiddenLocked(rguid)) {
                joyorder::LogDebug(g_config, "dinput8", "Blocked CreateDevice(A) for hidden controller %s",
                                   joyorder::GuidToString(rguid).c_str());
                if (lplpDirectInputDevice) *lplpDirectInputDevice = nullptr;
                return DIERR_DEVICENOTREG;
            }
            int logicalId = GetLogicalIdLocked(rguid);
            IDirectInputDevice8A* realDev = nullptr;
            HRESULT hr = m_real->CreateDevice(rguid, &realDev, pUnkOuter);
            if (SUCCEEDED(hr) && realDev && lplpDirectInputDevice) {
                if (logicalId >= 0) {
                    *lplpDirectInputDevice = new ProxyDirectInputDevice8A(realDev, logicalId);
                } else {
                    *lplpDirectInputDevice = realDev;
                }
            }
            return hr;
        }
        return m_real->CreateDevice(rguid, lplpDirectInputDevice, pUnkOuter);
    }

    HRESULT STDMETHODCALLTYPE EnumDevices(DWORD dwDevType, LPDIENUMDEVICESCALLBACKA lpCallback, LPVOID pvRef, DWORD dwFlags) override {
        if (!IsActive() || !lpCallback) {
            return m_real->EnumDevices(dwDevType, lpCallback, pvRef, dwFlags);
        }

        std::vector<EnumEntryA> collected;
        HRESULT hr = m_real->EnumDevices(dwDevType, CollectEnumEntryACb, &collected, dwFlags);
        if (FAILED(hr)) {
            return hr;
        }

        std::vector<EnumEntryA> ordered = FilterAndOrderControllers(collected);
        UpdateCache(collected, ordered);

        joyorder::LogDebug(g_config, "dinput8", "EnumDevices(A) dwDevType=%lu: raw=%zu -> filtered=%zu",
                           static_cast<unsigned long>(dwDevType), collected.size(), ordered.size());

        int logIdx = 0;
        for (const auto& e : ordered) {
            if (e.isGameCtrl) {
                joyorder::LogDebug(g_config, "dinput8", "  -> #%d: %s (%s)",
                                   logIdx++,
                                   e.inst.tszInstanceName,
                                   joyorder::GuidToString(e.inst.guidInstance).c_str());
            }
            if (lpCallback(&e.inst, pvRef) == DIENUM_STOP) {
                break;
            }
        }
        return DI_OK;
    }

    HRESULT STDMETHODCALLTYPE GetDeviceStatus(REFGUID rguidInstance) override {
        if (IsActive() && g_config.hideUnlisted && !IsSystemMouseOrKeyboardGuid(rguidInstance)) {
            EnsureCachePopulated();
            if (IsHiddenLocked(rguidInstance)) {
                return DIERR_DEVICENOTREG;
            }
        }
        return m_real->GetDeviceStatus(rguidInstance);
    }

    HRESULT STDMETHODCALLTYPE RunControlPanel(HWND hwndOwner, DWORD dwFlags) override { return m_real->RunControlPanel(hwndOwner, dwFlags); }
    HRESULT STDMETHODCALLTYPE Initialize(HINSTANCE hinst, DWORD dwVersion) override { return m_real->Initialize(hinst, dwVersion); }
    HRESULT STDMETHODCALLTYPE FindDevice(REFGUID rguidClass, LPCSTR ptszName, LPGUID pguidInstance) override { return m_real->FindDevice(rguidClass, ptszName, pguidInstance); }

    HRESULT STDMETHODCALLTYPE EnumDevicesBySemantics(LPCSTR ptszUserName, LPDIACTIONFORMATA lpdiActionFormat,
                                                     LPDIENUMDEVICESBYSEMANTICSCBA lpCallback, LPVOID pvRef, DWORD dwFlags) override {
        if (!IsActive() || !lpCallback) {
            return m_real->EnumDevicesBySemantics(ptszUserName, lpdiActionFormat, lpCallback, pvRef, dwFlags);
        }

        std::vector<SemanticsEntryA> collected;
        HRESULT hr = m_real->EnumDevicesBySemantics(ptszUserName, lpdiActionFormat, CollectSemanticsACb, &collected, dwFlags);
        if (FAILED(hr)) {
            for (auto& e : collected) { if (e.dev) e.dev->Release(); }
            return hr;
        }

        std::vector<SemanticsEntryA> ordered = FilterAndOrderControllers(collected);

        int nextLogicalId = 0;
        const size_t total = ordered.size();
        for (size_t i = 0; i < total; ++i) {
            DWORD remaining = static_cast<DWORD>(total - 1 - i);
            IDirectInputDevice8A* passDev = ordered[i].dev;
            ProxyDirectInputDevice8A* wrapped = nullptr;
            if (ordered[i].isGameCtrl && passDev) {
                passDev->AddRef();
                wrapped = new ProxyDirectInputDevice8A(passDev, nextLogicalId++);
                passDev = wrapped;
            }
            BOOL cont = lpCallback(&ordered[i].inst, passDev, ordered[i].dwFlags, remaining, pvRef);
            if (wrapped) wrapped->Release();
            if (cont == DIENUM_STOP) break;
        }

        for (auto& e : collected) {
            if (e.dev) e.dev->Release();
        }
        return DI_OK;
    }

    HRESULT STDMETHODCALLTYPE ConfigureDevices(LPDICONFIGUREDEVICESCALLBACK lpdiCallback, LPDICONFIGUREDEVICESPARAMSA lpdiCDParams,
                                               DWORD dwFlags, LPVOID pvRefData) override {
        return m_real->ConfigureDevices(lpdiCallback, lpdiCDParams, dwFlags, pvRefData);
    }

private:
    void UpdateCache(const std::vector<EnumEntryA>& raw, const std::vector<EnumEntryA>& allowed) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        m_hiddenGuids.clear();
        m_guidOrder.clear();

        int logicalIdx = 0;
        for (const auto& a : allowed) {
            if (a.isGameCtrl) {
                m_guidOrder.push_back({a.inst.guidInstance, logicalIdx++});
            }
        }
        for (const auto& r : raw) {
            if (!r.isGameCtrl) continue;
            bool isAllowed = false;
            for (const auto& a : allowed) {
                if (IsEqualGUID(a.inst.guidInstance, r.inst.guidInstance)) {
                    isAllowed = true;
                    break;
                }
            }
            if (!isAllowed) {
                m_hiddenGuids.push_back(r.inst.guidInstance);
            }
        }
        m_cachePopulated = true;
    }

    void EnsureCachePopulated() {
        {
            std::lock_guard<std::mutex> lk(m_cacheMutex);
            if (m_cachePopulated) return;
        }
        std::vector<EnumEntryA> collected;
        if (SUCCEEDED(m_real->EnumDevices(DI8DEVCLASS_GAMECTRL, CollectEnumEntryAAllCtrlCb, &collected, DIEDFL_ATTACHEDONLY))) {
            std::vector<EnumEntryA> ordered = FilterAndOrderControllers(collected);
            UpdateCache(collected, ordered);
        }
    }

    bool IsHiddenLocked(REFGUID guid) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        for (const auto& h : m_hiddenGuids) {
            if (IsEqualGUID(h, guid)) return true;
        }
        return false;
    }

    int GetLogicalIdLocked(REFGUID guid) {
        std::lock_guard<std::mutex> lk(m_cacheMutex);
        for (const auto& o : m_guidOrder) {
            if (IsEqualGUID(o.guidInstance, guid)) return o.logicalId;
        }
        return -1;
    }

    IDirectInput8A* m_real;
    std::atomic<ULONG> m_refCount;
    std::mutex m_cacheMutex;
    bool m_cachePopulated = false;
    std::vector<GUID> m_hiddenGuids;
    std::vector<GuidOrderEntry> m_guidOrder;
};

IDirectInput8A* ProxyDirectInput8W::WrapA(IDirectInput8A* realA) {
    return new ProxyDirectInput8A(realA);
}

class ProxyClassFactory final : public IClassFactory {
public:
    explicit ProxyClassFactory(IClassFactory* real) : m_real(real), m_refCount(1) {}
    ~ProxyClassFactory() {
        if (m_real) m_real->Release();
    }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppvObject) override {
        if (!ppvObject) return E_POINTER;
        *ppvObject = nullptr;
        if (IsEqualIID(riid, IID_IUnknown) || IsEqualIID(riid, IID_IClassFactory)) {
            AddRef();
            *ppvObject = static_cast<IClassFactory*>(this);
            return S_OK;
        }
        return m_real->QueryInterface(riid, ppvObject);
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return ++m_refCount; }
    ULONG STDMETHODCALLTYPE Release() override {
        ULONG r = --m_refCount;
        if (r == 0) delete this;
        return r;
    }

    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* pUnkOuter, REFIID riid, void** ppvObject) override {
        HRESULT hr = m_real->CreateInstance(pUnkOuter, riid, ppvObject);
        if (SUCCEEDED(hr) && ppvObject && *ppvObject) {
            if (IsEqualIID(riid, IID_IDirectInput8W)) {
                *ppvObject = new ProxyDirectInput8W(reinterpret_cast<IDirectInput8W*>(*ppvObject));
            } else if (IsEqualIID(riid, IID_IDirectInput8A)) {
                *ppvObject = new ProxyDirectInput8A(reinterpret_cast<IDirectInput8A*>(*ppvObject));
            }
        }
        return hr;
    }

    HRESULT STDMETHODCALLTYPE LockServer(BOOL fLock) override { return m_real->LockServer(fLock); }

private:
    IClassFactory* m_real;
    std::atomic<ULONG> m_refCount;
};

} // namespace

extern "C" {

BOOL WINAPI DllMain(HINSTANCE hinstDLL, DWORD fdwReason, LPVOID) {
    if (fdwReason == DLL_PROCESS_ATTACH) {
        g_selfModule = hinstDLL;
        DisableThreadLibraryCalls(hinstDLL);
    }
    return TRUE;
}

HRESULT WINAPI Proxy_DirectInput8Create(HINSTANCE hinst, DWORD dwVersion, REFIID riidltf, LPVOID* ppvOut, LPUNKNOWN punkOuter) {
    EnsureInitialized();
    if (!g_realDirectInput8Create) {
        return E_FAIL;
    }
    HRESULT hr = g_realDirectInput8Create(hinst, dwVersion, riidltf, ppvOut, punkOuter);
    if (SUCCEEDED(hr) && ppvOut && *ppvOut) {
        if (IsEqualIID(riidltf, IID_IDirectInput8W)) {
            *ppvOut = new ProxyDirectInput8W(reinterpret_cast<IDirectInput8W*>(*ppvOut));
        } else if (IsEqualIID(riidltf, IID_IDirectInput8A)) {
            *ppvOut = new ProxyDirectInput8A(reinterpret_cast<IDirectInput8A*>(*ppvOut));
        }
    }
    return hr;
}

HRESULT WINAPI Proxy_DllCanUnloadNow() {
    EnsureInitialized();
    return g_realDllCanUnloadNow ? g_realDllCanUnloadNow() : S_FALSE;
}

HRESULT WINAPI Proxy_DllGetClassObject(REFCLSID rclsid, REFIID riid, LPVOID* ppv) {
    EnsureInitialized();
    if (!g_realDllGetClassObject) return CLASS_E_CLASSNOTAVAILABLE;
    HRESULT hr = g_realDllGetClassObject(rclsid, riid, ppv);
    if (SUCCEEDED(hr) && ppv && *ppv && IsEqualCLSID(rclsid, CLSID_DirectInput8) && IsEqualIID(riid, IID_IClassFactory)) {
        *ppv = new ProxyClassFactory(reinterpret_cast<IClassFactory*>(*ppv));
    }
    return hr;
}

HRESULT WINAPI Proxy_DllRegisterServer() {
    EnsureInitialized();
    return g_realDllRegisterServer ? g_realDllRegisterServer() : E_FAIL;
}

HRESULT WINAPI Proxy_DllUnregisterServer() {
    EnsureInitialized();
    return g_realDllUnregisterServer ? g_realDllUnregisterServer() : E_FAIL;
}

LPCDIDATAFORMAT WINAPI Proxy_GetdfDIJoystick() {
    EnsureInitialized();
    return g_realGetdfDIJoystick ? g_realGetdfDIJoystick() : nullptr;
}

const char* WINAPI JoyOrder_GetProxySignature() {
    return "JOYORDER_PROXY_DINPUT8_V1";
}

} // extern "C"
