# 《幻獸帕魯》子代物種與突然變異機制查證報告（R3）

- **查證日期**：2026-11-24
- **對應遊戲版本**：Steam Dedicated Server buildId `25247047`、gameVersion `1.0.5.102999`
- **一手資料快照**：`DT_PalMonsterParameter`（753 列）、`DT_PalCombiUnique`（258 列）、`BP_PalGameSetting` CDO、`DA_BreedingItemEffectData`，皆以 CUE4Parse 1.2.2 於本機 Linux 伺服器 `Pal-LinuxServer.pak` 重新讀出；執行檔 `PalServer-Linux-Shipping` 以 `strings`、反射描述子與少量機器碼人工解碼查證。
- **相關報告**：[`palworld-v1-game-systems.md`](palworld-v1-game-systems.md)、`palworld-data-sources.md`（工單 03 已歸檔到本機 `.archive/docs/research/`）、[`palworld-terminology-audit.md`](palworld-terminology-audit.md)、[`palworld-breeding-tools-landscape.md`](palworld-breeding-tools-landscape.md)。被動技能、潛力值與階級細節由 R1 負責，本報告只確認是否保底。

---

## 摘要：影響配種計算的關鍵結論

1. **一般配種的子代物種**依序如下：先比對特殊配種組合（依親代 `Tribe`，可附性別條件，取第一個符合列），不符合時取「雙親繁殖力和的一半，無條件進位」，再加上蛋糕的 `CombiRankBonus`（限制在 0–10，目前 5 種蛋糕都是 0）。接著在候選池中取繁殖力最接近者。距離相同時，`CombiDuplicatePriority` 較大者勝；仍相同時，取資料表順序在前者。候選池排除 `IsBoss`、`IgnoreCombi`，以及在任何特殊配種組合中當過子代的列。〔A/D〕
2. **遊戲沒有獨立的「同種繁殖必得同種」規則**。同種結果完全由「同種特殊配種組合（共 122 列）＋繁殖力公式」導出。在 299 個可收錄物種中，只有 2 種的同種配種不會得到自己：`KingWhale` 奧滄鯨 × 奧滄鯨 → `DomeArmorDragon` 磐甲龍；`PlantSlime_Flower`（花冠外觀的葉泥泥）× 同種 → 普通 `PlantSlime` 葉泥泥。這兩種也是僅有的**無法配種取得**物種。拆包工具（`breeding.json` 的 `sameSpeciesProducesSelf: true`）與 PalCalc 產出的配對表都把這 2 組寫成「得到自己」，與 PalCalc 自己的反組譯結論互相矛盾。〔A/D〕
3. **`IgnoreCombi` 的精確意義**：該物種**不會被任何繁殖力計算（一般配種與突然變異）選為子代**，只能經由特殊配種組合產出。它**不影響**該物種當親代，也不影響特殊組合比對與頭目轉換。可收錄物種中共有 38 隻帶此旗標：傳說、高塔頭目、突襲頭目系、奧滄鯨與 11 隻聯動帕魯。〔A/D〕
4. **一般配種的頭目帕魯機率**：`Combi_BossPalRate = 0.05`，由 `BP_PalGameSetting` 覆寫（原生預設值為 0.1）。每顆非突變蛋各擲一次，與親代是否為頭目無關。成功時換成同 `Tribe` 第一個「`IsBoss` 且非高塔、非突襲、`BattleBGM≠Predator`」的列。親代為頭目時，存檔角色 ID 是 `BOSS_*`，但其繁殖力與 `Tribe` 都和一般形態相同，**對子代物種沒有影響**。〔A/D；5% 與「和親代無關」另有 C〕
5. **突然變異機率**：基礎 `Combi_MutationRate = 0.01`（此值不在 CDO，本報告直接從 Linux 執行檔建構子的立即值讀出），加上蛋糕的 `MutationRateBonusPercent × 0.01`。只有豪華蔬菜蛋糕為 +2%，合計 3%。觸發判定與親代物種無關，同種、`IgnoreCombi` 傳說當親代時一樣會觸發。〔常數 A；觸發條件 D；1%/3% 另有 C〕
6. **突然變異的子代物種**（完整算式見 §3.3）：
   `目標繁殖力 = 四捨五入(0.5×較低親代繁殖力) + 四捨五入(0.4×|雙親差|) + 1 + 隨機整數[0, max(四捨五入(0.1×較低親代繁殖力),1) − 1]`
   接著取最接近者。突變候選池**保留特殊組合子代**（亞種等），但仍排除 `IsBoss` 與 `IgnoreCombi`，所以**傳說與聯動帕魯永遠不會是突變結果**。可能的目標值落在 11–1860，因此繁殖力大於 1860 的物種也不會出現。最終可被突變配出的物種共 **143 種**，與 PalDB「Mutation = Yes」清單逐一相符。〔A/D，另有 C 交叉驗證〕
7. **突變保底**：一律換成頭目形態（所有可被突變配出的 143 種都有頭目形態，所以這項保底不會落空）、`Combi_MutationInitialRank = 3`（階級 2 星）、`Combi_MutationMinTalent = 90`（潛力值 90–100），被動與主動技能另有專屬規則（細節屬 R1）。〔常數 A；用途 D＋C〕
8. **不是每個物種都有頭目形態**：10 隻聯動帕魯（`YakushimaBoss001` 克蘇魯之眼除外的 Yakushima 系）沒有符合條件的頭目列。牠們全都是 `IgnoreCombi`，不會成為突變結果，因此「突變必為頭目」實際上沒有反例；一般配種的 5% 頭目判定落在牠們身上時不產生效果。〔A/D〕

---

## 1. 範圍

| 主題 | 涵蓋 | 不涵蓋（負責報告） |
|---|---|---|
| 一般配種子代物種 | 繁殖力平均、取整、最近值與決勝、蛋糕 `CombiRankBonus`、同種繁殖、特殊配種組合全表（含性別條件）、旗標語意、逐物種可得性 | 配種所需時間（未查） |
| 突然變異 | 觸發機率、蛋糕加成、觸發條件、物種分布算法、與 PalCalc 的一致性 | 突變蛋孵化時間、蛋型體積（R2） |
| 突變保底 | 是否保底頭目、階級、潛力值範圍、被動 | 被動與潛力值抽選細節（R1） |
| 頭目帕魯 | 一般配種的頭目機率、親代為頭目的影響 | 野外頭目、幸運帕魯生成 |
| `Combi_*` 常數 | `BP_PalGameSetting` 全部 10 個 `Combi_*` 屬性 | 其他遊戲設定 |

---

## 2. 方法與來源

### 2.1 證據等級

| 等級 | 意義（本報告的適用方式） |
|---|---|
| **A** | 直接讀到的一手資料。包含 pak 資料表／資料資產的欄位值，以及本報告在 Linux 執行檔中**直接解碼**的機器碼立即值與反射描述子位移（§3.4）。 |
| **B** | 只有執行檔反射名稱（函式、屬性、列舉字串）佐證，沒有讀到值或邏輯。 |
| **C** | 多個獨立社群來源一致。 |
| **D** | 單一來源或推論。PalCalc 對 Windows 執行檔的反組譯（[`evidence.md`](https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md)，審查日 2026-10-21～29）品質很高，但仍屬單一來源。 |
| **A/D** | 輸入資料為 A，套用的演算法來自 PalCalc 反組譯（D）。本報告的逐物種表格大多屬此類。 |

### 2.2 本機一手程序

1. 在暫存目錄建立一次性 .NET 9 主控台專案，複製拆包工具的 `Cue4ParseAssetArchiveReader` 等讀取程式碼（**未修改** `tools/`），把 4 個資產完整輸出為 JSON：`DT_PalMonsterParameter`（753 列，依序列化順序）、`DT_PalCombiUnique`（258 列）、`BP_PalGameSetting`（CDO 共 348 個覆寫屬性）、`DA_BreedingItemEffectData`。
2. 對 `PalServer-Linux-Shipping` 執行 `strings`，篩選 `Combi`、`Mutation`、`Breed`、`Egg`、`Boss`、`Rare` 等反射名稱（§3.4、§5）。
3. 找出 `Combi_*` 名稱字串的位址，再搜尋指向它的 UE 反射描述子（`FPropertyParams`）。描述子 `+56` 的 uint32 就是 `UPalGameSetting` 內的成員位移。接著在建構子中找出寫入這些位移的指令，解碼立即值（§3.4）。
4. 用 Python 依 PalCalc 還原的虛擬碼（含 float32 捨入、`CVTSS2SI` 銀行家捨入與 `>>1`）重寫選種程序，對 299 個可收錄物種的 44,850 組親代（含同種、兩種性別方向）完整模擬一般配種與突然變異的所有隨機分支（§4 逐物種表）。
5. 交叉比對：(a) PalCalc golden `breeding.json`（DB v28，44,851 列）只有 2 列不同，即摘要第 2 點的兩組同種配種；(b) PalDB 繁中「Breed Combi」表的 Mutation 欄共 143 個「Yes」，與本模擬的可被突變配出集合**完全一致**；(c) GameWith 實例「棉悠悠 × 棉悠悠 → 突變得到碧海龍」落在模擬分布內（碧海龍 1830 恰好是目標值上限）。

### 2.3 網路來源概況

繁中：PalDB 繁中、巴哈姆特（本次未找到 1.0 突變專文，只沿用既有報告引用的精華區）、games.gg 繁中。英文：palworld.wiki.gg（Breeding、Mutated Egg、Talk:Breeding）、PalCalc、Palpedia、op.gg、allthings.how、GamingBolt。日文：GameWith、Game8（神ゲー攻略與 wikiwiki.jp 本次未找到對應頁面）。各來源的日期列於 §9。

---

## 3. 主題章節

### 3.1 一般配種的子代物種

#### 3.1.1 程序（PalCalc 反組譯，Windows `0x142e70570`／`0x142e713c0`；本報告以資料重現）

```text
FindChild(A, B, cake):
  1) 依 DT_PalCombiUnique 列序，找 (A.Tribe, B.Tribe) 任一方向相符、且兩側性別條件都通過的列
     （條件為 None 時接受任意性別）→ 回傳 ChildCharacterID
  2) target = ceil((A.CombiRank + B.CombiRank) / 2) + clamp(cake.CombiRankBonus, 0, 10)
  3) Nearest(target, 排除特殊組合子代 = true)

Nearest(target, excludeRecipe):
  依 DT_PalMonsterParameter 序列化順序走訪：
    跳過 IsBoss、IgnoreCombi、(excludeRecipe 且曾當過任何特殊組合子代)
    取 |CombiRank − target| 最小者；同距離者全部收集
  同距離多於 1 個：取 CombiDuplicatePriority 最大者（相同時保留先出現者）
  找不到時退回 SheepBall
```

| 結論 | 證據 |
|---|---|
| 平均值**無條件進位**（`ceil`），等同整數 `floor((A+B+1)/2)`。機器碼為 `-0.5 − sum`、`CVTSS2SI`、`SAR 1`，PalCalc 以合成資料驗證 1..9999 全部等於 `ceil(sum/2)`。 | D（PalCalc）；PalDB 繁中與既有報告口徑一致 → C |
| 蛋糕的繁殖力加成在進位**之後**加上，並限制於 0–10；5 種蛋糕的 `CombiRankBonus` 都是 0（一般蛋糕不在 `ItemEffectMap` 中，視為無效果）。 | 數值 A；限制範圍 D |
| 決勝規則：距離 → `CombiDuplicatePriority` 大者 → 資料表順序。全部 299 物種的繁殖力都是 10 的倍數，290 種的 `CombiDuplicatePriority = CombiRank×100`，所以一般配種的目標值剛好落在兩物種正中間（相差 5）時，**取繁殖力較高（較弱）的一方**。 | A/D |
| 例外：9 個亞種的優先序很小（571–581，例：`BlueDragon_Ice` 578），但牠們都是特殊組合子代，只會進入突變候選池，在突變平手時必定落敗。 | A |
| 資料表順序只在 3 組「繁殖力與優先序都相同」時有作用：`PinkCat`／`Quest_Farmer03_PinkCat`、`PlantSlime`／`PlantSlime_Flower`、`SheepBall`／`Quest_Farmer03_SheepBall`。三組都由前者（一般物種）勝出。 | A/D（與 PalCalc 表格一致） |
| 遊戲的一般候選池共 186 列，等於本專案 `isStandardBreedable = true` 的 184 物種，再加 2 個任務專用列（`Quest_Farmer03_*`，因平手落敗而永遠不會勝出）。**遊戲不檢查** `CombiRank` 範圍、`IsPal` 或 `IsUncapturable`。 | A/D |
| 親代的繁殖力以存檔角色 ID 查表。頭目親代（`BOSS_*`）的繁殖力與一般形態相同（只有 48 個 `PREDATOR_*` 列是 9999，但這些列 `IsUncapturable = true`，玩家無法持有），特殊組合也依 `Tribe` 比對，所以**頭目親代不影響子代物種**。 | A/D |

#### 3.1.2 同種繁殖

- `DT_PalCombiUnique` 有 122 列同種組合：其中 7 列的物種未實裝，另有 1 列與 `HerculesBeetle_Ground` 重複。所有特殊組合子代都擁有同種組合，因此同種配種會得到自己。
- 一般物種同種配種時，目標值就等於自己的繁殖力，距離為 0，自然得到自己。
- **例外 2 種**〔A/D〕：
  - `KingWhale` 奧滄鯨：`IgnoreCombi = true`，**沒有**同種組合，繁殖力 20。目標值 20 時最近的合格物種是 `DomeArmorDragon` 磐甲龍（30）。
  - `PlantSlime_Flower`：與 `PlantSlime` 繁殖力、優先序相同，序列化順序較後，所以雙親都是花冠型也只會得到普通葉泥泥（PalCalc 原文以此為反例）。
- 社群口徑：palworld.wiki.gg 列出「只能由同種配出」的 22 隻，與本表「僅同種特殊組合」中非聯動帕魯的 22 隻相符〔C〕。

#### 3.1.3 特殊配種組合

- 資料表共 258 列。扣除 7 列未實裝物種（`PinkKangaroo` 等 7 種同種列，這些物種的列為 `IgnoreCombi`、繁殖力 9999、圖鑑編號 −1）與 1 列重複後，**有效 250 列**，與 `data/palworld/breeding.json` 相同。palsphere／Atlas 的「257 筆」是去除重複但保留未實裝列的數字。〔A〕
- **性別條件只有 2 列**〔A〕：第 80 列 `CatMage` 闇巫貓 ♂ ＋ `FoxMage` 焰巫狐 ♀ → `FoxMage_Dark` 幽巫狐；第 81 列 闇巫貓 ♀ ＋ 焰巫狐 ♂ → `CatMage_Fire` 熾巫貓。
- 258 列中沒有「相同親代、不同子代」的衝突（PalCalc 同結論），所以「取第一個符合列」在目前資料下不影響結果。〔A/D〕
- 特殊組合子代共 121 個角色 ID，全都被排除在一般候選池之外；其中 55 個可被突然變異配出。〔A/D〕
- 全表見 §4.2。

#### 3.1.4 蛋糕與繁殖力

| 內部 ID | 官方繁中 | `BreedCount` | `TalentBonus` | `MutationRateBonusPercent` | `CombiRankBonus` | `bInheritAllActiveSkills` | `PassiveInheritCountOverride` |
|---|---|---:|---|---:|---:|:-:|---:|
| `Cake` | 蛋糕 | （不在表內，視為 1） | — | — | — | — | — |
| `Cake02` | 蘑菇蛋糕 | 1 | 1–5 | 0 | 0 | false | 0 |
| `Cake03` | 蔬菜蛋糕 | 2 | 0 | 0 | 0 | false | 0 |
| `Cake04` | 豪華蔬菜蛋糕 | 1 | 1–5 | 2 | 0 | false | 0 |
| `Cake05` | 特製蛋糕 | 1 | 0 | 0 | 0 | true | 4 |

〔A，`DA_BreedingItemEffectData` 本次重新讀出，與既有報告一致〕結論：**目前沒有任何蛋糕會改變一般配種的子代物種**。

### 3.2 旗標的精確意義

| 旗標 | 來源 | 精確意義 | 證據 |
|---|---|---|---|
| `IgnoreCombi` | 遊戲欄位 `DT_PalMonsterParameter.IgnoreCombi` | 在一般與突變的 `Nearest` 中都會跳過，所以只能由特殊組合產出。不阻擋當親代、不阻擋特殊組合比對（含當子代）、不參與頭目轉換條件。 | A/D |
| `IsBoss` | 遊戲欄位 | 同樣在 `Nearest` 中跳過；同時也是頭目轉換的目標條件。 | A/D |
| `isBreedable` | **本專案衍生**（`CoreDataExtractor`：`0 < CombiRank < 9999`） | 299 物種全部為 true，**不代表能被配出**（例：奧滄鯨）。只能解讀為「繁殖力有效、可當親代」。 | A（程式碼） |
| `isStandardBreedable` | **本專案衍生**（`isBreedable && !IgnoreCombi && 非特殊組合子代`） | 等於遊戲一般候選池與可收錄物種的交集（184 種），語意正確。 | A/D |
| 特殊組合子代 | `DT_PalCombiUnique.ChildCharacterID` | 遊戲用全部 258 列判斷；拆包工具只用有效的 250 列。差異的 7 個子代本來就是 `IgnoreCombi`，**不影響結果**。 | A |

**能否當親代**：`EPalBreedStoppedReason` 只有 `None／NoPair／GenderMismatch／NoItem／NoPower／SlotFull`，沒有和物種相關的停止原因〔B〕。PalCalc 的配對表也收錄傳說、聯動帕魯與一般物種的異種配對（例：空渦龍 × 棉悠悠 → 浪刃武士）〔D〕。結論：299 物種都可當親代；沒有雄性 0% 或 100% 的物種（雄性機率最低 10%：女皇蜂、騎士蜂、貝菈諾娃、貝菈露潔），所以每種都能湊出異性配對〔A〕。

### 3.3 突然變異

#### 3.3.1 觸發

| 項目 | 結論 | 證據 |
|---|---|---|
| 基礎機率 | `Combi_MutationRate = 0.01`。CDO 未覆寫，原生建構子寫入 `0x3c23d70a`（float 0.01）至 `+0x1dd8`。 | **A**（本報告解碼 Linux 機器碼，§3.4）；與 PalCalc Windows `0x142f06bca` 相同 |
| 蛋糕加成 | `chance = clamp(0.01 + MutationRateBonusPercent × 0.01, 0, 1)`，只有豪華蔬菜蛋糕 +2% → 3%。 | 數值 A；公式 D；1%/3% → C（wiki、PalDB、GamingBolt、Palpedia、op.gg） |
| 判定格點 | `float(rand()&32767) × (1/32767) < chance`：1% 實為 328/32768 ≈ 1.001%，3% ≈ 3.003%，5% 頭目 ≈ 5.002%。 | D |
| 蔬菜蛋糕 | PalCalc：判定位於 `BreedCount` 迴圈內，**每顆蛋各擲一次**。 | D；PalDB／GamingBolt 稱「等同 2%」→ 與 Palpedia「共用一次判定」**衝突**（§6） |
| 親代條件 | 觸發只依機率與蛋糕，與親代物種無關。同種親代、`IgnoreCombi` 親代（傳說、聯動帕魯）都會觸發，而且突變會**跳過特殊組合**，所以傳說同種配種也有 1%/3% 機率產出別的物種（例：空渦龍 × 空渦龍 → 突變磐甲龍）。 | D；Palpedia 記錄「高階傳說同種突變固定得到磐甲龍」→ 與推導一致 |

#### 3.3.2 物種分布算法（PalCalc Windows `0x142e72ea0`；本報告以資料重現）

```text
a, b = 雙親 CombiRank；m = min(a,b)；d = |a−b|
R(x)  = UE RoundToInt：CVTSS2SI(float(x+x) + 0.5) >> 1（約等於四捨五入）
n      = max(R(m × Combi_MutationRandomCoefficient), 1)            # 0.1
target = max( Index(n) + R(m × Combi_MutationRankCoefficient)       # 0.5
                      + R(d × Combi_MutationRankDiffPenalty) + 1, 1) # 0.4
         其中 Index(n) 在 0..n−1 近似均勻
child  = Nearest(target, 排除特殊組合子代 = false)   # 仍跳過 IsBoss / IgnoreCombi
若同 Tribe 有合格頭目列 → 改為該頭目列（取代一般的 5% 判定）
```

- 突變候選池共 263 列，即一般池 186 列加上 77 個非 `IgnoreCombi`、非頭目的特殊組合子代。〔A/D，與 PalCalc 數字相同〕
- 目標值的實際範圍是 **11–1860**（上限來自兩隻聯動帕魯：3100 → 1551..1860）。繁殖力 ≥ 1870 的物種都不會出現；繁殖力 ≤ 1860 的非 `IgnoreCombi` 物種則**全部**可能出現（共 143 種）。〔A/D〕
- 突變目標約為「較低親代繁殖力的一半到六成」，所以突變結果通常比一般結果**稀有得多**。wiki 說「much rarer」〔C〕；Game8 說「同程度レア度」〔與資料**不符**〕。
- 突變**不使用** `CombiRankBonus`（目前也都是 0）。〔D〕

**實例**（全部分支枚舉；機率為該突變蛋落在各物種的比例）〔A/D〕：

| 親代 | 目標值 | 結果分布 |
|---|---|---|
| 棉悠悠 × 棉悠悠（3050） | 1526–1830（n=305） | 29 種平均分散，各約 3–5%，例：碧海龍 3.6%、桃蛛娘 4.9%、蒼焰狼 3.3%（GameWith 實測得到碧海龍） |
| 美露帕 × 美露帕（2720） | 1361–1632 | 28 種，例：曼波王、連理龍、冬丸 |
| 阿努比斯 × 阿努比斯（480） | 241–288 | 咒心岩傀 29.2%、泰鋒 20.8%、織夜鹿 20.8%、墨羅娜 20.8%、燎火舞伶 8.3% |
| 貝菈諾娃 × 貝菈諾娃（620） | 311–372 | 桃晶鯨 61.3%、靈曦龍 38.7% |
| 空渦龍 × 空渦龍（70）／奧滄鯨 × 奧滄鯨（20） | 36–42／11–12 | 磐甲龍 100% |
| 棉悠悠 × 空渦龍（3050／70） | 1228–1234 | 魅愛莉 100% |

#### 3.3.3 與 PalCalc、執行檔反射名稱的一致性（指定爭議 2）

| 檢查 | 結果 | 證據 |
|---|---|---|
| PalCalc 算式用到的 6 個設定名稱 | 執行檔中確有 `Combi_MutationRate`、`Combi_MutationRankCoefficient`、`Combi_MutationRankDiffPenalty`、`Combi_MutationRandomCoefficient`、`Combi_MutationMinTalent`、`Combi_MutationInitialRank`，另有 `PalEggMapObjectId_Mutation`、`EPalEggSpecialType::Mutation`、`bIsMutationEgg`、`bIsMutationPalEgg`、`MutationRateBonusPercent`、`AddMutationPal`、`MutationPalAssignableSkillMap` | B |
| 常數值與成員位移 | Linux 版位移（`+0x1dd8..+0x1df1`）與數值（0.01／0.5／0.4／0.1／90／3）和 PalCalc 的 Windows 反組譯**完全相同** | A |
| 物種分布 | 以 PalCalc 算式模擬得到的「可被突變配出 143 種」，與 PalDB 的「Mutation = Yes」143 種逐一相同；GameWith 實例與 Palpedia 的傳說同種實例都落在模擬分布內 | A/D＋C |
| PalCalc 求解器本身 | PalCalc 的估算**不計入**突變（機制文件明言），突變只存在於研究文件 | D |
| 結論 | PalCalc 的突變算法與拆包資料、執行檔反射名稱及本報告解碼的常數**一致，沒有發現矛盾**。比較邏輯本身（`Nearest`、`RoundToInt`）在 Linux 版未逐指令解碼，仍屬 D。 | — |

### 3.4 `BP_PalGameSetting` 全部 `Combi_*` 常數（範圍項目 5）

執行檔 `strings` 中以 `Combi_` 開頭的反射名稱**正好 10 個**。位移取自反射描述子 `+56`，類型取自 `EPropertyGenFlags`（`0x0` Byte、`0x3` Int、`0xa` Float、`0x16` Array、`0x19` Struct）。

| 名稱 | 位移／類型 | 生效值 | 值的來源 | 用途 | 證據 |
|---|---|---|---|---|---|
| `Combi_TalentInheritNum` | `+0x1d38` TArray<float> | `[3, 2, 1]` | CDO 覆寫 | 潛力值遺傳模式三組權重（R1） | A |
| `Combi_PassiveInheritNum` | `+0x1d48` TArray<float> | `[4, 3, 2, 1]` | CDO | 繼承親代被動 1–4 個的權重（R1） | A |
| `Combi_PassiveRandomAddNum` | `+0x1d58` TArray<float> | `[4, 3, 2, 1]` | CDO | 隨機追加被動 0–3 個的權重（R1） | A |
| `Combi_BossPalRate` | `+0x1d68` float | **0.05** | CDO 覆寫；原生預設為 `0x3dcccccd`＝0.1（建構子 `mov dword [rbx+0x1d68]`） | 一般配種轉為頭目的機率 | A |
| `Combi_MutationRate` | `+0x1dd8` float | 0.01 | 原生（CDO 未覆寫） | 突然變異基礎機率 | A |
| `Combi_MutationRankCoefficient` | `+0x1ddc` float | 0.5 | 原生 | 突變目標中「較低親代繁殖力」的係數 | A（值）／D（用途） |
| `Combi_MutationRankDiffPenalty` | `+0x1de0` float | 0.4 | 原生 | 突變目標中「雙親繁殖力差」的係數 | A／D |
| `Combi_MutationRandomCoefficient` | `+0x1de4` float | 0.1 | 原生 | 突變隨機偏移寬度＝較低親代繁殖力 × 0.1 | A／D |
| `Combi_MutationMinTalent` | `+0x1df0` uint8 | 90 | 原生 | 突變子代三項潛力值下限（上限 100） | A／D＋C |
| `Combi_MutationInitialRank` | `+0x1df1` uint8 | 3 | 原生 | 突變子代初始階級（3＝2 星） | A／D＋C |

原生建構子片段（Linux 檔案位移 `0x7021ba5`；`rbx` 為 `UPalGameSetting`）：

```text
0f 28 05 54 85 52 f9        movaps xmm0, [rip+…]     ; 常數向量 {0.01, 0.5, 0.4, 0.1}（檔案位移 0x54b100）
0f 11 83 d8 1d 00 00        movups [rbx+0x1dd8], xmm0 ; MutationRate／RankCoefficient／RankDiffPenalty／RandomCoefficient
48 c7 83 e8 1d 00 00 0…     mov qword [rbx+0x1de8], 0 ; PalEggMapObjectId_Mutation（CDO 另設為 PalEgg_MutationPal）
66 c7 83 f0 1d 00 00 5a 03  mov word [rbx+0x1df0], 0x035a ; MinTalent=90、InitialRank=3
```

相關但非 `Combi_*` 的設定：`PalEggMapObjectId_Mutation = PalEgg_MutationPal`（CDO，A）；`BossOrRarePal_TalentMin`（`+0x128`，原生預設 50，CDO 未覆寫，A）。後者是否套用在配種產生的頭目上**未查證**，屬 R1 範圍。

### 3.5 突變保底（範圍項目 3；只確認是否保底）

| 保底項目 | 是否保底 | 證據 |
|---|---|---|
| 頭目帕魯 | **是**。突變程序無條件嘗試換成頭目形態；所有可被突變配出的 143 種都有頭目形態，所以實際上 100%。 | A/D；C（wiki、GameWith、GamingBolt、Palpedia 實測） |
| 階級 | **是**，`Combi_MutationInitialRank = 3`（2 星）。 | A（常數）／C（GameWith、GamingBolt、Palpedia、PalDB） |
| 三項潛力值 | **是**，各自在 90–100 獨立抽選，跳過親代遺傳與蛋糕 +1～5 加成。 | A（常數）／D（用途）／C |
| 被動 | **是**（有特殊規則）：先抽 1 個突變限定被動（`AddMutationPal` 池共 5 個：寶寶保母、特殊體質、不死之身、重裝甲、凌空微步），再抽 1 個 Rank > 3 的被動，接著補親代被動與隨機被動；使用特製蛋糕時改為插入最前面再截斷為 4 個。細節交 R1。 | D；C（GameWith：第 1 格為突變限定、第 2 格為隨機彩虹） |
| 主動技能 | 額外嘗試 1 招與子代第一屬性相同、強度為 Strong 的可遺傳技能。 | D；C（GamingBolt） |
| 性別 | 不保底，依子代物種的雄性機率。 | D |

### 3.6 頭目帕魯（範圍項目 4）

- **機率**：每顆一般（非突變）蛋 `5%`（`Combi_BossPalRate`，A），判定與親代無關〔D；wiki「independent of its parents」→ C〕。若以「子代物種並且是頭目」計算，單蛋機率為 `(1 − 突變機率) × 0.05`，例如豪華蔬菜蛋糕為 0.97 × 5% ≈ 4.85%。特殊組合子代也會擲這次判定（`FindChild` 回傳後才判定）〔D〕；wiki 提到配種得到的傳說也可能是頭目〔C〕。
- **頭目親代**：存檔 ID 為 `BOSS_*`，繁殖力與 `Tribe` 都和一般形態相同，不影響子代物種與頭目機率〔A/D〕。
- **轉換目標**：同 `Tribe` 中**第一個** `IsBoss ∧ ¬IsTowerBoss ∧ ¬IsRaidBoss ∧ BattleBGM≠Predator` 的列，不是在 ID 前面加 `BOSS_`〔D；資料 A〕。特例：葉泥泥兩種外觀都轉為 `BOSS_PlantSlime`；奧滄鯨的頭目列是 `BOSS_KingWhale_otomo`（`BOSS_KingWhale` 是高塔頭目，不符合條件）〔A〕。
- **配種牧場以外**：連理龍、海誓龍的夥伴技能 `EggAlphaConversion` 在**撿起野外帕魯蛋**時有機率轉為頭目帕魯蛋（官方說明「撿到的帕魯蛋…變成頭目帕魯蛋」）。PalCalc 指出配種牧場直接孵化的蛋不經過這條路徑〔A（技能資料）／D〕。

### 3.7 指定爭議

#### 爭議 1：是否每個物種都有頭目形態？突變「必為頭目」在沒有頭目形態的物種上會怎樣？

- **結論**：不是。299 物種中有 289 種有符合條件的頭目列；**10 種沒有**，全是聯動帕魯：`YakushimaMonster001`（及 `_Blue`、`_Red`、`_Purple`、`_Pink`、`_Rainbow`）、`YakushimaMonster002`、`YakushimaMonster003`（及 `_Purple`）、`YakushimaBoss001_Small`。`YakushimaBoss001` 克蘇魯之眼則有 `BOSS_YakushimaBoss001`。〔A〕
- 突變程序在沒有頭目形態時保留一般形態〔D〕。但這 10 種都是 `IgnoreCombi`，不會被選為突變結果，所以**「突變必為頭目」實際上沒有例外**〔A/D〕。牠們只能經由聯動帕魯之間的特殊組合（第 116–179 列）產生，這時 5% 頭目判定沒有效果，產出必為一般形態〔A/D〕。

#### 爭議 2：PalCalc 的突變算法與拆包資料、執行檔是否一致？

- **結論**：一致（詳見 §3.3.3）。名稱層級 B；常數值與位移 A（本報告解碼）；物種集合與 PalDB 相符（A/D＋C）；比較邏輯仍為 D。

#### 爭議 3：聯動帕魯、貝菈諾娃等例外的配種行為

| 物種群 | 當親代 | 一般配種得到牠 | 突變得到牠 | 證據 |
|---|---|---|---|---|
| 聯動帕魯（11 隻 Yakushima，繁殖力 3100，`IgnoreCombi`，未登錄圖鑑） | 可以；和非聯動帕魯配種時用 3100 計算（例：綠史萊姆 × 棉悠悠 → 皮皮雞） | 只能透過聯動帕魯之間的特殊組合：綠史萊姆、洞穴蝙蝠只能同種配出，其餘可由跨色組合配出 | 不可能 | A/D |
| 貝菈諾娃 `NightLady`（620，雄性 10%） | 可以 | 同種，或 貝菈諾娃 × 貝菈露潔（第 68 列） | 不可能 | A/D；C（多數計算機） |
| 貝菈露潔 `NightLady_Dark`（130，雄性 10%） | 可以 | 只能同種 | 不可能 | A/D；Pindrop 稱不能配出 → 衝突 |
| 非聯動帕魯的「僅同種」22 隻（傳說、高塔頭目、傑諾系、旺財、歿殃等，含上列貝菈露潔） | 可以；異種配種用自身繁殖力計算 | 只能同種 | 不可能 | A/D；C（wiki 22 隻） |
| 奧滄鯨 `KingWhale`（20，`IgnoreCombi`，無同種組合） | 可以 | **無法配種取得**；同種配種得到磐甲龍 | 不可能 | A/D；多數計算機說同種得到自己 → 衝突 |
| 亞種與其他特殊組合子代（`IgnoreCombi = false`） | 可以 | 只能透過特殊組合 | 繁殖力 ≤ 1860 者可以（55 種） | A/D |

---

## 4. 逐項表格

### 4.1 逐物種表（299 個可收錄物種，依 `DT_PalMonsterParameter` 列序）

欄位說明：「特殊組合子代」＝曾出現在任何 `ChildCharacterID`；「一般候選池」＝`¬IsBoss ∧ ¬IgnoreCombi ∧ ¬特殊組合子代`（同本專案的 `isStandardBreedable`）；「突變候選池」＝`¬IsBoss ∧ ¬IgnoreCombi`；「一般配種取得方式」與「突變可配出」是枚舉 299×299 組親代與所有隨機分支的結果；本專案的 `isBreedable` 對全部物種都是 true，所以不另列欄。證據等級：A/D。

| 列序 | 內部 ID | 官方繁中名稱 | 繁殖力 | 配種優先序 | `IgnoreCombi` | 特殊組合子代 | 一般候選池 | 突變候選池 | 一般配種取得方式 | 突變可配出 | 頭目形態列 | 雄性機率 |
|---:|---|---|---:|---:|:-:|:-:|:-:|:-:|---|:-:|---|---:|
| 25 | `BadCatgirl` | 妮瞅莎 | 1250 | 125000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BadCatgirl` | 40% |
| 26 | `BlueberryFairy` | 梅莉姆 | 1390 | 139000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BlueberryFairy` | 40% |
| 340 | `BrownRabbit` | 詹兔曼 | 1680 | 168000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BrownRabbit` | 50% |
| 342 | `GoldenHorse` | 金馳獸 | 730 | 73000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GoldenHorse` | 50% |
| 344 | `TentacleTurtle` | 盔盔仔 | 2410 | 241000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_TentacleTurtle` | 50% |
| 345 | `TentacleTurtle_Ground` | 金盔仔 | 1330 | 577 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_TentacleTurtle_Ground` | 50% |
| 349 | `Anubis` | 阿努比斯 | 480 | 48000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `Boss_Anubis` | 50% |
| 350 | `Baphomet` | 炎魔羊 | 1470 | 147000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Baphomet` | 50% |
| 351 | `Baphomet_Dark` | 闇魔羊 | 1310 | 131000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Baphomet_Dark` | 50% |
| 352 | `Bastet` | 喵絲特 | 3040 | 304000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Bastet` | 50% |
| 353 | `Bastet_Ice` | 冰絲特 | 2750 | 275000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Bastet_Ice` | 50% |
| 354 | `Boar` | 草莽豬 | 2880 | 288000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Boar` | 50% |
| 355 | `Carbunclo` | 翠葉鼠 | 3020 | 302000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Carbunclo` | 50% |
| 356 | `ColorfulBird` | 炸蛋鳥 | 2730 | 273000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ColorfulBird` | 50% |
| 357 | `Deer` | 紫霞鹿 | 2710 | 271000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Deer` | 50% |
| 358 | `Deer_Ground` | 祇岳鹿 | 2580 | 258000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Deer_Ground` | 50% |
| 359 | `DrillGame` | 碎岩龜 | 1550 | 155000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_DrillGame` | 50% |
| 360 | `Eagle` | 天擒鳥 | 2570 | 257000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Eagle` | 50% |
| 361 | `ElecPanda` | 暴電熊 | 1020 | 102000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_ElecPanda` | 50% |
| 362 | `Ganesha` | 壺小象 | 3070 | 307000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Ganesha` | 50% |
| 363 | `Garm` | 獵狼 | 2680 | 268000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Garm` | 50% |
| 364 | `Gorilla` | 鐵拳猿 | 2140 | 214000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Gorilla` | 50% |
| 365 | `Gorilla_Ground` | 石掌猿 | 1880 | 188000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Gorilla_Ground` | 50% |
| 366 | `Hedgehog` | 電棘鼠 | 3030 | 303000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Hedgehog` | 50% |
| 367 | `Hedgehog_Ice` | 冰刺鼠 | 2850 | 285000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Hedgehog_Ice` | 50% |
| 368 | `Kirin` | 雷角馬 | 2270 | 227000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Kirin` | 50% |
| 369 | `Kirin_Ice` | 凌角馬 | 540 | 54000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Kirin_Ice` | 50% |
| 370 | `Kitsunebi` | 火絨狐 | 2990 | 299000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Kitsunebi` | 50% |
| 371 | `LittleBriarRose` | 荊棘魔仙 | 2690 | 269000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LittleBriarRose` | 50% |
| 372 | `Mutant` | 秘斯媞雅 | 2010 | 201000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Mutant` | 50% |
| 373 | `Penguin` | 企丸丸 | 2960 | 296000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Penguin` | 50% |
| 374 | `Penguin_Electric` | 閃丸丸 | 2490 | 572 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Penguin_Electric` | 50% |
| 375 | `RaijinDaughter` | 雷鳴童子 | 2400 | 240000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_RaijinDaughter` | 20% |
| 376 | `SharkKid` | 鯊小子 | 2550 | 255000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SharkKid` | 50% |
| 377 | `SharkKid_Fire` | 紅小鯊 | 2430 | 243000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_SharkKid_Fire` | 50% |
| 378 | `SheepBall` | 棉悠悠 | 3050 | 305000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SheepBall` | 50% |
| 379 | `Umihebi` | 覆海龍 | 590 | 59000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Umihebi` | 50% |
| 380 | `Umihebi_Fire` | 騰炎龍 | 170 | 17000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Umihebi_Fire` | 50% |
| 381 | `Werewolf` | 月鐮魔 | 2110 | 211000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Werewolf` | 50% |
| 382 | `WindChimes` | 吊縛靈 | 2780 | 278000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_WindChimes` | 50% |
| 383 | `WindChimes_Ice` | 冰縛靈 | 2510 | 251000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_WindChimes_Ice` | 50% |
| 384 | `Suzaku` | 朱雀 | 1200 | 120000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Suzaku` | 50% |
| 385 | `Suzaku_Water` | 清雀 | 740 | 74000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Suzaku_Water` | 50% |
| 386 | `FireKirin` | 火麒麟 | 1980 | 198000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FireKirin` | 50% |
| 387 | `FireKirin_Dark` | 邪麒麟 | 1870 | 187000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_FireKirin_Dark` | 50% |
| 388 | `FairyDragon` | 精靈龍 | 2280 | 228000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FairyDragon` | 50% |
| 389 | `FairyDragon_Water` | 水靈龍 | 1640 | 164000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_FairyDragon_Water` | 50% |
| 390 | `SweetsSheep` | 棉花糖 | 2820 | 282000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SweetsSheep` | 50% |
| 391 | `SweetsSheep_Ground` | 可可棉花糖 | 2030 | 203000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_SweetsSheep_Ground` | 50% |
| 392 | `WhiteTiger` | 冰棘獸 | 1040 | 104000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_WhiteTiger` | 50% |
| 393 | `Alpaca` | 美露帕 | 2720 | 272000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Alpaca` | 50% |
| 394 | `Serpent` | 滑水蛇 | 2440 | 244000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Serpent` | 50% |
| 395 | `Serpent_Ground` | 流沙蛇 | 1840 | 184000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Serpent_Ground` | 50% |
| 396 | `DarkCrow` | 黑鴉隱士 | 2370 | 237000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_DarkCrow` | 50% |
| 397 | `BlueDragon` | 碧海龍 | 1830 | 183000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BlueDragon` | 50% |
| 398 | `BlueDragon_Ice` | 碧月龍 | 1220 | 578 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_BlueDragon_Ice` | 50% |
| 399 | `PinkCat` | 搗蛋貓 | 2760 | 276000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_PinkCat` | 50% |
| 400 | `NegativeKoala` | 瞅什魔 | 3000 | 300000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_NegativeKoala` | 50% |
| 401 | `FengyunDeeper` | 雲海鹿 | 1960 | 196000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FengyunDeeper` | 50% |
| 402 | `VolcanicMonster` | 熔岩獸 | 1060 | 106000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_VolcanicMonster` | 50% |
| 403 | `VolcanicMonster_Ice` | 寒霜獸 | 600 | 60000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_VolcanicMonster_Ice` | 50% |
| 404 | `GhostBeast` | 噬魂獸 | 1710 | 171000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GhostBeast` | 50% |
| 405 | `RobinHood` | 羽箭射手 | 2260 | 226000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_RobinHood` | 50% |
| 406 | `RobinHood_Ground` | 山岳射手 | 2050 | 205000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_RobinHood_Ground` | 50% |
| 407 | `LazyDragon` | 佩克龍 | 1090 | 109000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_LazyDragon` | 50% |
| 408 | `LazyDragon_Electric` | 派克龍 | 770 | 77000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_LazyDragon_Electric` | 50% |
| 409 | `AmaterasuWolf` | 蒼焰狼 | 1670 | 167000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_AmaterasuWolf` | 50% |
| 410 | `LizardMan` | 龐克蜥 | 2670 | 267000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LizardMan` | 50% |
| 411 | `LizardMan_Fire` | 熱血蜥 | 2640 | 264000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_LizardMan_Fire` | 50% |
| 412 | `BluePlatypus` | 衝浪鴨 | 2980 | 298000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_BluePlatypus` | 50% |
| 413 | `BluePlatypus_Fire` | 熱浪鴨 | 2300 | 575 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_BluePlatypus_Fire` | 50% |
| 415 | `BirdDragon` | 烽歌龍 | 1650 | 165000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BirdDragon` | 50% |
| 416 | `BirdDragon_Ice` | 霜歌龍 | 1430 | 143000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_BirdDragon_Ice` | 50% |
| 417 | `ChickenPal` | 皮皮雞 | 3080 | 308000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ChickenPal` | 50% |
| 418 | `FlowerDinosaur` | 花冠龍 | 2100 | 210000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FlowerDinosaur` | 50% |
| 419 | `FlowerDinosaur_Electric` | 雷冠龍 | 1890 | 189000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_FlowerDinosaur_Electric` | 50% |
| 420 | `ElecCat` | 伏特喵 | 3010 | 301000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ElecCat` | 50% |
| 421 | `IceHorse` | 喚冬獸 | 150 | 15000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_IceHorse` | 50% |
| 422 | `IceHorse_Dark` | 喚夜獸 | 110 | 11000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `BOSS_IceHorse_Dark` | 50% |
| 423 | `GrassMammoth` | 森猛獁 | 1340 | 134000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GrassMammoth` | 50% |
| 424 | `GrassMammoth_Ice` | 雪猛獁 | 1070 | 107000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GrassMammoth_Ice` | 50% |
| 425 | `CatVampire` | 夜幕魔蝠 | 1570 | 157000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_CatVampire` | 50% |
| 426 | `SakuraSaurus` | 連理龍 | 1380 | 138000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SakuraSaurus` | 50% |
| 427 | `SakuraSaurus_Water` | 海誓龍 | 1080 | 108000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_SakuraSaurus_Water` | 50% |
| 428 | `Horus` | 荷魯斯 | 500 | 50000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_Horus` | 50% |
| 429 | `KingBahamut` | 焰煌 | 410 | 41000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_KingBahamut` | 50% |
| 430 | `KingBahamut_Dragon` | 歿殃 | 100 | 10000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_KingBahamut_Dragon` | 50% |
| 431 | `BerryGoat` | 灌木羊 | 2610 | 261000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_BerryGoat` | 50% |
| 432 | `IceDeer` | 嚴冬鹿 | 1930 | 193000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_IceDeer` | 50% |
| 433 | `BlackGriffon` | 異構格里芬 | 550 | 55000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_BlackGriffon` | 50% |
| 434 | `WhiteMoth` | 綢笠蛾 | 1810 | 181000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_WhiteMoth` | 50% |
| 435 | `WhiteMoth_Neutral` | 絹笠蛾 | 650 | 65000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_WhiteMoth_Neutral` | 50% |
| 436 | `CuteFox` | 玉藻狐 | 3060 | 306000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CuteFox` | 50% |
| 437 | `FoxMage` | 焰巫狐 | 2080 | 208000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FoxMage` | 50% |
| 438 | `FoxMage_Dark` | 幽巫狐 | 1490 | 149000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_FoxMage_Dark` | 50% |
| 439 | `PinkLizard` | 博愛蜥 | 2090 | 209000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_PinkLizard` | 30% |
| 440 | `WizardOwl` | 啼卡爾 | 2940 | 294000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_WizardOwl` | 50% |
| 441 | `Kelpie` | 水靈兒 | 2810 | 281000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Kelpie` | 50% |
| 442 | `Kelpie_Fire` | 火靈兒 | 2470 | 247000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Kelpie_Fire` | 50% |
| 443 | `NegativeOctopus` | 勾魂魷 | 2770 | 277000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_NegativeOctopus` | 50% |
| 444 | `NegativeOctopus_Neutral` | 蝕魂魷 | 2540 | 571 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_NegativeOctopus_Neutral` | 50% |
| 445 | `CowPal` | 波霸牛 | 2800 | 280000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CowPal` | 20% |
| 446 | `Yeti` | 白絨雪怪 | 830 | 83000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Yeti` | 50% |
| 447 | `Yeti_Grass` | 綠苔絨怪 | 610 | 61000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Yeti_Grass` | 50% |
| 448 | `VioletFairy` | 薇莉塔 | 1480 | 148000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_VioletFairy` | 50% |
| 449 | `HawkBird` | 疾風隼 | 2560 | 256000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_HawkBird` | 50% |
| 450 | `FlowerRabbit` | 波娜兔 | 2660 | 266000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FlowerRabbit` | 50% |
| 451 | `LilyQueen` | 百合女王 | 240 | 24000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_LilyQueen` | 30% |
| 452 | `LilyQueen_Dark` | 黑月女王 | 220 | 22000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `BOSS_LilyQueen_Dark` | 30% |
| 453 | `QueenBee` | 女皇蜂 | 1790 | 179000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_QueenBee` | 10% |
| 454 | `SoldierBee` | 騎士蜂 | 2350 | 235000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SoldierBee` | 10% |
| 455 | `CatBat` | 貓蝠怪 | 2340 | 234000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CatBat` | 50% |
| 456 | `GrassPanda` | 葉胖達 | 2060 | 206000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_GrassPanda` | 50% |
| 457 | `GrassPanda_Electric` | 雷胖達 | 1440 | 144000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GrassPanda_Electric` | 50% |
| 458 | `FlameBuffalo` | 熾焰牛 | 2320 | 232000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FlameBuffalo` | 50% |
| 459 | `ThunderDog` | 霹靂犬 | 1920 | 192000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ThunderDog` | 50% |
| 460 | `ThunderDog_Ice` | 凜光犬 | 1600 | 160000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_ThunderDog_Ice` | 50% |
| 461 | `CuteMole` | 遁地鼠 | 2790 | 279000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CuteMole` | 50% |
| 462 | `BlackMetalDragon` | 魔淵龍 | 490 | 49000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BlackMetalDragon` | 50% |
| 463 | `GrassRabbitMan` | 踏春兔 | 1160 | 116000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GrassRabbitMan` | 50% |
| 464 | `IceFox` | 吹雪狐 | 1970 | 197000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_IceFox` | 50% |
| 465 | `JetDragon` | 空渦龍 | 70 | 7000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_JetDragon` | 50% |
| 466 | `DreamDemon` | 寐魔 | 2910 | 291000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_DreamDemon` | 50% |
| 467 | `Monkey` | 新葉猿 | 2900 | 290000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_Monkey` | 50% |
| 469 | `Monkey_Fire` | 秋葉猿 | 2830 | 283000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Monkey_Fire` | 50% |
| 470 | `Manticore` | 獄焰王 | 1360 | 136000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Manticore` | 50% |
| 471 | `Manticore_Dark` | 獄閻王 | 1270 | 127000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Manticore_Dark` | 50% |
| 472 | `KingAlpaca` | 君王美露帕 | 2220 | 222000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_KingAlpaca` | 90% |
| 473 | `KingAlpaca_Ice` | 冰帝美露帕 | 1530 | 153000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_KingAlpaca_Ice` | 90% |
| 474 | `PlantSlime` | 葉泥泥 | 2950 | 295000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_PlantSlime` | 50% |
| 475 | `PlantSlime_Flower` | 葉泥泥 | 2950 | 295000 |  |  | ✔ | ✔ | **無法配出** |  | `BOSS_PlantSlime` | 50% |
| 477 | `MopBaby` | 毛撣兒 | 2840 | 284000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_MopBaby` | 50% |
| 478 | `MopKing` | 毛老爹 | 2150 | 215000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_MopKing` | 50% |
| 479 | `CatMage` | 闇巫貓 | 2040 | 204000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CatMage` | 50% |
| 480 | `CatMage_Fire` | 熾巫貓 | 1800 | 180000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_CatMage_Fire` | 50% |
| 481 | `PinkRabbit` | 姬小兔 | 2860 | 286000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_PinkRabbit` | 50% |
| 482 | `ThunderBird` | 迅雷鳥 | 1690 | 169000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ThunderBird` | 50% |
| 483 | `ThunderBird_Ice` | 疾霜鳥 | 580 | 58000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_ThunderBird_Ice` | 50% |
| 484 | `HerculesBeetle` | 鎧格力斯 | 1280 | 128000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_HerculesBeetle` | 85% |
| 485 | `HerculesBeetle_Ground` | 格魯力斯 | 630 | 63000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_HerculesBeetle_Ground` | 85% |
| 486 | `SaintCentaur` | 聖光騎士 | 180 | 18000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_SaintCentaur` | 50% |
| 487 | `NightFox` | 露娜蒂 | 2920 | 292000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_NightFox` | 50% |
| 488 | `CaptainPenguin` | 企丸王 | 2070 | 207000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CaptainPenguin` | 50% |
| 489 | `CaptainPenguin_Black` | 閃丸王 | 1850 | 573 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_CaptainPenguin_Black` | 50% |
| 490 | `WeaselDragon` | 疾旋鼬 | 2330 | 233000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_WeaselDragon` | 50% |
| 491 | `WeaselDragon_Fire` | 桃旋鼬 | 1950 | 195000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_WeaselDragon_Fire` | 50% |
| 492 | `SkyDragon` | 天羽龍 | 1210 | 121000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SkyDragon` | 50% |
| 493 | `SkyDragon_Grass` | 翠羽龍 | 1300 | 130000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_SkyDragon_Grass` | 50% |
| 494 | `HadesBird` | 雷冥鳥 | 1130 | 113000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_HadesBird` | 50% |
| 495 | `HadesBird_Electric` | 雷鳴鳥 | 960 | 96000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_HadesBird_Electric` | 50% |
| 496 | `RedArmorBird` | 燧火鳥 | 1050 | 105000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_RedArmorBird` | 50% |
| 497 | `Ronin` | 浪刃武士 | 1560 | 156000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Ronin` | 50% |
| 498 | `Ronin_Dark` | 鬼刃武士 | 840 | 84000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Ronin_Dark` | 50% |
| 499 | `FlyingManta` | 魯米兒 | 2740 | 274000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FlyingManta` | 50% |
| 500 | `FlyingManta_Thunder` | 雷米兒 | 2380 | 574 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_FlyingManta_Thunder` | 50% |
| 501 | `BlackCentaur` | 混沌騎士 | 190 | 19000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_BlackCentaur` | 50% |
| 502 | `FlowerDoll` | 花麗娜 | 1720 | 172000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_FlowerDoll` | 50% |
| 503 | `FlowerDoll_Fire` | 櫻麗娜 | 820 | 82000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_FlowerDoll_Fire` | 50% |
| 504 | `NaughtyCat` | 笑魘貓 | 2120 | 212000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_NaughtyCat` | 50% |
| 505 | `CuteButterfly` | 幻悅蝶 | 2620 | 262000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CuteButterfly` | 50% |
| 506 | `DarkScorpion` | 冥鎧蠍 | 1120 | 112000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_DarkScorpion` | 50% |
| 507 | `DarkScorpion_Ground` | 金鎧蠍 | 640 | 64000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_DarkScorpion_Ground` | 50% |
| 508 | `ThunderDragonMan` | 波魯傑克斯 | 120 | 12000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_ThunderDragonMan` | 50% |
| 509 | `WoolFox` | 米露菲 | 2890 | 289000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_WoolFox` | 50% |
| 510 | `LazyCatfish` | 趴趴鯰 | 2290 | 229000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LazyCatfish` | 50% |
| 511 | `LazyCatfish_Gold` | 梆梆鯰 | 1620 | 576 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_LazyCatfish_Gold` | 50% |
| 512 | `LavaGirl` | 融焰娘 | 2700 | 270000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LavaGirl` | 50% |
| 513 | `FlameBambi` | 燎火鹿 | 2870 | 287000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FlameBambi` | 50% |
| 514 | `NightLady` | 貝菈諾娃 | 620 | 62000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `BOSS_NightLady` | 10% |
| 515 | `NightLady_Dark` | 貝菈露潔 | 130 | 13000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_NightLady_Dark` | 10% |
| 516 | `MoonQueen` | 輝月伊 | 360 | 36000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_MoonQueen` | 20% |
| 517 | `KendoFrog` | 武道蛙 | 2600 | 260000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_KendoFrog` | 50% |
| 518 | `KendoFrog_Dark` | 極道蛙 | 1860 | 186000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_KendoFrog_Dark` | 50% |
| 519 | `LeafPrincess` | 春彩娘 | 1990 | 199000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LeafPrincess` | 30% |
| 520 | `MushroomDragon` | 菇咚 | 1520 | 152000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MushroomDragon` | 55% |
| 521 | `MushroomDragon_Dark` | 菇波 | 1450 | 145000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MushroomDragon_Dark` | 50% |
| 522 | `SmallArmadillo` | 球犰 | 2310 | 231000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SmallArmadillo` | 50% |
| 523 | `CandleGhost` | 恐炬靈 | 980 | 98000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_CandleGhost` | 50% |
| 524 | `ScorpionMan` | 蠱刺妖 | 1510 | 151000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ScorpionMan` | 50% |
| 525 | `ScorpionMan_Electric` | 電針妖 | 850 | 85000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_ScorpionMan_Electric` | 50% |
| 526 | `WingGolem` | 泰鋒 | 260 | 26000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_WingGolem` | 70% |
| 527 | `WingGolem_Fire` | 丹烽 | 210 | 21000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_WingGolem_Fire` | 70% |
| 528 | `GuardianDog` | 八雲犬 | 2230 | 223000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_GuardianDog` | 50% |
| 529 | `SifuDog` | 汪宗師 | 1460 | 146000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SifuDog` | 50% |
| 530 | `FeatherOstrich` | 戰冠雀 | 2210 | 221000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FeatherOstrich` | 50% |
| 531 | `MimicDog` | 旺財 | 1740 | 174000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_MimicDog` | 80% |
| 532 | `DarkAlien` | 傑諾貝達 | 1820 | 182000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_DarkAlien` | 50% |
| 533 | `WhiteAlienDragon` | 傑諾路達 | 990 | 99000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_WhiteAlienDragon` | 50% |
| 534 | `VolcanoDragon` | 流焰龍 | 750 | 75000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_VolcanoDragon` | 50% |
| 535 | `VolcanoDragon_Ice` | 川霜龍 | 380 | 38000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_VolcanoDragon_Ice` | 50% |
| 536 | `DarkMechaDragon` | 傑諾多蘭 | 400 | 40000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_DarkMechaDragon` | 50% |
| 537 | `GhostRabbit` | 魅愛莉 | 1230 | 123000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GhostRabbit` | 40% |
| 538 | `GhostRabbit_Grass` | 碧艾莉 | 1320 | 132000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GhostRabbit_Grass` | 40% |
| 539 | `NightBlueHorse` | 夜冥駒 | 1150 | 115000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_NightBlueHorse` | 50% |
| 540 | `NightBlueHorse_Neutral` | 日耀駒 | 430 | 43000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_NightBlueHorse_Neutral` | 50% |
| 541 | `WhiteShieldDragon` | 艾基魯迦 | 560 | 56000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_WhiteShieldDragon` | 50% |
| 542 | `BlackPuppy` | 墨丸 | 1760 | 176000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BlackPuppy` | 50% |
| 543 | `BlackPuppy_Ice` | 冬丸 | 1610 | 161000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_BlackPuppy_Ice` | 50% |
| 544 | `WhiteDeer` | 淨世鹿 | 570 | 57000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_WhiteDeer` | 50% |
| 545 | `WhiteDeer_Dark` | 織夜鹿 | 270 | 27000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_WhiteDeer_Dark` | 50% |
| 546 | `KingWhale` | 奧滄鯨 | 20 | 2000 | ✔ |  |  |  | **無法配出** |  | `BOSS_KingWhale_otomo` | 50% |
| 547 | `MysteryMask` | 面懼 | 1140 | 114000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MysteryMask` | 50% |
| 548 | `HoodGhost` | 兜兜靈 | 1770 | 177000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_HoodGhost` | 50% |
| 549 | `Sekhmet` | 塞赫麥特 | 870 | 87000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Sekhmet` | 30% |
| 550 | `ElecLizard` | 電懶懶 | 1750 | 175000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ElecLizard` | 50% |
| 551 | `GrimGirl` | 幽戀娜 | 780 | 78000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GrimGirl` | 38% |
| 552 | `PurpleSpider` | 桃蛛娘 | 1730 | 173000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_PurpleSpider` | 50% |
| 553 | `BlueThunderHorse` | 馭雷馬 | 420 | 42000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_BlueThunderHorse` | 50% |
| 554 | `RockBeast` | 磐峰獸 | 1110 | 111000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_RockBeast` | 50% |
| 555 | `RockBeast_Ice` | 寒峰獸 | 460 | 46000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_RockBeast_Ice` | 50% |
| 556 | `OctopusGirl` | 墨沫姬 | 2530 | 253000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_OctopusGirl` | 50% |
| 557 | `OctopusGirl_Neutral` | 夢沫姬 | 1630 | 163000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_OctopusGirl_Neutral` | 50% |
| 558 | `IceNarwhal` | 涼晶鯨 | 710 | 71000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_IceNarwhal` | 58% |
| 559 | `IceNarwhal_Fire` | 桃晶鯨 | 370 | 37000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_IceNarwhal_Fire` | 42% |
| 560 | `JellyfishFairy` | 海月仙 | 2650 | 265000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_JellyfishFairy` | 50% |
| 610 | `Kitsunebi_Ice` | 雪絨狐 | 2500 | 250000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_Kitsunebi_Ice` | 50% |
| 611 | `BerryGoat_Dark` | 鬱木羊 | 1940 | 194000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_BerryGoat_Dark` | 50% |
| 612 | `PinkRabbit_Grass` | 艾小兔 | 2460 | 246000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_PinkRabbit_Grass` | 50% |
| 613 | `Werewolf_Ice` | 霜鐮魔 | 1290 | 129000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_Werewolf_Ice` | 50% |
| 614 | `AmaterasuWolf_Dark` | 幽焰狼 | 800 | 80000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_AmaterasuWolf_Dark` | 50% |
| 615 | `RaijinDaughter_Water` | 天陰童子 | 1910 | 191000 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_RaijinDaughter_Water` | 20% |
| 616 | `WhiteTiger_Ground` | 金棘獸 | 470 | 47000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_WhiteTiger_Ground` | 50% |
| 617 | `FengyunDeeper_Electric` | 雷隱鹿 | 900 | 90000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_FengyunDeeper_Electric` | 50% |
| 618 | `Horus_Water` | 伊西斯 | 450 | 45000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `BOSS_Horus_Water` | 50% |
| 619 | `SnowTigerBeastman` | 霜牙王 | 50 | 5000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_SnowTigerBeastman` | 60% |
| 626 | `SnakeGirl` | 梅杜娜 | 970 | 97000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SnakeGirl` | 40% |
| 627 | `GhostAnglerfish` | 冥燈魚 | 880 | 88000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GhostAnglerfish` | 50% |
| 628 | `GhostAnglerfish_Fire` | 炙燈魚 | 720 | 72000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GhostAnglerfish_Fire` | 50% |
| 629 | `IceWitch` | 冰姬靈 | 1260 | 126000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_IceWitch` | 50% |
| 630 | `ClownRabbit` | 拉比耶爾 | 520 | 52000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ClownRabbit` | 50% |
| 631 | `LegendDeer` | 默世鹿 | 90 | 9000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_LegendDeer` | 50% |
| 632 | `LeafMomonga` | 達鼠泥 | 2630 | 263000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LeafMomonga` | 50% |
| 633 | `SmallYeti` | 雪墩墩 | 2390 | 239000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SmallYeti` | 50% |
| 634 | `IceCrocodile` | 肚肚鱷 | 2130 | 213000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_IceCrocodile` | 50% |
| 635 | `CactusDoll` | 球抱苞 | 2420 | 242000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CactusDoll` | 50% |
| 636 | `CactusDoll_Dark` | 妖抱苞 | 1580 | 158000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_CactusDoll_Dark` | 50% |
| 637 | `MushroomLady` | 紅菇娘 | 760 | 76000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MushroomLady` | 30% |
| 638 | `StuffedShark` | 布偶鯊 | 2450 | 245000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_StuffedShark` | 50% |
| 639 | `StuffedShark_Fire` | 粉粉布偶鯊 | 2240 | 581 |  | ✔ |  | ✔ | 特殊組合（含異種親） |  | `BOSS_StuffedShark_Fire` | 50% |
| 640 | `FoxExorcist` | 昭炎狐 | 390 | 39000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_FoxExorcist` | 50% |
| 641 | `IceSeal` | 香草豹冰 | 1660 | 166000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_IceSeal` | 50% |
| 642 | `IceSeal_Ground` | 巧克力豹冰 | 1100 | 110000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_IceSeal_Ground` | 50% |
| 643 | `CloverFairy` | 幸葉茸 | 2970 | 297000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_CloverFairy` | 50% |
| 644 | `ElecPomeranian` | 電汪汪 | 2360 | 236000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ElecPomeranian` | 50% |
| 645 | `GhostBlackCat` | 念影喵 | 2250 | 225000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_GhostBlackCat` | 50% |
| 646 | `ThiefBird` | 盜影鴉 | 530 | 53000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ThiefBird` | 60% |
| 647 | `OniGhostGirl` | 嚇絲妮 | 1540 | 154000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_OniGhostGirl` | 40% |
| 649 | `Plesiosaur` | 梁葉龍 | 1030 | 103000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_Plesiosaur` | 50% |
| 650 | `TropicalOstrich` | 咕咕桑葩 | 1240 | 124000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_TropicalOstrich` | 50% |
| 651 | `GrassGolem` | 雙心岩傀 | 510 | 51000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GrassGolem` | 50% |
| 652 | `GrassGolem_Dark` | 咒心岩傀 | 250 | 25000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GrassGolem_Dark` | 50% |
| 653 | `SnowPeafowl` | 白真雪雀 | 860 | 86000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SnowPeafowl` | 50% |
| 654 | `CubeTurtle` | 重岩龜 | 790 | 79000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_CubeTurtle` | 50% |
| 655 | `CubeTurtle_Neutral` | 淨岩龜 | 200 | 20000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_CubeTurtle_Neutral` | 50% |
| 656 | `LongCat` | 喵璐璐 | 1900 | 190000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_LongCat` | 50% |
| 657 | `JellyfishGhost` | 海月靈 | 2590 | 259000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_JellyfishGhost` | 50% |
| 658 | `ThunderFluffyBird` | 雷雲鷲 | 1400 | 140000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ThunderFluffyBird` | 50% |
| 659 | `MoonChild` | 綴夜星 | 1180 | 118000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MoonChild` | 50% |
| 660 | `SamuraiDog` | 宗銘丸 | 2930 | 293000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_SamuraiDog` | 50% |
| 661 | `PoseidonOrca` | 海皇鯨 | 160 | 16000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_PoseidonOrca` | 50% |
| 662 | `SwordCutlassfish` | 鞘刀魚 | 1420 | 142000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SwordCutlassfish` | 50% |
| 663 | `SwordCutlassfish_Fire` | 煉刃魚 | 1590 | 159000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_SwordCutlassfish_Fire` | 50% |
| 664 | `YakushimaMonster001` | 綠史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `—（無）` | 50% |
| 665 | `YakushimaMonster001_Blue` | 藍史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 666 | `YakushimaMonster001_Red` | 紅史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 667 | `YakushimaMonster001_Purple` | 紫史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 668 | `YakushimaMonster001_Pink` | 夜明史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 669 | `YakushimaMonster001_Rainbow` | 彩虹史萊姆 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 670 | `YakushimaMonster002` | 附魔劍 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 671 | `YakushimaMonster003` | 洞穴蝙蝠 | 3100 | 310000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `—（無）` | 50% |
| 672 | `YakushimaMonster003_Purple` | 夜明蝙蝠 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 673 | `YakushimaBoss001` | 克蘇魯之眼 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `BOSS_YakushimaBoss001` | 50% |
| 675 | `YakushimaBoss001_Small` | 惡魔眼 | 3100 | 310000 | ✔ | ✔ |  |  | 特殊組合（含異種親） |  | `—（無）` | 50% |
| 689 | `MummyPal` | 縛乃伊 | 1170 | 117000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MummyPal` | 50% |
| 690 | `KingSunfish` | 曼波王 | 1370 | 137000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_KingSunfish` | 50% |
| 691 | `KingSunfish_Thunder` | 曼波皇 | 1000 | 100000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_KingSunfish_Thunder` | 50% |
| 692 | `MonochromeQueen` | 墨羅娜 | 280 | 28000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_MonochromeQueen` | 30% |
| 693 | `ElecSnail` | 電渦蝸 | 1780 | 178000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_ElecSnail` | 50% |
| 695 | `ElecSnail_Ground` | 金渦蝸 | 1500 | 150000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_ElecSnail_Ground` | 50% |
| 696 | `LanternButler` | 妖燄燈 | 890 | 89000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_LanternButler` | 50% |
| 697 | `SumoDog` | 力士獒 | 1190 | 119000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SumoDog` | 50% |
| 698 | `VenusFlytrap` | 顎莉絲 | 1700 | 170000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_VenusFlytrap` | 40% |
| 701 | `FluffyBird` | 雪綿啾 | 2480 | 248000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_FluffyBird` | 50% |
| 703 | `DandelionGirl` | 蒲蒲飛芽 | 2000 | 200000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_DandelionGirl` | 40% |
| 707 | `ClioneTwins` | 莉歐·莉涅 | 2520 | 252000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_ClioneTwins` | 40% |
| 708 | `DarkFlameFox` | 紫狐嬌 | 1010 | 101000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_DarkFlameFox` | 40% |
| 710 | `RedFlowerBird` | 大紅呱 | 1350 | 135000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_RedFlowerBird` | 50% |
| 711 | `SleeveRabbit` | 兔繡袖 | 810 | 81000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_SleeveRabbit` | 40% |
| 712 | `LotusDragon` | 沁蓮龍 | 230 | 23000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_LotusDragon` | 50% |
| 713 | `BlueSkyDragon` | 霄龍 | 40 | 4000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_BlueSkyDragon` | 50% |
| 715 | `PandaGirl` | 莉芳 | 1410 | 141000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_PandaGirl` | 40% |
| 716 | `GrassMinotaur` | 密林陶洛斯 | 2020 | 202000 |  |  | ✔ | ✔ | 繁殖力公式 |  | `BOSS_GrassMinotaur` | 60% |
| 717 | `GrassMinotaur_Ice` | 冰峰陶洛斯 | 440 | 44000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GrassMinotaur_Ice` | 60% |
| 720 | `Mothman` | 暮塵蛾 | 80 | 8000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_Mothman` | 50% |
| 721 | `GhostDragon` | 靈曦龍 | 300 | 30000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_GhostDragon` | 50% |
| 722 | `GhostDragon_Fire` | 獄熙龍 | 140 | 14000 |  | ✔ |  | ✔ | 特殊組合（含異種親） | ✔ | `BOSS_GhostDragon_Fire` | 50% |
| 723 | `FlowerPrince` | 夜蔓爵 | 60 | 6000 | ✔ | ✔ |  |  | 僅同種特殊組合 |  | `BOSS_FlowerPrince` | 60% |
| 725 | `KabukiMan` | 燎火舞伶 | 290 | 29000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_KabukiMan` | 60% |
| 726 | `DomeArmorDragon` | 磐甲龍 | 30 | 3000 |  |  | ✔ | ✔ | 繁殖力公式 | ✔ | `BOSS_DomeArmorDragon` | 50% |

### 4.2 `DT_PalCombiUnique` 全表（258 列，依資料表列序）

性別「任意」＝`EPalGenderType::None`。親代欄位顯示 `Tribe` 與該 `Tribe` 對應基本物種的官方名稱；`Tribe` 相同的外觀變體（例如花冠葉泥泥）同樣適用。證據等級：A。

| 列名 | 親代 A（Tribe） | 性別 A | 親代 B（Tribe） | 性別 B | 子代 | 備註 |
|---:|---|:-:|---|:-:|---|---|
| 2 | `LazyDragon` 佩克龍 | 任意 | `ElecCat` 伏特喵 | 任意 | `LazyDragon_Electric` 派克龍 |  |
| 3 | `Baphomet` 炎魔羊 | 任意 | `GhostBeast` 噬魂獸 | 任意 | `Baphomet_Dark` 闇魔羊 |  |
| 4 | `Bastet` 喵絲特 | 任意 | `Penguin` 企丸丸 | 任意 | `Bastet_Ice` 冰絲特 |  |
| 5 | `BirdDragon` 烽歌龍 | 任意 | `IceFox` 吹雪狐 | 任意 | `BirdDragon_Ice` 霜歌龍 |  |
| 6 | `Deer` 紫霞鹿 | 任意 | `WindChimes` 吊縛靈 | 任意 | `Deer_Ground` 祇岳鹿 |  |
| 7 | `FairyDragon` 精靈龍 | 任意 | `Serpent` 滑水蛇 | 任意 | `FairyDragon_Water` 水靈龍 |  |
| 8 | `FireKirin` 火麒麟 | 任意 | `CatMage` 闇巫貓 | 任意 | `FireKirin_Dark` 邪麒麟 |  |
| 9 | `GrassMammoth` 森猛獁 | 任意 | `Yeti` 白絨雪怪 | 任意 | `GrassMammoth_Ice` 雪猛獁 |  |
| 10 | `GrassPanda` 葉胖達 | 任意 | `ElecPanda` 暴電熊 | 任意 | `GrassPanda_Electric` 雷胖達 |  |
| 11 | `FlowerDinosaur` 花冠龍 | 任意 | `ThunderDog` 霹靂犬 | 任意 | `FlowerDinosaur_Electric` 雷冠龍 |  |
| 12 | `Hedgehog` 電棘鼠 | 任意 | `Penguin` 企丸丸 | 任意 | `Hedgehog_Ice` 冰刺鼠 |  |
| 13 | `IceHorse` 喚冬獸 | 任意 | `HadesBird` 雷冥鳥 | 任意 | `IceHorse_Dark` 喚夜獸 |  |
| 14 | `KingAlpaca` 君王美露帕 | 任意 | `IceDeer` 嚴冬鹿 | 任意 | `KingAlpaca_Ice` 冰帝美露帕 |  |
| 15 | `LilyQueen` 百合女王 | 任意 | `DarkScorpion` 冥鎧蠍 | 任意 | `LilyQueen_Dark` 黑月女王 |  |
| 16 | `LizardMan` 龐克蜥 | 任意 | `LavaGirl` 融焰娘 | 任意 | `LizardMan_Fire` 熱血蜥 |  |
| 17 | `Manticore` 獄焰王 | 任意 | `CatVampire` 夜幕魔蝠 | 任意 | `Manticore_Dark` 獄閻王 |  |
| 18 | `RobinHood` 羽箭射手 | 任意 | `CuteMole` 遁地鼠 | 任意 | `RobinHood_Ground` 山岳射手 |  |
| 19 | `SakuraSaurus` 連理龍 | 任意 | `Blueplatypus` 衝浪鴨 | 任意 | `SakuraSaurus_Water` 海誓龍 |  |
| 20 | `Serpent` 滑水蛇 | 任意 | `LazyCatfish` 趴趴鯰 | 任意 | `Serpent_Ground` 流沙蛇 |  |
| 21 | `SharkKid` 鯊小子 | 任意 | `FlameBambi` 燎火鹿 | 任意 | `SharkKid_Fire` 紅小鯊 |  |
| 22 | `Suzaku` 朱雀 | 任意 | `Umihebi` 覆海龍 | 任意 | `Suzaku_Water` 清雀 |  |
| 23 | `VolcanicMonster` 熔岩獸 | 任意 | `IceFox` 吹雪狐 | 任意 | `VolcanicMonster_Ice` 寒霜獸 |  |
| 24 | `WindChimes` 吊縛靈 | 任意 | `MopBaby` 毛撣兒 | 任意 | `WindChimes_Ice` 冰縛靈 |  |
| 25 | `IceHorse` 喚冬獸 | 任意 | `IceHorse` 喚冬獸 | 任意 | `IceHorse` 喚冬獸 | 同種 |
| 26 | `JetDragon` 空渦龍 | 任意 | `JetDragon` 空渦龍 | 任意 | `JetDragon` 空渦龍 | 同種 |
| 27 | `SaintCentaur` 聖光騎士 | 任意 | `SaintCentaur` 聖光騎士 | 任意 | `SaintCentaur` 聖光騎士 | 同種 |
| 28 | `BlackCentaur` 混沌騎士 | 任意 | `BlackCentaur` 混沌騎士 | 任意 | `BlackCentaur` 混沌騎士 | 同種 |
| 29 | `LilyQueen` 百合女王 | 任意 | `LilyQueen` 百合女王 | 任意 | `LilyQueen` 百合女王 | 同種 |
| 30 | `Horus` 荷魯斯 | 任意 | `Horus` 荷魯斯 | 任意 | `Horus` 荷魯斯 | 同種 |
| 31 | `ElecPanda` 暴電熊 | 任意 | `ElecPanda` 暴電熊 | 任意 | `ElecPanda` 暴電熊 | 同種 |
| 32 | `ThunderDragonMan` 波魯傑克斯 | 任意 | `ThunderDragonMan` 波魯傑克斯 | 任意 | `ThunderDragonMan` 波魯傑克斯 | 同種 |
| 33 | `BlackGriffon` 異構格里芬 | 任意 | `BlackGriffon` 異構格里芬 | 任意 | `BlackGriffon` 異構格里芬 | 同種 |
| 34 | `Umihebi_Fire` 騰炎龍 | 任意 | `Umihebi_Fire` 騰炎龍 | 任意 | `Umihebi_Fire` 騰炎龍 | 同種 |
| 35 | `LazyDragon_Electric` 派克龍 | 任意 | `LazyDragon_Electric` 派克龍 | 任意 | `LazyDragon_Electric` 派克龍 | 同種 |
| 36 | `Baphomet_Dark` 闇魔羊 | 任意 | `Baphomet_Dark` 闇魔羊 | 任意 | `Baphomet_Dark` 闇魔羊 | 同種 |
| 37 | `Bastet_Ice` 冰絲特 | 任意 | `Bastet_Ice` 冰絲特 | 任意 | `Bastet_Ice` 冰絲特 | 同種 |
| 38 | `BirdDragon_Ice` 霜歌龍 | 任意 | `BirdDragon_Ice` 霜歌龍 | 任意 | `BirdDragon_Ice` 霜歌龍 | 同種 |
| 39 | `Deer_Ground` 祇岳鹿 | 任意 | `Deer_Ground` 祇岳鹿 | 任意 | `Deer_Ground` 祇岳鹿 | 同種 |
| 40 | `FairyDragon_Water` 水靈龍 | 任意 | `FairyDragon_Water` 水靈龍 | 任意 | `FairyDragon_Water` 水靈龍 | 同種 |
| 41 | `FireKirin_Dark` 邪麒麟 | 任意 | `FireKirin_Dark` 邪麒麟 | 任意 | `FireKirin_Dark` 邪麒麟 | 同種 |
| 42 | `GrassMammoth_Ice` 雪猛獁 | 任意 | `GrassMammoth_Ice` 雪猛獁 | 任意 | `GrassMammoth_Ice` 雪猛獁 | 同種 |
| 43 | `GrassPanda_Electric` 雷胖達 | 任意 | `GrassPanda_Electric` 雷胖達 | 任意 | `GrassPanda_Electric` 雷胖達 | 同種 |
| 44 | `FlowerDinosaur_Electric` 雷冠龍 | 任意 | `FlowerDinosaur_Electric` 雷冠龍 | 任意 | `FlowerDinosaur_Electric` 雷冠龍 | 同種 |
| 45 | `Hedgehog_Ice` 冰刺鼠 | 任意 | `Hedgehog_Ice` 冰刺鼠 | 任意 | `Hedgehog_Ice` 冰刺鼠 | 同種 |
| 46 | `IceHorse_Dark` 喚夜獸 | 任意 | `IceHorse_Dark` 喚夜獸 | 任意 | `IceHorse_Dark` 喚夜獸 | 同種 |
| 47 | `KingAlpaca_Ice` 冰帝美露帕 | 任意 | `KingAlpaca_Ice` 冰帝美露帕 | 任意 | `KingAlpaca_Ice` 冰帝美露帕 | 同種 |
| 48 | `LilyQueen_Dark` 黑月女王 | 任意 | `LilyQueen_Dark` 黑月女王 | 任意 | `LilyQueen_Dark` 黑月女王 | 同種 |
| 49 | `LizardMan_Fire` 熱血蜥 | 任意 | `LizardMan_Fire` 熱血蜥 | 任意 | `LizardMan_Fire` 熱血蜥 | 同種 |
| 50 | `Manticore_Dark` 獄閻王 | 任意 | `Manticore_Dark` 獄閻王 | 任意 | `Manticore_Dark` 獄閻王 | 同種 |
| 51 | `RobinHood_Ground` 山岳射手 | 任意 | `RobinHood_Ground` 山岳射手 | 任意 | `RobinHood_Ground` 山岳射手 | 同種 |
| 52 | `SakuraSaurus_Water` 海誓龍 | 任意 | `SakuraSaurus_Water` 海誓龍 | 任意 | `SakuraSaurus_Water` 海誓龍 | 同種 |
| 53 | `Serpent_Ground` 流沙蛇 | 任意 | `Serpent_Ground` 流沙蛇 | 任意 | `Serpent_Ground` 流沙蛇 | 同種 |
| 54 | `SharkKid_Fire` 紅小鯊 | 任意 | `SharkKid_Fire` 紅小鯊 | 任意 | `SharkKid_Fire` 紅小鯊 | 同種 |
| 55 | `Suzaku_Water` 清雀 | 任意 | `Suzaku_Water` 清雀 | 任意 | `Suzaku_Water` 清雀 | 同種 |
| 56 | `VolcanicMonster_Ice` 寒霜獸 | 任意 | `VolcanicMonster_Ice` 寒霜獸 | 任意 | `VolcanicMonster_Ice` 寒霜獸 | 同種 |
| 57 | `WindChimes_Ice` 冰縛靈 | 任意 | `WindChimes_Ice` 冰縛靈 | 任意 | `WindChimes_Ice` 冰縛靈 | 同種 |
| 58 | `PinkKangaroo`（無繁中名稱） | 任意 | `PinkKangaroo`（無繁中名稱） | 任意 | `PinkKangaroo`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 59 | `BeardedDragon`（無繁中名稱） | 任意 | `BeardedDragon`（無繁中名稱） | 任意 | `BeardedDragon`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 60 | `BlackFurDragon`（無繁中名稱） | 任意 | `BlackFurDragon`（無繁中名稱） | 任意 | `BlackFurDragon`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 61 | `WaterLizard`（無繁中名稱） | 任意 | `WaterLizard`（無繁中名稱） | 任意 | `WaterLizard`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 62 | `ElecLion`（無繁中名稱） | 任意 | `ElecLion`（無繁中名稱） | 任意 | `ElecLion`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 63 | `GrassDragon`（無繁中名稱） | 任意 | `GrassDragon`（無繁中名稱） | 任意 | `GrassDragon`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 64 | `DarkMutant`（無繁中名稱） | 任意 | `DarkMutant`（無繁中名稱） | 任意 | `DarkMutant`（無繁中名稱） | 物種未實裝（不可收錄），拆包工具略過；同種 |
| 65 | `Umihebi` 覆海龍 | 任意 | `Manticore` 獄焰王 | 任意 | `Umihebi_Fire` 騰炎龍 |  |
| 66 | `NightLady` 貝菈諾娃 | 任意 | `NightLady` 貝菈諾娃 | 任意 | `NightLady` 貝菈諾娃 | 同種 |
| 67 | `NightLady_Dark` 貝菈露潔 | 任意 | `NightLady_Dark` 貝菈露潔 | 任意 | `NightLady_Dark` 貝菈露潔 | 同種 |
| 68 | `NightLady` 貝菈諾娃 | 任意 | `NightLady_Dark` 貝菈露潔 | 任意 | `NightLady` 貝菈諾娃 |  |
| 69 | `Gorilla_Ground` 石掌猿 | 任意 | `Gorilla_Ground` 石掌猿 | 任意 | `Gorilla_Ground` 石掌猿 | 同種 |
| 70 | `KingBahamut_Dragon` 歿殃 | 任意 | `KingBahamut_Dragon` 歿殃 | 任意 | `KingBahamut_Dragon` 歿殃 | 同種 |
| 71 | `FoxMage_Dark` 幽巫狐 | 任意 | `FoxMage_Dark` 幽巫狐 | 任意 | `FoxMage_Dark` 幽巫狐 | 同種 |
| 72 | `CatMage_Fire` 熾巫貓 | 任意 | `CatMage_Fire` 熾巫貓 | 任意 | `CatMage_Fire` 熾巫貓 | 同種 |
| 73 | `HerculesBeetle_Ground` 格魯力斯 | 任意 | `HerculesBeetle_Ground` 格魯力斯 | 任意 | `HerculesBeetle_Ground` 格魯力斯 | 同種 |
| 74 | `WeaselDragon_Fire` 桃旋鼬 | 任意 | `WeaselDragon_Fire` 桃旋鼬 | 任意 | `WeaselDragon_Fire` 桃旋鼬 | 同種 |
| 75 | `SkyDragon_Grass` 翠羽龍 | 任意 | `SkyDragon_Grass` 翠羽龍 | 任意 | `SkyDragon_Grass` 翠羽龍 | 同種 |
| 76 | `HadesBird_Electric` 雷鳴鳥 | 任意 | `HadesBird_Electric` 雷鳴鳥 | 任意 | `HadesBird_Electric` 雷鳴鳥 | 同種 |
| 77 | `Ronin_Dark` 鬼刃武士 | 任意 | `Ronin_Dark` 鬼刃武士 | 任意 | `Ronin_Dark` 鬼刃武士 | 同種 |
| 78 | `DarkScorpion_Ground` 金鎧蠍 | 任意 | `DarkScorpion_Ground` 金鎧蠍 | 任意 | `DarkScorpion_Ground` 金鎧蠍 | 同種 |
| 79 | `MimicDog` 旺財 | 任意 | `MimicDog` 旺財 | 任意 | `MimicDog` 旺財 | 同種 |
| 80 | `CatMage` 闇巫貓 | ♂ | `FoxMage` 焰巫狐 | ♀ | `FoxMage_Dark` 幽巫狐 |  |
| 81 | `CatMage` 闇巫貓 | ♀ | `FoxMage` 焰巫狐 | ♂ | `CatMage_Fire` 熾巫貓 |  |
| 82 | `Gorilla` 鐵拳猿 | 任意 | `SmallArmadillo` 球犰 | 任意 | `Gorilla_Ground` 石掌猿 |  |
| 83 | `WeaselDragon` 疾旋鼬 | 任意 | `FlameBuffalo` 熾焰牛 | 任意 | `WeaselDragon_Fire` 桃旋鼬 |  |
| 84 | `SkyDragon` 天羽龍 | 任意 | `LeafPrincess` 春彩娘 | 任意 | `SkyDragon_Grass` 翠羽龍 |  |
| 85 | `HadesBird` 雷冥鳥 | 任意 | `ThunderBird` 迅雷鳥 | 任意 | `HadesBird_Electric` 雷鳴鳥 |  |
| 86 | `Ronin` 浪刃武士 | 任意 | `CandleGhost` 恐炬靈 | 任意 | `Ronin_Dark` 鬼刃武士 |  |
| 87 | `DarkScorpion` 冥鎧蠍 | 任意 | `WingGolem` 泰鋒 | 任意 | `DarkScorpion_Ground` 金鎧蠍 |  |
| 88 | `MoonQueen` 輝月伊 | 任意 | `MoonQueen` 輝月伊 | 任意 | `MoonQueen` 輝月伊 | 同種 |
| 89 | `DarkAlien` 傑諾貝達 | 任意 | `DarkAlien` 傑諾貝達 | 任意 | `DarkAlien` 傑諾貝達 | 同種 |
| 90 | `WhiteAlienDragon` 傑諾路達 | 任意 | `WhiteAlienDragon` 傑諾路達 | 任意 | `WhiteAlienDragon` 傑諾路達 | 同種 |
| 91 | `DarkMechaDragon` 傑諾多蘭 | 任意 | `DarkMechaDragon` 傑諾多蘭 | 任意 | `DarkMechaDragon` 傑諾多蘭 | 同種 |
| 92 | `SnowTigerBeastman` 霜牙王 | 任意 | `SnowTigerBeastman` 霜牙王 | 任意 | `SnowTigerBeastman` 霜牙王 | 同種 |
| 93 | `Kitsunebi` 火絨狐 | 任意 | `IceFox` 吹雪狐 | 任意 | `Kitsunebi_Ice` 雪絨狐 |  |
| 94 | `RaijinDaughter` 雷鳴童子 | 任意 | `MysteryMask` 面懼 | 任意 | `RaijinDaughter_Water` 天陰童子 |  |
| 95 | `WhiteTiger` 冰棘獸 | 任意 | `FeatherOstrich` 戰冠雀 | 任意 | `WhiteTiger_Ground` 金棘獸 |  |
| 96 | `FengyunDeeper` 雲海鹿 | 任意 | `BlueThunderHorse` 馭雷馬 | 任意 | `FengyunDeeper_Electric` 雷隱鹿 |  |
| 97 | `BerryGoat` 灌木羊 | 任意 | `PurpleSpider` 桃蛛娘 | 任意 | `BerryGoat_Dark` 鬱木羊 |  |
| 98 | `Werewolf` 月鐮魔 | 任意 | `MopKing` 毛老爹 | 任意 | `Werewolf_Ice` 霜鐮魔 |  |
| 99 | `Horus` 荷魯斯 | 任意 | `Umihebi` 覆海龍 | 任意 | `Horus_Water` 伊西斯 |  |
| 100 | `PinkRabbit` 姬小兔 | 任意 | `LittleBriarRose` 荊棘魔仙 | 任意 | `PinkRabbit_Grass` 艾小兔 |  |
| 101 | `HerculesBeetle` 鎧格力斯 | 任意 | `DrillGame` 碎岩龜 | 任意 | `HerculesBeetle_Ground` 格魯力斯 |  |
| 102 | `AmaterasuWolf` 蒼焰狼 | 任意 | `BadCatgirl` 妮瞅莎 | 任意 | `AmaterasuWolf_Dark` 幽焰狼 |  |
| 103 | `Kitsunebi_Ice` 雪絨狐 | 任意 | `Kitsunebi_Ice` 雪絨狐 | 任意 | `Kitsunebi_Ice` 雪絨狐 | 同種 |
| 104 | `RaijinDaughter_Water` 天陰童子 | 任意 | `RaijinDaughter_Water` 天陰童子 | 任意 | `RaijinDaughter_Water` 天陰童子 | 同種 |
| 105 | `WhiteTiger_Ground` 金棘獸 | 任意 | `WhiteTiger_Ground` 金棘獸 | 任意 | `WhiteTiger_Ground` 金棘獸 | 同種 |
| 106 | `FengyunDeeper_Electric` 雷隱鹿 | 任意 | `FengyunDeeper_Electric` 雷隱鹿 | 任意 | `FengyunDeeper_Electric` 雷隱鹿 | 同種 |
| 107 | `BerryGoat_Dark` 鬱木羊 | 任意 | `BerryGoat_Dark` 鬱木羊 | 任意 | `BerryGoat_Dark` 鬱木羊 | 同種 |
| 108 | `Werewolf_Ice` 霜鐮魔 | 任意 | `Werewolf_Ice` 霜鐮魔 | 任意 | `Werewolf_Ice` 霜鐮魔 | 同種 |
| 109 | `Horus_Water` 伊西斯 | 任意 | `Horus_Water` 伊西斯 | 任意 | `Horus_Water` 伊西斯 | 同種 |
| 110 | `PinkRabbit_Grass` 艾小兔 | 任意 | `PinkRabbit_Grass` 艾小兔 | 任意 | `PinkRabbit_Grass` 艾小兔 | 同種 |
| 111 | `HerculesBeetle_Ground` 格魯力斯 | 任意 | `HerculesBeetle_Ground` 格魯力斯 | 任意 | `HerculesBeetle_Ground` 格魯力斯 | 與前列重複；同種 |
| 112 | `AmaterasuWolf_Dark` 幽焰狼 | 任意 | `AmaterasuWolf_Dark` 幽焰狼 | 任意 | `AmaterasuWolf_Dark` 幽焰狼 | 同種 |
| 113 | `GoldenHorse` 金馳獸 | 任意 | `Deer_Ground` 祇岳鹿 | 任意 | `WhiteDeer` 淨世鹿 |  |
| 114 | `WhiteDeer` 淨世鹿 | 任意 | `WhiteDeer` 淨世鹿 | 任意 | `WhiteDeer` 淨世鹿 | 同種 |
| 115 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001` 綠史萊姆 | 同種 |
| 116 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Blue` 藍史萊姆 |  |
| 117 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Red` 紅史萊姆 |  |
| 118 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 |  |
| 119 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 |  |
| 120 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 121 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 122 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 123 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 124 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 125 | `YakushimaMonster001` 綠史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 126 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Blue` 藍史萊姆 | 同種 |
| 127 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 |  |
| 128 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 |  |
| 129 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 |  |
| 130 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 131 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 132 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 133 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 134 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 135 | `YakushimaMonster001_Blue` 藍史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 136 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Red` 紅史萊姆 | 同種 |
| 137 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 |  |
| 138 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 |  |
| 139 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 140 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 141 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 142 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 143 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 144 | `YakushimaMonster001_Red` 紅史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 145 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Purple` 紫史萊姆 | 同種 |
| 146 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 |  |
| 147 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 148 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 149 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 |  |
| 150 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 |  |
| 151 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 152 | `YakushimaMonster001_Purple` 紫史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 153 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Pink` 夜明史萊姆 | 同種 |
| 154 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 155 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 156 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 157 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 158 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 159 | `YakushimaMonster001_Pink` 夜明史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 160 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 同種 |
| 161 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 162 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 163 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 |  |
| 164 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 165 | `YakushimaMonster001_Rainbow` 彩虹史萊姆 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 166 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster002` 附魔劍 | 同種 |
| 167 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 168 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster002` 附魔劍 |  |
| 169 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 170 | `YakushimaMonster002` 附魔劍 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 171 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster003` 洞穴蝙蝠 | 同種 |
| 172 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 |  |
| 173 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 174 | `YakushimaMonster003` 洞穴蝙蝠 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 175 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 同種 |
| 176 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 177 | `YakushimaMonster003_Purple` 夜明蝙蝠 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 |  |
| 178 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 | 同種 |
| 179 | `YakushimaBoss001` 克蘇魯之眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001` 克蘇魯之眼 |  |
| 180 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 任意 | `YakushimaBoss001_Small` 惡魔眼 | 同種 |
| 181 | `NegativeOctopus_Neutral` 蝕魂魷 | 任意 | `NegativeOctopus_Neutral` 蝕魂魷 | 任意 | `NegativeOctopus_Neutral` 蝕魂魷 | 同種 |
| 182 | `Penguin_Electric` 閃丸丸 | 任意 | `Penguin_Electric` 閃丸丸 | 任意 | `Penguin_Electric` 閃丸丸 | 同種 |
| 183 | `CaptainPenguin_Black` 閃丸王 | 任意 | `CaptainPenguin_Black` 閃丸王 | 任意 | `CaptainPenguin_Black` 閃丸王 | 同種 |
| 184 | `FlyingManta_Thunder` 雷米兒 | 任意 | `FlyingManta_Thunder` 雷米兒 | 任意 | `FlyingManta_Thunder` 雷米兒 | 同種 |
| 185 | `BluePlatypus_Fire` 熱浪鴨 | 任意 | `BluePlatypus_Fire` 熱浪鴨 | 任意 | `BluePlatypus_Fire` 熱浪鴨 | 同種 |
| 186 | `LazyCatfish_Gold` 梆梆鯰 | 任意 | `LazyCatfish_Gold` 梆梆鯰 | 任意 | `LazyCatfish_Gold` 梆梆鯰 | 同種 |
| 187 | `TentacleTurtle_Ground` 金盔仔 | 任意 | `TentacleTurtle_Ground` 金盔仔 | 任意 | `TentacleTurtle_Ground` 金盔仔 | 同種 |
| 188 | `KendoFrog_Dark` 極道蛙 | 任意 | `KendoFrog_Dark` 極道蛙 | 任意 | `KendoFrog_Dark` 極道蛙 | 同種 |
| 189 | `BlueDragon_Ice` 碧月龍 | 任意 | `BlueDragon_Ice` 碧月龍 | 任意 | `BlueDragon_Ice` 碧月龍 | 同種 |
| 190 | `IceNarwhal_Fire` 桃晶鯨 | 任意 | `IceNarwhal_Fire` 桃晶鯨 | 任意 | `IceNarwhal_Fire` 桃晶鯨 | 同種 |
| 191 | `GhostAnglerfish_Fire` 炙燈魚 | 任意 | `GhostAnglerfish_Fire` 炙燈魚 | 任意 | `GhostAnglerfish_Fire` 炙燈魚 | 同種 |
| 192 | `StuffedShark_Fire` 粉粉布偶鯊 | 任意 | `StuffedShark_Fire` 粉粉布偶鯊 | 任意 | `StuffedShark_Fire` 粉粉布偶鯊 | 同種 |
| 193 | `PoseidonOrca` 海皇鯨 | 任意 | `PoseidonOrca` 海皇鯨 | 任意 | `PoseidonOrca` 海皇鯨 | 同種 |
| 194 | `NegativeOctopus` 勾魂魷 | 任意 | `PinkRabbit` 姬小兔 | 任意 | `NegativeOctopus_Neutral` 蝕魂魷 |  |
| 195 | `Penguin` 企丸丸 | 任意 | `ElecCat` 伏特喵 | 任意 | `Penguin_Electric` 閃丸丸 |  |
| 196 | `CaptainPenguin` 企丸王 | 任意 | `ThunderDog` 霹靂犬 | 任意 | `CaptainPenguin_Black` 閃丸王 |  |
| 197 | `FlyingManta` 魯米兒 | 任意 | `Kirin` 雷角馬 | 任意 | `FlyingManta_Thunder` 雷米兒 |  |
| 198 | `Blueplatypus` 衝浪鴨 | 任意 | `LavaGirl` 融焰娘 | 任意 | `BluePlatypus_Fire` 熱浪鴨 |  |
| 199 | `LazyCatfish` 趴趴鯰 | 任意 | `Deer_Ground` 祇岳鹿 | 任意 | `LazyCatfish_Gold` 梆梆鯰 |  |
| 200 | `TentacleTurtle` 盔盔仔 | 任意 | `DrillGame` 碎岩龜 | 任意 | `TentacleTurtle_Ground` 金盔仔 |  |
| 201 | `KendoFrog` 武道蛙 | 任意 | `Ronin_Dark` 鬼刃武士 | 任意 | `KendoFrog_Dark` 極道蛙 |  |
| 202 | `BlueDragon` 碧海龍 | 任意 | `SnowPeafowl` 白真雪雀 | 任意 | `BlueDragon_Ice` 碧月龍 |  |
| 203 | `IceNarwhal` 涼晶鯨 | 任意 | `WeaselDragon_Fire` 桃旋鼬 | 任意 | `IceNarwhal_Fire` 桃晶鯨 |  |
| 204 | `GhostAnglerfish` 冥燈魚 | 任意 | `CandleGhost` 恐炬靈 | 任意 | `GhostAnglerfish_Fire` 炙燈魚 |  |
| 205 | `StuffedShark` 布偶鯊 | 任意 | `SharkKid_Fire` 紅小鯊 | 任意 | `StuffedShark_Fire` 粉粉布偶鯊 |  |
| 206 | `LegendDeer` 默世鹿 | 任意 | `LegendDeer` 默世鹿 | 任意 | `LegendDeer` 默世鹿 | 同種 |
| 207 | `Monkey_Fire` 秋葉猿 | 任意 | `Monkey_Fire` 秋葉猿 | 任意 | `Monkey_Fire` 秋葉猿 | 同種 |
| 208 | `Kirin_Ice` 凌角馬 | 任意 | `Kirin_Ice` 凌角馬 | 任意 | `Kirin_Ice` 凌角馬 | 同種 |
| 209 | `ThunderDog_Ice` 凜光犬 | 任意 | `ThunderDog_Ice` 凜光犬 | 任意 | `ThunderDog_Ice` 凜光犬 | 同種 |
| 210 | `ThunderBird_Ice` 疾霜鳥 | 任意 | `ThunderBird_Ice` 疾霜鳥 | 任意 | `ThunderBird_Ice` 疾霜鳥 | 同種 |
| 211 | `SweetsSheep_Ground` 可可棉花糖 | 任意 | `SweetsSheep_Ground` 可可棉花糖 | 任意 | `SweetsSheep_Ground` 可可棉花糖 | 同種 |
| 212 | `ScorpionMan_Electric` 電針妖 | 任意 | `ScorpionMan_Electric` 電針妖 | 任意 | `ScorpionMan_Electric` 電針妖 | 同種 |
| 213 | `BlackPuppy_Ice` 冬丸 | 任意 | `BlackPuppy_Ice` 冬丸 | 任意 | `BlackPuppy_Ice` 冬丸 | 同種 |
| 214 | `GhostRabbit_Grass` 碧艾莉 | 任意 | `GhostRabbit_Grass` 碧艾莉 | 任意 | `GhostRabbit_Grass` 碧艾莉 | 同種 |
| 215 | `NightBlueHorse_Neutral` 日耀駒 | 任意 | `NightBlueHorse_Neutral` 日耀駒 | 任意 | `NightBlueHorse_Neutral` 日耀駒 | 同種 |
| 216 | `OctopusGirl_Neutral` 夢沫姬 | 任意 | `OctopusGirl_Neutral` 夢沫姬 | 任意 | `OctopusGirl_Neutral` 夢沫姬 | 同種 |
| 217 | `WhiteMoth_Neutral` 絹笠蛾 | 任意 | `WhiteMoth_Neutral` 絹笠蛾 | 任意 | `WhiteMoth_Neutral` 絹笠蛾 | 同種 |
| 218 | `WingGolem_Fire` 丹烽 | 任意 | `WingGolem_Fire` 丹烽 | 任意 | `WingGolem_Fire` 丹烽 | 同種 |
| 219 | `FlowerDoll_Fire` 櫻麗娜 | 任意 | `FlowerDoll_Fire` 櫻麗娜 | 任意 | `FlowerDoll_Fire` 櫻麗娜 | 同種 |
| 220 | `WhiteDeer_Dark` 織夜鹿 | 任意 | `WhiteDeer_Dark` 織夜鹿 | 任意 | `WhiteDeer_Dark` 織夜鹿 | 同種 |
| 221 | `IceSeal_Ground` 巧克力豹冰 | 任意 | `IceSeal_Ground` 巧克力豹冰 | 任意 | `IceSeal_Ground` 巧克力豹冰 | 同種 |
| 222 | `KingSunfish_Thunder` 曼波皇 | 任意 | `KingSunfish_Thunder` 曼波皇 | 任意 | `KingSunfish_Thunder` 曼波皇 | 同種 |
| 223 | `GrassGolem_Dark` 咒心岩傀 | 任意 | `GrassGolem_Dark` 咒心岩傀 | 任意 | `GrassGolem_Dark` 咒心岩傀 | 同種 |
| 224 | `CubeTurtle_Neutral` 淨岩龜 | 任意 | `CubeTurtle_Neutral` 淨岩龜 | 任意 | `CubeTurtle_Neutral` 淨岩龜 | 同種 |
| 225 | `GhostDragon_Fire` 獄熙龍 | 任意 | `GhostDragon_Fire` 獄熙龍 | 任意 | `GhostDragon_Fire` 獄熙龍 | 同種 |
| 226 | `VolcanoDragon_Ice` 川霜龍 | 任意 | `VolcanoDragon_Ice` 川霜龍 | 任意 | `VolcanoDragon_Ice` 川霜龍 | 同種 |
| 227 | `RockBeast_Ice` 寒峰獸 | 任意 | `RockBeast_Ice` 寒峰獸 | 任意 | `RockBeast_Ice` 寒峰獸 | 同種 |
| 228 | `SwordCutlassfish_Fire` 煉刃魚 | 任意 | `SwordCutlassfish_Fire` 煉刃魚 | 任意 | `SwordCutlassfish_Fire` 煉刃魚 | 同種 |
| 229 | `ElecSnail_Ground` 金渦蝸 | 任意 | `ElecSnail_Ground` 金渦蝸 | 任意 | `ElecSnail_Ground` 金渦蝸 | 同種 |
| 230 | `CactusDoll_Dark` 妖抱苞 | 任意 | `CactusDoll_Dark` 妖抱苞 | 任意 | `CactusDoll_Dark` 妖抱苞 | 同種 |
| 231 | `GrassMinotaur_Ice` 冰峰陶洛斯 | 任意 | `GrassMinotaur_Ice` 冰峰陶洛斯 | 任意 | `GrassMinotaur_Ice` 冰峰陶洛斯 | 同種 |
| 232 | `Monkey` 新葉猿 | 任意 | `LavaGirl` 融焰娘 | 任意 | `Monkey_Fire` 秋葉猿 |  |
| 233 | `Kirin` 雷角馬 | 任意 | `SnowPeafowl` 白真雪雀 | 任意 | `Kirin_Ice` 凌角馬 |  |
| 234 | `ThunderDog` 霹靂犬 | 任意 | `IceFox` 吹雪狐 | 任意 | `ThunderDog_Ice` 凜光犬 |  |
| 235 | `ThunderBird` 迅雷鳥 | 任意 | `SnowPeafowl` 白真雪雀 | 任意 | `ThunderBird_Ice` 疾霜鳥 |  |
| 236 | `SweetsSheep` 棉花糖 | 任意 | `SmallArmadillo` 球犰 | 任意 | `SweetsSheep_Ground` 可可棉花糖 |  |
| 237 | `ScorpionMan` 蠱刺妖 | 任意 | `HadesBird_Electric` 雷鳴鳥 | 任意 | `ScorpionMan_Electric` 電針妖 |  |
| 238 | `BlackPuppy` 墨丸 | 任意 | `IceCrocodile` 肚肚鱷 | 任意 | `BlackPuppy_Ice` 冬丸 |  |
| 239 | `GhostRabbit` 魅愛莉 | 任意 | `FlowerDoll` 花麗娜 | 任意 | `GhostRabbit_Grass` 碧艾莉 |  |
| 240 | `NightBlueHorse` 夜冥駒 | 任意 | `WhiteDeer` 淨世鹿 | 任意 | `NightBlueHorse_Neutral` 日耀駒 |  |
| 241 | `OctopusGirl` 墨沫姬 | 任意 | `LongCat` 喵璐璐 | 任意 | `OctopusGirl_Neutral` 夢沫姬 |  |
| 242 | `WhiteMoth` 綢笠蛾 | 任意 | `SleeveRabbit` 兔繡袖 | 任意 | `WhiteMoth_Neutral` 絹笠蛾 |  |
| 243 | `WingGolem` 泰鋒 | 任意 | `RedArmorBird` 燧火鳥 | 任意 | `WingGolem_Fire` 丹烽 |  |
| 244 | `FlowerDoll` 花麗娜 | 任意 | `Ronin` 浪刃武士 | 任意 | `FlowerDoll_Fire` 櫻麗娜 |  |
| 245 | `WhiteDeer` 淨世鹿 | 任意 | `AmaterasuWolf_Dark` 幽焰狼 | 任意 | `WhiteDeer_Dark` 織夜鹿 |  |
| 246 | `IceSeal` 香草豹冰 | 任意 | `Serpent_Ground` 流沙蛇 | 任意 | `IceSeal_Ground` 巧克力豹冰 |  |
| 247 | `KingSunfish` 曼波王 | 任意 | `ElecLizard` 電懶懶 | 任意 | `KingSunfish_Thunder` 曼波皇 |  |
| 248 | `GrassGolem` 雙心岩傀 | 任意 | `CandleGhost` 恐炬靈 | 任意 | `GrassGolem_Dark` 咒心岩傀 |  |
| 249 | `CubeTurtle` 重岩龜 | 任意 | `WhiteDeer` 淨世鹿 | 任意 | `CubeTurtle_Neutral` 淨岩龜 |  |
| 250 | `GhostDragon` 靈曦龍 | 任意 | `Suzaku` 朱雀 | 任意 | `GhostDragon_Fire` 獄熙龍 |  |
| 251 | `VolcanoDragon` 流焰龍 | 任意 | `VolcanicMonster_Ice` 寒霜獸 | 任意 | `VolcanoDragon_Ice` 川霜龍 |  |
| 252 | `RockBeast` 磐峰獸 | 任意 | `Yeti` 白絨雪怪 | 任意 | `RockBeast_Ice` 寒峰獸 |  |
| 253 | `SwordCutlassfish` 鞘刀魚 | 任意 | `SharkKid_Fire` 紅小鯊 | 任意 | `SwordCutlassfish_Fire` 煉刃魚 |  |
| 254 | `ElecSnail` 電渦蝸 | 任意 | `TentacleTurtle_Ground` 金盔仔 | 任意 | `ElecSnail_Ground` 金渦蝸 |  |
| 255 | `CactusDoll` 球抱苞 | 任意 | `BlueberryFairy` 梅莉姆 | 任意 | `CactusDoll_Dark` 妖抱苞 |  |
| 256 | `GrassMinotaur` 密林陶洛斯 | 任意 | `RockBeast_Ice` 寒峰獸 | 任意 | `GrassMinotaur_Ice` 冰峰陶洛斯 |  |
| 257 | `BlueSkyDragon` 霄龍 | 任意 | `BlueSkyDragon` 霄龍 | 任意 | `BlueSkyDragon` 霄龍 | 同種 |
| 258 | `FlowerPrince` 夜蔓爵 | 任意 | `FlowerPrince` 夜蔓爵 | 任意 | `FlowerPrince` 夜蔓爵 | 同種 |
| 259 | `Mothman` 暮塵蛾 | 任意 | `Mothman` 暮塵蛾 | 任意 | `Mothman` 暮塵蛾 | 同種 |

---

## 5. 與既有報告的勘誤

| 既有報告位置 | 原說法 | 勘誤 | 證據 |
|---|---|---|---|
| `palworld-data-sources.md` §4.1 步驟 2、§4.2 程式碼 | 「同種繁殖檢查」是獨立步驟：同種就回傳自己 | 遊戲沒有這個步驟，同種結果由同種特殊組合與公式導出；奧滄鯨（→ 磐甲龍）與花冠葉泥泥（→ 葉泥泥）是例外 | A/D |
| `palworld-data-sources.md` §4.1 步驟 4 | 排除「`CombiRank <= 0` 或 `IgnoreCombi`」 | 遊戲只排除 `IsBoss`、`IgnoreCombi` 與特殊組合子代，不檢查繁殖力範圍；候選池另含 2 個任務列（不會勝出） | A/D |
| `palworld-data-sources.md` 多處 | 特殊組合「約 257 筆」 | 資料表 258 列＝有效 250 列＋未實裝 7 列＋重複 1 列 | A |
| `palworld-v1-game-systems.md` §6.2 第 2 點 | 突變候選池允許特殊組合子代「（含亞種、傳說等）」 | **傳說不會是突變結果**：傳說是 `IgnoreCombi`，突變仍會排除；允許的只有非 `IgnoreCombi` 的特殊組合子代（亞種等，其中 55 種可被突變配出） | A/D |
| `palworld-v1-game-systems.md` §6.2 第 2 點 | 只寫「以較低繁殖力、差值與隨機偏移計算」 | 補上精確算式（§3.3.2）與目標範圍 11–1860；係數不在 CDO 中，是原生常數，本報告已從 Linux 執行檔讀出 | A |
| `palworld-v1-game-systems.md` §6.3 | `Combi_BossPalRate = 0.05` | 數值正確，但這是 BP 覆寫值，原生預設為 0.1；判定與親代無關；轉換目標為「同 Tribe 第一個合格頭目列」 | A |
| `data/palworld/breeding.json` `mutation.constantsSource` | `BP_PalGameSetting+cpp-defaults-v1.0.5`（數值抄自 PalCalc） | 數值已由本報告在 Linux 執行檔中獨立驗證相同（只記錄，不修改） | A |
| `data/palworld/breeding.json` `rules.sameSpeciesProducesSelf: true`；`BreedingSolver` 步驟 2 | 同種一律得到自己 | 對奧滄鯨、花冠葉泥泥不成立（只記錄，不修改） | A/D |
| `palworld-terminology-audit.md` §2（引 PalDB／wiki） | PalDB「取 IndexOrder 小者」、wiki「lowest index number」 | 既有報告已註明屬舊口徑；本報告確認是 `CombiDuplicatePriority` 大者勝，實際效果為等距時取繁殖力較高者 | A/D |
| palworld.wiki.gg Breeding（外部） | 平均「四捨五入」 | 實際為無條件進位 | D＋C |

---

## 6. 來源衝突（並列各方，不選邊）

| 議題 | 說法 A | 說法 B | 本報告資料 |
|---|---|---|---|
| 突變基礎機率 | 1%（wiki 2026-11-21、PalDB v1.0.5、GamingBolt 2026-07-22、Palpedia v1.0.4） | 「約 5%」（某攻略，未具名，出處不明，疑似與頭目 5% 混淆）；NerdSchalk 稱蔬菜蛋糕 10–15%；另有「實測 0.7–1%」 | 原生常數 0.01（A） |
| 蔬菜蛋糕的突變判定 | 每顆蛋各擲一次，「等同 2%」（PalCalc evidence、PalDB、GamingBolt） | 兩顆蛋共用一次判定（Palpedia） | PalCalc 反組譯支持各擲一次（D） |
| 奧滄鯨能否配出 | 同種得到自己，另有其他組合（Pindrop、Palpedia、PalSphere 等計算機；PalCalc 配對表） | — | 沒有同種組合且為 `IgnoreCombi` → 無法配種取得（A/D） |
| 花冠葉泥泥同種 | 得到自己（PalCalc 配對表、本專案拆包工具） | 得到普通葉泥泥（PalCalc 機制文件與 evidence） | 支持 B（A/D） |
| 磐甲龍能否一般配出 | 不能，只能靠突變（Palpedia） | 有 59 組以上親代（Gamer-Guides、allthings.how） | 123 組（皆含傳說等 `IgnoreCombi` 親代，或磐甲龍本身）（A/D） |
| 突變物種的稀有度 | 「much rarer」（wiki） | 「同程度レア度」（Game8 2026-07-29） | 目標約為較低親代繁殖力的 50–60% → 支持 A（A/D） |
| 貝菈露潔能否配出 | 同種可配出（wiki、Palpedia、PalSphere） | 不能配出（Pindrop） | 有同種組合（A） |

---

## 7. 未解問題與遊戲內實測步驟

1. **奧滄鯨同種配種**（預期：磐甲龍的蛋，不是奧滄鯨的蛋）：將一雄一雌奧滄鯨放入配種牧場，放一般蛋糕，取得 3 顆以上的蛋後確認蛋的種類並孵化。若孵出奧滄鯨，代表遊戲另有未還原的同種規則，須修正 A/D 結論。
2. **花冠葉泥泥同種配種**（預期：普通葉泥泥）：步驟同上，孵化後確認外觀與圖鑑項目。
3. **`IgnoreCombi` 異種配種**（預期：空渦龍 ＋ 霄龍 → 磐甲龍；綠史萊姆 ＋ 棉悠悠 → 皮皮雞）：用來確認傳說與聯動帕魯能和其他物種配對，並以自身繁殖力計算。
4. **蔬菜蛋糕的突變判定是否每顆蛋各自獨立**：使用蔬菜蛋糕連續產蛋（建議 1,000 輪以上），統計「兩顆都是突變蛋」的比例。各擲一次時約為 0.01%，共用一次判定時約為 1%。
5. **傳說同種突變**（預期：空渦龍 × 空渦龍的突變蛋 100% 為頭目磐甲龍）：搭配豪華蔬菜蛋糕產大量蛋，記錄突變蛋孵化結果。
6. **頭目親代對子代沒有影響**：以「頭目 ＋ 一般」與「一般 ＋ 一般」的同物種組合各產 100 顆蛋，比較子代物種與頭目比例（預期都是約 5%）。
7. **`BossOrRarePal_TalentMin = 50` 是否作用於配種產生的頭目**（交 R1）：統計 5% 頭目子代的潛力值下限是否為 50。
8. **突變分布驗證**：以棉悠悠 × 棉悠悠收集 30 顆以上突變蛋，比對 §3.3.2 的 29 種分布（目標上限 1830＝碧海龍）。
9. 比較邏輯（`Nearest`、`RoundToInt`、決勝規則）尚未在 Linux 執行檔逐指令驗證；如需升級為 A，須反組譯 `Nearest` 與突變函式。

---

## 8. 附註：與本專案資料的對應

- `data/palworld/pals.json` 的 `acquisition.sources` 沒有把「僅同種特殊組合」標為 `breeding_unique`（例：喚冬獸只有 `field_boss／wild_*`），但貝菈諾娃有標記（因為還有第 68 列）。這屬於資料呈現問題，本報告只記錄。
- 拆包工具 `BreedingSolver` 的決勝順序（距離 → 優先序降冪 → `InternalIndex` 升冪）與遊戲等價：`InternalIndex` 依可收錄列的序列化順序編號，相對順序不變。

---

## 9. 來源清單

**本機一手（2026-11-24 讀取，build 25247047）**
- `.cache/palworld-server/Pal/Content/Paks/Pal-LinuxServer.pak`：`Pal/Content/Pal/DataTable/Character/DT_PalMonsterParameter`、`DT_PalCombiUnique`、`Pal/Content/Pal/Blueprint/System/BP_PalGameSetting`、`Pal/Content/Pal/DataAsset/MapObject/Breeding/DA_BreedingItemEffectData`
- `.cache/palworld-server/Pal/Binaries/Linux/PalServer-Linux-Shipping`：反射描述子位址 `0x1594948–0x1594e80`（`Combi_*`）、`0x158a4d8`（`BossOrRarePal_TalentMin`）；建構子位移 `0x7020609`、`0x7021b44`、`0x7021ba5`；常數池 `0x54b100`（以上皆為檔案位移，ELF 非 PIE）
- `data/palworld/pals.json`、`breeding.json`、`manifest.json`、`l10n/zh-Hant.json`；`tools/PalworldExtractor/src/PalworldExtractor.Cli/Breeding/BreedingSolver.cs`、`Extract/CoreDataExtractor.cs`
- `.cache/golden/palcalc/breeding.json`、`db.json`（PalCalc DB v28）

**英文**
- PalCalc：[PALWORLD-BREEDING-MECHANICS.md](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)；[evidence.md（1.0.5.102999，審查日 2026-10-21～29）](https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md)
- palworld.wiki.gg：[Breeding](https://palworld.wiki.gg/wiki/Breeding)（最後編輯 2026-11-21）；[Mutated Egg](https://palworld.wiki.gg/wiki/Mutated_Egg)（最後編輯 2026-11-10）；[Talk:Breeding](https://palworld.wiki.gg/wiki/Talk:Breeding)（1.0 相關留言 2026-07-13）
- Palpedia：[Mutated Pals Guide](https://palpedia.com/guides/mutated-pals)（標示 v1.0.4，無日期）
- op.gg：[Mutation Calculator](https://op.gg/da/palworld/breeding/mutation)（Beta，無版本）
- allthings.how：[Everything that changed about breeding in 1.0](https://allthings.how/everything-that-changed-about-breeding-in-palworld-1-0/)（2026-07-12 更新）
- GamingBolt：[Palworld 1.0 Mutation Guide](https://gamingbolt.com/palworld-1-0-guide-new-mutation-mechanic-and-how-best-to-use-it)（2026-07-22）
- 搜尋結果摘要中提及、但未逐頁核對（僅作衝突並列）：Pindrop、PalSphere、Gamer-Guides、NerdSchalk

**繁中**
- PalDB：[配種牧場（Breed Combi／Breed Unique，含 Mutation 欄）](https://paldb.cc/tw/Breeding_Farm)；[突變被動](https://paldb.cc/tw/Mutation)（標示 v1.0.5，2026-09-15）
- games.gg 繁中：[如何獲取 Mutation Pals 與蛋](https://games.gg/zh-Hant/palworld/guides/palworld-10-攻略如何獲取-mutation-pals-與蛋/)
- 巴哈姆特《幻獸帕魯》精華區：本次未找到 1.0 突變專文；繁殖力口徑沿用既有報告引用的[配種攻略](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=87)（EA 時期，部分已過時）

**日文**
- GameWith：[突然変異](https://gamewith.jp/palworld/569258)（2026-11-22 更新；棉悠悠同種得到碧海龍的實例）
- Game8：[突然変異タマゴ](https://game8.jp/pal-world/797769)（2026-07-29 更新）
