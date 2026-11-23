# 01b: 拆包公式常數、佔位符解析、坐騎修補與精簡離線黃金基準

**What to build:** 補齊官方資料庫中 4 項關鍵數值、取得管道與文字缺口，讓後續桌面端圖鑑與 Rust 精確機率／求解引擎具備 100% 準確、無破字、可離線驗證的上游官方資料（維持既有 77 項自動化測試 100% 向後相容）：
1. **產蛋／孵化基準常數與突變離散公式結構化**：
   - 於配種規則資料補齊單次配種牧場基礎產蛋秒數（`300.0s`，註：`DefaultPalWorldSettings.ini` 與 `probe-report.json` 均未暴露此常數，須以實機／C++ 預設基準結構化寫入並附 `constantsSource` 標註與不計被動加速前提），以及對齊官方伺服器預設設定之巨大帕魯蛋基礎孵化時間常數（小時制基準 `1.0` 並對照 3 檔除數 `12 / 2 / 1`）。
   - 依實機組語驗證結果，將突變目標繁殖力離散隨機分布算式與明確旗標（排除 `ignoreCombi` 之 38 隻物種，確認突變池僅限可配種且非 `ignoreCombi` 物種）結構化寫入配種規則資料。
2. **修補上游坐騎、夥伴技能與配種取得管道（含花冠葉泥泥、貝菈諾娃與聯動種）漏拆**：
   - 修正奧滄鯨（`KingWhale`）實測為空中飛行坐騎但 `mountType`/`canRide`/`tags` 漏抓的拆包瑕疵，並一併檢核其餘 `tags` 為空的 7 隻帕魯補齊合規機能分類。
   - **修正 `PalAcquisitionExtractor.cs` 三項實機取得管道錯誤**：
     1. 修正 L490 特殊配種組合篩選條件為 `!(c.ParentA == c.Child || c.ParentB == c.Child)`（原本僅排雙親皆己、漏排單方自親），藉此移去 **貝菈諾娃（`NightLady`）** 與 6 隻 `Yakushima*` 聯動種之錯誤 `breeding_unique` 標記；
     2. 移去 **花冠葉泥泥（`PlantSlime_Flower`）** 因在一般與突變池均 100% 被原種遮蔽所誤標之 `breeding_standard`／`breeding_mutation` 標籤；
     3. 依實機突變算式實際可達值域（`[11, 1860]` 共 143 種）標記 `breeding_mutation`，避免對 `combiRank >= 1870` 且永遠不可突變到達之 118 種誤標。
3. **夥伴技能與被動技能描述佔位符完整解析**：
   - 納管伺服器既有之夥伴技能附文表（`DT_PartnerSkillAppendText`），解析全部三語（`zh-Hant` / `en` / `ja`）共 20 種夥伴技能佔位符，並妥善保留／提供 0★～4★ 濃縮 5 階數值陣列以供圖鑑無損呈現。
   - 針對被動技能描述之 `{EffectValue1..4}`，注意既有 `PassiveSkillExtractor.ExtractEffects` 會跳過空槽，故必須**直接自原始未壓縮槽位讀取數值**，並正確區分需取絕對值（如「冷卻時間延長 15%」）與須保留負號（如「防禦 -30%」）之語意，達成三語零原始 `{...}` 破字。
4. **匯出精簡壓縮版離線 44,851 黃金配對基準**：
   - 提供 CLI 步驟將鎖定版本之 44,851 黃金配對基準匯出為固定路徑 **`tests/fixtures/golden-breeding-44851.tsv.gz`**（約 150 KB，格式 `parentA\tparentB\tchild` 含明確欄位順序），存放於獨立測試基準目錄（**絕不放入正式發行資料庫目錄**以免肥大綠色發行包，亦不直接提交 9 MB 未壓縮純文字 JSON 膨脹 Git 歷史），供後續 Ticket 09 Rust 引擎 `cargo test` 零外網 100% 驗證。
- **開發參照位置**：
  - 既有拆包模組：`tools/PalworldExtractor/src/PalworldExtractor.Cli/Extract/{CoreModels,CoreDataExtractor,PartnerSkillExtractor,PassiveSkillExtractor,LocalizationExtractor,LocalizationModels,PalAcquisitionExtractor}.cs`、`Validation/DatasetValidator.cs`、`Breeding/GoldenBreedingVerifier.cs`、`Cli/CliApp.cs`。
  - 實機設定與組語權威來源：`.cache/palworld-server/DefaultPalWorldSettings.ini`、`.cache/probe-report.json`（含 `DT_PartnerSkillAppendText.uasset` 路徑）、`.cache/golden/palcalc/breeding.json`、`docs/research/palworld-v1-game-systems.md`，以及 `tylercamp/palcalc` 倉庫之 `PALWORLD-BREEDING-MECHANICS.md` 與 `docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md`。

**Blocked by:** None (can start immediately; may run in parallel with 01a)

**Status:** ready-for-agent

- [ ] 配種資料補齊官方產蛋／孵化基準時間常數（含 `constantsSource`）、明確之突變離散隨機分布結構與排除 `ignoreCombi` 旗標
- [ ] 奧滄鯨飛行坐騎漏拆，以及 `PalAcquisitionExtractor.cs` 單方自親（`NightLady` 與 `Yakushima*`）、花冠葉泥泥（`PlantSlime_Flower`）與 143 種實際突變可達集標記皆已修復，並檢核全數空白標籤夥伴技能
- [ ] 三語本地化中全部夥伴技能與被動技能描述完成佔位符解析（含正確正負號與未壓縮槽位對應，並保留 5 階濃縮數值資料），自動化驗證確認零未解析 `{...}` 佔位符
- [ ] 成功匯出精簡壓縮版（< 500 KB）離線 44,851 黃金配對基準至 `tests/fixtures/golden-breeding-44851.tsv.gz`，不汙染正式資料庫輸出；全部 `dotnet test` 與配種黃金驗證 100% 通過
