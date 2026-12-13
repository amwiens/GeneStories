using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using GeneStories.Services;

namespace GeneStories.Converters;

/// <summary>
/// Converts thumbnail bytes stored on a domain entity into a bitmap for display.
/// </summary>
public sealed class ByteArrayToImageConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is byte[] bytes ? MediaThumbnailService.Load(bytes) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public static Bitmap? ToBitmap(byte[]? bytes) => MediaThumbnailService.Load(bytes);
}
