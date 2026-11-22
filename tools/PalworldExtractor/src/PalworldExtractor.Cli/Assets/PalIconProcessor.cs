using System.Runtime.InteropServices;
using System.Security.Cryptography;
using SkiaSharp;

namespace PalworldExtractor.Cli.Assets;

public static class PalIconProcessor
{
    public const int DefaultMaxSize = 128;
    public const int DefaultWebpQuality = 85;
    public const int MaxAllowedSingleIconBytes = 256 * 1024;

    public static async Task<PalIconAssetBundle> ProcessAsync(
        IPalIconSourceProvider provider,
        PalIconLookupContext context,
        int maxSize = DefaultMaxSize,
        int webpQuality = DefaultWebpQuality,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(context);
        if (maxSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSize), "頭像最大邊長必須大於 0。");
        }

        if (webpQuality is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(webpQuality), "WebP 畫質必須介於 1–100 之間。");
        }

        AssetLicensePolicy.EnsureCompliant(provider);

        var rawIcons = await provider.FetchIconsAsync(context, cancellationToken);
        var processed = new SortedDictionary<string, ProcessedPalIcon>(StringComparer.Ordinal);

        foreach (var (palId, raw) in rawIcons.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            processed[palId] = ConvertToWebp(raw, maxSize, webpQuality);
        }

        return new PalIconAssetBundle(
            ProviderId: provider.ProviderId,
            SourceName: provider.SourceName,
            LicenseId: provider.LicenseId,
            Format: "webp",
            MaxWidth: maxSize,
            MaxHeight: maxSize,
            Icons: processed);
    }

    public static ProcessedPalIcon ConvertToWebp(RawPalIconData raw, int maxSize = DefaultMaxSize, int webpQuality = DefaultWebpQuality)
    {
        ArgumentNullException.ThrowIfNull(raw);
        if (raw.ImageBytes is null || raw.ImageBytes.Length == 0)
        {
            throw new InvalidDataException($"帕魯 {raw.PalId} 的頭像原始資料為空。");
        }

        using var sourceBitmap = DecodeBitmap(raw);
        if (sourceBitmap.Width <= 0 || sourceBitmap.Height <= 0)
        {
            throw new InvalidDataException($"帕魯 {raw.PalId} 的頭像尺寸無效：{sourceBitmap.Width}x{sourceBitmap.Height}");
        }

        SKBitmap? resizedBitmap = null;
        try
        {
            var workingBitmap = sourceBitmap;
            if (sourceBitmap.Width > maxSize || sourceBitmap.Height > maxSize)
            {
                var scale = Math.Min((double)maxSize / sourceBitmap.Width, (double)maxSize / sourceBitmap.Height);
                var targetWidth = Math.Max(1, (int)Math.Round(sourceBitmap.Width * scale));
                var targetHeight = Math.Max(1, (int)Math.Round(sourceBitmap.Height * scale));
                var targetInfo = new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, SKAlphaType.Unpremul);
                resizedBitmap = sourceBitmap.Resize(targetInfo, new SKSamplingOptions(SKCubicResampler.Mitchell))
                    ?? throw new InvalidDataException($"帕魯 {raw.PalId} 頭像縮放失敗。");
                workingBitmap = resizedBitmap;
            }

            using var image = SKImage.FromBitmap(workingBitmap);
            using var encoded = image.Encode(SKEncodedImageFormat.Webp, webpQuality)
                ?? throw new InvalidDataException($"帕魯 {raw.PalId} 頭像編碼為 WebP 失敗。");

            var webpBytes = encoded.ToArray();
            if (!IsValidWebp(webpBytes))
            {
                throw new InvalidDataException($"帕魯 {raw.PalId} 產生的 WebP 檔頭無效。");
            }

            var sha256 = Convert.ToHexStringLower(SHA256.HashData(webpBytes));
            return new ProcessedPalIcon(
                PalId: raw.PalId,
                WebpBytes: webpBytes,
                Width: workingBitmap.Width,
                Height: workingBitmap.Height,
                Sha256: sha256);
        }
        finally
        {
            resizedBitmap?.Dispose();
        }
    }

    public static bool IsValidWebp(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 12 &&
        bytes[0] == (byte)'R' &&
        bytes[1] == (byte)'I' &&
        bytes[2] == (byte)'F' &&
        bytes[3] == (byte)'F' &&
        bytes[8] == (byte)'W' &&
        bytes[9] == (byte)'E' &&
        bytes[10] == (byte)'B' &&
        bytes[11] == (byte)'P';

    private static SKBitmap DecodeBitmap(RawPalIconData raw)
    {
        if (raw.IsRawRgba32)
        {
            if (raw.Width <= 0 || raw.Height <= 0)
            {
                throw new InvalidDataException($"帕魯 {raw.PalId} 的原始 RGBA32 像素缺少有效尺寸。");
            }

            var expectedLength = raw.Width * raw.Height * 4;
            if (raw.ImageBytes.Length < expectedLength)
            {
                throw new InvalidDataException($"帕魯 {raw.PalId} 的原始 RGBA32 像素資料不足。");
            }

            var info = new SKImageInfo(raw.Width, raw.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            var bitmap = new SKBitmap(info);
            Marshal.Copy(raw.ImageBytes, 0, bitmap.GetPixels(), expectedLength);
            return bitmap;
        }

        var decoded = SKBitmap.Decode(raw.ImageBytes);
        if (decoded is null)
        {
            throw new InvalidDataException($"無法解碼帕魯 {raw.PalId} 的頭像圖檔。");
        }

        return decoded;
    }
}
