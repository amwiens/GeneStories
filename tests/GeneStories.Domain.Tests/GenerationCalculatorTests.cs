using GeneStories.Domain;

namespace GeneStories.Domain.Tests;

public class GenerationCalculatorTests
{
    [Fact]
    public void Calculate_ReturnsZero_WhenThereAreNoPeople()
    {
        var generations = GenerationCalculator.Calculate([], []);

        Assert.Equal(0, generations);
    }

    [Fact]
    public void Calculate_CountsSinglePersonAsOneGeneration()
    {
        var generations = GenerationCalculator.Calculate([1], []);

        Assert.Equal(1, generations);
    }

    [Fact]
    public void Calculate_CountsParentChildChain()
    {
        var people = new[] { 1, 2, 3 };
        var links = new[]
        {
            new FamilyParentLink(ChildId: 2, Partner1Id: 1, Partner2Id: null),
            new FamilyParentLink(ChildId: 3, Partner1Id: 2, Partner2Id: null),
        };

        var generations = GenerationCalculator.Calculate(people, links);

        Assert.Equal(3, generations);
    }

    [Fact]
    public void Calculate_DoesNotDoubleCountDuplicateParentLinks()
    {
        var people = new[] { 1, 2 };
        var links = new[]
        {
            new FamilyParentLink(ChildId: 2, Partner1Id: 1, Partner2Id: 1),
            new FamilyParentLink(ChildId: 2, Partner1Id: 1, Partner2Id: 1),
        };

        var generations = GenerationCalculator.Calculate(people, links);

        Assert.Equal(2, generations);
    }

    [Fact]
    public void Calculate_UsesDeepestBranch()
    {
        var people = new[] { 1, 2, 3, 4 };
        var links = new[]
        {
            new FamilyParentLink(ChildId: 2, Partner1Id: 1, Partner2Id: 3),
            new FamilyParentLink(ChildId: 4, Partner1Id: 2, Partner2Id: null),
        };

        var generations = GenerationCalculator.Calculate(people, links);

        Assert.Equal(3, generations);
    }

    [Fact]
    public void Calculate_HandlesCircularLinksWithoutRecursingForever()
    {
        var people = new[] { 1, 2 };
        var links = new[]
        {
            new FamilyParentLink(ChildId: 1, Partner1Id: 2, Partner2Id: null),
            new FamilyParentLink(ChildId: 2, Partner1Id: 1, Partner2Id: null),
        };

        var generations = GenerationCalculator.Calculate(people, links);

        Assert.InRange(generations, 1, 3);
    }
}
