---
status: accepted
---

# 綠色可攜式佈署結構：資料與存檔皆位於執行檔同層目錄

新一代「帕魯配種世界線」Windows 桌面應用程式採綠色可攜式佈署結構：建置與打包腳本將官方資料庫自 `data/palworld/` 複製至 `<exe 所在資料夾>/data/`，玩家存檔檔預設存放於 `<exe 所在資料夾>/save/`；舊版 Python 程式與關聯檔案則集中封存於倉庫的 `old_app/` 目錄。

## Considered Options

- **標準安裝目錄（`Program Files`）＋ 使用者隱藏目錄（`%APPDATA%`）＋ 資源內嵌執行檔**：符合傳統桌面安裝慣例，但玩家較難直接找到存檔檔複製給朋友，也無法透過替換外部 `data/` 目錄熱更新資料庫。
- **執行檔同層 `<exe>/data/` 與 `<exe>/save/` 綠色可攜結構（採用）**：與舊版 `app.exe` 的使用習慣一致，整包資料夾可直接搬移或攜帶，玩家能直覺打開 `save/` 複製存檔檔給他人，開發與建置流程也維持 `tools/PalworldExtractor → data/palworld → app 編譯複製至 <exe>/data` 的單向資料流。

## Consequences

- 建議使用者將發行資料夾解壓至具備一般寫入權限的目錄（例如桌面、遊戲工具資料夾等，避免放在受 UAC 唯讀保護的 `C:\Program Files\`），以確保 `<exe>/save/` 可直接寫入。
- Tauri 開發模式（`tauri dev`）需提供對應的開發路徑解析（例如直接指向倉庫根目錄的 `data/palworld/` 與 `.cache/dev-save/`），發行版（Release）則自動切換為相對於執行檔位置的 `./data/` 與 `./save/`。
