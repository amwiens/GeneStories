using GeneStories.Domain;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class FamilyEditorViewModelTests
{
    private static readonly FactType MarriageType = new()
    {
        Id = 40,
        RecordType = FactRecordType.Family,
        Name = "Marriage",
        GedcomTag = "MARR",
        IsBuiltIn = true,
        Sentence = "Married.",
    };

    [Fact]
    public void BuildMarriageEvent_CreatesPrimaryEventForNewFamily()
    {
        var place = new Place { Id = 7, Name = "Ashford" };
        var timestamp = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var editor = new FamilyEditorViewModel(null, [], [place], [MarriageType])
        {
            MarriageDate = " 4 Oct 1902 ",
            SelectedMarriagePlace = new PlaceOption(place, place.Name),
        };

        var entry = editor.BuildMarriageEvent(familyId: 42, timestamp);

        Assert.NotNull(entry);
        Assert.Equal(MarriageType.Id, entry.EventTypeId);
        Assert.Equal(FactRecordType.Family, entry.OwnerType);
        Assert.Equal(42, entry.OwnerId);
        Assert.Equal("4 Oct 1902", entry.Date);
        Assert.Equal(7, entry.PlaceId);
        Assert.Null(entry.PlaceDetailId);
        Assert.True(entry.IsPrimary);
        Assert.False(entry.IsPrivate);
        Assert.Equal("Married.", entry.Sentence);
        Assert.Equal(timestamp, entry.CreatedUtc);
        Assert.Equal(timestamp, entry.ModifiedUtc);
    }

    [Fact]
    public void BuildMarriageEvent_SkipsWhenDateAndPlaceAreBlank_OrWhenEditing()
    {
        var editor = new FamilyEditorViewModel(null, [], [], [MarriageType]);
        Assert.Null(editor.BuildMarriageEvent(42, DateTime.UtcNow));

        editor.MarriageDate = "  ";
        Assert.Null(editor.BuildMarriageEvent(42, DateTime.UtcNow));

        var existing = new FamilyEditorViewModel(new Family { Id = 5 }, [], [], [MarriageType])
        {
            MarriageDate = "4 Oct 1902",
        };
        Assert.False(existing.ShowMarriageFields);
        Assert.Null(existing.BuildMarriageEvent(5, DateTime.UtcNow));
    }

    [Fact]
    public async Task AddPlaceCommand_AddsCreatedPlaceToOptionsAndSelectsIt()
    {
        var created = new Place { Id = 99, Name = "Winchester" };
        var editor = new FamilyEditorViewModel(
            null,
            [],
            [new Place { Id = 1, Name = "Ashford" }],
            [MarriageType],
            createPlaceAsync: () => Task.FromResult<Place?>(created));

        Assert.True(editor.CanAddPlace);
        await editor.AddPlaceCommand.ExecuteAsync(null);

        Assert.Contains(editor.PlaceOptions, option => option.Value?.Id == created.Id && option.Label == created.Name);
        Assert.Same(created, editor.SelectedMarriagePlace.Value);

        var entry = editor.BuildMarriageEvent(42, DateTime.UtcNow);
        Assert.NotNull(entry);
        Assert.Equal(99, entry.PlaceId);
    }

    [Fact]
    public void PlaceOptions_ExcludePlaceDetails()
    {
        var editor = new FamilyEditorViewModel(
            null,
            [],
            [new Place { Id = 1, Name = "Ashford" }, new Place { Id = 2, Name = "St Mary's", OwnerPlaceId = 1 }],
            [MarriageType]);

        Assert.Equal(2, editor.PlaceOptions.Count);
        Assert.Equal("Ashford", editor.PlaceOptions[1].Label);
    }
}
