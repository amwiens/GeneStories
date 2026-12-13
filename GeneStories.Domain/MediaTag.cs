namespace GeneStories.Domain;

public class MediaTag
{
    public int Id { get; set; }

    public int MediaItemId { get; set; }
    public MediaItem? MediaItem { get; set; }

    public string Name { get; set; } = string.Empty;
}
