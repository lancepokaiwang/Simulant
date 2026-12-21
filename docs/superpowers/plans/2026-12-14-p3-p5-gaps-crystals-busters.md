# 絕 光暗未來殲滅戰 P3～P5 首領空檔、光水晶依輸出扣血、死刑標記與收尾 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** P3～P5 首領只在紀錄的空檔被拉動、出招時間對齊 9 場紀錄；光水晶在依輸出扣血時照實際輸出倒下；P1～P3 的死刑有頭上標記；P2 兩項使用者決定與上一輪的次要問題一次處理。

**Architecture:** 時間與空檔放在可單元測試的純資料檔（`Data/P2Schedule.cs`、`Data/P3Schedule.cs`、`Data/P4Schedule.cs`、`Data/HeadMarkerData.cs`、`Data/LightCrystalData.cs`），預設只負責演出；光水晶的資料由 `tools/fflogs/gen_fru_damage.py` 產生；出招時間對照工具 `align.py` 移進 `tools/fflogs/` 並擴充到 P3～P5。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit（`Simulant.Tests` 以連結原始檔的方式編譯，不引用遊戲）、Python 3（產生資料與對照，只在本機跑）。

**Spec:** `docs/superpowers/specs/2026-12-14-p3-p5-gaps-crystals-busters-design.md`（先讀；「為什麼」都在那裡）。上一輪的設計 `docs/superpowers/specs/2026-12-14-enmity-carryover-boss-movement-design.md` 說明了 `FollowTank`／`TurnToTank`、空檔表、仇恨接續的既有做法。

## Global Constraints

- 建置：`dotnet build Simulant\Simulant.csproj -c Release`；測試：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`。每個任務結束時外掛 0 錯誤、0 警告、測試全過（測試專案原本就有 `NecronEx/Data/RingData.cs` 的 3 個 CS0649 警告，不用管）。
- C# 7.3（不能用 `switch` 運算式、`using var`、可為 null 的參考型別等新語法）。
- 介面、日誌、註解、文件一律臺灣繁體中文。
- 新增或修改原作者程式碼處註解標「繁中服分支」並寫原因。原作者的 U7a 預設是 `P13罪壤断`、`P21钻石星尘`、`P22镜中奇遇`、`P23光之失控`；本計畫只在任務 1 改 `P22镜中奇遇`（使用者同意），以及任務 9 改 `P13罪壤断` 裡上一輪「繁中服分支」加的南邊排隊程式碼；原作者寫的其他部分不改。改原作者的 `Simulation/` 執行程式時，其他副本的行為必須和現在相同。
- 數值來源標〔FF Logs〕〔自訂〕〔推論〕；推論的數值在註解、使用說明都要標明。
- 本計畫不新增任何隨機抽籤；不能改變既有段落亂數的抽籤次數與順序。
- 示範模式：練習者的位子由替身站位、不會攻擊；「練習者本人」的判斷寫成 `!IsDemo && ReferenceEquals(actor, Scene.Party[Self])` 或 `IsDemo` 分支。
- 推送的內容不能有本機絕對路徑、其他玩家的名字或編號、FF Logs 報告代碼與憑證。`fflogs_data/`、`.local/`、`act_logs/` 不進版本庫；`fflogs_api/` 只能讀欄位名稱。
- 外掛產生的檔案與資料夾名稱只用英數字。
- 每個任務一個提交（修正回合可再加提交），訊息用繁體中文，結尾加 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。只 `git add` 該任務改到的檔案。不推送。
- 不發布：不改 `TcBuild.cs`、`docs/更新紀錄.md`、`tc-main`。
- 文件要同步：改到哪個功能就更新 `docs/使用說明/`、`docs/開發說明/` 對應的頁面。

## Review Focus

1. **重新產生的 `FruDamageData.cs`**：只能新增光水晶的資料，既有首領（P1、P2、IceVeil、P3、P4Usurper、P4Oracle、P5）的每個數字、`ActionDamage`、`JobAverage`、`SlotAverage` 都要和現在相同；光水晶的命中也不能混進全部首領合計的 `ActionDamage`。→ 任務 3 Step 5 的比對。
2. **沒勾「依輸出扣血」**：光水晶照原本的紀錄時間倒下、血量照原本播放，永久冰晶照原本。→ 任務 4 的實作要求；遊戲內檢查清單。
3. **示範模式的光水晶**：練習者的位子不會攻擊，那個位子的份要自動扣，否則光水晶永遠打不掉。→ 任務 3 的 `Attackers` 測試、任務 4。
4. **P3 空檔在啟示裡面**（152.23 秒起，啟示從 109.46 開始、期間 `HoldBoss`）：空檔節點必須在 P3-2 自己最後一次改首領跟隨模式之後生效，空檔結束要回到只轉向。→ 任務 6 的實作要求。
5. **死刑標記失敗或對象不存在**（讀條對象為 null、已陣亡、Lockon 表查不到、特效建立失敗）：只記 `[WARN]` 或略過，不中斷模擬。→ 任務 2。

---

## 檔案結構

| 檔案 | 責任 | 任務 |
|---|---|---|
| `Simulant/Content/U7a/Data/P2Schedule.cs`（新） | P2 完整的新時間（光之失控、絕對零度前的普攻與跳躍、四劍斬後的普攻、拿回仇恨） | 1 |
| `Simulant/Content/U7a/Presets/P2Full.cs`、`P22镜中奇遇.cs` | 用 P2Schedule；串接時不重複普攻 | 1 |
| `Simulant/Content/U7a/Data/HeadMarkerData.cs`（新） | 頭上標記編號 | 2 |
| `Simulant/Content/U7a/Presets/U7aPreset.cs` | `ShowHeadMarker`、`MainTankSlot`、重播時不送提示、延後的仇恨還原 | 1、2、10 |
| `Simulant/Content/U7a/Presets/P10CyclonicBreak.cs`、`P15Explosion.cs`、`P20QuadrupleSlap.cs`、`P3Full.cs` | 死刑標記 | 2 |
| `tools/fflogs/gen_fru_damage.py`、`Simulant/Content/U7a/Data/FruDamageData.cs`、`FruDamageShare.cs` | 光水晶資料 | 3 |
| `Simulant/Content/U7a/Data/LightCrystalData.cs`（新） | 光水晶的攻擊目標規則與血量計算（純邏輯） | 3 |
| `Simulant/Content/U7a/Presets/P24AbsoluteZero.cs` | 光水晶依輸出扣血、永久冰晶時間位移 | 4 |
| `tools/fflogs/align_fru.py`（由 `.local/analysis/fru_fflogs/align.py` 移入） | 出招時間對照，P1～P5 | 5 |
| `Simulant/Content/U7a/Data/P3Schedule.cs`、`P4Schedule.cs`（新） | 空檔表 | 6、7 |
| `Simulant/Content/U7a/Presets/P3Full.cs`、`P31*.cs`、`P32*.cs`、`P4Full.cs`、`P41*.cs`、`P42*.cs`、`P5完整.cs`、`P51*.cs`～`P53*.cs` | 空檔、出招時間 | 6、7、8 |
| `Simulant/Simulation/SimPresetBase.cs`、`SimActorBehaviorController.Enmity.cs`、`P1Full.cs`、`P13罪壤断.cs`、`SouthQueueData.cs`、`P10CyclonicBreak.cs` | 次要問題 | 9 |
| `docs/…`、`TC-PORT-TODO.md` | 文件 | 各任務、11 |
| `Simulant.Tests/*.cs`、`Simulant.Tests.csproj` | 測試與連結 | 1、2、3、6、7、9、10 |

---

### Task 1: P2 兩項決定與 P2 時間表

**Files:**
- Create: `Simulant/Content/U7a/Data/P2Schedule.cs`
- Modify: `Simulant/Content/U7a/Presets/P2Full.cs`、`Simulant/Content/U7a/Presets/P22镜中奇遇.cs`、`Simulant/Content/U7a/Presets/U7aPreset.cs`
- Modify: `docs/開發說明/08-首領時間軸對照.md`
- Test: `Simulant.Tests/P2ScheduleTests.cs`；`Simulant.Tests.csproj` 加連結

**Interfaces:**
- Produces: `internal static class P2Schedule`（`Simulant.Content.U7a.Data`）：
  - `internal const double LightRampantAt = 127.82;`
  - `internal const double FirstAutoAfterSlap`、`internal static readonly double[] AutosBeforeAbsoluteZero`、`internal const double InPlaceJumpBeforeAbsoluteZero`、`internal const double TakeBackAfterDiamondDust` — 值照 `P2Full.cs` 現在的數字（12.2、{6.33, 3.30}、2.94、52.409），搬過來不改。
- Produces: `U7aPreset` 的 `protected const int MainTankSlot = 0;`

- [ ] **Step 1: 寫測試** `P2ScheduleTests`：`Light_rampant_starts_at_the_nine_log_median`（`Assert.Equal(127.82, P2Schedule.LightRampantAt, 3)`）；`Moved_offsets_keep_their_values`（四個搬移的值等於上列數字）；`Autos_before_absolute_zero_are_in_descending_order_and_before_the_jump`（每個普攻都大於跳躍的秒數）。
- [ ] **Step 2: 跑測試確認失敗**（`P2Schedule` 不存在，編譯錯誤）。
- [ ] **Step 3: 實作**：建 `P2Schedule.cs`（每個值的 `<summary>` 寫來源〔FF Logs〕與意義；`LightRampantAt` 註明「9 場中位數，2026-12-14 使用者決定由 127.92 改」）；`P2Full` 改用它，刪掉原本的常數，`AutosBeforeAbsoluteZero`／`JumpBeforeAbsoluteZero` 的新名稱照上面。`P2Full` 呼叫 `ProvokeBack(Scene.Shiva, 0, …)` 的 `0` 改成 `MainTankSlot`。
- [ ] **Step 4: 實作**：`P22镜中奇遇` 開場前的普攻（`ScheduleAtOrNow(-0.789, …)`，約 79 行）在 `Embedded` 時不放；單獨練習照舊。註解標「繁中服分支（2026-12-14，使用者決定）」，寫明紀錄只有一次（P2-1 最後一次 +89.33 與這次 +89.31 重複）。
- [ ] **Step 5: 跑測試與建置**，全過、0 警告。
- [ ] **Step 6: 文件**：`docs/開發說明/08-首領時間軸對照.md` 的「留給使用者決定的差異」兩項改成「已處理（2026-12-14 使用者決定）」並更新對照表該兩列；表中 P2-3 各列的差值照新的錨點重算（以文件裡現有的紀錄中位數減新的模擬時間）。
- [ ] **Step 7: 提交** `絕 光暗未來殲滅戰 P2：光之失控改用 9 場中位數、鏡中奇遇串接時不重複普攻`

---

### Task 2: 死刑頭上標記

**Files:**
- Create: `Simulant/Content/U7a/Data/HeadMarkerData.cs`
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`、`P10CyclonicBreak.cs`（約 203 行）、`P15Explosion.cs`（約 187 行）、`P20QuadrupleSlap.cs`（約 103 行）、`P3Full.cs`（`CastBlackHalo`，約 287 行）
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`、`docs/開發說明/03-撰寫預設.md`
- Test: `Simulant.Tests/HeadMarkerDataTests.cs`；csproj 加連結

**Interfaces:**
- Produces: `internal static class HeadMarkerData { internal const uint TankBuster = 218; internal const uint BlackHalo = 259; }`（註明〔FF Logs〕9 場一致：讀條開始的同一刻、標在讀條對象身上；218 用於連鎖爆印銘刻 0x9CE8 與四劍斬 0x9CFF，259 用於黑色光環 0x9D62）。
- Produces: `U7aPreset.ShowHeadMarker(SimActor target, uint lockonRow)`（`protected`）：target 為 null、不在場或 `Entity.HP == 0` 時略過；用 `GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Lockon>().GetRow(lockonRow).IconName.ToString()` 取特效名稱，空字串時記 `[WARN]` 略過；`VfxManager.ShowLockOn(target.Address, name)` 包在 try/catch，例外只記 `_host.LogWarning`。

- [ ] **Step 1: 寫測試** `HeadMarkerDataTests.Marker_ids_match_the_logs`：`Assert.Equal(218u, HeadMarkerData.TankBuster)`、`Assert.Equal(259u, HeadMarkerData.BlackHalo)`。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 實作** `HeadMarkerData.cs` 與 `ShowHeadMarker`。
- [ ] **Step 4: 實作呼叫點**：每個讀條開始的同一個節點、在 `Cast` 之後立刻 `ShowHeadMarker(讀條對象, …)`：P10 與 P15 的連鎖爆印銘刻（對象 `_tankbusterTarget`）、P20 四劍斬第一擊（對象 `_firstCastTarget`）、P3Full 黑色光環（對象 `HaloTarget()` 的結果）。四劍斬第二擊不加（紀錄只有一次）。串接與單獨練習都會經過這些節點；確認 P15、P20 被串接時也會執行（讀程式確認，不要只看名稱）。
- [ ] **Step 5: 跑測試與建置。**
- [ ] **Step 6: 文件**：使用說明 03 在 P1、P2、P3 的對應段落各加一句「讀條開始時死刑對象頭上會出現死刑標記（和實戰相同，依 FF Logs）」；開發說明 03 加 `ShowHeadMarker` 的用法一段。
- [ ] **Step 7: 提交** `絕 光暗未來殲滅戰：連鎖爆印銘刻、四劍斬、黑色光環讀條時顯示死刑標記`

---

### Task 3: 光水晶的傷害資料與計算（純邏輯）

**Files:**
- Modify: `tools/fflogs/gen_fru_damage.py`、`Simulant/Content/U7a/Data/FruDamageData.cs`（由產生器輸出）、`Simulant/Content/U7a/Data/FruDamageShare.cs`
- Create: `Simulant/Content/U7a/Data/LightCrystalData.cs`
- Test: `Simulant.Tests/LightCrystalDataTests.cs`；csproj 加連結

**Interfaces:**
- Produces（`FruDamageShare.cs`）：`internal sealed class FruCrystalDamage`，建構子 `(uint maxHp, double[] slotRate, double otherRate, double recordLastDeathAt, double logAbsoluteZeroAt, Dictionary<uint, Dictionary<uint, int>> actionDamage)`；屬性同名。`slotRate[slot]`：主要紀錄裡該小隊位置對光水晶的直接傷害總和 ÷（該位置第一下到最後一下的秒數）；`otherRate`：光水晶受到的非直接傷害（寵物、持續傷害等，＝四顆血量的總減少 − 八個位置直接傷害總和）÷ 光水晶被打的秒數 ÷ 4（每顆每秒）；`recordLastDeathAt`：主要紀錄裡最後一顆光水晶倒下的時間（P2 零點起算）；`logAbsoluteZeroAt`：主要紀錄的絕對零度開始讀條時間（P2 零點起算，用來把 P24 的時間換成紀錄的時間）。另有 `internal FruDamageTarget Lookup`（用 `actionDamage` 建的查表物件，`MaxHp` 等其他欄位可為 0／空陣列），給 `RegisterDamageTarget` 與 `FruDamageShare.DamageFor` 用。
- Produces（`FruDamageData.cs`）：`internal static readonly FruCrystalDamage LightCrystal`。
- Produces（`LightCrystalData.cs`，純邏輯）：
  - `internal static int TargetOf(int dir8, bool[] alive)`：照 `P24AbsoluteZero.AttackNextCrystal` 現在的規則（正點 `dir8/2`、斜點 `(dir8+7)%8/2`，從那顆起依序找第一顆還活著的；全倒回傳 −1）。
  - `internal sealed class LightCrystalHealth`：建構子 `(uint maxHp)`；`double[] Hp`；`bool[] Alive`；`void Hit(int index, double amount)`；`IReadOnlyList<int> Advance(double seconds, int[] targetOfSlot, double[] slotRate, double[] outputFactor, double otherRate)`：每個位置把 `slotRate × seconds × outputFactor` 打到它的目標（目標 −1 略過），其他來源 `otherRate × seconds` 打到每顆還活著的；回傳這次歸零的索引（由小到大），歸零的同時 `Alive` 設為 false。`Hit` 讓血量歸零時也設 `Alive=false`；`Advance` 回傳的清單要包含上次 `Hit` 之後才發現歸零但尚未回報的（不重複回報）。
  - `internal static double[] Attackers(…)` 不需要；練習者的位子是否自動扣，由呼叫端把該位置的 `outputFactor` 設 0（一般模式）或照常（示範模式）。

- [ ] **Step 1: 寫測試** `LightCrystalDataTests`：
  - `Cardinals_hit_their_own_crystal_and_intercardinals_the_clockwise_one`：`TargetOf(0, 全活)==0`、`TargetOf(2,…)==1`、`TargetOf(4,…)==2`、`TargetOf(6,…)==3`、`TargetOf(1,…)==0`、`TargetOf(3,…)==1`、`TargetOf(7,…)==3`。（照 `AttackNextCrystal` 的公式推得的值為準；若推出的值和這裡不同，以程式現有公式為準並在報告說明。）
  - `Dead_target_moves_to_the_next_alive_crystal`、`All_dead_returns_minus_one`。
  - `Advance_applies_rates_and_reports_each_death_once`：兩顆、`maxHp=100`、某位置 rate 60 打 0 號、`Advance(1)` 後 0 號剩 40；再 `Advance(1)` 回傳 `{0}`；再 `Advance(1)` 回傳空。
  - `Hit_to_zero_marks_dead_and_is_reported_by_the_next_advance`。
  - `Other_rate_hits_every_alive_crystal`。
  - `Generated_light_crystal_data_is_sane`：`FruDamageData.LightCrystal.MaxHp == 1628795`（〔FF Logs〕九場一致的值）；`SlotRate.Length == 8` 且皆 ≥ 0；`OtherRate ≥ 0`；`RecordLastDeathAt > LogAbsoluteZeroAt`。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 產生器**：`gen_fru_damage.py` 加光水晶（gameID 17827，四顆是同一個 actor 的不同 instance，用事件的 `targetInstance` 分開算各顆血量；P2 零點同既有的 `p2`）。各職業技能平均：9 場裡打光水晶的命中，樣本 ≥ 3 的才列，**不要**加進全部首領合計的 `acts`。輸出新增的 `FruCrystalDamage LightCrystal` 區塊；stderr 印出各位置 rate、otherRate、最後一顆倒下時間（不印玩家名稱）。
- [ ] **Step 4: 執行**：`python -I tools/fflogs/gen_fru_damage.py`，把 `fflogs_data/FruDamageData.cs` 複製到 `Simulant/Content/U7a/Data/FruDamageData.cs`。
- [ ] **Step 5: 比對**：`git diff --stat` 與 `git diff Simulant/Content/U7a/Data/FruDamageData.cs` 只能有新增的光水晶區塊（與檔頭說明的一行補充）；既有任何一行有變就是產生器或 `fflogs_data` 內容不同，停下來在報告說明，不要提交改動過的既有數值。
- [ ] **Step 6: 實作** `FruCrystalDamage`、`LightCrystalData.cs`，跑測試與建置。
- [ ] **Step 7: 提交** `絕 光暗未來殲滅戰：產生光水晶的傷害資料與血量計算`

---

### Task 4: 光水晶依輸出扣血（P2-4 絕對零度）

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P24AbsoluteZero.cs`
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（絕對零度段落）、`docs/開發說明/03-撰寫預設.md`

**Interfaces:**
- Consumes: 任務 3 的 `FruDamageData.LightCrystal`、`LightCrystalData.TargetOf`、`LightCrystalHealth`；既有 `RegisterDamageTarget`、`UnregisterDamageTarget`、`OutputFactor`、`Poll`、`BossHealth(owner, name, actor, data, offset, floor, onZero)`。

要求：
- 只在 `DamageActive` 時改變；否則保持現在的行為（`SimHealthTrack` 播放、`LightCrystalDiesAt` 節點倒下、永久冰晶照現在）。
- `DamageActive` 時：不排 `LightCrystalDiesAt` 的倒下節點、不播 `SimHealthTrack`。從 `LightCrystalHitsFrom` 起每 0.5 秒（`Poll`）呼叫 `Advance`；`targetOfSlot` 依各隊員的 `JpDir8` 用 `TargetOf` 求（`AttackNextCrystal` 也改用 `TargetOf`，行為不變）；`outputFactor` 用 `OutputFactor(slot)`，一般模式下練習者的位置設 0（他自己打）；回傳的倒下索引呼叫 `KillLightCrystal`。四顆都 `RegisterDamageTarget(_light[i], LightCrystal.Lookup, amount => health.Hit(i, amount))`，倒下時 `UnregisterDamageTarget`。光水晶頭上的血量顯示跟著 `Hp`（用現有顯示血量的方式，例如 `TakeDamage`／設定血量，實作者照 P24 或 `BossHealth.Show` 的做法）。
- 永久冰晶：`DamageActive` 時，`_iceVeilHealth` 改在最後一顆光水晶倒下時才建立並 `Start`，`offset = LightCrystal.RecordLastDeathAt − Now`（讓那一刻對到紀錄裡最後一顆倒下的時間）；在那之前練習者打永久冰晶不計。註解標〔推論〕（依據：四個光水晶倒下後永久冰晶才打得動）。蓋婭的碎冰擊仍照原本的時間打（`GaiaHitAt`），`_iceVeilHealth` 還沒建立時跳過（日誌記一行）。
- 日誌：每顆倒下時記「光水晶（北／東／南／西）在 x 秒倒下（紀錄那一場 y 秒）」；y 取現有的 `LightCrystalDiesAt` 對應值。
- 使用說明：依輸出扣血時光水晶照實際輸出倒下，越快打掉毒圈越少；永久冰晶的紀錄扣血從四顆倒下時開始（推論）。

- [ ] **Step 1: 實作**（這個任務的邏輯依賴遊戲，純邏輯已在任務 3 測過；不另寫測試）。
- [ ] **Step 2: 建置、跑全部測試。**
- [ ] **Step 3: 讀過一次 `DamageActive` 為 false 的路徑**，確認和修改前相同（在報告列出你比對過的節點）。
- [ ] **Step 4: 文件。**
- [ ] **Step 5: 提交** `絕 光暗未來殲滅戰 P2-4：依輸出扣血時光水晶照實際輸出倒下，永久冰晶從光水晶全倒後開始扣`

---

### Task 5: 出招時間對照工具移入版本庫並擴充到 P3～P5

**Files:**
- Create: `tools/fflogs/align_fru.py`（由 `.local/analysis/fru_fflogs/align.py` 複製後修改；`.local` 的原檔不動）
- Modify: `docs/開發說明/08-首領時間軸對照.md`（工具位置與用法）、`.local/analysis/README.md`（註明已移到 tools，本機檔案，不提交）

**Interfaces:**
- Produces: `python -I -X utf8 tools/fflogs/align_fru.py fflogs_data [p1|p2|p3|p4|p5] [--fights] [--compare] [--rel …]`。新階段的零點與首領：
  - P3（暗之巫女 17831）：地獄審判（40265 = 0x9D49）第一次開始讀條減 14.35。
  - P4（冰巫女 17833、暗之巫女 17835 都列）：賦形（40246 = 0x9D36）第一次開始讀條減 5.23。
  - P5（潘多拉 17839）：光塵之劍（40306 = 0x9D72）第一次開始讀條減 5.315。
  - 名稱表照 `Simulant/Content/U7a/Enums.cs` 與各預設的常數補上 P3～P5 的技能；查不到名稱的列印十六進位編號。
- `--compare` 用的 SIM 表：P3～P5 先留空（任務 6～8 各自填）。

- [ ] **Step 1: 複製並擴充**。檔案內不可有報告代碼、玩家名稱、本機路徑（檔頭說明保留「`--fights` 才印報告代號前 4 碼」）。
- [ ] **Step 2: 驗證**：`p1`、`p2` 的輸出和 `.local` 原檔相同（兩者輸出 diff 為空）；`p3`、`p4`、`p5` 都能跑完、每個階段 9 場都找到零點。
- [ ] **Step 3: 文件**：08 文件開頭的工具說明改指向 `tools/fflogs/align_fru.py`。
- [ ] **Step 4: 提交** `工具：首領出招時間對照移入 tools 並支援 P3～P5`

---

### Task 6: P3 首領空檔與出招時間

**Files:**
- Create: `Simulant/Content/U7a/Data/P3Schedule.cs`
- Modify: `Simulant/Content/U7a/Presets/P3Full.cs`，以及對照後需要修正的 `P31时间压缩绝.cs`、`P32启示.cs`
- Modify: `tools/fflogs/align_fru.py`（P3 的 SIM 表）、`docs/開發說明/08-首領時間軸對照.md`（P3 段）、`docs/開發說明/03-撰寫預設.md`（空檔段）、`docs/使用說明/03-絕 光暗未來殲滅戰.md`
- Test: `Simulant.Tests/P3ScheduleTests.cs`；csproj 加連結

**Interfaces:**
- Produces: `internal static class P3Schedule { internal static readonly (double Start, double End)[] MovableWindows = { (100.97, 102.56), (152.23, 153.95), (161.53, 162.68) }; }`（P3 完整的時間；`<summary>` 寫〔FF Logs〕9 場、各段場數 3／7／2、取有移動的各場最早開始與最晚結束、零點定義）。

- [ ] **Step 1: 寫測試** `P3ScheduleTests`：`Windows_match_the_logs`（三組值）；`Windows_are_ordered_and_do_not_overlap`。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 空檔**：P3Full 原本的三處 `FollowTank(Scene.Oracle)`（可選中時、第一次脈衝星震波、最後的脈衝星震波）改成 `TurnToTank`，再用 `P3Schedule.MovableWindows` 排「空檔開始 `FollowTank`、結束 `TurnToTank`」（照 `P1Full` 的寫法與同時刻節點順序的註解）。第二段落在啟示（P3-2 串接）裡：讀 `P32启示` 在 146～154 秒（P3 完整時間）之間有沒有改首領跟隨模式的節點，確保空檔開始在它們之後生效、`HoldBoss` 不會蓋掉空檔；必要時把空檔節點排在 P3-2 嵌入之後並說明。單獨練習的 P3-1、P3-2 若有 `FollowTank`，照同原則改成只在對應空檔（P3-2 的時間＝P3 完整時間 − 109.46）。
- [ ] **Step 4: 出招時間**：`align_fru.py p3 --compare` 填 SIM 表後對照 P3 完整（含串接的 P3-1、P3-2）首領的讀條、普攻、跳躍、瞬移；差超過 0.2 秒的修正（例如瞬移：模擬 21.49，紀錄約 21.9～22.1，以對照結果為準）；紀錄有而模擬沒有的普攻、跳躍補上（串接時與單獨練習時都要正確，參考任務 1 與上一輪 P2Full 補普攻的做法）。每一處修改在程式註解寫〔FF Logs〕9 場中位數與原值。
- [ ] **Step 5: 跑測試與建置。**
- [ ] **Step 6: 文件**：08 文件加 P3 段（對照表、改了什麼、沒改的理由）；開發說明 03 空檔段加 P3；使用說明 03 的 P3 段寫哪些時間首領拉得動。
- [ ] **Step 7: 提交** `絕 光暗未來殲滅戰 P3：首領只在紀錄的空檔可被拉動，出招時間對照 9 場紀錄`

---

### Task 7: P4 首領空檔與出招時間

**Files:**
- Create: `Simulant/Content/U7a/Data/P4Schedule.cs`
- Modify: `Simulant/Content/U7a/Presets/P4Full.cs`，以及對照後需要修正的 `P41光与暗的龙诗.cs`、`P42时间结晶.cs`
- Modify: `tools/fflogs/align_fru.py`（P4 的 SIM 表）、`docs/開發說明/08-…`、`03-…`、`docs/使用說明/03-絕 光暗未來殲滅戰.md`
- Test: `Simulant.Tests/P4ScheduleTests.cs`；csproj 加連結

**Interfaces:**
- Produces: `internal static class P4Schedule { internal static readonly (double Start, double End)[] ShivaMovableWindows = { (11.60, 14.59) }; }`（P4 完整的時間；〔FF Logs〕9 場中 3 場；暗之巫女沒有空檔：她的移動都是碎靈一擊與真夜舞蹈的跳躍）。

- [ ] **Step 1: 寫測試** `P4ScheduleTests.Shiva_window_matches_the_logs`。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 空檔**：P4Full 開場的 `FollowTank(Scene.Shiva)` 改成 `TurnToTank`，用 `ShivaMovableWindows` 排空檔節點；`BossesRepositionAt` 的 `HoldBoss` 照舊。P4-1、P4-2 單獨練習若有 `FollowTank`，照同原則檢查。
- [ ] **Step 4: 出招時間**：同任務 6 Step 4，對象 P4 完整（含 P4-1、P4-2）的冰巫女與暗之巫女；暗之巫女的碎靈一擊、真夜舞蹈跳躍時間也要對照。
- [ ] **Step 5～7:** 同任務 6（測試建置、文件、提交 `絕 光暗未來殲滅戰 P4：冰巫女只在紀錄的空檔可被拉動，出招時間對照 9 場紀錄`）。

---

### Task 8: P5 出招時間

**Files:**
- Modify: 對照後需要修正的 `P5完整.cs`、`P51光尘之剑.cs`、`P52复乐园.cs`、`P53星灵之剑.cs`
- Modify: `tools/fflogs/align_fru.py`（P5 的 SIM 表）、`docs/開發說明/08-…`（P5 段）

要求：P5 完整的三輪光塵之劍、兩輪復樂園、兩輪星靈之劍、潘多拉魔盒、失樂園的首領讀條與普攻，對照 9 場紀錄；差超過 0.2 秒的修正、漏放的補上。潘多拉 9 場都沒有移動，維持只轉向，在 08 文件註明。

- [ ] **Step 1: 對照**（填 SIM 表、`--compare`）。
- [ ] **Step 2: 修正**，每處註解〔FF Logs〕9 場中位數與原值。
- [ ] **Step 3: 跑測試與建置。**
- [ ] **Step 4: 文件。**
- [ ] **Step 5: 提交** `絕 光暗未來殲滅戰 P5：出招時間對照 9 場紀錄`

---

### Task 9: 上一輪的次要問題（程式）

**Files:**
- Modify: `Simulant/Simulation/SimPresetBase.cs`、`Simulant/Simulation/Runtime/SimActorBehaviorController.Enmity.cs`、`Simulant/Content/U7a/Presets/P1Full.cs`、`P13罪壤断.cs`、`P10CyclonicBreak.cs`、`Simulant/Content/U7a/Data/SouthQueueData.cs`，以及舊版勾選對應的所在檔案
- Test: `Simulant.Tests/SouthQueueDataTests.cs`、新的 `PowderMarkLegacyTests.cs`（或併入既有測試檔）

**Interfaces:**
- Produces: `SouthQueueData.SeedFor(int sessionSeed, string segmentKey, int occurrence)`（傳回 `SegmentSeeds.Derive(…, SegmentSeeds.SouthQueueStream)`；`SegmentRandom.cs` 若尚未連結到測試專案，連結它）。
- Produces: 舊版勾選對應的純函式（例如 `PowderMarkHandling FromLegacyTankSwap(bool tankSwap)`：true → `TankSwap`、false → `Solo`），放在不依賴遊戲的檔案（必要時把 `PowderMarkHandling` 列舉搬到純資料檔）。

逐項（設計文件「六、次要問題」1、2、3、6、7、8、11 的程式部分、12）：
1. `ApplyLegacyRecordedOptions` 與 `ApplyRecordedOptionValues` 共用一個「轉換、設定、記錄」的私有方法；行為與日誌文字不變。
2. 拿掉 `P10CyclonicBreak.cs` 開頭的 BOM。
3. 舊版勾選對應抽成純函式，三個舊屬性的 setter 改呼叫它；測試兩個值。
6. `SetEnmityPullFilter`：模式不是 `MoveAndFace` 時仍保存篩選但不排更新；模式與篩選都和目前相同時不重複 `QueueTick`。其他副本行為不變。
7. 刪除 `P1Full.ReturnToCenterAt`，呼叫處直接用 `P1Schedule.ReturnToCenterAt`。
8. P13 的每人迴圈用 `QueuePriority.Length`（或 `Scene.Party.Count`，取較符合語意者）；`SouthQueueData` 元組欄位 `Offset` 改名（例如 `Shift`），所有使用處一起改。
11. 刪除 `P1Full.cs` 沒有任何呼叫的 `TopEnmity()`（先 grep 確認）。
12. P13 改用 `SouthQueueData.SeedFor`；測試它等於 `SegmentSeeds.Derive(…, 2)`，且與 `ExerciseStream`、`OpeningStream` 的種子不同。

- [ ] **Step 1: 寫測試**（3、12）。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 逐項實作。**
- [ ] **Step 4: 跑測試與建置。**
- [ ] **Step 5: 提交** `整理：上一輪審查留下的次要問題`

---

### Task 10: 重播的兩個問題

**Files:**
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`（`SwapTanksDuringCast`、`ProvokeBack`、`RestoreReplayEnmity`），必要時 `Simulant/Content/U7a/Scene.cs`
- Modify: `docs/使用說明/07-重播.md`、`docs/開發說明/06-*.md`

要求：
- 重播中（`ReplayPlayback.Current != null`）`SwapTanksDuringCast` 與 `ProvokeBack` 的換 T 提示只寫日誌、不送遊戲內訊息。
- 段落重播開始時還沒在 `ReplayEnemies` 裡、或還不是作用中的首領，之後第一次成為戰鬥目標（`Scene.SetCombatTarget`／`SetTankTarget` 指定它）時，照 `RestoreReplayEnmity` 同樣的配對與換算補一次；每個首領最多還原一次；已在開場還原過的不再還原。把「哪些已還原」的判斷寫成可測的小類別（例如 `ReplayEnmityRestoreSet`，放 `SimReplay/`，連結到測試專案），測試「同一個首領只回報一次需要還原」。
- 文件：使用說明 07 的仇恨還原段補「首領在段落中途才出現（例如 P2 段落的冰巫女）也會還原」；開發說明 06 說明掛點。

- [ ] **Step 1: 寫測試**（還原集合）。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 實作。**
- [ ] **Step 4: 跑測試與建置。**
- [ ] **Step 5: 文件。**
- [ ] **Step 6: 提交** `重播：換 T 提示不送遊戲訊息、中途出現的首領也還原仇恨`

---

### Task 11: 待辦與文件收尾

**Files:**
- Modify: `TC-PORT-TODO.md`、`docs/開發說明/03-撰寫預設.md`、`docs/使用說明.md`／`docs/開發說明.md`（若有新頁面要加目錄連結）

要求：
- `TC-PORT-TODO.md`「2026-12-14：絕 光暗未來殲滅戰 P1、P2 仇恨接續與首領空檔」：標題的「未實測」改成「使用者已實測（2026-12-14，15 項都正確）」，各項 🟡 改 ✅；「待使用者決定」兩項改成已處理（指向任務 1）；「下一輪」改成本輪。
- 新增段落「2026-12-14：絕 光暗未來殲滅戰 P3～P5 首領空檔、光水晶、死刑標記（未實測）」：列出本輪每項（含次要問題一行帶過）與遊戲內檢查清單，至少包含：死刑標記四處；依輸出扣血時光水晶打得越快毒圈越少、不勾時照舊、示範模式光水晶會倒；永久冰晶在光水晶全倒後才扣；P3 三段空檔與其他時間只轉向；P4 冰巫女開場空檔；P3～P5 出招時間的修正項目（照任務 6～8 的報告）；光之失控提早 0.1 秒、鏡中奇遇串接時普攻只一次；重播 P2 段落時冰巫女的仇恨還原、重播時不再跳出換 T 提示。
- 開發說明 03 的仇恨對照表補「改動那一列」的一行摘要（上一輪審查的次要問題 11 的文件部分）。

- [ ] **Step 1: 更新文件。**
- [ ] **Step 2: 建置與測試**（確認沒有誤動程式）。
- [ ] **Step 3: 提交** `待辦與文件：P3～P5 空檔、光水晶、死刑標記一輪完成`

---

## 遊戲內檢查清單（交給使用者）

由任務 11 寫進 `TC-PORT-TODO.md`；這裡不另外執行。
