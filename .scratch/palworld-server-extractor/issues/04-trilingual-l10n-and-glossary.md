# 04: 三語本地化匯出（zh-Hant / en / ja）與官方詞彙表補齊

**What to build:** 依據 Ticket 01 對 Dedicated Server 本地化資源的實測結果，在管線中實作繁體中文（`zh-Hant`）、英文（`en`）與日文（`ja`）三語本地化抽取與輸出（涵蓋全部已產出模組的帕魯名、屬性、工作適應性、被動、主動技、夥伴技能與相關道具名稱／描述）；若實測確認伺服器端有特定本地化檔缺漏，則依 ADR-0001 透過可插拔且授權乾淨（MIT 或本機遊戲客戶端）的備援來源補齊，嚴格排除非商業與 GPL 來源。同時在驗證閘門加入三語覆蓋率稽核，並依據實測拆出的官方繁體中文原文，將核心遊戲專有名詞補齊至專案根目錄的領域詞彙表（`GLOSSARY.md`）。

**Blocked by:** 01: 跨平台 SteamCMD 引導與 Dedicated Server 探測（Probe）, 03: 技能、夥伴技能與帕魯相關道具模組, 03b: 數值養成公式、鞍具科技解鎖與帕魯取得方式模組

**Status:** ready-for-agent

- [x] 管線獨立產出 `zh-Hant`、`en`、`ja` 三語本地化 JSON，結構具備語系鍵值擴充性，且涵蓋帕魯、屬性、工作適應性、被動、主動技、夥伴技能與相關道具
- [x] 若伺服器端缺少部分語系資源，可插拔補齊模組僅使用符合 ADR-0001 授權規範之來源並於 manifest 標記資料出處
- [x] 驗證閘門自動檢查三語覆蓋率，當關鍵條目缺漏翻譯或空白時能明確回報缺失鍵名與語系（附離線測試）
- [x] 依據實測拆出的官方繁體中文原文，將遊戲專有領域術語（如配種力相關概念、突變蛋、應用技術書等官方譯名）正式補錄至根目錄 `GLOSSARY.md`

## Comments

### 2026-11-23 實機抽取與驗證結果

- **對應伺服器建置**：Steam Build ID `25247047`（遊戲版本 `1.0.5.102999`，鎖定 `CUE4Parse 1.2.2`，無 `.usmap` 裸讀全數通過）。
- **三語本地化輸出（`data/palworld/l10n/{zh-Hant,en,ja}.json`，每語系 1,704 條，100% 源自官方 Dedicated Server）**：
  - 依語系路徑前綴明確讀取三語文字表（`zh-Hant`：`Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/`、`en`：`Pal/Content/L10N/en/Pal/DataTable/Text/`、`ja`：`Pal/Content/Pal/DataTable/Text/`），並支援注入額外 `LocaleSourceDescriptor` 擴充新語系。
  - 完整涵蓋 12 大領域：屬性（9）、工作適應性名稱與說明（12）、異常狀態（9）、據點工作體制（4）、帕魯球（10）、基礎能力值（10）、帕魯名稱與圖鑑說明（299，含 `overrideNameTextId` 與 `PlantSlime_Flower` 基礎種族回退）、被動技能（115，含 `overrideNameTextId`／`overrideDescMsgId`／`overrideSummaryTextId`）、主動技能（320）、夥伴技能（299，對接 `DT_PalFirstActivatedInfoText`）、帕魯相關道具（449，含帕魯之魂、覺醒晶石、雙底線 `Fruit__defense_01` 堅壁之果等潛力果實與 124 項 `SkillUnlock_*` 鞍具／裝備）與帕魯工作研究所（168，含 `textId` 與 10 項 `effectDescriptionTextIdOverride`）。
  - 自動解析 Unreal Engine 富文本參照標籤（`<characterName>`、`<itemName>`、`<mapObjectName>`、`<uiCommon>`、`<activeSkillName>`，含官方 `zh-Hant` `PAL_LONG_DESC_Mothman` 中 `Mothmon` 拼字勘誤），並統一 `\n` 換行、移除顯示樣式標籤，保留等級動態變數 `{...}` 與原文彩蛋文字（如 `< ://Error_Code:146DC >`）。
- **可插拔 ADR-0001 備援與原子發布**：
  - 實作 `ILocalizationFallbackProvider`、`LocalizationLicensePolicy`（僅放行本機官方客戶端與 MIT／Apache-2.0／BSD／ISC／CC0／Unlicense，嚴格封鎖 GPL 與非商業授權）與 `LocalClientLocalizationFallbackProvider`（支援 `--client-pak-dir` 選填參數與自訂語系擴充），伺服器缺漏或回傳佔位符時自動補齊並於 `manifest.json` 的 `localizationSources` 標記來源。
  - 三語檔案已納入 `AtomicDatasetPublisher` 同一組 staging／backup／rollback 流程（全 11 檔 UTF-8 無 BOM、純 LF、SHA-256），並於 `DatasetValidator` 納入三語覆蓋率與佔位符稽核及 `l10n:*` 退化防線。
- **官方詞彙表補齊與三級名詞規範（`GLOSSARY.md`、`AGENTS.md`、`docs/agents/domain.md`）**：訂定「官方原文術語優先 → 主流社群術語次優先 → 避免自創用語（僅保留專案標題『配種世界線』）」原則，將詞彙表清楚分為三級並校正官方英譯與社群主流用語（廢止自創詞「純蛋招」、「功能蛋糕」，改以官方原文與「遺傳技」、「繁殖力」、「配種優先序」等主流社群術語對齊）。
- **自動化測試與雙層驗證**：`dotnet test tools/PalworldExtractor/PalworldExtractor.sln` **59 / 59 全數通過**；`verify-breeding` 維持 **44,851 / 44,851（100.0000%）PASS**。
