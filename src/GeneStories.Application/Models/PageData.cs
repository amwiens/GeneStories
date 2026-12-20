using GeneStories.Domain;

namespace GeneStories.Application.Models;

/// <summary>
/// Everything the dashboard needs for a single render.
/// </summary>
public sealed record DashboardData(
    ArchiveInfo? Archive,
    IReadOnlyList<Person> RecentPeople,
    IReadOnlyList<Place> RecentPlaces,
    IReadOnlyList<MediaItem> RecentMedia,
    ArchiveStats Stats,
    int DatedPeople,
    int GenerationCount);

/// <summary>
/// Everything the people page needs for a single render.
/// </summary>
public sealed record PeoplePageData(
    IReadOnlyList<Person> People,
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> PrimaryThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> WebsiteLinks);

/// <summary>
/// Everything the families page needs for a single render.
/// </summary>
public sealed record FamiliesPageData(
    IReadOnlyList<Family> Families,
    IReadOnlyList<Person> People,
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> FamilyThumbnails,
    IReadOnlyDictionary<int, byte[]> PersonThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> WebsiteLinks);

/// <summary>
/// Everything the places page needs for a single render.
/// </summary>
public sealed record PlacesPageData(
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> PrimaryThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> WebsiteLinks);

/// <summary>
/// Everything the fact types page needs for a single render.
/// </summary>
public sealed record FactTypesPageData(IReadOnlyList<FactType> FactTypes);

/// <summary>
/// Everything the library page needs for a single render.
/// </summary>
public sealed record LibraryData(
    IReadOnlyList<Person> People,
    IReadOnlyList<Family> Families,
    IReadOnlyList<Place> Places,
    IReadOnlyList<MediaItem> Media,
    IReadOnlyList<Website> Websites,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> MediaWebsiteLinks);
