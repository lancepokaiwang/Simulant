// 繁中服分支新增（2026-12-20，最終審查修正）：絕亞首領傷害「練習者造成的缺口」（TeaIncomingChoice 的 Shortfall 系列）與相關呼叫點的測試。
// 出招前的血量（ApplyHpCheckpoints）原本把被打到的人一律補到紀錄那一場的比例，連練習者沒開減傷、沒上盾、沒補血多掉的血也補回來，
// 違反使用者的規則「保底只擋模擬或資料錯誤；沒補血、沒減傷、沒進分攤照樣死」。改成只補模擬造成的缺口：
// 每個人記一個缺口（照紀錄做時的血量 − 實際血量），出招前補到「紀錄的比例 − 缺口」。示範模式與重播不算缺口（替身照紀錄放），行為不變。
// 另外：單獨練 P2 從頭開始時首領傷害在開場倒數期間就開始（倒數期間自己上的護盾進帳本）。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Simulant.Content.U5a.Data;
using Xunit;

namespace Simulant.Tests
{
    public class TeaIncomingShortfallTests
    {
        private const double Max = 1000;

        [Fact]
        public void Shortfall_is_tracked_only_for_live_practice()
        {
            // 示範模式（替身照紀錄放）與重播（重現當時的結果）不算缺口：出招前照紀錄的比例補，行為同以前。
            Assert.True(TeaIncomingChoice.TracksShortfall(demo: false, replay: false));
            Assert.False(TeaIncomingChoice.TracksShortfall(demo: true, replay: false));
            Assert.False(TeaIncomingChoice.TracksShortfall(demo: false, replay: true));
            Assert.False(TeaIncomingChoice.TracksShortfall(demo: true, replay: true));
        }

        [Fact]
        public void Practice_owes_only_role_actions_when_the_job_differs()
        {
            // 你的職業和紀錄那個位置相同時，紀錄裡那個位置的減傷、護盾都算你該放的；不同時只算職能技能（同示範替身職業不同的規則）。
            Assert.True(TeaIncomingChoice.PracticeOwes(747, jobMatches: true));    // 暗影牆
            Assert.False(TeaIncomingChoice.PracticeOwes(747, jobMatches: false));
            foreach (var role in new ushort[] { 1191, 1193, 1195, 1203 })        // 鐵壁、雪仇、牽制、昏亂
                Assert.True(TeaIncomingChoice.PracticeOwes(role, jobMatches: false));
        }

        [Fact]
        public void Planned_status_ids_replace_the_practice_contribution()
        {
            // 照紀錄做時身上的狀態：只有你放的拿掉（你放了不同的減傷，照紀錄那一份比，比較公平），別人也放了同一個的照留，
            // 沒有施放者的（IncomingHitAdjusted 當作在身上的）照留，再加上紀錄裡你這時應該在的。
            const uint practice = 10, other = 20;
            var ids = new ushort[] { 1191, 1193, 9999, 100 };
            var pairs = new (ushort, uint)[] { (1191, practice), (1193, other), (100, practice), (100, other) };
            var result = TeaIncomingChoice.PlannedStatusIds(ids, pairs, practice, new ushort[] { 747 });
            Assert.Equal(new ushort[] { 100, 747, 1193, 9999 }, result.OrderBy(id => id).ToArray());
            // 紀錄裡你這時也開著鐵壁：照留。
            result = TeaIncomingChoice.PlannedStatusIds(ids, pairs, practice, new ushort[] { 1191 });
            Assert.Contains((ushort)1191, result);
            Assert.Empty(TeaIncomingChoice.PlannedStatusIds(new ushort[0], new (ushort, uint)[0], practice, new ushort[0]));
        }

        [Fact]
        public void Planned_dealt_uses_others_shields_then_the_planned_shield()
        {
            // 未減傷 1000、照紀錄做的乘數 0.8 → 800；別人的護盾這一下實際吸收 100 → 700；紀錄裡你的護盾剩 50 → 650。
            Assert.Equal(650, TeaIncomingChoice.PlannedDealt(1000, 0.8, 100, 50, out var used), 6);
            Assert.Equal(50, used, 6);
            // 紀錄的護盾夠大：全部吸收，用掉 700。
            Assert.Equal(0, TeaIncomingChoice.PlannedDealt(1000, 0.8, 100, 1000, out used), 6);
            Assert.Equal(700, used, 6);
            // 照紀錄做是無敵（乘數 0）：0，紀錄的護盾不動。
            Assert.Equal(0, TeaIncomingChoice.PlannedDealt(1000, 0, 0, 300, out used), 6);
            Assert.Equal(0, used, 6);
            // 負的輸入當 0。
            Assert.Equal(1000, TeaIncomingChoice.PlannedDealt(1000, 1, -5, -5, out used), 6);
            Assert.Equal(0, used, 6);
        }

        [Fact]
        public void A_hit_without_the_planned_mitigation_leaves_a_shortfall()
        {
            // 紀錄裡你這時開著 20% 的減傷，你沒開：實際扣 500、照紀錄做會扣 400，缺口 100。
            Assert.Equal(100, TeaIncomingChoice.ShortfallAfterHit(0, 500, 400, 500, Max), 6);
            // 你做得比紀錄好（多開了減傷）：缺口是負的（照紀錄做的血量比較低）。
            Assert.Equal(-100, TeaIncomingChoice.ShortfallAfterHit(0, 300, 400, 700, Max), 6);
            // 缺口不超過實際的缺血。
            Assert.Equal(100, TeaIncomingChoice.ShortfallAfterHit(50, 900, 0, 900, Max), 6);
            // 陣亡時歸零。
            Assert.Equal(0, TeaIncomingChoice.ShortfallAfterHit(200, 600, 100, 0, Max), 6);
        }

        [Fact]
        public void Shared_heals_fill_the_simulated_part_first()
        {
            // 別人的治療（假補師、坦克補滿、出招前的血量）兩個世界都有：缺口只受實際缺血的上限影響。
            // 缺口 300、實際缺 500：補 100（缺 400）→ 還是 300；再補 200（缺 200）→ 200；補滿 → 0。
            Assert.Equal(300, TeaIncomingChoice.NormalizeShortfall(300, 600, Max), 6);
            Assert.Equal(200, TeaIncomingChoice.NormalizeShortfall(300, 800, Max), 6);
            Assert.Equal(0, TeaIncomingChoice.NormalizeShortfall(300, Max, Max), 6);
            // 負的缺口不低於 −血量（照紀錄做的血量不低於 0），滿血時歸零。
            Assert.Equal(-100, TeaIncomingChoice.NormalizeShortfall(-500, 100, Max), 6);
            Assert.Equal(0, TeaIncomingChoice.NormalizeShortfall(-50, Max, Max), 6);
            Assert.Equal(0, TeaIncomingChoice.NormalizeShortfall(100, 0, Max), 6);
            Assert.Equal(0, TeaIncomingChoice.NormalizeShortfall(100, 500, 0), 6);
        }

        [Fact]
        public void Planned_practice_heals_you_skip_become_a_shortfall()
        {
            // 紀錄裡你那個位置在這時補了 300：照紀錄做的那個世界補了，你沒補，缺口 +300。
            Assert.Equal(300, TeaIncomingChoice.ShortfallAfterPlannedHeal(0, 300, 500, Max), 6);
            // 照紀錄做的那個世界只缺 400（缺口 100），紀錄補 600 只補得到 400。
            Assert.Equal(500, TeaIncomingChoice.ShortfallAfterPlannedHeal(100, 600, 500, Max), 6);
            // 實際已經滿血：沒有缺口。
            Assert.Equal(0, TeaIncomingChoice.ShortfallAfterPlannedHeal(0, 300, Max, Max), 6);
        }

        [Fact]
        public void Healing_earlier_than_the_record_is_not_penalized()
        {
            // 缺 500：你在 10 秒先補 300（缺口變成 −300），紀錄的那一筆 300 在 12 秒，算進來之後缺口回到 0。
            var shortfall = TeaIncomingChoice.ShortfallAfterPracticeHeal(0, 300, 500, Max);
            Assert.Equal(-300, shortfall, 6);
            shortfall = TeaIncomingChoice.ShortfallAfterPlannedHeal(shortfall, 300, 800, Max);
            Assert.Equal(0, shortfall, 6);
            // 你比紀錄晚補：紀錄那一筆先算（缺口 300），你補了之後回到 0。
            shortfall = TeaIncomingChoice.ShortfallAfterPlannedHeal(0, 300, 500, Max);
            Assert.Equal(0, TeaIncomingChoice.ShortfallAfterPracticeHeal(shortfall, 300, 500, Max), 6);
            // 補過頭只算補到的量（缺 50 補 500：補滿，缺口歸零）。
            Assert.Equal(0, TeaIncomingChoice.ShortfallAfterPracticeHeal(100, 500, 950, Max), 6);
        }

        [Fact]
        public void Hp_checkpoint_leaves_the_practice_shortfall()
        {
            // 紀錄的比例 0.9（900）：缺口 0 時同以前，補到 900。
            Assert.Equal(400, TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9, 0, out var after), 6);
            Assert.Equal(0, after, 6);
            Assert.Equal(TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9), TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9, 0, out after));
            // 缺口 100：只補到 800（你造成的 100 不補），缺口還在。
            Assert.Equal(300, TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9, 100, out after), 6);
            Assert.Equal(100, after, 6);
            // 缺口等於缺血（全部是你造成的）：不補。
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9, 500, out after), 6);
            Assert.Equal(500, after, 6);
            // 缺口比實際缺血大（之前被別人補過）：先照缺血的上限算。
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(700, Max, 0.9, 400, out after), 6);
            Assert.Equal(300, after, 6);
            // 你做得比紀錄好（缺口 −200）：照一般補到 900，兩個世界都補到 900，缺口歸零。
            Assert.Equal(400, TeaIncomingChoice.HpCheckpointTopUp(500, Max, 0.9, -200, out after), 6);
            Assert.Equal(0, after, 6);
            // 實際已經有 900、照紀錄做只有 800：不補，照紀錄做的世界補到 900，缺口 0。
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(900, Max, 0.9, -100, out after), 6);
            Assert.Equal(0, after, 6);
            // 沒有比例（NaN）：不補，缺口不變。
            Assert.Equal(0, TeaIncomingChoice.HpCheckpointTopUp(500, Max, double.NaN, 100, out after), 6);
            Assert.Equal(100, after, 6);
        }

        [Fact]
        public void A_whole_sequence_keeps_your_mistake_and_fixes_the_simulation()
        {
            // 你沒開紀錄裡的減傷，吃了 600（照紀錄做是 450）：缺口 150。
            var hp = Max - 600;
            var shortfall = TeaIncomingChoice.ShortfallAfterHit(0, 600, 450, hp, Max);
            Assert.Equal(150, shortfall, 6);
            // 假補師照紀錄補了 200（兩個世界都有）：缺血 400，缺口還是 150。
            hp += 200;
            shortfall = TeaIncomingChoice.NormalizeShortfall(shortfall, hp, Max);
            Assert.Equal(150, shortfall, 6);
            // 下一招前紀錄那一場是滿血：只補到 850，你多掉的 150 留著。
            var topUp = TeaIncomingChoice.HpCheckpointTopUp(hp, Max, 1.0, shortfall, out shortfall);
            Assert.Equal(250, topUp, 6);
            hp += topUp;
            Assert.Equal(850, hp, 6);
            Assert.Equal(150, shortfall, 6);
            // 同一個情境你有開（照紀錄做）：吃 450（缺口 0），假補師補 200，出招前補滿（補 250）。
            hp = Max - 450;
            shortfall = TeaIncomingChoice.ShortfallAfterHit(0, 450, 450, hp, Max);
            Assert.Equal(0, shortfall, 6);
            hp += 200;
            Assert.Equal(250, TeaIncomingChoice.HpCheckpointTopUp(hp, Max, 1.0, shortfall, out shortfall), 6);
            Assert.Equal(0, shortfall, 6);
        }

        [Fact]
        public void Hp_checkpoint_call_site_uses_the_shortfall()
        {
            var source = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaPreset.Incoming.cs"));
            var checkpoints = Body(source, @"private void ApplyHpCheckpoints\(");
            // 出招前的血量扣掉練習者造成的缺口（不另外跳過練習者本人：模擬造成的缺口照補）。
            Assert.Matches(@"HpCheckpointTopUp\([^;]*,\s*shortfall,\s*out\s+(?:var\s+)?\w+\)", checkpoints);
            Assert.Contains("Shortfall", checkpoints);
            // 每一下結算後記缺口；你自己的治療從缺口扣掉；紀錄裡你那個位置的治療算進缺口。
            var core = Body(source, @"private void IncomingHitCore\(");
            Assert.Matches(@"TrackShortfallHit\(", core);
            Assert.Matches(@"PlayerHealResolver\s*=\s*\([^)]*\)\s*=>\s*\{[^}]*NotePracticeHeal\(", source);
            Assert.Matches(@"PeriodicHealResolver\s*=\s*\([^)]*\)\s*=>\s*\{[^}]*NotePracticeHeal\(", source);
            Assert.Matches(@"CreditPlannedPracticeHeal\(", Body(source, @"private PlanCounts ScheduleIncomingPlan\("));
            // 光子砲把兩個世界都變成 1 血：缺口歸零。
            var helpers = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaPreset.P2Helpers.cs"));
            Assert.Matches(@"ResetIncomingShortfall\(", Body(helpers, @"protected void SetHpToOne\("));
        }

        [Fact]
        public void P2_alone_starts_incoming_before_the_countdown()
        {
            // 單獨練 P2 從頭開始時，首領傷害在開場倒數之前就開始（倒數期間自己上的護盾才進帳本，同 P1、P3）；
            // 串接時 Embedded 先返回（全程的 EmbedPreludeAhead 會在 P1 中途就執行這個方法），第 0 秒的設定節點照舊接續上一段。
            var source = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaP2.cs"));
            var before = Body(source, @"protected override void BeforeMainTimeline\(");
            var embedded = before.IndexOf("if (Embedded)", StringComparison.Ordinal);
            var start = before.IndexOf("StartIncoming(TeaIncomingSegment.P2, 0);", StringComparison.Ordinal);
            var countdown = before.IndexOf("ScheduleCountdown();", StringComparison.Ordinal);
            Assert.True(embedded >= 0 && start > embedded && countdown > start, "TeaP2.BeforeMainTimeline 要在 Embedded 返回之後、ScheduleCountdown 之前呼叫 StartIncoming(TeaIncomingSegment.P2, 0)。");
            Assert.Matches(@"StartIncoming\(TeaIncomingSegment\.P2,\s*TeaIncomingChoice\.Cut\(TeaIncomingSegment\.P2,\s*StartSectionTime\)\)", Body(source, @"private void SetupScene\("));
        }

        /// <summary>從 signature（正規表示式）開始的方法本體（到同一層的右大括號）。</summary>
        private static string Body(string source, string signature)
        {
            var match = Regex.Match(source, signature);
            Assert.True(match.Success, "找不到 " + signature);
            var open = source.IndexOf('{', match.Index);
            var depth = 0;
            for (var i = open; i < source.Length; i++)
            {
                if (source[i] == '{')
                    depth++;
                else if (source[i] == '}' && --depth == 0)
                    return source.Substring(open, i - open + 1);
            }
            throw new InvalidOperationException("方法本體沒有結束：" + signature);
        }

        /// <summary>往上找版本庫裡的檔案（同 TeaP4IncomingTests.FindRepositoryFile）。</summary>
        private static string FindRepositoryFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            var starts = new List<string> { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() };
            var codeBase = typeof(TeaIncomingShortfallTests).Assembly.CodeBase;
            if (Uri.TryCreate(codeBase, UriKind.Absolute, out var uri) && uri.IsFile)
                starts.Insert(0, Path.GetDirectoryName(uri.LocalPath));
            foreach (var start in starts.Where(start => !string.IsNullOrEmpty(start)))
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var candidate = Path.Combine(directory.FullName, relative);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            throw new FileNotFoundException("往上找不到版本庫裡的檔案。", relative);
        }
    }
}
