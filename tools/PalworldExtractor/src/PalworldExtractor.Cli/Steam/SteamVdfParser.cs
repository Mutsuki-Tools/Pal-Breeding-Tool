using System.Text;

namespace PalworldExtractor.Cli.Steam;

public sealed class VdfObject
{
    private readonly Dictionary<string, object> _entries = new(StringComparer.OrdinalIgnoreCase);

    public void Set(string key, object value) => _entries[key] = value;

    public string? GetString(string key) =>
        _entries.TryGetValue(key, out var value) ? value as string : null;

    public VdfObject? GetObject(string key) =>
        _entries.TryGetValue(key, out var value) ? value as VdfObject : null;
}

public static class SteamVdfParser
{
    public static VdfObject? ParseRootBlock(string text, string rootKey)
    {
        var anchor = $"\"{rootKey}\"";
        var searchFrom = 0;
        while (searchFrom < text.Length)
        {
            var index = text.IndexOf(anchor, searchFrom, StringComparison.Ordinal);
            if (index < 0)
            {
                return null;
            }

            var cursor = index + anchor.Length;
            SkipWhitespace(text, ref cursor);
            if (cursor < text.Length && text[cursor] == '{')
            {
                return ParseObject(text, ref cursor);
            }

            searchFrom = index + anchor.Length;
        }

        return null;
    }

    private static VdfObject ParseObject(string text, ref int cursor)
    {
        var obj = new VdfObject();
        if (cursor >= text.Length || text[cursor] != '{')
        {
            return obj;
        }

        cursor++; // consume '{'
        while (cursor < text.Length)
        {
            SkipWhitespace(text, ref cursor);
            if (cursor >= text.Length)
            {
                break;
            }

            if (text[cursor] == '}')
            {
                cursor++;
                break;
            }

            var key = ReadToken(text, ref cursor);
            if (key is null)
            {
                break;
            }

            SkipWhitespace(text, ref cursor);
            if (cursor >= text.Length)
            {
                break;
            }

            if (text[cursor] == '{')
            {
                var child = ParseObject(text, ref cursor);
                obj.Set(key, child);
            }
            else
            {
                var value = ReadToken(text, ref cursor);
                if (value is not null)
                {
                    obj.Set(key, value);
                }
            }
        }

        return obj;
    }

    private static void SkipWhitespace(string text, ref int cursor)
    {
        while (cursor < text.Length)
        {
            var c = text[cursor];
            if (char.IsWhiteSpace(c))
            {
                cursor++;
                continue;
            }

            if (c == '/' && cursor + 1 < text.Length && text[cursor + 1] == '/')
            {
                while (cursor < text.Length && text[cursor] != '\n')
                {
                    cursor++;
                }

                continue;
            }

            break;
        }
    }

    private static string? ReadToken(string text, ref int cursor)
    {
        SkipWhitespace(text, ref cursor);
        if (cursor >= text.Length)
        {
            return null;
        }

        if (text[cursor] == '"')
        {
            cursor++;
            var sb = new StringBuilder();
            while (cursor < text.Length)
            {
                var c = text[cursor++];
                if (c == '\\' && cursor < text.Length)
                {
                    sb.Append(text[cursor++]);
                    continue;
                }

                if (c == '"')
                {
                    return sb.ToString();
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        var start = cursor;
        while (cursor < text.Length && !char.IsWhiteSpace(text[cursor]) && text[cursor] != '{' && text[cursor] != '}')
        {
            cursor++;
        }

        return cursor > start ? text[start..cursor] : null;
    }
}
