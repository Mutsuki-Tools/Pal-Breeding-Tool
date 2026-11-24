# 帕魯配種世界線（Pal-Breeding-Tool）

《幻獸帕魯（Palworld）》配種規劃桌面工具。新一代應用程式開發中，舊版 Python／Pygame 工具已封存於 [`old_app/`](old_app/README.md)。

## 目錄結構

| 路徑 | 內容 |
| --- | --- |
| `tools/PalworldExtractor/` | 官方 Dedicated Server 拆包與驗證 CLI（.NET 9），一律由此產出 `data/` 下的資料。操作說明見 [README](tools/PalworldExtractor/README.md)。 |
| `data/palworld/` | 拆包 CLI 產出的官方靜態資料庫（JSON、三語文字表、圖示），發行時整包複製到執行檔同層 `data/`。 |
| `app/` | 新一代桌面應用程式（Tauri v2 + React + TypeScript，尚未建立）。 |
| `old_app/` | 封存的舊版工具與其資源（保留原相對路徑，可直接執行）。 |
| `docs/` | ADR（`docs/adr/`）、研究報告（`docs/research/`）與代理工作規範（`docs/agents/`）。 |
| `.scratch/` | 規格書與工單（本地 Markdown 議題追蹤）。 |

領域術語見 [`GLOSSARY.md`](GLOSSARY.md)，協作規範見 [`AGENTS.md`](AGENTS.md)。
