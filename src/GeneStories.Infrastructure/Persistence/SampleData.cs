using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

public static class SampleData
{
    public static async Task SeedAsync(GenealogyDbContext db, string? libraryDirectory = null)
    {
        var now = DateTime.UtcNow;

        var ashford = Place("Ashford", PlaceType.Town, "Derbyshire", "England", 53.0167, -1.7167,
            "A market town on the edge of the Peak District. The Ashford family lived here for four generations.");
        var whitmore = Place("Whitmore Hall", PlaceType.Parish, "Staffordshire", "England", 52.9667, -2.3167,
            "A small estate parish where the Whitmore family kept a market garden.");
        var manchester = Place("Manchester", PlaceType.City, "Lancashire", "England", 53.4808, -2.2426,
            "The industrial heart of the family's story. Arthur and Eleanor settled here in 1902.");
        var london = Place("London", PlaceType.City, "Middlesex", "England", 51.5074, -0.1278,
            "Home to later generations and the family archive.");
        var boston = Place("Boston", PlaceType.City, "Massachusetts", "United States", 42.3601, -71.0589,
            "Where David and Margaret built a new life after 1966.");
        var ellisIsland = Place("Ellis Island", PlaceType.Other, "New York", "United States", 40.6997, -74.0396,
            "The immigration station passed by David Ashford in April 1966.");
        var edinburgh = Place("Edinburgh", PlaceType.City, "Lothian", "Scotland", 55.9533, -3.1883,
            "Eleanor Grace Ashford's adopted home and the base for her historical research.");
        var shanghai = Place("Shanghai", PlaceType.City, "Shanghai", "China", 31.2304, 121.4737,
            "Margaret Chen's birthplace and the source of the family's Shanghai recipes.");

        var arthur = Person("Arthur", "Ashford", Sex.Male,
            "14 Feb 1878", ashford, "3 Nov 1956", manchester,
            now.AddDays(-42));
        var eleanor = Person("Eleanor", "Ashford", Sex.Female,
            "9 Jun 1882", whitmore, "22 Jan 1961", manchester,
            now.AddDays(-41));
        eleanor.Nickname = "Nellie";

        var margaret = Person("Margaret", "Ashford", Sex.Female,
            "2 Apr 1904", manchester, "17 Aug 1992", london,
            now.AddDays(-22));
        var henry = Person("Henry", "Ashford", Sex.Male,
            "12 Mar 1907", manchester, "8 Sep 1979", manchester,
            now.AddDays(-20));
        var thomas = Person("Thomas", "Ashford", Sex.Male,
            "19 Nov 1910", manchester, "6 Jun 1944", null,
            now.AddDays(-18));

        var rose = Person("Rose", "Ashford", Sex.Female,
            "3 Mar 1912", manchester, "14 Dec 1998", manchester,
            now.AddDays(-19));
        rose.Nickname = "Rosie";

        var david = Person("David", "Ashford", Sex.Male,
            "27 Jul 1938", manchester, "2 Feb 2015", boston,
            now.AddDays(-9));
        var susan = Person("Susan", "Ashford", Sex.Female,
            "11 Oct 1942", manchester, null, null,
            now.AddDays(-8));

        var margaretChen = Person("Margaret", "Chen", Sex.Female,
            "5 May 1940", shanghai, null, null,
            now.AddDays(-7));
        margaretChen.Nickname = "Mei";

        var clara = Person("Clara", "Ashford", Sex.Female,
            "18 Jan 1968", boston, null, null,
            now.AddDays(-4));
        var michael = Person("Michael", "Ashford", Sex.Male,
            "30 Sep 1972", boston, null, null,
            now.AddDays(-3));
        var james = Person("James", "Ashford", Sex.Male,
            "12 Dec 1971", london, null, null,
            now.AddDays(-2));
        var eleanorGrace = Person("Eleanor", "Ashford", Sex.Female,
            "8 Aug 1974", edinburgh, null, null,
            now.AddDays(-1));

        var samplePeople = new[]
        {
            arthur, eleanor, margaret, henry, thomas, rose, david, susan,
            margaretChen, clara, michael, james, eleanorGrace,
        };
        db.Places.AddRange(ashford, whitmore, manchester, london, boston, ellisIsland, edinburgh, shanghai);
        db.People.AddRange(samplePeople);

        var arthurFamily = new Family
        {
            Partner1 = arthur,
            Partner2 = eleanor,
            Notes = "Married at the parish church in Ashford. The wedding photograph is held in the archive.",
            CreatedUtc = now.AddDays(-40),
            UpdatedUtc = now.AddDays(-40),
        };
        arthurFamily.Children.Add(Child(arthurFamily, margaret, ChildRelationship.Biological));
        arthurFamily.Children.Add(Child(arthurFamily, henry, ChildRelationship.Biological));
        arthurFamily.Children.Add(Child(arthurFamily, thomas, ChildRelationship.Biological));

        var henryFamily = new Family
        {
            Partner1 = henry,
            Partner2 = rose,
            Notes = "Henry and Rose lived on Ivy Street, a short walk from the mill.",
            CreatedUtc = now.AddDays(-17),
            UpdatedUtc = now.AddDays(-17),
        };
        henryFamily.Children.Add(Child(henryFamily, david, ChildRelationship.Biological));
        henryFamily.Children.Add(Child(henryFamily, susan, ChildRelationship.Biological));

        var davidFamily = new Family
        {
            Partner1 = david,
            Partner2 = margaretChen,
            Notes = "Married in Boston after David's fellowship at Harvard. Two ceremonies were held, " +
                    "one in Boston and a tea ceremony in Shanghai the following spring.",
            CreatedUtc = now.AddDays(-6),
            UpdatedUtc = now.AddDays(-6),
        };
        davidFamily.Children.Add(Child(davidFamily, clara, ChildRelationship.Biological));
        davidFamily.Children.Add(Child(davidFamily, michael, ChildRelationship.Biological));

        var familyMarriages = new (Family Family, string Date, Place Place)[]
        {
            (arthurFamily, "4 Oct 1902", ashford),
            (henryFamily, "15 Jun 1935", manchester),
            (davidFamily, "12 Nov 1966", boston),
        };

        db.Families.AddRange(arthurFamily, henryFamily, davidFamily);
        db.ArchiveInfo.Add(new ArchiveInfo
        {
            Name = "The Ashford Family Archive",
            Description = "Four generations of the Ashford family, from Derbyshire to Boston.",
            CreatedUtc = now,
        });

        await db.SaveChangesAsync();
        await AddVitalEventsAsync(db, samplePeople, now);
        await AddMarriageEventsAsync(db, familyMarriages, now);

        if (!string.IsNullOrWhiteSpace(libraryDirectory))
        {
            try
            {
                Directory.CreateDirectory(libraryDirectory);
                var letterPath = Path.Combine(libraryDirectory, "A letter from Arthur, 1916.txt");
                if (!File.Exists(letterPath))
                {
                    await File.WriteAllTextAsync(letterPath,
                        "My dear Nellie,\n\n" +
                        "The mill is quiet tonight and I have been thinking of the garden at Ashford. " +
                        "The apple tree you planted the spring before we married is heavy with fruit again, " +
                        "or so the postman tells me.\n\n" +
                        "Keep the children close and tell Henry that I will bring him a new clasp knife when I come home. " +
                        "Work here is steady and the men are in good spirits.\n\n" +
                        "With all my love,\nArthur\n\n" +
                        "— Transcribed from the original letter held by Susan Ashford, 1994.");
                }

                var letter = new MediaItem
                {
                    Title = "A letter from Arthur, 1916",
                    Description = "A transcription of Arthur Ashford's letter to Eleanor, written while working away from home.",
                    FilePath = letterPath,
                    Type = MediaType.Document,
                    AddedUtc = now.AddDays(-5),
                };
                letter.Attachments.Add(new MediaAttachment
                {
                    LinkType = MediaLinkType.Person,
                    TargetId = arthur.Id,
                    TargetLabel = arthur.FullName,
                    Caption = "Author",
                });
                letter.Attachments.Add(new MediaAttachment
                {
                    LinkType = MediaLinkType.Family,
                    TargetId = arthurFamily.Id,
                    TargetLabel = arthurFamily.DisplayName,
                    Caption = "Held by the family",
                });
                letter.Tags.Add(new MediaTag { Name = "Letter" });
                letter.Tags.Add(new MediaTag { Name = "Correspondence" });
                letter.Tags.Add(new MediaTag { Name = "1916" });
                db.MediaItems.Add(letter);
            }
            catch
            {
                // A sample file is a nicety; never block archive creation if the folder is read-only.
            }
        }

        await db.SaveChangesAsync();
    }

    private static Place Place(
        string name, PlaceType type, string region, string country,
        double latitude, double longitude, string notes)
    {
        return new Place
        {
            Name = string.IsNullOrWhiteSpace(region) && string.IsNullOrWhiteSpace(country)
                ? name
                : string.Join(", ", new[] { name, region, country }.Where(part => !string.IsNullOrWhiteSpace(part))),
            Type = type,
            Latitude = latitude,
            Longitude = longitude,
            Notes = notes,
        };
    }

    /// <summary>
    /// Sample vital details are stored as events, the same way user-entered ones are.
    /// </summary>
    private static async Task AddVitalEventsAsync(
        GenealogyDbContext db,
        IReadOnlyList<Person> people,
        DateTime now)
    {
        var factTypes = await db.FactTypes.AsNoTracking().ToListAsync();
        var birthType = VitalFactTypes.FindBirth(factTypes);
        var deathType = VitalFactTypes.FindDeath(factTypes);

        foreach (var person in people)
        {
            if (birthType is not null &&
                (!string.IsNullOrWhiteSpace(person.BirthDate) || person.BirthPlace is not null))
            {
                db.Events.Add(new GenealogyEvent
                {
                    EventTypeId = birthType.Id,
                    OwnerType = FactRecordType.Person,
                    OwnerId = person.Id,
                    Date = Clean(person.BirthDate),
                    PlaceId = person.BirthPlace?.Id,
                    IsPrimary = true,
                    Sentence = birthType.Sentence,
                    CreatedUtc = now,
                    ModifiedUtc = now,
                });
            }

            if (deathType is not null &&
                (!string.IsNullOrWhiteSpace(person.DeathDate) || person.DeathPlace is not null))
            {
                db.Events.Add(new GenealogyEvent
                {
                    EventTypeId = deathType.Id,
                    OwnerType = FactRecordType.Person,
                    OwnerId = person.Id,
                    Date = Clean(person.DeathDate),
                    PlaceId = person.DeathPlace?.Id,
                    IsPrimary = true,
                    Sentence = deathType.Sentence,
                    CreatedUtc = now,
                    ModifiedUtc = now,
                });
            }
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Sample marriages are stored as family events, the same way user-entered ones are.
    /// </summary>
    private static async Task AddMarriageEventsAsync(
        GenealogyDbContext db,
        IReadOnlyList<(Family Family, string Date, Place Place)> marriages,
        DateTime now)
    {
        var factTypes = await db.FactTypes.AsNoTracking().ToListAsync();
        var marriageType = MarriageFactTypes.FindMarriage(factTypes);
        if (marriageType is null)
            return;

        foreach (var (family, date, place) in marriages)
        {
            db.Events.Add(new GenealogyEvent
            {
                EventTypeId = marriageType.Id,
                OwnerType = FactRecordType.Family,
                OwnerId = family.Id,
                Date = Clean(date),
                PlaceId = place.Id,
                IsPrimary = true,
                Sentence = marriageType.Sentence,
                CreatedUtc = now,
                ModifiedUtc = now,
            });
        }

        await db.SaveChangesAsync();
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Person Person(
        string given, string surname, Sex sex,
        string? birthDate, Place? birthPlace,
        string? deathDate, Place? deathPlace,
        DateTime updated)
    {
        return new Person
        {
            GivenName = given,
            Surname = surname,
            Sex = sex,
            BirthDate = birthDate,
            BirthPlace = birthPlace,
            DeathDate = deathDate,
            DeathPlace = deathPlace,
            CreatedUtc = updated,
            UpdatedUtc = updated,
        };
    }

    private static FamilyChild Child(Family family, Person child, ChildRelationship relationship) => new()
    {
        Family = family,
        Child = child,
        Relationship = relationship,
    };
}
