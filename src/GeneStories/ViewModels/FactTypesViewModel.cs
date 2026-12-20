using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

/// <summary>
/// Lists the archive's fact types and lets them be added, edited and deleted.
/// </summary>
public partial class FactTypesViewModel : ViewModelBase, IArchivePage
{
    private readonly IArchiveService _archive;
    private readonly IArchiveRepository _repository;
    private readonly DialogService _dialogs;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;

    private List<FactType> _allFactTypes = new();

    public FactTypesViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        DialogService dialogs,
        ToastService toasts,
        ArchiveEvents events)
    {
        _archive = archive;
        _repository = repository;
        _dialogs = dialogs;
        _toasts = toasts;
        _events = events;
    }

    public ObservableCollection<FactType> FactTypes { get; } = new();

    public IReadOnlyList<FactTypeFilterOption> RecordTypeFilters => OptionLists.FactTypeFilters;

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial FactTypeFilterOption SelectedRecordTypeFilter { get; set; } = FactTypeFilterOption.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(CanEditSelection))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelection))]
    public partial FactType? SelectedFactType { get; set; }

    [ObservableProperty]
    public partial bool IsLoading { get; set; }

    [ObservableProperty]
    public partial bool HasResults { get; set; }

    [ObservableProperty]
    public partial string ResultSummary { get; set; } = "No fact types yet";

    [ObservableProperty]
    public partial string EmptyTitle { get; set; } = "No fact types yet";

    [ObservableProperty]
    public partial string EmptyMessage { get; set; } =
        "Add the events you record for people and families, such as births or marriages.";

    public bool HasSelection => SelectedFactType is not null;
    public bool CanEditSelection => HasSelection;
    public bool CanDeleteSelection => SelectedFactType is { IsBuiltIn: false };

    public async Task LoadAsync()
    {
        if (!_archive.IsOpen)
            return;

        IsLoading = true;
        var selectedId = SelectedFactType?.Id;
        try
        {
            var data = await _repository.GetFactTypesPageAsync();
            _allFactTypes = data.FactTypes.ToList();
            ApplyFilter();

            SelectedFactType = selectedId is { } id
                ? FactTypes.FirstOrDefault(factType => factType.Id == id) ?? FactTypes.FirstOrDefault()
                : FactTypes.FirstOrDefault();
        }
        finally
        {
            IsLoading = false;
        }
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    partial void OnSelectedRecordTypeFilterChanged(FactTypeFilterOption value) => ApplyFilter();

    /// <summary>
    /// Applies the search text and record-type filter to the loaded definitions.
    /// </summary>
    private void ApplyFilter()
    {
        var query = SearchText.Trim();
        var recordType = SelectedRecordTypeFilter?.Type;
        var matches = _allFactTypes
            .Where(factType => recordType is null || factType.RecordType == recordType.Value)
            .Where(factType => string.IsNullOrWhiteSpace(query) ||
                factType.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                factType.Abbreviation.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                factType.GedcomTag.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                factType.Sentence.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var selectedId = SelectedFactType?.Id;
        FactTypes.Clear();
        foreach (var factType in matches)
            FactTypes.Add(factType);

        if (selectedId is { } id && !FactTypes.Any(factType => factType.Id == id))
            SelectedFactType = FactTypes.FirstOrDefault();

        HasResults = FactTypes.Count > 0;
        ResultSummary = string.IsNullOrWhiteSpace(query)
            ? FactTypes.Count == 1 ? "1 fact type" : $"{FactTypes.Count} fact types"
            : FactTypes.Count == 1 ? "1 match" : $"{FactTypes.Count} matches";

        if (_allFactTypes.Count == 0)
        {
            EmptyTitle = "No fact types yet";
            EmptyMessage = "Add the events you record for people and families, such as births or marriages.";
        }
        else
        {
            EmptyTitle = "No matches";
            EmptyMessage = $"No fact type matches \"{query}\". Try another spelling or clear the search.";
        }
    }

    [RelayCommand]
    private async Task AddFactTypeAsync()
    {
        var editor = new FactTypeEditorViewModel(null);
        if (!await _dialogs.ShowFactTypeEditorAsync(editor))
            return;

        await SaveEditorAsync(editor);
    }

    [RelayCommand]
    private async Task EditFactTypeAsync()
    {
        if (SelectedFactType is null)
            return;

        var factType = _allFactTypes.FirstOrDefault(candidate => candidate.Id == SelectedFactType.Id)
            ?? SelectedFactType;
        var editor = new FactTypeEditorViewModel(factType);
        if (!await _dialogs.ShowFactTypeEditorAsync(editor))
            return;

        await SaveEditorAsync(editor);
    }

    /// <summary>
    /// Persists an editor result, guarding against duplicate names for the same record type.
    /// </summary>
    private async Task SaveEditorAsync(FactTypeEditorViewModel editor)
    {
        if (!editor.CanSave)
        {
            _toasts.Error("Check this fact type", editor.ValidationMessage);
            return;
        }

        try
        {
            var factType = editor.Id is { } id
                ? _allFactTypes.FirstOrDefault(candidate => candidate.Id == id) ?? new FactType { Id = id }
                : new FactType();

            editor.ApplyTo(factType);

            var duplicateExists = _allFactTypes.Any(existing =>
                existing.Id != factType.Id &&
                existing.RecordType == factType.RecordType &&
                string.Equals(existing.Name.Trim(), factType.Name, StringComparison.OrdinalIgnoreCase));
            if (duplicateExists ||
                await _repository.FactTypeNameExistsAsync(factType.RecordType, factType.Name, factType.Id))
            {
                _toasts.Show(
                    "Fact type already exists",
                    $"{factType.RecordTypeLabel} fact type \"{factType.Name}\" already exists. No changes were saved.");
                return;
            }

            var savedId = await _repository.SaveFactTypeAsync(factType);

            // Keep the saved definition visible even if the old filter excluded it.
            if (SelectedRecordTypeFilter.Type is { } filterType && filterType != factType.RecordType)
                SelectedRecordTypeFilter = FactTypeFilterOption.All;

            SelectedFactType = null;
            await LoadAsync();
            SelectedFactType = FactTypes.FirstOrDefault(candidate => candidate.Id == savedId) ?? SelectedFactType;
            _toasts.Success(editor.IsNew ? "Fact type added" : "Fact type saved", factType.Name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not save fact type", ex.Message);
        }
    }

    [RelayCommand]
    private async Task DeleteFactTypeAsync()
    {
        if (SelectedFactType is null)
            return;

        if (SelectedFactType.IsBuiltIn)
        {
            _toasts.Show("Built-in fact type", "Built-in fact types can't be deleted.");
            return;
        }

        var factType = SelectedFactType;
        var confirmed = await _dialogs.ConfirmAsync(
            "Delete fact type?",
            $"{factType.Name} will be removed from the list of available events. This cannot be undone.",
            "Delete fact type",
            destructive: true);
        if (!confirmed)
            return;

        try
        {
            await _repository.DeleteFactTypeAsync(factType.Id);

            SelectedFactType = null;
            await LoadAsync();
            _toasts.Success("Fact type deleted", factType.Name);
            _events.NotifyChanged();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not delete fact type", ex.Message);
        }
    }
}
