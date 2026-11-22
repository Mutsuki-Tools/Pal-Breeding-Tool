# 01: 跨平台 SteamCMD 引導與 Dedicated Server 探測（Probe）

**What to build:** 建立跨 Windows、macOS 與 Linux 的 `.NET 9` CLI 工具與自動化測試專案骨架，實作「一鍵自動引導該作業系統對應的 SteamCMD（macOS Apple Silicon 缺少 Rosetta 2 時顯示清楚指引）→ 匿名下載／更新免費的 Palworld Linux Dedicated Server（Steam App ID `2394010`）至受 `.gitignore` 排除的快取目錄 → 查詢目前 Steam Build ID → 以 `CUE4Parse` 掛載封裝檔並輸出完整實測探測報告」。探測報告必須能直接回答三件關鍵事實：伺服器實際涵蓋哪些資料表與欄位名稱、怪物參數表中各類條目（圖鑑帕魯、聯動／特殊變體、人類 NPC、塔主 `GYM_*`、野外頭目 `BOSS_*`）的旗標分布與差異（供敲定「可放入帕魯箱物種」的精準邊界），以及伺服器端是否具備 `zh-Hant` / `en` / `ja` 三語本地化資源與帕魯頭像貼圖。

**Blocked by:** None (can start immediately)

**Status:** ready-for-agent

- [ ] 在 Windows 與 macOS（及 Linux）皆能透過同一指令建置並執行 CLI 的探測命令與 Steam Build ID 查詢，且不依賴 OS 專屬 shell 腳本
- [ ] SteamCMD 自動依當前作業系統下載對應版本至受版控排除的本地快取，不需登入 Steam 帳號即可匿名下載／更新 Palworld Linux Dedicated Server（`2394010`）
- [ ] 探測命令支援選填外部 `.usmap` 映射檔參數，並能在無 `.usmap` 情況下驗證現行 Dedicated Server 的關鍵資料表是否可直接反序列化
- [ ] 輸出結構化探測報告（含文字摘要與機器可讀報表），清楚盤點：目標資料表的存在狀態／筆數／欄位清單、怪物參數表內各類物種（一般、亞種、特殊／聯動、NPC、`GYM_`、`BOSS_`）的統計與樣本差異、三語本地化資源盤點結果，以及頭像貼圖存在狀況
- [ ] 針對離線探測與 SteamCMD 引導的邊界邏輯建立自動化測試，並以真實下載的 Dedicated Server 跑通一次實機探測，記錄與前期研究報告的核對結果
