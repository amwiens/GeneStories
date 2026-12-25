using GeneStories.Application.Models;
using GeneStories.Domain;

namespace GeneStories.Application.Abstractions;

/// <summary>
/// Read and write access to the records stored in the open archive.
/// </summary>
public interface IArchiveRepository
{
    Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default);

    Task<PeoplePageData> GetPeoplePageAsync(CancellationToken cancellationToken = default);

    Task<FamiliesPageData> GetFamiliesPageAsync(CancellationToken cancellationToken = default);

    Task<PlacesPageData> GetPlacesPageAsync(CancellationToken cancellationToken = default);

    Task<LibraryData> GetLibraryAsync(CancellationToken cancellationToken = default);

    Task<FactTypesPageData> GetFactTypesPageAsync(CancellationToken cancellationToken = default);

    Task<int> SaveFactTypeAsync(FactType factType, CancellationToken cancellationToken = default);

    Task DeleteFactTypeAsync(int factTypeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GenealogyEvent>> GetEventsAsync(
        FactRecordType ownerType,
        int ownerId,
        CancellationToken cancellationToken = default);

    Task<int> SaveEventAsync(GenealogyEvent genealogyEvent, CancellationToken cancellationToken = default);

    Task DeleteEventAsync(int eventId, CancellationToken cancellationToken = default);

    Task<bool> FactTypeNameExistsAsync(
        FactRecordType recordType,
        string name,
        int? exceptId = null,
        CancellationToken cancellationToken = default);

    Task<int> SavePersonAsync(Person person, CancellationToken cancellationToken = default);

    Task DeletePersonAsync(int personId, CancellationToken cancellationToken = default);

    Task<int> SaveFamilyAsync(
        Family family,
        IReadOnlyList<FamilyChildLink> children,
        CancellationToken cancellationToken = default);

    Task DeleteFamilyAsync(int familyId, CancellationToken cancellationToken = default);

    Task<int> SavePlaceAsync(Place place, CancellationToken cancellationToken = default);

    Task DeletePlaceAsync(int placeId, CancellationToken cancellationToken = default);

    Task<bool> MediaPathExistsAsync(string path, CancellationToken cancellationToken = default);

    Task<int> AddMediaAsync(MediaItem item, CancellationToken cancellationToken = default);

    Task UpdateMediaAsync(MediaItem item, CancellationToken cancellationToken = default);

    Task DeleteMediaAsync(int mediaItemId, CancellationToken cancellationToken = default);

    Task<AttachmentAddResult> AddAttachmentAsync(
        MediaAttachment attachment,
        CancellationToken cancellationToken = default);

    Task<int> AddWebsiteAsync(Website website, CancellationToken cancellationToken = default);

    Task UpdateWebsiteAsync(Website website, CancellationToken cancellationToken = default);

    Task DeleteWebsiteAsync(int websiteId, CancellationToken cancellationToken = default);

    Task<bool> WebsiteUrlExistsAsync(string url, int? exceptId = null, CancellationToken cancellationToken = default);

    Task<bool> AddWebsiteAttachmentAsync(WebsiteAttachment attachment, CancellationToken cancellationToken = default);

    Task RemoveWebsiteAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);

    Task RemoveAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);

    Task TogglePrimaryAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default);

    Task UpdateAttachmentCaptionAsync(int attachmentId, string? caption, CancellationToken cancellationToken = default);

    Task AddTagAsync(int mediaItemId, string name, CancellationToken cancellationToken = default);

    Task RemoveTagAsync(int tagId, CancellationToken cancellationToken = default);
}
