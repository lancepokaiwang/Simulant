using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>繁中服分支：本體三運。α、β 細胞、八顆魔力球與兩個黑洞。</summary>
    [PhaseSelectionOrder(14)]
    internal sealed class LordMutation : LordPreset
    {
        internal override LordSection Section => LordSection.Mutation;
        public override string Name => "本體 3 三運";
        public override string Description => "變異細胞與魔力球，接著境中奇焰與第二次雙重飛踢。\n\n" +
            "・α（紅）期間不能被任何攻擊打到，普攻也算；β（藍）期間一定要被打到一次。約 17 秒後檢查，之後兩組互換再檢查一次。\n" +
            "・拿到 β 的坦克要挑釁接普攻。模擬的坦克會自己做，你是 β 坦時要自己挑釁。\n" +
            "・八顆球：找離黑洞比較近的一對，到對面那個黑洞撞同一款的兩顆。β 坦單獨撞北邊那顆，其他三個 β 合撞南邊那顆；α 留在場中。非坦克單獨撞會陣亡。\n" +
            "・黑洞：先去先吸到綠球的黑洞南北側，打完一輪換到另一個黑洞。藍是圓、綠是月環、紫是南北扇、橘是東西扇。\n" +
            "・陰界近景：β 四人在首領腳下分攤；遠景：β 在首領正前方最遠處分攤。α 站到另一頭。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(), SobatOption(),
            SobatSideOption(),
            Branch(nameof(MyCell), "我第一輪的細胞", "α", "β"),
            Branch(nameof(NearPair), "較近的一對球", "東側的綠與橘", "東側的藍與紫", "西側的綠與橘", "西側的藍與紫"),
            Branch(nameof(Nether), "陰界", "近景（打最近的人）", "遠景（打最遠的人）")
        };

        [SimOption] public int MyCell { get; set; }
        [SimOption] public int NearPair { get; set; }
        [SimOption] public int Nether { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            if (MyCell > 0 && Rolled.Beta[Self] != (MyCell == 2))
            {
                // 坦克、補師各一位是 β，輸出兩位是 β：和同職責的人交換。
                var other = Self < 4 ? Self ^ 1 : Enumerable.Range(4, 4).First(slot => Rolled.Beta[slot] == (MyCell == 2));
                (Rolled.Beta[Self], Rolled.Beta[other]) = (Rolled.Beta[other], Rolled.Beta[Self]);
            }
            if (NearPair > 0)
            {
                Rolled.NearEast = NearPair <= 2;
                Rolled.NearGreen = NearPair % 2 == 1;
            }
            Rolled.NetherNear = Fix(Nether, Rolled.NetherNear);
        }

        private const ushort Alpha = 4769, Beta = 4771, Fading = 4770;
        private readonly bool[] _beta = new bool[8], _touched = new bool[8];
        private readonly List<int>[] _queues = { new List<int>(), new List<int>() };
        private LordSphere[] _spheres;
        private double[] _resume;
        private bool[] _popped, _absorbed, _moving;
        private Vector2[] _at;

        protected override void Touched(int slot) => _touched[slot] = true;

        private void TouchAll(IEnumerable<int> slots)
        {
            foreach (var slot in slots)
                _touched[slot] = true;
        }

        protected override void Build(SimTimeline timeline)
        {
            Rolled.Beta.CopyTo(_beta, 0);
            _spheres = LordData.RollSpheres(Rolled);
            // 從中間接續重播時沒有撞球的過程，先照打法排好兩個黑洞吸收的順序。
            var hits = LordData.SpheresToHit(_spheres);
            for (var hole = 0; hole < 2; hole++)
            {
                _queues[hole].Clear();
                _queues[hole].AddRange(Enumerable.Range(0, 8).Where(i => _spheres[i].East == (hole == 1))
                    .OrderBy(i => Vector2.Distance(_spheres[i].Position, LordData.Hole(hole == 1)) / LordSchedule.SphereSpeed + (hits.Contains(i) ? LordSchedule.SphereDelay : 0))
                    .Select(i => _spheres[i].Kind));
            }

            timeline.At(T(LordSchedule.MutateCast), () => BossCast(46341), "變異細胞讀條");
            // 不管坦克在哪裡都轉向正北，到魔力球讀條都不再轉〔FF Logs：三場〕。
            timeline.At(T(LordSchedule.MutateCast) + 0.2, () =>
            {
                if (Finished)
                    return;
                Boss.FaceNetwork((float)Math.PI);
                HoldBoss(Boss, 6.2);
            }, "首領轉向正北");
            timeline.At(T(LordSchedule.MutateCast) + 0.5, () => MoveAll(slot => Spot(LordData.Center + new Vector2((slot % 4 - 1.5f) * 1.2f, slot < 4 ? -1.2f : 1.2f), 0.4f),
                // 停到撞球結束，否則近戰會自己走到比較近的那對球旁邊。
                (Now + 1, T(LordSchedule.MutateFirst)), T(LordSchedule.SphereLive) + 0.6), "場中集合");
            timeline.At(T(LordSchedule.MutateFirst) - 0.47, () =>
            {
                if (!Finished)
                    foreach (var actor in AliveParty)
                        Helper(LordData.Center).Execute(Silent(46342), actor);
            }, "變異細胞打到每個人");
            timeline.At(T(LordSchedule.MutateFirst), () => GiveCells(17), "附加 α 與 β");
            AddSpheres(timeline, hits);
            timeline.At(T(LordSchedule.MutateSwap), () =>
            {
                CheckCells("細胞爆炸第一次");
                foreach (var slot in AliveSlots)
                    Scene.Party[slot].SetStatus(Fading, 2, 0, Boss);
            }, "細胞爆炸第一次判定");
            timeline.At(T(LordSchedule.MutateSecond), () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    _beta[slot] = !_beta[slot];
                GiveCells(28);
            }, "α 與 β 互換");
            AddHoles(timeline);
            AddNether(timeline);
            timeline.At(T(LordSchedule.MutateEnd), () =>
            {
                CheckCells("細胞爆炸第二次");
                if (!Finished && IsAlive(0) && IsSimulated(0) && EnmityOrder().FirstOrDefault() != 0)
                    Scene.Party[0].Provoke(Boss);
            }, "細胞爆炸第二次判定");
            timeline.At(T(LordSchedule.MutateEnd) + 0.3, Gather, "回到場中");
        }

        private void GiveCells(float seconds)
        {
            if (Finished)
                return;
            Array.Clear(_touched, 0, 8);
            foreach (var slot in AliveSlots.ToArray())
            {
                Scene.Party[slot].RemoveStatus(Fading, Boss);
                Scene.Party[slot].SetStatus(_beta[slot] ? Beta : Alpha, seconds, 0, Boss);
            }
            var tank = _beta[0] ? 0 : 1;
            if (IsAlive(tank) && IsSimulated(tank) && EnmityOrder().FirstOrDefault() != tank)
                Scene.Party[tank].Provoke(Boss);
        }

        private void CheckCells(string name)
        {
            if (Finished)
                return;
            int[] alpha = AliveSlots.Where(slot => !_beta[slot] && _touched[slot]).ToArray(), beta = AliveSlots.Where(slot => _beta[slot] && !_touched[slot]).ToArray();
            foreach (var slot in AliveSlots.ToArray())
            {
                Scene.Party[slot].RemoveStatus(_beta[slot] ? Beta : Alpha, Boss);
                // 做對的人只有演出，沒有傷害〔FF Logs〕。
                var wrong = alpha.Contains(slot) || beta.Contains(slot);
                Helper(LordData.Center).Execute(Plain(wrong ? 46344u : 46343u), Scene.Party[slot], hits: wrong ? new[] { Scene.Party[slot] } : Array.Empty<SimActor>());
            }
            PunishStruck(name, alpha, HitPenalty.DamageDown, "α 期間被攻擊打到");
            PunishStruck(name, beta, HitPenalty.DamageDown, "β 期間沒有被攻擊打到");
        }

        // ── 魔力球 ──
        private void AddSpheres(SimTimeline timeline, int[] hits)
        {
            timeline.At(T(LordSchedule.SphereCast), () => BossCast(46331), "魔力球讀條");
            // 黑洞先在閃光中出現，1.7 秒後才放出魔力球〔實戰影片〕。
            timeline.At(T(LordSchedule.HolesAppear), () =>
            {
                for (var hole = 0; hole < 2; hole++)
                {
                    Show(Scene.Holes[hole], LordData.Hole(hole == 1), 0, HoleShow);
                    Glow(hole, false);
                }
            }, "黑洞出現");
            timeline.At(T(LordSchedule.Holes), () =>
            {
                foreach (var hole in Scene.Holes)
                    Gesture(hole, 48304);
                // 放出魔力球的同時變成銀色的球，吸到第一對後變回金色〔實戰影片〕。
                Scheduler.ScheduleAfter(1, () => { Glow(0, true); Glow(1, true); }, "黑洞變成銀色");
            }, "黑洞放出魔力球");
            timeline.At(T(LordSchedule.Spheres), () =>
            {
                if (Finished)
                    return;
                _queues[0].Clear();
                _queues[1].Clear();
                _waiting[0].Clear();
                _waiting[1].Clear();
                _popped = new bool[8];
                _absorbed = new bool[8];
                _moving = new bool[8];
                _at = _spheres.Select(sphere => sphere.Position).ToArray();
                _resume = Enumerable.Repeat(T(LordSchedule.SphereMove), 8).ToArray();
                for (var i = 0; i < 8; i++)
                {
                    // 兩個黑洞各放出四顆，拋到定點後在白光中現形〔FF Logs：施放時都在黑洞上〕〔實戰影片〕。46333 帶著落點〔遊戲資料〕。
                    Show(Sphere(i), LordData.Hole(_spheres[i].East), 0);
                    Jump(Sphere(i), 46333, _spheres[i].Position);
                }
            }, "八顆球出現");
            timeline.At(T(LordSchedule.Spheres) + 1.3, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => _beta[slot]).ToArray())
                    Move(slot, Spot(LordData.SphereSpot(_spheres[hits[slot < 2 ? 0 : 1]]), 0.25f), (Now + 2, T(LordSchedule.SphereLive) - 0.9), T(LordSchedule.SphereLive) + 0.3, urgent: true);
            }, "β 去撞球");
            timeline.At(T(LordSchedule.SphereLive), () => Poll(SphereStep, MoveSpheres, "魔力球"), "球開始可以撞");
            timeline.At(T(LordSchedule.SphereLive) + 0.5, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    MoveVia(slot, LordData.Center + new Vector2((slot % 4 - 1.5f) * 1.2f, slot < 4 ? -1.2f : 1.2f), 0.4f,
                        _beta[slot] ? LordData.SphereReturn(_spheres, hits[slot < 2 ? 0 : 1]) : Array.Empty<Vector2>(), (Now + 0.5, Now + 4), T(LordSchedule.WakeCast) + 0.6);
            }, "撞完從球後方繞回場中");
        }

        private const double SphereStep = 0.1;
        private readonly List<SimActor>[] _waiting = { new List<SimActor>(), new List<SimActor>() };

        /// <summary>第 <paramref name="index"/> 顆球的實體。同一種顏色有兩顆，東西各一。</summary>
        private SimActor Sphere(int index)
            => Scene.Spheres[_spheres[index].Kind * 2 + Enumerable.Range(0, index).Count(i => _spheres[i].Kind == _spheres[index].Kind)];

        private bool MoveSpheres()
        {
            if (Finished)
                return false;
            for (var i = 0; i < 8; i++)
            {
                if (_absorbed[i])
                    continue;
                var hole = LordData.Hole(_spheres[i].East);
                if (!_popped[i] && Struck(spot => Vector2.Distance(spot, _at[i]) <= LordData.SphereTouch).Length > 0)
                    Pop(i);
                if (Now < _resume[i])
                    continue;
                var left = hole - _at[i];
                if (!_moving[i])
                {
                    _moving[i] = true;
                    Sphere(i).MoveTo(hole, (float)LordSchedule.SphereSpeed, false);
                }
                var step = (float)(LordSchedule.SphereSpeed * SphereStep);
                if (left.Length() > step)
                {
                    _at[i] += left / left.Length() * step;
                    continue;
                }
                _absorbed[i] = true;
                var side = _spheres[i].East ? 1 : 0;
                _queues[side].Add(_spheres[i].Kind);
                // 兩顆到齊才一起被吸進去，0.8 秒後黑洞有動作〔FF Logs〕。
                _waiting[side].Add(Sphere(i));
                if (_waiting[side].Count < 2)
                    continue;
                var pair = _waiting[side].ToArray();
                _waiting[side].Clear();
                foreach (var sphere in pair)
                    Gesture(sphere, 46335, HeadingOf(sphere.Pos, hole));
                Scheduler.ScheduleAfter(0.8, () =>
                {
                    Hide(pair);
                    Gesture(Scene.Holes[side], 48304);
                    Scheduler.ScheduleAfter(1, () => Glow(side, false), "黑洞變回金色");
                }, "黑洞吸收兩顆球");
            }
            return _absorbed.Contains(false);
        }

        private void Pop(int index)
        {
            _popped[index] = true;
            _resume[index] = Math.Max(Now, T(LordSchedule.SphereMove)) + LordSchedule.SphereDelay;
            _moving[index] = false;
            Sphere(index).StopMoving();
            var hit = Burst(46334, _at[index], LordData.SphereRadius);
            TouchAll(hit);
            // 單人傷害沒有資料。攻略是坦克開減傷單撞、其他三人合撞，所以坦克以外的人單獨撞算陣亡〔推論〕。
            if (hit.Length == 1 && hit[0] >= 2)
                Punish(MechanicError.Rule("撞球", hit, "坦克以外的人單獨撞球").WithAttribution(hit), hit, HitPenalty.Death);
        }

        // ── 黑洞 ──
        /// <summary>黑洞出現與收掉的動畫 show/mon_sp019、hide/mon_sp057，兩個用同一個特效檔〔遊戲資料〕〔2026-12-30 遊戲內和實戰影片比對〕。</summary>
        private const uint HoleShow = 9356, HoleHide = 9482;

        /// <summary>附帶特效的狀態：有光時是銀色的球，清空後是金色光環的黑洞〔2026-12-30 遊戲內確認〕。</summary>
        private void Glow(int hole, bool silver)
        {
            if (!Finished && Scene.Holes[hole].IsActive)
                Scene.Holes[hole].ActorControl(Simulant.Game.ActorControlCategory.SetAnimationState, 0, silver ? 0u : 1u);
        }

        private bool Green(int hole, int round) => _queues[hole].Skip(round * 2).Take(2).DefaultIfEmpty(0).All(kind => kind >= 2);

        /// <summary>這一輪安全的黑洞。撞錯球時可能兩邊都不安全，照打法站。</summary>
        private bool SafeEast(int round)
        {
            var planned = LordData.FirstHoleEast(Rolled) == (round == 0);
            return Green(planned ? 1 : 0, round) ? planned : Green(planned ? 0 : 1, round) ? !planned : planned;
        }

        private void AddHoles(SimTimeline timeline)
        {
            timeline.At(T(LordSchedule.WakeCast), () => BossCast(46336), "魔力球甦醒讀條");
            // 坦克撞剩下的球之前。
            Brace(timeline, T(201.4));
            for (var i = 0; i < 2; i++)
            {
                var round = i;
                var at = T(round == 0 ? LordSchedule.HoleFirst : LordSchedule.HoleSecond);
                timeline.At(round == 0 ? T(LordSchedule.WakeCast) + 0.5 : T(LordSchedule.HoleFirst) + 0.1, () => MoveAll(slot => Spot(LordData.HoleSpot(slot, SafeEast(round)), 0.3f),
                    (Now + 1.5, at - 0.9), at + 0.05, urgent: true), $"黑洞第 {round + 1} 輪站位");
                timeline.At(at - 0.5, () =>
                {
                    foreach (var hole in Scene.Holes)
                        Gesture(hole, 46332);
                }, $"黑洞第 {round + 1} 輪起手");
                timeline.At(at, () =>
                {
                    if (Finished)
                        return;
                    var struck = Enumerable.Range(0, 2).SelectMany(hole => _queues[hole].Skip(round * 2).Take(2).ToArray().SelectMany(kind => Release(LordData.Hole(hole == 1), kind))).ToArray();
                    TouchAll(struck);
                    PunishStruck($"黑洞第 {round + 1} 輪", struck);
                }, $"黑洞第 {round + 1} 輪判定");
            }
            // 放完第二輪還留在場上，到首領的陰界近景／遠景放出來之前才在閃光中收掉〔實戰影片〕。
            timeline.At(T(LordSchedule.HolesVanish), () => Leave(HoleHide, 2, Scene.Holes), "黑洞消失");
        }

        private int[] Release(Vector2 hole, int kind)
        {
            switch (kind)
            {
                case 0:
                    return Burst(46337, hole, LordData.WaterRadius);
                case 2:
                    var hit = Struck(spot => Vector2.Distance(spot, hole) >= LordData.AeroInner && Vector2.Distance(spot, hole) <= LordData.AeroOuter);
                    Helper(hole).ExecuteUntargeted(Define(46338, ActionArea.Donut(LordData.AeroInner, LordData.AeroOuter)), hits: hit.Select(slot => Scene.Party[slot]).ToArray());
                    return hit;
                default:
                    var heading = kind == 1 ? 0 : Math.PI / 2;
                    var action = kind == 1 ? 46339u : 46340u;
                    return Fan(action, hole, heading, LordData.HoleLength, LordData.HoleDegrees)
                        .Concat(Fan(action, hole, heading + Math.PI, LordData.HoleLength, LordData.HoleDegrees)).ToArray();
            }
        }

        // ── 陰界 ──
        private void AddNether(SimTimeline timeline)
        {
            var near = Rolled.NetherNear;
            timeline.At(T(LordSchedule.NetherCast), () => BossCast(near ? 46379u : 46380u), near ? "陰界近景讀條" : "陰界遠景讀條");
            timeline.At(T(LordSchedule.HoleSecond) + 0.15, () => MoveAll(slot => Spot(Shifted(LordData.NetherSpot(_beta[slot], near), Boss.Pos), 0.35f),
                (Now + 1.5, T(LordSchedule.NetherHit) - 1), T(LordSchedule.NetherHit) + 0.05, urgent: true), "陰界站位");
            timeline.At(T(LordSchedule.NetherHit), () =>
            {
                if (Finished)
                    return;
                var order = ByDistance(AliveSlots, Boss.Pos); // 遠近以首領為準
                if (order.Length == 0)
                    return;
                var hit = BurstOn(46381, near ? order.First() : order.Last(), LordData.WailRadius);
                TouchAll(hit);
                // 四人分攤。有人已經陣亡時照剩下的 β 人數〔自訂〕。
                RequireShare("陰界波", hit, Math.Max(1, AliveSlots.Count(slot => _beta[slot])));
            }, "陰界波判定");
        }
    }
}
