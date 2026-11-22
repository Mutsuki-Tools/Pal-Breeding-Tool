# 帕魯配種世界線（Pal-Breeding-Tool）

《幻獸帕魯（Palworld）》配種規劃、圖鑑篩選、數值養成與官方資料管線的核心領域詞彙表。除本專案標題「配種世界線」外，術語選用一律以**官方原文術語為第一優先**（依實機拆包之繁體中文／英文／日文官方文字表為準）、**主流社群術語為第二優先**（僅用於遊戲介面未正式命名之概念，均附一手社群／攻略來源網址），並**避免自創用語**。完整來源查證紀錄見 [palworld-terminology-audit.md](docs/research/palworld-terminology-audit.md)。

## Language

### 一、官方原文術語（第一優先）

以下術語皆經實機拆包驗證為《幻獸帕魯》三語官方原文（標示格式：`zh-Hant` / `en` / `ja`）。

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

**帕魯蛋（Pal Egg / パルのタマゴ）**:
配種或野外探索取得的蛋種，包含 9 大屬性蛋（平凡／火熱／潤澤／新綠／電氣／冰冷／粗糙／暗黑／龍息帕魯蛋）與「不祥帕魯蛋（Ominous Egg / 禍々しいタマゴ）」，並依稀有度分為普通、大型、巨大三種體積。

**突變帕魯蛋（Mutated Egg / 突然変異タマゴ）**:
配種時觸發「突然變異」所產出的特殊帕魯蛋（依體型分為突變帕魯蛋、大型突變帕魯蛋與巨大突變帕魯蛋），孵化後必為頭目帕魯、自帶 2 星階級與保底高潛力值，並抽取專屬突變被動池。
_Avoid_: 變異蛋、突變蛋、Mutation Pal Egg

**蛋糕（Cake / ケーキ）**:
置於配種牧場供配種消耗的 5 種官方配種用蛋糕：標準「蛋糕（Cake / ケーキ）」、「蘑菇蛋糕（Mushroom Cake / キノコケーキ）」（提升潛力值）、「蔬菜蛋糕（Vegetable Cake / 野菜ケーキ）」（單次產出 2 顆蛋）、「豪華蔬菜蛋糕（Extravagant Vegetable Cake / 豪華野菜ケーキ）」（提高突然變異機率與潛力值）與「特製蛋糕（Special Cake / スペシャルケーキ）」（強化主動技能與被動技能繼承）。
_Avoid_: 功能蛋糕

**帕魯終端（Palbox / パルボックス）**:
據點核心建築，用於存放未出戰帕魯與管理據點工作帕魯的系統。
_Avoid_: 帕魯箱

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

**召喚的祭壇（Summoning Altar / 召喚の祭壇）**:
於據點或專用區域獻上「帕魯的石板（Pal Slab / パルの石板）」以召喚強大頭目進行戰鬥的建築。

**釣魚／釣魚池（Fishing / Fishing Pond / 釣り・釣り堀）**:
透過野外釣點或據點「釣魚池／大型釣魚池」釣起特定帕魯與道具的取得系統。

**帕魯商人／帕魯仲介（Pal Merchant / Pal Recruiter / パル商人・パルリクルーター）**:
可購買或招募帕魯的 NPC 管道（另含交易稀有與黑市帕魯之「黑市商人（Black Marketeer / 闇商人）」與兌換物資之「獎章商人（Medal Merchant / メダル商人）」）。
_Avoid_: 招募員（官方譯名為「帕魯仲介」）

**帕魯球（Pal Sphere / パルスフィア）**:
用於捕獲帕魯的投擲球體，依捕捉等級（捕獲力 `Capture Power`）分為 10 階官方球種：帕魯球、高級帕魯球、優質帕魯球、特級帕魯球、大師帕魯球、傳奇帕魯球、究極帕魯球、超限帕魯球、烈陽帕魯球與遠古帕魯球。

**屬性（Element / 属性）**:
決定帕魯與主動技能相剋關係及對應蛋種的九大分類：「無屬性（Neutral / 無属性）」、「火屬性（Fire / 炎属性）」、「水屬性（Water / 水属性）」、「草屬性（Grass / 草属性）」、「雷屬性（Electric / 雷属性）」、「冰屬性（Ice / 氷属性）」、「地屬性（Ground / 地属性）」、「暗屬性（Dark / 闇属性）」與「龍屬性（Dragon / 竜属性）」。
_Avoid_: 元素、普通屬性、電屬性、土屬性

**工作適應性（Work Suitability / 作業適性）**:
決定帕魯於據點可勝任之作業類型與工速曲線的 12 項官方能力：「生火（Kindling / 火おこし）」、「澆水（Watering / 水やり）」、「播種（Planting / 種まき）」、「發電（Generating Electricity / 発電）」、「手工作業（Handiwork / 手作業）」、「採集（Gathering / 採集）」、「採伐（Lumbering / 伐採）」、「挖掘（Mining / 採掘）」、「製藥（Medicine Production / 製薬）」、「冷卻（Cooling / 冷却）」、「搬運（Transporting / 運搬）」與「牧場（Farming / 牧場）」。
_Avoid_: 伐木（官方為「採伐」）、手工（官方為「手工作業」）、採礦（官方為「挖掘」）

**工作體制與監控台（Pal Work Mode / Monitoring Stand / パルの労働体制・監視台）**:
透過據點「監控台」切換帕魯勞動強度的 4 種模式：「輕鬆（Relaxed Work / リラックス）」、「普通（Normal Work / ノーマル）」、「繁重（Hard Work / ハードワーク）」與「非常繁重（Super Hard Work / 超ハードワーク）」，同時影響據點信賴度自動成長倍率。
_Avoid_: 監視台（繁中官方譯名為「監控台」）

**基礎能力值（Stats / ステータス）**:
帕魯成長與公式計算的核心數值，官方三語依序為：生命值（Health / HP）、攻擊（Attack / 攻撃）、防禦（Defense / 防御）、工作速度（Work Speed / 作業速度）、耐力（Stamina / スタミナ）、食量（Food / 食事量）、飽足度（Hunger / 満腹度）與 SAN（SAN / SAN）。
_Avoid_: 作業速度（繁中官方譯名為「工作速度」）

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

**帕魯裝備（Pal Gear / パルギア）**:
解鎖對應科技後於「帕魯裝備工作台（Pal Gear Workbench / パルギア製作台）」製作的專用鞍具、滑翔傘與協作武器裝備，用於啟用特定帕魯的夥伴技能。

**科技／古代科技（Technology / Ancient Technology / テクノロジー・古代テクノロジー）**:
隨等級提升消耗「科技點」或「古代科技點（Ancient Technology Points / 古代テクノロジーポイント）」解鎖配方與帕魯裝備的系統（另可由「技術書籍（Technical Manual / 技術書）」補充科技點）。

**帕魯手術台（Pal Surgery Table / パル手術台）**:
用於對帕魯進行被動技能移植與性別轉換的據點設施。
_Avoid_: 基因改造台、詞條手術台

**植入體／耗材植入體（Implant / Disposable Implant / インプラント・使い切りインプラント）**:
配合帕魯手術台移植指定被動技能的道具；「植入體」持有後可重複花費金幣移植，「耗材植入體」為單次消耗品，傳說與突襲頭目專屬被動則無法以手術植入。
_Avoid_: 手術晶片、被動晶片、Consumable Implant

**帕魯性轉藥（Pal Reverser / パルリバーサー）**:
於帕魯手術台使用、可將帕魯性別於雄性與雌性間互換的消耗品。

**帕魯濃縮（Pal Condensation / パル濃縮）**:
於「帕魯濃縮機（Pal Essence Condenser / パル濃縮ポッド）」消耗同種帕魯以提升目標帕魯階級（星等）、基礎能力與夥伴技能等級的養成系統（介面標題亦作「濃縮帕魯」）。
_Avoid_: 升星、合星、突破

**潛力值（Potential / 才能・ポテンシャル）**:
決定帕魯生命值、攻擊與防禦成長幅度的百分制數值（0–100，介面簡稱「潛力」，可配戴「伯樂眼鏡（Ability Glasses / 才能メガネ）」查看），可透過食用「生命之果（Life Fruit / 生命の実）」、「剛力之果（Power Fruit / 剛力の実）」與「堅壁之果（Stout Fruit / 堅牢の実）」提升。
_Avoid_: 個體值、IV、IV 果實（介面顯示一律使用官方「潛力值」，僅於搜尋同義詞支援）

**帕魯之魂（Pal Soul / パルソウル）**:
獻給「力量之像（Statue of Power / 力の石像）」以分階強化帕魯能力值（最高 20 階）的養成資源，分為「小型帕魯之魂」、「中等帕魯之魂」、「大型帕魯之魂」與「究極帕魯之魂」。

**信賴度（Trust / 信頼度）**:
隨帕魯同行、據點工作與互動累積的親密等級，依物種專屬係數額外加成基礎能力值。
_Avoid_: 好感度、親密度

**覺醒（Awakening / 覚醒）**:
透過消耗對應屬性的「覺醒晶石（Awakening Crystal / 覚醒晶）」（如「火之覺醒晶石」）解放帕魯進階能力倍率加成的養成機制。
_Avoid_: 覺醒道具

**帕魯工作研究所（Pal Labor Research Lab / パル作業研究所）**:
透過分派據點帕魯完成各領域研究項目，為工作速度、據點產出、「帕魯遠征所（Pal Expedition Station / パル遠征所）」效率與「原油提煉機（Crude Oil Extractor / 原油抽出機）」等提供永久全域加成的設施。
_Avoid_: Pal Labor Research Laboratory

### 二、主流社群術語（第二優先）

以下概念在遊戲介面中無正式中文名稱，採用台灣繁體中文社群（巴哈姆特、PalDB 繁中版）與國際／日本社群最廣泛流通之稱呼，均附一手來源網址。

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

### 三、自創用語（專案專屬保留）

除下方專案標題與核心模型外，本專案禁止新增自創用語。

**配種世界線（Breeding Worldline / 配合ワールドライン）**:
本專案名稱與核心規劃概念，指從玩家目前擁有的帕魯集合出發，依代數向外展開的所有可達帕魯與配方路徑網路。
_Avoid_: 配種樹（僅指單一目標的回溯樹）
