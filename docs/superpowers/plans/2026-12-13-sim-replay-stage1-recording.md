# 模擬重播 第一階段：記錄 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal：** 每場模擬自動在 `SimulantLogs\Replays\` 存一個重播檔，內容足以讓之後的階段重跑整場或其中一段；同時把機制亂數改成「每個段落各自一條」。

**Architecture：** 純邏輯（段落亂數、檔案格式、寫入器、檔案管理）放在不依賴遊戲的檔案，由單元測試涵蓋。遊戲端由 `SimReplayRecorder` 收集資料，透過靜態入口 `ReplayCapture`（和現有 `SimTrace` 同樣的模式）讓各處掛勾一行呼叫，不必穿過層層參數。寫檔在專用背景執行緒，任何錯誤只停止記錄。

**Tech Stack：** C# 7.3、.NET Framework 4.8、xUnit 2.9（測試專案以 `Compile Include` 連結純邏輯原始檔）。

**Spec：** `docs/superpowers/specs/2026-12-13-sim-replay-design.md`（本計畫只做其中「1. 記錄」與「2. 每段落各自的亂數」；重播、段落進入點、浮動視窗是之後的階段。）

## Global Constraints

- C# 7.3、.NET Framework 4.8；不新增套件。
- 完成條件：`dotnet build Simulant\Simulant.csproj -c Release` 0 錯誤 0 警告；`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` 全過。
- 介面、日誌、檔案內的文字一律臺灣繁體中文；**資料夾與檔名只用英數字**：`SimulantLogs\Replays\`、`yyyyMMdd-HHmmss_<區域編號>_<種子>.simrec`。
- 修改原作者程式的地方，註解標「繁中服分支」並寫原因。
- 重播檔不能出現角色名字；隊員一律用位子編號（`p0`～`p7`）。
- 記錄錯誤不能中斷模擬：只寫一則警告，停止本場記錄。
- 只保留最近 50 個重播檔。
- 軌跡每 0.1 秒一筆；所有時間用排程時間（`SimScheduler.ElapsedSeconds`，與日誌 `[節點] t=` 相同）。
- 測試專案只能連結不依賴遊戲記憶體或 WinForms 的檔案（見 `Simulant.Tests.csproj` 開頭註解）。
- 提交訊息結尾加 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。

## Review Focus

1. **快速連按「重複上場」，或停止後馬上開始：** 每一場都要有自己完整的檔案（以 `END` 行結尾），檔名不能重複。測試放在 Task 4（`UniquePath`），結束只寫一次放在 Task 5。
2. **磁碟寫不進去**（資料夾唯讀、檔案被占用）：模擬照常進行，只出現一則警告。測試放在 Task 4。
3. **寫檔太慢，佇列滿了：** 不能卡住排程執行緒，只停止記錄。測試放在 Task 4。
4. **文字欄位含 Tab、換行、反斜線**（機制失敗原因常有多行）：讀回來要和寫入時一字不差。測試放在 Task 3。
5. **同一個子預設被 `AdoptRuntime` 兩次**（`EmbedWithSavedOptions` 之後又 `Embed`）：段落的出現次數不能多算，否則亂數會錯開。測試放在 Task 1。

---

### Task 1：段落亂數的基礎元件（純邏輯）

**Files：**
- Create: `Simulant/Simulation/SegmentRandom.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（加 `<Compile Include="..\Simulant\Simulation\SegmentRandom.cs" Link="Linked\SegmentRandom.cs" />`）
- Test: `Simulant.Tests/SegmentRandomTests.cs`

**Interfaces（namespace `Simulant.Simulation`）：**
- Produces:
  - `internal static class SegmentSeeds`
    - `internal const int ExerciseStream = 0, OpeningStream = 1;`
    - `internal static int Derive(int sessionSeed, string segmentKey, int occurrence, int stream)`
  - `internal sealed class TracingRandom : Random`
    - `internal TracingRandom(int seed)`
    - `internal int Seed { get; }`、`internal long Draws { get; }`、`internal ulong Digest { get; }`
  - `internal sealed class SegmentStreams`
    - `internal string Key { get; }`、`internal int Occurrence { get; }`
    - `internal TracingRandom Exercise { get; }`、`internal Random Opening { get; }`
  - `internal sealed class SegmentRandomSource`
    - `internal SegmentRandomSource(int sessionSeed)`
    - `internal int SessionSeed { get; }`
    - `internal SegmentStreams Issue(object owner, string segmentKey)`
    - `internal IReadOnlyList<SegmentStreams> Issued { get; }`（依發出順序）

- [ ] **Step 1：寫會失敗的測試** `SegmentRandomTests`

```csharp
[Fact] public void Derive_is_pinned()
{
    const string key = "Simulant.Content.U7a.Presets.全程";
    Assert.Equal(577911453, SegmentSeeds.Derive(1366135771, key, 0, SegmentSeeds.ExerciseStream));
    Assert.Equal(1380318092, SegmentSeeds.Derive(1366135771, key, 0, SegmentSeeds.OpeningStream));
    Assert.Equal(1158732668, SegmentSeeds.Derive(1366135771, key, 1, SegmentSeeds.ExerciseStream));
}
[Fact] public void Derive_is_never_negative() // seeds 0、int.MaxValue、各種 key（含空字串）都 >= 0
[Fact] public void TracingRandom_returns_the_same_values_as_Random()
{   // 同一個種子，依序呼叫 Next()、Next(10)、Next(-5, 5)、NextDouble()、NextBytes(new byte[3])，
    // 每個結果都和 new Random(seed) 相同；Draws == 5。
}
[Fact] public void TracingRandom_digest_depends_on_the_draw_sequence()
{   // 同種子、同呼叫序列 → Digest 相同；多抽一次或改成另一個方法 → Digest 不同。
}
[Fact] public void Issue_counts_occurrences_per_key()
{   var source = new SegmentRandomSource(42);
    Assert.Equal(0, source.Issue(new object(), "A").Occurrence);
    Assert.Equal(1, source.Issue(new object(), "A").Occurrence);
    Assert.Equal(0, source.Issue(new object(), "B").Occurrence);
    Assert.Equal(3, source.Issued.Count);
}
[Fact] public void Issue_returns_the_same_streams_for_the_same_owner() // Review Focus 5
{   var source = new SegmentRandomSource(42); var owner = new object();
    Assert.Same(source.Issue(owner, "A"), source.Issue(owner, "A"));
    Assert.Single(source.Issued);
}
[Fact] public void Streams_use_the_derived_seeds()
{   // Issue(owner, "A") 的 Exercise.Seed == Derive(42, "A", 0, ExerciseStream)；
    // Opening 和 new Random(Derive(42, "A", 0, OpeningStream)) 的第一個 Next() 相同。
}
```

- [ ] **Step 2：執行測試，確認失敗**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter FullyQualifiedName~SegmentRandomTests`
Expected: 編譯失敗，找不到 `SegmentSeeds`。

- [ ] **Step 3：實作 `Simulant/Simulation/SegmentRandom.cs`**

`Derive` 的演算法要固定，因為重播檔依賴它（改了就要升級重播檔格式版本）：

```csharp
uint h = 2166136261;
foreach (var c in segmentKey ?? string.Empty) { h ^= c; h *= 16777619; }
foreach (var v in new[] { sessionSeed, occurrence, stream })
    for (var i = 0; i < 4; i++) { h ^= (uint)(v >> (8 * i)) & 0xFF; h *= 16777619; }
return (int)(h & int.MaxValue);
```

- `TracingRandom` 覆寫 `Next()`、`Next(int)`、`Next(int,int)`、`NextDouble()`、`NextBytes(byte[])`：呼叫 base，累加 `Draws`，再把結果的位元組併進 FNV-1a 64 位元摘要（offset `14695981039346656037`、prime `1099511628211`；int 取 4 個位元組，double 取 `BitConverter.DoubleToInt64Bits` 的 8 個位元組，`NextBytes` 逐位元組併入）。
- 不覆寫 `Sample()`，避免重複計算。
- `SegmentRandomSource` 用 `Dictionary<object, SegmentStreams>`（參考相等）記住 owner，用 `Dictionary<string, int>` 計數；加鎖。
- 檔頭註解標「繁中服分支」，說明用途：段落重播需要每段亂數獨立。

- [ ] **Step 4：執行測試，確認通過**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter FullyQualifiedName~SegmentRandomTests`
Expected: 7 個測試全過。

- [ ] **Step 5：提交**

```bash
git add Simulant/Simulation/SegmentRandom.cs Simulant.Tests/SegmentRandomTests.cs Simulant.Tests/Simulant.Tests.csproj
git commit -m "段落亂數的基礎元件：種子導出、可追蹤的亂數、依段落發放"
```

---

### Task 2：預設與會話改用段落亂數

**Files：**
- Modify: `Simulant/Simulation/SimPresetBase.cs`
- Modify: `Simulant/Simulation/Runtime/SimSession.cs`
- Modify: 稽核找到的預設檔（`Simulant/Content/U7a/Presets/*.cs`、`Simulant/Content/NecronEx/Presets/*.cs`）

**Interfaces：**
- Consumes：Task 1 的 `SegmentRandomSource.Issue`、`SegmentStreams`。
- Produces（`SimPresetBase`）：
  - `internal SegmentRandomSource RandomSource { get; private set; }`
  - `internal SegmentStreams Segment { get; private set; }`
  - `internal string SegmentKey => GetType().FullName;`
  - `protected internal Random OpeningRandom { get; private set; }`
  - `internal void UseSegmentRandom(SegmentRandomSource source)`：`Segment = source.Issue(this, SegmentKey)`，接著設定 `Random = Segment.Exercise`、`OpeningRandom = Segment.Opening`。
- Produces（`SimSession`）：`internal SegmentRandomSource SegmentRandom { get; private set; }`（Task 5 用它寫摘要）。

- [ ] **Step 1：`SimPresetBase` 加入上面的成員**

修改 `AdoptRuntimeCore`：把 `Random = parent.Random;` 改成：
- `parent.RandomSource != null` 時呼叫 `UseSegmentRandom(parent.RandomSource)`。
- 否則保留原行為（`Random = parent.Random`）。

註解寫明原因：子段落改用自己的亂數，單獨重跑時點名才會和全程相同。

- [ ] **Step 2：把只在單獨執行時跑的抽籤改用 `OpeningRandom`**
  - `LoadOptionsFrom`：`option.ApplyTo(this, OpeningRandom ?? Random)`。串接時也走這裡，這樣選項的隨機值在兩條路徑都不會吃掉段落亂數。
  - `PlaceParty`：`destination(slot).Sample(OpeningRandom ?? Random)`。

- [ ] **Step 3：`SimSession.Start` 改用段落亂數**

保留 `var random = new Random(RandomSeed); _entityManager.BehaviorRandom = new Random(random.Next());`（隊員行為不變）。把 `_run.Random = random;` 換成：

```csharp
SegmentRandom = new SegmentRandomSource(RandomSeed);
_run.UseSegmentRandom(SegmentRandom);
```

結束時（`StopCore` 裡，在 `EndSimulation` 之前）把每個 `SegmentRandom.Issued` 寫一則追蹤到日誌檔：

`SimTrace.Write($"[段落亂數] {key} 第 {occurrence} 次：種子 {seed}，抽 {draws} 次，摘要 {digest:X16}")`

- [ ] **Step 4：稽核抽籤的路徑**

Run（在 `Simulant\` 底下）：`grep -rn "\bRandom\b" Content/U7a/Presets Content/NecronEx/Presets --include=*.cs`

逐一檢查每個呼叫點，依下面的規則分類：

| 呼叫點在哪裡 | 處理 |
|---|---|
| 只在單獨執行時跑的開場：`BuildTimeline` 裡 `PrepareParty`／`PrepareScene` 之後、`BeginExercise` 之前的程式、`InitialPartyPosition`、`PrepareBosses`、`PrepareAdditionalActors` | 改用 `OpeningRandom` |
| `PrepareExercise`、`BuildExercise`、時間軸節點、`BeforeMainTimeline` | 維持 `Random` |
| 子段落以 `EmbedInto` 串接時，`BeforeMainTimeline` 和 `BuildExercise` 的先後與單獨執行不同；若這類 `BeforeMainTimeline` 有抽籤 | 列入 `TC-PORT-TODO.md` 的已知差異 |

已知 `P4Full.BeforeMainTimeline` 有抽籤，但它以 `EmbedPhase` 串接，順序和單獨執行相同，不必改。

每一處改動都加「繁中服分支」註解。稽核結果（改了哪些、沒改哪些與原因）留到 Task 6 寫進 `docs/開發說明.md`。

- [ ] **Step 5：建置與測試**

Run: `dotnet build Simulant\Simulant.csproj -c Release` → Expected：0 錯誤、0 警告。
Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` → Expected：全過。

- [ ] **Step 6：提交**

```bash
git add -A Simulant/Simulation Simulant/Content
git commit -m "機制亂數改為每個段落各自一條（單獨開場與選項抽籤另用開場亂數）"
```

---

### Task 3：重播檔格式：行的組成、模型與讀取器（純邏輯）

**Files：**
- Create: `Simulant/SimReplay/SimReplayFormat.cs`（跳脫、數字格式、切行）
- Create: `Simulant/SimReplay/SimReplayLines.cs`（每種行的組成函式）
- Create: `Simulant/SimReplay/SimReplayRecord.cs`（讀回的模型）
- Create: `Simulant/SimReplay/SimReplayReader.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（連結以上四檔）
- Test: `Simulant.Tests/SimReplayFormatTests.cs`

**行的格式**（欄位以 Tab 分隔；第一欄是種類；時間 `t` 是排程秒數）：

| 種類 | 欄位 |
|---|---|
| 第一行 | `SIMREC`、`1`（格式版本） |
| `H` | key、value。key 有：`plugin`、`client`、`preset`（類別全名）、`presetName`、`territory`、`level`、`seed`、`self`（練習者位子 0 起算）、`demo`（0/1）、`partySize`、`latency`、`slidecast`、`behavior`、`started`（`yyyy-MM-dd HH:mm:ss`）、`file` |
| `O` | segmentKey、occurrence、property、raw、resolved |
| `S` | segmentKey、occurrence、exerciseSeed |
| `A` | t、segmentKey、occurrence、origin |
| `E` | t、ref、bnpcBaseId、bnpcNameId（敵人第一次出現） |
| `P` | t，接著每個位子一欄：`x,y,z,heading,hp,maxHp,alive` |
| `N` | t、ref、`x,y,z,heading,hp,maxHp,targetable` |
| `D`／`R` | t、slot（陣亡／復活，由取樣時存活旗標的變化得出） |
| `ST` | t、`+` 或 `-`、statusId、target、source、seconds、param |
| `EN` | t、boss、以逗號分隔的仇恨順序 |
| `AC` | t、actionId、animationTarget、`x,y,z`、hits（目標以 `;` 分隔，每個是 `ref=效果+效果`；效果是 `type.p0.p1.p2.p3.p4.value`，十進位） |
| `LB` | t、ref、level |
| `J` | t、name、`ok`／`warn`／`fatal`／`skip`、以逗號分隔的命中位子 |
| `RD` | segmentKey、occurrence、draws、digest（16 位十六進位大寫） |
| `END` | t、`completed`／`failed`／`error`／`stopped`、reason |

- **ref 的寫法：** `p<位子>`（隊員，0 起算）、`me`（不在小隊名單裡的本機角色，也就是示範模式下的本人）、`e<實體編號 X8>`（敵人）、`-`（沒有）。
- **數字：** 一律 InvariantCulture。座標、面向、秒數用 `0.####`；整數照原樣。

**Interfaces（namespace `Simulant.SimReplay`）：**
- Produces：
  - `internal static class SimReplayFormat`
    - `internal const string Magic = "SIMREC"; internal const int Version = 1;`
    - `string Escape(string)`：`\` → `\\`、Tab → `\t`、CR → `\r`、LF → `\n`；null 寫成空字串。
    - `string Unescape(string)`
    - `string Num(double)`
    - `string Join(string kind, params string[] fields)`：會跳脫每個欄位。
    - `string[] Split(string line)`：切開並還原跳脫。
  - `internal struct ActorSample { float X, Y, Z, Heading; uint Hp, MaxHp; bool Flag; }`
  - `internal struct EffectSample { byte Type, P0, P1, P2, P3, P4; ushort Value; }`
  - `internal static class SimReplayLines`：每個種類一個函式，回傳一行字串。
    - `Header()`、`HeaderEntry(key, value)`、`Option(...)`、`Segment(...)`、`Anchor(...)`、`Enemy(...)`
    - `Party(double t, IReadOnlyList<ActorSample>)`、`EnemySample(double t, string reference, ActorSample)`
    - `Death(t, slot)`、`Raise(t, slot)`
    - `Status(double t, bool adding, ushort statusId, string target, string source, float seconds, ushort param)`
    - `Enmity(double t, string boss, IReadOnlyList<string> order)`
    - `PlayerAction(double t, uint actionId, string animationTarget, Vector3 position, IReadOnlyList<KeyValuePair<string, IReadOnlyList<EffectSample>>> hits)`
    - `LimitBreak(t, reference, level)`
    - `Judgement(double t, string name, string outcome, IReadOnlyList<int> slots)`
    - `Digest(key, occurrence, draws, ulong digest)`、`End(double t, string result, string reason)`
  - `internal sealed class SimReplayRecord`：
    - `Version`、`Dictionary<string,string> Header`
    - 每個種類一個 `List<…>`，元素型別寫在同檔，欄位對應上表：`OptionEntry`、`SegmentEntry`、`AnchorEntry`、`EnemyEntry`、`PartyFrame`（`double T; ActorSample[] Members`）、`EnemyFrame`、`LifeEvent`（`bool Died`）、`StatusEvent`、`EnmityEvent`、`ActionEvent`、`LimitBreakEvent`、`JudgementEvent`、`DigestEntry`
    - `EndEntry End`（沒有 `END` 行時為 null，代表檔案不完整）
  - `internal static class SimReplayReader`：`SimReplayRecord Read(TextReader reader)`
    - 第一行不是 `SIMREC` 或版本不是 1：丟 `FormatException`，訊息含行號。
    - 不認得的種類略過（向前相容）。

- [ ] **Step 1：寫會失敗的測試** `SimReplayFormatTests`

```csharp
[Fact] public void Escape_round_trips_tabs_newlines_and_backslashes() // Review Focus 4
{   const string text = "原因：站錯\n判定時站位：MT (1.00, 2.00)\t\\尾";
    var line = SimReplayFormat.Join("J", "12.5", text);
    Assert.DoesNotContain("\n", line);
    Assert.Equal(new[] { "J", "12.5", text }, SimReplayFormat.Split(line));
}
[Fact] public void Numbers_use_invariant_culture()
{   // 把 CurrentCulture 暫時設為 de-DE：Num(1.5) == "1.5"、Num(100.12345) == "100.1235"
}
[Fact] public void Every_line_kind_round_trips_through_the_reader()
{   // 用 SimReplayLines 組出 Header、每種 H、O、S、A、E、P（8 人）、N、D、R、ST(+/-)、EN、
    // AC（兩個目標、其中一個兩個效果）、LB、J、RD、END，寫進 StringWriter，再用 SimReplayReader 讀回，
    // 逐一比對每個欄位（座標比對到 0.0001）。
}
[Fact] public void Missing_end_line_means_incomplete() // 沒有 END → record.End == null
[Fact] public void Wrong_magic_or_version_throws_with_line_number()
{   // "SIMREC\t2" → FormatException，訊息含「第 1 行」；"HELLO\t1" 同理
}
[Fact] public void Unknown_kinds_are_ignored() // 中間夾一行 "ZZ\t1\t2"，其他資料照常讀出
```

- [ ] **Step 2：執行測試，確認失敗**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter FullyQualifiedName~SimReplayFormatTests`
Expected: 編譯失敗，找不到 `SimReplayFormat`。

- [ ] **Step 3：實作四個檔案**

照上表與 Interfaces 實作。`SimReplayLines` 是格式唯一的來源，記錄器不能自己拼字串。

- [ ] **Step 4：執行測試，確認通過**

Run: 同 Step 2 → Expected：6 個測試全過。

- [ ] **Step 5：提交**

```bash
git add Simulant/SimReplay Simulant.Tests/SimReplayFormatTests.cs Simulant.Tests/Simulant.Tests.csproj
git commit -m "重播檔格式：各種行的組成、讀取器與模型"
```

---

### Task 4：重播檔寫入器與檔案管理（純邏輯）

**Files：**
- Create: `Simulant/SimReplay/SimReplayWriter.cs`
- Create: `Simulant/SimReplay/SimReplayFiles.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（連結兩檔）
- Test: `Simulant.Tests/SimReplayWriterTests.cs`

**Interfaces：**
- Produces：
  - `internal sealed class SimReplayWriter : IDisposable`
    - `internal SimReplayWriter(Func<TextWriter> open, Action<string> reportFailure, int capacity = 200000)`：建構時啟動背景執行緒，名稱 `"Simulant replay writer"`。第一次寫入時才呼叫 `open`。
    - `internal bool Failed { get; }`
    - `internal void Write(string line)`：絕不阻塞、絕不丟例外。佇列滿了、`open` 失敗或寫入失敗時，設 `Failed`、清空佇列、`reportFailure` 只呼叫一次，之後的行全部丟棄。
    - `internal bool Complete(int timeoutMilliseconds)`：寫完剩下的行，Flush 並關檔；逾時回傳 false。可以重複呼叫。
  - `internal static class SimReplayFiles`
    - `internal const string FolderName = "Replays"; internal const string Extension = ".simrec"; internal const int Keep = 50;`
    - `string FileName(DateTime startedAt, int territoryId, int seed)` → `"20261213-111336_1238_1366135771.simrec"`
    - `string UniquePath(string directory, string fileName)`：已有同名檔時，在副檔名前加 `_2`、`_3`……
    - `int Prune(string directory, int keep)`：只看 `*.simrec`，依檔名排序，刪掉最舊的直到剩 `keep` 個。單一檔案刪除失敗就略過。回傳刪除數。

- [ ] **Step 1：寫會失敗的測試** `SimReplayWriterTests`（暫存資料夾用 `Path.GetTempPath()` 底下的新資料夾，測完刪除）

```csharp
[Fact] public void Lines_are_written_in_order_as_utf8_with_bom()
// open 回傳 new StreamWriter(path, false, new UTF8Encoding(true))；Write 三行 → Complete(5000) == true
// → 檔案前 3 個位元組是 EF BB BF，內容三行依序相同。
[Fact] public void Open_failure_reports_once_and_never_throws() // Review Focus 2
// open 丟 IOException；Write 呼叫 10 次都不丟例外；Complete 後 Failed == true，reportFailure 恰好被呼叫 1 次。
[Fact] public void A_full_queue_does_not_block_the_caller() // Review Focus 3
// open 回傳一個在 ManualResetEvent 放行前永遠卡住 Write 的 TextWriter；capacity = 3；
// 連續 Write 100 行，總耗時 < 500 ms；Failed == true；reportFailure 1 次；最後放行並 Complete。
[Fact] public void FileName_uses_ascii_only()
// FileName(new DateTime(2026,12,13,11,13,36), 1238, 1366135771) == "20261213-111336_1238_1366135771.simrec"，
// 而且每個字元都 < 128。
[Fact] public void UniquePath_appends_a_counter_when_the_file_exists() // Review Focus 1
// 先建立 a.simrec 和 a_2.simrec → UniquePath(dir, "a.simrec") 結尾是 "a_3.simrec"
[Fact] public void Prune_keeps_the_newest_by_name_and_ignores_other_files()
// 建立 5 個 .simrec（檔名時間遞增）和 1 個 notes.txt；Prune(dir, 2) == 3；
// 剩下最新的兩個 .simrec 和 notes.txt。
```

- [ ] **Step 2：執行測試，確認失敗**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter FullyQualifiedName~SimReplayWriterTests`
Expected: 編譯失敗。

- [ ] **Step 3：實作兩個檔案**

寫入器仿照 `Simulant/Core/Logging/FileLog.cs`：用 `BlockingCollection<string>` 加入時呼叫 `TryAdd`（不帶逾時），由背景執行緒寫檔。

- [ ] **Step 4：執行測試，確認通過**

Run: 同 Step 2 → Expected：6 個測試全過。

- [ ] **Step 5：提交**

```bash
git add Simulant/SimReplay/SimReplayWriter.cs Simulant/SimReplay/SimReplayFiles.cs Simulant.Tests/SimReplayWriterTests.cs Simulant.Tests/Simulant.Tests.csproj
git commit -m "重播檔寫入器（背景寫檔、失敗只停記錄）與檔名、保留數量管理"
```

---

### Task 5：記錄器與各處掛勾（遊戲端）

**Files：**
- Create: `Simulant/SimReplay/SimReplayRecorder.cs`（含 `ReplayCapture`）
- Modify:
  - `Simulant/Core/Logging/PluginHost.FileLog.cs`（`internal string ResolveReplayDirectory() => Path.Combine(ResolveLogDirectory(), SimReplayFiles.FolderName);`）
  - `Simulant/Simulation/Runtime/SimSession.cs`
  - `Simulant/Simulation/SimPresetBase.cs`
  - `Simulant/Simulation/Mechanics/SimMechanic.cs`
  - `Simulant/Simulation/Runtime/SimEntityManager.Actions.cs`
  - `Simulant/Simulation/Runtime/SimEntityManager.LimitBreak.cs`
  - `Simulant/Simulation/Runtime/SimActorBehaviorController.Enmity.cs`
  - `Simulant/Simulation/Runtime/SimActor.cs`
  - `Simulant/Simulation/SimScene.cs`

**Interfaces：**
- Consumes：Task 2 的 `SimPresetBase.Segment`、`SegmentKey`、`SimSession.SegmentRandom`；Task 3 的 `SimReplayLines`、`ActorSample`、`EffectSample`；Task 4 的 `SimReplayWriter`、`SimReplayFiles`。
- Produces：
  - `internal static class ReplayCapture`
    - `internal static SimReplayRecorder Current { get; }`（volatile）
    - `Attach(SimReplayRecorder)`、`Detach(SimReplayRecorder)`（只在是同一個時才清掉）
  - `internal sealed class SimReplayRecorder`
    - `internal SimReplayRecorder(SimReplayWriter writer, Func<double> clock, string fileName, Action<string> reportFailure)`：建構時寫第一行 `Header()`
    - `internal string FileName { get; }`
    - `Header(string key, string value)`
    - `Option(SimPresetBase run, string property, string raw, string resolved)`
    - `Segment(SegmentStreams streams)`
    - `Anchor(SimPresetBase run, double origin)`
    - `BeginSampling(SimScheduler scheduler, SimPresetBase run)`
    - `Status(bool adding, ushort statusId, Character target, Character source, float seconds, ushort param)`
    - `Enmity(SimActor boss, IReadOnlyList<SimActor> order)`
    - `PlayerAction(uint actionId, Character animationTarget, Vector3 position, IReadOnlyList<(Character Target, List<ActionEffect> Effects)> hits)`
    - `LimitBreak(SimActor actor, int level)`
    - `Judgement(string name, MechanicResult result)`
    - `End(string result, string reason, IEnumerable<SegmentStreams> issued)`：寫 `RD` 與 `END`，`Complete(3000)`，只有第一次呼叫有效。
  - `SimPresetBase` 新增（在泛型子類別覆寫）：
    - `internal virtual int ReplaySelf => -1;` → 覆寫成 `IsSolo ? 0 : Self`
    - `internal virtual bool ReplayDemo => false;` → 覆寫成 `IsDemo`
    - `internal virtual IReadOnlyList<SimActor> ReplayParty => Array.Empty<SimActor>();` → 覆寫成 `Scene?.Party`
    - `internal virtual SimActor ReplayLocalPlayer => null;` → 覆寫成 `Scene?.LocalPlayer`
    - `internal virtual IEnumerable<SimActor> ReplayEnemies => Enumerable.Empty<SimActor>();` → 覆寫成 `Scene.EntityManager.SnapshotActors()`，排除小隊成員、本機角色、`Scene.Helpers`
  - `SimActor` 新增 `internal uint BNpcBaseId { get; set; }`、`internal uint BNpcNameId { get; set; }`，由 `SimScene.SpawnEnemy` 填入。

- [ ] **Step 1：實作 `SimReplayRecorder` 與 `ReplayCapture`**
  - **ref 的解析：**
    - 在 `ReplayParty` 裡的人，用身分（`Entity.Identity`）比對，寫成 `p<索引>`。
    - `ReplayLocalPlayer` 若不在小隊裡，寫成 `me`。
    - 其他寫成 `e<Id:X8>`；第一次見到的敵人先寫一行 `E`。
    - **不得讀取或寫入任何角色名字。**
  - **取樣：** `BeginSampling` 用 `scheduler.ScheduleAfter(0.1, …, "記錄重播軌跡")` 自我重排。
    - 每次寫一行 `P`：`alive = actor.IsActive && actor.Entity.HP != 0`，非活動的角色寫 0。
    - 每個敵人寫一行 `N`：`Flag = Entity.IsTargetable`。
    - 存活旗標由 1 變 0 寫 `D`，由 0 變 1 寫 `R`。
  - **例外處理：** 所有公開方法外層 `try/catch`；例外只記一次警告（經建構時傳入的回報函式），然後停止記錄。
  - **時間：** 一律取自建構時的 `clock`。

- [ ] **Step 2：`SimSession` 掛勾**
  - **`Start`：**
    - 在 `_run.UseSegmentRandom` 之前（也就在 `_run.Prepare` 之前）：
      - `SimReplayFiles.Prune(dir, SimReplayFiles.Keep - 1)`（失敗忽略）。
      - 建立 `SimReplayWriter`：`open` 是 `Directory.CreateDirectory` 加上 `UniquePath` 加上 UTF-8 帶 BOM 的 `StreamWriter`；`reportFailure` 是 `_host.LogWarning("重播檔寫入失敗，本場停止記錄：" + 訊息)`。
      - 建立 recorder（`clock` 用 `() => _scheduler.ElapsedSeconds`，`reportFailure` 同上），`ReplayCapture.Attach`。
      - 這樣每個段落（包括根預設自己）的 `S` 行都由 `UseSegmentRandom` 的掛勾寫入，不另外補寫，不會重複。
    - `_run.Prepare` 之後，寫所有 `H`：`started` 用開始時間，`self`、`demo` 取自 `_run.ReplaySelf`、`_run.ReplayDemo`。
    - `_scheduler.Start()` 之前呼叫 `recorder.BeginSampling(_scheduler, _run)`。
    - 記一則 `_host.LogSim("本場重播檔：" + recorder.FileName)`。
  - **結束：**
    - `FinishTimeline` → `End("completed", "")`
    - `HandleFailure` → `End(error is SimMechanicFailedException ? "failed" : "error", reason)`
    - `StopCore` 開頭 → `End("stopped", "")`
    - 三處都在 `End` 之後 `ReplayCapture.Detach`。因為 `End` 只有第一次有效，`HandleFailure` 之後的 `StopCore` 不會覆蓋結果。

- [ ] **Step 3：其餘掛勾**（每處一行 `ReplayCapture.Current?.X(...)`，加「繁中服分支」註解）

| 位置 | 掛勾 |
|---|---|
| `SimPresetBase.LoadOptionsFrom` 的 `LogSim` 旁 | `Option(this, prop.Name, option.SerializeCurrentValue(), TypeDescriptor.GetConverter(prop.PropertyType).ConvertToInvariantString(optionValue))` |
| `SimPresetBase.Origin` | 改成有欄位的屬性，setter 裡呼叫 `Anchor(this, value)` |
| `SimPresetBase.UseSegmentRandom` | `Segment(Segment)` |
| `SimMechanic.PublishForGroup`，`SimTrace` 那一行旁 | 同樣排除 `MechanicGroup`：`Judgement(Name, result)`。outcome 對應：Skipped → `skip`、Success → `ok`、Fatal → `fatal`、其他 → `warn` |
| `SimEntityManager.SetStatus`（`actor.Entity.SetStatus` 之後） | `Status(true, …)` |
| `ForgetStatus` | `Status(false, …)`，不論 `CombatLog` 是否啟用 |
| `ResolveActionResults`（`uint actionId` 版本）開頭 | `source.Identity.Slot == 0` 時呼叫 `PlayerAction(actionId, animationTarget, positionOverride ?? source.Pos3D, hits)` |
| `UsePartyLimitBreak` 成功時 | `LimitBreak(actor, requiredLevel)` |
| `SimActorBehaviorController.Enmity.cs` 的 `state.EnmityOrder = enmityOrder;` 之後 | `Enmity(boss, enmityOrder)` |
| `SimScene.SpawnEnemy` 的就緒回呼裡 | 設定 `BNpcBaseId`、`BNpcNameId` |

- [ ] **Step 4：建置與測試**

Run: `dotnet build Simulant\Simulant.csproj -c Release` → Expected：0 錯誤、0 警告。
Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` → Expected：全過。

- [ ] **Step 5：提交**

```bash
git add -A Simulant/SimReplay Simulant/Simulation Simulant/Core/Logging/PluginHost.FileLog.cs
git commit -m "每場模擬自動記錄重播檔（軌跡、狀態、仇恨、練習者技能、判定、結果）"
```

---

### Task 6：文件與第一階段驗收

**Files：**
- Modify: `docs/使用說明.md`、`docs/開發說明.md`、`TC-PORT-TODO.md`

- [ ] **Step 1：更新文件**

- `使用說明.md`：
  - 重播檔是什麼、放在哪裡、保留 50 個。
  - 本版開始，同一個種子會和舊版結果不同。
  - 重播功能在後續版本提供。
- `開發說明.md`：
  - 段落亂數（三條：段落、開場、隊員行為）與 Task 2 稽核的結果。
  - 重播檔格式（Task 3 的表）與 ref 寫法。
  - `ReplayCapture` 掛勾的位置。
  - 格式版本的升級規則：改 `Derive` 或行格式就要升版本。
- `TC-PORT-TODO.md`：加「模擬重播」一節，列出四個階段與目前狀態、第一階段未實測項目。

- [ ] **Step 2：完整建置與測試**

Run: `dotnet build Simulant\Simulant.csproj -c Release` → Expected：0 錯誤、0 警告。
Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` → Expected：全過。

- [ ] **Step 3：提交**

```bash
git add docs/使用說明.md docs/開發說明.md TC-PORT-TODO.md
git commit -m "文件：模擬重播第一階段（記錄）與段落亂數"
```

- [ ] **Step 4：請使用者在遊戲裡實測，並回報下面幾項**

1. 一般模式跑一場絕 光暗未來殲滅戰全程（滅團也可以）：
   - `SimulantLogs\Replays\` 出現一個英數字檔名的 `.simrec`。
   - 最後一行是 `END`，結果和實際相符。
   - 插件日誌有「本場重播檔：…」。
2. 示範模式跑一場：`H	demo	1`，`P` 行裡練習者的位子有座標。
3. 用第 1 場的種子，單獨開一次「P1-3 罪壤斷」。對照兩份日誌檔的 `[段落亂數]` 行：`P13罪壤断` 第 0 次的種子要相同。
   - 抽籤次數與摘要相同，代表單獨與串接的抽籤一致；不同就回報，交給第三階段處理。
4. 跑一場極 永恆黑暗殲滅戰，檢查同上。
5. 開著模擬時把 `Replays` 資料夾設成唯讀，再開始一場：只出現一則警告，模擬照常進行。
