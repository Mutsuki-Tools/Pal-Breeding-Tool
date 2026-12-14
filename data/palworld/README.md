# `data/palworld/` 說明檔

《幻獸帕魯》的帕魯、道具、配種與養成資料，以及對應的遊戲圖示。全部由 `tools/PalworldExtractor` 的 `interpret` 指令從第一手拆包檔案（`.cache/`）產生，**請勿手動編輯**；要修正資料請改拆包工具後重跑。資料來源與著作權立場見 [ADR-0005](../../docs/adr/0005-first-hand-game-unpack-data-source.md)。

- 遊戲版本：`1.0.5.102999`（以 `manifest.json` 的 `gameVersion` 為準）
- 資料格式版本：`schemaVersion` `2.0.0`
- 重建方式：`dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- unpack`，再 `-- interpret`（見 `tools/PalworldExtractor/README.md`）

## 來源

| 來源 | 內容 |
| --- | --- |
| Windows 版專用伺服器 `Pal-WindowsServer.pak`（維護者持有的 Steam 安裝） | 全部資料表與三語文字表（CUE4Parse JSON，存於 `.cache/server-pak/`） |
| Steam 版遊戲本體 `Pal-Windows.pak`（同上） | 圖示貼圖（解碼成 PNG，存於 `.cache/client-pak/textures/`） |
| 伺服器主執行檔的反組譯（Ghidra） | 說明文字佔位符的代入規則（函式 `0x14318D5A0`、`0x1431B9220`、`0x1431B9440`），只用來決定解讀方式，不輸出任何虛擬碼 |

追溯方式：

- `manifest.json` 的 `firstHand`：遊戲版本；兩個 pak 與兩個主執行檔（`palworldPak`、`palServerPak`、`palworldExecutable`、`palServerExecutable`）的版本、大小與 SHA-256；本次讀過的 `.cache/` 檔案數（`cacheFilesRead`）與總指紋（`cacheFilesSha256`，所有「路徑＋SHA-256」排序後的 SHA-256）。
- `assets/sources.json`：每張圖示取自哪張遊戲貼圖（`texture`，遊戲內路徑 `/Game/...`，對應 `.cache/client-pak/textures/Pal/Content/...png`）；借用其他鍵的貼圖時記於 `substituteOf`。
- `manifest.json` 的 `notes`：解讀時套用的過濾與對齊（例如未實裝的特殊配種組合、資料表間鍵名大小寫的對齊）。

## 檔案

| 檔案 | 內容 | 主鍵 | 來源資料表（節錄） |
| --- | --- | --- | --- |
| `manifest.json` | 版本、筆數、各模組 SHA-256、圖示統計、第一手來源 | — | — |
| `pals.json` | 帕魯 299 筆：圖鑑編號、屬性、尺寸、食量、能力值、配種值（`combiRank`、`combiDuplicatePriority`）、雄性機率、蛋、工作適應性、移動、掉落、牧場產出、夥伴技能 ID、友好度成長、取得方式（`acquisition`） | `id` | `DT_PalMonsterParameter`、`DT_PalDropItem`、`DT_PaldexDistributionData`、`DT_PalWildSpawner`、`DT_PalRecruitDataTable`、`DT_CapturedCagePal`、`DT_DungeonEnemySpawnDataTable` 等 |
| `breeding.json` | 配種規則常數（`rules`）、突變（`mutation`）、5 種蛋糕（`cakes`）、特殊配種組合 250 筆（`uniqueCombos`） | `uniqueCombos`：`parentA`＋`parentB` | `DT_PalCombiUnique`、`BP_PalGameSetting`、`DA_BreedingItemEffectData` |
| `passives.json` | 被動技能 115 筆：階級、抽選權重、效果、觸發條件、取得類別、天生持有的帕魯、手術台 | `id` | `DT_PassiveSkill_Main`、`DT_OperatingTablePassiveSkillDataTable` |
| `active-skills.json` | 主動技能 320 筆與各帕魯的技能表（D12：只輸出、不解讀機制） | `skills[].id` | `DT_WazaDataTable`、`DT_WazaMasterLevel` |
| `partner-skills.json` | 夥伴技能 299 筆：騎乘、滑翔、鞍具、主動觸發與各階數值 | `id`（＝帕魯 ID） | `DT_PartnerSkill`、`DT_PartnerSkillParameter` |
| `items.json` | 帕魯相關道具 449 筆（範圍見 `manifest.json` 的 `notes`）：分類、稀有度、價格、`iconName` 等 | `id` | `DT_ItemDataTable` |
| `progression.json` | 能力值公式、工作速度、捕獲球、友好度、帕魯之魂、覺醒、潛力果實、經驗曲線、研究所 168 筆 | — | `BP_PalGameSetting`、`DT_LabResearchDataTable`、`DT_PalExpTable_V1`、`DT_FriendshipRankTable` 等 |
| `l10n/{en,ja,zh-Hant}.json` | 三語名稱與說明文字，各 1704 筆；佔位符已代入 | 各區段以 ID 為鍵 | `DT_PalNameText_Common`、`DT_SkillNameText_Common`、`DT_ItemNameText_Common` 等文字表與 `DT_PartnerSkillAppendText` |
| `assets/<類別>/<鍵>.webp` | 遊戲圖示，最長邊 128 px 的 WebP（Git LFS） | 檔名＝鍵 | 見下節 |
| `assets/sources.json` | 圖示來源貼圖 | 類別 → 鍵 | — |

### 圖示

| 類別 | 筆數 | 鍵 | 貼圖來源 |
| --- | --- | --- | --- |
| `pals` | 299 | `pals.json` 的 `id` | `DT_PalCharacterIconDataTable`（列鍵不分大小寫比對，10 筆只差大小寫） |
| `items` | 181 | `items.json` 不重複的 `iconName`（含 9 種屬性帕魯蛋與突變帕魯蛋） | `DT_ItemIconDataTable`（列鍵不分大小寫） |
| `elements` | 9 | `Normal`、`Fire`、`Water`、`Electricity`、`Leaf`、`Dark`、`Dragon`、`Earth`、`Ice` | `UI/Main_Menu/T_Icon_element_NN`；編號是遊戲介面的排列順序，不是 `EPalElementType` 的順序，逐張目視核對 |
| `work` | 12 | `pals.json` 的 `workSuitability` 鍵 | `UI/InGame/T_icon_palwork_NN`；`08` 是製藥、`09` 是採油（不在本專案範圍），其餘照 `EPalWorkSuitability` 順序，逐張目視核對 |
| `ui` | 7 | `breeding_farm`、`alpha`、`lucky`、`nocturnal`、`gender_male`、`gender_female`、`mutation` | 配種牧場的建築圖示、頭目帕魯標記、幸運帕魯標記、夜間時段、性別、突然變異標記；路徑見 `assets/sources.json` |

驗證閘門要求每一類的覆蓋率都是 100%（每個鍵恰好一張圖、沒有多餘的圖），任何缺漏都不發布。

## 欄位語意補充

- **`acquisition.sources`**（`pals.json`）：
  - `breeding_standard`：至少有一組親代以一般配種公式（最接近配種值、同值時依 `combiDuplicatePriority`）配得出這個物種。
  - `breeding_unique`：`breeding.json` 的特殊組合中，至少有一組的子代是它，**而且子代不是親代之一**。親代自身就是子代的組合（例如 `NightLady` × `NightLady_Dark` → `NightLady`）不算取得管道，因為要先有這個物種才能配。
  - `breeding_mutation`：突變配種抽得到的物種（研究 R3 §3.3 的候選池）。
  - 其餘標籤（`wild_day`、`wild_night`、`dungeon`、`field_boss`、`recruit`、`merchant`、`cage`、`fishing`、`raid_egg`）沿用舊版定義。
- **`internalIndex`**（`passives.json`）：該被動在 `DT_PassiveSkill_Main` 的列序（0 起算，含未輸出的非帕魯被動列）。遊戲依這個順序建立隨機新增、彩虹與突變專屬的抽選池（伺服器 `0x142FFD7D0`），抽選結果與池順序有關，見工單 04 的機制規則原型。2.0.0 之後新增的欄位，不改變既有欄位，因此 `schemaVersion` 不變。
- **`descriptionByRank`**（`l10n/*.json` 的 `partnerSkills`）：夥伴技能說明依 0★～4★ 各代入一次的 5 個版本；`description` 等於 `descriptionByRank[0]`（0★）。
- **佔位符代入**（被動與夥伴技能說明）：
  - 夥伴技能：`{Passive{N}_EffectValue{M}}` 取該階第 N 個被動的第 M 個效果值；`{ReferencePassive{N}_EffectValue{M}}` 取該階的第 N 個參照被動；`{ActiveSkillMainValueByRank}`、`{ActiveSkillOverWriteCoolTime}`、`{ActiveSkillOverWriteEffectTime}` 取該階的值；找不到時代入 0。`{ReferenceMsgId_X}` 代入 `DT_PartnerSkillAppendText` 的 `X_Rank_{階}` 列（該列空白就代入空字串）。
  - 被動：`{EffectValueN}` 代入該被動自身的第 N 個效果值。
  - 數字格式比照遊戲的 `FText::AsNumber` 預設：四捨六入五成雙到小數 3 位、千分位逗號、保留負號。
  - 代入後才處理 RichText 標記。

## 格式版本 2.0.0 的變更（相對 1.0.0）

| 變更 | 檔案與欄位 | 說明 |
| --- | --- | --- |
| 刪除 | `breeding.json` `rules.sameSpeciesProducesSelf` | 這是寫死在拆包工具裡的常數，不是遊戲資料。研究 R3 確認遊戲沒有「同種配種必得同種」這條獨立規則：同種結果由特殊組合（`DT_PalCombiUnique` 有 114 列同種自配）與一般公式導出，奧滄鯨（`KingWhale`）與花冠葉泥泥（`PlantSlime_Flower`）同種配種會得到別的物種。配種求解由工單 04 依遊戲規則重寫 |
| 刪除 | `manifest.json` `buildId`、`usedUsmap` | 不再使用 SteamCMD；第一手版本改記於 `firstHand` |
| 刪除 | `manifest.json` `assets.palIcons`、`counts.palIcons` | 改為 `assets.icons` 與 `counts["icons.<類別>"]` |
| 語意改變 | `pals.json` `acquisition.sources` 的 `breeding_*` | 見上節；從「有資料列提到」改為「遊戲中真的配得出來」 |
| 語意改變 | `manifest.json` `source`、`localizationSources.*`、`l10n/*.json` `source` | 改為第一手拆包來源的說明文字 |
| 新增 | `manifest.json` `firstHand` | 第一手版本與輸入檔 SHA-256 |
| 新增 | `manifest.json` `assets.icons.<類別>` | 每類圖示的目錄、格式、筆數、應有筆數、覆蓋率、總大小、最大尺寸與總 SHA-256 |
| 新增 | `l10n/*.json` `partnerSkills.*.descriptionByRank` | 見上節 |
| 新增 | `assets/items/`、`assets/elements/`、`assets/work/`、`assets/ui/`、`assets/sources.json` | 圖示由遊戲本體貼圖產生 |
| 值改變 | `assets/pals/*.webp` | 由 PalCalc 的頭像改為遊戲本體貼圖 |
| 值改變 | `l10n/*.json` 被動與夥伴技能 `description` | 佔位符已代入，三語零殘留 `{...}` |

## 已知缺口

- **花冠葉泥泥（`PlantSlime_Flower`）的頭像**：圖示表沒有這一列，暫用葉泥泥（`PlantSlime`）的頭像（`assets/sources.json` 標有 `substituteOf`），是閘門例外清單中唯一的一筆。`T_PlantSlime_Skin001_icon_normal` 未採用。待維護者在遊戲中查證。
- **被動技能說明的負值**：伺服器執行檔裡沒有被動說明的格式化程式，目前直接代入原始效果值（證據等級 D）。多數負值讀起來正確（例如 `Stamina_Down_1`），但下列兩筆的語意可能重複了負號，待實機核對：
  - `CoolTimeReduction_Down_1`：「主動技能的冷卻時間延長-15%」
  - `SalePrice_Down_1`：「交易價格惡化-10%」
- **奧滄鯨（`KingWhale`）騎乘**：遊戲資料沒有可騎乘的設定，本資料不手工補值（工單 05／06 待查）。D19 已決定配種功能排除奧滄鯨。
- **突變與無法配種的判定**：`breeding_mutation` 與 `isBreedable` 是本版資料的快照，突變測試向量與黃金基準屬於規則，留給工單 04。
- **屬性與工作適應性的圖示編號**：遊戲資料沒有「編號 → 列舉值」的對照，對應表是逐張目視核對後寫在拆包工具（`GameIconCatalog`），改版新增屬性或工作時要重新核對。

## 版權聲明

本工具為玩家自製的非官方輔助工具，與 Pocketpair, Inc. 無任何關聯，亦未獲其認可或贊助。
《幻獸帕魯》（Palworld）之遊戲圖示、帕魯與道具名稱、遊戲文字及機制公式等，著作權均屬 Pocketpair, Inc. 所有。

應用程式內依語系顯示繁中、英、日三語版本，定稿文字見 ADR-0005。
