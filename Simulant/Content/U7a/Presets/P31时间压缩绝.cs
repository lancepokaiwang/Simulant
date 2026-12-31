using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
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
    internal enum RelativitySolution
    {
        CN, CNHTDH, NA, JP
    }

    /// <summary>
    /// 繁中服分支新增（2026-12-13，使用者要求）：日服解法裡同點名兩人（TH 長火、DPS 短火）怎麼分左右。
    /// 附加在最後的列舉值不影響已存的設定。
    /// </summary>
    internal enum RelativitySideRule
    {
        /// <summary>依職能優先順序：西 ← H1 H2 MT ST D1 D2 D3 D4 → 東（原本的做法）。</summary>
        RolePriority,
        /// <summary>依巨集標記：誰先按巨集誰拿 1 號（左），每場隨機；八人頭上出現各自巨集的標記。</summary>
        Macro
    }

    internal enum RelativityDebuff
    {
        // 全随机随八人合法点名一起生成，各职能的短火、长火概率不同。
        Random = -1,
        Ice, ShortFire, MediumFire, LongFire
    }

    [PhaseSelectionOrder(3.1)]
    internal sealed class P31时间压缩绝 : U7aPreset
    {
        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareOracle(ready);

        public override string Name => "P3-1 時間壓縮·絕";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P3;
        public override string Description => "";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<RelativitySolution>(nameof(Solution), "攻略解法", RelativitySolution.CN, new Map<RelativitySolution>
            {
                [RelativitySolution.CN] = "國服",
                [RelativitySolution.CNHTDH] = "國服（但改為 HTDH 優先順序）",
                [RelativitySolution.NA] = "美服",
                [RelativitySolution.JP] = "日服（跡部王國改：H1 H2 MT ST D1-4）"
            }),
            // 繁中服分支新增（2026-12-13，使用者要求）。
            new ComboBoxOption<RelativitySideRule>(nameof(SideRule), "左右分配（日服解法）", RelativitySideRule.RolePriority, new Map<RelativitySideRule>
            {
                [RelativitySideRule.RolePriority] = "依職能優先順序（西 ← H1 H2 MT ST D1-4 → 東）",
                [RelativitySideRule.Macro] = "依巨集標記（誰先按誰拿 1 號：1 號左、2 號右）"
            }, "只在攻略解法選「日服（跡部王國改）」時有作用。\n" +
               "依巨集標記：點名後約 1 秒，八個人頭上出現各自巨集的標記（等於大家都按了巨集，你不用自己按），聊天欄會說明你的分配。\n" +
               "TH 短火／冰 attack3 正下、TH 中火 stop1 左中、TH 長火 bind1 左下／bind2 右下、\n" +
               "DPS 短火 attack1 左上／attack2 右上、DPS 中火 stop2 右中、DPS 長火／冰 bind3 正上（上＝黃色沙漏三角形的頂點）。\n" +
               "同點名的兩人誰拿 1 號每場隨機（模擬誰先按）。標記在時間壓縮·絕結束時清掉。"),
            new ComboBoxOption<RelativityDebuff>(nameof(Initial), "初始點名", RelativityDebuff.Random, new Map<RelativityDebuff>
            {
                [RelativityDebuff.Random] = "隨機", 
                [RelativityDebuff.Ice] = "冰", 
                [RelativityDebuff.ShortFire] = "短火",
                [RelativityDebuff.MediumFire] = "中火", 
                [RelativityDebuff.LongFire] = "長火"
            }),
            U7aExerciseOptions.Direction(nameof(NorthDirection), "相對北"),
            U7aExerciseOptions.FastOpeningOption()
        };

        [SimOption] public RelativitySolution Solution { get; set; }
        [SimOption(IsOptional = true)] public RelativitySideRule SideRule { get; set; }
        [SimOption] public RelativityDebuff Initial { get; set; }
        [SimOption] public ExerciseDirection NorthDirection { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override double OpeningAdvance => FastOpening ? 8.7 : 0;
        private readonly SimActor[] _hourglasses = new SimActor[8];
        private readonly ReturnPoint[] _returnPoints = new ReturnPoint[8];

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, NorthDirection, Random, SideRule);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // 繁中服分支（合併上游 bf607e0）：臺詞與系統提示的時機照原作者的回放。放在機制裡，單項練習、完整階段與全程都會播。
            timeline.At(0, () => Scene.ShowDialogue(Self, 12, OracleName, Scene.Oracle), "臺詞 暗之巫女：過去……現在……未來……");
            timeline.At(4.94, () => Scene.ShowDialogue(Self, 13, OracleName, Scene.Oracle), "臺詞 暗之巫女：無限的可能性");
            timeline.At(9.98, () => Scene.SystemMessage(0x2997), "系統提示：時間壓縮");
            timeline.At(0, () => Scene.PlayMapEffect(0x28, 0x20), "切換時間壓縮地板");
            timeline.At(0, () => Scene.Oracle.Cast(ActionId.时间压缩ꞏ绝, target: Scene.Oracle, castTime: FastOpening ? 1 : 9.7f), "時間壓縮·絕讀條");
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕時間壓縮·絕 40266 讀條 10 秒，讀完全隊受傷（資料 32.58 秒，讀條開始 22.60）。
            // 節點時間用實戰的讀條長度 10 秒；開場加速時讀條縮短但時間軸整體提前 8.7 秒（OpeningAdvance），這個節點的相對位置不變。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(9.98, () => IncomingHit(ActionId.时间压缩ꞏ绝, AliveParty), "時間壓縮·絕：全體傷害");
            timeline.At(10.74, Assign, "時間壓縮點名");
            if (_macroMarkers)
            {
                // 〔自訂〕點名後 1 秒大家按完巨集；時間壓縮·絕結束（破盾一擊之後）清掉〔使用者說明〕。串接時 Complete 不執行，所以用獨立的節點。
                timeline.At(11.74, ShowMacroMarkers, "巨集標記（依按下順序）");
                timeline.At(59, ClearMacroMarkers, "清除時間壓縮的巨集標記");
            }
            timeline.At(10.774, () =>
            {
                // 无名状态 2459 单独控制头顶计时图标，不随回返状态的切换而移除。
                for (var i = 0; i < 8; i++)
                    Status(i, StatusId.延迟咏唱_计时, 42);
            }, "顯示回返頭頂計時圖示");
            timeline.At(10.81, () => HourglassMaps(2), "八方沙漏場地預兆");
            timeline.At(18.78, () => HourglassMaps(0x20), "沙漏場地效果進入等待階段");
            timeline.At(11.22, SpawnHourglasses, "生成八座沙漏");
            timeline.At(14.06, () => Scene.Oracle.Cast(ActionId.限速, target: Scene.Oracle), "限速讀條");
            timeline.At(19.53, () =>
            {
                for (var relativeDir8 = 0; relativeDir8 < 8; relativeDir8++)
                    if (HourglassWave(relativeDir8) != 1)
                        _hourglasses[relativeDir8].CancelTether();
            }, "取消沙漏加減速連線");
            timeline.At(19.63, () =>
            {
                for (var i = 0; i < 8; i++)
                    if (HourglassWave(i) != 1)
                        _hourglasses[i].ExecuteActionEffect(HourglassWave(i) == 0 ? ActionId.神速 : ActionId.减速, _hourglasses[i]);
            }, "沙漏加減速演出");

            double FireAt(int round) => 21.853 + 10.010 * round;
            var casts = new[] { 22.95, 32.94, 43.90 };
            var hits = RelativityTiming.LaserHits;
            for (var round = 0; round < 3; round++)
            {
                var wave = round;
                timeline.At(FireAt(round), () => ResolveFire(wave), $"第 {round + 1} 次火與分攤");
                // 繁中服分支（2026-12-23）：原本停到鐳射判定後 0.15 秒。旋轉鐳射從判定後 2.1 秒開始掃，空檔站位會讓坦克、近戰先離開安全位置，
                // 所以前兩輪停到下一次走位（判定後約 2.05 秒），最後一輪停到 54.74 秒：
                // 回返的眩暈結束、下一次走位（破盾一擊集合）的時刻。旋轉鐳射這時還沒結束，最後一段約在 58.5 秒。
                timeline.At(FireAt(round) + 0.2, () => MoveAll(i => Between(i, wave), hits[wave] - 0.65, RelativityTiming.HoldUntil(wave)), "引導鐳射或記錄回返");
                timeline.At(20.798 + 5.005 * round, () => HourglassMaps(0x80, wave), "沙漏就緒場地效果");
                timeline.At(casts[round] - 0.13, () =>
                {
                    for (var relativeDir8 = 0; relativeDir8 < 8; relativeDir8++)
                        if (HourglassWave(relativeDir8) == wave)
                        {
                            var actor = _hourglasses[relativeDir8];
                            Scene.PlayMapEffect(HourglassMapSlot(relativeDir8), 0x200);
                            actor.SetStatus(StatusId.沙漏_旋转, 4, (ushort)(Spins[relativeDir8] < 0 ? 0x15C : 0x10D), actor);
                        }
                }, "沙漏旋轉方向與讀條");
                timeline.At(casts[round], () =>
                {
                    for (var relativeDir8 = 0; relativeDir8 < 8; relativeDir8++)
                        if (HourglassWave(relativeDir8) == wave)
                            _hourglasses[relativeDir8].Cast(ActionId.罪熔毁_读条, target: _hourglasses[relativeDir8], castTime: 3.7f);
                }, "沙漏罪熔燬讀條");
                // 上游 b82be8f：旋轉標記是 4 秒的狀態，時間到自己消失，不需要另外移除。
                timeline.At(hits[round], () => LockLasers(wave), "鎖定最近玩家並引導鐳射");
                // 第一段之后固定等两秒，再让下一轮分散者穿出；不检测激光是否已经离开。
                if (round < 2)
                    timeline.At(hits[round] + RelativityTiming.NextMoveDelay, () => MoveAll(i => FirePosition(i, wave + 1), FireAt(wave + 1) - 0.45, FireAt(wave + 1) + 0.1, true), "等待鐳射轉過後再出去分散");
            }

            timeline.At(26.77, () => RecordReturn(true), "第一組記錄回返位置");
            timeline.At(36.73, () => RecordReturn(false), "第二組記錄回返位置");
            timeline.At(50.74, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    Status(i, StatusId.眩晕, 4);
                    if (IsSimulated(i))
                        Scene.Party[i].FaceNetwork((float)Center.HeadingTo(_returnPoints[i].GroundPosition));
                }
            }, "回返眩暈並調整假隊友朝向");
            timeline.At(51.73, () =>
            {
                for (var i = 0; i < 8; i++)
                {
                    ClearStatus(i, StatusId.回返);
                    _returnPoints[i].Return(Scene.Party[i]);
                }
            }, "帶動畫返回記錄點");
            timeline.At(52.708, () =>
            {
                for (var i = 0; i < 8; i++)
                    ClearStatus(i, StatusId.延迟咏唱_计时);
            }, "移除回返頭頂計時圖示");
            timeline.At(53.88, ResolveRewinds, "回返後的分散、分攤和石化");
            timeline.At(RelativityTiming.StunEnds, () =>
            {
                MoveAll(_ => Spot(Center, 1), 57.0, 58.2, true);
                Scene.Oracle.Cast(ActionId.破盾一击_读条, executeOnFinish: false);
            }, "眩暈結束，破盾一擊讀條");
            timeline.At(57.78, () => Scene.Oracle.ExecuteActionEffect(ActionId.破盾一击_读条, Scene.Oracle), "破盾一擊讀條結束演出");
            timeline.At(58.15, () =>
            {
                var target = Random.Next(8);
                var stack = Stack("破盾一擊八人分攤", target, 8, Enumerable.Range(0, 8), ActionId.破盾一击_结算);
                // 繁中服分支（2026-12-12，使用者回報沒有槌地的演出）：〔FF Logs〕這一下是暗之巫女自己放的（不是輔助施法者），
                // 所以由首領對被點名的人施放，才會有槌子砸地的動作。
                stack.Visual = result =>
                {
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。這裡的 Visual 取代了 Stack 內建的那一份，所以要自己呼叫。〔FF Logs〕破盾一擊 40287。
                    IncomingHit(ActionId.破盾一击_结算, result.HitActors);
                    if (Scene.Party[target].IsActive && Scene.Party[target].Entity.Hp != 0)
                        Scene.Oracle.ExecuteActionEffect(ActionId.破盾一击_结算, Scene.Party[target], hitTargets: result.HitActors);
                };
                Scene.Run(stack);
            }, "破盾一擊判定");
            timeline.At(59, Complete, "完成時間壓縮練習");
            timeline.At(61.23, () =>
            {
                HourglassMaps(8);
                // 繁中服分支（2026-12-23）：〔記錄檔〕同一刻地板恢復（原本漏掉；P4 時間結晶已經有）。
                Scene.PlayMapEffect(0x28, 0x40);
                foreach (var hourglass in _hourglasses)
                    hourglass.SetEnemyListVisibility(false);
            }, "沙漏退場");
            return timeline;
        }

        private void Assign()
        {
            for (var i = 0; i < 8; i++)
            {
                var kind = Kind(Codes[i]);
                Status(i, kind == 0 ? StatusId.延迟咏唱黑暗冰封 : StatusId.延迟咏唱黑暗爆炎, kind == 0 ? 21.1f : kind * 10 + 1.1f);
                Status(i, StatusId.延迟咏唱回返_时间压缩, EarlyReturn(i) ? 16 : 26);
                Status(i, Gaze(i) ? StatusId.延迟咏唱暗影之眼 : Water(i) ? StatusId.延迟咏唱黑暗狂水 : StatusId.延迟咏唱暗炎喷发, 43.1f);
            }
            for (var wave = 0; wave < 3; wave++)
                Status(StackTargets[wave], StatusId.延迟咏唱黑暗神圣, 11.1f + wave * 10);
            MoveAll(i => FirePosition(i, 0), 20.7, 22.05);
        }

        // ── 依巨集標記（繁中服分支新增，2026-12-13，使用者要求；資料見 RelativityMacroData）──
        private bool _macroMarkers;

        private void ShowMacroMarkers()
        {
            for (var slot = 0; slot < 8; slot++)
                MarkPartyMember(slot, RelativityMacroData.Marker(Codes[slot]));

            var code = Codes[Self];
            var who = IsSpectating ? $"{Roles[Self]}（替身）" : "你";
            var message = $"【時間壓縮】{who}是 {RelativityMacroData.DebuffName(code)}，標記 {RelativityMacroData.MarkerName(code)}，" +
                $"去{RelativityMacroData.PositionName(code)}（上＝黃色沙漏三角形的頂點）。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
        }

        private void ClearMacroMarkers()
        {
            ClearPartyMarks();
            // 巨集標記用到攻擊 1，清掉後放回示範替身的攻擊 1。
            RestoreStandInMark();
        }

        private void SpawnHourglasses()
        {
            var actorReady = SimScene.WhenAllActorsReady(_hourglasses.Length, () =>
                ScheduleAtOrNow(13.98, TetherHourglasses, "沙漏加減速連線"));
            for (var i = 0; i < _hourglasses.Length; i++)
            {
                var slot = i;
                var position = Hourglass(i);
                Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17832,
                    BNpcNameId = 9825,
                    LayoutId = 0xA55C00,
                    MaxHp = 188300,
                    Pos = new Vector3(position, 0),
                    Heading = (float)(_northDir8 + i + 4).Dir8ToRad(),
                    EnemyListVisibility = true
                }, actor =>
                {
                    _hourglasses[slot] = actor;
                    actorReady();
                });
            }
        }

        private void HourglassMaps(ushort state, int? wave = null)
        {
            for (var relativeDir8 = 0; relativeDir8 < 8; relativeDir8++)
                if (!wave.HasValue || HourglassWave(relativeDir8) == wave.Value)
                    Scene.PlayMapEffect(HourglassMapSlot(relativeDir8), state);
        }

        private void TetherHourglasses()
        {
            for (var i = 0; i < 8; i++)
                if (HourglassWave(i) != 1)
                    _hourglasses[i].TetherTo(Scene.Oracle, HourglassWave(i) == 0 ? 134u : 133u);
        }

        // 火屬性耐性大幅降低（繁中服分支，2026-12-23）。〔記錄檔〕使用者的 ACT 記錄檔：黑暗爆炎命中後 12.00 秒、
        // 沙漏的第一道鐳射命中後 11.96 秒，都在命中約 0.75 秒後附加。還帶著它又吃到火時陣亡是〔推論〕
        // （重現規則 2：身上有易傷又被打到會死；記錄檔裡沒有這種情形）。照攻略走位時兩次火至少隔 14.9 秒，不會碰到。
        // 旋轉的鐳射沒有資料，不附加也不判定。
        private const float FireballResistanceSeconds = 12.00f, LaserResistanceSeconds = 11.96f;
        private const double FireResistanceDelay = 0.75;
        private readonly List<(int Slot, string Name)> _burnedAgain = new List<(int, string)>();

        private AreaCheck LowersFireResistance(AreaCheck check, string name, float seconds)
        {
            var visual = check.Visual;
            check.Visual = result =>
            {
                visual(result);
                foreach (var member in result.Participants)
                    if (Scene.Party[member.Slot].Entity.HasStatus(StatusId.火属性耐性大幅降低))
                        _burnedAgain.Add((member.Slot, name));
                RefreshStatus(result, StatusId.火属性耐性大幅降低, seconds, Scene.Oracle, FireResistanceDelay);
            };
            return check;
        }

        /// <summary>同一輪的演出都播完才處罰，避免第一個人陣亡就中斷其他判定。</summary>
        private void PunishBurnedAgain()
        {
            var burned = _burnedAgain.ToArray();
            _burnedAgain.Clear();
            foreach (var (slot, name) in burned)
                PunishHit(slot, name, "火屬性耐性大幅降低還沒結束又被火打到（致死是推論）。", Scene.Oracle, lethal: true);
        }

        private void ResolveFire(int wave)
        {
            var mechanics = new List<SimCheck>();
            for (var i = 0; i < 8; i++)
            {
                if (HasFire(i, wave))
                {
                    ClearStatus(i, StatusId.延迟咏唱黑暗爆炎);
                    mechanics.Add(LowersFireResistance(Spread($"{Roles[i]}的黑暗爆炎", i, ActionId.黑暗爆炎),
                        $"{Roles[i]}的黑暗爆炎", FireballResistanceSeconds));
                }
                else if (wave == 1 && Kind(Codes[i]) == 0)
                {
                    ClearStatus(i, StatusId.延迟咏唱黑暗冰封);
                    var target = i;
                    mechanics.Add(new AreaCheck("黑暗冰封月環", ActionArea.Donut(4, 12), centerSlot: target)
                    {
                        MaxPlayers = 0,
                        Visual = result => Scene.TargetEffect(ActionId.黑暗冰封, target, result.HitActors),
                        Failed = result => Report(result.DescribeFailure("黑暗冰封月環", Array.Empty<int>())
                            .WithAttribution(result.Participants.Select(p => p.Slot)), result)
                    });
                }
            }
            var stack = StackTargets[wave];
            ClearStatus(stack, StatusId.延迟咏唱黑暗神圣);
            mechanics.Add(Stack($"第{wave + 1}輪黑暗神聖", stack, 5,
                Enumerable.Range(0, 8).Where(i => !HasFire(i, wave)), ActionId.黑暗神圣));
            Scene.Run(new CheckGroup(mechanics) { Resolved = _ => PunishBurnedAgain() });
        }

        private void LockLasers(int wave)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            // 繁中服分支（2026-12-16）：全員陣亡時沒有最近的人，下面的 Nearest(center).Value 會拋出例外（同 P4-1 真夜舞蹈的錯誤），這一輪不放。
            if (!snapshot.Nearest(Center).HasValue)
                return;
            var directions = Enumerable.Range(0, 8).Where(i => HourglassWave(i) == wave).ToArray();
            var headings = new float[8];
            var firstLasers = new List<SimCheck>();
            foreach (var relativeDir8 in directions)
            {
                var center = Hourglass(relativeDir8);
                var target = snapshot.Nearest(center).Value;
                var heading = (float)center.HeadingTo(target.Position);
                var angle = AngleBetween((_northDir8 + relativeDir8).Dir8ToRad(), heading).ToDeg();
                // 繁中服分支（2026-12-14，使用者回報 MT 引導鐳射時把 ST 一起打死）：原本小於 70° 就報「過於偏向場外，應控制在 80° 附近」，
                // 但〔BossMod〕的引導點是 67.5°、假隊員自己也站 60°；照原本的提醒會越站越貼切線，鐳射就掃到旁邊記錄回返的隊友。
                // 改成依幾何的範圍提醒（RelativityLaserData），一樣只提醒、不處罰；太貼切線只在第一組提醒。
                var angleRule = target.Slot == Self ? RelativityLaserData.RuleText(angle, firstWave: wave == 0) : null;
                if (angleRule != null)
                    Report(MechanicError.Rule("鐳射引導", new[] { Self }, angleRule).WithAttribution(new[] { Self }));
                var first = Avoid("沙漏初始鐳射", ActionId.罪熔毁_初始, center, relativeDir8, ActionArea.Rectangle(60, 5), heading);
                first.LockedSnapshot = snapshot;
                first.MaxPlayers = 1;
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕罪熔毀（初始）40235，每道鐳射打到的人（正常是引導者一人）。
                var firstVisual = first.Visual;
                first.Visual = result =>
                {
                    firstVisual(result);
                    IncomingHit(ActionId.罪熔毁_初始, result.HitActors);
                };
                // 繁中服分支（同上）：失敗訊息加上引導角度，以及多打到的人各離鐳射中線幾碼，看得出差多少。
                first.Failed = result => Report(result.DescribeFailure("沙漏初始鐳射", new[] { target.Slot }, target.Slot)
                    .WithAttribution(target.Slot == Self || result.Participants.Any(p => p.Slot == Self)
                        ? new[] { Self } : Array.Empty<int>(), "可能是自身站歪了")
                    .WithDetail(RelativityLaserData.FailureDetail(Roles[target.Slot], angle, result.Participants
                        .Where(p => p.Slot != target.Slot)
                        .Select(p => (Roles[p.Slot], RelativityLaserData.DistanceFromCenterLine(center, heading, p.Position))))), result);
                firstLasers.Add(LowersFireResistance(first, "沙漏初始鐳射", LaserResistanceSeconds));
                headings[relativeDir8] = heading;
                if (wave == 2)
                    Move(target.Slot, LastLaserRetreat(relativeDir8), 49.0, RelativityTiming.StunEnds, true);
                else
                    Move(target.Slot, Spot(Center, 0.7f), Now + 1.75, Now + 4.7, true);
            }

            // 同一轮先播放全部激光，再报告失败，避免第一道出错就取消其余演出。
            Scene.Run(new CheckGroup(firstLasers) { Resolved = _ => PunishBurnedAgain() });
            for (var step = 1; step <= RelativityTiming.SpinSteps; step++)
            {
                var rotationStep = step;
                Scheduler.ScheduleAfter(RelativityTiming.SpinDelay + (step - 1) * RelativityTiming.SpinInterval, () =>
                {
                    var lasers = directions.Select(relativeDir8 => Avoid("沙漏旋轉鐳射", ActionId.罪熔毁_旋转, Hourglass(relativeDir8), relativeDir8,
                        ActionArea.Rectangle(50, 5), headings[relativeDir8] + (Spins[relativeDir8] * rotationStep * 15f).Deg()));
                    Scene.Run(lasers);
                }, "旋轉鐳射判定");
            }
        }

        private void RecordReturn(bool early)
        {
            for (var i = 0; i < 8; i++)
                if (EarlyReturn(i) == early)
                {
                    _returnPoints[i] = new ReturnPoint(Scene.Party[i]);
                    ClearStatus(i, StatusId.延迟咏唱回返_时间压缩);
                    Status(i, StatusId.回返, early ? 24 : 14);
                    _returnPoints[i].ShowTo(Me);
                }
        }

        private void ResolveRewinds()
        {
            var mechanics = new List<SimCheck>();
            for (var i = 0; i < 8; i++)
            {
                var target = i;
                if (Gaze(i))
                {
                    ClearStatus(i, StatusId.延迟咏唱暗影之眼);
                    var victims = Array.Empty<int>();
                    var gaze = new AreaCheck(Roles[i] + "的暗影之眼", ActionArea.Circle(100), centerSlot: target)
                    {
                        Rule = members =>
                        {
                            var source = Scene.Party[target].JudgementPosition;
                            victims = members.Where(m => FruFailureRules.GazeHits(target, m.Slot,
                                FacingGaze(m.Actor, m.Position, source))).Select(m => m.Slot).ToArray();
                            return victims.Length == 0 ? null : "結算時面向了暗影之眼。";
                        },
                        Visual = result => Scene.TargetEffect(ActionId.暗影之眼, target, victims.Select(slot => Scene.Party[slot])),
                        Failed = result =>
                        {
                            // 100 米是視線檢查範圍。僅面向來源的人中死亡宣告，目前直接結算死亡。
                            Report(MechanicError.Rule("暗影之眼", victims, result.Reason).WithAttribution(victims));
                            result.FailureReported = true;
                            if (!DeathOnFailure)
                                return;
                            Kill(victims);
                            result.ContinueAfterFatal = true;
                        }
                    };
                    mechanics.Add(gaze);
                }
                else if (Water(i))
                    mechanics.Add(DarkWaterStack("回返黑暗狂水", i, Enumerable.Range(0, 8).Where(s => Gaze(s) || Water(s)), resolvesOnDead: true));
                else
                {
                    ClearStatus(i, StatusId.延迟咏唱暗炎喷发);
                    mechanics.Add(Spread(Roles[i] + "的回返暗炎噴發", i));
                }
            }
            Scene.Run(mechanics);
        }

        internal int[] Codes;
        internal int[] Spins;
        private int _northDir8;
        internal int[] StackTargets;
        private RelativitySolution _solution;

        internal void AssignPositions(int self, RelativityDebuff debuff, RelativitySolution solution, ExerciseDirection north, Random random,
            RelativitySideRule sideRule = RelativitySideRule.RolePriority)
        {
            _solution = solution;
            _macroMarkers = solution == RelativitySolution.JP && sideRule == RelativitySideRule.Macro;
            var initial = (int)debuff;
            _northDir8 = (int)north.ResolveRandom(random);
            var iceOnSupport = initial == 0 ? self < 4 : initial == 1 && self < 4 ? false :
                initial == 3 && self >= 4 ? true : random.Next(2) == 0;
            Codes = iceOnSupport ? new[] { 1, 2, 3, 3, 5, 5, 7, 8 } : new[] { 0, 2, 3, 3, 5, 5, 7, 9 };
            for (var start = 0; start < 8; start += 4)
            {
                var constrainSelf = initial >= 0 && self >= start && self < start + 4;
                var group = AssignmentRandom.EqualDraw(Codes.Skip(start).Take(4).ToArray(), random,
                    constrainSelf ? self - start : -1, constrainSelf ? (Predicate<int>)(code => Kind(code) == initial) : null);
                Array.Copy(group, 0, Codes, start, 4);
            }
            // 日服野隊（跡部王國改）的站位與國服解法相同：以黃線砂時計三角形的頂點為北，
            // 南為 TH 短火或 TH 冰，西為 TH 中火，西南、東南為 TH 長火；北為 DPS 長火或 DPS 冰，東為 DPS 中火，西北、東北為 DPS 短火。
            // 差別只在同類點名的左右優先級：西 ← H1 H2 MT ST D1 D2 D3 D4 → 東。
            var priority = solution == RelativitySolution.JP ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == RelativitySolution.CNHTDH ? new[] { 2, 0, 1, 4, 5, 6, 7, 3 } :
                solution == RelativitySolution.NA ? new[] { 1, 0, 2, 3, 5, 4, 6, 7 } : Enumerable.Range(0, 8).ToArray();
            Codes[priority.Last(i => Codes[i] == 3)] = 4;
            Codes[priority.Last(i => Codes[i] == 5)] = 6;
            Spins = Enumerable.Range(0, 8).Select(_ => random.Next(2) == 0 ? -1 : 1).ToArray();
            StackTargets = new int[3];
            for (var round = 0; round < 3; round++)
                StackTargets[round] = Enumerable.Range(0, 8).Where(i => !HasFire(i, round) && !StackTargets.Take(round).Contains(i))
                    .OrderBy(_ => random.Next()).First();
            // 繁中服分支：依巨集標記時，同點名兩人的左右改成依誰先按巨集（每場隨機）。放在最後抽，
            // 其他隨機結果（點名、沙漏旋轉、分攤對象）和「依職能優先順序」相同；不用這個方式時不多抽，舊的重播結果不變。
            if (_macroMarkers)
                RelativityMacroData.AssignByPressOrder(Codes, random);
        }

        internal static int Kind(int code) => code == 1 || code == 9 ? 0 : code == 0 || code == 5 || code == 6 ? 1 : code == 2 || code == 7 ? 2 : 3;
        internal bool HasFire(int slot, int round) => Kind(Codes[slot]) == round + 1;
        internal bool EarlyReturn(int slot) => Codes[slot] != 3 && Codes[slot] != 4 && Codes[slot] != 8 && Codes[slot] != 9;
        internal bool Water(int slot) => Codes[slot] == 7;
        internal bool Gaze(int slot) => !EarlyReturn(slot);
        internal int RelativeDir8(int slot)
        {
            var directions = _solution == RelativitySolution.NA ? new[] { 4, 4, 6, 3, 5, 1, 7, 2, 0, 0 } : new[] { 4, 4, 2, 3, 5, 1, 7, 6, 0, 0 };
            return directions[Codes[slot]];
        }

        internal int MemberDir8(int slot) => _northDir8 + RelativeDir8(slot);
        internal Vector2 Hourglass(int relativeDir8) => Center + PolarDir8(9.5f, _northDir8 + relativeDir8);
        internal SimPosition LastLaserRetreat(int relativeDir8)
            => SimPosition.Ellipse(Center + PolarDir8(7, _northDir8 + relativeDir8), 0.5f);
        internal static int HourglassWave(int relativeDir8) => relativeDir8 == 0 || relativeDir8 == 3 || relativeDir8 == 5 ? 0 :
            relativeDir8 == 1 || relativeDir8 == 4 || relativeDir8 == 7 ? 1 : 2;
        internal uint HourglassMapSlot(int relativeDir8) => (uint)(0x1A + Mod(-(_northDir8 + relativeDir8), 8));

        internal int LaserWave(int slot) => new[] { 1, 1, 2, 0, 0, 1, 1, 2, 0, 0 }[Codes[slot]];

        internal Vector2 LaserPoint(int slot)
        {
            var relativeDir8 = RelativeDir8(slot);
            return Hourglass(relativeDir8) + Polar(1, (_northDir8 + relativeDir8).Dir8ToRad() - StepToRad(Spins[relativeDir8], 6));
        }

        internal SimPosition FirePosition(int slot, int round) => SimPosition.Ellipse(
            Center + PolarDir8(HasFire(slot, round) ? 13.5f : 0.7f, MemberDir8(slot)), HasFire(slot, round) ? 0.6f : 0.35f);

        internal SimPosition Between(int slot, int wave)
        {
            if (LaserWave(slot) == wave)
                return SimPosition.Ellipse(LaserPoint(slot), 0);
            var radius = wave == 0 ? (EarlyReturn(slot) && !Water(slot) ? 8.5f : 1f) : wave == 1 ? 1f : -1f;
            return SimPosition.Ellipse(Center + PolarDir8(radius, MemberDir8(slot)), radius > 2 ? 0.2f : 0.25f);
        }
    }
}
