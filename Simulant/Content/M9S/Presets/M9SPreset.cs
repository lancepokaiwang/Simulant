using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Presets
{
    /// <summary>
    /// 繁中服分支：第一層各預設共用的場地、滿足層數與重複出現的機制。
    /// 時間取自〔FF Logs〕，技能編號與範圍取自〔BossMod〕。站位暫用〔BossMod〕（toxic）的安排與〔自訂〕，還不是 MMW 打法。
    /// </summary>
    internal abstract class M9SPreset : HeavyweightPreset<Scene>
    {
        protected const string SourceNote = "時間取自一場國際服擊殺紀錄，技能範圍取自 BossMod。站位還不是 MMW 打法。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override Scene CreateScene(Simulant.Simulation.Runtime.SimEntityManager entities) => new Scene(_host, entities);
        public sealed override int TerritoryId => Scene.Territory;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => M9SArena.Center;
        protected override uint BossNameId => Scene.BossNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnBoss(ready);

        protected static readonly Vector2 Center = M9SArena.Center;
        private M9SPreset Top => (M9SPreset)Root;

        // ── 蝙蝠與棺材機：由最上層生成一次，各段共用 ──
        protected virtual bool NeedsBats => false;
        protected virtual bool NeedsCoffin => false;
        private readonly SimActor[] _bats = new SimActor[BatPatternData.BatCount];
        private SimActor _coffin;
        protected SimActor[] Bats => Top._bats;
        protected SimActor Coffinmaker => Top._coffin;

        protected sealed override void PrepareAdditionalActors(Action ready)
        {
            var count = (NeedsBats ? _bats.Length : 0) + (NeedsCoffin ? 1 : 0);
            if (count == 0)
            {
                ready();
                return;
            }

            var actorReady = Simulant.Simulation.SimScene.WhenAllActorsReady(count, ready);
            for (var i = 0; NeedsBats && i < _bats.Length; i++)
            {
                var index = i;
                Scene.SpawnBat(actor =>
                {
                    _bats[index] = actor;
                    actorReady();
                });
            }
            if (NeedsCoffin)
                Scene.SpawnCoffinmaker(actor =>
                {
                    _coffin = actor;
                    actorReady();
                });
        }

        // ── 場地 ──
        private M9SArenaShape _shape = M9SArenaShape.Square;
        protected M9SArenaShape Shape => Top._shape;
        protected override bool InArena(Vector2 position, float margin) => M9SArena.Contains(position, Shape, margin);

        protected override bool Falls(Vector2 position) => M9SArena.Falls(position, Shape);

        /// <summary>改變場地：播放場地效果，並從現在起用新的範圍判斷摔落。</summary>
        protected void SetShape(M9SArenaShape shape)
        {
            var previous = Shape;
            if (previous == shape)
                return;
            MarkArenaChanged();
            Top._shape = shape;
            switch (shape)
            {
                case M9SArenaShape.Narrow:
                    Scene.PlayMapEffect(0x0F, 8, 4);
                    Scene.PlayMapEffect(0x00, 2, 1);
                    break;
                case M9SArenaShape.Coffin1:
                    Scene.PlayMapEffect(0x11, 2, 1);
                    break;
                case M9SArenaShape.Coffin2:
                    Scene.PlayMapEffect(0x11, 0x20, 0x10);
                    break;
                case M9SArenaShape.Coffin3:
                    Scene.PlayMapEffect(0x11, 0x80, 0x40);
                    break;
                case M9SArenaShape.Circle:
                    Scene.PlayMapEffect(0x10, 2, 1);
                    break;
                case M9SArenaShape.Square:
                    // 棺材機的傷害地板在第二次淒厲尖嘯時一起關掉〔FF Logs：隊員從那時才往北走〕。
                    if (previous >= M9SArenaShape.Coffin1 && previous <= M9SArenaShape.Coffin3)
                        Scene.PlayMapEffect(0x11, 8, 4);
                    Scene.PlayMapEffect(previous == M9SArenaShape.Circle ? 0x10u : 0x00u, 8, 4);
                    break;
            }
        }

        // ── 臺詞 ──
        // 解說員 Metem，不在場上，只用名稱編號。
        private static readonly Simulant.Simulation.Runtime.EntityDef Commentator = new Simulant.Simulation.Runtime.EntityDef(0, 13066, 100);

        protected void Say(uint row, bool commentator)
        {
            _host.LogSim($"臺詞 {row}（{(commentator ? "解說員" : "首領")}）");
            if (commentator)
                ShowDialogue(row, Commentator);
            else
                ShowDialogue(row, Boss);
        }

        // ── 滿足 ──
        private const ushort SatietyStatus = 4727;
        private int _satiety;
        protected int Satiety => Top._satiety;
        protected bool LargeAttacks => Satiety >= M9SSchedule.LargeSatiety;

        protected void AddSatiety(int amount)
        {
            var next = Math.Min(M9SSchedule.MaxSatiety, Top._satiety + amount);
            if (next == Top._satiety)
                return;
            Boss.AdjustStatusStacks(SatietyStatus, next - Top._satiety, null, Boss);
            Top._satiety = next;
        }

        // ── 重複出現的機制（時間是該段的秒數）──
        protected static readonly Vector2[] NeutralSpots =
        {
            new Vector2(100, 94), new Vector2(100, 106), new Vector2(97, 109), new Vector2(103, 109),
            new Vector2(95, 101), new Vector2(105, 101), new Vector2(94, 107), new Vector2(106, 107)
        };

        protected override SimPosition InitialPartyPosition(int slot) => Spot(NeutralSpots[slot], 1);

        private static readonly Vector2[] BusterSpots = { new Vector2(100, 90), new Vector2(100, 111), new Vector2(90, 100) };
        private static readonly Vector2[] LargeBusterSpots = { new Vector2(110, 86), new Vector2(110, 114), new Vector2(86, 100) };

        /// <summary>硬核：仇恨前兩名各吃一個範圍死刑，滿足 8 層以上時半徑從 6 變 15。</summary>
        protected void AddHardcore(SimTimeline timeline, double cast, double hit)
        {
            var targets = Array.Empty<int>();
            var casters = new SimActor[2];
            var action = default(ActionDef);
            var large = false;
            timeline.At(cast, () =>
            {
                large = LargeAttacks;
                action = Define(large ? 45952u : 45951u, ActionArea.Circle(large ? 15 : 6));
                Boss.Cast(new ActionDef(45914));
                targets = EnmityOrder().Take(2).ToArray();
                for (var i = 0; i < targets.Length; i++)
                {
                    Icon(targets[i], 468);
                    casters[i] = Helper(Center);
                    casters[i].BeginCast(action, Scene.Party[targets[i]]);
                }
                var spots = large ? LargeBusterSpots : BusterSpots;
                // 坦克被點名時站固定的位置；點到其他人時補上空著的位置，不能留在人群裡。
                var places = Enumerable.Repeat(2, 8).ToArray();
                foreach (var tank in targets.Where(slot => slot < 2))
                    places[tank] = tank;
                foreach (var other in targets.Where(slot => slot > 1))
                    places[other] = Enumerable.Range(0, 2).First(place => !places.Contains(place));
                MoveAll(slot => Spot(spots[places[slot]], places[slot] < 2 ? 0.6f : 1), (cast + 1.5, hit - 0.8), hit + 0.2);
            }, "硬核讀條");
            timeline.At(hit, () =>
            {
                // 兩個範圍同時判定，前一個造成的陣亡不會讓後一個消失。
                Scene.Run(targets.Select((target, i) =>
                {
                    var check = Spread($"硬核（{Roles[target]}）", action, target, casters[i], HitPenalty.Death);
                    // 規則 3：非坦克吃到坦克死刑直接死亡。等範圍判定完才處罰，旁邊的人才會一起判定。
                    check.Resolved = _ =>
                    {
                        if (target <= 1 || !IsAlive(target))
                            return;
                        Punish(MechanicError.Rule("硬核", new[] { target }, "仇恨在非坦克身上，吃到坦克死刑").WithAttribution(new[] { target }),
                            new[] { target }, HitPenalty.Death);
                    };
                    return check;
                }).ToArray());
            }, "硬核判定");
        }

        /// <summary>殘暴之雨：連續多次的分攤，次數隨滿足層數增加。點名對象是隨機的〔推論〕。</summary>
        protected void AddBrutalRain(SimTimeline timeline, double cast, double firstHit, Vector2 gather)
        {
            var action = Define(45955, ActionArea.Circle(6));
            var target = -1;
            timeline.At(cast, () =>
            {
                Boss.Cast(new ActionDef(45917));
                var alive = AliveSlots.ToArray();
                if (alive.Length == 0)
                    return;
                target = alive[Random.Next(alive.Length)];
                Icon(target, 305);
                var hits = M9SSchedule.RainHits(Satiety);
                var end = firstHit + (hits - 1) * M9SSchedule.RainInterval;
                // 不管點到誰，隊友都到固定的集合點；本人被點名時要自己過去。
                MoveAll(_ => Spot(gather, 1), (cast + 1.2, firstHit - 1), end + 0.3, urgent: true);
                for (var i = 0; i < hits; i++)
                {
                    var first = i == 0;
                    ScheduleAtOrNow(firstHit + i * M9SSchedule.RainInterval, () =>
                    {
                        // 被點名的人中途陣亡時改以另一個活著的人為中心〔自訂〕，分攤不會消失。
                        if (!IsAlive(target))
                            target = AliveSlots.DefaultIfEmpty(target).First();
                        Scene.Run(Stack("殘暴之雨", action, target, 6, Helper(Center), first));
                    }, "殘暴之雨判定");
                }
            }, "殘暴之雨讀條");
        }

        /// <summary>粉碎脈衝：所有人腳下各一個圓，起讀時決定位置。對象是全員〔推論〕。</summary>
        protected void AddPulse(SimTimeline timeline, double cast, Vector2 gather)
        {
            var action = Define(45939, ActionArea.Circle(5));
            var hit = cast + M9SSchedule.PulseDelay;
            var circles = Array.Empty<(Vector2 Position, SimActor Caster)>();
            timeline.At(cast, () =>
            {
                circles = AliveSlots.Select(slot =>
                {
                    var position = Scene.Party[slot].Pos;
                    var caster = Helper(position);
                    caster.BeginCast(action);
                    return (position, caster);
                }).ToArray();
                bool Safe(Vector2 position, float margin)
                    => InArena(position, 1.2f) && circles.All(circle => Vector2.Distance(position, circle.Position) >= 5 + margin);
                var spot = SafeSpotFinder.Nearest(gather, Center, M9SArena.HalfSize, position => Safe(position, 1.5f))
                    ?? SafeSpotFinder.Nearest(gather, Center, M9SArena.HalfSize, position => Safe(position, 0.5f));
                if (spot is Vector2 safe)
                    MoveAll(_ => Spot(safe), (cast + 1.2, hit - 0.6), hit + 0.1, urgent: true);
            }, "粉碎脈衝讀條");
            timeline.At(hit, () =>
            {
                foreach (var (position, caster) in circles)
                    Scene.Run(Dodge("粉碎脈衝", action, position, 0, caster));
            }, "粉碎脈衝判定");
        }

        /// <summary>
        /// 半月斬：先後打首領左右兩邊。被打到的人附加傷害降低，首領每打到一個人增加一層滿足。
        /// </summary>
        /// <param name="saws">第一批電鋸的車道；沒有電鋸時為 null。只用來決定隊友站哪裡，電鋸本身另外判定。</param>
        protected void AddHalfMoon(SimTimeline timeline, double cast, Vector2 boss, double heading, bool leftFirst, int[] saws)
        {
            var first = cast + M9SSchedule.HalfMoonFirst;
            var second = cast + M9SSchedule.HalfMoonSecond;
            timeline.At(cast, () =>
            {
                PlaceBoss(boss, heading);
                var large = LargeAttacks;
                _host.LogSim($"半月斬：先打首領{(leftFirst ? "左" : "右")}側{(large ? "，大範圍" : string.Empty)}。");
                Boss.Cast(new ActionDef(CoffinData.CleaveCast(leftFirst, large)));
                Cut(true);
                Cut(false);

                var shape = Shape;
                var near = shape == M9SArenaShape.Square || shape == M9SArenaShape.Circle ? new Vector2(100, 105) : new Vector2(100, 114);
                var spots = CoffinData.Solve(near, shape, boss, heading, leftFirst, large, saws);
                if (spots is ValueTuple<Vector2, Vector2> found)
                {
                    MoveAll(_ => Spot(found.Item1), (cast + 1.5, first - 0.8), first + 0.1, urgent: true);
                    ScheduleAtOrNow(first + 0.2, () => MoveAll(_ => Spot(found.Item2), second - 0.3, second + 0.1, urgent: true), "半月斬換邊");
                }
                else
                    _host.LogWarning("半月斬：找不到兩刀都安全的位置，隊友留在原地。");

                void Cut(bool firstCut)
                {
                    var direction = CoffinData.CleaveHeading(heading, leftFirst, firstCut);
                    var origin = CoffinData.CleaveOrigin(boss, direction, large);
                    var radius = CoffinData.HalfMoonRadius + (large ? CoffinData.LargeOverlap : 0);
                    var action = Define(CoffinData.CleaveAction(leftFirst, firstCut, large), ActionArea.Cone(radius, 180));
                    var name = firstCut ? "半月斬第一刀" : "半月斬第二刀";
                    var caster = Helper(origin, direction);
                    caster.BeginCast(action, heading: (float)direction);
                    ScheduleAtOrNow(firstCut ? first : second, () => Scene.Run(Dodge(name, action, origin, (float)direction, caster,
                        onHit: result => AddSatiety(result.Participants.Count))), name + "判定");
                }
            }, "半月斬讀條");
        }
    }
}
