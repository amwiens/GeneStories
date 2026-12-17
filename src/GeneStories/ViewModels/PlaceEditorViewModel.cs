using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Domain;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class PlaceEditorViewModel : ObservableObject
{
    private readonly IGeocodingService? _geocoding;
    private readonly DialogService? _dialogs;

    public PlaceEditorViewModel(
        Place? place,
        IEnumerable<Place>? places = null,
        Place? ownerPlace = null,
        IGeocodingService? geocoding = null,
        DialogService? dialogs = null)
    {
        _geocoding = geocoding;
        _dialogs = dialogs;
        Id = place?.Id;
        Name = place?.Name ?? string.Empty;
        SelectedType = OptionLists.PlaceTypeFor(place?.Type ?? PlaceType.City);
        var allPlaces = (places ?? Array.Empty<Place>()).ToList();
        var selectedOwner = ownerPlace ?? allPlaces.FirstOrDefault(candidate => candidate.Id == place?.OwnerPlaceId);
        SelectedOwnerPlace = selectedOwner is null
            ? PlaceOption.None
            : new PlaceOption(selectedOwner, selectedOwner.Name);
        IsDetail = selectedOwner is not null;
        OwnerName = selectedOwner?.Name ?? string.Empty;
        Address = place?.Address ?? string.Empty;
        LatitudeText = place?.Latitude?.ToString("0.######", CultureInfo.InvariantCulture) ?? string.Empty;
        LongitudeText = place?.Longitude?.ToString("0.######", CultureInfo.InvariantCulture) ?? string.Empty;
        Notes = place?.Notes ?? string.Empty;
    }

    public int? Id { get; }
    public bool IsNew => Id is null;
    public string KindLabel => IsDetail
        ? IsNew ? "New place detail" : "Place detail"
        : IsNew ? "New place" : "Place record";
    public IReadOnlyList<PlaceTypeOption> Types => OptionLists.PlaceTypes;
    public bool IsDetail { get; }
    public string OwnerName { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewName))]
    [NotifyPropertyChangedFor(nameof(Initial))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(CanLookupAddress))]
    [NotifyCanExecuteChangedFor(nameof(LookupCoordinatesCommand))]
    public partial string Name { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TypeLabel))]
    public partial PlaceTypeOption SelectedType { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocationPreview))]
    public partial PlaceOption SelectedOwnerPlace { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoordinatesPreview))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    public partial string LatitudeText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CoordinatesPreview))]
    [NotifyPropertyChangedFor(nameof(ValidationMessage))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    public partial string LongitudeText { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLookupAddress))]
    [NotifyCanExecuteChangedFor(nameof(LookupCoordinatesCommand))]
    public partial string Address { get; set; }

    [ObservableProperty]
    public partial string Notes { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanLookupAddress))]
    [NotifyPropertyChangedFor(nameof(LookupButtonLabel))]
    [NotifyCanExecuteChangedFor(nameof(LookupCoordinatesCommand))]
    public partial bool IsLookingUp { get; set; }

    [ObservableProperty]
    public partial string LookupStatus { get; set; } = string.Empty;

    public string PreviewName => string.IsNullOrWhiteSpace(Name) ? "Unnamed place" : Name.Trim();

    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[0].ToString().ToUpperInvariant();

    public string TypeLabel => SelectedType.Label;

    public string LookupButtonLabel => IsLookingUp ? "Looking up..." : "Lookup coordinates";

    public bool CanLookupAddress => !IsLookingUp
        && _geocoding is not null
        && (!string.IsNullOrWhiteSpace(Address) || !string.IsNullOrWhiteSpace(Name));

    public string LocationPreview => SelectedOwnerPlace.Value is null
        ? SelectedType.Label
        : $"Detail of {SelectedOwnerPlace.Value.Name}";

    public string CoordinatesPreview
    {
        get
        {
            if (string.IsNullOrWhiteSpace(LatitudeText) && string.IsNullOrWhiteSpace(LongitudeText))
                return "No coordinates";

            if (TryParseCoordinates(out var latitude, out var longitude))
                return $"{latitude:0.0000}° {(latitude >= 0 ? "N" : "S")}  ·  {Math.Abs(longitude):0.0000}° {(longitude >= 0 ? "E" : "W")}";

            return "Coordinates need to be decimal numbers";
        }
    }

    public bool CanSave => !string.IsNullOrWhiteSpace(Name) && CoordinatesAreValid;

    public string ValidationMessage
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Name))
                return "Give this place a name before saving.";
            if (!CoordinatesAreValid)
                return "Latitude and longitude must be decimal numbers, or both left blank.";
            return string.Empty;
        }
    }

    [RelayCommand(CanExecute = nameof(CanLookupAddress))]
    private async Task LookupCoordinatesAsync()
    {
        if (_geocoding is null)
            return;

        var query = BuildLookupQuery();
        if (string.IsNullOrWhiteSpace(query))
        {
            LookupStatus = "Enter an address or place name to look up coordinates.";
            return;
        }

        try
        {
            IsLookingUp = true;
            LookupStatus = "Looking up coordinates...";

            var results = await _geocoding.LookupAsync(query, maxResults: 5);
            if (results.Count == 0)
            {
                LookupStatus = "No coordinates were found for that address.";
                return;
            }

            var selected = results[0];
            if (results.Count > 1 && _dialogs is not null)
            {
                var picked = await _dialogs.PickGeocodeResultAsync(query, results);
                if (picked is null)
                {
                    LookupStatus = "Coordinate lookup cancelled.";
                    return;
                }

                selected = picked;
            }

            LatitudeText = selected.Latitude.ToString("0.######", CultureInfo.InvariantCulture);
            LongitudeText = selected.Longitude.ToString("0.######", CultureInfo.InvariantCulture);
            LookupStatus = string.IsNullOrWhiteSpace(selected.FormattedAddress)
                ? "Coordinates found."
                : $"Coordinates found for {selected.FormattedAddress}.";
        }
        catch (Exception ex)
        {
            LookupStatus = ex.Message;
        }
        finally
        {
            IsLookingUp = false;
        }
    }

    private string BuildLookupQuery()
    {
        // Geocoding works best with a full address. For place details, prefer the
        // address field; fall back to the place name when no address is entered.
        if (!string.IsNullOrWhiteSpace(Address))
            return Address.Trim();

        return string.IsNullOrWhiteSpace(Name) ? string.Empty : Name.Trim();
    }

    private bool CoordinatesAreValid
    {
        get
        {
            var hasLatitude = !string.IsNullOrWhiteSpace(LatitudeText);
            var hasLongitude = !string.IsNullOrWhiteSpace(LongitudeText);
            if (!hasLatitude && !hasLongitude)
                return true;
            if (hasLatitude != hasLongitude)
                return false;

            return double.TryParse(LatitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
                   && double.TryParse(LongitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude)
                   && latitude is >= -90 and <= 90
                   && longitude is >= -180 and <= 180;
        }
    }

    private bool TryParseCoordinates(out double latitude, out double longitude)
    {
        latitude = 0;
        longitude = 0;
        return double.TryParse(LatitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out latitude)
               && double.TryParse(LongitudeText, NumberStyles.Float, CultureInfo.InvariantCulture, out longitude);
    }

    public void ApplyTo(Place place)
    {
        place.Name = Name.Trim();
        place.Type = SelectedType.Value;
        place.OwnerPlaceId = SelectedOwnerPlace.Value?.Id;
        if (IsDetail)
            place.Address = string.IsNullOrWhiteSpace(Address) ? null : Address.Trim();
        place.Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim();

        if (TryParseCoordinates(out var latitude, out var longitude))
        {
            place.Latitude = latitude;
            place.Longitude = longitude;
        }
        else
        {
            place.Latitude = null;
            place.Longitude = null;
        }

        place.UpdatedUtc = DateTime.UtcNow;
    }
}
