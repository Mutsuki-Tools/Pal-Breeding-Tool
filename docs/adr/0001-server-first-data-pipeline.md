---
status: superseded
superseded_by: 0005-first-hand-game-unpack-data-source
---

# 以官方 Dedicated Server 拆包作為唯一權威資料源（Server-First Data Pipeline）

> **已被 [ADR-0005](0005-first-hand-game-unpack-data-source.md) 取代（2026-12-14，工單 03）**：資料來源改為維護者持有的 Steam 版遊戲本體與 Windows 版專用伺服器第一手拆包；第三方圖示授權白名單已廢止（D21）。本文保留作為歷史紀錄。

本專案放棄依賴第三方社群 API 或手動維護靜態配種總表，改以 SteamCMD 匿名下載免費的 Palworld Linux Dedicated Server（App ID `2394010`），透過 `.NET` 與 `CUE4Parse` 直接拆包遊戲原始 DataTable，輸出分領域模組化的靜態 JSON 資料庫。

## Considered Options

- **直接呼叫或同步第三方社群 API（如 `palworld-paldex-api`、`palworld.wiki.gg` 文字數值）**：早期社群 API 多已停更；Wiki 文字數值缺乏繁體中文且更新仰賴人工編輯。
- **直接依賴單一開源資料集（如 `palsphere-data`、`palworld-save-pal`）**：存在非商業（NC）或 GPL-3.0 傳染性授權限制，且部分欄位（如 v1.0.5 食量調整）出現上游未同步落差。
- **官方 Dedicated Server 自主拆包 ＋ 零登入網路展示資產補齊（採用）**：不需購買遊戲或登入 Steam，遊戲一更新即可透過公開網路資源一鍵重建全部數值與展示圖示；遊戲數值與配種規則 100% 來自官方 Dedicated Server，僅針對 Server 精簡掉的純展示層圖示資產（如帕魯頭像、道具／介面圖示）採可插拔補齊模組，授權白名單涵蓋 `Official-Local-Client`、`MIT`、`Apache-2.0`、`BSD-*`、`ISC`、`CC0-1.0`、`Unlicense` 與 **`CC-BY-SA-4.0`（SPDX 識別碼，附完整署名標記，供 `palworld.wiki.gg` 公開圖檔來源使用）**，並持續嚴格排除非商業（NC）與 GPL 授權來源。

## Consequences

- 資料管線需要 `.NET` 執行環境與 SteamCMD（支援 Windows、macOS 與 Linux），每次更新伺服器端檔案需約 3–5 GB 本機快取空間（不納入 Git 版控），且完整資料重建不需任何帳號登入或本機遊戲客戶端。
- 使用 `CC-BY-SA-4.0` 來源之展示圖示資產時，須於 `manifest.json` 與應用程式關於／授權聲明處明確標註出處與授權條款。
