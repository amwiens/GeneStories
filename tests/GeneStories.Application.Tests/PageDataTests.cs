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

        var page = new PeoplePageData([person], [place], thumbnails, mediaLinks);

        Assert.Same(person, Assert.Single(page.People));
        Assert.Same(place, Assert.Single(page.Places));
        Assert.Equal([1, 2, 3], page.PrimaryThumbnails[42]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
    }

    [Fact]
    public void FamiliesPageData_KeepsRecordsThumbnailsAndMediaLinks()
    {
        var family = new Family { MarriageDate = "1902" };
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

        var page = new FamiliesPageData(
            [family],
            [person],
            [place],
            familyThumbnails,
            personThumbnails,
            mediaLinks);

        Assert.Same(family, Assert.Single(page.Families));
        Assert.Same(person, Assert.Single(page.People));
        Assert.Same(place, Assert.Single(page.Places));
        Assert.Equal([1, 2, 3], page.FamilyThumbnails[42]);
        Assert.Equal([4, 5, 6], page.PersonThumbnails[7]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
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

        var page = new PlacesPageData([place, detail], thumbnails, mediaLinks);

        Assert.Equal(2, page.Places.Count);
        Assert.Same(place, page.Places[0]);
        Assert.Same(detail, page.Places[1]);
        Assert.Equal([1, 2, 3], page.PrimaryThumbnails[42]);
        Assert.Same(media, Assert.Single(page.MediaLinks[42]));
        Assert.Same(detailMedia, Assert.Single(page.MediaLinks[43]));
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

        var library = new LibraryData([person], [family], [place], [media], [website]);

        Assert.Same(person, Assert.Single(library.People));
        Assert.Same(family, Assert.Single(library.Families));
        Assert.Same(place, Assert.Single(library.Places));
        Assert.Same(media, Assert.Single(library.Media));
        Assert.Same(website, Assert.Single(library.Websites));
    }
}
