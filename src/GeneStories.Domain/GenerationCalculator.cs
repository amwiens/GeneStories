namespace GeneStories.Domain;

/// <summary>
/// Describes the parents of a child within a family union.
/// </summary>
public readonly record struct FamilyParentLink(int ChildId, int? Partner1Id, int? Partner2Id);

/// <summary>
/// Calculates how many generations are represented by the parent-child links.
/// </summary>
public static class GenerationCalculator
{
    public static int Calculate(IReadOnlyCollection<int> personIds, IReadOnlyCollection<FamilyParentLink> links)
    {
        if (personIds.Count == 0)
            return 0;

        var parents = new Dictionary<int, List<int>>();
        foreach (var link in links)
        {
            if (!parents.TryGetValue(link.ChildId, out var list))
            {
                list = new List<int>();
                parents[link.ChildId] = list;
            }

            if (link.Partner1Id is { } first && !list.Contains(first))
                list.Add(first);
            if (link.Partner2Id is { } second && !list.Contains(second))
                list.Add(second);
        }

        var memo = new Dictionary<int, int>();
        var visiting = new HashSet<int>();

        int Depth(int personId)
        {
            if (memo.TryGetValue(personId, out var cached))
                return cached;
            if (!visiting.Add(personId))
                return 0;

            var depth = 0;
            if (parents.TryGetValue(personId, out var parentIds))
            {
                foreach (var parentId in parentIds)
                    depth = Math.Max(depth, Depth(parentId) + 1);
            }

            visiting.Remove(personId);
            memo[personId] = depth;
            return depth;
        }

        return personIds.Max(Depth) + 1;
    }
}
