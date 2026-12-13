Status: ready-for-agent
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

- [ ] 單一指令從 `.cache/` 產出完整 `data/`，不讀取網路
- [ ] 產出與舊 `data/palworld/` 逐欄比對，差異逐條列在說明檔或工單留言中
- [ ] 圖示覆蓋率 100%，缺漏即驗證失敗
- [ ] 驗證閘門失敗時不覆蓋既有 `data/`
- [ ] 離線夾具測試涵蓋解讀規則與驗證閘門；在 macOS 上對實際 `.cache/` 跑過一次
- [ ] 新 ADR 已寫入 `docs/adr/`，ADR-0001 狀態改為被取代
- [ ] 舊資料已歸檔，`.archive/README.md` 已更新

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
