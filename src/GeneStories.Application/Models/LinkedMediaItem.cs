using System.Globalization;

namespace GeneStories.Application.Models;

/// <summary>
/// A media item linked to a record, prepared for a detail page.
/// </summary>
public sealed record LinkedMediaItem(
    int MediaItemId,
    string Title,
    string? Caption,
    string? DateText,
    string TypeLabel,
    string FileName,
    byte[]? Thumbnail,
    int AttachmentId = 0)
{
    /// <summary>
    /// Uses the attachment caption when one was supplied, otherwise the media title.
    /// </summary>
    public string DisplayLabel => string.IsNullOrWhiteSpace(Caption) ? Title : Caption!.Trim();

    public string DateLabel => DateText?.Trim() ?? string.Empty;

    public bool HasDateText => DateLabel.Length > 0;

    public bool HasThumbnail => Thumbnail is { Length: > 0 };

    /// <summary>
    /// Orders dated media before undated media. Parseable dates sort chronologically,
    /// other nonblank dates follow them, and items with no date go last.
    /// </summary>
    public static int DateSortBucket(string? dateText)
    {
        if (string.IsNullOrWhiteSpace(dateText))
            return 2;
        return TryParseDate(dateText, out _)
            ? 0
            : 1;
    }

    public static DateTime DateSortValue(string? dateText) =>
        !string.IsNullOrWhiteSpace(dateText) && TryParseDate(dateText, out var date)
            ? date.Date
            : DateTime.MaxValue;

    private static bool TryParseDate(string dateText, out DateTime date) =>
        DateTime.TryParse(dateText, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out date) ||
        DateTime.TryParse(dateText, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out date);
}
