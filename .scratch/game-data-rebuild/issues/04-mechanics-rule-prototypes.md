Status: ready-for-agent
Type: prototype

# 04: 機制規則原型

**What to build:** 依 `.cache/` 中的虛擬碼，把可用的機制規則寫成**可驗證的原型程式碼**，放在 `tools/` 下（語言：C#／.NET，2026-12-14 維護者定案）。至少涵蓋：

- 子代物種（特殊配種組合、繁殖力公式、決勝順序、配種牧場放入條件）；
- 被動遺傳與隨機新增（含跳過錯誤能否精確重現，藍圖 Q15）；
- 突變判定與突變帕魯蛋的性別；
- 子代性別；
- 潛力值遺傳；
- 5 種蛋糕的效果。

每條規則都要標明證據：函式名稱或位址、遊戲版本、證據等級。原型讀取 `data/` 的解讀後資料，不重複解析遊戲檔案。

**Blocked by:** 02, 03

## 驗收條件

- [x] 每條規則一個模組或函式，並附一組測試
- [x] 測試預期值依優先順序取自：虛擬碼推導 > PalCalc 黃金基準；每個測試標明來源
- [x] 與 PalCalc 黃金基準不同之處逐條列出並說明哪一方正確
- [x] 無法從虛擬碼確定的規則明確標為「未證實」，不以猜測補上
- [x] 一個指令即可跑完全部測試，在 macOS 上全綠

## Comments

- **2026-12-14（Claude，分流為 ready-for-agent）**：開工前定案以下事項：
  - **不使用 UE4SS（維護者 2026-12-14 決定）**：
    - 不做遊戲內實測。測試預期值只取自虛擬碼推導，其次是 PalCalc 黃金基準。
    - 原本「提供 Lua 腳本給維護者執行」的驗收條件已刪除。
    - 只靠虛擬碼與黃金基準仍無法確定的規則，一律標為「未證實」。
  - **語言（維護者 2026-12-14 定案）**：C#／.NET 9。
    - 在 `tools/` 下新增規則原型專案與對應的 xUnit 測試專案，加進 `tools/PalworldExtractor/PalworldExtractor.sln`，讓一個 `dotnet test` 就能跑完全部測試。
    - 原型只讀 `data/palworld/`，不解析遊戲檔案。
  - **證據來源**：工單 02 的 `.cache/decompiled/server/` 已有 Ghidra 虛擬碼，函式對照見可行性報告 §5.3。
    - 需要更多函式時，可以在 `tools/PalworldExtractor/unpack-list.json` 的反組譯清單加位址，再重跑 `unpack`。遊戲路徑一律只讀。
    - 用戶端執行檔只在需要交叉比對時才反組譯。
  - **取代 `BreedingSolver`**：現行 `Breeding/BreedingSolver.cs` 寫死了「同種配種得同種」，要以原型中依虛擬碼寫成的子代物種規則取代。`verify-breeding` 改用新規則，舊的求解程式移除。
  - **PalCalc 黃金基準**：
    - 可以照現行 `verify-breeding` 的方式，下載 PalCalc 的 `breeding.json` 到 `.cache/golden/`。
    - 這是資料檔，不是可執行檔，但仍要固定來源版本與 SHA-256，不符就拒絕使用。
    - 除此之外不下載任何東西。
  - **配種牧場放入條件（奧滄鯨，D19）**：從 `UPalMapObjectBreedFarmModel` 等處追查（可行性報告 §5.3）。
    - 找到遊戲的實際判定時，寫成可由資料判斷的規則，並列出哪些物種會被排除。
    - 找不到時，標為「未證實」，排除清單維持專案自行維護。
  - **藍圖 Q15（隨機新增偶爾跳過）**：查明能否依虛擬碼精確重現，並在原型中實作或標為「未證實」。是否在 app 中重現，由工單 06 決定。
  - **著作權**：程式註解、測試與工單留言只能引用函式名稱、位址、常數，並用文字或公式重述邏輯，不貼整段虛擬碼。
  - **交付給工單 05**：在工單留言附一份規則總表，每條規則列出：
    - 證據（函式、位址、遊戲版本）
    - 證據等級
    - 對應的測試
    - 與 PalCalc 黃金基準和現行研究報告的差異

- **2026-12-14（Claude，實作紀錄）**：分支 `feat/04-mechanics-prototypes`（未 push、未合併）。
  - **成果**：
    - 新專案 `tools/PalworldMechanics`（類別庫＋xUnit），已加入 `tools/PalworldExtractor/PalworldExtractor.sln`。原型只讀 `data/palworld/`。
    - `dotnet test tools/PalworldExtractor/PalworldExtractor.sln` 在 macOS 全綠：規則原型 117 項、拆包工具 142 項。
    - 每個測試類別的註解寫明來源（虛擬碼位址）與遊戲版本 1.0.5.102999；預期值全部由虛擬碼推導手算，沒有任何一項取自 PalCalc。
    - 位址都屬於 Windows 版專用伺服器 `PalServer-Win64-Shipping.exe`（SHA-256 `21a98a4c…394e284`，映像基底 0x140000000）。
  - **資料與工具的連帶修改**：
    - `passives.json` 新增 `internalIndex`（`DT_PassiveSkill_Main` 的列序，含不可顯示列）。Q15 的精確重現需要隨機池的順序。`schemaVersion` 不變。
    - `unpack-list.json` 新增 18 個反組譯函式，重跑 `unpack`：38 個函式全部成功。
    - `verify-breeding` 改用新的子代物種規則，`BreedingSolver` 及其測試已刪除。
    - 黃金基準釘在 PalCalc commit `4cfaac212b26aad5941423be6eee8050b79a9fa3`，SHA-256 `2d2fb8cb…0c548`。下載內容與既有快取都會驗證雜湊，不符就拒用。除此之外沒有下載任何東西。
  - **黃金基準實跑結果**：44,851 筆全部吻合，沒有差異，所以沒有「哪一方正確」需要判斷。
    - 已知的兩個特例雙方一致：奧滄鯨同種 → 磐甲龍，花冠葉泥泥同種 → 葉泥泥。
    - 依性別而不同的組合（CatMage × FoxMage）也一致。
    - 黃金基準只涵蓋一般配種的物種。頭目形態、突變、性別、潛力值與被動沒有對應的黃金基準，只靠虛擬碼推導驗證。
  - **新發現**（研究報告沒有、或與報告的證據等級不同）：
    1. **蔬菜蛋糕要有 2 個空格才產蛋**：空格數小於 `BreedCount` 時，這一輪不產蛋；配種進度停在滿格，等到有空位才產。報告只寫「一輪 2 顆」。
    2. **突變帕魯蛋的性別與一般蛋同一套規則**：讀子代（頭目）列的 `MaleProbability`。報告標為 D，目前證據等級 A。
    3. **頭目形態依部族比對**：所以花冠葉泥泥的頭目形態是 `BOSS_PlantSlime`。但花冠葉泥泥在一般配種與突變中都不會被選為子代（同繁殖力的葉泥泥列序在前），實際結果不受影響。
    4. **整顆蛋的亂數序列無法完整重現**：主動技能 `0x142D3B950`（D12 範圍外）與突變路徑上的 `0x142D11260` 夾在潛力值與被動之間，兩者消耗幾次 rand 未解讀。所以原型讓各子規則各自注入亂數，不重現整顆蛋的序列（標為「未證實」）。
    5. **其他未解讀的部分**：蛋糕的消耗 `0x142CA3DD0`、古代文明配種器未追。
  - **給工單 05 的待決事項**：
    - `data/palworld/` 沒有頭目列。頭目形態規則需要部族、IsBoss、IsTowerBoss、IsRaidBoss、BattleBGM 五個欄位，是否匯出由工單 05 決定。
    - `Extract/BreedingReachability.cs` 仍用自己的實作標記取得管道。突變可得物種 143 種，已由新規則獨立重算確認一致。
    - `unpack` 仍會印出 UE4SS 相關提示，屬於本工單範圍外的後續清理。

- **2026-12-14（Claude，規則總表，交付工單 05）**：遊戲版本一律是 1.0.5.102999（Windows 版專用伺服器）。等級沿用可行性報告 §8.4：
  - **A（虛擬碼）**：常數與無歧義的分支。
  - **B（虛擬碼）**：需推斷呼叫關係或資料結構。

  | 規則 | 模組（`tools/PalworldMechanics/src/PalworldMechanics/`） | 測試（`tests/PalworldMechanics.Tests/`） | 證據（函式、位址） | 等級 | 與 PalCalc 黃金基準 | 與現行研究報告 |
  | --- | --- | --- | --- | --- | --- | --- |
  | 子代物種：特殊組合 | `Species/ChildSpeciesRule.MatchUniqueCombo` | `Species/ChildSpeciesTests.cs`（UniqueComboTests） | FindChildCharacterID `0x142D1ACF0`；部族 `0x142E2AA10`、性別 `0x142E25F70` | A；「兩側任意的最後一列」後備為 B（實際走不到） | 一致 | 與 R3 一致（R3 為 PalCalc 轉述的 B/D，現為 A） |
  | 子代物種：繁殖力公式與決勝 | `Species/ChildSpeciesRule.StandardTarget`、`Nearest` | `Species/ChildSpeciesTests.cs`（StandardTarget、Nearest、SameSpecies） | `0x142D1ACF0`；FindNearestCombiRank `0x142D1BB40`；特殊組合子代判定 `0x142D15A30`；常數 −0.5 @`0x1460A7950` | A | 44,851／44,851 吻合 | 一致；「同種必得同種」確認不存在（奧滄鯨、花冠葉泥泥例外） |
  | 頭目形態 | `Species/BossFormRule` | `Species/BossFormTests.cs` | 一般蛋 `0x142D1E0F0`（BossPalRate +0x1D68）；突變 `0x142D1D620`；換形態 `0x142D1C6A0` | A | 不涵蓋 | 一致（R3 §頭目）；data/ 缺頭目列，需工單 05 決定 |
  | 配種牧場放入條件（奧滄鯨） | `Species/BreedFarmPlacement` | `Species/BreedFarmPlacementTests.cs` | IsAssignableFixedOnly `0x142A57590`（只轉呼叫虛擬函式表 +0x378）；`0x14272EF00`、`0x14272EFD0`、`0x14272F2A0` | **未證實**；保留專案排除清單 [KingWhale]（D19） | 不涵蓋（黃金基準含奧滄鯨配對） | 與 spec 所列未解問題相同，仍未解 |
  | 子代性別 | `Genders/ChildGenderRule` | `Gender/ChildGenderTests.cs` | `0x142D33950`；常數 100/32767 @`0x1461C48A8` | A | 不涵蓋 | 與性別報告一致；頭目列 `MaleProbability` 與一般列相同 |
  | 突變判定 | `Mutation/MutationRule.IsMutation` | `Mutation/MutationTests.cs`（MutationChanceTests） | `0x142CA77A0`；產蛋迴圈 `0x142F47940`（每顆蛋各擲一次，加成 ×0.01 @`0x146088794`） | A | 不涵蓋 | 一致（1% 實為 328/32768） |
  | 突變子代物種 | `Mutation/MutationRule.Target`、`SpeciesForTarget` | `Mutation/MutationTests.cs`（MutationTargetTests） | `0x142D1D620` → `0x142D1BB40`（不排除特殊組合子代）→ `0x142D1C6A0` | A | 不涵蓋 | 與 R3 範圍表一致；可得物種 143 種與工單 03 一致 |
  | 突變潛力值與階級 | `Mutation/MutationRule.RollTalents`、`InitialRank` | `Mutation/MutationTests.cs`（MutationTalentTests） | `0x142D1D620`（三次 90..100；寫入順序：攻擊、HP、防禦；階級 ← +0x1DF1） | A | 不涵蓋 | 一致；補上寫入順序 |
  | 突變帕魯蛋性別 | `Genders/ChildGenderRule`（同一般蛋） | `Gender/ChildGenderTests.cs` | `0x142D1D620` 尾段（讀子代列 +0xFC，與 `0x142D33950` 相同邏輯） | A | 不涵蓋 | 報告為 D／未解，現已解 |
  | 潛力值遺傳 | `Inheritance/TalentInheritanceRule` | `Inheritance/TalentInheritanceTests.cs` | `0x142D3B100`（以反組譯核對分支）；權重抽選 `0x142B3E540`；常數 101/32767 @`0x1471E43C4`、2/32767 @`0x146951C80`、3/32767 @`0x1471E43C0` | A | 不涵蓋 | 與 R5 一致（R5 為 B） |
  | 被動遺傳（一般、特製蛋糕） | `Inheritance/PassiveInheritanceRule.Inherit` | `Inheritance/PassiveInheritanceTests.cs`（PassiveInheritanceTests） | `0x142D39FF0`（+0x1D48、+0x1D58；蛋糕 +0x18） | A | 不涵蓋 | 一致；雙親重複被動去重（Q1）由 B 升為 A |
  | 突變帕魯蛋的被動 | `Inheritance/PassiveInheritanceRule.InheritMutation`、`PickMutation`、`PickRainbow` | `Inheritance/PassiveInheritanceTests.cs`（MutationPassiveTests、PassiveSinglePickTests） | `0x142D1D620`；`0x142FFA8E0`、`0x142FFA920` → `0x142FFA9B0` | A | 不涵蓋 | 與報告第 5、6 點一致（B → A） |
  | 隨機追加與跳過瑕疵（Q15） | `Inheritance/PassiveInheritanceRule.RandomAdd` | `Inheritance/PassiveInheritanceTests.cs`（PassiveRandomAddTests） | `0x142FFAB10`；池初始化 `0x142FFD7D0` | 演算法 A；池順序＝`DT_PassiveSkill_Main` 列序（TMap 插入順序）為 B | 不涵蓋 | 與報告 §3 一致；可依 `internalIndex` 與 `rand() % T` 精確重現（含 modulo 偏差），報告標為未驗證的 `rand() % T` 分布現在可直接計算 |
  | 蛋糕效果（5 種） | `Cakes/CakeRule`（各欄位由上列規則讀取） | `Cakes/CakeEffectTests.cs`，以及潛力值、被動、突變測試中的蛋糕案例 | `0x142F47940`（蛋數、突變加成）、`0x142D3B100`、`0x142D39FF0`、`0x142D1ACF0`（CombiRankBonus 夾在 0..10） | A；InheritAllActiveSkills 屬 D12 範圍外 | 不涵蓋 | 數值一致；新增「蔬菜蛋糕需 2 個空格」 |
  | 整顆蛋的亂數序列 | （不實作） | — | `0x142D1E0F0`、`0x142D1D620` 呼叫的 `0x142D3B950`、`0x142D11260` | **未證實** | 不涵蓋 | 報告未提及 |

