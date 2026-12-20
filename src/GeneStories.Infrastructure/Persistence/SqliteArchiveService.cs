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
