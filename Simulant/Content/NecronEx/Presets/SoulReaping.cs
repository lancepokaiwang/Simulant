using Simulant.Content.NecronEx.Data;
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
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum SoulReapingStored
    {
        Any, Wings, Tail
    }

    internal enum SoulReapingWave
    {
        Any, Two, Four
    }

    // 極 永恆黑暗殲滅戰的「青藍之魂＋青藍二重波／四重波」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/SoulReapingData.cs。
    [PhaseSelectionOrder(5)]
    internal sealed class SoulReaping : NecronPreset
    {
        public override string Name => "5 青藍之魂＋二重／四重波";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與站位取自實戰的 ACT 記錄檔。\n\n" +
            "首領先讀青藍之魂，儲存兩翼（中間安全）或辣尾（兩側安全），身前會出現標記。接著讀二重波或四重波：" +
            "從首領發出兩個或四個窄扇形，二重波每個扇形要四人分攤，四重波每個要兩人分攤。儲存的技能和扇形幾乎同時結算。\n\n" +
            "分組：二重波是 MT、H1、D1、D3 一組，ST、H2、D2、D4 一組；四重波是 MT＋D1、H1＋D3、ST＋D2、H2＋D4。\n\n" +
            "同時被兩個扇形掃到會陣亡；分攤人數不足或被儲存的技能打到會附加受傷加重。" +
            "扇形的角度（20 度）是推論；「辣尾＋四重波」在記錄檔沒有出現過，那一種的站位是我自己訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<SoulReapingStored>(nameof(Stored), "儲存的技能", SoulReapingStored.Any, new Map<SoulReapingStored>
            {
                [SoulReapingStored.Any] = "隨機",
                [SoulReapingStored.Wings] = "兩翼（站中間）",
                [SoulReapingStored.Tail] = "辣尾（站兩側）"
            }),
            new ComboBoxOption<SoulReapingWave>(nameof(Wave), "分攤", SoulReapingWave.Any, new Map<SoulReapingWave>
            {
                [SoulReapingWave.Any] = "隨機",
                [SoulReapingWave.Two] = "二重波（四人一組）",
                [SoulReapingWave.Four] = "四重波（兩人一組）"
            })
        };

        [SimOption] public SoulReapingStored Stored { get; set; }
        [SimOption] public SoulReapingWave Wave { get; set; }

        private const int FirstStripHelper = 0;
        private const int FirstConeHelper = 2;
        private bool _wings;
        private bool _four;
        internal bool Wings => _wings;
        internal bool Four => _four;
        /// <summary>
        /// 二重波／四重波開始讀條的時間。預設緊接在青藍之魂之後；串接時第二次青藍之魂要隔約 38.6 秒才讀波，
        /// 之後的時間（儲存的技能、扇形）都跟著順延。
        /// </summary>
        internal double WaveCastAt = SoulReapingData.WaveCastAt;
        private double Shift => WaveCastAt - SoulReapingData.WaveCastAt;
        private double StoredCastAt => SoulReapingData.StoredCastAt + Shift;
        private double WavesAt => SoulReapingData.WavesAt + Shift;

        protected override double OpeningLeadIn => 3;

        // 兩個輔助施法者負責儲存的技能，四個負責扇形。
        public SoulReaping() : base(6)
        {
        }

        protected override void PrepareExercise()
        {
            _wings = Stored == SoulReapingStored.Any ? Random.Next(2) == 0 : Stored == SoulReapingStored.Wings;
            _four = Wave == SoulReapingWave.Any ? Random.Next(2) == 0 : Wave == SoulReapingWave.Four;
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 96 + slot * 1.2f), 2.5f);

        protected override void SchedulePrelude()
        {
            BeforeOpening(-3, SetOpeningEnmity, "開場仇恨");
            BeforeOpening(-2, AttackTopEnmity, "首領普攻");
        }

        private SimPosition StackSpot(int slot, bool four) => Spot(SoulReapingData.Position(slot, _wings, four), SoulReapingData.SpotRadius);

        protected override SimTimeline BuildExercise()
        {
            var wave = _four ? ActionId.青藍四重波 : ActionId.青藍二重波;
            // 儲存後隔很久才放的時候，中間還有別的機制，不在看到標記時就集合。
            var immediate = Shift < 0.5;
            return new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim($"青藍之魂：儲存{(_wings ? "兩翼（中間安全）" : "辣尾（兩側安全）")}，之後是{(_four ? "四重波（兩人一組）" : "二重波（四人一組）")}。");
                    CastBoss(ActionId.青藍之魂, SoulReapingData.CastShown);
                }, "青藍之魂讀條")
                .At(SoulReapingData.MarkerAt, () => Boss.ActorControl(ActorControlCategory.TargetIcon,
                    _wings ? SoulReapingData.WingsMarker : SoulReapingData.TailMarker, Boss.Id), "首領身上出現儲存技能的標記")
                // 看到標記後先照四人一組的位置站；讀條出來如果是四重波再分成兩人一組。
                .At(SoulReapingData.MarkerAt + 0.8, () =>
                {
                    if (immediate)
                        MoveAll(slot => StackSpot(slot, false), WaveCastAt - 0.5, WaveCastAt + 0.6, urgent: true);
                }, "依儲存的技能到安全區集合")
                .At(SoulReapingData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍之魂, Boss, null, null, 1, 0.6f), "青藍之魂讀條結算")
                .At(WaveCastAt, () => CastBoss(wave, SoulReapingData.WaveCastShown), "二重波／四重波讀條")
                .At(WaveCastAt + 0.6, () => MoveAll(slot => StackSpot(slot, _four), StoredCastAt - 1,
                    WavesAt + 0.3, urgent: true), "依讀條分成四人或兩人一組")
                .At(SoulReapingData.WaveEffectAt + Shift, () => Boss.ExecuteActionEffect(wave, Boss, null, null, 1, 0.6f), "二重波／四重波讀條結算")
                .At(StoredCastAt, () =>
                {
                    Boss.ExecuteActionEffect(_wings ? ActionId.青藍波動_兩翼動作 : ActionId.青藍波動_辣尾動作, Boss, null, null, 1, 0.6f);
                    if (_wings)
                    {
                        CastFromHelper(FirstStripHelper, ActionId.青藍波動_兩翼, ColdGripData.WestWing, 0, SoulReapingData.StoredCastShown);
                        CastFromHelper(FirstStripHelper + 1, ActionId.青藍波動_兩翼, ColdGripData.EastWing, 0, SoulReapingData.StoredCastShown);
                    }
                    else
                        CastFromHelper(FirstStripHelper, ActionId.青藍波動_辣尾, SoulReapingData.TailOrigin, 0, SoulReapingData.StoredCastShown);
                }, "儲存的技能讀條")
                .At(SoulReapingData.StoredAt + Shift, ResolveStored, "儲存的技能結算")
                .At(WavesAt, ResolveWaves, "分攤扇形結算")
                .At(WavesAt + 1.8, Complete, "青藍之魂結束");
        }

        private void ResolveStored()
        {
            var strip = ActionArea.Rectangle(SoulReapingData.StripLength, SoulReapingData.StripWidth);
            if (_wings)
                Run(new SimMechanic[]
                {
                    Avoid("儲存的兩翼（西）", ActionId.青藍波動_兩翼, ColdGripData.WestWing, FirstStripHelper, strip, severity: MechanicFailureSeverity.Warning),
                    Avoid("儲存的兩翼（東）", ActionId.青藍波動_兩翼, ColdGripData.EastWing, FirstStripHelper + 1, strip, severity: MechanicFailureSeverity.Warning)
                });
            else
                Run(Avoid("儲存的辣尾", ActionId.青藍波動_辣尾, SoulReapingData.TailOrigin, FirstStripHelper, strip, severity: MechanicFailureSeverity.Warning));
        }

        private void ResolveWaves()
        {
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var origin = SoulReapingData.TailOrigin;
            var cone = ActionArea.Cone(SoulReapingData.ConeRange, SoulReapingData.ConeAngle);
            var action = _four ? ActionId.衝擊波_四重 : ActionId.衝擊波_二重;
            var groups = SoulReapingData.Groups(_four);
            var hits = new int[Arena.Party.Count];
            var waves = new List<SimMechanic>();
            for (var i = 0; i < groups.Length; i++)
            {
                var index = i;
                var members = groups[index];
                // 每個扇形瞄準該組一名還活著的人（記錄檔中被瞄準的人每次不同）；整組陣亡就沒有這個扇形。
                var alive = members.Where(slot => !snapshot.IsDead(slot)).ToArray();
                if (alive.Length == 0)
                    continue;

                var target = alive[Random.Next(alive.Length)];
                var heading = (float)origin.HeadingTo(snapshot.Get(target).Position);
                foreach (var member in snapshot.InArea(cone, origin, heading))
                    if (!PartySnapshot.IsDead(member))
                        hits[member.Slot]++;

                var name = _four ? $"四重波（{string.Join("＋", members.Select(slot => Roles[slot]))}）" : $"二重波（{Roles[members[0]]} 組）";
                waves.Add(new AreaMechanic(name, cone, origin)
                {
                    LockedSnapshot = snapshot,
                    Heading = heading,
                    MinPlayers = members.Length,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        var helper = Helper(FirstConeHelper + index, origin, heading);
                        helper.ExecuteActionEffect(action, snapshot.Get(target).Actor, heading, result.HitActors, 8, 0.6f);
                        foreach (var member in result.Participants)
                            if (IsAlive(member.Slot))
                                member.Actor.SetStatus(StatusId.魔法受傷加重, SoulReapingData.VulnerabilityDuration, 0, Boss);
                    },
                    Failed = result => Report(result.DescribeFailure(name, members)
                        .WithAttribution(members.Contains(Self) != result.Participants.Any(member => member.Slot == Self)
                            ? new[] { Self } : Array.Empty<int>(), "可能是自身沒有站進自己那一組的扇形"), result)
                });
            }
            Run(waves);

            // 每個扇形都附帶短暫的魔法受傷加重，同時被兩個以上掃到視為陣亡。〔推論〕
            var doubled = Enumerable.Range(0, hits.Length).Where(slot => hits[slot] >= 2).ToArray();
            if (doubled.Length != 0)
            {
                Report(MechanicError.Rule("分攤扇形", doubled, "同時被兩個以上的扇形掃到。").WithAttribution(doubled));
                Kill(doubled, "分攤扇形");
            }
        }
    }
}
