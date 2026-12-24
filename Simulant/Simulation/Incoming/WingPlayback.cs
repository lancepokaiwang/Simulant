// 繁中服分支新增（2026-12-23）：首領傷害——模擬騎士開翅膀（武裝戍衛）的演出與集合，兩個絕境戰共用。
// 時段由 WingSchedule 算好；這裡負責開始集合、開翅膀、收翅膀，以及判斷隊員有沒有站在範圍內。
// Begin、排程的更新、Covers 都在副本的排程執行緒上執行；Stop 可能在其他執行緒，所以清單由 _gate 保護。
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Game.Data;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Utils;
using ActionRow = Lumina.Excel.Sheets.Action;

namespace Simulant.Simulation.Incoming
{
    internal sealed class WingPlayback
    {
        private const double TickSeconds = 0.1;  // 〔自訂〕同隊員行為的更新間隔
        private const float MovedAway = 0.5f;    // 〔自訂〕開著翅膀時離開原地超過這個距離就算移動，翅膀收起
        private const ushort StatusParam = 0x1444; // 同 PaladinActions
        private const float FallbackRange = 8;   // 查不到技能表時用

        /// <summary>一次翅膀，也是集合的擁有者。</summary>
        private sealed class Run
        {
            internal WingEpisode Episode;
            internal SimActor Paladin;
            internal Func<SimActor> Boss;
            internal bool Opened, Announced, MissReported;
            internal volatile bool Ended;
            internal double Heading;
            internal Vector2 OpenedAt;
        }

        private readonly SimEntityManager _entities;
        private readonly Vector2 _center;
        private readonly Action<string> _log, _warn;
        private readonly object _gate = new object();
        private readonly List<Run> _runs = new List<Run>();
        private float _range;

        internal WingPlayback(SimEntityManager entities, Vector2 center, Action<string> log, Action<string> warn)
        {
            _entities = entities;
            _center = center;
            _log = log;
            _warn = warn;
        }

        private double Now => _entities.Scheduler.ElapsedSeconds;

        /// <summary>有翅膀要延續到下一個階段，而且騎士還活著。</summary>
        internal bool CarriesOver
        {
            get
            {
                lock (_gate)
                    return _runs.Any(run => !run.Ended && run.Episode.Continues && Alive(run.Paladin));
            }
        }

        /// <summary>
        /// 這位隊員的翅膀正開著（集合與只演出的都算）。開著時不攻擊，所以計畫裡由預設直接放的技能演出要略過；
        /// 狀態、減傷、治療另外附加，不受影響。武裝戍衛本身由 <see cref="Open"/> 施放，不經過計畫。
        /// </summary>
        internal bool IsOpen(SimActor actor)
        {
            var now = Now;
            lock (_gate)
                return _runs.Any(run => run.Opened && !run.Ended && run.Paladin == actor && now < run.Episode.Close);
        }

        /// <summary>
        /// 排一個階段的翅膀。要在排減傷計畫之前呼叫：同一刻的節點照排入的順序執行，翅膀要先開，減傷才判斷得到。
        /// 上一個階段延續過來的翅膀不重開，其他還沒收的收起來。
        /// </summary>
        /// <param name="gatherStarted">某一次翅膀第一次開始集合時呼叫。</param>
        internal void Begin(IReadOnlyList<WingEpisode> episodes, SimActor paladin, Func<SimActor> boss, Action<WingEpisode> gatherStarted)
        {
            Run[] previous;
            lock (_gate)
            {
                previous = _runs.ToArray();
                _runs.Clear();
            }

            var first = 0;
            foreach (var run in previous)
            {
                if (first == 0 && !run.Ended && episodes.Count != 0 && run.Paladin == paladin && Alive(paladin)
                    && WingSchedule.Joins(run.Episode, episodes[0]))
                {
                    Join(run, episodes[0], boss);
                    first = 1;
                }
                else
                    End(run);
            }

            foreach (var episode in episodes.Skip(first))
            {
                var run = new Run { Episode = episode, Paladin = paladin, Boss = boss };
                lock (_gate)
                    _runs.Add(run);
                var start = Math.Max(Now, episode.Gathers ? episode.Open - WingGather.LeadSeconds : episode.Open);
                _entities.Scheduler.Schedule(start, () => Loop(run, gatherStarted), "騎士開翅膀");
                // 更新的間隔不會剛好落在開啟的時刻，另外排一次。
                if (episode.Open > start)
                    _entities.Scheduler.Schedule(episode.Open, () => Update(run, gatherStarted), "騎士開翅膀");
            }
        }

        private void Join(Run run, WingEpisode next, Func<SimActor> boss)
        {
            var longer = next.Close - run.Episode.Close;
            run.Boss = boss;
            run.Episode = new WingEpisode { Open = run.Episode.Open, Close = next.Close, Gathers = run.Episode.Gathers };
            lock (_gate)
                _runs.Add(run);
            if (longer > 0 && run.Opened)
                run.Paladin.SetStatus(WingGather.PaladinStatus, (float)(next.Close - Now), StatusParam, run.Paladin);
            if (run.Episode.Gathers && _entities.IsGathering(run))
                Gather(run);
        }

        private void Loop(Run run, Action<WingEpisode> gatherStarted)
        {
            Update(run, gatherStarted);
            if (!run.Ended)
                _entities.Scheduler.ScheduleAfter(TickSeconds, () => Loop(run, gatherStarted), "騎士開翅膀");
        }

        private void Update(Run run, Action<WingEpisode> gatherStarted)
        {
            if (run.Ended)
                return;
            Advance(run, gatherStarted);
            // Stop 可能在更新途中從其他執行緒收掉這次翅膀，之後才加上的狀態與集合在這裡補收。
            if (run.Ended)
                Clean(run);
        }

        private void Advance(Run run, Action<WingEpisode> gatherStarted)
        {
            try
            {
                var now = Now;
                var paladin = run.Paladin;
                if (now >= run.Episode.Close || !paladin.IsActive)
                {
                    End(run);
                    return;
                }

                if (run.Opened)
                {
                    if (!Alive(paladin) || Vector2.Distance(StandingAt(paladin), run.OpenedAt) > MovedAway
                        || run.Episode.Gathers && !_entities.IsGathering(run))
                        End(run);
                    return;
                }

                // 還沒開之前陣亡的，在時段內復活就照開。
                if (!Alive(paladin))
                    return;

                var opening = now >= run.Episode.Open - 1e-6;
                if (opening && paladin.IsMoving)
                    return;

                run.Heading = Facing(run);
                if (run.Episode.Gathers)
                {
                    if (!_entities.IsGathering(run))
                        Gather(run);
                    if (!_entities.IsGathering(run))
                        return;
                    if (!run.Announced)
                    {
                        run.Announced = true;
                        gatherStarted?.Invoke(run.Episode);
                    }
                }

                if (opening)
                    Open(run, now);
            }
            catch (Exception error)
            {
                _warn("【首領傷害】騎士開翅膀失敗：" + error.Message);
                End(run);
            }
        }

        private void Gather(Run run)
        {
            var paladin = run.Paladin;
            // 在隊員行為的鎖內呼叫，只讀位置；面向由上面的更新算好。
            _entities.BeginGather(run, () => (paladin.Pos, run.Heading), paladin, run.Episode.Close, run.Episode.Open);
        }

        private void Open(Run run, double now)
        {
            var paladin = run.Paladin;
            run.Opened = true;
            run.OpenedAt = StandingAt(paladin);
            if (run.Episode.Gathers)
                // 只轉向。FaceNetwork 會連還沒出發的機制走位一起取消，不能用。
                paladin.ActorMove(paladin.Pos3D, (float)run.Heading, 0);
            else
                // 隊伍沒有集合，控制器不知道翅膀開著，另外告訴它，收起時由 Clean 解除。不轉向，機制可能看面向。
                _entities.OpenShownWings(paladin, run);

            paladin.ExecuteActionEffect(WingGather.Action, paladin, (float)run.Heading);
            paladin.SetStatus(WingGather.PaladinStatus, (float)(run.Episode.Close - now), StatusParam, paladin);
            _log("【首領傷害】騎士開武裝戍衛" + (run.Episode.Gathers ? "，隊伍集合到背後。" : "（隊伍在機制站位上，不集合）。"));
        }

        /// <summary>
        /// 判斷騎士有沒有離開原地用的位置，和「停下來才開」（IsMoving）看同一種來源：重播時是紀錄的位置，其他時候是現在的位置。
        /// 不能一律用判定用的位置：示範模式由本機角色當騎士、又開延遲模擬時，它落後現在的位置，剛停下就開的翅膀會被當成離開原地而收起。
        /// </summary>
        private static Vector2 StandingAt(SimActor paladin) => paladin.ReplayDriven ? paladin.JudgementPosition : paladin.Pos;

        /// <summary>
        /// 開翅膀的面向（見 <see cref="WingSchedule.Facing"/>）。位置用判定用的位置：重播時是紀錄的位置，
        /// 畫面上的角色還在追紀錄，會落後約 0.2 秒。
        /// </summary>
        private double Facing(Run run)
        {
            var boss = run.Boss();
            var target = boss != null && Alive(boss) && boss.Entity.IsTargetable ? boss.Pos : (Vector2?)null;
            return WingSchedule.Facing(run.Episode.Gathers, run.Paladin.JudgementPosition, target, _center, run.Paladin.Heading);
        }

        private void End(Run run)
        {
            lock (_gate)
            {
                if (run.Ended)
                    return;
                run.Ended = true;
            }

            Clean(run);
        }

        private void Clean(Run run)
        {
            try
            {
                _entities.EndGather(run);
                _entities.CloseShownWings(run.Paladin, run);
                if (run.Opened && run.Paladin.IsActive)
                    run.Paladin.RemoveStatus(WingGather.PaladinStatus, run.Paladin);
            }
            catch (Exception error)
            {
                _warn("【首領傷害】收起翅膀失敗：" + error.Message);
            }
        }

        internal void Stop()
        {
            Run[] runs;
            lock (_gate)
            {
                runs = _runs.ToArray();
                _runs.Clear();
            }
            foreach (var run in runs)
                End(run);
        }

        /// <summary>
        /// 隊員是否站在騎士的翅膀範圍內。雙方都照判定用的位置（重播時是紀錄的位置）。翅膀開著時用開啟時的面向，
        /// 沒開著時用現在開會面向的方向。不讀角色目前的面向：轉向要等客戶端更新，重播時也還沒轉。
        /// </summary>
        internal bool Covers(SimActor member, SimActor paladin)
        {
            var run = Current();
            var heading = run == null ? paladin.Heading : run.Opened && !run.Ended ? run.Heading : Facing(run);
            return WingGather.Covers(member.JudgementPosition, paladin.JudgementPosition, heading, Range());
        }

        /// <summary>這一次翅膀第一次沒站進範圍時傳回 true，之後傳回 false。</summary>
        internal bool FirstMiss()
        {
            var run = Current();
            if (run == null || run.MissReported)
                return false;
            return run.MissReported = true;
        }

        /// <summary>最近一次已經到開啟時間的翅膀，包含已經收起的。</summary>
        private Run Current()
        {
            var now = Now;
            lock (_gate)
                return _runs.Where(run => run.Episode.Open <= now + 1e-6).OrderBy(run => run.Episode.Open).LastOrDefault()
                    ?? _runs.OrderBy(run => run.Episode.Open).FirstOrDefault();
        }

        private float Range()
        {
            if (_range > 0)
                return _range;
            try
            {
                if (GameDataService.Instance.GetSheet<ActionRow>().TryGetRow(WingGather.Action, out var row) && row.EffectRange > 0)
                    return _range = row.EffectRange;
            }
            catch (Exception error)
            {
                _warn("【首領傷害】讀不到武裝戍衛的範圍，改用 8 米：" + error.Message);
            }
            return _range = FallbackRange;
        }

        private static bool Alive(SimActor actor) => actor != null && actor.IsActive && actor.Entity.Hp != 0;
    }
}
