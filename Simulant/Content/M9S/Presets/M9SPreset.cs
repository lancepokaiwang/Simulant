using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M9S.Presets
{
    /// <summary>
    /// 繁中服分支：第一層各預設共用的場地、滿足層數與重複出現的機制。
    /// 時間取自〔FF Logs〕，技能編號與範圍取自〔BossMod〕。站位照〔攻略：MMW〕，攻略沒有寫的標〔自訂〕。
    /// </summary>
    internal abstract class M9SPreset : HeavyweightPreset<Scene>
    {
        protected const string SourceNote = "時間取自國際服擊殺紀錄，技能範圍取自 BossMod。站位照 MMW 攻略。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override Scene CreateScene(Simulant.Simulation.Runtime.SimEntityManager entities) => new Scene(_host, entities);
        public sealed override int TerritoryId => Scene.Territory;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => M9SArena.Center;
        protected override uint BossNameId => Scene.BossNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnBoss(ready, PullStart);

        protected static readonly Vector2 Center = M9SArena.Center;
        private M9SPreset Top => (M9SPreset)Root;

        // ── 依輸出扣血與首領傷害 ──
        protected sealed override CombatData Combat => M9SCombat.Data;
        protected sealed override DamageCurve BossCurve => M9SCombatData.Boss;
        protected sealed override IReadOnlyDictionary<ushort, uint> DamageOverTime => M9SCombat.DamageOverTime;
        protected sealed override AfflictionTable Afflictions => M9SCombat.Afflictions;

        protected sealed override void BossDefeated()
        {
            _host.LogSim("首領被擊倒。");
            Boss.StopCasting();
            Boss.SetTargetable(false);
            Boss.TakeDamage(uint.MaxValue);
            Victory();
        }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(ActionDef action)
        {
            if (!Finished)
                Boss.Cast(action);
        }

        /// <summary>沒有踩塔造成的全體傷害與持續傷害。</summary>
        protected void TowerExplosion(uint action)
        {
            Raidwide(action);
            foreach (var slot in AliveSlots)
                Scene.Party[slot].SetStatus(M9SCombat.Burn, M9SCombat.BurnSeconds, 0, Boss);
        }

        // ── 蝙蝠與棺材機：由最上層生成一次，各段共用 ──
        protected virtual bool NeedsBats => false;
        protected virtual bool NeedsCoffin => false;
        protected virtual bool NeedsFlails => false;
        protected virtual bool NeedsCells => false;
        private readonly SimActor[] _bats = new SimActor[BatPatternData.BatCount];
        private readonly SimActor[] _flails = new SimActor[2];
        private readonly SimActor[] _smallSaws = new SimActor[2];
        private readonly SimActor[] _cells = new SimActor[CellData.Sets * CellData.PerSet];
        private SimActor _coffin, _doornail;
        protected SimActor[] Bats => Top._bats;
        /// <summary>
        /// 收走爆炸過的蝙蝠，換一隻新的放在場外待命。紀錄中每次用的都是新生成的蝙蝠〔FF Logs〕；
        /// 沿用爆炸過的那一隻，之後再出現時會看不到（爆炸動作把模型藏起來是〔推論〕）。
        /// </summary>
        protected void RenewBat(int index)
        {
            var bats = Bats;
            var old = bats[index];
            FadeAway(old, () =>
            {
                old.StopMoving();
                old.Despawn();
                Scene.SpawnBat(actor => bats[index] = actor);
            });
        }

        /// <summary>蝙蝠繞圈時的狀態，數值依圈數不同〔BossMod〕。</summary>
        protected const ushort BatOrbitStatus = 1957;

        /// <summary>蝙蝠落到定位並播現身動作（show/mon_sp001）〔BossMod〕。</summary>
        protected void LandBat(int index, Vector2 position, double heading)
        {
            var bat = Bats[index];
            if (Finished || !bat.IsActive)
                return;
            Teleport(bat, position, heading);
            Reveal(bat, 0x11D1);
        }

        protected SimActor Coffinmaker => Top._coffin;
        protected SimActor[] FlailActors => Top._flails;
        protected SimActor[] SmallSaws => Top._smallSaws;
        protected SimActor Doornail => Top._doornail;
        protected SimActor[] Cells => Top._cells;

        protected sealed override void PrepareAdditionalActors(Action ready)
        {
            var spawns = new List<Action<Action>>();
            if (NeedsBats)
                AddGroup(_bats, (_, done) => Scene.SpawnBat(done));
            if (NeedsCoffin)
                spawns.Add(done => Scene.SpawnCoffinmaker(actor => { _coffin = actor; done(); }));
            if (NeedsFlails)
            {
                AddGroup(_flails, (_, done) => Scene.SpawnFlail(done));
                AddGroup(_smallSaws, (_, done) => Scene.SpawnSmallSaw(done));
                spawns.Add(done => Scene.SpawnDoornail(actor => { _doornail = actor; done(); }));
            }
            if (NeedsCells)
                AddGroup(_cells, (index, done) => Scene.SpawnCell(index % CellData.PerSet, done));

            if (spawns.Count == 0)
            {
                ready();
                return;
            }
            var actorReady = Simulant.Simulation.SimScene.WhenAllActorsReady(spawns.Count, ready);
            foreach (var spawn in spawns)
                spawn(actorReady);

            void AddGroup(SimActor[] actors, Action<int, Action<SimActor>> spawn)
            {
                for (var i = 0; i < actors.Length; i++)
                {
                    var index = i;
                    spawns.Add(done => spawn(index, actor => { actors[index] = actor; done(); }));
                }
            }
        }

        // ── 場地 ──
        private M9SArenaShape _shape = M9SArenaShape.Square;
        protected M9SArenaShape Shape => Top._shape;
        protected override bool InArena(Vector2 position, float margin) => M9SArena.Contains(position, Shape, margin);

        protected override bool Falls(Vector2 position) => M9SArena.Falls(position, Shape);

        // 0x01～0x08 連枷、0x09～0x0C 四條電鋸、0x0D 與 0x0E 大電鋸、0x0F 場地變窄的預兆、0x11 棺材機的傷害地板、0x12 起是鐵釘。0x00 與 0x10 是場地形狀，不動。
        protected sealed override (ushort Play, ushort Save)? MarkOff(uint slot, ushort state)
        {
            if (slot >= CoffinData.FirstSawSlot && slot < CoffinData.FirstSawSlot + CoffinData.LaneX.Length)
                return CoffinData.SawOffAfterLastRound;
            if (slot == 0x0D)
                return (0x10, 0x4);
            return slot != 0x00 && slot != 0x10 ? ((ushort)0x8, (ushort)0x4) : ((ushort, ushort)?)null;
        }

        /// <summary>改變場地：播放場地效果，並從現在起用新的範圍判斷摔落。</summary>
        protected void SetShape(M9SArenaShape shape)
        {
            var previous = Shape;
            if (previous == shape)
                return;
            MarkArenaChanged();
            Top._shape = shape;
            Scene.EntityManager.HazardsChanged();
            // 電鋸那一段會場變暗：變窄時換成天氣 105，恢復方形時換回 2〔遊戲資料〕〔實戰影片〕。
            if (shape == M9SArenaShape.Narrow || shape == M9SArenaShape.Square)
                ChangeSky(shape == M9SArenaShape.Narrow ? (byte)105 : (byte)2);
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
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（{(commentator ? "解說員" : "首領")}）");
            if (commentator)
                ShowDialogue(row, Commentator);
            else
                ShowDialogue(row, Boss);
        }

        // ── 滿足 ──
        private const ushort SatietyStatus = 4727;
        private int _satiety;
        private bool _overSatisfied;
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

        /// <summary>第三次群體殺戮命中後，滿足變成過度滿足；打到這裡的兩場都是〔FF Logs〕。</summary>
        protected void OverSatisfy()
        {
            Boss.RemoveStatus(SatietyStatus);
            Boss.SetStatus(4728, 9999, 0, Boss);
            Top._overSatisfied = true;
        }

        /// <summary>首領越滿足打得越痛。持續傷害與小怪的招式不變。</summary>
        protected sealed override double DamageTaken(int slot, uint action, double fraction, bool periodic)
            => periodic || M9SCombat.FromAdds.Contains(action) ? fraction : fraction * M9SSchedule.SatietyDamage(Satiety, Top._overSatisfied);

        // ── 重複出現的機制（時間是該段的秒數）──
        // 沒有機制時圍著首領的位置〔自訂〕。
        protected static readonly Vector2[] NeutralSpots =
        {
            new Vector2(100, 94), new Vector2(100, 106), new Vector2(97, 109), new Vector2(103, 109),
            new Vector2(95, 101), new Vector2(105, 101), new Vector2(94, 107), new Vector2(106, 107)
        };

        protected override SimPosition InitialPartyPosition(int slot) => Spot(NeutralSpots[slot], 1);
        protected override Vector2? PullPosition => new Vector2(100, 90);
        protected override (double From, double To)[] RootedWindows => M9SSchedule.Rooted;
        protected sealed override IReadOnlyList<(double At, int Boss, ushort Status, ushort? Param)> BossAuras => M9SSchedule.Auras;

        // 兩位坦克在北側，MT 左（西）ST 右（東），其他人在南側〔攻略：MMW，座標由速覽圖量出〕；三場紀錄的站法相同〔FF Logs〕。
        private static readonly Vector2[] BusterSpots = { new Vector2(93, 94), new Vector2(107, 94), new Vector2(100, 106) };
        private static readonly Vector2[] LargeBusterSpots = { new Vector2(88.5f, 89), new Vector2(111.5f, 89), new Vector2(100, 106) };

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
                BossCast(Plain(45914));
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

        /// <summary>殘暴之雨：連續多次的分攤，次數隨滿足層數增加。隨機點一名補師，全員在場中集合〔攻略：MMW〕。</summary>
        protected void AddBrutalRain(SimTimeline timeline, double cast, double firstHit, double settle = BossLocks.Usual)
        {
            var action = Define(45955, ActionArea.Circle(6));
            var target = -1;
            timeline.At(cast, () =>
            {
                BossCast(Plain(45917));
                var alive = AliveSlots.ToArray();
                if (alive.Length == 0)
                    return;
                // 兩位補師都陣亡時點其他人〔自訂〕。
                var healers = alive.Where(slot => slot == 2 || slot == 3).DefaultIfEmpty(alive[0]).ToArray();
                target = healers[Random.Next(healers.Length)];
                Icon(target, 305);
                var hits = M9SSchedule.RainHits(Satiety);
                var end = firstHit + (hits - 1) * M9SSchedule.RainInterval;
                // 不管點到誰，隊友都到場中；本人被點名時要自己過去。
                MoveAll(_ => Spot(Center, 1), (cast + 1.2, firstHit - 1), end + 0.3, urgent: true);
                for (var i = 0; i < hits; i++)
                {
                    var first = i == 0;
                    var last = i == hits - 1;
                    ScheduleAtOrNow(firstHit + i * M9SSchedule.RainInterval, () =>
                    {
                        // 被點名的人中途陣亡時改以另一個活著的人為中心〔自訂〕，分攤不會消失。
                        if (!IsAlive(target))
                            target = AliveSlots.DefaultIfEmpty(target).First();
                        Scene.Run(Stack("殘暴之雨", action, target, 6, Helper(Center), first));
                        // 打幾下看飽食度，首領到最後一下之後約 2 秒才動〔FF Logs：10 次，多在 1.6～2.8 秒〕。
                        HoldBoss(Boss, last ? settle : BossLocks.Usual);
                    }, "殘暴之雨判定");
                }
            }, "殘暴之雨讀條");
        }

        /// <summary>淒厲尖嘯：全體傷害，同時讓場地變窄或恢復成正方形。</summary>
        protected void AddScreech(SimTimeline timeline, double cast, double hit, bool narrow)
        {
            timeline.At(cast, () =>
            {
                BossCast(Plain(45875));
                if (!narrow)
                    return;
                MarkArenaChanged();
                Scene.PlayMapEffect(0x0F, 2, 1);
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (cast + 1.5, cast + 4), hit + 0.5);
            }, "淒厲尖嘯讀條");
            timeline.At(hit, () =>
            {
                Raidwide(45926);
                SetShape(narrow ? M9SArenaShape.Narrow : M9SArenaShape.Square);
            }, narrow ? "淒厲尖嘯，場地變窄" : "淒厲尖嘯，場地恢復");
        }

        /// <summary>群體殺戮：全體傷害，首領增加 4 層滿足。</summary>
        protected void AddMassSlaughter(SimTimeline timeline, double cast, double hit, bool clears = false)
        {
            timeline.At(cast, () =>
            {
                BossCast(Plain(45886));
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (cast + 1, cast + 4), hit);
            }, "群體殺戮讀條");
            timeline.At(hit, () => Raidwide(45933), "群體殺戮");
            if (clears)
            {
                // 第三次群體殺戮不加層，首領的滿足反而消失〔FF Logs：兩場〕。
                timeline.At(hit + 0.3, () =>
                {
                    Boss.RemoveStatus(SatietyStatus, Boss);
                    Top._satiety = 0;
                }, "首領的滿足消失");
                return;
            }
            for (var i = 0; i < M9SSchedule.MassSlaughterSatiety; i++)
                timeline.At(hit + 0.1 + i * 0.3, () => AddSatiety(1), "首領增加滿足");
        }

        /// <summary>終曲：全體傷害，場地變成圓形，緊接著粉碎脈衝。滿足 8 層以上時用另一組技能編號。</summary>
        protected void AddFinale(SimTimeline timeline, double cast, double hit, double pulse, int circles)
        {
            var large = false;
            timeline.At(cast, () =>
            {
                large = LargeAttacks;
                BossCast(Plain(large ? 45889u : 45888u));
                // 場地會變成圓形，先離開四個角落。
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (cast + 1.5, cast + 4.5), pulse + 0.3);
            }, "終曲讀條");
            timeline.At(hit, () =>
            {
                Raidwide(large ? 45936u : 45935u);
                SetShape(M9SArenaShape.Circle);
            }, "終曲，場地變圓形");
            AddPulse(timeline, pulse, circles);
        }

        /// <summary>貪渴：全體傷害，圓形場地恢復成正方形。</summary>
        protected void AddThirst(SimTimeline timeline, double cast, double hit)
        {
            timeline.At(cast, () =>
            {
                BossCast(Plain(45892));
                MoveAll(slot => Spot(NeutralSpots[slot], 1), (cast + 1, cast + 4), hit);
            }, "貪渴讀條");
            timeline.At(hit, () =>
            {
                Raidwide(45938);
                SetShape(M9SArenaShape.Square);
            }, "貪渴，場地恢復方形");
        }

        /// <summary>
        /// 血腥抓撓：八個 30 度的扇形同時打，每下轉 22.5 度，共五下。
        /// spot 傳回每個人在第幾下抓撓要站的位置。
        /// </summary>
        protected void AddScratch(SimTimeline timeline, double cast, bool shifted, Func<int, int, Vector2> spot)
        {
            var area = ActionArea.Cone(DeathmatchData.ConeLength, DeathmatchData.ConeAngle);
            var casters = new SimActor[DeathmatchData.Cones];
            timeline.At(cast, () =>
            {
                BossCast(Plain(45988));
                for (var cone = 0; cone < casters.Length; cone++)
                {
                    casters[cone] = Helper(Center, Heading(0, cone));
                    casters[cone].BeginCast(Define(45989, area), heading: (float)Heading(0, cone));
                }
            }, "血腥抓撓讀條");
            timeline.At(cast + 0.9, () => MoveAll(slot => Spot(spot(slot, 0), 0.3f), (cast + 1.5, cast + DeathmatchData.HitAt(0) - 1),
                cast + DeathmatchData.HitAt(0) + 0.1), "血腥抓撓第一下的位置");

            for (var i = 0; i < DeathmatchData.Scratches; i++)
            {
                var index = i;
                var hit = cast + DeathmatchData.HitAt(index);
                if (index > 0)
                {
                    timeline.At(hit - 0.67, () => Boss.Execute(Plain(45990), hits: Array.Empty<SimActor>()), "血腥抓撓動作");
                    // 上一下打完馬上換到下一個空隙。
                    timeline.At(cast + DeathmatchData.HitAt(index - 1) + 0.12, () => MoveAll(slot => Spot(spot(slot, index), 0.3f),
                        hit - 0.4, hit + 0.1, urgent: true), "血腥抓撓換位");
                }
                timeline.At(hit, () =>
                {
                    var action = Define(index == 0 ? 45989u : 45991u, area);
                    Scene.Run(Enumerable.Range(0, DeathmatchData.Cones).Select(cone =>
                    {
                        var heading = Heading(index, cone);
                        var caster = index == 0 ? casters[cone] : Helper(Center, heading);
                        // 紀錄中帶著傷害降低再被抓到的人沒有陣亡〔FF Logs：兩場共 3 人〕。
                        return Dodge("血腥抓撓", action, Center, (float)heading, caster, HitPenalty.RepeatableDamageDown);
                    }).ToArray());
                }, "血腥抓撓判定");
            }

            double Heading(int index, int cone) => Math.PI - (DeathmatchData.ConeOffset(index, shifted) + cone * 45) * Math.PI / 180;
        }

        /// <summary>
        /// 粉碎脈衝：隨機地面出現延遲爆炸的圓，躲開就好〔攻略：MMW〕。前兩次 6 個，之後 8 個〔FF Logs：三場〕。
        /// 圓不會互相重疊是看〔實戰影片〕兩次的畫面，位置沒有紀錄，隨機放是〔推論〕。
        /// </summary>
        protected void AddPulse(SimTimeline timeline, double cast, int count)
        {
            var action = Define(45939, ActionArea.Circle(PulseData.Radius));
            var hit = cast + M9SSchedule.PulseDelay;
            var circles = Array.Empty<(Vector2 Position, SimActor Caster)>();
            timeline.At(cast, () =>
            {
                circles = PulseData.Place(count, Random).Select(position =>
                {
                    var caster = Helper(position);
                    caster.BeginCast(action);
                    return (position, caster);
                }).ToArray();
                var places = circles.Select(circle => circle.Position).ToArray();
                // 沒有被蓋到的人不用動，其他人就近躲開。
                foreach (var slot in AliveSlots)
                    if (PulseData.SafeSpot(Scene.Party[slot].Pos, places) is Vector2 safe)
                        Move(slot, Spot(safe, 0.2f), (cast + 1.2, hit - 0.8), hit + 0.1, urgent: true);
            }, "粉碎脈衝讀條");
            timeline.At(hit, () =>
            {
                foreach (var (position, caster) in circles)
                    Scene.Run(Dodge("粉碎脈衝", action, position, 0, caster));
            }, "粉碎脈衝判定");
        }

        protected static ComboBoxOption<int> HalfMoonOption(string property, string label = "半月斬")
            => Branch(property, label, "先打首領左側", "先打首領右側");

        protected static ComboBoxOption<int> ScratchOption(string property, string label)
            => Branch(property, label, "第一下打在八方之間", "第一下打在八方");

        /// <summary>
        /// 半月斬：先後打首領左右兩邊。被打到的人附加傷害降低，首領每打到一個人增加一層滿足。
        /// </summary>
        /// <param name="spot">首領指定的位置與面向；null 代表從目前的位置朝著第一仇恨出招。</param>
        /// <param name="saws">第一批電鋸的車道；沒有電鋸時為 null。只用來決定隊友站哪裡，電鋸本身另外判定。</param>
        protected void AddHalfMoon(SimTimeline timeline, double cast, (Vector2 Position, double Heading)? spot, bool leftFirst, int[] saws)
        {
            var first = cast + M9SSchedule.HalfMoonFirst;
            var second = cast + M9SSchedule.HalfMoonSecond;
            timeline.At(cast, () =>
            {
                var (boss, heading) = spot ?? BossStance();
                PlaceBoss(boss, heading);
                var large = LargeAttacks;
                _host.LogSim($"半月斬：先打首領{(leftFirst ? "左" : "右")}側{(large ? "，大範圍" : string.Empty)}。");
                BossCast(Plain(CoffinData.CleaveCast(leftFirst, large)));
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
                    action.OmenDelay = firstCut ? CoffinData.OmenDelay : CoffinData.SecondCutOmenDelay;
                    var name = firstCut ? "半月斬第一刀" : "半月斬第二刀";
                    var caster = Helper(origin, direction);
                    caster.BeginCast(action, heading: (float)direction);
                    ScheduleAtOrNow(firstCut ? first : second, () => Scene.Run(Dodge(name, action, origin, (float)direction, caster,
                        onHit: result => AddSatiety(result.Participants.Count))), name + "判定");
                }
            }, "半月斬讀條");
            if (spot == null)
                timeline.At(second + 1, () => FaceTank(), "首領恢復跟著坦克");
        }
    }
}
