# 絕 光暗未來殲滅戰 P1、P2 仇恨接續與首領空檔 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** P1、P2 同一首領期間仇恨接續（含重播從段落開始時還原），首領只在紀錄裡真的有空檔時移動，P1 兩次爆印與 P2 四劍斬可選處理方式，南邊排隊不整齊。

**Architecture:** 仇恨接續由 U7a `Scene.KeepEnmity` 開關在 `Scene.SetTankTarget` 一處判斷；首領移動在原作者的 `SimActorBehaviorController` 加「誰拿著才拉得動」的篩選，U7a 以 `FollowTank`（空檔內）／`TurnToTank`（空檔外）切換；空檔、時間、排隊偏移、重播仇恨換算都放在可單元測試的純資料檔。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit（`Simulant.Tests` 以連結原始檔的方式編譯，不引用遊戲）。

**Spec:** `docs/superpowers/specs/2026-12-14-enmity-carryover-boss-movement-design.md`（先讀；本計畫的「為什麼」都在那裡）

## Global Constraints

- 建置：`dotnet build Simulant\Simulant.csproj -c Release`；測試：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`。每個任務結束時 0 錯誤、0 警告、測試全過。
- C# 7.3（不能用 `switch` 運算式、`using var`、可為 null 的參考型別等新語法）。
- 介面、日誌、註解、文件一律臺灣繁體中文。
- 新增或修改原作者程式碼處註解標「繁中服分支」並寫原因；改原作者的 `SimActorBehaviorController`、`SimEntityManager`、`SimActor`、`Scene` 時，預設行為必須和現在相同（其他副本不受影響）。**不改**原作者的 `P21钻石星尘`、`P22镜中奇遇`、`P23光之失控`。
- 數值來源標〔FF Logs〕〔自訂〕〔推論〕；推論的數值在註解、使用說明都要標明。
- 隨機值只用該預設的 `Random`（段落亂數），而且只能**追加**在既有抽籤之後，不能改變既有抽籤的次數與順序（重播與種子碼依賴它）。
- 示範模式：練習者的位子由替身（模擬隊員）站位；所有「練習者本人」的判斷寫成 `!IsDemo && ReferenceEquals(actor, Scene.Party[Self])`。
- 推送的內容不能有本機絕對路徑、其他玩家的名字或編號、FF Logs 憑證。`.local/` 不進版本庫。
- 每個任務一個提交，訊息用繁體中文，結尾加 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。只 `git add` 該任務改到的檔案。
- 發布（`TcBuild.Revision`、`docs/更新紀錄.md`、`tc-main`）不在本計畫內，使用者要求時另外照 `docs/開發說明/07-合併上游與發布.md` 做。

## Review Focus

1. **舊的重播檔（tc.6 錄的，取消勾選「連鎖爆印銘刻讀條中換 T」）**：這個選項已隨 tc.6 發布，任務 2 改名改型別後，舊紀錄裡的 `TankSwap=False` 對不到新選項，重播會變成換 T。→ 任務 2 Step 4 的相容屬性；遊戲內檢查清單第 9 項。
2. **舊的重播檔的仇恨**：本次修改前錄的紀錄，`EN` 行裡有段落開場重設（MT 第一）或完全沒有 `EN` 行。還原時找不到順序就不還原，但仍打開 `KeepEnmity`（開場沿用 `SetCombatTarget` 的預設表，順序同樣是 MT 第一），行為和舊版一致。→ 任務 8 的 `Order_is_null_before_the_first_change` 測試。
3. **全程換階段**：P1→P2 時冰巫女第一次設定仇恨要是 MT 第一（她只有 `SetCombatTarget` 自動登記的預設表，或沒有表），不能沿用絕命戰士的順序。`HasPartyEnmity` 以首領為單位，預設表本來就是 MT 第一。→ 純邏輯測不到（`Scene` 依賴遊戲），列為遊戲內檢查清單第 5 項。
4. **一仇陣亡**：拿著仇恨的人陣亡時，`GetPartyEnmityOrder` 已排除陣亡者，`SetTankTarget` 的接續分支要讓首領選中第一位**活著**的人；拉動篩選收到的 `target` 也是活人。→ 任務 1、4 的實作要求；遊戲內檢查清單第 10 項。
5. **紀錄的仇恨順序含非隊員參照**（`me`、`-`、超出人數的 `p9`、重複）：換算時略過，名次只算有效的隊員參照。→ 任務 8 的 `Percentages_ignore_references_outside_the_party` 測試。

---

## 檔案結構

| 檔案 | 責任 | 任務 |
|---|---|---|
| `Simulant/Simulation/Runtime/SimEntityManager.cs` | 新增 `HasPartyEnmity` | 1 |
| `Simulant/Content/U7a/Scene.cs` | `KeepEnmity`、`SetTankTarget` 接續分支 | 1 |
| `Simulant/Content/U7a/Presets/P1Full.cs`、`P2Full.cs` | 開啟接續、選項、空檔、拿回 | 1、2、3、5 |
| `Simulant/Content/U7a/Presets/P10CyclonicBreak.cs`、`P15Explosion.cs`、`FullRun.cs`、`FruStrategy.cs` | 爆印兩個選項 | 2、5 |
| `Simulant/Content/U7a/Presets/U7aPreset.cs` | `ProvokeBack`、重播還原掛點 | 3、8 |
| `Simulant/Simulation/Runtime/SimActorBehaviorController.Enmity.cs`、`SimActor.cs` | 拉動篩選 | 4 |
| `Simulant/Content/U7a/Presets/U7aPreset.Damage.cs` | `FollowTank` 新語意、`TurnToTank` | 4 |
| `Simulant/Content/U7a/Data/P1Schedule.cs` | `MovableWindows`、`ReturnToCenterAt` | 5 |
| `Simulant/Content/U7a/Data/UtopianSkyData.cs`、`Presets/P11UtopianSky.cs` | `ResolveAt` | 6 |
| `Simulant/Content/U7a/Data/SouthQueueData.cs`（新）、`Presets/P13罪壤断.cs` | 排隊偏移 | 7 |
| `Simulant/SimReplay/ReplayEnmity.cs`（新） | 紀錄仇恨的查詢與換算 | 8 |
| `docs/開發說明/08-首領時間軸對照.md`（新） | P1、P2 出招時間對照表 | 9 |
| `Simulant.Tests/*.cs`、`Simulant.Tests.csproj` | 測試與連結 | 5～8 |

---

### Task 1: 仇恨接續

**Files:**
- Modify: `Simulant/Simulation/Runtime/SimEntityManager.cs`（`GetPartyEnmityOrder` 旁）
- Modify: `Simulant/Content/U7a/Scene.cs`（`SetTankTarget`，約 259 行）
- Modify: `Simulant/Content/U7a/Presets/P1Full.cs`（`BeforeMainTimeline` 開頭）、`P2Full.cs`（`BeforeMainTimeline` 開頭；沒有就新增覆寫）
- Docs: `docs/開發說明/03-撰寫預設.md`、`docs/使用說明/03-絕 光暗未來殲滅戰.md`（共通事項）

**Interfaces:**
- Produces: `internal bool SimEntityManager.HasPartyEnmity(SimActor target)`；`internal bool Scene.KeepEnmity { get; set; }`（預設 false；`Scene` 每輪新建，不會殘留）。

- [ ] **Step 1: `SimEntityManager.HasPartyEnmity`**：在 `_gate` 鎖內回傳 `_partyEnmity.ContainsKey(target)`；`target` 為 null 回傳 false。註解標繁中服分支。
- [ ] **Step 2: `Scene.KeepEnmity` 與 `SetTankTarget` 接續分支**：`KeepEnmity && EntityManager.HasPartyEnmity(boss)` 時不呼叫 `SetPartyEnmity`，改為 `EntityManager.SetCombatTarget(boss)`，並讓首領選中 `boss.GetPartyEnmityOrder().FirstOrDefault()`（已排除陣亡者；沒有時用 `Party[0]`）。否則照舊。註解寫：同一首領期間仇恨延續（使用者 2026-12-14），單獨練某一段時開關關著照舊重設。
- [ ] **Step 3: 開啟開關**：`P1完整.BeforeMainTimeline`、`P2完整.BeforeMainTimeline` 第一行 `Scene.KeepEnmity = true;`（全程串接時也會經過這兩處）。
- [ ] **Step 4: 建置與測試**：執行建置與測試指令。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 5: 文件**：開發說明 03 新增「仇恨接續」一節（開關、判斷、哪些段落受影響：P13 與 P20～P24、為何不改原作者預設）；使用說明 03 共通事項加一條「同一首領期間仇恨接續，換階段才重新開始」。
- [ ] **Step 6: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1、P2：同一首領期間仇恨接續，不再於罪壤斷與 P2 各段開場重設"`。

### Task 2: P1 兩次連鎖爆印銘刻的處理方式

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P10CyclonicBreak.cs`、`P15Explosion.cs`、`P1Full.cs`、`FullRun.cs`、`FruStrategy.cs`
- Modify: `Simulant/Simulation/SimPresetBase.cs`（`SimOptionAttribute` 旁、`LoadSavedOptions`；舊重播檔相容）
- Docs: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（第 17、85、124、134、487 行附近）、`docs/使用說明/07-重播.md`、`docs/開發說明/03-撰寫預設.md`（第 72～74 行）、`docs/開發說明/06-重播-播放.md`

**Interfaces:**
- Produces（`P10CyclonicBreak.cs`，命名空間 `Simulant.Content.U7a.Presets`）：
  - `internal enum PowderMarkHandling { TankSwap, Solo }`
  - `internal static ComboBoxOption<PowderMarkHandling> P10旋风破.PowderMarkOption(string property, string label)`，預設 `TankSwap`，取代 `TankSwapOption()`（刪除）。
  - 屬性：`P10旋风破.FirstPowderMark`、`P15踩塔.SecondPowderMark`、`P1完整.FirstPowderMark` / `SecondPowderMark`、`全程.P1FirstPowderMark` / `P1SecondPowderMark`（皆 `[SimOption(IsOptional = true)] public PowderMarkHandling`）、`FruStrategy.FirstPowderMark` / `SecondPowderMark`（取代 `PowderMarkTankSwap`，刪除）。

- [ ] **Step 1: 選項文字**（照抄）：
  - 對照：`TankSwap` →「換 T（另一位坦克挑釁）」；`Solo` →「不換（被點名的坦克開減傷自己吃）」。
  - 標籤：P10 與 P1 完整第一個用「第一次連鎖爆印銘刻（暴風破後）」，P15 與 P1 完整第二個用「第二次連鎖爆印銘刻（踩塔前）」；全程用「P1 第一次連鎖爆印銘刻（暴風破後）」「P1 第二次連鎖爆印銘刻（踩塔前）」。
  - 說明：「換 T：讀條開始約 1.2 秒後由另一位坦克挑釁（你是那位坦克時要自己挑釁），之後由他拿著首領。不換：沒有人挑釁，被點名的坦克開減傷自己吃，之後仍由他拿著。死刑與連鎖爆印都打讀條開始時的那位坦克。九場公開通關紀錄（FF Logs）裡，第一次有 8 場換、第二次有 5～6 場換。」
- [ ] **Step 2: 行為**：P10 只在 `FirstPowderMark == TankSwap` 時排「連鎖爆印銘刻讀條中換 T」；P15 只在 `SecondPowderMark == TankSwap` 時呼叫 `SwapTanksDuringCast`。`Solo` 時不挑釁、不開無敵、不提示（使用者 2026-12-14：P1 死刑開滿減傷吃得下）。
- [ ] **Step 3: 串接**：`P1完整.PrepareExercise` 用 `RunStrategy?.FirstPowderMark ?? FirstPowderMark`、`RunStrategy?.SecondPowderMark ?? SecondPowderMark` 設給 `_opening`、`_explosions`；全程 `StrategyOptions` 用兩個 `Copy(...)`（來源各自是 `new P10旋风破().Options`、`new P15踩塔().Options`），不鎖定；`BuildStrategy` 填兩個欄位。
- [ ] **Step 4: 舊重播檔相容**（tc.6 已發布「讀條中換 T」勾選，舊紀錄的 O 行與 OV 行裡是 `TankSwap` / `P1TankSwap`）：
  - 在 `SimPresetBase.cs` 新增 `[AttributeUsage(AttributeTargets.Property)] internal sealed class ReplayLegacyOptionAttribute : Attribute`。
  - P10、P15、P1 完整保留 `[ReplayLegacyOption] internal bool TankSwap { set => … }`（P10 設第一次、P15 設第二次、P1 完整兩個都設；`true` → `TankSwap`、`false` → `Solo`），全程保留 `[ReplayLegacyOption] internal bool P1TankSwap { set => … }`（兩個都設）。只有 setter，沒有 `SimOption` 標記，所以不會出現在介面、也不會被新的紀錄記下。
  - OV 行（`ApplyRecordedOptionValues`）已經會依名稱設定任何可寫屬性，不用改。O 行：`LoadSavedOptions` 在重播分支、`LoadOptionsFrom(AllOptions)` **之後**，把紀錄裡不是任何選項 `PropertyName`、且本預設有同名 `ReplayLegacyOption` 屬性的值，用和 `ApplyRecordedOptionValues` 相同的轉換設定，並 `LogSim("重播：舊版選項 {名稱} = {值}（紀錄當時的值）")`。註解標繁中服分支（模擬重播）。
- [ ] **Step 5: 建置與測試**。Expected：0 錯誤、0 警告、測試全過；`grep -rn "TankSwapOption\|PowderMarkTankSwap" Simulant` 沒有結果。
- [ ] **Step 6: 文件**：使用說明把「連鎖爆印銘刻讀條中換 T」改成兩個選項，說明介面上存下的舊勾選不沿用（預設兩次都換，同舊預設），並列出仇恨接續後各組合由誰拿首領（兩次都換：MT→ST→MT；第一次換第二次不換：ST 拿到 P1 結束；第一次不換第二次換：MT→ST；兩次都不換：MT 全程）；使用說明 07 加一句舊重播檔的勾選會照當時的值播放；開發說明 03 第 72～74 行、開發說明 06 記相容屬性的做法。
- [ ] **Step 7: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1：兩次連鎖爆印銘刻各自選換 T 或不換"`。

### Task 3: P2 四劍斬選項與 MT 拿回冰巫女

**Files:**
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`（`SwapTanksDuringCast` 旁）、`P2Full.cs`
- Docs: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（P2 完整、全程）、`docs/開發說明/03-撰寫預設.md`

**Interfaces:**
- Consumes: `QuadrupleSlapHandling`（`P20QuadrupleSlap.cs`）、`FruStrategy.SlapHandling`。
- Produces: `protected void U7aPreset.ProvokeBack(SimActor boss, int slot, string hint)`；`P2完整.SlapHandling`（`[SimOption(IsOptional = true)] public QuadrupleSlapHandling`，預設 `MtInvulnerable`）。

- [ ] **Step 1: `ProvokeBack`**：首領不在場、`slot` 那人已經是一仇（`boss.GetPartyEnmityOrder().FirstOrDefault()`）或已陣亡時不做事；`IsSimulated(slot)` 時 `Scene.Party[slot].Provoke(boss)`；否則 `_host.LogSim(hint)` 並 `GameChat.SendEcho(hint, playSound: false)`。（重播時練習者本人的挑釁由 `ReplayDriver` 照紀錄重放，這裡不用處理。）
- [ ] **Step 2: P2 完整選項**：`Options` 加入 `new P20四剑斩().Options.First(o => o.PropertyName == "Handling").CloneAs(nameof(SlapHandling), "四劍斬：處理方式")`（`CloneAs` 是 `SimOptionBase` 既有的方法，全程的 `Copy` 也用它）；`PrepareExercise` 改成 `Handling = RunStrategy?.SlapHandling ?? SlapHandling`（刪掉固定 `MtInvulnerable` 的寫法與註解）。
- [ ] **Step 3: 拿回**：`P2Full` 新增常數 `private const double TakeBackAt = DiamondDustAt + 52.409;`，註解：神聖射線開始讀條（`P21钻石星尘.AddRay` 的 52.409）；〔FF Logs〕5 場在 P2 +77.8～82.9 秒挑釁，取讀條開始是〔自訂〕，不模擬退避〔自訂〕。`BuildExercise` 在處理方式為 `TankSwap` 時排 `timeline.At(TakeBackAt, () => ProvokeBack(Scene.Shiva, 0, "換 T 後輪到你挑釁拿回冰巫女。"), "MT 挑釁拿回冰巫女")`。
- [ ] **Step 4: 建置與測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 5: 文件**：使用說明 P2 完整加選項與拿回時機、沒拿回的後果（冰巫女由 ST 拿著，鏡中奇遇會跟著 ST）；全程段落補充；開發說明記 `ProvokeBack`。
- [ ] **Step 6: 提交**：`git commit -m "絕 光暗未來殲滅戰 P2 完整：四劍斬處理方式選項，換 T 後神聖射線讀條時 MT 拿回冰巫女"`。

### Task 4: 只有練習者拿著仇恨時首領才拉得動

**Files:**
- Modify: `Simulant/Simulation/Runtime/SimActorBehaviorController.Enmity.cs`、`Simulant/Simulation/Runtime/SimActor.cs`（`FollowTopEnmity` 旁）
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.Damage.cs`（`FollowTank`）
- Docs: `docs/開發說明/03-撰寫預設.md`、`docs/使用說明/03-絕 光暗未來殲滅戰.md`（首領位置與跟隨一仇）

**Interfaces:**
- Produces:
  - `internal void SimActorBehaviorController.SetEnmityPullFilter(SimActor boss, Func<SimActor, bool> mayPull)`；`BossState` 新增 `internal Func<SimActor, bool> MayPull`。
  - `internal void SimActor.FollowTopEnmityPulledOnlyBy(Func<SimActor, bool> mayPull)`：設 `MoveAndFace` 後再設篩選。
  - `protected void U7aPreset.FollowTank(SimActor boss)`（新語意）、`protected static void U7aPreset.TurnToTank(SimActor boss)`（設 `FacingOnly`）。

- [ ] **Step 1: runtime 篩選**：`SetEnmityFollowMode` 一進來（在「模式相同就 return」之前）就把 `MayPull` 清成 null，所以任何直接設 `FollowTopEnmity` 的地方（P1 開怪拉怪、P22 鏡中奇遇）都沒有篩選，行為和現在相同。`UpdateBossFollow` 在 `Mode == MoveAndFace` 且 `MayPull != null && !MayPull(target)` 時改走「只轉向」分支（`StopEnmityPursuit` + `FaceDirection`）。篩選每次更新都判斷，中途挑釁立即生效。
- [ ] **Step 2: `FollowTank` 新語意**：首領 `IsActive` 時 `boss.FollowTopEnmityPulledOnlyBy(actor => !IsDemo && ReferenceEquals(actor, Scene.Party[Self]))`。註解改寫：只有練習者本人（MT 或 ST，非示範）拿著時才拉得動；重播時替身坐練習者的位子，結果和原本那場一致。`PlayerTanks` 沒有其他使用者時刪除。
- [ ] **Step 3: `TurnToTank`**：`IsActive` 時設 `FacingOnly`。本任務先不改呼叫處（任務 5 改）。
- [ ] **Step 4: 建置與測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 5: 文件**：開發說明記篩選與兩個方法；使用說明「首領位置與跟隨一仇」改寫規則（P3、P4 完整也適用：模擬隊員拿著時只轉向）。
- [ ] **Step 6: 提交**：`git commit -m "首領跟隨一仇：只有練習者本人拿著仇恨時才會被拉動"`。

### Task 5: 首領只在空檔移動（P1、P2）

**Files:**
- Modify: `Simulant/Content/U7a/Data/P1Schedule.cs`、`Presets/P1Full.cs`、`P2Full.cs`、`P10CyclonicBreak.cs`、`P15Explosion.cs`
- Test: `Simulant.Tests/P1ScheduleTests.cs`

**Interfaces:**
- Consumes: 任務 4 的 `FollowTank`、`TurnToTank`。
- Produces: `internal static readonly double[] P1Schedule.ReturnToCenterAt = { 28.45, 132.95 }`（從 `P1Full` 搬來，`P1Full` 改用它）；`internal static readonly (double Start, double End)[] P1Schedule.MovableWindows = { (26.85, 28.45), (146.02, 151.12) }`。

- [ ] **Step 1: 寫失敗的測試**（`P1ScheduleTests`）：

```csharp
[Fact]
public void Movable_windows_match_the_fflogs_movement()
{
    Assert.Equal(new[] { 28.45, 132.95 }, P1Schedule.ReturnToCenterAt);
    Assert.Equal(new[] { (26.85, 28.45), (146.02, 151.12) }, P1Schedule.MovableWindows);
}

[Fact]
public void Movable_windows_start_on_an_auto_attack_and_end_on_the_next_action()
{
    foreach (var window in P1Schedule.MovableWindows)
    {
        Assert.Contains(window.Start, P1Schedule.AutoAttacks);
        Assert.True(window.End > window.Start);
    }
    Assert.Equal(P1Schedule.ReturnToCenterAt[0], P1Schedule.MovableWindows[0].End);
    Assert.Equal(P1Schedule.EnrageAt, P1Schedule.MovableWindows[1].End);
}
```

- [ ] **Step 2: 跑測試確認失敗**：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter P1ScheduleTests`。Expected：編譯失敗（沒有 `ReturnToCenterAt`、`MovableWindows`）。
- [ ] **Step 3: 資料**：在 `P1Schedule` 加兩個欄位，註解寫〔FF Logs〕9 場：首領只在開怪拉怪、約 27 秒普攻後到跳回場中（3 場）、約 146 秒普攻後到狂暴讀條（3 場）移動；其他時間 9 場都沒離開場中（0.3 米）；開怪拉怪 0～7.43 由 `P1Full` 原本的 `MoveAndFace` 處理，不在清單。
- [ ] **Step 4: 跑測試確認通過**（同 Step 2 指令）。Expected：PASS。
- [ ] **Step 5: P1 完整改用空檔**：
  - 把 `OpeningConesEndAt`、`BossReturnsAt`、`FallOfFaithAt - 3.6`、`FallOfFaithAt + 13.5`、`LastTankbusterAt - 3.9` 五處 `FollowTank(Boss)` 改成 `TurnToTank(Boss)`，節點名稱改成「首領面向一仇（不移動）」之類。
  - 對每個 `MovableWindows`：`At(Start, FollowTank)`「空檔：首領可被拉動」、`At(End, TurnToTank)`「空檔結束」。第一個空檔的結束節點要排在同一時刻的「首領跳回場中」之前（`SimTimeline` 同時刻依加入順序；確認後在註解寫明）。
- [ ] **Step 6: 其他段落**：`P10旋风破.SwapTanks`、`P15踩塔` 換 T 節點裡的 `if (!Embedded) FollowTank(Boss)` 改成 `TurnToTank`（單獨練一段沒有空檔，設計文件第四節）；`P2Full` 冰巫女可選中（約 170 行）與 `LightRampantAt + 44.6` 兩處改成 `TurnToTank`，並在 `P2Full` 檔頭註解寫 P2 的空檔：〔FF Logs〕9 場只有鏡中奇遇兩次拉怪（+97.9～101.4、+110～116.2），由 `P22镜中奇遇` 原本的設定處理。
- [ ] **Step 7: 建置與測試**。Expected：0 錯誤、0 警告、測試全過；`grep -n "FollowTank" Simulant/Content/U7a/Presets/P1Full.cs` 只剩空檔的節點；P10、P15、P2Full 沒有 `FollowTank`。
- [ ] **Step 8: 文件**：使用說明「首領位置與跟隨一仇」表格的 P1、P2 列改寫（空檔時段、和實戰不同處：清單只收紀錄裡真的移動過的時段〔推論：首領一招接一招〕；空檔內模擬隊員拿著時只轉向）。
- [ ] **Step 9: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1、P2：首領只在紀錄裡有空檔的時段移動"`。

### Task 6: 樂園絕技結算與消失的時間

**Files:**
- Modify: `Simulant/Content/U7a/Data/UtopianSkyData.cs`、`Presets/P11UtopianSky.cs`
- Test: `Simulant.Tests/UtopianSkyDataTests.cs`

**Interfaces:**
- Produces: `internal const double UtopianSkyData.ResolveAt = 3.97;`

- [ ] **Step 1: 寫失敗的測試**：

```csharp
[Fact]
public void The_boss_resolves_and_vanishes_at_the_fflogs_time()
{
    Assert.Equal(3.97, UtopianSkyData.ResolveAt, 10);
    Assert.InRange(UtopianSkyData.ResolveAt, UtopianSkyData.CastDuration - 0.3, UtopianSkyData.ImagesAppearAt);
}
```

- [ ] **Step 2: 跑測試確認失敗**（`--filter UtopianSkyDataTests`）。Expected：編譯失敗。
- [ ] **Step 3: 資料與預設**：`ResolveAt` 註解〔FF Logs〕9 場讀條開始到結算 3.96～4.00 秒（中位數 3.97），同一刻無法選中（3 場查過）。`P11UtopianSky.BuildExercise` 的「樂園絕技讀條結算」（原 `CastDuration + 0.3`）與「絕命戰士消失」（原 `CastDuration + 0.5`）都改到 `ResolveAt`，結算節點在前；讀條條 `CastDuration - 0.3f` 與其他時間不變。
- [ ] **Step 4: 跑測試確認通過**。Expected：PASS。
- [ ] **Step 5: 建置與完整測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 6: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1 樂園絕技：照紀錄在讀條開始後 3.97 秒結算，首領同時消失"`。

### Task 7: 南邊排隊不整齊

**Files:**
- Create: `Simulant/Content/U7a/Data/SouthQueueData.cs`
- Modify: `Simulant/Content/U7a/Presets/P13罪壤断.cs`、`Simulant.Tests/Simulant.Tests.csproj`（加 `<Compile Include="..\Simulant\Content\U7a\Data\SouthQueueData.cs" Link="Linked\SouthQueueData.cs" />`）
- Test: `Simulant.Tests/SouthQueueDataTests.cs`
- Docs: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（P1-3 罪壤斷）

**Interfaces:**
- Produces（`namespace Simulant.Content.U7a.Data`，`internal static class SouthQueueData`）：
  - 常數 `Spacing = 2.2f`、`Row = 8f`、`MaxSideJitter = 0.3f`、`MaxDepthJitter = 0.8f`、`MaxArrivalDelay = 0.5`
  - `internal static Vector2 Offset(int index)`：`((index - 3.5f) * Spacing, Row)`（現有公式）
  - `internal static (Vector2 Offset, double Delay)[] Jitter(Random random)`：8 筆，依 index 0→7，每筆依序抽 `side = (NextDouble()*2-1)*MaxSideJitter`、`depth = (NextDouble()*2-1)*MaxDepthJitter`、`delay = NextDouble()*MaxArrivalDelay`，`Offset = (side, depth)`。共抽 24 次。

- [ ] **Step 1: 寫失敗的測試**（`SouthQueueDataTests`）：

```csharp
[Fact]
public void Base_offsets_match_the_old_line()
{
    Assert.Equal(new Vector2(-7.7f, 8), SouthQueueData.Offset(0));
    Assert.Equal(new Vector2(7.7f, 8), SouthQueueData.Offset(7));
}

[Fact]
public void Jitter_stays_inside_the_limits_and_keeps_the_order()
{
    for (var seed = 0; seed < 200; seed++)
    {
        var jitter = SouthQueueData.Jitter(new Random(seed));
        Assert.Equal(8, jitter.Length);
        for (var i = 0; i < 8; i++)
        {
            Assert.InRange(jitter[i].Offset.X, -0.3f, 0.3f);
            Assert.InRange(jitter[i].Offset.Y, -0.8f, 0.8f);
            Assert.InRange(jitter[i].Delay, 0, 0.5);
            if (i > 0)
                Assert.True(SouthQueueData.Offset(i).X + jitter[i].Offset.X - (SouthQueueData.Offset(i - 1).X + jitter[i - 1].Offset.X) >= 1.6f - 1e-4f);
        }
    }
}

[Fact]
public void Same_seed_gives_the_same_jitter()
    => Assert.Equal(SouthQueueData.Jitter(new Random(7)), SouthQueueData.Jitter(new Random(7)));

[Fact]
public void Jitter_draws_exactly_24_numbers()
{
    var used = new Random(5);
    SouthQueueData.Jitter(used);
    var expected = new Random(5);
    for (var i = 0; i < 24; i++)
        expected.NextDouble();
    Assert.Equal(expected.Next(), used.Next());
}
```

- [ ] **Step 2: 跑測試確認失敗**（`--filter SouthQueueDataTests`）。Expected：編譯失敗。
- [ ] **Step 3: 實作 `SouthQueueData`**，數值註解標〔自訂〕（使用者 2026-12-14：實戰排隊會歪歪扭扭）。
- [ ] **Step 4: 跑測試確認通過**。Expected：PASS。
- [ ] **Step 5: P13**：`PrepareExercise` **最後**加 `_queueJitter = SouthQueueData.Jitter(Random);`（不論 `SouthQueue` 都抽，放在既有抽籤之後）。`InitialPartyPosition` 的南邊排隊分支改成 `Spot(Center + SouthQueueData.Offset(index) + _queueJitter[index].Offset, 0.2f)`。`BeforeMainTimeline` −3.7 秒那次排隊：南邊排隊時改成逐人 `Move(slot, InitialPartyPosition(slot), FirstLinkAt + _queueJitter[index].Delay, 9, urgent: true)`（`index` 是 `QueuePriority` 裡的位置）；不是南邊排隊時維持 `MoveAll` 原樣。`MoveInLine` 不加偏移。`Move` 本身只動模擬隊員（`IsSimulated`），所以練習者（非示範）不會被移動，示範模式的替身會照偏移站。
- [ ] **Step 6: 建置與完整測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 7: 文件**：使用說明 P1-3 罪壤斷加一句排隊有隨機偏移（數值、只在排隊、自訂）。
- [ ] **Step 8: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1 罪壤斷：南邊排隊加入隨機的前後左右偏移與到位時間差"`。

### Task 8: 重播從段落開始時還原仇恨

**Files:**
- Create: `Simulant/SimReplay/ReplayEnmity.cs`
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`（`BeginExercise`）、`Simulant.Tests/Simulant.Tests.csproj`（加 `<Compile Include="..\Simulant\SimReplay\ReplayEnmity.cs" Link="Linked\ReplayEnmity.cs" />`）
- Test: `Simulant.Tests/ReplayEnmityTests.cs`
- Docs: `docs/使用說明/07-重播.md`（第 73、127 行）、`docs/開發說明/06-重播-播放.md`（第 100、157 行）

**Interfaces:**
- Consumes: `SimReplayRecord.Enmity`（`EnmityEvent { double T; string Boss; string[] Order; }`）、`ReplayPlayback.Current`（`.Record`、`.StartSegment.RecordedOrigin`、`.Enemies`（`ReplayEnemyMap`）、`.Track.EnemyLastSeen`）、`SimPresetBase.ReplayEnemies`、`SimActor.BNpcBaseId` / `BNpcNameId`、任務 1 的 `Scene.KeepEnmity`。
- Produces（`namespace Simulant.SimReplay`，`internal static class ReplayEnmity`）：
  - `internal static string[] OrderAt(SimReplayRecord record, string bossReference, double t)`：該首領 `T <= t` 的最後一筆 `EnmityEvent.Order`（同一時間有多筆取檔案裡最後一筆）；沒有時 null。
  - `internal static int[] Percentages(IReadOnlyList<string> order, int partySize)`：只算 `p<位子>` 且 `0 <= 位子 < partySize` 的參照（重複的只算第一次）；名次 0 → 100、1 → 85、k ≥ 2 → `30 - 2 * (k - 2)`；其他位子 0。

- [ ] **Step 1: 寫失敗的測試**（`ReplayEnmityTests`；紀錄用 `new SimReplayRecord()` 直接加 `Enmity` 項目）：

```csharp
// 測試類別的欄位 record = new SimReplayRecord()，建構式裡在 record.Enmity 加三筆：
// 5 秒 e1 = p0,p1,p2；20 秒 e1 = p1,p0,p2；20 秒 e2 = p3。
[Fact]
public void Order_is_the_last_change_at_or_before_the_time()
{
    Assert.Equal(new[] { "p0", "p1", "p2" }, ReplayEnmity.OrderAt(record, "e1", 19.9));
    Assert.Equal(new[] { "p1", "p0", "p2" }, ReplayEnmity.OrderAt(record, "e1", 20));
    Assert.Equal(new[] { "p1", "p0", "p2" }, ReplayEnmity.OrderAt(record, "e1", 500));
}

[Fact]
public void Order_is_null_before_the_first_change()
{
    Assert.Null(ReplayEnmity.OrderAt(record, "e1", 4.9));
    Assert.Null(ReplayEnmity.OrderAt(record, "e3", 500));
    Assert.Null(ReplayEnmity.OrderAt(new SimReplayRecord(), "e1", 10));
}

[Fact]
public void Order_belongs_to_the_asked_boss()
    => Assert.Equal(new[] { "p3" }, ReplayEnmity.OrderAt(record, "e2", 20));

[Fact]
public void Percentages_follow_the_order()
    => Assert.Equal(new[] { 85, 100, 30, 28, 0, 0, 0, 0 }, ReplayEnmity.Percentages(new[] { "p1", "p0", "p2", "p3" }, 8));

[Fact]
public void Percentages_ignore_references_outside_the_party()
    => Assert.Equal(new[] { 0, 0, 100, 0, 0, 0, 0, 0 }, ReplayEnmity.Percentages(new[] { "me", "p9", "p2", "-", "p2" }, 8));
```

- [ ] **Step 2: 跑測試確認失敗**（`--filter ReplayEnmityTests`）。Expected：編譯失敗。
- [ ] **Step 3: 實作 `ReplayEnmity`**（純邏輯，不引用遊戲型別）。
- [ ] **Step 4: 跑測試確認通過**。Expected：PASS。
- [ ] **Step 5: 掛點**：`U7aPreset` 新增 `private void RestoreReplayEnmity()`，在 `BeginExercise` 的 `Scene.SetCombatTarget(...)` 之後、`BeforeMainTimeline()` 之前呼叫。條件：`!Embedded && ReplayPlayback.Current?.StartSegment != null`。內容：
  - `Scene.KeepEnmity = true`。
  - 對 `ReplayEnemies` 裡 `IsActive` 的敵人，用重播驅動同一張對應表配對：`playback.Enemies.Match(enemy.Entity.Id, enemy.BNpcBaseId, enemy.BNpcNameId, candidate => (playback.Track.EnemyLastSeen(candidate) ?? double.NegativeInfinity) >= origin - 1)`（和 `ReplayDriver.DriveEnemy` 相同的條件，配對結果之後扣血、位置比對也沿用；同種敵人在 P2、P4 各出現一次時，已經消失的那個不會被配到）。
  - 取 `ReplayEnmity.OrderAt(record, reference, origin)`，不是 null 就 `Scene.EntityManager.SetPartyEnmity(enemy, false, ReplayEnmity.Percentages(order, Scene.Party.Count))`。
  - 每個敵人各自 try/catch，失敗 `_host.LogWarning("重播：還原仇恨失敗：" + error.Message)`；成功時 `_host.LogSim` 記下還原的順序。
  - 註解：開場動作（罪壤斷前的普攻、P1-5 零點鎖定死刑目標）要用還原後的仇恨，所以在 `BeforeMainTimeline` 之前；紀錄只有順序，數值〔自訂〕。
- [ ] **Step 6: 建置與完整測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 7: 文件**：使用說明 07 第 73、127 行改成「從段落開始時照紀錄還原仇恨順序（極限技量表仍不還原）」，並說明舊的重播檔沒有相同的仇恨變化時從 MT 開始；開發說明 06 第 100、157 行同步，寫掛點與換算規則。
- [ ] **Step 8: 提交**：`git commit -m "重播：從段落開始時照紀錄還原仇恨順序"`。

### Task 9: P1、P2 首領出招時間對照

**Files:**
- Create: `docs/開發說明/08-首領時間軸對照.md`；Modify: `docs/開發說明.md`（目錄加連結）
- 本機（不提交）：`.local/analysis/fru_fflogs/align.py`
- 可能修改：`P1Full.cs`、`P2Full.cs`、`Data/P1Schedule.cs` 等本專案新增的檔案

- [ ] **Step 1: 本機指令稿 `align.py`**：讀 `fflogs_data` 裡 encounterID 1079 的 9 份；P1 以樂園絕技（0x9CDA／0x9CDB）開始讀條對齊到 31.11，P2 以四劍斬（0x9CFF）開始讀條減 10.3 對齊到 0；列出首領（絕命戰士 17819、冰巫女 17823）每個 `begincast`／`cast` 與可選中變化的第 n 次出現的 9 場中位數與範圍。只印技能編號與時間，不印玩家資料。參考同資料夾的 `chain.py`。
- [ ] **Step 2: 對照表**：每列「技能（編號）／第幾次／紀錄中位數（範圍）／模擬時間（程式位置）／差」。P1 包含普攻（含 `P13` 的 −3.615、−0.573、22.67）、暴風破、連鎖爆印銘刻×2、跳回場中×2、樂園絕技讀條與結算／消失、本體重新出現、光焰圓光×2、罪壤斷讀條與結算、浮空拘束、衝鋒、燃燒擊、狂暴。P2 包含普攻、四劍斬兩擊、跳躍×3、鏡中顯影、鑽石星塵、天之一擊、神聖射線、鏡中奇遇、鐮踢、強放逐×2、光之失控、光之屋、絕對零度、可選中變化。
- [ ] **Step 3: 修正**：差超過 0.2 秒、程式在本專案新增的檔案裡的，修正數值並在註解標〔FF Logs〕；在原作者預設（`P21`～`P23`）裡的，**不改**，在表裡標記並列入回報讓使用者決定。改到有對照測試的數值時同步更新測試。
- [ ] **Step 4: 建置與測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 5: 提交**：`git commit -m "開發說明：絕 光暗未來殲滅戰 P1、P2 首領出招時間與紀錄對照"`（含修正時一併提交）。

### Task 10: 仇恨接續後的站位與目標檢查

**Files:**
- 檢查：`P1Full.cs`、`P11UtopianSky.cs`、`P13罪壤断.cs`、`P15Explosion.cs`、`P20QuadrupleSlap.cs`、`P21钻石星尘.cs`、`P22镜中奇遇.cs`、`P23光之失控.cs`、`P24AbsoluteZero.cs`
- Docs: `docs/開發說明/03-撰寫預設.md`

- [ ] **Step 1: 列出**：在上述檔案找所有把 `Scene.Party[0]`、`Scene.MT`、位子 0 當成「拿著首領的人」的地方（站位、技能目標、面向、拉怪），和只是「MT 這個職能的位置」的地方分開。
- [ ] **Step 2: 修改**：前者在本專案新增的檔案裡改成看當下一仇（`GetPartyEnmityOrder().FirstOrDefault()`）；在原作者預設裡的不改，寫明原因（例如鏡中奇遇的 MT 拉怪：選換 T 時任務 3 會讓 MT 拿回，所以仍成立）。
- [ ] **Step 3: 建置與測試**。Expected：0 錯誤、0 警告、測試全過。
- [ ] **Step 4: 文件**：開發說明 03 加表格「檔案／位置／判斷（拿首領的人或職能位置）／處理」。
- [ ] **Step 5: 提交**：`git commit -m "絕 光暗未來殲滅戰 P1、P2：仇恨接續後依當下一仇調整站位與目標"`。

### Task 11: 待辦與總檢查

**Files:** `TC-PORT-TODO.md`、`docs/使用說明.md`、`docs/開發說明.md`

- [ ] **Step 1: `TC-PORT-TODO.md`**：新增下一輪「P3～P5 首領空檔與出招時間（同 P1、P2 的方法）」；本次各項列為未實測，附下面的遊戲內檢查清單。
- [ ] **Step 2: 目錄與日期**：`docs/使用說明.md`、`docs/開發說明.md` 的「最後更新」改 2026-12-14，新頁面有連結。
- [ ] **Step 3: 最終驗證**：建置與測試指令各跑一次。Expected：0 錯誤、0 警告、測試全過。`git status` 只剩本任務的檔案。
- [ ] **Step 4: 提交**：`git commit -m "待辦與文件：仇恨接續、首領空檔一輪完成，P3～P5 列入下一輪"`。

---

## 遊戲內檢查清單（實作後交給使用者）

1. P1 完整（MT，兩次都換）：第一次爆印後 ST 拿著；罪壤斷開場不再跳回 MT；第二次爆印讀條打 ST、提示你挑釁；樂園絕技讀條後首領不往 ST 走、讀條結算同時消失；罪壤斷前首領停在場中。
2. P1 完整（兩次都不換）：MT 全程拿著，沒有挑釁。
3. P1 約 27 秒、146 秒：你拿著時拉得動首領；其他時間拉不動。
4. P2 完整（換 T）：四劍斬後 ST 拿著；神聖射線讀條時提示你挑釁；拿回後鏡中奇遇照常拉怪。選 MT 無敵時沒有換 T。
5. 全程：P1→P2 換階段後冰巫女由 MT 開始；依輸出扣血也跑一次。
6. 南邊排隊每輪位置不同、不會疊在一起。
7. 示範模式跑一次 P1 完整：替身會挑釁。
8. 重播：從 P1-5 踩塔、P2-2 鏡中奇遇開始重播，死刑目標與冰巫女跟隨的人和原本那場相同。
9. 重播 tc.6 錄的、取消勾選「連鎖爆印銘刻讀條中換 T」的舊紀錄（從頭與從段落開始各一次）：沒有人換 T，日誌有「重播：舊版選項 TankSwap = False」。
10. 一般模式選 ST 跑 P1 完整，第一次換 T 自己挑釁後故意吃機制陣亡（開「失誤致死」）：之後首領選中活著的人（MT），日誌沒有錯誤。
