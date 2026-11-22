# 05: 可插拔頭像補齊與一鍵跨平台 sync 總管線

**What to build:** 依據 Ticket 01 對伺服器頭像貼圖的實測結果，實作可插拔的帕魯頭像資產補齊模組（若伺服器端確實精簡掉頭像，則依 ADR-0001 支援從本機 Steam 客戶端或 MIT 授權來源如 `tylercamp/palcalc` 同步並轉為適合 Git LFS 與網頁載入的輕量格式，同時稽核與帕魯清單的覆蓋率）。接著將全流程收斂為跨 Windows、macOS 與 Linux 的單一一鍵 `sync` 命令：自動檢查遠端 Steam Build ID，若與已發布 manifest 相同且未帶 `--force` 則秒速略過；若有更新則依序執行下載／更新 Server → 全模組抽取 → 資產補齊 → 雙層驗證閘門 → 原子性寫入正式輸出目錄，並附上清楚的跨平台（含 macOS Rosetta 2）操作說明。

**Blocked by:** 02: 核心帕魯與配種管線＋雙層驗證閘門, 04: 三語本地化匯出（zh-Hant / en / ja）與官方詞彙表補齊

**Status:** ready-for-agent

- [x] 實作可插拔帕魯頭像補齊模組（符合 ADR-0001 授權規範），可透過設定或參數切換來源，並於驗證閘門稽核頭像覆蓋率與對應檔案存在性
- [x] 圖片資產格式與體積適合納入既有 Git LFS 追蹤規範，不造成倉庫膨脹
- [x] 單一跨平台 `sync` 命令在 Windows 與 macOS 皆可一鍵跑完完整更新流程：未更新 Build ID 時自動略過、支援 `--force` 強制重建、任何驗證閘門失敗時不更動既有正式輸出
- [x] 補齊離線端對端測試（涵蓋「Build ID 未變略過」、「強制重建」、「驗證失敗回滾／不覆蓋」情境）並於本機實際跑通一次完整 `sync`
- [x] 撰寫清楚的跨平台執行與維護文件（涵蓋 Windows、macOS 含 Rosetta 2 注意事項、選填 `--usmap` 應急流程與常用參數）

## Comments

### 2026-11-23 實機同步與驗證結果

- **可插拔帕魯頭像補齊與 ADR-0001 授權防線**：
  - 鎖定 `CUE4Parse 1.2.2` 不升級，採用純 MIT 授權且跨 Windows／macOS（ARM64+x64）／Linux 免系統依賴之 `SkiaSharp 4.157.0`（含 `SkiaSharp.NativeAssets.Linux.NoDependencies`）與純託管 `BCnEncoder.Net 2.3.0`（MIT／Unlicense）。
  - 實作 `IPalIconSourceProvider` 與 `AssetLicensePolicy`（僅放行 `Official-Local-Client` 與 MIT／Apache-2.0／BSD／ISC／CC0／Unlicense，主動拒絕 GPL 與非商業授權），內建三種可切換來源：`palcalc`（MIT，`tylercamp/palcalc` `PalCalc.UI/Resources/Pals/*.png` 附 `.cache/assets/palcalc/` 磁碟快取）、`client`（透過伺服器 `DT_PalCharacterIconDataTable` 映射路徑讀取本機官方 Steam 客戶端 `UTexture2D` 並解碼 BCn/BGRA8）與 `dir`（本機匯出目錄）。
  - 統一轉檔為輕量 WebP（`data/palworld/assets/pals/<PalId>.webp`，預設最大邊長 `128px` 且不放大原圖），實測 299 張帕魯頭像由 4.1 MB PNG 壓縮至 **1,201,270 bytes（約 1.15 MB，平均 ~3.9 KB/張）**，且經 `git check-attr filter` 驗證皆納入 `.gitattributes` 的 Git LFS 追蹤。
- **一鍵跨平台 `sync` 總管線與雙層驗證＋原子發布**：
  - 新增 `sync` 子命令串接遠端 Steam Build ID 檢查（未變更且未帶 `--force` 時秒速略過）→ SteamCMD 下載／更新（支援 `--branch` 一致傳遞 `-beta`）→ 全模組抽取 → 帕魯頭像補齊 → 第一層驗證閘門（結構、跨表、三語本地化、頭像 100% 覆蓋率／授權／WebP 檔頭／檔案存在性與 `palIcons` 退化防線）→ 第二層配種公式黃金交叉驗證 → `AtomicDatasetPublisher` 單一交易原子性發布與復原（任一閘門失敗絕不覆蓋既有 JSON 與已發布頭像）。
- **實機與離線測試驗證**：
  - 本機實機 `sync --force` 完整跑通：Build ID `25247047`（遊戲版本 `1.0.5.102999`）、299/299 帕魯頭像（100.00% WebP）、第二層配種公式黃金驗證 **44,851 / 44,851（100.00%）PASS**；隨後執行無 `--force` 之 `sync` 實測秒速略過。
  - `dotnet build -c Release` 通過，`dotnet test tools/PalworldExtractor/PalworldExtractor.sln` **77 / 77 離線測試全數通過**。
- **跨平台文件**：已更新 `tools/PalworldExtractor/README.md`，補齊 Windows／macOS（含 Apple Silicon Rosetta 2 偵測與安裝）／Linux 操作方式、可插拔頭像來源切換、`--usmap` 與官方大改版應急流程及完整參數說明。
