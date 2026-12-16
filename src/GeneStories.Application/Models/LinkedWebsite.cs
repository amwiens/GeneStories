namespace GeneStories.Application.Models;

/// <summary>
/// A website record linked to a person, family or place, prepared for a detail page.
/// </summary>
public sealed record LinkedWebsite(
    int WebsiteId,
    string Name,
    string Url,
    string? Caption,
    string? PostDate,
    bool IsSubPage)
{
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Url : Name.Trim();

    public string UrlLabel => Url;

    public string CaptionLabel => HasCaption ? Caption!.Trim() : "No note";

    public string KindLabel => IsSubPage ? "Subpage" : "Website";

    public bool HasCaption => !string.IsNullOrWhiteSpace(Caption);

    public bool HasPostDate => !string.IsNullOrWhiteSpace(PostDate);

    public string PostDateLabel => HasPostDate ? PostDate!.Trim() : string.Empty;
}
