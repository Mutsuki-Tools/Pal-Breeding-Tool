# 《幻獸帕魯》主動技能與其他個體素質的遺傳研究（R5）

> 遊戲版本基準：buildId `25247047`、gameVersion `1.0.5.102999`（Linux 專用伺服器拆包）
> 研究日期：2026-11-24
> 證據等級：**A** 拆包資料直接讀到／**B** 執行檔佐證（本機只能取得反射名稱；演算法細節引用 PalCalc 對同版本 Windows 執行檔 buildId `25246127` 的原生反組譯，寫作「B（反組譯）」以和「B（反射名稱）」區分）／**C** 多個獨立社群來源一致／**D** 單一來源或推測。標「〔官〕」者為 Pocketpair 官方更新公告或遊戲內官方文字。
> 相關報告：[`palworld-v1-game-systems.md`](palworld-v1-game-systems.md)（第 4、6 節）、[`palworld-mech-passives.md`](palworld-mech-passives.md)（R1，被動技能）、[`palworld-mech-species-mutation.md`](palworld-mech-species-mutation.md)（物種與突變）、[`palworld-mech-farm-eggs.md`](palworld-mech-farm-eggs.md)（R4，牧場與蛋）、[`palworld-mech-gender.md`](palworld-mech-gender.md)（R2，性別）。

## 摘要：影響配種計算的關鍵結論

1. **主動技能的遺傳池只看親代「已裝備」的技能格（`EquipWaza`），不看已學會清單（`MasteredWaza`）**（A〔官〕＋B（反組譯）＋C）。v1.0 官方更新公告明寫遺傳技能改為從親代設定的 3 個技能欄抽選；搶先體驗版是從「已學會的全部技能」抽，這是 wiki.gg 與 2024 年社群文章仍寫「學過的技能都會遺傳、要把親代留在 Lv 1」的原因（已過時）。
2. **一般配種最多遺傳 1 招**：雙親已裝備技能合併、去重，剔除 `IgnoreRandomInherit=true` 的技能後，從剩下的池中**均勻抽 1 招**；池空就不遺傳（B（反組譯）＋C）。同一招在雙親身上重複不會提高機率。專屬技能與念動引力（`Psychokinesis`）會被剔除。v1.0.5 共 103 招可隨機遺傳（A）。
3. **想讓目標技能 100% 遺傳，要讓過濾後的池只剩它**：另一方親代只裝備專屬技能，或也裝備同一招（B（反組譯）推導）。能不能把技能卸到 0 招**仍未證實**：遊戲有官方的「卸下技能」操作與「無技能」空格字串（A），新孵化的個體也常只有 1～2 招，但沒有任何來源測過能否卸下最後一招（未解 Q1）。
4. **特製蛋糕（`Cake05`）把雙親全部合法的已裝備技能寫進子代的已學會清單，但只裝備前 3 招**（A＋B（反組譯））。孵化時的裝備順序是「隨機抽中的 1 招 → 子代物種的 Lv 1 技能 → 親代 A 的技能 → 親代 B 的技能」（去重後取前 3）。所以「最多 6 招」指的是已學會清單，不是裝備格；其餘可到隊伍畫面自行換上。官方對特製蛋糕的說明只提到被動技能〔官〕。
5. **突然變異會額外給 1 招**：條件是屬性等於子代第一屬性、`Strength=Strong`、可遺傳且未停用的技能；全遊戲只有 30 招符合（A）。抽中的技能會寫入已學會清單；裝備格未滿就補上，滿了就**取代最後一格**（B（反組譯））。各屬性的候選數是 2～7 招（表 C）。
6. **潛力值不是「每項獨立 30%／30%／40%」**（B（反組譯）；與 C 級社群說法衝突）。三項先各抽一個 0–100 的隨機值，每項再各自擲一次 50／50 決定採用父或母的值；接著以權重 `[3,2,1]`（A）抽模式，決定哪幾項改用親代值：
   - 只繼承 1 項（50%）：HP、攻擊、防禦三選一。
   - 第 2 組（33.3%）：「三項全繼承」「HP＋防禦」「HP＋攻擊」三選一。
   - 第 3 組（16.7%）：三項全繼承。

   因此每項的繼承率是 **HP 2/3、攻擊 5/9、防禦 5/9**，三項全繼承的機率是 **5/18 ≈ 27.8%**。至少繼承 1 項，也**不會**出現「攻擊與防禦繼承、HP 隨機」。社群的 30/30/40 來自搶先體驗版的抽樣，平均起來和本模型相近，但它假設三項獨立，算出的三項全繼承是 21.6%，比本模型低。
7. **蘑菇蛋糕（`Cake02`）與豪華蔬菜蛋糕（`Cake04`）在決定潛力值後，對三項各自加 1～5（均勻，上限 100）**（A：數值；B（反組譯）：時機）。突變子代改為三項各自均勻抽 90～100，不走親代繼承，也不吃蛋糕加成（B（反組譯）＋C）。突變時用的是 C++ 預設值，`BP_PalGameSetting` 沒有覆寫（A：CDO 中不存在）。
8. **除了被動技能、潛力值與主動技能，其他素質都不遺傳**（B（反組譯）＋B（反射名稱）＋C）。孵化流程只把物種、性別、潛力值、已裝備與已學會技能、被動清單 6 類欄位複製給子代。等級、階級（濃縮星數）、帕魯之魂強化、信賴度、覺醒、應用技術書加的工作適應性、自訂名稱、幸運帕魯身分都從預設值開始。頭目帕魯是子代另外擲的 5%，不看親代（A＋C，細節屬 R3）。幸運帕魯的「稀有」被動可以照一般被動規則遺傳，但子代不會發光、也不會變大（C）。

## 範圍

- **主動技能**：遺傳池來源、遺傳數量、特製蛋糕、突然變異的額外技能、Lv 1 技能、新孵化個體的已學會與已裝備技能、升級時的自動裝備、卸下與替換的操作，以及 320 招逐技能表與 299 種逐物種表。
- **潛力值**：繼承模式權重、每項取自哪個親代、未繼承項目的分布、蘑菇蛋糕與豪華蔬菜蛋糕的加成、上限、突變保底、笑魘貓多給的蛋的重抽規則、潛力果實。
- **其他素質**：幸運帕魯、等級、階級、帕魯之魂、信賴度、覺醒、工作適應性、頭目帕魯（只確認）、自訂名稱、外觀（`SkinName`）。
- **不在範圍**：被動技能遺傳細節（R1）、子代物種與突變物種計算（物種／突變報告）、性別（R2）、頭目帕魯機率細節（R3）。

## 方法與來源

1. **拆包資料（A）**：在暫存目錄建立一次性 .NET 9 主控台程式，用 CUE4Parse 1.2.2 讀取 `Pal-LinuxServer.pak`。讀取的檔案如下：
   - `BP_PalGameSetting` 的 CDO（348 個屬性）與 `DA_BreedingItemEffectData`；
   - `DT_WazaDataTable`（385 列，含 `Strength`、`IgnoreRandomInherit`、`DisabledData`）與 `DT_WazaMasterTamago`（7,111 列）；
   - 配種牧場與古代文明配種器的藍圖參數元件；
   - `DT_UI_Common_Text_Common`、`DT_HelpGuideDescText`、`DT_TutorialMessage_Text`、`DT_BuildObjectDescText_Common` 的繁中、日文原文與英文版。

   另外直接引用專案已輸出的 `data/palworld/active-skills.json`、`pals.json`、`progression.json`、`breeding.json` 與 `l10n/zh-Hant.json`。
2. **執行檔反射名稱（B）**：對 `PalServer-Linux-Shipping` 執行 `strings`（73 萬行），找出技能、潛力值、幸運帕魯、孵化與個體存檔欄位相關的反射名稱，並觀察名稱在字串表中的相鄰關係，用來判斷屬性屬於哪個類別。
3. **反組譯（B（反組譯））**：引用 PalCalc 對 `1.0.5.102999` Windows 執行檔的 `evidence.md`（審查期間 2026-10-21～10-29）中的 `Child attacks`、`Child IVs`、`Shared child-save boundary` 與 `Wild-Pal attacks` 等節。本機用純 Python 列舉其亂數常數的 32,768 種輸入，驗證各分箱大小（第 2.2 節）。
4. **網路來源**：
   - 官方：Steam 社群公告（v1.0 正式版更新紀錄，2026-07-10；v1.0.2～v1.0.5）。
   - 英文：palworld.wiki.gg（Breeding 頁 2026-11-21 版；主動技能段落寫於 2026-02-03，屬搶先體驗版時期）、PalCalc、Steam 討論區、PalSphere、MP1st。
   - 日文：Game8、palworld-lab、redfreshet、神ゲー攻略、GameWith。
   - 繁中：PalDB 繁中、巴哈姆特哈啦區（直接連線被拒，只取得搜尋摘要）。

   請求中沒有帶任何使用者資訊。

## 1. 主動技能的遺傳

### 1.1 已裝備與已學會：兩份清單（A＋B）

| 項目 | 內容 | 證據 |
| :-- | :-- | :-- |
| 個體有兩份技能清單 | 存檔欄位 `EquipWaza`（已裝備，最多 3 格）與 `MasteredWaza`（已學會）；讀取函式為 `GetSaveParameterValue_EquipWaza`、`GetSaveParameterValue_MasteredWaza` | B（反射名稱） |
| 裝備上限 3 格 | 教學訊息 `TUTORIAL_COMMON_6`：最多只能裝備 3 個主動技能 | A〔官〕 |
| 可用技能＝已學會清單＋目前等級以下的升級技能 | 判斷「是否學會」時，系統讀 `MasteredWaza`，再加上 `DT_WazaMasterLevel` 中習得等級 ≤ 目前等級的技能，**不讀** `EquipWaza` | B（反組譯） |
| 換技能的地方 | 說明 `Help_17`：在選單的「隊伍」分頁替換已學會的主動技能。帕魯終端有「查看主動技能」（`PALBOX_GUIDE_ShowActiveSkillSet`）。wiki.gg 也說兩處都能換 | A〔官〕＋C |
| 卸下技能 | 介面字串 `STATUS_REMOVE_WAZA`＝「卸下技能」，空格顯示「無技能」（`ACTIVE_SKILL_EMPTY_SLOT`）；冷卻中不能替換或移除（`DIALOG_CANNOT_CHANGE_ACTIVE_SKILL_WHILE_COOLDOWN`）。伺服器 RPC 有 `AddEquipWaza_ToServer`、`RemoveEquipWaza_ToServer`、`ReplaceEquipWaza_ToServer`，另有內部用的 `ClearEquipWaza` | A〔官〕＋B（反射名稱） |
| 卸到 0 招 | 沒有任何來源測過。卸下操作只改寫裝備陣列（PalCalc 指出移除函式只寫 `EquipWaza` 的指標與數量），找不到「至少留 1 招」的檢查證據，但也無法排除 | 未解（Q1） |
| 學會新技能的提示 | `PAL_NEW_SKILL_LEARNED`：學會新的主動技能，可至帕魯畫面更換技能 | A〔官〕 |

### 1.2 一般配種：從已裝備池抽 1 招

v1.0 正式版更新紀錄（2026-07-10）原文的意思是：遺傳的主動技能改為從親代設定的 3 個技能欄隨機選出〔官〕。PalCalc 反組譯的流程（B（反組譯））如下：

```text
合格(w) = DT_WazaDataTable 有此列 且 IgnoreRandomInherit = false
池 = 依序去重( 合格(親代A.EquipWaza) + 合格(親代B.EquipWaza) )
已學會 = []；起始 = []
若 池 非空：w = 池[均勻索引]；已學會.加入(w)；起始.加入(w)
對 子代物種每個習得等級 = 1 的技能 t：起始.不重複加入(t)      # 不寫入已學會
若 蛋糕.bInheritAllActiveSkills：
    依 A 的裝備順序、再 B 的裝備順序，把每個合格技能不重複加入 已學會 與 起始
子代.MasteredWaza = 已學會
子代.EquipWaza    = 起始 的前 3 筆
```

要點：

- **遺傳數量**：一般配種最多 1 招（C：Game8、redfreshet、palworld-lab、Reddit 一致）。
- **重複不加權**：池先去重，雙親都裝備同一招，抽中機率也不會提高（B（反組譯）＋D：PalCalc 文件）。
- **抽中子代本來就會的 Lv 1 技能**：仍算遺傳成功，但不會多出新技能。
- **過濾條件只有 `IgnoreRandomInherit`**：`DisabledData=true` 的 9 列本來就全部 `IgnoreRandomInherit=true`（A）。
- **v1.0.5 統計**：`DT_WazaDataTable` 中 103 招可遺傳、282 個技能類型被排除（A，與 PalCalc 計數一致）。

**讓目標技能 100% 遺傳的做法**（B（反組譯）推導，C：社群也提到「另一方只帶不可遺傳技能」）：讓兩方的裝備格經過濾後只剩目標技能。例如：

- 親代 A 只裝備目標技能，親代 B 只裝備專屬技能（會被剔除）；
- 或雙親都只裝備目標技能。

這兩種做法都不需要把技能卸到 0 招，但前提是能卸下多餘的技能，只留 1 格。

### 1.3 特製蛋糕：全部寫入已學會，只裝備前 3 招

- `DA_BreedingItemEffectData` 中，`Cake05` 的 `bInheritAllActiveSkills = true`，其餘 4 種為 `false`（A）。
- 繁中官方道具說明只寫「更容易繼承親代的被動技能」，官方更新公告也只提被動技能（A〔官〕）。主動技能全部繼承是拆包欄位與日文攻略（palworld-lab、redfreshet）的說法（A＋C）。
- **實際結果**（B（反組譯））：親代 A、B 已裝備的合格技能（最多 3＋3 招，去重）全部寫入子代的 `MasteredWaza`；但 `EquipWaza` 只取「隨機抽中的那招 → 子代 Lv 1 技能 → A 的技能 → B 的技能」去重後的前 3 招。孵化後到隊伍畫面就能換上其餘技能。
- 特製蛋糕**沒有**取代一般流程的「抽 1 招」，而是在它之後追加，所以抽中的那招一定排第 1 格。
- 古代文明配種器與配種牧場用同一份 `DA_BreedingItemEffectData`。兩者的 `TargetItemIds` 都包含 `Cake05`（A），所以一般配種牧場也能用特製蛋糕。allthings.how 說要在古代文明配種器才有效，與拆包資料不符。

### 1.4 突然變異的額外技能

PalCalc 反組譯（B（反組譯））：

```text
若為突變：
    屬性 = 子代物種的 ElementType1
    候選 = DT_WazaDataTable 中 Element = 屬性、Strength = Strong、
           IgnoreRandomInherit = false、DisabledData = false 的列
    若候選非空：w = 候選[均勻索引]
        子代.MasteredWaza.不重複加入(w)
        若 w 未裝備：裝備格 < 3 就追加，否則取代最後一格
```

本機重讀 `DT_WazaDataTable`（A）：符合條件的有 **30 招**，各屬性 2～7 招（表 C）。沒有標 `Strength` 的較新技能（例如潮湧迸發 `SeaGush`、輝耀彈 `RadiantBarrage`、翠耀罡風 `WindBurst`，`Strength=None` 共 17 招）不在候選內。由於「突變一律變成頭目形態」，加上 Lv 1 技能與遺傳的 1 招，突變子代孵化時常見 3 格全滿，這時額外技能會擠掉 Lv 1 技能或遺傳技能所在的最後一格（B（反組譯）推導）。社群只說突變會帶「高等級技能」（PalDB，D），沒有細節。

### 1.5 新孵化個體的技能內容

| 情境 | 已學會 `MasteredWaza` | 已裝備 `EquipWaza`（順序） | 證據 |
| :-- | :-- | :-- | :-- |
| 一般配種，池非空 | {遺傳的 1 招} | [遺傳技能, Lv 1 技能]（兩者相同時只有 1 格） | B（反組譯） |
| 一般配種，池空 | {} | [Lv 1 技能] | B（反組譯） |
| 特製蛋糕 | {遺傳的 1 招 ∪ 雙親全部合格已裝備技能} | 上列順序去重後的前 3 招 | B（反組譯） |
| 突然變異 | 上列結果 ∪ {Strong 額外技能} | 未滿就追加，滿了取代最後一格 | B（反組譯） |

- **每個物種剛好有 1 個 Lv 1 技能**（A：299 種都只有 1 列 `level = 1`）。其中 253 種是一般可遺傳技能，29 種是專屬技能，17 種是無果實遺傳技（毒霧或暗黑球）。逐物種見表 D。
- Lv 1 技能**不寫入** `MasteredWaza`，但因為「可用技能」會把目前等級以下的升級技能加進來，所以子代從頭到尾都擁有它（B（反組譯））。
- **孵出等級**：`BuildObj_HatchedPalCharacterLevel` 是 `UPalGameSetting` 的屬性（B（反射名稱），在字串表中與其他遊戲設定相鄰），但 `BP_PalGameSetting` 的 CDO 沒有覆寫（A），值取決於 C++ 預設。社群普遍認為是 Lv 1（C），v1.0.5 尚無明確來源（Q4）。
- **升級時自動裝備**：升級時，新等級區間的升級技能若有空格就自動裝上；`IsAutoEquipMasteredWaza` 為 true 時，格子滿了**會取代威力最低的技能**（B（反組譯））。此屬性預設為 true，CDO 與 ini 都沒有覆寫，介面也找不到對應選項（A）。所以把遺傳得來的技能留在親代裝備格後，**一升級就可能被換掉**，配種前要重新確認（D：推導）。
- **野生個體的預設裝備**：升級技能依習得等級**由高到低**加入，捕獲時截到前 3 格（B（反組譯））。野生親代預設裝備的是它目前等級最高的 3 招，不是 Lv 1 技能。

### 1.6 不可遺傳、專屬與只能靠遺傳取得的技能

| 分類 | `IgnoreRandomInherit` | 有技能果實 | 數量（A） | 說明 |
| :-- | :-: | :-: | --: | :-- |
| 一般可遺傳 | false | 是 | 92 | 可透過升級、技能果實或遺傳取得 |
| 無果實遺傳技 | false | 否 | 11 | 物種本身不會靠升級學到時，只能靠遺傳取得；例外是毒霧，也可能出現在迅雷鳥、冰縛靈的幸運帕魯額外技能池（`DT_WazaMasterTamago`） |
| 專屬技能 | true | 否 | 216 | 官方說明寫「〇〇的專屬技能」（A），不能遺傳 |
| 果實限定 | true | 是 | 1 | 念動引力（`Psychokinesis`）。不能遺傳，而且被 `FarmSkillFruitsLotteryExcludeItemIds = SkillCard_Psychokinesis` 排除在技能果樹園的栽培抽選外（A） |

另有 3 個非 `Unique_` 開頭的專屬技能：`CreepingBubble`、`SelfDestruct_Bee`、`StarMine`（A）。逐技能完整清單見表 A（可遺傳與果實限定的 104 招）與表 B（216 招專屬技能）。

### 1.7 幸運帕魯的額外技能池（參考）

`DT_WazaMasterTamago` 的 7,111 列全部以 `BOSS_<物種>` 為鍵，涵蓋 283 個 ID（A）。PalCalc 證實它是**野生幸運帕魯**生成時額外抽 1 招的技能池，重複列會分開計入抽籤（B（反組譯））。抽中的技能寫入 `MasteredWaza`。所以幸運帕魯可能帶著物種升級學不到的可遺傳技能，可以當作遺傳技的來源親代。這個池共 47 種技能，46 種是一般可遺傳技能，1 種是毒霧（A）。

- 官方說明 `Help_40` 寫：幸運帕魯擁有特殊的被動技能與主動技能〔官〕。
- v1.0 公告寫：前期區域的幸運帕魯不再帶過強的主動技能〔官〕。這和低階物種的池只有 9 招相符（A）。
- 299 種中有 25 種沒有對應列，例如奧滄鯨（`KingWhale`）與 `Yakushima*` 系列（A）。

## 2. 潛力值

### 2.1 參數（A）

| 參數 | 值 | 來源 |
| :-- | :-- | :-- |
| `Combi_TalentInheritNum` | `[3, 2, 1]` | `BP_PalGameSetting` CDO |
| `Cake02`／`Cake04` 的 `TalentBonusMin..Max` | 1..5 | `DA_BreedingItemEffectData` |
| `Cake`／`Cake03`／`Cake05` 的加成 | 0..0 | 同上 |
| `Combi_MutationMinTalent` | CDO 沒有覆寫，C++ 預設 90 | A（CDO 中不存在）＋B（反組譯：`MOV word [RDI+0x1df0], 0x035a`） |
| 潛力果實 | 生命之果、剛力之果、堅壁之果，各使對應潛力值 +10 | `DT_TalentUpItem`（`progression.json`） |
| 存檔欄位 | `Talent_HP`、`Talent_Shot`、`Talent_Defense`；另有舊欄位 `Talent_Melee`，生成時複製 `Talent_Shot` 的值 | B（反射名稱）＋B（反組譯） |
| 野生頭目與幸運帕魯的潛力值下限 | `BossOrRarePal_TalentMin`（`UPalGameSetting`，CDO 沒有覆寫，值未知） | B（反射名稱） |

### 2.2 一般配種的機率模型（B（反組譯））

符號：雙親為 P1、P2；每項 s ∈ {HP, 攻擊, 防禦}。

1. **隨機值**：每項先各抽一個 R_s ∈ {0..100}。以 15 位元亂數乘常數 `0x3B4A0194`（≈101/32767）後截斷，本機列舉 32,768 種輸入：101 個值各落 324 或 325 次，等同均勻分布（誤差 < 0.3%）。
2. **親代來源**：每項**各自**擲一次 50／50，決定親代值 S_s 取 P1 或 P2 的該項（常數 `0x38800100`；列舉結果為 16,384 比 16,384，**恰為 50／50**）。三項的來源互相獨立，可能 HP 取父、攻擊取母。
3. **模式**：K = WeightedIndex([3,2,1])。列舉分箱為 16,384／10,922／5,462，即 P(K=0)=0.5000、P(K=1)=0.3333、P(K=2)=0.1667。K≠2 時再擲 J = 均勻三選一（分箱 10,923／10,922／10,923）。

| K | J | 改用親代值的項目 | 機率 |
| :-: | :-: | :-- | --: |
| 0 | 0 | HP | 1/6 |
| 0 | 1 | 攻擊 | 1/6 |
| 0 | 2 | 防禦 | 1/6 |
| 1 | 0 | HP、攻擊、防禦 | 1/9 |
| 1 | 1 | HP、防禦（攻擊隨機） | 1/9 |
| 1 | 2 | HP、攻擊（防禦隨機） | 1/9 |
| 2 | — | HP、攻擊、防禦 | 1/6 |

4. **未繼承的項目**保留第 1 步的隨機值 R_s。
5. **蛋糕加成**：使用 `Cake02` 或 `Cake04` 時，三項最終值各自加 1～5（均勻，各 6,553 或 6,554 次），再夾在 0～100。PalCalc 的說法是「加到每個選定值」，其機制文件寫作「每項潛力值」，本報告解讀為**繼承項與隨機項都加**（D；驗證方法見 Q3）。
6. 寫入 HP、攻擊、防禦，並把攻擊值複製到 `Talent_Melee`。

**推導結果**：

| 指標 | 值 |
| :-- | :-- |
| 恰好繼承 1／2／3 項 | 50%／22.2%／27.8% |
| HP 被繼承 | 2/3 ≈ 66.7%（各親代 33.3%，隨機 33.3%） |
| 攻擊、防禦各自被繼承 | 5/9 ≈ 55.6%（各親代 27.8%，隨機 44.4%） |
| 三項平均 | 繼承 59.3%（各親代 29.6%），隨機 40.7%。這接近社群 30/30/40 的實測，但三項**並不獨立** |
| 不可能出現的組合 | 0 項繼承；只有「攻擊＋防禦」繼承 |

**範例**（未用蛋糕；把隨機值剛好等於 100 的機率取 1/101）：

- 雙親都是 100/100/100，子代三項都是 100 的機率：5/18 + (2/9)(1/101) + (1/2)(1/101)² ≈ **28.0%**。社群獨立模型算出的是 0.6³＝21.6%。
- 同條件使用蘑菇蛋糕：隨機項加成後達 100 的機率約 4/101。若加成也套用到隨機項，機率約 **28.7%**。
- 一方 100/100/100、另一方 0/0/0：子代三項都是 100 的機率 ≈ (5/18)(1/8) + (2/9)(1/4)(1/101) + (1/2)(1/2)(1/101)² ≈ **3.5%**。
- **上限 100**：沒有蛋糕時，繼承項不會超過親代值；用蘑菇蛋糕或豪華蔬菜蛋糕時，繼承項會加 1～5，所以子代可以**超過雙親**並逐代往上推到 100（B（反組譯）推導）。

### 2.3 突然變異（B（反組譯）＋C）

- HP、攻擊、防禦各自獨立抽 m + 均勻索引(101−m)，m = `Combi_MutationMinTalent` = 90，也就是 90～100 均勻（11 個值，各約 9.09%）。
- 不走親代繼承，也不加蛋糕加成。豪華蔬菜蛋糕產出的突變蛋同樣只有 90～100。
- 社群來源（PalDB 繁中、wiki.gg、redfreshet）都說突變子代潛力值很高或為 90～100（C）。

### 2.4 笑魘貓多給的蛋（B（反組譯），屬 R4 範圍，摘要）

笑魘貓（`NaughtyCat`）夥伴技能「貓眼逼人」多給的那顆蛋，會複製原子代的物種、性別、兩份技能清單與被動。潛力值的處理如下：

- **非突變蛋**：三項先各抽隨機值，再以同一組 `[3,2,1]` 權重決定**保留原子代**哪幾項。保留組合如下：
  - K=0：保留 HP、攻擊、防禦其中 1 項；
  - K=1：保留 {攻擊, 防禦}、{HP, 防禦} 或 {HP, 攻擊}；
  - K=2：三項全保留。

  注意：K=1 的組合和兩親配種的組合不同。
- **突變蛋**：三項重抽 90～100，並重抽突變被動。

v1.0.4 修正了「笑魘貓增加的突變帕魯蛋沒有反映突變能力值」的錯誤〔官〕。

## 3. 其他素質是否遺傳

PalCalc 的孵化路徑分析指出：存檔指派函式只把物種 ID、性別、潛力值（HP／近戰／射擊／防禦）、`EquipWaza`、`MasteredWaza` 與被動清單交給新個體；安裝存檔後的初始化不會改寫這些欄位（B（反組譯））。本機在執行檔中找到的個體存檔欄位如下（B（反射名稱））：`Level`、`Exp`、`Rank`、`RankUpExp`、`Rank_HP`／`Rank_Attack`／`Rank_Defence`／`Rank_CraftSpeed`、`FriendshipPoint`、`Awakening`、`WorkSuitabilityBonusRank`、`NickName`、`SkinName`、`IsRarePal`、`IsFavoritePal`、`Gender`、`PassiveSkillList`、`EquipWaza`、`MasteredWaza`、`Talent_*`。以下逐項列出。

| 素質 | 會不會遺傳 | 子代的值 | 證據 |
| :-- | :-- | :-- | :-- |
| 主動技能 | 會（第 1 節） | 已裝備池抽 1 招；特製蛋糕全部寫入已學會 | A〔官〕＋B（反組譯）＋C |
| 被動技能 | 會（見 R1） | — | 見 R1 |
| 潛力值 | 會（第 2 節） | — | A（權重）＋B（反組譯） |
| 性別 | 不會 | 依子代物種的 `MaleProbability`（見 R2） | B（反組譯）＋C |
| 幸運帕魯身分（發光、體型、`IsRarePal`） | 不會 | 子代不是幸運帕魯 | C（Steam、GameWith、Game8）＋B（反組譯：子代存檔不含此欄位） |
| 「稀有」被動（`Rare`） | 會，照一般被動規則 | 與其他被動同樣抽選；不在隨機新增池內 | C＋R1 |
| 頭目帕魯 | 不會（另外擲骰） | 一般配種 5%（`Combi_BossPalRate = 0.05`，A）；突然變異一律變頭目形態。連理龍與海誓龍的夥伴技能可把撿到的蛋轉成頭目帕魯蛋，並保留原子代的全部內容（B（反組譯）） | A＋B（反組譯）＋C（wiki.gg：親代是否為頭目不影響）；細節見 R3 |
| 等級 | 不會 | 孵出等級由 `BuildObj_HatchedPalCharacterLevel` 決定（C++ 預設），社群認為是 Lv 1 | B（反射名稱）＋C |
| 階級（濃縮星數，`Rank`） | 不會 | 一般子代為初始階級（0 星）；突變子代為 `Combi_MutationInitialRank = 3`（2 星） | B（反組譯）＋C（PalDB、wiki.gg：突變為 2 星） |
| 帕魯之魂強化（`Rank_HP` 等 4 項） | 不會 | 0 | B（反組譯：不在複製欄位內）＋D |
| 信賴度（`FriendshipPoint`） | 不會 | 從 0 開始（`FriendshipPoint_Min = 0`，A） | B（反組譯）＋D |
| 覺醒（`Awakening`） | 不會 | 未覺醒 | B（反組譯）＋D |
| 工作適應性 | 物種基礎值不屬遺傳素質；應用技術書加的等級（`WorkSuitabilityBonusRank`）不會遺傳 | 物種基礎值 | B（反組譯）＋D。PalDB 稱突變子代工作適應性 +2（D），推測來自 2 星階級，未驗證 |
| 自訂名稱（`NickName`） | 不會 | 空白（顯示物種名稱） | B（反組譯）＋D |
| 外觀（`SkinName`） | 未知 | — | 未解（Q8） |

**幸運帕魯的其他參數**（A，供親代端參考）：

- 出現率：`RarePal_AppearanceProbability = 0.1`。PalCalc 指出程式把這個值當百分比使用，即 0.1%（B（反組譯））。
- 階級與覺醒（`RarePalSettings`）：
  - Lv 1–25：`Rank 2`，覺醒機率 0%；
  - Lv 26–50：`Rank 2`，覺醒機率 5%；
  - Lv 51 以上：`Rank 4`，覺醒機率 10%。

  v1.0 公告寫「幸運帕魯捕獲時起始階級更高」〔官〕。
- 經驗值：捕獲與擊倒經驗各 ×20（`RarePalCaptureBonusExpRate`、`RarePalDefeatBonusExpRate`）。
- 掉落：隨機 1 本應用技術書（`RarePalBonusDropItems`）。

## 4. 指定爭議的結論

### 4.1 主動技能的遺傳池來源與能否卸到 0 招

| 說法 | 來源 | 版本與日期 | 判定 |
| :-- | :-- | :-- | :-- |
| 只看已裝備的 3 格 | Pocketpair v1.0 正式版更新紀錄；PalCalc 反組譯（`EquipWaza` 讀取函式 `0x142f7aca0`）；Game8；palworld-lab；redfreshet；allthings.how | v1.0（2026-07-10）～v1.0.5 | **採信**（A〔官〕＋B＋C） |
| 已學會的全部技能都可能遺傳，親代要留在 Lv 1 | wiki.gg Breeding 頁「Passing Down Active Skills」（2026-02-03 寫入）；Steam 討論（2024-07-30）；巴哈較早文章 | 搶先體驗版 | **已過時**。palworld-lab 明確寫出 v1.0 從「已學會」改為「裝備格」 |
| 遺傳機率 50%（一般配種只有一半機會遺傳 1 招） | wiki.gg（同上段落） | 搶先體驗版 | 與 v1.0 反組譯不符：池非空時**必定**遺傳 1 招（B）。是否為搶先體驗版的舊規則，無法查證 |

**能否卸到 0 招**：不確定。

- 正面證據：有官方「卸下技能」操作與「無技能」空格字串（A）；新孵化個體常只有 1～2 格（B（反組譯））。
- 反面或缺口：沒有找到任何三語來源描述卸下最後一招的結果。

對配種計算的影響：即使不能卸到 0 招，只要能卸到 1 格，或讓另一方裝備專屬技能，就能把池縮到只剩目標技能（第 1.2 節），所以結論不受影響。

### 4.2 潛力值機率模型

| 說法 | 來源 | 版本 | 內容 | 判定 |
| :-- | :-- | :-- | :-- | :-- |
| 模式權重 `[3,2,1]`，每項來源 50／50，HP 2/3、攻擊與防禦 5/9 | PalCalc 反組譯（`0x142e909b0`）；本專案既有報告 6.3 節 | v1.0.5 | 三項相關（共用一次模式擲骰） | **採信**（A：權重；B（反組譯）：結構） |
| 每項獨立：30% 父、30% 母、40% 隨機 | wiki.gg（引用 Austin John Gaming 的 100 筆抽樣並修正計算）；redfreshet（v1.0.2，標為「解析」） | 抽樣來自搶先體驗版 | 三項全繼承 21.6% | **不採信為機制**。三項平均值與 B 模型（29.6／29.6／40.7）接近，可視為同一機制的平均觀測；但它假設三項獨立，算組合機率會低估 |
| 子代潛力值趨向雙親平均 | 日文社群摘要 | — | — | 不符，沒有平均運算（B） |

「繼承項目取自哪個親代」：每項各自 50／50（PalCalc 列出的 15 位元分箱恰為 16,384 比 16,384），和其他兩項的來源以及模式擲骰都獨立。所以「一隻親代 100/100/100 搭一隻 0/0/0」時，子代各項有 100 的機率是：

- HP：1/3（2/3 × 1/2）；
- 攻擊、防禦：各 5/18（5/9 × 1/2）。

（以上不計隨機值剛好等於 100 的情況。）

## 5. 逐項表格

表格由 `data/palworld/active-skills.json`、`pals.json`、`l10n/zh-Hant.json` 與本機重讀的 `DT_WazaDataTable`、`DT_WazaMasterTamago` 自動產生（A）。欄位說明：

- 「可隨機遺傳」＝`IgnoreRandomInherit=false`。
- 「升級習得物種數」＝在 299 個可收錄物種中，靠升級學到此技能的物種數。
- 「突變額外技能候選」＝`Strength=Strong` 且可遺傳、未停用。
- 「幸運帕魯技能池」＝`DT_WazaMasterTamago` 中含此技能的 `BOSS_` 物種數。
- 「無果實遺傳技」的意義：對**不會靠升級學到它的物種**而言，配種是唯一取得方式（毒霧另有幸運帕魯技能池的例外）。

### 表 A：可遺傳技能與果實限定技能（104 招）

| 內部 ID | 官方繁中名稱 | 屬性 | 威力 | 可隨機遺傳 | 技能果實 | 分類 | 升級習得物種數 | 以 Lv 1 技能習得物種數 | 突變額外技能候選 | 幸運帕魯技能池（物種數） |
| :-- | :-- | :-- | --: | :-: | :-: | :-- | --: | --: | :-: | --: |
| `DarkBall` | 暗黑球 | 暗屬性 | 50 | 是 | 否 | 無果實遺傳技 | 28 | 11 | 否 | 0 |
| `PoisonFog` | 毒霧 | 暗屬性 | 0 | 是 | 否 | 無果實遺傳技 | 7 | 6 | 否 | 2 |
| `CommetRain` | 隕星雨 | 龍屬性 | 700 | 是 | 否 | 無果實遺傳技 | 7 | 0 | 是 | 0 |
| `ThreeCommet` | 三重隕星 | 龍屬性 | 450 | 是 | 否 | 無果實遺傳技 | 2 | 0 | 是 | 0 |
| `Railbolt` | 並聯雷光 | 雷屬性 | 600 | 是 | 否 | 無果實遺傳技 | 12 | 0 | 是 | 0 |
| `ShokeiLaser` | 處刑雷射 | 雷屬性 | 600 | 是 | 否 | 無果實遺傳技 | 2 | 0 | 是 | 0 |
| `DoubleIcicleThrow` | 極寒雙星 | 冰屬性 | 700 | 是 | 否 | 無果實遺傳技 | 3 | 0 | 否 | 0 |
| `RaidCutter` | 連環風刃 | 草屬性 | 400 | 是 | 否 | 無果實遺傳技 | 1 | 0 | 是 | 0 |
| `WindEdge` | 烈風切 | 草屬性 | 200 | 是 | 否 | 無果實遺傳技 | 6 | 0 | 是 | 0 |
| `RadiantBarrage` | 輝耀彈 | 無屬性 | 700 | 是 | 否 | 無果實遺傳技 | 3 | 0 | 否 | 0 |
| `SelfExplosion` | 超自爆 | 無屬性 | 1200 | 是 | 否 | 無果實遺傳技 | 1 | 0 | 否 | 0 |
| `Psychokinesis` | 念動引力 | 暗屬性 | 700 | 否 | 是 | 果實限定（不可遺傳） | 0 | 0 | 否 | 0 |
| `Apocalypse` | 啟示錄 | 暗屬性 | 400 | 是 | 是 | 一般可遺傳（有果實） | 13 | 0 | 是 | 132 |
| `BubbleShower` | 毒雨 | 暗屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 9 | 0 | 否 | 0 |
| `DarkArrow` | 黑暗箭 | 暗屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 17 | 0 | 否 | 0 |
| `DarkCanon` | 黑暗彈 | 暗屬性 | 70 | 是 | 是 | 一般可遺傳（有果實） | 20 | 6 | 否 | 0 |
| `DarkLaser` | 暗黑雷射 | 暗屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 47 | 0 | 是 | 195 |
| `DarkLegion` | 黑暗之擁 | 暗屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 63 | 0 | 是 | 0 |
| `DarkPulse` | 黑暗霰射 | 暗屬性 | 60 | 是 | 是 | 一般可遺傳（有果實） | 14 | 3 | 否 | 0 |
| `DarkWave` | 暗影波動 | 暗屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 35 | 2 | 否 | 0 |
| `GhostFlame` | 鬼火 | 暗屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 41 | 0 | 否 | 67 |
| `GravityShot` | 暗能彈 | 暗屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 3 | 2 | 否 | 0 |
| `PoisonShot` | 劇毒射擊 | 暗屬性 | 30 | 是 | 是 | 一般可遺傳（有果實） | 26 | 10 | 否 | 0 |
| `ShadowBall` | 惡夢球 | 暗屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 47 | 0 | 是 | 186 |
| `BeamSlicer` | 切割龍息 | 龍屬性 | 350 | 是 | 是 | 一般可遺傳（有果實） | 4 | 0 | 是 | 133 |
| `BlastCanon` | 綻裂龍息 | 龍屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 4 | 0 | 否 | 0 |
| `ChargeCanon` | 龍息炮 | 龍屬性 | 400 | 是 | 是 | 一般可遺傳（有果實） | 4 | 0 | 否 | 111 |
| `Commet` | 隕星 | 龍屬性 | 180 | 是 | 是 | 一般可遺傳（有果實） | 8 | 0 | 否 | 132 |
| `DragonBreath` | 龍息 | 龍屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 19 | 0 | 否 | 265 |
| `DragonCanon` | 龍息彈 | 龍屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 18 | 8 | 否 | 199 |
| `DragonMeteor` | 龍彗星 | 龍屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 21 | 0 | 是 | 199 |
| `DragonWave` | 龍之波動 | 龍屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 16 | 3 | 否 | 0 |
| `MudShot` | 泥漿投擲 | 地屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 57 | 32 | 否 | 0 |
| `RockBeat` | 震岩 | 地屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 39 | 0 | 否 | 111 |
| `RockLance` | 岩石銳矛 | 地屬性 | 400 | 是 | 是 | 一般可遺傳（有果實） | 31 | 0 | 是 | 0 |
| `SandTornado` | 沙塵旋風 | 地屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 30 | 0 | 否 | 91 |
| `SandTwister` | 沙塵暴 | 地屬性 | 500 | 是 | 是 | 一般可遺傳（有果實） | 15 | 0 | 否 | 133 |
| `StoneShotgun` | 碎石霰彈 | 地屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 41 | 3 | 否 | 0 |
| `ThrowRock` | 投石 | 地屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 30 | 2 | 否 | 0 |
| `Tremor` | 岩爆 | 地屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 24 | 0 | 是 | 130 |
| `ElecWave` | 衝擊波 | 雷屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 23 | 5 | 否 | 0 |
| `LightningStrike` | 閃電衝擊 | 雷屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 12 | 0 | 是 | 0 |
| `LineThunder` | 雷擊 | 雷屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 17 | 0 | 否 | 0 |
| `LockonLaser` | 鎖定雷射 | 雷屬性 | 140 | 是 | 是 | 一般可遺傳（有果實） | 1 | 0 | 否 | 279 |
| `RangeThunder` | 雷動八方 | 雷屬性 | 500 | 是 | 是 | 一般可遺傳（有果實） | 5 | 0 | 是 | 0 |
| `SpreadPulse` | 電火花 | 雷屬性 | 50 | 是 | 是 | 一般可遺傳（有果實） | 12 | 8 | 否 | 204 |
| `ThreeThunder` | 三重雷擊 | 雷屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 14 | 0 | 否 | 207 |
| `ThunderBall` | 閃電球 | 雷屬性 | 100 | 是 | 是 | 一般可遺傳（有果實） | 7 | 0 | 否 | 0 |
| `ThunderFunnel` | 等離子浮游砲 | 雷屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 4 | 0 | 否 | 0 |
| `ThunderRain` | 廣域雷擊 | 雷屬性 | 400 | 是 | 是 | 一般可遺傳（有果實） | 5 | 0 | 是 | 134 |
| `ThunderSpear` | 雷矛 | 雷屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 4 | 4 | 否 | 0 |
| `ThunderStorm` | 雷霆颶風 | 雷屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 19 | 0 | 是 | 135 |
| `Thunderbolt` | 閃電伏特 | 雷屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 17 | 0 | 是 | 203 |
| `TriSpark` | 三相火花 | 雷屬性 | 250 | 是 | 是 | 一般可遺傳（有果實） | 10 | 0 | 否 | 134 |
| `Eruption` | 熔岩爆發 | 火屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 11 | 0 | 是 | 134 |
| `FireBall` | 烈焰球 | 火屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 41 | 0 | 是 | 0 |
| `FireBlast` | 烈焰射擊 | 火屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 35 | 29 | 否 | 0 |
| `FireSeed` | 烈焰濺射 | 火屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 32 | 5 | 否 | 0 |
| `FlameFunnel` | 流火 | 火屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 11 | 0 | 否 | 134 |
| `FlameWall` | 爆烈火牆 | 火屬性 | 250 | 是 | 是 | 一般可遺傳（有果實） | 15 | 0 | 否 | 131 |
| `Flamethrower` | 烈焰放射 | 火屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 25 | 0 | 否 | 269 |
| `FlareArrow` | 烈焰箭 | 火屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 27 | 1 | 否 | 0 |
| `FlareTornado` | 烈焰風暴 | 火屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 16 | 0 | 否 | 0 |
| `Inferno` | 地獄火 | 火屬性 | 500 | 是 | 是 | 一般可遺傳（有果實） | 23 | 0 | 是 | 203 |
| `BlizzardLance` | 冰刺 | 冰屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 35 | 1 | 否 | 272 |
| `DiamondFall` | 晶鑽之雨 | 冰屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 36 | 0 | 是 | 136 |
| `FrostBreath` | 凜冬之息 | 冰屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 33 | 0 | 否 | 0 |
| `IceAge` | 冰極凍域 | 冰屬性 | 700 | 是 | 是 | 一般可遺傳（有果實） | 7 | 0 | 否 | 0 |
| `IceBlade` | 冰刃 | 冰屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 34 | 0 | 否 | 0 |
| `IceMissile` | 冰雪飛彈 | 冰屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 34 | 20 | 否 | 0 |
| `IceWall` | 寒冰之壁 | 冰屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 9 | 0 | 否 | 89 |
| `IcicleLine` | 冰鋒之路 | 冰屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 12 | 0 | 否 | 0 |
| `IciclePierce` | 冰霜連彈 | 冰屬性 | 250 | 是 | 是 | 一般可遺傳（有果實） | 7 | 0 | 否 | 0 |
| `IcicleThrow` | 鑽石星辰 | 冰屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 39 | 0 | 是 | 0 |
| `CrossWind` | 十字風切 | 草屬性 | 500 | 是 | 是 | 一般可遺傳（有果實） | 13 | 0 | 否 | 89 |
| `GrassTornado` | 綠野颶風 | 草屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 32 | 0 | 否 | 0 |
| `ReflectiveShuriken` | 連鎖葉刃 | 草屬性 | 400 | 是 | 是 | 一般可遺傳（有果實） | 8 | 0 | 否 | 89 |
| `RootAttack` | 纏繞地刺 | 草屬性 | 250 | 是 | 是 | 一般可遺傳（有果實） | 19 | 0 | 否 | 0 |
| `RootLance` | 纏根牢獄 | 草屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 13 | 0 | 否 | 131 |
| `SeedMachinegun` | 種子機關槍 | 草屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 29 | 3 | 否 | 0 |
| `SeedMine` | 種子地雷 | 草屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 27 | 0 | 否 | 0 |
| `SolarBeam` | 太陽光束 | 草屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 35 | 0 | 是 | 198 |
| `SpecialCutter` | 三重風刃 | 草屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 3 | 0 | 否 | 67 |
| `WindBurst` | 翠耀罡風 | 草屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 47 | 0 | 否 | 65 |
| `WindCutter` | 風刃 | 草屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 38 | 20 | 否 | 0 |
| `AirBlade` | 真空刃 | 無屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 20 | 1 | 否 | 131 |
| `AirCanon` | 空氣彈 | 無屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 47 | 34 | 否 | 0 |
| `HolyBlast` | 光擊陣 | 無屬性 | 700 | 是 | 是 | 一般可遺傳（有果實） | 43 | 0 | 是 | 132 |
| `HyperBeam` | 帕魯光束 | 無屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 32 | 0 | 是 | 200 |
| `PowerBall` | 元氣彈 | 無屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 44 | 0 | 否 | 266 |
| `PowerShot` | 能量射擊 | 無屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 58 | 19 | 否 | 0 |
| `SelfDestruct` | 自爆 | 無屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 4 | 1 | 是 | 0 |
| `AcidRain` | 酸雨 | 水屬性 | 120 | 是 | 是 | 一般可遺傳（有果實） | 15 | 0 | 否 | 0 |
| `AquaJet` | 水流射擊 | 水屬性 | 40 | 是 | 是 | 一般可遺傳（有果實） | 19 | 14 | 否 | 0 |
| `BubbleShot` | 泡泡射擊 | 水屬性 | 80 | 是 | 是 | 一般可遺傳（有果實） | 32 | 2 | 否 | 0 |
| `DiversionLaser` | 分流水砲 | 水屬性 | 250 | 是 | 是 | 一般可遺傳（有果實） | 14 | 0 | 否 | 89 |
| `HydroPump` | 高壓水炮 | 水屬性 | 450 | 是 | 是 | 一般可遺傳（有果實） | 25 | 0 | 是 | 137 |
| `HydroSlicer` | 水刀切割 | 水屬性 | 350 | 是 | 是 | 一般可遺傳（有果實） | 12 | 0 | 否 | 89 |
| `LineGeyser` | 瀑流擊 | 水屬性 | 160 | 是 | 是 | 一般可遺傳（有果實） | 12 | 0 | 是 | 136 |
| `RipTide` | 漩渦新星 | 水屬性 | 500 | 是 | 是 | 一般可遺傳（有果實） | 10 | 0 | 否 | 89 |
| `SeaGush` | 潮湧迸發 | 水屬性 | 600 | 是 | 是 | 一般可遺傳（有果實） | 36 | 0 | 否 | 0 |
| `WallSplash` | 間隙潮 | 水屬性 | 300 | 是 | 是 | 一般可遺傳（有果實） | 7 | 0 | 否 | 134 |
| `WaterBall` | 爆裂水球 | 水屬性 | 200 | 是 | 是 | 一般可遺傳（有果實） | 23 | 0 | 否 | 271 |
| `WaterGun` | 水槍 | 水屬性 | 50 | 是 | 是 | 一般可遺傳（有果實） | 29 | 15 | 否 | 0 |

### 表 B：專屬技能（216 招，皆不可遺傳、無技能果實）

<details>
<summary>展開 216 招專屬技能</summary>

| 內部 ID | 官方繁中名稱 | 屬性 | 威力 | 升級習得物種 |
| :-- | :-- | :-- | --: | :-- |
| `CreepingBubble` | 泡沫聚湧 | 水屬性 | 200 | 奧滄鯨 |
| `SelfDestruct_Bee` | 蜂！蜂！蜂！ | 草屬性 | 300 | 騎士蜂 |
| `StarMine` | 詭雷繁星 | 無屬性 | 400 | 空渦龍、黑月女王、綴夜星、輝月伊 |
| `Unique_Alpaca_Tackle` | 絨毛衝撞 | 無屬性 | 50 | 美露帕 |
| `Unique_AmaterasuWolf_Bite` | 狂炎之牙 | 火屬性 | 50 | 蒼焰狼 |
| `Unique_AmaterasuWolf_BiteV2` | 狂炎雙牙 | 火屬性 | 40 | 蒼焰狼 |
| `Unique_AmaterasuWolf_Dark_Bite` | 暗影之牙 | 暗屬性 | 50 | 幽焰狼 |
| `Unique_AmaterasuWolf_Dark_BiteV2` | 暗影雙牙 | 暗屬性 | 40 | 幽焰狼 |
| `Unique_AmaterasuWolf_Dark_DarkCharge` | 火陰山雷 | 暗屬性 | 250 | 幽焰狼 |
| `Unique_AmaterasuWolf_FireCharge` | 風林火山 | 火屬性 | 200 | 蒼焰狼 |
| `Unique_Anubis_GroundPunch` | 粉碎大地 | 地屬性 | 500 | 阿努比斯 |
| `Unique_Anubis_LowRoundKick` | 迴旋踢擊 | 地屬性 | 300 | 阿努比斯 |
| `Unique_Anubis_Tackle` | 巨力衝鋒 | 地屬性 | 400 | 阿努比斯 |
| `Unique_Baphomet_Dark_DarkKite` | 惡夢爪 | 暗屬性 | 400 | 闇魔羊 |
| `Unique_Baphomet_SwallowKite` | 獄火爪 | 火屬性 | 200 | 炎魔羊、闇魔羊 |
| `Unique_BirdDragon_FireBreath` | 熾焰掠空 | 火屬性 | 200 | 烽歌龍 |
| `Unique_BirdDragon_Ice_IceBreath` | 寒霜掠空 | 冰屬性 | 200 | 霜歌龍 |
| `Unique_BlackCentaur_TwoSpearRushes` | 雙槍一閃 | 暗屬性 | 700 | 混沌騎士 |
| `Unique_BlackGriffon_TackleLaser` | 神聖災禍 | 暗屬性 | 400 | 異構格里芬 |
| `Unique_BlackGriffon_TackleLaser2` | 神聖災禍Ⅱ | 暗屬性 | 600 | 異構格里芬 |
| `Unique_BlackMetalDragon_FirePunch` | 魔龍焚炎 | 龍屬性 | 450 | 魔淵龍 |
| `Unique_BlackPuppy_Bite` | 暗影之牙 | 暗屬性 | 50 | 墨丸、冬丸 |
| `Unique_BlackPuppy_BiteV2` | 暗影雙牙 | 暗屬性 | 40 | 墨丸、冬丸 |
| `Unique_BluePlatypus_Toboggan` | 乘風破浪 | 水屬性 | 100 | （無可遊玩物種自然習得） |
| `Unique_BluePlatypus_Toboggan_Fire` | 熱浪滾滾 | 火屬性 | 115 | （無可遊玩物種自然習得） |
| `Unique_BlueSkyDragon_DrainStorm` | 天變之渦 | 水屬性 | 700 | 霄龍 |
| `Unique_BlueSkyDragon_SweepBreath` | 蒼龍炎 | 龍屬性 | 600 | 霄龍 |
| `Unique_BlueSkyDragon_Tossin` | 水龍突進 | 水屬性 | 500 | 霄龍 |
| `Unique_BlueThunderHorse_FlashDash` | 風馳電掣 | 雷屬性 | 600 | 馭雷馬 |
| `Unique_BlueThunderHorse_Tossin` | 閃雷衝鋒 | 雷屬性 | 500 | 馭雷馬 |
| `Unique_Boar_Tackle` | 豬突猛進 | 地屬性 | 60 | 草莽豬 |
| `Unique_CaptainPenguin_Black_BodySlide_Electric` | 王者閃擊 | 雷屬性 | 400 | 閃丸王 |
| `Unique_CaptainPenguin_BodySlide` | 王者滑擊 | 冰屬性 | 140 | 企丸王 |
| `Unique_ChickenPal_ChickenPeck` | 皮皮衝雞 | 無屬性 | 30 | 皮皮雞 |
| `Unique_ClownRabbit_TrickShow` | 好戲上演 | 火屬性 | 700 | 拉比耶爾 |
| `Unique_CubeTurtle_CubePress` | 巨石壓頂 | 地屬性 | 600 | 重岩龜 |
| `Unique_CubeTurtle_Neutral_HolyPress` | 聖石壓頂 | 無屬性 | 700 | 淨岩龜 |
| `Unique_CuteMole_DiggingAttack` | 掘地潛行 | 地屬性 | 60 | 遁地鼠 |
| `Unique_DarkAlien_JumpScractch` | 惡之爪 | 暗屬性 | 350 | 傑諾貝達 |
| `Unique_DarkCrow_TelePoke` | 幻影突襲 | 暗屬性 | 70 | 黑鴉隱士 |
| `Unique_DarkMechaDragon_BeamSlash` | 光連斬 | 龍屬性 | 450 | 傑諾多蘭 |
| `Unique_DarkMechaDragon_ConvergentBeam` | 星幽炮 | 暗屬性 | 500 | 傑諾多蘭 |
| `Unique_DarkMechaDragon_FunnelLaser` | 歐米伽雷射 | 龍屬性 | 700 | 傑諾多蘭 |
| `Unique_DarkMechaDragon_SetFunnel` | 喚星 | 龍屬性 | 400 | 傑諾多蘭 |
| `Unique_DarkMechaDragon_WarpComet` | 蒼穹落星 | 龍屬性 | 600 | 傑諾多蘭 |
| `Unique_DarkScorpion_Pierce` | 跳躍重刺 | 地屬性 | 350 | 冥鎧蠍、金鎧蠍 |
| `Unique_Deer_Ground_DirtyHorn` | 泥角頂擊 | 地屬性 | 120 | 祇岳鹿 |
| `Unique_Deer_PushupHorn` | 尖角頂擊 | 無屬性 | 90 | 紫霞鹿、祇岳鹿 |
| `Unique_DomeArmorDragon_ExplosiveMissile` | 轟天之翼 | 地屬性 | 700 | 磐甲龍 |
| `Unique_DrillGame_ShellAttack` | 甲殼迴旋 | 地屬性 | 120 | 碎岩龜 |
| `Unique_Eagle_GlidingNail` | 滑空爪 | 無屬性 | 80 | 天擒鳥 |
| `Unique_ElecPanda_ElecScratch` | 霹靂連爪 | 雷屬性 | 150 | 暴電熊 |
| `Unique_ElecPanda_GatlingAttack` | 雷擊的重型戰車 | 雷屬性 | 550 | 暴電熊 |
| `Unique_ElecPomeranian_Bite` | 狂雷之牙 | 雷屬性 | 50 | 電汪汪 |
| `Unique_ElecPomeranian_BiteV2` | 狂雷雙牙 | 雷屬性 | 40 | 電汪汪 |
| `Unique_ElecSnail_ShellCharge` | 渦殼充電 | 雷屬性 | 500 | 電渦蝸、金渦蝸 |
| `Unique_FairyDragon_FairyTornado` | 神秘颶風 | 龍屬性 | 150 | 精靈龍、水靈龍 |
| `Unique_FeatherOstrich_Tossin` | 地之衝鋒 | 地屬性 | 250 | 戰冠雀 |
| `Unique_FengyunDeeper_CloudTempest` | 陰雲之嵐 | 無屬性 | 120 | 雲海鹿 |
| `Unique_FengyunDeeper_Electric_ThunderTempest` | 雷雲之嵐 | 雷屬性 | 300 | 雷隱鹿 |
| `Unique_FireKirin_Dark_DarkTossin` | 暗焰衝撞 | 暗屬性 | 300 | 邪麒麟 |
| `Unique_FireKirin_Tackle` | 烈焰衝撞 | 火屬性 | 300 | 火麒麟 |
| `Unique_FlameBuffalo_FlameHorn` | 熾熱角擊 | 火屬性 | 80 | 熾焰牛 |
| `Unique_FlowerDinosaur_Electric_ThunderWhip` | 雷龍擺尾 | 雷屬性 | 300 | 雷冠龍 |
| `Unique_FlowerDinosaur_Whip` | 花龍擺尾 | 草屬性 | 80 | 花冠龍、雷冠龍 |
| `Unique_FlowerPrince_PoisonGasDance` | 毒霧之舞 | 暗屬性 | 800 | 夜蔓爵 |
| `Unique_FlowerPrince_PoisonGasTackle` | 毒霧花滑 | 暗屬性 | 700 | 夜蔓爵 |
| `Unique_Garm_Bite` | 狂野獠牙 | 無屬性 | 50 | 獵狼 |
| `Unique_Garm_BiteV2` | 狂野雙牙 | 無屬性 | 40 | 獵狼 |
| `Unique_GhostAnglerfish_Fire_SweepBait_Fire` | 熾燈橫掃 | 火屬性 | 450 | 炙燈魚 |
| `Unique_GhostAnglerfish_SweepBait` | 提燈橫掃 | 水屬性 | 450 | 冥燈魚 |
| `Unique_GhostBeast_Tossin` | 心靈衝刺 | 暗屬性 | 300 | 噬魂獸 |
| `Unique_GhostDragon_PhosphorousBeam` | 火花射線 | 龍屬性 | 700 | 靈曦龍、獄熙龍 |
| `Unique_GhostDragon_TailSlash` | 曳尾斬 | 龍屬性 | 550 | 靈曦龍、獄熙龍 |
| `Unique_GoldenHorse_Bite` | 碎岩之牙 | 地屬性 | 50 | 金馳獸 |
| `Unique_GoldenHorse_BiteV2` | 碎岩雙牙 | 地屬性 | 40 | 金馳獸 |
| `Unique_GoldenHorse_StoneDash` | 碎岩衝鋒 | 地屬性 | 500 | 金馳獸 |
| `Unique_Gorilla_GroundPunch` | 猩猩連打 | 無屬性 | 120 | 鐵拳猿、石掌猿 |
| `Unique_Gorilla_Ground_EarthPunch` | 猩猩撼地擊 | 地屬性 | 300 | 石掌猿 |
| `Unique_GrassGolem_ArmCannon` | 根鬚大砲 | 草屬性 | 700 | 雙心岩傀 |
| `Unique_GrassGolem_Dark_DarkArmCannon` | 枯鬚大砲 | 暗屬性 | 700 | 咒心岩傀 |
| `Unique_GrassGolem_RocketPunch` | 火箭飛拳 | 地屬性 | 600 | 雙心岩傀、咒心岩傀 |
| `Unique_GrassMinotaur_BullRush` | 狂牛奔襲 | 草屬性 | 650 | 密林陶洛斯 |
| `Unique_GrassMinotaur_BullRush_Lower` | 蠻牛奔襲 | 草屬性 | 250 | 密林陶洛斯 |
| `Unique_GrassMinotaur_Ice_BullRush` | 狂牛冰襲 | 冰屬性 | 650 | 冰峰陶洛斯 |
| `Unique_GrassMinotaur_Ice_BullRush_Lower` | 蠻牛冰襲 | 冰屬性 | 250 | 冰峰陶洛斯 |
| `Unique_GrassPanda_Electric_ElectricPunch` | 爆裂拳擊 | 雷屬性 | 180 | 雷胖達 |
| `Unique_GrassPanda_MusclePunch` | 筋肉重拳 | 草屬性 | 120 | 葉胖達 |
| `Unique_GrassRabbitMan_GrassRoundKick` | 迴旋猛踢 | 草屬性 | 250 | 踏春兔 |
| `Unique_Grassmammoth_Earthquake` | 地震 | 地屬性 | 300 | 森猛獁、雪猛獁 |
| `Unique_GrimGirl_BrutalMachete` | 怨念連擊 | 暗屬性 | 500 | 幽戀娜 |
| `Unique_GuardianDog_Bite` | 狂野之牙 | 無屬性 | 50 | 八雲犬 |
| `Unique_GuardianDog_BiteV2` | 狂野雙牙 | 無屬性 | 40 | 八雲犬 |
| `Unique_HawkBird_Storm` | 龍捲風 | 無屬性 | 80 | 疾風隼 |
| `Unique_HerculesBeetle_BeetleTackle` | 終極角擊 | 地屬性 | 250 | 鎧格力斯、格魯力斯 |
| `Unique_Horus_FlareBird` | 鳳凰翔波 | 火屬性 | 320 | 荷魯斯 |
| `Unique_Horus_PerfectStorm` | 炎凰烈波 | 火屬性 | 650 | 荷魯斯 |
| `Unique_Horus_Water_AquaStorm` | 鳳凰浪濤 | 水屬性 | 320 | 伊西斯 |
| `Unique_IceCrocodile_SpitAttack` | 妙玉連珠 | 冰屬性 | 180 | 肚肚鱷 |
| `Unique_IceDeer_IceHorn` | 霜角猛攻 | 冰屬性 | 120 | 嚴冬鹿 |
| `Unique_IceHorse_Dark_DarkBladeAttack` | 幽夜之翼 | 暗屬性 | 700 | 喚夜獸 |
| `Unique_IceHorse_IceBladeAttack` | 冰晶之翼 | 冰屬性 | 700 | 喚冬獸、喚夜獸 |
| `Unique_IceNarwhal_JumpingHorn` | 冰鯨躍 | 冰屬性 | 600 | 涼晶鯨、桃晶鯨 |
| `Unique_JetDragon_JumpBeam` | 光束彗星 | 龍屬性 | 700 | 空渦龍 |
| `Unique_KingAlpaca_BodyPress` | 泰山壓頂 | 無屬性 | 200 | 君王美露帕、冰帝美露帕 |
| `Unique_KingAlpaca_Ice_IcePress` | 冰山壓頂 | 冰屬性 | 400 | 冰帝美露帕 |
| `Unique_KingBahamut_AirCrash` | 龍隕震擊 | 龍屬性 | 700 | 歿殃 |
| `Unique_KingBahamut_ArmSmash` | 焚天爆炎 | 火屬性 | 600 | 焰煌、歿殃 |
| `Unique_KingWhale_AquaBlade` | 波濤萬仞 | 水屬性 | 300 | 奧滄鯨 |
| `Unique_KingWhale_AquaTornado` | 風暴召喚 | 水屬性 | 800 | 奧滄鯨 |
| `Unique_KingWhale_Breaching` | 巨鯨躍 | 水屬性 | 700 | 奧滄鯨 |
| `Unique_KingWhale_HomingBubble` | 泡沫之雨 | 水屬性 | 200 | 奧滄鯨 |
| `Unique_KingWhale_Maelstrom` | 漩渦風暴 | 水屬性 | 500 | 奧滄鯨 |
| `Unique_KingWhale_WaveTackle` | 潮湧襲浪 | 水屬性 | 400 | 奧滄鯨 |
| `Unique_Kirin_Ice_IceTackle` | 疾風冰擊 | 冰屬性 | 600 | 凌角馬 |
| `Unique_Kirin_LightningTackle` | 疾風雷擊 | 雷屬性 | 120 | 雷角馬 |
| `Unique_LanternButler_LanternFlame` | 提燈妖火 | 暗屬性 | 650 | 妖燄燈 |
| `Unique_LeafMomonga_SomerSault` | 葉返 | 草屬性 | 250 | 達鼠泥 |
| `Unique_LegendDeer_RadiantPurge_Otomo` | 神光盡滅 | 無屬性 | 250 | 默世鹿 |
| `Unique_LegendDeer_RadiantWingRush` | 流光翼彩 | 無屬性 | 700 | 默世鹿 |
| `Unique_LegendDeer_WarpPillarBurst` | 光之雨 | 無屬性 | 800 | 默世鹿 |
| `Unique_LilyQueen_LilyHealing` | 豐饒加護 | 草屬性 | 0 | 百合女王 |
| `Unique_LotusDragon_LotusBloom` | 怒放蓮華 | 草屬性 | 700 | 沁蓮龍 |
| `Unique_Manticore_InfernoStrike` | 火山獠牙 | 火屬性 | 400 | 獄焰王、獄閻王 |
| `Unique_MonochromeQueen_BalletJump` | 黑天鵝之舞 | 暗屬性 | 500 | 墨羅娜 |
| `Unique_MoonQueen_IceMoonBlade` | 青月閃 | 無屬性 | 700 | 輝月伊 |
| `Unique_MoonQueen_MoonBeam` | 皎月射線 | 無屬性 | 600 | 輝月伊 |
| `Unique_MoonQueen_MoonBlade` | 青月刃 | 無屬性 | 350 | 輝月伊 |
| `Unique_Mothman_GiantSpore` | 巨大孢子 | 草屬性 | 700 | 暮塵蛾 |
| `Unique_Mothman_SporeScatter` | 孢子爆發 | 草屬性 | 800 | 暮塵蛾 |
| `Unique_MummyPal_MummyAttack` | 突襲木乃伊 | 暗屬性 | 500 | 縛乃伊 |
| `Unique_MysteryMask_LifeSteal` | 竊魂 | 暗屬性 | 400 | 面懼 |
| `Unique_NaughtyCat_CatPress` | 喵咪撲擊 | 無屬性 | 120 | 笑魘貓 |
| `Unique_NightBlueHorse_DeathStep` | 致命舞步 | 暗屬性 | 550 | 夜冥駒 |
| `Unique_NightBlueHorse_Neutral_AirStep` | 皇家舞步 | 無屬性 | 800 | 日耀駒 |
| `Unique_NightBlueHorse_Neutral_Tossin` | 銀影疾馳 | 無屬性 | 700 | 日耀駒 |
| `Unique_NightBlueHorse_Tossin` | 幽影疾馳 | 暗屬性 | 450 | 夜冥駒 |
| `Unique_NightLady_FlameNightmare` | 烈焰華爾茲 | 暗屬性 | 450 | 貝菈露潔 |
| `Unique_NightLady_WarpBeam` | 噩夢綻放 | 暗屬性 | 600 | 貝菈露潔 |
| `Unique_NightLady_WarpBeam_Straight` | 噩夢射線 | 暗屬性 | 600 | 貝菈諾娃 |
| `Unique_OctopursGirl_InkJet` | 墨沫頭槌 | 水屬性 | 120 | 墨沫姬、夢沫姬 |
| `Unique_PandaGirl_RapidKick` | 連續迴旋踢 | 草屬性 | 250 | 莉芳 |
| `Unique_PinkCat_CatPunch` | 喵喵拳 | 無屬性 | 40 | 搗蛋貓 |
| `Unique_Plesiosaur_LongBreath` | 花粉吐息 | 草屬性 | 400 | 梁葉龍 |
| `Unique_PoseidonOrca_TorrentLaser` | 風暴潮 | 水屬性 | 700 | 海皇鯨 |
| `Unique_PurpleSpider_SpiderRaid` | 蜘蛛猛襲 | 暗屬性 | 250 | 桃蛛娘 |
| `Unique_QueenBee_SpinLance` | 迴旋杖擊 | 草屬性 | 160 | 女皇蜂 |
| `Unique_RedArmorBird_TriplePeck` | 燧火連擊 | 火屬性 | 200 | 燧火鳥 |
| `Unique_RedFlowerBird_JumpKick` | 落花踏 | 草屬性 | 550 | 大紅呱 |
| `Unique_RobinHood_BowSnipe` | 精準狙擊 | 草屬性 | 120 | 羽箭射手、山岳射手 |
| `Unique_RockBeast_Ice_IceHorn` | 冰角爆 | 冰屬性 | 600 | 寒峰獸 |
| `Unique_RockBeast_RockHorn` | 岩角爆 | 地屬性 | 600 | 磐峰獸 |
| `Unique_Ronin_Iai` | 居合斬 | 火屬性 | 160 | 浪刃武士、鬼刃武士 |
| `Unique_Ronin_Iai_PartnerSkill` | 居合斬 | 火屬性 | 160 | （無可遊玩物種自然習得） |
| `Unique_SaintCentaur_OneSpearRushes` | 閃槍衝鋒 | 無屬性 | 700 | 聖光騎士 |
| `Unique_SakuraSaurus_SideTackle` | 鐵山靠 | 草屬性 | 120 | 連理龍、海誓龍 |
| `Unique_SakuraSaurus_Water_SplashTackle` | 凌波鐵山靠 | 水屬性 | 250 | 海誓龍 |
| `Unique_SamuraiDog_Bite` | 碎岩之牙 | 地屬性 | 50 | 宗銘丸 |
| `Unique_SamuraiDog_BiteV2` | 碎岩雙牙 | 地屬性 | 40 | 宗銘丸 |
| `Unique_SamuraiDog_DashSlash` | 汪汪連斬 | 地屬性 | 90 | 宗銘丸 |
| `Unique_ScorpionMan_Erectric_UpperThunder` | 升雷拳 | 雷屬性 | 600 | 電針妖 |
| `Unique_ScorpionMan_Uppercut` | 升蟲拳 | 暗屬性 | 350 | 蠱刺妖 |
| `Unique_Sekhmet_RollingScratch` | 空翻爪襲 | 地屬性 | 400 | 塞赫麥特 |
| `Unique_Sekhmet_SomersaultScratch` | 空爪返 | 地屬性 | 300 | 塞赫麥特 |
| `Unique_SheepBall_Roll` | 滾滾毛球 | 無屬性 | 40 | 棉悠悠 |
| `Unique_SifuDog_Counter` | 氣合返 | 無屬性 | 450 | 汪宗師 |
| `Unique_SnakeGirl_SnakeShot` | 毒液漫射 | 暗屬性 | 600 | 梅杜娜 |
| `Unique_SnowTigerBeastman_SnowImpact` | 冰川碎擊 | 冰屬性 | 650 | 霜牙王 |
| `Unique_SnowTigerBeastman_TrampleSlash` | 烈凍爪 | 冰屬性 | 300 | 霜牙王 |
| `Unique_SoldierBee_NeedleLance` | 針刺長矛 | 草屬性 | 120 | 騎士蜂 |
| `Unique_StuffedShark_HiddenWeapon` | 狂瀾彈幕 | 水屬性 | 300 | 布偶鯊、粉粉布偶鯊 |
| `Unique_SumoDog_SumoStomp` | 四股踏 | 地屬性 | 550 | 力士獒 |
| `Unique_TentacleTurtle_HydroSpin` | 漩渦迴旋 | 水屬性 | 160 | 盔盔仔、金盔仔 |
| `Unique_ThunderBird_Ice_SnowStrom` | 冰錐俯衝 | 冰屬性 | 600 | 疾霜鳥 |
| `Unique_ThunderBird_ThunderStorm` | 閃電俯衝 | 雷屬性 | 180 | 迅雷鳥 |
| `Unique_ThunderDog_Bite` | 狂雷之牙 | 雷屬性 | 50 | 霹靂犬 |
| `Unique_ThunderDog_BiteV2` | 狂雷雙牙 | 雷屬性 | 40 | 霹靂犬 |
| `Unique_ThunderDog_Ice_Bite` | 寒冰之牙 | 冰屬性 | 50 | 凜光犬 |
| `Unique_ThunderDog_Ice_BiteV2` | 寒冰雙牙 | 冰屬性 | 40 | 凜光犬 |
| `Unique_ThunderDog_Ice_KoriShorai` | 召雪 | 冰屬性 | 300 | 凜光犬 |
| `Unique_ThunderDog_InazumaShorai` | 召雷 | 雷屬性 | 100 | 霹靂犬 |
| `Unique_ThunderDragonMan_NumerousSwordAttack` | 雷神之怒 | 雷屬性 | 600 | 波魯傑克斯 |
| `Unique_ThunderDragonMan_ThunderSwordAttack` | 雷神之槍 | 雷屬性 | 250 | 波魯傑克斯 |
| `Unique_TropicalOstrich_DashKick` | 衝鋒踢 | 草屬性 | 300 | 咕咕桑葩 |
| `Unique_Umihebi_Fire_FireWindingTackle` | 騰龍奔炎 | 火屬性 | 400 | 騰炎龍 |
| `Unique_Umihebi_WindingTackle` | 斷海覆潮 | 水屬性 | 400 | 覆海龍 |
| `Unique_VolcanicMonster_Ice_IceAttack` | 霜凍爆裂 | 冰屬性 | 400 | 寒霜獸 |
| `Unique_VolcanicMonster_MagmaAttack` | 火山爆發 | 火屬性 | 300 | 熔岩獸 |
| `Unique_VolcanoDragon_Ice_IceLaser` | 急凍吐息 | 冰屬性 | 700 | 川霜龍 |
| `Unique_VolcanoDragon_Ice_IcicleSpit` | 寒冰噴濺 | 冰屬性 | 600 | 川霜龍 |
| `Unique_VolcanoDragon_MagmaSpit` | 熔岩噴濺 | 火屬性 | 600 | 流焰龍 |
| `Unique_VolcanoDragon_VolcanicLaser` | 岩漿吐息 | 火屬性 | 700 | 流焰龍 |
| `Unique_WeaselDragon_FlyingTackle` | 火箭衝撞 | 龍屬性 | 80 | 疾旋鼬、桃旋鼬 |
| `Unique_Werewolf_Ice_SnowScratch` | 吹雪爪擊 | 冰屬性 | 160 | 霜鐮魔 |
| `Unique_Werewolf_Scratch` | 飛躍爪擊 | 暗屬性 | 80 | 月鐮魔 |
| `Unique_WhiteDeer_Dark_DarkPillar` | 混沌新星 | 暗屬性 | 700 | 織夜鹿 |
| `Unique_WhiteDeer_HolyPillar` | 神聖新星 | 無屬性 | 700 | 淨世鹿 |
| `Unique_WhiteShieldDragon_ShieldTackle` | 聖盾衝鋒 | 龍屬性 | 600 | 艾基魯迦 |
| `Unique_WhiteTiger_Ground_IronScratch` | 碎岩爪 | 地屬性 | 300 | 金棘獸 |
| `Unique_WhiteTiger_IceScratch` | 暴雪爪 | 冰屬性 | 300 | 冰棘獸 |
| `Unique_WingGolem_Fire_FlameCutter` | 迴旋炎鋸 | 火屬性 | 700 | 丹烽 |
| `Unique_WingGolem_RoundCutter` | 迴旋岩鋸 | 地屬性 | 450 | 泰鋒 |
| `Unique_YakushimaBoss001_Small_DemonEyeCharge` | 眼球突擊 | 暗屬性 | 60 | 惡魔眼 |
| `Unique_YakushimaMonster001_SlimePress_Dark` | 史萊姆重壓（暗） | 暗屬性 | 50 | 紫史萊姆 |
| `Unique_YakushimaMonster001_SlimePress_Fire` | 史萊姆重壓（火） | 火屬性 | 50 | 紅史萊姆 |
| `Unique_YakushimaMonster001_SlimePress_Leaf` | 史萊姆重壓（草） | 草屬性 | 50 | 綠史萊姆 |
| `Unique_YakushimaMonster001_SlimePress_Normal` | 史萊姆重壓（無） | 無屬性 | 50 | 夜明史萊姆 |
| `Unique_YakushimaMonster001_SlimePress_Rainbow` | 史萊姆重壓（彩虹） | 無屬性 | 100 | 彩虹史萊姆 |
| `Unique_YakushimaMonster001_SlimePress_Water` | 史萊姆重壓（水） | 水屬性 | 50 | 藍史萊姆 |
| `Unique_YakushimaMonster002_SwordCharge` | 劍舞衝鋒 | 無屬性 | 80 | 附魔劍 |
| `Unique_YakushimaMonster003_BatCharge` | 蝙蝠襲擊 | 無屬性 | 70 | 洞穴蝙蝠、夜明蝙蝠 |
| `Unique_Yakushima_EyeTossin` | 凝視突擊 | 暗屬性 | 300 | 克蘇魯之眼 |
| `Unique_Yakushima_MouthTossin` | 高速突擊 | 暗屬性 | 300 | （無可遊玩物種自然習得） |
| `Unique_Yakushima_SummonServant` | 召喚僕從 | 暗屬性 | 300 | 克蘇魯之眼 |
| `Unique_Yeti_Grass_GrassBall` | 滾草球 | 草屬性 | 400 | 綠苔絨怪 |
| `Unique_Yeti_SnowBall` | 滾雪球 | 冰屬性 | 400 | 白絨雪怪 |

</details>

### 表 C：突然變異額外技能的候選（依子代第一屬性）

| 子代第一屬性 | 候選數 | 候選技能（繁中名／內部 ID／威力） | 第一屬性為此之可遊玩物種數 |
| :-- | --: | :-- | --: |
| 無屬性 | 3 | 光擊陣（`HolyBlast`／700）、帕魯光束（`HyperBeam`／450）、自爆（`SelfDestruct`／300） | 36 |
| 火屬性 | 3 | 熔岩爆發（`Eruption`／450）、烈焰球（`FireBall`／600）、地獄火（`Inferno`／500） | 32 |
| 水屬性 | 2 | 高壓水炮（`HydroPump`／450）、瀑流擊（`LineGeyser`／160） | 33 |
| 草屬性 | 3 | 連環風刃（`RaidCutter`／400）、太陽光束（`SolarBeam`／450）、烈風切（`WindEdge`／200） | 44 |
| 雷屬性 | 7 | 閃電衝擊（`LightningStrike`／300）、並聯雷光（`Railbolt`／600）、雷動八方（`RangeThunder`／500）、處刑雷射（`ShokeiLaser`／600）、廣域雷擊（`ThunderRain`／400）、雷霆颶風（`ThunderStorm`／600）、閃電伏特（`Thunderbolt`／450） | 17 |
| 冰屬性 | 2 | 晶鑽之雨（`DiamondFall`／600）、鑽石星辰（`IcicleThrow`／450） | 35 |
| 地屬性 | 2 | 岩石銳矛（`RockLance`／400）、岩爆（`Tremor`／300） | 27 |
| 暗屬性 | 4 | 啟示錄（`Apocalypse`／400）、暗黑雷射（`DarkLaser`／450）、黑暗之擁（`DarkLegion`／600）、惡夢球（`ShadowBall`／300） | 57 |
| 龍屬性 | 4 | 切割龍息（`BeamSlicer`／350）、隕星雨（`CommetRain`／700）、龍彗星（`DragonMeteor`／600）、三重隕星（`ThreeCommet`／450） | 18 |

### 表 D：逐物種 Lv 1 技能、突變候選與幸運帕魯技能池（299 種）

Lv 1 技能一定會出現在新孵化個體的裝備格中（排在遺傳技能之後）。若 Lv 1 技能是專屬技能，該物種當親代時可以只裝備它來「清空」自己對遺傳池的貢獻。若 Lv 1 技能是無果實遺傳技（毒霧、暗黑球），該物種在 Lv 1 時就能當這招的來源親代。

<details>
<summary>展開 299 種</summary>

| 圖鑑編號 | 內部 ID | 官方繁中名稱 | 第一屬性 | Lv 1 技能 | Lv 1 技能分類 | 突變額外技能候選數 | 幸運帕魯技能池筆數 |
| --: | :-- | :-- | :-- | :-- | :-- | --: | --: |
| 1 | `SheepBall` | 棉悠悠 | 無屬性 | 滾滾毛球（`Unique_SheepBall_Roll`） | 專屬技能 | 3 | 9 |
| 2 | `PinkCat` | 搗蛋貓 | 無屬性 | 喵喵拳（`Unique_PinkCat_CatPunch`） | 專屬技能 | 3 | 9 |
| 3 | `ChickenPal` | 皮皮雞 | 無屬性 | 皮皮衝雞（`Unique_ChickenPal_ChickenPeck`） | 專屬技能 | 3 | 9 |
| 4 | `Carbunclo` | 翠葉鼠 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 5 | `BluePlatypus` | 衝浪鴨 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 9 |
| 5B | `BluePlatypus_Fire` | 熱浪鴨 | 水屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 2 | 42 |
| 6 | `CuteFox` | 玉藻狐 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 7 | `FlyingManta` | 魯米兒 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 7B | `FlyingManta_Thunder` | 雷米兒 | 水屬性 | 雷矛（`ThunderSpear`） | 一般可遺傳（有果實） | 2 | 42 |
| 8 | `WoolFox` | 米露菲 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 9 | `KendoFrog` | 武道蛙 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 9 |
| 9B | `KendoFrog_Dark` | 極道蛙 | 水屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 10 | `LeafMomonga` | 達鼠泥 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 11 | `Ganesha` | 壺小象 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 9 |
| 12 | `PlantSlime` | 葉泥泥 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 9 |
| 12 | `PlantSlime_Flower` | 葉泥泥 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 9 |
| 13 | `SamuraiDog` | 宗銘丸 | 地屬性 | 碎岩雙牙（`Unique_SamuraiDog_BiteV2`） | 專屬技能 | 2 | 9 |
| 14 | `CloverFairy` | 幸葉茸 | 草屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 15 | `Hedgehog` | 電棘鼠 | 雷屬性 | 衝擊波（`ElecWave`） | 一般可遺傳（有果實） | 7 | 9 |
| 15B | `Hedgehog_Ice` | 冰刺鼠 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 9 |
| 16 | `NegativeKoala` | 瞅什魔 | 暗屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 4 | 9 |
| 17 | `Penguin` | 企丸丸 | 水屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 9 |
| 17B | `Penguin_Electric` | 閃丸丸 | 水屬性 | 雷矛（`ThunderSpear`） | 一般可遺傳（有果實） | 2 | 42 |
| 18 | `CaptainPenguin` | 企丸王 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 0 |
| 18B | `CaptainPenguin_Black` | 閃丸王 | 水屬性 | 雷矛（`ThunderSpear`） | 一般可遺傳（有果實） | 2 | 42 |
| 19 | `WizardOwl` | 啼卡爾 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 9 |
| 20 | `Alpaca` | 美露帕 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 21 | `KingAlpaca` | 君王美露帕 | 無屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 0 |
| 21B | `KingAlpaca_Ice` | 冰帝美露帕 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 0 |
| 22 | `DreamDemon` | 寐魔 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 9 |
| 23 | `Monkey` | 新葉猿 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 23B | `Monkey_Fire` | 秋葉猿 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 42 |
| 24 | `NightFox` | 露娜蒂 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 9 |
| 25 | `LavaGirl` | 融焰娘 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 9 |
| 26 | `FlameBambi` | 燎火鹿 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 9 |
| 27 | `Bastet` | 喵絲特 | 暗屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 4 | 9 |
| 27B | `Bastet_Ice` | 冰絲特 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 16 |
| 28 | `Boar` | 草莽豬 | 地屬性 | 豬突猛進（`Unique_Boar_Tackle`） | 專屬技能 | 2 | 9 |
| 29 | `Kitsunebi` | 火絨狐 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 9 |
| 29B | `Kitsunebi_Ice` | 雪絨狐 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 36 |
| 30 | `NegativeOctopus` | 勾魂魷 | 暗屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 4 | 9 |
| 30B | `NegativeOctopus_Neutral` | 蝕魂魷 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 42 |
| 31 | `CuteMole` | 遁地鼠 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 9 |
| 32 | `Deer` | 紫霞鹿 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 9 |
| 32B | `Deer_Ground` | 祇岳鹿 | 地屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 0 |
| 33 | `Garm` | 獵狼 | 無屬性 | 狂野雙牙（`Unique_Garm_BiteV2`） | 專屬技能 | 3 | 9 |
| 34 | `BerryGoat` | 灌木羊 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 34B | `BerryGoat_Dark` | 鬱木羊 | 暗屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 4 | 36 |
| 35 | `MopBaby` | 毛撣兒 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 9 |
| 36 | `MopKing` | 毛老爹 | 冰屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 9 |
| 37 | `TentacleTurtle` | 盔盔仔 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 37B | `TentacleTurtle_Ground` | 金盔仔 | 水屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 38 | `WindChimes` | 吊縛靈 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 9 |
| 38B | `WindChimes_Ice` | 冰縛靈 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 16 |
| 39 | `SweetsSheep` | 棉花糖 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 39B | `SweetsSheep_Ground` | 可可棉花糖 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 40 | `CowPal` | 波霸牛 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 9 |
| 41 | `BlueDragon` | 碧海龍 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 13 |
| 41B | `BlueDragon_Ice` | 碧月龍 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 42 | `ElecCat` | 伏特喵 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 9 |
| 43 | `Kelpie` | 水靈兒 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 43B | `Kelpie_Fire` | 火靈兒 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 0 |
| 44 | `PinkRabbit` | 姬小兔 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 44B | `PinkRabbit_Grass` | 艾小兔 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 45 | `JellyfishFairy` | 海月仙 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 42 |
| 46 | `JellyfishGhost` | 海月靈 | 水屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 47 | `ClioneTwins` | 莉歐·莉涅 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 48 | `OctopusGirl` | 墨沫姬 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 42 |
| 48B | `OctopusGirl_Neutral` | 夢沫姬 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 42 |
| 49 | `Eagle` | 天擒鳥 | 無屬性 | 滑空爪（`Unique_Eagle_GlidingNail`） | 專屬技能 | 3 | 9 |
| 50 | `GhostBlackCat` | 念影喵 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 9 |
| 51 | `HawkBird` | 疾風隼 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 52 | `CatBat` | 貓蝠怪 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 9 |
| 53 | `ColorfulBird` | 炸蛋鳥 | 無屬性 | 自爆（`SelfDestruct`） | 一般可遺傳（有果實） | 3 | 9 |
| 54 | `Kirin` | 雷角馬 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 14 |
| 54B | `Kirin_Ice` | 凌角馬 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 55 | `SharkKid` | 鯊小子 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 55B | `SharkKid_Fire` | 紅小鯊 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 0 |
| 56 | `Werewolf` | 月鐮魔 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 9 |
| 56B | `Werewolf_Ice` | 霜鐮魔 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 36 |
| 57 | `DarkCrow` | 黑鴉隱士 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 15 |
| 58 | `FlameBuffalo` | 熾焰牛 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 10 |
| 59 | `FluffyBird` | 雪綿啾 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 9 |
| 60 | `LittleBriarRose` | 荊棘魔仙 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 61 | `CuteButterfly` | 幻悅蝶 | 草屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 62 | `ElecPomeranian` | 電汪汪 | 雷屬性 | 狂雷雙牙（`Unique_ElecPomeranian_BiteV2`） | 專屬技能 | 7 | 9 |
| 63 | `FairyDragon` | 精靈龍 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 12 |
| 63B | `FairyDragon_Water` | 水靈龍 | 龍屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 4 | 12 |
| 64 | `BirdDragon` | 烽歌龍 | 火屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 64B | `BirdDragon_Ice` | 霜歌龍 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 16 |
| 65 | `CatVampire` | 夜幕魔蝠 | 暗屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 4 | 9 |
| 66 | `VioletFairy` | 薇莉塔 | 草屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 3 | 16 |
| 67 | `SoldierBee` | 騎士蜂 | 草屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 68 | `QueenBee` | 女皇蜂 | 草屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 9 |
| 69 | `PinkLizard` | 博愛蜥 | 暗屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 4 | 14 |
| 70 | `NaughtyCat` | 笑魘貓 | 無屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 9 |
| 71 | `PurpleSpider` | 桃蛛娘 | 暗屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 4 | 9 |
| 72 | `IceSeal` | 香草豹冰 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 72B | `IceSeal_Ground` | 巧克力豹冰 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 73 | `LizardMan` | 龐克蜥 | 暗屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 4 | 15 |
| 73B | `LizardMan_Fire` | 熱血蜥 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 0 |
| 74 | `Gorilla` | 鐵拳猿 | 無屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 15 |
| 74B | `Gorilla_Ground` | 石掌猿 | 地屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 33 |
| 75 | `Serpent` | 滑水蛇 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 9 |
| 75B | `Serpent_Ground` | 流沙蛇 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 15 |
| 76 | `RobinHood` | 羽箭射手 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 76B | `RobinHood_Ground` | 山岳射手 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 0 |
| 77 | `FlowerRabbit` | 波娜兔 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 9 |
| 78 | `FoxMage` | 焰巫狐 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 15 |
| 78B | `FoxMage_Dark` | 幽巫狐 | 火屬性 | 黑暗霰射（`DarkPulse`） | 一般可遺傳（有果實） | 3 | 32 |
| 79 | `CatMage` | 闇巫貓 | 暗屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 9 |
| 79B | `CatMage_Fire` | 熾巫貓 | 暗屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 32 |
| 80 | `HadesBird` | 雷冥鳥 | 暗屬性 | 烈焰濺射（`FireSeed`） | 一般可遺傳（有果實） | 4 | 9 |
| 80B | `HadesBird_Electric` | 雷鳴鳥 | 暗屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 4 | 29 |
| 81 | `GrassMinotaur` | 密林陶洛斯 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 81B | `GrassMinotaur_Ice` | 冰峰陶洛斯 | 冰屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 82 | `Mutant` | 秘斯媞雅 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 14 |
| 83 | `FengyunDeeper` | 雲海鹿 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 15 |
| 83B | `FengyunDeeper_Electric` | 雷隱鹿 | 雷屬性 | 衝擊波（`ElecWave`） | 一般可遺傳（有果實） | 7 | 36 |
| 84 | `FlowerDinosaur` | 花冠龍 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 16 |
| 84B | `FlowerDinosaur_Electric` | 雷冠龍 | 雷屬性 | 衝擊波（`ElecWave`） | 一般可遺傳（有果實） | 7 | 15 |
| 85 | `Ronin` | 浪刃武士 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 15 |
| 85B | `Ronin_Dark` | 鬼刃武士 | 火屬性 | 烈焰濺射（`FireSeed`） | 一般可遺傳（有果實） | 3 | 30 |
| 86 | `IceCrocodile` | 肚肚鱷 | 冰屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 42 |
| 87 | `GrassMammoth` | 森猛獁 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 15 |
| 87B | `GrassMammoth_Ice` | 雪猛獁 | 冰屬性 | 投石（`ThrowRock`） | 一般可遺傳（有果實） | 2 | 0 |
| 88 | `StuffedShark` | 布偶鯊 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 9 |
| 88B | `StuffedShark_Fire` | 粉粉布偶鯊 | 水屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 2 | 42 |
| 89 | `FlowerDoll` | 花麗娜 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 16 |
| 89B | `FlowerDoll_Fire` | 櫻麗娜 | 草屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 42 |
| 90 | `PandaGirl` | 莉芳 | 草屬性 | 種子機關槍（`SeedMachinegun`） | 一般可遺傳（有果實） | 3 | 42 |
| 91 | `Baphomet` | 炎魔羊 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 15 |
| 91B | `Baphomet_Dark` | 闇魔羊 | 暗屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 15 |
| 92 | `RaijinDaughter` | 雷鳴童子 | 雷屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 7 | 16 |
| 92B | `RaijinDaughter_Water` | 天陰童子 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 36 |
| 93 | `FireKirin` | 火麒麟 | 火屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 15 |
| 93B | `FireKirin_Dark` | 邪麒麟 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 0 |
| 94 | `LazyDragon` | 佩克龍 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 14 |
| 94B | `LazyDragon_Electric` | 派克龍 | 龍屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 4 | 13 |
| 95 | `IceFox` | 吹雪狐 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 32 |
| 96 | `ThunderBird` | 迅雷鳥 | 雷屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 7 | 14 |
| 96B | `ThunderBird_Ice` | 疾霜鳥 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 97 | `GhostAnglerfish` | 冥燈魚 | 暗屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 4 | 42 |
| 97B | `GhostAnglerfish_Fire` | 炙燈魚 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 42 |
| 98 | `ThunderDog` | 霹靂犬 | 雷屬性 | 狂雷雙牙（`Unique_ThunderDog_BiteV2`） | 專屬技能 | 7 | 15 |
| 98B | `ThunderDog_Ice` | 凜光犬 | 冰屬性 | 寒冰雙牙（`Unique_ThunderDog_Ice_BiteV2`） | 專屬技能 | 2 | 42 |
| 99 | `DarkScorpion` | 冥鎧蠍 | 暗屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 4 | 16 |
| 99B | `DarkScorpion_Ground` | 金鎧蠍 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 33 |
| 100 | `CactusDoll` | 球抱苞 | 草屬性 | 種子機關槍（`SeedMachinegun`） | 一般可遺傳（有果實） | 3 | 0 |
| 100B | `CactusDoll_Dark` | 妖抱苞 | 暗屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 4 | 42 |
| 101 | `IceDeer` | 嚴冬鹿 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 15 |
| 102 | `GrassPanda` | 葉胖達 | 草屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 16 |
| 102B | `GrassPanda_Electric` | 雷胖達 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 17 |
| 103 | `WeaselDragon` | 疾旋鼬 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 13 |
| 103B | `WeaselDragon_Fire` | 桃旋鼬 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 32 |
| 104 | `RedArmorBird` | 燧火鳥 | 火屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 16 |
| 105 | `VolcanoDragon` | 流焰龍 | 火屬性 | 烈焰濺射（`FireSeed`） | 一般可遺傳（有果實） | 3 | 42 |
| 105B | `VolcanoDragon_Ice` | 川霜龍 | 冰屬性 | 冰刺（`BlizzardLance`） | 一般可遺傳（有果實） | 2 | 42 |
| 106 | `TropicalOstrich` | 咕咕桑葩 | 草屬性 | 種子機關槍（`SeedMachinegun`） | 一般可遺傳（有果實） | 3 | 42 |
| 107 | `DrillGame` | 碎岩龜 | 地屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 16 |
| 108 | `SakuraSaurus` | 連理龍 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 15 |
| 108B | `SakuraSaurus_Water` | 海誓龍 | 草屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 3 | 15 |
| 109 | `LazyCatfish` | 趴趴鯰 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 9 |
| 109B | `LazyCatfish_Gold` | 梆梆鯰 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 110 | `Plesiosaur` | 梁葉龍 | 草屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 111 | `AmaterasuWolf` | 蒼焰狼 | 火屬性 | 狂炎雙牙（`Unique_AmaterasuWolf_BiteV2`） | 專屬技能 | 3 | 14 |
| 111B | `AmaterasuWolf_Dark` | 幽焰狼 | 暗屬性 | 暗影雙牙（`Unique_AmaterasuWolf_Dark_BiteV2`） | 專屬技能 | 4 | 36 |
| 112 | `Manticore` | 獄焰王 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 14 |
| 112B | `Manticore_Dark` | 獄閻王 | 火屬性 | 暗影波動（`DarkWave`） | 一般可遺傳（有果實） | 3 | 13 |
| 113 | `HerculesBeetle` | 鎧格力斯 | 地屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 2 | 16 |
| 113B | `HerculesBeetle_Ground` | 格魯力斯 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 36 |
| 114 | `SnowPeafowl` | 白真雪雀 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 115 | `DarkFlameFox` | 紫狐嬌 | 暗屬性 | 暗能彈（`GravityShot`） | 一般可遺傳（有果實） | 4 | 42 |
| 116 | `WhiteMoth` | 綢笠蛾 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 15 |
| 116B | `WhiteMoth_Neutral` | 絹笠蛾 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 42 |
| 117 | `GhostBeast` | 噬魂獸 | 暗屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 15 |
| 118 | `MushroomDragon` | 菇咚 | 草屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 3 | 32 |
| 118B | `MushroomDragon_Dark` | 菇波 | 草屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 3 | 31 |
| 119 | `IceWitch` | 冰姬靈 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 120 | `MummyPal` | 縛乃伊 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 42 |
| 121 | `Umihebi` | 覆海龍 | 龍屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 4 | 13 |
| 121B | `Umihebi_Fire` | 騰炎龍 | 龍屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 0 |
| 122 | `Suzaku` | 朱雀 | 火屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 16 |
| 122B | `Suzaku_Water` | 清雀 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 16 |
| 123 | `FeatherOstrich` | 戰冠雀 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 32 |
| 124 | `SkyDragon` | 天羽龍 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 13 |
| 124B | `SkyDragon_Grass` | 翠羽龍 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 26 |
| 125 | `LeafPrincess` | 春彩娘 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 28 |
| 126 | `SmallArmadillo` | 球犰 | 地屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 32 |
| 127 | `GuardianDog` | 八雲犬 | 無屬性 | 狂野雙牙（`Unique_GuardianDog_BiteV2`） | 專屬技能 | 3 | 45 |
| 128 | `SwordCutlassfish` | 鞘刀魚 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 42 |
| 128B | `SwordCutlassfish_Fire` | 煉刃魚 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 42 |
| 129 | `VolcanicMonster` | 熔岩獸 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 15 |
| 129B | `VolcanicMonster_Ice` | 寒霜獸 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 16 |
| 130 | `NightBlueHorse` | 夜冥駒 | 暗屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 4 | 36 |
| 130B | `NightBlueHorse_Neutral` | 日耀駒 | 無屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 131 | `RockBeast` | 磐峰獸 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 131B | `RockBeast_Ice` | 寒峰獸 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 132 | `WhiteTiger` | 冰棘獸 | 冰屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 15 |
| 132B | `WhiteTiger_Ground` | 金棘獸 | 地屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 36 |
| 133 | `SmallYeti` | 雪墩墩 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 134 | `Yeti` | 白絨雪怪 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 15 |
| 134B | `Yeti_Grass` | 綠苔絨怪 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 16 |
| 135 | `CandleGhost` | 恐炬靈 | 暗屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 4 | 31 |
| 136 | `VenusFlytrap` | 顎莉絲 | 草屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 137 | `KingBahamut` | 焰煌 | 火屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 15 |
| 137B | `KingBahamut_Dragon` | 歿殃 | 龍屬性 | 龍之波動（`DragonWave`） | 一般可遺傳（有果實） | 4 | 30 |
| 138 | `GrassGolem` | 雙心岩傀 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 138B | `GrassGolem_Dark` | 咒心岩傀 | 地屬性 | 黑暗霰射（`DarkPulse`） | 一般可遺傳（有果實） | 2 | 42 |
| 139 | `Anubis` | 阿努比斯 | 地屬性 | 碎石霰彈（`StoneShotgun`） | 一般可遺傳（有果實） | 2 | 16 |
| 140 | `Sekhmet` | 塞赫麥特 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 141 | `ScorpionMan` | 蠱刺妖 | 暗屬性 | 劇毒射擊（`PoisonShot`） | 一般可遺傳（有果實） | 4 | 26 |
| 141B | `ScorpionMan_Electric` | 電針妖 | 雷屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 7 | 42 |
| 142 | `CubeTurtle` | 重岩龜 | 地屬性 | 碎石霰彈（`StoneShotgun`） | 一般可遺傳（有果實） | 2 | 42 |
| 142B | `CubeTurtle_Neutral` | 淨岩龜 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 143 | `BadCatgirl` | 妮瞅莎 | 暗屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 4 | 36 |
| 144 | `MimicDog` | 旺財 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 30 |
| 145 | `DarkAlien` | 傑諾貝達 | 暗屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 4 | 32 |
| 146 | `WhiteAlienDragon` | 傑諾路達 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 29 |
| 147 | `BlueberryFairy` | 梅莉姆 | 草屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 3 | 36 |
| 148 | `GhostRabbit` | 魅愛莉 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 36 |
| 148B | `GhostRabbit_Grass` | 碧艾莉 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 42 |
| 149 | `BlackPuppy` | 墨丸 | 暗屬性 | 暗影雙牙（`Unique_BlackPuppy_BiteV2`） | 專屬技能 | 4 | 36 |
| 149B | `BlackPuppy_Ice` | 冬丸 | 暗屬性 | 暗影雙牙（`Unique_BlackPuppy_BiteV2`） | 專屬技能 | 4 | 42 |
| 150 | `MysteryMask` | 面懼 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 36 |
| 151 | `IceNarwhal` | 涼晶鯨 | 冰屬性 | 冰雪飛彈（`IceMissile`） | 一般可遺傳（有果實） | 2 | 42 |
| 151B | `IceNarwhal_Fire` | 桃晶鯨 | 冰屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 2 | 42 |
| 152 | `GrassRabbitMan` | 踏春兔 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 32 |
| 153 | `GrimGirl` | 幽戀娜 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 36 |
| 154 | `GoldenHorse` | 金馳獸 | 地屬性 | 碎岩雙牙（`Unique_GoldenHorse_BiteV2`） | 專屬技能 | 2 | 36 |
| 155 | `SifuDog` | 汪宗師 | 無屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 3 | 31 |
| 156 | `SumoDog` | 力士獒 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 157 | `WhiteDeer` | 淨世鹿 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 36 |
| 157B | `WhiteDeer_Dark` | 織夜鹿 | 暗屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 4 | 42 |
| 158 | `BlackMetalDragon` | 魔淵龍 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 13 |
| 159 | `WingGolem` | 泰鋒 | 地屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 2 | 30 |
| 159B | `WingGolem_Fire` | 丹烽 | 火屬性 | 烈焰箭（`FlareArrow`） | 一般可遺傳（有果實） | 3 | 0 |
| 160 | `WhiteShieldDragon` | 艾基魯迦 | 龍屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 36 |
| 161 | `BlueThunderHorse` | 馭雷馬 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 36 |
| 162 | `LongCat` | 喵璐璐 | 無屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 163 | `ElecSnail` | 電渦蝸 | 雷屬性 | 衝擊波（`ElecWave`） | 一般可遺傳（有果實） | 7 | 42 |
| 163B | `ElecSnail_Ground` | 金渦蝸 | 雷屬性 | 衝擊波（`ElecWave`） | 一般可遺傳（有果實） | 7 | 42 |
| 164 | `DandelionGirl` | 蒲蒲飛芽 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 42 |
| 165 | `BrownRabbit` | 詹兔曼 | 地屬性 | 泥漿投擲（`MudShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 166 | `HoodGhost` | 兜兜靈 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 42 |
| 167 | `ElecLizard` | 電懶懶 | 雷屬性 | 雷矛（`ThunderSpear`） | 一般可遺傳（有果實） | 7 | 42 |
| 168 | `OniGhostGirl` | 嚇絲妮 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 42 |
| 169 | `KingSunfish` | 曼波王 | 水屬性 | 泡泡射擊（`BubbleShot`） | 一般可遺傳（有果實） | 2 | 42 |
| 169B | `KingSunfish_Thunder` | 曼波皇 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 42 |
| 170 | `SleeveRabbit` | 兔繡袖 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 171 | `GhostDragon` | 靈曦龍 | 龍屬性 | 龍之波動（`DragonWave`） | 一般可遺傳（有果實） | 4 | 42 |
| 171B | `GhostDragon_Fire` | 獄熙龍 | 龍屬性 | 龍之波動（`DragonWave`） | 一般可遺傳（有果實） | 4 | 42 |
| 172 | `ThunderFluffyBird` | 雷雲鷲 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 42 |
| 173 | `RedFlowerBird` | 大紅呱 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 42 |
| 174 | `FoxExorcist` | 昭炎狐 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 42 |
| 175 | `LotusDragon` | 沁蓮龍 | 草屬性 | 泡泡射擊（`BubbleShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 176 | `ClownRabbit` | 拉比耶爾 | 火屬性 | 烈焰濺射（`FireSeed`） | 一般可遺傳（有果實） | 3 | 42 |
| 177 | `ThiefBird` | 盜影鴉 | 暗屬性 | 黑暗霰射（`DarkPulse`） | 一般可遺傳（有果實） | 4 | 42 |
| 178 | `SnakeGirl` | 梅杜娜 | 暗屬性 | 毒霧（`PoisonFog`） | 無果實遺傳技 | 4 | 42 |
| 179 | `MushroomLady` | 紅菇娘 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 42 |
| 180 | `LanternButler` | 妖燄燈 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 42 |
| 181 | `MoonChild` | 綴夜星 | 暗屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 4 | 42 |
| 182 | `MonochromeQueen` | 墨羅娜 | 暗屬性 | 暗能彈（`GravityShot`） | 一般可遺傳（有果實） | 4 | 42 |
| 183 | `KabukiMan` | 燎火舞伶 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 42 |
| 184 | `DomeArmorDragon` | 磐甲龍 | 龍屬性 | 碎石霰彈（`StoneShotgun`） | 一般可遺傳（有果實） | 4 | 42 |
| 185 | `ElecPanda` | 暴電熊 | 雷屬性 | 電火花（`SpreadPulse`） | 一般可遺傳（有果實） | 7 | 15 |
| 186 | `LilyQueen` | 百合女王 | 草屬性 | 風刃（`WindCutter`） | 一般可遺傳（有果實） | 3 | 15 |
| 186B | `LilyQueen_Dark` | 黑月女王 | 暗屬性 | 暗黑球（`DarkBall`） | 無果實遺傳技 | 4 | 16 |
| 187 | `ThunderDragonMan` | 波魯傑克斯 | 龍屬性 | 雷神之槍（`Unique_ThunderDragonMan_ThunderSwordAttack`） | 專屬技能 | 4 | 14 |
| 188 | `Horus` | 荷魯斯 | 火屬性 | 烈焰射擊（`FireBlast`） | 一般可遺傳（有果實） | 3 | 15 |
| 188B | `Horus_Water` | 伊西斯 | 水屬性 | 水流射擊（`AquaJet`） | 一般可遺傳（有果實） | 2 | 36 |
| 189 | `BlackGriffon` | 異構格里芬 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 13 |
| 190 | `MoonQueen` | 輝月伊 | 暗屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 4 | 32 |
| 191 | `SnowTigerBeastman` | 霜牙王 | 冰屬性 | 投石（`ThrowRock`） | 一般可遺傳（有果實） | 2 | 36 |
| 192 | `BlueSkyDragon` | 霄龍 | 龍屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 4 | 42 |
| 193 | `Mothman` | 暮塵蛾 | 草屬性 | 真空刃（`AirBlade`） | 一般可遺傳（有果實） | 3 | 42 |
| 194 | `FlowerPrince` | 夜蔓爵 | 草屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 3 | 42 |
| 195 | `NightLady` | 貝菈諾娃 | 暗屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 4 | 32 |
| 195B | `NightLady_Dark` | 貝菈露潔 | 暗屬性 | 黑暗彈（`DarkCanon`） | 一般可遺傳（有果實） | 4 | 32 |
| 196 | `DarkMechaDragon` | 傑諾多蘭 | 暗屬性 | 龍息彈（`DragonCanon`） | 一般可遺傳（有果實） | 4 | 36 |
| 197 | `LegendDeer` | 默世鹿 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 42 |
| 198 | `SaintCentaur` | 聖光騎士 | 無屬性 | 能量射擊（`PowerShot`） | 一般可遺傳（有果實） | 3 | 15 |
| 199 | `BlackCentaur` | 混沌騎士 | 暗屬性 | 暗影波動（`DarkWave`） | 一般可遺傳（有果實） | 4 | 16 |
| 200 | `IceHorse` | 喚冬獸 | 冰屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 2 | 15 |
| 200B | `IceHorse_Dark` | 喚夜獸 | 暗屬性 | 空氣彈（`AirCanon`） | 一般可遺傳（有果實） | 4 | 15 |
| 201 | `PoseidonOrca` | 海皇鯨 | 水屬性 | 水槍（`WaterGun`） | 一般可遺傳（有果實） | 2 | 42 |
| 202 | `JetDragon` | 空渦龍 | 龍屬性 | 烈焰濺射（`FireSeed`） | 一般可遺傳（有果實） | 4 | 14 |
| 203 | `KingWhale` | 奧滄鯨 | 水屬性 | 泡沫之雨（`Unique_KingWhale_HomingBubble`） | 專屬技能 | 2 | 0 |
| — | `YakushimaBoss001` | 克蘇魯之眼 | 暗屬性 | 凝視突擊（`Unique_Yakushima_EyeTossin`） | 專屬技能 | 4 | 0 |
| — | `YakushimaBoss001_Small` | 惡魔眼 | 暗屬性 | 眼球突擊（`Unique_YakushimaBoss001_Small_DemonEyeCharge`） | 專屬技能 | 4 | 0 |
| — | `YakushimaMonster001` | 綠史萊姆 | 草屬性 | 史萊姆重壓（草）（`Unique_YakushimaMonster001_SlimePress_Leaf`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster001_Blue` | 藍史萊姆 | 水屬性 | 史萊姆重壓（水）（`Unique_YakushimaMonster001_SlimePress_Water`） | 專屬技能 | 2 | 0 |
| — | `YakushimaMonster001_Pink` | 夜明史萊姆 | 無屬性 | 史萊姆重壓（無）（`Unique_YakushimaMonster001_SlimePress_Normal`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster001_Purple` | 紫史萊姆 | 暗屬性 | 史萊姆重壓（暗）（`Unique_YakushimaMonster001_SlimePress_Dark`） | 專屬技能 | 4 | 0 |
| — | `YakushimaMonster001_Rainbow` | 彩虹史萊姆 | 無屬性 | 史萊姆重壓（彩虹）（`Unique_YakushimaMonster001_SlimePress_Rainbow`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster001_Red` | 紅史萊姆 | 火屬性 | 史萊姆重壓（火）（`Unique_YakushimaMonster001_SlimePress_Fire`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster002` | 附魔劍 | 無屬性 | 劍舞衝鋒（`Unique_YakushimaMonster002_SwordCharge`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster003` | 洞穴蝙蝠 | 無屬性 | 蝙蝠襲擊（`Unique_YakushimaMonster003_BatCharge`） | 專屬技能 | 3 | 0 |
| — | `YakushimaMonster003_Purple` | 夜明蝙蝠 | 無屬性 | 蝙蝠襲擊（`Unique_YakushimaMonster003_BatCharge`） | 專屬技能 | 3 | 0 |

</details>

## 6. 與既有報告的勘誤

| 報告與位置 | 原文要點 | 勘誤 |
| :-- | :-- | :-- |
| `palworld-v1-game-systems.md` §0 第 1 點、§4.2 | `Cake05`「合計最多繼承 6 個主動技能」 | 6 招是寫入**已學會清單**的上限。裝備格只放 3 招，依序為：隨機抽中的 1 招 → 子代 Lv 1 技能 → 親代 A 的技能 → 親代 B 的技能（去重）。此外，抽 1 招的步驟在特製蛋糕下仍會執行 |
| 同上 §4.2 | 突變「額外嘗試賦予 1 招與子代主屬性相同的主動技」 | 只從 `Strength=Strong` 的 30 招中抽（表 C），依子代**第一屬性**。裝備格滿了會取代最後一格 |
| 同上 §4.2 | 「加上子代 Lv 1 自然技能」 | Lv 1 技能只放進裝備格，不寫入 `MasteredWaza`，但它屬於「可用技能」。另需補充：`IsAutoEquipMasteredWaza` 預設為 true，升級時可能把遺傳技能擠出裝備格 |
| 同上 §4.1 | 念動引力「有對應技能果實」 | 正確。補充：它被排除在技能果樹園的栽培抽選之外（`FarmSkillFruitsLotteryExcludeItemIds`） |
| 同上 §6.3 | 潛力值模式描述 | 結構正確。補充：(1) 未繼承項目的隨機值是先抽好的；(2) 每項繼承率為 HP 2/3、攻擊與防禦 5/9；(3) 恰好繼承 1／2／3 項為 50%／22.2%／27.8%（權重本身不等於項數機率）；(4) 蛋糕加成可能也套用在隨機項（待驗證） |
| `palworld-breeding-tools-landscape.md` §0 第 3 點 | 「特殊蛋糕……可目標傳遞至多 6 項被動」 | 被動上限仍為 4 項（`PassiveInheritCountOverride = 4`，A）；6 是主動技能已學會清單的上限 |
| `GLOSSARY.md`「蛋糕」條 | 特製蛋糕「強化主動技能與被動技能繼承」 | 與拆包資料相符，但官方道具說明與更新公告只提被動技能。建議註明主動技能部分來自拆包欄位 |
| `GLOSSARY.md`「古代文明配種器」條 | 「提升稀有技能遺傳率」 | 這是官方建築說明的原文（A），但拆包資料找不到任何對應參數：參數元件只有 `BreedRequiredRealTime = 10` 與 `TargetItemIds`。效果未證實，與 R4 的 Q2 相同 |
| `GLOSSARY.md`「突變帕魯蛋」條 | 「孵化後必為頭目帕魯」 | 依物種與突變報告，可被突變配出的 143 種都有頭目形態，所以實際上成立；但程式條件是「有頭目形態就換」 |
| 外部：wiki.gg Breeding 頁 | 主動技能來自已學會清單、遺傳率 50%；潛力值每項 30/30/40 | 屬搶先體驗版內容（主動技能段落寫於 2026-02-03，抽樣來自搶先體驗版），與 v1.0 官方公告及反組譯不符 |

## 7. 未解問題與遊戲內實測步驟

- **Q1：能不能把 3 格主動技能全部卸下？**
  步驟：
  1. 打開選單的「隊伍」分頁，選一隻非冷卻中的帕魯，對每一格執行「卸下技能」，記錄最後一格能否卸下。
  2. 若能卸下，讓這隻 0 招帕魯與另一隻只裝備目標技能的帕魯配種 20 次，確認子代每次都帶目標技能。
  3. 再到帕魯終端的「查看主動技能」重做一次。
- **Q2：古代文明配種器的「稀有技能遺傳率提升」是什麼？**
  步驟：用同一對親代（各裝備 3 招可遺傳技能，各帶 2 個被動），配種牧場與古代文明配種器各產 100 顆蛋，都用標準蛋糕。統計：(a) 子代遺傳到的主動技能是否總是 1 招、各招頻率是否約 1/6；(b) 被動繼承數。以卡方檢定比較兩組。
- **Q3：蛋糕加成是否也加在隨機項？**
  步驟：準備潛力值皆為 0/0/0 的一公一母（可用伯樂眼鏡確認），以蘑菇蛋糕產 50 顆蛋。若子代任何一項出現 0，代表加成只加在繼承項；若全部 ≥ 1，而且繼承項落在 1～5、隨機項落在 1～100，代表三項都加。
- **Q4：孵出等級。**
  步驟：孵化 5 顆一般配種蛋與 1 顆突變帕魯蛋，記錄等級。若不是 Lv 1，可用 Lv 1 技能以外的升級技能是否出現來交叉確認。
- **Q5：潛力值模型的結構驗證（區分 B 模型與 30/30/40 獨立模型）。**
  步驟：一隻 100/100/100 搭一隻 0/0/0，不用蛋糕，產 200 顆蛋。分別統計：
  - 「HP 不是 0 也不是 100，但攻擊與防禦都是 0 或 100」的比例：B 模型預測約 2%（只來自隨機巧合），獨立模型預測約 14%；
  - 「三項都是 0 或 100」的比例：B 模型約 28%，獨立模型約 22%；
  - HP 為 0 或 100 的比例：B 模型約 67%，攻擊與防禦約 56%。
- **Q6：突變額外技能。**
  步驟：取得 5 顆突變帕魯蛋，孵化後比對子代已學會技能，確認多出的 1 招都屬於表 C 中該物種第一屬性的候選，以及 3 格滿時是否取代第 3 格。
- **Q7：升級自動換技能。**
  步驟：讓帶遺傳技能（3 格全滿）的子代升級到它的下一個升級技能等級，觀察是否自動取代威力最低的一招。
- **Q8：外觀（`SkinName`）會不會遺傳？**
  步驟：讓套用外觀的親代配種 10 次，檢查子代外觀。

## 8. 來源清單

**本機一手資料（A／B）**
- `Pal/Content/Paks/Pal-LinuxServer.pak`：`Pal/Content/Pal/Blueprint/System/BP_PalGameSetting`、`Pal/Content/Pal/DataAsset/MapObject/Breeding/DA_BreedingItemEffectData`、`Pal/Content/Pal/DataTable/Waza/DT_WazaDataTable`、`Pal/Content/Pal/DataTable/Waza/DT_WazaMasterTamago`、`Pal/Content/Pal/Blueprint/MapObject/BuildObject/BP_BuildObject_BreedFarm`、`.../BP_BuildObject_MultiElectricHatchingPalEggWithBreed`、`Pal/Content/L10N/{zh-Hant,en}/Pal/DataTable/Text/*` 與日文原文 `Pal/Content/Pal/DataTable/Text/*`（buildId 25247047）。
- `Pal/Binaries/Linux/PalServer-Linux-Shipping`（`strings` 反射名稱）。
- 專案資料：`data/palworld/active-skills.json`、`pals.json`、`breeding.json`、`progression.json`、`l10n/zh-Hant.json`（2026-11-22 抽取）。

**官方**
- Pocketpair〈Palworld v1.0 - Official Release Changelog〉，Steam 社群公告，2026-07-10：https://store.steampowered.com/news/app/1623730 （經 Steam News API 取得全文）
- Pocketpair〈v1.0.4: Balance Adjustments & Bug Fixes〉，2026-09-07；〈v1.0.5: Bug fixes〉，2026-09-15（同上）

**反組譯與工具**
- tylercamp/palcalc `docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md`、`assessment.md`（Windows buildId 25246127，審查 2026-10-21～10-29）：https://github.com/tylercamp/palcalc/tree/main/docres/research/palworld-breeding/assessments/1.0.5.102999
- tylercamp/palcalc `PALWORLD-BREEDING-MECHANICS.md`（對應 1.0.5.102999）：https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md

**英文**
- palworld.wiki.gg〈Breeding〉（最後修訂 2026-11-21；主動技能段落 2026-02-03，屬搶先體驗版）：https://palworld.wiki.gg/wiki/Breeding
- palworld.wiki.gg〈Active Skills〉、〈Ancient Hatchery〉、〈Pal Essence Condenser〉、〈Lucky Pals〉：https://palworld.wiki.gg/wiki/Active_Skills
- Steam 討論〈Active Skill Breeding changed?〉（2024-07-30，搶先體驗版）：https://steamcommunity.com/app/1623730/discussions/0/4509876948599293668
- PalSphere〈Active skill inheritance vs level-up〉（2026-07-19，v1.0.3）：https://palsphere.app/guides/active-skill-inheritance-vs-level-up
- MP1st〈Palworld Version 1.0 … Complete Patch Notes〉（2026-07-10）：https://mp1st.com/title-updates-and-patches/palworld-version-1-0-released-live-update-1-100-427
- allthings.how〈Palworld 1.0: how breeding and trait inheritance work〉（2026-07-14 更新）：https://allthings.how/palworld-1-0-how-breeding-and-trait-inheritance-work/
- GoSunoob〈Can You Pass On Lucky Trait When Breeding Pals〉：https://www.gosunoob.com/palworld/can-you-pass-on-lucky-trait-when-breeding-pals-in/

**日文**
- palworld-lab〈正式リリース版で調整された重要な変更内容まとめ【ver1.0】〉：https://palworld-lab.com/guides/ver1/v1balance/
- palworld-lab〈スペシャルケーキ〉：https://palworld-lab.com/items/Cake05/
- redfreshet〈配合ガイド〉（2026-07-30 公開、2026-11-16 更新，v1.0.2）：https://redfreshet.com/palworld-breeding-guide/
- Game8〈スキル厳選のやり方〉（2026-08-13 更新）：https://game8.jp/pal-world/805833
- 神ゲー攻略〈スペシャルケーキの入手方法と使い道〉（2026-08-03 更新）：https://kamigame.jp/palworld/page/433466259103816291.html
- GameWith〈配合検索ツール〉（2026-11-22 更新，v1.0）：https://gamewith.jp/palworld/434149

**繁中**
- PalDB 繁中〈Mutation〉（標示 v1.0.5，2026-09-15）：https://paldb.cc/tw/Mutation
- PalDB 繁中〈配種牧場〉：https://paldb.cc/tw/Breeding_Farm
- 巴哈姆特哈啦區〈帕魯 1.0 新機制 配種牧場 突變帕魯蛋……〉、〈《幻獸帕魯》v1.0 - 正式版更新說明〉（僅取得搜尋摘要，直接連線回應 403）：https://forum.gamer.com.tw/C.php?bsn=71458&snA=4671 、https://forum.gamer.com.tw/C.php?bsn=71458&snA=4383
