using System.Globalization;
using System.IO;
using System.Text;
using JoyOrder.App.Models;

namespace JoyOrder.App.Services;

/// <summary>
/// Clean, deterministic, zero-dependency YAML serializer and parser for AppSettings.
/// Safely quotes strings containing Windows backslashes, colons, braces, or Unicode.
/// </summary>
public static class SettingsYamlCodec
{
    public static string Serialize(AppSettings settings)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# JoyOrder Configuration Backup / Storage (YAML)");
        sb.AppendLine($"version: {settings.Version}");
        sb.AppendLine($"language: {Quote(settings.Language)}");
        sb.AppendLine($"storageFormat: {Quote(settings.StorageFormat)}");
        sb.AppendLine($"lastSelectedProfileId: {Quote(settings.LastSelectedProfileId ?? string.Empty)}");
        sb.AppendLine($"startMinimizedToTray: {(settings.StartMinimizedToTray ? "true" : "false")}");

        if (settings.MainWindowBounds != null)
        {
            var b = settings.MainWindowBounds;
            sb.AppendLine("mainWindowBounds:");
            sb.AppendLine($"  left: {b.Left.ToString("R", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"  top: {b.Top.ToString("R", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"  width: {b.Width.ToString("R", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"  height: {b.Height.ToString("R", CultureInfo.InvariantCulture)}");
            sb.AppendLine($"  isMaximized: {(b.IsMaximized ? "true" : "false")}");
        }

        if (settings.Profiles.Count == 0)
        {
            sb.AppendLine("profiles: []");
            return sb.ToString();
        }

        sb.AppendLine("profiles:");
        foreach (var p in settings.Profiles)
        {
            sb.AppendLine($"  - id: {Quote(p.Id)}");
            sb.AppendLine($"    exePath: {Quote(p.ExePath)}");
            sb.AppendLine($"    enabled: {(p.Enabled ? "true" : "false")}");
            sb.AppendLine($"    enableDirectInput: {(p.EnableDirectInput ? "true" : "false")}");
            sb.AppendLine($"    enableWinMm: {(p.EnableWinMm ? "true" : "false")}");
            sb.AppendLine($"    enableXInput: {(p.EnableXInput ? "true" : "false")}");
            sb.AppendLine($"    hideUnlisted: {(p.HideUnlisted ? "true" : "false")}");
            sb.AppendLine($"    enableDebugLog: {(p.EnableDebugLog ? "true" : "false")}");
            sb.AppendLine($"    hasCustomOrder: {(p.HasCustomOrder ? "true" : "false")}");
            sb.AppendLine($"    architecture: {Quote(p.Architecture.ToString())}");
            sb.AppendLine($"    lastAppliedUtc: {Quote(p.LastAppliedUtc?.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty)}");

            if (p.Devices.Count == 0)
            {
                sb.AppendLine("    devices: []");
            }
            else
            {
                sb.AppendLine("    devices:");
                foreach (var d in p.Devices)
                {
                    sb.AppendLine($"      - name: {Quote(d.Name)}");
                    sb.AppendLine($"        instanceGuid: {Quote(d.InstanceGuid)}");
                    sb.AppendLine($"        productGuid: {Quote(d.ProductGuid)}");
                    sb.AppendLine($"        vendorId: {d.VendorId}");
                    sb.AppendLine($"        productId: {d.ProductId}");
                    sb.AppendLine($"        winMmId: {d.WinMmId}");
                    sb.AppendLine($"        xInputSlot: {d.XInputSlot}");
                    sb.AppendLine($"        supportsDirectInput: {(d.SupportsDirectInput ? "true" : "false")}");
                    sb.AppendLine($"        supportsWinMm: {(d.SupportsWinMm ? "true" : "false")}");
                    sb.AppendLine($"        supportsXInput: {(d.SupportsXInput ? "true" : "false")}");
                    sb.AppendLine($"        isSelected: {(d.IsSelected ? "true" : "false")}");
                }
            }
        }

        return sb.ToString();
    }

    public static AppSettings Deserialize(string yamlText)
    {
        var settings = new AppSettings();
        AppProfile? currentProfile = null;
        JoystickDeviceEntry? currentDevice = null;
        bool inMainWindowBounds = false;

        using var reader = new StringReader(yamlText);
        string? rawLine;
        while ((rawLine = reader.ReadLine()) != null)
        {
            string trimmed = rawLine.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
                continue;

            int indent = CountLeadingSpaces(rawLine);

            // Top-level keys (indent == 0)
            if (indent == 0)
            {
                currentProfile = null;
                currentDevice = null;
                inMainWindowBounds = false;
                if (!TrySplitKeyValue(trimmed, out string key, out string val))
                    continue;

                switch (key)
                {
                    case "version":
                        if (int.TryParse(val, out int ver)) settings.Version = ver;
                        break;
                    case "language":
                        settings.Language = Unquote(val);
                        break;
                    case "storageFormat":
                        settings.StorageFormat = Unquote(val);
                        break;
                    case "lastSelectedProfileId":
                        string id = Unquote(val);
                        settings.LastSelectedProfileId = string.IsNullOrEmpty(id) ? null : id;
                        break;
                    case "startMinimizedToTray":
                        settings.StartMinimizedToTray = ParseBool(val, false);
                        break;
                    case "mainWindowBounds":
                        inMainWindowBounds = true;
                        settings.MainWindowBounds = new WindowBounds();
                        break;
                }
                continue;
            }

            if (inMainWindowBounds && settings.MainWindowBounds != null && indent == 2)
            {
                if (TrySplitKeyValue(trimmed, out string bKey, out string bVal))
                {
                    switch (bKey)
                    {
                        case "left":
                            if (double.TryParse(bVal, NumberStyles.Float, CultureInfo.InvariantCulture, out double left))
                                settings.MainWindowBounds.Left = left;
                            break;
                        case "top":
                            if (double.TryParse(bVal, NumberStyles.Float, CultureInfo.InvariantCulture, out double top))
                                settings.MainWindowBounds.Top = top;
                            break;
                        case "width":
                            if (double.TryParse(bVal, NumberStyles.Float, CultureInfo.InvariantCulture, out double width))
                                settings.MainWindowBounds.Width = width;
                            break;
                        case "height":
                            if (double.TryParse(bVal, NumberStyles.Float, CultureInfo.InvariantCulture, out double height))
                                settings.MainWindowBounds.Height = height;
                            break;
                        case "isMaximized":
                            settings.MainWindowBounds.IsMaximized = ParseBool(bVal, false);
                            break;
                    }
                }
                continue;
            }

            // Profile list item ("  - ...")
            if (indent == 2 && trimmed.StartsWith("- "))
            {
                currentProfile = new AppProfile();
                currentDevice = null;
                settings.Profiles.Add(currentProfile);
                string rest = trimmed[2..].Trim();
                if (TrySplitKeyValue(rest, out string key, out string val))
                {
                    ApplyProfileField(currentProfile, key, val);
                }
                continue;
            }

            // Profile properties (indent == 4)
            if (indent == 4 && currentProfile != null && !trimmed.StartsWith("- "))
            {
                currentDevice = null;
                if (TrySplitKeyValue(trimmed, out string key, out string val))
                {
                    ApplyProfileField(currentProfile, key, val);
                }
                continue;
            }

            // Device list item ("      - ...")
            if (indent == 6 && currentProfile != null && trimmed.StartsWith("- "))
            {
                currentDevice = new JoystickDeviceEntry();
                currentProfile.Devices.Add(currentDevice);
                string rest = trimmed[2..].Trim();
                if (TrySplitKeyValue(rest, out string key, out string val))
                {
                    ApplyDeviceField(currentDevice, key, val);
                }
                continue;
            }

            // Device properties (indent == 8)
            if (indent >= 8 && currentDevice != null)
            {
                if (TrySplitKeyValue(trimmed, out string key, out string val))
                {
                    ApplyDeviceField(currentDevice, key, val);
                }
            }
        }

        return settings;
    }

    private static void ApplyProfileField(AppProfile p, string key, string val)
    {
        switch (key)
        {
            case "id": p.Id = Unquote(val); break;
            case "exePath": p.ExePath = Unquote(val); break;
            case "enabled": p.Enabled = ParseBool(val, true); break;
            case "enableDirectInput": p.EnableDirectInput = ParseBool(val, true); break;
            case "enableWinMm": p.EnableWinMm = ParseBool(val, true); break;
            case "enableXInput": p.EnableXInput = ParseBool(val, true); break;
            case "hideUnlisted": p.HideUnlisted = ParseBool(val, true); break;
            case "enableDebugLog": p.EnableDebugLog = ParseBool(val, false); break;
            case "hasCustomOrder": p.HasCustomOrder = ParseBool(val, false); break;
            case "architecture":
                if (Enum.TryParse<BinaryArchitecture>(Unquote(val), ignoreCase: true, out var arch))
                    p.Architecture = arch;
                break;
            case "lastAppliedUtc":
                string dt = Unquote(val);
                if (!string.IsNullOrEmpty(dt) && DateTime.TryParse(dt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed))
                    p.LastAppliedUtc = parsed;
                break;
        }
    }

    private static void ApplyDeviceField(JoystickDeviceEntry d, string key, string val)
    {
        switch (key)
        {
            case "name": d.Name = Unquote(val); break;
            case "instanceGuid": d.InstanceGuid = Unquote(val); break;
            case "productGuid": d.ProductGuid = Unquote(val); break;
            case "vendorId": if (ushort.TryParse(val, out var vid)) d.VendorId = vid; break;
            case "productId": if (ushort.TryParse(val, out var pid)) d.ProductId = pid; break;
            case "winMmId": if (int.TryParse(val, out var wm)) d.WinMmId = wm; break;
            case "xInputSlot": if (int.TryParse(val, out var xi)) d.XInputSlot = xi; break;
            case "supportsDirectInput": d.SupportsDirectInput = ParseBool(val, false); break;
            case "supportsWinMm": d.SupportsWinMm = ParseBool(val, false); break;
            case "supportsXInput": d.SupportsXInput = ParseBool(val, false); break;
            case "isSelected": d.IsSelected = ParseBool(val, true); break;
        }
    }

    private static int CountLeadingSpaces(string line)
    {
        int n = 0;
        while (n < line.Length && line[n] == ' ') n++;
        return n;
    }

    private static bool TrySplitKeyValue(string text, out string key, out string val)
    {
        int colon = text.IndexOf(':');
        if (colon <= 0)
        {
            key = string.Empty;
            val = string.Empty;
            return false;
        }
        key = text[..colon].Trim();
        val = text[(colon + 1)..].Trim();
        return true;
    }

    private static bool ParseBool(string val, bool def)
    {
        string v = Unquote(val).ToLowerInvariant();
        if (v is "true" or "yes" or "1") return true;
        if (v is "false" or "no" or "0") return false;
        return def;
    }

    private static string Quote(string s)
    {
        var sb = new StringBuilder(s.Length + 2);
        sb.Append('"');
        foreach (char c in s)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default: sb.Append(c); break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    private static string Unquote(string s)
    {
        if (s.Length >= 2 && s[0] == '"' && s[^1] == '"')
        {
            var sb = new StringBuilder(s.Length - 2);
            for (int i = 1; i < s.Length - 1; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length - 1)
                {
                    char next = s[++i];
                    sb.Append(next switch
                    {
                        '\\' => '\\',
                        '"' => '"',
                        'n' => '\n',
                        'r' => '\r',
                        't' => '\t',
                        _ => next
                    });
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }
        if (s.Length >= 2 && s[0] == '\'' && s[^1] == '\'')
        {
            return s[1..^1].Replace("''", "'");
        }
        return s;
    }
}
