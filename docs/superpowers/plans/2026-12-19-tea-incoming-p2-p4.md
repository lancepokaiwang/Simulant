# 絕 亞歷山大殲滅戰首領傷害 P2～P4 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 勾選「首領傷害」時，絕 亞歷山大殲滅戰 P2、P3、P4 完整與全程都會扣血，隊友照 FF Logs 配置放減傷、護盾、治療與團輔（團輔只有演出與圖示）。

**Architecture:** 沿用 P1 的做法：產生器 `tools/fflogs/gen_tea_incoming.py` 從 15 場 FF Logs 紀錄產生 `TeaIncomingData.cs`（招式表與五組配置的每段計畫），執行時由 `TeaPreset.Incoming.cs` 排計畫、算傷害。各階段預設只負責：開始自己的段落、在普攻與機制成功的分支呼叫 `IncomingHit`／`JudgeHits`。

**Tech Stack:** C# 7.3／.NET Framework 4.8（外掛）、xUnit（Simulant.Tests，Data 檔直接連結）、Python 3（產生器，`python -I -X utf8`）。

**Spec:** `docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md`

## Global Constraints

- 只改 U5a、產生器與它們的測試，不改共用程式（`Simulant/Simulation`、`Simulant/Core`、`Simulant/UI`、`Simulant/Content/U7a`）。
- 數值來源：FF Logs 15 場 7.3 紀錄，未減傷中位數以最大血量比例表示，註解標〔FF Logs〕；沒有樣本而推出的值標〔推論〕。
- 產生的資料檔與畫面輸出不能有報告代碼、場次前綴、玩家名稱、本機路徑（產生器已有的規則照舊）。
- 團輔不進減傷表，不影響傷害；依輸出扣血不變。
- 失誤的人照舊處罰，成功的人才走首領傷害，同一下不重複扣。
- 「首領傷害」不勾時，所有階段的行為和現在完全相同。
- 段落換手只在各階段第 0 秒的「設定：」節點呼叫 `StartIncoming`，不能放在 `BeforeMainTimeline`（全程的 `EmbedPreludeAhead` 會提早執行它）。
- 修改原作者或既有程式處標「繁中服分支（2026-12-19）」與原因；建置 0 錯誤 0 警告；測試全過。

## Review Focus

1. **全程換段**：P1→P2→P3→P4 換段時，護盾帳本、護盾條、假補師不中斷，零點時還在的狀態不會被重放成滿盾。→ Task 2 的 `Continuing_segment_does_not_replay_carried_statuses`。
2. **從中途段落開始**（例如 P3「神聖審判」、P4「時間牢獄」）：起點之前的計畫不放，起點之後的照常。→ Task 1 的 `Cut_skips_plan_before_section_start`（P2～P4 各一）。
3. **示範模式與練習者是補師**：替身照計畫放；練習者那一格不代放；練習者是補師時只剩一位假補師。→ Task 2 檢查 `IncomingPlan.Regular` 的既有測試涵蓋 P2～P4 的計畫。
4. **全隊正常處理時不會被打死**：每組配置每段，用中位數傷害、計畫裡的減傷、護盾與治療做離線推算，最低血量要大於 0。→ Task 6 的 `Every_lineup_survives_correct_play`。
5. **沒有勾首領傷害**：P2～P4 不扣血、不放隊友計畫、光子砲照舊 2.5 秒補滿。→ 各階段任務以程式審查確認呼叫點都在 `IncomingActive` 之下。

---

### Task 1: 資料（產生器、配置型別、段落選擇）

**Files:**
- Modify: `tools/fflogs/gen_tea_incoming.py`
- Modify (regenerated): `Simulant/Content/U5a/Data/TeaIncomingData.cs`
- Modify: `Simulant/Content/U5a/Data/TeaIncomingTypes.cs`、`Simulant/Content/U5a/Data/TeaIncomingChoice.cs`
- Test: `Simulant.Tests/TeaIncomingDataTests.cs`、`Simulant.Tests/TeaIncomingChoiceTests.cs`

**Interfaces:**
- Produces:
  - `TeaLineup(string name, uint[] jobs, double[] maxHp, IncomingPhase p1a, IncomingPhase p1b, IncomingPhase p2, IncomingPhase p3, IncomingPhase p4)`，欄位 `P2`、`P3`、`P4`。
  - `enum TeaIncomingSegment { P1A, P1B, P2, P3, P4 }`。
  - `TeaIncomingChoice.SegmentZero(seg)`：P1A 0、P1B `TeaP1Data.LimitCutAt`、P2～P4 都是 0（以該階段預設的 Origin 為零點）。`SegmentLabel`、`SegmentData` 改成 switch，涵蓋五段。`SegmentAt(double p1Time)` 不變（只給 P1 用）。`Cut(seg, start)` 不變。
  - `TeaIncomingData.Abilities` 加入 P2～P4 的招式；`TeaIncomingData.Names`（`IReadOnlyDictionary<uint,string>`）：每招的中文名稱（P1 用 `P1_NAMES`）。
  - `TeaIncomingData.RaidBuffCasts`（`HashSet<uint>`）：團輔技能編號，給測試與執行時辨識用。

- [ ] **Step 1: 寫失敗的測試**
  - `TeaIncomingChoiceTests.SegmentData_returns_each_phase`：五段各回傳 `lineup.P1A…P4`，`SegmentLabel` 五段不同。
  - `TeaIncomingChoiceTests.Cut_skips_plan_before_section_start`：P2、P3、P4 段 `Cut(seg, 120.5) == 120.5`、`Cut(seg, 0) == 0`。
  - `TeaIncomingDataTests.FiveLineupsHaveAllPhases`：每組配置的 P2、P3、P4 不是 null，`Number` 依序是 3、4、5（P1A 1、P1B 2），計畫依時間排序且在 0～段長之間。
  - `TeaIncomingDataTests.PlansSortedAndInRange` 改條件：Statuses 要在減傷表、護盾表或「只放圖示」表（團輔、持續回復）其中之一；P2～P4 允許 `HitStarts` 為空（沒有綁定時）。
  - `TeaIncomingDataTests.AbilitiesCoverPhaseAutos`：`Abilities` 含 18810、18811、18812、19083。
  - `TeaIncomingDataTests.RaidBuffsAreNotMitigation`：`RaidBuffCasts` 對應的狀態都不在減傷表、也不是護盾。
- [ ] **Step 2: 跑測試確認失敗**：`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter "FullyQualifiedName~TeaIncoming"`，預期編譯失敗或斷言失敗。
- [ ] **Step 3: 產生器**（`gen_tea_incoming.py`）
  - `SEGS` 加 P2、P3、P4。零點：P2＝正義飛踢 18516 的 cast；P3＝時間停止 18522 的 begincast；P4＝The Final Word 18557 的 begincast − 61.84（`TeaP4Data.VerdictCastAt`）。範圍：P2 到時間停止的 begincast，P3 到 P4 零點，P4 到戰鬥結束。
  - 招式表：每段列出會打到人的非持續傷害招式（自動挑出 15 場至少 2 場的，和手寫清單比對、印出差異）。排除只有失誤才會打到的：十字聖禮、末世宣言、神聖大審判、行動／靜止命令失敗、雷射戰輪、懲戒波／懲戒雷的失誤版、萬變水波等（手寫 `EXCLUDED_P2/P3/P4`，名稱寫在註解）。
  - 首領對象：P2 −1＝殘暴正義號 11340、−2＝巡航驅逐者 11342；P3 −1＝至尊亞歷山大 11347，殘暴正義號、巡航驅逐者、真心 11346 身上的狀態合併到 −1〔自訂〕；P4 −1＝完美亞歷山大 11349。
  - 團輔：用技能編號挑施放事件產生 `PlannedCast`；對應狀態（占卜 1878、技巧舞步結束 1822、進攻之探戈 1825、標準舞步結束 1821／2105、神秘環 2599、鼓勵 1297／1239、戰鬥連禱 786、義結金蘭 1185、戰鬥之聲 141、灼熱之光 2703、星空構想 3685、太陽神之衡 3887、戰爭神之槍 3889、首領身上的連環計 1221、背刺 3254、毒盛 3849）產生只放圖示的 `PlannedStatus`。施放對象是寵物或召喚物的略過。
  - 持續回復狀態只放圖示（吉星相位 836、自生 II 2620、天宮圖 1890／1891、命運之輪 956、醫濟 150、野戰治療陣 1912 等，以實際出現的為準）。
  - 非最終審判的持續傷害：從 `Combined DoTs`／非判決 DoT 的事件算每一跳的中位數比例，輸出 `TeaIncomingData.NisiDotFraction`（double，最大血量比例）。
  - 出招計數與綁定：P2～P4 先不產生綁定（`HitStarts` 空），一律照紀錄時間放。
  - 每組配置用它自己那一場（`fflogs_data/tea_lineups.txt`）。
  - 執行：`python -I -X utf8 tools/fflogs/gen_tea_incoming.py`，輸出覆寫 `TeaIncomingData.cs`；畫面不印報告代碼與名稱。
- [ ] **Step 4: `TeaIncomingTypes.cs`、`TeaIncomingChoice.cs`**：照 Interfaces 修改。
- [ ] **Step 5: 跑測試確認通過**：同 Step 2 的指令，全部通過；`dotnet build Simulant\Simulant.csproj -c Release` 0 錯誤 0 警告（執行時還沒用到新段落，不影響行為）。
- [ ] **Step 6: Commit**：`絕 亞歷山大殲滅戰首領傷害：產生 P2～P4 的招式與假隊友計畫（含團輔）`。

### Task 2: 執行時共用部分（TeaPreset.Incoming、TeaP1、TeaFullRun）

**Files:**
- Modify: `Simulant/Content/U5a/Presets/TeaPreset.Incoming.cs`、`Simulant/Content/U5a/Presets/TeaPreset.cs`、`Simulant/Content/U5a/Presets/TeaP1.cs`、`Simulant/Content/U5a/Presets/TeaFullRun.cs`
- Test: `Simulant.Tests/TeaIncomingChoiceTests.cs`（純邏輯部分）

**Interfaces:**
- Consumes: Task 1 的五段 `TeaIncomingSegment` 與 `TeaIncomingData.Names`、`NisiDotFraction`。
- Produces（P2～P4 任務會用）：
  - `protected void StopIncomingOnEnd()`：`Embedded` 時不關，否則 `StopIncoming()`（同 `U7aPreset.Incoming.cs` 的做法）。
  - `protected void JudgeHits(IEnumerable<int> slots, Func<int,bool> judge, Func<int,bool> incoming, Action<int> after, ActionId action, SimActor source, bool shared = false)`：從 `TeaP1` 搬到 `TeaPreset`，行為不變，多一個 `shared`。
  - `protected void IncomingAutoAttack(SimActor boss, ActionId action, SimActor target)`：`IncomingActive` 且 target 活著時呼叫 `IncomingHit(action, new[]{target}, boss)`。
  - `protected void StartIncomingDot(int slot, string label, SimActor source)`／`protected void StopIncomingDot(int slot)`：每 3 秒扣 `NisiDotFraction × 最大血量`（經減傷與護盾，走同一套計算），沒開首領傷害時不做事。
  - `IncomingActionName` 先查 `TeaIncomingData.Names`。
  - 坦克三級極限技（196、863、864、1931）加入 P3 用的減傷表（80%）〔攻略〕，若產生器的減傷表已含則不重複。

- [ ] **Step 1: 寫失敗的測試**：`TeaIncomingChoiceTests.Continuing_segment_does_not_replay_carried_statuses`：把「是否重放零點時還在的狀態」抽成純函式 `TeaIncomingChoice.ReplayCarried(bool continuing, double cut)`；`continuing == true` 時回傳 false，單獨練習（`continuing == false`）時回傳 true。
- [ ] **Step 2: 跑測試確認失敗**（`--filter "FullyQualifiedName~TeaIncomingChoice"`）。
- [ ] **Step 3: 實作**
  - `StartIncoming` 在已開啟時只換段落（現有路徑）；換段時用 `ReplayCarried` 決定 carried 狀態是否重放。
  - `TeaP1` 在 P2 零點的節點與 `OnStop` 改呼叫 `StopIncomingOnEnd()`；`TeaFullRun.OnStop` 照舊最後關一次。
  - 選項說明（`IncomingOption`、`TeaFullRun` 的說明）改成「P1～P4 都有資料」。
  - `JudgeHits` 搬家後 `TeaP1` 的四個呼叫點照舊編譯。
- [ ] **Step 4: 測試通過、建置 0/0**；`--filter "FullyQualifiedName~Tea"` 全過。
- [ ] **Step 5: Commit**：`絕 亞歷山大殲滅戰首領傷害：換段不中斷、共用的命中判定與持續傷害`。

### Task 3: P2

**Files:** Modify `Simulant/Content/U5a/Presets/TeaP2.cs`（必要時 `Data/TeaP2Data.cs`）；Test `Simulant.Tests/TeaP2DataTests.cs`（只在有新純邏輯時）。

**Interfaces:** Consumes Task 2 的 `StopIncomingOnEnd`、`JudgeHits`、`IncomingAutoAttack`、`StartIncomingDot`／`StopIncomingDot`。

- [ ] **Step 1**：`Options` 加 `IncomingOption()`、`IncomingLineupOption()`；覆寫 `PartyRoles => IncomingPartyRoles()`、`PartyMaxHp => IncomingPartyMaxHp()`（同 `TeaP1`）；覆寫 `IncomingBoss`（殘暴正義號）、`IncomingSecondBoss`（巡航驅逐者）。
- [ ] **Step 2**：第 0 秒的「設定：」節點呼叫 `StartIncoming(TeaIncomingSegment.P2, StartSectionTime)`；`FinishPhase`、`OnStop` 呼叫 `StopIncomingOnEnd()`。
- [ ] **Step 3**：普攻（`TryAutoAttack`）改用 `IncomingAutoAttack`。
- [ ] **Step 4**：各機制成功的分支改用 `JudgeHits`（招式以 Task 1 的 P2 招式表為準；分攤類 `shared: true`）；失誤分支不變。
- [ ] **Step 5**：非判決的持有者 `StartIncomingDot`，非判決移走或清除時 `StopIncomingDot`。
- [ ] **Step 6**：光子砲：照舊把血量設成 1；`IncomingActive` 時不再 2.5 秒後補滿，改由計畫的治療回補；沒開時維持現狀。
- [ ] **Step 7**：建置 0/0、`--filter "FullyQualifiedName~TeaP2|FullyQualifiedName~TeaIncoming"` 全過；Commit `絕 亞歷山大殲滅戰 P2：首領傷害`。

### Task 4: P3

**Files:** Modify `Simulant/Content/U5a/Presets/TeaP3.cs`（必要時 `Data/TeaP3Data.cs`）。

- [ ] **Step 1～3**：同 Task 3 的 Step 1～3（`IncomingBoss`＝至尊亞歷山大；殘暴正義號、巡航驅逐者在場時由它們自己的普攻與招式呼叫 `IncomingHit` 並帶 source）。
- [ ] **Step 4**：各機制成功的分支改用 `JudgeHits`。
- [ ] **Step 5**：正義衝擊狂潮：第 n 次出招的傷害乘以 `1 + 0.1 × (n − 1)`〔推論，以 FF Logs 各次中位數驗證後調整〕；純函式放 `TeaP3Data.CrashingWaveScale(int n)` 並加測試。
- [ ] **Step 6**：神聖審判（487A）：成功（有坦克三級極限技）時 `JudgeHits` 全隊扣血（減傷表含極限技狀態）；沒有極限技維持現有全滅判定。
- [ ] **Step 7**：建置 0/0、`--filter "FullyQualifiedName~TeaP3|FullyQualifiedName~TeaIncoming"` 全過；Commit `絕 亞歷山大殲滅戰 P3：首領傷害`。

### Task 5: P4

**Files:** Modify `Simulant/Content/U5a/Presets/TeaP4.cs`（必要時 `Data/TeaP4Data.cs`）。

- [ ] **Step 1～2**：同 Task 3 的 Step 1～2（`IncomingBoss`＝完美亞歷山大）。
- [ ] **Step 3**：普攻（`AddAutoAttacks`）：先做 `CheckSwapAfterBuster` 的陣亡判定，再 `IncomingAutoAttack`。
- [ ] **Step 4**：各機制成功的分支改用 `JudgeHits`（株連、群體斷罪、淨化射線、連帶神判 `shared: true`）。
- [ ] **Step 5**：隊友直接施放的計畫技能在停手時段內略過（`PlayIncomingCast` 已檢查 `HoldStillBlocksAction`，確認 P4 的命令前後不會漏）。
- [ ] **Step 6**：建置 0/0、`--filter "FullyQualifiedName~TeaP4|FullyQualifiedName~TeaIncoming"` 全過；Commit `絕 亞歷山大殲滅戰 P4：首領傷害`。

### Task 6: 全程整合與離線存活推算

**Files:**
- Create: `Simulant/Content/U5a/Data/TeaIncomingSurvival.cs`（純邏輯，連結進測試）
- Test: `Simulant.Tests/TeaIncomingSurvivalTests.cs`

**Interfaces:**
- Produces: `static double TeaIncomingSurvival.LowestHpFraction(TeaLineup lineup, TeaIncomingSegment seg, int slot)`：依計畫時間順序，把招式表的中位數傷害（經計畫狀態的減傷、護盾帳本）與計畫治療套到該位置，回傳最低血量比例。用 `IncomingMath`、`ShieldLedger` 等現有純邏輯，不重寫公式。

- [ ] **Step 1: 寫測試** `Every_lineup_survives_correct_play`：五組配置 × 五段 × 八個位置，`LowestHpFraction > 0`；不過的組合要印出段落、位置、時間與招式名稱。
- [ ] **Step 2: 跑測試**；不過時先查是資料（零點、招式表、首領對象）還是計算錯，修正資料或產生器，不改測試門檻。
- [ ] **Step 3: 全程檢查**：`TeaFullRun` 從 P1 到 P4 換段的日誌（`【首領傷害】… 開始`）各段只出現一次「開啟」，其餘是換段。
- [ ] **Step 4: 文件**：`docs/使用說明/09-絕 亞歷山大殲滅戰.md` 的來源 `.local/analysis/tea/doc_head.md`／`DOC-P*.md`（首領傷害與減傷）、`docs/開發說明/10-絕 亞歷山大殲滅戰.md`、`TC-PORT-TODO.md`（實測項目）。
- [ ] **Step 5: 完整建置與全部測試**：`dotnet build Simulant\Simulant.csproj -c Release` 0/0；`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` 全過。Commit `絕 亞歷山大殲滅戰首領傷害 P2～P4：全程整合、存活推算與文件`。
