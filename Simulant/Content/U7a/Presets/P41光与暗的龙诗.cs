using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game.Data;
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
    internal enum DarklitSolution
    {
        RopeTHMR, RopeHTMR, RopeHTRM
    }

    internal enum DiagonalSwap
    {
        Main, Anti
    }

    internal enum SideSwap
    {
        Left, Right
    }

    internal enum SomberDanceBait
    {
        MTInvulnerable, STInvulnerable, MTThenST, STThenMT
    }

    internal enum DarklitDebuff
    {
        // 连线、无线各四人，其中各一人带水；按实际人数分布随机自身点名。
        [RandomEnum(ChainWater, Chain, Chain, Chain, ProteanWater, Protean, Protean, Protean)]
        Random,
        ChainWater, Chain, ProteanWater, Protean
    }

    internal enum WingSide
    {
        [RandomEnum(Left, Right)]
        Random,
        Left, Right
    }

    // 繁中服分支新增（2026-12-13，使用者想指定要不要換位來練習）：兩個暗水在不在同一排。〔自訂〕
    internal enum DarklitWaterRows
    {
        /// <summary>照抽到的（原作者的抽法，不改）。</summary>
        Random,
        /// <summary>兩個暗水同排，要換位。</summary>
        SameRow,
        /// <summary>兩個暗水不同排，不用換位。</summary>
        DifferentRow
    }

    // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P4 第 1、5 頁）：兩個暗水同排時，無線水和另一排換位的時機。
    internal enum DarklitWaterSwap
    {
        /// <summary>原作者：引導光之波動前就站到換位後的位置（招募用語「扇前調整」）。</summary>
        BeforeProteans,
        /// <summary>〔攻略〕照原排引導光之波動、碎靈一擊分散，碎靈一擊後才交換（「本冊跟影片，在隨機圓後換」）。</summary>
        AfterSpiritTaker
    }

    internal enum RopeShape
    {
        Butterfly, Square, Hourglass
    }

    [PhaseSelectionOrder(4.1)]
    internal sealed class P41光与暗的龙诗 : U7aPreset
    {
        public override string Name => "P4-1 光與暗的龍詩";
        public override string Author => "阿洛";
        public override DateTime LastUpdated => new DateTime(2026, 11, 16);
        public override PhaseData Phase => Scene.P4;
        public override string Description => "處理光之鎖、雙塔、近點扇形、碎靈一擊、半場刀與分攤，再引導先遠後近的真夜舞蹈。坦克可用 /e sim ac 無敵，或使用本職業無敵的快捷欄按鍵。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            Role8Option(),
            new ComboBoxOption<DarklitSolution>(nameof(Solution), "攻略解法", DarklitSolution.RopeTHMR, new Map<DarklitSolution>
            {
                [DarklitSolution.RopeTHMR] = "國服翻繩（MT ST H1 H2 | D1-4）",
                [DarklitSolution.RopeHTMR] = "日服翻繩（H1 H2 MT ST | D1-4）",
                [DarklitSolution.RopeHTRM] = "美服翻繩（H1 H2 MT ST | D3 D4 D1 D2）"
            }),
            new ComboBoxOption<DiagonalSwap>(nameof(HourglassSwap), "沙漏換位", DiagonalSwap.Anti, new Map<DiagonalSwap>
            {
                [DiagonalSwap.Main] = "主斜向（左上↔右下）", [DiagonalSwap.Anti] = "副斜向（右上↔左下）國/日/美服"
            }),
            new ComboBoxOption<SideSwap>(nameof(SquareSwap), "方形換位", SideSwap.Left, new Map<SideSwap>
            {
                [SideSwap.Left] = "左側（左上↔左下）國服", [SideSwap.Right] = "右側（右上↔右下）美/日"
            }),
            new ComboBoxOption<SomberDanceBait>(nameof(TankBait), "死刑跳躍引導", SomberDanceBait.MTInvulnerable, new Map<SomberDanceBait>
            {
                [SomberDanceBait.MTInvulnerable] = "MT 無敵兩次", [SomberDanceBait.STInvulnerable] = "ST 無敵兩次",
                [SomberDanceBait.MTThenST] = "MT → ST", [SomberDanceBait.STThenMT] = "ST → MT"
            }),
            // 繁中服分支新增（2026-12-13，攻略 PDF ぬけまる P4）。
            new ComboBoxOption<DarklitWaterSwap>(nameof(WaterSwap), "暗水換位時機", DarklitWaterSwap.BeforeProteans, new Map<DarklitWaterSwap>
            {
                [DarklitWaterSwap.BeforeProteans] = "引導扇形前（扇前調整）",
                [DarklitWaterSwap.AfterSpiritTaker] = "碎靈一擊後（隨機圓後換，日野／ぬけまる）"
            }, "兩個暗水在同一排時，無線的那位和另一排同側的無線隊友交換。換的對象兩種都一樣，只差在什麼時候換。"),
            new ComboBoxOption<DarklitDebuff>(nameof(Initial), "初始點名", DarklitDebuff.Random, new Map<DarklitDebuff>
            {
                [DarklitDebuff.Random] = "全隨機", [DarklitDebuff.ChainWater] = "連線 + 水分攤", [DarklitDebuff.Chain] = "連線，無水分攤",
                [DarklitDebuff.ProteanWater] = "無連線 + 水分攤", [DarklitDebuff.Protean] = "無連線，無水分攤"
            }),
            // 繁中服分支新增（2026-12-13）。
            new ComboBoxOption<DarklitWaterRows>(nameof(WaterRows), "暗水位置", DarklitWaterRows.Random, new Map<DarklitWaterRows>
            {
                [DarklitWaterRows.Random] = "隨機",
                [DarklitWaterRows.SameRow] = "兩個暗水同一排（要換位）",
                [DarklitWaterRows.DifferentRow] = "兩個暗水不同排（不用換位）"
            }, "指定換塔後兩個暗水在不在同一排，用來練習暗水換位。初始點名指定的你自己的暗水不會被改掉。"),
            new ComboBoxOption<WingSide>(nameof(Wing), "神聖之翼", WingSide.Random, new Map<WingSide>
            {
                [WingSide.Random] = "隨機", [WingSide.Left] = "左側刀（右側安全）", [WingSide.Right] = "右側刀（左側安全）"
            }),
            U7aExerciseOptions.FastOpeningOption()
        };

        [SimOption] public DarklitSolution Solution { get; set; }
        [SimOption] public DiagonalSwap HourglassSwap { get; set; }
        [SimOption] public SideSwap SquareSwap { get; set; }
        [SimOption] public SomberDanceBait TankBait { get; set; }
        [SimOption(IsOptional = true)] public DarklitWaterSwap WaterSwap { get; set; }
        [SimOption] public DarklitDebuff Initial { get; set; }
        [SimOption(IsOptional = true)] public DarklitWaterRows WaterRows { get; set; }
        [SimOption] public WingSide Wing { get; set; }
        [SimOption] public bool FastOpening { get; set; }
        protected override bool IsP4 => true;
        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareDarklit(ready);
        protected override double OpeningAdvance => FastOpening ? 3.7 : 0;
        private int _firstHit = -1;
        private const int TowerPlayers = 2;
        private static readonly ActionArea TowerArea = ActionArea.Circle(4);
        private readonly int[] _towerStates = { -1, -1 };
        // 繁中服分支（2026-12-15）：〔FF Logs〕真夜舞蹈（最遠）給的物理受傷加重 9 場都是 3.96～3.98 秒（紀錄的附加到移除），取 4 秒。只用在首領傷害。
        private const float DanceVulnerabilitySeconds = 4;

        protected override void PrepareExercise() => AssignPositions(Self, Initial, Solution, HourglassSwap,
            SquareSwap, TankBait, Wing, Random, WaterSwap, WaterRows);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            // 繁中服分支（合併上游 bf607e0）：臺詞與系統提示的時機照原作者的回放。放在機制裡，單項練習、完整階段與全程都會播。
            timeline.At(0, () => Scene.ShowDialogue(Self, 6, UsurperName, Scene.Shiva), "臺詞 希瓦·米特隆：編織出新的龍詩");
            timeline.At(7.956, () => Scene.ShowDialogue(Self, 7, GaiaImageName), "臺詞 蓋婭的幻影：做成項鏈不錯吧");
            timeline.At(12.962, () => Scene.ShowDialogue(Self, 8, RyneImageName), "臺詞 琳的幻影：這個絕對很適合你");
            timeline.At(18.951, () => Scene.ShowDialogue(Self, 9, GaiaImageName), "臺詞 蓋婭的幻影：給我戴著嗎");
            timeline.At(0, () =>
            {
                Scene.PrepareDarklitTargets();
                Scene.Oracle.Cast(ActionId.光与暗的龙诗_暗, target: Scene.Oracle, castTime: FastOpening ? 1 : 4.7f);
                Scene.Shiva.Cast(ActionId.光与暗的龙诗_光, target: Scene.Shiva, castTime: FastOpening ? 1 : 4.7f);
                foreach (var slot in Waters)
                    Icon(slot, 62);
                MoveAll(InitialPosition, 5.4, 5.8);
            }, "光與暗的龍詩雙讀條");
            // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事（只有 P4 完整與全程有這個選項，串接時開場加速固定關閉）。
            // 〔FF Logs〕光與暗的龍詩（光）40239 是冰巫女的全體傷害，參考那一場在讀條開始後 4.98 秒（P4 33.82；本段在 P4 完整的 28.84 開始）。
            // 繁中服分支（2026-12-15）：只在勾選首領傷害時才排這個節點，沒勾選時時間軸和原本完全相同（日誌不多出節點）。選項在建立時間軸前就定了。〔自訂〕
            if (IncomingActive)
                timeline.At(4.98, () => IncomingHit(ActionId.光与暗的龙诗_光, AliveParty, Scene.Shiva), "光與暗的龍詩：全體傷害");
            timeline.At(5, () =>
            {
                foreach (var slot in Waters)
                    ApplyDelayedDarkWater(slot, 19.1f, 14.015f);
            }, "給予兩組延遲水分攤");
            timeline.At(5.79, () =>
            {
                for (var i = 0; i < 8; i++)
                    Status(i, StatusId.过量光, 600, 3);
                Tethers(110);
                // 繁中服分支（2026-12-26）：連線的人要在轉為光之束縛前站開，否則假隊友自己就會太近而拉斷。舊重播照舊。
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, TowerOrBait(slot), TetherRange && Cycle.Contains(slot) ? DarklitData.ChainedInPlaceAt : 14.9, 17.15);
            }, "光之鎖連線、換位與雙塔");
            timeline.At(8.06, () =>
            {
                Scene.PlayMapEffect(0x2A, 2);
                Scene.PlayMapEffect(0x2B, 2);
                Scene.PlayMapEffect(0x2C, 1);
                Scene.PlayMapEffect(0x2D, 1);
                Poll(0.1, RefreshTowerPreview, "更新雙人塔人數提示");
            }, "雙塔與光之波動場地預兆");
            timeline.At(16.1, () =>
            {
                Scene.PlayMapEffect(0x2A, 8);
                Scene.PlayMapEffect(0x2B, 8);
            }, "雙塔場地預兆結束");
            timeline.At(8.13, () => Scene.Shiva.Cast(ActionId.光之波动_双塔读条, target: Scene.Shiva, castTime: 7.7f), "光之波動讀條與雙塔預兆");
            timeline.At(DarklitData.TetherAt, () =>
            {
                Tethers(111);
                // 繁中服分支（2026-12-26，使用者要求）：太近、太遠都會拉斷。改版前錄的重播沒有這個判定。
                _tethersBroken = false;
                if (TetherRange)
                    Poll(0.1, WatchTethers, "檢查光之束縛連線距離");
            }, "轉為無盡光之束縛");
            timeline.At(16.2, ResolveTowers, "南北雙人塔判定");
            timeline.At(16.2, () => Scene.Oracle.Cast(ActionId.碎灵一击_读条, executeOnFinish: false), "碎靈一擊讀條");
            timeline.At(17.04, ResolveProteans, "四近點光之波動判定");
            timeline.At(17.15, () => MoveAll(Spread, 19.15, 20.55, true), "後退分散，避開北側水晶");
            timeline.At(19.015, () =>
            {
                foreach (var slot in Waters)
                    ShowDarkWaterStackMarker(slot);
            }, "黑暗狂水分攤標記");
            timeline.At(19.3, () =>
            {
                Scene.Shiva.Cast(WingAction, omenPosition: new Vector3(WingOrigin, 0),
                    omenHeading: πf, castTime: 4.7f, executeOnFinish: false);
            }, "希瓦神聖之翼半場刀");
            timeline.At(19.2, () => Scene.Oracle.ExecuteActionEffect(ActionId.碎灵一击_读条, Scene.Oracle), "碎靈一擊讀條結束演出");
            timeline.At(19.47, () => ResolveSpiritTaker(Scene.Oracle), "碎靈一擊鎖定與跳躍");
            timeline.At(20.55, () =>
            {
                var safeDistance = Scene.Crystal.HitboxRadius + GameDataService.Instance.GetSheet<Lumina.Excel.Sheets.Action>().GetRow((uint)ActionId.黑暗狂水_分摊).EffectRange;
                // 繁中服分支（2026-12-23，使用者指定）：分攤後留在原地，連線消失才集合（原本 24.3 秒就放開）。引導最遠死刑的坦克 24.35 秒先離開。
                MoveAll(slot => Stack(slot, Scene.Crystal.Pos, safeDistance), 23.55, DarklitData.TetherEndsAt + 0.1, true);
            }, "穿到安全半場，南北四人分攤");
            timeline.At(22.35, () => Scene.Oracle.Cast(ActionId.真夜舞蹈_读条, castTime: 4.7f, executeOnFinish: false), "真夜舞蹈讀條");
            timeline.At(24.12, () =>
            {
                foreach (var target in Waters)
                    // 繁中服分支（2026-12-15）：首領傷害的出招首領是暗之巫女〔FF Logs〕。
                    Scene.Run(DarkWaterStack(Roles[target] + "的黑暗狂水", target, Group(Quadrants[target]), Scene.Oracle));
            }, "兩組黑暗狂水判定");
            timeline.At(24.2, () =>
            {
                var wing = Avoid("神聖之翼", WingAction, WingOrigin,
                    area: ActionArea.FromAction(WingAction), heading: πf);
                wing.Visual = result => Scene.Shiva.ExecuteActionEffect(WingAction, Scene.Shiva, πf, result.HitActors);
                Scene.Run(wing);
            }, "半場刀判定");
            timeline.At(24.35, () => Move(FirstTank, FirstBait(FirstTank), 27.25, 27.9, true), "指定坦克引導最遠死刑");
            timeline.At(26.3, () =>
            {
                if (NeedsInvulnerability && IsSimulated(FirstTank))
                    Scene.Party[FirstTank].UseInvulnerability();
            }, "假坦克開啟本職業無敵");
            // 繁中服分支（2026-12-23）：連線原本和過量光一起在 27.3 秒解除，改照紀錄的 14 秒；其他人這時才到場中集合。
            timeline.At(DarklitData.TetherEndsAt, () =>
            {
                foreach (var slot in Cycle)
                {
                    Scene.Party[slot].CancelTether();
                    ClearStatus(slot, StatusId.光之束缚);
                }
                for (var slot = 0; slot < 8; slot++)
                    if (slot != FirstTank)
                        Move(slot, FirstBait(slot), 28.6, 29, true);
            }, "光之束縛解除，其他人到場中集合");
            timeline.At(27.3, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    ClearStatus(slot, StatusId.过量光);
            }, "過量光解除");
            timeline.At(27.27, () => Scene.Oracle.ExecuteActionEffect(ActionId.真夜舞蹈_读条, Scene.Oracle), "真夜舞蹈讀條結束演出");
            timeline.At(27.78, () => ResolveDance(false), "真夜舞蹈最遠死刑");
            timeline.At(31.02, () => ResolveDance(true), "真夜舞蹈最近死刑");
            timeline.At(33, Complete, "完成光與暗的龍詩練習");
            return timeline;
        }

        private bool RefreshTowerPreview()
        {
            if (Now >= 16.1)
                return false;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var tower = 0; tower < 2; tower++)
            {
                var state = snapshot.InArea(TowerArea, Tower(tower)).Count == TowerPlayers ? 0x80 : 0x20;
                if (_towerStates[tower] != state)
                {
                    Scene.PlayMapEffect((uint)(0x2A + tower), (ushort)state);
                    _towerStates[tower] = state;
                }
            }
            return true;
        }

        private void Tethers(uint id)
        {
            for (var index = 0; index < 4; index++)
            {
                var slot = Cycle[index];
                Scene.Party[slot].CancelTether();
                if (id == 111)
                    ClearStatus(slot, StatusId.光之锁);
                Status(slot, id == 110 ? StatusId.光之锁 : StatusId.光之束缚, id == 110 ? 7 : DarklitData.TetherSeconds);
                Scene.Party[slot].TetherTo(Scene.Party[Cycle[(index + 1) % 4]], id);
            }
        }

        private void ResolveTowers()
        {
            var towers = new List<SimCheck>();
            for (var half = 0; half < 2; half++)
            {
                var expected = Soakers.Skip(half * TowerPlayers).Take(TowerPlayers).ToArray();
                var point = Tower(half);
                var helper = half;
                towers.Add(new AreaCheck(half == 0 ? "北側雙人塔" : "南側雙人塔", TowerArea, point)
                {
                    RequiredPlayers = TowerPlayers,
                    Rule = members => members.Any(p => !Cycle.Contains(p.Slot)) ? "無連線玩家不應踩塔。" : null,
                    Visual = result =>
                    {
                        if (result.Participants.Count < TowerPlayers)
                        {
                            Scene.GroundEffect(helper, ActionId.曝露光, point, AliveParty);
                            return;
                        }
                        Scene.PointEffect(helper, ActionId.侵蚀光, point, hitTargets: result.HitActors);
                        // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕侵蝕光 40213，冰巫女的輔助施放。
                        IncomingHit(ActionId.侵蚀光, result.HitActors, Scene.Shiva);
                    },
                    Failed = result => ReportTowerFailure(result.DescribeFailure("雙人塔", expected)
                        .WithAttribution(expected.Contains(Self) != result.Participants.Any(p => p.Slot == Self)
                            ? new[] { Self } : Array.Empty<int>()), result, Scene.Shiva)
                });
            }
            Scene.Run(towers);
        }

        private bool _tethersBroken;
        private bool TetherRange => Scene.EntityManager.PlayerBehavior.LightTetherRange;

        /// <summary>
        /// 繁中服分支（2026-12-26，使用者要求）：光之束縛期間相連兩人太近或太遠就拉斷，全員陣亡（數值與依據見 DarklitData）。
        /// 有人陣亡的那條線不檢查：陣亡時連線怎麼處理沒有足夠的紀錄。
        /// </summary>
        private bool WatchTethers()
        {
            if (_tethersBroken || Now >= DarklitData.TetherEndsAt)
                return false;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < Cycle.Length; i++)
            {
                var first = Cycle[i];
                var second = Cycle[(i + 1) % Cycle.Length];
                if (!IsAlive(first) || !IsAlive(second))
                    continue;
                var distance = Vector2.Distance(snapshot.Get(first).Position, snapshot.Get(second).Position);
                var fault = DarklitData.TetherFault(distance);
                if (fault == null)
                    continue;
                BreakTethers(first, second, FormattableString.Invariant(
                    $"{Roles[first]}與{Roles[second]}{fault}（{distance:0.0} 米），連線拉斷。相連兩人要保持 {DarklitData.TetherMinDistance:0}～{DarklitData.TetherMaxDistance:0} 米。"));
                return false;
            }
            return true;
        }

        private void BreakTethers(int first, int second, string reason)
        {
            const string mechanic = "光之束縛";
            _tethersBroken = true;
            void Burst(int slot) => Scene.GroundEffect(slot, ActionId.光之束缚, Scene.Party[slot].Pos, AliveParty);
            Burst(first);
            Burst(second);
            foreach (var slot in Cycle)
            {
                if (Scene.Party[slot].IsActive)
                    Scene.Party[slot].CancelTether();
                ClearStatus(slot, StatusId.光之束缚);
            }
            Report(MechanicError.Rule(mechanic, new[] { first, second }, reason));
            // 關閉「失誤致死」時照原作者的行為：致命失誤直接中斷模擬。
            if (!DeathOnFailure)
                throw new SimMechanicFailedException(mechanic, reason, alreadyReported: true);
            ApplyDamageDown(Enumerable.Range(0, Scene.Party.Count), Scene.Oracle);
            Scheduler.ScheduleAfter(DarklitData.TetherCollapseDelay, () =>
            {
                foreach (var slot in Cycle.Where(slot => slot != first && slot != second && IsAlive(slot)))
                    Burst(slot);
                Kill(Enumerable.Range(0, Scene.Party.Count));
            }, "其餘連線一起拉斷，全員陣亡");
        }

        private void ResolveProteans()
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            var mechanics = new List<SimCheck>();
            foreach (var target in snapshot.Nearest(Center, 4))
            {
                var heading = (float)Center.HeadingTo(target.Position);
                var bait = Avoid(Roles[target.Slot] + "引導的光之波動", ActionId.光之波动_引导, Center, target.Slot,
                    ActionArea.Cone(60, 60), heading);
                bait.LockedSnapshot = snapshot;
                bait.MaxPlayers = 1;
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。〔FF Logs〕光之波動（引導）40190，冰巫女的輔助施放，打到引導的人。
                var baitVisual = bait.Visual;
                bait.Visual = result =>
                {
                    baitVisual?.Invoke(result);
                    IncomingHit(ActionId.光之波动_引导, result.HitActors, Scene.Shiva);
                };
                bait.Rule = _ => Cycle.Contains(target.Slot) ? "連線玩家不應引導光之波動。" : null;
                bait.Failed = result => Report(result.DescribeFailure("光之波動扇形", new[] { target.Slot }, target.Slot)
                    .WithAttribution(target.Slot == Self || result.Participants.Any(p => p.Slot == Self)
                        ? new[] { Self } : Array.Empty<int>(), "可能是自身站歪了"), result);
                mechanics.Add(bait);
            }
            Scene.Run(mechanics);
        }

        private void ResolveDance(bool second)
        {
            var snapshot = PartySnapshot.Capture(Scene.Party);
            // 繁中服分支（2026-12-16）：全員陣亡時沒有最近的人，原本 .Value 拋出例外、模擬顯示錯誤（使用者回報：最遠那一下打中七人全滅後）。
            // 沒有活著的人就不放這一下。
            if (!snapshot.Nearest(Scene.Oracle.Pos).HasValue)
                return;
            var target = second ? snapshot.Nearest(Scene.Oracle.Pos).Value.Slot :
                snapshot.Members.OrderByDescending(p => Vector2.DistanceSquared(p.Position, Scene.Oracle.Pos)).First().Slot;
            var expected = second ? SecondTank : FirstTank;
            var targetPosition = snapshot.Get(target).Position;
            var landing = JumpLanding(Scene.Oracle, targetPosition);
            var heading = (float)Scene.Oracle.Pos.HeadingTo(targetPosition);
            var invulnerable = Scene.Party[target].JudgementInvulnerable;
            var mechanic = Spread(second ? "真夜舞蹈最近死刑" : "真夜舞蹈最遠死刑", target,
                second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, false);
            mechanic.LockedSnapshot = snapshot;
            mechanic.Rule = _ => target != expected ? "未由約定坦克引導跳躍。" :
                second && target == _firstHit && !invulnerable ? "連續承受兩次死刑，需要本職業無敵。" : null;
            mechanic.Visual = result =>
            {
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。這裡的 Visual 取代了 Spread 內建的那一份，所以要自己呼叫。
                // 〔FF Logs〕真夜舞蹈（最遠）40284／（最近）40285，暗之巫女。最遠打中的坦克得到物理受傷加重（2940，4 秒，施放者暗之巫女），
                // 3.2 秒後的最近（減傷表 2940：物理 ×2.84）落在同一人身上時就吃到。只在勾選時附加；已陣亡的不附加。
                // 原本附加的暗屬性耐性大幅降低（3323，10 秒）不在減傷表裡（紀錄裡不影響這兩招），不會重複加倍。
                var dance = second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远;
                IncomingHit(dance, result.HitActors, Scene.Oracle);
                if (!second && IncomingActive && IsAlive(target))
                    Scene.Party[target].SetStatus(StatusId.物理受伤加重, DanceVulnerabilitySeconds, 0, Scene.Oracle);
                Scene.Oracle.ActorMove(Scene.Oracle.Entity.Pos3D, heading, 0);
                Scene.Oracle.ExecuteActionEffect(second ? ActionId.真夜舞蹈_最近 : ActionId.真夜舞蹈_最远, Scene.Party[target], heading, result.HitActors);
                // 真夜舞蹈波及队员时，模拟沿用碎灵一击的击退距离和速度。
                SimKnockback.Resolve(Scheduler, result.HitActors, KnockbackEffect.RadialFromRow(targetPosition, SpiritTakerKnockbackRow),
                    movementAt: Scheduler.ElapsedSeconds + 1.05, exclude: Scene.Party[target],
                    beforeMovement: () => Scene.Oracle.ActorMove(new Vector3(landing, 0), heading, 0), name: "真夜舞蹈落點與擊退");
                Status(target, StatusId.暗属性耐性大幅降低, 10);
                if (!second)
                    _firstHit = target;
            };
            mechanic.Failed = result => Report(result.DescribeFailure(mechanic.Name, new[] { expected }, target)
                .WithAttribution(target == Self || expected == Self || result.Participants.Any(p => p.Slot == Self)
                    ? new[] { Self } : Array.Empty<int>(), "自身引導位置或無敵時機不正確"), result);
            Scene.Run(ProtectCrystal(mechanic, target));
            if (!second)
                MoveAll(slot => SecondBait(slot, landing), 30.3, 31.2, true);
        }

        internal int[] Cycle;
        internal int[] Waters;
        // 均按左上、右上、左下、右下排列。
        internal int[] Soakers;
        internal int[] Baiters;
        internal readonly int[] Quadrants = new int[8];
        /// <summary>
        /// 繁中服分支新增：引導光之波動與碎靈一擊分散時的位置（同 Quadrants 的排法）。
        /// 選「引導扇形前」時和 Quadrants 相同；選「碎靈一擊後」時是換位前的位置，碎靈一擊後才走到 Quadrants 的那一側分攤。
        /// </summary>
        internal readonly int[] BaitQuadrants = new int[8];
        internal int[] Priority;
        internal int FirstTank;
        internal int SecondTank;
        internal bool NeedsInvulnerability;
        internal bool RightSafe;
        internal RopeShape Shape;
        private int[] _lineup;
        internal ActionId WingAction => RightSafe ? ActionId.神圣之翼_左 : ActionId.神圣之翼_右;
        // 半场刀读条包中的技能坐标；希瓦本体始终留在场中。
        internal Vector2 WingOrigin => Center + new Vector2(RightSafe ? -20 : 20, 40);

        internal void AssignPositions(int self, DarklitDebuff initial, DarklitSolution solution, DiagonalSwap diagonal,
            SideSwap side, SomberDanceBait tanks, WingSide wing, Random random,
            DarklitWaterSwap waterSwap = DarklitWaterSwap.BeforeProteans, DarklitWaterRows waterRows = DarklitWaterRows.Random)
        {
            initial = initial.ResolveRandom(random);
            var chained = initial == DarklitDebuff.Chain || initial == DarklitDebuff.ChainWater;
            var water = initial == DarklitDebuff.ChainWater || initial == DarklitDebuff.ProteanWater;
            int[] Pick(int start, int count, int take)
            {
                var candidates = Enumerable.Range(start, count).Where(i => i != self).OrderBy(_ => random.Next()).ToList();
                if (chained && self >= start && self < start + count)
                    candidates.Insert(0, self);
                return candidates.Take(take).ToArray();
            }
            // 连线固定一坦、一奶、两名输出；分摊各点一名连线和无连线玩家。
            Cycle = Pick(0, 2, 1).Concat(Pick(2, 2, 1)).Concat(Pick(4, 4, 2)).OrderBy(_ => random.Next()).ToArray();
            var unchained = Enumerable.Range(0, 8).Where(i => !Cycle.Contains(i)).ToArray();
            Waters = new[]
            {
                chained && water ? self : Cycle.Where(i => i != self).OrderBy(_ => random.Next()).First(),
                !chained && water ? self : unchained.Where(i => i != self).OrderBy(_ => random.Next()).First()
            };
            Priority = solution == DarklitSolution.RopeHTMR ? new[] { 2, 3, 0, 1, 4, 5, 6, 7 } :
                solution == DarklitSolution.RopeHTRM ? new[] { 2, 3, 0, 1, 6, 7, 4, 5 } : Enumerable.Range(0, 8).ToArray();
            _lineup = Enumerable.Range(0, 8).OrderBy(i => Priority[i]).ToArray();
            var anchor = Cycle.OrderBy(i => Priority[i]).First();
            var offset = Array.IndexOf(Cycle, anchor);
            var ring = Enumerable.Range(0, 4).Select(i => Cycle[(offset + i) % 4]).ToArray();
            if (Priority[ring[1]] > Priority[ring[3]])
                ring = new[] { ring[0], ring[3], ring[2], ring[1] };
            Shape = Priority[ring[1]] > Priority[ring[2]] ? RopeShape.Butterfly :
                Priority[ring[2]] > Priority[ring[3]] ? RopeShape.Square : RopeShape.Hourglass;
            int[] mapping;
            if (Shape == RopeShape.Butterfly)
                mapping = new[] { 0, 2, 1, 3 };
            else if (Shape == RopeShape.Square)
                mapping = side == SideSwap.Left ? new[] { 3, 1, 0, 2 } : new[] { 0, 2, 3, 1 };
            else
                mapping = diagonal == DiagonalSwap.Main ? new[] { 3, 1, 2, 0 } : new[] { 0, 2, 1, 3 };
            Soakers = mapping.Select(i => ring[i]).ToArray();
            // 繁中服分支：換位規則抽到 DarklitData.SwapWater（同原本的寫法），保留換位前的排列給「碎靈一擊後換」使用。
            var original = _lineup.Where(i => !Cycle.Contains(i)).ToArray();
            // 繁中服分支：「暗水位置」選項。選隨機時不抽亂數、不改，和原作者相同（同一個種子結果不變）。
            Waters = DarklitData.ArrangeWaters(Waters, Soakers, original,
                waterRows == DarklitWaterRows.Random ? (bool?)null : waterRows == DarklitWaterRows.SameRow, self, random);
            Baiters = DarklitData.SwapWater(original, Soakers, Waters[0], Waters[1]);
            var proteanBaiters = waterSwap == DarklitWaterSwap.AfterSpiritTaker ? original : Baiters;
            for (var i = 0; i < 4; i++)
            {
                Quadrants[Soakers[i]] = i;
                Quadrants[Baiters[i]] = i;
                BaitQuadrants[Soakers[i]] = i;
                BaitQuadrants[proteanBaiters[i]] = i;
            }
            FirstTank = tanks == SomberDanceBait.STInvulnerable || tanks == SomberDanceBait.STThenMT ? 1 : 0;
            SecondTank = tanks == SomberDanceBait.MTThenST ? 1 : tanks == SomberDanceBait.STThenMT ? 0 : FirstTank;
            NeedsInvulnerability = FirstTank == SecondTank;
            RightSafe = wing.ResolveRandom(random) == WingSide.Left;
        }

        internal int[] Group(int quadrant) => Enumerable.Range(0, 8).Where(i => Quadrants[i] / 2 == quadrant / 2).ToArray();
        internal Vector2 Tower(int northSouth) => Center + new Vector2(0, northSouth == 0 ? -8 : 8);
        internal SimPosition InitialPosition(int slot)
        {
            var index = Array.IndexOf(_lineup, slot);
            return SimPosition.Ellipse(Center + new Vector2((index % 4 - 1.5f) * 2.5f, index < 4 ? -5 : 5), 0.5f);
        }

        internal SimPosition TowerOrBait(int slot)
        {
            var quadrant = BaitQuadrants[slot];
            var signX = quadrant % 2 == 0 ? -1 : 1;
            var signY = quadrant < 2 ? -1 : 1;
            return SimPosition.Ellipse(Center + (Cycle.Contains(slot) ? new Vector2(signX * 2, signY * 10)
                : new Vector2(signX * 4.53154f, signY * 2.11309f)), Cycle.Contains(slot) ? 0.45f : 0.12f);
        }

        internal SimPosition Spread(int slot)
        {
            // 繁中服分支：碎靈一擊分散時還沒換水（選「碎靈一擊後換」時），用換位前的位置。
            var q = BaitQuadrants[slot];
            var x = (q % 2 == 0 ? -1 : 1) * (Cycle.Contains(slot) ? 3.4f : 8.2f);
            var y = (q < 2 ? -1 : 1) * (Cycle.Contains(slot) ? q < 2 ? 7.1f : 8.2f : 3.4f);
            return SimPosition.Ellipse(Center + new Vector2(x, y), 0.25f);
        }

        internal SimPosition Stack(int slot, Vector2 crystal, float safeDistance)
        {
            if (Quadrants[slot] >= 2)
                return SimPosition.Ellipse(Center + new Vector2(RightSafe ? 2.5f : -2.5f, 9), 2);

            // 北侧点名者必须比队友更靠场中；跟着队友站位会使分摊波及水晶。
            var targeted = Waters.Contains(slot);
            return SimPosition.AnnularSector(crystal, safeDistance + (targeted ? 1.05f : -1),
                (RightSafe ? 15 : -15).Deg(), targeted ? 0.95f : 1, (targeted ? 5 : 13).Deg());
        }
        internal SimPosition FirstBait(int slot) => SimPosition.Ellipse(Center +
            (slot == FirstTank ? DarklitData.FarBait(RightSafe) : new Vector2(RightSafe ? 2 : -2, 0)), 0.45f);
        internal SimPosition SecondBait(int slot, Vector2 landing) => SimPosition.Ellipse(
            slot == SecondTank ? landing + Vector2.Normalize(Center - landing) * 1.5f : Center, slot == SecondTank ? 0.3f : 1.1f);
    }
}
