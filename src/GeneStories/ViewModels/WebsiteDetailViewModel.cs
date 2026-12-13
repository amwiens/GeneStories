using CommunityToolkit.Mvvm.Input;

namespace GeneStories.ViewModels;

public sealed partial class WebsiteDetailViewModel : ViewModelBase
{
    private readonly LibraryViewModel _library;
    private readonly Action _back;

    public WebsiteDetailViewModel(LibraryViewModel library, Action back)
    {
        _library = library;
        _back = back;
    }

    public LibraryViewModel Library => _library;

    [RelayCommand]
    private void GoBack() => _back();
}

public sealed partial class WebsiteSubPageDetailViewModel : ViewModelBase
{
    private readonly LibraryViewModel _library;

    public WebsiteSubPageDetailViewModel(LibraryViewModel library)
    {
        _library = library;
    }

    public LibraryViewModel Library => _library;

    [RelayCommand]
    private void GoBack()
    {
        var ownerId = Library.WebsiteEditor?.Website.OwnerSiteId;
        if (ownerId.HasValue)
            Library.OpenWebsiteById(ownerId.Value);
        else
            Library.CloseWebsiteDetails();
    }
}

public sealed partial class WebsiteAttachmentsViewModel : ViewModelBase
{
    private readonly LibraryViewModel _library;
    private readonly Action _back;

    public WebsiteAttachmentsViewModel(LibraryViewModel library, Action back)
    {
        _library = library;
        _back = back;
    }

    public LibraryViewModel Library => _library;

    [RelayCommand]
    private void GoBack() => _back();
}
