# 絕 光暗未來殲滅戰首領傷害與減傷（P1）Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 「P1 完整」新增勾選「首領傷害（要自己開減傷，實驗性）」：首領每一招照 FF Logs 的數值扣隊員的血，減傷、護盾、治療照紀錄與練習者自己的技能生效，血量歸零就陣亡。

**Architecture:**
- 通用的純邏輯放在新資料夾 `Simulant/Simulation/Incoming/`，有單元測試：減傷計算、護盾帳本、假隊友計畫的挑選。
- 絕 光暗未來殲滅戰的數值由 Python 產生器從 `fflogs_data` 產生 `Content/U7a/Data/FruIncomingData.cs`，減傷表的原始值也寫在產生器裡，並用紀錄的 `multiplier` 驗證。
- 執行時的元件是 `U7aPreset.Incoming.cs`：結算傷害、播放假隊友的減傷與治療。核心程式只加最少的掛鉤：指定隊員職業與血量、護盾改成定量吸收、練習者的治療量改寫。

**Tech Stack:** C# 7.3／.NET Framework 4.8、xUnit 2.9.2（`Simulant.Tests`，用 `<Compile Include>` 連結原始檔，沒有遊戲資料）、Python 3（產生器）。

**Spec:** `docs/superpowers/specs/2026-12-15-incoming-damage-p1-design.md`

## Global Constraints

- 建置 `dotnet build Simulant\Simulant.csproj -c Release`：0 錯誤、0 警告。測試 `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release`：全部通過。
- 介面、日誌、遊戲內訊息、註解一律用臺灣繁體中文。
- 改到原作者的程式時，註解標「繁中服分支」並寫明原因。
- 數值來源用標記：〔FF Logs〕〔攻略〕〔推論〕〔自訂〕。推論出來的數值要標明。
- 推送的內容不能有本機絕對路徑、其他玩家的名字或編號、FF Logs 憑證。報告代碼只從 `fflogs_data/main_report.txt` 讀，不寫進版本庫。`fflogs_api/` 不讀。
- 沒勾選時，所有預設與重播的行為完全不變：每個新的程式路徑都要先檢查「勾選了」。
- 新功能在示範模式下也要能正常運作（替身照計畫放技能）。
- 選項名稱：`IncomingMode`。勾選文字：「首領傷害（要自己開減傷，實驗性）」，預設關閉，只出現在「P1 完整」。
- 假隊友的職業（勾選時固定）照 `FruDamageData.SlotJob = {32,19,24,40,22,39,31,25}`：MT 暗騎、ST 騎士、H1 白魔、H2 賢者、D1 龍騎、D2 奪魂、D3 機工、D4 黑魔。
- P1 時間零點＝開怪。產生器的對齊方式和 `gen_fru_damage.py` 相同：`p1 = 樂園絕技（0x9CDA／0x9CDB）開始讀條 − 31.11`。

## Review Focus

1. **只勾「依輸出扣血」、沒勾首領傷害**：行為要和現在完全相同。不能有血量上限被改、職業被固定、護盾不破、治療量被改的情況。→ Task 4、Task 6 的步驟都要檢查勾選狀態，最後一個 Task 有比對日誌的手動檢查。
2. **示範模式下替身的職業和紀錄不同**（例如練習者用絕槍坐 MT）：只放職能技能（鐵壁、雪仇、牽制、昏亂），其他略過並寫日誌，不能拋例外。→ Task 3 的 `RoleActionsOnlyWhenJobDiffers` 測試。
3. **第一次連鎖爆印銘刻選「不換」**：第二次死刑會打 MT。假 MT 要照自己那組死刑減傷撐過，日誌不能出現「MT 被連鎖爆印銘刻打死」。→ Task 3 的 `BusterSetFollowsActualTarget` 測試，以及 Task 8 的手動檢查。
4. **練習者在死刑或全屏之前已經陣亡**：不能對死人扣血、補血、加狀態，也不能拋例外。→ Task 5 的 `Hit` 和計畫播放都要先檢查存活，並列入 Task 8 的手動檢查。
5. **護盾在吸收完之前就到期**：帳本不能扣到不存在的護盾。→ Task 1 的 `SkipsInactiveShield` 測試。

---

### Task 1: 減傷計算與護盾帳本（純邏輯）

**Files:**
- Create: `Simulant/Simulation/Incoming/IncomingMath.cs`（`DamageKind`、`MitigationEntry`、`MitigationResult`、`IncomingMath`）
- Create: `Simulant/Simulation/Incoming/ShieldLedger.cs`
- Modify: `Simulant/Simulant.csproj`：如果專案是逐一列出原始檔，加上這兩個檔案。
- Modify: `Simulant.Tests/Simulant.Tests.csproj`：加兩行 `Compile Include`。
- Test: `Simulant.Tests/IncomingMathTests.cs`、`Simulant.Tests/ShieldLedgerTests.cs`

**Interfaces（Produces）：**
```csharp
namespace Simulant.Simulation.Incoming {
  internal enum DamageKind { Physical, Magical }
  internal enum MitigationSpecial { None, Invulnerable, HpFloor }   // HpFloor：行屍走肉、死鬥這類血量不會低於 1
  internal struct MitigationEntry {
    internal MitigationEntry(double physical, double magical, bool onSource = false, MitigationSpecial special = MitigationSpecial.None);
    double Physical; double Magical;   // 0.10 = 減 10%
    bool OnSource;                     // true：加在首領身上（雪仇、牽制、昏亂、武裝解除）
    MitigationSpecial Special;
  }
  internal struct MitigationResult { double Multiplier; IReadOnlyList<(ushort Status, double Percent)> Applied; bool Invulnerable; bool HpFloor; }
  internal static class IncomingMath {
    // targetStatuses：目標身上的狀態；sourceStatuses：首領身上的狀態。同一個狀態編號只算一次。
    // OnSource 的項目只從 sourceStatuses 算，其他只從 targetStatuses 算。表裡沒有的狀態忽略。
    internal static MitigationResult Mitigate(DamageKind kind, IEnumerable<ushort> targetStatuses,
        IEnumerable<ushort> sourceStatuses, IReadOnlyDictionary<ushort, MitigationEntry> table);
  }
  internal sealed class ShieldLedger {   // 執行緒安全（內部 lock）
    void Add(uint targetId, ushort status, uint sourceId, double amount);   // 同一個（目標、狀態、施放者）再加一次時重設剩餘量
    // 依加入順序吸收；isActive(status, sourceId) 為 false 的護盾丟棄、不吸收。
    double Absorb(uint targetId, double damage, Func<ushort, uint, bool> isActive,
        List<(ushort Status, uint Source, double Absorbed, bool Depleted)> report);   // 回傳吸收後剩下的傷害
    void Clear();
  }
}
```

- [ ] **Step 1：寫失敗的測試** `IncomingMathTests`
  - `PhysicalProductMatchesLog`：table 有策動 1951 (0.15, 0.15)、牽制 1195 (0.10, 0.05, onSource)、雪仇 1193 (0.10, 0.10, onSource)、坚角清汁 2618 (0.10, 0.10)。目標身上 {1951, 2618}，首領身上 {1195, 1193}，`Physical`。預期 `Multiplier` 等於 0.85×0.9×0.9×0.9＝0.61965（誤差 1e-9）。這是參考那一場 16 秒暴風破的 0.62。
  - `MagicalUsesMagicalColumn`：昏亂 1203 (0.05, 0.10, onSource)，`Magical` → 0.9；`Physical` → 0.95。
  - `OnSourceIgnoredOnTarget`：雪仇出現在 targetStatuses → 1.0。
  - `DuplicateStatusCountedOnce`：{1191, 1191}，鐵壁 (0.2, 0.2) → 0.8。
  - `InvulnerableZeroes`：神聖領域 82 (Special=Invulnerable) → `Invulnerable == true`、`Multiplier == 0`。
  - `HpFloorFlag`：行屍走肉 810 (0, 0, special: HpFloor) → `HpFloor == true`、`Multiplier == 1`。
  - `AppliedListsPercents`：`Applied` 含 (1951, 0.15)。
- [ ] **Step 2：寫失敗的測試** `ShieldLedgerTests`
  - `PartialAbsorb`：Add(1, 2609, 9, 20000)；Absorb(1, 15000) 回傳 0，report 是 (2609, 9, 15000, false)；再 Absorb(1, 10000) 回傳 5000，Depleted 為 true。
  - `FifoOrder`：先 2609＝5000、再 1178＝10000；Absorb 8000 → 2609 吸收 5000（Depleted）、1178 吸收 3000。
  - `SkipsInactiveShield`：isActive 對 2609 回傳 false → 不吸收，而且帳本裡的 2609 被移除。
  - `ReAddResets`：同一個（目標、狀態、施放者）Add 5000，吸收 4000，再 Add 5000 → 剩 5000。
  - `OtherTargetUntouched`：目標 2 的護盾不影響目標 1。
- [ ] **Step 3：跑測試確認失敗。** `dotnet test Simulant.Tests\Simulant.Tests.csproj -c Release --filter "FullyQualifiedName~IncomingMath|FullyQualifiedName~ShieldLedger"` → 編譯錯誤（型別不存在）。
- [ ] **Step 4：照上面的介面實作兩個檔案。** 檔頭註解標「繁中服分支新增（2026-12-15）」。
- [ ] **Step 5：跑測試確認通過**，再跑完整的 build（0 警告）。
- [ ] **Step 6：提交** `git commit -m "首領傷害：減傷計算與護盾帳本（純邏輯與測試）"`（結尾加 Co-Authored-By 行）。

---

### Task 2: 產生器與 FruIncomingData

**Files:**
- Create: `tools/fflogs/gen_fru_incoming.py`
- Create: `Simulant/Content/U7a/Data/FruIncomingData.cs`（由產生器輸出，再複製過去，做法同 `gen_fru_damage.py`）
- Test: `Simulant.Tests/FruIncomingDataTests.cs`（csproj 連結 `FruIncomingData.cs`。如果它用到 `FruDamageData`，也一起連結，或改成自己帶 SlotJob。）

**Interfaces（Produces，`namespace Simulant.Content.U7a.Data`）：**
```csharp
internal struct IncomingAbility { double NonTank; double Tank; DamageKind Kind; }   // 未減傷 ÷ 目標血量上限，9 場中位數
internal struct PlannedStatus { double At; int Source; int Target; ushort Status; float Seconds; int Buster; }  // Target −1＝首領；Buster 0、1、2
internal struct PlannedCast   { double At; int Source; uint Action; int Target; }                               // 只有演出；Target −1＝首領
internal struct PlannedHeal   { double At; int Source; int Target; double Amount; bool Tick; }                  // Source −1＝環境或水晶等，一定放；−2＝沒有施放者的持續回復（Combined HoTs）；Amount＝治療量含溢出（紀錄的血量單位）
internal static class FruIncomingData {
  double[] MaxHp;                                   // 參考那一場八個位置的血量上限，順序 MT ST H1 H2 D1 D2 D3 D4
  Dictionary<uint, IncomingAbility> Abilities;      // 鍵＝遊戲技能編號（和模擬的 ActionId 數值相同，例如 40116）
  Dictionary<ushort, MitigationEntry> Mitigations;  // 減傷表（原始值寫在產生器裡，標〔攻略〕）
  Dictionary<ushort, double> ShieldSize;            // 護盾狀態 → 占目標血量上限的比例
  PlannedStatus[] P1Statuses; PlannedCast[] P1Casts; PlannedHeal[] P1Heals;   // 參考那一場 P1，依時間排序
  double[] BusterHitAt;                             // 參考那一場兩次連鎖爆印銘刻命中的時間（P1 時間）
  int[] BusterTarget;                               // 那兩次被打的位置
  uint BleedAbility; double[] BleedOffsets;         // 光焰圓光的出血：技能編號（紀錄的 0xF4DC7）、命中後每一跳的秒數（9 場中位數）
  Dictionary<uint, Dictionary<uint, double>> PlayerHeal;  // [職業][技能編號，持續回復用 1000000+狀態] → 每次治療量（含溢出）的 9 場平均
}
```

產生器的規則（寫在產生器的檔頭註解）：
- **招式傷害**：9 場的 `damage` 事件，來源不是隊員、目標是隊員、`unmitigatedAmount > 0`。依職能分成坦克和非坦克（職業判斷沿用 `gen_fru_damage.py` 的 `SIG`／`ROLE`），取「未減傷 ÷ 目標血量上限」的中位數。只收 P1 會用到的招式（下面的清單），其餘忽略。
  - 清單：40116、40145、40147、40149、40159、40160、40167、40168、40169、40170、40156、40142、40143、40124、40125、40126、40135、出血。
  - 某招在坦克或非坦克沒有樣本時，用另一欄乘上那一場兩者的平均比例，並在註解標〔推論〕。
- **物理或魔法**：每一招在所有樣本上分別用「物理」「魔法」兩種假設，算減傷表相乘的倍率和紀錄的 `multiplier` 的平均誤差，取誤差小的。兩種相同時（沒有牽制、昏亂、棄明投暗的樣本）用魔法，並標〔推論〕。
  - 驗證輸出（印在畫面上，不寫進資料檔）：所有 P1 樣本裡，預測倍率和紀錄差在 ±0.03 以內的比例。**目標 ≥ 90%**。沒達到時列出誤差最大的狀態組合，修正減傷表後再跑。
  - 目前的狀態要從 `applybuff`／`applydebuff`／`removebuff`／`removedebuff` 一路追蹤。
- **減傷表**：至少涵蓋以下兩類，數值照技能說明〔攻略〕：
  - 參考那一場 P1 出現的全部：1191 鐵壁 20、1193 雪仇 10、1195 牽制 物 10／魔 5、1203 昏亂 物 5／魔 10、860 武裝解除 10、1894 暗黑布道 魔 10、3835 暗影衛 40、746 棄明投暗 魔 20、1174 干預 10、2675 騎士的堅守 15、2674 聖盾陣 15、3829 極致防禦 40、1951 策動 15、2618 坚角清汁 10、2619 寄生清汁 10、3003 整體論 10、1873 節制 10、2708 水流幕 15、82 神聖領域（無敵）。
  - 練習者可能按的：2682 獻奉 10、810／811／3255 行屍走肉系列（HpFloor）、409 死鬥（HpFloor）、1836 超火流星（無敵）、各坦克的 40%／30% 減傷、1826 防守之桑巴 15、1934 行吟 15。其他職業的同類減傷盡量補齊；有疑問的不加，在 `TC-PORT-TODO.md` 列出。
  - 產生器檔頭要寫：減傷表以產生器為準，執行時不讀遊戲資料。
- **護盾量**：護盾狀態（`absorbed` 事件的 `abilityGameID − 1000000`）。9 場裡每一次施放（以 apply 到 remove 為一次）被吸收的總量，取最大值，再除以目標的血量上限〔FF Logs〕〔推論：最大值接近完整的護盾量〕。
- **假隊友計畫（參考那一場，P1 時間 < 首領倒下）**：
  - `P1Statuses`：隊員施放、狀態在減傷表、護盾表或無敵類裡的 apply 事件。秒數用配對的 remove 算出。目標是首領時 Target＝−1。
  - `Buster`：參考那一場兩次 0x9CE8 命中時間的前 12 秒到命中之間，目標是被打的那位坦克的狀態，分別標 1、2。
  - `P1Casts`：隊員的 `cast` 事件中，技能名稱和 `P1Statuses` 某個狀態名稱、或 `P1Heals` 某個非持續治療技能名稱相同的。
  - `P1Heals`：`heal` 事件，目標是隊員；Amount＝amount＋overheal。來源是隊員時 Source＝位置；名稱是 Combined HoTs 時 Source＝−2；其他非隊員來源時 Source＝−1。名稱是 Regeneration 的也收（Tick＝true，Source＝那位隊員）。
- **出血**：每次光焰圓光（0x9CEA）命中後，同一個目標的 0xF4DC7 每一跳相對命中的秒數，取 9 場中位數（預期 5 跳）。`Abilities` 也要收這個技能，Kind 照上面的方法判斷。紀錄裡同時有一份 Combined DoTs（0x7A120），扣血量和出血相同，是重複的，**不要算**。
- **`PlayerHeal`**：9 場、隊員的 `heal` 事件，依職業和技能編號，取（amount＋overheal）的平均，樣本少於 3 次的不收。

- [ ] **Step 1：寫失敗的測試** `FruIncomingDataTests`
  - `MaxHpLooksRight`：長度 8；MaxHp[0]、MaxHp[1] > 200000；其餘介於 120000 和 200000 之間。
  - `AllP1AbilitiesPresent`：Abilities 包含上面清單的每一個編號（40159 和 40160 至少要有一個；出血用 `BleedAbility`）。
  - `PlanStatusesAreKnown`：每一筆 `P1Statuses.Status` 都在 `Mitigations` 或 `ShieldSize` 裡。
  - `PlansSorted`：`P1Statuses`、`P1Casts`、`P1Heals` 的 At 都不遞減。
  - `TwoBusterSets`：Buster＝1、Buster＝2 的筆數都 > 0；`BusterTarget` 是 {0, 1}。
  - `BleedHasFiveTicks`：`BleedOffsets.Length == 5`，而且都在 0 到 16 之間。
- [ ] **Step 2：跑測試確認失敗**（編譯錯誤）。
- [ ] **Step 3：寫產生器。** 執行 `python -I -X utf8 tools/fflogs/gen_fru_incoming.py`，輸出到 `fflogs_data/FruIncomingData.cs`。
  - 檢查驗證比例 ≥ 90%，不夠就修正減傷表再跑。
  - 結果複製到 `Simulant/Content/U7a/Data/`，檔頭寫明「由產生器產生，請不要手動修改數值」。
  - 資料不夠時可以用 `tools/fflogs/fetch.ps1` 抓更多紀錄（使用者同意）。
- [ ] **Step 4：跑測試確認通過**，再做完整 build。
- [ ] **Step 5：把驗證比例寫進產生器的檔頭註解，然後提交。** `git commit -m "首領傷害：FF Logs 產生器與 P1 資料"`。提交前用 `git grep` 確認沒有報告代碼、玩家名字、本機路徑。

---

### Task 3: 假隊友計畫的挑選（純邏輯）

**Files:**
- Create: `Simulant/Simulation/Incoming/IncomingPlan.cs`
- Test: `Simulant.Tests/IncomingPlanTests.cs`

**Interfaces（Produces）：** 為了不依賴 U7a，這裡用一般的資料結構，和 Task 2 的 Planned* 欄位一一對應。
```csharp
namespace Simulant.Simulation.Incoming {
  internal struct PlanItem { double At; int Source; int Target; ushort Status; int Buster; }
  internal static class IncomingPlan {
    internal static readonly ushort[] RoleActionStatuses = { 1191, 1193, 1195, 1203 };   // 鐵壁、雪仇、牽制、昏亂
    // 一般時間軸要放的：Buster == 0，而且不是練習者放的（示範模式除外）。
    // 示範模式下，替身職業和紀錄不同時，練習者位置只放 RoleActionStatuses。
    internal static IEnumerable<PlanItem> Regular(IEnumerable<PlanItem> all, int practiceSlot, bool demo, bool standInJobMatches);
    // 死刑實際打到 actualTarget：用紀錄裡「被打的人是 actualTarget」那一組，時間平移成 thisHitAt − 那一次的命中時間；
    // 紀錄裡這位坦克沒有被打過時回傳空集合。練習者放的照 Regular 的規則排除。
    internal static IEnumerable<PlanItem> BusterSet(IEnumerable<PlanItem> all, double[] busterHitAt, int[] busterTarget,
        int actualTarget, double thisHitAt, int practiceSlot, bool demo, bool standInJobMatches);
    // 依位置是否會放：source == -1 一定放；-2 時練習者是補師（位置 2、3）而且不是示範模式，回傳 0.5 倍；source == practiceSlot 而且不是示範模式時不放。
    internal static double HealFactor(int source, int practiceSlot, bool demo);
  }
}
```

- [ ] **Step 1：寫失敗的測試**
  - `PracticeSlotSkipped`：練習者在位置 0、不是示範模式，Regular 不含 Source＝0 的項目，但含 Source＝1、Target＝0（ST 給 MT 的干預）。
  - `DemoKeepsPracticeSlot`：示範模式而且職業相同時，含 Source＝0。
  - `RoleActionsOnlyWhenJobDiffers`：示範模式、職業不同時，Source＝0 只留狀態在 {1191, 1193, 1195, 1203} 的項目。
  - `BusterItemsExcludedFromRegular`：Buster＝1 的不在 Regular 裡。
  - `BusterSetFollowsActualTarget`：busterHitAt＝{26, 131}，busterTarget＝{0, 1}。第二次死刑實際打位置 0、thisHitAt＝131，練習者在位置 4 → 回傳 Buster＝1 的項目，At 加 105。
  - `BusterSetEmptyForUnknownTank`：actualTarget＝2 → 空集合。
  - `HealFactorRules`：(−1, 0, false) → 1；(0, 0, false) → 0；(0, 0, true) → 1；(−2, 2, false) → 0.5；(−2, 0, false) → 1。
- [ ] **Step 2：跑測試確認失敗。**
- [ ] **Step 3：實作。**
- [ ] **Step 4：跑測試確認通過。**
- [ ] **Step 5：提交** `git commit -m "首領傷害：假隊友計畫的挑選規則"`。

---

### Task 4: 核心掛鉤（改原作者程式，註解標繁中服分支）

**Files:**
- Modify: `Simulant/Simulation/SimPresetBase.cs`（約 832 行的 `PrepareParty`）
- Modify: `Simulant/Simulation/SimScene.cs`（`GeneratePartyMembers`，約 233～330 行）
- Modify: `Simulant/Simulation/Runtime/SimEntityManager.cs`（約 124～145 行，掛鉤的宣告與重設）
- Modify: `Simulant/Simulation/Runtime/SimEntityManager.Actions.cs`（`ResolveActionResults` 約 214～240 行、`ApplyStatus`、`NotifyDamage`）
- Modify: `Simulant/Simulation/Runtime/PlayerActions/PlayerActionRules.cs`（`ApplyPeriodicEffect`，約 683 行）

**Interfaces（Produces）：**
```csharp
// SimPresetBase
protected virtual IReadOnlyList<AutoRole> PartyRoles => null;    // null＝照原本的方式分配
protected virtual IReadOnlyList<uint> PartyMaxHp => null;        // null＝照原本的 10000
// SimScene.GeneratePartyMembers 新增參數 IReadOnlyList<uint> partyMaxHp = null → spec.MaxHealthPoints = partyMaxHp[i]
// SimEntityManager（encounter 那一邊；練習者技能那一邊照 damageOwner 的寫法讀 encounter 的值）
internal bool ShieldsAbsorbByAmount { get; set; }   // true：NotifyDamage 不再把所有護盾整個打破
internal Action<Character /*target*/, ushort /*status*/, Character /*source*/, bool /*breaksOnDamage*/> StatusApplied { get; set; }
internal Func<Character /*source*/, uint /*actionId*/, Character /*target*/, uint /*amount*/, uint?> PlayerHealResolver { get; set; }   // 直接治療（Type 0x04）
internal Func<Character /*source*/, Character /*target*/, ushort /*status*/, uint /*amount*/, uint?> PeriodicHealResolver { get; set; }  // 持續回復
```

- [ ] **Step 1：`PrepareParty` 傳入 `PartyRoles` 和 `PartyMaxHp`。** `GeneratePartyMembers` 在建立 spec 時用 `partyMaxHp[i]`（不為 null 時）。替身也是 spec，一樣套用。
- [ ] **Step 2：`NotifyDamage` 加條件。** 改成 `if (!(PluginHost.Instance?.PlayerActions.EncounterEntities ?? this).ShieldsAbsorbByAmount) BreakShields(target);`，HolderDamaged 的事件照舊。
- [ ] **Step 3：`ApplyStatus` 通知狀態加上。** 寫完狀態後，呼叫 encounter 那一邊的 `StatusApplied?.Invoke(actor.Entity, statusId, source.Entity, breaksOnDamage)`。
- [ ] **Step 4：直接治療的改寫。** 在 `ResolveActionResults` 的傷害覆寫迴圈旁邊，對 `source.Identity.Slot == 0` 的 Type 0x04 效果呼叫 `PlayerHealResolver`。
  - 原本的量照 `Value | (Param4 & 0x40 ? Param3 << 16 : 0)` 解出。
  - 回傳不是 null 時，照 `AddHealing` 的編碼寫回 Value、Param3、Param4，保留 0x80 位元。
- [ ] **Step 5：持續回復的改寫。** 在 `ApplyPeriodicEffect` 的治療分支，來源 Slot＝0 時呼叫 encounter 那一邊的 `PeriodicHealResolver`。
- [ ] **Step 6：重設。** 在 `SimEntityManager.cs` 124～126 行，和 `PlayerDamageResolver` 一起重設這四個掛鉤。
- [ ] **Step 7：驗證。** build 0 警告，既有測試全過。這一步沒有新的單元測試，因為依賴遊戲記憶體；行為留到 Task 8 在遊戲裡驗證。
- [ ] **Step 8：提交** `git commit -m "首領傷害：核心掛鉤（隊員職業與血量、護盾定量吸收、練習者治療量）"`。

---

### Task 5: 執行時元件 `U7aPreset.Incoming.cs`

**Files:**
- Create: `Simulant/Content/U7a/Presets/U7aPreset.Incoming.cs`
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`（`RootGovernedOptions` 加上 `nameof(IncomingMode)`）

**Interfaces：**
- Consumes：Task 1、2、3、4 的全部。
- Produces（給 Task 6、7 使用）：
```csharp
[SimOption(IsOptional = true)] public bool IncomingMode { get; set; }
protected bool IncomingActive => (_root ?? this).IncomingMode;   // 由最上層決定，同 DamageActive
protected static CheckBoxOption IncomingOption();          // 選項的文字與說明
protected void StartIncoming();                           // 在 P1 完整的開場呼叫：設定掛鉤、帳本、排程假隊友計畫
protected void StopIncoming();                            // OnStop 呼叫：清掉掛鉤與帳本
internal void IncomingHit(ActionId action, IEnumerable<SimActor> hit);   // 沒勾選、或資料裡沒有這一招時不做事
internal void IncomingHit(uint abilityId, string label, IEnumerable<SimActor> hit);
protected void IncomingBuster(int index /*1 或 2*/, SimActor target, double hitAt /*預設時間*/);   // 讀條開始時呼叫
protected void IncomingBleed(double gloryHitAt);          // 排 BleedOffsets 的每一跳，對當時活著的全員
```

行為規格：
- **`IncomingHit` 對每個活著的目標：**
  1. 未減傷量 raw＝比例（看目標是不是坦克，slot < 2）× 目標的 `Entity.MaxHP`。
  2. 用 `IncomingMath.Mitigate` 計算：目標身上的狀態用 `Entity` 的狀態清單（不分哪個管理器施加的）；首領身上的狀態用 `Boss` 的。
  3. 無敵時扣 0。其餘先用 `ShieldLedger.Absorb` 吸收，`isActive` 用「目標身上還有這個狀態」判斷。
  4. 用完的護盾：在 encounter 和練習者技能兩邊的管理器都呼叫 `BreakShields(entity, status)`，觸發 Broken 事件（例如至黑之夜給暗技）。
  5. 剩下的傷害大於等於目前血量時：有 HpFloor 就把血扣到剩 1，否則呼叫 `Kill`。小於目前血量時呼叫 `TakeDamage`。
- **`StartIncoming`：**
  - 設定 `ShieldsAbsorbByAmount = true`。
  - `StatusApplied`：只收 breaksOnDamage 為 true 的。量＝`ShieldSize`（找不到時用 0.10，並寫一次 `[WARN ]`）× 目標的 MaxHP，寫入帳本。
  - `PlayerHealResolver`、`PeriodicHealResolver`：照 `PlayerHeal[練習者職業][鍵]` × HpScale(目標)。鍵在直接治療時是技能編號，在持續回復時是 1000000＋狀態編號。HpScale＝目標的 MaxHP ÷ MaxHp[目標位置]。找不到時回傳 null（保留原本的量）。示範模式不設定。
  - 用 `IncomingPlan.Regular` 排出 `P1Statuses`、`P1Casts` 與 `P1Heals`，播放規則如下：
    - 狀態：`target.SetStatus(status, seconds, 0, source)`；是護盾時，另外照 `ShieldSize` 寫入帳本。
    - 演出：`source.ExecuteActionEffect(action, target)`。
    - 治療：`PlayerActionRules.RestoreHp(target.Entity, amount × HealFactor × HpScale(target))`。
    - 名稱是 Regeneration、而且目標是練習者本人（不是示範模式）時不放：練習者用外掛自己的自然回復，見規格。
    - 施放者或目標已陣亡時略過。
- **日誌與聊天欄：**
  - 每一招一行日誌：`【首領傷害】{名稱}（物理／魔法）：MT 未減傷 52,113、減傷 38%（鐵壁 20%、雪仇 10%）、護盾 20,000、扣 12,310、剩 210,000／236,295；ST …`。
  - 被首領傷害打死時，在聊天欄送一次：誰、哪一招、未減傷、生效的減傷、計畫裡這個時間應該在、但目標或首領身上沒有的減傷（狀態名稱用 Lumina 的 Status 表查）。
- **開關：** 選項沒勾時，`StartIncoming` 和 `IncomingHit` 都直接 return。

- [ ] **Step 1：實作上面的元件。** 檔頭註解標「繁中服分支新增（2026-12-15）」與資料來源。
- [ ] **Step 2：驗證。** build 0 警告，測試全過。
- [ ] **Step 3：提交** `git commit -m "首領傷害：執行時元件（結算、護盾、假隊友計畫、回報）"`。

---

### Task 6: 接上 P1 的每一招

**Files:**
- Modify: `Simulant/Content/U7a/Presets/P1Full.cs`：選項、`PartyRoles`、`PartyMaxHp`、`StartIncoming`／`StopIncoming`、光焰圓光與出血。
- Modify: `Simulant/Content/U7a/Presets/U7aPreset.cs`：`AttackTopEnmity`（約 759 行）、`Stack`（426～445 行）、`Spread`（447～457 行）的 Visual 裡呼叫 `IncomingHit(action, result.HitActors)`。
- Modify: `Simulant/Content/U7a/Abilities/CyclonicBreak.cs`（第一發扇形的 Visual，65～69 行）、`Abilities/BurnMark.cs`（Visual）。
- Modify: `Simulant/Content/U7a/Presets/P10CyclonicBreak.cs`（死刑 211～220 行）、`P15Explosion.cs`（死刑 185～199 行、三座塔 275～303 行）、`P13罪壤断.cs`（罪烈焰 323～328 行、罪雷 306～311 行、弓形衝波 333～355 行，以及這段自己排的普攻 117～118、138 行，若沒走 `AttackTopEnmity`）、`P11UtopianSky.cs` 與 `P12bTurnOfHeavens.cs`（分攤如果不是走 `Stack` 工廠，就在各自的 Visual 補上）。

規則：
- 只在「預期會被打到的人」的命中名單上呼叫：分攤、分散、第一發扇形、死刑、爆印、塔、罪壤斷、全屏、普攻。
- `Avoid`（打到就是失誤）不扣血，因為失誤本來就有處罰。
- 塔沒踩滿的大爆炸（40132）也不扣血，交給現有的失誤規則。
- 死刑：在 `StartTankbuster`（P10）和 P15 讀條開始的地方，呼叫 `IncomingBuster(1 或 2, _tankbusterTarget, 讀條開始時間＋讀條長度)`；結算時呼叫 `IncomingHit(ActionId.连锁爆印刻, new[] { tank })`。
- 光焰圓光：在 P1Full 的 `Glory()` 命中時呼叫 `IncomingHit(ActionId.光焰圆光, 活著的全員)` 和 `IncomingBleed(at + GloryCast)`。
- `PartyRoles`、`PartyMaxHp` 只在 `IncomingMode` 為 true 時回傳值。職業用 `AutoRole.Fixed((Job)FruDamageData.SlotJob[i])`，練習者的位置照原本的方式分配。

- [ ] **Step 1：加上選項與覆寫，在 P1Full 開場呼叫 `StartIncoming`（勾選時），在 `OnStop` 呼叫 `StopIncoming`。**
- [ ] **Step 2：照上面的清單加上每一個呼叫點。** 每一處加一行註解：「繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事」。
- [ ] **Step 3：驗證。** build 0 警告，測試全過。再用 `git grep -n "IncomingHit\|IncomingBuster\|IncomingBleed" Simulant/Content/U7a` 核對：設計文件表格裡 P1 的每一招都有對應的呼叫。
- [ ] **Step 4：提交** `git commit -m "首領傷害：接上 P1 每一招"`。

---

### Task 7: 練習者暗騎的影衛回復

**Files:**
- Modify: `Simulant/Simulation/Runtime/PlayerActions/Jobs/DarkKnightActions.cs`（348、354、361 行的 `RestoreHp(holder, 30000)`）

- [ ] **Step 1：** 這三處改成先問 encounter 的 `PeriodicHealResolver(source, holder, 影衛狀態 3902, 30000)`，有值就用那個值，沒有就照舊用 30000。註解寫明：〔FF Logs〕紀錄裡影衛每次約補 7.9 萬，其他職業的同類直接回復（`RestoreHp`）留待之後，記入 TODO。
- [ ] **Step 2：** 確認 `PlayerHeal` 裡有暗騎影衛的鍵（1003902）。沒有的話，在 Task 2 的產生器補上這一項並重新產生。
- [ ] **Step 3：驗證**（build、測試）後提交 `git commit -m "首領傷害：暗騎影衛的回復量照紀錄"`。

---

### Task 8: 文件、待辦，以及交給使用者測試

**Files:**
- Modify: `docs/使用說明/03-絕 光暗未來殲滅戰.md`：新增「首領傷害與減傷（實驗性）」一節，目錄行也加連結。內容包括：
  - 怎麼用、數值來源、假隊友的職業會固定。
  - 練習者要自己開的減傷，以及參考那一場 MT 的時間：17 秒暗影衛、19 秒棄明投暗、24 秒至黑之夜、37 秒鐵壁、77 秒暗黑布道、83 秒雪仇、第二次死刑前後的那組。
  - 和實戰的差異：沒有隨機浮動、沒有傷害飄字、假補師不看血量、其他職業的直接回復技能還是固定值、行屍走肉只做到「血量不低於 1」。
  - 未實測。
- Modify: `docs/開發說明/`：新增一頁（例如 `09-首領傷害與減傷.md`），目錄 `docs/開發說明.md` 加連結。內容包括：元件、產生器、減傷表怎麼加狀態、驗證比例、掛鉤一覽。
- Modify: `TC-PORT-TODO.md`：P1 未實測；P2～P5 與全程待做；其他職業的直接回復與飄字待做；減傷表有疑問的項目。

- [ ] **Step 1：寫文件。**
- [ ] **Step 2：最後驗證。** 跑完整的 build 與測試，貼出結果（0 錯誤、0 警告、測試數）。
- [ ] **Step 3：提交** `git commit -m "文件：首領傷害與減傷（P1，實驗性）"`。不發布，不改版本編號。
- [ ] **Step 4：交給使用者在遊戲裡測試**（在 ACT 重新載入外掛）。請他回報下面這份檢查清單，日誌在 `Simulant\bin\Release\SimulantLogs\`：
  1. 只勾依輸出扣血、不勾首領傷害：跑完 P1，假隊友的職業照舊隨機、血量照舊 10000，看起來和以前一樣。
  2. 示範模式勾選首領傷害：跑完 P1 沒有人被首領傷害打死。
  3. 練習者 MT、照紀錄開減傷：活著。日誌每一招都有一行。
  4. 練習者 MT、什麼減傷都不開：至少連鎖爆印銘刻把你打死。聊天欄說明原因，並列出缺了哪些減傷。
  5. 第一次連鎖爆印銘刻選「不換」：第二次死刑打 MT，假 MT 撐過（或者你是 MT，就自己開）。
  6. 至黑之夜被打破時有暗技（量譜有變化）。
  7. 重播一場勾選過的紀錄：結果和當時相同。
