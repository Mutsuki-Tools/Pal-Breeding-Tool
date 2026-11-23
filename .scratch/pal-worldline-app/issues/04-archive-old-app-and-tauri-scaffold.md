# 04: 封存舊版、建立 Tauri v2 專案骨架、綠色可攜安全資產協定與 i18n 底座

**What to build:** **（環境前置條件：動工前維護者須依 Windows 安裝指南完成 Visual Studio C++ Build Tools、WebView2 與 Rust `rustup` 安裝。）**

建立新一代「帕魯配種世界線」應用程式的穩固工程底座（可與 Ticket 03 平行進行）：
1. **封存舊版與版控規則補齊**：
   - 使用 `git mv` 將根目錄舊版 Python 程式與關聯資源封存至 `old_app/`（保留 Git LFS 指標與歷史，不影響既有資料拆包工具），並同步更新根目錄 `README.md` 避免圖片連結斷裂。
   - 補齊 `.gitignore`（排除 Rust 編譯產物與開發存檔）與 `.gitattributes`（Rust／設定檔與純文字 SVG 維持純文字 LF）。
2. **Tauri v2 + React + TypeScript 專案骨架與測試管線**：
   - 設定桌面主視窗最小尺寸下限為 **`minWidth: 1280, minHeight: 720`**（預設開啟尺寸 ≥ `1366×820`），且**保持 `resizable: true` 允許自由拖拉視窗邊緣調整任意長寬比例，並支援標準 Windows 右上角最小化、最大化（全螢幕）與還原、關閉控制**（預留視窗關閉請求攔截掛鉤供 Ticket 05 執行單頁 `ActivePageGuard` 與刷盤）。
   - 導入 Ticket 02 定案之設計系統 CSS Token 與零寫死字串的 i18n 基礎架構（首版完整繁體中文結構＋自動化缺鍵檢查，預留多語切換）。
   - 同步建立可運作的 Rust 與前端自動化測試基礎設施。
3. **綠色可攜雙模式路徑解析、安全外部資產協定與精簡啟動資料接縫（ADR-0004）**：
   - 實作開發／發行雙模式路徑解析（開發模式指向倉庫內官方資料與受版控排除之開發存檔目錄，發行模式對應執行檔同層 `data/` 與 `save/`，並支援環境變數覆寫供整合測試）。
   - 實作自訂 Rust URI Scheme（如 `paldata://`）串流外部資料目錄之圖檔與唯讀官方 JSON：**強制實作 Path Traversal 防護**（正規化路徑並鎖定於資料目錄內，嚴禁存取同層存檔檔），並**相容 Windows WebView2 協定 URL 格式（`http://<scheme>.localhost/...`）與對應 CSP**。
   - **明確前後端官方資料載入邊界**：前端靜態查閱資料（物種總表、圖鑑、篩選索引、本地化、圖示）一律透過本票自訂外部資產協定（`paldata://`）直接載入，避免無謂的 Rust→TS 雙重序列化 `Middle Man` IPC；Rust 端僅於本票校驗 `manifest.json` 並建立資料缺損錯誤降級畫面（後續僅於 Ticket 09 按需反序列化配種／求解規則子集）。
   - 冒煙視窗實測顯示官方資料庫 `buildId` 與 `gameVersion`，並經自訂外部資產協定實際渲染至少 1 張外部帕魯 WebP 與 1 張 Ticket 01a 新增之道具／屬性圖示驗證零破圖。

**Blocked by:** 01a: 零登入網路圖示管線擴充（授權白名單分離＋統一資產接縫＋4 類圖示）, 01b: 拆包公式常數、佔位符解析、坐騎修補與精簡離線黃金基準, 02: UI 視覺風格定案（遊戲內帕魯終端科幻藍黑深色風）【含人類審核拍板閘門】

**Status:** ready-for-agent

- [ ] 舊版檔案以 `git mv` 完整封存至 `old_app/`、更新根目錄 `README.md` 避免破圖，並補齊 `.gitignore` 與 `.gitattributes`
- [ ] 建立可正常編譯啟動之 Tauri v2 + React + TypeScript 骨架，導入定案設計 Token、零寫死 i18n 框架（附缺鍵檢查）與 Rust／前端雙測試管線
- [ ] 完成雙模式路徑解析（含環境變數覆寫）、具 Path Traversal 防護且相容 Windows WebView2 協定之外部資產串流，以及資料缺損錯誤降級畫面
- [ ] 本機 Windows 開發視窗實測通過：顯示官方版本資訊、外部帕魯與道具／屬性圖示零破圖，且全部自動化測試通過
