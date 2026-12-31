using Simulant.Content.U5a.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>絕 亞歷山大殲滅戰 P3→P4 原生演出的時間（〔記錄檔〕兩次實戰、〔遊戲資料〕動作長度、〔實戰影片〕鏡頭切換）。</summary>
    public class TeaTransitionDataTests
    {
        [Fact]
        public void Scene_steps_follow_the_recorded_order()
        {
            var order = new[]
            {
                TeaP4Data.ArenaEffect3At, TeaTransitionData.PrimeAppearsAt, TeaTransitionData.SceneEnterAt, TeaTransitionData.SceneStartAt,
                TeaP4Data.LineBruteJusticeAt, TeaP4Data.LineCruiseChaserAt, TeaP4Data.ArenaEffect4At, TeaP4Data.LineMergedAt,
                TeaTransitionData.ActorsGoneAt, TeaTransitionData.SceneLeaveAt, TeaP4Data.KnockdownEndsAt, TeaP4Data.TargetableAt,
            };
            for (var i = 1; i < order.Length; i++)
                Assert.True(order[i - 1] < order[i], $"第 {i} 步 {order[i]} 早於前一步 {order[i - 1]}。");
            Assert.True(TeaTransitionData.ActorsStandByAt + 2 < TeaTransitionData.PrimeAppearsAt);
        }

        [Fact]
        public void Camera_returns_when_the_video_does()
        {
            // 〔實戰影片〕介面消失後 1.100 秒切入低角度、39.700 秒回到玩家視角、40.167 秒介面恢復（30 fps，容許兩格）。
            // 切鏡頭的下限放寬到 0.1 秒：動作提早 SceneSendLead 送出、約 0.2 秒後才切鏡頭，常數只決定排定的時刻，實際間隔以遊戲內錄影為準。
            const double tolerance = 2 / 30.0;
            var enter = TeaTransitionData.SceneEnterAt;
            Assert.InRange(TeaTransitionData.SceneStartAt - enter, 1.100 - 0.1, 1.100 + tolerance);
            var returns = TeaTransitionData.SceneStartAt + TeaTransitionData.SceneSeconds;
            Assert.InRange(returns - enter, 39.700 - tolerance, 39.700 + tolerance);
            Assert.InRange(TeaTransitionData.SceneLeaveAt - enter, 40.167 - tolerance, 40.167 + tolerance);
            Assert.True(returns < TeaTransitionData.SceneLeaveAt, "動作要在介面恢復前播完。");
        }

        [Fact]
        public void Models_fade_in_below_the_arena_before_they_are_needed()
        {
            // 〔遊戲內實測〕解除隱藏後約 3～4 個影格（60 格）淡入；留 0.3 秒以上。首領在介面隱藏之後才開始處理。
            const double fadeIn = 0.3;
            Assert.True(TeaTransitionData.PrimeUnveilAt + fadeIn < TeaTransitionData.PrimeAppearsAt);
            Assert.True(TeaTransitionData.SceneEnterAt < TeaTransitionData.BossUnveilAt);
            Assert.True(TeaTransitionData.BossUnveilAt + fadeIn < TeaTransitionData.SceneStartAt - TeaTransitionData.SceneSendLead);
            // 首領的動作送出後約 0.2 秒切鏡頭，在那之前要放到場中。
            Assert.InRange(TeaTransitionData.BossRaiseDelay, 0.05, 0.15);
        }

        [Fact]
        public void Boss_appears_when_the_scene_ends()
            => Assert.Equal(TeaP4Data.BossAppearsAt, TeaTransitionData.SceneLeaveAt, 3);

        [Fact]
        public void Merge_actors_leave_only_after_their_last_visible_frame()
            // 〔遊戲資料〕完成體 m0598 show/mon_sp002 最後可見到第 1028 格，其他更早。
            => Assert.True(TeaTransitionData.ActorsGoneAt > TeaTransitionData.SceneStartAt + 1028 / 30.0);
    }
}
