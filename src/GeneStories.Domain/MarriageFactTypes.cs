namespace GeneStories.Domain;

/// <summary>
/// Helper for locating the family fact type used by the marriage header.
/// Tags and names are checked first so custom archives with their own ids still work;
/// the seeded id is a fallback for a built-in whose label or tag was edited.
/// </summary>
public static class MarriageFactTypes
{
    public const string MarriageTag = "MARR";

    private const string MarriageName = "Marriage";
    private const int SeededMarriageId = 40;

    public static FactType? FindMarriage(IEnumerable<FactType> factTypes) =>
        Find(factTypes, MarriageTag, MarriageName, SeededMarriageId);

    private static FactType? Find(
        IEnumerable<FactType> factTypes,
        string tag,
        string name,
        int seededId)
    {
        var candidates = factTypes
            .Where(factType => factType.RecordType == FactRecordType.Family)
            .ToList();

        bool Matches(FactType factType) =>
            string.Equals(factType.GedcomTag, tag, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(factType.Name, name, StringComparison.OrdinalIgnoreCase);

        return candidates.FirstOrDefault(factType => factType.IsBuiltIn && Matches(factType))
            ?? candidates.FirstOrDefault(Matches)
            ?? candidates.FirstOrDefault(factType => factType.IsBuiltIn && factType.Id == seededId)
            ?? candidates.FirstOrDefault(factType => factType.Id == seededId);
    }
}
