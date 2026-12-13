using A98M.Application.Technical;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace A98M.Infrastructure.Technical;

public sealed class ImageProcessingOptions
{
    public int MaxBytes { get; init; } = 10 * 1024 * 1024;
    public int MaxPixels { get; init; } = 20_000_000;
}

internal sealed class ImageProcessor(IOptions<ImageProcessingOptions> options) : IImageProcessor
{
    private const int WebpQuality = 80;
    private static readonly int[] TargetWidths = [320, 640, 1200, 1600];

    public async Task<IReadOnlyList<WebpVariant>> CreateWebpVariantsAsync(Stream content, CancellationToken cancellationToken)
    {
        var bytes = await ReadLimitedAsync(content, options.Value.MaxBytes, cancellationToken);
        using var encoded = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(encoded);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or
                SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new InvalidDataException("Expected a JPEG, PNG or WebP image.");

        var width = codec.Info.Width;
        var height = codec.Info.Height;
        if (width <= 0 || height <= 0 || (long)width * height > options.Value.MaxPixels)
            throw new InvalidDataException("Image dimensions exceed the allowed pixel count.");

        if (codec.FrameCount > 1)
            throw new InvalidDataException("Animated images are unsupported.");

        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Premul));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException("The image could not be decoded.");

        using var source = SKImage.FromBitmap(bitmap);
        var origin = codec.EncodedOrigin;
        var rotated = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var displayWidth = rotated ? height : width;
        var displayHeight = rotated ? width : height;
        var result = new List<WebpVariant>();
        foreach (var targetWidth in TargetWidths.Select(size => Math.Min(size, displayWidth)).Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var targetHeight = Math.Max(1, (int)Math.Round((double)displayHeight * targetWidth / displayWidth));
            using var surface = SKSurface.Create(new SKImageInfo(targetWidth, targetHeight))
                ?? throw new InvalidDataException("The image output could not be allocated.");
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.Scale((float)targetWidth / displayWidth, (float)targetHeight / displayHeight);
            var transform = Orientation(origin, width, height);
            surface.Canvas.Concat(in transform);
            surface.Canvas.DrawImage(source, 0, 0, new SKSamplingOptions(SKCubicResampler.Mitchell), null);
            using var resized = surface.Snapshot();
            using var webp = resized.Encode(SKEncodedImageFormat.Webp, WebpQuality)
                ?? throw new InvalidDataException("The image could not be encoded as WebP.");
            result.Add(new WebpVariant(targetWidth, targetHeight, webp.ToArray()));
        }

        return result;
    }

    private static async Task<byte[]> ReadLimitedAsync(Stream input, int maxBytes, CancellationToken cancellationToken)
    {
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (output.Length + read > maxBytes)
                throw new InvalidDataException("Image exceeds the allowed byte size.");

            output.Write(buffer, 0, read);
        }

        return output.ToArray();
    }

    private static SKMatrix Orientation(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new(0, -1, height, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new(0, -1, height, -1, 0, width, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.Identity
    };
}

