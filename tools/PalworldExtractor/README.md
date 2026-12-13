# PalworldExtractor CLI（`.NET 9` 跨平台拆包工具）

本工具是「帕魯配種世界線」的資料線 CLI。主要指令是 **`unpack`**（工單 02）：從維護者自己持有的 Steam 版遊戲本體與 Windows 版專用伺服器，把匯出清單列出的內容拆成**第一手檔案**放進 `.cache/`，供工單 03（資料解讀）與工單 04（機制規則原型）使用。

macOS（Apple Silicon／Intel）是主要開發環境，Windows 也能執行。遊戲路徑一律唯讀。

舊的 `sync`／`extract`／`probe`／`build-id`／`download`／`verify-breeding` 仍保留（以 Linux 版專用伺服器為來源、直接產生 `data/palworld/`），等工單 03 以第一手檔案取代；見文末「舊版指令」。

---

## `unpack`：第一手檔案拆包（工單 02）

```bash
# 在專案根目錄執行（路徑設定見下一節）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- unpack

# 忽略步驟快取，全部重做（輸入檔指紋沒變時仍沿用已算好的 SHA-256）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- unpack --force
```

一次執行依序完成：

1. **解析遊戲路徑**：找出 `palworld`、`palServer`、`palworldModUploader` 三個資料夾，確認必要檔案存在。
2. **讀取匯出清單**：預設 `tools/PalworldExtractor/unpack-list.json`。
3. **掛載 pak 並檢查版本**：讀兩個 pak 內 `Pal/Config/DefaultGame.ini` 的 `ProjectVersion`。**用戶端與伺服器不一致時拒絕執行**，也不寫任何檔案。
4. **輸入檔指紋與 SHA-256**：兩個 pak 與兩個主執行檔。指紋＝檔案大小＋修改時間＋pak 內的版本；指紋沒變就沿用上次的 SHA-256，不重讀整個檔案。
5. **從 pak 匯出**：
   - `serverPak`：伺服器 pak 的資料表、文字表與資產，輸出 CUE4Parse JSON（與 FModel 相同格式）；以及原始檔（如 `DefaultGame.ini`）。伺服器 pak 是 tagged properties，不需 usmap。
   - `clientTextures`：用戶端 pak 的貼圖，以固定結構解析（可行性報告 §4.1）解碼成 PNG，不需 usmap。
   - `clientPackages`：用戶端 pak 的資料表，需要 usmap；沒有 usmap 時**只略過這一步**並提示放置位置。
6. **反組譯**（`decompile`）：把伺服器執行檔複製到 `.cache/executables/`，以 Ghidra 無介面模式只反組譯清單中的函式（不跑自動分析）。第一次匯入約 1–2 分鐘，之後沿用 Ghidra 專案。
7. **UE4SS 產出檢查**（`ue4ss`）：只記錄 usmap 與反射標頭檔是否已放好；缺少時標為略過並說明取得方式。

每個步驟以「輸入指紋＋清單內容（＋工具版本）」為快取鍵；第二次執行且沒有變動時顯示「沿用快取」，不重跑拆包與反組譯。任一步驟失敗時，輸出會指出是哪一步、缺什麼，結束碼為 `1`；其他步驟的結果照樣寫入清單檔，下次執行只重跑失敗或有變動的步驟。

### 遊戲路徑設定

三個路徑各自設定，優先順序：**CLI 選項 > 環境變數 > 本機設定檔 > 預設值**。

| 資料夾 | 設定檔欄位 | CLI 選項 | 環境變數 | 預設值 | 必要檔案 |
| --- | --- | --- | --- | --- | --- |
| Steam 版遊戲本體 | `palworld` | `--palworld-dir` | `PALWORLD_DIR` | `.game/client/Palworld` | `Pal/Content/Paks/Pal-Windows.pak`、`Pal/Binaries/Win64/Palworld-Win64-Shipping.exe` |
| Windows 版專用伺服器 | `palServer` | `--palserver-dir` | `PALSERVER_DIR` | `.game/server/PalServer` | `Pal/Content/Paks/Pal-WindowsServer.pak`、`Pal/Binaries/Win64/PalServer-Win64-Shipping.exe` |
| 官方模組上傳工具（只參考說明文件） | `palworldModUploader` | `--mod-uploader-dir` | `PALWORLD_MOD_UPLOADER_DIR` | `.game/client/PalworldModUploader` | （不檢查） |

- 本機設定檔：倉庫根目錄的 `game-paths.local.json`（不進版控；範本 `game-paths.example.json`）。可用 `--game-paths <file>` 改指其他檔案。設定檔中的相對路徑以倉庫根目錄為基準。
- 檔名大小寫不拘；路徑缺漏時，錯誤訊息會指出是哪一個資料夾、目前的值從哪個來源來、可以怎麼設定。
- 一律以唯讀方式開檔；`--cache-dir` 若落在任何遊戲資料夾內會被拒絕。建議把網路共享掛載成唯讀。

### 其他選項與環境變數

| CLI 選項 | 環境變數 | 預設值 | 說明 |
| --- | --- | --- | --- |
| `--list <file>` | — | `tools/PalworldExtractor/unpack-list.json` | 匯出清單 |
| `--cache-dir <dir>` | — | `<repo-root>/.cache` | 第一手檔案輸出目錄 |
| `--tools-dir <dir>` | — | `<repo-root>/.extractor` | 第三方工具目錄（原生函式庫在 `native/`，Ghidra 在 `ghidra_*/`） |
| `--ue4ss-dir <dir>` | — | `<cache-dir>/ue4ss` | 維護者放 UE4SS 產出的位置：`Mappings.usmap` 與 `CXXHeaderDump/` |
| `--ghidra-dir <dir>` | `GHIDRA_INSTALL_DIR` | `<tools-dir>` 中版本最新的 `ghidra_*` | Ghidra 安裝目錄 |
| `--java-home <dir>` | `GHIDRA_JAVA_HOME`（其次 `JAVA_HOME`） | 平台預設位置 | Ghidra 用的 JDK（Ghidra 12.2 需要 JDK 25）。macOS 會找 `/opt/homebrew/opt/openjdk@25` 等；Homebrew keg 的根目錄可直接指定 |
| `--ghidra-max-mem <size>` | — | `8G` | 傳給 `GHIDRA_HEADLESS_MAXMEM` |
| `--game-paths <file>` | — | `<repo-root>/game-paths.local.json` | 遊戲路徑設定檔 |
| `--repo-root <dir>` | — | 往上找 `.git` 的目錄 | 以上預設值的基準目錄 |
| `--force` | — | — | 忽略步驟快取 |

`--java-home` 或 `GHIDRA_JAVA_HOME` 指定的 JDK 版本太舊時直接報錯，不會默默改用別的 JDK；`JAVA_HOME` 不合格時則繼續找平台預設位置。

### 匯出清單（`unpack-list.json`）

要匯出的路徑與要反組譯的函式都由這份可編輯的清單決定（JSON，可寫 `//` 註解）：

```jsonc
{
  "server": {
    "packages": ["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter"],  // 不含副檔名的套件路徑
    "rawFiles": ["Pal/Config/DefaultGame.ini"]                          // 含副檔名的原始檔
  },
  "client": {
    "textures": ["Pal/Content/Pal/Texture/PalIcon/Normal/**"],
    "packagesWithUsmap": ["Pal/Content/Pal/DataTable/**/DT_PalMonsterParameter"]
  },
  "decompile": {
    "gameVersion": "1.0.5.102999",   // 位址所屬的遊戲版本；與目前版本不同時略過反組譯並提示重新定位
    "functions": [
      { "executable": "server", "address": "0x142D1ACF0", "name": "UPalCombiMonsterParameter::FindChildCharacterID" }
    ]
  }
}
```

- 路徑樣式不分大小寫：`**` 比對任意層資料夾、`*` 比對同一層任意字元、`?` 比對單一字元。
- 樣式沒有對應到任何檔案時記為警告（常見原因：遊戲改版後資料表改名）。
- `executable` 為 `server`（`PalServer-Win64-Shipping.exe`）或 `client`（`Palworld-Win64-Shipping.exe`）。

### 輸出結構（`.cache/`，不進版控）

| 路徑 | 內容 |
| --- | --- |
| `manifest.json` | 清單檔：遊戲版本、三個遊戲路徑與來源、兩個 pak 與兩個主執行檔的大小／修改時間／版本／SHA-256（執行檔另記 `Manifest_NonUFSFiles_Win64.txt` 中的建置時間）、匯出清單的 SHA-256、使用的 Ghidra 與 JDK、各步驟的狀態（`completed`／`cached`／`skipped`／`failed`）、數量、警告、失敗與耗時 |
| `server-pak/<pak 內路徑>.json` | 伺服器 pak 套件的 CUE4Parse JSON |
| `server-pak/Pal/Config/DefaultGame.ini` | 原始檔 |
| `client-pak/textures/<pak 內路徑>.png` | 用戶端貼圖（最大的 mip） |
| `client-pak/packages/<pak 內路徑>.json` | 需 usmap 的用戶端套件 |
| `executables/server/` | 反組譯用的執行檔複本 |
| `ghidra/projects/`、`ghidra/logs/`、`ghidra/{settings,cache,temp}/`、`ghidra/scripts/` | Ghidra 專案、記錄與工作目錄 |
| `decompiled/server/<位址>.c`、`decompiled/server/index.json` | 虛擬碼與「位址 → 函式名稱」對照 |
| `ue4ss/` | 維護者放的 UE4SS 產出（只讀取） |

虛擬碼與反組譯專案不進版控；研究報告只引用函式名稱、位址、常數（D21）。

### 原生函式庫（Oodle）

pak 使用 Oodle 壓縮，第一次讀 pak 時自動準備 Oodle，放在 `.extractor/native/`。來源一律是 GitHub `WorkingRobot/OodleUE` 的 tag `2026-06-04-1357`，並核對程式中寫死的 SHA-256，不符就拒絕、不寫入任何檔案。準備好的函式庫旁會寫 `*.verified.json`，之後函式庫雜湊與紀錄吻合才沿用，否則重做。

**macOS：在本機從原始碼編譯**（`Probe/OodleSourceBuilder.cs`）。OodleUE 的發布版沒有 macOS 建置（`clang-*-release.zip` 是 Linux ELF），維護者 2026-12-14 決定改為本機編譯：

1. 從該 tag 下載兩個檔案並核對 SHA-256：
   - `Engine/Source/Runtime/OodleDataCompression/Sdks/2.9.16/src/oodle2_src_for_unreal_data_2.9.16.zip`（Oodle Data 原始碼，約 0.9 MB）
   - `build/data.patch`（上游建置用的修補檔）

   不下載整個倉庫：倉庫壓縮檔超過 1 GB，而且內含官方預先編好的二進位檔。
2. 解壓到 `.extractor/native/oodle-src/2026-06-04-1357/`，以 `git apply` 套用修補檔。
3. 用 Xcode 命令列工具的 `clang`／`clang++` 編譯 `oodle2/base/`、`oodle2/core/` 頂層的 `.c`、`.cpp`（C++20，`-DOODLE_BUILDING_DLL -DOODLE_BUILDING_DATA`，與上游 `build/data/Build.cmake` 相同）。
   - Apple Silicon：`-arch arm64 -march=armv8.3-a+dotprod`
   - Intel Mac：`-arch x86_64 -mavx2`（建置路徑已依平台解析，未實測）
4. 連結成 `.extractor/native/liboodle-data-shared.dylib`。

只需要 Xcode 命令列工具（`xcode-select --install`），不需要 cmake 或 Homebrew 套件。不使用上游的 CMake 建置檔，因為它會另外 clone `WorkingRobot/smake`。Apple Silicon 上第一次建置約 1 分鐘。

**Windows、Linux：使用發布版二進位**（`Probe/NativeCompressionBootstrap.cs` 的 `OodleLibraryInstaller`）：`clang-cl-x64`、`msvc-arm64`、`gcc-x64`、`gcc-arm64` 四個 `*-release.zip`，各自核對固定的 SHA-256。

zlib 不再自動下載（Palworld 的 pak 只用 None 與 Oodle）；若自行放了 zlib 原生庫就會載入。

### Ghidra 與 JDK

- Ghidra 12.2 放在 `.extractor/ghidra_12.2_PUBLIC/`（官方 zip 解壓），需要 JDK 25。
- macOS：`brew install openjdk@25`（keg-only，不必加進 PATH；本工具會找到 `/opt/homebrew/opt/openjdk@25`）。
- **官方發行包沒有 macOS 的反組譯器原生檔**（`Ghidra/Features/Decompiler/os/` 只有 `linux_x86_64`、`win_x86_64`）。可用 Xcode 命令列工具從 Ghidra 附帶的原始碼編譯，不需下載任何東西：

  ```bash
  G=.extractor/ghidra_12.2_PUBLIC
  T=$(mktemp -d)
  cp -R "$G/Ghidra/Features/Decompiler/src/decompile/cpp/." "$T"
  make -C "$T" ghidra_opt -j8 'ARCH_TYPE=-arch arm64' 'ADDITIONAL_FLAGS=-mmacosx-version-min=11.0 -w'
  mkdir -p "$G/Ghidra/Features/Decompiler/os/mac_arm_64"
  cp "$T/ghidra_opt" "$G/Ghidra/Features/Decompiler/os/mac_arm_64/decompile"
  ```

  Intel Mac 把 `arm64` 換成 `x86_64`、資料夾換成 `mac_x86_64`。缺少時 `decompile` 步驟會失敗並提示這段做法。
- Ghidra 的設定、快取、暫存都指到 `.cache/ghidra/`（報告 §6.4 第 1 項）。
- Ghidra 的專案位置不接受以「.」開頭的路徑元素（macOS 實測 `Path element starting with '.' is not permitted`）。專案實體放在 `.cache/ghidra/projects/`，本工具會在系統暫存區建一個不含「.」的符號連結（`<TMPDIR>/palworld-extractor-ghidra/<雜湊>`）交給 Ghidra。

### UE4SS 產出（usmap、反射標頭檔）

這兩樣只能由維護者在 Windows 上以官方模組載入器啟用 UE4SS 匯出（可行性報告 §7.3）。匯出後放到：

- `.cache/ue4ss/Mappings.usmap`
- `.cache/ue4ss/CXXHeaderDump/`

本指令只讀取它們。缺少時只略過 `clientPackages` 步驟並在 `ue4ss` 步驟記錄指引，整個指令不會因此失敗。放好之後再執行一次，`clientPackages` 會自動重跑（usmap 的指紋是它的快取鍵之一）。

### 測試

```bash
dotnet test tools/PalworldExtractor/PalworldExtractor.sln
```

`unpack` 的離線夾具測試（`tests/PalworldExtractor.Tests/Unpack/`）不依賴遊戲檔案、網路或 Ghidra，涵蓋路徑設定的優先順序與錯誤訊息、匯出清單解析、指紋快取判斷、版本不一致時拒絕執行、貼圖固定結構解析、Ghidra／JDK 位置解析與 Oodle 雜湊核對。

---

## 舊版指令（Linux 版專用伺服器 → `data/palworld/`，待工單 03 取代）

## 一鍵快速開始（`sync` 總管線）

在專案根目錄下執行同一組跨平台指令即可完成「檢查更新 → 下載／更新 Server → 全模組抽取 → 帕魯頭像補齊 → 雙層驗證閘門 → 原子性發布」：

```bash
# 檢查遠端 Steam Build ID：若與 data/palworld/manifest.json 相同則秒速略過；有更新才重建
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync

# 即使 Build ID 未變仍強制重新抽取、轉檔頭像、驗證並原子性發布
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --force

# 以機器可讀 JSON 格式輸出同步結果（適合腳本或未來 CI 串接）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --json
```

### `sync` 五階段流程與安全防線

1. **遠端 Steam Build ID 比對**：引導對應作業系統的 SteamCMD 並查詢 App `2394010`（預設 `public` 分支）最新 Build ID；若與既有 `data/palworld/manifest.json` 一致且未指定 `--force`，直接秒速略過並回傳 `0`。
2. **匿名下載／更新伺服器快取**：僅於本機快取（`.cache/palworld-server/`）缺失或 Build ID 落後時呼叫 SteamCMD 下載更新，不會重複下載已為最新版本的 5 GB 伺服器檔。
3. **全模組拆包與可插拔頭像補齊**：
   - 透過 `CUE4Parse` 掛載伺服器封裝檔，抽取帕魯、配種／突變／蛋糕、被動技能與帕魯手術台、主動技能與無果實遺傳技、夥伴技能與坐騎、帕魯相關道具、養成與工作研究所公式及三語官方本地化（`zh-Hant` / `en` / `ja`）。
   - 依據 [ADR-0001](../../docs/adr/0001-server-first-data-pipeline.md) 透過可插拔來源同步帕魯頭像（`palcalc` 來源已依 D21 移除），並統一最佳化為輕量 WebP（`data/palworld/assets/pals/<PalId>.webp`，預設最大邊長 `128px`、不放大原圖，299 隻總計約 1.15 MB，由 `.gitattributes` 納入 Git LFS 追蹤）。
4. **雙層自動驗證閘門（寫入正式輸出前把關）**：
   - **第一層**：必填欄位、主鍵唯一性、跨表參照完整性、三語本地化覆蓋率、**帕魯頭像 100% 覆蓋率／授權合規／WebP 格式與檔案存在性**，以及相對於前版 `manifest.json` 的防筆數退化檢查。
   - **第二層**：以內建配種公式求解全部配對，與 `tylercamp/palcalc` 黃金基準（`breeding.json`）進行 100% 交叉比對。
5. **單一交易原子性發布與復原（Rollback）**：所有 JSON 模組、`l10n/*.json` 與 `assets/pals/*.webp` 皆先寫入暫存目錄並通過存在性與 SHA-256 校驗後再一次替換正式目錄；任一驗證失敗或中途 I/O 例外皆**絕不覆蓋既有的 `data/palworld/` 與已發布頭像**。

---

## 環境需求與跨平台注意事項

- **.NET 9 SDK**（`dotnet --version` 需為 `9.0.x`）
- **Git LFS**（`git lfs install`）：用於追蹤 `data/palworld/assets/pals/*.webp` 等輕量圖片資產，避免 Git 儲存庫膨脹。
- **磁碟空間**：約 5 GB 快取（專案根目錄 `.cache/`）加約 0.9 GB 第三方套件（專案根目錄 `.extractor/`），兩者都已由 `.gitignore` 排除，不納入版控。
- **NuGet 套件位置**：本解決方案的 `nuget.config` 把套件還原到 `.extractor/nuget/packages`，不使用家目錄的全域快取。第一次 `dotnet restore`／`dotnet build` 會從 nuget.org 下載到該處。
- **Windows（x64 / ARM64）**：
  - 於 PowerShell 或命令提示字元執行 `dotnet run ...`，CLI 會自動下載官方 `steamcmd.zip` 至 `.cache/steamcmd/`，以及 Windows 版 Oodle 解壓縮函式庫至 `.extractor/native/`。
- **macOS（Apple Silicon M 系列 / Intel x64）**：
  - Valve 官方提供的 macOS 版 SteamCMD 為 x86_64 執行檔，Apple Silicon 機型需透過 **Rosetta 2** 執行。
  - 若系統尚未安裝 Rosetta 2，CLI 會在引導階段自動偵測並提前中止；請先於終端機執行以下指令安裝後再重試：
    ```bash
    softwareupdate --install-rosetta --agree-to-license
    ```
  - 影像轉檔使用 `SkiaSharp`（MIT，內建 macOS universal `arm64 + x64` 原生資產）與純託管 `BCnEncoder.Net`（MIT），不需額外透過 Homebrew 安裝影像工具。
- **Linux（x64 / ARM64）**：
  - 自動下載 `steamcmd_linux.tar.gz` 與 Linux Oodle 動態函式庫；影像套件搭配 `SkiaSharp.NativeAssets.Linux.NoDependencies`，不需額外安裝系統端 `libfontconfig` 或圖形相依。

---

## 可插拔帕魯頭像來源切換（ADR-0001 授權防線）

Linux Dedicated Server 會精簡掉 `Pal/Content/Pal/Texture/PalIcon/Normal/*.uasset` 的像素資料，但完整保留 `DT_PalCharacterIconDataTable` 官方貼圖路徑對照表。CLI 支援以下符合 ADR-0001 的授權乾淨頭像來源（任何非商業或 GPL 授權來源皆會在驗證閘門被主動拒絕）：

| `--icon-source` 值 | 來源說明 | 授權標記 | 使用方式 |
| :--- | :--- | :--- | :--- |
| `auto`（`sync` 預設） | 若有指定 `--client-pak-dir` 則使用本機 Steam 客戶端；否則不同步頭像 | 依實際來源 | 預設不需額外參數 |
| `client` | 本機官方 Steam 客戶端封裝檔（依 `DT_PalCharacterIconDataTable` 直接解碼 UE5 `UTexture2D` BCn/RGBA 貼圖） | `Official-Local-Client` | `--icon-source client --client-pak-dir "<PalworldClient>/Pal/Content/Paks"` |
| `dir` | 本機預先匯出的頭像資料夾（支援 `<PalId>.webp/.png`、`<EnName>.png` 或 `T_<PalId>_icon_normal.png`） | `Official-Local-Client`（可選填 `--icon-license`） | `--icon-source dir --icon-dir /path/to/icons` |
| `none`（`extract` 預設） | 僅輸出 JSON 資料庫，略過頭像同步 | — | `--icon-source none` |

```bash
# 範例 1：改用本機官方 Steam 客戶端同時作為頭像與本地化備援來源
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --force \
  --client-pak-dir "C:\Program Files (x86)\Steam\steamapps\common\Palworld\Pal\Content\Paks"

# 範例 2：改用本機已匯出的頭像目錄（完全不需連線下載圖檔）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --force \
  --icon-source dir \
  --icon-dir /path/to/exported-pal-icons
```

---

## 選填 `--usmap` 與官方大改版應急流程

目前 Palworld Linux Dedicated Server 可在**無外部 `.usmap` 映射檔**的情況下直接反序列化所有目標資料表（`usedUsmap: false`）。若未來遊戲大改版調整 UE5 屬性序列化格式，導致 `probe`、`extract` 或 `sync` 報錯無法裸讀，請依下列應急流程處理：

1. **先執行探測確認失敗表單**：
   ```bash
   dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe --skip-download
   ```
   檢視 `.cache/probe-report.json` 中哪些 DataTable 無法於無 `.usmap` 狀態下反序列化。
2. **透過 `--usmap` 載入對應版本的映射檔**：
   ```bash
   dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --force \
     --usmap /path/to/Mappings.usmap
   ```
   （`probe` 與 `extract` 同樣支援 `--usmap <file>` 或別名 `--mappings <file>`，並在 `manifest.json` 記錄 `"usedUsmap": true`。）
3. **官方改版當日上游黃金基準尚未跟進時**：
   - 若第二層黃金交叉驗證因上游 `tylercamp/palcalc` 尚未更新新帕魯而回報 `ExtraInCalculated`，可先單獨檢視 `verify-breeding` 報告確認舊配對無異常；若確認官方正式新增／調整規則且需先行產出快照，才明確使用 `--skip-golden-verify`（以及若官方移除舊條目導致筆數下降，需明確加上 `--allow-regression`）：
     ```bash
     dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync --force \
       --skip-golden-verify
     ```

---

## 全部子命令與常用參數

### 1. `sync`（推薦日常使用）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- sync [options]
```

常用參數：
- `--force`：無視 Build ID 一致性檢查，強制重新抽取、轉檔與發布。
- `--skip-download`：若 `.cache/palworld-server/Pal/Content/Paks` 已存在則略過 SteamCMD 下載。
- `--no-validate`：呼叫 SteamCMD 更新伺服器時略過 `validate` 檔案校驗。
- `--pak-dir <dir>` / `--build-id <id>`：直接指定既有伺服器 `Paks` 目錄與 Build ID（完全略過 SteamCMD）。
- `--client-pak-dir <dir>`：選填本機官方客戶端 `Paks` 目錄（頭像與本地化缺漏備援）。
- `--icon-source <auto|client|dir|none>`：切換頭像來源（`sync` 預設 `auto`）。`palcalc` 已依 D21 移除。
- `--icon-dir <dir>`：搭配 `--icon-source dir` 指定本地頭像目錄。
- `--icon-max-size <px>`：頭像 WebP 最大邊長（預設 `128`，原圖較小時不放大）。
- `--usmap <file>`（別名 `--mappings`）：選填外部 `.usmap` 映射檔路徑。
- `--golden <file>` / `--refresh-golden`：指定本地或強制重抓最新 PalCalc `breeding.json`。
- `--skip-golden-verify`：略過第二層黃金交叉驗證（僅限大改版當日手動應急）。
- `--allow-regression`：明確允許模組筆數相對前版 `manifest.json` 縮減。
- `--output-dir <dir>`：正式輸出目錄（預設 `<repo-root>/data/palworld`）。
- `--cache-dir <dir>`：本機快取目錄（預設 `<repo-root>/.cache`）。
- `--tools-dir <dir>`：第三方拆包工具目錄（原生壓縮函式庫等；預設 `<repo-root>/.extractor`）。
- `--branch <name>`：Steam 分支名稱（預設 `public`）。
- `--json`：以 JSON 格式輸出同步摘要。

### 2. `build-id`（僅查詢遠端與本機版本）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- build-id
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- build-id --json
```

### 3. `download`（單獨下載／更新 Dedicated Server）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- download
```

### 4. `probe`（探測伺服器資料表、本地化與貼圖狀態）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe --skip-download
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe \
  --pak-dir /path/to/Pal/Content/Paks \
  --usmap /path/to/Mappings.usmap \
  --output .cache/custom-probe-report.json
```

### 5. `extract`（單獨執行抽取與第一層驗證）

```bash
# 僅抽取與發布 JSON 資料庫（不含頭像）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- extract --skip-download

# 抽取時同步啟用頭像補齊
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- extract --skip-download --icon-source dir --icon-dir /path/to/icons
```

### 6. `verify-breeding`（單獨執行第二層配種公式黃金交叉驗證）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- verify-breeding
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- verify-breeding \
  --data-dir data/palworld \
  --golden .cache/golden/palcalc/breeding.json \
  --output .cache/breeding-verify-report.json
```

---

## 目錄結構與快取說明

### 本機快取目錄（`.cache/`，已由 `.gitignore` 排除）

- `.cache/steamcmd/`：依作業系統自動引導之官方 SteamCMD（Windows `.zip`、macOS/Linux `.tar.gz`）。
- `.cache/palworld-server/`：透過 `+@sSteamCmdForcePlatformType linux` 匿名下載之 Palworld Linux Dedicated Server（約 4.9 GB）。
- `.cache/golden/palcalc/breeding.json`：PalCalc 配種黃金交叉驗證基準快取。
- `.cache/probe-report.json`：最近一次 `probe` 的結構化探測報告。

### 第三方拆包工具目錄（`.extractor/`，已由 `.gitignore` 排除）

非自行開發的拆包與反組譯工具集中放在這裡，與快取（`.cache/`）和自行開發的程式（`tools/`）分開：

- `.extractor/nuget/packages/`：本解決方案的 NuGet 套件（CUE4Parse、BCnEncoder.Net、SkiaSharp 與測試套件），由 `nuget.config` 的 `globalPackagesFolder` 指定。
- `.extractor/native/`：Oodle 原生解壓縮函式庫（macOS 從核准原始碼本機編譯，其他平台用固定雜湊的發布版，見上文「原生函式庫」）；可用 `--tools-dir` 改指其他目錄。
- 維護者自行放置的反組譯工具（例如 Ghidra、IDA Pro）也放在這裡。

### 正式發布輸出目錄（`data/palworld/`，納入版控）

- `manifest.json`：版本清單（`buildId`、`gameVersion`、各模組筆數與 SHA-256、三語來源、`assets.palIcons` 覆蓋率／授權／總體積／總雜湊）。
- `pals.json`、`breeding.json`、`passives.json`、`active-skills.json`、`partner-skills.json`、`items.json`、`progression.json`：七大結構化官方資料模組（UTF-8 無 BOM、純 LF）。
- `l10n/zh-Hant.json`、`l10n/en.json`、`l10n/ja.json`：三語官方文字表。
- `assets/pals/<PalId>.webp`：299 張以帕魯內部主鍵命名的輕量 WebP 頭像（Git LFS 追蹤）。
