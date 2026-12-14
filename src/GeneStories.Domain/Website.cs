namespace GeneStories.Domain;

public class Website
{
    public int Id { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? PostDate { get; set; }
    public string? Content { get; set; }
    public int? OwnerSiteId { get; set; }
    public Website? OwnerSite { get; set; }
    public ICollection<Website> SubPages { get; set; } = new List<Website>();
    public ICollection<WebsiteAttachment> Attachments { get; set; } = new List<WebsiteAttachment>();
}
