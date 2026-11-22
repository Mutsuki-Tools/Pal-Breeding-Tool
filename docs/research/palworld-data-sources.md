# 幻獸帕魯（Palworld）配種工具公開資料來源調查報告

- **調查日期**：2026-11-22
- **對應遊戲版本**：Palworld 正式版 `v1.0.5`（已涵蓋 Sakurajima、Feybreak `v0.4.11`、Tides of Terraria `v0.6.0`、Home Sweet Home `v0.7.0` 及 `v1.0` 正式版 Sunreach / World Tree 更新）
- **調查範圍**：GitHub 開源資料集與工具、公開 Wiki API（`palworld.wiki.gg`）、解包資料站（`paldb.cc`）、以及 Unreal Engine 遊戲檔自主解包工具鏈。

---

## 1. 摘要結論

1. **既有知名早期 API 專案皆已停更，切勿採用**：早期最常被文章引用的 [`mlg404/palworld-paldex-api`](https://github.com/mlg404/palworld-paldex-api)（最後更新 `2024-05-10`）、[`xpao24/palworld-api`](https://github.com/xpao24/palworld-api)（`2024-03-20`）與 [`PalworldDataTools/PalworldDataExtractor`](https://github.com/PalworldDataTools/PalworldDataExtractor)（`2024-02-22`）皆已荒廢超過兩年，完全缺少 Sakurajima、Feybreak、Terraria 聯動與 v1.0 新增帕魯。
2. **強烈建議改用「公式即時計算」，廢除龐大靜態配種表**：Palworld 的配種公式已於 `v1.0.5.102999` 經逆向工程完整驗證（詳見第 4 節）。只需維護約 300 筆帕魯基本參數（含 `CombiRank` 與 `CombiDuplicatePriority`）及約 257 筆特殊組合（`DT_PalCombiUnique`），即可在前端或後端即時算出全配對結果與最短配種路徑，無需維護近 9 MB 的靜態全配對表。
3. **沒有單一「完美且 MIT 授權」的來源能一次滿足所有欄位，建議採用「建置期 ETL 合併」策略**：
   - **核心配種 + 繁體中文（`zh-Hant`）+ 離線頭像主力**：[`tylercamp/palcalc`](https://github.com/tylercamp/palcalc)（MIT、292 Stars、最後更新 `2026-11-20`）。內建 `db.json`（含 `CombiRank`、`CombiDuplicatePriority`、17 語系含 `zh-Hant`、性別比例、工作適應性、食量）與 300 張帕魯 PNG 頭像；唯獨每隻帕魯物件未直接填入「屬性」、「掉落物」與「夥伴技能」（`PartnerSkill` 欄位目前為 `null`）。
   - **補齊屬性、夥伴技能與完整特殊組合**：
     - 若工具維持**非商業開源**：可搭配 [`palsphere/palsphere-data`](https://github.com/palsphere/palsphere-data)（最後更新 `2026-11-19`，`v1.0.5`，含 333 物種、屬性、夥伴技能、257 筆 `DT_PalCombiUnique`；非商業署名授權）。
     - 若需**商業友善 / 寬鬆授權**或補齊「擊敗掉落物」：可結合 [`palworld.wiki.gg` Cargo API](https://palworld.wiki.gg/api.php?action=cargotables)（CC BY-SA 4.0，含 `Pal`、`PalBreeding`、`PalElement`、`PalPartnerSkill`、`DropDefeat` 等資料表）與 [`Awy64/palworld-atlas-data`](https://github.com/Awy64/palworld-atlas-data)（MIT，含屬性與 257 筆特殊組合）。
   - **完整繁體中文（含道具／掉落物／技能／工作適應性）參考**：[`oMaN-Rod/palworld-save-pal`](https://github.com/oMaN-Rod/palworld-save-pal)（PalStudio，320 Stars、最後更新 `2026-11-08`）內含最完整的遊戲解包 `data/json/l10n/zh-Hant/`（涵蓋帕魯、屬性、工作適應性、道具、技能）；但該專案採用 **GPL-3.0** 授權，若本工具不採 GPL-3.0，應避免直接照搬其程式碼或衍生資料結構，改從官方遊戲檔自行解包或僅作比對參考。
   - **長期保底方案（自主解包）**：採用 [`Awy64/palworld-atlas-data`](https://github.com/Awy64/palworld-atlas-data) 驗證過的路徑——以 GitHub Actions 匿名透過 SteamCMD 下載免費的 **Palworld Dedicated Server（Steam App ID `2394010`）**，搭配 `CUE4Parse` 自動解析 `DT_PalMonsterParameter` 與 `DT_PalCombiUnique`（目前 Linux 伺服器版甚至無需外部 `.usmap` 檔即可讀取關鍵 DataTable）。

---

## 2. 候選資料來源總比較表

> 以下所有 GitHub 活躍度、檔案結構與 API 狀態皆於 **2026-11-22** 實測驗證。

| 資料來源 | 類型 | 最後更新 (`pushed_at`) | 涵蓋遊戲版本 | 基本資料完整度 | 配種資料 (`CombiRank` / 平手序 / 特殊組合) | 繁體中文 (`zh-TW` / `zh-Hant`) | 圖片資源 | 授權 / 風險 | 原始連結 |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **`tylercamp/palcalc`** | GitHub 專案（內含 JSON & 圖檔） | `2026-11-20`（極活躍） | `v1.0.5`（DB `v28`，299 隻帕魯） | 編號/亞種、內部 ID、工作適性、食量、性別比、數值；**缺**掉落物、夥伴技能內容、單隻屬性欄位 | ✅ `BreedingPower`、`BreedingPowerPriority`、完整 `breeding.json`（含親代性別條件） | ✅ 內建 17 語系含 `zh-Hant`（帕魯名、屬性名、技能名） | ✅ `PalCalc.UI/Resources/Pals` 內含 300 張 PNG | **MIT**（專案程式碼）；遊戲美術/資料 IP 屬 Pocketpair | [GitHub](https://github.com/tylercamp/palcalc) |
| **`palsphere/palsphere-data`** | GitHub 純資料集（JSON / CSV） | `2026-11-19`（極活躍） | `v1.0.5`（333 種物種含變體） | 編號/後綴、內部 ID、屬性、工作適性、食量、夥伴技能詳述、數值、主動技；**缺**掉落物、`CombiDuplicatePriority` | ⚠️ 有 `combiRank` 與 257 筆 `breeding-unique.json`，但未直接公開 `CombiDuplicatePriority` | ❌ 僅英文 | ❌ 明確移除圖檔與貼圖路徑 | **非商業署名授權**（禁止商業用途） | [GitHub](https://github.com/palsphere/palsphere-data) |
| **`Awy64/palworld-atlas-data`** | GitHub 自動化資料集 + Pages | `2026-09-15`（自動化每 6 小時檢查） | `v1.0.5`（Steam Build `25247047`，289 隻帕魯） | 編號、內部 ID、屬性、工作適性、食量、基礎數值；**缺**掉落物、夥伴技能、性別比 | ⚠️ 有 `breedingRank` 與 257 筆 `uniquePairs`，但輸出 JSON 未含 `CombiDuplicatePriority` | ❌ 僅英文 | ❌ 不提交遊戲美術資產 | **MIT**；從官方 Dedicated Server 自動萃取 | [GitHub](https://github.com/Awy64/palworld-atlas-data) |
| **`oMaN-Rod/palworld-save-pal`** | GitHub 存檔編輯器（內含完整解包 JSON） | `2026-11-08`（極活躍） | `v1.0.5`（`pals.json` 含 810 筆含 Boss/NPC） | 編號、內部 ID、屬性、工作適性、食量、性別比、數值、技能；**缺**直接嵌入的掉落物與夥伴技能詳述 | ⚠️ 有 `combi_rank`、`ignore_combi`、`breeding.json`、`breeding_meta.json` | ✅ 最齊全 `l10n/zh-Hant/`（帕魯、屬性、工作、道具、技能） | ⚠️ JSON 有 icon 檔名，但圖檔未直接放於標準靜態目錄 | **GPL-3.0**（具傳染性，非 GPL 專案慎用） | [GitHub](https://github.com/oMaN-Rod/palworld-save-pal) |
| **`palworld.wiki.gg`** | MediaWiki + Cargo 公開 API | 持續由社群維護 | `v1.0.5`（`Pal` 表共 302 筆） | 編號、內部 ID、屬性、工作適性、食量、夥伴技能、掉落物（`DropDefeat` 等）、性別比 | ✅ `PalBreeding` 表含 `breedingRank`、`combiDuplicatePriority`、`maleProbability`、`isUniqueCombo`、`palEgg` | ❌ 僅英文站（`/zh/` 站實測不存在） | ✅ Wiki 檔案可透過 MediaWiki `imageinfo` API 查詢 | **CC BY-SA 4.0**（需署名並以相同方式分享） | [Wiki](https://palworld.wiki.gg/) / [API](https://palworld.wiki.gg/api.php) |
| **`paldb.cc`** | 社群解包資料庫網站 | 持續維護（首頁標示 `v1.0.5`） | `v1.0.5` | 全遊戲資料最完整（含掉落物、夥伴技能數值、配種表） | ✅ 網站內建配種計算機與完整清單，但**無公開 JSON API** | ✅ 完整支援 `/tw/` 台灣繁體中文站 | ⚠️ `cdn.paldb.cc` 提供 WebP（實測未擋 Referer），但不建議盜連 | 無公開資料授權；依賴爬蟲易破版且有禮節/封鎖風險 | [PalDB 繁中站](https://paldb.cc/tw/) |
| **已停更舊專案** (`mlg404` / `xpao24` 等) | GitHub 舊專案 | `2024-02` ~ `2024-05` | 僅早期 `v0.1` ~ `v0.2` | 嚴重過時 | 嚴重過時，缺少數百種新帕魯與新特殊組合 | 無或過時 | 僅初期 137 隻左右 | 已停更，**不建議採用** | [mlg404](https://github.com/mlg404/palworld-paldex-api) / [xpao24](https://github.com/xpao24/palworld-api) |

---

## 3. 各候選資料來源詳細評估

### 3.1 `tylercamp/palcalc`（PalCalc）— 配種核心與繁中名稱首選

- **專案連結**：[https://github.com/tylercamp/palcalc](https://github.com/tylercamp/palcalc)
- **更新與活躍度**：292 Stars，MIT 授權，最後推送為 `2026-11-20`，緊跟 `v1.0.5` 版本，且內附完整的逆向工程驗證報告 [`PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)。
- **關鍵檔案與結構**：
  - [`PalCalc.Model/db.json`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.Model/db.json)（約 1.75 MB，DB 版本 `v28`，收錄 299 隻可遊玩帕魯）：
    - `Id`: `{ "PalDexNo": 37, "IsVariant": true }`（可識別亞種）。
    - `LocalizedNames`: 內建 17 國語言，直接包含官方譯名 `"zh-Hant"`（例如 `"金盔仔"`、`"闇魔羊"`、`"冰絲特"`）與 `"en"`。
    - `InternalName`（如 `"BadCatgirl"`、`"TentacleTurtle_Ground"`）、`InternalIndex`。
    - `BreedingPower`（對應遊戲 `CombiRank`）與 `BreedingPowerPriority`（對應遊戲 `CombiDuplicatePriority`）。
    - `WorkSuitability`（12 項工作適應性等級）、`FoodAmount`、`MaxFullStomach`、`Nocturnal`、`Rarity`、`Size`、基礎數值與升級技能表。
    - 頂層另含 `BreedingGenderProbability`（各帕魯公母機率）、`Elements`（9 屬性 17 語系名稱）、`PassiveSkills`、`ActiveSkills`。
  - [`PalCalc.Model/breeding.json`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.Model/breeding.json)（約 8.94 MB）：預計算之全配對結果表（包含 `Parent1Gender` / `Parent2Gender` 欄位，可支援具性別條件的特殊組合）。
  - [`PalCalc.UI/Resources/Pals/`](https://github.com/tylercamp/palcalc/tree/main/PalCalc.UI/Resources/Pals)：內含 **300 張帕魯 PNG 頭像**（如 `Aegidron.png`），直接由 `PalCalc.GenDB` 從遊戲客戶端提取。
- **不足之處**：
  - 實測 `db.json` 中每隻帕魯物件的 `PartnerSkill` 欄位目前皆為 `null`，且未包含每隻帕魯的「屬性清單（`Elements`）」與「擊敗掉落物（Drops）」。
  - `Id.IsVariant` 僅為布林值；若同一編號存在多個亞種（如 `B`、`C` 後綴），需以 `InternalName` 作為主鍵，並由其他來源或遊戲表補齊 `ZukanIndexSuffix`。

### 3.2 `palsphere/palsphere-data` — 乾淨的結構化 JSON/CSV（非商業用途）

- **專案連結**：[https://github.com/palsphere/palsphere-data](https://github.com/palsphere/palsphere-data)（對應網站 [palsphere.app](https://palsphere.app)）
- **更新與活躍度**：最後推送 `2026-11-19`，[`data/manifest.json`](https://github.com/palsphere/palsphere-data/blob/main/data/manifest.json) 明確標示對應遊戲版本 `1.0.5`，支援 JSON 與 CSV 雙格式。
- **關鍵檔案與結構**：
  - [`data/species.json`](https://github.com/palsphere/palsphere-data/blob/main/data/species.json)（333 筆）：包含 `tribeKey`、`codename`、`zukanIndex`、`zukanIndexSuffix`、`elements`、`combiRank`、`isBreedable`、`genderRatio`、`foodAmount`、`workSuitability`、`partnerSkill`（含標題與詳細說明）、`activeSkills`、`stats` 等。
  - [`data/breeding-unique.json`](https://github.com/palsphere/palsphere-data/blob/main/data/breeding-unique.json)（257 筆）：直接對應遊戲 `DT_PalCombiUnique` 表的特殊固定配種組合（`parentA`、`parentB`、`child`）。
- **不足與限制**：
  - **僅英文**，不含 `zh-Hant` 翻譯。
  - 未輸出 `CombiDuplicatePriority` 與掉落物（`drops`）。
  - 刻意移除所有圖檔與貼圖路徑（`stripped: ["icon paths", "texture paths", ...]`）。
  - **授權限制**：[`LICENSE.md`](https://github.com/palsphere/palsphere-data/blob/main/LICENSE.md) 規定僅限個人、教育與**非商業用途**，且須標註出處並連結回 `https://palsphere.app`。

### 3.3 `Awy64/palworld-atlas-data` — MIT 授權自動化管線典範

- **專案連結**：[https://github.com/Awy64/palworld-atlas-data](https://github.com/Awy64/palworld-atlas-data)
- **更新與活躍度**：MIT 授權，透過 GitHub Actions 每 6 小時自動偵測 Steam Dedicated Server（App ID `2394010`）版本號，僅於 build ID 更新時才下載與重新發布，目前最新 build 為 `25247047`（`2026-09-15`，289 隻帕魯、257 組特殊配種）。
- **關鍵檔案與結構**：
  - 透過 GitHub Pages 發布版本化端點：[`https://awy64.github.io/palworld-atlas-data/v1/latest.json`](https://awy64.github.io/palworld-atlas-data/v1/latest.json)。
  - [`published/v1/builds/25247047/breeding.json`](https://github.com/Awy64/palworld-atlas-data/blob/main/published/v1/builds/25247047/breeding.json)：包含 `sameSpeciesProducesSelf` 與 257 筆 `uniquePairs`。
  - [`published/v1/builds/25247047/pals/`](https://github.com/Awy64/palworld-atlas-data/tree/main/published/v1/builds/25247047/pals)：每隻帕魯獨立 JSON，含 `id`、`paldexNumber`、`elements`、`breedingRank`、`food`、`workSuitability`、`stats`。
- **不足之處**：
  - 僅英文，未輸出 `CombiDuplicatePriority`、性別比、夥伴技能、掉落物與圖片。
  - **最大價值**：其開源的 C# 萃取器 [`src/PalworldAtlas.Extractor`](https://github.com/Awy64/palworld-atlas-data/tree/main/src) 與 GitHub Actions 工作流證明了**無需購買遊戲即可全自動從官方 Linux Dedicated Server 解析 `DT_PalMonsterParameter` 與 `DT_PalCombiUnique`**，且目前 Linux 伺服器建置不需外部 `.usmap` 檔即可讀出資料表欄位，是極佳的自主解包架構範本。

### 3.4 `oMaN-Rod/palworld-save-pal`（PalStudio）— 最完整多語系解包資料（GPL-3.0）

- **專案連結**：[https://github.com/oMaN-Rod/palworld-save-pal](https://github.com/oMaN-Rod/palworld-save-pal)
- **更新與活躍度**：320 Stars，最後推送 `2026-11-08`，持續維護至 `v1.0.5`。
- **資料亮點**：
  - [`data/json/pals.json`](https://github.com/oMaN-Rod/palworld-save-pal/blob/main/data/json/pals.json)（810 筆，含一般帕魯、Boss、塔主、NPC）：包含 `pal_deck_index`、`element_types`、`male_probability`、`combi_rank`、`food_amount`、`work_suitability`、`icon` 對應檔名等。
  - [`data/json/l10n/zh-Hant/`](https://github.com/oMaN-Rod/palworld-save-pal/tree/main/data/json/l10n/zh-Hant)：目前公開 GitHub 專案中最齊全的繁體中文官方本地化 JSON，涵蓋 `pals.json`（含譯名與圖鑑敘述）、`elements.json`、`work_suitability.json`、`items.json`、`active_skills.json`、`passive_skills.json`。
  - 另有 `data/json/breeding.json`（含 `ignore_combi` 旗標）與 `data/json/breeding_meta.json`。
- **授權警示**：該專案為 **GPL-3.0**。若 `Pal-Breeding-Tool` 採 MIT 或其他非 GPL 授權，**不應直接複製並重新散布其專案產物**；較安全做法是僅作欄位交叉驗證，或透過自主解包從遊戲本體提取官方 `zh-Hant` 本地化字串。

### 3.5 `palworld.wiki.gg`（MediaWiki + Cargo API）— 唯一可查詢掉落物與完整欄位的公開 API

- **網站與 API**：[https://palworld.wiki.gg/](https://palworld.wiki.gg/) / [`https://palworld.wiki.gg/api.php`](https://palworld.wiki.gg/api.php)
- **實測結果**：
  - 運行 MediaWiki `1.43.6`，且**已開啟 Cargo 擴充功能公開查詢**（[`action=cargotables`](https://palworld.wiki.gg/api.php?action=cargotables&format=json) 實測回傳 32 張資料表）。
  - 關鍵資料表：
    - `Pal`（實測 302 筆）：`palName`, `paldeckNumber`, `palSize`, `partnerSkill`, `palGear`, `hungerRate`, `isNocturnal`, `sellPrice`, `internalName`
    - `PalBreeding`：`palName`, `breedingRank`, `maleProbability`, `isUniqueCombo`, `combiDuplicatePriority`, `palEgg`
    - 其他關聯表：`PalElement`、`PalWorkSuitability`、`PalPartnerSkill`、`DropDefeat`、`DropInteract`、`PalStat`。
  - 範例查詢：
    ```text
    https://palworld.wiki.gg/api.php?action=cargoquery&tables=Pal,PalBreeding&join_on=Pal.palName=PalBreeding.palName&fields=Pal.palName,Pal.paldeckNumber,Pal.internalName,PalBreeding.breedingRank,PalBreeding.combiDuplicatePriority,PalBreeding.maleProbability&limit=500&format=json
    ```
- **授權與限制**：
  - 採用 **CC BY-SA 4.0**（[siteinfo rightsinfo](https://palworld.wiki.gg/api.php?action=query&meta=siteinfo&siprop=rightsinfo&format=json)），使用資料時需標註來源並遵守相同方式分享。
  - **僅有英文站**（實測 `palworld.wiki.gg/zh/api.php` 無效），不含繁體中文。
  - 屬於社群 Wiki 資料庫，應於**建置期（Build-time）快取為靜態檔案**，切勿在前端每次載入時直接呼叫 Wiki API，以免觸發頻率限制或受站台維護影響。

### 3.6 `paldb.cc`（帕魯編年史 Wiki）— 繁中資料最齊全，但無公開 API

- **網站連結**：[https://paldb.cc/tw/](https://paldb.cc/tw/)（實測回傳 HTTP 200，標示最新 `v1.0.5`）
- **優點**：由解包資料自動生成，完整支援台灣繁體中文（`/tw/`），涵蓋帕魯屬性、工作適性、掉落物、夥伴技能倍數與配種計算機，且 [`robots.txt`](https://paldb.cc/robots.txt) 允許爬蟲存取（`Allow: /`）。
- **缺點與風險**：
  - **未提供公開 JSON API**，資料嵌於前端 HTML/JS 中，若以爬蟲解析將高度脆弱（改版即可能失效）。
  - 未提供明確的資料再散布授權，**不適合作為主力自動化資料源**，但非常適合作為**繁中譯名校正與配種計算結果的交叉驗算基準（Golden Reference）**。

---

## 4. 配種計算機制與實作建議（`CombiRank` 公式驗證）

根據 [`tylercamp/palcalc`](https://github.com/tylercamp/palcalc) 對 Palworld `v1.0.5.102999` 遊戲執行檔的逆向工程分析（[`PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md) 與 [`PalCalc.GenDB/PalBreedingCalculator.cs`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs)），遊戲決定子代物種的完整流程如下：

### 4.1 遊戲核心配種演算法（`v1.0.5` 驗證版）

1. **特殊固定組合檢查（優先度最高，`DT_PalCombiUnique`）**：
   - 遊戲依資料表順序檢查雙親是否符合特殊組合。
   - **重要細節**：部分特殊組合**包含親代性別條件**（`Parent1Gender` / `Parent2Gender`，例如特定公母搭配才會產出指定變體）；比對成功即直接採用該特殊子代並跳過後續公式。
2. **同種繁殖檢查**：
   - 若雙親為相同物種（且未觸發更優先之特殊規則），一般情況下子代即為同物種。
   - *註*：部分特殊外觀變體（如花冠葉泥泥）在無突變或道具調整下，雙親同為變體仍可能產出普通型態，需以 `DT_PalCombiUnique` 與實測規則為準。
3. **標準 `CombiRank` 均值公式**：
   - 取得雙親於 `DT_PalMonsterParameter` 中的 `CombiRank`（配種力，數值**越低**通常越稀有／強大），計算目標配種力（取平均後**無條件進位**，對整數而言等同向下取整 `(A + B + 1) / 2`）：
     $$\text{TargetRank} = \left\lfloor \frac{\text{CombiRank}_A + \text{CombiRank}_B + 1}{2} \right\rfloor = \left\lceil \frac{\text{CombiRank}_A + \text{CombiRank}_B}{2} \right\rceil$$
   - *v1.0 新增機制提醒*：若使用 v1.0 新增的特殊蛋糕／道具調整配種力，會在進位後加上該道具的 rank 偏移值（`item rank adjustment`）。
4. **候選池過濾（Exclusion）**：
   - 僅能由特殊組合產出的帕魯（即出現在 `DT_PalCombiUnique` 的子代，包含傳說帕魯、多數亞種與聯動帕魯）、Boss、不可配種（`CombiRank <= 0` 或 `IgnoreCombi`）物種，**會被排除於一般公式候選池外**。
5. **最近距離與平手決勝規則（Tie-breaking）**：
   - 從合格候選池中，依序按以下鍵值排序並取第一名：
     1. **距離最近**：$\left|\text{CombiRank}_{\text{candidate}} - \text{TargetRank}\right|$ 最小者（升冪）。
     2. **同分平手序**：`CombiDuplicatePriority` **較高者優先**（降冪，見 [`PalBreedingCalculator.cs` L49](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs) 與 [`PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)）。
     3. **最終平手**：依 `DT_PalMonsterParameter` 表格出現順序（非亞種優先）。

### 4.2 對應程式碼邏輯（TypeScript / JavaScript 概念範例）

```ts
function calculateOffspring(parentA: GenderedPal, parentB: GenderedPal, pals: Pal[], uniqueCombos: UniqueCombo[]): Pal {
  // 1. 優先比對特殊固定組合（含性別條件）
  const special = uniqueCombos.find((c) => matchesCombo(parentA, parentB, c));
  if (special) return findPalById(pals, special.childId);

  // 2. 同種繁殖
  if (parentA.internalName === parentB.internalName) return parentA.pal;

  // 3. 標準公式：floor((A + B + 1) / 2)
  const targetRank = Math.floor((parentA.pal.combiRank + parentB.pal.combiRank + 1) / 2);

  // 4. 從一般可配種池中找最接近者，平手比 CombiDuplicatePriority（大者勝），再比資料表順序
  const eligible = pals.filter((p) => p.isStandardBreedable);
  eligible.sort((a, b) => {
    const distDiff = Math.abs(a.combiRank - targetRank) - Math.abs(b.combiRank - targetRank);
    if (distDiff !== 0) return distDiff;
    const priDiff = b.combiDuplicatePriority - a.combiDuplicatePriority;
    if (priDiff !== 0) return priDiff;
    return a.internalIndex - b.internalIndex;
  });
  return eligible[0];
}
```

### 4.3 評估結論：應廢除靜態 `breed_dict.json`，改由程式即時計算

- **體積與維護成本**：300 隻帕魯的兩兩組合高達 ~45,000 組（如 `PalCalc.Model/breeding.json` 達 **8.94 MB**）；若改採即時計算，僅需 ~300 筆帕魯 JSON（< 150 KB）+ ~257 筆特殊組合 JSON（< 40 KB），體積縮小超過 **40 倍**。
- **反查與多代路徑搜尋**：將 300 隻帕魯載入記憶體後，前端或後端僅需不到 10 毫秒即可動態建立完整的雙向圖（`child -> (parentA, parentB)[]`），支援任意多代配種路徑搜尋與屬性／工作適應性篩選，完全不必依賴預先寫死的 `breed_dict.json`。
- **驗算方式**：可在單元測試中拿 [`PalCalc.Model/breeding.json`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.Model/breeding.json) 作為黃金測試集（Golden Test），自動驗證自寫公式與遊戲實測結果 100% 一致。

---

## 5. 帕魯圖片／頭像素材評估

| 素材來源 | 格式與數量 | 離線打包可行性 | 穩定性與授權／防盜連風險 |
| :--- | :--- | :--- | :--- |
| **[`tylercamp/palcalc`](https://github.com/tylercamp/palcalc/tree/main/PalCalc.UI/Resources/Pals)** | PNG，實測 **300 張**（涵蓋至 `v1.0.5`） | ✅ **高**：可於建置期批次下載並轉為 WebP 隨站台打包 | 專案本身為 MIT，但遊戲頭像美術著作權仍屬 Pocketpair Inc.（一般非營利粉絲工具屬合理社群使用範疇）。 |
| **`cdn.paldb.cc`**（如 `https://cdn.paldb.cc/image/Pal/Texture/PalIcon/Normal/T_SheepBall_icon_normal.webp`） | WebP，最完整 | ⚠️ 技術上可抓，但不建議直接熱連結（Hotlink） | 實測 `HEAD` 帶外部 `Referer` 回傳 HTTP 200（目前無防盜連），但直接外連會消耗他人 CDN 頻寬且隨時可能被封鎖。 |
| **[`palworld.wiki.gg`](https://palworld.wiki.gg/)** | PNG / WebP（透過 MediaWiki `action=query&prop=imageinfo` 取得） | ✅ 可於建置期下載快取 | 站台採 CC BY-SA 4.0（遊戲截圖/素材仍標註版權歸 Pocketpair），不可直接高頻率熱連結。 |
| **自主解包（`CUE4Parse-Conversion` / `FModel`）** | 直接從 `Pal/Content/Pal/Texture/PalIcon/Normal/` 匯出 PNG/WebP | ✅ **最高控制權** | 完全不依賴任何第三方網站或 CDN，版本更新當天即可產出最新頭像。 |

**建議做法**：於專案建置流程（或更新腳本）中，將頭像從 `tylercamp/palcalc`（或自主解包）拉取並批次壓縮為統一尺寸的 `.webp` 存放於本專案靜態資產（如 `public/img/pals/<InternalName>.webp`），**切勿在正式環境熱連結第三方 CDN**。檔名一律改以遊戲 `InternalName`（如 `SheepBall.webp`、`Baphomet_Dark.webp`）命名，徹底解決舊版 `real_id.csv` 中 `10B`、`11B` 編號更動導致圖檔錯位的問題。

---

## 6. 自主解包工具鏈（長期保底方案）

當未來 Palworld 推出大型改版、第三方資料集尚未跟進，或需要 100% 權威的官方繁體中文（`zh-Hant`）字串（含掉落物、夥伴技能說明）時，可直接從官方遊戲檔解包：

1. **資料來源取得（免費、免購買遊戲）**：
   - 使用 SteamCMD 匿名下載 **Palworld Dedicated Server（Steam App ID `2394010`）**：
     ```bash
     steamcmd +force_install_dir ./palworld-server +login anonymous +app_update 2394010 validate +quit
     ```
   - 參考實證：[`Awy64/palworld-atlas-data`](https://github.com/Awy64/palworld-atlas-data/blob/main/README.md) 已於 GitHub Actions Linux Runner 長期穩定運行此流程，並指出目前的 Linux 伺服器建置可不依賴外部 `.usmap` 檔即解析核心 DataTable。
2. **Unreal Engine 5.1 資料表路徑**：
   - 帕魯主參數表（含 `CombiRank`、`CombiDuplicatePriority`、`ZukanIndex`、`ZukanIndexSuffix`、屬性、工作適性、食量、性別比）：`Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter.uasset`
   - 特殊配種組合表：`Pal/Content/Pal/DataTable/Character/DT_PalCombiUnique.uasset`
   - 帕魯頭像貼圖：`Pal/Content/Pal/Texture/PalIcon/Normal/T_<InternalName>_icon_normal.uasset`（需完整客戶端 `.pak`）
   - 官方繁體中文字串：遊戲 `Localization/Game/zh-Hant/`（`.locres`）
3. **推薦解析工具**：
   - **程式化／CI 自動化**：[**CUE4Parse**](https://github.com/FabianFG/CUE4Parse)（C#，如 [`PalCalc.GenDB`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalCalc.GenDB.csproj) 使用 `CUE4Parse` `1.2.2.202607` 與 `CUE4Parse-Conversion`；`Awy64/palworld-atlas-data` 亦採 C# Extractor）。
   - **人工檢視與手動匯出**：[**FModel**](https://fmodel.app/)（UE 版本選 `GAME_UE5_1`，若解析 Windows 客戶端則搭配對應版本的 `.usmap` 映射檔；詳見 [Palworld Modding Wiki](https://pwmodding.wiki/)）。

---

## 7. 建議採用的架構策略（Pal-Breeding-Tool 現代化重構）

建議將資料層設計為 **「建置期快照 ETL 管線（Build-time Snapshot Pipeline）+ 執行期公式即時計算」**，而非在前端執行期直接依賴任何外部 API：

```mermaid
flowchart LR
    S1["tylercamp/palcalc (MIT)<br/>CombiRank, CombiDuplicatePriority,<br/>zh-Hant 名稱, 性別比, 300 PNG"] --> ETL["建置期資料同步腳本<br/>(scripts/sync-data)"]
    S2["補齊來源<br/>palworld.wiki.gg Cargo API (CC BY-SA 4.0)<br/>或 palsphere-data (非商業)"] --> ETL
    S3["保底來源<br/>SteamCMD 2394010 + CUE4Parse"] -.->|大改版自主解包| ETL
    ETL --> OUT1["pals.json<br/>(~300 筆, 以 InternalName 為主鍵)"]
    ETL --> OUT2["unique-combos.json<br/>(~257 筆, 含親代性別條件)"]
    ETL --> OUT3["public/img/pals/*.webp<br/>(離線壓縮頭像)"]
    OUT1 --> CALC["前端即時配種計算引擎<br/>+ 單元測試比對 PalCalc breeding.json"]
    OUT2 --> CALC
```

### 具體落地步驟建議

1. **統一主鍵為遊戲內部 ID（`InternalName`）**：
   - 捨棄舊版以顯示編號（`10B`、`11B`）作主鍵的做法，全面改用 `InternalName`（如 `SheepBall`、`Baphomet_Dark`）作為關聯鍵，將 `paldexNumber`（`10`）與 `paldexSuffix`（`"B"`）純粹作為顯示與排序屬性。
2. **首階段資料組合（最快上線，零解包門檻）**：
   - **主來源**：抓取 [`tylercamp/palcalc`](https://github.com/tylercamp/palcalc) 的 `PalCalc.Model/db.json` 與 `PalCalc.UI/Resources/Pals/*.png`，取得最新 `v1.0.5` 的 `CombiRank`、`CombiDuplicatePriority`、`zh-Hant` / `en` 名稱、性別比、工作適應性、食量與 300 張頭像。
   - **補齊來源**：
     - 若本專案維持**非營利開源**：直接合併 [`palsphere/palsphere-data`](https://github.com/palsphere/palsphere-data) 的 `species.json`（補齊屬性、`zukanIndexSuffix`、夥伴技能）與 `breeding-unique.json`（257 筆特殊組合），並依授權於頁尾署名連結至 PalSphere；掉落物欄位則由 [`palworld.wiki.gg` Cargo API](https://palworld.wiki.gg/api.php) 補齊（並依 CC BY-SA 4.0 署名）。
     - 若欲避免非商業授權限制：改由 [`palworld.wiki.gg` Cargo API](https://palworld.wiki.gg/api.php) 補齊屬性、夥伴技能與掉落物，並以 [`Awy64/palworld-atlas-data`](https://github.com/Awy64/palworld-atlas-data)（MIT）補齊 257 筆特殊組合。
3. **自動化驗證與版本更新流程**：
   - 撰寫 `scripts/sync-palworld-data` 腳本，從上游拉取並合併為專案內部的 `pals.json`、`unique-combos.json` 與 WebP 頭像，提交至 Git（確保線上服務 100% 離線可用、無外部 API 單點故障）。
   - 建立自動化驗證測試：以自寫的配種公式對所有 `(ParentA, ParentB)` 進行計算，與 `PalCalc.Model/breeding.json` 全量比對，確保每次資料更新後零誤差。
4. **中長期演進（選配）**：
   - 若未來上游社群停更或需完整繁體中文的夥伴技能／掉落物說明，可參考 `Awy64/palworld-atlas-data` 與 `PalCalc.GenDB` 建立自己的 GitHub Actions（SteamCMD `2394010` + `CUE4Parse`）直接從官方伺服器包產出資料快照。

---

## 8. 參考來源清單

1. PalCalc GitHub 專案（`db.json`、`breeding.json`、`PalCalc.GenDB`、`PalCalc.UI/Resources/Pals`）：[https://github.com/tylercamp/palcalc](https://github.com/tylercamp/palcalc)
2. PalCalc 配種機制逆向工程文件（驗證至 `v1.0.5.102999`）：[https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)
3. PalCalc 配種計算器實作原始碼（`PalBreedingCalculator.cs`）：[https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs)
4. PalSphere 公開資料集（`v1.0.5`、`species.json`、`breeding-unique.json`、`LICENSE.md`）：[https://github.com/palsphere/palsphere-data](https://github.com/palsphere/palsphere-data)
5. Palworld Atlas Data（MIT、Steam Dedicated Server `2394010` 自動化萃取管線）：[https://github.com/Awy64/palworld-atlas-data](https://github.com/Awy64/palworld-atlas-data)
6. PalStudio / Palworld Save Pal（GPL-3.0、`data/json/l10n/zh-Hant/`）：[https://github.com/oMaN-Rod/palworld-save-pal](https://github.com/oMaN-Rod/palworld-save-pal)
7. Palworld Official Wiki（MediaWiki 1.43.6 + Cargo API，CC BY-SA 4.0）：[https://palworld.wiki.gg/api.php](https://palworld.wiki.gg/api.php)
8. PalDB 帕魯編年史 Wiki（繁體中文參考站）：[https://paldb.cc/tw/](https://paldb.cc/tw/)
9. CUE4Parse（Unreal Engine 資產解析函式庫）：[https://github.com/FabianFG/CUE4Parse](https://github.com/FabianFG/CUE4Parse)
10. 已停更舊專案（反面教材／勿引用）：[`mlg404/palworld-paldex-api`](https://github.com/mlg404/palworld-paldex-api)、[`xpao24/palworld-api`](https://github.com/xpao24/palworld-api)、[`PalworldDataTools/PalworldDataExtractor`](https://github.com/PalworldDataTools/PalworldDataExtractor)
