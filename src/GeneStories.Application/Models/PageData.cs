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
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks);

/// <summary>
/// Everything the families page needs for a single render.
/// </summary>
public sealed record FamiliesPageData(
    IReadOnlyList<Family> Families,
    IReadOnlyList<Person> People,
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> FamilyThumbnails,
    IReadOnlyDictionary<int, byte[]> PersonThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks);

/// <summary>
/// Everything the places page needs for a single render.
/// </summary>
public sealed record PlacesPageData(
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> PrimaryThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks);

/// <summary>
/// Everything the library page needs for a single render.
/// </summary>
public sealed record LibraryData(
    IReadOnlyList<Person> People,
    IReadOnlyList<Family> Families,
    IReadOnlyList<Place> Places,
    IReadOnlyList<MediaItem> Media,
    IReadOnlyList<Website> Websites);
