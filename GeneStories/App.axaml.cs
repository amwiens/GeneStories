using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GeneStories.Data;
using GeneStories.Services;
using GeneStories.ViewModels;
using GeneStories.Views;

namespace GeneStories;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settings = new SettingsService();
            var theme = new ThemeService(settings);
            theme.ApplyStartupTheme();

            var database = new DatabaseService();
            var dialogs = new DialogService();
            var toasts = new ToastService();
            var events = new ArchiveEvents();

            var viewModel = new MainViewModel(database, settings, dialogs, theme, toasts, events);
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
