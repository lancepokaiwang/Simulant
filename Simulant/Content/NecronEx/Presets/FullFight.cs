using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Presets
{
    internal enum PersonalArenaGap
    {
        Short, Real, Personal
    }

    // 極 永恆黑暗殲滅戰的整場流程：開場到第二次大十字之前（繁中服分支新增）。尚未在遊戲內實測。
    // 把前半、大十字、小怪階段、後半依記錄檔的實戰時間串起來；個人場地可選擇職能練習、略過或等待。
    [PhaseSelectionOrder(18)]
    internal sealed class FullFight : NecronSequence
    {
        public override string Name => "18 整場（開場到狂暴）";
        public override string Author => "Claude（依 ACT 記錄檔串接）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "依實戰的 ACT 記錄檔（打完的那一場）的時間連續演出：\n" +
            "前半（預設 7）→ 大十字（16）→ 中子環＋小怪階段（17）→ 永世黑暗 → 個人場地 → 後半（15，含第二次大十字、最後的中子環與狂暴）。\n" +
            "最後的中子環與狂暴起讀時間依另一場實戰紀錄校正，狂暴結算沿用 cactbot 時間軸" +
            "（開怪後約 666 秒結算，全滅）。不勾「依輸出扣血」時首領打不倒，一定會演到狂暴。\n\n" +
            "永世黑暗後可進入個人場地，限時 50 秒擊殺小怪並經跳台返回。無法確認房間地板時改在原場地走 A → D → 3，詳見 19 個人場地。" +
            "練習模式保留完整倒數，後半比參考場晚 13 秒。也可以略過或照參考場等待。\n\n" +
            "機制設定與單獨練習、前半及後半同步。青藍之魂的分攤設定適用前半兩次，後半請調整青藍環波組合。選擇隨機時每次各自抽取。\n\n" +
            "勾選「依輸出扣血」時會計算首領血量：其他七個位置照記錄檔那一場的輸出自動扣血，你要自己打出你那個位置的傷害，" +
            "結束時在聊天視窗顯示你的傷害與記錄檔同位置的比較。血量歸零就是打倒首領，本輪結束（記錄檔那一場是 610 秒）。" +
            "小怪階段的規則與預設 17 相同（計量槽全滿前要打完）；小怪全部打倒後首領才讀永世黑暗，之後的內容跟著提前或延後；小怪階段與個人場地期間打首領不計算；略過個人場地時，那段時間你該打的份自動補上。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<BlueShockwaveTanks>(nameof(Tanks), "青藍衝擊的坦克處理方式", BlueShockwaveTanks.Swap, new Map<BlueShockwaveTanks>
            {
                [BlueShockwaveTanks.Swap] = "換坦",
                [BlueShockwaveTanks.Invulnerable] = "吃第一段的坦克無敵單吃"
            }),
            new ComboBoxOption<PersonalArenaGap>(nameof(Gap), "永世黑暗後的個人場地", PersonalArenaGap.Short, new Map<PersonalArenaGap>
            {
                [PersonalArenaGap.Personal] = "個人職能練習（限時 50 秒）",
                [PersonalArenaGap.Short] = "略過，首領消失約 8 秒後接後半",
                [PersonalArenaGap.Real] = "照實際的時間等待（約一分鐘，冷卻時間才對得上）"
            }),
            new CheckBoxOption(nameof(Hint), "青藍連魂時在聊天視窗提示釋放順序", false,
                "練習用。勾選時，靈魂輪轉讀完後會在聊天視窗顯示接下來四個技能的順序；實戰要自己看輪盤。"),
            DamageOption(nameof(Damage)),
            CountdownOption(nameof(Countdown))
        };

        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override int CountdownSeconds => Countdown;

        [SimOption] public BlueShockwaveTanks Tanks { get; set; }
        [SimOption] public PersonalArenaGap Gap { get; set; }
        [SimOption(IsOptional = true)] public bool Hint { get; set; }
        [SimOption(IsOptional = true)] public bool Damage { get; set; }
        protected override bool DamageEnabled => Damage;

        protected override double[] AutoAttacks => NecronSchedule.AutoAttacks;
        protected override double EndsAt => NecronSchedule.EndingEndsAt;
        protected override double SkipFrom => Gap == PersonalArenaGap.Personal
            ? NecronSchedule.BossVisibleAgain : NecronSchedule.PersonalArenaFrom;
        // 依輸出扣血時，永世黑暗與之後的內容等小怪全部打倒才開始。
        protected override double HoldAt => NecronSchedule.EternalDarkness;
        protected override double SkipSeconds => Gap == PersonalArenaGap.Personal
            ? -NecronSchedule.PersonalArenaExtension : Gap == PersonalArenaGap.Real
            ? 0
            : NecronSchedule.PersonalArenaTo - NecronSchedule.PersonalArenaFrom - NecronSchedule.PersonalArenaPause;

        protected override void BuildSequence()
        {
            FrontHalf.AddFrontHalf(this, Tanks, SoulReapingWave.Any);
            // 大十字破壞的場地由中子環恢復。
            Add(NecronSchedule.GrandCross, new GrandCross { KeepArenaBroken = true });
            Add(NecronSchedule.Neutron1, new NeutronPhase());
            if (Gap == PersonalArenaGap.Personal)
                Add(NecronSchedule.PersonalArenaStart, new PersonalArena());
            BackHalf.AddBackHalf(this, Tanks, Hint);
            AddEnding();
        }

        protected override void AddExtras(SimTimeline timeline)
            => timeline
                .At(NecronSchedule.EternalDarkness, () => CastBoss(ActionId.永世黑暗, 9.7f), "永世黑暗讀條")
                // 讀完時首領自己放出技能的演出（和狂暴是同一個動作），傷害在 6 秒多之後才由另一個實體打出，那時首領已經不能選中。
                .At(NecronSchedule.EternalDarknessEffect, () => Boss.ExecuteActionEffect(ActionId.永世黑暗, Boss, null, null, 1, 0.6f), "永世黑暗讀條結算")
                .At(NecronSchedule.EternalDarknessUntargetable, () => Boss.SetTargetable(false), "首領變成不能選中")
                // 首領在永世黑暗的演出結束後會消失，個人場地結束時重新出現。記錄檔只記到「模型狀態恢復」，
                // 是哪個封包讓它恢復的沒有記錄；這裡先清掉隱身標志（推論），再照記錄檔播放重新出現的動作。
                // 永世黑暗的演出最後首領會消失；這裡在記錄檔中模型變成隱藏的時間再明確設一次隱身（封包種類是推論），確保之後看不到。
                .At(NecronSchedule.BossHidden, () => Boss.ActorControl(ActorControlCategory.ToggleInvisible, 1), "首領消失")
                .At(Map(NecronSchedule.BossVisibleAgain), () => Boss.ActorControl(ActorControlCategory.ToggleInvisible, 0), "首領恢復顯示")
                .At(Map(NecronSchedule.BossReappears),
                    () => Boss.ActorControl(ActorControlCategory.PlayActionTimeline, NecronSchedule.BossReappearTimeline), "首領重新出現的動作")
                .At(Map(NecronSchedule.BossTargetableAgain), () => Boss.SetTargetable(true), "首領恢復成可以選中")
                .At(NecronSchedule.EternalDarknessDamage, () =>
                {
                    Raidwide(ActionId.永世黑暗_全體);
                    GameChat.SendEcho(Gap == PersonalArenaGap.Personal
                        ? "【個人場地】即將開始職能練習，請到場中準備。"
                        : Gap == PersonalArenaGap.Real
                        ? "【模擬器】本場選擇等待。約一分鐘後接黑暗巨腕。"
                        : "【模擬器】本場已略過個人場地。馬上接黑暗巨腕。", playSound: true);
                }, "永世黑暗全體傷害");
    }
}
