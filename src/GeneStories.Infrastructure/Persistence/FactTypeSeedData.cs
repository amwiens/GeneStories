using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

internal sealed record BuiltInFactTypeKey(FactRecordType RecordType, string Name, string GedcomTag);

/// <summary>
/// Built-in fact types supplied when the FactTypes table is first created.
/// Definitions are written as explicit entities so new defaults can be added
/// without maintaining a separate text format.
/// </summary>
internal static class FactTypeSeedData
{
    /// <summary>
    /// Keys used to identify the shipped defaults when upgrading older archives.
    /// </summary>
    public static IReadOnlyList<BuiltInFactTypeKey> BuiltInKeys { get; } =
        CreateDefaultFactTypes(DateTime.UnixEpoch)
            .Select(factType => new BuiltInFactTypeKey(factType.RecordType, factType.Name, factType.GedcomTag))
            .ToList();

    /// <summary>
    /// Adds the default definitions only while the table is being initialized.
    /// An empty table after user deletions must stay empty.
    /// </summary>
    public static async Task SeedAsync(GenealogyDbContext db, CancellationToken cancellationToken)
    {
        if (await db.FactTypes.AnyAsync(cancellationToken))
            return;

        var timestamp = DateTime.UtcNow;
        db.FactTypes.AddRange(CreateDefaultFactTypes(timestamp));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Creates the standard event vocabulary in the supplied order.
    /// </summary>
    private static IEnumerable<FactType> CreateDefaultFactTypes(DateTime timestamp)
    {
        yield return Create(
            FactRecordType.Person, "Birth", "Birth", "BIRT", false, true, true,
            "[person] was born< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Death", "Death", "DEAT", true, true, true,
            "[person] died< [Desc]>< [Date]>< [person:Age]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Christen", "Chr", "CHR", false, true, true,
            "[person] was christened< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Burial", "Burial", "BURI", false, true, true,
            "[person] was buried< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Cremation", "Cremation", "CREM", false, true, true,
            "[person] was cremated< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Adoption", "Adoption", "ADOP", false, true, true,
            "[person] was adopted< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Baptism", "Baptism", "BAPM", false, true, true,
            "[person] was baptized< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Bar Mitzvah", "Bar Mitzvah", "BARM", false, true, true,
            "[person] celebrated his bar mitzvah< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Bas Mitzvah", "Bas Mitzvah", "BASM", false, true, true,
            "[person] celebrated her bas mitzvah< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Blessing", "Blessing", "BLES", false, true, true,
            "[person] was blessed< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Christen (adult)", "Chr (adult)", "CHRA", false, true, true,
            "[person] was christened< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Confirmation", "Confirmation", "CONF", false, true, true,
            "[person] was confirmed< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "First communion", "First comm", "FCOM", false, true, true,
            "[person] received first communion< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Ordination", "Ordination", "ORDN", false, true, true,
            "[person] was ordained< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Naturalization", "Naturalization", "NATU", false, true, true,
            "[person] was naturalized< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Emigration", "Emigration", "EMIG", false, true, true,
            "[person] emigrated< [Date]>< from [Place:plain]>< [PlaceDetails]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Immigration", "Immigration", "IMMI", false, true, true,
            "[person] immigrated< [Date]>< to [Place:plain]>< [PlaceDetails]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Census", "Census", "CENS", false, true, true,
            "[person] appeared in the census< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Probate", "Probate", "PROB", false, true, true,
            "[person] had [person:hisher] estate probated< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Will", "Will", "WILL", false, true, true,
            "[person] signed a will< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Graduation", "Graduation", "GRAD", false, true, true,
            "[person] graduated< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Retirement", "Retirement", "RETI", false, true, true,
            "[person] retired< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Description", "Description", "DSCR", true, true, true,
            "[person] was described as [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Education", "Education", "EDUC", true, true, true,
            "[person] was educated < [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Nationality", "Nationality", "NATI", true, true, true,
            "[person] was [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Occupation", "Occupation", "OCCU", true, true, true,
            "[date] [person] was [Desc:A]< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Property", "Property", "PROP", true, true, true,
            "[person] owned [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Religion", "Religion", "RELI", true, true, true,
            "[person] was [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Residence", "Residence", "RESI", true, true, true,
            "[person] lived< [Desc]>< [PlaceDetails]>< [Place]>< [Date]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Soc Sec No", "SSN", "SSN", true, false, false,
            "[person] had Social Security Number [Desc].", timestamp);
        yield return Create(
            FactRecordType.Person, "LDS Baptism", "LDS Bapt", "BAPL", false, true, true,
            "[person] was baptized into the LDS Church< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "LDS Endowment", "LDS Endow", "ENDL", false, true, true,
            "[person] was endowed< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "LDS Seal to parents", "LDS SealPar", "SLGC", false, true, true,
            "[person] was sealed to [person:hisher] parents< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Ancestral File Number", "AFN", "AFN", true, false, false,
            "[person] has Ancestral File Number [Desc].", timestamp);
        yield return Create(
            FactRecordType.Person, "Reference No", "Ref #", "REFN", true, false, false,
            "[person] has reference number [Desc].", timestamp);
        yield return Create(
            FactRecordType.Person, "Caste", "Caste", "CAST", true, true, true,
            "[person] was associated with [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Title (Nobility)", "Title", "TITL", true, true, true,
            "[person] held the title of [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "LDS Confirmation", "LDS Conf", "CONL", false, true, true,
            "[person] was confirmed a member of the LDS Church< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "LDS Initiatory", "LDS Init", "WAC", false, true, true,
            "[person] received LDS initiatory< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Marriage", "Marriage", "MARR", false, true, true,
            "[couple] <#Couple#was|were> married< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Annulment", "Annulment", "ANUL", false, true, true,
            "[couple] had their marriage annulled< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Divorce", "Divorce", "DIV", false, true, true,
            "[couple] <#Couple#was|were> divorced< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Divorce filed", "Div. filed", "DIVF", false, true, true,
            "[couple] filed for divorce< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Engagement", "Engagement", "ENGA", false, true, true,
            "[couple] <#Couple#was|were> engaged< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Marriage Bann", "Marr Bann", "MARB", false, true, true,
            "[couple] had marriage banns published< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Marriage Contract", "Marr Contract", "MARC", false, true, true,
            "[couple] signed a marriage contract< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Marriage License", "Marr Lic", "MARL", false, true, true,
            "[couple] obtained a marriage license< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Marriage Settlement", "Marr Settlement", "MARS", false, true, true,
            "[couple] obtained a marriage settlement< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "LDS Seal to spouse", "LDS SealSp", "SLGS", false, true, true,
            "[couple] were sealed together< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Residence (family)", "Residence (fam)", "RESI", true, true, true,
            "[couple] lived < [Desc]>< [PlaceDetails]>< [Place]>< [Date]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Census (family)", "Census (fam)", "CENS", false, true, true,
            "[couple] appeared in the census< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Degree", "Degree", "EVEN", true, true, true,
            "[person] received a< [desc]> degree< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Military", "Military", "EVEN", true, true, true,
            "[person] served in the military< [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Mission", "Mission", "EVEN", true, true, true,
            "[person] served a mission< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Stillborn", "Stillborn", "EVEN", false, true, true,
            "[person] was stillborn< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Illness", "Illness", "EVEN", true, true, true,
            "[person] was ill< with [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Living", "Living", "EVEN", false, true, true,
            "[person] was living< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Election", "Elected", "EVEN", true, true, true,
            "[person] was elected< as [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Excommunication", "Excomm", "EVEN", false, true, true,
            "[person] was excommunicated< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Namesake", "Namesake", "EVEN", true, true, true,
            "[person] was named after [Desc]< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Family, "Separation", "Separation", "EVEN", false, true, true,
            "[couple] were separated< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Alternate name", "Alt. Name", "EVEN", false, true, false,
            "[person] was also known as [Desc]< [Date]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "DNA test", "DNA", "_DNA", false, true, false,
            "[person] had a DNA test performed< [Date]>.", timestamp);
        yield return Create(
            FactRecordType.Person, "Association", "Association", "EVEN", true, true, true,
            "", timestamp);
        yield return Create(
            FactRecordType.Person, "Miscellaneous", "Misc", "EVEN", true, true, true,
            "[person]< [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.", timestamp);
    }

    /// <summary>
    /// Builds one built-in fact type with the shared creation and update timestamp.
    /// </summary>
    private static FactType Create(
        FactRecordType recordType,
        string name,
        string abbreviation,
        string gedcomTag,
        bool usesValue,
        bool usesDate,
        bool usesPlace,
        string sentence,
        DateTime timestamp)
    {
        return new FactType
        {
            RecordType = recordType,
            Name = name,
            Abbreviation = abbreviation,
            GedcomTag = gedcomTag,
            UsesValue = usesValue,
            UsesDate = usesDate,
            UsesPlace = usesPlace,
            Sentence = sentence,
            IsBuiltIn = true,
            CreatedUtc = timestamp,
            UpdatedUtc = timestamp,
        };
    }
}