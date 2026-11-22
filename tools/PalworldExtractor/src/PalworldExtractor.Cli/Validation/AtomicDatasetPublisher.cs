using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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

    public static string GetLocaleManifestPath(string locale) => $"{L10nDirectoryName}/{locale}.json";

    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public PublishResult Publish(
        ExtractedCoreDataset dataset,
        string outputDirectory,
        bool allowRegression = false,
        DateTimeOffset? extractedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new ArgumentException("輸出目錄不可為空。", nameof(outputDirectory));
        }

        var fullOutputDir = Path.GetFullPath(outputDirectory);
        var manifestPath = Path.Combine(fullOutputDir, ManifestFileName);

        ManifestDocument? previousManifest = null;
        if (File.Exists(manifestPath))
        {
            try
            {
                var existingJson = File.ReadAllText(manifestPath, Encoding.UTF8);
                previousManifest = JsonSerializer.Deserialize<ManifestDocument>(existingJson, JsonDefaults.PrettyUtf8);
            }
            catch (Exception ex)
            {
                return new PublishResult(
                    Succeeded: false,
                    Manifest: null,
                    Errors: [$"讀取既有的前版 {ManifestFileName} 失敗：{ex.Message}"],
                    Warnings: []);
            }
        }

        // Layer 1 validation gate must pass BEFORE touching any published output.
        var validation = DatasetValidator.Validate(dataset, previousManifest, allowRegression);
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

        var counts = DatasetValidator.ComputeCounts(dataset);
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
        var stagedFiles = new List<(string RelativePath, string Content)>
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
            stagedFiles.Add((osRelPath, localeJson));
        }

        var manifest = new ManifestDocument(
            SchemaVersion: CoreSchemaConstants.SchemaVersion,
            BuildId: dataset.BuildId,
            GameVersion: dataset.GameVersion,
            ExtractedAtUtc: extractedAtUtc ?? DateTimeOffset.UtcNow,
            UsedUsmap: dataset.UsedUsmap,
            Source: CoreSchemaConstants.OfficialServerSource,
            Counts: counts,
            Modules: modules,
            Notes: dataset.Notes,
            LocalizationSources: localizationSources);

        var manifestJson = JsonSerializer.Serialize(manifest, JsonDefaults.PrettyUtf8) + "\n";
        stagedFiles.Add((ManifestFileName, manifestJson));

        var parentDir = Path.GetDirectoryName(fullOutputDir) ?? fullOutputDir;
        Directory.CreateDirectory(parentDir);

        var dirName = Path.GetFileName(fullOutputDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var stagingDir = Path.Combine(parentDir, $"{dirName}.staging-{Guid.NewGuid():N}");
        var backupDir = Path.Combine(parentDir, $"{dirName}.backup-{Guid.NewGuid():N}");

        var backedUpFiles = new List<string>();
        try
        {
            Directory.CreateDirectory(stagingDir);
            foreach (var (relativePath, content) in stagedFiles)
            {
                var stagedFile = Path.Combine(stagingDir, relativePath);
                EnsureParentDirectory(stagedFile);
                File.WriteAllText(stagedFile, content, Utf8NoBom);
            }

            if (!Directory.Exists(fullOutputDir))
            {
                Directory.Move(stagingDir, fullOutputDir);
            }
            else
            {
                Directory.CreateDirectory(backupDir);
                foreach (var (relativePath, _) in stagedFiles)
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
                try
                {
                    foreach (var (relativePath, _) in stagedFiles)
                    {
                        var stagedFile = Path.Combine(stagingDir, relativePath);
                        var targetFile = Path.Combine(fullOutputDir, relativePath);
                        EnsureParentDirectory(targetFile);
                        File.Move(stagedFile, targetFile, overwrite: true);
                        movedFiles.Add(relativePath);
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
