using System.Text.RegularExpressions;
using PalworldExtractor.Cli.Probe;

namespace PalworldExtractor.Cli.Extract;

internal sealed record LocalizationExtractionContext(
    IReadOnlyList<PalRecord> Pals,
    IReadOnlyList<PassiveSkillRecord> Passives,
    ActiveSkillsDocument ActiveSkills,
    IReadOnlyList<PartnerSkillRecord> PartnerSkills,
    IReadOnlyList<ItemRecord> Items,
    ProgressionDocument Progression,
    IReadOnlyDictionary<string, IReadOnlyList<double>> PassiveEffectValues,
    IReadOnlyDictionary<string, PartnerSkillTextParameters> PartnerSkillTextParameters);

internal static partial class LocalizationExtractor
{
    // Official Palworld v1.0.5 zh-Hant typo in PAL_LONG_DESC_Mothman (<characterName id=|Mothmon|/>).
    private static readonly IReadOnlyDictionary<string, string> KnownCharacterTagAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Mothmon"] = "Mothman",
        };

    [GeneratedRegex(@"<(characterName|itemName|mapObjectName|uiCommon|activeSkillName)\s+[^>]*id=\|([^|]+)\|[^>]*/>", RegexOptions.IgnoreCase)]
    private static partial Regex RichRefTagRegex();

    [GeneratedRegex(@"<img\s+[^>]*/>", RegexOptions.IgnoreCase)]
    private static partial Regex ImgTagRegex();

    [GeneratedRegex(@"<(?:Status_Up|Status_Keyword|NumBlue_\d+|NumRed_\d+|Elem_\w+|Effect_\w+)>", RegexOptions.IgnoreCase)]
    private static partial Regex StyleOpenTagRegex();

    internal static (Dictionary<string, Dictionary<string, string>> Tables, int TotalRowCount) ReadArchiveLocaleTables(
        IAssetArchiveReader reader,
        IReadOnlySet<string> mountedSet,
        LocaleSourceDescriptor descriptor)
    {
        var tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        var totalRowCount = 0;

        foreach (var tableName in LocalizationTableNames.All)
        {
            var virtualPath = $"{descriptor.TextTablePrefix}{tableName}.uasset";
            var rows = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (mountedSet.Contains(virtualPath))
            {
                var read = reader.ReadDataTable(virtualPath);
                if (read.Succeeded)
                {
                    foreach (var (rowKey, fields) in read.Rows)
                    {
                        // 空的 FText（CUE4Parse 輸出 CultureInvariantString: null）在遊戲裡就是空字串；
                        // 保留這一列，讓查詢分得出「有這列但內容空白」與「沒有這列」。
                        if (fields.TryGetValue("TextData", out var raw))
                        {
                            rows[rowKey] = raw?.ToString() ?? string.Empty;
                        }
                    }

                    totalRowCount += rows.Count;
                }
            }

            tables[tableName] = rows;
        }

        return (tables, totalRowCount);
    }

    public static IReadOnlyDictionary<string, LocalizationLocaleDocument> Extract(
        IAssetArchiveReader reader,
        IReadOnlySet<string> mountedSet,
        LocalizationExtractionContext context,
        IReadOnlyList<LocaleSourceDescriptor> localeDescriptors,
        ILocalizationFallbackProvider? fallbackProvider,
        List<string> notes)
    {
        if (fallbackProvider is not null)
        {
            LocalizationLicensePolicy.EnsureCompliant(fallbackProvider);
        }

        var palsById = context.Pals.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        var palOverrideById = context.Pals
            .Where(p => !string.IsNullOrWhiteSpace(p.OverrideNameTextId))
            .ToDictionary(p => p.Id, p => p.OverrideNameTextId!, StringComparer.OrdinalIgnoreCase);
        var itemOverrideById = context.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.OverrideNameTextId))
            .ToDictionary(i => i.Id, i => i.OverrideNameTextId!, StringComparer.OrdinalIgnoreCase);

        var result = new SortedDictionary<string, LocalizationLocaleDocument>(StringComparer.Ordinal);

        foreach (var descriptor in localeDescriptors)
        {
            var lookup = new LocaleTableLookup(reader, mountedSet, descriptor, fallbackProvider);
            var resolver = new RichTextResolver(lookup, palOverrideById, itemOverrideById);

            // 1. Elements
            var elements = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var element in CoreSchemaConstants.ValidElements.OrderBy(e => e, StringComparer.Ordinal))
            {
                var raw = lookup.TryGet(LocalizationTableNames.UiCommon, $"COMMON_ELEMENT_NAME_{element}");
                if (raw is not null)
                {
                    elements[element] = resolver.Resolve(raw);
                }
            }

            // 2. Work Suitabilities
            var workSuitabilities = new SortedDictionary<string, LocalizedNameDesc>(StringComparer.Ordinal);
            foreach (var work in CoreSchemaConstants.ImplementedWorkSuitabilities.OrderBy(w => w, StringComparer.Ordinal))
            {
                var rawName = lookup.TryGet(LocalizationTableNames.UiCommon, $"COMMON_WORK_SUITABILITY_{work}");
                var rawDesc = lookup.TryGet(LocalizationTableNames.UiCommon, $"COMMON_WORK_SUITABILITY_{work}_DESC");
                if (rawName is not null || rawDesc is not null)
                {
                    workSuitabilities[work] = new LocalizedNameDesc(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: rawDesc is not null ? resolver.Resolve(rawDesc) : null);
                }
            }

            // 2b. Active Skill Status Effects (referenced by active-skills.json effects[].effectType)
            var statusEffects = new SortedDictionary<string, string>(StringComparer.Ordinal);
            var distinctStatusEffects = context.ActiveSkills.Skills
                .SelectMany(s => s.Effects)
                .Select(e => e.EffectType)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(t => t, StringComparer.Ordinal);
            foreach (var effectType in distinctStatusEffects)
            {
                var raw = lookup.TryGet(LocalizationTableNames.UiCommon, $"ADDITIONAL_EFFECT_{effectType}");
                if (raw is not null)
                {
                    statusEffects[effectType] = resolver.Resolve(raw);
                }
            }

            // 2c. Base Camp Work Modes (referenced by progression.json friendshipSettings.workHardRateByMode)
            var workModes = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var mode in context.Progression.FriendshipSettings.WorkHardRateByMode.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (LocalizationSystemKeys.WorkModeUiKeys.TryGetValue(mode, out var uiKey))
                {
                    var raw = lookup.TryGet(LocalizationTableNames.UiCommon, uiKey);
                    if (raw is not null)
                    {
                        workModes[mode] = resolver.Resolve(raw);
                    }
                }
            }

            // 2d. Capture Spheres (referenced by progression.json captureSphereLevelMap)
            var captureSpheres = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var sphereKey in context.Progression.CaptureSphereLevelMap.Keys.OrderBy(k => k, StringComparer.Ordinal))
            {
                if (LocalizationSystemKeys.CaptureSphereItemKeys.TryGetValue(sphereKey, out var itemKey))
                {
                    var raw = lookup.TryGet(LocalizationTableNames.ItemName, itemKey);
                    if (raw is not null)
                    {
                        captureSpheres[sphereKey] = resolver.Resolve(raw);
                    }
                }
            }

            // 2e. Core Pal & Progression Stats (referenced by pals.json stats/movement/food & progression.json formulas/talents)
            var stats = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (var (statKey, uiKey) in LocalizationSystemKeys.StatUiKeys)
            {
                var raw = lookup.TryGet(LocalizationTableNames.UiCommon, uiKey);
                if (raw is not null)
                {
                    stats[statKey] = resolver.Resolve(raw);
                }
            }

            // 3. Pals
            var localizedPals = new SortedDictionary<string, LocalizedNameDesc>(StringComparer.Ordinal);
            foreach (var pal in context.Pals)
            {
                var nameKey = !string.IsNullOrWhiteSpace(pal.OverrideNameTextId)
                    ? pal.OverrideNameTextId
                    : $"PAL_NAME_{pal.Id}";
                var rawName = lookup.TryGet(LocalizationTableNames.PalName, nameKey);
                var rawDesc = lookup.TryGet(LocalizationTableNames.PalLongDesc, $"PAL_LONG_DESC_{pal.Id}")
                    ?? lookup.TryGet(LocalizationTableNames.PalLongDesc, $"PAL_LONG_DESC_{pal.Tribe}");

                if (rawName is not null || rawDesc is not null)
                {
                    localizedPals[pal.Id] = new LocalizedNameDesc(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: rawDesc is not null ? resolver.Resolve(rawDesc) : null);
                }
            }

            // 4. Passives
            var localizedPassives = new SortedDictionary<string, LocalizedPassiveEntry>(StringComparer.Ordinal);
            foreach (var passive in context.Passives)
            {
                var nameKey = !string.IsNullOrWhiteSpace(passive.OverrideNameTextId)
                    ? passive.OverrideNameTextId
                    : $"PASSIVE_{passive.Id}";
                var rawName = lookup.TryGet(LocalizationTableNames.SkillName, nameKey);

                string? rawDesc;
                if (!string.IsNullOrWhiteSpace(passive.OverrideDescMsgId))
                {
                    rawDesc = lookup.TryGet(LocalizationTableNames.SkillDesc, passive.OverrideDescMsgId)
                        ?? lookup.TryGet(LocalizationTableNames.UiCommon, passive.OverrideDescMsgId);
                }
                else
                {
                    rawDesc = lookup.TryGet(LocalizationTableNames.SkillDesc, $"PASSIVE_{passive.Id}");
                }

                string? rawSummary = null;
                if (!string.IsNullOrWhiteSpace(passive.OverrideSummaryTextId))
                {
                    rawSummary = lookup.TryGet(LocalizationTableNames.SkillDesc, passive.OverrideSummaryTextId)
                        ?? lookup.TryGet(LocalizationTableNames.UiCommon, passive.OverrideSummaryTextId);
                }

                if (rawName is not null || rawDesc is not null || rawSummary is not null)
                {
                    var effectValues = context.PassiveEffectValues.TryGetValue(passive.Id, out var values) ? values : [];
                    string? ResolvePassiveText(string? raw) =>
                        raw is null ? null : resolver.Resolve(DescriptionPlaceholders.ResolvePassive(raw, effectValues));

                    localizedPassives[passive.Id] = new LocalizedPassiveEntry(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: ResolvePassiveText(rawDesc),
                        Summary: ResolvePassiveText(rawSummary));
                }
            }

            // 5. Active Skills
            var localizedActiveSkills = new SortedDictionary<string, LocalizedNameDesc>(StringComparer.Ordinal);
            foreach (var skill in context.ActiveSkills.Skills)
            {
                var key = $"ACTION_SKILL_{skill.Id}";
                var rawName = lookup.TryGet(LocalizationTableNames.SkillName, key);
                var rawDesc = lookup.TryGet(LocalizationTableNames.SkillDesc, key);

                if (rawName is not null || rawDesc is not null)
                {
                    localizedActiveSkills[skill.Id] = new LocalizedNameDesc(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: rawDesc is not null ? resolver.Resolve(rawDesc) : null);
                }
            }

            // 6. Partner Skills
            var localizedPartnerSkills = new SortedDictionary<string, LocalizedPartnerSkillEntry>(StringComparer.Ordinal);
            foreach (var ps in context.PartnerSkills)
            {
                palsById.TryGetValue(ps.PalId, out var pal);
                var rawName = lookup.TryGet(LocalizationTableNames.SkillName, ps.NameTextId)
                    ?? (pal is not null ? lookup.TryGet(LocalizationTableNames.SkillName, $"PARTNERSKILL_{pal.Tribe}") : null);

                var rawDesc = lookup.TryGet(LocalizationTableNames.SkillDesc, ps.DescTextId)
                    ?? lookup.TryGet(LocalizationTableNames.PalFirstActivatedInfo, ps.DescTextId)
                    ?? lookup.TryGet(LocalizationTableNames.PalFirstActivatedInfo, $"PAL_FIRST_SPAWN_DESC_{ps.PalId}")
                    ?? (pal is not null ? lookup.TryGet(LocalizationTableNames.PalFirstActivatedInfo, $"PAL_FIRST_SPAWN_DESC_{pal.Tribe}") : null);

                if (rawName is not null || rawDesc is not null)
                {
                    IReadOnlyList<string>? descriptionByRank = null;
                    if (rawDesc is not null)
                    {
                        var parameters = context.PartnerSkillTextParameters.TryGetValue(ps.Id, out var found)
                            ? found
                            : PartnerSkillTextParameters.Empty;
                        descriptionByRank = Enumerable.Range(1, DescriptionPlaceholders.PartnerSkillRankCount)
                            .Select(rank => resolver.Resolve(DescriptionPlaceholders.ResolvePartnerSkill(
                                rawDesc,
                                rank,
                                parameters,
                                context.PassiveEffectValues,
                                key => lookup.TryGet(LocalizationTableNames.PartnerSkillAppendText, key))))
                            .ToList();
                    }

                    localizedPartnerSkills[ps.Id] = new LocalizedPartnerSkillEntry(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: descriptionByRank?[0],
                        DescriptionByRank: descriptionByRank);
                }
            }

            // 7. Items
            var localizedItems = new SortedDictionary<string, LocalizedNameDesc>(StringComparer.Ordinal);
            foreach (var item in context.Items)
            {
                var nameKey = !string.IsNullOrWhiteSpace(item.OverrideNameTextId)
                    ? item.OverrideNameTextId
                    : $"ITEM_NAME_{item.Id}";
                var descKey = !string.IsNullOrWhiteSpace(item.OverrideDescriptionTextId)
                    ? item.OverrideDescriptionTextId
                    : $"ITEM_DESC_{item.Id}";

                var rawName = lookup.TryGet(LocalizationTableNames.ItemName, nameKey);
                var rawDesc = lookup.TryGet(LocalizationTableNames.ItemDesc, descKey);

                if (rawName is not null || rawDesc is not null)
                {
                    localizedItems[item.Id] = new LocalizedNameDesc(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        Description: rawDesc is not null ? resolver.Resolve(rawDesc) : null);
                }
            }

            // 8. Lab Research
            var localizedLabResearch = new SortedDictionary<string, LocalizedLabResearchEntry>(StringComparer.Ordinal);
            foreach (var research in context.Progression.LabResearch)
            {
                var rawName = lookup.TryGet(LocalizationTableNames.LabResearch, research.TextId);
                string? rawEffectDesc = null;
                if (!string.IsNullOrWhiteSpace(research.EffectDescriptionTextIdOverride))
                {
                    rawEffectDesc = lookup.TryGet(LocalizationTableNames.LabResearch, research.EffectDescriptionTextIdOverride)
                        ?? lookup.TryGet(LocalizationTableNames.UiCommon, research.EffectDescriptionTextIdOverride);
                }

                if (rawName is not null || rawEffectDesc is not null)
                {
                    localizedLabResearch[research.Id] = new LocalizedLabResearchEntry(
                        Name: rawName is not null ? resolver.Resolve(rawName) : string.Empty,
                        EffectDescription: rawEffectDesc is not null ? resolver.Resolve(rawEffectDesc) : null);
                }
            }

            var source = lookup.UsedFallback && fallbackProvider is not null
                ? lookup.ServerRowCount > 0
                    ? $"{CoreSchemaConstants.OfficialServerSource} + {fallbackProvider.SourceName} ({fallbackProvider.LicenseId})"
                    : $"{fallbackProvider.SourceName} ({fallbackProvider.LicenseId})"
                : CoreSchemaConstants.OfficialServerSource;

            if (lookup.UsedFallback && fallbackProvider is not null)
            {
                notes.Add($"語系 {descriptor.Locale} 透過符合 ADR-0001 之補齊來源「{fallbackProvider.SourceName} ({fallbackProvider.LicenseId})」補齊 {lookup.FallbackHitCount} 筆伺服器缺少的文字條目。");
            }

            result[descriptor.Locale] = new LocalizationLocaleDocument(
                Locale: descriptor.Locale,
                Source: source,
                Elements: elements,
                WorkSuitabilities: workSuitabilities,
                StatusEffects: statusEffects,
                WorkModes: workModes,
                CaptureSpheres: captureSpheres,
                Stats: stats,
                Pals: localizedPals,
                Passives: localizedPassives,
                ActiveSkills: localizedActiveSkills,
                PartnerSkills: localizedPartnerSkills,
                Items: localizedItems,
                LabResearch: localizedLabResearch);
        }

        return result;
    }

    private sealed class LocaleTableLookup
    {
        private readonly Dictionary<string, Dictionary<string, string>> _serverTables;
        private readonly ILocalizationFallbackProvider? _fallbackProvider;
        private readonly string _locale;
        private bool _fallbackLoaded;
        private IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>>? _fallbackTables;

        public int ServerRowCount { get; }
        public int FallbackHitCount { get; private set; }
        public bool UsedFallback => FallbackHitCount > 0;

        public LocaleTableLookup(
            IAssetArchiveReader reader,
            IReadOnlySet<string> mountedSet,
            LocaleSourceDescriptor descriptor,
            ILocalizationFallbackProvider? fallbackProvider)
        {
            _fallbackProvider = fallbackProvider;
            _locale = descriptor.Locale;

            (_serverTables, ServerRowCount) = ReadArchiveLocaleTables(reader, mountedSet, descriptor);
        }

        public string? TryGet(string tableName, string key)
        {
            if (_serverTables.TryGetValue(tableName, out var serverTable) &&
                serverTable.TryGetValue(key, out var serverValue) &&
                !LocalizationTextQuality.IsMissingOrPlaceholder(serverValue))
            {
                return serverValue;
            }

            if (_fallbackProvider is not null)
            {
                if (!_fallbackLoaded)
                {
                    _fallbackLoaded = true;
                    _fallbackTables = _fallbackProvider.TryLoadLocaleTables(_locale);
                }

                if (_fallbackTables is not null &&
                    _fallbackTables.TryGetValue(tableName, out var fallbackTable) &&
                    fallbackTable.TryGetValue(key, out var fallbackValue) &&
                    !LocalizationTextQuality.IsMissingOrPlaceholder(fallbackValue))
                {
                    FallbackHitCount++;
                    return fallbackValue;
                }
            }

            // Preserve blank/placeholder server value if present so DatasetValidator reports it explicitly.
            if (_serverTables.TryGetValue(tableName, out var rawServerTable) &&
                rawServerTable.TryGetValue(key, out var rawServerValue))
            {
                return rawServerValue;
            }

            return null;
        }
    }

    private sealed class RichTextResolver
    {
        private readonly IReadOnlyDictionary<string, Func<string, string?>> _tagResolvers;

        public RichTextResolver(
            LocaleTableLookup lookup,
            IReadOnlyDictionary<string, string> palOverrideById,
            IReadOnlyDictionary<string, string> itemOverrideById)
        {
            _tagResolvers = new Dictionary<string, Func<string, string?>>(StringComparer.OrdinalIgnoreCase)
            {
                ["characterName"] = id =>
                {
                    var normalizedId = KnownCharacterTagAliases.TryGetValue(id, out var alias) ? alias : id;
                    if (palOverrideById.TryGetValue(normalizedId, out var overrideKey))
                    {
                        var overridden = lookup.TryGet(LocalizationTableNames.PalName, overrideKey);
                        if (overridden is not null)
                        {
                            return overridden;
                        }
                    }

                    return lookup.TryGet(LocalizationTableNames.PalName, $"PAL_NAME_{normalizedId}")
                        ?? lookup.TryGet(LocalizationTableNames.PalName, normalizedId);
                },
                ["itemName"] = id =>
                {
                    if (itemOverrideById.TryGetValue(id, out var overrideKey))
                    {
                        var overridden = lookup.TryGet(LocalizationTableNames.ItemName, overrideKey);
                        if (overridden is not null)
                        {
                            return overridden;
                        }
                    }

                    return lookup.TryGet(LocalizationTableNames.ItemName, $"ITEM_NAME_{id}")
                        ?? lookup.TryGet(LocalizationTableNames.ItemName, id);
                },
                ["mapObjectName"] = id =>
                    lookup.TryGet(LocalizationTableNames.MapObjectName, $"MAPOBJECT_NAME_{id}")
                    ?? lookup.TryGet(LocalizationTableNames.MapObjectName, id),
                ["uiCommon"] = id => lookup.TryGet(LocalizationTableNames.UiCommon, id),
                ["activeSkillName"] = id =>
                    lookup.TryGet(LocalizationTableNames.SkillName, $"ACTION_SKILL_{id}")
                    ?? lookup.TryGet(LocalizationTableNames.SkillName, id),
            };
        }

        public string Resolve(string raw)
        {
            var text = raw.Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace("\r", "\n", StringComparison.Ordinal);

            text = RichRefTagRegex().Replace(text, match =>
            {
                var kind = match.Groups[1].Value;
                var id = match.Groups[2].Value;
                if (_tagResolvers.TryGetValue(kind, out var resolver) && resolver(id) is { } resolved)
                {
                    return resolved.Replace("\r\n", "\n", StringComparison.Ordinal)
                        .Replace("\r", "\n", StringComparison.Ordinal)
                        .Trim();
                }

                return match.Value;
            });

            text = ImgTagRegex().Replace(text, string.Empty);
            text = StyleOpenTagRegex().Replace(text, string.Empty);
            text = text.Replace("</>", string.Empty, StringComparison.Ordinal);

            return text.Trim();
        }
    }
}
