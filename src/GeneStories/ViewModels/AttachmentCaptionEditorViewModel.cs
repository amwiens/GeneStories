using CommunityToolkit.Mvvm.ComponentModel;

namespace GeneStories.ViewModels;

public sealed partial class AttachmentCaptionEditorViewModel : ObservableObject
{
    public AttachmentCaptionEditorViewModel(string heading, string subheading, string? caption)
    {
        Heading = heading;
        Subheading = subheading;
        Caption = caption ?? string.Empty;
    }

    public string Heading { get; }
    public string Subheading { get; }

    [ObservableProperty]
    public partial string Caption { get; set; }
}
