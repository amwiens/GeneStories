using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.Application.Tests;

public class PageDataTests
{
    [Fact]
    public void PeoplePageData_KeepsPeoplePlacesAndThumbnails()
    {
        var person = new Person { GivenName = "Ada", Surname = "Lovelace" };
        var place = new Place { Name = "London" };
        var thumbnails = new Dictionary<int, byte[]> { [42] = [1, 2, 3] };
        var media = new LinkedMediaItem(
            MediaItemId: 7,
            Title: "Wedding portrait",
            Caption: "On their wedding day",
            DateText: "12 Jun 1902",
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: [4, 5, 6]);
        var mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>
        {
            [42] = [media],
        };
        var website = new LinkedWebsite(7, "Family history", "https://example.com", "Family page", "1902", false);
        var websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>
        {
            [42] = [website],
        };
        var personEvent = new EventListItem(1, 10, "Birth", "10 Dec 1815", 5, 6, "London", "Home birth", "Born in London.", true, false);
        var eventLinks = new Dictionary<int, IReadOnlyList<EventListItem>>
        {
            [42] = [personEvent],
        };

        var page = new PeoplePageData([person], [place], thumbnails, mediaLinks, websiteLinks, eventLinks);

        Assert.Same(person, Assert.Single(page.People));
        Assert.Same(place, Assert.Single(page.Places));
        Assert.Equal([1, 2, 3], page.PrimaryThumbnails[42]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
        Assert.Same(website, Assert.Single(page.WebsiteLinks[42]));
        Assert.Same(personEvent, Assert.Single(page.EventLinks[42]));
    }

    [Fact]
    public void FamiliesPageData_KeepsRecordsThumbnailsAndMediaLinks()
    {
        var family = new Family { MarriageLabel = "Married 1902 · London" };
        var person = new Person { GivenName = "Ada", Surname = "Lovelace" };
        var place = new Place { Name = "London" };
        var familyThumbnails = new Dictionary<int, byte[]> { [42] = [1, 2, 3] };
        var personThumbnails = new Dictionary<int, byte[]> { [7] = [4, 5, 6] };
        var media = new LinkedMediaItem(
            MediaItemId: 9,
            Title: "Wedding portrait",
            Caption: "On their wedding day",
            DateText: "12 Jun 1902",
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: [7, 8, 9]);
        var mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>
        {
            [42] = [media],
        };
        var website = new LinkedWebsite(9, string.Empty, "https://example.com/family", null, null, false);
        var websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>
        {
            [42] = [website],
        };
        var familyEvent = new EventListItem(3, 60, "Marriage", "1 Jan 1900", 1, null, "London", string.Empty, "Married.", true, false);
        var eventLinks = new Dictionary<int, IReadOnlyList<EventListItem>>
        {
            [42] = [familyEvent],
        };

        var page = new FamiliesPageData(
            [family],
            [person],
            [place],
            familyThumbnails,
            personThumbnails,
            mediaLinks,
            websiteLinks,
            eventLinks);

        Assert.Same(family, Assert.Single(page.Families));
        Assert.Same(person, Assert.Single(page.People));
        Assert.Same(place, Assert.Single(page.Places));
        Assert.Equal([1, 2, 3], page.FamilyThumbnails[42]);
        Assert.Equal([4, 5, 6], page.PersonThumbnails[7]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
        Assert.Same(website, Assert.Single(page.WebsiteLinks[42]));
        Assert.Same(familyEvent, Assert.Single(page.EventLinks[42]));
    }

    [Fact]
    public void PlacesPageData_KeepsPlacesThumbnailsAndMediaLinks()
    {
        var place = new Place { Name = "Ashford" };
        var detail = new Place { Name = "St Mary's", OwnerPlaceId = 42 };
        var thumbnails = new Dictionary<int, byte[]> { [42] = [1, 2, 3] };
        var media = new LinkedMediaItem(
            MediaItemId: 11,
            Title: "Village square",
            Caption: "The market before the war",
            DateText: "1908",
            TypeLabel: "Photograph",
            FileName: "square.jpg",
            Thumbnail: [4, 5, 6]);
        var detailMedia = new LinkedMediaItem(
            MediaItemId: 12,
            Title: "Church register",
            Caption: null,
            DateText: "1881",
            TypeLabel: "Document",
            FileName: "register.jpg",
            Thumbnail: null);
        var mediaLinks = new Dictionary<int, IReadOnlyList<LinkedMediaItem>>
        {
            [42] = [media],
            [43] = [detailMedia],
        };
        var website = new LinkedWebsite(13, "Parish site", "https://example.com/parish", null, "1881", true);
        var detailWebsite = new LinkedWebsite(14, "Archive", "https://example.com/archive", "Register index", null, false);
        var websiteLinks = new Dictionary<int, IReadOnlyList<LinkedWebsite>>
        {
            [42] = [website],
            [43] = [detailWebsite],
        };

        var page = new PlacesPageData([place, detail], thumbnails, mediaLinks, websiteLinks);

        Assert.Equal(2, page.Places.Count);
        Assert.Same(place, page.Places[0]);
        Assert.Same(detail, page.Places[1]);
        Assert.Equal([1, 2, 3], page.PrimaryThumbnails[42]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
        Assert.Same(detailMedia, Assert.Single(page.MediaLinks[43]));
        Assert.Same(website, Assert.Single(page.WebsiteLinks[42]));
        Assert.Same(detailWebsite, Assert.Single(page.WebsiteLinks[43]));
    }

    [Fact]
    public void DashboardData_KeepsCountsAndRecentRecords()
    {
        var archive = new ArchiveInfo { Name = "Family" };
        var person = new Person { GivenName = "Ada" };
        var stats = new ArchiveStats(1, 0, 0, 0, 0, 0);

        var dashboard = new DashboardData(archive, [person], [], [], stats, 1, 2);

        Assert.Same(archive, dashboard.Archive);
        Assert.Same(person, Assert.Single(dashboard.RecentPeople));
        Assert.Equal(1, dashboard.Stats.People);
        Assert.Equal(1, dashboard.DatedPeople);
        Assert.Equal(2, dashboard.GenerationCount);
    }

    [Fact]
    public void LibraryData_KeepsEveryRecordType()
    {
        var person = new Person();
        var family = new Family();
        var place = new Place();
        var media = new MediaItem();
        var website = new Website();
        var links = new Dictionary<int, IReadOnlyList<LinkedWebsite>>
        {
            [7] = [new LinkedWebsite(1, "Site", "https://example.com", null, null, false)],
        };

        var library = new LibraryData([person], [family], [place], [media], [website], links);

        Assert.Same(person, Assert.Single(library.People));
        Assert.Same(family, Assert.Single(library.Families));
        Assert.Same(place, Assert.Single(library.Places));
        Assert.Same(media, Assert.Single(library.Media));
        Assert.Same(website, Assert.Single(library.Websites));
        Assert.Single(library.MediaWebsiteLinks[7]);
    }
}
