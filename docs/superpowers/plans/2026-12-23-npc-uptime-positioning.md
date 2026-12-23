# NPC 空檔走位與輸出站位 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 模擬隊員在沒有機制走位的空檔像實戰玩家一樣站位：坦克拉正北、近戰打身位、少甩遠程，騎士開翅膀時集合。

**Architecture:** 幾何與決策寫成不依賴遊戲記憶體的純函式（可單元測試），由 `SimActorBehaviorController` 在機制走位之外的空檔套用。首領拖動沿用現有的「跟隨一仇＋拉動篩選」，只在指定時段放行 NPC 坦克。翅膀由減傷紀錄（狀態 1176）推算開關時段，透過控制器的集合意圖執行。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit。

**Spec:** `docs/superpowers/specs/2026-12-23-npc-uptime-positioning-design.md`

## Global Constraints

- C# 7.3；0 錯誤、0 警告、測試全過才算完成。
- 座標 x 往東、y 往南；面向 0 是南、π/2 是東。正北＝y 較小。
- 介面、日誌、註解用臺灣繁體中文；改原作者的程式要標「繁中服分支（2026-12-23）」與原因；數值標〔自訂〕〔FF Logs〕〔推論〕等來源。
- 不做使用者開關。優先順序：機制走位（含停手、擊退、暫停、定身）＞ 翅膀集合 ＞ 拖動首領 ＞ 坦克正北 ＞ 近戰身位 ＞ 遠程站位與閒晃。
- 不改機制站位、到位時間、判定、首領扣血。例外只有：P3 152.23 之後的集合點、P2→P3 轉場走位、練習者的翅膀減傷。
- 改版前錄的重播（紀錄的 `behavior` 沒有 `uptime=1`）沿用舊的首領移動與減傷規則。
- 推送內容不可有本機絕對路徑、玩家名字、FF Logs 憑證。不要停掉或干擾 `.local/codex-qa`。
- 測試專案逐檔連結：新的純函式檔要在 `Simulant.Tests/Simulant.Tests.csproj` 加 `<Compile Include … Link="Linked\…" />`。
- 建置：`dotnet build Simulant\Simulant.csproj -c Release`；測試：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`。

## Review Focus

- 首領不停轉向（練習者繞著首領跑）：近戰 1 秒內不換位，不連續小碎步。→ Task 1
- 首領就站在坦克的目標點上，或首領與坦克位置重合：不得出現 NaN 或除以零。→ Task 1
- 全隊只剩一名近戰，或騎士已陣亡：左右分配與集合照常，不丟例外。→ Task 1、Task 6
- 舊重播檔沒有 `uptime`：讀成關閉，不拋錯。→ Task 3
- 一段翅膀跨 P2→P3：不收起再重開。→ Task 6

## 檔案

| 檔案 | 職責 |
|---|---|
| 新增 `Simulant/Simulation/Runtime/UptimeGeometry.cs` | 正北、身位、側後方、拖動目的地的純幾何與防抖 |
| 新增 `Simulant/Simulation/Runtime/PositionalActions.cs` | 技能編號 → 側面／背面；遠程攻擊條件 |
| 新增 `Simulant/Simulation/Runtime/WingGather.cs` | 翅膀時段推算、範圍判斷、集合點 |
| 新增 `Simulant/Simulation/Runtime/SimActorBehaviorController.Uptime.cs` | 把上面三者接到每位隊員 |
| 修改 `SimJobActions.cs`、`SimActorBehaviorController*.cs`、`SimActorBehaviorOptions.cs`、`SimSession.cs`、`ReplayPlayback.cs` | 循環、呼叫點、重播旗標 |
| 修改 U7a `U7aPreset.Damage.cs`、`U7aPreset.Incoming.cs`、`P3Full.cs`、`P4Full.cs`、`P32启示.cs`、`FullRun.cs`、`P3Schedule.cs`、`P4Schedule.cs` | 拖動時段、翅膀 |
| 修改 U5a `TeaPreset.Incoming.cs`；`PaladinActions.cs` | 絕亞翅膀；練習者開翅膀 |

---

### Task 1: 站位幾何

**Files:** Create `Simulant/Simulation/Runtime/UptimeGeometry.cs`、`Simulant.Tests/UptimeGeometryTests.cs`；Modify `Simulant.Tests/Simulant.Tests.csproj`

**Interfaces — Produces**（`namespace Simulant.Simulation.Runtime`）:
```csharp
internal enum AttackSide { None, Flank, Rear }
internal static class UptimeGeometry
{
    internal const float FollowOffset = 2.5f;        // 同 BossStopOffset
    internal const float StandOffset = 2f;           // 碰撞圈外 2 米，小於 FollowOffset，首領不會被帶走
    internal const double DragDeadZone = 1;          // 〔自訂〕
    internal static Vector2 North(Vector2 boss, float hitbox);
    // left：站在首領自己的左手邊（面向＋90 度那一側）。None 為 ±135 度，Flank ±120 度，Rear ±150 度。
    internal static Vector2 Melee(Vector2 boss, double bossHeading, float hitbox, bool left, AttackSide side);
    internal static bool InSide(Vector2 point, Vector2 boss, double bossHeading, AttackSide side); // None：不在正面 90 度就算對
    internal static bool InFront(Vector2 point, Vector2 boss, double bossHeading);                 // 正面 90 度
    internal static bool IsLeft(Vector2 point, Vector2 boss, double bossHeading);
    // 首領離場中 DragDeadZone 以內傳回 false。tank 在「首領→場中」延長線上、過場中 hitbox＋FollowOffset。
    internal static bool TryDragSpot(Vector2 boss, Vector2 center, float hitbox, out Vector2 tank);
    // 從 from 繞首領到 to，不穿過正面 90 度；直線不經過正面時傳回只有 to 的一點。
    internal static IReadOnlyList<Vector2> RouteAround(Vector2 from, Vector2 to, Vector2 boss, double bossHeading, float hitbox);
}
internal struct SideDebounce { internal bool ShouldMove(bool inPlace, double now); } // 連續不在位滿 1 秒〔自訂〕才傳回 true
```

- [ ] **Step 1: 寫失敗的測試**（首領 (100,100)、碰撞半徑 5；容差 0.01）
```csharp
[Fact] public void North_is_seven_metres_up() => Near(new Vector2(100, 93), UptimeGeometry.North(Boss, 5));
[Fact] public void North_does_not_make_boss_chase() => Assert.True(UptimeGeometry.StandOffset < UptimeGeometry.FollowOffset);

// 首領面北（π）時背後是南；左右對稱且都在正確身位
[Theory]
[InlineData(AttackSide.Rear)] [InlineData(AttackSide.Flank)]
public void Melee_spots_match_side_and_mirror(AttackSide side) {
    foreach (var heading in new[] { 0.0, Math.PI / 2, Math.PI, -2.0 }) {
        var l = UptimeGeometry.Melee(Boss, heading, 5, true, side);
        var r = UptimeGeometry.Melee(Boss, heading, 5, false, side);
        Assert.True(UptimeGeometry.InSide(l, Boss, heading, side));
        Assert.True(UptimeGeometry.InSide(r, Boss, heading, side));
        Assert.True(UptimeGeometry.IsLeft(l, Boss, heading));
        Assert.False(UptimeGeometry.IsLeft(r, Boss, heading));
        Assert.Equal(7, Vector2.Distance(l, Boss), 2);
    }
}
[Fact] public void Front_is_not_flank_or_rear()  // 面北，站正北
{ Assert.True(UptimeGeometry.InFront(new Vector2(100, 93), Boss, Math.PI));
  Assert.False(UptimeGeometry.InSide(new Vector2(100, 93), Boss, Math.PI, AttackSide.Flank)); }

[Theory] // 首領在北 10 米：坦克在場中以南 7.5；在南 10 米：以北 7.5
[InlineData(90, 107.5)] [InlineData(110, 92.5)]
public void Drag_spot_is_across_centre(float bossY, float tankY) {
    Assert.True(UptimeGeometry.TryDragSpot(new Vector2(100, bossY), Center, 5, out var tank));
    Near(new Vector2(100, tankY), tank);
}
[Fact] public void No_drag_at_centre() { Assert.False(UptimeGeometry.TryDragSpot(new Vector2(100, 100.9f), Center, 5, out _));
  Assert.False(UptimeGeometry.TryDragSpot(Center, Center, 5, out _)); }

[Fact] public void Route_from_left_to_right_goes_behind() {
    var from = UptimeGeometry.Melee(Boss, Math.PI, 5, true, AttackSide.Flank);
    var to = UptimeGeometry.Melee(Boss, Math.PI, 5, false, AttackSide.Flank);
    var route = UptimeGeometry.RouteAround(from, to, Boss, Math.PI, 5);
    Assert.All(route, p => Assert.False(UptimeGeometry.InFront(p, Boss, Math.PI)));
    Near(to, route.Last());
}
[Fact] public void Coincident_points_are_finite() {
    var p = UptimeGeometry.RouteAround(Boss, Boss, Boss, 0, 5).Last();
    Assert.False(float.IsNaN(p.X) || float.IsNaN(p.Y));
}
[Fact] public void Debounce_needs_one_continuous_second() {
    var d = new SideDebounce();
    Assert.False(d.ShouldMove(false, 10)); Assert.False(d.ShouldMove(false, 10.9));
    Assert.False(d.ShouldMove(true, 10.95)); Assert.False(d.ShouldMove(false, 11));
    Assert.False(d.ShouldMove(false, 11.9)); Assert.True(d.ShouldMove(false, 12.05));
}
```
- [ ] **Step 2:** 加連結後執行測試，預期編譯失敗（找不到 `UptimeGeometry`）。
- [ ] **Step 3:** 實作，角度用 `Maths.Polar`、`HeadingTo`、`AngleBetween`。身位界線與 `PlayerActionRules.GetPositional` 相同（正面、背面各 90 度）。
- [ ] **Step 4:** 測試全過。
- [ ] **Step 5:** Commit「NPC 站位：正北、身位與拖動目的地的幾何」。

### Task 2: 身位技能與遠程攻擊條件

**Files:** Create `PositionalActions.cs`（同目錄）、`Simulant.Tests/PositionalActionsTests.cs`；Modify `SimJobActions.cs`、`SimActorBehaviorController.cs`（`UpdateAction`）、測試 csproj

**Interfaces — Produces:**
```csharp
internal static class PositionalActions
{
    internal static AttackSide SideOf(uint actionId);
    internal const double DistantAfterSeconds = 2.5;  // 〔自訂〕約一個技能循環
    // outsideSince：離開近戰範圍的時刻；stayUntil：目前走位要求留在外面到何時（沒有時為 now）
    internal static bool UseDistant(double now, double outsideSince, double stayUntil, bool returning);
}
```
`State` 新增 `double OutsideMeleeSince`（在範圍內時為 `double.PositiveInfinity`）。

- [ ] **Step 1: 寫失敗的測試**
```csharp
[Theory] // 〔遊戲資料〕繁中服 ActionTransient，2026-12-23
[InlineData(56, AttackSide.Flank)] [InlineData(66, AttackSide.Rear)]
[InlineData(3554, AttackSide.Flank)] [InlineData(88, AttackSide.Rear)] [InlineData(3556, AttackSide.Rear)]
[InlineData(2255, AttackSide.Rear)] [InlineData(3563, AttackSide.Flank)]
[InlineData(7481, AttackSide.Rear)] [InlineData(7482, AttackSide.Flank)]
[InlineData(24382, AttackSide.Flank)] [InlineData(24383, AttackSide.Rear)]
[InlineData(34610, AttackSide.Flank)] [InlineData(34612, AttackSide.Rear)]
[InlineData(75, AttackSide.None)] [InlineData(0, AttackSide.None)]
public void Side_table(uint id, AttackSide side) => Assert.Equal(side, PositionalActions.SideOf(id));

[Theory]
[InlineData(10, 7.4, 13, false, true)]
[InlineData(10, 7.6, 13, false, false)]  // 才離開 2.4 秒
[InlineData(10, 7.0, 12.4, false, false)] // 只再待 2.4 秒
[InlineData(10, 5.0, 20, true, false)]   // 正在跑回去
public void Distant_rule(double now, double since, double stay, bool returning, bool expected)
    => Assert.Equal(expected, PositionalActions.UseDistant(now, since, stay, returning));
```
- [ ] **Step 2:** 執行，預期編譯失敗。
- [ ] **Step 3:** 實作兩個函式。`SimJobActions` 的循環改為：
  武僧 `53,54,56,74,61,66`；龍騎 `75,78,84,3554,75,87,88,3556`；忍者 `2240,2242,2255,2240,2242,3563`；武士 `7477,7478,7481,7477,7479,7482`；奪魂 `24373,24374,24375,24382,24383`；毒蛇不變。
- [ ] **Step 4:** 改 `UpdateAction`：近戰的 `distance` 再減 `actor.Entity.HitboxRadius`；超過 3 米時 `UseDistant` 為 false 就直接 return（不更新 `NextAction`）。`stayUntil` 取 `state.Move?.HoldUntil ?? now`，`returning` 為 `state.Move?.ReturnToMelee == true` 或中途停留點階段（`StageFirst && Point == 0`）。重播驅動角色沒有 `Move`，`stayUntil` 用 `double.PositiveInfinity`、`returning` 用 false。
- [ ] **Step 5:** 建置與測試全過；Commit「NPC 近戰：循環加入身位技，少甩遠程攻擊」。

### Task 3: 重播旗標

**Files:** Modify `SimActorBehaviorOptions.cs`、`SimSession.cs`（`behavior` 標頭）、`ReplayPlayback.cs`（`Behavior`）；Test `Simulant.Tests/UptimeReplayFlagTests.cs`

**Interfaces — Produces:** `internal bool SimActorBehaviorOptions.UptimePositioning { get; set; } = true;`（internal，不進設定檔）；`internal static bool SimActorBehaviorOptions.ParseUptime(string behaviorHeader)`。預設讀取 `Scene.EntityManager.PlayerBehavior.UptimePositioning`。

- [ ] **Step 1: 寫失敗的測試**
```csharp
[Theory]
[InlineData("attack=True;idleRadius=3;routeAngle=30;delayArrival=True", false)] // 舊檔
[InlineData("attack=True;uptime=1", true)] [InlineData("uptime=0", false)]
[InlineData("", false)] [InlineData(null, false)] [InlineData("uptime", false)]
public void Reads_flag(string header, bool expected) => Assert.Equal(expected, SimActorBehaviorOptions.ParseUptime(header));
[Fact] public void Live_default_is_on() => Assert.True(new SimActorBehaviorOptions().UptimePositioning);
```
- [ ] **Step 2:** 執行，預期編譯失敗。
- [ ] **Step 3:** 實作；標頭尾端加 `;uptime=1`（依旗標 1／0）；`ReplayPlayback.Behavior` 在空標頭提早返回**之前**設 `options.UptimePositioning = ParseUptime(text)`。
- [ ] **Step 4:** 測試全過，含既有重播測試；Commit「重播檔記錄 NPC 走位版本，舊檔沿用舊規則」。

### Task 4: 控制器套用站位

**Files:** Create `SimActorBehaviorController.Uptime.cs`；Modify `SimActorBehaviorController.cs`（`TickState`、`UpdateIdle`）、`…Movement.cs`（`UpdateMeleeReturn`、`MoveForMechanic` 的中途停留點）、`SimSession.cs`、`ConfigurationForm.cs`（空閒走動半徑的說明）

**Interfaces — Consumes:** Task 1、2、3。
**Produces:** `internal Func<(bool Melee, Vector2 Pos)?> PracticePlayer { get; set; }`（練習者是近戰 DPS 且活著時有值，由 `SimSession` 設定；示範模式為 null）；`private bool UpdateUptime(State state, double now)`，傳回 true 表示這次由它管理走位。

- [ ] **Step 1:** 在 `UpdateMeleeReturn` 之前呼叫 `UpdateUptime`；它傳回 true 時不執行 `UpdateMeleeReturn` 與 `UpdateIdle`。只在 `targetable`、`AttackTarget`、不在停手時段、`UptimePositioning`、`state.Move == null`、不是 `ManualMovement`、沒在讀條時建立計畫。建立的 `MovePlan` 設 `Immediate = true, ReturnToMelee = true, HoldUntil = now`（沿用 HoldStill 與不可選中時的取消），`Anchor` 設為目的地。
- [ ] **Step 2:** 角色規則：
  - 坦克且為 `_bossStates[_target].Target`：站 `North`；離目標點 0.5 米內不動。
  - 其他坦克：`Melee(…, None)`，選離自己近的一側。
  - 近戰 DPS：下一招 `SideOf(Loop[ActionIndex])` 決定位置。依 `_states` 加入順序，第一位左、第二位右；有 `PracticePlayer` 時站他的另一側；只剩一名時選近側。首領轉動造成的不在位經 `SideDebounce`；換招造成的換位不經防抖。
  - 遠程、補師：`InFront` 且離碰撞圈 8 米內〔自訂〕時，移到同距離、最近的 ±60 度方向，與其他隊員至少 2 米；其他情況不管理走位。
  - 目的地不通過 `IdleAreaFilter` 時維持原位並傳回 true。路線用 `RouteAround`。
- [ ] **Step 3:** 法師與補師（`Actions.Caster`）戰鬥中不閒晃；遠程物理照舊。無目標或不可選中時照舊閒晃。
- [ ] **Step 4:** `MoveForMechanic` 的中途停留點對近戰 DPS 改用自己那一側的 `Melee(…)`；只有既有的時間條件（`+1.6`、`+1`）仍成立才用，否則退回原本的停留點。
- [ ] **Step 5:** 列出所有在執行時讀取首領面向的機制：`grep -rnE "\.(Heading|PandoraHeading)" Simulant/Content/U7a Simulant/Content/U5a Simulant/Content/U6a Simulant/Content/U7b`。逐一確認「一仇坦克在正北」不改變其站位關係；會改變的，在該預設於讀取前以 `MoveForMechanic` 指定坦克原本的位置。結果寫進 `docs/開發說明/03-撰寫預設.md` 新的一節「NPC 空檔站位」。
- [ ] **Step 6:** 建置、測試、`python tools/offline/presets/run.py` 全過；Commit「NPC 空檔：坦克站正北、近戰打身位、減少閒晃」。

### Task 5: 拖動首領（絕 光暗未來殲滅戰）

**Files:** Modify `P3Schedule.cs`、`P4Schedule.cs`、`U7aPreset.Damage.cs`、`P3Full.cs`、`P4Full.cs`、`P32启示.cs`；Test `Simulant.Tests/NpcPullWindowTests.cs`

**Interfaces — Produces:** `internal static bool P3Schedule.NpcPulls(double windowStart)`、`P4Schedule.NpcPulls(double windowStart)`；`protected void FollowTank(SimActor boss, bool npcMayPull = false)`。

- [ ] **Step 1: 寫失敗的測試**
```csharp
[Fact] public void Only_three_windows_let_npcs_pull() {
    Assert.Equal(new[] { 152.23, 161.53 }, P3Schedule.MovableWindows.Select(w => w.Start).Where(P3Schedule.NpcPulls));
    Assert.Equal(new[] { 22.79 }, P4Schedule.ShivaMovableWindows.Select(w => w.Start).Where(P4Schedule.NpcPulls));
}
```
- [ ] **Step 2:** 執行，預期編譯失敗；實作兩個函式，註解附設計文件的場數表。
- [ ] **Step 3:** `FollowTank` 的篩選改為：練習者本人（非示範）照舊；或 `npcMayPull && UptimePositioning`。P3Full、P4Full 的時段迴圈傳入 `NpcPulls(window.Start)`。P1 不傳。
- [ ] **Step 4:** P3Full 在 158.73：一仇是模擬坦克、`UptimePositioning` 且 `TryDragSpot(首領位置, Center, …)` 成立時，`MoveForMechanic` 到該點，161.4 到位、停到 162.68。
- [ ] **Step 5:** `P32启示`：43.96 秒（脈衝星震波讀條、首領停下）時，若首領離 `_dance` 超過 0.5 米且 `UptimePositioning`，以 `AfterFinalStack(Scene.Oracle.Pos)` 重新 `MoveAll`，到位 45.2、停到 49.1。沒有移動時不重發。
- [ ] **Step 6:** 三個時段開始與結束各寫一行 `_host.LogVerbose`：`[拖動] {階段} {開始|結束} 首領 (x, y)，一仇 {位置代號}`。
- [ ] **Step 7:** 建置、測試、離線預設檢查全過；Commit「絕伊甸：NPC 坦克在實戰時段拖動首領」。

### Task 6: 翅膀的純函式

**Files:** Create `WingGather.cs`（Runtime 目錄）、`Simulant.Tests/WingGatherTests.cs`；Modify 測試 csproj

**Interfaces — Produces:**
```csharp
internal static class WingGather
{
    internal const ushort AllyStatus = 1176, PaladinStatus = 1175;
    internal const uint Action = 7385;
    internal const double LeadSeconds = 3;     // 〔自訂〕
    internal const double MergeGap = 4;        // 紀錄裡同一次翅膀每約 3～3.8 秒刷新一次
    internal const double CloseAfterLast = 1;  // 〔推論〕最後一次刷新後約 1 秒收起
    // times：同一階段、同一騎士的 1176 時間（可重複、不必排序）
    // continues：下一階段 0.5 秒內就有 1176，最後一段延續到 phaseEnd
    internal static IReadOnlyList<(double Open, double Close)> Episodes(IEnumerable<double> times, bool continues = false, double phaseEnd = 0);
    internal static bool Covers(Vector2 member, Vector2 paladin, double paladinHeading, float range); // 背後 120 度
    // 離騎士 2～5 米、偏離正後方 40 度以內，彼此至少 1 米；index 0～6
    internal static Vector2 Spot(int index, int count, Vector2 paladin, double paladinHeading);
}
```
- [ ] **Step 1: 寫失敗的測試**
```csharp
[Fact] public void P2_chain_merges_and_reaches_next_phase() {
    var e = WingGather.Episodes(new[] { 81.79, 81.79, 257.88, 261.66, 264.63 }, true, 267.59);
    Assert.Equal(2, e.Count);
    Assert.Equal((81.79, 82.79), (e[0].Open, Math.Round(e[0].Close, 2)));
    Assert.Equal((257.88, 267.59), (e[1].Open, e[1].Close));
}
[Fact] public void P3_chain() { var e = WingGather.Episodes(new[] { 6.22, 0, 0.22, 3.20 });
    Assert.Single(e); Assert.Equal(0, e[0].Open); Assert.Equal(7.22, e[0].Close, 2); }
[Fact] public void Empty_is_empty() => Assert.Empty(WingGather.Episodes(new double[0]));

[Fact] public void All_spots_are_covered_and_apart() {
    for (var count = 1; count <= 7; count++) foreach (var h in new[] { 0.0, 1.3, Math.PI }) {
        var s = Enumerable.Range(0, count).Select(i => WingGather.Spot(i, count, Center, h)).ToArray();
        Assert.All(s, p => { Assert.True(WingGather.Covers(p, Center, h, 8)); Assert.InRange(Vector2.Distance(p, Center), 2, 5); });
        for (var i = 0; i < count; i++) for (var j = 0; j < i; j++) Assert.True(Vector2.Distance(s[i], s[j]) >= 1);
    }
}
[Fact] public void Front_is_not_covered() => Assert.False(WingGather.Covers(Center + new Vector2(0, 3), Center, 0, 8)); // 面南，人在南
```
- [ ] **Step 2:** 執行，預期編譯失敗；實作；測試全過。範圍判斷與 `ActionArea.Cone(range, 120)` 同界線。
- [ ] **Step 3:** Commit「翅膀：時段推算、範圍與集合點」。

### Task 7: 控制器的集合意圖與練習者開翅膀

**Files:** Modify `SimActorBehaviorController.Uptime.cs`、`SimActorBehaviorController.cs`（`TickState`、`QueueTick`）、`SimEntityManager.cs`、`PaladinActions.cs`

**Interfaces — Consumes:** `WingGather.Spot`。
**Produces**（控制器與 `SimEntityManager` 同名轉呼叫）:
```csharp
internal void BeginGather(object owner, Func<(Vector2 Pos, double Heading)?> paladin, SimActor paladinActor, double until); // paladinActor：模擬騎士，練習者開時為 null
internal void EndGather(object owner);
```
- [ ] **Step 1:** `TickState` 在「不在戰鬥就返回」之前處理集合：沒有機制 `Move`（閒晃與回近戰的計畫可取消）、不在停手時段、非重播驅動的隊員走到 `Spot`。`paladin` 傳回 null 或到 `until` 時自動結束。`_target` 可選中時，其一仇坦克不參加。`QueueTick` 的條件加入「集合進行中」。
- [ ] **Step 2:** `paladinActor` 在集合期間（翅膀開著時）不移動、不轉向、不出手；提前集合的 3 秒內仍可出手，但不換位。集合中的其他人照常出手（依 Task 2 的距離規則）。
- [ ] **Step 3:** `PaladinActions`：狀態 1175 上到練習者時 `BeginGather(this, 練習者的位置與面向, null, now + 18)`；到期、移除或 `_武装戍卫` 中斷時 `EndGather(this)`。重播中不呼叫。
- [ ] **Step 4:** 建置與測試全過；Commit「練習者騎士開翅膀時，有空的 NPC 聚到背後」。

### Task 8: 模擬騎士開翅膀（首領傷害）

**Files:** Modify `U7aPreset.Incoming.cs`、`FullRun.cs`、`TeaPreset.Incoming.cs`；Test `Simulant.Tests/WingScheduleTests.cs`

**Interfaces — Consumes:** Task 3 的旗標、Task 6、Task 7。
**Produces:** `internal static bool FruIncomingData.WingNeedsPosition(int phase, double at)`、`TeaIncomingData.WingNeedsPosition(int phase, double at)`（放在各自的非產生檔 partial 或同層小檔；不改產生的資料表）。

- [ ] **Step 1: 寫失敗的測試**：從 `FruIncomingData.Phase(n)` 的狀態表取 1176 的時間，斷言 P2 為 2 段、P3 為 1 段、P5 為 1 段（214.20）、P1 與 P4 沒有；`WingNeedsPosition(2, 81.79)` 為 false，`(2, 257.88)`、`(3, 0.22)`、`(5, 214.20)` 為 true。
- [ ] **Step 2:** `StartIncoming` 依 `Episodes` 排程（P2 的 `continues` 為 true，`phaseEnd` 用全程的 P3 零點；單獨練 P2 時 257.88 不會到，不需處理）：
  - Open − 3（不早於現在）：`BeginGather`；Open：騎士面向首領（沒有可選中的首領時面向場中），放 7385、上 1175；已有 1175 時不重放。
  - Close 或騎士收到機制走位、陣亡、token 失效：移除 1175、`EndGather`。
  - P2 81.79 只補演出，不集合。`UptimePositioning` 為 false 時整段不排。
- [ ] **Step 3:** `PlayIncomingStatus`：狀態 1176、對象是練習者、非示範、`UptimePositioning`、`WingNeedsPosition` 時，要 `WingGather.Covers(練習者, 騎士, 騎士面向, 技能 EffectRange)` 才給；沒給時 `LogSim`「【首領傷害】沒站進武裝戍衛的範圍，沒有拿到減傷。」每段只寫一次。模擬隊員照紀錄給。
- [ ] **Step 4:** `FullRun`：P2→P3（`index == 1`）、首領傷害開啟且 `UptimePositioning` 時，不發轉場的 `MoveAll`，改由集合處理；P3 的翅膀 Close 時 `MoveAll(P3 起始站位)`。首領傷害關閉時照舊。單獨練 P3 不變。
- [ ] **Step 5:** 絕亞：對 1176 的每一段查隊員當時有沒有機制走位，結果列表寫進 `docs/開發說明/10-絕 亞歷山大殲滅戰.md`。有空的段落集合並要求位置；其餘只補演出、`WingNeedsPosition` 為 false。套用與 Step 2、3 相同的規則，並為表中每一段加一筆測試。
- [ ] **Step 6:** 建置、測試、離線預設檢查全過；Commit「首領傷害：模擬騎士開翅膀，隊伍集合，練習者要站進範圍」。

### Task 9: 絕亞與其他副本的確認、文件與完整驗收

**Files:** Modify `docs/使用說明/03、05、06、07、09`、`docs/開發說明/03、06、09、10`、`TC-PORT-TODO.md`、`docs/更新紀錄.md`

- [ ] **Step 1:** 絕亞 P1～P4 逐段檢查：`MoveAndFace` 期間，站正北的坦克不會帶走首領（站位在 `FollowOffset` 內）；已排好的拖動路線沒有被蓋掉。P2 兩名坦克各自對自己的首領站正北。發現衝突時在該預設指定站位。
- [ ] **Step 2:** 極永恆黑暗：首領跟隨模式仍是不跟隨，場地邊緣的 `IdleAreaFilter` 有生效。原作者的副本：`grep` 確認沒有新增 `npcMayPull`。
- [ ] **Step 3:** 更新文件。使用說明要寫：哪些時段 NPC 會拖、P4 約 12～15 秒為何不拖、翅膀要站進範圍、身位與遠程規則、舊重播的差別。`docs/更新紀錄.md` 寫進尚未發布的 tc.16。`TC-PORT-TODO.md` 列出遊戲內驗收清單：示範模式、MT、ST、近戰各一次；P3 152、162 秒與 P4 23 秒的拖動；全程 P2→P3 與 P5 214 秒的翅膀；站在範圍內外各一次；新舊重播各一場。
- [ ] **Step 4:** 完整執行建置、測試、`python tools/offline/presets/run.py`；`git diff` 檢查沒有本機路徑與玩家名字。
- [ ] **Step 5:** Commit「文件：NPC 空檔走位、拖動首領與騎士開翅膀」。發布不在本計畫內。
