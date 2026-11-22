# Domain Docs

定義工程技能在探索程式碼庫時，應如何讀取與遵循本專案的領域文件。

## 探索程式碼前，請先閱讀

- 專案根目錄的 **`GLOSSARY.md`**，或
- 若根目錄存在 **`GLOSSARY-MAP.md`**，則依其索引閱讀與當前主題相關的各情境 `GLOSSARY.md`。
- **`docs/adr/`**：閱讀與即將異動範圍相關的架構決策紀錄（ADR）。若是多情境專案，也一併檢查 `src/<context>/docs/adr/`。

若上述檔案尚未存在，**請安靜地繼續作業**。不要回報缺檔，也不要主動要求預先建立。`/domain-modeling` 技能（透過 `/grill-with-docs` 與 `/improve-codebase-architecture` 觸發）會在術語或決策實際定案時自動建立並維護它們。

## 檔案結構

單一情境專案（Single-context repo，本專案採用此結構）：

```
/
├── GLOSSARY.md
├── docs/adr/
│   ├── 0001-example-decision.md
│   └── 0002-another-decision.md
└── src/
```

多情境專案（Multi-context repo，根目錄存在 `GLOSSARY-MAP.md`）：

```
/
├── GLOSSARY-MAP.md
├── docs/adr/                          ← 系統層級決策
└── src/
    ├── ordering/
    │   ├── GLOSSARY.md
    │   └── docs/adr/                  ← 情境專屬決策
    └── billing/
        ├── GLOSSARY.md
        └── docs/adr/
```

## 使用詞彙表定義的術語

當你的輸出提及領域概念（如工單標題、重構提案、假設、測試名稱）時，請統一使用 `GLOSSARY.md` 中定義的詞彙，不要自行替換成詞彙表所避免的同義詞。

若需要的概念尚未收錄於詞彙表中，請評估是否為不必要的自造詞，或記錄下來交由 `/domain-modeling` 補齊。

## 標示與 ADR 的衝突

若你的提案與既有 ADR 衝突，請明確指出而非默默覆蓋：

> _與 ADR-0007（範例決策）衝突，但建議重新評估，因為……_
