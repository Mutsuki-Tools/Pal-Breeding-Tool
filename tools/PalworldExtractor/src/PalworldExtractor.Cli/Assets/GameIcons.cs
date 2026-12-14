using System.Security.Cryptography;
using System.Text;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Interpret;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Assets;

/// <summary>讀取遊戲貼圖（unpack 已轉成 PNG）。路徑為不含物件名稱的套件路徑，例如 <c>/Game/Pal/Texture/UI/InGame/T_icon_pal_rare</c>。</summary>
public interface ITextureSource
{
    byte[]? TryReadPng(string texturePath);
}

/// <summary>讀 <c>.cache/client-pak/textures/</c>：<c>/Game/X</c> 對應 <c>Pal/Content/X.png</c>。</summary>
public sealed class CachedTextureSource(string texturesRoot) : ITextureSource, IFirstHandFileLog
{
    public List<FirstHandTextureRead> FilesRead { get; } = [];

    public IEnumerable<FirstHandFileRecord> FirstHandFiles =>
        FilesRead.Select(f => new FirstHandFileRecord($"client-pak/textures/{f.RelativePath}", f.Sha256));

    public byte[]? TryReadPng(string texturePath)
    {
        if (!texturePath.StartsWith("/Game/", StringComparison.Ordinal))
        {
            return null;
        }

        var relative = "Pal/Content/" + texturePath["/Game/".Length..] + ".png";
        var fullPath = Path.Combine([texturesRoot, .. relative.Split('/')]);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        var bytes = File.ReadAllBytes(fullPath);
        FilesRead.Add(new FirstHandTextureRead(relative, Convert.ToHexStringLower(SHA256.HashData(bytes))));
        return bytes;
    }
}

public sealed record FirstHandTextureRead(string RelativePath, string Sha256);

public static class GameIconCategories
{
    public const string Pals = "pals";
    public const string Items = "items";
    public const string Elements = "elements";
    public const string Work = "work";
    public const string Ui = "ui";

    public static readonly IReadOnlyList<string> All = [Pals, Items, Elements, Work, Ui];
}

/// <summary>
/// 圖示鍵與遊戲貼圖的對應。帕魯與道具走遊戲的圖示資料表；屬性、工作適應性與 ui 鍵遊戲沒有資料表可查，
/// 在這裡明列，每一筆都經實機貼圖目視核對（工單 03 實作紀錄）。
/// 屬性圖示編號不照 EPalElementType 的順序；工作適應性編號除製藥（08）與採油（09）對調外與 EPalWorkSuitability 一致。
/// </summary>
public static class GameIconCatalog
{
    public const string PalIconTablePath = "Pal/Content/Pal/DataTable/Character/DT_PalCharacterIconDataTable.uasset";
    public const string ItemIconTablePath = "Pal/Content/Pal/DataTable/Item/DT_ItemIconDataTable.uasset";

    private const string MainMenu = "/Game/Pal/Texture/UI/Main_Menu/";
    private const string InGame = "/Game/Pal/Texture/UI/InGame/";

    public static readonly IReadOnlyDictionary<string, string> ElementTextures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Normal"] = MainMenu + "T_Icon_element_00",
        ["Fire"] = MainMenu + "T_Icon_element_01",
        ["Water"] = MainMenu + "T_Icon_element_02",
        ["Electricity"] = MainMenu + "T_Icon_element_03",
        ["Leaf"] = MainMenu + "T_Icon_element_04",
        ["Dark"] = MainMenu + "T_Icon_element_05",
        ["Dragon"] = MainMenu + "T_Icon_element_06",
        ["Earth"] = MainMenu + "T_Icon_element_07",
        ["Ice"] = MainMenu + "T_Icon_element_08",
    };

    public static readonly IReadOnlyDictionary<string, string> WorkTextures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["EmitFlame"] = InGame + "T_icon_palwork_00",
        ["Watering"] = InGame + "T_icon_palwork_01",
        ["Seeding"] = InGame + "T_icon_palwork_02",
        ["GenerateElectricity"] = InGame + "T_icon_palwork_03",
        ["Handcraft"] = InGame + "T_icon_palwork_04",
        ["Collection"] = InGame + "T_icon_palwork_05",
        ["Deforest"] = InGame + "T_icon_palwork_06",
        ["Mining"] = InGame + "T_icon_palwork_07",
        ["ProductMedicine"] = InGame + "T_icon_palwork_08",
        ["Cool"] = InGame + "T_icon_palwork_10",
        ["Transport"] = InGame + "T_icon_palwork_11",
        ["MonsterFarm"] = InGame + "T_icon_palwork_12",
    };

    /// <summary>藍圖 §4.2 的 ui 鍵表。</summary>
    public static readonly IReadOnlyDictionary<string, string> UiTextures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["breeding_farm"] = "/Game/Pal/Texture/BuildObject/PNG/T_icon_buildObject_BreedFarm",
        ["alpha"] = InGame + "T_icon_enemy_strong",
        ["lucky"] = InGame + "T_icon_pal_rare",
        ["nocturnal"] = MainMenu + "T_icon_timezone_night",
        ["gender_male"] = MainMenu + "T_Icon_PanGender_Male",
        ["gender_female"] = MainMenu + "T_Icon_PanGender_Female",
        ["mutation"] = InGame + "T_icon_enemy_Mutant",
    };

    /// <summary>
    /// 頭像例外清單：遊戲圖示表沒有這隻帕魯的列，暫用另一隻的頭像（維護者 2026-12-14 決定，說明檔列為已知缺口）。
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> PalPortraitSubstitutes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["PlantSlime_Flower"] = "PlantSlime",
    };
}

public sealed record GameIcon(
    string Category,
    string Key,
    byte[] WebpBytes,
    int Width,
    int Height,
    string Sha256,
    string SourceTexture,
    string? SubstituteOf = null);

public sealed record GameIconSet(
    IReadOnlyDictionary<string, IReadOnlyList<string>> ExpectedKeys,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, GameIcon>> Icons,
    IReadOnlyList<string> ResolveErrors)
{
    public string ComputeAggregateSha256(string category)
    {
        var sb = new StringBuilder();
        foreach (var (key, icon) in Icons[category].OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            sb.Append(key).Append(':').Append(icon.Sha256).Append('\n');
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }
}

public sealed record GameIconManifestEntry(
    string Directory,
    string Format,
    int Count,
    int ExpectedCount,
    double CoveragePercent,
    long TotalBytes,
    int MaxSize,
    string Sha256);

public static class GameIconPipeline
{
    public const int MaxSize = PalIconProcessor.DefaultMaxSize;
    public const string SourcesFileRelativePath = "assets/sources.json";

    public static string GetRelativePath(string category, string key) => $"assets/{category}/{key}.webp";

    public static GameIconSet Build(ExtractedCoreDataset dataset, IAssetArchiveReader serverReader, ITextureSource textures)
    {
        var errors = new List<string>();
        var palTable = ReadIconTable(serverReader, GameIconCatalog.PalIconTablePath, errors);
        var itemTable = ReadIconTable(serverReader, GameIconCatalog.ItemIconTablePath, errors);

        var sources = new Dictionary<string, List<(string Key, string? Texture, string? SubstituteOf)>>(StringComparer.Ordinal);
        foreach (var category in GameIconCategories.All)
        {
            sources[category] = [];
        }

        foreach (var pal in dataset.Pals.OrderBy(p => p.Id, StringComparer.Ordinal))
        {
            if (palTable.TryGetValue(pal.Id, out var texture))
            {
                sources[GameIconCategories.Pals].Add((pal.Id, texture, null));
            }
            else if (GameIconCatalog.PalPortraitSubstitutes.TryGetValue(pal.Id, out var substitute) &&
                     palTable.TryGetValue(substitute, out var substituteTexture))
            {
                sources[GameIconCategories.Pals].Add((pal.Id, substituteTexture, substitute));
            }
            else
            {
                sources[GameIconCategories.Pals].Add((pal.Id, null, null));
            }
        }

        var iconNames = dataset.Items
            .Select(i => i.IconName)
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => itemTable.Keys.FirstOrDefault(k => k.Equals(n, StringComparison.OrdinalIgnoreCase)) ?? n!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal);
        foreach (var iconName in iconNames)
        {
            sources[GameIconCategories.Items].Add((iconName, itemTable.GetValueOrDefault(iconName), null));
        }

        foreach (var (key, texture) in GameIconCatalog.ElementTextures)
        {
            sources[GameIconCategories.Elements].Add((key, texture, null));
        }

        foreach (var (key, texture) in GameIconCatalog.WorkTextures)
        {
            sources[GameIconCategories.Work].Add((key, texture, null));
        }

        foreach (var (key, texture) in GameIconCatalog.UiTextures)
        {
            sources[GameIconCategories.Ui].Add((key, texture, null));
        }

        var expected = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
        {
            [GameIconCategories.Pals] = dataset.Pals.Select(p => p.Id).ToList(),
            [GameIconCategories.Items] = sources[GameIconCategories.Items].Select(s => s.Key).ToList(),
            [GameIconCategories.Elements] = CoreSchemaConstants.ValidElements.ToList(),
            [GameIconCategories.Work] = CoreSchemaConstants.ImplementedWorkSuitabilities.ToList(),
            [GameIconCategories.Ui] = GameIconCatalog.UiTextures.Keys.ToList(),
        };

        var icons = new Dictionary<string, IReadOnlyDictionary<string, GameIcon>>(StringComparer.Ordinal);
        foreach (var category in GameIconCategories.All)
        {
            var converted = new SortedDictionary<string, GameIcon>(StringComparer.Ordinal);
            foreach (var (key, texture, substituteOf) in sources[category])
            {
                if (texture is null)
                {
                    errors.Add($"圖示 {category}/{key} 在遊戲圖示表中找不到對應的貼圖。");
                    continue;
                }

                var png = textures.TryReadPng(texture);
                if (png is null)
                {
                    errors.Add($"圖示 {category}/{key} 的貼圖 {texture} 不在 .cache/ 中。");
                    continue;
                }

                var webp = PalIconProcessor.ConvertToWebp(new RawPalIconData(key, png), MaxSize);
                converted[key] = new GameIcon(category, key, webp.WebpBytes, webp.Width, webp.Height, webp.Sha256, texture, substituteOf);
            }

            icons[category] = converted;
        }

        return new GameIconSet(expected, icons, errors);
    }

    /// <summary>圖示資料表：列鍵（不分大小寫）→ 不含物件名稱的貼圖套件路徑。</summary>
    private static Dictionary<string, string> ReadIconTable(IAssetArchiveReader reader, string tablePath, List<string> errors)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var table = reader.ReadStructuredDataTable(tablePath);
        if (!table.Succeeded)
        {
            errors.Add($"讀取圖示資料表 {tablePath} 失敗：{table.Error}");
            return result;
        }

        foreach (var (rowKey, fields) in table.Rows)
        {
            if (fields.TryGetValue("Icon", out var raw) && raw?.ToString() is { Length: > 0 } path && path != "None")
            {
                var dot = path.LastIndexOf('.');
                var slash = path.LastIndexOf('/');
                result[rowKey] = dot > slash ? path[..dot] : path;
            }
        }

        return result;
    }
}
