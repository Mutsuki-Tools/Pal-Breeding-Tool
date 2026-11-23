# 09: Rust 單步配種、精確離散遺傳機率與平滑時間成本核心（含即時模擬 IPC）

**What to build:** 在 Rust 後端建置高內聚、無視覺幾何耦合之單步配種、精確遺傳機率、平滑流水線時間成本核心與純語意 `PedigreeGraph` 共用契約，並暴露供功能 1 直接呼叫的 Tauri `simulate_breeding` IPC 接縫：
1. **官方物種配種求解器（離線 100% 黃金驗證）**：
   - 實作完整官方配種規則：250 組特殊配種組合（支援雙親順序**雙向對稱匹配**，涵蓋闇巫貓×焰巫狐 2 組親代性別限定特殊配種組合）→ 同種繁殖（採同種必產自身以對齊 44,851 黃金基準口徑）→ 標準配種池（排除 `ignoreCombi` 與特殊專屬子代，正確處理奧滄鯨邊界）→ 繁殖力平均公式 → 最近距離 → 配種優先序（`combiDuplicatePriority` **降序**）決勝 → 資料表序（`internalIndex` 升序）。
   - 使用 Ticket 01b 匯出之**固定路徑離線黃金檔 `tests/fixtures/golden-breeding-44851.tsv.gz`** 執行自動化測試，零外網達成 **100.0000% 吻合**；並於 `GameDataset` 暴露共用學習技查詢介面（`lv1Learnset`、`inheritableLearnset`）供 Ticket 13 直接複用。
2. **突然變異（突變帕魯蛋）離散子代分布與嚴格機率守恆**：
   - 依 Ticket 01b 補齊之官方離散突變算式與 `excludesIgnoreCombi: true`（排除 38 隻不可突變子代物種；**同種雙親 `d = 0` 與含 `ignoreCombi` 之雙親本身皆照常可觸發突變，`ignoreCombi` 僅排除子代候選池**），計算觸發機率（基礎 `0.01`、豪華蔬菜蛋糕加 `+2%`＝`0.03`）與各候選突變子代精確機率分布；突變子代保底頭目帕魯（100%）、自帶 `2★` 階級（`initialRank - 1`）與三項潛力獨立均勻於 `[90, 100]`（共 **11** 個整數；**`Cake04` 豪華蔬菜蛋糕的 3% 突變分支直接跳過親代潛力與 `+1..+5` 加值，`+1..+5` 僅套用於 97% 正常分支**）。
   - **嚴格機率守恆（測試容差 `1e-12`）**：正常分支全機率乘以 $(1 - r_{\text{mut}})$，確保正常分支＋突變帕魯蛋分支總和恆為 `1.0`（不會出現 103%）。
3. **精確離散解析遺傳機率引擎（免蒙地卡羅取樣）**：
   - **被動技能（0–4 格，雙檔加權雜質壓縮 DP 與精確 `MutationPassives` 實機規則）**：
     - 正確計入隨機池 85 項被動之非均勻權重（73 項 `weight=100`、12 項彩虹 `weight=5`，總權重 7360），將非親代／非目標隨機雜質拆為雙維 `(junk_w100, junk_w5)`（至多 15 種組合，零 17.3 倍誤差且毫秒級完成）；一般配種明確區分第一階段 1-based 繼承（`[4,3,2,1]` → 1/2/3/4 個）與第二階段 0-based 新增（`[4,3,2,1]` → 0/1/2/3 個），採乾淨無放回剩餘池抽樣（不刻意復現遊戲極小跳過 Bug），明訂雙親合計 0 被動邊界、特製蛋糕 `Cake05` 不足 4 格強制補滿 4 格之規則，並明文註記配種不自動附帶種族天生被動。
     - **突變帕魯蛋 `MutationPassives` 實機精確規則（對齊 `v1.0.5.102999/evidence.md`）**：
       - **非 `Cake05`**：① 自 `AddMutationPal`（5 項等權）抽 1 項 `m`、自 `AddPal && Rank>3`（12 項等權，與前者互斥）抽 1 項 `h`；② 自 `unique(A ∪ B) \ {m, h}` **直接無放回抽滿 `min(2, |pool|)` 個（不經 `[4,3,2,1]` 繼承骰子）**；③ 若不足 4 格，**直接以 `AddPal`（85 項 100/5 權重）無放回補滿至 4 格（不經 `[4,3,2,1]` 新增骰子）**；子代恆為 4 格（故「僅含指定被動」指定 `< 4` 項時達標率必為 `0`）。
       - **`Cake05`＋突變**：① 先完整執行 `OrdinaryPassives(A, B, Cake05)` 得有序 4 格 `[r0, r1, r2, r3]`；② 自 `HighRank12 \ {r0, r1, r2, r3}` 等權抽 1 項 `h`；③ 自 `Mut5 \ {r0, r1, r2, r3, h}` 等權抽 1 項 `m`；④ 輸出 **`[m, h, r0, r1]`**（排除基準為截斷前全 4 格，再截斷擠掉 `r2, r3`）。
   - **3 項潛力值（非獨立 `[3,2,1]` 7 子模式解析機率＋單項 PMF 輸出）**：
     - 忠實依官方 6 個合併互斥子集機率（`{HP}:3/18`、`{ATK}:3/18`、`{DEF}:3/18`、`{HP,ATK}:2/18`、`{HP,DEF}:2/18`、`{HP,ATK,DEF}:5/18`）計算三項單向下限（`≥ X`）之聯合達標機率與各單項 0–100 離散 PMF（未繼承 `[0,100]` 共 **101** 個整數；疊加蘑菇／豪華蔬菜蛋糕 `+1..+5` 於 `100` 之機率質量堆疊）。
   - **頭目帕魯（5% / 突變 100%）與主動技能／遺傳技**：
     - 嚴格依 `canInherit == true` 過濾（排除 216 項專屬主動技能與 `Psychokinesis`）；明訂子代 Lv 1 自學主動技能恆為 100% 達標，但親代若裝備可遺傳之同主動技能仍會進入遺傳池稀釋其他主動技能機率；非 `Cake05` 單步同時要求 ≥ 2 項非 Lv 1 自學主動技能時機率為 `0`；`Cake05` 以「已習得庫聯集」判定 100% 繼承；**v1 機率計算不計入突變帕魯蛋額外附贈之隨機主屬性主動技能（僅於介面文字說明）**。
4. **數值穩定之精確流水線並行孵化時間成本模型、廣義贈券收集與純語意 `PedigreeGraph` 契約**：
   - 對齊官方設定採用 **「巨大帕魯蛋孵化時間（小時）」**（預設 `1.0` 小時，允許 `0`＝秒孵，依 3 檔除數 `12 / 2 / 1` 換算各蛋種孵化秒數 $B$）與單次配種牧場基礎產蛋秒數 $A$（不計被動加速）、孵化器數 $C \in [1, 999]$、單次產蛋數 $b \in \{1, 2\}$。
   - 依真實並行流水線遞迴 $F_k = \max(\lceil k/b \rceil A, F_{k-C}) + B$ 對 $N \sim \text{Geom}(p)$ 實作**零截斷誤差且防浮點消去之精確閉合期望時間函式 $T(p)$**：
     - **$b = 1$（一般／蘑菇／豪華蔬菜／特製蛋糕）**：若 $B \le C \cdot A$（含秒孵 $B=0$）則 $T(p) = \frac{A}{p} + B$；若 $B > C \cdot A$ 則計算 `one_minus_qC = -(C as f64 * (-p).ln_1p()).exp_m1()`、$W = 1 / \text{one\_minus\_qC}$，並以嚴格正值之截斷幾何直接求和 $\mathbb{E}[r] = \frac{\sum_{r=1}^{C} r p (1-p)^{r-1}}{\text{one\_minus\_qC}}$（杜絕 $p = 10^{-12}$ 時 $\frac{1}{p}-C(W-1)$ 災難性消去變負），得 $T(p) = \mathbb{E}[r] \cdot A + W \cdot B$。
     - **$b = 2$（蔬菜蛋糕雙蛋）**：若 $B \le \lfloor C/2 \rfloor A$（含 $B=0$ 或大 $C$）直接採 $O(1)$ 數值穩定快速路徑 $T(p) = \frac{A}{p(2 - p)} + B$；其餘情境令週期 $P = \text{lcm}(2, C)$，精確穩態自 $k > P$ 起始且週期增量解析恆等式恆為 $\Delta = \max(\frac{P}{2}A, \frac{P}{C}B)$，分母 $1 - q^P$ 一律以 `-(P as f64 * (-p).ln_1p()).exp_m1()` 防極小 $p$ 消去，精確閉合式為：
       $$T(p) = \sum_{k=1}^{P} p q^{k-1} F_k + \frac{1}{1 - q^P} \sum_{r=1}^{P} p q^{P+r-1} F_{P+r} + \frac{q^{2P}}{1 - q^P} \Delta$$
       （同時涵蓋奇偶 $C$ 之啟動瞬態，容差 `< 1e-9`）；`p = 0` 回傳 `null`（絕不輸出 `Infinity`/`NaN`）。
   - **全站統一突變時間函式 `expected_mutation_time(p_hit, r_mut, A, B, C, b)`（供功能 1／2／3 全部突變步驟共用）**：
     - 遊戲內 `PalEgg_MutationPal` 與正常屬性蛋 100% 肉眼可分，故全站統一採「捨棄正常蛋、僅將突變帕魯蛋送入孵化器」實戰口徑（但**總產蛋數 $1/p_{\text{hit}}$ 與期望蛋糕數仍依 $p_{\text{hit}}$ 計算**：$b=1$ 為 $1/p_{\text{hit}}$、$b=2$ 為 $K(p_{\text{hit}})=\frac{1}{p_{\text{hit}}(2-p_{\text{hit}})}$，因捨棄之正常蛋照常消耗蛋糕）。
     - 令 $p_{\text{cond}} = p_{\text{hit}} / r_{\text{mut}}$、有效突變帕魯蛋平均到達間隔 $A_{\text{eff}} = \frac{A}{b \cdot r_{\text{mut}}}$、單顆到達流 $b_{\text{eff}} = 1$（指定突變物種採 $B_{S^*}$；任意突變子代採候選池加權 $\bar{B}_{\text{mut}} = \sum_{i} P(S_i \mid \text{mut}) B_i$）：
       - **$B \le C \cdot A_{\text{eff}}$（產蛋主導，涵蓋所有預設參數）**：$b=1$ 採精確式 $\frac{A}{p_{\text{hit}}} + B$；$b=2$（蔬菜蛋糕）採精確產蛋＋單次孵化式 $\frac{A}{p_{\text{hit}}(2 - p_{\text{hit}})} + B$（消除漏計 $b=2$ 造成之 2 倍高估）。
       - **$B > C \cdot A_{\text{eff}}$（孵化器主導）**：以 $b_{\text{eff}} = 1$、$A_{\text{eff}} = \frac{A}{b \cdot r_{\text{mut}}}$ 與 $p_{\text{cond}}$ 代入 $b=1$ 數值穩定閉合式 $\mathbb{E}[r(p_{\text{cond}})] \cdot A_{\text{eff}} + \frac{B}{1 - (1 - p_{\text{cond}})^C}$（確定性平均間隔近似模型，於 $B \ll C A_{\text{eff}}$ 與 $B \gg C A_{\text{eff}}$ 皆漸近精確）。
   - **共用廣義贈券收集與蛋糕期望輔助函式（供 Ticket 12／13 複用）**：當同一步須同時取得公母且 $p_M + p_F \le 1$（涵蓋突變與功能 3 遺傳條件）時，精確期望蛋數為 $\frac{1}{p_M}+\frac{1}{p_F}-\frac{1}{p_M+p_F}$、精確流水線期望時間直接採排容公式 $T(p_M)+T(p_F)-T(p_M+p_F)$（突變步驟改採 $T_{\text{mut}}(p_{M,\text{hit}})+T_{\text{mut}}(p_{F,\text{hit}})-T_{\text{mut}}(p_{M,\text{hit}}+p_{F,\text{hit}})$）；`Cake03` 雙蛋期望蛋糕數為 $K(p)=\frac{1}{p(2-p)}$（雙性別為 $K(p_M)+K(p_F)-K(p_M+p_F)$）。
   - **統一定義前後端共用純語意 `PedigreeGraph` DTO 與 `simulate_breeding` 雙分支目標試算 IPC**：
     - `PedigreeGraph` 供 Ticket 11／12／13 共同消費（零 2D 座標耦合），含確定性 `nodeId`、世代層數、物種、`isDirectMutation`／`dependsOnMutation`、`isRelay`、性別展示語意、起始親代持有摘要與性別轉換標記、雙親交合邊（推薦蛋糕、機率、單次配種時間 $A$、單顆蛋孵化時間 $B$、該步期望時間、是否突變邊）與累計期望資源。
     - `simulate_breeding` Tauri IPC 支援指定 **正常子代分支** 或 **突變帕魯蛋分支（指定特定突變物種 $S^*$ 或任意突變子代）**：
       - 指定 $S^*$：$p_{\text{hit}} = r_{\text{mut}} \cdot P(S=S^*\mid\text{mut}) \cdot P(\text{passive}\mid\text{mut}) \cdot P(\text{potential}\mid\text{mut}) \cdot P(\text{alpha}\mid\text{mut}) \cdot P(\text{gender}\mid S^*) \cdot P(\text{active}\mid S^*)$（突變保底頭目，目標選非頭目時 $P(\text{alpha})=0$）；
       - 任意突變子代（因候選種性別比與 Lv 1 自學主動技能相異，嚴格依候選池條件展開加權）：$p_{\text{hit}} = r_{\text{mut}} \cdot P(\text{passive}\mid\text{mut}) \cdot P(\text{potential}\mid\text{mut}) \cdot P(\text{alpha}\mid\text{mut}) \cdot \sum_{i} P(S=S_i\mid\text{mut}) \cdot P(\text{gender}\mid S_i) \cdot P(\text{active}\mid S_i)$；
       - 突變分支期望時間直接呼叫上述 `expected_mutation_time(...)`，並同步回傳「總期望產蛋數 $1/p_{\text{hit}}$」與「需孵化突變帕魯蛋數 $1/p_{\text{cond}}$」。
- **開發參照位置**：
  - 44,851 黃金配種對照實作：`tools/PalworldExtractor/src/PalworldExtractor.Cli/Breeding/BreedingSolver.cs`（含 `combiDuplicatePriority` 降序，同種必產自身係對齊 `.cache/golden/palcalc/breeding.json` 44,851 黃金基準口徑）。
  - 官方資料與實機組語規則：`data/palworld/{breeding,pals,passives,active-skills}.json`、`docs/research/palworld-v1-game-systems.md`（§3.2、§4、§6；本票採乾淨無放回被動 DP，不復現 L131 跳過小 Bug），以及 `tylercamp/palcalc` 之 `PALWORLD-BREEDING-MECHANICS.md` 與 `docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md`。

**Blocked by:** 01b: 拆包公式常數、佔位符解析、坐騎修補與精簡離線黃金基準, 04: 封存舊版、建立 Tauri v2 專案骨架、綠色可攜安全資產協定與 i18n 底座

**Status:** ready-for-agent

- [ ] 配種公式以離線壓縮 44,851 黃金基準檔通過 `cargo test` 達成 100.0000% 吻合（含雙向對稱性別限定特殊組合、奧滄鯨與花冠葉泥泥邊界）
- [ ] 被動 DP 正確採 `(junk_w100, junk_w5)` 雙檔加權（消除 17.3 倍誤差），並完整覆蓋 0 被動雙親、`Cake05`、突變帕魯蛋（`Cake04` 3% 突變分支跳過 `+1..+5`）與僅含指定／允許其他模式；潛力值正確實作 `[3,2,1]` 7 子模式、101／11 離散基數與單項 PMF；正常＋突變分支在 `1e-12` 容差內嚴格守恆
- [ ] 精確流水線並行孵化閉合公式通過與直接遞迴模擬比對（容差 `< 1e-9`），覆蓋 $b=1$ 雙區間與極小 $p=10^{-12}$ 零負值消去、$b=2$ 奇數 $C$ 瞬態（如 $A=300, B=450, C=3$）與 $O(1)$ 快速路徑、廣義贈券收集 $T(p_M)+T(p_F)-T(p_M+p_F)$、`Cake03` 期望蛋糕數 $K(p)$、$B=0$ 與 $p=0$ 回傳 `null`
- [ ] 定案並匯出純語意 `PedigreeGraph` 共用契約（零 2D 座標，含交合點 3 項時間欄位）與 `simulate_breeding` Tauri IPC 接縫，全部 `cargo test` 離線毫秒級通過
