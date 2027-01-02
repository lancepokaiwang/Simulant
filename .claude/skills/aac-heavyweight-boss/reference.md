# 參考：檔案、API、查資料、測試

行數與簽名會變，用之前先在程式裡確認。範例取自登天鬥；開新副本要換掉的地方見 [new-duty.md](new-duty.md)。

目錄：[資料來源](#資料來源與先後)｜[FF Logs](#ff-logs)｜[檔案配置](#檔案配置以-m9s-為例)｜[常用 API](#常用-api)｜[測試](#每隻首領要有的測試)｜[離線整場檢查](#離線整場檢查)｜[首領傷害與輸出資料](#首領傷害與輸出資料)｜[部署與讀日誌](#部署與讀日誌)

## 資料來源與先後

使用者的 ACT 記錄檔（主資料夾 `act_logs/tc/`）有該副本時，以記錄檔為準。
登天鬥的本機資料在主資料夾的 `.local/analysis/heavyweight/`（不進版本庫；工作樹裡沒有，要到主資料夾讀）。

| 先後 | 來源 | 用來查 | 注意 |
|---|---|---|---|
| 1 | `guides/`、xivstrat | 打法、站位、機制規則、做錯的後果 | 使用者另外提供的攻略檔也放這裡，先看有沒有新檔 |
| 2 | `bmr/`（BossmodReborn） | 範圍形狀、尺寸、技能編號、地圖效果 | 原點與方向要用紀錄核對；它不一定處理每個機制 |
| 3 | `cactbot/`、`wtfdig/` | 時間軸、站位 | 時間只當參考，最後以紀錄為準 |
| 4 | `fflogs_data/`（主資料夾） | 實際時間、座標、傷害、狀態、死因 | 先看已經抓了哪些，不夠才抓新的 |
| 5 | 遊戲客戶端資料（Lumina） | 技能名稱、範圍預兆、場景物件的 LayoutId | 7.4 的資料在國際服客戶端，繁中服還沒有 |

各層的內容表、狂暴時間、隨機分支、引擎缺口、完成定義在主資料夾的 `docs/superpowers/specs/2026-12-27-aac-heavyweight-savage-design.md`（第 5～7 節；未提交）。
M9S 每個數值的出處在 `docs/開發說明/12-阿卡狄亞零式登天鬥技場.md`。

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

### 使用者的 ACT 記錄檔

`act_logs/tc/<副本>/Network_*.log`。解析指令稿在主資料夾 `.local/analysis/`，先讀那裡的 `README.md`：

- `necron_ex/survey.py`、`pulls.py`：接記錄檔路徑，先看有哪些區域、開打幾次、每次多久。
- `necron_ex/`、`queen_eternal_ex/`：讀條、技能、位置、傷害的解析。複製一份到新副本的資料夾再改，寫死的檔名與開打時間要換掉。
- 記錄檔不記場地物件的版面編號，要用 Lumina 從客戶端的場景檔找。
- 內容有其他玩家的名字，輸出不要提交。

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

`M10S`～`M12S` 用同樣的分法。隨機結果多了一個檔案：`M10SBranches`、`M11SBranches`、`DoorBranches`（門神）、`LordBranches`（本體），`Roll(Random)` 一次抽完，由最上層提供。兩隻首領的上下場與仇恨看 `M10S/Presets/M10SPreset.Bosses.cs`；分身、偽人、兩個世界與可搶的線看 `M12S/Presets/LordPreset.cs`。

測試專案逐檔連結來源，只能用 `System`、`System.Numerics`；新的資料檔要加進 `Simulant.Tests/Simulant.Tests.csproj`。

## 常用 API

| 用途 | 用法 |
|---|---|
| 時間 | 資料檔寫開怪後秒數，段落裡用 `T(秒數)` 換算成段落內秒數（在 `M9SSectionPreset`，綁 `M9SSchedule`，新首領要自己寫一份） |
| 躲避 | `AddDodge(timeline, 名稱, 技能, 判定秒數, 讀條秒數, 位置)` 含讀條與判定；只要判定用 `Dodge` |
| 分散、分攤 | `Spread`、`Stack(…, 最少人數, …, 是否回報沒進的人)` |
| 演出加判定 | `Burst`（圓）、`BurstOn`（以某人為中心）、`Beam`、`Fan`，都傳回被打到的槽位，處罰由呼叫端用 `PunishStruck` 決定；有讀條的多個範圍用 `AddAreas`，腳下圈用 `AddPuddles` |
| 對人的範圍 | `Protean`（每人一道，波及別人才罰）、`RequireShare`（人數不足陣亡）、`ByDistance`（由近到遠）、`SharedBuster`（雙坦分攤或開無敵） |
| 全體攻擊 | `AddRaidwide`；機制沒做好的全體傷害用 `PunishAll` |
| 繞路 | `MoveAround`（繞開危險圈）、`MoveVia`；擊退飛行途中用 `MarkAirborne` 暫停摔落判定 |
| 地上的火 | `AddFire`、`ClearFires`、`WatchFires` |
| 可以搶的線 | `來源.TetherTo(隊員, 編號).AllowPickup(TetherEnd.Target)`，鎖定時 `DisablePickup()`；隊友用 `FollowForMechanic` 走過去，見 `LordPreset.OpenLines` |
| 每 0.1 秒檢查 | `Poll(間隔, 傳回是否繼續, 名稱)` |
| 後果 | `Punish(錯誤, 受害者, 懲罰, 結果)`、`Kill(槽位集合, 機制名稱)` |
| 移動實體 | `Teleport`；不要直接 `ActorSetPos` |
| 給減益 | `Afflict(槽位, 狀態, 秒數)`（易傷、耐性降低，會真的加重傷害）、`Bind(槽位, 秒數, 幾秒後才鎖)`（真的定住）；招式打到就附加的寫進 `*Combat.Afflictions` |
| 維持姿勢、面向 | `HoldPose`、`PosesAfter`；`FaceTank`、`FaceMember` |
| 隨機分支的選項 | `Branch`、`SoloBranch`；套用用 `Fix`、`FixMine`、`FixOwn`、`Trade`、`Prefer` |
| 收場 | `Victory`、`Conclude`、`ClearLeftovers`、`MarkOff` |
| 收走實體 | `FadeAway(實體, 收走的動作)`；`actor.FadeAndDespawn(延遲)` |
| 首領讀條 | `BossCast`（倒下後不會再讀）。底層沒有，各層自己寫一份，照 `M9SPreset` 或 `M10SPreset` |
| 場地效果 | `Scene.PlayMapEffect(位置, 播放, 保存)`；〔BossMod〕寫 `0x00100020` 就是 `0x10, 0x20` |
| 要打的目標 | `FightAdd` 登記、`FightSkip` 這次沒出現、`AbandonFight` 被收走、`IsFighting` 還活著 |
| 選項 | `DamageOption()`、`IncomingOption()`；程式裡看 `DamageActive`、`IncomingActive`，不要看段落自己的欄位 |
| 串接 | `EmbedWithSavedOptions(父)` 後 `EmbedInto(timeline, 父, 偏移)` |

槽位：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4；偶數是 MT 組。
座標 x 往東、y 往南；面向 0 南、π/2 東、π 北。

**雙首領（M10S）**：每隻首領各有一條血量曲線與仇恨，`EnmityOrder(boss)`、`AutoAttack(action, boss)`、`PlaceBoss(位置, 面向, boss)` 可以指定是哪一隻。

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

## 離線整場檢查

不用開遊戲，十分鐘的戰鬥約 10～20 秒跑完。完整說明在 `docs/開發說明/12-阿卡狄亞零式登天鬥技場.md` 的「離線整場檢查」。

```
dotnet build Simulant.Offline -c Release
Simulant.Offline.exe <sqpack> <預設類別> <種子起點> <場數> [選項=值…] [段落.選項=值…] [-replay]
Simulant.Offline.exe <sqpack> -branches      # 列出每個隨機分支的選項與值
```

| 環境變數 | 用途 |
|---|---|
| `KILLAT=秒數` | 那一刻打倒首領，日誌 `[殘留]` 要歸零 |
| `NUDGE=秒數:槽位:靠近誰:x,y` | 把人推到錯的位置，看後果 |
| `AFFLICT=秒數:槽位:狀態:持續秒數` | 給減益，看之後被打到有沒有真的加重 |
| `LOCKAT=秒數,…` | 叫全員走 3 公尺，看誰被定住 |
| `FAILAT`、`PAUSEAT`、`PAUSEHIT`、`STOPAT`、`FAILFADE` | 出錯、暫停、停止時，借用的畫面有沒有還 |
| `SELFJOB=職業編號` | 換練習者的職業 |
| `LAG=秒數` | 隊友改用這麼久以前的位置判定，找出剛好走到、在遊戲裡會中招的路線；交付前用 0.3 全部跑一次 |

- 日誌在 `offline-logs/<類別>-<種子>.log`。標籤：`[走位]`、`[判定]`、`[節點]`、`[畫面]`、`[首領]`、`[隨機]`、`[殘留]`、`[定身]`。
- 建置輸出資料夾與 `offline-logs` 是共用的：掃描還在跑時不要重新建置；同時跑好幾批就各複製一份資料夾，種子錯開。
- 大量掃描拆成好幾批平行、低優先權跑。寫好的批次腳本在主資料夾 `.local/analysis/heavyweight/ingame/`，先看該資料夾的 `README.md`。
- 新檢查要做對照：把原始碼複製到暫存資料夾、拿掉修正、建置，用同一組種子跑，確認抓得到。

## 首領傷害與輸出資料

M10S 以後用 `tools/fflogs/gen_heavyweight_combat.py <類別名前綴> <fflogs_data 資料夾> <基準場次> <其他場次>...`；不吃首領身上減益的招式由 `CombatData.IgnoreBossDebuffs` 列出。新首領要先把名稱加進指令稿開頭的 `CONFIG`。產生器只吃 FF Logs 的檔案；只有 ACT 記錄檔時，先列出需要的場次給使用者看再抓。下面是 M9S 的：

```
python -I -X utf8 tools/fflogs/gen_m9s_combat.py <fflogs_data 資料夾> <基準場次> <其他場次>...
```

- 第一個場次決定血量曲線與職業，選擊殺時間長、沒有人陣亡太久的一場；其他場次補足傷害樣本。
- 新首領要改指令稿裡的首領名稱、技能與持續時間。首領名稱、小怪、階段轉換都要重看，不能只換數字。

## 首領出招後的停頓與防擊退

```
python -I -X utf8 tools/fflogs/gen_boss_locks.py <fflogs_data 資料夾> <場次>...
```

- 一次給完所有場次，輸出貼進 `BossLocks`。新首領的普攻編號要加進指令稿的 `AUTO`。量不到的用 2.1 秒並標〔推論〕。
- 擊退時有人開防擊退：`AddWave(..., braced: 哪些槽位, settle: 沒開的人被推完走到哪裡)`，判定前 2.5 秒開，開的人不移動。

## 部署與讀日誌

- ACT 只載入**主資料夾**的 `Simulant/bin/Release/Simulant.dll`。在工作樹建置後要複製過去，複製前確認使用者沒有在跑模擬，複製後比對雜湊值。
- 日誌在主資料夾的 `Simulant/bin/Release/SimulantLogs/`。先搜 `[ERROR]`、`【模擬已終止】`、`[WARN ]`，再用時間軸的節點名稱對照時間。
- 部署後核對 ACT 畫面上的 build 時間，才確定跑的是新版。
- 判斷失誤時看三件事：走位指令的時間、實際到位的時間、判定的時間。電腦卡頓造成的延遲和程式錯誤分開記。
