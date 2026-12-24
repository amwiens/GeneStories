using System.Data;
using System.Data.Common;
using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using Microsoft.EntityFrameworkCore;

namespace GeneStories.Infrastructure.Persistence;

/// <summary>
/// SQLite-backed implementation of the archive session.
/// </summary>
public sealed class SqliteArchiveService : IArchiveService
{
    private readonly ArchiveState _state;
    private readonly IThumbnailService _thumbnails;

    public SqliteArchiveService(ArchiveState state, IThumbnailService thumbnails)
    {
        _state = state;
        _thumbnails = thumbnails;
    }

    public bool IsOpen => _state.IsOpen;
    public string? CurrentPath => _state.CurrentPath;
    public string? ArchiveName => _state.ArchiveName;
    public string DatabaseName => _state.DatabaseName;

    /// <summary>
    /// The optional folder beside the archive file used for seeded sample keepsakes.
    /// Imported media is linked from its original location instead of copied here.
    /// </summary>
    public string? LibraryDirectory => _state.CurrentPath is null
        ? null
        : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_state.CurrentPath)) ?? string.Empty, "GeneStories Library");

    private GenealogyDbContext CreateContext()
    {
        var path = _state.CurrentPath ?? throw new InvalidOperationException("No archive is open.");
        return SqliteDbContextFactory.Create(path);
    }

    public async Task<OperationResult> CreateAsync(
        string path,
        string archiveName,
        bool seedSample,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            if (File.Exists(path))
                File.Delete(path);

            await using var db = SqliteDbContextFactory.Create(path);
            await db.Database.EnsureCreatedAsync(cancellationToken);

            // New archives get the standard event vocabulary before any sample data.
            await FactTypeSeedData.SeedAsync(db, cancellationToken);

            if (seedSample)
            {
                var libraryDirectory = Path.Combine(directory ?? string.Empty, "GeneStories Library");
                // The sample data seeds its own archive entry, so avoid duplicating it here.
                await SampleData.SeedAsync(db, libraryDirectory);
            }
            else
            {
                db.ArchiveInfo.Add(new ArchiveInfo
                {
                    Name = string.IsNullOrWhiteSpace(archiveName) ? Path.GetFileNameWithoutExtension(path) : archiveName.Trim(),
                    CreatedUtc = DateTime.UtcNow,
                });
                await db.SaveChangesAsync(cancellationToken);
            }

            var resolvedName = string.IsNullOrWhiteSpace(archiveName)
                ? Path.GetFileNameWithoutExtension(path)
                : archiveName.Trim();
            _state.SetOpen(path, resolvedName);

            return OperationResult.Ok();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"The archive could not be created.\n\n{ex.Message}");
        }
    }

    public async Task<OperationResult> OpenAsync(string path, CancellationToken cancellationToken = default)
    {
        try
        {
            if (!File.Exists(path))
                return OperationResult.Fail("That file no longer exists. It may have been moved or renamed.");

            if (!IsSqliteDatabase(path))
                return OperationResult.Fail("The selected file is not a SQLite database.");

            await using (var probe = SqliteDbContextFactory.Create(path))
            {
                if (!await probe.Database.CanConnectAsync(cancellationToken))
                    return OperationResult.Fail("The database could not be opened. It may be locked or corrupted.");

                var tables = await probe.Database
                    .SqlQueryRaw<string>(
                        "SELECT name AS Value FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'")
                    .ToListAsync(cancellationToken);

                if (tables.Count > 0 && !tables.Contains("ArchiveInfo"))
                    return OperationResult.Fail(
                        "That file is a SQLite database, but it isn't a GeneStories archive. Choose a GeneStories archive file instead.");

                if (tables.Count == 0)
                    await probe.Database.EnsureCreatedAsync(cancellationToken);

                await EnsureSchemaUpdatesAsync(probe, cancellationToken);
                await BackfillMediaThumbnailsAsync(probe, cancellationToken);

                var info = await probe.ArchiveInfo.FirstOrDefaultAsync(cancellationToken);
                var fallbackName = Path.GetFileNameWithoutExtension(path);

                if (info is null)
                {
                    info = new ArchiveInfo { Name = fallbackName, CreatedUtc = DateTime.UtcNow };
                    probe.ArchiveInfo.Add(info);
                    await probe.SaveChangesAsync(cancellationToken);
                }

                _state.SetOpen(path, string.IsNullOrWhiteSpace(info.Name) ? fallbackName : info.Name);
            }

            return OperationResult.Ok();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"The archive could not be opened.\n\n{ex.Message}");
        }
    }

    private static async Task EnsureSchemaUpdatesAsync(GenealogyDbContext db, CancellationToken cancellationToken)
    {
        await EnsureFamilyChildSortOrderAsync(db, cancellationToken);
        await EnsureMediaContentColumnAsync(db, cancellationToken);

        if (await EnsureFactTypesTableAsync(db, cancellationToken))
            await FactTypeSeedData.SeedAsync(db, cancellationToken);

        await EnsureEventsTableAsync(db, cancellationToken);
        await EnsureEventDescriptionColumnAsync(db, cancellationToken);
        await RemovePersonVitalColumnsAsync(db, cancellationToken);
        await RemoveFamilyMarriageColumnsAsync(db, cancellationToken);
    }

    /// <summary>
    /// Vital details moved out of People into the events table. SQLite cannot drop
    /// columns that take part in table-level foreign keys, so older archives need
    /// the table rebuilt without the birth and death columns.
    /// </summary>
    private static async Task RemovePersonVitalColumnsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('People')")
            .ToListAsync(cancellationToken);

        string[] vitalColumns = ["BirthDate", "BirthPlaceId", "DeathDate", "DeathPlaceId"];
        if (!vitalColumns.Any(column => columns.Contains(column, StringComparer.OrdinalIgnoreCase)))
            return;

        var indexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT sql AS Value FROM sqlite_master " +
                "WHERE type = 'index' AND tbl_name = 'People' AND sql IS NOT NULL")
            .ToListAsync(cancellationToken);

        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await ExecuteNonQueryAsync(connection, null, "PRAGMA foreign_keys = OFF;", cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            await ExecuteNonQueryAsync(connection, transaction, "DROP TABLE IF EXISTS \"People_new\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "CREATE TABLE \"People_new\" (" +
                "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_People\" PRIMARY KEY AUTOINCREMENT, " +
                "\"GivenName\" TEXT NOT NULL, " +
                "\"Surname\" TEXT NOT NULL, " +
                "\"Nickname\" TEXT NULL, " +
                "\"Sex\" INTEGER NOT NULL, " +
                "\"CreatedUtc\" TEXT NOT NULL, " +
                "\"UpdatedUtc\" TEXT NOT NULL);", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "INSERT INTO \"People_new\" " +
                "(\"Id\", \"GivenName\", \"Surname\", \"Nickname\", \"Sex\", \"CreatedUtc\", \"UpdatedUtc\") " +
                "SELECT \"Id\", \"GivenName\", \"Surname\", \"Nickname\", \"Sex\", \"CreatedUtc\", \"UpdatedUtc\" " +
                "FROM \"People\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction, "DROP TABLE \"People\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "ALTER TABLE \"People_new\" RENAME TO \"People\";", cancellationToken);

            foreach (var index in indexes)
            {
                if (vitalColumns.Any(column => index.Contains(column, StringComparison.OrdinalIgnoreCase)))
                    continue;
                await ExecuteNonQueryAsync(connection, transaction, index, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            await ExecuteNonQueryAsync(connection, null, "PRAGMA foreign_keys = ON;", cancellationToken);
        }
    }

    /// <summary>
    /// Marriage details moved out of Families into the events table. Carry any existing
    /// values over as Marriage events, then rebuild Families without the marriage columns.
    /// </summary>
    private static async Task RemoveFamilyMarriageColumnsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('Families')")
            .ToListAsync(cancellationToken);

        string[] marriageColumns = ["MarriageDate", "MarriagePlaceId"];
        if (!marriageColumns.Any(column => columns.Contains(column, StringComparer.OrdinalIgnoreCase)))
            return;

        await BackfillMarriageEventsAsync(db, cancellationToken);

        var indexes = await db.Database
            .SqlQueryRaw<string>(
                "SELECT sql AS Value FROM sqlite_master " +
                "WHERE type = 'index' AND tbl_name = 'Families' AND sql IS NOT NULL")
            .ToListAsync(cancellationToken);

        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await ExecuteNonQueryAsync(connection, null, "PRAGMA foreign_keys = OFF;", cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        try
        {
            await ExecuteNonQueryAsync(connection, transaction, "DROP TABLE IF EXISTS \"Families_new\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "CREATE TABLE \"Families_new\" (" +
                "\"Id\" INTEGER NOT NULL CONSTRAINT \"PK_Families\" PRIMARY KEY AUTOINCREMENT, " +
                "\"Partner1Id\" INTEGER NULL, " +
                "\"Partner2Id\" INTEGER NULL, " +
                "\"Notes\" TEXT NULL, " +
                "\"CreatedUtc\" TEXT NOT NULL, " +
                "\"UpdatedUtc\" TEXT NOT NULL, " +
                "CONSTRAINT \"FK_Families_People_Partner1Id\" " +
                "FOREIGN KEY (\"Partner1Id\") REFERENCES \"People\" (\"Id\") ON DELETE SET NULL, " +
                "CONSTRAINT \"FK_Families_People_Partner2Id\" " +
                "FOREIGN KEY (\"Partner2Id\") REFERENCES \"People\" (\"Id\") ON DELETE SET NULL);", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "INSERT INTO \"Families_new\" " +
                "(\"Id\", \"Partner1Id\", \"Partner2Id\", \"Notes\", \"CreatedUtc\", \"UpdatedUtc\") " +
                "SELECT \"Id\", \"Partner1Id\", \"Partner2Id\", \"Notes\", \"CreatedUtc\", \"UpdatedUtc\" " +
                "FROM \"Families\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction, "DROP TABLE \"Families\";", cancellationToken);
            await ExecuteNonQueryAsync(connection, transaction,
                "ALTER TABLE \"Families_new\" RENAME TO \"Families\";", cancellationToken);

            foreach (var index in indexes)
            {
                if (marriageColumns.Any(column => index.Contains(column, StringComparison.OrdinalIgnoreCase)))
                    continue;
                await ExecuteNonQueryAsync(connection, transaction, index, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            await ExecuteNonQueryAsync(connection, null, "PRAGMA foreign_keys = ON;", cancellationToken);
        }
    }

    private static async Task BackfillMarriageEventsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var legacyRows = await db.Database
            .SqlQueryRaw<LegacyFamilyMarriage>(
                "SELECT \"Id\" AS Id, \"MarriageDate\" AS MarriageDate, \"MarriagePlaceId\" AS MarriagePlaceId " +
                "FROM \"Families\" " +
                "WHERE \"MarriageDate\" IS NOT NULL OR \"MarriagePlaceId\" IS NOT NULL")
            .ToListAsync(cancellationToken);

        if (legacyRows.Count == 0)
            return;

        var factTypes = await db.FactTypes.AsNoTracking().ToListAsync(cancellationToken);
        var marriageType = MarriageFactTypes.FindMarriage(factTypes);
        if (marriageType is null)
            return;

        var existingOwnerIds = await db.Events.AsNoTracking()
            .Where(entry => entry.OwnerType == FactRecordType.Family && entry.EventTypeId == marriageType.Id)
            .Select(entry => entry.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var row in legacyRows)
        {
            var date = string.IsNullOrWhiteSpace(row.MarriageDate) ? null : row.MarriageDate.Trim();
            if (date is null && row.MarriagePlaceId is null)
                continue;
            if (existingOwnerIds.Contains(row.Id))
                continue;

            db.Events.Add(new GenealogyEvent
            {
                EventTypeId = marriageType.Id,
                OwnerType = FactRecordType.Family,
                OwnerId = row.Id,
                Date = date,
                PlaceId = row.MarriagePlaceId,
                IsPrimary = true,
                Sentence = marriageType.Sentence,
                CreatedUtc = now,
                ModifiedUtc = now,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private sealed class LegacyFamilyMarriage
    {
        public int Id { get; set; }
        public string? MarriageDate { get; set; }
        public int? MarriagePlaceId { get; set; }
    }

    private static async Task ExecuteNonQueryAsync(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>
    /// Older archives were created before fact types existed. EnsureCreated does not
    /// add tables to an existing SQLite file, so create it explicitly on open and
    /// report whether this call created the table so it can be seeded once.
    /// </summary>
    private static async Task<bool> EnsureFactTypesTableAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var tableCount = await db.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = 'FactTypes'")
            .SingleAsync(cancellationToken);
        var tableAlreadyExists = tableCount > 0;

        if (!tableAlreadyExists)
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS FactTypes (
                    Id INTEGER NOT NULL CONSTRAINT PK_FactTypes PRIMARY KEY AUTOINCREMENT,
                    RecordType INTEGER NOT NULL DEFAULT 0,
                    Name TEXT NOT NULL DEFAULT '',
                    Abbreviation TEXT NOT NULL DEFAULT '',
                    GedcomTag TEXT NOT NULL DEFAULT '',
                    UsesValue INTEGER NOT NULL DEFAULT 0,
                    UsesDate INTEGER NOT NULL DEFAULT 0,
                    UsesPlace INTEGER NOT NULL DEFAULT 0,
                    IsBuiltIn INTEGER NOT NULL DEFAULT 0,
                    Sentence TEXT NOT NULL DEFAULT '',
                    CreatedUtc TEXT NOT NULL DEFAULT '',
                    UpdatedUtc TEXT NOT NULL DEFAULT ''
                );
                """,
                cancellationToken);
        }
        else
        {
            await EnsureFactTypeIsBuiltInColumnAsync(db, cancellationToken);
        }

        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_FactTypes_RecordType_Name ON FactTypes (RecordType, Name);",
            cancellationToken);

        return !tableAlreadyExists;
    }

    /// <summary>
    /// Archives created before the built-in flag existed need the column added and
    /// the shipped defaults marked so they remain non-deletable.
    /// </summary>
    private static async Task EnsureFactTypeIsBuiltInColumnAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('FactTypes')")
            .ToListAsync(cancellationToken);

        if (columns.Contains("IsBuiltIn", StringComparer.OrdinalIgnoreCase))
            return;

        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE FactTypes ADD COLUMN IsBuiltIn INTEGER NOT NULL DEFAULT 0;",
            cancellationToken);

        // Mark the shipped defaults as built-in when they already exist in the archive.
        foreach (var key in FactTypeSeedData.BuiltInKeys)
        {
            var recordType = (int)key.RecordType;
            var name = key.Name;
            var gedcomTag = key.GedcomTag;
            await db.Database.ExecuteSqlAsync(
                $"""
                UPDATE FactTypes
                SET IsBuiltIn = 1
                WHERE RecordType = {recordType} AND Name = {name} AND GedcomTag = {gedcomTag}
                """,
                cancellationToken);
        }
    }

    /// <summary>
    /// Older archives were created before events were stored. Create the table
    /// explicitly on open because EnsureCreated does not add tables to an existing file.
    /// </summary>
    private static async Task EnsureEventsTableAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE IF NOT EXISTS Events (
                Id INTEGER NOT NULL CONSTRAINT PK_Events PRIMARY KEY AUTOINCREMENT,
                EventTypeId INTEGER NOT NULL,
                OwnerType INTEGER NOT NULL DEFAULT 0,
                OwnerId INTEGER NOT NULL,
                PlaceId INTEGER NULL,
                PlaceDetailId INTEGER NULL,
                Date TEXT NULL,
                IsPrimary INTEGER NOT NULL DEFAULT 0,
                IsPrivate INTEGER NOT NULL DEFAULT 0,
                Description TEXT NULL,
                Sentence TEXT NULL,
                CreatedUtc TEXT NOT NULL DEFAULT '',
                ModifiedUtc TEXT NOT NULL DEFAULT '',
                CONSTRAINT FK_Events_FactTypes_EventTypeId
                    FOREIGN KEY (EventTypeId) REFERENCES FactTypes (Id) ON DELETE RESTRICT,
                CONSTRAINT FK_Events_Places_PlaceId
                    FOREIGN KEY (PlaceId) REFERENCES Places (Id) ON DELETE SET NULL,
                CONSTRAINT FK_Events_Places_PlaceDetailId
                    FOREIGN KEY (PlaceDetailId) REFERENCES Places (Id) ON DELETE SET NULL
            );
            """,
            cancellationToken);

        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_Events_EventTypeId ON Events (EventTypeId);",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_Events_OwnerType_OwnerId ON Events (OwnerType, OwnerId);",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_Events_PlaceId ON Events (PlaceId);",
            cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            "CREATE INDEX IF NOT EXISTS IX_Events_PlaceDetailId ON Events (PlaceDetailId);",
            cancellationToken);
    }

    /// <summary>
    /// Older archives were created before event descriptions were stored. Add the column
    /// on open because EnsureCreated does not alter existing tables.
    /// </summary>
    private static async Task EnsureEventDescriptionColumnAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var columnCount = await db.Database
            .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info('Events') WHERE name = 'Description'")
            .FirstAsync(cancellationToken);

        if (columnCount > 0)
            return;

        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE Events ADD COLUMN Description TEXT NULL;",
            cancellationToken);
    }

    private static async Task EnsureMediaContentColumnAsync(GenealogyDbContext db, CancellationToken cancellationToken)
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('MediaItems')")
            .ToListAsync(cancellationToken);

        if (columns.Contains("Content", StringComparer.OrdinalIgnoreCase))
            return;

        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE MediaItems ADD COLUMN Content TEXT NULL;",
            cancellationToken);
    }

    private static async Task EnsureFamilyChildSortOrderAsync(GenealogyDbContext db, CancellationToken cancellationToken)
    {
        var columns = await db.Database
            .SqlQueryRaw<string>("SELECT name AS Value FROM pragma_table_info('FamilyChildren')")
            .ToListAsync(cancellationToken);

        if (columns.Count == 0 || columns.Contains("SortOrder", StringComparer.OrdinalIgnoreCase))
            return;

        await db.Database.ExecuteSqlRawAsync(
            "ALTER TABLE FamilyChildren ADD COLUMN SortOrder INTEGER NOT NULL DEFAULT 0;",
            cancellationToken);

        var familyIds = await db.Database
            .SqlQueryRaw<int>("SELECT DISTINCT FamilyId AS Value FROM FamilyChildren ORDER BY FamilyId")
            .ToListAsync(cancellationToken);

        foreach (var familyId in familyIds)
        {
            var childIds = await db.Database
                .SqlQueryRaw<int>("SELECT Id AS Value FROM FamilyChildren WHERE FamilyId = {0} ORDER BY Id", familyId)
                .ToListAsync(cancellationToken);

            for (var index = 0; index < childIds.Count; index++)
            {
                var childRowId = childIds[index];
                await db.Database.ExecuteSqlAsync(
                    $"UPDATE FamilyChildren SET SortOrder = {index} WHERE Id = {childRowId}",
                    cancellationToken);
            }
        }
    }

    private async Task BackfillMediaThumbnailsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var media = await db.MediaItems
            .Where(item => item.Thumbnail == null &&
                (item.Type == MediaType.Image || EF.Functions.Like(item.FilePath, "%.pdf")))
            .ToListAsync(cancellationToken);

        var changed = false;
        foreach (var item in media)
        {
            var thumbnail = _thumbnails.Create(item.FilePath);
            if (thumbnail is null)
                continue;

            item.Thumbnail = thumbnail;
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync(cancellationToken);
    }

    public void Close() => _state.Close();

    public async Task<ArchiveStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = CreateContext();
        var people = await db.People.CountAsync(cancellationToken);
        var families = await db.Families.CountAsync(cancellationToken);
        var places = await db.Places.CountAsync(place => place.OwnerPlaceId == null, cancellationToken);
        var media = await db.MediaItems.CountAsync(cancellationToken);
        var children = await db.FamilyChildren.CountAsync(cancellationToken);
        var photos = await db.MediaItems.CountAsync(m => m.Type == MediaType.Image, cancellationToken);
        return new ArchiveStats(people, families, places, media, children, photos);
    }

    public async Task<bool> RenameAsync(string name, CancellationToken cancellationToken = default)
    {
        if (!_state.IsOpen || string.IsNullOrWhiteSpace(name))
            return false;

        await using var db = CreateContext();
        var info = await db.ArchiveInfo.FirstOrDefaultAsync(cancellationToken);
        if (info is null)
        {
            info = new ArchiveInfo { Name = name.Trim() };
            db.ArchiveInfo.Add(info);
        }
        else
        {
            info.Name = name.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);
        _state.SetArchiveName(name.Trim());
        return true;
    }

    public async Task<OperationResult> BackupAsync(string destinationPath, CancellationToken cancellationToken = default)
    {
        if (!_state.IsOpen)
            return OperationResult.Fail("There is no open archive to back up.");

        try
        {
            var directory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            if (File.Exists(destinationPath))
                File.Delete(destinationPath);

            var destination = Path.GetFullPath(destinationPath);
            await using var db = CreateContext();
            await db.Database.ExecuteSqlAsync($"VACUUM INTO {destination}", cancellationToken);
            return OperationResult.Ok();
        }
        catch (Exception ex)
        {
            return OperationResult.Fail($"The backup could not be written.\n\n{ex.Message}");
        }
    }

    private static bool IsSqliteDatabase(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length < 16)
                return false;

            var header = new byte[16];
            var read = stream.Read(header, 0, header.Length);
            return read == 16 && System.Text.Encoding.ASCII.GetString(header) == "SQLite format 3\0";
        }
        catch
        {
            return false;
        }
    }
}
