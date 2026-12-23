#include "config.h"
#include "win_utils.h"

#include <fstream>
#include <sstream>
#include <unordered_map>
#include <algorithm>
#include <cstdarg>
#include <cstdio>
#include <cstdlib>

namespace joyorder {

namespace {

std::string Trim(const std::string& s) {
    size_t start = 0;
    while (start < s.size() && (s[start] == ' ' || s[start] == '\t' || s[start] == '\r' || s[start] == '\n')) {
        ++start;
    }
    size_t end = s.size();
    while (end > start && (s[end - 1] == ' ' || s[end - 1] == '\t' || s[end - 1] == '\r' || s[end - 1] == '\n')) {
        --end;
    }
    return s.substr(start, end - start);
}

bool ParseBool(const std::string& v, bool defaultVal) {
    std::string lv = ToLowerA(Trim(v));
    if (lv == "1" || lv == "true" || lv == "yes" || lv == "on") return true;
    if (lv == "0" || lv == "false" || lv == "no" || lv == "off") return false;
    return defaultVal;
}

int ParseInt(const std::string& v, int defaultVal) {
    std::string tv = Trim(v);
    if (tv.empty()) return defaultVal;
    char* endPtr = nullptr;
    long val = std::strtol(tv.c_str(), &endPtr, 10);
    if (endPtr == tv.c_str()) return defaultVal;
    return static_cast<int>(val);
}

uint16_t ParseHex16(const std::string& v) {
    std::string tv = Trim(v);
    if (tv.empty()) return 0;
    if (tv.size() > 2 && tv[0] == '0' && (tv[1] == 'x' || tv[1] == 'X')) {
        tv = tv.substr(2);
    }
    char* endPtr = nullptr;
    unsigned long val = std::strtoul(tv.c_str(), &endPtr, 16);
    if (endPtr == tv.c_str()) return 0;
    return static_cast<uint16_t>(val & 0xFFFF);
}

using IniSection = std::unordered_map<std::string, std::string>;
using IniMap = std::unordered_map<std::string, IniSection>;

bool ReadIniFile(const std::wstring& path, IniMap& outSections) {
    HANDLE hFile = CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ | FILE_SHARE_WRITE,
                               nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (hFile == INVALID_HANDLE_VALUE) {
        return false;
    }

    LARGE_INTEGER fileSize{};
    if (!GetFileSizeEx(hFile, &fileSize) || fileSize.QuadPart <= 0 || fileSize.QuadPart > 4 * 1024 * 1024) {
        CloseHandle(hFile);
        return false;
    }

    std::string content(static_cast<size_t>(fileSize.QuadPart), '\0');
    DWORD bytesRead = 0;
    BOOL ok = ReadFile(hFile, &content[0], static_cast<DWORD>(content.size()), &bytesRead, nullptr);
    CloseHandle(hFile);
    if (!ok) {
        return false;
    }
    content.resize(bytesRead);

    // Strip UTF-8 BOM if present
    if (content.size() >= 3 &&
        static_cast<unsigned char>(content[0]) == 0xEF &&
        static_cast<unsigned char>(content[1]) == 0xBB &&
        static_cast<unsigned char>(content[2]) == 0xBF) {
        content.erase(0, 3);
    }

    std::istringstream iss(content);
    std::string line;
    std::string currentSection;

    while (std::getline(iss, line)) {
        std::string trimmed = Trim(line);
        if (trimmed.empty() || trimmed[0] == ';' || trimmed[0] == '#') {
            continue;
        }
        if (trimmed.front() == '[' && trimmed.back() == ']') {
            currentSection = ToLowerA(Trim(trimmed.substr(1, trimmed.size() - 2)));
            continue;
        }
        size_t eq = trimmed.find('=');
        if (eq == std::string::npos || currentSection.empty()) {
            continue;
        }
        std::string key = ToLowerA(Trim(trimmed.substr(0, eq)));
        std::string val = Trim(trimmed.substr(eq + 1));
        outSections[currentSection][key] = val;
    }
    return true;
}

std::string GetValue(const IniSection& sec, const std::string& key, const std::string& def = "") {
    auto it = sec.find(key);
    return (it == sec.end()) ? def : it->second;
}

} // namespace

ProxyConfig LoadProxyConfig(HMODULE hSelfModule) {
    ProxyConfig cfg;

    std::wstring dllDir = GetModuleDirectory(hSelfModule);
    std::wstring exeDir = GetModuleDirectory(nullptr);
    std::wstring iniPath = dllDir.empty() ? L"joyorder.ini" : (dllDir + L"\\joyorder.ini");

    IniMap sections;
    if (!ReadIniFile(iniPath, sections)) {
        if (!exeDir.empty() && exeDir != dllDir) {
            iniPath = exeDir + L"\\joyorder.ini";
            if (!ReadIniFile(iniPath, sections)) {
                return cfg;
            }
        } else {
            return cfg;
        }
    }

    cfg.iniPath = iniPath;
    cfg.logPath = (dllDir.empty() ? L"." : dllDir) + L"\\joyorder_debug.log";

    std::string exeNameLower = ToLowerA(WideToUtf8(GetCurrentProcessExeName()));
    std::string specificSection = "profile:" + exeNameLower;

    const IniSection* activeSec = nullptr;
    auto itSpec = sections.find(specificSection);
    if (itSpec != sections.end()) {
        activeSec = &itSpec->second;
    } else {
        auto itDef = sections.find("default");
        if (itDef != sections.end()) {
            activeSec = &itDef->second;
        }
    }

    if (!activeSec) {
        return cfg;
    }

    cfg.found = true;
    cfg.enabled = ParseBool(GetValue(*activeSec, "enabled", "1"), true);
    cfg.enableDInput = ParseBool(GetValue(*activeSec, "dinput", "1"), true);
    cfg.enableWinMM = ParseBool(GetValue(*activeSec, "winmm", "1"), true);
    cfg.enableXInput = ParseBool(GetValue(*activeSec, "xinput", "1"), true);
    cfg.hideUnlisted = ParseBool(GetValue(*activeSec, "hide_unlisted", "1"), true);
    cfg.debugLog = ParseBool(GetValue(*activeSec, "log", "0"), false);

    int count = ParseInt(GetValue(*activeSec, "device_count", "0"), 0);
    if (count < 0) count = 0;
    if (count > 128) count = 128;

    cfg.devices.reserve(static_cast<size_t>(count));
    for (int i = 0; i < count; ++i) {
        std::string prefix = "device." + std::to_string(i) + ".";
        ConfiguredDevice dev;
        dev.name = Utf8ToWide(GetValue(*activeSec, prefix + "name"));
        dev.instanceGuidStr = ToLowerA(GetValue(*activeSec, prefix + "instance_guid"));
        dev.productGuidStr = ToLowerA(GetValue(*activeSec, prefix + "product_guid"));
        if (!dev.instanceGuidStr.empty()) {
            dev.hasInstanceGuid = ParseGuid(dev.instanceGuidStr, dev.instanceGuid);
        }
        if (!dev.productGuidStr.empty()) {
            dev.hasProductGuid = ParseGuid(dev.productGuidStr, dev.productGuid);
        }
        dev.vid = ParseHex16(GetValue(*activeSec, prefix + "vid"));
        dev.pid = ParseHex16(GetValue(*activeSec, prefix + "pid"));
        dev.winmmId = ParseInt(GetValue(*activeSec, prefix + "winmm_id", "-1"), -1);
        dev.xinputSlot = ParseInt(GetValue(*activeSec, prefix + "xinput_slot", "-1"), -1);
        cfg.devices.push_back(std::move(dev));
    }

    return cfg;
}

void LogDebug(const ProxyConfig& cfg, const char* tag, const char* fmt, ...) {
    if (!cfg.debugLog || cfg.logPath.empty()) return;

    char msgBuf[1024] = {};
    va_list args;
    va_start(args, fmt);
    std::vsnprintf(msgBuf, sizeof(msgBuf), fmt, args);
    va_end(args);

    SYSTEMTIME st{};
    GetLocalTime(&st);
    char lineBuf[1200] = {};
    int len = std::snprintf(
        lineBuf, sizeof(lineBuf),
        "[%02u:%02u:%02u.%03u][PID:%lu][%s] %s\r\n",
        st.wHour, st.wMinute, st.wSecond, st.wMilliseconds,
        static_cast<unsigned long>(GetCurrentProcessId()),
        tag, msgBuf);
    if (len <= 0) return;

    HANDLE hFile = CreateFileW(cfg.logPath.c_str(), FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE,
                               nullptr, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (hFile != INVALID_HANDLE_VALUE) {
        DWORD written = 0;
        WriteFile(hFile, lineBuf, static_cast<DWORD>(len), &written, nullptr);
        CloseHandle(hFile);
    }
}

} // namespace joyorder
