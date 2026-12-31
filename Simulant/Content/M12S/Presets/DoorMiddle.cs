using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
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

namespace Simulant.Content.M12S.Presets
{
    /// <summary>繁中服分支：細胞附身・中期（二運，蛇圈與八座塔）。</summary>
    [PhaseSelectionOrder(3)]
    internal sealed class DoorMiddle : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Middle;
        public override string Name => "門神 3 細胞附身・中期";
        public override string Description => "每人拿到 α 或 β，加上 1 到 4 的順位；同號的 α 與 β 是一對，會依序連線。\n\n" +
            "・場地上依序落下四個圈，留下場地塔 1、2（內場）與 3、4（外場）。\n" +
            "・首領在場中繞成蛇圈，把所有人吸進去止步。蛇圈只有一個缺口，每 5 秒逆時針轉 90°；轉的時候不要貼著蛇身。\n" +
            "・連線出現後 α 從缺口跑出去、β 往缺口的反方向拉，拉斷的瞬間 β 腳下會留下連線塔。六秒內沒拉斷會受罰。\n" +
            "・塔 1、2、3、4 依序由順位 3、4、1、2 踩，場地塔給 α、連線塔給 β；每座只能一個人。\n" +
            "・α1、α2 出去後貼著蛇圈順時針繞到外場的塔；逆時針那一邊是下一對連線的出口。\n" +
            "・β1、β3 處理完在塔附近等，下一次缺口就在那裡；β2、β4 再下一次出去。最後蛇圈會絞殺裡面的人。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(MyCell), "我的細胞", "α", "β"),
            Branch(nameof(MyOrder), "我的順位", "1", "2", "3", "4"),
            Branch(nameof(FirstTower), "第一座塔的位置", "東南", "東北", "西北", "西南"),
            Branch(nameof(Gap), "蛇圈一開始的缺口", "南", "東", "北", "西")
        };

        [SimOption] public int MyCell { get; set; }
        [SimOption] public int MyOrder { get; set; }
        [SimOption] public int FirstTower { get; set; }
        [SimOption] public int Gap { get; set; }

        // 依順位（0～3）的隊員。
        private int[] _alpha, _beta;
        private readonly HashSet<int> _scraped = new HashSet<int>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.AlphaSupport = FixMine(MyCell, Rolled.AlphaSupport);
            Trade(MyOrder, Self < 4 ? Rolled.SupportOrder : Rolled.DpsOrder, Self % 4, MyOrder);
            Rolled.TowerType = Fix(FirstTower, Rolled.TowerType);
            Rolled.StartGap = Fix(Gap, Rolled.StartGap);
            int[] Members(bool support, int[] order) => Enumerable.Range(1, 4).Select(number => Array.IndexOf(order, number) + (support ? 0 : 4)).ToArray();
            int[] supports = Members(true, Rolled.SupportOrder), dps = Members(false, Rolled.DpsOrder);
            _alpha = Rolled.AlphaSupport ? supports : dps;
            _beta = Rolled.AlphaSupport ? dps : supports;
        }

        private Vector2[] Towers => DoorData.FieldTowers[Rolled.TowerType];

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(DoorSchedule.MiddleCast), () => BossCast(48830), "細胞附身・中期讀條");
            timeline.At(T(DoorSchedule.MiddleStatus), GiveStatuses, "附加 α、β 與順位");
            var pull = T(DoorSchedule.CoilPull);
            timeline.At(T(DoorSchedule.MiddleStatus) + 1, () => MoveAll(slot => Spot(DoorData.Center, 0.3f),
                (T(DoorSchedule.MiddlePuddles[0]) - 1.5, T(DoorSchedule.MiddlePuddles[0]) + 1.5), pull + 0.1), "場中集合");
            for (var i = 0; i < 4; i++)
            {
                var tower = i;
                AddAreas(timeline, $"細胞落地（塔 {i + 1}）", T(DoorSchedule.MiddlePuddles[i]) + DoorSchedule.PuddleCast, DoorSchedule.PuddleCast,
                    Define(46262, ActionArea.Circle(DoorData.PuddleRadius)), () => new[] { (Towers[tower], 0d) },
                    (spot, center, _) => Vector2.Distance(spot, center) <= DoorData.PuddleRadius, HitPenalty.DamageDown);
                timeline.At(T(DoorSchedule.MiddlePuddles[i]) + DoorSchedule.PuddleCast + 0.3, () => Vessel(tower, Towers[tower]), $"場地塔 {i + 1} 出現");
                AddTower(timeline, tower);
                AddPair(timeline, tower);
            }
            AddCoil(timeline);
            AddSplatter(timeline, 47556, DoorSchedule.MiddleSplatter);
            timeline.At(T(DoorSchedule.DragonArmsGrow), () => BossGesture(46283), "長出兩條龍臂");
        }

        private void GiveStatuses()
        {
            if (Finished)
                return;
            ushort[] numbers = { 3004, 3005, 3006, 3451 };
            for (var i = 0; i < 4; i++)
                foreach (var (slot, status) in new[] { (_alpha[i], (ushort)4752), (_beta[i], (ushort)4754) })
                    if (IsAlive(slot))
                    {
                        Scene.Party[slot].SetStatus(status, 26 + i * 5, 0, Boss);
                        // 順位沒有倒數，和細胞同時消失〔FF Logs〕。
                        int holder = slot, number = numbers[i];
                        Scene.Party[holder].SetStatus((ushort)number, 0, 0, Boss);
                        Scheduler.ScheduleAfter(26 + i * 5, () =>
                        {
                            if (IsAlive(holder))
                                Scene.Party[holder].RemoveStatus((ushort)number, Boss);
                        }, "順位消失");
                    }
            _host.LogSim($"細胞附身・中期：α 依順位 {string.Join("、", _alpha.Select(slot => Roles[slot]))}；β {string.Join("、", _beta.Select(slot => Roles[slot]))}。");
        }

        private void Vessel(int index, Vector2 place)
        {
            if (Finished)
                return;
            var vessel = Scene.Vessels[index];
            Teleport(vessel, place);
            Reveal(vessel, 0x2488);
        }

        // ── 蛇圈 ──

        // 地圖效果 0x02 起是缺口在北、東北、東……的牆，0x0A 是沒有缺口的牆〔BossMod〕。
        private static int WallOf(int gap) => 2 + new[] { 4, 2, 0, 6 }[gap % 4];

        private void AddCoil(SimTimeline timeline)
        {
            var start = Rolled.StartGap;
            var wall = 0x0A;
            void ChangeWall(int next)
            {
                if (wall != 0x0A || next != 0x0A)
                    Effect(wall, 0x4, 0x4);
                wall = next;
                if (next > 0)
                    Effect(next, 0x1, 0x1);
            }

            timeline.At(T(DoorSchedule.CoilCast), () => BossCast(new[] { 46267u, 46264u, 46266u, 46265u }[start]), "殘暴拘束讀條");
            timeline.At(T(DoorSchedule.CoilPull), () =>
            {
                if (Finished)
                    return;
                Raidless();
                foreach (var slot in AliveSlots.ToArray())
                {
                    var actor = Scene.Party[slot];
                    var distance = Vector2.Distance(actor.Pos, DoorData.Center);
                    if (distance > 1)
                        SimKnockback.Resolve(Scheduler, new[] { actor }, KnockbackEffect.Directional((float)HeadingOf(actor.Pos, DoorData.Center), distance - 0.5f, 0.6f),
                            ignoreImmunity: true, name: "吸到場中");
                    Bind(slot, 5, 0.7);
                }
                wall = 0x0A;
                Effect(wall, 0x1, 0x1);
            }, "吸到場中並止步");
            // 蛇圈裡的人沒事做也要留在場中，不能自己走去碰蛇身。
            timeline.At(T(DoorSchedule.CoilPull) + 0.2, () => MoveAll(slot => Spot(DoorData.Center, 0.6f), (T(DoorSchedule.CoilPull) + 0.5, T(DoorSchedule.CoilPull) + 2), T(DoorSchedule.Slough[6])), "留在場中");
            timeline.At(T(DoorSchedule.CoilPull) + 1.7, () =>
            {
                if (!Finished)
                    Slide(Boss, DoorData.Center, 0.6, DoorData.GapHeading(start));
            }, "首領到場中繞成蛇圈");
            // 第一次蛻鱗時場中有一個讀條 3 秒的演出〔FF Logs〕。
            timeline.At(T(DoorSchedule.Slough[0]), () =>
            {
                if (!Finished)
                    Helper(DoorData.Center).Cast(Silent(46273));
            }, "場中的演出");
            for (var i = 0; i < DoorSchedule.Slough.Length; i++)
            {
                var gap = start + i + 1;
                var at = T(DoorSchedule.Slough[i]);
                timeline.At(at, () =>
                {
                    _scraped.Clear();
                    BossGesture(46268);
                }, $"蛻鱗第 {i + 1} 次");
                foreach (var delay in DoorSchedule.SloughHits)
                    timeline.At(at + delay, () =>
                    {
                        if (Finished)
                            return;
                        var hit = Struck(spot => Vector2.Distance(spot, DoorData.Center) >= DoorData.CoilInner && Vector2.Distance(spot, DoorData.Center) <= DoorData.CoilOuter);
                        Helper(DoorData.Center).ExecuteUntargeted(Define(46398, ActionArea.Donut(DoorData.CoilInner, DoorData.CoilOuter)), hits: hit.Select(slot => Scene.Party[slot]).ToArray());
                        // 同一次蛻鱗的兩下只罰一次：紀錄裡被連續打到的人只有一個傷害降低〔FF Logs〕。
                        PunishStruck("蛻鱗", hit.Where(_scraped.Add).ToArray(), HitPenalty.DamageDown, "碰到蛇身");
                    }, $"蛻鱗第 {i + 1} 次判定");
                timeline.At(at + 0.6, () =>
                {
                    if (!Finished)
                        Boss.FaceNetwork((float)DoorData.GapHeading(gap));
                }, "缺口轉向");
                timeline.At(at + 1.1, () => ChangeWall(WallOf(gap)), "蛇圈的牆換邊");
            }
            SimActor coil = null;
            timeline.At(T(DoorSchedule.Constrictor), () =>
            {
                if (Finished)
                    return;
                BossGesture(46272);
                coil = Helper(DoorData.Center);
                coil.BeginCastUntargeted(Define(46274, ActionArea.Circle(DoorData.ConstrictorRadius)), new Vector3(DoorData.Center, 0));
            }, "巨蟒絞纏讀條");
            timeline.At(T(DoorSchedule.Constrictor) + 1, () =>
            {
                if (Finished)
                    return;
                var hit = Burst(46274, DoorData.Center, DoorData.ConstrictorRadius, coil);
                if (hit.Length > 0)
                    Say(5);
                PunishStruck("巨蟒絞纏", hit, HitPenalty.Death, "留在蛇圈裡");
                ChangeWall(0);
            }, "巨蟒絞纏判定");
            timeline.At(T(DoorSchedule.Constrictor) + 4, () =>
            {
                if (!Finished)
                    Slide(Boss, DoorData.BossSpot, 0.6, 0);
            }, "首領回到北邊");

            // 處理完的 β1、β3 從第六次蛻鱗後的缺口出去，β2、β4 從第七次之後的缺口出去；缺口剛好轉到各自那座塔的位置〔攻略〕MMW。
            double sixth = T(DoorSchedule.Slough[5]) + 1.15, seventh = T(DoorSchedule.Slough[6]) + 1.15;
            timeline.At(sixth, () =>
            {
                foreach (var number in new[] { 0, 2 })
                    LeaveCoil(_beta[number], start + 6);
            }, "β1、β3 出蛇圈");
            timeline.At(seventh, () =>
            {
                foreach (var number in new[] { 1, 3 })
                    LeaveCoil(_beta[number], start + 7);
            }, "β2、β4 出蛇圈");

            void LeaveCoil(int slot, int gap)
            {
                if (!IsAlive(slot))
                    return;
                // 塔不在缺口那一側時（練習者拉錯方向），先走到缺口前面再出去。
                var before = DoorData.Center + Toward(DoorData.GapHeading(gap)) * 6;
                MoveVia(slot, DoorData.AlphaOut(gap), 0.3f, Vector2.Distance(Scene.Party[slot].Pos, before) > 4 ? new[] { before } : Array.Empty<Vector2>(),
                    (Now + 1.8, Now + 2.8), T(DoorSchedule.Constrictor) + 1.2);
            }
        }

        private void Raidless() => Helper(DoorData.Center).Execute(Silent(46194));

        // ── 連線 ──

        private void AddPair(SimTimeline timeline, int pair)
        {
            var at = T(DoorSchedule.MiddleTether[pair]);
            var gap = DoorData.GapOfPair(Rolled.StartGap, pair);
            timeline.At(at, () =>
            {
                if (Finished)
                    return;
                int alpha = _alpha[pair], beta = _beta[pair];
                var gone = false;
                void Leave()
                {
                    if (gone)
                        return;
                    gone = true;
                    WalkOutside(pair, gap);
                }
                Connect(alpha, beta, 4753, 4755, DoorData.MiddleBreak, () =>
                {
                    Move(alpha, Spot(DoorData.AlphaOut(gap), 0.15f), (at + 2.2, at + 3.2), T(DoorSchedule.Constrictor) + 1.2, urgent: true);
                    Move(beta, Spot(DoorData.BetaPull(gap), 0.15f), (at + 1, at + 1.8), at + 8, urgent: true);
                }, () =>
                {
                    LeaveTower(pair, gap);
                    Scheduler.ScheduleAfter(0.2, Leave, $"α{pair + 1} 沿蛇圈外側走");
                });
                // 對方一直沒拉斷也不能丟下外場的塔：六秒的罰打完就去踩〔自訂〕。
                if (pair < 2)
                    Scheduler.ScheduleAfter(DoorSchedule.TetherLimit + 0.2, Leave, $"α{pair + 1} 沒拉斷也去踩外場的塔");
            }, $"第 {pair + 1} 對連線");
        }

        private void WalkOutside(int pair, int gap)
        {
            var slot = _alpha[pair];
            if (Finished || !IsAlive(slot))
                return;
            // α1、α2 去踩外場的塔；α3、α4 停在自己的出口〔攻略〕MMW。拉斷時人還在蛇圈的缺口裡，先走到圈外再繞。
            var tower = pair < 2;
            var exit = DoorData.AlphaOut(gap);
            var spot = tower ? Towers[pair + 2] : exit;
            var until = T(DoorSchedule.Constrictor) + 1.2;
            var path = tower ? new[] { exit }.Concat(DoorData.OuterPath(exit, spot)).ToArray() : Array.Empty<Vector2>();
            MoveVia(slot, spot, 0.2f, path, (Now + 1, tower ? T(DoorSchedule.FieldTower[pair + 2]) - 1 : Now + 9), until);
        }

        private void LeaveTower(int pair, int gap)
        {
            var beta = _beta[pair];
            // 有人陣亡時沒有拉線，塔放在原本要拉過去的位置，免得落在大家集合的場中〔自訂〕。
            var place = IsAlive(_alpha[pair]) && IsAlive(beta) ? Scene.Party[beta].Pos : DoorData.BetaPull(gap);
            var hit = Now + DoorSchedule.TetherTowerDelay;
            var stepper = _beta[DoorData.TowerOrder(pair) - 1];
            Scheduler.ScheduleAfter(0.3, () => Vessel(4 + pair, place), $"連線塔 {pair + 1} 出現");
            Scheduler.ScheduleAfter(0.5, () =>
            {
                if (Finished)
                    return;
                // 在場中停到下一件事；提早放開，坦克與近戰會去追首領，走進下一對連線的爆炸範圍。
                // β3、β4 之後沒有塔要踩，在塔旁靠場中的地方等缺口轉過來〔攻略〕MMW。
                var rest = pair < 2 ? DoorData.Center : DoorData.Center + Toward(DoorData.GapHeading(gap) + Math.PI) * 3;
                Move(beta, Spot(rest, pair < 2 ? 0.8f : 0.2f), (Now + 1, Now + 2), Math.Max(hit + 3, T(DoorSchedule.Slough[6])), urgent: true);
                // 塔落在場中附近時，要踩的人以外都先讓開。
                var away = DoorData.Center - place;
                if (away.Length() < DoorData.TowerRadius + 1.5f)
                {
                    var aside = place + (away.Length() > 0.5f ? Vector2.Normalize(away) : Toward(DoorData.GapHeading(gap) + Math.PI)) * (DoorData.TowerRadius + 1.5f);
                    foreach (var slot in AliveSlots.Where(slot => slot != stepper && Vector2.Distance(Scene.Party[slot].Pos, DoorData.Center) < DoorData.CoilInner).ToArray())
                        Move(slot, Spot(aside, 0.4f), (Now + 0.8, hit - 0.9), hit + 0.1, urgent: true);
                }
                Move(stepper, Spot(place, 0.2f), (Now + 1, hit - 0.9), hit + 0.1, urgent: true);
            }, $"踩連線塔 {pair + 1}");
            Scheduler.ScheduleAfter(DoorSchedule.TetherTowerDelay - 3, () =>
            {
                if (!Finished)
                    Scene.Vessels[4 + pair].BeginCastUntargeted(Define(46259, ActionArea.Circle(DoorData.TowerRadius)), new Vector3(place, 0));
            }, $"連線塔 {pair + 1} 讀條");
            Scheduler.ScheduleAfter(DoorSchedule.TetherTowerDelay, () =>
            {
                ResolveTower($"連線塔 {pair + 1}", 4 + pair, 46259, place, stepper);
                // β3、β4 踩完回場中，接著要拉線；β1、β2 處理完了，留在原地等缺口轉過來〔攻略〕MMW。
                Move(stepper, Spot(pair < 2 ? DoorData.Center : place, pair < 2 ? 0.6f : 0.3f), (Now + 1, Now + 2), Math.Max(Now + 8, T(DoorSchedule.Slough[6]) + 1.1), urgent: true);
            }, $"連線塔 {pair + 1} 判定");
        }

        // ── 塔 ──

        private void AddTower(SimTimeline timeline, int tower)
        {
            var hit = T(DoorSchedule.FieldTower[tower]);
            var slot = _alpha[DoorData.TowerOrder(tower) - 1];
            if (tower < 2)
            {
                // 止步結束就到塔的邊緣等〔攻略〕MMW。
                timeline.At(T(DoorSchedule.CoilPull) + 5.9, () => Move(slot, Spot(Vector2.Lerp(DoorData.Center, Towers[tower], 0.4f), 0.2f),
                    (T(DoorSchedule.CoilPull) + 6.5, T(DoorSchedule.CoilPull) + 8), hit - 4.7), $"α{tower + 3} 在場地塔 {tower + 1} 旁等");
                timeline.At(hit - 4.8, () => Move(slot, Spot(Towers[tower], 0.2f), (hit - 3.5, hit - 1.5), hit + 0.1), $"α{tower + 3} 踩場地塔 {tower + 1}");
                timeline.At(hit + 0.15, () => Move(slot, Spot(DoorData.Center, 0.6f), (hit + 1, hit + 2.5), hit + 5, urgent: true), $"α{tower + 3} 回場中等連線");
            }
            timeline.At(hit - 3, () =>
            {
                if (!Finished)
                    Scene.Vessels[tower].BeginCastUntargeted(Define(46263, ActionArea.Circle(DoorData.TowerRadius)), new Vector3(Towers[tower], 0));
            }, $"場地塔 {tower + 1} 讀條");
            timeline.At(hit, () => ResolveTower($"場地塔 {tower + 1}", tower, 46263, Towers[tower], slot), $"場地塔 {tower + 1} 判定");
        }

        /// <summary>每座塔剛好一個人；沒人踩是全體爆炸，踩到的人吃 25 秒毒易傷，再踩第二座會陣亡。</summary>
        private void ResolveTower(string name, int vessel, uint action, Vector2 place, int owner)
        {
            if (Finished)
                return;
            var hit = Burst(action, place, DoorData.TowerRadius, Scene.Vessels[vessel]);
            // 出招動作會自己收起肉塊並播爆開特效，太早收走特效會被切斷〔遊戲資料：hide/mon_sp030〕。
            Scheduler.ScheduleAfter(2.5, () => Scene.Vessels[vessel].Conceal(), name + "消失");
            if (hit.Length == 0)
            {
                PunishAll(name, 46258, new[] { owner }, "沒有人踩塔");
                return;
            }
            if (hit.Length > 1)
                PunishStruck(name, hit.Where(slot => slot != owner || !hit.Contains(owner)), HitPenalty.DamageDown, "塔裡超過一個人");
            foreach (var slot in hit)
                Poison(name, slot, 25);
        }
    }
}
