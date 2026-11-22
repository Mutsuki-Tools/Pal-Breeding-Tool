namespace PalworldExtractor.Cli.Steam;

public interface ISteamCmdArchiveDownloader
{
    Task DownloadAsync(string url, string destinationPath, CancellationToken cancellationToken = default);
}

public sealed class HttpSteamCmdArchiveDownloader : ISteamCmdArchiveDownloader
{
    private static readonly HttpClient SharedHttpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(5),
    };

    private readonly HttpClient _httpClient;

    public HttpSteamCmdArchiveDownloader(HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? SharedHttpClient;
    }

    public async Task DownloadAsync(string url, string destinationPath, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(destinationPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using var response = await _httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var sourceStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        await using var destinationStream = File.Create(destinationPath);
        await sourceStream.CopyToAsync(destinationStream, cancellationToken);
    }
}
