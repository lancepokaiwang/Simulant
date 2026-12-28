using Simulant.Content.U7a.Abilities;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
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
using static System.Math;

namespace Simulant.Content.U7a.Presets
{
    [PhaseSelectionOrder(5.1)]
    internal sealed class P51光尘之剑 : U7aPreset
    {
        /// <summary>繁中服分支（2026-12-19）：流程結束時自己呼叫 Complete()，基底不自動通知完成。</summary>
        protected override bool CompletesItself => true;

        internal new const int HelperCount = PandoraAutoAttack.NextHelperIndex + 12;

        public override PhaseData Phase => Scene.P5;

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PreparePandora(ready);

        public override string Name { get; } = "P5-1 光塵之劍";
        public override string Author { get; } = "阿洛";
        public override DateTime LastUpdated { get; } = new DateTime(2026, 11, 23);
                public override string Description { get; } = "躲避光塵之劍地火，隨後處理死亡輪迴。面向 Boss 一組左二組右。開啟模擬隊友後可練習兩組四人分攤。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            new CheckBoxOption(nameof(GenerateSimulatedParty), "生成模擬隊友", false),
            Role8Option(),
            U7aExerciseOptions.Direction4(nameof(CenterDir4), "地火安全點相對於中心的方向"),
            U7aExerciseOptions.Direction4(nameof(FirstLineDir4), "地火第一根線相對於安全點的方向"),
            U7aExerciseOptions.Turn(nameof(RotateDirection), "地火旋轉方向"),
        };

        [SimOption] internal bool GenerateSimulatedParty { get; set; }
        [SimOption] internal Dir4 CenterDir4 { get; set; }
        [SimOption] internal Dir4 FirstLineDir4 { get; set; }
        [SimOption] internal ExerciseTurn RotateDirection { get; set; }
        /// <summary>
        /// 第幾輪（1～3，不是介面選項；繁中服分支新增，模擬重播）。從 P5 完整的第 2、3 輪開始重播時設定，
        /// 臺詞與自動攻擊照那一輪。
        /// </summary>
        internal int RoundOccurrence { get; set; } = 1;

        private Round _round;
        internal override bool IsSolo => !GenerateSimulatedParty;

        public P51光尘之剑() : base(HelperCount, 9707)
        {
        }

        protected override void PrepareExercise()
            => _round = new Round(this, 0, RoundOccurrence, CenterDir4, FirstLineDir4, RotateDirection);

        protected override SimTimeline BuildExercise()
        {
            var timeline = _round.Build();
            timeline.At(42, () =>
            {
                Complete();
                // 繁中服分支：淡出後再回收，不要瞬間消失。
                Scene.Pandora.FadeAndDespawn();
            }, "光塵之劍練習結束");
            return timeline;
        }

        internal sealed class Round : Simulant.SimReplay.IReplaySegmentOwner
        {
            private const float StepDistance = 5;
            private const float LastLineOriginRadius = 22.001f;
            private const float PocketTolerance = 0.9f;
            private const float SectorCenterOffset = 0.35f;
            private const float StackTolerance = 1.25f;
            private const float StackSideMargin = StackTolerance + 0.1f;
            private const float StackLateralSpacing = 8.5f;
            private const float StackPreferredRadius = 8.5f;
            private const float StackInwardDistance = 2;
            private const float StackApproachTolerance = 0.65f;
            private const double FineLinesAt = 7.96;
            private const double GlowLead = 7.07;
            private const double SplitFormationAt = 29.50;
            private const double SplitAfterFlareAt = 31.505;
            private const double SplitHit = 32.975;
            private const int LineGroups = 3;
            private static double FirstHitAt(int group) => 17.035 + 4.020 * group;
            private static readonly ActionId[] FirstActions = { ActionId.光之波动_首段, ActionId.暗之波动_首段 };
            private static readonly ActionId[] StepActions = { ActionId.光之波动_推进, ActionId.暗之波动_推进 };
            private static readonly ActionId[] StackActions = { ActionId.死亡轮回_分摊2, ActionId.死亡轮回_分摊1 };
            private static readonly Vector2[] StackOffsets = (
                from x in Enumerable.Range(-32, 65)
                from y in Enumerable.Range(-32, 65)
                let offset = new Vector2(x * 0.5f, y * 0.5f)
                where offset.LengthSquared() <= 16 * 16
                orderby offset.LengthSquared()
                select offset).ToArray();
            private readonly U7aPreset _preset;
            private readonly Scene _scene;
            private readonly double _offset;
            private readonly int _occurrence;
            // 繁中服分支（重播跳轉）：這一輪的段落（P5 完整裡才有）；Build 的節點包上段落閘門，重播從之後接續時整輪不執行。
            private readonly Simulant.Simulation.SegmentStreams _segment;
            private readonly Vector2 _octagonCenter;
            private readonly SimPosition _approachArea;
            private readonly int[] _simpleDirsN8;
            private readonly (Vector2 Position, Vector2 Normal, float Heading)[] _lines;
            private readonly EventObject[] _lineObjects = new EventObject[2 * LineGroups];
            private readonly Vector2[] _stackPositions = new Vector2[2];
            private readonly SimPosition[] _stackAreas = new SimPosition[2];
            private readonly SimPosition?[] _stackApproach = new SimPosition?[2];
            private readonly List<(double At, Vector2 Position, float Heading)> _remainingFlares = new List<(double, Vector2, float)>();
            private readonly ActionArea _lineArea = ActionArea.FromAction(ActionId.光之波动_推进);
            private readonly ActionArea _stackArea = ActionArea.FromAction(ActionId.死亡轮回_分摊1);
            private Vector2 _stackCastOrigin;
            private float _stackCastHeading;
            private Vector2 _leftOfBoss;
            private int _previousMainTank = -1;
            // 繁中服分支（模擬重播）：這一輪的段落亂數與實際用的選項值。
            private readonly Random _random;
            private readonly KeyValuePair<string, string>[] _replayOptions;

            /// <param name="center">地火安全點方向；Random 時用這一輪的開場亂數決定（和單獨執行時依屬性順序抽的相同）。</param>
            internal Round(U7aPreset preset, double offset, int occurrence,
                Dir4 center, Dir4 firstLine, ExerciseTurn rotation)
            {
                _preset = preset;
                _scene = preset.Scene;
                _offset = offset;
                _occurrence = occurrence;
                // 繁中服分支（模擬重播，使用者決定 2026-12-13）：P5 完整裡每一輪光塵之劍是自己的段落，
                // 段落鍵是單獨預設的類別全名，從這一輪開始重播時單獨的預設拿到相同的亂數。單獨執行時就是預設本身的段落。
                var streams = preset is P51光尘之剑 ? null : preset.IssueRoundSegment(this, typeof(P51光尘之剑), preset.Origin + offset);
                _segment = streams;
                _random = streams?.Exercise ?? preset.Random;
                var opening = streams?.Opening ?? preset.OpeningRandom ?? preset.Random;
                center = center.ResolveRandom(opening);
                firstLine = firstLine.ResolveRandom(opening);
                rotation = rotation.ResolveRandom(opening);
                _replayOptions = new[]
                {
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(GenerateSimulatedParty), true),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(CenterDir4), center),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(FirstLineDir4), firstLine),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(RotateDirection), rotation),
                    Simulant.SimReplay.ReplayOptionValue.Of(nameof(RoundOccurrence), occurrence)
                };
                var centerDir4 = (int)center;
                var firstDir8 = (int)firstLine * 2;
                var innerOffset = PolarDir4(Sqrt(50), centerDir4);
                var turn = rotation == ExerciseTurn.Clockwise ? -1 : 1;
                _octagonCenter = Center + innerOffset;
                _approachArea = Spot(Center + PolarDir4(6, centerDir4), 4);
                // 繁中服分支（2026-12-27，移植原作者 a1d95fc）：每組恰好一條線向內打光，是哪一條各組獨立隨機。
                // 〔記錄檔〕絕伊甸三份戰鬥紀錄的地火首段讀條：向內打光的正向線 11 條、斜向線 6 條，不是固定正向線。
                var randomLight = _scene.EntityManager.PlayerBehavior.RandomExaflareLight;
                _lines = CalculateLines(innerOffset, firstDir8, turn, () => randomLight ? _random.Next(2) : 0);

                // 交点落在首线偏转半格的位置，窄扇先取逆着地火顺序的一边。
                var cornerDirN8 = turn > 0 ? firstDir8 : firstDir8 - 1;
                _simpleDirsN8 = new[] { cornerDirN8 + 4, cornerDirN8 - turn, cornerDirN8 + turn, cornerDirN8 + 4 };
            }

            IReadOnlyList<KeyValuePair<string, string>> Simulant.SimReplay.IReplaySegmentOwner.DescribeOptionValues() => _replayOptions;

            internal SimTimeline Build()
                => _segment == null ? BuildRound() : Simulant.Simulation.SegmentGate.Wrap(BuildRound(), _segment);

            private SimTimeline BuildRound()
            {
                var timeline = new SimTimeline();
                timeline.At(0, () =>
                {
                    _scene.LockPandoraFacing();
                    CastFrom(_scene.Pandora, ActionId.光尘之剑, 5.7f, _scene.PandoraHeading);
                }, "光塵之劍讀條");
                timeline.At(0.10, SpawnLines, "生成六條地火線");
                timeline.At(5.98, () =>
                {
                    _scene.Pandora.ExecuteActionEffect(ActionId.光尘之剑, _scene.Pandora, _scene.PandoraHeading, _scene.Party, 8, 3.1f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕光塵之劍 40306（資料 11.23／124.42／215.36 秒），全隊。
                    _preset.IncomingHit(ActionId.光尘之剑, _scene.Party.Where(actor => actor.IsActive));
                }, "光塵之劍全屏分傷結算");
                timeline.At(FineLinesAt, () =>
                {
                    foreach (var line in _lineObjects)
                        _scene.PlayEObjAnimation(line, 1, 2);
                }, "六條地火細線出現");
                timeline.At(9.10, () => _scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "地火後跟隨一仇轉向");

                _remainingFlares.Clear();
                for (var index = 0; index < _lines.Length; index++)
                    AddLine(timeline, index);
                if (!_preset.IsSolo)
                    AddPartyMovement(timeline);

                timeline.At(24.90, () =>
                {
                    _scene.LockPandoraFacing();
                    _stackCastOrigin = _scene.Pandora.Pos;
                    _stackCastHeading = _scene.PandoraHeading;
                    CastFrom(_scene.Pandora, ActionId.死亡轮回_潘多拉读条, 7.7f, _scene.PandoraHeading);
                }, "死亡輪迴讀條");
                timeline.At(32.88, () => _scene.Pandora.ExecuteActionEffect(ActionId.死亡轮回_潘多拉读条, _scene.Pandora, _scene.PandoraHeading, null, 1, 3.1f), "死亡輪迴本體結算");
                timeline.At(SplitHit, ResolveStacks, "兩組四人分攤結算");
                timeline.At(35.95, () => _scene.Pandora.FollowTopEnmity = EnmityFollowMode.FacingOnly, "雙分攤後恢復一仇轉向");
                AddDialogueAndAutos(timeline);
                return timeline;
            }

            private void AddDialogueAndAutos(SimTimeline timeline)
            {
                if (_occurrence == 2)
                {
                    timeline.At(15.300, () => _scene.ShowDialogue(_preset.Self, 43, Scene.RyneNameId), "琳的第二輪地火臺詞");
                    timeline.At(20.307, () => _scene.ShowDialogue(_preset.Self, 44, Scene.GaiaNameId), "蓋婭的第二輪地火臺詞");
                    timeline.At(27.392, () => _scene.ShowDialogue(_preset.Self, 37, Scene.PandoraNameId), "潘多拉的第二輪地火臺詞");
                }
                else if (_occurrence == 3)
                {
                    timeline.At(24.853, () => _scene.ShowDialogue(_preset.Self, 45, Scene.GaiaNameId), "蓋婭的第三輪地火臺詞");
                    timeline.At(29.858, () => _scene.ShowDialogue(_preset.Self, 46, Scene.RyneNameId), "琳的第三輪地火臺詞");
                    timeline.At(34.836, () => _scene.ShowDialogue(_preset.Self, 47, Scene.PandoraNameId), "潘多拉的第三輪地火臺詞");
                }

                PandoraAutoAttack.Add(timeline, _scene, 9.152, 9.830, _preset);
                PandoraAutoAttack.Add(timeline, _scene, 12.274, 13.020, _preset);
                PandoraAutoAttack.Add(timeline, _scene, 15.413, 16.117, _preset);
                PandoraAutoAttack.Add(timeline, _scene, 18.604, 19.292, _preset);
                PandoraAutoAttack.Add(timeline, _scene, 21.711, 22.429, _preset);
                PandoraAutoAttack.Add(timeline, _scene, 35.992, 36.741, _preset);
                if (_occurrence > 1)
                    PandoraAutoAttack.Add(timeline, _scene, 39.182, 39.901, _preset);
            }

            private void SpawnLines()
            {
                // 从最后一条开始生成，让先亮的线拥有较大的实体 ID。
                for (var index = _lines.Length - 1; index >= 0; index--)
                {
                    var line = _lines[index];
                    _lineObjects[index] = _scene.SpawnEObj(new EventObjectSpawnSpec
                    {
                        Index = (byte)index,
                        BaseId = 2014199,
                        Pos = new Vector3(line.Position, 0),
                        // 物件正面為光、背面為暗；初始熄滅，六條細線之後同時顯現（移植原作者 a1d95fc）。
                        Heading = line.Heading,
                        SharedTimelineState = 4
                    });
                }
            }

            private void AddLine(SimTimeline timeline, int index)
            {
                var line = _lines[index];
                var firstHit = FirstHitAt(index / 2);
                timeline.At(firstHit - GlowLead, () => _scene.PlayEObjAnimation(_lineObjects[index], 0x20, 0x10), "地火線發光");
                timeline.At(firstHit - 6.94, () =>
                {
                    for (var side = 0; side < FirstActions.Length; side++)
                    {
                        var heading = line.Heading + side * πf;
                        var helper = _scene.PlaceHelper(LineHelper(index, side), line.Position, heading);
                        helper.Cast(FirstActions[side], target: helper, castTime: 6.7f, omenHeading: heading,
                            omenDelay: 5, executeOnFinish: false); // 矩形預兆原本太早出現（移植原作者 a1d95fc）
                    }
                }, "地火光暗預兆");
                timeline.At(firstHit - 0.06, () => _scene.PlayEObjAnimation(_lineObjects[index], 4, 8), "地火雙向箭頭");
                timeline.At(firstHit + 2.12, () => _scene.RemoveEObj(_lineObjects[index]), "地火線消失");

                for (var side = 0; side < FirstActions.Length; side++)
                {
                    var helperIndex = LineHelper(index, side);
                    var heading = line.Heading + side * πf;
                    var advance = Polar(StepDistance, heading);
                    var firstAction = FirstActions[side];
                    var stepAction = StepActions[side];
                    for (var step = 0; ; step++)
                    {
                        var point = line.Position + step * advance;
                        if (Vector2.DistanceSquared(point, Center) > LastLineOriginRadius * LastLineOriginRadius)
                            break;
                        var action = step == 0 ? firstAction : stepAction;
                        var name = step == 0 ? "地火首段" : "地火推進";
                        var hit = firstHit + step * 2.055;
                        timeline.At(hit, () => ResolveLine(helperIndex, action, point, heading, name), name);
                        if (hit >= SplitFormationAt)
                            _remainingFlares.Add((hit, point, heading));
                    }
                }
            }

            private static int LineHelper(int index, int side) => PandoraAutoAttack.NextHelperIndex + index * 2 + side;

            private void ResolveLine(int index, ActionId action, Vector2 position, float heading, string name)
            {
                var helper = _scene.PlaceHelper(index, position, heading);
                _scene.Run(new AreaCheck(name, _lineArea, position)
                {
                    Heading = heading,
                    MaxPlayers = 0,
                    FailureSeverity = MechanicFailureSeverity.Warning,
                    Visual = result =>
                    {
                        helper.ExecuteActionEffect(action, helper, heading, result.HitActors, 8, 2.1f);
                        if (DeathOnFailure)
                            _preset.RefreshStatus(result, Data.FruFailureRules.WaveResistance(action), Data.FruFailureRules.ResistanceSeconds, helper);
                    },
                    Failed = result => _preset.Report(result.DescribeFailure(name, Array.Empty<int>())
                        .WithAttribution(result.Participants.Select(member => member.Slot)), result)
                });
            }

            private void AddPartyMovement(SimTimeline timeline)
            {
                var firstHit = FirstHitAt(0);
                var glow = firstHit - GlowLead;
                timeline.At(FineLinesAt, () => _preset.MoveAll(_ => _approachArea, _offset + glow, _offset + glow), "細線出現後靠近地火一側");
                AddMove(glow, 0, SafePocket(0, 11), firstHit, true, "首組發光後確定地火安全區");

                for (var group = 0; group < LineGroups; group++)
                {
                    var nextLeg = group + 1;
                    var hit = FirstHitAt(group);
                    AddMove(hit + 2.14, nextLeg, SafePocket(group, 9), hit + 3.82, true, $"第 {nextLeg} 次穿地火");
                    if (nextLeg < LineGroups)
                    {
                        var nextHit = FirstHitAt(nextLeg);
                        AddMove(nextHit + 0.24, nextLeg, SafePocket(nextLeg, 11), nextHit + 1.78,
                            false, "多次穿線的隊員轉入下一對地火安全區");
                    }
                }

                timeline.At(SplitFormationAt, () =>
                {
                    SetStackPositions();
                    for (var slot = 0; slot < _scene.Party.Count; slot++)
                    {
                        var side = slot & 1;
                        var approach = _stackApproach[side];
                        var arrive = approach.HasValue ? SplitAfterFlareAt - 0.27 : SplitHit - 0.35;
                        _preset.Move(slot, approach ?? _stackAreas[side], _offset + arrive, _offset + SplitHit);
                    }
                }, "地火末段分成兩組");
                timeline.At(SplitAfterFlareAt, () =>
                {
                    for (var slot = 0; slot < _scene.Party.Count; slot++)
                        if (_stackApproach[slot & 1].HasValue)
                            _preset.Move(slot, _stackAreas[slot & 1], _offset + SplitHit - 0.12, _offset + SplitHit, urgent: true);
                }, "最後一組地火透過後進入分攤區");

                void AddMove(double time, int leg, Vector2 pocket, double arrive, bool moveBoth, string name)
                    => timeline.At(time, () => MoveToSafeAreas(leg, pocket, arrive, moveBoth), name);
            }

            private void MoveToSafeAreas(int leg, Vector2 pocket, double arrive, bool moveBoth)
            {
                var mainTank = _scene.PandoraMainTank;
                var departures = new SimTimeline();
                for (var slot = 0; slot < _scene.Party.Count; slot++)
                {
                    if (!_preset.IsSimulated(slot))
                        continue;

                    var usesComplexRoute = UsesComplexRoute(slot, mainTank);
                    if (!moveBoth && !usesComplexRoute && (slot != mainTank || mainTank == _previousMainTank))
                        continue;

                    var destination = usesComplexRoute
                        ? Spot(pocket, PocketTolerance)
                        : SimplePosition(leg, slot == mainTank);
                    var member = slot;
                    var deadline = _offset + arrive;
                    if (leg == 0 || !_scene.Party[slot].BehaviorOptions.DelayArrival)
                    {
                        _preset.Move(member, destination, deadline, _offset + SplitFormationAt);
                        continue;
                    }

                    // 按队员还要走的距离分配反应余量，实际取点和走位继续交给实体。
                    var distance = Distance(_scene.Party[member].Pos, destination.Midpoint()) + destination.DeviationRadius;
                    var spare = deadline - _preset.Now - distance / 6 - 0.18;
                    // 繁中服分支（模擬重播）：改用這一輪自己的段落亂數。
                    var delay = Max(0, Min(0.58, spare)) * (0.15 + 0.85 * _random.NextDouble());
                    departures.At(_preset.Now + delay, () => _preset.Move(member, destination, deadline, _offset + SplitFormationAt), "隊員穿地火");
                }

                _preset.PlayFromOrigin(departures);
                _previousMainTank = mainTank;
            }

            private static bool UsesComplexRoute(int slot, int mainTank)
                => slot != mainTank && slot + 1 >= (int)Role8.D1 && slot + 1 <= (int)Role8.D3;

            private SimPosition SimplePosition(int leg, bool mainTank)
            {
                var dirN8 = _simpleDirsN8[leg];
                // 取样区沿中轴摆放，扇形顶点也留在安全侧。
                var origin = _octagonCenter + PolarDirN8(SectorCenterOffset, dirN8);
                if (mainTank)
                    return origin + PolarDirN8(3, dirN8);

                return SimPosition.AnnularSector(origin, 2, dirN8.DirN8ToRad(), 2, (leg == 0 || leg == 3 ? 65 : 20).Deg());
            }

            private void SetStackPositions()
            {
                var pocket = SafePocket(2, 9);
                // 偏向的一组用读条面向选点，另一组用最近的正方向。归属始终按本次读条中轴判断。
                _leftOfBoss = UnitVector(_stackCastHeading - π / 2);
                var cardinal = _stackCastHeading.RadToDir4().Dir4ToRad();
                var castOffset = cardinal.RelAngleTo(_stackCastHeading);
                var leftReference = cardinal + Min(0, castOffset);
                var rightReference = cardinal + Max(0, castOffset);
                var points = StackOffsets.Select(offset => pocket + offset)
                    .Where(point => Vector2.DistanceSquared(point, Center) <= 18 * 18);
                var early = points.Where(point => Vector2.DistanceSquared(point, pocket) <= 8.5f * 8.5f &&
                    CanStackAt(point, StackTolerance, SplitFormationAt));
                if (!FindStackPair(early, pocket, leftReference, rightReference) &&
                    !FindStackPair(points.Where(point => CanStackAt(point, StackTolerance, SplitAfterFlareAt)), pocket, leftReference, rightReference))
                    throw new InvalidOperationException("無法為死亡輪迴找到兩側的分攤區域。");

                var forward = UnitVector(_stackCastHeading);
                for (var side = 0; side < _stackPositions.Length; side++)
                {
                    var point = _stackPositions[side];
                    var depth = Vector2.Dot(point - _stackCastOrigin, forward);
                    var inward = -Sign(depth) * forward;
                    var away = UnitVector(side == 0 ? leftReference - π / 2 : rightReference + π / 2);
                    // 沿读条前后轴靠近 Boss，保留横向距离。遇到末段地火时缩短靠近的距离。
                    for (var move = Min(StackInwardDistance, Abs(depth)); move > 0; move -= 0.5f)
                    {
                        var closer = point + move * inward;
                        if (Vector2.Dot(closer - _stackCastOrigin, away) < StackSideMargin ||
                            !CanStackAt(closer, StackTolerance, SplitAfterFlareAt))
                            continue;

                        point = closer;
                        _stackPositions[side] = point;
                        break;
                    }

                    var radius = Distance(_stackCastOrigin, point);
                    // 分摊点最远距场心 18 米，径向 ±0.85 米、角度 ±2.8° 时，最外角距分摊点不超过 1.24 米。
                    _stackAreas[side] = SimPosition.AnnularSector(_stackCastOrigin, radius, _stackCastOrigin.HeadingTo(point), 0.85f, 2.8.Deg());
                    _stackApproach[side] = null;
                    if (!CanStackAt(point, StackTolerance, SplitFormationAt))
                    {
                        var approach = points.Where(candidate => CanStackAt(candidate, StackApproachTolerance, SplitFormationAt))
                            .OrderBy(candidate => Vector2.DistanceSquared(candidate, point)).First();
                        _stackApproach[side] = Spot(approach, StackApproachTolerance);
                    }
                }
            }

            private bool CanStackAt(Vector2 point, float tolerance, double from)
                => _remainingFlares.All(line => line.At < from ||
                    !_lineArea.IntersectsCircle(point, tolerance + 0.12f, line.Position, line.Heading));

            private bool FindStackPair(IEnumerable<Vector2> points, Vector2 pocket, double leftReference, double rightReference)
            {
                var candidates = points.Select(point => (Point: point, Lateral: SideOffset(point))).ToArray();
                var right = SideChoices(rightReference, -1).ToArray();
                if (right.Length == 0)
                    return false;

                var best = float.PositiveInfinity;
                foreach (var left in SideChoices(leftReference, 1))
                {
                    if (left.Cost + right[0].Cost >= best)
                        break;

                    foreach (var partner in right)
                    {
                        var cost = left.Cost + partner.Cost;
                        if (cost >= best)
                            break;
                        if (left.Lateral - partner.Lateral < StackLateralSpacing)
                            continue;

                        best = cost;
                        _stackPositions[0] = left.Point;
                        _stackPositions[1] = partner.Point;
                        break;
                    }
                }
                return !float.IsPositiveInfinity(best);

                IEnumerable<(Vector2 Point, float Lateral, float Cost)> SideChoices(double reference, int sign)
                {
                    var away = UnitVector(reference - sign * π / 2);
                    var preferred = _stackCastOrigin + Polar(StackPreferredRadius, reference - sign * π / 6);
                    return candidates.Where(candidate => sign * candidate.Lateral >= StackSideMargin &&
                            Vector2.Dot(candidate.Point - _stackCastOrigin, away) >= StackSideMargin)
                        .Select(candidate => (candidate.Point, candidate.Lateral, Cost: Vector2.DistanceSquared(candidate.Point, preferred) +
                            0.25f * Vector2.DistanceSquared(candidate.Point, pocket)))
                        .OrderBy(candidate => candidate.Cost);
                }
            }

            private float SideOffset(Vector2 point) => Vector2.Dot(point - _stackCastOrigin, _leftOfBoss);

            private PartyMemberSnapshot?[] SelectStackTargets(PartySnapshot snapshot, int selfSlot)
            {
                var self = snapshot.Members.Where(member => member.Slot == selfSlot)
                    .Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();
                var ownSide = selfSlot & 1;
                // 在对组四米判定内时强制由本人带己方分摊，令串组按实际位置结算。
                var forceSelf = self.HasValue && snapshot.Members.Any(member => (member.Slot & 1) != ownSide &&
                    _stackArea.Contains(member.Position, self.Value.Position, 0));
                var targets = new PartyMemberSnapshot?[2];
                for (var side = 0; side < targets.Length; side++)
                    targets[side] = forceSelf && side == ownSide ? self : snapshot.Members
                        .Where(member => (!forceSelf || member.Slot != selfSlot) && (SideOffset(member.Position) >= 0 ? 0 : 1) == side)
                        .OrderBy(member => Vector2.DistanceSquared(member.Position, _stackPositions[side]))
                        .Select(member => (PartyMemberSnapshot?)member).FirstOrDefault();
                return targets;
            }

            private void ResolveStacks()
            {
                if (_preset.IsSolo)
                    SetStackPositions();
                var snapshot = PartySnapshot.Capture(_scene.Party);
                var stackSize = _preset.IsSolo ? 1 : 4;
                var stacks = new List<SimCheck>(2);
                var targets = SelectStackTargets(snapshot, _preset.Self);
                for (var side = 0; side < targets.Length; side++)
                    AddStack(side, targets[side]);
                _scene.Run(stacks);

                void AddStack(int side, PartyMemberSnapshot? target)
                {
                    var location = target?.Position ?? _stackPositions[side];
                    var heading = (float)_stackCastOrigin.HeadingTo(location);
                    var helper = _scene.PlaceHelper(side, Center, heading);
                    if (!target.HasValue)
                    {
                        helper.ExecuteActionEffect(StackActions[side], helper, heading, Array.Empty<SimActor>(), 8, 2.1f);
                        return;
                    }

                    var member = target.Value;
                    var name = $"雙分攤第 {side + 1} 組";
                    var expected = _preset.IsSolo ? new[] { _preset.Self } :
                        Enumerable.Range(0, _scene.Party.Count).Where(slot => (slot & 1) == side).ToArray();
                    stacks.Add(new AreaCheck(name, _stackArea, location)
                    {
                        LockedSnapshot = snapshot,
                        RequiredPlayers = stackSize,
                        FailureSeverity = MechanicFailureSeverity.Warning,
                        Rule = members => AreaCheck.CheckPartyAssignment(members, expected),
                        Visual = result =>
                        {
                            helper.ExecuteActionEffect(StackActions[side], member.Actor, heading, result.HitActors, 8, 2.1f);
                            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕死亡輪迴（分攤1）40311、（分攤2）40312（資料 38.24／151.45／242.38 秒），各四人。
                            _preset.IncomingHit(StackActions[side], result.HitActors);
                            _preset.RefreshStatus(result, StatusId.魔法受伤加重, Data.FruFailureRules.SplitVulnerabilitySeconds, helper);
                        },
                        Failed = result => _preset.Report(result.DescribeFailure(name, expected, member.Slot), result)
                    });
                }
            }

            private static (Vector2 Position, Vector2 Normal, float Heading)[] CalculateLines(
                Vector2 innerOffset, int firstDir8, int turn, Func<int> drawInwardLight)
            {
                var result = new (Vector2 Position, Vector2 Normal, float Heading)[6];
                var inwardLight = 0;
                for (var index = 0; index < result.Length; index++)
                {
                    if (index % 2 == 0)
                        inwardLight = drawInwardLight();
                    var dir8 = firstDir8 + turn * index;
                    var normal = PolarDir8(1, dir8);
                    var cardinal = dir8 % 2 == 0;
                    // 正向线到场心的垂距为 3、10、17 米，斜向线为 5.071、15.071 米。
                    var distance = 10 + Vector2.Dot(innerOffset, normal);
                    distance = cardinal ? (float)Round(distance) : distance + (float)Sqrt(50) - 7;
                    result[index] = (Center + normal * distance, normal, (float)(index % 2 == inwardLight ? dir8 + 4 : dir8).Dir8ToRad());
                }

                return result;
            }

            private Vector2 SafePocket(int group, float inset)
            {
                // 两条平行于地火线并向内偏移的直线相交，交点用作假队员走位。
                var first = _lines[2 * group];
                var second = _lines[2 * group + 1];
                var a = Vector2.Dot(first.Position - Center, first.Normal) - inset;
                var b = Vector2.Dot(second.Position - Center, second.Normal) - inset;
                var determinant = first.Normal.X * second.Normal.Y - first.Normal.Y * second.Normal.X;
                return Center + new Vector2(a * second.Normal.Y - b * first.Normal.Y,
                    b * first.Normal.X - a * second.Normal.X) / determinant;
            }
        }
    }

}
