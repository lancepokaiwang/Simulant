using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：狂浪騰空（滑板標記），兩次共用。</summary>
    internal abstract partial class M10SPreset
    {
        private const uint ConeFire = 0x1EBFCE, BusterFire = 0x1EBF32;
        private const double ConeFireDelay = 2.1;

        /// <summary>這一段裡兩隻首領的普攻。</summary>
        protected void AddLateAutos(SimTimeline timeline)
        {
            double from = M10SSchedule.StartOf(Section), to = M10SSchedule.EndOf(Section);
            foreach (var at in M10SSchedule.LateRedAutos.Where(at => at >= from && at < to))
                timeline.At(T(at), () => AutoAttack(48639), "火紅普攻");
            foreach (var at in M10SSchedule.LateBlueAutos.Where(at => at >= from && at < to))
                timeline.At(T(at), () => AutoAttack(48640, Blue), "深藍普攻");
        }

        /// <summary>
        /// 第 round 次標記。redGroup 與 blueGroup 是這一次由誰處理（依坦克、補師、遠程、近戰排），
        /// resolved 在判定後收到每種顏色打到的人。
        /// </summary>
        protected void AddBoardRound(SimTimeline timeline, InsaneAirData.Pattern pattern, int round, double cast, double hit,
            uint redCast, uint blueCast, Func<int[]> redGroup, Func<int[]> blueGroup, double nextHit, bool otherTrack, Action<bool, int[], Vector2> resolved = null, bool blueStays = false)
        {
            foreach (var red in new[] { true, false })
            {
                var isRed = red;
                var centered = pattern.RedCentered == isRed;
                var mechanic = (isRed ? pattern.Red : pattern.Blue)[round];
                var marker = InsaneAirData.Marker(isRed, round, centered);
                var group = isRed ? redGroup : blueGroup;
                byte index = InsaneAirData.MarkerIndex(marker);
                var state = InsaneAirData.MarkerState(isRed, mechanic);
                var label = isRed ? "火紅" : "深藍";
                // 標記出現的時間〔BossMod〕：第一次在判定前約 9.9 秒，之後約 11.6 秒。
                byte track = InsaneAirData.TrackIndex(isRed, pattern.RedCentered, otherTrack);
                timeline.At(hit - (round == 0 ? 9.9 : 11.6), () =>
                {
                    PlayMapEffect(index, state);
                    PlayMapEffect(track, InsaneAirData.TrackState(round));
                }, label + "滑板標記");
                timeline.At(cast, () => BossCast(isRed ? redCast : blueCast, boss: isRed ? Red : Blue), label + "狂浪騰空讀條");
                // 沿著地上的軌跡滑，到位時面向固定的方向〔FF Logs：四場 64 段〕。
                timeline.At(hit - 1.2 - InsaneAirData.GlideTime, () =>
                {
                    var (path, heading) = InsaneAirData.Glide(isRed, round, pattern.RedCentered, otherTrack);
                    GlideAlong(isRed ? Red : Blue, path, InsaneAirData.GlideTime / path.Length, heading);
                }, label + "滑到標記");
                // 到標記上方時依機制用不同的動作，判定前 1.2 秒；四次打完 0.4 秒後落地〔FF Logs〕。
                timeline.At(hit - 1.2, () => Gesture(isRed ? Red : Blue,
                    (mechanic == BoardMechanic.Spread ? 46575u : mechanic == BoardMechanic.Buster ? 46583u : 46579u) + (isRed ? 0u : 1u)), label + "騰空動作");
                if (round == 3)
                    timeline.At(hit + 0.3, () => PlayMapEffect(track, InsaneAirData.TrackEnd), label + "軌跡消失");
                if (round == 3)
                    timeline.At(hit + 0.4, () => Gesture(isRed ? Red : Blue, isRed ? 46460u : 46461u), label + "落地");
                timeline.At(hit, () =>
                {
                    PlayMapEffect(index, 0x00080004);
                    ResolveBoard(isRed, mechanic, marker, resolved);
                }, label + "狂浪騰空判定");
                for (var i = 0; i < 4; i++)
                {
                    var rank = i;
                    // 前一次判定後先退到標記內側（見下面），再走到這一次的位置。
                    var from = round == 0 ? hit - 8 : hit - 5.8;
                    timeline.At(from, () => MoveRank(group(), rank, Spot(InsaneAirData.Stand(isRed, round, centered, mechanic, rank), mechanic == BoardMechanic.Spread ? 0.15f : 0.3f),
                        (hit - 3.2, hit - 1.3), blueStays && !isRed ? hit + 1.8 : hit + 0.1), $"{label}第 {round + 1} 次站位");
                }
                // 深藍的攻擊不留火；要等消色大圈（判定後約 1.5 秒）炸完，水組先留在原地；提早放開，坦克和近戰會去貼首領而被火組的大圈炸到。
                if (blueStays && !isRed)
                    continue;
                timeline.At(hit + 0.15, () =>
                {
                    foreach (var slot in group().Where(IsAlive))
                        Move(slot, Spot(InsaneAirData.StepBack(isRed, round, centered), 0.4f), (hit + 0.8, hit + 1.5), Math.Min(hit + 2, nextHit), urgent: true);
                }, label + "退回標記內側");
            }
        }

        /// <summary>兩隻跳到軌跡的起點，讀條時轉向軌跡的起始方向。</summary>
        protected void JumpToTrack(InsaneAirData.Pattern pattern, bool otherTrack)
        {
            JumpOntoBoard(Red, 46456, new Vector2(113, 113), InsaneAirData.StartHeading(true, pattern.RedCentered, otherTrack));
            JumpOntoBoard(Blue, 46457, new Vector2(87, 87), InsaneAirData.StartHeading(false, pattern.RedCentered, otherTrack));
        }

        protected void PlayMapEffect(byte index, uint state)
        {
            if (Finished)
                return;
            MarkArenaChanged();
            Scene.PlayMapEffect(index, (ushort)(state >> 16), (ushort)(state & 0xFFFF));
        }

        private void MoveRank(int[] group, int rank, SimPosition spot, (double, double) arrive, double hold)
        {
            if (group[rank] >= 0 && IsAlive(group[rank]))
                Move(group[rank], spot, arrive, hold);
        }

        private void ResolveBoard(bool red, BoardMechanic mechanic, Vector2 marker, Action<bool, int[], Vector2> resolved)
        {
            if (Finished)
                return;
            var near = AliveSlots.OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, marker)).ToArray();
            if (near.Length == 0)
                return;
            var color = red ? "火" : "水";
            if (mechanic == BoardMechanic.Buster)
            {
                var action = Define(red ? 46585u : 46586u, ActionArea.Circle(InsaneAirData.BusterRadius));
                var target = near[0];
                var center = Scene.Party[target].JudgementPosition;
                TankBuster(color + "滑板死刑", action, target, Helper(marker));
                if (red)
                    AddFire("滑板死刑", BusterFire, center, 0, PyrotationLikeDelay, position => Vector2.Distance(position, center) <= InsaneAirData.BusterRadius);
                resolved?.Invoke(red, AliveSlots.Where(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, center) <= InsaneAirData.BusterRadius).ToArray(), marker);
                return;
            }
            var spread = mechanic == BoardMechanic.Spread;
            var baiters = near.Take(spread ? 4 : 1).ToArray();
            var headings = InsaneAirData.Baited(marker, baiters.Select(slot => Scene.Party[slot].JudgementPosition));
            var cone = Define(spread ? (red ? 46577u : 46578u) : red ? 46581u : 46582u, ActionArea.Cone(InsaneAirData.Length, (float)InsaneAirData.ConeDegrees));
            var hits = Cones(cone, marker, headings, InsaneAirData.ConeDegrees);
            var name = color + (spread ? "滑板分散" : "滑板分攤");
            if (spread)
            {
                var wrong = hits.Where(item => item.Value > 1 || !baiters.Contains(item.Key)).Select(item => item.Key).ToArray();
                if (wrong.Length > 0)
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), hits.Keys.ToArray(), "被別人的扇形打到").WithAttribution(wrong), wrong, HitPenalty.DamageDown);
            }
            else if (hits.Count < 4)
            {
                // 〔BossMod〕要 4 人分攤；人數不足時範圍裡的人陣亡是〔推論〕。
                var absent = AliveSlots.Except(hits.Keys).OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, marker)).Take(4 - hits.Count).ToArray();
                Punish(MechanicError.Fixed(name, Array.Empty<int>(), hits.Keys.ToArray(), "分攤人數不足，要 4 人").WithAttribution(absent), hits.Keys.ToArray(), HitPenalty.Death);
            }
            if (red)
                foreach (var value in headings)
                {
                    var heading = value;
                    AddFire(name, ConeFire, marker, heading, ConeFireDelay, position => InsaneAirData.OnConeFire(position, marker, heading));
                }
            resolved?.Invoke(red, hits.Keys.ToArray(), marker);
        }

        private const double PyrotationLikeDelay = 1.9;

        /// <summary>兩位坦克把兩隻合拉到中間，全員打王。</summary>
        protected void GatherBosses(double at, double hold)
        {
            Red.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            Blue.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            SplitTargets();
            // 火紅第四次折回中央時，火往西邊張開；改到東側集合，不要站在火裡。
            var shift = new Vector2(InsaneAirData.GatherShift(NearFire, slot => Scene.Party[slot].Pos), 0);
            // 時間不夠時（合拉後馬上接下一招）提早到位。
            double late = Math.Min(at + 4.5, hold), early = Math.Min(at + 2, late);
            for (var slot = 0; slot < 8; slot++)
                Move(slot, Spot(InsaneAirData.Gather(slot) + shift, slot < 2 ? 0.5f : 1.5f), (early, late), hold);
        }
    }
}
