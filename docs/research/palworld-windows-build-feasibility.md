# Windows 版遊戲本體與專用伺服器：可行性評估與拆包、反組譯參考（工單 01）

> 版本基準：遊戲版本 `1.0.5.102999`（三份檔案均為 2026-09-11 建置）。研究日期：2026-11-24；反組譯工具於 2026-11-25 實測。
> 評估對象：`.game/client/Palworld/`（Steam 版遊戲本體）與 `.game/server/PalServer/`（Windows 版專用伺服器）。比較基準為現行 `data/palworld/`（Linux 版專用伺服器，Build ID `25247047`）。
> 證據等級：**A** 本機實測直接讀到／**B** 執行檔間接佐證／**C** 多個獨立社群來源一致／**D** 單一來源或推測。來源類別的提案見 §8.4。
> 用途：§1 是工單 01 的閘門結論；§2–§7 是工單 02 以後的操作依據；§10 對照工單 01 要求回答的問題。

## 1. 結論：**通過**

| # | 條件 | 判定 | 證據摘要 |
| --- | --- | --- | --- |
| P1 | 兩個 pak 能掛載；確認 AES、unversioned、usmap 需求 | **通過** | 兩者皆未加密、可掛載。用戶端是 unversioned properties（正規讀取需 usmap）；**Windows 伺服器是 tagged properties，不需 usmap**（§3.1） |
| P2 | 現行用到的全部表都讀得出 | **通過** | 現行拆包工具原始碼零修改，指向 Windows 伺服器 pak 即全部抽取成功（§3.2） |
| P3 | 數值與現行資料一致 | **通過** | 10 個輸出檔 SHA-256 與現行 `data/palworld/` 完全相同（§3.3） |
| P4 | app 需要的圖示都有真實像素 | **通過** | 用戶端不需 usmap 即解出 1,664 張：帕魯頭像 298／299、道具 181／181，屬性、工作適應性、`ui` 候選全有；缺口只有花冠葉泥泥沒有專屬頭像（§4） |
| P5 | 繁中、英、日三語 | **通過** | 三語各 1,704 條，與現行相同（§3.4） |
| P6 | 能在執行檔定位關鍵機制函式 | **通過** | 定位到子代物種、遺傳、突變、頭目機率等函式；Ghidra 與 IDA 都已反組譯出虛擬碼，6 個常數與現行資料一致（§5、§6） |
| P7 | 能取得遊戲內實測結果 | **無法判定** | 官方模組載入器支援 UE4SS 與 Lua，也支援 Windows 專用伺服器；需維護者操作後才能驗證（§7） |

判定規則：P1–P5 全部通過，所以可取代來源 1（Linux 版伺服器拆包）與來源 2（網路圖示）；P6 可行，所以可取代來源 3（網路研究的公式規則）。兩者都成立，結論為**通過**。

三個關鍵事實：

1. **兩個 Windows 檔案分工明確**：
   - 資料表與文字表讀 **Windows 伺服器 pak**；
   - 圖示讀**用戶端 pak**（只有用戶端有像素）；
   - 反組譯以**伺服器執行檔**為主（沒有 Steam DRM 外殼，程式碼與用戶端相同）。
2. **usmap 不是前提**。資料表不需要 usmap，用戶端貼圖也可以用固定結構解析。usmap 只在要以 CUE4Parse 正規讀取用戶端資產時才需要。
3. **定位與反組譯都已可行**。執行檔保留 UE 反射資料與 `__FUNCTION__` 字串，不用反組譯器就能找到函式位址；要讀邏輯時，以 Ghidra 或 IDA 只反組譯指定函式，每次約 1–1.5 分鐘。

## 2. 版本與檔案

### 2.1 檔案清單（A）

| 項目 | 用戶端 | Windows 伺服器 | Linux 伺服器（現行） |
| --- | --- | --- | --- |
| pak | `Pal-Windows.pak` 39,254,065,482 B | `Pal-WindowsServer.pak` 5,137,179,101 B | `Pal-LinuxServer.pak` |
| pak 條目數 | 185,141 | 158,571 | 158,566 |
| 主執行檔 | `Palworld-Win64-Shipping.exe` 161,802,312 B | `PalServer-Win64-Shipping.exe` 152,583,168 B（另有同大小的 `-Cmd.exe`） | `PalServer-Linux-Shipping` 196,506,712 B |
| 除錯符號 | 無（清單列 `.pdb`，未發行） | 無（同左） | 無（ELF `stripped`，清單列 `.debug`／`.sym`，未發行） |
| `ProjectVersion`（pak 內 `DefaultGame.ini`） | `1.0.5.102999` | `1.0.5.102999` | `1.0.5.102999` |
| 執行檔建置時間（`Manifest_NonUFSFiles_*.txt`） | 2026-09-11T03:38:45Z | 2026-09-11T05:01:49Z | 2026-09-11T05:27:17Z |
| 執行檔 SHA-256（前 16 碼） | `e590b5e7bfaa3fea` | `21a98a4c2cad9453` | — |

### 2.2 三個 pak 的內容差異（A）

- **用戶端與 Windows 伺服器**：遊戲資產路徑集合相同。差異如下：
  - 用戶端獨有音訊（`.wem` 4,314 個、`.bnk` 1,194 個）與 `.ubulk`（21,039 個，43.8 GiB，貼圖與網格的大型像素資料），另多 24 個字型與著色器快取檔；
  - 伺服器只多 `Pal/Config/DedicatedServerEngine.ini`。
- **Windows 與 Linux 伺服器**：只有平台設定檔與平台外掛描述檔不同，核心表 `.uexp` 位元組相同（例如 `DT_PalMonsterParameter.uexp` SHA-256 前 12 碼 `08d3d65358ee`、`DT_PalCombiUnique.uexp` `c1a27cdb9b68`）。
- **伺服器的貼圖都是空殼**：例如 `T_SheepBall_icon_normal` 讀出 `PF_Unknown`、0 mip。

### 2.3 版本讀取方式

| 訊號 | 用途 | 等級 |
| --- | --- | --- |
| pak 內 `Pal/Config/DefaultGame.ini` 的 `ProjectVersion=` | 主要版本號；現行工具已在讀 | A |
| 主執行檔與 pak 的 SHA-256 | 區分同版本的不同建置 | A |
| 根目錄 `Manifest_NonUFSFiles_Win64.txt` 中主執行檔的時間戳記 | 輔助判斷建置時間 | A |
| 引擎字串 `++UE5+Release-5.1-CL-0`（用戶端執行檔內 UTF-16） | 確認引擎版本 | A |

- 讀不到的：執行檔沒有 Windows 版本資源；`.game/` 沒有 Steam 的 `appmanifest_*.acf`，所以讀不到 Steam Build ID。
- 官方模組文件指出 `MinRevision`＝標題畫面版本號最後 5 碼（`102999`，`PalworldModUploader/docs/en/02-Package.md`）。
- 建議工單 02 的版本閘門：兩個 pak 的 `ProjectVersion` 必須相同，並在清單檔記錄兩個 pak 與兩個主執行檔的 SHA-256。

## 3. 資料表與文字表（Windows 伺服器 pak）

### 3.1 掛載與 usmap（A）

以 CUE4Parse 1.2.2（`EGame.GAME_UE5_1`）提交全零 AES 金鑰後掛載：

| 項目 | 用戶端 | Windows 伺服器 |
| --- | --- | --- |
| 掛載 | 成功（0.3 秒） | 成功（0.15 秒） |
| pak 版本 | `PakFile_Version_Fnv64BugFix` | 同左 |
| 索引加密／加密條目 | 否／0 | 否／0 |
| 壓縮 | None、Oodle | None、Oodle |
| 套件旗標（`DT_PalMonsterParameter.uasset`） | `0x80002200`（含 `PKG_UnversionedProperties` `0x2000`） | `0x80000200`（不含） |
| 不給 usmap 讀資料表 | `ParserException: Package has unversioned properties but mapping file is missing` | 成功，753 列 |

結論：不需要 AES 金鑰；用戶端的任何資產（資料表、貼圖）都要 usmap 才能正規讀取；**Windows 伺服器不需要 usmap**。

### 3.2 需要讀的資產清單（A）

現行拆包工具原始碼零修改，以 `extract --pak-dir .game/server/PalServer/Pal/Content/Paks` 執行，抽取與第一層驗證全部通過。讀取的資產如下：

- **資產**：`BP_PalGameSetting`、`DA_BreedingItemEffectData`、`BP_GliderComponent`、`BP_MonsterBase` 系列。
- **資料表**：`DT_BossSpawnerLoactionData`、`DT_CapturedCagePal`、`DT_CharacterUpgradeMasterDataTable`、`DT_DungeonEnemySpawnDataTable`、`DT_FriendshipRankTable`、`DT_GainWorkSuitabilityRankItem`、`DT_ItemDataTable`、`DT_ItemLotteryDataTable`、`DT_LabResearchDataTable`、`DT_OperatingTablePassiveSkillDataTable`、`DT_PalAwakeningItemElement`、`DT_PalBPClass`、`DT_PalCharacterIconDataTable`、`DT_PalCombiUnique`、`DT_PalDropItem`、`DT_PalExpTable_V1`、`DT_PalFishPondLotteryDataTable`、`DT_PalFishShadowDataTable`、`DT_PalFishingSpotLotteryDataTable`、`DT_PalFishingSpotPalSpawnerDataTable`、`DT_PalHumanParameter`、`DT_PalMonsterParameter`、`DT_PalRaidBoss`、`DT_PalRecruitDataTable`、`DT_PalShopCreateData`、`DT_PalWildSpawner`、`DT_PaldexDistributionData`、`DT_PartnerSkill`、`DT_PartnerSkillParameter`、`DT_PassiveSkill_Main`、`DT_SupplyIncident_Pal_*`、`DT_TalentUpItem`、`DT_TechnologyRecipeUnlock`、`DT_WazaDataTable`、`DT_WazaMasterLevel`、`DT_WazaMasterTamago`。
- **圖示路徑來源**：`DT_ItemIconDataTable`、`DT_PalCharacterIconDataTable`。兩者都是 `CompositeDataTable`，父表為 `*_Common`。
- **文字表**（`Pal/Content/L10N/{locale}/Pal/DataTable/Text/`，日文基底在 `Pal/Content/Pal/DataTable/Text/`）：`DT_ItemNameText(_Common)`、`DT_ItemDescriptionText_Common`、`DT_LabResearchText`、`DT_MapObjectNameText_Common`、`DT_PalFirstActivatedInfoText`、`DT_PalLongDescriptionText`、`DT_PalNameText(_Common)`、`DT_SkillNameText(_Common)`、`DT_SkillDescText_Common`、`DT_UI_Common_Text(_Common)`。

### 3.3 與現行資料一致（A）

- `pals`、`breeding`、`passives`、`active-skills`、`partner-skills`、`items`、`progression`、`l10n/en`、`l10n/ja`、`l10n/zh-Hant` 共 **10 個輸出檔的 SHA-256 與現行完全相同**；`manifest.json` 只差 `buildId` 與抽取時間。
- 摘要相同：帕魯 299、特殊配種組合 250、蛋糕 5、被動 115、主動技能 320、夥伴技能 299、道具 449。
- 用戶端資料表沒有直接比對（需 usmap）。旁證：同一 `ProjectVersion`、同一天建置、資產路徑集合相同，配種相關函式的機器碼長度也完全相同（§5.3）。

### 3.4 三語文字（A）

- pak 的 `L10N/` 有 16 個語系：`de`、`en`、`es`、`es-MX`、`fr`、`id`、`it`、`ko`、`pl`、`pt-BR`、`ru`、`th`、`tr`、`vi`、`zh-Hans`、`zh-Hant`。三語各 1,704 條，與現行相同。
- 抽樣：`Alpaca`＝美露帕／Melpaca／メルパカ；`CoolTimeReduction_Down_1`＝慢性子／Easygoing／のんびり屋さん；`AncientParts2`＝古代文明核心／Ancient Civilization Core／古代文明のコア。
- `Pal/Content/Localization/Game/*/Game.locres` 只有 37 bytes（空），遊戲文字全在上述文字表。

## 4. 圖示（用戶端 pak）

### 4.1 不需 usmap 的固定結構解析（A）

沿用 R4 §5.3 的做法並擴大適用範圍，已涵蓋所有目標格式（`PF_DXT5`、`PF_DXT1`、`PF_B8G8R8A8`，inline 與 `.ubulk`）：

1. 在 `.uexp` 中找到像素格式 `FString`（`PF_*` 加結尾 NUL）。
2. 字串長度欄位前 12 bytes 依序是 `SizeX`、`SizeY`、`PackedData`（各 int32）。
3. 字串之後依序是 `FirstMipToSerialize`、`NumMips`（各 int32），接著是第一個 mip 的 bulk 標頭：旗標（int32）、元素數（int32）、磁碟大小（int32）、偏移（int64）。
4. 旗標含 `0x40`（inline）時，像素緊接在標頭之後；含 `0x100`（存在獨立檔）時，從同名 `.ubulk` 的該偏移讀取。
5. 以 BCnEncoder 解碼（`PF_B8G8R8A8` 只需交換紅藍通道），再存成 PNG。

速度：1,164 張道具圖示 14 秒、457 張頭像 2 秒。取得 usmap 後可再加上 CUE4Parse 正規路徑，兩者互相比對。

### 4.2 覆蓋率與路徑規律（A）

| 類別 | 路徑規律 | 解出／目標 | 格式與尺寸 |
| --- | --- | --- | --- |
| 帕魯頭像 | `/Game/Pal/Texture/PalIcon/Normal/T_{ID}_icon_normal`，依 `DT_PalCharacterIconDataTable` | 全部列 456／457；app 的 299 隻中 **298／299** | `PF_DXT5` 128×128，mip0 在 `.ubulk`、共 8 mip |
| 道具圖示 | `/Game/Others/InventoryItemIcon/Texture/T_itemicon_*`，**一律**依 `DT_ItemIconDataTable` | 全部列 1,163／1,164；app 的 181 個 `iconName` **181／181**（含 9 種屬性蛋與突變帕魯蛋） | 多數 `PF_DXT5` 256×256 inline；部分 128 或 512 在 `.ubulk`；另有 `PF_DXT1`、`PF_B8G8R8A8` |
| 屬性 | `Pal/Texture/UI/Main_Menu/T_Icon_element_00`–`08`；小圖 `UI/InGame/T_Icon_element_s_00`–`08` | 18／18 | `PF_DXT5` 48×48 |
| 工作適應性 | `Pal/Texture/UI/InGame/T_icon_palwork_00`–`13`、`_90`（另有 `IngameMenu/Research/T_icon_Research_PalWork_*`） | 15／15 | `PF_DXT5` 64×64 |

兩張表失敗的各 1 筆都指向 `T_ElecLion_icon_normal`。pak 中本來就沒有這張，牠也不在 app 的 299 隻內。

`ui` 鍵表候選（圖案已目視；介面藍圖實際引用哪一張留給工單 03 查證）：

| 鍵 | 候選貼圖 | 尺寸 |
| --- | --- | --- |
| `breeding_farm` | `Pal/Texture/BuildObject/PNG/T_icon_buildObject_BreedFarm` | 256×256 |
| `gender_male`／`gender_female` | `Pal/Texture/UI/Main_Menu/T_Icon_PanGender_Male`／`_Female`（另有 `IngameMenu/OperatingTable/T_icon_Operating_Gender_*`） | 34×34 `PF_B8G8R8A8` |
| `mutation` | `Pal/Texture/UI/InGame/T_icon_enemy_Mutant`（紫色角盔） | 64×64 |
| `alpha` | `Pal/Texture/UI/InGame/T_icon_enemy_strong`（紅色角盔） | 64×64 |
| `lucky` | `Pal/Texture/UI/InGame/T_icon_pal_rare`（閃光菱形） | 36×36 |
| `nocturnal` | `Pal/Texture/UI/Main_Menu/T_icon_timezone_night` | 32×32 |
| （參考）未知蛋 | `Others/InventoryItemIcon/Texture/T_itemicon_Material_PalEgg_Unknown` | 256×256 |

### 4.3 工單 03 要處理的細節

- **列鍵大小寫**：`DT_PalCharacterIconDataTable` 有 10 隻（如 `BadCatgirl`、`CowPal`、`Kirin_Ice`）只能不分大小寫比對到。
- **花冠葉泥泥（`PlantSlime_Flower`）沒有專屬頭像**：圖示表沒有這一列，pak 也沒有對應貼圖（只有 `PalIcon/SKin/T_PlantSlime_Skin001_icon_normal`）。遊戲實際顯示哪張未查證（D），需決定退回原種頭像或查明對應方式。
- **無屬性蛋**的路徑沒有 `_Normal_01` 後綴，所以要查表、不能拼路徑。
- **編號對應**：屬性與工作適應性的 `NN` 和 `EPalElementType`、`EPalWorkSuitability` 的對應還沒逐一核對（目視：`element_00` 為無屬性、`palwork_00` 為生火），需建立對應表並目視驗證。

## 5. 執行檔與函式定位

### 5.1 執行檔性質（A）

| 項目 | 用戶端 | Windows 伺服器 | Linux 伺服器 |
| --- | --- | --- | --- |
| `.pdata` 條目數 | 483,089 | 448,385（約 28.3 萬個函式） | 用 `.eh_frame` |
| 程式進入點 | 在 `.bind` 區段（Steam DRM 外殼） | 在 `.text` | — |
| `.text` 是否加密 | 否（熵與伺服器相同，交叉參照可解析） | 否 | 否 |
| MSVC RTTI | 只有引擎與第三方類別（2,201 個），沒有遊戲類別 | 同左 | — |
| 具名符號 | 無 | 無 | 動態符號表中有 **2,210 個遊戲類別的虛擬函式表**（如 `_ZTV19UPalBreedingUtility`、`_ZTV27UPalMapObjectBreedFarmModel`）；遊戲函式只有 5 個具名 |
| UE 反射名稱、`__FUNCTION__` 字串 | 有 | 有 | 有 |
| 原始碼路徑字串 | `C:\works\Pal-UE-App\Source\Pal\*.cpp` 218 個 | 同左 | — |

SteamStub v3.x 的程式碼加密是可選的，由 `NoEncryption`（`0x04`）旗標控制（Steamless 原始碼）。用戶端的實測結果與「有外殼但沒加密」相符，但旗標本身未讀取。以伺服器執行檔為主就能避開這個問題。

### 5.2 不需反組譯器的三種定位法（A）

1. **`__FUNCTION__` 字串 → 函式**：掃描 `.text` 中以 RIP 相對 `LEA` 指向該字串的指令，再用 `.pdata` 換算所屬函式起點。
2. **UFUNCTION 名稱 → 原生函式**：反射資料中的 `FNameNativePtrPair` 陣列以「名稱指標＋原生 exec 函式指標」成對存放。
3. **UPROPERTY 名稱 → 成員偏移 → 讀取它的函式**：UE 5.1 的 `FPropertyParams` 每筆 64 bytes：+0 名稱指標、+24 型別旗標（`0x0A` float、`0x03` int32、`0x16` TArray…）、+32 陣列維度、+56 成員偏移。掃描 `.text` 中以該偏移為 `disp32` 的 `[reg+disp32]` 運算元，就知道哪些函式讀寫它。

三者合用可產生「名稱 → 位址」對照表，作為反組譯的清單（§6）。

### 5.3 已定位的函式

位址為 **Windows 伺服器** `PalServer-Win64-Shipping.exe`（映像基底 `0x140000000`）；括號內是用戶端對應位址。

| 機制 | 錨點 | 函式 | 等級 |
| --- | --- | --- | --- |
| 子代物種決定 | `UPalCombiMonsterParameter::FindChildCharacterID` | `0x142D1ACF0`（`0x142E70570`），1,367 bytes；讀 `CombiRank`（+0x100） | A |
| 最接近繁殖力 | `UPalDatabaseCharacterParameter::FindNearestCombiRank` | `0x142D1BB40`（`0x142E713C0`），1,069 bytes；讀 `CombiRank`、`CombiDuplicatePriority`（+0x104）、`IgnoreCombi` | A |
| 子代整體參數生成 | `UPalBreedingUtility::GenerateChildSaveParameter` | `0x142C94270`（`0x142DE98F0`），1,136 bytes | A |
| 被動遺傳與隨機新增 | `UPalGameSetting::Combi_PassiveInheritNum`（`TArray<float>`，+0x1D48）、`Combi_PassiveRandomAddNum`（+0x1D58） | 只在 `0x142D39FF0` 被讀取 | A（位置）／B（用途） |
| 潛力值遺傳 | `Combi_TalentInheritNum`（`TArray<float>`，+0x1D38） | `0x142D3B100`、`0x142D3B5A0` | A／B |
| 突變判定 | `Combi_MutationRate`（float，+0x1DD8） | `0x142CA77A0` | A／B |
| 突變物種與保底 | `Combi_MutationRankCoefficient`／`RankDiffPenalty`／`RandomCoefficient`／`InitialRank`／`MinTalent` | 全部在 `0x142D1D620`；`MinTalent` 另見 `0x142C946E0`（緊接在 `GenerateChildSaveParameter` 之後） | A／B |
| 子代為頭目帕魯 | `Combi_BossPalRate`（float，+0x1D68） | `0x142D1E0F0` | A／B |
| 遊戲設定預設值 | 上述所有欄位 | 全部由 `0x142DAEEB0`（10,217 bytes）寫入，推定為 `UPalGameSetting` 建構子 | B |
| 蛋糕效果 | UFUNCTION `CalcBreedBuffRate`、`CanProceedBreeding`、`FindConsumableBreedItem`、`CanConsumeBreedItem` | exec `0x14272DB40`、`0x14272DC40`、`0x14272F2A0`、`0x1428515D0` | A |
| 子代性別 | `ParentGenderA`／`ParentGenderB`、`EPalBreedStoppedReason::GenderMismatch`、`MaleProbability` | 尚未指認（推定在 `GenerateChildSaveParameter` 或其呼叫的函式，D） | B |
| 配種牧場放入條件（奧滄鯨） | `UPalMapObjectBreedFarmModel`（Linux 版有具名虛擬函式表，約 157 個槽位）、`WorkAssignDefineData_BreedFarm`、`EPalWorkAssignableCheckResult::*`、`IsAssignableFixedOnly`（exec `0x142A52CA0`）、`bIgnoreWorkableGenusCategories` | 需反組譯追查。伺服器 pak 中沒有任何資產引用 `WorkAssignDefineData_BreedFarm`，推定是 C++ 端設定 | B |

用戶端與伺服器中前三個函式的機器碼長度完全相同，佐證兩者是同一份原始碼。

### 5.4 執行檔直讀的常數（A）

`0x142DAEEB0` 寫入的預設值，與現行拆包工具寫死的「v1.0.5 C++ 預設常數」**完全一致**。機器碼掃描、Ghidra、IDA 三種方式讀到的值相同：

| 欄位（偏移） | 執行檔中的值 | 現行 `breeding.json` |
| --- | --- | --- |
| `Combi_MutationRate`（+0x1DD8） | 0.01 | `baseRate` 0.01 |
| `Combi_MutationRankCoefficient`（+0x1DDC） | 0.5 | `rankCoefficient` 0.5 |
| `Combi_MutationRankDiffPenalty`（+0x1DE0） | 0.4 | `rankDiffPenalty` 0.4 |
| `Combi_MutationRandomCoefficient`（+0x1DE4） | 0.1 | `randomCoefficient` 0.1 |
| `Combi_MutationMinTalent`（+0x1DF0，byte）、`Combi_MutationInitialRank`（+0x1DF1，byte） | 一條 16 位元寫入 `0x035A`（`0x142DB122A`）：90、3 | `minTalent` 90、`initialRank` 3 |
| `Combi_BossPalRate`（+0x1D68） | 0.1（建構子預設；`BP_PalGameSetting` 覆寫為 0.05） | `bossPalRate` 0.05（取覆寫值） |

這些常數從此可以標為 A 級（執行檔直讀），不再依賴 PalCalc 的二手說法。

### 5.5 沒有 `.pdb` 時的函式辨識來源

| 來源 | 能補上的 | 補不上的 |
| --- | --- | --- |
| 執行檔內的反射資料（已實證） | 全部 UPROPERTY 的名稱、型別、成員偏移；全部 UFUNCTION 的名稱與 exec 位址；列舉值名稱 | 非反射的 C++ 函式、區域變數 |
| `__FUNCTION__` 字串（已實證） | 有記錄錯誤或檢查的函式（配種相關數十個） | 沒有記錄的函式 |
| UE4SS 匯出的標頭檔（§7） | 類別階層、成員型別與偏移、函式簽章；可匯入 Ghidra／IDA 當結構定義 | 函式實作位址；非反射成員 |
| Linux 版伺服器執行檔 | 2,210 個遊戲類別的具名虛擬函式表，可替 Windows 版虛擬函式命名到「類別::槽位」 | 非虛擬函式 |

## 6. 反組譯工具操作手冊（2026-11-25 實測）

兩套工具都**只反組譯指定函式、不跑完整自動分析**。兩者都已在 `0x142DAEEB0`、`0x142D1ACF0`、`0x142D1BB40` 上驗證，§5.4 的常數全部一致（A）。

### 6.1 環境

| 項目 | 位置或設定 | 備註 |
| --- | --- | --- |
| Ghidra 12.2 | `.extractor/ghidra_12.2_PUBLIC/` | 官方 zip 解壓；未修改 Ghidra 本身的檔案 |
| JDK 25 | `C:\Program Files\Java\jdk-25.0.5.1` | 系統 PATH 預設是 JDK 21，執行 Ghidra 時要臨時改用 25 |
| IDA Pro 7.6 SP1（含 Hex-Rays x64） | `.extractor/IDA Pro 7.6/IDA Pro 7.6/` | 無視窗版 `idat64.exe`；維護者確認持有授權 |
| IDAPython 用的 Python | `C:\Program Files\Python39`（官方 3.9.13，PSF 數位簽章，已在系統 PATH） | IDA 7.6 不能用 3.12 |
| IDA 的 Python 設定 | 登錄檔 `HKCU\Software\Hex-Rays\IDA\Python3TargetDLL` = `C:\Program Files\Python39\python39.dll` | 由 `idapyswitch --force-path` 寫入，只需設一次 |
| 產出位置 | `.cache/ghidra/`、`.cache/ida/` | 專案、資料庫、虛擬碼都不進版控 |

### 6.2 Ghidra 無介面反組譯

在 PowerShell 執行；環境變數只影響當前視窗。

```powershell
$root = 'H:\TsukiTools\Pal-Breeding-Tool'
$G = "$root\.cache\ghidra"
New-Item -ItemType Directory -Force "$G\settings","$G\cache","$G\temp","$G\projects","$G\out" | Out-Null
$env:JAVA_HOME = 'C:\Program Files\Java\jdk-25.0.5.1'
$env:PATH = "$env:JAVA_HOME\bin;$env:PATH"
$env:GHIDRA_HEADLESS_MAXMEM = '8G'
$env:GHIDRA_HEADLESS_JAVA_OPTIONS = "-Dapplication.settingsdir=$G\settings -Dapplication.cachedir=$G\cache -Dapplication.tempdir=$G\temp"
& "$root\.extractor\ghidra_12.2_PUBLIC\support\analyzeHeadless.bat" "$G\projects" PalServer `
  -import "$root\.game\server\PalServer\Pal\Binaries\Win64\PalServer-Win64-Shipping.exe" `
  -noanalysis -scriptPath "<腳本目錄>" `
  -postScript DecompileSelected.java "$G\out" 0x142DAEEB0 0x142D1ACF0 0x142D1BB40
```

- 第一次用 `-import`。之後改用 `-process PalServer-Win64-Shipping.exe -noanalysis -postScript …` 沿用專案，不必重新匯入。
- `-noanalysis` 不跑自動分析；`.pdata` 列出的函式起點在匯入時就會建立。
- 三個 `-Dapplication.*dir` 一定要設（§6.4 第 1 項）。

`DecompileSelected.java`（Java 腳本，不需要 PyGhidra）：

```java
// 參數：<輸出目錄> <位址1> [<位址2> ...]
import java.io.File;
import java.io.PrintWriter;
import ghidra.app.cmd.function.CreateFunctionCmd;
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;

public class DecompileSelected extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        File outDir = new File(args[0]);
        outDir.mkdirs();
        DecompInterface ifc = new DecompInterface();
        ifc.openProgram(currentProgram);
        for (int i = 1; i < args.length; i++) {
            Address addr = toAddr(args[i]);
            disassemble(addr);                                  // 匯入時的函式本體只有 1 byte，先反組譯
            Function f = getFunctionAt(addr);
            if (f == null) f = createFunction(addr, null);
            CreateFunctionCmd.fixupFunctionBody(currentProgram, f, monitor);  // 修正函式範圍
            DecompileResults res = ifc.decompileFunction(f, 120, monitor);
            if (res == null || !res.decompileCompleted()) { println(args[i] + ": failed"); continue; }
            try (PrintWriter w = new PrintWriter(new File(outDir, args[i] + ".c"), "UTF-8")) {
                w.print(res.getDecompiledFunction().getC());
            }
        }
        ifc.dispose();
    }
}
```

### 6.3 IDA 批次反組譯（IDAPython）

```powershell
$root = 'H:\TsukiTools\Pal-Breeding-Tool'
$I = "$root\.cache\ida"
New-Item -ItemType Directory -Force "$I\db","$I\out","$I\symbols" | Out-Null
$env:_NT_SYMBOL_PATH = "$I\symbols"    # 本機空資料夾，阻止 IDA 連 Microsoft 符號伺服器
$ida = "$root\.extractor\IDA Pro 7.6\IDA Pro 7.6\idat64.exe"
$exe = "$root\.game\server\PalServer\Pal\Binaries\Win64\PalServer-Win64-Shipping.exe"
$script = "<腳本目錄>\decompile_selected.py $I\out 0x142DAEEB0 0x142D1ACF0 0x142D1BB40"
$p = Start-Process -FilePath $ida -WindowStyle Hidden -PassThru -ArgumentList @(
  '-A', '-a', "-L$I\ida.log", "-S`"$script`"", "-o$I\db\PalServer.i64", "`"$exe`"")
$p.WaitForExit()
```

- 參數：`-A` 批次模式（自動回答對話框）、`-a` 停用自動分析、`-L` 記錄檔、`-S` 執行腳本、`-o` 資料庫。
- `idat64.exe` 需要自己的主控台，所以用 `Start-Process` 另開隱藏視窗。
- 資料庫已存在時，最後一個參數改成 `.i64` 即可沿用。

`decompile_selected.py`：

```python
# 參數：<輸出目錄> <位址1> [<位址2> ...]
import os
import ida_auto, ida_funcs, ida_hexrays, ida_pro, idc

out_dir = idc.ARGV[1]
os.makedirs(out_dir, exist_ok=True)
try:
    ida_hexrays.init_hexrays_plugin()
    for a in idc.ARGV[2:]:
        ea = int(a, 16)
        if not ida_funcs.get_func(ea):
            ida_funcs.add_func(ea)
        f = ida_funcs.get_func(ea)
        ida_auto.plan_range(f.start_ea, f.end_ea)
        ida_auto.auto_wait_range(f.start_ea, f.end_ea)   # 只分析這個函式的範圍
        cf = ida_hexrays.decompile(ea)
        with open(os.path.join(out_dir, a + ".c"), "w", encoding="utf-8") as fh:
            fh.write(str(cf))
finally:
    ida_pro.qexit(0)                                     # 批次模式一定要自己結束
```

兩支腳本都是實測腳本的精簡版：邏輯相同，只去掉計時與記錄輸出。

### 6.4 已知問題與解法

| # | 症狀 | 原因 | 解法 |
| --- | --- | --- | --- |
| 1 | Ghidra 腳本一啟動就失敗：`The data file must be inside the data dir`，接著 `NullPointerException`（`Felix.handleJavaVersionChange`） | 從 Claude 桌面版啟動時，沙箱把 `AppData\Roaming` 暗中轉到 `AppData\Local\Packages\Claude_…\LocalCache\Roaming`，Ghidra 的腳本引擎（OSGi／Felix）發現快取路徑不一致而拒絕。維護者自己開 Ghidra 不會遇到 | 以 `GHIDRA_HEADLESS_JAVA_OPTIONS` 把 `application.settingsdir`／`cachedir`／`tempdir` 指到 `.cache/ghidra/`（§6.2） |
| 2 | Ghidra 抓到 JDK 21 | 系統 PATH 預設 JDK 21；Ghidra 12.2 需要 JDK 25 | 執行前設 `JAVA_HOME` 並把 JDK 25 的 `bin` 放 PATH 最前面；或設 Ghidra 的 `support/launch.properties` 中 `JAVA_HOME_OVERRIDE=` |
| 3 | IDA 的 `-S` 腳本沒執行，記錄寫 `unknown file extension` | IDAPython 沒載入：IDA 7.6 不支援 Python 3.12，失敗時不顯示錯誤 | 改用 3.9 或 3.10（IDA 7.6 附這兩版的 PyQt），以 `idapyswitch --force-path "<Python 目錄>\python3.dll"` 設定 |
| 4 | IDA 幾秒就退出、沒寫 `-L` 記錄；直接執行看到 `No module named 'encodings'` | 用 Anaconda 的 Python 時，IDA 找不到標準函式庫 | 用 python.org 官方安裝版（現況）；若用 Anaconda，執行前設 `PYTHONHOME=<Anaconda 目錄>` |
| 5 | IDA 自動連 `msdl.microsoft.com` 找 `.pdb` | 批次模式自動回答「是」；執行檔記錄了 `.pdb` 名稱但沒有發行 | 執行前把 `_NT_SYMBOL_PATH` 設成本機空資料夾。`-dPDB_NETWORK=0` **無效** |
| 6 | Hex-Rays 內建批次（`-Ohexrays:-nosave:out.c:sub_…`）20 分鐘沒有產出 | 它會先等完整自動分析 | 不用它，改用 §6.3 的腳本 |
| 7 | `-Ohexrays` 回報 `bad function address: \Users\…` | 選項以冒號分隔，`C:\` 的冒號被當成分隔符 | 用相對路徑並設工作目錄（或不用 `-Ohexrays`） |

關於 `Python3TargetDLL`：IDA 7.6 在 Windows 上**只從這個登錄檔值找 Python**（`ida64.dll` 內有「Python3TargetDLL value is not set. Please run idapyswitch」的警告字串，A）。從 Claude 桌面版寫入的值可能只在沙箱內有效；維護者自己開 IDA 時若 Python 沒載入，請在自己的終端機再執行一次 `idapyswitch`。`idapyswitch` 也會把 IDA 的 `python\3\PyQt5\sip.pyd` 換成對應版本，這是正常行為。

### 6.5 實測數據（Windows 伺服器執行檔，64 GB RAM）

| 項目 | Ghidra 12.2 | IDA Pro 7.6（Hex-Rays） |
| --- | --- | --- |
| 匯入後的函式數 | 283,749 | 283,108 |
| 匯入加反組譯 3 個函式 | 71 秒（記憶體上限 8 GB） | 82–85 秒 |
| 專案／資料庫大小 | 482 MB | 972 MB（`.i64`） |
| `0x142DAEEB0` | 1,193 行，0.7 秒 | 1,172 行，1.3 秒 |
| `0x142D1ACF0` | 488 行，0.2 秒 | 342 行，0.1 秒 |
| `0x142D1BB40` | 418 行，0.06 秒 | 239 行，0.08 秒 |

- 時間幾乎都花在匯入；沿用已匯入的專案或資料庫後，每個函式只需毫秒到秒級。
- 完整自動分析未測（估計數小時以上），目前的做法不需要它。
- Hex-Rays 的輸出約少三到四成行數、型別推斷較乾淨，適合細讀；Ghidra 可作交叉比對。建議工單 04 兩者都跑，結論以兩者一致為準。

### 6.6 如何讀輸出

同一條寫入在兩套工具中的寫法不同（例：`Combi_MutationRate`，偏移 `0x1DD8`，值 0.01）：

| 工具 | 輸出 | 換算 |
| --- | --- | --- |
| Ghidra | `*(undefined4 *)(param_1 + 0x3bb) = 0x3c23d70a;` | `param_1` 被推成 8 bytes 指標，`0x3bb × 8 = 0x1DD8`；`0x3c23d70a` 是 float 0.01 的位元表示 |
| IDA | `*(_DWORD *)(a1 + 7640) = 1008981770;` | 偏移是十進位，`7640 = 0x1DD8`；`1008981770 = 0x3C23D70A` |

套用 UE4SS 標頭檔或依 §5.2 的反射偏移自訂結構後，兩者都能顯示成員名稱。

### 6.7 著作權與版控

反組譯專案、資料庫與虛擬碼只放在 `.cache/` 或暫存區，不進版控。研究報告只引用函式名稱、位址、偏移與常數，並以文字重述邏輯（D21）。本節的指令與腳本是本專案自行撰寫的，可以收錄。

## 7. 遊戲內實測（UE4SS；P7 尚未判定）

### 7.1 取得與啟用途徑（A）

- 官方模組載入器支援「UE4SS core」與「Lua (UE4SS)」，平台為 Windows（Steam）與 **Windows 專用伺服器**（`PalworldModUploader/docs/en/01-General.md`）。
- 官方伺服器文件（`docs.palworldgame.com/settings-and-operation/mod`）的部署方式：
  - 模組放到 `Mods\Workshop\…`，或以 `WorkshopRootDir` 指定；
  - `Mods/PalModSettings.ini` 設 `bGlobalEnableMod=true` 與 `ActiveModList=<PackageName>`；
  - UE4SS 部署到 `Mods\NativeMods\UE4SS`；
  - 模組的 `InstallRule` 必須含 `"IsServer": true`，才會部署到伺服器。
- Steam 工作坊的「UE4SS Experimental (Palworld)」（item ID `3625223587`，作者 Oak，約 20.6 MB，對應 RE-UE4SS commit `2281fa31`，附 `MemberVariableLayout.ini`）是**社群重新打包的項目，不是 Pocketpair 官方發布**。頁面沒提到是否支援伺服器（未證實）。
- 上游 RE-UE4SS v4.0.0（2026-11-12）支援 UE 4.7–5.8；Palworld 改過引擎，需另附 `MemberVariableLayout.ini`（社群，pwmodding.wiki）。

### 7.2 能力評估

| 能力 | 方法（UE4SS 官方文件） | 評估 |
| --- | --- | --- |
| 匯出 usmap | `Ctrl+Numpad 6`、GUI 的 Dumpers 分頁，或 Lua `DumpUSMAP()` | 可行；輸出位置文件未寫 |
| 匯出反射標頭檔 | C++ 標頭 `Ctrl+H`（`DumpOffsetsAndSizes=1` 附偏移）；UHT 相容標頭 `Ctrl+Numpad 9` | 可行 |
| Lua 呼叫配種函式 | `StaticFindObject`／`FindFirstOf` 取得物件，`obj:Func(args)` 或 `UObject:CallFunction`；`RegisterHook` 攔截 UFUNCTION | 部分可行，見下 |

從執行檔查到的事實（A）：

- **是 UFUNCTION、可從 Lua 呼叫**：`GenerateCombiMonster`、`CanProceedBreeding`、`CalcBreedBuffRate`、`SetForceMutation`、`CanConsumeBreedItem`、`FindConsumableBreedItem`、`IsAssignableFixedOnly` 等。
- **不是 UFUNCTION**：`FindChildCharacterID`、`GenerateChildSaveParameter`、`FindNearestCombiRank`。Lua 無法直接呼叫。

可走的兩條路：

1. **直接呼叫** `GenerateCombiMonster`：若它能以兩個親代產生子代，就能批次取得確定性結果（子代物種）與大量抽樣的機率性結果。它的類別與參數要等標頭檔確認；靜態函式庫函式要以類別預設物件當呼叫對象，文件沒有範例（未證實）。
2. **攔截觀察**：以 `RegisterHook` 攔截產蛋相關 UFUNCTION，或定期讀取配種牧場與帕魯蛋的屬性，在離線伺服器或單人模式掛機累積樣本。速度受產蛋間隔限制（配種牧場 300 秒、古代文明配種器 10 秒，R4）。

另外，IDA 的除錯器有 Appcall 功能，理論上能在執行中的伺服器上呼叫任何函式（包括非 UFUNCTION），但要自行組好遊戲物件參數，容易出錯，只作為備案。

### 7.3 需要維護者操作的步驟

**建議在 Windows 專用伺服器的複本上做**：不影響單人存檔，也不用開圖形介面。伺服器執行時會寫入 `Pal/Saved/` 與 `Mods/`，所以**不要在 `.game/server/` 直接執行**。

1. 在 Steam 工作坊訂閱「UE4SS Experimental (Palworld)」（item ID `3625223587`；社群項目，請自行確認可以接受）。檔案會出現在 `C:\Program Files (x86)\Steam\steamapps\workshop\content\1623730\3625223587\`（依 Steam 程式庫位置而定）。
2. 二選一：
   - **伺服器路線**：
     1. 把 `.game/server/PalServer/` 整份複製到專案外的工作目錄（約 5 GB）。
     2. 編輯複本的 `Mods\PalModSettings.ini`（不存在就新增）：`bGlobalEnableMod=True`、`WorkshopRootDir=<步驟 1 的 1623730 資料夾>`、`ActiveModList=<該項目 Info.json 的 PackageName>`。
     3. 確認該項目 `Info.json` 的 `InstallRule` 有 `"IsServer": true`；沒有的話改走用戶端路線。
     4. 啟動複本的 `PalServer.exe`。
   - **用戶端路線**：在遊戲的「模組管理」啟用該項目，以**單人離線模式**進入世界。不要帶著模組進入官方伺服器（官方模組指南禁止）。
3. 依序按 `Ctrl+Numpad 6`（usmap）、`Ctrl+H`（C++ 標頭檔）、`Ctrl+Numpad 9`（UHT 標頭檔）。伺服器沒有視窗時改用 Lua 的 `DumpUSMAP()`，腳本可由工單 02 的執行者準備。
4. 把產生的 `.usmap` 與標頭檔資料夾複製到 `.cache/` 下工單 02 指定的位置。
5. 結束後把 `bGlobalEnableMod` 改回 `False`（用戶端在「模組管理」關閉）。

社群在 GitHub `PalworldModding/UsefulFiles` 另有現成的 `Mappings.usmap`。它是資料檔，但來源非官方、版本不一定相符，只在上述步驟做不到時才考慮，且需維護者同意下載。

## 8. 給工單 02 以後的建議

### 8.1 工具路線

1. **資料表與文字表**：沿用 CUE4Parse，讀 Windows 伺服器 pak，不需 usmap（§3）。
2. **圖示**：讀用戶端 pak，先實作固定結構解析（§4.1）；取得 usmap 後加上正規路徑並互相比對。
3. **版本閘門**：兩個 pak 的 `ProjectVersion` 必須相同；清單檔記錄兩個 pak 與兩個主執行檔的 SHA-256（§2.3）。
4. **靜態分析**：以伺服器執行檔為主、用戶端為對照。先以 §5.2 的方法產生「名稱 → 位址」對照表，再以 Ghidra 或 IDA 只反組譯清單中的函式（§6）。Linux 版的具名虛擬函式表用來替虛擬函式命名。
5. **遊戲內實測**：依 §7.3 取得 UE4SS 後，用於匯出 usmap、標頭檔，以及取得測試預期值。

### 8.2 現行 `tools/PalworldExtractor` 的處理：改良，不取代

原始碼零修改就能對 Windows 伺服器 pak 產生位元組相同的輸出，讀取與轉換核心完全適用。

| 部分 | 判定 | 說明 |
| --- | --- | --- |
| `Probe/Cue4ParseAssetArchiveReader` | 沿用 | 已支援 `--usmap` |
| `Extract/*`、`DataTableValueHelper` | 沿用 | 輸出相同 |
| `Validation/*`（第一層驗證、原子發布） | 沿用 | |
| `Probe/NativeCompressionBootstrap` | 沿用，需檢討 | 原生庫已移到 `.extractor/native/`（`--tools-dir` 可改）；缺檔時仍會從 GitHub `WorkingRobot/OodleUE` 下載，與「不從非官方來源下載可執行檔」的原則衝突 |
| `Steam/*`（SteamCMD 下載、Build ID 查詢） | 取代 | 改為讀 `.game/` 檔案本身的版本訊號（§2.3） |
| `Assets` 的 `palcalc` 頭像來源 | 移除 | D21 |
| `Assets` 的 `client` 頭像來源 | 改寫 | 現行走 CUE4Parse 正規路徑，遇到用戶端會拋例外；改為「有 usmap 走正規路徑，沒有則固定結構解析」，並擴充到道具、屬性、工作適應性與 `ui` |
| `Breeding/GoldenBreedingVerifier`（PalCalc 黃金基準） | 逐步取代 | 它依賴來源 3；工單 04 有了實測與虛擬碼推導的測試後改以那些為基準 |
| `Breeding/BreedingSolver` | 沿用到工單 04 | 規則改以虛擬碼為準時同步修正 |

### 8.3 空間需求

| 範圍 | 檔案數 | 未壓縮大小 |
| --- | --- | --- |
| 伺服器 `Pal/Content/Pal/DataTable/` | 952 | 81.6 MiB |
| 伺服器三語 `L10N/{zh-Hant,en,ja}/Pal/DataTable/` | 108 | 6.3 MiB |
| 伺服器 `Pal/Content/Pal/DataAsset/` | 1,500 | 3.2 MiB |
| 伺服器 `Pal/Content/Pal/Blueprint/`（實際只需少數） | 20,502 | 204.6 MiB |
| 用戶端 `PalIcon/Normal/` | 1,272 | 9.6 MiB |
| 用戶端 `InventoryItemIcon/Texture/` | 1,792 | 57.0 MiB |
| 用戶端 `Texture/UI/` | 2,657 | 140.8 MiB |
| 用戶端 `Texture/BuildObject/` | 1,074 | 43.6 MiB |
| （參考）用戶端全部 | 185,141 | 62,440 MiB（壓縮後 pak 37 GiB） |

`.cache/` 預估新增量：
- 原始匯出約 0.5 GiB；
- 反組譯專案 Ghidra 482 MB、IDA 972 MB（§6.5）；
- UE4SS 用的伺服器複本約 5 GB（放專案外）；
- usmap 與標頭檔數十 MB。

工單 02 完成後可歸檔的舊快取：`.cache/palworld-server/`（4.6 GB）、`.cache/steamcmd/`（160 MB）。

### 8.4 證據來源類別（提案，工單 05 定案）

把「等級」與「來源類別」拆成兩個軸，寫成「A（虛擬碼）」「A（實測）」這樣的組合：

| 來源類別 | 定義 | 可達的最高等級 |
| --- | --- | --- |
| 拆包 | 從本版本 pak 直接讀到的資料值 | A |
| 虛擬碼直讀 | 從本版本執行檔讀出的常數、分支或演算法；記錄函式位址與執行檔 SHA-256 | A：常數與無歧義的分支；B：需推斷呼叫關係或資料結構才成立的邏輯 |
| 遊戲內實測 | 以 UE4SS 呼叫函式或觀察結果；確定性結果記錄輸入輸出，機率性結果記錄樣本數與信賴區間 | A：確定性結果，或與虛擬碼推導值在 95% 信賴區間內一致；B：只有實測、沒有程式碼佐證的機率估計 |
| 反射名稱 | 只看到名稱，沒讀到實作 | B |
| 社群 | PalCalc、攻略、wiki | C 或 D |

規則核心採用的規則以「A（虛擬碼）＋A（實測）」為目標。

## 9. 未解問題

1. 用戶端資料表與伺服器的全表數值比對（需 usmap）。
2. `ui` 鍵表候選貼圖是否就是介面實際使用的那張（查介面藍圖引用，工單 03）。
3. 花冠葉泥泥在遊戲中顯示的頭像（工單 03）。
4. 屬性與工作適應性圖示編號與列舉值的對應表（工單 03）。
5. 奧滄鯨放不進配種牧場的判定位置（錨點見 §5.3，工單 04）。
6. 子代性別的決定函式尚未指認（工單 04）。
7. 工作坊 UE4SS 項目能否部署到專用伺服器（`IsServer`）；`GenerateCombiMonster` 的類別與參數（需 UE4SS 標頭檔）。
8. 遊戲 EULA 本文對逆向工程的規定未取得。官方模組指南沒提到逆向工程、拆包或再散布遊戲資產（既未允許也未禁止）；建議維護者自行閱讀 EULA。

## 10. 工單 01 問題對照

| 工單 01 的問題 | 答案 | 位置 |
| --- | --- | --- |
| 用戶端與伺服器是否同一版本？比現行新嗎？如何讀版本？ | 同為 `1.0.5.102999`、同一天建置，不比現行新；以 pak 內 `ProjectVersion` 加 SHA-256 判斷 | §2 |
| 伺服器還有沒有用？ | 有：資料表不需 usmap、反組譯主要對象、可跑 UE4SS；用戶端只負責圖示 | §1、§3、§5、§7 |
| 沒有 `.pdb` 時各來源能補多少？ | 反射資料、`__FUNCTION__`、UE4SS 標頭檔、Linux 版虛擬函式表合用，可命名到「類別::函式」或「類別::槽位」 | §5.5 |
| Ghidra 分析要多久？能否只分析選定函式？ | 能；匯入加 3 個函式 71 秒（IDA 82–85 秒）；完整分析不需要 | §6.5 |
| 需要匯出的路徑多大？`.cache/` 要多少？ | 原始匯出約 0.5 GiB，反組譯專案約 0.5–1 GB | §8.3 |
| 現行拆包工具哪些可沿用？改良還是取代？ | 改良；讀取、轉換、驗證沿用，SteamCMD 與 PalCalc 相關部分取代 | §8.2 |
| 新證據來源如何與 A–D 等級搭配？ | 等級與來源類別拆成兩軸 | §8.4 |

## 11. 來源

- **本機檔案（A）**：
  - `.game/client/Palworld/Pal/Content/Paks/Pal-Windows.pak`、`.game/server/PalServer/Pal/Content/Paks/Pal-WindowsServer.pak`，以及兩者的主執行檔與 `Manifest_*_Win64.txt`；
  - `.cache/palworld-server/`（Linux 版，比對用）、`data/palworld/`（現行資料）；
  - Ghidra 12.2 與 IDA 7.6 的實測輸出（不進版控）。
- **官方模組載入器說明（A）**：`.game/client/PalworldModUploader/docs/en/01-General.md`、`02-Package.md`、`04-Tech.md`。
- **既有研究**：`docs/research/palworld-mech-farm-eggs.md`（R4，貼圖固定結構與蛋圖示路徑）。
- **網路一手來源（2026-11-24 查閱）**：
  - Ghidra 12.2：`https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.2_build`；`GhidraDocs/GettingStarted.md`（JDK 25）；`Ghidra/RuntimeScripts/support/analyzeHeadlessREADME.md`、`analyzeHeadless.bat`；`…/format/pe/ImageRuntimeFunctionEntries_X86.java`、`…/opinion/AbstractProgramLoader.java`、`…/decompiler/DecompInterface.java`。
  - UE4SS：`https://docs.ue4ss.com/feature-overview/dumpers.html`、`https://docs.ue4ss.com/lua-api.html`、`https://docs.ue4ss.com/`；`https://raw.githubusercontent.com/UE4SS-RE/RE-UE4SS/main/assets/UE4SS-settings.ini`；`https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0`。
  - Pocketpair 官方：`https://docs.palworldgame.com/settings-and-operation/mod`；`https://guideline.palworldgame.com/palworld-mod-guideline`（繁中 PDF 2026-07-08）。
  - Steam 工作坊「UE4SS Experimental (Palworld)」：`https://steamcommunity.com/sharedfiles/filedetails/?id=3625223587`。
  - Steamless（`.bind` 與 `NoEncryption` 旗標）：`https://github.com/atom0s/Steamless`。
  - 社群（C 級）：`https://pwmodding.wiki/docs/users/ue4ss/downloading`、`…/installation-server`、`…/developers/useful-tools/fmodel`。
