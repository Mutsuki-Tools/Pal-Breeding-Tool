using System.Text;
using PalworldExtractor.Cli.Cli;
using PalworldExtractor.Cli.Probe;

Console.OutputEncoding = Encoding.UTF8;

var app = new CliApp(
    options => new Cue4ParseAssetArchiveReader(options),
    Console.Out,
    Console.Error);

return await app.RunAsync(args);
