using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.Infrastructure.Tests;

public class SqliteArchiveRepositoryTests
{
    [Fact]
    public async Task SavePersonAsync_RoundTripsThroughThePeoplePage()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Ada",
            Surname = "Lovelace",
            Sex = Sex.Female,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);

        var person = Assert.Single(page.People);
        Assert.Equal(personId, person.Id);
        Assert.Equal("Ada Lovelace", person.FullName);
        Assert.Equal(Sex.Female, person.Sex);
    }

    [Fact]
    public async Task DeletePersonAsync_RemovesThePerson()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Ada",
            Surname = "Lovelace",
        }, TestContext.Current.CancellationToken);

        await archive.Repository.DeletePersonAsync(personId, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);
        Assert.Empty(page.People);
    }

    [Fact]
    public async Task SaveFamilyAsync_LinksPartnersAndChildren()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var partnerOneId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Arthur",
            Surname = "Ashford",
        }, TestContext.Current.CancellationToken);
        var partnerTwoId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Eleanor",
            Surname = "Whitmore",
        }, TestContext.Current.CancellationToken);
        var childId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Margaret",
            Surname = "Ashford",
        }, TestContext.Current.CancellationToken);

        var familyId = await archive.Repository.SaveFamilyAsync(
            new Family
            {
                Partner1Id = partnerOneId,
                Partner2Id = partnerTwoId,
            },
            [new FamilyChildLink(childId, ChildRelationship.Biological)], TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken);

        var family = Assert.Single(page.Families);
        Assert.Equal(familyId, family.Id);
        Assert.Equal("Arthur Ashford", family.Partner1?.FullName);
        Assert.Equal("Eleanor Whitmore", family.Partner2?.FullName);
        Assert.Equal("Marriage not recorded", family.MarriageLabel);
        Assert.Equal("1 child", family.ChildrenLabel);
        Assert.Equal(childId, Assert.Single(family.Children).ChildId);
    }

    [Fact]
    public async Task SavePlaceAsync_RoundTripsThroughThePlacesPage()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var placeId = await archive.Repository.SavePlaceAsync(new Place
        {
            Name = "Ashford",
            Type = PlaceType.Town,
            Latitude = 53.0167,
            Longitude = -1.7167,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPlacesPageAsync(TestContext.Current.CancellationToken);

        var place = Assert.Single(page.Places);
        Assert.Equal(placeId, place.Id);
        Assert.Equal("Ashford", place.Name);
        Assert.Equal(PlaceType.Town, place.Type);
        Assert.Equal(53.0167, place.Latitude);
    }

    [Fact]
    public async Task AddMediaAsync_MakesThePathKnownToTheRepository()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var mediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Portrait",
            FilePath = "photos/portrait.jpg",
            Type = MediaType.Image,
        }, TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.MediaPathExistsAsync("photos/portrait.jpg", TestContext.Current.CancellationToken));
        Assert.False(await archive.Repository.MediaPathExistsAsync("photos/missing.jpg", TestContext.Current.CancellationToken));

        var library = await archive.Repository.GetLibraryAsync(TestContext.Current.CancellationToken);
        var media = Assert.Single(library.Media);
        Assert.Equal(mediaId, media.Id);
        Assert.Equal("Portrait", media.Title);
    }

    [Fact]
    public async Task AddAttachmentAsync_ReplacesThePrimaryThumbnail()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Ada",
            Surname = "Lovelace",
        }, TestContext.Current.CancellationToken);
        var firstMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "First portrait",
            FilePath = "photos/first.jpg",
            Type = MediaType.Image,
            Thumbnail = [1, 2, 3],
        }, TestContext.Current.CancellationToken);
        var secondMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Second portrait",
            FilePath = "photos/second.jpg",
            Type = MediaType.Image,
            Thumbnail = [4, 5, 6],
        }, TestContext.Current.CancellationToken);

        var firstResult = await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = firstMediaId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
            IsPrimary = true,
        }, TestContext.Current.CancellationToken);
        var secondResult = await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = secondMediaId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
            IsPrimary = true,
        }, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentAddResult.Added, firstResult);
        Assert.Equal(AttachmentAddResult.Added, secondResult);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);
        Assert.Equal([4, 5, 6], page.PrimaryThumbnails[personId]);
    }

    [Fact]
    public async Task GetPeoplePageAsync_ReturnsLinkedMediaWithCaptionAndDate()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Arthur",
            Surname = "Ashford",
        }, TestContext.Current.CancellationToken);
        var firstMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Wedding portrait",
            FilePath = "photos/wedding.jpg",
            Type = MediaType.Image,
            DateText = "12 Jun 1902",
            Thumbnail = [1, 2, 3],
            AddedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);
        var secondMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Birth certificate",
            FilePath = "photos/birth.png",
            Type = MediaType.Document,
            DateText = "14 Feb 1878",
            AddedUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = firstMediaId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
            Caption = "On their wedding day",
        }, TestContext.Current.CancellationToken);
        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = secondMediaId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);
        var media = page.MediaLinks[personId];

        Assert.Equal(2, media.Count);
        Assert.Equal(secondMediaId, media[0].MediaItemId);
        Assert.Equal("Birth certificate", media[0].DisplayLabel);
        Assert.Equal("14 Feb 1878", media[0].DateLabel);
        Assert.Equal(firstMediaId, media[1].MediaItemId);
        Assert.Equal("On their wedding day", media[1].DisplayLabel);
        Assert.Equal("12 Jun 1902", media[1].DateLabel);
        Assert.Equal([1, 2, 3], media[1].Thumbnail);
    }

    [Fact]
    public async Task GetFamiliesPageAsync_ReturnsLinkedMediaWithCaptionAndDate()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var familyId = await archive.Repository.SaveFamilyAsync(
            new Family(),
            Array.Empty<FamilyChildLink>(), TestContext.Current.CancellationToken);
        var firstMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Wedding portrait",
            FilePath = "photos/wedding.jpg",
            Type = MediaType.Image,
            DateText = "12 Jun 1902",
            Thumbnail = [1, 2, 3],
            AddedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);
        var secondMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Birth certificate",
            FilePath = "photos/birth.png",
            Type = MediaType.Document,
            DateText = "14 Feb 1878",
            AddedUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = firstMediaId,
            LinkType = MediaLinkType.Family,
            TargetId = familyId,
            Caption = "On their wedding day",
        }, TestContext.Current.CancellationToken);
        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = secondMediaId,
            LinkType = MediaLinkType.Family,
            TargetId = familyId,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken);
        var media = page.MediaLinks[familyId];

        Assert.Equal(2, media.Count);
        Assert.Equal(secondMediaId, media[0].MediaItemId);
        Assert.Equal("Birth certificate", media[0].DisplayLabel);
        Assert.Equal("14 Feb 1878", media[0].DateLabel);
        Assert.Equal(firstMediaId, media[1].MediaItemId);
        Assert.Equal("On their wedding day", media[1].DisplayLabel);
        Assert.Equal("12 Jun 1902", media[1].DateLabel);
        Assert.Equal([1, 2, 3], media[1].Thumbnail);
    }

    [Fact]
    public async Task GetPlacesPageAsync_ReturnsLinkedMediaForPlacesAndDetails()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var placeId = await archive.Repository.SavePlaceAsync(new Place
        {
            Name = "Ashford",
            Type = PlaceType.Town,
        }, TestContext.Current.CancellationToken);
        var detailId = await archive.Repository.SavePlaceAsync(new Place
        {
            Name = "St Mary's",
            Type = PlaceType.Parish,
            OwnerPlaceId = placeId,
        }, TestContext.Current.CancellationToken);
        var squareMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Village square",
            FilePath = "photos/square.jpg",
            Type = MediaType.Image,
            DateText = "1908",
            Thumbnail = [1, 2, 3],
            AddedUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);
        var registerMediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Church register",
            FilePath = "photos/register.png",
            Type = MediaType.Document,
            DateText = "1881",
            AddedUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = squareMediaId,
            LinkType = MediaLinkType.Place,
            TargetId = placeId,
            Caption = "The market before the war",
        }, TestContext.Current.CancellationToken);
        await archive.Repository.AddAttachmentAsync(new MediaAttachment
        {
            MediaItemId = registerMediaId,
            LinkType = MediaLinkType.Place,
            TargetId = detailId,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPlacesPageAsync(TestContext.Current.CancellationToken);

        var placeMedia = Assert.Single(page.MediaLinks[placeId]);
        Assert.Equal(squareMediaId, placeMedia.MediaItemId);
        Assert.Equal("The market before the war", placeMedia.DisplayLabel);
        Assert.Equal("1908", placeMedia.DateLabel);
        Assert.Equal([1, 2, 3], placeMedia.Thumbnail);

        var detailMedia = Assert.Single(page.MediaLinks[detailId]);
        Assert.Equal(registerMediaId, detailMedia.MediaItemId);
        Assert.Equal("Church register", detailMedia.DisplayLabel);
        Assert.Equal("1881", detailMedia.DateLabel);
    }

    [Theory]
    [InlineData(MediaLinkType.Person)]
    [InlineData(MediaLinkType.Family)]
    [InlineData(MediaLinkType.Place)]
    public async Task GetPageAsync_OrdersLinkedMediaByDateWithUndatedLast(MediaLinkType linkType)
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var ownerId = linkType switch
        {
            MediaLinkType.Person => await archive.Repository.SavePersonAsync(
                new Person { GivenName = "Arthur" }, TestContext.Current.CancellationToken),
            MediaLinkType.Family => await archive.Repository.SaveFamilyAsync(
                new Family(), Array.Empty<FamilyChildLink>(), TestContext.Current.CancellationToken),
            _ => await archive.Repository.SavePlaceAsync(
                new Place { Name = "Ashford" }, TestContext.Current.CancellationToken),
        };

        var laterId = await AddMediaAsync(archive, "Later", "12 Jun 1902", 1);
        var undatedId = await AddMediaAsync(archive, "Undated", null, 2);
        var earlierId = await AddMediaAsync(archive, "Earlier", "14 Feb 1878", 3);
        var vagueId = await AddMediaAsync(archive, "Vague", "circa 1900?", 4);

        foreach (var mediaId in new[] { laterId, undatedId, earlierId, vagueId })
        {
            await archive.Repository.AddAttachmentAsync(new MediaAttachment
            {
                MediaItemId = mediaId,
                LinkType = linkType,
                TargetId = ownerId,
            }, TestContext.Current.CancellationToken);
        }

        var links = linkType switch
        {
            MediaLinkType.Person => (await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken)).MediaLinks[ownerId],
            MediaLinkType.Family => (await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken)).MediaLinks[ownerId],
            _ => (await archive.Repository.GetPlacesPageAsync(TestContext.Current.CancellationToken)).MediaLinks[ownerId],
        };

        Assert.Equal([earlierId, laterId, vagueId, undatedId], links.Select(link => link.MediaItemId));
    }

    private static async Task<int> AddMediaAsync(
        TestArchive archive,
        string title,
        string? dateText,
        int addedDay)
    {
        return await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = title,
            FilePath = $"photos/{title}.jpg",
            Type = MediaType.Image,
            DateText = dateText,
            AddedUtc = new DateTime(2026, 1, addedDay, 0, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task GetPeoplePageAsync_ReturnsWebsiteLinksByPerson()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Arthur",
            Surname = "Ashford",
        }, TestContext.Current.CancellationToken);
        var siteId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Name = "Family site",
            Url = "https://example.com/family",
            PostDate = "1902",
        }, TestContext.Current.CancellationToken);
        var subPageId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Name = "Story page",
            Url = "https://example.com/family/story",
            OwnerSiteId = siteId,
        }, TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.AddWebsiteAttachmentAsync(new WebsiteAttachment
        {
            WebsiteId = siteId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
            Caption = "Main family page",
        }, TestContext.Current.CancellationToken));
        Assert.True(await archive.Repository.AddWebsiteAttachmentAsync(new WebsiteAttachment
        {
            WebsiteId = subPageId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
        }, TestContext.Current.CancellationToken));

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);
        var links = page.WebsiteLinks[personId];

        Assert.Equal(2, links.Count);
        Assert.Equal(siteId, links[0].WebsiteId);
        Assert.Equal("Family site", links[0].DisplayName);
        Assert.Equal("Main family page", links[0].CaptionLabel);
        Assert.Equal("1902", links[0].PostDateLabel);
        Assert.False(links[0].IsSubPage);
        Assert.Equal(subPageId, links[1].WebsiteId);
        Assert.Equal("Story page", links[1].DisplayName);
        Assert.Equal("No note", links[1].CaptionLabel);
        Assert.True(links[1].IsSubPage);
    }

    [Fact]
    public async Task GetFamiliesPageAsync_ReturnsWebsiteLinksByFamily()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var familyId = await archive.Repository.SaveFamilyAsync(
            new Family(),
            Array.Empty<FamilyChildLink>(), TestContext.Current.CancellationToken);
        var websiteId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Url = "https://example.com/wedding",
        }, TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.AddWebsiteAttachmentAsync(new WebsiteAttachment
        {
            WebsiteId = websiteId,
            LinkType = MediaLinkType.Family,
            TargetId = familyId,
            Caption = "Wedding announcement",
        }, TestContext.Current.CancellationToken));

        var page = await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken);
        var link = Assert.Single(page.WebsiteLinks[familyId]);

        Assert.Equal(websiteId, link.WebsiteId);
        Assert.Equal("https://example.com/wedding", link.DisplayName);
        Assert.Equal("Wedding announcement", link.CaptionLabel);
        Assert.Equal("Website", link.KindLabel);
    }

    [Fact]
    public async Task GetPlacesPageAsync_ReturnsWebsiteLinksForPlacesAndDetails()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var placeId = await archive.Repository.SavePlaceAsync(new Place
        {
            Name = "Ashford",
            Type = PlaceType.Town,
        }, TestContext.Current.CancellationToken);
        var detailId = await archive.Repository.SavePlaceAsync(new Place
        {
            Name = "St Mary's",
            Type = PlaceType.Parish,
            OwnerPlaceId = placeId,
        }, TestContext.Current.CancellationToken);
        var townWebsiteId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Name = "Town council",
            Url = "https://example.com/ashford",
        }, TestContext.Current.CancellationToken);
        var parishWebsiteId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Name = "Parish site",
            Url = "https://example.com/stmarys",
        }, TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.AddWebsiteAttachmentAsync(new WebsiteAttachment
        {
            WebsiteId = townWebsiteId,
            LinkType = MediaLinkType.Place,
            TargetId = placeId,
        }, TestContext.Current.CancellationToken));
        Assert.True(await archive.Repository.AddWebsiteAttachmentAsync(new WebsiteAttachment
        {
            WebsiteId = parishWebsiteId,
            LinkType = MediaLinkType.Place,
            TargetId = detailId,
        }, TestContext.Current.CancellationToken));

        var page = await archive.Repository.GetPlacesPageAsync(TestContext.Current.CancellationToken);

        Assert.Equal(townWebsiteId, Assert.Single(page.WebsiteLinks[placeId]).WebsiteId);
        Assert.Equal(parishWebsiteId, Assert.Single(page.WebsiteLinks[detailId]).WebsiteId);
    }

    [Fact]
    public async Task AddAttachmentAsync_ReportsDuplicateLinks()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var personId = await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Ada",
            Surname = "Lovelace",
        }, TestContext.Current.CancellationToken);
        var mediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Portrait",
            FilePath = "photos/portrait.jpg",
            Type = MediaType.Image,
        }, TestContext.Current.CancellationToken);
        var attachment = new MediaAttachment
        {
            MediaItemId = mediaId,
            LinkType = MediaLinkType.Person,
            TargetId = personId,
        };

        var firstResult = await archive.Repository.AddAttachmentAsync(attachment, TestContext.Current.CancellationToken);
        var secondResult = await archive.Repository.AddAttachmentAsync(attachment, TestContext.Current.CancellationToken);

        Assert.Equal(AttachmentAddResult.Added, firstResult);
        Assert.Equal(AttachmentAddResult.AlreadyLinked, secondResult);
    }

    [Fact]
    public async Task AddTagAsync_IgnoresTagNamesThatOnlyDifferByCase()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var mediaId = await archive.Repository.AddMediaAsync(new MediaItem
        {
            Title = "Portrait",
            FilePath = "photos/portrait.jpg",
            Type = MediaType.Image,
        }, TestContext.Current.CancellationToken);

        await archive.Repository.AddTagAsync(mediaId, "Portrait", TestContext.Current.CancellationToken);
        await archive.Repository.AddTagAsync(mediaId, "portrait", TestContext.Current.CancellationToken);

        var library = await archive.Repository.GetLibraryAsync(TestContext.Current.CancellationToken);
        var media = Assert.Single(library.Media);
        Assert.Single(media.Tags);
    }

    [Fact]
    public async Task AddWebsiteAsync_TracksWebsiteUrls()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var websiteId = await archive.Repository.AddWebsiteAsync(new Website
        {
            Url = "https://example.com/family",
            Name = "Family history",
        }, TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.WebsiteUrlExistsAsync(
            "https://example.com/family",
            cancellationToken: TestContext.Current.CancellationToken));
        Assert.True(await archive.Repository.WebsiteUrlExistsAsync(
            "https://example.com/family",
            exceptId: null,
            cancellationToken: TestContext.Current.CancellationToken));
        Assert.False(await archive.Repository.WebsiteUrlExistsAsync(
            "https://example.com/family",
            exceptId: websiteId,
            cancellationToken: TestContext.Current.CancellationToken));

        var library = await archive.Repository.GetLibraryAsync(TestContext.Current.CancellationToken);
        var website = Assert.Single(library.Websites);
        Assert.Equal(websiteId, website.Id);
        Assert.Equal("Family history", website.Name);
    }

    [Fact]
    public async Task SaveFactTypeAsync_RoundTripsThroughTheFactTypesPage()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var created = new DateTime(2025, 1, 2, 10, 30, 0, DateTimeKind.Utc);

        var factTypeId = await archive.Repository.SaveFactTypeAsync(new FactType
        {
            RecordType = FactRecordType.Person,
            Name = "Custom Birth",
            Abbreviation = "BORN",
            GedcomTag = "BIRT",
            UsesDate = true,
            UsesPlace = true,
            Sentence = "{0} was born on {1} in {2}.",
            CreatedUtc = created,
            UpdatedUtc = created,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);

        var factType = Assert.Single(page.FactTypes, candidate => candidate.Id == factTypeId);
        Assert.Equal(FactRecordType.Person, factType.RecordType);
        Assert.Equal("Custom Birth", factType.Name);
        Assert.Equal("BORN", factType.Abbreviation);
        Assert.Equal("BIRT", factType.GedcomTag);
        Assert.False(factType.UsesValue);
        Assert.True(factType.UsesDate);
        Assert.True(factType.UsesPlace);
        Assert.Equal("{0} was born on {1} in {2}.", factType.Sentence);
        Assert.False(factType.IsBuiltIn);
        Assert.Equal(created, factType.CreatedUtc);
    }

    [Fact]
    public async Task SaveFactTypeAsync_UpdatesTheExistingDefinition()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var created = new DateTime(2025, 1, 2, 10, 30, 0, DateTimeKind.Utc);
        var factTypeId = await archive.Repository.SaveFactTypeAsync(new FactType
        {
            Name = "Custom Birth",
            CreatedUtc = created,
            UpdatedUtc = created,
        }, TestContext.Current.CancellationToken);

        await archive.Repository.SaveFactTypeAsync(new FactType
        {
            Id = factTypeId,
            RecordType = FactRecordType.Family,
            Name = "Custom Marriage",
            Abbreviation = "MAR",
            GedcomTag = "MARR",
            UsesValue = true,
            UsesDate = true,
            UsesPlace = true,
            Sentence = "{0} married {1}.",
            UpdatedUtc = new DateTime(2025, 2, 3, 8, 0, 0, DateTimeKind.Utc),
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);

        var factType = Assert.Single(page.FactTypes, candidate => candidate.Id == factTypeId);
        Assert.Equal(FactRecordType.Family, factType.RecordType);
        Assert.Equal("Custom Marriage", factType.Name);
        Assert.Equal("MARR", factType.GedcomTag);
        Assert.Equal("Value · Date · Place", factType.FieldsLabel);
        Assert.Equal(created, factType.CreatedUtc);
    }

    [Fact]
    public async Task DeleteFactTypeAsync_RemovesTheDefinition()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var factTypeId = await archive.Repository.SaveFactTypeAsync(
            new FactType { Name = "Custom Burial" }, TestContext.Current.CancellationToken);

        await archive.Repository.DeleteFactTypeAsync(factTypeId, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        Assert.DoesNotContain(page.FactTypes, factType => factType.Id == factTypeId);
    }

    [Fact]
    public async Task SaveEventAsync_RoundTripsPersonEvent()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);
        var placeId = await archive.Repository.SavePlaceAsync(new Place { Name = "London" }, TestContext.Current.CancellationToken);
        var detailId = await archive.Repository.SavePlaceAsync(new Place { Name = "St Mary's", OwnerPlaceId = placeId }, TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var birth = factTypes.FactTypes.First(factType => factType.Name == "Birth" && factType.RecordType == FactRecordType.Person);
        var created = new DateTime(2025, 1, 2, 10, 30, 0, DateTimeKind.Utc);

        var eventId = await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = birth.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
            PlaceId = placeId,
            PlaceDetailId = detailId,
            Date = "10 Dec 1815",
            IsPrimary = true,
            IsPrivate = true,
            Description = "Home birth",
            Sentence = "should be overwritten",
            CreatedUtc = created,
            ModifiedUtc = created,
        }, TestContext.Current.CancellationToken);

        var events = await archive.Repository.GetEventsAsync(FactRecordType.Person, personId, TestContext.Current.CancellationToken);

        var entry = Assert.Single(events);
        Assert.Equal(eventId, entry.Id);
        Assert.Equal(birth.Id, entry.EventTypeId);
        Assert.Equal(FactRecordType.Person, entry.OwnerType);
        Assert.Equal(personId, entry.OwnerId);
        Assert.Equal(placeId, entry.PlaceId);
        Assert.Equal(detailId, entry.PlaceDetailId);
        Assert.Equal("10 Dec 1815", entry.Date);
        Assert.True(entry.IsPrimary);
        Assert.True(entry.IsPrivate);
        Assert.Equal("Home birth", entry.Description);
        Assert.Equal(birth.Sentence, entry.Sentence);
        Assert.Equal(created, entry.CreatedUtc);
        Assert.Equal(created, entry.ModifiedUtc);
    }

    [Fact]
    public async Task GetPeoplePageAsync_UsesVitalEventsForBirthAndDeathFields()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var birthPlaceId = await archive.Repository.SavePlaceAsync(
            new Place { Name = "London" }, TestContext.Current.CancellationToken);
        var deathPlaceId = await archive.Repository.SavePlaceAsync(
            new Place { Name = "Paris" }, TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(
            new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);

        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var birth = factTypes.FactTypes.First(factType => factType.Name == "Birth");
        var death = factTypes.FactTypes.First(factType => factType.Name == "Death");
        await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = birth.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
            Date = "10 Dec 1815",
            PlaceId = birthPlaceId,
        }, TestContext.Current.CancellationToken);
        await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = death.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
            Date = "27 Nov 1852",
            PlaceId = deathPlaceId,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);

        var person = Assert.Single(page.People);
        Assert.Equal("10 Dec 1815", person.BirthDate);
        Assert.Equal("London", person.BirthPlace?.Name);
        Assert.Equal("27 Nov 1852", person.DeathDate);
        Assert.Equal("Paris", person.DeathPlace?.Name);
        Assert.Equal("10 Dec 1815 – 27 Nov 1852", person.Lifespan);
    }

    [Fact]
    public async Task GetFamiliesPageAsync_UsesMarriageEventsForMarriageLabel()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var placeId = await archive.Repository.SavePlaceAsync(
            new Place { Name = "Ashford" }, TestContext.Current.CancellationToken);
        var familyId = await archive.Repository.SaveFamilyAsync(
            new Family(), Array.Empty<FamilyChildLink>(), TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var marriage = MarriageFactTypes.FindMarriage(factTypes.FactTypes)!;
        await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = marriage.Id,
            OwnerType = FactRecordType.Family,
            OwnerId = familyId,
            Date = "4 Oct 1902",
            PlaceId = placeId,
        }, TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken);

        var family = Assert.Single(page.Families);
        Assert.Equal("Married 4 Oct 1902 · Ashford", family.MarriageLabel);
        var link = Assert.Single(page.EventLinks[familyId]);
        Assert.Equal("Marriage", link.EventTypeName);
    }

    [Fact]
    public async Task SaveEventAsync_RejectsMismatchedOwnerType()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var marriage = factTypes.FactTypes.First(factType => factType.Name == "Marriage" && factType.RecordType == FactRecordType.Family);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            archive.Repository.SaveEventAsync(new GenealogyEvent
            {
                EventTypeId = marriage.Id,
                OwnerType = FactRecordType.Person,
                OwnerId = personId,
            }, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SaveEventAsync_RejectsPlaceDetailFromAnotherPlace()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);
        var placeId = await archive.Repository.SavePlaceAsync(new Place { Name = "London" }, TestContext.Current.CancellationToken);
        var otherPlaceId = await archive.Repository.SavePlaceAsync(new Place { Name = "York" }, TestContext.Current.CancellationToken);
        var otherDetailId = await archive.Repository.SavePlaceAsync(new Place { Name = "Minster", OwnerPlaceId = otherPlaceId }, TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var birth = factTypes.FactTypes.First(factType => factType.Name == "Birth");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            archive.Repository.SaveEventAsync(new GenealogyEvent
            {
                EventTypeId = birth.Id,
                OwnerType = FactRecordType.Person,
                OwnerId = personId,
                PlaceId = placeId,
                PlaceDetailId = otherDetailId,
            }, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DeletePersonAsync_RemovesOwnedEvents()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var personId = await archive.Repository.SavePersonAsync(new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var birth = factTypes.FactTypes.First(factType => factType.Name == "Birth");

        await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = birth.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
        }, TestContext.Current.CancellationToken);

        await archive.Repository.DeletePersonAsync(personId, TestContext.Current.CancellationToken);

        var events = await archive.Repository.GetEventsAsync(FactRecordType.Person, personId, TestContext.Current.CancellationToken);
        Assert.Empty(events);
    }

    [Fact]
    public async Task DeleteFactTypeAsync_RejectsBuiltInDefinitions()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var builtIn = page.FactTypes.First(factType => factType.Name == "Birth");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            archive.Repository.DeleteFactTypeAsync(builtIn.Id, TestContext.Current.CancellationToken));

        var updatedPage = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        Assert.Contains(updatedPage.FactTypes, factType => factType.Id == builtIn.Id);
    }

    [Fact]
    public async Task SaveFactTypeAsync_UpdatesBuiltInDefinitionsButKeepsTheBuiltInFlag()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var builtIn = page.FactTypes.First(factType => factType.Name == "Birth");
        var createdUtc = builtIn.CreatedUtc;
        builtIn.Abbreviation = "NBORN";
        builtIn.Sentence = "[person] was newly born.";
        builtIn.IsBuiltIn = false;

        await archive.Repository.SaveFactTypeAsync(builtIn, TestContext.Current.CancellationToken);

        var updatedPage = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var updated = Assert.Single(updatedPage.FactTypes, factType => factType.Id == builtIn.Id);
        Assert.True(updated.IsBuiltIn);
        Assert.Equal("NBORN", updated.Abbreviation);
        Assert.Equal("[person] was newly born.", updated.Sentence);
        Assert.Equal(createdUtc, updated.CreatedUtc);
    }

    [Fact]
    public async Task FactTypeNameExistsAsync_MatchesTheRecordTypeAndIgnoresTheEditedId()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var factTypeId = await archive.Repository.SaveFactTypeAsync(
            new FactType { RecordType = FactRecordType.Person, Name = "Custom Unique" },
            TestContext.Current.CancellationToken);

        Assert.True(await archive.Repository.FactTypeNameExistsAsync(
            FactRecordType.Person, "Custom Unique", cancellationToken: TestContext.Current.CancellationToken));
        Assert.False(await archive.Repository.FactTypeNameExistsAsync(
            FactRecordType.Family, "Custom Unique", cancellationToken: TestContext.Current.CancellationToken));
        Assert.False(await archive.Repository.FactTypeNameExistsAsync(
            FactRecordType.Person, "Custom Unique", exceptId: factTypeId, TestContext.Current.CancellationToken));
    }
}
