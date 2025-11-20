using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Formats;
using Berufsschule_HAM.Models;

namespace Berufsschule_HAM.Helpers;

public static class ImageHelper
{
    public static Dictionary<int, Dictionary<string, byte[]>> ImageCache = [];
    public static byte[] ResizeAndConvertToWebp(string imageString, int size = 32)
    {
        if (imageString.Length == 0) return [];
        if (ImageCache.TryGetValue(size, out Dictionary<string, byte[]>? sizeCache)
        && sizeCache.TryGetValue(imageString, out byte[]? result) && result.Length > 0)
        {
            return result;
        }
        if (sizeCache is null) ImageCache[size] = [];
        lock (ImageCache[size])
        {
            byte[] imageBytes = Convert.FromBase64String(imageString);
            using var inputStream = new MemoryStream(imageBytes);

            var decoderOptions = new DecoderOptions
            {
                TargetSize = new Size(size, size),
                SkipMetadata = true
            };

            using var image = Image.Load(decoderOptions, inputStream);

            using var outputStream = new MemoryStream();
            image.Save(outputStream, new WebpEncoder());
            result = outputStream.ToArray();
            ImageCache[size][imageString] = result;
        }
        return result;
    }

    public static async Task PreloadUsers(IEnumerable<UserModel> userModels, UserImagePreloadType? preloadType)
    {
        if (preloadType is null || preloadType == UserImagePreloadType.None) return;

        foreach (UserModel user in userModels)
        {
            if (user.JpegPhoto is null) continue;
            ResizeAndConvertToWebp(user.JpegPhoto, 48);
            if (preloadType == UserImagePreloadType.FullSized)
            {
                ResizeAndConvertToWebp(user.JpegPhoto, 256);
            }
            Thread.Sleep(10);
        }
    }
}