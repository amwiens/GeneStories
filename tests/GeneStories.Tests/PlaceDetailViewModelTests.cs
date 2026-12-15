using GeneStories.Application.Models;
using GeneStories.Domain;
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
        var viewModel = CreateViewModel(id => id == place.Id ? new[] { media } : Array.Empty<LinkedMediaItem>());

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

    private static PlaceDetailViewModel CreateViewModel(Func<int, IReadOnlyList<LinkedMediaItem>> getPlaceMedia)
        => new(
            () => { },
            _ => Task.FromResult<Place?>(null),
            _ => Task.FromResult(false),
            getPlaceMedia);
}
