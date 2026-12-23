using System.IO;
using System.Text;
using System.Text.Json;
using JoyOrder.App.Models;

namespace JoyOrder.App.Services;

public sealed class ProfileStore
{
    private const int MaxAutoBackups = 20;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public string SettingsDirectory { get; }
    public string BackupsDirectory { get; }
    public string JsonSettingsPath { get; }
    public string YamlSettingsPath { get; }
    public string ActiveFormat { get; private set; } = "json";

    public string SettingsPath => string.Equals(ActiveFormat, "yaml", StringComparison.OrdinalIgnoreCase)
        ? YamlSettingsPath
        : JsonSettingsPath;

    public ProfileStore(string? customDirectory = null)
    {
        SettingsDirectory = customDirectory ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JoyOrder");
        BackupsDirectory = Path.Combine(SettingsDirectory, "backups");
        JsonSettingsPath = Path.Combine(SettingsDirectory, "profiles.json");
        YamlSettingsPath = Path.Combine(SettingsDirectory, "profiles.yaml");
    }

    public AppSettings Load()
    {
        try
        {
            string? pathToLoad = ResolvePrimarySettingsFile();
            if (pathToLoad == null)
                return new AppSettings();

            var settings = LoadFromFile(pathToLoad);
            ActiveFormat = NormalizeFormat(
                string.IsNullOrWhiteSpace(settings.StorageFormat)
                    ? (pathToLoad.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase) ? "yaml" : "json")
                    : settings.StorageFormat);
            settings.StorageFormat = ActiveFormat;

            NormalizeLoadedProfiles(settings);
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings, bool createAutoBackup = false)
    {
        Directory.CreateDirectory(SettingsDirectory);
        ActiveFormat = NormalizeFormat(settings.StorageFormat);
        settings.StorageFormat = ActiveFormat;

        string targetPath = SettingsPath;
        string otherPath = ActiveFormat == "yaml" ? JsonSettingsPath : YamlSettingsPath;

        string serialized = Serialize(settings, ActiveFormat);

        // Create rolling automatic backup when requested and content actually changed
        if (createAutoBackup && File.Exists(targetPath))
        {
            try
            {
                string previous = File.ReadAllText(targetPath, Encoding.UTF8);
                if (!string.Equals(previous, serialized, StringComparison.Ordinal))
                {
                    CreateAutoBackupFile(previous, ActiveFormat);
                }
            }
            catch { }
        }

        string tempPath = targetPath + ".tmp";
        File.WriteAllText(tempPath, serialized, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(tempPath, targetPath, overwrite: true);

        // Remove stale file in the previous format so ResolvePrimarySettingsFile always picks the active one
        if (File.Exists(otherPath))
        {
            try { File.Delete(otherPath); } catch { }
        }
    }

    public void ExportBackup(AppSettings settings, string destinationPath)
    {
        string ext = Path.GetExtension(destinationPath).ToLowerInvariant();
        string format = (ext is ".yaml" or ".yml") ? "yaml" : "json";
        string serialized = Serialize(settings, format);

        string? dir = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(destinationPath, serialized, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    public AppSettings ImportBackup(string sourcePath)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Backup file not found.", sourcePath);

        var settings = LoadFromFile(sourcePath);
        NormalizeLoadedProfiles(settings);
        return settings;
    }

    public string CreateTimestampedBackupInBackupsDir(AppSettings settings)
    {
        Directory.CreateDirectory(BackupsDirectory);
        string ext = ActiveFormat == "yaml" ? "yaml" : "json";
        string fileName = $"joyorder_backup_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}";
        string fullPath = Path.Combine(BackupsDirectory, fileName);
        ExportBackup(settings, fullPath);
        return fullPath;
    }

    private string? ResolvePrimarySettingsFile()
    {
        bool hasJson = File.Exists(JsonSettingsPath);
        bool hasYaml = File.Exists(YamlSettingsPath);

        if (hasJson && hasYaml)
        {
            return File.GetLastWriteTimeUtc(YamlSettingsPath) >= File.GetLastWriteTimeUtc(JsonSettingsPath)
                ? YamlSettingsPath
                : JsonSettingsPath;
        }
        if (hasYaml) return YamlSettingsPath;
        if (hasJson) return JsonSettingsPath;
        return null;
    }

    private static AppSettings LoadFromFile(string path)
    {
        string text = File.ReadAllText(path, Encoding.UTF8);
        string trimmed = text.TrimStart();
        string ext = Path.GetExtension(path).ToLowerInvariant();

        bool isJson = trimmed.StartsWith('{') || (ext == ".json" && !trimmed.StartsWith("version:") && !trimmed.StartsWith('#'));
        AppSettings? settings;
        if (isJson)
        {
            settings = JsonSerializer.Deserialize<AppSettings>(text, JsonOptions);
        }
        else
        {
            settings = SettingsYamlCodec.Deserialize(text);
        }

        return settings ?? new AppSettings();
    }

    private static string Serialize(AppSettings settings, string format)
    {
        return string.Equals(format, "yaml", StringComparison.OrdinalIgnoreCase)
            ? SettingsYamlCodec.Serialize(settings)
            : JsonSerializer.Serialize(settings, JsonOptions);
    }

    private static string NormalizeFormat(string? format) =>
        string.Equals(format?.Trim(), "yaml", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(format?.Trim(), "yml", StringComparison.OrdinalIgnoreCase)
            ? "yaml"
            : "json";

    private void CreateAutoBackupFile(string previousContent, string format)
    {
        Directory.CreateDirectory(BackupsDirectory);
        string ext = format == "yaml" ? "yaml" : "json";
        string path = Path.Combine(BackupsDirectory, $"auto_{DateTime.Now:yyyyMMdd_HHmmss}.{ext}");
        File.WriteAllText(path, previousContent, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        // Prune oldest auto-backups beyond MaxAutoBackups
        var autoFiles = Directory.GetFiles(BackupsDirectory, "auto_*.*")
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Skip(MaxAutoBackups)
            .ToList();
        foreach (string old in autoFiles)
        {
            try { File.Delete(old); } catch { }
        }
    }

    private static void NormalizeLoadedProfiles(AppSettings settings)
    {
        settings.Language = string.IsNullOrWhiteSpace(settings.Language) ? "en" : settings.Language;
        settings.StorageFormat = NormalizeFormat(settings.StorageFormat);

        foreach (var p in settings.Profiles)
        {
            if (p.ExeExists && p.Architecture == BinaryArchitecture.Unknown)
            {
                p.Architecture = PeHeaderInspector.DetectArchitecture(p.ExePath);
            }
            p.RefreshDisplayOrders();
        }
    }
}
