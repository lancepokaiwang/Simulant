# 重播跳轉 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 重播可以從任一點開始、用最上層預設一路播到紀錄結束；浮動視窗的進度條可以點與拖曳；下拉選單分段落與小機制兩層；跳到段落中間時到目標點自動暫停。

**Architecture:** 子段落的時間軸節點包上「段落閘門」（`SegmentGate`），執行時設定目前段落（排程器把它帶到之後排入的節點），重播時可以整段略過。最上層預設在「從段落開始」時把零點往前平移，祖先段落在起點之前的節點與被略過的段落一律不執行，開始時沿用現有的 `ReplayDriver.RestoreState` 還原。選起點、略過哪些段落、小機制清單都是純邏輯（`ReplaySeek`、`ReplayChapters`），有單元測試；每個串接預設逐段稽核跨段落的狀態，補上 `PrepareReplaySeek`。

**Tech Stack:** C# 7.3、.NET Framework 4.8、WinForms、xUnit（`Simulant.Tests`）。

**Spec:** `docs/superpowers/specs/2026-12-16-replay-seek-design.md`

## Global Constraints

- 建置 `dotnet build Simulant\Simulant.csproj -c Release`、測試 `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`：0 錯誤、0 警告、全部通過。
- 另開工作樹（資料夾 `Simulant-replay-seek`），分支 `replay-seek`（從 dev）。不要動 `tea-ultimate`。
- 介面、日誌、遊戲內訊息、註解一律臺灣繁體中文；改到原作者的程式要標「繁中服分支」並寫原因；推論的數值標〔推論〕、自訂的標〔自訂〕。
- 一般模擬（不是重播）的行為、時間、亂數結果不能有任何改變；重播時不改介面上的預設與存下的選項。
- 舊重播檔（`J` 行沒有段落欄位、沒有 `A` 行）一定要能播。
- 數值：小機制自動暫停提前 5 秒〔自訂〕（`ReplaySeek.ChapterPauseLead = 5`）；舊紀錄選起點一律用目標點 − 5 秒（`ReplaySeek.LegacyStartLead = 5`）；同名判定 0.5 秒內合併（`ReplayChapters.MergeWindow = 0.5`）〔自訂〕。
- 支援新做法的最上層預設以 `SimPresetBase.SupportsReplayStartAtSegment`（預設 false）標記；不支援的保留現有「單獨預設＋段落結尾停止」的做法，程式不刪。
- 提交作者照 repo 設定；訊息結尾 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。推送的內容不能有本機絕對路徑、玩家名字。

## Review Focus

1. **目標點落在重疊段落的尾巴**（樂園絕技 45.7～64.87、光輪召喚 63.5 開始，拖到 64.0）：應從樂園絕技開始，不能切掉它的結算。→ Task 3 `PlanFor_TargetInsideOverlapTail_StartsAtEarlierSegment`（新紀錄）與 `PlanFor_LegacyRecord_UsesFiveSecondLead`（舊紀錄）。
2. **目標點超出範圍**（負數、超過紀錄結尾、紀錄沒有任何段落或錨點）：夾到 0～紀錄結尾，沒有進入點時從頭。→ Task 3 `PlanFor_ClampsTarget` 與 `PlanFor_NoEntryPoints_StartsFromBeginning`。
3. **連續快速拖曳或連按 ▶**：只有最後一次生效，不會同時開兩場。→ Task 10 的 `_seekVersion` 檢查（Step 4 手動驗證項目）。
4. **前導中按停止，或自動暫停前使用者自己按了暫停再繼續**：自動暫停只觸發一次，停止後不觸發。→ Task 6 `AutoPause_FiresOnce` 與 `AutoPause_NotBeforeAligned`。
5. **被略過段落排在起點之後的節點與後續排程**（例如樂園絕技在 64.05 的直線，從光輪召喚開始時）：一律不執行，也不算「重播沒有出現這個判定」。→ Task 2 `SkippedSegment_NodesAndFollowUpsDoNotRun`、Task 5 `Unmatched_IgnoresSkippedSegments`。

---

## 檔案結構

| 檔案 | 責任 |
|---|---|
| `Simulant/Simulation/SegmentScope.cs`（新） | 執行緒上的「目前段落」與 `SegmentGate`（包節點、略過判斷） |
| `Simulant/Simulation/Timeline/SimScheduler.cs` | 排入節點時帶上目前段落（繁中服分支） |
| `Simulant/Simulation/Mechanics/SimMechanic.cs` | `Claim` 時記下段落，判定時傳給錄製與重播 |
| `Simulant/SimReplay/SimReplayLines.cs`、`SimReplayReader.cs`、`SimReplayRecord.cs`、`SimReplayRecorder.cs` | `J` 行多兩欄（段落鍵、第幾次） |
| `Simulant/SimReplay/ReplaySeek.cs`（新） | 起點計畫：選起點、略過的段落、祖先、平移量、自動暫停時間 |
| `Simulant/SimReplay/ReplayChapters.cs`（新） | 下拉選單兩層清單 |
| `Simulant/SimReplay/ReplayPlayback.cs`、`ReplayJudgements.cs`、`ReplaySegments.cs`、`ReplayDriver.cs` | 啟動模式、比對範圍、停止、自動暫停 |
| `Simulant/Simulation/SimPresetBase.cs` | `SupportsReplayStartAtSegment`、`ReplaySeekShift`、過濾時間軸、`PrepareReplaySeek` |
| `Simulant/Content/U7a/Presets/*.cs`、`Simulant/Content/NecronEx/Presets/*.cs` | 各串接預設接上閘門與稽核補強 |
| `Simulant/UI/ReplayControlForm.cs`、`PresetControl.Replay.cs`、`ReplayListForm.cs` | 進度條、下拉選單、播放流程 |
| `Simulant.Tests/SegmentScopeTests.cs`、`ReplaySeekTests.cs`、`ReplayChaptersTests.cs`（新）與既有的 `SimReplayFormatTests.cs`、`ReplayJudgementsTests.cs`、`ReplaySegmentsTests.cs` | 測試 |
| `docs/使用說明/07-重播.md`、`docs/開發說明/05-重播-記錄.md`、`06-重播-播放.md`、`TC-PORT-TODO.md` | 文件 |

---

### Task 1: `J` 行記下段落

**Files:**
- Modify: `Simulant/SimReplay/SimReplayRecord.cs`（`JudgementEvent`）、`SimReplayLines.cs:127`、`SimReplayReader.cs:147`
- Test: `Simulant.Tests/SimReplayFormatTests.cs`

**Interfaces:**
- Produces: `JudgementEvent.SegmentKey`（string，舊行為 null）、`JudgementEvent.SegmentOccurrence`（int，舊行為 -1）；`SimReplayLines.Judgement(double t, string name, string outcome, IReadOnlyList<int> slots, string segmentKey, int segmentOccurrence)`，`segmentKey` 為 null 時不寫這兩欄（和舊格式相同）。

- [ ] **Step 1: 寫失敗的測試**：`Judgement_WithSegment_RoundTrips`（寫入 `Simulant.Content.U7a.Presets.P11乐园绝技`、0，讀回相同）；`Judgement_LegacyLine_HasNoSegment`（讀 `J\t64.05\t分身直線\tok\t` 得到 `SegmentKey == null`、`SegmentOccurrence == -1`）；`Judgement_NullSegment_WritesLegacyColumns`（輸出欄位數是 5）。
- [ ] **Step 2: 執行**：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter SimReplayFormatTests`，預期編譯失敗。
- [ ] **Step 3: 實作**：新欄位接在 slots 後面（f[5]、f[6]），讀取時欄位不足就用預設值。`SimReplayLines` 的格式版本不變（新欄位是附加的，舊讀取器會忽略）。
- [ ] **Step 4: 執行測試**，預期通過；再跑全部測試確認沒有其他地方壞掉。
- [ ] **Step 5: 提交**：`重播紀錄：判定記下所屬段落（J 行多兩欄，舊格式相容）`

### Task 2: 目前段落與段落閘門

**Files:**
- Create: `Simulant/Simulation/SegmentScope.cs`
- Modify: `Simulant/Simulation/Timeline/SimScheduler.cs`（`Enqueue` 與節點執行處）、`Simulant/Simulation/Mechanics/SimMechanic.cs`（`Claim`、`PublishForGroup`）、`Simulant/SimReplay/SimReplayRecorder.cs:153`、`ReplayPlayback.OnJudgement`
- Test: `Simulant.Tests/SegmentScopeTests.cs`

**Interfaces:**
- Consumes: Task 1 的 `SimReplayLines.Judgement(..., segmentKey, segmentOccurrence)`。
- Produces:
  - `internal static class SegmentScope { internal static SegmentStreams Current { get; } internal static IDisposable Enter(SegmentStreams segment); }`（`[ThreadStatic]`；`Enter(null)` 也合法，代表根）。
  - `internal static class SegmentGate { internal static Func<SegmentStreams, bool> IsSkipped; internal static SimTimeline Wrap(SimTimeline timeline, SegmentStreams segment); internal static void Run(SegmentStreams segment, Action action); internal static SegmentStreams OwnerOf(SimTimeline.Node node); }`
    - `Wrap`：每個節點換成 `GatedAction`（類別，欄位 `Segment`、`Inner`）的 `Run`；`segment` 為 null 時原樣傳回。
    - `GatedAction.Run`：`IsSkipped?.Invoke(Segment) == true` 時直接返回；否則 `using (SegmentScope.Enter(Segment)) Inner()`。
    - `Run(segment, action)`：同上，給「直接呼叫、不經時間軸」的地方用（例如 `EmbedInto` 立即執行的 `BeforeMainTimeline`）。
    - `OwnerOf`：沿著 `node.Action.Target as GatedAction` 的 `Inner` 往內找，傳回**最內層**的段落；沒有閘門時傳回 null（根）。
  - `SimMechanic.Segment`（`internal SegmentStreams`，`Claim` 時取 `SegmentScope.Current`）。
  - `ReplayCapture.Judgement(string name, MechanicResult result, SegmentStreams segment)`、`ReplayPlayback.OnJudgement(string name, MechanicResult result, SegmentStreams segment)`。

- [ ] **Step 1: 寫失敗的測試**（`SegmentScopeTests`，用真的 `SimScheduler`，參考 `SimSchedulerPauseTests` 的寫法）：
  - `Wrap_SetsScopeDuringNode`：節點裡讀到的 `SegmentScope.Current` 是包它的段落，節點結束後恢復成 null。
  - `Scheduler_CarriesScopeToFollowUps`：在閘門節點裡 `ScheduleAfter(0.01, …)` 排的動作，執行時 `Current` 仍是同一段落。
  - `SkippedSegment_NodesAndFollowUpsDoNotRun`：`IsSkipped` 對該段落傳回 true 時，節點不執行，也就不會排出後續動作。
  - `OwnerOf_ReturnsInnermostSegment`：子段落包一層、父段落再包一層，`OwnerOf` 傳回子段落。
  - `Mechanic_ClaimCapturesScope`：在 `SegmentScope.Enter(x)` 裡 `Claim` 的機制，`Segment == x`。
- [ ] **Step 2: 執行**：`--filter SegmentScopeTests`，預期編譯失敗。
- [ ] **Step 3: 實作**：
  - `SimScheduler.Enqueue` 記下 `SegmentScope.Current`，取出執行時 `Enter` 它（只多一個欄位與 using，標「繁中服分支（重播跳轉）」）；`Current` 為 null 時行為和原本完全相同。
  - `SimMechanic.Claim` 記下段落；`PublishForGroup` 把 `Segment` 傳給 `ReplayCapture.Current?.Judgement` 與 `ReplayPlayback.Current?.OnJudgement`；錄製寫 `Segment?.Key`、`Segment?.Occurrence ?? -1`。
  - `SegmentGate.IsSkipped` 預設 null；只有重播（Task 5）會設定。
- [ ] **Step 4: 執行全部測試**，預期通過。
- [ ] **Step 5: 提交**：`重播：段落閘門與目前段落，判定記錄所屬段落`

### Task 3: 起點計畫（純邏輯）

**Files:**
- Create: `Simulant/SimReplay/ReplaySeek.cs`
- Test: `Simulant.Tests/ReplaySeekTests.cs`

**Interfaces:**
- Consumes: `ReplaySegments.Build`（既有）、Task 1 的 `JudgementEvent.SegmentKey/SegmentOccurrence`。
- Produces:
  ```csharp
  internal sealed class ReplayStartPlan
  {
      internal ReplaySegment Start;      // null = 從頭
      internal double Target;            // 使用者選的點（紀錄時間）
      internal double? PauseAt;          // 自動暫停的紀錄時間；null = 不暫停
      internal string TargetLabel;       // 浮動視窗「前往 …」用；可為 null
  }
  internal static class ReplaySeek
  {
      internal const double ChapterPauseLead = 5;
      internal const double LegacyStartLead = 5;
      internal static ReplayStartPlan PlanFor(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments,
          double target, double pauseLead, string targetLabel = null);
      internal static ISet<(string Key, int Occurrence)> Skipped(IReadOnlyList<ReplaySegment> segments, ReplaySegment start);
      internal static ISet<(string Key, int Occurrence)> Ancestors(IReadOnlyList<ReplaySegment> segments, ReplaySegment start);
      internal static bool HasSegmentJudgements(SimReplayRecord record);
      internal static double RecordedEnd(SimReplayRecord record);
  }
  ```
- 規則（照設計第 1 節）：
  - target 夾到 `[0, RecordedEnd]`。PauseAt = `target − pauseLead`，再夾到不早於起點的零點；`target` 剛好等於起點零點（或從頭且 target ≤ 0）時 PauseAt 為 null。
  - 新紀錄（`HasSegmentJudgements`）：候選是 `IsEntryPoint` 且 `RecordedOrigin ≤ target` 的段落，由晚到早試；可用的條件是 `Skipped(segments, S)` 裡每個段落的最後一個判定時間 ≤ `S.RecordedOrigin`（沒有判定的段落不限制）。
  - 舊紀錄：取 `IsEntryPoint` 且 `RecordedOrigin ≤ target − LegacyStartLead` 的最晚一個。
  - 都沒有時 Start = null。
  - `Skipped(S)`：零點比 S 早、不是 S 的祖先、不是 S 本身的段落，加上它們的子孫；`Ancestors(S)`：沿 `ParentKey/ParentOccurrence` 往上，包含最上層。

- [ ] **Step 1: 寫失敗的測試**。用小工具函式在測試裡組出紀錄：根 `P1完整`（A 14.62）、子段落 `P10`（22.05）、`P11`（45.73）、`P12b`（63.52）、`P13`（107.67），全部是進入點；判定 `分身直線` 64.05 與 `四人分攤` 64.87 屬於 P11，`第一發扇形引導` 71.16 屬於 P12b。
  - `PlanFor_TargetInsideOverlapTail_StartsAtEarlierSegment`：target 64.0 → Start 是 P11，PauseAt 64.0（pauseLead 0）。
  - `PlanFor_AfterTailEnds_StartsAtLaterSegment`：target 70 → Start 是 P12b。
  - `PlanFor_LegacyRecord_UsesFiveSecondLead`：同樣的紀錄但判定沒有段落欄位，target 64.0 → P11；target 69 → P12b。
  - `PlanFor_ChapterTarget_PausesFiveSecondsEarlier`：target 64.87、pauseLead 5 → PauseAt 59.87、Start P11。
  - `PlanFor_SegmentOrigin_NoPause`：target 45.73 → Start P11、PauseAt null。
  - `PlanFor_ClampsTarget`：target −3 → Target 0；target 9999 → Target = 紀錄結尾。
  - `PlanFor_NoEntryPoints_StartsFromBeginning`：只有根段落時 Start null、PauseAt = target。
  - `Skipped_IncludesEarlierSiblingsAndDescendants`、`Ancestors_ContainsRoot`。
- [ ] **Step 2: 執行**：`--filter ReplaySeekTests`，預期編譯失敗。
- [ ] **Step 3: 實作** `ReplaySeek`。
- [ ] **Step 4: 執行測試**，預期通過。
- [ ] **Step 5: 提交**：`重播跳轉：起點計畫（新舊紀錄的起點規則、略過的段落）`

### Task 4: 小機制清單（純邏輯）

**Files:**
- Create: `Simulant/SimReplay/ReplayChapters.cs`
- Test: `Simulant.Tests/ReplayChaptersTests.cs`

**Interfaces:**
- Consumes: Task 3 的 `ReplaySeek.HasSegmentJudgements`、`ReplaySeek.LegacyStartLead`。
- Produces:
  ```csharp
  internal sealed class ReplayChapter
  {
      internal ReplaySegment Segment;   // 段落列：該段落；小機制列：所屬的進入點段落（可為 null＝從頭）
      internal bool IsMechanic;
      internal double Target;           // 段落：零點；小機制：最早一行判定的時間；「從頭」：0
      internal string Label;            // 例：「P1-2 樂園絕技（00:45）」、「    四人分攤（01:04）」
      internal int Depth;               // 0 段落、1 小機制
  }
  internal static class ReplayChapters
  {
      internal const double MergeWindow = 0.5;
      internal static IReadOnlyList<ReplayChapter> Build(SimReplayRecord record, IReadOnlyList<ReplaySegment> segments,
          Func<ReplaySegment, string> segmentName);
  }
  ```
- 規則（照設計第 5 節）：第一項「從頭」（Target 0，底下列出歸到根的小機制）；每個 `IsEntryPoint` 段落一列，依零點排序，底下是它的小機制，依時間排序。同名且和前一筆相差 ≤ 0.5 秒算同一個。歸屬：新紀錄用判定的段落欄位，往上找到最近的進入點祖先（都不是進入點就歸到「從頭」）；舊紀錄歸到零點 ≤ 判定時間 − 5 的最晚進入點。同一段落裡同名出現第二次以上加「第 N 次」。時間格式沿用 `ReplaySummary.LengthText`。小機制的 Label 前面縮排四個全形空白以外的方式由 UI 決定，這裡只放名稱與時間，例如「四人分攤（01:04）」；`Depth` 決定縮排。

- [ ] **Step 1: 寫失敗的測試**（沿用 Task 3 的測試紀錄）：
  - `Build_GroupsJudgementsUnderOwningSegment`：P11 底下是「分身直線（01:04）」「四人分攤（01:04）」，P12b 底下有「第一發扇形引導（01:11）」。
  - `Build_MergesSameNameWithinHalfSecond`：8 行同時間的「第一發扇形引導」只出現一次。
  - `Build_RepeatedNameGetsOrdinal`：同一段落裡相隔 10 秒的兩次「光輪」→「光輪」「光輪 第 2 次」。
  - `Build_LegacyRecord_UsesFiveSecondRule`：沒有段落欄位時「分身直線」歸到 P11。
  - `Build_FirstItemIsFromStart`：第一項 Target 0、Depth 0、Segment null。
- [ ] **Step 2～4: 執行、實作、通過**（`--filter ReplayChaptersTests`）。
- [ ] **Step 5: 提交**：`重播跳轉：段落與小機制的兩層清單`

### Task 5: 重播的啟動模式、比對範圍與停止

**Files:**
- Modify: `Simulant/SimReplay/ReplayPlayback.cs`、`ReplayJudgements.cs`、`ReplaySegments.cs`（`StopAt`、`ComparisonEnd`）、`ReplayDriver.cs:125`、`Simulant/Simulation/SimPresetBase.cs:906-918`（`LoadReplayOptions`）、`Simulant/Simulation/Runtime/SimSession.cs:149`（`FirstOccurrence`）
- Test: `Simulant.Tests/ReplayJudgementsTests.cs`、`ReplaySegmentsTests.cs`

**Interfaces:**
- Consumes: Task 2 `SegmentGate.IsSkipped`、Task 3 `ReplayStartPlan`、`ReplaySeek.Skipped/Ancestors`。
- Produces:
  - `internal enum ReplayLaunchMode { FromStart, Standalone, RootSeek }`
  - `ReplayPlayback(PluginHost host, SimReplayRecord record, string fileName, ReplayStartPlan plan, ReplayLaunchMode mode)`（取代原本的 `start` 參數；`plan` 為 null 視同從頭、不暫停）。
  - `ReplayPlayback.Mode`、`ReplayPlayback.PauseAt`（double?）、`ReplayPlayback.TargetLabel`、`ReplayPlayback.IsSkipped(SegmentStreams segment)`、`ReplayPlayback.IsAncestorOfStart(string key, int occurrence)`。
  - `ReplayPlayback.IsStandaloneStart => Mode == Standalone && StartSegment != null`。
  - `ReplayJudgements(IEnumerable<JudgementEvent> recorded, double from, int partySize, Func<JudgementEvent, bool> excluded = null)`：`excluded` 傳回 true 的紀錄判定不參與比對，也不會出現在 `Unmatched`。
  - `ReplaySegments.StopAt(SimReplayRecord record, ReplaySegment start, double? completedAt, bool toRecordEnd)`：`toRecordEnd` 為 true 時忽略段落結尾與 `completedAt`。
- 規則：
  - `FirstOccurrence` 只有 Standalone 才設定（RootSeek 時段落亂數照從頭的順序發）。
  - `LoadReplayOptions` 的 `fromSegment` 改成 `replay.IsStandaloneStart`（RootSeek 時最上層預設照從頭的方式載入選項）。
  - RootSeek 時建構子設定 `SegmentGate.IsSkipped = IsSkipped`；`ReplayPlayback.Detach` 時清回 null（同一時間只有一場）。
  - RootSeek 的 `excluded`：新紀錄是「判定的段落在 Skipped 裡」；舊紀錄是「時間 < 起點零點 + `ReplaySeek.LegacyStartLead`，而且同名判定在 Skipped 段落的零點之後、起點零點之前也出現過」〔推論〕；做不到精確時寧可少報。比對起點照舊用起點的零點。
  - `OnExerciseCompleted` 只在 Standalone 記錄。
  - `ReplayDriver` 停止判斷：`StopAt(..., toRecordEnd: Mode != Standalone)`；停止訊息在 RootSeek 一律是「重播到達紀錄的結尾」。
  - `DescribeStart` 加上模式與目標點（例：「起點 P11乐园绝技（紀錄第 46 秒），播到紀錄結尾，第 60 秒暫停」）。

- [ ] **Step 1: 寫失敗的測試**：`Unmatched_IgnoresSkippedSegments`（新紀錄，P11 的 64.05 判定被排除時不出現在 Unmatched）；`StopAt_ToRecordEnd_IgnoresSegmentEnd`（start P11、segment end 63.52、紀錄結尾 173.93 completed → 175.93）；既有的 `ReplaySegmentsTests` 改用新簽章後仍通過。
- [ ] **Step 2～4: 執行、實作、通過**（全部測試）。
- [ ] **Step 5: 提交**：`重播：啟動模式（從頭、單獨段落、最上層接續），比對略過被跳過的段落`

### Task 6: 自動暫停

**Files:**
- Create: `Simulant/SimReplay/ReplayAutoPause.cs`
- Modify: `Simulant/SimReplay/ReplayDriver.cs`（建構子多一個 `Action autoPause`，`Step` 裡檢查）、`Simulant/Simulation/Runtime/SimSession.cs:188`（傳 `() => Pause()`）
- Test: `Simulant.Tests/ReplayAutoPauseTests.cs`

**Interfaces:**
- Produces: `internal sealed class ReplayAutoPause { internal ReplayAutoPause(double? pauseAt); internal bool ShouldFire(bool aligned, double recordedNow); }`——對齊後第一次 `recordedNow >= pauseAt` 傳回 true，之後永遠 false。
- 規則：`ReplayDriver.Step` 在驅動完這一格之後呼叫；觸發時寫日誌「重播：到達「…」，自動暫停。按播放繼續。」並在遊戲聊天欄送同一句（`GameChat.SendEcho`，不播音效）。暫停從排程執行緒呼叫 `SimSession.Pause` 是安全的（`SimScheduler.Pause` 只設旗標，目前節點跑完才停）。

- [ ] **Step 1: 寫失敗的測試**：`AutoPause_FiresOnce`、`AutoPause_NotBeforeAligned`、`AutoPause_NullNeverFires`。
- [ ] **Step 2～4: 執行、實作、通過。**
- [ ] **Step 5: 提交**：`重播：到目標點自動暫停`

### Task 7: 最上層預設接續的共用框架

**Files:**
- Modify: `Simulant/Simulation/SimPresetBase.cs`（`PlayFromOrigin` 附近）、`Simulant/SimReplay/ReplayDriver.cs`（`RestoreState`：照紀錄還原敵人的可否選中）
- Test: `Simulant.Tests/ReplaySeekFilterTests.cs`

**Interfaces:**
- Consumes: Task 2 `SegmentGate.OwnerOf`、Task 5 `ReplayPlayback.Mode/IsSkipped/IsAncestorOfStart/StartSegment`。
- Produces（都在 `SimPresetBase`）：
  - `internal virtual bool SupportsReplayStartAtSegment => false;`
  - `internal double ReplaySeekCut(SegmentStreams timelineOwner)`：RootSeek 時傳回「起點零點 − 這條時間軸擁有者在紀錄裡的第一個零點」（紀錄時間的差，取 `record.Anchors`），起點不是這個擁有者的子孫或擁有者沒有錨點時傳回 0；其他模式傳回 0。
  - `internal static SimTimeline FilterForReplaySeek(SimTimeline timeline, double cut, Func<SegmentStreams, bool> isSkipped, Func<SegmentStreams, bool> keepsEarlyNodes)`：純函式。對每個節點取 `OwnerOf`：擁有者被略過 → 丟掉；`node.Seconds < cut` 而且 `keepsEarlyNodes(owner)` 為 false → 丟掉；其餘保留（時間不變）。
  - `keepsEarlyNodes(owner)` 的定義：擁有者是起點段落、起點的子孫，或是「既不是祖先也沒被略過」的段落 → true；擁有者是根（null）或起點的祖先 → false。
  - `protected internal virtual void PrepareReplaySeek(ReplaySegment start)`：預設什麼都不做；在最上層預設的 `BeforeMainTimeline` **之前**呼叫（Task 8 接上）。
- `ReplayDriver.RestoreState`：配對到的敵人依紀錄的可否選中呼叫 `SetTargetable`（紀錄的 `E` 影格已有這個欄位）。只在 RootSeek 做，Standalone 維持現狀。

- [ ] **Step 1: 寫失敗的測試**（`ReplaySeekFilterTests`，直接組 `SimTimeline` 與 `SegmentGate.Wrap`）：
  - `Filter_DropsRootNodesBeforeCut`、`Filter_KeepsStartSegmentPrelude`（起點段落在 cut 之前的開場節點保留）、`Filter_DropsSkippedSegmentTail`（被略過段落在 cut 之後的節點丟掉）、`Filter_KeepsLaterSegments`。
- [ ] **Step 2～4: 執行、實作、通過。**
- [ ] **Step 5: 提交**：`重播跳轉：最上層預設接續的時間軸過濾與還原可否選中`

### Task 8: 絕 光暗未來殲滅戰 P1～P4 完整接上閘門並支援

**Files:**
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`（`EmbedInto`、`EmbedPhase`、`BeginExercise`、`RestoreReplayEnmity` 的註解與條件）、`P1Full.cs`、`P2Full.cs`、`P3Full.cs`、`P4Full.cs`、`P42时间结晶.cs`（它自己的 `EmbedInto`）
- Test: `Simulant.Tests/ReplaySeekFilterTests.cs`（如有可測的純邏輯再加）

**Interfaces:**
- Consumes: Task 2 `SegmentGate.Wrap/Run`、Task 7 `ReplaySeekCut`、`FilterForReplaySeek`、`PrepareReplaySeek`、`SupportsReplayStartAtSegment`。
- 做法：
  - `U7aPreset.EmbedInto`：`timeline.At(offset, SegmentGate.Wrap(BuildExercise(), Segment))`；前置動作的節點同樣包；立即執行的 `BeforeMainTimeline()` 改成 `SegmentGate.Run(Segment, BeforeMainTimeline)`。`EmbedPhase` 的 `PlayAt` 也包，並套用 Task 7 的過濾與平移（`Origin = now + EmbedLeadIn − cut`）。`P42时间结晶.EmbedInto` 同樣。
  - `U7aPreset.BeginExercise`（最上層）：RootSeek 時 `BeginTimeline(OpeningLeadIn − OpeningAdvance − cut)`，`PrepareReplaySeek(start)` 在 `BeforeMainTimeline` 之前，`PlayFromOrigin` 改播過濾後的時間軸。從頭或一般模擬時 `cut` 為 0、過濾不改變任何節點。
  - 開場倒數與「戰鬥開始」訊息：`cut > 0` 時不排（各完整預設的 `BeforeMainTimeline` 用 `ScheduleAtOrNow` 排的倒數，平移後會立刻全部觸發）。
  - `P1完整`～`P4完整` 覆寫 `SupportsReplayStartAtSegment => true`。
- **逐段稽核（每個完整預設、每個進入點都做一次）**：列出「被丟掉的祖先節點」與「被略過的段落」，找出之後的節點依賴的狀態，在 `PrepareReplaySeek` 補上，或在文件寫明差異。已知要處理的：
  - P1：從光輪召喚（含）之後開始時，絕命戰士應為隱藏、不可選中、不在敵人清單（樂園絕技的「絕命戰士消失」被略過）；首領的拉動模式依 `P1Schedule.MovableWindows` 在起點時刻的狀態；`_utopianSky` 的分身與 `_turnOfHeavens` 的光輪先隱藏（`BeforeMainTimeline` 已有，確認時間平移後仍執行）；從樂園絕技開始時連鎖爆印（P10 放的）由狀態還原，確認 `BurnMark.Detonate` 不依賴 P10 的欄位，依賴就從還原的狀態推回來。
  - P2～P4：同樣檢查首領的顯示、可選中、面向模式、場地效果（`PlayMapEffect`）、天氣，以及子段落之間傳遞的欄位（例如 P4 的 `_crystallize.Embed(this, adjust)`）。
  - 稽核結果寫進 `docs/開發說明/06-重播-播放.md` 的新小節「從段落接續：各預設的處理」，一段一行。做不到的段落在 `ReplaySegments.Build` 的進入點判斷裡排除（加一個 `SimPresetBase` 上可覆寫的 `internal virtual bool CanStartReplayAt(string segmentKey, int occurrence) => true`），並寫明原因。
- [ ] **Step 1: 寫失敗的測試**：`Filter_UnchangedWhenCutIsZero`（一般模擬不受影響的保證）。
- [ ] **Step 2: 實作閘門、平移、倒數處理，跑全部測試。**
- [ ] **Step 3: 逐段稽核並補 `PrepareReplaySeek`**，每個完整預設一個提交：`絕 光暗未來殲滅戰 P1 完整：重播可以從段落接續（稽核與補強）` 等。
- [ ] **Step 4: 建置與全部測試通過。**

### Task 9: P5 完整、全程與極 永恆黑暗殲滅戰

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P5完整.cs`、`P51光尘之剑.cs`、`P52复乐园.cs`、`P53星灵之剑.cs`（`Round.Build` 回傳前包閘門）、`FullRun.cs`、`Simulant/Content/NecronEx/Presets/NecronPreset.cs`（`EmbedInto`）、`NecronSequence.cs`

**Interfaces:**
- Consumes: 同 Task 8。
- 做法：
  - P5：`Round.Build()` 回傳 `SegmentGate.Wrap(timeline, streams)`（`streams` 為 null 時不包）。`P5完整` 覆寫支援。稽核潘朵拉的可選中、血量回放（`HealthTrack.Play` 在 0 秒的節點被丟掉時，由重播照紀錄設血量，確認不會報錯）、`LimitBreakBonuses` 的 `AtEach`（被丟掉的充能不補，寫進「和當時不同的地方」）。
  - 全程：起點在 P1 內時，`_p1` 走 Task 8 的 `EmbedInto` 過濾。起點在 P2～P5 內時，不跑 P1：參考 `FullRun.TransitionTest.cs` 的 `PrepareTransitionBosses`／`SwitchEnvironment`，`PrepareBosses` 改成生成該階段需要的首領，`BuildExercise` 直接呼叫 `BeginPhase(phase, index, originAt)`（`originAt` 用「現在 + 該階段 `EmbedLeadIn`」），不播轉場演出與轉場臺詞，場地、天氣、音樂直接切到該階段。`EmbedPhase` 內再依 Task 8 過濾。覆寫支援。
  - 極 永恆黑暗殲滅戰：`NecronPreset.EmbedInto` 包閘門；`NecronSequence` 的 `BuildExercise` 有兩條時間軸（`first`、等待點之後的 `_held`），兩條都要過濾；`OnAddsCleared` 的零點平移照舊（錨點會重新對齊）。覆寫支援，逐段稽核（首領血量 `StartBossHealth`、小怪）。
  - 稽核結果同 Task 8 寫進開發說明。
- [ ] **Step 1: P5 閘門與稽核**，提交。
- [ ] **Step 2: 全程從後面的階段開始**，提交。
- [ ] **Step 3: 極 永恆黑暗殲滅戰**，提交。
- [ ] **Step 4: 建置與全部測試通過。**

### Task 10: 浮動視窗、重播清單與啟動流程

**Files:**
- Modify: `Simulant/UI/ReplayControlForm.cs`、`Simulant/UI/PresetControl.Replay.cs`、`Simulant/UI/ReplayListForm.cs`
- Test: `Simulant.Tests/ReplayTimelineGeometryTests.cs`（新，只測座標換算）

**Interfaces:**
- Consumes: Task 3 `ReplaySeek.PlanFor`、Task 4 `ReplayChapters.Build`、Task 5 `ReplayLaunchMode`、`ReplayPlayback.PauseAt/TargetLabel`。
- Produces：
  - `ReplayControlModel.Chapters`（取代 `Choices`）、`ReplayControlModel.Boundaries`（`IReadOnlyList<(double T, string Label)>`，最上層之下第一層段落的零點）、`ReplayControlModel.Segments`（`IReadOnlyList<ReplaySegment>`，給 `PlanFor` 用）、`ReplayControlModel.Record`。
  - `internal static class ReplayTimelineGeometry { internal static double TimeAt(int x, int left, int width, double end); internal static int XAt(double t, int left, int width, double end); }`
  - `ReplayControlForm` 建構子的回呼改成：`Action<double, double, string> seek`（target、pauseLead、label）、`Action play`、`Action pause`、`Action stop`。
  - `ReplayViewState` 多 `PauseAt`、`TargetLabel`、`Target`（停止時游標的位置）。
- 規則（照設計第 4 節）：
  - 進度條畫 0～紀錄結尾；段落分界細線與名稱（寬度不夠時省略）；標記照舊；游標 = 播放中的 `Now`，停止時 = 記下的目標點。
  - 拖曳：`MouseDown` 開始、`MouseMove` 更新游標與提示、`MouseUp` 才呼叫 `seek(t, 0, null)`；單點也是 `MouseUp`。
  - 下拉選單：`ComboBoxEx.IgnoreWheelWhenClosed` 照舊；`Depth == 1` 的項目前面加四個全形空白；使用者選擇（`SelectionChangeCommitted`）時呼叫 `seek(chapter.Target, chapter.IsMechanic ? ReplaySeek.ChapterPauseLead : 0, 名稱)`；程式跟著目前段落改選項時不觸發。
  - 拿掉 `_btnFrom` 與時間軸兩端可點的段落名稱。時間文字在 `PauseAt` 未到時加「（前往 名稱…）」。
  - `PresetControl.Replay`：
    - `_seekTarget`（停止時的目標點，`ReplayStartPlan`）與 `_seekVersion`（每次 seek 加一，啟動完成後比對，不是最新的就不開始）。
    - seek 回呼：用 `ReplaySeek.PlanFor` 算出計畫。重播正在執行（含暫停）→ 立刻 `StartReplayAsync(plan, retry: true)`；否則只記下 `_seekTarget` 並更新視窗。
    - `PlayReplay`：暫停中 → `Resume`；否則用 `_seekTarget`（沒有時從頭）開始。
    - `StartReplayAsync(ReplayStartPlan plan, bool retry)`：最上層型別的實例 `SupportsReplayStartAtSegment` 為 true 時，用最上層預設、`ReplayLaunchMode.RootSeek`（`plan.Start` 為 null 時 `FromStart`）；否則 `plan.Start` 不為 null 時走舊路徑（單獨預設、`Standalone`），為 null 時 `FromStart`。日誌照舊寫「重播：起點「…」」，加上目標點。
    - 「重複上場」用上一次的計畫。
  - `ReplayListForm`：「起點」選單改用 `ReplayChapters`（同樣的縮排）；回傳 `SelectedPlan`（`ReplayStartPlan`）取代 `SelectedStart`。
- [ ] **Step 1: 寫失敗的測試**：`TimeAt_And_XAt_RoundTrip`、`TimeAt_ClampsOutside`。
- [ ] **Step 2～3: 實作並通過測試。**
- [ ] **Step 4: 手動檢查清單**（寫進 TC-PORT-TODO，給使用者實測）：連續快速拖曳只開一場；停止時選選單只移游標；播放中選小機制會重開並在前 5 秒停；▶ 在暫停時是繼續。
- [ ] **Step 5: 提交**：`重播浮動視窗：整場進度條、點與拖曳跳轉、段落與小機制兩層選單`

### Task 11: 文件

**Files:**
- Modify: `docs/使用說明/07-重播.md`、`docs/開發說明/05-重播-記錄.md`、`docs/開發說明/06-重播-播放.md`、`TC-PORT-TODO.md`

- [ ] **Step 1: 使用說明**：更新「從某個段落開始」「浮動視窗」（新的示意圖、拖曳、兩層選單、自動暫停、▶ 的行為）、「什麼時候停」（一律到紀錄結尾；絕 亞歷山大殲滅戰等尚未支援的照舊）、「和當時不同的地方」（前導段、被略過段落的效果不會出現、極限技充能、暫停時讀條照常播完）。
- [ ] **Step 2: 開發說明**：`05` 的 `J` 行新欄位；`06` 的段落閘門、目前段落、啟動模式、時間軸過濾、`PrepareReplaySeek` 與各預設的稽核表（Task 8～9 已加的小節整理）、自動暫停、浮動視窗新版面。
- [ ] **Step 3: TC-PORT-TODO**：新增「重播跳轉」區塊與遊戲實測清單（下面 Task 12 Step 3 的每一項，狀態 🟡）。
- [ ] **Step 4: 提交**：`文件：重播跳轉`

### Task 12: 驗證與交給使用者實測

- [ ] **Step 1**：`dotnet build Simulant\Simulant.csproj -c Release`，預期 0 錯誤、0 警告。
- [ ] **Step 2**：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`，預期全部通過。
- [ ] **Step 3**：請使用者在 ACT 重新載入外掛後實測（建置輸出在這個工作樹的 `Simulant\bin\Release\`，要告訴使用者從這裡載入，或合併回 dev 再測，由使用者決定）：
  - `20261215-152611_1238_219977203.simrec`：選「樂園絕技」→ 按 ▶ → 播到光輪召喚的扇形，一直到紀錄結尾。
  - 同一檔選「四人分攤」→ 從樂園絕技開頭播，約第 60 秒自動暫停 → ▶ 繼續。
  - 拖曳進度條到 P1-3 中間，放開後游標停在那裡，▶ 開始，到點暫停。
  - 全程的紀錄從 P3 某一段開始，確認場地、首領、音樂正確。
  - 極 永恆黑暗殲滅戰的紀錄從中間一段開始。
  - 舊的單獨預設紀錄（例如 P1-3 罪壤斷）拖到中間，從頭播並暫停。
- [ ] **Step 4**：把實測結果更新到 TC-PORT-TODO，回報使用者。
