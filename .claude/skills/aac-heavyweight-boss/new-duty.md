# 開一個新副本

照順序做。登天鬥四層是範本：單一首領看 `Content/M9S`，兩隻首領看 `M10S`，武器與背景切換看 `M11S`，兩個階段與過場、分身、可搶的線看 `M12S`。

## 1. 先確定這幾件事

查得到的自己查，查不到又會影響做法的，**一次問完**：

| 要確定 | 為什麼 |
|---|---|
| 副本在繁中服 7.3x 有沒有 | 沒有就只能在國際服測，繁中服的結果要等改版。兩邊的函式、偏移、可用技能不同，見 `docs/開發說明/02-程式結構與慣例.md` |
| 使用者有沒有 ACT 記錄檔（`act_logs/tc/`） | 有的話以記錄檔為準，優先於攻略 |
| 照哪一種打法 | 站位、標點、分組都跟著打法。有好幾種時做成選項，預設用使用者的 |
| 使用者練哪個職能、從哪一段開始練 | 決定先做什麼 |
| 標點 | 繁中服標準是 A 北、B 東、C 南、D 西、1 東北、2 東南、3 西南、4 西北，但要依該副本的記錄確認 |
| 極、零式還是絕 | 傷害量、團滅條件、階段數不同；絕要看 `docs/開發說明/08`～`11` |

## 2. 收集資料

做成一份逐秒的機制表，放 `.local/analysis/<副本>/`（不進版本庫）。每一列都要有：

`時間｜技能編號｜誰放的｜範圍與原點｜點誰、怎麼選人｜做對的樣子｜做錯的後果｜附加的減益（編號、秒數、效果）｜隨機分支｜來源標記`

另外列出：

- 每個模型的 OID、名稱編號、什麼時候出現與消失。
- 首領血量、可選中的時段、狂暴時間、DPS 檢查與沒過的後果。
- 場地形狀的變化、地圖效果編號、天氣、音樂。
- 臺詞（`ContentDirectorBattleTalk` 等）的文字與語音編號、時間。
- **戰報裡每一種減益的說明文字**（遊戲資料的 Status 表）與實際倍率。

## 3. 選底層

| 情況 | 用哪個 |
|---|---|
| 一般的極、零式 | `HeavyweightPreset<TScene>`。走位、判定、減益、方向、姿勢、扣血、收場、選項、重播都有 |
| 沿用已有副本 | 該副本自己的底層（`U7aPreset`、`TeaPreset`、`NecronPreset`） |
| 上游的新寫法 | `docs/開發說明/03-撰寫預設.md` 的「新舊兩套寫法」。這條路沒有上面那些共用功能，坑要自己避 |

`HeavyweightPreset` 是為登天鬥寫的，用在別的副本前先處理這些**寫死的地方**（改成可覆寫，預設值維持不變，改完四層全部重跑）：

- `Level` 固定 100；`DamageDownStatus` 2911 與 30 秒、切傷 2942、離開火之後的灼傷 3066、束縛 2518。
- `PullSpots`：開怪前八人的位置是絕對座標，只適用中心 (100, 100)、首領在北側的場地。
- 練習者的屬性（`HeavyweightPreset.Combat.cs` 的 `CombatProfile`）取自登天鬥戰報，用來拆暴擊與直擊。
- `Punish` 只給傷害降低，**不給易傷**：登天鬥照戰報這樣做。新副本要照 `CLAUDE.md` 規則 2「第一次被打到給易傷加傷害降低」時，自己補 `Afflict`。
- 解說員 Metem 的評論與 `Victory()` 的結尾臺詞，只有登天鬥有。
- 易傷 2940、2941（`VulnerabilityRules`）與毒耐性 3935 是登天鬥戰報裡的編號。別的副本編號不同時，圖示會出現但**傷害不會加重**，要重查。
- `Phase`（開場天氣 2）、`BurnStatus`（3065）已經可以覆寫，記得換成該副本的。
- 時間換算 `T(秒數)` 綁在各層自己的 `*Schedule`，新副本要自己寫一份。
- 命名空間在 `HeavyweightShared`。第二個副本要用時，先提出改名或搬移的方案給使用者看。

## 4. 建立檔案

```
Content/<副本>/Scene.cs                    [SimTerritory(區域)]、標點、首領與共用實體、隱形施法者
Content/<副本>/Data/<副本>Schedule.cs      全部時間（開怪後秒數）、段落起訖、光環與姿勢表
Content/<副本>/Data/<副本>Branches.cs      隨機結果，Roll(Random) 一次抽完，由最上層提供
Content/<副本>/Data/*Data.cs               每個機制的圖形、站位（純計算，只用 System 與 System.Numerics）
Content/<副本>/Data/<副本>CombatData.cs    產生器輸出，不要手改
Content/<副本>/Data/<副本>Combat.cs        手動補的：減益表、分攤人數、持續傷害、例外
Content/<副本>/Presets/<副本>Preset.cs     這個副本的場地、規則、共用機制
Content/<副本>/Presets/*.cs                一段一個預設
Content/<副本>/Presets/<副本>Chain.cs      前半、後半、整場
Simulant.Tests/<副本>*Tests.cs             資料檔要逐一加進 Simulant.Tests.csproj 的連結
```

- 預設靠反射自動出現在清單，不必登記；順序用 `[PhaseSelectionOrder(n)]`，名稱用「編號 機制名」。
- 介面、日誌、訊息用臺灣繁體中文，招式名稱用繁中服的官方譯名；還沒有官方譯名的標明是暫譯。
- 產生到磁碟的檔名只用英數字。

## 5. 底層要覆寫的成員

| 必填 | 內容 |
|---|---|
| `TerritoryId`、`Waymarks`、`LastUpdated`、`CreateScene` | 副本的底層寫一次 |
| `Name`、`Description`、`Options` | 每個預設各寫 |
| `ArenaCenter`、`InArena(位置, 邊距)` | 場地形狀，會變形的要隨狀態變 |
| `BossNameId`、`SpawnBoss` | 首領，直接生成在開怪位置 |
| `BuildExercise` | 這一段的時間軸 |

| 依副本需要 | 內容 |
|---|---|
| `PullPosition`、`InitialPartyPosition`、`OpeningLeadIn` | 開怪時首領與隊伍的位置 |
| `PrepareExercise` | 抽隨機結果、套用選項 |
| `PrepareAdditionalActors`、`SchedulePrelude`、`HelperTotal` | 其他實體、開場前的動作、隱形施法者數量 |
| `Hazard`、`Falls` | 隊友走路要避開的東西、站出去會不會掉 |
| `RootedWindows` | 首領釘住不追人的時段 |
| `BossAuras`、`BossForms`、`BossParts`、`PosesAfter`、`PoseEnders` | 兩招之間首領的樣子 |
| `Afflictions`、`CanAfflict`、`DamageTaken` | 減益附加、例外、減傷 |
| `Combat`、`BossCurve` 或 `CombatBosses`、`CombatStart`、`DamageOverTime`、`BossDefeated`、`BossDowned` | 扣血與首領傷害。填了 `Combat` 就一定要有 `BossCurve` 或 `CombatBosses`，否則開扣血會出錯；`BossDefeated` 預設什麼都不做，要自己接收場 |
| `MarkOff` | 首領提早倒下時要關掉的場地效果 |

## 6. 建議的順序

1. 技術試作：先確認最沒把握的東西做得出來（場地變形、特殊模型、分身、過場），在遊戲裡看過再往下做。
2. 第一段做完整：讀條、判定、走位、演出、減益、選項、後果，示範模式 0 失誤，部署給使用者看一次。
3. 其餘段落照同樣的標準做，每段做完就跑離線與八張對照表，不要留到最後。
4. 串接、開場倒數、從哪裡開始、狂暴、重播。
5. 扣血、首領傷害、臺詞、音樂、過場、收場。
6. 大範圍掃描、審查、遊戲內錄影、文件、交付。

**每段就做到完整**。先做「能跑」再補演出、減益、選項，最後都變成使用者一項一項指出來。

## 7. 離線工具要補的地方

`Simulant.Offline` 會編進全部預設，但有些檢查綁在登天鬥的底層：`KILLAT` 的殘留檢查、`AFFLICT`、`[隨機]` 用反射找 `HeavyweightPreset` 的成員，用別的底層時先補上對應的入口。`-branches` 會列出所有第一項是「隨機」的選項，但只有 M9S～M12S 會查識別重複：把新副本加進 `Program.cs` 的 `ListBranches`。
`check_heavyweight_visuals.py` 的種子與次數是登天鬥的，新副本要加自己的固定種子與預期次數。

## 8. 開工前的待辦清單

把下面每一項建成待辦，全部打勾才算做完：

- [ ] 機制表每一列都有來源標記與後果
- [ ] 模型清單、狀態清單、天氣清單都對過
- [ ] 隨機分支列完，每一個都有選項
- [ ] 每一種減益都決定了效果，做不到的列出來
- [ ] 每個生成的東西都決定了怎麼收
- [ ] 前半、後半、整場、從哪裡開始、開場倒數
- [ ] 狂暴、DPS 檢查、非坦克吃死刑、易傷中再中招（分不分物理魔法，照該副本的記錄）
- [ ] 八個職能、示範模式、失誤會死、延遲設定
- [ ] 扣血、首領傷害、提早擊倒、停止、暫停、重播跳轉
- [ ] SKILL.md「交付前要跑的檢查」全部跑過並存檔
- [ ] 使用說明新增一頁並加進目錄、開發說明新增一頁、`TC-PORT-TODO.md`、`CLAUDE.md` 的專案概要
- [ ] 遊戲內證據與驗收清單
