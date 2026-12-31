using Simulant.ACT;
using System;
using System.Threading;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>等待 OverlayPlugin 的 260 行（遊戲戰鬥狀態）；等不到時要照樣進戰並傳回警告（繁中服分支）。</summary>
    public sealed class ACTCombatStartTests
    {
        private const string Enter = "260|2026-12-27T00:00:00|1|1|0|1|x";
        private const string Leave = "260|2026-12-27T00:00:00|0|0|0|1|x";

        [Fact]
        public void Entry_line_during_wait_is_success()
        {
            var combat = new ACTCombatStart();
            Assert.Null(combat.Wait(() => combat.Read(Enter), CancellationToken.None));
        }

        [Fact]
        public void Missing_entry_still_enters_combat_and_warns()
        {
            var combat = new ACTCombatStart();
            var entered = false;
            Assert.Contains("OverlayPlugin", combat.Wait(() => entered = true, CancellationToken.None, timeout: 20));
            Assert.True(entered);
        }

        [Fact]
        public void Missing_exit_still_enters_combat_and_warns_once()
        {
            var combat = new ACTCombatStart();
            combat.Read(Enter);
            var entered = 0;
            Assert.Contains("脫戰", combat.Wait(() => { entered++; combat.Read(Enter); }, CancellationToken.None, timeout: 20));
            Assert.Equal(1, entered);
        }

        [Fact]
        public void Waits_for_previous_exit_before_entering()
        {
            var combat = new ACTCombatStart();
            combat.Read(Enter);
            var left = false;
            var leave = new Thread(() => { Thread.Sleep(50); left = true; combat.Read(Leave); });
            leave.Start();
            Assert.Null(combat.Wait(() => { Assert.True(left); combat.Read(Enter); }, CancellationToken.None, timeout: 5000));
            leave.Join();
        }

        [Fact]
        public void Cancellation_does_not_enter_combat()
        {
            var combat = new ACTCombatStart();
            var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            Assert.ThrowsAny<OperationCanceledException>(() => combat.Wait(() => throw new InvalidOperationException(), cancelled.Token));
        }
    }
}
