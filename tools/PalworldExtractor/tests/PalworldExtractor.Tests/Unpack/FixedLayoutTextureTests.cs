using System.Text;
using PalworldExtractor.Cli.Unpack;
using SkiaSharp;

namespace PalworldExtractor.Tests.Unpack;

public sealed class FixedLayoutTextureTests
{
    /// <summary>依報告 §4.1 的順序組出 .uexp：SizeX、SizeY、PackedData、PF 字串、FirstMip、NumMips、bulk 標頭、（inline 像素）、mip 尺寸。</summary>
    internal static byte[] BuildUexp(
        string format, int width, int height, int flags, byte[] inlinePixels, int payloadSize, long offset,
        bool withCookedFlag = false, byte[]? prefix = null)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write(prefix ?? Encoding.ASCII.GetBytes("junk-before-texture"));
        w.Write(width);
        w.Write(height);
        w.Write(1); // PackedData
        var formatBytes = Encoding.ASCII.GetBytes(format + "\0");
        w.Write(formatBytes.Length);
        w.Write(formatBytes);
        w.Write(0); // FirstMipToSerialize
        w.Write(1); // NumMips
        if (withCookedFlag)
        {
            w.Write(1);
        }

        w.Write(flags);
        w.Write(payloadSize); // element count
        w.Write(payloadSize); // size on disk
        w.Write(offset);
        w.Write(inlinePixels);
        w.Write(width);
        w.Write(height);
        w.Write(1);
        w.Write(Encoding.ASCII.GetBytes("trailing"));
        return ms.ToArray();
    }

    private static byte[] Bgra2x2() =>
    [
        0, 0, 255, 255, /* 紅 */ 0, 255, 0, 255, /* 綠 */
        255, 0, 0, 255, /* 藍 */ 255, 255, 255, 128,
    ];

    [Fact]
    public void Export_InlineBgra_WritesPngWithSwappedChannels()
    {
        var pixels = Bgra2x2();
        var uexp = BuildUexp("PF_B8G8R8A8", 2, 2, flags: 0x40, pixels, pixels.Length, offset: 0);

        var result = FixedLayoutTexture.Decode(uexp, loadUbulk: () => throw new InvalidOperationException("不該讀 ubulk"));

        Assert.True(result.IsTexture);
        Assert.Equal("PF_B8G8R8A8", result.Format);
        using var bitmap = SKBitmap.Decode(result.Png);
        Assert.Equal(2, bitmap.Width);
        Assert.Equal(new SKColor(255, 0, 0, 255), bitmap.GetPixel(0, 0));
        Assert.Equal(new SKColor(0, 0, 255, 255), bitmap.GetPixel(0, 1));
    }

    [Fact]
    public void Export_PayloadInUbulk_ReadsAtOffset()
    {
        var pixels = Bgra2x2();
        var ubulk = new byte[100 + pixels.Length];
        pixels.CopyTo(ubulk, 100);
        var uexp = BuildUexp("PF_B8G8R8A8", 2, 2, flags: 0x100 | 0x1, [], pixels.Length, offset: 100);

        var result = FixedLayoutTexture.Decode(uexp, loadUbulk: () => ubulk);

        using var bitmap = SKBitmap.Decode(result.Png);
        Assert.Equal(new SKColor(0, 255, 0, 255), bitmap.GetPixel(1, 0));
    }

    [Fact]
    public void Export_BulkHeaderAfterCookedFlag_IsStillFound()
    {
        var pixels = Bgra2x2();
        var uexp = BuildUexp("PF_B8G8R8A8", 2, 2, flags: 0x40, pixels, pixels.Length, offset: 0, withCookedFlag: true);

        var result = FixedLayoutTexture.Decode(uexp, loadUbulk: () => null);

        Assert.True(result.IsTexture);
        Assert.Equal(2, result.Width);
    }

    [Fact]
    public void Export_Dxt1Inline_DecodesBlock()
    {
        // 一個 4x4 BC1 區塊：兩個端點色都是純白（0xFFFF），索引全 0。
        byte[] block = [0xFF, 0xFF, 0xFF, 0xFF, 0, 0, 0, 0];
        var uexp = BuildUexp("PF_DXT1", 4, 4, flags: 0x40, block, block.Length, offset: 0);

        var result = FixedLayoutTexture.Decode(uexp, loadUbulk: () => null);

        using var bitmap = SKBitmap.Decode(result.Png);
        Assert.Equal(4, bitmap.Height);
        Assert.Equal(SKColors.White, bitmap.GetPixel(3, 3));
    }

    [Fact]
    public void Decode_NoPixelFormatString_IsNotATexture()
    {
        var result = FixedLayoutTexture.Decode(Encoding.ASCII.GetBytes("material instance, no pixel format here"), loadUbulk: () => null);

        Assert.False(result.IsTexture);
    }

    [Fact]
    public void Decode_PayloadSizeDisagreesWithFormat_Throws()
    {
        var uexp = BuildUexp("PF_DXT5", 4, 4, flags: 0x40, new byte[8], 8, offset: 0);

        var ex = Assert.Throws<InvalidDataException>(() => FixedLayoutTexture.Decode(uexp, loadUbulk: () => null));

        Assert.Contains("PF_DXT5", ex.Message);
    }

    [Fact]
    public void Decode_UbulkMissing_Throws()
    {
        var uexp = BuildUexp("PF_B8G8R8A8", 2, 2, flags: 0x100, [], 16, offset: 0);

        var ex = Assert.Throws<InvalidDataException>(() => FixedLayoutTexture.Decode(uexp, loadUbulk: () => null));

        Assert.Contains(".ubulk", ex.Message);
    }
}
