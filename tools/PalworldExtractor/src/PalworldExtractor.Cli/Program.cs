using System.Text;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Probe;
using PalworldExtractor.Cli.Steam;

Console.OutputEncoding = Encoding.UTF8;

var platform = PlatformInfo.DetectCurrent();
var bootstrap = new SteamCmdBootstrap(new HttpSteamCmdArchiveDownloader(), platform);
var steamClient = new SteamCmdClient(new ProcessRunner());
var app = new CliApp(
    bootstrap,
    steamClient,
    (pakDir, usmapPath, nativeCacheDir) => new Cue4ParseAssetArchiveReader(pakDir, usmapPath, nativeCacheDir),
    Console.Out,
    Console.Error);

return await app.RunAsync(args);
