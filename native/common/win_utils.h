#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <string>
#include <cstdarg>
#include <cstdio>

namespace joyorder {

inline std::wstring GetSystemDllPath(const wchar_t* dllName) {
    wchar_t sysDir[MAX_PATH] = {};
    UINT len = GetSystemDirectoryW(sysDir, MAX_PATH);
    if (len == 0 || len >= MAX_PATH) {
        return std::wstring(dllName);
    }
    std::wstring path(sysDir, len);
    if (!path.empty() && path.back() != L'\\') {
        path.push_back(L'\\');
    }
    path += dllName;
    return path;
}

inline HMODULE LoadRealSystemDll(const wchar_t* dllName) {
    std::wstring fullPath = GetSystemDllPath(dllName);
    return LoadLibraryW(fullPath.c_str());
}

inline std::wstring GetModuleDirectory(HMODULE hMod) {
    wchar_t buf[MAX_PATH] = {};
    DWORD len = GetModuleFileNameW(hMod, buf, MAX_PATH);
    if (len == 0 || len >= MAX_PATH) {
        return L"";
    }
    std::wstring path(buf, len);
    size_t slash = path.find_last_of(L"\\/");
    if (slash == std::wstring::npos) {
        return L"";
    }
    return path.substr(0, slash);
}

inline std::wstring GetCurrentProcessExeName() {
    wchar_t buf[MAX_PATH] = {};
    DWORD len = GetModuleFileNameW(nullptr, buf, MAX_PATH);
    if (len == 0 || len >= MAX_PATH) {
        return L"";
    }
    std::wstring path(buf, len);
    size_t slash = path.find_last_of(L"\\/");
    return (slash == std::wstring::npos) ? path : path.substr(slash + 1);
}

inline std::wstring ToLowerW(std::wstring s) {
    for (wchar_t& c : s) {
        if (c >= L'A' && c <= L'Z') {
            c = static_cast<wchar_t>(c - L'A' + L'a');
        }
    }
    return s;
}

inline std::string ToLowerA(std::string s) {
    for (char& c : s) {
        if (c >= 'A' && c <= 'Z') {
            c = static_cast<char>(c - 'A' + 'a');
        }
    }
    return s;
}

inline std::wstring Utf8ToWide(const std::string& utf8) {
    if (utf8.empty()) return L"";
    int needed = MultiByteToWideChar(CP_UTF8, 0, utf8.data(), static_cast<int>(utf8.size()), nullptr, 0);
    if (needed <= 0) return L"";
    std::wstring out(needed, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, utf8.data(), static_cast<int>(utf8.size()), &out[0], needed);
    return out;
}

inline std::string WideToUtf8(const std::wstring& wide) {
    if (wide.empty()) return "";
    int needed = WideCharToMultiByte(CP_UTF8, 0, wide.data(), static_cast<int>(wide.size()), nullptr, 0, nullptr, nullptr);
    if (needed <= 0) return "";
    std::string out(needed, '\0');
    WideCharToMultiByte(CP_UTF8, 0, wide.data(), static_cast<int>(wide.size()), &out[0], needed, nullptr, nullptr);
    return out;
}

inline std::string GuidToString(const GUID& g) {
    char buf[64] = {};
    std::snprintf(
        buf, sizeof(buf),
        "{%08lx-%04x-%04x-%02x%02x-%02x%02x%02x%02x%02x%02x}",
        static_cast<unsigned long>(g.Data1),
        static_cast<unsigned int>(g.Data2),
        static_cast<unsigned int>(g.Data3),
        static_cast<unsigned int>(g.Data4[0]),
        static_cast<unsigned int>(g.Data4[1]),
        static_cast<unsigned int>(g.Data4[2]),
        static_cast<unsigned int>(g.Data4[3]),
        static_cast<unsigned int>(g.Data4[4]),
        static_cast<unsigned int>(g.Data4[5]),
        static_cast<unsigned int>(g.Data4[6]),
        static_cast<unsigned int>(g.Data4[7]));
    return std::string(buf);
}

inline bool ParseGuid(const std::string& s, GUID& out) {
    unsigned long d1 = 0;
    unsigned int d2 = 0, d3 = 0;
    unsigned int b[8] = {};
    const char* p = s.c_str();
    if (*p == '{') ++p;
    int matched = std::sscanf(
        p,
        "%8lx-%4x-%4x-%2x%2x-%2x%2x%2x%2x%2x%2x",
        &d1, &d2, &d3, &b[0], &b[1], &b[2], &b[3], &b[4], &b[5], &b[6], &b[7]);
    if (matched != 11) return false;
    out.Data1 = d1;
    out.Data2 = static_cast<unsigned short>(d2);
    out.Data3 = static_cast<unsigned short>(d3);
    for (int i = 0; i < 8; ++i) {
        out.Data4[i] = static_cast<unsigned char>(b[i]);
    }
    return true;
}

} // namespace joyorder
