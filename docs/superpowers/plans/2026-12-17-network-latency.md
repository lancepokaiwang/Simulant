# 依實際網路延遲調整判定延遲（第一步）實作計畫

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 插件啟動後自動量出遊戲到伺服器的來回時間（RTT），加到練習者本人的判定延遲上。

**Architecture:** 純邏輯的 `RoundTripMatcher` 配對收發封包、取最小值；`LatencyService` 訂閱解析外掛的封包事件並把結果交給 `PluginHost`；`LatencyMath` 算實際採用的秒數，`SimSession` 在開始模擬時取用。先做只寫日誌的量測，使用者確認數字後才接到判定。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xunit、FFXIV_ACT_Plugin SDK。

**Spec:** `docs/superpowers/specs/2026-12-17-network-latency-design.md`（只做「第一步」；技能回應延遲另寫計畫）

## Global Constraints

- 從 `dev` 開分支 `network-latency`；完成後合併到 `dev` 與 `tea-ultimate`，在主資料夾建置，使用者才載入得到。
- 建置 0 錯誤、0 警告，測試全過。改到原作者程式的地方註解標「繁中服分支」與原因。
- 判定延遲＝`SimLatency` ＋ RTT，上限 1 秒；`SimLatency` 為 0 時結果是 0。
- 樣本數 9、取最小值（使用者 2026-12-17 實測後決定，原本是 5 個取中位數）；配對逾時：心跳 3 秒、技能 1 秒；RTT 小於 1 毫秒或大於 1000 毫秒的樣本丟掉。
- 不讀取、不記錄伺服器位址與封包內容。
- 重播用紀錄的 `latency`，不受目前設定影響；舊重播檔照舊。

## Review Focus

1. **設定視窗開著時量到 RTT**，之後按儲存：不能用視窗開啟時的舊值蓋掉。→ Task 3
2. **換角色、換伺服器或重新連線時序號歸零**：舊的等待項目不能配到新封包。→ Task 1 `Reset_DropsPending`
3. **封包事件在解析外掛的執行緒上觸發**：例外不能往外丟（會影響 ACT 解析），模擬中也不能拖慢。→ Task 2
4. **封包太短或格式不同（國際服）**：略過，不當機。→ Task 1 `ShortMessages_AreIgnored`
5. **開防火牆後才量到**：技能樣本不採用；已經開始的那場不變，下一場才用新值。→ Task 2、3

---

### Task 1：封包配對與中位數

**Files:** Create `Simulant/Core/Latency/RoundTripMatcher.cs`；Test `Simulant.Tests/RoundTripMatcherTests.cs`（並在 `Simulant.Tests.csproj` 加連結）

**Interfaces — Produces:**
- `RoundTripMatcher(ushort heartbeatOpcode, ICollection<ushort> actionOpcodes, bool legacy73)`
- `void Sent(byte[] message, long timeMs, bool acceptActions)`、`void Received(byte[] message, long timeMs)`、`void Reset()`
- `int HeartbeatSamples`、`int ActionSamples`、`bool TryGetResult(out int medianMs, out string source)`（`source` 為「心跳」或「技能」）

訊息格式：封包編號在 +18（ushort），正文從 +32 開始。心跳以正文前 4 個位元組（非 0）配對。技能請求在 7.3x 取 `ActionBody73`（技能編號 +4、序號 +8），其他取 `ActionBody`（+0、+6）；
結果封包的技能編號在正文 +0x08、序號在 +0x18（`ActionEffectHandler.Header`）。位移寫成常數並註明來源，這個檔案不引用遊戲記憶體的型別。

- [ ] 寫測試：`Heartbeat_MatchesEchoedBody`（1000 送、1180 收 → 樣本 180）、`Action_MatchesIdAndSequence`（編號或序號任一不同就不配對；7.3x 與新版格式各一）、`Action_IgnoredWhenNotAccepted`、
  `Timeout_DropsPending`（心跳 3001、技能 1001 毫秒）、`OutOfRangeSamples_AreDropped`（0 與 1001）、`Median_NeedsFiveSamples`（4 個回 false；100、110、120、130、900 → 120）、
  `HeartbeatPreferredOverAction`、`Reset_DropsPending`（保留已收集的樣本）、`ShortMessages_AreIgnored`（null、長度 0、31、40）
- [ ] 跑 `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter RoundTripMatcher`，確認失敗
- [ ] 實作，測試通過後提交

### Task 2：量測服務，只寫日誌

**Files:** Create `Simulant/Core/Latency/LatencyService.cs`；Modify `Simulant/Core/PluginHost.cs`（連線完成、`RefreshXivPlugin`、`UpdateGameProcess`、卸載）、`TC-PORT-TODO.md`

**Interfaces — Produces:** `LatencyService(PluginHost host)`、`void Start(IDataSubscription source)`、`void Stop()`、`event Action<int> Measured`

- [ ] 實作。時間用事件的 `epoch`，兩邊任一為 0 時改用收到事件的 `Stopwatch` 時間。處理函式整段 try/catch，第一次失敗記一筆警告並停止量測。量到後立刻取消訂閱
- [ ] 日誌：量到時「網路來回時間：N 毫秒（心跳／技能，9 個樣本取最小值；中位數、最大與每個樣本）」。60 秒後仍沒有結果時記一次診斷：收到、送出的封包數、心跳與技能的送出數與配對數
- [ ] 遊戲行程改變、解析外掛換掉、卸載時 `Stop()`；重新連線後重量
- [ ] 建置與全部測試通過，提交，合併到主資料夾並建置
- [ ] **停下來等使用者實測**：重新載入外掛、掛機 1 分鐘、放 5 個瞬發技能，回報日誌的數字與 PingPlugin／NoClippy 的數字。量不到或差很多就回來改 Task 1、2，不進 Task 3

### Task 3：套用到判定延遲

**Files:** Create `Simulant/Core/Latency/LatencyMath.cs`；Modify `Simulant/Configuration.cs`、`Simulant/UI/ConfigurationForm.cs`、`Simulant/Core/PluginHost.cs`、`Simulant/Simulation/Runtime/SimSession.cs`；Test `Simulant.Tests/LatencyMathTests.cs`

**Interfaces — Produces:**
- `static double LatencyMath.Effective(double baseSeconds, bool auto, int? roundTripMs)`
- `Configuration.AutoNetworkLatency`（bool，預設 true）、`Configuration.LastRoundTripMs`（int?，0～1000 以外視為沒有）
- `double PluginHost.EffectiveLatency`

- [ ] 寫測試：(0.35, true, 180) → 0.53；(0.35, false, 180) → 0.35；(0.35, true, null) → 0.35；(0, true, 180) → 0；(0.9, true, 300) → 1
- [ ] 確認失敗後實作，測試通過
- [ ] 量到後寫入 `LastRoundTripMs` 並存檔；設定視窗儲存時帶入 `host.Configuration` 當下的值，不用草稿的舊值
- [ ] `SimSession`：開始時只取一次 `EffectiveLatency`，判定與重播標頭 `latency` 用同一個值；`networkLatency` 另記 RTT 毫秒（沒有就不寫）。日誌列出「底值＋網路＝實際」，沿用上次的值時註明
- [ ] 設定視窗：新增「自動加上網路延遲」，說明顯示目前的 RTT 與實際秒數；「模擬判定延遲」的說明改成位置、面向、無敵狀態，並寫明是底值
- [ ] 建置與全部測試通過，提交

### Task 4：文件與合併

**Files:** Modify `docs/使用說明/06-設定.md`、`docs/使用說明/07-重播.md`、`docs/開發說明/02-程式結構與慣例.md`、`docs/開發說明/03-撰寫預設.md`、`docs/更新紀錄.md`、`TC-PORT-TODO.md`

- [ ] 更新文件（寫明 RTT 加在判定延遲上是〔推論〕、未實測項目），提交
- [ ] 合併到 `dev` 與 `tea-ultimate`，主資料夾建置、測試
- [ ] 使用者實測：同一個機制開、關各一次；錄一場再重播，判定一致
