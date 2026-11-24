# Windows 版遊戲本體與專用伺服器的可行性評估（工單 01 閘門）

> 研究日期：2026-11-24。評估對象：`.game/client/Palworld/`（Steam 版遊戲本體）與 `.game/server/PalServer/`（Windows 版專用伺服器）。比較基準：現行 `data/palworld/`（Linux 版專用伺服器，Build ID `25247047`、遊戲版本 `1.0.5.102999`）。
> 證據等級沿用既有研究：**A** 本機實測直接讀到／**B** 執行檔間接佐證／**C** 多個獨立社群來源一致／**D** 單一來源或推測。本報告新增的證據來源類別見 §6.7。
> 本研究只在 scratchpad 寫一次性試驗程式，沒有修改 `tools/`、`data/`、`.cache/`、`.game/` 的任何既有檔案。試驗程式另存於共享筆記資料夾 `ticket01-probe-scripts/`（不進版控）。

## 1. 總結論：**通過**（P7 尚待維護者操作）

| # | 條件 | 判定 | 一句話證據 |
| --- | --- | --- | --- |
| P1 | 兩個 pak 能掛載、確認 AES／unversioned／usmap | **通過** | 兩者皆未加密、可掛載；用戶端是 unversioned properties（需 usmap），**Windows 伺服器是 tagged properties（不需 usmap）** |
| P2 | 現行用到的全部表都讀得出 | **通過** | 以現行拆包工具（未修改原始碼的複本）直接指向 Windows 伺服器 pak，全部模組抽取成功並通過第一層驗證 |
| P3 | 數值與現行資料一致 | **通過** | 10 個輸出檔 SHA-256 與現行 `data/palworld/` **完全相同**；核心表 `.uexp` 與 Linux 版位元組相同 |
| P4 | app 需要的圖示都有真實像素 | **通過** | 用戶端不需 usmap 即可解出：帕魯頭像 298／299、道具圖示 181／181、屬性、工作適應性、`ui` 鍵表全部候選（解出 1,664 張；唯二失敗是兩張表都指向的 `T_ElecLion_icon_normal`，pak 中本來就沒有這張）；唯一缺口是花冠葉泥泥沒有專屬頭像 |
| P5 | 繁中、英、日三語 | **通過** | 三語各 1,704 條，與現行相同；pak 共含 16 個語系 |
| P6 | 能在執行檔定位關鍵機制函式 | **通過**（定位已實證；虛擬碼需安裝 Ghidra 後試做） | 不用反組譯器就定位到子代物種、遺傳、突變、頭目機率、遊戲設定預設值等函式位址，並直接讀出 6 個與現行寫死常數一致的機器碼常數 |
| P7 | 能取得遊戲內實測結果 | **無法判定**（需維護者操作） | 官方模組載入器支援 UE4SS 與 Lua，且**也支援 Windows 專用伺服器**；需維護者訂閱、啟用後才能驗證 |

依工單判定規則：P1–P5 全部通過 → **可取代來源 1（Linux 版伺服器拆包）與來源 2（網路圖示）**；P6 可行 → **可取代來源 3（網路研究的公式規則）**。兩者都成立，結論為**通過**。

需要維護者知道的三個關鍵事實：

1. **兩個 Windows 檔案的分工很清楚**：資料表與文字表從 **Windows 伺服器 pak** 讀（tagged properties，不需 usmap，數值與現行完全相同）；圖示從**用戶端 pak** 讀（只有用戶端有像素）；反組譯以**伺服器執行檔**為主（沒有 Steam DRM 外殼，程式碼與用戶端相同）。
2. **usmap 不是硬性前提**。用戶端貼圖可用固定結構解析（R4 的備援做法，本研究擴大驗證，1,664 張全部解出，失敗的只有 pak 中不存在的那一張）。usmap 仍建議取得（讓用戶端資產可以完整、正規地讀取），但不阻擋工單 02、03。
3. **定位函式不必等 Ghidra**。執行檔保留了 UE 反射資料（屬性名稱＋成員偏移、UFUNCTION 名稱＋原生函式指標）與 `__FUNCTION__` 字串，配合 `.pdata` 函式邊界，就能把「哪個函式讀了哪個配種參數」查出來。Ghidra 只在「把整段邏輯讀成虛擬碼」時需要。

## 2. 研究對象與版本

### 2.1 檔案清單（A）

| 項目 | 用戶端 | Windows 伺服器 | Linux 伺服器（現行） |
| --- | --- | --- | --- |
| pak | `Pal-Windows.pak` 39,254,065,482 B | `Pal-WindowsServer.pak` 5,137,179,101 B | `Pal-LinuxServer.pak` |
| pak 條目數 | 185,141 | 158,571 | 158,566 |
| 主執行檔 | `Palworld-Win64-Shipping.exe` 161,802,312 B | `PalServer-Win64-Shipping.exe` 152,583,168 B（另有同大小的 `-Cmd.exe`） | `PalServer-Linux-Shipping` 196,506,712 B |
| 除錯符號 | 無（清單列 `.pdb`，未發行） | 無（同左） | 無（ELF `stripped`，清單列 `.debug`／`.sym`，未發行） |
| `DefaultGame.ini` 的 `ProjectVersion` | `1.0.5.102999` | `1.0.5.102999` | `1.0.5.102999` |
| 執行檔建置時間（`Manifest_NonUFSFiles_*.txt`） | 2026-09-11T03:38:45Z | 2026-09-11T05:01:49Z | 2026-09-11T05:27:17Z |
| 執行檔 SHA-256（前 16 碼） | `e590b5e7bfaa3fea` | `21a98a4c2cad9453` | — |

### 2.2 三個 pak 的內容差異（A）

- **用戶端與 Windows 伺服器**：除音訊（`.wem` 4,314 個、`.bnk` 1,194 個）與 `.ubulk`（21,039 個，43.8 GiB，貼圖與網格的大型像素資料）外，用戶端只多 24 個檔（字型、著色器快取）；伺服器只多 `Pal/Config/DedicatedServerEngine.ini`。**遊戲資產路徑集合相同**。
- **Windows 與 Linux 伺服器**：只有平台設定檔與平台外掛描述檔不同。核心表 `.uexp` 位元組相同：`DT_PalMonsterParameter.uexp`（SHA-256 前 12 碼 `08d3d65358ee`）、`DT_PalCombiUnique.uexp`（`c1a27cdb9b68`）。
- **伺服器的貼圖都是空殼**：Windows 伺服器的 `T_SheepBall_icon_normal` 讀出 `PF_Unknown`、0 mip，與 Linux 版相同（A）。

## 3. P1–P5：資料與圖示

### 3.1 P1 掛載、加密與 unversioned（**通過**，A）

做法：一次性 .NET 9 主控台程式（CUE4Parse 1.2.2、`EGame.GAME_UE5_1`，沿用現行拆包工具的 Oodle 與 zlib-ng 原生庫的複本），提交全零 AES 金鑰後掛載。

| 項目 | 用戶端 | Windows 伺服器 |
| --- | --- | --- |
| 掛載 | 成功（0.3 秒） | 成功（0.15 秒） |
| pak 版本 | `PakFile_Version_Fnv64BugFix` | 同左 |
| 索引加密 `EncryptedIndex` | `False` | `False` |
| 加密條目 | 0 | 0 |
| 壓縮 | None、Oodle | None、Oodle |
| 套件旗標（`DT_PalMonsterParameter.uasset`） | `0x80002200`（含 `PKG_UnversionedProperties` `0x2000`） | `0x80000200`（不含） |
| 不給 usmap 讀資料表 | `ParserException: Package has unversioned properties but mapping file is missing` | 成功，753 列 |

結論：

- **不需要 AES 金鑰**。
- **用戶端需要 usmap**才能以 CUE4Parse 正規讀取任何資產（資料表、貼圖都一樣，載入封裝時即拋例外）。
- **Windows 伺服器不需要 usmap**，與現行 Linux 版相同。這是本研究最重要的發現：資料表的取得完全不受 usmap 影響。

### 3.2 P2 全部資料表讀得出（**通過**，A）

做法：把 `tools/PalworldExtractor/src/PalworldExtractor.Cli` 複製到 scratchpad 編譯（原始碼零修改），執行：

```text
extract --pak-dir .game/server/PalServer/Pal/Content/Paks --build-id winserver
        --cache-dir <scratchpad> --output-dir <scratchpad>/winserver-data --icon-source none
```

結果：抽取與第一層驗證全部通過，摘要與現行相同（帕魯 299、特殊配種組合 250、蛋糕 5、被動 115、主動技能 320、夥伴技能 299、道具 449、三語各 1,704 條）。

現行工具讀取的資產清單（即「全部」的定義）：

- 資產：`BP_PalGameSetting`、`DA_BreedingItemEffectData`、`BP_GliderComponent`、`BP_MonsterBase` 系列。
- 資料表：`DT_BossSpawnerLoactionData`、`DT_CapturedCagePal`、`DT_CharacterUpgradeMasterDataTable`、`DT_DungeonEnemySpawnDataTable`、`DT_FriendshipRankTable`、`DT_GainWorkSuitabilityRankItem`、`DT_ItemDataTable`、`DT_ItemLotteryDataTable`、`DT_LabResearchDataTable`、`DT_OperatingTablePassiveSkillDataTable`、`DT_PalAwakeningItemElement`、`DT_PalBPClass`、`DT_PalCharacterIconDataTable`、`DT_PalCombiUnique`、`DT_PalDropItem`、`DT_PalExpTable_V1`、`DT_PalFishPondLotteryDataTable`、`DT_PalFishShadowDataTable`、`DT_PalFishingSpotLotteryDataTable`、`DT_PalFishingSpotPalSpawnerDataTable`、`DT_PalHumanParameter`、`DT_PalMonsterParameter`、`DT_PalRaidBoss`、`DT_PalRecruitDataTable`、`DT_PalShopCreateData`、`DT_PalWildSpawner`、`DT_PaldexDistributionData`、`DT_PartnerSkill`、`DT_PartnerSkillParameter`、`DT_PassiveSkill_Main`、`DT_SupplyIncident_Pal_*`、`DT_TalentUpItem`、`DT_TechnologyRecipeUnlock`、`DT_WazaDataTable`、`DT_WazaMasterLevel`、`DT_WazaMasterTamago`。
- 文字表（`Pal/Content/L10N/{locale}/Pal/DataTable/Text/`）：`DT_ItemNameText(_Common)`、`DT_ItemDescriptionText_Common`、`DT_LabResearchText`、`DT_MapObjectNameText_Common`、`DT_PalFirstActivatedInfoText`、`DT_PalLongDescriptionText`、`DT_PalNameText(_Common)`、`DT_SkillNameText(_Common)`、`DT_SkillDescText_Common`、`DT_UI_Common_Text(_Common)`。

### 3.3 P3 數值一致（**通過**，A）

- 上述抽取結果與現行 `data/palworld/` 逐檔比對 SHA-256：`pals`、`breeding`、`passives`、`active-skills`、`partner-skills`、`items`、`progression`、`l10n/en`、`l10n/ja`、`l10n/zh-Hant` **10 個檔全部相同**；`manifest.json` 只差 `buildId` 與抽取時間。
- 抽樣核心表的原始 `.uexp` 位元組與 Linux 版相同（§2.2）。工單要求的 `DT_PalMonsterParameter`、`DT_PalCombiUnique`、`DT_PassiveSkill_Main`、蛋糕（`DA_BreedingItemEffectData`）、突變參數（`BP_PalGameSetting`）與文字表都已涵蓋在輸出比對中。
- 沒有需要解釋的差異：三份檔案同一天（2026-09-11）由同一版本建置，只是分平台各自烘焙（cook）。
- 限制：**用戶端**資料表的數值沒有直接比對（需要 usmap）。旁證是同一 `ProjectVersion`、同一天建置、資產路徑集合相同，而且配種相關函式的機器碼長度在兩個執行檔中完全相同（§4.2）。工單 02 取得 usmap 後可補做一次全表比對。

### 3.4 P4 圖示（**通過**，A）

做法：用戶端不給 usmap 時無法以 CUE4Parse 正規讀貼圖，因此改用 R4 §5.3 的固定結構解析並擴大適用範圍：在 `.uexp` 找到像素格式字串（`PF_*`）後，往前讀 `SizeX`／`SizeY`，往後讀 `FirstMipToSerialize`、`NumMips` 與第一個 mip 的 bulk 標頭（旗標、元素數、磁碟大小、偏移）。旗標含 `0x40`（inline）時像素緊接在後；含 `0x100`（存在獨立檔）時從同名 `.ubulk` 的指定偏移讀取。再以 BCnEncoder 解碼、SkiaSharp 存成 PNG。

覆蓋率（每張都實際解碼存成 PNG；抽樣目視確認圖案正確）：

| 類別 | 路徑來源 | 解出／目標 | 格式與尺寸 |
| --- | --- | --- | --- |
| 帕魯頭像（全部列） | `DT_PalCharacterIconDataTable` 的 457 個路徑 | 456／457（缺 `T_ElecLion_icon_normal`，不在 app 的 299 隻中） | `PF_DXT5` 128×128，mip0 在 `.ubulk`、共 8 mip（少數 inline、1 張 512×512、1 張 `PF_DXT1`） |
| 帕魯頭像（app 的 299 隻） | 同上 | **298／299** | — |
| 道具圖示（全部列） | `DT_ItemIconDataTable` 的 1,164 個路徑 | 1,163／1,164（缺的同樣是指向 `T_ElecLion_icon_normal` 的列） | 多數 `PF_DXT5` 256×256 inline；部分 128×128 或 512×512 在 `.ubulk`；另有 `PF_DXT1`、`PF_B8G8R8A8` |
| 道具圖示（app 的 181 個 `iconName`） | 同上 | **181／181**（含 9 種屬性蛋與突變帕魯蛋） | — |
| 屬性 | `Pal/Texture/UI/Main_Menu/T_Icon_element_00`–`08`、`UI/InGame/T_Icon_element_s_00`–`08` | 18／18 | `PF_DXT5` 48×48 |
| 工作適應性 | `Pal/Texture/UI/InGame/T_icon_palwork_00`–`13`、`_90` | 15／15 | `PF_DXT5` 64×64（另有 `IngameMenu/Research/T_icon_Research_PalWork_*` 版本） |
| `ui` 鍵表候選 | 見下表 | 12／12 | — |

`ui` 鍵表候選路徑（圖案已目視；「候選」表示尚未查證介面藍圖實際引用哪一張，留給工單 03）：

| 鍵 | 候選貼圖 | 尺寸 |
| --- | --- | --- |
| `breeding_farm` | `Pal/Texture/BuildObject/PNG/T_icon_buildObject_BreedFarm` | 256×256 |
| `gender_male`／`gender_female` | `Pal/Texture/UI/Main_Menu/T_Icon_PanGender_Male`／`_Female`（另有 `IngameMenu/OperatingTable/T_icon_Operating_Gender_*`） | 34×34 `PF_B8G8R8A8` |
| `mutation` | `Pal/Texture/UI/InGame/T_icon_enemy_Mutant`（紫色角盔） | 64×64 |
| `alpha` | `Pal/Texture/UI/InGame/T_icon_enemy_strong`（紅色角盔） | 64×64 |
| `lucky` | `Pal/Texture/UI/InGame/T_icon_pal_rare`（閃光菱形） | 36×36 |
| `nocturnal` | `Pal/Texture/UI/Main_Menu/T_icon_timezone_night` | 32×32 |
| （參考）未知蛋 | `Others/InventoryItemIcon/Texture/T_itemicon_Material_PalEgg_Unknown` | 256×256 |

注意事項：

- **資料表列鍵的大小寫與物種 ID 不一定相同**：`DT_PalCharacterIconDataTable` 中有 10 隻（如 `BadCatgirl`、`CowPal`、`Kirin_Ice`）只能不分大小寫比對到。
- **花冠葉泥泥（`PlantSlime_Flower`）沒有專屬頭像**：圖示表沒有這一列，pak 也沒有 `T_PlantSlime_Flower_icon_normal`（只有 `PalIcon/SKin/T_PlantSlime_Skin001_icon_normal`）。現行資料的頭像取自 PalCalc。遊戲實際顯示哪張圖未查證（D），工單 03 需要決定退回原種頭像或查明遊戲的對應方式。
- 無屬性蛋的路徑沒有 `_Normal_01` 後綴（R4 已記錄），一律以 `DT_ItemIconDataTable` 解析路徑。
- 速度：1,164 張道具圖示全部解碼 14 秒、457 張頭像 2 秒。

### 3.5 P5 三語文字（**通過**，A）

Windows 伺服器 pak 的 `Pal/Content/L10N/` 有 16 個語系（`de`、`en`、`es`、`es-MX`、`fr`、`id`、`it`、`ko`、`pl`、`pt-BR`、`ru`、`th`、`tr`、`vi`、`zh-Hans`、`zh-Hant`），日文是基底語系（`Pal/Content/Pal/DataTable/Text/`）。抽取結果三語各 1,704 條，與現行相同。抽樣：

| 類型 | 鍵 | zh-Hant | en | ja |
| --- | --- | --- | --- | --- |
| 帕魯 | `Alpaca` | 美露帕 | Melpaca | メルパカ |
| 帕魯 | `AmaterasuWolf_Dark` | 幽焰狼 | Kitsun Noct | カゲヌイ |
| 被動 | `CoolTimeReduction_Down_1` | 慢性子 | Easygoing | のんびり屋さん |
| 被動 | `Alien` | 未知生物細胞 | Otherworldly Cells | 未知の生体細胞 |
| 道具 | `AncientParts2` | 古代文明核心 | Ancient Civilization Core | 古代文明のコア |

`Pal/Content/Localization/Game/*/Game.locres` 只有 37 bytes（空），遊戲文字全部在上述文字表中；用戶端與伺服器的 `.locres` 位元組相同。

## 4. P6：在執行檔中定位關鍵機制（**通過**）

### 4.1 執行檔的性質（A）

| 項目 | 用戶端 | Windows 伺服器 | Linux 伺服器 |
| --- | --- | --- | --- |
| 除錯符號 | 無 | 無 | 無（`stripped`） |
| `.pdata`（函式邊界） | 483,089 個函式 | 448,385 個函式 | `.eh_frame` |
| 程式進入點 | 在 `.bind` 區段（Steam DRM 外殼的特徵） | 在 `.text` | — |
| `.text` 是否加密 | **否**（熵 6.65 與伺服器相同，程式碼交叉參照可正常解析） | 否 | 否 |
| MSVC RTTI 類別名 | 無遊戲類別（`.?AV` 共 2,201 個，全部是引擎與第三方） | 同左 | — |
| 具名符號 | 無 | 無 | 動態符號表 58,048 個，其中 **2,210 個 `UPal*`／`APal*`／`FPal*` 的虛擬函式表**（如 `_ZTV19UPalBreedingUtility`、`_ZTV15UPalGameSetting`、`_ZTV27UPalMapObjectBreedFarmModel`）；遊戲函式本身只有 5 個具名 |
| UE 反射名稱 | 有（UTF-8） | 有 | 有 |
| `__FUNCTION__` 字串（如 `UPalBreedingUtility::GenerateChildSaveParameter`） | 有 | 有 | 有 |
| 原始碼路徑字串 | `C:\works\Pal-UE-App\Source\Pal\*.cpp` 218 個 | 同左 | — |

### 4.2 三種不需反組譯器的定位方法（A，已實證）

1. **`__FUNCTION__` 字串 → 函式**：掃描 `.text` 中以 RIP 相對 `LEA` 指向該字串的指令，再用 `.pdata` 換算所屬函式起點。
2. **UFUNCTION 名稱 → 原生函式**：反射資料中的 `FNameNativePtrPair` 陣列以「名稱指標＋原生 exec 函式指標」成對存放，直接得到藍圖可呼叫函式的位址。
3. **UPROPERTY 名稱 → 成員偏移 → 讀取它的函式**：UE 5.1 的 `FPropertyParams`（每筆 64 bytes）在 +0 放名稱指標、+24 放型別旗標、+56 放成員偏移。取得偏移後，掃描 `.text` 中以該偏移為 `disp32` 的記憶體運算元，就知道哪些函式讀寫這個欄位。

### 4.3 各機制的定位結果

位址為 **Windows 伺服器** `PalServer-Win64-Shipping.exe`（映像基底 `0x140000000`）；括號內為用戶端對應位址。

| 機制 | 錨點 | 定位到的函式 | 等級 |
| --- | --- | --- | --- |
| 子代物種決定 | `UPalCombiMonsterParameter::FindChildCharacterID` | `0x142D1ACF0`（`0x142E70570`），1,367 bytes；讀 `CombiRank`（+0x100） | A（位置）|
| 最接近繁殖力 | `UPalDatabaseCharacterParameter::FindNearestCombiRank` | `0x142D1BB40`（`0x142E713C0`），1,069 bytes；讀 `CombiRank`、`CombiDuplicatePriority`（+0x104）、`IgnoreCombi` | A（位置）|
| 子代整體參數生成 | `UPalBreedingUtility::GenerateChildSaveParameter` | `0x142C94270`（`0x142DE98F0`），1,136 bytes | A（位置）|
| 被動遺傳＋隨機新增 | `UPalGameSetting::Combi_PassiveInheritNum`（`TArray<float>`，+0x1D48）、`Combi_PassiveRandomAddNum`（+0x1D58） | 兩者都只在 `0x142D39FF0` 被讀取 | A（位置）／B（用途） |
| 潛力值遺傳 | `Combi_TalentInheritNum`（`TArray<float>`，+0x1D38） | `0x142D3B100`、`0x142D3B5A0` | A／B |
| 突變判定 | `Combi_MutationRate`（float，+0x1DD8） | `0x142CA77A0` | A／B |
| 突變物種與保底 | `Combi_MutationRankCoefficient`／`RankDiffPenalty`／`RandomCoefficient`／`InitialRank`／`MinTalent` | 全部在 `0x142D1D620`；`MinTalent` 另見 `0x142C946E0`（緊接在 `GenerateChildSaveParameter` 之後的函式） | A／B |
| 子代為頭目帕魯 | `Combi_BossPalRate`（float，+0x1D68） | `0x142D1E0F0` | A／B |
| 遊戲設定預設值 | 上述所有欄位 | 全部被 `0x142DAEEB0`（10,217 bytes）寫入，推定為 `UPalGameSetting` 建構子 | B |
| 蛋糕效果 | UFUNCTION `CalcBreedBuffRate`、`CanProceedBreeding`、`FindConsumableBreedItem`、`CanConsumeBreedItem` | exec 函式 `0x14272DB40`、`0x14272DC40`、`0x14272F2A0`、`0x1428515D0` 等 | A（位置）|
| 子代性別 | 反射名稱 `ParentGenderA`／`ParentGenderB`、`EPalBreedStoppedReason::GenderMismatch`、`MaleProbability` | 尚未指認具體函式（錨點已有；推定由 `GenerateChildSaveParameter` 或其呼叫的函式處理，D） | B（錨點） |
| 配種牧場放入條件（奧滄鯨） | `UPalMapObjectBreedFarmModel`（Linux 版有具名虛擬函式表）、`WorkAssignDefineData_BreedFarm`、`EPalWorkAssignableCheckResult::*`、`IsAssignableFixedOnly`（exec `0x142A52CA0`）、`bIgnoreWorkableGenusCategories` | 有明確錨點，需反組譯追查；資料面未找到判定（伺服器 pak 中沒有任何資產引用 `WorkAssignDefineData_BreedFarm`，推定是 C++ 端設定） | B |

**直讀機器碼的實證**：在 `0x142DAEEB0` 內掃描 `mov dword [reg+disp32], imm32`，讀到以下預設值，與現行拆包工具「CDO 未覆寫時以 v1.0.5 C++ 預設常數補齊」所寫死的數值**完全一致**：

| 欄位（偏移） | 機器碼常數 | 現行 `breeding.json` |
| --- | --- | --- |
| `Combi_MutationRate`（+0x1DD8） | 0.01 | `baseRate` 0.01 |
| `Combi_MutationRankCoefficient`（+0x1DDC） | 0.5 | `rankCoefficient` 0.5 |
| `Combi_MutationRankDiffPenalty`（+0x1DE0） | 0.4 | `rankDiffPenalty` 0.4 |
| `Combi_MutationRandomCoefficient`（+0x1DE4） | 0.1 | `randomCoefficient` 0.1 |
| `Combi_MutationMinTalent`（+0x1DF0，byte）與 `Combi_MutationInitialRank`（+0x1DF1，byte） | 一條 16 位元寫入 `66 C7 87 F0 1D 00 00 5A 03`（`0x142DB122A`）：`0x5A`＝90、`0x03`＝3 | `minTalent` 90、`initialRank` 3 |
| `Combi_BossPalRate`（+0x1D68） | 0.1（建構子預設；`BP_PalGameSetting` 覆寫為 0.05，現行資料取覆寫值） | `bossPalRate` 0.05 |

這代表現行資料中標為「C++ 預設」的常數，從此可以升級為 A 級（執行檔直讀）證據，不再依賴 PalCalc 的二手說法。

另外，用戶端與伺服器中三個錨點函式的機器碼長度完全相同（1,136／1,367／1,069 bytes），佐證兩者是同一份原始碼。

### 4.4 反組譯成虛擬碼的可行性與成本

**可行性：高（B，尚未實際執行 Ghidra）。**理由：

- 程式碼沒有混淆或加密（伺服器沒有 DRM 外殼；用戶端 `.text` 雖然有 `.bind` 外殼，熵與交叉參照都正常）。Steamless 原始碼指出 SteamStub v3.x 的程式碼加密是可選的，由 `NoEncryption`（`0x04`）旗標控制；實測結果與「有外殼但沒加密」相符，但旗標本身未讀取（未證實）。不論如何，以伺服器執行檔為主就能避開這個問題。
- Ghidra 12.2 的 PE 載入器對 AMD64 會解析 `.pdata`，**匯入階段**就替每個 `RUNTIME_FUNCTION` 建立函式起點，不需要 PDB，也不需要完整分析（A，Ghidra 原始碼 `ImageRuntimeFunctionEntries_X86.java`、`AbstractProgramLoader.markAsFunction`）。
- `DecompInterface.decompileFunction(func, timeout, monitor)` 一次反組譯一個函式，`analyzeHeadless` 可以用 `-process … -noanalysis -postScript` 只跑腳本、不跑自動分析（A，Ghidra 官方 README 與原始碼）。「不跑自動分析也能得到可讀的虛擬碼」官方沒有保證（未證實）；可能需要先對目標函式及它呼叫的函式做局部反組譯，並套用 UE4SS 匯出的結構定義，才看得懂成員存取。

**成本**：

| 項目 | 數值 | 等級 |
| --- | --- | --- |
| 下載 | `ghidra_12.2_PUBLIC_20261016.zip`，569,712,708 B（約 543 MiB），來源 GitHub `NationalSecurityAgency/ghidra` 官方發布頁 | A |
| 前置需求 | **JDK 25**（本機只有 JDK 21，不符合），Python 3.9–3.15（只有 PyGhidra 需要），最低 4 GB RAM | A |
| headless 預設記憶體 | `MAXMEM_DEFAULT=2G`，以環境變數 `GHIDRA_HEADLESS_MAXMEM` 覆寫 | A |
| 只反組譯選定函式 | 估計每個函式數秒；數十個函式加匯入在 1 小時內 | D（估計，未實測） |
| 完整自動分析 | 官方沒有提供數據。以 `.text` 約 96 MiB、45 萬個函式的規模，估計需要數小時到十數小時、16–32 GB 記憶體 | D（估計，未實測） |

建議：工單 02 不做完整自動分析，改為「匯入（不分析）→ 以本研究的名稱→位址對照表為清單 → 只反組譯清單中的函式與其直接呼叫的函式」。先拿 `0x142DAEEB0`（遊戲設定建構子，結果可與 §4.3 的機器碼常數核對）試做一次，確認輸出可讀，再擴大到工單 04 的清單。

## 5. P7：遊戲內實測（**無法判定**，需維護者操作）

本機無法自行驗證：需要維護者訂閱、啟用 UE4SS，並啟動遊戲或伺服器。以下是依文件與執行檔得出的可行性評估。

### 5.1 取得與啟用途徑（A）

- 官方模組載入器支援 5 種模組，包括「UE4SS core」與「Lua (UE4SS)」，平台為 Windows（Steam）與 **Windows 專用伺服器**（`PalworldModUploader/docs/en/01-General.md`）。官方伺服器文件寫明伺服器端模組只支援 Windows 版，並說明部署方式：模組放到 `Mods\Workshop\…` 或以 `WorkshopRootDir` 指定，在 `Mods/PalModSettings.ini` 設 `bGlobalEnableMod=true` 與 `ActiveModList=<PackageName>`，UE4SS 會部署到 `Mods\NativeMods\UE4SS`；**模組的 `InstallRule` 必須含 `"IsServer": true` 才會部署到伺服器**（`docs.palworldgame.com/settings-and-operation/mod`）。
- Steam 工作坊上的 UE4SS 是「UE4SS Experimental (Palworld)」（item ID `3625223587`，作者 Oak，約 20.6 MB，對應 RE-UE4SS commit `2281fa31`，附 `MemberVariableLayout.ini`）。這是**社群重新打包的項目，不是 Pocketpair 官方發布**；頁面沒有提到是否支援伺服器（`IsServer`），未證實。
- 上游 RE-UE4SS 最新正式版 v4.0.0（2026-11-12）支援 UE 4.7–5.8，修了兩個 PalServer 問題；但 Palworld 改過引擎，需要另附 `MemberVariableLayout.ini`（社群，pwmodding.wiki）。

### 5.2 三項能力的評估

| 能力 | 方法（UE4SS 官方文件） | 評估 |
| --- | --- | --- |
| 匯出 usmap | 熱鍵 `Ctrl+Numpad 6`、GUI 的 Dumpers 分頁，或 Lua `DumpUSMAP()` | 可行（A，文件）；輸出位置文件未寫 |
| 匯出反射標頭檔 | C++ 標頭 `Ctrl+H`（`DumpOffsetsAndSizes=1` 會附偏移）；UHT 相容標頭 `Ctrl+Numpad 9` | 可行（A，文件） |
| Lua 呼叫配種函式 | `StaticFindObject`／`FindFirstOf` 取得物件，`obj:Func(args)` 或 `UObject:CallFunction`；`RegisterHook` 攔截 UFUNCTION | **部分可行**，見下 |

本研究從執行檔查到的事實（A）：

- **是 UFUNCTION、可從 Lua 直接呼叫的**：`GenerateCombiMonster`、`CanProceedBreeding`、`CalcBreedBuffRate`、`SetForceMutation`、`CanConsumeBreedItem`、`FindConsumableBreedItem`、`IsAssignableFixedOnly` 等（反射資料中有名稱與原生 exec 函式位址）。
- **不是 UFUNCTION 的**：`UPalCombiMonsterParameter::FindChildCharacterID`、`UPalBreedingUtility::GenerateChildSaveParameter`、`UPalDatabaseCharacterParameter::FindNearestCombiRank`（只出現在 `__FUNCTION__` 字串，反射資料中沒有獨立名稱）。Lua 無法直接呼叫這些核心函式。

因此實測可走兩條路：

1. **直接呼叫**：若 `GenerateCombiMonster` 能以兩個親代為輸入產生子代，就能批次取得「親代→子代」的確定性結果（子代物種），以及大量抽樣的機率性結果（被動、潛力值、性別、突變）。它屬於哪個類別、參數為何，要等 UE4SS 匯出標頭檔才知道。靜態函式庫函式要用類別預設物件當呼叫對象，文件沒有範例（未證實）。
2. **攔截觀察**：用 `RegisterHook` 攔截配種牧場產蛋相關的 UFUNCTION，或定期讀取配種牧場與帕魯蛋物件的屬性，在離線伺服器或單人模式中掛機累積樣本。速度受產蛋間隔限制（配種牧場 300 秒；古代文明配種器 10 秒，R4）。

結論：usmap 與標頭檔的匯出可行性高；以 Lua 取得測試預期值至少可走「攔截觀察」，能否「直接呼叫」要等標頭檔確認。P7 判定維持**無法判定**，在維護者完成 §9 步驟後由工單 02 或 04 補判。依判定規則，P6 已通過，P7 不影響「可取代來源 3」的結論。

## 6. 需要回答的其他問題

### 6.1 用戶端與伺服器是否同一版本？如何從檔案讀出版本？

- **同一版本**：兩者 `ProjectVersion` 都是 `1.0.5.102999`，執行檔建置時間都是 2026-09-11（A）。與現行資料（Linux 版，Build ID `25247047`）也是同一版本，**不比現行新**；Windows 伺服器的資料表與 Linux 版位元組相同（A）。
- **可讀的版本訊號**（由可靠到輔助）：
  1. pak 內 `Pal/Config/DefaultGame.ini` 的 `ProjectVersion=`（現行工具已在讀，A）。
  2. 主執行檔 SHA-256（區分同版本的不同建置）。
  3. 根目錄 `Manifest_NonUFSFiles_Win64.txt` 中主執行檔的建置時間戳記。
  4. 引擎版本字串 `++UE5+Release-5.1-CL-0`（用戶端執行檔中的 UTF-16 字串）。
- **讀不到的**：執行檔沒有 Windows 版本資源（`VERSIONINFO` 為空）；`.game/` 沒有 Steam 的 `appmanifest_*.acf`，因此讀不到 Steam Build ID（R4 記錄用戶端 Build ID 為 `25246127`，來自 Steam 程式庫）。官方模組說明指出 `Info.json` 的 `MinRevision` 對應「標題畫面版本號的最後 5 碼」，即 `102999`（A，`PalworldModUploader/docs/en/02-Package.md`）。
- 建議工單 02 的版本一致性檢查以「兩個 pak 的 `ProjectVersion` 相同」為準，並在清單檔記錄兩個執行檔與兩個 pak 的 SHA-256。

### 6.2 伺服器還有沒有用？

有，而且角色比預期重要：

| 用途 | 只有伺服器 | 只有用戶端 |
| --- | --- | --- |
| 不需 usmap 讀資料表與文字表 | ✔（tagged properties） | |
| 貼圖像素、字型、音訊 | | ✔ |
| 靜態分析的主要對象 | ✔（沒有 `.bind` 外殼、較小） | |
| 在遊戲中實測（UE4SS＋Lua） | ✔ 官方模組載入器支援 Windows 專用伺服器，可不開圖形介面 | ✔ 單人離線模式 |
| 交叉驗證 | 兩個執行檔的同名函式可互相對照 | |

### 6.3 沒有 `.pdb` 時，各來源能補上多少函式辨識？

| 來源 | 能補上的 | 補不上的 |
| --- | --- | --- |
| 執行檔內的反射資料（本研究已實證） | 全部 UPROPERTY 的名稱、型別與成員偏移；全部 UFUNCTION 的名稱與原生 exec 函式位址；列舉值名稱 | 非反射的 C++ 函式（如 `FindChildCharacterID` 的內部輔助函式）、區域變數 |
| `__FUNCTION__` 字串 | 有記錄錯誤或檢查的函式（本研究找到 `UPalBreedingUtility::GenerateChildSaveParameter` 等數十個配種相關名稱） | 沒有記錄的函式 |
| UE4SS 匯出的標頭檔 | 類別階層、成員型別與偏移、函式簽章（可匯入 Ghidra 當結構定義） | 函式的實作位址；非反射成員 |
| Linux 版伺服器執行檔 | 2,210 個遊戲類別的**具名虛擬函式表**，可據此替 Windows 版的虛擬函式命名（以類別＋槽位編號） | 非虛擬函式；遊戲函式本身只有 5 個具名 |

結論：把以上三者合併後，配種相關的關鍵函式都能命名到「類別::函式」或「類別::虛擬槽位」等級，足以支援工單 04。例如 Linux 版的 `_ZTV27UPalMapObjectBreedFarmModel` 有約 157 個槽位（同表中只繼承 `UObject` 的類別如 `UPalGameSetting` 約 87 個），奧滄鯨研究要追的配種牧場判定若是虛擬函式，就可依這多出的約 70 個槽位逐一命名比對（推論，D）。

### 6.4 Ghidra 分析 150MB 執行檔要多久、多少記憶體？能否只分析選定函式？

- **能只分析選定函式**（A，Ghidra 原始碼與官方 README）：`.pdata` 在匯入時就建立函式起點；`analyzeHeadless … -noanalysis -postScript` 不跑自動分析；`DecompInterface` 逐一反組譯指定函式。
- **時間與記憶體**：官方沒有數據（未證實）。估計（D）：只反組譯選定函式時，匯入加數十個函式在 1 小時內、headless 預設 2 GB 記憶體可能就夠；完整自動分析需要數小時到十數小時、16–32 GB。實際數字在工單 02 以 `0x142DAEEB0` 試做時記錄。
- 前置需求：Ghidra 12.2 需要 **JDK 25**，本機的 JDK 21 不符合。

### 6.5 需要匯出的路徑多大？`.cache/` 要多少空間？

| 範圍 | 檔案數 | 未壓縮大小 |
| --- | --- | --- |
| 伺服器 `Pal/Content/Pal/DataTable/` | 952 | 81.6 MiB |
| 伺服器三語 `L10N/{zh-Hant,en,ja}/Pal/DataTable/` | 108 | 6.3 MiB |
| 伺服器 `Pal/Content/Pal/DataAsset/` | 1,500 | 3.2 MiB |
| 伺服器 `Pal/Content/Pal/Blueprint/`（全部，實際只需少數） | 20,502 | 204.6 MiB |
| 用戶端 `PalIcon/Normal/` | 1,272 | 9.6 MiB |
| 用戶端 `InventoryItemIcon/Texture/` | 1,792 | 57.0 MiB |
| 用戶端 `Texture/UI/`（全部） | 2,657 | 140.8 MiB |
| 用戶端 `Texture/BuildObject/` | 1,074 | 43.6 MiB |
| （參考）用戶端全部 | 185,141 | 62,440 MiB（壓縮後 pak 37 GiB） |

估計 `.cache/` 新增：原始匯出約 0.5 GiB（含 PNG 原圖）；Ghidra 本體解壓後與 JDK 25 合計約 1–2 GB（估計，D），只匯入不完整分析的專案估計數 GB（D，工單 02 實測記錄）；若要在伺服器上跑 UE4SS，需複製一份 Windows 伺服器（約 5 GB，見 §9）；usmap 與標頭檔數十 MB 以內。合計遠小於 H 槽剩餘的 3.8 TB。工單 02 完成後可歸檔的舊快取：`.cache/palworld-server/`（4.6 GB）與 `.cache/steamcmd/`（160 MB）。

### 6.6 現行 `tools/PalworldExtractor` 哪些可以沿用？建議改良還是取代？

**建議改良，不取代。**原始碼零修改就能對 Windows 伺服器 pak 產生位元組相同的輸出，代表讀取與轉換核心完全適用。

| 部分 | 判定 | 說明 |
| --- | --- | --- |
| `Probe/Cue4ParseAssetArchiveReader`（CUE4Parse 讀取） | 沿用 | 已支援 `--usmap`；Windows 伺服器 pak 直接可用 |
| `Extract/*`（資料表轉換）、`DataTableValueHelper` | 沿用 | 輸出相同 |
| `Validation/*`（第一層驗證、原子發布） | 沿用 | |
| `Probe/NativeCompressionBootstrap` | 沿用，需檢討 | 目前會從 GitHub `WorkingRobot/OodleUE` 下載 Oodle 原生庫，與「不從非官方來源下載可執行檔」的新原則衝突，工單 02 需決定處理方式 |
| `Steam/*`（SteamCMD 下載、Build ID 查詢） | 取代 | 新流程的輸入是維護者自己的 `.game/`；改為讀檔案本身的版本訊號（§6.1） |
| `Assets/IPalIconSourceProvider` 的 `palcalc` 來源 | 移除 | D21 |
| `Assets` 的 `client` 來源（`LocalClientPalIconSourceProvider`） | 改寫 | 現行實作走 CUE4Parse 正規路徑，遇到用戶端會拋例外；改為「有 usmap 走正規路徑、沒有則走固定結構解析」，並擴充到道具、屬性、工作適應性與 `ui` 類別 |
| `Breeding/GoldenBreedingVerifier`（PalCalc 黃金基準） | 逐步取代 | 它本身依賴來源 3；工單 04 有了遊戲內實測與虛擬碼推導的測試後，改以那些為基準 |
| `Breeding/BreedingSolver` | 沿用到工單 04 定案 | 規則改以虛擬碼為準時同步修正 |

### 6.7 「遊戲內實測」「虛擬碼直讀」與 A／B／C／D 的關係（提案，工單 05 定案）

建議把「等級」與「來源類別」拆成兩個軸，報告中寫成「A（虛擬碼）」「A（實測）」這樣的組合：

| 來源類別 | 定義 | 可達的最高等級 |
| --- | --- | --- |
| 拆包 | 從本版本 pak 直接讀到的資料值 | A |
| 虛擬碼直讀 | 從本版本執行檔讀出的常數、分支條件或完整演算法（機器碼或反組譯虛擬碼），並記錄函式位址與執行檔 SHA-256 | A：常數與無歧義的分支；B：需要推斷呼叫關係或資料結構才成立的邏輯 |
| 遊戲內實測 | 在本版本遊戲中以 UE4SS 呼叫函式或觀察結果；確定性結果記錄輸入與輸出，機率性結果記錄樣本數與信賴區間 | A：確定性結果，或機率性結果與虛擬碼推導值在 95% 信賴區間內一致；B：只有實測、沒有程式碼佐證的機率估計 |
| 反射名稱 | 只看到名稱，沒有讀到實作 | B |
| 社群 | PalCalc、攻略、wiki | C 或 D（現行定義不變） |

規則核心採用的規則以「A（虛擬碼）＋A（實測）」為目標；只有其中一項時在報告中註明。

## 7. 建議的工具路線（工單 02、03、04）

1. **資料表與文字表**：沿用 CUE4Parse，讀 **Windows 伺服器 pak**，不需 usmap。現行抽取邏輯直接沿用。
2. **圖示**：讀**用戶端 pak**。先實作「固定結構解析」（不需 usmap，本研究已涵蓋全部目標格式：`PF_DXT5`、`PF_DXT1`、`PF_B8G8R8A8`，inline 與 `.ubulk`）；取得 usmap 後增加正規路徑並互相比對。
3. **版本閘門**：兩個 pak 的 `ProjectVersion` 必須相同；清單檔記錄兩個 pak 與兩個主執行檔的 SHA-256。
4. **靜態分析**：以 **Windows 伺服器執行檔**為主、用戶端為對照。先用本研究的三種掃描法（Python，不需安裝工具）產生「名稱→位址」對照表；再用 Ghidra 無介面模式只反組譯對照表中的函式。Linux 版執行檔的具名虛擬函式表用來替虛擬函式命名。
5. **遊戲內實測**：UE4SS 透過官方模組載入器啟用；優先考慮在 **Windows 專用伺服器**上執行（不需開圖形介面、可腳本化），用戶端單人離線模式為備案。用於匯出 usmap、標頭檔，以及以 Lua 呼叫配種函式取得測試預期值。

## 8. 給工單 02、03 的事實清單

- **表名清單**：§3.2（另加 `DT_ItemIconDataTable`、`DT_PalCharacterIconDataTable` 作為圖示路徑來源；這兩張是 `CompositeDataTable`，父表為 `*_Common`）。
- **貼圖路徑規律**：§3.4 兩張表。頭像 `/Game/Pal/Texture/PalIcon/Normal/T_{ID}_icon_normal`；道具 `/Game/Others/InventoryItemIcon/Texture/T_itemicon_*`（一律查 `DT_ItemIconDataTable`）；屬性 `UI/Main_Menu/T_Icon_element_NN`；工作適應性 `UI/InGame/T_icon_palwork_NN`。`NN` 與 `EPalElementType`、`EPalWorkSuitability` 列舉值的對應尚未逐一核對（目視：`element_00` 為無屬性、`palwork_00` 為生火），工單 03 要建立對應表並目視驗證。
- **usmap 需求**：資料表不需要；用戶端貼圖可不需要；要以 CUE4Parse 正規讀用戶端任何資產才需要。
- **版本讀取方式**：§6.1。
- **貼圖固定結構**（無 usmap 備援）：`.uexp` 內 `FString PixelFormat` 前 12 bytes 依序是 `SizeX`、`SizeY`、`PackedData`；字串之後依序是 `FirstMipToSerialize`、`NumMips`，接著第一個 mip 的 bulk 標頭：旗標（int32）、元素數（int32）、磁碟大小（int32）、偏移（int64），之後若 inline 即為像素。實作參考共享筆記 `ticket01-probe-scripts/Program.cs` 的 `RawTex`。
- **已知缺口**：花冠葉泥泥沒有專屬頭像；圖示表列鍵需不分大小寫比對。

## 9. 只能由維護者操作的步驟

以下步驟都需要維護者本人同意或操作，本研究沒有執行。完成任一項後，告知工單 02 的執行者即可接續。

### 9.1 安裝 Ghidra（工單 02 的虛擬碼部分需要）

1. 安裝 **JDK 25**（64 位元）。來源請用官方發行版（例如 Eclipse Adoptium 或 Oracle 官網）。現有的 JDK 21 可保留，以 Ghidra 的 `support/launch.properties` 中 `JAVA_HOME_OVERRIDE=` 指定 Ghidra 使用 JDK 25。
2. 從 `https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.2_build` 下載 `ghidra_12.2_PUBLIC_20261016.zip`（569,712,708 bytes），核對發布頁上的 SHA-256。
3. 解壓到專案外的工具目錄（例如 `H:\Tools\ghidra_12.2_PUBLIC`），不要放進倉庫。
4. 不需要開圖形介面；工單 02 會以 `support\analyzeHeadless.bat` 執行。

（本機另有 `C:\IDA Pro 7.6`。本研究沒有使用；要不要用、授權狀態是否沒問題，由維護者決定。專案路線仍以 Ghidra 為準。）

### 9.2 取得 usmap 與反射標頭檔（UE4SS）

**建議在 Windows 專用伺服器的複本上做**：不會影響自己的單人存檔，也不用開圖形介面。但伺服器執行時會寫入 `Pal/Saved/` 與 `Mods/`，所以**不要直接在 `.game/server/` 執行**（`.game/` 是唯讀資料夾）。

1. 在 Steam 工作坊訂閱「UE4SS Experimental (Palworld)」（item ID `3625223587`）。注意這是社群重新打包的項目（作者 Oak），不是 Pocketpair 官方發布；訂閱前請自行確認可以接受。訂閱後檔案會出現在 `C:\Program Files (x86)\Steam\steamapps\workshop\content\1623730\3625223587\`（依實際 Steam 程式庫位置而定）。
2. 二選一：
   - **伺服器路線**：把 `.game/server/PalServer/` 整份複製到專案外的工作目錄（約 5 GB），編輯複本的 `Mods\PalModSettings.ini`（不存在就新增）：`bGlobalEnableMod=True`、`WorkshopRootDir=<步驟 1 的 1623730 資料夾>`、`ActiveModList=<該項目 Info.json 的 PackageName>`。打開該項目的 `Info.json`，確認 `InstallRule` 有 `"IsServer": true`；沒有的話伺服器不會部署它，請改走用戶端路線。啟動複本的 `PalServer.exe`。
   - **用戶端路線**：在遊戲的「模組管理」啟用該項目，以**單人離線模式**進入世界。不要帶著模組進入官方伺服器（官方模組指南禁止）。
3. 進入後依序按：`Ctrl+Numpad 6`（匯出 usmap）、`Ctrl+H`（匯出 C++ 標頭檔）、`Ctrl+Numpad 9`（匯出 UHT 相容標頭檔）。伺服器沒有視窗時改用 Lua 的 `DumpUSMAP()`，這一步可以請工單 02 的執行者先寫好一個小 Lua 腳本給你放進去。
4. 把產生的 `.usmap` 與標頭檔資料夾（在 UE4SS 安裝目錄下，實際位置以畫面或日誌為準）複製到 `.cache/` 下工單 02 指定的位置，並告知完成。
5. 結束後把 `bGlobalEnableMod` 改回 `False`（用戶端在「模組管理」關閉即可）。

### 9.3 可選：社群現成的 usmap

社群在 GitHub `PalworldModding/UsefulFiles` 提供現成的 `Mappings.usmap`（pwmodding.wiki 推薦）。這是資料檔、不是可執行檔，但來源不是官方，版本也不一定與本機一致。只有在 9.2 做不到、又急需正規讀取用戶端資產時才考慮，並需維護者同意下載。

## 10. 未解問題

1. 用戶端資料表與伺服器的全表數值比對（需 usmap）。
2. `ui` 鍵表候選貼圖是否就是介面實際使用的那張（需查介面藍圖的引用，工單 03）。
3. 花冠葉泥泥在遊戲中顯示的頭像。
4. 奧滄鯨放不進配種牧場的判定位置（錨點已列於 §4.3，需反組譯，工單 04）。
5. Ghidra 實際分析時間與記憶體（官方無數據；工單 02 以 `0x142DAEEB0` 試做時記錄）。
6. 用戶端 SteamStub 外殼的 `NoEncryption` 旗標未讀取（不影響路線，以伺服器執行檔為主）。
7. 工作坊 UE4SS 項目能否部署到專用伺服器（`IsServer`）、`GenerateCombiMonster` 的類別與參數（需 UE4SS 標頭檔）。
8. 遊戲 EULA 本文對逆向工程的規定未取得；官方模組指南沒有提到逆向工程、拆包或再散布遊戲資產（既未允許也未禁止）。D21 的版權聲明做法不受影響，但建議維護者自行閱讀 EULA。

## 11. 來源

- 本機檔案（A）：`.game/client/Palworld/Pal/Content/Paks/Pal-Windows.pak`、`.game/server/PalServer/Pal/Content/Paks/Pal-WindowsServer.pak`、兩者的主執行檔與 `Manifest_*_Win64.txt`；`.cache/palworld-server/`（Linux 版，比對用）；`data/palworld/`（現行資料）。
- 官方模組載入器說明（A）：`.game/client/PalworldModUploader/docs/en/01-General.md`、`02-Package.md`、`04-Tech.md`。
- 既有研究：`docs/research/palworld-mech-farm-eggs.md`（R4，貼圖固定結構與蛋圖示路徑）。
- 網路一手來源（2026-11-24 查閱，完整清單見共享筆記 `web-primary-sources.md`）：
  - Ghidra 12.2 發布頁與原始碼：`https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.2_build`；`GhidraDocs/GettingStarted.md`（JDK 25）；`Ghidra/RuntimeScripts/support/analyzeHeadlessREADME.md`、`analyzeHeadless.bat`（`MAXMEM_DEFAULT=2G`）；`Ghidra/Features/Base/src/main/java/ghidra/app/util/bin/format/pe/ImageRuntimeFunctionEntries_X86.java`、`…/opinion/AbstractProgramLoader.java`；`Ghidra/Features/Decompiler/src/main/java/ghidra/app/decompiler/DecompInterface.java`。
  - UE4SS 官方文件：`https://docs.ue4ss.com/feature-overview/dumpers.html`、`https://docs.ue4ss.com/lua-api.html`、`https://docs.ue4ss.com/`；設定檔 `https://raw.githubusercontent.com/UE4SS-RE/RE-UE4SS/main/assets/UE4SS-settings.ini`；v4.0.0 發布說明 `https://github.com/UE4SS-RE/RE-UE4SS/releases/tag/v4.0.0`。
  - Pocketpair 官方：專用伺服器模組 `https://docs.palworldgame.com/settings-and-operation/mod`；模組使用指南 `https://guideline.palworldgame.com/palworld-mod-guideline`（繁中 PDF 2026-07-08）。
  - Steam 工作坊「UE4SS Experimental (Palworld)」：`https://steamcommunity.com/sharedfiles/filedetails/?id=3625223587`。
  - Steamless 原始碼（`.bind` 與 `NoEncryption` 旗標）：`https://github.com/atom0s/Steamless`（`Steamless.Unpacker.Variant31.x64/Main.cs`、`Classes/SteamStubDrmFlags.cs`）。
  - 社群（C 級）：`https://pwmodding.wiki/docs/users/ue4ss/downloading`、`…/installation-server`、`…/developers/useful-tools/fmodel`。
