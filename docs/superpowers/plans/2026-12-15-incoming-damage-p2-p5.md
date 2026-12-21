# 首領傷害 P2～P5 與全程 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 把 P1 的「首領傷害」（實驗性）推廣成以階段為單位，做到 P2、P3、P4、P5 的「完整」預設與「全程」。

**Architecture:** 產生器 `tools/fflogs/gen_fru_incoming.py` 改成「階段表」，每個階段輸出一份 `IncomingPhase`（計畫、普攻、出招清單）；共用的招式、減傷、護盾量、練習者治療量只有一份。執行時 `StartIncoming(int phase)` 第一次建立狀態，之後只換階段（新的 token、出招計數與綁定重設），舊階段的計畫看到 token 不同就不放。各階段預設接上 `IncomingHit`。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit；Python 3（產生器，`python -I`）。

**Spec:** `docs/superpowers/specs/2026-12-15-incoming-damage-p2-p5-design.md`（前作：`docs/superpowers/specs/2026-12-15-incoming-damage-p1-design.md`、`docs/開發說明/09-首領傷害與減傷.md`）

## Global Constraints

- 建置 `dotnet build Simulant\Simulant.csproj -c Release` 0 錯誤 0 警告；`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` 全過。
- C# 7.3（不能用 C# 8 以上語法）、.NET Framework 4.8。
- 註解、日誌、文件一律臺灣繁體中文；改原作者程式碼的地方註解標「繁中服分支」與原因；資料來源標〔FF Logs〕〔推論〕〔自訂〕〔攻略〕。推論的數值在註解與文件都要標明。
- 不能把 `fflogs_data/main_report.txt` 的報告代碼、其他玩家名字或編號、本機絕對路徑寫進任何會提交的檔案或印出來。`fflogs_api/` 不要讀。
- 產生器用 `python -I tools/fflogs/gen_fru_incoming.py`，輸出到 `fflogs_data/`，確認後複製到 `Simulant/Content/U7a/Data/`。stderr 是 cp950（重導後用 `iconv -f cp950 -t utf-8` 讀）。
- P1 的行為不變：重新產生後 P1 的計畫、招式、護盾量的數值應該和現在提交的相同（只有結構改變）。
- 時間：各階段資料以該階段零點起算（零點見 spec 的表與 `docs/開發說明/08-首領時間軸對照.md`）。伺服器結算時間規則（產生器的 `Log.eff`／`Log.ordered`）套用到每個階段。
- 範圍：選項只加在 `P2Full`、`P3Full`、`P4Full`、`P5完整`、`FullRun`；單段練習不加。
- 提交作者已設定；提交訊息結尾 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`。不要推送。
- 每個任務改到的功能要同步更新 `docs/開發說明/09-首領傷害與減傷.md`、`docs/使用說明/03-絕 光暗未來殲滅戰.md`（首領傷害那一節）、`TC-PORT-TODO.md`（未實測項目）。

## Review Focus

- 全程從 P1 打到 P2：P1 還沒放的計畫（P1 的時間超過模擬的 P1 結束）不能在 P2 放出來；P2 的出招從 1 開始數。
- 全程只從 P3 開始（FullRun 可以選起始階段）：第一次呼叫 `StartIncoming(3)` 要正常建立狀態。
- P4 兩個首領：對暗之巫女的雪仇只減暗之巫女的招式；`Target = -2` 的計畫在 P4 以外不該出現。
- 某一招在資料裡但模擬沒有接上（漏接）：要在任務報告的對照表裡列出來，不能默默不扣血。
- 示範模式與練習模式都要能跑：練習者位置的計畫照 `IncomingPlan.Regular` 排除；替身職業不同時只放職能技能（同 P1）。

---

### Task 1: 產生器與資料改成階段表

**Files:**
- Modify: `tools/fflogs/gen_fru_incoming.py`
- Modify: `Simulant/Content/U7a/Data/FruIncomingTypes.cs`
- Modify (generated): `Simulant/Content/U7a/Data/FruIncomingData.cs`
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.Incoming.cs`（只改資料的讀法，P1 行為不變）
- Test: `Simulant.Tests/FruIncomingDataTests.cs`

**Interfaces:**
- Produces（C#，`FruIncomingTypes.cs`）：
  ```csharp
  internal sealed class IncomingPhase
  {
      internal IncomingPhase(int number, uint[] autos, double[] hitStarts, PlannedStatus[] statuses, PlannedCast[] casts, PlannedHeal[] heals);
      internal readonly int Number;            // 1～5
      internal readonly uint[] Autos;          // 這個階段首領的普攻編號（不算出招）
      internal readonly double[] HitStarts;    // 參考那一場每一次出招第一下的結算時間（階段零點起算），驗證與日誌用
      internal readonly PlannedStatus[] Statuses;
      internal readonly PlannedCast[] Casts;
      internal readonly PlannedHeal[] Heals;
  }
  ```
  `FruIncomingData.P1`～`P5`（`IncomingPhase`）與 `internal static IncomingPhase Phase(int number)`（1～5，其他回傳 null）。`P1Statuses`／`P1Casts`／`P1Heals` 移除，改成 `P1.Statuses` 等。`BusterHitAt`、`BusterTarget`、`BleedAbility`、`BleedOffsets` 留在最上層（只屬於 P1）。
- `PlannedStatus.Target`：0～7 隊員；`-1` 該階段主要首領；`-2` 第二個首領（只有 P4 的暗之巫女 17835）。
- `Abilities`：全場（P1～P5）所有打到隊員的招式（含各階段的普攻、光之失控水晶這類非首領來源；不含 `COMBINED_DOTS`）。
- `PlayerHeal`：改用全場（P1～P5）的資料算平均。

- [ ] **Step 1: 寫失敗的測試**（`FruIncomingDataTests.cs`，既有 P1 測試改讀 `FruIncomingData.P1.*`）
  ```csharp
  [Fact] public void FivePhases() { for (var n = 1; n <= 5; n++) { Assert.NotNull(FruIncomingData.Phase(n)); Assert.Equal(n, FruIncomingData.Phase(n).Number); } Assert.Null(FruIncomingData.Phase(6)); }
  [Fact] public void SecondBossOnlyInP4() { for (var n = 1; n <= 5; n++) Assert.Equal(n == 4, FruIncomingData.Phase(n).Statuses.Any(s => s.Target == -2)); }
  [Fact] public void PhasePlansSortedAndInRange() { /* 每個階段 Statuses/Heals 依 At 排序，Target 在 -2～7，Source 在 0～7（治療的 Source 可以是 -1） */ }
  [Fact] public void EveryPhaseHasHitsAndAutos() { /* 每個階段 HitStarts.Length > 0、Autos.Length > 0 */ }
  [Fact] public void P1AutoIsFatebreakerAttack() { Assert.Contains(40116u, FruIncomingData.P1.Autos); }
  [Fact] public void AnchoredItemsPointAtExistingHits() { /* 每個階段 Anchor.Hit 在 0～HitStarts.Length */ }
  ```
- [ ] **Step 2:** 跑測試確認失敗（編譯錯誤也算）。
- [ ] **Step 3: 產生器改成階段表。** `PHASES` 依 spec 的表：零點（P1：樂園絕技 0x9CDA/0x9CDB 開始讀條 − 31.11；P2：0x9CFF 開始讀條 − 10.3；P3：cast 0x9D22；P4：17833 第一次 targetable=1；P5：17839 第一次 targetable=1），結束（下一階段零點；P1 與 P5 用該首領死亡）。每個 `Log` 都算各階段零點（`gen_fru_damage.py` 有同樣的算法可以照抄）。
  - 招式：每個階段取 9 場裡「非隊員來源、打到隊員、非 tick、在該階段範圍內」的 damage 的 `abilityGameID`（出現在至少 2 場的才收）；P1 的結果要和現在的 `P1_ABILITIES` 相同（不同就保留 `P1_ABILITIES`，並在 stderr 印出差異）。普攻：該階段首領來源、名稱是 `Attack`（或 FF Logs 名稱表裡的普攻）的編號。
  - 招式傷害、減傷驗證、護盾量：用全場的樣本（驗證率印在 stderr，分階段印）。
  - 參考那一場：每個階段各自做計畫（狀態、演出、治療）、出招清單（`HITS`，同目前的規則，排除該階段的普攻）、綁定；時間以該階段零點起算，計畫的範圍是該階段的 [零點, 結束)。開場已有的狀態（`combatantinfo`）只屬於 P1。
  - 首領目標代碼：該階段主要首領（P2 冰巫女、P3 暗之巫女 17831、P4 冰巫女 17833、P5 17839；P2 的 gameID 從紀錄裡 0x9CFF 的施放者查）→ `-1`；P4 的暗之巫女 17835 → `-2`；其他非隊員目標不收（同 P1）。
  - 持續傷害：每個階段把首領方的 tick 傷害（`BLEED` 以外）依招式印到 stderr（次數、平均），**只報告，不做**。
  - 死刑（`BUSTER`）與出血只在 P1 做。
- [ ] **Step 4:** 改 `FruIncomingTypes.cs`、重新產生並複製資料，`U7aPreset.Incoming.cs` 改讀 `FruIncomingData.P1.*`（暫時仍寫死 P1，下一個任務再階段化）。比對 P1：`P1.Statuses`／`Casts`／`Heals`／`Abilities` 中 P1 的那幾招／`ShieldSize` 與改之前的檔案逐行相同（`PlayerHeal` 會變，正常）。差異要在報告裡列出並說明原因。
- [ ] **Step 5:** 建置、測試全過。
- [ ] **Step 6:** 開發說明 09 加「階段表」一節（各階段零點、範圍、首領代碼、驗證率、出招次數、持續傷害的調查結果）。提交：`首領傷害：產生器與資料改成階段表（P1～P5）`。

### Task 2: 執行時階段化

**Files:**
- Create: `Simulant/Simulation/Incoming/IncomingHitCounter.cs`
- Test: `Simulant.Tests/IncomingHitCounterTests.cs`
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.Incoming.cs`
- Modify: `Simulant/Content/U7a/Presets/P1Full.cs`（`StartIncoming()` → `StartIncoming(1)`）

**Interfaces:**
- Consumes: Task 1 的 `IncomingPhase`、`FruIncomingData.Phase(n)`。
- Produces:
  ```csharp
  // Simulant/Simulation/Incoming/IncomingHitCounter.cs（純邏輯，非執行緒安全，呼叫端加鎖）
  internal sealed class IncomingHitCounter
  {
      internal IncomingHitCounter(double gap);          // 執行時用 1.0
      internal int Count { get; }
      internal int Register(double now, bool isAuto);   // 開始新的一次回傳次數，同一次或普攻回傳 0
      internal void Reset();
  }
  // U7aPreset.Incoming.cs
  protected void StartIncoming(int phase);                                   // 取代 StartIncoming()
  internal void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit, SimActor source = null);
  internal void IncomingHit(ActionId action, IEnumerable<SimActor> hit, SimActor source = null);
  protected virtual SimActor IncomingSecondBoss => null;                    // P4 覆寫成暗之巫女
  ```

- [ ] **Step 1: 寫失敗的測試**（`IncomingHitCounterTests.cs`）
  ```csharp
  [Fact] public void FirstHitStartsOne() { var c = new IncomingHitCounter(1.0); Assert.Equal(1, c.Register(10, false)); }
  [Fact] public void WithinGapSameHit() { var c = new IncomingHitCounter(1.0); c.Register(10, false); Assert.Equal(0, c.Register(10.9, false)); Assert.Equal(0, c.Register(11.8, false)); Assert.Equal(1, c.Count); }
  [Fact] public void BeyondGapNextHit() { var c = new IncomingHitCounter(1.0); c.Register(10, false); Assert.Equal(2, c.Register(11.01, false)); }
  [Fact] public void AutosIgnored() { var c = new IncomingHitCounter(1.0); Assert.Equal(0, c.Register(5, true)); Assert.Equal(1, c.Register(5.5, false)); Assert.Equal(0, c.Register(6.4, true)); Assert.Equal(2, c.Register(7.0, false)); }
  [Fact] public void ResetStartsOver() { var c = new IncomingHitCounter(1.0); c.Register(10, false); c.Reset(); Assert.Equal(0, c.Count); Assert.Equal(1, c.Register(10.5, false)); }
  ```
  （`AutosIgnored`：普攻不更新「上一下」的時間，所以 7.0 − 5.5 ＞ 1 是第 2 次。）
- [ ] **Step 2:** 跑測試確認失敗。
- [ ] **Step 3:** 實作 `IncomingHitCounter`；`CountIncomingHit` 改用它，普攻判斷改成「目前階段的 `Autos` 含這個編號」。
- [ ] **Step 4: 階段化 `U7aPreset.Incoming.cs`：**
  - `IncomingState` 加 `int Phase`、`int Token`、`IncomingPhase PhaseData`、`U7aPreset PhasePreset`（呼叫 `StartIncoming` 的那個預設，用來找首領）。出招計數器、`Anchors`、`AnchoredCount`、`Expected` 在換階段時重設（`Expected` 是死亡回報用，換成新階段的）。
  - `StartIncoming(int phase)`：狀態不存在時照現在的流程建立（掛鉤、帳本、護盾條迴圈、日誌）；已存在時只換階段。兩種情況都：`Token++`、設定階段資料、重設計數與綁定、`ScheduleIncomingPlan` 排新階段的計畫、寫日誌「【首領傷害】P{n} 開始：假隊友計畫…」。同一個階段重複呼叫不做事。
  - 計畫、綁定、死刑、出血排程的每個動作，執行時檢查「排程時的 token == `state.Token`」，不同就不放。
  - 首領：目標 `-1` 用 `PhasePreset` 的 `IncomingBoss`，`-2` 用 `PhasePreset.IncomingSecondBoss`（null 時略過，第一次寫日誌）。`IncomingHit` 的 `source` 有給時讀它身上的狀態當首領方減傷，沒給用主要首領。覆蓋（`ApplyIncomingOverwrites`）找目標時兩個首領都要找。
  - 死刑（`IncomingBuster`）、出血（`IncomingBleed`）只在 `Phase == 1` 有效。
  - `IncomingMode` 的註解改成「各階段完整與全程」。
- [ ] **Step 5:** `P1Full` 改呼叫 `StartIncoming(1)`。建置、測試全過。
- [ ] **Step 6:** 開發說明 09 加「階段切換」一節（token、重設什麼、沿用什麼、兩個首領）。提交：`首領傷害：執行時改成以階段為單位`。

### Task 3: P2 接上

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P2Full.cs`、`P20QuadrupleSlap.cs`、`P21钻石星尘.cs`、`P22镜中奇遇.cs`、`P23光之失控.cs`、`P24AbsoluteZero.cs`、`Simulant/Content/U7a/Abilities/ShivaActions.cs` 與其他 P2 用到的 `Abilities/*.cs`（有傷害效果的）
- Modify: 文件三份

**Interfaces:**
- Consumes: Task 2 的 `StartIncoming(int)`、`IncomingHit(..., SimActor source = null)`；Task 1 產生器 stderr 的 P2 招式清單。

- [ ] **Step 1:** `P2Full`：`Options` 加 `IncomingOption()`；照 `P1Full` 覆寫 `PartyRoles`／`PartyMaxHp`（用 `IncomingActive`）；`BeforeMainTimeline` 一開始呼叫 `StartIncoming(2)`；停止時呼叫 `StopIncoming()`（找 `P1Full` 呼叫的同一個位置）。
- [ ] **Step 2:** 把 P2 每一處打到隊員的傷害接上 `IncomingHit`（一般的 `Stack`／`Spread` 已經有）。招式編號用紀錄的編號；模擬用的 `ActionId` 和紀錄不同時，對照名稱與時間後傳紀錄的編號，註解寫對照。
- [ ] **Step 3:** 對照表：Task 1 產生器 stderr 的 P2 每一招 → 接上的程式位置，或不接的理由（例如失誤才會打到、由現有失誤規則處理）。表寫進開發說明 09 的 P2 一節。
- [ ] **Step 4:** 建置、測試全過。使用說明的首領傷害一節加上「P2 完整」；TC-PORT-TODO 加 P2 未實測項目。提交：`首領傷害：P2`。

### Task 4: P3 接上

同 Task 3，換成 `P3Full.cs`、`P31时间压缩绝.cs`、`P32启示.cs` 與其用到的 `Abilities/*.cs`；`StartIncoming(3)`。提交：`首領傷害：P3`。

### Task 5: P4 接上（兩個首領）

同 Task 3，換成 `P4Full.cs`、`P41光与暗的龙诗.cs`、`P42时间结晶.cs` 與其用到的 `Abilities/*.cs`；`StartIncoming(4)`。另外：
- `P4Full` 覆寫 `IncomingSecondBoss` 回傳暗之巫女；暗之巫女出的招 `IncomingHit(..., source: 暗之巫女)`。招式屬於哪個首領照紀錄的施放者（產生器 stderr 要印出 P4 每一招的施放者 gameID，Task 1 沒印就在這裡補）。
- 提交：`首領傷害：P4`。

### Task 6: P5 接上

同 Task 3，換成 `P5完整.cs`、`P51光尘之剑.cs`、`P52复乐园.cs`、`P53星灵之剑.cs`、`Abilities/PandoraAutoAttack.cs` 等；`StartIncoming(5)`。提交：`首領傷害：P5`。

### Task 7: 全程與收尾

**Files:**
- Modify: `Simulant/Content/U7a/Presets/FullRun.cs`、文件三份

- [ ] **Step 1:** `FullRun`：`Options` 加 `IncomingOption()`；覆寫 `PartyRoles`／`PartyMaxHp`（同 `P1Full`）；停止時 `StopIncoming()`。各階段由 `EmbedPhase` 執行自己的 `BeforeMainTimeline`，所以 `StartIncoming(n)` 會自動依序呼叫——讀 `FullRun` 與 `EmbedPhase` 確認從任何起始階段開始都成立，有例外就處理。
- [ ] **Step 2:** 檢查各階段「完整」預設單獨執行時，`StopIncoming` 有在結束時呼叫；全程只由 `FullRun` 呼叫一次也沒關係（重複呼叫安全）。
- [ ] **Step 3:** 文件：使用說明首領傷害一節改成 P1～P5 與全程（每個階段的差異與限制）；開發說明 09 總覽改寫；TC-PORT-TODO 整理首領傷害的未實測清單（各階段的出招次數是否一一對應、P4 兩個首領、全程換階段）。
- [ ] **Step 4:** 建置、測試全過。提交：`首領傷害：全程與文件`。
