using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的「群體恐慌」：十座塔（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與踩塔安排在 Data/MassPanicData.cs。
    [PhaseSelectionOrder(13)]
    internal sealed class MassPanic : NecronPreset
    {
        public override string Name => "13 群體恐慌（只有踩塔）";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "塔的位置、人數、場地效果與時限取自實戰的 ACT 記錄檔；踩法是記錄檔那一場的踩法（同攻略的解法三）。\n\n" +
            "場上出現十座塔：中間兩座要四個人、兩側由北到南是三人、兩人、兩人、三人。塔裡同時站滿需要的人數就會踩掉，" +
            "被打到的人附加 4 秒的魔法受傷加重，這期間再踩塔會陣亡。開始讀條後約 28 秒還沒踩完就全滅。\n\n" +
            "踩法：\n" +
            "第一輪：MT、ST、D1、D2 踩中間北邊，H1、H2、D3、D4 踩中間南邊。\n" +
            "第二輪：MT＋H1 西下、D3＋D4 西上、D1＋D2 東上、ST＋H2 東下。\n" +
            "第三輪：H1、D3、D4 西南；D1、D2、H2 東北。\n" +
            "第四輪：H1、D3、D4 東南；D1、D2、H2 西北。\n" +
            "坦克只踩前兩輪。這個預設只有塔，沒有同時進行的死亡警告與青藍衝擊；要練完整的請選下一個預設。\n\n" +
            "塔是用場地效果顯示的，外觀沒有實測過。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

        /// <summary>串接時死亡警告哪一側有四條直線、反向觸手在第幾排；沒有死亡警告時為 null。</summary>
        internal bool? EastFourLines;
        internal int OddRow;
        private const int BurstHelper = 0;
        private const double PollInterval = 0.1;
        private readonly bool[] _done = new bool[MassPanicData.Towers.Length];
        private readonly int[] _shown = new int[MassPanicData.Towers.Length];
        private readonly int[] _leg = new int[8];
        private readonly Vector2?[] _target = new Vector2?[8];
        private PanicLeg[][] _legs = Array.Empty<PanicLeg[]>();
        private bool _towersVisible;
        private bool _expired;

        protected override double OpeningLeadIn => 3;

        public MassPanic() : base(2)
        {
        }

        protected override void PrepareExercise()
        {
            Array.Clear(_done, 0, _done.Length);
            Array.Clear(_shown, 0, _shown.Length);
            Array.Clear(_leg, 0, _leg.Length);
            Array.Clear(_target, 0, _target.Length);
            _towersVisible = false;
            _expired = false;
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 100), 3);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _legs = Enumerable.Range(0, 8).Select(slot => MassPanicData.Legs(slot, EastFourLines, OddRow)).ToArray();
                    CastBoss(ActionId.群體恐慌, MassPanicData.CastShown);
                }, "群體恐慌讀條")
                .At(MassPanicData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.群體恐慌, Boss, null, null, 1, 0.6f), "群體恐慌讀條結算")
                .At(MassPanicData.TowersAppearAt, () =>
                {
                    _towersVisible = true;
                    foreach (var tower in MassPanicData.Towers)
                        MapEffect(tower.MapSlot, MassPanicData.AppearValue);
                }, "十座塔出現")
                .At(MassPanicData.Deadline, Expire, "時限到，沒踩掉的塔消失")
                .At(MassPanicData.BurstAt, Burst, "沒踩掉的塔爆炸")
                .At(MassPanicData.BurstAt + 1.5, Complete, "群體恐慌結束");

            // 隊友的走位：定時檢查每個人現在該站哪裡，目的地改變時才下指令。
            for (var time = 0.4; time < MassPanicData.Deadline; time += 0.25)
                timeline.At(time, Direct, "踩塔走位");
            // 塔的判定：定時計算每座塔裡的人數。
            for (var time = MassPanicData.TowersActiveAt; time < MassPanicData.Deadline; time += PollInterval)
                timeline.At(time, UpdateTowers, "塔的人數檢查");
            return timeline;
        }

        private bool Debuffed(int slot) => Arena.Party[slot].Entity.HasStatus(StatusId.魔法受傷加重);

        private void Direct()
        {
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsSimulated(slot) || !IsAlive(slot))
                    continue;

                var legs = _legs[slot];
                while (_leg[slot] < legs.Length && _done[legs[_leg[slot]].Tower])
                    _leg[slot]++;

                Vector2 destination;
                if (_leg[slot] >= legs.Length)
                {
                    // 坦克踩完兩輪後到等待的位置；其他人踩完最後一座就留在原地。
                    if (slot > 1)
                        continue;
                    destination = MassPanicData.TankRest(slot, EastFourLines, OddRow);
                }
                else
                {
                    var leg = legs[_leg[slot]];
                    if (leg.Hold.HasValue && Now < leg.DepartAt)
                        destination = leg.Hold.Value;
                    else if (Now >= leg.EnterAt && !Debuffed(slot))
                        destination = MassPanicData.TowerSpot(leg.Tower, slot);
                    else
                        destination = leg.Wait;
                }

                if (_target[slot] == destination)
                    continue;
                _target[slot] = destination;
                // 停留的結束時間不能早於到位時間，所以一律設在塔爆炸之後。
                Move(slot, Spot(destination, MassPanicData.SpotRadius), Now + 2, MassPanicData.BurstAt + 2, urgent: true);
            }
        }

        private void UpdateTowers()
        {
            if (_expired)
                return;

            for (var i = 0; i < MassPanicData.Towers.Length; i++)
            {
                if (_done[i])
                    continue;

                var tower = MassPanicData.Towers[i];
                var index = i;
                var inside = Enumerable.Range(0, Arena.Party.Count)
                    .Where(slot => IsAlive(slot) && MassPanicData.InTower(index, Arena.Party[slot].JudgementPosition)).ToArray();
                if (inside.Length >= tower.Required)
                {
                    Soak(index, inside);
                    continue;
                }

                if (_shown[i] == inside.Length)
                    continue;
                _shown[i] = inside.Length;
                MapEffect(tower.MapSlot, MassPanicData.CountValue(inside.Length));
            }
        }

        private void Soak(int index, int[] inside)
        {
            var tower = MassPanicData.Towers[index];
            _done[index] = true;
            MapEffect(tower.MapSlot, MassPanicData.CountValue(tower.Required));
            Scheduler.ScheduleAfter(MassPanicData.RemoveDelay, () => MapEffect(tower.MapSlot, MassPanicData.RemoveValue), "踩掉的塔消失");

            var helper = Helper(BurstHelper, tower.Position);
            // 記錄檔中恐慌之痕是以塔的位置為落點的技能。
            helper.ExecuteActionEffectAt(ActionId.恐慌之痕, new Vector3(tower.Position, 0), 0, 0.6f, inside.Select(slot => Arena.Party[slot]), 8);
            IncomingHits(ActionId.恐慌之痕, inside.Select(slot => Arena.Party[slot]));
            _host.LogSim($"群體恐慌：{Now:0.00} 秒踩掉 {tower.Required} 人塔 <{tower.Position.X:0}, {tower.Position.Y:0}>（{string.Join("、", inside.Select(slot => Roles[slot]))}）。");

            // 身上還有上一座塔的魔法受傷加重就再踩，會陣亡。
            var doomed = inside.Where(Debuffed).ToArray();
            foreach (var slot in inside.Except(doomed))
                Arena.Party[slot].SetStatus(StatusId.魔法受傷加重, MassPanicData.DebuffDuration, 0, Boss);
            if (doomed.Length == 0)
                return;
            Report(MechanicError.Rule("群體恐慌的塔", doomed, "身上還有魔法受傷加重時又踩了塔（兩次踩塔至少要隔 4 秒）。").WithAttribution(doomed));
            Kill(doomed, "群體恐慌的塔");
        }

        private void Expire()
        {
            _expired = true;
            for (var i = 0; i < MassPanicData.Towers.Length; i++)
                if (!_done[i])
                    MapEffect(MassPanicData.Towers[i].MapSlot, MassPanicData.RemoveValue);
            _towersVisible = false;
        }

        private void Burst()
        {
            var left = Enumerable.Range(0, MassPanicData.Towers.Length).Where(i => !_done[i]).ToArray();
            if (left.Length == 0)
            {
                _host.LogSim("群體恐慌：十座塔都在時限內踩掉了。");
                return;
            }

            var helper = Helper(BurstHelper, MassPanicData.Towers[left[0]].Position);
            Strike(helper, ActionId.散佈_塔, helper, null, AliveParty, 8, 0.6f);
            var everyone = Enumerable.Range(0, Arena.Party.Count).Where(IsAlive).ToArray();
            Report(MechanicError.Rule("群體恐慌的塔", everyone, $"時限內還有 {left.Length} 座塔沒踩掉，全滅。"));
            Kill(everyone, "群體恐慌的塔");
        }

        // 中途停止時把還在場上的塔收掉。
        protected override void OnStop()
        {
            base.OnStop();
            if (!_towersVisible)
                return;
            _towersVisible = false;
            for (var i = 0; i < MassPanicData.Towers.Length; i++)
                if (!_done[i])
                    MapEffect(MassPanicData.Towers[i].MapSlot, MassPanicData.RemoveValue);
        }
    }
}
