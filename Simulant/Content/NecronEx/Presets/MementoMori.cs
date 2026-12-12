using Simulant.Content.NecronEx.Data;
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

namespace Simulant.Content.NecronEx.Presets
{
    internal enum MementoMoriSide
    {
        Any, EastFourLines, WestFourLines
    }

    internal enum MementoMoriRow
    {
        Any, Second, Third, Fourth
    }

    // 極 永恆黑暗殲滅戰的「死亡警告＋黑暗一擊」（繁中服分支新增）。
    // 時間與觸手位置取自使用者提供的 ACT 記錄檔，數值、來源與站位規則在 Data/MementoMoriData.cs。
    [PhaseSelectionOrder(4)]
    internal sealed class MementoMori : NecronPreset
    {
        public override string Name => "4 死亡警告＋黑暗一擊";
        public override string Author => "Claude（依 ACT 記錄檔）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增。時間、觸手位置與站法取自實戰的 ACT 記錄檔。\n\n" +
            "首領讀條後先放辣尾（場地中間寬 12 的直條），之後中間留下持續傷害的區域，並排出五隻觸手。" +
            "四隻觸手朝同一側放橫向直線，一隻朝另一側；同時八個人被點名大圈分散（半徑 10），重疊的人會陣亡。\n\n" +
            "四條直線那一側只剩一排安全（反向那隻觸手所在的排），另一側只有那一排危險。\n\n" +
            "站法：兩個坦克去四條直線那一側，站在安全的那一排；其他六人去另一側，D1、D2 最北，D3、D4 最南，治療在中間避開危險的那一排" +
            "（危險排在正中間時 H1 站它北邊、H2 站它南邊）。每一對都是一個靠西、一個靠東：MT、H1、D1、D3 靠西，ST、H2、D2、D4 靠東。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<MementoMoriSide>(nameof(Side), "四條直線的方向", MementoMoriSide.Any, new Map<MementoMoriSide>
            {
                [MementoMoriSide.Any] = "隨機",
                [MementoMoriSide.EastFourLines] = "東側四條（坦克去東側）",
                [MementoMoriSide.WestFourLines] = "西側四條（坦克去西側）"
            }),
            new ComboBoxOption<MementoMoriRow>(nameof(Row), "反向觸手在第幾排", MementoMoriRow.Any, new Map<MementoMoriRow>
            {
                [MementoMoriRow.Any] = "隨機",
                [MementoMoriRow.Second] = "第 2 排",
                [MementoMoriRow.Third] = "第 3 排（正中間）",
                [MementoMoriRow.Fourth] = "第 4 排"
            })
        };

        [SimOption] public MementoMoriSide Side { get; set; }
        [SimOption] public MementoMoriRow Row { get; set; }

        private const double TailAt = MementoMoriData.TailAt;
        private const double LinesAt = MementoMoriData.LinesAt;
        private const double SpreadAt = MementoMoriData.SpreadAt;
        private const double HandsAppearAt = TailAt + 0.4;
        private const double ZoneAppearsAt = MementoMoriData.ZoneAppearsAt;
        private const double ZoneEndsAt = MementoMoriData.ZoneEndsAt;
        private bool _zoneShown;
        private readonly SimActor[] _hands = new SimActor[5];
        private readonly bool[] _burned = new bool[8];
        private bool _eastFourLines;
        private int _oddRow;
        internal bool EastFourLines => _eastFourLines;
        internal int OddRow => _oddRow;
        /// <summary>串接時後面接的不是黑暗一擊（群體恐慌那一次接的是青藍衝擊），沒有八人分散。</summary>
        internal bool NoSpread;
        /// <summary>串接時由別的段落負責走位。</summary>
        internal bool SkipMoves;

        protected override double OpeningLeadIn => 3;

        // 八個輔助施法者負責八個分散大圈。
        public MementoMori() : base(8)
        {
        }

        protected override void PrepareExercise()
        {
            _eastFourLines = Side == MementoMoriSide.Any ? Random.Next(2) == 0 : Side == MementoMoriSide.EastFourLines;
            _oddRow = Row == MementoMoriRow.Any
                ? MementoMoriData.OddRows[Random.Next(MementoMoriData.OddRows.Length)]
                : (int)Row;
        }

        // 觸手先放在場外遠處，要用時才移到位置上。
        protected override void PrepareAdditionalActors(Action ready) => AcquireHands(_hands, ready);

        // 開場在場地中間一帶，辣尾讀條時才往兩側散開。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 91 + slot * 2.6f), 1.5f);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static float Heading(bool facesEast) => (float)(facesEast ? Math.PI / 2 : -Math.PI / 2);
        private static ActionArea Line => ActionArea.Rectangle(MementoMoriData.LineLength, MementoMoriData.LineWidth);

        protected override SimTimeline BuildExercise()
        {
            var action = _eastFourLines ? ActionId.死亡警告_東側四線 : ActionId.死亡警告_西側四線;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim($"死亡警告：{(_eastFourLines ? "東" : "西")}側四條直線，反向觸手在第 {_oddRow + 1} 排（Y {MementoMoriData.RowY[_oddRow]:0}）。");
                    CastBoss(action, MementoMoriData.CastShown);
                }, "死亡警告讀條")
                .At(0.8, () =>
                {
                    if (!SkipMoves)
                        MoveAll(slot => Spot(MementoMoriData.StagingPosition(slot, _eastFourLines), MementoMoriData.SpotRadius),
                            TailAt - 0.8, HandsAppearAt + 0.6, urgent: true);
                }, "離開場地中間，到各自要去的那一側")
                .At(TailAt, () => Run(AvoidFromBoss("死亡警告的辣尾", action,
                    ActionArea.Rectangle(MementoMoriData.TailLength, MementoMoriData.TailWidth), severity: MechanicFailureSeverity.Warning)), "辣尾結算")
                .At(HandsAppearAt, () =>
                {
                    for (var row = 0; row < _hands.Length; row++)
                        _hands[row].ActorSetPos(new Vector3(MementoMoriData.HandPosition(_eastFourLines, _oddRow, row), 0),
                            Heading(MementoMoriData.FacesEast(_eastFourLines, _oddRow, row)));
                }, "場中出現五隻觸手")
                .At(ZoneAppearsAt, () => ShowZone(true), "場中出現紫色區域")
                .At(ZoneEndsAt, () => ShowZone(false), "場中的紫色區域消失")
                .At(HandsAppearAt + 0.6, () =>
                {
                    if (!SkipMoves)
                        // 站在分散位置直到場中的紫色區域消失。原本只站到大圈結算後 0.3 秒，之後隊員空閒走動會晃進還沒消失的紫色區域
                        // （2026-12-11 使用者實測：ST 幾乎每次都踩到；記錄檔顯示都發生在停留結束之後）。
                        MoveAll(slot => Spot(MementoMoriData.SpreadPosition(slot, _eastFourLines, _oddRow),
                            MementoMoriData.SpotRadius), MementoMoriData.SpreadCastAt, Math.Max(SpreadAt, ZoneEndsAt) + 0.3, urgent: true);
                }, "看清楚反向的觸手後就分散位置")
                .At(MementoMoriData.SpreadCastAt, () =>
                {
                    if (NoSpread)
                        return;
                    CastBoss(ActionId.黑暗一擊_讀條, MementoMoriData.SpreadCastShown);
                    for (var slot = 0; slot < Arena.Party.Count; slot++)
                        Marker(slot, MementoMoriData.SpreadMarker);
                }, "黑暗一擊讀條，全員被點名分散")
                .At(MementoMoriData.LinesCastAt, () =>
                {
                    for (var row = 0; row < _hands.Length; row++)
                        _hands[row].Cast(ActionId.壓潰_場中, target: _hands[row], castTime: MementoMoriData.LinesCastShown,
                            omenHeading: Heading(MementoMoriData.FacesEast(_eastFourLines, _oddRow, row)), executeOnFinish: false);
                }, "五隻觸手讀條")
                .At(LinesAt, ResolveLines, "五條橫向直線結算")
                .At(SpreadAt, () =>
                {
                    if (!NoSpread)
                        ResolveSpread();
                }, "八人大圈分散結算")
                .At(SpreadAt + 0.8, () =>
                {
                    foreach (var hand in _hands)
                        hand.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
                }, "觸手消失")
                .At(ZoneEndsAt + 0.5, Complete, "死亡警告結束");

            // 紫色區域存在期間，定時檢查有沒有人站在裡面。
            for (var time = ZoneAppearsAt + 0.3; time < ZoneEndsAt; time += 0.5)
                timeline.At(time, CheckZone, "場中持續傷害區域檢查");
            return timeline;
        }

        private void ResolveLines()
        {
            var lines = new List<SimMechanic>();
            for (var i = 0; i < _hands.Length; i++)
            {
                var row = i;
                var hand = _hands[row];
                var origin = MementoMoriData.HandPosition(_eastFourLines, _oddRow, row);
                var heading = Heading(MementoMoriData.FacesEast(_eastFourLines, _oddRow, row));
                var name = $"第 {row + 1} 排觸手的直線";
                lines.Add(new AreaMechanic(name, Line, origin)
                {
                    Heading = heading,
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => hand.ExecuteActionEffect(ActionId.壓潰_場中, hand, heading, result.HitActors, 8, 0.6f),
                    Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                        .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }
            Run(lines);
        }

        private void ResolveSpread()
        {
            Boss.ExecuteActionEffect(ActionId.黑暗一擊_讀條, Boss, null, null, 1, 0.6f);
            var snapshot = PartySnapshot.Capture(Arena.Party);
            var circles = new List<SimMechanic>();
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                var circle = Spread("黑暗一擊（大圈分散）", ActionId.黑暗一擊_大圈, slot, MementoMoriData.SpreadRadius, slot);
                circle.LockedSnapshot = snapshot;
                circles.Add(circle);
            }
            Run(circles);
            foreach (var actor in AliveParty)
                actor.SetStatus(StatusId.魔法受傷加重, MementoMoriData.SpreadVulnerabilityDuration, 0, Boss);
        }

        private void ShowZone(bool show)
        {
            if (_zoneShown == show)
                return;
            _zoneShown = show;
            MapEffect(MementoMoriData.ZoneMapEffectSlot, show ? MementoMoriData.ZoneMapEffectOn : MementoMoriData.ZoneMapEffectOff);
        }

        // 中途停止時把紫色區域收掉，避免留在場上。
        protected override void OnStop()
        {
            base.OnStop();
            ShowZone(false);
        }

        private void CheckZone()
        {
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsAlive(slot) || !MementoMoriData.InStrip(Arena.Party[slot].JudgementPosition))
                    continue;

                Arena.Party[slot].SetStatus(StatusId.持續傷害, MementoMoriData.DotDuration, 0, Boss);
                // 每個人只提示一次。
                if (_burned[slot])
                    continue;
                _burned[slot] = true;
                Report(MechanicError.Rule("場中的持續傷害區域", new[] { slot }, "站進了場中的紫色區域。").WithAttribution(new[] { slot }));
            }
        }
    }
}
