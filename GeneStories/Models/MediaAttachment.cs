using System.ComponentModel.DataAnnotations.Schema;

namespace GeneStories.Models;

public class MediaAttachment
{
    public int Id { get; set; }

    public int MediaItemId { get; set; }
    public MediaItem? MediaItem { get; set; }

    public MediaLinkType LinkType { get; set; }
    public int TargetId { get; set; }

    public bool IsPrimary { get; set; }
    public string? Caption { get; set; }

    [NotMapped]
    public string TargetLabel { get; set; } = "Unlinked item";

    [NotMapped]
    public string TargetKind => LinkType switch
    {
        MediaLinkType.Person => "Person",
        MediaLinkType.Family => "Family",
        MediaLinkType.Place => "Place",
        _ => "Unlinked",
    };
}
