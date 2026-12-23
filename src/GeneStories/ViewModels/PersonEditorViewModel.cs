using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using GeneStories.Domain;

namespace GeneStories.ViewModels;

public partial class PersonEditorViewModel : ObservableObject
{
    public PersonEditorViewModel(
        Person? person,
        IEnumerable<Place> places,
        IEnumerable<FactType>? factTypes = null)
    {
        Id = person?.Id;

        GivenName = person?.GivenName ?? string.Empty;
        Surname = person?.Surname ?? string.Empty;
        Nickname = person?.Nickname ?? string.Empty;
        SelectedSex = OptionLists.SexFor(person?.Sex ?? Sex.Unknown);

        PlaceOptions = BuildPlaceOptions(places);
        var notRecorded = PlaceOption.None;
        SelectedBirthPlace = notRecorded;
        SelectedDeathPlace = notRecorded;
        SelectedBurialPlace = notRecorded;

        var factTypeList = factTypes?.ToList() ?? [];
        BirthFactType = VitalFactTypes.FindBirth(factTypeList);
        DeathFactType = VitalFactTypes.FindDeath(factTypeList);
        BurialFactType = VitalFactTypes.FindBurial(factTypeList);
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public string KindLabel => IsNew ? "New person" : "Person record";
    public bool ShowLifeAndPlaces => IsNew;
    public IReadOnlyList<SexOption> SexOptions => OptionLists.Sexes;
    public IReadOnlyList<PlaceOption> PlaceOptions { get; }

    public FactType? BirthFactType { get; }
    public FactType? DeathFactType { get; }
    public FactType? BurialFactType { get; }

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
    public partial string BirthDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PlaceOption SelectedBirthPlace { get; set; }

    [ObservableProperty]
    public partial string DeathDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PlaceOption SelectedDeathPlace { get; set; }

    [ObservableProperty]
    public partial string BurialDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial PlaceOption SelectedBurialPlace { get; set; }

    partial void OnSelectedBirthPlaceChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
            SelectedBirthPlace = PlaceOption.None;
    }

    partial void OnSelectedDeathPlaceChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
            SelectedDeathPlace = PlaceOption.None;
    }

    partial void OnSelectedBurialPlaceChanged(PlaceOption value)
    {
        // AutoCompleteBox can set SelectedItem to null while the user is typing.
        if (value is null)
            SelectedBurialPlace = PlaceOption.None;
    }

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
        person.UpdatedUtc = DateTime.UtcNow;
    }

    public IReadOnlyList<GenealogyEvent> BuildVitalEvents(int personId, DateTime timestamp)
    {
        if (!IsNew)
            return [];

        var events = new List<GenealogyEvent>(3);
        TryAddVitalEvent(events, BirthFactType, BirthDate, SelectedBirthPlace, personId, timestamp);
        TryAddVitalEvent(events, DeathFactType, DeathDate, SelectedDeathPlace, personId, timestamp);
        TryAddVitalEvent(events, BurialFactType, BurialDate, SelectedBurialPlace, personId, timestamp);
        return events;
    }

    private static void TryAddVitalEvent(
        ICollection<GenealogyEvent> events,
        FactType? factType,
        string? date,
        PlaceOption placeOption,
        int personId,
        DateTime timestamp)
    {
        if (factType is null)
            return;

        var normalizedDate = string.IsNullOrWhiteSpace(date) ? null : date.Trim();
        var placeId = placeOption?.Value?.Id;
        if (normalizedDate is null && placeId is null)
            return;

        events.Add(new GenealogyEvent
        {
            EventTypeId = factType.Id,
            OwnerType = FactRecordType.Person,
            OwnerId = personId,
            Date = normalizedDate,
            PlaceId = placeId,
            IsPrimary = true,
            IsPrivate = false,
            Sentence = factType.Sentence,
            CreatedUtc = timestamp,
            ModifiedUtc = timestamp,
        });
    }

    private static IReadOnlyList<PlaceOption> BuildPlaceOptions(IEnumerable<Place> places)
    {
        var options = new List<PlaceOption> { PlaceOption.None };
        options.AddRange(places
            .Where(place => place.Id > 0 && place.OwnerPlaceId is null)
            .OrderBy(place => place.Name, StringComparer.OrdinalIgnoreCase)
            .Select(place => new PlaceOption(place, place.Name)));
        return options;
    }
}
