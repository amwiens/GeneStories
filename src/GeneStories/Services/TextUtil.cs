using System.Linq;
using System.Text;

namespace GeneStories.Services;

public static class TextUtil
{
    public static string Slugify(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "family-archive";

        var builder = new StringBuilder();
        var lastWasDash = false;
        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                lastWasDash = false;
            }
            else if (!lastWasDash && builder.Length > 0)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        var slug = builder.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "family-archive" : slug;
    }

    public static string Initials(string value, int count = 2)
    {
        var parts = value
            .Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
            .Take(count)
            .Select(part => char.ToUpperInvariant(part[0]));
        var initials = string.Concat(parts);
        return string.IsNullOrWhiteSpace(initials) ? "GS" : initials;
    }
}
