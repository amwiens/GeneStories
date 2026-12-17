namespace GeneStories.Application.Models;

public sealed class RecentArchive
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTime LastOpenedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";
    public string GeocodioApiKey { get; set; } = string.Empty;
    public List<RecentArchive> RecentArchives { get; set; } = new();
}
