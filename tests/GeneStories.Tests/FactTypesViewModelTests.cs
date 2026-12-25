using GeneStories.Application.Abstractions;
using GeneStories.Application.Models;
using GeneStories.Domain;
using GeneStories.Services;
using GeneStories.ViewModels;

namespace GeneStories.Tests;

public class FactTypesViewModelTests
{
    [Fact]
    public async Task LoadAsync_SelectedBuiltInFactTypeCanBeEditedButNotDeleted()
    {
        var builtIn = new FactType { Id = 1, Name = "Birth", IsBuiltIn = true };
        var viewModel = CreateViewModel([builtIn]);
        var archive = (FakeArchiveService)GetField(viewModel, "_archive");

        archive.IsOpen = true;

        await viewModel.LoadAsync();

        Assert.Same(builtIn, viewModel.SelectedFactType);
        Assert.True(viewModel.HasSelection);
        Assert.True(viewModel.CanEditSelection);
        Assert.False(viewModel.CanDeleteSelection);
    }

    [Fact]
    public async Task LoadAsync_SelectedCustomFactTypeCanBeEditedAndDeleted()
    {
        var custom = new FactType { Id = 2, Name = "Custom", IsBuiltIn = false };
        var viewModel = CreateViewModel([custom]);
        var archive = (FakeArchiveService)GetField(viewModel, "_archive");

        archive.IsOpen = true;

        await viewModel.LoadAsync();

        Assert.Same(custom, viewModel.SelectedFactType);
        Assert.True(viewModel.CanEditSelection);
        Assert.True(viewModel.CanDeleteSelection);
    }

    private static FactTypesViewModel CreateViewModel(IEnumerable<FactType> factTypes)
    {
        return new FactTypesViewModel(
            new FakeArchiveService(),
            new FakeRepository(factTypes),
            new DialogService(),
            new ToastService(),
            new ArchiveEvents());
    }

    private static object GetField(object instance, string name) =>
        instance.GetType()
            .GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(instance)!;

    private sealed class FakeArchiveService : IArchiveService
    {
        public bool IsOpen { get; set; }
        public string? CurrentPath => "archive.db";
        public string? ArchiveName => "Test";
        public string DatabaseName => "archive";
        public string? LibraryDirectory => null;
        public void Close() => IsOpen = false;
        public Task<OperationResult> CreateAsync(string path, string archiveName, bool seedSample, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Ok());
        public Task<OperationResult> OpenAsync(string path, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Ok());
        public Task<ArchiveStats> GetStatsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new ArchiveStats(0, 0, 0, 0, 0, 0));
        public Task<bool> RenameAsync(string name, CancellationToken cancellationToken = default) => Task.FromResult(true);
        public Task<OperationResult> BackupAsync(string destinationPath, CancellationToken cancellationToken = default) => Task.FromResult(OperationResult.Ok());
    }

    private sealed class FakeRepository(IEnumerable<FactType> factTypes) : IArchiveRepository
    {
        private readonly List<FactType> _factTypes = factTypes.ToList();

        public Task<FactTypesPageData> GetFactTypesPageAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new FactTypesPageData(_factTypes));

        public Task<int> SaveFactTypeAsync(FactType factType, CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task DeleteFactTypeAsync(int factTypeId, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<GenealogyEvent>> GetEventsAsync(FactRecordType ownerType, int ownerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GenealogyEvent>>(Array.Empty<GenealogyEvent>());
        public Task<int> SaveEventAsync(GenealogyEvent genealogyEvent, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteEventAsync(int eventId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> FactTypeNameExistsAsync(FactRecordType recordType, string name, int? exceptId = null, CancellationToken cancellationToken = default) => Task.FromResult(false);

        public Task<DashboardData> GetDashboardAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PeoplePageData> GetPeoplePageAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<FamiliesPageData> GetFamiliesPageAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<PlacesPageData> GetPlacesPageAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<LibraryData> GetLibraryAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> SavePersonAsync(Person person, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeletePersonAsync(int personId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> SaveFamilyAsync(Family family, IReadOnlyList<FamilyChildLink> children, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteFamilyAsync(int familyId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> SavePlaceAsync(Place place, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeletePlaceAsync(int placeId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> MediaPathExistsAsync(string path, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> AddMediaAsync(MediaItem item, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateMediaAsync(MediaItem item, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteMediaAsync(int mediaItemId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AttachmentAddResult> AddAttachmentAsync(MediaAttachment attachment, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<int> AddWebsiteAsync(Website website, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateWebsiteAsync(Website website, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task DeleteWebsiteAsync(int websiteId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> WebsiteUrlExistsAsync(string url, int? exceptId = null, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> AddWebsiteAttachmentAsync(WebsiteAttachment attachment, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task RemoveWebsiteAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task RemoveAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task TogglePrimaryAttachmentAsync(int attachmentId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task UpdateAttachmentCaptionAsync(int attachmentId, string? caption, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task AddTagAsync(int mediaItemId, string name, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task RemoveTagAsync(int tagId, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }
}
