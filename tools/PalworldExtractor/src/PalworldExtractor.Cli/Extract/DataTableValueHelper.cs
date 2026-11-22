using System.Globalization;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Extract;

internal static class DataTableValueHelper
{
    public static string NormalizePath(string path) => path.Replace('\\', '/');

    public static string? NormalizeOptionalString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return raw.Trim();
    }

    public static string? StripEnumPrefix(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var sepIndex = raw.LastIndexOf("::", StringComparison.Ordinal);
        return sepIndex >= 0 ? raw[(sepIndex + 2)..] : raw;
    }

    public static string? ExtractStructKey(object? raw)
    {
        if (raw is null)
        {
            return null;
        }

        if (raw is string s)
        {
            return NormalizeOptionalString(s);
        }

        if (raw is IReadOnlyDictionary<string, object?> dict &&
            dict.TryGetValue("Key", out var inner))
        {
            return NormalizeOptionalString(inner?.ToString());
        }

        return NormalizeOptionalString(raw.ToString());
    }

    public static string? ConvertObjectPathToVirtualUasset(string? objectPath)
    {
        if (string.IsNullOrWhiteSpace(objectPath))
        {
            return null;
        }

        var normalized = NormalizePath(objectPath.Trim());
        var dotIdx = normalized.IndexOf('.');
        if (dotIdx >= 0)
        {
            normalized = normalized[..dotIdx];
        }

        if (normalized.StartsWith("/Game/", StringComparison.OrdinalIgnoreCase))
        {
            normalized = "Pal/Content/" + normalized["/Game/".Length..];
        }
        else if (normalized.StartsWith("/Script/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!normalized.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
        {
            normalized += ".uasset";
        }

        return normalized;
    }

    public static IEnumerable<IReadOnlyList<AssetExportData>> EnumeratePalBlueprintChain(
        string palId,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bpClassRows,
        IReadOnlySet<string> mountedSet,
        IAssetArchiveReader reader,
        Dictionary<string, AssetExportsReadResult> cache,
        int maxDepth = 6,
        bool stopAtMonsterBase = true)
    {
        if (!bpClassRows.TryGetValue(palId, out var bpRow))
        {
            yield break;
        }

        var path = ConvertObjectPathToVirtualUasset(GetString(bpRow, "BPClass"));
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var depth = 0; depth < maxDepth && !string.IsNullOrWhiteSpace(path); depth++)
        {
            if ((stopAtMonsterBase && path.EndsWith("BP_MonsterBase.uasset", StringComparison.OrdinalIgnoreCase)) ||
                !visited.Add(path) ||
                !mountedSet.Contains(path))
            {
                yield break;
            }

            if (!cache.TryGetValue(path, out var exportsResult))
            {
                exportsResult = reader.ReadAssetExports(path);
                cache[path] = exportsResult;
            }

            if (!exportsResult.Succeeded)
            {
                yield break;
            }

            yield return exportsResult.Exports;

            string? parentPath = null;
            foreach (var export in exportsResult.Exports)
            {
                if (!string.IsNullOrWhiteSpace(export.SuperStructPath))
                {
                    var candidate = ConvertObjectPathToVirtualUasset(export.SuperStructPath);
                    if (!string.IsNullOrWhiteSpace(candidate) &&
                        !candidate.Equals(path, StringComparison.OrdinalIgnoreCase))
                    {
                        parentPath = candidate;
                        break;
                    }
                }
            }

            path = parentPath;
        }
    }

    public static int GetRequiredInt(IReadOnlyDictionary<string, object?> fields, string key, string context)
    {
        if (fields.TryGetValue(key, out var value) && value is not null && TryToInt(value, out var parsed))
        {
            return parsed;
        }

        throw new InvalidDataException($"{context} 缺少必填整數欄位 {key}。");
    }

    public static long GetRequiredLong(IReadOnlyDictionary<string, object?> fields, string key, string context)
    {
        if (fields.TryGetValue(key, out var value) && value is not null && TryToLong(value, out var parsed))
        {
            return parsed;
        }

        throw new InvalidDataException($"{context} 缺少必填長整數欄位 {key}。");
    }

    public static double GetRequiredDouble(IReadOnlyDictionary<string, object?> fields, string key, string context)
    {
        if (fields.TryGetValue(key, out var value) && value is not null && TryToDouble(value, out var parsed))
        {
            return parsed;
        }

        throw new InvalidDataException($"{context} 缺少必填數值欄位 {key}。");
    }

    public static bool GetBool(IReadOnlyDictionary<string, object?> fields, string key)
    {
        if (!fields.TryGetValue(key, out var value) || value is null)
        {
            return false;
        }

        return value switch
        {
            bool b => b,
            string s when bool.TryParse(s, out var parsed) => parsed,
            int i => i != 0,
            _ => false,
        };
    }

    public static int GetInt(IReadOnlyDictionary<string, object?> fields, string key, int fallback = 0)
    {
        if (!fields.TryGetValue(key, out var value) || value is null)
        {
            return fallback;
        }

        return TryToInt(value, out var parsed) ? parsed : fallback;
    }

    public static double GetDouble(IReadOnlyDictionary<string, object?> fields, string key, double fallback = 0.0)
    {
        if (!fields.TryGetValue(key, out var value) || value is null)
        {
            return fallback;
        }

        return TryToDouble(value, out var parsed) ? parsed : fallback;
    }

    public static string? GetString(IReadOnlyDictionary<string, object?> fields, string key) =>
        fields.TryGetValue(key, out var value) ? value?.ToString() : null;

    public static bool TryToInt(object? value, out int parsed)
    {
        switch (value)
        {
            case int i:
                parsed = i;
                return true;
            case long l:
                parsed = (int)l;
                return true;
            case short s:
                parsed = s;
                return true;
            case byte b:
                parsed = b;
                return true;
            case float f:
                parsed = (int)Math.Round(f);
                return true;
            case double d:
                parsed = (int)Math.Round(d);
                return true;
            case string str when int.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var iParsed):
                parsed = iParsed;
                return true;
            default:
                parsed = 0;
                return false;
        }
    }

    public static bool TryToLong(object? value, out long parsed)
    {
        switch (value)
        {
            case long l:
                parsed = l;
                return true;
            case int i:
                parsed = i;
                return true;
            case short s:
                parsed = s;
                return true;
            case byte b:
                parsed = b;
                return true;
            case uint ui:
                parsed = ui;
                return true;
            case ulong ul when ul <= long.MaxValue:
                parsed = (long)ul;
                return true;
            case float f:
                parsed = (long)Math.Round(f);
                return true;
            case double d:
                parsed = (long)Math.Round(d);
                return true;
            case string str when long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var lParsed):
                parsed = lParsed;
                return true;
            default:
                parsed = 0;
                return false;
        }
    }

    public static bool TryToDouble(object? value, out double parsed)
    {
        switch (value)
        {
            case double d:
                parsed = d;
                return true;
            case float f:
                parsed = f;
                return true;
            case int i:
                parsed = i;
                return true;
            case long l:
                parsed = l;
                return true;
            case decimal m:
                parsed = (double)m;
                return true;
            case string str when double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out var dParsed):
                parsed = dParsed;
                return true;
            default:
                parsed = 0.0;
                return false;
        }
    }
}
