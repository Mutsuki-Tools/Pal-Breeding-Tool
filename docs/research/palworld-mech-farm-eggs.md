# 《幻獸帕魯》配種牧場、蛋糕與帕魯蛋機制研究（R4）

> 遊戲版本基準：伺服器 buildId `25247047`、gameVersion `1.0.5.102999`（本機另以客戶端 buildId `25246127`、同 gameVersion 交叉驗證貼圖）。研究日期：2026-11-24。

## 摘要（影響配種計算的關鍵結論）

1. **成本模型前提「放一個蛋糕＝產一輪蛋；蔬菜蛋糕一輪 2 顆、其餘 1 顆」在配種牧場上成立。**`DA_BreedingItemEffectData.ItemEffectMap` 直接讀到 `Cake03.BreedCount = 2`、`Cake02`／`Cake04`／`Cake05` 為 1（A）；標準 `Cake` 不在表中，走 C++ 預設 1（B）；官方蔬菜蛋糕說明亦寫明一次產 2 顆（A）；「每輪消耗 1 個蛋糕」有執行檔 `CanConsumeBreedItem`／`FindConsumableBreedItem` 反射名稱佐證（B），並有多個獨立社群來源一致（C）。
2. **每顆蛋獨立擲骰。**PalCalc 對 `1.0.5.102999` 的反組譯指出，產蛋函式在 `BreedCount` 迴圈內對每個子代各自進行突變判定與子代生成（C）。蔬菜蛋糕的 2 顆蛋是 2 次獨立嘗試，不是同一子代的複本。
3. **笑魘貓（`NaughtyCat`）的夥伴技能會在撿起配種牧場的帕魯蛋時，以 50–75% 機率多給 1 顆蛋。**多出的蛋**複製**原子代的物種、性別、主動技與被動技，只部分重抽潛力值（C）。所以它不增加「抽中目標被動」的獨立嘗試次數，只會複製已成功的結果。成本模型若只計算「抽中機率」，不必把它算成額外產蛋；若要計算「需要 N 隻同物種」（例如濃縮），才需要另外建模。
4. **新設施「古代文明配種器」**（`MultiElectricHatchingPalEggWithBreed`，英 Ancient Hatchery）是 v1.0 新增的終局設施：科技 Lv76、古代科技點 8、耗電 1200（A）。可用的蛋糕清單與配種牧場相同（`TargetItemIds` 同為 `Cake`～`Cake05`，A），產蛋間隔是 `BreedRequiredRealTime = 10` 秒，配種牧場為 300 秒（A）。孵化參數 `AutoWorkAmountBySec = 1200`，一般帕魯蛋孵化器為 1.0（A），因此孵化近乎瞬間。官方說明寫它「提升稀有技能的遺傳率」（A），但**具體機制與數值在拆包資料與所有社群來源中都查不到**（未解）。目前沒有證據顯示它改變「每個蛋糕產幾顆蛋」，但也沒有直接證據證明不變（D）。
5. **蛋的大小分級**：由物種稀有度依 `PalEggRankInfoArray` 分 5 階（稀有度 ≤2→01、≤4→02、≤6→03、≤7→04、其餘→05，A）。官方道具名稱只有 3 種寫法：01／02 無前綴（如「平凡帕魯蛋」）、03／04 加「大型」、05 加「巨大」（A）。**官方沒有「普通大小」這個字**，介面若要顯示「普通」，屬於自創用語。
6. **帕魯蛋圖示**：伺服器 pak 的 `T_itemicon_Material_PalEgg_*` **沒有像素資料**（A，CUE4Parse 實測 `PF_Unknown`、0 mip）。官方客戶端 pak 內 10 張目標圖示都是 256×256 `PF_DXT5` 單一 mip，資料直接內嵌在 `.uexp`（A，本機已實測解碼成功）。但客戶端 pak 是 **unversioned properties**，CUE4Parse 沒有 `.usmap` 會丟例外（A）。**palworld.wiki.gg 的遊戲圖示檔不是 CC-BY-SA-4.0**：檔案頁明文寫明著作權屬 Pocketpair，是以「合理使用」名義放上站（A），這與 ADR-0001 的前提衝突（見勘誤）。

## 範圍

- 5 種配種用蛋糕：官方名稱、`DA_BreedingItemEffectData` 參數、配方、解鎖、取得管道與每輪消耗。
- 配種牧場：配對條件、停止原因（`EPalBreedStoppedReason`）、產蛋時間與加速、蛋的去向。時間成本本專案不計算，只簡述。
- 古代文明配種器與相關執行檔名稱（`EPalWorkType::AncientBreedFarm`、`APalBuildObjectBreedFarm`、`PalMapObjectMultiHatchingEggWithBreedModel` 等）。
- 帕魯蛋：逐物種蛋道具表、大小分級官方稱呼、突變帕魯蛋、不祥帕魯蛋（世界樹蛋）、「未知」蛋圖示、孵化器與孵化時間。
- 重點任務：10 張帕魯蛋道具縮圖（9 種屬性蛋＋突變帕魯蛋）的來源、解析度與授權。

不在範圍：子代物種計算公式、被動與潛力值遺傳機率細節（見 `palworld-v1-game-systems.md` 第 6 章）。

## 方法與來源

- **拆包（A 級）**：在暫存目錄建立一次性 .NET 9 主控台專案（CUE4Parse 1.2.2＋專案快取的 Oodle 原生庫），以 `EGame.GAME_UE5_1` 掛載伺服器 `Pal-LinuxServer.pak`，將下列資產輸出為 JSON：`DA_BreedingItemEffectData`、`BP_PalGameSetting`、`DT_ItemDataTable`、`DT_ItemIconDataTable`、`DT_ItemRecipeDataTable`、`DT_TechnologyRecipeUnlock`、`DT_BuildObjectDataTable`、`DT_MapObjectMasterDataTable`、`DT_MapObjectAssignData`、`DT_LabResearchDataTable`、`DT_PalMonsterParameter`、`DT_OptionWorldPresetTable`，以及 6 個孵化／配種建築藍圖與 `BP_MapObjectMultiHatchingEggWithBreedModel` 的 CDO 和元件，還有不祥帕魯蛋的生成器與拾取物藍圖。另外讀取 zh-Hant、en、ja（基底語系）三語的 `DT_MapObjectNameText_Common`、`DT_BuildObjectDescText_Common`、`DT_TechnologyNameText/DescText_Common`、`DT_ItemNameText/DescriptionText_Common`、`DT_UI_Common_Text_Common`。
- **參照掃描**：對 `Pal/Content/Pal/Blueprint/{UI,MapObject,Item}`、`DataTable`、`DataAsset` 下共 3,959 個 `.uasset` 解壓後做位元組比對，找出哪些封裝引用 `T_itemicon_Material_PalEgg_Unknown`。
- **客戶端貼圖實測**：唯讀掛載本機 Steam 客戶端 `Pal-Windows.pak`（39,254,065,482 bytes，buildId `25246127`），讀取 12 張蛋圖示封裝的原始 `.uexp`，自行解析 `FTexturePlatformData` 並用 BCnEncoder 解碼 DXT5。解碼結果只寫在暫存目錄供肉眼確認，**沒有寫入倉庫**。
- **執行檔（B 級）**：對 `PalServer-Linux-Shipping` 執行 `strings`，取得反射名稱（列舉、屬性、函式、類別）。
- **既有輸出**：`data/palworld/pals.json`（299 物種的 `egg` 欄位）、`items.json`、`passives.json`、`partner-skills.json`、`l10n/*.json`；拆包工具 `CoreDataExtractor.cs` 的蛋階推導邏輯。
- **社群與第三方（C／D 級）**：PalCalc `evidence.md`／`assessment.md`（以 `1.0.5.102999` Windows 執行檔反組譯，審查日期 2026-10-21～29）、palworld.wiki.gg（MediaWiki API 與檔案頁）、PalDB 繁中、GameWith、Palpedia、AllThingsHow、games.gg 繁中、Biligame Wiki。

## 1. 五種配種用蛋糕

### 1.1 效果參數（`DA_BreedingItemEffectData`，A）

| 內部 ID | 官方繁中 | 英文／日文 | `BreedCount` | `TalentBonusMin..Max` | `MutationRateBonusPercent` | `CombiRankBonus` | `bInheritAllActiveSkills` | `PassiveInheritCountOverride` |
| --- | --- | --- | ---: | --- | ---: | ---: | --- | ---: |
| `Cake` | 蛋糕 | Cake／ケーキ | 1（不在表中，C++ 預設；B） | 0..0 | 0 | 0 | false | 0 |
| `Cake02` | 蘑菇蛋糕 | Mushroom Cake／キノコケーキ | 1 | 1..5 | 0 | 0 | false | 0 |
| `Cake03` | 蔬菜蛋糕 | Vegetable Cake／野菜ケーキ | **2** | 0..0 | 0 | 0 | false | 0 |
| `Cake04` | 豪華蔬菜蛋糕 | Extravagant Vegetable Cake／豪華野菜ケーキ | 1 | 1..5 | **2** | 0 | false | 0 |
| `Cake05` | 特製蛋糕 | Special Cake／スペシャルケーキ | 1 | 0..0 | 0 | 0 | **true** | **4** |

- 官方繁中道具說明（A）：5 種蛋糕都寫著要放進「配種牧場」的箱子。蔬菜蛋糕另寫「並且一次可以產下2顆蛋」，與 `BreedCount = 2` 一致。
- 突變基礎率 `Combi_MutationRate` 在 `BP_PalGameSetting` CDO 中沒有覆寫，採 C++ 預設 0.01（PalCalc 反組譯，C；拆包工具亦採此值）。`MutationRateBonusPercent = 2` 在呼叫端乘以 0.01 後相加，所以豪華蔬菜蛋糕為 3%（C）。
- 蛋糕的各配種牧場參數元件 `TargetItemIds` 都是 `Cake`、`Cake02`～`Cake05`（A，配種牧場與古代文明配種器相同）。

### 1.2 每產一輪消耗幾個、每輪產幾顆

| 主張 | 證據 | 等級 |
| --- | --- | --- |
| 每輪產蛋數＝該蛋糕的 `BreedCount`（蔬菜蛋糕 2，其餘 1） | 資料表數值＋官方說明 | A |
| 每輪消耗 1 個蛋糕 | 反射名稱 `CanConsumeBreedItem`、`FindConsumableBreedItem`、`HasConsumableBreedItem`；Palpedia（標註 v1.0.4）、AllThingsHow（2026-07-12）、Biligame Wiki 都說每顆／每輪 1 個 | B＋C |
| `BreedCount` 迴圈內每個子代各自擲突變與生成子代 | PalCalc `evidence.md` 描述產蛋呼叫端 `0x14309d1d0` | C（單一反組譯來源，但可重現） |
| 古代文明配種器同樣是一個蛋糕一輪 | 只有同一 `TargetItemIds` 與同名參數；沒有社群實測 | D |

**結論**：配種牧場上，專案成本模型的前提正確，不需修改。古代文明配種器的蛋糕消耗尚未確認，見未解問題 Q1。

### 1.3 配方、解鎖與取得（A）

| 蛋糕 | 材料（`DT_ItemRecipeDataTable`） | 工作量 | 解鎖（`DT_TechnologyRecipeUnlock`） |
| --- | --- | ---: | --- |
| 蛋糕 | 麵粉 5、紅色莓果 8、牛奶 7、蛋 8、蜂蜜 2 | 200,000 | 不在科技表，屬預設配方 |
| 蘑菇蛋糕 | 麵粉 5、蘑菇 5、洞穴蘑菇 3、蛋 8、蜂蜜 2 | 200,000 | 科技 Lv30，科技點 4 |
| 蔬菜蛋糕 | 麵粉 8、蕃茄 8、萵苣 7、蛋 8、蜂蜜 4 | 300,000 | 科技 Lv47，科技點 4 |
| 豪華蔬菜蛋糕 | 麵粉 12、棉花糖 8、馬鈴薯 10、洋蔥 6、胡蘿蔔 8 | 500,000 | 科技 Lv60，科技點 4 |
| 特製蛋糕 | 麵粉 20、焦糖棉花糖 8、牛奶 15、蛋 15、森猛獁獸肉 2 | 600,000 | 科技 Lv74，科技點 4 |

- 四種新蛋糕的科技列 `IsBossTechnology = false`，花一般科技點（A）。
- 標準蛋糕另有擊敗掉落：博愛蜥（`PinkLizard`）掉落率 1%（A，`pals.json` `defeatDrops`）。
- 製作設施：社群說標準蛋糕在料理鍋製作；GameWith／gamepedia 說特製蛋糕要在古代文明廚房製作（C／D）。設施與配方的對應不在本次輸出的資料表中，未以拆包驗證。

## 2. 配種牧場的運作

### 2.1 建造與解鎖（A）

- 科技列 `BreedFarm`：Lv19、花 2 點古代科技點（`IsBossTechnology = true`），需擊敗高塔頭目 `EPalBossType::ForestBoss`（wiki.gg 記為莉莉與百合女王，C）。
- 材料：木板 10、石頭 20、纖維 50；HP 5000；`WorkerMaxNum = 2`；`bPlayerWorkable = false`。
- C++ 類別：`BP_BuildObject_BreedFarm` 的父類別是 `PalBuildObjectBreedFarm`（即 `APalBuildObjectBreedFarm`），模型類別是 `PalMapObjectBreedFarmModel`（A）。

### 2.2 配對條件與停止原因

- 官方說明（A）：分派公、母各一隻，並在設施放入蛋糕才會產蛋。
- `EPalBreedStoppedReason`（B）：`None`、`NoPair`、`GenderMismatch`、`NoItem`、`NoPower`、`SlotFull`。

| 列舉值 | 推定意義 | 對應官方 UI 字串（A：字串存在；對應關係為 D） |
| --- | --- | --- |
| `None` | 正常配種中 | `BREEDFARM_CAN_BREED`「為愛鼓掌！」／`BREEDFARM_EGG`「配種中」 |
| `NoPair` | 未湊滿 2 隻 | `BREEDFARM_NO_MATE`「♂和♀未能配對。」 |
| `GenderMismatch` | 2 隻同性別 | 同上 |
| `NoItem` | 箱內沒有可用蛋糕 | `BREEDFARM_NO_CAKE`「蛋糕不足」 |
| `NoPower` | 沒有電力（推定只用於古代文明配種器，該設施 `RequiredEnergyType = Electric`） | 無專用字串 |
| `SlotFull` | 蛋的放置格滿了；wiki.gg 記配種牧場最多放 20 顆蛋（C） | 通用「配種停止中…」 |

### 2.3 產蛋時間與加速（簡述）

- 基準：配種牧場參數元件 `BreedRequiredRealTime = 300`（秒，A）。社群普遍記為每 5 分鐘一顆（C）。
- 加速（A：效果類型與數值；疊加方式 D）：
  - 被動「博愛主義者」（`Test_PalEgg_HatchingSpeed_Up`）：`BreedSpeed` +100%，作用於自身，在據點時生效。
  - 突變限定被動「寶寶保母」（`MutationPal_Babysitter`）：`BreedSpeed_InBaseCamp` +30%、`PalEggHatchingSpeed` +30%。
  - 梁葉龍（`Plesiosaur`）的夥伴技能「暖洋洋晴日」：在據點時提高配種牧場的產蛋速度（`BreedSpeed_InBaseCamp`），不可疊加。
- 執行檔有 `CalcBreedBuffRate`（B）。它和 `BreedCount`、`ItemEffectMap` 在反射字串中相鄰，但具體公式沒有反組譯。wiki.gg 說工作速度不影響配種（C）。研究所沒有「產蛋速度」研究分支，只有孵化速度（見 4.5）。

### 2.4 產出的蛋放在哪裡

- 配種牧場：蛋以**地上的可拾取物件**（`PalMapObjectPalEggModel`）出現在牧場中央。Biligame Wiki 記載蛋在中央空地成格狀堆積。PalCalc 把這條路徑稱為 legacy farm：產蛋函式把子代存檔放進 `InitialCharacter` 附加參數，再生成帕魯蛋地圖物件（C）。
- 撿起時會觸發兩個夥伴技能鉤子（PalCalc，C；官方記錄訊息存在，A）：
  - 連理龍（`SakuraSaurus`）的「戀香初綻」與海誓龍（`SakuraSaurus_Water`）的「純心盛綻」：撿到的蛋有機率變成頭目帕魯蛋。記錄訊息為 `LOG_AlphaEggConversion`「…獲得的蛋變大了！」。
  - 笑魘貓（`NaughtyCat`）的「貓眼逼人」：機率多得 1 顆蛋，夥伴技能等級 1～5 為 50／55／60／65／75%，不可疊加。記錄訊息為 `LOG_PARTNERSKIII_AddEgg`。多出的蛋複製原子代的物種、性別、主動技與被動技；非突變蛋只部分重抽潛力值，突變蛋會重抽潛力值與突變被動。
- 古代文明配種器：蛋直接進入設施自己的孵化容器，不經過地面拾取，所以上述 3 個夥伴技能都無效（wiki.gg、GameWith，C；PalCalc 稱為 current farm 的直接孵化路徑，C）。

## 3. 新設施：古代文明配種器與相關名稱

### 3.1 名稱對照

| 執行檔／資產名稱 | 實體 | 證據 |
| --- | --- | --- |
| `MultiElectricHatchingPalEggWithBreed`（`BP_BuildObject_MultiElectricHatchingPalEggWithBreed`） | 建築「**古代文明配種器**」（英 Ancient Hatchery／日「古代文明の配合器」） | A（`MAPOBJECT_NAME_*` 三語） |
| `PalMapObjectMultiHatchingEggWithBreedModel`（藍圖 `BP_MapObjectMultiHatchingEggWithBreedModel`） | 該建築的模型類別；PalCalc 指出它繼承 `PalMapObjectMultiHatchingEggModel` → `PalMapObjectHatchingEggModelBase` | A（藍圖父類別）＋C（繼承鏈） |
| `PalMapObjectMultiHatchingEggWithBreedParameterComponent` | 配種參數元件（`BreedRequiredRealTime`、`TargetItemIds`） | A |
| `APalBuildObjectBreedFarm`／`PalMapObjectBreedFarmModel` | 一般「配種牧場」 | A |
| `EPalWorkType::AncientBreedFarm` | 工作類型列舉；pak 中**找不到**名為 AncientBreedFarm 的建築或藍圖，推定是古代文明配種器內部使用的工作類型。兩座設施在 `DT_MapObjectAssignData` 中的 `WorkType` 都填 `CommonTemp` | B（列舉存在）＋D（用途推定） |
| `EPalWorkType::BreedFarm` | 配種牧場的工作類型 | B |

### 3.2 參數對照（A）

| 項目 | 配種牧場 `BreedFarm` | 古代文明配種器 `MultiElectricHatchingPalEggWithBreed` |
| --- | --- | --- |
| 解鎖 | Lv19、古代科技點 2、需擊敗 `ForestBoss` | Lv76、古代科技點 8、無高塔頭目條件 |
| 材料 | 木板 10、石頭 20、纖維 50 | 帕魯樹晶錠 100、AI核心 50、古代文明部件 30、古代文明核心 20 |
| 建造工作量／HP | 15,000／5,000 | 1,000,000／100,000 |
| 電力 | 無 | 電力 1200（`ConsumeEnergySpeed`） |
| 可用蛋糕 `TargetItemIds` | `Cake`～`Cake05` | `Cake`～`Cake05`（相同） |
| `BreedRequiredRealTime` | 300 秒 | **10 秒**（30 倍快） |
| 孵化 | 無（需另放孵化器） | 內建；`AutoWorkAmountBySec = 1200`，選單是多格孵化器介面 `WBP_IngameMenu_Incubator_Multiple` |
| 工作者 | 2 | 2 |
| 其他 | 可在突襲頭目區域建造 | `bIsProhibitedInRaidBossArea = true` |

- 官方說明（A，三語一致）：設施覆蓋電子玻璃，產蛋到孵化全自動高速完成，提升「稀有技能」遺傳率，不需要寬廣的牧場空間。
- 孵化容量：PalDB 繁中與 AllThingsHow 都記為 10 格（C）。資料表沒有讀到格數欄位，推定由 C++ 決定。
- 孵化速度衝突：PalDB 繁中標「孵化速度 +100%」；拆包讀到的 `AutoWorkAmountBySec` 是 1200（一般孵化器 1.0）；AllThingsHow 描述為近乎瞬間。兩者並列，傾向以拆包值為準，但 `AutoWorkAmountBySec` 的語意屬推定（D）。
- 突變率：games.gg 繁中說它不提高突變蛋機率（D）。資料中沒有任何突變相關覆寫。

### 3.3 對成本模型的影響

- 「每輪產蛋數」：兩座設施都讀同一張 `DA_BreedingItemEffectData`，沒有發現古代文明配種器專屬的 `BreedCount` 覆寫（A：兩者的參數元件只有 `BreedRequiredRealTime` 與 `TargetItemIds`）。**目前沒有證據要求修改成本模型。**
- 「稀有技能遺傳率提升」：機制不明。若影響被動遺傳，會改變配種機率，但不改變蛋糕數的定義。建議成本模型暫時只以配種牧場為準，並把古代文明配種器標為未驗證（見 Q2）。
- 笑魘貓的額外蛋只在配種牧場有效（見 2.4），兩座設施在「需要多隻相同子代」時的效率不同。

## 4. 帕魯蛋

### 4.1 蛋種與蛋階的決定方式（A）

- 蛋種：`BP_PalGameSetting.PalEggMapObjectIdMap` 依物種**第一屬性**（`ElementType1`）對應 9 種蛋：`Normal`→`PalEgg`（道具 ID 用 `PalEgg_Normal_*`）、`Fire`→`PalEgg_Fire`、`Water`→`PalEgg_Water`、`Leaf`→`PalEgg_Leaf`、`Electricity`→`PalEgg_Electricity`、`Ice`→`PalEgg_Ice`、`Earth`→`PalEgg_Earth`、`Dark`→`PalEgg_Dark`、`Dragon`→`PalEgg_Dragon`。突變另用 `PalEggMapObjectId_Mutation = PalEgg_MutationPal`，世界樹用 `PalEggMapObjectId_WorldTree = PalEgg_WorldTree`。
- 蛋階：`PalEggRankInfoArray`：

| `tier` | 物種稀有度條件 | `EggScale` | `HatchingSpeedDivisionRate` | 道具重量 | 官方名稱前綴（zh-Hant／ja／en） |
| ---: | --- | ---: | ---: | ---: | --- |
| 1 | ≤ 2 | 0.7 | 12 | 10 | （無）／（無）／（無） |
| 2 | ≤ 4 | 0.9 | 12 | 10 | （無）／（無）／（無） |
| 3 | ≤ 6 | 1.1 | 2 | 25 | 大型／デカ／Large |
| 4 | ≤ 7 | 1.5 | 2 | 25 | 大型／デカ／Large |
| 5 | 其餘（≤ 99） | 2.0 | 1 | 50 | 巨大／キョダイ／Huge |

- 拆包工具把 tier 1–2／3–4／5 對應為 `size` 的 `normal`／`large`／`huge`，與官方名稱的 3 種寫法完全對齊（A）。
- **介面「蛋大小」文字建議**：大型、巨大直接用官方前綴；tier 1–2 官方沒有字，建議留白（與遊戲道具名稱一致）。若一定要顯示文字（例如「普通」），需先收錄到 `GLOSSARY.md` 第三節。`GLOSSARY.md` 1.2 節寫「普通、大型、巨大三種體積」，其中「普通」並非官方用詞。另外，官方世界設定的說明字串稱巨大分級為「巨大蛋」（A）。
- 圖示與大小無關：所有蛋階共用 `_01` 的圖示（`iconName`，A），所以縮圖本身無法表達大小，需搭配文字。

### 4.2 各蛋種的物種數（A，299 物種）

| 蛋種 | 官方繁中（tier 1–2） | 01 | 02 | 03 | 04 | 05 |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `PalEgg_Normal` | 平凡帕魯蛋 | 12 | 11 | 6 | 1 | 6 |
| `PalEgg_Fire` | 火熱帕魯蛋 | 5 | 5 | 8 | 9 | 5 |
| `PalEgg_Water` | 潤澤帕魯蛋 | 8 | 12 | 7 | 2 | 4 |
| `PalEgg_Leaf` | 新綠帕魯蛋 | 8 | 8 | 11 | 2 | 15 |
| `PalEgg_Electricity` | 電氣帕魯蛋 | 5 | 3 | 5 | 3 | 1 |
| `PalEgg_Ice` | 冰冷帕魯蛋 | 6 | 7 | 7 | 7 | 8 |
| `PalEgg_Earth` | 粗糙帕魯蛋 | 4 | 5 | 8 | 1 | 9 |
| `PalEgg_Dark` | 暗黑帕魯蛋 | 9 | 13 | 19 | 6 | 10 |
| `PalEgg_Dragon` | 龍息帕魯蛋 | 0 | 0 | 0 | 3 | 15 |

`PalEgg_Dragon_01`～`03` 在 `DT_ItemDataTable` 中存在（官方名稱「龍息帕魯蛋」「大型龍息帕魯蛋」），但目前沒有一般形態物種使用，所以 `items.json` 沒有收錄（A）。

### 4.3 頭目（Alpha）子代的蛋

- `DT_PalMonsterParameter` 中 `BOSS_<ID>` 列的稀有度與一般形態不同（313 對中有 275 對不同，A）。例如 `Alpaca` 稀有度 3、`BOSS_Alpaca` 稀有度 8。
- 若頭目子代的蛋依 `BOSS_` 列稀有度決定（推定：選蛋函式讀取子代角色列；PalCalc 記載頭目轉換時改用候選物種的蛋道具，C），則蛋階轉換如下（D）：01→03（55 種）、01→04（1）、01→05（1）、02→03（43）、02→04（9）、02→05（2）、03→03（1）、03→04（2）、03→05（68）、04→05（34）、05→05（72）。以 3 種大小來看，絕大多數是「大一級」。
- wiki.gg 說頭目蛋「一律比該物種預設大一級」（C，單一來源）。以上推導顯示有 3 種會從普通直接跳到巨大、1 種維持大型，與 wiki.gg 的說法並列，不選邊。
- 突變子代一律是頭目形態，因此突變帕魯蛋的蛋階也應以 `BOSS_` 列稀有度決定（D）。

### 4.4 突變帕魯蛋、不祥帕魯蛋與「未知」蛋

| 項目 | 內容 | 證據 |
| --- | --- | --- |
| 突變帕魯蛋 `PalEgg_MutationPal_01`～`05` | 官方名稱為突變帕魯蛋／大型突變帕魯蛋／巨大突變帕魯蛋（ja 突然変異タマゴ、en Mutated Egg）。另有無後綴的 `PalEgg_MutationPal` 道具列，其圖示鍵也是 `PalEgg_MutationPal` | A |
| 何時出現 | 配種產蛋時每顆以 1%（豪華蔬菜蛋糕 3%）判定突變，觸發後該子代改走突變物種公式 | C（PalCalc） |
| 取代還是額外 | PalCalc：在同一子代生成內判定，成立就取代一般子代。Palpedia：寫成「額外的突變蛋」 | 衝突，並列（C／D） |
| 不祥帕魯蛋 `PalEgg_WorldTree_01`～`05` | 官方繁中「不祥帕魯蛋」／大型不祥帕魯蛋／巨大不祥帕魯蛋（ja 禍々しいタマゴ、en Ominous Egg）。說明寫它蘊含世界樹的能量 | A |
| 出處 | 世界樹區域的野外蛋生成器 `bp_palmapobjectspawner_palegg_worldtree_grade_01`：`bIsWorldTreePalEgg = true`、`WorldTreePalEggProbability = 10`、重生 180 分鐘。抽選池為 42 種一般形態（權重各 10）加上對應 42 種 `BOSS_`（權重各 0.3）。配種**不會**產出不祥帕魯蛋 | A（生成器 CDO）；「配種不產出」為 B／D |
| 孵出的特殊效果 | 推測與世界樹限定被動（Rank 5）有關，但拆包與社群都沒有找到明確規則 | 未解（Q4） |
| 「未知」蛋 `T_itemicon_Material_PalEgg_Unknown` | 不是道具：`DT_ItemIconDataTable` 沒有任何列指向它。3,959 個封裝中只有 `WBP_PalWork_BreedFarm`（據點資訊中的配種牧場工作卡）引用它，推定用來顯示配種中、尚未產出的蛋。客戶端圖案是灰色蛋上一個問號 | A（引用）／D（用途） |
| 一般「帕魯蛋」 | `ITEM_NAME_PalEgg` 為「帕魯蛋」，是篩選分類用的總稱（`ITEM_FILTER_PALEGG`） | A |

### 4.5 孵化（簡述）

| 設施（官方繁中） | 內部 ID | 解鎖 | 電力 | `AutoWorkAmountBySec` |
| --- | --- | --- | ---: | ---: |
| 帕魯蛋孵化器 | `HatchingPalEgg` | Lv10、古代科技點 1、`GrassBoss` | — | 1.0 |
| 電能帕魯蛋孵化器 | `ElectricHatchingPalEgg` | Lv36、5 點、`DesertBoss`，需先解鎖帕魯蛋孵化器 | 200 | 1.5 |
| 大型帕魯蛋孵化器 | `MultiHatchingPalEgg` | Lv48、5 點、`SnowBoss` | — | 1.0 |
| 大型電能帕魯蛋孵化器 | `MultiElectricHatchingPalEgg` | Lv58、5 點、`VikingBoss` | 800 | 2.0 |
| 古代文明配種器 | `MultiElectricHatchingPalEggWithBreed` | Lv76、8 點 | 1200 | 1200 |

- 時間基準：世界設定 `PalEggDefaultHatchingTime` 的官方說明是「巨大蛋孵化所需時間（小時）」，其他蛋按比例變化（A）。預設值：簡單 0.5、普通 1.0、困難與硬核 2.0（`DT_OptionWorldPresetTable`，A）；伺服器範本 ini 為 1.0（A）。推定公式為「巨大蛋時間 ÷ `HatchingSpeedDivisionRate`」。以普通預設計算，tier 1–2 約 5 分、tier 3–4 約 30 分、tier 5 約 60 分（D）。社群文章出現過 72 小時的顯示，屬舊版預設（過時）。
- 溫度：`PalEggHatchingSpeedRateByTemperature` 依溫差給倍率：差 0 ×2.0、差 1 ×1.5、差 2–3 ×1.0、差 4 以上 ×0.75（A）。介面舒適度字串從「極為舒適」到「極為寒冷／炎熱」共 9 級（A）。
- 其他加速：寶寶保母 +30%；雷雲鷲（`ThunderFluffyBird`）的夥伴技能「電動按摩式孵蛋」；研究所火（`EmitFlame2`～`2_4`）與冷（`Cool2`～`2_4`）兩條研究的子類型為 `PalEggHatchingSpeed`（A；數值未輸出）。
- 孵出等級：`BP_PalGameSetting` 有 `BuildObj_HatchedPalCharacterLevel` 屬性，但 CDO 沒有覆寫，走 C++ 預設（B）。社群一般認為是 Lv1（D，未取得 v1.0.5 的明確來源）。
- 孵化失敗：帕魯終端（帕魯箱）空位不足時無法完成孵化（`HATCHFAILED_NoEmptySlot`，A）。

## 5. 帕魯蛋道具縮圖來源（重點任務）

### 5.1 目標圖示與貼圖路徑（A，`DT_ItemIconDataTable`）

| 介面用途 | `iconName`（items.json） | 實際貼圖 | ImportedSize |
| --- | --- | --- | --- |
| 無屬性蛋 | `PalEgg_Normal_01` | `/Game/Others/InventoryItemIcon/Texture/T_itemicon_Material_PalEgg`（**沒有** `_Normal_01` 後綴） | 256×256 |
| 火屬性蛋 | `PalEgg_Fire_01` | `T_itemicon_Material_PalEgg_Fire_01` | 256×256 |
| 水屬性蛋 | `PalEgg_Water_01` | `T_itemicon_Material_PalEgg_Water_01` | 256×256 |
| 草屬性蛋 | `PalEgg_Leaf_01` | `T_itemicon_Material_PalEgg_Leaf_01` | 256×256 |
| 雷屬性蛋 | `PalEgg_Electricity_01` | `T_itemicon_Material_PalEgg_Electricity_01` | 256×256 |
| 冰屬性蛋 | `PalEgg_Ice_01` | `T_itemicon_Material_PalEgg_Ice_01` | 256×256 |
| 地屬性蛋 | `PalEgg_Earth_01` | `T_itemicon_Material_PalEgg_Earth_01` | 256×256 |
| 暗屬性蛋 | `PalEgg_Dark_01` | `T_itemicon_Material_PalEgg_Dark_01` | 256×256 |
| 龍屬性蛋 | `PalEgg_Dragon_01` | `T_itemicon_Material_PalEgg_Dragon_01` | 256×256 |
| 突變帕魯蛋 | `PalEgg_MutationPal` | `T_itemicon_Material_PalEgg_MutationPal` | 256×256 |
| （參考）不祥帕魯蛋 | `PalEgg_WorldTree_01` | `T_itemicon_Material_PalEgg_WorldTree_01` | 256×256 |
| （參考）未知蛋 | — | `T_itemicon_Material_PalEgg_Unknown` | 256×256 |

注意：圖示管線若用「`T_itemicon_Material_` + `iconName`」組路徑，無屬性蛋會找不到檔案，必須改查 `DT_ItemIconDataTable`。

### 5.2 各來源可得性

| 來源 | 10 張可得性 | 解析度／格式 | 授權 | 本專案政策下可否採用 |
| --- | --- | --- | --- | --- |
| **伺服器 pak**（`Pal-LinuxServer.pak`） | 0／10：12 張都只剩殼，`PixelFormat = PF_Unknown`、`SizeX/Y = 0`、0 mip、沒有 `.ubulk`（A，CUE4Parse 實測） | 只保留 `ImportedSize` 256×256 | 官方 | 不可用（沒有像素） |
| **官方客戶端 pak**（`Pal-Windows.pak`） | 10／10（另含不祥、未知共 12 張）（A，本機實測） | 256×256、`PF_DXT5`、單一 mip，內嵌在 `.uexp`（65,689 bytes，像素從偏移 125 開始，共 65,536 bytes） | 屬 Pocketpair 著作權；ADR-0001 白名單 `Official-Local-Client` | **可用**（建議主來源） |
| **palworld.wiki.gg** | 10／10：`Common/Scorching/Damp/Verdant/Electric/Frozen/Rocky/Dark/Dragon Egg icon.png`，以及 `Mutated Egg icon.png`（重新導向至 `Large_Mutated_Egg_icon.png`，3 種大小共用）；另有 `Ominous Egg icon.png`；沒有未知蛋（A，MediaWiki API） | 256×256 PNG，由 Nikki Bot 於 2026-08-05／06 上傳 | **不是 CC-BY-SA**：檔案頁模板寫明圖像著作權屬 Pocketpair，以美國法「合理使用」名義展示。全站 CC BY-SA 4.0 只涵蓋「可合法授權」的內容（A） | **不符合** ADR-0001「附署名即可用」的前提 |
| **PalCalc**（tylercamp/palcalc，MIT） | 0／10：倉庫只有 `PalCalc.UI/Resources/Cake_Special.png`，沒有任何蛋圖示（A，GitHub tree） | — | MIT 只涵蓋程式碼，遊戲美術仍屬 Pocketpair | 不可用（沒有檔案） |
| **PalDB CDN**（`cdn.paldb.cc`） | 推定有（未逐張驗證） | WebP | 沒有公開授權 | 拒絕 |
| **自繪向量圖**（依屬性配色與花紋自行設計） | 10／10（需製作） | 任意 | 自有，可自訂授權 | 可用（可散布的備援方案） |

### 5.3 客戶端取得做法（不假設已安裝）

1. 路徑：Steam 程式庫下 `steamapps/common/Palworld/Pal/Content/Paks/Pal-Windows.pak`（App ID `1623730`）。可讀 `steamapps/libraryfolders.vdf` 找出程式庫位置。
2. 正規做法：準備與遊戲版本相符的 `Mappings.usmap`。PalCalc 的做法是放入 UE4SS 開發版或 Steam 工作坊的「UE4SS Experimental (Palworld)」，啟動遊戲後在 Dumpers 分頁產生。之後以拆包工具既有的 `--usmap` 參數交給 CUE4Parse，走現有的 `LocalClientPalIconSourceProvider` 與 `UeTextureDecoder`（已支援 `PF_DXT5`）。
3. 不用 usmap 的替代做法（本研究已驗證，A）：這批 UI 貼圖的 `.uexp` 結構固定。找到 FString `PF_DXT5` 之後依序是 `FirstMipToSerialize`(0)、`NumMips`(1)、bulk 旗標 `0x48`、元素數與磁碟大小（各 65536，int32）、偏移（int64），接著是 65,536 bytes 的 DXT5 資料。可直接以 BCn 解碼為 256×256 RGBA。缺點是依賴版本，結構變動時會失效，只適合當作沒有 usmap 時的備援。
4. 產出的圖片建議只在使用者本機生成或打包，不提交進倉庫。

### 5.4 建議方案

- **主來源**：官方客戶端 pak（`Official-Local-Client`）。在拆包工具中新增道具圖示提供者，以 `DT_ItemIconDataTable` 解析路徑；有 usmap 時走正規 CUE4Parse，沒有時可用 5.3 的備援解析。
- **備援**：自繪的 10 張向量蛋圖示（原創設計，不描摹官方圖），用於沒有客戶端的建置環境或公開散布版本。
- **不建議**：wiki.gg 圖檔。雖然檔名清楚且解析度相同，但其授權並非 CC-BY-SA-4.0，附署名也不能解決著作權問題。是否接受此類來源需要另立 ADR 決策（本研究不修改 ADR）。

## 6. 逐物種帕魯蛋表

資料來源：`data/palworld/pals.json` 的 `egg` 欄位（拆包工具依 `PalEggMapObjectIdMap` 與 `PalEggRankInfoArray` 推導，A）；官方繁中名稱取自 `l10n/zh-Hant.json`；最後一欄依 `DT_PalMonsterParameter` 的 `BOSS_<ID>` 稀有度套用同一門檻推導（D，見 4.3；「—」表示該物種沒有 `BOSS_` 列）。`hatchingSpeedDivisionRate` 等於該 tier 的值（見 4.1），表中省略。

與 wiki.gg Cargo `PalBreeding.palEgg` 比對有 7 筆不同。拆包值為 v1.0.5 資料，wiki 推定尚未更新：`BirdDragon`（拆包 Large Scorching，wiki Scorching）、`Deer`（Large Common／Common）、`IceNarwhal`（Huge Frozen／Large Frozen）、`PinkLizard`（Large Dark／Large Common）、`Plesiosaur`（Huge Verdant／Large Verdant）、`SakuraSaurus`（Huge Verdant／Large Verdant）、`TropicalOstrich`（Large Verdant／Verdant）。wiki 缺 6 筆：`FairyDragon_Water`、`PlantSlime_Flower`、`WingGolem`、`WingGolem_Fire`、`YakushimaMonster002`、`YakushimaMonster003`。

| 圖鑑 | 內部 ID | 官方繁中名稱 | 稀有度 | `egg.type` | `egg.itemId` | `tier` | `size` | `scale` | 官方繁中蛋名稱 | 頭目形態蛋（推導，D） |
| ---: | --- | --- | ---: | --- | --- | ---: | --- | ---: | --- | --- |
| 1 | `SheepBall` | 棉悠悠 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 2 | `PinkCat` | 搗蛋貓 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 3 | `ChickenPal` | 皮皮雞 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 4 | `Carbunclo` | 翠葉鼠 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 5 | `BluePlatypus` | 衝浪鴨 | 1 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 5B | `BluePlatypus_Fire` | 熱浪鴨 | 2 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 6 | `CuteFox` | 玉藻狐 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 7 | `FlyingManta` | 魯米兒 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 7B | `FlyingManta_Thunder` | 雷米兒 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 8 | `WoolFox` | 米露菲 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 9 | `KendoFrog` | 武道蛙 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 9B | `KendoFrog_Dark` | 極道蛙 | 5 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 10 | `LeafMomonga` | 達鼠泥 | 3 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 11 | `Ganesha` | 壺小象 | 1 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 12 | `PlantSlime` | 葉泥泥 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 12 | `PlantSlime_Flower` | 葉泥泥 | 10 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 13 | `SamuraiDog` | 宗銘丸 | 2 | `PalEgg_Earth` | `PalEgg_Earth_01` | 1 | normal | 0.7 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 14 | `CloverFairy` | 幸葉茸 | 2 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 15 | `Hedgehog` | 電棘鼠 | 1 | `PalEgg_Electricity` | `PalEgg_Electricity_01` | 1 | normal | 0.7 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 15B | `Hedgehog_Ice` | 冰刺鼠 | 2 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 16 | `NegativeKoala` | 瞅什魔 | 1 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 17 | `Penguin` | 企丸丸 | 1 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 17B | `Penguin_Electric` | 閃丸丸 | 2 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 18 | `CaptainPenguin` | 企丸王 | 6 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 18B | `CaptainPenguin_Black` | 閃丸王 | 7 | `PalEgg_Water` | `PalEgg_Water_04` | 4 | large | 1.5 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 19 | `WizardOwl` | 啼卡爾 | 1 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 20 | `Alpaca` | 美露帕 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_05` |
| 21 | `KingAlpaca` | 君王美露帕 | 8 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 21B | `KingAlpaca_Ice` | 冰帝美露帕 | 9 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 22 | `DreamDemon` | 寐魔 | 1 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 23 | `Monkey` | 新葉猿 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 23B | `Monkey_Fire` | 秋葉猿 | 2 | `PalEgg_Fire` | `PalEgg_Fire_01` | 1 | normal | 0.7 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 24 | `NightFox` | 露娜蒂 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 25 | `LavaGirl` | 融焰娘 | 1 | `PalEgg_Fire` | `PalEgg_Fire_01` | 1 | normal | 0.7 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 26 | `FlameBambi` | 燎火鹿 | 2 | `PalEgg_Fire` | `PalEgg_Fire_01` | 1 | normal | 0.7 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 27 | `Bastet` | 喵絲特 | 1 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 27B | `Bastet_Ice` | 冰絲特 | 2 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 28 | `Boar` | 草莽豬 | 1 | `PalEgg_Earth` | `PalEgg_Earth_01` | 1 | normal | 0.7 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 29 | `Kitsunebi` | 火絨狐 | 1 | `PalEgg_Fire` | `PalEgg_Fire_01` | 1 | normal | 0.7 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 29B | `Kitsunebi_Ice` | 雪絨狐 | 1 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 30 | `NegativeOctopus` | 勾魂魷 | 1 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 30B | `NegativeOctopus_Neutral` | 蝕魂魷 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 31 | `CuteMole` | 遁地鼠 | 1 | `PalEgg_Earth` | `PalEgg_Earth_01` | 1 | normal | 0.7 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 32 | `Deer` | 紫霞鹿 | 5 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_04` |
| 32B | `Deer_Ground` | 祇岳鹿 | 6 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 33 | `Garm` | 獵狼 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 34 | `BerryGoat` | 灌木羊 | 3 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 34B | `BerryGoat_Dark` | 鬱木羊 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 35 | `MopBaby` | 毛撣兒 | 1 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 36 | `MopKing` | 毛老爹 | 6 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 37 | `TentacleTurtle` | 盔盔仔 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 37B | `TentacleTurtle_Ground` | 金盔仔 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 38 | `WindChimes` | 吊縛靈 | 1 | `PalEgg_Earth` | `PalEgg_Earth_01` | 1 | normal | 0.7 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 38B | `WindChimes_Ice` | 冰縛靈 | 2 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_04` |
| 39 | `SweetsSheep` | 棉花糖 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 39B | `SweetsSheep_Ground` | 可可棉花糖 | 4 | `PalEgg_Earth` | `PalEgg_Earth_02` | 2 | normal | 0.9 | 粗糙帕魯蛋 | `PalEgg_Earth_04` |
| 40 | `CowPal` | 波霸牛 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 41 | `BlueDragon` | 碧海龍 | 7 | `PalEgg_Water` | `PalEgg_Water_04` | 4 | large | 1.5 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 41B | `BlueDragon_Ice` | 碧月龍 | 8 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 42 | `ElecCat` | 伏特喵 | 1 | `PalEgg_Electricity` | `PalEgg_Electricity_01` | 1 | normal | 0.7 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 43 | `Kelpie` | 水靈兒 | 1 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 43B | `Kelpie_Fire` | 火靈兒 | 2 | `PalEgg_Fire` | `PalEgg_Fire_01` | 1 | normal | 0.7 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 44 | `PinkRabbit` | 姬小兔 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 44B | `PinkRabbit_Grass` | 艾小兔 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 45 | `JellyfishFairy` | 海月仙 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 46 | `JellyfishGhost` | 海月靈 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 47 | `ClioneTwins` | 莉歐·莉涅 | 2 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 48 | `OctopusGirl` | 墨沫姬 | 5 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 48B | `OctopusGirl_Neutral` | 夢沫姬 | 6 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 49 | `Eagle` | 天擒鳥 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 50 | `GhostBlackCat` | 念影喵 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 51 | `HawkBird` | 疾風隼 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 52 | `CatBat` | 貓蝠怪 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 53 | `ColorfulBird` | 炸蛋鳥 | 1 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 54 | `Kirin` | 雷角馬 | 5 | `PalEgg_Electricity` | `PalEgg_Electricity_03` | 3 | large | 1.1 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 54B | `Kirin_Ice` | 凌角馬 | 6 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 55 | `SharkKid` | 鯊小子 | 2 | `PalEgg_Water` | `PalEgg_Water_01` | 1 | normal | 0.7 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 55B | `SharkKid_Fire` | 紅小鯊 | 3 | `PalEgg_Fire` | `PalEgg_Fire_02` | 2 | normal | 0.9 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 56 | `Werewolf` | 月鐮魔 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_04` |
| 56B | `Werewolf_Ice` | 霜鐮魔 | 3 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 57 | `DarkCrow` | 黑鴉隱士 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_04` |
| 58 | `FlameBuffalo` | 熾焰牛 | 4 | `PalEgg_Fire` | `PalEgg_Fire_02` | 2 | normal | 0.9 | 火熱帕魯蛋 | `PalEgg_Fire_04` |
| 59 | `FluffyBird` | 雪綿啾 | 2 | `PalEgg_Ice` | `PalEgg_Ice_01` | 1 | normal | 0.7 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 60 | `LittleBriarRose` | 荊棘魔仙 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 61 | `CuteButterfly` | 幻悅蝶 | 4 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 62 | `ElecPomeranian` | 電汪汪 | 2 | `PalEgg_Electricity` | `PalEgg_Electricity_01` | 1 | normal | 0.7 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 63 | `FairyDragon` | 精靈龍 | 7 | `PalEgg_Dragon` | `PalEgg_Dragon_04` | 4 | large | 1.5 | 大型龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 63B | `FairyDragon_Water` | 水靈龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 64 | `BirdDragon` | 烽歌龍 | 5 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_04` |
| 64B | `BirdDragon_Ice` | 霜歌龍 | 5 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 65 | `CatVampire` | 夜幕魔蝠 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 66 | `VioletFairy` | 薇莉塔 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 67 | `SoldierBee` | 騎士蜂 | 4 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_04` |
| 68 | `QueenBee` | 女皇蜂 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 69 | `PinkLizard` | 博愛蜥 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 70 | `NaughtyCat` | 笑魘貓 | 6 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 71 | `PurpleSpider` | 桃蛛娘 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 72 | `IceSeal` | 香草豹冰 | 5 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 72B | `IceSeal_Ground` | 巧克力豹冰 | 6 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 73 | `LizardMan` | 龐克蜥 | 2 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 73B | `LizardMan_Fire` | 熱血蜥 | 3 | `PalEgg_Fire` | `PalEgg_Fire_02` | 2 | normal | 0.9 | 火熱帕魯蛋 | `PalEgg_Fire_03` |
| 74 | `Gorilla` | 鐵拳猿 | 5 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 74B | `Gorilla_Ground` | 石掌猿 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 75 | `Serpent` | 滑水蛇 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 75B | `Serpent_Ground` | 流沙蛇 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 76 | `RobinHood` | 羽箭射手 | 5 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 76B | `RobinHood_Ground` | 山岳射手 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 77 | `FlowerRabbit` | 波娜兔 | 1 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 78 | `FoxMage` | 焰巫狐 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 78B | `FoxMage_Dark` | 幽巫狐 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 79 | `CatMage` | 闇巫貓 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 79B | `CatMage_Fire` | 熾巫貓 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 80 | `HadesBird` | 雷冥鳥 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 80B | `HadesBird_Electric` | 雷鳴鳥 | 8 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 81 | `GrassMinotaur` | 密林陶洛斯 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 81B | `GrassMinotaur_Ice` | 冰峰陶洛斯 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 82 | `Mutant` | 秘斯媞雅 | 6 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 83 | `FengyunDeeper` | 雲海鹿 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_04` |
| 83B | `FengyunDeeper_Electric` | 雷隱鹿 | 3 | `PalEgg_Electricity` | `PalEgg_Electricity_02` | 2 | normal | 0.9 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 84 | `FlowerDinosaur` | 花冠龍 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 84B | `FlowerDinosaur_Electric` | 雷冠龍 | 7 | `PalEgg_Electricity` | `PalEgg_Electricity_04` | 4 | large | 1.5 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 85 | `Ronin` | 浪刃武士 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 85B | `Ronin_Dark` | 鬼刃武士 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 86 | `IceCrocodile` | 肚肚鱷 | 3 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 87 | `GrassMammoth` | 森猛獁 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 87B | `GrassMammoth_Ice` | 雪猛獁 | 9 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 88 | `StuffedShark` | 布偶鯊 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 88B | `StuffedShark_Fire` | 粉粉布偶鯊 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 89 | `FlowerDoll` | 花麗娜 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 89B | `FlowerDoll_Fire` | 櫻麗娜 | 9 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 90 | `PandaGirl` | 莉芳 | 7 | `PalEgg_Leaf` | `PalEgg_Leaf_04` | 4 | large | 1.5 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 91 | `Baphomet` | 炎魔羊 | 4 | `PalEgg_Fire` | `PalEgg_Fire_02` | 2 | normal | 0.9 | 火熱帕魯蛋 | `PalEgg_Fire_05` |
| 91B | `Baphomet_Dark` | 闇魔羊 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 92 | `RaijinDaughter` | 雷鳴童子 | 2 | `PalEgg_Electricity` | `PalEgg_Electricity_01` | 1 | normal | 0.7 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 92B | `RaijinDaughter_Water` | 天陰童子 | 2 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 93 | `FireKirin` | 火麒麟 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 93B | `FireKirin_Dark` | 邪麒麟 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 94 | `LazyDragon` | 佩克龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 94B | `LazyDragon_Electric` | 派克龍 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 95 | `IceFox` | 吹雪狐 | 5 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 96 | `ThunderBird` | 迅雷鳥 | 6 | `PalEgg_Electricity` | `PalEgg_Electricity_03` | 3 | large | 1.1 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 96B | `ThunderBird_Ice` | 疾霜鳥 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 97 | `GhostAnglerfish` | 冥燈魚 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 97B | `GhostAnglerfish_Fire` | 炙燈魚 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 98 | `ThunderDog` | 霹靂犬 | 5 | `PalEgg_Electricity` | `PalEgg_Electricity_03` | 3 | large | 1.1 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 98B | `ThunderDog_Ice` | 凜光犬 | 6 | `PalEgg_Ice` | `PalEgg_Ice_03` | 3 | large | 1.1 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 99 | `DarkScorpion` | 冥鎧蠍 | 9 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 99B | `DarkScorpion_Ground` | 金鎧蠍 | 10 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 100 | `CactusDoll` | 球抱苞 | 2 | `PalEgg_Leaf` | `PalEgg_Leaf_01` | 1 | normal | 0.7 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 100B | `CactusDoll_Dark` | 妖抱苞 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 101 | `IceDeer` | 嚴冬鹿 | 4 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_04` |
| 102 | `GrassPanda` | 葉胖達 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 102B | `GrassPanda_Electric` | 雷胖達 | 7 | `PalEgg_Electricity` | `PalEgg_Electricity_04` | 4 | large | 1.5 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 103 | `WeaselDragon` | 疾旋鼬 | 4 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_04` |
| 103B | `WeaselDragon_Fire` | 桃旋鼬 | 5 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 104 | `RedArmorBird` | 燧火鳥 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 105 | `VolcanoDragon` | 流焰龍 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 105B | `VolcanoDragon_Ice` | 川霜龍 | 8 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 106 | `TropicalOstrich` | 咕咕桑葩 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 107 | `DrillGame` | 碎岩龜 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 108 | `SakuraSaurus` | 連理龍 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 108B | `SakuraSaurus_Water` | 海誓龍 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 109 | `LazyCatfish` | 趴趴鯰 | 4 | `PalEgg_Earth` | `PalEgg_Earth_02` | 2 | normal | 0.9 | 粗糙帕魯蛋 | `PalEgg_Earth_04` |
| 109B | `LazyCatfish_Gold` | 梆梆鯰 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 110 | `Plesiosaur` | 梁葉龍 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 111 | `AmaterasuWolf` | 蒼焰狼 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 111B | `AmaterasuWolf_Dark` | 幽焰狼 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 112 | `Manticore` | 獄焰王 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 112B | `Manticore_Dark` | 獄閻王 | 8 | `PalEgg_Fire` | `PalEgg_Fire_05` | 5 | huge | 2 | 巨大火熱帕魯蛋 | `PalEgg_Fire_05` |
| 113 | `HerculesBeetle` | 鎧格力斯 | 8 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 113B | `HerculesBeetle_Ground` | 格魯力斯 | 9 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 114 | `SnowPeafowl` | 白真雪雀 | 4 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 115 | `DarkFlameFox` | 紫狐嬌 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 116 | `WhiteMoth` | 綢笠蛾 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 116B | `WhiteMoth_Neutral` | 絹笠蛾 | 8 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 117 | `GhostBeast` | 噬魂獸 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 118 | `MushroomDragon` | 菇咚 | 4 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 118B | `MushroomDragon_Dark` | 菇波 | 5 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 119 | `IceWitch` | 冰姬靈 | 4 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 120 | `MummyPal` | 縛乃伊 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 121 | `Umihebi` | 覆海龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 121B | `Umihebi_Fire` | 騰炎龍 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 122 | `Suzaku` | 朱雀 | 8 | `PalEgg_Fire` | `PalEgg_Fire_05` | 5 | huge | 2 | 巨大火熱帕魯蛋 | `PalEgg_Fire_05` |
| 122B | `Suzaku_Water` | 清雀 | 9 | `PalEgg_Water` | `PalEgg_Water_05` | 5 | huge | 2 | 巨大潤澤帕魯蛋 | `PalEgg_Water_05` |
| 123 | `FeatherOstrich` | 戰冠雀 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 124 | `SkyDragon` | 天羽龍 | 7 | `PalEgg_Dragon` | `PalEgg_Dragon_04` | 4 | large | 1.5 | 大型龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 124B | `SkyDragon_Grass` | 翠羽龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 125 | `LeafPrincess` | 春彩娘 | 4 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 126 | `SmallArmadillo` | 球犰 | 4 | `PalEgg_Earth` | `PalEgg_Earth_02` | 2 | normal | 0.9 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 127 | `GuardianDog` | 八雲犬 | 4 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 128 | `SwordCutlassfish` | 鞘刀魚 | 5 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 128B | `SwordCutlassfish_Fire` | 煉刃魚 | 5 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 129 | `VolcanicMonster` | 熔岩獸 | 6 | `PalEgg_Fire` | `PalEgg_Fire_03` | 3 | large | 1.1 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 129B | `VolcanicMonster_Ice` | 寒霜獸 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 130 | `NightBlueHorse` | 夜冥駒 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 130B | `NightBlueHorse_Neutral` | 日耀駒 | 8 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 131 | `RockBeast` | 磐峰獸 | 6 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 131B | `RockBeast_Ice` | 寒峰獸 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 132 | `WhiteTiger` | 冰棘獸 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 132B | `WhiteTiger_Ground` | 金棘獸 | 7 | `PalEgg_Earth` | `PalEgg_Earth_04` | 4 | large | 1.5 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 133 | `SmallYeti` | 雪墩墩 | 3 | `PalEgg_Ice` | `PalEgg_Ice_02` | 2 | normal | 0.9 | 冰冷帕魯蛋 | `PalEgg_Ice_03` |
| 134 | `Yeti` | 白絨雪怪 | 7 | `PalEgg_Ice` | `PalEgg_Ice_04` | 4 | large | 1.5 | 大型冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 134B | `Yeti_Grass` | 綠苔絨怪 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 135 | `CandleGhost` | 恐炬靈 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 136 | `VenusFlytrap` | 顎莉絲 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 137 | `KingBahamut` | 焰煌 | 9 | `PalEgg_Fire` | `PalEgg_Fire_05` | 5 | huge | 2 | 巨大火熱帕魯蛋 | `PalEgg_Fire_05` |
| 137B | `KingBahamut_Dragon` | 歿殃 | 10 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 138 | `GrassGolem` | 雙心岩傀 | 8 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 138B | `GrassGolem_Dark` | 咒心岩傀 | 8 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 139 | `Anubis` | 阿努比斯 | 10 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `—` |
| 140 | `Sekhmet` | 塞赫麥特 | 5 | `PalEgg_Earth` | `PalEgg_Earth_03` | 3 | large | 1.1 | 大型粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 141 | `ScorpionMan` | 蠱刺妖 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 141B | `ScorpionMan_Electric` | 電針妖 | 6 | `PalEgg_Electricity` | `PalEgg_Electricity_03` | 3 | large | 1.1 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 142 | `CubeTurtle` | 重岩龜 | 8 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 142B | `CubeTurtle_Neutral` | 淨岩龜 | 8 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 143 | `BadCatgirl` | 妮瞅莎 | 4 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 144 | `MimicDog` | 旺財 | 7 | `PalEgg_Normal` | `PalEgg_Normal_04` | 4 | large | 1.5 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 145 | `DarkAlien` | 傑諾貝達 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 146 | `WhiteAlienDragon` | 傑諾路達 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 147 | `BlueberryFairy` | 梅莉姆 | 5 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 148 | `GhostRabbit` | 魅愛莉 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 148B | `GhostRabbit_Grass` | 碧艾莉 | 7 | `PalEgg_Leaf` | `PalEgg_Leaf_04` | 4 | large | 1.5 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 149 | `BlackPuppy` | 墨丸 | 2 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 149B | `BlackPuppy_Ice` | 冬丸 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 150 | `MysteryMask` | 面懼 | 4 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 151 | `IceNarwhal` | 涼晶鯨 | 8 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 151B | `IceNarwhal_Fire` | 桃晶鯨 | 8 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 152 | `GrassRabbitMan` | 踏春兔 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 153 | `GrimGirl` | 幽戀娜 | 4 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 154 | `GoldenHorse` | 金馳獸 | 8 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 155 | `SifuDog` | 汪宗師 | 6 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 156 | `SumoDog` | 力士獒 | 4 | `PalEgg_Earth` | `PalEgg_Earth_02` | 2 | normal | 0.9 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 157 | `WhiteDeer` | 淨世鹿 | 6 | `PalEgg_Normal` | `PalEgg_Normal_03` | 3 | large | 1.1 | 大型平凡帕魯蛋 | `PalEgg_Normal_05` |
| 157B | `WhiteDeer_Dark` | 織夜鹿 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 158 | `BlackMetalDragon` | 魔淵龍 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 159 | `WingGolem` | 泰鋒 | 9 | `PalEgg_Earth` | `PalEgg_Earth_05` | 5 | huge | 2 | 巨大粗糙帕魯蛋 | `PalEgg_Earth_05` |
| 159B | `WingGolem_Fire` | 丹烽 | 10 | `PalEgg_Fire` | `PalEgg_Fire_05` | 5 | huge | 2 | 巨大火熱帕魯蛋 | `PalEgg_Fire_05` |
| 160 | `WhiteShieldDragon` | 艾基魯迦 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 161 | `BlueThunderHorse` | 馭雷馬 | 7 | `PalEgg_Electricity` | `PalEgg_Electricity_04` | 4 | large | 1.5 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 162 | `LongCat` | 喵璐璐 | 2 | `PalEgg_Normal` | `PalEgg_Normal_01` | 1 | normal | 0.7 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 163 | `ElecSnail` | 電渦蝸 | 2 | `PalEgg_Electricity` | `PalEgg_Electricity_01` | 1 | normal | 0.7 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 163B | `ElecSnail_Ground` | 金渦蝸 | 3 | `PalEgg_Electricity` | `PalEgg_Electricity_02` | 2 | normal | 0.9 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 164 | `DandelionGirl` | 蒲蒲飛芽 | 3 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `PalEgg_Leaf_03` |
| 165 | `BrownRabbit` | 詹兔曼 | 3 | `PalEgg_Earth` | `PalEgg_Earth_02` | 2 | normal | 0.9 | 粗糙帕魯蛋 | `PalEgg_Earth_03` |
| 166 | `HoodGhost` | 兜兜靈 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 167 | `ElecLizard` | 電懶懶 | 4 | `PalEgg_Electricity` | `PalEgg_Electricity_02` | 2 | normal | 0.9 | 電氣帕魯蛋 | `PalEgg_Electricity_03` |
| 168 | `OniGhostGirl` | 嚇絲妮 | 4 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 169 | `KingSunfish` | 曼波王 | 4 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `PalEgg_Water_03` |
| 169B | `KingSunfish_Thunder` | 曼波皇 | 5 | `PalEgg_Water` | `PalEgg_Water_03` | 3 | large | 1.1 | 大型潤澤帕魯蛋 | `PalEgg_Water_05` |
| 170 | `SleeveRabbit` | 兔繡袖 | 4 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `PalEgg_Normal_03` |
| 171 | `GhostDragon` | 靈曦龍 | 7 | `PalEgg_Dragon` | `PalEgg_Dragon_04` | 4 | large | 1.5 | 大型龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 171B | `GhostDragon_Fire` | 獄熙龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 172 | `ThunderFluffyBird` | 雷雲鷲 | 6 | `PalEgg_Electricity` | `PalEgg_Electricity_03` | 3 | large | 1.1 | 大型電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 173 | `RedFlowerBird` | 大紅呱 | 5 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 174 | `FoxExorcist` | 昭炎狐 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 175 | `LotusDragon` | 沁蓮龍 | 9 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 176 | `ClownRabbit` | 拉比耶爾 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 177 | `ThiefBird` | 盜影鴉 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 178 | `SnakeGirl` | 梅杜娜 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 179 | `MushroomLady` | 紅菇娘 | 6 | `PalEgg_Leaf` | `PalEgg_Leaf_03` | 3 | large | 1.1 | 大型新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 180 | `LanternButler` | 妖燄燈 | 5 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 181 | `MoonChild` | 綴夜星 | 2 | `PalEgg_Dark` | `PalEgg_Dark_01` | 1 | normal | 0.7 | 暗黑帕魯蛋 | `PalEgg_Dark_03` |
| 182 | `MonochromeQueen` | 墨羅娜 | 7 | `PalEgg_Dark` | `PalEgg_Dark_04` | 4 | large | 1.5 | 大型暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 183 | `KabukiMan` | 燎火舞伶 | 7 | `PalEgg_Fire` | `PalEgg_Fire_04` | 4 | large | 1.5 | 大型火熱帕魯蛋 | `PalEgg_Fire_05` |
| 184 | `DomeArmorDragon` | 磐甲龍 | 8 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 185 | `ElecPanda` | 暴電熊 | 8 | `PalEgg_Electricity` | `PalEgg_Electricity_05` | 5 | huge | 2 | 巨大電氣帕魯蛋 | `PalEgg_Electricity_05` |
| 186 | `LilyQueen` | 百合女王 | 9 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 186B | `LilyQueen_Dark` | 黑月女王 | 10 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 187 | `ThunderDragonMan` | 波魯傑克斯 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 188 | `Horus` | 荷魯斯 | 9 | `PalEgg_Fire` | `PalEgg_Fire_05` | 5 | huge | 2 | 巨大火熱帕魯蛋 | `PalEgg_Fire_05` |
| 188B | `Horus_Water` | 伊西斯 | 9 | `PalEgg_Water` | `PalEgg_Water_05` | 5 | huge | 2 | 巨大潤澤帕魯蛋 | `PalEgg_Water_05` |
| 189 | `BlackGriffon` | 異構格里芬 | 10 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 190 | `MoonQueen` | 輝月伊 | 9 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 191 | `SnowTigerBeastman` | 霜牙王 | 8 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 192 | `BlueSkyDragon` | 霄龍 | 9 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 193 | `Mothman` | 暮塵蛾 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 194 | `FlowerPrince` | 夜蔓爵 | 8 | `PalEgg_Leaf` | `PalEgg_Leaf_05` | 5 | huge | 2 | 巨大新綠帕魯蛋 | `PalEgg_Leaf_05` |
| 195 | `NightLady` | 貝菈諾娃 | 20 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 195B | `NightLady_Dark` | 貝菈露潔 | 20 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 196 | `DarkMechaDragon` | 傑諾多蘭 | 8 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 197 | `LegendDeer` | 默世鹿 | 10 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 198 | `SaintCentaur` | 聖光騎士 | 20 | `PalEgg_Normal` | `PalEgg_Normal_05` | 5 | huge | 2 | 巨大平凡帕魯蛋 | `PalEgg_Normal_05` |
| 199 | `BlackCentaur` | 混沌騎士 | 20 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 200 | `IceHorse` | 喚冬獸 | 20 | `PalEgg_Ice` | `PalEgg_Ice_05` | 5 | huge | 2 | 巨大冰冷帕魯蛋 | `PalEgg_Ice_05` |
| 200B | `IceHorse_Dark` | 喚夜獸 | 20 | `PalEgg_Dark` | `PalEgg_Dark_05` | 5 | huge | 2 | 巨大暗黑帕魯蛋 | `PalEgg_Dark_05` |
| 201 | `PoseidonOrca` | 海皇鯨 | 20 | `PalEgg_Water` | `PalEgg_Water_05` | 5 | huge | 2 | 巨大潤澤帕魯蛋 | `PalEgg_Water_05` |
| 202 | `JetDragon` | 空渦龍 | 20 | `PalEgg_Dragon` | `PalEgg_Dragon_05` | 5 | huge | 2 | 巨大龍息帕魯蛋 | `PalEgg_Dragon_05` |
| 203 | `KingWhale` | 奧滄鯨 | 10 | `PalEgg_Water` | `PalEgg_Water_05` | 5 | huge | 2 | 巨大潤澤帕魯蛋 | `PalEgg_Water_05` |
| — | `YakushimaBoss001` | 克蘇魯之眼 | 6 | `PalEgg_Dark` | `PalEgg_Dark_03` | 3 | large | 1.1 | 大型暗黑帕魯蛋 | `PalEgg_Dark_03` |
| — | `YakushimaBoss001_Small` | 惡魔眼 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `—` |
| — | `YakushimaMonster001` | 綠史萊姆 | 3 | `PalEgg_Leaf` | `PalEgg_Leaf_02` | 2 | normal | 0.9 | 新綠帕魯蛋 | `—` |
| — | `YakushimaMonster001_Blue` | 藍史萊姆 | 3 | `PalEgg_Water` | `PalEgg_Water_02` | 2 | normal | 0.9 | 潤澤帕魯蛋 | `—` |
| — | `YakushimaMonster001_Pink` | 夜明史萊姆 | 4 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `—` |
| — | `YakushimaMonster001_Purple` | 紫史萊姆 | 3 | `PalEgg_Dark` | `PalEgg_Dark_02` | 2 | normal | 0.9 | 暗黑帕魯蛋 | `—` |
| — | `YakushimaMonster001_Rainbow` | 彩虹史萊姆 | 4 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `—` |
| — | `YakushimaMonster001_Red` | 紅史萊姆 | 3 | `PalEgg_Fire` | `PalEgg_Fire_02` | 2 | normal | 0.9 | 火熱帕魯蛋 | `—` |
| — | `YakushimaMonster002` | 附魔劍 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `—` |
| — | `YakushimaMonster003` | 洞穴蝙蝠 | 3 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `—` |
| — | `YakushimaMonster003_Purple` | 夜明蝙蝠 | 4 | `PalEgg_Normal` | `PalEgg_Normal_02` | 2 | normal | 0.9 | 平凡帕魯蛋 | `—` |

## 7. 與既有報告的勘誤

| 既有報告與位置 | 原述 | 勘誤 | 等級 |
| --- | --- | --- | --- |
| `docs/adr/0001-*.md`（Considered Options／Consequences），以及 `palworld-data-sources.md` §5（圖示來源表 wiki.gg 列） | wiki.gg 公開圖檔採 `CC-BY-SA-4.0`，附署名即可使用 | wiki.gg 的遊戲圖示檔頁明文標示著作權屬 Pocketpair，以合理使用名義上傳。全站 CC BY-SA 只適用於可合法授權的內容。這些圖示**不在** CC BY-SA 授權範圍內 | A |
| `palworld-data-sources.md` §5 與 ADR-0001 白名單中的 PalCalc 圖示（以 `MIT` 標示） | PalCalc 頭像可視為 MIT 來源 | PalCalc 的 MIT 只涵蓋程式碼（data-sources 表格已註明美術 IP 屬 Pocketpair，但 ADR 與拆包工具的 `LicenseId = "MIT"` 仍把圖片標為 MIT）。另外 PalCalc 沒有任何帕魯蛋圖示 | A |
| `palworld-data-sources.md` §5、§6（「自主解包…直接匯出 PNG」）與拆包工具 `LocalClientPalIconSourceProvider` | 客戶端 pak 可直接以 CUE4Parse 讀貼圖 | 客戶端 `Pal-Windows.pak` 是 unversioned properties，沒有 `.usmap` 時 CUE4Parse 拋出 `ParserException`。必須提供 usmap，或改用 5.3 的原始結構解析 | A |
| `palworld-v1-game-systems.md` §8（功能對照表「蛋種：palworld.wiki.gg PalBreeding.palEgg」） | 以 wiki.gg 作為蛋種與體積來源 | wiki.gg 有 7 筆與 v1.0.5 拆包不符、6 筆缺漏。蛋種應改由拆包推導（現行 `pals.json` 已是如此） | A |
| `palworld-v1-game-systems.md` §6.1 表格 `Cake` 列 | 列為 `DA_BreedingItemEffectData` 的值 | `Cake` 不在 `ItemEffectMap` 中，1／0 為 C++ 預設值（數值本身沒有錯，來源需更正） | A |
| `palworld-v1-game-systems.md` §6.2 | 突變為配種中的一次判定（未說明是否取代） | Palpedia 稱「額外的突變蛋」，PalCalc 稱在子代生成中取代。兩說並列 | C／D |
| `GLOSSARY.md` 1.2「帕魯蛋」 | 分為「普通、大型、巨大」三種體積 | 官方只有「大型」「巨大」兩個前綴，tier 1–2 沒有名稱。「普通」若要用作介面文字，需列為自創用語（本研究不修改 GLOSSARY） | A |

## 8. 未解問題與遊戲內實測步驟

- **Q1：古代文明配種器每輪消耗幾個蛋糕？蔬菜蛋糕是否仍產 2 顆？**
  步驟：建好古代文明配種器並供電，放入 1 公 1 母，箱內只放 10 個蔬菜蛋糕。等箱內蛋糕歸零後，數設施孵化格與帕魯終端新增的帕魯數；預期為 20。再以 10 個標準蛋糕重做一次，預期為 10。
- **Q2：「提升稀有技能遺傳率」是什麼？**
  步驟：用同一對親代（各帶 2 個 Rank 4 被動與 2 個普通被動），分別在配種牧場與古代文明配種器各產 100 顆蛋，都用標準蛋糕。統計子代繼承到的 Rank 4 被動數量與被動總數，以卡方檢定比較兩組。也要另外統計遺傳技（主動技）的繼承率，因為「技能」可能指主動技。
- **Q3：頭目子代的蛋階是否依 `BOSS_` 稀有度決定？**
  步驟：以稀有度 ≤2、`BOSS_` 稀有度 ≥8 的物種（如 `BeardedDragon`，一般稀有度 0、頭目 7；或 `ChickenPal`，1→5）大量配種，觀察頭目子代的蛋名稱是「大型」還是「巨大」。也可以讓連理龍在隊伍中撿蛋，觀察轉換後的蛋大小。
- **Q4：不祥帕魯蛋孵出的帕魯有什麼特殊之處？**
  步驟：在世界樹區域撿 20 顆不祥帕魯蛋並孵化，記錄被動技能是否含世界樹限定的 7 項 Rank 5 被動，以及頭目比例。依生成器設定，一般形態與 `BOSS_` 的權重比約為 10:0.3。
- **Q5：突變蛋是取代還是額外？**
  步驟：用標準蛋糕產 300 顆蛋，記錄消耗的蛋糕數與蛋的總數。若蛋數等於蛋糕數，代表突變是取代；若蛋數略多（約 1%），代表突變是額外產出。
- **Q6：孵出等級與孵化時間公式**：在普通預設下以帕魯蛋孵化器（溫度舒適）各孵 1 顆 tier 1、3、5 的蛋，計時並記錄孵出等級。預期時間約 5／30／60 分鐘的一半（溫差 0 時倍率 ×2.0），等級預期為 1。
- **Q7：配種牧場的蛋放置上限**：不撿蛋持續配種，記錄停止時地上的蛋數。wiki.gg 記為 20，對應 `SlotFull`。

## 9. 來源清單

**本機一手來源（A／B）**
- 伺服器 `.cache/palworld-server/Pal/Content/Paks/Pal-LinuxServer.pak`（buildId 25247047）：上述資料表與藍圖。
- 伺服器執行檔 `Pal/Binaries/Linux/PalServer-Linux-Shipping`：`strings` 反射名稱。
- 客戶端 `Pal-Windows.pak`（buildId 25246127，gameVersion 1.0.5.102999）：蛋圖示貼圖（唯讀實測）。
- `data/palworld/pals.json`、`items.json`、`passives.json`、`partner-skills.json`、`l10n/{zh-Hant,en,ja}.json`；`tools/PalworldExtractor/src/PalworldExtractor.Cli/Extract/CoreDataExtractor.cs`、`Assets/IPalIconSourceProvider.cs`。

**第三方**
- PalCalc `evidence.md`（1.0.5.102999，審查 2026-10-21～29）：https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md
- PalCalc `assessment.md`：https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/assessment.md
- PalCalc `PALWORLD-BREEDING-MECHANICS.md`、`BuildDBProgram.cs`（usmap 產生步驟）、`LICENSE.txt`：https://github.com/tylercamp/palcalc
- palworld.wiki.gg「Breed」（最後編輯 2026-11-21）：https://palworld.wiki.gg/wiki/Breed
- palworld.wiki.gg「Ancient Hatchery」（1.0 新增，stub）：https://palworld.wiki.gg/wiki/Ancient_Hatchery
- palworld.wiki.gg 檔案頁與 API（`File:Common_Egg_icon.png` 等，2026-08-05／06 上傳；`siteinfo rightsinfo`；版權頁）：https://palworld.wiki.gg/api.php
- PalDB 繁中「古代文明配種器」（標示 v1.0.5，2026-09-15）：https://paldb.cc/tw/Ancient_Hatchery
- GameWith「古代文明の配合器」（更新 2026-11-23）：https://gamewith.jp/palworld/569294
- Palpedia Breeding Guide（標示 v1.0.4，過時一個小版本）：https://palpedia.com/guides/breeding
- AllThingsHow「Everything that changed about breeding in Palworld 1.0」（2026-07-12）：https://allthings.how/everything-that-changed-about-breeding-in-palworld-1-0/
- games.gg 繁中蛋糕與突變攻略（未標日期）：https://games.gg/zh-Hant/palworld/guides/palworld-10-指南所有新蛋糕及製作方法/
- Biligame Wiki「配种牧场」（內容屬 v0.x 早期，部分過時）：https://wiki.biligame.com/palworld/%E9%85%8D%E7%A7%8D%E7%89%A7%E5%9C%BA
- gamepedia.jp 特製蛋糕（製作設施說法）：https://gamepedia.jp/palworld/item/13898
