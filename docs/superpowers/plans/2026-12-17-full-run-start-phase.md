# 全程「起始階段」Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 「P1～P5 全程」可以從 P2～P5 的開頭開始，一路打到過本。

**Architecture:** 沿用全程換階段的 `BeginPhase`／`EmbedPhase`。起始階段不是 P1 時不建立 `P1完整`，開場直接換場地，把全程的零點當成該階段的零點。倒數從 `P1完整` 抽到 `U7aPreset` 共用。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit

**Spec:** `docs/superpowers/specs/2026-12-17-full-run-start-phase-design.md`

## Global Constraints

- 0 錯誤、0 警告、測試全過；介面與訊息用臺灣繁體中文；改動標「繁中服分支」。
- 起始階段是 P1 時，節點的順序、時間與亂數不變。
- 測試專案只能連結不依賴遊戲與 WinForms 的檔案。

## Review Focus

- 重播跳轉到 P2～P5（起始階段也不是 P1）：只能由 `BuildReplaySeekToPhase` 開始一次階段。
- 倒數比預留的 4 秒短或為 0：仍有 4 秒讓首領就緒。
- 倒數 1 秒：沒有逐秒訊息，只有開始與結束。
- 舊重播檔沒有這個選項：列舉的預設值必須是 P1（0）。
- `轉場測試` 是全程的子類別：不受起始階段影響。

---

### Task 1: 純邏輯

**Files:** Create `Simulant/Content/U7a/Data/FullRunStart.cs`；Test `Simulant.Tests/FullRunStartTests.cs`；Modify `Simulant.Tests/Simulant.Tests.csproj`

**Interfaces — Produces:**
- `enum FruStartPhase { P1 = 0, P2, P3, P4, P5 }`
- `FullRunStart.PhaseIndex(FruStartPhase) : int`（P1 → −1，P2～P5 → 0～3，對應 `全程.PhaseNames`）
- `FullRunStart.LeadIn(int countdown) : double`（`max(4, countdown)`）
- `FullRunStart.CountdownTicks(int countdown) : IReadOnlyList<int>`（逐秒訊息的剩餘秒數，最多 5 到 1，不含倒數本身）

- [x] 寫測試並確認失敗 → 實作 → 確認通過

### Task 2: 接上全程

**Files:** Modify `P1Full.cs`、`U7aPreset.cs`、`FullRun.cs`

- [x] `U7aPreset.ScheduleCountdown(int countdown, int countdownSound, int startSound, string what = "戰鬥")`；P1 完整改呼叫它，訊息與時間不變
- [x] `全程`：選項 `StartPhase`；`PrepareExercise`／`PrepareBosses`／`InitialPartyPosition`／`PrepareAdditionalActors`／`OpeningLeadIn`／`BeforeMainTimeline`／`BuildExercise` 依 `_startPreset` 分流；`Scene.KeepEnmity = true`（同從 P1 打過來時）
- [x] 建置 0 警告、測試全過

### Task 3: 文件

**Files:** `docs/使用說明/03`、`docs/使用說明/07`、`docs/開發說明/03`、`docs/開發說明/06`、`docs/更新紀錄.md`、`TC-PORT-TODO.md`

- [x] 更新 → 提交推送 → 合併到主資料夾並建置
