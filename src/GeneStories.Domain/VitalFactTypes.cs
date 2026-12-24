namespace GeneStories.Domain;

/// <summary>
/// Helper for locating the person fact types used by the add-person vital fields.
/// Tags and names are checked first so custom archives with their own ids still work;
/// the seeded ids are a fallback for built-ins whose label or tag was edited.
/// </summary>
public static class VitalFactTypes
{
    public const string BirthTag = "BIRT";
    public const string DeathTag = "DEAT";
    public const string BurialTag = "BURI";

    private const string BirthName = "Birth";
    private const string DeathName = "Death";
    private const string BurialName = "Burial";
    private const int SeededBirthId = 1;
    private const int SeededDeathId = 2;
    private const int SeededBurialId = 4;

    public static FactType? FindBirth(IEnumerable<FactType> factTypes) =>
        Find(factTypes, BirthTag, BirthName, SeededBirthId);

    public static FactType? FindDeath(IEnumerable<FactType> factTypes) =>
        Find(factTypes, DeathTag, DeathName, SeededDeathId);

    public static FactType? FindBurial(IEnumerable<FactType> factTypes) =>
        Find(factTypes, BurialTag, BurialName, SeededBurialId);

    public static GenealogyEvent? FindEvent(IEnumerable<GenealogyEvent> events, FactType? factType) =>
        factType is null
            ? null
            : events.LastOrDefault(entry =>
                entry.OwnerType == FactRecordType.Person && entry.EventTypeId == factType.Id);

    private static FactType? Find(
        IEnumerable<FactType> factTypes,
        string tag,
        string name,
        int seededId)
    {
        var candidates = factTypes
            .Where(factType => factType.RecordType == FactRecordType.Person)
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
