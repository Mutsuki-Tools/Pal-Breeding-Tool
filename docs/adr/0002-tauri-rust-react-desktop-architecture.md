---
status: accepted
---

# 桌面端應用程式採用 Tauri v2（Rust）＋ React + TypeScript 架構

新一代「帕魯配種世界線」本地桌面應用程式採用 **Tauri v2（Rust 後端）＋ React + TypeScript 前端**，先以 Windows 為首要目標平台，並保留日後跨 macOS 的擴充能力。

## Considered Options

- **Electron + React + TypeScript**：本機已有 Node.js 環境可立即開發，但打包安裝體積達 120–180 MB，且重度多代遺傳機率搜尋受限於 JavaScript 單執行緒／Worker 效能天花板。
- **.NET 9（Photino / WebView2）＋ React + TypeScript**：可複用既有 C# `BreedingSolver`，但打包與桌面整合生態較小眾。
- **Tauri v2（Rust）＋ React + TypeScript（採用）**：兼顧現代 Web UI 生態（高密度 500 格框選拖拉帕魯終端、類地圖縮放 DAG 族譜畫布）與原生輕量安裝包（約 15 MB）；將多代配種與遺傳最佳化求解器及本機獨立存檔存取置於 Rust 層，可獲得原生等級運算速度並零阻塞介面。

## Consequences

- 開發環境需先於 Windows 安裝 Rust 工具鏈（`rustup`）與 Microsoft C++ Build Tools（開發前將提供逐步安裝引導）。
- 資料拆包工具仍維持既有的 `.NET 9` 專案（`tools/PalworldExtractor`），兩者透過 `data/palworld/*.json` 靜態契約完全解耦。
