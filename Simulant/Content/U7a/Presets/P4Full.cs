using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-12，依使用者要求）：把 P4 的兩個預設依實戰順序串起來，並補上原作者沒有做的段落
    // （開場的賦形＋天光輪迴＋忘卻的此岸、龍詩之後的第一次死亡輪迴＋無盡頓悟、結尾的狂暴讀條）。
    //
    // 時間以希瓦可以選中為 0 秒（cactbot 時間軸 futures_rewritten.txt 的 680.8）。
    //   〔cactbot〕賦形 689.2、天光輪迴 702.9（持續 5.1 秒）、忘卻的此岸 705.4、暗之巫女可選中 706.2、
    //             光與暗的龍詩 714.9、忘卻的此岸 744.4、暗之巫女回場中 745.4、死亡輪迴 750.7、無盡頓悟 760.8、
    //             換位 765.1、時間結晶 776.3、狂暴開始讀條 846.5、狂暴 856.5。
    //   〔BossMod〕（FRUStates.cs、FRUEnums.cs）賦形讀 3 秒；天光輪迴的預兆讀條 2.5 秒，之後在原地連續傷害 10 次；
    //             死亡輪迴讀 4 秒、讀完 0.9 秒後第一次分攤、
    //             之後每 1.1 秒一次共 4 次；無盡頓悟讀 6 秒、讀完 0.9 秒後分攤。
    // 兩個預設的起點由它們自己的時間軸與 cactbot 對照得出：
    //   光與暗的龍詩：雙塔 16.2 秒對應 726.1、真夜舞蹈最遠 27.78 秒對應 737.7 → 29.1
    //   時間結晶：黑暗狂水 22.888 秒對應 789.3、黑暗神聖 27.885 秒對應 794.3 → 85.6
    // 時間結晶那個預設的結尾已經包含第二次死亡輪迴與無盡頓悟，這裡不重複。
    //
    // 〔自訂〕的部分：天光輪迴前的集合位置與躲開的方向、第一次死亡輪迴時兩位首領的位置（比照時間結晶預設結尾的站法）、
    //         段落之間隊員走位的時機、聖龍何時顯示。這些沒有資料來源。
    [PhaseSelectionOrder(4.9)]
    internal sealed class P4完整 : U7aPreset
    {
        public override PhaseData Phase => Scene.P4;
        public override string Name => "P4 完整";
        public override string Author => "Claude（串接現有預設並補上缺少的段落）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 12);
        public override string Description => "繁中版新增，沒有實戰記錄檔可對照。\n\n" +
            "依實戰順序連續演出：賦形 → 天光輪迴＋忘卻的此岸 → 光與暗的龍詩 → 死亡輪迴＋無盡頓悟 → 時間結晶（含第二次死亡輪迴＋無盡頓悟）→ 狂暴讀條，全長約 3 分鐘。\n" +
            "龍詩與時間結晶沿用你在「P4-1」「P4-2」單獨練習時選的選項（開場加速除外）。\n\n" +
            "補上的段落：\n" +
            "· 天光輪迴：每個人腳下出現圓圈，之後連續傷害 10 次。全隊先集合，圓圈出現後一起離開。只判定你自己有沒有站在圓圈裡。\n" +
            "· 第一次死亡輪迴：MT、ST 各帶四人分攤 4 次（MT 組在西、ST 組在東）；無盡頓悟：全員在場中偏南分攤。\n" +
            "· 賦形、忘卻的此岸、狂暴（記憶終結＋絕對零度）：只有讀條與演出。實戰要在狂暴讀完前打完 P4，這裡不計算血量，讀完就結束。\n" +
            "無盡頓悟在實戰中會檢查兩位首領的血量差，這裡沒有模擬。\n\n" +
            "各段的時間取自公開的時間軸；集合與躲避的位置、段落之間走位的時機是自訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };

        // ── 編號 ──〔BossMod〕FRUEnums.cs；技能名稱與讀條秒數已和繁中版客戶端的技能表核對（2026-12-12）。
        private const uint Materialization = 40246, AkhRhai = 40237, AkhRhaiHit = 40238;
        private const uint MemorysEndP4 = 40305, AbsoluteZeroP4 = 40245;

        // ── 時間 ──
        // 〔cactbot〕賦形 689.2（讀條 3 秒）、聖龍護甲 700.4、天光輪迴第一次傷害 702.9、持續 5.1 秒。
        private const double MaterializationCastAt = 8.4 - 3;
        private const double DrachenArmorAt = 19.6;
        private const double AkhRhaiBaitAt = 19.6;
        private const float AkhRhaiCast = 2.5f;
        private const double AkhRhaiFirstHitAt = 22.1;
        private const double AkhRhaiLastHitAt = AkhRhaiFirstHitAt + 5.1;
        private const int AkhRhaiHits = 10;
        // 忘卻的此岸讀 5 秒〔BossMod〕，結算在 705.4 與 744.4〔cactbot〕。
        private const double FirstEdgeCastAt = 24.6 - 5;
        private const double OracleAppearsAt = 25.4;
        private const double DarklitAt = 29.1;
        private const double SecondEdgeCastAt = 63.6 - 5;
        private const double OracleCenterAt = 64.6;
        private const double AkhMornCastAt = 65.0;
        private const double AkhMornFirstHitAt = AkhMornCastAt + 4 + 0.9;
        private const double AkhMornInterval = 1.1;
        private const double MornAfahCastAt = 73.1;
        private const double MornAfahHitAt = MornAfahCastAt + 6 + 0.9;
        private const double RepositionAt = 84.3;
        private const double CrystallizeAt = 85.6;
        private const double EnrageCastAt = 165.7;
        private const float EnrageCast = 10;
        private const double EndsAt = EnrageCastAt + EnrageCast + 1;

        private static readonly ActionArea AkhRhaiArea = ActionArea.Circle(4);
        // 〔自訂〕天光輪迴前全隊集合在首領南側，圓圈出現後往北穿過首領離開。
        private static Vector2 AkhRhaiStack => Center + new Vector2(0, 7);
        private static Vector2 AkhRhaiEscape => Center + new Vector2(0, -4);

        private P41光与暗的龙诗 _darklit;
        private P42时间结晶 _crystallize;
        private readonly List<Vector2> _puddles = new List<Vector2>();
        private bool _puddleWarned;

        internal override double EmbedDuration => EndsAt;
        // 〔自訂〕實戰打倒兩位首領後有約 77 秒的過場動畫〔BossMod〕，這裡沒有製作，只留 8 秒。
        internal override double EmbedNextPhaseAt => EndsAt + 8;
        protected override bool IsP4 => true;
        protected override double OpeningLeadIn => 2;

        // 輔助施法者的數量取各段中最多的（時間結晶），各段共用同一批；天光輪迴用前 8 個。
        public P4完整() : base(Math.Max(P42时间结晶.EmbedHelperCount, 11), 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareDarklit(ready);

        protected override void PrepareExercise()
        {
            _darklit = new P41光与暗的龙诗();
            _darklit.EmbedWithSavedOptions(this);
            _darklit.FastOpening = false;
            _crystallize = new P42时间结晶();
            _crystallize.Embed(this);
        }

        // 〔自訂〕P3 結束後全隊在場中偏南。
        protected override SimPosition InitialPartyPosition(int slot) => Spot(AkhRhaiStack, 2);

        protected override void PrepareAdditionalActors(Action ready)
            => _darklit.EmbedActors(this, () => _crystallize.EmbedActors(ready));

        protected override void BeforeMainTimeline()
        {
            // 暗之巫女在天光輪迴途中才出現；聖龍在「聖龍護甲」時才顯示。
            Scene.Oracle.SetTargetable(false);
            Scene.Oracle.Entity.DisableDraw();
            Scene.Wyrm.Entity.DisableDraw();
        }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(0, () => MoveAll(_ => Spot(AkhRhaiStack, 1.2f), AkhRhaiBaitAt - 4, AkhRhaiBaitAt + 0.1), "集合，準備引導天光輪迴");
            timeline.At(MaterializationCastAt, () => CastFrom(Scene.Shiva, (ActionId)Materialization, 3), "賦形讀條");
            timeline.At(DrachenArmorAt, () => Scene.Wyrm.EnableDraw(), "聖龍護甲：聖龍出現");
            timeline.At(AkhRhaiBaitAt, BaitAkhRhai, "天光輪迴：每人腳下出現圓圈");
            for (var i = 0; i < AkhRhaiHits; i++)
                timeline.At(AkhRhaiFirstHitAt + i * (AkhRhaiLastHitAt - AkhRhaiFirstHitAt) / (AkhRhaiHits - 1), HitAkhRhai, "天光輪迴連續傷害");
            timeline.At(FirstEdgeCastAt, CastEdge, "忘卻的此岸讀條");
            timeline.At(OracleAppearsAt, () =>
            {
                Scene.Oracle.EnableDraw();
                Scene.Oracle.SetTargetable(true);
            }, "暗之巫女出現");
            _darklit.EmbedInto(timeline, this, DarklitAt, 0.5);

            timeline.At(SecondEdgeCastAt, CastEdge, "忘卻的此岸讀條");
            timeline.At(OracleCenterAt, () =>
            {
                // 〔自訂〕兩位首領的位置比照時間結晶預設結尾的死亡輪迴。
                Scene.Shiva.ActorMove(new Vector3(Center + new Vector2(-3.54f, 0), 0), 0, 90);
                Scene.Wyrm.ActorMove(new Vector3(Center + new Vector2(-3.54f, 0), 0), 0, 60);
                Scene.Oracle.ActorMove(new Vector3(Center + new Vector2(3.54f, 0), 0), 0, 90);
                MoveAll(P42时间结晶.AkhMorn, AkhMornFirstHitAt - 1.2, MornAfahCastAt);
            }, "首領回到場中，全隊左右分組");
            timeline.At(AkhMornCastAt, () =>
            {
                Scene.Shiva.Cast(ActionId.死亡轮回_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.死亡轮回_暗读条, target: Scene.ST);
            }, "死亡輪迴雙讀條");
            for (var hit = 0; hit < 4; hit++)
            {
                var number = hit + 1;
                timeline.At(AkhMornFirstHitAt + hit * AkhMornInterval, () => ResolveAkhMorn(number), $"死亡輪迴第 {number} 次分攤");
            }
            timeline.At(MornAfahCastAt, () =>
            {
                Scene.Shiva.Cast(ActionId.无尽顿悟_光读条, target: Scene.MT);
                Scene.Oracle.Cast(ActionId.无尽顿悟_暗读条, target: Scene.MT);
                MoveAll(_ => P42时间结晶.MornAfah, MornAfahHitAt - 1.5, MornAfahHitAt + 0.3);
            }, "無盡頓悟雙讀條與八人集合");
            timeline.At(MornAfahHitAt, ResolveMornAfah, "無盡頓悟八人分攤");
            timeline.At(MornAfahHitAt + 0.5, () => MoveAll(_ => Spot(Center, 5), RepositionAt, CrystallizeAt + 10),
                "走到時間結晶的起始站位");
            timeline.At(RepositionAt, () =>
            {
                // 時間結晶預設開場的位置：希瓦與聖龍在南側面朝南，暗之巫女在場中面朝北。
                var south = Center + new Vector2(0, 5);
                Scene.Shiva.ActorMove(new Vector3(south, 0), 0, 90);
                Scene.Wyrm.ActorMove(new Vector3(south, 0), 0, 60);
                Scene.Oracle.ActorMove(new Vector3(Center, 0), πf, 90);
            }, "首領換位");
            _crystallize.EmbedInto(timeline, this, CrystallizeAt);

            timeline.At(EnrageCastAt, () =>
            {
                CastFrom(Scene.Oracle, (ActionId)MemorysEndP4, EnrageCast);
                CastFrom(Scene.Shiva, (ActionId)AbsoluteZeroP4, EnrageCast);
            }, "狂暴讀條（記憶終結＋絕對零度）");
            timeline.At(EnrageCastAt + EnrageCast, () =>
            {
                Scene.Oracle.StopCasting();
                Scene.Shiva.StopCasting();
                _host.LogSim("P4 完整：狂暴讀條結束。實戰要在這之前打完 P4，本輪到此為止。接下來是 P5。");
            }, "狂暴讀條結束");
            timeline.At(EndsAt, () =>
            {
                Scene.Oracle.SetTargetable(false);
                Scene.Shiva.SetTargetable(false);
                Scene.SetCombatTarget(null);
                Complete();
            }, "兩位首領無法選中，P4 完整結束");
            return timeline;
        }

        private void CastEdge()
        {
            if (Scene.Crystal != null && Scene.Crystal.Actor.IsActive)
                Scene.Crystal.Actor.Cast(ActionId.忘却的此岸);
        }

        // ── 天光輪迴 ──

        private void BaitAkhRhai()
        {
            _puddles.Clear();
            var index = 0;
            for (var slot = 0; slot < Scene.Party.Count; slot++)
            {
                if (!IsAlive(slot))
                    continue;
                var position = Scene.Party[slot].Pos;
                _puddles.Add(position);
                CastFrom(Scene.PlaceHelper(index++, position), (ActionId)AkhRhai, AkhRhaiCast, ground: position);
            }
            // 圓圈出現後全隊一起離開。
            MoveAll(_ => Spot(AkhRhaiEscape, 1.5f), AkhRhaiFirstHitAt - 0.3, DarklitAt);
        }

        private void HitAkhRhai()
        {
            var snapshot = PartySnapshot.Capture(AliveParty);
            for (var i = 0; i < _puddles.Count; i++)
                Scene.GroundEffect(i, (ActionId)AkhRhaiHit, _puddles[i], snapshot.InArea(AkhRhaiArea, _puddles[i]).Select(member => member.Actor), 0.3f);

            if (_puddleWarned || IsDemo || !IsAlive(Self))
                return;
            if (_puddles.Any(puddle => snapshot.InArea(AkhRhaiArea, puddle).Any(member => member.Slot == Self)))
            {
                _puddleWarned = true;
                Warn("天光輪迴", "站在圓圈裡（圓圈出現後要離開，傷害會連續 10 次）。");
            }
        }

        // ── 死亡輪迴與無盡頓悟 ──

        private void ResolveAkhMorn(int number)
        {
            var mechanics = new List<AreaMechanic>();
            for (var tank = 0; tank < 2; tank++)
            {
                if (!IsAlive(tank))
                    continue;
                var group = Enumerable.Range(0, 8).Where(slot => slot % 2 == tank && IsAlive(slot)).ToArray();
                mechanics.Add(Stack($"死亡輪迴第 {number} 次（{(tank == 0 ? "MT 組" : "ST 組")}）", tank, Math.Min(4, group.Length), group,
                    tank == 0 ? ActionId.死亡轮回_光结算 : ActionId.死亡轮回_暗结算));
            }
            if (mechanics.Count != 0)
                Scene.Run(mechanics);
        }

        private void ResolveMornAfah()
        {
            var alive = Enumerable.Range(0, 8).Where(IsAlive).ToArray();
            var target = alive.Contains(0) ? 0 : alive.FirstOrDefault();
            if (alive.Length != 0)
                Scene.Run(Stack("無盡頓悟", target, alive.Length, alive, ActionId.无尽顿悟_光结算));
        }

        protected override void OnStop()
        {
            try
            {
                try
                {
                    _darklit?.EmbedStop();
                }
                catch (Exception)
                {
                    // 某一段的收尾失敗不影響其他段。
                }
                try
                {
                    _crystallize?.EmbedStop();
                }
                catch (Exception)
                {
                }
            }
            finally
            {
                base.OnStop();
            }
        }

        private void Warn(string name, string reason)
            => Report(MechanicError.Rule(name, new[] { Self }, reason).WithAttribution(new[] { Self }));
    }
}
