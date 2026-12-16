using GeneStories.Application.Models;

namespace GeneStories.Application.Tests;

public class LinkedWebsiteTests
{
    [Fact]
    public void DisplayName_UsesTheWebsiteNameWhenPresent()
    {
        var link = CreateLink(name: "  Family history  ");

        Assert.Equal("Family history", link.DisplayName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void DisplayName_FallsBackToTheUrlWithoutAName(string? name)
    {
        var link = CreateLink(name: name);

        Assert.Equal("https://example.com/family", link.DisplayName);
    }

    [Fact]
    public void CaptionLabel_TrimsTheAttachmentCaption()
    {
        var link = CreateLink(caption: "  Family page  ");

        Assert.True(link.HasCaption);
        Assert.Equal("Family page", link.CaptionLabel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void CaptionLabel_UsesEmptyStateWithoutACaption(string? caption)
    {
        var link = CreateLink(caption: caption);

        Assert.False(link.HasCaption);
        Assert.Equal("No note", link.CaptionLabel);
    }

    [Fact]
    public void KindAndDate_DescribeTheLinkedWebsite()
    {
        var link = CreateLink(postDate: "  1902  ", isSubPage: true);

        Assert.True(link.IsSubPage);
        Assert.Equal("Subpage", link.KindLabel);
        Assert.True(link.HasPostDate);
        Assert.Equal("1902", link.PostDateLabel);
    }

    [Fact]
    public void KindAndDate_UseEmptyStateForAMainWebsite()
    {
        var link = CreateLink(postDate: "  ");

        Assert.False(link.IsSubPage);
        Assert.Equal("Website", link.KindLabel);
        Assert.False(link.HasPostDate);
        Assert.Equal(string.Empty, link.PostDateLabel);
    }

    private static LinkedWebsite CreateLink(
        string? name = "Family history",
        string? caption = null,
        string? postDate = null,
        bool isSubPage = false)
        => new(
            WebsiteId: 7,
            Name: name ?? string.Empty,
            Url: "https://example.com/family",
            Caption: caption,
            PostDate: postDate,
            IsSubPage: isSubPage);
}
