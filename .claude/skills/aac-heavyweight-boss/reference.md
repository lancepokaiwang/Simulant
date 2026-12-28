# 參考：檔案、API、查資料、測試

行數與簽名會變，用之前先在程式裡確認。

## 資料來源與先後

本機資料在主資料夾的 `.local/analysis/heavyweight/`（不進版本庫；工作樹裡沒有，要到主資料夾讀）。

| 先後 | 來源 | 用來查 | 注意 |
|---|---|---|---|
| 1 | `guides/`、xivstrat | 打法、站位、機制規則、做錯的後果 | 使用者另外提供的攻略檔也放這裡，先看有沒有新檔 |
| 2 | `bmr/`（BossmodReborn） | 範圍形狀、尺寸、技能編號、地圖效果 | 原點與方向要用紀錄核對；它不一定處理每個機制 |
| 3 | `cactbot/`、`wtfdig/` | 時間軸、站位 | 時間只當參考，最後以紀錄為準 |
| 4 | `fflogs_data/`（主資料夾） | 實際時間、座標、傷害、狀態、死因 | 先看已經抓了哪些，不夠才抓新的 |
| 5 | 遊戲客戶端資料（Lumina） | 技能名稱、範圍預兆、場景物件的 LayoutId | 7.4 的資料在國際服客戶端，繁中服還沒有 |

各層的內容表、狂暴時間、隨機分支、引擎缺口、完成定義在主資料夾的 `docs/superpowers/specs/2026-12-27-aac-heavyweight-savage-design.md`（第 5～7 節；未提交）。
M9S 每個數值的出處在 `docs/開發說明/12-登天鬥祭場零式.md`。

**M10S～M12S 的 MMW 打法先看 `guides/FF14-M10S-M12S.md`**（使用者提供，由影片畫面與字幕整理，未核聽配音），對應的圖在 `guides/mmw_img/`。時間是影片位置，不是開怪秒數；俯視圖用標點換算座標（M10S 的標點離中心 13）。`guides/mmw_DS*` 只有騰訊文件的網頁外殼，不能用；xivstrat 的文字在 `guides_txt/`。
xivstrat 的戰術板連結（`plan.xivstrat.cn/#/plan/…`）把整張圖編在網址裡：base64url 解碼再 zlib 解壓就是 JSON，有每一步的座標。原點是場地中心，M10S 是 10 單位等於 1 公尺。頁面沒寫明這些圖就是 MMW 打法。

不繞過拒絕自動讀取的網站（Bilibili API、灰機 wiki、game8、飛書、Icy Veins 等），改用別的來源或請使用者提供。

### FF Logs

在**主資料夾**執行：憑證與 `fflogs_data/` 只有那裡有，工作樹沒有。

```
.\tools\fflogs\fetch.ps1 -Report 戰報代碼              # 列出場次
.\tools\fflogs\fetch.ps1 -Report 戰報代碼 -Fight 編號   # 抓一場，輸出到 fflogs_data\
```

- 憑證只由指令稿讀取，不要印出來。戰報代碼與玩家名字不寫進要提交的檔案。
- encounterID：M9S 101、M10S 102、M11S 103、M12S 前半 104、後半 105。
- `.local/analysis/heavyweight/scripts/slow_kills.py <encounterID>` 列出擊殺時間最長的場次。同資料夾其餘的 `m9s_*.py` 是查 M9S 用的一次性指令稿，可以改來用。
- 抓下來的資料沒有玩家名單，職業用專屬技能推（`scripts/m10lib.py` 有現成的讀取模組）。
- 開怪時間取第一個 `combatantinfo`。座標換算成遊戲座標後先拿已知位置（場地中心、首領開場位置）核對。
- 判定的時間用 `calculateddamage`（M9S 的紀錄裡和施放者的 `cast` 同一刻）；`damage` 是扣血的時間，M9S 中位數晚約 0.5 秒，長的超過 1 秒，不能拿來當判定時間。
- 查後果：找真的有人失誤的場次，看被打到之後多了什麼狀態、有沒有死、其他人受到什麼。

## 檔案配置（以 M9S 為例）

| 檔案 | 內容 | 能連進測試 |
|---|---|---|
| `HeavyweightShared/HeavyweightPreset.cs` | 開場、串接、重播跳轉、走位、判定、懲罰、淡出 | 否 |
| `HeavyweightShared/HeavyweightPreset.Combat.cs` | 依輸出扣血、首領傷害 | 否 |
| `HeavyweightShared/CombatPlan.cs` | 血量曲線、隊伍輸出、傷害資料格式 | 是 |
| `HeavyweightShared/SafeSpotFinder.cs` | 找安全點 | 是 |
| `M9S/Data/M9SSchedule.cs` | 全部時間（開怪後秒數）、段落起訖 | 是 |
| `M9S/Data/*Data.cs` | 每個機制的圖形、站位、隨機分支 | 是 |
| `M9S/Data/M9SCombatData.cs` | `gen_m9s_combat.py` 產生，**不要手改** | 是 |
| `M9S/Data/M9SCombat.cs` | 手動補充的對照 | 是 |
| `M9S/Scene.cs` | 首領、共用的實體 | 否 |
| `M9S/Presets/M9SPreset.cs` | 這一層的場地、規則、共用機制 | 否 |
| `M9S/Presets/M9SFrontHalf.cs` | 串接：前半、後半、整場 | 否 |

`M10S`、`M12S` 目錄目前只有技術試作（`PrototypeP0`），不是範本；但 `M10S/Presets/PrototypeP0.cs` 示範了兩個首領各自的仇恨、同時讀條、分開被攻擊與離場，做 M10S 時可以參考。

測試專案逐檔連結來源，只能用 `System`、`System.Numerics`；新的資料檔要加進 `Simulant.Tests/Simulant.Tests.csproj`。

## 常用 API

| 用途 | 用法 |
|---|---|
| 時間 | 資料檔寫開怪後秒數，段落裡用 `T(秒數)` 換算成段落內秒數（在 `M9SSectionPreset`，綁 `M9SSchedule`，新首領要自己寫一份） |
| 躲避 | `AddDodge(timeline, 名稱, 技能, 判定秒數, 讀條秒數, 位置)` 含讀條與判定；只要判定用 `Dodge` |
| 分散、分攤 | `Spread`、`Stack(…, 最少人數, …, 是否回報沒進的人)` |
| 後果 | `Punish(錯誤, 受害者, 懲罰, 結果)`、`Kill(槽位集合, 機制名稱)` |
| 移動實體 | `Teleport`；不要直接 `ActorSetPos` |
| 收走實體 | `FadeAway(實體, 收走的動作)`；`actor.FadeAndDespawn(延遲)` |
| 首領讀條 | `BossCast`（倒下後不會再讀） |
| 場地效果 | `Scene.PlayMapEffect(位置, 播放, 保存)`；〔BossMod〕寫 `0x00100020` 就是 `0x10, 0x20` |
| 要打的目標 | `FightAdd` 登記、`FightSkip` 這次沒出現、`AbandonFight` 被收走、`IsFighting` 還活著 |
| 選項 | `DamageOption()`、`IncomingOption()`；程式裡看 `DamageActive`、`IncomingActive`，不要看段落自己的欄位 |
| 串接 | `EmbedWithSavedOptions(父)` 後 `EmbedInto(timeline, 父, 偏移)` |

槽位：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4；偶數是 MT 組。
座標 x 往東、y 往南；面向 0 南、π/2 東、π 北。

`BossCast`、`RenewBat`、`BossDefeated` 的處理目前寫在 `M9SPreset`。第二個首領也需要時，搬到共用底層，不要複製。

**雙首領（M10S）**：共用底層目前只有一個 `Boss`、一條 `BossCurve`，首領傷害也只認這一個來源。`FightAdd` 可以登記第二個目標，但讀條要能指定首領、勝利條件、兩隻的血量規則都還沒有，要先補底層，補完確認 M9S 的測試與行為不變。

## 每隻首領要有的測試

- 所有隨機組合乘以八個人：判定時不在任何範圍內，範圍邊緣留餘裕。
- 相鄰兩次指令之間走得到（留 1 秒給判定延遲）。
- 站位只打到該打到的人（分散不重疊、塔與籠子的人數正確）。
- 和紀錄核對：技能編號、左右、位置、順序。
- 從任何一段開始，場地與層數和整場打到那裡時相同。
- 扣血：示範隊伍在紀錄的時間附近打倒首領；練習者不打則時間到還沒倒。
- 每一句臺詞只播一次。

跑法（一組測試用 `--filter` 分批，一次最多 2 組，低優先權）：

```
nice -n 19 dotnet build Simulant/Simulant.csproj -c Release
nice -n 19 dotnet test Simulant.Tests/Simulant.Tests.csproj -c Release --filter "FullyQualifiedName~M9S"
```

交付前要跑全部測試，不只這一層的。

## 首領傷害與輸出資料

```
python -I -X utf8 tools/fflogs/gen_m9s_combat.py <fflogs_data 資料夾> <基準場次> <其他場次>...
```

- 第一個場次決定血量曲線與職業，選擊殺時間長、沒有人陣亡太久的一場；其他場次補足傷害樣本。
- 新首領要改指令稿裡的首領名稱、技能與持續時間。首領名稱、小怪、階段轉換都要重看，不能只換數字。

## 部署與讀日誌

- ACT 只載入**主資料夾**的 `Simulant/bin/Release/Simulant.dll`。在工作樹建置後要複製過去，複製前確認使用者沒有在跑模擬，複製後比對雜湊值。
- 日誌在主資料夾的 `Simulant/bin/Release/SimulantLogs/`。先搜 `[ERROR]`、`【模擬已終止】`、`[WARN ]`，再用時間軸的節點名稱對照時間。
- 判斷失誤時看三件事：走位指令的時間、實際到位的時間、判定的時間。電腦卡頓造成的延遲和程式錯誤分開記。
