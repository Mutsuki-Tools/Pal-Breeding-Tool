Status: wontfix
Type: task

# 07: Windows 移植確認

**What to build:** 工單 02–04 都在 macOS 上開發與驗收。全部完成後，由維護者在 Windows 電腦上從乾淨的 clone 實際執行一次，確認沒有平台問題：

1. 依 `docs/agents/macos-migration.md` 的反向步驟準備環境（.NET、JDK 25、Ghidra、`game-paths.local.json` 指向 Windows 上的遊戲資料夾）；
2. 執行拆包指令、解讀指令、原型測試；
3. 比對產出與 macOS 上的產出（`data/` 應完全相同；`.cache/` 的清單檔版本與數量應相同）。

發現的問題記在本工單留言，交由代理修正。

**Blocked by:** 03, 04

## 驗收條件

- [ ] 三個指令與全部測試在 Windows 上都能執行並通過
- [ ] `data/` 產出與 macOS 上完全相同，或差異已解釋並修正
- [ ] 平台問題都已修正，或記為已知限制

## Comments

- **2026-12-14（維護者決定）**：不做。Windows 上的實機確認只針對完成的 GUI app（藍圖 §12 的打包與實機驗收），資料線的拆包、解讀指令與原型測試在 macOS 上驗收即可，不另做 Windows 移植確認。程式仍遵守 `AGENTS.md`「開發平台」的跨平台寫法。
