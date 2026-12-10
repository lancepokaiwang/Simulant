using Simulant.Content.U7b.Abilities;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52癫狂交响曲 : U7bPreset
    {
        public override string Name => "P5-2 癲狂交響曲";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            PlayerOption(),
            SpreadOption(),
            new CheckBoxOption(nameof(SecondOrchestra), "練習第二次癲狂（MT 開無敵）", false)
        };

        internal static ComboBoxOption<OrchestraSpread> SpreadOption()
            => new ComboBoxOption<OrchestraSpread>(nameof(Spread), "八方站位",
                OrchestraSpread.Eden, new Map<OrchestraSpread>
                {
                    [OrchestraSpread.Eden] = "絕伊甸 P1 霧龍站位（正八方）",
                    [OrchestraSpread.Omega] = "絕歐米茄 P1 分散站位（斜八方）"
                });

        [SimOption] public OrchestraSpread Spread { get; set; }
        [SimOption] public bool SecondOrchestra { get; set; }

        protected override int InitialMainTank => SecondOrchestra ? 1 : 0;
        protected override Vector2 InitialPartyPosition(int slot) => Round.Position(Spread, slot);

        public P52癫狂交响曲() : base(5)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new Round(this, 0, Spread, InitialMainTank).Build();
            魔击.Add(timeline, this, SecondOrchestra ? new[] { 17.16, 20.29, 23.42 } : new[] { 17.16, 20.29 },
                SecondOrchestra ? 0 : 1, invulnerableTank: true);
            Finish(timeline, SecondOrchestra ? 25 : 22);
            return timeline;
        }

        internal sealed class Round
        {
            private static readonly int[] EdenDirections = { 0, 14, 4, 8, 6, 10, 2, 12 };
            private static readonly int[] OmegaDirections = { 1, 15, 5, 11, 7, 9, 3, 13 };

            private readonly U7bPreset _fight;
            private readonly double _offset;
            private readonly OrchestraSpread _spread;
            private readonly int _opener;

            internal Round(U7bPreset fight, double offset, OrchestraSpread spread, int opener)
            {
                _fight = fight;
                _offset = offset;
                _spread = spread;
                _opener = opener;
            }

            internal SimTimeline Build()
            {
                var timeline = new SimTimeline();
                var firstHoly = AllSlots.Skip(2).OrderBy(_ => _fight.Random.Next()).Take(3).ToArray();
                var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
                var flare = _opener;
                var holy = 1 - _opener;
                var tankSide = Vector2.Normalize(Direction(_spread, 0) + Direction(_spread, 1));
                var tankStack = Center + tankSide * 11.5f;
                var edge = Center + tankSide * 18.7f;
                var crowd = Center - tankSide * 12.0f;
                timeline.At(0, () =>
                {
                    _fight.CastBoss(ActionId.癫狂交响曲_读条, 4.7f);
                    _fight.Arena.PlayKefkaVoice(19496, 8206501);
                    for (var slot = 0; slot < 8; slot++)
                        _fight.Move(slot, Position(_spread, slot), _offset + 5.55, _offset + 5.95);
                }, "癲狂交響曲讀條與八方分散");
                timeline.At(4.99, () => _fight.BossEffect(ActionId.癫狂交响曲_读条), "癲狂交響曲起手");
                timeline.At(5.89, () =>
                {
                    var enmity = _fight.Arena.EntityManager.GetPartyEnmityOrder(_fight.Boss);
                    if (enmity.Length >= 2)
                    {
                        flare = _fight.Arena.Party.IndexOf(enmity[0]);
                        holy = _fight.Arena.Party.IndexOf(enmity[1]);
                    }
                    var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
                    _fight.Resolve(new[] { flare, holy }.Concat(firstHoly).Select((slot, index) =>
                        _fight.Targeted(snapshot, slot < 2 ? "癲狂交響曲／核爆點名" : "癲狂交響曲／第一輪神聖",
                            slot == flare || slot == holy ? ActionId.核爆 : ActionId.神圣, index, slot, new[] { slot },
                            after: result => ApplyMagicVulnerability(result, index, slot == flare || slot == holy ? 2.5f : 12f))));
                }, "核爆與三人神聖分散結算");
                timeline.At(6.04, () =>
                {
                    for (var slot = 0; slot < 8; slot++)
                    {
                        // 相邻引导者相差 45 度，两人的取样区都必须避开对方半径 5 米的神圣。
                        var point = slot < 2 ? tankStack : Center + Direction(_spread, slot) * (firstHoly.Contains(slot) ? 14.5f : 7.5f);
                        _fight.Move(slot, point, _offset + 8.88, _offset + 9.12, urgent: true);
                    }
                }, "雙坦集合，首輪神聖後退，另一組三人引導");
                timeline.At(6.49, () =>
                {
                    _fight.Arena.Party[flare].SetStatus(StatusId.顺手加个核爆, 6, 0, _fight.Boss);
                    _fight.Arena.Party[holy].SetStatus(StatusId.顺手加个神圣, 6, 0, _fight.Boss);
                }, "施加順手加個核爆與神聖");
                timeline.At(8.16, () => _fight.BossEffect(ActionId.癫狂交响曲_起手), "癲狂交響曲追加演出");
                timeline.At(9.06, () =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
                    var closest = snapshot.Nearest(_fight.Boss.Pos, 3).Select(member => member.Slot).ToArray();
                    var mechanics = new List<SimMechanic>
                    {
                        _fight.Targeted(snapshot, "癲狂交響曲／混沌核爆", ActionId.混沌核爆_分摊, 3, flare, 魔击.Tanks)
                    };
                    mechanics.AddRange(closest.Select((slot, index) =>
                        _fight.Targeted(snapshot, "癲狂交響曲／第二輪神聖", ActionId.神圣, index, slot, new[] { slot },
                            after: result => ApplyMagicVulnerability(result, index, 12))));
                    _fight.Resolve(mechanics);
                    if (!closest.OrderBy(slot => slot).SequenceEqual(secondHoly.OrderBy(slot => slot)))
                    {
                        var error = MechanicError.Fixed("癲狂交響曲／第二輪神聖引導", secondHoly, closest,
                            "實際目標是離凱夫卡最近的三人，首輪吃過神聖的隊員應後退。");
                        _fight.Report(error);
                        throw new SimMechanicFailedException("癲狂交響曲／第二輪神聖引導", null, true);
                    }
                }, "混沌核爆與最近三人神聖結算");
                timeline.At(9.15, () =>
                {
                    // 宝宝椅按神圣坦接一仇、开无敌单吃，核爆坦独自往场边处理。
                    if (holy != _fight.LocalSlot)
                        _fight.Arena.EntityManager.UsePartyEnmityAction(_fight.Arena.Party[holy], provoke: true, target: _fight.Boss);
                    _fight.Move(flare, edge, _offset + 12.20, _offset + 12.7, urgent: true);
                    _fight.Move(holy, tankStack - tankSide * 3.5f, _offset + 12.20, _offset + 12.7, urgent: true);
                    for (var slot = 2; slot < 8; slot++)
                        _fight.Move(slot, crowd, _offset + 12.20, _offset + 12.7, 0.4f, urgent: true);
                }, "核爆坦去場邊，神聖坦接仇恨，大團遠離核爆");
                timeline.At(11.25, () =>
                {
                    if (holy != _fight.LocalSlot)
                        _fight.Arena.EntityManager.UseInvulnerability(_fight.Arena.Party[holy]);
                }, "模擬神聖坦開無敵");
                timeline.At(12.56, () =>
                {
                    var snapshot = PartySnapshot.Capture(_fight.Arena.Party);
                    var protectedTank = _fight.Arena.Party[holy].JudgementInvulnerable;
                    var flareExpected = protectedTank && snapshot.InArea(ActionArea.FromAction(ActionId.核爆扩散),
                        snapshot.Get(flare).Position).Any(member => member.Slot == holy) ? new[] { flare, holy } : new[] { flare };
                    var holyExpected = protectedTank ? new[] { holy } : firstHoly.Concat(new[] { holy }).ToArray();
                    _fight.Resolve(new[]
                    {
                        _fight.Targeted(snapshot, "癲狂交響曲／核爆擴散", ActionId.核爆扩散, 0, flare, flareExpected),
                        _fight.Targeted(snapshot, "癲狂交響曲／混沌神聖", ActionId.混沌神圣_分摊, 1, holy, holyExpected)
                    });
                    _fight.Arena.Party[flare].RemoveStatus(StatusId.顺手加个核爆);
                    _fight.Arena.Party[holy].RemoveStatus(StatusId.顺手加个神圣);

                    var top = _fight.Arena.EntityManager.GetPartyEnmityOrder(_fight.Boss).FirstOrDefault();
                    if (top != _fight.Arena.Party[holy])
                    {
                        var actual = _fight.Arena.Party.IndexOf(top);
                        var error = MechanicError.Bait("癲狂交響曲／交換一仇", new[] { holy }, actual < 0 ? Array.Empty<int>() : new[] { actual },
                            holy, actual < 0 ? (int?)null : actual, reason: "神聖坦應在核爆擴散前接走一仇。");
                        _fight.Report(error);
                        throw new SimMechanicFailedException("癲狂交響曲／交換一仇", null, true);
                    }
                }, "核爆擴散、神聖分攤與一仇檢查");
                return timeline;
            }

            private static Vector2 Direction(OrchestraSpread spread, int slot)
                => NorthVector(-(spread == OrchestraSpread.Eden ? EdenDirections : OmegaDirections)[slot] * Math.PI / 8);

            internal static Vector2 Position(OrchestraSpread spread, int slot)
                => Center + Direction(spread, slot) * (slot < 2 ? 9 : 8.5f);

            private void ApplyMagicVulnerability(MechanicResult result, int source, float duration)
            {
                foreach (var player in result.Participants)
                {
                    player.Actor.RemoveStatus(StatusId.魔法受伤加重);
                    player.Actor.SetStatus(StatusId.魔法受伤加重, duration, 0, _fight.Helpers[source]);
                }
            }
        }
    }

    internal enum OrchestraSpread
    {
        Eden,
        Omega
    }
}
