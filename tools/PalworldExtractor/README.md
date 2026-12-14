# PalworldExtractor CLI（`.NET 9` 跨平台拆包工具）

本工具是「帕魯配種世界線」的資料線 CLI，資料來源是維護者自己持有的 Steam 版遊戲本體與 Windows 版專用伺服器（ADR-0005）。三個指令：

| 指令 | 用途 |
| --- | --- |
| `unpack`（工單 02） | 從遊戲檔案拆出**第一手檔案**放進 `.cache/` |
| `interpret`（工單 03） | 只讀 `.cache/`，解讀出 `data/palworld/` 的全部資料與圖示，不連網路 |
| `verify-breeding` | 以機制規則原型（`tools/PalworldMechanics`）的子代物種規則求全配對，與釘選的 PalCalc 黃金基準交叉驗證 |

macOS（Apple Silicon／Intel）是主要開發環境，Windows 也能執行。遊戲路徑一律唯讀。

舊的 `sync`、`extract`、`probe`、`build-id`、`download`（以 SteamCMD 下載 Linux 版專用伺服器為來源）與 PalCalc 頭像來源已在工單 03 移除。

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

全部是離線夾具測試，不依賴遊戲檔案、`.cache/`、網路或 Ghidra：

- `Unpack/`：路徑設定的優先順序與錯誤訊息、匯出清單解析、指紋快取判斷、版本不一致時拒絕執行、貼圖固定結構解析、Ghidra／JDK 位置解析與 Oodle 雜湊核對。
- `Interpret/`、`Extract/`、`Assets/`、`Validation/`：`.cache/` JSON 讀取、解讀規則（取得管道、說明文字佔位符）、圖示管線與驗證閘門、閘門失敗時不動既有資料。

---

## `interpret`：資料解讀（工單 03）

```bash
# 在專案根目錄執行；先跑過 unpack
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- interpret
```

只讀 `.cache/`，**過程不連網路**：

1. 讀 `.cache/manifest.json`（沒有就要求先執行 `unpack`），並確認資料表裡 `DefaultGame.ini` 的版本與 unpack 記錄的遊戲版本一致。
2. 解讀 `.cache/server-pak/` 的 CUE4Parse JSON（`Interpret/CachedPakJsonReader.cs`），產出帕魯、配種、被動技能、主動技能、夥伴技能、道具、養成與三語文字表。說明文字裡的 `{...}` 佔位符依遊戲的代入規則換成數值（夥伴技能依 0★～4★ 各解一次，見 `Extract/DescriptionPlaceholders.cs`）。
3. 由 `.cache/client-pak/textures/` 的遊戲貼圖產生五類圖示（`Assets/GameIcons.cs`），轉成最長邊 128 px 的 WebP：

   | 類別 | 鍵 | 貼圖來源 |
   | --- | --- | --- |
   | `pals` | `pals.json` 的帕魯 ID | `DT_PalCharacterIconDataTable`（列鍵不分大小寫） |
   | `items` | `items.json` 不重複的 `iconName` | `DT_ItemIconDataTable`（列鍵不分大小寫） |
   | `elements` | 9 個屬性鍵 | `UI/Main_Menu/T_Icon_element_NN`（編號不照 `EPalElementType` 順序，逐一目視核對） |
   | `work` | 12 個工作適應性鍵 | `UI/InGame/T_icon_palwork_NN` |
   | `ui` | `breeding_farm`、`alpha`、`lucky`、`nocturnal`、`gender_male`、`gender_female`、`mutation` | 見 `GameIconCatalog.UiTextures` |

   唯一例外：花冠葉泥泥（`PlantSlime_Flower`）在圖示表沒有列，暫用葉泥泥的頭像，只能經由 `GameIconCatalog.PalPortraitSubstitutes` 例外清單。
4. 驗證閘門（`Validation/DatasetValidator.cs`）全部通過才原子替換 `data/palworld/`；任何一項沒過，既有資料完全不動，結束碼為 `1`。閘門包含跨表參照、三語文字缺漏、**殘留的 `{...}` 佔位符**、**五類圖示覆蓋率 100%**、WebP 格式與尺寸，以及相對前版的筆數退化（`--allow-regression` 才放行）。

| CLI 選項 | 預設值 | 說明 |
| --- | --- | --- |
| `--cache-dir <dir>` | `<repo-root>/.cache` | unpack 的輸出 |
| `--output-dir <dir>` | `<repo-root>/data/palworld` | 發布目錄 |
| `--allow-regression` | — | 允許模組筆數比前版少 |
| `--repo-root <dir>` | 往上找 `.git` 的目錄 | 以上預設值的基準目錄 |

`manifest.json` 的 `firstHand` 記錄第一手版本：遊戲版本、四個輸入檔（兩個 pak、兩個主執行檔）的大小與 SHA-256，以及本次讀過的全部 `.cache/` 檔案（路徑＋SHA-256）的總指紋。`assets/sources.json` 記錄每張圖示取自哪張遊戲貼圖。欄位說明與已知缺口見 `data/palworld/README.md`。

## `verify-breeding`：子代物種規則的黃金基準交叉驗證

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- verify-breeding
```

以工單 04 的子代物種規則（`tools/PalworldMechanics` 的 `Species/ChildSpeciesRule.cs`，依虛擬碼 0x142D1ACF0 重寫）求 `data/palworld/` 全部無序親代對的子代，與 PalCalc 的 `breeding.json` 比對；兩種性別配置子代不同的親代對拆成兩筆，其餘記為不分性別。只比對一般配種的物種，不含頭目形態與突變。

黃金基準釘在 PalCalc commit `4cfaac212b26aad5941423be6eee8050b79a9fa3`（SHA-256 `2d2fb8cbf6cca14b456689ccbbf9f5a8104e94ba11adcd1c39fbf880d79c0548`）。不給 `--golden` 時讀 `.cache/golden/palcalc/breeding.json`，沒有快取才下載（這是本工具唯一會連網路的地方）；下載內容或既有快取的 SHA-256 不符都會拒用、不寫入快取。`--golden` 指定的本地檔不檢查釘選，報告結論只對釘選版本有意義。結束碼：全部吻合 0、有差異 1。

| CLI 選項 | 說明 |
| --- | --- |
| `--data-dir <dir>` | 已發布資料目錄（預設 `<repo-root>/data/palworld`） |
| `--golden <file>` | 本地 PalCalc `breeding.json`（不檢查釘選） |
| `--refresh-golden` | 忽略快取，重新下載釘選版本 |
| `--output <file>` | JSON 報告輸出路徑 |
| `--json` | 以 JSON 格式輸出 |
