using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    /// <summary>繁中服分支：本體四運後半。踩塔、遠近扇、被裂縫吸走的分身與偽人重播。</summary>
    [PhaseSelectionOrder(16)]
    internal sealed class LordTowers : LordPreset
    {
        internal override LordSection Section => LordSection.Towers;
        public override string Name => "本體 5 四運後半（踩塔到重播）";
        public override string Description => "接在四拍攤圈之後。單獨練習時，前半要記住的結果會在開始時用默語告訴你。\n\n" +
            "・藍：八座塔一人一座。MT 西內北、H1 西外北、D1 西內南、D3 西外南；ST 東內南、H2 東外南、D2 東內北、D4 東外北。\n" +
            "・身上有光的人不能踩風塔與暗塔，和同一排的南北鄰居換。\n" +
            "・風塔站靠對岸那側，會被擊退到對面平台；暗塔站朝外那側，會朝外放直線，並得到死亡宣告，補師要在 8 秒內解掉；火塔 5 秒內不能動；土塔踩完要離開。\n" +
            "・踩完塔後，風塔的人朝最遠的人、暗塔的人朝最近的人放 30° 扇，要由踩火、土的四人去引，每人只吃一道。踩外側塔的站西平台北緣、東平台南緣，踩內側塔的站平台中線；風塔的人落地後在西平台站南、東平台站北，暗塔的人貼著場中。\n" +
            "・南北刀或東西刀其中一個分身被裂縫吸走，剩下的扇形分身與鋼鐵分身各飛到一個平台。\n" +
            "・綠：先出現的四個偽人先重播。MT 組去 A 或 4、ST 組去 B 或 3 分攤。藍：到扇形分身那個平台躲扇。綠：另外四個偽人重播，最後躲被吸走的那一刀（從場中偏北放出）。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(TowerLayout), "塔的排列", "西北土、東北風、西南暗、東南火", "西北風、東北土、西南火、東南暗"),
            Branch(nameof(Swallowed), "被裂縫吸走的分身", "打南北的", "打東西的"),
            Branch(nameof(CutterSide), "剩下的扇形分身飛到", "東平台", "西平台"),
            SoloBranch(nameof(NorthCutter), "北邊分身的扇形", "打南北", "打東西"),
            SoloBranch(nameof(MyLight), "境中奇奧點過我", "點過我", "沒有點過我"),
            SoloBranch(nameof(MyDouble), "我的偽人在哪個方位", LordData.DirectionNames),
            SoloBranch(nameof(FirstDoubles), "先出現的偽人", "正點（ABCD）", "斜點（1234）")
        };

        [SimOption] public int TowerLayout { get; set; }
        [SimOption] public int Swallowed { get; set; }
        [SimOption] public int CutterSide { get; set; }
        [SimOption] public int NorthCutter { get; set; }
        [SimOption] public int MyLight { get; set; }
        [SimOption] public int MyDouble { get; set; }
        [SimOption] public int FirstDoubles { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            Rolled.StoneNorthWest = Fix(TowerLayout, Rolled.StoneNorthWest);
            Rolled.SwallowVertical = Fix(Swallowed, Rolled.SwallowVertical);
            Rolled.CutterEast = Fix(CutterSide, Rolled.CutterEast);
            if (Embedded)
                return;
            Rolled.NorthCutsVertical = Fix(NorthCutter, Rolled.NorthCutsVertical);
            Rolled.LightSupport = FixMine(MyLight, Rolled.LightSupport);
            FixOwn(MyDouble, Rolled.DreamDouble, Self);
            Rolled.CardinalFirst = Fix(FirstDoubles, Rolled.CardinalFirst);
            ((LordPreset)Root).ArrangeDream();
        }

        private const ushort Hot = 4768, Magic = 4765, Farther = 4766, Nearer = 4767, Doom = 3364;
        private readonly int[][] _standing = Enumerable.Range(0, 8).Select(_ => Array.Empty<int>()).ToArray();

        private LordElement Element(int tower) => LordData.TowerElement(tower, Rolled.StoneNorthWest);
        private IEnumerable<int> Standing(LordElement element) => Enumerable.Range(0, 8).Where(tower => Element(tower) == element).SelectMany(tower => _standing[tower]).Where(IsAlive).Distinct();
        private int TowerOf(int slot) => LordData.TowerOf(slot, Rolled.StoneNorthWest, Rolled.LightSupport);

        protected override void Build(SimTimeline timeline)
        {
            // 從中間接續重播時沒有踩塔的過程，先照打法填好。
            for (var tower = 0; tower < 8; tower++)
                _standing[tower] = Enumerable.Range(0, 8).Where(slot => TowerOf(slot) == tower).ToArray();
            // 四運完整或整場從前半開始時要自己記，不提示。
            if (((LordPreset)Root).Section == LordSection.Towers)
                timeline.At(0.1, Recall, "提示前半的結果");
            for (var i = 4; i < 8; i++)
                AddVision(timeline, i);
            timeline.At(T(LordSchedule.Dream[1]) + LordSchedule.RaidDelay + 0.05, LeaveDream, "離開境中奇夢");
            AddTowers(timeline);
            AddPortents(timeline);
            AddCutters(timeline);
            AddDreams(timeline);
        }

        private void Recall()
        {
            var direction = LordData.DirectionNames[Rolled.DreamDouble[Self]];
            Hint($"先出現的偽人：{(Rolled.CardinalFirst ? "正點（ABCD）" : "斜點（1234）")}。你的偽人在 {direction}。");
            Hint($"重播的攤在 {string.Join("、", Enumerable.Range(0, 8).Where(i => Dream[i].Contains(LordLine.Slam)).Select(i => LordData.DirectionNames[i]))}，其他是大圈。");
            Hint($"存刀：北邊的分身打{(Rolled.NorthCutsVertical ? "南北" : "東西")}，南邊的分身打{(Rolled.NorthCutsVertical ? "東西" : "南北")}。");
            Hint($"塔（兩個平台相同）：{(Rolled.StoneNorthWest ? "西北土、東北風、西南暗、東南火" : "西北風、東北土、西南火、東南暗")}。身上有光的是{(Rolled.LightSupport ? "坦克與補師" : "四位輸出")}。");
        }

        // ── 踩塔 ──
        private void AddTowers(SimTimeline timeline)
        {
            double hit = T(LordSchedule.TowerHit), effect = T(LordSchedule.TowerEffect), switched = T(LordSchedule.Vision[4]) + LordSchedule.VisionSwitch;
            timeline.At(0.4, () => MoveAll(slot => Spot(LordData.Tower(TowerOf(slot)), 0.3f), (Now + 1.5, switched - 1.2), switched), "換好的塔位待命");
            timeline.At(switched + 0.05, () =>
            {
                ShowTowers(true);
                // 光耐性降低在這時重新給 16 秒〔FF Logs〕。
                foreach (var slot in AliveSlots.Where(slot => Lit[slot]).ToArray())
                    Scene.Party[slot].SetStatus(LightDown, 16, 0, Boss);
                foreach (var slot in AliveSlots.ToArray())
                    Move(slot, Spot(LordData.TowerSpot(TowerOf(slot), Rolled.StoneNorthWest), 0.12f), (Now + 0.8, hit - 0.7),
                    // 停到下一個指令：火塔的人動了會爆；風塔的人要讓擊退帶走，不能再走回來。
                    Element(TowerOf(slot)) == LordElement.Fire ? effect + LordSchedule.HotSeconds + 0.4 : Element(TowerOf(slot)) == LordElement.Wind ? effect : effect + 1.8, urgent: true);
            }, "踩塔站位");
            timeline.At(T(LordSchedule.MeteorsLand), () => MoveTowers(0x80, 0x4), "隕石砸落");
            timeline.At(hit, () =>
            {
                if (Finished)
                    return;
                for (var tower = 0; tower < 8; tower++)
                    _standing[tower] = Burst(46324, LordData.Tower(tower), LordData.TowerRadius);
                HideTowers();
                var missed = Enumerable.Range(0, 8).Where(tower => _standing[tower].Length == 0).ToArray();
                if (missed.Length > 0)
                    PunishAll("踩塔", 46325, AliveSlots.Except(_standing.SelectMany(slots => slots)).ToArray(), $"有 {missed.Length} 座塔沒有人踩");
            }, "踩塔判定");
            timeline.At(effect, () =>
            {
                if (Finished)
                    return;
                Beams();
                Blow();
                foreach (var slot in Standing(LordElement.Wind))
                    GiveMagic(slot, Farther);
                foreach (var slot in Standing(LordElement.Dark))
                    GiveMagic(slot, Nearer);
                foreach (var slot in Standing(LordElement.Fire))
                    Scene.Party[slot].SetStatus(Hot, (float)LordSchedule.HotSeconds, 0, Boss);
            }, "塔的效果");
            timeline.At(effect + 0.5, () =>
            {
                if (Finished)
                    return;
                foreach (var slot in Standing(LordElement.Dark))
                    Scene.Party[slot].SetStatus(Doom, (float)LordSchedule.DoomSeconds, 0, Boss);
                WatchHot();
            }, "死亡宣告");
            timeline.At(effect + 3.2, Dispel, "補師解死亡宣告");
            timeline.At(T(LordSchedule.DoomDeadline) - 0.1, () =>
            {
                if (Finished)
                    return;
                var doomed = AliveSlots.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(Doom))).ToArray();
                if (doomed.Length > 0)
                    Punish(MechanicError.Rule("死亡宣告", doomed, "沒有解掉").WithAttribution(Healers(doomed).Where(healer => !IsSimulated(healer)).ToArray()), doomed, HitPenalty.Death);
            }, "死亡宣告到期");
            AddAreas(timeline, "土塔石柱", T(LordSchedule.StoneHit), T(LordSchedule.StoneHit) - effect, Define(46327, ActionArea.Circle(LordData.StoneRadius)),
                () => Enumerable.Range(0, 8).Where(tower => Element(tower) == LordElement.Stone).Select(tower => (LordData.Tower(tower), 0d)).ToArray(),
                (spot, center, _) => Vector2.Distance(spot, center) <= LordData.StoneRadius);
        }

        private void GiveMagic(int slot, ushort kind)
        {
            Scene.Party[slot].SetStatus(Magic, 10, 0, Boss);
            Scene.Party[slot].SetStatus(kind, 10, 0, Boss);
        }

        /// <summary>暗塔：從塔心朝踩塔的人放直線，打到別人才罰。</summary>
        private void Beams()
        {
            var shots = Enumerable.Range(0, 8).Where(tower => Element(tower) == LordElement.Dark).SelectMany(tower => _standing[tower].Where(IsAlive).Select(slot => (Target: slot,
                Hit: Beam(46326, LordData.Tower(tower), HeadingOf(LordData.Tower(tower), Scene.Party[slot].JudgementPosition), LordData.DarkLength, LordData.DarkWidth)))).ToArray();
            Protean("暗塔直線", shots);
        }

        /// <summary>風塔：從塔心往外擊退。站錯邊會摔下平台。</summary>
        private void Blow()
        {
            for (var tower = 0; tower < 8; tower++)
            {
                if (Element(tower) != LordElement.Wind)
                    continue;
                var actors = _standing[tower].Where(IsAlive).ToArray();
                if (actors.Length == 0)
                    continue;
                MarkAirborne(actors, 1.8);
                SimKnockback.Resolve(Scheduler, actors.Select(slot => Scene.Party[slot]).ToArray(), KnockbackEffect.Radial(LordData.Tower(tower), LordData.WindKnockback, 1f), name: "風塔擊退");
            }
        }

        /// <summary>熱病：狀態期間移動就會爆炸。每人最多罰一次。</summary>
        private void WatchHot()
        {
            var anchors = Standing(LordElement.Fire).ToDictionary(slot => slot, slot => Scene.Party[slot].JudgementPosition);
            Poll(0.1, () =>
            {
                if (Finished || Now >= T(LordSchedule.TowerEffect) + LordSchedule.HotSeconds)
                    return false;
                foreach (var slot in anchors.Keys.Where(slot => IsAlive(slot) && Vector2.Distance(anchors[slot], Scene.Party[slot].JudgementPosition) > 0.3f).ToArray())
                {
                    anchors.Remove(slot);
                    Helper(Scene.Party[slot].Pos).Execute(Plain(46329), Scene.Party[slot], hits: new[] { Scene.Party[slot] });
                    PunishStruck("熱病", new[] { slot }, HitPenalty.DamageDown, "身上有熱病時移動");
                }
                return anchors.Count > 0;
            }, "熱病");
        }

        /// <summary>
        /// 負責解死亡宣告的補師：補師自己有就先解自己、另一位解剩下的人；都沒有時 H1 從隊伍清單由上往下、H2 由下往上〔攻略〕MMW。
        /// 清單順序是 MT、ST、H1、H2、D1～D4〔推論〕；只剩一位補師時全部由那一位解。
        /// </summary>
        private IEnumerable<int> Healers(IEnumerable<int> doomed) => doomed.Select(HealerFor).Where(healer => healer >= 0).Distinct();
        private int HealerFor(int slot)
        {
            var alive = new[] { 2, 3 }.Where(IsAlive).ToArray();
            if (alive.Length < 2)
                return alive.Length == 0 ? -1 : alive[0];
            return LordData.DispelHealer(slot, Standing(LordElement.Dark).ToArray());
        }

        private void Dispel()
        {
            if (Finished)
                return;
            foreach (var slot in Standing(LordElement.Dark).ToArray())
            {
                var healer = HealerFor(slot);
                if (healer < 0)
                    continue;
                if (IsSimulated(healer))
                    Scene.Party[slot].RemoveStatus(Doom, Boss);
                else
                    Hint($"{Roles[slot]} 有死亡宣告，請用康復解掉。");
            }
        }

        // ── 遠近扇 ──
        private void AddPortents(SimTimeline timeline)
        {
            var at = T(LordSchedule.Portent);
            void Go(double when, Func<int, bool> who, string name) => timeline.At(when, () =>
            {
                foreach (var slot in AliveSlots.Where(who).ToArray())
                    Move(slot, Spot(LordData.PortentSpot(TowerOf(slot), Rolled.StoneNorthWest), 0.15f), (Now + 1, at - 1), at + 0.5, urgent: true);
            }, name);
            // 熱病的人要等 5 秒過後才能動。
            bool Late(int slot) => LordData.PortentUnderStone(TowerOf(slot), Rolled.StoneNorthWest);
            Go(T(LordSchedule.TowerEffect) + 1.1, slot => Element(TowerOf(slot)) == LordElement.Wind && !Late(slot), "風塔的人落地後站位");
            Go(T(LordSchedule.StoneHit) + 0.15, Late, "石柱冒完後站位");
            Go(T(LordSchedule.TowerEffect) + 1.7, slot => Element(TowerOf(slot)) != LordElement.Fire && Element(TowerOf(slot)) != LordElement.Wind && !Late(slot), "遠近扇站位");
            Go(T(LordSchedule.TowerEffect) + LordSchedule.HotSeconds + 0.3, slot => Element(TowerOf(slot)) == LordElement.Fire && !Late(slot), "火塔的人站位");
            timeline.At(at, () =>
            {
                if (Finished)
                    return;
                var sources = Standing(LordElement.Wind).Select(slot => (Slot: slot, Far: true)).Concat(Standing(LordElement.Dark).Select(slot => (Slot: slot, Far: false))).ToArray();
                var shots = new List<(int Target, int[] Hit)>();
                foreach (var (slot, far) in sources)
                {
                    var origin = Scene.Party[slot].JudgementPosition;
                    // 對象是全隊，不分平台〔BossMod〕。
                    var order = ByDistance(AliveSlots.Where(other => other != slot), origin);
                    if (order.Length == 0)
                        continue;
                    var target = far ? order.Last() : order.First();
                    shots.Add((target, Fan(46330, origin, HeadingOf(origin, Scene.Party[target].JudgementPosition), LordData.ThunderLength, LordData.ThunderDegrees, except: slot)));
                }
                Strike("雷光遠近扇", shots.ToArray(), 1.96f);
                var lit = sources.Select(source => source.Slot).Where(IsAlive).ToArray();
                foreach (var slot in lit)
                    Helper(Scene.Party[slot].Pos).Execute(Plain(46328), Scene.Party[slot], hits: new[] { Scene.Party[slot] });
                PunishStruck("光", lit.Where(slot => Scene.Party[slot].HasStatus(new StatusDef(LightDown))).ToArray(), HitPenalty.Death, "身上有光耐性降低卻踩了風塔或暗塔");
                Wound("光", lit, 1.96f);
            }, "遠近扇判定");
        }

        // ── 被吸走的分身 ──
        private void AddCutters(SimTimeline timeline)
        {
            bool vertical = Rolled.SwallowVertical, east = Rolled.CutterEast;
            int swallowed = Rolled.NorthCutsVertical == vertical ? NorthCutterIndex : SouthCutterIndex, left = swallowed == NorthCutterIndex ? SouthCutterIndex : NorthCutterIndex;
            timeline.At(T(LordSchedule.CurtainCast), () => BossCast(46364), "空間裂斷讀條");
            timeline.At(T(LordSchedule.Portent) + 0.4, () => MoveAll(slot => Spot(new Vector2(Scene.Party[slot].Pos.X < 100 ? 88 : 112, 100 + (slot % 4 - 1.5f) * 2), 0.6f),
                (Now + 2, Now + 4), T(LordSchedule.Vision[5]) + LordSchedule.VisionSwitch + 0.3), "留在平台上");
            timeline.At(T(LordSchedule.TearFirst), () => OpenTear(LordWorld.Blue), "裂縫出現");
            timeline.At(T(LordSchedule.Swallow), () =>
            {
                // 吸走的動畫 1.7 秒，自帶消失〔遊戲資料〕。
                Gesture(Scene.Clones[swallowed], 46365);
                SlideClone(swallowed, LordData.LastCutter);
                Stow(Scene.Clones[swallowed], 1.7);
            }, "分身被裂縫吸走");
            timeline.At(T(LordSchedule.TearFirstShut), () => Hide(Scene.Tear[0]), "裂縫關閉");
            timeline.At(T(LordSchedule.CuttersFly), () =>
            {
                Gesture(Scene.Clones[left], 46297);
                SlideClone(left, LordData.Platform(east));
                Gesture(Scene.Clones[KickerIndex], 46297);
                SlideClone(KickerIndex, LordData.Platform(!east));
            }, "剩下的分身飛到平台");
            timeline.At(T(LordSchedule.CutterPose), () =>
            {
                CloneCast(left, vertical ? 46351u : 46352u);
                CloneCast(KickerIndex, 48303);
            }, "平台上的存刀演出");

            timeline.At(T(LordSchedule.PlatformKick) - 0.9, () =>
            {
                Gesture(Scene.Clones[left], vertical ? 46355u : 46356u);
                Gesture(Scene.Clones[KickerIndex], 46357);
            }, "平台放刀起手");
            timeline.At(T(LordSchedule.PlatformKick), () =>
            {
                if (!Finished)
                    PunishStruck("平台迴旋蛇踢", Burst(48789, LordData.Platform(!east), LordData.KickRadius));
            }, "平台蛇踢判定");
            timeline.At(T(LordSchedule.PlatformFans), () =>
            {
                if (!Finished)
                    PunishStruck("平台力量噴湧", Cut(LordData.Platform(east), !vertical));
            }, "平台扇形判定");
            timeline.At(T(LordSchedule.PlatformFans) + 1.8, () => MeltClones(new[] { left, KickerIndex }), "平台上的分身融化");

            timeline.At(T(LordSchedule.TearOpens) - 1, () => Prepare(Scene.Clones[LastCutterIndex], LordData.LastCutter, 0, LordWorld.Green), "被吸走的分身準備");
            timeline.At(T(LordSchedule.TearSecond), () => OpenTear(LordWorld.Green), "裂縫再打開");
            timeline.At(T(LordSchedule.TearOpens), () =>
            {
                // 從裂縫出來的動畫自帶現身〔遊戲資料〕。
                if (Seen(LordWorld.Green))
                    Scene.Clones[LastCutterIndex].EnableDraw();
                Gesture(Scene.Clones[LastCutterIndex], 46366);
            }, "分身從裂縫出來");
            timeline.At(T(LordSchedule.LastCutCast), () => CloneCast(LastCutterIndex, vertical ? 46363u : 46362u), "被吸走的扇形讀條");
            timeline.At(T(LordSchedule.LastCut), () =>
            {
                if (!Finished)
                    PunishStruck("被吸走的力量噴湧", Cut(LordData.LastCutter, vertical));
            }, "被吸走的扇形判定");
            timeline.At(T(LordSchedule.LastCut) + 1.8, () => MeltClones(new[] { LastCutterIndex }), "被吸走的分身融化");
            timeline.At(T(LordSchedule.TearSecondShut), () => Hide(Scene.Tear[0]), "裂縫消失");
        }

        private const int LastCutterIndex = 13;

        /// <summary>
        /// 裂縫的樣子是模型附帶的特效，剛生成時才會從小放大〔實戰影片〕；先載入再顯示的一出現就是全開，所以每次都換新的。
        /// 開關的時間從實戰影片量出來。
        /// </summary>
        private void OpenTear(LordWorld world)
        {
            if (!Finished)
                Scene.RenewTear(LordData.LastCutter, tear => Show(tear, LordData.LastCutter, 0, world: world));
        }

        // ── 偽人重播 ──
        private void AddDreams(SimTimeline timeline)
        {
            bool vertical = Rolled.SwallowVertical, east = Rolled.CutterEast;
            timeline.At(T(LordSchedule.DreamReenact), () => BossCast(46316), "時空重現讀條");
            timeline.At(T(LordSchedule.DreamReenact) + LordSchedule.ReenactWind, WindDoubles, "偽人腳下出現時鐘");
            for (var i = 0; i < 2; i++)
            {
                var round = i;
                var cardinal = Rolled.CardinalFirst == (round == 0);
                var directions = Enumerable.Range(0, 8).Where(direction => direction % 2 == 0 == cardinal).ToArray();
                var at = T(LordSchedule.DreamReplay[round]);
                var end = at + LordSchedule.ReplaySlam + 0.05;
                // 平台消失之後才能過去。
                var leave = T(LordSchedule.Vision[round == 0 ? 5 : 7]) + LordSchedule.VisionSwitch + 0.2;
                timeline.At(leave, () => MoveAll(slot => Spot(LordData.DreamReplaySpot(slot, cardinal), 0.3f), (leave + 1.5, at + (round == 0 ? -0.5 : 0.5)), end, urgent: true), $"偽人重播第 {round + 1} 輪站位");
                AddReplay(timeline, $"偽人重播第 {round + 1} 輪", at, () => directions, direction => Dream[direction], round == 0 ? 9 : 5, world: LordWorld.Green);
                AddDoubleLeave(timeline, at, $"第 {round + 1} 輪", () => directions.Select(direction => Array.IndexOf(Rolled.DreamDouble, direction)).ToArray(),
                    slot => Dream[Rolled.DreamDouble[slot]].Contains(LordLine.Slam));
            }
            timeline.At(T(LordSchedule.DreamReplay[0]) + LordSchedule.ReplaySlam + 0.1, () => MoveAll(slot => Spot(LordData.PlatformCutSpot(slot, east, !vertical), 0.3f),
                (Now + 2, T(LordSchedule.Vision[6]) + LordSchedule.VisionSwitch - 0.9), T(LordSchedule.Vision[7]) + LordSchedule.VisionSwitch + 0.3, urgent: true), "去扇形分身的平台");
            timeline.At(T(LordSchedule.DreamReplay[1]) + LordSchedule.ReplaySlam + 0.1, () => MoveAll(slot =>
            {
                var x = Scene.Party[slot].Pos.X;
                return Spot(LordData.LastCutSpot(Math.Abs(x - 100) < 1 ? LordData.WestGroup(slot) : x < 100, vertical), 0.3f);
            }, (Now + 1.2, T(LordSchedule.LastCut) - 0.9), T(LordSchedule.LastCut) + 0.05, urgent: true), "躲被吸走的扇形");
            timeline.At(T(LordSchedule.LastCut) + 0.3, Gather, "回到場中");
        }
    }
}
