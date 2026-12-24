using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class MarriageFactTypesTests
{
    [Fact]
    public void FindMarriage_PrefersTheBuiltInFamilyMarriageType()
    {
        var custom = new FactType { Id = 3, RecordType = FactRecordType.Family, Name = "Marriage" };
        var builtIn = new FactType
        {
            Id = 99,
            RecordType = FactRecordType.Family,
            Name = "Wedding",
            GedcomTag = "MARR",
            IsBuiltIn = true,
        };
        var personBirth = new FactType { Id = 1, RecordType = FactRecordType.Person, Name = "Birth", GedcomTag = "BIRT" };

        Assert.Same(builtIn, MarriageFactTypes.FindMarriage([custom, personBirth, builtIn]));
    }

    [Fact]
    public void FindMarriage_FallsBackToTheSeededId()
    {
        var renamed = new FactType
        {
            Id = 40,
            RecordType = FactRecordType.Family,
            Name = "Union",
            GedcomTag = "UNION",
            IsBuiltIn = true,
        };

        Assert.Same(renamed, MarriageFactTypes.FindMarriage([renamed]));
    }

    [Fact]
    public void FindMarriage_ReturnsNullWhenNoFamilyMarriageTypeExists()
    {
        Assert.Null(MarriageFactTypes.FindMarriage([
            new FactType { Id = 1, RecordType = FactRecordType.Person, Name = "Birth", GedcomTag = "BIRT" },
        ]));
    }
}
