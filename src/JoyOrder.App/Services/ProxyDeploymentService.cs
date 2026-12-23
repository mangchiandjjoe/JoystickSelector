using System.IO;
using System.Reflection;
using System.Text;
using JoyOrder.App.Models;

namespace JoyOrder.App.Services;

public sealed record DeploymentResult(bool Success, string Message, IReadOnlyList<string> DeployedFiles, bool RequiresElevation = false);

public sealed class ProxyDeploymentService
{
    private static readonly byte[] ProxySignatureMarker = Encoding.ASCII.GetBytes("JOYORDER_PROXY_");
    private static readonly string[] AllProxyDlls =
    [
        "dinput8.dll",
        "winmm.dll",
        "xinput1_4.dll",
        "xinput1_3.dll",
        "xinput9_1_0.dll"
    ];

    private readonly string _proxiesRootDir;

    public ProxyDeploymentService(string? proxiesRootDir = null)
    {
        _proxiesRootDir = proxiesRootDir ?? Path.Combine(AppContext.BaseDirectory, "proxies");
    }

    public bool IsJoyOrderProxyDll(string dllPath)
    {
        if (!File.Exists(dllPath)) return false;
        try
        {
            byte[] bytes = File.ReadAllBytes(dllPath);
            return bytes.AsSpan().IndexOf(ProxySignatureMarker) >= 0;
        }
        catch
        {
            return false;
        }
    }

    public bool IsProfileDeployed(AppProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.DirectoryPath) || !Directory.Exists(profile.DirectoryPath))
            return false;

        string iniPath = Path.Combine(profile.DirectoryPath, "joyorder.ini");
        if (!File.Exists(iniPath))
            return false;

        try
        {
            string iniText = File.ReadAllText(iniPath, Encoding.UTF8);
            string sectionHeader = $"[profile:{profile.ExeName.ToLowerInvariant()}]";
            if (!iniText.Contains(sectionHeader, StringComparison.OrdinalIgnoreCase))
                return false;

            foreach (var dll in GetRequiredDlls(profile))
            {
                string targetDll = Path.Combine(profile.DirectoryPath, dll);
                if (!IsJoyOrderProxyDll(targetDll))
                    return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Synchronizes joyorder.ini and required proxy DLLs for all profiles sharing targetDir.
    /// </summary>
    public DeploymentResult SyncDirectory(string targetDir, IReadOnlyList<AppProfile> allProfiles)
    {
        if (string.IsNullOrWhiteSpace(targetDir) || !Directory.Exists(targetDir))
        {
            return new DeploymentResult(false, LocalizationService.Instance["DeployDirMissing"], []);
        }

        var dirProfiles = allProfiles
            .Where(p => string.Equals(p.DirectoryPath, targetDir, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var activeProfiles = dirProfiles.Where(p => p.Enabled).ToList();
        string iniPath = Path.Combine(targetDir, "joyorder.ini");

        if (activeProfiles.Count == 0)
        {
            CleanupDirectory(targetDir);
            foreach (var p in dirProfiles) p.IsDeployed = false;
            return new DeploymentResult(true, LocalizationService.Instance["DeployCleaned"], []);
        }

        // Determine required architecture (if a folder has multiple active profiles, prefer the first known architecture)
        var arch = activeProfiles
            .Select(p => p.Architecture == BinaryArchitecture.Unknown ? PeHeaderInspector.DetectArchitecture(p.ExePath) : p.Architecture)
            .FirstOrDefault(a => a != BinaryArchitecture.Unknown);

        if (arch == BinaryArchitecture.Unknown)
        {
            arch = BinaryArchitecture.X64;
        }

        string archFolder = arch == BinaryArchitecture.X86 ? "x86" : "x64";
        string sourceDir = Path.Combine(_proxiesRootDir, archFolder);

        var requiredDlls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in activeProfiles)
        {
            foreach (var dll in GetRequiredDlls(p))
            {
                requiredDlls.Add(dll);
            }
        }

        var deployedFiles = new List<string>();
        try
        {
            // 1. Deploy needed proxy DLLs (from disk folder if present, otherwise from embedded resources!)
            foreach (var dll in requiredDlls)
            {
                string srcPath = Path.Combine(sourceDir, dll);
                string dstPath = Path.Combine(targetDir, dll);

                if (File.Exists(dstPath) && !IsJoyOrderProxyDll(dstPath))
                {
                    string backupPath = dstPath + ".joyorder.bak";
                    if (!File.Exists(backupPath))
                    {
                        File.Copy(dstPath, backupPath, overwrite: false);
                    }
                }

                if (File.Exists(srcPath))
                {
                    File.Copy(srcPath, dstPath, overwrite: true);
                }
                else
                {
                    string resName = $"JoyOrder.Proxies.{archFolder}.{dll}";
                    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resName);
                    if (stream == null)
                    {
                        return new DeploymentResult(false, LocalizationService.Instance.Format("DeployMissingResFmt", resName), deployedFiles);
                    }
                    using var fs = new FileStream(dstPath, FileMode.Create, FileAccess.Write, FileShare.None);
                    stream.CopyTo(fs);
                }
                deployedFiles.Add(dll);
            }

            // 2. Remove proxy DLLs that are no longer needed (only if they belong to JoyOrder!)
            foreach (var dll in AllProxyDlls)
            {
                if (requiredDlls.Contains(dll)) continue;
                RemoveSingleProxyDll(targetDir, dll);
            }

            // 3. Write joyorder.ini with all active profiles in this directory
            string iniContent = BuildIniContent(activeProfiles);
            File.WriteAllText(iniPath, iniContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            deployedFiles.Add("joyorder.ini");

            DateTime now = DateTime.UtcNow;
            foreach (var p in dirProfiles)
            {
                p.IsDeployed = p.Enabled;
                if (p.Enabled) p.LastAppliedUtc = now;
            }

            return new DeploymentResult(
                true,
                LocalizationService.Instance.Format("DeploySuccessFmt", archFolder.ToUpperInvariant(), string.Join(", ", deployedFiles)),
                deployedFiles);
        }
        catch (UnauthorizedAccessException)
        {
            return new DeploymentResult(false, LocalizationService.Instance["DeployNoWriteAccess"], deployedFiles, RequiresElevation: true);
        }
        catch (IOException ex)
        {
            return new DeploymentResult(false, LocalizationService.Instance.Format("DeployFileInUseFmt", ex.Message), deployedFiles);
        }
        catch (Exception ex)
        {
            return new DeploymentResult(false, LocalizationService.Instance.Format("DeployFailedFmt", ex.Message), deployedFiles);
        }
    }

    public void CleanupDirectory(string targetDir)
    {
        if (string.IsNullOrWhiteSpace(targetDir) || !Directory.Exists(targetDir))
            return;

        foreach (var dll in AllProxyDlls)
        {
            RemoveSingleProxyDll(targetDir, dll);
        }

        string iniPath = Path.Combine(targetDir, "joyorder.ini");
        if (File.Exists(iniPath))
        {
            try { File.Delete(iniPath); } catch { }
        }
    }

    private void RemoveSingleProxyDll(string targetDir, string dllName)
    {
        string dstPath = Path.Combine(targetDir, dllName);
        string backupPath = dstPath + ".joyorder.bak";
        if (File.Exists(dstPath) && IsJoyOrderProxyDll(dstPath))
        {
            try
            {
                File.Delete(dstPath);
                if (File.Exists(backupPath))
                {
                    File.Move(backupPath, dstPath, overwrite: true);
                }
            }
            catch { }
        }
    }

    private static IEnumerable<string> GetRequiredDlls(AppProfile p)
    {
        if (p.EnableDirectInput) yield return "dinput8.dll";
        if (p.EnableWinMm) yield return "winmm.dll";
        if (p.EnableXInput)
        {
            yield return "xinput1_4.dll";
            yield return "xinput1_3.dll";
            yield return "xinput9_1_0.dll";
        }
    }

    private static string BuildIniContent(IReadOnlyList<AppProfile> activeProfiles)
    {
        var sb = new StringBuilder();
        sb.AppendLine("; Auto-generated by JoyOrder - do not edit manually while JoyOrder is active");
        sb.AppendLine();

        foreach (var p in activeProfiles)
        {
            sb.AppendLine($"[profile:{p.ExeName.ToLowerInvariant()}]");
            sb.AppendLine($"enabled={(p.Enabled ? 1 : 0)}");
            sb.AppendLine($"dinput={(p.EnableDirectInput ? 1 : 0)}");
            sb.AppendLine($"winmm={(p.EnableWinMm ? 1 : 0)}");
            sb.AppendLine($"xinput={(p.EnableXInput ? 1 : 0)}");
            sb.AppendLine($"hide_unlisted={(p.HideUnlisted ? 1 : 0)}");
            sb.AppendLine($"log={(p.EnableDebugLog ? 1 : 0)}");

            var orderedSelected = p.Devices.Where(d => d.IsSelected).ToList();
            sb.AppendLine($"device_count={orderedSelected.Count}");
            for (int i = 0; i < orderedSelected.Count; i++)
            {
                var d = orderedSelected[i];
                sb.AppendLine($"device.{i}.name={d.Name}");
                sb.AppendLine($"device.{i}.instance_guid={d.InstanceGuid}");
                sb.AppendLine($"device.{i}.product_guid={d.ProductGuid}");
                sb.AppendLine($"device.{i}.vid={d.VendorId:X4}");
                sb.AppendLine($"device.{i}.pid={d.ProductId:X4}");
                sb.AppendLine($"device.{i}.winmm_id={d.WinMmId}");
                sb.AppendLine($"device.{i}.xinput_slot={d.XInputSlot}");
            }
            sb.AppendLine();
        }

        return sb.ToString();
    }
}
