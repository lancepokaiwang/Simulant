// 繁中服分支新增（2026-12-20）：絕 亞歷山大殲滅戰首領傷害的保底與責任（TeaIncomingDuty）放進離線存活推算（TeaIncomingSurvival.SimulatePractice）的測試。
// 使用者 2026-12-20 決定：保底只擋模擬或資料的誤差；練習者沒補血、沒減傷、沒進分攤時，模擬隊員照樣會死。兩個方向都要驗：
// 照做時沒有人死、沒有保底、責任帳不偏；不補血（或什麼都不做）時真的有人死，而且判成練習者的責任、不保底。
using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingDutySurvivalTests
    {
        private static readonly string[] Roles = { "MT", "ST", "H1", "H2", "D1", "D2", "D3", "D4" };
        private const int SegmentSeeds = 16;
        private const int FullRunSeeds = 8;
        /// <summary>照做時責任帳（欠量 ÷ 血量上限）最多偏多少（照做時應該是 0；四捨五入的誤差遠小於這個）。</summary>
        private const double GapTolerance = 0.01;

        private static IEnumerable<(string Where, TeaSurvivalResult Result)> Runs(int practice, TeaPracticePlay play)
        {
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                foreach (var segment in TeaIncomingSurvival.Segments)
                    for (var seed = 0; seed < SegmentSeeds; seed++)
                        yield return (FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[practice]} {TeaIncomingChoice.SegmentLabel(segment)} 種子 {seed}"),
                            TeaIncomingSurvival.SimulatePractice(lineup, segment, seed, practice, play));
                for (var seed = 0; seed < FullRunSeeds; seed++)
                    yield return (FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[practice]} 全程 種子 {seed}"),
                        TeaIncomingSurvival.SimulateFullRun(lineup, seed, practice, play));
            }
        }

        private static string Describe(TeaSurvivalDeath death)
            => FormattableString.Invariant(
                $"{Roles[death.Slot]} {TeaIncomingChoice.SegmentLabel(death.Segment)} {death.At:0.0} 秒「{death.Label}」（剩 {death.HpBefore:0.00}、這一下 {death.Damage:0.00}、照計畫剩 {death.IdealAfter:0.00}）");

        private static string Summary(List<string> failures)
            => failures.Count + " 項：" + Environment.NewLine + string.Join(Environment.NewLine,
                failures.GroupBy(failure => System.Text.RegularExpressions.Regex.Replace(failure, @"種子 \d+ ", string.Empty))
                    .Select(group => group.Count() + "× " + group.First()).Take(40));

        [Fact]
        public void Playing_your_seat_keeps_everyone_alive_and_the_ledger_flat()
        {
            var failures = new List<string>();
            for (var practice = 0; practice < 8; practice++)
            {
                foreach (var (where, result) in Runs(practice, TeaPracticePlay.Plays))
                {
                    foreach (var death in result.Deaths)
                        failures.Add(where + " 陣亡：" + Describe(death));
                    foreach (var floor in result.Floors)
                        failures.Add(where + " 保底：" + Describe(floor));
                    for (var slot = 0; slot < 8; slot++)
                    {
                        if (result.MaxGap[slot] > GapTolerance)
                            failures.Add(FormattableString.Invariant($"{where} {Roles[slot]} 欠量偏多 {result.MaxGap[slot]:0.000}（{result.MaxGapLabel[slot]}）"));
                        if (result.MinGap[slot] < -GapTolerance)
                            failures.Add(FormattableString.Invariant($"{where} {Roles[slot]} 欠量偏少 {result.MinGap[slot]:0.000}（{result.MinGapLabel[slot]}）"));
                        // 每一下實際傷害和照計畫的傷害要相同（出招前的血量會把欠量補平，只看欠量抓不到單一招的差異）。
                        if (result.MaxDamageDiff[slot] > GapTolerance)
                            failures.Add(FormattableString.Invariant($"{where} {Roles[slot]} 實際比照計畫多 {result.MaxDamageDiff[slot]:0.000}（{result.MaxDamageDiffLabel[slot]}）"));
                        if (result.MinDamageDiff[slot] < -GapTolerance)
                            failures.Add(FormattableString.Invariant($"{where} {Roles[slot]} 實際比照計畫少 {result.MinDamageDiff[slot]:0.000}（{result.MinDamageDiffLabel[slot]}）"));
                    }
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }

        [Fact]
        public void Healer_who_never_heals_gets_teammates_killed_in_every_full_run()
        {
            // 使用者 2026-12-20：「你練補師、不補血的時候，NPC 坦克也不會被打死。憑什麼…」——不補血（減傷、護盾照放）要有後果。
            var failures = new List<string>();
            foreach (var healer in new[] { 2, 3 })
            {
                foreach (var lineup in TeaIncomingData.Lineups)
                {
                    for (var seed = 0; seed < FullRunSeeds; seed++)
                    {
                        var result = TeaIncomingSurvival.SimulateFullRun(lineup, seed, healer, TeaPracticePlay.NoHeals);
                        var where = FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[healer]} 不補血 全程 種子 {seed}");
                        if (!result.Deaths.Any(death => death.Fault && death.Slot != healer))
                            failures.Add(where + "：沒有模擬隊員因為練習者而陣亡");
                        if (result.Deaths.Any(death => death.Slot != healer && !death.Fault))
                            failures.Add(where + "：有模擬隊員陣亡但沒有判成練習者的責任");
                    }
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }

        [Fact]
        public void Skipping_your_part_never_triggers_the_floor()
        {
            // 保底只給模擬或資料的誤差。練習者不補血、或什麼都不做時，被打死的都是練習者的責任（含先死一位之後的連帶），不能保底。
            var failures = new List<string>();
            foreach (var play in new[] { TeaPracticePlay.NoHeals, TeaPracticePlay.Afk })
            {
                for (var practice = 0; practice < 8; practice++)
                {
                    if (play == TeaPracticePlay.NoHeals && practice != 2 && practice != 3)
                        continue;
                    foreach (var (where, result) in Runs(practice, play))
                    {
                        foreach (var floor in result.Floors)
                            failures.Add(FormattableString.Invariant($"{where}（{play}）保底：{Describe(floor)}"));
                        foreach (var death in result.Deaths.Where(death => death.Slot != practice && !death.Fault))
                            failures.Add(FormattableString.Invariant($"{where}（{play}）陣亡但不是練習者的責任：{Describe(death)}"));
                    }
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }

        [Fact]
        public void Tank_who_does_nothing_dies_and_takes_teammates_with_them_in_the_full_run()
        {
            var failures = new List<string>();
            foreach (var tank in new[] { 0, 1 })
            {
                foreach (var lineup in TeaIncomingData.Lineups)
                {
                    var runs = Enumerable.Range(0, FullRunSeeds).Select(seed => TeaIncomingSurvival.SimulateFullRun(lineup, seed, tank, TeaPracticePlay.Afk)).ToList();
                    if (runs.Any(result => !result.Deaths.Any(death => death.Slot == tank)))
                        failures.Add(FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[tank]} 什麼都不做：有一場練習者自己沒死"));
                    // 繁中服分支（2026-12-20）：隊友也要跟著陣亡（坦克倒了，首領轉打別人；連帶不保底），而且沒有保底。
                    if (runs.Any(result => !result.Deaths.Any(death => death.Slot != tank)))
                        failures.Add(FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[tank]} 什麼都不做：有一場隊友都沒死"));
                    if (runs.Any(result => result.Floors.Count > 0))
                        failures.Add(FormattableString.Invariant($"配置 {lineup.Name} 練 {Roles[tank]} 什麼都不做：有保底"));
                }
            }
            Assert.True(failures.Count == 0, Summary(failures));
        }
    }
}
