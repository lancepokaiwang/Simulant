using Simulant.Content.M10S.Data;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using Simulant.Content.HeavyweightShared;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>
    /// 繁中服分支：雙首領的共用部分。火紅是 Boss（開怪與仇恨的主體），深藍另外記；兩隻各有自己的仇恨、讀條與可否選中。
    /// </summary>
    internal abstract partial class M10SPreset
    {
        protected SimActor Red => Boss;
        protected SimActor Blue => Scene.Blue;
        private static readonly uint[] BlueRows = { 7, 9, 11, 12, 14, 16, 20, 22, 25, 27, 28, 32 };

        private M10SBranches _branches;
        /// <summary>這一輪的隨機結果，整個流程共用一份。</summary>
        protected M10SBranches Rolled => Top._branches;

        // 乘浪的方向與哪一道。第 3 次（場地分割）是東西向，那時的「北」「南」對應 -15、15〔FF Logs〕。
        protected static ComboBoxOption<int> WaveOption(string property, bool sideways)
            => sideways ? Branch(property, "乘浪的方向", "往東推（從西邊來）", "往西推（從東邊來）") : Branch(property, "乘浪的方向", "往南推（從北邊來）", "往北推（從南邊來）");
        protected static ComboBoxOption<int> LaneOption(string property, int index)
            => Branch(property, "乘浪經過哪一道", M10SBranches.ObservedLanes[index].Select(lane => lane == 0 ? "中間" : index == 2 ? lane < 0 ? "北側" : "南側" : lane < 0 ? "西側" : "東側").ToArray());

        protected void FixWave(int index, int direction, int lane)
        {
            if (direction > 0)
                Rolled.Waves[index] = index < 2 ? direction == 1 ? WaveDirection.South : WaveDirection.North : direction == 1 ? WaveDirection.East : WaveDirection.West;
            if (lane > 0)
                Rolled.Lanes[index] = M10SBranches.ObservedLanes[index][lane - 1];
        }

        protected override void PrepareExercise()
        {
            if (!Embedded)
            {
                _roundArena = false;
                _left.Clear();
                _branches = M10SBranches.Roll(Random);
            }
        }

        protected sealed override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(3 + Scene.Aethers.Length, ready);
            Scene.SpawnBlue(actor =>
            {
                actor.Conceal();
                actorReady();
            });
            Scene.SpawnSwell(actor =>
            {
                actor.Conceal();
                actorReady();
            });
            Scene.SpawnGrave(actor =>
            {
                actor.Conceal();
                actorReady();
            });
            for (var i = 0; i < Scene.Aethers.Length; i++)
                Scene.SpawnAether(i, actor =>
                {
                    actor.Conceal();
                    actorReady();
                });
        }

        /// <summary>段落開始時兩隻首領的狀態。從中途開始與單獨練習都用這個補上。</summary>
        protected internal virtual void EnterSection(M10SSection section)
        {
            SetOpeningEnmity();
            var at = M10SSchedule.StartOf(section);
            bool red = M10SSchedule.TargetableAt(true, at), blue = M10SSchedule.TargetableAt(false, at);
            SetBlueEnmity(section);
            if (red && blue)
            {
                Appear(Red, new Vector2(94, 100), Math.PI);
                Appear(Blue, new Vector2(106, 100), Math.PI);
                SplitTargets();
            }
            else if (blue)
            {
                Leave(Red);
                Appear(Blue, Scene.Center, Math.PI);
                Scene.SetCombatTarget(Blue);
            }
            else if (red)
                Leave(Blue);
        }

        /// <summary>深藍單獨時由 MT 接（火紅離場後 MT 沒事），兩隻都在場時由 ST 接〔攻略〕。</summary>
        private void SetBlueEnmity(M10SSection section)
        {
            if (section < M10SSection.Spectacular)
                Blue.SetPartyEnmity(false, 100, 85, 20, 20, 25, 25, 25, 25);
            else
                Blue.SetPartyEnmity(false, 85, 100, 20, 20, 25, 25, 25, 25);
        }

        /// <summary>回到預設的分工：MT 接火紅、ST 接深藍，並清掉火蛇與水蛇。</summary>
        protected void ResetTeams()
        {
            Red.SetPartyEnmity(false, 100, 85, 20, 20, 25, 25, 25, 25);
            HandBlueToOffTank();
            foreach (var actor in AliveParty)
                foreach (var status in new[] { FireSnake, WaterSnake, XtremeFireSnake, XtremeWaterSnake })
                    actor.RemoveStatus(status);
            SplitTargets();
        }

        protected void HandBlueToOffTank() => Blue.SetPartyEnmity(false, 85, 100, 20, 20, 25, 25, 25, 25);

        /// <summary>首領上場：出現在指定位置，可以選中，並跟著第一仇恨。</summary>
        protected void Appear(SimActor boss, Vector2 position, double heading, bool targetable = true, EnmityFollowMode follow = EnmityFollowMode.MoveAndFace)
        {
            // 依輸出扣血時可能已經被擊倒，不要再出現。
            if (Finished || boss.Entity.Hp == 0)
                return;
            PlaceBoss(position, heading, boss);
            if (Top._left.Remove(boss))
                Reveal(boss, ShowTimeline);
            else
                boss.EnableDraw();
            boss.SetTargetable(targetable);
            boss.SetEnemyListVisibility(targetable);
            boss.FollowTopEnmity = targetable ? follow : EnmityFollowMode.Disabled;
        }

        // 兩隻首領的模型 m0982 唯一對應的出現動畫 show/mon_sp001〔遊戲資料〕。破勢乘浪 46541 用 hide/mon_sp003 離場。
        private const uint ShowTimeline = 0x11D1;
        // 離場過的首領，再出現時要播出現動畫。
        private readonly HashSet<SimActor> _left = new HashSet<SimActor>();

        /// <summary>首領離場：馬上不能選中，預設 1 秒後看不見，讓離場的動作播完〔自訂〕。</summary>
        protected void Leave(SimActor boss, double hideAfter = 1)
        {
            StopGlide(boss);
            Top._left.Add(boss);
            boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            boss.StopMoving();
            boss.SetTargetable(false);
            boss.SetEnemyListVisibility(false);
            Scheduler.ScheduleAfter(hideAfter, () =>
            {
                if (boss.IsActive && Top._left.Contains(boss))
                    boss.Conceal();
            }, "首領離場後隱藏");
        }

        /// <summary>兩隻都在場時的分工：MT 組打火紅、ST 組打深藍〔攻略〕MMW。</summary>
        protected void SplitTargets()
        {
            Scene.SetCombatTarget(Red);
            foreach (var slot in Enumerable.Range(0, Scene.Party.Count).Where(IsSimulated))
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], slot % 2 == 0 ? Red : Blue);
        }

        /// <summary>兩隻同時讀鬥志昂揚，判定後清掉場上的火。</summary>
        protected void AddDiversDare(SimTimeline timeline, int index, bool red, bool blue)
        {
            timeline.At(T(M10SSchedule.DiversDare[index]), () =>
            {
                if (red)
                    BossCast(46520);
                if (blue)
                    BossCast(46521, boss: Blue);
            }, "鬥志昂揚讀條");
            timeline.At(T(M10SSchedule.DiversDare[index]) + 5.3, ClearFires, "鬥志昂揚清掉火");
        }

        /// <summary>兄弟同心：兩隻對彼此施放，血量變成一樣〔FF Logs〕（四場 24 次都相符）。</summary>
        protected void BrotherlyLove()
        {
            if (Finished)
                return;
            // 出手時互相面對〔FF Logs：四場 24 次〕。
            Vector2 red = Red.Pos, blue = Blue.Pos;
            if (Vector2.Distance(red, blue) > 0.1f)
            {
                Red.FaceNetwork((float)HeadingOf(red, blue));
                Blue.FaceNetwork((float)HeadingOf(blue, red));
            }
            Red.Execute(Plain(46458), Blue);
            Blue.Execute(Plain(46459), Red);
            // 施放時兩隻的血量都變成平均值〔FF Logs：四場 24 次全部吻合〕。
            AverageBosses();
        }

        // ── 驚濤駭浪與破勢乘浪 ──
        private const ushort BallStatus = 2056; // 深藍身上的水球：0x3ED 分攤、0x3EE 分散〔BossMod〕
        private const uint SwellTether = 372;
        // 大浪就是大浪實體身上的附帶特效〔遊戲資料〕。實體永遠在場中央，只有面向不同；讀條結束時播 0x2487（show/mon_sp014）漲起〔BossMod〕。
        // 打下是 hide/mon_sp006：第 200 格（6.67 秒）浪頭蓋下來，和 7 秒讀條剛好對上〔遊戲資料〕〔實戰影片：三次相同〕。
        private const uint SwellRise = 0x2487, SwellCrash = 4578;
        // 深藍踩著浪面斜滑下來，最後激起水花衝過全場：hide/mon_sp004，第 201 格（6.7 秒）衝出，播完自己收模型〔遊戲資料〕〔實戰影片〕。
        private const uint BlueSurf = 4576;
        // 浪尖轉體時場邊掛著水球的水柱 sgvf_x6ra_b4032：0x02 北、0x04 南〔BossMod〕〔遊戲資料〕。驚濤駭浪的整面大浪和它無關。
        protected const uint WallHide = 0x10000004, WallStack = 0x00800040, WallSpread = 0x08000400;

        /// <summary>
        /// 整套乘浪：連線標出方向、離場、全場擊退、分散或分攤。index 是第幾次（0～2），splash 是 M10SBranches.Spread 的索引。
        /// stand 是擊退前的站位；braced 的人開防擊退、站定不動，其他人擊退後走到 settle（沒給就是被推到的位置）。
        /// </summary>
        protected void AddWave(SimTimeline timeline, int index, int splash, Func<int, Vector2> stand = null, Func<int[]> waterOnly = null,
            Func<int, bool> braced = null, Func<int, Vector2> settle = null)
        {
            double tell = T(M10SSchedule.SickSwell[index]), takeOff = T(M10SSchedule.TakeOff[index]), cast = T(M10SSchedule.WaveCast[index]),
                hit = T(M10SSchedule.WaveHit[index]), after = T(M10SSchedule.SplashOrSlab[splash]);
            var wave = Rolled.Waves[index];
            var lane = Rolled.Lanes[index];
            var spread = Rolled.Spread[splash];
            Vector2 push = WaveData.Push(wave), laneStart = WaveData.LaneCenter(wave, lane) - push * 19;
            var heading = Math.Atan2(push.X, push.Y);
            SimActor surge = null, ride = null;
            var left = WaveData.BlueReturn;
            ActionDef surgeAction = Define(46540, ActionArea.Rectangle(50, 50)), rideAction = Define(46542, ActionArea.Rectangle(50, 15));
            // 擊退箭頭與直線在起讀 5 秒後才亮〔實戰影片：兩次相同〕。
            surgeAction.OmenDelay = rideAction.OmenDelay = 5;

            // 白色的風浪就是連線：起讀時從浪的那一邊拉到深藍，約 5 秒後斷掉；三次都一樣〔實戰影片〕。
            timeline.At(tell, () =>
            {
                BossCast(46539, boss: Blue);
                if (Finished)
                    return;
                Teleport(Scene.Swell, new Vector2(100, 100), heading);
                Scene.Swell.EnableDraw();
                // 附帶特效的預設狀態就是整面浪；先清空，讀條結束才漲起來。
                Scene.Swell.ActorControl(Simulant.Game.ActorControlCategory.SetAnimationState, 0, 1);
                Blue.TetherTo(Scene.Swell, SwellTether);
            }, "驚濤駭浪讀條，連線標出浪的方向");
            timeline.At(tell + 3.1, () =>
            {
                if (!Finished)
                    Scene.Swell.PlayTimeline(SwellRise);
            }, "大浪漲起");
            timeline.At(tell + 5, () => Blue.CancelTether(), "大浪連線斷掉");
            timeline.At(takeOff, () =>
            {
                Blue.SetStatus(BallStatus, 9999, (ushort)(waterOnly != null ? (spread ? 0x3F0 : 0x3EF) : spread ? 0x3EE : 0x3ED), Blue);
                BossCast(46541, boss: Blue);
            }, "破勢乘浪起跳讀條");
            timeline.At(takeOff + 3.97, () =>
            {
                Blue.CancelTether();
                left = Blue.Pos;
                Leave(Blue);
                // 第一次只有深藍在場，之後的火紅還能打。
                Scene.SetCombatTarget(index == 0 || Red.Entity.Hp == 0 ? null : Red);
            }, "深藍離場");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                Scene.Swell.PlayTimeline(SwellCrash);
                if (Blue.Entity.Hp > 0)
                {
                    PlaceBoss(laneStart, heading, Blue);
                    Top._left.Remove(Blue);
                    Emerge(Blue, BlueSurf);
                }
                surge = Helper(WaveData.Source(wave), heading);
                ride = Helper(laneStart, heading);
                surge.BeginCastUntargeted(surgeAction, null, (float)heading);
                ride.BeginCastUntargeted(rideAction, null, (float)heading);
                if (stand == null)
                    MoveAll(slot => Spot(WaveData.Stand(slot, wave, lane, spread), 0.35f), (cast + 2, hit - 1.5), hit + 0.05);
            }, "破勢乘浪與大浪讀條");
            // 防擊退持續 6 秒；四場紀錄多半在判定前 2～4 秒開〔FF Logs〕。
            timeline.At(hit - 2.5, () =>
            {
                if (Finished || braced == null)
                    return;
                foreach (var slot in AliveSlots.Where(slot => IsSimulated(slot) && braced(slot)).ToArray())
                    Scene.Party[slot].UseKnockbackImmunity();
            }, "開防擊退");
            timeline.At(hit, () =>
            {
                if (Finished || surge == null)
                    return;
                var hits = AliveParty;
                var run = AliveSlots.Where(slot => WaveData.InLane(Scene.Party[slot].JudgementPosition, wave, lane)).ToArray();
                surge.ExecuteUntargeted(surgeAction, (float)heading, hits: hits);
                ride.ExecuteUntargeted(rideAction, (float)heading, hits: run.Select(slot => Scene.Party[slot]));
                // 四場都沒有人被衝到，後果是〔推論〕。
                if (run.Length > 0)
                    Punish(MechanicError.Fixed("破勢乘浪", Array.Empty<int>(), run).WithAttribution(run), run, HitPenalty.DamageDown);
                SimKnockback.Resolve(Scheduler, hits.Where(actor => actor.IsActive), KnockbackEffect.Directional((float)heading, WaveData.Knockback, 0.6f), name: "大浪擊退");
            }, "大浪判定");
            timeline.At(hit + 4, () => Scene.Swell.Conceal(), "大浪退去");
            timeline.At(hit + 0.8, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => braced?.Invoke(slot) != true).ToArray())
                    Move(slot, Spot(settle?.Invoke(slot) ?? (stand?.Invoke(slot) ?? WaveData.Stand(slot, wave, lane, spread)) + push * WaveData.Knockback, 0.2f),
                        (hit + 1, hit + 1.6), after + 0.1, urgent: true);
            }, "擊退後站定");
            // 滑浪動作在判定後 0.7 秒播完；先藏好再換位置〔自訂〕。
            timeline.At(hit + 1, () => Leave(Blue, 0.5), "深藍衝出場外");
            timeline.At(hit + 2.14, () =>
            {
                // 回到離場前的位置〔FF Logs：四場、每場三次〕。
                Appear(Blue, left, 0);
                Blue.RemoveStatus(BallStatus);
            }, "深藍回場");
            AddSplash(timeline, after, spread, waterOnly ?? (() => AliveSlots.ToArray()));
        }

        /// <summary>浪花飛濺（分散）或浪濤翻湧（補師為中心的分攤）。</summary>
        protected void AddSplash(SimTimeline timeline, double at, bool spread, Func<int[]> targets, int minimum = 4, bool aerial = false)
        {
            timeline.At(at, () =>
            {
                var slots = targets().Where(IsAlive).ToArray();
                if (spread)
                {
                    var action = Define(aerial ? 46551u : 46543u, ActionArea.Circle(WaveData.SplashRadius));
                    foreach (var slot in slots)
                        Scene.Run(Spread("浪花飛濺", action, slot, Helper(Scene.Party[slot].Pos), HitPenalty.DamageDown));
                    return;
                }
                var slab = Define(aerial ? 46552u : 46544u, ActionArea.Circle(WaveData.SlabRadius));
                var healers = slots.Where(slot => slot == 2 || slot == 3).ToArray();
                foreach (var slot in healers.Length > 0 ? healers : slots.Take(1).ToArray())
                    Scene.Run(Stack("浪濤翻湧", slab, slot, minimum, Helper(Scene.Party[slot].Pos), reportAbsent: false));
            }, spread ? "浪花飛濺判定" : "浪濤翻湧判定");
        }

        // ── 旋水 ──
        private sealed class SpinHit
        {
            internal Vector2 Origin;
            internal double[] Headings = Array.Empty<double>();
        }

        /// <summary>
        /// 雙重旋水（原位再打一次）或反向旋水（打原位兩側）。targets 是會被瞄準的人，站位由呼叫的段落安排。
        /// 判定後以 <paramref name="dodge"/> 通知要不要離開原位。
        /// </summary>
        protected void AddSpin(SimTimeline timeline, int index, Func<int[]> targets, Action<bool> dodge)
        {
            double cast = index < M10SSchedule.Spin.Length ? T(M10SSchedule.Spin[index]) : T(M10SSchedule.SpinHit[index] - 5.6), hit = T(M10SSchedule.SpinHit[index]);
            var twice = Rolled.DoubleDip[index];
            var record = new SpinHit();
            ActionDef first = Define(twice ? 46558u : 46561u, ActionArea.Cone(60, WaveData.SpinDegrees)),
                second = Define(twice ? 46559u : 46562u, ActionArea.Cone(60, twice ? WaveData.SpinDegrees : WaveData.ReverseDegrees));
            var name = twice ? "雙重旋水" : "反向旋水";
            timeline.At(cast, () => BossCast(twice ? 46557u : 46560u, boss: Blue), name + "讀條");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                record.Origin = Blue.Pos;
                record.Headings = targets().Where(IsAlive).Select(slot => record.Origin.HeadingTo(Scene.Party[slot].JudgementPosition)).Select(value => (double)value).ToArray();
                var hits = Cones(first, record.Origin, record.Headings, WaveData.SpinDegrees);
                // 每人一道，被別人的扇形一起打到就是疊在一起。
                var overlapped = hits.Where(item => item.Value > 1).Select(item => item.Key).ToArray();
                if (overlapped.Length > 0)
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), overlapped, "扇形重疊，要散開").WithAttribution(overlapped), overlapped, HitPenalty.DamageDown);
                dodge?.Invoke(twice);
            }, name + "第一下");
            timeline.At(hit + 2.58, () =>
            {
                if (Finished)
                    return;
                var headings = twice ? record.Headings
                    : record.Headings.SelectMany(value => new[] { value - WaveData.SpinStep * Math.PI / 180, value + WaveData.SpinStep * Math.PI / 180 }).ToArray();
                var hits = Cones(second, record.Origin, headings, twice ? WaveData.SpinDegrees : WaveData.ReverseDegrees).Keys.ToArray();
                // 〔FF Logs〕第二下再中一次約 220 萬，必死。
                if (hits.Length > 0)
                    Punish(MechanicError.Fixed(name, Array.Empty<int>(), hits, twice ? "第二下打原位，要移到兩道之間" : "第二下打原位兩側，要留在原地").WithAttribution(hits), hits, HitPenalty.Death);
            }, name + "第二下");
        }

        /// <summary>從同一點放出好幾道扇形，傳回每個被打到的人中了幾道。</summary>
        protected Dictionary<int, int> Cones(ActionDef action, Vector2 origin, IEnumerable<double> headings, double degrees)
        {
            var hits = new Dictionary<int, int>();
            foreach (var heading in headings.ToArray())
            {
                var slots = AliveSlots.Where(slot => WaveData.InCone(Scene.Party[slot].JudgementPosition, origin, heading, degrees)).ToArray();
                Helper(origin, heading).ExecuteUntargeted(action, (float)heading, hits: slots.Select(slot => Scene.Party[slot]).ToArray());
                foreach (var slot in slots)
                    hits[slot] = hits.TryGetValue(slot, out var count) ? count + 1 : 1;
            }
            return hits;
        }

        // ── 深海衝擊 ──
        /// <summary>打離深藍最遠的人（只算 targets），圓 6 的死刑，並往遠離深藍的方向擊退 10〔BossMod〕。</summary>
        protected void AddDeepImpact(SimTimeline timeline, int index, Func<int[]> targets)
        {
            double cast = T(M10SSchedule.DeepImpact[index]), hit = T(M10SSchedule.DeepImpactHit[index]);
            var action = Define(44486, ActionArea.Circle(WaveData.ImpactRadius));
            timeline.At(cast, () => BossCast(46519, boss: Blue), "深海衝擊讀條");
            Brace(timeline, hit);
            int Farthest() => targets().Where(IsAlive)
                .OrderByDescending(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Blue.Pos)).DefaultIfEmpty(-1).First();
            // 站最遠的人開防擊退〔攻略〕MMW。
            timeline.At(hit - 1.2, () =>
            {
                var soaker = Farthest();
                if (!Finished && soaker >= 0 && IsSimulated(soaker))
                    Scene.Party[soaker].UseKnockbackImmunity();
            }, "站最遠的人開防擊退");
            timeline.At(hit, () =>
            {
                var target = Farthest();
                if (target < 0 || Finished)
                    return;
                TankBuster("深海衝擊", action, target, Blue);
                SimKnockback.Resolve(Scheduler, new[] { Scene.Party[target] }.Where(actor => actor.IsActive),
                    KnockbackEffect.Radial(Blue.Pos, WaveData.ImpactKnockback, 0.5f), name: "深海衝擊擊退");
            }, "深海衝擊判定");
        }
    }
}
