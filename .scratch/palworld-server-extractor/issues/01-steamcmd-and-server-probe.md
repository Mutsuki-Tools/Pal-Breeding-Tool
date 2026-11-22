# 01: 跨平台 SteamCMD 引導與 Dedicated Server 探測（Probe）

**What to build:** 建立跨 Windows、macOS 與 Linux 的 `.NET 9` CLI 工具與自動化測試專案骨架，實作「一鍵自動引導該作業系統對應的 SteamCMD（macOS Apple Silicon 缺少 Rosetta 2 時顯示清楚指引）→ 匿名下載／更新免費的 Palworld Linux Dedicated Server（Steam App ID `2394010`）至受 `.gitignore` 排除的快取目錄 → 查詢目前 Steam Build ID → 以 `CUE4Parse` 掛載封裝檔並輸出完整實測探測報告」。探測報告必須能直接回答三件關鍵事實：伺服器實際涵蓋哪些資料表與欄位名稱、怪物參數表中各類條目（圖鑑帕魯、聯動／特殊變體、人類 NPC、塔主 `GYM_*`、野外頭目 `BOSS_*`）的旗標分布與差異（供敲定「可放入帕魯箱物種」的精準邊界），以及伺服器端是否具備 `zh-Hant` / `en` / `ja` 三語本地化資源與帕魯頭像貼圖。

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [x] 在 Windows 與 macOS（及 Linux）皆能透過同一指令建置並執行 CLI 的探測命令與 Steam Build ID 查詢，且不依賴 OS 專屬 shell 腳本
- [x] SteamCMD 自動依當前作業系統下載對應版本至受版控排除的本地快取，不需登入 Steam 帳號即可匿名下載／更新 Palworld Linux Dedicated Server（`2394010`）
- [x] 探測命令支援選填外部 `.usmap` 映射檔參數，並能在無 `.usmap` 情況下驗證現行 Dedicated Server 的關鍵資料表是否可直接反序列化
- [x] 輸出結構化探測報告（含文字摘要與機器可讀報表），清楚盤點：目標資料表的存在狀態／筆數／欄位清單、怪物參數表內各類物種（一般、亞種、特殊／聯動、NPC、`GYM_`、`BOSS_`）的統計與樣本差異、三語本地化資源盤點結果，以及頭像貼圖存在狀況
- [x] 針對離線探測與 SteamCMD 引導的邊界邏輯建立自動化測試，並以真實下載的 Dedicated Server 跑通一次實機探測，記錄與前期研究報告的核對結果

## Comments

### 2026-11-22 實機探測結果與前期研究報告核對

- **實測環境與指令**：Windows x64 + `.NET SDK 9.0.308` + `CUE4Parse 1.2.2` + 自動引導 `OodleUE` 函式庫（快取於 `.cache/native/`）。
  - 查詢 Build ID：`dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- build-id --json`
  - 下載與探測：`dotnet run --project tools/PalworldExtractor/src/PalworldExtractor.Cli -- probe`
- **Steam Build ID 核對**：遠端與本機下載皆為 **`25247047`**（更新時間 `2026-09-15T03:02:10Z`），與前期研究報告中 `Awy64/palworld-atlas-data` 紀錄完全一致。
- **無 `.usmap` 裸讀驗證（21/21 目標資料表全數成功）**：
  - 掛載總檔案數：`158,566`，探索到 `948` 張 DataTable（另見 `DA_BreedingItemEffectData.uasset` 與 `BP_PalGameSetting.uasset` 皆存在於伺服器封裝檔內）。
  - 核心資料表皆可於**無 `.usmap`** 下直接反序列化：
    - `DT_PalMonsterParameter`（753 筆 / 91 欄位）
    - `DT_PalHumanParameter`（433 筆 / 91 欄位）——**重要發現**：人類 NPC 獨立存放於 `DT_PalHumanParameter`，並未混入 `DT_PalMonsterParameter`（`DT_PalMonsterParameter` 中 `IsPal=false` 為 0 筆）。
    - `DT_PalCombiUnique`（258 筆 / 5 欄位：`ChildCharacterID`, `ParentGenderA`, `ParentGenderB`, `ParentTribeA`, `ParentTribeB`）——與前期研究報告之 257 筆相差 1 筆，待 Ticket 02 實作時逐筆核對（並確認親代性別欄位名稱）。
    - `DT_PassiveSkill_Main`（1,905 筆 / 38 欄位）——與前期研究報告完全一致。
    - `DT_WazaDataTable`（385 筆 / 27 欄位）、`DT_WazaMasterLevel`（5,772 筆 / 3 欄位）、`DT_WazaMasterTamago`（7,111 筆 / 2 欄位）。
    - `DT_PartnerSkill`（50 筆 / 9 欄位）與 `DT_PartnerSkillParameter`（682 筆 / 4 欄位）——**重要校正**：伺服器實際表名並非假設的 `DT_PalPartnerSkillParameter`，而是分為 `DT_PartnerSkill` 與 `DT_PartnerSkillParameter`。
    - `DT_PalDropItem`（1,029 筆 / 42 欄位）、`DT_ItemDataTable`（2,466 筆 / 53 欄位）、`DT_PalCharacterIconDataTable`（674 筆 / 1 欄位）、`DT_CharacterUpgradeMasterDataTable`（20 筆 / 4 欄位）、`DT_FriendshipRankTable`（14 筆 / 2 欄位）。
- **怪物參數表（`DT_PalMonsterParameter`，753 筆）分類與過濾邊界實證**：
  - `RegularPal`（`IsPal && !IsBoss && !IsTowerBoss && ZukanIndex > 0 && Suffix == ""`）：**215 筆**（其中 `IsUncapturable=True` 4 筆、`IgnoreCombi=True` 31 筆）。
  - `SubspeciesPal`（`ZukanIndex > 0 && Suffix != ""`）：**85 筆**（與研究報告 85 隻 `B` 亞種完全一致；全數 `IsUncapturable=False`）。
  - `SpecialOrCollabPal`（`IsPal && !IsBoss && !IsTowerBoss && ZukanIndex <= 0`）：**40 筆**（全數 `IgnoreCombi=True`，多為未實裝／聯動／特殊實體，如 `ElecLion`、`PinkKangaroo` 等；其中 `IsUncapturable=False` 37 筆）。
  - `BossVariant`（`IsBoss || BOSS_*`，含 17 筆 `RAID_*`）：**381 筆**。
  - `GymTowerBoss`（`IsTowerBoss || GYM_*`）：**32 筆**。
  - 候選過濾統計：`IsPal && !IsBoss && !IsTowerBoss && !IsUncapturable` 恰為 **333 筆**（對應 `palsphere-data` 口徑）；`IsPal && !IsBoss && ZukanIndex > 0` 為 **300 筆**（`Capturable` 為 296 筆），為 Ticket 02 提供精準可驗證的物種收錄邊界。
- **三語本地化資源實證（重大利多）**：
  - Dedicated Server 的 `Game.locres` 雖存在但為空（0 條目），但官方將**完整的三語翻譯直接存放在文字 DataTable** 內：
    - `zh-Hant`：`Pal/Content/L10N/zh-Hant/Pal/DataTable/Text/` 共 27 張表（含 `DT_PalNameText_Common` 322 筆、`DT_SkillNameText_Common`、`DT_SkillDescText_Common`、`DT_ItemNameText_Common`、`DT_UI_Common_Text_Common`、`DT_PartnerSkillAppendText` 等；實測讀出 `PAL_NAME_SheepBall=棉悠悠`、`PAL_NAME_Anubis=阿努比斯`、`PAL_NAME_Baphomet_Dark=闇魔羊`）。
    - `en`：`Pal/Content/L10N/en/Pal/DataTable/Text/` 同樣完整涵蓋（實測 `Lamball`、`Anubis`、`Incineram Noct`）。
    - `ja`：日文為遊戲原生語系，直接位於基礎路徑 `Pal/Content/Pal/DataTable/Text/`（實測 `モコロン`、`アヌビス`、`アビスゴート`）。
  - 結論：**Ticket 04 的 `zh-Hant` / `en` / `ja` 三語本地化可 100% 由官方 Dedicated Server 自主產出，無需依賴任何第三方翻譯來源。**
- **帕魯頭像貼圖實證（確認 ADR-0001 假設）**：
  - 伺服器內雖存在 482 個 `Pal/Content/Pal/Texture/PalIcon/Normal/T_*_icon_normal.uasset` 與 `DT_PalCharacterIconDataTable`（674 筆路徑對照），但抽樣檢查 `UTexture2D` 證實全為 **`0x0 / PF_Unknown / Mips=0 / HasPixels=False` 的伺服器空殼（Stripped Stub）**。
  - 結論：**確認 Ticket 05 必須啟用符合 ADR-0001 的可插拔頭像補齊模組（MIT 來源如 `tylercamp/palcalc` 或本機遊戲客戶端）。**
