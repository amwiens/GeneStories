using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class PlaceDetailViewModelTests
{
    [Fact]
    public void Show_PopulatesLinkedMediaWithSummary()
    {
        var owner = new Place { Id = 42, Name = "Ashford" };
        var place = new Place { Id = 43, Name = "St Mary's", OwnerPlaceId = owner.Id };
        var media = new LinkedMediaItem(
            MediaItemId: 11,
            Title: "Church register",
            Caption: "Baptism record",
            DateText: "1881",
            TypeLabel: "Document",
            FileName: "register.jpg",
            Thumbnail: [1, 2, 3]);
        var viewModel = CreateViewModel(
            id => id == place.Id ? new[] { media } : Array.Empty<LinkedMediaItem>());

        viewModel.Show(place, owner);

        Assert.Same(media, Assert.Single(viewModel.PlaceMedia));
        Assert.True(viewModel.HasPlaceMedia);
        Assert.Equal("1 item", viewModel.PlaceMediaSummary);
    }

    [Fact]
    public void Show_UsesEmptyStateWithoutLinkedMedia()
    {
        var owner = new Place { Id = 42, Name = "Ashford" };
        var place = new Place { Id = 43, Name = "St Mary's", OwnerPlaceId = owner.Id };
        var viewModel = CreateViewModel(_ => Array.Empty<LinkedMediaItem>());

        viewModel.Show(place, owner);

        Assert.Empty(viewModel.PlaceMedia);
        Assert.False(viewModel.HasPlaceMedia);
        Assert.Equal("No linked media", viewModel.PlaceMediaSummary);
    }

    [Fact]
    public void Show_PopulatesWebsiteLinksWithSummary()
    {
        var owner = new Place { Id = 42, Name = "Ashford" };
        var place = new Place { Id = 43, Name = "St Mary's", OwnerPlaceId = owner.Id };
        var website = new LinkedWebsite(7, "Parish site", "https://example.com/parish", "Baptisms", "1881", true);
        var viewModel = CreateViewModel(
            _ => Array.Empty<LinkedMediaItem>(),
            id => id == place.Id ? new[] { website } : Array.Empty<LinkedWebsite>());

        viewModel.Show(place, owner);

        var link = Assert.Single(viewModel.WebsiteLinks);
        Assert.Same(website, link.Website);
        Assert.Equal("Parish site", link.DisplayName);
        Assert.Equal("Baptisms", link.CaptionLabel);
        Assert.True(viewModel.HasWebsiteLinks);
        Assert.Equal("1 website", viewModel.WebsiteLinkSummary);
    }

    [Fact]
    public void Show_UsesEmptyStateWithoutWebsiteLinks()
    {
        var owner = new Place { Id = 42, Name = "Ashford" };
        var place = new Place { Id = 43, Name = "St Mary's", OwnerPlaceId = owner.Id };
        var viewModel = CreateViewModel(_ => Array.Empty<LinkedMediaItem>());

        viewModel.Show(place, owner);

        Assert.Empty(viewModel.WebsiteLinks);
        Assert.False(viewModel.HasWebsiteLinks);
        Assert.Equal("No websites", viewModel.WebsiteLinkSummary);
    }

    [Fact]
    public async Task OpenWebsiteLinkCommand_OpensTheLinkUrl()
    {
        var owner = new Place { Id = 42, Name = "Ashford" };
        var place = new Place { Id = 43, Name = "St Mary's", OwnerPlaceId = owner.Id };
        var website = new LinkedWebsite(7, "Parish site", "https://example.com/parish", null, null, false);
        var launcher = new RecordingUrlLauncher();
        var viewModel = CreateViewModel(
            _ => Array.Empty<LinkedMediaItem>(),
            _ => new[] { website },
            launcher);

        viewModel.Show(place, owner);
        await viewModel.WebsiteLinks[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal("https://example.com/parish", Assert.Single(launcher.Urls));
    }

    private static PlaceDetailViewModel CreateViewModel(
        Func<int, IReadOnlyList<LinkedMediaItem>> getPlaceMedia,
        Func<int, IReadOnlyList<LinkedWebsite>>? getPlaceWebsites = null,
        IUrlLauncher? urlLauncher = null)
        => new(
            () => { },
            _ => Task.FromResult<Place?>(null),
            _ => Task.FromResult(false),
            getPlaceMedia,
            getPlaceWebsites ?? (_ => Array.Empty<LinkedWebsite>()),
            urlLauncher ?? new RecordingUrlLauncher(),
            new DialogService());

    private sealed class RecordingUrlLauncher : IUrlLauncher
    {
        public List<string> Urls { get; } = new();

        public Task OpenAsync(string url)
        {
            Urls.Add(url);
            return Task.CompletedTask;
        }
    }
}
