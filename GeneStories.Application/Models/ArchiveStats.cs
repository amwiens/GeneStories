namespace GeneStories.Application.Models;

/// <summary>
/// High-level counts used by the shell and the dashboard.
/// </summary>
public sealed record ArchiveStats(int People, int Families, int Places, int Media, int Children, int Photos);
