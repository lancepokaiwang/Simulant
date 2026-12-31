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
    /// <summary>繁中服分支：流星雨與三重霸王墜擊。</summary>
    [PhaseSelectionOrder(6)]
    internal sealed class M11SMeteorain : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Meteorain;
        public override string Name => "6 流星雨";
        public override string Description => "三輪落石、四次大火、三輪奪命鏈，最後躲在石頭後面撐過三次衝擊波。\n\n" +
            "落石點名離首領最近的兩個人，依序是補師、遠程、近戰。放完會留下石頭，兩顆石頭離太近會一起爆炸。\n" +
            "・H1 放西南最遠、H2 放東北；D3 放西南中間、D4 放東南；D1 放西南最近、D2 放東北。\n" +
            "大火朝一個沒被點名的非坦克打直線。第一次由坦克站最前面擋，之後站在石頭後面讓石頭擋：第二次東北、第三次東南、第四次東北。被打到的石頭幾秒後爆炸，要離開。\n" +
            "奪命鏈：兩個魔法陣各連著一顆上一輪放的石頭，坦克各站進一條線裡接走，最後都貼在首領旁邊吃。MT 接連到西南那顆石頭的線，ST 接另一條。線不經過首領旁邊時，先到石頭旁邊接，再把線帶回首領旁邊。\n" +
            "三重墜擊：剩下的三顆石頭排在西南，全隊躲在最遠那顆的後面。每次衝擊波會毀掉離首領最近的一顆。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(MyFire), "大火點名", "能點我就點我", "不點我"),
            MagnetOption(nameof(Magnet1), 1),
            MagnetOption(nameof(Magnet2), 2),
            MagnetOption(nameof(Magnet3), 3)
        };

        [SimOption] public int MyFire { get; set; }
        [SimOption] public int Magnet1 { get; set; }
        [SimOption] public int Magnet2 { get; set; }
        [SimOption] public int Magnet3 { get; set; }

        private sealed class Stone
        {
            internal Vector2 Position;
            internal SimActor Actor;
            internal bool Exploding;
        }
        private sealed class Chain
        {
            internal int Magnet;
            internal Stone Stone;
            /// <summary>現在被誰接走，-1 是還連著石頭。</summary>
            internal int Holder = -1;
            /// <summary>要接這條線的坦克，與接到之後等判定的位置。</summary>
            internal int Tank = -1;
            internal Vector2 Hold;
            /// <summary>重播檔裡記錄換人用的名稱。</summary>
            internal string Name;
        }

        private const uint DeadlyTether = 356;
        private const ushort KissVulnerability = 2940;
        private const float InterceptWidth = 0.7f;
        private readonly List<Stone> _stones = new List<Stone>();
        private readonly List<Chain> _chains = new List<Chain>();
        /// <summary>坦克接線時一個位置離危險還有多遠。</summary>
        private Func<Vector2, float> _clearance = _ => 9;
        private int[] _kissed = Array.Empty<int>();
        private int _stoneCount;

        private static ComboBoxOption<int> MagnetOption(string property, int round)
            => Branch(property, $"奪命鏈第 {round} 輪的魔法陣", "北、東", "北、南", "北、西", "東、南", "東、西", "南、西");

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            for (var round = 0; round < 3; round++)
            {
                var choice = round == 0 ? Magnet1 : round == 1 ? Magnet2 : Magnet3;
                if (choice > 0)
                    Rolled.Magnets[round] = M11SBranches.Pairs[choice - 1];
            }
            _stones.Clear();
            _chains.Clear();
            _stoneCount = 0;
        }

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(M11SSchedule.MeteorainCast), () => BossCast(46132), "流星雨讀條");
            timeline.At(T(287.6), () =>
            {
                var mark = T(M11SSchedule.KissMark[0]);
                Move(0, Spot(MeteorData.FirstTank, 0.15f), (mark - 3, mark - 1.5), T(M11SSchedule.FatalityTether[0]) + 0.1);
                Move(1, Spot(MeteorData.FirstSecond, 0.15f), (mark - 3, mark - 1.5), T(M11SSchedule.FatalityTether[0]) + 0.1);
                foreach (var slot in new[] { 4, 5, 6, 7 })
                    Move(slot, Spot(MeteorData.FirstParty, 0.4f), (mark - 3, mark - 1.5), T(M11SSchedule.FireballHit[0]) + 0.1);
                foreach (var slot in new[] { 2, 3 })
                    Move(slot, Spot(MeteorData.KissWait[slot - 2], 0.1f), (mark - 3, mark - 1.5), mark + 0.1);
            }, "第一輪站位");
            for (var round = 0; round < 3; round++)
                AddKiss(timeline, round);
            for (var round = 0; round < 4; round++)
                AddFireball(timeline, round);
            for (var round = 0; round < 3; round++)
                AddFatality(timeline, round);
            AddTyrannhilation(timeline);
        }

        // ── 落石 ──
        private void AddKiss(SimTimeline timeline, int round)
        {
            double mark = T(M11SSchedule.KissMark[round]), hit = T(M11SSchedule.KissHit[round]);
            timeline.At(mark, () =>
            {
                if (Finished)
                    return;
                _kissed = ByDistance(AliveSlots, Boss.Pos).Take(2).ToArray();
                foreach (var slot in _kissed)
                    Icon(slot, 244);
                var wrong = _kissed.Except(MeteorData.KissSlots[round]).ToArray();
                if (wrong.Length > 0)
                    _host.LogSim($"落石第 {round + 1} 輪點到 {string.Join("、", _kissed.Select(slot => Roles[slot]))}。");
                for (var i = 0; i < _kissed.Length; i++)
                {
                    // 照原本的分配放；點到別人時，由剩下的人補上空的位置。
                    var place = Array.IndexOf(MeteorData.KissSlots[round], _kissed[i]);
                    if (place < 0)
                        place = _kissed.Contains(MeteorData.KissSlots[round][0]) ? 1 : _kissed.Contains(MeteorData.KissSlots[round][1]) ? 0 : i;
                    var slot = _kissed[i];
                    var spot = MeteorData.KissSpots[round][place];
                    void Carry() => Move(slot, Spot(spot, 0.15f), (hit - 3.5, hit - 1.2),
                        round == 2 ? T(M11SSchedule.FireballHit[2]) + M11SSchedule.StoneBlastDelay + 0.1 : hit + 0.05, urgent: true);
                    // 落點旁邊有正要爆炸的石頭：在原地等它炸完再過去。
                    if (round > 0 && _stones.Any(stone => stone.Exploding && Vector2.Distance(stone.Position, spot) < MeteorData.StoneBlast + 0.5f))
                    {
                        var blast = T(M11SSchedule.FireballHit[round - 1]) + M11SSchedule.StoneBlastDelay + 0.1;
                        Move(slot, Spot(MeteorData.KissWait[place], 0.1f), (Now, Now + 1), blast, urgent: true);
                        Scheduler.ScheduleAfter(Math.Max(0, blast - Now), Carry, "石頭爆炸後去放落石");
                    }
                    else
                        Carry();
                }
            }, $"落石第 {round + 1} 輪點名");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                List<int> struck = new List<int>(), vulnerable = new List<int>();
                foreach (var slot in _kissed.Where(IsAlive).ToArray())
                {
                    var place = Scene.Party[slot].JudgementPosition;
                    // 落下來的石頭自己出招〔FF Logs〕。
                    var stone = Drop(place, slot);
                    var hits = Burst(46133, place, MeteorData.KissRadius, stone);
                    struck.AddRange(hits.Where(other => other != slot));
                    vulnerable.AddRange(hits);
                }
                // 落石會留下 20 秒的易傷〔FF Logs〕，還沒消失又被砸到就陣亡（規則 2）。
                var again = vulnerable.Distinct().Where(other => IsAlive(other) && !Invulnerable(other) && Scene.Party[other].HasStatus(new StatusDef(KissVulnerability))).ToArray();
                PunishStruck("轟擊（落石）", again, HitPenalty.Death, "易傷還沒消失又被落石砸到");
                PunishStruck("轟擊（落石）", struck.Except(again), detail: "被別人的落石砸到");
                foreach (var other in vulnerable.Distinct().Where(IsAlive))
                    Afflict(other, KissVulnerability, 20);
            }, $"落石第 {round + 1} 輪落下");
        }

        private SimActor Drop(Vector2 place, int slot)
        {
            var actor = Scene.Stones[_stoneCount++ % Scene.StoneCount];
            Teleport(actor, place);
            actor.EnableDraw();
            var near = _stones.FirstOrDefault(stone => !stone.Exploding && Vector2.Distance(stone.Position, place) < MeteorData.StoneSpacing);
            var added = new Stone { Position = place, Actor = actor };
            _stones.Add(added);
            if (near == null)
                return actor;
            foreach (var stone in new[] { near, added })
            {
                stone.Exploding = true;
                Scheduler.ScheduleAfter(1, () =>
                {
                    Gesture(stone.Actor, 46135);
                    Break(stone);
                }, "太近的石頭爆炸");
            }
            PunishAll("無減輕爆炸", 46135, new[] { slot }, "兩顆石頭離太近");
            return actor;
        }

        private void Break(Stone stone)
        {
            // 出招動作會自己收起模型並播碎裂特效，太早收走特效會被切斷〔遊戲資料：hide/mon_sp004〕。
            if (_stones.Remove(stone))
                Scheduler.ScheduleAfter(2, () =>
                {
                    if (stone.Actor.IsActive)
                        stone.Actor.Conceal();
                }, "碎裂的石頭收走");
        }

        // ── 大火 ──
        private void AddFireball(SimTimeline timeline, int round)
        {
            double cast = T(M11SSchedule.FireballCast[round]), hit = T(M11SSchedule.FireballHit[round]);
            var target = -1;
            // 這一次由誰進去分攤：坦克與這一輪被點落石的人不進。
            bool Sharing(int slot) => slot > 1 && (round > 2 || !MeteorData.KissSlots[round].Contains(slot));
            if (round > 0)
                timeline.At(T(M11SSchedule.FireballHit[round - 1]) + 0.15, () =>
                {
                    var cover = round == 2 ? new Vector2(104.2f, 103.7f) : MeteorData.KissSpots[round == 1 ? 0 : 2][1];
                    if (round < 3)
                        for (var i = 0; i < 2; i++)
                            Move(MeteorData.KissSlots[round][i], Spot(MeteorData.KissWait[i], 0.1f),
                                (T(M11SSchedule.KissMark[round]) - 1.4, T(M11SSchedule.KissMark[round]) - 0.6), T(M11SSchedule.KissMark[round]) + 0.1, urgent: true);
                    // 石頭落下之後才走進它後面，落點本身有範圍。
                    var safe = T(M11SSchedule.KissHit[round - 1]) + 0.5;
                    // 後面還有落石點名的第二、三次要直接過去：近戰（或坐遠程位子的近戰職業）先回首領旁邊輸出的話，會比預定的人更近而被點落石。
                    void Take(IEnumerable<int> slots)
                    {
                        foreach (var slot in slots)
                            Move(slot, Spot(MeteorData.Behind(cover), 0.35f), (Math.Max(safe, hit - 6), hit - 1.2), hit + 0.1, urgent: round < 3);
                    }
                    var sharing = Enumerable.Range(2, 6).Where(Sharing).ToArray();
                    // 手上還有落石的人要等石頭落下才能離開。
                    var early = sharing.Except(_kissed).ToArray();
                    if (round < 2)
                        Take(early);
                    else
                    {
                        // 剛被打到的石頭 3.8 秒後爆炸：先退開，炸完再到下一顆石頭後面。
                        double before = T(M11SSchedule.FireballHit[round - 1]), blast = before + M11SSchedule.StoneBlastDelay;
                        foreach (var slot in early)
                            Move(slot, Spot(MeteorData.BlastFlee[round - 2], 0.4f), (before + 2, before + 2.8), blast + 0.1, urgent: true);
                        Scheduler.ScheduleAfter(blast + 0.05 - Now, () => Take(early), "石頭爆炸後到下一顆石頭後面");
                    }
                    var late = sharing.Intersect(_kissed).ToArray();
                    // 第三輪放石頭的近戰走過去會經過正要爆炸的石頭，也等它炸完。
                    var free = round == 3 ? T(M11SSchedule.FireballHit[2]) + M11SSchedule.StoneBlastDelay + 0.05 : safe - 0.4;
                    Scheduler.ScheduleAfter(Math.Max(0, free - Now), () => Take(late), "放完落石後進石頭後面");
                }, $"大火第 {round + 1} 次站位");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                var pool = AliveSlots.Where(slot => slot > 1 && !(round < 3 && _kissed.Contains(slot))).ToArray();
                if (pool.Length == 0)
                    pool = AliveSlots.ToArray();
                // 全滅後到結束前還會跑到這裡。
                if (pool.Length == 0)
                    return;
                target = pool[Random.Next(pool.Length)];
                if (MyFire == 1 && pool.Contains(Self))
                    target = Self;
                else if (MyFire == 2 && target == Self && pool.Length > 1)
                {
                    var others = pool.Where(slot => slot != Self).ToArray();
                    target = others[Random.Next(others.Length)];
                }
                Boss.ActorControl(Simulant.Game.ActorControlCategory.TargetIcon, 525, Scene.Party[target].Id);
                BossCast(46137);
            }, $"大火第 {round + 1} 次讀條");
            timeline.At(hit, () =>
            {
                if (Finished || target < 0 || !IsAlive(target))
                    return;
                var toward = Scene.Party[target].JudgementPosition;
                var struck = ByDistance(Beam(46138, Boss.Pos, WeaponData.Heading(Boss.Pos, toward), 60, 6, Boss), Boss.Pos);
                if (!RequireShare("大火", struck, 4) || struck.Length == 0)
                    return;
                var reach = Vector2.Distance(Scene.Party[struck[0]].JudgementPosition, Boss.Pos);
                var cover = _stones.Where(stone => !stone.Exploding && MeteorData.OnRay(stone.Position, Boss.Pos, toward, 3 + MeteorData.StoneRadius))
                    .OrderBy(stone => Vector2.Distance(stone.Position, Boss.Pos)).FirstOrDefault();
                if (cover != null && Vector2.Distance(cover.Position, Boss.Pos) < reach)
                {
                    Explode(cover);
                    return;
                }
                // 沒有石頭擋的時候由最前面的人承受：坦克撐得住，其他人陣亡〔攻略〕。
                if (struck[0] > 1)
                    Punish(MechanicError.Rule("大火", new[] { struck[0] }, "最前面沒有坦克或石頭擋").WithAttribution(new[] { struck[0] }), new[] { struck[0] }, HitPenalty.Death);
            }, $"大火第 {round + 1} 次判定");
        }

        /// <summary>被大火打到的石頭：3 秒讀條後爆炸，半徑 8。</summary>
        private void Explode(Stone stone)
        {
            stone.Exploding = true;
            // 燒紅、裂縫發光〔BossMod〕〔實戰影片〕。
            if (stone.Actor.IsActive)
                stone.Actor.ActorControl(Simulant.Game.ActorControlCategory.SetAnimationState, 1, 1);
            var action = Define(46136, ActionArea.Circle(MeteorData.StoneBlast));
            Scheduler.ScheduleAfter(M11SSchedule.StoneBlastDelay - 3, () =>
            {
                if (!Finished && stone.Actor.IsActive)
                    stone.Actor.BeginCastUntargeted(action);
            }, "石頭爆炸讀條");
            Scheduler.ScheduleAfter(M11SSchedule.StoneBlastDelay, () =>
            {
                if (Finished || !_stones.Contains(stone))
                    return;
                PunishStruck("爆炸（石頭）", Burst(46136, stone.Position, MeteorData.StoneBlast, stone.Actor));
                Break(stone);
            }, "石頭爆炸");
        }

        // ── 奪命鏈 ──
        private void AddFatality(SimTimeline timeline, int round)
        {
            double tether = T(M11SSchedule.FatalityTether[round]), hit = T(M11SSchedule.FatalityHit[round]);
            var magnets = MeteorData.ChainMagnets(Rolled.Magnets[round], round);
            timeline.At(tether - 0.95, () =>
            {
                foreach (var magnet in magnets)
                    Effect(0x22 + magnet, 0x2, 0x1);
            }, $"奪命鏈第 {round + 1} 輪魔法陣");
            timeline.At(tether, () =>
            {
                if (Finished)
                    return;
                _chains.Clear();
                var nearest = _stones.Where(stone => !stone.Exploding).OrderBy(stone => Vector2.Distance(stone.Position, Boss.Pos)).Take(2)
                    .OrderBy(stone => stone.Position.X - stone.Position.Y).ToArray();
                for (var i = 0; i < magnets.Length && i < nearest.Length; i++)
                {
                    var actor = Scene.Magnets[i];
                    Teleport(actor, MeteorData.Magnets[magnets[i]], WeaponData.Heading(MeteorData.Magnets[magnets[i]], Scene.Center));
                    _chains.Add(new Chain { Magnet = magnets[i], Stone = nearest[i], Name = $"奪命鏈第{round + 1}輪第{i + 1}條" });
                    TrackChanges(_chains[i].Name, -1);
                    // 19178 同時是連線端點及 46134 的施法者，不能只顯示地圖效果。
                    actor.EnableDraw();
                    actor.TetherTo(nearest[i].Actor, DeadlyTether);
                }
                SendTanks(round, hit);
                Poll(0.1, () => TrackChains(hit), "奪命鏈換人");
            }, $"奪命鏈第 {round + 1} 輪連線");
            timeline.At(hit, () => ResolveChains(magnets), $"奪命鏈第 {round + 1} 輪判定");
            // 坦克回到西北邊等下一輪：那裡沒有落石與大火，也比等點名的人離首領遠。
            var until = round < 2 ? T(M11SSchedule.FatalityTether[round + 1]) + 0.1 : T(M11SSchedule.FireballHit[3]) + 0.1;
            // 接線的位置在首領旁邊，回程會穿過大火的線：判定後 0.8 秒就是大火，等它打完再走。
            var back = T(M11SSchedule.FireballHit[round + 1]) + 0.1;
            timeline.At(back, () =>
            {
                // 回程也要避開下一輪落石，兩坦從東、南側直走都可能在判定時穿過落點。
                if (round < 2)
                    foreach (var spot in MeteorData.KissSpots[round + 1])
                        Warn(spot, MeteorData.KissRadius + 0.15f, T(M11SSchedule.KissHit[round + 1]) + 0.1);
                Move(0, Spot(new Vector2(93, 93), 0.4f), (back + 1.3, back + 2.8), until, urgent: true);
                Move(1, Spot(new Vector2(94.5f, 91.5f), 0.4f), (back + 1.3, back + 2.8), until, urgent: true);
            }, "坦克回到西北邊");
        }

        private void SendTanks(int round, double hit)
        {
            var hazards = new List<(Vector2 Center, float Radius)>();
            // 這一輪正要落下的石頭與大火的線。上一顆燒紅的石頭在連線後 0.3 秒內就爆炸，坦克還沒走到，不用避開。
            hazards.AddRange((round < 2 ? MeteorData.KissSpots[round + 1] : Array.Empty<Vector2>()).Select(spot => (spot, 4.6f)));
            var cover = round == 1 ? new Vector2(104.2f, 103.7f) : MeteorData.KissSpots[round == 0 ? 0 : 2][1];
            _clearance = spot =>
            {
                var gap = hazards.Select(area => Vector2.Distance(spot, area.Center) - area.Radius).DefaultIfEmpty(9).Min();
                if (Vector2.Dot(spot - Scene.Center, cover - Scene.Center) > 0)
                {
                    var direction = Vector2.Normalize(cover - Scene.Center);
                    var offset = spot - Scene.Center;
                    gap = Math.Min(gap, Math.Abs(offset.X * direction.Y - offset.Y * direction.X) - 3.5f);
                }
                return Math.Min(gap, Vector2.Distance(spot, Scene.Center) - 3);
            };
            // MT 接西南那顆石頭的線、ST 接另一條〔攻略〕MMW。
            var order = _chains.OrderBy(chain => chain.Stone.Position.X - chain.Stone.Position.Y).ToArray();
            for (var i = 0; i < order.Length; i++)
            {
                var chain = order[i];
                chain.Tank = i;
                var magnet = MeteorData.Magnets[chain.Magnet];
                var take = MeteorData.Intercept(magnet, chain.Stone.Position, spot => Alone(chain, spot));
                chain.Hold = Vector2.Distance(take, Scene.Center) > MeteorData.InterceptFar ? MeteorData.HoldNearBoss(magnet, spot => Alone(chain, spot)) : take;
                Aim(chain, hit);
            }
        }

        private bool Held(Chain chain) => chain.Holder >= 0 && IsAlive(chain.Holder);
        /// <summary>線現在的末端：有人拿著就是那個人，否則是石頭。</summary>
        private Vector2 End(Chain chain) => Held(chain) ? Scene.Party[chain.Holder].JudgementPosition : chain.Stone.Position;

        /// <summary>離危險與另一條線多遠：壓到另一條線會一個人接到兩條。</summary>
        private float Alone(Chain chain, Vector2 spot) => _chains.Where(other => other != chain)
            .Select(other => Detour.SegmentDistance(spot, MeteorData.Magnets[other.Magnet], End(other)) - InterceptWidth - 0.4f)
            .Concat(new[] { _clearance(spot) }).Min();

        /// <summary>
        /// 坦克去現在的線上接線。剛放完石頭的人或另一位坦克會先把線帶走，所以一路跟著線調整；
        /// 用跟隨而不是反覆下走位指令：每次重下都會停下再起步，線一直動時人會定在原地。
        /// </summary>
        private void Aim(Chain chain, double hit)
        {
            if (!IsSolo && IsAlive(chain.Tank) && IsSimulated(chain.Tank) && CanDirect(chain.Tank) && Now < hit)
                Scene.Party[chain.Tank].FollowForMechanic(() => Spot(TakeSpot(chain), 0.05f), TimelineOrigin + hit);
        }

        private Vector2 TakeSpot(Chain chain)
        {
            // 線在隊友手上時要站在他前面一段距離，貼著他接會馬上又被他拿回去。
            var others = AliveSlots.Where(slot => slot > 1).Select(slot => Scene.Party[slot].JudgementPosition).ToArray();
            return MeteorData.Intercept(MeteorData.Magnets[chain.Magnet], End(chain),
                spot => Math.Min(Alone(chain, spot), others.Select(other => Vector2.Distance(spot, other) - 2).DefaultIfEmpty(9).Min()));
        }

        private bool TrackChains(double hit)
        {
            if (Finished || Now >= hit)
                return false;
            foreach (var chain in _chains)
            {
                var from = MeteorData.Magnets[chain.Magnet];
                // 接走後線跟著人走，不會斷；別人要站進魔法陣與那個人之間才搶得走。拿著線的人陣亡時，線回到石頭上〔推論〕。
                var end = End(chain);
                var holder = AliveSlots.Where(slot => Detour.SegmentDistance(Scene.Party[slot].JudgementPosition, from, end) <= InterceptWidth)
                    .OrderBy(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, from)).DefaultIfEmpty(-1).First();
                holder = ReplayableChange(chain.Name, chain.Holder, holder);
                if (holder == chain.Holder)
                    continue;
                var before = chain.Holder;
                chain.Holder = holder;
                _host.LogVerbose($"奪命鏈（{_chains.IndexOf(chain) + 1}）改由 {(holder < 0 ? "石頭" : Roles[holder].ToString())} 拿著，位置 {(holder < 0 ? chain.Stone.Position : Scene.Party[holder].JudgementPosition):0.0}。");
                var magnet = Scene.Magnets[_chains.IndexOf(chain)];
                magnet.CancelTether();
                magnet.TetherTo(holder < 0 ? chain.Stone.Actor : Scene.Party[holder], DeadlyTether);
                if (holder == chain.Tank)
                    Move(holder, Spot(chain.Hold, 0.1f), (Now + 0.3, hit - 0.3), hit + 0.9, urgent: true,
                        gapClose: Vector2.Distance(Scene.Party[holder].JudgementPosition, Scene.Center) > MeteorData.InterceptFar);
                else if (before == chain.Tank)
                    Aim(chain, hit);
            }
            return true;
        }

        private void ResolveChains(int[] magnets)
        {
            Scheduler.ScheduleAfter(0.4, () =>
            {
                foreach (var magnet in magnets)
                    Effect(0x22 + magnet, 0x8, 0x4);
            }, "奪命鏈魔法陣消失");
            foreach (var actor in Scene.Magnets)
                actor.CancelTether();
            if (Finished)
                return;
            var chains = _chains.ToArray();
            // 等結算特效播完〔自訂〕，下輪連線前收走。
            Scheduler.ScheduleAfter(2, () =>
            {
                foreach (var source in Scene.Magnets.Take(chains.Length))
                    if (source.IsActive)
                        source.Conceal();
            }, "奪命鏈來源退場");
            _chains.Clear();
            foreach (var chain in chains)
            {
                if (Held(chain))
                {
                    _host.LogVerbose(FormattableString.Invariant($"奪命鏈判定：{Roles[chain.Holder]} 在 {Scene.Party[chain.Holder].JudgementPosition - Scene.Center:0.0}，離首領 {Vector2.Distance(Scene.Party[chain.Holder].JudgementPosition, Boss.Pos):0.0} 公尺。"));
                    Scene.Magnets[Array.IndexOf(chains, chain)].Execute(Plain(46134), Scene.Party[chain.Holder], hits: new[] { Scene.Party[chain.Holder] });
                    var twice = chains.Count(other => other.Holder == chain.Holder) > 1 && !Invulnerable(chain.Holder);
                    if (chain.Holder > 1 || twice)
                        Punish(MechanicError.Rule("奪命鏈", new[] { chain.Holder }, twice ? "一個人接了兩條" : "坦克以外的人接到死刑").WithAttribution(new[] { chain.Holder }),
                            new[] { chain.Holder }, HitPenalty.Death);
                    continue;
                }
                // 沒有人接時打在石頭上：石頭爆炸、全隊傷害降低〔推論〕，紀錄裡沒有這種情況。
                var absent = new[] { 0, 1 }.Except(chains.Select(other => other.Holder)).ToArray();
                Gesture(chain.Stone.Actor, 46135);
                Break(chain.Stone);
                PunishAll("奪命鏈", 46135, absent, "沒有人接");
            }
        }

        // ── 三重霸王墜擊 ──
        private void AddTyrannhilation(SimTimeline timeline)
        {
            var hits = M11SSchedule.Shockwave.Select(T).ToArray();
            double fireball = T(M11SSchedule.FireballHit[3]), blast = fireball + M11SSchedule.StoneBlastDelay;
            timeline.At(fireball + 0.15, () => MoveAll(_ => Spot(MeteorData.BlastFlee[2], 1), (fireball + 2, fireball + 3), blast + 0.1, urgent: true), "離開要爆炸的石頭");
            timeline.At(blast + 0.05, () =>
            {
                // 石頭照分配放時，三顆都在西南對角線上，躲在最遠那顆後面就能撐完三次。
                var far = _stones.Where(stone => !stone.Exploding).OrderByDescending(stone => Vector2.Distance(stone.Position, Scene.Center)).FirstOrDefault();
                var spot = far == null ? MeteorData.ShockwaveSpot : MeteorData.Behind(far.Position, 2.6f);
                spot = Vector2.Clamp(spot, new Vector2(81.2f), new Vector2(118.8f));
                MoveAll(_ => Spot(spot, 0.3f), (hits[0] - 5, hits[0] - 1.5), hits[2] + 0.2);
            }, "躲到石頭後面");
            timeline.At(T(M11SSchedule.TyrannhilationCast), () => BossCast(46140), "三重霸王墜擊讀條");
            for (var i = 0; i < hits.Length; i++)
            {
                timeline.At(hits[i], () =>
                {
                    if (Finished)
                        return;
                    var stones = _stones.Select(stone => stone.Position).ToArray();
                    var exposed = Struck(position => !MeteorData.Covered(position, stones));
                    Helper(Scene.Center).ExecuteUntargeted(Plain(46141), hits: exposed.Select(slot => Scene.Party[slot]).ToArray());
                    // 沒躲到是秒殺〔攻略〕。
                    PunishStruck("衝擊波", exposed, HitPenalty.Death, "沒有躲在石頭後面");
                    var first = _stones.OrderBy(stone => Vector2.Distance(stone.Position, Scene.Center)).FirstOrDefault();
                    if (first == null)
                        return;
                    Gesture(first.Actor, 46142);
                    Break(first);
                }, $"衝擊波第 {i + 1} 次");
            }
            timeline.At(hits[2] + 0.8, () =>
            {
                if (!Finished)
                    Boss.ExecuteUntargeted(Plain(46176));
            }, "三重霸王墜擊結束");
        }
    }
}
