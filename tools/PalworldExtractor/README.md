# PalworldExtractor CLI（`.NET 9` 跨平台官方資料探測與拆包工具）

本工具為「帕魯配種世界線」專案的官方 Dedicated Server 拆包與資料管線 CLI，遵循 [ADR-0001](../../docs/adr/0001-server-first-data-pipeline.md)，支援 Windows、macOS 與 Linux，不需任何 OS 專屬 shell 腳本，也不需登入 Steam 帳號。

## 環境需求

- **.NET 9 SDK**（`dotnet --version` 需為 `9.0.x`）
- **磁碟空間**：約 5 GB（存放於專案根目錄 `.cache/`，已由 `.gitignore` 排除）
- **macOS（Apple Silicon / M 系列）特別注意**：
  - Valve 官方提供的 macOS 版 SteamCMD 為 x86_64 執行檔，需透過 **Rosetta 2** 執行。
  - 若系統尚未安裝 Rosetta 2，CLI 會在引導階段自動偵測並中止，請先於終端機執行以下指令安裝後再重試：
    ```bash
    softwareupdate --install-rosetta --agree-to-license
    ```

## 常用指令

在專案根目錄下執行同一組跨平台指令：

### 1. 查詢 Steam Build ID（遠端最新 vs 本機快取）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- build-id
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- build-id --json
```

### 2. 匿名下載／更新 Palworld Linux Dedicated Server（App ID `2394010`）

```bash
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- download
```

### 3. 執行 Dedicated Server 探測報告（支援選填 `--usmap`）

```bash
# 自動引導 SteamCMD → 下載／更新 Server → 無 .usmap 裸讀探測並輸出 .cache/probe-report.json
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe

# 若本機 .cache/palworld-server 已下載，略過 SteamCMD 直接探測
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe --skip-download

# 指定外部 .usmap 映射檔或自訂封裝檔目錄與報告輸出路徑
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe \
  --pak-dir /path/to/Pal/Content/Paks \
  --usmap /path/to/Mappings.usmap \
  --output .cache/custom-probe-report.json
```

### 4. 抽取核心帕魯、配種／突變／蛋糕、技能／夥伴技能、道具、數值養成、取得方式與三語本地化（第一層跨表與覆蓋率驗證＋原子性發布）

```bash
# 使用本機快取之 Dedicated Server 抽取並發布至 data/palworld/（含 l10n/zh-Hant.json、l10n/en.json、l10n/ja.json）
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- extract --skip-download

# 若預期此次版本筆數會較前版縮減，明確加上 --allow-regression 放行退化防線
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- extract --skip-download --allow-regression

# 指定自訂輸出目錄、選填外部 .usmap，或指定本機官方客戶端 Paks 目錄作為 ADR-0001 本地化缺漏備援
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- extract \
  --pak-dir .cache/palworld-server/Pal/Content/Paks \
  --client-pak-dir /path/to/PalworldClient/Pal/Content/Paks \
  --output-dir data/palworld \
  --usmap /path/to/Mappings.usmap
```

### 5. 配種公式黃金交叉驗證（第二層驗證 vs `tylercamp/palcalc`）

```bash
# 以 data/palworld/ 計算全配對，並自動下載快取或使用既有的 PalCalc breeding.json 比對
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- verify-breeding

# 指定本地黃金基準檔案並輸出 JSON 報告
dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- verify-breeding \
  --data-dir data/palworld \
  --golden .cache/golden/palcalc/breeding.json \
  --output .cache/breeding-verify-report.json
```

### 6. 執行自動化測試

```bash
dotnet test tools/PalworldExtractor/PalworldExtractor.sln
```

## 快取與原生相依說明

- `.cache/steamcmd/`：依當前作業系統自動下載對應的官方 SteamCMD 執行檔（Windows `.zip`、macOS/Linux `.tar.gz`）。
- `.cache/palworld-server/`：透過 `+@sSteamCmdForcePlatformType linux` 匿名下載之 Palworld Linux Dedicated Server（約 4.9 GB）。
- `.cache/native/`：由於 Palworld 封裝檔採 Oodle 壓縮，CLI 首次執行 `probe` 時會依當前 OS 與 CPU 架構自動從開源 `WorkingRobot/OodleUE` Release 下載對應的 Oodle 解壓縮動態函式庫並快取於此。
