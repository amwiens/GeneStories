using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using GeneStories.Application.Abstractions;

namespace GeneStories.Infrastructure.Web;

/// <summary>
/// Fetches website metadata over HTTP for the library's title lookup.
/// </summary>
public sealed class HttpWebsiteMetadataService : IWebsiteMetadataService
{
    private const int MaximumTitleResponseCharacters = 512 * 1024;

    private static readonly HttpClient Client = CreateClient();

    public async Task<string> GetTitleAsync(Uri uri, CancellationToken cancellationToken = default)
    {
        using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            throw new InvalidOperationException(
                "This website refused the title lookup request (403 Forbidden). Enter the website name manually; some sites block automated requests even when opened in a browser.");
        }

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);
        var html = new StringBuilder();
        var buffer = new char[8192];
        while (html.Length < MaximumTitleResponseCharacters)
        {
            var count = await reader.ReadAsync(
                buffer.AsMemory(0, Math.Min(buffer.Length, MaximumTitleResponseCharacters - html.Length)),
                cancellationToken);
            if (count == 0)
                break;
            html.Append(buffer, 0, count);
        }

        var titleMatch = Regex.Match(
            html.ToString(),
            @"<title\b[^>]*>(?<title>.*?)</title\s*>",
            RegexOptions.IgnoreCase | RegexOptions.Singleline);
        if (!titleMatch.Success)
            throw new InvalidOperationException("The page did not include a title within the first 512 KB of content.");

        var title = Regex.Replace(titleMatch.Groups["title"].Value, "<[^>]+>", string.Empty);
        title = Regex.Replace(WebUtility.HtmlDecode(title), @"\s+", " ").Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidOperationException("The page title is empty.");
        if (title.Length > 300)
            title = title[..300];
        return title;
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
        return client;
    }
}
