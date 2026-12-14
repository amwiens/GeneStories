using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using Microsoft.Data.Sqlite;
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
    /// The folder beside the archive file where imported keepsakes are copied so
    /// that moving the archive together with this folder keeps media attached.
    /// </summary>
    public string? LibraryDirectory => _state.CurrentPath is null
        ? null
        : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(_state.CurrentPath)) ?? string.Empty, "GeneStories Library");

    /// <summary>
    /// Copies a media file into the archive's library folder and returns the stored path.
    /// Files already inside the folder are left untouched; identical files are reused.
    /// </summary>
    public async Task<string> StoreMediaFileAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        var directory = LibraryDirectory
            ?? throw new InvalidOperationException("No archive is open.");
        Directory.CreateDirectory(directory);

        var source = Path.GetFullPath(sourcePath);
        if (IsInside(source, directory))
            return source;

        var name = Path.GetFileNameWithoutExtension(source);
        var extension = Path.GetExtension(source);
        var target = Path.Combine(directory, name + extension);
        var index = 2;

        while (File.Exists(target))
        {
            if (await SameContentAsync(target, source, cancellationToken))
                return target;

            target = Path.Combine(directory, $"{name} ({index++}){extension}");
        }

        try
        {
            await using var input = File.OpenRead(source);
            await using var output = File.Create(target);
            await input.CopyToAsync(output, cancellationToken);
        }
        catch
        {
            // Never leave a half-copied keepsake behind.
            try { File.Delete(target); } catch { }
            throw;
        }

        return target;
    }

    private static bool IsInside(string path, string directory)
    {
        var relative = Path.GetRelativePath(directory, path);
        return !relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }

    private static async Task<bool> SameContentAsync(string firstPath, string secondPath, CancellationToken cancellationToken)
    {
        var firstInfo = new FileInfo(firstPath);
        var secondInfo = new FileInfo(secondPath);
        if (firstInfo.Length != secondInfo.Length)
            return false;

        await using var first = firstInfo.OpenRead();
        await using var second = secondInfo.OpenRead();
        var firstHash = await System.Security.Cryptography.SHA256.HashDataAsync(first, cancellationToken);
        var secondHash = await System.Security.Cryptography.SHA256.HashDataAsync(second, cancellationToken);
        return firstHash.AsSpan().SequenceEqual(secondHash);
    }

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
            await EnsureMediaAttachmentSchemaAsync(db, cancellationToken);
            await EnsurePersonSchemaAsync(db, cancellationToken);
            await EnsurePlaceSchemaAsync(db, cancellationToken);
            await EnsureMediaThumbnailSchemaAsync(db, cancellationToken);
            await EnsureMediaPrimarySchemaAsync(db, cancellationToken);
            await EnsureMediaDateSchemaAsync(db, cancellationToken);
            await EnsureMediaTagSchemaAsync(db, cancellationToken);
            await EnsureWebsiteSchemaAsync(db, cancellationToken);
            await BackfillMediaThumbnailsAsync(db, cancellationToken);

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

                await EnsureMediaAttachmentSchemaAsync(probe, cancellationToken);
                await EnsurePersonSchemaAsync(probe, cancellationToken);
                await EnsurePlaceSchemaAsync(probe, cancellationToken);
                await EnsureMediaThumbnailSchemaAsync(probe, cancellationToken);
                await EnsureMediaPrimarySchemaAsync(probe, cancellationToken);
                await EnsureMediaDateSchemaAsync(probe, cancellationToken);
                await EnsureMediaTagSchemaAsync(probe, cancellationToken);
                await EnsureWebsiteSchemaAsync(probe, cancellationToken);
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

    private static async Task EnsureWebsiteSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS ""Websites"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Websites"" PRIMARY KEY AUTOINCREMENT,
    ""Url"" TEXT NOT NULL,
    ""Name"" TEXT NOT NULL DEFAULT '',
    ""PostDate"" TEXT NULL,
    ""Content"" TEXT NULL,
    ""OwnerSiteId"" INTEGER NULL,
    CONSTRAINT ""FK_Websites_Websites_OwnerSiteId"" FOREIGN KEY (""OwnerSiteId"") REFERENCES ""Websites"" (""Id"") ON DELETE SET NULL
);
CREATE INDEX IF NOT EXISTS ""IX_Websites_OwnerSiteId"" ON ""Websites"" (""OwnerSiteId"");
CREATE TABLE IF NOT EXISTS ""WebsiteAttachments"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_WebsiteAttachments"" PRIMARY KEY AUTOINCREMENT,
    ""WebsiteId"" INTEGER NOT NULL,
    ""LinkType"" INTEGER NOT NULL,
    ""TargetId"" INTEGER NOT NULL,
    ""Caption"" TEXT NULL,
    CONSTRAINT ""FK_WebsiteAttachments_Websites_WebsiteId"" FOREIGN KEY (""WebsiteId"") REFERENCES ""Websites"" (""Id"") ON DELETE CASCADE
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_WebsiteAttachments_WebsiteId_LinkType_TargetId""
    ON ""WebsiteAttachments"" (""WebsiteId"", ""LinkType"", ""TargetId"");";
        await command.ExecuteNonQueryAsync(cancellationToken);

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var columnsCommand = connection.CreateCommand())
        {
            columnsCommand.CommandText = "PRAGMA table_info(\"Websites\");";
            await using var reader = await columnsCommand.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                columns.Add(reader.GetString(1));
        }

        if (!columns.Contains("Name"))
        {
            await using var alterCommand = connection.CreateCommand();
            alterCommand.CommandText = "ALTER TABLE \"Websites\" ADD COLUMN \"Name\" TEXT NOT NULL DEFAULT '';";
            await alterCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        if (!columns.Contains("PostDate"))
        {
            await using var alterCommand = connection.CreateCommand();
            alterCommand.CommandText = "ALTER TABLE \"Websites\" ADD COLUMN \"PostDate\" TEXT NULL;";
            await alterCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using var backfillCommand = connection.CreateCommand();
        backfillCommand.CommandText = "UPDATE \"Websites\" SET \"Name\" = \"Url\" WHERE \"Name\" IS NULL OR TRIM(\"Name\") = '';";
        await backfillCommand.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EnsureMediaAttachmentSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"MediaAttachments\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                columns.Add(reader.GetString(1));
        }

        if (columns.Count == 0 || (columns.Contains("LinkType") && columns.Contains("TargetId")))
            return;

        if (!columns.Contains("PersonId") && !columns.Contains("FamilyId") && !columns.Contains("PlaceId") &&
            !columns.Contains("TargetId"))
            return;

        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = "ALTER TABLE \"MediaAttachments\" RENAME TO \"MediaAttachmentsLegacy\";";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"
CREATE TABLE ""MediaAttachments"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MediaAttachments"" PRIMARY KEY AUTOINCREMENT,
    ""MediaItemId"" INTEGER NOT NULL,
    ""LinkType"" INTEGER NOT NULL,
    ""TargetId"" INTEGER NOT NULL,
    ""Caption"" TEXT NULL,
    CONSTRAINT ""FK_MediaAttachments_MediaItems_MediaItemId"" FOREIGN KEY (""MediaItemId"") REFERENCES ""MediaItems"" (""Id"") ON DELETE CASCADE
);
CREATE UNIQUE INDEX ""IX_MediaAttachments_MediaItemId_LinkType_TargetId""
    ON ""MediaAttachments"" (""MediaItemId"", ""LinkType"", ""TargetId"");";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = @"
INSERT INTO ""MediaAttachments"" (""Id"", ""MediaItemId"", ""LinkType"", ""TargetId"", ""Caption"")
SELECT ""Id"", ""MediaItemId"", 0, ""PersonId"", ""Caption"" FROM ""MediaAttachmentsLegacy"" WHERE ""PersonId"" IS NOT NULL
UNION ALL
SELECT ""Id"" + 1000000000, ""MediaItemId"", 1, ""FamilyId"", ""Caption"" FROM ""MediaAttachmentsLegacy"" WHERE ""FamilyId"" IS NOT NULL
UNION ALL
SELECT ""Id"" + 2000000000, ""MediaItemId"", 2, ""PlaceId"", ""Caption"" FROM ""MediaAttachmentsLegacy"" WHERE ""PlaceId"" IS NOT NULL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = (SqliteTransaction)transaction;
            command.CommandText = "DROP TABLE \"MediaAttachmentsLegacy\";";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task EnsurePersonSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"People\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                columns.Add(reader.GetString(1));
        }

        foreach (var column in new[] { "Occupation", "Bio" })
        {
            if (!columns.Contains(column))
                continue;

            await using var command = connection.CreateCommand();
            command.CommandText = $"ALTER TABLE \"People\" DROP COLUMN \"{column}\";";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task EnsurePlaceSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"Places\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
                columns.Add(reader.GetString(1));
        }

        if (columns.Count == 0)
            return;

        var hasLegacyPlaceColumns = columns.Contains("Region") || columns.Contains("Country");
        if (hasLegacyPlaceColumns)
        {
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

            var regionExists = columns.Contains("Region");
            var countryExists = columns.Contains("Country");

            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = "ALTER TABLE \"Places\" RENAME TO \"PlacesLegacy\";";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = @"
CREATE TABLE ""Places"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_Places"" PRIMARY KEY AUTOINCREMENT,
    ""Name"" TEXT NOT NULL,
    ""Type"" INTEGER NOT NULL,
    ""OwnerPlaceId"" INTEGER NULL,
    ""Latitude"" REAL NULL,
    ""Longitude"" REAL NULL,
    ""Address"" TEXT NULL,
    ""Notes"" TEXT NULL,
    ""CreatedUtc"" TEXT NOT NULL,
    ""UpdatedUtc"" TEXT NOT NULL,
    CONSTRAINT ""FK_Places_Places_OwnerPlaceId"" FOREIGN KEY (""OwnerPlaceId"") REFERENCES ""Places"" (""Id"") ON DELETE CASCADE
);";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            var regionSql = regionExists ? "COALESCE(\"Region\", '')" : "''";
            var countrySql = countryExists ? "COALESCE(\"Country\", '')" : "''";
            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = $@"
INSERT INTO ""Places"" (
    ""Id"", ""Name"", ""Type"", ""OwnerPlaceId"", ""Latitude"", ""Longitude"", ""Notes"", ""CreatedUtc"", ""UpdatedUtc""
)
SELECT ""Id"",
       CASE
           WHEN TRIM({regionSql}) = '' AND TRIM({countrySql}) = '' THEN ""Name""
           WHEN TRIM({regionSql}) = '' THEN ""Name"" || ', ' || TRIM({countrySql})
           WHEN TRIM({countrySql}) = '' THEN ""Name"" || ', ' || TRIM({regionSql})
           ELSE ""Name"" || ', ' || TRIM({regionSql}) || ', ' || TRIM({countrySql})
       END,
       ""Type"", NULL, ""Latitude"", ""Longitude"", ""Notes"", ""CreatedUtc"", ""UpdatedUtc""
FROM ""PlacesLegacy"";";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var command = connection.CreateCommand())
            {
                command.Transaction = (SqliteTransaction)transaction;
                command.CommandText = "CREATE INDEX \"IX_Places_Name\" ON \"Places\" (\"Name\");\nDROP TABLE \"PlacesLegacy\";";
                await command.ExecuteNonQueryAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        else if (!columns.Contains("OwnerPlaceId"))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE \"Places\" ADD COLUMN \"OwnerPlaceId\" INTEGER NULL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        if (!hasLegacyPlaceColumns && !columns.Contains("Address"))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE \"Places\" ADD COLUMN \"Address\" TEXT NULL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task EnsureMediaThumbnailSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var hasThumbnail = false;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"MediaItems\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), "Thumbnail", StringComparison.OrdinalIgnoreCase))
                    hasThumbnail = true;
            }
        }

        if (!hasThumbnail)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE \"MediaItems\" ADD COLUMN \"Thumbnail\" BLOB NULL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task EnsureMediaDateSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var hasDateText = false;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"MediaItems\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), "DateText", StringComparison.OrdinalIgnoreCase))
                    hasDateText = true;
            }
        }

        if (!hasDateText)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE \"MediaItems\" ADD COLUMN \"DateText\" TEXT NULL;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task EnsureMediaTagSchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = @"
CREATE TABLE IF NOT EXISTS ""MediaTags"" (
    ""Id"" INTEGER NOT NULL CONSTRAINT ""PK_MediaTags"" PRIMARY KEY AUTOINCREMENT,
    ""MediaItemId"" INTEGER NOT NULL,
    ""Name"" TEXT NOT NULL,
    CONSTRAINT ""FK_MediaTags_MediaItems_MediaItemId"" FOREIGN KEY (""MediaItemId"") REFERENCES ""MediaItems"" (""Id"") ON DELETE CASCADE
);
CREATE UNIQUE INDEX IF NOT EXISTS ""IX_MediaTags_MediaItemId_Name"" ON ""MediaTags"" (""MediaItemId"", ""Name"");";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task EnsureMediaPrimarySchemaAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        var hasIsPrimary = false;
        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"MediaAttachments\");";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                if (string.Equals(reader.GetString(1), "IsPrimary", StringComparison.OrdinalIgnoreCase))
                    hasIsPrimary = true;
            }
        }

        if (!hasIsPrimary)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "ALTER TABLE \"MediaAttachments\" ADD COLUMN \"IsPrimary\" INTEGER NOT NULL DEFAULT 0;";
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private async Task BackfillMediaThumbnailsAsync(
        GenealogyDbContext db,
        CancellationToken cancellationToken)
    {
        var media = await db.MediaItems
            .Where(item => item.Type == MediaType.Image && item.Thumbnail == null)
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
