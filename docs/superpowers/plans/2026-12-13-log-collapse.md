# 執行日誌摺疊 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 主畫面下方的執行日誌可以點標題摺起來或展開，每次載入外掛都是摺起來的；摺起來時有新的「錯誤」就在標題列右邊跳提示。

**Architecture:** 「摺起來之後新增了哪些錯誤」的判斷放在不碰 WinForms 的 `Core/Logging/NewErrorTracker.cs`，由單元測試涵蓋。`LogView` 新增 partial 檔 `UI/LogView.Collapse.cs`，在建構式裡調整原作者的版面（不改 Designer 檔），負責箭頭、隱藏表格與搜尋列、提示。`SimulantUI` 新增 partial 檔 `UI/SimulantUI.LogCollapse.cs`，依 `LogView.Collapsed` 調整上下分隔容器 `workspace` 的分隔位置。

**Tech Stack:** C# 7.3、.NET Framework 4.8、WinForms、xUnit。

**Spec:** `docs/superpowers/specs/2026-12-13-log-collapse-design.md`

## Global Constraints

- C# 7.3、.NET Framework 4.8；建置 0 錯誤 0 警告、測試全過：`dotnet build Simulant\Simulant.csproj -c Release`、`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`。
- 不改 `LogView.Designer.cs`、`SimulantUI.Designer.cs`；版面在建構式之後用程式調整（同 `SimulantUI.Compact.cs` 的做法）。
- 新增或修改的程式加註解「繁中服分支新增」並寫明原因。
- 介面文字用臺灣繁體中文。標題：摺起來 `▸ 執行日誌`、展開 `▾ 執行日誌`。提示文字：`⚠ 外掛錯誤 N 則，點這裡查看`。
- 每次載入外掛都是摺起來的；不在設定檔存摺疊狀態或分隔線位置。
- 提示只算 `LogType.Error`；`LogType.Warning`（練習失誤也在這裡）不算。
- 提示：紅底（`Color.FromArgb(196, 58, 72)`）、字用 `WorkbenchTheme.Text`；不閃爍、不出聲、不自動展開。

## Review Focus

- 主視窗很矮（上方只剩 `Panel1MinSize` 174）時摺起來、展開：設定 `SplitterDistance`／`Panel2MinSize` 不能丟例外，超出範圍就夾到範圍內，範圍不存在就略過。→ Task 3 的手動檢查第 5 項。
- 視窗變窄讓標題列的篩選按鈕換行：摺起來的高度跟著變高，不能把第二排截掉。→ Task 2 的 `CollapsedHeight` 依目前寬度重算、寬度改變時重新套用；Task 3 手動檢查第 6 項。
- 在摺起來的狀態下取消勾選「錯誤」篩選後點提示：只展開，捲到最後一則，不丟例外。→ Task 2 Step 3。
- 外掛剛載入、還沒 `Bind` 之前就記下的錯誤（例如遊戲資料載入失敗）：第一次重新整理就跳提示。→ Task 1 測試 `Errors_logged_before_the_first_collapse_baseline_count`。
- 摺起來期間日誌超過每類 30000 則上限、舊的被丟掉：計數照樣正確。→ Task 1 測試 `Baseline_items_that_were_dropped_do_not_matter`。

---

### Task 1: 摺起來之後新增的錯誤（純邏輯）

**Files:**
- Create: `Simulant/Core/Logging/NewErrorTracker.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（加 `<Compile Include="..\Simulant\Core\Logging\NewErrorTracker.cs" Link="Linked\NewErrorTracker.cs" />`）
- Test: `Simulant.Tests/NewErrorTrackerTests.cs`

**Interfaces:**
- Consumes: `Simulant.Core.LogItem`、`LogType`（`Core/PluginLog.cs`，測試專案已經連結）。
- Produces（namespace `Simulant.Core.Logging`）：
  - `internal sealed class NewErrorTracker`
    - `internal bool Tracking { get; }`：`Start` 之後、`Stop` 之前為 true。
    - `internal void Start(IEnumerable<LogItem> existingErrors)`：記下目前已有的錯誤物件（參考相等），之後的 `Check` 只算不在這份清單裡的。傳 null 視為空。
    - `internal void Stop()`：清掉基準，`Tracking` 變 false。
    - `internal NewErrors Check(IEnumerable<LogItem> errors)`：`errors` 是依加入順序排列的錯誤；沒有 `Tracking` 時回傳 `NewErrors.None`。只算 `Type == LogType.Error` 的項目。
    - `internal static string HintText(int count)` → `"⚠ 外掛錯誤 " + count + " 則，點這裡查看"`
    - `internal static string Describe(LogItem item)` → `HH:mm:ss` 時間、一個空白、訊息的第一行；第一行超過 200 字元時截成 200 字元加「…」。
  - `internal struct NewErrors`：`int Count`、`LogItem First`（最早加入的新錯誤）、`LogItem Latest`（最後加入的）；`static readonly NewErrors None`（Count 0、兩者 null）。

- [ ] **Step 1: 寫失敗的測試** `Simulant.Tests/NewErrorTrackerTests.cs`（`Error(string msg)` 是測試內的小工具，建 `new LogItem { Type = LogType.Error, Message = msg, Timestamp = ... }`）

```csharp
[Fact] Not_tracking_reports_nothing()
    // new tracker；Check([e1]) → Count 0、First null
[Fact] Errors_present_at_start_are_not_counted()
    // Start([e1, e2]); Check([e1, e2]).Count == 0
[Fact] Errors_added_after_start_are_counted_with_first_and_latest()
    // Start([e1]); r = Check([e1, e2, e3]); Count 2, Same(e2, r.First), Same(e3, r.Latest)
[Fact] Warnings_are_not_counted()
    // Start([]); Check([warning, e1]) → Count 1、Same(e1, First)
[Fact] Errors_logged_before_the_first_collapse_baseline_count()
    // Start(new LogItem[0]); Check([e1]).Count == 1   ← 載入時還沒有日誌就摺起來
[Fact] Stop_clears_the_baseline()
    // Start([e1]); Stop(); False(Tracking); Check([e1, e2]).Count == 0
[Fact] Restarting_uses_the_new_baseline()
    // Start([]); Check([e1]) Count 1; Start([e1]); Check([e1, e2]) Count 1、Same(e2, First)
[Fact] Baseline_items_that_were_dropped_do_not_matter()
    // Start([e1, e2]); Check([e2, e3]) → Count 1、Same(e3, First)   ← e1 因上限被丟掉
[Fact] Null_inputs_are_empty()
    // Start(null); Check(null) → Count 0
[Fact] Hint_text()
    // Equal("⚠ 外掛錯誤 3 則，點這裡查看", NewErrorTracker.HintText(3))
[Fact] Describe_uses_time_and_first_line()
    // Timestamp 2026-12-13 21:05:09，Message "時間軸節點「X」執行失敗：Boom\r\n   at A.B()"
    // → "21:05:09 時間軸節點「X」執行失敗：Boom"
[Fact] Describe_truncates_long_first_line()
    // Message = new string('字', 250) → 結果是 "HH:mm:ss " + 200 個「字」+ "…"
```

- [ ] **Step 2: 跑測試，確認失敗**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter NewErrorTrackerTests`
Expected: 編譯失敗，找不到 `NewErrorTracker`。

- [ ] **Step 3: 實作 `NewErrorTracker`、`NewErrors`**（`Simulant/Core/Logging/NewErrorTracker.cs`）

基準用 `HashSet<LogItem>`（預設參考相等；`LogItem` 沒有覆寫 `Equals`）。時間格式用 `CultureInfo.InvariantCulture`。類別摘要註解寫「繁中服分支新增：執行日誌摺起來時的錯誤提示，見 docs/superpowers/specs/2026-12-13-log-collapse-design.md」。

- [ ] **Step 4: 跑測試，確認通過**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`
Expected: 全部通過。

- [ ] **Step 5: 提交**

```bash
git add Simulant/Core/Logging/NewErrorTracker.cs Simulant.Tests/NewErrorTrackerTests.cs Simulant.Tests/Simulant.Tests.csproj
git commit -m "執行日誌摺疊：摺起來之後新增錯誤的計數（核心邏輯與測試）"
```

---

### Task 2: 日誌頁的摺疊、提示與主畫面分隔位置

**Files:**
- Create: `Simulant/UI/LogView.Collapse.cs`
- Create: `Simulant/UI/SimulantUI.LogCollapse.cs`
- Modify: `Simulant/UI/LogView.cs`（建構式最後呼叫 `ApplyCollapsibleLayout()`；`RefreshPendingLogs` 改成摺起來時只更新數量與提示）
- Modify: `Simulant/UI/SimulantUI.cs`（建構式 `ApplyCompactLayout();` 之後呼叫 `ApplyLogCollapse();`）

**Interfaces:**
- Consumes: Task 1 的 `NewErrorTracker`、`NewErrors`、`HintText`、`Describe`。
- Produces（`LogView`）：
  - `internal bool Collapsed { get; }`：建構完成時為 true。
  - `internal void SetCollapsed(bool collapsed)`：狀態相同時不做事。
  - `internal int CollapsedHeight { get; }`：`logCard.Padding.Vertical` 加標題列在目前寬度下的偏好高度（摺起來時標題列下邊距為 0）。
  - `internal event Action CollapsedChanged`：`SetCollapsed` 改變狀態後觸發；摺起來時寬度改變造成 `CollapsedHeight` 改變也觸發。
- Produces（`SimulantUI`）：`private void ApplyLogCollapse()`。

- [ ] **Step 1: `LogView.Collapse.cs` 的版面**

`ApplyCollapsibleLayout()`：
- 新增 `_header`（TableLayoutPanel，2 欄：Percent 100、AutoSize；1 列；`AutoSize = true`、`Dock = Fill`、`Margin = new Padding(0, 0, 0, 8)`）。把 `toolbar` 從 `tableLog` 移到 `_header` 第 0 欄（`toolbar.Margin = Padding.Empty`），`_header` 放回 `tableLog` 的 (0, 0)。
- 提示 `_lblErrorHint`（`LabelEx`，`AutoSize = true`、`Anchor = Right`、`Padding = new Padding(8, 4, 8, 4)`、`Margin = new Padding(8, 2, 0, 5)`、`Cursor = Hand`、`Visible = false`、背景與字色見 Global Constraints、`AccessibleName = "外掛錯誤提示"`）放在 `_header` 第 1 欄；用一個 `ToolTip(components)` 顯示 `Describe(latest)`。
- `lblLogTitle`：寬度改成能放下「▾ 執行日誌」（`AutoSize = true` 或量字寬），`Cursor = Hand`，`AccessibleName = "執行日誌（點一下摺起來或展開）"`，Click 切換 `SetCollapsed(!Collapsed)`。`_lblErrorHint` 的 Click → `SetCollapsed(false)`。
- 最後套用摺起來的狀態：`Collapsed = true`，並 `_newErrors.Start(空)`。

- [ ] **Step 2: 摺起來／展開**

`SetCollapsed(true)`：標題改 `▸ 執行日誌`；`dgvLog`、`logSearch` 隱藏，`tableLog.RowStyles[1]`、`[2]` 改成 `Absolute 0`；`_header` 下邊距 0；`_newErrors.Start(_host?.PluginLog.Snapshot()[LogType.Error] ?? 空)`；提示隱藏；觸發 `CollapsedChanged`。

`SetCollapsed(false)`：先記下 `var target = _newErrors.Check(目前快照的錯誤).First`，再 `_newErrors.Stop()`；提示隱藏；標題改 `▾ 執行日誌`；列高還原成 Designer 的值（`Percent 100`、`Absolute 41`），兩者顯示，`_header` 下邊距 8；觸發 `CollapsedChanged`；`BeginInvoke` 一個在版面完成後執行的方法：重新取快照、`UpdateLogCounts()`、`ApplyLogFilter()`，然後捲動（Step 3）。

`OnSizeChanged`：摺起來時若 `CollapsedHeight` 和上次觸發時不同，觸發 `CollapsedChanged`。

- [ ] **Step 3: 展開後捲動**

`target` 在 `_virtualData` 裡（`ReferenceEquals`）：清除選取、選取該列、`CurrentCell` 設成該列第 0 格、`FirstDisplayedScrollingRowIndex = Math.Max(0, index - 2)`。不在（被篩選濾掉或沒有新錯誤）：捲到最後一列。兩種都要像 `ReplaceLogRows` 一樣先檢查 `dgvLog.DisplayedRowCount(false) > 0`，並接住 `InvalidOperationException`。列數為 0 時不捲。

- [ ] **Step 4: 摺起來時的重新整理**

`RefreshPendingLogs`：取快照、`UpdateLogCounts()` 照舊；`Collapsed` 時不呼叫 `ApplyLogFilter()`，改呼叫 `UpdateErrorHint()`：`var r = _newErrors.Check(錯誤清單)`；`r.Count > 0` 時顯示提示、文字 `HintText(r.Count)`、tooltip `Describe(r.Latest)`，否則隱藏。這段改動加「繁中服分支新增」註解。

- [ ] **Step 5: `SimulantUI.LogCollapse.cs`**

欄位：`private double _logSplitRatio = 316.0 / 656;`（Designer 的分隔位置／高度，第一次展開用）、`private bool _logCollapsedApplied;`、`private const int ExpandedLogMinSize = 150;`（Designer 的 `Panel2MinSize`）。

`ApplyLogCollapse()`：訂閱 `logView.CollapsedChanged += ApplyLogSplit;`，再呼叫一次 `ApplyLogSplit()`。

`ApplyLogSplit()`：
- 摺起來：第一次（`!_logCollapsedApplied`）先記 `_logSplitRatio = (double)workspace.SplitterDistance / workspace.Height`（Height > 0 時）。然後 `workspace.Panel2MinSize = logView.CollapsedHeight` → `FixedPanel = FixedPanel.Panel2` → `SplitterDistance = Height - SplitterWidth - CollapsedHeight`（夾在 `[Panel1MinSize, Height - SplitterWidth - Panel2MinSize]`，範圍不存在就略過）→ `IsSplitterFixed = true`；`_logCollapsedApplied = true`。
- 展開：`IsSplitterFixed = false`、`FixedPanel = FixedPanel.None`；`SplitterDistance = (int)Math.Round(Height * _logSplitRatio)`，夾在 `[Panel1MinSize, Height - SplitterWidth - ExpandedLogMinSize]`；再 `Panel2MinSize = ExpandedLogMinSize`（空間不夠放 150 時保留目前的最小值）；`_logCollapsedApplied = false`。
- 檔案開頭註解：繁中服分支新增、使用者要求（2026-12-13）、每次載入摺起來、不存設定。

- [ ] **Step 6: 建置**

Run: `dotnet build Simulant\Simulant.csproj -c Release`
Expected: 0 錯誤、0 警告。

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`
Expected: 全部通過。

- [ ] **Step 7: 提交**

```bash
git add Simulant/UI/LogView.Collapse.cs Simulant/UI/LogView.cs Simulant/UI/SimulantUI.LogCollapse.cs Simulant/UI/SimulantUI.cs
git commit -m "執行日誌摺疊：點標題摺起來或展開、預設摺起來、摺起來時的錯誤提示"
```

---

### Task 3: 文件與實測清單

**Files:**
- Modify: `docs/使用說明/02-基本操作.md`（「### 下方「執行日誌」」一節）
- Modify: `docs/開發說明/02-程式結構與慣例.md`（「### 精簡介面（2026-12-13）」一節）
- Modify: `TC-PORT-TODO.md`（最上面加一節，`最後更新` 維持 2026-12-13）

- [ ] **Step 1: 使用說明**：在「下方「執行日誌」」最前面加：
  - 載入外掛時是摺起來的，只顯示標題列與各類的數量；點「▸ 執行日誌」展開，點「▾ 執行日誌」摺起來。摺起來時上方的區域會變大，分隔線不能拖；展開後回到摺起來之前的高度。
  - 摺起來時外掛出錯（「錯誤」類，例如時間軸節點執行失敗、清理失敗、防火牆開啟失敗），標題列右邊出現紅色的「⚠ 外掛錯誤 N 則，點這裡查看」；滑鼠移上去看最新一則，點一下展開並跳到第一則。練習時的失誤（陣亡、全滅）記在「警告」，不會跳提示。
  - 摺起來時日誌照樣記錄、照樣寫進日誌檔。

- [ ] **Step 2: 開發說明**：在「精簡介面」一節加一項「執行日誌摺疊」：`UI/LogView.Collapse.cs`（`ApplyCollapsibleLayout`、`SetCollapsed`、`CollapsedChanged`、摺起來時 `RefreshPendingLogs` 不重建表格）、`UI/SimulantUI.LogCollapse.cs`（`workspace` 的 `FixedPanel`／`IsSplitterFixed`／分隔比例）、`Core/Logging/NewErrorTracker.cs`（以摺起來那一刻的錯誤物件為基準，只算 `LogType.Error`）；寫明不存設定、每次載入摺起來，以及 ACT 層級未處理的例外只進日誌檔、不會跳提示。

- [ ] **Step 3: TC-PORT-TODO.md**：新增「## 2026-12-13：執行日誌摺疊（未實測）」，說明需求、設計文件路徑，狀態 🟡（`NewErrorTracker` 有單元測試，介面只確認過能編譯），實測項目：
  1. 載入外掛後日誌是摺起來的，上方區域佔滿。
  2. 點標題展開、再點摺起來；展開時捲到最新一則。
  3. 拖分隔線改變高度後摺起來再展開，回到拖過的高度。
  4. 摺起來時用會出錯的情況（例如防火牆沒開就開始模擬、或觸發一則「錯誤」）確認提示出現、數字正確、滑鼠移上去看得到內容；點提示後展開並選取第一則新錯誤；再摺起來，提示不再出現。
  5. 把主視窗拉到很矮，摺起來與展開都不會出錯。
  6. 視窗拉窄到篩選按鈕換行時，摺起來的標題列沒有被截掉。
  7. 練習失誤（陣亡、全滅）不會跳提示。
  8. 125%、150% 顯示比例下標題列與提示正常。

- [ ] **Step 4: 提交**

```bash
git add docs/使用說明/02-基本操作.md docs/開發說明/02-程式結構與慣例.md TC-PORT-TODO.md
git commit -m "執行日誌摺疊：使用說明、開發說明與實測清單"
```
