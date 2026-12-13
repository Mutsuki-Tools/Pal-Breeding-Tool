Status: ready-for-agent
Type: task

# 02: 第一手檔案拆包指令

**What to build:** 改良或取代 `tools/PalworldExtractor`（依工單 01 的建議決定），提供**一個 CLI 指令**，讀取設定的 `Palworld`、`PalServer` 路徑（規格「遊戲檔案路徑設定」：CLI 選項 > 環境變數 > `game-paths.local.json` > 預設 `.game/...`），把需要的內容拆成第一手檔案輸出到 `.cache/`。路徑通常是網路共享的掛載點，快取判斷要用指紋而不是每次讀完整個檔案：

- 資料表與文字表的原始匯出（JSON）；
- app 需要的貼圖原圖（PNG）；
- 結構對照檔（usmap）與反射標頭檔（若需要由維護者以 UE4SS 匯出，指令要能讀取放好的檔案，缺少時給出明確指引）；
- 選定機制函式的虛擬碼與反組譯專案（Ghidra 無介面模式）；
- 清單檔：遊戲版本、輸入檔雜湊、每類產出的數量與路徑。

只匯出清單列出的路徑；輸入沒有變動時沿用快取，不重跑耗時步驟。完成後把舊 `.cache/` 內容搬進 `.archive/`。

**Blocked by:** 01

## 驗收條件

- [ ] 在 macOS 上以單一指令完成全部拆包，失敗時指出是哪一步、缺什麼
- [ ] 三個遊戲路徑可依優先順序設定；倉庫附 `game-paths.example.json`，`game-paths.local.json` 已加入 `.gitignore`；路徑缺漏時的錯誤訊息指出是哪一個、來源與設定方法
- [ ] 要匯出的路徑與函式由一份可編輯的清單決定，不寫死在程式中
- [ ] 第二次執行且指紋（大小＋修改時間＋pak 版本）未變時，略過拆包與反組譯分析，不重新讀完整個檔案
- [ ] 用戶端與伺服器版本不一致時拒絕執行
- [ ] 清單檔記錄版本、雜湊與各類數量
- [ ] 反組譯在 `.cache/` 中的執行檔複本上進行，Ghidra 與 JDK 的位置依平台解析
- [ ] 離線夾具測試涵蓋路徑設定、清單解析、快取判斷與版本檢查，且不依賴遊戲檔案；在 macOS 上對網路共享路徑跑過一次實機冒煙
- [ ] 舊 `.cache/` 已歸檔，`.archive/README.md` 已更新
- [ ] 不寫入任何遊戲路徑

## Comments

- **2026-12-14（Claude，分流為 ready-for-agent）**：開工前定案以下事項：
  - **工具路線**：照可行性報告 §8.1、§8.2。改良 `tools/PalworldExtractor`，不另起爐灶。
    - 資料表與文字表讀 Windows 伺服器 pak，不需要 usmap。
    - 貼圖讀用戶端 pak，用固定結構解析（報告 §4.1）。
    - `Steam/*` 改為讀遊戲檔案本身的版本訊號（報告 §2.3）。
    - 移除 `palcalc` 頭像來源（D21）。
  - **Oodle 原生函式庫（維護者已同意）**：可從 GitHub `WorkingRobot/OodleUE` 發布版 `2026-06-04-1357` 自動下載，但每個平台的壓縮檔都要核對寫死在程式中的 SHA-256，不符就拒絕載入並說明原因。雜湊取自發布頁，例如 `clang-arm64-release.zip` 為 `04767c300934fe5466cb0bf221f05351890e63f3634b24ec9b2ecb243c2ce9c8`。zlib 等其他會從網路下載的原生檔案也比照辦理；若來源不是官方，先回報再決定。
  - **反組譯**：只用 Ghidra 12.2，IDA 不列入。
    - Ghidra 位於 `.extractor/ghidra_12.2_PUBLIC`。
    - macOS 上的 JDK 25 是 `/opt/homebrew/opt/openjdk@25`，不在 PATH 上。
    - Ghidra 與 JDK 的位置都要能設定，並依平台解析。
    - 操作方式見報告 §6.2。報告 §6.4 列的 `AppData` 問題是 Windows 專用的。
  - **usmap 與反射標頭檔**：P7 尚未進行，目前沒有這些檔案。指令要能讀取放好的檔案；缺少時，只把需要它們的步驟標為略過並給出指引，不讓整個指令失敗。
  - **環境變數與 CLI 選項名稱**：由本工單決定，寫進 `tools/PalworldExtractor/README.md`。
  - **舊 `.cache/` 歸檔**：macOS 上沒有舊的 `.cache/`。這一項改為確認並記錄這件事即可；Windows 那台的舊快取由維護者自行處理。
