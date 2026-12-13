using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using GeneStories.Models;

namespace GeneStories.ViewModels;

public partial class PersonEditorViewModel : ObservableObject
{
    public PersonEditorViewModel(Person? person, IEnumerable<Place> places)
    {
        Id = person?.Id;
        PlaceOptions = OptionLists.BuildPlaceOptions(places);

        GivenName = person?.GivenName ?? string.Empty;
        Surname = person?.Surname ?? string.Empty;
        Nickname = person?.Nickname ?? string.Empty;
        SelectedSex = OptionLists.SexFor(person?.Sex ?? Sex.Unknown);
        BirthDate = person?.BirthDate ?? string.Empty;
        DeathDate = person?.DeathDate ?? string.Empty;

        SelectedBirthPlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == person?.BirthPlaceId)
            ?? PlaceOption.None;
        SelectedDeathPlace = PlaceOptions.FirstOrDefault(option => option.Value?.Id == person?.DeathPlaceId)
            ?? PlaceOption.None;
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public string KindLabel => IsNew ? "New person" : "Person record";
    public IReadOnlyList<SexOption> SexOptions => OptionLists.Sexes;
    public List<PlaceOption> PlaceOptions { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial string GivenName { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initials))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    public partial string Surname { get; set; }

    [ObservableProperty]
    public partial string Nickname { get; set; }

    [ObservableProperty]
    public partial SexOption SelectedSex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LifespanPreview))]
    public partial string BirthDate { get; set; }

    [ObservableProperty]
    public partial PlaceOption SelectedBirthPlace { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LifespanPreview))]
    public partial string DeathDate { get; set; }

    [ObservableProperty]
    public partial PlaceOption SelectedDeathPlace { get; set; }

    public string PreviewName
    {
        get
        {
            var name = string.Join(" ", new[] { GivenName, Surname }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Select(part => part.Trim()));
            return string.IsNullOrWhiteSpace(name) ? "Unnamed person" : name;
        }
    }

    public string Initials
    {
        get
        {
            var first = string.IsNullOrWhiteSpace(GivenName) ? '?' : GivenName.Trim()[0];
            var last = string.IsNullOrWhiteSpace(Surname) ? '\0' : Surname.Trim()[0];
            return last == '\0' ? first.ToString().ToUpperInvariant() : $"{first}{last}".ToUpperInvariant();
        }
    }

    public string LifespanPreview
    {
        get
        {
            var hasBirth = !string.IsNullOrWhiteSpace(BirthDate);
            var hasDeath = !string.IsNullOrWhiteSpace(DeathDate);
            if (hasBirth && hasDeath) return $"{BirthDate} – {DeathDate}";
            if (hasBirth) return $"Born {BirthDate}";
            if (hasDeath) return $"Died {DeathDate}";
            return "Dates not recorded";
        }
    }

    public bool CanSave => !string.IsNullOrWhiteSpace(GivenName) || !string.IsNullOrWhiteSpace(Surname);

    public string ValidationMessage => CanSave
        ? string.Empty
        : "Enter at least a given name or a surname before saving.";

    public void ApplyTo(Person person)
    {
        person.GivenName = GivenName.Trim();
        person.Surname = Surname.Trim();
        person.Nickname = string.IsNullOrWhiteSpace(Nickname) ? null : Nickname.Trim();
        person.Sex = SelectedSex.Value;
        person.BirthDate = string.IsNullOrWhiteSpace(BirthDate) ? null : BirthDate.Trim();
        person.BirthPlaceId = SelectedBirthPlace.Value?.Id;
        person.DeathDate = string.IsNullOrWhiteSpace(DeathDate) ? null : DeathDate.Trim();
        person.DeathPlaceId = SelectedDeathPlace.Value?.Id;
        person.UpdatedUtc = DateTime.UtcNow;
    }
}
