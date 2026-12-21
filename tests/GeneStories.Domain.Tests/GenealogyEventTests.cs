using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class GenealogyEventTests
{
    [Fact]
    public void Defaults_ArePrivateAndUnset()
    {
        var entry = new GenealogyEvent();

        Assert.Equal(0, entry.EventTypeId);
        Assert.Equal(FactRecordType.Person, entry.OwnerType);
        Assert.Equal(0, entry.OwnerId);
        Assert.Null(entry.PlaceId);
        Assert.Null(entry.PlaceDetailId);
        Assert.Null(entry.Date);
        Assert.False(entry.IsPrimary);
        Assert.False(entry.IsPrivate);
        Assert.Null(entry.Sentence);
    }

    [Fact]
    public void DisplayLabels_ReflectOwnerAndContent()
    {
        var timestamp = new DateTime(2025, 4, 7, 12, 30, 0, DateTimeKind.Utc);
        var entry = new GenealogyEvent
        {
            OwnerType = FactRecordType.Family,
            Date = "about 1900",
            Sentence = "They married.",
            CreatedUtc = timestamp,
            ModifiedUtc = timestamp,
        };

        Assert.Equal("Family", entry.OwnerTypeLabel);
        Assert.True(entry.HasDate);
        Assert.True(entry.HasSentence);
        Assert.Equal(timestamp.ToString("d MMM yyyy"), entry.CreatedLabel);
        Assert.Equal(timestamp.ToString("d MMM yyyy"), entry.ModifiedLabel);
    }
}
