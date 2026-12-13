# 錯誤回報 實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 玩家在外掛裡寫問題描述，按一下就把日誌、重播檔與目前狀態打包成 `Report-<時間>.zip`，並用檔案總管打開所在資料夾、選取該檔。

**Architecture:** 打包邏輯（挑日誌檔、組 `report.txt`、寫壓縮檔、清舊檔）放在不碰 WinForms 的 `Core/Logging/BugReport.cs`，由單元測試涵蓋；視窗 `UI/BugReportForm.cs` 只負責收集輸入、在背景呼叫打包、打開資料夾。入口在主選單與執行日誌的右鍵選單。

**Tech Stack:** C# 7.3、.NET Framework 4.8、WinForms、`System.IO.Compression`（`ZipArchive`）、xUnit。

**Spec:** `docs/superpowers/specs/2026-12-13-bug-report-design.md`

## Global Constraints

- C# 7.3、.NET Framework 4.8；建置 0 錯誤 0 警告、測試全過：`dotnet build Simulant\Simulant.csproj -c Release`、`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`。
- 介面、日誌、`report.txt` 全部用臺灣繁體中文。
- 產生的檔名、資料夾名、壓縮檔內的路徑只用英數字：`Reports`、`Report-yyyyMMdd-HHmmss.zip`、`report.txt`、`logs/`、`replays/`。
- 回報檔放在日誌資料夾（`SimulantLogs`）底下的 `Reports`；只保留最近 20 個。
- 建立完成後：用檔案總管打開所在資料夾並選取該檔（`explorer.exe /select,"<路徑>"`）；執行日誌寫「已建立回報檔：<檔名>（<大小>）」。
- 新增或修改的程式加註解「繁中服分支新增」並寫明原因。
- 讀日誌與重播檔一律用 `FileShare.ReadWrite | FileShare.Delete`（模擬進行中檔案正在寫）。
- `.txt` 輸出用帶 BOM 的 UTF-8、換行 `\r\n`。

## Review Focus

1. 勾選的檔案在打包前被刪掉或被鎖住（例如開新一場時自動清掉舊重播檔）→ 略過那個檔，壓縮檔照樣產生，`report.txt` 的附檔清單寫「無法附上：<路徑>（<原因>）」。（Task 1 測試）
2. 模擬進行中，日誌與重播檔正被另一個寫入者開著 → 照樣讀得到並打包。（Task 1 測試）
3. 「輸出日誌檔」關閉或寫檔失敗（沒有目前的日誌檔）→「這次啟動的日誌」停用並寫明原因，其他東西照樣能打包。（Task 1 測試挑檔函式回傳空清單；Task 2 介面處理）
4. 同一秒建立兩個回報、或 `Reports` 資料夾還不存在 → 自動建資料夾，第二個檔名加 `_2`，不覆蓋。（Task 1 測試）
5. 描述含 `\n` 換行、或只填空白 → `report.txt` 換行一律 `\r\n`；只有空白時「建立回報檔」不能按。（Task 1 測試換行；Task 2 介面處理空白）

---

### Task 1: 打包邏輯 `BugReport`

**Files:**
- Create: `Simulant/Core/Logging/BugReport.cs`
- Modify: `Simulant/Simulant.csproj`（加 `<Reference Include="System.IO.Compression" />`）
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（加同一個 Reference，並加 `<Compile Include="..\Simulant\Core\Logging\BugReport.cs" Link="Linked\BugReport.cs" />`）
- Test: `Simulant.Tests/BugReportTests.cs`

**Interfaces:**
- Consumes: `LogFileFormat.FilePrefix`（`"Simulant-"`）、`LogFileFormat.FileExtension`（`".log"`）、`LogFileFormat.IsLogFileName(string)`、`SimReplayFiles.UniquePath(string directory, string fileName)`（測試專案已連結這兩個檔）。
- Produces（命名空間 `Simulant.Core.Logging`）：

```csharp
internal sealed class BugReportAttachment
{
    internal string Path;    // 來源檔的完整路徑
    internal string Folder;  // 壓縮檔裡的資料夾："logs" 或 "replays"
    internal string Note;    // 附在清單後面的說明（重播檔的開始時間、預設、結果）；可為 null
}

internal sealed class BugReportContent
{
    internal DateTime CreatedAt;
    internal string Description;                       // 必填
    internal string Steps;                             // 可為 null 或空白
    internal IReadOnlyList<string> Environment;        // 每行一項
    internal IReadOnlyList<string> State;              // null＝沒有勾「目前狀態」
    internal IReadOnlyList<BugReportAttachment> Attachments;
}

internal static class BugReport
{
    internal const string FolderName = "Reports";
    internal const int Keep = 20;
    internal const string FilePrefix = "Report-";
    internal const string Extension = ".zip";
    internal const string TextEntryName = "report.txt";

    internal static string FileName(DateTime createdAt);    // "Report-20261213-213012.zip"
    internal static IReadOnlyList<string> CurrentRunLogs(IEnumerable<string> fileNames, string currentFileName);
    internal static IReadOnlyList<string> PreviousRunLogs(IEnumerable<string> fileNames, string currentFileName);
    internal static string ComposeText(BugReportContent content, IReadOnlyList<string> skipped);
    internal static string Create(BugReportContent content, string reportsDirectory);   // 回傳壓縮檔路徑
    internal static int Prune(string reportsDirectory, int keep);                       // 回傳刪除數
}
```

規則：
- 一次啟動的日誌：`Simulant-<yyyyMMdd-HHmmss>.log` 是第 1 個檔，`Simulant-<同一時間>.<N>.log` 是第 N 個；同一個「時間」就是同一次啟動。`CurrentRunLogs`／`PreviousRunLogs` 只看檔名（不碰檔案系統），只收 `IsLogFileName` 為真的；回傳依分檔序號由小到大（第 1 個、.2、.3…）。
- `currentFileName` 為 null（日誌檔關閉）：`CurrentRunLogs` 回傳空清單；`PreviousRunLogs` 回傳資料夾裡最新一次啟動的全部分檔。
- `PreviousRunLogs`：時間早於目前這次的啟動裡最新的一次；沒有就回傳空清單。
- `Create`：建資料夾 → `SimReplayFiles.UniquePath(reportsDirectory, FileName(content.CreatedAt))` → 逐一以共用讀取開啟附檔並寫成 `<Folder>/<檔名>`（同一個資料夾裡檔名重複時，第二個加 `_2`，規則同 `UniquePath`）→ 打不開的附檔（`IOException`、`UnauthorizedAccessException`）記進 `skipped`（格式 `"<Folder>/<檔名>（<例外訊息>）"`）並略過 → 最後寫 `report.txt`（`ComposeText(content, skipped)`）。過程中丟出例外時刪掉寫到一半的壓縮檔再往外丟。
- `Prune`：只看 `Reports` 本層、檔名符合 `Report-*.zip` 的檔案，依檔名（序數比較）刪掉最舊的直到剩 `keep` 個；刪不掉的略過。

`report.txt` 的格式（照抄，`<>` 是代入值）：

```
Simulant 問題回報
建立時間：<yyyy-MM-dd HH:mm:ss>

== 發生了什麼事 ==
<Description>

== 怎麼重現／原本預期會怎樣 ==
<Steps；空白時寫「（未填寫）」>

== 環境 ==
<Environment 每項一行>

== 目前狀態 ==
<State 每項一行；State 為 null 時整段（含標題與前面的空行）省略>

== 附上的檔案 ==
<每個附檔一行：「<Folder>/<檔名>」，Note 不是空的時加「　<Note>」（全形空格）；沒有附檔時寫「（沒有）」>
<skipped 每項一行：「無法附上：<skipped 項目>」>
```

- [ ] **Step 1: 寫失敗的測試** `Simulant.Tests/BugReportTests.cs`（照 `ReplayLibraryTests` 的暫存資料夾寫法，`IDisposable` 清掉）

```csharp
[Fact] FileName_uses_ascii_timestamp()
    // BugReport.FileName(new DateTime(2026,12,13,21,30,12)) == "Report-20261213-213012.zip"

[Fact] CurrentRunLogs_returns_every_part_of_the_current_run_in_part_order()
    // names: "Simulant-20261213-143127.log", "Simulant-20261213-171033.3.log", "Simulant-20261213-171033.log",
    //        "Simulant-20261213-171033.2.log", "notes.txt"
    // current "Simulant-20261213-171033.2.log"
    // == { "Simulant-20261213-171033.log", "Simulant-20261213-171033.2.log", "Simulant-20261213-171033.3.log" }

[Fact] PreviousRunLogs_returns_the_newest_earlier_run()
    // names: "Simulant-20261212-160537.log", "Simulant-20261213-143127.log", "Simulant-20261213-143127.2.log",
    //        "Simulant-20261213-171033.log"
    // current "Simulant-20261213-171033.log"
    // == { "Simulant-20261213-143127.log", "Simulant-20261213-143127.2.log" }

[Fact] PreviousRunLogs_without_current_file_returns_the_newest_run()
    // current null, names 同上 → { "Simulant-20261213-171033.log" }；CurrentRunLogs(names, null) 為空

[Fact] PreviousRunLogs_is_empty_when_there_is_no_earlier_run()
    // names: { "Simulant-20261213-171033.log" }, current 同名 → 空

[Fact] ComposeText_lists_sections_and_attachments()
    // Description "第一行\n第二行"、Steps null、Environment {"外掛版本：X"}、State {"預設：P1～P5 全程"}、
    // Attachments { logs/Simulant-20261213-171033.log（Note null）, replays/20261213-163432_1238_1.simrec（Note "2026-12-13 16:34:32　P1～P5 全程　完成"） }、
    // skipped { "replays/gone.simrec（找不到檔案）" }
    // 斷言：含 "第一行\r\n第二行"；不含單獨的 "\n"（所有 \n 前面都是 \r）；含 "（未填寫）"；含 "== 目前狀態 ==\r\n預設：P1～P5 全程"；
    //      含 "logs/Simulant-20261213-171033.log\r\n"；含 "replays/20261213-163432_1238_1.simrec　2026-12-13 16:34:32　P1～P5 全程　完成"；
    //      含 "無法附上：replays/gone.simrec（找不到檔案）"

[Fact] ComposeText_omits_state_section_when_not_requested()
    // State null → 不含 "== 目前狀態 =="；Attachments 空 → 含 "== 附上的檔案 ==\r\n（沒有）"

[Fact] Create_writes_report_and_attachments_into_zip()
    // 在暫存資料夾建 a.log（內容 "log"）、b.simrec（內容 "rec"）；Create 到 <tmp>\Reports（資料夾還不存在）
    // 斷言：回傳 <tmp>\Reports\Report-20261213-213012.zip；用 ZipFile/ZipArchive 讀：entries 恰為 {"logs/a.log","replays/b.simrec","report.txt"}；
    //      logs/a.log 內容 "log"；report.txt 以 UTF-8 BOM 開頭並含 "Simulant 問題回報"

[Fact] Create_reads_files_that_are_still_being_written()
    // 用 new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read) 開著 a.log 並寫入 "live"、Flush，在 using 內呼叫 Create
    // 斷言：logs/a.log 內容 "live"

[Fact] Create_skips_missing_attachments_and_notes_them()
    // Attachments 包含不存在的 replays/gone.simrec
    // 斷言：壓縮檔建立成功；沒有 replays/gone.simrec 這個 entry；report.txt 含 "無法附上：replays/gone.simrec"

[Fact] Create_does_not_overwrite_a_report_made_in_the_same_second()
    // 同一個 CreatedAt 呼叫兩次 → 第二個是 Report-20261213-213012_2.zip，兩個檔都在

[Fact] Prune_keeps_the_newest_reports_only()
    // Reports 裡有 Report-20261201-000000.zip、Report-20261202-000000.zip、Report-20261203-000000.zip、other.txt
    // Prune(dir, 2) == 1；剩 1202、1203 與 other.txt
```

- [ ] **Step 2: 執行測試，確認失敗**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter FullyQualifiedName~BugReportTests`
Expected: 編譯失敗，`BugReport` 不存在。

- [ ] **Step 3: 實作 `Simulant/Core/Logging/BugReport.cs`，兩個 csproj 加 `System.IO.Compression` 參考，測試專案連結這個檔**

用 `ZipArchive(stream, ZipArchiveMode.Create)` 加 `CreateEntry(name, CompressionLevel.Optimal)`，不用 `ZipFile`（才不需要 `System.IO.Compression.FileSystem`）。檔案開頭註解寫明這是繁中服分支新增的錯誤回報。

- [ ] **Step 4: 執行測試，確認通過**

Run: `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`
Expected: 全部通過（含原有測試）。

- [ ] **Step 5: 建置主專案**

Run: `dotnet build Simulant\Simulant.csproj -c Release`
Expected: 0 個錯誤、0 個警告。

- [ ] **Step 6: Commit**

```bash
git add Simulant/Core/Logging/BugReport.cs Simulant/Simulant.csproj Simulant.Tests/Simulant.Tests.csproj Simulant.Tests/BugReportTests.cs
git commit -m "錯誤回報：打包日誌、重播檔與說明成壓縮檔（核心邏輯與測試）"
```

---

### Task 2: 回報視窗、入口與文件

**Files:**
- Create: `Simulant/UI/BugReportForm.cs`
- Create: `Simulant/UI/PresetControl.BugReport.cs`（`PresetControl` 的 partial）
- Modify: `Simulant/Core/Logging/PluginHost.FileLog.cs`（`DescribeEnvironment`、`ResolveLogDirectory` 由 `private` 改 `internal`）
- Modify: `Simulant/UI/SimulantUI.cs`（主選單在「配置」之後加「回報問題…」；新增 `OpenBugReport()`；訂閱 `logView.BugReportRequested`）
- Modify: `Simulant/UI/LogView.cs`（右鍵選單「開啟日誌資料夾」之後加「回報問題…」）
- Modify: `docs/使用說明/08-疑難排解.md`、`docs/使用說明/02-基本操作.md`、`docs/開發說明/02-程式結構與慣例.md`、`TC-PORT-TODO.md`

**Interfaces:**
- Consumes: Task 1 的 `BugReport`、`BugReportContent`、`BugReportAttachment`；`PluginHost.FileLog`（`.Directory`、`.CurrentPath`、`.Drain(int)`）、`PluginHost.ResolveReplayDirectory()`、`PluginHost.LogRuntime/LogWarning`；`ReplayLibrary.List(string)`、`ReplaySummary.Read(string).Describe()`（`ReplayListRow.Started/Preset/Result`）；`ClientLayout.Active.DisplayName`。
- Produces:
  - `PluginHost.DescribeEnvironment()`：`internal IEnumerable<string>`（內容不變）；`PluginHost.ResolveLogDirectory()`：`internal string`（內容不變）。
  - `PresetControl.DescribeForReport()`：`internal IReadOnlyList<string>`。
  - `LogView.BugReportRequested`：`internal event Action`。
  - `SimulantUI.OpenBugReport()`：`internal void`。
  - `BugReportForm(PluginHost host, IReadOnlyList<string> state)`：`internal sealed class BugReportForm : FormEx`。

`PresetControl.DescribeForReport()` 回傳的行（照抄文字，`<>` 代入）：
- `目前區域：<GameMain.Instance.CurrentTerritoryTypeId.Get()>`；讀不到（未連線、例外）寫 `目前區域：無法讀取`。
- `已載入模擬區域：是`／`否`（`_host.ZoneService?.IsInSimulatedTerritory`）。
- 沒選預設時 `預設：未選擇`，並到此為止（後面的行不寫）。
- `預設：<_preset.Name>（<_preset.GetType().FullName>，區域 <_preset.TerritoryId>）`
- `模擬：進行中`／`未進行`（`_session?.IsRunning`），重播中寫 `模擬：重播中`（`_replayRun?.Session` 就是 `_session` 且正在跑）。
- `選項：` 後面每個 `_preset.AllOptions` 裡 `SerializeCurrentValue()` 不是 null 的選項一行 `　<option.Label?.Text ?? option.PropertyName> = <值>`（全形空格開頭）。
- `種子欄：<_txtSeed.Text.Trim()；空白寫「留空」>`、`上一場種子：<_lastAttempt?.Seed；沒有寫「無」>`、`連續練習：<_numRepeat.Value> 輪`。

`BugReportForm` 的行為：
- 版面照設計文件的介面草圖：兩個多行文字框（`TextBoxEx`，`Multiline = true`，`ScrollBars = Vertical`，`AcceptsReturn = true`）；勾選「這次啟動的日誌」「上一次啟動的日誌（ACT 當掉重開後勾這個）」「目前的區域、預設、選項、種子、職能、模式」；重播檔清單（`DataGridViewEx`，第一欄勾選框，其餘欄「開始時間」「預設」「結果」，新的在上，預設只勾第一列）；一行壓縮前總大小（`選取的檔案共 <X.X> MB（壓縮前）`，勾選變動時更新）；一行提醒（`分享前可以打開壓縮檔檢查內容。日誌含遊戲安裝路徑，使用者資料夾的路徑已遮掉；重播檔不含角色名字。`）；按鈕「建立回報檔」「取消」。外觀用 `WorkbenchTheme`，寫法參考 `ReplayListForm`（`FormEx`、`PluginWindowIcon`、`StartPosition = CenterParent`、`ShowInTaskbar = false`）。
- 日誌資料夾 = `_host.FileLog?.Directory ?? _host.ResolveLogDirectory()`（同 `OpenLogFolder`）。`CurrentRunLogs`／`PreviousRunLogs` 用這個資料夾裡的檔名、`currentFileName` = `Path.GetFileName(_host.FileLog?.CurrentPath)` 計算，結果再接回資料夾路徑。這次啟動沒有檔案時勾選框停用並寫「（輸出日誌檔已關閉）」；沒有上一次時停用並寫「（沒有）」；有的話在文字後面加開始時間。
- 重播清單在背景讀（`Task.Run` 讀 `ReplayLibrary.List` 與每個 `ReplaySummary.Read`，讀不了的檔案跳過），讀完回到 UI 執行緒填表；讀取中顯示「讀取重播檔中…」。重播檔的 `Note` = `<Started>　<Preset>　<Result>`。
- 「建立回報檔」只有在「發生了什麼事」去掉空白後不是空的、而且不在打包中時才能按。
- 按下後：按鈕停用、顯示「打包中…」；背景執行 `FileLog?.Drain(500)` → `BugReport.Create(content, <日誌資料夾>\Reports)` → `BugReport.Prune(<同一個資料夾>, BugReport.Keep)`。`Environment` = `DescribeEnvironment()`（去掉開頭是「追蹤訊息」的那一行，那是給日誌檔的說明）加一行 `客戶端版本：<ClientLayout.Active.DisplayName>`；`State` = 勾選時用建構子傳入的 `state`，否則 null。
- 成功：`LogRuntime("已建立回報檔：<檔名>（<X.X> MB）")`，`explorer.exe /select,"<路徑>"`（寫法同 `ReplayListForm.OpenFolder`；開不了只 `LogWarning`，不算失敗），關閉視窗。
- 失敗：`LogWarning("建立回報檔失敗：" + 例外訊息)`，跳出訊息框說明，視窗保留、按鈕恢復。

`SimulantUI.OpenBugReport()`：`using (var form = new BugReportForm(_host, presetControl.DescribeForReport())) form.ShowDialog(this);`

- [ ] **Step 1: 實作 `DescribeEnvironment`／`ResolveLogDirectory` 改 internal、`PresetControl.BugReport.cs`、`BugReportForm.cs`、主選單與日誌右鍵選單的入口**

- [ ] **Step 2: 建置並跑全部測試**

Run: `dotnet build Simulant\Simulant.csproj -c Release`，再 `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`
Expected: 0 個錯誤、0 個警告；測試全部通過。

- [ ] **Step 3: 更新文件**
  - `docs/使用說明/08-疑難排解.md`：「回報問題時請附上」改成「回報問題」：說明主選單／執行日誌右鍵的「回報問題…」、視窗每一項的意思（ACT 當掉重開後勾上一次的日誌）、產生的位置與檔名、會打開資料夾並選取、保留 20 個、壓縮檔內容、隱私提醒；原本的 5 項清單保留為「手動回報時」的備案。
  - `docs/使用說明/02-基本操作.md`：選單那一列加「回報問題」；執行日誌右鍵那一行加「回報問題…」。
  - `docs/開發說明/02-程式結構與慣例.md`：「繁中版自己的模組」表加一列 `Core/Logging/BugReport.cs`、`UI/BugReportForm.cs`、`UI/PresetControl.BugReport.cs`：錯誤回報（打包邏輯有單元測試；視窗只收集輸入）。
  - `TC-PORT-TODO.md`：最上面新增一節「2026-12-13：錯誤回報（未實測）」，列實測項目：主選單與右鍵入口都能開啟；不勾任何東西也能建立；勾重播檔的壓縮檔能用 Windows 內建功能解壓；建立後檔案總管選取該檔；模擬進行中建立；關掉「輸出日誌檔」後重啟外掛，「這次啟動的日誌」為停用。

- [ ] **Step 4: Commit**

```bash
git add Simulant/UI/BugReportForm.cs Simulant/UI/PresetControl.BugReport.cs Simulant/Core/Logging/PluginHost.FileLog.cs Simulant/UI/SimulantUI.cs Simulant/UI/LogView.cs docs/使用說明/08-疑難排解.md docs/使用說明/02-基本操作.md docs/開發說明/02-程式結構與慣例.md TC-PORT-TODO.md
git commit -m "錯誤回報：回報視窗、主選單與執行日誌右鍵入口、文件"
```

（主專案是 SDK 風格，新檔案自動納入編譯，不用改 `Simulant.csproj`。）
