using System.Globalization;
using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class PlaceTests
{
    [Fact]
    public void DisplayLocation_PrefersOwnerPlace()
    {
        var place = new Place
        {
            Name = "Ashford",
            Type = PlaceType.Town,
            OwnerPlace = new Place { Name = "Derbyshire" },
        };

        Assert.Equal("Derbyshire", place.DisplayLocation);
    }

    [Fact]
    public void DisplayLocation_FallsBackToType()
    {
        var place = new Place
        {
            Name = "Ashford",
            Type = PlaceType.Town,
        };

        Assert.Equal("Town", place.DisplayLocation);
    }

    [Fact]
    public void CoordinatesLabel_DescribesSignedCoordinates()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var place = new Place { Latitude = 53.0167, Longitude = -1.7167 };

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            Assert.True(place.HasCoordinates);
            Assert.Equal("53.0167° N  ·  1.7167° W", place.CoordinatesLabel);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void CoordinatesLabel_ReportsMissingCoordinates()
    {
        var place = new Place();

        Assert.False(place.HasCoordinates);
        Assert.Equal("No coordinates", place.CoordinatesLabel);
    }

    [Fact]
    public void Initial_UsesFirstCharacterOrFallback()
    {
        Assert.Equal("A", new Place { Name = "ashford" }.Initial);
        Assert.Equal("?", new Place { Name = " " }.Initial);
    }
}
