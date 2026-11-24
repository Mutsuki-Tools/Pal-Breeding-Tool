# 《幻獸帕魯》機制研究 R2：性別與性轉

> **遊戲基準版本**：buildId `25247047`／gameVersion `1.0.5.102999`（Linux 專用伺服器，Steam App 2394010）
> **研究日期**：2026-11-24
> **證據等級**：A＝拆包資料直接讀到；B＝僅執行檔反射名稱佐證；C＝多個獨立社群來源一致；D＝單一來源或推測。

---

## 摘要（影響配種計算的關鍵結論）

1. **子代性別只看「子代物種」的 `MaleProbability`**，與雙親性別無關。資料表存的是百分比整數（`50` 代表 50%），拆包工具輸出的 `pals.json` 已除以 100。〔資料欄位：A；判定邏輯：D（PalCalc 原生反組譯，單一來源；與本機資料一致）〕
2. **299 個可收錄物種全部都有雄、雌兩種性別**：沒有無性別、也沒有單一性別的物種。最偏的是 10%（女皇蜂、騎士蜂、貝菈諾娃、貝菈露潔）與 90%（君王美露帕、冰帝美露帕）。255 種為 50/50，44 種不均等（共 14 種比例值）。〔A〕
3. **頭目帕魯的性別比和一般個體相同**：289 個 `BOSS_` 列的 `MaleProbability` 全部等於對應物種列。只有不可捕捉的特殊對手會固定性別：高塔頭目、突襲頭目與任務用個體（10 列全雌、8 列全雄），另有 3 列 NPC 帕魯為無性別（`-1`）。〔A〕
4. **配種牧場要求一雄一雌**：停止原因列舉含 `EPalBreedStoppedReason::GenderMismatch`。牧場介面會分別計算雄、雌數量，任一方為 0 就顯示「♂和♀未能配對。」〔列舉：B；介面邏輯：A（藍圖位元組碼）〕
5. **性別限定的特殊配種全遊戲只有 2 列**（`DT_PalCombiUnique` 258 列中的第 80、81 列）：闇巫貓♂＋焰巫狐♀ → 幽巫狐；闇巫貓♀＋焰巫狐♂ → 熾巫貓。其餘 256 列的親代性別欄位皆為 `EPalGenderType::None`，在這張表中代表「不限」。〔A〕
6. **帕魯性轉藥（`PalGenderReverse`）只能在帕魯手術台使用**，而且只能對**隊伍帕魯**使用。每次消耗 1 個，**不收金幣**。介面上只有兩個條件：性別不是 `None`，以及持有至少 1 個性轉藥。傳說、頭目帕魯、幸運帕魯、聯動帕魯都不受限制，可以反覆使用。拆包資料裡找不到冷卻或次數限制。〔介面條件：A（藍圖位元組碼）；伺服器端是否另有檢查：未知〕
7. **取得方式**：無法製作。可在懸賞商店用 7 個「通緝犯討伐証明」購買，或在競技場商店用 35 張「戰鬥券」購買，兩者都不限購（`Stock = 0`）。另外也會出現在 18 種敵方營地寶箱、2 級打撈與 5 種古代遺物回收表中。〔A；「不限購」的語意判讀：D〕
8. **帕魯手術台**：科技等級 38 解鎖，花 3 點科技點。建造材料是精煉金屬錠 ×30、優質布 ×20、腐蝕溶劑 ×10，建造工作量 1000。手術台可以做兩件事：「移植被動技能」（54 項，要金幣或植入體）與「更改性別」（要性轉藥）。拆包資料沒有任何手術耗時參數，介面送出後直接完成。〔A〕
9. **規劃器建議**：每次性轉的成本固定為 1 個性轉藥，前提是已解鎖科技 38 並蓋好手術台。可以把 1 個性轉藥換算成 7 個通緝犯討伐証明或 35 張戰鬥券。若不用性轉藥，想取得指定性別的期望蛋數為 1/p（例：女皇蜂♂ 需 10 顆）。

---

## 範圍

本報告涵蓋：性別比例來源與意義（含全部 299 物種逐物種表）、帕魯性轉藥、帕魯手術台、不可性轉的對象、配種的性別條件與子代性別決定，以及執行檔中與性別變更相關的反射名稱。被動技能手術的 54 項清單與金幣價格已見於既有報告 `palworld-v1-game-systems.md` §7.1，本報告只在相關處引用，不重複列出。

## 方法與來源

- **拆包資料（A）**：在暫存目錄建立一次性 .NET 9 主控台專案（CUE4Parse 1.2.2，`ReadScriptData = true`），直接讀取 `Pal-LinuxServer.pak`，傾印以下資產：
  - 資料表：`DT_PalMonsterParameter`（753 列）、`DT_PalCombiUnique`（258 列）、`DT_ItemDataTable`、`DT_ItemLotteryDataTable`、`DT_ItemShopCreateData(_Common)`、`DT_ItemShopSettingData`、`DT_BuildObjectDataTable`、`DT_MapObjectMasterDataTable`、`DT_TechnologyRecipeUnlock`、`DT_OperatingTablePassiveSkillDataTable`。
  - 遊戲設定：`BP_PalGameSetting` CDO。
  - 藍圖：`BP_BuildObject_OperatingTable`、`BP_EnemyCampObject_OperatingTable`、`BP_PlayerGenderChanger`、`FNBP_DoctorSurgi`。
  - 介面藍圖（含 Kismet 位元組碼）：`WBP_OperatingTable`、`WBP_OperatingTable_TabPage`、`WBP_PalWork_BreedFarm`。
  - 文字表：`L10N/zh-Hant|en/.../DT_UI_Common_Text_Common` 等。
  - 另以位元組搜尋 `Pal/Content/Pal/` 下所有封裝，列出引用 `PalGenderReverse`、`OperatingTable`、`ReverseGender` 與相關文字鍵的資產。
- **執行檔（B）**：以 `strings`（ASCII 與 UTF-16LE）讀取 `PalServer-Linux-Shipping` 的 Unreal 反射名稱。
- **本機既有輸出**：`data/palworld/pals.json`、`breeding.json`、`items.json`、`l10n/*.json`、`.cache/probe-report.json`。
- **第三方一手分析**：tylercamp/palcalc 的 `evidence.md`（對 1.0.5.102999 Windows 版的原生反組譯，審查期間 2026-10-21～10-29）。
- **網路社群**：palworld.wiki.gg、paldb.cc（繁中，v1.0.5，2026-09-15 更新）、allthings.how（2026-07-18 更新）、gamepedia.jp（日文，Ver.1.0，2026-08-07 更新）、Steam 討論區（2024-01，搶先體驗早期）。巴哈姆特、GameWith、Game8 日文版、wikiwiki.jp 的相關頁面在搜尋中沒有找到，或連結已失效（wikiwiki 回傳 404），因此未能引用。

---

## 1. 性別比例（`MaleProbability`）

### 1.1 來源欄位與意義

- 欄位是 `DT_PalMonsterParameter` 每列的 `MaleProbability`，型別為整數百分比。拆包工具 `CoreDataExtractor` 把它除以 100 後寫入 `pals.json` 的 `maleProbability`；299 物種逐一比對，兩者完全一致。〔A〕
- **它就是子代出生時為雄性的機率**。依 PalCalc 反組譯：子代物種確定後，輔助函式 `0x142e89200` 依**子代物種**的 `MaleProbability` 擲骰；負值代表無性別，100 為必雄，0 為必雌，其餘依亂數判定。一般配種、孵化與拾取路線都套用同一邏輯。〔D：單一來源反組譯，但與本機資料表的值域一致〕
- 在 `DT_PalMonsterParameter` 的 753 列中，值域如下：

| 值 | 列數 | 說明 |
| :--- | ---: | :--- |
| `-1` | 3 | 無性別（`EPalGenderType::None`）：`GYM_ElecPanda_Otomo`、`POLICE_ThunderDog`、`POLICE_HawkBird`，皆為 NPC 隨從帕魯 |
| `0` | 10 | 必定雌性：高塔頭目與突襲頭目（見 §1.3） |
| `100` | 8 | 必定雄性：高塔頭目與任務個體（見 §1.3） |
| 10～90 | 732 | 一般物種、`BOSS_`、`PREDATOR_`、`SUMMON_` 等列 |

- 性別列舉的數值是 `None = 0`、`Male = 1`、`Female = 2`。這是從配種牧場介面位元組碼中的 `GetGenderType` 與 `ByteConst 1/2` 比較推得。〔A〕

### 1.2 可收錄物種（299 種）的分布

| 雄性機率 | 物種數 | 物種（官方繁中） |
| :---: | :---: | :--- |
| 10% | 4 | 騎士蜂、女皇蜂、貝菈諾娃、貝菈露潔 |
| 20% | 4 | 波霸牛、雷鳴童子、天陰童子、輝月伊 |
| 30% | 7 | 博愛蜥、春彩娘、塞赫麥特、紅菇娘、墨羅娜、百合女王、黑月女王 |
| 38% | 1 | 幽戀娜 |
| 40% | 12 | 莉歐·莉涅、莉芳、紫狐嬌、顎莉絲、妮瞅莎、梅莉姆、魅愛莉、碧艾莉、蒲蒲飛芽、嚇絲妮、兔繡袖、梅杜娜 |
| 42% | 1 | 桃晶鯨 |
| 50% | 255 | 其餘全部（含全部傳說與 11 隻聯動帕魯） |
| 55% | 1 | 菇咚 |
| 58% | 1 | 涼晶鯨 |
| 60% | 6 | 密林陶洛斯、冰峰陶洛斯、盜影鴉、燎火舞伶、霜牙王、夜蔓爵 |
| 70% | 2 | 泰鋒、丹烽 |
| 80% | 1 | 旺財 |
| 85% | 2 | 鎧格力斯、格魯力斯 |
| 90% | 2 | 君王美露帕、冰帝美露帕 |

〔A〕**結論：沒有任何可取得物種是無性別或單一性別。**

### 1.3 頭目、稀有與特殊個體

- **頭目帕魯（`BOSS_` 列）**：289 個 `BOSS_` 列的 `MaleProbability` 全部等於對應物種列，沒有任何差異。缺少 `BOSS_` 列的 10 種都是聯動帕魯。〔A〕
- **幸運帕魯**：資料表中沒有獨立列。幸運帕魯是個體被賦予「稀有」被動技能，性別仍依物種列判定。拆包資料中沒有找到幸運帕魯另有性別規則的跡象。〔資料表無獨立列：A；「沒有其他規則」：D〕
- **固定性別的特殊對手**（除註明者外皆 `IsUncapturable = true`，無法捕捉，不影響玩家持有的個體）：

| 內部列 | 值 | 物種本身比例 | 類別 |
| :--- | :---: | :---: | :--- |
| `RAID_NightLady`、`RAID_NightLady_Dark`、`RAID_NightLady_Dark_2` | 0（全雌） | 10% | 突襲頭目 |
| `GYM_ElecPanda`、`GYM_ElecPanda_2` | 0 | 50% | 高塔頭目 |
| `GYM_LilyQueen`、`GYM_LilyQueen_2` | 0 | 30% | 高塔頭目 |
| `GYM_MoonQueen`、`GYM_MoonQueen_2` | 0 | 20% | 高塔頭目 |
| `GYM_MoonQueen_2_Servant` | 0 | 20% | 高塔頭目隨從（此列 `IsUncapturable = false`） |
| `GYM_BlackGriffon`、`_2`、`_2_Avatar` | 100（全雄） | 50% | 高塔頭目 |
| `GYM_Horus`、`GYM_Horus_2` | 100 | 50% | 高塔頭目 |
| `GYM_ThunderDragonMan`、`_2` | 100 | 50% | 高塔頭目 |
| `PREDATOR_FlowerRabbit_Quest` | 100 | 50% | 任務個體 |

〔A〕打倒突襲頭目後取得的帕魯蛋，孵出的是一般物種 `NightLady`／`NightLady_Dark`，依 10% 判定性別。〔物種來源 `raid_egg`：A；「依物種列判定」：D〕

---

## 2. 帕魯性轉藥（`PalGenderReverse`）

### 2.1 名稱與道具屬性

| 項目 | 值 | 等級 |
| :--- | :--- | :---: |
| 官方名稱 | 繁中「帕魯性轉藥」／英 Pal Reverser／日 パルリバーサー | A |
| 說明文字 | 繁中說明的末句指明，可在「帕魯手術台」使用 | A |
| `TypeA`／`TypeB` | `Consume`／`ConsumeOther`（不是一般可直接使用的食物或藥品類） | A |
| `Rarity`／`Rank` | 3／4 | A |
| `Price`（賣價基準） | 10 | A |
| `MaxStackCount` | 9999 | A |
| `bNotConsumed` | `false`（使用即消耗） | A |
| `bEnableHandcraft` | `false`；`DT_ItemRecipeDataTable` 中無配方 → **無法製作** | A |
| 遊戲設定 | `BP_PalGameSetting.PalReverseGenderItemID = PalGenderReverse` | A |

> 稀有度的說法有衝突：palworld.wiki.gg 標為 Legendary，paldb.cc 標為「史詩」。原始欄位是 `Rarity = 3`、`Rank = 4`，兩站大概分別依據不同欄位，不影響機制。

### 2.2 取得方式

**商店（`DT_ItemShopCreateData_Common` × `DT_ItemShopSettingData`）〔A〕**

| 商店列 | 貨幣（官方繁中） | 價格 | 商品類型 | 庫存 |
| :--- | :--- | :---: | :--- | :--- |
| `Bounty_Shop_1` | `BountyProof_1`（通緝犯討伐証明） | 7 | `Normal` | `Stock = 0` |
| `Arena_Shop_1` | `BattleTicket`（戰鬥券） | 35 | `Normal` | `Stock = 0` |

- 同一張懸賞商店表中，植入體是 `OnlyPurchaseOne`（只能買一次），性轉藥則是 `Normal`。`Stock = 0` 應代表不限庫存。〔欄位：A；不限購的判讀：D〕
- 其餘 36 個商店列（村莊、流浪商人、商隊、地下城等）都**沒有**性轉藥。paldb 把它歸在「流浪商人」分類，實際上只出現在上面兩個商店。〔A〕

**掉落／抽選表（`DT_ItemLotteryDataTable`，比例為同一 `FieldName`＋`SlotNo` 內的權重占比）〔A；與 paldb 公布的機率一致〕**

| 來源欄位 | 機率（每格抽中時） | 數量 |
| :--- | :---: | :---: |
| 敵方營地：`EnemyCamp_Grass01`、`Desert01`、`Desert02`、`Forest01`、`Forest01_02`、`Volcano01_02`、`Snow01`、`Snow02`、`Sakurajima01`、`Grass_Seabase01`、`Snow_Seabase01`、`Volcano_Seabase01` | 2.0% | 1 |
| `EnemyCamp_Desert_Seabase01` | 2.06% | 1 |
| `EnemyCamp_Sakurajima01_02` | 1.90% | 1–2 |
| `EnemyCamp_Volcano01` | 1.57% | 1 |
| `EnemyCamp_Skyisland_01` | 1.38% | 1–2 |
| `EnemyCamp_Sakurajima_Seabase01` | 1.05% | 1–2 |
| `EnemyCamp_Yamijima_Seabase01` | 0.92% | 1–2 |
| 打撈 `Salvage_Rank1` | 3.47% | 1 |
| 打撈 `Salvage_Rank2` | 8.85% | 1 |
| 古代遺物回收 `AncientRelicRecycler_WorldTreeRelic_01`～`05`（第 10、11、12 格） | 每格 2.67% | 1 |

- 有網路文章（allthings.how）提到「高等級區域的釣魚垃圾堆」，但釣魚相關資料表中沒有 `PalGenderReverse`，**此說法查無資料佐證**。〔A（否定）〕

### 2.3 使用地點與操作

- **一定要在帕魯手術台使用**。〔A〕
  1. 道具說明文字明寫使用地點。
  2. 手術台介面 `WBP_OperatingTable` 的位元組碼呼叫 `PalMapObjectOperatingTableModel:RequestReverseGender(CurrentHandle)`。這個模型類別就是 `BP_BuildObject_OperatingTable` 的 `ConcreteModelClass`。
  3. 執行檔中沒有任何從背包直接使用性轉藥的反射名稱。〔B〕
- **只能對隊伍帕魯使用**：介面上的帕魯清單由 `PalUtility:GetOtomoHolderComponent` → `PalOtomoHolderComponentBase:GetSlots` 建立（5 個 `WBP_Menu_PalList`）。帕魯終端內或在據點工作的帕魯不會出現在清單中。〔A；多個英文攻略也這樣描述：C〕
- **按鈕啟用條件**（`WBP_OperatingTable_TabPage` 的函式 `Update Button State`，性別分頁）〔A〕：
  1. `GetGenderType() != None`。若性別是 `None`，按鈕隱藏，並顯示 `OPERATINGTABLE_Error_CantReverseGender`（繁中「此角色無法更改性別」）。
  2. `CollectLocalPlayerControllableItemInfos([PalReverseGenderItemID])` 不為空，也就是持有至少 1 個性轉藥。
  3. **性別分頁不檢查金幣**。金幣比較（`GetNowMoney >= CurrentRequireMoney`）只出現在被動技能分頁。
- **成本**：每次 1 個性轉藥，0 金幣。〔介面：A；伺服器端實際扣除數量：D（社群一致描述為消耗 1 個，C）〕
- **結果通知**：`NotifyOperatingGenderComplete_ToClient`、`OnOperatingGenderComplete`，以及 `PalIndividualCharacterParameter.OnGenderUpdateDelegate`。介面收到通知後播放 `Anm_GenderChange` 動畫，沒有任何計時器或等待參數。〔B＋A〕

### 2.4 冷卻、次數與重複使用

- 在拆包資料與執行檔反射名稱中，**都找不到**手術台性轉的冷卻、每日次數或每隻帕魯次數限制。〔A／B（否定性證據）〕
- 文字表中有 `OPERATINGTABLE_Error_Operated`（英文意思是「這隻帕魯已經動過手術」），但繁中只有占位字串 "zh-hant text"。這個鍵**不在**任何藍圖或伺服器執行檔中被引用，判定為未使用的殘留文字。〔A〕
- `DoctorMaxSurgiCountInDay = 1`（`BP_PalGameSetting`）屬於另一個系統：對話型醫生 NPC 的隨機手術（`EPalNPCTalkUIType::Doctor`、`RequestDoctorSurgi_ToServer`、`FNBP_DoctorSurgi`）。它的作用對象是召喚中的帕魯，效果是隨機獲得或失去被動技能，或讓潛力值全體變動（文字鍵 `LOG_DOCTOR_GET_PASSIVE`／`LOST_PASSIVE`／`TALENT_UP`）。**與性轉無關，不要混淆。**〔A〕
- **對已性轉的個體再次使用**：介面條件只看性別是否為 `None`，因此可以再次使用，性別會再翻轉一次，再消耗 1 個。〔介面：A；實際行為：C（allthings.how 等多篇一致）〕

---

## 3. 帕魯手術台（`OperatingTable`）

| 項目 | 值 | 來源 | 等級 |
| :--- | :--- | :--- | :---: |
| 官方名稱 | 帕魯手術台／Pal Surgery Table／パル手術台 | `MAPOBJECT_NAME_OperatingTable` | A |
| 解鎖 | 科技等級 38（`LevelCap = 38`），花 3 點科技點；不需先打倒高塔頭目，也沒有前置科技 | `DT_TechnologyRecipeUnlock` | A |
| 建造材料 | 精煉金屬錠（`IronIngot`）×30、優質布（`Cloth2`）×20、腐蝕溶劑（`Corrosive_Solvent`）×10 | `DT_BuildObjectDataTable` | A |
| 建造工作量 | `RequiredBuildWorkAmount = 1000` | 同上 | A |
| 分類 | `TypeA = Pal`、介面分類 `PalTraining`；`bBelongToBaseCamp = true`（屬於據點）；`bIsInstallOnlyInDoor = false` | 同上、`DT_MapObjectMasterDataTable` | A |
| 耐久 | HP 5000（PvP 5000）、防禦 3（PvP 25） | `DT_MapObjectMasterDataTable` | A |
| 能源 | 不需要（`RequiredEnergyType = None`） | `DT_BuildObjectDataTable` | A |
| 可執行操作 | ①移植被動技能（`OPERATINGTABLE_Tab_Passive`，54 項）②更改性別（`OPERATINGTABLE_Tab_Gender`） | UI 文字、`DT_OperatingTablePassiveSkillDataTable` | A |
| 操作耗時 | 拆包資料沒有手術時間參數，送出請求後由伺服器通知完成 | 介面位元組碼 | A（否定）／C |
| 其他 | 藍圖上另掛有 `PalMapObjectMedicalPalBedParameterComponent`（`AdditionalHealingRate = 2.5`），實際作用未驗證 | `BP_BuildObject_OperatingTable` | A（欄位）／D（作用） |

- 科學家營地與海上獵人基地裡也有 `EnemyCamp_OperatingTable`，但只是裝飾物件：沒有模型類別，也沒有可互動元件，不能使用。〔A〕
- 被動移植的金幣價格與植入體需求，見既有報告 §7.1（本次以 `DT_OperatingTablePassiveSkillDataTable` 54 列再次確認，例如 `PAL_ALLAttack_up1` 的 `Price = 10000`）。

---

## 4. 哪些帕魯不能性轉

**唯一的拆包條件是性別為 `EPalGenderType::None`。** 依 §1 的資料，玩家能合法取得的 299 種物種都不會是 `None`，因此：

| 類別 | 能否性轉 | 依據 | 等級 |
| :--- | :---: | :--- | :---: |
| 一般物種（含亞種） | 可 | 介面只檢查 `None` | A |
| 傳說帕魯（聖光騎士、混沌騎士、喚冬獸、喚夜獸、海皇鯨、空渦龍） | 可 | 物種比例 50/50，非 `None` | A（介面條件）／未見反例 |
| 頭目帕魯 | 可 | 同上；`BOSS_` 列比例與物種列相同 | A |
| 幸運帕魯 | 可 | 沒有獨立性別規則 | A（條件）／D（實機） |
| 突變帕魯蛋孵出的個體 | 可（只要有性別） | 同上；但突變路線如何指定性別尚未完全確認（見未解問題） | D |
| 聯動帕魯（11 隻） | 可 | 比例 50/50 | A |
| 突襲頭目蛋孵出的個體（貝菈諾娃、貝菈露潔、傑諾多蘭、歿殃、默世鹿） | 可 | 依一般物種列判定性別 | A／D |
| NPC 無性別帕魯（`GYM_ElecPanda_Otomo`、`POLICE_ThunderDog`、`POLICE_HawkBird`） | **不可** | `MaleProbability = -1` → `None`。後兩列 `IsUncapturable = false`，但玩家能否實際持有不明 | A（條件）／D（可否持有） |
| 不在隊伍中的帕魯 | 暫時不可 | 清單只列隊伍帕魯，移入隊伍後即可 | A |

> 執行檔有 `IsPal`、`IsRaidBoss` 等一般欄位，但找不到任何「禁止性轉」的物種旗標或資料表。**伺服器端 `RequestReverseGender_ServerInternal` 的實際檢查無法從已移除符號的執行檔確認**，只能確定介面層的條件。

---

## 5. 配種中的性別條件

### 5.1 配種牧場的一雄一雌檢查

- 停止原因列舉 `EPalBreedStoppedReason`：`None`、`NoPair`、`GenderMismatch`、`NoItem`、`NoPower`、`SlotFull`。〔B〕
- 配種牧場介面 `WBP_PalWork_BreedFarm` 的函式 `On Updated Worker Pal` 會分別計算指派帕魯中的雄性（`GenderType == 1`）與雌性（`== 2`）數量。只要 `MaleCount > 0 && FemaleCount > 0` 不成立，就顯示 `BREEDFARM_NO_MATE`（繁中「♂和♀未能配對。」）。〔A〕
- 推論：兩隻同性別時，伺服器以 `GenderMismatch` 停止；不足兩隻時為 `NoPair`；缺少蛋糕時為 `NoItem`（對應介面文字「蛋糕不足」）。各列舉值與介面文字的對應屬於推論。〔D〕
- 同物種配種（例如兩隻棉悠悠）同樣需要一雄一雌，社群也一致這樣描述。〔C〕
- 古代文明配種器另有 `EPalWorkType::AncientBreedFarm`，但沒有資料顯示它的性別規則不同。〔B／D〕

### 5.2 性別限定的特殊配種組合（`DT_PalCombiUnique` 全表）

| 列 | 親代 A（性別） | 親代 B（性別） | 子代 |
| :---: | :--- | :--- | :--- |
| 80 | `CatMage` 闇巫貓（♂ `Male`） | `FoxMage` 焰巫狐（♀ `Female`） | `FoxMage_Dark` 幽巫狐 |
| 81 | `CatMage` 闇巫貓（♀ `Female`） | `FoxMage` 焰巫狐（♂ `Male`） | `CatMage_Fire` 熾巫貓 |

- 其餘 256 列的 `ParentGenderA/B` 都是 `EPalGenderType::None`，在這張表中代表**不限性別**。〔A〕
- 另外 7 列（第 58～64 列，`PinkKangaroo`、`BeardedDragon`、`BlackFurDragon`、`WaterLizard`、`ElecLion`、`GrassDragon`、`DarkMutant` 的同種自配）的子代不在 299 個可收錄物種中，已被拆包工具過濾；還有 1 列重複被去除。最後輸出 250 列，其中性別限定列與原始資料一致。〔A〕
- 因此，帕魯性轉藥在配種上的唯一「物種層級」用途是：**同一對闇巫貓＋焰巫狐，可透過性轉決定產出幽巫狐或熾巫貓**。其餘情況下，性轉只用來湊成一雄一雌。

### 5.3 子代性別的決定方式

- 子代物種確定後，**只依子代物種的 `MaleProbability` 擲骰**，雙親性別不影響子代性別。〔D：PalCalc 反組譯 `0x142e89200`；本機無反證〕
- 蛋糕（`DA_BreedingItemEffectData`）沒有任何性別相關欄位，因此蛋糕不影響性別比。〔A〕
- PalCalc 指出，突變路線呼叫的 `0x142e73be0` 在保留下來的程式碼中**沒有指定性別**。突變帕魯蛋的性別如何決定仍待確認。〔D〕

---

## 6. 執行檔中與性別相關的反射名稱

| 名稱 | 代表 | 判定依據 | 等級 |
| :--- | :--- | :--- | :---: |
| `UPalPlayerGenderChanger`、`GenderChanger`、`GenderChangerClass`、`BP_PlayerGenderChanger` | **玩家角色**男女體型的動畫資產切換器 | `BP_PlayerGenderChanger` CDO 只有 `MaleCharacterParams` 等（玩家武器動畫藍圖對照表），路徑在 `Character/Player/` | A |
| `FPlayerGenderParams`、`FOverridePlayerGenderParams`、`BodyShape` | 玩家角色外觀參數 | 結構名稱；與玩家角色相關名稱相鄰 | B |
| `RequestReverseGender`、`RequestReverseGender_ServerInternal` | **帕魯**性轉請求（手術台模型 `UPalMapObjectOperatingTableModel`） | 介面位元組碼呼叫 `PalMapObjectOperatingTableModel:RequestReverseGender` | A |
| `PalReverseGenderItemID` | 帕魯性轉所需道具 ID（遊戲設定） | `BP_PalGameSetting` 值為 `PalGenderReverse` | A |
| `NotifyOperatingGenderComplete_ToClient`、`OnOperatingGenderComplete`、`OnOperatingResultNotifiedDelegate` | 帕魯性轉完成通知（經 `PalPlayerState`） | 介面位元組碼綁定 | A／B |
| `OnGenderUpdateDelegate`、`GetGenderType`、`NewGender`、`GetSaveParameterValue_Gender` | **帕魯個體參數** `UPalIndividualCharacterParameter` 的性別讀寫與事件 | 介面位元組碼呼叫 `PalIndividualCharacterParameter:GetGenderType` | A |
| `EPalGenderType::None/Male/Female` | 帕魯性別列舉（0/1/2） | 介面比較常數 | A |
| `ParentGenderA`、`ParentGenderB` | 特殊配種表的親代性別欄位 | `DT_PalCombiUnique` | A |
| `EPalBreedStoppedReason::GenderMismatch` | 配種牧場性別不符停止原因 | 列舉名稱 | B |
| `bPrioritizeNoneGender` | 用途不明（與角色容器、NPC 名稱相鄰） | 僅名稱 | B／D |
| `DoctorMaxSurgiCountInDay`、`RequestDoctorSurgi_ToServer`、`Local_DoctorSurgiCount` | 醫生 NPC 隨機手術（與性別無關） | `FNBP_DoctorSurgi` 位元組碼 | A |

**結論**：`GenderChanger` 系列是玩家角色的男女外觀；帕魯性轉走 `OperatingTableModel` 與 `ReverseGender` 系列。

---

## 7. 指定爭議：性轉藥是否必須透過手術台？是否有冷卻或次數限制？

| 爭點 | 各方說法 | 本研究證據 | 結論 |
| :--- | :--- | :--- | :--- |
| 是否必須用手術台 | palworld.wiki.gg、paldb、allthings.how、gamepedia.jp 一致寫「在手術台使用」 | 道具說明文字＋唯一呼叫點 `PalMapObjectOperatingTableModel:RequestReverseGender`；`TypeB = ConsumeOther`；執行檔沒有背包直接使用的路徑 | **必須用手術台**（A＋C） |
| 是否只限隊伍帕魯 | allthings.how、zestico 等英文攻略寫「必須在隊伍中」；wiki 未提 | 清單來源是 `GetOtomoHolderComponent().GetSlots()` | **只限隊伍帕魯**（A＋C） |
| 金幣成本 | gamepedia.jp 有一句話把被動移植與性別變更混寫成「花費金錢或道具」 | 性別分頁沒有金幣比較，只檢查性轉藥持有數 | **0 金幣**（A） |
| 冷卻／次數 | 各來源都沒有提到限制 | 拆包資料與反射名稱都沒有相關參數；`Error_Operated` 是未使用的殘留文字；`DoctorMaxSurgiCountInDay` 屬於醫生 NPC | **介面層無限制**（A／B，否定性證據）；伺服器端無法 100% 排除 |
| 解鎖等級 | 科技 36（多篇 v0.6.0 時期攻略與 gamepedia.jp）vs 38（paldb、wiki） | `LevelCap = 38` | **v1.0.5 為 38**（A）；36 可能是舊版數值（D） |

**規劃器計算建議**：

- 性轉藥數＝路線中「需要翻轉性別」的次數，每次 1 個，可重複，不必考慮冷卻。
- 前提：已解鎖科技 38、已建好手術台、目標帕魯放進隊伍。
- 若要顯示成本，可換算成 7 個通緝犯討伐証明或 35 張戰鬥券。
- 不用性轉藥時，取得指定性別的期望蛋數是 1/p（p 為該性別機率）。

---

## 8. 逐物種性別比例表（299 種）

- 「雄性 %」直接取自 `DT_PalMonsterParameter.MaleProbability`，「雌性 %」＝100－雄性。
- 「頭目列」欄：「同」表示 `BOSS_<ID>` 列的值與物種列相同；「—」表示沒有 `BOSS_` 列。
- 「傳說」依物種固定被動 `PassiveSkill1..4` 含 `Legend` 判定；「突襲頭目蛋」依 `pals.json` 的取得來源 `raid_egg` 判定。
- 排序依圖鑑編號，無圖鑑編號者（聯動帕魯）排在最後。〔整表：A〕

| 圖鑑編號 | 內部 ID | 官方繁中名稱 | 雄性 % | 雌性 % | 頭目列 | 備註 |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| 1 | `SheepBall` | 棉悠悠 | 50 | 50 | 同 |  |
| 2 | `PinkCat` | 搗蛋貓 | 50 | 50 | 同 |  |
| 3 | `ChickenPal` | 皮皮雞 | 50 | 50 | 同 |  |
| 4 | `Carbunclo` | 翠葉鼠 | 50 | 50 | 同 |  |
| 5 | `BluePlatypus` | 衝浪鴨 | 50 | 50 | 同 |  |
| 5B | `BluePlatypus_Fire` | 熱浪鴨 | 50 | 50 | 同 |  |
| 6 | `CuteFox` | 玉藻狐 | 50 | 50 | 同 |  |
| 7 | `FlyingManta` | 魯米兒 | 50 | 50 | 同 |  |
| 7B | `FlyingManta_Thunder` | 雷米兒 | 50 | 50 | 同 |  |
| 8 | `WoolFox` | 米露菲 | 50 | 50 | 同 |  |
| 9 | `KendoFrog` | 武道蛙 | 50 | 50 | 同 |  |
| 9B | `KendoFrog_Dark` | 極道蛙 | 50 | 50 | 同 |  |
| 10 | `LeafMomonga` | 達鼠泥 | 50 | 50 | 同 |  |
| 11 | `Ganesha` | 壺小象 | 50 | 50 | 同 |  |
| 12 | `PlantSlime` | 葉泥泥 | 50 | 50 | 同 |  |
| 12 | `PlantSlime_Flower` | 葉泥泥 | 50 | 50 | 同 |  |
| 13 | `SamuraiDog` | 宗銘丸 | 50 | 50 | 同 |  |
| 14 | `CloverFairy` | 幸葉茸 | 50 | 50 | 同 |  |
| 15 | `Hedgehog` | 電棘鼠 | 50 | 50 | 同 |  |
| 15B | `Hedgehog_Ice` | 冰刺鼠 | 50 | 50 | 同 |  |
| 16 | `NegativeKoala` | 瞅什魔 | 50 | 50 | 同 |  |
| 17 | `Penguin` | 企丸丸 | 50 | 50 | 同 |  |
| 17B | `Penguin_Electric` | 閃丸丸 | 50 | 50 | 同 |  |
| 18 | `CaptainPenguin` | 企丸王 | 50 | 50 | 同 |  |
| 18B | `CaptainPenguin_Black` | 閃丸王 | 50 | 50 | 同 |  |
| 19 | `WizardOwl` | 啼卡爾 | 50 | 50 | 同 |  |
| 20 | `Alpaca` | 美露帕 | 50 | 50 | 同 |  |
| 21 | `KingAlpaca` | 君王美露帕 | 90 | 10 | 同 |  |
| 21B | `KingAlpaca_Ice` | 冰帝美露帕 | 90 | 10 | 同 |  |
| 22 | `DreamDemon` | 寐魔 | 50 | 50 | 同 |  |
| 23 | `Monkey` | 新葉猿 | 50 | 50 | 同 |  |
| 23B | `Monkey_Fire` | 秋葉猿 | 50 | 50 | 同 |  |
| 24 | `NightFox` | 露娜蒂 | 50 | 50 | 同 |  |
| 25 | `LavaGirl` | 融焰娘 | 50 | 50 | 同 |  |
| 26 | `FlameBambi` | 燎火鹿 | 50 | 50 | 同 |  |
| 27 | `Bastet` | 喵絲特 | 50 | 50 | 同 |  |
| 27B | `Bastet_Ice` | 冰絲特 | 50 | 50 | 同 |  |
| 28 | `Boar` | 草莽豬 | 50 | 50 | 同 |  |
| 29 | `Kitsunebi` | 火絨狐 | 50 | 50 | 同 |  |
| 29B | `Kitsunebi_Ice` | 雪絨狐 | 50 | 50 | 同 |  |
| 30 | `NegativeOctopus` | 勾魂魷 | 50 | 50 | 同 |  |
| 30B | `NegativeOctopus_Neutral` | 蝕魂魷 | 50 | 50 | 同 |  |
| 31 | `CuteMole` | 遁地鼠 | 50 | 50 | 同 |  |
| 32 | `Deer` | 紫霞鹿 | 50 | 50 | 同 |  |
| 32B | `Deer_Ground` | 祇岳鹿 | 50 | 50 | 同 |  |
| 33 | `Garm` | 獵狼 | 50 | 50 | 同 |  |
| 34 | `BerryGoat` | 灌木羊 | 50 | 50 | 同 |  |
| 34B | `BerryGoat_Dark` | 鬱木羊 | 50 | 50 | 同 |  |
| 35 | `MopBaby` | 毛撣兒 | 50 | 50 | 同 |  |
| 36 | `MopKing` | 毛老爹 | 50 | 50 | 同 |  |
| 37 | `TentacleTurtle` | 盔盔仔 | 50 | 50 | 同 |  |
| 37B | `TentacleTurtle_Ground` | 金盔仔 | 50 | 50 | 同 |  |
| 38 | `WindChimes` | 吊縛靈 | 50 | 50 | 同 |  |
| 38B | `WindChimes_Ice` | 冰縛靈 | 50 | 50 | 同 |  |
| 39 | `SweetsSheep` | 棉花糖 | 50 | 50 | 同 |  |
| 39B | `SweetsSheep_Ground` | 可可棉花糖 | 50 | 50 | 同 |  |
| 40 | `CowPal` | 波霸牛 | 20 | 80 | 同 |  |
| 41 | `BlueDragon` | 碧海龍 | 50 | 50 | 同 |  |
| 41B | `BlueDragon_Ice` | 碧月龍 | 50 | 50 | 同 |  |
| 42 | `ElecCat` | 伏特喵 | 50 | 50 | 同 |  |
| 43 | `Kelpie` | 水靈兒 | 50 | 50 | 同 |  |
| 43B | `Kelpie_Fire` | 火靈兒 | 50 | 50 | 同 |  |
| 44 | `PinkRabbit` | 姬小兔 | 50 | 50 | 同 |  |
| 44B | `PinkRabbit_Grass` | 艾小兔 | 50 | 50 | 同 |  |
| 45 | `JellyfishFairy` | 海月仙 | 50 | 50 | 同 |  |
| 46 | `JellyfishGhost` | 海月靈 | 50 | 50 | 同 |  |
| 47 | `ClioneTwins` | 莉歐·莉涅 | 40 | 60 | 同 |  |
| 48 | `OctopusGirl` | 墨沫姬 | 50 | 50 | 同 |  |
| 48B | `OctopusGirl_Neutral` | 夢沫姬 | 50 | 50 | 同 |  |
| 49 | `Eagle` | 天擒鳥 | 50 | 50 | 同 |  |
| 50 | `GhostBlackCat` | 念影喵 | 50 | 50 | 同 |  |
| 51 | `HawkBird` | 疾風隼 | 50 | 50 | 同 |  |
| 52 | `CatBat` | 貓蝠怪 | 50 | 50 | 同 |  |
| 53 | `ColorfulBird` | 炸蛋鳥 | 50 | 50 | 同 |  |
| 54 | `Kirin` | 雷角馬 | 50 | 50 | 同 |  |
| 54B | `Kirin_Ice` | 凌角馬 | 50 | 50 | 同 |  |
| 55 | `SharkKid` | 鯊小子 | 50 | 50 | 同 |  |
| 55B | `SharkKid_Fire` | 紅小鯊 | 50 | 50 | 同 |  |
| 56 | `Werewolf` | 月鐮魔 | 50 | 50 | 同 |  |
| 56B | `Werewolf_Ice` | 霜鐮魔 | 50 | 50 | 同 |  |
| 57 | `DarkCrow` | 黑鴉隱士 | 50 | 50 | 同 |  |
| 58 | `FlameBuffalo` | 熾焰牛 | 50 | 50 | 同 |  |
| 59 | `FluffyBird` | 雪綿啾 | 50 | 50 | 同 |  |
| 60 | `LittleBriarRose` | 荊棘魔仙 | 50 | 50 | 同 |  |
| 61 | `CuteButterfly` | 幻悅蝶 | 50 | 50 | 同 |  |
| 62 | `ElecPomeranian` | 電汪汪 | 50 | 50 | 同 |  |
| 63 | `FairyDragon` | 精靈龍 | 50 | 50 | 同 |  |
| 63B | `FairyDragon_Water` | 水靈龍 | 50 | 50 | 同 |  |
| 64 | `BirdDragon` | 烽歌龍 | 50 | 50 | 同 |  |
| 64B | `BirdDragon_Ice` | 霜歌龍 | 50 | 50 | 同 |  |
| 65 | `CatVampire` | 夜幕魔蝠 | 50 | 50 | 同 |  |
| 66 | `VioletFairy` | 薇莉塔 | 50 | 50 | 同 |  |
| 67 | `SoldierBee` | 騎士蜂 | 10 | 90 | 同 |  |
| 68 | `QueenBee` | 女皇蜂 | 10 | 90 | 同 |  |
| 69 | `PinkLizard` | 博愛蜥 | 30 | 70 | 同 |  |
| 70 | `NaughtyCat` | 笑魘貓 | 50 | 50 | 同 |  |
| 71 | `PurpleSpider` | 桃蛛娘 | 50 | 50 | 同 |  |
| 72 | `IceSeal` | 香草豹冰 | 50 | 50 | 同 |  |
| 72B | `IceSeal_Ground` | 巧克力豹冰 | 50 | 50 | 同 |  |
| 73 | `LizardMan` | 龐克蜥 | 50 | 50 | 同 |  |
| 73B | `LizardMan_Fire` | 熱血蜥 | 50 | 50 | 同 |  |
| 74 | `Gorilla` | 鐵拳猿 | 50 | 50 | 同 |  |
| 74B | `Gorilla_Ground` | 石掌猿 | 50 | 50 | 同 |  |
| 75 | `Serpent` | 滑水蛇 | 50 | 50 | 同 |  |
| 75B | `Serpent_Ground` | 流沙蛇 | 50 | 50 | 同 |  |
| 76 | `RobinHood` | 羽箭射手 | 50 | 50 | 同 |  |
| 76B | `RobinHood_Ground` | 山岳射手 | 50 | 50 | 同 |  |
| 77 | `FlowerRabbit` | 波娜兔 | 50 | 50 | 同 |  |
| 78 | `FoxMage` | 焰巫狐 | 50 | 50 | 同 | 性別限定特殊配種 |
| 78B | `FoxMage_Dark` | 幽巫狐 | 50 | 50 | 同 | 性別限定特殊配種 |
| 79 | `CatMage` | 闇巫貓 | 50 | 50 | 同 | 性別限定特殊配種 |
| 79B | `CatMage_Fire` | 熾巫貓 | 50 | 50 | 同 | 性別限定特殊配種 |
| 80 | `HadesBird` | 雷冥鳥 | 50 | 50 | 同 |  |
| 80B | `HadesBird_Electric` | 雷鳴鳥 | 50 | 50 | 同 |  |
| 81 | `GrassMinotaur` | 密林陶洛斯 | 60 | 40 | 同 |  |
| 81B | `GrassMinotaur_Ice` | 冰峰陶洛斯 | 60 | 40 | 同 |  |
| 82 | `Mutant` | 秘斯媞雅 | 50 | 50 | 同 |  |
| 83 | `FengyunDeeper` | 雲海鹿 | 50 | 50 | 同 |  |
| 83B | `FengyunDeeper_Electric` | 雷隱鹿 | 50 | 50 | 同 |  |
| 84 | `FlowerDinosaur` | 花冠龍 | 50 | 50 | 同 |  |
| 84B | `FlowerDinosaur_Electric` | 雷冠龍 | 50 | 50 | 同 |  |
| 85 | `Ronin` | 浪刃武士 | 50 | 50 | 同 |  |
| 85B | `Ronin_Dark` | 鬼刃武士 | 50 | 50 | 同 |  |
| 86 | `IceCrocodile` | 肚肚鱷 | 50 | 50 | 同 |  |
| 87 | `GrassMammoth` | 森猛獁 | 50 | 50 | 同 |  |
| 87B | `GrassMammoth_Ice` | 雪猛獁 | 50 | 50 | 同 |  |
| 88 | `StuffedShark` | 布偶鯊 | 50 | 50 | 同 |  |
| 88B | `StuffedShark_Fire` | 粉粉布偶鯊 | 50 | 50 | 同 |  |
| 89 | `FlowerDoll` | 花麗娜 | 50 | 50 | 同 |  |
| 89B | `FlowerDoll_Fire` | 櫻麗娜 | 50 | 50 | 同 |  |
| 90 | `PandaGirl` | 莉芳 | 40 | 60 | 同 |  |
| 91 | `Baphomet` | 炎魔羊 | 50 | 50 | 同 |  |
| 91B | `Baphomet_Dark` | 闇魔羊 | 50 | 50 | 同 |  |
| 92 | `RaijinDaughter` | 雷鳴童子 | 20 | 80 | 同 |  |
| 92B | `RaijinDaughter_Water` | 天陰童子 | 20 | 80 | 同 |  |
| 93 | `FireKirin` | 火麒麟 | 50 | 50 | 同 |  |
| 93B | `FireKirin_Dark` | 邪麒麟 | 50 | 50 | 同 |  |
| 94 | `LazyDragon` | 佩克龍 | 50 | 50 | 同 |  |
| 94B | `LazyDragon_Electric` | 派克龍 | 50 | 50 | 同 |  |
| 95 | `IceFox` | 吹雪狐 | 50 | 50 | 同 |  |
| 96 | `ThunderBird` | 迅雷鳥 | 50 | 50 | 同 |  |
| 96B | `ThunderBird_Ice` | 疾霜鳥 | 50 | 50 | 同 |  |
| 97 | `GhostAnglerfish` | 冥燈魚 | 50 | 50 | 同 |  |
| 97B | `GhostAnglerfish_Fire` | 炙燈魚 | 50 | 50 | 同 |  |
| 98 | `ThunderDog` | 霹靂犬 | 50 | 50 | 同 |  |
| 98B | `ThunderDog_Ice` | 凜光犬 | 50 | 50 | 同 |  |
| 99 | `DarkScorpion` | 冥鎧蠍 | 50 | 50 | 同 |  |
| 99B | `DarkScorpion_Ground` | 金鎧蠍 | 50 | 50 | 同 |  |
| 100 | `CactusDoll` | 球抱苞 | 50 | 50 | 同 |  |
| 100B | `CactusDoll_Dark` | 妖抱苞 | 50 | 50 | 同 |  |
| 101 | `IceDeer` | 嚴冬鹿 | 50 | 50 | 同 |  |
| 102 | `GrassPanda` | 葉胖達 | 50 | 50 | 同 |  |
| 102B | `GrassPanda_Electric` | 雷胖達 | 50 | 50 | 同 |  |
| 103 | `WeaselDragon` | 疾旋鼬 | 50 | 50 | 同 |  |
| 103B | `WeaselDragon_Fire` | 桃旋鼬 | 50 | 50 | 同 |  |
| 104 | `RedArmorBird` | 燧火鳥 | 50 | 50 | 同 |  |
| 105 | `VolcanoDragon` | 流焰龍 | 50 | 50 | 同 |  |
| 105B | `VolcanoDragon_Ice` | 川霜龍 | 50 | 50 | 同 |  |
| 106 | `TropicalOstrich` | 咕咕桑葩 | 50 | 50 | 同 |  |
| 107 | `DrillGame` | 碎岩龜 | 50 | 50 | 同 |  |
| 108 | `SakuraSaurus` | 連理龍 | 50 | 50 | 同 |  |
| 108B | `SakuraSaurus_Water` | 海誓龍 | 50 | 50 | 同 |  |
| 109 | `LazyCatfish` | 趴趴鯰 | 50 | 50 | 同 |  |
| 109B | `LazyCatfish_Gold` | 梆梆鯰 | 50 | 50 | 同 |  |
| 110 | `Plesiosaur` | 梁葉龍 | 50 | 50 | 同 |  |
| 111 | `AmaterasuWolf` | 蒼焰狼 | 50 | 50 | 同 |  |
| 111B | `AmaterasuWolf_Dark` | 幽焰狼 | 50 | 50 | 同 |  |
| 112 | `Manticore` | 獄焰王 | 50 | 50 | 同 |  |
| 112B | `Manticore_Dark` | 獄閻王 | 50 | 50 | 同 |  |
| 113 | `HerculesBeetle` | 鎧格力斯 | 85 | 15 | 同 |  |
| 113B | `HerculesBeetle_Ground` | 格魯力斯 | 85 | 15 | 同 |  |
| 114 | `SnowPeafowl` | 白真雪雀 | 50 | 50 | 同 |  |
| 115 | `DarkFlameFox` | 紫狐嬌 | 40 | 60 | 同 |  |
| 116 | `WhiteMoth` | 綢笠蛾 | 50 | 50 | 同 |  |
| 116B | `WhiteMoth_Neutral` | 絹笠蛾 | 50 | 50 | 同 |  |
| 117 | `GhostBeast` | 噬魂獸 | 50 | 50 | 同 |  |
| 118 | `MushroomDragon` | 菇咚 | 55 | 45 | 同 |  |
| 118B | `MushroomDragon_Dark` | 菇波 | 50 | 50 | 同 |  |
| 119 | `IceWitch` | 冰姬靈 | 50 | 50 | 同 |  |
| 120 | `MummyPal` | 縛乃伊 | 50 | 50 | 同 |  |
| 121 | `Umihebi` | 覆海龍 | 50 | 50 | 同 |  |
| 121B | `Umihebi_Fire` | 騰炎龍 | 50 | 50 | 同 |  |
| 122 | `Suzaku` | 朱雀 | 50 | 50 | 同 |  |
| 122B | `Suzaku_Water` | 清雀 | 50 | 50 | 同 |  |
| 123 | `FeatherOstrich` | 戰冠雀 | 50 | 50 | 同 |  |
| 124 | `SkyDragon` | 天羽龍 | 50 | 50 | 同 |  |
| 124B | `SkyDragon_Grass` | 翠羽龍 | 50 | 50 | 同 |  |
| 125 | `LeafPrincess` | 春彩娘 | 30 | 70 | 同 |  |
| 126 | `SmallArmadillo` | 球犰 | 50 | 50 | 同 |  |
| 127 | `GuardianDog` | 八雲犬 | 50 | 50 | 同 |  |
| 128 | `SwordCutlassfish` | 鞘刀魚 | 50 | 50 | 同 |  |
| 128B | `SwordCutlassfish_Fire` | 煉刃魚 | 50 | 50 | 同 |  |
| 129 | `VolcanicMonster` | 熔岩獸 | 50 | 50 | 同 |  |
| 129B | `VolcanicMonster_Ice` | 寒霜獸 | 50 | 50 | 同 |  |
| 130 | `NightBlueHorse` | 夜冥駒 | 50 | 50 | 同 |  |
| 130B | `NightBlueHorse_Neutral` | 日耀駒 | 50 | 50 | 同 |  |
| 131 | `RockBeast` | 磐峰獸 | 50 | 50 | 同 |  |
| 131B | `RockBeast_Ice` | 寒峰獸 | 50 | 50 | 同 |  |
| 132 | `WhiteTiger` | 冰棘獸 | 50 | 50 | 同 |  |
| 132B | `WhiteTiger_Ground` | 金棘獸 | 50 | 50 | 同 |  |
| 133 | `SmallYeti` | 雪墩墩 | 50 | 50 | 同 |  |
| 134 | `Yeti` | 白絨雪怪 | 50 | 50 | 同 |  |
| 134B | `Yeti_Grass` | 綠苔絨怪 | 50 | 50 | 同 |  |
| 135 | `CandleGhost` | 恐炬靈 | 50 | 50 | 同 |  |
| 136 | `VenusFlytrap` | 顎莉絲 | 40 | 60 | 同 |  |
| 137 | `KingBahamut` | 焰煌 | 50 | 50 | 同 |  |
| 137B | `KingBahamut_Dragon` | 歿殃 | 50 | 50 | 同 | 突襲頭目蛋 |
| 138 | `GrassGolem` | 雙心岩傀 | 50 | 50 | 同 |  |
| 138B | `GrassGolem_Dark` | 咒心岩傀 | 50 | 50 | 同 |  |
| 139 | `Anubis` | 阿努比斯 | 50 | 50 | 同 |  |
| 140 | `Sekhmet` | 塞赫麥特 | 30 | 70 | 同 |  |
| 141 | `ScorpionMan` | 蠱刺妖 | 50 | 50 | 同 |  |
| 141B | `ScorpionMan_Electric` | 電針妖 | 50 | 50 | 同 |  |
| 142 | `CubeTurtle` | 重岩龜 | 50 | 50 | 同 |  |
| 142B | `CubeTurtle_Neutral` | 淨岩龜 | 50 | 50 | 同 |  |
| 143 | `BadCatgirl` | 妮瞅莎 | 40 | 60 | 同 |  |
| 144 | `MimicDog` | 旺財 | 80 | 20 | 同 |  |
| 145 | `DarkAlien` | 傑諾貝達 | 50 | 50 | 同 |  |
| 146 | `WhiteAlienDragon` | 傑諾路達 | 50 | 50 | 同 |  |
| 147 | `BlueberryFairy` | 梅莉姆 | 40 | 60 | 同 |  |
| 148 | `GhostRabbit` | 魅愛莉 | 40 | 60 | 同 |  |
| 148B | `GhostRabbit_Grass` | 碧艾莉 | 40 | 60 | 同 |  |
| 149 | `BlackPuppy` | 墨丸 | 50 | 50 | 同 |  |
| 149B | `BlackPuppy_Ice` | 冬丸 | 50 | 50 | 同 |  |
| 150 | `MysteryMask` | 面懼 | 50 | 50 | 同 |  |
| 151 | `IceNarwhal` | 涼晶鯨 | 58 | 42 | 同 |  |
| 151B | `IceNarwhal_Fire` | 桃晶鯨 | 42 | 58 | 同 |  |
| 152 | `GrassRabbitMan` | 踏春兔 | 50 | 50 | 同 |  |
| 153 | `GrimGirl` | 幽戀娜 | 38 | 62 | 同 |  |
| 154 | `GoldenHorse` | 金馳獸 | 50 | 50 | 同 |  |
| 155 | `SifuDog` | 汪宗師 | 50 | 50 | 同 |  |
| 156 | `SumoDog` | 力士獒 | 50 | 50 | 同 |  |
| 157 | `WhiteDeer` | 淨世鹿 | 50 | 50 | 同 |  |
| 157B | `WhiteDeer_Dark` | 織夜鹿 | 50 | 50 | 同 |  |
| 158 | `BlackMetalDragon` | 魔淵龍 | 50 | 50 | 同 |  |
| 159 | `WingGolem` | 泰鋒 | 70 | 30 | 同 |  |
| 159B | `WingGolem_Fire` | 丹烽 | 70 | 30 | 同 |  |
| 160 | `WhiteShieldDragon` | 艾基魯迦 | 50 | 50 | 同 |  |
| 161 | `BlueThunderHorse` | 馭雷馬 | 50 | 50 | 同 |  |
| 162 | `LongCat` | 喵璐璐 | 50 | 50 | 同 |  |
| 163 | `ElecSnail` | 電渦蝸 | 50 | 50 | 同 |  |
| 163B | `ElecSnail_Ground` | 金渦蝸 | 50 | 50 | 同 |  |
| 164 | `DandelionGirl` | 蒲蒲飛芽 | 40 | 60 | 同 |  |
| 165 | `BrownRabbit` | 詹兔曼 | 50 | 50 | 同 |  |
| 166 | `HoodGhost` | 兜兜靈 | 50 | 50 | 同 |  |
| 167 | `ElecLizard` | 電懶懶 | 50 | 50 | 同 |  |
| 168 | `OniGhostGirl` | 嚇絲妮 | 40 | 60 | 同 |  |
| 169 | `KingSunfish` | 曼波王 | 50 | 50 | 同 |  |
| 169B | `KingSunfish_Thunder` | 曼波皇 | 50 | 50 | 同 |  |
| 170 | `SleeveRabbit` | 兔繡袖 | 40 | 60 | 同 |  |
| 171 | `GhostDragon` | 靈曦龍 | 50 | 50 | 同 |  |
| 171B | `GhostDragon_Fire` | 獄熙龍 | 50 | 50 | 同 |  |
| 172 | `ThunderFluffyBird` | 雷雲鷲 | 50 | 50 | 同 |  |
| 173 | `RedFlowerBird` | 大紅呱 | 50 | 50 | 同 |  |
| 174 | `FoxExorcist` | 昭炎狐 | 50 | 50 | 同 |  |
| 175 | `LotusDragon` | 沁蓮龍 | 50 | 50 | 同 |  |
| 176 | `ClownRabbit` | 拉比耶爾 | 50 | 50 | 同 |  |
| 177 | `ThiefBird` | 盜影鴉 | 60 | 40 | 同 |  |
| 178 | `SnakeGirl` | 梅杜娜 | 40 | 60 | 同 |  |
| 179 | `MushroomLady` | 紅菇娘 | 30 | 70 | 同 |  |
| 180 | `LanternButler` | 妖燄燈 | 50 | 50 | 同 |  |
| 181 | `MoonChild` | 綴夜星 | 50 | 50 | 同 |  |
| 182 | `MonochromeQueen` | 墨羅娜 | 30 | 70 | 同 |  |
| 183 | `KabukiMan` | 燎火舞伶 | 60 | 40 | 同 |  |
| 184 | `DomeArmorDragon` | 磐甲龍 | 50 | 50 | 同 |  |
| 185 | `ElecPanda` | 暴電熊 | 50 | 50 | 同 |  |
| 186 | `LilyQueen` | 百合女王 | 30 | 70 | 同 |  |
| 186B | `LilyQueen_Dark` | 黑月女王 | 30 | 70 | 同 |  |
| 187 | `ThunderDragonMan` | 波魯傑克斯 | 50 | 50 | 同 |  |
| 188 | `Horus` | 荷魯斯 | 50 | 50 | 同 |  |
| 188B | `Horus_Water` | 伊西斯 | 50 | 50 | 同 |  |
| 189 | `BlackGriffon` | 異構格里芬 | 50 | 50 | 同 |  |
| 190 | `MoonQueen` | 輝月伊 | 20 | 80 | 同 |  |
| 191 | `SnowTigerBeastman` | 霜牙王 | 60 | 40 | 同 |  |
| 192 | `BlueSkyDragon` | 霄龍 | 50 | 50 | 同 |  |
| 193 | `Mothman` | 暮塵蛾 | 50 | 50 | 同 |  |
| 194 | `FlowerPrince` | 夜蔓爵 | 60 | 40 | 同 |  |
| 195 | `NightLady` | 貝菈諾娃 | 10 | 90 | 同 | 突襲頭目蛋 |
| 195B | `NightLady_Dark` | 貝菈露潔 | 10 | 90 | 同 | 突襲頭目蛋 |
| 196 | `DarkMechaDragon` | 傑諾多蘭 | 50 | 50 | 同 | 突襲頭目蛋 |
| 197 | `LegendDeer` | 默世鹿 | 50 | 50 | 同 | 突襲頭目蛋 |
| 198 | `SaintCentaur` | 聖光騎士 | 50 | 50 | 同 | 傳說 |
| 199 | `BlackCentaur` | 混沌騎士 | 50 | 50 | 同 | 傳說 |
| 200 | `IceHorse` | 喚冬獸 | 50 | 50 | 同 | 傳說 |
| 200B | `IceHorse_Dark` | 喚夜獸 | 50 | 50 | 同 | 傳說 |
| 201 | `PoseidonOrca` | 海皇鯨 | 50 | 50 | 同 | 傳說 |
| 202 | `JetDragon` | 空渦龍 | 50 | 50 | 同 | 傳說 |
| 203 | `KingWhale` | 奧滄鯨 | 50 | 50 | 同 |  |
| — | `YakushimaMonster001` | 綠史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster001_Blue` | 藍史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster001_Red` | 紅史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster001_Purple` | 紫史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster001_Pink` | 夜明史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster001_Rainbow` | 彩虹史萊姆 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster002` | 附魔劍 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster003` | 洞穴蝙蝠 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaMonster003_Purple` | 夜明蝙蝠 | 50 | 50 | — | 聯動（Terraria） |
| — | `YakushimaBoss001` | 克蘇魯之眼 | 50 | 50 | 同 | 聯動（Terraria） |
| — | `YakushimaBoss001_Small` | 惡魔眼 | 50 | 50 | — | 聯動（Terraria） |

---

## 9. 與既有報告的勘誤

| 既有報告 | 原文要點 | 勘誤 | 等級 |
| :--- | :--- | :--- | :---: |
| `palworld-v1-game-systems.md` §6.3 | 「20%（波霸牛、雷胖達／雷冥鳥系、輝月伊）」 | 20% 是波霸牛、**雷鳴童子、天陰童子**、輝月伊。雷胖達（`GrassPanda_Electric`）與雷冥鳥／雷鳴鳥（`HadesBird` 系）都是 **50%** | A |
| 同上 | 「30%（百合女王、黑月女王、花麗娜、豔后帕魯）」 | 30% 是博愛蜥、春彩娘、塞赫麥特、紅菇娘、墨羅娜、百合女王、黑月女王。花麗娜（`FlowerDoll`）是 **50%**；「豔后帕魯」不在官方文字表中 | A |
| 同上 | 不均等比例只列到 10/20/30/40/70/85/90 | 另有 38%（幽戀娜）、42%（桃晶鯨）、55%（菇咚）、58%（涼晶鯨）、60%（6 種）、80%（旺財） | A |
| 同上 | 「部分 `DT_PalCombiUnique` 組合（如 暗巫貓 + 焰巫狐）」 | **全表只有 2 列**有性別條件；官方名稱是「**闇**巫貓」 | A |
| `palworld-data-sources.md` §流程圖 | 「unique-combos.json（~257 筆，含親代性別條件）」 | 原始 258 列，輸出 250 列；有性別條件的只有 2 列，其餘為 `None`（不限） | A |
| `palworld-v1-game-systems.md` §7.1 | 性轉藥「可透過遠洋打撈或商人取得」 | 另有 18 種敵方營地寶箱與古代遺物回收；商店只限懸賞（7 通緝犯討伐証明）與競技場（35 戰鬥券）；無法製作 | A |
| `palworld-breeding-tools-landscape.md` 痛點 4 | 「去帕魯手術台半小時就能直接植入」 | 沒有手術時間參數，操作會立即完成；所謂「半小時」應是指取得道具的時間，不是機制 | A（否定） |
| `palworld-v1-game-systems.md` §7.1 | 沒有提到「只限隊伍帕魯」與「性轉不收金幣」 | 補充：清單只列隊伍帕魯；性別分頁不檢查金幣 | A |

---

## 10. 未解問題與實測步驟

1. **伺服器端是否另有性轉限制**（例如特定物種或幸運帕魯）
   - 實測：把傳說帕魯（例：空渦龍）、頭目帕魯、幸運帕魯各一隻放進隊伍，在手術台各用 1 個性轉藥。確認是否成功、背包是否只少 1 個、金幣是否不變。
2. **連續性轉有沒有隱藏冷卻**
   - 實測：對同一隻帕魯連續使用 2 次以上，確認每次都會翻轉，且沒有任何等待提示。
3. **突變帕魯蛋的性別如何決定**（PalCalc 指出突變路線在保留下來的程式碼中沒有指定性別）
   - 實測：以 10% 或 90% 偏態物種為目標，大量產出突變帕魯蛋並記錄性別。比對結果是否接近子代物種的比例，還是固定為某一性別或 50/50。
4. **`GenderMismatch` 與 `NoPair` 的實際觸發條件**
   - 實測：在配種牧場放兩隻同性別帕魯，或只放一隻帕魯，觀察停止提示文字是否不同（目前介面兩者都顯示「♂和♀未能配對。」）。
5. **NPC 無性別帕魯能否被玩家持有**（`POLICE_ThunderDog`、`POLICE_HawkBird` 的 `IsUncapturable = false`）
   - 實測：嘗試捕捉警察隨行的霹靂犬或疾風隼，確認性別欄位是否顯示「？」（`COMMON_PAL_SEX_UNKNOWN`），以及手術台是否顯示「此角色無法更改性別」。
6. **`Stock = 0` 是否代表不限購**
   - 實測：在懸賞商店連續購買性轉藥，確認是否會售罄或每日重置。
7. **手術台上的醫療床參數（`AdditionalHealingRate = 2.5`）是否生效**
   - 實測：把受傷或精神值低的帕魯放在手術台附近，觀察是否有回復效果（與性別無關，屬於附帶觀察）。

---

## 11. 來源清單

**本機一手來源**
- `.cache/palworld-server/Pal/Content/Paks/Pal-LinuxServer.pak`（buildId 25247047）：上述各資料表、藍圖、介面藍圖與 `L10N/zh-Hant|en` 文字表。
- `.cache/palworld-server/Pal/Binaries/Linux/PalServer-Linux-Shipping`：反射名稱（`strings`）。
- `data/palworld/pals.json`、`breeding.json`、`items.json`、`manifest.json`、`l10n/zh-Hant.json`、`en.json`、`ja.json`。
- `tools/PalworldExtractor/src/PalworldExtractor.Cli/Extract/CoreDataExtractor.cs`（`MaleProbability / 100`、`DT_PalCombiUnique` 過濾與去重）。

**第三方一手分析**
- tylercamp/palcalc `docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md`（審查期間 2026-10-21～10-29，對應 1.0.5.102999）：https://github.com/tylercamp/palcalc/blob/main/docres/research/palworld-breeding/assessments/1.0.5.102999/evidence.md
- tylercamp/palcalc README（性轉藥與手術台選項）：https://github.com/tylercamp/palcalc

**社群來源**
- palworld.wiki.gg〈Pal Reverser〉（最後編輯 2026-01-30）：https://palworld.wiki.gg/wiki/Pal_Reverser
- palworld.wiki.gg〈Pal Surgery Table〉（標示 0.6.0 加入）：https://palworld.wiki.gg/wiki/Pal_Surgery_Table
- paldb.cc 繁中〈帕魯性轉藥〉（v1.0.5，2026-09-15）：https://paldb.cc/tw/Pal_Reverser
- paldb.cc 繁中〈帕魯手術台〉：https://paldb.cc/tw/Pal_Surgery_Table
- allthings.how〈Palworld 1.0: How to get the Pal Reverser〉（2026-07-18 更新）：https://allthings.how/palworld-1-0-how-to-get-the-pal-reverser-and-swap-a-pal-s-gender/
- gamepedia.jp（攻略大百科，日文，Ver.1.0，2026-08-07 更新）：https://gamepedia.jp/palworld/archives/10858
- ofzenandcomputing.com〈How to Change Pal Genders〉（2026-06）：https://www.ofzenandcomputing.com/palworld-how-to-change-pal-genders-guide/
- Steam 討論區〈Pal Gender Fluidity〉（2024-01-28，搶先體驗早期，**已過時**，當時還沒有性轉手段）：https://steamcommunity.com/app/1623730/discussions/0/4139439021824079963/
- Steam 討論區〈Pal Gender Changes〉（2024-01-28，性別顯示錯誤回報，**已過時**）：https://steamcommunity.com/app/1623730/discussions/0/4139439021823210712
