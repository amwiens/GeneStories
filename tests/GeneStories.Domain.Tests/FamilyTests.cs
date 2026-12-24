using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class FamilyTests
{
    [Fact]
    public void DisplayName_JoinsPartnerNames()
    {
        var family = new Family
        {
            Partner1 = new Person { GivenName = "Arthur", Surname = "Ashford" },
            Partner2 = new Person { GivenName = "Eleanor", Surname = "Whitmore" },
        };

        Assert.Equal("Arthur Ashford  &  Eleanor Whitmore", family.DisplayName);
    }

    [Fact]
    public void DisplayName_UsesPlaceholderForUnknownPartner()
    {
        var family = new Family
        {
            Partner1 = new Person { GivenName = "Arthur", Surname = "Ashford" },
        };

        Assert.Equal("Arthur Ashford  &  Unknown partner", family.DisplayName);
    }

    [Theory]
    [InlineData(0, "No children recorded")]
    [InlineData(1, "1 child")]
    [InlineData(3, "3 children")]
    public void ChildrenLabel_CountsLinks(int count, string expected)
    {
        var family = new Family();
        for (var index = 0; index < count; index++)
            family.Children.Add(new FamilyChild());

        Assert.Equal(expected, family.ChildrenLabel);
    }

    [Fact]
    public void MarriageLabel_DefaultsToNotRecorded()
    {
        Assert.Equal("Marriage not recorded", new Family().MarriageLabel);
    }

    [Theory]
    [InlineData(null, null, "Marriage not recorded")]
    [InlineData("  ", "  ", "Marriage not recorded")]
    [InlineData("1902", null, "Married 1902")]
    [InlineData(null, "Manchester", "Married in Manchester")]
    [InlineData("1902", "Manchester", "Married 1902 · Manchester")]
    public void FormatMarriageLabel_DescribesAvailableDetails(
        string? marriageDate,
        string? placeName,
        string expected)
    {
        Assert.Equal(expected, Family.FormatMarriageLabel(marriageDate, placeName));
    }

    [Fact]
    public void Initials_CombinesPartnerInitials()
    {
        var family = new Family
        {
            Partner1 = new Person { GivenName = "Arthur", Surname = "Ashford" },
            Partner2 = new Person { GivenName = "Eleanor", Surname = "Whitmore" },
        };

        Assert.Equal("AAEW", family.Initials);
    }

    [Fact]
    public void HasPrimaryMediaThumbnail_RequiresBytes()
    {
        var family = new Family();

        Assert.False(family.HasPrimaryMediaThumbnail);

        family.PrimaryMediaThumbnail = [1];

        Assert.True(family.HasPrimaryMediaThumbnail);
    }
}
