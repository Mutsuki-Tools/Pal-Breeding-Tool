@AGENTS.md

## Claude Code 專屬補充

- 專案規範以 `AGENTS.md` 為單一來源（上方已匯入），請勿在本檔重複撰寫；跨工具共用的規則一律改 `AGENTS.md`。
- 技能（skills）由 Claude Code 外掛 `mattpocock-skills` 提供，`.agents/skills/` 是給其他代理工具用的副本，Claude Code 不需讀取。
- 自動記憶存放於專案本地 `.claude/memory/`（由 `.claude/settings.local.json` 的 `autoMemoryDirectory` 指定），不寫入使用者家目錄。
