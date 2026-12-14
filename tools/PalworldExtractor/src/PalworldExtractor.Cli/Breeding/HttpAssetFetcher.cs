using System.Net;

namespace PalworldExtractor.Cli.Breeding;

/// <summary>只供 verify-breeding 下載 PalCalc 黃金基準（工單 04 前的過渡工具）；interpret 不使用網路。</summary>
public interface IHttpAssetFetcher
{
    Task<byte[]?> FetchBytesAsync(string url, CancellationToken cancellationToken = default);
}

public sealed class HttpAssetFetcher : IHttpAssetFetcher
{
    private static readonly HttpClient SharedClient = CreateHttpClient();

    public async Task<byte[]?> FetchBytesAsync(string url, CancellationToken cancellationToken = default)
    {
        using var response = await SharedClient.GetAsync(url, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60),
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("PalworldExtractor/1.0");
        return client;
    }
}
