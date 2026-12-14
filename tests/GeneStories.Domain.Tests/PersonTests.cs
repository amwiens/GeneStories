using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class PersonTests
{
    [Fact]
    public void FullName_TrimsAndCombinesNames()
    {
        var person = new Person
        {
            GivenName = "  Ada ",
            Surname = " Lovelace  ",
        };

        Assert.Equal("Ada Lovelace", person.FullName);
    }

    [Fact]
    public void FullName_ReturnsFallback_WhenNamesAreMissing()
    {
        var person = new Person
        {
            GivenName = " ",
            Surname = string.Empty,
        };

        Assert.Equal("Unnamed person", person.FullName);
    }

    [Theory]
    [InlineData("Ada", "Lovelace", "AL")]
    [InlineData("Ada", "", "A")]
    [InlineData("", "Lovelace", "?L")]
    [InlineData("", "", "?")]
    public void Initials_UsesAvailableNames(string givenName, string surname, string expected)
    {
        var person = new Person
        {
            GivenName = givenName,
            Surname = surname,
        };

        Assert.Equal(expected, person.Initials);
    }

    [Theory]
    [InlineData("1815", "1852", "1815 – 1852")]
    [InlineData("1815", null, "b. 1815")]
    [InlineData(null, "1852", "d. 1852")]
    [InlineData(null, null, "Dates unknown")]
    public void Lifespan_DescribesKnownDates(string? birthDate, string? deathDate, string expected)
    {
        var person = new Person
        {
            BirthDate = birthDate,
            DeathDate = deathDate,
        };

        Assert.Equal(expected, person.Lifespan);
    }

    [Fact]
    public void SummaryLine_PrefersBirthPlaceOverLifespan()
    {
        var person = new Person
        {
            BirthDate = "1815",
            BirthPlace = new Place { Name = "London" },
        };

        Assert.Equal("Born in London", person.SummaryLine);
    }

    [Fact]
    public void SummaryLine_FallsBackToLifespan()
    {
        var person = new Person { BirthDate = "1815" };

        Assert.Equal("b. 1815", person.SummaryLine);
    }

    [Theory]
    [InlineData(Sex.Unknown, "Unknown")]
    [InlineData(Sex.Female, "Female")]
    [InlineData(Sex.Male, "Male")]
    [InlineData(Sex.NonBinary, "Non-binary")]
    [InlineData(Sex.Other, "Other")]
    public void SexLabel_DescribesEachValue(Sex sex, string expected)
    {
        var person = new Person { Sex = sex };

        Assert.Equal(expected, person.SexLabel);
    }

    [Fact]
    public void IsLiving_IsTrueUntilADeathDateIsRecorded()
    {
        var person = new Person();

        Assert.True(person.IsLiving);

        person.DeathDate = "1852";

        Assert.False(person.IsLiving);
    }

    [Fact]
    public void HasPrimaryMediaThumbnail_RequiresBytes()
    {
        var person = new Person();

        Assert.False(person.HasPrimaryMediaThumbnail);

        person.PrimaryMediaThumbnail = [];

        Assert.False(person.HasPrimaryMediaThumbnail);

        person.PrimaryMediaThumbnail = [1, 2, 3];

        Assert.True(person.HasPrimaryMediaThumbnail);
    }
}
