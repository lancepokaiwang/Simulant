using Simulant.UI;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>自動重新載入場地的判斷（繁中服分支新增，2026-12-19）：停止後與下一輪開始前重新載入場地（PresetControl）。</summary>
    public class ZoneReloadRulesTests
    {
        [Fact]
        public void IsPendingCurrent_SameWorld_StillNeeded()
            => Assert.True(ZoneReloadRules.IsPendingCurrent(5, 5));

        [Fact]
        public void IsPendingCurrent_WorldChanged_NoLongerNeeded()
            => Assert.False(ZoneReloadRules.IsPendingCurrent(5, 6));

        [Fact]
        public void DecideStart_Reloaded_ProceedsWithPhaseReady()
            => Assert.Equal((true, true), ZoneReloadRules.DecideStart(ZoneReloadResult.Reloaded));

        [Fact]
        public void DecideStart_Skipped_ProceedsTheOldWay()
            => Assert.Equal((true, false), ZoneReloadRules.DecideStart(ZoneReloadResult.Skipped));

        [Fact]
        public void DecideStart_Failed_DoesNotStart()
            => Assert.Equal((false, false), ZoneReloadRules.DecideStart(ZoneReloadResult.Failed));

        [Fact]
        public void DecideStart_Cancelled_DoesNotStart()
            => Assert.Equal((false, false), ZoneReloadRules.DecideStart(ZoneReloadResult.Cancelled));

        [Theory]
        [InlineData(887, null)]
        [InlineData(887, 887)]
        [InlineData(887, 1238)]
        public void ChooseStopTarget_WithSession_UsesTheRequestingRun(int requesting, int? selected)
            => Assert.Equal(StopReloadTarget.RequestingPreset, ZoneReloadRules.ChooseStopTarget(true, requesting, selected));

        [Fact]
        public void ChooseStopTarget_NoSession_SameTerritory_UsesTheSelectedPreset()
            => Assert.Equal(StopReloadTarget.SelectedPreset, ZoneReloadRules.ChooseStopTarget(false, 887, 887));

        [Theory]
        [InlineData(null)]
        [InlineData(1238)]
        public void ChooseStopTarget_NoSession_NoMatchingPreset_Defers(int? selected)
            => Assert.Equal(StopReloadTarget.Defer, ZoneReloadRules.ChooseStopTarget(false, 887, selected));

        [Fact]
        public void CarryAttempt_FromTheReloadedWorld_KeepsTheSeedInTheNewWorld()
            => Assert.Equal((8, 12345), ZoneReloadRules.CarryAttempt((7, 12345), 7, 8));

        [Fact]
        public void CarryAttempt_FromAnOlderWorld_IsLeftAlone()
            => Assert.Equal((6, 12345), ZoneReloadRules.CarryAttempt((6, 12345), 7, 8));

        [Fact]
        public void CarryAttempt_None_StaysNone()
            => Assert.Null(ZoneReloadRules.CarryAttempt(null, 7, 8));
    }
}
