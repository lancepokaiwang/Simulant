using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    // AutoTest 複製 Simulant 的 .cs 檔。只驗證技能分派、前置條件與等級限制，無需載入遊戲記憶體。
    public class TankHealer80Tests
    {
        private static string Job(string job)
        {
            for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var path = Path.Combine(dir.FullName, "Simulant", "Simulation", "Runtime", "PlayerActions", "Jobs", job + "Actions.cs");
                if (File.Exists(path))
                    return Regex.Replace(File.ReadAllText(path), @"\s+", " ");
            }
            throw new FileNotFoundException(job + "Actions.cs");
        }

        [Theory]
        [InlineData("Paladin", "深奥之灵=29 安魂祈祷=7383 圣灵=7384 悔罪=16459 调停=16461 赎罪剑=16460 祈告剑=36918 葬送剑=36919")]
        [InlineData("Warrior", "战嚎=52 狂魂=16465 原初的解放=7389 裂石飞环=3549")]
        [InlineData("DarkKnight", "血乱=7390 寂灭=7391 血溅=7392 掠影示现=16472")]
        [InlineData("Gunbreaker", "烈牙=16146 猛兽爪=16147 凶禽爪=16150 撕喉=16156 裂膛=16157 穿目=16158 血壤=16164")]
        [InlineData("WhiteMage", "闪耀=16533 神圣=139 医济=133 天辉=16532 安慰之心=16531 狂喜之心=16534 苦难之心=16535")]
        [InlineData("Scholar", "秘策=16542 鼓舞激励之策=185 士气高扬之策=186 死炎法=16541 蛊毒法=16540")]
        [InlineData("Astrologian", "煞星=16555 焚灼=16554 天宫图=16557 天宫图_治疗=16558 阳星相位=3601 星极抽卡=37017 灵极抽卡=37018")]
        [InlineData("Sage", "均衡=24290 均衡诊断=24291 均衡预后=24292 注药II=24306 发炎II=24307 均衡注药II=24308")]
        public void Synced_actions_have_ids_and_handlers(string job, string actions)
        {
            var source = Job(job);
            var ids = Regex.Match(source, @"enum ActionId[^{]+\{([^}]+)\}").Groups[1].Value;
            foreach (var pair in actions.Split(' '))
            {
                var item = pair.Split('=');
                Assert.Matches(@"\b" + item[0] + " = " + item[1] + @"\b", ids);
                Assert.Contains("case ActionId." + item[0] + ":", source);
            }
        }

        [Fact]
        public void Requiescat_has_four_stacks_and_confiteor_stops_before_blades()
        {
            var source = Job("Paladin");
            Assert.Contains("case ActionId.安魂祈祷: case ActionId.绝对统治:", source);
            Assert.Contains("StatusId.安魂祈祷, 30, param: 4, atSource: true", source);
            Assert.Contains("StatusId.悔罪预备, 30, atSource: true", source);
            Assert.Contains("Set悔罪ComboStep(player, player.Level >= 90 ? nextStep : (byte)0)", source);
            Assert.Contains("if (player.Level >= 100 && nextStep == 0)", source);
            Assert.Contains("if (player.Level >= 84) packet.AddHeal", source);
            Assert.Contains("if (player.Level >= 88) main.AddHeal(party", source);
        }

        [Fact]
        public void Inner_release_consumes_a_stack_before_testing_for_enhanced_fury()
        {
            var source = Job("Warrior");
            Assert.Contains("ConsumeStatusStack(player, StatusId.原初的解放); if (player.Level < 96) return true;", source);
            Assert.Contains("if (player.Level >= 90) main.AddStatus(player, StatusId.蛮荒崩裂预备", source);
        }

        [Fact]
        public void Delirium_and_blood_weapon_consume_independently()
        {
            var source = Job("DarkKnight");
            Assert.Contains("DarkKnightRules.DeliriumStatus(player.Level)", source);
            Assert.Contains("spender.BloodCost != 0 && !TrySpendGauge", source);
            Assert.Contains("ConsumeStatusStack(player, StatusId.血乱_低阶)", source);
            Assert.Contains("ConsumeStatusStack(player, StatusId.嗜血)", source);
            Assert.Contains("main.AddMpRecovery(first.Target, 血乱Mp)", source);
        }

        [Fact]
        public void Bloodfest_doubles_synced_capacity_without_unlocking_later_continuations()
        {
            var source = Job("Gunbreaker");
            Assert.Contains("player.Level >= 88 ? (byte)3 : (byte)2", source);
            Assert.Contains("AddAmmo(main, target, AmmoCapacity(player), bloodfest: true)", source);
            Assert.Contains("AmmoCapacity(packet.Caster) * (doubled ? 2 : 1)", source);
            Assert.Contains("if (player.Level >= 86) ready = StatusId.超高速预备", source);
            Assert.Contains("if (player.Level >= 96) ready = StatusId.命运之印预备", source);
            Assert.Contains("if (player.Level >= 100) main.AddStatus(target, StatusId.心有灵狮", source);
        }

        [Fact]
        public void Healer_status_chains_use_synced_actions()
        {
            var whm = Job("WhiteMage");
            Assert.Contains("main.AddHoTDoT(hit.Target, StatusId.医济, 15", whm);
            Assert.Contains("if (player.Level >= 92) main.AddStatus(player, StatusId.闪飒预备", whm);
            Assert.Contains("if (player.Level >= 100) main.AddStatus(player, StatusId.神爱抚预备", whm);
            var sch = Job("Scholar");
            Assert.Contains("recitation && (action == ActionId.鼓舞激励之策 || action == ActionId.士气高扬之策", sch);
            Assert.Contains("RemoveStatus(player, StatusId.秘策)", sch);
            var ast = Job("Astrologian");
            Assert.Contains("RemoveStatus(hit.Target, StatusId.天宫图, player); AddHoroscope(main, hit.Target, enhanced: true)", ast);
            Assert.Contains("DrawCards(draw, player.Level)", ast);
            var sge = Job("Sage");
            Assert.Contains("action == ActionId.均衡注药II ? StatusId.均衡注药II", sge);
            Assert.Contains("action != ActionId.预后 && !SpendEukrasia(player, request)", sge);
            Assert.Contains("eukrasia.Set(0); RemoveStatus(player, StatusId.均衡)", sge);
        }
    }
}
