using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 繁中服分支（合併上游 abed0e7）：進戰不再由小隊服務自動處理，各副本的開場要自己進戰。
    /// 進戰會碰遊戲記憶體與 ACT，離線只核對接線還在。
    /// </summary>
    public class CombatEntryTests
    {
        [Theory]
        [InlineData("U7a", "Presets", "U7aPreset.cs")]
        [InlineData("U7a", "Presets", "P42时间结晶.cs")]
        [InlineData("U5a", "Presets", "TeaPreset.cs")]
        [InlineData("U5a", "Presets", "P4神圣大审判.cs")]
        [InlineData("NecronEx", "Presets", "NecronPreset.cs")]
        public void Own_duties_enter_combat_after_the_opening_is_scheduled(string duty, string folder, string file)
        {
            var source = Read("Simulant", "Content", duty, folder, file);
            Assert.Single(Regex.Matches(source, @"^\s*EnterCombatUnlessCountingDown\(\);", RegexOptions.Multiline));
        }

        [Fact]
        public void Countdown_enters_combat_only_on_the_pull_node()
        {
            var source = Read("Simulant", "Simulation", "SimPresetBase.cs");
            var start = source.IndexOf("void ScheduleOpeningCountdown(", StringComparison.Ordinal);
            var body = source.Substring(start, source.IndexOf("\"開場倒數結束\"", start, StringComparison.Ordinal) - start);
            var pull = body.IndexOf("ScheduleAtOrNow(0,", StringComparison.Ordinal);
            Assert.Contains("WaitForPull();", body.Substring(0, pull));
            Assert.DoesNotContain("EnterCombat();", body.Substring(0, pull));
            Assert.Contains("EnterCombat();", body.Substring(pull));
        }

        [Fact]
        public void Replay_does_not_start_an_act_encounter()
            => Assert.Contains("startEncounter: !IsReplay", Read("Simulant", "Simulation", "SimPresetBase.cs"));

        /// <summary>
        /// ACT 看到傷害紀錄就會自己開一場。重播的命中仍要寫進日誌，但不能帶效果數值；持續傷害、持續補血整行不寫。
        /// </summary>
        [Fact]
        public void Replay_writes_no_damage_or_healing_to_the_act_log()
        {
            var source = Read("Simulant", "Simulation", "Runtime", "SimCombatLog.cs");
            Assert.Contains("private static bool OmitEffects => SimReplay.ReplayPlayback.Current != null;", source);
            // 所有 21/22 行的效果欄都只從這一處產生。
            Assert.Single(Regex.Matches(source, @"= FormatAbilityEffects\("));
            Assert.Contains("FormatAbilityEffects(count == 0 || OmitEffects ? null : effects(index))", source);
            var start = source.IndexOf("void PeriodicEffect(", StringComparison.Ordinal);
            var body = source.Substring(start, source.IndexOf("Write(24,", start, StringComparison.Ordinal) - start);
            Assert.Matches(@"if \(OmitEffects\)\s+return;", body);
        }

        /// <summary>絕 光暗未來殲滅戰 P1～P4 的首領普攻不停頓（見 SimActor.ExecuteAutoAttack）。首領傷害照算。</summary>
        [Theory]
        [InlineData("U7aPreset.cs", "void AttackTopEnmity(", "Boss.ExecuteAutoAttack(action, target, 0.1f);", "IncomingHit(action,")]
        [InlineData("P4Full.cs", "void ShivaAutoAttack(", "Scene.Shiva.ExecuteAutoAttack(ActionId.AA_P4, target, 0.1f);", "IncomingHit(ActionId.AA_P4,")]
        public void Fru_boss_auto_attacks_do_not_stop_the_boss(string file, string method, string attack, string damage)
        {
            var source = Read("Simulant", "Content", "U7a", "Presets", file);
            var start = source.IndexOf(method, StringComparison.Ordinal);
            var body = source.Substring(start, source.IndexOf(damage, start, StringComparison.Ordinal) - start);
            Assert.Contains(attack, body);
            Assert.DoesNotContain("ExecuteActionEffect(", body);

            var actor = Read("Simulant", "Simulation", "Runtime", "SimActor.LoggedActions.cs");
            start = actor.IndexOf("void ExecuteAutoAttack<", StringComparison.Ordinal);
            body = actor.Substring(start, actor.IndexOf("\n        }", start, StringComparison.Ordinal) - start);
            Assert.DoesNotContain("RecoverAfterAction", body);
            Assert.DoesNotContain("BeforeActionEffect", body);
        }

        private static string Read(params string[] parts)
        {
            var relative = Path.Combine(parts);
            for (var directory = new DirectoryInfo(Path.GetDirectoryName(new Uri(typeof(CombatEntryTests).Assembly.CodeBase).LocalPath));
                directory != null; directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, relative);
                if (File.Exists(candidate))
                    return File.ReadAllText(candidate);
            }
            throw new FileNotFoundException(relative);
        }
    }
}
