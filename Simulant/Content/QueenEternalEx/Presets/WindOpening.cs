using Simulant.Content.QueenEternalEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.QueenEternalEx.Data.OpeningData;
using static Simulant.Utils.Maths;

namespace Simulant.Content.QueenEternalEx.Presets
{
    internal enum LegitimateForceOrder
    {
        Random, EastFirst, WestFirst
    }

    // 極 永恆女王殲滅戰：開場的乙太稅到風之虛景結束（繁中服分支新增）。
    // 時間、位置取自使用者提供的 ACT 記錄檔，數值與來源在 Data/OpeningData.cs。
    [PhaseSelectionOrder(1)]
    internal sealed class WindOpening : QueenPreset
    {
        public override string Name => "1 乙太稅與風之虛景";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增。時間與站位取自實戰的 ACT 記錄檔（兩次通關），從開怪到風之虛景結束、世界破碎恢復場地。\n\n" +
            "乙太稅：首領讀條後連續全體傷害，接著依序打三次大扇形（正前方、西南、東南），每次扇形後從首領朝兩名治療各放一條直線分攤（寬 8）。" +
            "MT 組（MT、H1、D1、D3）與 ST 組（ST、H2、D2、D4）各圍著自己的治療；西南被打時 MT 組到中間，東南被打時 ST 組到中間。\n\n" +
            "風之虛景：場地只剩北、南兩個平台與兩條斜通道，走出去會摔落。兩組在西北－東南的通道上各吃治療的四人分攤，分攤的位置留下大旋風（半徑 5）。" +
            "接著坦克與治療各連一名 DPS（苦痛鎖鏈），5 秒內拉開 25 米以上才會斷：坦克與治療走西南的通道到南平台，DPS 走東北的通道到北平台。\n\n" +
            "合法武力先打半場再打另一半場（讀條時看先打哪邊）。最後身上的風紋到期時擊退 20 米：東風紋往西推、西風紋往東推，擊退前站到平台的另一側才不會掉下去。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<LegitimateForceOrder>(nameof(ForceOrder), "合法武力", LegitimateForceOrder.Random, new Map<LegitimateForceOrder>
            {
                [LegitimateForceOrder.Random] = "隨機",
                [LegitimateForceOrder.EastFirst] = "先打東半場",
                [LegitimateForceOrder.WestFirst] = "先打西半場",
            }),
            CountdownOption(nameof(Countdown))
        };

        [SimOption] public LegitimateForceOrder ForceOrder { get; set; }
        [SimOption(IsOptional = true)] public int Countdown { get; set; }

        /// <summary>MT 組與 ST 組（各自圍著自己的治療）。</summary>
        internal static readonly int[][] Groups = { new[] { 0, 2, 4, 6 }, new[] { 1, 3, 5, 7 } };
        private static readonly int[] Healers = { 2, 3 };

        private readonly SimActor[] _twisters = new SimActor[2];
        private readonly Vector2[] _twisterCenters = new Vector2[2];
        private bool _twistersActive;
        private bool _eastFirst;
        private readonly bool[] _eastWind = new bool[8];
        /// <summary>鎖鏈的兩端：坦克或治療（0～3）對應的 DPS。</summary>
        private readonly int[] _chainPartner = new int[8];
        private readonly bool[] _chainBroken = new bool[8];

        protected override double OpeningLeadIn => Math.Max(3, Countdown);

        // 輔助施法者：0 全體傷害、1～2 兩條直線、3～4 兩個風爆、5～12 八人的擊退。
        public WindOpening() : base(13)
        {
        }

        protected override void PrepareExercise()
        {
            _eastFirst = ForceOrder == LegitimateForceOrder.Random ? Random.Next(2) == 0 : ForceOrder == LegitimateForceOrder.EastFirst;
            // 風紋：記錄檔八場每個人東西隨機，不一定四東四西。
            for (var slot = 0; slot < 8; slot++)
                _eastWind[slot] = Random.Next(2) == 0;
            // 鎖鏈：記錄檔八場都是一名坦克或治療連一名 DPS，配對隨機。
            var dps = new[] { 4, 5, 6, 7 }.OrderBy(_ => Random.Next()).ToArray();
            for (var i = 0; i < 4; i++)
            {
                _chainPartner[i] = dps[i];
                _chainPartner[dps[i]] = i;
            }
            Array.Clear(_chainBroken, 0, _chainBroken.Length);
            _twistersActive = false;
        }

        protected override void PrepareAdditionalActors(Action ready)
            => AcquireShared("twister", 2, Scene.TwisterBaseId, Scene.TwisterNameId, actors =>
            {
                Array.Copy(actors, _twisters, 2);
                ready();
            });

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleCountdown(Countdown);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + OpeningPositions[slot], 1);

        private static int GroupOf(int slot) => Groups[0].Contains(slot) ? 0 : 1;

        /// <summary>組內四人圍著組的位置站（治療在中間）。</summary>
        private static SimPosition GroupSpot(int slot, Vector2 groupCenter, float scale = 1.2f)
        {
            var index = Array.IndexOf(Groups[GroupOf(slot)], slot);
            var offsets = new[] { new Vector2(0, 1), Vector2.Zero, new Vector2(-1, 0.4f), new Vector2(1, 0.4f) };
            return Spot(Center + groupCenter + offsets[index] * scale, scale / 3);
        }

        /// <summary>第 i 次扇形時兩組的位置：中→分站西北、東北；右（西南被打）→MT 組到中間；左（東南被打）→ST 組到中間。</summary>
        private static Vector2 ConeGroupCenter(int cone, int group)
        {
            switch (cone)
            {
                case 1: return group == 0 ? GroupMiddleNorth : GroupEast;
                case 2: return group == 0 ? GroupWest : GroupMiddleSouth;
                default: return group == 0 ? GroupWest : GroupEast;
            }
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => MoveAll(slot => InitialPartyPosition(slot), 2, AethertitheCastAt), "開場站位");
            ScheduleAutoAttacks(timeline, 3.36, AethertitheCastAt);
            ScheduleAutoAttacks(timeline, 49.12, WindCastAt);
            AddAethertithe(timeline);
            AddWind(timeline);
            return timeline;
        }

        // ── 乙太稅 ──

        private void AddAethertithe(SimTimeline timeline)
        {
            timeline.At(AethertitheCastAt, () => CastBoss(ActionId.乙太稅, AethertitheCastShown), "乙太稅讀條")
                .At(AethertitheEffectAt, () =>
                {
                    Boss.ExecuteActionEffect(ActionId.乙太稅, Boss, null, null, 1, 0.1f);
                    MapEffect(0, StartMapFlags);
                }, "乙太稅讀完");
            foreach (var (at, count) in RaidwideBursts)
                for (var i = 0; i < count; i++)
                    timeline.At(at + i * RaidwideInterval, () =>
                        Helper(0, new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y)).ExecuteActionEffect(ActionId.乙太稅_全體, Helpers[0], null, AliveParty, 8, 0.1f),
                        "乙太稅的全體傷害");

            for (var i = 0; i < Cones.Length; i++)
            {
                var cone = i;
                var (signAt, flags, coneAt, action, degrees) = Cones[cone];
                timeline.At(signAt, () => MapEffect(0, flags), "乙太稅的扇形預兆");
                // 第一次在預兆出現後才走位；之後接在上一次直線分攤之後。
                var moveAt = cone == 0 ? signAt + 0.5 : RetributeAt[cone - 1] + RetributeHitDelay + 0.3;
                timeline.At(moveAt, () => MoveAll(slot => GroupSpot(slot, ConeGroupCenter(cone, GroupOf(slot))), coneAt - 0.8,
                    RetributeAt[cone] + RetributeHitDelay + 0.2, urgent: true), "依扇形分組站位");
                timeline.At(coneAt, () => Run(AvoidFromBoss("乙太稅的扇形", action, ActionArea.Cone(ConeRadius, ConeAngle), (float)degrees.Deg())), "乙太稅的扇形");
                timeline.At(RetributeAt[cone], () => Boss.ExecuteActionEffect(ActionId.俱是君恩, Boss, null, null, 1, 0.1f), "俱是君恩")
                    .At(RetributeAt[cone] + RetributeHitDelay, ResolveLines, "兩條直線分攤");
            }
            timeline.At(EndMapAt, () => MapEffect(0, EndMapFlags), "乙太稅結束")
                .At(RetributeAt[2] + RetributeHitDelay + 0.3, () => MoveAll(slot => GroupSpot(slot, GroupMiddleSouth), EndMapAt + 3, WindEffectAt), "回到首領前面");
        }

        /// <summary>從首領朝兩名治療各放一條直線（寬 8、長 60），各要四個人分攤；同時被兩條打到視為陣亡。〔記錄檔：結算後附加約 1 秒的易傷〕</summary>
        private void ResolveLines()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var origin = new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y);
            var area = ActionArea.Rectangle(LineLength, LineWidth);
            var hits = new int[8];
            var mechanics = new List<SimMechanic>();
            for (var i = 0; i < Healers.Length; i++)
            {
                var index = i;
                var healer = Healers[i];
                if (!IsAlive(healer))
                    continue;
                var heading = (float)origin.HeadingTo(snapshot.Get(healer).Position);
                foreach (var member in snapshot.InArea(area, origin, heading))
                    if (!PartySnapshot.IsDead(member))
                        hits[member.Slot]++;
                var members = Groups[index];
                var name = $"俱是君恩的直線分攤（{Roles[healer]}）";
                mechanics.Add(new AreaMechanic(name, area, origin)
                {
                    LockedSnapshot = snapshot,
                    Heading = heading,
                    MinPlayers = members.Length,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        var helper = Helper(1 + index, origin, heading);
                        helper.ExecuteActionEffect(ActionId.俱是君恩_直線, Arena.Party[healer], heading, result.HitActors, 8, 0.6f);
                        foreach (var member in result.Participants)
                            if (IsAlive(member.Slot))
                                member.Actor.SetStatus(StatusId.魔法受傷加重, 1, 0, Boss);
                    },
                    Failed = result => Report(result.DescribeFailure(name, members), result)
                });
            }
            Run(mechanics);
            var doubled = Enumerable.Range(0, 8).Where(slot => hits[slot] >= 2).ToArray();
            if (doubled.Length != 0)
            {
                Report(MechanicError.Rule("俱是君恩的直線分攤", doubled, "同時被兩條直線打到。").WithAttribution(doubled));
                Kill(doubled, "直線分攤");
            }
        }

        // ── 風之虛景 ──

        private void AddWind(SimTimeline timeline)
        {
            timeline.At(WindCastAt, () => CastBoss(ActionId.虛景切換_風, WindCastShown), "虛景切換（風）讀條")
                .At(WindEffectAt, () =>
                {
                    Raidwide(ActionId.虛景切換_風);
                    // 場地變形前先站到兩條斜通道的交叉點（記錄檔：大家在變形前從首領前面走到這裡）。
                    MoveAll(slot => Spot(Center + Crossing, 1), WindArenaAt - 0.3, LawsOfWindCastAt + 1, urgent: true);
                }, "虛景切換（風）")
                .At(WindArenaAt, () =>
                {
                    ChangeArena(ArenaShape.Wind);
                    // 〔記錄檔〕虛景切換後全員被送到兩條斜通道的交叉點 (0, −7.5)。途中不判定摔落。
                    SuspendFalls();
                    foreach (var actor in AliveParty.ToArray())
                    {
                        var target = Center + Crossing;
                        var distance = Vector2.Distance(actor.Pos, target);
                        if (distance >= 0.05f)
                            SimKnockback.Resolve(Scheduler, new[] { actor }, KnockbackEffect.Directional((float)actor.Pos.HeadingTo(target), distance, 0.8f), ignoreImmunity: true);
                    }
                }, "場地變成風之虛景")
                .At(WindArenaAt + 1.1, ResumeFalls, "落到交叉點")
                .At(LawsOfWindCastAt, () => CastBoss(ActionId.風之律法, LawsOfWindCastShown), "風之律法讀條")
                .At(LawsOfWindCastAt + 1.2, () => MoveAll(slot => GroupSpot(slot, GroupOf(slot) == 0 ? AeroquellWest : AeroquellEast, 0.6f),
                    AeroquellAt - 1, AeroquellAt + 0.2, urgent: true), "兩組到斜通道上準備分攤")
                .At(AeroquellCastAt - 0.05, () => Boss.ExecuteActionEffect(ActionId.風之律法, Boss, null, null, 1, 0.1f), "風之律法")
                .At(AeroquellCastAt, CastAeroquell, "兩名治療身上的風爆")
                .At(AeroquellAt, ResolveAeroquell, "風爆分攤")
                .At(AeroquellAt + 0.3, () => MoveAll(slot => Spot(Center + Crossing, 1), AeroquellAt + 3.5, ChainAt + 0.25, urgent: true), "回到交叉點等鎖鏈")
                .At(WindStatusAt, ApplyWinds, "風紋與大旋風")
                .At(ChainMarkerAt, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Marker(slot, ChainMarker);
                }, "鎖鏈的頭標")
                .At(LegitimateForceCastAt, CastLegitimateForce, "合法武力讀條")
                .At(ChainAt, AttachChains, "苦痛鎖鏈")
                .At(ChainAt + 0.25, () => MoveAll(ChainSpot, ChainAt + 2.9, ChainAt + ChainLimit, urgent: true), "拉斷鎖鏈")
                .At(ChainAt + ChainLimit, () => MoveAll(slot => PlatformSpot(slot, _eastFirst ? -DodgeX : DodgeX),
                    LegitimateForceFirstAt - 0.6, LegitimateForceFirstAt + 0.1, urgent: true), "躲合法武力第一段")
                .At(ChainAt + ChainLimit, CheckChains, "鎖鏈沒拉斷的傷害")
                .At(LegitimateForceFirstAt, () => ResolveLegitimateForce(true), "合法武力第一段")
                .At(LegitimateForceFirstAt + 0.15, () => MoveAll(slot => PlatformSpot(slot, _eastFirst ? DodgeX : -DodgeX),
                    LegitimateForceSecondAt - 0.6, LegitimateForceSecondAt + 0.1, urgent: true), "躲合法武力第二段")
                .At(LegitimateForceSecondAt, () => ResolveLegitimateForce(false), "合法武力第二段")
                .At(LegitimateForceSecondAt + 0.15, () => MoveAll(slot => PlatformSpot(slot, _eastWind[slot] ? KnockbackStandX : -KnockbackStandX),
                    KnockbackAt - 0.6, KnockbackAt + 1.5, urgent: true), "依風紋站到平台一側")
                .At(KnockbackAt, ResolveKnockback, "風紋擊退")
                .At(WorldShatterCastAt, () => CastBoss(ActionId.世界破碎, WorldShatterCastShown), "世界破碎讀條")
                .At(WorldShatterAt, () => Raidwide(ActionId.世界破碎), "世界破碎")
                .At(NormalArenaAt, () => ChangeArena(ArenaShape.Normal), "場地恢復原狀")
                .At(TwisterRemoveAt, RemoveTwisters, "大旋風消失")
                .At(EndAt, Complete, "風之虛景結束");

            for (var at = TwisterActiveAt; at < TwisterRemoveAt; at += TwisterTick)
                timeline.At(at, TickTwisters, "大旋風");
        }

        private void CastAeroquell()
        {
            var origin = new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y);
            for (var i = 0; i < Healers.Length; i++)
            {
                var healer = Healers[i];
                if (!IsAlive(healer))
                    continue;
                Marker(healer, 0x5D);
                Helper(3 + i, origin).Cast(ActionId.風爆, target: Arena.Party[healer], castTime: AeroquellCastShown, executeOnFinish: false);
            }
        }

        /// <summary>以治療為中心、半徑 5 的四人分攤；分攤的位置之後出現大旋風。</summary>
        private void ResolveAeroquell()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var mechanics = new List<SimMechanic>();
            for (var i = 0; i < Healers.Length; i++)
            {
                var index = i;
                var healer = Healers[i];
                // 治療陣亡時沒有這個分攤；大旋風照樣出現在原本預定的位置。〔推論〕
                _twisterCenters[i] = IsAlive(healer) ? snapshot.Get(healer).Position : Center + (i == 0 ? AeroquellWest : AeroquellEast);
                if (!IsAlive(healer))
                    continue;
                var members = Groups[index];
                var name = $"風爆分攤（{Roles[healer]}）";
                mechanics.Add(new AreaMechanic(name, ActionArea.Circle(AeroquellRadius), centerSlot: healer)
                {
                    LockedSnapshot = snapshot,
                    MinPlayers = members.Length,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        Helpers[3 + index].ExecuteActionEffect(ActionId.風爆, Arena.Party[healer], null, result.HitActors, 8, 0.6f);
                        foreach (var member in result.Participants)
                            if (IsAlive(member.Slot))
                                member.Actor.SetStatus(StatusId.魔法受傷加重, 1, 0, Boss);
                    },
                    Failed = result => Report(result.DescribeFailure(name, members), result)
                });
            }
            Run(mechanics);
        }

        private void ApplyWinds()
        {
            for (var slot = 0; slot < 8; slot++)
                if (IsAlive(slot))
                    Arena.Party[slot].SetStatus(_eastWind[slot] ? StatusId.東風紋 : StatusId.西風紋, WindStatusSeconds, 0, Boss);
            _host.LogSim("風紋：" + string.Join("、", Enumerable.Range(0, 8).Select(slot => Roles[slot] + (_eastWind[slot] ? "東" : "西"))) +
                "（東風紋往西推、西風紋往東推）");
            for (var i = 0; i < 2; i++)
                if (_twisters[i] != null && _twisters[i].IsActive)
                    _twisters[i].ActorSetPos(new Vector3(_twisterCenters[i], 0), 0);
            _twistersActive = true;
        }

        private void TickTwisters()
        {
            if (!_twistersActive)
                return;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < 2; i++)
            {
                var twister = _twisters[i];
                if (twister == null || !twister.IsActive)
                    continue;
                var hit = snapshot.InArea(ActionArea.Circle(TwisterRadius), _twisterCenters[i], 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                twister.ExecuteActionEffect(ActionId.超勁風, twister, null, hit.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hit)
                    PunishHit(member.Slot, "大旋風", "站進大旋風。", twister);
            }
        }

        private void RemoveTwisters()
        {
            _twistersActive = false;
            foreach (var twister in _twisters)
                if (twister != null && twister.IsActive)
                    twister.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
        }

        private bool IsSupport(int slot) => slot < 4;

        /// <summary>拉鎖鏈：坦克與治療到南平台西側，DPS 到北平台東側。〔記錄檔〕</summary>
        private SimPosition ChainSpot(int slot)
        {
            var index = Array.IndexOf(IsSupport(slot) ? new[] { 0, 1, 2, 3 } : new[] { 4, 5, 6, 7 }, slot);
            // 兩端最近的一對也相距約 26.6 米（拉斷要 25 米）。
            var spread = (index - 1.5f) * 0.8f;
            return IsSupport(slot)
                ? Spot(Center + new Vector2(-10 + spread, SouthPlatformY), 0.3f)
                : Spot(Center + new Vector2(10 + spread, NorthPlatformY), 0.3f);
        }

        /// <summary>坦克與治療在南平台、DPS 在北平台，x 由呼叫的人決定，四人左右稍微錯開。</summary>
        private SimPosition PlatformSpot(int slot, float x)
        {
            var index = slot % 4;
            var spread = (index - 1.5f) * 0.8f;
            var y = IsSupport(slot) ? SouthPlatformY : NorthPlatformY;
            return Spot(Center + new Vector2(x + spread, y), 0.4f);
        }

        private void CastLegitimateForce()
        {
            var action = _eastFirst ? ActionId.合法武力_先東 : ActionId.合法武力_先西;
            var x = _eastFirst ? 15 : -15;
            // 〔記錄檔〕讀條的目標位置在首領東邊或西邊 15 米、北邊 10 米。
            Boss.Cast(action, target: null, castTime: LegitimateForceCastShown, omenHeading: 0,
                omenPosition: new Vector3(Scene.BossPosition.X + x, Scene.BossPosition.Y - 10, 0), executeOnFinish: false);
            _host.LogSim($"合法武力：先打{(_eastFirst ? "東" : "西")}半場。");
        }

        private void ResolveLegitimateForce(bool first)
        {
            var east = first == _eastFirst;
            var action = first ? (_eastFirst ? ActionId.合法武力_先東 : ActionId.合法武力_先西) : (_eastFirst ? ActionId.合法武力_後西 : ActionId.合法武力_後東);
            var origin = new Vector2(Scene.BossPosition.X + (east ? 15 : -15), Scene.BossPosition.Y - 10);
            var mechanic = new AreaMechanic($"合法武力（{(east ? "東" : "西")}半場）", ActionArea.Rectangle(LegitimateForceLength, LegitimateForceWidth), origin)
            {
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Fatal,
                Visual = result => Boss.ExecuteActionEffect(action, Boss, 0, result.HitActors, 8, 0.6f),
                Failed = result => Report(MechanicError.Fixed("合法武力", Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            };
            Run(mechanic);
        }

        private void AttachChains()
        {
            for (var support = 0; support < 4; support++)
            {
                var dps = _chainPartner[support];
                if (!IsAlive(support) || !IsAlive(dps))
                {
                    _chainBroken[support] = _chainBroken[dps] = true;
                    continue;
                }
                Arena.Party[support].TetherTo(Arena.Party[dps], ChainTether);
            }
            for (var slot = 0; slot < 8; slot++)
                if (IsAlive(slot))
                    Arena.Party[slot].SetStatus(StatusId.苦痛鎖鏈, ChainSeconds, 0, Boss);
            _host.LogSim("苦痛鎖鏈：" + string.Join("、", Enumerable.Range(0, 4).Select(slot => Roles[slot] + "－" + Roles[_chainPartner[slot]])));
            Poll(0.1, WatchChains, "檢查鎖鏈距離");
        }

        /// <summary>鎖鏈兩端距離 25 米以上就斷。〔BossMod〕</summary>
        private bool WatchChains()
        {
            var any = false;
            for (var support = 0; support < 4; support++)
            {
                if (_chainBroken[support])
                    continue;
                var dps = _chainPartner[support];
                if (!IsAlive(support) || !IsAlive(dps)
                    || Vector2.Distance(Arena.Party[support].JudgementPosition, Arena.Party[dps].JudgementPosition) >= ChainBreakDistance)
                {
                    BreakChain(support);
                    continue;
                }
                any = true;
            }
            return any && Now < ChainAt + ChainSeconds;
        }

        private void BreakChain(int support)
        {
            var dps = _chainPartner[support];
            _chainBroken[support] = _chainBroken[dps] = true;
            if (Arena.Party[support].IsActive)
                Arena.Party[support].CancelTether();
            foreach (var slot in new[] { support, dps })
                if (IsAlive(slot))
                    Arena.Party[slot].RemoveStatus(StatusId.苦痛鎖鏈, Boss);
        }

        /// <summary>5 秒內沒拉斷的鎖鏈每秒打兩端一次並附加易傷〔BossMod〕，所以第二下就會陣亡。</summary>
        private void CheckChains()
        {
            var any = false;
            for (var support = 0; support < 4; support++)
            {
                if (_chainBroken[support])
                    continue;
                any = true;
                var dps = _chainPartner[support];
                foreach (var slot in new[] { support, dps })
                {
                    if (IsAlive(slot))
                        Arena.Party[slot].ExecuteActionEffect(ActionId.苦痛鎖鏈, Arena.Party[slot], null, null, 1, 0.1f);
                    PunishHit(slot, "苦痛鎖鏈", "鎖鏈 5 秒內沒有拉斷（兩人要相距 25 米以上）。", Boss);
                }
            }
            if (any && Now + 1 < ChainAt + ChainSeconds)
                Scheduler.ScheduleAfter(1, CheckChains, "鎖鏈沒拉斷的傷害");
        }

        /// <summary>風紋到期：東風紋往西、西風紋往東擊退 20 米。〔BossMod〕擊退源在角色東邊或西邊 50 米。〔記錄檔〕</summary>
        private void ResolveKnockback()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var actor = Arena.Party[slot];
                var east = _eastWind[slot];
                actor.RemoveStatus(east ? StatusId.東風紋 : StatusId.西風紋, Boss);
                var helper = Helper(5 + slot, actor.Pos + new Vector2(east ? 50 : -50, 0));
                helper.ExecuteActionEffect(ActionId.風紋擊退, actor, null, new[] { actor }, 1, 0.1f);
                // 東風紋往西推（朝向 −π/2），西風紋往東推（朝向 π/2）。
                SimKnockback.Resolve(Scheduler, new[] { actor }, KnockbackEffect.Directional((float)(east ? -Math.PI / 2 : Math.PI / 2), KnockbackDistance, 0.8f));
            }
        }
    }
}
