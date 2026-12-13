using PalworldExtractor.Cli.Interpret;

namespace PalworldExtractor.Tests.Interpret;

/// <summary>
/// `.cache/server-pak` 的 CUE4Parse JSON 讀取器：要給出與直接讀 pak 時相同型別的值，
/// 讓現行抽取程式（CoreDataExtractor）不必修改就能改讀第一手檔案。
/// </summary>
public sealed class CachedPakJsonReaderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "cached-pak-reader-" + Guid.NewGuid().ToString("N"));

    public CachedPakJsonReaderTests()
    {
        Write("Pal/Content/Pal/DataTable/Test/DT_Sample.json", """
            [
              {
                "Type": "CompositeDataTable",
                "Name": "DT_Sample",
                "Properties": { "RowStruct": { "ObjectName": "ScriptStruct'X'", "ObjectPath": "/Script/Pal" } },
                "Rows": {
                  "Anubis": {
                    "Tribe": "EPalTribeID::Anubis",
                    "CombiRank": 570,
                    "Price": 10000.0,
                    "Friendship_HP": 1.1,
                    "IgnoreCombi": false,
                    "OverrideNameTextID": "None",
                    "Location": { "X": 0.0, "Y": 1.5, "Z": -2.0 },
                    "BPClass": { "AssetPathName": "/Game/Pal/BP/BP_Anubis.BP_Anubis_C", "SubPathString": "" },
                    "Owner": { "ObjectName": "BlueprintGeneratedClass'BP_Anubis_C'", "ObjectPath": "Pal/Content/Pal/BP/BP_Anubis.0" },
                    "TextData": { "Namespace": "N", "Key": "K", "SourceString": "原文", "LocalizedString": "譯文" },
                    "Name": { "Key": "Cake02" },
                    "Values": [ 1.1, 1.3 ],
                    "Map": [ { "Key": { "Key": "Cake02" }, "Value": { "BreedCount": 2 } } ],
                    "Missing": null
                  }
                }
              }
            ]
            """);
        Write("Pal/Content/Pal/BP/BP_Anubis.json", """
            [
              {
                "Type": "BlueprintGeneratedClass",
                "Name": "BP_Anubis_C",
                "SuperStruct": { "ObjectName": "BlueprintGeneratedClass'BP_MonsterBase_C'", "ObjectPath": "Pal/Content/Pal/BP/BP_MonsterBase.0" }
              },
              {
                "Type": "BP_Anubis_C",
                "Name": "Default__BP_Anubis_C",
                "Properties": { "SpawnItem": { "FieldLotteryNameByRank": [ { "Key": 1, "Value": { "Key": "Lot_A" } } ] } }
              },
              {
                "Type": "PalStaticCharacterParameterComponent",
                "Name": "StaticCharacterParameterComponent"
              }
            ]
            """);
        Write("Pal/Config/DefaultGame.ini", "[/Script/EngineSettings.GeneralProjectSettings]\nProjectVersion=1.0.5.102999\n");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void ListMountedFiles_ListsJsonExportsAsUassetPathsAndRawFilesAsIs()
    {
        using var reader = new CachedPakJsonReader(_root);

        var files = reader.ListMountedFiles();

        Assert.Contains("Pal/Content/Pal/DataTable/Test/DT_Sample.uasset", files);
        Assert.Contains("Pal/Content/Pal/BP/BP_Anubis.uasset", files);
        Assert.Contains("Pal/Config/DefaultGame.ini", files);
        Assert.False(reader.UsedUsmap);
    }

    [Fact]
    public void ReadDataTable_ConvertsScalarsLikeTheCue4ParseReader()
    {
        using var reader = new CachedPakJsonReader(_root);

        var result = reader.ReadDataTable("Pal/Content/Pal/DataTable/Test/DT_Sample.uasset");

        Assert.True(result.Succeeded, result.Error);
        var row = result.Rows["Anubis"];
        Assert.Equal("EPalTribeID::Anubis", row["Tribe"]);
        Assert.IsType<int>(row["CombiRank"]);
        Assert.Equal(570, row["CombiRank"]);
        // FloatProperty 維持 float：與 pak 讀取器一樣，下游四捨五入的結果才會相同
        Assert.Equal(10000f, Assert.IsType<float>(row["Price"]));
        Assert.Equal(1.1f, Assert.IsType<float>(row["Friendship_HP"]));
        Assert.Equal(false, row["IgnoreCombi"]);
        Assert.Equal("None", row["OverrideNameTextID"]);
        Assert.Equal("/Game/Pal/BP/BP_Anubis.BP_Anubis_C", row["BPClass"]);
        Assert.Equal("BP_Anubis_C", row["Owner"]);
        Assert.Equal("譯文", row["TextData"]);
        Assert.Null(row["Missing"]);
    }

    [Fact]
    public void ReadStructuredDataTable_KeepsStructsArraysAndMapsAsCollections()
    {
        using var reader = new CachedPakJsonReader(_root);

        var result = reader.ReadStructuredDataTable("Pal/Content/Pal/DataTable/Test/DT_Sample.uasset");

        Assert.True(result.Succeeded, result.Error);
        var row = result.Rows["Anubis"];
        var name = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(row["Name"]);
        Assert.Equal("Cake02", name["Key"]);
        var values = Assert.IsAssignableFrom<IEnumerable<object?>>(row["Values"]).ToList();
        Assert.Equal([1.1f, 1.3f], values);
        var map = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<object?, object?>>>(row["Map"]).ToList();
        var entry = Assert.Single(map);
        Assert.Equal("Cake02", Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(entry.Key)["Key"]);
        Assert.Equal(2, Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(entry.Value)["BreedCount"]);
        Assert.Equal("/Game/Pal/BP/BP_Anubis.BP_Anubis_C", row["Owner"]);
        var location = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(row["Location"]);
        Assert.Equal(1.5f, location["Y"]);
    }

    [Fact]
    public void ReadAssetExports_ReturnsTypeNameSuperStructAndStructuredProperties()
    {
        using var reader = new CachedPakJsonReader(_root);

        var result = reader.ReadAssetExports("Pal/Content/Pal/BP/BP_Anubis.uasset");

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(3, result.Exports.Count);
        var cls = result.Exports[0];
        Assert.Equal("BlueprintGeneratedClass", cls.ExportType);
        Assert.Equal("/Game/Pal/BP/BP_MonsterBase.BP_MonsterBase_C", cls.SuperStructPath);
        var cdo = result.Exports[1];
        Assert.Equal("Default__BP_Anubis_C", cdo.Name);
        var spawn = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(cdo.Properties["SpawnItem"]);
        Assert.Single(Assert.IsAssignableFrom<IEnumerable<KeyValuePair<object?, object?>>>(spawn["FieldLotteryNameByRank"]));
        Assert.Empty(result.Exports[2].Properties);
    }

    [Fact]
    public void ReadTextFile_ReturnsRawFilesAndRecordsEveryFileRead()
    {
        using var reader = new CachedPakJsonReader(_root);

        var ini = reader.ReadTextFile("Pal/Config/DefaultGame.ini");
        reader.ReadDataTable("Pal/Content/Pal/DataTable/Test/DT_Sample.uasset");
        var missing = reader.ReadDataTable("Pal/Content/Pal/DataTable/DT_Nope.uasset");

        Assert.Contains("ProjectVersion=1.0.5.102999", ini);
        Assert.False(missing.Succeeded);
        Assert.Equal(
            ["Pal/Config/DefaultGame.ini", "Pal/Content/Pal/DataTable/Test/DT_Sample.uasset"],
            reader.FilesRead.Select(f => f.PakPath).OrderBy(p => p, StringComparer.Ordinal).ToList());
        Assert.All(reader.FilesRead, f => Assert.Equal(64, f.Sha256.Length));
    }

    private void Write(string relativePath, string content)
    {
        var path = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }
}
