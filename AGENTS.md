## 語言與溝通規範

- 所有對話回覆與專案文件（包含規格書、工單、詞彙表與 ADR）皆使用**台灣繁體中文**撰寫。

### 領域名詞分級與選詞原則

- 專案內所有領域名詞須明確區分為三級：**官方原文術語**、**主流社群術語**與**自創用語**（分類紀錄於根目錄 `GLOSSARY.md`）。
- 一律遵守：**官方原文術語為第一優先**（以實機拆包取得之《幻獸帕魯》繁體中文文字表為唯一基準）、**主流社群術語為第二優先**（僅用於遊戲介面未正式命名之隱藏機制或類別統稱，採台灣繁中社群與 Paldb 繁中版最廣泛流通說法）、**避免自創用語**。
- 自創用語只限 `GLOSSARY.md` 第三節已收錄者（專案名稱、核心模型「**配種世界線**」與應用程式介面用語）；需要新用語時須先收錄，不得在文件或程式中直接使用未收錄的自創詞。

## 本機專用資料夾（不進版控）

- `.archive/`：已過時或被取代的規劃與研究資料，**不是現行規格**，不得當作設計依據；歸檔紀錄見 `.archive/README.md`。
- 遊戲檔案（`Palworld`、`PalServer`、`PalworldModUploader` 三個資料夾）：路徑由根目錄 `game-paths.local.json` 設定（範本 `game-paths.example.json`），通常是網路共享的掛載點，一律只讀不寫。未設定時預設讀 `.game/client/`、`.game/server/`。

## 開發平台

- **macOS 為主要開發環境**，Windows 也必須能執行；TDD 與驗收在 macOS 上完成即可。Windows 上的實機確認只針對完成的 GUI app，由維護者操作；拆包與研究工具不另做 Windows 確認。
- 程式不得寫死路徑分隔符、磁碟代號或大小寫；外部工具依平台解析。
- 遊戲本體與專用伺服器只能在 Windows 上執行。本專案不使用 UE4SS，也不做遊戲內實測；機制規則的證據以拆包資料與虛擬碼為準。
- 從 Windows 遷移到 macOS 的步驟見 `docs/agents/macos-migration.md`。
- `.extractor/`：非自行開發的拆包與反組譯工具（`nuget/packages/` 為 `tools/PalworldExtractor` 的 NuGet 套件、`native/` 為 Oodle 等原生函式庫，以及維護者放置的 Ghidra、IDA Pro）。自行開發的程式放 `tools/`，產出放 `.cache/`。

## Agent skills

### Issue tracker

議題與規格以本地 Markdown 檔案追蹤於 `.scratch/<feature-slug>/`。詳見 `docs/agents/issue-tracker.md`。

### Triage labels

採用預設的五個 triage 標籤（`needs-triage`、`needs-info`、`ready-for-agent`、`ready-for-human`、`wontfix`）。詳見 `docs/agents/triage-labels.md`。

### Domain docs

採用單一情境（single-context）結構（根目錄 `GLOSSARY.md` + `docs/adr/`）。詳見 `docs/agents/domain.md`。
