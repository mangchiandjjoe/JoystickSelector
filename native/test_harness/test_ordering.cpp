#define DIRECTINPUT_VERSION 0x0800
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <dinput.h>

#include <cassert>
#include <cstdio>
#include <cstring>
#include <string>
#include <vector>

#include "../common/config.h"
#include "../common/win_utils.h"

// Replicate the exact ordering & matching algorithm from dinput8_proxy.cpp to unit test
// multi-joystick filtering, reordering, duplicate-model GUID disambiguation, and keyboard/mouse preservation.
struct MockEntry {
    DIDEVICEINSTANCEW inst{};
    bool isGameCtrl = true;
};

static std::vector<MockEntry> FilterAndOrder(const joyorder::ProxyConfig& cfg, const std::vector<MockEntry>& allEntries) {
    std::vector<MockEntry> nonControllers;
    std::vector<MockEntry> controllers;
    for (const auto& e : allEntries) {
        if (e.isGameCtrl) controllers.push_back(e);
        else nonControllers.push_back(e);
    }

    const size_t cfgCount = cfg.devices.size();
    const size_t devCount = controllers.size();
    std::vector<int> devToSlot(devCount, -1);
    std::vector<bool> slotUsed(cfgCount, false);

    // Pass 1: exact InstanceGUID
    for (size_t d = 0; d < devCount; ++d) {
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            if (cfg.devices[s].hasInstanceGuid &&
                IsEqualGUID(controllers[d].inst.guidInstance, cfg.devices[s].instanceGuid)) {
                devToSlot[d] = static_cast<int>(s);
                slotUsed[s] = true;
                break;
            }
        }
    }

    // Pass 2: ProductGUID + name
    for (size_t d = 0; d < devCount; ++d) {
        if (devToSlot[d] >= 0) continue;
        std::wstring instNameLower = joyorder::ToLowerW(controllers[d].inst.tszInstanceName);
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            const auto& c = cfg.devices[s];
            if (c.hasProductGuid && IsEqualGUID(controllers[d].inst.guidProduct, c.productGuid)) {
                std::wstring cfgNameLower = joyorder::ToLowerW(c.name);
                if (cfgNameLower.empty() || cfgNameLower == instNameLower) {
                    devToSlot[d] = static_cast<int>(s);
                    slotUsed[s] = true;
                    break;
                }
            }
        }
    }

    // Pass 3: VID/PID or name
    for (size_t d = 0; d < devCount; ++d) {
        if (devToSlot[d] >= 0) continue;
        uint16_t vid = static_cast<uint16_t>(controllers[d].inst.guidProduct.Data1 & 0xFFFF);
        uint16_t pid = static_cast<uint16_t>((controllers[d].inst.guidProduct.Data1 >> 16) & 0xFFFF);
        std::wstring instNameLower = joyorder::ToLowerW(controllers[d].inst.tszInstanceName);
        for (size_t s = 0; s < cfgCount; ++s) {
            if (slotUsed[s]) continue;
            const auto& c = cfg.devices[s];
            bool vidPidMatch = (c.vid != 0 && c.pid != 0 && c.vid == vid && c.pid == pid);
            std::wstring cfgNameLower = joyorder::ToLowerW(c.name);
            bool nameMatch = !cfgNameLower.empty() && cfgNameLower == instNameLower;
            if (vidPidMatch || nameMatch) {
                devToSlot[d] = static_cast<int>(s);
                slotUsed[s] = true;
                break;
            }
        }
    }

    std::vector<MockEntry> result = std::move(nonControllers);
    for (size_t s = 0; s < cfgCount; ++s) {
        for (size_t d = 0; d < devCount; ++d) {
            if (devToSlot[d] == static_cast<int>(s)) {
                result.push_back(controllers[d]);
                break;
            }
        }
    }
    if (!cfg.hideUnlisted) {
        for (size_t d = 0; d < devCount; ++d) {
            if (devToSlot[d] < 0) result.push_back(controllers[d]);
        }
    }
    return result;
}

static MockEntry MakeDev(const wchar_t* name, const char* instGuid, uint16_t vid, uint16_t pid, bool isGameCtrl = true) {
    MockEntry e;
    e.isGameCtrl = isGameCtrl;
    wcsncpy(e.inst.tszInstanceName, name, MAX_PATH - 1);
    wcsncpy(e.inst.tszProductName, name, MAX_PATH - 1);
    joyorder::ParseGuid(instGuid, e.inst.guidInstance);
    e.inst.guidProduct.Data1 = (static_cast<DWORD>(pid) << 16) | vid;
    return e;
}

static joyorder::ConfiguredDevice MakeCfgDev(const wchar_t* name, const char* instGuid, uint16_t vid, uint16_t pid) {
    joyorder::ConfiguredDevice d;
    d.name = name;
    d.instanceGuidStr = instGuid;
    d.hasInstanceGuid = joyorder::ParseGuid(instGuid, d.instanceGuid);
    d.vid = vid;
    d.pid = pid;
    return d;
}

int main() {
    // 1. Two identical flight sticks (same VID/PID/Name, different InstanceGUID) + throttle + keyboard
    std::vector<MockEntry> systemDevs = {
        MakeDev(L"System Keyboard", "{00000000-0000-0000-0000-000000000001}", 0, 0, false),
        MakeDev(L"VKB Gladiator EVO", "{aaaaaaaa-0000-0000-0000-000000000001}", 0x231D, 0x0200, true), // Left
        MakeDev(L"VKB Gladiator EVO", "{aaaaaaaa-0000-0000-0000-000000000002}", 0x231D, 0x0200, true), // Right
        MakeDev(L"Warthog Throttle",  "{bbbbbbbb-0000-0000-0000-000000000003}", 0x044F, 0x0404, true),
        MakeDev(L"Unwanted Wheel",    "{cccccccc-0000-0000-0000-000000000004}", 0x046D, 0xC24F, true),
    };

    joyorder::ProxyConfig cfg;
    cfg.found = true;
    cfg.enabled = true;
    cfg.hideUnlisted = true;
    // Desired order: 1) Warthog Throttle, 2) Right Stick (...0002), 3) Left Stick (...0001); Wheel hidden!
    cfg.devices.push_back(MakeCfgDev(L"Warthog Throttle",  "{bbbbbbbb-0000-0000-0000-000000000003}", 0x044F, 0x0404));
    cfg.devices.push_back(MakeCfgDev(L"VKB Gladiator EVO", "{aaaaaaaa-0000-0000-0000-000000000002}", 0x231D, 0x0200));
    cfg.devices.push_back(MakeCfgDev(L"VKB Gladiator EVO", "{aaaaaaaa-0000-0000-0000-000000000001}", 0x231D, 0x0200));

    auto out = FilterAndOrder(cfg, systemDevs);
    assert(out.size() == 4); // 1 keyboard + 3 selected controllers (wheel hidden!)
    assert(std::wstring(out[0].inst.tszInstanceName) == L"System Keyboard");
    assert(std::wstring(out[1].inst.tszInstanceName) == L"Warthog Throttle");
    assert(joyorder::GuidToString(out[2].inst.guidInstance) == "{aaaaaaaa-0000-0000-0000-000000000002}");
    assert(joyorder::GuidToString(out[3].inst.guidInstance) == "{aaaaaaaa-0000-0000-0000-000000000001}");
    std::printf("[PASS] Duplicate-model InstanceGUID ordering + unlisted hiding + keyboard preservation\n");

    // 2. Test hideUnlisted=false appends remaining devices after ordered ones
    cfg.hideUnlisted = false;
    auto outAll = FilterAndOrder(cfg, systemDevs);
    assert(outAll.size() == 5);
    assert(std::wstring(outAll[4].inst.tszInstanceName) == L"Unwanted Wheel");
    std::printf("[PASS] hideUnlisted=false preserves ordered devices first and appends others\n");

    // 3. Test zero selected devices hides all game controllers while keeping keyboard
    cfg.hideUnlisted = true;
    cfg.devices.clear();
    auto outNone = FilterAndOrder(cfg, systemDevs);
    assert(outNone.size() == 1);
    assert(std::wstring(outNone[0].inst.tszInstanceName) == L"System Keyboard");
    std::printf("[PASS] Empty selection hides all joysticks while keeping keyboard\n");

    std::printf("=== ALL NATIVE ORDERING TESTS PASSED ===\n");
    return 0;
}
