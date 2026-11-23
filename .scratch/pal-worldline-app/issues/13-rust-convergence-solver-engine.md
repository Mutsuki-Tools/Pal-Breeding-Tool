# 13: Rust 非窮舉「鎖定世界線收束」純求解深模組與離線基準驗證

**What to build:** 在 Ticket 09 的單步機率、平滑時間成本核心與純語意 `PedigreeGraph` 契約之上，建置與 SQLite 存檔層及 Tauri 框架**完全解耦**之**功能 3「鎖定世界線收束」純 Rust 非窮舉求解深模組與純記憶體 `JobManager`**（**僅依賴 Ticket 09**，接受純記憶體輸入 `(GameDataset, OwnedPals, Budget, Goal, CancelToken, ProgressSink)`，可與前端與存檔層完全平行開發與離線壓測；對接 `SaveSession` 與 Tauri Event 之 IPC 整合收口於 Ticket 14）：
1. **v1 清晰範圍與精準靜態可達性快篩（零誤殺）**：
   - v1 聚焦 **5 種官方配種用蛋糕＋起始親代帕魯性轉藥**（不含被動植入體手術與金幣；未解鎖帕魯手術台時不可用性轉藥；第 1～N 代一律靠繁殖骰出性別）。
   - **修正快篩零誤殺**：毫秒級靜態快篩檢查：① 若目標被動含 `canRandomRoll == false && isMutationExclusive == false` 且勾選分頁無人持有（如傳說、突襲頭目限定），立即回報無解；**豁免 5 項 `isMutationExclusive: true` 被動**（改驗 `maxGen` 內是否存在可觸發突變並傳遞至目標物種之路線）；② 若目標指定 ≥ 2 項非目標物種自學之遺傳主動技能且特製蛋糕（`Cake05`）為 `disabled / 0`，立即回報無解；③ 若目標指定無果實遺傳技且勾選分頁無人已裝備（亦無自然學習者可於 **`maxGen - 1` 代內**產出以保留至少 1 代遺傳給目標物種；**以實際可配對產出判定［含已持有同種自交］，絕不寫死排除 `ignoreCombi`**）或全部蛋糕預算為 `0 / disabled` 或物種於 `maxGen` 內不可達，立即回報結構化無解原因。
2. **無漏洞非窮舉演算法（嚴格逐代展開 ＋ 有限維度帕累托剪枝 ＋ 起始親代等價壓縮）**：
   - **起始親代等價個體壓縮與物理性別互斥**：搜尋前先將起始親代同物種且具完全相同目標相關特徵（性別、目標被動子集、雜質數、關鍵潛力值、目標主動技能子集）之個體壓縮，每等價類最多保留 2 隻（滿足自交需求），避免大量重複工具帕魯導致分支爆炸；**嚴禁同一起始親代個體 UUID 在同一條 DAG 路線中同時承擔「未性別轉換」與「已性別轉換」兩種性別角色**（若路線同時需要同特徵之公與母，必須綁定 2 隻不同 UUID 個體）。
   - **中繼世代主動技能規則（起始親代第 0 代 vs 第 $g \ge 1$ 代子代）**：起始親代（第 0 代）嚴格依帕魯終端已裝備主動技能計算；第 $g \ge 1$ 代新孵出之中繼個體假設可透過升級習得並自由裝備 Ticket 09 `GameDataset::inheritableLearnset` 中任一 `canInherit == true` 之主動技能，並卸除非目標主動技能以消除遺傳稀釋。
   - **嚴格逐代展開（`g = 1..maxGen`，$\text{gen}(\text{child}) = \max + 1$，支援 2+2 收束，禁止同層水平循環與同個體自交）＋ 優先產出早期候選解**：
     - **帕累托支配精準化（防誤殺與防維度失控）**：
       - 資源維度**僅納入使用者設為有限正整數（`limited`）的素材**（至多 6 維：5 蛋糕＋1 性轉藥）；
       - **必含 `generation`（代數越小越優）與 `junkPassiveCount`（僅含指定被動模式下仍保留 `junk > 0` 中間態，僅終點強制 `junk == 0`，較少雜質嚴格優勢）作為最小化維度**，徹底防止高代數錯誤支配低代數；
       - 狀態鍵涵蓋 `(species, targetPassiveMask, potentialBucket［含蘑菇／豪華蔬菜蛋糕 +1..+5 臨界區不與低潛力混桶，中間代採保守下界條件化代入下一代公式］, targetActiveSkillMask, gender)`，且每個狀態鍵設帕累托點數上限（如保留時間最優前 $K$ 個非支配點）＋每代 Beam Width 上限；
       - **頭目帕魯目標（`isAlpha`）不進中間狀態鍵**，僅於最終目標節點計入 5%／100% 乘數。
   - **嚴禁中途合併蛋糕（消除假最優）**：不同有限蛋糕組合在搜尋途中屬帕累托不可比較而並存；**「同拓撲分支僅保留期望時間最低之蛋糕方案」嚴格延至最終抵達目標節點彙整 Top-$N$ 時執行**。
3. **精確 DAG 計費、Top-$N$ 多樣性去重與浮點安全**：
   - **DAG 計費與去重規則**：整條路線總期望時間定義為去重後所有唯一配種步驟之期望時間可加總和 $\sum_{e \in \text{DAG}} \mathbb{E}[T_e]$（突變步驟統一呼叫 Ticket 09 `expected_mutation_time(...)`，蛋糕數仍依 $p_{\text{hit}}$ 計算）；同中間種不同性別（`X♂` 與 `X♀`）不可合併去重（必須分孵兩隻或複用 Ticket 09 廣義贈券收集公式 $T(p_M)+T(p_F)-T(p_M+p_F)$［突變步驟採 $T_{\text{mut}}$ 排容］與 `Cake03` 期望數 $K(p)$）；同一起始親代個體跨步共用（須同性別）與性別轉換不重複計次；預算門檻之期望蛋糕總和採**浮點容差進位 `(sum - 1e-9).ceil()`** 防止浮點誤差把剛好 `1.0` 誤進位成 `2` 拒選。
   - **確保 Top-$N$ 多樣性**：最終去重鍵採 **「物種配對 DAG 拓撲＋是否突變＋起始親代物種與性別轉換狀態（不含起始親代個體 UUID）」**，避免 10 條結果被同一棵物種樹塞滿；回傳前 $N$ 條（`1–20` 條，預設 10 條），同分時依序以「較少帕魯性轉藥 → 較少特殊蛋糕 → 較少世代數」排前。
   - **純語意輸出、純記憶體 `JobManager` 與離線基準測試**：輸出 Ticket 09 純語意 `PedigreeGraph`（不含 2D 縮圖座標）與完整耗材明細；純記憶體 `JobManager` 管理 `jobId`、取消權杖與進度回呼（`foundRoutesCount`、`bestExpectedSeconds`、`currentDepth`、`exploredStates`）；內建可重現之離線標準壓測 Fixture（模擬 150～200 隻帕魯、3～4 代 4 項被動＋高潛力下限，附品質檢核）。
- **開發參照位置**：`data/palworld/{breeding,pals,passives,active-skills}.json`、`tools/PalworldExtractor/src/PalworldExtractor.Cli/Breeding/BreedingSolver.cs`、`docs/research/palworld-v1-game-systems.md`（§3.2、§4、§6）、`GLOSSARY.md`。

**Blocked by:** 09: Rust 單步配種、精確離散遺傳機率與平滑時間成本核心（含即時模擬 IPC）

**Status:** ready-for-agent

- [ ] 純求解核心與純記憶體 `JobManager` 完全與 SQLite／Tauri 解耦（僅依賴 Ticket 09），直接輸出 Ticket 09 純語意 `PedigreeGraph`
- [ ] 靜態快篩正確豁免 5 項 `isMutationExclusive: true` 被動、攔截缺 `Cake05` 之多項遺傳主動技能、確認無果實遺傳技非目標學習者可於 `maxGen - 1` 代內產出，並攔截無源非隨機被動
- [ ] 演算法通過全面 `cargo test`：驗證含 `generation` 與 `junkPassiveCount` 最小化之有限維度帕累托不誤殺、禁同一起始親代 UUID 兼具未性轉與性轉雙性別、中繼世代 `palLearnsets` 可遺傳主動技能規則、DAG 去重可加總期望時間與廣義贈券收集、中途不合併蛋糕保留「留稀缺蛋糕給最終代」真最優解、Top-$N$ 不含 UUID 去重多樣性、起始親代等價壓縮、浮點容差進位與 `isAlpha` 僅計於終點
- [ ] 內建可重現標準壓測 Fixture 驗證（Release 模式下 5 秒內產出首組高品質解且取消訊號即時響應）
