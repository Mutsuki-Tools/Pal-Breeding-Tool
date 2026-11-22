# Issue tracker: Local Markdown

本專案的議題（issues）與規格（specs）皆以 Markdown 檔案存放於 `.scratch/` 目錄下。

## 慣例（Conventions）

- 每個功能獨立一個目錄：`.scratch/<feature-slug>/`
- 規格書路徑為 `.scratch/<feature-slug>/spec.md`
- 實作工單採一題一檔，存放於 `.scratch/<feature-slug>/issues/<NN>-<slug>.md`，編號自 `01` 起算，切勿將多張工單合併於單一檔案
- Triage 狀態記錄在各工單檔案頂端的 `Status:` 欄位（角色名稱見 `triage-labels.md`）
- 留言與討論紀錄附加於檔案底部的 `## Comments` 標題下

## 當技能指示「發布到 issue tracker（publish to the issue tracker）」

在 `.scratch/<feature-slug>/` 下建立新檔案（若目錄不存在則一併建立）。

## 當技能指示「取得相關工單（fetch the relevant ticket）」

讀取指定路徑的檔案。使用者通常會直接提供檔案路徑或工單編號。

## Wayfinding 操作（Wayfinding operations）

供 `/wayfinder` 使用。**地圖（map）**為單一檔案，每張**子工單（child ticket）**各自為獨立檔案。

- **Map**：`.scratch/<effort>/map.md`（包含 Notes / Decisions-so-far / Fog 內容）。
- **Child ticket**：`.scratch/<effort>/issues/NN-<slug>.md`，編號自 `01` 起算，內文撰寫待解決的問題。頂端以 `Type:` 標註類型（`research`/`prototype`/`grilling`/`task`），並以 `Status:` 標註狀態（`claimed`/`resolved`）。
- **Blocking**：於頂端使用 `Blocked by: NN, NN`。當列出的所有檔案狀態皆為 `resolved` 時，該工單即解除阻塞。
- **Frontier**：掃描 `.scratch/<effort>/issues/` 中開啟中、未受阻塞且未被認領的檔案；編號最前者優先。
- **Claim**：開始執行前，先將 `Status:` 設為 `claimed` 並存檔。
- **Resolve**：將結論附加於 `## Answer` 標題下、將 `Status:` 設為 `resolved`，接著在 `map.md` 的 Decisions-so-far 區塊附加摘要與連結。
