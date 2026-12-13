using Avalonia;
using Avalonia.Styling;

namespace GeneStories.Services;

public sealed class ThemeService
{
    private readonly SettingsService _settings;

    public ThemeService(SettingsService settings)
    {
        _settings = settings;
    }

    public event Action<string>? ThemeChanged;

    public string CurrentTheme => _settings.Current.Theme;

    public bool IsDark => string.Equals(CurrentTheme, "Dark", StringComparison.OrdinalIgnoreCase);

    public string ThemeLabel => CurrentTheme switch
    {
        "Light" => "Light",
        "System" => "System",
        _ => "Dark",
    };

    public void ApplyStartupTheme()
    {
        Apply(CurrentTheme, persist: false);
    }

    public void SetTheme(string theme)
    {
        var normalized = theme switch
        {
            "Light" => "Light",
            "System" => "System",
            _ => "Dark",
        };

        if (string.Equals(CurrentTheme, normalized, StringComparison.OrdinalIgnoreCase))
            return;

        Apply(normalized, persist: true);
        ThemeChanged?.Invoke(normalized);
    }

    public string Toggle()
    {
        var next = IsDark ? "Light" : "Dark";
        SetTheme(next);
        return next;
    }

    private void Apply(string theme, bool persist)
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = theme switch
            {
                "Light" => ThemeVariant.Light,
                "System" => ThemeVariant.Default,
                _ => ThemeVariant.Dark,
            };
        }

        if (persist)
            _settings.SetTheme(theme);
    }
}
