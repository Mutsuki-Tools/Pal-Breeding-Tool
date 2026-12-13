using System.Text.Json;

namespace PalworldExtractor.Cli.Unpack;

public enum GameFolder
{
    Palworld,
    PalServer,
    PalworldModUploader,
}

public enum GamePathSource
{
    CliOption,
    EnvironmentVariable,
    ConfigFile,
    Default,
}

/// <summary>一個遊戲資料夾的設定方式：設定檔欄位、CLI 選項、環境變數、預設值與必要檔案。</summary>
public sealed record GameFolderSpec(
    GameFolder Folder,
    string ConfigKey,
    string DisplayName,
    string CliOption,
    string EnvironmentVariable,
    IReadOnlyList<string> DefaultRelativeSegments,
    IReadOnlyList<string>? PakRelativeSegments,
    IReadOnlyList<string>? ExecutableRelativeSegments)
{
    public static GameFolderSpec Palworld { get; } = new(
        GameFolder.Palworld,
        "palworld",
        "Steam 版遊戲本體",
        "--palworld-dir",
        "PALWORLD_DIR",
        [".game", "client", "Palworld"],
        ["Pal", "Content", "Paks", "Pal-Windows.pak"],
        ["Pal", "Binaries", "Win64", "Palworld-Win64-Shipping.exe"]);

    public static GameFolderSpec PalServer { get; } = new(
        GameFolder.PalServer,
        "palServer",
        "Windows 版專用伺服器",
        "--palserver-dir",
        "PALSERVER_DIR",
        [".game", "server", "PalServer"],
        ["Pal", "Content", "Paks", "Pal-WindowsServer.pak"],
        ["Pal", "Binaries", "Win64", "PalServer-Win64-Shipping.exe"]);

    public static GameFolderSpec PalworldModUploader { get; } = new(
        GameFolder.PalworldModUploader,
        "palworldModUploader",
        "官方模組上傳工具（只參考說明文件）",
        "--mod-uploader-dir",
        "PALWORLD_MOD_UPLOADER_DIR",
        [".game", "client", "PalworldModUploader"],
        null,
        null);

    public static IReadOnlyList<GameFolderSpec> All { get; } = [Palworld, PalServer, PalworldModUploader];
}

public sealed record ResolvedGamePath(GameFolderSpec Spec, string Path, GamePathSource Source)
{
    public string DescribeSource() => Source switch
    {
        GamePathSource.CliOption => $"CLI 選項 {Spec.CliOption}",
        GamePathSource.EnvironmentVariable => $"環境變數 {Spec.EnvironmentVariable}",
        GamePathSource.ConfigFile => $"本機設定檔欄位 \"{Spec.ConfigKey}\"",
        _ => "預設值",
    };
}

public sealed class GamePathException(string message) : Exception(message);

/// <summary>
/// 依「CLI 選項 &gt; 環境變數 &gt; 本機設定檔 &gt; 預設值」解析三個遊戲資料夾的路徑。只解析，不檢查存在與否。
/// </summary>
public static class GamePathResolver
{
    public static IReadOnlyDictionary<GameFolder, ResolvedGamePath> Resolve(
        IReadOnlyDictionary<string, string> cliOptions,
        Func<string, string?> environment,
        string configFilePath,
        string repoRoot)
    {
        var config = ReadConfig(configFilePath);
        var result = new Dictionary<GameFolder, ResolvedGamePath>();

        foreach (var spec in GameFolderSpec.All)
        {
            if (cliOptions.TryGetValue(spec.CliOption, out var cliValue) && !string.IsNullOrWhiteSpace(cliValue))
            {
                result[spec.Folder] = new(spec, System.IO.Path.GetFullPath(cliValue), GamePathSource.CliOption);
            }
            else if (environment(spec.EnvironmentVariable) is { } envValue && !string.IsNullOrWhiteSpace(envValue))
            {
                result[spec.Folder] = new(spec, System.IO.Path.GetFullPath(envValue), GamePathSource.EnvironmentVariable);
            }
            else if (config.TryGetValue(spec.ConfigKey, out var configValue) && !string.IsNullOrWhiteSpace(configValue))
            {
                result[spec.Folder] = new(spec, System.IO.Path.GetFullPath(configValue, repoRoot), GamePathSource.ConfigFile);
            }
            else
            {
                var segments = new List<string> { repoRoot };
                segments.AddRange(spec.DefaultRelativeSegments);
                result[spec.Folder] = new(spec, System.IO.Path.Combine([.. segments]), GamePathSource.Default);
            }
        }

        return result;
    }

    private static Dictionary<string, string> ReadConfig(string configFilePath)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(configFilePath))
        {
            return values;
        }

        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(configFilePath), new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });

            foreach (var property in doc.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    values[property.Name] = property.Value.GetString()!;
                }
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            throw new GamePathException($"無法解析遊戲路徑設定檔 {configFilePath}：{ex.Message}");
        }

        return values;
    }
}

public sealed record GameInstallFiles(string Root, string Pak, string Executable);

public static class GameInstallValidator
{
    /// <summary>確認資料夾與必要檔案存在（檔名大小寫不拘），回傳實際檔案路徑；缺少時指出是哪一個、來源與設定方法。</summary>
    public static GameInstallFiles EnsureRequiredFiles(ResolvedGamePath resolved, string configFilePath)
    {
        var spec = resolved.Spec;
        if (spec.PakRelativeSegments is null || spec.ExecutableRelativeSegments is null)
        {
            throw new InvalidOperationException($"{spec.ConfigKey} 沒有必要檔案定義。");
        }

        if (!Directory.Exists(resolved.Path))
        {
            throw new GamePathException(BuildMessage(resolved, configFilePath, $"資料夾不存在：{resolved.Path}"));
        }

        var pak = CaseInsensitivePath.Find(resolved.Path, spec.PakRelativeSegments)
            ?? throw new GamePathException(BuildMessage(resolved, configFilePath,
                $"缺少必要檔案：{System.IO.Path.Combine([resolved.Path, .. spec.PakRelativeSegments])}"));
        var exe = CaseInsensitivePath.Find(resolved.Path, spec.ExecutableRelativeSegments)
            ?? throw new GamePathException(BuildMessage(resolved, configFilePath,
                $"缺少必要檔案：{System.IO.Path.Combine([resolved.Path, .. spec.ExecutableRelativeSegments])}"));

        return new GameInstallFiles(resolved.Path, pak, exe);
    }

    private static string BuildMessage(ResolvedGamePath resolved, string configFilePath, string problem)
    {
        var spec = resolved.Spec;
        return $"""
            {spec.ConfigKey}（{spec.DisplayName}）路徑無效：{problem}
              目前路徑：{resolved.Path}（來源：{resolved.DescribeSource()}）
              設定方法（優先順序由高到低）：CLI 選項 {spec.CliOption} <dir>、環境變數 {spec.EnvironmentVariable}、本機設定檔 {configFilePath} 的 "{spec.ConfigKey}" 欄位（範本見 game-paths.example.json）。
            """;
    }
}

/// <summary>不假設檔案系統是否區分大小寫：逐層先試原樣，再以不分大小寫比對。</summary>
public static class CaseInsensitivePath
{
    public static string? Find(string root, IEnumerable<string> segments)
    {
        var current = root;
        var list = segments.ToList();
        for (var i = 0; i < list.Count; i++)
        {
            var isLast = i == list.Count - 1;
            var exact = System.IO.Path.Combine(current, list[i]);
            if (isLast ? File.Exists(exact) : Directory.Exists(exact))
            {
                current = exact;
                continue;
            }

            if (!Directory.Exists(current))
            {
                return null;
            }

            var candidates = isLast ? Directory.EnumerateFiles(current) : Directory.EnumerateDirectories(current);
            var match = candidates.FirstOrDefault(c =>
                string.Equals(System.IO.Path.GetFileName(c), list[i], StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return null;
            }

            current = match;
        }

        return current;
    }
}
