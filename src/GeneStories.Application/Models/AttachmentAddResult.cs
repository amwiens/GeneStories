namespace GeneStories.Application.Models;

/// <summary>
/// Describes what happened when a media attachment was submitted.
/// </summary>
public enum AttachmentAddResult
{
    Added,
    AlreadyLinked,
    PrimaryUpdated,
}
