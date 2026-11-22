# 03b: 數值養成公式、鞍具科技解鎖與帕魯取得方式模組

**What to build:** 在既有的官方 Dedicated Server 抽取與驗證管線之上，補齊支撐未來「帕魯數值／工速養成計算機」、「坐騎解鎖等級篩選」與「帕魯取得管道／配種起點規劃」所需的完整數值與來源資料（對應方案 B 全滿版）：

1. **帕魯養成與數值計算模組（`data/palworld/progression.json`）**：
   - 自 `BP_PalGameSetting` 抽取戰鬥與作業速度公式全域常數：`CharacterMaxLevel`（80）、`CharacterMaxRank`（5）、`StatusCalculate_ConstPlus_HP` / `Attack`、`StatusCalculate_LevelMultiply_HP` / `Attack` / `Defense`、`StatusCalculate_TribeMultiply_CraftSpeed`、`StatusCalculate_GenkaiToppa_PerAdd`（濃縮每星 +5%）、`AwakeningStatusMultiply`（v1.0 覺醒 ×1.1 倍）、12 項工作適應性 Lv 1–10 真實工速曲線（`WorkSuitabilityDefineDataMap`）與搬運吸附半徑（`TransportItemAbsorbRangeByWorkSuitabilityRank`），以及 `CaptureSphereLevelMap` 與信賴度自動成長常數。
   - 自 `DT_CharacterUpgradeMasterDataTable`（20 筆）抽取帕魯之魂力量石像強化表（Lv 1–20 消耗帕魯之魂道具、數量與重置金幣）。
   - 自 `DT_FriendshipRankTable`（14 筆）抽取信賴度等級門檻表（Lv -3～10 所需點數）。
   - 自 `DT_PalAwakeningItemElement`（9 筆）與 `DT_TalentUpItem`（3 筆）抽取各屬性覺醒道具與 IV 強化果實對照，並同步將帕魯之魂（4 種）、覺醒道具（9 種）與 IV 果實（3 種）納入 `items.json` 子集。
   - 自 `DT_PalExpTable_V1`（100 筆）抽取帕魯升級經驗曲線（`PalNextEXP`、`PalTotalEXP`、`DropEXP`）。
   - 自 `DT_LabResearchDataTable`（168 筆）抽取帕魯工作研究所永久加成表（涵蓋各工作適應性分類、前置研究、工作量、需求效果類型與加成百分比，及供 Ticket 04 對接的 `TextId`）。
2. **帕魯本體擴充欄位（`data/palworld/pals.json`）**：
   - 補齊每隻帕魯專屬之信賴度成長係數 `friendshipGrowth`（`Friendship_HP`、`Friendship_ShotAttack`、`Friendship_Defense`、`Friendship_CraftSpeed`）、`captureRateCorrect`、`expRatio` 與 `firstDefeatRewardItemId`（若有且存在於 `DT_ItemDataTable` 時同步納管）。
   - 交叉彙整 `DT_PaldexDistributionData`、`DT_PalWildSpawner`、`DT_BossSpawnerLoactionData`、`DT_DungeonEnemySpawnDataTable`、`DT_PalFishingSpotPalSpawnerDataTable`、`DT_PalFishPondLotteryDataTable`、`DT_PalRaidBoss`、`DT_CapturedCagePal`、`DT_PalShopCreateData`、`DT_PalRecruitDataTable` 與配種規則，為 299 隻可遊玩帕魯產出結構化取得方式摘要 `acquisition`（不儲存龐大 3D 地圖座標，僅保留來源渠道標籤：`wild_day`、`wild_night`、`field_boss`、`dungeon`、`fishing`、`raid_egg`、`cage`、`merchant`、`recruit`、`breeding_standard`、`breeding_unique`、`breeding_mutation`、`breeding_only`，以及野外／頭目出現等級區間 `wildLevelMin`–`wildLevelMax`）。
3. **鞍具與帕魯裝備科技解鎖資訊（`partner-skills.json` / `items.json`）**：
   - 自 `DT_TechnologyRecipeUnlock`（588 筆，實證 124/124 個 `SkillUnlock_*` 道具 100% 對應）抽取每項帕魯裝備／鞍具的 `techUnlock`（`level`［`LevelCap`］、`cost`［所需科技點］、`isAncientTech`［`IsBossTechnology`］、`requireTowerBoss`、`requireResearchId`），掛載於 `items.json` 並在 `partner-skills.json` 提供便捷查詢欄位（如 `saddleUnlockLevel`）。
4. **第一層驗證閘門與原子性發布擴充**：
   - 將 `progression.json` 納入 `AtomicDatasetPublisher` 同一組 staging／backup／rollback 流程與 `manifest.json`（含 `counts`、`modules.progression.sha256` 與退化防線）。
   - 擴充 `DatasetValidator` 跨表參照驗證：確保 `progression.json` 內引用的所有帕魯之魂、覺醒道具、IV 果實皆存在於 `items.json`；`partner-skills.json` 與 `items.json` 中所有 `pal_gear` 皆具合法科技解鎖等級；每隻帕魯皆有非空 `acquisition` 取得方式（絕不出現無任何取得來源的孤兒帕魯）。

**Blocked by:** 03: 技能、夥伴技能與帕魯相關道具模組

**Status:** ready-for-agent

- [x] 成功自官方 Dedicated Server 產出 `data/palworld/progression.json`，完整包含數值公式常數、工速 Lv 1–10 曲線、帕魯之魂 Lv 1–20 表、信賴度 Lv -3～10 門檻表、9 屬性覺醒道具與 3 種 IV 果實對照、Lv 1–100 升級經驗曲線，以及 168 項帕魯工作研究所永久加成
- [x] `data/palworld/pals.json` 補齊每隻帕魯專屬之 `friendshipGrowth` 4 項係數、`captureRateCorrect`、`expRatio` 以及結構化取得方式 `acquisition`（涵蓋野外日夜、頭目、地下城、釣魚、討伐蛋、牢籠、商人、招募與純配種標記及等級區間，不含龐大地圖座標）
- [x] 自 `DT_TechnologyRecipeUnlock` 完整串接全部 124 項 `SkillUnlock_*` 帕魯裝備／鞍具之解鎖等級、科技點與古代科技標記，同步呈現於 `items.json` 與 `partner-skills.json`
- [x] `items.json` 同步補入帕魯之魂（4 種）、屬性覺醒道具（9 種）與 IV 果實（3 種）並附清楚領域分類，且不混入無關建築或武器裝備
- [x] 第一層驗證閘門涵蓋 `progression.json` 結構檢查、新增道具跨表參照完整性與退化防線，補齊離線整合測試，並於真實 Dedicated Server 實跑通過 `extract --skip-download`、`dotnet test` 與 `verify-breeding`（100% 吻合）

## Comments

### 2026-11-23 實機抽取與驗證結果

- **對應伺服器建置**：Steam Build ID `25247047`（遊戲版本 `1.0.5.102999`，無 `.usmap` 裸讀全數通過）。
- **新增模組與欄位（已原子性發布 8 檔至 `data/palworld/`，全檔 UTF-8 無 BOM、純 LF、SHA-256）**：
  - **數值養成與研究所（`progression.json`）**：完整抽出 `BP_PalGameSetting` 戰鬥與作業公式常數（MaxLevel 80、MaxRank 5、覺醒 ×1.1、濃縮每星 +5%）、合併 12 項實裝工作適應性 Lv 0–10 真實工速曲線（`WorkSuitabilityDefineDataMap` ＋ `Collection`/`Deforest`/`Mining` 獨立結構）、搬運吸附半徑、10 種帕魯球捕捉等級對照與信賴度自動成長常數；同步抽出帕魯之魂強化表 20 階（`DT_CharacterUpgradeMasterDataTable`）、信賴度門檻 14 階（Lv -3～10）、9 種屬性覺醒道具（`DT_PalAwakeningItemElement`）、3 種 IV 果實（動態保留官方雙底線主鍵 `Fruit__defense_01`）、Lv 1–100 升級經驗曲線（`DT_PalExpTable_V1`，`long` 防止高階累積經驗溢位）與 168 項帕魯工作研究所永久加成（`DT_LabResearchDataTable`，含 `TextId` 與前置研究 ID）。
  - **帕魯本體擴充與取得方式（`pals.json`：299 筆，零孤兒帕魯）**：補齊每隻帕魯之 `friendshipGrowth` 4 項係數、`captureRateCorrect`、`expRatio`、`firstDefeatRewardItemId`；整合 10 張來源資料表、`DT_PalRecruitDataTable` 指向之 6 張招募子表（以 `structured: true` 解析完整資產路徑）、`DT_PalFishingSpotLotteryDataTable`＋`DT_PalFishShadowDataTable`（過濾 `Spot_01`/`Spot_Test`/`ShadowCheck*` 測試池）、`DT_SupplyIncident_Pal_*` 隕石／空投事件表及場景專屬可捕獲頭目定義（`FlowerPrince`、`Mothman`、`KingWhale` 等），僅保留來源標籤與野外／頭目等級區間，不輸出任何 3D 座標（涵蓋 `wild_day` 265、`wild_night` 276、`field_boss` 122、`dungeon` 170［含全部 11 隻 `Yakushima*`］、`fishing` 39、`raid_egg` 5、`cage` 86、`merchant` 92、`recruit` 201、`breeding_standard` 184、`breeding_unique` 90、`breeding_mutation` 261）。
  - **鞍具與帕魯裝備科技解鎖（`items.json`：449 筆 / `partner-skills.json`：299 筆）**：自 `DT_TechnologyRecipeUnlock`（588 筆）完整對齊 124/124 項 `pal_gear` 科技解鎖資訊（`techUnlock`）並同步於 `partner-skills.json` 掛載 `saddleUnlockLevel`；`items.json` 新增 `pal_soul`（4）、`awakening_item`（9）、`talent_fruit`（3）領域分類，未混入無關建築或武器裝備。
- **自動化測試與雙層驗證**：`dotnet test tools/PalworldExtractor/PalworldExtractor.sln` **50/50 全數通過**；`verify-breeding` 維持 **44,851 / 44,851（100.0000%）PASS**。
