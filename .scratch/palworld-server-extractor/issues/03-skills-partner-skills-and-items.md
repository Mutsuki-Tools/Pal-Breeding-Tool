# 03: 技能、夥伴技能與帕魯相關道具模組

**What to build:** 在既有的抽取與驗證管線之上，補齊支撐新一代「帕魯配種世界線」圖鑑、多維度篩選與智慧提示所需的四大領域模組：被動技能與帕魯手術台對照（品級分層、效果數值、可手術分類［內建／永久晶片／耗材晶片］與不可手術之傳說／討伐詞條標記）、主動技能與蛋招（屬性、威力、冷卻、專屬技／技能果實／可遺傳蛋招標記及各帕魯升級習得表）、夥伴技能與坐騎／輔助分類（陸行／飛行／水上／滑翔、鞍具需求與功能分類），以及帕魯相關道具子集（僅收錄擊敗掉落物、牧場產出、5 種功能蛋糕、應用技術書、手術植入體與技能果實）。同步擴充驗證閘門以檢查跨表參照完整性，確保所有帕魯引用的技能與道具皆存在於對應模組中（若 Ticket 01 探測顯示個別欄位需調整，依實測結果彈性微調並記錄於版本清單）。

**Blocked by:** 02: 核心帕魯與配種管線＋雙層驗證閘門

**Status:** ready-for-agent

- [x] 成功自官方 Dedicated Server 抽出被動技能模組，準確標示支援帕魯手術台之項目與分類，以及不可手術之傳說／討伐限定詞條
- [x] 成功抽出主動技能模組與各帕魯升級習得表，能區分專屬技、技能果實可學技與無果實純蛋招
- [x] 成功抽出夥伴技能模組，包含坐騎類型分類與功能輔助標籤，可支撐圖鑑篩選
- [x] 成功抽出帕魯相關道具子集，完整涵蓋擊敗掉落物、牧場產出、功能蛋糕、應用技術書、手術植入體與技能果實，且不混入無關裝備或建築資料
- [x] 第一層驗證閘門新增跨表參照完整性檢查（任何懸空技能或道具參照都會讓驗證失敗），並補齊對應離線整合測試與真實 Server 實跑驗證

## Comments

### 2026-11-22 實機抽取與跨表參照驗證結果

- **對應伺服器建置**：Steam Build ID `25247047`（遊戲版本 `1.0.5.102999`，無 `.usmap` 裸讀全數通過）。
- **結構化 DataTable 讀取**：於 `IAssetArchiveReader` 新增 `ReadStructuredDataTable()`（以 `ConvertStructuredValue` 保留巢狀 Struct／Array），避免 `DT_PartnerSkillParameter` 巢狀欄位遭 `ReadDataTable()` 摘要截斷，且完全維持既有 `probe` 與 `ServerProberTests` 行為不變。
- **四大新模組實測結果（已原子性發布至 `data/palworld/`）**：
  - **被動技能（`passives.json`：115 筆）**：以官方 `DT_PassiveSkill_Main` 的 `Category == SortDisplayable` 精準鎖定 115 項標準帕魯被動（與 `palcalc` 115 筆 0 誤差）；對照 `DT_OperatingTablePassiveSkillDataTable`（54 筆）＋ `DT_ItemDataTable` 完整分類為內建 `base`（19）、永久晶片 `reusable_chip`（14）、耗材晶片 `consumable_chip`（21）與不可手術 `none`（61，含 5 項傳說／討伐限定 `Legend`, `Witch`, `EternalFlame`, `Invader`, `Salvation`）。
  - **主動技能與升級習得表（`active-skills.json`：320 筆技能 ＋ 299 隻帕魯習得表）**：涵蓋技能果實可學技 92 項、特殊果實限定技 1 項（`Psychokinesis`）、無果實純蛋招 11 項、專屬技 216 項（含 5 項夥伴技能專屬 `WazaID` 以確保零懸空參照）；`DT_WazaMasterLevel` 之大小寫差異鍵（如 `GhostAnglerFish`、`LazyCatFish`）已正規化對齊 `pals.json`，299/299 隻帕魯升級習得表與 `palcalc` 0 誤差。
  - **夥伴技能與坐騎（`partner-skills.json`：299 筆）**：結合 `DT_PartnerSkillParameter`、`DT_PartnerSkill`、`BP_GliderComponent`（7 隻官方滑翔傘帕魯）與帕魯 Blueprint 繼承鏈（`RideMarker`、`MovementType`、`bIsHoverWaterPal`），精確分類陸行坐騎 80、飛行坐騎 28、水上坐騎 12（共 120 隻可騎乘，其中 114 隻需鞍具，非坐騎帕魯裝備不誤標為鞍具）、滑翔傘 7、非坐騎 172，並自官方效果枚舉自動推導功能輔助標籤。
  - **帕魯相關道具子集（`items.json`：437 筆）**：嚴格排除無關建築與一般武器／防具，涵蓋擊敗掉落 116（並正規化 `DT_PalDropItem` 小寫 `poppy` → `Poppy`）、牧場產出 30、功能蛋糕 5、實裝應用技術書 12（排除未實裝 `Dummy_WorkSuitability_AddTicket_OilExtraction`）、手術植入體 35、技能果實 93，並為維持跨表參照零懸空與涵蓋手術台變性功能同步收錄帕魯蛋 47、帕魯鞍具／裝備 124 與帕魯性轉藥 `PalGenderReverse`（已記錄於 `manifest.json` `notes`）。
- **自動化測試與驗證閘門**：`dotnet test tools/PalworldExtractor/PalworldExtractor.sln` **44/44 全數通過**（含跨表懸空參照攔截、退化防線與 7 檔純 LF 原子發布）；`verify-breeding` 維持 **44,851 / 44,851（100.0000%）PASS**。
