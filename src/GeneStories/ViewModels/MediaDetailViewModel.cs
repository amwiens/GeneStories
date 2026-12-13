using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace GeneStories.ViewModels;

public sealed partial class MediaDetailViewModel : ViewModelBase
{
    private readonly Action _back;

    public MediaDetailViewModel(LibraryViewModel library, Action back)
    {
        Library = library;
        _back = back;
    }

    public LibraryViewModel Library { get; }

    [RelayCommand]
    private void GoBack()
    {
        Library.CloseDetails();
        _back();
    }
}
