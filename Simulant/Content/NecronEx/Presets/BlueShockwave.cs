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
    internal enum BlueShockwaveTanks
    {
        Swap, Invulnerable
    }

    // 極 永恆黑暗殲滅戰的「青藍衝擊」（繁中服分支新增）。
    // 時間與位置取自使用者提供的 ACT 記錄檔，數值與來源在 Data/BlueShockwaveData.cs。
    [PhaseSelectionOrder(1)]
    internal sealed class BlueShockwave : NecronPreset
    {
        public override string Name => "1 青藍衝擊";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增。時間與位置取自實戰的 ACT 記錄檔；扇形的角度是由命中紀錄推得的 90 度。\n\n" +
            "首領讀條 5.7 秒，讀完後放兩段大範圍扇形，兩段相隔約 4.1 秒，每段都會附加約 5 秒的魔法受傷加重。第一段的目標在讀條開始時就鎖定（場上的紅色扇形提示會跟著他），讀條期間換坦也不會改變；第二段打當下的仇恨第一位。" +
            "同一個人沒開無敵連吃兩段會陣亡；坦克以外的人被扇形掃到也會陣亡。\n\n" +
            "站位：MT 在西北角吃第一段，ST 在東北角挑釁後吃第二段，其他人在場中集合。\n\n" +
            "你是 MT 時，隊友 ST 會在第一段後自動挑釁；你是 ST 時要自己挑釁。選「MT 無敵單吃」時沒有人挑釁，MT 要開無敵吃兩段（隊友 MT 會自動開）。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<BlueShockwaveTanks>(nameof(Tanks), "坦克處理方式", BlueShockwaveTanks.Swap, new Map<BlueShockwaveTanks>
            {
                [BlueShockwaveTanks.Swap] = "換坦（MT 第一段、ST 第二段）",
                [BlueShockwaveTanks.Invulnerable] = "MT 無敵單吃"
            })
        };

        [SimOption] public BlueShockwaveTanks Tanks { get; set; }

        private const int ConeHelper = 0;
        private const double FirstHitAt = BlueShockwaveData.FirstHitAt;
        private const double SecondHitAt = BlueShockwaveData.SecondHitAt;
        private int _firstTarget = -1;
        /// <summary>讀條開始時仇恨第一位的坦克，以及另一位坦克。換坦時由後者挑釁；無敵單吃時由前者開無敵。</summary>
        private int _firstTank;
        private int _secondTank = 1;
        /// <summary>串接時延後全隊走位的秒數（前一個機制還沒結束時使用）。</summary>
        internal double MoveDelay;
        /// <summary>串接時，第二段之後隊友 MT 把仇恨挑釁回來（記錄檔中兩次青藍衝擊都是 MT 吃第一段）。</summary>
        internal bool ProvokeBack;
        /// <summary>串接時只指揮兩位坦克到東北、西北角，其他人由別的段落負責（群體恐慌時其他人在踩塔）。</summary>
        internal bool TanksOnly;
        /// <summary>讀條開始時鎖定的第一段目標。</summary>
        private SimActor _aimed;

        protected override double OpeningLeadIn => 4;

        public BlueShockwave() : base(1)
        {
        }

        protected override SimPosition InitialPartyPosition(int slot) => Position(slot);

        private SimPosition Position(int slot)
        {
            if (slot == 0)
                return Spot(BlueShockwaveData.FirstTankSpot, 0.5f);
            if (slot == 1 && Tanks == BlueShockwaveTanks.Swap)
                return Spot(BlueShockwaveData.SecondTankSpot, 0.5f);
            return Spot(BlueShockwaveData.PartySpot, BlueShockwaveData.PartySpotRadius);
        }

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-4, SetOpeningEnmity, "開場仇恨");
            // 讀條前的兩次普攻。讀條開始後首領不普攻。
            foreach (var time in new[] { -1 - BlueShockwaveData.AutoAttackInterval, -1.0 })
                ScheduleAtOrNow(time, AttackTopEnmity, "首領普攻");
        }

        protected override SimTimeline BuildExercise()
            => new SimTimeline()
                .At(0, () =>
                {
                    CastBoss(ActionId.青藍衝擊_讀條, BlueShockwaveData.CastShown);
                    // 場上的紅色扇形提示：標記掛在首領身上，指向讀條開始當下的仇恨第一位，並跟著他移動（使用者確認外觀；
                    // 記錄檔 10 次讀條的標記對象都是當時的主坦）。
                    // 第一段的目標在讀條開始時就鎖定，讀條期間換坦也不會改變（使用者說明）。
                    _aimed = TopEnmity();
                    if (_aimed != null)
                        Boss.ActorControl(ActorControlCategory.TargetIcon, BlueShockwaveData.BossMarker, _aimed.Id);
                    _firstTank = _aimed != null && Arena.Party.IndexOf(_aimed) == 1 ? 1 : 0;
                    _secondTank = 1 - _firstTank;
                }, "青藍衝擊讀條")
                .At(MoveDelay, () =>
                {
                    if (!TanksOnly)
                    {
                        MoveAll(Position, MoveDelay + 3, SecondHitAt + 0.3, urgent: true);
                        return;
                    }
                    Move(0, Spot(BlueShockwaveData.FirstTankSpot, 0.5f), MoveDelay + 3, SecondHitAt + 0.3, urgent: true);
                    Move(1, Spot(BlueShockwaveData.SecondTankSpot, 0.5f), MoveDelay + 3, SecondHitAt + 0.3, urgent: true);
                }, "全隊就位")
                .At(BlueShockwaveData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍衝擊_讀條, Boss, null, null, 1, 0.6f), "青藍衝擊讀條結算")
                .At(FirstHitAt - 1.5, () =>
                {
                    // 隊友 MT 選擇無敵單吃時，在第一段前開無敵。
                    if (Tanks == BlueShockwaveTanks.Invulnerable && IsSimulated(_firstTank) && IsAlive(_firstTank))
                        Arena.EntityManager.UseInvulnerability(Arena.Party[_firstTank]);
                }, "隊友坦克開啟無敵")
                .At(FirstHitAt, () => ResolveCone("青藍衝擊第一段", second: false), "青藍衝擊第一段")
                .At(FirstHitAt + 0.5, () =>
                {
                    // 換坦：沒吃第一段的那位坦克挑釁。他是玩家本人時由玩家自己處理。
                    if (Tanks == BlueShockwaveTanks.Swap && IsSimulated(_secondTank) && IsAlive(_secondTank))
                        Arena.EntityManager.UsePartyEnmityAction(Arena.Party[_secondTank], true, Boss);
                }, "隊友坦克挑釁")
                .At(BlueShockwaveData.SecondEffectAt, () => Boss.ExecuteActionEffect(ActionId.青藍衝擊_第二段動作, Boss, null, null, 1, 0.6f), "青藍衝擊第二段動作")
                .At(SecondHitAt, () => ResolveCone("青藍衝擊第二段", second: true), "青藍衝擊第二段")
                .At(SecondHitAt + 0.85, () =>
                {
                    // 串接時普攻由整個流程統一安排。
                    if (!Embedded)
                        AttackTopEnmity();
                }, "首領普攻")
                .At(SecondHitAt + 2.0, () =>
                {
                    if (ProvokeBack && Tanks == BlueShockwaveTanks.Swap && IsSimulated(0) && IsAlive(0) && TopEnmity() != Arena.Party[0])
                        Arena.EntityManager.UsePartyEnmityAction(Arena.Party[0], true, Boss);
                }, "隊友 MT 挑釁回來")
                .At(SecondHitAt + 2.5, Complete, "青藍衝擊結束");

        private void ResolveCone(string name, bool second)
        {
            // 第一段打讀條開始時鎖定的人（他已陣亡時改打當下的仇恨第一位）；第二段打當下的仇恨第一位。
            var locked = !second && _aimed != null && _aimed.IsActive && _aimed.Entity.HP != 0;
            var target = locked ? _aimed : TopEnmity();
            if (target == null)
                return;

            var slot = Arena.Party.IndexOf(target);
            var origin = BlueShockwaveData.BossPosition;
            var heading = (float)origin.HeadingTo(target.Pos);
            // 同一個人連吃兩段：第一段的易傷還在，沒有無敵就會陣亡。
            var doubleHit = second && slot == _firstTarget && target.Entity.HasStatus(StatusId.魔法受傷加重) && !target.JudgementInvulnerable;
            if (!second)
                _firstTarget = slot;

            // 扇形裡除了被瞄準的坦克以外不能有其他人。
            var cone = new AreaMechanic(name, ActionArea.Cone(BlueShockwaveData.ConeRange, BlueShockwaveData.ConeAngle), origin)
            {
                Heading = heading,
                Exclude = target,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Fatal
            };
            cone.Visual = result =>
            {
                var helper = Helper(ConeHelper, origin, heading);
                helper.ExecuteActionEffect(ActionId.青藍衝擊_扇形, target, heading, new[] { target }.Concat(result.HitActors), 8, 0.6f);
                if (IsAlive(slot))
                    target.SetStatus(StatusId.魔法受傷加重, BlueShockwaveData.VulnerabilityDuration, 0, Boss);
            };
            cone.Failed = result => Report(MechanicError.Fixed(name, new[] { slot }, result.Participants.Select(member => member.Slot).Concat(new[] { slot }),
                "扇形裡只能有被瞄準的坦克。").WithAttribution(result.Participants.Select(member => member.Slot)), result);
            Run(cone);

            if (doubleHit)
            {
                Report(MechanicError.Rule(name, new[] { slot }, "同一個人連續承受兩段，需要換坦或開無敵。").WithAttribution(new[] { slot }));
                Kill(new[] { slot }, name);
            }
        }
    }
}
