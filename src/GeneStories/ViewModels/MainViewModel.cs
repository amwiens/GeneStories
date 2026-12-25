using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Application.Abstractions;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public partial class MainViewModel : ViewModelBase, IDisposable
{
    private static readonly IBrush SuccessBrush = new SolidColorBrush(Color.Parse("#7FC8A3"));
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#E08F80"));
    private static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#E0B36A"));
    private static readonly IBrush InfoBrush = new SolidColorBrush(Color.Parse("#C9A45C"));

    private readonly IArchiveService _archive;
    private readonly ISettingsStore _settings;
    private readonly DialogService _dialogs;
    private readonly ThemeService _theme;
    private readonly ToastService _toasts;
    private readonly ArchiveEvents _events;
    private readonly DispatcherTimer _toastTimer;
    private bool _suppressNavigation;

    public MainViewModel(
        IArchiveService archive,
        IArchiveRepository repository,
        IThumbnailService thumbnails,
        IWebsiteMetadataService websiteMetadata,
        IImageTextExtractor imageTextExtractor,
        IUrlLauncher urlLauncher,
        IGeocodingService geocoding,
        ISettingsStore settings,
        DialogService dialogs,
        ThemeService theme,
        ToastService toasts,
        ArchiveEvents events)
    {
        _archive = archive;
        _settings = settings;
        _dialogs = dialogs;
        _theme = theme;
        _toasts = toasts;
        _events = events;

        PeoplePage = new PeopleViewModel(archive, repository, geocoding, urlLauncher, dialogs, toasts, events);
        FamiliesPage = new FamiliesViewModel(archive, repository, urlLauncher, dialogs, toasts, events, OpenPersonFromFamilyAsync);
        PlacesPage = new PlacesViewModel(archive, repository, geocoding, urlLauncher, dialogs, toasts, events);
        PlaceDetailPage = new PlaceDetailViewModel(
            () => CurrentPage = PlacesPage,
            PlacesPage.EditPlaceDetailAsync,
            PlacesPage.DeletePlaceDetailAsync,
            PlacesPage.GetMediaLinksFor,
            PlacesPage.GetWebsiteLinksFor,
            urlLauncher,
            dialogs,
            repository,
            PlacesPage.LoadAsync);
        PlacesPage.PlaceDetailRequested += PlaceDetailPage.Show;
        PlacesPage.PlaceDetailRequested += (_, _) => CurrentPage = PlaceDetailPage;
        LibraryPage = new LibraryViewModel(archive, repository, thumbnails, websiteMetadata, imageTextExtractor, urlLauncher, dialogs, toasts, events);
        MediaDetailPage = new MediaDetailViewModel(LibraryPage, () => CurrentPage = LibraryPage);
        LibraryPage.DetailsRequested += () => CurrentPage = MediaDetailPage;
        LibraryPage.DetailsClosed += () => CurrentPage = LibraryPage;
        WebsiteDetailPage = new WebsiteDetailViewModel(LibraryPage, () => LibraryPage.CloseWebsiteDetails());
        WebsiteSubPageDetailPage = new WebsiteSubPageDetailViewModel(LibraryPage);
        LibraryPage.WebsiteDetailsRequested += isSubPage =>
            CurrentPage = isSubPage ? WebsiteSubPageDetailPage : WebsiteDetailPage;
        LibraryPage.WebsiteDetailsClosed += () => CurrentPage = LibraryPage;

        Dashboard = new DashboardViewModel(
            archive,
            repository,
            OpenPeopleAndCreateAsync,
            OpenFamiliesAndCreateAsync,
            OpenPlacesAndCreateAsync,
            OpenLibraryAndImportAsync);

        SettingsPage = new SettingsViewModel(
            archive,
            settings,
            dialogs,
            theme,
            toasts,
            CreateArchiveAsync,
            OpenArchiveAsync,
            CloseArchiveAsync,
            RefreshShellAsync);

        FactTypesPage = new FactTypesViewModel(archive, repository, dialogs, toasts, events);

        NavigationItems = new ObservableCollection<NavigationItem>
        {
            new("dashboard", "Overview", "Your archive at a glance", Icons.Dashboard),
            new("people", "People", "Every life in the story", Icons.People),
            new("families", "Families", "Partners and children", Icons.Family),
            new("places", "Places", "The ground beneath the story", Icons.Place),
            new("library", "Library", "Photographs and keepsakes", Icons.Library),
            new("settings", "Settings", "Appearance and archive", Icons.Settings),
        };

        ToolNavigationItems = new ObservableCollection<NavigationItem>
        {
            new("factTypes", "Fact types", "Events for people and families", Icons.ListFilter),
        };

        IsDark = theme.IsDark;
        _theme.ThemeChanged += OnThemeChanged;
        _toasts.Shown += OnToastShown;
        _events.Changed += OnArchiveChanged;

        _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4.5) };
        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            IsToastVisible = false;
        };
    }

    public DashboardViewModel Dashboard { get; }
    public PeopleViewModel PeoplePage { get; }
    public FamiliesViewModel FamiliesPage { get; }
    public PlacesViewModel PlacesPage { get; }
    public PlaceDetailViewModel PlaceDetailPage { get; }
    public LibraryViewModel LibraryPage { get; }
    public MediaDetailViewModel MediaDetailPage { get; }
    public WebsiteDetailViewModel WebsiteDetailPage { get; }
    public WebsiteSubPageDetailViewModel WebsiteSubPageDetailPage { get; }
    public SettingsViewModel SettingsPage { get; }
    public FactTypesViewModel FactTypesPage { get; }
    public ObservableCollection<NavigationItem> NavigationItems { get; }
    public ObservableCollection<NavigationItem> ToolNavigationItems { get; }
    public ObservableCollection<RecentArchiveItemViewModel> RecentArchives { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWelcome))]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial bool IsDatabaseOpen { get; set; }

    [ObservableProperty]
    public partial ViewModelBase? CurrentPage { get; set; }

    [ObservableProperty]
    public partial NavigationItem? SelectedNavigation { get; set; }

    [ObservableProperty]
    public partial NavigationItem? SelectedToolNavigation { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial string ArchiveName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ArchivePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ArchiveFileName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ArchiveInitials { get; set; } = "GS";

    [ObservableProperty]
    public partial bool IsDark { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string BusyMessage { get; set; } = "Working…";

    [ObservableProperty]
    public partial bool HasRecentArchives { get; set; }

    [ObservableProperty]
    public partial string ToastMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ToastDetail { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasToastDetail))]
    public partial string ToastKindLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsToastVisible { get; set; }

    [ObservableProperty]
    public partial Geometry ToastIcon { get; set; } = Icons.Info;

    [ObservableProperty]
    public partial IBrush ToastAccent { get; set; } = InfoBrush;

    public bool IsWelcome => !IsDatabaseOpen;
    public bool HasToastDetail => !string.IsNullOrWhiteSpace(ToastDetail);
    public string WindowTitle => IsDatabaseOpen && !string.IsNullOrWhiteSpace(ArchiveName)
        ? $"{ArchiveName} — GeneStories"
        : "GeneStories — A family story archive";

    public Task InitializeAsync()
    {
        RefreshRecentArchives();
        IsDark = _theme.IsDark;
        return Task.CompletedTask;
    }

    partial void OnSelectedNavigationChanged(NavigationItem? value)
    {
        if (_suppressNavigation || value is null || !IsDatabaseOpen)
            return;

        if (value.Key != "library")
            LibraryPage.CloseDetails();

        // Keep a single highlighted item across both sidebar sections.
        _suppressNavigation = true;
        SelectedToolNavigation = null;
        _suppressNavigation = false;

        _ = LoadPageAsync(value);
    }

    partial void OnSelectedToolNavigationChanged(NavigationItem? value)
    {
        if (_suppressNavigation || value is null || !IsDatabaseOpen)
            return;

        LibraryPage.CloseDetails();

        _suppressNavigation = true;
        SelectedNavigation = null;
        _suppressNavigation = false;

        _ = LoadPageAsync(value);
    }

    partial void OnArchiveNameChanged(string value)
    {
        if (IsDatabaseOpen)
            ArchiveInitials = TextUtil.Initials(value);
    }

    [RelayCommand]
    private async Task CreateArchiveAsync()
    {
        var request = await _dialogs.ShowNewArchiveDialogAsync();
        if (request is null)
            return;

        var suggested = $"{TextUtil.Slugify(request.Name)}.db";
        var path = await _dialogs.PickNewArchivePathAsync(suggested);
        if (string.IsNullOrWhiteSpace(path))
            return;

        if (File.Exists(path))
        {
            var overwrite = await _dialogs.ConfirmAsync(
                "Replace existing file?",
                "A file already exists at that location. Creating a new archive will replace it permanently.",
                "Replace file",
                destructive: true);
            if (!overwrite)
                return;
        }

        IsBusy = true;
        BusyMessage = "Creating your archive…";
        try
        {
            var result = await _archive.CreateAsync(path, request.Name, request.SeedSample);
            if (!result.Success)
            {
                await _dialogs.ShowErrorAsync("Archive could not be created", result.Error ?? "Unknown error");
                return;
            }

            await EnterArchiveAsync(path, _archive.ArchiveName ?? request.Name);
            _toasts.Success("Your archive is ready", request.Name);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenArchiveAsync()
    {
        var path = await _dialogs.PickArchiveToOpenAsync();
        if (string.IsNullOrWhiteSpace(path))
            return;

        await OpenArchivePathAsync(path);
    }

    [RelayCommand]
    private async Task CloseArchiveAsync()
    {
        if (!IsDatabaseOpen)
            return;

        var confirmed = await _dialogs.ConfirmAsync(
            "Close this archive?",
            "Everything is already saved. You can reopen the archive from the welcome screen or your recent archives.",
            "Close archive");
        if (!confirmed)
            return;

        _archive.Close();
        IsDatabaseOpen = false;
        ArchiveName = string.Empty;
        ArchivePath = string.Empty;
        ArchiveFileName = string.Empty;
        ArchiveInitials = "GS";
        _suppressNavigation = true;
        SelectedNavigation = null;
        SelectedToolNavigation = null;
        CurrentPage = null;
        _suppressNavigation = false;

        RefreshRecentArchives();
        _toasts.Show("Archive closed", "Your files are safe on disk.");
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        _theme.Toggle();
        _toasts.Show($"Switched to {_theme.ThemeLabel.ToLowerInvariant()} appearance");
    }

    [RelayCommand]
    private void DismissToast()
    {
        _toastTimer.Stop();
        IsToastVisible = false;
    }

    private async Task OpenArchivePathAsync(string path)
    {
        if (!File.Exists(path))
        {
            await _dialogs.ShowErrorAsync(
                "Archive not found",
                "The file no longer exists at that location. It may have been moved, renamed or deleted.");
            RefreshRecentArchives();
            return;
        }

        IsBusy = true;
        BusyMessage = "Opening your archive…";
        try
        {
            var result = await _archive.OpenAsync(path);
            if (!result.Success)
            {
                await _dialogs.ShowErrorAsync("Archive could not be opened", result.Error ?? "Unknown error");
                return;
            }

            await EnterArchiveAsync(path, _archive.ArchiveName ?? Path.GetFileNameWithoutExtension(path));
            _toasts.Success("Archive opened", _archive.ArchiveName ?? string.Empty);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task EnterArchiveAsync(string path, string name)
    {
        ArchivePath = path;
        ArchiveName = name;
        ArchiveFileName = Path.GetFileName(path);
        ArchiveInitials = TextUtil.Initials(name);
        IsDatabaseOpen = true;

        _settings.AddRecent(path, name);
        RefreshRecentArchives();

        await RefreshCountsAsync();
        await NavigateToAsync("dashboard");
    }

    private async Task RefreshShellAsync()
    {
        ArchiveName = _archive.ArchiveName ?? ArchiveName;
        if (_archive.CurrentPath is { } path)
        {
            ArchiveFileName = Path.GetFileName(path);
            ArchivePath = path;
            _settings.AddRecent(path, ArchiveName);
        }

        RefreshRecentArchives();
        await Dashboard.LoadAsync();
    }

    private async Task NavigateToAsync(string key)
    {
        var item = NavigationItems
            .Concat(ToolNavigationItems)
            .FirstOrDefault(navigation => navigation.Key == key);
        if (item is null)
            return;

        _suppressNavigation = true;
        SelectedNavigation = ToolNavigationItems.Contains(item) ? null : item;
        SelectedToolNavigation = ToolNavigationItems.Contains(item) ? item : null;
        _suppressNavigation = false;

        await LoadPageAsync(item);
    }

    private async Task LoadPageAsync(NavigationItem item)
    {
        IArchivePage? page = item.Key switch
        {
            "dashboard" => Dashboard,
            "people" => PeoplePage,
            "families" => FamiliesPage,
            "places" => PlacesPage,
            "library" => LibraryPage,
            "settings" => SettingsPage,
            "factTypes" => FactTypesPage,
            _ => null,
        };

        if (page is null)
            return;

        CurrentPage = (ViewModelBase)page;
        try
        {
            await page.LoadAsync();
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("This page could not be loaded", ex.Message);
        }
    }

    private async Task OpenPersonFromFamilyAsync(int personId)
    {
        await NavigateToAsync("people");
        await PeoplePage.SelectPersonAsync(personId);
    }

    private async Task OpenPeopleAndCreateAsync()
    {
        await NavigateToAsync("people");
        PeoplePage.AddPersonCommand.Execute(null);
    }

    private async Task OpenFamiliesAndCreateAsync()
    {
        await NavigateToAsync("families");
        FamiliesPage.AddFamilyCommand.Execute(null);
    }

    private async Task OpenPlacesAndCreateAsync()
    {
        await NavigateToAsync("places");
        PlacesPage.AddPlaceCommand.Execute(null);
    }

    private async Task OpenLibraryAndImportAsync()
    {
        await NavigateToAsync("library");
        LibraryPage.AddMediaCommand.Execute(null);
    }

    private async Task RefreshCountsAsync()
    {
        if (!IsDatabaseOpen)
            return;

        try
        {
            var stats = await _archive.GetStatsAsync();
            SetBadge("people", stats.People);
            SetBadge("families", stats.Families);
            SetBadge("places", stats.Places);
            SetBadge("library", stats.Media);
        }
        catch
        {
            // Counts are a convenience; never let them interrupt the workflow.
        }
    }

    private void SetBadge(string key, int count)
    {
        var item = NavigationItems.FirstOrDefault(navigation => navigation.Key == key);
        if (item is not null)
            item.Badge = count > 0 ? count.ToString() : string.Empty;
    }

    private void RefreshRecentArchives()
    {
        RecentArchives.Clear();
        foreach (var recent in _settings.RecentArchives)
        {
            RecentArchives.Add(new RecentArchiveItemViewModel(
                recent.Path,
                recent.Name,
                recent.LastOpenedUtc,
                File.Exists(recent.Path),
                OpenRecentAsync,
                RemoveRecent));
        }

        HasRecentArchives = RecentArchives.Count > 0;
    }

    private Task OpenRecentAsync(RecentArchiveItemViewModel item) => OpenArchivePathAsync(item.Path);

    private void RemoveRecent(RecentArchiveItemViewModel item)
    {
        _settings.RemoveRecent(item.Path);
        RefreshRecentArchives();
        _toasts.Show("Removed from recent archives");
    }

    private void OnArchiveChanged()
    {
        _ = HandleArchiveChangedAsync();
    }

    private async Task HandleArchiveChangedAsync()
    {
        if (!IsDatabaseOpen)
            return;

        try
        {
            await RefreshCountsAsync();
            await Dashboard.LoadAsync();
        }
        catch
        {
            // Keep the UI responsive if a background refresh fails.
        }
    }

    private void OnThemeChanged(string theme)
    {
        IsDark = _theme.IsDark;
    }

    private void OnToastShown(ToastMessage message)
    {
        ToastMessage = message.Message;
        ToastDetail = message.Detail ?? string.Empty;
        ToastKindLabel = message.Kind switch
        {
            ToastKind.Success => "Saved",
            ToastKind.Error => "Something went wrong",
            ToastKind.Warning => "Heads up",
            _ => "Archive note",
        };
        ToastAccent = message.Kind switch
        {
            ToastKind.Success => SuccessBrush,
            ToastKind.Error => ErrorBrush,
            ToastKind.Warning => WarningBrush,
            _ => InfoBrush,
        };
        ToastIcon = message.Kind switch
        {
            ToastKind.Success => Icons.Check,
            ToastKind.Error => Icons.Warning,
            ToastKind.Warning => Icons.Warning,
            _ => Icons.Info,
        };

        IsToastVisible = true;
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    public void Dispose()
    {
        _theme.ThemeChanged -= OnThemeChanged;
        _toasts.Shown -= OnToastShown;
        _events.Changed -= OnArchiveChanged;
        _toastTimer.Stop();
    }
}
