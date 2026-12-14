using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PalworldExtractor.Cli.Assets;
using PalworldExtractor.Cli.Common;
using PalworldExtractor.Cli.Extract;

namespace PalworldExtractor.Cli.Validation;

public sealed record PublishResult(
    bool Succeeded,
    ManifestDocument? Manifest,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> Warnings);

public sealed class AtomicDatasetPublisher
{
    public const string ManifestFileName = "manifest.json";
    public const string PalsFileName = "pals.json";
    public const string BreedingFileName = "breeding.json";
    public const string PassivesFileName = "passives.json";
    public const string ActiveSkillsFileName = "active-skills.json";
    public const string PartnerSkillsFileName = "partner-skills.json";
    public const string ItemsFileName = "items.json";
    public const string ProgressionFileName = "progression.json";
    public const string L10nDirectoryName = "l10n";
    public const string PalIconsRelativeDirectory = "assets/pals";

    public static string GetLocaleManifestPath(string locale) => $"{L10nDirectoryName}/{locale}.json";
    public static string GetPalIconOsRelativePath(string palId) => Path.Combine("assets", "pals", $"{palId}.webp");

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static bool TryReadPublishedManifest(
        string outputDirectory,
        out ManifestDocument? manifest,
        out string? error)
    {
        manifest = null;
        error = null;

        var manifestPath = Path.Combine(Path.GetFullPath(outputDirectory), ManifestFileName);
        if (!File.Exists(manifestPath))
        {
            return true;
        }

        try
        {
            var existingJson = File.ReadAllText(manifestPath, Encoding.UTF8);
            manifest = JsonSerializer.Deserialize<ManifestDocument>(existingJson, JsonDefaults.PrettyUtf8);
            return true;
        }
        catch (Exception ex)
        {
            error = $"讀取既有的前版 {ManifestFileName} 失敗：{ex.Message}";
            return false;
        }
    }

    public PublishResult Publish(
        ExtractedCoreDataset dataset,
        string outputDirectory,
        bool allowRegression = false,
        DateTimeOffset? extractedAtUtc = null,
        PalIconAssetBundle? iconAssets = null,
        GameIconSet? gameIcons = null,
        FirstHandManifest? firstHand = null)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("輸出目錄不可為空。", nameof(outputDirectory));
        }

        var fullOutputDir = Path.GetFullPath(outputDirectory);
        if (!TryReadPublishedManifest(fullOutputDir, out var previousManifest, out var readError))
        {
            return new PublishResult(
                Succeeded: false,
                Manifest: null,
                Errors: [readError!],
                Warnings: []);
        }

        // Layer 1 validation gate (including icon coverage, license, WebP format & regression) must pass BEFORE touching any published output.
        var validation = DatasetValidator.Validate(dataset, previousManifest, allowRegression, iconAssets, gameIcons);
        if (!validation.IsValid)
        {
            return new PublishResult(
                Succeeded: false,
                Manifest: null,
                Errors: validation.Errors,
                Warnings: validation.Warnings);
        }

        var palsJson = JsonSerializer.Serialize(dataset.Pals, JsonDefaults.PrettyUtf8) + "\n";
        var breedingJson = JsonSerializer.Serialize(dataset.Breeding, JsonDefaults.PrettyUtf8) + "\n";
        var passivesJson = JsonSerializer.Serialize(dataset.Passives, JsonDefaults.PrettyUtf8) + "\n";
        var activeSkillsJson = JsonSerializer.Serialize(dataset.ActiveSkills, JsonDefaults.PrettyUtf8) + "\n";
        var partnerSkillsJson = JsonSerializer.Serialize(dataset.PartnerSkills, JsonDefaults.PrettyUtf8) + "\n";
        var itemsJson = JsonSerializer.Serialize(dataset.Items, JsonDefaults.PrettyUtf8) + "\n";
        var progressionJson = JsonSerializer.Serialize(dataset.Progression, JsonDefaults.PrettyUtf8) + "\n";

        var counts = DatasetValidator.ComputeCounts(dataset, iconAssets, gameIcons);
        var modules = new SortedDictionary<string, ModuleManifestEntry>(StringComparer.Ordinal)
        {
            ["activeSkills"] = new ModuleManifestEntry(ActiveSkillsFileName, dataset.ActiveSkills.Skills.Count, ComputeSha256(activeSkillsJson)),
            ["breeding"] = new ModuleManifestEntry(BreedingFileName, dataset.Breeding.UniqueCombos.Count, ComputeSha256(breedingJson)),
            ["items"] = new ModuleManifestEntry(ItemsFileName, dataset.Items.Count, ComputeSha256(itemsJson)),
            ["pals"] = new ModuleManifestEntry(PalsFileName, dataset.Pals.Count, ComputeSha256(palsJson)),
            ["partnerSkills"] = new ModuleManifestEntry(PartnerSkillsFileName, dataset.PartnerSkills.Count, ComputeSha256(partnerSkillsJson)),
            ["passives"] = new ModuleManifestEntry(PassivesFileName, dataset.Passives.Count, ComputeSha256(passivesJson)),
            ["progression"] = new ModuleManifestEntry(ProgressionFileName, dataset.Progression.LabResearch.Count, ComputeSha256(progressionJson)),
        };

        var localizationSources = new SortedDictionary<string, string>(StringComparer.Ordinal);
        var stagedTextFiles = new List<(string RelativePath, string Content)>
        {
            (PalsFileName, palsJson),
            (BreedingFileName, breedingJson),
            (PassivesFileName, passivesJson),
            (ActiveSkillsFileName, activeSkillsJson),
            (PartnerSkillsFileName, partnerSkillsJson),
            (ItemsFileName, itemsJson),
            (ProgressionFileName, progressionJson),
        };

        foreach (var (locale, doc) in dataset.Localizations.OrderBy(kv => kv.Key, StringComparer.Ordinal))
        {
            var localeJson = JsonSerializer.Serialize(doc, JsonDefaults.PrettyUtf8) + "\n";
            var manifestRelPath = GetLocaleManifestPath(locale);
            var osRelPath = Path.Combine(L10nDirectoryName, $"{locale}.json");
            modules[CoreSchemaConstants.GetLocaleModuleKey(locale)] = new ModuleManifestEntry(manifestRelPath, doc.ComputeEntryCount(), ComputeSha256(localeJson));
            localizationSources[locale] = doc.Source;
            stagedTextFiles.Add((osRelPath, localeJson));
        }

        ManifestAssetsDocument? manifestAssets = null;
        var stagedBinaryFiles = new List<(string RelativePath, byte[] Bytes, string ExpectedSha256)>();
        if (iconAssets is not null)
        {
            var expectedCount = dataset.Pals.Count;
            var coveragePct = expectedCount == 0
                ? 100.0
                : Math.Round(iconAssets.Icons.Count * 100.0 / expectedCount, 2);

            manifestAssets = new ManifestAssetsDocument(
                PalIcons: new PalIconsManifestEntry(
                    Directory: PalIconsRelativeDirectory,
                    Format: iconAssets.Format,
                    Count: iconAssets.Icons.Count,
                    ExpectedCount: expectedCount,
                    CoveragePercent: coveragePct,
                    TotalBytes: iconAssets.TotalBytes,
                    MaxWidth: iconAssets.MaxWidth,
                    MaxHeight: iconAssets.MaxHeight,
                    Source: iconAssets.SourceName,
                    License: iconAssets.LicenseId,
                    Sha256: iconAssets.ComputeAggregateSha256()));

            foreach (var (palId, icon) in iconAssets.Icons.OrderBy(kv => kv.Key, StringComparer.Ordinal))
            {
                stagedBinaryFiles.Add((GetPalIconOsRelativePath(palId), icon.WebpBytes, icon.Sha256));
            }
        }

        if (gameIcons is not null)
        {
            var iconEntries = new SortedDictionary<string, GameIconManifestEntry>(StringComparer.Ordinal);
            var iconSources = new SortedDictionary<string, SortedDictionary<string, IconSourceRecord>>(StringComparer.Ordinal);
            foreach (var category in GameIconCategories.All)
            {
                var icons = gameIcons.Icons.GetValueOrDefault(category) ?? new Dictionary<string, GameIcon>();
                var expectedCount = gameIcons.ExpectedKeys.GetValueOrDefault(category)?.Count ?? icons.Count;
                iconEntries[category] = new GameIconManifestEntry(
                    Directory: $"assets/{category}",
                    Format: "webp",
                    Count: icons.Count,
                    ExpectedCount: expectedCount,
                    CoveragePercent: expectedCount == 0 ? 100.0 : Math.Round(icons.Count * 100.0 / expectedCount, 2),
                    TotalBytes: icons.Values.Sum(i => (long)i.WebpBytes.Length),
                    MaxSize: GameIconPipeline.MaxSize,
                    Sha256: gameIcons.ComputeAggregateSha256(category));

                var categorySources = new SortedDictionary<string, IconSourceRecord>(StringComparer.Ordinal);
                foreach (var (key, icon) in icons.OrderBy(kv => kv.Key, StringComparer.Ordinal))
                {
                    stagedBinaryFiles.Add((Path.Combine("assets", category, $"{key}.webp"), icon.WebpBytes, icon.Sha256));
                    categorySources[key] = new IconSourceRecord(icon.SourceTexture, icon.SubstituteOf);
                }

                iconSources[category] = categorySources;
            }

            manifestAssets = (manifestAssets ?? new ManifestAssetsDocument()) with { Icons = iconEntries };
            stagedTextFiles.Add((
                Path.Combine("assets", "sources.json"),
                JsonSerializer.Serialize(iconSources, JsonDefaults.PrettyUtf8) + "\n"));
        }

        var manifest = new ManifestDocument(
            SchemaVersion: CoreSchemaConstants.SchemaVersion,
            BuildId: dataset.BuildId,
            GameVersion: dataset.GameVersion,
            ExtractedAtUtc: extractedAtUtc ?? DateTimeOffset.UtcNow,
            UsedUsmap: dataset.UsedUsmap,
            Source: firstHand is not null ? CoreSchemaConstants.FirstHandSource : CoreSchemaConstants.OfficialServerSource,
            Counts: counts,
            Modules: modules,
            Notes: dataset.Notes,
            LocalizationSources: localizationSources,
            Assets: manifestAssets,
            FirstHand: firstHand);

        var manifestJson = JsonSerializer.Serialize(manifest, JsonDefaults.PrettyUtf8) + "\n";
        stagedTextFiles.Add((ManifestFileName, manifestJson));

        var allStagedRelPaths = stagedTextFiles.Select(f => f.RelativePath)
            .Concat(stagedBinaryFiles.Select(f => f.RelativePath))
            .ToList();

        var parentDir = Path.GetDirectoryName(fullOutputDir) ?? fullOutputDir;
        Directory.CreateDirectory(parentDir);

        var dirName = Path.GetFileName(fullOutputDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var stagingDir = Path.Combine(parentDir, $"{dirName}.staging-{Guid.NewGuid():N}");
        var backupDir = Path.Combine(parentDir, $"{dirName}.backup-{Guid.NewGuid():N}");

        var backedUpFiles = new List<string>();
        try
        {
            Directory.CreateDirectory(stagingDir);
            foreach (var (relativePath, content) in stagedTextFiles)
            {
                var stagedFile = Path.Combine(stagingDir, relativePath);
                EnsureParentDirectory(stagedFile);
                File.WriteAllText(stagedFile, content, Utf8NoBom);
            }

            foreach (var (relativePath, bytes, expectedSha256) in stagedBinaryFiles)
            {
                var stagedFile = Path.Combine(stagingDir, relativePath);
                EnsureParentDirectory(stagedFile);
                File.WriteAllBytes(stagedFile, bytes);

                // Post-staging file existence & integrity verification before touching live output.
                var info = new FileInfo(stagedFile);
                if (!info.Exists || info.Length != bytes.Length)
                {
                    return new PublishResult(
                        Succeeded: false,
                        Manifest: null,
                        Errors: [$"暫存頭像檔案驗證失敗（檔案遺失或長度不符）：{relativePath}"],
                        Warnings: validation.Warnings);
                }

                var actualSha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(stagedFile)));
                if (!string.Equals(actualSha, expectedSha256, StringComparison.OrdinalIgnoreCase))
                {
                    return new PublishResult(
                        Succeeded: false,
                        Manifest: null,
                        Errors: [$"暫存頭像檔案 SHA-256 校驗失敗：{relativePath}"],
                        Warnings: validation.Warnings);
                }
            }

            if (!Directory.Exists(fullOutputDir))
            {
                Directory.Move(stagingDir, fullOutputDir);
            }
            else
            {
                var staleIconRelPaths = new List<string>();
                if (gameIcons is not null)
                {
                    var expectedIconSet = new HashSet<string>(
                        stagedBinaryFiles.Select(f => f.RelativePath),
                        StringComparer.OrdinalIgnoreCase);
                    foreach (var category in GameIconCategories.All)
                    {
                        var existingDir = Path.Combine(fullOutputDir, "assets", category);
                        if (!Directory.Exists(existingDir))
                        {
                            continue;
                        }

                        foreach (var existingFile in Directory.EnumerateFiles(existingDir, "*", SearchOption.TopDirectoryOnly))
                        {
                            var rel = Path.GetRelativePath(fullOutputDir, existingFile);
                            if (!expectedIconSet.Contains(rel))
                            {
                                staleIconRelPaths.Add(rel);
                            }
                        }
                    }
                }
                else if (iconAssets is not null)
                {
                    var expectedIconSet = new HashSet<string>(
                        stagedBinaryFiles.Select(f => f.RelativePath),
                        StringComparer.OrdinalIgnoreCase);
                    var existingIconsDir = Path.Combine(fullOutputDir, "assets", "pals");
                    if (Directory.Exists(existingIconsDir))
                    {
                        foreach (var existingFile in Directory.EnumerateFiles(existingIconsDir, "*.webp", SearchOption.TopDirectoryOnly))
                        {
                            var rel = Path.GetRelativePath(fullOutputDir, existingFile);
                            if (!expectedIconSet.Contains(rel))
                            {
                                staleIconRelPaths.Add(rel);
                            }
                        }
                    }
                }

                Directory.CreateDirectory(backupDir);
                foreach (var relativePath in allStagedRelPaths.Concat(staleIconRelPaths))
                {
                    var targetFile = Path.Combine(fullOutputDir, relativePath);
                    if (File.Exists(targetFile))
                    {
                        var backupFile = Path.Combine(backupDir, relativePath);
                        EnsureParentDirectory(backupFile);
                        File.Copy(targetFile, backupFile, overwrite: true);
                        backedUpFiles.Add(relativePath);
                    }
                }

                var backedUpSet = new HashSet<string>(backedUpFiles, StringComparer.OrdinalIgnoreCase);
                var movedFiles = new List<string>();
                var deletedStaleFiles = new List<string>();
                try
                {
                    foreach (var relativePath in allStagedRelPaths)
                    {
                        var stagedFile = Path.Combine(stagingDir, relativePath);
                        var targetFile = Path.Combine(fullOutputDir, relativePath);
                        EnsureParentDirectory(targetFile);
                        File.Move(stagedFile, targetFile, overwrite: true);
                        movedFiles.Add(relativePath);
                    }

                    foreach (var staleRel in staleIconRelPaths)
                    {
                        var targetFile = Path.Combine(fullOutputDir, staleRel);
                        if (File.Exists(targetFile))
                        {
                            File.Delete(targetFile);
                            deletedStaleFiles.Add(staleRel);
                        }
                    }
                }
                catch
                {
                    foreach (var relativePath in movedFiles)
                    {
                        var targetFile = Path.Combine(fullOutputDir, relativePath);
                        if (backedUpSet.Contains(relativePath))
                        {
                            var backupFile = Path.Combine(backupDir, relativePath);
                            if (File.Exists(backupFile))
                            {
                                EnsureParentDirectory(targetFile);
                                File.Copy(backupFile, targetFile, overwrite: true);
                            }
                        }
                        else if (File.Exists(targetFile))
                        {
                            File.Delete(targetFile);
                        }
                    }

                    foreach (var staleRel in deletedStaleFiles)
                    {
                        var backupFile = Path.Combine(backupDir, staleRel);
                        var targetFile = Path.Combine(fullOutputDir, staleRel);
                        if (File.Exists(backupFile))
                        {
                            EnsureParentDirectory(targetFile);
                            File.Copy(backupFile, targetFile, overwrite: true);
                        }
                    }

                    throw;
                }
            }
        }
        finally
        {
            TryDeleteDirectory(stagingDir);
            TryDeleteDirectory(backupDir);
        }

        return new PublishResult(
            Succeeded: true,
            Manifest: manifest,
            Errors: [],
            Warnings: validation.Warnings);
    }

    /// <summary>assets/sources.json 的一筆：圖示取自哪張遊戲貼圖；借用別隻帕魯頭像時記錄借用對象。</summary>
    public sealed record IconSourceRecord(string Texture, string? SubstituteOf);

    private static void EnsureParentDirectory(string filePath)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    private static string ComputeSha256(string utf8Text)
    {
        var bytes = Utf8NoBom.GetBytes(utf8Text);
        var hash = SHA256.HashData(bytes);
        return Convert.ToHexStringLower(hash);
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup for temp staging/backup folders.
        }
    }
}
