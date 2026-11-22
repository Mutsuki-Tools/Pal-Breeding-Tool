using PalworldExtractor.Cli.Probe;
using static PalworldExtractor.Cli.Extract.DataTableValueHelper;

namespace PalworldExtractor.Cli.Extract;

internal static class PartnerSkillExtractor
{
    public static IReadOnlyList<PartnerSkillRecord> Extract(
        IAssetArchiveReader reader,
        IReadOnlySet<string> mountedSet,
        Dictionary<string, AssetExportsReadResult> bpExportsCache,
        IReadOnlyList<PalRecord> playablePals,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> monsterRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bpClassRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> partnerSkillRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> partnerSkillParamRows,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> passiveSkillRows,
        IReadOnlyDictionary<string, string> canonicalItemIds,
        IReadOnlyDictionary<string, TechUnlockInfo> techUnlocksByItemId,
        IReadOnlyList<AssetExportData> gliderComponentExports)
    {
        var gliderPalIds = ExtractGliderPalIds(gliderComponentExports);

        var results = new List<PartnerSkillRecord>(playablePals.Count);
        foreach (var pal in playablePals)
        {
            var skillId = pal.PartnerSkillId
                ?? throw new InvalidDataException($"帕魯 {pal.Id} 缺少對應的 PartnerSkillId。");

            if (!partnerSkillParamRows.TryGetValue(skillId, out var paramRow))
            {
                throw new InvalidDataException($"DT_PartnerSkillParameter 找不到帕魯 {pal.Id} 對應的條目 {skillId}。");
            }

            monsterRows.TryGetValue(pal.Id, out var monsterRow);
            var nameTextId = (monsterRow is not null ? NormalizeOptionalString(GetString(monsterRow, "OverridePartnerSkillNameTextID")) : null)
                ?? $"PARTNERSKILL_{skillId}";
            var descTextId = (monsterRow is not null ? NormalizeOptionalString(GetString(monsterRow, "OverridePartnerSkillDescTextID")) : null)
                ?? $"PARTNERSKILL_{skillId}_DESC";

            var restrictionItems = ExtractRestrictionItems(paramRow, canonicalItemIds);
            var (activeSkillName, activeSkillWazaId, mainValuesByRank) = ExtractActiveSkillInfo(paramRow);

            string? triggerType = null;
            double? coolDownTime = null;
            double? effectTime = null;
            if (activeSkillName is not null && partnerSkillRows.TryGetValue(activeSkillName, out var psRow))
            {
                triggerType = NormalizeOptionalString(StripEnumPrefix(GetString(psRow, "TriggerType")));
                coolDownTime = Math.Round(GetDouble(psRow, "CoolDownTime"), 4);
                effectTime = Math.Round(GetDouble(psRow, "EffectTime"), 4);
            }

            var referencedPassiveIds = CollectPartnerSkillPassiveIds(paramRow);
            var effectTypes = ResolvePassiveEffectTypes(referencedPassiveIds, passiveSkillRows);

            var bpInfo = InspectPalBlueprint(pal.Id, bpClassRows, mountedSet, reader, bpExportsCache);
            var isGlider = gliderPalIds.Contains(pal.Id);
            var mountType = ClassifyMountType(pal, bpInfo, isGlider);
            // Only rideable mounts with a Pal Gear unlock require a saddle; non-mount Pal Gear represents weapons/harnesses/gloves.
            var requiresSaddle = bpInfo.CanRide && restrictionItems.Count > 0;
            int? saddleUnlockLevel = null;
            if (restrictionItems.Count > 0)
            {
                var levels = new List<int>(restrictionItems.Count);
                foreach (var gearId in restrictionItems)
                {
                    if (!techUnlocksByItemId.TryGetValue(gearId, out var unlock))
                    {
                        throw new InvalidDataException($"夥伴技能 {skillId} 的裝備道具 {gearId} 在 DT_TechnologyRecipeUnlock 中找不到對應科技解鎖設定。");
                    }

                    levels.Add(unlock.Level);
                }

                saddleUnlockLevel = levels.Min();
            }

            var tags = DeriveUtilityTags(
                pal,
                mountType,
                bpInfo.IsHoverWater,
                activeSkillName,
                activeSkillWazaId,
                effectTypes);

            results.Add(new PartnerSkillRecord(
                Id: skillId,
                PalId: pal.Id,
                NameTextId: nameTextId,
                DescTextId: descTextId,
                MountType: mountType,
                CanRide: bpInfo.CanRide,
                IsGlider: isGlider,
                MovementType: bpInfo.MovementType,
                IsHoverWater: bpInfo.IsHoverWater,
                RequiresSaddle: requiresSaddle,
                SaddleUnlockLevel: saddleUnlockLevel,
                RestrictionItemIds: restrictionItems,
                ActiveSkillName: activeSkillName,
                ActiveSkillWazaId: activeSkillWazaId,
                TriggerType: triggerType,
                CoolDownTime: coolDownTime,
                EffectTime: effectTime,
                MainValuesByRank: mainValuesByRank,
                EffectTypes: effectTypes,
                Tags: tags));
        }

        results.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return results;
    }

    private sealed record BlueprintMountInfo(
        bool CanRide,
        string MovementType,
        bool IsHoverWater,
        bool HasFlyMeshHeightCtrl);

    private static HashSet<string> ExtractGliderPalIds(IReadOnlyList<AssetExportData> exports)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var export in exports)
        {
            if (!export.Properties.TryGetValue("GliderPalInfos", out var rawList) ||
                rawList is not IEnumerable<object?> list)
            {
                continue;
            }

            foreach (var entry in list)
            {
                if (entry is IReadOnlyDictionary<string, object?> dict &&
                    dict.TryGetValue("PalName", out var palNameRaw))
                {
                    var palId = ExtractStructKey(palNameRaw);
                    if (!string.IsNullOrWhiteSpace(palId))
                    {
                        ids.Add(palId);
                    }
                }
            }
        }

        return ids;
    }

    private static IReadOnlyList<string> ExtractRestrictionItems(
        IReadOnlyDictionary<string, object?> paramRow,
        IReadOnlyDictionary<string, string> canonicalItemIds)
    {
        var items = new HashSet<string>(StringComparer.Ordinal);
        if (paramRow.TryGetValue("RestrictionItems", out var raw) && raw is IEnumerable<object?> list)
        {
            foreach (var entry in list)
            {
                var itemId = ExtractStructKey(entry);
                if (string.IsNullOrWhiteSpace(itemId))
                {
                    continue;
                }

                items.Add(canonicalItemIds.TryGetValue(itemId, out var canonical) ? canonical : itemId);
            }
        }

        return items.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    private static (string? SkillName, string? WazaId, IReadOnlyList<double> MainValuesByRank)
        ExtractActiveSkillInfo(IReadOnlyDictionary<string, object?> paramRow)
    {
        if (!paramRow.TryGetValue("ActiveSkill", out var raw) ||
            raw is not IReadOnlyDictionary<string, object?> activeDict)
        {
            return (null, null, []);
        }

        var skillName = NormalizeOptionalString(GetString(activeDict, "SkillName"));
        if (string.Equals(skillName, "Unknown", StringComparison.OrdinalIgnoreCase))
        {
            skillName = null;
        }

        var wazaId = NormalizeOptionalString(StripEnumPrefix(GetString(activeDict, "WazaID")));
        var values = new List<double>();
        if (activeDict.TryGetValue("ActiveSkill_MainValueByRank", out var rawVals) &&
            rawVals is IEnumerable<object?> list)
        {
            foreach (var item in list)
            {
                if (TryToDouble(item, out var parsed))
                {
                    values.Add(Math.Round(parsed, 4));
                }
            }
        }

        return (skillName, wazaId, values);
    }

    private static HashSet<string> CollectPartnerSkillPassiveIds(IReadOnlyDictionary<string, object?> paramRow)
    {
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (paramRow.TryGetValue("PassiveSkills", out var rawPassives))
        {
            CollectSkillNames(rawPassives, ids);
        }

        if (paramRow.TryGetValue("TextReferencePassiveSkills", out var rawTextRefs))
        {
            CollectSkillNames(rawTextRefs, ids);
        }

        return ids;
    }

    private static void CollectSkillNames(object? node, HashSet<string> target)
    {
        switch (node)
        {
            case IEnumerable<object?> list:
                foreach (var item in list)
                {
                    CollectSkillNames(item, target);
                }

                break;

            case IReadOnlyDictionary<string, object?> dict:
                if (dict.TryGetValue("SkillName", out var skillName))
                {
                    var key = ExtractStructKey(skillName);
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        target.Add(key);
                    }
                }

                if (dict.TryGetValue("SkillAndParametersArray", out var innerArray))
                {
                    CollectSkillNames(innerArray, target);
                }

                if (dict.TryGetValue("PassiveSkillIds", out var passiveIds))
                {
                    CollectSkillNames(passiveIds, target);
                }

                if (dict.Count == 1 && dict.TryGetValue("Key", out var directKey))
                {
                    var key = NormalizeOptionalString(directKey?.ToString());
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        target.Add(key);
                    }
                }

                break;
        }
    }

    private static IReadOnlyList<string> ResolvePassiveEffectTypes(
        HashSet<string> referencedPassiveIds,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> passiveSkillRows)
    {
        var effectTypes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var passiveId in referencedPassiveIds)
        {
            if (!passiveSkillRows.TryGetValue(passiveId, out var row))
            {
                continue;
            }

            for (var slot = 1; slot <= 4; slot++)
            {
                var effectType = NormalizeOptionalString(StripEnumPrefix(GetString(row, $"EffectType{slot}")));
                if (effectType is not null && !effectType.Equals("no", StringComparison.OrdinalIgnoreCase))
                {
                    effectTypes.Add(effectType);
                }
            }
        }

        return effectTypes.OrderBy(x => x, StringComparer.Ordinal).ToList();
    }

    private static BlueprintMountInfo InspectPalBlueprint(
        string palId,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, object?>> bpClassRows,
        IReadOnlySet<string> mountedSet,
        IAssetArchiveReader reader,
        Dictionary<string, AssetExportsReadResult> cache)
    {
        var canRide = false;
        string? movementType = null;
        var isHoverWater = false;
        var hasFlyMeshHeightCtrl = false;

        foreach (var exports in EnumeratePalBlueprintChain(palId, bpClassRows, mountedSet, reader, cache))
        {
            foreach (var export in exports)
            {
                if (export.ExportType.Contains("RideMarker", StringComparison.OrdinalIgnoreCase))
                {
                    canRide = true;
                }

                if (export.ExportType.Contains("PalFlyMeshHeightCtrl", StringComparison.OrdinalIgnoreCase))
                {
                    hasFlyMeshHeightCtrl = true;
                }

                if (movementType is null &&
                    export.ExportType.Contains("StaticCharacterParameter", StringComparison.OrdinalIgnoreCase) &&
                    export.Properties.TryGetValue("MovementType", out var rawMoveType))
                {
                    movementType = NormalizeOptionalString(StripEnumPrefix(rawMoveType?.ToString()));
                }

                if (export.ExportType.Contains("Movement", StringComparison.OrdinalIgnoreCase) &&
                    GetBool(export.Properties, "bIsHoverWaterPal"))
                {
                    isHoverWater = true;
                }
            }
        }

        return new BlueprintMountInfo(
            CanRide: canRide,
            MovementType: movementType ?? "Ground",
            IsHoverWater: isHoverWater,
            HasFlyMeshHeightCtrl: hasFlyMeshHeightCtrl);
    }

    private static string ClassifyMountType(PalRecord pal, BlueprintMountInfo bpInfo, bool isGlider)
    {
        if (isGlider && !bpInfo.CanRide)
        {
            return "glider";
        }

        if (!bpInfo.CanRide)
        {
            return "none";
        }

        if (bpInfo.MovementType is "Fly" or "FlyAndLanding")
        {
            return "flying";
        }

        if (bpInfo.MovementType == "Swim" ||
            bpInfo.IsHoverWater ||
            (bpInfo.HasFlyMeshHeightCtrl && pal.Movement.SwimDashSpeed > pal.Movement.RideSprintSpeed))
        {
            return "water";
        }

        return "ground";
    }

    private static IReadOnlyList<string> DeriveUtilityTags(
        PalRecord pal,
        string mountType,
        bool isHoverWater,
        string? activeSkillName,
        string? activeSkillWazaId,
        IReadOnlyList<string> effectTypes)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);

        switch (mountType)
        {
            case "ground":
                tags.Add("mount_ground");
                break;
            case "flying":
                tags.Add("mount_flying");
                break;
            case "water":
                tags.Add("mount_water");
                break;
            case "glider":
                tags.Add("glider");
                break;
        }

        if (isHoverWater)
        {
            tags.Add("water_hover");
        }

        if (pal.RanchDrops.Count > 0)
        {
            tags.Add("ranch_producer");
        }

        // ActiveSkill-based tags from DT_PartnerSkill
        if (!string.IsNullOrWhiteSpace(activeSkillName))
        {
            var skill = activeSkillName;
            if (skill.Contains("Shiled", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Shield", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Barrier", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("shield_defense");
            }

            if (skill.Contains("Heal", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("healing");
            }

            if (skill.Contains("Revive", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("revive");
            }

            if (skill.Contains("Stealth", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("stealth");
            }

            if (skill.Contains("NightVision", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("night_vision");
            }

            if (skill.Contains("ReturnToBaseCamp", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("return_to_base");
            }

            if (skill.Contains("Search", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("detection");
            }

            if (skill.Equals("OpenTreasure", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("treasure_unlock");
            }

            if (skill.Contains("ShortDash", StringComparison.OrdinalIgnoreCase) ||
                skill.Equals("JumpFrog", StringComparison.OrdinalIgnoreCase) ||
                skill.Equals("NightRunner", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("mobility_boost");
            }

            if (skill.Contains("GiveElement", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("GiveFire", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("element_convert");
            }

            if (skill.Contains("Launcher", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Flamethrower", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Shotgun", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Rifle", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Grenade", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Katana", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Shooting", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("OnHeadShoot", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Hammer", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("weapon_skill");
            }

            if (skill.Equals("Waza", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Toboggan", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("SpinningShell", StringComparison.OrdinalIgnoreCase) ||
                skill.Contains("Berserk", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("active_attack");
            }
        }

        if (!string.IsNullOrWhiteSpace(activeSkillWazaId))
        {
            tags.Add("active_attack");
        }

        // EffectType-based tags from DT_PassiveSkill_Main
        foreach (var effect in effectTypes)
        {
            if (effect.StartsWith("MoveSpeed", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("ride_speed_boost");
            }
            else if (effect.Equals("SwimSpeed", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("swim_speed_boost");
            }
            else if (effect is "JumpCount_Increase" or "JumpPower_Increase" or "AirDash" or "LowGravity")
            {
                tags.Add("double_jump");
            }
            else if (effect.Equals("ClimbMoveSpeedRate", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("mobility_boost");
            }
            else if (effect.Equals("EnemySightDetectionRate", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("stealth");
            }
            else if (effect.StartsWith("ElementBoost", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("element_boost");
            }
            else if (effect is "ElementNormal" or "ElementFire" or "ElementWater" or "ElementLeaf" or
                     "ElementElectricity" or "ElementIce" or "ElementEarth" or "ElementDark" or "ElementDragon")
            {
                tags.Add("element_convert");
            }
            else if (effect.StartsWith("ElementResist_", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("ResistAdditionalEffect_", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("element_resist");
            }
            else if (effect.StartsWith("ElementAddItemDrop_", StringComparison.OrdinalIgnoreCase) ||
                     effect is "GainItemDrop" or "CollectItemDrop")
            {
                tags.Add("drop_boost");
            }
            else if (effect.Equals("MeatCutAddItemDrop", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("butcher_drop_boost");
            }
            else if (effect.Equals("Mining", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("mining_boost");
            }
            else if (effect.Equals("Logging", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("logging_boost");
            }
            else if (effect.StartsWith("Fishing", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("fishing_boost");
            }
            else if (effect is "MaxInventoryWeight" or "ItemWeightReduction")
            {
                tags.Add("carry_weight");
            }
            else if (effect is "Regene_HP_Rate" or "RecoverHPOnHPThreshold" or "LifeSteal" or "LifeDrainPower_AttackUp")
            {
                tags.Add("healing");
            }
            else if (effect is "ShieldDamageCutRate" or "PlayerShield_RecoverStartTimeRate" or "PlayerInflictEffect_MeleeHitBarrier")
            {
                tags.Add("shield_defense");
            }
            else if (effect.StartsWith("TemperatureResist_", StringComparison.OrdinalIgnoreCase) ||
                     effect.Equals("LavaDamageInvalid", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("temperature_resist");
            }
            else if (effect.Equals("SyncroPassiveWhenCapture", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("passive_sync_capture");
                tags.Add("capture_assist");
            }
            else if (effect.StartsWith("CaptureLevel", StringComparison.OrdinalIgnoreCase) ||
                     effect.Equals("SphereRecovery", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("capture_assist");
            }
            else if (effect.Equals("BreedSpeed_InBaseCamp", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("breeding_boost");
            }
            else if (effect.Equals("PalEggHatchingSpeed", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("hatching_boost");
            }
            else if (effect is "EggObtainExtraEgg" or "EggAlphaConversion")
            {
                tags.Add("egg_bonus");
            }
            else if (effect.StartsWith("WorkSuitabilityAddRank_", StringComparison.OrdinalIgnoreCase) ||
                     effect is "CraftSpeed" or "FarmCropHarvestNumRate" or "FarmCropGrowupSpeed" or "ItemCorruptionSpeedRate")
            {
                tags.Add("base_work_boost");
            }
            else if (effect.Equals("Sanity_Decrease", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("base_sanity_boost");
            }
            else if (effect is "FullStomatch_Decrease" or "Regene_Stomatch_Hungriest")
            {
                tags.Add("base_food_boost");
            }
            else if (effect is "ShotAttack" or "DamageRateByEquippedWeapon" or "AttackSpeedUp" or
                     "BodyPartsWeakDamage" or "DamageUpPartnerSkillAttack")
            {
                tags.Add("party_attack_boost");
            }
            else if (effect.StartsWith("DamageRateIfDefender_", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("AdditionalEffect_", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("PlayerInflictEffect_", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("PlayerElementStepAttack_", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("DamageUp", StringComparison.OrdinalIgnoreCase) ||
                     effect.StartsWith("DefeatEnemy_", StringComparison.OrdinalIgnoreCase) ||
                     effect is "BulletHit_StackBuff" or "Player_ArrowExplosion" or "AttackRateHPThreshold" or
                     "PlayerLowHealthBlast" or "ReloadSpeedUp" or "PartnerSkillCoolTime_Decrease" or
                     "AvoidDurationUp_PartnerSkill")
            {
                tags.Add("combat_effect");
            }
            else if (effect.Equals("Defense", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("party_defense_boost");
            }
            else if (effect.Equals("PalExp_Increase", StringComparison.OrdinalIgnoreCase))
            {
                tags.Add("exp_boost");
            }
        }

        return tags.OrderBy(t => t, StringComparer.Ordinal).ToList();
    }
}
