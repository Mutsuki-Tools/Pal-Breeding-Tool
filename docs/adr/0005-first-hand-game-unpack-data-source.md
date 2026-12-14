---
status: accepted
supersedes: 0001-server-first-data-pipeline
---

# 以維護者持有的 Steam 版遊戲本體與 Windows 版專用伺服器第一手拆包為唯一資料來源

`data/palworld/` 的全部數值、文字與圖示都由維護者自己持有的兩份 Steam 安裝拆包而來：遊戲數值、配種規則與三語文字表取自 **Windows 版專用伺服器**（`Pal-WindowsServer.pak`），圖示取自 **Steam 版遊戲本體**（`Pal-Windows.pak` 的貼圖）。拆包工具先把第一手檔案寫進不進版控的 `.cache/`（`unpack`），再只讀 `.cache/` 產出 `data/palworld/`（`interpret`）；產出過程不連網路，也不使用任何第三方資料集、API 或圖檔。取代 ADR-0001。

著作權立場（D21）：不再以 MIT、CC 等授權白名單挑選第三方圖示，因為那些圖示的著作權本來就屬於開發商 Pocketpair，第三方的授權條款涵蓋不到它們（研究 R4）。本專案改為自行從遊戲本體取得所需素材、隨發行包散布，並在應用程式的版權聲明中註明遊戲圖示、名稱與機制公式等著作權屬於 Pocketpair。遊戲檔案、拆包原始產出、虛擬碼與反組譯專案一律不進版控；研究報告只引用函式名稱、位址與常數，並以文字或公式重述邏輯。

## Considered Options

- **SteamCMD 匿名下載 Linux 版專用伺服器＋可插拔第三方圖示來源（ADR-0001，捨棄）**：不必持有遊戲，但伺服器 pak 沒有任何圖示像素，頭像只能取自 PalCalc、其他圖示預計取自 wiki.gg；這些圖示的授權前提不成立。Linux 版也無法對照 Windows 版執行檔做反組譯，與遊戲內實測的對象不一致。
- **只拆 Windows 版專用伺服器**：數值與文字足夠，但同樣沒有圖示。
- **只拆 Steam 版遊戲本體**：有圖示，但用戶端資料表是 unversioned properties，沒有 UE4SS 匯出的 usmap 就讀不出來；usmap 只能在 Windows 上啟用遊戲時匯出。
- **伺服器出數值與文字、遊戲本體出圖示（採用）**：伺服器 pak 是 tagged properties，不需 usmap 即可完整讀出；遊戲本體的貼圖以固定結構解析成 PNG，同樣不需 usmap。兩份 pak 的 `ProjectVersion` 必須一致才拆包，確保數值、圖示與反組譯對象是同一個遊戲版本。

## Consequences

- 重建資料需要維護者持有的 Steam 版遊戲本體與 Windows 版專用伺服器（路徑由 `game-paths.local.json` 設定），不再能在沒有遊戲的機器上一鍵重建。
- `manifest.json` 以 `firstHand` 記錄第一手版本（遊戲版本、兩個 pak 與兩個主執行檔的大小與 SHA-256、讀過的 `.cache/` 檔案總指紋），不再記錄 SteamCMD Build ID；`assets/sources.json` 記錄每張圖示取自哪張遊戲貼圖。
- 圖示覆蓋率是驗證閘門的一部分：帕魯、道具、屬性、工作適應性與介面五類任何一張缺圖，整次產出就不發布。遊戲本身缺圖時只能以明列的例外清單處理（目前只有花冠葉泥泥暫用葉泥泥頭像）。
- 應用程式必須顯示版權聲明；聲明文字草稿見下節，**待維護者審核**後才算定稿。

## 版權聲明草稿（待維護者審核）

> 以下文字尚未定稿，維護者審核後才可用於應用程式的「關於」頁面與狀態列授權聲明。

**繁體中文**

> 本工具為玩家自製的非官方輔助工具，與 Pocketpair, Inc. 無任何關聯，亦未獲其認可或贊助。
> 《幻獸帕魯》（Palworld）之遊戲圖示、帕魯與道具名稱、遊戲文字及機制公式等，著作權均屬 Pocketpair, Inc. 所有。本工具使用的遊戲資料與圖示，由維護者自其合法持有的 Steam 版遊戲本體與專用伺服器拆包取得，僅供玩家查詢配種與養成資訊使用。

**English**

> This is an unofficial fan-made tool. It is not affiliated with, endorsed or sponsored by Pocketpair, Inc.
> Palworld game icons, Pal and item names, in-game text and game mechanics are copyright © Pocketpair, Inc. The game data and icons used here were extracted by the maintainer from legally owned Steam copies of the game and its dedicated server, solely to help players look up breeding and training information.

**日本語**

> 本ツールはファンが制作した非公式の補助ツールであり、株式会社ポケットペアとは一切関係がなく、同社の承認・後援を受けたものではありません。
> 『パルワールド』のゲームアイコン、パルおよびアイテムの名称、ゲーム内テキスト、ゲームの仕組みに関する著作権は、株式会社ポケットペアに帰属します。本ツールで使用しているゲームデータとアイコンは、管理者が正規に所有する Steam 版ゲーム本体および専用サーバーから抽出したもので、プレイヤーが配合・育成情報を調べる目的にのみ使用しています。

審核時請確認：公司名稱的寫法（`Pocketpair, Inc.`／株式会社ポケットペア）、是否需要加註遊戲商標、聲明顯示的位置與語系切換方式。
