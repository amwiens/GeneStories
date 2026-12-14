using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class MediaItemTests
{
    [Fact]
    public void FileName_ReturnsLastPathSegment()
    {
        var item = new MediaItem
        {
            FilePath = Path.Combine("photos", "portrait.jpg"),
        };

        Assert.Equal("portrait.jpg", item.FileName);
    }

    [Fact]
    public void ExtensionLabel_IsUpperCaseWithoutDot()
    {
        var item = new MediaItem { FilePath = "portrait.jpg" };

        Assert.Equal("JPG", item.ExtensionLabel);
    }

    [Fact]
    public void ExtensionLabel_FallsBackWhenThereIsNoExtension()
    {
        var item = new MediaItem { FilePath = "portrait" };

        Assert.Equal("FILE", item.ExtensionLabel);
    }

    [Fact]
    public void FileExists_ReflectsTheFileSystem()
    {
        var path = Path.Combine(Path.GetTempPath(), $"genestories-{Guid.NewGuid():N}.txt");
        File.WriteAllText(path, "test");

        try
        {
            var item = new MediaItem { FilePath = path };
            var missing = new MediaItem { FilePath = path + ".missing" };

            Assert.True(item.FileExists);
            Assert.False(missing.FileExists);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(MediaType.Image, "Photograph")]
    [InlineData(MediaType.Document, "Document")]
    [InlineData(MediaType.Audio, "Audio")]
    [InlineData(MediaType.Video, "Video")]
    [InlineData(MediaType.Other, "Other")]
    public void TypeLabel_DescribesEachMediaType(MediaType type, string expected)
    {
        var item = new MediaItem { Type = type };

        Assert.Equal(expected, item.TypeLabel);
    }
}
