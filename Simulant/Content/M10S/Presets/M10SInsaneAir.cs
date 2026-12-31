using Simulant.Content.HeavyweightShared;
using Simulant.Content.M10S.Data;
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

namespace Simulant.Content.M10S.Presets
{
    /// <summary>繁中服分支：火紅回場，兩隻合體施放極限炫技。</summary>
    [PhaseSelectionOrder(3)]
    internal sealed class M10SSpectacular : M10SPreset
    {
        internal override M10SSection Section => M10SSection.Spectacular;
        public override string Name => "3 極限炫技";
        public override string Description => "火紅回到場上，兩隻合體。\n\n" +
            "中央橫貫東西的一擊，傷害離中線越遠越小，貼著南側場邊站；接著六次小傷害和一次大傷害。\n" +
            "開始前 ST 接深藍、MT 接火紅。離中線 10 公尺內陣亡是推論。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption() };

        // 傷害衰減的曲線查不到；〔FF Logs〕四場的人都離中線 15 公尺以上，太近陣亡的距離是〔推論〕。
        private const float LethalDistance = 10;
        // 深藍用 hide/mon_sp005（場景特效都在這一個），火紅用 hide/mon_sp006〔遊戲資料〕；給反了會站在原地不飛〔2026-12-30 遊戲內確認〕。
        private const uint RedUnite = 4578, BlueUnite = 4577;
        private const double UniteSeconds = 14.4;

        protected override void Build(SimTimeline timeline)
        {
            double cast = T(M10SSchedule.SpectacularCast), hit = T(M10SSchedule.SpectacularHit);
            AddLateAutos(timeline);
            timeline.At(T(149.2), () =>
            {
                HandBlueToOffTank();
                // 坦克留在首領旁邊，兩隻才不會被帶走〔FF Logs：起讀前都停在 (95, 100) 與 (105, 100)〕。
                MoveAll(slot => slot < 2 ? Spot(new Vector2(slot == 0 ? 105 : 95, 104.5f), 0.5f) : Spot(new Vector2(97 + slot % 4 * 2, 108), 2), (T(151), T(153)), cast);
            }, "ST 接深藍");
            timeline.At(T(150.58), () => Jump(Blue, 46457, new Vector2(95, 100), follow: EnmityFollowMode.MoveAndFace), "深藍跳到西側");
            timeline.At(T(151.9), () => Appear(Red, new Vector2(105, 100), 0, targetable: false), "火紅回場");
            timeline.At(T(152.68), () =>
            {
                Appear(Red, new Vector2(105, 100), 0);
                SplitTargets();
            }, "火紅可以選中");
            timeline.At(T(M10SSchedule.Spectacular), () =>
            {
                BossCast(46553);
                BossCast(46554, boss: Blue);
                MoveAll(slot => Spot(new Vector2(97 + slot % 4 * 2, 118), 0.6f), (T(160), T(164)), T(M10SSchedule.SpectacularPulses[5]) + 0.6);
            }, "極限炫技讀條");
            timeline.At(T(162.3), () =>
            {
                // 兩隻踩著水火繞場，在場中合成一顆球再爆開：牠們自己的離場動作，長 14.3 秒，鏡頭也由動作控制〔遊戲資料〕〔實戰影片〕。
                Leave(Red, UniteSeconds);
                Leave(Blue, UniteSeconds);
                Red.PlayTimeline(RedUnite);
                Blue.PlayTimeline(BlueUnite);
                Scene.SetCombatTarget(null);
            }, "兩隻合體離場");
            var action = Define(46500, ActionArea.Rectangle(50, 40));
            action.OmenDelay = 3.5f; // 〔實戰影片〕
            SimActor caster = null;
            timeline.At(cast, () =>
            {
                caster = Helper(new Vector2(75, 100), Math.PI / 2);
                caster.BeginCastUntargeted(action, null, (float)(Math.PI / 2));
            }, "極限炫技衝擊讀條");
            timeline.At(hit, () =>
            {
                if (Finished || caster == null)
                    return;
                caster.ExecuteUntargeted(action, (float)(Math.PI / 2), hits: AliveParty);
                var near = AliveSlots.Where(slot => Math.Abs(Scene.Party[slot].JudgementPosition.Y - 100) < LethalDistance).ToArray();
                if (near.Length > 0)
                    Punish(MechanicError.Fixed("極限炫技", Array.Empty<int>(), near, "離中線太近").WithAttribution(near), near, HitPenalty.Death);
            }, "極限炫技判定");
            var pulses = M10SSchedule.SpectacularPulses;
            for (var i = 0; i < pulses.Length; i++)
            {
                var id = i == pulses.Length - 1 ? 47050u : 46556u;
                timeline.At(T(pulses[i]), () => Raidwide(id), "極限炫技連續傷害");
            }
        }
    }

    /// <summary>繁中服分支：兄弟同心與第一次狂浪騰空。</summary>
    [PhaseSelectionOrder(4)]
    internal sealed class M10SInsaneAir : M10SPreset
    {
        internal override M10SSection Section => M10SSection.InsaneAir;
        public override string Name => "4 狂浪騰空（一）";
        public override string Description => "MT 組（MT、H1、D1、D3）跟火紅，ST 組（ST、H2、D2、D4）跟深藍，連續處理四次滑板標記。\n\n" +
            "滑板斜下：離標記最近的四人各引一道 45 度扇形，面向場內由左到右是坦克、補師、遠程、近戰。\n" +
            "滑板水平：最近的一人引扇形，四人疊在一起分攤。\n" +
            "滑板朝上：最近的一人吃死刑，坦克靠近，其他人離開。\n" +
            "深藍走北、東北、東，火紅走南、西南、西，第四次火紅折回中央、深藍到東南。火紅的攻擊會留下火，雙鬥志昂揚清掉。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(Contents), "四次的內容", InsaneAirData.FirstNames)
        };

        [SimOption] public int Contents { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            if (Contents > 0)
                Rolled.InsaneAir1 = InsaneAirData.First[Contents - 1];
        }

        private static readonly int[] RedGroup = { 0, 2, 6, 4 }, BlueGroup = { 1, 3, 7, 5 };

        protected internal override void EnterSection(M10SSection section)
        {
            base.EnterSection(section);
            Leave(Red);
            Leave(Blue);
            Scene.SetCombatTarget(null);
        }

        protected override void Build(SimTimeline timeline)
        {
            AddLateAutos(timeline);
            timeline.At(T(178.03), () =>
            {
                Appear(Red, new Vector2(105, 100), 0); // 面向南〔FF Logs：四場〕
                Appear(Blue, new Vector2(95, 100), 0);
                SplitTargets();
                GatherBosses(T(178.03), T(188.5));
                // 極限炫技的停頓一直接到兄弟同心〔FF Logs〕；從這一段開始（單獨練習、重播跳轉）時沒有前一招，要自己停住。
                foreach (var boss in new[] { Red, Blue })
                    HoldBoss(boss, M10SSchedule.BrotherlyLove[0] - 178.03 + 0.1);
            }, "兩隻落地");
            timeline.At(T(M10SSchedule.BrotherlyLove[0]), BrotherlyLove, "兄弟同心");
            timeline.At(T(186.76), () =>
            {
                JumpToTrack(Rolled.InsaneAir1, Rolled.OtherTrack[0]);
            }, "兩隻跳到斜角");
            var pattern = Rolled.InsaneAir1;
            for (var round = 0; round < 4; round++)
                AddBoardRound(timeline, pattern, round, T(M10SSchedule.InsaneAir[round]), T(M10SSchedule.InsaneAirHit[round]),
                    round == 0 ? 47255u : 47257u, round == 0 ? 47256u : 47258u, () => RedGroup, () => BlueGroup,
                    round == 3 ? T(M10SSchedule.InsaneAirHit[3]) + 2 : T(M10SSchedule.InsaneAirHit[round + 1]), Rolled.OtherTrack[0]);
            var end = T(M10SSchedule.InsaneAirHit[3]);
            timeline.At(end + 2, () => GatherBosses(end + 2, T(M10SSchedule.DiversDareHit[2]) + 1), "合拉兩隻");
            AddDiversDare(timeline, 2, red: true, blue: true);
        }
    }
}
