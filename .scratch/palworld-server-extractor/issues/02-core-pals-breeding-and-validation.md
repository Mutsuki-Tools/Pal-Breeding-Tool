# 02: 核心帕魯與配種管線＋雙層驗證閘門

**What to build:** 依據 Ticket 01 探測報告實證確認的「可放入帕魯箱物種」過濾邊界與實際資料表路徑，打通第一條端對端資料轉換與驗證垂直切片：從 Dedicated Server 抽出核心帕魯本體資料（主鍵為引擎內部鍵名、保留圖鑑編號與亞種後綴、屬性、夜行性、體型、食量、稀有度、基礎數值、性別比、蛋型與大小、不寫死上限的工作適應性、移動與騎乘速度、耐力、掉落／牧場／夥伴技能參照）、配種與突變規則（配種力、同分優先序、含親代性別條件之特殊配種組合、突變蛋常數與規則、5 種功能蛋糕參數）與版本清單（manifest）。同時實作雙層驗證閘門：第一層檢查結構完整性、主鍵唯一性與比對前版 manifest 防筆數驟降（支援明確允許退化旗標），並僅於全部通過後原子性替換輸出；第二層內建完整的官方配種公式求解器，提供獨立驗證命令將實測拆出的全配對結果與 `tylercamp/palcalc` 基準進行 100% 黃金交叉比對。

**Blocked by:** 01: 跨平台 SteamCMD 引導與 Dedicated Server 探測（Probe）

**Status:** ready-for-agent

- [x] 物種收錄規則與 Ticket 01 實證結果一致（只收錄可放入帕魯箱的物種並以旗標區分是否登錄圖鑑與是否可配種），且輸出鍵序穩定、Git diff 乾淨
- [x] 成功自真實 Dedicated Server 產出帕魯本體、配種／突變／蛋糕規則與版本清單 JSON，工作適應性完整涵蓋 v1.0 擴張後之等級（不截斷於 Lv 5），食量等數值以官方伺服器為準
- [x] 實作第一層結構與退化防線：欄位缺失、主鍵重複或相對前版筆數異常驟降時會中止且不覆蓋既有正式輸出；加上明確允許旗標時可放行預期的清理縮減
- [x] 內建配種公式求解器通過離線單元／整合測試（涵蓋具性別條件之特殊配種組合、同種繁殖、排除特殊專屬子代、同分優先序平手決勝）
- [x] 執行黃金交叉驗證命令，以實測拆出資料計算全配對結果並與 `tylercamp/palcalc` 的全配對基準比對，達成 100% 吻合（或明確列出可證實之官方版本差異）

## Comments

### 2026-11-22 實機抽取與黃金交叉驗證結果

- **對應伺服器建置**：Steam Build ID `25247047`（無 `.usmap` 裸讀全數通過，包含 `DA_BreedingItemEffectData` 與 `BP_PalGameSetting`）。
- **物種收錄邊界實證**：
  - 條件：`IsPal && !IsBoss && !IsTowerBoss && !IsRaidBoss && !IsUncapturable && CombiRank > 0 && CombiRank < 9999 && existsIn(DT_PalBPClass)`。
  - 結果：精準收錄 **299** 隻可放入帕魯箱物種（圖鑑登錄 `isInPaldeck=true` 共 288 隻、非圖鑑 Terraria 聯動 `Yakushima*` 共 11 隻；一般配種池 `isStandardBreedable=true` 共 184 隻），與 `tylercamp/palcalc` `db.json`（299 隻）0 缺失、0 多餘完全對齊。
  - 完整過濾掉未實裝廢案（24 筆 `CombiRank=9999`）、油田敵人（6 筆 `*_Oilrig`）、任務分身（`Quest_Farmer03_*` 不在 `DT_PalBPClass`）、召喚怪（`SUMMON_*`）、不可捕獲之 `WorldTreeDragon`（枯星龍）與塔主／野外頭目。
- **官方表細節確認**：
  - `DT_PalCombiUnique`（258 筆）：去除 7 筆未實裝廢案自配組合（`PinkKangaroo`、`BeardedDragon`、`BlackFurDragon`、`WaterLizard`、`ElecLion`、`GrassDragon`、`DarkMutant`）與 1 筆官方重複列（Row 111 重複之 `HerculesBeetle_Ground + HerculesBeetle_Ground -> HerculesBeetle_Ground`，即多出 `palcalc`/257 的 1 筆）後，輸出 250 筆有效特殊組合（含 `CatMage + FoxMage` 雙向性別條件組合）。
  - 牧場產出：透過 `DT_PalBPClass` → Blueprint `StaticCharacterParameterComponent.SpawnItem`（含子 Blueprint 如 `BP_Alpaca_Normal` 沿 `SuperStruct` 回溯 `BP_Alpaca`）→ `DT_ItemLotteryDataTable`，29/29 牧場帕魯全數自動解析完成。
  - 工作適應性：輸出 12 項實裝適應性（排除全 0 之 `OilExtraction`），完整保留 v1.0 等級（59 隻高於 Lv 5、最高 Lv 8，如空渦龍採集 8、阿努比斯手工作業 6／挖掘 6／食量 8／飽食度 540）。
  - 蛋糕與突變規則：`DA_BreedingItemEffectData` 完整無 `.usmap` 讀出 `Cake02`–`Cake05`（併入基準 `Cake` 共 5 種）；`BP_PalGameSetting` 讀出 `Combi_*`、`WorkSuitabilityMaxRank=10`、`CharacterRankUpRequiredNumMap=[4,8,12,24]`、`PalEggRankInfoArray`、`PalEggMapObjectIdMap` 與 `PalEggMapObjectId_Mutation`，未於 CDO 覆寫之突變機率／保底 IV 常數以 v1.0.5 C++ 預設值補齊並標註於 `manifest.json`。
- **黃金交叉驗證結果（`verify-breeding`）**：
  - 基準配對總數（`tylercamp/palcalc` `breeding.json`）：**44,851**
  - 本管線實測求解總數：**44,851**
  - 完全吻合筆數：**44,851 / 44,851（100.0000%，0 不一致、0 缺漏、0 多出）**。
