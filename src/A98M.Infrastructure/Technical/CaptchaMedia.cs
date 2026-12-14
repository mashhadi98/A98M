using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using A98M.Application.Technical;
using SkiaSharp;

namespace A98M.Infrastructure.Technical;

internal sealed class CaptchaMedia : ICaptchaMedia
{
    private const int SampleRate = 16000;
    private static readonly byte[] Pause = new byte[SampleRate / 5 * sizeof(short)];
    private static readonly Lazy<Dictionary<char, byte[]>> Speech = new(LoadSpeech);

    public byte[] Image(string code)
    {
        using var bitmap = new SKBitmap(228, 70);
        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { IsAntialias = true };
        using var font = new SKFont(SKTypeface.Default, 33);
        canvas.Clear(new SKColor(246, 244, 250));
        paint.Color = new SKColor(169, 155, 190, 130);
        for (var index = 0; index < 7; index++)
        {
            canvas.DrawLine(0, RandomNumberGenerator.GetInt32(70), 228,
                RandomNumberGenerator.GetInt32(70), paint);
        }
        paint.Color = new SKColor(43, 26, 61);
        for (var index = 0; index < code.Length; index++)
        {
            canvas.Save();
            canvas.Translate(15 + index * 36, RandomNumberGenerator.GetInt32(44, 58));
            canvas.RotateDegrees(RandomNumberGenerator.GetInt32(-13, 14));
            canvas.DrawText(code[index].ToString(), 0, 0, SKTextAlign.Left, font, paint);
            canvas.Restore();
        }
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    public byte[] Audio(string code)
    {
        var samples = code.Select(character => Speech.Value[character]).ToArray();
        var length = samples.Sum(sample => sample.Length + Pause.Length);
        using var output = new MemoryStream(44 + length);
        using var writer = new BinaryWriter(output, Encoding.ASCII);
        writer.Write("RIFF"u8);
        writer.Write(36 + length);
        writer.Write("WAVEfmt "u8);
        writer.Write(16); // PCM format chunk size
        writer.Write((short)1); // PCM
        writer.Write((short)1); // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * sizeof(short));
        writer.Write((short)sizeof(short));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(length);
        foreach (var sample in samples)
        {
            writer.Write(sample);
            writer.Write(Pause);
        }
        return output.ToArray();
    }

    private static Dictionary<char, byte[]> LoadSpeech()
    {
        using var resource = typeof(CaptchaMedia).Assembly.GetManifestResourceStream("CaptchaSpeech.gz")!;
        using var reader = new BinaryReader(new GZipStream(resource, CompressionMode.Decompress));
        return LocalCaptcha.Alphabet.ToDictionary(character => character, _ => reader.ReadBytes(reader.ReadInt32()));
    }
}
