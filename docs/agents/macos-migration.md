# 從 Windows 遷移到 macOS

本專案改以 macOS 為主要開發環境（`AGENTS.md`「開發平台」）。這份指南說明：在 Windows 上 push 之後，如何在 macOS 上 clone 並復原到可以繼續工作的狀態。反向（日後 GUI app 完成、回 Windows 做實機確認）時步驟相同，只是工具改裝 Windows 版。

## 哪些東西會跟著 git 走、哪些不會

| 項目 | 在 git 中 | 到 macOS 後怎麼處理 |
| --- | --- | --- |
| 程式碼、規格、工單、研究報告、藍圖、GLOSSARY、ADR | 是 | clone 即可 |
| `data/palworld/` 的帕魯頭像（446 個檔案） | 是，以 Git LFS 存放 | 需先安裝 git-lfs |
| `game-paths.local.json`（遊戲檔案路徑） | 否 | 在 macOS 上新建，指向網路共享（第 4 步） |
| `.claude/settings.local.json`、`.claude/memory/` | 否 | 新建設定；記憶檔可選擇複製（第 5 步） |
| `.extractor/`（Ghidra、IDA Pro、NuGet 套件、原生函式庫） | 否 | NuGet 與原生函式庫會自動下載；Ghidra 另裝 macOS 版；IDA Pro 只有 Windows 授權，不搬 |
| `.cache/` | 否 | 不搬。裡面是舊的 Linux 伺服器拆包快取與工單 01 的試驗產出，工單 02 會重新產生並歸檔舊內容 |
| `.archive/` | 否 | 可選擇複製，只是歷史資料 |
| `.game/` | 否 | 不搬，改由網路共享讀取 |
| Claude Code 的對話紀錄 | 否 | 不會轉移。專案狀態都寫在規格、工單與報告中，新的對話從那裡接續（第 7 步） |

## 1. 在 Windows 上：push 之前

1. 確認工作區沒有未 commit 的變更：`git status`。
2. commit 並 push：`git push origin main`。
3. 確認 LFS 物件都已上傳：`git lfs push --all origin`。
4. （可選）把 `.claude/memory/` 與 `.archive/` 複製到網路共享或隨身碟，稍後放到 macOS 的同一位置。

## 2. 在 Windows 上：分享遊戲資料夾

把三個資料夾以**唯讀**權限分享給 macOS：

| 設定鍵 | 資料夾 | 目前在 Windows 上的位置 |
| --- | --- | --- |
| `palworld` | 遊戲本體 | `.game/client/Palworld`（或 Steam 安裝位置） |
| `palServer` | Windows 版專用伺服器 | `.game/server/PalServer`（或 Steam「工具」的安裝位置） |
| `palworldModUploader` | 模組上傳工具（只讀說明文件） | `.game/client/PalworldModUploader` |

- 在資料夾「內容 → 共用 → 進階共用」中開啟共用，權限只給「讀取」。
- 分享 `.game/` 中的複本比分享 Steam 安裝資料夾安全：Steam 更新不會在拆包途中改動檔案。遊戲更新時，先讓 Steam 更新，再把複本重新複製一次（拆包工具會檢查用戶端與伺服器版本是否一致）。
- 遊戲內實測（UE4SS）一樣在這台 Windows 上做，產出再放到 macOS 的 `.cache/`。

## 3. 在 macOS 上：安裝工具

| 工具 | 用途 | 安裝方式 |
| --- | --- | --- |
| Xcode Command Line Tools | git 與編譯工具 | `xcode-select --install` |
| Homebrew | 安裝下列工具 | 官網 brew.sh 的安裝指令 |
| Git LFS | 取得帕魯頭像等二進位資產 | `brew install git-lfs`，再執行 `git lfs install` |
| .NET SDK 9 | 拆包工具（`net9.0`） | `brew install dotnet@9`，再設定環境變數（見表後說明）；以 `dotnet --list-sdks` 確認有 9.x。不要用 `dotnet-sdk` cask：它裝的是最新版（目前 11.x），不含 9.0 runtime，`net9.0` 的測試要另裝 runtime 才能執行 |
| JDK 25 | Ghidra 需要 | `brew install openjdk@25`，不需要管理員密碼。`temurin@25` cask 是 .pkg 安裝檔，要輸入管理員密碼，也可以用 |
| Ghidra 12.2 | 反組譯（工單 02 起） | 從 GitHub `NationalSecurityAgency/ghidra` 的 `Ghidra_12.2_build` 發布頁下載 zip，核對 SHA-256，解壓到 `<專案>/.extractor/ghidra_12.2_PUBLIC`。用瀏覽器下載的 zip 會帶隔離標記，第一次執行若被系統擋下，對該資料夾執行 `xattr -dr com.apple.quarantine .extractor/ghidra_12.2_PUBLIC`；用 `curl` 下載則不會 |
| Python 3 | 工單 04 的規則原型 | macOS 內建或 `brew install python` |
| Claude Code | 繼續開發 | 依官方文件安裝 |

`dotnet@9` 與 `openjdk@25` 都是 keg-only，Homebrew 不會把它們加進 PATH：

- .NET：在 `~/.zprofile` 加入下列兩行，重開終端機後生效。

  ```sh
  export DOTNET_ROOT="/opt/homebrew/opt/dotnet@9/libexec"
  export PATH="/opt/homebrew/opt/dotnet@9/bin:$PATH"
  ```

- JDK：不必加進 PATH。執行 Ghidra 無介面模式（`support/analyzeHeadless`）前設定 `JAVA_HOME=/opt/homebrew/opt/openjdk@25`；第一次開圖形介面（`ghidraRun`）時，它會詢問 JDK 路徑，填同一個位置。

app 本體（Rust、Node）要等藍圖定案後才開始，現在不用裝。

## 4. 在 macOS 上：clone 與掛載遊戲資料夾

1. clone：

   ```sh
   git clone https://github.com/Mutsuki-Tools/Pal-Breeding-Tool.git
   cd Pal-Breeding-Tool
   git lfs pull
   ```

2. 掛載網路共享：Finder 選單「前往 → 連接伺服器」（⌘K），輸入 `smb://<Windows 電腦名稱或 IP>/<共用名稱>`。掛載後出現在 `/Volumes/<共用名稱>`。若要開機自動掛載，在「系統設定 → 一般 → 登入項目」加入該共享。
3. 設定遊戲路徑：

   ```sh
   cp game-paths.example.json game-paths.local.json
   ```

   編輯 `game-paths.local.json`，把三個路徑改成實際掛載位置，例如 `/Volumes/PalworldShare/Palworld`。
   - 注意：在工單 02 完成前，現行拆包工具還不認得這個檔案；它是給工單 02 的新指令用的。

## 5. 在 macOS 上：Claude Code 的本機設定

1. 建立 `.claude/settings.local.json`，把自動記憶指向專案內的資料夾（要用絕對路徑）：

   ```json
   {
     "autoMemoryDirectory": "/Users/<你的帳號>/<路徑>/Pal-Breeding-Tool/.claude/memory"
   }
   ```

2. 若在第 1 步帶了 `.claude/memory/`，放回同一位置。現有兩筆記憶（Ghidra、IDA 從 Claude 桌面 app 以無介面模式執行的設定）是 **Windows 專用**，在 macOS 上不適用，但日後回 Windows 時用得到，建議保留。
3. 在 Claude Code 中安裝外掛 `mattpocock-skills`（`CLAUDE.md` 提到的技能來源）。

## 6. 驗證環境

```sh
dotnet test tools/PalworldExtractor/PalworldExtractor.sln
```

- 第一次執行會把 NuGet 套件還原到 `.extractor/nuget/packages`（由 `tools/PalworldExtractor/nuget.config` 指定）。
- 離線測試應全部通過，不需要遊戲檔案。
- Oodle 等原生解壓縮函式庫會在第一次實際讀 pak 時，依平台（macOS arm64／x64）自動下載到 `.extractor/native/`。這段程式在 macOS 上還沒實際跑過，工單 02 要驗證。

## 7. 在 macOS 上繼續工作

開新的 Claude Code 對話，告訴它：

> 讀 `AGENTS.md`、`.scratch/game-data-rebuild/spec.md` 與 `issues/`，以及 `docs/research/palworld-windows-build-feasibility.md`，從工單 02 繼續。

截至遷移時的狀態：

- **`.scratch/game-data-rebuild/`**：工單 01 已結案，結論通過（P1–P6 通過，P7 遊戲內實測待維護者操作 UE4SS）。下一步是工單 02。
- **`.scratch/pal-worldline-app/new_spec_scratch.md`**：app 設計藍圖第 3 版，D11–D21 已定案，§4 資料管線凍結中，等工單 06 再審。
- **尚待維護者決定**：
  - 外觀變體葉泥泥（`PlantSlime_Flower`）在圖鑑分列時的區分用名稱。「花冠葉泥泥」是自創名稱，尚未收錄於 `GLOSSARY.md`。
  - 是否接受工作坊上社群重新打包的 UE4SS（P7 需要）。
