using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics.Imaging;

namespace FLexMK;

static class PhotoBackground
{
    public static async Task<ImageBrush> Create(byte[] data)
    {
        using var stream = new MemoryStream(data).AsRandomAccessStream();
        var decoder = await BitmapDecoder.CreateAsync(stream);
        var scale = Math.Min(1, 64d / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transform = new BitmapTransform
        {
            ScaledWidth = (uint)Math.Max(1, Math.Round(decoder.PixelWidth * scale)),
            ScaledHeight = (uint)Math.Max(1, Math.Round(decoder.PixelHeight * scale)),
            InterpolationMode = BitmapInterpolationMode.Fant
        };
        using var thumbnail = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied, transform, ExifOrientationMode.RespectExifOrientation,
            ColorManagementMode.ColorManageToSRgb);
        var bitmap = new WriteableBitmap(thumbnail.PixelWidth, thumbnail.PixelHeight);
        var source = new byte[bitmap.PixelWidth * bitmap.PixelHeight * 4];
        thumbnail.CopyToBuffer(source.AsBuffer());
        var buffer = new byte[source.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            Blur(source, buffer, bitmap.PixelWidth, bitmap.PixelHeight);
            Blur(buffer, source, bitmap.PixelHeight, bitmap.PixelWidth);
        }
        source.CopyTo(bitmap.PixelBuffer);
        bitmap.Invalidate();
        return new ImageBrush { ImageSource = bitmap, Stretch = Stretch.UniformToFill, Opacity = 0.75 };
    }

    static void Blur(byte[] source, byte[] transposed, int width, int height)
    {
        const int radius = 2;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        for (int channel = 0; channel < 4; channel++)
        {
            int sum = 0;
            for (int offset = -radius; offset <= radius; offset++)
            {
                int sample = Math.Clamp(x + offset, 0, width - 1);
                sum += source[(y * width + sample) * 4 + channel];
            }
            transposed[(x * height + y) * 4 + channel] = (byte)((sum + radius) / (2 * radius + 1));
        }
    }
}
