using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Interpret;

/// <summary>讀過的一個第一手檔案：pak 內路徑、在 `.cache/server-pak/` 下的相對路徑與該檔的 SHA-256。</summary>
public sealed record FirstHandFileRead(string PakPath, string CacheRelativePath, string Sha256);

/// <summary>
/// 讀取 `unpack` 匯出到 `.cache/server-pak/` 的 CUE4Parse JSON（工單 02），
/// 以 <see cref="IAssetArchiveReader"/> 的形式提供給現行抽取程式。
/// 值的型別比照 <see cref="Cue4ParseAssetArchiveReader"/>：整數為 int（超出範圍為 long）、
/// 浮點數為 float、FName／列舉為字串、FText 為顯示文字、軟物件路徑為 AssetPathName、
/// 物件參照在非結構化模式為物件名稱、結構化模式為 `/Game/...` 完整路徑。
/// </summary>
public sealed class CachedPakJsonReader : IAssetArchiveReader, IFirstHandFileLog
{
    private const string PakContentPrefix = "Pal/Content/";
    private readonly string _root;
    private readonly Dictionary<string, string> _filesByPakPath = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FirstHandFileRead> _filesRead = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, JsonElement> _documentCache = new(StringComparer.OrdinalIgnoreCase);

    public CachedPakJsonReader(string serverPakDirectory)
    {
        _root = Path.GetFullPath(serverPakDirectory);
        if (!Directory.Exists(_root))
        {
            throw new DirectoryNotFoundException($"找不到伺服器 pak 的第一手匯出目錄：{_root}（請先執行 unpack）");
        }

        foreach (var file in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_root, file).Replace('\\', '/');
            var pakPath = relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                ? relative[..^".json".Length] + ".uasset"
                : relative;
            _filesByPakPath[pakPath] = relative;
        }
    }

    public bool UsedUsmap => false;
    public string? UsmapPath => null;

    /// <summary>本次讀過的第一手檔案，依 pak 內路徑排序。</summary>
    public IReadOnlyList<FirstHandFileRead> FilesRead =>
        _filesRead.Values.OrderBy(f => f.PakPath, StringComparer.Ordinal).ToList();

    public IEnumerable<FirstHandFileRecord> FirstHandFiles =>
        FilesRead.Select(f => new FirstHandFileRecord($"server-pak/{f.CacheRelativePath}", f.Sha256));

    public IReadOnlyCollection<string> ListMountedFiles() => _filesByPakPath.Keys.ToList();

    public TableReadResult ReadDataTable(string virtualPath) => ReadTable(virtualPath, structured: false);

    public TableReadResult ReadStructuredDataTable(string virtualPath) => ReadTable(virtualPath, structured: true);

    public AssetExportsReadResult ReadAssetExports(string virtualPath)
    {
        if (!TryLoad(virtualPath, out var exports, out var error))
        {
            return AssetExportsReadResult.Fail(error);
        }

        var result = new List<AssetExportData>();
        foreach (var export in exports.EnumerateArray())
        {
            var properties = new Dictionary<string, object?>(StringComparer.Ordinal);
            if (export.TryGetProperty("Properties", out var props) && props.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in props.EnumerateObject())
                {
                    properties[prop.Name] = Convert(prop.Value, structured: true);
                }
            }

            string? superStructPath = null;
            if (export.TryGetProperty("SuperStruct", out var super) && super.ValueKind == JsonValueKind.Object)
            {
                superStructPath = ObjectReferencePath(super);
            }

            result.Add(new AssetExportData(
                Name: GetString(export, "Name") ?? string.Empty,
                ExportType: GetString(export, "Type") ?? string.Empty,
                SuperStructPath: superStructPath,
                Properties: properties));
        }

        return AssetExportsReadResult.Ok(result);
    }

    public string? ReadTextFile(string virtualPath)
    {
        var bytes = ReadRawFile(virtualPath);
        return bytes is null ? null : Encoding.UTF8.GetString(bytes);
    }

    public byte[]? ReadRawFile(string virtualPath)
    {
        if (!_filesByPakPath.TryGetValue(Normalize(virtualPath), out var relative))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(Path.Combine(_root, relative));
        Record(Normalize(virtualPath), relative, bytes);
        return bytes;
    }

    public TextureProbeInfo InspectTexture(string virtualPath) =>
        new(false, 0, 0, null, 0, false, "第一手匯出的 JSON 不含貼圖；貼圖請讀 .cache/client-pak/textures。");

    public LocresProbeInfo InspectLocres(string virtualPath) =>
        new(false, 0, 0, [], "第一手匯出不含 .locres（Palworld 的文字都在文字表資料表中）。");

    public void Dispose()
    {
    }

    private TableReadResult ReadTable(string virtualPath, bool structured)
    {
        if (!TryLoad(virtualPath, out var exports, out var error))
        {
            return TableReadResult.Fail(error);
        }

        foreach (var export in exports.EnumerateArray())
        {
            if (!export.TryGetProperty("Rows", out var rowsElement) || rowsElement.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var rows = new Dictionary<string, IReadOnlyDictionary<string, object?>>(StringComparer.Ordinal);
            foreach (var row in rowsElement.EnumerateObject())
            {
                var fields = new Dictionary<string, object?>(StringComparer.Ordinal);
                if (row.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var field in row.Value.EnumerateObject())
                    {
                        fields[field.Name] = Convert(field.Value, structured);
                    }
                }

                rows[row.Name] = fields;
            }

            return TableReadResult.Ok(rows);
        }

        var types = string.Join(", ", exports.EnumerateArray().Select(e => GetString(e, "Type")).Distinct());
        return TableReadResult.Fail($"套件內找不到資料表（實際 export 類型：{types}）");
    }

    private bool TryLoad(string virtualPath, out JsonElement exports, out string error)
    {
        var pakPath = Normalize(virtualPath);
        if (_documentCache.TryGetValue(pakPath, out exports))
        {
            error = string.Empty;
            return true;
        }

        if (!_filesByPakPath.TryGetValue(pakPath, out var relative) ||
            !relative.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            error = $"第一手匯出中找不到 {pakPath}（確認 unpack-list.json 有列出它並重新執行 unpack）";
            return false;
        }

        try
        {
            var bytes = File.ReadAllBytes(Path.Combine(_root, relative));
            using var document = JsonDocument.Parse(bytes);
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                error = $"{relative} 不是 CUE4Parse 的 export 陣列";
                return false;
            }

            exports = document.RootElement.Clone();
            _documentCache[pakPath] = exports;
            Record(pakPath, relative, bytes);
            error = string.Empty;
            return true;
        }
        catch (JsonException ex)
        {
            error = $"{relative} 不是有效的 JSON：{ex.Message}";
            return false;
        }
    }

    private void Record(string pakPath, string relative, byte[] bytes)
    {
        if (!_filesRead.ContainsKey(pakPath))
        {
            var canonical = _filesByPakPath.Keys.First(k => k.Equals(pakPath, StringComparison.OrdinalIgnoreCase));
            _filesRead[pakPath] = new FirstHandFileRead(canonical, relative, System.Convert.ToHexStringLower(SHA256.HashData(bytes)));
        }
    }

    private static string Normalize(string virtualPath) => virtualPath.Replace('\\', '/').TrimStart('/');

    private static object? Convert(JsonElement value, bool structured)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null:
            case JsonValueKind.Undefined:
                return null;
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.String:
                return value.GetString();
            case JsonValueKind.Number:
                return ConvertNumber(value);
            case JsonValueKind.Array:
                return ConvertArray(value, structured);
            case JsonValueKind.Object:
                return ConvertObject(value, structured);
            default:
                return value.ToString();
        }
    }

    private static object ConvertNumber(JsonElement value)
    {
        var raw = value.GetRawText();
        var isInteger = raw.IndexOfAny(['.', 'e', 'E']) < 0;
        if (isInteger)
        {
            if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                return i;
            }

            if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
            {
                return l;
            }

            return ulong.Parse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        // CUE4Parse 以最短往返格式寫出 float，解析回 float 會得到同一個位元值。
        return float.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private static object ConvertArray(JsonElement array, bool structured)
    {
        var items = array.EnumerateArray().ToList();
        var isMap = items.Count > 0 && items.All(IsMapEntry);
        if (structured)
        {
            if (isMap)
            {
                return items
                    .Select(e => new KeyValuePair<object?, object?>(
                        Convert(e.GetProperty("Key"), structured: true),
                        Convert(e.GetProperty("Value"), structured: true)))
                    .ToList();
            }

            return items.Select(e => Convert(e, structured: true)).ToList();
        }

        // 與 Cue4ParseAssetArchiveReader.SummarizeEnumerable 相同：最多前 8 項的文字摘要。
        var summarized = isMap
            ? items.Select(e => Summarize(e))
            : items.Select(e => Convert(e, structured: false)?.ToString() ?? "null");
        return "[" + string.Join(", ", summarized.Take(8)) + "]";
    }

    private static object? ConvertObject(JsonElement obj, bool structured)
    {
        if (TryConvertSpecialObject(obj, structured, out var special))
        {
            return special;
        }

        if (structured)
        {
            var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var prop in obj.EnumerateObject())
            {
                dict[prop.Name] = Convert(prop.Value, structured: true);
            }

            return dict;
        }

        return Summarize(obj);
    }

    private static string Summarize(JsonElement obj)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            return Convert(obj, structured: false)?.ToString() ?? "null";
        }

        var pairs = obj.EnumerateObject()
            .Take(8)
            .Select(p => $"{p.Name}={Convert(p.Value, structured: false)}");
        return "{" + string.Join(", ", pairs) + "}";
    }

    private static bool TryConvertSpecialObject(JsonElement obj, bool structured, out object? converted)
    {
        // FText（Base 歷程）：顯示 LocalizedString；CultureInvariant 歷程：顯示原字串。
        if (obj.TryGetProperty("SourceString", out var source) && obj.TryGetProperty("Key", out _))
        {
            converted = obj.TryGetProperty("LocalizedString", out var localized) && localized.ValueKind == JsonValueKind.String
                ? localized.GetString()
                : source.GetString();
            return true;
        }

        if (HasExactly(obj, "CultureInvariantString"))
        {
            converted = obj.GetProperty("CultureInvariantString").GetString();
            return true;
        }

        // FSoftObjectPath
        if (HasExactly(obj, "AssetPathName", "SubPathString"))
        {
            converted = obj.GetProperty("AssetPathName").GetString();
            return true;
        }

        // FPackageIndex：非結構化為物件名稱，結構化為 `/Game/...套件.物件` 完整路徑
        if (HasExactly(obj, "ObjectName", "ObjectPath"))
        {
            converted = structured ? ObjectReferencePath(obj) : ObjectReferenceName(obj);
            return true;
        }

        converted = null;
        return false;
    }

    private static bool IsMapEntry(JsonElement element) => HasExactly(element, "Key", "Value");

    private static bool HasExactly(JsonElement obj, params string[] names)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var count = 0;
        foreach (var prop in obj.EnumerateObject())
        {
            if (!names.Contains(prop.Name, StringComparer.Ordinal))
            {
                return false;
            }

            count++;
        }

        return count == names.Length;
    }

    /// <summary>`BlueprintGeneratedClass'BP_X_C'` → `BP_X_C`；`Class'A:B'` → `B`。</summary>
    private static string? ObjectReferenceName(JsonElement obj)
    {
        var objectName = GetString(obj, "ObjectName");
        if (string.IsNullOrEmpty(objectName))
        {
            return null;
        }

        var start = objectName.IndexOf('\'');
        var end = objectName.LastIndexOf('\'');
        var inner = start >= 0 && end > start ? objectName[(start + 1)..end] : objectName;
        var colon = inner.LastIndexOf(':');
        var dot = inner.LastIndexOf('.');
        var cut = Math.Max(colon, dot);
        return cut >= 0 ? inner[(cut + 1)..] : inner;
    }

    /// <summary>
    /// 物件參照的完整路徑，比照 CUE4Parse 的 `ResolvedObject.GetPathName()`：
    /// `Pal/Content/X/BP_A.0` ＋ `BP_A_C` → `/Game/X/BP_A.BP_A_C`；`/Script/Pal` ＋ `PalFoo` → `/Script/Pal.PalFoo`。
    /// </summary>
    private static string? ObjectReferencePath(JsonElement obj)
    {
        var objectPath = GetString(obj, "ObjectPath");
        var objectName = GetString(obj, "ObjectName");
        if (string.IsNullOrEmpty(objectPath))
        {
            return ObjectReferenceName(obj);
        }

        var packagePath = objectPath;
        var lastDot = packagePath.LastIndexOf('.');
        if (lastDot > packagePath.LastIndexOf('/') && int.TryParse(packagePath[(lastDot + 1)..], out _))
        {
            packagePath = packagePath[..lastDot];
        }

        if (packagePath.StartsWith(PakContentPrefix, StringComparison.OrdinalIgnoreCase))
        {
            packagePath = "/Game/" + packagePath[PakContentPrefix.Length..];
        }

        var inner = objectName;
        if (!string.IsNullOrEmpty(objectName))
        {
            var start = objectName.IndexOf('\'');
            var end = objectName.LastIndexOf('\'');
            if (start >= 0 && end > start)
            {
                inner = objectName[(start + 1)..end];
            }
        }

        return string.IsNullOrEmpty(inner) ? packagePath : $"{packagePath}.{inner}";
    }

    private static string? GetString(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
