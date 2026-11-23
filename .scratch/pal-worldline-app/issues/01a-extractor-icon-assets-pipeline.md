# 01a: 零登入網路圖示管線擴充（授權白名單分離＋統一資產接縫＋4 類圖示）

**What to build:** 擴充既有資料拆包工具的圖片資產管線，使其完全仰賴免帳號登入的公開網路資源（並保留本機客戶端與本機目錄可插拔覆寫）即可一鍵補齊新一代「帕魯配種世界線」所需的全部視覺圖示，同時嚴格符合既有拆包規格（`.scratch/palworld-server-extractor/spec.md` 與 `05-assets-fallback-and-sync-cli.md`）及修訂後 ADR-0001：
- **授權白名單分離**：將展示圖示授權白名單與本地化文字授權白名單解耦；僅對展示圖示資產白名單新增 SPDX 規範之 `CC-BY-SA-4.0`（附完整出處與轉檔修改署名，持續嚴格排除非商業 NC 與 GPL；本地化文字白名單維持不變）。
- **統一通用資產管線接縫**：將原先特化於帕魯頭像的同步、轉檔、驗證與原子性發布／殘留檔清理機制重構為通用多類資產管線，維持既有帕魯頭像欄位與既有 77 項自動化測試 100% 向後相容，避免為 4 類新資產複製 4 套平行邏輯。
- **4 類視覺圖示與唯一副檔名／檔名鍵契約**：
  1. **道具圖示（統一輕量 WebP，預設最大邊長 128px，納入 Git LFS）**：涵蓋全部 449 項帕魯相關道具對應之 181 種獨立 `iconName`（含已在道具清單中之金幣 `Money`；正確處理如 `Cloth`／`Cloth2` 共用 `iconName`）；預設經公開免登入 `palworld.wiki.gg` MediaWiki `imageinfo` API 以英文顯示名稱搭配重導向（`redirects=1`）下載快取並轉檔，達成 181/181 命中。
  2. **9 大屬性圖示與 12 項工作適應性圖示（各類別鎖定單一副檔名與與主資料鍵一致之檔名）**：透過公開免登入 Wiki 圖示（以對應英文顯示名如 `Neutral`/`Kindling` 映射內部鍵）或乾淨自繪 MIT 向量 SVG 同步，並設合理尺寸上限。
  3. **關鍵介面圖示（明確英文檔名鍵表與鎖定副檔名）**：涵蓋設施圖示（`pal_surgery_table`、`egg_incubator`、`breeding_farm` 轉為輕量 WebP）與純符號標記（`alpha`、`lucky`、`nocturnal`、`gender_male`、`gender_female`、`mutation` 等，對 Wiki 缺漏之 `lucky`／`nocturnal`／`mutation` 採乾淨自繪 MIT 向量 SVG；純文字 SVG 維持一般 Git 文字追蹤不進 LFS）。
- **版本清單與跨平台 CLI 完整服務**：將所有新資產覆蓋率、來源、授權署名、尺寸與雜湊納管至版本清單與單一交易原子發布／回滾流程，整合至跨平台一鍵 `sync` 命令並更新工具操作文件。
- **開發參照位置**：
  - 既有拆包工具資產與驗證接縫：`tools/PalworldExtractor/src/PalworldExtractor.Cli/Assets/{PalIconModels.cs（特別是 L71 AssetLicensePolicy 拆分點）,IPalIconSourceProvider.cs,PalIconProcessor.cs}`、`Validation/{DatasetValidator.cs,AtomicDatasetPublisher.cs}`、`Cli/CliApp.cs`、`tools/PalworldExtractor/README.md`。
  - 道具清單與設定檔：`docs/adr/0001-server-first-data-pipeline.md`、`data/palworld/{items,manifest}.json`、根目錄 `.gitattributes`、以及既有規格 `.scratch/palworld-server-extractor/{spec.md,issues/05-assets-fallback-and-sync-cli.md}`。

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] 圖示與本地化授權白名單已解耦，僅圖示白名單新增 `CC-BY-SA-4.0`（附完整署名），仍拒絕非商業與 GPL 來源
- [ ] 建立統一多類資產同步、驗證與原子發布接縫，既有帕魯頭像輸出契約與全部既有 `dotnet test` 100% 向後相容
- [ ] 零帳號登入即可透過 CLI 一鍵同步全部 181 種獨立道具圖示、9 屬性、12 工作適應性與明確鍵名之介面圖示（鎖定各類別唯一副檔名與尺寸上限，二進位進 Git LFS、純文字 SVG 維持文字追蹤）
- [ ] 補齊離線自動化測試（涵蓋缺檔、授權拒絕、共用 `iconName` 去重與重導向解析）並實跑一次跨平台 `sync` 全部通過
