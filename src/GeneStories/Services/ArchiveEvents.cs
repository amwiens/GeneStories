namespace GeneStories.Services;

/// <summary>
/// Lightweight pub/sub so pages can tell the shell that counts or summaries changed.
/// </summary>
public sealed class ArchiveEvents
{
    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
