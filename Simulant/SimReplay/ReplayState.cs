using System.Collections.Generic;
using System.Linq;

namespace Simulant.SimReplay
{
    /// <summary>紀錄裡某一時刻的場面（繁中服分支新增）：從段落中途開始重播時，用來還原位置、血量與狀態。</summary>
    internal sealed class ReplaySnapshot
    {
        internal double T;
        /// <summary>每個位子的位置、血量與存活（Flag）；那一格沒有軌跡時為 null。</summary>
        internal TrackPoint?[] Party = new TrackPoint?[0];
        /// <summary>這時在場上的敵人（參照、位置與血量）。</summary>
        internal readonly List<KeyValuePair<string, TrackPoint>> Enemies = new List<KeyValuePair<string, TrackPoint>>();
        internal readonly List<ActiveStatus> Statuses = new List<ActiveStatus>();
    }

    internal sealed class ActiveStatus
    {
        internal StatusEvent Event;
        /// <summary>剩餘秒數；常駐的狀態為 0。</summary>
        internal double Remaining;
    }

    internal static class ReplayState
    {
        /// <summary>敵人最後一筆取樣比這個時間還早，就當作已經不在場上（取樣每 0.1 秒一次）。</summary>
        internal const double EnemyPresence = 1.0;

        // 練習者事件從跳轉時間（含）開始播放。先合併更新與移除，再排除由事件播放的新增狀態，
        // 才不會在同一時刻重新施放時，把前一筆已被取代的狀態還原回來。
        internal static ReplaySnapshot ForSeek(SimReplayRecord record, double t)
        {
            var snapshot = At(record, t);
            snapshot.Statuses.RemoveAll(s => s.Event.FromPlayerActions && s.Event.T == t);
            return snapshot;
        }

        internal static ReplaySnapshot At(SimReplayRecord record, double t)
        {
            var snapshot = new ReplaySnapshot { T = t };
            if (record == null)
                return snapshot;

            var track = new ReplayTrack(record.Party, new EnemyFrame[0]);
            snapshot.Party = new TrackPoint?[track.PartySize];
            for (var slot = 0; slot < track.PartySize; slot++)
                if (track.TryParty(slot, t, out var point))
                    snapshot.Party[slot] = point;

            foreach (var group in record.EnemyFrames.Where(frame => frame?.Reference != null).GroupBy(frame => frame.Reference))
            {
                var frames = group.OrderBy(frame => frame.T).ToArray();
                if (frames[0].T > t)
                    continue;

                var last = frames[frames.Length - 1];
                if (last.T < t - EnemyPresence)
                    continue;

                var current = frames.Last(frame => frame.T <= t);
                var sample = current.Sample;
                snapshot.Enemies.Add(new KeyValuePair<string, TrackPoint>(group.Key, new TrackPoint
                {
                    Position = new System.Numerics.Vector3(sample.X, sample.Y, sample.Z),
                    Heading = sample.Heading,
                    Hp = sample.Hp,
                    MaxHp = sample.MaxHp,
                    Flag = sample.Flag
                }));
            }

            var active = new Dictionary<(ushort, string, string), StatusEvent>();
            foreach (var status in record.Statuses.Where(status => status != null && status.T <= t).OrderBy(status => status.T))
            {
                var key = (status.StatusId, status.Target, status.Source);
                if (status.Adding)
                    active[key] = status;
                else
                    active.Remove(key);
            }

            foreach (var status in active.Values.OrderBy(status => status.T))
            {
                var expiresAt = ExpiresAt(status);
                if (expiresAt.HasValue && expiresAt.Value <= t)
                    continue;

                snapshot.Statuses.Add(new ActiveStatus { Event = status, Remaining = expiresAt.HasValue ? expiresAt.Value - t : 0 });
            }

            return snapshot;
        }

        /// <summary>
        /// 狀態的到期時間；常駐為 null。副本施加的狀態可能有明確的到期時間（和紀錄同一個時鐘）；
        /// 練習者技能那一邊用自己的時鐘，所以一律用加上的時間加持續秒數。
        /// </summary>
        private static double? ExpiresAt(StatusEvent status)
        {
            if (!status.FromPlayerActions && status.Detail?.ExpiresAt is double explicitExpiry)
                // 沒有期限的狀態存成無限大：當成常駐，否則剩餘時間算出無限大，還原時會失敗而少掉這個狀態。
                return double.IsInfinity(explicitExpiry) || double.IsNaN(explicitExpiry) || explicitExpiry >= float.MaxValue ? (double?)null : explicitExpiry;
            return status.Seconds > 0 ? status.T + status.Seconds : (double?)null;
        }
    }
}
