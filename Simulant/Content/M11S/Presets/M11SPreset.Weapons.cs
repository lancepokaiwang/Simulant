using Simulant.Content.M11S.Data;
using Simulant.Content.HeavyweightShared;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M11S.Presets
{
    // 繁中服分支：兵武、轟擊、彗星雨與大漩渦。
    internal abstract partial class M11SPreset
    {
        private static readonly string[] WeaponNames = { "斧", "鐮刀", "劍" };
        protected static ComboBoxOption<int> WeaponOption(string property, string label)
            => Branch(property, label, M11SBranches.Orders.Select(order => string.Join("、", order.Select(kind => WeaponNames[(int)kind]))).ToArray());
        private static readonly uint[] DashActions = { 46403, 46404, 46405 }, AreaActions = { 46104, 46105, 46106 };
        private static readonly uint[] WeaponTimelines = { 0x11D2, 0x11D3, 0x11D1 };
        private readonly int[] _weaponsUsed = new int[3];

        protected void AddTrophyCasts(SimTimeline timeline, int index)
        {
            timeline.At(T(M11SSchedule.TrophyWeapons[index]), () => BossCast(46102), "歷戰之兵武讀條");
            timeline.At(T(M11SSchedule.AssaultCast[index]), () => BossCast(46103), "鑄兵突襲讀條");
            AddWeaponHint(timeline, index, T(M11SSchedule.AssaultCast[index]) + 1);
        }

        /// <summary>讀條約 1 秒後首領轉向第一把武器，隊伍靠這個認順序〔FF Logs〕三場相符。</summary>
        protected void AddWeaponHint(SimTimeline timeline, int set, double at) => timeline.At(at, () =>
        {
            if (Finished)
                return;
            Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Boss.FaceNetwork((float)WeaponData.Heading(Boss.Pos, Rolled.Positions[set][0]));
        }, "首領面向第一把武器");

        /// <summary>只有演出的首領讀條。</summary>
        protected void AddRaidless(SimTimeline timeline, string name, uint action, double at) => timeline.At(at, () => BossCast(action), name + "讀條");

        private SimActor TakeWeapon(WeaponKind kind) => Scene.Weapons[(int)kind * 2 + Top._weaponsUsed[(int)kind]++ % 2];

        private static ActionDef AreaAction(WeaponKind kind)
        {
            var action = Define(AreaActions[(int)kind],
                kind == WeaponKind.Axe ? ActionArea.Circle(WeaponData.AxeRadius) : kind == WeaponKind.Scythe ? ActionArea.Donut(WeaponData.DonutInner, 60) : ActionArea.Cross(40, 10));
            action.OmenDelay = 1; // 地面範圍只在判定前約 0.6 秒亮〔實戰影片〕。
            return action;
        }

        /// <summary>
        /// 一組武器。appear 是第一把出現的時間，step 是間隔（同時出現時是 0）。極武（set 為 2）第三把起在原地留下大漩渦。
        /// </summary>
        protected void AddWeapons(SimTimeline timeline, int set, double appear, double step)
        {
            var kinds = Rolled.Weapons[set];
            var places = Rolled.Positions[set];
            for (var i = 0; i < kinds.Length; i++)
            {
                var order = i;
                var kind = kinds[i];
                var place = places[i];
                var previous = i == 0 ? Scene.Center : places[i - 1];
                var heading = WeaponData.Heading(previous, place);
                double dash = T(M11SSchedule.FirstDash[set]) + i * M11SSchedule.DashInterval, team = dash + M11SSchedule.TeamDelay, area = dash + M11SSchedule.AreaDelay;
                var name = $"兵武第 {i + 1} 把（{WeaponNames[(int)kind]}）";
                SimActor weapon = null;

                timeline.At(appear + i * step, () =>
                {
                    weapon = TakeWeapon(kind);
                    // 第一把面向場中，之後每一把面向前一把〔cactbot〕。
                    Teleport(weapon, place, heading + Math.PI);
                    Reveal(weapon, WeaponTimelines[(int)kind]);
                }, name + "出現");

                // 上一把的範圍打完才走；第二組的第一把要先等彗星打完。
                var leave = i > 0 ? area - M11SSchedule.DashInterval + 0.05
                    : set == 1 ? Math.Max(dash - 3.5, T(M11SSchedule.CometiteCast[0]) + M11SSchedule.CometDelay + M11SSchedule.CometSeconds + 0.05) : dash - 3.5;
                timeline.At(leave, () =>
                {
                    // 上一把留下的漩渦這時還沒出現，先算進去。
                    var circles = set == 2 && order > 2 ? VortexCircles(places[order - 1]) : VortexCircles();
                    for (var slot = 0; slot < 8; slot++)
                        MoveAround(slot, WeaponData.Stand(kind, place, heading, slot), kind == WeaponKind.Scythe ? 0.1f : 0.25f,
                            (order == 0 ? dash - 1 : team - 2, team - 0.8), area + 0.05, circles);
                }, name + "站位");
                timeline.At(dash, () =>
                {
                    if (Finished)
                        return;
                    Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                    Boss.FaceNetwork((float)heading);
                    Boss.ExecuteAt(Plain(DashActions[(int)kind]), new Vector3(place, 0), (float)heading, hits: Array.Empty<SimActor>());
                    Slide(Boss, place, 0.5, heading);
                    // 第二組最後一把之後，坦克走到背後也一直不轉，三場都是 12.4 秒〔FF Logs〕。
                    if (set == 1 && order == kinds.Length - 1)
                        HoldBoss(Boss, 12.35);
                }, name + "衝刺");
                timeline.At(dash + 0.6, () =>
                {
                    if (Finished)
                        return;
                    weapon?.Conceal(); // 首領把武器拿走
                }, name + "首領拿起武器");
                timeline.At(team, () => WeaponTeam(kind, place), name + "隊伍機制");
                AddAreas(timeline, name, area, M11SSchedule.AreaDelay, AreaAction(kind), () => new[] { (place, heading) }, (spot, _, __) => WeaponData.Hits(kind, place, heading, spot));
                if (set < 2 && i == kinds.Length - 1)
                    timeline.At(area + 0.3, () => FaceTank(), "首領恢復跟著坦克"); // 跳回場中前會走動〔FF Logs：三場〕
                if (set == 2 && i >= 2)
                    timeline.At(area + 0.2, () => AddVortex(place, order - 2), $"第 {i - 1} 個大漩渦");
            }
        }

        private void WeaponTeam(WeaponKind kind, Vector2 place)
        {
            if (Finished)
                return;
            switch (kind)
            {
                case WeaponKind.Axe:
                    var healer = PickHealer();
                    if (healer >= 0)
                        Scene.Run(Stack("重量攻擊", Define(46107, ActionArea.Circle(6)), healer, 6, Helper(place), reportAbsent: true));
                    break;
                case WeaponKind.Scythe:
                    Protean("橫掃", AliveSlots.ToArray().Select(slot =>
                        (slot, Fan(46108, place, WeaponData.Heading(place, Scene.Party[slot].JudgementPosition), 60, 30))).ToArray());
                    break;
                default:
                    var healers = AliveSlots.Where(slot => slot == 2 || slot == 3).ToArray();
                    var twice = new List<int>();
                    foreach (var slot in healers)
                    {
                        var hit = Beam(46109, place, WeaponData.Heading(place, Scene.Party[slot].JudgementPosition), 60, 6);
                        RequireShare("銳利品味", hit, 3);
                        twice.AddRange(hit);
                    }
                    PunishStruck("銳利品味", twice.GroupBy(slot => slot).Where(group => group.Count() > 1).Select(group => group.Key), detail: "同時站在兩條直線裡");
                    break;
            }
        }

        // ── 大漩渦 ──
        private sealed class Vortex
        {
            internal Vector2 Position;
            internal double ActiveAt;
            internal SimActor Actor;
        }
        private const float VortexRadius = 4;
        // 站在武器腳下的人要來得及離開；實際多久後開始有判定沒有資料〔自訂〕。
        private const double VortexGrace = 1.8;
        private readonly List<Vortex> _vortices = new List<Vortex>();
        private readonly double[] _vortexAgain = new double[8];

        private void AddVortex(Vector2 position, int index)
        {
            if (Finished)
                return;
            var actor = Scene.Vortices[index];
            Teleport(actor, position);
            actor.EnableDraw();
            Top._vortices.Add(new Vortex { Position = position, ActiveAt = Scheduler.ElapsedSeconds + VortexGrace, Actor = actor });
            Scene.EntityManager.HazardsChanged();
        }

        protected void RemoveVortices()
        {
            foreach (var vortex in Top._vortices)
                FadeAway(vortex.Actor, vortex.Actor.Conceal);
            Top._vortices.Clear();
        }

        protected (Vector2 Position, SimActor Actor)[] ActiveVortices => Top._vortices.Select(vortex => (vortex.Position, vortex.Actor)).ToArray();
        protected override int Hazard(Vector2 position, float margin)
            => Math.Max(base.Hazard(position, margin), Top._vortices.ToArray().Where(vortex => Vector2.Distance(vortex.Position, position) < VortexRadius + margin)
                .Select(vortex => Scheduler.ElapsedSeconds + 0.3 >= vortex.ActiveAt ? SafeRoute.Danger : SafeRoute.Soon).DefaultIfEmpty(SafeRoute.Safe).Max());
        protected bool NearVortex(Vector2 position) => Top._vortices.Any(vortex => Vector2.Distance(vortex.Position, position) < VortexRadius + 1);
        /// <summary>走位要避開的漩渦；<paramref name="coming"/> 是馬上會出現的。</summary>
        protected (Vector2, float)[] VortexCircles(params Vector2[] coming)
            => Top._vortices.Select(vortex => vortex.Position).Concat(coming).Select(position => (position, VortexRadius + 0.6f)).ToArray();

        /// <summary>踩到大漩渦：46118，附帶擊退〔cactbot〕；擊退 10 公尺與傷害降低是〔推論〕。</summary>
        private bool CheckVortices()
        {
            if (Finished)
                return false;
            foreach (var vortex in _vortices.Where(item => Scheduler.ElapsedSeconds >= item.ActiveAt).ToArray())
            {
                var hit = Struck(position => Vector2.Distance(position, vortex.Position) <= VortexRadius).Where(slot => Scheduler.ElapsedSeconds >= _vortexAgain[slot]).ToArray();
                if (hit.Length == 0)
                    continue;
                foreach (var slot in hit)
                    _vortexAgain[slot] = Scheduler.ElapsedSeconds + 2.5;
                vortex.Actor.ExecuteUntargeted(Plain(46118), hits: hit.Select(slot => Scene.Party[slot]).ToArray());
                PunishStruck("大漩渦", hit, detail: "踩到大漩渦");
                SimKnockback.Resolve(Scheduler, hit.Select(slot => Scene.Party[slot]).Where(actor => actor.IsActive), KnockbackEffect.Radial(vortex.Position, 10, 0.5f), name: "大漩渦擊退");
            }
            return true;
        }

        // ── 鑄兵之令：轟擊 ──
        protected void AddRawSteel(SimTimeline timeline, int index)
        {
            var axe = index == 0 ? Rolled.FirstAxe : !Rolled.FirstAxe;
            var cast = T(M11SSchedule.RawSteel[index]);
            var hit = cast + (axe ? M11SSchedule.AxeTank : M11SSchedule.ScytheHit);
            timeline.At(cast, () =>
            {
                BossCast(axe ? 46114u : 46115u);
                MoveAll(slot => Spot(axe ? WeaponData.AxeStand[slot] : WeaponData.ScytheStand(slot), 0.3f), (cast + 3, hit - 1.5), cast + 9.6);
            }, axe ? "轟擊（斧）讀條" : "轟擊（鐮刀）讀條");
            if (axe)
                timeline.At(cast + M11SSchedule.AxeSwing, () => Gesture(Boss, 46090), "轟擊揮斧");
            else
            {
                timeline.At(cast + M11SSchedule.ScytheSwing1, () => Gesture(Boss, 46093), "重斬擊第一刀");
                timeline.At(cast + M11SSchedule.ScytheSwing2, () => Gesture(Boss, 46094), "重斬擊第二刀");
            }
            if (axe)
            {
                timeline.At(hit, () =>
                {
                    var order = EnmityOrder();
                    if (order.Length > 0 && !Finished)
                        SharedBuster("轟擊", Burst(46091, Scene.Party[order[0]].JudgementPosition, 6, Boss));
                }, "轟擊雙坦分攤");
                timeline.At(cast + M11SSchedule.AxeSpread, () =>
                {
                    if (Finished)
                        return;
                    Protean("衝擊", AliveSlots.Where(slot => slot > 1).ToArray().Select(slot => (slot, Burst(46092, Scene.Party[slot].JudgementPosition, 6))).ToArray());
                }, "衝擊分散");
                return;
            }
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                double To(int slot) => WeaponData.Heading(Boss.Pos, Scene.Party[slot].JudgementPosition);
                var struck = new[] { 0, 1 }.Where(IsAlive).SelectMany(slot => Fan(46095, Boss.Pos, To(slot), 60, 90)).ToArray();
                PunishStruck("重斬擊", struck.Where(slot => slot > 1), HitPenalty.Death, "坦克以外的人吃到死刑");
                PunishStruck("重斬擊", struck.Where(slot => slot < 2).GroupBy(slot => slot).Where(group => group.Count() > 1).Select(group => group.Key), HitPenalty.Death, "兩道死刑重疊");
                var target = PickHealer();
                if (target >= 0)
                    RequireShare("掠奪斬擊", Fan(46096, Boss.Pos, To(target), 60, 45), 5);
            }, "轟擊（鐮刀）判定");
        }

        // ── 彗星雨 ──
        /// <summary>三輪腳下圈，接著分散（彗星）或分攤（重彗星）。</summary>
        protected void AddCometites(SimTimeline timeline, int index, Func<int, int, Vector2> trail, Vector2 stack, Func<int, Vector2> spread, double gather)
        {
            var cast = T(M11SSchedule.CometiteCast[index]);
            var spreading = index == 0 ? Rolled.FirstSpread : !Rolled.FirstSpread;
            double cometCast = cast + M11SSchedule.CometDelay, comet = cometCast + M11SSchedule.CometSeconds;
            timeline.At(gather, () => MoveAll(slot => Spot(trail(slot, 0), 0.25f), (cast - 2, cast - 0.8), cast + 0.05), "彗星風暴引導位置");
            for (var i = 0; i < 3; i++)
            {
                var round = i;
                var at = cast + i * M11SSchedule.CometiteStep;
                AddPuddles(timeline, "彗星風暴", 46099, at, M11SSchedule.CometiteSeconds, 6, () => AliveSlots.ToArray());
                timeline.At(at + 0.05, () =>
                {
                    if (round < 2)
                        MoveAll(slot => Spot(trail(slot, round + 1), 0.15f), (at + 1.2, at + 1.8), at + 2.05, urgent: true);
                    else
                        // 第二圈還沒爆炸，往外走會踩到；先停在原地。
                        MoveAll(slot => Spot(trail(slot, round), 0.15f), (at + 0.3, at + 0.8), at + 1.1, urgent: true);
                }, $"彗星風暴第 {i + 1} 圈後移動");
            }
            var second = cast + M11SSchedule.CometiteStep + M11SSchedule.CometiteSeconds;
            timeline.At(second + 0.05, () =>
            {
                var third = Enumerable.Range(0, 8).Select(other => trail(other, 2)).Distinct().ToArray();
                for (var slot = 0; slot < 8; slot++)
                {
                    // 第三圈還沒爆炸：自己腳下那一圈直接離開，別人的要繞過去。
                    var from = trail(slot, 2);
                    var pending = third.Where(center => Vector2.Distance(center, from) > 6.6f).Select(center => (center, 6.6f)).ToArray();
                    var goal = spreading ? spread(slot) : stack;
                    var wait = WeaponData.Outside(goal, third, 6.7f);
                    var early = wait != goal;
                    MoveAround(slot, wait, spreading ? early ? 0.1f : 0.2f : 0.8f, early ? (second + 1.2, second + 1.75) : (second + 1.6, comet - 0.4), early ? second + 2.05 : comet + 0.1, pending);
                }
            }, "第二圈爆炸後到彗星的位置");
            timeline.At(second + M11SSchedule.CometiteStep + 0.05, () =>
            {
                var third = Enumerable.Range(0, 8).Select(other => trail(other, 2)).Distinct().ToArray();
                for (var slot = 0; spreading && slot < 8; slot++)
                    if (WeaponData.Outside(spread(slot), third, 6.7f) != spread(slot))
                        Move(slot, Spot(spread(slot), 0.2f), (comet - 1, comet - 0.4), comet + 0.1, urgent: true);
            }, "第三圈爆炸後就位");
            var target = -1;
            timeline.At(cometCast, () =>
            {
                if (Finished)
                    return;
                target = PickHealer();
                if (spreading)
                    foreach (var slot in AliveSlots.ToArray())
                        Icon(slot, 139);
                else if (target >= 0)
                    Icon(target, 161);
            }, spreading ? "彗星點名" : "重彗星點名");
            timeline.At(comet, () =>
            {
                if (Finished)
                    return;
                if (spreading)
                    Protean("彗星", AliveSlots.ToArray().Select(slot => (slot, Burst(46100, Scene.Party[slot].JudgementPosition, WeaponData.CometRadius))).ToArray());
                else if (target >= 0 && IsAlive(target))
                    Scene.Run(Stack("重彗星", Define(46101, ActionArea.Circle(WeaponData.CometRadius)), target, 6, Helper(Scene.Party[target].JudgementPosition), reportAbsent: true));
            }, spreading ? "彗星判定" : "重彗星判定");
        }
    }
}
