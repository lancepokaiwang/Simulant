using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game;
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

namespace Simulant.Content.U7a.Presets
{
    internal enum CrystalDebuff
    {
        [RandomEnum(RandomRed, RandomBlue)]
        Random,
        [RandomEnum(RedWind, RedIce)]
        RandomRed,
        [RandomEnum(BlueWater, BlueEarth, BlueDark, BlueIce)]
        RandomBlue,
        RedWind,
        RedIce,
        BlueWater,
        BlueEarth,
        BlueDark,
        BlueIce
    }

    internal enum CrystalWave
    {
        [RandomEnum(LeftUp, LeftDown, RightUp, RightDown)]
        Random,
        LeftUp,
        LeftDown,
        RightUp,
        RightDown
    }

    internal enum CrystalPurple
    {
        [RandomEnum(MainDiagonal, AntiDiagonal)]
        Random = -1,
        MainDiagonal = 0,
        AntiDiagonal
    }

    internal enum CrystalSolution
    {
        Knockback,
        YAntiKnockback
    }

    // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P4 第 6 頁）：兩次死亡輪迴（四連分攤）的分組。
    internal enum AkhMornSplit
    {
        /// <summary>4＋4：MT 組（MT、H1、D1、D3）接希瓦、ST 組接暗之巫女（原作者）。</summary>
        FourFour,
        /// <summary>〔攻略〕1＋7：第一次 MT 單吃、第二次 ST 單吃，另一坦帶其餘六人。</summary>
        OneSeven
    }

    [PhaseSelectionOrder(4.2)]
    internal sealed class P42时间结晶 : SimPresetBase<Scene>
    {
        public override int TerritoryId => 1238;
        public override string Name => "P4-2 時間結晶";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 15);
        public override PhaseData Phase => Scene.P4;
        public override int Level => 100;
        public override WaymarkLayout Waymarks => Scene.Waymarks;
        public override string Description => 
            "紅色同點名按優先順序，高左低右；\n" +
            "藍色固定土水冰暗分別標記 1、2、3、4，面朝南側從左至右吃白圈。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<CrystalSolution>(nameof(Solution), "解法", CrystalSolution.YAntiKnockback,
                new Map<CrystalSolution>
            {
                [CrystalSolution.Knockback] = "正攻擊退", [CrystalSolution.YAntiKnockback] = "Y 字防擊退逃課"
            }),
            new ComboBoxOption<string>(nameof(RedPriority), "紅組優先順序", DefaultRedPriority,
                new Map<string>
                {
                    ["12345678"] = "MT-D4", 
                    ["34125678"] = "H1 H2 MT ST D1-4（國服）",
                    ["43215678"] = "H2 H1 ST MT D1-4（美服）", 
                    ["23184567"] = "H1 MT ST D1-4 H2（日服）"
                },
                "紅冰、紅風各自比較優先順序，高優先順序去左，低優先順序去右。"),
            new ComboBoxOption<CrystalDebuff>(nameof(InitialDebuff), "初始點名", CrystalDebuff.Random,
                new Map<CrystalDebuff> {
                    [CrystalDebuff.Random] = "全隨機",
                    [CrystalDebuff.RandomRed] = "隨機紅龍",
                    [CrystalDebuff.RandomBlue] = "隨機藍龍",
                    [CrystalDebuff.RedWind] = "紅龍 + 黑暗暴風（風）",
                    [CrystalDebuff.RedIce] = "紅龍 + 黑暗冰封（冰）",
                    [CrystalDebuff.BlueWater] = "藍龍 + 黑暗狂水（水）",
                    [CrystalDebuff.BlueEarth] = "藍龍 + 黑暗神聖（土）",
                    [CrystalDebuff.BlueDark] = "藍龍 + 暗炎噴發（暗）",
                    [CrystalDebuff.BlueIce] = "藍龍 + 黑暗冰封（冰）"
                }),
            new ComboBoxOption<CrystalWave>(nameof(Wave), "光波起始方向", CrystalWave.Random,
                new Map<CrystalWave>
                {
                    [CrystalWave.Random] = "隨機", 
                    [CrystalWave.LeftUp] = "左 - 上", 
                    [CrystalWave.LeftDown] = "左 - 下",
                    [CrystalWave.RightUp] = "右 - 上", 
                    [CrystalWave.RightDown] = "右 - 下"
                }),
            new ComboBoxOption<CrystalPurple>(nameof(Purple), "紫線方向", CrystalPurple.Random,
                new Map<CrystalPurple>
                {
                    [CrystalPurple.Random] = "隨機", 
                    [CrystalPurple.MainDiagonal] = "主斜向（＼）", 
                    [CrystalPurple.AntiDiagonal] = "副斜向（／）"
                }),
            U7aExerciseOptions.FastOpeningOption(),
            // 繁中服分支新增，依日野巨集「青 Debuff：attack me 巨集」。
            // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P4）。第一次在「P4 完整」裡判定，第二次在本預設結尾（只有演出）。
            new ComboBoxOption<AkhMornSplit>(nameof(AkhMornGroups), "死亡輪迴（四連）分組", AkhMornSplit.FourFour, new Map<AkhMornSplit>
            {
                [AkhMornSplit.FourFour] = "4＋4（MT 組／ST 組）",
                [AkhMornSplit.OneSeven] = "1＋7（第一次 MT 單吃、第二次 ST 單吃）"
            }, "第一次死亡輪迴在「P4 完整」裡（光與暗的龍詩之後）判定，第二次在本預設結尾（只有演出）。"),
            new CheckBoxOption(nameof(SelfMark), "藍色點名自己標記（自標）", false,
                "勾選時，藍色四人的 1 到 4 號標記順序隨機，模擬實戰中各自按巨集、先按先標；你拿到幾號每場不同，照頭上的號碼吃對應的白圈。" +
                "取消勾選時是原本的做法：土、水、冰、暗固定標 1、2、3、4。")
        };

        [SimOption(IsOptional = true)]
        internal bool SelfMark { get; set; }

        [SimOption(IsOptional = true)]
        internal AkhMornSplit AkhMornGroups { get; set; }

        [SimOption]
        internal CrystalSolution Solution { get; set; }

        [SimOption]
        internal CrystalDebuff InitialDebuff { get; set; }

        [SimOption]
        internal string RedPriority { get; set; } = DefaultRedPriority;

        [SimOption]
        internal CrystalWave Wave { get; set; }

        [SimOption]
        internal CrystalPurple Purple { get; set; }

        [SimOption]
        internal bool FastOpening { get; set; }

        // 繁中服分支：本預設不經過 U7aPreset，要自己設定。串接時零點由 EmbedInto 設定，跟著子時間軸會用到 P4 開頭的零點，龍頭位置就錯了。
        private protected override bool ClockFollowsSubTimeline => false;

        protected override Scene CreateScene(SimEntityManager entities) => new Scene(_host, entities);
        private new const int HelperCount = 19;
        private const double DefaultHoldUntil = 120;
        private readonly SimActor[] _sand = new SimActor[6], _heads = new SimActor[2];
        private readonly EventObject[] _puddles = new EventObject[4];
        private readonly Vector2[] _puddlePositions = new Vector2[4];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];
        private readonly bool[] _cleansed = new bool[8], _taken = new bool[4];
        private readonly int[] _headHits = new int[2];
        private readonly HashSet<int> _marked = new HashSet<int>();
        private int[] _firstFront;
        private bool _markersOwned;
        private int _mistakes;

        // 繁中服分支（2026-12-15）：首領傷害（實驗性）。本預設不是 U7aPreset 的子類別，所以經由串接它的預設（P4 完整）結算：
        // 那邊有首領傷害的狀態（P4 完整呼叫 StartIncoming(4)，全程時狀態在最上層，經由 _root 共用）。單獨練習時沒有這個選項，_incomingHost 是 null，不做事。
        private U7aPreset _incomingHost;

        /// <summary>首領傷害：見 U7aPreset.IncomingHit。source＝出招的首領（暗之巫女的招式傳 Scene.Oracle，冰巫女的傳 Scene.Shiva）。</summary>
        /// <summary>首領傷害是否開啟（單獨練習時沒有串接它的預設，一律 false）；建立時間軸時用來決定要不要排首領傷害的節點。</summary>
        private bool IncomingActive => _incomingHost != null && _incomingHost.IncomingEnabled;

        private void IncomingHit(ActionId action, IEnumerable<SimActor> hit, SimActor source = null)
            => _incomingHost?.IncomingHit(action, hit, source);

        protected override void BuildTimeline(SimTimeline timeline)
        {
            PrepareAssignments();
            timeline.At(0, () => PrepareParty(PrepareActors), "準備時間結晶小隊");
        }

        private void PrepareAssignments()
        {
            // 希瓦和盖娅的敌对列表编号为 V、W，沙漏和龙头顺延。
            Scene.StartEnemyListLettersAt('V');
            AssignPositions(Self, InitialDebuff, Wave, Purple, Random, RedPriority);
            // 繁中服分支新增（自標）：標記順序改成隨機。BlueOrder 的第幾位就是幾號標記、吃幾號白圈，其他地方只把它當成藍色四人的名單。
            if (SelfMark)
            {
                BlueOrder = BlueOrder.OrderBy(_ => Random.Next()).ToArray();
                _host.LogSim("時間結晶（自標）：藍色標記 1 到 4 號依序是 " + string.Join("、", BlueOrder.Select(slot => Roles[slot])) + "。");
            }
        }

        // ── 作為「P4 完整」的子段落執行（繁中服分支新增，2026-12-12）──
        // 本預設不是 U7aPreset 的子類別，所以另外提供一組串接用的入口；單獨執行時的流程沒有改變。
        /// <summary>為 true 時本預設由「P4 完整」串接執行：首領、聖龍、水晶與輔助施法者沿用前一段的，結束時不凍結小隊。</summary>
        internal bool Embedded { get; private set; }
        internal const int EmbedHelperCount = HelperCount;

        /// <summary>採用父預設的執行環境，以及使用者單獨練習本預設時存下的選項（職能與示範模式以父預設為準）。</summary>
        /// <param name="adjust">讀入存下的選項之後執行，用來改掉部分選項（全程的攻略方式，繁中服分支 2026-12-12）。</param>
        internal void Embed(SimPresetBase<Scene> parent, Action adjust = null)
        {
            AdoptRuntime(parent);
            LoadSavedOptions();
            adjust?.Invoke();
            AdoptRuntime(parent);
            FastOpening = false;
            Embedded = true;
            // 繁中服分支（2026-12-15）：首領傷害經由串接的預設結算（見 _incomingHost）。
            _incomingHost = parent as U7aPreset;
            PrepareAssignments();
        }

        /// <summary>只生成本段自己的沙漏。</summary>
        internal void EmbedActors(Action ready) => SpawnSand(SimScene.WhenAllActorsReady(_sand.Length, ready));

        /// <summary>把本段排進父時間軸：offset 為本段零點（雙讀條開始）相對父零點的秒數。</summary>
        internal void EmbedInto(SimTimeline timeline, SimPresetBase<Scene> parent, double offset)
        {
            Origin = parent.Origin + offset;
            // 繁中服分支（重播跳轉）：本段的節點包上段落閘門（見 U7aPreset.EmbedInto）。
            timeline.At(offset, SegmentGate.Wrap(new SimTimeline()
                .At(0, FaceBosses, "時間結晶：雙首領各自面向")
                .At(0, BuildMechanicTimeline()), Segment));
        }

        internal void EmbedStop() => OnStop();

        private void PrepareActors()
        {
            PlaceParty(_ => Circle(Center, 5));

            var actorReady = WhenActorsReady(1 + _sand.Length + HelperCount, 3, BeginEncounter, "開始時間結晶雙讀條");

            Scene.PrepareCrystallizeTime(actorReady);
            SpawnSand(actorReady);
            Scene.SpawnHelpers(HelperCount, new Vector3(Center, 0), actorReady);
        }

        private void SpawnSand(Action actorReady)
        {
            for (var i = _sand.Length - 1; i >= 0; i--)
            {
                var index = i;
                Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17837,
                    BNpcNameId = 9823,
                    LayoutId = 0xA55C04,
                    Pos = new Vector3(Hourglass(i), 0),
                    Heading = πf
                }, actor =>
                {
                    _sand[index] = actor;
                    actor.Entity.DisableDraw();
                    actorReady();
                });
            }
        }

        private void BeginEncounter()
        {
            // 快速开场缩短等待，时间轴节点、走位期限与龙头轨迹仍共用同一零点。
            BeginTimeline(FastOpening ? -9 : 0);
            FaceBosses();
            Scene.PlayMapEffect(0x2E, 2);
            _host.LogSim($"[時間結晶] 你的職能為 {Roles[Self]}，點名為 {Label(Debuffs[Self])}。");
            EnterCombatUnlessCountingDown();
            PlayFromOrigin(BuildMechanicTimeline());

            Poll(0.1, CheckArena, "電網即死檢查");
        }

        private void FaceBosses()
        {
            Scene.SetCombatTarget(Scene.Shiva);
            // 双读条时南侧希瓦面朝南，中央暗之巫女面朝北。（上游 addb485：首領目標一律跟著一仇，不再以自身為目標）
            Scene.Shiva.FaceNetwork(0);
            Scene.Oracle.FaceNetwork(πf);
        }

        private void SpawnHeads()
        {
            // 沙漏连线后直接生成可见的龙头。
            for (var i = _heads.Length - 1; i >= 0; i--)
            {
                var index = i;
                Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17836,
                    BNpcNameId = 9323,
                    LayoutId = 0xA55C03,
                    EnemyListVisibility = true,
                    Pos = new Vector3(i == 0 ? 98 : 102, 87, 0),
                    Heading = (i == 0 ? -90f : 90f).Deg()
                }, actor => _heads[index] = actor, timeoutSeconds: 3);
            }
        }

        private SimActor MoveHelper(int index, Vector2 position, float heading = 0)
        {
            var actor = Scene.Helpers[index];
            actor.ActorMove(new Vector3(position, 0), heading, 0);
            return actor;
        }

        private void Effect(int helper, ActionId action, int target, IEnumerable<SimActor> hitTargets = null)
            => MoveHelper(helper, Scene.Party[target].Pos).ExecuteActionEffect(action, Scene.Party[target], hitTargets: hitTargets);
        private void Status(int slot, StatusId id, float seconds) => Scene.Party[slot].SetStatus(id, seconds, 0, Scene.Oracle);
        private void ClearStatus(int slot, StatusId id) => Scene.Party[slot].RemoveStatus(id);

        private void Assign()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var debuff = Debuffs[slot];
                Status(slot, DebuffStatus(debuff), debuff == CrystalDebuff.BlueWater ? 12 : debuff == CrystalDebuff.BlueEarth ? 17 : 14);
                Status(slot, DragonCurseStatus(slot), debuff == CrystalDebuff.RedIce ? 17 : 40);
                Status(slot, StatusId.延迟咏唱回返_时间结晶, 33);
                // 头顶计时图标由无名状态独立控制，持续到碎灵一击之后。
                Status(slot, StatusId.延迟咏唱_计时, 37);
            }

            foreach (var slot in Enumerable.Range(0, 8).OrderBy(_ => Random.Next()).Take(3))
                Status(slot, StatusId.延迟咏唱寂灭, 31);

            _markersOwned = true;

            for (var i = 0; i < 4; i++)
                Scene.Mark((MarkerType)i, Scene.Party[BlueOrder[i]]);

            MoveAll(Initial, SandHits[0] - 1.2, DefaultHoldUntil);
        }

        protected override void OnStop()
        {
            if (!_markersOwned || Scene.Oracle == null || !Scene.Oracle.IsActive)
                return;

            var failures = new List<Exception>();
            for (var i = 1; i <= 4; i++)
                try
                {
                    Scene.ClearMark((MarkerType)(i - 1));
                }
                catch (Exception ex)
                {
                    failures.Add(ex);
                }

            if (failures.Count != 0)
                throw new AggregateException("時間結晶標記清除失敗。", failures);

            _markersOwned = false;
        }

        private new void Report(MechanicError error, CheckResult result = null)
        {
            _mistakes++;

            foreach (var slot in error.Offenders)
                if (_marked.Add(slot))
                    VfxManager.ShowLockOn(Scene.Party[slot].Address, "m0489trg_b0c");

            var message = FormattableString.Invariant($"[時間結晶] {Now:0.000} 秒：") + error.Format(Self, slot => Roles[slot]);
            _host.LogWarning(message);

            try
            {
                GameChat.SendEcho(message, playSound: true);
                if (result != null)
                    result.FailureReported = true;
            }
            catch (Exception ex)
            {
                _host.LogWarning("[時間結晶] 默語提示傳送失敗：" + ex.Message);
            }
        }

        private readonly double[] _puddleReadyAt = new double[4];

        private AreaCheck Targeted(string name, ActionId action, int target, int[] expected, int helper,
            ActionArea? area = null, Action<CheckResult> visual = null)
        {
            var mechanic = new AreaCheck(name, area ?? ActionArea.FromAction(action), centerSlot: target)
            {
                RequiredPlayers = expected.Length,
                Rule = members => AreaCheck.CheckPartyAssignment(members, expected)
            };
            return WithTargetEffects(mechanic, action, target, expected, helper, visual);
        }

        private AreaCheck WithTargetEffects(AreaCheck mechanic, ActionId action, int target, int[] expected, int helper,
            Action<CheckResult> visual = null)
        {
            mechanic.Visual = result =>
            {
                // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。用到這裡的招式（黑暗狂水 40271、黑暗神聖 40277、暗炎噴發 40274、
                // 黑暗暴風 40280、碎靈一擊 40289）紀錄裡都是暗之巫女（或她的輔助）放的〔FF Logs〕，所以首領方的減傷讀暗之巫女。
                IncomingHit(action, result.HitActors, Scene.Oracle);
                if (action == ActionId.黑暗狂水_分摊 || action == ActionId.黑暗神圣)
                    死亡刻印.ApplyIfUnderfilled(result, expected.Length, Scene.Oracle);
                if (visual != null)
                    visual(result);
                else
                    Effect(helper, action, target, result.HitActors);
            };
            mechanic.Failed = result =>
            {
                Report(result.DescribeFailure(mechanic.Name, expected, target)
                    .WithAttribution(Responsible(result, expected, target), target == Self ? "可能是自身站歪了" : null), result);
                // 水晶被擊碎時 ProtectCrystal 會替換此回呼，仍維持致命失敗。
                if (!U7aPreset.DeathOnFailure || !result.UnderfillPenaltyApplied)
                    return;
                result.ContinueAfterFatal = true;
                if (result.PenaltyDeaths.Count == 0)
                    return;
                if (_incomingHost != null)
                {
                    _incomingHost.Kill(result.PenaltyDeaths);
                    return;
                }
                foreach (var slot in result.PenaltyDeaths)
                {
                    var actor = Scene.Party[slot];
                    if (!actor.IsActive || actor.Entity.Hp == 0)
                        continue;
                    actor.TakeDamage(actor.Entity.Hp);
                    Scene.EntityManager.ClearStatusesOnDeath(actor);
                    _host.LogSim($"{Roles[slot]} 破滅刻印疊至兩層，陣亡。");
                }
                if (!Scene.Party.Any(actor => actor.IsActive && actor.Entity.Hp != 0))
                    throw new SimMechanicFailedException("全滅", "全員陣亡。");
            };
            return ProtectCrystal(mechanic, target);
        }

        private AreaCheck ProtectCrystal(AreaCheck mechanic, int target)
            => Scene.Crystal.Protect(mechanic, target, Self, Report);

        private int[] Responsible(CheckResult result, int[] expected, int target)
        {
            var actual = result.Participants.Select(m => m.Slot).ToArray();

            // 固定假队员作为参照；只有实际漏参与、多参与或自身点名覆盖错误时才归因给玩家。
            if (expected.Contains(Self) != actual.Contains(Self) || target == Self)
                return new[]
                {
                    Self
                };

            return Array.Empty<int>();
        }

        private AreaCheck Avoid(string name, ActionArea area, Vector2 center, float heading = 0, int? target = null)
            => new AreaCheck(name, area, center)
            {
                Heading = heading,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Failed = result =>
                {
                    Report(result.DescribeFailure(name, Array.Empty<int>(), target)
                        .WithAttribution(result.Participants.Select(m => m.Slot), "自身進入傷害範圍"), result);
                    if (!U7aPreset.DeathOnFailure)
                        return;
                    foreach (var member in result.Participants)
                    {
                        if (!member.Actor.IsActive || member.Actor.Entity.Hp == 0)
                            continue;
                        ClearStatus(member.Slot, StatusId.伤害降低);
                        member.Actor.SetStatus(StatusId.伤害降低, FruFailureRules.PenaltySeconds, 0xA6, Scene.Oracle);
                    }
                }
            };

        private void ResolveSand(int wave)
        {
            Scene.Run(new CheckGroup(Enumerable.Range(0, 6).Where(i => HourglassWave(i) == wave)
                .Select(i => Avoid($"第 {wave + 1} 組沙漏", ActionArea.FromAction(ActionId.巨漩涡), Hourglass(i))))
            {
                Name = "沙漏範圍判定"
            });
        }

        private void ResolveWave(int wave, int step) => Scene.Run(Avoid($"第 {wave + 1} 組光波第 {step + 1} 次",
            ActionArea.FromAction(step == 0 ? ActionId.光之巨浪_首段 : ActionId.光之巨浪_后续), WavePosition(wave, step), WaveHeading(wave)));
        private void ResolveWater()
        {
            var slot = Slot(CrystalDebuff.BlueWater);
            var expected = WaterGroup;
            var water = 黑暗狂水.CreateStack(Scene, "黑暗狂水四人分攤", slot, expected);
            Scene.Run(WithTargetEffects(water, ActionId.黑暗狂水_分摊, slot, expected, 0));
        }

        private void ResolveEarth()
        {
            var slot = Slot(CrystalDebuff.BlueEarth);
            ClearStatus(slot, StatusId.延迟咏唱黑暗神圣);
            Scene.Run(Targeted("黑暗神聖五人分攤", ActionId.黑暗神圣, slot, EarthGroup, 0));
        }

        private void ResolveIceWindDark()
        {
            foreach (var slot in WaterGroup.Where(i => !IsRed(i) && IsSimulated(i)))
                Scene.Party[slot].StopMoving();

            var mechanics = new List<SimCheck>();

            for (var slot = 0; slot < 8; slot++)
            {
                var target = slot;
                var debuff = Debuffs[slot];

                if (debuff == CrystalDebuff.BlueWater || debuff == CrystalDebuff.BlueEarth)
                    continue;

                ClearStatus(slot, DebuffStatus(debuff));

                if (debuff == CrystalDebuff.BlueDark)
                    mechanics.Add(Targeted("暗炎噴發分散", ActionId.暗炎喷发_结算, slot, new[]
                    {
                    slot
                    }, slot));
                else if (debuff == CrystalDebuff.RedWind)
                {
                    var expected = RedSide[slot] == -NorthSlowSide ? WaterGroup : new[]
                    {
                        slot
                    };
                    var mechanic = Targeted("黑暗暴風擊退", ActionId.黑暗暴风, slot, expected, slot, ActionArea.Circle(15));
                    var visual = mechanic.Visual;

                    mechanic.Visual = result =>
                    {
                        var center = Scene.Party[target].Pos;
                        visual(result);
                        SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.Radial(center, 30, 0.8f),
                            exclude: Scene.Party[target], suspendFor: 0.9);
                    };

                    mechanics.Add(mechanic);
                }
                else
                {
                    // 技能表缺少预兆行。内圈半径指定为 3 米，外圈半径从技能表读取。
                    var mechanic = Avoid(Roles[slot] + " 的黑暗冰封", ActionArea.FromAction(ActionId.黑暗冰封, innerRadius: 3), Scene.Party[slot].JudgementPosition, target: slot);
                    mechanic.Visual = result => Effect(target, ActionId.黑暗冰封, target, result.HitActors);
                    mechanics.Add(ProtectCrystal(mechanic, slot));
                }
            }

            Scene.Run(new CheckGroup(mechanics)
            {
                Name = "冰風暗同時結算"
            });
        }

        private bool WatchHeads()
        {
            var time = Now;

            if (time > 50.8)
                return false;

            for (var index = 0; index < 2; index++)
            {
                if (_heads[index] == null || _headHits[index] >= 2)
                    continue;

                var side = index == 0 ? -1 : 1;
                var position = HeadPosition(side, time);
                _heads[index].ActorMove(new Vector3(position, 0), (float)position.HeadingTo(HeadPosition(side, time + 0.1)), 30);
                var radius = _headHits[index] == 0 ? 2f : 1f;
                var touched = FindContact(position, radius, slot => !(_cleansed[slot] && IsRed(slot)));

                if (touched.HasValue)
                    TouchHead(index, touched.Value, position);
            }

            for (var index = 0; index < 4; index++)
            {
                if (_puddles[index] == null || _taken[index] || time < _puddleReadyAt[index])
                    continue;

                var touched = FindContact(_puddlePositions[index], 1, slot => !_cleansed[slot] && !IsRed(slot));

                if (touched.HasValue)
                    TakePuddle(index, touched.Value);
            }

            return true;
        }

        private int? FindContact(Vector2 center, float radius, Func<int, bool> eligible)
            => Enumerable.Range(0, Scene.Party.Count).Where(eligible)
                .Select(slot => (Slot: slot, Position: Scene.Party[slot].JudgementPosition))
                .Where(member => Distance(member.Position, center) <= radius)
                .OrderBy(member => Vector2.DistanceSquared(member.Position, center))
                .Select(member => (int?)member.Slot).FirstOrDefault();

        private void TouchHead(int head, int slot, Vector2 center)
        {
            var side = head == 0 ? -1 : 1;
            var expected = Red(_headHits[head] == 0 ? CrystalDebuff.RedIce : CrystalDebuff.RedWind, side);
            var area = ActionArea.FromAction(ActionId.圣龙气息);
            var name = $"{Roles[slot]} 的第 {_headHits[head] + 1} 次龍頭接觸爆炸";

            Scene.Run(ProtectCrystal(new AreaCheck(name, area, center)
            {
                RequiredPlayers = 1,
                Rule = members => slot != expected ? "該龍頭應由 " + Roles[expected] + " 接觸。" : null,
                Visual = result =>
                {
                    // 辅助施法者立即定位到本次碰撞处；ActorMove 的插值尚未结束时不能播放原地特效。
                    var helper = Scene.PlaceHelper(16 + head, center);
                    // 圣龙气息按 ActionEffect8 写入日志，单人命中也记录 16 行。
                    helper.Execute(ActionId.圣龙气息, result.HitActors, packetTargetCapacity: 8);
                    // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕聖龍吐息 40241，施放者多數是龍頭（不是暗之巫女的輔助），算冰巫女的。
                    IncomingHit(ActionId.圣龙气息, result.HitActors, Scene.Shiva);
                },
                Failed = result =>
                {
                    var extra = result.Participants.Where(m => m.Slot != slot).Select(m => m.Slot).ToArray();
                    var wrongTarget = slot != expected;
                    // 点名身份相符不等于处理正确；自身撞头波及假队员时，不能反过来归责受击者。
                    var offenders = wrongTarget || slot == Self ? new[] { slot } : extra;
                    var detail = wrongTarget ? "該次龍頭應由 " + Roles[expected] + " 接觸" :
                        Roles[slot] + " 接觸了分配給自己的龍頭，但本次處理失敗";
                    if (extra.Length != 0)
                        detail += "；接觸爆炸波及 " + string.Join(" ", extra.Select(i => Roles[i]));

                    var selfHint = slot != Self ? "自身未避開龍頭爆炸" : wrongTarget ? "自身接觸了其他隊員應處理的龍頭" :
                        "自身可能接觸龍頭過晚或接觸位置不當，導致爆炸波及隊友或水晶";

                    Report(result.DescribeFailure(name, new[] { expected }, slot)
                        .WithDetail(detail)
                        .WithAttribution(offenders, selfHint), result);
                },
                Succeeded = result =>
                {
                    CleanseDragonCurse(slot);
                    _headHits[head]++;

                    if (_headHits[head] == 2)
                    {
                        _heads[head].Execute(ActionId.龙头_退场);
                        Scheduler.ScheduleAfter(0.7, () =>
                        {
                            _heads[head].Entity.DisableDraw();
                            _heads[head].SetEnemyListVisibility(false);
                        }, "龍頭消失", finishOnMechanicFailure: true);
                        PlayRoute(slot, RedWindRoute(Scene.Party[slot].Pos, Now), "紅風撞頭後沿南側撤離");
                    }
                    else
                    {
                        _heads[head].ActorControl(Simulant.Game.ActorControlCategory.SetModelScale, 4);
                        PlayRoute(slot, RedIceRoute(side, Now), "紅冰撞頭後撤離");
                    }

                    var number = PuddleNumber(slot);
                    Scheduler.ScheduleAfter(1, () => SpawnPuddle(number, center), "龍頭留下白圈");
                }
            }, slot));
        }

        private void SpawnPuddle(int number, Vector2 center)
        {
            var index = number - 1;
            _puddlePositions[index] = center;
            _puddles[index] = Scene.SpawnEObj(new EventObjectSpawnSpec
            {
                Index = (byte)index,
                BaseId = 0x1EBD41,
                TargetableFlags = 5,
                EventId = 0x800375BF,
                Pos = new Vector3(center, 0),
                Arg = (uint)(0x500003 + index * 0x10000)
            });
            // 从实际生成完成起计时，前两秒只显示白圈，不接受接触。
            _puddleReadyAt[index] = Now + 2;
        }

        private void TakePuddle(int index, int slot)
        {
            _taken[index] = true;
            CleanseDragonCurse(slot);
            Scene.RemoveEObj(_puddles[index], exitState: 7, duration: 2, name: "回收已消退的白圈");

            if (slot != BlueOrder[index])
            {
                Report(MechanicError.Targeted($"{index + 1} 號白圈", new[]
                {
                    BlueOrder[index]
                }, new[]
                {
                    slot
                }, slot)
                    .WithAttribution(new[]
                {
                    slot
                }, "自身吃了其他編號的白圈"));
                throw new SimMechanicFailedException("白圈分配", "藍色隊員未按頭標吃圈。");
            }

            if (IsSimulated(slot))
            {
                // 光波还未离开右侧时先等候，之后跨进已爆炸的条带；南侧圈要在纵向第一道前撤出。
                var leave = LeavePuddle(Scene.Party[slot].Pos, Now);
                PlayRoute(slot, new[] { leave }, "吃白圈後撤出下一道光波");
            }
        }

        private StatusId DragonCurseStatus(int slot) => IsRed(slot) ? StatusId.圣龙爪 : StatusId.圣龙牙;

        private void CleanseDragonCurse(int slot)
        {
            _cleansed[slot] = true;
            ClearStatus(slot, DragonCurseStatus(slot));
        }

        private void CheckCleansed(IEnumerable<int> slots, string name)
        {
            var missing = slots.Where(slot => !_cleansed[slot]).ToArray();

            if (missing.Length == 0)
                return;

            Report(MechanicError.Rule(name, missing, "倒計時結束前未解除龍咒。")
                .WithAttribution(missing, "自身沒有及時撞龍頭或吃白圈"));
            throw new SimMechanicFailedException(name, "龍咒尚未解除。");
        }

        private bool CheckArena()
        {
            var outside = Enumerable.Range(0, 8).Where(i => Vector2.DistanceSquared(Scene.Party[i].JudgementPosition, Center) > 400).ToArray();
            if (outside.Length != 0)
            {
                foreach (var slot in outside)
                    Report(MechanicError.Boundary("電網", slot));

                throw new SimMechanicFailedException("電網即死", "有人觸碰場外電網。", alreadyReported: true);
            }

            return true;
        }

        /// <summary>繁中服分支（2026-12-26）：無盡頓悟打誰，由「P4 完整」指定（希瓦的一仇）；單獨練習時照原作者固定打 MT。</summary>
        internal Func<int> MornAfahTarget { get; set; }

        private void PlayStackHit(ActionId action, int target, PartySnapshot snapshot)
        {
            var hits = snapshot.InArea(ActionArea.FromAction(action), snapshot.Get(target).Position);
            Effect(target, action, target, hits.Select(member => member.Actor));
            // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕死亡輪迴（暗結算）40303 是暗之巫女、
            // 死亡輪迴（光結算）40248 與無盡頓悟（光結算）40250 是冰巫女。
            IncomingHit(action, hits.Select(member => member.Actor).ToArray(), action == ActionId.死亡轮回_暗结算 ? Scene.Oracle : Scene.Shiva);
        }

        private void ResolveSpiritTaker()
        {
            var hit = new 碎灵一击(Scene, Self, Random);
            var target = hit.Target;
            var mechanic = Targeted(碎灵一击.Name, ActionId.碎灵一击_结算, target.Slot, new[] { target.Slot }, 0,
                hit.Area, hit.KnockbackFrom(target.Actor.Pos));
            mechanic.Started = _ => Scene.Oracle.ExecuteActionEffect(ActionId.碎灵一击_结算, target.Actor);
            hit.Resolve(mechanic);
        }

        private void BeginWing(int wave)
        {
            var positions = Scene.Party.Select(actor => actor.JudgementPosition).ToArray();
            var order = FrontFour(positions, wave, wave == 0 ? FirstSide : SecondSide);
            var front = order.Take(4).ToArray();

            // 圣翼演出时锁定前排，命中时再施加易伤和击退。
            SimKnockback.Resolve(Scheduler, Scene.Party, KnockbackEffect.DirectionalFromRow(WaveHeading(wave), 108),
                movementAt: Origin + (wave == 0 ? 54.625 : 59.065),
                beforeMovement: () =>
                {
                    if (wave == 0)
                        _firstFront = front;
                    foreach (var slot in front)
                        Status(slot, StatusId.魔法受伤加重, 6);
                },
                afterMovement: () => CheckWingOrder(wave, order, front), name: "聖翼命中與擊退");
            Scene.Shiva.Execute(ActionId.神圣之翼_击退);
            // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕神聖之翼（擊退）40332，冰巫女，參考那一場兩次都打到 8 人
            // （P4 138.35、142.85＝本段 52.98、57.48；本段的演出 53.241、57.697）。
            IncomingHit(ActionId.神圣之翼_击退, Scene.Party, Scene.Shiva);

            foreach (var actor in Scene.Party)
                actor.SuspendBehavior(wave == 0 ? 6.9 : 2.4);
        }

        private void CheckWingOrder(int wave, int[] order, int[] front)
        {
            var tankCount = IsY && wave == 1 ? 2 : 1;
            var wrongTank = !WingTanksCorrect(order, wave);
            // Y 字的重复前排伤害按已有减伤处理，只检查第一次首位、第二次前两位的坦克。
            var repeated = wave == 0 || IsY ? Array.Empty<int>() : front.Intersect(_firstFront).ToArray();

            // 先提交全队击退动画，再报告排队错误。
            if (wrongTank || repeated.Length != 0)
            {
                var offenders = repeated.Concat(wrongTank ? order.Take(tankCount).Where(slot => slot >= 2) : Array.Empty<int>()).ToList();
                if (wrongTank && Self < 2 && !order.Take(tankCount).Contains(Self))
                    offenders.Add(Self);

                Report(MechanicError.Rule($"第 {wave + 1} 次聖翼排隊", front,
                    wrongTank ? (tankCount == 2 ? "最前兩位必須都是坦克。" : "最前方必須是坦克。") : "兩次擊退的前四人應互補，重複進入前排會受到易傷傷害。")
                    .WithAttribution(offenders.Distinct(), "自身排隊位置不正確"));
                throw new SimMechanicFailedException("聖翼排隊", "坦克或前四人順序錯誤。");
            }

            if (wave == 1)
                // 等击退落地及延迟的电网检查完成，避免尚未判定出界就先显示成功。
                Scheduler.ScheduleAfter(0.9 + Scene.Party[Self].JudgementAdvance, () =>
                {
                    if (_mistakes != 0 || !Scene.Party[Self].IsActive)
                        return;

                    try
                    {
                        VfxManager.ShowLockOn(Scene.Party[Self].Address, "m0489trg_a0c");
                    }
                    catch (Exception ex)
                    {
                        _host.LogWarning("[時間結晶] 成功提示特效顯示失敗：" + ex.Message);
                    }
                }, "兩次聖翼擊退完成提示");
        }

        private SimTimeline BuildMechanicTimeline()
        {
            var timeline = new SimTimeline();

            // 繁中服分支（合併上游 bf607e0）：臺詞與系統提示的時機照原作者的回放。放在機制裡，單項練習、完整階段與全程都會播。
            timeline.At(0, () => Scene.ShowDialogue(Self, 14, U7aPreset.OracleName, Scene.Oracle), "臺詞 暗之巫女：痛苦轉瞬，喜悅永恆");
            timeline.At(4.94, () => Scene.ShowDialogue(Self, 15, U7aPreset.OracleName, Scene.Oracle), "臺詞 暗之巫女：時間的流逝由我掌控");
            timeline.At(9.98, () => Scene.SystemMessage(0x2997), "系統提示：時間壓縮");

            timeline.At(0, () =>
            {
                Scene.PlayMapEffect(0x28, 0x20);
                float? castTime = FastOpening ? 1f : (float?)null;
                Scene.Oracle.Cast(ActionId.时间结晶_暗, castTime: castTime);
                Scene.Shiva.Cast(ActionId.时间结晶_光, castTime: castTime);
            }, "暗之巫女與希瓦的時間結晶雙讀條");
            // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕時間結晶（暗）40298 是暗之巫女的全體傷害，
            // 參考那一場在讀條開始後 9.98 秒（P4 85.38 讀條、95.36 結算）；希瓦那一份（40240）紀錄裡沒有傷害。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(9.98, () => IncomingHit(ActionId.时间结晶_暗, Scene.Party, Scene.Oracle), "時間結晶：全體傷害");

            timeline.At(10.8, Assign, "施加隨機點名與藍色頭標");

            timeline.At(11, () =>
            {
                foreach (var actor in _sand)
                {
                    actor.EnableDraw();
                    actor.SetEnemyListVisibility(true);
                }

                for (uint i = 0x22; i <= 0x27; i++)
                    Scene.PlayMapEffect(i, 2);

                Scene.Crystal.Actor.Cast(ActionId.忘却的此岸);
            }, "沙漏與北側水晶");
            // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕忘卻的此岸 40174（水晶的讀條，全體；不吃首領方的減傷）。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(11 + P4Schedule.EdgeHitDelay, () => IncomingHit(ActionId.忘却的此岸, Scene.Party), "忘卻的此岸結算");

            timeline.At(13.1, () =>
            {
                Scene.Shiva.SetTargetable(false);
                // 用隐藏动作时间轴让希瓦离场。
                Scene.Shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x11E5);
            }, "希瓦離場");

            timeline.At(14.169, () =>
            {
                Scene.Oracle.SetTargetable(false);

                for (var i = 0; i < 6; i++)
                {
                    var wave = HourglassWave(i);

                    if (wave != 1)
                        _sand[i].TetherTo(Scene.Oracle, wave == 0 ? 134u : 133u);
                }
            }, "沙漏加減速連線");

            timeline.At(14.252, () =>
            {
                SpawnHeads();
                Scene.Oracle.Cast(ActionId.限速);
            }, "龍頭生成與時間加減速");

            timeline.At(15.903, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Scene.PlayMapEffect(i, 0x20);
            }, "時間結晶地板連線");

            timeline.At(18.9, () => Poll(0.1, WatchHeads, "龍頭與白圈接觸檢查"), "檢查龍頭與白圈接觸");

            timeline.At(19.739, () =>
            {
                for (var i = 0; i < 6; i++)
                {
                    var wave = HourglassWave(i);

                    if (wave == 1)
                        continue;

                    _sand[i].CancelTether();
                    Scene.Helpers[i].ExecuteActionEffect(wave == 0 ? ActionId.神速 : ActionId.减速, _sand[i]);
                }
            }, "沙漏速度變化");

            for (var i = 0; i < 6; i++)
            {
                var index = i;
                var wave = HourglassWave(i);
                var start = SandCasts[wave];
                var delay = (float)(SandHits[wave] - start - 1.2);
                timeline.At(start, () => _sand[index].Cast(ActionId.巨漩涡, castTime: 1.2f, effectDelay: delay), "沙漏預兆");
            }

            for (var wave = 0; wave < 3; wave++)
            {
                var index = wave;
                timeline.At(SandHits[wave], () => ResolveSand(index), $"第 {wave + 1} 組沙漏判定");
                var slots = wave == 0 ? new uint[]
                {
                    0x22,
                    0x25
                }

                : (wave == 2) == (Purple == CrystalPurple.MainDiagonal) ? new uint[]
                {
                    0x24,
                    0x27
                }

                : new uint[]
                {
                    0x23,
                    0x26
                };

                // 第三次预告与水分摊结算同时发生。
                timeline.At(22.888 - (2 - wave) * 2.023, () =>
                {
                    foreach (var slot in slots)
                        Scene.PlayMapEffect(slot, 0x80);
                }, "地板時間線預告");

                timeline.At(new[]
                {
                    20.372,
                    25.904,
                    31.076
                }[wave], () =>
                {
                    foreach (var slot in slots)
                        Scene.PlayMapEffect(slot, 0x200);
                }, "地板時間線消退");
            }

            foreach (var side in new[]
            {
                -1,
                1
            })
            {
                var groupSide = side;
                var enter = SandHits[0] + Random.NextDouble();
                timeline.At(enter, () =>
                {
                    Move(Red(CrystalDebuff.RedWind, groupSide), Wind(groupSide), enter + 1, DefaultHoldUntil, urgent: true);

                    if (groupSide == -NorthSlowSide)
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i)))
                            Move(slot, WindApproach, enter + 1, DefaultHoldUntil, urgent: true);
                }, "沙漏爆炸後紅風與同組藍色隊員穿入");

                if (groupSide == -NorthSlowSide)
                    timeline.At(enter + 1, () =>
                    {
                        var wind = Scene.Party[Red(CrystalDebuff.RedWind, groupSide)];
                        foreach (var slot in WaterGroup.Where(i => !IsRed(i) && IsSimulated(i)))
                            Scene.Party[slot].FollowForMechanic(() => WindRider(wind.Pos), Origin + 24.837);
                    }, "穿入一秒後藍組持續對準紅風");
            }

            timeline.At(22.888, ResolveWater, "黑暗狂水四人分攤");
            timeline.At(22.888, () => Scene.Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 4576), "暗之巫女隱藏");
            timeline.At(42.026, () => Scene.Oracle.ActorControl(ActorControlCategory.PlayActionTimeline, 4564), "暗之巫女顯現");

            AddJump(timeline, Scene.Shiva, ActionId.跳跃_光, 26.986, 27.702, WaveStart(0), 27.985);
            AddJump(timeline, Scene.Shiva, ActionId.跳跃_光, 33.456, 34.173, WaveStart(1), 34.423);
            AddJump(timeline, Scene.Shiva, ActionId.跳跃_光, 45.309, 45.942, Center, 46.226);

            timeline.At(24.837, () =>
            {
                // 希瓦先在场中播放回场动作，之后再去场边释放光波。
                Scene.Shiva.ActorSetPos(new Vector3(Center, 0), 0);
                Scene.Shiva.ActorControl(ActorControlCategory.PlayActionTimeline, 0x1E43);
                ResolveIceWindDark();
            }, "希瓦顯現與冰、風、暗同時結算");

            timeline.At(24.94, () =>
            {
                // 在击退期间提交目标，实体从完整落点规划，结束后自行开始跑步。
                foreach (var slot in BlueOrder)
                    Move(slot, StackFor(slot), 27.6, DefaultHoldUntil, urgent: true);
            }, "擊退後五人分攤");

            timeline.At(25.8, () =>
            {
                foreach (var side in new[]
                {
                    -1,
                    1
                }

                )
                    Move(Red(CrystalDebuff.RedWind, side), side == NorthSlowSide ? WindWait : RedHead(side), 27.2, DefaultHoldUntil, urgent: true);
            }, "紅風等候撞頭");

            timeline.At(27.5, () => Move(Red(CrystalDebuff.RedWind, NorthSlowSide), RedHead(NorthSlowSide), 29.5, DefaultHoldUntil, urgent: true), "第二輪沙漏後紅風撞頭");
            timeline.At(27.7, () => CheckCleansed(Enumerable.Range(0, 8).Where(i => Debuffs[i] == CrystalDebuff.RedIce), "紅冰龍頭"), "紅冰清除檢查");
            timeline.At(27.885, ResolveEarth, "黑暗神聖五人分攤");

            timeline.At(27.98, () =>
            {
                foreach (var slot in BlueOrder)
                    Move(slot, NorthRest, 32.1, DefaultHoldUntil, urgent: true);
            }, "躲避最後一組沙漏與龍頭爆炸");

            AddWaveTimeline(timeline);
            AddPuddleRoutes(timeline);

            timeline.At(41.875, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.延迟咏唱寂灭);

                MoveHelper(18, Center).Execute(ActionId.寂灭);
                // 繁中服分支（2026-12-15）：首領傷害，只在串接時有作用。〔FF Logs〕寂滅 40281，全體；施放者多數是暗之巫女的輔助（9 場 146／182 下）。
                IncomingHit(ActionId.寂灭, Scene.Party, Scene.Oracle);
            }, "寂滅");

            timeline.At(RewindTime, SaveRewind, "記錄回返位置");

            timeline.At(44.16, () =>
            {
                Scene.Oracle.ActorMove(new Vector3(Center + new Vector2(0, 5), 0), 0, 0);
                Scene.Oracle.Cast(ActionId.碎灵一击_读条, castTime: 2.7f, effectDelay: 0.282f);
            }, "碎靈一擊讀條");

            timeline.At(RewindTime, () => MoveAll(Spread, SpreadArrival, DefaultHoldUntil, urgent: true), "回返記錄後分散");

            timeline.At(46.609, () =>
            {
                Scene.Shiva.FaceNetwork((float)(WaveDir4(0) + 2).Dir4ToRad());
                Scene.Shiva.Cast(ActionId.神圣之翼_首段, castTime: 4.4f, effectDelay: 0.283f);
            }, "第一次聖翼讀條");

            timeline.At(47.375, ResolveSpiritTaker, "碎靈一擊選人與跳躍判定");
            timeline.At(47.776, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.延迟咏唱_计时);
            }, "移除回返頭頂計時圖示");
            if (IsY)
            {
                for (var slot = 0; slot < 8; slot++)
                {
                    if (!IsSimulated(slot))
                        continue;

                    var member = slot;
                    timeline.At(ReturnDebuffEnd - 1 - Random.NextDouble() * 2,
                        () => Scene.Party[member].UseKnockbackImmunity(), "假隊員使用防擊退");
                }
            }

            timeline.At(ReturnDebuffEnd, PrepareReturn, "回返結束與眩暈");
            timeline.At(51.774, Return, "回返傳送動畫");
            timeline.At(52.758, () => WingCast(0), "第一次聖翼擊退預備");
            timeline.At(53.241, () => BeginWing(0), "第一次聖翼演出與判定鎖定");
            timeline.At(55.343, () => Scene.Shiva.Cast(ActionId.神圣之翼_后续, castTime: 0.2f, effectDelay: 0.25f), "第二次聖翼讀條");
            timeline.At(57.264, () => WingCast(1), "第二次聖翼擊退預備");
            timeline.At(57.697, () => BeginWing(1), "第二次聖翼演出與判定鎖定");

            timeline.At(60.2, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.眩晕);

                MoveAll(slot => AkhMornFor(slot, 2), 66.9, 71.5);
            }, "擊退落地後左右分組");

            timeline.At(61.55, () =>
            {
                for (uint i = 0x22; i <= 0x27; i++)
                    Scene.PlayMapEffect(i, 8);

                foreach (var actor in _sand)
                    actor.SetEnemyListVisibility(false);

                Scene.PlayMapEffect(0x28, 0x40);
            }, "回場前場地效果");

            AddJump(timeline, Scene.Shiva, ActionId.跳跃_光, 61.715, 62.483, Center + new Vector2(-3.54f, 0), 62.701);
            AddJump(timeline, Scene.Oracle, ActionId.跳跃_暗, 61.715, 62.299, Center + new Vector2(3.54f, 0));

            // 繁中服分支（2026-12-15）：結尾的死亡輪迴與無盡頓悟改用〔FF Logs〕9 場紀錄的時間（P4Schedule），單獨練習與「P4 完整」串接都在 0.2 秒內。
            // 死亡輪迴讀條：原 63.118，9 場中位數 P4 完整 148.39（＝本段 63.02）、本段單獨 62.80，改 62.90；
            //   可選中（原 63.018，中位數 148.30／62.71）照原作者的間隔在讀條前 0.1 秒（紀錄 0.09），改 62.80；
            //   四次分攤（原 68.018 起每 1.1 秒，中位數 153.24～156.44／67.66～70.88，間隔 1.07）在讀條後 4.9 秒起（照原作者；紀錄 4.85～4.86），間隔改紀錄的 1.07。
            // 無盡頓悟讀條：原 71.418，中位數 156.53（＝71.16）／70.97，改 71.05；八人集合（原 75.8／79）與分攤演出（原 78.318，中位數 163.38／77.85）照原作者的間隔跟著提前。
            var akhMornAt = P4Schedule.CrystalAkhMornCastAt;
            var mornAfahAt = P4Schedule.CrystalMornAfahCastAt;
            timeline.At(akhMornAt - (63.118 - 63.018), () =>
            {
                Scene.Shiva.SetTargetable(true);
                Scene.Oracle.SetTargetable(true);
            }, "雙 Boss 可選中");

            timeline.At(akhMornAt, () =>
            {
                Scene.Shiva.Cast(ActionId.死亡轮回_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.死亡轮回_暗读条, target: Scene.ST);
                Scene.Shiva.ActorControl(ActorControlCategory.PlayVoiceLine, 0x7D34D9);
            }, "死亡輪迴雙讀條");

            // 结尾只演出：死亡轮回分别点 MT、ST，无尽顿悟固定点 MT。
            for (var hit = 0; hit < 4; hit++)
                timeline.At(akhMornAt + (68.018 - 63.118) + hit * P4Schedule.CrystalAkhMornInterval, () =>
                {
                    var snapshot = PartySnapshot.Capture(Scene.Party);
                    PlayStackHit(ActionId.死亡轮回_光结算, 0, snapshot);
                    PlayStackHit(ActionId.死亡轮回_暗结算, 1, snapshot);
                }, $"死亡輪迴第 {hit + 1} 次演出");

            timeline.At(mornAfahAt, () =>
            {
                Scene.Shiva.Cast(ActionId.无尽顿悟_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.无尽顿悟_暗读条, target: Scene.MT);
                MoveAll(_ => MornAfah, mornAfahAt + (75.8 - 71.418), mornAfahAt + (79 - 71.418));
            }, "無盡頓悟雙讀條與八人集合");

            timeline.At(mornAfahAt + (78.318 - 71.418), () => PlayStackHit(ActionId.无尽顿悟_光结算, MornAfahTarget?.Invoke() ?? 0, PartySnapshot.Capture(Scene.Party)), "無盡頓悟演出");

            timeline.At(81, () =>
            {
                // 繁中服分支：串接執行時後面還有段落，不凍結小隊。
                if (Embedded)
                    return;

                foreach (var actor in Scene.Party)
                    actor.SuspendBehavior(3600);

                _host.LogSim($"[時間結晶] 流程結束，記錄 {_mistakes} 項失誤。");
                // 繁中服分支（2026-12-19，使用者回報連續練習第一輪演完後沒有開始第二輪）：本預設不繼承 U7aPreset，
                // 演完要自己通知完成，連續練習才會接下一輪。
                NotifyExerciseCompleted();
            }, "時間結晶流程結束");

            return timeline;
        }

        private void AddJump(SimTimeline timeline, SimActor actor, ActionId action, double start, double landing,
            Vector2 destination, double? wyrmLanding = null)
        {
            var heading = 0f;
            timeline.At(start, () =>
            {
                heading = (float)actor.Pos.HeadingTo(destination);
                actor.StopCasting();
                actor.ExecuteActionEffectAt(action, new Vector3(destination, 0), heading, 1.1f);
            }, "Boss 跳躍技能演出");
            timeline.At(landing, () => actor.ActorMove(new Vector3(destination, 0), heading, 90), "Boss 跳躍落點");
            if (wyrmLanding.HasValue)
                timeline.At(wyrmLanding.Value, () => Scene.Wyrm.ActorMove(new Vector3(destination, 0), heading, 60), "聖龍跟隨落點");
        }

        private void AddWaveTimeline(SimTimeline timeline)
        {
            for (var wave = 0; wave < 2; wave++)
                for (var step = 0; step < 4; step++)
                {
                    var w = wave;
                    var s = step;
                    var hit = WaveHits[w][s];

                    var start = WaveCasts[w][s];
                    var duration = step == 0 ? 2.7f : 1.7f;
                    var delay = (float)(hit - start - duration);
                    timeline.At(start, () =>
                    {
                        var pos = WavePosition(w, s);
                        var heading = WaveHeading(w);

                        if (s == 0)
                        {
                            Scene.Shiva.FaceNetwork(heading);
                            Scene.Shiva.Cast(ActionId.光之巨浪_读条, omenPosition: new Vector3(pos, 0), omenHeading: heading,
                                castTime: duration, effectDelay: delay);
                            Me.Entity.PlayPositionVfx(2269, new Vector3(pos, 0));
                        }

                        MoveHelper(8 + w * 4 + s, pos, heading).Cast(s == 0 ? ActionId.光之巨浪_首段 : ActionId.光之巨浪_后续,
                            omenPosition: new Vector3(pos, 0), omenHeading: heading, castTime: duration, effectDelay: delay);
                    }, "光波預兆與讀條");

                    timeline.At(hit, () => ResolveWave(w, s), $"第 {w + 1} 組光波第 {s + 1} 次");
                }
        }

        private void PlayRoute(int slot, IEnumerable<RouteStep> steps, string name)
            => PlayFromOrigin(new SimTimeline().AtEach(steps, move => move.Start,
                move => Move(slot, move.Area, move.Arrival, DefaultHoldUntil, urgent: true), _ => name));

        private void AddPuddleRoutes(SimTimeline timeline)
        {
            timeline.At(32.46, () =>
            {
                // 卡頓時避免將撤離與下一次命中壓在同一幀，保留所有玩家的正常判定。
                Scheduler.LimitBacklogUntil(Origin + WaveHits[1][3] + 0.2);
                var puddles = Enumerable.Range(0, 4).Select(i => _puddles[i] == null ? PuddleDefault(i + 1) : _puddlePositions[i]).ToArray();

                for (var slot = 0; slot < 8; slot++)
                    PlayRoute(slot, RewindRoute(slot, Scene.Party[slot].Pos, puddles), "光波、白圈與回返走位");
            }, "按白圈實際位置安排光波走位");
        }

        private void WingCast(int wave)
        {
            Scene.Shiva.ActorMove(new Vector3(WaveStart(wave), 0), WaveHeading(wave), 0);
            Scene.Shiva.Cast(ActionId.神圣之翼_击退);
        }

        private void SaveRewind()
        {
            CheckCleansed(Enumerable.Range(0, 8), "紅藍龍咒解除");

            for (var slot = 0; slot < 8; slot++)
            {
                _returnPoints[slot] = new ReturnPoint(Scene.Party[slot]);
                _returnPoints[slot].ShowTo(Me);
                ClearStatus(slot, StatusId.延迟咏唱回返_时间结晶);
                Status(slot, StatusId.回返, 7);
            }
        }

        private void PrepareReturn()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var actor = Scene.Party[slot];
                actor.SuspendBehavior(9.3);
                ClearStatus(slot, StatusId.回返);
                Status(slot, StatusId.眩晕, 9);
            }

            for (var number = 1; number <= 4; number++)
                Scene.ClearMark((MarkerType)(number - 1));
            _markersOwned = false;
            // 繁中服分支（使用者要求 2026-12-13）：藍色點名的攻擊 1～4 會把示範替身的攻擊 1 移走，清掉後放回。
            RestoreStandInMark();
        }

        private void Return()
        {
            // 回返点在眩晕施加 1.015 秒后传送玩家。
            for (var slot = 0; slot < 8; slot++)
                _returnPoints[slot].Return(Scene.Party[slot]);
        }

        private static Vector2 Center => Scene.Center;
        // 各位分别对应 MT、ST、H1、H2、D1–D4 的优先级，数值越小越靠左。
        internal const string DefaultRedPriority = "34125678";
        internal CrystalDebuff[] Debuffs;
        internal readonly int[] RedSide = new int[8];
        internal int NorthSlowSide, FirstSide, SecondSide;
        internal int[] BlueOrder;
        internal bool IsY => Solution == CrystalSolution.YAntiKnockback;
        internal const double RewindTime = 43.759;
        internal const double ReturnDebuffEnd = 50.759;
        internal const double SpreadArrival = 47.25;

        internal void AssignPositions(int self, CrystalDebuff selected, CrystalWave wave, CrystalPurple purple, Random random,
            string redPriority = DefaultRedPriority)
        {
            if (self < 0 || self >= 8 || selected < CrystalDebuff.RedWind || selected > CrystalDebuff.BlueIce || wave == CrystalWave.Random || purple == CrystalPurple.Random)
                throw new ArgumentException("時間結晶的職能、點名或光波方向尚未確定。");

            if (redPriority == null || !redPriority.OrderBy(rank => rank).SequenceEqual("12345678"))
                throw new ArgumentException("紅組優先順序必須為 1–8 的不重複排列。", nameof(redPriority));

            var pool = new[]
            {
                CrystalDebuff.RedIce,
                CrystalDebuff.RedIce,
                CrystalDebuff.RedWind,
                CrystalDebuff.RedWind,
                CrystalDebuff.BlueWater,
                CrystalDebuff.BlueEarth,
                CrystalDebuff.BlueDark,
                CrystalDebuff.BlueIce
            }.ToList();
            pool.Remove(selected);
            Debuffs = new CrystalDebuff[8];

            for (var i = 0; i < 8; i++)
            {
                if (i == self)
                {
                    Debuffs[i] = selected;
                    continue;
                }

                var index = random.Next(pool.Count);
                Debuffs[i] = pool[index];
                pool.RemoveAt(index);
            }

            foreach (var kind in new[]
            {
                CrystalDebuff.RedIce,
                CrystalDebuff.RedWind
            })
            {
                var pair = Enumerable.Range(0, 8).Where(slot => Debuffs[slot] == kind).OrderBy(slot => redPriority[slot]).ToArray();
                RedSide[pair[0]] = -1;
                RedSide[pair[1]] = 1;
            }

            NorthSlowSide = purple == CrystalPurple.MainDiagonal ? -1 : 1;
            FirstSide = wave == CrystalWave.LeftUp || wave == CrystalWave.LeftDown ? -1 : 1;
            SecondSide = wave == CrystalWave.LeftUp || wave == CrystalWave.RightUp ? -1 : 1;
            BlueOrder = new[]
            {
                Slot(CrystalDebuff.BlueEarth),
                Slot(CrystalDebuff.BlueWater),
                Slot(CrystalDebuff.BlueIce),
                Slot(CrystalDebuff.BlueDark)
            };
        }

        internal int Slot(CrystalDebuff kind) => Array.IndexOf(Debuffs, kind);
        internal int Red(CrystalDebuff kind, int side) => Enumerable.Range(0, 8).Single(i => Debuffs[i] == kind && RedSide[i] == side);
        internal bool IsRed(int slot) => RedSide[slot] != 0;
        internal int[] WaterGroup => new[]
        {
            Slot(CrystalDebuff.BlueWater),
            Slot(CrystalDebuff.BlueEarth),
            Slot(CrystalDebuff.BlueIce),
            Red(CrystalDebuff.RedWind, -NorthSlowSide)
        };
        internal int[] EarthGroup => BlueOrder.Concat(new[]
        {
            Red(CrystalDebuff.RedIce, NorthSlowSide)
        }).ToArray();

        internal static StatusId DebuffStatus(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? StatusId.延迟咏唱黑暗暴风 :
            kind == CrystalDebuff.BlueWater ? StatusId.延迟咏唱黑暗狂水 : kind == CrystalDebuff.BlueEarth ? StatusId.延迟咏唱黑暗神圣 :
            kind == CrystalDebuff.BlueDark ? StatusId.延迟咏唱暗炎喷发 : StatusId.延迟咏唱黑暗冰封;
        internal static string Label(CrystalDebuff kind) => kind == CrystalDebuff.RedWind ? "紅風" : kind == CrystalDebuff.RedIce ? "紅冰" :
            kind == CrystalDebuff.BlueWater ? "藍水" : kind == CrystalDebuff.BlueEarth ? "藍土" : kind == CrystalDebuff.BlueDark ? "藍暗" : "藍冰";
        internal static SimPosition Circle(Vector2 point, float tolerance = 1) => SimPosition.Ellipse(point, tolerance);
        internal static SimPosition Sector(float radius, double degrees, float dr = 0.3f, double dtheta = 0.6)
            => SimPosition.AnnularSector(Center, radius, degrees.Deg(), dr, dtheta.Deg());

        internal SimPosition Initial(int slot)
        {
            if (Debuffs[slot] == CrystalDebuff.RedIce)
                return Circle(Center + new Vector2(13 * RedSide[slot], 0), 0.8f);

            // 开场暗点名先避开第一轮沙漏；五人土分摊在沙漏结算后另行集合。
            if (Debuffs[slot] == CrystalDebuff.BlueDark)
                return Corner(180, -NorthSlowSide);
            return Corner(0, IsRed(slot) ? RedSide[slot] : -NorthSlowSide);
        }

        /// <summary>
        /// 沙漏与场地边缘的交点处的角落安全区，以交点前方指向开口的扇形定义。
        /// </summary>
        private static SimPosition Corner(double sandHeading, int openingSide)
        {
            // 以南侧沙漏右方为模板，从场边与沙漏边界的交点朝原站位前移 0.3 米作圆心。
            var origin = Center + Polar(16.904352f, sandHeading.Deg())
                + Polar(openingSide * 10.502559f, (sandHeading + 90).Deg());
            // 取 0–2.7 米与 ±13°，离场边和沙漏最近约为 0.064 米和 0.048 米。
            return SimPosition.AnnularSector(origin, 1.35f, (sandHeading + openingSide * 138).Deg(), 1.35f, 13.Deg());
        }
        internal SimPosition Stack => Sector(16, 135 * NorthSlowSide, 3, 7);
        // 点名者缩小随机区；距水晶的最小距离约 11.15 米，与参与者最远相距 4.97 米。
        internal SimPosition StackFor(int slot) => Debuffs[slot] == CrystalDebuff.BlueEarth
            ? Sector(16, 135 * NorthSlowSide, 1, 3) : Stack;
        // 跨线窗口不足一秒：等待区靠近中线，南北保留随机性，东西限制最大横移路程。
        internal SimPosition NorthRest => SimPosition.Ellipse(Center + new Vector2(-3 * NorthSlowSide, -6.5f), 0.9f, 0.35f);
        // 红风留在正南，先横向躲光波，不能从另一名红风的撞头位置穿回场中。
        internal SimPosition SouthRest => SimPosition.Ellipse(Canonical(-2, 18.5f), 0.4f, 0.25f);

        internal SimPosition Wind(int side) => Circle(Center + PolarDir12(19, 6 + side), 0.9f);
        internal SimPosition WindApproach => Circle(Center + PolarDir12(17.5, 6 - NorthSlowSide), 0.9f);
        internal SimPosition WindRider(Vector2 wind)
        {
            // 随实际红风位置平移，中轴固定朝场内，不随红风偏离预设中心而转向。
            return SimPosition.AnnularSector(wind, 2, π - (35 * NorthSlowSide).Deg(),
                0.9f, 15.Deg());
        }
        internal SimPosition RedAfterIce(int side)
        {
            if (side == NorthSlowSide)
                return Stack;

            return Corner(side * 120, -side);
        }

        internal SimPosition WindWait => Corner(NorthSlowSide * 60, -NorthSlowSide);
        internal SimPosition RedIceNorth => Circle(Center + new Vector2(0, -16));

        internal IEnumerable<RouteStep> RedIceRoute(int side, double contactTime)
        {
            // 第一撞成功就撤离；北侧先炸等沙漏结束，南侧先炸则先完成五人分摊。
            yield return new RouteStep(contactTime, 27.25, RedAfterIce(side));
            yield return new RouteStep(side == NorthSlowSide ? 27.98 : SandHits[1] + 0.08, 31.1, RedIceNorth);
        }
        internal IEnumerable<RouteStep> RedWindRoute(Vector2 position, double contactTime)
        {
            // 保持撞头时的横坐标，竖直向南撤到半径 19 米处，再沿南侧靠近中线。
            var x = position.X - Center.X;
            var edge = new Vector2(position.X, Center.Y + (float)Math.Sqrt(Math.Max(0, 19 * 19 - x * x)));
            var retreatEnd = contactTime + Distance(position, edge) / 6 + 0.2;
            yield return new RouteStep(contactTime, retreatEnd, SimPosition.Ellipse(edge, 0.25f, 0));
            yield return new RouteStep(retreatEnd, 32.1, SouthRest);
        }

        internal SimPosition RedHead(int side) => Circle(Center + Polar(13, (33 * side).Deg()), 0.9f);

        internal Vector2 Hourglass(int index) => Center + PolarDir6(11, 3 + index);
        internal int HourglassWave(int index) => Mod(NorthSlowSide * index, 3);

        internal static readonly double[] SandCasts =
        {
            20.472, 26.004, 31.191
        };
        internal static readonly double[][] WaveCasts =
        {
            new[]
            {
                28.355, 31.391, 33.456, 35.507
            },
            new[]
            {
                34.706, 37.790, 39.858, 41.942
            }
        };

        internal static readonly double[] SandHits =
        {
            21.955,
            27.436,
            32.423
        };
        internal static readonly double[][] WaveHits =
        {
            new[]
            {
                31.324,
                33.373,
                35.423,
                37.507
            },
            new[]
            {
                37.723,
                39.791,
                41.826,
                43.842
            }
        };
        // 第一波从东或西向场中推进，第二波从南或北向场中推进。
        private int WaveDir4(int wave) => wave == 0 ? FirstSide : 1 - SecondSide;
        private float WaveHeading(int wave) => (float)WaveDir4(wave).Dir4ToRad();
        internal Vector2 WaveStart(int wave) => WavePosition(wave, 0);
        internal Vector2 WavePosition(int wave, int step) => Center + PolarDir4(step * 10 - 20, WaveDir4(wave));
        internal Vector2 HeadPosition(int side, double time)
            => Center + Polar(13, (side * (171 - Math.Max(0, time - 18.9) * 13)).Deg());
        internal Vector2 PuddleDefault(int number) => Center + Polar(13, (number == 1 ? 90 : number == 2 ? 33 : number == 3 ? -33 : -90).Deg());
        internal int PuddleNumber(int red) => Debuffs[red] == CrystalDebuff.RedIce ? (RedSide[red] > 0 ? 1 : 4) : (RedSide[red] > 0 ? 2 : 3);
        internal Vector2 Canonical(float x, float y) => Center + new Vector2(-FirstSide * x, y);
        // 南北向光波的起点为相对北；起点在南时整体旋转半圈，左右也随之交换。
        internal Vector2 RelativeNorth(float x, float y) => Center - SecondSide * new Vector2(x, y);

        internal readonly struct RouteStep
        {
            internal readonly double Start, Arrival;
            internal readonly SimPosition Area;
            internal RouteStep(double start, double arrival, SimPosition area)
            {
                Start = start;
                Arrival = arrival;
                Area = area;
            }
        }

        /// <summary>光波期间的转折点属于机制约束；沿途避开尚未爆炸的条带。</summary>
        internal IEnumerable<RouteStep> RewindRoute(int slot, Vector2 position, Vector2[] puddles)
        {
            // 最后一组沙漏结束后立即跨过中线，必须在下一道光波前完成，而非只赶在后续转向前。
            var redIce = Debuffs[slot] == CrystalDebuff.RedIce;
            // 红风仍在正南横向跨线；下一道横向光波结束后再进场内，此时最后的沙漏已经炸完。
            // 蓝色同样沿当前南北位置跨线，避免斜跑拖慢东西方向的避让。
            yield return new RouteStep(32.46, 33.05, SimPosition.Ellipse(Canonical(2, redIce ? -14 : position.Y - 100), 0.8f, 0.3f));

            if (IsRed(slot))
                yield return new RouteStep(33.48, 36.8, Circle(Canonical(-10, 7.5f)));
            else
            {
                var number = Array.IndexOf(BlueOrder, slot) + 1;
                var point = puddles[number - 1];
                var x = (point.X - 100) * -FirstSide;

                if ((number == 2 || number == 3) && x > 0)
                {
                    if (SecondSide > 0)
                    {
                        var wait = Canonical(-0.65f, 7.6f);
                        yield return new RouteStep(33.48, 35.15, Circle(wait, 0.2f));
                        yield return new RouteStep(35.5, 36.55, Circle(CrystalWaveRoute.Approach(wait, point), 0.12f));
                    }
                    else
                    {
                        yield return new RouteStep(33.48, 35.15, Circle(Canonical(-1.1f, 6)));
                        yield return new RouteStep(35.5, 36.95, Circle(point, 0.9f));
                    }
                }
                else
                    yield return new RouteStep(33.48, x > 0 ? 35.05 : number == 2 || number == 3 ? 36.75 : 36.6, Circle(point, 0.9f));
            }

            if (SecondSide > 0)
            {
                // 第一段已結算。不要在第二段前就斜穿全場去找另一側的回返點。
                yield return new RouteStep(37.8, 39.5, Circle(CrystalWaveRoute.SouthStage, CrystalWaveRoute.SouthStageRadius));
            }
            else
            {
                var staging = Canonical(-10, 5);
                if (IsY)
                    staging.X = Rewind(slot).Midpoint().X;
                yield return new RouteStep(37.8, IsY ? 39.7 : 41, Circle(staging));
            }
            yield return new RouteStep(39.92, IsY ? 41.5 : 43.6, Rewind(slot));
        }

        internal RouteStep LeavePuddle(Vector2 position, double now)
        {
            var x = (position.X - 100) * -FirstSide;
            if (SecondSide > 0 && position.Y > 109 && Math.Abs(x) < 10)
                return new RouteStep(now, CrystalWaveRoute.ExitArrival(now), Circle(CrystalWaveRoute.SouthExit(position), 0.15f));
            return new RouteStep(Math.Max(now, x > 10 ? 35.5 : now), 38.6, Circle(Canonical(x > 0 ? 4 : -10, SecondSide > 0 ? 6 : 7.5f)));
        }

        internal SimPosition Rewind(int slot)
        {
            if (IsY)
            {
                // 通用斜向标点半径为 10 米；双 T 站在标点相对北侧 2 米，人群在相对北侧 4 米。
                var diagonal = 10 / (float)Math.Sqrt(2);
                return Circle(slot < 2 ? RelativeNorth(slot == 0 ? -diagonal : diagonal, -diagonal - 2) : RelativeNorth(0, -4), 2);
            }

            // 偶数下标为 MT、H1、D1、D3，奇数下标为另一组；两组都按坦、奶、近、远排列。
            var left = slot % 2 == 0;
            // 两列在两个坐标轴上的前后关系相反；各轴第一人是坦克，前四人互补。
            var firstGroup = (FirstSide == SecondSide) == left;
            var rank = slot / 2;
            var front = rank == 0 ? 14.5f : 11.5f + (rank - 1) * 0.2f;
            var back = rank == 0 ? 9 : 8.5f;
            return Circle(Center + new Vector2(FirstSide * (firstGroup ? front : back), SecondSide * (firstGroup ? back : front)));
        }

        internal SimPosition Spread(int slot)
        {
            if (IsY)
            {
                // 按示意图取对称站位，再为完整的 2 米容差留足电网、水晶和分散间距。
                var point = slot < 2 ? new Vector2(11, -14) : slot < 4 ? new Vector2(5, -1) :
                    slot < 6 ? new Vector2(13.5f, -5) : new Vector2(9, 9);
                return Circle(RelativeNorth(slot % 2 == 0 ? -point.X : point.X, point.Y), 2);
            }

            var firstGroup = (FirstSide == SecondSide) == (slot % 2 == 0);
            // 双 T 贴边，近战留在侧后，治疗略退，远程展开；两列按原回返分工就近散开。
            var position = slot < 2 ? (firstGroup ? new Vector2(16, 8) : new Vector2(11, 14)) :
                slot < 4 ? (firstGroup ? new Vector2(13, -4) : new Vector2(-7, 9)) :
                slot < 6 ? (firstGroup ? new Vector2(6, -2) : new Vector2(-5, 2)) :
                firstGroup ? new Vector2(10, -12) : new Vector2(-15, 5);
            return Circle(Center + new Vector2(FirstSide * position.X, SecondSide * position.Y), 1);
        }

        internal bool WingTanksCorrect(int[] order, int wave)
            => order.Take(IsY && wave == 1 ? 2 : 1).All(slot => slot < 2);

        internal static SimPosition AkhMorn(int slot) => Circle(Center + new Vector2(slot % 2 == 0 ? -5 : 5, 3));
        /// <summary>
        /// 繁中服分支新增：第 occurrence 次死亡輪迴的站位，依「死亡輪迴（四連）分組」選項（4＋4 時同 AkhMorn）。
        /// 1＋7 時七人在場中、單吃的坦克站到自己首領那一側的外面，見 AkhMornData.Offset。
        /// </summary>
        internal SimPosition AkhMornFor(int slot, int occurrence)
            => Circle(Center + AkhMornData.Offset(slot, AkhMornGroups == AkhMornSplit.OneSeven, occurrence));
        // 繁中服分支（2026-12-23，使用者指定）：無盡頓悟全員在場中分攤，原本在場中偏南 4 米。〔FF Logs〕9 場兩次都在場中。
        internal static SimPosition MornAfah => Circle(Center);

        internal static int[] FrontFour(Vector2[] positions, int wave, int side)
            => Enumerable.Range(0, 8).OrderByDescending(i => side * (wave == 0 ? positions[i].X : positions[i].Y)).ToArray();
    }
}
