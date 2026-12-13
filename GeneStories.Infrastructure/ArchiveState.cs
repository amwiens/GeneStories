namespace GeneStories.Infrastructure;

/// <summary>
/// Shared mutable state describing which archive file is currently open.
/// Registered as a singleton and shared by the archive service and repository.
/// </summary>
public sealed class ArchiveState
{
    private readonly object _gate = new();

    public string? CurrentPath { get; private set; }
    public string? ArchiveName { get; private set; }

    public bool IsOpen => CurrentPath is not null;

    public string DatabaseName => CurrentPath is null
        ? string.Empty
        : Path.GetFileNameWithoutExtension(CurrentPath);

    public void SetOpen(string path, string? archiveName)
    {
        lock (_gate)
        {
            CurrentPath = path;
            ArchiveName = archiveName;
        }
    }

    public void SetArchiveName(string archiveName)
    {
        lock (_gate)
        {
            ArchiveName = archiveName;
        }
    }

    public void Close()
    {
        lock (_gate)
        {
            CurrentPath = null;
            ArchiveName = null;
        }
    }
}
