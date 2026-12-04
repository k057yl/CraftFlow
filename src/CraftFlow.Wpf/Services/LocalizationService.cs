using System.Globalization;
using System.Resources;
using CraftFlow.Wpf.Resources;

namespace CraftFlow.Wpf.Services;

public static class LocalizationService
{
    private const char KEY_SPLIT_CHAR = ' ';
    private const char KEY_REPLACE_OLD = '.';
    private const char KEY_REPLACE_NEW = '_';
    private const string FORMAT_EXTRA_PART = "{0} ({1})";
    private const string RESOURCES_SUFFIX = ".resources";

    private static readonly IReadOnlyList<ResourceManager> _resourceManagers = DiscoverResourceManagers();

    public static CultureInfo CurrentCulture => CultureInfo.CurrentUICulture;

    public static event Action? LanguageChanged;

    public static void Initialize()
    {
        ApplyCulture(UserSettingsService.Language, notify: false);
    }

    public static string Get(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return string.Empty;

        var parts = key.Split(KEY_SPLIT_CHAR, 2);
        var normalizedKey = parts[0].Replace(KEY_REPLACE_OLD, KEY_REPLACE_NEW);
        var culture = CultureInfo.CurrentUICulture;

        foreach (var manager in _resourceManagers)
        {
            var localized = manager.GetString(normalizedKey, culture);
            if (localized != null)
            {
                return parts.Length > 1 ? string.Format(FORMAT_EXTRA_PART, localized, parts[1]) : localized;
            }
        }

        return key;
    }

    public static void SetCulture(string cultureName)
    {
        UserSettingsService.SaveLanguage(cultureName);
        ApplyCulture(cultureName, notify: true);
    }

    private static List<ResourceManager> DiscoverResourceManagers()
    {
        var assembly = typeof(Strings).Assembly;
        var resourceNamespace = typeof(Strings).Namespace ?? "CraftFlow.Wpf.Resources";
        var prefix = $"{resourceNamespace}.";
        var defaultBaseName = typeof(Strings).FullName!;

        var baseNames = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal) &&
                           name.EndsWith(RESOURCES_SUFFIX, StringComparison.Ordinal))
            .Select(name => name[..^RESOURCES_SUFFIX.Length])
            .Distinct()
            .OrderBy(name => name == defaultBaseName ? 0 : 1)
            .ThenBy(name => name, StringComparer.Ordinal)
            .ToList();

        return baseNames
            .Select(baseName => new ResourceManager(baseName, assembly))
            .ToList();
    }

    private static void ApplyCulture(string cultureName, bool notify)
    {
        var culture = new CultureInfo(cultureName);

        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        if (notify)
        {
            LanguageChanged?.Invoke();
        }
    }
}