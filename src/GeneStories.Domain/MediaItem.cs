using System.ComponentModel.DataAnnotations.Schema;
using System.IO;

namespace GeneStories.Domain;

public class MediaItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Content { get; set; }
    public string? DateText { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public MediaType Type { get; set; } = MediaType.Image;
    public byte[]? Thumbnail { get; set; }
    public DateTime AddedUtc { get; set; } = DateTime.UtcNow;

    public ICollection<MediaAttachment> Attachments { get; set; } = new List<MediaAttachment>();

    public ICollection<MediaTag> Tags { get; set; } = new List<MediaTag>();

    [NotMapped]
    public string FileName
    {
        get
        {
            try { return Path.GetFileName(FilePath); }
            catch { return FilePath; }
        }
    }

    [NotMapped]
    public string ExtensionLabel
    {
        get
        {
            try
            {
                var extension = Path.GetExtension(FilePath).TrimStart('.');
                return string.IsNullOrWhiteSpace(extension) ? "FILE" : extension.ToUpperInvariant();
            }
            catch
            {
                return "FILE";
            }
        }
    }

    [NotMapped]
    public bool FileExists
    {
        get
        {
            try { return File.Exists(FilePath); }
            catch { return false; }
        }
    }

    [NotMapped]
    public string TypeLabel => Type switch
    {
        MediaType.Image => "Photograph",
        MediaType.Document => "Document",
        MediaType.Audio => "Audio",
        MediaType.Video => "Video",
        _ => "Other",
    };
}
