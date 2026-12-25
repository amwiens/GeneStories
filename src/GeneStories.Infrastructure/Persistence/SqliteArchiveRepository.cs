using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of the archive records.
/// </summary>
public sealed class SqliteArchiveRepository : IArchiveRepository
{
    private readonly ArchiveState _state;

    public SqliteArchiveRepository(ArchiveState state)
    {
        _state = state;
    }

    private GenealogyDbContext CreateContext()
    {
        var path = _state.CurrentPath
            ?? throw new InvalidOperationException("No archive is open.");
        return SqliteDbContextFactory.Create(path);
    }

    public async Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var archive = await db.ArchiveInfo.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var recentPeople = await db.People.AsNoTracking()
            .OrderByDescending(person => person.UpdatedUtc)
            .Take(5)
            .ToListAsync(cancellationToken);
        await ApplyVitalEventsToPeopleAsync(db, recentPeople, cancellationToken);

        var recentPlaces = await db.Places.AsNoTracking()
            .OrderByDescending(place => place.UpdatedUtc)
            .Take(4)
            .ToListAsync(cancellationToken);

        var recentMedia = await db.MediaItems.AsNoTracking()
            .OrderByDescending(item => item.AddedUtc)
            .Take(4)
            .ToListAsync(cancellationToken);

        var stats = new ArchiveStats(
            await db.People.CountAsync(cancellationToken),
            await db.Families.CountAsync(cancellationToken),
            await db.Places.CountAsync(place => place.OwnerPlaceId == null, cancellationToken),
            await db.MediaItems.CountAsync(cancellationToken),
            await db.FamilyChildren.CountAsync(cancellationToken),
            await db.MediaItems.CountAsync(item => item.Type == MediaType.Image, cancellationToken));

        var datedPeople = await CountDatedPeopleAsync(db, cancellationToken);

        var peopleIds = await db.People.AsNoTracking()
            .Select(person => person.Id)
            .ToListAsync(cancellationToken);

        var links = await db.FamilyChildren.AsNoTracking()
            .Select(link => new
            {
                link.ChildId,
                Partner1Id = link.Family!.Partner1Id,
                Partner2Id = link.Family!.Partner2Id,
            })
            .ToListAsync(cancellationToken);

        var parentLinks = links
            .Select(link => new FamilyParentLink(link.ChildId, link.Partner1Id, link.Partner2Id))
            .ToList();

        var generations = GenerationCalculator.Calculate(peopleIds, parentLinks);

        return new DashboardData(
            archive,
            recentPeople,
            recentPlaces,
            recentMedia,
            stats,
            datedPeople,
            generations);
    }

    public async Task<PeoplePageData> GetPeoplePageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var places = await db.Places.AsNoTracking()
            .OrderBy(place => place.Name)
            .ToListAsync(cancellationToken);

        var people = await db.People.AsNoTracking()
            .OrderBy(person => person.Surname)
            .ThenBy(person => person.GivenName)
            .ToListAsync(cancellationToken);
        await ApplyVitalEventsToPeopleAsync(db, people, cancellationToken);

        var thumbnails = await GetPrimaryThumbnailsAsync(db, MediaLinkType.Person, cancellationToken);
        var mediaLinks = await GetMediaLinksAsync(db, MediaLinkType.Person, cancellationToken);
        var websiteLinks = await GetWebsiteLinksAsync(db, MediaLinkType.Person, cancellationToken);
        var eventLinks = await GetEventLinksAsync(db, FactRecordType.Person, cancellationToken);

        return new PeoplePageData(people, places, thumbnails, mediaLinks, websiteLinks, eventLinks);
    }

    public async Task<FamiliesPageData> GetFamiliesPageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var places = await db.Places.AsNoTracking()
            .OrderBy(place => place.Name)
            .ToListAsync(cancellationToken);

        var people = await db.People.AsNoTracking()
            .OrderBy(person => person.Surname)
            .ThenBy(person => person.GivenName)
            .ToListAsync(cancellationToken);

        var families = await db.Families.AsNoTracking()
            .Include(family => family.Partner1)
            .Include(family => family.Partner2)
            .Include(family => family.Children)
                .ThenInclude(child => child.Child)
            .OrderBy(family => family.Id)
            .ToListAsync(cancellationToken);

        foreach (var family in families)
        {
            family.Children = family.Children
                .OrderBy(child => child.SortOrder)
                .ThenBy(child => child.Id)
                .ToList();
        }

        var displayedPeople = people
            .Concat(families.SelectMany(family => new[] { family.Partner1, family.Partner2 }.OfType<Person>()))
            .Concat(families.SelectMany(family => family.Children.Select(child => child.Child).OfType<Person>()))
            .Distinct()
            .ToList();
        await ApplyVitalEventsToPeopleAsync(db, displayedPeople, cancellationToken);

        var familyThumbnails = await GetPrimaryThumbnailsAsync(db, MediaLinkType.Family, cancellationToken);
        var personThumbnails = await GetPrimaryThumbnailsAsync(db, MediaLinkType.Person, cancellationToken);
        var mediaLinks = await GetMediaLinksAsync(db, MediaLinkType.Family, cancellationToken);
        var websiteLinks = await GetWebsiteLinksAsync(db, MediaLinkType.Family, cancellationToken);
        var eventLinks = await GetEventLinksAsync(db, FactRecordType.Family, cancellationToken);
        await ApplyMarriageEventsToFamiliesAsync(db, families, eventLinks, cancellationToken);

        return new FamiliesPageData(
            families,
            people,
            places,
            familyThumbnails,
            personThumbnails,
            mediaLinks,
            websiteLinks,
            eventLinks);
    }

    public async Task<PlacesPageData> GetPlacesPageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var places = await db.Places.AsNoTracking()
            .Include(place => place.OwnerPlace)
            .Include(place => place.Details)
            .OrderBy(place => place.Name)
            .ToListAsync(cancellationToken);

        var thumbnails = await GetPrimaryThumbnailsAsync(db, MediaLinkType.Place, cancellationToken);
        var mediaLinks = await GetMediaLinksAsync(db, MediaLinkType.Place, cancellationToken);
        var websiteLinks = await GetWebsiteLinksAsync(db, MediaLinkType.Place, cancellationToken);

        return new PlacesPageData(places, thumbnails, mediaLinks, websiteLinks);
    }

    public async Task<LibraryData> GetLibraryAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var people = await db.People.AsNoTracking()
            .OrderBy(person => person.Surname)
            .ThenBy(person => person.GivenName)
            .ToListAsync(cancellationToken);
        await ApplyVitalEventsToPeopleAsync(db, people, cancellationToken);

        var families = await db.Families.AsNoTracking()
            .Include(family => family.Partner1)
            .Include(family => family.Partner2)
            .OrderBy(family => family.Id)
            .ToListAsync(cancellationToken);

        var places = await db.Places.AsNoTracking()
            .OrderBy(place => place.Name)
            .ToListAsync(cancellationToken);

        var media = await db.MediaItems.AsNoTracking()
            .Include(item => item.Attachments)
            .Include(item => item.Tags)
            .OrderByDescending(item => item.AddedUtc)
            .ToListAsync(cancellationToken);

        var websites = await db.Websites.AsNoTracking()
            .Include(website => website.Attachments)
            .Include(website => website.OwnerSite)
            .Include(website => website.SubPages)
                .ThenInclude(subPage => subPage.Attachments)
            .OrderBy(website => website.OwnerSiteId)
            .ThenBy(website => website.Url)
            .ToListAsync(cancellationToken);

        foreach (var item in media)
        {
            foreach (var attachment in item.Attachments)
            {
                attachment.TargetLabel = attachment.LinkType switch
                {
                    MediaLinkType.Person => people.FirstOrDefault(person => person.Id == attachment.TargetId)?.FullName
                        ?? "Missing person",
                    MediaLinkType.Family => families.FirstOrDefault(family => family.Id == attachment.TargetId)?.DisplayName
                        ?? "Missing family",
                    MediaLinkType.Place => places.FirstOrDefault(place => place.Id == attachment.TargetId)?.Name
                        ?? "Missing place",
                    _ => "Unlinked item",
                };
            }
        }

        foreach (var website in websites.SelectMany(website => website.SubPages.Append(website)))
        {
            foreach (var attachment in website.Attachments)
            {
                attachment.TargetLabel = attachment.LinkType switch
                {
                    MediaLinkType.Person => people.FirstOrDefault(person => person.Id == attachment.TargetId)?.FullName
                        ?? "Missing person",
                    MediaLinkType.Family => families.FirstOrDefault(family => family.Id == attachment.TargetId)?.DisplayName
                        ?? "Missing family",
                    MediaLinkType.Place => places.FirstOrDefault(place => place.Id == attachment.TargetId)?.Name
                        ?? "Missing place",
                    MediaLinkType.Media => media.FirstOrDefault(item => item.Id == attachment.TargetId)?.Title
                        ?? "Missing media item",
                    _ => "Unlinked item",
                };
            }
        }

        var mediaWebsiteLinks = websites
            .SelectMany(website => website.Attachments.Select(attachment => (Website: website, Attachment: attachment)))
            .Where(link => link.Attachment.LinkType == MediaLinkType.Media)
            .GroupBy(link => link.Attachment.TargetId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<LinkedWebsite>)group
                    .OrderBy(link => link.Website.Name)
                    .ThenBy(link => link.Website.Url)
                    .Select(link => new LinkedWebsite(
                        link.Website.Id,
                        link.Website.Name,
                        link.Website.Url,
                        link.Attachment.Caption,
                        link.Website.PostDate,
                        link.Website.OwnerSiteId.HasValue))
                    .ToList());

        return new LibraryData(people, families, places, media, websites, mediaWebsiteLinks);
    }

    public async Task<FactTypesPageData> GetFactTypesPageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var factTypes = await db.FactTypes.AsNoTracking()
            .OrderBy(factType => factType.RecordType)
            .ThenBy(factType => factType.Name)
            .ToListAsync(cancellationToken);

        return new FactTypesPageData(factTypes);
    }

    public async Task<int> SaveFactTypeAsync(FactType factType, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        FactType target;
        if (factType.Id == 0)
        {
            target = new FactType
            {
                CreatedUtc = factType.CreatedUtc,
                // User-created fact types are never built-in.
                IsBuiltIn = false,
            };
            db.FactTypes.Add(target);
        }
        else
        {
            // Load the tracked entity so IsBuiltIn remains unchanged; the editor never supplies it.
            target = await db.FactTypes.FirstAsync(existing => existing.Id == factType.Id, cancellationToken);
        }

        CopyFactType(factType, target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task DeleteFactTypeAsync(int factTypeId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var factType = await db.FactTypes.FirstOrDefaultAsync(existing => existing.Id == factTypeId, cancellationToken);
        if (factType is null)
            return;

        if (factType.IsBuiltIn)
            throw new InvalidOperationException("Built-in fact types cannot be deleted.");

        db.FactTypes.Remove(factType);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> FactTypeNameExistsAsync(
        FactRecordType recordType,
        string name,
        int? exceptId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.FactTypes.AsNoTracking().AnyAsync(factType =>
            factType.RecordType == recordType &&
            factType.Name == name &&
            (!exceptId.HasValue || factType.Id != exceptId.Value), cancellationToken);
    }

    public async Task<IReadOnlyList<GenealogyEvent>> GetEventsAsync(
        FactRecordType ownerType,
        int ownerId,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.Events.AsNoTracking()
            .Where(entry => entry.OwnerType == ownerType && entry.OwnerId == ownerId)
            .OrderBy(entry => entry.IsPrimary ? 0 : 1)
            .ThenBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> SaveEventAsync(
        GenealogyEvent genealogyEvent,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var factType = await db.FactTypes.AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.Id == genealogyEvent.EventTypeId, cancellationToken)
            ?? throw new InvalidOperationException("The selected event type does not exist.");

        if (factType.RecordType != genealogyEvent.OwnerType)
            throw new InvalidOperationException("The event type does not apply to this owner type.");

        // The event stores the fact type's sentence template at save time.
        genealogyEvent.Sentence = factType.Sentence;

        var ownerExists = genealogyEvent.OwnerType switch
        {
            FactRecordType.Person => await db.People.AnyAsync(
                person => person.Id == genealogyEvent.OwnerId, cancellationToken),
            FactRecordType.Family => await db.Families.AnyAsync(
                family => family.Id == genealogyEvent.OwnerId, cancellationToken),
            _ => false,
        };
        if (!ownerExists)
            throw new InvalidOperationException("The event owner does not exist.");

        if (genealogyEvent.PlaceDetailId is { } detailId)
        {
            if (genealogyEvent.PlaceId is null)
                throw new InvalidOperationException("A place detail requires a place.");

            var detailBelongsToPlace = await db.Places.AsNoTracking().AnyAsync(
                place => place.Id == detailId && place.OwnerPlaceId == genealogyEvent.PlaceId,
                cancellationToken);
            if (!detailBelongsToPlace)
                throw new InvalidOperationException("The place detail does not belong to the selected place.");
        }

        GenealogyEvent target;
        if (genealogyEvent.Id == 0)
        {
            target = new GenealogyEvent { CreatedUtc = genealogyEvent.CreatedUtc };
            db.Events.Add(target);
        }
        else
        {
            target = await db.Events.FirstAsync(
                existing => existing.Id == genealogyEvent.Id, cancellationToken);
        }

        CopyEvent(genealogyEvent, target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task DeleteEventAsync(int eventId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var entry = await db.Events.FirstOrDefaultAsync(existing => existing.Id == eventId, cancellationToken);
        if (entry is null)
            return;

        db.Events.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<IReadOnlyDictionary<int, byte[]>> GetPrimaryThumbnailsAsync(
        GenealogyDbContext db,
        MediaLinkType linkType,
        CancellationToken cancellationToken)
    {
        var links = await db.MediaAttachments.AsNoTracking()
            .Include(link => link.MediaItem)
            .Where(link => link.LinkType == linkType && link.IsPrimary)
            .ToListAsync(cancellationToken);

        return links
            .Where(link => link.MediaItem?.Thumbnail is { Length: > 0 })
            .GroupBy(link => link.TargetId)
            .ToDictionary(group => group.Key, group => group.First().MediaItem!.Thumbnail!);
    }

    private static async Task<IReadOnlyDictionary<int, IReadOnlyList<LinkedMediaItem>>> GetMediaLinksAsync(
        GenealogyDbContext db,
        MediaLinkType linkType,
        CancellationToken cancellationToken)
    {
        var links = await db.MediaAttachments.AsNoTracking()
            .Include(link => link.MediaItem)
            .Where(link => link.LinkType == linkType)
            .ToListAsync(cancellationToken);

        return links
            .Where(link => link.MediaItem is not null)
            .OrderBy(link => LinkedMediaItem.DateSortBucket(link.MediaItem!.DateText))
            .ThenBy(link => LinkedMediaItem.DateSortValue(link.MediaItem!.DateText))
            .ThenBy(link => link.MediaItem!.AddedUtc)
            .ThenBy(link => link.MediaItemId)
            .GroupBy(link => link.TargetId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<LinkedMediaItem>)group
                    .Select(link => new LinkedMediaItem(
                        link.MediaItemId,
                        link.MediaItem!.Title,
                        link.Caption,
                        link.MediaItem.DateText,
                        link.MediaItem.TypeLabel,
                        link.MediaItem.FileName,
                        link.MediaItem.Thumbnail,
                        link.Id))
                    .ToList());
    }

    private static async Task<IReadOnlyDictionary<int, IReadOnlyList<LinkedWebsite>>> GetWebsiteLinksAsync(
        GenealogyDbContext db,
        MediaLinkType linkType,
        CancellationToken cancellationToken)
    {
        var links = await db.WebsiteAttachments.AsNoTracking()
            .Include(link => link.Website)
            .Where(link => link.LinkType == linkType)
            .ToListAsync(cancellationToken);

        return links
            .Where(link => link.Website is not null)
            .OrderBy(link => link.Website!.Name)
            .ThenBy(link => link.Website!.Url)
            .GroupBy(link => link.TargetId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<LinkedWebsite>)group
                    .Select(link => new LinkedWebsite(
                        link.WebsiteId,
                        link.Website!.Name,
                        link.Website.Url,
                        link.Caption,
                        link.Website.PostDate,
                        link.Website.OwnerSiteId.HasValue))
                    .ToList());
    }

    private static async Task<IReadOnlyDictionary<int, IReadOnlyList<EventListItem>>> GetEventLinksAsync(
        GenealogyDbContext db,
        FactRecordType ownerType,
        CancellationToken cancellationToken)
    {
        var events = await db.Events.AsNoTracking()
            .Include(entry => entry.EventType)
            .Include(entry => entry.Place)
            .Include(entry => entry.PlaceDetail)
            .Where(entry => entry.OwnerType == ownerType)
            .ToListAsync(cancellationToken);

        return events
            .OrderBy(entry => EventListItem.DateSortBucket(entry.Date) == 0 ? 0 : 1)
            .ThenBy(entry => EventListItem.DateSortValue(entry.Date))
            .ThenBy(entry => entry.Id)
            .GroupBy(entry => entry.OwnerId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<EventListItem>)group
                    .Select(entry => new EventListItem(
                        entry.Id,
                        entry.EventTypeId,
                        entry.EventType?.Name ?? "Event",
                        entry.Date?.Trim() ?? string.Empty,
                        entry.PlaceId,
                        entry.PlaceDetailId,
                        BuildEventPlaceLabel(entry.Place, entry.PlaceDetail),
                        entry.Description?.Trim() ?? string.Empty,
                        entry.Sentence?.Trim() ?? string.Empty,
                        entry.IsPrimary,
                        entry.IsPrivate))
                    .ToList());
    }

    /// <summary>
    /// Combines the main place and optional place detail into a single display label.
    /// </summary>
    private static string BuildEventPlaceLabel(Place? place, Place? placeDetail)
    {
        var detailName = placeDetail?.Name?.Trim();
        var placeName = place?.Name?.Trim();

        if (!string.IsNullOrWhiteSpace(detailName) && !string.IsNullOrWhiteSpace(placeName))
            return $"{detailName}, {placeName}";
        if (!string.IsNullOrWhiteSpace(detailName))
            return detailName;
        if (!string.IsNullOrWhiteSpace(placeName))
            return placeName;
        return string.Empty;
    }

    public async Task<int> SavePersonAsync(Person person, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        Person target;
        if (person.Id == 0)
        {
            target = new Person { CreatedUtc = person.CreatedUtc };
            db.People.Add(target);
        }
        else
        {
            target = await db.People.FirstAsync(existing => existing.Id == person.Id, cancellationToken);
        }

        CopyPerson(person, target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task DeletePersonAsync(int personId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var person = await db.People.FirstOrDefaultAsync(existing => existing.Id == personId, cancellationToken);
        if (person is null)
            return;

        var events = await db.Events
            .Where(entry => entry.OwnerType == FactRecordType.Person && entry.OwnerId == personId)
            .ToListAsync(cancellationToken);
        if (events.Count > 0)
            db.Events.RemoveRange(events);

        db.People.Remove(person);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SaveFamilyAsync(
        Family family,
        IReadOnlyList<FamilyChildLink> children,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        Family target;
        if (family.Id == 0)
        {
            target = new Family { CreatedUtc = family.CreatedUtc };
            db.Families.Add(target);
        }
        else
        {
            target = await db.Families.FirstAsync(existing => existing.Id == family.Id, cancellationToken);
        }

        CopyFamily(family, target);
        await db.SaveChangesAsync(cancellationToken);

        var existingChildren = await db.FamilyChildren
            .Where(child => child.FamilyId == target.Id)
            .ToListAsync(cancellationToken);

        if (existingChildren.Count > 0)
            db.FamilyChildren.RemoveRange(existingChildren);

        var orderedChildren = children
            .Where(child => child.ChildId > 0)
            .GroupBy(child => child.ChildId)
            .Select(group => group.Last())
            .ToList();

        for (var index = 0; index < orderedChildren.Count; index++)
        {
            var link = orderedChildren[index];
            db.FamilyChildren.Add(new FamilyChild
            {
                FamilyId = target.Id,
                ChildId = link.ChildId,
                Relationship = link.Relationship,
                SortOrder = index,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task DeleteFamilyAsync(int familyId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var family = await db.Families.FirstOrDefaultAsync(existing => existing.Id == familyId, cancellationToken);
        if (family is null)
            return;

        var events = await db.Events
            .Where(entry => entry.OwnerType == FactRecordType.Family && entry.OwnerId == familyId)
            .ToListAsync(cancellationToken);
        if (events.Count > 0)
            db.Events.RemoveRange(events);

        db.Families.Remove(family);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> SavePlaceAsync(Place place, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        Place target;
        if (place.Id == 0)
        {
            target = new Place { CreatedUtc = place.CreatedUtc };
            db.Places.Add(target);
        }
        else
        {
            target = await db.Places.FirstAsync(existing => existing.Id == place.Id, cancellationToken);
        }

        CopyPlace(place, target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task DeletePlaceAsync(int placeId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var place = await db.Places.FirstOrDefaultAsync(existing => existing.Id == placeId, cancellationToken);
        if (place is null)
            return;

        db.Places.Remove(place);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> MediaPathExistsAsync(string path, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.MediaItems.AsNoTracking()
            .AnyAsync(item => item.FilePath == path, cancellationToken);
    }

    public async Task<int> AddMediaAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var target = new MediaItem
        {
            Title = item.Title,
            Description = item.Description,
            Content = item.Content,
            DateText = item.DateText,
            FilePath = item.FilePath,
            Type = item.Type,
            Thumbnail = item.Thumbnail,
            AddedUtc = item.AddedUtc,
        };

        db.MediaItems.Add(target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task UpdateMediaAsync(MediaItem item, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var target = await db.MediaItems
            .FirstAsync(existing => existing.Id == item.Id, cancellationToken);

        target.Title = item.Title;
        target.Description = item.Description;
        target.Content = item.Content;
        target.DateText = item.DateText;
        target.Type = item.Type;
        target.Thumbnail = item.Thumbnail;

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteMediaAsync(int mediaItemId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var item = await db.MediaItems.FirstOrDefaultAsync(existing => existing.Id == mediaItemId, cancellationToken);
        if (item is null)
            return;

        db.MediaItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> AddWebsiteAsync(Website website, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var target = new Website
        {
            Url = website.Url,
            Name = website.Name,
            PostDate = website.PostDate,
            Content = website.Content,
            OwnerSiteId = website.OwnerSiteId,
        };
        db.Websites.Add(target);
        await db.SaveChangesAsync(cancellationToken);
        return target.Id;
    }

    public async Task UpdateWebsiteAsync(Website website, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var target = await db.Websites.FirstAsync(existing => existing.Id == website.Id, cancellationToken);
        target.Url = website.Url;
        target.Name = website.Name;
        target.PostDate = website.PostDate;
        target.Content = website.Content;
        target.OwnerSiteId = website.OwnerSiteId;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteWebsiteAsync(int websiteId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var website = await db.Websites.FirstOrDefaultAsync(existing => existing.Id == websiteId, cancellationToken);
        if (website is null)
            return;
        db.Websites.Remove(website);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> WebsiteUrlExistsAsync(
        string url,
        int? exceptId = null,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        return await db.Websites.AsNoTracking().AnyAsync(website =>
            website.Url == url && (!exceptId.HasValue || website.Id != exceptId.Value), cancellationToken);
    }

    public async Task<bool> AddWebsiteAttachmentAsync(
        WebsiteAttachment attachment,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var exists = await db.WebsiteAttachments.AnyAsync(existing =>
            existing.WebsiteId == attachment.WebsiteId &&
            existing.LinkType == attachment.LinkType &&
            existing.TargetId == attachment.TargetId, cancellationToken);
        if (exists)
            return false;

        db.WebsiteAttachments.Add(new WebsiteAttachment
        {
            WebsiteId = attachment.WebsiteId,
            LinkType = attachment.LinkType,
            TargetId = attachment.TargetId,
            Caption = attachment.Caption,
        });
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task RemoveWebsiteAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var attachment = await db.WebsiteAttachments.FirstOrDefaultAsync(existing => existing.Id == attachmentId, cancellationToken);
        if (attachment is null)
            return;
        db.WebsiteAttachments.Remove(attachment);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<AttachmentAddResult> AddAttachmentAsync(
        MediaAttachment attachment,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        if (attachment.IsPrimary)
        {
            var media = await db.MediaItems.AsNoTracking()
                .FirstOrDefaultAsync(item => item.Id == attachment.MediaItemId, cancellationToken);
            if (media?.Type != MediaType.Image)
                attachment.IsPrimary = false;
        }

        var duplicate = await db.MediaAttachments.FirstOrDefaultAsync(existing =>
                existing.MediaItemId == attachment.MediaItemId &&
                existing.LinkType == attachment.LinkType &&
                existing.TargetId == attachment.TargetId,
            cancellationToken);

        if (duplicate is not null)
        {
            if (!attachment.IsPrimary)
                return AttachmentAddResult.AlreadyLinked;

            await ClearOtherPrimariesAsync(
                db, duplicate.LinkType, duplicate.TargetId, duplicate.Id, cancellationToken);
            duplicate.IsPrimary = true;
            await db.SaveChangesAsync(cancellationToken);
            return AttachmentAddResult.PrimaryUpdated;
        }

        if (attachment.IsPrimary)
        {
            await ClearOtherPrimariesAsync(
                db, attachment.LinkType, attachment.TargetId, exceptId: null, cancellationToken);
        }

        db.MediaAttachments.Add(new MediaAttachment
        {
            MediaItemId = attachment.MediaItemId,
            LinkType = attachment.LinkType,
            TargetId = attachment.TargetId,
            IsPrimary = attachment.IsPrimary,
            Caption = attachment.Caption,
        });

        await db.SaveChangesAsync(cancellationToken);
        return AttachmentAddResult.Added;
    }

    public async Task RemoveAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var attachment = await db.MediaAttachments
            .FirstOrDefaultAsync(existing => existing.Id == attachmentId, cancellationToken);
        if (attachment is null)
            return;

        db.MediaAttachments.Remove(attachment);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task TogglePrimaryAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var selected = await db.MediaAttachments
            .Include(attachment => attachment.MediaItem)
            .FirstOrDefaultAsync(existing => existing.Id == attachmentId, cancellationToken);

        if (selected?.MediaItem?.Type != MediaType.Image)
            return;

        if (selected.IsPrimary)
        {
            selected.IsPrimary = false;
        }
        else
        {
            await ClearOtherPrimariesAsync(
                db, selected.LinkType, selected.TargetId, selected.Id, cancellationToken);
            selected.IsPrimary = true;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAttachmentCaptionAsync(
        int attachmentId,
        string? caption,
        CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var attachment = await db.MediaAttachments
            .FirstOrDefaultAsync(existing => existing.Id == attachmentId, cancellationToken);
        if (attachment is null)
            return;

        attachment.Caption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddTagAsync(int mediaItemId, string name, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();

        var existingNames = await db.MediaTags
            .Where(tag => tag.MediaItemId == mediaItemId)
            .Select(tag => tag.Name)
            .ToListAsync(cancellationToken);

        if (existingNames.Any(existing => string.Equals(existing, name, StringComparison.OrdinalIgnoreCase)))
            return;

        db.MediaTags.Add(new MediaTag { MediaItemId = mediaItemId, Name = name });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveTagAsync(int tagId, CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var tag = await db.MediaTags.FirstOrDefaultAsync(existing => existing.Id == tagId, cancellationToken);
        if (tag is null)
            return;

        db.MediaTags.Remove(tag);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task ClearOtherPrimariesAsync(
        GenealogyDbContext db,
        MediaLinkType linkType,
        int targetId,
        int? exceptId,
        CancellationToken cancellationToken)
    {
        var primaries = await db.MediaAttachments
            .Include(attachment => attachment.MediaItem)
            .Where(attachment =>
                attachment.LinkType == linkType &&
                attachment.TargetId == targetId &&
                attachment.IsPrimary &&
                (exceptId == null || attachment.Id != exceptId))
            .ToListAsync(cancellationToken);

        foreach (var primary in primaries)
        {
            if (primary.MediaItem?.Type == MediaType.Image)
                primary.IsPrimary = false;
        }
    }

    private static async Task<(int? BirthId, int? DeathId)> GetVitalFactTypeIdsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var factTypes = await db.FactTypes.AsNoTracking().ToListAsync(cancellationToken);
        return (
            VitalFactTypes.FindBirth(factTypes)?.Id,
            VitalFactTypes.FindDeath(factTypes)?.Id);
    }

    /// <summary>
    /// Birth and death values live in the events table. Copy them onto the
    /// display-only person properties so lifespan and place displays keep working.
    /// </summary>
    private static async Task ApplyVitalEventsToPeopleAsync(
        GenealogyDbContext db,
        IReadOnlyList<Person> people,
        CancellationToken cancellationToken)
    {
        if (people.Count == 0)
            return;

        var (birthId, deathId) = await GetVitalFactTypeIdsAsync(db, cancellationToken);
        var vitalTypeIds = new[] { birthId, deathId }
            .Where(id => id.HasValue)
            .Select(id => id.GetValueOrDefault())
            .ToList();
        if (vitalTypeIds.Count == 0)
            return;

        var personIds = people.Select(person => person.Id).ToList();
        var events = await db.Events.AsNoTracking()
            .Include(entry => entry.Place)
            .Where(entry =>
                entry.OwnerType == FactRecordType.Person &&
                personIds.Contains(entry.OwnerId) &&
                vitalTypeIds.Contains(entry.EventTypeId))
            .OrderBy(entry => entry.Id)
            .ToListAsync(cancellationToken);
        if (events.Count == 0)
            return;

        foreach (var person in people)
        {
            var birthEvent = birthId is { } b
                ? events.LastOrDefault(entry => entry.OwnerId == person.Id && entry.EventTypeId == b)
                : null;
            if (birthEvent is not null)
            {
                person.BirthDate = NullIfBlank(birthEvent.Date);
                person.BirthPlaceId = birthEvent.PlaceId;
                person.BirthPlace = birthEvent.Place;
            }

            var deathEvent = deathId is { } d
                ? events.LastOrDefault(entry => entry.OwnerId == person.Id && entry.EventTypeId == d)
                : null;
            if (deathEvent is not null)
            {
                person.DeathDate = NullIfBlank(deathEvent.Date);
                person.DeathPlaceId = deathEvent.PlaceId;
                person.DeathPlace = deathEvent.Place;
            }
        }
    }

    private static async Task<int> CountDatedPeopleAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var personIds = new List<int>();
        var (birthId, deathId) = await GetVitalFactTypeIdsAsync(db, cancellationToken);
        var vitalTypeIds = new[] { birthId, deathId }
            .Where(id => id.HasValue)
            .Select(id => id.GetValueOrDefault())
            .ToList();
        if (vitalTypeIds.Count > 0)
        {
            var eventOwnerIds = await db.Events.AsNoTracking()
                .Where(entry =>
                    entry.OwnerType == FactRecordType.Person &&
                    vitalTypeIds.Contains(entry.EventTypeId))
                .Select(entry => entry.OwnerId)
                .Distinct()
                .ToListAsync(cancellationToken);
            personIds.AddRange(eventOwnerIds);
        }

        return personIds.Distinct().Count();
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void CopyPerson(Person source, Person target)
    {
        target.GivenName = source.GivenName;
        target.Surname = source.Surname;
        target.Nickname = source.Nickname;
        target.Sex = source.Sex;
        target.UpdatedUtc = source.UpdatedUtc;
    }

    /// <summary>
    /// Marriage details live in the events table. Copy them onto the display-only
    /// family property so the family header keeps working.
    /// </summary>
    private static async Task ApplyMarriageEventsToFamiliesAsync(
        GenealogyDbContext db,
        IReadOnlyList<Family> families,
        IReadOnlyDictionary<int, IReadOnlyList<EventListItem>> eventLinks,
        CancellationToken cancellationToken)
    {
        if (families.Count == 0)
            return;

        var factTypes = await db.FactTypes.AsNoTracking().ToListAsync(cancellationToken);
        var marriageType = MarriageFactTypes.FindMarriage(factTypes);
        if (marriageType is null)
            return;

        foreach (var family in families)
        {
            var marriageEvent = eventLinks.TryGetValue(family.Id, out var links)
                ? links.LastOrDefault(entry => entry.EventTypeId == marriageType.Id)
                : null;
            family.MarriageLabel = Family.FormatMarriageLabel(marriageEvent?.DateLabel, marriageEvent?.PlaceLabel);
        }
    }

    private static void CopyFamily(Family source, Family target)
    {
        target.Partner1Id = source.Partner1Id;
        target.Partner2Id = source.Partner2Id;
        target.Notes = source.Notes;
        target.UpdatedUtc = source.UpdatedUtc;
    }

    private static void CopyPlace(Place source, Place target)
    {
        target.Name = source.Name;
        target.Type = source.Type;
        target.OwnerPlaceId = source.OwnerPlaceId;
        target.Latitude = source.Latitude;
        target.Longitude = source.Longitude;
        target.Address = source.Address;
        target.Notes = source.Notes;
        target.UpdatedUtc = source.UpdatedUtc;
    }

    private static void CopyFactType(FactType source, FactType target)
    {
        target.RecordType = source.RecordType;
        target.Name = source.Name;
        target.Abbreviation = source.Abbreviation;
        target.GedcomTag = source.GedcomTag;
        target.UsesValue = source.UsesValue;
        target.UsesDate = source.UsesDate;
        target.UsesPlace = source.UsesPlace;
        target.Sentence = source.Sentence;
        // The built-in flag is only assigned when the row is created.
        target.UpdatedUtc = source.UpdatedUtc;
    }

    private static void CopyEvent(GenealogyEvent source, GenealogyEvent target)
    {
        target.EventTypeId = source.EventTypeId;
        target.OwnerType = source.OwnerType;
        target.OwnerId = source.OwnerId;
        target.PlaceId = source.PlaceId;
        target.PlaceDetailId = source.PlaceDetailId;
        target.Date = source.Date;
        target.IsPrimary = source.IsPrimary;
        target.IsPrivate = source.IsPrivate;
        target.Description = source.Description;
        target.Sentence = source.Sentence;
        target.ModifiedUtc = source.ModifiedUtc;
    }
}
