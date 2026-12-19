using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public sealed partial class ChildOrderItemViewModel : ObservableObject
{
    public ChildOrderItemViewModel(FamilyChild child)
    {
        ChildId = child.ChildId;
        Relationship = child.Relationship;
        ChildName = child.Child?.FullName ?? child.ChildName;
        RelationshipLabel = child.RelationshipLabel;
        Initials = child.Child?.Initials ?? "?";
        Lifespan = child.Child?.Lifespan ?? "Dates unknown";
        BirthDateLabel = FormatDate("Born", child.Child?.BirthDate);
        DeathDateLabel = FormatDate("Died", child.Child?.DeathDate);
    }

    public int ChildId { get; }
    public ChildRelationship Relationship { get; }
    public string ChildName { get; }
    public string RelationshipLabel { get; }
    public string Initials { get; }
    public string Lifespan { get; }
    public string BirthDateLabel { get; }
    public string DeathDateLabel { get; }

    private static string FormatDate(string prefix, string? value) =>
        string.IsNullOrWhiteSpace(value) ? $"{prefix}: unknown" : $"{prefix}: {value}";
}

public partial class ChildrenOrderEditorViewModel : ObservableObject
{
    public ChildrenOrderEditorViewModel(Family family)
    {
        FamilyName = family.DisplayName;
        Items = new ObservableCollection<ChildOrderItemViewModel>(
            family.Children
                .OrderBy(child => child.SortOrder)
                .ThenBy(child => child.Id)
                .Select(child => new ChildOrderItemViewModel(child)));

        if (Items.Count > 0)
            SelectedItem = Items[0];
    }

    public string FamilyName { get; }
    public ObservableCollection<ChildOrderItemViewModel> Items { get; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    public partial ChildOrderItemViewModel? SelectedItem { get; set; }

    public bool CanSave => Items.Count > 1;

    private bool CanMoveUp() => SelectedItem is not null && Items.IndexOf(SelectedItem) > 0;
    private bool CanMoveDown() => SelectedItem is not null && Items.IndexOf(SelectedItem) >= 0 && Items.IndexOf(SelectedItem) < Items.Count - 1;

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp()
    {
        if (SelectedItem is null)
            return;

        var index = Items.IndexOf(SelectedItem);
        if (index <= 0)
            return;

        Items.Move(index, index - 1);
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown()
    {
        if (SelectedItem is null)
            return;

        var index = Items.IndexOf(SelectedItem);
        if (index < 0 || index >= Items.Count - 1)
            return;

        Items.Move(index, index + 1);
        MoveUpCommand.NotifyCanExecuteChanged();
        MoveDownCommand.NotifyCanExecuteChanged();
    }
}
