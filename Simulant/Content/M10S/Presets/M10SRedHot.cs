using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>火紅跳到哪一邊。</summary>
    public enum M10SEdge { Any, North, West }

    /// <summary>練習者在浪頂熾火拿到第幾號。</summary>
    public enum M10SFlameOrder { Any, First, Second, Third, Fourth, None }

    /// <summary>繁中服分支：開怪到深藍上場之前，只有火紅一隻首領。</summary>
    [PhaseSelectionOrder(1)]
    internal sealed class M10SRedHot : M10SPreset
    {
        internal override M10SSection Section => M10SSection.RedHot;
        public override string Name => "1 火紅單獨";
        public override string Description => "開怪到第一次鬥志昂揚。\n\n" +
            "熾焰衝擊：兩位坦克疊在一起分攤，其他人離開。\n" +
            "浪頂熾火：火紅跳到場邊，依麻將順序朝四個人各衝一次。面向王，1 站左邊角落、2 在王腳下、3 貼著第一條火、4 在中軸貼著火。\n" +
            "空中旋火：每個人腳下留一個火圈，散開。\n" +
            "火浪回切：朝最遠的人打出 330 度的火，全員都會被打到。擠在一起，讓背後唯一沒有火的 30 度通道朝向對角。\n" +
            "旋繞巨火：點名一位補師，八個人沿著通道分攤三次，每次打完往前走一步。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new ComboBoxOption<M10SEdge>(nameof(Edge), "火紅跳到哪一邊", M10SEdge.Any, new Map<M10SEdge>
            {
                [M10SEdge.Any] = "隨機",
                [M10SEdge.North] = "北",
                [M10SEdge.West] = "西"
            }),
            new ComboBoxOption<M10SFlameOrder>(nameof(FlameOrder), "我的浪頂熾火順序", M10SFlameOrder.Any, new Map<M10SFlameOrder>
            {
                [M10SFlameOrder.Any] = "隨機",
                [M10SFlameOrder.First] = "1",
                [M10SFlameOrder.Second] = "2",
                [M10SFlameOrder.Third] = "3",
                [M10SFlameOrder.Fourth] = "4",
                [M10SFlameOrder.None] = "沒有點到"
            }),
            Branch(nameof(Healer), "旋繞巨火點誰", "H1", "H2")
        };

        [SimOption] public int Healer { get; set; }
        [SimOption] public M10SEdge Edge { get; set; }
        [SimOption] public M10SFlameOrder FlameOrder { get; set; }

        private static readonly ushort[] OrderStatuses = { 3004, 3005, 3006, 3451 };
        private static readonly uint[] DashActions = { 46523, 46524, 46525, 46526 };
        private const ushort FireResistanceDown = 2937;
        // 每一次衝刺給的秒數不同，全部在同一刻到期〔FF Logs〕。
        private static readonly float[] FireResistanceDownSeconds = { 11.96f, 8.96f, 5.96f, 2.96f };
        private const uint FlameFire = 0x1EBF30, InfernoFire = 0x1EBF31, PyrotationFire = 0x1EBF32, CutbackFire = 0x1EBF33;
        // 連線的近與遠：〔BossMod〕378 近、379 遠；〔cactbot〕相反。客戶端的檔名看不出來，要在遊戲裡看顏色確認。
        private const uint NearTether = 378, FarTether = 379;
        // 地上的火出現後多久踩到才算〔自訂〕，見 AddFire。圓形火圈要留給出發慢 0.2 秒的人（網路延遲、隊友依序出發）離開的時間。
        private const double FlameFireDelay = 1.5, InfernoFireDelay = 2.2, CutbackFireDelay = 2.6, PyrotationFireDelay = 2.1;

        private static readonly Vector2[] OpeningSpots =
        {
            new Vector2(100, 92), new Vector2(101, 107), new Vector2(97, 109), new Vector2(103, 109),
            new Vector2(94.5f, 103), new Vector2(105.5f, 103), new Vector2(94, 110), new Vector2(106, 110)
        };

        // 沒有被點到的人在場地南側等，衝刺的範圍都在首領那一側。
        private static readonly Vector2[] IdleSpots =
        {
            new Vector2(92, 101), new Vector2(97, 100), new Vector2(100, 105), new Vector2(104, 105),
            new Vector2(96, 103), new Vector2(101, 100.5f), new Vector2(105, 101), new Vector2(108, 104)
        };

        private int _side, _healer;
        private int[] _order;
        private Vector2 _dashFrom, _bladeFrom, _bladeFarthest;

        protected override SimPosition InitialPartyPosition(int slot) => Spot(OpeningSpots[slot], 0.8f);

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            var side = FlameFloaterData.ObservedSides[Random.Next(FlameFloaterData.ObservedSides.Length)];
            _side = Edge == M10SEdge.Any ? side : Edge == M10SEdge.North ? 0 : 3;
            var slots = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToList();
            if (FlameOrder != M10SFlameOrder.Any)
            {
                slots.Remove(Self);
                slots.Insert(FlameOrder == M10SFlameOrder.None ? slots.Count : (int)FlameOrder - 1, Self);
            }
            _order = slots.Take(4).ToArray();
            _healer = Fix(Healer, Random.Next(2)) + 2;
        }

        private Vector2 At(Vector2 northPosition) => FlameFloaterData.Rotate(northPosition, _side);

        protected override void Build(SimTimeline timeline)
        {
            foreach (var at in M10SSchedule.RedAutos)
                timeline.At(T(at), () => AutoAttack(48639), "首領普攻");
            AddHotImpact(timeline);
            AddFlameFloater(timeline);
            AddInferno(timeline);
            AddCutback(timeline);
            AddPyrotation(timeline);

            timeline.At(T(M10SSchedule.DiversDare[0]), () => BossCast(46520), "鬥志昂揚讀條");
            timeline.At(T(M10SSchedule.DiversDareHit[0]) + 0.3, ClearFires, "鬥志昂揚清掉火");
        }

        // ── 熾焰衝擊 ──
        private void AddHotImpact(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.HotImpact), hit = T(M10SSchedule.HotImpactHit);
            var action = Define(46518, ActionArea.Circle(6));
            var target = -1;
            timeline.At(cast, () =>
            {
                target = EnmityOrder().DefaultIfEmpty(-1).First();
                if (target < 0 || Finished)
                    return;
                Icon(target, 259);
                Boss.BeginCast(action, Scene.Party[target]);
                MoveAll(slot => slot < 2 ? Spot(new Vector2(100, 92), 0.5f) : Spot(OpeningSpots[slot], 0.8f), (cast + 1.5, hit - 1), hit + 0.3);
            }, "熾焰衝擊讀條");
            timeline.At(hit, () =>
            {
                if (target < 0)
                    return;
                Scene.Run(new AreaCheck("熾焰衝擊", action, target)
                {
                    MinPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => Boss.Execute(action, Scene.Party[target], result: result),
                    Succeeded = result =>
                    {
                        // 兩人分攤時每人約 41 萬，單吃約 82 萬；坦克要兩個人分，其他人吃到就陣亡（規則 3）。
                        var hit2 = Slots(result);
                        var tanks = hit2.Where(slot => slot < 2).ToArray();
                        var others = hit2.Except(tanks).ToArray();
                        if (others.Length > 0)
                            Punish(MechanicError.Fixed("熾焰衝擊", new[] { 0, 1 }, hit2, "坦克以外的人不能進來").WithAttribution(others), others, HitPenalty.Death);
                        if (tanks.Length == 1 && !Invulnerable(tanks[0]))
                            Punish(MechanicError.Fixed("熾焰衝擊", new[] { 0, 1 }, hit2, "要兩位坦克一起分攤").WithAttribution(new[] { 0, 1 }), tanks, HitPenalty.Death);
                    }
                });
            }, "熾焰衝擊判定");
        }

        // ── 浪頂熾火 ──
        private void AddFlameFloater(SimTimeline timeline)
        {
            timeline.At(T(43.5), () => Gesture(Red, 46460), "火紅收起滑板");
            double jump = T(M10SSchedule.JumpToEdge), cast = T(M10SSchedule.FlameFloater);
            var last = T(M10SSchedule.FlameHit[3]);
            timeline.At(T(M10SSchedule.HotImpactHit) + 0.6, () => MoveAll(slot => Spot(OpeningSpots[slot], 0.8f),
                (T(M10SSchedule.HotImpactHit) + 1.5, jump - 1), jump + 1), "回到首領旁");
            timeline.At(jump, () =>
            {
                var landing = FlameFloaterData.Boss(_side);
                JumpOntoBoard(Boss, 46456, landing, landing.HeadingTo(Scene.Center));
            }, "火紅起跳");
            timeline.At(jump + 0.5, () =>
            {
                var edge = FlameFloaterData.Boss(_side);
                _dashFrom = edge;
                // 全員先到場地中間靠後的地方，被點到的人再上前。
                MoveAll(slot => Spot(At(IdleSpots[slot])), (jump + 2, jump + 4.5), last + 0.5);
            }, "火紅落到場邊");
            timeline.At(cast, () => BossCast(46522), "浪頂熾火讀條");

            for (var i = 0; i < 4; i++)
            {
                var order = i;
                var status = T(M10SSchedule.FlameOrder + M10SSchedule.FlameOrderInterval * order);
                var hit = T(M10SSchedule.FlameHit[order]);
                var before = order == 0 ? status : T(M10SSchedule.FlameHit[order - 1]);
                timeline.At(status, () =>
                {
                    if (!IsAlive(_order[order]))
                        return;
                    // 列表上只有順位、沒有倒數，被衝到前約 0.2 秒消失〔FF Logs〕。
                    Scene.Party[_order[order]].SetStatus(OrderStatuses[order], 0, 0, Boss);
                    Scheduler.ScheduleAfter(hit - status - 0.2, () =>
                    {
                        if (IsAlive(_order[order]))
                            Scene.Party[_order[order]].RemoveStatus(OrderStatuses[order], Boss);
                    }, "順位消失");
                    if (order > 0)
                        Move(_order[order], Spot(FlameFloaterData.Wait(order, _side)), (status + 1, Math.Max(status + 2.5, before - 0.5)), before);
                }, $"浪頂熾火第 {order + 1} 位點名");
                timeline.At(before + (order == 0 ? 0.6 : 0.15), () =>
                {
                    if (!IsAlive(_order[order]))
                        return;
                    Move(_order[order], Spot(FlameFloaterData.Bait(order, _side), 0.25f), (before + 1.5, hit - 1), hit + 0.1, urgent: true);
                    Boss.DynamicTetherTo(Scene.Party[_order[order]], NearTether, FarTether, FlameFloaterData.SafeTether);
                }, $"浪頂熾火第 {order + 1} 條連線");
                timeline.At(hit, () => Dash(order), $"浪頂熾火第 {order + 1} 次衝刺");
                timeline.At(hit + 0.15, () => Move(_order[order], Spot(FlameFloaterData.Wait(order, _side)), (hit + 1.7, hit + 2.2), Math.Max(last + 0.4, hit + 2.2), urgent: true),
                    $"浪頂熾火第 {order + 1} 位離開");
            }
        }

        private void Dash(int order)
        {
            if (Finished)
                return;
            Boss.CancelTether();
            // 被點到的人陣亡時改衝向離得最遠的人〔推論〕。
            var baiter = IsAlive(_order[order]) ? _order[order]
                : AliveSlots.OrderByDescending(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, _dashFrom)).DefaultIfEmpty(-1).First();
            if (baiter < 0)
                return;
            var from = _dashFrom;
            var target = Scene.Party[baiter].JudgementPosition;
            if (Vector2.Distance(from, target) < 0.5f)
                target = from + Vector2.Normalize(Scene.Center - from);
            var heading = (float)from.HeadingTo(target);
            var action = Define(DashActions[order], ActionArea.Rectangle(FlameFloaterData.Length, FlameFloaterData.HalfWidth * 2));
            Scene.Run(new AreaCheck("浪頂熾火", action, from)
            {
                Heading = heading,
                MinPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => Boss.ExecuteUntargeted(action, heading, result: result),
                Succeeded = result =>
                {
                    var hit = Slots(result);
                    var others = hit.Where(slot => slot != baiter).ToArray();
                    // 火抗性降低還在時又被衝刺打到，陣亡（規則 2）；第一次是傷害降低〔推論：同場地分割時的浪頂熾火〕。
                    var weakened = others.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(FireResistanceDown)) && !Invulnerable(slot)).ToArray();
                    if (weakened.Length > 0)
                        Punish(MechanicError.Targeted("浪頂熾火", new[] { baiter }, hit, baiter).WithAttribution(weakened), weakened, HitPenalty.Death);
                    if (others.Length > weakened.Length)
                        Punish(MechanicError.Targeted("浪頂熾火", new[] { baiter }, hit, baiter).WithAttribution(others), others.Except(weakened).ToArray(), HitPenalty.DamageDown);
                    // 連線沒有拉到變色的後果查不到，先給傷害降低〔推論〕。
                    if (Vector2.Distance(from, target) < FlameFloaterData.SafeTether)
                        Punish(MechanicError.Rule("浪頂熾火", new[] { baiter }, "連線太短，要拉到變色").WithAttribution(new[] { baiter }), new[] { baiter }, HitPenalty.DamageDown);
                    foreach (var slot in hit.Where(IsAlive))
                        Afflict(slot, FireResistanceDown, FireResistanceDownSeconds[order]);
                }
            });
            AddFire("浪頂熾火", FlameFire, from, heading, FlameFireDelay, position => FlameFloaterData.OnFire(position, from, target));
            _dashFrom = target;
            // 判定後約 0.5 秒滑到落點〔FF Logs〕。
            Scheduler.ScheduleAfter(0.05, () => Slide(Boss, target, 0.5, heading), "火紅衝到落點");
        }

        // ── 空中旋火 ──
        private void AddInferno(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.Inferno[0]), hit = T(M10SSchedule.InfernoHit[0]);
            // 第四位離開火帶的緊急走位到衝刺後 2.2 秒。提早散開會覆寫這段走位，斜穿仍在燃燒的火帶。
            var free = T(M10SSchedule.FlameHit[3]) + 2.2;
            var action = Define(46529, ActionArea.Circle(RedHotData.InfernoRadius));
            var casters = new SimActor[8];
            timeline.At(free, () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
                MoveAll(slot => Spot(At(RedHotData.Inferno[slot]), 0.2f), (free + 3, cast + 1.5), hit + 0.05);
            }, "把火紅往左拉並散開");
            timeline.At(cast, () =>
            {
                BossCast(46528);
                foreach (var slot in AliveSlots)
                {
                    Icon(slot, 660);
                    casters[slot] = Helper(Scene.Center);
                    casters[slot].BeginCast(action, Scene.Party[slot]);
                }
            }, "空中旋火讀條");
            timeline.At(hit, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => casters[slot] != null).ToArray())
                {
                    var center = Scene.Party[slot].JudgementPosition;
                    Scene.Run(Spread("空中旋火", action, slot, casters[slot], HitPenalty.DamageDown));
                    AddFire("空中旋火", InfernoFire, center, 0, InfernoFireDelay,
                        position => Vector2.Distance(position, center) <= RedHotData.InfernoRadius);
                }
            }, "空中旋火判定");
            timeline.At(hit + 0.15, () => MoveAll(slot => Spot(At(RedHotData.Exit[slot]), 0.2f), (hit + 1, hit + 1.9), hit + 1.9, urgent: true), "離開火圈");
        }

        // ── 火浪回切 ──
        private void AddCutback(SimTimeline timeline)
        {
            double from = T(M10SSchedule.InfernoHit[0]) + 1.9, cast = T(M10SSchedule.Cutback[0]), hit = T(M10SSchedule.CutbackHit[0]);
            var locked = hit - 0.9;
            timeline.At(from, () =>
            {
                Move(0, Spot(RedHotData.PullSpot(Boss.Pos, Scene.Party[0].Pos, At(RedHotData.BossGoal)), 0.2f), (from + 1.7, cast - 0.3), cast - 0.2, urgent: true);
                for (var slot = 1; slot < 8; slot++)
                    Move(slot, Spot(At(RedHotData.Pocket), 0.35f), (from + 1.5, cast + 1.5), hit + 0.1);
            }, "MT 把火紅拉到外側，其他人擠到角落");
            timeline.At(cast, () =>
            {
                BossCast(46537);
                Move(0, Spot(At(RedHotData.Pocket), 0.35f), (cast + 1.7, locked - 1), hit + 0.1);
            }, "火浪回切讀條");
            timeline.At(locked, () =>
            {
                if (Finished || !AliveSlots.Any())
                    return;
                _bladeFrom = Boss.Pos;
                _bladeFarthest = AliveSlots.Select(slot => Scene.Party[slot].JudgementPosition)
                    .OrderByDescending(position => Vector2.Distance(position, _bladeFrom)).First();
                if (Vector2.Distance(_bladeFrom, _bladeFarthest) < 0.1f)
                    _bladeFarthest = _bladeFrom + new Vector2(0, 1);
                // 之後 MT 沿通道走遠，火紅留在原地，不追過去。
                Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                // 火紅維持讀條時的面向，不轉向最遠的人〔FF Logs〕四場相符；扇形由看不見的施放者朝最遠的人打出。
                PlaceBoss(_bladeFrom, Boss.Heading);
            }, "火浪回切鎖定最遠的人");
            timeline.At(hit, () =>
            {
                if (Finished || _bladeFrom == _bladeFarthest)
                    return;
                Vector2 boss = _bladeFrom, farthest = _bladeFarthest;
                var heading = (float)boss.HeadingTo(farthest);
                // 〔FF Logs〕四場都是全員被打到，本身不是失誤；危險的是留下來的火。
                Helper(boss, heading).ExecuteUntargeted(Define(46538, ActionArea.Cone(60, RedHotData.CutbackDegrees)), heading);
                AddFire("火浪回切", CutbackFire, boss, heading, CutbackFireDelay, position => RedHotData.OnCutbackFire(position, boss, farthest));
                MoveToChannel(0, hit + 0.8, hit + 2, T(M10SSchedule.PyrotationHits[0][0]) + 0.1);
            }, "火浪回切判定");
            timeline.At(hit + 3, () => FaceTank(), "火紅恢復跟著坦克");
        }

        private void MoveToChannel(int step, double earliest, double latest, double hold)
        {
            // 練習者是 MT 時，火紅的位置與通道方向和規劃的不同，通道可能碰到空中旋火的火圈；改挑最近的空位。
            var spot = RedHotData.StackSpot(_bladeFrom, _bladeFarthest, step, position => NearFire(position, 0.4f));
            MoveAll(_ => Spot(spot, 0.3f), (earliest, latest), hold, urgent: true);
        }

        // ── 旋繞巨火 ──
        private void AddPyrotation(SimTimeline timeline)
        {
            var hits = M10SSchedule.PyrotationHits[0].Select(T).ToArray();
            var action = Define(46531, ActionArea.Circle(RedHotData.PyrotationRadius));
            timeline.At(T(M10SSchedule.Pyrotation[0]), () =>
            {
                BossCast(46530);
                if (!IsAlive(_healer))
                    _healer = IsAlive(5 - _healer) ? 5 - _healer : AliveSlots.DefaultIfEmpty(-1).First();
                if (_healer >= 0)
                    Icon(_healer, 666);
            }, "旋繞巨火讀條");
            for (var i = 0; i < hits.Length; i++)
            {
                var step = i;
                timeline.At(hits[step], () =>
                {
                    if (_healer < 0 || !IsAlive(_healer))
                        return;
                    var center = Scene.Party[_healer].JudgementPosition;
                    // 〔BossMod〕要 6 到 8 人；不足時範圍裡的人陣亡是〔推論〕。
                    Scene.Run(Stack("旋繞巨火", action, _healer, 6, Helper(center), reportAbsent: true));
                    AddFire("旋繞巨火", PyrotationFire, center, 0, PyrotationFireDelay,
                        position => Vector2.Distance(position, center) <= RedHotData.PyrotationRadius);
                    var hold = step + 1 < hits.Length ? hits[step + 1] + 0.1 : T(M10SSchedule.DiversDareHit[0]) + 0.5;
                    MoveToChannel(step + 1, hits[step] + 1.05, hits[step] + 1.3, hold);
                }, $"旋繞巨火第 {step + 1} 次");
            }
        }
    }
}
