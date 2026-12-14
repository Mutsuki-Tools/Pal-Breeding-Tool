using System.Runtime.InteropServices;

namespace PalworldExtractor.Cli.Common;

public sealed record PlatformInfo(
    OSPlatform OsPlatform,
    Architecture ProcessArchitecture,
    bool IsRosetta2Installed)
{
    public bool IsWindows => OsPlatform == OSPlatform.Windows;
    public bool IsMacOs => OsPlatform == OSPlatform.OSX;
    public bool IsLinux => OsPlatform == OSPlatform.Linux;
    public bool IsAppleSilicon => IsMacOs && ProcessArchitecture == Architecture.Arm64;

    public static PlatformInfo DetectCurrent()
    {
        var os = OperatingSystem.IsWindows() ? OSPlatform.Windows
            : OperatingSystem.IsMacOS() ? OSPlatform.OSX
            : OperatingSystem.IsLinux() ? OSPlatform.Linux
            : throw new PlatformNotSupportedException($"不支援的作業系統：{RuntimeInformation.OSDescription}");

        var arch = RuntimeInformation.ProcessArchitecture;
        var rosettaInstalled = !OperatingSystem.IsMacOS() || arch != Architecture.Arm64 || CheckMacOsRosetta2Installed();
        return new PlatformInfo(os, arch, rosettaInstalled);
    }

    private static bool CheckMacOsRosetta2Installed()
    {
        if (File.Exists("/Library/Apple/usr/share/rosetta/rosetta"))
        {
            return true;
        }

        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "/usr/bin/pgrep",
                Arguments = "oahd",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            if (process is null)
            {
                return false;
            }

            process.WaitForExit(3000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
