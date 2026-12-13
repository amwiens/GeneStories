namespace GeneStories.Models;

public class ArchiveInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = "My Family Archive";
    public string? Description { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
