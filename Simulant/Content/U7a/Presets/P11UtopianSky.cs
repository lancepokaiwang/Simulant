using Simulant.Content.U7a.Abilities;
using Simulant.Content.U7a.Data;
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
    internal enum UtopianSkyVariant
    {
        Any, Stack, Spread
    }

    internal enum UtopianSkyStackRole
    {
        Any, Healers, Tanks
    }

    // 繁中服移植時新增。原作者沒有這段機制的預設；時間、技能編號與範圍取自公開資料，沒有實戰回放可對照：
    // BossMod FRUStates.P1UtopianSky、P1UtopianSky.cs、FRUEnums.cs，以及 cactbot futures_rewritten.txt。
    // 讀條 4 秒後首領消失；讀條結束後 5.2 秒，場邊三個分身舉手，0.2 秒後連鎖爆印引爆（坦克與最近的一人）；
    // 再 8.9 秒後三條直線（長 50、寬 16）結算，0.8 秒後結算四人分攤或八人分散。
    [PhaseSelectionOrder(1.1)]
    internal sealed class P11乐园绝技 : U7aPreset
    {
        public override string Name => "P1-1 樂園絕技";
        public override string Author => "Claude（依 BossMod、cactbot 資料）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照，演出細節可能與實戰有出入。\n\n" +
            "首領消失後，八個方位各有一個分身，其中三個會舉手並沿直線橫掃全場。兩端都沒有舉手的那一條線是安全線。" +
            "先在自己的方位確認分身；自己或對面的分身舉手就先進中央，最後全員到安全線的兩端處理四人分攤或八人分散。\n\n" +
            "開場時 MT 帶著連鎖爆印，會在分身舉手後引爆，ST 站在 MT 順時針方向約一點半鐘的位置，當離 MT 最近的人並與 MT 保持 10 以上距離，其他人遠離。\n\n" +
            "站位：MT 北、ST 東北（開場先站一點半鐘方向陪 MT 吃連鎖爆印）、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 南。" +
            "MT 組（MT、H1、D1、D3）去安全線位於北、西北、西、西南的那一端，ST 組（ST、H2、D2、D4）去另一端。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<UtopianSkyVariant>(nameof(Variant), "分攤或分散", UtopianSkyVariant.Any, new Map<UtopianSkyVariant>
            {
                [UtopianSkyVariant.Any] = "隨機",
                [UtopianSkyVariant.Stack] = "四人分攤",
                [UtopianSkyVariant.Spread] = "八人分散"
            }),
            new ComboBoxOption<UtopianSkyStackRole>(nameof(StackRole), "分攤點名對象", UtopianSkyStackRole.Any, new Map<UtopianSkyStackRole>
            {
                [UtopianSkyStackRole.Any] = "隨機",
                [UtopianSkyStackRole.Healers] = "治療",
                [UtopianSkyStackRole.Tanks] = "坦克"
            }),
            new CheckBoxOption(nameof(Fidget), "安全位的隊友會小幅晃動", true,
                "實戰中站在安全線上的人也可能稍微移動，讓人難以判斷他有沒有往中央走。勾選時，不需要進中央的隊友都會小幅移動一到兩次再回原位。")
        };

        private const int LineHelperStart = 8;
        // 數值集中在 Data/UtopianSkyData.cs（含各項來源）；這裡保留原本的名稱。
        private const float CastDuration = UtopianSkyData.CastDuration;
        private const double ResolveAt = UtopianSkyData.ResolveAt;
        private const double ImagesAppearAt = UtopianSkyData.ImagesAppearAt;
        private const double ArmsRaisedAt = UtopianSkyData.ArmsRaisedAt;
        private const double BurnMarkAt = UtopianSkyData.BurnMarkAt;
        private const double LinesAt = UtopianSkyData.LinesAt;
        private const double StackSpreadAt = UtopianSkyData.StackSpreadAt;
        private const float EdgeRadius = UtopianSkyData.EdgeRadius;
        private const float ImageRadius = UtopianSkyData.ImageRadius;
        private const float LineLength = UtopianSkyData.LineLength;
        private const float LineWidth = UtopianSkyData.LineWidth;
        private const float StackDistance = UtopianSkyData.StackDistance;
        private static readonly double StInitialOffset = UtopianSkyData.StInitialOffset;
        private static readonly int[] ClockSpots = UtopianSkyData.ClockSpots;
        private static readonly Vector2[] SpreadOffsets = UtopianSkyData.SpreadOffsets;
        private static readonly int[][] Groups = UtopianSkyData.Groups;
        private const float ImageVisibleRange = UtopianSkyData.ImageVisibleRange;
        private const double VisibilityInterval = UtopianSkyData.VisibilityInterval;
        private readonly SimActor[] _images = new SimActor[8];
        private readonly bool[] _imageShown = new bool[8];
        private bool _fogActive;
        private bool _armsRaised;
        private bool[] _dangerousSpot;
        private int _safeLane;
        private bool _stack;
        private bool _stackOnHealers;

        [SimOption] public UtopianSkyVariant Variant { get; set; }
        [SimOption] public UtopianSkyStackRole StackRole { get; set; }
        [SimOption(IsOptional = true)] public bool Fidget { get; set; } = true;
        protected override double OpeningLeadIn => 4;

        public P11乐园绝技() : base(16, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _stack = Variant == UtopianSkyVariant.Any ? Random.Next(2) == 0 : Variant == UtopianSkyVariant.Stack;
            _stackOnHealers = StackRole == UtopianSkyStackRole.Any ? Random.Next(2) == 0 : StackRole == UtopianSkyStackRole.Healers;
            _fogActive = false;
            _armsRaised = false;
            _safeLane = Random.Next(4);
            _dangerousSpot = new bool[8];
            for (var lane = 0; lane < 4; lane++)
            {
                if (lane != _safeLane)
                    _dangerousSpot[lane + (Random.Next(2) == 0 ? 0 : 4)] = true;
            }
        }

        private static double SpotHeading(int clockSpot) => Math.PI - clockSpot * Math.PI / 4;
        private static Vector2 ClockPosition(int clockSpot, float radius) => Center + radius * UnitVector(SpotHeading(clockSpot));

        protected override SimPosition InitialPartyPosition(int slot)
            // ST 開場站在約一點半鐘方向（北偏東 38°），是離 MT 最近的人，兩人相距約 12.4，剛好不互相波及；
            // 西北的 D3 離 MT 約 14.5。
            => slot == 1 ? Spot(Center + EdgeRadius * UnitVector(Math.PI - StInitialOffset), 0.3f)
                : Spot(ClockPosition(ClockSpots[slot], EdgeRadius), 0.3f);

        private Vector2 FinalPosition(int slot)
        {
            var group = slot % 2;
            // MT 組去安全線位於北、西北、西、西南的一端（方位 0、7、6、5），ST 組去另一端。
            var end = group == 0 ? (_safeLane == 0 ? 0 : _safeLane + 4) : (_safeLane == 0 ? 4 : _safeLane);
            var heading = SpotHeading(end);
            var along = UnitVector(heading);
            var across = UnitVector(heading - Math.PI / 2);
            if (_stack)
                return Center + StackDistance * along;

            var offset = SpreadOffsets[Array.IndexOf(Groups[group], slot)];
            return Center + offset.X * along + offset.Y * across;
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(_images.Length, ready);
            for (var i = 0; i < _images.Length; i++)
            {
                var index = i;
                var position = ClockPosition(index, ImageRadius);
                // 串接執行時分身要到這段機制才出現，先生成在場外遠處。
                Scene.SpawnMechanicActor(17820, 9708, 3021, 0xA55BF5, Embedded ? ParkedPosition : position, (float)position.HeadingTo(Center), actor =>
                {
                    _images[index] = actor;
                    // 分身在起霧後才依距離顯示；生成時先標記為顯示，下面統一隱藏。
                    _imageShown[index] = true;
                    actorReady();
                });
            }
        }

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-4, () =>
            {
                // 串接執行時仇恨與普攻由完整流程統一安排。
                if (!Embedded)
                    FaceTopEnmity(Boss);
                // 串接執行時狀態來自前一段的連鎖爆印銘刻，這裡只對還活著的持有者校正剩餘時間；持有者已陣亡就不會有爆印。
                // 繁中服分支（2026-12-14，仇恨接續後的檢查）：單獨練習時固定由 MT 帶（本預設的情境：MT 吃了第一次連鎖爆印銘刻，ST 站一點半鐘陪吃）。
                // 原本取當下一仇：單獨練習時開場剛重設仇恨（MT 第一），結果相同；但從重播清單選這一段重播時仇恨照紀錄還原，
                // 第一次爆印換 T 後一仇是 ST，爆印卻在讀條開始時的 MT 身上，取一仇會讓 ST 多一個不會引爆的連鎖爆印。
                // 紀錄裡實際的持有者在段落零點由重播還原（MT 在那之前已陣亡時，還原陣亡會清掉 MT 身上這一個）。
                var holder = Embedded ? FindAliveWithStatus(StatusId.连锁爆印) : 0;
                if (IsAlive(holder))
                    Scene.Party[holder].SetStatus(StatusId.连锁爆印, (float)(4 + BurnMarkAt), 0, Boss);
            }, "絕命戰士仇恨與連鎖爆印");
            if (!Embedded)
            {
                ScheduleAtOrNow(-3, () => AttackTopEnmity(ActionId.AA_P1), "絕命戰士普攻");
                // 完整流程由 P1Full 排臺詞，單案才在此播放。
                ScheduleAtOrNow(P1Schedule.UtopianLineAt - P1Schedule.UtopianSkyAt,
                    () => Scene.ShowDialogue(Self, 1, FatebreakerName, Boss), "樂園絕技臺詞");
            }
            foreach (var time in new[] { -3.9, -2.0, 0.0 })
            {
                ScheduleAtOrNow(time, () =>
                {
                    for (var i = 0; i < _images.Length; i++)
                        ShowImage(i, false, force: true);
                }, "隱藏全部分身");
            }
            ScheduleAtOrNow(-3.9, () => _host.LogVerbose($"[樂園絕技] 自身位置 {Scene.Party[Self].Pos}，危險方位 " +
                string.Join(",", Enumerable.Range(0, 8).Where(i => _dangerousSpot[i]))), "記錄樂園絕技初始狀態");
        }

        protected override SimTimeline BuildExercise()
        {
            var castAction = _stack ? ActionId.乐园绝技_分摊读条 : ActionId.乐园绝技_分散读条;
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    // 讀條列顯示 3.7 秒（FFLogs 記錄），結算在 3.97 秒（繁中服分支，見 UtopianSkyData.ResolveAt）。
                    CastFrom(Boss, castAction, CastDuration - 0.3f);
                    MoveAll(slot => InitialPartyPosition(slot), 1.5, BurnMarkAt + 0.1, urgent: true);
                }, "樂園絕技讀條，全隊就方位")
                // 繁中服分支：結算與首領消失原為 4.3、4.5 秒，改為同一刻（〔FF Logs〕3.97 秒），結算節點在前。
                .At(ResolveAt, () => Boss.ExecuteActionEffect(castAction, Boss, null, null, 1, 0.6f), "樂園絕技讀條結算")
                .At(ResolveAt, () =>
                {
                    // 繁中服分支（2026-12-15）：原本在這裡播 7737（warp/warp_start，2026-12-10 推論加的）。
                    // 結算招式本身的結束動作是 hide/mon_sp005（跳起隱身）〔遊戲資料〕，同一刻播 7737 會蓋掉上天的動作；
                    // 改在 2 秒後播不帶動作的 7740（見下一個節點），P1 完整的 7747 重新出現照舊。
                    // 實戰此時場地起霧，每個人只看得到自己身後的分身。
                    _host.EnvironmentService.SetWeather(Scene.P1_Fog.Weather, 2);
                    Boss.SetTargetable(false);
                    Scene.EntityManager.SetEnemyListVisibility(Boss, false);
                }, "絕命戰士消失")
                .At(ResolveAt + TransitionData.UtopianSkyVanishDelay, () => Play(Boss, TransitionData.UtopianSkyVanishTimeline),
                    "絕命戰士維持離場（推論）")
                .At(ImagesAppearAt, () =>
                {
                    _fogActive = true;
                    // 繁中服分支（2026-12-23）：〔記錄檔〕出現時播 7747。只有看得到的才播。
                    UpdateImageVisibility();
                    for (var i = 0; i < _images.Length; i++)
                        if (_imageShown[i])
                            Play(_images[i], TransitionData.AppearTimeline);
                }, "霧中分身開始依距離顯示")
                // 繁中服分支（2026-12-23）：〔記錄檔〕舉手約 3 秒後八個分身都隱去，不會一直站到直線結算。
                .At(UtopianSkyData.ImagesLeaveAt, () =>
                {
                    _fogActive = false;
                    for (var i = 0; i < _images.Length; i++)
                        if (_imageShown[i])
                            Play(_images[i], _dangerousSpot[i] ? UtopianSkyData.RaisedImageLeaveTimeline : UtopianSkyData.ImageLeaveTimeline);
                }, "分身隱去")
                .At(UtopianSkyData.ImagesLeaveAt + UtopianSkyData.ImageLeaveSeconds, HideAllImages, "分身停到場外")
                .At(UtopianSkyData.LineCastAt, () =>
                {
                    for (var i = 0; i < 3; i++)
                        CastFromWithSelfEffect(Scene.PlaceHelper(LineHelperStart + 3 + i, Center, 0),
                            ActionId.爆破领域_读条, UtopianSkyData.LineCastDuration);
                }, "爆破領域三個輔助施法者讀條")
                .At(ArmsRaisedAt, () =>
                {
                    _armsRaised = true;
                    for (var i = 0; i < _images.Length; i++)
                    {
                        if (_dangerousSpot[i] && _imageShown[i])
                            _images[i].ActorControl(ActorControlCategory.SetModelState, 4);
                    }
                }, "三個分身舉手")
                .At(BurnMarkAt, () => BurnMark.Detonate(this), "連鎖爆印引爆")
                .At(BurnMarkAt + 0.2, () => Move(1, Spot(ClockPosition(ClockSpots[1], EdgeRadius), 0.3f),
                    BurnMarkAt + 1.2, BurnMarkAt + 1.3, urgent: true), "ST 靠回東北方位")
                .At(ArmsRaisedAt + 0.6, FidgetSafePlayers, "安全位的隊友小幅晃動")
                .At(ArmsRaisedAt + 1.5, MoveSeenDangerToCenter, "看到分身舉手的人先進中央")
                .At(ArmsRaisedAt + 4.8, () => MoveAll(slot => Spot(FinalPosition(slot), 0.2f),
                    LinesAt - 1.5, StackSpreadAt + 0.3, urgent: true), "全員前往安全線兩端")
                .At(LinesAt - 0.1, () =>
                {
                    // 直線由分身本體施放，結算前讓舉手的三個分身現形，特效才會顯示。
                    _fogActive = false;
                    for (var i = 0; i < _images.Length; i++)
                        ShowImage(i, _dangerousSpot[i]);
                }, "舉手的分身現形")
                .At(LinesAt, ResolveLines, "三條直線結算")
                .At(StackSpreadAt, ResolveStackOrSpread, "四人分攤或八人分散結算")
                .At(StackSpreadAt + 1.5, () =>
                {
                    for (var i = 0; i < _images.Length; i++)
                    {
                        if (_imageShown[i])
                            Play(_images[i], 7737);
                    }
                    _host.EnvironmentService.SetWeather(Scene.P1.Weather, 2);
                }, "分身退場，霧散去")
                .At(StackSpreadAt + 2.8, () =>
                {
                    for (var i = 0; i < _images.Length; i++)
                        ShowImage(i, false, force: true);
                }, "舉手的分身停到場外")
                .At(StackSpreadAt + 3, Complete, "樂園絕技結束");
            for (var time = ImagesAppearAt + VisibilityInterval; time < UtopianSkyData.ImagesLeaveAt; time += VisibilityInterval)
                timeline.At(time, UpdateImageVisibility, "依距離更新分身顯示");
            return timeline;
        }

        // 隱藏的分身同時關閉繪製並移到場外遠處；只關閉繪製時，分身仍會被客戶端重新畫出來。
        private static readonly Vector2 ParkedPosition = Center + new Vector2(0, -300);

        private void ShowImage(int index, bool show, bool force = false)
        {
            if (_imageShown[index] == show && !force)
                return;

            var changed = _imageShown[index] != show;
            _imageShown[index] = show;
            var image = _images[index];
            if (show)
            {
                var position = ClockPosition(index, ImageRadius);
                image.ActorSetPos(new Vector3(position, 0), (float)position.HeadingTo(Center));
                image.EnableDraw();
                if (_dangerousSpot[index] && _armsRaised)
                    image.ActorControl(ActorControlCategory.SetModelState, 4);
            }
            else
            {
                image.Entity.DisableDraw();
                image.ActorSetPos(new Vector3(ParkedPosition, 0), 0);
            }

            if (changed)
                _host.LogVerbose($"[樂園絕技] 分身 {index}（方位 {index}）{(show ? "顯示" : "隱藏")}");
        }

        internal void HideAllImages()
        {
            for (var i = 0; i < _images.Length; i++)
                ShowImage(i, false, force: true);
        }

        private void UpdateImageVisibility()
        {
            if (!_fogActive)
                return;

            var self = Me.Pos;
            for (var i = 0; i < _images.Length; i++)
            {
                var show = Vector2.Distance(self, ClockPosition(i, ImageRadius)) <= ImageVisibleRange;
                // 隱藏狀態每次都重新套用，避免客戶端自行恢復繪製。
                ShowImage(i, show, force: !show);
            }
        }

        protected override void OnStop()
        {
            base.OnStop();
            _host.EnvironmentService.SetWeather(Scene.P1.Weather);
        }

        // 安全線上的隊友不需要進中央，但實戰中仍可能稍微走動（使用者說明）。幅度與機率是自訂的，沒有資料依據。
        private void FidgetSafePlayers()
        {
            if (!Fidget)
                return;

            for (var i = 0; i < 8; i++)
            {
                var slot = i;
                var spot = ClockSpots[slot];
                if (!IsSimulated(slot) || _dangerousSpot[spot] || _dangerousSpot[(spot + 4) % 8])
                    continue;

                var home = ClockPosition(spot, EdgeRadius);
                var inward = Vector2.Normalize(Center - home);
                var sideways = new Vector2(-inward.Y, inward.X);
                // ST 這時還在走回東北方位，晚一點才開始。
                var time = ArmsRaisedAt + (slot == 1 ? 1.9 + Random.NextDouble() * 0.6 : 0.8 + Random.NextDouble() * 1.2);
                var moves = 1 + Random.Next(2);
                for (var move = 0; move < moves && time < ArmsRaisedAt + 4.0; move++)
                {
                    var forward = 0.4f + (float)Random.NextDouble() * 1.4f;
                    var side = ((float)Random.NextDouble() - 0.5f) * 1.2f;
                    var target = home + inward * forward + sideways * side;
                    var start = time;
                    var stay = 0.3 + Random.NextDouble() * 0.5;
                    var back = start + 0.35 + stay;
                    // 回到原位的時間必須早於全員出發前往安全線兩端的時間，排不下就不再晃動。
                    if (back + 0.4 > ArmsRaisedAt + 4.5)
                        break;
                    ScheduleAtOrNow(start, () => Move(slot, Spot(target, 0.1f), start + 0.35, start + 0.35 + stay), "隊友小幅走動");
                    ScheduleAtOrNow(back, () => Move(slot, Spot(home, 0.3f), back + 0.4, ArmsRaisedAt + 4.7), "隊友回到原位");
                    time = back + 0.5 + Random.NextDouble() * 0.6;
                }
            }
        }

        private void MoveSeenDangerToCenter()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                var spot = ClockSpots[slot];
                // 自己或正對面的分身舉手，這條線就不安全。
                if (_dangerousSpot[spot] || _dangerousSpot[(spot + 4) % 8])
                    Move(slot, Spot(Center, 3), ArmsRaisedAt + 4.2, ArmsRaisedAt + 4.7, urgent: true);
            }
        }

        private void ResolveLines()
        {
            var lines = new List<SimCheck>();
            var helper = LineHelperStart;
            for (var i = 0; i < _images.Length; i++)
            {
                if (!_dangerousSpot[i])
                    continue;

                var position = ClockPosition(i, ImageRadius);
                var image = _images[i];
                var heading = (float)position.HeadingTo(Center);
                var line = Avoid("分身直線", ActionId.爆破领域, position, helper++, ActionArea.Rectangle(LineLength, LineWidth),
                    heading, MechanicFailureSeverity.Fatal);
                // 實戰由分身本體施放，輔助施法者放不出這個特效。
                line.Visual = result => image.ExecuteActionEffect(ActionId.爆破领域, image, heading, result.HitActors, 1, 0.6f);
                lines.Add(line);
            }
            Scene.Run(lines);
        }

        private void ResolveStackOrSpread()
        {
            var mechanics = new List<SimCheck>();
            if (_stack)
            {
                for (var group = 0; group < 2; group++)
                {
                    // 每組一個點名：治療為 H1、H2，坦克為 MT、ST。
                    var original = _stackOnHealers ? Groups[group][1] : Groups[group][0];
                    var members = Groups[group];
                    // 點名的人已陣亡時改點別人（使用者說明）。改點誰沒有資料，這裡從同組還活著的人裡選，全組的站位才仍然成立。
                    var target = RetargetIfDead(original, slot => members.Contains(slot));
                    if (target < 0)
                        continue;
                    var stack = Stack("四人分攤", target, 4, members, ActionId.罪炎_四人分摊);
                    stack.MaxPlayers = 4;
                    mechanics.Add(stack);
                }
            }
            else
            {
                for (var slot = 0; slot < 8; slot++)
                    mechanics.Add(Spread("八人分散", slot, ActionId.罪雷_分散, protectCrystal: false));
            }
            Scene.Run(mechanics);
        }
    }
}
