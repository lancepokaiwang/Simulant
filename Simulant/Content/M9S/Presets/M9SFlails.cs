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
            "塔落下後出現連枷，鐵釘周圍的漏電範圍會越來越大，要先打倒。\n\n" +
            "連枷與鐵釘固定在紀錄中的時間倒下，還沒有依輸出計算。位置從三場紀錄的組合中隨機，再隨機轉 180 度（旋轉是推論）。" +
            "碰到電鋸會切傷，站進漏電範圍會感電，兩者都是持續傷害；切傷還在又碰到電鋸、或在漏電裡累積待 9 秒會陣亡（自訂）。塔沒人踩就全滅是推論。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };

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
            _pattern = Random.Next(FlailData.Patterns);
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
                timeline.At(T(at), () => Boss.Cast(new ActionDef(45956)), "殺手之聲讀條");

            AddScreech(timeline, T(M9SSchedule.Screech4), T(M9SSchedule.Screech4Hit), narrow: false);
            timeline.At(T(M9SSchedule.BossToCenter3), () =>
            {
                Boss.ExecuteAt(new ActionDef(45874), new Vector3(Center, 0), (float)Math.PI, hits: Array.Empty<SimActor>());
                PlaceBoss(Center, Math.PI);
                Boss.FollowTopEnmity = EnmityFollowMode.FacingOnly;
            }, "首領回中央");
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
                    Teleport(saw, Scene.Parked);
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
                    Scene.PlayMapEffect(FlailPlace(side), 0x40, 0x20);
                }
            }, "坦克塔讀條");
            AddDodge(timeline, "鐵釘落下", Define(46857, ActionArea.Circle(3)), hit, hit - cast, () => wave.Doornail);

            var empty = false;
            timeline.At(hit, () =>
            {
                empty = false;
                Scene.Run(new[] { 0, 1 }.Select(side => new AreaCheck("坦克塔", tower, wave.Tower(side))
                {
                    MinPlayers = 1,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result => casters[side].Execute(tower, result: result),
                    Succeeded = result =>
                    {
                        // 規則 3：非坦克踩坦克塔直接死亡。
                        var wrong = Slots(result).Where(slot => slot > 1).ToArray();
                        if (wrong.Length > 0)
                            Punish(MechanicError.Fixed("坦克塔", Array.Empty<int>(), wrong, "只有坦克能踩").WithAttribution(wrong), wrong, HitPenalty.Death, result);
                    },
                    Failed = result =>
                    {
                        empty = true;
                        Report(MechanicError.Fixed("坦克塔", new[] { side }, Array.Empty<int>(), $"{(side == 0 ? "北" : "南")}塔沒有人踩").WithAttribution(new[] { side }), result);
                    }
                }).ToArray());
            }, "坦克塔判定");
            timeline.At(hit + 0.1, () =>
            {
                for (var side = 0; side < 2; side++)
                {
                    Scene.PlayMapEffect(FlailPlace(side), 0x2, 0x1);
                    Place(FlailActors[side], Scene.FlailHp, wave.Tower(side));
                }
                Scene.PlayMapEffect(nailPlace, 0x2, 0x1);
                Place(Doornail, Scene.DoornailHp, wave.Doornail);
                if (!empty)
                    return;
                Raidwide(45964);
                Kill(AliveSlots.ToArray(), "坦克塔沒有人踩");
            }, "連枷與鐵釘出現");
            timeline.At(hit + FlailData.FlailTargetable + 0.5, () =>
            {
                foreach (var flail in FlailActors)
                {
                    flail.SetTargetable(true);
                    flail.BeginCast(new ActionDef(45965));
                }
            }, "連枷可以選中，開始讀條");

            timeline.At(hit + FlailData.DoornailTargetable, () =>
            {
                Doornail.SetTargetable(true);
                Scene.SetCombatTarget(Doornail);
                Scene.PlayMapEffect(nailPlace, 0x20, 0x10);
                SpawnLeak(wave.Doornail);
                Poll(LeakInterval, () => Leak(index), "漏電範圍");
            }, "鐵釘可以選中，開始漏電");
            timeline.At(hit + FlailData.LeakStart, () =>
            {
                if (_leak != null)
                    Scene.PlayEObjAnimation(_leak, 0x10, 0x20); // 〔BossMod〕EObjAnim 0x00100020，高位是第一個參數。
            }, "漏電範圍開始變大");

            timeline.At(T(FlailData.DoornailDown[index]), () =>
            {
                Down(Doornail, nailPlace);
                RemoveLeak();
            }, "鐵釘被打倒");
            timeline.At(T(FlailData.NorthDown[index]), () => Down(FlailActors[0], FlailPlace(0)), "北邊的連枷被打倒");
            timeline.At(T(FlailData.SouthDown[index]), () => Down(FlailActors[1], FlailPlace(1)), "南邊的連枷被打倒");
        }

        private static void Place(SimActor actor, uint hp, Vector2 position)
        {
            // 同一個實體用在三波，上一波被打倒過就先恢復血量。
            actor.Revive(hp);
            Teleport(actor, position);
        }

        private void Down(SimActor actor, uint place)
        {
            actor.SetTargetable(false);
            actor.TakeDamage(uint.MaxValue);
            Scene.PlayMapEffect(place, 0x8, 0x4);
            Scene.SetCombatTarget(new[] { Doornail, FlailActors[0], FlailActors[1] }
                .FirstOrDefault(other => other != actor && other.Entity.IsTargetable && other.Entity.Hp != 0) ?? Boss);
        }

        private bool Leak(int wave)
        {
            var time = Now + M9SSchedule.StartOf(Section);
            var active = time < FlailData.DoornailDown[wave];
            var radius = FlailData.LeakRadius(wave, time);
            foreach (var slot in AliveSlots.ToArray())
            {
                var inside = active && Vector2.Distance(Scene.Party[slot].JudgementPosition, _waves[wave].Doornail) < radius;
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
                if (inside && (_leakSeconds[slot] += LeakInterval) >= DeadlyLeakSeconds)
                    Kill(new[] { slot }, "鐵釘漏電");
            }
            return active;
        }

        private void SpawnLeak(Vector2 position)
        {
            RemoveLeak();
            try
            {
                _leak = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    Index = 0,
                    BaseId = LeakObject,
                    EventId = Scene.EntityManager.DirectorId,
                    Pos = new Vector3(position, 0)
                });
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
                Scene.RemoveEObj(leak);
            }
            catch (InvalidOperationException error)
            {
                _host.LogVerbose($"漏電範圍刪除失敗（{error.Message}）。");
            }
        }
    }
}
