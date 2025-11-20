using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Formats;

namespace Berufsschule_HAM.Helpers;

public static class ImageHelper
{
    public static string ResizeAndConvertToBase64(byte[] imageBytes, int size = 32)
    {
        using var inputStream = new MemoryStream(imageBytes);

        var decoderOptions = new DecoderOptions
        {
            TargetSize = new Size(size, size)
        };

        using var image = Image.Load(decoderOptions, inputStream);

        int minDimension = Math.Min(image.Width, image.Height);
        var cropRectangle = new Rectangle(
            (image.Width - minDimension) / 2,
            (image.Height - minDimension) / 2,
            minDimension,
            minDimension);

        image.Mutate(x =>
        {
            x.Crop(cropRectangle);
            x.Resize(new ResizeOptions
            {
                Size = new Size(size, size),
                Mode = ResizeMode.Crop
            });
        });

        using var outputStream = new MemoryStream();
        image.Save(outputStream, new WebpEncoder());
        return Convert.ToBase64String(outputStream.GetBuffer(), 0, (int)outputStream.Length);
    }
}