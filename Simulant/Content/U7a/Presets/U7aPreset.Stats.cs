// 繁中服分支新增（2026-12-16）：依輸出扣血時，練習者的每一下照自己的裝備（同步到 ilvl 735）與食物調整（使用者選 B：
// 「紀錄平均 × 自己的屬性和紀錄的比值 × 暴擊／直擊照機率隨機 × ±5%」，屬性照實戰規則同步，食物可以選）。
// 設計見 docs/superpowers/specs/2026-12-16-damage-own-stats-design.md；純邏輯在 Simulation/Stats（有單元測試），參考值在 Data/FruStatReference.cs。
using Simulant.Content.U7a.Data;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Stats;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.U7a.Presets
{
    /// <summary>依輸出扣血用的食物（繁中服分支新增，2026-12-16）。值是料理的物品編號（FoodTable）；0 自動、1 不吃。</summary>
    internal enum FruFoodChoice : uint
    {
        Auto = 0,
        None = 1,
        Item46000 = 46000,
        Item46001 = 46001,
        Item46002 = 46002,
        Item46003 = 46003,
        Item46004 = 46004,
        Item46005 = 46005,
        Item46006 = 46006,
        Item46007 = 46007,
        Item46008 = 46008,
        Item46009 = 46009,
    }

    internal abstract partial class U7aPreset
    {
        /// <summary>依輸出扣血時練習者吃的料理。由最上層的預設決定（同 DamageMode）。</summary>
        [SimOption(IsOptional = true)]
        public FruFoodChoice Food { get; set; }

        protected FruFoodChoice FoodActive => (_root ?? this).Food;

        private static readonly Dictionary<int, string> ParamNames = new Dictionary<int, string>
        {
            [6] = "信仰", [19] = "堅韌", [22] = "直擊", [27] = "暴擊", [44] = "信念", [45] = "技能速度", [46] = "詠唱速度",
        };

        private static string FoodLabel(FoodItem food)
            => $"{food.Name}（{string.Join("、", food.Bonuses.Where(b => b.Param != 3).Select(b => ParamNames.TryGetValue(b.Param, out var n) ? n : b.Param.ToString()))}）";

        protected static ComboBoxOption<FruFoodChoice> FoodOption()
        {
            var map = new Map<FruFoodChoice>
            {
                [FruFoodChoice.Auto] = "自動（選對你傷害最高的）",
                [FruFoodChoice.None] = "不吃",
            };
            foreach (var food in FoodTable.All)
                map[(FruFoodChoice)food.ItemId] = FoodLabel(food);
            return new ComboBoxOption<FruFoodChoice>(nameof(Food), "食物（依輸出扣血用）", FruFoodChoice.Auto, map,
                "只在勾選「依輸出扣血」時有用：模擬時幫你加上這道 HQ 料理的效果（品級 740，耐力 10% 加兩項副屬性），不會消耗背包裡的食物。\n" +
                "你的每一下傷害照你身上的裝備換算：裝備同步到 ilvl 735（高於 735 的拿掉魔晶石、屬性截到上限），加上隊伍加成 5% 與這裡選的食物，" +
                "再和通關紀錄的屬性比較；暴擊、直擊照你的機率隨機，另有 ±5% 浮動。\n" +
                "首領傷害模式的扣血照血量上限的比例，食物加的耐力不影響會不會被打死。");
        }

        private DamageScaler _practiceScaler;
        private bool _practiceScalerReady;

        /// <summary>
        /// 繁中服分支（2026-12-16）：開場（BeginExercise，最上層預設）先算好練習者的倍率並顯示進食圖示，HookPlayerDamage 直接拿來用。
        /// 沒勾依輸出扣血、示範模式、重播時不做（和 HookPlayerDamage 相同的條件；重播照紀錄水準，不顯示圖示）。
        /// </summary>
        private void PreparePracticeStats()
        {
            if (Embedded || !DamageActive || IsDemo || IsReplay || _practiceScalerReady)
                return;
            _practiceScaler = CreatePracticeScaler((uint)Scene.Party[Self].Entity.Job);
            _practiceScalerReady = true;
        }

        /// <summary>
        /// 練習者每一下的倍率。重播、讀不到裝備、或身上有這個職業不能穿的裝備（模擬切換了職業）時用紀錄的水準（你 = 參考），暴擊、直擊照紀錄的機率。
        /// 在副本的執行緒呼叫；讀裝備時會進遊戲的影格（RunInFrame）。不拋出例外。
        /// </summary>
        private DamageScaler CreatePracticeScaler(uint job)
        {
            (int MainParam, int Modifier, bool Tank, string Abbreviation) info;
            try
            {
                info = EquippedGear.JobInfo(job);
            }
            catch (Exception error)
            {
                _host.LogWarning($"依輸出扣血：查不到職業 {job} 的資料（{error.Message}），每一下照紀錄的平均，不擲暴擊、直擊。");
                return null;
            }

            var reference = FruStatReference.Profile(info.Modifier, info.Tank);
            DamageScaler RecordLevel(string reason)
            {
                DamageMessage($"依輸出扣血：{reason}你的每一下照紀錄的水準，暴擊、直擊照紀錄的機率隨機。", echo: true);
                return new DamageScaler(reference, reference);
            }

            if (IsReplay)
                return new DamageScaler(reference, reference);

            try
            {
                var reading = EquippedGear.Read(job);
                if (reading.Skipped.Count > 0)
                    _host.LogSim("依輸出扣血：略過的裝備：" + string.Join("、", reading.Skipped) + "。");
                if (reading.NotForJob.Count > 0)
                    return RecordLevel($"身上有 {info.Abbreviation} 不能穿的裝備（{string.Join("、", reading.NotForJob)}；模擬切換了職業時主手是外掛換上的），");
                if (reading.Pieces.Count == 0)
                    return RecordLevel("讀不到身上的裝備，");

                var caps = EquippedGear.CapTable();
                var weaponParam = EquippedGear.WeaponParamFor(info.MainParam);
                var gear = GearSync.Total(reading.Pieces, FruStatReference.SyncItemLevel, caps);
                CombatProfile Build(FoodItem food) => CombatProfile.Build(info.Modifier, info.Tank, info.MainParam, weaponParam, gear, food);

                var choice = FoodActive;
                var chosen = choice == FruFoodChoice.Auto ? FoodTable.Best(Build)
                    : choice == FruFoodChoice.None ? null
                    : FoodTable.ById((uint)choice);
                var you = Build(chosen);
                var scaler = new DamageScaler(you, reference);
                ShowFoodStatus(chosen);

                var synced = reading.Pieces.Count(p => p.ItemLevel > FruStatReference.SyncItemLevel);
                _host.LogSim(FormattableString.Invariant(
                    $"依輸出扣血：{info.Abbreviation} 身上 {reading.Pieces.Count} 件裝備（品級 {EquippedGear.Describe(reading.Pieces)}），{synced} 件高於 {FruStatReference.SyncItemLevel} 被同步（拿掉魔晶石、截到上限）。"));
                _host.LogSim($"依輸出扣血：你的屬性（同步、隊伍加成 5%、食物「{(chosen == null ? "不吃" : chosen.Name)}」）：{you}。");
                _host.LogSim($"依輸出扣血：紀錄水準（{(info.Tank ? "坦克" : "非坦克")}）：{reference}。");
                LogClientCrossCheck(reading, info, weaponParam, caps);
                _host.LogSim(FormattableString.Invariant(
                    $"依輸出扣血：不含暴擊、直擊的比值 {scaler.BaseRatio:0.000}；平均每一下約為紀錄的 {scaler.ExpectedMultiplier:0.000} 倍（暴擊率 {CombatStatMath.CritChance(you.Crit):0.0%}、直擊率 {CombatStatMath.DirectHitChance(you.DirectHit):0.0%}）。"));
                DamageMessage(FormattableString.Invariant(
                    $"依輸出扣血：照你的裝備（同步 {FruStatReference.SyncItemLevel}）與食物「{(chosen == null ? "不吃" : chosen.Name)}」，你的每一下平均約為紀錄的 {scaler.ExpectedMultiplier:0%}。"), echo: true);
                return scaler;
            }
            catch (Exception error)
            {
                _host.LogWarning($"依輸出扣血：讀取裝備失敗（{error.Message}）。");
                return RecordLevel("讀取裝備失敗，");
            }
        }

        /// <summary>料理狀態顯示多久（秒）：〔自訂〕30 分鐘，比整場模擬長；模擬結束時和其他模擬狀態一起移除。</summary>
        private const float FoodStatusSeconds = 1800;

        /// <summary>
        /// 繁中服分支（2026-12-16，使用者回報「選了食物，狀態列沒有顯示吃飯」）：在練習者身上顯示所選料理的進食狀態（HQ）。
        /// 只是顯示，數值照 CreatePracticeScaler 算，遊戲裡的屬性不會變。身上已經有進食狀態（真的吃了）時不另外加，
        /// 免得模擬結束移除時把真的那個圖示一起拿掉。不吃、重播、示範模式不加。
        /// </summary>
        private void ShowFoodStatus(FoodItem food)
        {
            if (food == null)
                return;
            try
            {
                var status = EquippedGear.FoodStatus(food.ItemId, highQuality: true);
                if (status == null)
                {
                    _host.LogWarning($"依輸出扣血：遊戲資料裡查不到料理「{food.Name}」的效果，不顯示進食狀態。");
                    return;
                }
                var self = Scene.Party[Self];
                if (self.Entity.HasStatus(status.Value.StatusId))
                {
                    _host.LogSim($"依輸出扣血：你身上已經有進食狀態，不另外顯示「{food.Name}」；傷害照選項的「{food.Name}」算。");
                    return;
                }
                self.SetStatus(status.Value.StatusId, FoodStatusSeconds, status.Value.Param, self);
                _host.LogSim(FormattableString.Invariant($"依輸出扣血：顯示進食狀態「{food.Name}」（狀態 {status.Value.StatusId}，參數 {status.Value.Param}）。"));
            }
            catch (Exception error)
            {
                _host.LogWarning($"依輸出扣血：顯示進食狀態失敗（{error.Message}）。");
            }
        }

        /// <summary>
        /// 核對用：不同步、不含食物與隊伍加成（種族當 0）的重建值和遊戲顯示的屬性並列寫進日誌。
        /// 在旅館且沒吃東西、沒有隊伍加成時兩者應該只差種族加成（幾點）；差很多表示讀裝備或算法有問題。
        /// </summary>
        private void LogClientCrossCheck(EquippedGear.Reading reading, (int MainParam, int Modifier, bool Tank, string Abbreviation) info,
            int weaponParam, StatCapTable caps)
        {
            var raw = GearSync.Total(reading.Pieces, int.MaxValue, caps);
            int Gear(int param) => raw.TryGetValue(param, out var value) ? value : 0;
            int Client(int param) => reading.ClientAttributes.TryGetValue(param, out var value) ? value : -1;
            var rows = new[]
            {
                ("主屬性", CombatStatMath.BaseMainStat(info.Modifier) + Gear(info.MainParam), Client(info.MainParam)),
                ("武器基本性能", Gear(weaponParam), Client(weaponParam)),
                ("信念", CombatStatMath.BaseDetermination + Gear(44), Client(44)),
                ("暴擊", CombatStatMath.BaseSubStat + Gear(27), Client(27)),
                ("直擊", CombatStatMath.BaseSubStat + Gear(22), Client(22)),
                ("堅韌", CombatStatMath.BaseSubStat + Gear(19), Client(19)),
            };
            _host.LogSim("依輸出扣血（核對，未同步、不含食物與隊伍加成、種族當 0）：" +
                string.Join("；", rows.Select(r => $"{r.Item1} 重建 {r.Item2}／遊戲 {r.Item3}")) + "。");
        }
    }
}
