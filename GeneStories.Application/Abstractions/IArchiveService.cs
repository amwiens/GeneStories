using GeneStories.Application.Models;

namespace GeneStories.Application.Abstractions;

/// <summary>
/// Owns the currently open archive file: creation, opening, closing,
/// backups, statistics and the on-disk media library.
/// </summary>
public interface IArchiveService
{
    bool IsOpen { get; }
    string? CurrentPath { get; }
    string? ArchiveName { get; }
    string DatabaseName { get; }
    string? LibraryDirectory { get; }

    Task<OperationResult> CreateAsync(
        string path,
        string archiveName,
        bool seedSample,
        CancellationToken cancellationToken = default);

    Task<OperationResult> OpenAsync(string path, CancellationToken cancellationToken = default);

    void Close();

    Task<ArchiveStats> GetStatsAsync(CancellationToken cancellationToken = default);

    Task<bool> RenameAsync(string name, CancellationToken cancellationToken = default);

    Task<OperationResult> BackupAsync(string destinationPath, CancellationToken cancellationToken = default);

    Task<string> StoreMediaFileAsync(string sourcePath, CancellationToken cancellationToken = default);
}
