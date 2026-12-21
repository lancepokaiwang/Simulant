# 模擬重播 第二～四階段：重播、段落進入點、浮動視窗 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal：** 選一個重播檔，在遊戲裡從頭或從某個段落重跑那一場：八個位子照紀錄移動，練習者旁觀，練習者當時的技能由替身照樣施放，敵人血量照紀錄；機制重新判定並報告差異；用置頂的浮動視窗控制段落、播放、暫停、停止。

**Architecture：**
- 純邏輯放在不依賴遊戲的檔案（`Simulant/SimReplay/Replay*.cs`），由單元測試涵蓋：時間對齊、軌跡插值、敵人對應、某一時刻的狀態、段落清單、判定比對、練習者事件、清單摘要與開始前檢查。
- 遊戲端由 `ReplayPlayback`（靜態入口 `ReplayPlayback.Current`，和 `ReplayCapture` 同樣的模式）與 `ReplayDriver`（排程節點，每 0.1 秒一次）實作。各處掛勾一行 `ReplayPlayback.Current?.X(...)`。
- 練習者那一格一律由替身（網路角色）站位，機制邏輯照紀錄的模式（`DemoMode` 照紀錄）；本人旁觀（沿用示範模式的旁觀狀態與擋技能）。
- 八個位子設 `SimActor.ReplayDriven`，所有其他移動來源在少數幾個入口擋掉；驅動直接送 `Entity.ActorMove`／`ActorSetPos`。

**Tech Stack：** C# 7.3、.NET Framework 4.8、WinForms、xUnit 2.9。

**Spec：** `docs/superpowers/specs/2026-12-13-sim-replay-design.md`（第 3～6 節，加上第 1 節延後的「段落結束」）。第一階段計畫：`docs/superpowers/plans/2026-12-13-sim-replay-stage1-recording.md`。

## Global Constraints

- C# 7.3、.NET Framework 4.8；不新增套件。
- 完成條件：`dotnet build Simulant\Simulant.csproj -c Release` 0 錯誤 0 警告；`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` 全過。
- 介面、日誌、遊戲內訊息一律臺灣繁體中文；資料夾與檔名只用英數字。
- 修改原作者程式的地方，註解標「繁中服分支」並寫原因。
- 重播不能改動使用者存下的預設選項、共用選項或任何設定（反目標）。
- 重播本身不記錄重播檔。
- 重播結果和紀錄不同時一定要告知（`[重播差異]`）。
- 一般模式與示範模式的紀錄都要能重播；單人預設不支援。
- 重播檔格式維持版本 1：既有的行只在尾端加欄位，新的資訊用新種類。
- 提交訊息結尾加 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。
- 使用者決定（2026-12-13）：P5-1～P5-3 拆成段落；全部做完留在 `sim-replay` 分支，實測後才合併。

## Review Focus

1. **一般模式錄的場次（主要用途，使用者是 MT）：** 重播時 `IsSimulated(Self)` 必須是 false、`IsDemo` false，機制走「練習者在那一格」的分支；替身站位、本人不受判定。
2. **時間對齊：** 實體生成時間不同造成零點順延，重播的軌跡、技能、血量要跟著平移；同一段落的零點被設定好幾次（極 永恆黑暗殲滅戰清完小怪後平移）也要對上。
3. **移動來源沒擋乾淨：** 擊退、機制走位、閒晃、`ReturnPoint`、`Slide`、開場擺位，任一個沒擋住，替身或隊員就會被拉走。
4. **暫停：** 暫停期間沒有任何節點執行、時鐘不前進；恢復後狀態與讀條的剩餘時間對上。
5. **從段落開始：** 選的段落在紀錄裡是第 2、3 次出現時（P5-1 第 2 輪），段落亂數要用那一次的種子，不是第 0 次。

---

### Task 1：重播檔補記的資料與記錄端的次要修正

**Files：**
- Modify: `Simulant/SimReplay/SimReplayLines.cs`、`SimReplayReader.cs`、`SimReplayRecord.cs`、`SimReplayFormat.cs`、`SimReplayRecorder.cs`、`SimReplayWriter.cs`
- Modify: `Simulant/Simulation/SimPresetBase.cs`、`Simulation/Runtime/SimSession.cs`、`SimEntityManager.Actions.cs`、`SimEntityManager.LimitBreak.cs`
- Test: `Simulant.Tests/SimReplayFormatTests.cs`、`SimReplayWriterTests.cs`

**Interfaces（Produces）：**
- `S` 行尾端加「父段落鍵、父段落第幾次」（根段落空白）；`SegmentEntry.ParentKey`、`ParentOccurrence`（沒有時 null／-1）。`SimReplayLines.Segment(key, occ, seed, parentKey = null, parentOcc = -1)`。
- `ST` 行尾端再加「來源管理器」`p`（練習者技能那一邊的管理器）或 `e`（副本）；`StatusEvent.FromPlayerActions`（舊格式 false）。
- `AC` 行尾端加同樣的 `p`／`e`；`ActionEvent.FromPlayerActions`。
- `LB` 行尾端加「目標 ref、地面座標 `x,y,z`（沒有時空白）」；`LimitBreakEvent.Target`、`Ground`（`Vector3?`）。
- 新種類 `K`：段落鍵、第幾次、名稱、值（段落讀了全域設定或其他預設存下的值時記，重播時照紀錄取回）。`SimReplayLines.Setting(...)`、`SimReplayRecord.Settings`（`SettingEntry`）。
- `H` 新增 `deathOnFailure`（1／0）。
- `SimPresetBase.ReplayableSetting(string name, string liveValue) : string`：記錄時寫 `K` 並傳回 liveValue；重播時傳回紀錄的值（沒有就 liveValue）。
- `SegmentStreams.Parent`（`SegmentStreams`，可為 null）；`SegmentRandomSource.Issue(owner, key, parent = null)`。

- [ ] **Step 1：失敗的測試**：`Segment_parent_round_trips`、`Status_origin_round_trips`、`Action_origin_round_trips`、`LimitBreak_target_round_trips`、`Settings_round_trip`、`Old_lines_without_new_fields_still_read`（S／ST／AC／LB 少了新欄位時讀成預設值）；`SegmentRandomTests.Issued_streams_remember_their_parent`。
- [ ] **Step 2：** 跑測試，確認因缺少成員而編譯失敗。
- [ ] **Step 3：實作格式與記錄端**
  - `UseSegmentRandom(source, parent)`：`AdoptRuntimeCore` 傳入 parent；`S` 行寫父段落。
  - `ApplyStatus` 的掛勾傳 `this == PluginHost.Instance?.PlayerActions.Entities`；`ResolveActionResults` 的 `AC` 掛勾同樣傳來源管理器。
  - `QueueLimitBreak` 的掛勾傳目標與 `request?.GroundPosition`。
  - `SimSession` 寫 `H deathOnFailure`。
  - 次要修正（第一階段審查延後的）：
    - M2：`Option`、`PlayerAction` 的參數改在記錄器的 `Guard` 裡計算（傳物件進去）。
    - M5：建立記錄器後立刻 `Bind(_run)`；開發說明註明一般模式 `me` 等於 `p<Self>`。
    - M6：`Start` 失敗時以 `error` 加例外訊息結束。
    - M9：佇列上限改 50000；記錄器在 `_writer.Failed` 時停止組字串。
    - M10：從排程執行緒（`FinishTimeline`、`HandleFailure`）結束時不等寫完（`Finish(lines, 0)`），`StopCore` 維持最多 3 秒。
    - M11：`StartRecording` 建立寫入器或記錄器失敗時關閉已開的檔案。
    - M13：取樣改用 `ScheduleRelativeToNode(0.1)`，以排定時間為基準。
    - M15：隊員變成非活動時沿用上一筆存活狀態，不寫 `D`。
    - M7 由 `S` 的父段落解決（段落結束 = 下一個非子孫段落的零點），在 Task 4 實作。
- [ ] **Step 4：** 建置 0 警告；全部測試通過。
- [ ] **Step 5：提交**「重播檔補記父段落、來源、極限技目標與設定值；記錄端的次要修正」。

---

### Task 2：排程器暫停

**Files：**
- Modify: `Simulant/Simulation/Timeline/SimScheduler.cs`、`Simulant/Core/SimActionService.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（連結 `SimScheduler.cs`、`SimMechanicFailedException.cs`）
- Test: `Simulant.Tests/SimSchedulerPauseTests.cs`

**Interfaces（Produces）：**
- `SimScheduler.Pause()`、`Resume()`、`bool IsPaused`：暫停時 `ElapsedSeconds` 不前進、不執行任何節點；已取消的排程器 `Resume` 無效；暫停中 `Schedule`／`ScheduleAfter` 照常排入。
- `SimActionService.PauseSimulation()`、`ResumeSimulation()`：暫停／恢復練習者技能那一邊的排程器（週期效果、自動攻擊）。

- [ ] **Step 1：失敗的測試**：`Pause_freezes_the_clock`（暫停後等 150 ms，`ElapsedSeconds` 差不到 0.02）、`No_node_runs_while_paused`（暫停後排 0.05 秒的節點，等 200 ms 沒執行；恢復後 1 秒內執行）、`Node_time_continues_from_the_paused_clock`、`Resume_after_cancel_does_nothing`。
- [ ] **Step 2：** 確認失敗（缺少成員）。
- [ ] **Step 3：實作**：`_paused` 旗標；`Pause` 在鎖內 `_clock.Stop()`、`PulseAll`；`TryTakeNext` 在暫停時 `Monitor.Wait(_gate)`；`Resume` 檢查 `_cancelled` 後 `_clock.Start()`、`PulseAll`。`IsRunning` 不變。
- [ ] **Step 4：** 測試通過、建置 0 警告。
- [ ] **Step 5：提交**「排程器可以暫停與恢復」。

---

### Task 3：重播的純邏輯（一）：時間對齊、軌跡、敵人對應

**Files：**
- Create: `Simulant/SimReplay/ReplayTimeMap.cs`、`ReplayTrack.cs`、`ReplayEnemyMap.cs`
- Test: `Simulant.Tests/ReplayTimeMapTests.cs`、`ReplayTrackTests.cs`、`ReplayEnemyMapTests.cs`

**Interfaces（Produces）：**
- `ReplayTimeMap(IEnumerable<AnchorEntry> recorded)`：
  - `bool OnLiveAnchor(string key, int occ, double liveOrigin)`：同一段落的第 n 次設定對應紀錄的第 n 筆 `A`；對上時目前位移 = liveOrigin − 紀錄零點，傳回 true。
  - `double Offset`（還沒對上任何錨點時是 `InitialOffset`，預設 0）、`bool Aligned`。
  - `double ToRecorded(double live) => live − Offset`。
- `ReplayTrack(IReadOnlyList<PartyFrame> party, IReadOnlyList<EnemyFrame> enemies)`：
  - `bool TryParty(int slot, double t, out TrackPoint point)`：相鄰兩筆之間線性插值位置、面向取最短角度插值；t 在第一筆之前或最後一筆之後時取端點；存活與血量取前一筆。
  - `bool TryEnemy(string reference, double t, out TrackPoint point)`。
  - `TrackPoint`：`Position (Vector3)`、`Heading`、`Hp`、`MaxHp`、`Flag`。
- `ReplayMotion.Plan(Vector3 from, Vector3 to, double seconds) : MotionPlan`：`Teleport`（距離 > `TeleportDistance` = 6 米，或速度 > 40 米／秒）或 `Walk` 加 `SpeedParam`（米／秒 × 10，限制 1～255）；距離 < 0.02 米時 `Stay`。
- `ReplayEnemyMap(IEnumerable<EnemyEntry> recorded)`：`string Match(uint liveId, uint baseId, uint nameId, Func<string, bool> candidate = null)`：同 BNpcBase＋BNpcName 的敵人依出現順序配對（第 n 個活的對紀錄第 n 個）；`candidate` 用來排除某段落開始前已經消失的敵人；`bool TryLive(string reference, out uint liveId)`。

- [ ] **Step 1：失敗的測試**：時間對齊（初始位移、對上第 1／第 2 次設定、沒有紀錄的錨點不改位移、同一段落重複設定）；軌跡（中點插值、面向跨 ±π、端點、存活取前一筆、不在場的位子）；移動（停留、走路速度參數、瞬移門檻）；敵人對應（同種類依順序、不同種類分開、候選過濾、重複配對傳回同一個）。
- [ ] **Step 2：** 確認失敗。
- [ ] **Step 3：實作。**
- [ ] **Step 4：** 測試通過。
- [ ] **Step 5：提交**「重播的時間對齊、軌跡插值與敵人對應」。

---

### Task 4：重播的純邏輯（二）：某一時刻的狀態、段落、判定比對、練習者事件、清單摘要

**Files：**
- Create: `Simulant/SimReplay/ReplayState.cs`、`ReplaySegments.cs`、`ReplayJudgements.cs`、`ReplayEvents.cs`、`ReplaySummary.cs`
- Test: 各一個 `*Tests.cs`

**Interfaces（Produces）：**
- `ReplayState.At(SimReplayRecord record, double t)`：每個位子的 `TrackPoint` 與存活；每個敵人（t 時最近一筆，t 之後才出現的不算）；t 時仍有效的狀態（加上之後沒有移除、且沒過期）與剩餘秒數（常駐為 0）。
- `ReplaySegments.Build(SimReplayRecord record, Func<string, bool> hasStandalonePreset)`：`ReplaySegment` 清單（依紀錄零點排序）：`Key`、`Occurrence`、`ParentKey`、`Seed`、`RecordedOrigin`、`RecordedEnd`（下一個不是自己子孫的段落零點；沒有時是 `END` 的時間）、`IsEntryPoint`（有單獨預設、不是根段落）。
- `ReplayJudgements(IEnumerable<JudgementEvent> recorded, double fromTime)`：`string Observe(double recordedTime, string name, string outcome, IReadOnlyList<int> slots)`：依「名稱＋第幾次」對照；結果或命中位子（集合）不同時傳回差異說明，相同或紀錄沒有這一筆時傳回 null（後者另外計數）；`IReadOnlyList<string> Unmatched(double untilTime)`：紀錄有、重播沒出現的判定。
- `ReplayEvents.Practitioner(SimReplayRecord record, int self, bool demo)`：照時間排序的 `ReplayEvent`：
  - `Action`：`AC` 且來自練習者技能管理器（`p`）。
  - `Provoke`／`Shirk`：`AC` 來自副本管理器且技能編號是挑釁 7533／退避 7537。
  - `LimitBreak`：`LB` 且 ref 是練習者（`p<self>`，示範模式的紀錄沒有這一項）。
  - `StatusAdd`／`StatusRemove`：`ST` 且來自練習者技能管理器。
  - 其他 `AC`（副本管理器的極限技結算等）略過。
- `ReplaySummary.Read(string path)`：只讀開頭的 `H` 行與檔尾 8 KB 找 `END`（不讀整個檔案）；`Describe()` 傳回清單一列：開始時間、預設名稱、職能（位子→MT/ST/H1/H2/D1～D4）、模式、種子、結果文字（例如「失敗（第 312 秒）：原因第一行」「完成」「不完整」）、長度、插件版本。
- `ReplayPreflight.Check(header, currentTerritory, currentPlugin, presetExists, presetIsSolo)`：`Errors`（區域不同、預設不存在、單人預設、檔案沒有軌跡）與 `Warnings`（插件版本不同、檔案不完整）。

- [ ] **Step 1：失敗的測試**（每個類別至少：一般情況、邊界、空資料）。
- [ ] **Step 2：** 確認失敗。
- [ ] **Step 3：實作。**
- [ ] **Step 4：** 測試通過。
- [ ] **Step 5：提交**「重播的段落、狀態還原、判定比對、練習者事件與清單摘要」。

---

### Task 5：P5-1～P5-3 拆成段落、段落的出現次數可以指定

**Files：**
- Modify: `Simulant/Simulation/SegmentRandom.cs`、`Simulant/Content/U7a/Presets/P5完整.cs`、`P51光尘之剑.cs`、`P52复乐园.cs`、`P53星灵之剑.cs`、`Simulant/SimReplay/SimReplayRecorder.cs`
- Test: `Simulant.Tests/SegmentRandomTests.cs`

**Interfaces（Produces）：**
- `SegmentRandomSource(int sessionSeed, IReadOnlyDictionary<string, int> firstOccurrence = null)`：某個段落鍵第一次發出時從指定的次數開始（從段落開始重播用）。
- `IReplaySegmentOwner`（`SimReplay` 命名空間）：`DescribeOptionValues()`。`SimPresetBase` 與三種 Round 都實作；記錄器結尾寫 `OV` 時用它。
- 三種 Round：建構時向 `RandomSource` 索取以單獨預設型別全名為鍵的亂數（父段落是 `P5完整`），用開場亂數依單獨預設的屬性順序解出隨機方向，執行中的抽籤改用自己的段落亂數；記錄 `S`、`A`（零點 = `P5完整.Origin + offset`）、`OV`（單獨預設的屬性名稱與值，加上 `GenerateSimulatedParty=True`、`RoundOccurrence`；P53 加上實際用的面向）。
- 單獨預設 P51／P52／P53 新增 `RoundOccurrence`（預設 1，非介面選項），傳給 Round。
- `P5完整.PrepareExercise` 讀 P52 的踩塔規則、P53 的順序時改用 `ReplayableSetting`。

- [ ] **Step 1：失敗的測試**：`First_occurrence_can_start_later`（指定 P51 從 2 開始，第一次發出就是第 2 次、種子等於整場第 2 次）、`Other_keys_still_start_at_zero`。
- [ ] **Step 2：** 確認失敗。
- [ ] **Step 3：實作**；核對 P51／P52／P53 單獨執行時在建立 Round 之前有沒有別的抽籤（有的話改用開場亂數，否則單獨與串接會錯開）。
- [ ] **Step 4：** 建置 0 警告、測試通過。
- [ ] **Step 5：提交**「P5-1～P5-3 拆成各自的段落（P5 的種子結果因此改變）」。

---

### Task 6：重播執行（遊戲端）：開始重播、旁觀替身、擋住其他移動

**Files：**
- Create: `Simulant/SimReplay/ReplayPlayback.cs`
- Modify: `Simulation/Runtime/SimSession.cs`、`Simulation/SimPresetBase.cs`、`Simulation/SimScene.cs`、`Simulation/Runtime/SimActor*.cs`、`SimMovementController.cs`、`SimActorBehaviorController*.cs`、`Content/U7a/Abilities/ReturnPoint.cs`、`Content/U7a/Presets/U7aPreset.cs`、`Content/NecronEx/Presets/NecronPreset.cs`

**Interfaces（Produces）：**
- `ReplayPlayback`：`Current`（靜態）、`Record`、`Start`（從頭或某個段落）、`StandInPrefix = "重播"`、`DeathOnFailure`、`TryGetSetting`、`TryGetSavedOptions(key, occ)`、`OnAnchor`、`OnJudgement`、`ControlsHp(SimActor)`、`RecordedHpFraction(SimActor, out double)`、`Diffs`、`Paused`。
- `SimSession(host, preset, seed, ReplayPlayback replay = null)`：重播時不記錄；`SelfJudgementAdvance`、隊員行為、`DeathOnFailure` 用紀錄的值；結束時 `Detach`。
- `SimPresetBase.IsReplay`、`IsSpectating => IsDemo || IsReplay`：替身生成（`standIn: IsSpectating`）、旁觀狀態與擋技能（`AnnounceDemo` 改成兩種情況都做，訊息不同）。`IsDemo`、`IsSimulated` 的定義不變（照紀錄的 `DemoMode`）。
- `LoadSavedOptions`：重播時改用紀錄裡該段落的 `O` 行原始值。
- `SimActor.ReplayDriven`；擋住的入口：`SimMovementController.StartNetworkMovement`、`MoveTo`、`Knockback`；行為控制的移動、閒晃、轉向、突進（攻擊動作照常）；`SimActor` 的 `ActorMove`、`ActorSetPos`、`FaceNetwork`、`Pos`／`Pos3D`／`Heading` 設定、`ActorControl` 的移動類別（0xDF、0xEF、0xF1）；`ReturnPoint.Return`。
- `SimActor.SetHp` 在 `ControlsHp` 時不寫血量（驅動直接寫 `Entity.SetNetworkVitals`）。

- [ ] **Step 1：實作**（遊戲端，沒有單元測試；以建置與全部測試確認，並逐一核對 Review Focus 1、3）。
- [ ] **Step 2：** 建置 0 警告、測試通過。
- [ ] **Step 3：提交**「重播執行：照紀錄的模式與選項開始、替身站位、本人旁觀、擋住其他移動」。

---

### Task 7：重播驅動（遊戲端）：軌跡、敵人血量、練習者技能、差異

**Files：**
- Create: `Simulant/SimReplay/ReplayDriver.cs`
- Modify: `Content/U7a/Presets/U7aPreset.Damage.cs`（`BossHealth`）、`Content/NecronEx/Presets/NecronSequence.cs`、`NecronPreset.Damage.cs`、`Simulation/Mechanics/SimMechanic.cs`、`Simulation/SimPresetBase.cs`、`Simulation/Runtime/SimEntityManager.Actions.cs`

**做法：**
- 節點「重播驅動」每 0.1 秒（`ScheduleRelativeToNode`）：`tRec = ToRecorded(now)`。
- 八個位子：`ReplayTrack.TryParty`；練習者那一格在一般模式的紀錄延後紀錄的判定延遲（`H latency`）取樣；`ReplayMotion.Plan` 決定走或瞬移；面向照紀錄。
- 敵人：生成後以 `ReplayEnemyMap` 對應；每次把血量設成紀錄的比例 × 現在的最大血量（`Entity.SetNetworkVitals`）。`BossHealth.Drain` 與極 永恆黑暗殲滅戰的扣血在重播時改成照紀錄比例設定內部血量，歸零換階段因此和當時同時。
- 練習者事件（`ReplayEvents`）：
  - `Action`：`ResolveActionResults(替身, null, 動畫目標, 技能, 照紀錄的效果)`（治療照紀錄；傷害只是顯示）。
  - `Provoke`／`Shirk`：`替身.Provoke(首領)`／`Shirk(目標)`。
  - `LimitBreak`：`UsePartyLimitBreak(替身, 等級)`。
  - `StatusAdd`／`StatusRemove`：新的 `SimEntityManager.ReplayStatus(...)`（所有欄位照紀錄）與 `RemoveStatus`。
- 差異：
  - 判定（`SimMechanic` 掛勾 → `ReplayJudgements`）。
  - 陣亡（紀錄的存活和重播不同，持續 1 秒以上）。
  - 首領位置（差距 > 3 米持續 1 秒，每個首領每段一次）。
  - 每一項：`LogWarning("[重播差異] …")`、遊戲聊天提示、加進 `Diffs`（浮動視窗標記用）。
- 結束：`tRec` 超過紀錄 `END`（或段落結束）時停止，記「重播結束：共 N 項差異」與沒出現的判定。

- [ ] **Step 1：實作。**
- [ ] **Step 2：** 建置 0 警告、測試通過。
- [ ] **Step 3：提交**「重播驅動：照紀錄移動、敵人血量、練習者技能與差異報告」。

---

### Task 8：從某個段落開始（遊戲端）

**Files：** Modify: `ReplayPlayback.cs`、`ReplayDriver.cs`、`SimSession.cs`、`SimPresetBase.cs`、`U7aPreset.cs`、`NecronPreset.cs`

**做法：**
- 用該段落的單獨預設；`SegmentRandomSource(seed, {段落鍵: 紀錄的第幾次})`。
- 選項：該段落的 `OV` 值逐一以屬性名稱設定（不只 `[SimOption]`，例如 `RoundOccurrence`）；`PlayerSlot`、`DemoMode` 用標頭。
- 段落的零點一設定（`OnAnchor` 對上該段落）：`ReplayState.At(紀錄, 零點設定當時對應的紀錄時間)` 還原八個人與敵人的位置、面向、血量、狀態（用剩餘時間）、陣亡（`SimPresetBase.ReplayRestoreDeath(slot)`；絕 光暗未來殲滅戰與極 永恆黑暗殲滅戰覆寫）。
- 播到 `ReplaySegment.RecordedEnd` 時停止。

- [ ] **Step 1：實作。**
- [ ] **Step 2：** 建置 0 警告、測試通過。
- [ ] **Step 3：提交**「重播可以從某個段落開始」。

---

### Task 9：介面：重播清單、浮動視窗、暫停

**Files：**
- Create: `Simulant/UI/ReplayListForm.cs`、`Simulant/UI/ReplayControlForm.cs`
- Modify: `Simulant/UI/PresetControl.cs`（重播按鈕、重播的開始／停止／重複上場）、`Simulation/Runtime/SimSession.cs`（`Pause`／`Resume`，恢復時重送狀態與讀條的剩餘時間）、`SimEntityManager`（`RefreshStatusTimers`）、`SimActor.Cast.cs`（`RefreshCast`）

**做法：**
- 預設頁加「重播」按鈕 → `ReplayListForm`（目前區域的重播檔，`ReplaySummary` 各一列，新的在上）→ 選一場 → 開始前檢查（錯誤擋下、版本不同跳出確認）→ 從頭開始並顯示浮動視窗。
- `ReplayControlForm`（沿用 `QuickControlForm` 的作法：無邊框、置頂、不搶焦點、可拖動、在自己的 STA 執行緒）：標題、段落選單（從頭＋可選段落）、「從這段開始」、時間軸（目前範圍、紀錄的失敗與陣亡、重播的差異；滑鼠停留顯示內容）、時間文字、播放、暫停、停止；點時間軸兩端的段落名稱重新開始；關閉視同停止。
- 暫停：排程器與練習者技能的排程器一起暫停；恢復時所有自己的狀態用剩餘時間重送、進行中的讀條用剩餘時間重送。
- 「重複上場」在重播後用同一個起點再重播。

- [ ] **Step 1：實作。**
- [ ] **Step 2：** 建置 0 警告、測試通過。
- [ ] **Step 3：提交**「重播清單、浮動視窗與暫停」。

---

### Task 10：文件與驗收

- [ ] `docs/使用說明.md`：怎麼重播、段落、暫停的限制、差異的意思、全螢幕看不到浮動視窗、P5 的種子結果又變了。
- [ ] `docs/開發說明.md`：新的行與欄位、重播替身、移動接管、時間對齊、差異、暫停。
- [ ] `TC-PORT-TODO.md`：四個階段的狀態、未實測項目、已知不同的地方。
- [ ] 建置 0 警告、全部測試通過；提交「文件：模擬重播第二～四階段」。
