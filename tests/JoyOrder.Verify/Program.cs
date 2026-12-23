using System.Diagnostics;
using System.IO;
using System.Text;
using JoyOrder.App.Models;
using JoyOrder.App.Services;
using JoyOrder.App.ViewModels;

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        Console.Error.WriteLine($"[FAIL] {message}");
        Environment.Exit(1);
    }
    Console.WriteLine($"[PASS] {message}");
}

string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
string nativeDist = Path.Combine(repoRoot, "native", "dist");
string probeX64 = Path.Combine(nativeDist, "x64", "joy_probe.exe");
string probeX86 = Path.Combine(nativeDist, "x86", "joy_probe.exe");

Assert(File.Exists(probeX64), $"x64 probe exists: {probeX64}");
Assert(File.Exists(probeX86), $"x86 probe exists: {probeX86}");

// 1. PE Header Architecture Detection
Assert(PeHeaderInspector.DetectArchitecture(probeX64) == BinaryArchitecture.X64, "PE detector identifies x64 binary");
Assert(PeHeaderInspector.DetectArchitecture(probeX86) == BinaryArchitecture.X86, "PE detector identifies x86 (32-bit) binary");

string tempRoot = Path.Combine(Path.GetTempPath(), "JoyOrder_Verify_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempRoot);

try
{
    string settingsDir = Path.Combine(tempRoot, "settings");
    string x64TargetDir = Path.Combine(tempRoot, "app_x64");
    string x86TargetDir = Path.Combine(tempRoot, "app_x86");
    Directory.CreateDirectory(x64TargetDir);
    Directory.CreateDirectory(x86TargetDir);

    string targetX64Exe = Path.Combine(x64TargetDir, "joy_probe.exe");
    string targetX86Exe = Path.Combine(x86TargetDir, "joy_probe.exe");
    File.Copy(probeX64, targetX64Exe);
    File.Copy(probeX86, targetX86Exe);

    // Put a simulated third-party DLL in x64TargetDir to test backup & restore safety!
    string fakeOriginalDinput = Path.Combine(x64TargetDir, "dinput8.dll");
    byte[] fakeBytes = Encoding.ASCII.GetBytes("ORIGINAL_THIRD_PARTY_DLL_CONTENT");
    File.WriteAllBytes(fakeOriginalDinput, fakeBytes);

    var store = new ProfileStore(settingsDir);
    var enumerator = new JoystickEnumerator();
    // Test ProxyDeploymentService using ONLY embedded resources (simulating standalone single-file JoyOrder.exe!)
    var deploy = new ProxyDeploymentService(Path.Combine(tempRoot, "nonexistent_proxies_folder"));

    // 0. Test LocalizationService defaults to English and supports live ko/ja switching
    Assert(LocalizationService.Instance.CurrentLanguage == "en", "Default language is English (en)");
    Assert(LocalizationService.Instance["AppTitle"].Contains("Application Joystick Selector"), "English AppTitle loaded");
    LocalizationService.Instance.SetLanguage("ko");
    Assert(LocalizationService.Instance["BadgeHidden"] == "숨김", "Korean localization loaded live");
    LocalizationService.Instance.SetLanguage("ja");
    Assert(LocalizationService.Instance["BadgeHidden"] == "非表示", "Japanese localization loaded live");
    LocalizationService.Instance.SetLanguage("zh-CN");
    Assert(LocalizationService.Instance["BadgeHidden"] == "隐藏", "Simplified Chinese localization loaded live");
    LocalizationService.Instance.SetLanguage("en");
    Assert(LocalizationService.Instance["BadgeHidden"] == "Hidden", "Restored English localization");

    // 2. Profile creation, checkbox toggle, reordering, persistence & auto-reload
    var vm = new MainViewModel(store, enumerator, deploy);
    vm.LoadAndInitialize();
    vm.AddOrSelectBinary(targetX64Exe);

    Assert(vm.SelectedProfile != null, "Added x64 profile is selected");
    Assert(vm.SelectedProfile!.Architecture == BinaryArchitecture.X64, "Added profile detected x64 architecture");

    // Populate 3 synthetic devices to test checkbox & up/down ordering deterministically
    vm.SelectedProfile.Devices.Clear();
    var devA = new JoystickDeviceEntry
    {
        Name = "Stick Alpha",
        InstanceGuid = "{11111111-1111-1111-1111-111111111111}",
        ProductGuid = "{01001234-0000-0000-0000-504944564944}",
        VendorId = 0x1234,
        ProductId = 0x0100,
        WinMmId = 0,
        XInputSlot = -1,
        SupportsDirectInput = true,
        SupportsWinMm = true,
        IsSelected = true
    };
    var devB = new JoystickDeviceEntry
    {
        Name = "Throttle Beta",
        InstanceGuid = "{22222222-2222-2222-2222-222222222222}",
        ProductGuid = "{02001234-0000-0000-0000-504944564944}",
        VendorId = 0x1234,
        ProductId = 0x0200,
        WinMmId = 1,
        XInputSlot = 0,
        SupportsDirectInput = true,
        SupportsWinMm = true,
        SupportsXInput = true,
        IsSelected = false // Unchecked -> hidden
    };
    var devC = new JoystickDeviceEntry
    {
        Name = "Pedals Gamma",
        InstanceGuid = "{33333333-3333-3333-3333-333333333333}",
        ProductGuid = "{03001234-0000-0000-0000-504944564944}",
        VendorId = 0x1234,
        ProductId = 0x0300,
        WinMmId = 2,
        XInputSlot = 1,
        SupportsDirectInput = true,
        SupportsWinMm = true,
        SupportsXInput = true,
        IsSelected = true
    };
    vm.SelectedProfile.Devices.Add(devA);
    vm.SelectedProfile.Devices.Add(devB);
    vm.SelectedProfile.Devices.Add(devC);
    vm.SelectedProfile.RefreshDisplayOrders();
    vm.SelectedProfile.EnableDebugLog = true;

    // Verify initial badges (#0, #1, Hidden)
    Assert(vm.SelectedProfile.Devices[0].Name == "Stick Alpha" && vm.SelectedProfile.Devices[0].StatusBadgeText == "#0", "Stick Alpha badge is #0");
    Assert(vm.SelectedProfile.Devices[1].Name == "Throttle Beta" && vm.SelectedProfile.Devices[1].StatusBadgeText == "Hidden", "Unchecked Throttle Beta badge is Hidden (English default)");
    Assert(vm.SelectedProfile.Devices[2].Name == "Pedals Gamma" && vm.SelectedProfile.Devices[2].StatusBadgeText == "#1", "Pedals Gamma badge is #1");

    // Reorder Pedals Gamma up twice -> becomes #0 (custom order: Gamma, Alpha, Beta[Hidden])
    vm.MoveDeviceUp(devC);
    vm.MoveDeviceUp(devC);
    Assert(vm.SelectedProfile.HasCustomOrder, "MoveDeviceUp sets HasCustomOrder = true");
    Assert(vm.SelectedProfile.Devices[0].Name == "Pedals Gamma" && vm.SelectedProfile.Devices[0].StatusBadgeText == "#0", "Pedals Gamma moved to #0");
    Assert(vm.SelectedProfile.Devices[1].Name == "Stick Alpha" && vm.SelectedProfile.Devices[1].StatusBadgeText == "#1", "Stick Alpha shifted to #1");

    // Save & Apply (deploys x64 DLLs + joyorder.ini)
    vm.SaveAndApplySelectedProfile();
    Assert(vm.SelectedProfile.IsDeployed, "x64 profile deployed successfully");
    Assert(File.Exists(fakeOriginalDinput + ".joyorder.bak"), "Non-JoyOrder dinput8.dll safely backed up before deploy");
    Assert(deploy.IsJoyOrderProxyDll(fakeOriginalDinput), "Deployed dinput8.dll contains JoyOrder signature");

    string iniContent = File.ReadAllText(Path.Combine(x64TargetDir, "joyorder.ini"));
    Assert(iniContent.Contains("[profile:joy_probe.exe]"), "joyorder.ini contains [profile:joy_probe.exe]");
    Assert(iniContent.Contains("device_count=2"), "joyorder.ini only includes 2 checked devices");
    Assert(iniContent.Contains("device.0.name=Pedals Gamma"), "joyorder.ini device.0 is Pedals Gamma");
    Assert(iniContent.Contains("device.1.name=Stick Alpha"), "joyorder.ini device.1 is Stick Alpha");
    Assert(!iniContent.Contains("Throttle Beta"), "joyorder.ini excludes unchecked Throttle Beta");

    // 3. Reload settings in a brand-new ViewModel instance (simulating app restart!)
    var vmReloaded = new MainViewModel(store, enumerator, deploy);
    vmReloaded.LoadAndInitialize();
    Assert(vmReloaded.Profiles.Count == 1, "Reloaded 1 saved profile automatically on startup");
    Assert(vmReloaded.SelectedProfile?.ExeName == "joy_probe.exe", "Last selected profile restored automatically");
    Assert(vmReloaded.SelectedProfile!.HasCustomOrder, "HasCustomOrder persisted across restart");
    Assert(vmReloaded.SelectedProfile.Devices.Count >= 3, "Saved devices restored");
    // Custom order preserved (NOT re-sorted alphabetically!)
    Assert(vmReloaded.SelectedProfile.Devices[0].Name == "Pedals Gamma" && vmReloaded.SelectedProfile.Devices[0].IsSelected, "Custom order #0 (Pedals Gamma) preserved on restart");
    Assert(vmReloaded.SelectedProfile.Devices[1].Name == "Stick Alpha" && vmReloaded.SelectedProfile.Devices[1].IsSelected, "Custom order #1 (Stick Alpha) preserved on restart");
    Assert(vmReloaded.SelectedProfile.Devices[2].Name == "Throttle Beta" && !vmReloaded.SelectedProfile.Devices[2].IsSelected, "Custom order Hidden (Throttle Beta) preserved on restart");

    // 4. Execute REAL x64 joy_probe.exe with deployed proxy DLLs!
    string x64Output = RunProcess(targetX64Exe, x64TargetDir);
    Console.WriteLine(x64Output);
    Assert(x64Output.Contains("JOYORDER_PROXY_DINPUT8_V1"), "x64 target loaded JoyOrder dinput8.dll proxy");
    Assert(x64Output.Contains("JOYORDER_PROXY_WINMM_V1"), "x64 target loaded JoyOrder winmm.dll proxy");
    Assert(x64Output.Contains("JOYORDER_PROXY_XINPUT_V1"), "x64 target loaded JoyOrder xinput1_4.dll proxy");
    Assert(x64Output.Contains("[WinMM] timeGetTime:"), "x64 WinMM forwarded timeGetTime executed cleanly");

    string x64Log = File.ReadAllText(Path.Combine(x64TargetDir, "joyorder_debug.log"));
    Assert(x64Log.Contains("devices=2"), "x64 dinput8/winmm proxy parsed device_count=2 from joyorder.ini");
    Assert(x64Log.Contains("map=[1,-1,-1,-1]"), "x64 xinput proxy remapped logical slot 0 -> physical slot 1 and hid slot 0!");

    // 5. Deploy & execute REAL x86 (32-bit) joy_probe.exe with deployed x86 proxy DLLs!
    vmReloaded.AddOrSelectBinary(targetX86Exe);
    Assert(vmReloaded.SelectedProfile!.Architecture == BinaryArchitecture.X86, "Added x86 profile detected 32-bit architecture");
    vmReloaded.SelectedProfile.EnableDebugLog = true;
    vmReloaded.SelectedProfile.Devices.Clear();
    vmReloaded.SelectedProfile.Devices.Add(devC.Clone());
    vmReloaded.SaveAndApplySelectedProfile();

    string x86Dinput = Path.Combine(x86TargetDir, "dinput8.dll");
    Assert(PeHeaderInspector.DetectArchitecture(x86Dinput) == BinaryArchitecture.X86, "Deployed x86 dinput8.dll is 32-bit PE");

    string x86Output = RunProcess(targetX86Exe, x86TargetDir);
    Console.WriteLine(x86Output);
    Assert(x86Output.Contains("JOYORDER_PROXY_DINPUT8_V1"), "x86 target loaded JoyOrder dinput8.dll proxy");
    Assert(x86Output.Contains("JOYORDER_PROXY_WINMM_V1"), "x86 target loaded JoyOrder winmm.dll proxy");
    Assert(x86Output.Contains("JOYORDER_PROXY_XINPUT_V1"), "x86 target loaded JoyOrder xinput1_4.dll proxy");
    Assert(x86Output.Contains("[WinMM] timeGetTime:"), "x86 WinMM forwarded timeGetTime executed cleanly");

    // 6. Test Undeploy + automatic backup restoration!
    var x64Profile = vmReloaded.Profiles.First(p => string.Equals(p.ExePath, targetX64Exe, StringComparison.OrdinalIgnoreCase));
    vmReloaded.SelectedProfile = x64Profile;
    vmReloaded.UndeployProfileCommand.Execute(null);
    Assert(!File.Exists(Path.Combine(x64TargetDir, "joyorder.ini")), "Undeploy removed joyorder.ini");
    Assert(!File.Exists(Path.Combine(x64TargetDir, "winmm.dll")), "Undeploy removed JoyOrder winmm.dll");
    Assert(File.Exists(fakeOriginalDinput), "Undeploy restored original non-JoyOrder dinput8.dll");
    Assert(File.ReadAllBytes(fakeOriginalDinput).SequenceEqual(fakeBytes), "Restored dinput8.dll matches original bytes exactly");

    // 7. Test multi-resolution embedded tray icon loading
    using (var trayIco = TrayIconGenerator.LoadTrayIcon())
    {
        Assert(trayIco.Handle != IntPtr.Zero && trayIco.Width >= 16 && trayIco.Height >= 16,
            $"Embedded multi-resolution tray icon loaded cleanly ({trayIco.Width}x{trayIco.Height})");
    }

    // 8. Test JSON <-> YAML storage switching, auto-backups, and manual Export/Import Backup
    vmReloaded.MainWindowBounds = new WindowBounds { Left = 142.5, Top = 88.25, Width = 1120, Height = 740, IsMaximized = true };
    vmReloaded.SelectedStorageFormat = "YAML";
    Assert(File.Exists(store.YamlSettingsPath) && !File.Exists(store.JsonSettingsPath), "Switching to YAML writes profiles.yaml and removes stale profiles.json");
    Assert(Directory.Exists(store.BackupsDirectory) && Directory.GetFiles(store.BackupsDirectory, "auto_*.*").Length >= 1, "Auto-rolling backup created on settings update");

    string yamlBackupPath = Path.Combine(tempRoot, "manual_backup.yaml");
    string jsonBackupPath = Path.Combine(tempRoot, "manual_backup.json");
    var currentSettings = store.Load();
    Assert(currentSettings.StorageFormat == "yaml" && currentSettings.Profiles.Count == 2, "YAML primary settings loaded cleanly with 2 profiles");
    Assert(currentSettings.MainWindowBounds != null && currentSettings.MainWindowBounds.Left == 142.5 && currentSettings.MainWindowBounds.Top == 88.25 && currentSettings.MainWindowBounds.Width == 1120 && currentSettings.MainWindowBounds.Height == 740 && currentSettings.MainWindowBounds.IsMaximized, "YAML preserved MainWindowBounds exactly");
    store.ExportBackup(currentSettings, yamlBackupPath);
    store.ExportBackup(currentSettings, jsonBackupPath);

    var restoredYaml = store.ImportBackup(yamlBackupPath);
    Assert(restoredYaml.Profiles.Count == 2 && restoredYaml.Profiles[0].ExePath == targetX64Exe, "YAML backup round-trip preserved Windows path & profiles");
    Assert(restoredYaml.Profiles[0].Devices[0].Name == "Pedals Gamma" && restoredYaml.Profiles[0].Devices[0].InstanceGuid == "{33333333-3333-3333-3333-333333333333}", "YAML backup preserved devices & GUIDs");

    var restoredJson = store.ImportBackup(jsonBackupPath);
    Assert(restoredJson.Profiles.Count == 2 && restoredJson.Profiles[0].Devices[0].Name == "Pedals Gamma", "JSON backup round-trip preserved profiles & devices");
    Assert(restoredJson.MainWindowBounds != null && restoredJson.MainWindowBounds.Left == 142.5 && restoredJson.MainWindowBounds.IsMaximized, "JSON backup preserved MainWindowBounds");

    Console.WriteLine("\n=== ALL VERIFICATION TESTS PASSED ===");
}
finally
{
    try { Directory.Delete(tempRoot, recursive: true); } catch { }
}

static string RunProcess(string exePath, string workDir)
{
    var psi = new ProcessStartInfo
    {
        FileName = exePath,
        WorkingDirectory = workDir,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true
    };
    using var proc = Process.Start(psi)!;
    string stdout = proc.StandardOutput.ReadToEnd();
    string stderr = proc.StandardError.ReadToEnd();
    proc.WaitForExit(15000);
    if (proc.ExitCode != 0)
    {
        throw new Exception($"Process {exePath} exited with {proc.ExitCode}: {stderr}\n{stdout}");
    }
    return stdout;
}
