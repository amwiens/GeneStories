using System.Diagnostics;
using GeneStories.Application.Abstractions;

namespace GeneStories.Services;

/// <summary>
/// Opens web addresses with the user's default browser.
/// </summary>
public sealed class UrlLauncher : IUrlLauncher
{
    public Task OpenAsync(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            throw new ArgumentException("Enter a complete web address starting with http:// or https://.", nameof(url));

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        return Task.CompletedTask;
    }
}
