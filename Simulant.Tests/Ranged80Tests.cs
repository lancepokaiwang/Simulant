using System;
using System.IO;
using Xunit;

namespace Simulant.Tests
{
    // AutoTest 複製完整原始碼。只檢查動作分派與狀態銜接，沒有載入原生量譜或執行遊戲。
    public class Ranged80Tests
    {
        private static string ReadJob(string job)
        {
            var assembly = typeof(Ranged80Tests).Assembly;
            var start = new Uri(assembly.CodeBase).LocalPath;
            for (var dir = new FileInfo(start).Directory; dir != null; dir = dir.Parent)
            {
                var path = Path.Combine(dir.FullName, "Simulant", "Simulation", "Runtime",
                    "PlayerActions", "Jobs", job + "Actions.cs");
                if (File.Exists(path))
                    return File.ReadAllText(path);
            }
            throw new FileNotFoundException(job);
        }

        private static void InOrder(string job, params string[] steps)
        {
            var source = ReadJob(job);
            var offset = 0;
            foreach (var step in steps)
            {
                var found = source.IndexOf(step, offset, StringComparison.Ordinal);
                Assert.True(found >= 0, $"{job} 缺少銜接步驟 {step}");
                offset = found + step.Length;
            }
        }

        [Theory]
        [InlineData("溃烂爆发", 181, "Spend以太超流(player, request)")]
        [InlineData("火神召唤", 25805, "GetArcanum(element)")]
        [InlineData("土神召唤", 25806, "GetArcanum(element)")]
        [InlineData("风神召唤", 25807, "GetArcanum(element)")]
        [InlineData("红宝石灾祸", 25827, "SpendAttunement(player, request, attunement)")]
        [InlineData("黄宝石灾祸", 25828, "SpendAttunement(player, request, attunement)")]
        [InlineData("绿宝石灾祸", 25829, "SpendAttunement(player, request, attunement)")]
        public void Summoner_dispatches_synced_actions(string name, int id, string resource)
        {
            var source = ReadJob("Summoner");
            Assert.Contains($"{name} = {id},", source);
            var start = source.IndexOf($"case ActionId.{name}:", StringComparison.Ordinal);
            Assert.True(start >= 0);
            var end = source.IndexOf("return false;", start, StringComparison.Ordinal);
            if (id != 181)
                end = source.IndexOf("return false;", end + 1, StringComparison.Ordinal);
            Assert.Contains(resource, source.Substring(start, end - start));
        }

        [Fact]
        public void Summoner_uses_synced_gems_and_respects_trait_levels()
        {
            InOrder("Summoner", "player.Level >= 96 && hits.Length != 0", "StatusId.灼热之闪预备",
                "ActionId.火神召唤II : ActionId.火神召唤", "action - summonBase + 1",
                "gauge.SetAttunement", "player.Level >= 86 && element == Attunement.火",
                "player.Level >= 86 && element == Attunement.风", "case ActionId.红宝石灾祸:",
                "TryGetEnemySpell(player, request, out target, out mpCost)", "areaGem = action >= ActionId.红宝石灾祸",
                "areaGem ? ActionId.红宝石灾祸 : ActionId.红宝石之仪", "action - gemBase + 1",
                "SpendAttunement", "player.Level >= 86 && attunement == Attunement.土", "ChangeMp(player, -mpCost)",
                "player.Level >= 80 ? AetherFlags.PhoenixPrimed");
        }

        [Fact]
        public void Black_mage_checks_stance_before_spending_and_caps_polyglot()
            => InOrder("BlackMage", "needsFire =", "ActionId.炽炎", "ActionId.核爆", "ActionId.绝望",
                "needsIce =", "ActionId.灵极魂", "ActionId.玄冰", "ActionId.冰澈",
                "needsFire && gauge.AstralStacks == 0", "needsIce && gauge.UmbralStacks == 0",
                "RejectActionResult(request, 572)", "BuildSpell(main, action, gauge)",
                "TrySpendGauge(player, request, gauge.PolyglotStacks, 1)", "player.Level >= 80 ? 2 : 1");

        [Fact]
        public void Bard_consumes_proc_and_checks_voice()
            => InOrder("Bard", "case ActionId.爆发射击:", "TryHawksEye", "case ActionId.辉煌箭:",
                "RemoveStatus(player, barrage ? StatusId.纷乱箭 : StatusId.鹰眼)",
                "gauge.SoulVoice < 20", "gauge.SoulVoice.Set(0)", "player.Level >= 80", "GainGauge(gauge.SoulVoice, 5)");

        [Fact]
        public void Heated_shots_share_base_combo_and_grant_battery()
            => InOrder("Machinist", "case ActionId.热分裂弹:", "AddCombo(target, ActionId.分裂弹)",
                "case ActionId.热独头弹:", "HasCombo(ActionId.分裂弹)", "AddCombo(target, ActionId.独头弹",
                "case ActionId.热狙击弹:", "HasCombo(ActionId.独头弹)", "AddBattery(main, target, 10)");

        [Fact]
        public void Dancer_counts_matching_steps_and_resolves_the_finish()
            => InOrder("Dancer", "HasCombo(ActionId.瀑泻)", "AddBasicProc", "SpendProc(player, request",
                "current.DanceSteps[stepIndex].Get() == step", "current.StepIndex.Set((byte)(stepIndex + 1))",
                "RequireStatus(player, request, activeDance)", "FinishAction(isTechnical, stepCount)");

        [Fact]
        public void Red_mage_spends_three_stacks_then_requires_a_finisher_for_scorch()
            => InOrder("RedMage", "secondStrike && HasCombo(ActionId.回刺)", "HasCombo(ActionId.交击斩)",
                "AddManaStack(main, target)", "TrySpendGauge(player, request, GetGauge().ManaStacks, 3)",
                "case ActionId.焦热:", "HasCombo(ActionId.赤核爆) || HasCombo(ActionId.赤神圣)");

        [Fact]
        public void Pictomancer_finishes_colors_and_uses_one_hammer_at_eighty()
            => InOrder("Pictomancer", "HammerCapacity(byte level) => level >= 86 ? (byte)3 : (byte)1",
                "hues != step", "RemoveStatus(player, StatusId.以太色调II)", "player.Level >= 80",
                "before.Paint + 1", "before.Palette + 25", "param: HammerCapacity(player.Level)",
                "GetStacks(player, StatusId.重锤连击) != expectedStacks");
    }
}
