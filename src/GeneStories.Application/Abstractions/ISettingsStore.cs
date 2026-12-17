using GeneStories.Application.Models;

namespace GeneStories.Application.Abstractions;

/// <summary>
/// Persists user preferences such as the selected theme and recent archives.
/// </summary>
public interface ISettingsStore
{
    AppSettings Current { get; }

    IReadOnlyList<RecentArchive> RecentArchives { get; }

    void AddRecent(string path, string name);

    void RemoveRecent(string path);

    void SetTheme(string theme);

    void SetGeocodioApiKey(string apiKey);

    void Save();
}
