using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Common;

namespace PalworldExtractor.Tests.Probe;

public sealed class OodleLibraryInstallerTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"oodle-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_dir))
        {
            Directory.Delete(_dir, recursive: true);
        }
    }

    private static readonly PlatformInfo LinuxArm64 = new(OSPlatform.Linux, Architecture.Arm64, IsRosetta2Installed: true);

    private static byte[] MakeZip(string entryName, string content)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(zip.CreateEntry(entryName).Open());
            writer.Write(content);
        }

        return ms.ToArray();
    }

    private static string Sha(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    [Fact]
    public void PinnedHashes_CoverWindowsAndLinuxReleaseZips()
    {
        Assert.Equal(
            ["clang-cl-x64-release.zip", "gcc-arm64-release.zip", "gcc-x64-release.zip", "msvc-arm64-release.zip"],
            OodleLibraryInstaller.PinnedZipSha256.Keys.Order());
        Assert.Equal(
            "fb698deb4f725ade94e2dfe16d9628e13a6a699cc21fc4c3d742bd061a065f40",
            OodleLibraryInstaller.PinnedZipSha256["gcc-arm64-release.zip"]);
    }

    [Fact]
    public void Ensure_DownloadMatchesPinnedHash_ExtractsLibrary()
    {
        var zip = MakeZip("lib/liboodle-data-shared.so", "dylib-bytes");
        var installer = new OodleLibraryInstaller(_ => zip, new Dictionary<string, string> { ["gcc-arm64-release.zip"] = Sha(zip) });

        var path = installer.Ensure(_dir, LinuxArm64);

        Assert.Equal("dylib-bytes", File.ReadAllText(path));
        Assert.EndsWith("liboodle-data-shared.so", path);
    }

    [Fact]
    public void Ensure_HashMismatch_RefusesAndWritesNothing()
    {
        var zip = MakeZip("liboodle-data-shared.so", "tampered");
        var installer = new OodleLibraryInstaller(_ => zip, new Dictionary<string, string> { ["gcc-arm64-release.zip"] = new string('0', 64) });

        var ex = Assert.Throws<NativeLibraryVerificationException>(() => installer.Ensure(_dir, LinuxArm64));

        Assert.Contains("SHA-256", ex.Message);
        Assert.Contains(new string('0', 64), ex.Message);
        Assert.Contains(Sha(zip), ex.Message);
        Assert.False(Directory.Exists(_dir) && Directory.EnumerateFiles(_dir).Any());
    }

    [Fact]
    public void Ensure_VerifiedLibraryAlreadyPresent_DoesNotDownloadAgain()
    {
        var zip = MakeZip("liboodle-data-shared.so", "dylib-bytes");
        var downloads = 0;
        var installer = new OodleLibraryInstaller(_ => { downloads++; return zip; }, new Dictionary<string, string> { ["gcc-arm64-release.zip"] = Sha(zip) });

        installer.Ensure(_dir, LinuxArm64);
        installer.Ensure(_dir, LinuxArm64);

        Assert.Equal(1, downloads);
    }

    [Fact]
    public void Ensure_LibraryPresentWithoutVerificationRecord_IsReplacedByVerifiedDownload()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "liboodle-data-shared.so"), "unknown-origin");
        var zip = MakeZip("liboodle-data-shared.so", "dylib-bytes");
        var installer = new OodleLibraryInstaller(_ => zip, new Dictionary<string, string> { ["gcc-arm64-release.zip"] = Sha(zip) });

        var path = installer.Ensure(_dir, LinuxArm64);

        Assert.Equal("dylib-bytes", File.ReadAllText(path));
    }

    [Fact]
    public void Ensure_ZipHasNoLibraryForThisPlatform_ExplainsWithZipContents()
    {
        var zip = MakeZip("lib/liboodle-data-shared.dylib", "mach-o");
        var installer = new OodleLibraryInstaller(_ => zip, new Dictionary<string, string> { ["gcc-arm64-release.zip"] = Sha(zip) });

        var ex = Assert.Throws<NativeLibraryVerificationException>(() => installer.Ensure(_dir, LinuxArm64));

        Assert.Contains("lib/liboodle-data-shared.dylib", ex.Message);
        Assert.Contains(".so", ex.Message);
    }
}
