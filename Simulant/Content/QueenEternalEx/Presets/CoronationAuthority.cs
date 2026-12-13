using Simulant.Content.QueenEternalEx.Data;
using Simulant.Core.Environment;
using Simulant.Game;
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

namespace Simulant.Content.QueenEternalEx.Presets
{
    // 極 永恆女王殲滅戰：訴諸武力、終端發射與原子射線、絕對君權、永恆君權（繁中服分支新增）。
    // 時間與站位取自 ACT 記錄檔（第二次通關），範圍形狀參考 BossMod。
    [PhaseSelectionOrder(4)]
    internal sealed class CoronationAuthority : QueenPreset
    {
        public override string Name => "4 終端發射與絕對君權";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增。時間與站位取自實戰的 ACT 記錄檔（兩次通關），接在土之虛景之後，到永恆君權轉二階段。\n\n" +
            "終端發射：每個人連到場邊四個實體之一，每個實體連兩個人。連 0x10E（較細的那條）的人站該邊的中點，連 0x10F 的人站順時針方向的下一個角落；" +
            "實體停在兩人中間，從場邊橫越場地放直線（寬 12）。同時每個人身上有原子射線（半徑 16 的分散），這八個位置剛好互相隔開。\n\n" +
            "絕對君權：全隊在東北角集合，沿北邊往西、再沿中線往南移動，引導四個一波的圓形（半徑 8）。" +
            "接著四名 DPS 身上大圈、一名治療身上分攤：DPS 散到東西兩側，其他四人吃分攤。再來每個人身上都要有人陪（半徑 3）：DPS 兩兩一組、其他四人一起。" +
            "最後往南擊退 30 米，擊退前站在北邊（或用防擊退）。\n\n" +
            "永恆君權讀完轉二階段（記錄檔兩次通關都在這裡轉階段，沒有冰之虛景）。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
        };

        internal override double StartAt => 245;
        protected override double OpeningLeadIn => 2;

        private const double ProsecutionAt = 249.57;
        private const double CoronationCastAt = 260.83, CoronationIconAt = 262.75, CoronationAt = 263.82, TetherAt = 265.93, RegaliaAt = 276.03;
        /// <summary>
        /// 場邊實體的外觀〔記錄檔〕：264.85 播放動作 0x11D2（場邊出現三角形），之後跟著兩名連線者移動到約 275.7，
        /// 278.1 播放 0x11E0（消失），278.93 實體移除。
        /// </summary>
        private const double EdgeAppearAt = 264.85, EdgeFollowUntil = 275.7, EdgeVanishAt = 278.1, EdgeRemoveAt = 278.93;
        private const uint EdgeAppearTimeline = 0x11D2, EdgeVanishTimeline = 0x11E0;
        private const double EdgeFollowInterval = 0.3;
        private const double RayCastAt = 267.00, RayAt = 269.99, SpreadCastAt = 271.16, SpreadAt = 277.15;
        private const float RegaliaWidth = 12, RegaliaLength = 100, SpreadRadius = 16;
        private const double AuthorityCastAt = 283.32, AuthorityAt = 293.28;
        private static readonly double[] PuddleWaves = { 293.37, 295.38, 297.39, 299.40 };
        private const double PuddleDelay = 3.97;
        private const float PuddleRadius = 8;
        private const double FlareIconAt = 298.28, HeelIconAt = 302.30, FlareAt = 303.38, HeelAt = 307.40;
        private const double KnockbackCastAt = 299.40, KnockbackAt = 314.37;
        private static readonly double[] RaidwideTicks = { 299.98, 301.27, 302.79, 304.31, 305.79, 306.77, 307.80, 308.78, 309.81, 310.80 };
        private const double EternalCastAt = 326.74, EternalAt = 336.73, EndAt = 337.2;

        // 終端發射的四個場邊實體〔記錄檔〕：北（面南）、東（面西）、南（面北）、西（面東）。
        private static readonly float[] EdgeHeadings = { 0, -(float)Math.PI / 2, (float)Math.PI, (float)Math.PI / 2 };
        // 〔記錄檔〕連 0x10E 的人站邊的中點，連 0x10F 的人站順時針方向的下一個角落。
        private static readonly Vector2[] MidSpots = { new Vector2(0, -19), new Vector2(19, 0), new Vector2(0, 18), new Vector2(-19, -1) };
        private static readonly Vector2[] CornerSpots = { new Vector2(19, -19), new Vector2(19, 19), new Vector2(-19, 18), new Vector2(-19, -19) };
        private const uint MidTether = 0x10E, CornerTether = 0x10F;

        // 〔記錄檔〕絕對君權：全隊一起移動的路線（四波圓形各在一處放下）。
        private static readonly Vector2[] PuddlePath = { new Vector2(18, -18), new Vector2(12, -18), new Vector2(4, -18), new Vector2(1, -9) };
        // 大圈與分攤〔記錄檔〕：D1、D3 在西側，D2、D4 在東側，坦克與治療在中間吃分攤。
        private static readonly Vector2[] FlareSpots =
        {
            new Vector2(-0.5f, 2.5f), new Vector2(0.5f, 2.5f), new Vector2(-0.5f, 3.3f), new Vector2(0.5f, 3.3f),
            new Vector2(-12, -7), new Vector2(17, -16), new Vector2(-12, 6), new Vector2(18, 4),
        };
        // 雙人分攤〔記錄檔〕：D1＋D3 在西、D2＋D4 在東，其他四人在中間。
        private static readonly Vector2[] HeelSpots =
        {
            new Vector2(-0.5f, 2.5f), new Vector2(0.5f, 2.5f), new Vector2(-0.5f, 3.3f), new Vector2(0.5f, 3.3f),
            new Vector2(-15.5f, -6.3f), new Vector2(15.5f, -6.3f), new Vector2(-15.5f, -5.7f), new Vector2(15.5f, -5.7f),
        };
        private const float FlareDanger = 6, BootRadius = 6, HeelRadius = 3, KnockbackDistance = 30;

        private readonly SimActor[] _edges = new SimActor[4];
        private readonly int[] _mid = new int[4];
        private readonly int[] _corner = new int[4];
        private int _bootTarget;
        private readonly int[][] _puddleTargets = new int[4][];

        // 輔助施法者：0～7 原子射線、8～11 圓形、12 擊退。
        public CoronationAuthority() : base(13)
        {
        }

        protected override void PrepareExercise()
        {
            // 〔記錄檔〕誰連哪個實體、連哪一種線，每場不同。
            var order = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            for (var i = 0; i < 4; i++)
            {
                _mid[i] = order[i * 2];
                _corner[i] = order[i * 2 + 1];
            }
            _bootTarget = Random.Next(2) == 0 ? 2 : 3;
        }

        protected override void PrepareAdditionalActors(Action ready)
            => AcquireShared("coronation", 4, 18043, Scene.BossNameId, actors =>
            {
                Array.Copy(actors, _edges, 4);
                ready();
            });

        protected override void SchedulePrelude() => ScheduleAtOrNow(-2, SetOpeningEnmity, "開場仇恨");

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + new Vector2(slot % 2 == 0 ? -1.5f : 1.5f, slot < 2 ? -4 : 0), 1);

        private static Vector2 BossXY => new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => MoveAll(slot => InitialPartyPosition(slot), 2, R(TetherAt)), "首領前面");
            ScheduleAutoAttacks(timeline, R(246.5), R(ProsecutionAt));
            AddProsecution(timeline, ProsecutionAt);
            timeline.At(R(CoronationCastAt), () => CastBoss(ActionId.終端發射, 2.7f), "終端發射讀條")
                .At(R(CoronationIconAt), () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Marker(slot, 0x01);
                }, "終端發射的頭標")
                .At(R(CoronationAt), () => Boss.ExecuteActionEffect(ActionId.終端發射, Boss, null, null, 1, 0.1f), "終端發射")
                .At(R(EdgeAppearAt), ShowEdges, "場邊實體出現")
                .At(R(TetherAt), AttachCoronation, "連到場邊的實體")
                .At(R(RayCastAt), () => CastBoss(ActionId.原子射線, 2.7f), "原子射線讀條")
                .At(R(RayAt), () => Boss.ExecuteActionEffect(ActionId.原子射線, Boss, null, null, 1, 0.1f), "原子射線")
                .At(R(SpreadCastAt), CastSpreads, "原子射線的分散")
                .At(R(RegaliaAt), ResolveRegalia, "王法無情")
                .At(R(SpreadAt), ResolveSpreads, "原子射線的分散結算")
                .At(R(EdgeVanishAt), () =>
                {
                    foreach (var edge in _edges)
                        edge?.ActorControl(ActorControlCategory.PlayActionTimeline, EdgeVanishTimeline);
                }, "場邊實體消失")
                .At(R(EdgeRemoveAt), () =>
                {
                    foreach (var edge in _edges)
                        edge?.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                }, "場邊實體移除")
                // 西北角的人沿著北邊走會碰到首領的判定圈，繞路時走出場地（2026-12-12 H1 因此摔落）；改從場中繞過去。
                .At(R(SpreadAt) + 0.5, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                    {
                        if (!IsAlive(slot))
                            continue;
                        var from = Arena.Party[slot].Pos;
                        var to = Center + PuddlePath[0] + Offset(slot);
                        var waypoints = SegmentDistanceToBoss(from, to) < BossAvoidRadius ? new[] { Center + new Vector2(0, -8) } : new Vector2[0];
                        MoveVia(slot, waypoints, Spot(to, 0.2f), R(AuthorityAt) - 1, R(PuddleWaves[0]) + 0.1);
                    }
                }, "到東北角集合")
                .At(R(AuthorityCastAt), () =>
                {
                    CastBoss(ActionId.絕對君權, 9.7f);
                    MapEffect(3, 0x00080004);
                }, "絕對君權讀條")
                .At(R(AuthorityAt), () =>
                {
                    Boss.ExecuteActionEffect(ActionId.絕對君權, Boss, null, null, 1, 0.1f);
                    MapEffect(3, 0x00020001);
                }, "絕對君權");
            for (var w = 0; w < PuddleWaves.Length; w++)
            {
                var wave = w;
                timeline.At(R(PuddleWaves[wave]), () => CastPuddles(wave), "絕對君權的圓形")
                    .At(R(PuddleWaves[wave] + PuddleDelay), () => ResolvePuddles(wave), "絕對君權的圓形結算");
                // 放完一波就往下一個點走（最後一波之後各自去大圈或分攤的位置）。
                if (wave + 1 < PuddlePath.Length)
                    timeline.At(R(PuddleWaves[wave]) + 0.1, () => MoveAll(slot => Spot(Center + PuddlePath[wave + 1] + Offset(slot), 0.2f),
                        R(PuddleWaves[wave + 1]) - 0.1, R(PuddleWaves[wave + 1]) + 0.1, urgent: true), "帶著圓形移動");
            }
            timeline.At(R(PuddleWaves[3]) + 0.1, () => MoveAll(slot => Spot(Center + FlareSpots[slot], 0.3f), R(FlareAt) - 0.6, R(FlareAt) + 0.2, urgent: true), "大圈與分攤的位置")
                .At(R(FlareIconAt), MarkFlares, "大圈與分攤的頭標")
                .At(R(KnockbackCastAt), () =>
                {
                    Boss.ExecuteActionEffect(ActionId.絕對君權_全體開始, Boss, null, null, 1, 0.1f);
                    Helper(12, BossXY).Cast(ActionId.絕對君權_擊退, target: Helpers[12], castTime: 14.7f, omenHeading: 0, executeOnFinish: false);
                }, "絕對君權的擊退讀條")
                .At(R(HeelIconAt), () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                        Marker(slot, 0x37);
                }, "雙人分攤的頭標")
                .At(R(FlareAt), ResolveFlares, "大圈與分攤")
                .At(R(FlareAt) + 0.2, () => MoveAll(slot => Spot(Center + HeelSpots[slot], 0.2f), R(HeelAt) - 0.6, R(HeelAt) + 0.2, urgent: true), "雙人分攤的位置")
                .At(R(HeelAt), ResolveHeels, "雙人分攤")
                .At(R(HeelAt) + 0.3, () => MoveAll(slot => Spot(Center + new Vector2(-4.5f + slot * 1.3f, -15), 0.3f), R(KnockbackAt) - 1, R(KnockbackAt) + 2, urgent: true), "擊退前站到北邊")
                .At(R(KnockbackAt), ResolveKnockback, "絕對君權的擊退")
                .At(R(KnockbackAt) + 2.5, () => MoveAll(slot => InitialPartyPosition(slot), R(EternalCastAt), R(EndAt)), "回到首領前面")
                .At(R(EternalCastAt), () =>
                {
                    CastBoss(ActionId.永恆君權, 9.7f);
                    MapEffect(3, 0x00080004);
                }, "永恆君權讀條")
                .At(R(329.73), () => MapEffect(1, 0x00800040), "永恆君權的場地效果")
                .At(R(332.76), () => MapEffect(1, 0x02000100), "永恆君權的場地效果")
                .At(R(334.77), () => MapEffect(1, 0x08000400), "永恆君權的場地效果")
                .At(R(EternalAt), () => Boss.ExecuteActionEffect(ActionId.永恆君權, Boss, null, null, 1, 0.1f), "永恆君權")
                .At(R(EternalAt + 0.27), () => Raidwide(ActionId.永恆君權_全體), "永恆君權的全體傷害")
                .At(R(EndAt), Complete, "一階段結束");
            foreach (var at in RaidwideTicks)
                timeline.At(R(at), () => Helper(12, BossXY).ExecuteActionEffect(ActionId.絕對君權_全體, Helpers[12], null, AliveParty, 8, 0.1f), "絕對君權的全體傷害");
            return timeline;
        }

        private const float BossAvoidRadius = 7;

        private static float SegmentDistanceToBoss(Vector2 a, Vector2 b)
        {
            var p = BossXY;
            var ab = b - a;
            var lengthSquared = ab.LengthSquared();
            var t = lengthSquared < 1e-6f ? 0 : Math.Max(0, Math.Min(1, Vector2.Dot(p - a, ab) / lengthSquared));
            return Vector2.Distance(a + ab * t, p);
        }

        private static Vector2 Offset(int slot) => new Vector2((slot % 4 - 1.5f) * 0.6f, (slot / 4 - 0.5f) * 0.6f);

        // ── 終端發射與原子射線 ──

        private void ShowEdges()
        {
            for (var i = 0; i < 4; i++)
            {
                var edge = _edges[i];
                if (edge == null)
                    continue;
                edge.ActorSetPos(new Vector3(EdgePosition(i, null), 0), EdgeHeadings[i]);
                edge.ActorControl(ActorControlCategory.PlayActionTimeline, EdgeAppearTimeline);
            }
        }

        /// <summary>連線之後場邊實體跟著兩名連線者移動（記錄檔約每 0.3 秒更新一次位置）。</summary>
        private void FollowEdges(int remaining)
        {
            if (remaining <= 0)
                return;
            for (var i = 0; i < 4; i++)
                _edges[i]?.ActorSetPos(new Vector3(EdgePosition(i, null), 0), EdgeHeadings[i]);
            Scheduler.ScheduleAfter(EdgeFollowInterval, () => FollowEdges(remaining - 1), "場邊實體跟著連線者");
        }

        private void AttachCoronation()
        {
            var follows = (int)((EdgeFollowUntil - TetherAt) / EdgeFollowInterval);
            Scheduler.ScheduleAfter(EdgeFollowInterval, () => FollowEdges(follows), "場邊實體跟著連線者");
            for (var i = 0; i < 4; i++)
            {
                var edge = _edges[i];
                if (edge == null)
                    continue;
                edge.ActorSetPos(new Vector3(EdgePosition(i, null), 0), EdgeHeadings[i]);
                if (IsAlive(_mid[i]))
                    Arena.Party[_mid[i]].TetherTo(edge, MidTether);
                if (IsAlive(_corner[i]))
                    Arena.Party[_corner[i]].TetherTo(edge, CornerTether);
                Move(_mid[i], Spot(Center + MidSpots[i], 0.3f), R(RegaliaAt) - 1.5, R(SpreadAt) + 0.3, urgent: true);
                Move(_corner[i], Spot(Center + CornerSpots[i], 0.3f), R(RegaliaAt) - 1.5, R(SpreadAt) + 0.3, urgent: true);
            }
            _host.LogSim("終端發射：" + string.Join("、", Enumerable.Range(0, 4).Select(i =>
                $"{"北東南西"[i]}邊 {Roles[_mid[i]]}（中點）＋{Roles[_corner[i]]}（角落）")));
        }

        /// <summary>場邊實體的位置：在自己那一邊上，沿邊的座標是兩名連線者的平均（記錄檔：剛好在兩人中間）。</summary>
        private Vector2 EdgePosition(int edge, PartySnapshot snapshot)
        {
            var partners = new[] { _mid[edge], _corner[edge] }.Where(slot => snapshot == null ? IsAlive(slot) : !snapshot.IsDead(slot))
                .Select(slot => (snapshot?.Get(slot).Position ?? Arena.Party[slot].Pos) - Center).ToArray();
            var along = partners.Length == 0 ? 0 : (edge % 2 == 0 ? partners.Average(p => p.X) : partners.Average(p => p.Y));
            along = Math.Max(-20, Math.Min(20, along));
            switch (edge)
            {
                case 0: return Center + new Vector2(along, -20);
                case 1: return Center + new Vector2(20, along);
                case 2: return Center + new Vector2(along, 20);
                default: return Center + new Vector2(-20, along);
            }
        }

        /// <summary>王法無情：從四個場邊實體橫越場地的直線（寬 12、長 100），打到就陣亡。〔BossMod〕</summary>
        private void ResolveRegalia()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hitBy = new int[8];
            for (var i = 0; i < 4; i++)
            {
                var edge = _edges[i];
                var origin = EdgePosition(i, snapshot);
                edge?.ActorSetPos(new Vector3(origin, 0), EdgeHeadings[i]);
                var hits = snapshot.InArea(ActionArea.Rectangle(RegaliaLength, RegaliaWidth), origin, EdgeHeadings[i]).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                edge?.ExecuteActionEffect(ActionId.王法無情, edge, EdgeHeadings[i], hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits)
                    hitBy[member.Slot]++;
                foreach (var slot in new[] { _mid[i], _corner[i] })
                    if (Arena.Party[slot].IsActive)
                        Arena.Party[slot].CancelTether();
            }
            for (var slot = 0; slot < 8; slot++)
                if (hitBy[slot] > 0)
                    PunishHit(slot, "王法無情", "站在場邊實體的直線上。", Boss, lethal: true);
        }

        private void CastSpreads()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                Marker(slot, 0x22B);
                Helper(slot, Center).Cast(ActionId.原子射線_分散, target: Arena.Party[slot], castTime: 5.7f, executeOnFinish: false);
            }
        }

        /// <summary>原子射線：每個人身上半徑 16 的分散，打到別人就受罰。〔BossMod〕</summary>
        private void ResolveSpreads()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hitBy = new int[8];
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var hits = snapshot.InArea(ActionArea.Circle(SpreadRadius), snapshot.Get(slot).Position, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Helpers[slot].ExecuteActionEffect(ActionId.原子射線_分散, Arena.Party[slot], null, hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits.Where(member => member.Slot != slot))
                    hitBy[member.Slot]++;
            }
            for (var slot = 0; slot < 8; slot++)
                if (hitBy[slot] > 0)
                    PunishHit(slot, "原子射線", "離別人的分散太近（半徑 16）。", Boss, lethal: hitBy[slot] >= 2);
        }

        // ── 絕對君權 ──

        /// <summary>每一波四個圓形（半徑 8），放在隨機四個人腳下（記錄檔：全隊集合時四個都疊在一起）。</summary>
        private void CastPuddles(int wave)
        {
            var targets = Enumerable.Range(0, 8).Where(IsAlive).OrderBy(_ => Random.Next()).Take(4).ToArray();
            _puddleTargets[wave] = targets;
            var positions = targets.Select(slot => Arena.Party[slot].JudgementPosition).ToArray();
            _puddlePositions[wave] = positions;
            for (var i = 0; i < positions.Length; i++)
                CastGroundAt(8 + i, positions[i]);
        }

        private readonly Vector2[][] _puddlePositions = new Vector2[4][];

        private void CastGroundAt(int helper, Vector2 position)
            => Helper(helper, position).Cast(ActionId.絕對君權_圓形, target: null, castTime: 3.7f, omenPosition: new Vector3(position, 0), executeOnFinish: false);

        private void ResolvePuddles(int wave)
        {
            var positions = _puddlePositions[wave];
            if (positions == null)
                return;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hitBy = new int[8];
            for (var i = 0; i < positions.Length; i++)
            {
                var hits = snapshot.InArea(ActionArea.Circle(PuddleRadius), positions[i], 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Helper(8 + i, positions[i]).ExecuteActionEffect(ActionId.絕對君權_圓形, Helpers[8 + i], null, hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits)
                    hitBy[member.Slot]++;
            }
            for (var slot = 0; slot < 8; slot++)
                if (hitBy[slot] > 0)
                    PunishHit(slot, "絕對君權的圓形", "沒有離開腳下的圓形（半徑 8）。", Boss, lethal: hitBy[slot] >= 2);
        }

        private void MarkFlares()
        {
            for (var slot = 4; slot < 8; slot++)
                Marker(slot, 0x57);
            Marker(_bootTarget, 0xA1);
        }

        /// <summary>
        /// DPS 的大圈：距離越近傷害越高〔BossMod：半徑 15 的衰減〕，這裡把 6 米內的人當成受罰〔推論〕；記錄檔裡相鄰的兩名 DPS 約隔 13 米。
        /// 治療的分攤（半徑 6）至少要四個人。〔BossMod〕
        /// </summary>
        private void ResolveFlares()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var slot = 4; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var hits = snapshot.InArea(ActionArea.Circle(FlareDanger), snapshot.Get(slot).Position, 0).Where(member => !PartySnapshot.IsDead(member) && member.Slot != slot).ToArray();
                Arena.Party[slot].ExecuteActionEffect(ActionId.絕對君權_大圈, Arena.Party[slot], null, hits.Select(member => member.Actor).Append(Arena.Party[slot]), 8, 0.1f);
                foreach (var member in hits)
                    PunishHit(member.Slot, "絕對君權的大圈", $"離 {Roles[slot]} 的大圈太近。", Boss);
            }
            if (IsAlive(_bootTarget))
            {
                var members = snapshot.InArea(ActionArea.Circle(BootRadius), snapshot.Get(_bootTarget).Position, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Arena.Party[_bootTarget].ExecuteActionEffect(ActionId.絕對君權_分攤, Arena.Party[_bootTarget], null, members.Select(member => member.Actor), 8, 0.1f);
                if (members.Length < 4)
                    foreach (var member in members)
                        PunishHit(member.Slot, "絕對君權的分攤", $"{Roles[_bootTarget]} 的分攤不到四個人。", Boss);
                foreach (var member in members.Where(member => member.Slot >= 4))
                    PunishHit(member.Slot, "絕對君權的分攤", "身上有大圈還去吃分攤。", Boss, lethal: true);
            }
        }

        /// <summary>雙人分攤：每個人半徑 3 內要有別人，否則受罰。〔BossMod〕</summary>
        private void ResolveHeels()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var near = snapshot.InArea(ActionArea.Circle(HeelRadius), snapshot.Get(slot).Position, 0).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Arena.Party[slot].ExecuteActionEffect(ActionId.絕對君權_雙人, Arena.Party[slot], null, near.Select(member => member.Actor), 8, 0.1f);
                if (near.Length < 2)
                    PunishHit(slot, "絕對君權的雙人分攤", "身邊 3 米內沒有人一起分攤。", Boss, lethal: true);
            }
        }

        /// <summary>往南擊退 30 米〔BossMod〕；可以用防擊退。被推出場地會摔落。</summary>
        private void ResolveKnockback()
        {
            Helper(12, BossXY).ExecuteActionEffect(ActionId.絕對君權_擊退, Helpers[12], 0, AliveParty, 8, 0.1f);
            SimKnockback.Resolve(Scheduler, AliveParty.ToArray(), KnockbackEffect.Directional(0, KnockbackDistance, 1.2f));
        }
    }
}
