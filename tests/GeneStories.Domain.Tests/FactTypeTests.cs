using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class FactTypeTests
{
    [Fact]
    public void FieldsLabel_ListsEveryEnabledField()
    {
        var factType = new FactType
        {
            UsesValue = true,
            UsesDate = true,
            UsesPlace = true,
        };

        Assert.Equal("Value · Date · Place", factType.FieldsLabel);
        Assert.True(factType.HasFields);
    }

    [Fact]
    public void FieldsLabel_ReportsNoFieldsWhenNothingIsEnabled()
    {
        var factType = new FactType();

        Assert.Equal("No fields", factType.FieldsLabel);
        Assert.False(factType.HasFields);
    }

    [Fact]
    public void DisplayProperties_UseTheConfiguredRecordTypeAndName()
    {
        var factType = new FactType
        {
            RecordType = FactRecordType.Family,
            Name = "marriage",
            Sentence = "{0} married {1}.",
        };

        Assert.Equal("Family", factType.RecordTypeLabel);
        Assert.Equal("M", factType.Initial);
        Assert.True(factType.HasSentence);
    }

    [Fact]
    public void DateLabels_FormatTheRecordTimestamps()
    {
        var timestamp = new DateTime(2025, 4, 7, 12, 30, 0, DateTimeKind.Utc);
        var factType = new FactType { CreatedUtc = timestamp, UpdatedUtc = timestamp };

        Assert.Equal(timestamp.ToString("d MMM yyyy"), factType.CreatedLabel);
        Assert.Equal(timestamp.ToString("d MMM yyyy"), factType.UpdatedLabel);
    }
}
