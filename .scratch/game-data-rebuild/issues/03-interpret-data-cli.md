Status: resolved
Type: task

# 03: 資料解讀指令

**What to build:** 擴增拆包工具，提供**一個 CLI 指令**，讀取 `.cache/` 的第一手檔案，解讀出 app 需要的全部帕魯與道具相關資料與縮圖，輸出到 `data/`：

- 格式限 CSV、JSON、PNG、JPG、WebP，可附 Markdown 說明檔描述每個檔案的欄位與來源；
- 範圍以藍圖 §4.5 資料契約與 §8.3 圖鑑篩選需求為準（主動技能不解讀，D12）；圖示涵蓋帕魯頭像、道具（含 9 種屬性蛋與突變帕魯蛋）、屬性、工作適應性與 §4.2 `ui` 鍵表；
- 每個產出都能追溯到第一手檔案的路徑；
- 產出前通過驗證閘門（必填欄位、主鍵唯一、跨表參照、三語覆蓋、與上一版相比筆數不驟降），全部通過才原子替換 `data/`。

完成後：舊 `data/palworld/` 搬進 `.archive/`；撰寫新的資料來源 ADR 取代 ADR-0001；`docs/research/palworld-data-sources.md` 歸檔；應用程式版權聲明的文字定稿（D21）。

**Blocked by:** 01, 02

## 驗收條件

- [x] 單一指令從 `.cache/` 產出完整 `data/`，不讀取網路
- [x] 產出與舊 `data/palworld/` 逐欄比對，差異逐條列在說明檔或工單留言中
- [x] 圖示覆蓋率 100%，缺漏即驗證失敗
- [x] 驗證閘門失敗時不覆蓋既有 `data/`
- [x] 離線夾具測試涵蓋解讀規則與驗證閘門；在 macOS 上對實際 `.cache/` 跑過一次
- [x] 新 ADR 已寫入 `docs/adr/`，ADR-0001 狀態改為被取代
- [x] 舊資料已歸檔，`.archive/README.md` 已更新

## Comments

- **2026-12-14（Claude，分流為 ready-for-agent）**：開工前定案以下事項：
  - **輸入**：只讀 `.cache/`，也就是工單 02 `unpack` 的產出。工單 02 留言的「留給工單 03」各點都要處理：
    - 原始匯出是 CUE4Parse 格式。
    - 圖示對應表的鍵名要以不分大小寫比對。
    - 屬性與工作適應性的圖示編號，要對 `EPalElementType`、`EPalWorkSuitability` 逐一核對。
  - **輸出位置與格式**：照舊輸出到 `data/palworld/`，app 與 ADR-0004 都依賴這個路徑。檔案種類與欄位以現行 `data/palworld/` 為基準，`pal-data` 依賴的欄位見藍圖 §4.5。
    - 可以新增欄位或修正欄位的值。改變既有欄位語意或刪除欄位時，要在 `manifest.json` 提升 `schemaVersion` 並在說明檔列出。
    - 來源欄位改成記錄第一手版本（遊戲版本與輸入檔 SHA-256），不再記錄 SteamCMD 的 Build ID。
  - **舊資料歸檔**：歸檔指的是把舊的 `data/palworld/` 複製到本機 `.archive/`，並在 `.archive/README.md` 記錄。git 歷史本身也保有舊版本。
  - **範圍**：本工單只負責「解讀」，規則推導仍沿用現行程式（可行性報告 §8.2：`BreedingSolver` 與 PalCalc 黃金基準驗證都沿用到工單 04）。藍圖 §4.3 的資料修正中：
    - **要做**：取得管道修正（§4.3-2，包含花冠葉泥泥被原種遮蔽、`NightLady`／`Yakushima*` 的錯誤 `breeding_unique`）、描述佔位符解析（§4.3-4，三語零殘留 `{...}`）。這兩項是解讀錯誤。
    - **不做**：突變測試向量與黃金基準匯出（§4.3-1、§4.4）屬於規則，留給工單 04。奧滄鯨騎乘補值（§4.3-3）是手工補資料，與「資料只由拆包產生」衝突，記為工單 05／06 的待查項。
    - `breeding.rules.sameSpeciesProducesSelf`（研究 R3：遊戲沒有這條獨立規則）：檢查 `DT_PalCombiUnique` 的 7 列同種自配後，修正或移除，並在說明檔交代。
  - **圖示**：
    - 範圍：帕魯頭像、道具（含 9 種屬性蛋與突變帕魯蛋）、屬性、工作適應性，以及藍圖 §4.2 的 `ui` 鍵表（`breeding_farm`、`alpha`、`lucky`、`nocturnal`、`gender_male`、`gender_female`、`mutation`）。
    - 一律從 `.cache/` 的遊戲貼圖產生，不自繪，也不取自網路。`ui` 鍵在遊戲裡找不到對應貼圖時，先回報，不要自行補圖。
    - **花冠葉泥泥（`PlantSlime_Flower`）的頭像（維護者 2026-12-14 決定）**：暫時退回原種葉泥泥（`PlantSlime`）的頭像。在說明檔標為已知缺口，待維護者在遊戲中查證；`T_PlantSlime_Skin001_icon_normal` 不採用。驗證閘門以明確的例外清單處理這一筆，不能放寬覆蓋率規則本身。
  - **舊指令移除**：新的解讀指令能產生完整 `data/` 後，移除舊的 `sync`、`extract`、`probe`、`Steam/*` 與 `palcalc` 頭像來源，README 同步更新。
  - **ADR 與版權聲明**：
    - 新 ADR 寫明：資料來源是維護者持有的 Steam 版遊戲本體與 Windows 版專用伺服器；圖示取自用戶端；以 D21 的著作權立場取代 ADR-0001。ADR-0001 的狀態改為被新 ADR 取代。
    - 版權聲明的文字由代理起草，放在新 ADR 或 `data/palworld/` 的說明檔，經維護者審核後才算定稿。

- **2026-12-14（Claude，實作紀錄）**：分支 `feat/03-interpret-data`（未 push、未合併）。驗收條件全部達成，分流定案沒有偏離。

  **做了什麼**
  - `Interpret/CachedPakJsonReader`：把 `.cache/server-pak/` 的 CUE4Parse JSON 當成資料表讀取來源，記錄讀過的每個檔案與 SHA-256。
  - 取得管道修正（§4.3-2）：`breeding_unique` 不再標在「子代是親代之一」的組合；`breeding_standard`、`breeding_mutation` 改為枚舉全部親代組合後才標記。實跑結果與研究 R3 的表完全一致（一般配種 183 種、突然變異 143 種）。
  - 佔位符解析（§4.3-4）：代入規則來自伺服器執行檔的反組譯（`0x14318D5A0`、`0x1431B9220`、`0x1431B9440`）。夥伴技能新增 `descriptionByRank`（0★～4★）。驗證閘門會擋下三語中任何殘留的 `{...}`。
  - `breeding.rules.sameSpeciesProducesSelf` 已刪除。查 `DT_PalCombiUnique` 後，有效 250 列中有 114 列是同種自配，同種的結果都由特殊組合與一般公式導出，遊戲沒有這條獨立規則。`schemaVersion` 升為 2.0.0。
  - 圖示（`Assets/GameIcons.cs`）：帕魯、道具、屬性、工作適應性、`ui` 五類，全部取自 `.cache/client-pak/textures/`。屬性與工作適應性的編號逐張目視核對 `EPalElementType` 與 `EPalWorkSuitability`。`ui` 七個鍵都在遊戲裡找到貼圖。花冠葉泥泥依決定暫用葉泥泥頭像，並列入例外清單。
  - 驗證閘門：五類圖示覆蓋率都必須 100%，沒有多餘的圖。另檢查 WebP 格式與尺寸、來源貼圖是否有紀錄，以及借用貼圖是否只出現在例外清單。
  - `interpret` 指令（`Interpret/InterpretRunner.cs`）：只讀 `.cache/`。遊戲版本與 unpack 紀錄不一致時拒絕執行；閘門失敗時不動既有 `data/`。`manifest.json` 新增 `firstHand`，內容是遊戲版本、四個輸入檔的 SHA-256 與 `.cache/` 檔案總指紋。
  - 已移除 `sync`、`extract`、`probe`、`build-id`、`download`、`Steam/*`、PalCalc／目錄／用戶端頭像來源，以及 ADR-0001 的授權白名單與文字補齊來源。`PlatformInfo` 搬到 `Common/`，README 已改寫。
  - ADR-0005 已寫好，ADR-0001 改為 superseded。三語版權聲明草稿放在 ADR-0005，**待維護者審核**。
  - `data/palworld/README.md` 說明檔：涵蓋來源、追溯方式、各檔欄位、圖示、2.0.0 的變更與已知缺口。
  - 歸檔：舊 `data/palworld/` 複製到本機 `.archive/data/palworld/`；`docs/research/palworld-data-sources.md` 移到 `.archive/docs/research/` 並從 git 刪除；建立 `.archive/README.md`。

  **實跑結果（macOS，遊戲 1.0.5.102999）**
  - `interpret` 耗時 2.0 秒，讀取 `.cache/` 檔案 920 個（資料表 412、貼圖 508）。重跑一次的產出逐位元組相同，只有 `extractedAtUtc` 不同。
  - 筆數：pals 299、uniqueCombos 250、passives 115、activeSkills 320、partnerSkills 299、items 449、labResearch 168、l10n 三語各 1704，都與舊版相同。
  - 圖示：pals 299／299、items 181／181、elements 9／9、work 12／12、ui 7／7，WebP 合計 2,266,976 bytes，最長邊 128 px，全部由 Git LFS 追蹤（`git lfs ls-files` 共 655 個檔案）。
  - `dotnet test tools/PalworldExtractor/PalworldExtractor.sln`：142 項全綠。比之前少，是因為移除指令時連同 Steam、probe、sync 與舊頭像來源的測試一併刪除。

  **與舊 `data/palworld/` 的逐欄差異**（比對腳本把各模組以 `id` 為鍵逐欄展開；沒列出的欄位完全相同）

  | 檔案與欄位 | 差異筆數 | 原因 |
  | --- | --- | --- |
  | `pals.json` `acquisition.sources` | 125 隻 | 取得管道修正：`breeding_mutation` −118（舊版幾乎每種都標）、`breeding_unique` −7（`NightLady` 與 6 隻 `Yakushima*`，它們只出現在子代是親代之一的組合）、`breeding_standard` −1（`PlantSlime_Flower` 被原種遮蔽）。有 8 隻因此失去全部配種標籤，但都還有其他取得管道。沒有新增任何標籤 |
  | `breeding.json` `rules.sameSpeciesProducesSelf` | 刪除 | 見上 |
  | `l10n/*.json` `partnerSkills.*.description` | 每語系 280 | `{ReferenceMsgId_*}`、`{Passive*_EffectValue*}` 等佔位符改為 0★ 的實際文字與數值 |
  | `l10n/*.json` `passives.*.description` | 每語系 75 | `{EffectValueN}` 代入數值 |
  | `l10n/*.json` `partnerSkills.*.descriptionByRank` | 每語系 +299 | 新欄位 |
  | `l10n/*.json` `source` | 3 | 來源說明改為第一手拆包 |
  | `manifest.json` | — | `schemaVersion` 1.0.0→2.0.0；刪除 `buildId`、`usedUsmap`、`assets.palIcons`、`counts.palIcons`；新增 `firstHand`、`assets.icons.*`、`counts["icons.*"]`；`source` 與 `localizationSources.*` 改文字；`extractedAtUtc` 與四個模組（pals、breeding、三語 l10n）的 SHA-256 隨內容改變 |
  | `assets/pals/*.webp` | 299 | PalCalc 頭像改為遊戲本體貼圖，檔名集合完全相同 |
  | `assets/{items,elements,work,ui}/`、`assets/sources.json` | 新增 | 新圖示類別與來源紀錄 |

  `l10n` 的變動全部是舊文字原本就含 `{` 的條目，沒有其他文字被改動。

  **已知缺口**（詳見說明檔）
  - 花冠葉泥泥頭像暫用葉泥泥的頭像，待維護者在遊戲中查證。
  - 被動技能說明直接代入原始效果值（證據 D）。`CoolTimeReduction_Down_1`「主動技能的冷卻時間延長-15%」與 `SalePrice_Down_1`「交易價格惡化-10%」疑似重複負號，待實機核對。
  - 奧滄鯨騎乘依定案不手工補值，記為工單 05／06 的待查項。

  **留給工單 04**
  - `Breeding/BreedingSolver.cs` 仍寫死「同種配種得同種」這一步（第 95 行附近）。`sameSpeciesProducesSelf` 已從資料移除，所以 `verify-breeding` 目前仍與 PalCalc 一致；但依研究 R3，奧滄鯨與花冠葉泥泥是例外，工單 04 要以遊戲規則重寫。
  - `verify-breeding` 的 PalCalc 黃金基準需要下載（`--golden` 未給時），這是工具中唯一連網的地方。突變測試向量與黃金基準匯出（§4.3-1、§4.4）由工單 04 處理。
  - `Probe/IAssetArchiveReader` 還留著 `UsedUsmap`、`UsmapPath`、`InspectTexture`、`InspectLocres` 等探測用成員，目前只有 `unpack` 與測試替身會實作。可以等工單 04 調整讀取介面時一併整理。
- **2026-12-14（Claude，結案）**：專案負責人審查通過，分支已快轉合併到 `main`。審查時以新舊 `pals.json` 比對，可由突變取得 143 種、無法配種取得 33 隻，與研究 R3 一致。版權聲明由維護者定稿：繁中、英、日三語各保留兩句，內容是「非官方、與 Pocketpair 無關」與「著作權屬於 Pocketpair」，刪除描述拆包來源的那一句。定稿文字見 ADR-0005。
