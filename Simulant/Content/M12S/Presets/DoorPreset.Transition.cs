using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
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
    // 繁中服分支：門神倒下，到本體開打的過場。時間與來源見 DoorTransition。
    // 這段期間 Finished 已經是 true（機制都停了），所以直接呼叫場景，不經過會檢查 Finished 的工具。
    internal abstract partial class DoorPreset
    {
        /// <summary>倒下後要不要接著播到本體。由最上層的預設決定。</summary>
        protected virtual bool PlaysTransition => false;

        protected static CheckBoxOption TransitionOption(string property, bool value)
            => new CheckBoxOption(property, "擊倒後播放轉場到本體的過場", value,
                "勾選時，門神倒下後接著播約 1 分 23 秒的過場：心臟懸空、全隊跪倒、被拖到場中、鏡頭帶著看本體誕生、場地換成圓形。不勾就在爆開後結束。");

        /// <summary>門神倒下。血量留 1：實戰是放完最後一招才消失，不播倒地的動作。</summary>
        protected void DefeatBoss()
        {
            var top = Top;
            if (Finished)
                return;
            _host.LogSim(top.PlaysTransition ? "門神被擊倒，接著是轉場到本體的過場。" : "門神被擊倒。");
            if (top._arena != DoorArena.Full)
                ChangeArena(DoorArena.Full);
            Boss.StopCasting();
            Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
            Boss.StopMoving();
            Boss.SetTargetable(false);
            Boss.SetEnemyListVisibility(false);
            Boss.SetHp(1);
            Conclude(top.PlaysTransition ? DoorTransition.Start : DoorTransition.ShortSeconds);
            ClearLeftovers();
            foreach (var wall in top._walls)
                Scene.PlayMapEffect((uint)wall, 0x4, 0x4);
            top.SetBgm(SilentBgm);
            // 〔BossMod〕全體攻擊，沒有讀條；動作本身就是爆開。
            Boss.Execute(Plain(46393), hits: AliveParty);
            After(DoorTransition.BossGone, () => Boss.Conceal(), "門神消失");
            foreach (var (at, row) in DoorTransition.Dialogue)
                if (top.PlaysTransition || at < DoorTransition.ShortSeconds)
                    After(at, () => Speak(row), "過場臺詞");
            if (top.PlaysTransition)
                PlayTransition();
        }

        /// <summary>過場已經把地板換成本體的圓形。</summary>
        private bool _lordFloor;

        // BGM 1 是遊戲的空白音樂〔遊戲資料〕。
        private const ushort SilentBgm = 1;

        private void After(double seconds, Action action, string name) => Scheduler.ScheduleAfter(seconds, action, name);

        private void PlayTransition()
        {
            SimActor heart = null, flesh = null, shape = null, dragon = null, lord = null, rimCaster = null;
            var rim = Define(46395, ActionArea.Donut(DoorTransition.RimInner, DoorTransition.RimOuter));
            Scene.SpawnHeart(DoorTransition.HeartSpot, actor => heart = actor);
            After(2, () => Scene.SpawnHeart(DoorTransition.MoltSpot, actor => flesh = actor), "準備肉塊");
            After(9, () => Scene.SpawnShape(DoorTransition.MoltSpot, actor => shape = actor), "準備人形");
            After(10.5, () => Scene.SpawnDragon(DoorTransition.MoltSpot, actor => dragon = actor), "準備飛龍");
            After(12, () => Scene.SpawnLord(DoorTransition.BirthSpot, actor => lord = actor), "準備本體");

            After(DoorTransition.HeartAppears - DoorTransition.PreloadLead, () =>
            {
                heart?.Preload();
                heart?.SetModelAttributes((byte)(0xF0 | DoorTransition.HeartParts));
                heart?.SetModelState(DoorTransition.HeartPose);
            }, "載入心臟");
            After(DoorTransition.HeartAppears, () => heart?.EnableDraw(), "心臟出現");
            foreach (var beat in DoorTransition.Heartbeats)
                After(beat, () => heart?.PlayTimeline(DoorTransition.HeartbeatTimeline), "心跳");

            After(DoorTransition.Darken, () => Top.SetWeather(DoorTransition.DarkWeather, 1), "場上變暗");
            After(DoorTransition.RimCast, () =>
            {
                rimCaster = Helper(DoorData.Center);
                rimCaster.BeginCast(rim, heading: 0);
            }, "場邊預兆");
            // 這時所有人都已經倒在場中，打不到人。
            After(DoorTransition.RimCast + DoorTransition.RimCastSeconds, () => rimCaster.Execute(rim, heading: 0, hits: new SimActor[0]), "場邊爆開");
            After(DoorTransition.Pull, () => Helper(DoorTransition.PullSpot).Execute(Plain(48028), hits: AliveParty), "吸引");
            After(DoorTransition.Knockdown, () =>
            {
                foreach (var actor in AliveParty)
                    actor.SetStatus(KnockedDown, (float)DoorTransition.KnockdownSeconds, KnockedDownParam, Scene.Helpers[0]);
            }, "倒地不起");
            After(DoorTransition.PullMoves, PullTogether, "拖到場中");

            After(DoorTransition.Birth - DoorTransition.PreloadLead, () =>
            {
                flesh?.Preload();
                flesh?.SetModelAttributes((byte)(0xF0 | DoorTransition.FleshParts));
                shape?.Preload();
                shape?.SetModelAttributes((byte)(0xF0 | DoorTransition.ShapeParts));
                dragon?.Preload();
                dragon?.SetModelAttributes((byte)(0xF0 | DoorTransition.DragonParts));
                lord?.Preload();
            }, "載入變身的模型");
            After(DoorTransition.Birth, () =>
            {
                heart?.Conceal();
                // 鏡頭軌在本體的動作檔裡（38 秒，最後 1 秒淡回玩家的鏡頭），開始播之前要先允許。
                Top.AllowTimelineCamera();
                Enter(flesh, DoorTransition.FleshTimeline);
                Enter(shape, DoorTransition.ShapeTimeline);
                Enter(dragon, DoorTransition.DragonTimeline);
                Enter(lord, DoorTransition.LordTimeline);
                _host.LogVerbose("過場：鏡頭演出開始。");
            }, "本體誕生");
            After(DoorTransition.Birth + DoorTransition.FleshSeconds, () => flesh?.Conceal(), "肉塊收掉");
            After(DoorTransition.Birth + DoorTransition.ShapeSeconds, () => shape?.Conceal(), "人形收掉");
            After(DoorTransition.Birth + DoorTransition.DragonSeconds, () => dragon?.Conceal(), "飛龍收掉");

            After(DoorTransition.Floor, () =>
            {
                MarkArenaChanged();
                Top._lordFloor = true;
                Scene.PlayMapEffect(0x00, 0x2000, 0x4000);
                Scene.PlayMapEffect(0x21, 0x2, 0x1);
            }, "地板換成圓形");
            After(DoorTransition.Backdrop, () =>
            {
                Scene.PlayMapEffect(0x01, 0x2, 0x1);
                Scene.PlayMapEffect(0x20, 0x2, 0x1);
                Top.SetWeather(LordPreset.LordWeather, 1);
                Top.FreezeTime(LordPreset.StageTime);
                Top.SetBgm(LordPreset.LordBgm);
            }, "背景與音樂換成本體");

            After(DoorTransition.WhiteOut, () => Top.WhiteOut(DoorTransition.WhiteOutSeconds), "畫面轉白");
            After(DoorTransition.WhiteIn, () => Top.WhiteIn(DoorTransition.WhiteInSeconds), "從全白退回場上");
            After(DoorTransition.Start - DoorTransition.CountdownSeconds,
                () => _host.ShowOpeningCountdown(new OpeningCountdown(Scheduler, DoorTransition.CountdownSeconds, Scheduler.ElapsedSeconds + DoorTransition.CountdownSeconds)), "本體開打倒數");
            After(DoorTransition.Targetable, () => lord?.SetTargetable(true), "本體可以選中");
        }

        // 〔遊戲資料〕名稱與說明是「倒地不起：無法移動與發動技能」；參數和絕 光暗未來殲滅戰的過場相同。
        private const ushort KnockedDown = 2408, KnockedDownParam = 3783;

        /// <summary>放進場並播演出；模型已經先載入。</summary>
        private static void Enter(SimActor actor, uint timeline)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.EnableDraw();
            actor.PlayTimeline(timeline);
        }

        private void PullTogether()
        {
            foreach (var actor in AliveParty)
            {
                var distance = Vector2.Distance(actor.Pos, DoorTransition.PullSpot);
                if (distance > 0.1f)
                    SimKnockback.Resolve(Scheduler, new[] { actor },
                        KnockbackEffect.Directional((float)HeadingOf(actor.Pos, DoorTransition.PullSpot), distance, distance / DoorTransition.PullSpeed),
                        ignoreImmunity: true, name: "過場：吸到場中");
            }
        }

        private void Speak(uint row)
        {
            _host.LogSim($"臺詞 {row}（解說員）");
            ShowDialogue(row, Commentator);
        }
    }

    /// <summary>繁中服分支：只看門神到本體的過場。</summary>
    [PhaseSelectionOrder(11)]
    internal sealed class DoorTransitionOnly : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Slaughter;
        protected override bool PlaysTransition => true;
        public override string Name => "門神 11 轉場到本體（只看過場）";
        public override string Description => "從門神被擊倒的那一刻開始，播到本體開打前，約 1 分 23 秒，沒有要做的機制。\n\n" +
            "門神爆開 → 心臟懸在空中跳動 → 全隊跪倒、被拖到場中 → 鏡頭帶著看心臟長成肉塊、變成人形、本體誕生 → 場地換成圓形與燃燒的城市 → 倒數 5 秒。\n\n" +
            "動作、鏡頭、音效、臺詞都是遊戲本身的資料，時間用實戰影片的聲音與畫面對出來。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { RoleOption<Role8>(nameof(PlayerSlot)) };
        protected override void Build(SimTimeline timeline) { }

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            timeline.At(1, DefeatBoss, "門神被擊倒");
            return timeline;
        }
    }
}
