using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Entity;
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
    /// <summary>
    /// 繁中服分支：第四層門神（林德布魯姆）各預設共用的場地、臺詞、普攻與全體攻擊。
    /// 時間與站位來源見 DoorSchedule 與 DoorData。
    /// </summary>
    internal abstract partial class DoorPreset : HeavyweightPreset<DoorScene>
    {
        protected const string SourceNote = "時間取自國際服擊殺紀錄，技能範圍取自 BossMod，站位照 MMW 攻略。只有國際服（或繁中服更新 7.4 之後）能執行。";

        protected override DoorScene CreateScene(SimEntityManager entities) => new DoorScene(_host, entities);
        public sealed override int TerritoryId => Simulant.Content.M12S.Scene.Territory;
        public override WaymarkLayout Waymarks => DoorScene.Waymarks;
        public override DateTime LastUpdated => new DateTime(2026, 12, 27);
        protected override Vector2 ArenaCenter => DoorData.Center;
        protected override uint BossNameId => DoorScene.BossNameId;
        protected override void SpawnBoss(Action<SimActor> ready) => Scene.SpawnBoss(ready);
        protected sealed override void PrepareAdditionalActors(Action ready) => Scene.SpawnAdditional(SimScene.WhenAllActorsReady(DoorScene.AdditionalActors, ready));
        // 末期開始時場地是十字或 X，只有場中兩種形狀都站得住。
        protected override SimPosition InitialPartyPosition(int slot) => Section == DoorSection.Final ? Spot(DoorData.Center, 1.5f) : Spot(DoorData.Center + new Vector2((slot % 4 - 1.5f) * 2.5f, slot < 4 ? 0 : 3), 0.6f);
        private DoorPreset Top => (DoorPreset)Root;

        // ── 場地 ──

        private DoorArena _arena;
        protected DoorArena Arena => Top._arena;

        // 走出邊緣或踩進洞會摔落是〔推論〕（攻略與紀錄都沒有）。
        protected override bool InArena(Vector2 position, float margin) => Top._lordFloor ? LordData.Contains(LordArena.Circle, position, margin) : DoorData.Contains(Arena, position, margin);

        /// <summary>地圖效果 0 的狀態取自〔BossMod〕與場地檔案的動畫名稱。</summary>
        protected void ChangeArena(DoorArena arena)
        {
            if (Finished)
                return;
            var previous = Top._arena;
            Top._arena = arena;
            switch (arena)
            {
                case DoorArena.CardinalPlatforms: Effect(0x00, 0x2, 0x1); break;
                case DoorArena.DiagonalPlatforms: Effect(0x00, 0x200, 0x100); break;
                case DoorArena.Cross: Effect(0x00, 0x20, 0x10); break;
                case DoorArena.Saltire: Effect(0x00, 0x800, 0x400); break;
                default:
                    if (previous == DoorArena.Saltire || previous == DoorArena.DiagonalPlatforms)
                        Effect(0x00, 0x1000, 0x4);
                    else
                        Effect(0x00, 0x8, 0x4);
                    break;
            }
        }

        protected void Effect(int index, ushort play, ushort save)
        {
            if (Finished)
                return;
            MarkArenaChanged();
            Scene.PlayMapEffect((uint)index, play, save);
            // 蛇圈的牆：記下還立著的，門神提早倒下時要收掉。
            if (index >= 0x02 && index <= 0x0A)
            {
                Top._walls.Remove(index);
                if (save == 0x1)
                    Top._walls.Add(index);
            }
        }

        private readonly HashSet<int> _walls = new HashSet<int>();

        // ── 依輸出扣血與首領傷害 ──

        protected sealed override CombatData Combat => DoorCombat.Data;
        protected sealed override IReadOnlyDictionary<ushort, uint> DamageOverTime => DoorCombat.DamageOverTime;
        protected sealed override AfflictionTable Afflictions => DoorCombat.Afflictions;

        /// <summary>
        /// 蛇與蛇頭鑽出來後停在各自的待機姿勢，到離場或咬下為止；首領潛入地下後停在地下的姿勢，到鑽回來為止〔遊戲資料：下一招的起手姿勢是 idle_sp_1 到 3〕。
        /// 4、5、6、7 依序是 idle_sp_1、2、3、4，31 是 idle_sp_5。
        /// 首領自己還有四組：極餓伸展伸出手臂到收回（1）、殘暴拘束盤起到巨蟒絞纏（2）、拆掉手臂到長出新的（4）、致命災變準備到結束（5）。
        /// 這幾組的下一招大多寫一般的起手姿勢或空白，看不出要停在哪裡，是比對動作首尾和待機姿勢的骨架得到的〔遊戲資料〕，盤起另外對過〔實戰影片〕：每次蛻鱗之間都維持盤起。
        /// </summary>
        private static readonly Dictionary<uint, (byte State, double After)> DoorPoses = new Dictionary<uint, (byte, double)>
        {
            [46234] = (4, 8.7), [46240] = (4, 0.4), [46235] = (5, 8.7), [46241] = (5, 0.4), [46242] = (6, 0.4), [48649] = (6, 2.4),
            [46185] = (4, 2.4), [46264] = (5, 5.2), [46265] = (5, 5.2), [46266] = (5, 5.2), [46267] = (5, 5.2), [47044] = (31, 2.4),
            [46275] = (7, 3.0), [46276] = (7, 3.0), [46277] = (7, 3.0), [46278] = (7, 3.0), [47553] = (7, 3.0), [47554] = (7, 3.0), [47555] = (7, 3.0), [47556] = (7, 3.0)
        };
        private static readonly HashSet<uint> DoorPoseEnders = new HashSet<uint>
        {
            46953, 46954, 46447, 46448, 46449, 46201, 46190, 46269, 46270, 46271, 46272, 47045, 46279, 46280, 46281, 46282, 46283, 46284, 46285, 46286,
            46393
        };
        protected sealed override IReadOnlyDictionary<uint, (byte State, double After)> PosesAfter => DoorPoses;
        protected sealed override ISet<uint> PoseEnders => DoorPoseEnders;
        protected sealed override IReadOnlyList<(double At, int Boss, byte Parts)> BossParts => DoorSchedule.Arms;
        protected sealed override DamageCurve BossCurve => DoorCombatData.Boss;

        protected sealed override void BossDefeated()
        {
            DefeatBoss();
        }

        // ── 段落 ──

        private DoorBranches _branches;
        /// <summary>這一輪的隨機結果，整個流程共用一份。</summary>
        protected DoorBranches Rolled => Top._branches;

        internal abstract DoorSection Section { get; }

        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - DoorSchedule.StartOf(Section);

        protected override double CombatStart => DoorSchedule.StartOf(Section);

        protected abstract void Build(SimTimeline timeline);

        protected override void PrepareExercise()
        {
            if (Embedded)
                return;
            _branches = DoorBranches.Roll(Random);
            _arena = DoorArena.Full;
        }

        protected static ComboBoxOption<int> PurpleOption(string property) => Branch(property, "紫球在哪一邊", "西邊", "東邊");
        protected static ComboBoxOption<int> OrbOption(string property) => Branch(property, "綠球與紫球的左右", "每輪東西各一顆", "有兩輪是兩顆同一邊");
        /// <summary>照選的條件重抽，直到符合為止；沒有選就不多抽。</summary>
        protected void FixOrbs(int index, int purple, int layout)
        {
            bool Fits(MortalOrb[] orbs) => (purple == 0 || orbs.First(orb => orb.Purple).West == (purple == 1)) && (layout == 0 || orbs.Any(orb => orb.Second) == (layout == 2));
            while (!Fits(Rolled.Orbs[index]))
                Rolled.Orbs[index] = DoorBranches.RollOrbs(Random);
        }

        protected override void SchedulePrelude()
        {
            if (IsReplaySeek)
                return;
            // 場地在 StartSection 才變成十字或 X；在那之前坦克與近戰就會往首領走，先留在場中，變化時才不會站在洞上。
            if (Section == DoorSection.Final)
                MoveAll(slot => Spot(DoorData.Center, 1.5f), (Now, Now + 0.5), Now + 5, urgent: true);
            ScheduleAtOrNow(-3, StartSection, "準備首領");
        }

        protected void StartSection()
        {
            // 門神會同時打第一與第二仇恨。
            SetOpeningEnmity();
            PlaceBoss(DoorData.BossSpot, 0);
            // 四運的場地沿用三運的結果。
            if (Section != DoorSection.Final)
                return;
            ChangeArena(Rolled.CardinalSafe ? DoorArena.Cross : DoorArena.Saltire);
            // 首領站的位置在 X 場地是缺口，坦克與近戰追過去會摔下去；第一圈之前先留在場中。
            MoveAll(slot => Spot(DoorData.Center, 1.5f), (Now + 0.5, Now + 2), T(DoorSchedule.FinalPuddles[0]));
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            double from = DoorSchedule.StartOf(Section), to = DoorSchedule.EndOf(Section);
            bool Mine(double at) => at >= from && at < to;
            foreach (var (at, row) in DoorSchedule.Dialogue.Where(line => Mine(line.At)))
                timeline.At(T(at), () => Say(row), "臺詞");
            // 普攻同時打第一與第二仇恨〔攻略〕〔FF Logs〕。
            foreach (var at in DoorSchedule.Autos.Where(Mine))
                timeline.At(T(at), () =>
                {
                    if (Boss.Entity.Hp > 0)
                        AutoAttack(46291, count: 2);
                }, "普攻");
            foreach (var at in DoorSchedule.Fixer.Where(Mine))
                AddRaidwide(timeline, "補天之手", 46295, T(at), T(at) + DoorSchedule.FixerDelay);
            Build(timeline);
            if (!Embedded)
                timeline.At(T(to), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>首領讀條。首領倒下後、清場前的幾秒不再出招。</summary>
        protected void BossCast(uint action)
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Boss.Cast(Silent(action));
        }

        /// <summary>首領的瞬發演出。</summary>
        protected void BossGesture(uint action)
        {
            if (!Finished && Boss.Entity.Hp > 0)
                Boss.ExecuteUntargeted(Plain(action), hits: Array.Empty<SimActor>());
        }

        // 解說員 Metem，不在場上，只用名稱編號。這一層的臺詞全部是解說員說的。
        private static readonly EntityDef Commentator = new EntityDef(0, 13066, 100);

        protected void Say(uint row)
        {
            if (Finished)
                return;
            _host.LogSim($"臺詞 {row}（解說員）");
            ShowDialogue(row, Commentator);
        }

        // ── 常用 ──

        protected const ushort MagicVulnerability = 2941, PoisonDown = 3935, BindStatus = 2518, BossPose = 3913;

        /// <summary>毒屬性耐性降低：身上已經有的時候再吃就陣亡（規則 2）。</summary>
        protected void Poison(string name, int slot, float seconds)
        {
            if (Finished || !IsAlive(slot))
                return;
            var actor = Scene.Party[slot];
            if (actor.HasStatus(new StatusDef(PoisonDown)) && !Invulnerable(slot))
            {
                Punish(MechanicError.Rule(name, new[] { slot }, "身上還有毒屬性耐性降低").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.Death);
                return;
            }
            actor.SetStatus(PoisonDown, seconds, 0, Boss);
        }

        /// <summary>一組人各自分散、另一組四人分攤，同一刻判定：分散組不能碰到別人，分攤至少要 <paramref name="minimum"/> 人。</summary>
        protected void SpreadAndStack(string name, uint spread, uint stack, IEnumerable<int> spreaders, int stackTarget, int minimum)
        {
            if (Finished)
                return;
            // 先出分攤：人數照命中當下算，這一刻倒下的人也算一份。
            var spreading = spreaders.Where(IsAlive).ToArray();
            var shared = IsAlive(stackTarget) ? BurstOn(stack, stackTarget, DoorData.SpreadRadius) : null;
            var shots = spreading.Where(IsAlive).Select(slot => (slot, BurstOn(spread, slot, DoorData.SpreadRadius))).ToArray();
            Protean(name + "（分散）", shots);
            if (shared == null)
                return;
            PunishStruck(name + "（分攤）", shared.Where(spreading.Contains), HitPenalty.DamageDown, "分散組進了分攤");
            RequireShare(name + "（分攤）", shared.Except(spreading).ToArray(), minimum);
        }

        /// <summary>走到指定位置，場地有洞時繞過去。</summary>
        protected void Go(int slot, Vector2 spot, float radius, (double Earliest, double Latest) arrive, double hold, bool urgent = true)
        {
            if (IsAlive(slot))
                MoveVia(slot, spot, radius, IsSimulated(slot) ? DoorData.Route(Arena, Scene.Party[slot].Pos, spot) : Array.Empty<Vector2>(), arrive, hold, urgent);
        }

        /// <summary>濺血：讀條 3 秒的演出，再 2.4 秒後全體攻擊。</summary>
        protected void AddSplatter(SimTimeline timeline, uint action, double cast)
        {
            timeline.At(T(cast), () => BossCast(action), "濺血讀條");
            timeline.At(T(cast) + 5.4, () => Raidwide(47558), "濺血判定");
        }

        /// <summary>
        /// 五塊肉：落下 6.7 秒後爆炸，讀條 2.5 秒。被炸到的傷害約是血量的 30 倍〔FF Logs〕，直接陣亡。
        /// 場地物件有三段動畫：落下 0x20、膨脹 0x2（3.5 秒）、爆開 0x8（2 秒）〔遊戲資料〕，膨脹和爆開的時間取自〔實戰影片〕。
        /// 落下只播一次，物件要先載入，所以提早 0.5 秒生成。
        /// </summary>
        protected void AddFlesh(SimTimeline timeline, double at, Func<Vector2[]> places)
        {
            var action = Define(46239, ActionArea.Circle(DoorData.FleshRadius));
            action.OmenDelay = 1; // 起讀後 1 秒才亮〔實戰影片〕三次相同。
            var objects = new List<EventObject>();
            timeline.At(at - DoorSchedule.FleshLead - 0.5, () =>
            {
                objects.Clear();
                if (Finished)
                    return;
                foreach (var place in places())
                {
                    try
                    {
                        objects.Add(SpawnGroundObject(0x1EBF29, place));
                    }
                    catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
                    {
                        _host.LogWarning($"肉塊生成失敗（{error.Message}），判定仍然有效。");
                    }
                }
            }, "準備肉塊");
            void Animate(ushort state, ushort play)
            {
                foreach (var flesh in objects)
                    Scene.PlayEObjAnimation(flesh, state, play);
            }
            timeline.At(at - DoorSchedule.FleshLead, () => Animate(0x10, 0x20), "肉塊落下");
            timeline.At(at - 2.5, () => Animate(0x1, 0x2), "肉塊膨脹");
            AddAreas(timeline, "大爆炸", at, 2.5, action, () => places().Select(place => (place, 0d)), (spot, center, _) => Vector2.Distance(spot, center) <= DoorData.FleshRadius, HitPenalty.Death);
            timeline.At(at, () =>
            {
                Animate(0x4, 0x8);
                foreach (var flesh in objects.ToArray())
                    Scheduler.ScheduleAfter(2.2, () => Scene.RemoveEObj(flesh), "肉塊消失");
                objects.Clear();
            }, "肉塊爆開");
        }

        /// <summary>極餓伸展：蛇頭咬掉半場，120° 扇形。</summary>
        protected void AddFeral(SimTimeline timeline, double cast, double hit, bool westSafe, Action<int[]> resolve)
        {
            Vector2 origin = DoorData.FeralOrigin(westSafe);
            var heading = DoorData.FeralHeading(westSafe);
            var action = Define(46237, ActionArea.Cone(DoorData.FeralLength, DoorData.FeralDegrees));
            action.OmenDelay = 9.5f; // 地面範圍只在咬下前約 0.7 秒亮〔實戰影片〕。
            SimActor caster = null;
            timeline.At(cast - 1, () => BossCast(46185), "極餓伸展讀條");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                Boss.SetStatus(BossPose, (float)(hit - cast), 1092, Boss);
                var head = Scene.Heads[0];
                Teleport(head, new Vector2(110, 85));
                head.EnableDraw();
                head.ExecuteUntargeted(Plain(westSafe ? 46234u : 46235u), hits: Array.Empty<SimActor>());
                caster = Helper(origin, heading);
                caster.BeginCastUntargeted(action, new Vector3(origin, 0), (float)heading);
            }, "蛇頭移動");
            timeline.At(hit - 0.4, () =>
            {
                BossGesture(46190);
                if (!Finished)
                    Scene.Heads[0].ExecuteUntargeted(Plain(westSafe ? 46953u : 46954u), hits: Array.Empty<SimActor>());
            }, "蛇頭咬下");
            timeline.At(hit, () =>
            {
                if (!Finished)
                    resolve(Fan(46237, origin, heading, DoorData.FeralLength, DoorData.FeralDegrees, caster));
            }, "極餓伸展判定");
            timeline.At(hit + 1.5, () => Scene.Heads[0].Conceal(), "蛇頭收走");
        }

        /// <summary>腳下圈：全員疊在一起，每輪移到下一個點。最後一輪之後由呼叫端安排走位。</summary>
        protected void AddPuddleRounds(SimTimeline timeline, double[] casts, Func<Vector2[]> path)
        {
            timeline.At(T(casts[0]) - 4, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, path()[0], 0.2f, (T(casts[0]) - 2.5, T(casts[0]) - 0.8), T(casts[0]) + 0.08);
            }, "集合排圈");
            for (var i = 0; i < casts.Length; i++)
            {
                var index = i;
                var cast = T(casts[i]);
                AddPuddles(timeline, "細胞落地", 46238, cast, DoorSchedule.PuddleCast, DoorData.PuddleRadius, () => AliveSlots.ToArray());
                // 最後一圈點完後停到前一圈落地，否則近戰會先走回首領旁邊，踩到還沒落地的那一圈。
                var hold = index + 2 < casts.Length ? T(casts[index + 1]) + 0.08 : cast + DoorSchedule.PuddleCast + 0.08;
                if (i + 1 < casts.Length)
                    timeline.At(cast + 0.1, () => MoveAll(slot => Spot(path()[index + 1], 0.2f), (cast + 0.7, T(casts[index + 1]) - 0.35), hold, urgent: true),
                        $"第 {i + 2} 圈位置");
            }
        }
    }
}
