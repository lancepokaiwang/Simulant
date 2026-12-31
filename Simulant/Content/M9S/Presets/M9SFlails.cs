using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Entity;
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

namespace Simulant.Content.M9S.Presets
{
    /// <summary>繁中服分支：場地變窄，坦克踩塔接連枷，其他人打鐵釘，同時躲來回移動的電鋸。</summary>
    [PhaseSelectionOrder(8)]
    internal sealed class M9SFlails : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.Flails;
        public override string Name => "8 坦克塔、連枷、鐵釘、小電鋸";
        public override string Description => "淒厲尖嘯後場地變窄，四把電鋸沿固定路線來回。共三波，每波兩座坦克塔加一個鐵釘的落點：MT 踩北塔、ST 踩南塔，其他人躲開。" +
            "塔落下後出現連枷：MT 與 D1 打北邊的，ST 與 D2 打南邊的，兩位補師與兩位遠程打鐵釘。鐵釘周圍的漏電範圍會越來越大。\n\n" +
            "塔沒人踩時不會出現連枷，全隊受到傷害並附加 15 秒的持續傷害。連枷讀條 16 秒，沒打倒會爆炸，全隊受到傷害並附加傷害降低。" +
            "沒有勾選「依傷害輸出扣血」時，連枷與鐵釘固定在紀錄中的時間倒下。位置從三場紀錄的組合中隨機，再隨機轉 180 度（旋轉是推論）。" +
            "碰到電鋸會切傷，站進漏電範圍會感電，兩者都是持續傷害；切傷還在又碰到電鋸會陣亡；沒有勾選「首領攻擊傷害」時，在漏電裡累積待 9 秒也會陣亡（自訂）。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Pattern), "鐵釘與塔的位置（每側由北到南 1～4）", FlailData.DistinctNames)
        };

        [SimOption] public int Pattern { get; set; }

        protected override bool NeedsFlails => true;

        // 漏電的場地物件（逐漸變大的圓），編號取自〔BossMod〕。
        private const uint LeakObject = 0x1EBF1F;
        // 站在裡面時是沒有期限的感電，離開後換成 15 秒的〔FF Logs〕。
        private const ushort InsideLeakStatus = 3073, AfterLeakStatus = 3074;
        private const float AfterLeakSeconds = 15;
        private const double LeakInterval = 0.2;
        // 紀錄中感電每 3 秒約 4.5 萬傷害；沒有計算血量，累積待到這個秒數就陣亡〔自訂〕。
        private const double DeadlyLeakSeconds = 9;

        private int _pattern;
        private FlailData.Wave[] _waves;
        private EventObject _leak;
        private readonly double[] _leakSeconds = new double[8];
        private readonly bool[] _inLeak = new bool[8];

        protected override void PrepareExercise()
        {
            var rolled = Random.Next(FlailData.Patterns);
            _pattern = Pattern > 0 ? FlailData.Distinct[Pattern - 1] : rolled;
            _waves = FlailData.Build(_pattern);
            FlailData.Solve(_pattern);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddScreech(timeline, T(M9SSchedule.Screech3), T(M9SSchedule.Screech3Hit), narrow: true);
            AddSaws(timeline);
            AddRoutes(timeline);
            for (var i = 0; i < FlailData.Waves; i++)
                AddWave(timeline, i);
            foreach (var at in M9SSchedule.KillerVoices)
                timeline.At(T(at), () => BossCast(Plain(45956)), "殺手之聲讀條");

            AddScreech(timeline, T(M9SSchedule.Screech4), T(M9SSchedule.Screech4Hit), narrow: false);
        }

        // ── 隊友走位 ──
        private void AddRoutes(SimTimeline timeline)
        {
            var routes = FlailData.Solve(_pattern);
            for (var i = 0; i < routes.Length; i++)
            {
                var slot = i;
                for (var j = 0; j < routes[slot].Length; j++)
                {
                    var stop = routes[slot][j];
                    // 一直停到下一站，否則坦克與近戰會自己追目標而走進電鋸。
                    var hold = j + 1 < routes[slot].Length ? routes[slot][j + 1].Depart + 0.5 : FlailData.RouteEnd;
                    timeline.At(T(stop.Depart), () => Move(slot, Spot(stop.Position, 0.15f), T(stop.Depart) + 1, T(Math.Max(hold, stop.Depart + 1.1)), urgent: true),
                        "躲電鋸的走位");
                }
            }
        }

        // ── 電鋸 ──
        private void AddSaws(SimTimeline timeline)
        {
            // 大電鋸是場地效果：0x0D 沿 y=90 從西邊出發，0x0E 沿 y=110 從東邊出發。動畫清單取自國際服客戶端的 gmc08。
            timeline.At(T(M9SSchedule.Screech3Hit) + 0.5, () =>
            {
                Scene.PlayMapEffect(0x0D, 0x2, 0x20);
                Scene.PlayMapEffect(0x0E, 0x800, 0x40);
                for (var i = 0; i < SmallSaws.Length; i++)
                {
                    var (position, heading) = FlailData.Saws[i].At(FlailData.SawFirst);
                    Teleport(SmallSaws[i], position, heading);
                    // 小電鋸的外觀狀態，三場都從 287.0 秒到 357.5 秒〔FF Logs〕。
                    SmallSaws[i].SetStatus(2056, 9999, 1091, SmallSaws[i]);
                }
            }, "電鋸出現");

            var large = FlailData.Saws[2].Path;
            for (var i = 0; i + 1 < large.Length; i++)
            {
                if (large[i].Position == large[i + 1].Position)
                    continue;
                var toWest = large[i + 1].Position.X < large[i].Position.X;
                timeline.At(T(large[i].At), () =>
                {
                    MoveLargeSaw(0x0E, toWest);
                    MoveLargeSaw(0x0D, !toWest);
                }, "大電鋸移動");
                if (i + 2 < large.Length)
                    timeline.At(T(large[i + 1].At) + 0.3, () =>
                    {
                        TurnLargeSaw(0x0E, toWest);
                        TurnLargeSaw(0x0D, !toWest);
                    }, "大電鋸掉頭");
            }

            var small = FlailData.Saws[0].Path;
            for (var i = 0; i + 1 < small.Length; i++)
            {
                var index = i;
                timeline.At(T(small[index].At), () =>
                {
                    for (var side = 0; side < SmallSaws.Length; side++)
                    {
                        var path = FlailData.Saws[side].Path;
                        var speed = Vector2.Distance(path[index].Position, path[index + 1].Position) / (path[index + 1].At - path[index].At);
                        SmallSaws[side].MoveNetworkTo(path[index + 1].Position, (byte)Math.Round(speed * 10));
                    }
                }, "小電鋸移動");
            }

            for (var i = 0; i < FlailData.SawHits; i++)
            {
                var at = FlailData.SawFirst + i * FlailData.SawInterval;
                timeline.At(T(at), () => Scene.Run(FlailData.Saws.Select(saw =>
                {
                    var (position, heading) = saw.At(at);
                    var action = Define(saw.Action, ActionArea.Rectangle(saw.Length, FlailData.SawWidth));
                    return Dodge("移動的電鋸", action, position, (float)heading, Helper(position, heading), HitPenalty.Bleed);
                }).ToArray()), "移動的電鋸判定");
            }

            timeline.At(T(M9SSchedule.Screech4Hit), () =>
            {
                Scene.PlayMapEffect(0x0D, 0x10, 0x4);
                Scene.PlayMapEffect(0x0E, 0x8, 0x4);
                foreach (var saw in SmallSaws)
                    saw.RemoveStatus(2056);
                foreach (var saw in SmallSaws)
                    FadeAway(saw, () => Teleport(saw, Scene.Parked));
            }, "收走電鋸");

            void MoveLargeSaw(uint place, bool toWest) => Scene.PlayMapEffect(place, (ushort)(toWest ? 0x100 : 0x80), (ushort)(toWest ? 0x20 : 0x40));
            void TurnLargeSaw(uint place, bool atWest) => Scene.PlayMapEffect(place, (ushort)(atWest ? 0x200 : 0x400), (ushort)(atWest ? 0x20 : 0x40));
        }

        // ── 塔、連枷、鐵釘 ──
        private void AddWave(SimTimeline timeline, int index)
        {
            var wave = _waves[index];
            var cast = T(M9SSchedule.TowerCast[index]);
            var hit = T(M9SSchedule.TowerHit[index]);
            var tower = Define(45963, ActionArea.Circle(FlailData.TowerRadius));
            var casters = new SimActor[2];
            var nailPlace = 0x12 + FlailData.PlaceOf(wave.Doornail);
            uint FlailPlace(int side) => 0x01 + FlailData.PlaceOf(wave.Tower(side));

            timeline.At(cast, () =>
            {
                for (var side = 0; side < 2; side++)
                {
                    casters[side] = Helper(wave.Tower(side));
                    casters[side].BeginCast(tower);
                }
            }, "坦克塔讀條");
            // 讀條時只有紅色光柱；連枷從天花板掉下來要 1 秒，剛好在判定時落地〔實戰影片〕。
            timeline.At(hit - FlailData.FlailDrop, () =>
            {
                for (var side = 0; side < 2; side++)
                    Scene.PlayMapEffect(FlailPlace(side), 0x2, 0x1);
            }, "連枷落下");
            AddDodge(timeline, "鐵釘落下", Define(46857, ActionArea.Circle(3)), hit, hit - cast, () => wave.Doornail);

            var stepped = new bool[2];
            timeline.At(hit, () =>
            {
                stepped[0] = stepped[1] = true;
                Scene.Run(new[] { 0, 1 }.Select(side => new AreaCheck("坦克塔", tower, wave.Tower(side))
                {
                    MinPlayers = 1,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => casters[side].Execute(tower, result: result),
                    Succeeded = result =>
                    {
                        // 規則 3 的例外：這座塔非坦克在滿血時踩得住〔攻略：Thaliak〕，只提示；有沒有事由「首領攻擊傷害」計算。
                        var wrong = Slots(result).Where(slot => slot > 1).ToArray();
                        if (wrong.Length > 0)
                            Report(MechanicError.Fixed("坦克塔", Array.Empty<int>(), wrong, "應該由坦克踩").WithAttribution(wrong), result);
                    },
                    Failed = result =>
                    {
                        stepped[side] = false;
                        Report(MechanicError.Fixed("坦克塔", new[] { side }, Array.Empty<int>(), $"{(side == 0 ? "北" : "南")}塔沒有人踩").WithAttribution(new[] { side }), result);
                    }
                }).ToArray());
            }, "坦克塔判定");
            timeline.At(hit + 0.1, () =>
            {
                for (var side = 0; side < 2; side++)
                {
                    if (!stepped[side])
                    {
                        // 有人踩才會出現連枷；沒人踩是全體傷害加持續傷害〔攻略：Consolegameswiki、Eorzean Tavern〕。
                        Scene.PlayMapEffect(FlailPlace(side), 0x8, 0x4);
                        TowerExplosion(45964);
                        continue;
                    }
                    Place(FlailActors[side], Scene.FlailHp, wave.Tower(side));
                }
                Scene.PlayMapEffect(nailPlace, 0x2, 0x1);
                Place(Doornail, Scene.DoornailHp, wave.Doornail);
            }, "連枷與鐵釘出現");
            timeline.At(hit + FlailData.FlailTargetable + 0.5, () =>
            {
                for (var i = 0; i < 2; i++)
                {
                    var side = i;
                    var curve = M9SCombat.Flail(index, side);
                    if (!stepped[side])
                    {
                        if (DamageActive)
                            FightSkip(curve);
                        continue;
                    }
                    FlailActors[side].SetTargetable(true);
                    FlailActors[side].BeginCast(Plain(45965));
                    // 鏈條上的光球往下燒，燒到球就爆炸〔遊戲資料：spike_omen_a〕〔實戰影片〕。
                    Scene.PlayMapEffect(FlailPlace(side), 0x40, 0x20);
                    if (DamageActive)
                        FightAdd(side == 0 ? "北邊的連枷" : "南邊的連枷", FlailActors[side], curve, Scene.FlailHp, () => Down(FlailActors[side], FlailPlace(side)));
                }
            }, "連枷可以選中，開始讀條");

            timeline.At(hit + FlailData.DoornailTargetable, () =>
            {
                Doornail.SetTargetable(true);
                if (DamageActive)
                    FightAdd("鐵釘", Doornail, M9SCombatData.Doornails[index], Scene.DoornailHp, NailDowned);
                Scene.SetCombatTarget(Doornail);
                AssignTargets();
                Scene.PlayMapEffect(nailPlace, 0x20, 0x10);
                SpawnLeak(wave.Doornail);
                Poll(LeakInterval, () => Leak(index), "漏電範圍");
            }, "鐵釘可以選中，開始漏電");
            timeline.At(hit + FlailData.LeakStart, () =>
            {
                if (_leak != null)
                    Scene.PlayEObjAnimation(_leak, 0x10, 0x20); // 〔BossMod〕EObjAnim 0x00100020，高位是第一個參數。
            }, "漏電範圍開始變大");

            if (!DamageActive)
            {
                timeline.At(T(FlailData.DoornailDown[index]), NailDowned, "鐵釘被打倒");
                timeline.At(T(FlailData.NorthDown[index]), () => FlailDowned(0), "北邊的連枷被打倒");
                timeline.At(T(FlailData.SouthDown[index]), () => FlailDowned(1), "南邊的連枷被打倒");
                return;
            }
            timeline.At(hit + FlailData.FlailTargetable + 0.5 + M9SCombat.FlailCast, () =>
            {
                for (var side = 0; side < 2; side++)
                {
                    if (!stepped[side] || !Survived(FlailActors[side]))
                        continue;
                    // 讀完還沒倒：全體傷害加傷害降低〔攻略：Consolegameswiki、Eorzean Tavern〕。
                    Report(MechanicError.Rule("連枷", Array.Empty<int>(), $"{(side == 0 ? "北" : "南")}邊的連枷沒有在讀條結束前打倒"));
                    Blame(AliveSlots);
                    FlailActors[side].Execute(Plain(45965), hits: AliveParty);
                    foreach (var slot in AliveSlots.ToArray())
                        Scene.Party[slot].SetStatus(DamageDownStatus, DamageDownSeconds, 0, Boss);
                    AbandonFight(FlailActors[side]);
                    Down(FlailActors[side], FlailPlace(side), burst: true);
                }
            }, "連枷讀條結束");
            // 鐵釘一直沒倒時，漏電最多留到下一波塔落下〔簡化〕：同一個實體要給下一波用。
            timeline.At(index + 1 < FlailData.Waves ? T(M9SSchedule.TowerHit[index + 1]) - 0.1 : T(M9SSchedule.Screech4Hit), () =>
            {
                if (!Survived(Doornail))
                    return;
                Report(MechanicError.Rule("鐵釘", Array.Empty<int>(), "鐵釘沒有打倒"));
                AbandonFight(Doornail);
                NailDowned();
            }, "收走沒打倒的鐵釘");

            void FlailDowned(int side)
            {
                if (stepped[side])
                    Down(FlailActors[side], FlailPlace(side));
            }

            void NailDowned()
            {
                Down(Doornail, nailPlace);
                RemoveLeak();
            }
        }

        private static void Place(SimActor actor, uint hp, Vector2 position)
        {
            // 同一個實體用在三波，上一波被打倒過就先恢復血量。
            actor.Revive(hp);
            Teleport(actor, position);
        }

        private void Down(SimActor actor, uint place, bool burst = false)
        {
            actor.StopCasting();
            actor.SetTargetable(false);
            actor.TakeDamage(uint.MaxValue);
            // 連枷讀完會炸開（spike_burst_a），被打倒是碎掉（spike_off_a）〔遊戲資料〕。
            Scene.PlayMapEffect(place, burst ? (ushort)0x10 : (ushort)0x8, 0x4);
            Scene.SetCombatTarget(new[] { Doornail, FlailActors[0], FlailActors[1] }
                .FirstOrDefault(other => other != actor && other.Entity.IsTargetable && other.Entity.Hp != 0) ?? Boss);
            AssignTargets();
        }

        /// <summary>每個人打自己負責的目標，倒了就改打共同目標〔攻略：MMW〕的分工。</summary>
        private void AssignTargets()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (slot == Self && !IsDemo)
                    continue;
                var own = FlailData.OnDoornail(slot) ? Doornail : FlailActors[slot % 2];
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], own.IsActive && own.Entity.IsTargetable && own.Entity.Hp != 0 ? own : null);
            }
        }

        private bool Leak(int wave)
        {
            var time = Now + M9SSchedule.StartOf(Section);
            var logged = time < FlailData.DoornailDown[wave];
            var active = DamageActive ? IsFighting(Doornail) : logged;
            var radius = FlailData.LeakRadius(wave, time);
            foreach (var slot in AliveSlots.ToArray())
            {
                // 隊友的走位是照紀錄的倒下時間算的，鐵釘比那時晚倒的部分不罰隊友〔簡化〕。
                var inside = active && (logged || slot == Self && !IsDemo) && Vector2.Distance(Scene.Party[slot].JudgementPosition, _waves[wave].Doornail) < radius;
                if (inside && !_inLeak[slot])
                {
                    Scene.Party[slot].RemoveStatus(AfterLeakStatus, Boss);
                    Scene.Party[slot].SetStatus(InsideLeakStatus, 0, 0, Boss);
                    Report(MechanicError.Rule("鐵釘漏電", new[] { slot }, "站在漏電範圍裡").WithAttribution(new[] { slot }));
                }
                else if (!inside && _inLeak[slot])
                {
                    Scene.Party[slot].RemoveStatus(InsideLeakStatus, Boss);
                    Scene.Party[slot].SetStatus(AfterLeakStatus, AfterLeakSeconds, 0, Boss);
                }
                _inLeak[slot] = inside;
                if (inside && !IncomingActive && (_leakSeconds[slot] += LeakInterval) >= DeadlyLeakSeconds)
                    Kill(new[] { slot }, "鐵釘漏電");
            }
            return active;
        }

        private void SpawnLeak(Vector2 position)
        {
            RemoveLeak();
            try
            {
                _leak = SpawnGroundObject(LeakObject, position);
                // 要先播出現（spark_on_a），之後變大（spark_max_a）才看得到；少了它整個圓圈都不會畫出來〔遊戲資料〕。
                Scene.PlayEObjAnimation(_leak, 0x1, 0x2);
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                _host.LogWarning($"漏電範圍的場地物件生成失敗（{error.Message}），判定仍然有效。");
            }
        }

        private void RemoveLeak()
        {
            var leak = _leak;
            _leak = null;
            if (leak == null)
                return;
            try
            {
                Scene.PlayEObjAnimation(leak, 0x4, 0x8);
                Scheduler.ScheduleAfter(1, () => Scene.RemoveEObj(leak), "刪除漏電範圍");
            }
            catch (InvalidOperationException error)
            {
                _host.LogVerbose($"漏電範圍刪除失敗（{error.Message}）。");
            }
        }
    }
}
