using System;
using System.Threading.Tasks;
using GeneStories.Application.Abstractions;
using GeneStories.Services;

namespace GeneStories.ViewModels;

/// <summary>
/// Shared flow for editing a caption on a media attachment from any record view.
/// </summary>
internal static class MediaCaptionEditing
{
    public static async Task<bool> EditAsync(
        int attachmentId,
        string mediaTitle,
        string targetLabel,
        string? currentCaption,
        IArchiveRepository repository,
        DialogService dialogs,
        Func<Task> refresh,
        ToastService? toasts = null)
    {
        if (attachmentId <= 0)
            return false;

        var subheading = string.IsNullOrWhiteSpace(targetLabel)
            ? mediaTitle
            : $"{mediaTitle} · {targetLabel}";
        var updated = await dialogs.ShowAttachmentCaptionEditorAsync("Edit caption", subheading, currentCaption);
        if (updated is null)
            return false;

        try
        {
            await repository.UpdateAttachmentCaptionAsync(
                attachmentId, string.IsNullOrWhiteSpace(updated) ? null : updated);
            await refresh();
            toasts?.Success("Caption updated");
            return true;
        }
        catch (Exception ex)
        {
            await dialogs.ShowErrorAsync("Could not update caption", ex.Message);
            return false;
        }
    }
}
