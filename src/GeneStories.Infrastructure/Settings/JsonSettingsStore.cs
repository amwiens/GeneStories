using System.Text.Json;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;

namespace GeneStories.Infrastructure.Settings;

/// <summary>
/// Stores user preferences in a small JSON file under the application data folder.
/// </summary>
public sealed class JsonSettingsStore : ISettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    private readonly string _settingsPath;
    private readonly object _gate = new();

    public JsonSettingsStore()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "GeneStories");
        Directory.CreateDirectory(folder);
        _settingsPath = Path.Combine(folder, "settings.json");
        Current = Load();
    }

    public AppSettings Current { get; private set; }

    public IReadOnlyList<RecentArchive> RecentArchives =>
        Current.RecentArchives
            .Where(recent => !string.IsNullOrWhiteSpace(recent.Path))
            .OrderByDescending(recent => recent.LastOpenedUtc)
            .ToList();

    public void AddRecent(string path, string name)
    {
        lock (_gate)
        {
            Current.RecentArchives.RemoveAll(recent =>
                string.Equals(recent.Path, path, StringComparison.OrdinalIgnoreCase));

            Current.RecentArchives.Insert(0, new RecentArchive
            {
                Path = path,
                Name = string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(path) : name,
                LastOpenedUtc = DateTime.UtcNow,
            });

            if (Current.RecentArchives.Count > 8)
                Current.RecentArchives.RemoveRange(8, Current.RecentArchives.Count - 8);

            Save();
        }
    }

    public void RemoveRecent(string path)
    {
        lock (_gate)
        {
            Current.RecentArchives.RemoveAll(recent =>
                string.Equals(recent.Path, path, StringComparison.OrdinalIgnoreCase));
            Save();
        }
    }

    public void SetTheme(string theme)
    {
        lock (_gate)
        {
            Current.Theme = theme;
            Save();
        }
    }

    public void SetGeocodioApiKey(string apiKey)
    {
        lock (_gate)
        {
            Current.GeocodioApiKey = apiKey?.Trim() ?? string.Empty;
            Save();
        }
    }

    public void Save()
    {
        try
        {
            var json = JsonSerializer.Serialize(Current, JsonOptions);
            File.WriteAllText(_settingsPath, json);
        }
        catch
        {
            // Preferences are best-effort; a failed write must never interrupt the app.
        }
    }

    private AppSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
                if (settings is not null)
                {
                    settings.RecentArchives ??= new List<RecentArchive>();
                    settings.GeocodioApiKey ??= string.Empty;
                    if (string.IsNullOrWhiteSpace(settings.Theme))
                        settings.Theme = "Dark";
                    return settings;
                }
            }
        }
        catch
        {
            // Fall back to defaults if the settings file is unreadable.
        }

        return new AppSettings();
    }
}
