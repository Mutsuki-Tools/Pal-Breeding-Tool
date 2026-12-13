using PalworldExtractor.Cli.Unpack;

namespace PalworldExtractor.Tests.Unpack;

public sealed class UnpackListTests
{
    private const string ValidList = """
        {
          // 註解可以寫在清單裡
          "server": {
            "packages": ["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter"],
            "rawFiles": ["Pal/Config/DefaultGame.ini"]
          },
          "client": {
            "textures": ["Pal/Content/Pal/Texture/PalIcon/Normal/*"],
            "packagesWithUsmap": ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter"]
          },
          "decompile": {
            "gameVersion": "1.0.5.102999",
            "functions": [
              { "executable": "server", "address": "0x142D1ACF0", "name": "UPalCombiMonsterParameter::FindChildCharacterID" },
              { "executable": "server", "address": "142d1bb40", "name": "FindNearestCombiRank" }
            ]
          }
        }
        """;

    [Fact]
    public void Parse_ValidList_ReadsEverySection()
    {
        var list = UnpackListParser.Parse(ValidList, "list.json");

        Assert.Equal(["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter"], list.Server.Packages);
        Assert.Equal(["Pal/Config/DefaultGame.ini"], list.Server.RawFiles);
        Assert.Equal(["Pal/Content/Pal/Texture/PalIcon/Normal/*"], list.Client.Textures);
        Assert.Single(list.Client.PackagesWithUsmap);
        Assert.Equal("1.0.5.102999", list.Decompile.GameVersion);
        Assert.Equal(2, list.Decompile.Functions.Count);
        Assert.Equal(UnpackExecutable.Server, list.Decompile.Functions[0].Executable);
        Assert.Equal("0x142D1ACF0", list.Decompile.Functions[0].Address);
        Assert.Equal("0x142D1BB40", list.Decompile.Functions[1].Address);
        Assert.Equal("FindNearestCombiRank", list.Decompile.Functions[1].Name);
    }

    [Fact]
    public void Parse_MissingSections_DefaultToEmpty()
    {
        var list = UnpackListParser.Parse("""{ "server": { "packages": ["A/B"] } }""", "list.json");

        Assert.Empty(list.Client.Textures);
        Assert.Empty(list.Decompile.Functions);
        Assert.Null(list.Decompile.GameVersion);
    }

    [Theory]
    [InlineData("""{ "decompile": { "functions": [ { "executable": "server", "address": "0xZZ", "name": "x" } ] } }""", "decompile.functions[0].address")]
    [InlineData("""{ "decompile": { "functions": [ { "executable": "phone", "address": "0x1", "name": "x" } ] } }""", "decompile.functions[0].executable")]
    [InlineData("""{ "decompile": { "functions": [ { "executable": "server", "address": "0x1" } ] } }""", "decompile.functions[0].name")]
    [InlineData("""{ "decompile": { "functions": [ { "executable": "server", "address": "0x1", "name": "a" }, { "executable": "server", "address": "0x01", "name": "b" } ] } }""", "decompile.functions[1]")]
    [InlineData("""{ "server": { "packages": [ 3 ] } }""", "server.packages[0]")]
    [InlineData("""{ "server": { "packages": [ "" ] } }""", "server.packages[0]")]
    [InlineData("""{ "server": [] }""", "server")]
    [InlineData("""{ not json""", "list.json")]
    public void Parse_InvalidEntry_ErrorPointsAtTheEntry(string json, string expectedLocation)
    {
        var ex = Assert.Throws<UnpackListException>(() => UnpackListParser.Parse(json, "list.json"));

        Assert.Contains(expectedLocation, ex.Message);
    }

    [Fact]
    public void ShippedList_ParsesAndCoversEverySection()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "unpack-list.json")))
        {
            dir = dir.Parent;
        }

        Assert.NotNull(dir);
        var list = UnpackListParser.Load(Path.Combine(dir!.FullName, "unpack-list.json"));

        Assert.Contains(list.Server.Packages, p => p.EndsWith("DT_PalMonsterParameter", StringComparison.Ordinal));
        Assert.Contains("Pal/Config/DefaultGame.ini", list.Server.RawFiles);
        Assert.NotEmpty(list.Client.PackagesWithUsmap);
        Assert.Contains(list.Decompile.Functions, f => f.Address == "0x142D1ACF0");
    }

    // 實機冒煙（1.0.5.102999）確認的實際位置：清單必須涵蓋。
    [Theory]
    [InlineData("server", "Pal/Content/Pal/Blueprint/RaidBoss/DT_PalRaidBoss")]
    [InlineData("server", "Pal/Content/Pal/DataTable/Text/DT_PalNameText_Common")]
    [InlineData("server", "Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/DT_PalNameText_Common")]
    [InlineData("client", "Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal")]
    [InlineData("client", "Pal/Content/Pal/Texture/PalIcon/Normal/Yakushima/T_YakushimaMonster001_icon_normal")]
    public void ShippedList_CoversPathsConfirmedOnRealGameFiles(string section, string path)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "unpack-list.json")))
        {
            dir = dir.Parent;
        }

        var list = UnpackListParser.Load(Path.Combine(dir!.FullName, "unpack-list.json"));
        var patterns = section == "server" ? list.Server.Packages : list.Client.Textures;

        Assert.Contains(patterns, p => new PathPattern(p).IsMatch(path));
    }

    [Fact]
    public void Load_MissingFile_SaysWhereItLooked()
    {
        var path = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");

        var ex = Assert.Throws<UnpackListException>(() => UnpackListParser.Load(path));

        Assert.Contains(path, ex.Message);
        Assert.Contains("--list", ex.Message);
    }

    [Theory]
    [InlineData("Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter", "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter", true)]
    [InlineData("Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter", "Pal/Content/Pal/DataTable/DT_PalMonsterParameter", true)]
    [InlineData("Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter", "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter_Old", false)]
    [InlineData("Pal/Content/Pal/Texture/PalIcon/Normal/*", "pal/content/pal/texture/palicon/normal/T_SheepBall_icon_normal", true)]
    [InlineData("Pal/Content/Pal/Texture/PalIcon/Normal/*", "Pal/Content/Pal/Texture/PalIcon/Normal/Sub/T_X", false)]
    [InlineData("Pal/Content/L10N/*/Pal/DataTable/Text/DT_PalNameText?Common", "Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/DT_PalNameText_Common", true)]
    [InlineData("Pal/Content/Pal/Texture/UI/InGame/T_icon_palwork_[0-9]", "Pal/Content/Pal/Texture/UI/InGame/T_icon_palwork_[0-9]", true)]
    public void PathPattern_MatchesLikeAGlobCaseInsensitively(string pattern, string path, bool expected)
    {
        Assert.Equal(expected, new PathPattern(pattern).IsMatch(path));
    }
}
