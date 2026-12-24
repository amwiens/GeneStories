using GeneStories.Application.Models;

namespace GeneStories.Application.Tests;

public class LinkedMediaItemTests
{
    [Fact]
    public void DisplayLabel_UsesTheAttachmentCaptionWhenPresent()
    {
        var link = new LinkedMediaItem(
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
        var link = new LinkedMediaItem(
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
        var link = new LinkedMediaItem(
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
        var link = new LinkedMediaItem(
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
        var link = new LinkedMediaItem(
            MediaItemId: 1,
            Title: "Wedding portrait",
            Caption: null,
            DateText: null,
            TypeLabel: "Photograph",
            FileName: "wedding.jpg",
            Thumbnail: []);

        Assert.False(link.HasThumbnail);
    }

    [Fact]
    public void DateSort_PutsParseableDatesFirstUnparseableNextAndUndatedLast()
    {
        Assert.Equal(2, LinkedMediaItem.DateSortBucket(null));
        Assert.Equal(2, LinkedMediaItem.DateSortBucket("   "));
        Assert.Equal(1, LinkedMediaItem.DateSortBucket("circa 1900?"));
        Assert.Equal(0, LinkedMediaItem.DateSortBucket("12 Jun 1902"));

        var earlier = LinkedMediaItem.DateSortValue("14 Feb 1878");
        var later = LinkedMediaItem.DateSortValue("12 Jun 1902");

        Assert.True(earlier < later);
        Assert.Equal(DateTime.MaxValue, LinkedMediaItem.DateSortValue(null));
        Assert.Equal(DateTime.MaxValue, LinkedMediaItem.DateSortValue("circa 1900?"));
    }
}
