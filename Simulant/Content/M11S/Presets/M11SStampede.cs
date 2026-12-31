using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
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

namespace Simulant.Content.M11S.Presets
{
    /// <summary>繁中服分支：隕石狂奔。</summary>
    [PhaseSelectionOrder(9)]
    internal sealed class M11SStampede : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Stampede;
        public override string Name => "9 隕石狂奔";
        public override string Description => "放火圈、踩塔、拉連線，最後是二向或四向的直線分攤。\n\n" +
            "點名前補師與遠程在西側由北到南排成 H1、D3、D4、H2，其他人在首領腳下。離首領最遠的四人中有兩人會被點放火圈。\n" +
            "・被點的兩人，較北的去北邊、較南的去南邊，從沒有遮天隕石的角落附近開始貼邊放四個，再往內放兩個。\n" +
            "・其他六人在首領腳下集合，順時針繞著首領放黃圈。\n" +
            "四座塔從北邊順時針數：單人塔依序 MT、ST；雙人塔依序 D1、D2，各配一位沒被點火圈的遠程或補師（順位 H1、D3、D4、H2）。\n" +
            "塔判定後每座塔有一人連線，離場中較遠的人會被連到，所以近戰貼著首領踩。以自己的魔法陣為 12 點，往右下角拉。\n" +
            "回旋火：四向每條兩人、二向每條四人。剛被直線打到的人身上有火抗性降低，不能站最前面。\n" +
            "四向的內圈站四個斜角，二向是 D1 在西、D2 在東站最前面。攻略寫二向在南北，擊殺紀錄是東西，這裡照紀錄。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Mammoth), "遮天隕石落在", "東北與西南", "西北與東南"),
            Branch(nameof(MyMark), "融解轟擊點名", "能點我就點我", "不點我"),
            Branch(nameof(SingleTowers), "單人塔的位置", "東北、東南", "東北、西南", "東北、西北", "東南、西南", "東南、西北", "西南、西北"),
            Branch(nameof(MyMagnet), "我的塔連到哪個魔法陣", "北", "東", "南", "西"),
            Branch(nameof(Ways), "回旋火", "四向", "二向")
        };

        [SimOption] public int Mammoth { get; set; }
        [SimOption] public int MyMark { get; set; }
        [SimOption] public int SingleTowers { get; set; }
        [SimOption] public int MyMagnet { get; set; }
        [SimOption] public int Ways { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.MammothNorthEast = Fix(Mammoth, Rolled.MammothNorthEast);
            Rolled.FourWay = Fix(Ways, Rolled.FourWay);
            if (SingleTowers > 0)
                Rolled.SingleTower = Enumerable.Range(0, 4).Select(tower => M11SBranches.Pairs[SingleTowers - 1].Contains(tower)).ToArray();
        }

        private const uint AtomicFire = 0x1EBF24;
        private int[] _marked = Array.Empty<int>();
        private int[][] _towers = Array.Empty<int[]>();
        /// <summary>每座塔連到誰，-1 是沒有人。</summary>
        private int[] _stretched = Array.Empty<int>();

        protected override void Build(SimTimeline timeline)
        {
            AddOpening(timeline);
            AddAtomic(timeline);
            AddTowers(timeline);
            AddStretch(timeline);
            AddWays(timeline);
            timeline.At(T(582.1) + 0.3, ClearFires, "火圈消失");
        }

        private void AddOpening(SimTimeline timeline)
        {
            double mark = T(M11SSchedule.MammothCast), hit = T(M11SSchedule.MammothHit);
            timeline.At(T(M11SSchedule.StampedeCast), () =>
            {
                BossCast(46162);
                MoveAll(slot => Spot(MeteorData.StampedeWait(slot), 0.3f), (mark - 3, mark - 1.2), mark + 0.1);
            }, "隕石狂奔讀條");
            timeline.At(mark, () =>
            {
                if (Finished)
                    return;
                // 最遠的四人中隨機兩人〔攻略〕。
                _marked = Prefer(MyMark, AliveSlots.OrderByDescending(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Scene.Center)).Take(4)
                    .OrderBy(_ => Random.Next())).Take(2).OrderBy(slot => Scene.Party[slot].Pos.Y).ToArray();
                foreach (var slot in _marked)
                    Icon(slot, 30);
                for (var slot = 0; slot < 8; slot++)
                {
                    var order = Array.IndexOf(_marked, slot);
                    Move(slot, Spot(order < 0 ? MeteorData.Laps[0] : MeteorData.Fire(order == 0, Rolled.MammothNorthEast, 0), order < 0 ? 0.2f : 0.15f),
                        (hit - 3, hit - 1), hit + 0.05);
                }
            }, "融解轟擊點名");
            // 傷害隨距離減少；離落點 20 公尺內會很痛，用傷害降低代表〔推論〕，紀錄裡沒有人站在附近。
            AddAreas(timeline, "遮天隕石", hit, 6, Plain(46163), () => (Rolled.MammothNorthEast
                    ? new[] { new Vector2(115, 85), new Vector2(85, 115) } : new[] { new Vector2(85, 85), new Vector2(115, 115) }).Select(spot => (spot, 0d)),
                (spot, center, _) => Vector2.Distance(spot, center) <= 15);
            timeline.At(hit, () => Raidwide(46163), "遮天隕石全體傷害");
        }

        private void AddAtomic(SimTimeline timeline)
        {
            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var at = T(M11SSchedule.AtomicHits[i]);
                timeline.At(at, () =>
                {
                    if (Finished)
                        return;
                    var shots = new List<(int, int[])>();
                    foreach (var slot in _marked.Where(IsAlive).ToArray())
                    {
                        var center = Scene.Party[slot].JudgementPosition;
                        shots.Add((slot, Burst(46164, center, MeteorData.AtomicRadius)));
                        // 下一圈要離開這一圈，寬限到走得出去為止〔自訂〕。
                        AddFire("融解轟擊", AtomicFire, center, 0, 2, spot => Vector2.Distance(spot, center) <= MeteorData.AtomicRadius);
                    }
                    Protean("融解轟擊", shots);
                }, $"融解轟擊第 {i + 1} 次");
                timeline.At(at + 0.05, () =>
                {
                    for (var order = 0; order < _marked.Length; order++)
                        Move(_marked[order], index < 5 ? Spot(MeteorData.Fire(order == 0, Rolled.MammothNorthEast, index + 1), 0.12f) : Spot(MeteorData.AfterFires(order == 0), 0.4f),
                            (at + 1.2, at + 1.85), index < 5 ? T(M11SSchedule.AtomicHits[index + 1]) + 0.05 : T(M11SSchedule.ImpactHit) + 0.1, urgent: true);
                }, $"融解轟擊第 {i + 1} 次後移動");

                var cast = T(M11SSchedule.StampedeMeteor[i]);
                AddPuddles(timeline, "王者隕石", 46165, cast, 3, 6, () => AliveSlots.Except(_marked).ToArray());
                timeline.At(cast + 0.05, () =>
                {
                    foreach (var slot in Enumerable.Range(0, 8).Except(_marked))
                        Move(slot, Spot(MeteorData.Laps[index + 1], 0.12f), (cast + 1.2, cast + 1.8), index < 5 ? cast + 2.05 : T(M11SSchedule.ImpactCast) + 0.1, urgent: true);
                }, $"黃圈第 {i + 1} 圈後移動");
            }
        }

        private void AddTowers(SimTimeline timeline)
        {
            double cast = T(M11SSchedule.ImpactCast), hit = T(M11SSchedule.ImpactHit);
            // 讓每座塔從讀條到結算都使用同一個施法者。
            var towerCasters = new SimActor[4];
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                _towers = MeteorData.TowerSlots(Rolled.SingleTower, _marked, IsAlive);
                for (var tower = 0; tower < 4; tower++)
                {
                    var center = MeteorData.Towers[tower];
                    towerCasters[tower] = Helper(center);
                    towerCasters[tower].BeginCastUntargeted(Define(Rolled.SingleTower[tower] ? 46166u : 46167u, ActionArea.Circle(MeteorData.ImpactRadius)), new Vector3(center, 0));
                }
            }, "四座塔出現");
            // 最後一個黃圈還沒爆炸：塔在圈裡的人等爆炸後再進去，其他人繞開。
            var last = T(M11SSchedule.StampedeMeteor[5]) + 3;
            void Enter(bool blocked)
            {
                for (var tower = 0; tower < _towers.Length; tower++)
                    foreach (var slot in _towers[tower])
                    {
                        var spot = MeteorData.TowerSpot(tower, slot == 4 || slot == 5);
                        var inside = Vector2.Distance(spot, MeteorData.Laps[5]) < 6.3f;
                        if (inside && blocked)
                            Move(slot, Spot(MeteorData.Laps[6], 0.12f), Now + 0.3, last + 0.1, urgent: true);
                        else if (inside != blocked)
                            MoveAround(slot, spot, 0.1f, blocked ? (cast + 1.8, hit - 1.2) : (last + 1.2, hit - 0.9), T(M11SSchedule.StampedeTether) + 0.1,
                                blocked ? new[] { (MeteorData.Laps[5], 6.3f) } : new (Vector2, float)[0]);
                    }
            }
            timeline.At(cast + 0.6, () => Enter(true), "進塔");
            timeline.At(last + 0.05, () => Enter(false), "黃圈爆炸後進塔");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                var missed = new List<int>();
                for (var tower = 0; tower < 4; tower++)
                {
                    var single = Rolled.SingleTower[tower];
                    var hits = Burst(single ? 46166u : 46167u, MeteorData.Towers[tower], MeteorData.ImpactRadius, towerCasters[tower]);
                    if (hits.Length < (single ? 1 : 2))
                        missed.AddRange(_towers.Length > tower ? _towers[tower].Except(hits) : Array.Empty<int>());
                    else if (hits.Length > (single ? 1 : 2))
                        PunishStruck("轟擊（塔）", hits, detail: single ? "單人塔只能一個人" : "雙人塔只能兩個人");
                    if (single)
                        PunishStruck("轟擊（單人塔）", hits.Where(slot => slot > 1), HitPenalty.Death, "坦克以外的人踩到單人塔");
                    if (hits.Length < (single ? 1 : 2))
                        PunishAll("無減輕爆炸", 46168, missed, "塔沒有踩滿");
                }
            }, "四座塔判定");
        }

        private void AddStretch(SimTimeline timeline)
        {
            double tether = T(M11SSchedule.StampedeTether), hit = T(M11SSchedule.StampedeWrath);
            timeline.At(tether - 2, () =>
            {
                for (var magnet = 0; magnet < 4; magnet++)
                    Effect(0x12 + magnet, 0x2, 0x1);
            }, "四個魔法陣出現");
            timeline.At(tether, () =>
            {
                if (Finished)
                    return;
                // 三場都連到塔裡離場中較遠的人〔FF Logs〕；塔裡沒有人時連最近的、還沒被連的人〔推論〕。
                var taken = new List<int>();
                for (var tower = 0; tower < 4; tower++)
                {
                    var center = MeteorData.Towers[tower];
                    var pool = AliveSlots.Except(taken).ToArray();
                    if (pool.Length == 0)
                        break;
                    var inside = pool.Where(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, center) <= MeteorData.ImpactRadius + 0.5f).ToArray();
                    taken.Add(inside.Length > 0
                        ? inside.OrderByDescending(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Scene.Center)).First()
                        : pool.OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, center)).First());
                }
                _stretched = taken.ToArray();
                // 選的是自己那座塔連到哪裡，和原本連到那裡的塔互換。雙人塔連的可能是另一個人，所以看自己站在哪座塔。
                var mine = Array.IndexOf(_stretched, Self);
                if (mine < 0)
                    mine = Enumerable.Range(0, _stretched.Length).Where(tower => Vector2.Distance(Scene.Party[Self].JudgementPosition, MeteorData.Towers[tower]) <= MeteorData.ImpactRadius + 0.5f)
                        .DefaultIfEmpty(-1).First();
                if (mine >= 0)
                    FixOwn(MyMagnet, Rolled.StretchMagnet, mine);
                var free = AliveSlots.Except(_stretched).ToArray();
                for (var tower = 0; tower < _stretched.Length; tower++)
                {
                    var magnet = Rolled.StretchMagnet[tower];
                    var actor = Scene.Magnets[magnet];
                    Teleport(actor, MeteorData.Magnets[magnet], WeaponData.Heading(MeteorData.Magnets[magnet], Scene.Center));
                    // 來源要先顯示，否則會一直被重新隱藏，線跟著閃爍〔2026-12-29 遊戲日誌〕。
                    actor.EnableDraw();
                    actor.DynamicTetherTo(Scene.Party[_stretched[tower]], 57, 249, StretchEnough);
                    var corner = MeteorData.StretchCorners[magnet];
                    MoveAround(_stretched[tower], corner, 0.3f, (hit - 4, hit - 1.2), hit + 0.05, FireCircles());
                }
                PlaceInner(free, (tether + 1, tether + 3), hit + 0.1);
            }, "連線");
            timeline.At(hit, () =>
            {
                foreach (var actor in Scene.Magnets)
                {
                    actor.CancelTether();
                    actor.Conceal();
                }
                for (var magnet = 0; magnet < 4; magnet++)
                    Effect(0x12 + magnet, 0x8, 0x4);
                if (Finished)
                    return;
                var shots = new List<(int Target, int[] Hit)>();
                var near = new List<int>();
                for (var tower = 0; tower < _stretched.Length; tower++)
                {
                    var slot = _stretched[tower];
                    if (!IsAlive(slot))
                        continue;
                    var from = MeteorData.Magnets[Rolled.StretchMagnet[tower]];
                    var position = Scene.Party[slot].JudgementPosition;
                    var struck = Beam(46169, from, WeaponData.Heading(from, position), 60, 10);
                    shots.Add((slot, struck));
                    if (Vector2.Distance(from, position) < StretchEnough)
                        near.Add(slot);
                    foreach (var member in struck.Where(IsAlive))
                        Scene.Party[member].SetStatus(FireResistanceDown, 6.96f, 0, Boss);
                }
                var wrong = shots.SelectMany(shot => shot.Hit.Where(slot => slot != shot.Target))
                    .Concat(near).ToArray();
                PunishStruck("王者隕石震", wrong, detail: "連線不夠長，或被別人的直線打到");
            }, "連線直線判定");
        }

        // 變色的距離沒有資料。三場拉到 40 到 46 公尺都是夠長的傷害，這裡用 38〔推論〕。
        private const float StretchEnough = 38;
        private (Vector2, float)[] FireCircles() => Enumerable.Range(0, 6).SelectMany(index => new[] { true, false }
            .Select(north => (MeteorData.Fire(north, Rolled.MammothNorthEast, index), MeteorData.AtomicRadius + 0.5f))).ToArray();

        /// <summary>沒連線的四人：D1 西、D2 東，另外兩人依南北。</summary>
        private int[] InnerOrder(int[] free)
        {
            var rest = free.Where(slot => slot != 4 && slot != 5).OrderBy(slot => Scene.Party[slot].Pos.Y).ToList();
            int Take(int wanted)
            {
                if (free.Contains(wanted))
                    return wanted;
                if (rest.Count == 0)
                    return -1;
                var other = rest[0];
                rest.RemoveAt(0);
                return other;
            }
            int first = Take(4), second = Take(5);
            return new[] { first, second, rest.Count > 0 ? rest[0] : -1, rest.Count > 1 ? rest[1] : -1 };
        }

        private void PlaceInner(int[] free, (double, double) arrive, double hold)
        {
            var order = InnerOrder(free);
            for (var i = 0; i < 4; i++)
                if (order[i] >= 0)
                    Move(order[i], Spot(MeteorData.Inner[i], 0.15f), arrive, hold, urgent: true);
        }

        private void AddWays(SimTimeline timeline)
        {
            double cast = T(M11SSchedule.WayCast), wrath = T(M11SSchedule.StampedeWrath), hit = T(M11SSchedule.WayHit);
            var four = Rolled.FourWay;
            timeline.At(cast, () => BossCast(four ? 46170u : 47037u), four ? "四向回旋火讀條" : "二向回旋火讀條");
            timeline.At(wrath + 0.1, () =>
            {
                if (Finished)
                    return;
                var inner = InnerOrder(AliveSlots.Except(_stretched).ToArray());
                for (var i = 0; i < 4; i++)
                    if (inner[i] >= 0)
                        Move(inner[i], Spot(four ? MeteorData.FourWayInner[i] : MeteorData.TwoWayInner[i], 0.1f), (wrath + 0.8, wrath + 1.8), hit + 0.1, urgent: true);
                for (var tower = 0; tower < _stretched.Length; tower++)
                {
                    // 每個角落各有一人，回到自己那個方向，站在內圈的人後面。
                    var corner = MeteorData.StretchCorners[Rolled.StretchMagnet[tower]];
                    MoveAround(_stretched[tower], four ? MeteorData.FourWayOuter(corner) : MeteorData.TwoWayOuter(corner), 0.15f, (hit - 2, hit - 1), hit + 0.1, FireCircles());
                }
            }, "回旋火站位");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in ByDistance(AliveSlots, Boss.Pos).Take(four ? 4 : 2).ToArray())
                {
                    if (!IsAlive(slot))
                        continue;
                    var struck = ByDistance(Beam(four ? 46171u : 47038u, Boss.Pos, WeaponData.Heading(Boss.Pos, Scene.Party[slot].JudgementPosition), 60, 6), Boss.Pos);
                    // 二向正常是四人；少一人時傷害提高但還撐得住〔推論〕。
                    if (RequireShare(four ? "四向回旋火" : "二向回旋火", struck, four ? 2 : 3) && struck.Length > 0)
                        FrontOfLine(four ? "四向回旋火" : "二向回旋火", struck[0], 0); // 這一招給的是魔法易傷，不是火抗性降低〔FF Logs〕。
                }
            }, "回旋火判定");
        }
    }
}
