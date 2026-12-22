using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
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
    internal enum ParadiseTower
    {
        [RandomEnum(South, Northeast, Northwest)]
        Random = -1,
        South = 0,
        Northeast = 1,
        Northwest = 2
    }

    internal enum ParadiseWings
    {
        [RandomEnum(DarkFirst, LightFirst)]
        Random,
        DarkFirst,
        LightFirst
    }

    internal enum ParadiseTowerRule
    {
        FirstWing,
        LeftRight,
        SpawnOrder
    }

    internal enum ParadiseTowerGroups
    {
        H12D12D34,
        H12D34D12,
        D12H12D34,
        D12D34H12,
        D34H12D12,
        D34D12H12
    }

    // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P5 第 5、6 頁）：首塔判定前，最後要去危險側塔的那一組（預設 D1、D2）站哪裡。
    internal enum ParadiseWait
    {
        /// <summary>原作者：首塔與安全側塔中間。</summary>
        Between,
        /// <summary>〔攻略〕DPS 四人先一起站進安全側的塔，首塔判定後近戰再換到危險側。</summary>
        SafeTower
    }

    [PhaseSelectionOrder(5.2)]
    internal sealed class P52复乐园 : U7aPreset
    {
        private const ParadiseTowerRule DefaultTowerRule = ParadiseTowerRule.FirstWing;
        private const ParadiseTowerGroups DefaultTowerGroups = ParadiseTowerGroups.H12D12D34;

        public override PhaseData Phase => Scene.P5;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PreparePandora(ready);

        public override string Name => "P5-2 復樂園";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 23);
        public override WaymarkLayout Waymarks => WaymarkLayout.Center(100, 100).Circle("A14C32", true, 8);
        public override string Description => 
            "復樂園 / 光與暗的孤翼。雙 T 換仇，依次引導扇形和遠近連線。其餘人按所選方式分配三座雙人塔。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<ParadiseTowerRule>(nameof(TowerRule), "踩塔分配方式", DefaultTowerRule, new Map<ParadiseTowerRule>
            {
                [ParadiseTowerRule.FirstWing] = "按首翼（後、危險側、安全側）",
                [ParadiseTowerRule.LeftRight] = "按左右（後、左、右）",
                [ParadiseTowerRule.SpawnOrder] = "按出塔順序（後、第二塔、第三塔）"
            }, "首塔為後。左右以從首塔面向場中為準。"),
            new ComboBoxOption<ParadiseTowerGroups>(nameof(TowerGroups), "踩塔者順序", DefaultTowerGroups, new Map<ParadiseTowerGroups>
            {
                [ParadiseTowerGroups.H12D12D34] = "H12 D12 D34",
                [ParadiseTowerGroups.H12D34D12] = "H12 D34 D12",
                [ParadiseTowerGroups.D12H12D34] = "D12 H12 D34",
                [ParadiseTowerGroups.D12D34H12] = "D12 D34 H12",
                [ParadiseTowerGroups.D34H12D12] = "D34 H12 D12",
                [ParadiseTowerGroups.D34D12H12] = "D34 D12 H12"
            }, "三組依次對應所選分配方式的三座塔。"),
            // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P5）。
            new ComboBoxOption<ParadiseWait>(nameof(Wait), "首塔前 DPS 等待位置", ParadiseWait.Between, new Map<ParadiseWait>
            {
                [ParadiseWait.Between] = "首塔與安全側塔中間",
                [ParadiseWait.SafeTower] = "四人先站安全側的塔（日野／ぬけまる）"
            }, "只影響最後要去危險側塔的那一組（預設 D1、D2）在首塔判定前站哪裡；首塔判定後一樣換到危險側的塔。"),
            new ComboBoxOption<ParadiseTower>(nameof(FirstTower), "第一塔位置", ParadiseTower.Random, new Map<ParadiseTower>
            {
                [ParadiseTower.Random] = "隨機",
                [ParadiseTower.South] = "南",
                [ParadiseTower.Northeast] = "東北",
                [ParadiseTower.Northwest] = "西北"
            }),
            U7aExerciseOptions.Turn(nameof(Rotation), "塔出現順序"),
            new ComboBoxOption<ParadiseWings>(nameof(Wings), "光暗順序", ParadiseWings.Random, new Map<ParadiseWings>
            {
                [ParadiseWings.Random] = "隨機",
                [ParadiseWings.DarkFirst] = "先暗後光",
                [ParadiseWings.LightFirst] = "先光後暗"
            })
        };

        /// <summary>
        /// 繁中服分支新增：「P5 完整」讀單獨練習存下的「首塔前 DPS 等待位置」；沒存過時用繁中服預設（Core/TcDefaults.cs）。
        /// </summary>
        internal static ParadiseWait ConfiguredWait(Configuration configuration)
        {
            var fallback = Enum.TryParse(TcDefaults.Find(nameof(P52复乐园), nameof(Wait)), out ParadiseWait tc) ? tc : ParadiseWait.Between;
            return configuration.OptionsFor<P52复乐园>().Read(nameof(Wait), fallback);
        }

        internal static (ParadiseTowerRule Rule, ParadiseTowerGroups Groups) ConfiguredAssignment(Configuration configuration)
        {
            var options = configuration.OptionsFor<P52复乐园>();
            return (options.Read(nameof(TowerRule), DefaultTowerRule), options.Read(nameof(TowerGroups), DefaultTowerGroups));
        }

        [SimOption] public ParadiseTower FirstTower { get; set; }
        [SimOption] public ExerciseTurn Rotation { get; set; }
        [SimOption] public ParadiseWings Wings { get; set; }
        [SimOption] public ParadiseTowerRule TowerRule { get; set; }
        [SimOption] public ParadiseTowerGroups TowerGroups { get; set; }
        [SimOption(IsOptional = true)] public ParadiseWait Wait { get; set; }
        /// <summary>第幾輪（1～2，不是介面選項；繁中服分支新增，模擬重播）。從 P5 完整的第 2 輪開始重播時設定。</summary>
        internal int RoundOccurrence { get; set; } = 1;

        private Round _round;

        public P52复乐园() : base(PandoraAutoAttack.NextHelperIndex, 9707)
        {
        }

        protected override void PrepareExercise()
            => _round = new Round(this, 0, RoundOccurrence, FirstTower, Rotation, Wings, TowerRule, TowerGroups, Wait);

        protected override SimPosition InitialPartyPosition(int slot)
            => Spot(Center + new Vector2((slot & 1) == 0 ? -1.5f : 1.5f, slot < 2 ? -8 : 5), 0.8f);

        protected override SimTimeline BuildExercise()
        {
            var timeline = _round.Build();
            timeline.At(28.35, Complete, "復樂園結束");
            return timeline;
        }

        internal sealed class Round : Simulant.SimReplay.IReplaySegmentOwner
        {
            private const double SecondTowerHit = 17.890;
            private const double SecondCleave = 18.081;
            private const double TowerStatusDelay = 0.60;

            private readonly U7aPreset _preset;
            private readonly Scene _scene;
            private readonly double _offset;
            private readonly int _occurrence;
            // 繁中服分支（重播跳轉）：這一輪的段落（P5 完整裡才有）；Build 的節點包上段落閘門，重播從之後接續時整輪不執行。
            private readonly Simulant.Simulation.SegmentStreams _segment;
            private readonly ActionArea _towerArea;
            private readonly int[] _towerCounts = new int[3];
            private readonly double[] _magicVulnerableUntil = new double[8];
            private readonly PartySnapshot[] _busterSnapshots = new PartySnapshot[2];
            private readonly int[] _tetherTargets = new int[2];
            private int _initialTank;
            private int _shownTether;
            private int _trackingWing;
            private int _firstCleaveTarget;
            private float _openingHeading;

            // 繁中服分支（模擬重播）：這一輪實際用的選項值。
            private readonly KeyValuePair<string, string>[] _replayOptions;

            /// <param name="firstTower">第一塔；Random 時用這一輪的開場亂數決定（和單獨執行時依屬性順序抽的相同）。</param>
            internal Round(U7aPreset preset, double offset, int occurrence,
                ParadiseTower firstTower, ExerciseTurn rotation, ParadiseWings wings, ParadiseTowerRule rule, ParadiseTowerGroups groups,
                ParadiseWait wait = ParadiseWait.Between)
            {
                _preset = preset;
                _scene = preset.Scene;
                _offset = offset;
                _occurrence = occurrence;
                // 繁中服分支（模擬重播，使用者決定 2026-12-13）：P5 完整裡每一輪復樂園是自己的段落（鍵是單獨預設的類別全名）。
                var streams = preset is P52复乐园 ? null : preset.IssueRoundSegment(this, typeof(P52复乐园), preset.Origin + offset);
                _segment = streams;
                var opening = streams?.Opening ?? preset.OpeningRandom ?? preset.Random;
                firstTower = firstTower.ResolveRandom(opening);
                rotation = rotation.ResolveRandom(opening);
                wings = wings.ResolveRandom(opening);
                _replayOptions = new[]
                {
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(FirstTower), firstTower),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(Rotation), rotation),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(Wings), wings),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(TowerRule), rule),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(TowerGroups), groups),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(Wait), wait),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(RoundOccurrence), occurrence)
                };
                _firstDirN3 = (int)firstTower + 1; // 三塔枚举从南起算，南对应 dirN3 的 1。
                _step = rotation == ExerciseTurn.Clockwise ? -1 : 1;
                _darkFirst = wings == ParadiseWings.DarkFirst;
                _dangerPairWait = ParadiseData.DangerPairWait(wait == ParadiseWait.SafeTower);
                _towerPairStarts = PairStarts(groups);
                var swapLaterPairs = rule == ParadiseTowerRule.FirstWing && SafeTowerWave == 1 ||
                    rule == ParadiseTowerRule.LeftRight && _step == 1;
                if (swapLaterPairs)
                    (_towerPairStarts[1], _towerPairStarts[2]) = (_towerPairStarts[2], _towerPairStarts[1]);
                _towerArea = ActionArea.FromAction(ActionId.爆炸_塔);
                for (var wave = 0; wave < 3; wave++)
                    _towerCounts[wave] = -1;
                _shownTether = -1;
                _trackingWing = -1;
            }

            IReadOnlyList<KeyValuePair<string, string>> Simulant.SimReplay.IReplaySegmentOwner.DescribeOptionValues() => _replayOptions;

            internal SimTimeline Build()
                => _segment == null ? BuildRound() : Simulant.Simulation.SegmentGate.Wrap(BuildRound(), _segment);

            private SimTimeline BuildRound()
            {
                var opening = Dark(0) ? ActionId.光与暗的孤翼_暗读条 : ActionId.光与暗的孤翼_光读条;
                var firstTowerHit = _occurrence == 1 ? 14.368 : 14.387;
                var firstCleave = _occurrence == 1 ? 14.317 : 14.453;
                var thirdTowerHit = _occurrence == 1 ? 21.358 : 21.388;
                var timeline = new SimTimeline();
                if (_occurrence == 1)
                    timeline.At(0, () => _scene.ShowDialogue(_preset.Self, 35, Scene.PandoraNameId), "潘多拉的復樂園臺詞");

                timeline.At(0, () =>
                {
                    _initialTank = _scene.Party.IndexOf(_scene.Pandora.GetPartyEnmityOrder()
                        .FirstOrDefault(actor => actor == _scene.Party[0] || actor == _scene.Party[1]) ?? _scene.Party[0]);
                    _openingHeading = _scene.PandoraHeading;
                    _scene.LockPandoraFacing();
                    CastFrom(_scene.Pandora, ActionId.复乐园, 3.7f, _scene.PandoraHeading);
                }, "復樂園讀條");
                timeline.At(4.008, () => _scene.Pandora.ExecuteActionEffect(ActionId.复乐园, _scene.Pandora, _scene.PandoraHeading, null, 1, 3.1f), "復樂園結算");
                timeline.At(4.803, () =>
                {
                    ShowTower(0);
                    Move(_initialTank, FirstRolePosition(0), 9, firstTowerHit);
                    foreach (var slot in TowerPair(0))
                        Move(slot, Spot(TowerCenter(0)), 8.5, firstTowerHit);
                }, "第一塔出現");
                if (_occurrence == 1)
                {
                    timeline.At(5.949, () => _scene.ShowDialogue(_preset.Self, 39, Scene.RyneNameId), "琳的復樂園臺詞");
                    timeline.At(11.015, () => _scene.ShowDialogue(_preset.Self, 40, Scene.GaiaNameId), "蓋婭的復樂園臺詞");
                }
                timeline.At(7.014, () =>
                {
                    _firstCleaveTarget = _scene.PandoraMainTank;
                    _scene.Pandora.ActorControl(ActorControlCategory.SetModelState, 4);
                    StartTether(0);
                    MoveAll(FirstPosition, 13.75, Math.Max(firstTowerHit, firstCleave));
                }, "首翼亮起與連線");
                timeline.At(7.117, () => CastFrom(_scene.Pandora, opening, 6.6f, _scene.PandoraHeading), "光與暗的孤翼讀條");
                timeline.At(8.300, () => ShowTower(1), "第二塔出現");
                timeline.At(11.751, () => ShowTower(2), "第三塔出現");
                timeline.At(11.4, () =>
                {
                    var tank = TankForWing(1);
                    if (_preset.IsSimulated(tank))
                        _scene.Party[tank].Provoke(_scene.Pandora);
                }, "另一名坦克挑釁");
                timeline.At(12.5, () =>
                {
                    var tank = TankForWing(1);
                    if (_scene.PandoraMainTank == tank && _preset.IsSimulated(_initialTank))
                        _scene.Party[_initialTank].Shirk(_scene.Party[tank]);
                }, "原一仇退避");
                timeline.At(14.001, () => _scene.Pandora.ExecuteActionEffect(opening, _scene.Pandora, _scene.PandoraHeading, null, 1, 0.2f), "光與暗的孤翼讀條結算");
                AddTowerResolution(timeline, 0, 14.249, firstTowerHit);
                timeline.At(firstCleave, () => ResolveCleave(0), "第一翼扇形");
                timeline.At(Math.Max(firstTowerHit, firstCleave), () => MoveAll(SecondPosition, 17.62, thirdTowerHit, true),
                    "穿場到後兩塔及第二翼引導位");
                timeline.At(15.140, () => ResolveTether(0), "第一翼連線死刑");
                timeline.At(15.528, () => StartTether(1), "切換第二翼連線");
                AddTowerResolution(timeline, 1, 17.777, SecondTowerHit);
                timeline.At(SecondCleave, () => ResolveCleave(1), "第二翼扇形");
                timeline.At(18.797, () => _scene.Pandora.ActorControl(ActorControlCategory.SetModelState, 0), "孤翼模型恢復");
                timeline.At(18.860, () => ResolveTether(1), "第二翼連線死刑");
                timeline.At(19.486, () => _scene.Pandora.CancelTether(), "孤翼連線結束");
                AddTowerResolution(timeline, 2, 21.268, thirdTowerHit);
                timeline.At(thirdTowerHit + 0.05, () =>
                {
                    Move(TankForWing(1), Spot(Center + new Vector2(0, -8), 0.4f), 23.40, 23.40, true);
                    Move(_initialTank, Spot(Center + new Vector2(0, 8), 0.4f), 23.40, 23.40, true);
                    _scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                }, "三塔結束後由當前一仇拉正");
                if (_occurrence == 1)
                {
                    PandoraAutoAttack.Add(timeline, _scene, 23.628, 24.383, _preset);
                    PandoraAutoAttack.Add(timeline, _scene, 26.794, 27.530, _preset);
                }
                return timeline;
            }

            private void ShowTower(int wave)
            {
                var slot = TowerMapSlot(wave);
                _scene.PlayMapEffect(slot, 2, 1);
                _scene.PlayMapEffect(slot - 3, 1, 4);
                _towerCounts[wave] = 0;
                _preset.Poll(0.12, () => RefreshTower(wave), "重新整理雙人塔人數演出");
            }

            private bool RefreshTower(int wave)
            {
                var previous = _towerCounts[wave];
                if (previous < 0)
                    return false;
                var count = Math.Min(2, PartySnapshot.Capture(_scene.Party).InArea(_towerArea, TowerCenter(wave)).Count);
                if (count != previous)
                {
                    var slot = TowerMapSlot(wave);
                    if (count == 0)
                        _scene.PlayMapEffect(slot, 0x100, 1);
                    else if (count == 1)
                        _scene.PlayMapEffect(slot, 0x20, 0x10);
                    else
                        _scene.PlayMapEffect(slot, 0x80, 0x40);
                    _towerCounts[wave] = count;
                }
                return true;
            }

            private void AddTowerResolution(SimTimeline timeline, int wave, double hide, double hit)
            {
                var tower = TowerCenter(wave);
                timeline.At(hide, () =>
                {
                    _towerCounts[wave] = -1;
                    _scene.PlaceHelper(1, tower, (float)tower.HeadingTo(Center));
                    _scene.PlayMapEffect(TowerMapSlot(wave), 8, 4);
                }, $"第 {wave + 1} 塔結束預兆");
                timeline.At(hit, () => ResolveTower(wave, tower), $"第 {wave + 1} 塔結算");
            }

            private void ResolveTower(int wave, Vector2 point)
            {
                var name = $"第 {wave + 1} 座雙人塔";
                var snapshot = PartySnapshot.Capture(_scene.Party);
                var vulnerable = snapshot.Members.Where(member => _preset.Now < _magicVulnerableUntil[member.Slot]).Select(member => member.Slot).ToArray();
                var expected = TowerPair(wave);
                var mechanic = new AreaMechanic(name, _towerArea, point)
                {
                    LockedSnapshot = snapshot,
                    MinPlayers = 2,
                    Check = members => members.Any(member => vulnerable.Contains(member.Slot)) ? "有隊員在魔法受傷加重期間踩塔。" : null,
                    Visual = result =>
                    {
                        var helper = _scene.Helpers[1];
                        var filled = result.Participants.Count >= 2;
                        helper.ExecuteActionEffect(filled ? ActionId.爆炸_塔 : ActionId.大爆炸, helper, (float)point.HeadingTo(Center),
                            filled ? result.HitActors : snapshot.Members.Select(member => member.Actor), 8, 2.1f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕爆炸（塔）40320，踩塔的兩人（資料 56.77／63.90／174.23／181.27 秒）。
                        // 40321 缺扣血樣本，漏塔的全隊傷害降低由 ReportTowerFailure 處理。
                        if (filled)
                            _preset.IncomingHit(ActionId.爆炸_塔, result.HitActors);
                        if (filled)
                            ApplyMagicVulnerability(result, 7, helper, TowerStatusDelay);
                    },
                    Failed = result =>
                    {
                        var inside = result.Participants.Any(member => member.Slot == _preset.Self);
                        var selfError = inside ? vulnerable.Contains(_preset.Self) : expected.Contains(_preset.Self);
                        _preset.ReportTowerFailure(result.DescribeFailure(name, expected).WithAttribution(selfError ? new[] { _preset.Self } : Array.Empty<int>()), result, _scene.Pandora);
                    }
                };
                _scene.Run(mechanic);
            }

            private void StartTether(int wave)
            {
                if (_shownTether >= 0)
                    _scene.Pandora.CancelTether();
                _shownTether = -1;
                _trackingWing = wave;
                _preset.Poll(0.12, () => RefreshTether(wave), "按距離更新孤翼連線");
            }

            private bool RefreshTether(int wave)
            {
                if (_trackingWing != wave)
                    return false;
                var snapshot = PartySnapshot.Capture(_scene.Party);
                ShowTether(wave, FindTetherTarget(snapshot, wave, wave == 0 ? _firstCleaveTarget : _scene.PandoraMainTank));
                return true;
            }

            private int FindTetherTarget(PartySnapshot snapshot, int wave, int cleaveTarget)
            {
                var select = snapshot.Members.Where(member => member.Slot != cleaveTarget);
                var order = Dark(wave) ? 1 : -1;
                return select.OrderBy(member => order * Vector2.DistanceSquared(Center, member.Position)).First().Slot;
            }

            private void ShowTether(int wave, int target)
            {
                if (_shownTether == target)
                    return;
                _scene.Pandora.TetherTo(_scene.Party[target], Dark(wave) ? 1u : 2u);
                _shownTether = target;
            }

            private void ResolveCleave(int wave)
            {
                var snapshot = PartySnapshot.Capture(_scene.Party);
                _busterSnapshots[wave] = snapshot;
                var target = wave == 0 ? _firstCleaveTarget : _scene.PandoraMainTank;
                _tetherTargets[wave] = FindTetherTarget(snapshot, wave, target);
                ShowTether(wave, _tetherTargets[wave]);
                _trackingWing = -1;
                var expected = TankForWing(wave);
                var dark = Dark(wave);
                var action = dark ? ActionId.光与暗的孤翼_暗扇形 : ActionId.光与暗的孤翼_光扇形;
                var name = $"第 {wave + 1} 翼{(dark ? "暗" : "光")}扇形死刑";
                _scene.FacePandora((float)Center.HeadingTo(snapshot.Get(target).Position));
                var facing = _scene.PandoraHeading;
                var area = ActionArea.FromAction(action, coneAngleDegrees: 225);
                var mechanic = new AreaMechanic(name, area, Center)
                {
                    LockedSnapshot = snapshot,
                    Heading = CleaveHeading(facing, dark),
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    MaxPlayers = 1,
                    Check = _ => target == expected ? null : "本次扇形沒有由應有的坦克承傷，請檢查換仇時機。",
                    Visual = result =>
                    {
                        _scene.Pandora.ExecuteActionEffect(action, _scene.Pandora, facing, result.HitActors,
                            result.Participants.Count <= 1 ? 1 : 8, 3.6f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕光與暗的孤翼 光扇形 40314、暗扇形 40315（資料 56.77／60.38／174.23／177.75 秒），打到的坦克。
                        // 在附加 2940 之前呼叫：扇形第一下自己不吃加倍。
                        _preset.IncomingHit(action, result.HitActors);
                        _preset.RefreshStatus(result, StatusId.物理受伤加重, 4, _scene.Pandora, 0.8);
                    },
                    Failed = result =>
                    {
                        var wrongSwap = target != expected && _preset.Self == TankForWing(1);
                        var ownSplash = _preset.Self == target && HitsPlannedPosition(result, area, wave, target);
                        var stoodInCleave = target == expected && _preset.Self != target && result.Participants.Any(member => member.Slot == _preset.Self);
                        _preset.Report(result.DescribeBaitFailure(name, new[] { expected }, expected, target)
                            .WithAttribution(wrongSwap || ownSplash || stoodInCleave ? new[] { _preset.Self } : Array.Empty<int>()), result);
                    }
                };
                _scene.Run(mechanic);
            }

            private void ResolveTether(int wave)
            {
                var snapshot = _busterSnapshots[wave];
                var actual = _tetherTargets[wave];
                var expected = TankForWing(1 - wave);
                var dark = Dark(wave);
                var action = dark ? ActionId.光与暗的孤翼_近连线 : ActionId.光与暗的孤翼_远连线;
                var name = $"第 {wave + 1} 翼{(dark ? "最近" : "最遠")}連線死刑";
                var helper = _scene.PlaceHelper(0, Center, _openingHeading);
                var area = ActionArea.FromAction(action);
                var vulnerable = snapshot.Members.Where(member => _preset.Now < _magicVulnerableUntil[member.Slot]).Select(member => member.Slot).ToArray();
                var mechanic = new AreaMechanic(name, area, snapshot.Get(actual).Position)
                {
                    LockedSnapshot = snapshot,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    MaxPlayers = 1,
                    Check = members => actual != expected ? "坦克需要按亮翼引導最近或最遠連線。" :
                        members.Any(member => vulnerable.Contains(member.Slot)) ? "有隊員帶著魔法受傷加重吃到連線死刑。" : null,
                    Visual = result =>
                    {
                        helper.ExecuteActionEffect(action, _scene.Party[actual], _openingHeading, result.HitActors,
                            result.Participants.Count <= 1 ? 1 : 8, 1.1f);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕光與暗的孤翼 遠連線 39879、近連線 39880（魔法，資料和扇形同一次出招），打到的人（正常是引導連線的坦克）。
                        _preset.IncomingHit(action, result.HitActors);
                        ApplyMagicVulnerability(result, 4, helper, 0.48);
                    },
                    Failed = result =>
                    {
                        var wrongBait = actual != expected && (_preset.Self == actual || _preset.Self == expected);
                        var ownSplash = _preset.Self == actual && HitsPlannedPosition(result, area, wave, actual);
                        _preset.Report(result.DescribeBaitFailure(name, new[] { expected }, expected, actual)
                            .WithAttribution(wrongBait || ownSplash ? new[] { _preset.Self } : Array.Empty<int>()), result);
                    }
                };
                _scene.Run(mechanic);
            }

            private bool HitsPlannedPosition(MechanicResult result, ActionArea area, int wave, int target)
                => result.Participants.Any(member => member.Slot != target && area.Contains(
                    (wave == 0 ? FirstPosition(member.Slot) : SecondPosition(member.Slot)).Pos, result.Center, result.Heading));

            private void ApplyMagicVulnerability(MechanicResult result, float duration, SimActor source, double delay)
            {
                var until = _preset.Now + delay + duration;
                foreach (var member in result.Participants)
                    _magicVulnerableUntil[member.Slot] = Math.Max(until, _magicVulnerableUntil[member.Slot]);
                _preset.RefreshStatus(result, StatusId.魔法受伤加重, duration, source, delay);
            }

            private int TankForWing(int wave) => wave == 0 ? _initialTank : 1 - _initialTank;
            private int RoleSlot(int slot) => slot < 2 && _initialTank == 1 ? 1 - slot : slot;
            internal SimPosition FirstPosition(int slot) => FirstRolePosition(RoleSlot(slot));
            internal SimPosition SecondPosition(int slot) => SecondRolePosition(RoleSlot(slot));

            private void Move(int slot, SimPosition position, double arrive, double hold, bool urgent = false)
                => _preset.Move(slot, position, _offset + arrive, _offset + hold, urgent);

            private void MoveAll(Func<int, SimPosition> positions, double arrive, double hold, bool urgent = false)
                => _preset.MoveAll(positions, _offset + arrive, _offset + hold, urgent);

            private readonly int _firstDirN3;
            private readonly int _step;
            private readonly bool _darkFirst;
            // 繁中服分支新增：去危險側塔那一組首塔前的等待點（角度、離場中距離），見 ParadiseData.DangerPairWait。
            private readonly (double Degrees, float Radius) _dangerPairWait;
            private readonly int[] _towerPairStarts;
            private int SafeSide => _darkFirst ? -1 : 1;
            private int SafeTowerWave => _step == SafeSide ? 1 : 2;

            internal bool Dark(int wave) => wave == 0 ? _darkFirst : !_darkFirst;

            private int TowerDirN3(int wave) => _firstDirN3 + wave * _step;

            internal ParadiseTower Tower(int wave) => (ParadiseTower)Mod(TowerDirN3(wave) - 1, 3);

            // MapEffect 槽按南、东北、西北从 0x35 递减。
            internal uint TowerMapSlot(int wave) => 0x35u - (uint)Tower(wave);

            internal Vector2 TowerCenter(int wave) => Center + PolarDirN3(7, TowerDirN3(wave));

            internal int[] TowerPair(int wave)
            {
                var first = _towerPairStarts[wave];
                return new[] { first, first + 1 };
            }

            private SimPosition FirstRolePosition(int slot)
            {
                switch (RouteSlot(slot))
                {
                    case 0:
                        return At(180, 8, 0.55f);
                    case 1:
                        return At(SafeSide * 60, _darkFirst ? 1.6f : 16, 0.55f);
                    case 2:
                    case 3:
                        return At(SafeSide * 14, 7, 0.65f);
                    case 4:
                    case 5:
                        // 繁中服分支：原本固定 At(SafeSide * 60, 8)；改由「首塔前 DPS 等待位置」選項決定（原作者的值保留為選項之一）。
                        return At(SafeSide * _dangerPairWait.Degrees, _dangerPairWait.Radius, 0.65f);
                    default:
                        // 繁中服分支（2026-12-18）：原本 At(SafeSide * 124, 7)，離第一翼扇形邊緣只有 11°，MT 偏 1～2 米就掃死這一組；
                        // 改到塔的另一側，見 ParadiseData.SafePairWait。
                        return At(SafeSide * ParadiseData.SafePairWait.Degrees, ParadiseData.SafePairWait.Radius, ParadiseData.WaitTolerance);
                }
            }

            private SimPosition SecondRolePosition(int slot)
            {
                switch (RouteSlot(slot))
                {
                    case 0:
                        return At(180, _darkFirst ? 16 : 1.6f, 0.55f);
                    case 1:
                        return At(SafeSide * 60, 7.5f, 0.55f);
                    case 2:
                        return At(174, 8.5f, 0.65f);
                    case 3:
                        return At(186, 8.5f, 0.65f);
                    case 4:
                    case 5:
                        return At(-SafeSide * 136, 7, 0.65f);
                    default:
                        return At(SafeSide * 136, 7, 0.65f);
                }
            }

            // 技能包的朝向指向一仇；225° 扇形在亮翼的一侧，越过正面 45°。
            internal static float CleaveHeading(float facing, bool dark)
                => facing + (dark ? -67.5f : 67.5f).Deg();

            private static int[] PairStarts(ParadiseTowerGroups groups)
            {
                const int healers = (int)Role8.H1 - 1;
                const int melee = (int)Role8.D1 - 1;
                const int ranged = (int)Role8.D3 - 1;
                switch (groups)
                {
                    case ParadiseTowerGroups.H12D34D12:
                        return new[] { healers, ranged, melee };
                    case ParadiseTowerGroups.D12H12D34:
                        return new[] { melee, healers, ranged };
                    case ParadiseTowerGroups.D12D34H12:
                        return new[] { melee, ranged, healers };
                    case ParadiseTowerGroups.D34H12D12:
                        return new[] { ranged, healers, melee };
                    case ParadiseTowerGroups.D34D12H12:
                        return new[] { ranged, melee, healers };
                    default:
                        return new[] { healers, melee, ranged };
                }
            }

            private int RouteSlot(int slot)
            {
                if (slot < 2)
                    return slot;
                var member = slot % 2;
                var pair = slot - member;
                if (pair == _towerPairStarts[0])
                    return 2 + member;
                return (pair == _towerPairStarts[SafeTowerWave] ? 6 : 4) + member;
            }

            private SimPosition At(double degrees, float radius, float tolerance)
                => SimPosition.Ellipse(Center + PolarDirN3(radius, _firstDirN3 + degrees / 120), tolerance);
        }
    }
}
