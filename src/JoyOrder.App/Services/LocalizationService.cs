using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace JoyOrder.App.Services;

public sealed record LanguageOption(string Code, string DisplayName)
{
    public override string ToString() => DisplayName;
}

/// <summary>
/// Dynamic multi-language localization service (English default).
/// Loads built-in embedded locale JSON files (en, ko, ja) and also discovers any user-provided
/// JSON locale packs placed in %AppData%\JoyOrder\locales\*.json.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    private const string EmbeddedLocalePrefix = "JoyOrder.Locales.";
    private const string DefaultLanguageCode = "en";

    public static LocalizationService Instance { get; } = new();

    private readonly Dictionary<string, Dictionary<string, string>> _catalogs = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<LanguageOption> _availableLanguages = [];
    private string _currentLanguage = DefaultLanguageCode;

    public IReadOnlyList<LanguageOption> AvailableLanguages => _availableLanguages;
    public string CurrentLanguage => _currentLanguage;

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler? LanguageChanged;

    private LocalizationService()
    {
        LoadEmbeddedLocales();
        LoadExternalLocales();
        RebuildLanguageList();
    }

    public string this[string key] => Get(key);

    public string Get(string key)
    {
        if (_catalogs.TryGetValue(_currentLanguage, out var current) && current.TryGetValue(key, out var val))
            return val;
        if (_catalogs.TryGetValue(DefaultLanguageCode, out var fallback) && fallback.TryGetValue(key, out var fbVal))
            return fbVal;
        return key;
    }

    public string Format(string key, params object[] args)
    {
        string template = Get(key);
        try
        {
            return string.Format(template, args);
        }
        catch
        {
            return template;
        }
    }

    public void SetLanguage(string? languageCode)
    {
        string target = string.IsNullOrWhiteSpace(languageCode) ? DefaultLanguageCode : languageCode.Trim();
        if (!_catalogs.ContainsKey(target))
        {
            target = DefaultLanguageCode;
        }
        if (string.Equals(_currentLanguage, target, StringComparison.OrdinalIgnoreCase))
            return;

        _currentLanguage = target;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private void LoadEmbeddedLocales()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (string resName in asm.GetManifestResourceNames())
        {
            if (!resName.StartsWith(EmbeddedLocalePrefix, StringComparison.OrdinalIgnoreCase) ||
                !resName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                continue;

            string code = resName[EmbeddedLocalePrefix.Length..^5];
            try
            {
                using var stream = asm.GetManifestResourceStream(resName);
                if (stream == null) continue;
                var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
                if (dict != null)
                {
                    _catalogs[code] = new Dictionary<string, string>(dict, StringComparer.OrdinalIgnoreCase);
                }
            }
            catch { }
        }
    }

    private void LoadExternalLocales()
    {
        try
        {
            string extDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "JoyOrder",
                "locales");
            if (!Directory.Exists(extDir)) return;

            foreach (string file in Directory.GetFiles(extDir, "*.json"))
            {
                string code = Path.GetFileNameWithoutExtension(file);
                if (string.IsNullOrWhiteSpace(code)) continue;
                try
                {
                    string json = File.ReadAllText(file);
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                    if (dict != null)
                    {
                        _catalogs[code] = new Dictionary<string, string>(dict, StringComparer.OrdinalIgnoreCase);
                    }
                }
                catch { }
            }
        }
        catch { }
    }

    private void RebuildLanguageList()
    {
        _availableLanguages.Clear();
        // Keep English first as default, then sort remaining alphabetically
        var orderedCodes = _catalogs.Keys
            .OrderBy(k => string.Equals(k, DefaultLanguageCode, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .ThenBy(k => k, StringComparer.OrdinalIgnoreCase);

        foreach (string code in orderedCodes)
        {
            string displayName = _catalogs[code].TryGetValue("_meta.name", out var metaName) && !string.IsNullOrWhiteSpace(metaName)
                ? metaName
                : code;
            _availableLanguages.Add(new LanguageOption(code, displayName));
        }
    }
}
