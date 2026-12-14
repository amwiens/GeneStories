using GeneStories.Services;

namespace GeneStories.Tests;

public class TextUtilTests
{
    [Theory]
    [InlineData("The Ashford Family", "the-ashford-family")]
    [InlineData("  Arthur & Eleanor  ", "arthur-eleanor")]
    [InlineData("Café au lait", "café-au-lait")]
    [InlineData("one---two", "one-two")]
    public void Slugify_CreatesAUrlFriendlySlug(string value, string expected)
    {
        Assert.Equal(expected, TextUtil.Slugify(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    public void Slugify_FallsBackWhenThereAreNoUsableCharacters(string value)
    {
        Assert.Equal("family-archive", TextUtil.Slugify(value));
    }

    [Theory]
    [InlineData("Ada Lovelace", 2, "AL")]
    [InlineData("Ada Lovelace", 1, "A")]
    [InlineData("  Ada   Lovelace  ", 2, "AL")]
    [InlineData("Ada", 2, "A")]
    public void Initials_TakesTheRequestedNumberOfWords(string value, int count, string expected)
    {
        Assert.Equal(expected, TextUtil.Initials(value, count));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Initials_FallsBackWhenThereAreNoWords(string value)
    {
        Assert.Equal("GS", TextUtil.Initials(value));
    }
}
