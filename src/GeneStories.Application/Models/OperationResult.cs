namespace GeneStories.Application.Models;

/// <summary>
/// The outcome of an operation that can fail for a user-facing reason.
/// </summary>
public sealed record OperationResult(bool Success, string? Error = null)
{
    public static OperationResult Ok() => new(true);

    public static OperationResult Fail(string error) => new(false, error);
}
