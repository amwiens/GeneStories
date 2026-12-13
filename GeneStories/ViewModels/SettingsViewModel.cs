using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeneStories.Data;
using GeneStories.Services;

namespace GeneStories.ViewModels;

public sealed partial class ThemeOption : ObservableObject
{
    public ThemeOption(string key, string label, string description)
    {
        Key = key;
        Label = label;
        Description = description;
    }

    public string Key { get; }
    public string Label { get; }
    public string Description { get; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public override string ToString() => Label;
}

public partial class SettingsViewModel : ViewModelBase, IArchivePage
{
    private readonly DatabaseService _database;
    private readonly DialogService _dialogs;
    private readonly ThemeService _theme;
    private readonly ToastService _toasts;
    private readonly Func<Task> _newArchive;
    private readonly Func<Task> _openArchive;
    private readonly Func<Task> _closeArchive;
    private readonly Func<Task> _refreshShell;
    private bool _suppressTheme;

    public SettingsViewModel(
        DatabaseService database,
        DialogService dialogs,
        ThemeService theme,
        ToastService toasts,
        Func<Task> newArchive,
        Func<Task> openArchive,
        Func<Task> closeArchive,
        Func<Task> refreshShell)
    {
        _database = database;
        _dialogs = dialogs;
        _theme = theme;
        _toasts = toasts;
        _newArchive = newArchive;
        _openArchive = openArchive;
        _closeArchive = closeArchive;
        _refreshShell = refreshShell;

        _suppressTheme = true;
        SelectedTheme = ThemeOptions.First(option =>
            string.Equals(option.Key, theme.CurrentTheme, StringComparison.OrdinalIgnoreCase));
        _suppressTheme = false;
        SyncThemeSelection();

        theme.ThemeChanged += _ =>
        {
            _suppressTheme = true;
            SelectedTheme = ThemeOptions.First(option =>
                string.Equals(option.Key, _theme.CurrentTheme, StringComparison.OrdinalIgnoreCase));
            _suppressTheme = false;
            SyncThemeSelection();
        };
    }

    public IReadOnlyList<ThemeOption> ThemeOptions { get; } = new[]
    {
        new ThemeOption("Dark", "Midnight", "Deep forest tones with warm brass accents."),
        new ThemeOption("Light", "Parchment", "Warm paper, soft ink and antique gold."),
        new ThemeOption("System", "Follow system", "Match the appearance of Windows."),
    };

    [ObservableProperty]
    public partial ThemeOption SelectedTheme { get; set; }

    [ObservableProperty]
    public partial string ArchiveName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ArchivePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DatabaseFileName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ArchiveSizeLabel { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string LibraryPath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string StatsSummary { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int PeopleCount { get; set; }

    [ObservableProperty]
    public partial int FamilyCount { get; set; }

    [ObservableProperty]
    public partial int PlaceCount { get; set; }

    [ObservableProperty]
    public partial int MediaCount { get; set; }

    [ObservableProperty]
    public partial bool HasArchive { get; set; }

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    public string AppVersion => "GeneStories 1.0  ·  Avalonia 12.2.1  ·  .NET 11";

    public async Task LoadAsync()
    {
        HasArchive = _database.IsOpen;
        ArchiveName = _database.ArchiveName ?? string.Empty;
        ArchivePath = _database.CurrentPath ?? string.Empty;
        DatabaseFileName = _database.CurrentPath is null ? "No archive open" : Path.GetFileName(_database.CurrentPath);
        LibraryPath = _database.LibraryDirectory ?? string.Empty;

        if (!_database.IsOpen)
        {
            StatsSummary = "Open or create an archive to see its details.";
            PeopleCount = FamilyCount = PlaceCount = MediaCount = 0;
            ArchiveSizeLabel = string.Empty;
            return;
        }

        try
        {
            var stats = await _database.GetStatsAsync();
            PeopleCount = stats.People;
            FamilyCount = stats.Families;
            PlaceCount = stats.Places;
            MediaCount = stats.Media;
            StatsSummary = $"{stats.People} people  ·  {stats.Families} families  ·  {stats.Places} places  ·  {stats.Media} library items";

            if (File.Exists(_database.CurrentPath))
            {
                var size = new FileInfo(_database.CurrentPath!).Length;
                ArchiveSizeLabel = size < 1024 * 1024
                    ? $"{size / 1024.0:0} KB on disk"
                    : $"{size / (1024.0 * 1024.0):0.0} MB on disk";
            }
        }
        catch
        {
            StatsSummary = "Archive details are unavailable.";
        }
    }

    partial void OnSelectedThemeChanged(ThemeOption value)
    {
        SyncThemeSelection();
        if (_suppressTheme || value is null)
            return;

        _theme.SetTheme(value.Key);
        _toasts.Success($"Appearance set to {value.Label}");
    }

    [RelayCommand]
    private void ApplyTheme(ThemeOption? option)
    {
        if (option is not null)
            SelectedTheme = option;
    }

    private void SyncThemeSelection()
    {
        foreach (var option in ThemeOptions)
            option.IsSelected = ReferenceEquals(option, SelectedTheme);
    }

    [RelayCommand]
    private async Task SaveNameAsync()
    {
        if (!_database.IsOpen || string.IsNullOrWhiteSpace(ArchiveName))
        {
            _toasts.Error("Archive name cannot be empty");
            return;
        }

        if (await _database.RenameArchiveAsync(ArchiveName))
        {
            _toasts.Success("Archive renamed", ArchiveName.Trim());
            await _refreshShell();
        }
    }

    [RelayCommand]
    private async Task BackupAsync()
    {
        if (!_database.IsOpen)
            return;

        var destination = await _dialogs.PickBackupPathAsync(_database.ArchiveName ?? "Archive");
        if (destination is null)
            return;

        IsBusy = true;
        try
        {
            var result = await _database.BackupAsync(destination);
            if (result.Success)
                _toasts.Success("Backup created", Path.GetFileName(destination));
            else
                await _dialogs.ShowErrorAsync("Backup failed", result.Error ?? "Unknown error");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task NewArchiveAsync()
    {
        await _newArchive();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenArchiveAsync()
    {
        await _openArchive();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task CloseArchiveAsync()
    {
        await _closeArchive();
        await LoadAsync();
    }

    [RelayCommand]
    private async Task OpenFolderAsync()
    {
        if (!_database.IsOpen || _database.CurrentPath is null)
            return;

        try
        {
            var directory = Path.GetDirectoryName(_database.CurrentPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Process.Start(new ProcessStartInfo(directory) { UseShellExecute = true });
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            await _dialogs.ShowErrorAsync("Could not open the folder", ex.Message);
        }
    }
}
