using Simulant.Content.ArkveldEx.Data;
using Simulant.Content.HeavyweightShared;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.ArkveldEx.Presets
{
    // 繁中服分支：整場重複出現兩次以上的機制。時間都是該段的秒數，late 是護龍亂擊之後的版本。
    internal abstract partial class ArkveldPreset
    {
        private const uint StackMark = 100, SpreadMark = 101;
        protected static readonly uint[] SpreadActions = { 43932 };
        private const string SpreadName = "龍光擴散";

        /// <summary>點名用的「隨機一位補師」；補師都倒下時換成其他人〔推論〕。</summary>
        protected int[] Healers() => new[] { 2, 3 }.Where(IsAlive).ToArray();

        // ── 鎖刃敲打 ×2 ──
        /// <param name="walk">要不要排走位；同時有別的機制時由那個機制排。</param>
        /// <param name="wait">起讀後幾秒才能開始走，上一招的範圍還沒結束時用。</param>
        protected void AddBlow(SimTimeline timeline, double cast, bool leftFirst, bool late, bool walk = true, double wait = 0)
        {
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var (boss, heading) = PinBoss();
                _host.LogSim($"鎖刃敲打：先打首領{(leftFirst ? "左" : "右")}側。");
                BossCast(BlowData.First(leftFirst, late).Visual);
                ScheduleAtOrNow(cast + BlowData.SecondVisual(late), () => Gesture(Boss, BlowData.Second(!leftFirst, late).Visual, heading), "鎖刃敲打第二刀");
                Play(cast, BlowData.Strikes(boss, heading, leftFirst, late));
                double first = cast + BlowData.FirstHit(late), second = cast + BlowData.SecondHit(late);
                if (!walk)
                    return;
                void Dodge() => MoveAll(slot => Spot(BlowData.Stand(boss, heading, !leftFirst, slot), 0.3f), (cast + Math.Max(1.8, wait + 1.5), first - 1.2 - (wait > 0 ? 0 : 0.75)), first + 0.05, urgent: true);
                if (wait > 0)
                    ScheduleAtOrNow(cast + wait, Dodge, "鎖刃敲打走位");
                else
                    Dodge();
                ScheduleAtOrNow(first + 0.08, () => MoveAll(slot => Spot(BlowData.Stand(boss, heading, leftFirst, slot), 0.3f), (first + 1.5, second - 1.0), second + 0.1, urgent: true), "鎖刃敲打換邊");
            }, "鎖刃敲打讀條");
            timeline.At(cast + BlowData.Length, () => FaceTank(), "首領恢復跟著坦克");
        }

        // ── 迴旋鎖刃＋八散 ──
        protected void AddSpin(SimTimeline timeline, double cast, bool left, bool late)
        {
            var spreadCast = cast + SpinData.SpreadCast(late);
            AddSpread(timeline, spreadCast, cast + SpinData.SpreadHit(late), () => AliveSlots);
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var (boss, heading) = PinBoss();
                _host.LogSim($"迴旋鎖刃：打首領{(left ? "左" : "右")}側。");
                BossCast(SpinData.Visual(left, late));
                Play(cast, new[] { SpinData.HalfStrike(boss, heading, left, late) });
                var hit = cast + SpinData.HalfHit(late);
                MoveAll(slot => Spot(SpinData.Spread(heading, left, slot), 0.25f), (cast + 1.8, hit - 1.0), cast + SpinData.SpreadHit(late) + 0.1, urgent: true);
            }, "迴旋鎖刃讀條");
            timeline.At(cast + SpinData.SpreadHit(late) + 1.5, () => FaceTank(), "首領恢復跟著坦克");
        }

        /// <summary>龍光擴散：點名的人身上各一個半徑 6 的圓，重疊的人吃到兩份就陣亡（魔法易傷）。</summary>
        protected void AddSpread(SimTimeline timeline, double cast, double hit, Func<IEnumerable<int>> pick)
        {
            var action = Define(43932, ActionArea.Circle(SpinData.SpreadRadius));
            var casters = new List<(int Target, SimActor Caster)>();
            timeline.At(cast, () =>
            {
                casters.Clear();
                if (Finished)
                    return;
                foreach (var target in pick().ToArray())
                {
                    Icon(target, SpreadMark);
                    var caster = Helper(Center);
                    caster.BeginCast(action, Scene.Party[target]);
                    casters.Add((target, caster));
                }
            }, SpreadName + "點名");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                // 疊在一起的人先記下失誤：傷害在處罰之前就算，免得被保底留住。
                Blame(AliveSlots.Where(slot => casters.Any(item => item.Target != slot && IsAlive(item.Target)
                    && Vector2.Distance(Scene.Party[slot].JudgementPosition, Scene.Party[item.Target].JudgementPosition) <= SpinData.SpreadRadius)).ToArray());
                Protean(SpreadName, casters.Where(item => IsAlive(item.Target)).ToArray()
                    .Select(item => (item.Target, BurstOn(43932, item.Target, SpinData.SpreadRadius, item.Caster))));
            }, SpreadName + "判定");
        }

        /// <summary>白光／龍光：兩位補師各一個分攤，每邊四人。</summary>
        protected void AddPairOfStacks(SimTimeline timeline, double cast, double hit, uint action)
        {
            var casters = new List<(int Target, SimActor Caster)>();
            var name = action == 43907 ? "龍光（分攤）" : "白光（分攤）";
            var definition = Define(action, ActionArea.Circle(SiegeData.StackRadius));
            timeline.At(cast, () =>
            {
                casters.Clear();
                if (Finished)
                    return;
                // 9 場都是點兩位補師；有補師倒下時改點他那一組活著的人，兩組才都有分攤〔推論〕。
                foreach (var target in new[] { 2, 3 }.Select(healer => AliveSlots.Where(slot => SiegeData.NearGroup(slot) == SiegeData.NearGroup(healer))
                    .OrderByDescending(slot => slot == healer).ThenByDescending(slot => slot).DefaultIfEmpty(-1).First()).Where(slot => slot >= 0).ToArray())
                {
                    Icon(target, StackMark);
                    var caster = Helper(Center);
                    caster.BeginCast(definition, Scene.Party[target]);
                    casters.Add((target, caster));
                }
            }, name + "點名");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                // 3 個人分還活得下來（每人約 0.75），2 個人是 1.1～1.2，沒有減傷就會倒〔FF Logs〕。
                Scene.Run(casters.Where(item => IsAlive(item.Target)).Select(item => Stack(name, definition, item.Target, 3, item.Caster, false,
                    member: slot => SiegeData.NearGroup(slot) == SiegeData.NearGroup(item.Target))).ToArray());
                var missed = AliveSlots.Where(slot => casters.All(item => Vector2.Distance(Scene.Party[slot].JudgementPosition, Scene.Party[item.Target].JudgementPosition) > SiegeData.StackRadius)).ToArray();
                // 被點名的人讀條中倒下時，那一組已經沒有分攤可以進，不算失誤。
                if (missed.Length > 0 && casters.All(item => IsAlive(item.Target)))
                {
                    // 整組都沒進分攤，是被點名的人自己沒到位，不是其他人的錯。
                    var strayed = casters.Select(item => item.Target).Where(target => AliveSlots.Count(slot => slot != target && SiegeData.NearGroup(slot) == SiegeData.NearGroup(target)) > 1
                        && AliveSlots.Where(slot => slot != target && SiegeData.NearGroup(slot) == SiegeData.NearGroup(target)).All(missed.Contains)).ToArray();
                    foreach (var target in strayed)
                        Report(MechanicError.Rule(name, new[] { target }, "被點名的人沒有到自己那一組的位置").WithAttribution(new[] { target }));
                    missed = missed.Where(slot => !strayed.Any(target => SiegeData.NearGroup(slot) == SiegeData.NearGroup(target))).ToArray();
                }
                if (missed.Length > 0 && casters.All(item => IsAlive(item.Target)))
                    Report(MechanicError.Rule(name, missed, "沒有進分攤").WithAttribution(missed));
            }, name + "判定");
        }

        // ── 甩尾突刺 ──
        protected void AddTail(SimTimeline timeline, double cast, bool late)
        {
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var (boss, heading) = PinBoss();
                BossCast(SpinData.TailVisual(late));
                Play(cast, new[] { SpinData.TailStrike(boss, heading, late) });
                var hit = cast + SpinData.TailHit(late);
                MoveAll(slot => Spot(SpinData.AwayFromTail(boss, heading, slot), 0.4f), (cast + 1, hit - 1.0), hit + 0.2, urgent: true);
            }, "甩尾突刺讀條");
            timeline.At(cast + SpinData.TailHit(late) + 1.5, () => FaceTank(), "首領恢復跟著坦克");
        }

        // ── 鎖刃下揮 ──
        /// <summary>全員分攤；護龍亂擊之後原地再炸一圈。choice 1 是 H1、2 是 H2。</summary>
        /// <param name="walk">什麼時候開始集合（起讀後的秒數）。</param>
        protected void AddCharge(SimTimeline timeline, double cast, int choice, bool late, double walk = 0.6)
        {
            var target = -1;
            var landing = Center;
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var healers = Healers();
                var wanted = choice > 0 && healers.Contains(choice + 1) ? choice + 1 : healers.Length > 0 ? healers[Random.Next(healers.Length)] : AliveSlots.DefaultIfEmpty(-1).First();
                target = wanted;
                if (target < 0)
                    return;
                PinBoss();
                Icon(target, StackMark);
                Boss.BeginCast(Silent(43947));
            }, "鎖刃下揮讀條");
            timeline.At(cast + walk, () => MoveAll(slot => Spot(Center, slot == target ? 0.2f : 1.2f), (cast + walk + 1, cast + SpinData.ChargeBoss - 0.8), cast + SpinData.ChargeHit + 0.1, urgent: true), "鎖刃下揮集合");
            timeline.At(cast + SpinData.ChargeBoss, () => Gesture(Boss, 43947), "鎖刃下揮");
            timeline.At(cast + SpinData.ChargeJump, () =>
            {
                // 原地躍起再砸下，不會移到被點名的人那裡〔FF Logs：36 次的座標〕〔實戰影片〕。
                if (target >= 0)
                    Gesture(Boss, 43948);
            }, "首領原地躍起砸下");
            var action = Define(44812, ActionArea.Circle(SpinData.ChargeRadius));
            timeline.At(cast + SpinData.ChargeHit, () =>
            {
                if (target < 0 || Finished)
                    return;
                if (!IsAlive(target))
                    target = AliveSlots.DefaultIfEmpty(-1).First();
                if (target < 0)
                    return;
                landing = Scene.Party[target].JudgementPosition;
                // 四個人分還有活下來的紀錄，再少就沒有〔FF Logs〕；三人以下算人數不足〔推論〕。
                Scene.Run(Stack("鎖刃下揮（分攤）", action, target, 4, Helper(landing), true));
                if (!late)
                    return;
                Play(cast, new[] { Strike.Circle("鎖刃下揮後的圓", 43933, SpinData.AfterCast, SpinData.AfterHit, landing, SpinData.AfterRadius) });
                ScheduleAtOrNow(cast + SpinData.ChargeHit + 0.1, () => MoveAll(slot => Spot(SpinData.LeaveCircle(landing, slot), 0.3f),
                    (cast + SpinData.AfterCast + 2, cast + SpinData.AfterHit - 1.0), cast + SpinData.AfterHit + 0.1, urgent: true), "離開鎖刃下揮的圓");
            }, "鎖刃下揮判定");
            timeline.At(cast + SpinData.ChargeHit + 1, () =>
            {
                if (late && !Finished && Boss.Entity.Hp != 0)
                    // 坦克要離開追加的圓，首領只轉向、不跟著走〔FF Logs：36 次裡大多停在原地〕。
                    Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                else
                    FaceTank();
            }, "首領恢復跟著坦克");
        }

        // ── 兩色突進＋鎖哭龍閃 ──
        protected void AddSiege(SimTimeline timeline, double cast, int start, bool redFirst, bool late)
        {
            var time = SiegeData.Of(late);
            var other = (start + 4) % 8;
            Dash(cast, start, redFirst);
            var rattle = cast + time.Rattle;
            timeline.At(rattle, () =>
            {
                Gesture(Boss, 43939);
                Play(rattle, SiegeData.Rattle(other));
            }, SiegeData.RattleName);
            foreach (var puddle in SiegeData.PuddleCasts)
                DropPuddles(timeline, 43942, rattle + puddle, SiegeData.PuddleSeconds, SiegeData.PuddleRadius);
            Dash(cast + time.Second, other, !redFirst);
            var strikes = SiegeData.Rattle(other, time.Rattle).Concat(SiegeData.Charge(start, redFirst, late)).Concat(SiegeData.Charge(other, !redFirst, late, time.Second)).ToArray();
            AddRoute(timeline, cast, slot => SiegeData.Route(start, redFirst, late, SiegeData.NearGroup(slot)), time.Second + time.Judge + 0.2, "兩色突進", _ => strikes);

            void Dash(double zero, int from, bool red)
            {
                var set = SiegeData.Actions(red, late);
                timeline.At(zero, () =>
                {
                    if (Finished)
                        return;
                    _host.LogSim(red ? "突進：紅線，先躲開直線，再進中線。" : "突進：白線，往外站。");
                    var (position, heading) = AtEdge(from);
                    PlaceBoss(position, heading);
                    Boss.BeginCast(Silent(set.Visual));
                    // 地上發光的那一條，在線衝過去之後才亮〔遊戲資料〕。
                    Helper(position, heading).CastUntargeted(Silent(set.Glow), new Vector3(position, 0), (float)heading);
                    Play(zero, SiegeData.Charge(from, red, late));
                }, "兩色突進讀條");
                timeline.At(zero + time.Boss, () =>
                {
                    var landing = (from + 4) % 8;
                    Jump(Boss, set.Visual, ArkveldArena.Edge(landing), AtEdge(landing).Heading);
                }, "首領突進");
                AddPairOfStacks(timeline, zero + time.StackCast, zero + time.Judge, set.Stack);
            }
        }

        // ── 三連突進＋擴散環 ──
        protected void AddRush(SimTimeline timeline, double cast, int start, int pattern, bool late, int facing, double leave = 0.6)
        {
            var landings = RushData.Landings(start, pattern);
            var points = new[] { ArkveldArena.Edge(start) }.Concat(landings).ToArray();
            var strikes = RushData.Strikes(start, pattern);
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                PlaceBoss(points[0], ArkveldArena.HeadingOf(points[0], points[1]));
                Boss.BeginCast(Silent(43909), omenPosition: new Vector3(points[1], 0));
                Play(cast, strikes.Where(strike => strike.Name == RushData.RingName));
            }, "三連突進讀條");
            for (var i = 0; i < landings.Length; i++)
            {
                var index = i;
                var (from, to) = (points[index], points[index + 1]);
                var dash = strikes.Single(strike => strike.Name == RushData.DashName && strike.At == RushData.DashHits[index]);
                timeline.At(cast + RushData.TelegraphCasts[index], () =>
                {
                    if (Finished)
                        return;
                    Helper(from, dash.Heading).CastUntargeted(Silent(43908), new Vector3(to, 0), (float)dash.Heading);
                    Helper(to).CastUntargeted(Silent(45110), new Vector3(to, 0), 0);
                }, "三連突進的預兆");
                timeline.At(cast + RushData.DashHits[index], () =>
                {
                    if (Finished || Boss.Entity.Hp == 0)
                        return;
                    var hit = Struck(position => dash.Hits(position));
                    Blame(hit);
                    Boss.ExecuteAt(Silent(dash.Action), new Vector3(to, 0), (float)dash.Heading, hits: Actors(hit));
                    PunishStruck(RushData.DashName, hit);
                    Slide(Boss, to, 0.4, index + 1 < landings.Length ? ArkveldArena.HeadingOf(to, points[index + 2]) : dash.Heading);
                }, RushData.DashName);
            }
            // 落地後面向八方之一，停在那裡到迴旋鎖刃打完；和坦克的位置無關〔FF Logs：27 次都是 45 度的倍數，八個方向都有〕。
            timeline.At(cast + RushData.Recenter(late), () => Jump(Boss, 43827, Center, SpinData.Facing(facing)), "首領跳回場中");
            var route = RushData.Route(Center, leave, start, pattern);
            AddRoute(timeline, cast, _ => route, RushData.End + 0.1, "三連突進");
        }

        // ── 護龍共振（塔） ──
        protected void AddTowers(SimTimeline timeline, double cast, int pattern)
        {
            var towers = TowerData.Towers(pattern);
            var casters = new SimActor[towers.Length];
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                PlaceBoss(Center, 0);
                BossCast(43919);
                for (var i = 0; i < towers.Length; i++)
                {
                    casters[i] = Helper(towers[i].Position);
                    casters[i].BeginCastUntargeted(Define(TowerData.Action(towers[i].Big), ActionArea.Circle(TowerData.Radius(towers[i].Big))), new Vector3(towers[i].Position, 0), 0);
                }
            }, "護龍共振讀條");
            foreach (var puddle in TowerData.PuddleCasts)
                DropPuddles(timeline, 43923, cast + puddle, TowerData.PuddleSeconds, TowerData.PuddleRadius);
            AddRoute(timeline, cast, slot => TowerData.Route(pattern, slot), TowerData.Judge + 0.1, "護龍共振",
                strikes: slot => TowerData.Avoid(pattern, slot), final: slot => TowerData.Soak(pattern, slot), keep: TowerData.Keep(pattern));
            // 踩小塔的人倒下時由補師補〔攻略：看到空的小塔才補〕。第二圈在第三圈放下後 0.5 秒才爆，所以之後還要再看幾次；最後一次還來得及走到。
            var covers = new Dictionary<int, int>();
            foreach (var look in new[] { 0.1, 0.6, 1.1, 1.6 })
                timeline.At(cast + TowerData.PuddleCasts[2] + look, () =>
                {
                    if (Finished)
                        return;
                    if (look == 0.1)
                        covers.Clear();
                    foreach (var tower in towers.Where(tower => !tower.Big && !IsAlive(tower.Slot) && !(covers.TryGetValue(tower.Slot, out var cover) && IsAlive(cover))))
                    {
                        var healer = TowerData.Substitute(tower.Position, slot => IsAlive(slot) && !covers.ContainsValue(slot));
                        if (healer < 0)
                            continue;
                        covers[tower.Slot] = healer;
                        Walk(healer, new[] { new Step(Now - cast, TowerData.Judge - 0.3, tower.Position) }, TowerData.Judge + 0.1, cast, final: TowerData.Soak(tower));
                    }
                }, "補師補空的小塔");
            timeline.At(cast + TowerData.Judge, () =>
            {
                if (Finished)
                    return;
                var empty = new List<int>();
                for (var i = 0; i < towers.Length; i++)
                {
                    var inside = Burst(TowerData.Action(towers[i].Big), towers[i].Position, TowerData.Radius(towers[i].Big), casters[i]);
                    if (inside.Length == 0)
                        empty.Add(i);
                    // 規則 3：大塔對非坦克是血量上限的 2.3 倍，紀錄裡 3 次有 2 次倒下，活下來的那次減傷 42% 又有護盾〔FF Logs〕。
                    var soft = towers[i].Big ? inside.Where(slot => slot > 1).ToArray() : Array.Empty<int>();
                    if (soft.Length > 0)
                        Punish(MechanicError.Rule("護龍共振的大塔", soft, "大塔要由坦克踩").WithAttribution(soft), soft, HitPenalty.Death);
                }
                ShowCrystals(pattern);
                foreach (var i in empty)
                    ScheduleAtOrNow(cast + TowerData.MissedAt, () => PunishAll("護龍共振", TowerData.Missed, new[] { towers[i].Slot }, $"有一座{(towers[i].Big ? "大" : "小")}塔沒有人踩"), "塔沒有人踩");
            }, "護龍共振判定");
        }
    }
}
