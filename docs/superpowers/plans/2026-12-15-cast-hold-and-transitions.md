# 讀條後保持詠唱姿勢與轉場演出 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 絕 光暗未來殲滅戰的首領讀條條跑完後維持詠唱姿勢到出招，並重現 P2 絕對零度（蓋婭與琳）與 P4→P5 的轉場演出。

**Architecture:** `SimActor` 讀條收尾加一個「保持中的詠唱」狀態，由 `SimEntityManager.HoldCastPoseUntilEffect` 開關（只有 U7a 的 `Scene` 打開）；規則放在純邏輯的 `CastPoseHold`。演出的時間常數放在新的 `TransitionData`（有對照測試），由 `P24绝对零度`、`P3完整`、`FullRun`、`P11乐园绝技` 使用；蓋婭的生成與回收集中在 `Scene`。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xunit。

**Spec:** `docs/superpowers/specs/2026-12-15-cast-hold-and-transitions-design.md`

## Global Constraints

- 建置 `dotnet build Simulant\Simulant.csproj -c Release`、測試 `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`：0 錯誤、0 警告、全過。
- 改原作者程式的地方註解標「繁中服分支」並寫原因；資料來源標〔FF Logs〕〔遊戲資料〕〔推論〕〔自訂〕。
- 所有介面、日誌、遊戲內訊息用臺灣繁體中文。
- 示範模式下（替身代替練習者）一樣要正常；擊倒狀態加在 `Scene.Party` 的每個活著的成員上。
- 改功能同步更新 `docs/使用說明/03-絕 光暗未來殲滅戰.md`（或對應頁）、`docs/開發說明/`、`TC-PORT-TODO.md`。
- 推送內容不能有本機絕對路徑、其他玩家名字、FF Logs 憑證。

## Review Focus

- 讀條被打斷或首領在保持期間死亡、被回收：不能卡在詠唱姿勢，也不能對已回收的實體送封包（`CancelCast`／`Detach` 一定先收掉保持中的詠唱，`FinalizeCastDisplay` 已檢查 `IsAlive`）。
- 自動結算的延遲超過 1 秒（`effectDelay` 大）：保底收尾不能比出招早（`CastPoseHold.FallbackSeconds` 取 max(1, 到出招的秒數 + 0.1)）。
- 有追加讀條（`ExtraCastTime100ms > 0`）的招式：維持原作者的順序，不保持（`CastPoseHold.ShouldHold` 回傳 false）。
- 全程從 P3 開始、單獨練 P3 完整、單獨練 P2-4：蓋婭不存在時要自己生成或不使用（`Scene.Gaia` 可能是 null）。
- 全程 P4→P5：依輸出扣血提早打倒 P4 時，零點跟著 `_endedAt` 走（用 `originAt − P4完整.TransitionToP5` 算，不寫死 165.66）。

---

### Task 1: 讀條後保持詠唱姿勢

**Files:**
- Create: `Simulant/Simulation/Runtime/CastPoseHold.cs`
- Create: `Simulant.Tests/CastPoseHoldTests.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（連結 CastPoseHold.cs）
- Modify: `Simulant/Simulation/Runtime/SimEntityManager.cs`（旗標）
- Modify: `Simulant/Simulation/Runtime/SimActor.Cast.cs`
- Modify: `Simulant/Simulation/Runtime/SimActor.LoggedActions.cs`
- Modify: `Simulant/Simulation/Runtime/SimActor.cs`（`MoveTo`、`MoveNetworkTo` 前收掉）
- Modify: `Simulant/Content/U7a/Scene.cs`（建構時打開旗標）

**Interfaces:**
- Produces: `internal static class CastPoseHold`（namespace `Simulant.Simulation.Runtime`）
  - `internal const double MinimumFallbackSeconds = 1.0;`
  - `internal static bool ShouldHold(bool enabled, float extraCastSeconds)`：`enabled && extraCastSeconds <= 0`。
  - `internal static double FallbackSeconds(double? secondsUntilEffect)`：沒有排自動結算時 1.0；有時 `Math.Max(1.0, secondsUntilEffect + 0.1)`。
  - `internal static bool ReleasesOn(ActorControlCategory category)`：PlayActionTimeline、PlayCharacterTimeline、ResetActionTimeline、SetAnimationState、SetModelState、SetRenderVisibility、WarpWithAnimation、PlayRemoteTimelineMove、CancelCast 回傳 true，其他 false。（`ActorControlCategory` 在 `Simulant/Game/ActorControlCategory.cs`，純列舉，測試專案一併連結。）
- Produces: `SimEntityManager.HoldCastPoseUntilEffect { get; set; }`（internal，預設 false）。
- Produces: `SimActor.ReleaseHeldCastPose()`（internal）：有保持中的詠唱就取消保底、`FinalizeCastDisplay`、清掉。

- [ ] **Step 1: 寫失敗的測試** `CastPoseHoldTests`：
  - `ShouldHold(true, 0)` 為 true；`ShouldHold(false, 0)`、`ShouldHold(true, 0.5f)` 為 false。
  - `FallbackSeconds(null) == 1.0`；`FallbackSeconds(0.3) == 1.0`；`FallbackSeconds(2.0) == 2.1`（精度 3 位）。
  - `ReleasesOn(PlayActionTimeline)`、`ReleasesOn(SetRenderVisibility)`、`ReleasesOn(CancelCast)` 為 true；`ReleasesOn(Targetable)`、`ReleasesOn(Tether)` 為 false。
- [ ] **Step 2: 跑測試確認失敗**（`CastPoseHold` 不存在，編譯失敗）。
- [ ] **Step 3: 實作 `CastPoseHold`，連結到測試專案。**
- [ ] **Step 4: 跑測試確認通過。**
- [ ] **Step 5: 接上 `SimActor`。**
  - `SimActor.Cast.cs` 新增欄位 `_heldCast`（`CastState`）與 `_heldCastFallback`（`SimScheduledAction`）。
  - `FinishCastDisplay`：`CastPoseHold.ShouldHold(Manager.HoldCastPoseUntilEffect, extraCastTime)` 為真時不呼叫 `FinalizeCastDisplay`，改成先 `ReleaseHeldCastPose()`（舊的）、記下 state、排 `FallbackSeconds(到 EffectCompletion 的秒數)` 的保底（節點名稱「技能 {id} 詠唱姿勢保底收尾」）。`CastState` 要多記 `ExtraCastSeconds` 與 `EffectAt`（排程器秒數，沒有自動結算時 null）。
  - `CancelCast` 開頭呼叫 `ReleaseHeldCastPose()`（涵蓋 `Cast`、`ExecuteAction`、`StopCasting`、`StopActiveCast`、`StopTargetedCast`、`Detach`）。
  - `PlayCastEffect`：通過 `_cast != state` 檢查後、`ExecuteCore` 前呼叫 `ReleaseHeldCastPose()`。
  - `SimActor.LoggedActions.cs`：`ExecuteActionEffect`、`ExecuteActionEffectAt`、`ActorMove`、`ActorSetPos` 開頭呼叫；`ActorControl` 在 `CastPoseHold.ReleasesOn(category)` 時呼叫。
  - `SimActor.cs`：`MoveTo`、`MoveNetworkTo` 開頭呼叫。
  - `ReleaseHeldCastPose` 鎖 `_castGate`；`_cast`、`HasPendingAction`、`RemainingCastTime` 的意思不變。
  - `U7a/Scene.cs` 建構子：`entities.HoldCastPoseUntilEffect = true;`（註解：繁中服分支，讀條後的停頓，先只用在絕 光暗未來殲滅戰）。
- [ ] **Step 6: 建置與全部測試**：0 錯誤 0 警告、全過。
- [ ] **Step 7: 提交**「讀條條結束後保持詠唱姿勢到出招（絕 光暗未來殲滅戰）」。

### Task 2: 轉場時間表與樂園絕技

**Files:**
- Create: `Simulant/Content/U7a/Data/TransitionData.cs`
- Create: `Simulant.Tests/TransitionDataTests.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`
- Modify: `Simulant/Content/U7a/Presets/P11UtopianSky.cs`

**Interfaces:**
- Produces: `internal static class TransitionData`（namespace `Simulant.Content.U7a.Data`），全部〔FF Logs〕9 場中位數，除非註明：
  - 絕對零度（零點＝開始讀條）：`AbsoluteZeroCastSeconds = 9.7f`、`AbsoluteZeroResolveAt = 9.97`、`GaiaAppearsAfterFreeze = 2.5`〔推論〕、`GaiaTetherAt = 33.65`、`CrystalTethersAt = 35.74`、`GaiaPosition = (100, 110)`、`GaiaHeading = π`（面北）。
  - 連線編號〔遊戲資料〕：`GaiaTether = 112`、`IceTether = 8`、`DarkCrystalTether = 37`。
  - P4→P5（零點＝P4 兩位首領無法選中）：`UsurperVisualAt = 8.74`、`UsurperVisualPosition = (94.5, 100)`、`UsurperVisualHeading = 0`（面南）、`PullInAt = 9.64`、`PullInPosition = (100, 115)`、`PullInHeading = π`、`KnockdownEndsAt = 76.85`。
  - 動作與招式編號：`UsurperVisual = 0x9D27`、`PullIn = 0x9D28`、`UtopianSkyVanishTimeline = 7740`、`UtopianSkyVanishDelay = 2.0`〔推論〕。
- [ ] **Step 1: 寫失敗的測試** `TransitionDataTests`：上面每個值 `Assert.Equal`（浮點精度 3 位）；另外驗證順序：`AbsoluteZeroCastSeconds < AbsoluteZeroResolveAt`、`GaiaTetherAt < CrystalTethersAt`、`UsurperVisualAt < PullInAt < KnockdownEndsAt < P4完整.TransitionToP5 的 77.1`（用常數 77.1 寫在測試裡並註明來源）。
- [ ] **Step 2: 跑測試確認失敗。**
- [ ] **Step 3: 實作 `TransitionData`，連結到測試專案。**
- [ ] **Step 4: 跑測試確認通過。**
- [ ] **Step 5: 樂園絕技**：`P11UtopianSky.cs` 的「絕命戰士消失」節點拿掉 `Play(Boss, 7737)`；新增 `ResolveAt + TransitionData.UtopianSkyVanishDelay` 節點 `Play(Boss, TransitionData.UtopianSkyVanishTimeline)`「絕命戰士維持離場（推論）」。註解寫明：招式本身的結束動作是 `hide/mon_sp005`〔遊戲資料〕，同一刻播 7737 會蓋掉。
- [ ] **Step 6: 建置與全部測試。**
- [ ] **Step 7: 提交**「樂園絕技：不在出招同一刻播傳送動作；轉場時間表」。

### Task 3: P2 絕對零度～永久冰晶的蓋婭與琳

**Files:**
- Modify: `Simulant/Content/U7a/Scene.cs`
- Modify: `Simulant/Content/U7a/Presets/P24AbsoluteZero.cs`
- Modify: `Simulant/Content/U7a/Presets/P3Full.cs`

**Interfaces:**
- Consumes: `TransitionData`（Task 2）。
- Produces（`Scene`）：
  - `internal SimActor Gaia { get; private set; }`
  - `internal void SpawnGaia(Vector2 position, float heading, Action<SimActor> ready)`：沿用 `SpawnClearActors` 蓋婭的 spec（BNpcBase 17830、`GaiaNameId`、同一組裝備、DisplayFlags 0x40008、CharacterDataFlags 0、不可選中、不在敵對列表、Scale 0.83），設定 `Gaia`。`SpawnClearActors` 改用同一個 spec 產生方法。
  - `internal void ReleaseGaia(double delaySeconds)`：`Gaia` 不是 null 時 `Despawn(delaySeconds)` 並設成 null。
  - `ClearPhaseActors()` 的保留名單加入 `Gaia`（不是 null 時）。
- [ ] **Step 1: `Scene` 加上蓋婭的生成、回收與保留。**
- [ ] **Step 2: `P24绝对零度`**：
  - `CastSeconds` 改成 `TransitionData.AbsoluteZeroCastSeconds`。
  - 新節點 `AbsoluteZeroResolveAt`：冰巫女本人 `ExecuteActionEffect(AbsoluteZero, Shiva, null, null, 1, 2.1f)` 並無法選中（取代 `RaidwideAt − 0.9` 的無法選中節點）。
  - `RaidwideAt` 的 0x9D8D 改由 `Scene.PlaceHelper(0, Center)` 放（傷害判定與 `IncomingHit` 不變）。
  - `FreezeArena` 不再 `SetRenderVisibility 0` 冰巫女（琳留在冰裡〔推論〕）；`BreakIceVeil` 時才隱藏冰巫女。
  - `PrepareAdditionalActors`：`Scene.Gaia` 是 null 時在 `Parked` 生成（計入 `WhenAllActorsReady` 的數量）。
  - `FreezeAt + GaiaAppearsAfterFreeze`：蓋婭 `ActorSetPos(GaiaPosition, GaiaHeading)` 後 `Play(Gaia, 7747)`。
  - `GaiaTetherAt`：蓋婭 `TetherTo(_iceVeil, GaiaTether)`。
  - `CrystalTethersAt`：光水晶、暗水晶 `TetherTo(_iceVeil, IceTether)`。光水晶之後照現有做法換成 84；光水晶倒下時 `CancelTether()`（現有）。
  - `KillLightCrystal` 最後一個倒下時：南側兩個暗水晶（索引 1、2：西南、東南）連線 37 到蓋婭；北側兩個（索引 0 西北、3 東北）連到同側南邊的暗水晶（0→1、3→2）〔推論〕。
  - `GaiaStrikes`：改由蓋婭本人 `ExecuteActionEffect(Icecrusher, _iceVeil, null, null, 1, 2.1f)`；蓋婭與四個暗水晶 `CancelTether()`。蓋婭不存在時退回輔助角色（保險）。
  - `BreakIceVeil` 的訊息改成「永久冰晶被擊碎。接下來是 P3。」。
  - 說明文字（Description）補一句演出〔推論〕的部分。
- [ ] **Step 3: `P3完整`**：`PrepareAdditionalActors` 先確保蓋婭在 `(100,110)` 面北（null 時 `SpawnGaia`，否則 `ActorSetPos`），再串接各段；`TargetableAt` 節點開頭 `Scene.ReleaseGaia(0)`（暗之巫女在她的位置出現）。
- [ ] **Step 4: 建置與全部測試。**
- [ ] **Step 5: 提交**「P2 絕對零度：蓋婭登場、水晶連線、琳留在冰裡」。

### Task 4: 全程 P4→P5 的演出

**Files:**
- Modify: `Simulant/Content/U7a/Scene.cs`（`ClearPhaseActors` 可多留一個實體）
- Modify: `Simulant/Content/U7a/Presets/FullRun.cs`

**Interfaces:**
- Consumes: `TransitionData`（Task 2）、`P4完整.TransitionToP5`。
- Produces: `Scene.ClearPhaseActors(SimActor keep = null)`。
- [ ] **Step 1:** `ClearPhaseActors` 加上可選的 `keep` 參數（加進保留名單）。
- [ ] **Step 2:** `FullRun.EndPhase`：`index == 3` 時先記住 `Scene.Shiva`、傳給 `ClearPhaseActors(keep: shiva)`，並呼叫 `PlayP4ToP5(shiva, originAt − P4完整.TransitionToP5)`：
  - `zero + UsurperVisualAt − 3`：希瓦 `MoveNetworkTo(UsurperVisualPosition)`。
  - `zero + UsurperVisualAt`：`ActorSetPos(位置, UsurperVisualHeading)` 後 `ExecuteActionEffect(UsurperVisual, shiva, heading, null, 1, 0.6f)`。
  - `zero + PullInAt`：`Scene.PlaceHelper(0, PullInPosition, PullInHeading).ExecuteActionEffect(PullIn, helper, PullInHeading, null, 1, 0.6f)`；`Scene.Party` 每個活著的成員 `SetStatus(StatusId.击倒, KnockdownEndsAt − PullInAt, 3783, Scene.Helpers[0])`（參數同 `Scene.PreparePandoraParty`；P5 開場自己的 2 秒擊倒會接在最後）。
  - `zero + KnockdownEndsAt`：希瓦 `Despawn()`〔推論〕。
  - 每個節點先檢查希瓦 `IsActive`。
- [ ] **Step 3: 建置與全部測試。**
- [ ] **Step 4: 提交**「全程 P4→P5：希瓦的演出招式與全隊擊倒」。

### Task 6: 其他轉場（使用者 2026-12-15 追加：P1 到 P5 所有轉場都要做）

FF Logs（9 場之一逐筆看過，邊界時間另以 9 場核對）：
- P1→P2：絕命戰士「死亡」事件（不是傳送離場），2.19 秒後冰巫女可選中；中間沒有演出招式。
- P2→P3：冰巫女身上的狀態 2056（無名稱、永久、作用不明）在絕對零度開始後 26.1 秒加上、碎冰擊命中（74.93）時解除；永久冰晶是「死亡」。
- P3→P4：暗之巫女自己放記憶終結 40300（全體 40335 前 0.09 秒），之後無法選中；5.39 秒後 P4 希瓦可選中。

**Files:** `P1Full.cs`、`U7aPreset.cs`、`P24AbsoluteZero.cs`、`P3Full.cs`、`TransitionData.cs`（加常數與測試）

- [ ] **Step 1: 測試**（`TransitionDataTests`）：`ShivaFrozenStatus == 2056`、`ShivaFrozenStatusAt == 26.1`、`MemorysEndSelfBeforeRaidwide == 0.09`、`AppearTimeline == 7747`、`LeaveTimeline == 7737`、`DefeatFadeOutAfter == 0.3`〔推論〕。先看它失敗，再加常數。
- [ ] **Step 2: P1 打倒**：照原作者潘朵拉的倒下寫法（`SetNetworkVitals(0)`、`ResetActionTimeline`、`DeathAnimation`、`SetStatus 2`、無法選中），`DefeatFadeOutAfter` 後 `DeadFadeOut`；拿掉 7737。
- [ ] **Step 3: 首領出場**：`U7aPreset` 顯示 `TransitionRevealed` 的實體時（全程的 `EmbedPhase` 與單獨練習的 `ParksBosses`）播 `AppearTimeline`〔推論，同原作者冰巫女重新出現的做法〕；P3 暗之巫女在 `TargetableAt` 顯示時也播。
- [ ] **Step 4: P2**：`ShivaFrozenStatusAt` 冰巫女加狀態 2056（永久），`GaiaHitAt` 解除；永久冰晶擊碎改成死亡動作（`TakeDamage(uint.MaxValue)`，同光水晶）。
- [ ] **Step 5: P3 結束**：記憶終結結算前 `MemorysEndSelfBeforeRaidwide` 秒由暗之巫女本人 `ExecuteActionEffect(MemorysEnd)`；`BossLeavesAt` 播 `LeaveTimeline`〔推論〕。
- [ ] **Step 6:** 建置、全部測試、提交「轉場：P1 首領倒下、首領出場動作、P2 冰封狀態、P3 記憶終結」。

### Task 7: 讀條結束後施放者自己的出招（讀條後停頓的根本原因）

保持詠唱姿勢後，施放者沒有送自己那一招的讀條，會在詠唱姿勢停 1 秒才收掉。

- [ ] **Step 1:** 用 FF Logs 9 場列出每個首領讀條（begincast）結束後，同一施放者同一招的 cast 事件相隔幾秒（中位數）。
- [ ] **Step 2:** 對照 U7a 預設：`executeOnFinish: false` 的首領讀條，之後沒有由同一角色送出同一招的，在 FF Logs 的時間補上本人的 `ExecuteActionEffect`（不重複送傷害判定）。
- [ ] **Step 3:** 建置、全部測試、提交。

### Task 5: 文件與待辦

**Files:**
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（或實際的絕 光暗未來殲滅戰頁）
- Modify: `docs/開發說明/` 對應頁（讀條流程、Scene 的蓋婭）
- Modify: `TC-PORT-TODO.md`（待實測項目，照設計的「需要使用者在遊戲裡確認」）
- [ ] **Step 1:** 更新三份文件，推論的部分寫明是推論。
- [ ] **Step 2:** 建置與全部測試。
- [ ] **Step 3:** 提交「文件：讀條後的停頓與轉場演出」，推送 dev。
