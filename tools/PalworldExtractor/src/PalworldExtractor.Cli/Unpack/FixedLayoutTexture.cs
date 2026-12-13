using System.Buffers.Binary;
using System.Text;
using PalworldExtractor.Cli.Assets;
using SkiaSharp;

namespace PalworldExtractor.Cli.Unpack;

public sealed record DecodedTexture(bool IsTexture, string? Format, int Width, int Height, byte[] Png)
{
    public static DecodedTexture NotATexture { get; } = new(false, null, 0, 0, []);
}

/// <summary>
/// 不需 usmap 的 UTexture2D 固定結構解析（可行性報告 §4.1）：
/// 在 .uexp 中找像素格式 FString，前 12 bytes 為 SizeX／SizeY／PackedData，
/// 其後為 FirstMipToSerialize、NumMips 與第一個 mip 的 bulk 標頭（旗標、元素數、磁碟大小、int64 偏移）。
/// 旗標含 0x40 時像素緊接標頭（inline），含 0x100 時從同名 .ubulk 的偏移讀取。
/// </summary>
public static class FixedLayoutTexture
{
    private const int BulkInline = 0x40;
    private const int BulkSeparateFile = 0x100;
    private static readonly byte[] PixelFormatPrefix = Encoding.ASCII.GetBytes("PF_");

    public static DecodedTexture Decode(byte[] uexp, Func<byte[]?> loadUbulk)
    {
        var located = Locate(uexp);
        if (located is null)
        {
            return DecodedTexture.NotATexture;
        }

        var (format, sizeX, sizeY, afterString) = located.Value;
        var firstMip = ReadInt32(uexp, afterString);
        var mipWidth = Math.Max(1, sizeX >> Math.Max(0, firstMip));
        var mipHeight = Math.Max(1, sizeY >> Math.Max(0, firstMip));
        var expected = ExpectedPayloadSize(format, mipWidth, mipHeight);

        // 先試 NumMips 後緊接 bulk 標頭；若對不上，再試略過一個 int32（cooked 旗標）。
        var headerStart = afterString + 8;
        BulkHeader? header = null;
        foreach (var candidate in new[] { headerStart, headerStart + 4 })
        {
            var h = TryReadHeader(uexp, candidate);
            if (h is not null &&
                (h.Value.Flags & (BulkInline | BulkSeparateFile)) != 0 &&
                (expected is null || h.Value.SizeOnDisk == expected))
            {
                header = h;
                break;
            }
        }

        if (header is null)
        {
            var found = TryReadHeader(uexp, headerStart);
            throw new InvalidDataException(
                $"{format} {mipWidth}x{mipHeight} 的 bulk 標頭對不上：預期像素資料 {expected?.ToString() ?? "未知"} bytes，" +
                $"標頭記錄 {found?.SizeOnDisk.ToString() ?? "無法讀取"} bytes。");
        }

        var bulk = header.Value;
        byte[] payload;
        if ((bulk.Flags & BulkInline) != 0)
        {
            var start = bulk.EndPosition;
            if (start + bulk.SizeOnDisk > uexp.Length)
            {
                throw new InvalidDataException($"{format} inline 像素資料超出 .uexp 長度。");
            }

            payload = uexp.AsSpan(start, bulk.SizeOnDisk).ToArray();
        }
        else if ((bulk.Flags & BulkSeparateFile) != 0)
        {
            var ubulk = loadUbulk() ?? throw new InvalidDataException($"{format} 貼圖的像素在 .ubulk，但找不到同名 .ubulk 檔。");
            if (bulk.Offset < 0 || bulk.Offset + bulk.SizeOnDisk > ubulk.Length)
            {
                throw new InvalidDataException($"{format} 貼圖的 .ubulk 偏移 {bulk.Offset}+{bulk.SizeOnDisk} 超出檔案長度 {ubulk.Length}。");
            }

            payload = ubulk.AsSpan((int)bulk.Offset, bulk.SizeOnDisk).ToArray();
        }
        else
        {
            throw new InvalidDataException($"{format} 貼圖的 bulk 旗標 0x{bulk.Flags:X} 不是 inline 也不在 .ubulk，無法以固定結構解析。");
        }

        var rgba = UeTextureDecoder.DecodeToRgba32(payload, mipWidth, mipHeight, format);
        return new DecodedTexture(true, format, mipWidth, mipHeight, EncodePng(rgba, mipWidth, mipHeight));
    }

    private static (string Format, int SizeX, int SizeY, int AfterString)? Locate(byte[] data)
    {
        var span = data.AsSpan();
        var searchFrom = 0;
        while (true)
        {
            var relative = span[searchFrom..].IndexOf(PixelFormatPrefix);
            if (relative < 0)
            {
                return null;
            }

            var stringStart = searchFrom + relative;
            searchFrom = stringStart + 1;
            var lengthPos = stringStart - 4;
            if (lengthPos < 12)
            {
                continue;
            }

            var length = ReadInt32(data, lengthPos);
            if (length < 5 || length > 64 || stringStart + length > data.Length || data[stringStart + length - 1] != 0)
            {
                continue;
            }

            var text = Encoding.ASCII.GetString(data, stringStart, length - 1);
            if (!text.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            {
                continue;
            }

            var sizeX = ReadInt32(data, lengthPos - 12);
            var sizeY = ReadInt32(data, lengthPos - 8);
            if (sizeX <= 0 || sizeY <= 0 || sizeX > 16384 || sizeY > 16384)
            {
                continue;
            }

            return (text, sizeX, sizeY, stringStart + length);
        }
    }

    private readonly record struct BulkHeader(int Flags, int ElementCount, int SizeOnDisk, long Offset, int EndPosition);

    private static BulkHeader? TryReadHeader(byte[] data, int pos)
    {
        if (pos + 20 > data.Length)
        {
            return null;
        }

        var flags = ReadInt32(data, pos);
        var elements = ReadInt32(data, pos + 4);
        var size = ReadInt32(data, pos + 8);
        var offset = BinaryPrimitives.ReadInt64LittleEndian(data.AsSpan(pos + 12, 8));
        if (size <= 0 || elements < 0)
        {
            return null;
        }

        return new BulkHeader(flags, elements, size, offset, pos + 20);
    }

    private static int? ExpectedPayloadSize(string format, int width, int height)
    {
        var blocks = ((width + 3) / 4) * ((height + 3) / 4);
        return format.ToUpperInvariant() switch
        {
            "PF_DXT1" or "PF_BC4" => blocks * 8,
            "PF_DXT3" or "PF_DXT5" or "PF_BC5" or "PF_BC6H" or "PF_BC7" => blocks * 16,
            "PF_B8G8R8A8" or "PF_R8G8B8A8" => width * height * 4,
            _ => null,
        };
    }

    private static int ReadInt32(byte[] data, int pos) =>
        BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(pos, 4));

    private static byte[] EncodePng(byte[] rgba, int width, int height)
    {
        var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        using var bitmap = new SKBitmap(info);
        System.Runtime.InteropServices.Marshal.Copy(rgba, 0, bitmap.GetPixels(), rgba.Length);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }
}
