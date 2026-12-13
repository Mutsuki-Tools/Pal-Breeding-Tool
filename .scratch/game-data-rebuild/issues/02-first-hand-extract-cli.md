Status: resolved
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

- [x] 在 macOS 上以單一指令完成全部拆包，失敗時指出是哪一步、缺什麼
- [x] 三個遊戲路徑可依優先順序設定；倉庫附 `game-paths.example.json`，`game-paths.local.json` 已加入 `.gitignore`；路徑缺漏時的錯誤訊息指出是哪一個、來源與設定方法
- [x] 要匯出的路徑與函式由一份可編輯的清單決定，不寫死在程式中
- [x] 第二次執行且指紋（大小＋修改時間＋pak 版本）未變時，略過拆包與反組譯分析，不重新讀完整個檔案
- [x] 用戶端與伺服器版本不一致時拒絕執行
- [x] 清單檔記錄版本、雜湊與各類數量
- [x] 反組譯在 `.cache/` 中的執行檔複本上進行，Ghidra 與 JDK 的位置依平台解析
- [x] 離線夾具測試涵蓋路徑設定、清單解析、快取判斷與版本檢查，且不依賴遊戲檔案；在 macOS 上對網路共享路徑跑過一次實機冒煙
- [x] 舊 `.cache/` 已歸檔，`.archive/README.md` 已更新（macOS 上沒有舊 `.cache/`，依分流決定改為確認並記錄，見下方實作紀錄）
- [x] 不寫入任何遊戲路徑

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
- **2026-12-14（Claude，Oodle 來源決定）**：維護者在 2026-12-14 選了做法 A：在本機從原始碼編譯 Oodle 的 macOS dylib。原因是 OodleUE 沒有 macOS 建置：已核准的 `clang-arm64-release.zip` 雖然 SHA-256 相符，內容卻是 Linux ELF（`liboodle-data-shared.so`），最近 30 個發布版也都沒有 macOS 版本。授權範圍與實作方式：
  - 只從 `WorkingRobot/OodleUE` 的 tag `2026-06-04-1357` 下載兩個原始碼檔，程式寫死 SHA-256，不符就拒絕建置：
    - `Engine/Source/Runtime/OodleDataCompression/Sdks/2.9.16/src/oodle2_src_for_unreal_data_2.9.16.zip`
    - `build/data.patch`
  - 不下載整個倉庫壓縮檔：它超過 1 GB，而且內含官方預先編好的二進位檔，下載可執行檔不在授權範圍內。
  - 不使用上游的 CMake 建置檔：它會以 FetchContent 另外 clone `WorkingRobot/smake`。改照上游 `build/data/Build.cmake` 的檔案清單與參數，直接用 Xcode 命令列工具的 clang 編譯。不需要 cmake 或 Homebrew 套件。
  - Windows、Linux 仍用發布版二進位（`clang-cl-x64`、`msvc-arm64`、`gcc-x64`、`gcc-arm64`，各自固定 SHA-256）。
- **2026-12-14（Claude，實作紀錄）**：分支 `feat/02-first-hand-extract`，未推送、未合併。
  - **做了什麼**：
    - `tools/PalworldExtractor` 新增 `unpack` 指令，一次跑完六步：
      1. 解析路徑。
      2. 讀清單。
      3. 掛載 pak 並檢查版本。
      4. 計算輸入檔指紋與 SHA-256。
      5. 從 pak 匯出。
      6. 反組譯。
      失敗時訊息會標明步驟與缺少的東西。用法、環境變數與 CLI 選項名稱見 `tools/PalworldExtractor/README.md`。
    - 遊戲路徑的優先順序是 CLI 選項 > 環境變數 > `game-paths.local.json` > `.game/...`：
      - CLI 選項：`--palworld-dir`、`--palserver-dir`、`--mod-uploader-dir`。
      - 環境變數：`PALWORLD_DIR`、`PALSERVER_DIR`、`PALWORLD_MOD_UPLOADER_DIR`。
      - 路徑缺漏時，錯誤訊息會指出是哪個資料夾、值從哪裡來、可以怎麼設定。
      - 輸出資料夾若位於遊戲路徑之內，直接拒絕執行。
    - 匯出清單 `tools/PalworldExtractor/unpack-list.json` 決定以下內容：
      - 伺服器 pak 的資料表、文字表與原始檔。
      - 用戶端 pak 的貼圖。
      - 需要 usmap 的用戶端套件。
      - 要反組譯的函式，並綁定遊戲版本。
      格式接受註解與結尾逗號；清單錯誤時會指出位置。
    - 快取規則：
      - 指紋為大小＋修改時間＋pak 內 `DefaultGame.ini` 的 ProjectVersion。指紋未變時沿用先前的 SHA-256，不重讀整個檔案。
      - 每一步各有快取鍵（步驟版本＋輸入指紋＋清單區段），未變就略過。
    - 用戶端與伺服器的 ProjectVersion 不一致時，拒絕執行。
    - 反組譯的方式：
      - 先把伺服器執行檔複製到 `.cache/executables/`，再以 Ghidra 12.2 無介面模式匯入。
      - Ghidra 位置的解析順序：`--ghidra-dir` > `GHIDRA_INSTALL_DIR` > `.extractor/ghidra_*`。
      - JDK 位置的解析順序：`--java-home` > `GHIDRA_JAVA_HOME` > `JAVA_HOME` > 各平台常見位置。
      - Ghidra 不接受以「.」開頭的路徑元素，所以透過暫存資料夾的符號連結存取 `.cache/ghidra/projects`。
    - Ghidra 官方發布版沒有 macOS 的反編譯器原生檔，所以用 Ghidra 內附原始碼以 `make` 編成 arm64，放在 `.extractor/ghidra_12.2_PUBLIC/.../os/mac_arm_64/`（不進版控，步驟見 README）。
    - Oodle：macOS 依上一則決定從原始碼編譯，其他平台用固定雜湊的發布版。zlib 不再下載。
    - 貼圖以固定結構解析（報告 §4.1），用 BCnEncoder 解碼、SkiaSharp 輸出 PNG。
    - 依 D21 移除 `palcalc` 頭像來源。
    - 清單檔 `.cache/manifest.json` 記錄以下內容：
      - 遊戲版本與遊戲路徑。
      - 四個輸入檔的大小、修改時間、SHA-256 與建置時間。
      - 清單雜湊與工具版本。
      - 每一步的狀態、數量、警告與耗時。
  - **測試**：`dotnet test tools/PalworldExtractor/PalworldExtractor.sln` 162 個全數通過（原本 78 個）。新增的離線夾具測試都不依賴遊戲檔案，涵蓋：
    - 路徑優先順序與錯誤訊息。
    - 清單解析與錯誤位置。
    - 指紋快取判斷。
    - 版本不一致時拒絕執行。
    - Ghidra 與 JDK 的平台解析。
    - Oodle 雜湊核對與平台解析。
    - 貼圖固定結構解析。
    - 不寫入遊戲路徑。
  - **冒煙測試**（macOS arm64，網路共享 `/Volumes/192.168.1.101/...`）：
    - 遊戲版本 `1.0.5.102999`，用戶端與伺服器一致。
    - 第一次執行共 453.9 秒，主要花在網路上計算 SHA-256：
      - `Pal-Windows.pak`（37,436 MiB）：358 秒。
      - `Pal-WindowsServer.pak`（4,899 MiB）：47 秒。
      - 兩個執行檔：5 秒。
    - 後續步驟的耗時與數量：
      - 伺服器 pak 匯出：10.1 秒，2,001 個套件（最終清單），失敗 0。
      - 貼圖：3.9 秒，1,363 張（最終清單），失敗 0。格式為 `PF_DXT5` 1,359、`PF_B8G8R8A8` 3、`PF_DXT1` 1。
      - 反組譯：26.4 秒，16 個函式，失敗 0。
    - 指紋未變時再執行一次只需 0.4 秒：四個輸入檔都沿用雜湊，每一步都沿用快取，沒有啟動 Ghidra。只改清單的伺服器區段時，只重跑那一步，約 10 秒。
    - `.cache/` 共 820 MB：
      - `ghidra/` 487 MB
      - `executables/` 148 MB
      - `server-pak/` 141 MB
      - `client-pak/` 43 MB
      - `decompiled/` 172 KB
    - **與現行 `data/palworld/` 及報告的對照**：
      - `DT_PalMonsterParameter` 753 列，與報告相同。
      - 帕魯頭像經 `DT_PalCharacterIconDataTable` 對應為 298/299，與報告 §4.2 相同；只有花冠葉泥泥沒有頭像，已一併匯出造型頭像 `T_PlantSlime_Skin001_icon_normal`。
      - app 使用的 181 個道具 `iconName` 全部對到，與報告相同。
      - 屬性圖示 18 張、工作適應性圖示 15 張，與報告相同。
      - `DT_PalCombiUnique` 有 258 列，現行資料是 250 筆。差異可以完整解釋：
        - 7 列是同種自配（A×A→A）：PinkKangaroo、BeardedDragon、BlackFurDragon、WaterLizard、ElecLion、GrassDragon、DarkMutant。
        - 1 列是 HerculesBeetle_Ground 的重複列。
        - 現行資料的 250 筆全部在 pak 中。
      - 突變常數在 `0x142DAEEB0`（1,193 行）中都找得到，與 `breeding.json` 一致：0.01、0.5、0.4、0.1、90 與 3。`0x142D1ACF0` 為 488 行，與報告 §6.5 相同。
      - 道具圖示表目前有 1,207 列，報告記的是 1,164 列。指向 `InventoryItemIcon` 的 911 列全部對到；其餘 296 列指向 `PalIcon`、`BuildObject` 與第三方圖示包，本清單只匯出其中的 `PalIcon/Normal`。
    - **冒煙測試時修正的清單項目**（離線測試以實際路徑固定下來）：
      - `DT_PalRaidBoss` 實際位於 `Pal/Blueprint/RaidBoss/`，不在 `DataTable/` 之下。
      - Yakushima 系列頭像位於 `PalIcon/Normal/Yakushima/` 子資料夾，樣式改為 `Normal/**`。
      - pak 內沒有 `L10N/ja`：基底文字表的 SourceString 就是日文，所以清單只列基底、`zh-Hant` 與 `en`。
    - 遊戲路徑沒有寫入：`Palworld/`、`PalServer/` 底下沒有新增或修改的檔案。上一層 `.game/client/.DS_Store` 的時間早於冒煙測試，是 Finder 瀏覽時寫入的系統檔。
    - 舊 `.cache/`：macOS 上原本沒有，不需要歸檔，`.archive/README.md` 也不必更新。
  - **留給工單 03**：
    - 原始匯出 JSON 是 CUE4Parse 的格式（同 FModel），每個檔案是 export 陣列，資料表放在 `[0].Rows`。
    - 道具與帕魯的圖示一律經 `DT_ItemIconDataTable`、`DT_PalCharacterIconDataTable` 對應：
      - 資料列鍵名與角色 ID 的大小寫不一定相同（例如 `BadCatgirl`），要以不分大小寫比對。
      - 貼圖路徑可由 `/Game/` 對應到 `.cache/client-pak/textures/Pal/Content/`。
      - 花冠葉泥泥的頭像要另外決定。
    - 屬性與工作適應性圖示的編號，對 `EPalElementType`、`EPalWorkSuitability` 還沒逐一核對（報告 §4.2）。
    - 舊的 `sync`、`extract`、`probe`、`Steam/*` 程式碼仍保留（以 Linux 伺服器為來源），由工單 03 以 `.cache/` 的第一手檔案取代後再移除。
    - usmap 與反射標頭檔仍待維護者在 Windows 上以 UE4SS 匯出（P7）。放到 `.cache/ue4ss/` 後重新執行，`clientPackages` 就會開始比對用戶端資料表。
    - 反組譯清單綁定 `1.0.5.102999`。遊戲更新後需要重新定位函式位址並更新清單，在那之前反組譯步驟會略過並說明原因。
