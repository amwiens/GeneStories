using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Infrastructure;
using GeneStories.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;

namespace GeneStories.Infrastructure.Tests;

public class SqliteArchiveServiceTests
{
    [Fact]
    public async Task CreateAsync_InitializesAnEmptyArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        Assert.True(archive.Service.IsOpen);
        Assert.Equal(archive.Path, archive.Service.CurrentPath);
        Assert.Equal("Test Archive", archive.Service.ArchiveName);
        Assert.Equal("archive", archive.Service.DatabaseName);
        Assert.True(File.Exists(archive.Path));

        var stats = await archive.Service.GetStatsAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, stats.People);
        Assert.Equal(0, stats.Families);
        Assert.Equal(0, stats.Places);
        Assert.Equal(0, stats.Media);
    }

    [Fact]
    public async Task CreateAsync_SeedsTheBuiltInFactTypes()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);

        Assert.Equal(65, page.FactTypes.Count);

        var birth = Assert.Single(page.FactTypes, factType => factType.Name == "Birth");
        Assert.Equal(FactRecordType.Person, birth.RecordType);
        Assert.Equal("BIRT", birth.GedcomTag);
        Assert.False(birth.UsesValue);
        Assert.True(birth.UsesDate);
        Assert.True(birth.UsesPlace);
        Assert.Equal("[person] was born< [Date]>< [PlaceDetails]>< [Place]>.", birth.Sentence);
        Assert.True(birth.IsBuiltIn);
        Assert.All(page.FactTypes, factType => Assert.True(factType.IsBuiltIn));

        var socialSecurity = Assert.Single(page.FactTypes, factType => factType.Name == "Soc Sec No");
        Assert.True(socialSecurity.UsesValue);
        Assert.False(socialSecurity.UsesDate);
        Assert.False(socialSecurity.UsesPlace);

        var marriage = Assert.Single(page.FactTypes, factType => factType.Name == "Marriage");
        Assert.Equal(FactRecordType.Family, marriage.RecordType);
        Assert.Equal("MARR", marriage.GedcomTag);
        Assert.Contains("<#Couple#was|were> married", marriage.Sentence);

        var association = Assert.Single(page.FactTypes, factType => factType.Name == "Association");
        Assert.Equal(string.Empty, association.Sentence);
    }

    [Fact]
    public async Task OpenAsync_RestoresTheArchiveName()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        archive.Service.Close();

        var reopenedState = new ArchiveState();
        var reopened = new SqliteArchiveService(reopenedState, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        Assert.True(reopened.IsOpen);
        Assert.Equal("Test Archive", reopened.ArchiveName);
    }

    [Fact]
    public async Task OpenAsync_ReturnsFailure_WhenTheFileIsMissing()
    {
        var service = new SqliteArchiveService(new ArchiveState(), new NullThumbnailService());
        var missingPath = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.db");

        var result = await service.OpenAsync(missingPath, TestContext.Current.CancellationToken);

        Assert.False(result.Success);
        Assert.Contains("no longer exists", result.Error);
        Assert.False(service.IsOpen);
    }

    [Fact]
    public async Task OpenAsync_ReturnsFailure_ForANonSqliteFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"not-an-archive-{Guid.NewGuid():N}.db");
        await File.WriteAllTextAsync(path, "This is not a SQLite database.", TestContext.Current.CancellationToken);

        try
        {
            var service = new SqliteArchiveService(new ArchiveState(), new NullThumbnailService());

            var result = await service.OpenAsync(path, TestContext.Current.CancellationToken);

            Assert.False(result.Success);
            Assert.Contains("not a SQLite database", result.Error);
            Assert.False(service.IsOpen);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task RenameAsync_UpdatesTheArchiveName()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var renamed = await archive.Service.RenameAsync("Renamed Archive", TestContext.Current.CancellationToken);

        Assert.True(renamed);
        Assert.Equal("Renamed Archive", archive.Service.ArchiveName);
        Assert.Equal("Renamed Archive", archive.State.ArchiveName);
    }

    [Fact]
    public async Task OpenAsync_AddsTheFactTypesTableToAnOlderArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        // Simulate an archive created before fact types were introduced.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE FactTypes;";
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        archive.Service.Close();
        var reopenedState = new ArchiveState();
        var reopened = new SqliteArchiveService(reopenedState, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);

        var repository = new SqliteArchiveRepository(reopenedState);
        var page = await repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);

        Assert.Equal(65, page.FactTypes.Count);
        Assert.Contains(page.FactTypes, factType =>
            factType.Name == "Burial" && factType.GedcomTag == "BURI");
    }

    [Fact]
    public async Task OpenAsync_DoesNotReseedFactTypesAfterTheyAreCleared()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        // Simulate an archive where the fact type table exists but is intentionally empty.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM FactTypes;";
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        archive.Service.Close();
        var reopened = new SqliteArchiveService(archive.State, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        var reopenedPage = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        Assert.Empty(reopenedPage.FactTypes);
    }

    [Fact]
    public async Task OpenAsync_AddsTheEventsTableToAnOlderArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        // Simulate an archive created before events were introduced.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE Events;";
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        archive.Service.Close();
        var reopened = new SqliteArchiveService(archive.State, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);

        var personId = await archive.Repository.SavePersonAsync(new Person { GivenName = "Ada" }, TestContext.Current.CancellationToken);
        var factTypes = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        var birth = factTypes.FactTypes.First(factType => factType.Name == "Birth");

        var eventId = await archive.Repository.SaveEventAsync(new GenealogyEvent
        {
            EventTypeId = birth.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
        }, TestContext.Current.CancellationToken);

        var events = await archive.Repository.GetEventsAsync(FactRecordType.Person, personId, TestContext.Current.CancellationToken);
        Assert.Equal(eventId, Assert.Single(events).Id);
    }

    [Fact]
    public async Task OpenAsync_AddsIsBuiltInColumnAndMarksSeededRowsInAnExistingArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        // Simulate an archive created before the built-in flag existed.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE FactTypes DROP COLUMN IsBuiltIn;";
            await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        }

        archive.Service.Close();
        var reopened = new SqliteArchiveService(archive.State, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        var page = await archive.Repository.GetFactTypesPageAsync(TestContext.Current.CancellationToken);
        Assert.Equal(65, page.FactTypes.Count);
        Assert.All(page.FactTypes, factType => Assert.True(factType.IsBuiltIn));
    }

    [Fact]
    public async Task CreateAsync_DoesNotCreateBirthAndDeathColumnsOnPeople()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var columns = await ReadPeopleColumnsAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.DoesNotContain("BirthDate", columns);
        Assert.DoesNotContain("BirthPlaceId", columns);
        Assert.DoesNotContain("DeathDate", columns);
        Assert.DoesNotContain("DeathPlaceId", columns);
    }

    [Fact]
    public async Task OpenAsync_RemovesBirthAndDeathColumnsFromAnOlderArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        await archive.Repository.SavePersonAsync(new Person
        {
            GivenName = "Ada",
            Surname = "Lovelace",
        }, TestContext.Current.CancellationToken);

        // Simulate an archive created before vital details moved to the events table.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            foreach (var column in new[] { "BirthDate", "BirthPlaceId", "DeathDate", "DeathPlaceId" })
            {
                await using var command = connection.CreateCommand();
                command.CommandText = $"ALTER TABLE People ADD COLUMN \"{column}\" NULL;";
                await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }
        }

        archive.Service.Close();
        var reopened = new SqliteArchiveService(archive.State, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        var columns = await ReadPeopleColumnsAsync(archive.Path, TestContext.Current.CancellationToken);
        Assert.DoesNotContain("BirthDate", columns);
        Assert.DoesNotContain("BirthPlaceId", columns);
        Assert.DoesNotContain("DeathDate", columns);
        Assert.DoesNotContain("DeathPlaceId", columns);

        var page = await archive.Repository.GetPeoplePageAsync(TestContext.Current.CancellationToken);
        Assert.Equal("Ada Lovelace", Assert.Single(page.People).FullName);
    }

    [Fact]
    public async Task CreateAsync_DoesNotCreateMarriageColumnsOnFamilies()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);

        var columns = await ReadColumnsAsync(archive.Path, "Families", TestContext.Current.CancellationToken);

        Assert.DoesNotContain("MarriageDate", columns);
        Assert.DoesNotContain("MarriagePlaceId", columns);
    }

    [Fact]
    public async Task CreateAsync_SeedsMarriageEventsForSampleFamilies()
    {
        var directory = Path.Combine(Path.GetTempPath(), "GeneStories.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "archive.db");
        var state = new ArchiveState();
        var service = new SqliteArchiveService(state, new NullThumbnailService());

        try
        {
            var result = await service.CreateAsync(
                path, "Sample", seedSample: true, TestContext.Current.CancellationToken);
            Assert.True(result.Success, result.Error);

            var page = await new SqliteArchiveRepository(state)
                .GetFamiliesPageAsync(TestContext.Current.CancellationToken);

            Assert.Equal(3, page.Families.Count);
            Assert.Contains(page.Families, family =>
                family.MarriageLabel.StartsWith("Married 4 Oct 1902 · Ashford", StringComparison.Ordinal));
            Assert.Contains(page.Families, family =>
                family.MarriageLabel.StartsWith("Married 15 Jun 1935 · Manchester", StringComparison.Ordinal));
            Assert.Contains(page.Families, family =>
                family.MarriageLabel.StartsWith("Married 12 Nov 1966 · Boston", StringComparison.Ordinal));
            Assert.All(page.Families, family =>
                Assert.Contains(page.EventLinks[family.Id], link => link.EventTypeName == "Marriage"));
        }
        finally
        {
            service.Close();
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task OpenAsync_MovesMarriageDetailsToEventsAndRemovesColumnsFromAnOlderArchive()
    {
        await using var archive = await TestArchive.CreateAsync(TestContext.Current.CancellationToken);
        var partnerOneId = await archive.Repository.SavePersonAsync(
            new Person { GivenName = "Arthur" }, TestContext.Current.CancellationToken);
        var partnerTwoId = await archive.Repository.SavePersonAsync(
            new Person { GivenName = "Eleanor" }, TestContext.Current.CancellationToken);
        var placeId = await archive.Repository.SavePlaceAsync(
            new Place { Name = "Ashford" }, TestContext.Current.CancellationToken);
        var familyId = await archive.Repository.SaveFamilyAsync(
            new Family
            {
                Partner1Id = partnerOneId,
                Partner2Id = partnerTwoId,
                Notes = "Parish church",
            },
            Array.Empty<FamilyChildLink>(),
            TestContext.Current.CancellationToken);

        // Simulate an archive created before marriage details moved to the events table.
        await using (var connection = new SqliteConnection($"Data Source={archive.Path};Pooling=False"))
        {
            await connection.OpenAsync(TestContext.Current.CancellationToken);
            foreach (var sql in new[]
            {
                "ALTER TABLE Families ADD COLUMN \"MarriageDate\" TEXT NULL;",
                "ALTER TABLE Families ADD COLUMN \"MarriagePlaceId\" INTEGER NULL;",
                $"UPDATE Families SET \"MarriageDate\" = '4 Oct 1902', \"MarriagePlaceId\" = {placeId} WHERE \"Id\" = {familyId};",
            })
            {
                await using var command = connection.CreateCommand();
                command.CommandText = sql;
                await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
            }
        }

        archive.Service.Close();
        var reopened = new SqliteArchiveService(archive.State, new NullThumbnailService());

        var result = await reopened.OpenAsync(archive.Path, TestContext.Current.CancellationToken);

        Assert.True(result.Success, result.Error);
        var columns = await ReadColumnsAsync(archive.Path, "Families", TestContext.Current.CancellationToken);
        Assert.DoesNotContain("MarriageDate", columns);
        Assert.DoesNotContain("MarriagePlaceId", columns);

        var events = await archive.Repository.GetEventsAsync(FactRecordType.Family, familyId, TestContext.Current.CancellationToken);
        var marriage = Assert.Single(events);
        Assert.Equal("4 Oct 1902", marriage.Date);
        Assert.Equal(placeId, marriage.PlaceId);
        Assert.True(marriage.IsPrimary);

        var page = await archive.Repository.GetFamiliesPageAsync(TestContext.Current.CancellationToken);
        var family = Assert.Single(page.Families);
        Assert.Equal("Married 4 Oct 1902 · Ashford", family.MarriageLabel);
        Assert.Equal("Arthur", family.Partner1?.GivenName);
        Assert.Equal("Eleanor", family.Partner2?.GivenName);
        Assert.Equal("Parish church", family.Notes);

        // A second open must not duplicate the migrated event.
        archive.Service.Close();
        var reopenedAgain = new SqliteArchiveService(archive.State, new NullThumbnailService());
        Assert.True((await reopenedAgain.OpenAsync(archive.Path, TestContext.Current.CancellationToken)).Success);
        Assert.Single(await archive.Repository.GetEventsAsync(FactRecordType.Family, familyId, TestContext.Current.CancellationToken));
    }

    private static async Task<List<string>> ReadPeopleColumnsAsync(
        string path,
        CancellationToken cancellationToken) =>
        await ReadColumnsAsync(path, "People", cancellationToken);

    private static async Task<List<string>> ReadColumnsAsync(
        string path,
        string table,
        CancellationToken cancellationToken)
    {
        await using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT name FROM pragma_table_info('{table}')";

        var columns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            columns.Add(reader.GetString(0));

        return columns;
    }

    private sealed class NullThumbnailService : IThumbnailService
    {
        public byte[]? Create(string filePath) => null;
    }
}
