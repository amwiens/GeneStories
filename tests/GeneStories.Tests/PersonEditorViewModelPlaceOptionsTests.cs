using GeneStories.Domain;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class PersonEditorViewModelPlaceOptionsTests
{
    [Fact]
    public void PlaceOptions_ExcludePlaceDetails()
    {
        var topLevel = new Place { Id = 1, Name = "London" };
        var detail = new Place { Id = 2, Name = "St Mary", OwnerPlaceId = topLevel.Id };

        var editor = new PersonEditorViewModel(null, [topLevel, detail], Array.Empty<FactType>());

        Assert.Contains(editor.PlaceOptions, option => option.Value?.Id == topLevel.Id);
        Assert.DoesNotContain(editor.PlaceOptions, option => option.Value?.Id == detail.Id);
    }
}
