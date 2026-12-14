using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.Application.Tests;

public class SettingsTests
{
    [Fact]
    public void AppSettings_StartsWithDarkThemeAndNoRecentArchives()
    {
        var settings = new AppSettings();

        Assert.Equal("Dark", settings.Theme);
        Assert.Empty(settings.RecentArchives);
    }

    [Fact]
    public void RecentArchive_StoresTheArchiveDetails()
    {
        var opened = new DateTime(2026, 12, 13, 9, 30, 0, DateTimeKind.Utc);
        var recent = new RecentArchive
        {
            Path = @"C:\Archives\family.db",
            Name = "Family",
            LastOpenedUtc = opened,
        };

        Assert.Equal(@"C:\Archives\family.db", recent.Path);
        Assert.Equal("Family", recent.Name);
        Assert.Equal(opened, recent.LastOpenedUtc);
    }

    [Fact]
    public void FamilyChildLink_ComparesByValue()
    {
        var first = new FamilyChildLink(ChildId: 7, Relationship: ChildRelationship.Adopted);
        var second = new FamilyChildLink(ChildId: 7, Relationship: ChildRelationship.Adopted);

        Assert.Equal(first, second);
    }

    [Fact]
    public void ArchiveStats_ExposesAllCounts()
    {
        var stats = new ArchiveStats(People: 10, Families: 4, Places: 3, Media: 8, Children: 6, Photos: 5);

        Assert.Equal(10, stats.People);
        Assert.Equal(4, stats.Families);
        Assert.Equal(3, stats.Places);
        Assert.Equal(8, stats.Media);
        Assert.Equal(6, stats.Children);
        Assert.Equal(5, stats.Photos);
    }
}
