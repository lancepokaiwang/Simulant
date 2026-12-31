using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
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

namespace Simulant.Content.M11S.Presets
{
    /// <summary>繁中服分支：絕命分斷擊、兩輪王者隕石、重隕石與登天碎地。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class M11SFlatliner : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Flatliner;
        public override string Name => "7 王者隕石";
        public override string Description => "場地中間消失，剩下東西兩塊平台。\n\n" +
            "絕命分斷擊：從場中擊退 15 公尺，無法用防擊退擋。MT 組飛西邊、ST 組飛東邊。\n" +
            "塔：每座剛好兩人，踩完從塔心擊退 23 公尺。坦克與補師踩北邊、輸出踩南邊。\n" +
            "・只有「對岸的魔法陣連到我」的人留在原平台：站塔心靠場地中央那一側的南北方向，往另一座塔飛。\n" +
            "・其他人（同岸連線或沒有連線）都飛對岸：站塔心靠場中的東西方向。\n" +
            "三圈腳下黃圈沿平台內側往南北兩端走。沒連線的人站離首領最近的四個位置引導直線，連線的人往魔法陣的反方向走，拉到最長。\n" +
            "南北向的直線會打在每塊平台的同一半，要站另一半。\n" +
            "第二輪相同：沒連過線的四人換成連線，依剛才所在的南北位置踩塔。\n" +
            "重隕石：兩邊各四人靠內側分攤五下。\n" +
            "登天碎地：首領面向的平台會毀掉，在那邊的人靠第三輪塔飛到對岸，其他人留下，之後跑到剩下那塊平台的安全角。\n" +
            "恢復方形場地時，最外側會消失，要先回到場內。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(MyTether), "我的連線", "第一輪", "第二輪"),
            Branch(nameof(Sources1), "第一輪魔法陣", "西邊的在外側、東邊的在內側", "西邊的在內側、東邊的在外側"),
            Branch(nameof(Sources2), "第二輪魔法陣", "西邊的在外側、東邊的在內側", "西邊的在內側、東邊的在外側"),
            Branch(nameof(Rain), "第一輪直線（第二輪相反）", "打兩塊平台的西半", "打兩塊平台的東半"),
            Branch(nameof(Destroyed), "登天碎地毀掉哪一邊", "西邊的平台", "東邊的平台"),
            Branch(nameof(SafeCorner), "登天碎地的安全角", "北邊", "南邊")
        };

        [SimOption] public int MyTether { get; set; }
        [SimOption] public int Sources1 { get; set; }
        [SimOption] public int Sources2 { get; set; }
        [SimOption] public int Rain { get; set; }
        [SimOption] public int Destroyed { get; set; }
        [SimOption] public int SafeCorner { get; set; }

        private readonly bool[] _tethered = new bool[8], _wasTethered = new bool[8];
        /// <summary>連到這個人的魔法陣，沒有連線是 -1。0、1 在西側，2、3 在東側。</summary>
        private readonly int[] _source = Enumerable.Repeat(-1, 8).ToArray();
        private readonly bool[] _north = new bool[8];
        private Vector2[] _sources = new Vector2[4];
        private int[] _breath = Array.Empty<int>();

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.SourceOuterWest[0] = Fix(Sources1, Rolled.SourceOuterWest[0]);
            Rolled.SourceOuterWest[1] = Fix(Sources2, Rolled.SourceOuterWest[1]);
            Rolled.RainWestFirst = Fix(Rain, Rolled.RainWestFirst);
            Rolled.DestroyWest = Fix(Destroyed, Rolled.DestroyWest);
            Rolled.SafeNorth = Fix(SafeCorner, Rolled.SafeNorth);
            for (var slot = 0; slot < 8; slot++)
            {
                _tethered[slot] = _wasTethered[slot] = false;
                _source[slot] = -1;
                _north[slot] = slot < 4;
            }
        }

        private bool West(int slot) => Scene.Party[slot].Pos.X < 100;
        /// <summary>連線規則：對岸的魔法陣連到我才留下。</summary>
        private bool Flies(int slot) => _source[slot] < 0 || _source[slot] < 2 == West(slot);

        protected override void Build(SimTimeline timeline)
        {
            AddSplit(timeline);
            for (var round = 0; round < 2; round++)
                AddMajestic(timeline, round);
            AddMassive(timeline);
            AddAvalanche(timeline);
        }

        private void AddSplit(SimTimeline timeline)
        {
            double cast = T(M11SSchedule.FlatlinerCast), hit = T(M11SSchedule.FlatlinerHit);
            timeline.At(cast, () =>
            {
                BossCast(46143);
                Effect(0x00, 0x4000, 0x4000);
                MoveAll(slot => Spot(new Vector2(slot % 2 == 0 ? 97 : 103, 100 + (slot / 2 - 1.5f) * 0.5f), 0.15f), (cast + 2.5, hit - 1.2), hit + 0.1);
            }, "絕命分斷擊讀條");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                Raidwide(47760);
                MarkAirborne(AliveSlots.ToArray(), 1.8);
                SimKnockback.Resolve(Scheduler, AliveParty, KnockbackEffect.Radial(Scene.Center, MeteorData.FlatlinerKnockback, 0.8f), ignoreImmunity: true, name: "絕命分斷擊擊退");
                PlaceBoss(Scene.Center, Boss.Heading);
                FaceTank();
                ChangeArena(M11SArena.Split);
            }, "絕命分斷擊把場地切成兩半");
            AddWait(timeline, hit + 0.85, T(M11SSchedule.TowerCast[0]) + 0.1);
            timeline.At(T(M11SSchedule.MajesticCast), () => BossCast(46144), "王者隕石讀條");
        }

        /// <summary>平台之間沒有地板，沒事的時候讓隊友停在自己的平台上，不要自己走到對面。</summary>
        private void AddWait(SimTimeline timeline, double from, double until)
            => timeline.At(from, () => MoveAll(slot => Spot(new Vector2(West(slot) ? 88 : 112, 100 + (Scene.Party[slot].Pos.Y < 100 ? -6 : 6)), 1.2f), (from + 1.5, from + 4), until), "在自己的平台等待");

        // ── 塔 ──
        private static readonly bool[] TowerWest = { true, true, false, false }, TowerNorth = { true, false, true, false };

        /// <summary>同一塊平台的人依南北位置分成兩半，北邊的兩人踩北塔。</summary>
        private void SplitNorthSouth()
        {
            foreach (var west in new[] { true, false })
            {
                var order = AliveSlots.Where(slot => West(slot) == west).OrderBy(slot => Scene.Party[slot].Pos.Y).ToArray();
                for (var i = 0; i < order.Length; i++)
                    _north[order[i]] = i < 2;
            }
        }

        private void AddTowers(SimTimeline timeline, double cast, double hit, Func<int, bool> flies, bool resort, bool move = true)
        {
            const float radius = MeteorData.TowerRadius;
            var action = Define(46148, ActionArea.Circle(radius));
            // 讓每座塔從讀條到結算都使用同一個施法者。
            var towerCasters = new SimActor[4];
            // 塔的圖案比讀條早 3 秒出現；塔上方的隕石（地圖效果 0x0A～0x0D）花 10.1 秒落下，三輪相同〔實戰影片〕。
            timeline.At(cast - 3, () =>
            {
                for (var tower = 0; tower < 4; tower++)
                    Effect(0x0E + tower, 0x2, 0x1);
            }, "塔的圖案出現");
            timeline.At(hit - 10.1, () =>
            {
                for (var tower = 0; tower < 4; tower++)
                    Effect(0x0A + tower, 0x2, 0x1);
            }, "塔上的隕石落下");
            timeline.At(hit + 0.6, () =>
            {
                for (var tower = 0; tower < 4; tower++)
                    Effect(0x0A + tower, 0x4, 0x4);
            }, "塔上的隕石消失");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                if (resort)
                    SplitNorthSouth();
                for (var tower = 0; tower < 4; tower++)
                {
                    var center = MeteorData.Tower(TowerWest[tower], TowerNorth[tower]);
                    towerCasters[tower] = Helper(center);
                    towerCasters[tower].BeginCastUntargeted(action, new Vector3(center, 0));
                }
                for (var slot = 0; move && slot < 8; slot++)
                    if (IsAlive(slot))
                        Move(slot, Spot(MeteorData.TowerStand(West(slot), _north[slot], flies(slot), !_tethered[slot]), 0.1f), (cast + 3, hit - 1.5), hit + 0.1);
                var shown = new[] { 0, 0, 0, 0 };
                // 塔上的人數標示：地圖效果 0x0E～0x11，0 人 0x100、1 人 0x20/0x10、2 人 0x80/0x40（場地檔案的動畫名稱）。
                Poll(0.2, () =>
                {
                    if (Finished || Now >= hit - 0.1)
                        return false;
                    for (var tower = 0; tower < 4; tower++)
                    {
                        var count = Math.Min(2, Inside(tower).Length);
                        if (count == shown[tower])
                            continue;
                        shown[tower] = count;
                        Effect(0x0E + tower, count == 0 ? (ushort)0x200 : count == 1 ? (ushort)0x20 : (ushort)0x80, count == 0 ? (ushort)0x100 : count == 1 ? (ushort)0x10 : (ushort)0x40);
                    }
                    return true;
                }, "塔的人數");
            }, "塔開始讀條");
            timeline.At(hit, () =>
            {
                for (var tower = 0; tower < 4; tower++)
                    Effect(0x0E + tower, 0x8, 0x4);
                if (Finished)
                    return;
                var missed = 0;
                var crowded = new List<int>();
                var inside = Enumerable.Range(0, 4).Select(Inside).ToArray();
                for (var tower = 0; tower < 4; tower++)
                {
                    var center = MeteorData.Tower(TowerWest[tower], TowerNorth[tower]);
                    var occupants = Burst(46148, center, radius, towerCasters[tower]);
                    if (occupants.Length < 2)
                        missed++;
                    else if (occupants.Length > 2)
                        crowded.AddRange(occupants);
                    MarkAirborne(occupants, 1.9);
                    SimKnockback.Resolve(Scheduler, occupants.Select(slot => Scene.Party[slot]).ToArray(), KnockbackEffect.Radial(center, MeteorData.TowerKnockback, 0.9f),
                        ignoreImmunity: true, name: "塔的擊退");
                }
                PunishStruck("爆炸（塔）", crowded, detail: "塔裡超過兩個人");
                if (missed > 0)
                    PunishAll("無減輕爆炸", 46149, AliveSlots.Except(inside.SelectMany(slots => slots)).ToArray(), "塔沒有踩滿兩個人");
            }, "塔判定");
            // 擊退落地後停在原地等下一個指令，不要自己跑向首領而走進平台中間的缺口。
            timeline.At(hit + 0.95, () => MoveAll(slot => Spot(new Vector2(Scene.Party[slot].Pos.X, Scene.Party[slot].Pos.Y), 0.1f), hit + 1.1, hit + 1.6), "落地後停住");
        }

        private int[] Inside(int tower)
        {
            var center = MeteorData.Tower(TowerWest[tower], TowerNorth[tower]);
            return Struck(position => Vector2.Distance(position, center) <= MeteorData.TowerRadius);
        }

        // ── 王者隕石 ──
        private void AddMajestic(SimTimeline timeline, int round)
        {
            var outerWest = Rolled.SourceOuterWest[round];
            var rainWest = round == 0 ? Rolled.RainWestFirst : !Rolled.RainWestFirst;
            double tether = T(M11SSchedule.MajesticTether[round]), mark = T(M11SSchedule.BreathMark[round]), hit = T(M11SSchedule.MajesticHit[round]);
            var rows = MeteorData.Sources(outerWest);
            int RowIndex(int source) => (source < 2 ? 0x1A : 0x1E) + (int)Math.Round((rows[source].Y - 85) / 10);
            var rain = rainWest ? new[] { 0x16, 0x18 } : new[] { 0x17, 0x19 };

            // 光圈和塔的圖案同時出現；只有雨的那兩個連成白線，連線的來源沒有〔實戰影片〕〔cactbot〕。
            timeline.At(tether - 0.95, () =>
            {
                for (var source = 0; source < 4; source++)
                    Effect(RowIndex(source), 0x2, 0x1);
                foreach (var index in rain)
                    Effect(index, 0x2, 0x1);
            }, $"第 {round + 1} 輪魔法陣出現");
            timeline.At(tether, () =>
            {
                if (Finished)
                    return;
                _sources = rows;
                ChooseTethers(round);
                foreach (var index in rain)
                    Effect(index, 0x20, 0x10);
                foreach (var slot in AliveSlots.Where(slot => _tethered[slot]).ToArray())
                {
                    var source = _source[slot];
                    var actor = Scene.Magnets[source];
                    Teleport(actor, rows[source], source < 2 ? Math.PI / 2 : -Math.PI / 2);
                    // 57 太短、249 夠長；變色的距離用〔BossMod〕的 48。
                    actor.EnableDraw();
                    actor.DynamicTetherTo(Scene.Party[slot], 57, 249, MeteorData.SafeTether);
                }
            }, $"第 {round + 1} 輪連線");
            AddTowers(timeline, T(M11SSchedule.TowerCast[round]), T(M11SSchedule.TowerHit[round]), Flies, round > 0);

            var gather = T(M11SSchedule.TowerHit[round]) + 1.3;
            timeline.At(gather, () =>
            {
                if (Finished)
                    return;
                AssignRows();
                MoveAll(slot => Spot(MeteorData.Gather(West(slot), _north[slot], _tethered[slot]), 0.2f), (mark - 3, mark - 1), mark + 0.1);
            }, "等火焰吐息點名");
            timeline.At(mark - 0.2, () => BossCast(46150), "火焰吐息讀條");
            timeline.At(mark, () =>
            {
                if (Finished)
                    return;
                _breath = ByDistance(AliveSlots, Scene.Center).Take(4).ToArray();
                foreach (var slot in _breath)
                    Icon(slot, 244);
            }, "火焰吐息點名");
            for (var i = 0; i < 3; i++)
            {
                var step = i;
                var at = T(M11SSchedule.MajesticMeteor[round]) + i * 2.05;
                timeline.At(i == 0 ? mark + 0.15 : at - 2, () => MoveAll(slot => Spot(MeteorData.Trail(West(slot), _north[slot], step), 0.12f),
                    (at - 1, at - 0.35), at + 0.05, urgent: true), $"王者隕石第 {i + 1} 圈位置");
                AddPuddles(timeline, "王者隕石", 46145, at, 3, 6, () => AliveSlots.ToArray());
            }
            timeline.At(T(M11SSchedule.MajesticMeteor[round]) + 4.15, () => MoveAll(slot => Spot(MeteorData.Final(West(slot), _north[slot], _tethered[slot], rainWest), 0.1f),
                (hit - 1.3, hit - 0.85), hit + 0.1, urgent: true), "直線站位");
            timeline.At(hit, () => ResolveMajestic(rainWest, rain), $"第 {round + 1} 輪直線判定");
            AddWait(timeline, hit + 0.15, (round == 0 ? T(M11SSchedule.TowerCast[1]) : T(M11SSchedule.MassiveCast)) + 0.1);
            timeline.At(hit + 0.9, () =>
            {
                for (var source = 0; source < 4; source++)
                    Effect(RowIndex(source), 0x8, 0x4);
                foreach (var index in rain)
                    Effect(index, 0x8, 0x4);
            }, $"第 {round + 1} 輪魔法陣消失");
        }

        /// <summary>每塊平台連兩人、來源隨機；第二輪連的是第一輪沒連到的四人〔FF Logs〕三場相符。</summary>
        private void ChooseTethers(int round)
        {
            var chosen = new List<int>();
            foreach (var west in new[] { true, false })
            {
                var here = AliveSlots.Where(slot => West(slot) == west).OrderBy(_ => Random.Next()).ToArray();
                chosen.AddRange((round == 0 ? Prefer(MyTether, here) : here.OrderBy(slot => _wasTethered[slot]).ToArray()).Take(2));
            }
            var sources = new[] { 0, 1, 2, 3 }.OrderBy(_ => Random.Next()).ToArray();
            for (var slot = 0; slot < 8; slot++)
            {
                var index = chosen.IndexOf(slot);
                _tethered[slot] = index >= 0;
                _source[slot] = index >= 0 ? sources[index] : -1;
                _wasTethered[slot] |= index >= 0;
            }
        }

        /// <summary>連線的人往魔法陣的反方向；沒連線的兩人依落地的南北位置分開。</summary>
        private void AssignRows()
        {
            foreach (var west in new[] { true, false })
            {
                var free = AliveSlots.Where(slot => West(slot) == west && !_tethered[slot]).OrderBy(slot => Scene.Party[slot].Pos.Y).ToArray();
                for (var i = 0; i < free.Length; i++)
                    _north[free[i]] = i < (free.Length + 1) / 2;
            }
            foreach (var slot in AliveSlots.Where(slot => _tethered[slot]).ToArray())
                _north[slot] = _sources[_source[slot]].Y > 100;
        }

        private void ResolveMajestic(bool rainWest, int[] rain)
        {
            foreach (var actor in Scene.Magnets)
            {
                actor.CancelTether();
                actor.Conceal();
            }
            if (Finished)
                return;
            var shots = new List<(int Target, int[] Hit)>();
            foreach (var slot in _breath.Where(IsAlive))
                shots.Add((slot, Beam(46151, Scene.Center, WeaponData.Heading(Scene.Center, Scene.Party[slot].JudgementPosition), 60, 6, Helper(Scene.Center))));
            var near = new List<int>();
            foreach (var slot in AliveSlots.Where(slot => _tethered[slot]).ToArray())
            {
                var from = _sources[_source[slot]];
                var position = Scene.Party[slot].JudgementPosition;
                shots.Add((slot, Beam(46147, from, WeaponData.Heading(from, position), 60, 10)));
                if (Vector2.Distance(from, position) < MeteorData.SafeTether)
                    near.Add(slot);
            }
            var struck = new List<int>();
            foreach (var x in rainWest ? new[] { 79, 111 } : new[] { 89, 121 })
                struck.AddRange(Beam(46146, new Vector2(x, 75), 0, 50, 10));
            // 同一刻的失誤合在一起，每人只罰一次。拉不夠長的後果沒有紀錄，用傷害降低〔推論〕。
            struck.AddRange(shots.SelectMany(shot => shot.Hit.Where(slot => slot != shot.Target)));
            struck.AddRange(shots.GroupBy(shot => shot.Target).Where(group => group.Count() > 1).Select(group => group.Key));
            struck.AddRange(near);
            PunishStruck("王者隕石", struck, detail: near.Count > 0 ? "連線不夠長，或站在直線上" : "站在直線上，或被別人的直線打到");
        }

        // ── 重隕石 ──
        private void AddMassive(SimTimeline timeline)
        {
            var hits = M11SSchedule.MassiveHits.Select(T).ToArray();
            var targets = Array.Empty<int>();
            timeline.At(T(M11SSchedule.MajesticHit[1]) + 0.3, SplitNorthSouth, "記下南北位置");
            timeline.At(T(M11SSchedule.MassiveCast), () =>
            {
                if (Finished)
                    return;
                BossCast(46152);
                // 每塊平台點一人，優先補師〔FF Logs〕。
                targets = new[] { true, false }.Select(west => AliveSlots.Where(slot => West(slot) == west)
                    .OrderBy(slot => slot == 2 || slot == 3 ? 0 : 1).ThenBy(_ => Random.Next()).DefaultIfEmpty(-1).First()).Where(slot => slot >= 0).ToArray();
                foreach (var slot in targets)
                    Icon(slot, 305);
                MoveAll(slot => Spot(MeteorData.Massive(West(slot)), 0.5f), (hits[0] - 3, hits[0] - 1.2), T(M11SSchedule.AvalancheCast) + 0.1);
            }, "重隕石讀條");
            for (var i = 0; i < hits.Length; i++)
                timeline.At(hits[i], () =>
                {
                    foreach (var slot in targets.Where(IsAlive))
                    {
                        if (Finished)
                            return;
                        RequireShare("重隕石", Burst(46153, Scene.Party[slot].JudgementPosition, 6), 4);
                    }
                }, $"重隕石第 {i + 1} 下");
        }

        // ── 登天碎地 ──
        private void AddAvalanche(SimTimeline timeline)
        {
            bool eastLeft = Rolled.DestroyWest, safeNorth = Rolled.SafeNorth;
            var id = 46154u + (eastLeft ? safeNorth ? 0u : 2u : safeNorth ? 6u : 4u);
            double cast = T(M11SSchedule.AvalancheCast), smash = T(M11SSchedule.AvalancheThrow), hit = T(M11SSchedule.AvalancheHit), restore = T(481.9);
            AddTowers(timeline, T(M11SSchedule.TowerCast[2]), T(M11SSchedule.TowerHit[2]), slot => West(slot) == eastLeft, false, move: false);
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                PlaceBoss(Scene.Center, eastLeft ? -Math.PI / 2 : Math.PI / 2);
                Effect(0x00, eastLeft ? (ushort)0x800 : (ushort)0x200, eastLeft ? (ushort)0x800 : (ushort)0x200);
                BossCast(id);
                MoveAll(slot => Spot(MeteorData.TowerStand(West(slot), _north[slot], West(slot) == eastLeft), 0.1f),
                    (cast + 1.5, T(M11SSchedule.TowerHit[2]) - 1.3), T(M11SSchedule.TowerHit[2]) + 0.1);
            }, "登天碎地讀條");
            timeline.At(smash, () => ChangeArena(eastLeft ? M11SArena.EastOnly : M11SArena.WestOnly), "平台毀掉一邊");
            var heading = MeteorData.AvalancheHeading(eastLeft, safeNorth);
            AddAreas(timeline, "登天碎地", hit, hit - cast - 0.1, Define(id + 1, ActionArea.Rectangle(40, 40)), () => new[] { (Scene.Center, heading) },
                (spot, _, __) => MeteorData.InAvalanche(spot, eastLeft, safeNorth));
            timeline.At(hit - 3.7, () =>
            {
                if (!Finished)
                    Boss.FaceNetwork((float)heading);
            }, "首領轉向要打的地方"); // 三場都在 467.5 秒左右轉過去〔FF Logs〕，來不及看低的那一側時看這個
            timeline.At(T(M11SSchedule.TowerHit[2]) + 1.4, () => MoveAll(_ => Spot(MeteorData.AvalancheSafe(eastLeft, safeNorth), 0.8f), (hit - 5, hit - 1.5), hit + 0.2), "跑到安全角");
            timeline.At(hit + 0.6, () =>
            {
                FaceTank();
                MoveAll(_ => Spot(new Vector2(eastLeft ? 111 : 89, 100), 2), (hit + 3, restore - 2.5), restore + 0.2);
            }, "回到恢復後的場地範圍內");
            timeline.At(restore + 0.1, () => ChangeArena(M11SArena.Square), "恢復方形場地");
        }
    }
}
