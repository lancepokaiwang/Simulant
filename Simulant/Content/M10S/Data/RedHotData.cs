using System;
using System.Numerics;

namespace Simulant.Content.M10S.Data
{
    /// <summary>
    /// 繁中服分支：空中旋火、火浪回切、旋繞巨火的站位。座標以「火紅跳到北邊」為準，用 FlameFloaterData.Rotate 轉到實際的方向。
    /// 打法照〔攻略〕MMW：MT 往左拉，全員散開放火圈，擠在火區旁的角落，讓唯一沒有火的 30 度通道朝向對角，再沿通道分攤三次。
    /// 貼著火帶的北排由西向東是 D1、D2、ST、H2、D4，貼著場邊的西欄往下是 MT、H1、D3；座標由攻略影片的俯視圖換算，誤差約 1 公尺。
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
            new Vector2(81, 100), new Vector2(96, 91.5f), new Vector2(81, 107), new Vector2(103, 91.5f),
            new Vector2(81.2f, 91.5f), new Vector2(89, 91.5f), new Vector2(81, 114), new Vector2(110, 91.5f)
        };

        /// <summary>放完火圈先走到這裡，不穿過別人的火圈。</summary>
        internal static readonly Vector2[] Exit =
        {
            new Vector2(87, 101), new Vector2(95, 97.7f), new Vector2(87, 105.5f), new Vector2(102, 98),
            new Vector2(85.4f, 96), new Vector2(89, 97.5f), new Vector2(86.5f, 111), new Vector2(109, 98)
        };

        internal static readonly Vector2 BossGoal = new Vector2(91, 101.5f);
        /// <summary>
        /// MT 要站哪裡才會把火紅從 boss 拉到 goal。火紅起讀空中旋火時就停下，每場停的位置不同，固定站一點會差到 2 公尺；
        /// 火紅又會邊追邊轉彎，只看起點與終點仍會差 1.2 公尺，所以先推算牠追過去的路線，再把差的距離補回來。
        /// </summary>
        internal static Vector2 PullSpot(Vector2 boss, Vector2 tank, Vector2 goal)
        {
            var spot = goal + (Vector2.Distance(boss, goal) < 0.5f ? new Vector2(0, 1) : Vector2.Normalize(goal - boss)) * BossStop;
            for (var i = 0; i < 8; i++)
                spot += goal - Pursue(boss, tank, spot);
            return spot;
        }

        /// <summary>坦克從 tank 直線走到 spot 時，火紅最後停在哪裡：一路朝坦克當下的位置追，離 BossStop 就停。</summary>
        internal static Vector2 Pursue(Vector2 boss, Vector2 tank, Vector2 spot)
        {
            const float step = 0.05f, tankSpeed = 6, bossSpeed = 9;
            for (var time = 0f; time < 6; time += step)
            {
                var left = Vector2.Distance(tank, spot);
                tank = left <= tankSpeed * step ? spot : tank + (spot - tank) / left * tankSpeed * step;
                var gap = Vector2.Distance(boss, tank);
                if (gap > BossStop)
                    boss += (tank - boss) / gap * Math.Min(bossSpeed * step, gap - BossStop);
            }
            return boss;
        }

        /// <summary>擠在一起的位置：北排與西欄的夾角，在火紅的另一側，通道因此朝場地遠端的對角〔攻略〕MMW。</summary>
        internal static readonly Vector2 Pocket = new Vector2(86.9f, 98.1f);

        /// <summary>三次分攤與最後離開火圈的位置，離火紅多遠。每次往前走超過一個火圈的半徑。</summary>
        internal static readonly float[] ChannelSteps = { 4, 10.2f, 16.4f, 22.6f };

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
