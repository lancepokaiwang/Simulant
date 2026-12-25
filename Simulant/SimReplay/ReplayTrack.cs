using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.SimReplay
{
    /// <summary>軌跡上某一時刻的狀態（繁中服分支新增）。位置用 ACT 座標（X 東、Y 南、Z 高度）。</summary>
    internal struct TrackPoint
    {
        internal Vector3 Position;
        internal float Heading;
        internal uint Hp, MaxHp;
        /// <summary>隊員是存活；敵人是可選中。</summary>
        internal bool Flag;
    }

    /// <summary>
    /// 紀錄的軌跡（繁中服分支新增）：隊員依位子、敵人依參照，查某一時刻的位置。
    /// 相鄰兩筆之間位置線性插值、面向走最短的角度；時間在紀錄之前或之後取端點；存活與血量取前一筆。
    /// 隊員暫時不在場的取樣（最大血量 0）不算在軌跡裡。
    /// </summary>
    internal sealed class ReplayTrack
    {
        private readonly List<Sample>[] _party;
        private readonly Dictionary<string, List<Sample>> _enemies = new Dictionary<string, List<Sample>>();

        internal ReplayTrack(IReadOnlyList<PartyFrame> party, IReadOnlyList<EnemyFrame> enemies)
        {
            var frames = (party ?? new PartyFrame[0]).Where(frame => frame?.Members != null).OrderBy(frame => frame.T).ToArray();
            var slots = frames.Length == 0 ? 0 : frames.Max(frame => frame.Members.Length);
            _party = new List<Sample>[slots];
            for (var slot = 0; slot < slots; slot++)
                _party[slot] = new List<Sample>();

            foreach (var frame in frames)
                for (var slot = 0; slot < frame.Members.Length; slot++)
                    if (frame.Members[slot].MaxHp != 0)
                        _party[slot].Add(new Sample(frame.T, frame.Members[slot]));

            foreach (var frame in (enemies ?? new EnemyFrame[0]).Where(frame => frame?.Reference != null).OrderBy(frame => frame.T))
            {
                if (!_enemies.TryGetValue(frame.Reference, out var list))
                    _enemies[frame.Reference] = list = new List<Sample>();
                list.Add(new Sample(frame.T, frame.Sample));
            }
        }

        internal int PartySize => _party.Length;

        /// <summary>一般模式的紀錄：練習者本人當時用延後判定延遲的位置判定，其他人用當下的位置。</summary>
        internal static double JudgementTime(double now, int slot, int self, bool demo, double latency)
            => slot == self && !demo ? now - latency : now;

        internal bool TryParty(int slot, double t, out TrackPoint point)
        {
            point = default(TrackPoint);
            return slot >= 0 && slot < _party.Length && TryAt(_party[slot], t, out point);
        }

        internal bool TryEnemy(string reference, double t, out TrackPoint point)
        {
            point = default(TrackPoint);
            return reference != null && _enemies.TryGetValue(reference, out var list) && TryAt(list, t, out point);
        }

        /// <summary>某個敵人在紀錄裡最後一筆的時間；沒有這個敵人時為 null。</summary>
        internal double? EnemyLastSeen(string reference)
            => reference != null && _enemies.TryGetValue(reference, out var list) && list.Count > 0 ? list[list.Count - 1].T : (double?)null;

        private static bool TryAt(List<Sample> samples, double t, out TrackPoint point)
        {
            point = default(TrackPoint);
            if (samples.Count == 0)
                return false;

            if (t <= samples[0].T)
            {
                point = samples[0].Point;
                return true;
            }

            var last = samples[samples.Count - 1];
            if (t >= last.T)
            {
                point = last.Point;
                return true;
            }

            // 找最後一筆時間 <= t 的取樣。
            int low = 0, high = samples.Count - 1;
            while (low < high)
            {
                var mid = (low + high + 1) / 2;
                if (samples[mid].T <= t)
                    low = mid;
                else
                    high = mid - 1;
            }

            var before = samples[low];
            var after = samples[low + 1];
            var span = after.T - before.T;
            var f = span <= 0 ? 0 : (float)((t - before.T) / span);
            point = before.Point;
            point.Position = Vector3.Lerp(before.Point.Position, after.Point.Position, f);
            point.Heading = LerpAngle(before.Point.Heading, after.Point.Heading, f);
            return true;
        }

        internal static float LerpAngle(float from, float to, float f)
        {
            var delta = Normalize(to - from);
            return Normalize(from + delta * f);
        }

        private static float Normalize(double angle)
        {
            while (angle > Math.PI)
                angle -= 2 * Math.PI;
            while (angle <= -Math.PI)
                angle += 2 * Math.PI;
            return (float)angle;
        }

        private struct Sample
        {
            internal Sample(double t, ActorSample sample)
            {
                T = t;
                Point = new TrackPoint
                {
                    Position = new Vector3(sample.X, sample.Y, sample.Z),
                    Heading = sample.Heading,
                    Hp = sample.Hp,
                    MaxHp = sample.MaxHp,
                    Flag = sample.Flag
                };
            }

            internal readonly double T;
            internal readonly TrackPoint Point;
        }
    }

    internal enum MotionKind
    {
        Stay,
        Walk,
        Teleport
    }

    internal struct MotionPlan
    {
        internal MotionKind Kind;
        /// <summary>走路時的速度參數（米／秒 × 10，1～255）。</summary>
        internal byte SpeedParam;
    }

    /// <summary>決定替身與隊員怎麼移到紀錄的下一個位置（繁中服分支新增）：太近不動、太遠或太快直接瞬移、其餘用對應的速度走過去。</summary>
    internal static class ReplayMotion
    {
        /// <summary>水平距離超過這個值就瞬移（例如擊退、傳送，或從段落中途開始）。</summary>
        internal const float TeleportDistance = 6;
        internal const float TeleportSpeed = 40;
        internal const float StayDistance = 0.02f;
        /// <summary>快於一倍速時，首領和紀錄差超過這個距離（米）、持續這麼久（模擬秒數）就拉回紀錄的位置。〔自訂〕</summary>
        internal const float CatchUpDistance = 1;
        internal const double CatchUpAfter = 0.3;

        /// <summary>
        /// 移動包的速度參數換成目前播放速度下的值。客戶端照真實時間走，不換算的話 2 倍速時首領只走一半的路，從錯的位置判定。
        /// 0 是原地轉向，維持 0。
        /// </summary>
        internal static byte ScaleSpeed(byte speed, double rate)
            => speed == 0 || rate == 1 ? speed : (byte)Math.Max(1, Math.Min(255, Math.Round(speed * rate)));

        /// <summary>首領是不是落後紀錄太多，要直接拉過去。只在快於一倍速時用；一倍速以下照原本的移動。</summary>
        internal static bool NeedsCatchUp(double rate, float distance, double seconds)
            => rate > 1 && distance > CatchUpDistance && seconds >= CatchUpAfter;

        /// <summary>首領在紀錄裡站定時，重播的位置差超過這個距離（米）就走到紀錄的位置。〔自訂〕</summary>
        internal const float SettleDistance = 0.05f;

        /// <summary>
        /// 播放速度不是一倍時，要不要把站定的首領走到紀錄的位置。客戶端追位置的時間差會讓首領停在稍微不同的地方，
        /// 差半米就足以改變月環與扇形的命中名單。before、after 是紀錄裡前後一小段時間的位置，都沒有動才算站定；差太多的交給 NeedsCatchUp。
        /// </summary>
        internal static bool NeedsSettle(double rate, float distance, Vector3 before, Vector3 now, Vector3 after)
            => rate != 1 && distance > SettleDistance && distance <= CatchUpDistance &&
                Flat(before, now) < StayDistance && Flat(now, after) < StayDistance;

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Y - b.Y).Length();

        /// <param name="from">目前位置（ACT 座標）。</param>
        /// <param name="to">要到的位置。</param>
        /// <param name="seconds">預計花多久到。</param>
        internal static MotionPlan Plan(Vector3 from, Vector3 to, double seconds, double rate = 1)
        {
            var distance = new Vector2(to.X - from.X, to.Y - from.Y).Length();
            if (distance < StayDistance)
                return new MotionPlan { Kind = MotionKind.Stay };

            var speed = seconds > 0 ? distance / seconds : double.PositiveInfinity;
            if (distance > TeleportDistance || speed > TeleportSpeed)
                return new MotionPlan { Kind = MotionKind.Teleport };

            var param = (int)Math.Round(speed * rate * 10);
            return new MotionPlan { Kind = MotionKind.Walk, SpeedParam = (byte)Math.Max(1, Math.Min(255, param)) };
        }
    }
}
