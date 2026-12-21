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
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7b.Presets
{
    [PhaseSelectionOrder(5.2)]
    internal sealed class P52癫狂交响曲 : U7bPreset
    {
        public override string Name => "P5-2 癲狂交響曲";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<OrchestraSpread>(nameof(Spread), "八方站位",
                OrchestraSpread.Eden, new Map<OrchestraSpread>
                {
                    [OrchestraSpread.Eden] = "絕 光暗未來殲滅戰 P1 霧龍站位（正八方）",
                    [OrchestraSpread.Omega] = "絕 歐米茄驗證戰 P1 分散站位（斜八方）"
                }),
            new CheckBoxOption(nameof(SecondOrchestra), "練習第二次癲狂（MT 開無敵）", false)
        };

        [SimOption] public OrchestraSpread Spread { get; set; }
        [SimOption] public bool SecondOrchestra { get; set; }

        protected override int InitialMainTank => SecondOrchestra ? 1 : 0;
        protected override Vector2 InitialPartyPosition(int slot) => Position(Spread, slot);

        public P52癫狂交响曲() : base(5)
        {
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = BuildRound(this, 0, Spread, InitialMainTank);
            魔击.Add(timeline, this, SecondOrchestra ? new[] { 17.16, 20.29, 23.42 } : new[] { 17.16, 20.29 },
                SecondOrchestra ? 0 : 1, invulnerableTank: true);
            Finish(timeline, SecondOrchestra ? 25 : 22);
            return timeline;
        }

        private static readonly int[] EdenDirs16 = { 0, 14, 4, 8, 6, 10, 2, 12 };
        private static readonly int[] OmegaDirs16 = { 1, 15, 5, 11, 7, 9, 3, 13 };

        internal static SimTimeline BuildRound(U7bPreset preset, double offset, OrchestraSpread spread, int opener)
        {
            var scene = preset.Scene;
            var timeline = new SimTimeline();
            var firstHoly = AllSlots.Skip(2).OrderBy(_ => preset.Random.Next()).Take(3).ToArray();
            var secondHoly = AllSlots.Skip(2).Except(firstHoly).ToArray();
            var flare = opener;
            var holy = 1 - opener;
            var tankSide = Vector2.Normalize(SpreadOffset(spread, 0, 1) + SpreadOffset(spread, 1, 1));
            var tankStack = Center + tankSide * 11.5f;
            var edge = Center + tankSide * 18.7f;
            var crowd = Center - tankSide * 12.0f;
            timeline.At(0, () =>
            {
                scene.CastKefka(ActionId.癫狂交响曲_读条, 4.7f);
                scene.PlayKefkaVoice(19496, 8206501);
                for (var slot = 0; slot < 8; slot++)
                    preset.Move(slot, Position(spread, slot), offset + 5.55, offset + 5.95);
            }, "癲狂交響曲讀條與八方分散");
            timeline.At(4.99, () => scene.PlayKefkaEffect(ActionId.癫狂交响曲_读条), "癲狂交響曲起手");
            timeline.At(5.89, () =>
            {
                var enmity = scene.Kefka.GetPartyEnmityOrder();
                if (enmity.Length >= 2)
                {
                    flare = scene.Party.IndexOf(enmity[0]);
                    holy = scene.Party.IndexOf(enmity[1]);
                }
                var snapshot = PartySnapshot.Capture(scene.Party);
                scene.Resolve(new[] { flare, holy }.Concat(firstHoly).Select((slot, index) =>
                    preset.Targeted(snapshot, slot < 2 ? "癲狂交響曲／核爆點名" : "癲狂交響曲／第一輪神聖",
                        slot == flare || slot == holy ? ActionId.核爆 : ActionId.神圣, index, slot, new[] { slot },
                        after: result => ApplyMagicVulnerability(result, scene.Helpers[index], slot == flare || slot == holy ? 2.5f : 12f))));
            }, "核爆與三人神聖分散結算");
            timeline.At(6.04, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    // 相邻引导者相差 45 度，两人的取样区都必须避开对方半径 5 米的神圣。
                    var point = slot < 2 ? tankStack : Center + SpreadOffset(spread, slot, firstHoly.Contains(slot) ? 14.5 : 7.5);
                    preset.Move(slot, point, offset + 8.88, offset + 9.12, urgent: true);
                }
            }, "雙坦集合，首輪神聖後退，另一組三人引導");
            timeline.At(6.49, () =>
            {
                scene.Party[flare].SetStatus(StatusId.顺手加个核爆, 6, 0, scene.Kefka);
                scene.Party[holy].SetStatus(StatusId.顺手加个神圣, 6, 0, scene.Kefka);
            }, "施加順手加個核爆與神聖");
            timeline.At(8.16, () => scene.PlayKefkaEffect(ActionId.癫狂交响曲_起手), "癲狂交響曲追加演出");
            timeline.At(9.06, () =>
            {
                var snapshot = PartySnapshot.Capture(scene.Party);
                var closest = snapshot.Nearest(scene.Kefka.Pos, 3).Select(member => member.Slot).ToArray();
                var mechanics = new List<SimMechanic>
                {
                    preset.Targeted(snapshot, "癲狂交響曲／混沌核爆", ActionId.混沌核爆_分摊, 3, flare, 魔击.Tanks)
                };
                mechanics.AddRange(closest.Select((slot, index) =>
                    preset.Targeted(snapshot, "癲狂交響曲／第二輪神聖", ActionId.神圣, index, slot, new[] { slot },
                        after: result => ApplyMagicVulnerability(result, scene.Helpers[index], 12))));
                scene.Resolve(mechanics);
                if (!closest.OrderBy(slot => slot).SequenceEqual(secondHoly.OrderBy(slot => slot)))
                {
                    var error = MechanicError.Fixed("癲狂交響曲／第二輪神聖引導", secondHoly, closest,
                        "實際目標是離凱夫卡最近的三人，首輪吃過神聖的隊員應後退。");
                    preset.Report(error);
                    throw new SimMechanicFailedException("癲狂交響曲／第二輪神聖引導", null, true);
                }
            }, "混沌核爆與最近三人神聖結算");
            timeline.At(9.15, () =>
            {
                // 神圣坦接一仇并开无敌单吃神圣，核爆坦独自去场边。
                if (preset.IsSimulated(holy))
                    scene.Party[holy].Provoke(scene.Kefka);
                preset.Move(flare, edge, offset + 12.20, offset + 12.7, urgent: true);
                preset.Move(holy, tankStack - tankSide * 3.5f, offset + 12.20, offset + 12.7, urgent: true);
                for (var slot = 2; slot < 8; slot++)
                    preset.Move(slot, crowd, offset + 12.20, offset + 12.7, 0.4f, urgent: true);
            }, "核爆坦去場邊，神聖坦接仇恨，大團遠離核爆");
            timeline.At(11.25, () =>
            {
                if (preset.IsSimulated(holy))
                    scene.Party[holy].UseInvulnerability();
            }, "模擬神聖坦開無敵");
            timeline.At(12.56, () =>
            {
                var snapshot = PartySnapshot.Capture(scene.Party);
                var protectedTank = scene.Party[holy].JudgementInvulnerable;
                var flareExpected = protectedTank && snapshot.InArea(ActionArea.FromAction(ActionId.核爆扩散),
                    snapshot.Get(flare).Position).Any(member => member.Slot == holy) ? new[] { flare, holy } : new[] { flare };
                var holyExpected = protectedTank ? new[] { holy } : firstHoly.Concat(new[] { holy }).ToArray();
                scene.Resolve(new[]
                {
                    preset.Targeted(snapshot, "癲狂交響曲／核爆擴散", ActionId.核爆扩散, 0, flare, flareExpected),
                    preset.Targeted(snapshot, "癲狂交響曲／混沌神聖", ActionId.混沌神圣_分摊, 1, holy, holyExpected)
                });
                scene.Party[flare].RemoveStatus(StatusId.顺手加个核爆);
                scene.Party[holy].RemoveStatus(StatusId.顺手加个神圣);

                var top = scene.Kefka.GetPartyEnmityOrder().FirstOrDefault();
                if (top != scene.Party[holy])
                {
                    var actual = scene.Party.IndexOf(top);
                    var error = MechanicError.Bait("癲狂交響曲／交換一仇", new[] { holy }, actual < 0 ? Array.Empty<int>() : new[] { actual },
                        holy, actual < 0 ? (int?)null : actual, reason: "神聖坦應在核爆擴散前接走一仇。");
                    preset.Report(error);
                    throw new SimMechanicFailedException("癲狂交響曲／交換一仇", null, true);
                }
            }, "核爆擴散、神聖分攤與一仇檢查");
            return timeline;
        }

        private static Vector2 SpreadOffset(OrchestraSpread spread, int slot, double radius)
            => PolarDir16(radius, (spread == OrchestraSpread.Eden ? EdenDirs16 : OmegaDirs16)[slot]);

        private static Vector2 Position(OrchestraSpread spread, int slot)
            => Center + SpreadOffset(spread, slot, slot < 2 ? 9 : 8.5);

        private static void ApplyMagicVulnerability(MechanicResult result, SimActor source, float duration)
        {
            foreach (var player in result.Participants)
            {
                player.Actor.RemoveStatus(StatusId.魔法受伤加重);
                player.Actor.SetStatus(StatusId.魔法受伤加重, duration, 0, source);
            }
        }
    }

    internal enum OrchestraSpread
    {
        Eden,
        Omega
    }
}
