using System.Text.Json;
using PalworldExtractor.Cli.Extract;
using PalworldExtractor.Cli.Validation;
using PalworldExtractor.Tests.Extract;

namespace PalworldExtractor.Tests.Validation;

public sealed class DatasetValidationAndPublishTests : IDisposable
{
    private readonly string _tempRoot;

    public DatasetValidationAndPublishTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"pal-publish-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempRoot))
        {
            Directory.Delete(_tempRoot, recursive: true);
        }
    }

    [Fact]
    public void Publish_ValidDataset_WritesManifestPalsAndBreedingWithStableKeysAndHashes()
    {
        var dataset = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");
        var outputDir = Path.Combine(_tempRoot, "published");

        var result = new AtomicDatasetPublisher().Publish(dataset, outputDir, allowRegression: false);

        Assert.True(result.Succeeded, string.Join("; ", result.Errors));
        Assert.NotNull(result.Manifest);
        Assert.True(File.Exists(Path.Combine(outputDir, "manifest.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "pals.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "breeding.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "passives.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "active-skills.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "partner-skills.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "items.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "progression.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "zh-Hant.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "en.json")));
        Assert.True(File.Exists(Path.Combine(outputDir, "l10n", "ja.json")));

        string[] allFiles =
        [
            "manifest.json",
            "pals.json",
            "breeding.json",
            "passives.json",
            "active-skills.json",
            "partner-skills.json",
            "items.json",
            "progression.json",
            Path.Combine("l10n", "zh-Hant.json"),
            Path.Combine("l10n", "en.json"),
            Path.Combine("l10n", "ja.json"),
        ];

        foreach (var file in allFiles)
        {
            var fullPath = Path.Combine(outputDir, file);
            var bytes = File.ReadAllBytes(fullPath);
            // Ensure UTF-8 without BOM
            Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, $"{file} must not have UTF-8 BOM");
            var raw = File.ReadAllText(fullPath);
            // Ensure pure LF line endings across all platforms for clean Git diffs and identical SHA-256 hashes
            Assert.DoesNotContain("\r\n", raw);
        }

        var manifestRaw = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));
        using var manifestDoc = JsonDocument.Parse(manifestRaw);
        Assert.Equal("25247047", manifestDoc.RootElement.GetProperty("buildId").GetString());
        Assert.Equal("1.0.5.102999", manifestDoc.RootElement.GetProperty("gameVersion").GetString());
        var counts = manifestDoc.RootElement.GetProperty("counts");
        Assert.Equal(8, counts.GetProperty("pals").GetInt32());
        Assert.Equal(3, counts.GetProperty("uniqueCombos").GetInt32());
        Assert.Equal(5, counts.GetProperty("cakes").GetInt32());
        Assert.Equal(9, counts.GetProperty("passives").GetInt32());
        Assert.Equal(5, counts.GetProperty("passivesSurgerySupported").GetInt32());
        Assert.Equal(4, counts.GetProperty("activeSkills").GetInt32());
        Assert.Equal(1, counts.GetProperty("activeSkillsEggOnly").GetInt32());
        Assert.Equal(8, counts.GetProperty("partnerSkills").GetInt32());
        Assert.True(counts.GetProperty("items").GetInt32() > 0);
        Assert.Equal(4, counts.GetProperty("palSoulUpgrades").GetInt32());
        Assert.Equal(4, counts.GetProperty("friendshipRanks").GetInt32());
        Assert.Equal(9, counts.GetProperty("awakeningItems").GetInt32());
        Assert.Equal(3, counts.GetProperty("talentUpFruits").GetInt32());
        Assert.Equal(3, counts.GetProperty("expLevels").GetInt32());
        Assert.Equal(2, counts.GetProperty("labResearch").GetInt32());
        Assert.Equal(4, counts.GetProperty("palGearWithTechUnlock").GetInt32());

        var modules = manifestDoc.RootElement.GetProperty("modules");
        foreach (var modKey in new[] { "pals", "breeding", "passives", "activeSkills", "partnerSkills", "items", "progression", "l10n:zh-Hant", "l10n:en", "l10n:ja" })
        {
            Assert.False(string.IsNullOrWhiteSpace(modules.GetProperty(modKey).GetProperty("sha256").GetString()));
        }

        Assert.Equal("l10n/zh-Hant.json", modules.GetProperty("l10n:zh-Hant").GetProperty("file").GetString());
        Assert.True(counts.GetProperty("l10n:zh-Hant").GetInt32() > 0);
        Assert.Equal(counts.GetProperty("l10n:zh-Hant").GetInt32(), counts.GetProperty("l10n:en").GetInt32());
        Assert.Equal(counts.GetProperty("l10n:zh-Hant").GetInt32(), counts.GetProperty("l10n:ja").GetInt32());

        var l10nSources = manifestDoc.RootElement.GetProperty("localizationSources");
        Assert.Equal(CoreSchemaConstants.OfficialServerSource, l10nSources.GetProperty("zh-Hant").GetString());
        Assert.Equal(CoreSchemaConstants.OfficialServerSource, l10nSources.GetProperty("en").GetString());
        Assert.Equal(CoreSchemaConstants.OfficialServerSource, l10nSources.GetProperty("ja").GetString());
    }

    [Fact]
    public void Validate_DetectsProgressionSchemaErrorsMissingTechUnlockAndOrphanPalAcquisition()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");

        // 1. Orphan pal (no acquisition sources) + broken firstDefeatRewardItemId + inverted level range
        var orphanSheep = valid.Pals.Single(p => p.Id == "SheepBall") with
        {
            Acquisition = new PalAcquisition([], 20, 10),
            FirstDefeatRewardItemId = "MissingFirstDefeatReward",
        };
        var brokenPals = valid.Pals.Select(p => p.Id == "SheepBall" ? orphanSheep : p).ToList();

        // 2. Partner skill with restriction item but null SaddleUnlockLevel
        var badPartnerSkill = valid.PartnerSkills.Single(ps => ps.Id == "Alpaca") with
        {
            SaddleUnlockLevel = null,
        };
        var brokenPartnerSkills = valid.PartnerSkills.Select(ps => ps.Id == "Alpaca" ? badPartnerSkill : ps).ToList();

        // 3. pal_gear item without TechUnlock
        var badGearItem = valid.Items.Single(i => i.Id == "SkillUnlock_Alpaca") with
        {
            TechUnlock = null,
        };
        var brokenItems = valid.Items.Select(i => i.Id == "SkillUnlock_Alpaca" ? badGearItem : i).ToList();

        // 4. Progression with missing Mining craft speed, dangling soul/awakening/fruit/research references
        var brokenCurves = valid.Progression.WorkSuitabilityCraftSpeeds
            .Where(kv => kv.Key != "Mining")
            .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
        var brokenProgression = valid.Progression with
        {
            WorkSuitabilityCraftSpeeds = brokenCurves,
            PalSoulUpgrades = [new PalSoulUpgradeRank(1, "MissingSoulItem", 1, 100)],
            AwakeningItems = [new AwakeningItemMapping("MissingAwakeningItem", "Fire")],
            TalentUpFruits = [new TalentUpFruitMapping("MissingTalentFruit", "HP", 10)],
            LabResearch =
            [
                valid.Progression.LabResearch[0] with { RequiredResearchId = "MissingPrereqResearch" },
            ],
        };

        var broken = valid with
        {
            Pals = brokenPals,
            PartnerSkills = brokenPartnerSkills,
            Items = brokenItems,
            Progression = brokenProgression,
        };

        var report = DatasetValidator.Validate(broken, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("SheepBall") && e.Contains("acquisition", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Errors, e => e.Contains("MissingFirstDefeatReward"));
        Assert.Contains(report.Errors, e => e.Contains("Alpaca") && e.Contains("SaddleUnlockLevel"));
        Assert.Contains(report.Errors, e => e.Contains("SkillUnlock_Alpaca") && e.Contains("TechUnlock"));
        Assert.Contains(report.Errors, e => e.Contains("Mining"));
        Assert.Contains(report.Errors, e => e.Contains("MissingSoulItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingAwakeningItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingTalentFruit"));
        Assert.Contains(report.Errors, e => e.Contains("MissingPrereqResearch"));
    }

    [Fact]
    public void Publish_WhenProgressionCountsDropRelativeToPreviousManifest_BlocksByDefault()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        Assert.True(publisher.Publish(initial, outputDir, allowRegression: false).Succeeded);

        var shrunk = initial with
        {
            BuildId = "101",
            Progression = initial.Progression with
            {
                LabResearch = [initial.Progression.LabResearch.Single(r => r.Id == "Handcraft1")],
            },
        };

        var blocked = publisher.Publish(shrunk, outputDir, allowRegression: false);
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Errors, e => e.Contains("labResearch") && e.Contains("2") && e.Contains("1"));
    }

    [Fact]
    public void Validate_DetectsDanglingCrossTableReferencesAcrossSkillsPartnerSkillsAndItems()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");

        // Break cross-table references across every module
        var badAnubis = valid.Pals.Single(p => p.Id == "Anubis") with
        {
            DefeatDrops = [new PalDefeatDrop("MissingDropItem", 0, 100, 1, 1)],
            RanchDrops = ["MissingRanchItem"],
            Egg = valid.Pals.Single(p => p.Id == "Anubis").Egg with { ItemId = "MissingEggItem" },
            PartnerSkillId = "MissingPartnerSkill",
        };
        var brokenPals = valid.Pals.Select(p => p.Id == "Anubis" ? badAnubis : p).ToList();

        var badPassive = valid.Passives.Single(p => p.Id == "Noukin") with
        {
            Surgery = new PassiveSurgeryInfo(true, "reusable_chip", 50000, "MissingSurgeryChip"),
        };
        var brokenPassives = valid.Passives.Select(p => p.Id == "Noukin" ? badPassive : p).ToList();

        var badActiveSkill = valid.ActiveSkills.Skills.Single(s => s.Id == "PowerShot") with
        {
            SkillFruitItemId = "MissingSkillFruit",
        };
        var brokenLearnsets = new Dictionary<string, IReadOnlyList<PalActiveSkillLearnEntry>>(valid.ActiveSkills.PalLearnsets)
        {
            ["SheepBall"] = [new PalActiveSkillLearnEntry("MissingActiveSkill", 1)],
        };

        var badPartnerSkill = valid.PartnerSkills.Single(ps => ps.Id == "Alpaca") with
        {
            RestrictionItemIds = ["MissingSaddleItem"],
            ActiveSkillWazaId = "MissingPartnerWaza",
        };
        var brokenPartnerSkills = valid.PartnerSkills.Select(ps => ps.Id == "Alpaca" ? badPartnerSkill : ps).ToList();

        var badItem = valid.Items[0] with
        {
            WazaId = "MissingWazaFromItem",
            PassiveSkillId = "MissingPassiveFromItem",
            WorkSuitability = "OilExtraction",
        };
        var brokenItems = new List<ItemRecord> { badItem };
        brokenItems.AddRange(valid.Items.Skip(1).Where(i => i.Id != "Cake05"));

        var broken = valid with
        {
            Pals = brokenPals,
            Passives = brokenPassives,
            ActiveSkills = new ActiveSkillsDocument(
                valid.ActiveSkills.Skills.Select(s => s.Id == "PowerShot" ? badActiveSkill : s).ToList(),
                brokenLearnsets),
            PartnerSkills = brokenPartnerSkills,
            Items = brokenItems,
        };

        var report = DatasetValidator.Validate(broken, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("MissingDropItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingRanchItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingEggItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingPartnerSkill"));
        Assert.Contains(report.Errors, e => e.Contains("Cake05"));
        Assert.Contains(report.Errors, e => e.Contains("MissingSurgeryChip"));
        Assert.Contains(report.Errors, e => e.Contains("MissingSkillFruit"));
        Assert.Contains(report.Errors, e => e.Contains("MissingActiveSkill"));
        Assert.Contains(report.Errors, e => e.Contains("MissingSaddleItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingPartnerWaza"));
        Assert.Contains(report.Errors, e => e.Contains("MissingWazaFromItem"));
        Assert.Contains(report.Errors, e => e.Contains("MissingPassiveFromItem"));
        Assert.Contains(report.Errors, e => e.Contains("OilExtraction"));
    }

    [Fact]
    public void Validate_DetectsMissingRequiredFieldsDuplicatePrimaryKeysAndBrokenReferences()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");

        // Introduce duplicate PK, invalid element, broken combo reference, missing Cake05
        var badPal = valid.Pals[0] with { Elements = [], FoodAmount = 0 };
        var brokenDataset = valid with
        {
            Pals = [badPal, valid.Pals[0], .. valid.Pals.Skip(1)],
            Breeding = valid.Breeding with
            {
                Cakes = valid.Breeding.Cakes.Where(c => c.Id != "Cake05").ToList(),
                UniqueCombos = [.. valid.Breeding.UniqueCombos, new UniqueBreedingCombo("MissingParent", "SheepBall", "any", "any", "Anubis")],
            },
        };

        var report = DatasetValidator.Validate(brokenDataset, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("重複主鍵") || e.Contains("duplicate", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(report.Errors, e => e.Contains("Elements") || e.Contains("屬性"));
        Assert.Contains(report.Errors, e => e.Contains("Cake05"));
        Assert.Contains(report.Errors, e => e.Contains("MissingParent"));
    }

    [Fact]
    public void Publish_WhenValidationFails_PreservesExistingPublishedFilesUntouched()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        var first = publisher.Publish(initial, outputDir, allowRegression: false);
        Assert.True(first.Succeeded);

        var originalManifestText = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));
        var originalPalsText = File.ReadAllText(Path.Combine(outputDir, "pals.json"));

        // Attempt to publish a broken dataset with duplicate PK
        var broken = initial with
        {
            BuildId = "101",
            Pals = [initial.Pals[0], .. initial.Pals],
        };
        var second = publisher.Publish(broken, outputDir, allowRegression: false);

        Assert.False(second.Succeeded);
        Assert.Equal(originalManifestText, File.ReadAllText(Path.Combine(outputDir, "manifest.json")));
        Assert.Equal(originalPalsText, File.ReadAllText(Path.Combine(outputDir, "pals.json")));
        Assert.Empty(Directory.GetDirectories(_tempRoot, "*.staging-*"));
    }

    [Fact]
    public void Publish_WhenCountsDropRelativeToPreviousManifest_BlocksByDefaultAndSucceedsWithAllowRegression()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        Assert.True(publisher.Publish(initial, outputDir, allowRegression: false).Succeeded);
        var originalManifestText = File.ReadAllText(Path.Combine(outputDir, "manifest.json"));

        // Shrink pals from 8 to 6 (keeping all cross-table references valid by removing SheepBall and Alpaca along with their learnsets/partnerSkills)
        var removedPals = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "SheepBall", "Alpaca" };
        var shrunk = initial with
        {
            BuildId = "101",
            Pals = initial.Pals.Where(p => !removedPals.Contains(p.Id)).ToList(),
            ActiveSkills = initial.ActiveSkills with
            {
                Skills = initial.ActiveSkills.Skills
                    .Select(s => s with { LearnedByPalIds = s.LearnedByPalIds.Where(id => !removedPals.Contains(id)).ToList() })
                    .ToList(),
                PalLearnsets = initial.ActiveSkills.PalLearnsets
                    .Where(kv => !removedPals.Contains(kv.Key))
                    .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            },
            PartnerSkills = initial.PartnerSkills.Where(ps => !removedPals.Contains(ps.PalId)).ToList(),
        };

        // Blocked by default
        var blocked = publisher.Publish(shrunk, outputDir, allowRegression: false);
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Errors, e => e.Contains("pals") && e.Contains("8") && e.Contains("6"));
        Assert.Equal(originalManifestText, File.ReadAllText(Path.Combine(outputDir, "manifest.json")));

        // Allowed when explicit flag is passed
        var allowed = publisher.Publish(shrunk, outputDir, allowRegression: true);
        Assert.True(allowed.Succeeded, string.Join("; ", allowed.Errors));
        Assert.Equal("101", allowed.Manifest!.BuildId);
        Assert.Equal(6, allowed.Manifest.Counts["pals"]);
    }

    [Fact]
    public void Validate_DetectsMissingLocaleBlankAndPlaceholderTranslationsWithKeyAndLocaleNames()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("25247047");

        // Break zh-Hant: blank element, missing pal, placeholder item name, missing passive override desc, blank lab research override desc
        var zh = valid.Localizations["zh-Hant"];
        var brokenZh = zh with
        {
            Elements = zh.Elements.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Fire" ? "   " : kv.Value,
                StringComparer.Ordinal),
            WorkSuitabilities = zh.WorkSuitabilities
                .Where(kv => kv.Key != "Mining")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            StatusEffects = new Dictionary<string, string>(StringComparer.Ordinal),
            WorkModes = zh.WorkModes
                .Where(kv => kv.Key != "VeryHard")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            CaptureSpheres = zh.CaptureSpheres
                .Where(kv => kv.Key != "Ancient_2")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            Stats = zh.Stats
                .Where(kv => kv.Key != "Potential")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            Pals = zh.Pals
                .Where(kv => kv.Key != "Anubis")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
            Passives = zh.Passives.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Legend" ? kv.Value with { Description = null } : kv.Value,
                StringComparer.Ordinal),
            ActiveSkills = zh.ActiveSkills.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "PowerShot" ? kv.Value with { Description = "zh-hant text" } : kv.Value,
                StringComparer.Ordinal),
            PartnerSkills = zh.PartnerSkills.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Alpaca" ? kv.Value with { Name = "-" } : kv.Value,
                StringComparer.Ordinal),
            Items = zh.Items.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Fruit__defense_01" ? kv.Value with { Name = "" } : kv.Value,
                StringComparer.Ordinal),
            LabResearch = zh.LabResearch.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Handcraft1_2" ? kv.Value with { EffectDescription = "   " } : kv.Value,
                StringComparer.Ordinal),
        };

        // Also omit "ja" completely to verify required-locale presence check
        var brokenLocalizations = new Dictionary<string, LocalizationLocaleDocument>(StringComparer.Ordinal)
        {
            ["zh-Hant"] = brokenZh,
            ["en"] = valid.Localizations["en"],
        };

        var broken = valid with { Localizations = brokenLocalizations };

        var report = DatasetValidator.Validate(broken, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("ja"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Fire"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Mining"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Darkness"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("VeryHard"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Ancient_2"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Potential"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Anubis"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Legend"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("PowerShot"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Alpaca"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Fruit__defense_01"));
        Assert.Contains(report.Errors, e => e.Contains("zh-Hant") && e.Contains("Handcraft1_2"));
    }

    [Fact]
    public void Validate_RejectsAnyUnresolvedPlaceholderLeftInLocalizedText()
    {
        var valid = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract();
        Assert.True(DatasetValidator.Validate(valid, previousManifest: null, allowRegression: false).IsValid);

        var ja = valid.Localizations["ja"];
        var en = valid.Localizations["en"];
        var alpaca = ja.PartnerSkills["Alpaca"];
        var brokenJa = ja with
        {
            PartnerSkills = ja.PartnerSkills.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Alpaca"
                    ? alpaca with { DescriptionByRank = alpaca.DescriptionByRank!.Select((d, i) => i == 2 ? d + "{Passive1_EffectValue1}" : d).ToList() }
                    : kv.Value,
                StringComparer.Ordinal),
        };
        var brokenEn = en with
        {
            Passives = en.Passives.ToDictionary(
                kv => kv.Key,
                kv => kv.Key == "Legend" ? kv.Value with { Summary = "+{EffectValue1}%" } : kv.Value,
                StringComparer.Ordinal),
        };
        var broken = valid with
        {
            Localizations = new Dictionary<string, LocalizationLocaleDocument>(valid.Localizations, StringComparer.Ordinal)
            {
                ["ja"] = brokenJa,
                ["en"] = brokenEn,
            },
        };

        var report = DatasetValidator.Validate(broken, previousManifest: null, allowRegression: false);

        Assert.False(report.IsValid);
        Assert.Contains(report.Errors, e => e.Contains("[ja]") && e.Contains("partnerSkills.Alpaca.descriptionByRank[2]") && e.Contains("{Passive1_EffectValue1}"));
        Assert.Contains(report.Errors, e => e.Contains("[en]") && e.Contains("passives.Legend.summary") && e.Contains("{EffectValue1}"));
    }

    [Fact]
    public void Publish_WhenLocalizationFailsOrRegresses_PreservesExistingPublishedL10nAndBlocksUnlessAllowed()
    {
        var initial = new CoreDataExtractor(CoreDataExtractorTests.CreateFixtureReader()).Extract("100");
        var outputDir = Path.Combine(_tempRoot, "published");
        var publisher = new AtomicDatasetPublisher();

        Assert.True(publisher.Publish(initial, outputDir, allowRegression: false).Succeeded);
        var originalZh = File.ReadAllText(Path.Combine(outputDir, "l10n", "zh-Hant.json"));

        // 1. Missing translation fails gate and preserves l10n/zh-Hant.json untouched
        var brokenZh = initial.Localizations["zh-Hant"] with
        {
            Pals = initial.Localizations["zh-Hant"].Pals
                .Where(kv => kv.Key != "Anubis")
                .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal),
        };
        var broken = initial with
        {
            BuildId = "101",
            Localizations = new Dictionary<string, LocalizationLocaleDocument>(initial.Localizations)
            {
                ["zh-Hant"] = brokenZh,
            },
        };

        var failed = publisher.Publish(broken, outputDir, allowRegression: false);
        Assert.False(failed.Succeeded);
        Assert.Contains(failed.Errors, e => e.Contains("zh-Hant") && e.Contains("Anubis"));
        Assert.Equal(originalZh, File.ReadAllText(Path.Combine(outputDir, "l10n", "zh-Hant.json")));

        // 2. Dropping a labResearch entry (and its matching l10n entry across all locales) triggers l10n:* regression guard
        var shrunkLocs = initial.Localizations.ToDictionary(
            kv => kv.Key,
            kv => kv.Value with
            {
                LabResearch = kv.Value.LabResearch
                    .Where(lr => lr.Key == "Handcraft1")
                    .ToDictionary(lr => lr.Key, lr => lr.Value, StringComparer.Ordinal),
            },
            StringComparer.Ordinal);
        var shrunk = initial with
        {
            BuildId = "102",
            Progression = initial.Progression with
            {
                LabResearch = [initial.Progression.LabResearch.Single(r => r.Id == "Handcraft1")],
            },
            Localizations = shrunkLocs,
        };

        var blocked = publisher.Publish(shrunk, outputDir, allowRegression: false);
        Assert.False(blocked.Succeeded);
        Assert.Contains(blocked.Errors, e => e.Contains("l10n:zh-Hant"));
        Assert.Equal(originalZh, File.ReadAllText(Path.Combine(outputDir, "l10n", "zh-Hant.json")));

        var allowed = publisher.Publish(shrunk, outputDir, allowRegression: true);
        Assert.True(allowed.Succeeded, string.Join("; ", allowed.Errors));
        Assert.Equal("102", allowed.Manifest!.BuildId);
    }
}
