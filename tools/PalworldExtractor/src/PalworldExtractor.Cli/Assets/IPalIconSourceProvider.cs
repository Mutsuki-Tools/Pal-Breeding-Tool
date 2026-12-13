using System.Collections.Concurrent;
using System.Net;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Assets;

/// <summary>
/// Pluggable Pal icon asset source adhering strictly to ADR-0001
/// (only Official-Local-Client or permissive open-source licenses such as MIT/Apache-2.0/BSD/CC0;
/// non-commercial and GPL/copyleft sources are rejected).
/// </summary>
public interface IPalIconSourceProvider
{
    string ProviderId { get; }
    string SourceName { get; }
    string LicenseId { get; }

    Task<IReadOnlyDictionary<string, RawPalIconData>> FetchIconsAsync(
        PalIconLookupContext context,
        CancellationToken cancellationToken = default);
}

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

/// <summary>
/// ADR-0001 compliant official local Steam client Pal icon source reading UTexture2D mip data
/// via DT_PalCharacterIconDataTable mappings and pure-managed BCn decoding.
/// </summary>
public sealed class LocalClientPalIconSourceProvider(IAssetArchiveReader clientReader) : IPalIconSourceProvider
{
    public string ProviderId => "client";
    public string SourceName => "Palworld Local Steam Client";
    public string LicenseId => "Official-Local-Client";

    public Task<IReadOnlyDictionary<string, RawPalIconData>> FetchIconsAsync(
        PalIconLookupContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        var result = new Dictionary<string, RawPalIconData>(StringComparer.Ordinal);

        foreach (var pal in context.Pals)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var candidatePaths = new List<string>();
            if (context.OfficialIconAssetPaths.TryGetValue(pal.Id, out var softPath))
            {
                var converted = ConvertSoftObjectPathToVirtualUasset(softPath);
                if (!string.IsNullOrWhiteSpace(converted))
                {
                    candidatePaths.Add(converted);
                }
            }

            var defaultPath = $"Pal/Content/Pal/Texture/PalIcon/Normal/T_{pal.Id}_icon_normal.uasset";
            if (!candidatePaths.Contains(defaultPath, StringComparer.OrdinalIgnoreCase))
            {
                candidatePaths.Add(defaultPath);
            }

            foreach (var virtualPath in candidatePaths)
            {
                var tex = clientReader.ReadTexture(virtualPath);
                if (!tex.Succeeded || tex.BulkData is not { Length: > 0 } || tex.Width <= 0 || tex.Height <= 0)
                {
                    continue;
                }

                var rgba = UeTextureDecoder.DecodeToRgba32(tex.BulkData, tex.Width, tex.Height, tex.Format);
                result[pal.Id] = new RawPalIconData(
                    PalId: pal.Id,
                    ImageBytes: rgba,
                    Width: tex.Width,
                    Height: tex.Height,
                    IsRawRgba32: true);
                break;
            }
        }

        return Task.FromResult<IReadOnlyDictionary<string, RawPalIconData>>(result);
    }

    public static string? ConvertSoftObjectPathToVirtualUasset(string? softObjectPath)
    {
        if (string.IsNullOrWhiteSpace(softObjectPath))
        {
            return null;
        }

        var normalized = softObjectPath.Trim().Replace('\\', '/');
        var dotIdx = normalized.IndexOf('.');
        if (dotIdx > 0)
        {
            normalized = normalized[..dotIdx];
        }

        if (normalized.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "Pal/Content/" + normalized["/Game/".Length..];
        }
        else if (normalized.StartsWith("/", StringComparison.Ordinal))
        {
            normalized = normalized.TrimStart('/');
        }

        if (!normalized.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
        {
            normalized += ".uasset";
        }

        return normalized;
    }
}

/// <summary>
/// ADR-0001 compliant local directory Pal icon source (e.g., user-exported client textures from FModel or local mirror).
/// Matches <PalId>.webp/.png, <EnName>.webp/.png, or T_<PalId>_icon_normal.webp/.png (case-insensitive).
/// </summary>
public sealed class DirectoryPalIconSourceProvider(
    string iconDirectory,
    string sourceName = "Local Icon Directory",
    string licenseId = "Official-Local-Client") : IPalIconSourceProvider
{
    public string ProviderId => "dir";
    public string SourceName => sourceName;
    public string LicenseId => licenseId;

    public async Task<IReadOnlyDictionary<string, RawPalIconData>> FetchIconsAsync(
        PalIconLookupContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Directory.Exists(iconDirectory))
        {
            throw new DirectoryNotFoundException($"找不到指定的本地頭像目錄：{iconDirectory}");
        }

        var filesByName = Directory.EnumerateFiles(iconDirectory, "*.*", SearchOption.TopDirectoryOnly)
            .Where(f => f.EndsWith(".webp", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                        f.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(f => Path.GetFileName(f)!, f => f, StringComparer.OrdinalIgnoreCase);

        context.Localizations.TryGetValue("en", out var enDoc);
        var result = new Dictionary<string, RawPalIconData>(StringComparer.Ordinal);

        foreach (var pal in context.Pals)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var candidateStems = new List<string>
            {
                pal.Id,
                $"T_{pal.Id}_icon_normal",
            };

            if (enDoc is not null &&
                enDoc.Pals.TryGetValue(pal.Id, out var enEntry) &&
                !string.IsNullOrWhiteSpace(enEntry.Name))
            {
                candidateStems.Add(enEntry.Name.Trim());
            }

            string? matchedPath = null;
            foreach (var stem in candidateStems)
            {
                foreach (var ext in new[] { ".webp", ".png", ".jpg", ".jpeg" })
                {
                    if (filesByName.TryGetValue(stem + ext, out var path))
                    {
                        matchedPath = path;
                        break;
                    }
                }

                if (matchedPath is not null)
                {
                    break;
                }
            }

            if (matchedPath is not null)
            {
                var bytes = await File.ReadAllBytesAsync(matchedPath, cancellationToken);
                if (bytes.Length > 0)
                {
                    result[pal.Id] = new RawPalIconData(pal.Id, bytes);
                }
            }
        }

        return result;
    }
}
