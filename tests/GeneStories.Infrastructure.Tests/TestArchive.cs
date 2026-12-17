using GeneStories.Application.Abstractions;
using GeneStories.Infrastructure;
using GeneStories.Infrastructure.Persistence;

namespace GeneStories.Infrastructure.Tests;

/// <summary>
/// Creates a disposable SQLite archive in a unique temporary folder.
/// </summary>
internal sealed class TestArchive : IAsyncDisposable
{
    private readonly SqliteArchiveService _service;

    private TestArchive(string directory, string path, ArchiveState state)
    {
        Directory = directory;
        Path = path;
        State = state;
        _service = new SqliteArchiveService(state, new NullThumbnailService());
        Repository = new SqliteArchiveRepository(state);
    }

    public string Directory { get; }
    public string Path { get; }
    public ArchiveState State { get; }
    public IArchiveService Service => _service;
    public IArchiveRepository Repository { get; }

    public static async Task<TestArchive> CreateAsync(CancellationToken cancellationToken = default)
    {
        var directory = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "GeneStories.Tests",
            Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(directory);

        var archive = new TestArchive(
            directory,
            System.IO.Path.Combine(directory, "archive.db"),
            new ArchiveState());

        var result = await archive._service.CreateAsync(
            archive.Path,
            "Test Archive",
            seedSample: false,
            cancellationToken);
        if (!result.Success)
        {
            await archive.DisposeAsync();
            throw new InvalidOperationException(result.Error);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return archive;
    }

    public ValueTask DisposeAsync()
    {
        _service.Close();

        try
        {
            System.IO.Directory.Delete(Directory, recursive: true);
        }
        catch
        {
            // Temporary test files are best-effort cleanup only.
        }

        return ValueTask.CompletedTask;
    }

    private sealed class NullThumbnailService : IThumbnailService
    {
        public byte[]? Create(string filePath) => null;
    }
}
