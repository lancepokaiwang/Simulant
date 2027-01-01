using Simulant.Content.U7a.Abilities;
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
    internal enum RedMirrorAssignment
    {
        RangedLeft,
        RangedRight,
        Clockwise,
        Counterclockwise
    }

    [PhaseSelectionOrder(2.2)]
    internal sealed class P22镜中奇遇 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        private static readonly int[] NearGroup = { 0, 1, 4, 5 };
        private static readonly int[] FarGroup = { 2, 3, 6, 7 };

        public override PhaseData Phase => Scene.P2;
        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, (float)_layout.OpeningDir8.Dir8ToRad(), lightForm: true, ready: ready);

        public override string Name => "P2-2 鏡中奇遇";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 26);
        public override string Description => "MT 把首領拉到白鏡對側，T 和近戰在首領處引導，治療和遠端在白鏡處引導。兩組隨後分別轉到紅鏡。最後雙人分攤或全體分散。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            U7aExerciseOptions.Direction(nameof(BlueDirection), "白鏡方位"),
            new ComboBoxOption<RedMirrorAssignment>(nameof(RedAssignment), "鏡子對稱時，第二次紅鏡子分配方式",
                RedMirrorAssignment.RangedLeft, new Map<RedMirrorAssignment>
                {
                    [RedMirrorAssignment.RangedLeft] = "[國] 面朝紅鏡子遠左近右",
                    [RedMirrorAssignment.RangedRight] = "面朝紅鏡子遠右近左",
                    [RedMirrorAssignment.Clockwise] = "原地順時針找紅鏡子",
                    [RedMirrorAssignment.Counterclockwise] = "原地逆時針找紅鏡子"
                }, "不對稱時，兩組各去離首輪站位近的紅鏡。"),
            // 繁中服分支新增，站位依日野巨集（Lily Doll）與其中文解說的圖。
            new CheckBoxOption(nameof(JpStyle), "日野打法", false,
                "第一次引導（以白鏡在南看）：首領處 MT 西、ST 東、D1 西北、D2 東北，坦克在兩側、近戰在遠離白鏡的一側；" +
                "白鏡處 H1 西、H2 東貼場邊，D3、D4 在各自補師的內側。紅鏡處遠端組同樣是 H1／D3 與 H2／D4 左右互換。" +
                "取消勾選時使用原本的國服站位（坦克在遠離白鏡的一側、近戰在兩側，遠端組左右相反）。")
        };

        [SimOption] public ExerciseDirection BlueDirection { get; set; }
        [SimOption] public RedMirrorAssignment RedAssignment { get; set; }
        [SimOption(IsOptional = true)] public bool JpStyle { get; set; }
        protected override double OpeningLeadIn => 0.82;

        public P22镜中奇遇() : base(8, 9707)
        {
        }

        protected override void PrepareExercise()
            => _layout = new MirrorLayout(Random, BlueDirection, RedAssignment, JpStyle);

        protected override SimPosition InitialPartyPosition(int slot) => _layout.OpeningParty(slot);

        protected override void BeforeMainTimeline()
        {
            HoldOpeningTank();
            ScheduleAtOrNow(-0.82, () => Scene.SetTankTarget(Scene.Shiva), "冰巫女仇恨及初始形態");
            // 繁中服分支（2026-12-14，使用者決定）：串接執行（P2 完整、全程）時不放這次普攻。
            // 〔FF Logs〕9 場公開通關紀錄在這個交界只有一次普攻（P2 +89.33～89.35），P2-1 最後一次（+89.33）
            // 與這次（+89.31）重複；去掉這次，由 P2-1 負責。單獨練習時照舊。
            if (!Embedded)
                ScheduleAtOrNow(-0.789, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
        }

        private const double MirrorsAppear = 5.082;
        private const double FirstPullStart = MirrorsAppear + 2.5;
        private const double FirstCast = 11.139;
        private const double RedArrive = 26.7;
        private const double RedHold = 27.9;
        private const double RedBaitMoveBy = 25.1;
        private readonly SimActor[] _mirrors = new SimActor[3];
        private bool _redMeleeBaitsStarted;

        private MirrorLayout _layout;

        private static uint MapEffectSlot(int dir8) => (uint)(Mod(-dir8, 8) + 1);

        protected override void PrepareAdditionalActors(Action ready)
        {
            var directions = new[] { _layout.White, _layout.NearRed, _layout.FarRed };
            var actorReady = SimScene.WhenAllActorsReady(directions.Length, ready);
            for (var i = 0; i < directions.Length; i++)
            {
                var index = i;
                var dir8 = directions[i];
                var position = MirrorLayout.MirrorPosition(dir8);
                Scene.SpawnMechanicActor(17825, 9317, 476, 0xA5743C, position, (float)(dir8 + 4).Dir8ToRad(), actor =>
                {
                    _mirrors[index] = actor;
                    actorReady();
                });
            }
        }

        internal void HoldOpeningTank()
        {
            var area = _layout.OpeningParty(0).WithPosition(Scene.Shiva.Pos);
            var position = Scene.Party[0].Pos;
            Move(0, area.Contains(position) ? (SimPosition)position : area, 0, MirrorsAppear, urgent: true);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var time in new[] { 5.234, 8.264, 17.306, 20.303, 23.311, 26.348, 34.386 })
                timeline.At(time, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            timeline.At(0, () => CastFrom(Scene.Shiva, ActionId.镜中奇遇, 2.7f), "鏡中奇遇讀條");
            timeline.At(2.991, () => Scene.Shiva.ExecuteActionEffect(ActionId.镜中奇遇, Scene.Shiva, null, null, 1, 2.1f), "鏡中奇遇結算");
            timeline.At(MirrorsAppear, ShowMirrors, "一白兩紅鏡面出現");
            timeline.At(FirstPullStart, StartFirstPull, "鏡面出現 2.5 秒後 MT 開始拉怪");
            timeline.At(FirstCast, () =>
            {
                Scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled;
                CastFrom(Scene.Shiva, ActionId.镰形回旋踢, 5.7f);
                var boss = Scene.Shiva.Pos;
                foreach (var slot in NearGroup)
                    Move(slot, _layout.BossBait(slot, boss), 15.8, 18.02, urgent: true);

                Scene.Yell(Scene.Shiva, 8205520, 12809, 18188);
            }, "鐮踢讀條與喊話");
            timeline.At(12.124, () => Scene.Shiva.ActorControl(ActorControlCategory.SetModelAttributes, 249), "鐮踢模型屬性");
            timeline.At(17.107, () =>
            {
                ShivaActions.Kick(this, Scene.Shiva, ActionId.镰形回旋踢, ShivaActions.KickDonut);
                Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x800, 1);
                Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x800, 1);
            }, "首領月環及紅鏡蓄力");
            timeline.At(17.237, () =>
            {
                ShivaActions.Kick(this, _mirrors[0], ActionId.连锁反射镰形回旋踢_白镜, ShivaActions.KickDonut);
                CastFrom(_mirrors[1], ActionId.连锁反射镰形回旋踢_红镜, 9.7f);
                CastFrom(_mirrors[2], ActionId.连锁反射镰形回旋踢_红镜, 9.7f);
            }, "白鏡月環與紅鏡讀條");
            timeline.At(17.807, () => Scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(Scene.Party), _mirrors[0].Pos, 4, FarGroup)), "白鏡四道扇形");
            timeline.At(17.944, () => Scene.Run(光之海啸.Cones(this, PartySnapshot.Capture(Scene.Party), Scene.Shiva.Pos, 0, NearGroup)), "首領四道扇形");
            timeline.At(18.476, () => Scene.Shiva.ActorControl(ActorControlCategory.SetModelAttributes, 252), "恢復首領模型屬性");
            timeline.At(19.180, () =>
            {
                Scene.PlayMapEffect(MapEffectSlot(_layout.White), 8, 4);
                _mirrors[0].SetEnemyListVisibility(false);
            }, "白鏡退場");
            timeline.At(19.21, MoveToRedMirrors, "遠端轉鏡，MT 第二次拉怪");
            timeline.At(RedBaitMoveBy, MoveOtherMeleeToRedBaits, "近戰組最遲開始紅鏡分散");
            timeline.At(27.148, ResolveRedDonuts, "兩面紅鏡月環同時結算");
            timeline.At(27.825, () =>
            {
                var snapshot = PartySnapshot.Capture(Scene.Party);
                Scene.Run(光之海啸.Cones(this, snapshot, _mirrors[1].Pos, 4, NearGroup).Concat(光之海啸.Cones(this, snapshot, _mirrors[2].Pos, 0, FarGroup)));
            }, "兩面紅鏡的八道扇形");
            timeline.At(RedHold, () => Scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled, "紅鏡站位結束，首領停止追仇");
            timeline.At(29.224, () =>
            {
                Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 8, 4);
                Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 8, 4);
                _mirrors[1].SetEnemyListVisibility(false);
                _mirrors[2].SetEnemyListVisibility(false);
            }, "紅鏡退場");
            强放逐.Add(timeline, this, _layout.Spread, castAt: 28.259, effectAt: 33.265, circlesAt: 33.330, move: MoveForBanish);
            timeline.At(35.2, () =>
            {
                Scene.Shiva.FollowTopEnmity = EnmityFollowMode.Disabled;
                Complete();
            }, "鏡中奇遇結束");
            return timeline;
        }

        private void ShowMirrors()
        {
            Scene.PlayMapEffect(MapEffectSlot(_layout.NearRed), 0x200, 0x100);
            Scene.PlayMapEffect(MapEffectSlot(_layout.FarRed), 0x200, 0x100);
            Scene.PlayMapEffect(MapEffectSlot(_layout.White), 2, 1);
            foreach (var mirror in _mirrors)
                mirror.SetEnemyListVisibility(true);

            Scene.Shiva.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            FollowOtherMelee(FirstCast);
            Move(0, Scene.Party[0].Pos, FirstPullStart, FirstPullStart, urgent: true);
            foreach (var slot in FarGroup)
                Move(slot, _layout.WhiteBait(slot), 15.8, 18.02);
        }

        private void StartFirstPull()
        {
            // 繁中服分支（2026-12-23，使用者回報拉怪時首領不走、遠端隊友被月環打到）：原版 MT 一到折返點就關掉首領的追仇。
            // 練習者跑在首領前面時，首領會停在半路（實測重播：MT 離場中 17 米，首領只離場中 2.3 米），鐮踢月環就打到白鏡旁的遠端組。
            // 改成一直追到鐮踢讀條（FirstCast 節點會關掉追仇）；〔FF Logs〕9 場的首領也是移動到讀條前後（P2 +97.9～101.4 秒）。
            PullTank(_layout.FirstPull, () => Scene.Shiva.Pos, FirstCast, FirstCast, null);
        }

        private void MoveToRedMirrors()
        {
            Scene.Shiva.FollowTopEnmity = EnmityFollowMode.MoveAndFace;
            foreach (var slot in FarGroup)
                Move(slot, _layout.RedBait(slot), RedArrive, RedHold, straight: true);

            FollowOtherMelee(RedBaitMoveBy);
            var tankBait = _layout.RedBait(0);
            var turnPoint = _layout.SecondPullTurnPoint(Scene.Shiva.Pos, tankBait);
            PullTank(turnPoint, () => tankBait, RedArrive, RedHold, MoveOtherMeleeToRedBaits);
        }

        private void FollowOtherMelee(double until)
        {
            foreach (var slot in NearGroup.Skip(1))
                if (IsSimulated(slot))
                    Scene.Party[slot].FollowForMechanic(() => Spot(Scene.Shiva.Pos, 2.5f), Origin + until);
        }

        private void MoveOtherMeleeToRedBaits()
        {
            if (_redMeleeBaitsStarted)
                return;

            _redMeleeBaitsStarted = true;
            foreach (var slot in NearGroup.Skip(1))
                Move(slot, _layout.RedBait(slot), RedArrive, RedHold, urgent: true);
        }

        private void PullTank(SimPosition turnPoint, Func<SimPosition> destination, double arrive, double hold, Action onTurn)
        {
            var tank = Scene.Party[0];
            if (!IsSimulated(0))
            {
                Poll(0.1, CheckPlayerArrival, "檢查本機 MT 是否到達折返點");
                return;
            }

            var sampledTurnPoint = turnPoint.Sample(Random);
            tank.MoveNetworkTo(sampledTurnPoint, speedParam: 60, onArrived: () =>
            {
                if (Now >= hold)
                    return;

                onTurn?.Invoke();
                var standingPosition = destination();

                // 折返点就是最终站位时保持已到达的落点，避免再次抽点。
                if (standingPosition.Equals(turnPoint))
                    standingPosition = sampledTurnPoint;

                Move(0, standingPosition, arrive, hold, urgent: true);
            });

            bool CheckPlayerArrival()
            {
                if (Now >= hold)
                    return false;
                if (!turnPoint.Contains(tank.Pos))
                    return true;
                onTurn?.Invoke();
                return false;
            }
        }

        private void MoveForBanish(double arrive, double hold)
            => MoveAll(_layout.BanishPositions(强放逐.Partners, Scene.Shiva.Pos, Scene.Shiva.Entity.HitboxRadius),
                arrive, hold, urgent: true);

        private void ResolveRedDonuts()
        {
            Scene.Run(_mirrors.Skip(1).Select(actor => HitArea("紅鏡月環", ShivaActions.KickDonut, actor.Pos, actor.Heading, result =>
                actor.ExecuteActionEffect(ActionId.连锁反射镰形回旋踢_红镜, actor, result.Heading, result.HitActors, 8, 2.1f), Array.Empty<int>())));
        }
    }

    /// <summary>镜中奇遇的镜面布局，同时提供光之失控开场沿用的上一轮站位。</summary>
    internal sealed class MirrorLayout
    {
        private const float NearSpreadTolerance = 2;
        private const float FarSpreadTolerance = 1;
        private const float FarSpreadRadius = 18.9f;
        private static Vector2 Center => Scene.Center;
        private static readonly Vector2 FarHealerAwayOffset = new Vector2(-7.5f, 6);
        private static readonly Vector2 FarDpsSpreadOffset = Polar(FarSpreadRadius, 11.5.Deg());
        private static readonly Vector2[] FarSpreadOffsets =
        {
            FarHealerAwayOffset,
            new Vector2(0, 9),
            FarDpsSpreadOffset,
            new Vector2(-FarDpsSpreadOffset.X, FarDpsSpreadOffset.Y)
        };
        // 镜边两侧的落点角度控制在距轴线 80°～84°，给场边留出余量。
        private static readonly (int Angle, int Tolerance)[] WhiteOffsets =
        {
            (25, 5), (-25, 5), (-82, 2), (82, 2), (75, 5), (-75, 5), (-40, 5), (40, 5)
        };
        private static readonly (int Angle, int Tolerance)[] RedOffsetsNearClockwise =
        {
            (-82, 2), (82, 2), (-82, 2), (82, 2), (-5, 5), (40, 5), (-40, 5), (5, 5)
        };
        private static readonly (int Angle, int Tolerance)[] RedOffsetsNearCounterclockwise =
        {
            (-82, 2), (82, 2), (-82, 2), (82, 2), (-40, 5), (5, 5), (-5, 5), (40, 5)
        };
        private readonly (int Angle, int Tolerance)[] _redOffsets;

        // ── 日野站位（繁中服分支新增）──
        // 角度的定義與上面相同：0 度是背向白鏡（首領組）或朝向場內（鏡邊組）的方向，面向鏡子時右手邊為正。
        // 依日野巨集「D1 D2 ／ MT ● ST ／ D3 D4 ／ H1 藍 H2」（藍鏡畫在南邊）與解說圖：
        // 首領組坦克在兩側、近戰在遠離白鏡的一側；鏡邊組和國服站位左右相反。
        // 相鄰兩人至少隔 52 度（國服站位是 50 度）。角度是照圖估的，不是實測值。
        private static readonly (int Angle, int Tolerance)[] JpWhiteOffsets =
        {
            (85, 3), (-85, 3), (82, 2), (-82, 2), (33, 3), (-33, 3), (40, 5), (-40, 5)
        };
        private readonly (int Angle, int Tolerance)[] _whiteOffsets;
        private readonly bool _jp;

        /// <summary>日野站位的鏡邊組與國服左右相反：H1 與 H2、D3 與 D4 互換落點。</summary>
        private static (int Angle, int Tolerance)[] SwapFarSides((int Angle, int Tolerance)[] offsets)
        {
            var swapped = ((int Angle, int Tolerance)[])offsets.Clone();
            swapped[2] = offsets[3];
            swapped[3] = offsets[2];
            swapped[6] = offsets[7];
            swapped[7] = offsets[6];
            return swapped;
        }

        internal int White { get; }
        internal int NearRed { get; }
        internal int FarRed { get; }
        internal bool Spread { get; }
        internal int OpeningDir8 { get; }
        internal SimPosition OpeningParty(int slot) => slot == 0
            ? SimPosition.Ellipse(Center, 1)
            : SimPosition.Ellipse(Center + PolarDir8(5, OpeningDir8), 3);
        internal SimPosition FirstPull => SimPosition.Ellipse(Center - PolarDir8(16.3f, White), 0.12f);

        internal MirrorLayout(Random random, ExerciseDirection white, RedMirrorAssignment assignment, bool jp = false)
            : this((int)white.ResolveRandom(random), RedMidpointOffset(random.Next(6)), assignment,
                1 + 2 * random.Next(4), random.Next(2) == 0, jp)
        {
        }

        internal MirrorLayout(int white, int redMidpointOffset, RedMirrorAssignment assignment, int opening, bool spread, bool jp = false)
        {
            White = white;
            Spread = spread;
            OpeningDir8 = opening;
            var midpoint = (White + redMidpointOffset) % 8;
            var left = Mod(midpoint + 1, 8);
            var right = Mod(midpoint - 1, 8);
            var symmetric = redMidpointOffset == 0 || redMidpointOffset == 4;

            // 正反两种对称镜型对应相反的原地顺逆方向。
            var rangedLeft = assignment == RedMirrorAssignment.RangedLeft ||
                (assignment == RedMirrorAssignment.Clockwise && redMidpointOffset == 4) ||
                (assignment == RedMirrorAssignment.Counterclockwise && redMidpointOffset == 0);
            var farGoesLeft = symmetric ? rangedLeft : redMidpointOffset > 4;
            FarRed = farGoesLeft ? left : right;
            NearRed = farGoesLeft ? right : left;
            _redOffsets = farGoesLeft ? RedOffsetsNearClockwise : RedOffsetsNearCounterclockwise;
            _jp = jp;
            _whiteOffsets = jp ? JpWhiteOffsets : WhiteOffsets;
            if (jp)
                _redOffsets = SwapFarSides(_redOffsets);
        }

        internal static Vector2 MirrorPosition(int dir8) => Center + PolarDir8(20, dir8);

        internal SimPosition BossBait(int slot, Vector2 boss)
            => Bait(boss, boss.HeadingTo(MirrorPosition(White)), _whiteOffsets[slot].Angle, 2);

        internal SimPosition WhiteBait(int slot)
        {
            var (angle, tolerance) = _whiteOffsets[slot];
            return Bait(MirrorPosition(White), White.Dir8ToRad(), angle, tolerance);
        }

        internal SimPosition RedBait(int slot)
        {
            var mirror = IsNear(slot) ? NearRed : FarRed;
            var (angle, tolerance) = _redOffsets[slot];
            return Bait(MirrorPosition(mirror), mirror.Dir8ToRad(), angle, tolerance);
        }

        internal SimPosition SecondPull
            => SimPosition.Ellipse(Center + PolarDir8(16, NearRed) + PolarDir8(6, NearRed - 2), 1);

        internal SimPosition SecondPullTurnPoint(Vector2 boss, SimPosition tankBait)
        {
            var right = PolarDir8(1, NearRed - 2);
            var bossSide = Vector2.Dot(boss - Center, right);
            var tankSide = Vector2.Dot(tankBait.Midpoint() - Center, right);
            return Math.Abs(bossSide) > SimMovementController.NetworkArrivalTolerance && bossSide * tankSide < 0
                ? tankBait
                : SecondPull;
        }

        internal Func<int, SimPosition> BanishPositions(int[] partners, Vector2 boss, float hitboxRadius)
        {
            var near = Spread ? NearBanishSpread(boss, hitboxRadius) : NearBanishStack(boss);
            // 雙人分攤：遠組兩對各取兩人散開點的中點。D3、D4 互換與否，兩對中點的距離不同（約 7.7 米或 1.5 米，
            // 看近紅鏡在遠紅鏡的哪一側），取兩對分得比較開的那一種（使用者回報 DD 跟奶媽黏在一起，2026-12-12）。
            Vector2 Midpoint(int slot, bool swap) => (FarBanishSpreadCenter(slot, swap) + FarBanishSpreadCenter(partners[slot], swap)) * 0.5f;
            float Separation(bool swap) => Distance(Midpoint(2, swap), Midpoint(3, swap));
            var swapStack = !IsNear(2) && !IsNear(3) && Separation(true) > Separation(false);
            return slot =>
            {
                if (IsNear(slot))
                    return near(slot);
                if (Spread)
                    return SimPosition.Ellipse(FarBanishSpreadCenter(slot, _jp), FarSpreadTolerance);

                var midpoint = Midpoint(slot, swapStack);
                return SimPosition.Ellipse(midpoint, 0.2f);
            };
        }

        private Func<int, SimPosition> NearBanishStack(Vector2 boss)
        {
            var distance = Distance(boss, Center);
            var heading = distance > 0.01f ? Center.HeadingTo(boss) : NearRed.Dir8ToRad();
            var midpoint = Center + Polar(Math.Min(distance, 16.5f) - 2.9f, heading);
            var lateral = Polar(3, heading + π / 2);
            return slot => SimPosition.Ellipse(midpoint + ((slot & 1) == 0 ? lateral : -lateral), 0.2f);
        }

        private Vector2 FarBanishSpreadCenter(int slot, bool swapRanged)
        {
            // H2 沿远红镜方向留在场内，H1 偏离近红镜。D3、D4 站远红镜两侧。
            // 日野站位的 D3、D4 在紅鏡處左右互換，強放逐散開時也跟著互換，免得兩人交叉穿過（繁中服分支新增）。
            var spreadSlot = swapRanged && slot >= 6 ? 13 - slot : slot;
            var spreadOffset = FarSpreadOffsets[spreadSlot < 4 ? spreadSlot - 2 : spreadSlot - 4];
            var sideDir8 = slot < 4 ? NearRed : FarRed + 2;
            return Center + PolarDir8(spreadOffset.Y, FarRed) + PolarDir8(spreadOffset.X, sideDir8);
        }

        private Func<int, SimPosition> NearBanishSpread(Vector2 boss, float hitboxRadius)
        {
            const float safeRadius = 20 - NearSpreadTolerance - 0.05f;
            const float farGap = 5 + NearSpreadTolerance + FarSpreadTolerance + 0.05f;
            var forward = PolarDir8(1, NearRed);
            var left = PolarDir8(1, NearRed + 2);
            var towardFar = PolarDir8(1, FarRed);
            var offset = boss - Center;

            // 四个对角点以目标圈为基准，间距不足时扩大方形，给两边各两米容差。
            var reservedSide = farGap - FarHealerAwayOffset.Y;
            var spacingLimit = (safeRadius - reservedSide) / (float)Math.Sqrt(5);
            var halfSpacing = Math.Max(4.55f, Math.Min(spacingLimit, hitboxRadius / (float)Math.Sqrt(2)));

            var depthLimit = (float)Math.Sqrt(safeRadius * safeRadius - halfSpacing * halfSpacing) - halfSpacing;
            var depth = Math.Max(-depthLimit, Math.Min(depthLimit, Vector2.Dot(offset, forward)));
            var (minSide, maxSide) = SideLimits(depth);

            // 原深度没有横向空间时才往场内收，预留能避开远程组的平移距离。
            if (maxSide < minSide)
            {
                var cornerSide = 2 * halfSpacing + reservedSide;
                depthLimit = (float)Math.Sqrt(safeRadius * safeRadius - cornerSide * cornerSide) - halfSpacing;
                depth = Math.Max(-depthLimit, Math.Min(depthLimit, depth));
                (minSide, maxSide) = SideLimits(depth);
            }

            var side = Math.Max(minSide, Math.Min(maxSide, Vector2.Dot(offset, towardFar)));
            return slot =>
            {
                var row = slot < 2 ? halfSpacing : -halfSpacing;
                var column = (slot & 1) == 0 ? halfSpacing : -halfSpacing;
                return SimPosition.Ellipse(Center + forward * (depth + row) + towardFar * side + left * column,
                    NearSpreadTolerance);
            };

            (float Min, float Max) SideLimits(float atDepth)
            {
                var cornerDepth = Math.Abs(atDepth) + halfSpacing;
                var wallLimit = (float)Math.Sqrt(Math.Max(0, safeRadius * safeRadius - cornerDepth * cornerDepth)) - halfSpacing;
                var towardFarLimit = wallLimit;
                foreach (var farOffset in FarSpreadOffsets)
                    towardFarLimit = LimitNearSpreadSide(towardFarLimit, atDepth, halfSpacing, farGap, farOffset);
                return (-wallLimit, towardFarLimit);
            }
        }

        private static float LimitNearSpreadSide(float limit, float depth, float halfSpacing, float minGap, Vector2 farOffset)
        {
            var distance = Math.Min(Math.Abs(depth - halfSpacing - farOffset.X),
                Math.Abs(depth + halfSpacing - farOffset.X));
            if (distance >= minGap)
                return limit;

            var horizontalGap = (float)Math.Sqrt(minGap * minGap - distance * distance);
            return Math.Min(limit, farOffset.Y - horizontalGap - halfSpacing);
        }

        private static SimPosition Bait(Vector2 source, double northHeading, int angle, int tolerance)
            => SimPosition.AnnularSector(source, 3.3f, angle.Deg().ToWorldHeading(northHeading), 0.2f, tolerance.Deg());

        private static bool IsNear(int slot) => slot < 2 || (slot >= 4 && slot < 6);
        private static int RedMidpointOffset(int index) => index == 0 ? 0 : index + 1;
    }
}
