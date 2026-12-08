using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Ingat.App.Converters;

/// <summary>Turns an avares:// URI string (from a ViewModel) into a Bitmap, with caching.</summary>
public sealed class AssetImageConverter : IValueConverter
{
    public static readonly AssetImageConverter Instance = new();
    private static readonly Dictionary<string, Bitmap> Cache = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string uri || uri.Length == 0) return null;
        if (Cache.TryGetValue(uri, out var cached)) return cached;
        try
        {
            using var stream = AssetLoader.Open(new Uri(uri));
            var bitmap = new Bitmap(stream);
            Cache[uri] = bitmap;
            return bitmap;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
