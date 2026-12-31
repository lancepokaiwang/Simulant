using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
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

namespace Simulant.Content.M12S.Presets
{
    /// <summary>繁中服分支：細胞附身・晚期（三運，四塊平台與蛇頭死刑）。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class DoorLate : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Late;
        public override string Name => "門神 4 細胞附身・晚期";
        public override string Description => "每人身上的觸手指著一個固定的方位，最後會朝那個方向丟出一座塔（東西飛 30 公尺、南北飛 20 公尺）。\n\n" +
            "・先站到「觸手指向場中」的那一塊正點：觸手朝南站北邊、朝北站南邊、朝東站西邊、朝西站東邊。\n" +
            "・地上出現五對蛇的黃圈。左上角有黃圈＝正點安全，留在原地；沒有＝斜點安全，順時針移到下一塊。\n" +
            "・地板碎掉後只剩四塊平台，每塊一位坦補、一位輸出站對角，錯開分散；對面飛來的塔剛好落在腳下，每人踩一座。\n" +
            "・地板恢復一部分，正點安全時變成十字、斜點安全時變成 X。兩個蛇頭各朝最近的人噴死刑：MT 引西邊、ST 引東邊。\n" +
            "・死刑之後，每個蛇頭再打最遠的三人；坦克進場中，其他人往外散開。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Platform), "安全的平台", "正點（之後是十字場地）", "斜點（之後是 X 場地）"),
            Branch(nameof(MySide), "我的觸手方位", "北", "東", "南", "西")
        };

        [SimOption] public int Platform { get; set; }
        [SimOption] public int MySide { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.CardinalSafe = Fix(Platform, Rolled.CardinalSafe);
            FixOwn(MySide, Self < 4 ? Rolled.SupportSide : Rolled.DpsSide, Self % 4);
        }

        private bool Cardinal => Rolled.CardinalSafe;
        private readonly Vector2?[] _landing = new Vector2?[8];
        private int _towersMissed;

        private const ushort Grounded = 4772;
        private int SideOf(int slot) => slot < 4 ? Rolled.SupportSide[slot] : Rolled.DpsSide[slot - 4];

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(DoorSchedule.LateCast), () => BossCast(48831), "細胞附身・晚期讀條");
            var status = T(DoorSchedule.LateStatus);
            timeline.At(status, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.ToArray())
                {
                    Scene.Party[slot].SetStatus(4764, 10, 0, Boss);
                    Scene.Party[slot].SetStatus(3558, 11.55f, (ushort)(1078 + SideOf(slot)), Boss);
                }
                MoveAll(slot => Spot(DoorData.PlatformSpot(true, slot < 4, SideOf(slot)), 0.12f), (status + 1, status + 5), T(DoorSchedule.QuakeHit) + 0.1);
            }, "附加觸手方位");
            timeline.At(T(DoorSchedule.LateSnakes), () =>
            {
                if (Finished)
                    return;
                Boss.SetTargetable(false);
                BossCast(48649);
            }, "首領潛入地下");
            timeline.At(T(213.2), () =>
            {
                if (!Finished)
                    Boss.SetStatus(BossPose, 21, 1095, Boss);
            }, "首領姿勢");
            AddSnakes(timeline);
            AddQuake(timeline);
            AddTowers(timeline);
            AddHeads(timeline);
        }

        private void AddSnakes(SimTimeline timeline)
        {
            var snakes = DoorData.FloorSnakes(Cardinal);
            int common = 0, other = Cardinal ? 3 : 7;
            for (var i = 0; i < snakes.Length; i++)
            {
                var (from, to, shared) = snakes[i];
                var index = shared ? common++ : other++;
                var action = Define(shared ? 46240u : Cardinal ? 46241u : 46242u, ActionArea.Circle(2));
                var heading = HeadingOf(from, to);
                var cast = T(DoorSchedule.LateSnakes) + i * 0.3;
                SimActor landing = null;
                timeline.At(cast, () =>
                {
                    if (Finished)
                        return;
                    var snake = Scene.Snakes[index];
                    Teleport(snake, from, heading);
                    snake.EnableDraw();
                    snake.BeginCastUntargeted(action, new Vector3(from, 0), (float)heading);
                    Warn(from, 2, cast + 3.1);
                    Warn(to, 2, cast + 3.6);
                    landing = Helper(to);
                    landing.BeginCastUntargeted(Define(46243, ActionArea.Circle(2)), new Vector3(to, 0));
                }, $"盛大登場第 {i + 1} 條蛇");
                // 碰到的後果攻略寫擊退加傷害降低，擊退距離沒有資料，只給傷害降低。
                timeline.At(cast + 2.95, () => PunishStruck("盛大登場", Finished ? Array.Empty<int>() : Hop(action, from, Scene.Snakes[index])), "蛇跳起");
                timeline.At(cast + 3.45, () =>
                {
                    if (!Finished)
                        PunishStruck("盛大登場", Burst(46243, to, 2, landing));
                }, "蛇落下");
                // 蛇留到震場開始時才一起離場〔FF Logs〕。
                timeline.At(T(DoorSchedule.QuakeCast) + 0.05, () => Gesture(Scene.Snakes[index], shared ? 46447u : Cardinal ? 46448u : 46449u), "蛇離場");
                timeline.At(T(DoorSchedule.QuakeHit) + 0.5, () => Scene.Snakes[index].Conceal(), "蛇消失");
            }
            if (!Cardinal)
                timeline.At(T(DoorSchedule.LateSnakes) + 1.2, () => MoveAll(slot => Spot(DoorData.PlatformSpot(false, slot < 4, SideOf(slot)), 0.12f),
                    (T(DoorSchedule.LateSnakes) + 3, T(DoorSchedule.QuakeCast) - 0.6), T(DoorSchedule.LateBind) + 0.1, urgent: true), "順時針移到斜點平台");
            else
                timeline.At(T(DoorSchedule.QuakeHit) + 0.15, () => MoveAll(slot => Spot(DoorData.PlatformSpot(true, slot < 4, SideOf(slot)), 0.12f),
                    (T(DoorSchedule.QuakeHit) + 0.2, T(DoorSchedule.LateBind) - 0.1), T(DoorSchedule.LateBind) + 0.1, urgent: true), "留在正點平台");
        }

        private int[] Hop(ActionDef action, Vector2 from, SimActor snake) => Burst(action.Id, from, 2, snake);

        private void AddQuake(SimTimeline timeline)
        {
            double cast = T(DoorSchedule.QuakeCast), hit = T(DoorSchedule.QuakeHit);
            timeline.At(cast, () => BossGesture(48650), "震場");
            foreach (var group in (Cardinal ? DoorData.CardinalQuakes : DoorData.DiagonalQuakes).GroupBy(item => item.Width))
            {
                var width = group.Key;
                var spots = group.Select(item => (item.Origin, 0d)).ToArray();
                // 被打掉的地板會消失，站在上面的人就摔下去〔推論〕。
                AddAreas(timeline, "震場", hit, 1, Define(width == 20 ? 46244u : width == 15 ? 46245u : 46246u, ActionArea.Rectangle(10, width)), () => spots,
                    (spot, origin, heading) => InBeam(spot, origin, heading, 10, width), HitPenalty.Death);
            }
            timeline.At(hit + 0.05, () => ChangeArena(Cardinal ? DoorArena.CardinalPlatforms : DoorArena.DiagonalPlatforms), "只剩四塊平台");
            // 震場前先給一個無法跳躍的減益，約 4 秒後消失〔FF Logs〕〔遊戲資料〕。
            timeline.At(T(DoorSchedule.LateBind) - 1.03, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.ToArray())
                    Scene.Party[slot].SetStatus(Grounded, 0, 0, Boss);
            }, "無法跳躍");
            timeline.At(T(DoorSchedule.LateBind) + 2.94, () =>
            {
                foreach (var slot in AliveSlots.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(Grounded))).ToArray())
                    Scene.Party[slot].RemoveStatus(Grounded, Boss);
            }, "無法跳躍解除");
            timeline.At(T(DoorSchedule.LateBind), () =>
            {
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.ToArray())
                {
                    Scene.Party[slot].SetStatus(BindStatus, 3, 0, Boss);
                    var spot = Scene.Party[slot].Pos;
                    Move(slot, Spot(spot, 0.05f), (Now, Now + 0.5), T(DoorSchedule.HeadsAppear) + 0.05, urgent: true); // 蛇頭出現才換位；提早放開，坦克會去貼首領而踩到還沒恢復的洞。
                }
            }, "止步");
        }

        private void AddTowers(SimTimeline timeline)
        {
            double burst = T(DoorSchedule.LateBurst), hit = T(DoorSchedule.LateTower);
            var casters = new SimActor[8];
            timeline.At(hit - 1.8, () =>
            {
                Array.Clear(_landing, 0, 8);
                if (Finished)
                    return;
                foreach (var slot in AliveSlots.ToArray())
                {
                    var landing = Scene.Party[slot].JudgementPosition + DoorData.Launch[SideOf(slot)];
                    _landing[slot] = landing;
                    // 每個落點同時有一個大圈的演出〔FF Logs〕。
                    Helper(landing).Cast(Silent(46257));
                    casters[slot] = Helper(landing);
                    casters[slot].BeginCastUntargeted(Define(47395, ActionArea.Circle(DoorData.TowerRadius)), new Vector3(landing, 0));
                }
            }, "細胞飛散");
            timeline.At(burst, () =>
            {
                if (!Finished)
                    Protean("細胞爆炸", AliveSlots.ToArray().Select(slot => (slot, BurstOn(46256, slot, DoorData.LateRadius))));
            }, "錯位分散判定");
            timeline.At(hit, () =>
            {
                _towersMissed = 0;
                if (Finished)
                    return;
                var occupants = Enumerable.Range(0, _landing.Length).Where(slot => _landing[slot].HasValue)
                    .Select(slot => Burst(47395, _landing[slot].Value, DoorData.TowerRadius, casters[slot])).ToArray();
                _towersMissed = occupants.Count(hits => hits.Length == 0);
                PunishStruck("細胞飛散（塔）", occupants.Where(hits => hits.Length > 1).SelectMany(hits => hits), HitPenalty.DamageDown, "塔裡超過一個人");
            }, "塔判定");
            timeline.At(hit + 1.1, () =>
            {
                if (_towersMissed > 0)
                    PunishAll("細胞飛散（塔）", 46258, AliveSlots.Where(slot => !_landing.Any(spot => spot != null && Vector2.Distance(spot.Value, Scene.Party[slot].Pos) <= DoorData.TowerRadius)).ToArray(),
                        $"有 {_towersMissed} 座塔沒有人踩");
            }, "漏塔的全體爆炸");
        }

        private void AddHeads(SimTimeline timeline)
        {
            double appear = T(DoorSchedule.HeadsAppear), buster = T(DoorSchedule.SplitScourge), drops = T(DoorSchedule.VenomousScourge);
            timeline.At(T(DoorSchedule.PlatformsRestored), () => ChangeArena(Cardinal ? DoorArena.Cross : DoorArena.Saltire), "場地恢復一部分");
            timeline.At(appear, () =>
            {
                if (Finished)
                    return;
                Boss.SetTargetable(true);
                for (var i = 0; i < 2; i++)
                {
                    var head = Scene.Heads[i];
                    var place = DoorData.Head(Cardinal, i == 0);
                    Teleport(head, place, HeadingOf(place, DoorData.Center));
                    Reveal(head, 0x11D3);
                }
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, DoorData.BusterSpot(Cardinal, slot), 0.2f, (appear + 2, buster - 1.5), buster + 0.05);
            }, "蛇頭出現");
            timeline.At(buster - 1.1, () =>
            {
                foreach (var head in Scene.Heads)
                    if (!Finished)
                        head.ExecuteUntargeted(Plain(46247), hits: Array.Empty<SimActor>());
            }, "分裂災變演出");
            timeline.At(buster, () =>
            {
                if (Finished)
                    return;
                var struck = new List<int>();
                for (var i = 0; i < 2; i++)
                {
                    var place = DoorData.Head(Cardinal, i == 0);
                    var target = ByDistance(AliveSlots, place).FirstOrDefault();
                    if (!IsAlive(target))
                        continue;
                    var heading = HeadingOf(place, Scene.Party[target].JudgementPosition);
                    Scene.Heads[i].FaceNetwork((float)heading);
                    struck.AddRange(Beam(46251, place, heading, 60, 10));
                }
                PunishStruck("分裂災變", struck.Where(slot => slot > 1), HitPenalty.Death, "坦克以外的人吃到死刑");
                PunishStruck("分裂災變", struck.Where(slot => slot < 2).GroupBy(slot => slot).Where(group => group.Count() > 1 && !Invulnerable(group.Key)).Select(group => group.Key),
                    HitPenalty.Death, "一個人吃到兩發死刑");
            }, "分裂災變判定");
            timeline.At(buster + 0.1, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, DoorData.DropSpot(Cardinal, slot), 0.15f, (buster + 0.8, drops - 0.7), drops + 0.05);
            }, "滴液災變站位");
            timeline.At(drops, () =>
            {
                if (Finished)
                    return;
                // 每個蛇頭打最遠的三人〔攻略〕〔cactbot〕。
                var shots = new[] { true, false }.SelectMany(west => ByDistance(AliveSlots, DoorData.Head(Cardinal, west)).Reverse().Take(3)).ToArray();
                Protean("滴液災變", shots.Select(target => (target, BurstOn(46248, target, DoorData.PuddleRadius))));
            }, "滴液災變判定");
            timeline.At(drops + 0.15, () =>
            {
                // 場地還有洞，集合在場中等下一個機制，不要自己走動。
                for (var slot = 0; slot < 8; slot++)
                    Go(slot, DoorData.Center + new Vector2((slot % 4 - 1.5f) * 2, slot < 4 ? -1.5f : 1.5f), 0.4f, (drops + 1, drops + 4), T(DoorSchedule.EndOf(Section)) + 7.8);
            }, "回場中");
            timeline.At(drops + 1.1, () =>
            {
                BossGesture(46201);
                foreach (var head in Scene.Heads)
                    head.Conceal();
            }, "蛇頭收走");
        }
    }
}
