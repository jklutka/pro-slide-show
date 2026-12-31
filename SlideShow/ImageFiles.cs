using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SlideShow;

public static class ImageFiles
{
    // HEIC, AVIF and WebP rely on codecs that Windows may or may not have installed.
    // Files that can't be decoded are skipped during the show.
    public static readonly IReadOnlySet<string> Extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp", ".heic", ".heif", ".avif",
    };

    // The longest side an image is decoded to. In zoom mode a very long, thin image overflows the screen,
    // so without a limit a small file could take gigabytes of memory.
    private const double MaxSide = 16384;

    /// <summary>Lists the images directly inside a folder, in the same name order as File Explorer.</summary>
    public static List<string> Find(string folder)
    {
        var files = Directory.EnumerateFiles(folder)
            .Where(f => Extensions.Contains(Path.GetExtension(f)))
            .ToList();
        files.Sort((a, b) => StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b)));
        return files;
    }

    /// <summary>
    /// Loads an image the right way up, no larger than needed to cover <paramref name="screen"/> (in pixels).
    /// Returns null if it can't be read. Safe to call from a background thread.
    /// </summary>
    public static BitmapSource? Load(string path, Size screen, bool zoom)
    {
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

            var frame = BitmapFrame.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
            var orientation = ReadOrientation(frame);
            var sideways = orientation >= 5;

            double width = sideways ? frame.PixelHeight : frame.PixelWidth;
            double height = sideways ? frame.PixelWidth : frame.PixelHeight;
            var scale = zoom
                ? Math.Max(screen.Width / width, screen.Height / height)
                : Math.Min(screen.Width / width, screen.Height / height);
            scale = Math.Min(scale, MaxSide / Math.Max(width, height));

            stream.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            if (scale < 1)
            {
                // Setting both stops the short side of an extremely thin image from rounding down to nothing.
                image.DecodePixelWidth = Math.Max(1, (int)Math.Ceiling(frame.PixelWidth * scale));
                image.DecodePixelHeight = Math.Max(1, (int)Math.Ceiling(frame.PixelHeight * scale));
            }
            image.EndInit();
            image.Freeze();

            if (orientation == 1)
                return image;

            var upright = new TransformedBitmap(image, OrientationTransform(orientation));
            upright.Freeze();
            return upright;
        }
        catch (Exception)
        {
            // Damaged files and missing codecs surface as many different exception types.
            return null;
        }
    }

    /// <summary>Reads the EXIF orientation (1 to 8) that cameras and phones use to mark rotated photos.</summary>
    private static int ReadOrientation(BitmapFrame frame)
    {
        try
        {
            if (frame.Metadata is BitmapMetadata metadata
                && metadata.GetQuery("System.Photo.Orientation") is ushort value and >= 1 and <= 8)
                return value;
        }
        catch (Exception)
        {
            // This format has no metadata, or it is malformed; show the image as stored.
        }
        return 1;
    }

    private static Transform OrientationTransform(int orientation)
    {
        var matrix = Matrix.Identity;
        if (orientation is 2 or 4 or 5 or 7)
            matrix.Scale(-1, 1);
        matrix.Rotate(orientation switch
        {
            3 or 4 => 180,
            6 or 7 => 90,
            5 or 8 => 270,
            _ => 0,
        });
        return new MatrixTransform(matrix);
    }

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
    private static extern int StrCmpLogicalW(string a, string b);
}
