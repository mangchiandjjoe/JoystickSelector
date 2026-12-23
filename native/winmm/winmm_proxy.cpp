#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <mmsystem.h>

#include <mutex>
#include <vector>
#include <string>

#include "../common/config.h"
#include "../common/win_utils.h"
#include "winmm_table.inc"

extern "C" {
void* g_winmm_procs[kWinmmForwardCount] = {};
}

namespace {

HMODULE g_selfModule = nullptr;
HMODULE g_realWinmm = nullptr;
INIT_ONCE g_initOnce = INIT_ONCE_STATIC_INIT;
joyorder::ProxyConfig g_config;
std::mutex g_mapMutex;
std::vector<UINT> g_logicalToPhysical;
bool g_mapBuilt = false;

using JoyGetNumDevsFn = UINT(WINAPI*)();
using JoyGetDevCapsAFn = MMRESULT(WINAPI*)(UINT_PTR, LPJOYCAPSA, UINT);
using JoyGetDevCapsWFn = MMRESULT(WINAPI*)(UINT_PTR, LPJOYCAPSW, UINT);
using JoyGetPosFn = MMRESULT(WINAPI*)(UINT, LPJOYINFO);
using JoyGetPosExFn = MMRESULT(WINAPI*)(UINT, LPJOYINFOEX);
using JoyGetThresholdFn = MMRESULT(WINAPI*)(UINT, LPUINT);
using JoySetThresholdFn = MMRESULT(WINAPI*)(UINT, UINT);
using JoySetCaptureFn = MMRESULT(WINAPI*)(HWND, UINT, UINT, BOOL);
using JoyReleaseCaptureFn = MMRESULT(WINAPI*)(UINT);
using JoyConfigChangedFn = MMRESULT(WINAPI*)(DWORD);

JoyGetNumDevsFn g_realJoyGetNumDevs = nullptr;
JoyGetDevCapsAFn g_realJoyGetDevCapsA = nullptr;
JoyGetDevCapsWFn g_realJoyGetDevCapsW = nullptr;
JoyGetPosFn g_realJoyGetPos = nullptr;
JoyGetPosExFn g_realJoyGetPosEx = nullptr;
JoyGetThresholdFn g_realJoyGetThreshold = nullptr;
JoySetThresholdFn g_realJoySetThreshold = nullptr;
JoySetCaptureFn g_realJoySetCapture = nullptr;
JoyReleaseCaptureFn g_realJoyReleaseCapture = nullptr;
JoyConfigChangedFn g_realJoyConfigChanged = nullptr;

struct PhysJoyInfo {
    UINT id;
    WORD mid;
    WORD pid;
    std::wstring pnameLower;
    bool connected;
};

void RebuildWinmmMapLocked() {
    g_logicalToPhysical.clear();
    g_mapBuilt = true;

    if (!g_realJoyGetNumDevs || !g_realJoyGetDevCapsW) {
        return;
    }

    UINT maxDevs = g_realJoyGetNumDevs();
    if (maxDevs > 16) maxDevs = 16;

    std::vector<PhysJoyInfo> physList;
    for (UINT id = 0; id < maxDevs; ++id) {
        JOYCAPSW caps{};
        if (g_realJoyGetDevCapsW(id, &caps, sizeof(caps)) == JOYERR_NOERROR) {
            bool connected = true;
            if (g_realJoyGetPosEx) {
                JOYINFOEX ji{};
                ji.dwSize = sizeof(ji);
                ji.dwFlags = JOY_RETURNALL;
                connected = (g_realJoyGetPosEx(id, &ji) == JOYERR_NOERROR);
            }
            PhysJoyInfo info;
            info.id = id;
            info.mid = caps.wMid;
            info.pid = caps.wPid;
            info.pnameLower = joyorder::ToLowerW(std::wstring(caps.szPname));
            info.connected = connected;
            physList.push_back(std::move(info));
        }
    }

    const size_t cfgCount = g_config.devices.size();
    const size_t physCount = physList.size();
    std::vector<int> slotToPhysIdx(cfgCount, -1);
    std::vector<bool> physUsed(physCount, false);

    // Match connected physical joysticks first so disconnected ghost registry slots never steal an active slot
    for (int connPass = 0; connPass < 2; ++connPass) {
        const bool requireConnected = (connPass == 0);

        // Pass 1: exact winmmId + (VID/PID match if available)
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotToPhysIdx[s] >= 0) continue;
            const auto& c = g_config.devices[s];
            if (c.winmmId < 0) continue;
            for (size_t p = 0; p < physCount; ++p) {
                if (physUsed[p]) continue;
                if (requireConnected && !physList[p].connected) continue;
                if (static_cast<int>(physList[p].id) == c.winmmId) {
                    if (c.vid == 0 || c.pid == 0 || (physList[p].mid == c.vid && physList[p].pid == c.pid)) {
                        slotToPhysIdx[s] = static_cast<int>(p);
                        physUsed[p] = true;
                        break;
                    }
                }
            }
        }

        // Pass 2: exact winmmId (even if MID/PID differed in registry)
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotToPhysIdx[s] >= 0) continue;
            const auto& c = g_config.devices[s];
            if (c.winmmId < 0) continue;
            for (size_t p = 0; p < physCount; ++p) {
                if (physUsed[p]) continue;
                if (requireConnected && !physList[p].connected) continue;
                if (static_cast<int>(physList[p].id) == c.winmmId) {
                    slotToPhysIdx[s] = static_cast<int>(p);
                    physUsed[p] = true;
                    break;
                }
            }
        }

        // Pass 3: VID/PID match (handles WinMM slot shifts after replug)
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotToPhysIdx[s] >= 0) continue;
            const auto& c = g_config.devices[s];
            if (c.vid == 0 || c.pid == 0) continue;
            for (size_t p = 0; p < physCount; ++p) {
                if (physUsed[p]) continue;
                if (requireConnected && !physList[p].connected) continue;
                if (physList[p].mid == c.vid && physList[p].pid == c.pid) {
                    slotToPhysIdx[s] = static_cast<int>(p);
                    physUsed[p] = true;
                    break;
                }
            }
        }

        // Pass 4: name match fallback
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotToPhysIdx[s] >= 0) continue;
            std::wstring cfgNameLower = joyorder::ToLowerW(g_config.devices[s].name);
            if (cfgNameLower.empty()) continue;
            for (size_t p = 0; p < physCount; ++p) {
                if (physUsed[p]) continue;
                if (requireConnected && !physList[p].connected) continue;
                if (physList[p].pnameLower == cfgNameLower) {
                    slotToPhysIdx[s] = static_cast<int>(p);
                    physUsed[p] = true;
                    break;
                }
            }
        }
    }

    // Emit matched physical joysticks in exact configured order (0, 1, 2, ...)
    for (size_t s = 0; s < cfgCount; ++s) {
        if (slotToPhysIdx[s] >= 0) {
            const auto& ph = physList[static_cast<size_t>(slotToPhysIdx[s])];
            joyorder::LogDebug(g_config, "winmm", "  logical #%zu -> physical #%u (MID=%04X PID=%04X conn=%d)",
                               g_logicalToPhysical.size(), ph.id, ph.mid, ph.pid, ph.connected ? 1 : 0);
            g_logicalToPhysical.push_back(ph.id);
        }
    }

    if (!g_config.hideUnlisted) {
        for (size_t p = 0; p < physCount; ++p) {
            if (!physUsed[p]) {
                g_logicalToPhysical.push_back(physList[p].id);
            }
        }
    }

    joyorder::LogDebug(g_config, "winmm", "Mapped %zu logical joystick(s) from %zu physical slot(s)",
                       g_logicalToPhysical.size(), physCount);
}

BOOL CALLBACK InitOnceCallback(PINIT_ONCE, PVOID, PVOID*) {
    g_config = joyorder::LoadProxyConfig(g_selfModule);
    g_realWinmm = joyorder::LoadRealSystemDll(L"winmm.dll");
    if (g_realWinmm) {
        for (size_t i = 0; i < kWinmmForwardCount; ++i) {
            g_winmm_procs[i] = reinterpret_cast<void*>(GetProcAddress(g_realWinmm, kWinmmForwardNames[i]));
        }
        g_realJoyGetNumDevs = reinterpret_cast<JoyGetNumDevsFn>(GetProcAddress(g_realWinmm, "joyGetNumDevs"));
        g_realJoyGetDevCapsA = reinterpret_cast<JoyGetDevCapsAFn>(GetProcAddress(g_realWinmm, "joyGetDevCapsA"));
        g_realJoyGetDevCapsW = reinterpret_cast<JoyGetDevCapsWFn>(GetProcAddress(g_realWinmm, "joyGetDevCapsW"));
        g_realJoyGetPos = reinterpret_cast<JoyGetPosFn>(GetProcAddress(g_realWinmm, "joyGetPos"));
        g_realJoyGetPosEx = reinterpret_cast<JoyGetPosExFn>(GetProcAddress(g_realWinmm, "joyGetPosEx"));
        g_realJoyGetThreshold = reinterpret_cast<JoyGetThresholdFn>(GetProcAddress(g_realWinmm, "joyGetThreshold"));
        g_realJoySetThreshold = reinterpret_cast<JoySetThresholdFn>(GetProcAddress(g_realWinmm, "joySetThreshold"));
        g_realJoySetCapture = reinterpret_cast<JoySetCaptureFn>(GetProcAddress(g_realWinmm, "joySetCapture"));
        g_realJoyReleaseCapture = reinterpret_cast<JoyReleaseCaptureFn>(GetProcAddress(g_realWinmm, "joyReleaseCapture"));
        g_realJoyConfigChanged = reinterpret_cast<JoyConfigChangedFn>(GetProcAddress(g_realWinmm, "joyConfigChanged"));
    }
    joyorder::LogDebug(g_config, "winmm", "Initialized: found=%d enabled=%d winmm=%d devices=%zu",
                       g_config.found ? 1 : 0, g_config.enabled ? 1 : 0,
                       g_config.enableWinMM ? 1 : 0, g_config.devices.size());
    return TRUE;
}

void EnsureInitialized() {
    InitOnceExecuteOnce(&g_initOnce, InitOnceCallback, nullptr, nullptr);
}

bool IsActive() {
    return g_config.found && g_config.enabled && g_config.enableWinMM;
}

bool MapLogicalJoyId(UINT logicalId, UINT& physicalId) {
    std::lock_guard<std::mutex> lk(g_mapMutex);
    if (!g_mapBuilt) {
        RebuildWinmmMapLocked();
    }
    if (logicalId >= g_logicalToPhysical.size()) {
        return false;
    }
    physicalId = g_logicalToPhysical[logicalId];
    return true;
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

void* __cdecl ResolveWinmmProc(size_t index) {
    EnsureInitialized();
    if (index >= kWinmmForwardCount) return nullptr;
    return g_winmm_procs[index];
}

UINT WINAPI Proxy_joyGetNumDevs() {
    EnsureInitialized();
    if (!g_realJoyGetNumDevs) return 0;
    return g_realJoyGetNumDevs();
}

MMRESULT WINAPI Proxy_joyGetDevCapsA(UINT_PTR uJoyID, LPJOYCAPSA pjc, UINT cbjc) {
    EnsureInitialized();
    if (!g_realJoyGetDevCapsA) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyGetDevCapsA(uJoyID, pjc, cbjc);
    UINT physId = 0;
    if (!MapLogicalJoyId(static_cast<UINT>(uJoyID), physId)) {
        return MMSYSERR_NODRIVER;
    }
    return g_realJoyGetDevCapsA(physId, pjc, cbjc);
}

MMRESULT WINAPI Proxy_joyGetDevCapsW(UINT_PTR uJoyID, LPJOYCAPSW pjc, UINT cbjc) {
    EnsureInitialized();
    if (!g_realJoyGetDevCapsW) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyGetDevCapsW(uJoyID, pjc, cbjc);
    UINT physId = 0;
    if (!MapLogicalJoyId(static_cast<UINT>(uJoyID), physId)) {
        return MMSYSERR_NODRIVER;
    }
    return g_realJoyGetDevCapsW(physId, pjc, cbjc);
}

MMRESULT WINAPI Proxy_joyGetPos(UINT uJoyID, LPJOYINFO pji) {
    EnsureInitialized();
    if (!g_realJoyGetPos) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyGetPos(uJoyID, pji);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoyGetPos(physId, pji);
}

MMRESULT WINAPI Proxy_joyGetPosEx(UINT uJoyID, LPJOYINFOEX pji) {
    EnsureInitialized();
    if (!g_realJoyGetPosEx) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyGetPosEx(uJoyID, pji);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoyGetPosEx(physId, pji);
}

MMRESULT WINAPI Proxy_joyGetThreshold(UINT uJoyID, LPUINT puThreshold) {
    EnsureInitialized();
    if (!g_realJoyGetThreshold) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyGetThreshold(uJoyID, puThreshold);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoyGetThreshold(physId, puThreshold);
}

MMRESULT WINAPI Proxy_joySetThreshold(UINT uJoyID, UINT uThreshold) {
    EnsureInitialized();
    if (!g_realJoySetThreshold) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoySetThreshold(uJoyID, uThreshold);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoySetThreshold(physId, uThreshold);
}

MMRESULT WINAPI Proxy_joySetCapture(HWND hwnd, UINT uJoyID, UINT uPeriod, BOOL fChanged) {
    EnsureInitialized();
    if (!g_realJoySetCapture) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoySetCapture(hwnd, uJoyID, uPeriod, fChanged);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoySetCapture(hwnd, physId, uPeriod, fChanged);
}

MMRESULT WINAPI Proxy_joyReleaseCapture(UINT uJoyID) {
    EnsureInitialized();
    if (!g_realJoyReleaseCapture) return MMSYSERR_NODRIVER;
    if (!IsActive()) return g_realJoyReleaseCapture(uJoyID);
    UINT physId = 0;
    if (!MapLogicalJoyId(uJoyID, physId)) {
        return JOYERR_UNPLUGGED;
    }
    return g_realJoyReleaseCapture(physId);
}

MMRESULT WINAPI Proxy_joyConfigChanged(DWORD dwFlags) {
    EnsureInitialized();
    MMRESULT res = g_realJoyConfigChanged ? g_realJoyConfigChanged(dwFlags) : JOYERR_NOERROR;
    {
        std::lock_guard<std::mutex> lk(g_mapMutex);
        g_mapBuilt = false;
    }
    return res;
}

const char* WINAPI JoyOrder_GetProxySignature() {
    return "JOYORDER_PROXY_WINMM_V1";
}

} // extern "C"
