using GeneStories.Application.Models;

namespace GeneStories.Application.Tests;

public class PersonMediaLinkTests
{
    [Fact]
    public void DisplayLabel_UsesTheAttachmentCaptionWhenPresent()
    {
        var link = new PersonMediaLink(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: "On their wedding day",
            DateText: null,
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: null);

        Assert.Equal("On their wedding day", link.DisplayLabel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DisplayLabel_FallsBackToTheMediaTitleWithoutACaption(string? caption)
    {
        var link = new PersonMediaLink(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: caption,
            DateText: null,
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: null);

        Assert.Equal("Wedding portrait", link.DisplayLabel);
    }

    [Fact]
    public void DateLabel_TrimsTheMediaDate()
    {
        var link = new PersonMediaLink(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: null,
            DateText: "  12 Jun 1902  ",
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: null);

        Assert.Equal("12 Jun 1902", link.DateLabel);
        Assert.True(link.HasDateText);
    }

    [Fact]
    public void HasDateText_IsFalseWithoutADate()
    {
        var link = new PersonMediaLink(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: null,
            DateText: "  ",
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: null);

        Assert.Equal(string.Empty, link.DateLabel);
        Assert.False(link.HasDateText);
    }

    [Fact]
    public void HasThumbnail_RequiresBytes()
    {
        var link = new PersonMediaLink(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: null,
            DateText: null,
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: []);

        Assert.False(link.HasThumbnail);
    }
}
