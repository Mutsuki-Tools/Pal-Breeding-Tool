Status: needs-triage
Type: task

# 03: 資料解讀指令

**What to build:** 擴增拆包工具，提供**一個 CLI 指令**，讀取 `.cache/` 的第一手檔案，解讀出 app 需要的全部帕魯與道具相關資料與縮圖，輸出到 `data/`：

- 格式限 CSV、JSON、PNG、JPG、WebP，可附 Markdown 說明檔描述每個檔案的欄位與來源；
- 範圍以藍圖 §4.5 資料契約與 §8.3 圖鑑篩選需求為準（主動技能不解讀，D12）；圖示涵蓋帕魯頭像、道具（含 9 種屬性蛋與突變帕魯蛋）、屬性、工作適應性與 §4.2 `ui` 鍵表；
- 每個產出都能追溯到第一手檔案的路徑；
- 產出前通過驗證閘門（必填欄位、主鍵唯一、跨表參照、三語覆蓋、與上一版相比筆數不驟降），全部通過才原子替換 `data/`。

完成後：舊 `data/palworld/` 搬進 `.archive/`；撰寫新的資料來源 ADR 取代 ADR-0001；`docs/research/palworld-data-sources.md` 歸檔；應用程式版權聲明的文字定稿（D21）。

**Blocked by:** 01, 02

## 驗收條件

- [ ] 單一指令從 `.cache/` 產出完整 `data/`，不讀取網路
- [ ] 產出與舊 `data/palworld/` 逐欄比對，差異逐條列在說明檔或工單留言中
- [ ] 圖示覆蓋率 100%，缺漏即驗證失敗
- [ ] 驗證閘門失敗時不覆蓋既有 `data/`
- [ ] 離線夾具測試涵蓋解讀規則與驗證閘門；在 macOS 上對實際 `.cache/` 跑過一次
- [ ] 新 ADR 已寫入 `docs/adr/`，ADR-0001 狀態改為被取代
- [ ] 舊資料已歸檔，`.archive/README.md` 已更新

## Comments
