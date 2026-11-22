using BCnEncoder.Decoder;
using BCnEncoder.Shared;

namespace PalworldExtractor.Cli.Assets;

public static class UeTextureDecoder
{
    public static byte[] DecodeToRgba32(byte[] bulkData, int width, int height, string? pixelFormat)
    {
        ArgumentNullException.ThrowIfNull(bulkData);
        if (width <= 0 || height <= 0)
        {
            throw new InvalidDataException($"貼圖尺寸無效：{width}x{height}");
        }

        var normalizedFormat = (pixelFormat ?? string.Empty).Trim();
        var expectedUncompressedBytes = width * height * 4;

        if (normalizedFormat.Equals("PF_R8G8B8A8", StringComparison.OrdinalIgnoreCase))
        {
            if (bulkData.Length < expectedUncompressedBytes)
            {
                throw new InvalidDataException($"PF_R8G8B8A8 像素資料長度不足（預期 {expectedUncompressedBytes}，實際 {bulkData.Length}）。");
            }

            return bulkData.AsSpan(0, expectedUncompressedBytes).ToArray();
        }

        if (normalizedFormat.Equals("PF_B8G8R8A8", StringComparison.OrdinalIgnoreCase))
        {
            if (bulkData.Length < expectedUncompressedBytes)
            {
                throw new InvalidDataException($"PF_B8G8R8A8 像素資料長度不足（預期 {expectedUncompressedBytes}，實際 {bulkData.Length}）。");
            }

            var rgba = new byte[expectedUncompressedBytes];
            for (var i = 0; i < expectedUncompressedBytes; i += 4)
            {
                rgba[i] = bulkData[i + 2];     // R
                rgba[i + 1] = bulkData[i + 1]; // G
                rgba[i + 2] = bulkData[i];     // B
                rgba[i + 3] = bulkData[i + 3]; // A
            }

            return rgba;
        }

        var compressionFormat = normalizedFormat.ToUpperInvariant() switch
        {
            "PF_DXT1" => CompressionFormat.Bc1WithAlpha,
            "PF_DXT3" => CompressionFormat.Bc2,
            "PF_DXT5" => CompressionFormat.Bc3,
            "PF_BC4" => CompressionFormat.Bc4,
            "PF_BC5" => CompressionFormat.Bc5,
            "PF_BC6H" => CompressionFormat.Bc6U,
            "PF_BC7" => CompressionFormat.Bc7,
            _ => throw new InvalidDataException($"不支援解碼的 UE 貼圖像素格式：{pixelFormat ?? "<null>"}"),
        };

        var decoder = new BcDecoder();
        var pixels = decoder.DecodeRaw(bulkData, width, height, compressionFormat);
        var output = new byte[pixels.Length * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            var offset = i * 4;
            output[offset] = pixels[i].r;
            output[offset + 1] = pixels[i].g;
            output[offset + 2] = pixels[i].b;
            output[offset + 3] = pixels[i].a;
        }

        return output;
    }
}
