using Simulant.Core.Environment;
using Simulant.Content.U7a.Data;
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
    [PhaseSelectionOrder(1.3)]
    internal sealed class P13罪壤断 : U7aPreset
    {
        public override string Name => "P1-3 罪壤斷";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 22);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "暫未完成。\n\n罪壤斷的四根雷火線。預設在東西兩側排隊，奇數線去 A，偶數線去 C。四線出現後，無連線者按 H1、H2、MT、ST、D1、D2、D3、D4 的順序補位，前兩人去奇數線。火線四人分攤，雷線三向引導。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new CheckBoxOption(nameof(EastWest), "東西分組", false,
                "勾選時南北兩側各排一行，奇數線去 D（西），偶數線去 B（東）。預設東西兩側各排一列，奇數線去 A（北），偶數線去 C（南）。"),
            // 繁中服移植時新增，站法依使用者說明。
            new CheckBoxOption(nameof(SouthQueue), "繁中打法：南邊排隊", false,
                "全員在南邊面向北，由西到東依 H1、H2、MT、ST、D1、D2、D3、D4 排一列。1、3 線去西邊，2、4 線去東邊；" +
                "沒被連線的四人，前兩人去西邊、後兩人去東邊。雷線時優先級高的閒人站北、低的站南，中間是同側另一位被連線的人。")
        };

        // 繁中服分支（2026-12-23）：判定時刻移到 FallOfFaithTiming（數值沒有改），測試用同一份核對停留時間。
        private const float FettersDuration = FallOfFaithTiming.FettersDuration;
        private const double LastWaveHold = FallOfFaithTiming.LastWaveHold;
        private const double FirstLinkAt = -0.130;
        private static readonly int[] QueuePriority = { 2, 3, 0, 1, 4, 5, 6, 7 };

        private readonly SimActor[] _clones = new SimActor[3];
        private readonly Vector2[] _lockedPositions = new Vector2[4];
        private readonly float[] _chargeHeadings = new float[4];
        private int[] _targets;
        private int[] _free;
        private bool[] _fire;
        // 南邊排隊的隨機偏移與到位時間差（繁中服分支新增，〔自訂〕使用者 2026-12-14：實戰排隊會歪歪扭扭）。
        private (Vector2 Shift, double Delay)[] _queueJitter;
        // 被連線的人陣亡後，那一道連線取消，不再有拘束、衝鋒與結算（繁中服分支新增）。
        private readonly bool[] _cancelled = new bool[4];

        [SimOption] public bool EastWest { get; set; }
        [SimOption] public bool SouthQueue { get; set; }
        private bool SideGroups => EastWest || SouthQueue;
        protected override double OpeningLeadIn => 3.7;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        public P13罪壤断() : base(4, 9707)
        {
        }

        protected override void PrepareExercise()
        {
            var slots = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            _targets = slots.Take(4).ToArray();
            _free = QueuePriority.Where(slot => !_targets.Contains(slot)).ToArray();
            _fire = Enumerable.Range(0, 4).Select(_ => Random.Next(2) == 0).ToArray();
            // 繁中服分支：偏移用獨立的確定性亂數串流（SouthQueueStream），不碰段落亂數，
            // 否則多抽的 24 次會挪動之後 RetargetIfDead 的抽籤，重播與種子碼就對不上。不論是否南邊排隊都抽。
            // 沒有段落亂數來源（舊流程）就沒有重播要重現，直接用一般亂數。
            _queueJitter = SouthQueueData.Jitter(Segment != null
                ? new Random(SouthQueueData.SeedFor(RandomSource.SessionSeed, Segment.Key, Segment.Occurrence))
                : new Random());
        }

        protected override SimPosition InitialPartyPosition(int slot)
        {
            var index = Array.IndexOf(QueuePriority, slot);
            var offset = new Vector2(index < 4 ? -7 : 7, (index % 4 - 1.5f) * 3);
            if (SouthQueue)
                return Spot(Center + SouthQueueData.Offset(index) + _queueJitter[index].Shift, 0.2f);
            return Spot(Center + Orient(offset, EastWest), 0.2f);
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(_clones.Length, ready);
            for (var i = 0; i < _clones.Length; i++)
            {
                var index = i;
                Scene.SpawnMechanicActor(17820, 9708, 3021, 0xA55BF5, Center + new Vector2(0, -30), 0, actor =>
                {
                    _clones[index] = actor;
                    actorReady();
                });
            }
        }

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-3.7, () => FaceTopEnmity(Boss), "絕命戰士仇恨");
            if (SouthQueue)
                // 繁中服分支：南邊排隊時每人到位時間略有不同；依 0～7 號順序逐人移動，與 MoveAll 的取樣順序一致。
                ScheduleAtOrNow(-3.7, () =>
                {
                    // 每人一圈，人數取自排隊順序表。
                    for (var slot = 0; slot < QueuePriority.Length; slot++)
                        Move(slot, InitialPartyPosition(slot), FirstLinkAt + _queueJitter[Array.IndexOf(QueuePriority, slot)].Delay, 9, urgent: true);
                }, "罪壤斷全隊先排兩列");
            else
                ScheduleAtOrNow(-3.7, () => MoveAll(InitialPartyPosition, FirstLinkAt, 9, urgent: true), "罪壤斷全隊先排兩列");
            foreach (var time in new[] { -3.615, -0.573 })
                ScheduleAtOrNow(time, AutoAttack, "絕命戰士普攻");
            ScheduleAtOrNow(FirstLinkAt, () => Link(0, Boss, FirstLinkAt), "罪壤斷第一道連線");
        }

        private void AutoAttack() => AttackTopEnmity(ActionId.AA_P1);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline().At(0, BuildFallOfFaith(Boss, 0, 0));
            // 本體讀條到衝鋒結算期間鎖住面向，結束後恢復面向仇恨第一位（繁中服移植新增）。
            timeline.At(0, () => Boss.FollowTopEnmity = EnmityFollowMode.Disabled, "罪壤斷期間首領不轉向");
            // 串接時由 P1Schedule.MovableWindows 控制，單案也在相同時段開放拉位。
            if (!Embedded)
            {
                timeline.At(P1Schedule.PullAfterCharge, () => FollowTank(Boss), "罪壤斷後首領可被拉動");
                timeline.At(P1Schedule.SecondGloryAt - P1Schedule.FallOfFaithAt, () => TurnToTank(Boss), "收回拉位");
            }
            for (var i = 0; i < _clones.Length; i++)
            {
                var entrance = FallOfFaithTiming.FirstCloneEntrance + FallOfFaithTiming.CloneInterval * i;
                timeline.At(entrance, BuildCloneFallOfFaith(_clones[i], i + 1, entrance));
            }

            // 繁中服分支（2026-12-23）：第 3 條線（索引 2）那一側原本停到 19.1 秒，另一側第 4 條線的衝鋒與雷線扇形
            // 到 21.1～21.5 秒才判定。空檔站位會讓坦克走正北、近戰打身位時走進扇形，所以兩側一起停到 21.6 秒。
            timeline.At(13.56, () => PositionSide(2, 14.92, LastWaveHold), "奇數線換位");
            timeline.At(16.69, () => PositionSide(3, 17.45, LastWaveHold), "偶數線換位");
            timeline.At(22.670, AutoAttack, "絕命戰士普攻");
            timeline.At(24.45, Complete, "罪壤斷結束");
            return timeline;
        }

        private SimTimeline BuildCloneFallOfFaith(SimActor clone, int wave, double entrance)
        {
            const double appearAt = FallOfFaithTiming.CloneAppear;
            const double tetherAt = FallOfFaithTiming.CloneTether;
            var dir8 = 2 - wave;
            var point = Center + PolarDir8(20, dir8);
            return new SimTimeline()
                .At(0, () => clone.ActorSetPos(new Vector3(point, 0), (float)(dir8 + 4).Dir8ToRad()), "分身移至入場位置")
                .At(appearAt, () =>
                {
                    Play(clone, 7747);
                    clone.SetEnemyListVisibility(true);
                }, "絕命戰士分身現身")
                .At(tetherAt, () => Link(wave, clone, entrance + tetherAt), "罪壤斷連線")
                .At(FallOfFaithTiming.CloneCast, BuildFallOfFaith(clone, wave, entrance + FallOfFaithTiming.CloneCast));
        }

        private SimTimeline BuildFallOfFaith(SimActor caster, int wave, double castAt)
        {
            const double castDuration = FallOfFaithTiming.CastDuration;
            const double castEffectAt = FallOfFaithTiming.CastEffect;
            const double lockAt = FallOfFaithTiming.Lock;
            const double chargeAt = FallOfFaithTiming.Charge;
            const double hitDelay = FallOfFaithTiming.HitDelay;
            const double hitAt = FallOfFaithTiming.Hit;
            var fire = _fire[wave];
            var castAction = fire ? ActionId.罪壤断_火读条 : ActionId.罪壤断_雷读条;
            var chargeAction = fire ? ActionId.急冲刺_火 : ActionId.急冲刺_雷;
            var timeline = new SimTimeline()
                .At(0, () => CastFrom(caster, castAction, (float)castDuration), "罪壤斷讀條")
                .At(castEffectAt, () => caster.ExecuteActionEffect(castAction, caster, null, null, 1, 0.6f), "罪壤斷讀條結算")
                .At(lockAt, () => Lock(wave, caster), "解除連線並施加浮空拘束")
                .After(0.52, () => caster.ActorControl(ActorControlCategory.SetModelState, 28), "施法者蓄力姿態")
                .At(chargeAt, () =>
                {
                    if (!_cancelled[wave])
                        caster.ExecuteActionEffect(chargeAction, Scene.Party[_targets[wave]], _chargeHeadings[wave], null, 1, 3.1f);
                }, "雷火衝鋒")
                .After(hitDelay, () => ResolveHit(wave), "火線分攤或雷線點名結算")
                .After(0.12, () => caster.ActorControl(ActorControlCategory.SetModelState, 0), "施法者恢復姿態");

            if (!fire)
            {
                // 繁中服分支（2026-12-23）：第 3 條線判定後不提早離開，原因同上（LastWaveHold）。
                timeline.At(lockAt, () => PositionSide(wave, castAt + hitAt - 0.2,
                        wave == 2 ? Math.Max(castAt + hitAt + 0.45, LastWaveHold) : castAt + hitAt + 0.45, spread: true),
                    "雷線隊尾向兩側分散");
                timeline.At(FallOfFaithTiming.Cones, () => ResolveLightningCones(wave), "雷線三道扇形結算");
            }
            if (wave != 0)
            {
                timeline.At(hitAt + 1.72, () => Play(caster, 7737), "絕命戰士分身退場")
                    .After(1.1, () => caster.SetEnemyListVisibility(false), "分身退出敵對列表")
                    .After(0.4, () => caster.Despawn(), "回收分身");
            }
            return timeline;
        }

        private void Link(int wave, SimActor actor, double at)
        {
            // 原定被連線的人若已陣亡，從還沒被連線的活人裡改選（繁中服分支新增：首領的機制不會對陣亡者使用）。
            var retargeted = RetargetIfDead(_targets[wave], slot => !_targets.Contains(slot));
            if (retargeted < 0)
                _cancelled[wave] = true;
            else
            {
                if (retargeted != _targets[wave])
                {
                    _targets[wave] = retargeted;
                    _free = QueuePriority.Where(slot => !_targets.Contains(slot)).ToArray();
                }

                var target = _targets[wave];
                actor.TetherTo(Scene.Party[target], _fire[wave] ? 249u : 287u);
                // 繁中服移植新增：被連線的人在小隊列表上顯示點名狀態，命中時移除。狀態編號已由使用者的 ACT 記錄檔確認（2026-12-23）。
                Scene.Party[target].SetStatus(StatusId.连线点名, 14, 0, actor);
                var side = wave % 2;
                MoveInLine(target, side, wave / 2, at + 3, side == 0 ? 13.4 : 16.5);
            }

            if (wave == _targets.Length - 1)
            {
                for (var i = 0; i < _free.Length; i++)
                    MoveInLine(_free[i], i / 2, 2 + i % 2, at + 3, i < 2 ? 13.4 : 16.5);
            }
        }

        private int[] Group(int wave)
        {
            var side = wave % 2;
            return new[] { _targets[wave], _targets[wave ^ 2], _free[side * 2], _free[side * 2 + 1] };
        }

        private void PositionSide(int wave, double arrive, double hold, bool spread = false)
        {
            var group = Group(wave);
            for (var i = spread ? 2 : 0; i < group.Length; i++)
                MoveInLine(group[i], wave, i, arrive, hold, spread);
        }

        private void MoveInLine(int slot, int wave, int index, double arrive, double hold, bool spread = false)
        {
            var offset = Position(wave, index, !spread, SideGroups);
            // 繁中打法的雷線：優先級高的閒人（index 2）站北，低的（index 3）站南。
            if (SouthQueue && spread && index >= 2)
                offset.Y = index == 2 ? -Math.Abs(offset.Y) : Math.Abs(offset.Y);
            Move(slot, Spot(Center + offset, 0.2f), arrive, hold, urgent: true);
        }

        private static Vector2 Orient(Vector2 offset, bool eastWest) => eastWest ? new Vector2(offset.Y, offset.X) : offset;

        internal static Vector2 Position(int wave, int index, bool stack, bool eastWest)
        {
            var side = wave % 2 == 0 ? -1 : 1;
            if (index < 2)
                return Orient(new Vector2(0, side * (index == 0 ? 5 : 8)), eastWest);
            var across = index == 2 ? -side : side;
            var offset = stack ? new Vector2(across * 0.75f, side * 9) : new Vector2(across * 2.8f, side * 5);
            return Orient(offset, eastWest);
        }

        private void Lock(int wave, SimActor actor)
        {
            var slot = _targets[wave];
            if (_cancelled[wave])
                return;

            // 連線期間陣亡：連線消失，這一道到此為止。
            if (!IsAlive(slot))
            {
                _cancelled[wave] = true;
                actor.CancelTether();
                Scene.Party[slot].RemoveStatus(StatusId.连线点名);
                return;
            }

            var player = Scene.Party[slot];
            _lockedPositions[wave] = player.JudgementPosition;
            _chargeHeadings[wave] = (float)actor.Pos.HeadingTo(_lockedPositions[wave]);
            actor.CancelTether();
            actor.ActorMove(actor.Pos3D, _chargeHeadings[wave], 0);
            actor.ExecuteActionEffect(ActionId.浮游拘束, player, _chargeHeadings[wave], null, 1, 2.1f);
            // 首次拘束追加单体吸引，落点取拘束时锁定的位置。
            if (wave == 0)
                Scene.PlaceHelper(0, _lockedPositions[wave]).ExecuteActionEffect(ActionId.浮游拘束_追加, player, 0, null, 1, 1.1f);
            // 原生效果中另有拘束分支；Status 2304 本身没有 LockMovement 位。
            Scene.EntityManager.SetMovementLockStatus(player, (ushort)StatusId.浮游拘束, FettersDuration, 0xC8, actor);
            player.SuspendBehavior(FettersDuration);
        }

        private void ResolveHit(int wave)
        {
            var target = _targets[wave];
            var position = _lockedPositions[wave];
            if (_cancelled[wave])
                return;

            Scene.Party[target].RemoveStatus(StatusId.连线点名);
            // 拘束後才陣亡：衝鋒落空，沒有分攤或扇形。
            if (!IsAlive(target))
            {
                _cancelled[wave] = true;
                return;
            }

            if (!_fire[wave])
            {
                var helper = Scene.PlaceHelper(0, position);
                helper.ExecuteActionEffect(ActionId.罪雷, Scene.Party[target], 0, null, 1, 3.1f);
                RefreshStatus(target, StatusId.魔法受伤加重, 3.955f, helper);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                IncomingHit(ActionId.罪雷, new[] { Scene.Party[target] });
                return;
            }

            var snapshot = PartySnapshot.Capture(Scene.Party);
            // 繁中服分支：扇形頂點改用被連線者在判定快照裡的位置，不用拘束時鎖定的位置。
            // 原因：判定只看角色中心點，頂點用鎖定位置時，被連線者只要比頂點往後偏一點（NPC 實測 0.01 米、
            // 玩家因判定延遲偏 0.3 米）就被算成沒參與自己的分攤，連帶讓同組受罰死亡。
            // 實戰中被連線者一定參與火線分攤〔使用者確認〕；頂點與他的快照位置相同時，距離為 0，必定命中。
            var origin = snapshot.Get(target).Position;
            // 火線朝離目標最近、還活著的人發射；沒有其他活人時朝目標自己的面向。
            var candidates = snapshot.Nearest(origin, 1, Scene.Party[target]);
            var heading = candidates.Count != 0 ? (float)origin.HeadingTo(candidates[0].Position) : Scene.Party[target].Heading;
            var mechanic = HitArea("火線四人分攤", ActionArea.Cone(60, 90), origin, heading, result =>
            {
                var helper = Scene.PlaceHelper(0, origin, heading);
                helper.ExecuteActionEffect(ActionId.罪烈焰, helper, heading, result.HitActors, 8, 0.6f);
                RefreshStatus(result, StatusId.魔法受伤加重, 3.955f, helper);
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                IncomingHit(ActionId.罪烈焰, result.HitActors);
            }, Group(wave));
            mechanic.LockedSnapshot = snapshot;
            Scene.Run(mechanic);
        }

        private void ResolveLightningCones(int wave)
        {
            if (_cancelled[wave])
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            var target = _targets[wave];
            var position = _lockedPositions[wave];
            var group = Group(wave);
            Scene.Run(snapshot.Nearest(position, 3, Scene.Party[target]).Select((member, i) =>
            {
                var heading = (float)position.HeadingTo(member.Position);
                var cone = HitArea("雷線扇形", ActionArea.Cone(60, 120), position, heading, result =>
                {
                    var helper = Scene.PlaceHelper(i + 1, position, heading);
                    helper.ExecuteActionEffect(ActionId.弓形冲波, helper, heading, result.HitActors, 1, 0.6f);
                    RefreshStatus(result, StatusId.魔法受伤加重, 3.955f, helper);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    IncomingHit(ActionId.弓形冲波, result.HitActors);
                }, group.Contains(member.Slot) ? new[] { member.Slot } : Array.Empty<int>());
                cone.Exclude = Scene.Party[target];
                cone.LockedSnapshot = snapshot;
                return (SimCheck)cone;
            }));
        }
    }
}
