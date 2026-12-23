using GeneStories.Domain;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class PersonEditorViewModelTests
{
    [Fact]
    public void BuildVitalEvents_ReturnsOnlyFactsWithAValue_ForNewPerson()
    {
        var place = new Place { Id = 7, Name = "London" };
        var factTypes = new[]
        {
            new FactType { Id = 1, RecordType = FactRecordType.Person, Name = "Birth", GedcomTag = "BIRT", IsBuiltIn = true, Sentence = "Born." },
            new FactType { Id = 2, RecordType = FactRecordType.Person, Name = "Death", GedcomTag = "DEAT", IsBuiltIn = true, Sentence = "Died." },
            new FactType { Id = 4, RecordType = FactRecordType.Person, Name = "Burial", GedcomTag = "BURI", IsBuiltIn = true, Sentence = "Buried." },
        };
        var editor = new PersonEditorViewModel(null, [place], factTypes)
        {
            BirthDate = "10 Dec 1815",
            SelectedBirthPlace = new PlaceOption(place, place.Name),
            DeathDate = " ",
            BurialDate = string.Empty,
            SelectedBurialPlace = PlaceOption.None,
        };

        var events = editor.BuildVitalEvents(personId: 42, new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc));

        var birth = Assert.Single(events);
        Assert.Equal(1, birth.EventTypeId);
        Assert.Equal(FactRecordType.Person, birth.OwnerType);
        Assert.Equal(42, birth.OwnerId);
        Assert.Equal("10 Dec 1815", birth.Date);
        Assert.Equal(7, birth.PlaceId);
        Assert.Null(birth.PlaceDetailId);
        Assert.True(birth.IsPrimary);
        Assert.False(birth.IsPrivate);
        Assert.Equal("Born.", birth.Sentence);
        Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), birth.CreatedUtc);
        Assert.Equal(birth.CreatedUtc, birth.ModifiedUtc);
    }

    [Fact]
    public void BuildVitalEvents_IgnoresValuesWhenEditingExistingPerson()
    {
        var place = new Place { Id = 7, Name = "London" };
        var factTypes = new[]
        {
            new FactType { Id = 1, RecordType = FactRecordType.Person, Name = "Birth", GedcomTag = "BIRT", IsBuiltIn = true },
            new FactType { Id = 2, RecordType = FactRecordType.Person, Name = "Death", GedcomTag = "DEAT", IsBuiltIn = true },
            new FactType { Id = 4, RecordType = FactRecordType.Person, Name = "Burial", GedcomTag = "BURI", IsBuiltIn = true },
        };
        var editor = new PersonEditorViewModel(new Person { Id = 5, GivenName = "Ada" }, [place], factTypes)
        {
            BirthDate = "10 Dec 1815",
            SelectedBirthPlace = new PlaceOption(place, place.Name),
        };

        var events = editor.BuildVitalEvents(personId: 5, DateTime.UtcNow);

        Assert.Empty(events);
        Assert.False(editor.ShowLifeAndPlaces);
    }

    [Fact]
    public void BuildVitalEvents_CreatesPlaceOnlyEventWhenDateIsBlank()
    {
        var place = new Place { Id = 9, Name = "Paris" };
        var factTypes = new[]
        {
            new FactType { Id = 4, RecordType = FactRecordType.Person, Name = "Burial", GedcomTag = "BURI", IsBuiltIn = true, Sentence = "Buried." },
        };
        var editor = new PersonEditorViewModel(null, [place], factTypes)
        {
            SelectedBurialPlace = new PlaceOption(place, place.Name),
        };

        var events = editor.BuildVitalEvents(personId: 3, DateTime.UtcNow);

        var burial = Assert.Single(events);
        Assert.Equal(4, burial.EventTypeId);
        Assert.Null(burial.Date);
        Assert.Equal(9, burial.PlaceId);
    }
}
