using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed partial class WebsiteCardViewModel : ObservableObject
{
    private readonly Action<WebsiteCardViewModel> _open;

    public WebsiteCardViewModel(Website website, Action<WebsiteCardViewModel> open)
    {
        Website = website;
        _open = open;
    }

    public Website Website { get; }
    public int Id => Website.Id;
    public string Url => Website.Url;
    public string DisplayName => string.IsNullOrWhiteSpace(Website.Name) ? Website.Url : Website.Name;
    public string ContentSummary => string.IsNullOrWhiteSpace(Website.Content) ? "No content" : Website.Content!;
    public string KindLabel => Website.OwnerSiteId.HasValue ? "Subpage" : "Website";
    public bool IsMainWebsite => Website.OwnerSiteId is null;
    public int SubPageCount => Website.SubPages.Count;
    public string SubPageSummary => SubPageCount == 1 ? "1 subpage" : $"{SubPageCount} subpages";

    [RelayCommand]
    private void Open() => _open(this);
}

public sealed partial class WebsiteAttachmentViewModel : ObservableObject
{
    private readonly Func<WebsiteAttachmentViewModel, Task> _remove;

    public WebsiteAttachmentViewModel(WebsiteAttachment attachment, Func<WebsiteAttachmentViewModel, Task> remove)
    {
        Attachment = attachment;
        _remove = remove;
    }

    public WebsiteAttachment Attachment { get; }
    public string TargetLabel => Attachment.TargetLabel;
    public string TargetKind => Attachment.TargetKind;
    public string Caption => string.IsNullOrWhiteSpace(Attachment.Caption) ? "No note" : Attachment.Caption!;

    [RelayCommand]
    private Task RemoveAsync() => _remove(this);
}

public sealed partial class LinkedWebsiteViewModel : ObservableObject
{
    private readonly Func<LinkedWebsiteViewModel, Task> _open;

    public LinkedWebsiteViewModel(LinkedWebsite website, Func<LinkedWebsiteViewModel, Task> open)
    {
        Website = website;
        _open = open;
    }

    public LinkedWebsite Website { get; }
    public string DisplayName => Website.DisplayName;
    public string Url => Website.UrlLabel;
    public string CaptionLabel => Website.CaptionLabel;
    public string KindLabel => Website.KindLabel;
    public bool HasCaption => Website.HasCaption;

    [RelayCommand]
    private Task OpenAsync() => _open(this);
}

public sealed partial class WebsiteEditorViewModel : ObservableObject
{
    public WebsiteEditorViewModel(
        Website website,
        Func<WebsiteCardViewModel, Task> openSubPage,
        Func<WebsiteAttachmentViewModel, Task> removeAttachment,
        Action<WebsiteCardViewModel> openWebsite)
    {
        Website = website;
        OpenSubPage = openSubPage;
        Attachments = new ObservableCollection<WebsiteAttachmentViewModel>(
            website.Attachments.Select(attachment => new WebsiteAttachmentViewModel(attachment, removeAttachment)));
        SubPages = new ObservableCollection<WebsiteCardViewModel>(
            website.SubPages.Select(subPage => new WebsiteCardViewModel(subPage, openWebsite)));
        SelectedAttachmentKind = OptionLists.AttachmentKinds[0];
        SelectedPerson = PersonOption.None;
        SelectedFamily = FamilyOption.None;
        SelectedPlace = PlaceOption.None;
        SelectedPlaceDetail = PlaceOption.None;
        SelectedMedia = MediaOption.None;
        Url = website.Url;
        Name = website.Name;
        PostDate = website.PostDate ?? string.Empty;
        Content = website.Content ?? string.Empty;
    }

    public Website Website { get; }
    public int Id => Website.Id;
    public bool IsNew => Id == 0;
    public string DisplayName => string.IsNullOrWhiteSpace(Website.Name) ? Website.Url : Website.Name;
    public string DisplayUrl => Website.Url;
    public string DisplayPostDate => string.IsNullOrWhiteSpace(Website.PostDate) ? "No post date recorded." : Website.PostDate;
    public string DisplayContent => string.IsNullOrWhiteSpace(Website.Content) ? "No content recorded." : Website.Content;
    public bool IsSubPage => Website.OwnerSiteId.HasValue;
    public string OwnerSiteLabel => Website.OwnerSite is null
        ? string.Empty
        : string.IsNullOrWhiteSpace(Website.OwnerSite.Name) ? Website.OwnerSite.Url : Website.OwnerSite.Name;

    public void ResetDetails()
    {
        Url = Website.Url;
        Name = Website.Name;
        PostDate = Website.PostDate ?? string.Empty;
        Content = Website.Content ?? string.Empty;
    }
    public ObservableCollection<WebsiteAttachmentViewModel> Attachments { get; }
    public ObservableCollection<WebsiteCardViewModel> SubPages { get; }
    public Func<WebsiteCardViewModel, Task> OpenSubPage { get; }
    public IReadOnlyList<AttachmentKindOption> AttachmentKinds => OptionLists.AttachmentKinds;
    public List<PersonOption> PersonTargets { get; set; } = new() { PersonOption.None };
    public List<FamilyOption> FamilyTargets { get; set; } = new() { FamilyOption.None };
    public List<PlaceOption> PlaceTargets { get; set; } = new() { PlaceOption.None };
    public List<PlaceOption> PlaceDetailTargets { get; set; } = new() { PlaceOption.None };
    public List<MediaOption> MediaTargets { get; set; } = new() { MediaOption.None };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    public partial string Url { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(DisplayName))]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string PostDate { get; set; }

    [ObservableProperty]
    public partial string Content { get; set; }

    [ObservableProperty]
    public partial string AttachmentCaption { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPersonTarget))]
    [NotifyPropertyChangedFor(nameof(ShowFamilyTarget))]
    [NotifyPropertyChangedFor(nameof(ShowPlaceTarget))]
    [NotifyPropertyChangedFor(nameof(ShowPlaceDetailTarget))]
    [NotifyPropertyChangedFor(nameof(ShowMediaTarget))]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial AttachmentKindOption SelectedAttachmentKind { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PersonOption SelectedPerson { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial FamilyOption SelectedFamily { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PlaceOption SelectedPlace { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial PlaceOption SelectedPlaceDetail { get; set; } = PlaceOption.None;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanAttach))]
    public partial MediaOption SelectedMedia { get; set; } = MediaOption.None;

    public bool CanSave => !string.IsNullOrWhiteSpace(Url) && !string.IsNullOrWhiteSpace(Name);
    public bool CanAttach => SelectedAttachmentKind?.Key switch
    {
        "person" => SelectedPerson.Value is not null,
        "family" => SelectedFamily.Value is not null,
        "place" => SelectedPlace.Value is not null,
        "placeDetail" => SelectedPlaceDetail.Value is not null,
        "media" => SelectedMedia.Value is not null,
        _ => false,
    };
    public bool ShowPersonTarget => SelectedAttachmentKind?.Key == "person";
    public bool ShowFamilyTarget => SelectedAttachmentKind?.Key == "family";
    public bool ShowPlaceTarget => SelectedAttachmentKind?.Key == "place";
    public bool ShowPlaceDetailTarget => SelectedAttachmentKind?.Key == "placeDetail";
    public bool ShowMediaTarget => SelectedAttachmentKind?.Key == "media";
    public string AttachmentSummary => Attachments.Count switch
    {
        0 => "Not linked to anyone yet",
        1 => "Linked to 1 record",
        _ => $"Linked to {Attachments.Count} records",
    };
    public bool HasAttachments => Attachments.Count > 0;
    public bool HasSubPages => SubPages.Count > 0;
    public string SubPageSummary => SubPages.Count switch
    {
        0 => "No subpages yet",
        1 => "1 subpage",
        _ => $"{SubPages.Count} subpages",
    };
}
