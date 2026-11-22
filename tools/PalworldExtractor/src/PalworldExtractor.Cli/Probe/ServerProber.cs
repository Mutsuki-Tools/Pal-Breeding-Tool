namespace PalworldExtractor.Cli.Probe;

public sealed class ServerProber(IAssetArchiveReader reader)
{
    private sealed record TargetTableSpec(string TableName, string Category);

    private static readonly IReadOnlyList<TargetTableSpec> TargetTableSpecs =
    [
        new("DT_PalMonsterParameter", "CorePal"),
        new("DT_PalHumanParameter", "HumanNpc"),
        new("DT_PalCombiUnique", "Breeding"),
        new("DT_PalDropItem", "Drop"),
        new("DT_PartnerSkill", "PartnerSkill"),
        new("DT_PartnerSkillParameter", "PartnerSkill"),
        new("DT_PassiveSkill_Main", "PassiveSkill"),
        new("DT_WazaDataTable", "ActiveSkill"),
        new("DT_WazaMasterLevel", "ActiveSkill"),
        new("DT_WazaMasterTamago", "ActiveSkill"),
        new("DT_ItemDataTable", "Item"),
        new("DT_PalCharacterIconDataTable", "Icon"),
        new("DT_CharacterUpgradeMasterDataTable", "Progression"),
        new("DT_FriendshipRankTable", "Progression"),
        new("DT_PalNameText", "Localization"),
        new("DT_PalNameText_Common", "Localization"),
        new("DT_SkillNameText", "Localization"),
        new("DT_SkillNameText_Common", "Localization"),
        new("DT_ItemNameText", "Localization"),
        new("DT_ItemNameText_Common", "Localization"),
        new("DT_UI_Common_Text", "Localization"),
    ];

    private static readonly string[] TargetLocales = ["zh-Hant", "en", "ja"];

    private static readonly string[] InspectedMonsterFlags =
    [
        "IsPal",
        "IsBoss",
        "IsTowerBoss",
        "IsRaidBoss",
        "Predator",
        "IsUncapturable",
        "UseBossHPGauge",
        "IgnoreCombi",
        "Nocturnal",
        "ZukanIndexSuffix",
        "GenusCategory",
        "ElementType1",
        "ElementType2",
        "Size",
    ];

    private static readonly string[] SampleMonsterFields =
    [
        "ZukanIndex",
        "ZukanIndexSuffix",
        "IsPal",
        "IsBoss",
        "IsTowerBoss",
        "IsRaidBoss",
        "Predator",
        "IsUncapturable",
        "IgnoreCombi",
        "CombiRank",
        "CombiDuplicatePriority",
        "OverrideNameTextID",
        "Tribe",
        "ElementType1",
        "ElementType2",
        "FoodAmount",
        "Nocturnal",
        "Size",
    ];

    public ProbeReport Probe(string pakDirectory, string? buildId = null)
    {
        var mountedFiles = reader.ListMountedFiles()
            .Select(NormalizePath)
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var uassetFiles = mountedFiles
            .Where(p => p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var discoveredDataTables = uassetFiles
            .Where(IsDataTableAssetPath)
            .ToList();

        var discoveredBreedingAssets = uassetFiles
            .Where(p =>
                p.Contains("Breeding", StringComparison.OrdinalIgnoreCase) ||
                p.Contains("Combi", StringComparison.OrdinalIgnoreCase) ||
                p.Contains("Surgery", StringComparison.OrdinalIgnoreCase) ||
                p.Contains("PalGameSetting", StringComparison.OrdinalIgnoreCase) ||
                p.Contains("Cake", StringComparison.OrdinalIgnoreCase))
            .Take(200)
            .ToList();

        var targetResults = new List<TableProbeResult>(TargetTableSpecs.Count);
        TableReadResult? monsterTableResult = null;
        TableReadResult? iconTableResult = null;

        foreach (var spec in TargetTableSpecs)
        {
            var matchedPath = FindAssetPathByBaseName(uassetFiles, spec.TableName);
            if (matchedPath is null)
            {
                targetResults.Add(new TableProbeResult(
                    TableName: spec.TableName,
                    Category: spec.Category,
                    Exists: false,
                    VirtualPath: null,
                    DeserializationSucceeded: false,
                    DeserializedWithoutUsmap: false,
                    Error: null,
                    RowCount: 0,
                    Columns: [],
                    SampleRowKeys: []));
                continue;
            }

            var readResult = reader.ReadDataTable(matchedPath);
            if (spec.TableName.Equals("DT_PalMonsterParameter", StringComparison.OrdinalIgnoreCase))
            {
                monsterTableResult = readResult;
            }
            else if (spec.TableName.Equals("DT_PalCharacterIconDataTable", StringComparison.OrdinalIgnoreCase))
            {
                iconTableResult = readResult;
            }

            var columns = readResult.Succeeded
                ? readResult.Rows.Values
                    .SelectMany(r => r.Keys)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(k => k, StringComparer.Ordinal)
                    .ToList()
                : [];

            var sampleRowKeys = readResult.Succeeded
                ? readResult.Rows.Keys.Take(10).ToList()
                : [];

            targetResults.Add(new TableProbeResult(
                TableName: spec.TableName,
                Category: spec.Category,
                Exists: true,
                VirtualPath: matchedPath,
                DeserializationSucceeded: readResult.Succeeded,
                DeserializedWithoutUsmap: readResult.Succeeded && !reader.UsedUsmap,
                Error: readResult.Error,
                RowCount: readResult.Rows.Count,
                Columns: columns,
                SampleRowKeys: sampleRowKeys));
        }

        var monsterAnalysis = monsterTableResult is { Succeeded: true }
            ? AnalyzeMonsters(monsterTableResult.Rows)
            : null;

        var localizationAnalysis = AnalyzeLocalization(mountedFiles, discoveredDataTables);
        var iconAnalysis = AnalyzeIconAssets(mountedFiles, iconTableResult);

        return new ProbeReport(
            ProbedAtUtc: DateTimeOffset.UtcNow,
            PakDirectory: pakDirectory,
            BuildId: buildId,
            UsedUsmap: reader.UsedUsmap,
            UsmapPath: reader.UsmapPath,
            TotalMountedFiles: mountedFiles.Count,
            TargetTables: targetResults,
            DiscoveredDataTablePaths: discoveredDataTables,
            DiscoveredBreedingDataAssets: discoveredBreedingAssets,
            MonsterAnalysis: monsterAnalysis,
            Localization: localizationAnalysis,
            IconAssets: iconAnalysis);
    }

    private static MonsterParameterAnalysis AnalyzeMonsters(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows)
    {
        var categoryBuckets = new SortedDictionary<string, List<(string RowKey, IReadOnlyDictionary<string, object?> Fields)>>(
            StringComparer.Ordinal)
        {
            ["RegularPal"] = [],
            ["SubspeciesPal"] = [],
            ["SpecialOrCollabPal"] = [],
            ["BossVariant"] = [],
            ["GymTowerBoss"] = [],
            ["HumanNpc"] = [],
        };

        var candidateCounts = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["IsPal_True"] = 0,
            ["IsPal_NotBoss_NotTowerBoss"] = 0,
            ["IsPal_NotBoss_NotTowerBoss_Capturable"] = 0,
            ["IsPal_NoBossOrGymPrefix"] = 0,
            ["IsPal_ZukanIndexPositive_NotBoss"] = 0,
            ["IsPal_ZukanIndexPositive_NotBoss_Capturable"] = 0,
            ["IsPal_NotBoss_CombiRankPositive"] = 0,
            ["IsPal_NotBoss_NotIgnoreCombi"] = 0,
        };

        foreach (var (rowKey, fields) in rows)
        {
            var isPal = GetBool(fields, "IsPal");
            var isBoss = GetBool(fields, "IsBoss");
            var isTowerBoss = GetBool(fields, "IsTowerBoss");
            var isUncapturable = GetBool(fields, "IsUncapturable");
            var ignoreCombi = GetBool(fields, "IgnoreCombi");
            var zukanIndex = GetInt(fields, "ZukanIndex");
            var zukanSuffix = GetString(fields, "ZukanIndexSuffix");
            var combiRank = GetInt(fields, "CombiRank");
            var hasGymPrefix = rowKey.StartsWith("GYM_", StringComparison.OrdinalIgnoreCase);
            var hasBossPrefix = rowKey.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase);

            var category = ClassifyMonster(rowKey, isPal, isBoss, isTowerBoss, zukanIndex, zukanSuffix);
            categoryBuckets[category].Add((rowKey, fields));

            if (isPal)
            {
                candidateCounts["IsPal_True"]++;
                if (!isBoss && !isTowerBoss)
                {
                    candidateCounts["IsPal_NotBoss_NotTowerBoss"]++;
                    if (!isUncapturable)
                    {
                        candidateCounts["IsPal_NotBoss_NotTowerBoss_Capturable"]++;
                    }

                    if (zukanIndex > 0)
                    {
                        candidateCounts["IsPal_ZukanIndexPositive_NotBoss"]++;
                        if (!isUncapturable)
                        {
                            candidateCounts["IsPal_ZukanIndexPositive_NotBoss_Capturable"]++;
                        }
                    }

                    if (combiRank > 0)
                    {
                        candidateCounts["IsPal_NotBoss_CombiRankPositive"]++;
                    }

                    if (!ignoreCombi)
                    {
                        candidateCounts["IsPal_NotBoss_NotIgnoreCombi"]++;
                    }
                }

                if (!hasBossPrefix && !hasGymPrefix)
                {
                    candidateCounts["IsPal_NoBossOrGymPrefix"]++;
                }
            }
        }

        var summaries = new SortedDictionary<string, MonsterCategorySummary>(StringComparer.Ordinal);
        foreach (var (category, items) in categoryBuckets)
        {
            summaries[category] = BuildCategorySummary(items);
        }

        return new MonsterParameterAnalysis(rows.Count, summaries, candidateCounts);
    }

    private static string ClassifyMonster(
        string rowKey,
        bool isPal,
        bool isBoss,
        bool isTowerBoss,
        int zukanIndex,
        string? zukanSuffix)
    {
        if (isTowerBoss || rowKey.StartsWith("GYM_", StringComparison.OrdinalIgnoreCase))
        {
            return "GymTowerBoss";
        }

        if (isBoss || rowKey.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase))
        {
            return "BossVariant";
        }

        if (!isPal)
        {
            return "HumanNpc";
        }

        if (zukanIndex <= 0)
        {
            return "SpecialOrCollabPal";
        }

        return !string.IsNullOrWhiteSpace(zukanSuffix)
            ? "SubspeciesPal"
            : "RegularPal";
    }

    private static MonsterCategorySummary BuildCategorySummary(
        List<(string RowKey, IReadOnlyDictionary<string, object?> Fields)> items)
    {
        var distributions = new SortedDictionary<string, IReadOnlyDictionary<string, int>>(StringComparer.Ordinal);
        var hasZukanDist = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var positiveCombiRankDist = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var hasOverrideNameDist = new SortedDictionary<string, int>(StringComparer.Ordinal);

        foreach (var flagName in InspectedMonsterFlags)
        {
            var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
            var seenField = false;

            foreach (var (_, fields) in items)
            {
                if (!fields.TryGetValue(flagName, out var raw))
                {
                    continue;
                }

                seenField = true;
                var label = FormatDistributionValue(raw);
                counts[label] = counts.GetValueOrDefault(label) + 1;
            }

            if (seenField)
            {
                distributions[flagName] = counts;
            }
        }

        foreach (var (_, fields) in items)
        {
            Increment(hasZukanDist, GetInt(fields, "ZukanIndex") > 0 ? "Positive" : "NonPositive");
            Increment(positiveCombiRankDist, GetInt(fields, "CombiRank") > 0 ? "Positive" : "NonPositive");
            var overrideName = GetString(fields, "OverrideNameTextID");
            var isEmptyOverride = string.IsNullOrWhiteSpace(overrideName) ||
                overrideName.Equals("None", StringComparison.OrdinalIgnoreCase);
            Increment(hasOverrideNameDist, isEmptyOverride ? "Empty" : "NonEmpty");
        }

        if (items.Count > 0)
        {
            distributions["HasZukanIndex"] = hasZukanDist;
            distributions["HasPositiveCombiRank"] = positiveCombiRankDist;
            distributions["HasOverrideNameTextID"] = hasOverrideNameDist;
        }

        var samples = items
            .Take(8)
            .Select(item =>
            {
                var sampleFields = new SortedDictionary<string, string?>(StringComparer.Ordinal);
                foreach (var fieldName in SampleMonsterFields)
                {
                    if (item.Fields.TryGetValue(fieldName, out var val))
                    {
                        sampleFields[fieldName] = val?.ToString();
                    }
                }

                return new MonsterRowSample(item.RowKey, sampleFields);
            })
            .ToList();

        return new MonsterCategorySummary(items.Count, distributions, samples);
    }

    private LocalizationProbeAnalysis AnalyzeLocalization(
        IReadOnlyList<string> mountedFiles,
        IReadOnlyList<string> discoveredDataTables)
    {
        var allLocres = mountedFiles
            .Where(p => p.EndsWith(".locres", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var textDataTables = discoveredDataTables
            .Where(p =>
                p.Contains("/Text/", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileNameWithoutExtension(p).Contains("Text", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var locales = new SortedDictionary<string, LocaleResourceSummary>(StringComparer.Ordinal);
        foreach (var locale in TargetLocales)
        {
            var token = $"/{locale}/";
            var matchedLocres = allLocres
                .Where(p => p.Contains(token, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var matchedL10nAssets = mountedFiles
                .Where(p =>
                    p.Contains($"/L10N/{locale}/", StringComparison.OrdinalIgnoreCase) ||
                    p.Contains("/Localization/", StringComparison.OrdinalIgnoreCase) &&
                    p.Contains(token, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var combined = matchedLocres
                .Concat(matchedL10nAssets)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var gameLocresPath = matchedLocres.FirstOrDefault(p =>
                p.EndsWith("/Game.locres", StringComparison.OrdinalIgnoreCase));
            var gameLocresInfo = gameLocresPath is not null
                ? reader.InspectLocres(gameLocresPath)
                : null;

            var palNameTablePath = ResolveLocalePalNameTablePath(discoveredDataTables, locale);
            var palNameResult = palNameTablePath is not null
                ? reader.ReadDataTable(palNameTablePath)
                : null;
            var palNameSamples = palNameResult is { Succeeded: true }
                ? ExtractTextTableSamples(palNameResult.Rows, maxCount: 6)
                : [];

            locales[locale] = new LocaleResourceSummary(
                Locale: locale,
                HasLocres: matchedLocres.Count > 0,
                HasL10nAssets: matchedL10nAssets.Any(p => p.Contains("/L10N/", StringComparison.OrdinalIgnoreCase)),
                MatchedFileCount: combined.Count,
                GameLocresEntryCount: gameLocresInfo is { Succeeded: true } ? gameLocresInfo.EntryCount : 0,
                GameLocresSamples: gameLocresInfo is { Succeeded: true } ? gameLocresInfo.SampleEntries : [],
                PalNameTablePath: palNameTablePath,
                PalNameTableRowCount: palNameResult is { Succeeded: true } ? palNameResult.Rows.Count : 0,
                PalNameSamples: palNameSamples,
                SamplePaths: combined.Take(10).ToList());
        }

        return new LocalizationProbeAnalysis(locales, allLocres, textDataTables);
    }

    private IconAssetProbeAnalysis AnalyzeIconAssets(
        IReadOnlyList<string> mountedFiles,
        TableReadResult? iconTableResult)
    {
        var iconTextures = mountedFiles
            .Where(p =>
                p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase) &&
                (p.Contains("/PalIcon/", StringComparison.OrdinalIgnoreCase) ||
                 Path.GetFileNameWithoutExtension(p).Contains("_icon_normal", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var inspections = iconTextures
            .Take(5)
            .Select(path =>
            {
                var info = reader.InspectTexture(path);
                return new TextureSampleInspection(
                    VirtualPath: path,
                    Succeeded: info.Succeeded,
                    SizeX: info.SizeX,
                    SizeY: info.SizeY,
                    Format: info.Format,
                    MipCount: info.MipCount,
                    HasPixelData: info.HasPixelData,
                    Error: info.Error);
            })
            .ToList();

        var sampleEntries = iconTableResult is { Succeeded: true }
            ? iconTableResult.Rows
                .Take(5)
                .Select(kv => $"{kv.Key}: {string.Join(", ", kv.Value.Select(f => $"{f.Key}={f.Value}"))}")
                .ToList()
            : [];

        return new IconAssetProbeAnalysis(
            HasPalIconTextures: iconTextures.Count > 0,
            IconTextureCount: iconTextures.Count,
            IconTexturesContainPixelData: inspections.Any(i => i.Succeeded && i.HasPixelData),
            SampleTextureInspections: inspections,
            SampleIconTexturePaths: iconTextures.Take(10).ToList(),
            IconDataTableExists: iconTableResult is { Succeeded: true },
            IconDataTableRowCount: iconTableResult is { Succeeded: true } ? iconTableResult.Rows.Count : 0,
            SampleIconDataTableEntries: sampleEntries);
    }

    private static string? ResolveLocalePalNameTablePath(IReadOnlyList<string> discoveredDataTables, string locale)
    {
        var l10nMatch = discoveredDataTables.FirstOrDefault(p =>
            p.Contains($"/L10N/{locale}/", StringComparison.OrdinalIgnoreCase) &&
            p.EndsWith("/DT_PalNameText_Common.uasset", StringComparison.OrdinalIgnoreCase));
        if (l10nMatch is not null)
        {
            return l10nMatch;
        }

        // Japanese is Palworld's native/source locale stored in the base DataTable path.
        if (locale.Equals("ja", StringComparison.OrdinalIgnoreCase))
        {
            return discoveredDataTables.FirstOrDefault(p =>
                !p.Contains("/L10N/", StringComparison.OrdinalIgnoreCase) &&
                p.EndsWith("/DT_PalNameText_Common.uasset", StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static IReadOnlyList<string> ExtractTextTableSamples(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> rows,
        int maxCount)
    {
        string[] preferredKeys = ["PAL_NAME_SheepBall", "PAL_NAME_Anubis", "PAL_NAME_Baphomet_Dark", "PAL_NAME_PinkCat", "PAL_NAME_JetDragon"];
        var results = new List<string>(maxCount);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var key in preferredKeys)
        {
            if (rows.TryGetValue(key, out var fields) && seen.Add(key))
            {
                results.Add($"{key}={FormatFirstTextField(fields)}");
            }
        }

        foreach (var (key, fields) in rows)
        {
            if (results.Count >= maxCount)
            {
                break;
            }

            if (seen.Add(key))
            {
                results.Add($"{key}={FormatFirstTextField(fields)}");
            }
        }

        return results;
    }

    private static string FormatFirstTextField(IReadOnlyDictionary<string, object?> fields)
    {
        if (fields.TryGetValue("TextData", out var textData))
        {
            return textData?.ToString() ?? "";
        }

        return fields.Values.FirstOrDefault()?.ToString() ?? "";
    }

    private static bool IsDataTableAssetPath(string path)
    {
        var fileName = Path.GetFileNameWithoutExtension(path);
        return fileName.StartsWith("DT_", StringComparison.OrdinalIgnoreCase) ||
               path.Contains("/DataTable/", StringComparison.OrdinalIgnoreCase);
    }

    private static string? FindAssetPathByBaseName(IReadOnlyList<string> uassetFiles, string tableName)
    {
        var suffix = $"/{tableName}.uasset";
        var matches = uassetFiles
            .Where(p =>
                p.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) ||
                p.Equals($"{tableName}.uasset", StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
        {
            return null;
        }

        // Prefer non-L10N canonical paths over locale overrides when multiple matches exist.
        return matches.FirstOrDefault(p => !p.Contains("/L10N/", StringComparison.OrdinalIgnoreCase))
            ?? matches[0];
    }

    private static string NormalizePath(string path) => path.Replace('\\', '/');

    private static bool GetBool(IReadOnlyDictionary<string, object?> fields, string key)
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

    private static int GetInt(IReadOnlyDictionary<string, object?> fields, string key)
    {
        if (!fields.TryGetValue(key, out var value) || value is null)
        {
            return 0;
        }

        return value switch
        {
            int i => i,
            long l => (int)l,
            short s => s,
            byte b => b,
            string str when int.TryParse(str, out var parsed) => parsed,
            _ => 0,
        };
    }

    private static string? GetString(IReadOnlyDictionary<string, object?> fields, string key) =>
        fields.TryGetValue(key, out var value) ? value?.ToString() : null;

    private static string FormatDistributionValue(object? raw)
    {
        if (raw is null)
        {
            return "<null>";
        }

        var str = raw.ToString();
        return string.IsNullOrEmpty(str) ? "<empty>" : str;
    }

    private static void Increment(SortedDictionary<string, int> dict, string key) =>
        dict[key] = dict.GetValueOrDefault(key) + 1;
}
