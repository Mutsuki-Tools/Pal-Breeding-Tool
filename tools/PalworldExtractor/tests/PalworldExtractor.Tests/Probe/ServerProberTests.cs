using System.Text.Json;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Tests.Probe;

public sealed class ServerProberTests
{
    [Fact]
    public void Probe_ReportsTargetTableInventoryAndDeserializationWithoutUsmap()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset",
                "Pal/Content/Pal/DataTable/Character/DT_PalCombiUnique.uasset",
                "Pal/Content/Pal/DataTable/PassiveSkill/DT_PassiveSkill_Main.uasset",
                "Pal/Content/Pal/DataTable/Custom/DT_PalCustomNewTable.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["SheepBall"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["ZukanIndex"] = 1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1470,
                        },
                    }),
                ["Pal/Content/Pal/DataTable/Character/DT_PalCombiUnique.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["Combo1"] = new Dictionary<string, object?>
                        {
                            ["ParentTribeA"] = "EPalTribeID::Relaxaurus",
                            ["ParentTribeB"] = "EPalTribeID::Sparkit",
                            ["ChildCharacterID"] = "ThunderDragonMan",
                        },
                    }),
                ["Pal/Content/Pal/DataTable/PassiveSkill/DT_PassiveSkill_Main.uasset"] = TableReadResult.Fail("Simulated parse error"),
            });

        var prober = new ServerProber(reader);
        var report = prober.Probe(pakDirectory: "/fake/Paks", buildId: "25247047");

        Assert.False(report.UsedUsmap);
        Assert.Equal("25247047", report.BuildId);
        Assert.Equal(4, report.TotalMountedFiles);

        var monsterTable = Assert.Single(report.TargetTables, t => t.TableName == "DT_PalMonsterParameter");
        Assert.True(monsterTable.Exists);
        Assert.True(monsterTable.DeserializationSucceeded);
        Assert.True(monsterTable.DeserializedWithoutUsmap);
        Assert.Equal(1, monsterTable.RowCount);
        Assert.Contains("CombiRank", monsterTable.Columns);

        var passiveTable = Assert.Single(report.TargetTables, t => t.TableName == "DT_PassiveSkill_Main");
        Assert.True(passiveTable.Exists);
        Assert.False(passiveTable.DeserializationSucceeded);
        Assert.Contains("Simulated parse error", passiveTable.Error);

        var missingTable = Assert.Single(report.TargetTables, t => t.TableName == "DT_ItemDataTable");
        Assert.False(missingTable.Exists);

        Assert.Contains("Pal/Content/Pal/DataTable/Custom/DT_PalCustomNewTable.uasset", report.DiscoveredDataTablePaths);
    }

    [Fact]
    public void Probe_ClassifiesMonsterCategoriesAndComputesFlagDistributions()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["SheepBall"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = false,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = 1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1470,
                            ["IgnoreCombi"] = false,
                        },
                        ["Umihebi_Fire"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = false,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = 101,
                            ["ZukanIndexSuffix"] = "B",
                            ["CombiRank"] = 315,
                            ["IgnoreCombi"] = false,
                        },
                        ["TerrariaSlime"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = false,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = -1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1200,
                            ["IgnoreCombi"] = true,
                        },
                        ["BOSS_SheepBall"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = true,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = 1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1470,
                            ["IgnoreCombi"] = false,
                        },
                        ["GYM_ElecPanda"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = true,
                            ["IsTowerBoss"] = true,
                            ["ZukanIndex"] = -1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 9999,
                            ["IgnoreCombi"] = true,
                        },
                        ["Male_DarkTrader01"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = false,
                            ["IsBoss"] = false,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = -1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 9999,
                            ["IgnoreCombi"] = true,
                        },
                    }),
            });

        var prober = new ServerProber(reader);
        var report = prober.Probe(pakDirectory: "/fake/Paks");

        Assert.NotNull(report.MonsterAnalysis);
        Assert.Equal(6, report.MonsterAnalysis.TotalRows);
        Assert.Equal(1, report.MonsterAnalysis.Categories["RegularPal"].Count);
        Assert.Equal(1, report.MonsterAnalysis.Categories["SubspeciesPal"].Count);
        Assert.Equal(1, report.MonsterAnalysis.Categories["SpecialOrCollabPal"].Count);
        Assert.Equal(1, report.MonsterAnalysis.Categories["BossVariant"].Count);
        Assert.Equal(1, report.MonsterAnalysis.Categories["GymTowerBoss"].Count);
        Assert.Equal(1, report.MonsterAnalysis.Categories["HumanNpc"].Count);

        var special = report.MonsterAnalysis.Categories["SpecialOrCollabPal"];
        Assert.Equal(1, special.FlagDistributions["IgnoreCombi"]["True"]);
        Assert.Contains(special.Samples, s => s.RowKey == "TerrariaSlime");
        Assert.Equal(3, report.MonsterAnalysis.CandidateFilterCounts["IsPal_NotBoss_NotTowerBoss"]);
        Assert.Equal(2, report.MonsterAnalysis.CandidateFilterCounts["IsPal_NotBoss_NotTowerBoss_ZukanPositive"]);
    }

    [Fact]
    public void Probe_ClassifiesNonPalWithBossFlagAsHumanNpc()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["BOSS_HumanLeader"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = false,
                            ["IsBoss"] = true,
                            ["IsTowerBoss"] = false,
                            ["ZukanIndex"] = -1,
                        },
                    }),
            });

        var report = new ServerProber(reader).Probe(pakDirectory: "/fake/Paks");

        Assert.Equal(1, report.MonsterAnalysis!.Categories["HumanNpc"].Count);
        Assert.Equal(0, report.MonsterAnalysis.Categories["BossVariant"].Count);
    }

    [Fact]
    public void Probe_InventoriesTrilingualLocalizationAndPalIconTextures()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Localization/Game/en/Game.locres",
                "Pal/Content/Localization/Game/ja/Game.locres",
                "Pal/Content/Localization/Game/zh-Hant/Game.locres",
                "Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/DT_PalNameText_Common.uasset",
                "Pal/Content/L10N/en/Pal/DataTable/Text/DT_PalNameText_Common.uasset",
                "Pal/Content/Pal/DataTable/Text/DT_PalNameText_Common.uasset",
                "Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.uasset",
                "Pal/Content/Pal/DataTable/UI/DT_PalCharacterIconDataTable.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/DT_PalNameText_Common.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["PAL_NAME_SheepBall"] = new Dictionary<string, object?> { ["TextData"] = "棉悠悠" },
                    }),
                ["Pal/Content/L10N/en/Pal/DataTable/Text/DT_PalNameText_Common.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["PAL_NAME_SheepBall"] = new Dictionary<string, object?> { ["TextData"] = "Lamball" },
                    }),
                ["Pal/Content/Pal/DataTable/Text/DT_PalNameText_Common.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["PAL_NAME_SheepBall"] = new Dictionary<string, object?> { ["TextData"] = "モコロン" },
                    }),
                ["Pal/Content/Pal/DataTable/UI/DT_PalCharacterIconDataTable.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["SheepBall"] = new Dictionary<string, object?>
                        {
                            ["Icon"] = "/Game/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.T_SheepBall_icon_normal",
                        },
                    }),
            });

        var prober = new ServerProber(reader);
        var report = prober.Probe(pakDirectory: "/fake/Paks");

        Assert.True(report.Localization.Locales["zh-Hant"].HasLocres);
        Assert.True(report.Localization.Locales["zh-Hant"].HasL10nAssets);
        Assert.True(report.Localization.Locales["en"].HasLocres);
        Assert.True(report.Localization.Locales["ja"].HasLocres);
        Assert.Contains("Pal/Content/Pal/DataTable/Text/DT_PalNameText_Common.uasset", report.Localization.TextDataTablePaths);
        Assert.Equal(1, report.Localization.Locales["zh-Hant"].PalNameTableRowCount);
        Assert.Contains("PAL_NAME_SheepBall=棉悠悠", report.Localization.Locales["zh-Hant"].PalNameSamples);
        Assert.Contains("PAL_NAME_SheepBall=Lamball", report.Localization.Locales["en"].PalNameSamples);
        Assert.Contains("PAL_NAME_SheepBall=モコロン", report.Localization.Locales["ja"].PalNameSamples);

        Assert.True(report.IconAssets.HasPalIconTextures);
        Assert.Equal(1, report.IconAssets.IconTextureCount);
        Assert.True(report.IconAssets.IconTexturesContainPixelData);
        Assert.True(report.IconAssets.IconDataTableExists);
        Assert.Equal(1, report.IconAssets.IconDataTableRowCount);
        Assert.Equal(120, report.Localization.Locales["zh-Hant"].GameLocresEntryCount);
    }

    [Fact]
    public void Probe_DetectsStrippedServerStubIconTextures()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase),
            textures: new Dictionary<string, TextureProbeInfo>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.uasset"] =
                    new TextureProbeInfo(Succeeded: true, SizeX: 0, SizeY: 0, Format: "PF_Unknown", MipCount: 0, HasPixelData: false, Error: null),
            });

        var report = new ServerProber(reader).Probe(pakDirectory: "/fake/Paks");

        Assert.True(report.IconAssets.HasPalIconTextures);
        Assert.False(report.IconAssets.IconTexturesContainPixelData);
        Assert.Single(report.IconAssets.SampleTextureInspections);
    }

    [Fact]
    public void Probe_TreatsUnrealNoneOverrideNameAsEmptyAndTracksPredatorAndUncapturable()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: false,
            mountedFiles:
            [
                "Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset",
            ],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase)
            {
                ["Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset"] = TableReadResult.Ok(
                    new Dictionary<string, IReadOnlyDictionary<string, object?>>
                    {
                        ["SheepBall"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = false,
                            ["IsTowerBoss"] = false,
                            ["Predator"] = false,
                            ["IsUncapturable"] = false,
                            ["ZukanIndex"] = 1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1470,
                            ["OverrideNameTextID"] = "None",
                        },
                        ["PREDATOR_SheepBall"] = new Dictionary<string, object?>
                        {
                            ["IsPal"] = true,
                            ["IsBoss"] = true,
                            ["IsTowerBoss"] = false,
                            ["Predator"] = true,
                            ["IsUncapturable"] = true,
                            ["ZukanIndex"] = 1,
                            ["ZukanIndexSuffix"] = "",
                            ["CombiRank"] = 1470,
                            ["OverrideNameTextID"] = "PAL_NAME_PREDATOR",
                        },
                    }),
            });

        var report = new ServerProber(reader).Probe(pakDirectory: "/fake/Paks");

        var regular = report.MonsterAnalysis!.Categories["RegularPal"];
        Assert.Equal(1, regular.FlagDistributions["HasOverrideNameTextID"]["Empty"]);
        Assert.Equal(1, regular.FlagDistributions["Predator"]["False"]);
        Assert.Equal(1, regular.FlagDistributions["IsUncapturable"]["False"]);

        var boss = report.MonsterAnalysis.Categories["BossVariant"];
        Assert.Equal(1, boss.FlagDistributions["HasOverrideNameTextID"]["NonEmpty"]);
        Assert.Equal(1, boss.FlagDistributions["Predator"]["True"]);
        Assert.Equal(1, boss.FlagDistributions["IsUncapturable"]["True"]);
    }

    [Fact]
    public void FormatReport_ProducesReadableSummaryAndValidJson()
    {
        var reader = new FakeAssetArchiveReader(
            usedUsmap: true,
            usmapPath: "/fake/Mappings.usmap",
            mountedFiles: ["Pal/Content/Localization/Game/en/Game.locres"],
            tables: new Dictionary<string, TableReadResult>(StringComparer.OrdinalIgnoreCase));

        var report = new ServerProber(reader).Probe(pakDirectory: "/fake/Paks", buildId: "25247047");

        var text = ProbeReportFormatter.FormatTextSummary(report);
        var json = ProbeReportFormatter.FormatJson(report);

        Assert.Contains("25247047", text);
        Assert.Contains("zh-Hant", text);
        Assert.Contains("頭像貼圖", text);

        using var doc = JsonDocument.Parse(json);
        Assert.Equal("25247047", doc.RootElement.GetProperty("buildId").GetString());
        Assert.True(doc.RootElement.GetProperty("usedUsmap").GetBoolean());
    }

    private sealed class FakeAssetArchiveReader(
        bool usedUsmap,
        IReadOnlyList<string> mountedFiles,
        IReadOnlyDictionary<string, TableReadResult> tables,
        string? usmapPath = null,
        IReadOnlyDictionary<string, TextureProbeInfo>? textures = null,
        IReadOnlyDictionary<string, LocresProbeInfo>? locres = null) : IAssetArchiveReader
    {
        public bool UsedUsmap => usedUsmap;
        public string? UsmapPath => usmapPath;

        public IReadOnlyCollection<string> ListMountedFiles() => mountedFiles;

        public TableReadResult ReadDataTable(string virtualPath) =>
            tables.TryGetValue(virtualPath, out var result)
                ? result
                : TableReadResult.Fail($"Not found: {virtualPath}");

        public AssetExportsReadResult ReadAssetExports(string virtualPath) =>
            AssetExportsReadResult.Fail($"Not found: {virtualPath}");

        public string? ReadTextFile(string virtualPath) => null;

        public TextureProbeInfo InspectTexture(string virtualPath) =>
            textures is not null && textures.TryGetValue(virtualPath, out var info)
                ? info
                : new TextureProbeInfo(Succeeded: true, SizeX: 256, SizeY: 256, Format: "PF_DXT5", MipCount: 1, HasPixelData: true, Error: null);

        public LocresProbeInfo InspectLocres(string virtualPath) =>
            locres is not null && locres.TryGetValue(virtualPath, out var info)
                ? info
                : new LocresProbeInfo(Succeeded: true, NamespaceCount: 3, EntryCount: 120, SampleEntries: ["PAL_NAME_SheepBall=棉悠悠"], Error: null);

        public void Dispose()
        {
        }
    }
}
