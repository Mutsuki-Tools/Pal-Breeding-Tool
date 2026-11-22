# 《幻獸帕魯（Palworld）》非官方遊戲概念三語主流社群術語與一手來源查證報告

- **查證日期**：2026-11-23
- **對應遊戲版本**：Palworld 正式版 `v1.0.5`（Steam Dedicated Server Build `25247047`，`v1.0.5.102999`）
- **適用範圍**：截至 Ticket 03b（數值養成、鞍具科技與帕魯取得方式模組）為止，專案內所有「疑似無官方正式介面名稱」之領域概念，依專案三級名詞規範（官方原文術語第一優先 → 主流社群術語第二優先 → 避免自創用語）完成實機文字表與三語（台灣繁體中文／英文／日文）一手權威來源交叉查核。
- **來源驗證原則**：本報告所列全數參考連結均為經實測驗證之真實一手正規網址（Canonical URLs），涵蓋實機解包本地化 JSON、`paldb.cc`、`palworld.wiki.gg`（MediaWiki API 驗證）、`github.com/tylercamp/palcalc`、巴哈姆特《幻獸帕魯》哈啦板精華區（`forum.gamer.com.tw`），以及日本現行活躍大型攻略維基 GameWith（`gamewith.jp/palworld/`）與神ゲー攻略（`kamigame.jp/palworld/`）。
  > 註：查證期間實測 `game8.jp/palworld` 攻略專區回傳 HTTP 404，故日文社群一手查證改採日本目前最活躍且全頁實測 HTTP 200 之 GameWith 與神ゲー攻略（KamiGame）作為一手基準。

---

## 0. 重大查證結論與 `GLOSSARY.md` 調整建議總覽

在逐項查核實機 `data/palworld/l10n/{zh-Hant,en,ja}.json` 與遊戲內官方《生存指南（Survival Guide）》後，發現 **2 項應自「社群術語／勘誤」升格或校正為「官方原文術語」的重大發現**：

1. **「亞種（Subspecies / 亜種）」確認為官方原文術語（應升格至第一優先）**：
   - 實機解包 `data/palworld/l10n/zh-Hant.json` 中共出現 **26 次「亞種」**（如雷鳴鳥圖鑑說明 `pals.HadesBird_Electric.description` 三語同步寫作 `雷冥鳥的亞種` / `subspecies of Helzephyr` / `ヘルガルダの亜種`，另有 25 條專屬主動技能說明寫作 `〇〇及亞種的專屬技能`）。
   - 官方遊戲內《生存指南》亦設有專屬條目 **「帕魯的亞種」**（英文 `Pal Subspecies`、日文 `パルの亜種`），且同步將基礎型態正式稱為 **「原種」**（來源：[`paldb.cc/tw/Pal_Subspecies`](https://paldb.cc/tw/Pal_Subspecies)、[`paldb.cc/en/Pal_Subspecies`](https://paldb.cc/en/Pal_Subspecies)、[`paldb.cc/ja/Pal_Subspecies`](https://paldb.cc/ja/Pal_Subspecies)）。
2. **「幸運帕魯（Lucky Pal）」vs「稀有帕魯」官方勘誤提醒**：
   - 現行 [`GLOSSARY.md`](file:///h:/TsukiTools/Pal-Breeding-Tool/GLOSSARY.md#L44-L46) 將發光稀有野生個體列為「稀有帕魯（Lucky Pal）」並標註 `_Avoid_: 幸運帕魯`。
   - 然查證官方遊戲內《生存指南》條目（[`paldb.cc/tw/Lucky_Pals`](https://paldb.cc/tw/Lucky_Pals)、[`paldb.cc/en/Lucky_Pals`](https://paldb.cc/en/Lucky_Pals)、[`paldb.cc/ja/Lucky_Pals`](https://paldb.cc/ja/Lucky_Pals)），官方繁體中文原文標題與內文均明確稱該類個體為 **「幸運帕魯」**（原文：`有時能在野外發現稱為「幸運帕魯」的罕見帕魯。`），而 **「稀有（`Rare`）」** 實為其天生攜帶的**被動技能名稱**。建議後續同步校正 `GLOSSARY.md`。

### 查證概念分級對照總表

| # | 概念／內部識別 | 建議分級 | 推薦繁中術語 | 推薦英文術語 | 日本主流說法 | 其他常見社群別稱（僅作搜尋同義詞） |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `CombiRank` | **二、主流社群** | 繁殖力 | Breeding Power | 配合値／繁殖力 | 配種值（巴哈）、Breeding Rank（Wiki） |
| 2 | `CombiDuplicatePriority` | **二、主流社群** | 配種優先序 | Breeding Priority | 優先順位 | Tie-Break Priority、`IndexOrder`（PalDB 舊稱） |
| 3 | `DT_PalCombiUnique` | **二、主流社群** | 特殊配種組合 | Unique Breeding Combinations | 特殊配合／固定配合 | 固定配方、Special Recipe（PalCalc） |
| 4 | `CanInherit` / `!HasSkillFruit` | **二、主流社群** | 遺傳技（無果實遺傳技） | Egg Move (Egg-Only Move) | 遺伝技／タマゴ技／技遺伝 | 蛋招、Inherited Attacks（PalCalc） |
| 5 | `WorkSuitability_AddTicket_*` | **二、主流社群（統稱）**<br>單本屬**一、官方原文** | 應用技術書（單本：`〇〇學Ⅰ`） | Applied Work Suitability Handbooks | 応用本／応用技術書 | 工作書（巴哈）、適應性書、Applied Technique Books |
| 6 | `ZukanIndexSuffix = "B"` | **一、官方原文（升格）** | 亞種（基礎型態：原種） | Subspecies | 亜種 | Elemental Variant（英口語）、色違い（日誤稱） |
| 7 | `DT_PalRaidBoss` | **二、主流社群** | 突襲頭目 | Raid Boss | レイドボス | 襲擊頭目（PalDB）、討伐頭目、石板王 |
| 8a | `breeding_only` | **二、主流社群** | 配種限定 | Breeding-Only | 配合限定 | 純配種取得 |
| 8b | `MonsterFarm` 掉落 | **一、官方組合詞** | 家畜牧場產出（牧場產出） | Ranch Drops | 牧場ドロップ／放牧 | 放牧產出 |
| 8c | `PassiveSkill.Rank` 分層 | **二、主流社群** | 被動品級（紅／白／金／彩虹／世界樹） | Passive Skill Tiers (Rainbow / World Tree) | パッシブレア度（虹／世界樹） | 詞條顏色分級 |
| 8d | `Talent`（0–100） | **一、官方原文** | 潛力值 | Potential | 才能（官方）／個体値（社群） | 個體值／IV（社群極高頻別稱） |

---

## 1. `CombiRank`（繁殖力／配種值／Breeding Power／配合値・繁殖力）

- **官方文本狀態**：無官方介面公開名稱。實機資料表欄位為 `DT_PalMonsterParameter.CombiRank`（數值越低通常越稀有）。
- **台灣繁中社群一手證據**：
  - **PalDB 帕魯編年史繁中站**（[`https://paldb.cc/tw/Breeding_Farm`](https://paldb.cc/tw/Breeding_Farm)）：明確以 **「繁殖力」** 命名，原文逐字為：「*每隻帕魯都有一個「繁殖力」的值，子代是什麼帕魯，取決於向下取整(父母的繁殖力之和+ 1) / 2) 最接近的值.*」，且數值清單頁籤標註 `CombiRank`。
  - **巴哈姆特《幻獸帕魯》精華區**（[`https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=87`](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=87)）：採用 **「配種值」**，原文逐字為：「*這個A+B=C的原理，是每隻帕魯都有自己的『稀有度』或者說『配種值』(CombiRank)，配種值越低「通常」代表是越稀有或是越後期的帕魯*」。
- **國際英文社群一手證據**：
  - **PalCalc 逆向工程文件**（[`https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)）：全文統一稱 **breeding power**（原文：`Each Pal species has a breeding power (CombiRank in DT_PalMonsterParameter).`）。
  - **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding)）：節標題使用 **Breeding Rank**（原文：`Every Pal species has a hidden Breeding Rank stat.`），但同一段落緊接著仍混稱 `power`（`both parent's power`）。
- **日本社群一手證據**：
  - 日本大型攻略站 GameWith（[`https://gamewith.jp/palworld/434149`](https://gamewith.jp/palworld/434149)）與神ゲー攻略（[`https://kamigame.jp/palworld/page/298322968486936224.html`](https://kamigame.jp/palworld/page/298322968486936224.html)）面向玩家端皆直接封裝為互動式「配合表／配合ツール」，底層機制解析文與社群討論則通用 **「配合値」** 或 **「繁殖力」**。
- **詞彙選用建議**：維持 `GLOSSARY.md` 第二優先主流社群術語 **繁殖力（Breeding Power）**，並於定義註記台灣社群亦常稱「配種值」、英文 Wiki 稱「Breeding Rank」。

---

## 2. `CombiDuplicatePriority`（配種優先序／IndexOrder／Breeding Priority／優先順位）

- **官方文本狀態**：無官方介面名稱。實機資料表欄位為 `DT_PalMonsterParameter.CombiDuplicatePriority`（`v1.0.5` 反組譯實證為**數值較高者優先**，若再度平手才依資料表順序）。
- **台灣繁中社群一手證據**：
  - **PalDB 帕魯編年史繁中站**（[`https://paldb.cc/tw/Breeding_Farm`](https://paldb.cc/tw/Breeding_Farm)）：沿用早期拆包慣例寫作 **`IndexOrder`**，原文逐字為：「*如果計算結果距離接近兩個帕魯的差相同，則取 IndexOrder 小的帕魯。*」（註：此敘述屬早期簡化口徑；依 PalCalc `v1.0.5.102999` 實證，實際先比 `CombiDuplicatePriority` 降冪，才比資料表順序）。
- **國際英文社群一手證據**：
  - **PalCalc 逆向工程文件與原始碼**（[`https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)、[`https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs`](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs)）：明確命名為 **breeding priority**（原文：`breaking distance ties by breeding priority (CombiDuplicatePriority in DT_PalMonsterParameter)`，`db.json` 欄位為 `BreedingPowerPriority`）。
  - **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding)）：內文寫作 `lowest index number`（同屬早期簡化口徑），其 Cargo API `PalBreeding` 資料表則直接採用原始欄位名 `combiDuplicatePriority`。
- **日本社群一手證據**：日本機制討論稱 **「優先順位」**（早期攻略則以図鑑番号順／内部ID順代稱）。
- **詞彙選用建議**：維持第二優先主流社群術語 **配種優先序**；英文建議改以 PalCalc 一手用語 **Breeding Priority** 為主（附註 Tie-Break Priority / `CombiDuplicatePriority` 與 PalDB 舊文 `IndexOrder`），更能對應實際引擎語意。

---

## 3. `DT_PalCombiUnique`（特殊配種組合／Unique Breeding Combinations／特殊配合・固定配合）

- **官方文本狀態**：官方《生存指南》「帕魯配種牧場」（[`https://paldb.cc/tw/Pal_Breeding_Farm`](https://paldb.cc/tw/Pal_Breeding_Farm)、[`https://paldb.cc/en/Pal_Breeding_Farm`](https://paldb.cc/en/Pal_Breeding_Farm)、[`https://paldb.cc/ja/Pal_Breeding_Farm`](https://paldb.cc/ja/Pal_Breeding_Farm)）僅以敘述句提及概念，未給予獨立名詞化標題：
  - `zh-Hant`：「*某些特殊的帕魯組合將會生下特殊的帕魯蛋。*」
  - `en`：「*Some special combinations of Pals can give birth to special Pal Eggs.*」
  - `ja`：「*一部の特殊な組み合わせでは、特殊なパルのタマゴが生まれます。*」
- **台灣繁中社群一手證據**：
  - **PalDB 帕魯編年史繁中站**（[`https://paldb.cc/tw/Breeding_Farm`](https://paldb.cc/tw/Breeding_Farm)）：明確使用 **「特殊配種組合」**（原文：`另外，有些特殊帕魯只能從固定的搭配產生，不遵循上面的繁殖力規則：特殊配種組合`；對應頁籤標題為 `Breed Unique`）。
- **國際英文社群一手證據**：
  - **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding)）：節標題使用 **Unique Breeding Combos**，更新紀錄亦寫作 **unique breeding combinations**（另細分為 `Same-Species Breeding` 與 `Subspecies Breeding`）。
  - **PalCalc**（[`https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)）：使用 **special recipe**（`special recipe (DT_PalCombiUnique)`）。
- **日本社群一手證據**：
  - **GameWith**（[`https://gamewith.jp/palworld/434771`](https://gamewith.jp/palworld/434771)）標題明確寫作 **「特殊配合」**（`特殊配合で亜種のパルが誕生`）。
  - **神ゲー攻略**（[`https://kamigame.jp/palworld/page/301516864176009136.html`](https://kamigame.jp/palworld/page/301516864176009136.html)、[`https://kamigame.jp/palworld/page/302113014209904243.html`](https://kamigame.jp/palworld/page/302113014209904243.html)）同樣一致使用 **「特殊配合」**（`配合限定パルと特殊配合のパル一覧`）；日文社群討論亦常與「固定配合」並用。
- **詞彙選用建議**：維持 `GLOSSARY.md` 第二優先主流社群術語 **特殊配種組合（Unique Breeding Combinations）**，繁、英、日一手來源高度一致。

---

## 4. 可遺傳主動技能／無果實遺傳技（`CanInherit && !HasSkillFruit`，遺傳技／蛋招／Egg Move／遺伝技・タマゴ技）

- **官方文本狀態**：官方介面僅稱 **「主動技能（Active Skills / アクティブスキル）」**，並在不可遺傳之種族專屬招式說明中標註「〇〇的專屬技能（`exclusive skill` / `専用スキル`）」，並無「遺傳技」或「無果實遺傳技」的官方專名。內部邏輯由 `DT_WazaDataTable.IgnoreRandomInherit` 與是否有對應 `SkillFruit` 道具決定（`v1.0.5` 計 11 項 `CanInherit && !HasSkillFruit`）。
- **台灣繁中社群一手證據**：
  - **巴哈姆特《幻獸帕魯》精華區**（[`https://forum.gamer.com.tw/G2.php?bsn=71458&parent=2&sn=162`](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=2&sn=162)）：討論以「輝耀彈（`RadiantBarrage`）」「超自爆（`SelfExplosion`）」等典型無果實可遺傳技為例，使用 **「技能繼承／遺傳技能」**（原文：`如果沒有特製蛋糕，一般配種情況下僅能遺傳一個技能；有了特製蛋糕，就能遺傳最多6個技能`）。台灣社群亦普遍沿用寶可夢術語稱 **「遺傳技」**（口語偶稱「蛋招」）。
- **國際英文社群一手證據**：
  - **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding) 與 [`https://palworld.wiki.gg/wiki/Active_Skills`](https://palworld.wiki.gg/wiki/Active_Skills)）：分別使用 **Passing Down Active Skills** 與 **inherit Active Skills**，並明確區分不可遺傳之 `Exclusive skills`。
  - **PalCalc**（[`https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)）：使用 **inherited attacks** / **non-inheritable attacks**（`IgnoreRandomInherit in DT_WazaDataTable`）。
  - 英文 `r/Palworld` 與配種攻略圈普遍稱 **Egg Move**，其中無技能果實版本常稱 **Egg-Only Move**（或 Breed-Only Move）。
- **日本社群一手證據**：
  - **GameWith**（[`https://gamewith.jp/palworld/434149`](https://gamewith.jp/palworld/434149)）以 **「スキル継承」** 標示；日本玩家社群普遍稱 **「技遺伝／遺伝技／タマゴ技」**。
- **詞彙選用建議**：維持 `GLOSSARY.md` 第二優先主流社群術語 **遺傳技（Egg Move）**，對 11 項 `CanInherit && !HasSkillFruit` 招式以描述性說法 **無果實遺傳技（Egg-Only Move）** 表達，避免自創詞「純蛋招」。

---

## 5. 應用技術書（`WorkSuitability_AddTicket_*`，應用技術書／工作書／Applied Work Suitability Handbooks／応用本）

- **官方文本狀態（已由實機 `data/palworld/l10n/{zh-Hant,en,ja}.json` 與 PalDB 證實）**：
  - 官方在三個語系均為 **12 本獨立道具**，**繁中官方並無總稱**，且繁中個別名稱**未含「應用」二字**：
    - `zh-Hant`：`點火學Ⅰ`、`灌溉學Ⅰ`、`播種學Ⅰ`、`發電學Ⅰ`、`手工學Ⅰ`、`採集學Ⅰ`、`伐木學Ⅰ`、`挖礦學Ⅰ`、`製藥學Ⅰ`、`冷卻學Ⅰ`、`運輸學Ⅰ`、`牧場學Ⅰ`（見 [`https://paldb.cc/tw/Applied_Kindling_Handbook_I`](https://paldb.cc/tw/Applied_Kindling_Handbook_I)、[`https://paldb.cc/tw/Applied_Ranching_Handbook_I`](https://paldb.cc/tw/Applied_Ranching_Handbook_I)）。
    - `en`：一律為 `Applied <Work> Handbook I`（如 `Applied Kindling Handbook I`、`Applied Ranching Handbook I`）。
    - `ja`：一律為 `応用<作業>学Ⅰ`（如 `応用火おこし学Ⅰ`、`応用牧場学Ⅰ`）。
  - **易混淆官方名詞區隔**：官方另存在增加科技點的 `TechnologyBook_G1` / `G2`（`zh-Hant`：**高等技術書籍**／**革新技術書籍**；`ja`：**高度な技術書**／**革新的な技術書**），不可混為一談。
- **台灣繁中社群一手證據**：
  - 台灣社群受英日文前綴 `Applied` / `応用` 影響，主流正式統稱為 **「應用技術書」**；巴哈姆特精華區攻略（[`https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=103`](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=103)）亦高頻簡稱為 **「工作書」**（標題：`【攻略】大工作書時代，為什麼冰箱該選擇喵斯特，而不是選擇喚冬獸?`），口語亦見「適應性書／職業書」。
- **國際英文社群一手證據**：
  - **Palworld Official Wiki** 設有專屬統稱頁面 [`https://palworld.wiki.gg/wiki/Applied_Work_Suitability_Handbook`](https://palworld.wiki.gg/wiki/Applied_Work_Suitability_Handbook)，定義為 **Applied Work Suitability Handbooks**（英文玩家亦常稱 `Applied Technique Books`）。
- **日本社群一手證據**：
  - **GameWith** 設有專頁 [`https://gamewith.jp/palworld/572078`](https://gamewith.jp/palworld/572078)（標題：`【パルワールド】応用本の効率的な集め方`），全程以 **「応用本」** 作為主流統稱（正式全稱亦作「応用技術書」）。
- **詞彙選用建議**：維持第二優先主流社群統稱 **應用技術書**（英文建議採官方 Wiki 專頁名 **Applied Work Suitability Handbooks**，括號附註 Applied Technique Handbooks；備註台灣社群常簡稱「工作書」、日文稱「応用本」）。單本道具呈現時一律嚴格使用官方繁中原文「〇〇學Ⅰ」。

---

## 6. 亞種（`ZukanIndexSuffix = "B"`，亞種／Subspecies／亜種）——【確認為官方原文術語】

- **官方文本狀態（雙重一手實證，屬第一優先「官方原文術語」）**：
  1. **實機 Dedicated Server 解包文本（`data/palworld/l10n/{zh-Hant,en,ja}.json`）**：
     - `pals.HadesBird_Electric.description`（雷鳴鳥圖鑑說明）：
       - `zh-Hant`：「*雖被分類為雷冥鳥的**亞種**，但是也有學說稱、實際應該是雷鳴鳥被來自地獄的雷電擊中，變異成了雷冥鳥。*」
       - `en`：「*While considered a **subspecies** of Helzephyr...*」
       - `ja`：「*ヘルガルダの**亜種**とされているが…*」
     - `zh-Hant.json` 中另有 **25 條專屬主動技能說明**明確使用「亞種」（如 `炎魔羊及亞種的專屬技能`、`冥鎧蠍及亞種的專屬技能`、`精靈龍及亞種的專屬技能`等，合計 26 處）。
  2. **遊戲內官方《生存指南（Survival Guide）》專屬條目**：
     - 繁體中文（[`https://paldb.cc/tw/Pal_Subspecies`](https://paldb.cc/tw/Pal_Subspecies)）：標題 **「帕魯的亞種」**，原文：「*根據觀察發現，有一部分帕魯為了適應棲息地的環境而發展出了不同的形態，這類形態被稱為「**亞種**」。亞種擁有與**原種**不同的屬性，且其素質也會稍微高出一些。此外，在為帕魯進行配種時部分組合也可能會生出亞種。*」
     - 英文（[`https://paldb.cc/en/Pal_Subspecies`](https://paldb.cc/en/Pal_Subspecies)）：標題 **Pal Subspecies**，原文：「*Some Pals have been known to adapt to their environment deviating from their species to become a **subspecies**.*」
     - 日文（[`https://paldb.cc/ja/Pal_Subspecies`](https://paldb.cc/ja/Pal_Subspecies)）：標題 **パルの亜種**，原文：「*一部のパルは、生息先の環境に適応し「**亜種**」という別の姿になることが観測されています。*」
- **社群一手對應**：
  - **Palworld Official Wiki**：[`https://palworld.wiki.gg/wiki/Palpedia`](https://palworld.wiki.gg/wiki/Palpedia)（`==Pal Subspecies==`）與 [`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding)（`====Subspecies Breeding====`）皆完全對齊官方術語 **Subspecies**（英文玩家口語亦偶稱 `Elemental Variant`，但非官方名詞）。
  - **GameWith**（[`https://gamewith.jp/palworld/434767`](https://gamewith.jp/palworld/434767)）與 **神ゲー攻略**（[`https://kamigame.jp/palworld/page/302113014209904243.html`](https://kamigame.jp/palworld/page/302113014209904243.html)）：皆稱 **「亜種（亜種パル）」**，GameWith 並特別澄清 `図鑑No.の末尾に「B」が付いている` 且「色違い」僅為玩家誤稱。
- **詞彙選用建議**：**正式補錄至 `GLOSSARY.md`「一、官方原文術語（第一優先）」**，定名為 **亞種（Subspecies）**（並於說明附上官方對基礎型態的稱呼 **「原種」**；`_Avoid_: 變種、異色種、Elemental Variant`）。

---

## 7. 突襲頭目（`DT_PalRaidBoss`，突襲頭目／襲擊頭目／討伐頭目／Raid Boss／レイドボス）

- **官方文本狀態**：
  - 經檢索 `data/palworld/l10n/{zh-Hant,en,ja}.json` 與 [`https://paldb.cc/tw/Summoning_Altar`](https://paldb.cc/tw/Summoning_Altar)，官方已正式命名相關建築為 **「召喚的祭壇（Summoning Altar / 召喚の祭壇）」**、召喚道具為 **「〇〇的石板（Slab / 石板）」**；惟石板道具說明僅稱「*只要將其獻給「召喚的祭壇」，就能召喚強大的帕魯*」，**遊戲內並未於繁中文字表為此類頭目定出統一中文分類名**（內部表為 `DT_PalRaidBoss`、`IsRaidBoss`）。
- **台灣繁中社群一手證據**：
  - **巴哈姆特《幻獸帕魯》精華區**（[`https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147`](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147)）：將透過召喚的祭壇觸發的團體據點戰明確稱為 **「突襲作戰／突襲戰」**，並特別區分其與「討伐證明」（野外通緝犯／頭目獎勵）之差異。台灣社群亦普遍稱此類頭目為 **「突襲頭目」**（口語俗稱「石板王」；部分攻略亦稱「討伐頭目」或「團體戰頭目」，但「討伐頭目」易與官方「討伐證明」系統混淆）。
  - **PalDB 帕魯編年史繁中站**（[`https://paldb.cc/tw/Raid`](https://paldb.cc/tw/Raid)）：於 `Raid` 頁面同時收錄「一般襲擊（據點入侵）」與「Summoning Altar 頭目」，故標題稱 **「襲擊頭目」**（註：較容易與一般據點入侵事件「襲擊」混同）。
- **國際英文社群一手證據**：
  - **Palworld Official Wiki** 設有專屬條目 [`https://palworld.wiki.gg/wiki/Raid_Bosses`](https://palworld.wiki.gg/wiki/Raid_Bosses) 與總覽頁 [`https://palworld.wiki.gg/wiki/Bosses`](https://palworld.wiki.gg/wiki/Bosses)（[`https://palworld.wiki.gg/wiki/Summoning_Altar`](https://palworld.wiki.gg/wiki/Summoning_Altar) 亦同步引用），100% 統一使用 **Raid Boss（Raid Bosses）**，明確並列於五大頭目類型之一（Alpha Pals / Predator Pals / Bounty Targets / Faction Leaders / Raid Bosses）。
- **日本社群一手證據**：
  - **GameWith**（[`https://gamewith.jp/palworld/444084`](https://gamewith.jp/palworld/444084) 等六大頭目專頁）與 **神ゲー攻略**（[`https://kamigame.jp/palworld/page/310673852411710901.html`](https://kamigame.jp/palworld/page/310673852411710901.html)）100% 統一稱 **「レイドボス」**。
- **詞彙選用建議**：列入 `GLOSSARY.md` 第二優先主流社群術語，推薦定名為 **突襲頭目（Raid Boss）**（對應巴哈精華區「突襲戰」、英文 `Raid Boss`、日文「レイドボス」，並避開易與官方「討伐證明」或據點「襲擊」混淆之「討伐頭目／襲擊頭目」，於說明備註 PalDB 稱「襲擊頭目」、俗稱「石板王」）。同時建議將官方建築 **召喚的祭壇（Summoning Altar）** 補入第一優先官方詞彙。

---

## 8. 延伸核心概念查證（配種限定／牧場產出／被動品級／潛力值 vs 個體值）

### 8.1 配種限定（`breeding_only`）
- **官方文本狀態**：遊戲無獨立介面標籤，屬綜合 `DT_PalWildSpawner` 與配種表推導之取得狀態（對應 Ticket 03b `acquisition` 之 `breeding_only` 標籤）。
- **社群一手證據**：
  - 英文 **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Breeding`](https://palworld.wiki.gg/wiki/Breeding)）描述為 `can only be bred`（對應 `Same-Species Breeding` 與 `Subspecies Breeding`）。
  - 日本 **神ゲー攻略** 設有專頁 [`https://kamigame.jp/palworld/page/302113014209904243.html`](https://kamigame.jp/palworld/page/302113014209904243.html)，標題明確稱為 **「配合限定パル」**。
  - 台灣繁中社群普遍稱 **「配種限定」**（或「純配種取得」）。
- **建議**：列入第二優先社群術語或取得來源標籤譯名：**配種限定（Breeding-Only）**。

### 8.2 家畜牧場產出（Ranch Drops）
- **官方文本狀態**：建築官方原文為 **「家畜牧場（Ranch / 家畜牧場）」**，對應工作適應性官方原文為 **「牧場（Farming / 牧場）」**（實機 `data/palworld/l10n/` 與 [`https://paldb.cc/tw/Ranch`](https://paldb.cc/tw/Ranch)、[`https://paldb.cc/tw/Farming`](https://paldb.cc/tw/Farming) 驗證）。
- **社群一手證據**：
  - 英文 **Palworld Official Wiki**（[`https://palworld.wiki.gg/wiki/Ranch`](https://palworld.wiki.gg/wiki/Ranch)、[`https://palworld.wiki.gg/wiki/Farming`](https://palworld.wiki.gg/wiki/Farming)）使用 **Ranch Drops**（`grazing` / `Drops`）。
  - 日本 **GameWith**（[`https://gamewith.jp/palworld/433579`](https://gamewith.jp/palworld/433579)、[`https://gamewith.jp/palworld/434710`](https://gamewith.jp/palworld/434710)）與 **神ゲー攻略**（[`https://kamigame.jp/palworld/page/299792035190204857.html`](https://kamigame.jp/palworld/page/299792035190204857.html)）稱 **「牧場適性／家畜牧場ドロップ」**。
  - 台灣社群稱 **「牧場產出」**（或「家畜牧場產出／放牧產出」）。
- **建議**：直接沿用官方原文組合作 **家畜牧場產出**（簡稱「牧場產出」，英文 **Ranch Drops**），無需另立社群名詞。

### 8.3 被動技能品級分層（白／金／彩虹／世界樹詞條）
- **官方文本狀態**：
  - 實機資料表以整數 `Rank`（`-3` 至 `5`）控制底色與箭頭圖示（`T_icon_skillstatus_rank_arrow_*`），繁中遊戲文字表**未定義**「白／金／彩虹詞條」等中文品級名詞。
  - 惟官方英文更新日誌（Patch `0.4.11.0`，載於 [`https://palworld.wiki.gg/wiki/Passive_Skills`](https://palworld.wiki.gg/wiki/Passive_Skills)）曾明文稱 `Rank 4` 為 **"rainbow" tier**（`Added a new "rainbow" tier for Passive Skills`）；而 `Rank 5` 的 7 項頂階被動皆於官方中文說明內建 **「世界樹區域的樹木/礦石不會因接近而消失」** 詞句（`data/palworld/l10n/zh-Hant.json` 共 27 處含「世界樹」），英文 Wiki 同頁稱之為 **World Tree Passives**，PalDB（[`https://paldb.cc/tw/Passive_Skills`](https://paldb.cc/tw/Passive_Skills)）則於 DOM 標記 `passive_banner_rank5`（tooltip：`World Tree`）與 `passive_banner_rank4`（突變被動附 `Mutation` 圖示）。
- **社群一手證據**：
  - 台灣社群（巴哈姆特、攻略文）普遍依底色與來源區分為 **紅詞條（負面，Rank -3~-1）／白詞條（普通，Rank 1~2）／金詞條（金色，Rank 3）／彩虹詞條（Rank 4）／世界樹詞條（Rank 5）**。
  - 日本 **GameWith**（[`https://gamewith.jp/palworld/433960`](https://gamewith.jp/palworld/433960)、[`https://gamewith.jp/palworld/434772`](https://gamewith.jp/palworld/434772)）與 **神ゲー攻略**（[`https://kamigame.jp/palworld/page/299958395463542218.html`](https://kamigame.jp/palworld/page/299958395463542218.html)）以星級／色枠（白・金・虹・世界樹パッシブ）分類。
- **建議**：UI 顯示與篩選器以「被動品級（Rank）」為主軸，並容許以 **彩虹（Rainbow）** 與 **世界樹（World Tree）** 作為次級分類標籤（附註白／金為社群依底色之通稱）。

### 8.4 潛力值（官方）vs 個體值／IV（社群）
- **官方文本狀態（第一優先官方原文，無爭議）**：
  - **繁體中文**：實機 `data/palworld/l10n/zh-Hant.json`（三種樹果 `Fruit_hp_01` / `Fruit_attack_01` / `Fruit__defense_01`、`Cake02`、`Cake04`、`KingSunfish` 夥伴技能）與 [`https://paldb.cc/tw/Ability_Glasses`](https://paldb.cc/tw/Ability_Glasses)（伯樂眼鏡說明：`將以百分制顯示生命值、攻擊及防禦的潛力值`）100% 統一使用 **「潛力值」**。
  - **日文**：實機 `ja.json` 統一使用 **「才能」**（如 `才能メガネ`、`才能の実`、`パルの「HP」の才能を少し増加させる`）。
  - **英文**：[`https://palworld.wiki.gg/wiki/Pal_Stats`](https://palworld.wiki.gg/wiki/Pal_Stats) 與 [`https://palworld.wiki.gg/wiki/Ability_Glasses`](https://palworld.wiki.gg/wiki/Ability_Glasses) 記載官方介面用詞為 **Potential**（資料表與蛋糕說明亦稱 **Talent**）。
- **社群一手證據（為何需保留搜尋同義詞）**：
  - 繁中：**PalDB** 站內工具頁直接命名為 [`https://paldb.cc/tw/Iv_Calc`](https://paldb.cc/tw/Iv_Calc)（`Independent Variable Calc`）與 [`https://paldb.cc/tw/Pal_Calc`](https://paldb.cc/tw/Pal_Calc)（`HP IV / ShotAttack IV / Defense IV`），[`https://paldb.cc/tw/Breeding_Farm`](https://paldb.cc/tw/Breeding_Farm) 內文亦寫「個體值」；巴哈姆特精華區 [`https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147`](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147) 則已對齊官方寫作 **「潛力值」**。
  - 英文：**PalCalc**（[`https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md)）主用 **IVs** 並註明 `called talents in the game data`；**Wiki**（[`https://palworld.wiki.gg/wiki/Pal_Stats`](https://palworld.wiki.gg/wiki/Pal_Stats)）並列三詞：`Talent, also known as Potential or IV`。
  - 日文：**GameWith**（[`https://gamewith.jp/palworld/437072`](https://gamewith.jp/palworld/437072)）採官方與社群並陳寫作 **「才能(個体値)」**；**神ゲー攻略**（[`https://kamigame.jp/palworld/page/302695436739702342.html`](https://kamigame.jp/palworld/page/302695436739702342.html)）以 **「個体値」** 為主。
- **建議**：`GLOSSARY.md` 維持第一優先官方原文 **潛力值（Potential）**，介面呈現一律用「潛力值」，僅於搜尋／說明備註支援社群別稱「個體值／IV」。

---

## 9. 經實測驗證之正規一手來源清單（Canonical URLs）

> 以下全部外部連結均於 **2026-11-23** 透過實測存取驗證（`palworld.wiki.gg` 透過官方 MediaWiki API 實測確認頁面與原文；`paldb.cc`、`github.com`、`forum.gamer.com.tw`、`gamewith.jp`、`kamigame.jp` 全數實測 HTTP 200）。

### 9.1 實機官方資料表與《生存指南》鏡像
- 本專案實機解包三語本地化檔（Steam Dedicated Server Build `25247047`）：
  - [`data/palworld/l10n/zh-Hant.json`](file:///h:/TsukiTools/Pal-Breeding-Tool/data/palworld/l10n/zh-Hant.json)
  - [`data/palworld/l10n/en.json`](file:///h:/TsukiTools/Pal-Breeding-Tool/data/palworld/l10n/en.json)
  - [`data/palworld/l10n/ja.json`](file:///h:/TsukiTools/Pal-Breeding-Tool/data/palworld/l10n/ja.json)
- 官方《生存指南》三語對照（PalDB 鏡像）：
  - 帕魯的亞種（三語）：https://paldb.cc/tw/Pal_Subspecies ｜ https://paldb.cc/en/Pal_Subspecies ｜ https://paldb.cc/ja/Pal_Subspecies
  - 帕魯配種牧場（三語）：https://paldb.cc/tw/Pal_Breeding_Farm ｜ https://paldb.cc/en/Pal_Breeding_Farm ｜ https://paldb.cc/ja/Pal_Breeding_Farm
  - 幸運帕魯（三語）：https://paldb.cc/tw/Lucky_Pals ｜ https://paldb.cc/en/Lucky_Pals ｜ https://paldb.cc/ja/Lucky_Pals

### 9.2 台灣繁體中文社群（PalDB 繁中站 & 巴哈姆特精華區）
- PalDB 配種牧場與配種演算法（`繁殖力`、`IndexOrder`、`特殊配種組合`、`CombiRank`）：https://paldb.cc/tw/Breeding_Farm
- PalDB 配種計算機：https://paldb.cc/tw/Breed
- PalDB 襲擊／召喚祭壇頭目：https://paldb.cc/tw/Raid
- PalDB 召喚的祭壇：https://paldb.cc/tw/Summoning_Altar
- PalDB 應用技術書（點火學Ⅰ／牧場學Ⅰ）：https://paldb.cc/tw/Applied_Kindling_Handbook_I ｜ https://paldb.cc/tw/Applied_Ranching_Handbook_I
- PalDB 家畜牧場與牧場工作適應性：https://paldb.cc/tw/Ranch ｜ https://paldb.cc/tw/Farming
- PalDB 被動技能與主動技能：https://paldb.cc/tw/Passive_Skills ｜ https://paldb.cc/tw/Active_Skills
- PalDB 伯樂眼鏡、潛力／IV 計算機：https://paldb.cc/tw/Ability_Glasses ｜ https://paldb.cc/tw/Iv_Calc ｜ https://paldb.cc/tw/Pal_Calc
- 巴哈姆特《幻獸帕魯》精華區 — 配種全攻略（`配種值 / CombiRank`）：https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=87
- 巴哈姆特《幻獸帕魯》精華區 — 技能繼承問題（主動技遺傳與特製蛋糕）：https://forum.gamer.com.tw/G2.php?bsn=71458&parent=2&sn=162
- 巴哈姆特《幻獸帕魯》精華區 — 帕魯培育教學（`突襲作戰`、`潛力值`）：https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147
- 巴哈姆特《幻獸帕魯》精華區 — 大工作書時代（`工作書`）：https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=103
- 巴哈姆特《幻獸帕魯》精華區 — 配種計算工具介紹：https://forum.gamer.com.tw/G2.php?bsn=71458&parent=106&sn=107

### 9.3 國際英文社群（Palworld Official Wiki & PalCalc）
- PalCalc 配種機制逆向工程（`v1.0.5.102999`）：https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md
- PalCalc 配種演算法實作原始碼：https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs
- PalCalc `v1.0.5.102999` 實證佐證檔：https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md
- Palworld Official Wiki — 配種機制（`Breeding Rank`、`Unique Breeding Combos`、`Subspecies Breeding`、`Passing Down Active Skills`）：https://palworld.wiki.gg/wiki/Breeding
- Palworld Official Wiki — 帕魯圖鑑（`Pal Subspecies`）：https://palworld.wiki.gg/wiki/Palpedia
- Palworld Official Wiki — 應用工作適應性手冊總頁：https://palworld.wiki.gg/wiki/Applied_Work_Suitability_Handbook
- Palworld Official Wiki — 突襲頭目與頭目分類：https://palworld.wiki.gg/wiki/Raid_Bosses ｜ https://palworld.wiki.gg/wiki/Bosses ｜ https://palworld.wiki.gg/wiki/Summoning_Altar
- Palworld Official Wiki — 被動技能（`rainbow` tier、`World Tree Passives`）與主動技能：https://palworld.wiki.gg/wiki/Passive_Skills ｜ https://palworld.wiki.gg/wiki/Active_Skills
- Palworld Official Wiki — 能力值／潛力值（`Talent / Potential / IV`）與伯樂眼鏡：https://palworld.wiki.gg/wiki/Pal_Stats ｜ https://palworld.wiki.gg/wiki/Ability_Glasses
- Palworld Official Wiki — 家畜牧場與牧場工作適應性：https://palworld.wiki.gg/wiki/Ranch ｜ https://palworld.wiki.gg/wiki/Farming

### 9.4 日本社群（GameWith & 神ゲー攻略 KamiGame）
- GameWith 全パル配合表・スキル継承検索ツール：https://gamewith.jp/palworld/434149
- GameWith 配合のやり方とスキル厳選（`特殊配合`）：https://gamewith.jp/palworld/434771
- GameWith パッシブスキル一覧與配合厳選（世界樹・高階詞條）：https://gamewith.jp/palworld/433960 ｜ https://gamewith.jp/palworld/434772
- GameWith 応用本の効率的な集め方（`応用本`）：https://gamewith.jp/palworld/572078
- GameWith 色違い一覧｜色違いの亜種パル（`亜種`）：https://gamewith.jp/palworld/434767
- GameWith 才能(個体値)厳選のやり方（`才能(個体値)`）：https://gamewith.jp/palworld/437072
- GameWith 牧場適性のパル一覧與家畜牧場：https://gamewith.jp/palworld/433579 ｜ https://gamewith.jp/palworld/434710
- GameWith レイドボス攻略代表頁（ベラノワール）：https://gamewith.jp/palworld/444084
- 神ゲー攻略 配合のやり方（`特殊配合`、`個体値`）：https://kamigame.jp/palworld/page/301516864176009136.html
- 神ゲー攻略 配合限定パルと特殊配合のパル一覧（`配合限定`、`特殊配合`、`亜種`）：https://kamigame.jp/palworld/page/302113014209904243.html
- 神ゲー攻略 個体値の仕様と確認方法：https://kamigame.jp/palworld/page/302695436739702342.html
- 神ゲー攻略 レイドボスの召喚方法と攻略（`レイドボス`）：https://kamigame.jp/palworld/page/310673852411710901.html
- 神ゲー攻略 おすすめパッシブとスキル効果一覧：https://kamigame.jp/palworld/page/299958395463542218.html
- 神ゲー攻略 牧場適性のパル一覧：https://kamigame.jp/palworld/page/299792035190204857.html
