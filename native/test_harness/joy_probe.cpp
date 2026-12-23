#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <dinput.h>
#include <mmsystem.h>
#include <xinput.h>

#include <cstdio>
#include <vector>
#include <string>

static void PrintLoadedModuleInfo(const wchar_t* name) {
    HMODULE h = GetModuleHandleW(name);
    if (!h) {
        std::printf("[MOD] %ls: NOT LOADED\n", name);
        return;
    }
    wchar_t path[MAX_PATH] = {};
    GetModuleFileNameW(h, path, MAX_PATH);
    using SigFn = const char* (WINAPI*)();
    auto sigFn = reinterpret_cast<SigFn>(GetProcAddress(h, "JoyOrder_GetProxySignature"));
    std::printf("[MOD] %ls => %ls | ProxySig=%s\n", name, path, sigFn ? sigFn() : "(none/system)");
}

struct DiEnumCtx {
    IDirectInput8W* di;
    int count;
};

static BOOL CALLBACK EnumGameCtrlCb(LPCDIDEVICEINSTANCEW lpddi, LPVOID pv) {
    auto* ctx = reinterpret_cast<DiEnumCtx*>(pv);
    int joyId = -1;
    IDirectInputDevice8W* dev = nullptr;
    if (ctx->di && SUCCEEDED(ctx->di->CreateDevice(lpddi->guidInstance, &dev, nullptr)) && dev) {
        DIPROPDWORD dipdw{};
        dipdw.diph.dwSize = sizeof(DIPROPDWORD);
        dipdw.diph.dwHeaderSize = sizeof(DIPROPHEADER);
        dipdw.diph.dwObj = 0;
        dipdw.diph.dwHow = DIPH_DEVICE;
        if (SUCCEEDED(dev->GetProperty(DIPROP_JOYSTICKID, &dipdw.diph))) {
            joyId = static_cast<int>(dipdw.dwData);
        }
        dev->Release();
    }
    std::printf("  [DInput #%d] JoyID=%d Name=\"%ls\" Instance={%08lx-%04x-%04x-%02x%02x-%02x%02x%02x%02x%02x%02x} VID=%04X PID=%04X\n",
                ctx->count++,
                joyId,
                lpddi->tszInstanceName,
                static_cast<unsigned long>(lpddi->guidInstance.Data1),
                lpddi->guidInstance.Data2, lpddi->guidInstance.Data3,
                lpddi->guidInstance.Data4[0], lpddi->guidInstance.Data4[1],
                lpddi->guidInstance.Data4[2], lpddi->guidInstance.Data4[3],
                lpddi->guidInstance.Data4[4], lpddi->guidInstance.Data4[5],
                lpddi->guidInstance.Data4[6], lpddi->guidInstance.Data4[7],
                static_cast<unsigned int>(lpddi->guidProduct.Data1 & 0xFFFF),
                static_cast<unsigned int>((lpddi->guidProduct.Data1 >> 16) & 0xFFFF));
    return DIENUM_CONTINUE;
}

static BOOL CALLBACK EnumKeyboardCb(LPCDIDEVICEINSTANCEW lpddi, LPVOID pv) {
    auto* count = reinterpret_cast<int*>(pv);
    (*count)++;
    (void)lpddi;
    return DIENUM_CONTINUE;
}

int main() {
    std::printf("=== JoyOrder Native Probe (%s) ===\n", sizeof(void*) == 8 ? "x64" : "x86");

    // 1. Test WinMM forwarded function (timeGetTime) + joystick API
    DWORD t1 = timeGetTime();
    Sleep(10);
    DWORD t2 = timeGetTime();
    std::printf("[WinMM] timeGetTime: t1=%lu, t2=%lu, delta=%lu ms\n",
                static_cast<unsigned long>(t1),
                static_cast<unsigned long>(t2),
                static_cast<unsigned long>(t2 - t1));

    UINT numWinmm = joyGetNumDevs();
    std::printf("[WinMM] joyGetNumDevs() = %u\n", numWinmm);
    int winmmFound = 0;
    for (UINT i = 0; i < numWinmm && i < 16; ++i) {
        JOYCAPSW caps{};
        if (joyGetDevCapsW(i, &caps, sizeof(caps)) == JOYERR_NOERROR) {
            JOYINFOEX ji{};
            ji.dwSize = sizeof(ji);
            ji.dwFlags = JOY_RETURNALL;
            bool conn = (joyGetPosEx(i, &ji) == JOYERR_NOERROR);
            std::printf("  [WinMM #%u] Name=\"%ls\" MID=%04X PID=%04X Connected=%d\n",
                        i, caps.szPname, caps.wMid, caps.wPid, conn ? 1 : 0);
            winmmFound++;
        }
    }
    std::printf("[WinMM] Active devcaps count = %d\n", winmmFound);

    // 2. Test DirectInput8
    IDirectInput8W* di = nullptr;
    HRESULT hr = DirectInput8Create(GetModuleHandleW(nullptr), DIRECTINPUT_VERSION,
                                    IID_IDirectInput8W, reinterpret_cast<void**>(&di), nullptr);
    if (SUCCEEDED(hr) && di) {
        DiEnumCtx ctx{di, 0};
        di->EnumDevices(DI8DEVCLASS_GAMECTRL, EnumGameCtrlCb, &ctx, DIEDFL_ATTACHEDONLY);
        int kbCount = 0;
        di->EnumDevices(DI8DEVCLASS_KEYBOARD, EnumKeyboardCb, &kbCount, DIEDFL_ATTACHEDONLY);
        std::printf("[DInput8] GameControllers=%d, Keyboards=%d\n", ctx.count, kbCount);
        di->Release();
    } else {
        std::printf("[DInput8] DirectInput8Create failed: 0x%08lx\n", static_cast<unsigned long>(hr));
    }

    // 3. Test XInput
    int xinputCount = 0;
    for (DWORD s = 0; s < 4; ++s) {
        XINPUT_STATE st{};
        DWORD res = XInputGetState(s, &st);
        if (res == ERROR_SUCCESS) {
            std::printf("  [XInput #%lu] Connected (pkt=%lu)\n",
                        static_cast<unsigned long>(s), static_cast<unsigned long>(st.dwPacketNumber));
            xinputCount++;
        }
    }
    std::printf("[XInput] Connected slots = %d\n", xinputCount);

    PrintLoadedModuleInfo(L"dinput8.dll");
    PrintLoadedModuleInfo(L"winmm.dll");
    PrintLoadedModuleInfo(L"xinput1_4.dll");

    return 0;
}
