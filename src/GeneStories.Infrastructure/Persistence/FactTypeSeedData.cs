using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

/// <summary>
/// Built-in fact types supplied when the FactTypes table is first created.
/// The rows are kept as tab-separated text so the event definitions can be
/// reviewed in the same shape used by the original GEDCOM-based data set.
/// </summary>
internal static class FactTypeSeedData
{
    // Record type, name, abbreviation, GEDCOM tag, uses value, uses date,
    // uses place, sentence. Record type 0 is a person event and 1 is a family event.
    private const string Rows = """
        0	Birth	Birth	BIRT	0	1	1	[person] was born< [Date]>< [PlaceDetails]>< [Place]>.
        0	Death	Death	DEAT	1	1	1	[person] died< [Desc]>< [Date]>< [person:Age]>< [PlaceDetails]>< [Place]>.
        0	Christen	Chr	CHR	0	1	1	[person] was christened< [Date]>< [PlaceDetails]>< [Place]>.
        0	Burial	Burial	BURI	0	1	1	[person] was buried< [Date]>< [PlaceDetails]>< [Place]>.
        0	Cremation	Cremation	CREM	0	1	1	[person] was cremated< [Date]>< [PlaceDetails]>< [Place]>.
        0	Adoption	Adoption	ADOP	0	1	1	[person] was adopted< [Date]>< [PlaceDetails]>< [Place]>.
        0	Baptism	Baptism	BAPM	0	1	1	[person] was baptized< [Date]>< [PlaceDetails]>< [Place]>.
        0	Bar Mitzvah	Bar Mitzvah	BARM	0	1	1	[person] celebrated his bar mitzvah< [Date]>< [PlaceDetails]>< [Place]>.
        0	Bas Mitzvah	Bas Mitzvah	BASM	0	1	1	[person] celebrated her bas mitzvah< [Date]>< [PlaceDetails]>< [Place]>.
        0	Blessing	Blessing	BLES	0	1	1	[person] was blessed< [Date]>< [PlaceDetails]>< [Place]>.
        0	Christen (adult)	Chr (adult)	CHRA	0	1	1	[person] was christened< [Date]>< [PlaceDetails]>< [Place]>.
        0	Confirmation	Confirmation	CONF	0	1	1	[person] was confirmed< [Date]>< [PlaceDetails]>< [Place]>.
        0	First communion	First comm	FCOM	0	1	1	[person] received first communion< [Date]>< [PlaceDetails]>< [Place]>.
        0	Ordination	Ordination	ORDN	0	1	1	[person] was ordained< [Date]>< [PlaceDetails]>< [Place]>.
        0	Naturalization	Naturalization	NATU	0	1	1	[person] was naturalized< [Date]>< [PlaceDetails]>< [Place]>.
        0	Emigration	Emigration	EMIG	0	1	1	[person] emigrated< [Date]>< from [Place:plain]>< [PlaceDetails]>.
        0	Immigration	Immigration	IMMI	0	1	1	[person] immigrated< [Date]>< to [Place:plain]>< [PlaceDetails]>.
        0	Census	Census	CENS	0	1	1	[person] appeared in the census< [Date]>< [PlaceDetails]>< [Place]>.
        0	Probate	Probate	PROB	0	1	1	[person] had [person:hisher] estate probated< [Date]>< [PlaceDetails]>< [Place]>.
        0	Will	Will	WILL	0	1	1	[person] signed a will< [Date]>< [PlaceDetails]>< [Place]>.
        0	Graduation	Graduation	GRAD	0	1	1	[person] graduated< [Date]>< [PlaceDetails]>< [Place]>.
        0	Retirement	Retirement	RETI	0	1	1	[person] retired< [Date]>< [PlaceDetails]>< [Place]>.
        0	Description	Description	DSCR	1	1	1	[person] was described as [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	Education	Education	EDUC	1	1	1	[person] was educated < [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.
        0	Nationality	Nationality	NATI	1	1	1	[person] was [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	Occupation	Occupation	OCCU	1	1	1	[date] [person] was [Desc:A]< [PlaceDetails]>< [Place]>.
        0	Property	Property	PROP	1	1	1	[person] owned [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	Religion	Religion	RELI	1	1	1	[person] was [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	Residence	Residence	RESI	1	1	1	[person] lived< [Desc]>< [PlaceDetails]>< [Place]>< [Date]>.
        0	Soc Sec No	SSN	SSN	1	0	0	[person] had Social Security Number [Desc].
        0	LDS Baptism	LDS Bapt	BAPL	0	1	1	[person] was baptized into the LDS Church< [Date]>< [PlaceDetails]>< [Place]>.
        0	LDS Endowment	LDS Endow	ENDL	0	1	1	[person] was endowed< [Date]>< [PlaceDetails]>< [Place]>.
        0	LDS Seal to parents	LDS SealPar	SLGC	0	1	1	[person] was sealed to [person:hisher] parents< [Date]>< [PlaceDetails]>< [Place]>.
        0	Ancestral File Number	AFN	AFN	1	0	0	[person] has Ancestral File Number [Desc].
        0	Reference No	Ref #	REFN	1	0	0	[person] has reference number [Desc].
        0	Caste	Caste	CAST	1	1	1	[person] was associated with [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	Title (Nobility)	Title	TITL	1	1	1	[person] held the title of [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        0	LDS Confirmation	LDS Conf	CONL	0	1	1	[person] was confirmed a member of the LDS Church< [Date]>< [PlaceDetails]>< [Place]>.
        0	LDS Initiatory	LDS Init	WAC	0	1	1	[person] received LDS initiatory< [Date]>< [PlaceDetails]>< [Place]>.
        1	Marriage	Marriage	MARR	0	1	1	[couple] <#Couple#was|were> married< [Date]>< [PlaceDetails]>< [Place]>.
        1	Annulment	Annulment	ANUL	0	1	1	[couple] had their marriage annulled< [Date]>< [PlaceDetails]>< [Place]>.
        1	Divorce	Divorce	DIV	0	1	1	[couple] <#Couple#was|were> divorced< [Date]>< [PlaceDetails]>< [Place]>.
        1	Divorce filed	Div. filed	DIVF	0	1	1	[couple] filed for divorce< [Date]>< [PlaceDetails]>< [Place]>.
        1	Engagement	Engagement	ENGA	0	1	1	[couple] <#Couple#was|were> engaged< [Date]>< [PlaceDetails]>< [Place]>.
        1	Marriage Bann	Marr Bann	MARB	0	1	1	[couple] had marriage banns published< [Date]>< [PlaceDetails]>< [Place]>.
        1	Marriage Contract	Marr Contract	MARC	0	1	1	[couple] signed a marriage contract< [Date]>< [PlaceDetails]>< [Place]>.
        1	Marriage License	Marr Lic	MARL	0	1	1	[couple] obtained a marriage license< [Date]>< [PlaceDetails]>< [Place]>.
        1	Marriage Settlement	Marr Settlement	MARS	0	1	1	[couple] obtained a marriage settlement< [Date]>< [PlaceDetails]>< [Place]>.
        1	LDS Seal to spouse	LDS SealSp	SLGS	0	1	1	[couple] were sealed together< [Date]>< [PlaceDetails]>< [Place]>.
        1	Residence (family)	Residence (fam)	RESI	1	1	1	[couple] lived < [Desc]>< [PlaceDetails]>< [Place]>< [Date]>.
        1	Census (family)	Census (fam)	CENS	0	1	1	[couple] appeared in the census< [Date]>< [PlaceDetails]>< [Place]>.
        0	Degree	Degree	EVEN	1	1	1	[person] received a< [desc]> degree< [Date]>< [PlaceDetails]>< [Place]>.
        0	Military	Military	EVEN	1	1	1	[person] served in the military< [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.
        0	Mission	Mission	EVEN	1	1	1	[person] served a mission< [Date]>< [PlaceDetails]>< [Place]>.
        0	Stillborn	Stillborn	EVEN	0	1	1	[person] was stillborn< [Date]>< [PlaceDetails]>< [Place]>.
        0	Illness	Illness	EVEN	1	1	1	[person] was ill< with [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.
        0	Living	Living	EVEN	0	1	1	[person] was living< [Date]>< [PlaceDetails]>< [Place]>.
        0	Election	Elected	EVEN	1	1	1	[person] was elected< as [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.
        0	Excommunication	Excomm	EVEN	0	1	1	[person] was excommunicated< [Date]>< [PlaceDetails]>< [Place]>.
        0	Namesake	Namesake	EVEN	1	1	1	[person] was named after [Desc]< [Date]>< [PlaceDetails]>< [Place]>.
        1	Separation	Separation	EVEN	0	1	1	[couple] were separated< [Date]>< [PlaceDetails]>< [Place]>.
        0	Alternate name	Alt. Name	EVEN	0	1	0	[person] was also known as [Desc]< [Date]>.
        0	DNA test	DNA	_DNA	0	1	0	[person] had a DNA test performed< [Date]>.
        0	Association	Association	EVEN	1	1	1	
        0	Miscellaneous	Misc	EVEN	1	1	1	[person]< [Desc]>< [Date]>< [PlaceDetails]>< [Place]>.
        """;

    /// <summary>
    /// Adds the default definitions only while the table is being initialized.
    /// An empty table after user deletions must stay empty.
    /// </summary>
    public static async Task SeedAsync(GenealogyDbContext db, CancellationToken cancellationToken)
    {
        if (await db.FactTypes.AnyAsync(cancellationToken))
            return;

        var timestamp = DateTime.UtcNow;
        db.FactTypes.AddRange(ParseRows(timestamp));
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Converts the tab-separated definitions into entities for persistence.
    /// </summary>
    private static IEnumerable<FactType> ParseRows(DateTime timestamp)
    {
        foreach (var line in Rows.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;

            var fields = line.TrimEnd('\r').Split('\t');
            if (fields.Length != 8)
                throw new FormatException($"A default fact type row has {fields.Length} fields instead of 8.");

            yield return new FactType
            {
                RecordType = fields[0] == "1" ? FactRecordType.Family : FactRecordType.Person,
                Name = fields[1],
                Abbreviation = fields[2],
                GedcomTag = fields[3],
                UsesValue = fields[4] == "1",
                UsesDate = fields[5] == "1",
                UsesPlace = fields[6] == "1",
                Sentence = fields[7],
                CreatedUtc = timestamp,
                UpdatedUtc = timestamp,
            };
        }
    }
}
