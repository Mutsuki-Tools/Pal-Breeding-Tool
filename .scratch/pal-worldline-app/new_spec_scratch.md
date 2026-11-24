# 帕魯配種世界線 v1 設計藍圖（草稿第 3 版，供重寫 spec 與工單用）

> **文件定位**：這不是正式 spec，也不是工單，所以不套 `to-spec`／`to-tickets` 的格式。本文把整個系統由上而下拆成子系統，寫清楚每個子系統的職責、介面、底層邏輯與不變量，作為重寫 `spec.md` 與工單的唯一依據。正式 spec 與工單會從這裡摘錄，並依格式規範改寫（例如移除檔案路徑）。
>
> **閱讀順序**：§0 決策摘要 → §1 系統脈絡 → §2 倉庫結構 → §3 子系統總覽 → §4–§9 各子系統細節 → §10 跨子系統流程 → §11 測試策略 → §12 工單拆分 → §13 介面用語表 → §14 待決事項 → 附錄 A 審查紀錄。
>
> **術語**：依 `GLOSSARY.md`。§13 是本藍圖新收錄或改名的介面用語，已同步寫入 `GLOSSARY.md` 第三節。軟體設計用語（模組、介面、接縫、轉接器、深度）依 `codebase-design` 技能定義。程式模組一律以英文識別名稱稱呼（例如 `ExpansionPlanner`），不另取中文名。
>
> **第 2 版變更**：吸收三份審查（架構與深模組、對照資料與原始碼的邏輯查核、UI／UX 與用語）共 74 項問題與 43 個疑點，修正內容與理由見附錄 A。
>
> **第 3 版變更**：寫入使用者對 Q1–Q11 的定案（§0.1b 的 D11–D16），包括性別配對與累計成本模型重寫、v1 移除主動技能。異動摘要見附錄 B。

---

## §0 決策摘要

### 0.1 本輪使用者定案（2026-11-24）

| 編號 | 決策 | 對系統的影響 |
| --- | --- | --- |
| D1 | 黃金基準匯出格式補上親代性別欄位，併入 01a 處理 | 黃金檔格式改為 `parentA genderA parentB genderB child`（§4.4） |
| D2 | 統一介面用語並全部收錄進 `GLOSSARY.md`；主導覽頁 6 個入口的正式名稱確定 | §13 用語表；`AGENTS.md` 自創用語條款已同步調整 |
| D3 | 自動儲存範圍：功能 1／2／3 的查詢紀錄以外，所有資料（含我的帕魯終端與前置設定頁的數值）一律自動儲存；只有「套用紀錄設定」時前置設定改為手動儲存 | §6.5 寫入矩陣、§9.6 前置設定狀態機 |
| D4／D5／D7 | **取消時間成本**：不再設定孵化時間、孵化器數，也不使用產蛋秒數；路線好壞改以世代數衡量 | 刪除整套流水線時間模型；成本改為世代數加期望蛋糕數（§5.6） |
| D6 | 中間代個體不可升級：剛孵化就投入下一次配種 | v1 不計算主動技能（D12），D6 目前不影響任何計算；保留為日後納入主動技能時的前提 |
| D8 | 拆包一律維護 `tools/` 原始碼並遵循拆包規格，由 CLI 輸出到 `data/`；新應用程式全部放 `app/`；舊檔移到 `old_app/` 並保留相對路徑 | §2；搬移已完成 |
| D9 | 移除無法量測的驗收條件 | 刪除「解品質顯著優於單代隨機骰」與「≥ 50 FPS」（§11.5） |
| D10 | 重新評估工單規模、原型做兩次、求解器被卡在後面三個問題 | §12 新的工單拆分 |

### 0.1b 第二輪使用者定案（2026-11-24，回覆 Q1–Q11）

| 編號 | 決策 | 對系統的影響 |
| --- | --- | --- |
| D11 | **性別配對與累計成本**（Q8 延伸）：雙親中只有一方的性別被固定時，另一方才強制指定為相反性別；否則要考慮「先配出一方、再依其性別配出相反性別的另一方」的機率與期望值。期望蛋糕數一律只算「從起始親代累計到配出該個體」的總和，不再拆分到單一步驟。配種步驟卡改為只顯示該步驟固定不變的資訊 | §5.6 成本模型重寫；§5.7 族譜契約；§5.8、§5.9 配對規則；§9.8.2、§9.9.3 步驟卡與浮動框 |
| D12 | **v1 全面移除主動技能相關功能**（Q5）：遺傳素質、篩選、培育目標、規劃器、圖鑑都不含主動技能 | §5.4、§5.5.4、§5.9、§6.3、§8.6、§9 多處刪除；`active-skills.json` 仍由拆包 CLI 產出，但 app 不讀取 |
| D13 | 路線預設排序改為**期望蛋糕數優先**（Q2） | §5.6.6 |
| D14 | 功能 3 的目標物種與培育目標屬於前置設定、自動儲存（Q6）；功能 1–3 當次的查詢參數一併存入手動儲存的查詢紀錄 | §6.5、§6.6、§9.6 |
| D15 | 功能 2、3 都不再有「帕魯手術台解鎖」勾選，只保留「是否啟用帕魯性轉藥」（Q11） | §5.9 介面、§8.6 `BudgetPanel`、§9.6 |
| D16 | 最小客戶區改為 1280×640（Q10） | §7.7、§11.2 |
| D17 | 功能 2 也改為**在世代上限內挑期望蛋糕數最少的路線**（Q12）；同成本時取世代數較少者 | §5.8 步驟 5 與保證、§9.8.2 全覽分列 |
| D18 | 配種步驟卡第 1 行改為 `[蛋糕縮圖] [帕魯蛋縮圖] {蛋大小}`：縮圖用 9 種屬性蛋與突變帕魯蛋共 10 張道具圖示，大小以文字標示（Q13） | §4.2、§5.7、§9.8.2 |
| D19 | **奧滄鯨排除、外觀變體葉泥泥併入原種**（Q14）：使用者實機確認奧滄鯨（`KingWhale`）放不進配種牧場，也無法孵化取得，因此功能 1–3 完全不能選用它（不能當起始親代、目標或中間代，路線中不會出現）。拆包資料的 `isBreedable` 仍為 `true`，排除依據暫以專案維護的排除清單表示，待反組譯研究找到遊戲的實際判定再改為資料驅動。外觀變體葉泥泥（`PlantSlime_Flower`；官方名稱與原種同為「葉泥泥」，`overrideNameTextId = PAL_NAME_PlantSlime`）在功能 1–3 中一律視為原種葉泥泥（`PlantSlime`）。同種配種因此沒有任何例外 | §4.3、§5.1、§5.2、§5.8、§9 物種選單 |
| D20 | **資料管線重新盤點**（Q15、Q16）：暫緩 Q15，改為先研究如何拆包 Steam 版遊戲本體與 Windows 版專用伺服器、能否反組譯取得機制與公式的實際實作，再依結果改進或重構拆包工具。研究結論出來前，§4 不再修改 | §4 全節；Q15 延後 |
| D21 | **圖示與遊戲素材的取得與聲明**（Q16）：不再依 MIT、CC 等授權白名單挑選第三方圖示，改為自行從 Steam 版遊戲本體拆包取得所需素材，隨發行包散布；應用程式的版權聲明註明遊戲圖示、名稱與機制公式等著作權屬於開發商 Pocketpair。取代 ADR-0001 的圖示授權段落（新 ADR 待研究後撰寫） | §0.2、§1.2、§4.2、§9 狀態列授權聲明 |
| — | 照暫定值定案：Q1（第 6 個入口為「鎖定世界線收束」）、Q3（黃金基準在工單 02）、Q4（統一稱「查詢紀錄」）、Q7（頭目只有「不限／必須為頭目」）；Q9（不餵技能果實）因 D12 已無適用對象 | — |

### 0.2 沿用的既有決策

- ADR-0001：官方 Dedicated Server 拆包是遊戲數值的唯一權威來源；展示圖示可用 `CC-BY-SA-4.0` 並附署名。**圖示授權段落已由 D21 取代；資料來源本身待 D20 研究後重新決定。**
- ADR-0002：Tauri v2（Rust）＋ React + TypeScript。
- ADR-0003：每位玩家一個 SQLite 單檔，防抖批次寫入，可整檔 JSON 匯入／匯出；查詢紀錄手動儲存。
- ADR-0004：綠色可攜，執行檔同層 `data/` 與 `save/`。
- v1 範圍：配種、5 種蛋糕、突然變異、只對起始親代使用的帕魯性轉藥。不含主動技能（D12）、被動植入體手術與金幣預算。

### 0.3 本藍圖新提出、待使用者確認的設計

第一輪 Q1–Q11 已定案（0.1b）；第二輪新提出的問題列於 §14.1（Q12 起），每題都有暫定值；暫定值的規則都集中在單一模組，改動只影響一處。

---

## §1 系統脈絡

### 1.1 參與者

| 參與者 | 目的 |
| --- | --- |
| 玩家 | 管理自己持有的帕魯，查詢配種機率，規劃開圖鑑與培育目標的路線 |
| 專案維護者 | 遊戲改版時重跑拆包、驗證、打包發行 |
| 實作代理 | 依工單在新工作階段以 `implement` 實作 |

### 1.2 外部系統

| 外部系統 | 用途 | 介接位置 |
| --- | --- | --- |
| Palworld Dedicated Server（SteamCMD 匿名下載） | 遊戲數值、配種規則、三語文字 | 拆包 CLI |
| `palworld.wiki.gg` MediaWiki API | 道具、屬性、工作適應性圖示（`CC-BY-SA-4.0`） | 拆包 CLI 圖示管線 |
| `tylercamp/palcalc`（MIT） | 帕魯頭像來源之一、44,851 列配種黃金基準、突變算式研究 | 拆包 CLI；突變測試向量 |
| Windows WebView2 Runtime | 前端執行環境 | 桌面殼層 |

### 1.3 單向資料流

```
Dedicated Server ─┐
wiki.gg / palcalc ┼─► tools/PalworldExtractor (sync) ─► data/palworld/*  ─┬─► app 開發模式直接讀取
                  │                                   └► data/fixtures/* ─┘   （只給測試）
                  └─────────────────────────────────────► app 打包腳本：複製 data/palworld → <exe>/data
玩家操作 ─► app 前端 ─IPC─► Rust 後端 ─► <exe>/save/*.palworldline
```

不變量：
- `app/` 永遠只**讀** `data/`；`data/palworld/` 只能由拆包 CLI 產生。
- `data/fixtures/` 中，黃金基準由拆包 CLI 產生；突變測試向量依 palcalc 研究**獨立**整理後提交，不由 CLI 產生，避免「同一份實作自己驗自己」（§4.3）。
- 發行包只帶 `data/palworld/`。
- `app/` 不依賴 `old_app/` 與 `tools/` 的任何檔案。

---

## §2 倉庫目錄結構（目標狀態）

```
/
├─ tools/PalworldExtractor/        拆包 CLI（.NET 9），維持既有拆包規格
├─ data/
│  ├─ palworld/                    官方靜態資料庫（發行時整包複製）
│  │  ├─ manifest.json, pals.json, breeding.json, passives.json,
│  │  │  active-skills.json（v1 app 不讀取，D12）, items.json, partner-skills.json, progression.json
│  │  ├─ l10n/{zh-Hant,en,ja}.json
│  │  └─ assets/{pals,items,elements,work,ui}/
│  └─ fixtures/                    測試專用、不發行
│     ├─ golden-breeding-44851.tsv.gz
│     └─ mutation-vectors.json
├─ app/                            新一代桌面應用程式（自成一個 Cargo workspace ＋ npm 專案）
│  ├─ package.json, vite.config.ts, tsconfig.json
│  ├─ src/                         React + TypeScript 前端
│  │  └─ generated/                由 Rust 型別產生的 TS 型別（ts-rs，CI 檢查無差異）
│  ├─ src-tauri/                   Tauri 主程式：只有一行轉接的 IPC 指令、視窗、協定註冊
│  ├─ crates/
│  │  ├─ pal-data/                 官方資料載入與查詢
│  │  ├─ pal-breeding/             配種規則核心與兩個規劃器
│  │  ├─ pal-save/                 玩家存檔（SaveLibrary）
│  │  └─ pal-app/                  應用服務（AppService）：IPC 背後的全部編排邏輯
│  ├─ tests/                       前端整合測試與共用 fixture
│  └─ scripts/                     打包腳本
├─ old_app/                        舊版 Python／Pygame 工具（已搬移）
├─ docs/{adr,research,agents}/
├─ .scratch/                       spec 與工單
├─ GLOSSARY.md, AGENTS.md, CLAUDE.md, README.md
```

說明：
- 黃金基準放 `data/fixtures/`：它由拆包 CLI 產出，依 D8 應輸出到 `data/`；放在 `palworld/` 之外，打包時就不會被複製。Rust 測試透過共用的測試輔助函式定位 `data/`（預設為倉庫相對路徑，可用環境變數 `PAL_DATA_DIR` 覆寫）。
- 開發模式（`cfg!(debug_assertions)`，可用環境變數覆寫）的玩家存檔放 `.cache/dev-save/`（已被 `.gitignore` 排除），沿用 ADR-0004。

---

## §3 子系統總覽

### 3.1 分層

```
┌──────────────────────────────────────────────────────────────────────┐
│ S6 前端（app/src）                                                     │
│   殼層與導覽 │ 靜態資料層 │ 存檔用戶端 │ 共用元件 │ 六個入口頁面           │
└───────────────▲──────────────────────────────────────────────────────┘
                │ 後端埠 Backend（TS 介面；型別由 Rust 產生）
                │   轉接器：Tauri（正式）／記憶體（測試與原型）
┌───────────────┴──────────────────────────────────────────────────────┐
│ S2 桌面殼層（app/src-tauri）：IPC 一行轉接、視窗、WebView2、協定註冊     │
└───────────────▲──────────────────────────────────────────────────────┘
┌───────────────┴──────────────────────────────────────────────────────┐
│ S5 應用服務 pal-app：AppService（編排、驗證、背景工作、路徑消毒）        │
│   注入埠：EventSink（Tauri 發送器／錄製器）、Clock                     │
└──────▲───────────────────▲───────────────────────▲───────────────────┘
┌──────┴──────┐   ┌────────┴─────────┐   ┌─────────┴────────┐
│ S3 pal-data │◄──│ S4 pal-breeding   │   │ S7 pal-save       │
│ 官方資料模型 │   │ 單步規則＋兩規劃器 │   │ SaveLibrary       │
└──────▲──────┘   └──────────────────┘   └──────────────────┘
       │ 讀取 JSON
┌──────┴──────────────────────────────┐
│ S1 資料管線 tools/PalworldExtractor  │（獨立程式，透過 data/ 契約解耦）
└─────────────────────────────────────┘
```

### 3.2 子系統一覽

| 代號 | 子系統 | 所在 | 一句話職責 | 依賴 |
| --- | --- | --- | --- | --- |
| S1 | 資料管線 | `tools/` | 把官方資料轉成 `data/` 下的靜態契約 | 外部系統 |
| S2 | 桌面殼層 | `app/src-tauri` | 把 Tauri 事件與指令一行轉接給 `AppService`；視窗、WebView2 檢查、協定註冊 | Tauri、S5 |
| S3 | 官方資料模型 | `app/crates/pal-data` | 載入並索引官方 JSON，提供型別化查詢 | `data/palworld` |
| S4 | 配種規則核心 | `app/crates/pal-breeding` | 單步配種分布、達標率、期望蛋糕數、`ExpansionPlanner`、`ConvergenceSolver` | S3 |
| S5 | 應用服務 | `app/crates/pal-app` | IPC 背後全部編排：語意驗證、未知 ID 處理、背景工作、進度節流、關窗流程、路徑消毒 | S3、S4、S7 |
| S6 | 前端 | `app/src` | 全部畫面與互動 | S2（經 `Backend` 埠） |
| S7 | 玩家存檔 | `app/crates/pal-save` | 存檔目錄與至多一個開啟中的工作階段、自動儲存、復原／重做、查詢紀錄、JSON 匯入匯出 | SQLite |

### 3.3 深模組清單（主要接縫）

| 深模組 | 介面摘要 | 藏在背後的行為 | 依賴類別 |
| --- | --- | --- | --- |
| `GameData`（S3） | `load(dir)` 加唯讀查詢 | JSON 結構、跨表索引、ID 驗證、版本檢查 | 本地可替代（真實 `data/`） |
| `BreedingStep`（S4） | `simulate`、`goal_probability` | 物種求解、突變分布、被動 DP、潛力、頭目、分性別達標率、單步期望蛋糕數 | 純計算 |
| `CostModel`（S4） | `step_rounds`、`pair_cost`、`cumulative`（§5.6） | 性別需求、性別配對策略（固定／先後配對）、累計期望蛋糕數與各蛋糕用量、性轉藥計數 | 純計算 |
| `ExpansionPlanner`（S4） | `plan(data, input, cancel)` | 分世代可達性、性別需求、突變補遺、性轉藥衝突修復、無法配種分組 | 純計算 |
| `ConvergenceSolver`（S4） | `solve(data, input, cancel, progress)` | 快篩、起始親代壓縮、逐代帕累托搜尋、DAG 合併、Top-N 多樣性 | 純計算 |
| `SaveLibrary`（S7） | 目錄操作＋開啟中工作階段的全部操作 | 檔名規則、版本檢查、SQLite 結構、防抖批次交易、復原堆疊、遷移、JSON 往返 | 本地可替代（暫存目錄） |
| `AppService`（S5） | 一個方法對應一個 IPC 指令 | 編排 S3／S4／S7、語意驗證、`JobManager`、進度節流、關窗流程、`paldata` 路徑消毒 | 埠：`EventSink`（Tauri 發送器／錄製器）、`Clock`（系統時鐘／假時鐘） |
| `Backend`（S6） | TS 介面，對應全部 IPC 指令、事件與 `loadStaticData()` | — | 轉接器：Tauri、記憶體 |
| `palboxWorkspace`（S6） | 純 reducer `(state, event) → { state, effects }` | 3-Block 視口、選取域、手勢、拖放規劃、框選命中、自動捲動、排序預覽 | 純計算 |
| `PedigreeCanvas`（S6） | `<PedigreeCanvas graph slots labelResolver/>` | 分層佈局、正交避障走線、平移縮放、聚焦 | 純前端 |
| `SpeciesFilter`／`IndividualFilter`（S6） | 條件物件 → 判斷函式 | AND／OR 規則、應用技術書判定、標籤失效忽略 | 純計算 |

接縫判斷：
- `EventSink` 與 `Clock` 各有兩個真實轉接器，`Backend` 也有兩個（Tauri、記憶體），符合「兩個轉接器才是真接縫」。
- `pal-breeding` 內部另有 `SpeciesGraph`（子代表、突變支持集合、正向最少世代、反向距離），每份 `GameData` 建一次後共用。它是內部接縫，不對外公開。
- 跨語言契約型別（指令、增量、結果、族譜、無解原因）只在 Rust 定義一次，由 `ts-rs` 產生 TS 型別，避免散彈式修改。
- 記憶體轉接器保持**薄**：只存快照，並回放預先錄製的情境；不重寫復原與防抖語意。情境 fixture 由 `pal-app` 的測試以錄製器輸出 JSON，前端以它做契約測試。

---

## §4 S1 資料管線（`tools/PalworldExtractor`）

> **凍結中（D20）**：本節描述的是現行伺服器拆包工具。拆包遊戲本體與反組譯的研究完成前不再修改；研究後依結果整節重寫。其中依授權白名單挑選第三方圖示的內容已由 D21 取代。

### 4.1 原則（沿用拆包規格，不重新設計）

- 遵循 `.scratch/palworld-server-extractor/spec.md` 與其工單 05：單一跨平台 `sync` 指令、可插拔資產來源、`AssetLicensePolicy` 授權白名單、雙層驗證閘門（結構與跨表檢查；配種黃金交叉驗證）、通過全部閘門才原子發布、離線 Fixture 測試、既有 77 項測試保持通過。
- 本輪只做「新增」與「修正」，不改既有輸出欄位的語意；新增欄位時把 `manifest.json` 的 `schemaVersion` 次版號加 1，`pal-data` 必須相容。
- **D4 的影響**：原 01b 要求寫入的「配種牧場產蛋 300 秒」與「孵化時間基準 1.0 小時」兩個常數**取消**。既有的 `hatchingSpeedDivisionRate` 欄位保留不動。

### 4.2 圖示資產管線（原 01a）

1. **先做行為不變的重構（prefactor）**：把「帕魯頭像專用」的同步、轉檔、驗證、原子發布流程通用化成多類資產管線，每一類資產只需宣告「鍵集合、來源提供者、輸出格式、尺寸上限、輸出目錄」。這一步完成時輸出完全不變，77 項測試全綠。
2. **授權白名單拆成兩份**：展示圖示與本地化文字。只有圖示白名單加入 `CC-BY-SA-4.0`，且必須記錄來源網址、作者標示、授權連結與「已縮放並轉為 WebP」的修改聲明。NC 與 GPL 一律拒絕。
3. **4 類新資產**，輸出到 `data/palworld/assets/<類別>/<鍵>.<副檔名>`，每類只能有一種副檔名：

| 類別 | 鍵集合 | 格式與上限 | 來源 |
| --- | --- | --- | --- |
| `items` | 449 項道具對應的 181 個不重複 `iconName`（含 `Money`；`Cloth2` 與 `Cloth` 共用圖示，要去重） | WebP，最長邊 128 px，Git LFS | wiki.gg `imageinfo` API，以英文顯示名稱查詢並跟隨重導向 |
| `elements` | 9 個屬性內部鍵（與 `pals.json.elements` 的值一致） | 單一格式（WebP 或 SVG，工單內定案） | wiki.gg 或自繪 MIT SVG |
| `work` | 12 個工作適應性內部鍵（與 `pals.json.workSuitability` 的鍵一致） | 同上 | 同上 |
| `ui` | 明確鍵表：`breeding_farm`、`alpha`、`lucky`、`nocturnal`、`gender_male`、`gender_female`、`mutation` | 設施用 WebP；符號用 SVG（純文字，不進 LFS） | wiki.gg；缺的 `lucky`、`nocturnal`、`mutation` 自繪 MIT SVG |

（取消時間成本後，原鍵表中的 `egg_incubator` 已無介面使用，移除；D15 取消帕魯手術台勾選後，`pal_surgery_table` 也移除。帕魯性轉藥取 `items` 類別的圖示。帕魯蛋縮圖（D18）：9 種屬性蛋與突變帕魯蛋共 10 張道具圖示，鍵為 `iconName`（例如 `PalEgg_Fire_01`、`PalEgg_MutationPal`）；這 10 張是否已涵蓋在 `items` 類別、圖片來源與授權，依研究報告 `palworld-mech-farm-eggs.md` 定案。蛋大小取自 `pals[].egg.size`，以文字顯示。）

4. 所有新資產的覆蓋率、來源、授權、尺寸、雜湊寫入 `manifest.json`，納入原子發布與回滾，並由第一層驗證閘門檢查。

### 4.3 資料修正（原 01b，扣除時間常數）

1. **突變物種分布**：
   - `breeding.json.mutation` 只放**參數**（既有的 `rankCoefficient`、`rankDiffPenalty`、`randomCoefficient` 等）與 `algorithmId`（例如 `palcalc-v1.0.5`），**不**在 JSON 裡發明算式語言。算法本身由 C#（拆包工具推算 `breeding_mutation` 可達集合）與 Rust（`pal-breeding`）各自實作。
   - 依 palcalc `evidence.md`（v1.0.5.102999）整理至少 5 組「親代對 → 候選物種與機率」測試向量，手算或取自 palcalc 輸出，提交為 `data/fixtures/mutation-vectors.json`。C# 與 Rust 兩邊都必須通過，作為獨立的真相來源。
   - `algorithmId` 不認得時，`pal-data` 載入失敗（`IncompatibleSchema`），避免默默算錯。
2. **取得管道修正**（`PalAcquisitionExtractor.cs`）：
   - 特殊配種組合只要任一親代等於子代，就不算「可由配種取得」。這會修掉貝菈諾娃（`NightLady`）與 6 隻 `Yakushima*` 的錯誤 `breeding_unique`。
   - 花冠葉泥泥（`PlantSlime_Flower`）在一般與突變池都被原種遮蔽（兩者 `combiRank`、`combiDuplicatePriority` 相同，`internalIndex` 130 > 129），移除 `breeding_standard`、`breeding_mutation`。
   - `breeding_mutation` 只標在突變實際可達的物種上。
   - 修正後「可由突變取得的物種清單」與「無法配種取得的物種清單」以**清單快照**提交，由人類核對一次後鎖定為測試期望值（原工單估計 143 種、25／33 隻，以實際算出並核對者為準）。
3. **騎乘修補**：奧滄鯨（`KingWhale`）補上飛行騎乘（`mountType`、`canRide`、`tags`），並檢查其他 `tags` 為空的帕魯。
4. **描述佔位符解析**：納管 `DT_PartnerSkillAppendText`，三語夥伴技能描述的佔位符全部解析，並保留 0★–4★ 五階數值陣列；被動技能 `{EffectValue1..4}` 直接從未壓縮的原始槽位讀值，正確區分取絕對值與保留負號的情況。驗證閘門要求三語零殘留 `{...}`。

### 4.4 黃金基準匯出（D1：併入 01a）

- 輸出路徑：`data/fixtures/golden-breeding-44851.tsv.gz`（實測 gzip -9 約 244 KB，上限 500 KB）。
- 格式：UTF-8、LF，第一列為表頭：

```
parentA	genderA	parentB	genderB	child
```

  - `gender*` 取值 `any`、`male`、`female`。只有性別限定的特殊配種組合（目前只有闇巫貓 × 焰巫狐 2 列）會出現 `male`／`female`。
  - `any` 列一律 `parentA ≤ parentB`（依內部 ID 字典序）；性別限定列照資料的親代方向。
  - 資料列依 `(parentA, parentB, genderA, genderB)` 排序，確保 diff 穩定。
- 列數 44,851（44,850 組無序配對，加上性別限定組合多出的 1 列），與 palcalc 黃金基準一致。
- 黃金基準不進入發行包，也不提交未壓縮的 9 MB JSON。

### 4.5 給 app 的資料契約摘要（`pal-data` 依賴的欄位）

| 用途 | 來源欄位 |
| --- | --- |
| 物種求解 | `pals[].combiRank`、`combiDuplicatePriority`、`internalIndex`、`isBreedable`、`isStandardBreedable`、`ignoreCombi`；`breeding.uniqueCombos[]`（含 `parentGenderA/B`；同種雙親列是「同種得同種」的真正來源，不得去除）；`breeding.rules.sameSpeciesProducesSelf`（研究 R3：遊戲沒有這條獨立規則，工單 03 修正或移除，見 D19）；`breeding.cakes[].combiRankBonus`（目前全為 0） |
| 突變 | `breeding.mutation.*`（參數與 `algorithmId`）、`breeding.cakes[].mutationRateBonusPercent` |
| 被動 | `passives[].rank`、`lotteryWeight`、`canRandomRoll`、`isMutationExclusive`、`isRareExclusive`、`isWorldTreeExclusive`、`isLegendOrRaidExclusive`；`breeding.rules.passiveInheritWeights`、`passiveRandomAddWeights` |
| 潛力值與蛋糕 | `breeding.rules.talentInheritWeights`；`breeding.cakes[].talentBonusMin/Max`、`breedCount`、`passiveInheritCountOverride`；`breeding.mutation.minTalent` |
| 帕魯蛋縮圖 | `pals[].egg`、`items[].iconName` |
| 性別與頭目 | `pals[].maleProbability`（介於 0.1–0.9，沒有 0 或 1）；`breeding.rules.bossPalRate`；`breeding.mutation.guaranteesAlpha`（拆包工具以常數寫入，見 §14.3 風險） |
| 版本 | `manifest.schemaVersion`、`buildId`、`gameVersion` |

前端另外直接讀取 `pals.json`、`partner-skills.json`、`items.json`、`progression.json`、`l10n/*.json` 與 `assets/`，供圖鑑與篩選器使用（§8.3）。v1 的 Rust 與前端都不讀取 `active-skills.json`（D12）；`pal-data` 載入時也不要求它存在，日後納入主動技能時再加入契約。

---

## §5 S3／S4 規則核心（`pal-data`、`pal-breeding`）

### 5.1 `pal-data`：官方資料模型

**職責**：把 `data/palworld/` 載入成型別化、已建立索引、不可變的 `GameData`，讓其他 Rust 模組完全不碰 JSON。

**介面**：

```rust
pub fn load(data_dir: &Path) -> Result<GameData, DataError>;

pub enum DataError {
    Missing { file: String },
    Corrupt { file: String, detail: String },
    IncompatibleSchema { found: String, supported: String },  // 含不認得的 algorithmId
}

impl GameData {
    pub fn manifest(&self) -> &Manifest;
    pub fn species(&self, id: &SpeciesId) -> Option<&Species>;
    pub fn species_ids(&self) -> impl Iterator<Item = &SpeciesId>; // 依 internalIndex
    pub fn passive(&self, id: &PassiveId) -> Option<&Passive>;
    pub fn random_passive_pool(&self) -> &RandomPool;     // 85 項與權重
    pub fn cake(&self, id: CakeId) -> &Cake;
    pub fn breeding_rules(&self) -> &BreedingRules;
}
```

**不變量**：
- 載入成功時，所有跨表參照都已驗證；`Option` 只用於外部傳入的 ID（例如玩家存檔中的未知物種）。
- `schemaVersion` 主版號不同 → `IncompatibleSchema`；次版號較新 → 可載入並忽略未知欄位。
- `GameData` 不可變，以 `Arc<GameData>` 共用。

**測試**：用真實 `data/palworld/` 檢查筆數（299 物種、250 組特殊配種組合、85 項隨機被動且總權重 7360）；暫存目錄製造缺檔、損毀 JSON、未知 `algorithmId`，檢查錯誤種類。

### 5.2 一般配種的子代物種

規則順序以 `tools/.../Breeding/BreedingSolver.cs` 為規格參照（第 84–131 行），黃金基準 100% 鎖定：

1. **特殊配種組合**：親代對不分順序比對；若組合有性別限定則必須符合。
2. **同種雙親**：遊戲**沒有**獨立的「同種得同種」規則（研究 R3，證據 A／D）。同種結果由第 1 條的同種特殊配種組合與第 3 條的繁殖力公式自然導出。R3 找到的 2 個例外依 D19 都不會出現：奧滄鯨不能參與配種；外觀變體葉泥泥一律視為原種葉泥泥。因此在可選用的物種中，同種雙親必定得到同種。
   - 進入規則核心前先套用 D19：排除清單中的物種不進入任何候選；外觀變體葉泥泥先換成原種。
   - 黃金基準保留 PalCalc 原檔；與 R3 結論不同的 2 列（都涉及上述物種）列入「已知差異清單」並跳過比對。
3. **標準配種池**：候選為 `isStandardBreedable && !ignoreCombi` 且非特殊配種專屬子代（184 隻）。目標值 `floor((combiRank_A + combiRank_B + 1) / 2) + cake.combiRankBonus`（`BreedingSolver.cs:107`；目前 `combiRankBonus` 全為 0），取 `combiRank` 距離最近者。
4. **決勝**：`combiDuplicatePriority` 降序，再依 `internalIndex` 升序。

**介面**：`fn normal_child(&GameData, a: (&SpeciesId, Gender), b: (&SpeciesId, Gender)) -> SpeciesId`；交換 `a`、`b` 結果相同。

**測試**：讀取黃金基準，`any` 列在兩種性別排列下都成立，指定性別的列只在該排列下成立，吻合率 100.0000%。

### 5.3 突然變異

- **觸發機率** `r = baseRate + cake.mutationRateBonusPercent / 100`：一般 0.01，豪華蔬菜蛋糕（`Cake04`）0.03。
- **觸發條件**：任何一對可配種的異性親代都可能觸發，包含同種雙親與 `ignoreCombi` 物種當親代；`ignoreCombi` 只把物種排除在**子代候選池**外。
- **子代物種分布** `P(S | mut)`：依 `algorithmId` 指定的算法，跳過特殊配種組合，候選池允許特殊配種專屬子代；以 `mutation-vectors.json` 鎖定。
- **保底屬性**：必為頭目帕魯；階級 2★（`initialRank = 3`，1-based，僅供顯示）；三項潛力各自均勻分布於 `[90, 100]`，不繼承親代、不套用蛋糕加成；被動依 5.5.1 的突變規則。（主動技能相關的突變規則不在 v1 範圍，D12。）
- **機率守恆**：一般分支乘 `(1 − r)`，突變分支乘 `r`，總和為 1（測試容差 `1e-12`）。

### 5.4 單步配種：`BreedingStep` 模組

**職責**：給定一對親代、一種蛋糕與一個培育目標，算出子代分布、分性別的達標率與單步期望蛋糕數。功能 1 直接呼叫；兩個規劃器呼叫精簡路徑。

**輸入**：

```rust
pub struct ParentProfile {
    pub species: SpeciesId,
    pub gender: Gender,
    pub passives: PassiveProfile,
    pub potentials: [u8; 3],          // 生命值／攻擊／防禦的實際值；規劃器以保守值代入（5.9.4）
}

pub struct PassiveProfile {
    pub known: Vec<PassiveId>,        // 已知 ID
    pub opaque_junk: u8,              // 身分未知的非目標被動（求解器的抽象非目標被動、存檔中的未知 ID）
}                                     // known.len() + opaque_junk ≤ 4

pub struct StepGoal {
    pub gender: Option<Gender>,       // 只影響 p_hit；p_male／p_female 永遠兩者都算
    pub passives: Vec<PassiveId>,     // 0–4
    pub passive_mode: PassiveMode,    // Exact（僅含指定被動）| Allow（允許其他被動）
    pub min_potentials: [Option<u8>; 3],
    pub require_alpha: bool,          // false = 不限
}

pub enum Branch { Normal, Mutation(MutationTarget) }
pub enum MutationTarget { Any, Specific(SpeciesId) }

pub struct StepInput { pub a: ParentProfile, pub b: ParentProfile, pub cake: CakeId, pub goal: StepGoal, pub branch: Branch }
```

**保守佔位規則**（審查實測：非目標被動越多機率越低，且「不在隨機池」的非目標被動最差）：
- `opaque_junk` 一律視為「不在隨機池 R」的非目標被動。因此用它表示未知資訊時，算出的機率不會高估。
- 玩家存檔中的未知被動 ID **不得刪除**，而是轉成上述佔位（審查實測：直接刪除一個未知被動，會讓機率從 0.406 高估成 0.606）。

**輸出**：

```rust
pub struct StepOutcome {
    pub normal_species: SpeciesId,
    pub mutation_rate: f64,
    pub mutation_species: Vec<(SpeciesId, f64)>,    // P(S|mut)，依機率降序
    pub gender: GenderDistribution,
    pub passives: PassiveDistribution,              // 各被動取得率、格數分布、前 K 名組合
    pub potentials: [Pmf; 3],
    pub alpha_rate: f64,
    pub goal: GoalEvaluation,
}

pub struct GoalEvaluation {
    pub p_male: f64,                              // 單顆蛋「達成性別以外的全部條件且為雄性」的機率
    pub p_female: f64,                            // 同上，雌性
    pub p_hit: Option<f64>,                       // 依 goal.gender 取 p_male、p_female 或兩者之和；0 → None（「無法達成」）
    pub expected_cakes: Option<f64>,              // 只看這一步的期望蛋糕數（功能 1 的雙親都已持有，等於累計值）
    pub expected_mutated_eggs: Option<f64>,       // 只有突變分支：需孵化的突變帕魯蛋數
}
```

**其他函式**：
- `goal_probability(&GameData, &StepInput) -> (f64, f64)`：只算 `(p_male, p_female)`。測試以它與 `simulate().goal` 相等確保一致。規劃器只呼叫這個精簡路徑。

**組合公式**（各項素質獨立抽取；物種只影響性別比例）。以 `P(g|S)` 表示物種 `S` 的子代為性別 `g` 的機率，`p_g` 為 `p_male` 或 `p_female`：

- 一般分支：`p_g = (1 − r) · [normal_species 符合] · P(g|子代物種) · P(被動) · P(潛力) · P(頭目)`
- 突變分支、指定物種 `S*`：`p_g = r · P(S*|mut) · P(g|S*) · P_mut(被動) · P_mut(潛力) · 1`
- 突變分支、任意物種：`p_g = r · P_mut(被動) · P_mut(潛力) · Σ_i P(S_i|mut) · P(g|S_i)`
- 功能 1 關閉「顯示突然變異分支」時只是隱藏突變區；一般分支的達標率仍乘 `(1 − r)`，因為突變仍會發生。

### 5.5 各項素質的遺傳規則

#### 5.5.1 被動技能

記號：`U` = 雙親被動去重後的集合，`n_U = |U|`；`R` = 隨機池（`canRandomRoll` 的 85 項，權重 100 或 5）；`T` = 目標被動集合；`Mut5` = `isMutationExclusive` 的 5 項（都不在 `R`）；`High12` = `R` 中 `lotteryWeight == 5` 的 12 項（審查已驗證，等於研究文件所說「`AddPal && rank > 3`」的 12 項）。繼承與新增的機率權重讀自 `passiveInheritWeights`、`passiveRandomAddWeights`（目前都是 `[4,3,2,1]`），不寫死。

**一般配種（非 `Cake05`）**：
1. 繼承數：`n_U = 0` 時為 0；否則依 `passiveInheritWeights` 抽 `k ∈ {1,2,3,4}`（40／30／20／10%），取 `min(k, n_U)`，從 `U` 均勻無放回抽出。
2. 隨機新增：依 `passiveRandomAddWeights` 抽 `a ∈ {0,1,2,3}`，取 `min(a, 4 − 已有格數)`；每次從 `R` 扣掉子代已有的被動後，依 `lotteryWeight` 加權抽 1 個；剩餘池為空就停止。
3. 遊戲「隨機新增偶爾跳過」的小錯誤經研究 R1 證實（證據 B）：只在子代已持有的被動含彩虹被動時才會落空，上限一般配種 1.63%、特製蛋糕 3.87%，且抽中機率依隨機池順序偏移。是否重現延後到 D20 研究後決定（需要隨機池順序等資料）；在那之前不重現，相對實機略為高估。
4. 配種不會自動附上物種天生被動。

**特製蛋糕 `Cake05`（非突變）**：從 `U` 均勻抽 `min(4, n_U)` 個；若不足 4 格，**不經新增數骰子**，直接從 `R` 加權無放回補滿到 4 格。格位順序假設為「繼承的格（隨機順序）在前、補上的格（依抽出順序）在後」（見 §14.3 風險）。

**突變（非 `Cake05`）**：
1. 從 `Mut5` 等權抽 1 項 `m`；從 `High12` 等權抽 1 項 `h`。
2. 從 `U \ {m, h}` 均勻無放回抽 `min(2, |U \ {m, h}|)` 個（不經繼承數骰子）。
3. 未滿 4 格就從 `R` 加權無放回補滿（不經新增數骰子）。子代恆為 4 格。

**突變＋`Cake05`**：先依 `Cake05` 規則產生有序 4 格 `[s0, s1, s2, s3]`；從 `High12 \ {s0..s3}` 等權抽 `h`；從 `Mut5 \ {s0..s3, h}` 等權抽 `m`；輸出 `[m, h, s0, s1]`。這條路徑的計算必須追蹤「哪兩個被動排在最前面」，因此另寫一個依順序展開的計算，不能沿用無序狀態。

**精確計算方式**（不用蒙地卡羅）：只關心「拿到哪些目標被動、帶了幾個非目標被動」。把 `U` 拆成目標與非目標被動，非目標被動再分三類（不在 `R`、在 `R` 權重 100、在 `R` 權重 5），以多變量超幾何分布計算繼承階段；隨機新增階段的狀態為 `(已取得的目標子集, 非目標被動數, 剩餘池中權重 100 的非目標被動數, 權重 5 的非目標被動數)`，逐次轉移。`opaque_junk` 歸入「不在 `R`」。

**達標判定**：`Allow` 要求 `T ⊆ 子代被動`；`Exact` 要求 `子代被動 == T`。突變子代恆為 4 格，而且一定含 1 項 `Mut5` 與 1 項 `High12`，所以 `Exact` 模式下突變分支只有在 `|T| = 4` 且 `T` 恰含 1 項 `Mut5`、1 項 `High12` 時才可能達標（功能 1 介面需提示）。

#### 5.5.2 潛力值

- 依 `talentInheritWeights = [3,2,1]` 與組內等機率，6 種「繼承哪幾項」的機率：`{生命值}` 3/18、`{攻擊}` 3/18、`{防禦}` 3/18、`{生命值,攻擊}` 2/18、`{生命值,防禦}` 2/18、`{生命值,攻擊,防禦}` 5/18。
- 被繼承的項目以 1/2 機率取自任一親代；未繼承的項目均勻分布於 `0..=100`。
- 蘑菇蛋糕、豪華蔬菜蛋糕：三項各自再加 `1..=5`（均勻，上限 100），只套用在一般分支。
- 突變分支：三項各自均勻分布於 `90..=100`。
- 達標率：對 6 種組合加權，組內三項獨立相乘。單項 PMF 供功能 1 顯示。

#### 5.5.3 性別與頭目帕魯

- `P(雄性)` = 子代物種的 `maleProbability`。
- 頭目帕魯：一般分支 5%，突變分支 100%。培育目標只有「不限」與「必須為頭目」兩種（Q7）。

#### 5.5.4 主動技能（v1 不納入，D12）

v1 的遺傳素質、培育目標、篩選、規劃器與圖鑑都不含主動技能。理由：配種時遺傳池取自親代的「已裝備」還是「已習得」技能，邏輯位於編譯後的伺服器執行檔中，無法從拆包資料查證；執行檔的反射名稱只證明遊戲分開記錄 `EquipWaza` 與 `MasteredWaza`，並有卸下已裝備技能的伺服器指令（`RemoveEquipWaza_ToServer`）。日後納入時需要先確認：遺傳池來源、能否三格全空、中間代個體（D6）的技能範圍。

v1 的計算因此**完全不考慮主動技能**：特製蛋糕（`Cake05`）只計入它對被動技能的效果；突變分支也不計入遊戲對主動技能的額外處理。

### 5.6 成本模型（D4／D5／D7／D11）

成本模型集中在 `pal-breeding` 的 `CostModel` 模組，兩個規劃器與功能 1 共用，不各算一次。

#### 5.6.1 單步期望蛋糕數

每放一個蛋糕，配種牧場產一輪蛋，一輪 `b` 顆（`breedCount`：蔬菜蛋糕 2 顆，其餘 1 顆）。某一步的單顆蛋分性別達標率為 `p_M`（`p_male`）、`p_F`（`p_female`），`p_M + p_F ≤ 1`：

- 一輪至少一顆達標的機率 `q(p) = 1 − (1 − p)^b`；`b = 2` 時用 `p(2 − p)` 計算。期望蛋糕數 `C(p) = 1 / q(p)`。
- 依這一步要等到的性別（**步驟需求**）：

| 步驟需求 | 期望蛋糕數 |
| --- | --- |
| 雄 | `C(p_M)` |
| 雌 | `C(p_F)` |
| 任一 | `C(p_M + p_F)` |
| 各需一隻 | `C(p_M) + C(p_F) − C(p_M + p_F)`（審查以精確馬可夫鏈驗算 `b = 1`、`b = 2` 都吻合；例：`b = 2`、`p_M = 0.3`、`p_F = 0.2` 兩邊都是 3.4052287582） |

- 突變分支需孵化的突變帕魯蛋數 = `r / p_hit`（突變帕魯蛋肉眼可辨，只孵化它們）。

#### 5.6.2 「任一」的性別結果分布

步驟需求為「任一」時，在第一個出現達標蛋的那一輪停下。設 `q₀ = 1 − p_M − p_F`，該輪拿到的性別：

- 只有雄：`((q₀ + p_M)^b − q₀^b) / (1 − q₀^b)`
- 只有雌：`((q₀ + p_F)^b − q₀^b) / (1 − q₀^b)`
- 雄雌都有（只在 `b = 2` 時可能）：`1 − 只有雄 − 只有雌`

`b = 1` 時化簡為 `p_M / (p_M + p_F)` 與 `p_F / (p_M + p_F)`。

#### 5.6.3 性別需求與配對策略

**節點的性別需求**（`GenderNeed`，顯示在族譜節點上）：

| 需求 | 顯示 | 何時出現 |
| --- | --- | --- |
| `Male`／`Female` | `♂`／`♀` | 配對策略指定了確定性別 |
| `Any` | `♂/♀（任一）` | 目標節點；或「先後配對」中先配出的一方 |
| `Both` | `♂＋♀（各需一隻）` | 同一個節點同時要提供雄與雌（同物種雙親的自交、或合併後的雙性別節點） |
| `OppositeOf(X)` | `與「{X 的名稱}」相反` | 「先後配對」中後配出的一方 |

**性別固定的親代**：只能取得單一性別的親代。包括：
- 起始親代：功能 2 中參與分頁只持有該物種的單一性別；功能 3 中每一隻起始親代個體本身就是固定性別。可以用帕魯性轉藥改變性別，但那是另一個固定性別的選項（成本加 1 瓶），不是「任一」。
- 特殊配種組合有性別限定時（目前只有闇巫貓 × 焰巫狐），兩方的性別都由組合決定。
- 資料中沒有只會生出單一性別的物種（`maleProbability` 介於 0.1–0.9），所以配出的節點本身永遠不是性別固定。

**配對策略**：一步配種的雙親 `X`、`Y` 是兩個不同節點時，有以下四種策略。`ExpansionPlanner` 取成本最低者，比較 `(期望蛋糕數, 帕魯性轉藥數, 蛋糕（Cake）以外 4 種蛋糕的用量合計)`、不比世代數（同 §5.8 步驟 1），完全平手依下列順序取第一個；`ConvergenceSolver` 則把每個可用策略都當成一個親代組合候選，交給帕累托剪枝（§5.9.3、§5.9.4）。

1. **固定指派 `X♂＋Y♀`**：成本 = `累計(X, 雄) + 累計(Y, 雌)`。
2. **固定指派 `X♀＋Y♂`**：成本 = `累計(X, 雌) + 累計(Y, 雄)`。
3. **先配 `X`、再配 `Y`**（`X` 標 `Any`，`Y` 標 `OppositeOf(X)`）：
   - 前提：`X` 是配出的節點；`Y` 是配出的節點，或是兩種性別都有持有的起始親代（功能 2）。任一方性別固定時不可用，此時只剩固定指派，也就是「另一方強制指定為相反性別」。
   - 成本 = `累計(X, 任一) + 前置(Y) + 只有雄(X) · 輪數(Y, 雌) + 只有雌(X) · 輪數(Y, 雄) + 雄雌都有(X) · min(輪數(Y, 雄), 輪數(Y, 雌))`。
   - `前置(Y)` 是配出 `Y` 的雙親所需的累計成本（不含 `Y` 自己那一步）；`輪數(Y, g)` 是 `Y` 那一步依 §5.6.1 等到性別 `g` 的期望蛋糕數。`Y` 是起始親代時兩者都是 0。
   - 已以蒙地卡羅模擬驗算（40 萬次，`b = 1`、`b = 2` 共 4 組參數，誤差都在 0.3% 以內）。
4. **先配 `Y`、再配 `X`**：與 3 對稱。

`X`、`Y` 的先後依物種 `internalIndex`（同物種依 `NodeId`）決定，確保確定性。

策略 3、4 不模擬「先配出的一方性別不理想時，乾脆繼續配它」這類臨場改變；因此算出的期望值不低於玩家實際能做到的最佳值（保守）。

#### 5.6.4 累計期望蛋糕數

族譜中每個節點的**累計期望蛋糕數** = 該節點的祖先子圖（含它自己那一步）中，每個不重複步驟的期望蛋糕數總和；起始親代為 0。

- 依期望值的線性性質，總和可以逐步驟相加，不需要把共用節點的成本分攤給下游。
- 步驟需求確定時，該步的期望蛋糕數依 §5.6.1；步驟需求為 `OppositeOf(X)` 時，取 §5.6.3 策略 3 中依 `X` 的性別結果加權的值。
- 各類蛋糕用量用同樣方式累計：每一步的期望蛋糕數計入該步所用的蛋糕種類。
- 帕魯性轉藥數：祖先子圖中性轉的起始親代去重計數（功能 3 依 UUID；功能 2 依「物種＋性轉方向」）。
- 路線的期望蛋糕數 = 目標節點的累計期望蛋糕數。

**合併相同節點**（族譜由樹變成 DAG）：只合併兩種情況，其餘一律不合併、成本分開計算（保守）：
- 物種、性別需求、條件、子樹、蛋糕完全相同的節點 → 合併成一個，步驟只算一次。
- 只有性別需求分別為 `Male`、`Female`，其餘完全相同 → 合併成 `Both`，改用「各需一隻」的公式。

#### 5.6.5 路線成本

| 維度 | 定義 |
| --- | --- |
| 期望蛋糕數 | 目標節點的累計期望蛋糕數（§5.6.4） |
| 世代數 | 族譜中最深的配種代數。起始親代為第 0 代，子代 `gen = max(gen(父), gen(母)) + 1` |
| 各類蛋糕用量 | 目標節點的各類蛋糕累計用量（期望值） |
| 帕魯性轉藥數 | 依 §5.6.4 去重計數（整數） |
| 突變步驟數 | 族譜中突變步驟的數量（供耗材徽章顯示） |

#### 5.6.6 路線排序（D13）

- 預設：**期望蛋糕數 → 世代數 → 帕魯性轉藥數 → 蛋糕（`Cake`）以外 4 種蛋糕的用量合計 → `route_id`**。
- 路線結果頁另提供「期望蛋糕數優先／世代數優先」切換；切到世代數優先時前兩個維度對調。只重新排列已回傳的路線。
- 這個排序**只用在比較完整路線**。規劃器內部比較「同一個世代上限內的兩種取得方式」時，不比世代數（§5.8 步驟 3）。

#### 5.6.7 預算檢查

- 只檢查 `Limited(n)`（`n ≥ 1`）的素材；`Unlimited` 不檢查；`Disabled` 與 `Limited(0)` 都視為不可用。
- 蛋糕用量是期望值，以 `ceil(用量 − 1e-9) ≤ n` 判定。
- 期望值不保證實際一定夠用；介面上的耗材一律寫「期望」（§14.3）。

#### 5.6.8 數值規則

- 機率為 0 的量回傳 `None`，介面顯示「無法達成」；不輸出 `Infinity` 或 `NaN`。
- 機率顯示：`< 0.01%` 顯示 `<0.01%`，其餘最多 2 位小數；完整數值放提示框。
- 期望蛋糕數：`< 10` 顯示 1 位小數；`≥ 10` 取整數加千分位；超過 999,999 顯示 `>999,999`。耗材徽章寫成 `期望 ×2.4`，提示框附「預算檢查以無條件進位計」。

### 5.7 族譜契約 `PedigreeGraph`（S4 輸出、S6 消費）

純語意、不含 2D 座標；由 `ts-rs` 產生 TS 型別。

```rust
pub struct PedigreeGraph {
    pub route_id: RouteId,               // 依整張 DAG 的標準序列化計算
    pub target: NodeId,
    pub nodes: Vec<PedigreeNode>,
    pub steps: Vec<BreedingStepView>,
    pub totals: RouteTotals,             // 期望蛋糕數、世代數、各蛋糕用量、性轉藥數、突變步驟數（＝目標節點的累計值）
}

pub struct PedigreeNode {
    pub id: NodeId,
    pub species: SpeciesId,
    pub generation: u8,                  // 0 = 起始親代
    pub kind: NodeKind,                  // Owned { owned: OwnedRef, reversed: bool } | Bred { step: StepId }
    pub gender: GenderNeed,              // Male | Female | Any | Both | OppositeOf(NodeId)（§5.6.3）
    pub conditions: NodeConditions,      // 要達成的被動、非目標被動上限、潛力（功能 3）
    pub is_relay: bool,                  // 功能 2：中繼帕魯
    pub mutation: MutationMark,          // None | ThisStep | Upstream
    pub cumulative: CumulativeCost,      // 累計期望蛋糕數、各蛋糕累計用量、累計性轉藥數（§5.6.4）；起始親代全為 0
}

pub enum OwnedRef {
    Individual { pal_id: Uuid },                          // 功能 3
    SpeciesStock { male: u16, female: u16 },              // 功能 2（以物種聚合）
}

pub struct BreedingStepView {
    pub id: StepId,
    pub parents: [NodeId; 2],
    pub child: NodeId,
    pub cake: CakeId,
    pub branch: StepBranch,              // Normal | Mutation
    pub egg: EggVisual,                  // { icon: 10 種之一（9 屬性蛋或突變帕魯蛋）, size: Normal | Large | Huge }（D18）
    pub p_male: f64,                     // 單顆蛋「達成子代節點條件且為雄性」的機率
    pub p_female: f64,                   // 同上，雌性
}
```

`BreedingStepView` 只放「這對雙親＋這種蛋糕 → 這個子代節點」本身固定不變的資訊，不隨下游的性別需求、配對策略或任何期望值改變（D11）。依性別需求而變的期望蛋糕數只出現在節點的 `cumulative`。

**ID 規則**：
- `NodeId`、`StepId`、`RouteId` = 標準序列化後以 BLAKE3 雜湊、取 128 位元的十六進位字串。標準序列化包含：物種、性別需求、條件、步驟的蛋糕與分支、親代 ID，以及序列化格式版本號。不使用 Rust 的 `DefaultHasher`（跨版本不穩定）。
- 這些 ID 會存進查詢紀錄，所以標準序列化格式一旦改變，就必須提高格式版本號；舊紀錄照樣以凍結內容顯示，不重新計算 ID。
- 功能 3 的完成標記以 `(route_id, node_id)` 為鍵。功能 2 的完成標記以**物種**為鍵（「已配出這個物種」），跨目標共用。

`OwnedRef` 引用計算當下快照中的資料；快照隨查詢紀錄一起凍結（§6.6），之後修改我的帕魯終端不影響舊紀錄。

### 5.8 `ExpansionPlanner`（功能 2：帕魯拓展世界線）

**職責**：從玩家持有的帕魯出發，替每一隻未持有物種找出世代上限內期望蛋糕數最少的路線（D17）；只考慮物種與性別，不考慮被動等素質。

**介面**：

```rust
pub struct ExpansionInput {
    pub owned_in_selected_pages: Vec<OwnedSpeciesStock>, // 參與分頁中各物種的雄／雌持有數（依物種 ID 排序）
    pub owned_anywhere: BTreeSet<SpeciesId>,             // 整個我的帕魯終端持有的物種
    pub enabled_cakes: CakeSet,                          // 勾選＝無限，未勾＝不可用
    pub reverser_enabled: bool,
    pub include_collab: bool,
    pub max_generation: u8,                              // 1..=10，預設 6
}

pub fn plan(data: &GameData, input: &ExpansionInput, cancel: &CancelToken) -> JobOutcome<ExpansionResult>;

pub struct ExpansionResult {
    pub targets: Vec<TargetPlacement>,     // 每個可達目標：世代、區域（一般區／突變區）、族譜
    pub starting_species: Vec<SpeciesId>,  // 至少出現在一條族譜中的起始親代物種
    pub unbreedable: UnbreedableGroups,    // 「無法配種取得」與「條件不足」
    pub all_owned: bool,                   // 目標集合已全部持有（慶賀畫面）
}
```

**口徑**：
- **目標集合**：`isInPaldeck` 的 288 隻；勾選「包含聯動帕魯」時改為 299 隻。「已全部持有」也依同一集合判斷。
- **未持有**：不在 `owned_anywhere` 中的目標。
- **起始親代**：只取參與分頁內的個體。未勾選聯動時，持有的聯動帕魯仍可當起始親代，只是不列為目標。
- **中繼帕魯**：路線中需要重新配種、但 `owned_anywhere` 已持有的物種（例如缺某個性別，或只放在未參與的分頁）。

**起始供給**（第 0 代，每個物種 `s`）：
- 雙性別都有持有：`(s, 雄)`、`(s, 雌)`、`(s, 任一)`、`(s, 各需一隻)` 成本都是 0；可在 §5.6.3 策略 3、4 中當「後配出的一方」（成本 0）。
- 只持有性別 `g`：`(s, g)` 成本 0，且**性別固定**；啟用帕魯性轉藥時 `(s, ¬g)` 成本「性轉藥 1」（另一個固定選項）。
- `(s, 各需一隻)`（同一物種同時當雄與雌，自交時用到）：需要雙性別都有，或同性別至少 2 隻並對其中 1 隻性轉。只持有 1 隻時不可能。

**演算法（分層動態規劃）**：

1. 狀態為 `(物種, 性別需求)`，性別需求取 `雄／雌／任一／各需一隻`。`best[h][(s, n)]` = 世代數不超過 `h` 時，取得該狀態的最佳累計成本。**比較時只看 `(期望蛋糕數, 性轉藥數, 其他 4 種蛋糕用量合計)`，不比世代數**：`h` 本身已經是世代上限；若在這裡比世代數，會為了少一代而留下貴上百倍的路線，拖累後代（審查指出的問題）。
   - 配出的 `任一` 狀態另外記住「前置成本（雙親配對的累計成本）、這一步的 `p_M`、`p_F`、`b`」，供下游做 §5.6.3 策略 3、4。
2. `h = 0`：起始供給。
3. `h ≥ 1`：先令 `best[h] = best[h−1]`，再嘗試所有無序親代物種對 `{a, b}`：
   - 子代物種 `c = normal_child(…)`；若 `c` 與雙親之一同種，跳過（對拓展無用）。依 D19，同種雙親必定得到同種，所以 `a = b` 不必嘗試。配對成本由 `CostModel` 依 §5.6.3 從 `best[h−1]` 中比較四種策略取最低（性別限定的特殊配種組合只能用組合指定的固定指派）。
   - `a = b`（自交）：配對成本 = `best[h−1][(a, 各需一隻)]`；第一輪只有上述例外會產出別的物種，第二輪的突變則所有物種都可能。
   - 一般分支：`p_M = (1 − r(cake)) · P(雄 | c)`、`p_F = (1 − r(cake)) · P(雌 | c)`（突變帕魯蛋不是目標物種，要扣掉）。
   - 子代四個狀態的成本 = 配對成本 ＋ §5.6.1 依步驟需求的期望蛋糕數。每個狀態各自在啟用的蛋糕中取最便宜者；平手依 `Cake → Cake03 → Cake04 → Cake02 → Cake05`。
4. **目標節點**的性別需求一律為 `任一`：回報 `best[h][(目標, 任一)]` 的路線。
5. **第一輪只用一般配種**（含特殊配種組合）。每個可達目標回報 `best[max_generation][(目標, 任一)]` 的路線，歸入**一般區**；目標放在該路線實際的世代數那一列（D17）。因為第 3 步只在嚴格更便宜時才覆寫 `best[h−1]` 的值，同成本時自動保留世代數較少的路線。
6. **第二輪補突變**：第一輪結束仍不可達的目標，允許路線中出現突變步驟。突變步驟以 `p_g = r(cake) · P(S | mut) · P(g | S)` 計算分性別達標率，其餘同第 3 步。親代可為同種雙親（需滿足自交條件）。第二輪找到的目標歸入**突變區**。
7. **路線重建**：從 `best` 回溯每個目標的族譜（含每一步選用的配對策略），依 §5.6.4 合併相同節點，再由 `CostModel` 算出每個節點的累計成本並產生 ID。
8. **性轉藥衝突修復（確定性）**：依目標的 `internalIndex` 順序檢查每條族譜。若同一隻「只持有 1 隻」的個體在這條族譜中同時被要求原性別與轉換後性別，就把衝突物種依 `internalIndex` 排序，逐一把該物種在這個目標上的供給限制為「只能用原性別」，對這個目標重跑一次 DP，直到沒有衝突或沒有可行路線（後者移到「條件不足」）。最壞情況的成本為「衝突物種數 × 單次 DP」；實務上衝突極少。

**保證（附條件）**：在「一般區優先」與「不得有性轉藥衝突」兩個前提下，每個目標都在世代上限內可達；期望蛋糕數是近似最少，原因有二：
- 第 3 步把兩個親代的成本直接相加，等於把族譜當成樹計算，沒有考慮不同分支共用同一個中間代個體可省下的成本（精確處理屬 NP-hard 的 Steiner 樹類問題）。
- 每個 `任一` 狀態只保留累計成本最低的一種取得方式，沒有保留「性別結果分布對下游比較有利」的其他方式。

介面顯示的是第 7 步合併後、由 `CostModel` 重算的實際累計成本。

**「當前仍無法配種出的帕魯」分組**：
- **無法配種取得**：在「雙親都不是自己」的前提下，任何一般配種與突變都不可能產出的物種。靜態結果，與玩家持有無關；期望清單以 §4.3 的清單快照鎖定（目前推算為圖鑑模式 25 隻、含聯動 33 隻）。介面附上取得管道摘要。
- **條件不足**：理論上可配出，但在目前的起始親代、啟用蛋糕與世代上限下不可達。

**複雜度**：物種約 300、性別需求 4 種、世代至多 10，每層約 4.5 萬個無序物種對，每對比較 4 種配對策略與 5 種蛋糕，總計仍在數百毫秒內；支援取消。

### 5.9 `ConvergenceSolver`（功能 3：鎖定世界線收束）

**職責**：給定一個培育目標，從參與分頁的起始親代出發，在預算與世代上限內找出至多 N 條路線。這是**非窮舉**的啟發式搜尋。

**保證**：
- 每條回報的路線都符合預算、世代上限與「同一隻個體不得同時以兩種性別使用」。
- 回報的達標率**不高於**本模型下的真實值、期望蛋糕數**不低於**真實值（保守），原因是中間代個體的狀態做了保守抽象（5.9.4）。本模型與遊戲實機的已知差異見 5.5.1 第 3 點。
- 不保證找到全域最佳路線，介面也不宣稱「最佳」。

**介面**：

```rust
pub struct ConvergenceInput {
    pub owned: Vec<OwnedPal>,          // 參與分頁的個體快照（UUID、物種、性別、PassiveProfile、潛力）
    pub target_species: SpeciesId,
    pub goal: ConvergenceGoal,         // 被動 0–4 + 模式、三項潛力下限、是否要求頭目
    pub budget: Budget,                // 5 種蛋糕＋帕魯性轉藥，各為 Limited(n) | Unlimited | Disabled（D15：不另設帕魯手術台條件）
    pub max_generation: u8,            // 1..=10，預設 6
    pub result_limit: u8,              // 1..=20，預設 10
    pub tuning: SolverTuning,          // 預設值由基準測試定案
}

pub trait ProgressSink { fn report(&mut self, p: &SolverProgress); }

pub fn solve(data: &GameData, input: &ConvergenceInput, cancel: &CancelToken,
             progress: &mut dyn ProgressSink) -> JobOutcome<Vec<PedigreeGraph>>;

pub enum JobOutcome<T> {
    Completed(T),
    Cancelled { partial: Option<T> },        // 功能 3：取消時回傳已找到的路線
    NoSolution(Vec<NoSolutionReason>),       // 結構化原因，前端轉成文字
}
```

求解器為單執行緒、確定性計算。

#### 5.9.1 靜態快篩（毫秒級、不可誤殺）

使用 `SpeciesGraph` 的**純可達性**（包含同種雙親配對、包含突變、不做性轉藥衝突修復），任一條成立就回報對應的無解原因：

1. 目標物種在世代上限內無法由起始親代配出。同種雙親配對要算進去：有些物種只能靠同種繁殖取得，功能 3 也常用目標 × 目標來疊被動。
2. 某個目標被動沒有來源：參與分頁沒有個體持有，它不在隨機池 `R` 中，也不在 `Mut5` 中（`High12` 屬於 `R`，突變也能抽到；`Mut5` 只能靠突變取得，所以豁免）。
3. 所有蛋糕都不可用。

#### 5.9.2 起始親代壓縮

- 每隻起始親代化為狀態（5.9.4）。同一狀態鍵的個體最多保留 2 隻（自交或性轉時需要兩隻），依「潛力合計高者優先，再依 UUID」挑選。
- 同一條路線中，同一隻個體可以重複使用（配種不消耗親代），但不可同時以原性別與性轉後性別出現。

#### 5.9.3 搜尋骨架

1. 第 0 代：起始親代狀態。性轉藥可用時，另外產生「性轉後」的狀態，成本加 1，並在狀態值中記下這隻個體的 UUID 已被性轉。
2. 第 `g` 代（`g = 1..max_generation`）：從第 `0..g−1` 代的狀態中挑親代對，且至少一方屬於第 `g−1` 代（避免重複）。親代的性別組合依 §5.6.3：
   - 兩個 `♂`／`♀` 狀態異性 → 固定指派。
   - 雙方都是配出的 `任一` 狀態 → 另外產生「先配 A、再配相反性別的 B」與對稱的兩個候選；每個 `任一` 狀態只用它期望蛋糕數最小的那個點。起始親代永遠是固定性別，不參與這兩種候選。
   - 每個候選的親代成本由 `CostModel` 計算。
   對每個親代候選與每種可用蛋糕：
   - 若子代物種是目標物種，先做**終點檢查**：以完整培育目標直接計算 `goal_probability`（含頭目 5%／100% 乘數），可達就形成一條候選路線並立即回報。
   - 再由結果事件產生器（5.9.5）列出值得追求的子代結果，產生第 `g` 代的新狀態。
3. **組合檢查**：兩個親代狀態的「已性轉 UUID 集合」與「已用原性別的 UUID 集合」互相衝突時，這對親代不可組合（先後配對的候選以雙方子樹的聯集檢查）。
4. 每個新狀態做帕累托支配檢查（5.9.4），被支配者捨棄。
5. 物種可達性剪枝：若某狀態的物種到目標物種的反向距離（`SpeciesGraph`）大於剩餘世代數，就不擴展。
6. 每一代內以 `(目前世代 + 反向距離, 目前期望蛋糕數)` 字典序排序，先擴展有希望者；每代有容量上限（`tuning`），超過時丟棄排序最後者。
7. 全部世代跑完或取消時結束，進入最終彙整（5.9.6）。

#### 5.9.4 狀態與帕累托剪枝

**狀態鍵**：`(物種, 性別需求, 已取得的目標被動子集 S, 非目標被動數, 三項潛力分類)`。性別需求取 `♂／♀／任一`；起始親代只有 `♂`、`♀`。

- **非目標被動數**：0–4。配出的個體若沒有限制非目標被動，保守視為 `4 − |S|` 個，而且一律視為「不在隨機池」的類別（審查實測：這是最差情況）。以 `PassiveProfile { known: S, opaque_junk }` 傳給單步模組。
- **潛力分類**：只針對有設定下限 `X` 的項目，分為「達標（≥ X）」、「臨界（X−5..X−1，記錄實際值；蘑菇／豪華蔬菜蛋糕的 +1..+5 可能讓它達標）」、「未達標（< X−5）」。起始親代依實際值分類；配出的個體只會是「達標」（該步把它列為條件）或「未達標」。傳給單步模組時，「達標」代入 `X`、「未達標」代入 0、「臨界」代入實際值，都是保守下界。
- **頭目帕魯**不進狀態鍵，只在終點乘上 5% 或 100%。

**狀態值**（不進鍵）：成本向量、已性轉 UUID 集合、已用原性別的 UUID 集合、子樹（用於重建族譜）；`任一` 狀態另記前置成本向量與這一步的 `p_M`、`p_F`、`b`、蛋糕（供先後配對使用）。

**成本向量**（越小越好）：`(世代數, 累計期望蛋糕數, 每種 Limited 蛋糕的累計用量, 帕魯性轉藥數)`；只放使用者設為 `Limited` 的素材。搜尋途中以樹狀相加估計，最終彙整時由 `CostModel` 依合併後的 DAG 重算。

**支配**：同一狀態鍵下，A 的成本向量每一維都 ≤ B 且至少一維 <，B 被支配。

**每個狀態鍵最多保留 K 個點**（預設 8），挑選方式兼顧預算的多樣性：先留期望蛋糕數最小者，再為每種 `Limited` 蛋糕各留該蛋糕用量最小者，其餘名額依期望蛋糕數補滿。這樣才不會把「把稀缺蛋糕留給最後一代」的點丟掉。

**不得中途合併蛋糕組合**：不同蛋糕組合在有限預算下互不可比，搜尋途中各自保留，只在最終彙整時挑選。

#### 5.9.5 結果事件產生器

對一對親代與一種蛋糕，列出值得等待的子代結果。每個事件是一組條件：性別需求、至少取得哪些目標被動、非目標被動上限、哪些潛力項目要達標。規則：

1. 性別需求取 `♂`、`♀`、`任一` 三種；單步模組一次算出 `p_M`、`p_F`，三者共用同一次計算。
2. 目標被動子集只考慮 `T ∩ (U ∪ R)`；突變分支另外可得 `Mut5`。
3. 非目標被動上限只取 `{0, 不限}`；「不限」依 5.9.4 保守處理。
4. 潛力條件只取「全部設定項目達標」、「不設條件」與「單一項目達標」。
5. 同一對親代與蛋糕的事件中，若 A 的條件不比 B 弱、達標率不比 B 低，B 被捨棄。
6. 達標率低於 `tuning.min_step_probability`（預設 `1e-7`）的事件捨棄。

事件的達標率由單步模組計算，所以正確性由單步模組的測試保證；產生多少事件則由基準測試調校。

#### 5.9.6 最終彙整：合併、去重、排序

1. **合併相同節點（族譜由樹變成 DAG）**：依 §5.6.4 的兩條合併規則。
2. 由 `CostModel` 依合併後的 DAG 重算每個節點的累計成本（性轉藥數依 UUID 去重），再做預算檢查。
3. **完整拓撲相同只留一條**：完整拓撲 = 物種 DAG ＋ 各步驟分支 ＋ 起始親代 UUID 與性轉狀態（不含蛋糕）。只留期望蛋糕數最低的蛋糕組合。
4. **多樣性去重**：多樣性鍵 = 物種 DAG ＋ 各步驟分支 ＋ 起始親代的物種與性轉狀態（**不含** UUID）。同鍵只留依 §5.6.6 排序最前者，避免 N 條結果都是同一棵物種樹只換了個體。
5. 依 §5.6.6 排序，取前 `result_limit` 條。

#### 5.9.7 進度與取消

- `SolverProgress { found_routes, best: Option<(f64, u8)>（期望蛋糕數, 世代數）, current_generation, explored_states }`。求解器在「找到新路線」與「每擴展 5,000 個狀態」時回報；節流（至多每 250 毫秒送一次事件）由 S5 負責，求解器不讀時鐘。
- 取消檢查放在親代配對迴圈內，每評估 1,000 對檢查一次，確保 200 毫秒內停止。

#### 5.9.8 效能門檻（可量測）

以固化基準 Fixture（約 200 隻起始親代、目標 4 項被動＋三項潛力下限、世代上限 6）在 Release 建置執行：5 秒內回報第一條路線；收到取消後 200 毫秒內結束；同一輸入兩次執行輸出完全相同。

### 5.10 規則核心的共通規則

- **確定性**：迭代一律依穩定順序（物種依 `internalIndex`、被動與技能依 ID、集合用 `BTreeSet`／排序後的 `Vec`）；單執行緒；ID 用 BLAKE3。
- **取消**：`CancelToken` 為 `Arc<AtomicBool>`；兩個規劃器都定期檢查。
- **純計算**：`pal-breeding` 不做 I/O、不讀時鐘、不依賴 Tauri 與 SQLite。
- **未知 ID**：由 S5 在組輸入時轉成保守佔位（5.4），**不刪除**；未知**物種**的個體無法參與配種，整隻排除並回報警告。
- **`SpeciesGraph`**（內部模組）：每份 `GameData` 建一次並以 `Arc` 共用；提供子代表（含性別限定組合）、突變支持集合、正向最少世代（純可達性）、到指定目標的反向距離。`ExpansionPlanner`、快篩與剪枝共用它，不各算一次。

---

## §6 S7 玩家存檔（`pal-save`）

### 6.1 `SaveLibrary`：目錄與開啟中工作階段

**職責**：管理存檔資料夾中的所有玩家存檔，並持有**至多一個**開啟中的工作階段。目錄操作與工作階段放在同一個深模組，因為「重新命名、刪除、匯出目前開啟的存檔」需要同時知道兩者（第 1 版把它們拆開，導致重新命名要先關閉、復原堆疊被清空的矛盾）。

**介面**：

```rust
impl SaveLibrary {
    pub fn new(save_dir: PathBuf) -> Self;

    // 目錄
    pub fn list(&self) -> Vec<SaveSummary>;   // 名稱、最後儲存時間、帕魯數、查詢紀錄數、狀態、是否為開啟中
    pub fn create(&mut self, name: &str) -> Result<SaveName, SaveError>;
    pub fn rename(&mut self, from: &SaveName, to: &str) -> Result<SaveName, SaveError>;
    pub fn delete(&mut self, name: &SaveName) -> Result<(), SaveError>;
    pub fn import_file(&mut self, external: &Path) -> Result<SaveName, SaveError>;
    pub fn import_json(&mut self, src: &Path) -> Result<(SaveName, Vec<ImportWarning>), SaveError>;
    pub fn export_json(&mut self, name: &SaveName, dest: &Path) -> Result<(), SaveError>;

    // 工作階段
    pub fn open(&mut self, name: &SaveName) -> Result<(), SaveError>;   // 會先關閉目前開啟的存檔
    pub fn close(&mut self) -> Result<(), SaveError>;                   // 先刷盤，再清空工作階段與復原堆疊
    pub fn session(&mut self) -> Option<&mut SaveSession>;
}

pub enum SaveStatus { Ok, Corrupt, NewerVersion { found: u32 }, NotWritable }
pub enum SaveError { NotFound, InvalidName, NameConflict, Corrupt, NewerVersion, NotWritable, OpenedElsewhere, Io(String) }
```

**目錄規則**：
- 存檔名稱 = 檔名（不含副檔名）；去頭尾空白；1–64 字；不可含 `\ / : * ? " < > |` 或以句點結尾；比較不分大小寫。
- 匯入外部檔案或 JSON 遇到同名，自動加 ` (2)`、` (3)`…。
- `list` 讀非開啟中的存檔時以唯讀方式短暫開啟；損毀、版本較新、無寫入權限的檔案只在該筆標示狀態。
- 「最後儲存時間」讀自檔內 `meta.last_saved_at`（只有真正寫入資料時才更新），不使用檔案系統的修改時間，避免開啟時寫入工作階段權杖造成失真。
- 匯入外部 `.palworldline`：唯讀驗證 `PRAGMA integrity_check`、必要資料表、`user_version` 不高於支援版本，通過才複製。
- **對開啟中的存檔**：
  - 重新命名：刷盤 → 改檔名 → 更新工作階段的路徑。工作階段與復原堆疊都保留（連線本來就不長期持有，見 6.2）。
  - 匯出 JSON：刷盤 → 從檔案讀出並匯出。工作階段保持開啟。
  - 刪除：關閉工作階段（清空復原堆疊）→ 刪檔。

### 6.2 `SaveSession`：開啟中存檔的唯一真相

**職責**：存檔開啟期間，記憶體中的模型是唯一真相；所有寫入都經過它，以防抖批次交易寫回 SQLite。

**介面**：

```rust
impl SaveSession {
    // 我的帕魯終端
    pub fn palbox_snapshot(&self) -> PalboxSnapshot;
    pub fn apply(&mut self, cmd: PalboxCommand) -> Result<PalboxDelta, CommandError>;
    pub fn undo(&mut self) -> Option<PalboxDelta>;
    pub fn redo(&mut self) -> Option<PalboxDelta>;
    pub fn owned_snapshot(&self, pages: &[PageId]) -> Vec<OwnedPalRecord>;  // 深拷貝

    // 前置設定（D3：自動儲存）
    pub fn preset(&self, feature: Feature) -> String;             // 不透明 JSON（前端擁有結構）
    pub fn set_preset(&mut self, feature: Feature, json: String);

    // 查詢紀錄（手動儲存，立即寫入，不走防抖）
    pub fn records(&mut self) -> RecordRepository<'_>;

    // 寫入控制
    pub fn flush(&mut self) -> Result<(), SaveError>;
    pub fn status(&self) -> SaveStatusInfo;                       // Clean | Pending | Writing | Error | Blocked
    pub fn tick(&mut self, now: Instant) -> Option<SaveStatusInfo>; // 由 S5 以注入的時鐘呼叫
}
```

**檔案與連線策略**：
- `journal_mode = DELETE`：交易期間才有暫時的 `-journal` 檔，提交後自動刪除；交易外資料夾中只有單一 `.palworldline` 檔。
- 不長期持有連線：開啟時一次載入分頁、個體、標籤、前置設定與查詢紀錄摘要到記憶體後關閉連線；每次刷盤時才開連線、執行單一交易、關閉。查詢紀錄的內容（`payload_json`）只在讀取時才載入。
- **防止兩個程式同時編輯**：程式啟用單一執行個體。開啟存檔時在 `meta` 寫入工作階段權杖；每次刷盤前比對，若權杖被改掉，狀態轉為 `Blocked`（`OpenedElsewhere`），停止所有寫入。介面顯示阻擋提示列：「這個玩家存檔已被其他程式修改；為避免覆蓋，已停止自動儲存。［重新載入（捨棄尚未寫入的變更）］［另存為新的玩家存檔］」。
- 存檔位置沒有寫入權限時開啟失敗（`NotWritable`），在清單卡片上說明。

**防抖規則**：最後一次變更後 1 秒刷盤；持續編輯時最長 5 秒必刷一次。強制刷盤時機：關閉或切換存檔、重新命名或刪除目前存檔、匯出目前存檔、開啟存檔資料夾、關閉視窗。刷盤失敗時狀態轉為 `Error`，記憶體中的變更保留，依 2、5、10 秒退避自動重試三次，之後等使用者按「重試」。

**髒資料追蹤**：只寫入變動過的列；防抖期間內「移動後又復原」造成的淨零變更不寫入。

### 6.3 資料表結構（`PRAGMA user_version = 1`）

| 資料表 | 欄位 | 約束 |
| --- | --- | --- |
| `meta` | `key TEXT PK, value TEXT` | `app_version`、`created_at`、`last_saved_at`、`session_token` |
| `pages` | `id TEXT PK`（UUID）, `ord INTEGER`, `name TEXT NULL`, `rows INTEGER` | `ord` 唯一；`rows` 1–60；名稱 NULL 時顯示「第 N 頁」 |
| `pals` | `id TEXT PK`（UUID）, `page_id TEXT FK→pages ON DELETE CASCADE`, `slot INTEGER`, `species_id TEXT`, `gender TEXT`, `passives_json TEXT`, `pot_hp INTEGER`, `pot_atk INTEGER`, `pot_def INTEGER`, `is_alpha INTEGER`, `nickname TEXT NULL`, `favorite INTEGER`, `rank INTEGER NULL`, `note TEXT`, `created_at TEXT` | `(page_id, slot)` 唯一；`slot` 0–359 且小於該頁 `rows × 6`；`gender` 為 `male`／`female`；被動 0–4 且不重複；潛力 0–100；`rank` NULL 或 0–4 |
| `tags` | `id TEXT PK`, `name TEXT`, `color TEXT` | `name` 不分大小寫唯一；`color` 取自固定調色盤 |
| `pal_tags` | `pal_id TEXT FK→pals ON DELETE CASCADE`, `tag_id TEXT FK→tags ON DELETE CASCADE` | 複合主鍵 |
| `presets` | `feature TEXT PK`（`expand`／`converge`）, `json TEXT`, `updated_at TEXT` | `json` 對 Rust 不透明，結構由前端擁有（§9.6） |
| `query_records` | `id TEXT PK`, `feature TEXT`（`sim`／`expand`／`converge`）, `name TEXT`, `dataset_build_id TEXT`, `dataset_game_version TEXT`, `payload_version INTEGER`, `payload_json TEXT`, `frozen_labels_json TEXT`, `created_at TEXT`, `updated_at TEXT` | 同一功能內名稱不需唯一 |

- 物種、被動 ID 以文字存放，不對官方資料做外鍵；未知 ID 原樣保留，介面標示警告並允許刪除。
- 新存檔預設：24 頁、每頁 5 列；兩份前置設定由前端在首次讀取時寫入預設值（§9.6）。
- **遷移**：`user_version` 較舊時，在單一交易內依序執行遷移函式；較新則拒絕開啟。

### 6.4 我的帕魯終端指令

| 指令 | 說明 | 可復原 |
| --- | --- | --- |
| `CreatePal { page, slot, species, gender }` | 空白格新增帕魯，其他欄位用預設值 | 是 |
| `UpdatePal { id, patch }` | 編輯：物種、性別、被動、潛力、頭目、自訂名稱、最愛、階級、備註、標籤 | 是 |
| `DeletePals { ids }` | 單隻或多隻刪除 | 是 |
| `MovePals { moves: [(id, page, slot)] }` | 同頁互換、多選填空、跨頁搬移（含跨頁互換）；前端算好落點，Rust 再驗證 | 是 |
| `AddPage`／`DeletePages { ids }`／`ReorderPages { order }`／`RenamePage`／`SetPageRows` | 最少 1 頁、最多 360 頁；列數不可小於最後一隻帕魯所在列 | 是 |
| `ApplySort { page, order }` | 排序預覽按「覆蓋至當前分頁」 | 是 |
| `CompactAll` | 跨分頁緊密排列 | 是 |
| `CreateTag`／`UpdateTag`／`DeleteTag` | 自訂標籤庫 | **否**（不進堆疊，也不清空堆疊） |

**合併成一步的編輯**：潛力拉條拖曳期間只更新前端預覽，放開或數值框失焦才送出一筆 `UpdatePal`；自訂名稱與備註在失焦時送出一筆。

**`PalboxDelta`**：`{ revision, pages_changed, pals_changed, pals_removed, page_order?, tags_changed?, can_undo, can_redo, action: ActionSummary { kind, params }, focus?: { page_id, pal_id? } }`。`revision` 單調遞增；前端發現不連續就重新取快照。前端**不做樂觀更新**：收到增量才更新畫面，所以指令被拒（`CommandError`）時只需顯示提示，不必回滾。

**復原堆疊規則**：
- 上限 50 步；新指令清空重做堆疊。
- 復原「新增帕魯」時，先擷取該個體當下的完整內容存入重做項目。
- **任何**復原或重做在寫回個體的標籤時，都自動濾掉已從標籤庫刪除的標籤 ID（包括還原被刪除的帕魯，以及 `UpdatePal` 的標籤修改），不觸發外鍵錯誤。
- 堆疊跟著工作階段存活；關閉或切換存檔即清空；重新命名不清空。
- （第 1 版的「還原時自動擴回列數」刪除：在線性復原堆疊中，縮減列數那一步一定先被復原，因此不會發生；改為內部斷言。）

**語意驗證**：`pal-save` 只驗證結構。需要官方資料的規則（例如新增或更換物種時必須是已知物種、新加入的被動必須是已知被動；既有的未知 ID 則原樣保留），由 `AppService` 在呼叫 `apply` 前以 `GameData` 處理。

**給規劃器的快照**：`owned_snapshot` 從記憶體深拷貝參與分頁中的個體，持鎖時間只有深拷貝。記憶體本來就是唯一真相，所以不需要先刷盤（第 1 版的「求解前刷盤」取消）。

### 6.5 寫入矩陣（D3）

| 資料 | 寫入方式 | 時機 |
| --- | --- | --- |
| 我的帕魯終端（分頁、個體、標籤） | 自動儲存 | 防抖（6.2） |
| 功能 2、功能 3 的前置設定（功能 3 含目標物種與培育目標，D14） | 自動儲存 | 防抖；在套用紀錄模式下不寫入，直到按「設為存檔預設」（§9.6） |
| 功能 1、2、3 的查詢紀錄（含當次的全部查詢參數，D14） | 手動 | 按「儲存」「覆蓋」「另存新紀錄」「重新命名」「刪除」時立即以單一交易寫入 |
| 功能 1 的雙親與設定 | 不寫入 | 只存在功能工作階段的記憶體；要保留就存成查詢紀錄 |

v1 不記住「上次開啟的存檔」，每次啟動都從「新增或載入玩家」開始（不在存檔以外建立設定檔）。

### 6.6 查詢紀錄

**擁有權**：`payload_json` 與 `frozen_labels_json` 的結構由**前端擁有**，Rust 視為不透明字串，只負責儲存與 JSON 往返。前端提供依 `payload_version` 分派的解碼器，所以 Rust 結果型別日後改變時，舊紀錄仍能以舊版解碼器呈現。

**內容**：
- 功能 1：雙親的完整遺傳素質、蛋糕、突變開關、培育目標與分支選擇、計算結果。
- 功能 2：當次的前置設定（完整欄位，不只是與存檔預設不同的部分）、參與分頁（ID 清單＋「全選」旗標）、各物種雄雌持有數快照、`ExpansionResult`、完成標記（以物種為鍵）。
- 功能 3：當次的前置設定（含目標物種與培育目標）、參與分頁、路線用到的起始親代快照（完整遺傳素質＋所在分頁與格位＋自訂名稱）、路線結果、各路線的最愛與完成標記（以 `(route_id, node_id)` 為鍵）。預估一份不超過 1 MB。
- `frozen_labels_json`：結果中出現的所有物種、被動、蛋糕、道具名稱，依當時語系凍結，並記錄 `locale`。
- `dataset_build_id`、`dataset_game_version`：計算當時的官方資料版本。

**版本規則**：
- 開啟資料版本不同的紀錄時顯示版本差異提示列；畫面一律用凍結內容與凍結名稱呈現，不重算。
- 在舊版紀錄上修改任何輸入條件，就以目前資料重算並**脫鉤**：只能另存新紀錄，不能覆蓋舊紀錄。
- 只修改完成標記或最愛時不脫鉤；覆蓋時保留原本的資料版本欄位與凍結名稱。

**介面**（`RecordRepository`）：`list(feature) -> Vec<RecordSummary>`、`get(id)`、`create(feature, name, payload, labels) -> RecordId`、`overwrite(id, payload, labels, name?)`、`rename(id, name)`、`delete(id)`。

### 6.7 整檔 JSON 匯出格式

```json
{
  "format": "palworldline-save",
  "formatVersion": 1,
  "schemaVersion": 1,
  "appVersion": "x.y.z",
  "exportedAt": "ISO-8601",
  "pages": [], "pals": [], "tags": [],
  "presets": { "expand": "…", "converge": "…" },
  "queryRecords": []
}
```

- 匯出再匯入零遺失（查詢紀錄與前置設定的不透明 JSON 原樣保留）。
- 匯入時未知的物種、被動 ID 原樣保留並列入警告清單；結構錯誤則整份拒絕，不建立半成品存檔。

---

## §7 S5 應用服務（`pal-app`）與 S2 桌面殼層（`app/src-tauri`）

### 7.1 分工

- **`pal-app`（S5）**：純 Rust crate，提供 `AppService`，一個方法對應一個 IPC 指令；負責全部編排、語意驗證、未知 ID 轉換、`JobManager`、進度節流、關窗流程、`paldata` 路徑消毒。透過兩個注入的埠與外界互動：
  - `EventSink`：Tauri 事件發送器（正式）／錄製器（測試，錄下的事件序列另輸出為前端契約測試的情境 fixture）。
  - `Clock`：系統時鐘（正式）／假時鐘（測試防抖、節流、逾時）。
- **`src-tauri`（S2）**：每個 Tauri 指令只有一行，轉接給 `AppService`；另外負責視窗設定、WebView2 檢查、單一執行個體、`paldata://` 協定註冊（實際的路徑解析呼叫 `pal-app` 的純函式）。

`AppService` 是 Rust 端最高的測試接縫。

### 7.2 IPC 指令目錄

| 群組 | 指令 | 說明 |
| --- | --- | --- |
| 啟動 | `get_app_info` | 程式版本、資料版本、資料載入錯誤（若有） |
| 存檔目錄 | `list_saves`、`create_save`、`open_save`、`close_save`、`rename_save`、`delete_save`、`import_save_file`、`export_save_json`、`import_save_json`、`reveal_save_folder` | 規則見 6.1 |
| 工作階段 | `get_session_summary` | 存檔名、帕魯數、帕魯圖鑑完成度（持有物種與 `isInPaldeck` 物種交集，0–288）、查詢紀錄數 |
| 我的帕魯終端 | `get_palbox_snapshot`、`apply_palbox_command`、`undo_palbox`、`redo_palbox` | 回傳 `PalboxDelta` |
| 前置設定 | `get_preset`、`set_preset` | 自動儲存 |
| 查詢紀錄 | `list_records`、`get_record`、`create_record`、`overwrite_record`、`rename_record`、`delete_record` | 立即寫入 |
| 寫入控制 | `flush_save`、`retry_flush`、`reload_save`、`save_as_new` | 後兩者用於 `Blocked` 狀態 |
| 計算 | `simulate_step` | 同步回傳 `StepOutcome`（毫秒級） |
| 計算 | `start_expansion`、`start_convergence`、`cancel_job` | 回傳 `jobId`；結果走事件 |
| 關窗 | `ack_close_request`、`confirm_close`、`cancel_close` | 見 7.7 |

靜態資料（官方 JSON、文字表、圖示）不走 IPC，由前端經 `Backend.loadStaticData()` 讀取（§8.3）。

### 7.3 事件目錄

| 事件 | 內容 |
| --- | --- |
| `save-status` | `{ sessionId, state, lastSavedAt?, error? }` |
| `job-progress` | `{ jobId, progress }`（S5 節流為至多每 250 ms 一次） |
| `job-finished` | `{ jobId, outcome: Completed | Cancelled{partial} | NoSolution(reasons) | Failed(message), warnings }` |
| `close-requested` | 使用者按視窗右上角關閉 |

前端只接受與目前 `jobId` 相符的事件，遲到事件丟棄。`warnings` 包含略過的未知物種、轉成佔位的未知被動、已刪除而被略過的分頁。

### 7.4 `JobManager`

- 同一時間至多一個計算工作；啟動新工作會先取消舊工作。
- 流程：從工作階段取 `owned_snapshot` → 轉換未知 ID（5.4）並收集警告 → 在獨立執行緒執行規劃器 → 以事件回報。
- 切換或關閉存檔、關窗時取消所有工作。

### 7.5 路徑解析（ADR-0004）

| 模式 | 判定 | 官方資料 | 玩家存檔 |
| --- | --- | --- | --- |
| 開發 | `cfg!(debug_assertions)` | 倉庫 `data/palworld/` | 倉庫 `.cache/dev-save/` |
| 發行 | 其餘 | `<exe 所在資料夾>/data/` | `<exe 所在資料夾>/save/`（不存在就建立） |
| 覆寫 | 環境變數 | `PAL_DATA_DIR` | `PAL_SAVE_DIR` |

路徑必須支援中文與空白字元。

### 7.6 `paldata://` 外部資產協定

- 前端以 `paldata://localhost/<相對路徑>` 讀取官方資料與圖示；Windows WebView2 下實際網址為 `http://paldata.localhost/<相對路徑>`，由前端單一函式產生網址。
- 路徑消毒（`pal-app` 的純函式，有獨立測試）：URL 解碼後正規化；拒絕絕對路徑、`..`、磁碟代號、解析後跳出資料目錄的符號連結；只允許 `.json`、`.webp`、`.svg`、`.png`；永遠無法讀到存檔資料夾。
- 回應附正確 `Content-Type`；JSON 不快取，圖示可長期快取。
- CSP 只允許 `self`、`paldata:` 與 `http://paldata.localhost`。

### 7.7 視窗與關窗流程

- 視窗：最小**客戶區**尺寸（不含標題列）1280×640（D16：1920×1080 開 150% 縮放的筆電，可用客戶區約為此值）；預設 1366×820；可自由調整大小；Windows 原生標題列。
- WebView2：建立視窗前檢查 Runtime；缺少時以原生繁中對話框說明並附官方下載網址後結束。`UserDataFolder` 指向 `%LOCALAPPDATA%\PalBreedingWorldline\WebView2`。
- 禁止把任何持久狀態存進 `localStorage`。
- **關窗流程**：
  1. Rust 攔截關閉請求並阻止預設行為，發出 `close-requested`。
  2. 前端**立即**呼叫 `ack_close_request`（只表示「前端還活著」），再執行離開確認（§8.2）。
  3. 使用者取消 → `cancel_close`；確認 → 送出聚焦中的表單草稿後呼叫 `confirm_close`。
  4. `confirm_close`：取消背景工作、刷盤；刷盤失敗回傳錯誤，前端顯示「重試／不儲存直接關閉」。成功則結束程式。
  5. 若 3 秒內沒收到 `ack_close_request`（前端當掉），Rust 以原生對話框詢問是否強制關閉；強制關閉前仍嘗試刷盤一次。使用者閱讀確認框的時間不受這個逾時影響。

### 7.8 資料載入失敗

`GameData` 載入失敗時程式仍可啟動，前端只顯示錯誤頁：說明缺哪個檔或版本不符，附「開啟資料夾」按鈕；不允許開啟任何存檔。

---

## §8 S6 前端架構（`app/src`）

### 8.1 技術選型

React 18 ＋ TypeScript（strict）＋ Vite；Vitest ＋ Testing Library；虛擬捲動 `@tanstack/react-virtual`；樣式為 CSS 變數（設計 Token）＋ CSS Modules；狀態用 React Context ＋ `useSyncExternalStore` 的小型 store；跨語言型別由 `ts-rs` 產生到 `src/generated/`。

### 8.2 殼層與導覽

**功能工作流**：頁面分成幾個工作流；同一時間只有一個工作流是活動的，離開工作流就卸載它的狀態。工作流內的頁面切換（例如前置設定頁 ⇄ 結果頁）共用一份記憶體狀態，不會遺失。

| 工作流 | 頁面 | 共用狀態 |
| --- | --- | --- |
| 存檔 | 新增或載入玩家 | — |
| 主導覽 | 主導覽頁 | — |
| 終端 | 我的帕魯終端 | 視圖狀態（目前分頁、視口、捲動）在整個工作階段內記住，離開再回來會還原 |
| 清單 | 帕魯清單與圖鑑 | — |
| 功能 1 | 即時配種模擬器 | 雙親、設定、目前查詢紀錄綁定 |
| 功能 2 | 前置設定頁 ⇄ 世界線地圖頁 | 前置設定與模式、最後一次結果、完成標記、紀錄綁定 |
| 功能 3 | 前置設定頁 ⇄ 路線結果頁 ⇄ 族譜頁 | 前置設定與模式、最後一次結果、最愛、完成標記、捲動位置、紀錄綁定 |

**導覽意圖**：

```ts
type NavIntent =
  | { to: 'players' } | { to: 'home' }
  | { to: 'palbox'; focusPalId?: string }
  | { to: 'palpedia'; tab: 'individuals' | 'dex'; speciesId?: string; from?: 'palbox' }
  | { to: 'sim' } | { to: 'expand' } | { to: 'converge' };
```

**左上角按鈕**：

| 頁面 | 左上角 | 行為 |
| --- | --- | --- |
| 新增或載入玩家 | 未開啟存檔時不顯示；已開啟時 `🏠` | 回主導覽頁 |
| 主導覽頁 | 無 | — |
| 我的帕魯終端、帕魯清單與圖鑑、即時配種模擬器、兩個前置設定頁 | `🏠` | 離開工作流回主導覽頁 |
| 世界線地圖頁、路線結果頁 | `[🏠] [←]` | `🏠` 離開工作流；`←` 回前置設定頁（工作流內，不確認、不遺失結果） |
| 族譜頁 | `[🏠] [←]` | `🏠` 離開工作流；`←` 回路線結果頁（保留捲動位置並短暫高亮剛才的卡片） |

從我的帕魯終端直通進入帕魯清單與圖鑑時（`from: 'palbox'`），頁面另外顯示「返回我的帕魯終端」。

**單頁離開確認 `ActivePageGuard`**（由活動工作流註冊）：

```ts
interface ActivePageGuard {
  isComputing(): boolean;
  isDirty(): boolean;
  saveForGuard(): Promise<'saved' | 'cancelled' | 'failed'>;
  cancelComputation(): Promise<void>;
}
```

- **觸發時機**：離開工作流（按 `🏠`、關閉視窗）、在工作流內讀取查詢紀錄、重新計算會取代目前結果、功能 1 按「新增空白查詢」。工作流內的 `←` **不**觸發。
- **未儲存的定義**：
  - 功能 1：讀取紀錄後有修改，或舊版紀錄脫鉤後的查詢（全新查詢不算）。
  - 功能 2：結果的完成標記有變更（新算出的結果本身不算：重算只要數百毫秒）。
  - 功能 3：新算出、尚未儲存的結果；或已載入結果的最愛或完成標記有變更。
  - 前置設定頁：套用紀錄模式下有修改（§9.6）。
- **流程**（以 `isTransitioning` 單飛鎖防止重複觸發）：
  1. 正在計算 → 「中止計算並{動作}／取消」。
  2. 有未儲存變更 → 「儲存並{動作}／捨棄並{動作}／取消」，`{動作}` 依情境為「離開」「讀取」「重新計算」；另存視窗被取消或寫入失敗時留在原地。
  3. 送出聚焦中的表單草稿（`flushPendingFormEdits()`），再執行動作。
- **讀取紀錄的順序**：先開「讀取查詢紀錄」對話框，讓使用者選好紀錄與模式，按確定後才執行確認流程；不再另外詢問「會覆蓋目前的查詢狀態」。

**頂部狀態列**：存檔名、儲存狀態（已儲存／待寫入／儲存中／寫入失敗＋重試／已停止自動儲存）、第三方授權聲明入口。

**`Esc` 優先序**（每次只由最上層的一個消費者處理）：
1. 進行中的指標手勢 → 取消並還原。
2. 最上層對話框 → 關閉。
3. 浮動選單、篩選器進階抽屜、聚焦中的輸入框 → 關閉或失焦。
4. 頁面主動作：
   - 詳情浮動框開著 → 關閉浮動框（世界線地圖頁與族譜頁一致）。
   - 世界線地圖頁在族譜檢視中 → 回全覽。
   - 我的帕魯終端在排序預覽中 → 退出排序預覽；否則清除目前選取域的多選。
   - 族譜頁的 `Esc` 絕不觸發 `←`。

**輸入焦點隔離**：`input`、`textarea`、`select`、`contenteditable` 聚焦或任何對話框開啟時，`Ctrl+Z`、`Ctrl+Y`、`Ctrl+Shift+Z`、`Delete` 不傳到底層頁面。

**減少動態效果**：系統開啟「減少動態效果」（`prefers-reduced-motion`）時，所有平移、位移與淡入動畫改為立即切換。

### 8.3 靜態資料層 `GameDataStore`

- `get_app_info` 回報資料正常後，才經 `Backend.loadStaticData()` 讀取官方 JSON、目前語系的文字表與圖示網址表；前端不自行判斷版本。
- 提供：物種查詢與圖鑑排序（圖鑑編號升序，同號原種在前、亞種在後，11 隻無編號的聯動帕魯排最後）、名稱解析 `label(kind, id)`（未知 ID 顯示原始 ID 並加警告標記）、搜尋索引、圖示網址。
- **搜尋**：繁中、英文、日文名稱模糊比對（平假名與片假名正規化）；圖鑑編號可輸入 `#012`、`012`、`12`、`101B`。原種葉泥泥與花冠葉泥泥三語同名同號，以副標區分。「IV」「個體值」只作為潛力值欄位的**搜尋同義詞**，不顯示在介面上（GLOSSARY 潛力值條目）。

### 8.4 後端埠 `Backend`

TS 介面，一對一對應 §7.2 的指令、§7.3 的事件，外加 `loadStaticData()`。型別全部來自 `src/generated/`。

- **Tauri 轉接器**：正式環境；`loadStaticData()` 以 `fetch` 讀 `paldata://`。
- **記憶體轉接器**：保持薄。存檔相關只保存快照，並回放 `pal-app` 測試錄下的情境 fixture（指令 → 增量與事件序列）；計算類指令回傳 fixture；`loadStaticData()` 在 Vitest 中直接讀倉庫 `data/`。不重寫復原、防抖等語意，那些由 Rust 測試保證。
- 原型階段需要的計算結果（例如功能 2 的族譜）在規劃器完成前，以手寫並通過型別檢查的 fixture 代替。

### 8.5 存檔用戶端

- `PalboxStore`：持有快照，依 revision 套用 `PalboxDelta`；不連續就重新取快照；不做樂觀更新。
- `SaveStatusStore`：訂閱 `save-status`。
- `PresetStore`：屬於功能 2、3 工作流；管理前置設定與套用紀錄模式（§9.6）。
- `RecordClient`：查詢紀錄 CRUD、`payload_version` 解碼器、凍結名稱解析 `resolveFrozenLabel`。

### 8.6 共用元件

| 元件 | 用途 | 使用者 |
| --- | --- | --- |
| `SpeciesFilter`（模型＋介面） | 物種篩選器（§9.3.1） | 選擇帕魯種類、帕魯清單與圖鑑、從我的帕魯終端套用 |
| `IndividualFilter`（模型＋介面） | 個體篩選器（§9.3.2） | 帕魯清單與圖鑑、從我的帕魯終端套用 |
| `SpeciesPickerDialog` | 選擇帕魯種類 | 我的帕魯終端、功能 1、功能 3 |
| `PalPickerDialog` | 從我的帕魯終端套用（深拷貝遺傳素質） | 功能 1 |
| `GeneticsForm` | 遺傳素質表單（性別、被動、潛力、頭目） | 我的帕魯終端、功能 1 |
| `PalboxPageGrid` | 純受控、6 欄虛擬捲動的分頁卡片格網 | 分頁總覽、`PageSelector` |
| `PageSelector` | 參與分頁選擇器：預設全選、不可拖曳、單擊切換，附「全選／全不選／僅選含帕魯分頁」 | 兩個前置設定頁 |
| `BudgetPanel` | 預算面板：5 種蛋糕與帕魯性轉藥各一列 `[數量] [無限] [不使用]`（選無限或不使用時鎖定數量欄但保留數字） | 功能 3 前置設定頁 |
| `GoalEditor` | 培育目標編輯器（性別、被動與模式、潛力下限、頭目） | 功能 1、功能 3 |
| `PedigreeCanvas` | 族譜畫布：只畫單一 `PedigreeGraph`（§8.8） | 族譜頁、`WorldlineMap` 的族譜檢視 |
| `PedigreeThumbnail` | 族譜縮圖（SVG），可設定上方安全區比例 | 路線卡片 |
| `RecordToolbar` | 統一規則：「儲存」（只限新查詢）、「覆蓋」（只限已綁定紀錄且未脫鉤）、「另存新紀錄」、「讀取」 | 功能 1、2、3 |
| `RecordLoadDialog` | 讀取查詢紀錄：清單、重新命名、刪除；功能 2、3 另選「重現紀錄畫面／套用紀錄設定」 | 功能 1、2、3 |
| `VersionDiffBanner`、`AppliedRecordBanner` | 版本差異提示列、套用紀錄提示列 | 功能 1、2、3 |
| `ConfirmDialog`、`Toast`、`ProgressPanel` | 通用 | 全站 |

### 8.7 `palboxWorkspace`：我的帕魯終端互動引擎

- **唯一的外部接縫**：純 reducer `palboxWorkspace(state, event) → { state, effects }`。事件包含指標事件（含座標）、鍵盤事件、計時器到期、後端增量；`effects` 包含要送出的指令（例如 `MovePals`）、要開的對話框、要捲動的位置。測試從事件打進去、對 `state` 與 `effects` 斷言。
- **內部模組**（只供 reducer 使用，各自也可有內部測試）：手勢狀態機（5 px 門檻）、選取模型（選取域互斥、`Ctrl`、`Shift`）、框選命中（數學反推格位，含未掛載的格位）、落點規劃（§9.4.4）、自動捲動（依經過時間，與螢幕更新率無關）、懸停切頁計時（0.6 秒）、鄰近 10 分頁標籤視窗（拖曳中凍結）。
- React 元件只負責把 DOM 事件轉成 reducer 事件，以及依 `state` 繪製。

### 8.8 族譜畫布與世界線地圖

- **`PedigreeCanvas`**：只負責單一 `PedigreeGraph`。
  - 佈局：依世代分層（由上而下：起始親代、第 1 代…）；層內以重心法排序減少交錯；節點水平間距取 `max(節點卡片寬, 配種步驟卡寬 + 間隙)`。
  - 正交走線：水平線走世代之間的通道、垂直線走節點之間的間隙；不相關的線分軌錯開；避障範圍包含頭像、名稱、性別、完成標記、性轉標籤與配種步驟卡；保證任何線段都不穿過非端點節點或配種步驟卡，步驟卡彼此不重疊。
  - 視口：拖曳平移有 5 px 門檻（平移後放開不會關閉浮動框）；以游標為中心滾輪縮放；縮放比例指示；「重置視角」按鈕；點空白處（≤ 5 px）關閉詳情浮動框；聚焦動畫置中時扣除浮動框寬度，結束後不鎖定操作。
  - 對外輸出各節點的位置，供 `WorldlineMap` 做位移動畫。
  - 接受可選的 `labelResolver`；詳情浮動框的底部動作區以插槽注入；沒有功能別的旗標。
- **`WorldlineMap`**：功能 2 的頁面元件，負責全覽格網、突變區虛線框、物種定位搜尋、族譜檢視的位移動畫與頂部膠囊；族譜檢視時把 `PedigreeCanvas` 疊上去。

### 8.9 國際化與格式

- 介面文字零寫死，全部走 i18n 鍵；首版只有台灣繁體中文，測試檢查缺鍵。
- 遊戲名詞一律取自官方文字表 `l10n/zh-Hant.json`；基礎能力值用官方名稱（「生命值」而非「HP」）。
- 統一格式化函式：達標率、期望蛋糕數、耗材徽章（§5.6.8）。

---

## §9 頁面規格

### 9.1 新增或載入玩家

- **清單**：每個玩家存檔一張卡片：名稱、最後儲存時間、帕魯數、查詢紀錄數；損毀、版本較新、無寫入權限的存檔只在該卡片顯示原因與「在資料夾中顯示」。
- **操作**：新增、開啟、重新命名、刪除、匯入外部玩家存檔（`.palworldline`）、匯入 JSON、匯出 JSON、開啟存檔資料夾。匯入成功後高亮新卡片。
- **0 個存檔**：顯示新手引導卡「建立第一個玩家存檔」。
- **開啟或新增成功** → 主導覽頁。
- **刪除**：確認對話框；刪除目前開啟的存檔時，對話框另需勾選「我了解此操作無法復原」。刪除目前存檔後清空工作階段、隱藏 `🏠`，停留本頁。
- 重新命名目前存檔時，工作階段與復原堆疊都保留。

### 9.2 主導覽頁

- **摘要帶**：持有帕魯數、帕魯圖鑑完成度 `X / 288`、查詢紀錄數。
- **6 張入口卡片**：新增或載入玩家、我的帕魯終端、帕魯清單與圖鑑、即時配種模擬器、帕魯拓展世界線、鎖定世界線收束。

### 9.3 篩選器

#### 9.3.1 物種篩選器

- **版面**：常用列（搜尋框、9 大屬性、12 項工作適應性）＋可摺疊的進階抽屜（最大高度、內部捲動）＋已選條件標籤列（每個條件可按 `×` 清除，另有一鍵清空）。
- **邏輯**：不同維度之間 AND；屬性可切換「任一（OR）／全部（AND）」；工作適應性多選為 AND；單值欄位（體型、稀有度、蛋型、蛋體積、騎乘類型）多選為 OR；排除條件任一命中就排除。
- **維度**：屬性；工作適應性與等級區間（原生 Lv 1–8）＋「計入應用技術書」開關（開啟時，基礎 ≥ 1 的項目有效上限視為 Lv 10，判定式 `base ≥ 1 && 有效上限 ≥ 最低等級 && base ≤ 最高等級`；全部為 0 的奧滄鯨正確排除）；夜行性；體型 XS–XL；食量區間；稀有度（1–10 與 20）；騎乘／滑翔類型；帕魯裝備解鎖等級（分無裝備、鞍具、非鞍具三類；設定等級區間時自動排除沒有裝備的物種）；夥伴技能分類（上游 42 個標籤歸併成 8–10 個繁中大類）；擊敗掉落與家畜牧場產出；取得管道；是否登錄帕魯圖鑑；繁殖力區間；蛋型（9 種屬性蛋）；蛋體積（普通、大型、巨大）。

#### 9.3.2 個體篩選器

疊加在物種篩選器之上，共用抽屜與條件標籤列。
- **常用列**補上：被動技能、性別、自訂標籤。
- **進階抽屜**：三項潛力區間、頭目帕魯、自訂名稱、最愛、階級（`0★`–`4★`，另有「未填階級」；選 `0★` 不含未填）、備註、所屬分頁。
- **邏輯**：被動、自訂標籤多選預設 AND，可切換 OR；性別、階級、所屬分頁為 OR；被動品級依工單「視覺風格定案」的 5 層分級（對應 8 種 `rank`，`rank = 2` 為金色雙上箭頭）。
- 已刪除的標籤 ID 自動忽略。

### 9.4 我的帕魯終端

#### 9.4.1 三區塊版面

| 區塊 | 內容 |
| --- | --- |
| 左：分頁總覽 | `PalboxPageGrid`，1–360 頁、每列 6 張卡片、虛擬捲動；卡片顯示頁碼、名稱、帕魯數／格數；區分「目前開啟的分頁」與「多選中的分頁」 |
| 中：當前分頁 | 6 欄 × 1–60 列（預設 5 列，虛擬捲動）；分頁名稱；列數輸入（小於最後一隻帕魯所在列時拒絕並提示最小允許值）；左右切頁鈕；鄰近 10 分頁標籤（1280 寬時只顯示頁碼，完整名稱與帕魯數用提示框）；左緣中間的縱向「查看其他分頁」按鈕；底部功能列右側的垃圾桶（不壓住最後一格）；「帕魯清單」「帕魯圖鑑」直通鈕 |
| 右：帕魯資訊 | `GeneticsForm`＋自訂名稱（留空顯示物種名，純空白視為留空）、最愛、自訂標籤（集中管理對話框，也可邊打邊建立）、階級（可清回未填）、備註、刪除這隻帕魯（確認） |

- 畫面一次顯示「左＋中」或「中＋右」，以滑動平移切換。
- 點既有帕魯 → 「中＋右」並載入編輯；編輯中的帕魯被刪除或切頁時，右區塊清空或切回「左＋中」。
- **多選時的右區塊**：顯示「已選 N 隻」摘要，不提供編輯。
- 切換編輯中的帕魯或切頁前，先送出聚焦中的表單草稿。
- **遺傳素質表單細節**：新建帕魯的性別預設為該物種較常見的性別（`maleProbability ≥ 0.5` 為雄）；潛力預設 50；0 被動；非頭目。

#### 9.4.2 空白格

- 只在「沒有拖曳、沒有框選、不在排序預覽、指標沒有按下」時，滑鼠移到空白格顯示約 20% 透明度的 `+`。
- 以**主左鍵、無修飾鍵**短按空白格（≤ 5 px）：在原視口開啟「選擇帕魯種類」；確認後才清空舊選取、建立帕魯、平移到「中＋右」；取消則一切照舊（不寫入復原堆疊）。
- 按住 `Ctrl`／`Shift` 誤點空白格或格線間隙：不清空選取、也不開對話框。純左鍵點網格外緣留白才清空選取。
- 在空白格按下後拖移 > 5 px：拉出框選矩形。

#### 9.4.3 選取

- 左、中兩區的選取互斥（選取域）。
- `Shift` 連選的錨點是最後一次純左鍵點擊的格位。
- 在已選取的帕魯上按下時保留多選，原地放開（≤ 5 px）才收斂成單選。
- 切頁或按 `Esc` 清空多選；**例外**：拖曳中因懸停切頁時保留多選。

#### 9.4.4 拖放

- 拖曳浮層畫在視口最上層，跟隨游標，顯示多選數量徽章；視窗失焦或指標取消時強制清理。
- 拖曳期間鎖定：增減列數、排序預覽切換、增刪分頁、離開頁面。
- **同頁放開**：
  - 單選拖回原格：不做任何事。
  - 單選放到其他格：兩格互換。
  - 多選：先把所選帕魯從原格「拿起」，依原格位的列優先順序，從落點格開始往後依序填入空位（跳過未選取的帕魯）；空位不足則取消並以紅框提示。拖曳中即時預覽實際會填入的格位。
- **「移動到其他分頁」**：在「中＋右」開始拖曳時，左緣按鈕變成「移動到其他分頁」投放區；停留 0.6 秒（顯示進度環）就平移到「左＋中」，浮層持續跟隨。若最後取消（`Esc`、失焦、放在無效區），自動回到原本的「中＋右」。
- **跨分頁**（分頁總覽卡片與鄰近 10 分頁標籤都適用）：
  - 拖曳期間鄰近 10 分頁標籤凍結不重排；不能投放到自己所在的分頁。
  - 拖到分頁卡片上方時即時預告：空位足夠顯示可放下的外框，不足顯示紅框。
  - 直接放開：移到目標分頁最前面的空位；不足就提示並取消，絕不自動增加列數。在「左＋中」放到其他分頁卡片成功時，維持「左＋中」並提示「已將 3 隻帕魯移至第 4 頁」。
  - 懸停 0.6 秒（顯示進度環）：切到目標分頁讓使用者自選落點；單選放到有帕魯的格子時兩隻跨頁互換；取消時切回原分頁與原視口。
- **自動捲動**：分頁總覽與當前分頁在拖曳與框選時，靠近上下緣都會平順自動捲動。
- **垃圾桶**：只接受帕魯，拖曳分頁經過時顯示禁止狀態。放開帕魯或在選取域為帕魯時按 `Delete`，都顯示「確定刪除 {count} 隻帕魯？」，確認後一次刪除。

#### 9.4.5 分頁管理

- 新增分頁（加在最後並捲動到它；滿 360 頁時停用）。
- 多選分頁（框選、`Ctrl`、`Shift`）只改變多選；只有純左鍵單擊才切換目前分頁。
- 拖曳單頁或多頁插入到新位置（含自動捲動）；重排後依 `pageId` 維持原本開啟的分頁。
- 刪除選取分頁（工具列按鈕或 `Delete`）：任一頁有帕魯就警告會一併刪除；至少保留 1 頁；刪到目前分頁時切到前一頁，刪的是第 1 頁就切到新的第 1 頁。
- 刪除自訂標籤（標籤管理對話框）：確認框顯示受影響的帕魯數，並說明無法復原。

#### 9.4.6 排序預覽與跨分頁緊密排列

- 排序欄位：圖鑑編號、屬性、潛力合計、最愛、自訂名稱（留空時以物種名稱排序）；可升冪或降冪。
- 預覽期間中區塊頂部顯示常駐橫幅「排序預覽中［覆蓋至當前分頁］［退出預覽］」，並鎖定所有結構變更（隱藏 `+`；禁止新增、拖曳、框選、`Delete`、垃圾桶、增減列數、跨分頁緊密排列）。點帕魯開啟的右區塊為唯讀，頂部提示「目前為排序預覽模式，覆蓋或退出預覽後即可編輯」並附「退出預覽並編輯」。
- 切頁或按 `Esc` 退出預覽；按「覆蓋至當前分頁」才送出 `ApplySort`。
- 跨分頁緊密排列：確認後依現有分頁與格位順序移除空格、填滿各頁現有容量；不改頁數與列數。

#### 9.4.7 復原與重做

`Ctrl+Z` 復原，`Ctrl+Y`／`Ctrl+Shift+Z` 重做；規則見 §6.4。排序預覽中第一次按 `Ctrl+Z` 只退出預覽。每次復原或重做顯示簡短提示；異動發生在其他分頁時自動切過去。

#### 9.4.8 直通

- 「帕魯清單」「帕魯圖鑑」按鈕 → `navigate({ to: 'palpedia', ..., from: 'palbox' })`；在「中＋右」編輯中按「帕魯圖鑑」時帶入該帕魯的物種。
- 接收 `navigate({ to: 'palbox', focusPalId })` 時依序：退出排序預覽 → 清空所有選取並把選取域設為帕魯 → 切到目標分頁 → 把目標格捲入畫面 → 只選取目標並平移到「中＋右」。沒有 `focusPalId` 時還原上次的視圖狀態。

### 9.5 帕魯清單與圖鑑

- **左欄**：依圖鑑排序列出物種與雄／雌持有數，附「顯示已持有」「顯示未持有」勾選。個體篩選啟用時，以「符合條件的個體數 > 0」作為持有判定，並顯示醒目徽章。
- **右欄**：「個體」「帕魯圖鑑」兩個頁籤。
  - 個體：該物種的個體卡片；0 筆時顯示空狀態與「切換到帕魯圖鑑」；每張卡片有「前往我的帕魯終端編輯」。
  - 帕魯圖鑑：官方資訊（屬性、工作適應性、夥伴技能附 0★–4★ 切換、掉落物與家畜牧場產出、取得管道、帕魯裝備、全部圖示）。若顯示被動技能資訊，註明 v1 不納入植入體手術。v1 不顯示主動技能（D12）。
  - 切到帕魯圖鑑頁籤且個體篩選啟用中：顯示「暫停個體篩選以瀏覽全圖鑑」／「恢復個體篩選」切換列。
- **直達**：帶 `speciesId` 進來時，右欄直接顯示該物種圖鑑並在左欄捲動定位；若因篩選沒出現在左欄，頁頂顯示「已直達「{物種名}」圖鑑（因目前篩選條件未顯示於左欄）［清空篩選並於左欄定位］」。
- 未知或過時 ID 的個體以警告樣式顯示，不崩潰，可刪除。

### 9.6 前置設定與套用紀錄模式（功能 2、3 共用規則，D3）

**前置設定**（每個玩家存檔、每個功能一份，自動儲存；結構由前端擁有）：

| 欄位 | 功能 2 | 功能 3 | 預設值 |
| --- | --- | --- | --- |
| 參與分頁 | ✓ | ✓ | `{ allSelected: true, pageIds: [] }`：全選時新增的分頁也自動包含；非全選時存 ID 清單，已刪除的 ID 讀取時略過並提示 |
| 世代上限 | ✓ | ✓ | 6（1–10） |
| 蛋糕 | 5 種各一個勾選（勾＝無限，不勾＝不可用） | 5 種各 `[數量／無限／不使用]` | 只有「蛋糕」為無限，其餘不可用；數量預設 0 |
| 帕魯性轉藥 | 啟用／不啟用 | `[數量／無限／不使用]`（D15：不另設帕魯手術台條件） | 不啟用／不使用 |
| 包含聯動帕魯 | ✓ | — | 不包含 |
| 目標物種與培育目標 | — | ✓（D14） | 空白 |
| 最多回傳路線數 | — | ✓ | 10（1–20） |

**狀態機**：

```
正常模式 ──讀取紀錄並選「套用紀錄設定」──► 套用紀錄模式
套用紀錄模式 ──「設為存檔預設」──► 寫入存檔 → 正常模式（成功提示）
套用紀錄模式 ──「還原為存檔預設」──► 重新載入已儲存的前置設定 → 正常模式
正常模式：任何修改 → 自動儲存
套用紀錄模式：修改只留在工作流記憶體；頂部提示列
  「已套用紀錄設定（本次調整不會自動覆寫存檔預設）［設為存檔預設］［還原為存檔預設］」
```

- 按「開始計算」不觸發確認；套用紀錄模式與尚未寫入的修改在前置設定頁 ⇄ 結果頁之間保留。
- 離開工作流時，若套用紀錄模式下有修改，觸發確認「設為存檔預設並離開／捨棄並離開／取消」。
- 「重現紀錄畫面」之後按 `←` 回前置設定頁時，顯示的是已儲存的前置設定（正常模式），並提示「如要以這份紀錄的設定重新計算，請使用『套用紀錄設定』」。

### 9.7 功能 1：即時配種模擬器

- **左欄（雙親）**：兩個親代槽位，各自可「選擇帕魯種類」從零設定，或「從我的帕魯終端套用」深拷貝（之後修改不影響原個體；未知物種的個體不可套用）。
  - 初始為空；只選一隻時右欄顯示引導。
  - 親代 1 已設定、親代 2 從零設定時，親代 2 預帶相反性別、潛力 50、0 被動、非頭目。
  - 同性別時提示需要一雄一雌。
  - 蛋糕單選（5 種，預設「蛋糕」）；「顯示突然變異分支」開關（預設關；關閉只是隱藏，一般子代的達標率仍已扣除突變機率）。
- **右欄（結果與培育目標）**：隨左欄即時更新（呼叫 `simulate_step`）。**達標結果固定在右欄頂端**，其下為可捲動的詳細分布。
  - 子代物種；開啟突變時分成「一般子代（99%，豪華蔬菜蛋糕為 97%）」與「突變帕魯蛋（1%／3%）」兩區，並列出突變候選物種與機率。
  - 性別、被動（各被動取得率、格數分布、前 K 名組合）、三項潛力單項分布、頭目機率。
  - **培育目標**（`GoalEditor`）：性別、被動 0–4 項＋模式、三項潛力下限、是否要求頭目。開啟突變時可切換目標分支：「一般子代（{物種名}）」或「突變帕魯蛋（任意突變物種／指定物種）」。
    - 指定物種的下拉只列出目前雙親突變機率 > 0 的物種（依機率降序）；換親代後原物種不在池中，自動改為「任意突變物種」並提示。
    - 突變分支下，頭目欄顯示「必為頭目帕魯（突變保底 100%）」；一般子代的頭目設定另外保存，切回時還原。
    - 突變分支下，潛力欄標示 `90–100` 保底區間並註明「≤ 90 皆為 100% 達標」，切回時保留原輸入。
    - 突變分支、「僅含指定被動」模式下，提示「突變帕魯蛋固定有 4 個被動，且一定包含 1 個突變限定被動與 1 個彩虹被動」。
    - 關閉突變或切回一般子代時，若目標含突變限定被動且雙親都沒有，自動移除並提示；雙親有就保留。
  - **達標結果**：單顆蛋達標率（0 時顯示「無法達成」）、期望蛋糕數；突變分支另顯示「需孵化的突變帕魯蛋數」。數值旁 ⓘ 說明「平均值；一個蛋糕產一輪蛋（蔬菜蛋糕一輪 2 顆）」。
- **查詢紀錄**：`RecordToolbar` 與 `RecordLoadDialog`；另有「新增空白查詢」。

### 9.8 功能 2：帕魯拓展世界線

#### 9.8.1 前置設定頁

- 欄位見 §9.6；`PageSelector` 旁註明「未持有以整個我的帕魯終端為準，起始親代只取參與分頁」。
- **防呆**：0 個啟用蛋糕、0 個參與分頁、參與分頁中 0 隻帕魯、只有 1 隻帕魯、全部同一性別且未啟用帕魯性轉藥 → 停用「開始計算」並說明原因。
- 「讀取」→ `RecordLoadDialog`。
- 計算中顯示進度指示；按 `🏠`、讀取或關窗時確認中止，中止後丟棄遲到結果。
- 工作流中已有結果時，顯示「返回世界線地圖」。

#### 9.8.2 世界線地圖頁

- **全覽**：由上而下：「起始親代」列（只列出至少出現在一條族譜中的物種，點開看參與分頁中的雄／雌持有數）、「第 1 代」…「第 N 代」；每個目標放在它所選路線（期望蛋糕數最少，D17）的世代數那一列，不一定是最少世代。第 1 代以後只列未持有物種；一般區在左，突變區在右（大虛線框）。不畫連線。工具列有「定位物種」搜尋、縮放比例、重置視角。
- **詳情浮動框**：名字左側有完成標記（以物種為鍵，跨族譜共用），與頭像左上角同步；帕魯描述；性別需求；累計所需資源（累計期望蛋糕數、各蛋糕累計用量、帕魯性轉藥數，§5.6.4）。非起始親代、非中繼帕魯的節點有「顯示族譜／取消顯示族譜」。
- **族譜檢視**（按「顯示族譜」）：
  1. 所有頭像以平滑位移動畫重新排列：參與這條族譜的節點移到左側，其餘向右移出族譜範圍（不隱藏）。
  2. 頂部出現常駐膠囊「正檢視：{目標名} 族譜［返回全覽 (Esc)］」。
  3. 視角平滑移到族譜範圍，置中時扣除浮動框寬度；動畫結束後不鎖定平移縮放。
  4. 位移到位後淡入正交走線與配種步驟卡。
  5. 「本步突變」的節點，其配種步驟卡顯示突變帕魯蛋縮圖；「上游突變」的節點只用淡虛線外框。
  6. 中繼帕魯一起出現並貼「中繼帕魯」徽章。
  7. 族譜檢視中點其他頭像只切換浮動框；在別的節點按「顯示族譜」則平滑切換並更新膠囊。
  8. 按膠囊、「取消顯示族譜」或 `Esc`（浮動框已關閉時）→ 收合走線並平滑回到全覽。
- **配種步驟卡**（固定 2 行，D11、D18）：第 1 行 `[蛋糕縮圖] [帕魯蛋縮圖] {蛋大小}`（蛋大小為普通／大型／巨大，用語以官方文字表為準）；第 2 行 `♂ {p_M}%．♀ {p_F}%`。內容只取自 `BreedingStepView`，是「這對雙親＋這種蛋糕 → 這個子代」固定不變的資訊，不隨下游的性別需求或任何期望值改變；期望蛋糕數只出現在詳情浮動框與路線總計。
- **性轉標示**：起始親代使用帕魯性轉藥時，節點旁標 `♂→♀`（或 `♀→♂`）、帕魯性轉藥圖示與「×1」。
- **性別標示**（§5.6.3）：每個節點標示性別需求「♂」「♀」「♂/♀（任一）」「♂＋♀（各需一隻）」或「與「{物種名}」相反」。標示「任一」與「相反」的兩個節點，提示框說明「先配出「{A}」，再依它的性別配出相反性別的「{B}」」。
- **「當前仍無法配種出的帕魯」**：分「無法配種取得」與「條件不足」兩組，前者附取得管道摘要。
- **空狀態**：目標集合全部持有 → 慶賀畫面；「目前條件下沒有可新拓展的物種」（內含打開上述清單的捷徑）。
- **警告**：`job-finished` 帶回的 `warnings` 以可收合的提示列顯示在頁頂。
- **查詢紀錄**：`RecordToolbar`；未儲存的定義見 §8.2。

### 9.9 功能 3：鎖定世界線收束

#### 9.9.1 前置設定頁

- 欄位見 §9.6；`BudgetPanel`；`PageSelector`；目標物種用「選擇帕魯種類」挑選。
- **培育目標**（`GoalEditor`）：被動 0–4 項＋「僅含指定被動（不允許其他被動）／允許其他被動」；三項潛力下限 `≥ X`（0–100）；「要求頭目帕魯」。
- **防呆**：沒選目標物種、0 個參與分頁、0 隻帕魯、只有 1 隻帕魯、全部同一性別且帕魯性轉藥不可用、全部蛋糕不可用（含 `Limited(0)`）→ 停用「開始計算」並說明。
- 參與分頁中已有完全符合目標的個體時，顯示不阻擋的提示「我的帕魯終端中已有 {count} 隻符合此條件的帕魯，仍可繼續計算新路線」。
- **計算中**：前置設定鎖定不可編輯；進度面板（已找到路線數、目前最佳的期望蛋糕數與世代數、目前世代、已探索狀態數）與「提前中止並顯示目前最佳路線」。
- **結果**：
  - 找到路線 → 路線結果頁。
  - 提前中止且已有路線 → 路線結果頁，頂部提示「已提前中止，結果可能不是最好的」。
  - 提前中止且 0 條 → 停留本頁，提示「已中止，尚未找到路線」（不顯示成無解原因）。
  - 無解 → 停留本頁，以卡片列出結構化原因（§5.9.1）。
- 工作流中已有結果時，顯示「返回路線結果」。

#### 9.9.2 路線結果頁

- **左欄**（寬度由工單「視覺風格定案」決定，參考 `clamp(280px, 30vw, 400px)`，可獨立捲動）：目標頭像、名稱、屬性、全部培育目標條件與本次預算摘要。
- **右側**：2–3 欄、由左至右再往下排列、垂直捲動的路線卡片；頂部有「期望蛋糕數優先／世代數優先」排序切換（預設期望蛋糕數優先，附 ⓘ 說明兩者差異）。每張卡片：
  - 整張以 `PedigreeThumbnail` 為背景，拓撲畫在上方安全區（比例由工單「視覺風格定案」決定，參考 55–60%）；不重複畫目標頭像。
  - 下方半透明底板：期望蛋糕數、世代數、耗材徽章列 `[道具小圖示 期望 ×數量]`（最多 2 行，超出 `+N`，滑過顯示完整名稱；只列非零項，含突變步驟數與帕魯性轉藥數）、完成進度 `✓ x/y`。
  - 左上角最愛按鈕（點擊不會進入族譜）。
- **工具列**：`RecordToolbar`。凍結的起始親代取自計算開始當下的快照。
- `warnings` 以可收合的提示列顯示。

#### 9.9.3 族譜頁

- 掛載 `PedigreeCanvas`，連線與配種步驟卡一開始就全部展開；沒有「顯示族譜」按鈕。
- **詳情浮動框內容**：
  - 起始親代：物種、性別、自訂名稱、所在分頁與格位（可直接在遊戲裡找到它）、被動、潛力；需要性轉時標示「對這隻使用帕魯性轉藥」。
  - 配出的節點：要等到的條件（性別需求、要取得的被動、非目標被動上限、潛力下限）、使用的蛋糕、雙親、這一步的 `♂ {p_M}%．♀ {p_F}%`、累計期望蛋糕數與各蛋糕累計用量。
  - 完成標記（依 `(route_id, node_id)` 保存）。
- 工具列只有「儲存」「覆蓋」「另存新紀錄」（讀取只在前置設定頁與路線結果頁）；在這裡儲存就是儲存整份查詢結果（全部路線、最愛、完成標記）。
- `←` 回路線結果頁；`🏠` 或關窗依規則確認；`Esc` 只關閉浮動框。

### 9.10 狀態機清單與負責工單

| 狀態機 | 涵蓋範圍 | 負責工單（§12） |
| --- | --- | --- |
| 導覽與離開確認 | 工作流切換、`ActivePageGuard`、單飛鎖、關窗流程、刷盤失敗 | 17 |
| 存檔生命週期 | 未開啟、開啟中、切換、重新命名、刪除、`Blocked`、資料載入錯誤 | 17 |
| 我的帕魯終端工作區 | 三區塊視口、選取域、手勢、拖放、排序預覽、右區塊編輯與唯讀 | 15（原型）→ 20–22 |
| 族譜檢視 | 全覽、族譜檢視、詳情浮動框、聚焦動畫 | 16（原型）→ 25 |
| 查詢工作階段 | 新查詢、已載入、未儲存、脫鉤、計算中、取消中、無解 | 23 |
| 前置設定 | 正常模式、套用紀錄模式 | 25 |

### 9.11 載入與錯誤狀態

| 情境 | 顯示 |
| --- | --- |
| 啟動、載入官方資料與圖示 | 全頁載入畫面 |
| 官方資料載入失敗 | 錯誤頁（§7.8） |
| 開啟大型存檔、首次取我的帕魯終端快照 | 頁內載入指示 |
| 自動儲存寫入失敗 | 頂部狀態列「寫入失敗」＋「重試」；仍可繼續編輯 |
| 存檔被其他程式修改（`Blocked`） | 阻擋提示列（§6.2），停止自動儲存，只能重新載入或另存為新的玩家存檔 |
| 寫入失敗或 `Blocked` 時切換、刪除存檔 | 確認框說明「尚有未寫入的變更將遺失」 |
| `apply_palbox_command` 被拒 | 提示框說明原因；畫面不變（沒有樂觀更新） |
| 計算失敗（`Failed`） | 前置設定頁顯示錯誤卡片與「重試」 |
| 計算警告（`warnings`） | 結果頁頂端可收合的提示列 |

---

## §10 跨子系統流程

### 10.1 啟動

1. Rust：單一執行個體檢查 → WebView2 檢查 → 路徑解析 → 載入 `GameData`（失敗則記錄錯誤）→ 建立視窗。
2. 前端：`get_app_info`；有資料錯誤就顯示錯誤頁；否則 `loadStaticData()`、建立 `GameDataStore`，進入「新增或載入玩家」。

### 10.2 開啟存檔

`open_save` → `SaveLibrary::open`（關閉舊工作階段並刷盤 → 遷移 → 寫入工作階段權杖 → 載入記憶體）→ 前端進入主導覽頁；`PalboxStore` 在首次進入我的帕魯終端時取快照。

### 10.3 編輯帕魯並自動儲存

前端意圖 → `apply_palbox_command` → `AppService` 語意驗證 → `SaveSession::apply` → 回傳 `PalboxDelta` → 前端套用 → `Clock` 驅動的 `tick` 到期 → `flush` → `save-status` 事件更新頂部狀態列。

### 10.4 計算（功能 2、3）

前置設定頁按「開始計算」→ `start_*` → `AppService` 取 `owned_snapshot`、轉換未知 ID → `JobManager` 開執行緒 → `job-progress`（節流）→ `job-finished` → 前端確認 `jobId` 相符後，把結果放進工作流狀態並切到結果頁。工作流同時保存「計算開始當下的快照」，儲存紀錄時一併凍結。

### 10.5 讀取查詢紀錄

`RecordLoadDialog` 選紀錄與模式 → 離開確認（若需要）→
- **重現紀錄畫面**：`get_record` → 依 `payload_version` 解碼 → 以凍結內容與凍結名稱呈現結果頁；資料版本不同時顯示 `VersionDiffBanner`。
- **套用紀錄設定**：`get_record` → 回填前置設定 → 進入套用紀錄模式。

### 10.6 關閉視窗

見 §7.7。

### 10.7 切換或刪除存檔

只能在「新增或載入玩家」頁進行；進入該頁前其他工作流已卸載。`AppService` 取消工作 → `SaveLibrary` 刷盤並關閉（清空復原堆疊）→ 執行操作。

---

## §11 測試策略

### 11.1 好測試的準則

只測模組介面上的可觀察行為，不測私有函式；測試在內部重構後仍然成立。

### 11.2 測試接縫

| 接縫 | 測試方式 | 涵蓋 |
| --- | --- | --- |
| `pal-data::load` | 真實 `data/palworld/`；暫存目錄製造錯誤 | 筆數、跨表參照、錯誤種類、未知 `algorithmId` |
| `pal-breeding` 公開函式 | `cargo test`，真實資料＋黃金基準＋突變測試向量 | 黃金基準 100%；突變向量；機率守恆 `1e-12`；被動四條路徑的手算案例與單調性（非目標被動越多機率越低、`opaque_junk` 不高估）；`simulate` 與 `goal_probability` 一致、`p_male + p_female` 等於不限性別的達標率；`CostModel`（四種步驟需求的期望蛋糕數、各需一隻公式、「任一」性別結果分布在 `b = 1`／`b = 2` 的手算值、先後配對公式與蒙地卡羅基準一致、性別固定時只剩固定指派、累計值逐步驟相加且共用步驟只算一次、兩條合併規則）；`ExpansionPlanner`（最少世代、`best[h]` 不比世代數、目標為任一、自交條件、性轉藥衝突修復、聯動口徑、無法配種清單快照）；`ConvergenceSolver`（快篩不誤殺含同種配對、UUID 雙性別互斥、性轉藥依 UUID 計數、中途不合併蛋糕、K 點多樣性、DAG 合併、多樣性去重、預算容差、取消、確定性） |
| `pal-save::SaveLibrary` | 暫存目錄中的真實 SQLite 檔 | 交易後資料夾只剩單檔；外鍵級聯；復原與重做（新增後復原再重做、任何還原都濾掉已刪標籤）；防抖淨零不寫入；重新命名開啟中存檔保留復原堆疊；匯出不關閉工作階段；JSON 往返零遺失；未知 ID 保留；高版本拒絕；工作階段權杖衝突轉為 `Blocked`；`last_saved_at` 只在寫入資料時更新 |
| `pal-app::AppService` | 假時鐘＋錄製器 `EventSink` | 語意驗證；未知 ID 轉佔位；`JobManager` 取代與取消、遲到結果不送出；進度節流；關窗流程（ack 逾時、刷盤失敗）；路徑消毒；錄下的事件序列輸出為前端情境 fixture |
| 前端（經 `Backend` 記憶體轉接器） | Vitest ＋ Testing Library | 導覽與離開確認（含工作流內 `←` 不確認、讀取紀錄的順序）、`Esc` 優先序、焦點隔離、篩選器邏輯、`palboxWorkspace` reducer、前置設定兩種模式、查詢紀錄狀態機、族譜佈局與走線的幾何斷言；以 Rust 錄下的情境 fixture 做契約測試 |
| 發行冒煙 | 手動檢查清單（工單 31R） | 中文與空白路徑、零破圖、單檔存檔可複製、授權檔完整、WebView2 缺失提示、各頁在最小客戶區下不爆版 |

### 11.3 先例

延續拆包工具的離線 Fixture 紀律（77 項 xUnit 測試、44,851 黃金基準）。工單 04 建立 `cargo test`，工單 12 建立 Vitest 與 `ts-rs` 產物差異檢查。

### 11.4 固化 Fixture

- 黃金基準：`data/fixtures/`（拆包 CLI 產出）。突變測試向量：`data/fixtures/`（依研究獨立整理）。
- 求解器基準：`app/crates/pal-breeding/tests/fixtures/`，由固定亂數種子的產生器產生並提交。
- 前端情境 fixture：由 `pal-app` 測試錄製輸出到 `app/tests/fixtures/`。
- 大量帕魯存檔：`app/tests/fixtures/` 的產生器（360 頁、5,000 隻），供手動壓力測試。

### 11.5 驗收門檻（只保留可量測者，D9）

- 黃金基準吻合率 100.0000%；突變測試向量全部通過（C# 與 Rust 兩邊）。
- 機率守恆誤差 `≤ 1e-12`。
- 求解器基準：Release 建置 5 秒內回報第一條路線；取消後 200 毫秒內結束；兩次執行輸出相同。
- 存檔：任何寫入交易結束後，存檔資料夾中沒有 `-journal`、`-wal`、`-shm` 檔。
- `ts-rs` 產物與提交版本一致。
- 已刪除：「解品質顯著優於單代隨機骰」、「≥ 50 FPS」。大量帕魯存檔改為手動檢查「可開啟、可捲動、可拖放」。

---

## §12 工單拆分建議（D10）

### 12.1 原本三個問題的處理

| 問題 | 處理 |
| --- | --- |
| 單張工單過大 | 取消時間模型後規則核心變小，再依審查意見細拆：資料管線先拆出行為不變的重構；規則核心拆成物種、突變、被動、其餘素質四張；存檔拆成三張；求解器拆成四張 |
| 原型等於做兩次 | 原型直接寫在 `app/` 的正式技術棧，以記憶體轉接器提供假資料；互動邏輯（`palboxWorkspace` reducer、族譜佈局與走線）一開始就寫成正式模組並附測試，原型結束後保留，只丟棄頁面外觀 |
| 求解器被卡在後面 | 三個純 Rust crate 只需要 Rust 工具鏈與 `data/`，不必等視覺定案、原型或 Tauri 殼層 |
| （新增）整合風險太晚暴露 | 加一張 tracer-bullet 工單 13：「子代物種查詢端到端」，在殼層完成後立刻打通 Rust → IPC → 型別產生 → 兩個轉接器 → 畫面 |

純 Rust 的規則與存檔工單是「水平切片」的刻意例外：它們以 `cargo test` 完整驗證，介面層由後續垂直工單接上。

### 12.2 建議工單

| # | 標題 | 交付 | 涵蓋 | 阻擋者 |
| --- | --- | --- | --- | --- |
| 01 | 頭像管線通用化 | 行為不變的重構，77 項測試全綠 | §4.2-1 | 無 |
| 02 | 圖示資產與黃金基準匯出 | 授權白名單拆分、4 類圖示、黃金基準（含性別） | §4.2、§4.4 | 01 |
| 03 | 突變算法、資料修正與測試向量 | C# 突變算法、取得管道修正、騎乘修補、佔位符解析、突變向量、清單快照（人類核對一次） | §4.3 | 無 |
| 04 | Rust workspace、`pal-data` 與契約型別 | Cargo workspace、`GameData`、ID 型別、`PedigreeGraph`、`JobOutcome`、`ts-rs` 產生管線 | §5.1、§5.7、§3.3 | 無（需 Rust 工具鏈） |
| 05 | 物種配種與 `SpeciesGraph` | `normal_child`、黃金基準 100%、子代表與一般可達性 | §5.2、§5.10 | 02、04 |
| 06 | 突變分布 | Rust 突變算法、向量通過、突變支持集合 | §5.3 | 03、05 |
| 07 | 被動技能精確分布 | 四條被動路徑、`PassiveProfile`、單調性測試 | §5.5.1 | 04 |
| 08 | 單步：其餘素質與分性別達標率 | 潛力、頭目、`simulate`、`goal_probability`（`p_male`、`p_female`）、單步期望蛋糕數 | §5.4、§5.5、§5.6.1 | 06、07 |
| 08b | 成本模型 `CostModel` | 性別需求、「任一」結果分布、四種配對策略、累計成本、合併規則、路線排序 | §5.6 | 08 |
| 09 | 存檔核心 A | 資料表、`SaveLibrary` 目錄、開啟與自動儲存、`CreatePal` 端到端、權杖 | §6.1–§6.3 | 04 |
| 10 | 存檔核心 B | 其餘終端指令與復原重做 | §6.4 | 09 |
| 11 | 存檔核心 C | 查詢紀錄、前置設定、JSON 匯入匯出 | §6.5–§6.7 | 09 |
| 12 | Tauri 殼層與 `AppService` 骨架 | 路徑、`paldata://` 與消毒、WebView2、單一執行個體、i18n 底座、`Backend` 埠＋兩個轉接器、`EventSink`／`Clock`、Vitest | §7.1、§7.5–§7.8、§8.1、§8.4 | 04 |
| 13 | Tracer bullet：子代物種查詢端到端 | 最小 `simulate_step` → IPC → 型別 → 兩個轉接器 → 陽春頁面＋測試 | §10 | 05、12 |
| 14 | 視覺風格（代理產出） | 設計 Token 與風格規範草案、展示頁 | — | 02 |
| 14R | 視覺風格審核 | 人類拍板 | — | 14 |
| 15 | 原型 A：我的帕魯終端互動 | `palboxWorkspace` reducer（正式品質）＋可操作原型頁＋狀態機文件 | §8.7、§9.4、§9.10 | 12 |
| 15R | 原型 A 審核 | 人類拍板 | — | 14R、15 |
| 16 | 原型 B：族譜畫布與世界線地圖 | `PedigreeCanvas` 佈局與走線（正式品質）＋`WorldlineMap` 原型＋狀態機文件 | §8.8、§9.8.2、§9.10 | 12 |
| 16R | 原型 B 審核 | 人類拍板 | — | 14R、16 |
| 17 | 存檔殼層 | 新增或載入玩家、主導覽頁、導覽與離開確認、關窗流程、儲存狀態、載入與錯誤狀態 | §8.2、§9.1、§9.2、§9.11 | 09、13 |
| 18 | 物種篩選與遺傳素質表單 | `GameDataStore` 與搜尋、物種篩選器、選擇帕魯種類、帕魯圖鑑詳情、`GeneticsForm` | §8.3、§9.3.1、§9.5（圖鑑） | 13 |
| 19 | 個體篩選器與帕魯清單與圖鑑 | 個體篩選器、帕魯清單與圖鑑、直通 | §9.3.2、§9.5 | 17、18 |
| 20 | 我的帕魯終端：三區塊與編輯 | 三區塊、帕魯資訊、`PalboxPageGrid`、排序預覽、直通與視圖記憶 | §9.4.1、§9.4.2、§9.4.6、§9.4.8 | 10、15R、17、18 |
| 21 | 我的帕魯終端：多選與拖放 | 選取、拖放、垃圾桶 | §9.4.3、§9.4.4 | 20 |
| 22 | 我的帕魯終端：分頁與復原 | 分頁管理、標籤管理、復原重做介面 | §9.4.5、§9.4.7 | 21 |
| 23 | 功能 1 與查詢紀錄介面 | 即時配種模擬器、`GoalEditor`、`RecordToolbar`、`RecordLoadDialog`、`VersionDiffBanner`、查詢工作階段狀態機 | §9.7、§6.6 | 08、11、17、18 |
| 24 | `ExpansionPlanner` | 拓展規劃器 | §5.8 | 06、08b |
| 25 | 功能 2 介面 | 前置設定頁、`PageSelector`、`AppliedRecordBanner`、`JobManager`、世界線地圖頁、前置設定狀態機 | §9.6、§9.8、§7.4 | 11、16R、23、24 |
| 26 | `ConvergenceSolver` A | 最小搜尋骨架（固定性別配對）、快篩、正確性測試 | §5.9.1–§5.9.5 | 08b |
| 27 | `ConvergenceSolver` B | 預算多維帕累托、K 點挑選、性轉藥與 UUID 互斥、`任一` 狀態與先後配對候選 | §5.9.3、§5.9.4 | 26 |
| 28 | `ConvergenceSolver` C | DAG 合併與累計成本重算、兩種去重、Top-N、進度與取消 | §5.9.6、§5.9.7 | 27 |
| 29 | `ConvergenceSolver` D | 基準 fixture 與效能門檻 | §5.9.8 | 28 |
| 30 | 功能 3 介面 | 前置設定頁（`BudgetPanel`）、進度、路線結果頁、族譜頁 | §9.9 | 25、29 |
| 31 | 打包 | 打包腳本、授權檔、文件、發行冒煙清單 | §7、§11.2 | 22、25、30 |
| 31R | 實機驗收 | 人類依清單實測 | — | 31 |

- 可立即並行：01、03、04；04 完成後 07、09、12 可並行；08b 完成後 24、26 可與前端工作並行。
- 14、15、16 不互相阻擋：原型先用暫定 Token，審核時才要求套用定案風格。

### 12.3 人類審核閘門

依 `docs/agents/issue-tracker.md`，`Status:` 放在檔案頂端。每個閘門拆成兩個檔：代理工單（如 15）與審核工單（如 15R）。審核工單的狀態為 `ready-for-human`（依 `triage-labels.md`：需要開發者親自處理），內容列出要審的項目；人類拍板後改為 `resolved`。下游工單的阻擋者指向審核工單，所以「阻擋者全部 `resolved`」即可判定是否可開工。

---

## §13 介面用語表（已同步寫入 `GLOSSARY.md` 第三節）

依 D2，介面上由本專案命名的用語全部收錄為自創用語。遊戲內已有官方名稱的概念一律用官方名稱。第 2 版依審查意見調整的項目以「（第 2 版）」標示。

### 13.1 頁面與入口

| 用語 | 定義 | 開發時別稱 | 避免 |
| --- | --- | --- | --- |
| 主導覽頁 | 開啟存檔後的中樞頁，含摘要帶與 6 張入口卡片 | 首頁 | 終端主控台、Hub |
| 新增或載入玩家 | 管理玩家存檔的頁面 | — | 存檔管理、啟動頁 |
| 我的帕魯終端 | 管理玩家持有帕魯的頁面（三區塊） | 帕魯終端 | 帕魯箱 |
| 帕魯清單與圖鑑 | 左欄物種持有數、右欄個體與帕魯圖鑑的頁面 | — | 圖鑑頁 |
| 即時配種模擬器 | 單次配種的機率模擬 | 功能 1 | — |
| 帕魯拓展世界線 | 開圖鑑導向的多代拓展規劃 | 功能 2 | — |
| 鎖定世界線收束 | 指定培育目標的多代路線求解 | 功能 3 | — |
| 前置設定頁 | 功能 2、3 計算前的設定頁 | — | 設定頁 |
| 世界線地圖頁 | 功能 2 的結果頁 | 互動頁 | 類 Google Maps 互動頁 |
| 路線結果頁 | 功能 3 的路線卡片頁 | 結果頁 | — |
| 族譜頁 | 功能 3 檢視單一路線族譜的頁面 | — | 族譜互動頁 |

### 13.2 存檔與紀錄

| 用語 | 定義 | 避免 |
| --- | --- | --- |
| 玩家存檔 | 一位玩家的完整資料，一個 `.palworldline` 檔 | 存檔檔、存檔資料 |
| 查詢紀錄 | 手動儲存的功能 1／2／3 查詢內容與結果 | 查詢存檔、快照、凍結紀錄 |
| 前置設定 | 前置設定頁上的全部欄位，自動儲存 | 存檔預設預算、世界倍率設定 |
| 存檔預設（第 2 版） | 玩家存檔中已儲存的前置設定；用於「設為存檔預設」「還原為存檔預設」 | — |
| 套用紀錄模式 | 從查詢紀錄套用設定後，前置設定暫停自動儲存的狀態 | 保護模式 |
| 重現紀錄畫面／套用紀錄設定 | 讀取查詢紀錄的兩種模式 | 重現當時畫面、套用當時查詢設定 |
| 脫鉤 | 修改舊資料版本查詢紀錄的輸入後，成為新的未儲存查詢 | — |
| 儲存狀態 | 頂部顯示的自動儲存狀態 | — |

### 13.3 我的帕魯終端

| 用語 | 定義 | 避免 |
| --- | --- | --- |
| 分頁 | 我的帕魯終端中的一頁，6 欄 × 1–60 列 | 箱、Box |
| 分頁總覽／當前分頁／帕魯資訊 | 左、中、右三個區塊 | 個體編輯 |
| 遺傳素質 | 性別、被動技能、潛力值、頭目帕魯（第 3 版：v1 不含主動技能） | 遺傳變因、基因 |
| 自訂名稱 | 玩家替個體取的名字 | 暱稱 |
| 自訂標籤 | 玩家自建、可上色的分類標籤 | — |
| 最愛 | 個體或路線卡片上的收藏標記 | 愛心 |
| 排序預覽 | 暫時以指定欄位排序、尚未寫入的狀態 | — |
| 跨分頁緊密排列 | 依順序移除所有分頁中的空格 | — |
| 查看其他分頁／移動到其他分頁（第 2 版改名） | 當前分頁左緣的按鈕；拖曳時變成投放區 | 查看其他頁面、移動到其他頁面 |
| 選取域 | 目前多選作用在分頁或帕魯 | — |

### 13.4 篩選

| 用語 | 定義 | 避免 |
| --- | --- | --- |
| 物種篩選器 | 依物種資料篩選 | 第一層篩選 |
| 個體篩選器 | 依持有個體的遺傳素質與自訂標籤篩選 | 第二層篩選 |
| 選擇帕魯種類 | 物種選擇對話框 | 選種窗 |
| 從我的帕魯終端套用 | 從持有個體深拷貝遺傳素質的對話框 | 套用個體彈窗 |
| 參與分頁（第 2 版） | 前置設定中，起始親代取自哪些分頁 | 勾選分頁 |

### 13.5 配種規劃

| 用語 | 定義 | 避免 |
| --- | --- | --- |
| 起始親代 | 路線中直接取自玩家持有的個體（第 0 代） | 第 0 層 |
| 世代、世代數 | 起始親代為第 0 代，子代為雙親較大世代 + 1 | 層 |
| 世代上限（第 2 版） | 前置設定中允許的最大世代數 | — |
| 中間代個體（第 2 版） | 路線中由配種產出、還要再當親代的個體 | 中繼個體 |
| 中繼帕魯 | 功能 2 中已持有、但路線需要重新配種的物種 | 中繼、橋樑 |
| 聯動帕魯（第 2 版） | 未登錄帕魯圖鑑的 11 隻合作物種 | — |
| 培育目標 | 希望子代達成的條件 | 目標門檻、達標條件、遺傳目標 |
| 一般子代／突變帕魯蛋（第 2 版） | 功能 1 培育目標的兩個分支 | 正常子代、正常分支 |
| 非目標被動（第 2 版） | 不在培育目標中的被動技能 | 雜質 |
| 突變限定被動（第 2 版；第 3 版更正） | 新產生時只會出現在突變帕魯蛋上的 5 項被動；親代已持有時一般配種也能遺傳 | — |
| 達標率 | 單顆蛋達成培育目標的機率 | 聯合達標率、機率（作為欄位名時） |
| 期望蛋糕數（第 3 版改定義） | 從起始親代累計到配出該個體，平均需要放入的蛋糕數（＝配種輪數）；路線的期望蛋糕數＝目標節點的累計值。功能 1 的雙親都已持有，等於單步值 | 期望時間、期望波數、單步期望蛋糕數（作為介面欄位時） |
| 性別需求（第 3 版） | 族譜節點要取得的性別：♂、♀、♂/♀（任一）、♂＋♀（各需一隻）、與「X」相反 | 性別條件 |
| 先後配對（第 3 版） | 先配出不限性別的一方，再依它的性別配出相反性別的另一方 | — |
| 族譜／族譜檢視／全覽（第 2 版加入全覽） | 親子關係圖；世界線地圖中展開單一族譜的狀態；未展開時的整體檢視 | 期望族譜、配種樹、聚合態 |
| 配種步驟／配種步驟卡 | 一次配種；族譜上的固定 2 行小卡（第 3 版：蛋糕與帕魯蛋縮圖＋分性別達標率，只顯示固定資訊） | 交合點、交合點卡片 |
| 路線／路線卡片 | 功能 3 的一個解；路線結果頁的卡片 | 方案、Block 卡片 |
| 完成標記 | 族譜節點上的「已完成」勾選，不影響計算 | 勾勾、打勾 |
| 一般區／突變區 | 世界線地圖上的兩個區域 | 左側正常區、右側虛線框 |
| 本步突變／上游突變 | 節點由這一步或更上游的突然變異產出 | — |
| 當前仍無法配種出的帕魯（第 2 版） | 世界線地圖上的清單按鈕，分兩組 | — |
| 無法配種取得／條件不足 | 上述清單的兩組 | 機制限定無法配種、暫時不可達 |

（第 1 版的「期望產蛋數／期望孵化數」已從介面移除，改為突變分支的「需孵化的突變帕魯蛋數」，不另立用語。第 3 版依 D12 刪除「Lv 1 習得」「強制配種遺傳」兩個用語。）

---

## §14 待決事項與風險

### 14.1 需要使用者確認

第一輪 Q1–Q11、第二輪 Q12、Q13 與第三輪 Q14、Q16 已定案，結果見 §0.1b（D11–D21）。Q15 延後到 D20 研究後決定。

| # | 問題 | 暫定 |
| --- | --- | --- |
| Q15 | 研究 R1 證實「隨機新增偶爾跳過」，且可依隨機池順序精確計算。要在被動計算中重現嗎？ | 延後（D20）：先確認新的拆包方式能否取得隨機池順序 |

### 14.2 需要同步調整的既有文件

- （已處理）`AGENTS.md` 與 `docs/agents/domain.md`：自創用語只限 `GLOSSARY.md` 第三節已收錄者。
- （已處理）`GLOSSARY.md` 第三節依 §13 第 2 版更新；第 3 版再同步性別需求、先後配對、期望蛋糕數新定義，並刪除主動技能相關用語。
- ADR-0003 的「上次預算與世界倍率設定」改為「前置設定」；不再有世界倍率（孵化時間）設定。建議同時記錄「`SaveLibrary` 不長期持有連線、以工作階段權杖防止多程式寫入」。
- 舊 spec 與 18 張工單已歸檔到 `.archive/scratch/pal-worldline-app/`（本機，不進版控），將依本藍圖整份重寫。

### 14.3 已知風險

| 風險 | 影響 | 緩解 |
| --- | --- | --- |
| 突變算法依賴 palcalc 的組語研究 | 若有誤，突變相關機率全錯 | 獨立測試向量、C# 與 Rust 雙實作互相驗證、清單快照人類核對 |
| `Cake05` 格位順序是假設（繼承在前、補位在後） | 只影響「突變＋特製蛋糕」被動機率 | 寫成單一函式並在研究文件補證據；若不符只改一處 |
| 假設所有被動都能經由配種遺傳（含傳說、世界樹、`Rare`） | 若某些被動不可遺傳，功能 3 會給出不可行路線 | 工單 03 查證；若有例外，於資料加旗標並在快篩排除 |
| `guaranteesAlpha` 是拆包工具寫入的常數，研究文件說只在「目標物種有頭目形態」時成立 | 突變分支的頭目機率可能偏高 | 工單 03 查證是否所有物種都有頭目形態 |
| 不重現遊戲「隨機新增跳過」小錯誤 | 隨機新增機率比實機略高（最高約 1.6%／3.9%） | 文件與介面說明為已知差異 |
| `ConvergenceSolver` 為啟發式 | 可能漏掉更好的路線 | 介面只稱「路線」；基準 Fixture 追蹤回歸 |
| 預算以期望值檢查 | 實際可能不夠用 | 耗材一律寫「期望」，提示框說明 |
| `ExpansionPlanner` 以樹狀成本挑路線 | 期望蛋糕數只是近似最少 | 顯示合併後由 `CostModel` 重算的實際成本 |
| 先後配對只取每個 `任一` 狀態最便宜的一種取得方式，也不模擬臨場改變策略 | 期望蛋糕數是近似值，且偏保守（不低估） | 規則集中在 `CostModel`；測試以蒙地卡羅基準鎖定公式 |
| `任一` 與 `♂`／`♀` 需求的相同節點不合併 | 族譜可能出現兩個看似相同的節點，成本重複計算（保守） | 介面提示框說明；日後如要合併只改 `CostModel` 的合併規則 |
| v1 不含主動技能（D12） | 玩家無法規劃技能遺傳 | 研究 R5 已查明遺傳池只看已裝備的 3 格；日後納入時以該報告為準 |
| v1 只模擬配種牧場 | 古代文明配種器每輪消耗幾個蛋糕尚未查明（研究 R4）；笑魘貓夥伴技能多出的蛋是複本，不是獨立嘗試 | 介面註明以配種牧場為準 |
| 雙親重複持有的被動是否加權 | 研究 R1：GameWith 說會、PalCalc 說先去重；本模型採去重 | 規則集中在被動模組一處 |
| 突變帕魯蛋的性別決定方式未查明（研究 R2） | 本模型以突變後物種的雄性機率計算 | 待實測 |

---

## 附錄 A：第 1 版審查紀錄

三個子代理分別審查：甲＝架構與深模組（24 項）、乙＝對照資料與原始碼的邏輯查核（20 項）、丙＝UI／UX（20 項）與用語（30 項）。下表依主題彙整處理結果。

| 主題 | 來源 | 處理 | 位置 |
| --- | --- | --- | --- |
| S5 邏輯無測試接縫 | 甲 1 | 採納：新增 `pal-app`／`AppService`，注入 `EventSink`、`Clock` | §3、§7.1 |
| 目錄與工作階段接縫切錯（改名清空復原堆疊、匯出踢出存檔） | 甲 2、乙 16、丙 UX17 | 採納：合併為 `SaveLibrary` | §6.1 |
| 求解器抽象狀態塞不進單步介面；「不限非目標被動」寫法會高估；保證寫錯 | 甲 3、乙 1、5、9 | 採納：`PassiveProfile`、`4 − |S|`、最差類別、保證改為保守 | §5.4、§5.9 |
| 過濾未知 ID 會高估機率 | 乙 2 | 採納：改為保守佔位，不刪除 | §5.4、§5.10 |
| 拓展 DP 在 `best[h]` 內比世代數，成本不必要變差 | 乙 3 | 採納 | §5.8 步驟 1 |
| 目標不限性別、突變中間代要帶性別 | 乙 6 | 採納 | §5.8 步驟 4、6 |
| 快篩沿用拓展可達性會誤殺（同種配對） | 乙 4 | 採納：`SpeciesGraph` 純可達性 | §5.9.1、§5.10 |
| `Cake05` 補滿規則與格位順序 | 乙 7 | 採納；格位順序列為風險 | §5.5.1、§14.3 |
| UUID 性轉衝突無法表達、性轉藥重複計數 | 甲 12、乙 8 | 採納：狀態值帶 UUID 集合，依 UUID 計數 | §5.9.3、§5.9.4 |
| K 點挑選會丟掉省稀缺蛋糕的點 | 乙 14 | 採納：兼顧各蛋糕最小用量 | §5.9.4 |
| 「拓撲」兩種意思 | 乙 15 | 採納：完整拓撲與多樣性鍵分開定義 | §5.9.6 |
| 取消保證、時鐘、確定性 | 甲 23、乙 13 | 採納 | §5.9.7、§5.10 |
| 取消有三種表示 | 甲 24 | 採納：統一 `JobOutcome` | §5.9 |
| 跨語言型別散彈修改、記憶體轉接器重寫語意 | 甲 4 | 採納：`ts-rs`；轉接器變薄，以錄製情境做契約測試 | §3.3、§8.4 |
| 突變算式在 JSON 發明小語言、測試向量不獨立 | 甲 7 | 採納：參數＋`algorithmId`、獨立向量 | §4.3 |
| 可達性三處重算 | 甲 8 | 採納：`SpeciesGraph` | §5.10 |
| 技能分類規則前後端重複；類別不全 | 甲 9、乙 12 | 採納：`describe_goal`；五類 | §5.4、§5.5.4 |
| `NodeId` 雜湊不穩定、缺 `route_id`、`pal_ref` 雙義 | 甲 10 | 採納：BLAKE3、`route_id`、`OwnedRef` | §5.7 |
| `High12` 對應不明、權重寫死 | 甲 11、乙 19 | 採納（已驗證 `High12` = 隨機池權重 5 的 12 項） | §4.5、§5.5.1 |
| 衝突修復模糊 | 甲 13 | 採納：確定性演算法 | §5.8 步驟 8 |
| `PalboxWorkspace` 測試繞過介面 | 甲 14 | 採納：單一 reducer 接縫 | §8.7 |
| 畫布模式旗標 | 甲 15 | 採納：`PedigreeCanvas` 與 `WorldlineMap` 分開 | §8.8 |
| 靜態資料不在埠內 | 甲 16 | 採納：`loadStaticData()` | §8.3、§8.4 |
| payload 擁有權 | 甲 17 | 採納：前端擁有、Rust 不透明 | §6.6 |
| 審核閘門狀態語意 | 甲 18 | 採納：拆成 R 工單 | §12.3 |
| 工單過大、水平切片、阻擋過多、缺涵蓋對照 | 甲 5、6、19、20、22 | 採納：重新拆分（含 tracer bullet、prefactor、涵蓋欄） | §12 |
| 未收錄自創用語、與 GLOSSARY 不一致的用詞 | 甲 21、丙用語 1–30 | 採納：改用語並更新 GLOSSARY；「HP」改「生命值」、「坐騎」改「騎乘」、「覆寫」改「覆蓋」、「自動存檔」改「自動儲存」等 | 全文、§13 |
| 最小視窗在 150% 縮放筆電放不下 | 丙 UX1 | 列為 Q10 | §14.1 |
| 套用紀錄模式與「開始計算」、結果頁往返 | 丙 UX2 | 採納：引入工作流狀態 | §8.2、§9.6 |
| 讀取紀錄三層對話框 | 丙 UX3 | 採納：先選紀錄再確認，文案依情境 | §8.2 |
| 族譜頁缺執行資訊 | 丙 UX4 | 採納：定義詳情浮動框內容 | §9.9.3 |
| 每次回前置設定都要確認 | 丙 UX5 | 採納：工作流內 `←` 不確認；功能 2 新結果不算未儲存 | §8.2 |
| 關窗逾時與確認框重疊 | 丙 UX6 | 採納：`ack_close_request` | §7.7 |
| 舊工單細節遺失（潛力拉條合併、更換物種清技能等 9 項） | 丙 UX7 | 採納：全部補回 | §6.4、§9.1、§9.4、§8.8 |
| 排序預覽缺出口、`Ctrl+Z` 一鍵兩事 | 丙 UX8 | 採納 | §9.4.6、§9.4.7 |
| 耗材徽章寫法、雙性別步驟卡 | 丙 UX9、10 | 採納 | §5.6.5、§9.8.2 |
| 排序寫死 | 丙 UX11 | 部分採納：加切換鈕；預設仍待 Q2 | §9.9.2 |
| 多選時右區塊、`Shift` 錨點 | 丙 UX12 | 採納 | §9.4.1、§9.4.3 |
| 直通後回不去 | 丙 UX13 | 採納：視圖記憶＋返回鈕 | §8.2、§9.4.8 |
| `Esc` 兩種畫面語意不同 | 丙 UX14 | 採納：先關浮動框 | §8.2 |
| 功能 2 完成標記共用範圍 | 丙 UX15 | 採納：以物種為鍵 | §5.7 |
| 紀錄工具列不一致 | 丙 UX16 | 採納：統一 `RecordToolbar`／`RecordLoadDialog` | §8.6 |
| 載入與錯誤狀態缺漏 | 丙 UX18 | 採納：狀態表 | §9.11 |
| 功能 3 計算中與中止後 | 丙 UX19 | 採納 | §9.9.1 |
| 低優先雜項（拖放例外、標籤刪除確認、減少動態效果、`Ctrl+Shift+Z`、功能 3 防呆、功能 1 結果置頂、性轉藥提示、地圖搜尋） | 丙 UX20 | 採納 | §8.2、§9.4、§9.6、§9.7、§9.8、§9.9 |
| 寬螢幕三區塊並列 | 丙 UX20 | **不採納**：v1 維持兩區塊滑動，避免增加版面狀態；列為日後改善 | — |
| 期望孵化數口徑與意義 | 乙 11、丙疑點 | 採納：一般分支不再顯示；突變分支顯示「需孵化的突變帕魯蛋數」 | §5.6.1、§9.7 |
| 黃金基準大小與列方向 | 乙 20 | 採納 | §4.4 |
| 總計缺突變次數 | 乙 18 | 採納 | §5.6.2、§5.7 |
| 復原時過濾已刪標籤範圍、自動擴回列數不會發生 | 乙 17、乙疑點 | 採納 | §6.4 |
| 最後修改時間被權杖寫入影響、唯讀位置 | 甲疑點 8 | 採納：`last_saved_at`、`NotWritable` | §6.1、§6.2 |
| 25／33 與 143 是需求還是觀察值 | 甲疑點 16 | 採納：清單快照、人類核對一次 | §4.3 |
| 傳說等被動可否遺傳、`guaranteesAlpha` 常數、`Cake05` 格位 | 乙疑點 | 列為風險，由工單 03 查證 | §14.3 |
| 餵技能果實、0 招裝備、性轉藥差異、最小視窗 | 乙／丙疑點 | 列為 Q5、Q9、Q10、Q11 | §14.1 |

---

## 附錄 B：第 3 版異動摘要（使用者回覆 Q1–Q11）

| 決策 | 主要異動 | 位置 |
| --- | --- | --- |
| D11 性別配對與累計成本 | 新增 `CostModel` 深模組；步驟需求四種公式；「任一」性別結果分布；四種配對策略（固定指派 ×2、先後配對 ×2），性別固定的一方存在時只剩固定指派；期望蛋糕數改為累計值，逐步驟相加不分攤；合併規則只留兩條；`PedigreeNode` 加 `cumulative`、性別需求加 `OppositeOf`；`BreedingStepView` 改為 `egg_icon`、`p_male`、`p_female`，刪除 `p_hit`、`gender_split`、`expected_cakes`；`ExpansionPlanner` 狀態擴為四種性別需求；`ConvergenceSolver` 加 `任一` 狀態與先後配對候選；配種步驟卡改為 `[蛋糕縮圖] [帕魯蛋縮圖]`／`♂ p%．♀ q%` | §3.3、§5.4、§5.6、§5.7、§5.8、§5.9、§9.8.2、§9.9.3、§12、§13 |
| D12 移除主動技能 | 刪除 `ActiveProfile`、`StepGoal.actives`、`describe_goal`、`selectable_skills`、技能狀態鍵與事件、兩條快篩、`actives_json` 欄位、技能篩選、表單技能欄、圖鑑技能表、相關 IPC 與用語；工單 18 不再依賴 08 | §4.5、§5.1、§5.3–§5.5、§5.9、§6、§7.2、§8.6、§9 |
| D13 期望蛋糕數優先 | 排序與切換鈕順序、路線卡片與進度面板的欄位順序 | §5.6.6、§9.9 |
| D14 前置設定與查詢紀錄 | 寫入矩陣與紀錄內容寫明「當次全部查詢參數」 | §6.5、§6.6、§9.6 |
| D15 只留帕魯性轉藥開關 | 刪除帕魯手術台解鎖欄位、`surgery_unlocked`、`pal_surgery_table` 圖示鍵 | §4.2、§5.9、§8.6、§9.6 |
| D16 最小客戶區 | 1280×640 | §7.7 |
| D17 功能 2 改挑期望蛋糕數最少 | `best[max_generation]`、全覽依實際世代分列、保證改寫 | §5.8、§9.8.2 |
| D18 帕魯蛋縮圖 | `BreedingStepView.egg` 改為 `EggVisual`（10 種圖示＋大小）；步驟卡第 1 行加蛋大小 | §4.2、§5.7、§14.1 |

---

## 附錄 C：機制研究摘要（2026-11-24，5 份報告）

報告位於 `docs/research/palworld-mech-*.md`，證據等級 A＝拆包資料、B＝執行檔反射名稱或同版本反組譯、C＝多個社群一致、D＝推論。

| 報告 | 與本藍圖一致的結論 | 改動本藍圖的結論 | 待決 |
| --- | --- | --- | --- |
| R1 被動 `palworld-mech-passives.md` | 隨機池 85 項、權重 100／5、總權重 7,360（A）；突變＋特製蛋糕格位順序成立，先抽彩虹再抽突變限定（B）；天生被動不附加到子代 | 所有被動都能經由配種遺傳，含傳說、世界樹、突襲頭目專屬與突變限定（B＋C）→ 更正 GLOSSARY「突變限定被動」 | Q15 隨機新增跳過；重複被動是否加權（風險） |
| R2 性別 `palworld-mech-gender.md` | 子代性別只看子代物種雄性機率，299 種皆兩性，10%–90%（A／D）；性別限定組合只有闇巫貓 × 焰巫狐 2 列（A） | 帕魯性轉藥只能在帕魯手術台、對隊伍帕魯使用，每次 1 個、0 金幣，未見冷卻（A）；不影響計算 | 突變帕魯蛋的性別決定方式（風險） |
| R3 物種與突變 `palworld-mech-species-mutation.md` | 繁殖力平均無條件進位取最近值（A／D）；突變 1%、豪華蔬菜蛋糕 3%（A）；可被突變配出 143 種，與 PalDB 一致 | 沒有獨立的同種規則，奧滄鯨與花冠葉泥泥 2 個例外 → 依 D19 兩者都不會出現，§5.2、§5.8 已改 | 已定案（D19） |
| R4 牧場與帕魯蛋 `palworld-mech-farm-eggs.md` | 一個蛋糕產一輪、蔬菜蛋糕 2 顆（A＋B＋C）；每顆蛋各自判定突變（C） | 伺服器沒有圖示像素；本機遊戲客戶端可解出 10 張 256×256 帕魯蛋圖示（A） | 圖示已定案（D21）；古代文明配種器（風險） |
| R5 其他素質 `palworld-mech-inheritance-traits.md` | 潛力值模型與 §5.5.2 完全一致（生命值繼承 2/3、攻擊與防禦各 5/9、三項全繼承 5/18）；等級、階級、帕魯之魂、信賴度、幸運帕魯身分都不遺傳 | 主動技能遺傳池只看已裝備 3 格（A＋官方公告）→ 記入風險，供日後納入主動技能時使用 | 已裝備技能能否卸到 0 招（v1 不需要） |
