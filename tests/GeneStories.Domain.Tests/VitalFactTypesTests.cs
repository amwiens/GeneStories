using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class VitalFactTypesTests
{
    [Fact]
    public void FindBirth_PrefersBuiltInTagOverCustomDefinition()
    {
        var custom = new FactType { Id = 90, Name = "Birth", GedcomTag = "BIRT" };
        var builtIn = new FactType
        {
            Id = 1,
            Name = "Birth",
            GedcomTag = "BIRT",
            IsBuiltIn = true,
        };

        Assert.Same(builtIn, VitalFactTypes.FindBirth([custom, builtIn]));
    }

    [Fact]
    public void FindDeath_FallsBackToSeedIdWhenLabelWasEdited()
    {
        var death = new FactType
        {
            Id = 2,
            Name = "Died",
            GedcomTag = "CUSTOM",
            IsBuiltIn = true,
        };

        Assert.Same(death, VitalFactTypes.FindDeath([death]));
    }

    [Fact]
    public void FindEvent_ReturnsTheLatestMatchingPersonEvent()
    {
        var factType = new FactType { Id = 1, RecordType = FactRecordType.Person };
        var older = new GenealogyEvent { Id = 4, EventTypeId = 1, OwnerType = FactRecordType.Person };
        var newer = new GenealogyEvent { Id = 9, EventTypeId = 1, OwnerType = FactRecordType.Person };

        Assert.Same(newer, VitalFactTypes.FindEvent([older, newer], factType));
    }
}
