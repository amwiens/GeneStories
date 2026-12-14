namespace GeneStories.Application.Models;

/// <summary>
/// A media item linked to a person, prepared for the people page.
/// </summary>
public sealed record PersonMediaLink(
    int MediaItemId,
    string Title,
    string? Caption,
    string? DateText,
    string TypeLabel,
    string FileName,
    byte[]? Thumbnail)
{
    /// <summary>
    /// Uses the attachment caption when one was supplied, otherwise the media title.
    /// </summary>
    public string DisplayLabel => string.IsNullOrWhiteSpace(Caption) ? Title : Caption!.Trim();

    public string DateLabel => DateText?.Trim() ?? string.Empty;

    public bool HasDateText => DateLabel.Length > 0;

    public bool HasThumbnail => Thumbnail is { Length: > 0 };
}
