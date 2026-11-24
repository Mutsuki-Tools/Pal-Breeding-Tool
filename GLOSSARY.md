# 帕魯配種世界線（Pal-Breeding-Tool）

《幻獸帕魯（Palworld）》配種規劃、圖鑑篩選、數值養成與官方資料管線的核心領域詞彙表。完整來源查證紀錄見 [palworld-terminology-audit.md](docs/research/palworld-terminology-audit.md)。

## 使用規則

| 分級 | 何時使用 | 依據 |
| --- | --- | --- |
| 一、官方原文術語 | 遊戲內已有正式名稱的概念，**第一優先** | 實機拆包之繁中／英／日官方文字表 |
| 二、主流社群術語 | 遊戲介面沒有正式名稱的隱藏機制或類別統稱，**第二優先** | 台灣繁中社群與 PalDB 繁中版，附一手來源 |
| 三、自創用語 | 專案名稱、核心模型，以及本應用程式介面上由專案命名的頁面、元件與規劃概念 | 只能使用本表第三節已收錄者；新增前須先收錄 |

- 每個詞條的 _Avoid_ 列出不得使用的同義詞。
- 標示格式：官方術語附 `zh-Hant` / `en` / `ja`；社群術語附 _Sources_；自創用語附開發時別稱（僅限內部溝通，不出現在介面上）。

## 目錄

- [一、官方原文術語](#一官方原文術語第一優先)：據點設施、帕魯蛋與蛋糕、物種／個體與素質、技能、道具與養成、世界與取得管道
- [二、主流社群術語](#二主流社群術語第二優先)：配種機制、其他類別統稱
- [三、自創用語](#三自創用語專案專屬)：核心模型、頁面與入口、存檔與紀錄、我的帕魯終端、篩選、配種規劃

## Language

### 一、官方原文術語（第一優先）

以下術語皆經實機拆包驗證為《幻獸帕魯》三語官方原文（標示格式：`zh-Hant` / `en` / `ja`）。

#### 1.1 據點設施

**配種牧場（Breeding Farm / 配合牧場）**:
讓一公一母兩隻帕魯食用蛋糕並產下帕魯蛋的據點設施。
_Avoid_: 繁殖場、育種場

**家畜牧場（Ranch / 家畜牧場）**:
讓具備「牧場」工作適應性的帕魯進駐並產出特定道具（家畜牧場產出）的據點設施。

**帕魯蛋孵化器（Egg Incubator / タマゴ孵化器）**:
用於孵化帕魯蛋的據點設施（進階型含大型帕魯蛋孵化器、電能帕魯蛋孵化器與大型電能帕魯蛋孵化器）。

**古代文明配種器（Ancient Hatchery / 古代文明の配合器）**:
結合配種與多顆帕魯蛋全自動高速孵化並提升稀有技能遺傳率的進階據點設施。
_Avoid_: Ancient Breeding Incubator

**帕魯終端（Palbox / パルボックス）**:
據點核心建築，用於存放未出戰帕魯與管理據點工作帕魯的系統。
_Avoid_: 帕魯箱

**帕魯手術台（Pal Surgery Table / パル手術台）**:
用於對帕魯進行被動技能移植與性別轉換的據點設施。
_Avoid_: 基因改造台、詞條手術台

**帕魯工作研究所（Pal Labor Research Lab / パル作業研究所）**:
透過分派據點帕魯完成各領域研究項目，為工作速度、據點產出、「帕魯遠征所（Pal Expedition Station / パル遠征所）」效率與「原油提煉機（Crude Oil Extractor / 原油抽出機）」等提供永久全域加成的設施。
_Avoid_: Pal Labor Research Laboratory

**召喚的祭壇（Summoning Altar / 召喚の祭壇）**:
於據點或專用區域獻上「帕魯的石板（Pal Slab / パルの石板）」以召喚強大頭目進行戰鬥的建築。

**工作體制與監控台（Pal Work Mode / Monitoring Stand / パルの労働体制・監視台）**:
透過據點「監控台」切換帕魯勞動強度的 4 種模式：「輕鬆（Relaxed Work / リラックス）」、「普通（Normal Work / ノーマル）」、「繁重（Hard Work / ハードワーク）」與「非常繁重（Super Hard Work / 超ハードワーク）」，同時影響據點信賴度自動成長倍率。
_Avoid_: 監視台（繁中官方譯名為「監控台」）

#### 1.2 帕魯蛋與蛋糕

**帕魯蛋（Pal Egg / パルのタマゴ）**:
配種或野外探索取得的蛋種，包含 9 大屬性蛋（平凡／火熱／潤澤／新綠／電氣／冰冷／粗糙／暗黑／龍息帕魯蛋）與「不祥帕魯蛋（Ominous Egg / 禍々しいタマゴ）」，並依稀有度分為普通、大型、巨大三種體積。

**突變帕魯蛋（Mutated Egg / 突然変異タマゴ）**:
配種時觸發「突然變異」所產出的特殊帕魯蛋（依體型分為突變帕魯蛋、大型突變帕魯蛋與巨大突變帕魯蛋），孵化後必為頭目帕魯、自帶 2 星階級與保底高潛力值，並抽取專屬突變被動池。
_Avoid_: 變異蛋、突變蛋、Mutation Pal Egg

**蛋糕（Cake / ケーキ）**:
置於配種牧場供配種消耗的 5 種官方配種用蛋糕：標準「蛋糕（Cake / ケーキ）」、「蘑菇蛋糕（Mushroom Cake / キノコケーキ）」（提升潛力值）、「蔬菜蛋糕（Vegetable Cake / 野菜ケーキ）」（單次產出 2 顆蛋）、「豪華蔬菜蛋糕（Extravagant Vegetable Cake / 豪華野菜ケーキ）」（提高突然變異機率與潛力值）與「特製蛋糕（Special Cake / スペシャルケーキ）」（強化主動技能與被動技能繼承）。
_Avoid_: 功能蛋糕

#### 1.3 物種、個體與素質

**帕魯圖鑑（Palpedia / パル図鑑）**:
記錄帕魯編號、屬性、棲息區域、工作適應性與夥伴技能的官方百科；部分聯動或特殊物種可存入帕魯終端但不登錄於圖鑑編號。
_Avoid_: Paldeck（非官方英文介面名）

**亞種（Subspecies / 亜種）**:
為適應棲息地環境而發展出不同屬性與素質的衍生形態（圖鑑編號附帶 `B` 後綴，官方《生存指南》稱基礎型態為「原種」）。
_Avoid_: 變種、異色種、色違い、Elemental Variant

**頭目帕魯（Alpha Pal / アルファパル）**:
體型較大、生命值較高且帶有頭目標記的特殊個體，可由野外區域頭目、地下城頭目、突變帕魯蛋或一般配種低機率誕生。
_Avoid_: 阿爾法帕魯、霸主帕魯

**幸運帕魯（Lucky Pal / ラッキーパル）**:
野外低機率出現、發光且天生附帶「稀有（Lucky / 希少）」被動技能的特殊個體（官方《生存指南》稱「幸運帕魯」，遊戲音效設定介面亦作「稀有帕魯／希少パル」）。
_Avoid_: 閃光帕魯

**屬性（Element / 属性）**:
決定帕魯與主動技能相剋關係及對應蛋種的九大分類：「無屬性（Neutral / 無属性）」、「火屬性（Fire / 炎属性）」、「水屬性（Water / 水属性）」、「草屬性（Grass / 草属性）」、「雷屬性（Electric / 雷属性）」、「冰屬性（Ice / 氷属性）」、「地屬性（Ground / 地属性）」、「暗屬性（Dark / 闇属性）」與「龍屬性（Dragon / 竜属性）」。
_Avoid_: 元素、普通屬性、電屬性、土屬性

**工作適應性（Work Suitability / 作業適性）**:
決定帕魯於據點可勝任之作業類型與工速曲線的 12 項官方能力：「生火（Kindling / 火おこし）」、「澆水（Watering / 水やり）」、「播種（Planting / 種まき）」、「發電（Generating Electricity / 発電）」、「手工作業（Handiwork / 手作業）」、「採集（Gathering / 採集）」、「採伐（Lumbering / 伐採）」、「挖掘（Mining / 採掘）」、「製藥（Medicine Production / 製薬）」、「冷卻（Cooling / 冷却）」、「搬運（Transporting / 運搬）」與「牧場（Farming / 牧場）」。
_Avoid_: 伐木（官方為「採伐」）、手工（官方為「手工作業」）、採礦（官方為「挖掘」）

**基礎能力值（Stats / ステータス）**:
帕魯成長與公式計算的核心數值，官方三語依序為：生命值（Health / HP）、攻擊（Attack / 攻撃）、防禦（Defense / 防御）、工作速度（Work Speed / 作業速度）、耐力（Stamina / スタミナ）、食量（Food / 食事量）、飽足度（Hunger / 満腹度）與 SAN（SAN / SAN）。
_Avoid_: 作業速度（繁中官方譯名為「工作速度」）

**潛力值（Potential / 才能・ポテンシャル）**:
決定帕魯生命值、攻擊與防禦成長幅度的百分制數值（0–100，介面簡稱「潛力」，可配戴「伯樂眼鏡（Ability Glasses / 才能メガネ）」查看），可透過食用「生命之果（Life Fruit / 生命の実）」、「剛力之果（Power Fruit / 剛力の実）」與「堅壁之果（Stout Fruit / 堅牢の実）」提升。
_Avoid_: 個體值、IV、IV 果實（介面顯示一律使用官方「潛力值」，僅於搜尋同義詞支援）

#### 1.4 技能

**主動技能（Active Skills / アクティブスキル）**:
帕魯於戰鬥中施放的攻擊或輔助招式，來源分為升級習得、配種遺傳與食用技能果實，部分招式附帶 9 種官方異常狀態（點燃、黑暗、感電、凍結、纏繞、泥濘、中毒、眩暈、浸濕）。
_Avoid_: 招式、戰鬥技

**技能果實（Skill Fruit / 技の実）**:
讓帕魯立即習得對應主動技能的消耗品，可於野外果樹採集或於據點「技能果樹園（Skillfruit Orchard / 技の実農園）」栽培量產。

**被動技能（Passive Skills / パッシブスキル）**:
影響帕魯戰鬥能力、移動速度或據點行為的常駐詞條（每隻帕魯上限 4 格），可透過野生捕獲、配種遺傳或帕魯手術台取得。
_Avoid_: 天賦（為免與潛力值混淆）

**夥伴技能（Partner Skill / パートナースキル）**:
每種帕魯獨有的協作能力，涵蓋騎乘（陸行、飛行、水上）、滑翔傘（Glider / グライダー）、隊伍加成、掉落提升、家畜牧場產出與主動觸發裝備技能。
_Avoid_: 搭檔技能、協同技能

#### 1.5 道具與養成

**帕魯裝備（Pal Gear / パルギア）**:
解鎖對應科技後於「帕魯裝備工作台（Pal Gear Workbench / パルギア製作台）」製作的專用鞍具、滑翔傘與協作武器裝備，用於啟用特定帕魯的夥伴技能。

**科技／古代科技（Technology / Ancient Technology / テクノロジー・古代テクノロジー）**:
隨等級提升消耗「科技點」或「古代科技點（Ancient Technology Points / 古代テクノロジーポイント）」解鎖配方與帕魯裝備的系統（另可由「技術書籍（Technical Manual / 技術書）」補充科技點）。

**植入體／耗材植入體（Implant / Disposable Implant / インプラント・使い切りインプラント）**:
配合帕魯手術台移植指定被動技能的道具；「植入體」持有後可重複花費金幣移植，「耗材植入體」為單次消耗品，傳說與突襲頭目專屬被動則無法以手術植入。
_Avoid_: 手術晶片、被動晶片、Consumable Implant

**帕魯性轉藥（Pal Reverser / パルリバーサー）**:
於帕魯手術台使用、可將帕魯性別於雄性與雌性間互換的消耗品。

**帕魯濃縮（Pal Condensation / パル濃縮）**:
於「帕魯濃縮機（Pal Essence Condenser / パル濃縮ポッド）」消耗同種帕魯以提升目標帕魯階級（星等）、基礎能力與夥伴技能等級的養成系統（介面標題亦作「濃縮帕魯」）。
_Avoid_: 升星、合星、突破

**帕魯之魂（Pal Soul / パルソウル）**:
獻給「力量之像（Statue of Power / 力の石像）」以分階強化帕魯能力值（最高 20 階）的養成資源，分為「小型帕魯之魂」、「中等帕魯之魂」、「大型帕魯之魂」與「究極帕魯之魂」。

**信賴度（Trust / 信頼度）**:
隨帕魯同行、據點工作與互動累積的親密等級，依物種專屬係數額外加成基礎能力值。
_Avoid_: 好感度、親密度

**覺醒（Awakening / 覚醒）**:
透過消耗對應屬性的「覺醒晶石（Awakening Crystal / 覚醒晶）」（如「火之覺醒晶石」）解放帕魯進階能力倍率加成的養成機制。
_Avoid_: 覺醒道具

**帕魯球（Pal Sphere / パルスフィア）**:
用於捕獲帕魯的投擲球體，依捕捉等級（捕獲力 `Capture Power`）分為 10 階官方球種：帕魯球、高級帕魯球、優質帕魯球、特級帕魯球、大師帕魯球、傳奇帕魯球、究極帕魯球、超限帕魯球、烈陽帕魯球與遠古帕魯球。

#### 1.6 世界與取得管道

**區域頭目（Field Boss / フィールドボス）**:
固定棲息於開放世界特定地點或封域、可直接挑戰與捕獲的頭目級帕魯。

**高塔頭目（Tower Boss / 塔のボス）**:
鎮守各勢力高塔的強大頭目（具一般與困難難度），擊敗後可解鎖部分科技、古代科技與帕魯遠征目的地。

**首次討伐頭目（Boss First Kill / ボス初回討伐）**:
首次擊敗特定頭目時獲得的獎勵機制，包含古代科技點與部分頭目專屬的「討伐證明」永久強化道具。

**世界樹（The World Tree / 世界樹）**:
終局核心探索區域，蘊含專屬的高階雙刃被動技能與地區頭目。

**地下城（Dungeon / ダンジョン）**:
具限時機制與專屬怪物／頭目池的洞窟關卡，為部分聯動帕魯與高階物資的取得管道。

**釣魚／釣魚池（Fishing / Fishing Pond / 釣り・釣り堀）**:
透過野外釣點或據點「釣魚池／大型釣魚池」釣起特定帕魯與道具的取得系統。

**帕魯商人／帕魯仲介（Pal Merchant / Pal Recruiter / パル商人・パルリクルーター）**:
可購買或招募帕魯的 NPC 管道（另含交易稀有與黑市帕魯之「黑市商人（Black Marketeer / 闇商人）」與兌換物資之「獎章商人（Medal Merchant / メダル商人）」）。
_Avoid_: 招募員（官方譯名為「帕魯仲介」）

### 二、主流社群術語（第二優先）

以下概念在遊戲介面中無正式中文名稱，採用台灣繁體中文社群（巴哈姆特、PalDB 繁中版）與國際／日本社群最廣泛流通之稱呼，均附一手來源網址。

#### 2.1 配種機制

**繁殖力（Breeding Power / 配合値・繁殖力）**:
決定一般配種組合子代物種的隱藏物種權重數值（數值越低通常越稀有），台灣巴哈姆特社群亦常稱為「配種值」、英文 Wiki 稱 `Breeding Rank`。
_Sources_: [PalDB 繁中配種牧場](https://paldb.cc/tw/Breeding_Farm) ｜ [巴哈姆特精華區配種攻略](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=87) ｜ [PalCalc 配種機制文件](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md) ｜ [Palworld Wiki Breeding](https://palworld.wiki.gg/wiki/Breeding)
_Avoid_: 配種力、融合力

**配種優先序（Breeding Priority / 優先順位）**:
當兩親代繁殖力平均值與多個候選物種等距時，用來決定唯一子代的隱藏排序優先權（亦稱 Tie-Break Priority；早期 PalDB 簡化說明寫作 `IndexOrder`）。
_Sources_: [PalCalc 配種機制文件](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md) ｜ [PalCalc 演算法原始碼](https://github.com/tylercamp/palcalc/blob/main/PalCalc.GenDB/PalBreedingCalculator.cs) ｜ [PalDB 繁中配種牧場](https://paldb.cc/tw/Breeding_Farm)
_Avoid_: 同分優先序

**特殊配種組合（Unique Breeding Combinations / 特殊配合・固定配合）**:
優先於一般繁殖力平均公式的固定親代配對規則（部分包含親代性別限制），用於產出特定亞種或專屬帕魯。
_Sources_: [PalDB 繁中配種牧場](https://paldb.cc/tw/Breeding_Farm) ｜ [Palworld Wiki Breeding](https://palworld.wiki.gg/wiki/Breeding) ｜ [GameWith 特殊配合](https://gamewith.jp/palworld/434771) ｜ [神ゲー攻略 特殊配合](https://kamigame.jp/palworld/page/302113014209904243.html)
_Avoid_: 隱藏配方、特殊公式

**配種限定（Breeding-Only / 配合限定）**:
野外地圖、地下城、釣魚或商店等世界管道皆無法直接捕獲，必須透過配種孵化取得的帕魯取得狀態。
_Sources_: [神ゲー攻略 配合限定パル一覽](https://kamigame.jp/palworld/page/302113014209904243.html) ｜ [Palworld Wiki Breeding](https://palworld.wiki.gg/wiki/Breeding)

**遺傳技（Egg Move / 遺伝技・タマゴ技）**:
透過配種從親代已裝備技能池繼承的主動技能；其中未有對應技能果實、僅能靠升級或跨種配種遺傳取得者稱為「無果實遺傳技（Egg-Only Move）」。
_Sources_: [巴哈姆特精華區技能繼承](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=2&sn=162) ｜ [Palworld Wiki Breeding](https://palworld.wiki.gg/wiki/Breeding) ｜ [PalCalc 配種機制文件](https://github.com/tylercamp/palcalc/blob/main/PALWORLD-BREEDING-MECHANICS.md) ｜ [GameWith スキル継承](https://gamewith.jp/palworld/434149)
_Avoid_: 純蛋招

#### 2.2 其他類別統稱

**應用技術書（Applied Work Suitability Handbooks / 応用本・応用技術書）**:
社群對 12 本永久提升工作適應性 1 級之消耗書籍的統稱（台灣社群亦簡稱「工作書」）；繁中官方僅個別命名為「點火學Ⅰ」、「灌溉學Ⅰ」、「播種學Ⅰ」、「發電學Ⅰ」、「手工學Ⅰ」、「採集學Ⅰ」、「伐木學Ⅰ」、「挖礦學Ⅰ」、「製藥學Ⅰ」、「冷卻學Ⅰ」、「運輸學Ⅰ」與「牧場學Ⅰ」，勿與增加科技點的官方「技術書籍」混淆。
_Sources_: [Palworld Wiki Applied Work Suitability Handbook](https://palworld.wiki.gg/wiki/Applied_Work_Suitability_Handbook) ｜ [巴哈姆特精華區工作書攻略](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=54&sn=103) ｜ [GameWith 応用本集め方](https://gamewith.jp/palworld/572078)
_Avoid_: 適應性技能書、工作升級書

**突襲頭目（Raid Boss / レイドボス）**:
透過「召喚的祭壇」獻上石板召喚的團體戰頭目（巴哈姆特精華區稱「突襲作戰」、PalDB 繁中站稱「襲擊頭目」、俗稱「石板王」），擊敗後可掉落專屬帕魯蛋。
_Sources_: [Palworld Wiki Raid Bosses](https://palworld.wiki.gg/wiki/Raid_Bosses) ｜ [巴哈姆特精華區突襲作戰](https://forum.gamer.com.tw/G2.php?bsn=71458&parent=37&sn=147) ｜ [PalDB Raid](https://paldb.cc/tw/Raid) ｜ [GameWith レイドボス](https://gamewith.jp/palworld/444084) ｜ [神ゲー攻略 レイドボス](https://kamigame.jp/palworld/page/310673852411710901.html)
_Avoid_: 討伐頭目（易與官方「討伐證明」混淆）

**被動品級（Passive Skill Tiers / パッシブレア度）**:
社群依被動技能階級底色與來源區分的稀有度分層，包含負面（紅）、普通（白）、稀有（金）、彩虹（Rainbow，Rank 4）與世界樹（World Tree Passives，Rank 5）。
_Sources_: [Palworld Wiki Passive Skills](https://palworld.wiki.gg/wiki/Passive_Skills) ｜ [PalDB 繁中被動技能](https://paldb.cc/tw/Passive_Skills) ｜ [GameWith パッシブスキル](https://gamewith.jp/palworld/433960)

**夜行性（Nocturnal / 夜行性）**:
無需「不眠（Insomnia / 不眠）」被動技能、天生在夜間不睡覺並可持續於據點工作的帕魯生態特性（多見於暗屬性與特定物種；「不眠」被動於改版前亦曾譯為「夜行性」）。
_Sources_: [PalDB 繁中被動技能](https://paldb.cc/tw/Passive_Skills) ｜ [Palworld Wiki Passive Skills](https://palworld.wiki.gg/wiki/Passive_Skills) ｜ [PalCalc 主資料庫](https://github.com/tylercamp/palcalc/blob/main/PalCalc.Model/db.json)

### 三、自創用語（專案專屬）

只能使用本節已收錄的用語；需要新用語時，先依官方 → 社群 → 自創的順序查證，再補進本節。

#### 3.1 核心模型

**配種世界線（Breeding Worldline / 配合ワールドライン）**:
本專案名稱與核心規劃概念，指從玩家目前擁有的帕魯集合出發，依代數向外展開的所有可達帕魯與配方路徑網路。
_Avoid_: 配種樹（僅指單一目標的回溯樹）

#### 3.2 頁面與入口

**主導覽頁（Home）**:
開啟玩家存檔後的中樞頁面，顯示持有帕魯數、帕魯圖鑑完成度與查詢紀錄數，並提供 6 個入口。
_開發時別稱_: 首頁
_Avoid_: 終端主控台、Hub

**新增或載入玩家（Players）**:
建立、開啟、重新命名、刪除、匯入與匯出玩家存檔的頁面。
_Avoid_: 存檔管理、啟動頁

**我的帕魯終端（My Palbox）**:
管理玩家持有帕魯的頁面，由分頁總覽、當前分頁與帕魯資訊三個區塊組成。
_開發時別稱_: 帕魯終端（僅限內部溝通；介面上一律寫全名，以免與遊戲據點建築「帕魯終端」混淆）
_Avoid_: 帕魯箱

**帕魯清單與圖鑑（Pal List & Palpedia）**:
左欄列出各物種雄雌持有數、右欄切換個體清單與帕魯圖鑑詳情的頁面。
_Avoid_: 圖鑑頁

**即時配種模擬器（Breeding Simulator）**:
指定一對親代與蛋糕，即時計算子代物種與各項遺傳素質機率的頁面。
_開發時別稱_: 功能 1

**帕魯拓展世界線（Expansion Worldline）**:
從持有帕魯出發，替每一隻未持有物種規劃世代上限內期望蛋糕數最少的配種路線的功能，以開圖鑑為目的、不考慮被動技能。
_開發時別稱_: 功能 2

**鎖定世界線收束（Convergence Worldline）**:
指定目標物種與培育目標，在預算與世代上限內求出推薦路線的功能。
_開發時別稱_: 功能 3

**前置設定頁（Setup Page）**:
帕魯拓展世界線與鎖定世界線收束開始計算前的設定頁面。
_Avoid_: 設定頁

**世界線地圖頁（Worldline Map）**:
帕魯拓展世界線的結果頁，以可平移縮放的分世代地圖呈現所有可拓展物種。
_開發時別稱_: 互動頁
_Avoid_: 類 Google Maps 互動頁

**路線結果頁（Route Results）**:
鎖定世界線收束的結果頁，以卡片列出推薦路線。
_開發時別稱_: 結果頁

**族譜頁（Pedigree Page）**:
鎖定世界線收束中檢視單一路線族譜的頁面。
_Avoid_: 族譜互動頁

#### 3.3 存檔與紀錄

**玩家存檔（Player Save）**:
一位玩家在本應用程式中的完整資料，對應一個 `.palworldline` 檔案；與遊戲本身的「遊戲存檔」無關。
_Avoid_: 存檔檔、存檔資料

**查詢紀錄（Query Record）**:
手動儲存的即時配種模擬器、帕魯拓展世界線或鎖定世界線收束的查詢內容與結果，並凍結當時的資料版本與名稱。
_Avoid_: 查詢存檔、快照、凍結紀錄

**前置設定（Setup）**:
前置設定頁上的全部欄位，屬於玩家存檔並自動儲存。
_Avoid_: 存檔預設預算、世界倍率設定

**存檔預設（Saved Setup）**:
玩家存檔中已儲存的前置設定；介面按鈕「設為存檔預設」「還原為存檔預設」即指此。

**套用紀錄模式（Applied-Record Mode）**:
從查詢紀錄套用設定後，前置設定暫停自動儲存、需按「設為存檔預設」才寫入的狀態。
_Avoid_: 保護模式

**重現紀錄畫面／套用紀錄設定（Replay / Apply Record）**:
讀取查詢紀錄的兩種模式：直接呈現當時的結果畫面，或只把當時的設定回填到前置設定頁。
_Avoid_: 重現當時畫面、套用當時查詢設定

**脫鉤（Detach）**:
修改舊資料版本查詢紀錄的輸入後，以目前資料重算並成為新的未儲存查詢，原紀錄不可被覆蓋。

**儲存狀態（Save Status）**:
頂部狀態列顯示的自動儲存狀態：已儲存、待寫入、儲存中或寫入失敗。

#### 3.4 我的帕魯終端

**分頁（Page）**:
我的帕魯終端中的一頁，固定 6 欄、1–60 列。
_Avoid_: 箱、Box

**分頁總覽（Page Overview）**:
我的帕魯終端左區塊，以卡片列出全部分頁。

**當前分頁（Current Page）**:
我的帕魯終端中區塊，顯示目前開啟分頁的格位。

**帕魯資訊（Pal Info）**:
我的帕魯終端右區塊，用於編輯單隻帕魯。
_Avoid_: 個體編輯

**遺傳素質（Heritable Traits）**:
本應用程式記錄並納入配種計算的 4 項個體資料：性別、被動技能、潛力值與頭目帕魯。主動技能在遊戲中也會遺傳，但 v1 不納入。
_Avoid_: 遺傳變因、基因

**自訂名稱（Custom Name）**:
玩家替個體取的名字，留空時顯示物種名稱。
_Avoid_: 暱稱

**自訂標籤（Custom Tag）**:
玩家自行建立、可命名與上色的分類標籤，一隻帕魯可掛 0 到多個。

**最愛（Favorite）**:
個體或路線卡片上的收藏標記。
_Avoid_: 愛心

**排序預覽（Sort Preview）**:
暫時以指定欄位排序顯示當前分頁、尚未寫入的狀態，期間鎖定所有結構變更。

**跨分頁緊密排列（Compact All Pages）**:
依分頁與格位順序移除所有空格，不改變分頁數與列數。

**查看其他分頁／移動到其他分頁（View / Move to Another Page）**:
當前分頁左緣的縱向按鈕，點擊切換到分頁總覽；拖曳帕魯時變成投放區「移動到其他分頁」，停留即切換到分頁總覽。
_Avoid_: 查看其他頁面、移動到其他頁面（「頁面」指應用程式的畫面，不指分頁）

**選取域（Selection Scope）**:
目前多選作用在分頁總覽（分頁）或當前分頁（帕魯）；兩者互斥。

#### 3.5 篩選

**物種篩選器（Species Filter）**:
依屬性、工作適應性等物種資料篩選帕魯的篩選器。
_Avoid_: 第一層篩選

**個體篩選器（Individual Filter）**:
疊加在物種篩選器上、依持有個體的遺傳素質與自訂標籤篩選的篩選器。
_Avoid_: 第二層篩選

**選擇帕魯種類（Species Picker）**:
內嵌物種篩選器、用於挑選物種的對話框。
_Avoid_: 選種窗

**從我的帕魯終端套用（Apply from My Palbox）**:
內嵌兩層篩選器、把持有個體的遺傳素質深拷貝到表單的對話框，之後的修改不影響原個體。
_Avoid_: 套用個體彈窗

**參與分頁（Participating Pages）**:
前置設定中指定的分頁；起始親代只取自這些分頁。
_Avoid_: 勾選分頁

#### 3.6 配種規劃

**起始親代（Starting Parent）**:
路線中直接取自玩家持有的個體，世代為第 0 代。
_Avoid_: 第 0 層

**世代／世代數（Generation）**:
起始親代為第 0 代，子代為雙親中較大的世代加 1；一條路線的世代數是其中最深的代數。
_Avoid_: 層

**世代上限（Generation Limit）**:
前置設定中允許的最大世代數（1–10，預設 6）。

**中間代個體（Intermediate Pal）**:
路線中由配種產出、之後還要再當親代的個體；剛孵化就投入配種，不升級。
_Avoid_: 中繼個體（易與「中繼帕魯」混淆）

**中繼帕魯（Relay Pal）**:
帕魯拓展世界線中，玩家已持有、但路線仍需重新配種的物種（例如缺少某個性別，或只放在未參與的分頁）；介面徽章文字為「中繼帕魯」。
_Avoid_: 中繼、橋樑

**聯動帕魯（Collab Pal）**:
未登錄帕魯圖鑑的 11 隻合作物種，可存入帕魯終端，預設不列入帕魯拓展世界線的目標。

**培育目標（Breeding Goal）**:
希望子代達成的條件，包含性別、被動技能、潛力值下限與頭目帕魯。
_Avoid_: 目標門檻、達標條件、遺傳目標

**一般子代／突變帕魯蛋分支（Normal Offspring / Mutated Egg Branch）**:
即時配種模擬器中培育目標的兩個分支：一般配種產出的子代，或突然變異產出的突變帕魯蛋。
_Avoid_: 正常子代、正常分支

**非目標被動（Non-Goal Passive）**:
個體身上不在培育目標中的被動技能；配種時會稀釋目標被動的繼承機率。
_Avoid_: 雜質、雜詞條

**突變限定被動（Mutation-Exclusive Passive）**:
新產生時只會出現在突變帕魯蛋上的 5 項被動技能（寶寶保母、不死之身、特殊體質、重裝甲、凌空微步）。親代已持有時，一般配種也能遺傳給子代。

**達標率（Hit Rate）**:
單顆帕魯蛋達成培育目標的機率。
_Avoid_: 聯合達標率、機率（作為欄位名稱時）

**期望蛋糕數（Expected Cakes）**:
從起始親代累計到配出該個體，平均需要放入配種牧場的蛋糕數量（等於平均配種輪數）；路線的期望蛋糕數即目標的累計值。即時配種模擬器的雙親都已持有，所以等於單一步驟的值。
_Avoid_: 期望時間、期望波數、單步期望蛋糕數（作為介面欄位時）

**性別需求（Gender Need）**:
族譜節點要取得的性別，共 5 種標示：♂、♀、♂/♀（任一）、♂＋♀（各需一隻）、與「某物種」相反。
_Avoid_: 性別條件

**先後配對（Sequential Pairing）**:
雙親都不限性別時，先配出其中一方（標示任一），再依它實際的性別配出相反性別的另一方（標示與它相反）；雙親中有一方性別固定時不使用。

**族譜（Pedigree）**:
一條路線中從起始親代到目標的親子關係圖。
_Avoid_: 期望族譜、配種樹

**全覽／族譜檢視（Overview / Pedigree View）**:
世界線地圖頁的兩種狀態：依世代列出所有可拓展物種的整體檢視，以及展開單一目標族譜、其餘帕魯移到旁邊的檢視。
_Avoid_: 聚合態

**配種步驟（Breeding Step）**:
族譜中「雙親 → 子代」的一次配種，附使用的蛋糕、子代的帕魯蛋與分性別達標率。
_Avoid_: 交合點

**配種步驟卡（Breeding Step Card）**:
族譜上顯示配種步驟資訊的固定 2 行小卡：第 1 行為蛋糕縮圖、帕魯蛋縮圖與蛋大小，第 2 行為雄、雌各自的達標率。只顯示該步驟固定不變的資訊，期望蛋糕數不放在卡上。
_Avoid_: 交合點卡片

**路線（Route）**:
鎖定世界線收束的一個解，包含一張族譜與耗材摘要。
_Avoid_: 方案

**路線卡片（Route Card）**:
路線結果頁上代表一條路線的卡片。
_Avoid_: Block 卡片

**完成標記（Done Mark）**:
玩家在族譜節點上標記已完成的勾選，只作紀錄、不影響計算。
_Avoid_: 勾勾、打勾

**一般區／突變區（Normal Zone / Mutation Zone）**:
世界線地圖上只靠一般配種可達的物種區域，以及需要突然變異才可達、以虛線框圍起的區域。
_Avoid_: 左側正常區、右側虛線框

**本步突變／上游突變（Mutation Here / Mutation Upstream）**:
該節點由這一步的突然變異產出，或是更上游的步驟用過突然變異、這一步為一般配種。

**當前仍無法配種出的帕魯（Not Yet Breedable List）**:
世界線地圖頁的清單按鈕，分「無法配種取得」與「條件不足」兩組。

**無法配種取得（Unbreedable）**:
在雙親都不是自己的前提下，任何一般配種與突然變異都不可能產出的物種。
_Avoid_: 機制限定無法配種

**條件不足（Out of Reach）**:
理論上可以配出，但在目前的起始親代、蛋糕與世代上限下不可達的物種。
_Avoid_: 暫時不可達
