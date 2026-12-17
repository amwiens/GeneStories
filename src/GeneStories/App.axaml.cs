using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GeneStories.Infrastructure;
using GeneStories.Infrastructure.Ocr;
using GeneStories.Infrastructure.Persistence;
using GeneStories.Infrastructure.Settings;
using GeneStories.Infrastructure.Web;
using GeneStories.Services;
using GeneStories.ViewModels;
using GeneStories.Views;

namespace GeneStories;

public partial class App : Avalonia.Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Composition root: the only place that knows about concrete infrastructure.
            var settings = new JsonSettingsStore();
            var theme = new ThemeService(settings);
            theme.ApplyStartupTheme();

            var thumbnails = new MediaThumbnailService();
            var websiteMetadata = new HttpWebsiteMetadataService();
            var geocoding = new GeocodioGeocodingService(settings);
            var imageTextExtractor = new RapidOcrImageTextExtractor();
            var archiveState = new ArchiveState();
            var archive = new SqliteArchiveService(archiveState, thumbnails);
            var repository = new SqliteArchiveRepository(archiveState);

            var dialogs = new DialogService();
            var toasts = new ToastService();
            var events = new ArchiveEvents();
            var urlLauncher = new UrlLauncher();

            var viewModel = new MainViewModel(
                archive,
                repository,
                thumbnails,
                websiteMetadata,
                imageTextExtractor,
                urlLauncher,
                geocoding,
                settings,
                dialogs,
                theme,
                toasts,
                events);
            desktop.Exit += (_, _) => imageTextExtractor.Dispose();
            var window = new MainWindow
            {
                DataContext = viewModel,
            };

            dialogs.Attach(window);
            window.Opened += async (_, _) => await viewModel.InitializeAsync();
            window.Closed += (_, _) => viewModel.Dispose();

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
