using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace PalworldExtractor.Cli.Unpack;

public enum UnpackExecutable
{
    Server,
    Client,
}

public sealed record UnpackFunction(UnpackExecutable Executable, string Address, string Name);

public sealed record ServerSection(IReadOnlyList<string> Packages, IReadOnlyList<string> RawFiles);

public sealed record ClientSection(IReadOnlyList<string> Textures, IReadOnlyList<string> PackagesWithUsmap);

public sealed record DecompileSection(string? GameVersion, IReadOnlyList<UnpackFunction> Functions);

/// <summary>匯出清單：決定要從 pak 匯出哪些路徑、要反組譯哪些函式。內容由可編輯的 JSON 檔提供，不寫死在程式中。</summary>
public sealed record UnpackList(ServerSection Server, ClientSection Client, DecompileSection Decompile);

public sealed class UnpackListException(string message) : Exception(message);

public static class UnpackListParser
{
    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static UnpackList Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new UnpackListException($"找不到匯出清單：{path}。請以 --list <file> 指定，或還原倉庫中的 tools/PalworldExtractor/unpack-list.json。");
        }

        return Parse(File.ReadAllText(path), path);
    }

    public static UnpackList Parse(string json, string sourceName)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, DocumentOptions);
        }
        catch (JsonException ex)
        {
            throw new UnpackListException($"匯出清單 {sourceName} 不是有效的 JSON：{ex.Message}");
        }

        using (doc)
        {
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                throw Error(sourceName, "(根)", "必須是 JSON 物件");
            }

            var server = GetSection(root, "server", sourceName);
            var client = GetSection(root, "client", sourceName);
            var decompile = GetSection(root, "decompile", sourceName);

            return new UnpackList(
                new ServerSection(
                    ReadPatterns(server, "server", "packages", sourceName),
                    ReadPatterns(server, "server", "rawFiles", sourceName)),
                new ClientSection(
                    ReadPatterns(client, "client", "textures", sourceName),
                    ReadPatterns(client, "client", "packagesWithUsmap", sourceName)),
                new DecompileSection(
                    decompile is { } d && d.TryGetProperty("gameVersion", out var gv) && gv.ValueKind == JsonValueKind.String ? gv.GetString() : null,
                    ReadFunctions(decompile, sourceName)));
        }
    }

    private static JsonElement? GetSection(JsonElement root, string name, string sourceName)
    {
        if (!root.TryGetProperty(name, out var section) || section.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw Error(sourceName, name, "必須是 JSON 物件");
        }

        return section;
    }

    private static IReadOnlyList<string> ReadPatterns(JsonElement? section, string sectionName, string key, string sourceName)
    {
        if (section is not { } s || !s.TryGetProperty(key, out var array) || array.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        var location = $"{sectionName}.{key}";
        if (array.ValueKind != JsonValueKind.Array)
        {
            throw Error(sourceName, location, "必須是字串陣列");
        }

        var result = new List<string>();
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(item.GetString()))
            {
                throw Error(sourceName, $"{location}[{index}]", "必須是非空字串");
            }

            result.Add(item.GetString()!.Trim().Replace('\\', '/').TrimStart('/'));
            index++;
        }

        return result;
    }

    private static IReadOnlyList<UnpackFunction> ReadFunctions(JsonElement? section, string sourceName)
    {
        if (section is not { } s || !s.TryGetProperty("functions", out var array) || array.ValueKind == JsonValueKind.Null)
        {
            return [];
        }

        if (array.ValueKind != JsonValueKind.Array)
        {
            throw Error(sourceName, "decompile.functions", "必須是物件陣列");
        }

        var result = new List<UnpackFunction>();
        var seen = new Dictionary<(UnpackExecutable, ulong), int>();
        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var location = $"decompile.functions[{index}]";
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw Error(sourceName, location, "必須是物件");
            }

            var executableText = ReadString(item, "executable");
            UnpackExecutable executable = executableText?.ToLowerInvariant() switch
            {
                "server" => UnpackExecutable.Server,
                "client" => UnpackExecutable.Client,
                _ => throw Error(sourceName, $"{location}.executable", "必須是 \"server\" 或 \"client\""),
            };

            var addressText = ReadString(item, "address");
            if (!TryParseAddress(addressText, out var address))
            {
                throw Error(sourceName, $"{location}.address", $"不是有效的十六進位位址：{addressText ?? "(缺少)"}");
            }

            var name = ReadString(item, "name");
            if (string.IsNullOrWhiteSpace(name))
            {
                throw Error(sourceName, $"{location}.name", "必須填寫函式名稱（供人閱讀與清單檔記錄）");
            }

            if (seen.TryGetValue((executable, address), out var firstIndex))
            {
                throw Error(sourceName, location, $"與 decompile.functions[{firstIndex}] 的位址重複");
            }

            seen[(executable, address)] = index;
            result.Add(new UnpackFunction(executable, $"0x{address:X}", name.Trim()));
            index++;
        }

        return result;
    }

    private static string? ReadString(JsonElement item, string key) =>
        item.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool TryParseAddress(string? text, out ulong address)
    {
        address = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var trimmed = text.Trim();
        if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
        {
            trimmed = trimmed[2..];
        }

        return trimmed.Length > 0 && ulong.TryParse(trimmed, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out address);
    }

    private static UnpackListException Error(string sourceName, string location, string problem) =>
        new($"匯出清單 {sourceName} 的 {location} 有誤：{problem}");
}

/// <summary>
/// 清單用的路徑樣式（不分大小寫）：<c>**</c> 比對任意層資料夾，<c>*</c> 比對同一層內任意字元，<c>?</c> 比對單一字元；其餘字元照字面比對。
/// </summary>
public sealed class PathPattern
{
    private readonly Regex _regex;

    public PathPattern(string pattern)
    {
        Pattern = pattern;
        var builder = new StringBuilder("^");
        var normalized = pattern.Replace('\\', '/').TrimStart('/');
        for (var i = 0; i < normalized.Length; i++)
        {
            var c = normalized[i];
            if (c == '*' && i + 1 < normalized.Length && normalized[i + 1] == '*')
            {
                var followedBySlash = i + 2 < normalized.Length && normalized[i + 2] == '/';
                builder.Append(followedBySlash ? "(?:.*/)?" : ".*");
                i += followedBySlash ? 2 : 1;
            }
            else if (c == '*')
            {
                builder.Append("[^/]*");
            }
            else if (c == '?')
            {
                builder.Append("[^/]");
            }
            else
            {
                builder.Append(Regex.Escape(c.ToString()));
            }
        }

        builder.Append('$');
        _regex = new Regex(builder.ToString(), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public string Pattern { get; }

    public bool IsMatch(string path) => _regex.IsMatch(path.Replace('\\', '/').TrimStart('/'));
}
