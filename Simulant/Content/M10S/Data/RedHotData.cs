using System;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：空中旋火、火浪回切、旋繞巨火的站位。座標以「火紅跳到北邊」為準，用 FlameFloaterData.Rotate 轉到實際的方向。
    /// 打法照〔攻略〕MMW：MT 往左拉，全員散開放火圈，擠在火區旁的角落，讓唯一沒有火的 30 度通道朝向對角，再沿通道分攤三次。
    /// 北排由西向東是 D1、D2、ST、H2、D4，D1 往下是 MT、H1、D3〔攻略〕MMW；確切座標參考一場〔FF Logs〕的散開方式排的〔自訂〕。
    /// </summary>
    internal static class RedHotData
    {
        // 〔BossMod〕空中旋火半徑 5、旋繞巨火半徑 6、火浪回切 330 度。
        internal const float InfernoRadius = 5, PyrotationRadius = 6, CutbackDegrees = 330;
        /// <summary>首領會停在離坦克這麼遠的地方：首領半徑 4 加引擎的 2.5。</summary>
        internal const float BossStop = 6.5f;

        /// <summary>散開放火圈的位置，索引是隊伍位置。</summary>
        internal static readonly Vector2[] Inferno =
        {
            new Vector2(81, 104.3f), new Vector2(97.5f, 95), new Vector2(81.5f, 110.6f), new Vector2(103.5f, 94),
            new Vector2(85.5f, 98.3f), new Vector2(91.5f, 96.5f), new Vector2(88, 112.8f), new Vector2(109.5f, 93)
        };

        /// <summary>放完火圈先走到這裡，不穿過別人的火圈。</summary>
        internal static readonly Vector2[] Exit =
        {
            new Vector2(87.2f, 104.4f), new Vector2(97.5f, 102), new Vector2(89.4f, 105.2f), new Vector2(103, 101.5f),
            new Vector2(88.4f, 103.5f), new Vector2(92.5f, 102.5f), new Vector2(94, 109.5f), new Vector2(108.5f, 101.5f)
        };

        /// <summary>MT 站到這裡，把火紅拉到 BossGoal。</summary>
        internal static readonly Vector2 PullSpot = new Vector2(98, 110.1f);
        internal static readonly Vector2 BossGoal = new Vector2(93, 106);
        /// <summary>擠在一起的位置：在火紅的另一側，通道朝場地遠端的對角方向。
        /// 通道只往下偏約 12 度而不是正對角落：首領或最遠的人偏一點時，第三次分攤後仍有地方可以離開火圈〔自訂〕。</summary>
        internal static readonly Vector2 Pocket = new Vector2(87.9f, 104.9f);

        /// <summary>三次分攤與最後離開火圈的位置，離火紅多遠。每次往前走超過一個火圈的半徑。</summary>
        internal static readonly float[] ChannelSteps = { 5, 11.4f, 17.8f, 24.2f };

        internal static Vector2 Rotate(Vector2 northPosition, int side) => FlameFloaterData.Rotate(northPosition, side);

        /// <summary>沿著沒有火的通道，離起點 distance 的位置。會停在場地裡。</summary>
        internal static Vector2 Channel(Vector2 boss, Vector2 farthest, float distance)
        {
            var direction = Vector2.Normalize(boss - farthest);
            var position = boss + direction * distance;
            while (distance > 1 && (Math.Abs(position.X - 100) > 19 || Math.Abs(position.Y - 100) > 19))
                position = boss + direction * --distance;
            return position;
        }

        /// <summary>
        /// 第 step 次分攤的位置：預定點沒有火就用預定點，否則在 30 度通道裡找離預定點最近、沒有火的地方；都沒有時用預定點。
        /// </summary>
        internal static Vector2 StackSpot(Vector2 boss, Vector2 farthest, int step, Func<Vector2, bool> blocked)
        {
            var planned = Channel(boss, farthest, ChannelSteps[step]);
            if (!blocked(planned))
                return planned;
            var forward = Vector2.Normalize(boss - farthest);
            var side = new Vector2(forward.Y, -forward.X);
            var best = planned;
            var nearest = float.MaxValue;
            for (var distance = 4f; distance < 40; distance += 0.4f)
                for (var turn = -13; turn <= 13; turn++)
                {
                    var angle = turn * Math.PI / 180;
                    var spot = boss + (forward * (float)Math.Cos(angle) + side * (float)Math.Sin(angle)) * distance;
                    var gap = Vector2.Distance(spot, planned);
                    if (gap >= nearest || Math.Abs(spot.X - 100) > 19 || Math.Abs(spot.Y - 100) > 19 || blocked(spot))
                        continue;
                    nearest = gap;
                    best = spot;
                }
            return best;
        }

        /// <summary>火浪回切留下的火：以火紅為中心，朝最遠的人張開 330 度，只剩背後 30 度沒有火。</summary>
        internal static bool OnCutbackFire(Vector2 position, Vector2 boss, Vector2 farthest)
        {
            var offset = position - boss;
            if (offset.LengthSquared() < 0.01f)
                return false;
            var cosine = Vector2.Dot(Vector2.Normalize(offset), Vector2.Normalize(farthest - boss));
            return cosine > Math.Cos(CutbackDegrees / 2 * Math.PI / 180);
        }
    }
}
