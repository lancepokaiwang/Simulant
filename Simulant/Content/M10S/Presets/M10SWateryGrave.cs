using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：水牢與六輪極限浪波。</summary>
    [PhaseSelectionOrder(6)]
    internal sealed class M10SWateryGrave : M10SPreset
    {
        internal override M10SSection Section => M10SSection.WateryGrave;
        public override string Name => "6 水牢";
        public override string Description => "兩位補師踩中央的塔，被關進水牢；其他六人輪流拉線。\n\n" +
            "塔裡少於兩人會滅團，超過兩人隨機抓兩人。\n" +
            "每輪火紅與深藍各點一人連線，朝那個人衝過去。火線要穿過中央的水牢（混合爆破），水線走西側、不能碰到水牢。連線要拉到 30 公尺以上。\n" +
            "沒有線的人第一輪站兩隻首領中間，之後站水牢東邊。六輪火線要全部打中，否則水牢沒破，全滅。\n\n" +
            "被關的人不能移動：示範替身會站著不動，自己操作時不會鎖住角色。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(StartSide), "兩隻先跳到哪一邊", "南邊", "北邊"),
            Branch(nameof(MyLine), "極限浪波點名（關在水牢裡的人不會被點）", "火紅點我（隔一輪一次）", "深藍點我（隔一輪一次）", "不點我")
        };

        [SimOption] public int StartSide { get; set; }
        [SimOption] public int MyLine { get; set; }

        private bool _south;
        private int[] _caged = Array.Empty<int>();
        private int _redTarget = -1, _blueTarget = -1, _blasts;
        private Vector2 _redFrom, _blueFrom;
        private bool _broken, _burst;
        // 水牢的水球（場地檔案 jai，索引 0x17）：出現、被火線打中、打破、浪崩、淡出〔遊戲資料〕；播放時機依動畫名稱與長度〔推論〕。
        private const byte Bubble = 0x17;
        private const uint BubbleShow = 0x00020001, BubbleHit = 0x00080001, BubbleBurst = 0x00100004, BubbleOver = 0x00200004, BubbleFade = 0x00400004;

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            _south = Fix(StartSide, Random.Next(2) == 0);
            _caged = Array.Empty<int>();
            _redTarget = _blueTarget = -1;
            _blasts = 0;
            _broken = _burst = false;
        }

        private Vector2 F(Vector2 position) => GraveData.Flip(position, _south);

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            timeline.At(T(325.2), () => GatherBosses(T(325.2), T(330)), "合拉兩隻");
            timeline.At(T(M10SSchedule.BrotherlyLove[2]), BrotherlyLove, "兄弟同心");
            AddTower(timeline);
            timeline.At(T(337.62), () => Gesture(Blue, 46461), "深藍落地");
            timeline.At(T(339.69), () =>
            {
                if (Finished)
                    return;
                // 四場都在 339.7～340.1 秒不能選中並各跳一次，從中央跳到場邊兩角站著，不會消失〔FF Logs〕〔實戰影片〕。
                _redFrom = F(GraveData.RedStart);
                _blueFrom = F(GraveData.BlueStart);
                Scene.SetCombatTarget(null);
                JumpAside(Red, 46456, _redFrom);
                JumpAside(Blue, 46457, _blueFrom);
                // 首領不能選中的同一刻，水牢才能選中〔FF Logs：四場〕。
                Scene.Grave.SetEnemyListVisibility(true);
                Scene.Grave.SetTargetable(true);
                if (DamageActive)
                    FightAdd("水牢", Scene.Grave, M10SCombat.Grave, M10SCombat.Grave.MaxHp, () =>
                    {
                        _broken = true;
                        // 血量要歸零，重播才知道紀錄裡是被打破的。
                        Scene.Grave.SetHp(0);
                        FadeGrave();
                    });
            }, "兩隻跳到場邊，水牢可以打");
            for (var round = 0; round < 6; round++)
                AddLines(timeline, round);

            timeline.At(T(392.9), () =>
            {
                if (Finished)
                    return;
                SettleDamage();
                // 六輪火線共 90%、隊伍補 10%〔攻略〕；沒有依輸出扣血時，六輪都打中才算破〔推論〕。
                if (DamageActive ? _broken : _blasts >= 6)
                {
                    FadeGrave();
                    return;
                }
                if (DamageActive)
                    AbandonFight(Scene.Grave);
                PlayMapEffect(Bubble, BubbleOver);
                Raidwide(46572);
                Report(MechanicError.Rule("浪崩", Array.Empty<int>(), $"水牢沒有打破（火線穿過 {_blasts} 次" + (DamageActive ? "，其餘要靠隊伍打掉）" : "）")));
                Kill(AliveSlots.ToArray(), "浪崩");
            }, "水牢結束");
            // 最後一次混合爆破後先藏起場邊模型，回場沿用 46460、46461 落地動作。
            timeline.At(T(392.75), () =>
            {
                Red.Conceal();
                Blue.Conceal();
            }, "水牢結束前收起場邊首領");
            timeline.At(T(393), () =>
            {
                SetRound(false);
                PlayMapEffect(0x01, 0x00020001);
                Appear(Red, new Vector2(95, 100), 0);
                Appear(Blue, new Vector2(105, 100), 0);
                Gesture(Red, 46460);
                Gesture(Blue, 46461);
                ResetTeams();
                foreach (var slot in _caged.Where(IsAlive))
                    Scene.Party[slot].RemoveStatus(4829);
                GatherBosses(T(393), T(M10SSchedule.DiversDareHit[4]) + 1);
            }, "兩隻回場");
            AddDiversDare(timeline, 4, red: true, blue: true);
        }

        private void JumpAside(SimActor boss, uint action, Vector2 landing)
        {
            boss.SetTargetable(false);
            boss.SetEnemyListVisibility(false);
            Jump(boss, action, landing, landing.HeadingToCenter());
        }

        private void FadeGrave()
        {
            if (!_burst)
                PlayMapEffect(Bubble, BubbleFade);
            _burst = true;
            Scene.Grave.SetTargetable(false);
            Scene.Grave.SetEnemyListVisibility(false);
            Scene.Grave.Conceal();
        }

        private void AddTower(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.DeepAerial), hit = T(M10SSchedule.DeepAerialHit);
            var action = Define(46564, ActionArea.Circle(GraveData.TowerRadius));
            SimActor tower = null;
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                BossCast(46563, boss: Blue);
                tower = Helper(Scene.Center);
                tower.BeginCastUntargeted(action);
                // 補師進塔；其他人離開 6 公尺。
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, slot == 2 || slot == 3 ? Spot(new Vector2(slot == 2 ? 98.8f : 101.2f, 100), 0.2f)
                        : Spot(WaveData.Clock(Scene.Center, Math.PI, slot, 10), 0.8f), (cast + 2, hit - 1.5), T(341.5));
            }, "騰水踏浪讀條");
            timeline.At(hit - 5, () => PlayMapEffect(0x01, 0x00200010), "圓形場地預兆");
            timeline.At(hit, () =>
            {
                if (Finished || tower == null)
                    return;
                var inside = AliveSlots.Where(slot => Vector2.Distance(Scene.Party[slot].JudgementPosition, Scene.Center) <= GraveData.TowerRadius).ToArray();
                tower.ExecuteUntargeted(action, hits: inside.Select(slot => Scene.Party[slot]).ToArray());
                PlayMapEffect(0x01, 0x00800040);
                PlayMapEffect(Bubble, BubbleShow);
                SetRound(true);
                if (inside.Length < 2)
                {
                    // 少人滅團〔攻略〕。
                    Report(MechanicError.Fixed("騰水踏浪", new[] { 2, 3 }, inside, "塔裡少於兩人").WithAttribution(AliveSlots.Except(inside).ToArray()));
                    Kill(AliveSlots.ToArray(), "騰水踏浪");
                    return;
                }
                if (inside.Length > 2)
                    Report(MechanicError.Fixed("騰水踏浪", new[] { 2, 3 }, inside, "塔裡超過兩人，隨機抓兩人").WithAttribution(inside.Except(new[] { 2, 3 }).ToArray()));
                _caged = inside.OrderBy(_ => Random.Next()).Take(2).OrderBy(slot => slot).ToArray();
                foreach (var slot in _caged)
                {
                    Scene.Party[slot].SetStatus(2656, 2, 0, Blue);
                    // 昏迷後約 1.25 秒才關進去〔FF Logs〕。
                    var caged = slot;
                    Scheduler.ScheduleAfter(1.25, () =>
                    {
                        if (!Finished && IsAlive(caged))
                            Scene.Party[caged].SetStatus(4829, 59, 0x12C, Scene.Grave);
                    }, "水牢狀態");
                    Helper(Scene.Center).Execute(Silent(46570), Scene.Party[slot]);
                    Move(slot, Spot(new Vector2(slot == _caged[0] ? 98.6f : 101.4f, 100), 0.05f), (hit + 0.3, hit + 1.5), T(392.9));
                }
                Teleport(Scene.Grave, Scene.Center);
                Scene.Grave.EnableDraw();
            }, "騰水踏浪判定");
        }

        private void SetRound(bool round) => MarkRoundArena(round);

        private void AddLines(SimTimeline timeline, int round)
        {
            double cast = T(M10SSchedule.XtremeWave[round]), hit = T(M10SSchedule.XtremeWaveHit[round]), blast = T(M10SSchedule.ScathingSteam[round]);
            var mixed = false;
            timeline.At(cast, () =>
            {
                // 每輪各點一人；〔FF Logs〕看不出固定的順序，隨機抽上一輪沒有線的人。
                var free = AliveSlots.Except(_caged).ToArray();
                var fresh = Prefer(MyLine == 3 ? 2 : MyLine > 0 ? 1 : 0, free.Where(slot => slot != _redTarget && slot != _blueTarget).OrderBy(_ => Random.Next())).ToArray();
                // 名單第一個給火紅、第二個給深藍。
                if (MyLine == 2 && fresh.Length > 1 && fresh[0] == Self)
                    (fresh[0], fresh[1]) = (fresh[1], fresh[0]);
                var pool = fresh.Concat(free.Where(slot => slot == _redTarget || slot == _blueTarget)).ToArray();
                _redTarget = pool.Length > 0 ? pool[0] : -1;
                _blueTarget = pool.Length > 1 ? pool[1] : -1;
                if (Finished || _redTarget < 0)
                    return;
                BossCast(round == 0 ? 46533u : 46535u);
                Icon(_redTarget, 636);
                Red.DynamicTetherTo(Scene.Party[_redTarget], 57, 17, GraveData.SafeTether);
                if (_blueTarget >= 0)
                {
                    BossCast(round == 0 ? 46534u : 46536u, boss: Blue);
                    Icon(_blueTarget, 635);
                    Blue.DynamicTetherTo(Scene.Party[_blueTarget], 57, 17, GraveData.SafeTether);
                }
                foreach (var slot in free)
                {
                    var spot = slot == _redTarget ? GraveData.RedLine(round) : slot == _blueTarget ? GraveData.BlueLine(round) : GraveData.Others(round);
                    Move(slot, Spot(F(spot), slot == _redTarget || slot == _blueTarget ? 0.15f : 0.8f), (cast + 2, hit - 1), hit + 0.6);
                }
            }, $"極限浪波第 {round + 1} 輪");
            timeline.At(hit, () =>
            {
                Red.CancelTether();
                Blue.CancelTether();
                if (Finished)
                    return;
                mixed = Charge(true, _redTarget, ref _redFrom);
                if (Charge(false, _blueTarget, ref _blueFrom))
                {
                    // 水線擦到水牢，水牢得到減傷〔攻略〕；減多少沒有資料，當作這一輪的火線無效〔推論〕。
                    Report(MechanicError.Rule("極限浪波", new[] { _blueTarget }, "水線碰到水牢").WithAttribution(new[] { _blueTarget }));
                    mixed = false;
                }
                else if (!mixed && _redTarget >= 0)
                    Report(MechanicError.Rule("極限浪波", new[] { _redTarget }, "火線沒有穿過水牢").WithAttribution(new[] { _redTarget }));
                if (!mixed || _burst)
                    return;
                // 動畫的爆開比衝刺晚約 2 秒，和混合爆破同時，所以衝刺時就要決定會不會破。
                // 實體的血量是顯示用的比例，要和自己的最大值比；拿紀錄的血量比會在第一次就播打破，水球從此不見（2026-12-30 遊戲內發生過）。
                _burst = DamageActive ? Scene.Grave.Entity.Hp <= Scene.Grave.Entity.MaxHp * M10SCombat.BlastFraction : _blasts >= 5;
                PlayMapEffect(Bubble, _burst ? BubbleBurst : BubbleHit);
                // 「被打中」播完不用再接待機：重播待機水球會縮小再長回來，實戰沒有〔實戰影片〕。
            }, $"極限浪波第 {round + 1} 次衝刺");
            timeline.At(blast - 0.98, () =>
            {
                // 由水牢自己讀條放出來〔FF Logs〕。
                if (!Finished && mixed && Scene.Grave.IsActive)
                    Scene.Grave.BeginCast(Define(44487, ActionArea.Circle(60)));
            }, "混合爆破讀條");
            timeline.At(blast, () =>
            {
                if (Finished || !mixed)
                    return;
                _blasts++;
                // 被關的人受到的傷害只有約 4%〔FF Logs〕，不算被打到。
                Scene.Grave.ExecuteUntargeted(Define(44487, ActionArea.Circle(60)), hits: AliveSlots.Except(_caged).Select(slot => Scene.Party[slot]).ToArray());
                if (DamageActive)
                    DamageAdd(Scene.Grave, M10SCombat.BlastFraction);
                else
                    Scene.Grave.Entity.SetNetworkVitals((uint)(1000 - 150 * _blasts));
            }, "混合爆破");
        }

        /// <summary>首領朝拉線的人衝過去，傳回有沒有經過水牢。</summary>
        private bool Charge(bool red, int target, ref Vector2 from)
        {
            if (target < 0 || !IsAlive(target))
                return false;
            var start = from;
            var end = Scene.Party[target].JudgementPosition;
            var heading = Math.Atan2(end.X - start.X, end.Y - start.Y);
            var action = Define(red ? 46545u : 46546u, ActionArea.Rectangle(60, GraveData.LineHalfWidth * 2));
            var hit = AliveSlots.Where(slot => GraveData.OnLine(Scene.Party[slot].JudgementPosition, start, end)).ToArray();
            // 由首領本體出招〔FF Logs〕，才會有衝刺的動作。
            (red ? Red : Blue).ExecuteAt(action, new Vector3(end, 0), (float)heading, hits: hit.Select(slot => Scene.Party[slot]).ToArray());
            var name = red ? "極限浪波（火線）" : "極限浪波（水線）";
            var others = hit.Where(slot => slot != target && !_caged.Contains(slot)).ToArray();
            if (others.Length > 0)
                Punish(MechanicError.Targeted(name, new[] { target }, hit, target).WithAttribution(others), others, HitPenalty.DamageDown);
            if (Vector2.Distance(start, end) < GraveData.SafeTether)
                Punish(MechanicError.Rule(name, new[] { target }, "連線太短").WithAttribution(new[] { target }), new[] { target }, HitPenalty.DamageDown);
            var boss = red ? Red : Blue;
            boss.MoveTo(end, 45);
            from = end;
            return GraveData.HitsGrave(start, end);
        }
    }
}
