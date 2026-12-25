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
/// A person or family event shown in a details list.
/// </summary>
public sealed record EventListItem(
    int Id,
    int EventTypeId,
    string EventTypeName,
    string DateLabel,
    int? PlaceId,
    int? PlaceDetailId,
    string PlaceLabel,
    string Description,
    string Sentence,
    bool IsPrimary,
    bool IsPrivate)
{
    public bool HasDate => !string.IsNullOrWhiteSpace(DateLabel);
    public bool HasPlace => !string.IsNullOrWhiteSpace(PlaceLabel);
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);
    public bool HasSentence => !string.IsNullOrWhiteSpace(Sentence);
    public string DateAndPlaceLabel => HasDate && HasPlace
        ? $"{DateLabel} · {PlaceLabel}"
        : HasDate ? DateLabel : PlaceLabel;
    public bool HasDateOrPlace => HasDate || HasPlace;
    public string FlagsLabel => IsPrimary && IsPrivate
        ? "Primary · Private"
        : IsPrimary ? "Primary"
        : IsPrivate ? "Private"
        : string.Empty;
    public bool HasFlags => IsPrimary || IsPrivate;

    /// <summary>
    /// Orders dated events before undated events. Parseable dates sort chronologically,
    /// other nonblank dates follow them, and items with no date go last.
    /// </summary>
    public static int DateSortBucket(string? dateText) =>
        LinkedMediaItem.DateSortBucket(dateText);

    public static DateTime DateSortValue(string? dateText) =>
        LinkedMediaItem.DateSortValue(dateText);
}

/// <summary>
/// Everything the people page needs for a single render.
/// </summary>
public sealed record PeoplePageData(
    IReadOnlyList<Person> People,
    IReadOnlyList<Place> Places,
    IReadOnlyDictionary<int, byte[]> PrimaryThumbnails,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>> MediaLinks,
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> WebsiteLinks,
    IReadOnlyDictionary<int, IReadOnlyList<EventListItem>> EventLinks);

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
    IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>> WebsiteLinks,
    IReadOnlyDictionary<int, IReadOnlyList<EventListItem>> EventLinks);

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
