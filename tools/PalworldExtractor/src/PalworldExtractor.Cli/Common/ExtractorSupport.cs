using System.Text.Encodings.Web;
using System.Text.Json;

namespace PalworldExtractor.Cli.Common;

public static class JsonDefaults
{
    public static JsonSerializerOptions PrettyUtf8 { get; } = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
}

public static class FilePermissions
{
    public static void EnsureUnixExecutable(string filePath)
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var mode = File.GetUnixFileMode(filePath);
        File.SetUnixFileMode(
            filePath,
            mode | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }
}

public sealed record CacheLayout(string RootDirectory)
{
    public string SteamCmdDirectory => Path.Combine(RootDirectory, "steamcmd");
    public string ServerDirectory => Path.Combine(RootDirectory, "palworld-server");
    public string ServerPaksDirectory => Path.Combine(ServerDirectory, "Pal", "Content", "Paks");
    public string NativeLibDirectory => Path.Combine(RootDirectory, "native");
    public string DefaultProbeReportPath => Path.Combine(RootDirectory, "probe-report.json");
    public string DefaultGoldenBreedingPath => Path.Combine(RootDirectory, "golden", "palcalc", "breeding.json");
    public string DefaultPalCalcIconsCacheDirectory => Path.Combine(RootDirectory, "assets", "palcalc");
}

public sealed record ArchiveOpenOptions(
    string PakDirectory,
    string? UsmapPath,
    string NativeLibCacheDirectory);
