#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <string>
#include <vector>

namespace joyorder {

struct ConfiguredDevice {
    std::wstring name;
    std::string instanceGuidStr; // lowercase canonical {xxxxxxxx-...}
    std::string productGuidStr;  // lowercase canonical {xxxxxxxx-...}
    GUID instanceGuid{};
    GUID productGuid{};
    bool hasInstanceGuid = false;
    bool hasProductGuid = false;
    uint16_t vid = 0;
    uint16_t pid = 0;
    int winmmId = -1;
    int xinputSlot = -1;
};

struct ProxyConfig {
    bool found = false;
    bool enabled = false;
    bool enableDInput = true;
    bool enableWinMM = true;
    bool enableXInput = true;
    bool hideUnlisted = true;
    bool debugLog = false;
    std::wstring iniPath;
    std::wstring logPath;
    std::vector<ConfiguredDevice> devices; // Ordered list of ALLOWED devices
};

// Loads joyorder.ini from the directory containing this proxy DLL (falling back to the host exe directory).
// Matches section [profile:<exename_lower>] first, then [default].
ProxyConfig LoadProxyConfig(HMODULE hSelfModule);

// Writes a debug line if cfg.debugLog is enabled.
void LogDebug(const ProxyConfig& cfg, const char* tag, const char* fmt, ...);

} // namespace joyorder
