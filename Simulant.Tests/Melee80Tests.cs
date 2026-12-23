using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    // AutoTest copies the job sources. These contracts do not load ACT or invoke game hooks.
    public class Melee80Tests
    {
        private static string Job(string name, [CallerFilePath] string test = "")
        {
            var root = Path.GetDirectoryName(Path.GetDirectoryName(test));
            var path = Path.Combine(root, "Simulant", "Simulation", "Runtime", "PlayerActions", "Jobs", name + "Actions.cs");
            var source = Regex.Replace(File.ReadAllText(path), @"//[^\r\n]*", "");
            return Regex.Replace(source, @"\s+", " ");
        }

        [Fact]
        public void Dragoon_both_pre_upgrade_routes_reach_their_fourth_hit()
        {
            var source = Job("Dragoon");
            foreach (var pair in new[] { "贯通刺 = 78,", "直刺 = 84,", "开膛枪 = 87,", "樱花怒放 = 88,", "樱花怒放 = 118," })
                Assert.Contains(pair, source);
            foreach (var cases in new[] { "贯通刺: case ActionId.前冲刺", "开膛枪: case ActionId.螺旋击",
                "直刺: case ActionId.苍穹刺", "樱花怒放: case ActionId.樱花缭乱" })
                Assert.Contains("case ActionId." + cases + ":", source);
            Assert.Equal(2, Regex.Matches(source, Regex.Escape("HasCombo(ActionId.精准刺) || HasCombo(ActionId.龙眼雷电)")).Count);
            Assert.Contains("HasCombo(ActionId.贯通刺) || HasCombo(ActionId.前冲刺)", source);
            Assert.Contains("HasCombo(ActionId.开膛枪) || HasCombo(ActionId.螺旋击)", source);
            Assert.Contains("action == ActionId.樱花怒放 ? StatusId.樱花怒放 : StatusId.樱花缭乱, 24,", source);
            Assert.Contains("action == ActionId.龙牙龙爪 ? HasCombo(ActionId.直刺) || HasCombo(ActionId.苍穹刺) " +
                ": HasCombo(ActionId.樱花怒放) || HasCombo(ActionId.樱花缭乱)", source);
            Assert.Contains("HasCombo(ActionId.龙尾大回旋) || HasCombo(ActionId.龙牙龙爪)", source);
        }

        [Fact]
        public void Dragoon_higher_level_traits_are_gated()
        {
            var source = Job("Dragoon");
            Assert.Contains("if (player.Level >= 82) main.AddStatus(hits[0].Target, StatusId.龙眼,", source);
            Assert.Contains("if (packet.Caster.Level < 90) return; GainGauge(GetGauge().FirstmindsFocusCount", source);
            Assert.Contains("if (player.Level >= 92 && hits.Length != 0) main.AddStatus(hits[0].Target, StatusId.龙炎升预备,", source);
            Assert.Contains("if (player.Level >= 100 && hits.Length != 0) main.AddStatus(hits[0].Target, StatusId.渡星冲预备,", source);
        }

        [Fact]
        public void Monk_basic_forms_and_brotherhood_use_pre_upgrade_rules()
        {
            var source = Job("Monk");
            Assert.Contains("case ActionId.连击: case ActionId.猿舞连击:", source);
            Assert.Contains("case ActionId.正拳: case ActionId.龙颚正拳:", source);
            Assert.Contains("case ActionId.崩拳: case ActionId.豹袭崩拳:", source);
            Assert.Contains("player.Level >= 88 && hit.Target.Identity == player.Identity ? (ushort)0x6400 : (ushort)0x1400", source);
            Assert.Contains("holder.Level >= 88 || _random.Next(100) < 20", source);
        }

        [Fact]
        public void Ninja_finishers_build_ninki_and_bunshin_still_has_five_stacks()
        {
            var source = Job("Ninja");
            Assert.Contains("(action == ActionId.旋风刃 || action == ActionId.强甲破点突) && HasCombo(ActionId.绝风)", source);
            Assert.Contains("player.Level >= 84 ? (byte)10 : (byte)5", source);
            Assert.Contains("StatusId.分身之术, 30, param: 5", source);
            Assert.Contains("if (player.Level >= 82) packet.AddStatus(player, StatusId.残影镰鼬预备", source);
        }

        [Fact]
        public void Samurai_basic_starters_feed_both_sen_routes()
        {
            var source = Job("Samurai");
            Assert.Contains("HasCombo(ActionId.刃风) || HasCombo(ActionId.晓风)", source);
            Assert.Contains("HasCombo(月光 ? ActionId.阵风 : ActionId.士风)", source);
            Assert.Contains("HasCombo(ActionId.风光) || HasCombo(ActionId.风雅)", source);
            Assert.Contains("action != ActionId.彼岸花 && player.Level >= 74", source);
        }

        [Fact]
        public void Reaper_final_reaping_cannot_reapply_enhancement_on_exit()
        {
            var source = Job("Reaper");
            Assert.Contains("gluttony && player.Level >= 96 ? StatusId.处刑人 : StatusId.妖异之镰", source);
            Assert.Contains("gauge.LemureShroud.Set(5)", source);
            Assert.Contains("if (enshroud.LemureShroud.Get() != 0) main.AddStatus(target, isVoid ?", source);
            Assert.Contains("if (enshroud.LemureShroud.Get() == 0) EndEnshroud(player); else if (player.Level >= 86", source);
        }

        [Fact]
        public void Viper_both_twins_are_available_before_rattling_coil()
        {
            var source = Job("Viper");
            Assert.Contains("if (player.Level >= 82) GainCoil(packet, slot, gauge)", source);
            Assert.Contains("if (player.Level < (single ? 75 : 80)) return; ReadyFollowUp(", source);
            Assert.Contains("if (packet.Caster.Level < 90) return;", source);
        }
    }
}
