using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(2.1)]
    internal sealed class P21钻石星尘 : U7aPreset
    {
        private readonly IcePuddles _icePuddles = new IcePuddles();

        public override PhaseData Phase => Scene.P2;
        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, 0, lightForm: false, ready: ready);

        public override string Name => "P2-1 鑽石星塵";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description => "鋼鐵月環 + 扇形/冰花，擊退後分攤放圈，處理背對、滑冰、雙劍技。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            // 繁中服移植時新增，規則依使用者說明與日服巨集。
            new CheckBoxOption(nameof(JpStyle), "日野打法", false,
                "散開：MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北，一人一個方位；" +
                "第一波冰花與點名圈同軸時全員順時針轉 45 度。擊退：MT 組去 1、A、4、D，ST 組去 B、2、C、3。" +
                "取消勾選時使用原本的國服走法。"),
            new CheckBoxOption(nameof(JpBothCounterclockwise), "日野：一組逆時針時另一組也逆時針", false,
                "只在勾選「日野打法」時有效。分身在其中一組的左手 45 度時，預設是那一組逆時針、另一組照常順時針（野隊常用）；" +
                "勾選後兩組一起逆時針。")
        };

        [SimOption(IsOptional = true)] public bool JpBothCounterclockwise { get; set; }

        [SimOption(IsOptional = true)] public bool JpStyle { get; set; }
        // 方位編號 0 為北，遞增為逆時針（1 西北、2 西、3 西南、4 南、5 東南、6 東、7 東北）。
        private static readonly int[] JpDirection = { 0, 4, 2, 6, 3, 5, 1, 7 };

        // 各組被擊退到的方位。國服：MT 組取第一波冰花軸線上北、西北、西、西南的一端。
        // 日野：MT 組去 A（北）、4（西北）、D（西）、1（東北），所以只有東北–西南這條軸線兩組對調。
        private int GroupDirection(int group)
            => JpStyle && First == 3 ? (group == 0 ? 7 : 3) : First + group * 4;

        // 以正北為 0 度、逆時針為正的極座標（日野打法的站位用角度描述）。
        private static Vector2 AtDegrees(int angle, float radius) => Polar(radius, π + angle.Deg());

        private const double SouthernJumpAt = -1.367;

        protected override double OpeningLeadIn => -SouthernJumpAt;

        public P21钻石星尘() : base(24, 9707)
        {
        }

        protected override void PrepareExercise()
            => AssignPositions(Random.Next(2) == 0, Random.Next(2) == 0,
                Random.Next(2) == 0, Random.Next(4), Random.Next(8), Random.Next(8));

        protected override SimPosition InitialPartyPosition(int slot) => OpeningArea(Center, slot);

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(SouthernJumpAt, () =>
            {
                Scene.Shiva.ActorControl(ActorControlCategory.SetModelState, 4);
                Scene.SetTankTarget(Scene.Shiva);
            }, "冰巫女仇恨及初始形態");
            ScheduleAtOrNow(SouthernJumpAt, () => ShivaActions.StartJump(Scene.Shiva, SouthernLanding, 0), "冰巫女跳向南側");
            ScheduleAtOrNow(SouthernJumpAt + P2Schedule.SouthUpdateDelay, () => ShivaActions.FinishJump(Scene.Shiva, SouthernLanding, 0), "冰巫女在南側落地");
            ScheduleAtOrNow(-0.455, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            // 日野打法：開場到分配頭標（13.165 秒）之前，隊員固定站在八方站位上，不隨意走動（繁中服分支新增）。
            if (JpStyle)
                ScheduleAtOrNow(SouthernJumpAt, () => MoveAll(slot => OpeningArea(Center, slot), 0.3, 13.1), "日野：固定在八方站位");
        }

        private const float MaxTolerance = 2;
        private static readonly int[] Cardinal = { 0, 6, 2, 4, 2, 4, 0, 6 };
        private static readonly (int Start, int Step)[] TrailAngles =
        {
            (160, -32), (135, -25), (90, -20), (45, 25)
        };

        internal bool Axe { get; private set; }
        internal bool FrontFirst { get; private set; }
        internal bool SecondSafeBehind => !FrontFirst;
        internal bool ReflectionOnKnockbackAxis => TrailCase == 0;
        internal int First { get; private set; }
        internal int Reflection { get; private set; }
        internal int Gaze { get; private set; }
        internal int[] Marked { get; private set; }
        internal int[] Unmarked { get; private set; }
        internal int[] IcicleDirections { get; private set; }

        internal void AssignPositions(bool axe, bool frontFirst, bool markersOnDamageDealers, int first, int reflection, int gaze)
        {
            Axe = axe;
            FrontFirst = frontFirst;
            First = first % 4;
            Reflection = reflection;
            Gaze = gaze;
            Marked = Enumerable.Range(markersOnDamageDealers ? 4 : 0, 4).ToArray();
            Unmarked = Enumerable.Range(markersOnDamageDealers ? 0 : 4, 4).ToArray();
            IcicleDirections = new[] { First, First + 4 }.Concat(Enumerable.Range(0, 8).Where(dir => dir % 2 != First % 2))
                .Concat(new[] { (First + 2) % 8, (First + 6) % 8 }).ToArray();
        }

        // 日野打法開場的八方站位（繁中服分支新增，依使用者要求）：每人站在自己方位的正中、離場中 6 米，誤差很小，
        // 一眼看得出誰在哪個方位、之後有沒有轉 45 度。原本是離場中 4 米、可偏 2 米的一團。半徑是自訂的，沒有實戰依據。
        private const float JpOpeningRadius = 6;

        internal SimPosition OpeningArea(Vector2 center, int slot)
            => JpStyle
                ? SimPosition.AnnularSector(center, JpOpeningRadius, JpDirection[slot].Dir8ToRad(), 0.25f, 1.5.Deg())
                : SimPosition.Ellipse(center + PolarDir8(4, P2SpreadDir8[slot]), MaxTolerance);

        internal SimPosition KickArea(Vector2 center, int slot)
        {
            var marked = Marked.Contains(slot);
            var radius = Axe ? (marked ? 19.2f : 17f) : marked ? 3.4f : 1.7f;
            var tolerance = Axe ? (marked ? 0.65f : 0.7f) : marked ? 0.5f : 0.65f;
            // 钢铁的站位离场心较远，按扇环角点不超过两米预先限幅。
            var angle = Axe ? (marked ? 5.55 : 6.19) : marked ? 7 : 9;
            return BaitArea(center, slot, marked, radius, tolerance, angle);
        }

        internal SimPosition IceMarkerArea(Vector2 center, int slot)
        {
            if (!Marked.Contains(slot))
                return BaitArea(center, slot, false, Axe ? 4.75f : 1.7f, 0.65f, 9);

            // 远端冰花的双十字需要给两处击退落点留出横向通道。
            return BaitArea(center, slot, true, Axe ? 19.2f : 8.05f, 0.55f, Axe ? 1.55 : 3.1);
        }

        private double KnockbackHeading(int group) => GroupDirection(group).Dir8ToRad();

        internal SimPosition KnockbackArea(Vector2 center, int group)
        {
            const float inner = 4;
            // 击退十二米后接近二十米电网，外沿留五厘米用于坐标量化。
            const float outer = 7.95f;
            return SimPosition.AnnularSector(center, (inner + outer) / 2, KnockbackHeading(group), (outer - inner) / 2, 10.Deg());
        }

        internal SimPosition FlowerDodgeArea(Vector2 center, int group)
            => SimPosition.AnnularSector(center, 17.35f, KnockbackHeading(group), 0.38f, 2.8.Deg());

        private int TrailCase => Mod(Reflection - First, 4);

        private int TrailIndex(int group)
        {
            var relative = Mod(Reflection - GroupDirection(group), 8);
            return relative >= 4 ? 0 : 1;
        }

        // 日野打法中兩組相向而行的情況：分身在其中一組的左手 45 度。位置依使用者提供的攻略影片截圖量得。
        // 以分身方位為 0 度（逆時針為正）：逆時針那組從 45 度走到約 105 度（每次約 20 度），
        // 順時針那組從 225 度走到 180 度（每次 15 度），滑冰點一個在分身處，另一個在約 150 度的空檔。
        private bool JpConverging => JpStyle && !JpBothCounterclockwise && TrailCase == 3;
        private const int JpCounterclockwiseStep = 20;
        private const int JpClockwiseStep = 15;
        private const int JpFrontAngle = 150;
        private const float JpFrontRadius = 17;

        private int StackAngle(int route, int wave)
        {
            var angles = TrailAngles[TrailCase];
            // 日野：左手 45 度有分身的那一組（路線 0）逆時針，另一組（路線 1）順時針，兩組都慢速移動（使用者說明）。
            if (JpConverging)
                return route == 1 ? angles.Start - 180 - JpClockwiseStep * wave : angles.Start + JpCounterclockwiseStep * wave;
            return angles.Start + angles.Step * wave - 180 * route;
        }

        internal SimPosition StackArea(Vector2 center, int group, int wave)
        {
            var route = TrailIndex(group);
            var radius = TrailCase == 0 ? 16f : TrailCase == 3 || TrailCase == 2 && route == 1 ? 18.75f : 18f;
            var heading = StackAngle(route, wave).Deg().ToWorldHeading(ReflectionHeading);
            return SimPosition.AnnularSector(center, radius, heading, radius == 18.75f ? 1.15f : 1.2f, 3.3.Deg());
        }

        internal bool StartsBehind(int group) => Math.Abs(StackAngle(TrailIndex(group), 3)) < 90;

        internal bool IsBehind(Vector2 center, Vector2 position) => Vector2.Dot(position - center, PolarDir8(1, Reflection)) > 0;

        private Vector2 IceOffset(float slot, bool behind)
        {
            if (JpConverging && !behind)
            {
                var point = AtDegrees(Reflection * 45 + JpFrontAngle, JpFrontRadius);
                var outward = Vector2.Normalize(point);
                return point + new Vector2(outward.Y, -outward.X) * ((slot - 3.5f) * 0.3f);
            }

            var side = behind ? 1 : -1;
            // 同轴时两侧落点横向让开冰圈，给正式滑冰留出穿场通道。
            var aligned = ReflectionOnKnockbackAxis;
            var shift = aligned ? 4.1f * side : 0;
            var distance = aligned ? 15.95f : 16.15f;
            return PolarDir8(distance * side, Reflection) + PolarDir8((slot - 3.5f) * 0.14f + shift, Reflection + 2);
        }

        internal SimPosition IceArea(Vector2 center, int slot, bool behind)
            => SimPosition.Ellipse(center + IceOffset(slot, behind), 1.04f, 0.8f, Reflection.Dir8ToRad());

        internal SimPosition IceStartArea(Vector2 center, int group)
        {
            // 日野相向而行時，兩組放完圈後順著各自的方向再往前走到空檔等待滑冰，不回頭穿過自己的圈。
            if (JpConverging)
                return SimPosition.Ellipse(center + AtDegrees(Reflection * 45 + JpFrontAngle, JpFrontRadius), 1.5f);

            var behind = StartsBehind(group);
            var offset = IceOffset(3.5f, behind);
            var dir8 = behind ? Reflection : Reflection + 4;
            var lateral = PolarDir8(1, dir8 + 2);
            // 同轴与垂轴时，移动起滑区中心给残留留出通道。镜像背后的同轴区域还要留出第一刀的角度。
            if (ReflectionOnKnockbackAxis)
            {
                offset += lateral * 0.5f;
                if (behind)
                    return SimPosition.Ellipse(center + offset + PolarDir8(1.4f, dir8), 2, 1.7f, Reflection.Dir8ToRad());
            }
            else if (TrailCase == 2)
                offset -= lateral * (behind ? 0.75f : 0.45f);
            return SimPosition.Ellipse(center + offset, 2);
        }

        internal SimPosition RayGatherArea(Vector2 center, float hitboxRadius)
        {
            var side = IceOffset(3.5f, SecondSafeBehind);
            var radius = Math.Max(1, hitboxRadius + 0.5f);
            var radialTolerance = Math.Min(1.6f, radius - 0.5f);
            // 集合区对齐近战突进落点；半径 8.5 米时，径向 ±1.6 米、角度 ±3° 的外侧角点距中点约 1.67 米。
            return SimPosition.AnnularSector(center, radius, side.Heading(), radialTolerance, 3.Deg());
        }

        private SimPosition BaitArea(Vector2 center, int slot, bool marked, float radius, float radialTolerance, double angleTolerance)
        {
            var parity = (First % 2) ^ (marked ? 1 : 0);
            if (JpStyle)
            {
                // 日野：一人一個方位；自己的方位與需要的正/斜方位不符時（第一波冰花與點名圈同軸），順時針轉 45 度。
                var direction = JpDirection[slot];
                if (direction % 2 != parity)
                    direction = (direction + 7) % 8;
                return SimPosition.AnnularSector(center, radius, direction.Dir8ToRad(), radialTolerance, angleTolerance.Deg());
            }
            return SimPosition.AnnularSector(center, radius, (Cardinal[slot] + parity).Dir8ToRad(), radialTolerance, angleTolerance.Deg());
        }

        private const ushort HeavenlyStrikeKnockback = 156;
        private const StatusId ThinIce = StatusId.冰面;
        private const StatusId WeaponState = StatusId.武器状态;
        private const StatusId GazeStun = StatusId.眩晕;
        private const int FlowerHelper = 8;
        private const int ConeHelper = 20;
        private const double KnockbackStartsAt = 26.372;
        private const double GazeAt = 38.040;
        private const double IceFloorAt = 38.162;
        private const double FirstSlideAt = 41.49;
        private const double FirstSword = 44.529;
        private const double SecondSlideAt = 44.59;
        private const double SecondSword = 46.654;
        private const double BossAppearsAt = 50.247;
        private const double SlideDuration = 1.73;
        private const int StackRounds = 4;
        private static double StackHitAt(int wave) => 29.652 + 1.560 * wave;
        private static double PuddleSpawnAt(int wave) => 30.535 + 1.608 * wave;
        private static double PuddleFadeAt(int wave) => 41.259 + 1.566 * wave;
        private static double PuddleRemovalAt(int wave) => wave == StackRounds - 1 ? 48.982 : 44.579 + 1.602 * wave;
        private static readonly ActionArea FlowerCross = ActionArea.Cross(40, 5);
        private static readonly ActionArea FlowerCircle = ActionArea.Circle(5);
        private readonly Vector2[] _flowers = new Vector2[4];
        private readonly bool[] _flowerActive = new bool[4];
        // 兩組罪神聖分攤目前點在誰身上；開場為 H1、H2。
        private readonly int[] _stackTargets = { 2, 3 };
        private readonly bool[] _sliding = new bool[8];
        private SimActor _reflection;
        private bool _bossAppeared;
        private int _lateWalkBackSlot = -1;
        private float _rayHeading;

        private Vector2 ReflectionPoint => Center + PolarDir8(10, Reflection);
        private float ReflectionHeading => (float)(Reflection + 4).Dir8ToRad();
        private Vector2 GazePoint => Center + PolarDir8(20, Gaze);
        private float GazeHeading => (float)(Gaze + 4).Dir8ToRad();
        private static Vector2 SouthernLanding => Center + new Vector2(0, 5);

        protected override void PrepareAdditionalActors(Action ready)
            => Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17824,
                BNpcNameId = 13554,
                ModelCharaId = Scene.LightShivaModel,
                LayoutId = 0xA55BF9,
                EventId = _host.ZoneService.ContentDirectorId,
                Pos = new Vector3(Center, 0),
                Heading = 0,
                // 镜像提前在场中生成，显现时留在原位。
                DisplayFlags = 0x6000B,
                EnemyListVisibility = false
            }, actor =>
            {
                _reflection = actor;
                ready();
            });

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            AddOpening(timeline);
            AddKickAndIceMarkers(timeline);
            AddKnockbackAndFlowers(timeline);
            AddStackTrail(timeline);
            AddGazeAndIce(timeline);
            AddSwords(timeline);
            AddRay(timeline);
            timeline.At(63.55, Complete, "鑽石星塵及神聖射線結束");
            return timeline;
        }

        private void AddOpening(SimTimeline timeline)
        {
            foreach (var time in new[] { 52.290, 60.400, 63.388 })
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            timeline.At(0, () =>
            {
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, πf, 90);
                CastFrom(Scene.Shiva, ActionId.镜中显影, 2.7f, πf);
            }, "本體轉向場中，鏡中顯影讀條");
            timeline.At(2.923, () => Scene.Shiva.ExecuteActionEffect(ActionId.镜中显影, Scene.Shiva, null, null, 1, 2.1f), "鏡中顯影結算");
            timeline.At(5.020, () => Scene.PlayMapEffect(0, 2, 1), "鏡中顯影場地變化");
            timeline.At(5.091, () =>
            {
                CastFrom(Scene.Shiva, ActionId.钻石星尘, 4.7f);
                Voice(Scene.Shiva, 8205523);
            }, "鑽石星塵讀條及語音");
            timeline.At(6.061, () =>
            {
                Play(_reflection, 4566);
                _reflection.SetEnemyListVisibility(true);
            }, "巫女的映象顯現");
            timeline.At(9.111, () => Scene.PlayMapEffect(0, 8, 4), "鏡中顯影場效結束");
            timeline.At(10.079, () =>
            {
                Scene.Shiva.ExecuteActionEffect(ActionId.钻石星尘, Scene.Shiva, null, Scene.Party, 8, 2.6f);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                IncomingHit(ActionId.钻石星尘, AliveParty);
            }, "鑽石星塵全屏傷害");
        }

        private void AddKickAndIceMarkers(SimTimeline timeline)
        {
            for (var wave = 0; wave < 3; wave++)
            {
                var first = wave == 2 ? 6 : 2 * wave;
                var count = wave == 1 ? 4 : 2;
                AddIcicles(timeline, first, count, P2Schedule.FirstIcicleAt + 4.0345 * wave, 21.709 + 3.9955 * wave);
            }
            var kick = Axe ? ActionId.阔斧回旋踢 : ActionId.镰形回旋踢;
            var kickHitAt = P2Schedule.KickHitAt(Axe);
            var tsunamiAt = P2Schedule.TsunamiAt(Axe);
            timeline.At(P2Schedule.KickCastAt(Axe), () =>
            {
                _reflection.ActorMove(_reflection.Pos3D, πf, 90);
                CastFrom(_reflection, kick, 5.7f, πf);
                Scene.Yell(_reflection, Axe ? 8205519u : 8205520u, 13554, Axe ? (ushort)18187 : (ushort)18188);
            }, "分身斧踢或鐮踢讀條與喊話");
            timeline.At(13.165, () =>
            {
                Scene.Shiva.SetTargetable(false);
                foreach (var slot in Marked)
                    Icon(slot, 345);
                MoveAll(slot => KickArea(Center, slot), kickHitAt - 0.6, tsunamiAt + 0.03);
            }, "本體不可選中，分配冰石頭標和扇形站位");
            timeline.At(13.247, () => Play(Scene.Shiva, 4581), "本體隱去");
            timeline.At(14.018, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 249), "迴旋踢模型屬性");
            timeline.At(kickHitAt, () =>
            {
                ShivaActions.Kick(this, _reflection, kick, Axe ? ActionArea.Circle(16) : ShivaActions.KickDonut);
                foreach (var slot in Marked)
                    Move(slot, IceMarkerArea(Center, slot), 21.02, 21.30, urgent: true);
                // 繁中服分支（2026-12-15，使用者回報）：無標四人在斧踢／鐮踢結算後就立刻往場中走〔攻略〕「讀條完後要立刻走回場中，否則可能吃到外圍 AOE」。
                // 原本等到扇形鎖定才走：斧踢時站在 16.5 米外的人要在 1.77 秒內走約 13 米，超過跑速（6 米／秒），
                // 引導扇形的位置又在第一批冰柱（21.709，半徑 10）裡面，MT 在全程裡被冰柱打到。
                // 沿自己的方向往內走，扇形朝向不變；扇形打離中心最近的四人，有標的四人同時往外，選中的人也不變。
                foreach (var slot in Unmarked)
                    Move(slot, IceMarkerArea(Center, slot), 21.52, 21.72, urgent: true);
            }, "斧踢或鐮踢結算與冰石外放");
            timeline.At(tsunamiAt, () =>
            {
                Scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(Scene.Party), Center, ConeHelper, Unmarked));
                foreach (var slot in Unmarked)
                    Move(slot, IceMarkerArea(Center, slot),
                        21.52, 21.72, urgent: true);
            }, "無標四人引導扇形後躲開首批冰柱");
            timeline.At(20.355, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 252), "恢復映象模型屬性");
            timeline.At(21.288, ResolveIceMarkers, "四枚冰石結算並鎖定冰花中心");
        }

        private void AddKnockbackAndFlowers(SimTimeline timeline)
        {
            timeline.At(21.74, () => MoveAll(slot => KnockbackArea(Center, slot % 2), 25.24, KnockbackStartsAt, urgent: true),
                "兩隊就位等待天降一擊");
            timeline.At(22.432, () => _reflection.ExecuteActionEffectAt(ActionId.跳跃_光, new Vector3(ReflectionPoint, -0.0153f),
                (float)Reflection.Dir8ToRad(), 1.6f), "映象跳向場邊");
            timeline.At(23.138, () => _reflection.ActorSetPos(new Vector3(ReflectionPoint, 0), ReflectionHeading), "映象跳躍落地");
            timeline.At(23.361, () =>
            {
                Scene.Shiva.ActorSetPos(new Vector3(Center, 0), 0);
                CastFlowers();
            }, "本體回到場中，四組冰針開始讀條");
            timeline.At(23.447, () => Play(Scene.Shiva, 7747), "本體在中央顯現");
            timeline.At(23.768, () => CastFrom(_reflection, ActionId.罪神圣_读条, 4.7f, ReflectionHeading), "罪神聖讀條");
            timeline.At(25.582, HeavenlyStrike, "天降一擊結算");
            timeline.At(28.387, ResolveFlowers, "四個冰花的圓形和雙十字結算");
        }

        private void AddStackTrail(SimTimeline timeline)
        {
            timeline.At(28.43, () => MoveToStack(0), "冰花結算後開始第一輪分攤走位");
            timeline.At(28.704, () => Play(Scene.Shiva, 4581), "本體再次隱去");
            timeline.At(28.758, () => _reflection.ExecuteActionEffect(ActionId.罪神圣_读条, _reflection, ReflectionHeading, null, 1, 3.1f),
                "罪神聖讀條結算");
            timeline.At(30.761, () => Scene.Shiva.ActorSetPos(new Vector3(GazePoint, 0), GazeHeading), "本體移至場邊");
            timeline.At(30.847, () => Play(Scene.Shiva, 7747), "本體在場邊重新出現");
            for (var i = 0; i < StackRounds; i++)
            {
                var wave = i;
                timeline.At(StackHitAt(wave), () =>
                {
                    ResolveStack(wave);
                    if (wave < StackRounds - 1)
                        MoveToStack(wave + 1);
                    else
                        MoveAll(slot => IceStartArea(Center, slot % 2), 37.60, FirstSlideAt, urgent: true);
                }, "雙四人罪神聖及冰圈");
            }
        }

        private void AddGazeAndIce(SimTimeline timeline)
        {
            timeline.At(32.916, SwapArmor, "冰光形態交換");
            timeline.At(P2Schedule.ArmorLineAt, () => Scene.ShowDialogue(Self, 4, UsurperName, Scene.Shiva), "冰光形態交換臺詞");
            timeline.At(37.73, FaceAway, "假隊友背對閃光護甲");
            timeline.At(GazeAt, ArmorEffects, "冰霜護甲和閃光護甲結算");
            timeline.At(IceFloorAt, () =>
            {
                _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 240);
                Scene.PlayMapEffect(23, 32, 16);
            }, "場地結冰");
            timeline.At(38.282, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Status(slot, ThinIce, 12, 0x140);
            }, "施加冰面狀態");
            // 180° 同轴时本体脚下可能有冰圈，跳过读条前的随机穿场。
            if (!ReflectionOnKnockbackAxis)
                timeline.At(IceFloorAt + 1, () => TryExtraSlide(FirstSlideAt), "冰面生成一秒後的隨機提前滑冰");
        }

        private void AddIcicles(SimTimeline timeline, int first, int count, double castAt, double hitAt)
        {
            timeline.At(castAt, () =>
            {
                for (var i = first; i < first + count; i++)
                {
                    var dir8 = IcicleDirections[i];
                    var center = Center + PolarDir8(16, dir8);
                    CastFrom(Scene.PlaceHelper(i, center, (float)(dir8 + 4).Dir8ToRad()), ActionId.冰柱冲击, 8.7f, ground: center);
                }
            }, "冰柱衝擊預兆");
            timeline.At(hitAt, () => Scene.Run(Enumerable.Range(first, count).Select(index =>
            {
                var position = Center + PolarDir8(16, IcicleDirections[index]);
                return HitArea("冰柱衝擊", ActionArea.Circle(10), position, 0, result =>
                    Scene.GroundEffect(index, ActionId.冰柱冲击, position, result.HitActors), Array.Empty<int>());
            })), "冰柱衝擊結算");
        }

        private void ResolveIceMarkers()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            // 繁中服分支新增：被點名的人已陣亡時沒有冰石，之後也不會長出那一朵冰花。
            for (var i = 0; i < Marked.Length; i++)
                _flowerActive[i] = IsAlive(Marked[i]);
            Scene.Run(Marked.Select((slot, i) => (slot, i)).Where(mark => _flowerActive[mark.i]).Select(mark =>
            {
                var slot = mark.slot;
                var i = mark.i;
                var position = _flowers[i] = snapshot.Get(slot).Position;
                var mechanic = HitArea("冰石分散", FlowerCircle, position, 0, result =>
                {
                    Scene.GroundEffect(ConeHelper + i, ActionId.冰石, position, result.HitActors);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    IncomingHit(ActionId.冰石, result.HitActors);
                    RefreshStatus(result, StatusId.魔法受伤加重, 1.956f, Scene.Helpers[ConeHelper + i]);
                }, new[] { slot });
                mechanic.LockedSnapshot = snapshot;
                return (SimCheck)mechanic;
            }));
        }

        private void CastFlowers()
        {
            for (var i = 0; i < _flowers.Length; i++)
            {
                if (!_flowerActive[i])
                    continue;
                var index = FlowerHelper + 3 * i;
                for (var shape = 0; shape < 3; shape++)
                    CastFrom(Scene.PlaceHelper(index + shape, _flowers[i], shape == 2 ? -πf / 4 : 0),
                        shape == 0 ? ActionId.冰针_圆形 : ActionId.冰针_十字, 4.7f);
            }
        }

        private void ResolveFlowers()
        {
            Scene.Run(Enumerable.Range(0, 12).Where(i => _flowerActive[i / 3]).Select(i =>
            {
                var helper = Scene.Helpers[FlowerHelper + i];
                var heading = i % 3 == 2 ? -πf / 4 : 0;
                var position = _flowers[i / 3];
                var circle = i % 3 == 0;
                return HitArea("冰針", circle ? FlowerCircle : FlowerCross, position, heading, result =>
                    helper.ExecuteActionEffect(circle ? ActionId.冰针_圆形 : ActionId.冰针_十字, helper, heading, result.HitActors, 8, 2.1f),
                    Array.Empty<int>());
            }));
        }

        private void HeavenlyStrike()
        {
            Scene.Shiva.ExecuteActionEffect(ActionId.天降一击, Scene.Shiva, 0, Scene.Party, 8, 3.1f);
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
            IncomingHit(ActionId.天降一击, AliveParty);
            // 效果项 0x1F 指向 Knockback 156；本机在结算包后约 0.79 秒开始位移。
            SimKnockback.Resolve(Scheduler, Scene.Party, KnockbackEffect.RadialFromRow(Center, HeavenlyStrikeKnockback),
                movementAt: Origin + KnockbackStartsAt,
                // 强制移动开始后排队，队友实际落地就能向场边躲冰花。
                afterMovement: () => MoveAll(slot => FlowerDodgeArea(Center, slot % 2), 28.24, 28.42, urgent: true),
                name: "天降一擊徑向擊退");
        }

        private void MoveToStack(int wave)
            => MoveAll(slot => StackArea(Center, slot % 2, wave),
                StackHitAt(wave) - 0.12, StackHitAt(wave) + 0.02, urgent: true);

        private void ResolveStack(int wave)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            // 繁中服分支新增：分攤原本點在治療身上；治療已陣亡時改點別人（使用者說明）。
            // 改點誰沒有資料，這裡從同組還活著的人裡選，並沿用到之後幾輪；全組陣亡就沒有這個分攤。
            for (var side = 0; side < 2; side++)
            {
                var parity = side;
                if (_stackTargets[side] >= 0)
                    _stackTargets[side] = RetargetIfDead(_stackTargets[side], slot => slot % 2 == parity);
            }

            Scene.Run(Enumerable.Range(0, 2).Where(i => _stackTargets[i] >= 0).Select(i =>
            {
                var group = Enumerable.Range(0, 4).Select(index => i + 2 * index).ToArray();
                var position = snapshot.Get(_stackTargets[i]).Position;
                var mechanic = HitArea("罪神聖四人分攤", ActionArea.Circle(6), position, 0, result =>
                {
                    Scene.GroundEffect(ConeHelper + i, ActionId.罪神圣_分摊, position, result.HitActors, 1.6f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    IncomingHit(ActionId.罪神圣_分摊, result.HitActors);
                    RefreshStatus(result, StatusId.魔法受伤加重, 0.956f, Scene.Helpers[ConeHelper + i]);
                    _icePuddles.Add(this, 2 * wave + i, position, 6, PuddleSpawnAt(wave), PuddleFadeAt(wave), PuddleRemovalAt(wave));
                }, group);
                mechanic.LockedSnapshot = snapshot;
                return (SimCheck)mechanic;
            }));
        }

        private void SwapArmor()
        {
            // 交换形态后两人的武器状态均为常驻。
            const ushort iceTransformation = 540;
            _reflection.ActorControl(ActorControlCategory.StanceChange, 17);
            _reflection.ActorControl(ActorControlCategory.GainEffect, (uint)WeaponState, iceTransformation);

            var shiva = Scene.Shiva;
            shiva.ActorControl(ActorControlCategory.SetModelAttributes, Scene.LightShivaModelAttributes);
            shiva.ActorControl(ActorControlCategory.StanceChange, 44);
            shiva.ActorControl(ActorControlCategory.GainEffect, (uint)WeaponState, Scene.LightShivaTransformation);
            _reflection.SetStatus(WeaponState, 0, iceTransformation);
            shiva.SetStatus(WeaponState, 0, Scene.LightShivaTransformation);
        }

        private void FaceAway()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsSimulated(slot))
                    continue;
                var actor = Scene.Party[slot];
                actor.SuspendBehavior(0.65);
                actor.ActorMove(actor.Pos3D, (float)GazePoint.HeadingTo(actor.Pos), 0);
            }
        }

        private void ArmorEffects()
        {
            var frost = Scene.PlaceHelper(22, ReflectionPoint, ReflectionHeading);
            frost.ExecuteActionEffect(ActionId.冰霜护甲, frost, ReflectionHeading, null, 1, 2.1f);
            var look = Scene.PlaceHelper(23, GazePoint, GazeHeading);
            var hit = PartySnapshot.Capture(Scene.Party).Members.Where(player =>
                FacingGaze(player.Actor, player.Position, GazePoint)).ToArray();
            look.ExecuteActionEffect(ActionId.闪光护甲, look, look.Heading, hit.Select(player => player.Actor), 8, 2.1f);
            if (hit.Length == 0)
                return;
            Scheduler.ScheduleRelativeToNode(0.237, () =>
            {
                foreach (var player in hit)
                {
                    RefreshStatus(player.Slot, GazeStun, 10, look);
                    player.Actor.SuspendBehavior(10);
                }
                ApplyDamageDown(hit.Select(player => player.Slot), look);
            }, "閃光護甲施加眩暈和傷害降低", finishOnMechanicFailure: true);
            Report(MechanicError.Rule("閃光護甲", hit.Select(player => player.Slot), "結算時面朝了閃光護甲。"));
        }

        private void AddSwords(SimTimeline timeline)
        {
            var front = FrontFirst;
            var firstAction = front ? ActionId.静寂的双剑技_读条 : ActionId.闲寂的双剑技_读条;
            var secondAction = front ? ActionId.静寂的双剑技_结算 : ActionId.闲寂的双剑技_结算;
            timeline.At(41.020, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 243), "雙劍技模型屬性");
            timeline.At(P2Schedule.SwordYellAt(front), () =>
                Scene.Yell(_reflection, front ? 8205521u : 8205522u, 13554, front ? (ushort)18189 : (ushort)18190),
                "雙劍技喊話");
            timeline.At(P2Schedule.SwordCastAt, () =>
            {
                CastFrom(_reflection, firstAction, 3.2f, SwordHeading(front));
                Play(Scene.Shiva, 4581);
            }, "雙劍技第一擊讀條，本體隱去");
            timeline.At(FirstSlideAt, () => SlideParty(front, SecondSlideAt), "滑到雙劍第一擊的安全側");
            timeline.At(FirstSword, () => ResolveSword(firstAction, front, 2.1f), "雙劍技第一擊");
            timeline.At(SecondSlideAt, () => SlideParty(SecondSafeBehind, BossAppearsAt), "滑到雙劍第二擊的安全側");
            timeline.At(45.291, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 5), "雙劍技第二擊蓄力姿態");
            timeline.At(46.595, () => _reflection.ActorControl(ActorControlCategory.SetModelAttributes, 240), "恢復雙劍模型屬性");
            timeline.At(SecondSword, () =>
            {
                ResolveSword(secondAction, !front, 3.1f);
                TryExtraSlide(BossAppearsAt, walkBack: true);
            }, "雙劍技第二擊及隨機額外滑冰");
            timeline.At(47.404, () => _reflection.ActorControl(ActorControlCategory.SetModelState, 0), "雙劍技姿態恢復");
            timeline.At(49.712, () =>
            {
                Play(_reflection, 4580);
                _reflection.SetEnemyListVisibility(false);
            }, "映象退場");
            timeline.At(50.139, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, ThinIce);
                Scene.PlayMapEffect(23, 0x40, 1);
                Scene.Shiva.ActorSetPos(new Vector3(Center, 0), πf);
                Scene.Shiva.SetTargetable(true);
            }, "恢復普通地面、本體歸位並可選中");
            timeline.At(BossAppearsAt, () =>
            {
                Play(Scene.Shiva, 7747);
                if (!Scene.Shiva.Entity.IsTargetable)
                    Scene.Shiva.SetTargetable(true);
                _bossAppeared = true;
                for (var slot = 0; slot < 8; slot++)
                    if (!_sliding[slot])
                        MoveToRay(slot);
            }, "本體顯現及同側神聖射線站位");
            // 繁中服分支：淡出後再回收，不要瞬間消失。
            timeline.At(51.0, () => _reflection.FadeAndDespawn(), "回收巫女的映象");
        }

        private float SwordHeading(bool front) => front ? ReflectionHeading : (float)Reflection.Dir8ToRad();

        private void ResolveSword(ActionId action, bool front, float animationLock)
            => Scene.Run(HitArea("雙劍技", ActionArea.Cone(front ? 30 : 40, front ? 270 : 90), ReflectionPoint, SwordHeading(front),
                result => _reflection.ExecuteActionEffect(action, _reflection, ReflectionHeading, result.HitActors, 8, animationLock),
                Array.Empty<int>()));

        private bool CanSlide(int slot)
        {
            if (!IsSimulated(slot) || _sliding[slot])
                return false;
            var actor = Scene.Party[slot];
            return actor.IsActive && !actor.MovementLocked && actor.Entity.Hp != 0;
        }

        private void TryExtraSlide(double holdUntil, bool walkBack = false)
        {
            if (Random.Next(3) != 0)
                return;
            var candidates = Enumerable.Range(0, 8).Where(CanSlide).ToArray();
            if (candidates.Length == 0)
                return;
            var slot = candidates[Random.Next(candidates.Length)];
            var behind = IsBehind(Center, Scene.Party[slot].Pos);
            if (walkBack)
                _lateWalkBackSlot = slot;
            Slide(slot, !behind, holdUntil);
        }

        private void SlideParty(bool behind, double holdUntil)
        {
            foreach (var slot in Enumerable.Range(0, 8).Where(CanSlide))
            {
                var actor = Scene.Party[slot];
                if (IsBehind(Center, actor.Pos) == behind)
                    actor.SuspendBehavior(Math.Max(0, holdUntil - Now));
                else
                    Slide(slot, behind, holdUntil);
            }
        }

        private void Slide(int slot, bool behind, double holdUntil)
        {
            var actor = Scene.Party[slot];
            actor.SuspendBehavior(Math.Max(SlideDuration, holdUntil - Now));
            var destination = new Vector3(IceArea(Center, slot, behind).Sample(Random), actor.Pos3D.Z);
            var heading = (float)actor.Pos.HeadingTo(new Vector2(destination.X, destination.Y));
            var xy = (uint)PacketCodec.EncodeUShortCoord(destination.X) << 16 | PacketCodec.EncodeUShortCoord(destination.Z);
            var zh = (uint)PacketCodec.EncodeUShortCoord(destination.Y) << 16 | PacketCodec.EncodeUShortHeading(heading);
            // 网络队友用 0xDF / 0xEF 播放滑冰，本机由冰面状态保留玩家控制。
            _sliding[slot] = true;
            actor.ActorControl(ActorControlCategory.PlayRemoteTimelineMove, xy, zh, 1, 3788);
            Scheduler.ScheduleAfter(SlideDuration, () =>
            {
                _sliding[slot] = false;
                if (!actor.IsActive)
                    return;
                actor.ActorControl(ActorControlCategory.FinishTimelineMoveAtServerPosition);
                actor.ActorSetPos(destination, heading);
                if (!Scheduler.IsDrainingFailure && _bossAppeared)
                    MoveToRay(slot);
            }, "滑冰落點同步", finishOnMechanicFailure: true);
        }

        private void MoveToRay(int slot)
        {
            if (!IsSimulated(slot))
                return;
            var actor = Scene.Party[slot];
            if (!actor.IsActive || actor.Entity.Hp == 0)
                return;
            var melee = SimJobActions.For(actor.Job)?.Melee == true;
            if (melee && slot != _lateWalkBackSlot)
                actor.GapCloseForMechanic(Origin + 58.2);
            else
                Move(slot, RayGatherArea(Center, Scene.Shiva.Entity.HitboxRadius), 55.8, 58.2, urgent: true);
        }

        // 神聖射線瞄準的人（繁中服分支，2026-12-23）。
        private int _rayTarget;

        /// <summary>
        /// 〔記錄檔〕使用者的 ACT 記錄檔三場裡，神聖射線瞄準的是忍者、白魔法師、學者，結算時希瓦正好面向他們，所以不是固定瞄準 MT。
        /// 從存活的人裡隨機挑是〔推論〕（三場不足以看出規則）。
        /// 用獨立的亂數串流，不碰段落亂數，舊的重播後面的抽籤才不會跟著變。
        /// </summary>
        private void MarkRayTarget()
        {
            var alive = Enumerable.Range(0, Scene.Party.Count).Where(IsAlive).ToArray();
            if (alive.Length == 0)
                return;
            var random = Segment != null
                ? new Random(SegmentSeeds.Derive(RandomSource.SessionSeed, Segment.Key, Segment.Occurrence, SegmentSeeds.HolyRayStream))
                : new Random();
            _rayTarget = alive[random.Next(alive.Length)];
            Scene.Shiva.ActorControl(ActorControlCategory.TargetIcon, HeadMarkerData.HolyRay, Scene.Party[_rayTarget].Id);
        }

        private void AddRay(SimTimeline timeline)
        {
            timeline.At(52.32, MarkRayTarget, "神聖射線標記目標");
            timeline.At(52.409, () => CastFrom(Scene.Shiva, ActionId.神圣射线_读条, 4.7f), "神聖射線讀條");
            timeline.At(57.368, () => Scene.Shiva.ExecuteActionEffect(ActionId.神圣射线_读条, Scene.Shiva, null, null, 1, 0.4f), "神聖射線讀條結算");
            timeline.At(57.942, () =>
            {
                // 射线特效跟随本体模型。结算前同步转向，判定使用同一朝向。
                // 繁中服分支：原作者固定瞄準 MT，2026-12-23 改成標記的人（MarkRayTarget）；他已陣亡時改瞄準仇恨最高、還活著的人（改選規則是推測）。
                var rayTarget = IsAlive(_rayTarget) ? Scene.Party[_rayTarget]
                    : Scene.Shiva.GetPartyEnmityOrder().FirstOrDefault() ?? Scene.Party[0];
                _rayHeading = (float)Center.HeadingTo(rayTarget.JudgementPosition);
                Scene.Shiva.ActorMove(Scene.Shiva.Pos3D, _rayHeading, 90);
            }, "神聖射線鎖定面向");
            timeline.At(58.068, () =>
                Scene.Run(HitArea("神聖射線直線分攤", ActionArea.Rectangle(65, 6), Center, _rayHeading,
                    result =>
                    {
                        Scene.Shiva.ExecuteActionEffect(ActionId.神圣射线_结算, Scene.Shiva, _rayHeading, result.HitActors, 8, 3.1f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                        IncomingHit(ActionId.神圣射线_结算, result.HitActors);
                    },
                    Enumerable.Range(0, 8).ToArray())), "神聖射線直線分攤結算");
        }
    }
}
