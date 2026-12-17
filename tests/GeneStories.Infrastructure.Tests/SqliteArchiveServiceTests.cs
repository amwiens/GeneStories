using GeneStories.Application.Abstractions;
using GeneStories.Infrastructure;
using GeneStories.Infrastructure.Persistence;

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

    private sealed class NullThumbnailService : IThumbnailService
    {
        public byte[]? Create(string filePath) => null;
    }
}
