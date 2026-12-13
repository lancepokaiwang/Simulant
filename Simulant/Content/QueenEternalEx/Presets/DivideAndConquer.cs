using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Simulation.Mechanics;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.QueenEternalEx.Presets
{
    // 極 永恆女王殲滅戰：訴諸武力、分治法、王土（繁中服分支新增）。時間與站位取自 ACT 記錄檔（第二次通關）。
    [PhaseSelectionOrder(2)]
    internal sealed class DivideAndConquer : QueenPreset
    {
        public override string Name => "2 訴諸武力與分治法";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中服分支新增。時間與站位取自實戰的 ACT 記錄檔（兩次通關），接在風之虛景之後。\n\n" +
            "訴諸武力：先打 MT、3 秒後打 ST 的死刑；同一名坦克連吃兩下、或坦克以外的人吃到都會陣亡。\n\n" +
            "分治法：首領依隨機順序點名八個人（首領頭上出現連到你的標記），點名約 3 秒後從首領朝你放一條直線（寬 5）。" +
            "每個人在自己的方位引導：MT 西北角、D1、D3、H1、H2、D4、D2 依序往東排成扇形，ST 東北角。引導完走到旁邊的空隙，" +
            "八條直線最後會在原處再放一次。之後王土全體傷害。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
        };

        internal override double StartAt => 104;
        protected override double OpeningLeadIn => 2;

        // 〔記錄檔〕各職能引導的方位（從首領看，0 度朝南、正數朝東）與距離首領的距離。八場都一樣，跟點名順序無關。
        private static readonly (float Degrees, float Distance)[] BaitAngles =
        {
            (-86.5f, 18), (86, 18.6f), (-19, 18), (12, 20), (-58.5f, 16), (50, 10.5f), (-35, 21.5f), (29, 20),
        };
        // 〔記錄檔〕引導完之後站的空隙（相對場地中心）。
        private static readonly Vector2[] GapSpots =
        {
            new Vector2(-17.3f, -15), new Vector2(17.2f, -12.8f), new Vector2(-1.4f, 3.6f), new Vector2(-0.6f, 2.2f),
            new Vector2(-17, -14.6f), new Vector2(17.4f, -13.1f), new Vector2(-17.8f, -4.8f), new Vector2(14, -3.7f),
        };
        // 〔記錄檔〕訴諸武力時的站位（開怪後 110 秒）。
        private static readonly Vector2[] TankbusterSpots =
        {
            new Vector2(-5.8f, -14.6f), new Vector2(14.2f, -15.9f), new Vector2(-4.9f, -1.8f), new Vector2(2.5f, 0),
            new Vector2(0, -0.9f), new Vector2(8.1f, -13.5f), new Vector2(-12, -2), new Vector2(10, -3),
        };
        private const double ProsecutionAt = 108.06;
        private const double CastAt = 119.32;
        private const double FirstIconAt = 123.75;
        private const double IconInterval = 1.005;
        private const double BaitDelay = 3.09;
        private const double ReplayCastAt = 134.98;
        private const double ReplayAt = 137.96;
        private const double RoyalDomainCastAt = 140.96;
        private const double RoyalDomainAt = 145.92;
        private const float LineLength = 60, LineWidth = 5;

        private int[] _order;
        private readonly float[] _headings = new float[8];
        private readonly bool[] _baited = new bool[8];

        // 輔助施法者：0～7 八條直線。
        public DivideAndConquer() : base(8)
        {
        }

        protected override void PrepareExercise()
        {
            _order = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            Array.Clear(_baited, 0, 8);
        }

        protected override void SchedulePrelude() => ScheduleAtOrNow(-2, SetOpeningEnmity, "開場仇恨");

        protected override SimPosition InitialPartyPosition(int slot) => Spot(Center + TankbusterSpots[slot], 1);

        private static Vector2 Origin2 => new Vector2(Scene.BossPosition.X, Scene.BossPosition.Y);

        private static SimPosition BaitSpot(int slot)
        {
            var (degrees, distance) = BaitAngles[slot];
            return Spot(Origin2 + Polar(distance, degrees.Deg()), 0.4f);
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => MoveAll(slot => InitialPartyPosition(slot), R(ProsecutionAt), R(CastAt)), "死刑站位");
            ScheduleAutoAttacks(timeline, R(103.90), R(ProsecutionAt));
            AddProsecution(timeline, ProsecutionAt);
            timeline.At(R(CastAt), () =>
            {
                CastBoss(ActionId.分治法, 7.2f);
                MoveAll(BaitSpot, R(FirstIconAt) - 0.3, R(ReplayCastAt), urgent: true);
                _host.LogSim("分治法點名順序：" + string.Join("、", _order.Select(slot => Roles[slot])));
            }, "分治法讀條，各自到引導的方位");
            for (var i = 0; i < 8; i++)
            {
                var index = i;
                var iconAt = FirstIconAt + i * IconInterval;
                timeline.At(R(iconAt), () => Icon(_order[index]), "分治法點名")
                    .At(R(iconAt + BaitDelay), () => Bait(index), "分治法直線");
            }
            timeline.At(R(CastAt + 7.47), () => Boss.ExecuteActionEffect(ActionId.分治法, Boss, null, null, 1, 0.1f), "分治法讀完")
                .At(R(ReplayCastAt), CastReplay, "八條直線重放讀條")
                .At(R(ReplayAt), ResolveReplay, "八條直線重放")
                .At(R(ReplayAt + 0.3), () => MoveAll(slot => Spot(Center + new Vector2(slot % 2 == 0 ? -1.5f : 1.5f, slot < 2 ? -2 : 1), 1),
                    R(RoyalDomainAt) - 1, R(RoyalDomainAt + 2)), "回到首領前面")
                .At(R(RoyalDomainCastAt), () => Boss.Cast(ActionId.王土, target: null, castTime: 4.7f, omenPosition: new Vector3(Center, 0), executeOnFinish: false), "王土讀條")
                .At(R(RoyalDomainAt), () => Raidwide(ActionId.王土), "王土")
                .At(R(RoyalDomainAt + 2), Complete, "分治法結束");
            ScheduleAutoAttacks(timeline, R(149.00), R(RoyalDomainAt + 2));
            return timeline;
        }

        private void Icon(int slot)
        {
            if (IsAlive(slot))
                Boss.ActorControl(ActorControlCategory.TargetIcon, 0x209, Arena.Party[slot].Id);
        }

        /// <summary>從首領朝被點名的人放直線；被點名的人以外被打到的人受罰。被點名的人已陣亡時這一條不放。</summary>
        private void Bait(int index)
        {
            var target = _order[index];
            if (!IsAlive(target))
            {
                _headings[index] = float.NaN;
                return;
            }
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var heading = (float)Origin2.HeadingTo(snapshot.Get(target).Position);
            _headings[index] = heading;
            _baited[target] = true;
            var area = ActionArea.Rectangle(LineLength, LineWidth);
            var hits = snapshot.InArea(area, Origin2, heading).Where(member => !PartySnapshot.IsDead(member)).ToArray();
            var helper = Helper(index, Origin2, heading);
            helper.ExecuteActionEffect(ActionId.分治法_引導, Arena.Party[target], heading, hits.Select(member => member.Actor), 8, 0.1f);
            foreach (var member in hits.Where(member => member.Slot != target))
                PunishHit(member.Slot, "分治法", $"站在 {Roles[target]} 引導的直線上。", Boss);
            // 引導完的人走到空隙（記錄檔：每個人引導完才離開自己的方位）。
            if (IsSimulated(target))
                Move(target, Spot(Center + GapSpots[target], 0.4f), R(ReplayCastAt), R(ReplayAt + 0.3), urgent: true);
        }

        private void CastReplay()
        {
            for (var i = 0; i < 8; i++)
                if (!float.IsNaN(_headings[i]))
                    Helper(i, Origin2, _headings[i]).Cast(ActionId.分治法_重放, target: Helpers[i], castTime: 2.7f, omenHeading: _headings[i], executeOnFinish: false);
        }

        private void ResolveReplay()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var area = ActionArea.Rectangle(LineLength, LineWidth);
            var hitBy = new int[8];
            for (var i = 0; i < 8; i++)
            {
                if (float.IsNaN(_headings[i]))
                    continue;
                var hits = snapshot.InArea(area, Origin2, _headings[i]).Where(member => !PartySnapshot.IsDead(member)).ToArray();
                Helpers[i].ExecuteActionEffect(ActionId.分治法_重放, Helpers[i], _headings[i], hits.Select(member => member.Actor), 8, 0.1f);
                foreach (var member in hits)
                    hitBy[member.Slot]++;
            }
            for (var slot = 0; slot < 8; slot++)
                if (hitBy[slot] > 0)
                    PunishHit(slot, "分治法（重放）", "站在重放的直線上。", Boss, lethal: hitBy[slot] >= 2);
        }
    }
}
