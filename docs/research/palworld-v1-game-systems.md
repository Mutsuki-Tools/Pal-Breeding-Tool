# 《幻獸帕魯（Palworld）》v1.0 正式版內部遊戲系統一手查證報告

- **查證日期**：2026-11-22
- **對應遊戲版本**：Palworld 正式版 `v1.0.5`（含 `v1.0.5.102999` 執行檔逆向分析與資料表快照；涵蓋 Sakurajima、Feybreak、Tides of Terraria、Home Sweet Home 與 v1.0 世界樹更新）
- **報告用途**：作為本專案（帕魯配種工具與圖鑑系統）後續資料模型（Domain Modeling）、多維度篩選器、模糊搜尋與智慧決策提示的設計依據。
- **一手資料來源**：
  - [`tylercamp/palcalc`](https://github.com/tylercamp/palcalc)（`PalCalc.Model/db.json` DB v28、`PALWORLD-BREEDING-MECHANICS.md`、`docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md`）
  - [`oMaN-Rod/palworld-save-pal`](https://github.com/oMaN-Rod/palworld-save-pal)（`data/json/pals.json`、`data/json/l10n/zh-Hant/*.json` — 僅作欄位與官方繁中譯名交叉查證）
  - [`palsphere/palsphere-data`](https://github.com/palsphere/palsphere-data)（`data/species.json`、`data/breeding-unique.json`）
  - [`palworld.wiki.gg` Cargo API](https://palworld.wiki.gg/api.php?action=cargotables&format=json)（`Pal`、`PalBreeding`、`PalPartnerSkill`、`DropDefeat` 等資料表）
  - [`paldb.cc/tw/`](https://paldb.cc/tw/)（繁體中文解包資料庫交叉驗證）

---

## 0. 重大一手查證勘誤（與 Early Access 常識／二手攻略的關鍵差異）

在進入各系統細節前，以下 **6 項經一手解包與反組譯證實的重大校正**，直接影響本工具的資料結構與 UI 設計，務必優先納入共識：

1. **被動技能格數上限在 v1.0 仍為 4 格（非 6 格）**：部分二手攻略誤傳「特製蛋糕（`Cake05`）可讓子代繼承最多 6 項被動」；經 `v1.0.5.102999` 程式碼反組譯證實，`Cake05` 的真實參數為 `PassiveInheritCountOverride = 4`（目標繼承 4 項被動）與 `bInheritAllActiveSkills = true`（繼承雙親所有合法已裝備主動技；因每親最多裝備 3 招，故合計最多繼承 **6 個主動技能**，而非 6 個被動）。
2. **工作適應性等級已由舊版 1–5 擴張至「自然最高 Lv 8、培育總上限 Lv 10」**：`db.json` 與 `pals.json` 實測顯示，v1.0.5 共有 98 隻帕魯具備 Lv 5 以上基礎工作適應性，自然最高已達 **Lv 8**（如 墨羅娜 手工 8、燎火舞伶 生火 8、波魯傑克斯 發電 8 等）；搭配濃縮與應用技術書可推升至 **Lv 10**。篩選器切勿再寫死 `1–5` 級！
3. **帕魯手術台（`Pal_Surgery_Table`）為科技 Lv 38 解鎖，且「傳說／討伐限定」被動無法植入**：一手 `db.json` 與 `paldb.cc/tw/Pal_Surgery_Table` 一致證實支援手術的被動共 **54 項**（19 內建免費解鎖 + 14 永久植入體 + 21 耗材植入體）。二手文章聲稱耗材植入體可植入 `Legend`（傳說）與討伐限定被動，但一手資料證實 **`Legend`（傳說）、`Witch`（魔女）、`Invader`（侵略者）、`EternalFlame`（永炎）、`Salvation`（救世主）、`Nushi`（湖之主）、`Rare`（稀有）皆為 `SupportsSurgery: false`**，依然必須透過配種遺傳取得。
4. **濃縮（Condensation）總需求已由 116 隻大幅降至 48 隻**：v1.0 滿 4 星濃縮改為 `4 + 8 + 12 + 24 = 48` 隻祭品（含本體共 49 隻）。
5. **食量（`FoodAmount` / `MaxFullStomach`）存在上游資料源落差**：`tylercamp/palcalc` 與 `oMaN-Rod/palworld-save-pal` 反映 `v1.0.5` 調整後的新食量（如阿努比斯 `FoodAmount = 8, MaxFullStomach = 540`），而 `palsphere-data` 部分仍保留舊值（`6 / 400`）。ETL 合併時食量欄位應以 `palcalc` 或官方解包為主。
6. **帕魯總數口徑與亞種後綴**：圖鑑正式登錄（`isInPaldeck`）共 **288 隻**（203 基礎 + 85 隻 `B` 亞種，**目前尚無 `C` 後綴**），但含未登錄聯動／特殊變體之可遊玩物種在 `palcalc` 為 **299 隻**、`wiki.gg` 為 **302 筆**、`palsphere` 為 **333 筆**。系統主鍵必須統一採用遊戲 `InternalName`，不可用圖鑑編號。

---

## 1. 帕魯基礎屬性與生態分類（Pal Identity & Ecology）

### 1.1 九大元素屬性、內部鍵名與克制關係

依據 `tylercamp/palcalc` (`db.json`) 與 `oMaN-Rod/palworld-save-pal` (`l10n/zh-Hant/elements.json`)，遊戲共有 **9 大元素屬性**，每隻帕魯可擁有 1 至 2 個屬性（`palsphere-data` 統計：單屬性 229 種、雙屬性 93 種；另有 11 筆非戰鬥／特殊實體為 0 屬性）：

| 內部鍵名 (`InternalName`) | 官方繁體中文 (`zh-Hant`) | 英文名 (`en`) | 克制對象（2x 傷害） | 被克制對象（0.5x 抗性／受 2x 傷） | 對應帕魯蛋名稱（`zh-Hant`） |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `Normal` | 無屬性 | Neutral | 無 | 暗屬性 (`Dark`) | 平凡帕魯蛋 (`PalEgg_Normal`) |
| `Fire` | 火屬性 | Fire | 草屬性 (`Leaf`)、冰屬性 (`Ice`) | 水屬性 (`Water`) | 火熱帕魯蛋 (`PalEgg_Fire`) |
| `Water` | 水屬性 | Water | 火屬性 (`Fire`) | 雷屬性 (`Electricity`) | 潤澤帕魯蛋 (`PalEgg_Water`) |
| `Leaf` | 草屬性 | Grass | 地屬性 (`Earth`) | 火屬性 (`Fire`) | 新綠帕魯蛋 (`PalEgg_Leaf`) |
| `Electricity` | 雷屬性 | Electric | 水屬性 (`Water`) | 地屬性 (`Earth`) | 電氣帕魯蛋 (`PalEgg_Electricity`) |
| `Ice` | 冰屬性 | Ice | 龍屬性 (`Dragon`) | 火屬性 (`Fire`) | 冰冷帕魯蛋 (`PalEgg_Ice`) |
| `Earth` | 地屬性 | Ground | 雷屬性 (`Electricity`) | 草屬性 (`Leaf`) | 粗糙帕魯蛋 (`PalEgg_Earth`) |
| `Dark` | 暗屬性 | Dark | 無屬性 (`Normal`) | 龍屬性 (`Dragon`) | 暗黑帕魯蛋 (`PalEgg_Dark`) |
| `Dragon` | 龍屬性 | Dragon | 暗屬性 (`Dark`) | 冰屬性 (`Ice`) | 龍息帕魯蛋 (`PalEgg_Dragon`) |

> **工程提醒**：火屬性是唯一同時克制兩種屬性（草、冰）的屬性；雙屬性帕魯的屬性相剋為兩屬性倍率相乘（例如火＋暗面對水或龍皆有對應弱點／抵消計算）。資料模型中應以 `elements: ElementId[]`（長度 1–2）儲存，並將 `ElementId` 對齊遊戲內部鍵名（如 `Leaf`、`Earth`、`Electricity`、`Normal`），避免與英文顯示名（Grass/Ground/Electric/Neutral）混用。

### 1.2 亞種命名與識別規則

- **圖鑑後綴（`ZukanIndexSuffix`）**：`palsphere-data` (`v1.0.5`) 實測顯示，所有亞種後綴目前**僅有 `""`（基礎種，248 筆）與 `"B"`（亞種，85 筆）**，**尚無 `C` 後綴**。
- **內部命名慣例**：亞種在 `InternalName` 通常以 `_<Element>` 結尾（例如 `Umihebi_Fire` 騰炎龍、`IceHorse_Dark` 喚夜獸、`Kirin_Ice` 凌角馬、`LilyQueen_Dark` 黑月女王）。
- **特殊外觀／事件變體例外**：少數特殊外觀變體（例如花冠葉泥泥）雖不佔獨立 `C` 後綴，但擁有獨立 `InternalName` 與獨立配種行為（如雙花冠葉泥泥一般繁殖會產出普通葉泥泥，見 `PALWORLD-BREEDING-MECHANICS.md`）。因此**唯一主鍵必須是 `InternalName`**，`paldexNumber` 與 `paldexSuffix` 僅作顯示與排序用。

### 1.3 生態與基礎屬性欄位（`v1.0.5` 實測分布）

依據 `tylercamp/palcalc` (`db.json`，299 隻可遊玩帕魯) 與 `oMaN-Rod/palworld-save-pal` (`l10n/zh-Hant/items.json`)：

| 屬性欄位 | 實測值域與分布 (`v1.0.5`) | 遊戲意義與工具篩選價值 |
| :--- | :--- | :--- |
| **夜行性 (`Nocturnal`)** | `true`：73 隻 / `false`：226 隻 | 天生夜間不睡覺持續工作（多數暗屬性與部分特殊帕魯）；省去 1 個「不眠／吸血鬼」被動格，是**據點打工人極高頻篩選條件**。 |
| **體型 (`Size`)** | `XS` (55)、`S` (63)、`M` (86)、`L` (68)、`XL` (27) | 影響據點尋路卡點機率、建築門寬適應度與閃避受擊面積；玩家常刻意篩選 `XS`/`S`/`M` 體型的高等打工人避免卡據點。 |
| **食量 (`FoodAmount`)** | 整數 `1`–`9`（平均分布於 1–9，對應 `MaxFullStomach` 約 `100`–`600`） | 決定據點糧食消耗與進食頻率；**注意資料源一致性**（以 `palcalc` / `save-pal` 之 v1.0.5 新值為準，勿混用 `palsphere` 舊值）。 |
| **稀有度 (`Rarity`)** | `1`–`10` 與 `20`（`1`–`10` 共 291 隻；`20` 共 8 隻為頂階傳說／世界樹級） | 影響帕魯蛋尺寸分類、販售基礎價格與圖鑑排序。 |
| **擊敗掉落物 (`DropDefeat`)** | 由 `palworld.wiki.gg` Cargo API `DropDefeat` 表提供（`itemName`, `chance`, `minQty`, `maxQty`） | 用於反查「某素材（如帕魯體液、古代文明零件、巨大帕魯之魂）可擊敗／肢解哪些帕魯農取」，搭配新被動「慷慨就義（掉落量 +100%）」具高實戰價值。 |
| **蛋的種類與大小 (`PalEgg`)** | **11 種蛋型**（9 大屬性蛋 + `PalEgg_MutationPal` 突變帕魯蛋 + `PalEgg_WorldTree` 不祥帕魯蛋）× **5 階內部等級 `01`–`05`**（對應 UI **3 種體積**：`01`/`02` 普通、`03`/`04` 大型、`05` 巨大） | 影響孵化器所需時間與適溫環境；`palworld.wiki.gg` `PalBreeding.palEgg` 提供每隻帕魯對應的英文蛋種與體積（如 `Huge Rocky Egg`）。 |

---

## 2. 工作適應性系統（Work Suitability）

### 2.1 全部 12 項工作適應性對照表（附內部鍵名與 v1.0.5 實測）

> **內部鍵名差異提醒**：遊戲原始 enum（`oMaN-Rod/palworld-save-pal`）與 `tylercamp/palcalc` 的鍵名略有不同；此外遊戲內部存在第 13 個鍵 `OilExtraction`（原油提取），但在 `v1.0.5` 所有帕魯數值皆為 `0`（實際原油開採仍依賴原油提煉機與發電帕魯），UI 篩選應僅呈現 **12 項實裝適應性**。

| 遊戲原始鍵名 (`EPalWorkSuitability`) | `palcalc` 鍵名 | 官方繁體中文 (`zh-Hant`) | 應用技術書官方譯名 (`WorkSuitability_AddTicket_*`) | v1.0.5 自然最高等級 | 具備帕魯數 (`db.json`) |
| :--- | :--- | :--- | :--- | :---: | :---: |
| `EmitFlame` | `Kindling` | 生火 | 點火學Ⅰ | **8** | 44 |
| `Watering` | `Watering` | 澆水 | 灌溉學Ⅰ | **8** | 46 |
| `Seeding` | `Planting` | 播種 | 播種學Ⅰ | **8** | 46 |
| `GenerateElectricity` | `GenerateElectricity` | 發電 | 發電學Ⅰ | **8** | 25 |
| `Handcraft` | `Handiwork` | 手工作業 | 手工學Ⅰ | **8** | 109 |
| `Collection` | `Gathering` | 採集 | 採集學Ⅰ | **8** | 111 |
| `Deforest` | `Lumbering` | 採伐 | 伐木學Ⅰ | **8** | 64 |
| `Mining` | `Mining` | 挖掘 | 挖礦學Ⅰ | **8** | 57 |
| `ProductMedicine` | `MedicineProduction` | 製藥 | 製藥學Ⅰ | **8** | 43 |
| `Cool` | `Cooling` | 冷卻 | 冷卻學Ⅰ | **8** | 38 |
| `Transport` | `Transporting` | 搬運 | 運輸學Ⅰ | **7** | 148 |
| `MonsterFarm` | `Farming` | 牧場 | 牧場學Ⅰ | **4** | 29 |

*自然滿級（Lv 8）代表帕魯舉例*：燎火舞伶（生火 8）、霄龍（澆水 8）、夜蔓爵（播種 8）、波魯傑克斯（發電 8）、墨羅娜（手工作業 8）、空渦龍（採集 8）、織夜鹿（採伐 8）、磐甲龍（挖掘 8）、暮塵蛾（製藥 8）、霜牙王（冷卻 8）；搬運自然最高為 泰鋒／丹烽（Lv 7）。

### 2.2 濃縮、應用技術書與最終上限規則

- **最終上限（Lv 10）**：Palworld v1.0 將個體工作適應性上限從早期測試版的 Lv 5 全面拉高至 **Lv 10**，且高等級工時呈指數級縮短（依據 `paldb.cc/tw/Pal_Surgery_Table` 實測工作量換算：Lv 1 需 20 秒 → Lv 5 需 3 秒 → Lv 8 需 0.53 秒，Lv 9–10 進一步壓縮）。
- **應用技術書（Applied Technique Books，`WorkSuitability_AddTicket_*`）**：
  - 每一本可**永久提升該項工作適應性 +1 級**，最高可堆疊至 **Lv 10**。
  - **關鍵前提**：只能對**原本就擁有該項工作適應性（基礎等級 ≥ 1）**的帕魯使用，無法無中生有賦予原本為 0 級的工作類型。
- **濃縮提升**：滿星濃縮（v1.0 改制為 48 隻祭品）會強化帕魯的工作適應性（且搭配部分據點光環型夥伴技能可額外 +1，受單體上限 Lv 10 制約）。
- **被動技能加乘**：v1.0 新增彩虹被動「牧場之主（`WorkSuitabilityAddRank_MonsterFarm_2`）」直接提供「牧場的工作適應性 +2」。
- **對工具 UI 篩選的設計意義**：
  - 篩選器等級滑桿應支援 **1–8**（篩選基礎原生等級），並提供「**只看擁有該適應性（≥ 1，可吃書拉滿至 Lv 10）**」的模式——因為在 v1.0 應用技術書普及後，玩家常尋找「**小體型 + 天生夜行性 + 低食量 + 單一純粹工作適應性（不亂跑）**」的帕魯再用書拉到 Lv 10！

---

## 3. 被動技能系統（Passive Skills）

### 3.1 品級分層（`Rank`）與數量統計

依據 `tylercamp/palcalc` (`db.json`，源自 `DT_PassiveSkill_Main` 共 1,905 列，其中 `IsStandardPassiveSkill = true` 的標準帕魯被動共 **115 項**)：

| 內部 `Rank` | 遊戲內顯示品級／顏色 | 標準被動數 | 說明與代表詞條 |
| :---: | :--- | :---: | :--- |
| `-3` | 三紅箭頭（重度負面） | 3 | 嚴重負面特質（如 懶惰、懦弱 等） |
| `-2` | 雙紅箭頭（中度負面） | 2 | 中度負面特質 |
| `-1` | 單紅箭頭（輕度負面） | 10 | 輕度負面或特殊功能（注意：`NonKilling` 手下留情 亦為 `Rank -1`，可於手術台植入） |
| `1` | 白色（普通正面） | 36 | 基礎增益（如 認真、勇敢、不眠、社畜、小鳥胃、急性子、貴族） |
| `2` | 雙箭頭／進階正面 | 2 | 含 `Noukin` 腦筋（高攻減工作速度，可於手術台以永久植入體植入） |
| `3` | 金色（稀有正面） | 31 | 強力主流詞條（如 工匠精神、兇猛、運動健將、沉著冷靜、無限精力、博愛主義者、突襲指揮官、鐵壁軍師） |
| `4` | 彩虹／鑽石（傳說／極稀有） | 24 | 頂級泛用彩虹（鬼神、卓絕技藝、神速、金剛之軀、永動機、吸血鬼、破浪王者、極限絕食、明鏡止水、牧場之主、慷慨就義、身輕如燕）、**突變限定 5 項**（寶寶保母、不死之身、特殊體質、重裝甲、凌空微步）、**限定／傳說／討伐 7 項**（傳說、稀有、魔女、永炎、侵略者、救世主、湖之主） |
| `5` | **世界樹限定（最高階雙刃詞條）** | 7 | v1.0 世界樹區域限定，皆附帶「世界樹區域的樹木/礦石不會因接近而消失」與強烈正負效果：雙刃聖劍（攻+50%/防-30%）、守護聖盾（防+50%/攻-30%）、惡魔之手（工作速度+90%/SAN下降+15%）、神樹苗床（飽足下降-50%/HP-20%）、仙人（SAN下降-50%/工作速度-20%）、次元跳躍（移速+50%/飽足下降+15%）、破壞神（攻+40%/防+20%/HP-50%） |

### 3.2 被動數量上限與 v1.0 遺傳規則（一手程式碼驗證）

依據 [`PALWORLD-BREEDING-MECHANICS.md`](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md) 與 `evidence.md`（`v1.0.5.102999`）：

1. **上限維持 4 格**：每隻帕魯最多擁有 **4 個被動技能**，v1.0 並未開放 5 格或 6 格。
2. **一般繁殖兩階段遺傳**：
   - 先合併雙親被動並**去重**（因此「2+2」、「3+1」、「4+0」機率完全相同；雙親擁有重複被動**不會**提高機率；多餘雜詞條會稀釋機率）。
   - **第一階段（繼承父母）**：依 `Combi_PassiveInheritNum = [4, 3, 2, 1]` 骰出目標繼承數：1 個（40%）、2 個（30%）、3 個（20%）、4 個（10%）。此數值為上限，若父母不重複池不足則全數繼承；**只要任一親代有 ≥ 1 個被動，子代必定至少繼承 1 個**（只有雙親皆 0 被動才可能生出 0 被動子代）。
   - **第二階段（隨機補齊）**：依 `Combi_PassiveRandomAddNum = [4, 3, 2, 1]` 骰出隨機新增嘗試次數：0 個（40%）、1 個（30%）、2 個（20%）、3 個（10%），受 4 格上限限制。
   - *已知遊戲底層 Bug*：隨機抽取演算法存在邊界瑕疵，會以極低機率（一般配種最高約 1.6%、特製蛋糕補隨機最高約 3.9%）跳過一次隨機新增。
3. **特製蛋糕（`Cake05`）覆寫規則**：
   - 以 `PassiveInheritCountOverride = 4` 取代上述兩階段骰子：若雙親不重複被動 ≥ 4 個，必定從中隨機抽 4 個；若不足 4 個（如 2 個），則全部繼承並嘗試隨機補滿至 4 格。
4. **八雲犬（Yakumo）捕獲傳遞規則（v1.0 重要限制）**：
   - 依八雲犬身上被動的**排列順序**逐一判定，補滿野生帕魯 4 格即停止（前排詞條優先佔位）；且世界樹限定與部分特殊限定詞條無法由八雲犬傳遞。

---

## 4. 主動技能與遺傳（Active Skills & Egg Moves）

依據 `tylercamp/palcalc` (`db.json`，320 筆 `ActiveSkills`) 與 `PALWORLD-BREEDING-MECHANICS.md`：

### 4.1 習得與分類結構

遊戲內主動技能共 320 項，由兩組布林欄位可精確切分四大類：

| 類別 | `CanInherit` | `HasSkillFruit` | 實測數量 (`db.json`) | 說明與代表技能 |
| :--- | :---: | :---: | :---: | :--- |
| **一般可遺傳技能（含技能果實）** | `true` | `true` | 92 | 可靠升級、吃技能果實或配種遺傳取得。 |
| **純配種蛋招（Egg-Only Moves）** | `true` | `false` | **11** | **無技能果實**，若目標帕魯無法自然升級習得，**只能靠跨種配種遺傳**！包含：`SelfExplosion`（超自爆）、`PoisonFog`（毒霧）、`DarkBall`（暗黑球）、`ThreeCommet`（三重隕星）、`CommetRain`（隕星雨）、`Railbolt`（並聯雷光）、`ShokeiLaser`（處刑雷射）、`DoubleIcicleThrow`（極寒雙星）、`RaidCutter`（連環風刃）、`WindEdge`（烈風切）、`RadiantBarrage`（輝耀彈）。 |
| **種族專屬技能（Signature Skills）** | `false` | `false` | 216 | `DT_WazaDataTable` 標記 `IgnoreRandomInherit = true`，不可遺傳且無果實，僅特定帕魯隨等級（`DT_WazaMasterLevel`）自然習得。 |
| **特殊果實限定技** | `false` | `true` | 1 | `Psychokinesis`（念動引力）：無法靠配種隨機遺傳，但有對應技能果實。 |

### 4.2 配種遺傳規則（含 `Cake05` 變化）

- **僅看「已裝備」主動技**：每隻親代最多裝備 3 個主動技，倉庫／未裝備技能不會納入遺傳池。
- **一般繁殖**：合併雙親已裝備技能 → 去重 → 剔除 `IgnoreRandomInherit = true` 的專屬技 → **隨機抽取 1 個**（若池非空）→ 加上子代 Lv 1 自然技能並去重。
  - *實戰技巧*：若其中一方親代只裝備「不可遺傳的專屬技」，另一方只裝備 1 個目標蛋招，則遺傳池僅剩該目標蛋招，遺傳率達 **100%**。
- **特製蛋糕（`Cake05`）**：因 `bInheritAllActiveSkills = true`，子代將**一次繼承雙親所有已裝備的合法主動技**（最多 3 + 3 = 6 招）。
- **突變蛋額外技能**：觸發突變時，遊戲會額外嘗試賦予 1 招與子代主屬性相同的主動技。

---

## 5. 夥伴技能、坐騎與據點機能（Partner Skills, Mounts & Utility）

本系統對圖鑑篩選極為重要，但各上游資料源的結構化程度差異極大，以下盤點實測可用的結構化欄位：

### 5.1 坐騎分類與移動速度

- **坐騎類型（`travelType` 與 `hasSaddle`）**：
  - [`palsphere/palsphere-data`](https://github.com/palsphere/palsphere-data) (`species.json`) 提供乾淨的 `travelType` 欄位：`ground`（陸行，83 筆）、`flying`（飛行，29 筆）、`water`（水上，9 筆）、`none`（非坐騎，212 筆），以及 `hasSaddle`（布林值，59 筆）。
  - [`palworld.wiki.gg` Cargo API](https://palworld.wiki.gg/api.php) 的 `PalPartnerSkill.type` 則額外區分了 `Mount`、`Flying Mount`、`Water Mount`、`Glider`（滑翔傘帕魯，如 疾旋鼬／天擒鳥／勾魂魷）。
- **速度與耐力數值**：`tylercamp/palcalc` (`db.json`) 與 `palsphere-data` 皆完整提供每隻帕魯的 `WalkSpeed`、`RunSpeed`、`RideSprintSpeed`（騎乘衝刺速度）、`TransportSpeed`（搬運移速）與 `Stamina`（耐力），可直接實作「飛行坐騎衝刺速度排行榜」與「據點搬運工速度排序」。

### 5.2 夥伴技能機能分類與牧場產出

- **隊伍輔助／據點機能標籤**：
  - `palworld.wiki.gg` `PalPartnerSkill.type` 提供約 50 種機能標籤，涵蓋玩家最常搜尋的類別：
    - **屬性增傷／屬性賦予**：`Fire Boost`、`Water Boost`、`Grass Boost`、`Electric Boost`、`Ice Boost`、`Ground Boost`、`Dark Boost`、`Dragon Boost`、`Neutral Boost`、`Fire Convert`、`Dark Convert`、`Ground Convert` 等。
    - **資源與戰鬥輔助**：`Drop Boost`（特定屬性掉寶率提升）、`Capture Master`（捕獲輔助／八雲犬）、`Dismantling`（肢解加成）、`Healing` / `HP Recovery`、`Detection`（探測）、`Night Vision`、`Fishing`。
    - **據點光環**：`Kindling Boost`、`Watering Boost`、`Gathering Boost` 等（駐守據點提升全體指定工作適應性）。
    - *工程注意*：Wiki 的 `type` 欄位屬於社群整理，夾雜少數不規則值（如 `"Orserk"`），ETL 應映射為專案自訂的乾淨枚舉陣列 `partnerSkillTags: PartnerSkillTag[]`（例如補上「負重上限提升 Carry Weight」標籤，可由描述正則或手動映射補齊）。
  - `palsphere-data` 另外提供 `partnerSkill.appendEffects`（72 筆），結構化記錄隨濃縮 0–4 星成長的數值（如 `RideSpeedUp: [10%, 12%, 15%, 20%]`、`GliderPerformanceUp: [S, M, L, XL]`）。
- **牧場產出（Ranch Drops）**：
  - 凡 `WorkSuitability.MonsterFarm >= 1` 的 29 隻帕魯皆可分派至牧場產出道具（牛奶、蛋、蜂蜜、帕魯體液、高品質帕魯油、發電器官、噴火器官、金幣、帕魯球、古代文明零件等）。
  - **資料來源提醒**：實測 `palworld.wiki.gg` 的 `DropInteract` 表目前僅收錄寶箱（`Chest`）而非牧場掉落；因此牧場產出建議於 ETL 期從 `PalPartnerSkill` 描述解析、或自官方 `DT_PalFarmItemDrop` / `paldb.cc/tw/` 建置一份僅 29 筆的精準靜態對照表 `ranch-drops.json`（極小且易維護）。

---

## 6. 繁殖、蛋糕、變異與遺傳機制（Breeding, Cakes, Mutations, Gender, IVs, Alpha）

本章全數數值皆直接對照 `tylercamp/palcalc` 對 `v1.0.5.102999` 的 `BP_PalGameSetting`、`DA_BreedingItemEffectData` 與原生組語反組譯紀錄（[`evidence.md`](https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md)）。

### 6.1 v1.0 全部五種配種蛋糕精確效果表（`DA_BreedingItemEffectData`）

| 內部 ID | 官方繁體中文 (`zh-Hant`) | 英文名 | 每次產蛋數 (`BreedCount`) | 個體值 IV 額外加成 (`TalentBonus`) | 突變機率加成 (`MutationRateBonusPercent`) | 主動技全繼承 (`bInheritAllActiveSkills`) | 被動繼承覆寫 (`PassiveInheritCountOverride`) | 實戰定位 |
| :--- | :--- | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| `Cake` | 蛋糕 | Cake | 1 | 0 | +0%（維持 1%） | `false` | 0（一般規則） | 日常基礎繁殖與濃縮祭品量產 |
| `Cake02` | 蘑菇蛋糕 | Mushroom Cake | 1 | **每項 +1～5**（上限 100） | +0%（維持 1%） | `false` | 0 | 低成本拉升一般子代 IV |
| `Cake03` | 蔬菜蛋糕 | Vegetable Cake | **2** | 0 | +0%（維持 1%） | `false` | 0 | **雙倍產蛋**：快速農 48 隻濃縮祭品或加速抽詞條 |
| `Cake04` | 豪華蔬菜蛋糕 | Extravagant Vegetable Cake | 1 | **每項 +1～5**（上限 100） | **+2%（總計 3%）** | `false` | 0 | **農突變蛋主力**：3 倍突變率＋一般蛋順便加 IV |
| `Cake05` | 特製蛋糕 | Special Cake | 1 | 0 | +0%（維持 1%） | **`true`**（全繼承，上限 6 招） | **4**（目標繼承 4 項被動） | **終局精準合詞條與蛋招**：2+2 或 3+1 完美父母直出 4 詞條成品 |

> 註：`DA_BreedingItemEffectData` 結構亦包含 `CombiRankBonus` 欄位，但在 `v1.0.5` 目前實裝的 4 種特殊蛋糕中皆為 `0`。

### 6.2 突變蛋（Mutated Eggs）精確遊戲機制

經 `v1.0.5.102999` 原生組語（`0x142f06bca`–`0x142f06bfa`）實證：

1. **觸發機率**：原生預設 `Combi_MutationRate ≈ 0.01`（**1%**），搭配 `Cake04`（豪華蔬菜蛋糕）加成 +2% 後為 **3%**。
2. **物種決定（非固定對照表，而是突變 `CombiRank` 公式）**：
   - 突變會**跳過 `DT_PalCombiUnique` 特殊配方**，改以雙親中較低的 `CombiRank`、雙親 `CombiRank` 差值與隨機偏移係數（`RankCoefficient = 0.5`、`RankDiffPenalty = 0.4`、`RandomCoefficient = 0.1`）計算目標配種力。
   - 接著從候選池中選取最接近者——**關鍵差異在於突變候選池「允許」原本僅限特殊配方產出的帕魯（含亞種、傳說等），但仍排除 Boss 與不可配種物**。
3. **強制保底福利**：
   - **強制 Alpha 頭目形態**：若目標物種具 Alpha 形態則直接轉為 Alpha（取代一般 5% 頭目骰）。
   - **預設 2 星濃縮**：`InitialRank = 3`（UE 內部採 1-based：`1 = 0星`、`2 = 1星`、`3 = 2星`），直接省去前 12 隻濃縮祭品！
   - **保底高 IV（90–100）**：`Combi_MutationMinTalent = 90`，HP／攻擊／防禦獨立於 `[90, 100]` 均勻隨機（**跳過**父母 IV 遺傳與蛋糕 +1～5 加成）。
   - **額外屬性主動技**：嘗試賦予 1 招符合子代主屬性之主動技。
4. **突變被動抽池規則**：
   - **未用特製蛋糕**：先抽 1 個**突變限定被動**（`AddMutationPal` 池：寶寶保母、不死之身、特殊體質、重裝甲、凌空微步）＋ 1 個**高階隨機被動**（`AddPal = true` 且 `Rank > 3`）→ 剩餘格子從父母被動隨機挑選 → 若仍未滿 4 格才補一般隨機被動。
   - **同時使用 `Cake05` 特製蛋糕**：先產出一般特製蛋糕結果，再強制將「突變限定被動 → 高階隨機被動」插入最前頭並截斷至 4 格（**因此會擠掉部分父母被動**）。

### 6.3 性別比（`MaleProbability`）、個體值（IV）與 Alpha 頭目機率

- **性別比（`MaleProbability`）**：
  - `db.json`（299 隻）實測：**255 隻為 50% / 50%**，其餘 **44 隻為不均等性別比**，涵蓋 `10%`（女皇蜂、騎士蜂、貝菈諾娃、貝菈露潔）、`20%`（波霸牛、雷胖達／雷冥鳥系、輝月伊）、`30%`（百合女王、黑月女王、花麗娜、豔后帕魯）、`40%`（妮瞅莎等）、`70%`（泰鋒／丹烽）、`85%`（鎧格力斯／格魯力斯）、`90%`（君王美露帕／冰帝美露帕）等。
  - **特殊性別條件配方**：部分 `DT_PalCombiUnique` 組合（如 暗巫貓 + 焰巫狐）會隨親代公母不同而改變子代，配種引擎必須支援 `Parent1Gender` / `Parent2Gender`。
- **個體值 IV（0–100）遺傳機制**：
  - 並非獨立對三項屬性各骰一次，而是先依 `Combi_TalentInheritNum = [3, 2, 1]` 抽三組模式，再從組內等機率抽選子模式：
    - **第 1 組（50%）**：僅繼承 `HP` **或** `攻擊` **或** `防禦`（三選一，各佔 16.67%）。
    - **第 2 組（33.3%）**：繼承 `HP+攻+防` **或** `HP+防` **或** `HP+攻`（**HP 必在其中**，故 HP 的整體遺傳機率高於攻防！）。
    - **第 3 組（16.7%）**：繼承全部三項 `HP+攻+防`。
  - 每項被選中繼承的屬性再以 50/50 決定取自父或母；未繼承項於 `0–100` 均勻隨機。
  - 若使用 `Cake02`（蘑菇蛋糕）或 `Cake04`（豪華蔬菜蛋糕），在決定完數值後各自獨立加上 `1–5`（上限 100）。
- **Alpha 頭目蛋機率**：`Combi_BossPalRate = 0.05`（一般繁殖基礎 **5%** 機率轉為 Alpha 頭目，生命值 +20%、體型變大）。

---

## 7. 帕魯手術台（Pal Surgery Table）與其他強化系統

### 7.1 帕魯手術台（`Pal_Surgery_Table`）完整規格

依據 `paldb.cc/tw/Pal_Surgery_Table` 與 `tylercamp/palcalc` (`db.json`) 一手查證：

- **解鎖與建造**：科技 **Lv 38** 解鎖；材料為精煉金屬錠 x30、優質布 x20、腐蝕溶劑 x10。
- **操作 1 — 變性（Gender Reversal）**：
  - 消耗道具「**帕魯性轉藥**（`PalGenderReverse`）」，直接反轉帕魯性別（可透過遠洋打撈或商人取得）。
  - *對配種工具的意義*：大幅降低「性別撞車」與 10%/90% 偏態性別帕魯的配種卡關，工具中應提供「忽略性別（假設使用性轉藥）」與「嚴格比對性別」切換。
- **操作 2 — 被動技能植入／替換（支援 54 項被動）**：
  - 若帕魯被動未滿 4 格，直接植入空格；若已滿 4 格，可指定覆蓋任一現有被動。
  - 依據 `db.json` `SupportsSurgery`、`SurgeryCost`、`SurgeryRequiredItem` 精確分為三大類：

| 手術植入類型 | 數量 | 所需道具 (`SurgeryRequiredItem`) | 金幣費用 (`SurgeryCost`) | 涵蓋品級與代表詞條 |
| :--- | :---: | :--- | :---: | :--- |
| **1. 基礎內建（免晶片）** | **19** | 無（建好手術台即可反覆使用） | `Rank 1/-1`：**10,000**<br>`Rank 3`：**50,000** | 認真、堅硬皮膚、勇敢、社畜、小鳥胃、正向思考、俐落、手下留情、**不眠**、急性子、健康寶寶、貴族、悠然泳姿；**兇猛**、**博愛主義者**、礦山首領、採伐領袖、節食大師、工作狂 |
| **2. 永久植入體（解鎖後無限次使用）** | **14** | `PalPassiveSkillChange_<id>`（主要透過懸賞代幣／競技場商人兌換解鎖） | 每次 **50,000** | **工匠精神**、**腦筋**、**運動健將**、**沉著冷靜**、**無限精力**、頑強肉體、突襲指揮官、鐵壁軍師、啦啦隊、高貴、游泳健將、防過勞幫手、療癒教練、裝填大師 |
| **3. 耗材植入體（單次消耗）** | **21** | `PalPassiveSkillChange_Consumable_<id>`（使用即消耗） | **0**（免金幣） | **9 項泛用彩虹 Rank 4**（鬼神、卓絕技藝、神速、金剛之軀、永動機、吸血鬼、破浪王者、極限絕食、明鏡止水）＋ **5 項突變限定 Rank 4**（寶寶保母、不死之身、特殊體質、重裝甲、凌空微步）＋ **7 項世界樹限定 Rank 5**（雙刃聖劍、守護聖盾、惡魔之手、神樹苗床、仙人、次元跳躍、破壞神） |
| **❌ 不可手術植入（`SupportsSurgery: false`）** | **61**（含 10 項 Rank 4） | 無對應植入體 | — | **必靠配種遺傳之頂級詞條**：**傳說 (`Legend`)**、**稀有 (`Rare`)**、**魔女 (`Witch`)**、**永炎 (`EternalFlame`)**、**侵略者 (`Invader`)**、**救世主 (`Salvation`)**、**湖之主 (`Nushi`)**、**牧場之主**、**慷慨就義**、**身輕如燕**，以及各單屬性增傷詞條。 |

> **智慧決策提示設計亮點**：當玩家在工具中規劃 4 詞條配種目標（例如「傳說 + 鬼神 + 腦筋 + 沉著冷靜」）時，工具應自動標示：
> - 🟢 **免晶片／永久植入體**（如 腦筋、沉著冷靜、工匠精神、運動健將、不眠、博愛主義者）：「**建議配種時不必硬洗，留空或覆蓋後進手術台花 50,000 金幣直接補齊！**」
> - 🟡 **耗材植入體**（如 鬼神、神速、世界樹詞條）：「可配種遺傳，或於後期以一次性耗材晶片補齊。」
> - 🔴 **不可手術（配種限定）**（如 傳說、魔女、永炎、侵略者、救世主、湖之主）：「**無法透過手術台取得，必須納入配種遺傳路線！**」

### 7.2 其他三大養成強化系統（濃縮、帕魯之魂、信賴度）

| 強化系統 | v1.0 確切規則與上限 | 與配種／圖鑑工具的關聯 |
| :--- | :--- | :--- |
| **帕魯濃縮機（Condensation）** | 滿 4 星總需求由 116 隻降至 **48 隻**（1★: 4、2★: 8、3★: 12、4★: 24；含本體 49 隻）。每升一星提升基礎三圍、夥伴技能等級與工作適應性；突變蛋孵出即自帶 2★（省 12 隻）。 | 在配種計畫／蔬菜蛋糕（雙蛋）提示中，可自動換算「若要農滿 4 星濃縮，搭配蔬菜蛋糕只需 24 顆蛋糕（普通蛋糕 48 顆）」。 |
| **帕魯之魂（Pal Souls）** | 力量石像強化上限由早期 10 級擴充至 **20 級**（每級 +3%，單項最高 **+60%**），涵蓋 HP、攻擊、防禦、工作速度四項。單項滿 20 級需 52 魂（小 10 + 中 6 + 大 6 + 巨大 30），四項全滿需 208 魂；可付費完整重置退還。 | 屬後天可重置強化，不影響配種遺傳，圖鑑端可於「戰力／數值模擬器（Phase 2+）」提供滿魂切換預覽。 |
| **信賴度（Trust / Friendship）** | 自 `Tides of Terraria` (v0.6.0) 引入並延續至 v1.0。共 **Lv 0–10**（滿級需 200,000 點，可透過入隊、召喚、撫摸或「羈絆果桃」提升）。提供獨立乘區之攻防等基礎數值加成，且**加成幅度與帕魯原始種族值成反比**（初期低種族值帕魯增幅極高，縮小與神獸差距）。 | 提醒玩家「喜愛的前期帕魯搭配滿信賴度＋應用技術書＋手術台亦可勝任後期」，適合於圖鑑詳情頁顯示該帕魯的基礎種族值 tier 與培育潛力。 |

---

## 8. 給開發團隊的「圖鑑／篩選器／資料模型」設計對照表

以下對照表將上述 7 大遊戲系統直接轉譯為本專案可落地的資料模型欄位與 ETL 來源規劃，供後續 `/grill-with-docs` 與 `/domain-modeling` 直接引用：

| 玩家篩選／決策需求 | 對應遊戲系統 | 建議資料欄位與 TypeScript 型別 | 權威一手資料來源（建置期 ETL） | 建議實作階段 |
| :--- | :--- | :--- | :--- | :---: |
| 精準識別帕魯與 B 亞種、支援繁中／英文／編號模糊搜尋 | 基礎身份 | `internalName: string` (PK), `paldexNo: number`, `paldexSuffix: '' \| 'B'`, `isInPaldeck: boolean`, `names: { zhHant: string; en: string; zhHans?: string; ja?: string }` | `tylercamp/palcalc` (`db.json`) + `palsphere-data` (`zukanIndexSuffix`, `isInPaldeck`) | **MVP** |
| 依元素屬性／雙屬性／克制關係篩選 | 元素屬性 | `elements: ElementId[]`（1–2 項，使用內部鍵 `Normal \| Fire \| Water \| Leaf \| Electricity \| Ice \| Earth \| Dark \| Dragon`） | `palworld.wiki.gg` (`PalElement`) 或 `palsphere-data` (`species.json`) | **MVP** |
| 「配種世界線」內篩選頂尖據點打工人（含可吃書拉滿 Lv 10 候選） | 工作適應性 | `workSuitability: Record<WorkType, number>`（值域 `0–8`，12 項；UI 支援「基礎 ≥ N」與「擁有該適應性即可吃書」兩種模式） | `tylercamp/palcalc` (`db.json`) | **MVP** |
| 篩選「天生夜行性」、「小體型不卡點」、「低食量」打工人 | 生態屬性 | `isNocturnal: boolean`, `size: 'XS' \| 'S' \| 'M' \| 'L' \| 'XL'`, `foodAmount: number` (1–9), `maxFullStomach: number`, `rarity: number` | `tylercamp/palcalc` (`db.json`)（**切勿用 `palsphere` 舊食量**） | **MVP** |
| 計算標準配種、性別限定特殊配方與性別比風險提醒 | 配種核心與性別 | `combiRank: number`, `combiDuplicatePriority: number`, `internalIndex: number`, `maleProbability: number` (0–1), `uniqueCombos: UniqueCombo[]`（含 `parent1Gender?`, `parent2Gender?`） | `tylercamp/palcalc` (`db.json` + `breeding.json` 作驗算基準) + `Awy64/palworld-atlas-data` / `palsphere-data` (`breeding-unique.json`) | **MVP** |
| 依坐騎類型（陸／飛／水／滑翔）與衝刺／搬運速度排序 | 夥伴技能與坐騎 | `travelType: 'none' \| 'ground' \| 'flying' \| 'water'`, `isGlider: boolean`, `hasSaddle: boolean`, `speeds: { walk: number; run: number; rideSprint: number; transport: number }`, `stamina: number` | 速度：`tylercamp/palcalc` (`db.json`)；坐騎類型：`palsphere-data` (`travelType`, `hasSaddle`) + `palworld.wiki.gg` (`PalPartnerSkill.type`) | **MVP / Phase 2** |
| 規劃被動技能時，自動標註「手術台可補（免費／永久／耗材）」vs「必靠配種」 | 被動技能與手術台 | `PassiveSkill { internalName: string; rank: -3 \| -2 \| -1 \| 1 \| 2 \| 3 \| 4 \| 5; surgeryTier: 'none' \| 'base' \| 'reusable_chip' \| 'consumable_chip'; surgeryCost: number; randomInheritAllowed: boolean; names: LocalizedText; descriptions: LocalizedText }` | `tylercamp/palcalc` (`db.json` `PassiveSkills` 直接含 `SupportsSurgery`, `SurgeryCost`, `SurgeryRequiredItem`) | **MVP / Phase 2** |
| 配種結果頁智慧提示蛋糕策略（蔬菜雙蛋、特製 4 被動+全主動、豪華蔬菜 3% 突變） | 蛋糕與突變系統 | 靜態常數表 `BREEDING_CAKES`（對應 `Cake`, `Cake02`–`Cake05` 之 `DA_BreedingItemEffectData` 參數）＋突變提示規則（保底 Alpha、2★、IV 90–100、突變被動池） | `tylercamp/palcalc` (`evidence.md` `DA_BreedingItemEffectData`) | **MVP / Phase 2** |
| 反查牧場產出素材（蜂蜜／牛奶／蛋／體液）與擊敗掉落物 | 牧場與掉落物 | `ranchDrops?: string[]`（29 隻牧場帕魯獨立對照表）, `defeatDrops?: { item: string; chance: number; minQty: number; maxQty: number }[]` | 擊敗掉落：`palworld.wiki.gg` Cargo API (`DropDefeat`)；牧場產出：整理自 `paldb.cc/tw/` 與官方表（僅 29 筆） | **Phase 2** |
| 查詢隊伍輔助夥伴技能（屬性增傷、掉寶加成、負重、捕獲輔助） | 夥伴技能 | `partnerSkill: { name: LocalizedText; description: LocalizedText; tags: PartnerSkillTag[]; rankScaling?: string[] }` | `palworld.wiki.gg` (`PalPartnerSkill`) + `palsphere-data` (`partnerSkill.appendEffects`) + `paldb.cc/tw/` 繁中校正 | **Phase 2** |
| 查詢蛋種與孵化體積、純配種蛋招（11 項 Egg-Only Moves）遺傳來源 | 蛋種與主動技 | `eggType: EggType`, `eggSize: 'normal' \| 'large' \| 'huge'`, `activeSkills: { skillId: string; learnLevel: number }[]`, `ActiveSkill { canInherit: boolean; hasSkillFruit: boolean; element: ElementId; power: number; cooldown: number }` | 蛋種：`palworld.wiki.gg` (`PalBreeding.palEgg`)；主動技：`tylercamp/palcalc` (`db.json` `ActiveSkills` & `InternalAttackLeveling`) | **Phase 2** |
| 濃縮 48 隻計數器、滿魂／信賴度數值預覽 | 進階養成系統 | 濃縮常數 `[4, 8, 12, 24]`（總計 48）、帕魯之魂上限 20 級（+60%）、信賴度 0–10 級（純計算模組，不需每隻存冗餘資料） | 遊戲系統常數（已於 `v1.0.5` 交叉驗證） | **Phase 2 / 3** |

---

## 9. 參考來源清單

1. **PalCalc（`tylercamp/palcalc`）主資料表與配種機制逆向工程（`v1.0.5.102999`）**：
   - `PALWORLD-BREEDING-MECHANICS.md`：https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md
   - `evidence.md`（含 `DA_BreedingItemEffectData`、`BP_PalGameSetting` 與突變原生常數）：https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md
   - `PalCalc.Model/db.json`（DB v28，含 299 帕魯、115 標準被動與 54 項手術支援資料、320 主動技）：https://github.com/tylercamp/palcalc/blob/main/PalCalc.Model/db.json
2. **PalSphere 公開結構化資料集（`palsphere/palsphere-data`，`v1.0.5`）**：
   - `data/species.json`（含 `travelType`, `hasSaddle`, `zukanIndexSuffix`, `partnerSkill.appendEffects`）：https://github.com/palsphere/palsphere-data/blob/main/data/species.json
3. **PalStudio / Palworld Save Pal（`oMaN-Rod/palworld-save-pal`，GPL-3.0，僅作欄位與譯名交叉驗證）**：
   - `data/json/l10n/zh-Hant/`（`elements.json`、`work_suitability.json`、`items.json`）：https://github.com/oMaN-Rod/palworld-save-pal/tree/main/data/json/l10n/zh-Hant
   - `data/json/pals.json`：https://github.com/oMaN-Rod/palworld-save-pal/blob/main/data/json/pals.json
4. **Palworld Official Wiki（`palworld.wiki.gg` Cargo API，CC BY-SA 4.0）**：
   - Cargo 資料表目錄：https://palworld.wiki.gg/api.php?action=cargotables&format=json
   - 實測查詢表：`Pal`、`PalBreeding`、`PalPartnerSkill`、`DropDefeat`、`DropInteract`
5. **PalDB 帕魯編年史繁體中文站（解包資料庫交叉驗證）**：
   - 首頁（`v1.0.5`）：https://paldb.cc/tw/
   - 帕魯手術台（科技 Lv 38、建造材料、54 項支援清單與工時表）：https://paldb.cc/tw/Pal_Surgery_Table
