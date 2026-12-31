# Simulant 繁中版（fork）開發指南

給在這個資料夾工作的 Claude Code 讀的專案規則。個人偏好在 `CLAUDE.local.md`（不進版本庫）。

## 專案概要

- FFXIV 的 ACT 外掛 Simulant（副本模擬器），fork 自原作者 `MnFeN/Simulant`，目標是**繁中服（7.3x 客戶端）**。
- fork：`https://github.com/lancepokaiwang/Simulant`。授權 GPLv3。
- C# 7.3、.NET Framework 4.8；外掛在 `Simulant/`，單元測試在 `Simulant.Tests/`。
- 副本內容在 `Simulant/Content/<副本>/`：
  - `U7a`：絕 光暗未來殲滅戰，基底 `U7aPreset`；「P1～P5 全程」在 `Presets/FullRun.cs`。
  - `NecronEx`：極 永恆黑暗殲滅戰（繁中版新增，從使用者的 ACT 記錄檔重現），基底 `NecronPreset`。
  - `U5a`：絕 亞歷山大殲滅戰。原作者只做了「P4 神聖大審判」；繁中版依使用者的 ACT 記錄檔新增 P1～P4 完整與全程，基底 `TeaPreset`（分支 `tea-ultimate`，未實測）。
    **改絕 亞歷山大殲滅戰的機制前先讀 `docs/開發說明/11-絕 亞歷山大殲滅戰機制.md`**（各機制的規則與陣亡條件）。
  - `ArkveldEx`：極 護鎖刃龍狩獵戰（區域 1306，只能在國際服執行），用公開戰報與攻略影片重現，沿用登天鬥的底層，基底 `ArkveldPreset`（分支 `arkveld-ex`）。
  - 其他目錄是原作者的內容。
- 介面、日誌、遊戲內訊息全部用臺灣繁體中文。

## 建置與測試

```
dotnet build Simulant\Simulant.csproj -c Release
dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release
```

- 要求 0 錯誤、0 警告、測試全過才算完成。
- 建置結果在 `Simulant\bin\Release\`，ACT 從這裡載入外掛；改完後請使用者在 ACT 重新載入外掛再測。
- 外掛日誌：`Simulant\bin\Release\SimulantLogs\`，取最新的檔案。先找 `[ERROR]`、`【模擬已終止】`、`[WARN ]`。
  日誌裡的節點名稱與 `timeline.At(..., "名稱")` 對應，可以用來對照時間。
- `build-watch.ps1`、`build-request.txt`、`build-output.txt` 是以前從雲端遠端觸發建置用的，在本機直接執行 dotnet 時不需要。
- `.ps1` 檔要存成**帶 BOM 的 UTF-8**，否則 Windows PowerShell 會把中文讀成亂碼。

## 分支、提交與發布

- `dev`：日常開發。`tc-main`：發布用。`main`：原作者的原版，不放我們的修改（遠端 `upstream` 是原作者的 repo）。
- 發布：把 `Simulant/Core/TcBuild.cs` 的 `Revision` 加一（`Patch` 歸零；使用者要求小版本時只把 `Patch` 加一，編號是 tc.N.M）、更新文件，提交到 dev，再把 `tc-main` 快轉到 dev 並推送。
  **每次發布都要在 `docs/更新紀錄.md` 寫這一版新增或修改了什麼功能**（使用者要求）；發布流程拿它當 Release 的說明，沒寫會停止發布。
  `.github/workflows/release.yml` 會編譯、測試、打包並建立 GitHub Release（`Simulant-TC-<版本>.zip`）。標籤由流程建立，不要手動建。
- `queen-eternal-ex`：極 永恆女王殲滅戰（未完成，暫停中），詳情見 `TC-PORT-TODO.md`。
- 原作者的更新：逐一檢視上游的每個提交，目標是**盡量把原作者的新功能與改動合進來**（使用者決定 2026-12-13）。
  預設是合進來；不合或改寫的要在合併紀錄寫原因。小修正用 cherry-pick，新副本或大範圍重構用先翻譯再合併的腳本，
  做法見 `docs/開發說明/07-合併上游與發布.md`。
- 提交作者：`Lance Wang <lancepokaiwang@users.noreply.github.com>`（這個 repo 的 git config 已設定）。
- 可以自己推送到 fork。不要 force push；有風險的 git 操作（刪分支、重寫歷史、大量刪檔）先備份並先問使用者。
- **推送的內容裡不能有**：本機的絕對路徑、其他玩家的名字或編號、FF Logs 的 API 憑證。
- 不進版本庫的資料夾（`.gitignore`）：
  - `act_logs/`：使用者的 ACT 記錄檔，含其他玩家的名字。
  - `fflogs_api/`：FF Logs API 憑證。**只能讀欄位名稱，不要讀出或印出值。**
  - `fflogs_data/`：抓回來的 FF Logs 戰報。
  - `.local/`：本機分析指令稿與筆記（見下方）。

## 文件要同步更新

每次改功能都要一起更新：

- `docs/使用說明.md` 與 `docs/使用說明/`：給使用者，越詳細越好。改到哪個主題就改哪一頁，新增頁面時目錄頁也要加連結。
- `docs/開發說明.md` 與 `docs/開發說明/`：給開發者，同上。
- `TC-PORT-TODO.md`：待辦、狀態、已知問題、未實測的項目。

## 程式慣例

- 繁中版新增或修改原作者程式碼的地方，註解標「繁中服分支」並寫明原因。改原作者的程式要非常小心。
- 資料來源寫在註解裡，用這些標記：〔記錄檔〕（使用者的 ACT 記錄檔）、〔FF Logs〕、〔BossMod〕、〔攻略〕、〔推論〕、〔自訂〕。
  推論出來的數值在程式註解、使用說明與回報裡都要標明是推論。
- 座標：x 往東、y 往南；面向 0 是南、π/2 是東。場地中心通常是 (100, 100)。
- 預設（preset）用時間軸 `timeline.At(秒數, 動作, "節點名稱")` 排機制；嵌入與串接用 `Embed`／`EmbedInto`／`EmbedPhase`。
- 新功能要能在「示範模式」（替身示範自己的位子）下正常運作。

## 重現副本的規則（使用者規定，每個副本都要遵守）

1. 狂暴或 DPS 檢查時間到：全員陣亡，判定全滅。
2. 身上還有易傷時又被機制打到：死亡。第一次被打到給易傷加傷害降低（PunishHit）。
3. 傷害遠超過血量的機制（例如非坦克吃到坦克死刑）：直接死亡。
4. 被打到的人都要判定；示範模式下替身也算。
5. 例外要有證據，並寫在程式註解裡。
6. 依輸出扣血的模式下，傷害降低與破滅刻印各讓輸出降低 90%。
7. 從開怪開始的預設（整場、階段完整、全程）都要有「開場倒數」選項。
8. 首領的臺詞與語音一律播放，不做成開關。
9. 標點：繁中服的標準八方是 A 北、B 東、C 南、D 西、1 東北、2 東南、3 西南、4 西北，但不一定每個副本都這樣，要依該副本的記錄檔確認。

## 資料來源

- 使用者的 ACT 記錄檔：`act_logs/tc/<副本>/Network_*.log`。依記錄檔重現時，以記錄檔為準（攻略和記錄不同時照記錄）。
  - `necron_ex`：極 永恆黑暗殲滅戰（已完成）。
  - `queen_eternal_ex`：極 永恆女王殲滅戰（分支 `queen-eternal-ex`）。
  - `valigarmanda_ex`：極 艷翼蛇鳥殲滅戰（還沒做）。
  - `絕 亞歷山大殲滅戰`：絕 亞歷山大殲滅戰（2026-12-15，7 次開怪，第 6 次打到 P4 時間切；分支 `tea-ultimate`）。
- FF Logs：`fflogs_data/<報告>_<場次>_info.json`、`_events.json`（UTF-8 帶 BOM），用 `tools/fflogs/fetch.ps1` 抓。
  絕 光暗未來殲滅戰 encounterID 1079、極 永恆女王殲滅戰 1078。可以查技能時間、首領血量、可否選中（`targetabilityupdate`）。
- 絕 光暗未來殲滅戰：
  - 日野攻略：https://nishi-ffxiv.notion.site/3225013ee28f80e4a3e9fec4e22d98de
  - 原始攻略來源（Lodestone）：https://jp.finalfantasyxiv.com/lodestone/character/34120564/blog/5500375/
  - 臺詞與觸發時機：灰機 wiki https://ff14.huijiwiki.com/wiki/%E5%85%89%E6%9A%97%E6%9C%AA%E6%9D%A5%E7%BB%9D%E5%A2%83%E6%88%98
  - 減傷時間軸：https://mit.xivtc.com/
  - 繁中打法：日野＋跡部王國改；MT 組＝MT/H1/D1/D3，ST 組＝ST/H2/D2/D4。
  - 使用者的 ACT 記錄檔在 `act_logs/tc/絕伊甸/`（2026-12-23 確認有三份實戰紀錄），優先用它；缺的部分用 FF Logs、遊戲資料、公開攻略，盡量還原，錯了也可以。**不要再跟他要更多記錄檔。**
- 極 永恆黑暗殲滅戰：https://xivstrat.cn/07/necron（和使用者實際打法有些不同，有疑問就問）。
- BossMod 的模組可以當作機制幾何的參考。

## 本機分析工具

`.local/analysis/`（不進版本庫）有解析 ACT 記錄檔與 FF Logs 的 Python 指令稿和筆記，說明見該資料夾的 `README.md`。
