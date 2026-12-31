using Simulant.Content.ArkveldEx.Data;
using Simulant.Content.HeavyweightShared;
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

namespace Simulant.Content.ArkveldEx.Presets
{
    /// <summary>繁中服分支：一個段落。單獨執行是單項練習，也由前半、後半與整場依實戰時間串接。</summary>
    internal abstract class ArkveldSectionPreset : ArkveldPreset
    {
        internal abstract ArkveldSection Section { get; }
        internal sealed override ArkveldSection FirstSection => Section;
        /// <summary>把開怪後的秒數換成這一段的秒數。</summary>
        protected double T(double battleTime) => battleTime - ArkveldSchedule.StartOf(Section);
        protected bool Late => ArkveldSchedule.IsLate(Section);

        /// <summary>單獨練習時多留幾秒，讓跨過段落結尾的判定打完。</summary>
        protected virtual double Overrun => 0;

        protected abstract void Roll();
        protected abstract void Build(SimTimeline timeline);

        protected sealed override void PrepareExercise()
        {
            if (!Embedded)
                ResetRolls();
            Roll();
        }

        protected sealed override void SchedulePrelude()
            => ScheduleAtOrNow(-3, () => PrepareStage(Section), "準備首領與場地");

        protected sealed override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var at in ArkveldSchedule.AutosBetween(ArkveldSchedule.StartOf(Section), ArkveldSchedule.EndOf(Section)))
                timeline.At(T(at), () => AutoAttack(ArkveldSchedule.AutoAction), "首領普攻");
            foreach (var at in ArkveldSchedule.Roars)
                if (ArkveldSchedule.Contains(Section, at))
                    AddRoar(timeline, T(at), at == ArkveldSchedule.FirstLateRoar ? 45202u : 43950u, follow: at != ArkveldSchedule.FirstLateRoar);
            foreach (var (at, site) in ArkveldSchedule.Leaps)
                if (ArkveldSchedule.Contains(Section, at))
                    timeline.At(T(at), () => Leap(site), site < 0 ? "首領跳回場中" : "首領跳到場邊");
            Build(timeline);
            if (!Embedded)
                timeline.At(T(ArkveldSchedule.EndOf(Section)) + Overrun, Complete, Name + "結束");
            return timeline;
        }

        protected static List<SimOptionBase> Choices(params SimOptionBase[] branches)
            => new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption() }.Concat(branches).ToList();

        protected static ComboBoxOption<int> BlowOption(string property) => Branch(property, "鎖刃敲打", "先打首領左側", "先打首領右側");
        protected static ComboBoxOption<int> SoloBlowOption(string property) => SoloBranch(property, "鎖刃敲打", "先打首領左側", "先打首領右側");
        protected static ComboBoxOption<int> SpinOption(string property) => Branch(property, "迴旋鎖刃", "打首領左側", "打首領右側");
        protected static ComboBoxOption<int> FacingOption(string property) => Branch(property, "迴旋時首領的面向", Eight);
        protected static ComboBoxOption<int> ChargeOption(string property) => Branch(property, "鎖刃下揮的點名", "H1", "H2");
        protected static ComboBoxOption<int> RushOption(string property)
            => Branch(property, "三連突進的落點（以首領起點為上）", "正對面 → 右上 → 左上", "正對面 → 左上 → 右上", "右下 → 左下 → 首領前方", "左下 → 右下 → 首領前方");
        /// <summary>鎖刃下揮追加的圓在下一次鎖刃敲打起讀後幾秒才炸完。</summary>
        protected double AfterCircle(int charge, int blow)
            => Late ? ArkveldSchedule.Charges[charge] + SpinData.AfterHit + 0.12 - ArkveldSchedule.Blows[blow] : 0;
        protected static readonly string[] Eight = { "北（A）", "東北", "東（B）", "東南", "南（C）", "西南", "西（D）", "西北" };
    }

    /// <summary>繁中服分支：開怪、咆哮、第一次鎖刃敲打。</summary>
    [PhaseSelectionOrder(1)]
    internal sealed class ArkveldOpening : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.Opening;
        public override string Name => "1 咆哮、鎖刃敲打";
        public override string Description => "開怪到第一次鎖刃敲打。鎖刃敲打先後打首領左右兩側，範圍會越過中線 7 公尺，要站到首領側面再往外。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(BlowOption(nameof(Blow)));

        [SimOption] public int Blow { get; set; }
        private bool _leftFirst;
        protected override void Roll() => _leftFirst = Rolls.Blow(0, Blow);

        protected override void Build(SimTimeline timeline)
        {
            // 開怪前大家留在南邊，開怪後自己跑到首領旁邊。
            ScheduleAtOrNow(-600, () => MoveAll(InitialPartyPosition, (Now, Now + 0.4), 0.2), "開怪前留在首領南邊");
            timeline.At(0.2, () => MoveAll(slot => Spot(Around(Boss.Pos, 0, slot), 0.6f), (2.2, 3.4), 5), "靠近首領");
            AddBlow(timeline, T(ArkveldSchedule.Blows[0]), _leftFirst, false);
        }
    }

    /// <summary>繁中服分支：兩色突進與鎖哭龍閃。</summary>
    internal abstract class ArkveldSiegeBase : ArkveldSectionPreset
    {
        protected static ComboBoxOption<int> ColorOption(string property) => Branch(property, "第一次突進的顏色", "白線（往外站）", "紅線（進中線）");
        protected const string SiegeText = "首領衝過場地。白線：線衝過後中間再炸，往外站；紅線：先躲開直線，再進中線。兩次顏色一定相反。" +
            "衝過後同時有兩個分攤（兩位補師各一個），MT 組貼近首領的新位置，ST 組留在起點那一側；接著鎖哭龍閃一條一條往前推，中間放兩次黃圈。";
    }

    [PhaseSelectionOrder(2)]
    internal sealed class ArkveldSiege : ArkveldSiegeBase
    {
        internal override ArkveldSection Section => ArkveldSection.Siege;
        public override string Name => "2 兩色突進、鎖哭龍閃";
        public override string Description => SiegeText + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(ColorOption(nameof(Color)), SoloBlowOption(nameof(Blow)));

        [SimOption] public int Color { get; set; }
        [SimOption] public int Blow { get; set; }
        private bool _whiteFirst, _leftFirst;

        protected override void Roll()
        {
            _whiteFirst = Fix(Color, Random.Next(2) == 0);
            _leftFirst = Rolls.Blow(1, Embedded ? 0 : Blow);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddSiege(timeline, T(ArkveldSchedule.Siege), 4, !_whiteFirst, false);
            AddBlow(timeline, T(ArkveldSchedule.Blows[1]), _leftFirst, false);
        }
    }

    /// <summary>繁中服分支：三連突進、迴旋鎖刃、甩尾、鎖刃下揮、鎖刃敲打。整場三次，順序相同。</summary>
    internal abstract class ArkveldRushBase : ArkveldSectionPreset
    {
        protected const string RushText = "三連突進：看清楚三個落點，先站在第三個圓的邊緣外，第一圈炸完進第三圓，再到三環交界處等。" +
            "迴旋鎖刃打首領半邊，同時八人分散。甩尾突刺打首領背後。鎖刃下揮是全員分攤";
        protected abstract int Round { get; }
        protected virtual int StartSite => 0;
        protected int Pattern;
        protected bool SpinLeft, BlowLeft;
        /// <summary>跳回場中後面向八方的哪裡。</summary>
        protected int Heading;

        protected void AddCombo(SimTimeline timeline, int blow, int charge, int target, double leave = 0.6)
        {
            AddRush(timeline, T(ArkveldSchedule.Rushes[Round]), StartSite, Pattern, Late, Heading, leave);
            AddSpin(timeline, T(ArkveldSchedule.Spins[Round]), SpinLeft, Late);
            AddTail(timeline, T(ArkveldSchedule.Tails[Round]), Late);
            AddCharge(timeline, T(ArkveldSchedule.Charges[charge]), target, Late);
            AddBlow(timeline, T(ArkveldSchedule.Blows[blow]), BlowLeft, Late, wait: AfterCircle(charge, blow));
        }
    }

    [PhaseSelectionOrder(3)]
    internal sealed class ArkveldRush : ArkveldRushBase
    {
        internal override ArkveldSection Section => ArkveldSection.Rush;
        public override string Name => "3 三連突進、迴旋鎖刃、甩尾、鎖刃下揮";
        public override string Description => RushText + "，最後再一次鎖刃敲打。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(RushOption(nameof(Landing)), FacingOption(nameof(Facing)), SpinOption(nameof(Spin)), ChargeOption(nameof(Charge)), BlowOption(nameof(Blow)));

        [SimOption] public int Landing { get; set; }
        [SimOption] public int Facing { get; set; }
        [SimOption] public int Spin { get; set; }
        [SimOption] public int Charge { get; set; }
        [SimOption] public int Blow { get; set; }
        protected override int Round => 0;

        protected override void Roll()
        {
            Pattern = Fix(Landing, Random.Next(RushData.Patterns));
            Heading = Fix(Facing, Random.Next(8));
            SpinLeft = Fix(Spin, Random.Next(2) == 0);
            BlowLeft = Rolls.Blow(2, Blow);
        }

        protected override void Build(SimTimeline timeline) => AddCombo(timeline, 2, 0, Charge);
    }

    /// <summary>繁中服分支：第一輪塔、從中央往外的波狀龍閃、護龍亂擊。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class ArkveldCenterWave : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.CenterWave;
        public override string Name => "4 護龍共振、波狀龍閃、護龍亂擊";
        public override string Description => "坦克踩大塔、輸出踩小塔，中間躲三次黃圈。塔的位置會留下結晶，被波狀龍閃碰到就爆炸。" +
            "波狀龍閃從中央往四方推四輪，第三、第四輪各有四個人要分散。最後護龍亂擊全員受傷，之後一直帶著護龍威壓。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            Branch(nameof(Tower), "大塔的位置", "南北（沙色圖）", "東西（暗色圖）"), Branch(nameof(Marks), "第一批龍光擴散", "坦克與補師", "輸出"));

        [SimOption] public int Tower { get; set; }
        [SimOption] public int Marks { get; set; }
        private int _pattern;
        private bool _supportFirst;

        protected override void Roll()
        {
            _pattern = Fix(Tower, Random.Next(2));
            _supportFirst = Fix(Marks, Random.Next(2) == 0);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddTowers(timeline, T(ArkveldSchedule.Towers[0]), _pattern);
            var wave = T(ArkveldSchedule.CenterWave);
            timeline.At(wave, () =>
            {
                Gesture(Boss, 43859, 0);
                Play(wave, CenterWaveData.Strikes(), CrystalData.CircleDelay);
            }, "波狀龍閃");
            AddRoute(timeline, wave, slot => CenterWaveData.Route(_pattern, slot, _supportFirst), CenterWaveData.End, "波狀龍閃");
            for (var i = 0; i < 2; i++)
            {
                var batch = i;
                AddSpread(timeline, wave + CenterWaveData.SpreadCasts[i], wave + CenterWaveData.SpreadHits[i], () => AliveSlots.Where(slot => CenterWaveData.Marked(slot, batch, _supportFirst)));
            }
            timeline.At(wave + CenterWaveData.End, ClearCrystals, "收走剩下的結晶");

            var fury = T(ArkveldSchedule.Fury);
            timeline.At(fury, () => BossCast(43934), "護龍亂擊讀條");
            timeline.At(fury + 1, () => MoveAll(slot => Spot(Around(Center, 0, slot), 1), (fury + 2, fury + 5), fury + 10.5), "護龍亂擊集合");
            timeline.At(fury + ArkveldSchedule.FuryFirst, () => RaidHit(43935), "護龍亂擊第一下");
            timeline.At(fury + ArkveldSchedule.FurySecond, () => RaidHit(44792), "護龍亂擊第二下");
            timeline.At(fury + ArkveldSchedule.FuryThird, () => RaidHit(44793), "護龍亂擊第三下");
            timeline.At(fury + ArkveldSchedule.PressureDelay, AddPressure, "護龍威壓");
            timeline.At(T(ArkveldSchedule.FuryReposition), () =>
            {
                // 白幕期間首領換到 (100, 85)，天空同時變色〔FF Logs〕〔實戰影片〕。
                LateSky();
                PlaceBoss(BossAt(ArkveldSection.Chase).Position, 0);
            }, "白幕中換場景");
        }
    }

    /// <summary>繁中服分支：鎖刃躍動（八連跳）。</summary>
    [PhaseSelectionOrder(5)]
    internal sealed class ArkveldChase : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.Chase;
        public override string Name => "5 鎖刃躍動（八連跳）";
        public override string Description => "八個人頭上各有 1～8 號，首領依序跳過去，落地後往旁邊劈半場。順時針站 B、C、D、A，逆時針站 D、C、B、A；" +
            "1～3 號先到外圈，4 號等第一劈完去 A，5～8 號等第二到第五劈完補位，被跳到後立刻回中間。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            Branch(nameof(Number), "我的號碼", "1 號", "2 號", "3 號", "4 號", "5 號", "6 號", "7 號", "8 號"), Branch(nameof(Direction), "旋轉方向", "順時針", "逆時針"));

        [SimOption] public int Number { get; set; }
        [SimOption] public int Direction { get; set; }
        // 第 i 號是誰。
        private int[] _order = new int[ChaseData.Jumps];
        private bool _clockwise;

        protected override void Roll()
        {
            _order = Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).ToArray();
            if (Number > 0)
            {
                var mine = Array.IndexOf(_order, Self);
                (_order[mine], _order[Number - 1]) = (_order[Number - 1], Self);
            }
            _clockwise = Fix(Direction, Random.Next(2) == 0);
        }

        protected override void Build(SimTimeline timeline)
        {
            var cast = T(ArkveldSchedule.Chase);
            var from = ArkveldArena.Edge(0);
            timeline.At(cast - 0.09, () =>
            {
                if (Finished)
                    return;
                for (var i = 0; i < _order.Length; i++)
                    if (IsAlive(_order[i]))
                        Icon(_order[i], 404u + (uint)i);
                if (IsAlive(_order[0]))
                    Boss.DynamicTetherTo(Scene.Party[_order[0]], 57, 1, ChaseData.SafeDistance);
            }, "鎖刃躍動點名");
            timeline.At(cast, () =>
            {
                if (Finished)
                    return;
                _host.LogSim($"鎖刃躍動：{(_clockwise ? "順時針" : "逆時針")}。");
                Boss.BeginCast(Silent(ChaseData.Visual(_clockwise)));
            }, "鎖刃躍動讀條");
            timeline.At(cast + 7.97, () => Gesture(Boss, ChaseData.Visual(_clockwise)), "鎖刃躍動起跳");
            AddRoute(timeline, cast, slot => ChaseData.Route(Array.IndexOf(_order, slot), _clockwise), ChaseData.End, "鎖刃躍動");
            for (var i = 0; i < ChaseData.Jumps; i++)
            {
                var index = i;
                timeline.At(cast + ChaseData.JumpAt(i), () =>
                {
                    if (Finished || Boss.Entity.Hp == 0)
                        return;
                    Boss.CancelTether();
                    // 輪到的人已經倒下時，跳向原本該站的位置〔推論〕：後面的人才不會被打亂。
                    var target = _order[index];
                    var landing = IsAlive(target) ? Scene.Party[target].JudgementPosition : ChaseData.Stand(index, _clockwise);
                    var heading = ArkveldArena.HeadingOf(from, landing);
                    var hit = Struck(position => Vector2.Distance(position, landing) <= ChaseData.LandingRadius);
                    var close = hit.Contains(target) && Vector2.Distance(from, landing) < ChaseData.SafeDistance;
                    Blame(hit.Where(slot => slot != target || close));
                    Boss.ExecuteAt(Silent(ChaseData.JumpAction(_clockwise)), new Vector3(landing, 0), (float)heading, hits: Actors(hit));
                    PunishStruck("鎖刃躍動", hit.Where(slot => slot != target), detail: "被別人的落點打到");
                    if (close)
                    {
                        // 自己站對、是前一位站錯讓首領從近處起跳時，失誤算在前一位。
                        var led = index > 0 && Vector2.Distance(landing, ChaseData.Stand(index, _clockwise)) < 2 && Vector2.Distance(from, ChaseData.Stand(index - 1, _clockwise)) > 2;
                        Punish(MechanicError.Rule("鎖刃躍動", new[] { target }, led ? "上一位站的位置不對，首領從太近的地方起跳" : "離首領起跳的地方太近")
                            .WithAttribution(new[] { led ? _order[index - 1] : target }), new[] { target }, HitPenalty.Death);
                    }
                    var cleave = ChaseData.CleaveHeading(from, landing, _clockwise);
                    Slide(Boss, landing, 0.4, cleave);
                    from = landing;
                    var at = cast + ChaseData.JumpAt(index);
                    Play(0, new[] { Strike.Fan("鎖刃躍動的半場", ChaseData.CleaveAction(_clockwise), at + ChaseData.CleaveCast, at + ChaseData.CleaveHit, landing, cleave, 60, 180) });
                }, $"鎖刃躍動第 {i + 1} 跳");
            }
        }
    }

    /// <summary>繁中服分支：第二輪塔與三發龍閃炮。</summary>
    [PhaseSelectionOrder(6)]
    internal sealed class ArkveldWeal : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.Weal;
        public override string Name => "6 護龍共振、龍閃炮";
        public override string Description => "踩完塔後，首領到北邊依序朝三個人開炮，光束會追著被點名的人轉，還會引爆結晶。" +
            "全員先在左側集合，第一個被點名的人在右側引導；第二炮鎖定後往右、分成兩組分攤，第三炮鎖定後回左，炮掃完八人分散。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(Branch(nameof(Turn), "龍閃炮點我", "第一發", "第二發", "第三發", "不點我"));

        [SimOption] public int Turn { get; set; }
        private int[] _targets = new int[WealData.Shots];
        // 第一發換人引導時是誰；沒有換人是 -1。
        private int _guide = -1;

        /// <summary>三發點三個不同的人，9 場都剛好有一位坦克〔FF Logs〕；順序與人選隨機。</summary>
        protected override void Roll()
        {
            var tank = Random.Next(2);
            var others = Enumerable.Range(2, 6).OrderBy(_ => Random.Next()).Take(2).ToArray();
            if (Turn > 0 && Turn <= 3)
            {
                if (Self < 2)
                    tank = Self;
                else if (!others.Contains(Self))
                    others[0] = Self;
            }
            else if (Turn == 4)
            {
                if (tank == Self)
                    tank = 1 - Self;
                for (var i = 0; i < others.Length; i++)
                    if (others[i] == Self)
                        others[i] = Enumerable.Range(2, 6).First(slot => slot != Self && !others.Contains(slot));
            }
            _targets = others.Append(tank).OrderBy(_ => Random.Next()).ToArray();
            if (Turn > 0 && Turn <= 3)
                Trade(Turn, _targets, Array.IndexOf(_targets, Self), _targets[Turn - 1]);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddTowers(timeline, T(ArkveldSchedule.Towers[1]), TowerData.NorthSouth);
            var zero = T(ArkveldSchedule.Weal);
            timeline.At(zero, () =>
            {
                if (Finished)
                    return;
                PlaceBoss(WealData.Boss, 0);
                BossCast(43936);
            }, "龍閃炮讀條");
            for (var i = 0; i < WealData.Shots; i++)
                AddShot(timeline, zero, i);
            AddRoute(timeline, zero, slot => WealData.Route(slot, _targets[0]), WealData.SpreadHit + 0.2, "龍閃炮");
            // 第一發原本要點的人已經倒下時，換誰被點就由誰去右側引導。
            _guide = -1;
            var lead = WealData.Route(0, 0).TakeWhile(step => step.Leave < WealData.Casts[1]).ToArray();
            for (var i = 0; i < lead.Length; i++)
            {
                var step = lead[i];
                var next = zero + (i + 1 < lead.Length ? lead[i + 1].Leave : WealData.Casts[1]);
                timeline.At(zero + step.Leave + 0.02, () =>
                {
                    if (!Finished && _guide >= 0 && IsAlive(_guide))
                        Move(_guide, Spot(step.Spot, 0.25f), (zero + step.Leave, zero + step.Arrive), next, urgent: true);
                }, "龍閃炮替補引導");
            }
            AddPairOfStacks(timeline, zero + WealData.StackCast, zero + WealData.StackHit, 43906);
            AddSpread(timeline, zero + WealData.SpreadCast, zero + WealData.SpreadHit, () => AliveSlots);
            timeline.At(zero + WealData.End, () =>
            {
                ClearCrystals();
                FaceTank();
            }, "收走剩下的結晶");
        }

        private void AddShot(SimTimeline timeline, double zero, int shot)
        {
            var heading = 0d;
            var target = -1;
            SimActor caster = null;
            timeline.At(zero + WealData.Marks[shot], () =>
            {
                // 該點的人已經倒下時換一位活著的〔推論〕。
                target = IsAlive(_targets[shot]) ? _targets[shot] : AliveSlots.OrderBy(_ => Random.Next()).DefaultIfEmpty(-1).First();
                if (shot == 0 && target != _targets[0])
                    _guide = target;
                if (!Finished && target >= 0)
                    Icon(target, 470);
            }, "龍閃炮點名");
            timeline.At(zero + WealData.Casts[shot], () =>
            {
                if (Finished || target < 0)
                    return;
                // 鎖定前倒下：第一發朝他倒下的地方（他自己在右側），後兩發全隊站在一起，改鎖最近的人〔推論〕。
                if (shot > 0)
                    Retarget();
                if (target < 0)
                    return;
                Chase(double.MaxValue);
                caster = Helper(WealData.Boss, heading);
                caster.BeginCastUntargeted(Beam(43937), new Vector3(WealData.Boss, 0), (float)heading);
                Turn(heading);
            }, "龍閃炮鎖定方向");
            timeline.At(zero + WealData.FirstHit(shot) - WealData.PoseBefore, () => Gesture(Boss, 43872, heading), "龍閃炮開炮動作");
            timeline.At(zero + WealData.FirstHit(shot) + WealData.PoseAfter, () => Gesture(Boss, 43873, heading), "龍閃炮收炮動作");
            for (var i = 0; i <= WealData.Repeats; i++)
            {
                var index = i;
                var at = zero + WealData.HitAt(shot, i);
                if (i > 0)
                    // 起讀前朝被點名的人再轉一點；他倒下後改追最近的人〔推論：戰報裡有 2 次目標不動後光束轉向別人〕。
                    timeline.At(at - WealData.AimLag, () =>
                    {
                        if (Finished || target < 0)
                            return;
                        Retarget();
                        if (target < 0)
                            return;
                        Chase(WealData.Turn);
                        Turn(heading);
                    }, "龍閃炮轉向");
                timeline.At(at, () =>
                {
                    if (Finished || target < 0)
                        return;
                    var strike = Strike.Rect(WealData.Name, index == 0 ? 43937u : 43938u, 0, 0, WealData.Boss, heading, WealData.Length, WealData.Width);
                    PunishStruck(WealData.Name, Hit(strike, index == 0 && caster != null ? caster : Helper(WealData.Boss, heading)));
                    TouchCrystals(strike, CrystalData.LaserDelay);
                }, WealData.Name + "判定");
            }

            void Retarget()
            {
                if (!IsAlive(target))
                    target = AliveSlots.OrderBy(slot => Vector2.Distance(Scene.Party[slot].Pos, WealData.Boss)).DefaultIfEmpty(-1).First();
            }
            void Chase(double limit)
            {
                var wanted = ArkveldArena.HeadingOf(WealData.Boss, Scene.Party[target].Pos);
                heading = limit > Math.PI ? wanted : WealData.NextHeading(heading, WealData.Boss, Scene.Party[target].Pos);
            }
            void Turn(double to) => Boss.ActorMove(new Vector3(WealData.Boss, 0), (float)to);
            ActionDef Beam(uint action) => Define(action, ActionArea.Rectangle(WealData.Length, WealData.Width));
        }
    }

    /// <summary>繁中服分支：鎖哭龍閃・改（往返的十字線）與同時進行的鎖刃敲打。</summary>
    [PhaseSelectionOrder(7)]
    internal sealed class ArkveldCross : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.Cross;
        protected override double Overrun => 0.6;
        public override string Name => "7 鎖哭龍閃・改、鎖刃敲打";
        public override string Description => "十字線從中間往外推、在場邊停一次、折回中央，再往外推一次。先站外側等內線炸完再進內線，外圈時躲鎖刃敲打，線折回時再往中間走。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            Branch(nameof(Shape), "十字線的方向", "正十字（首領在南）", "斜十字（首領在東北，戰報裡沒看過）"), BlowOption(nameof(Blow)));

        [SimOption] public int Shape { get; set; }
        [SimOption] public int Blow { get; set; }
        private bool _diagonal, _leftFirst;

        protected override void Roll()
        {
            Rolls.DiagonalCross = _diagonal = !Fix(Shape, Random.Next(10) != 0);
            _leftFirst = Rolls.Blow(3, Blow);
        }

        protected override void Build(SimTimeline timeline)
        {
            var zero = T(ArkveldSchedule.Cross);
            timeline.At(T(ArkveldSchedule.CrossLeap), () => Leap(CrossData.Site(_diagonal)), "首領跳到場邊");
            timeline.At(zero, () =>
            {
                if (Finished)
                    return;
                var (position, heading) = AtEdge(CrossData.Site(_diagonal));
                PlaceBoss(position, heading);
                BossCast(43943);
                Play(zero, CrossData.Strikes(_diagonal).Where(strike => strike.At < CrossData.Handover));
            }, "鎖哭龍閃・改");
            AddBlow(timeline, zero + CrossData.Blow, _leftFirst, true, walk: false);
            var route = CrossData.Route(ArkveldArena.Center + new Vector2(0, -3), _diagonal, _leftFirst);
            AddRoute(timeline, zero, _ => route, CrossData.Handover, "鎖哭龍閃・改");
        }
    }

    /// <summary>繁中服分支：第二次三連突進。</summary>
    [PhaseSelectionOrder(8)]
    internal sealed class ArkveldLateRush : ArkveldRushBase
    {
        internal override ArkveldSection Section => ArkveldSection.LateRush;
        public override string Name => "8 第二次三連突進";
        public override string Description => "開始時上一段的十字線還有兩輪往外推，先留在中間。" + RushText + "，護龍亂擊之後原地還會再炸半徑 12 的圓，分攤完馬上離開。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(RushOption(nameof(Landing)), FacingOption(nameof(Facing)), SpinOption(nameof(Spin)), ChargeOption(nameof(Charge)), SoloBlowOption(nameof(Blow)));

        [SimOption] public int Landing { get; set; }
        [SimOption] public int Facing { get; set; }
        [SimOption] public int Spin { get; set; }
        [SimOption] public int Charge { get; set; }
        [SimOption] public int Blow { get; set; }
        protected override int Round => 1;

        protected override void Roll()
        {
            Pattern = Fix(Landing, Random.Next(RushData.Patterns));
            Heading = Fix(Facing, Random.Next(8));
            SpinLeft = Fix(Spin, Random.Next(2) == 0);
            BlowLeft = Rolls.Blow(4, Embedded ? 0 : Blow);
            // 單獨練這一段時沒有上一段的結果，十字照紀錄用正的。
            Rolls.DiagonalCross = Rolls.DiagonalCross ?? false;
        }

        protected override void Build(SimTimeline timeline)
        {
            var cross = T(ArkveldSchedule.Cross);
            timeline.At(0, () =>
            {
                Play(cross, CrossData.Strikes(Rolls.DiagonalCross == true).Where(strike => strike.At >= CrossData.Handover));
                MoveAll(_ => Spot(Center, 0.6f), (0.5, 1.6), T(ArkveldSchedule.Rushes[1]) + 2.85, urgent: true);
            }, "還沒結束的十字線");
            AddCombo(timeline, 4, 1, Charge, leave: 2.9);
        }
    }

    /// <summary>繁中服分支：第三輪塔與從場邊推過來的波狀龍閃。</summary>
    [PhaseSelectionOrder(9)]
    internal sealed class ArkveldSideWave : ArkveldSectionPreset
    {
        internal override ArkveldSection Section => ArkveldSection.SideWave;
        public override string Name => "9 護龍共振、場邊波狀龍閃";
        public override string Description => "踩完塔後，波狀龍閃從東邊的場邊往西推，六條線分三批、每批兩條，一路引爆結晶。先記第一批的缺口，外圈和結晶爆完再進安全區，往西走到底。" +
            "接著是鎖刃下揮與鎖刃敲打。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            Branch(nameof(Order), "六條線的先後（由北往南）", SideWaveData.Orders.Select(order => string.Join("、", order.Select(batch => $"第{"一二三"[batch]}批"))).ToArray()),
            ChargeOption(nameof(Charge)), SoloBlowOption(nameof(Blow)));

        [SimOption] public int Order { get; set; }
        [SimOption] public int Charge { get; set; }
        [SimOption] public int Blow { get; set; }
        private int _order;
        private bool _leftFirst;

        protected override void Roll()
        {
            _order = Fix(Order, Random.Next(SideWaveData.Orders.Length));
            _leftFirst = Rolls.Blow(5, Embedded ? 0 : Blow);
        }

        protected override void Build(SimTimeline timeline)
        {
            var order = SideWaveData.Orders[_order];
            AddTowers(timeline, T(ArkveldSchedule.Towers[2]), TowerData.EastWest);
            var wave = T(ArkveldSchedule.SideWave);
            timeline.At(wave, () => Play(wave, SideWaveData.Strikes(order), CrystalData.CircleDelay), "場邊波狀龍閃");
            AddRoar(timeline, wave, 43951);
            // 同一批的兩條時間相同，結果只和先後有關，八個人的路線可以各自找。
            AddRoute(timeline, wave, slot => SideWaveData.Route(slot, order), SideWaveData.End, "場邊波狀龍閃");
            timeline.At(wave + SideWaveData.End + 1.2, ClearCrystals, "收走剩下的結晶");
            AddCharge(timeline, T(ArkveldSchedule.Charges[2]), Charge, true, walk: SideWaveData.End - SideWaveData.NextCharge + 0.2);
            AddBlow(timeline, T(ArkveldSchedule.Blows[5]), _leftFirst, true, wait: AfterCircle(2, 5));
        }
    }

    [PhaseSelectionOrder(10)]
    internal sealed class ArkveldLateSiege : ArkveldSiegeBase
    {
        internal override ArkveldSection Section => ArkveldSection.LateSiege;
        public override string Name => "10 第二次兩色突進";
        public override string Description => "首領的起點換成八方隨機，速度也快一點。" + SiegeText + "\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            Branch(nameof(From), "首領的起點", Eight), ColorOption(nameof(Color)), SoloBlowOption(nameof(Blow)));

        [SimOption] public int From { get; set; }
        [SimOption] public int Color { get; set; }
        [SimOption] public int Blow { get; set; }
        private int _start;
        private bool _whiteFirst, _leftFirst;

        protected override void Roll()
        {
            _start = LateSiegeStart(From);
            _whiteFirst = Fix(Color, Random.Next(2) == 0);
            _leftFirst = Rolls.Blow(6, Embedded ? 0 : Blow);
        }

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(ArkveldSchedule.LateSiegeLeap), () => Leap(_start), "首領跳到場邊");
            AddSiege(timeline, T(ArkveldSchedule.LateSiege), _start, !_whiteFirst, true);
            AddBlow(timeline, T(ArkveldSchedule.Blows[6]), _leftFirst, true);
        }
    }

    internal enum ArkveldEnding
    {
        KillDuringEnrage, Wipe
    }

    /// <summary>繁中服分支：最後一次三連突進到狂暴。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class ArkveldFinal : ArkveldRushBase
    {
        internal override ArkveldSection Section => ArkveldSection.Final;
        public override string Name => "11 最後的三連突進到狂暴";
        public override string Description => RushText + "（原地再炸半徑 12 的圓），鎖刃敲打與兩次咆哮後，首領用護龍亂擊讓全隊倒下。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = Choices(
            SoloBranch(nameof(From), "首領的起點", Eight), RushOption(nameof(Landing)), FacingOption(nameof(Facing)), SpinOption(nameof(Spin)), ChargeOption(nameof(Charge)), BlowOption(nameof(Blow)),
            new ComboBoxOption<ArkveldEnding>(nameof(Ending), "結尾", ArkveldEnding.KillDuringEnrage, new Map<ArkveldEnding>
            {
                [ArkveldEnding.KillDuringEnrage] = "狂暴讀條中擊倒首領",
                [ArkveldEnding.Wipe] = "狂暴讀完，全滅"
            }, "勾選「依傷害輸出扣血」時不看這個選項：血量打完就擊倒，狂暴讀完還沒倒就全滅。後半完整與整場完整也沿用這個選項。"));

        [SimOption] public int From { get; set; }
        [SimOption] public int Landing { get; set; }
        [SimOption] public int Facing { get; set; }
        [SimOption] public int Spin { get; set; }
        [SimOption] public int Charge { get; set; }
        [SimOption] public int Blow { get; set; }
        [SimOption] public ArkveldEnding Ending { get; set; }
        protected override int Round => 2;
        private int _start;
        protected override int StartSite => _start;

        protected override void Roll()
        {
            // 從上一次兩色突進的起點對面開始〔FF Logs：9 場〕。
            _start = Embedded || From == 0 ? (LateSiegeStart(0) + 4) % 8 : From - 1;
            Rolls.LateSiegeStart = (_start + 4) % 8;
            Pattern = Fix(Landing, Random.Next(RushData.Patterns));
            Heading = Fix(Facing, Random.Next(8));
            SpinLeft = Fix(Spin, Random.Next(2) == 0);
            BlowLeft = Rolls.Blow(7, Blow);
        }

        protected override void Build(SimTimeline timeline)
        {
            timeline.At(T(ArkveldSchedule.FinalLeap), () => Leap(_start), "首領跳到場邊");
            AddCombo(timeline, 7, 3, Charge);
            timeline.At(T(ArkveldSchedule.LastWave), () => Gesture(Boss, 43859), "首領聚氣");
            var enrage = T(ArkveldSchedule.Enrage);
            timeline.At(enrage, () =>
            {
                PinBoss();
                BossCast(43954);
            }, "狂暴讀條");
            if (!DamageActive && Ending == ArkveldEnding.KillDuringEnrage)
                timeline.At(enrage + 4, () =>
                {
                    if (Finished)
                        return;
                    _host.LogSim("首領在狂暴讀條中被擊倒。");
                    BossDefeated();
                }, "擊倒首領");
            else
            {
                timeline.At(enrage + ArkveldSchedule.FuryFirst, () => RaidHit(43935), "狂暴第一下");
                timeline.At(enrage + ArkveldSchedule.FurySecond, () => RaidHit(44792), "狂暴第二下");
                timeline.At(enrage + ArkveldSchedule.EnrageThird, () =>
                {
                    if (Finished)
                        return;
                    // 規則 1：狂暴時間到，全員陣亡。
                    Raidwide(44878);
                    Kill(AliveSlots.ToArray(), "狂暴");
                }, "狂暴");
            }
        }
    }
}
