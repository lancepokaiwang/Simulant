# P3-2 啟示繁中服打法 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 在「P3-2 啟示」加入繁中服打法（TH／DPS 換組＋Z 字站位），並讓全程「繁中打法」與單獨練習的繁中預設用它、由 ST 引導跳劈。

**Architecture:** 換組、Z 字位子、兩種基準的安全點、跳劈端點、座標旋轉寫成不碰遊戲的 `ApocalypseData`（可單元測試）；`P32启示` 新增選項值 `SingleTcZ`，沿用原作者單分組的時間軸，只換掉位子分配、預站位／第一水散開的座標軸、外圈回中路線。

**Tech Stack:** C# 7.3、.NET Framework 4.8、xUnit。

**Spec:** `docs/superpowers/specs/2026-12-13-p32-apocalypse-tc-design.md`

## Global Constraints

- 建置 `dotnet build Simulant\Simulant.csproj -c Release` 0 錯誤 0 警告；`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release` 全過。
- 改原作者程式的地方註解標「繁中服分支」並寫原因；資料來源標〔攻略〕（使用者提供的 PDF，Nukemaru 兩套解法）、〔推論〕、〔自訂〕。
- 座標：x 往東、y 往南；dir8 以北為 0、逆時針遞增（A=0、4=1、D=2、3=3、C=4、2=5、B=6、1=7）；`Turn` 順時針為 +1。
- 介面、註解、文件用臺灣繁體中文。檔名只用英數字。
- 新列舉值附加在最後，不改既有值的順序（已存的設定用名稱還原）。
- 不改時間軸的讀條、爆炸、分攤秒數。

## Review Focus

1. 練習者自己的職能被換到另一組（例如 MT 換到 DPS 組）時，走位、第三水的左右、跳劈都要用換組後的組別 —— Task 1 的換組測試涵蓋組別；遊戲內行為要使用者實測。
2. 「P3 完整」「全程」串接時，黑色光環後要走到北偏西／南偏東的預站位（`EmbedInitialPosition` 在 `PrepareExercise` 之後才被呼叫）—— Task 2 Step 4 檢查呼叫順序。
3. ST 換到 DPS 組時跳劈要去另一端（例：AC 順時針去 B）—— Task 1 `BaitDir8` 測試。
4. 已存過原作者分組選項的人，選項值不變 —— Task 2 新列舉值附加在最後。
5. 外圈先橫移再直進會不會被第 3 輪啟示地火（32.03 秒）炸到 —— 無法單元測試，列入 TC-PORT-TODO 未實測，請使用者看示範模式日誌有沒有替身被「啟示地火」打到。

---

### Task 1: `ApocalypseData` 純計算與測試

**Files:**
- Create: `Simulant/Content/U7a/Data/ApocalypseData.cs`
- Create: `Simulant.Tests/ApocalypseDataTests.cs`
- Modify: `Simulant.Tests/Simulant.Tests.csproj`（加 `<Compile Include="..\Simulant\Content\U7a\Data\ApocalypseData.cs" Link="Linked\ApocalypseData.cs" />`）

**Interfaces:**
- Produces（`namespace Simulant.Content.U7a.Data`，`internal static class ApocalypseData`；點名種類 0 無水、1 短、2 中、3 長，同 `P32启示.Orders`；組別 0＝TH 組／原作者 0 組（左）、1＝DPS 組）：
  - `int[] TcSwapPriority = { 3, 2, 1, 0, 4, 5, 6, 7 }`（H2 H1 ST MT D1～D4，等於原作者 `SingleJP`）
  - `int[] TcZOrder = { 4, 5, 0, 1, 6, 2, 7, 3 }`（D1 D2 MT ST D3 H1 D4 H2）
  - `const double TcFrameSteps = -1.5`（原作者單分組 0 組在正西 dir8 2；繁中服 TH 組在 A 與 4 中間 dir8 0.5）
  - `int[] Groups(int[] kinds, int[] priority)`：`priority` 依種類穩定排序，第 i 個人的組別＝i % 2（原作者非平衡分組的算法）
  - `int[] ZSeats(int[] groups)`：每組照 `TcZOrder` 依序給 0 內左、1 內右、2 外左、3 外右，回傳每個隊員的位子
  - `int FirstFireDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8, 4, halfStart) + turn`
  - `int GroupSafeDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8 + turn, 4, halfStart)`
  - `int DriverSafeDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8 + 2, 4, halfStart) - turn`
  - `int BaitDir8(int threeDir8, int turn, int group) => Mod(threeDir8 + turn + group * 4, 8)`
  - `Vector2 TcFrame(Vector2 westFrameOffset) => westFrameOffset.RotateDir(TcFrameSteps, 8)`
  （三個基準公式照抄 `P32启示.AssignPositions` 現有的寫法，回傳值未取模，呼叫端再 `Mod(…, 8)`。）

- [ ] **Step 1: 寫測試** `ApocalypseDataTests`，種類陣列依 MT ST H1 H2 D1 D2 D3 D4：
  - `Pdf_scenarios_swap_and_seat`（`[Theory]`）：
    - 情境一 `{1,2,3,0, 3,0,1,2}` → 組別 `{0,0,0,0, 1,1,1,1}`，位子 `{0,1,2,3, 0,1,2,3}`
    - 情境二 `{1,1,2,0, 3,2,3,0}` → 組別 `{1,0,0,0, 0,1,1,1}`，位子 `{1,1,2,3, 0,0,2,3}`
    - 情境三 `{1,1,0,0, 3,3,2,2}` → 組別 `{1,0,1,0, 0,1,0,1}`，位子 `{1,1,2,3, 0,0,2,3}`
  - `Z_order_example_from_pdf`：`ZSeats({0,1,1,0, 0,0,1,1})` 的 TH 組 → D1 0、D2 1、MT 2、H2 3。
  - `All_2520_assignments_match_pdf_seat_table`：列舉所有「四種各兩人」的點名，每組種類恰為 {0,1,2,3}；各職位出現過的位子集合＝MT {0,1,2}、ST {0,1,2}、H1 {2}、H2 {3}、D1 {0}、D2 {0,1}、D3 {1,2}、D4 {3}；總數 2520。
  - `Safe_spot_table_matches_pdf`（`[Theory]`，halfStart＝-1 即東北至正西；每列用起點兩端 first 與 first+4 各跑一次，`Mod(結果, 8)`）：

    | 型態 | first | turn | 安地 TH（GroupSafe） | 啟示 TH（FirstFire） | 跳劈軸 |
    |---|---|---|---|---|---|
    | AC 順 | 0 | +1 | 1 | 1 | 2／6 |
    | AC 逆 | 0 | -1 | 7 | 7 | 2／6 |
    | 24 順 | 5 | +1 | 2 | 2 | 3／7 |
    | 24 逆 | 5 | -1 | 0 | 0 | 3／7 |
    | BD 順 | 2 | +1 | 7 | 3 | 0／4 |
    | BD 逆 | 2 | -1 | 1 | 1 | 0／4 |
    | 13 順 | 7 | +1 | 0 | 0 | 1／5 |
    | 13 逆 | 7 | -1 | 2 | 6 | 1／5 |

    DPS 落點＝TH＋4；兩種基準下 `BaitDir8(TH, turn, 0)` 與 `BaitDir8(TH, turn, 1)` 都在跳劈軸上且相對。
  - `St_bait_end_follows_new_group`：AC 順、安地基準 TH 在 4（dir8 1）→ `BaitDir8(1, 1, 0) == 2`（D）、`BaitDir8(1, 1, 1) == 6`（B）。（使用者說明的例子。）
  - `Tc_frame_puts_th_between_a_and_4`：`TcFrame(new Vector2(-8, 0))` 的方向＝dir8 0.5（誤差 1e-4）；原作者內左點 `(-8 + d, -d)`（d＝1.5/√2）轉過去後方向介於 0 與 0.5（面向王時的左邊靠 A）。方向用 `Heading().RadToDir(8, null)`。
- [ ] **Step 2: 執行測試確認失敗**　`dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter ApocalypseDataTests` → 編譯失敗（找不到 `ApocalypseData`）。
- [ ] **Step 3: 實作 `ApocalypseData`**（介面如上；檔頭註解寫〔攻略〕來源與「繁中服分支新增」）。
- [ ] **Step 4: 執行測試確認通過**　同上指令 → 全過。
- [ ] **Step 5: 提交**　`git add` 上述三個檔案，訊息「P3-2 啟示繁中服打法：換組、Z 字位子、安全點的純計算與測試」。

### Task 2: 接進「P3-2 啟示」

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P32启示.cs`
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（新增「P3-2 啟示」一節）、`docs/開發說明/03-撰寫預設.md`（絕 光暗未來殲滅戰段落加一行 `ApocalypseData`）

**Interfaces:**
- Consumes: Task 1 全部成員。
- Produces: `ApocalypseSolution.SingleTcZ`（附加在 `SingleBalanced` 之後）；`internal bool IsTcZ { get; private set; }`。

- [ ] **Step 1: 選項**
  - `ApocalypseSolution` 最後加 `SingleTcZ`；選單文字「單分組：TH／DPS 換組＋Z 字站位（日野／ぬけまる，繁中服）」。
  - 「劃分半場的方式」文字：`FirstFire`＝「初始地火基準，然後反向找安全區（美服；日服啟示基準）」、`GroupSafe`＝「三人安全區基準，即地火逆 45° 的安全區（日服安置基準／安地基準）」。只改文字。
- [ ] **Step 2: `AssignPositions`**（每處標「繁中服分支」）
  - `IsTcZ = solution == ApocalypseSolution.SingleTcZ`。
  - 優先順序：`SingleTcZ` 用 `ApocalypseData.TcSwapPriority`。
  - 組別：非 `SingleBalanced` 時 `StackGroups` 取自 `ApocalypseData.Groups(Orders, prio)`；`SingleBalanced` 照舊走 `OrderForGroups`。
  - 位子：`IsTcZ` 時 `PositionOwners[i] = StackGroups[i] * 4 + ZSeats(StackGroups)[i]`，不呼叫 `AssignSwaps`；其他照舊。
  - 單分組第一水散開點：`IsTcZ` 時 `_firstJump[slot]` 再經 `ApocalypseData.TcFrame`。
  - 安全點三個分支改呼叫 `ApocalypseData` 的三個函式；`TankDir8 = ApocalypseData.BaitDir8(ThreeDir8, Turn, StackGroups[TankSlot])`。
- [ ] **Step 3: 預站位與外圈回中**
  - `PrepositionFor` 改成實例方法；`IsTcZ` 時偏移量經 `TcFrame`（間距 8 米、1.5 米沿用原作者，〔自訂〕）。`Preposition`、`InitialStack` 照舊呼叫它。
  - 新增 `internal SimPosition OuterRadial(int slot)`＝`Ellipse(Center + PolarDir8(17.5f, ThreeDir8 + SpreadGroups[slot] * 4), 0.1f)`（外圈分散點橫移到自己那條放射線）。
  - 28.74 秒節點：`IsTcZ` 且 `SpreadIndices[slot] >= 2` 時 `Move(slot, OuterRadial(slot), 29.35, 29.4, true)`，其他照舊。
  - 新增 29.4 秒節點「外圈沿放射線回中（繁中服）」：不是 `IsTcZ` 就直接返回；外圈 `Move(slot, ReturnGate(slot), 30.2, 30.45, true)`。註解〔攻略〕PDF 第 8 頁。
- [ ] **Step 4: 確認串接順序**　讀 `U7aPreset.EmbedWithSavedOptions`／`EmbedInto`，確認 `PrepareExercise`（設定 `IsSingleGroup`、`IsTcZ`）在 `P3Full` 於 `RefrainCastAt` 呼叫 `EmbedInitialPosition` 之前執行；若不是，記在 TC-PORT-TODO 並在 `P3Full` 改成之後才取站位。
- [ ] **Step 5: 建置與全部測試**　兩個指令 → 0 錯誤 0 警告、全過。
- [ ] **Step 6: 文件**
  - 使用說明「P3-2 啟示」一節：新選項怎麼換組（同水、排前者換）、Z 字順序、內外左右以面向王為準、預站位（以北為上）、外圈回中、兩種基準與選項名稱的對照與只有 BD 順／13 逆不同、跳劈去己組地火旁那一端、和 PDF 不同之處（距離沿用原作者）、未實測。
  - 開發說明：`Data/ApocalypseData.cs` 放 P3-2 啟示的換組、Z 字、安全點、跳劈端點計算。
- [ ] **Step 7: 提交**　訊息「P3-2 啟示：新增繁中服打法（TH／DPS 換組＋Z 字站位、預站位北偏西／南偏東、外圈先橫移再回中）」。

### Task 3: 繁中預設（全程鎖定、單獨練習預設）

**Files:**
- Modify: `Simulant/Content/U7a/Presets/FruStrategy.cs`、`Simulant/Content/U7a/Presets/FullRun.cs`、`Simulant/Core/TcDefaults.cs`、`Simulant.Tests/TcDefaultsTests.cs`
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`（繁中服預設選項表、全程「繁中打法」鎖定／可調清單、P3-2 列的說明）、`TC-PORT-TODO.md`、設計文件狀態改「使用者已同意（2026-12-13）」

**Interfaces:**
- Consumes: `ApocalypseSolution.SingleTcZ`（Task 2）、`Role8.ST`。
- Produces: `FruStrategy.TcApocalypse = ApocalypseSolution.SingleTcZ`、`FruStrategy.TcApocalypseBaitTank = Role8.ST`。

- [ ] **Step 1: 寫測試**　`TcDefaultsTests.Apocalypse_uses_tc_grouping_and_st_bait`：`Find("P32启示", "Solution") == "SingleTcZ"`、`Find("P32启示", "BaitTank") == "ST"`。
- [ ] **Step 2: 執行確認失敗**　`--filter TcDefaultsTests` → 該測試失敗（回傳 null）。
- [ ] **Step 3: 實作**
  - `TcDefaults` 加兩項，註解：分組〔攻略〕PDF、引導 ST（使用者說明 2026-12-13）。
  - `FruStrategy` 加兩個常數並在 `ApplyTc` 套用；依據註解同上。
  - `FullRun`：「P3 啟示：分組及優先順序」「P3 啟示：死刑跳躍引導」改用 `Fixed(…, FruStrategy.TcApocalypse／TcApocalypseBaitTank)`。
- [ ] **Step 4: 建置與全部測試**　→ 0 錯誤 0 警告、全過。
- [ ] **Step 5: 文件**　使用說明預設表加「P3-2 啟示｜分組｜TH／DPS 換組＋Z 字站位」「P3-2 啟示｜死刑跳躍引導｜ST」，刪掉「P3-2 啟示的分組優先順序沒有確定對應」那行；全程鎖定清單加入兩項、可調清單移除。TC-PORT-TODO：158、162、235、596 行附近的「P3 啟示分組／死刑跳躍引導待確認」改成已固定，新增一節列未實測項目（預站位與散開距離、外圈回中會不會被炸、替身走位、串接時的預站位）。
- [ ] **Step 6: 提交並推送**　訊息「P3-2 啟示：繁中預設改用 TH／DPS 換組＋Z 字站位、ST 引導；文件」；`git push origin dev`。
