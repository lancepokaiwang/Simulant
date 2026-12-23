using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的前半：開場到大十字之前（繁中服分支新增）。尚未在遊戲內實測。
    // 把 1 到 6 的預設依記錄檔的實戰時間串起來，時間表在 Data/NecronSchedule.cs。
    [PhaseSelectionOrder(7)]
    internal sealed class FrontHalf : NecronSequence
    {
        public override string Name => "7 前半完整（開場到大十字前）";
        public override string Author => "Claude（依 ACT 記錄檔串接）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "依實戰的 ACT 記錄檔的時間連續演出：\n" +
            "青藍衝擊 → 死之恐懼 → 暗黑死腕 → 死亡警告＋黑暗一擊 → 青藍之魂＋二重／四重波 → 青藍之魂（儲存，與上一次相反）→ " +
            "死之恐懼 → 引導之翼 → 青藍衝擊 → 二重／四重波（放出儲存的技能）。到大十字開始讀條前結束，約 131 秒。\n\n" +
            "青藍之魂的分攤設定套用到前半兩次，選擇隨機時每次各自抽取。儲存技能仍遵守兩次相反的規則。\n\n" +
            "勾選「依輸出扣血」時會計算首領血量：其他七個位置照記錄檔那一場的輸出自動扣血，你要自己打出你那個位置的傷害，" +
            "結束時在聊天視窗顯示你的傷害與記錄檔同位置的比較；這個流程在首領被打倒之前就結束，血量最少留 1。" + "\n\n" +
            "換坦時，第二段之後隊友 MT 會把仇恨挑釁回來（記錄檔中兩次青藍衝擊都是 MT 吃第一段）；你是 MT 時要自己挑釁回來，" +
            "否則第二次青藍衝擊會變成 ST 吃第一段、你要挑釁吃第二段。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<BlueShockwaveTanks>(nameof(Tanks), "青藍衝擊的坦克處理方式", BlueShockwaveTanks.Swap, new Map<BlueShockwaveTanks>
            {
                [BlueShockwaveTanks.Swap] = "換坦",
                [BlueShockwaveTanks.Invulnerable] = "吃第一段的坦克無敵單吃"
            }),
            new ComboBoxOption<SoulReapingWave>(nameof(SecondWave), "第二次的分攤（放出儲存技能的那次）", SoulReapingWave.Any, new Map<SoulReapingWave>
            {
                [SoulReapingWave.Any] = "隨機",
                [SoulReapingWave.Two] = "二重波（記錄檔的四場都是這個）",
                [SoulReapingWave.Four] = "四重波"
            }),
            DamageOption(nameof(Damage)),
            CountdownOption(nameof(Countdown))
        };

        [SimOption(IsOptional = true)] public int Countdown { get; set; }
        protected override int CountdownSeconds => Countdown;

        [SimOption(IsOptional = true)] public bool Damage { get; set; }
        protected override bool DamageEnabled => Damage;

        [SimOption] public BlueShockwaveTanks Tanks { get; set; }
        [SimOption] public SoulReapingWave SecondWave { get; set; }

        protected override double[] AutoAttacks => NecronSchedule.FrontAutoAttacks;
        protected override double EndsAt => NecronSchedule.GrandCross - 2;

        protected override void BuildSequence() => AddFrontHalf(this, Tanks, SecondWave);

        /// <summary>加入前半的各段。整場流程也用這個方法，確保兩邊的內容一致。</summary>
        internal static void AddFrontHalf(NecronSequence owner, BlueShockwaveTanks tanks, SoulReapingWave secondWave)
        {
            owner.Add(NecronSchedule.BlueShockwave1, new BlueShockwave { Tanks = tanks, ProvokeBack = true });
            owner.Add(NecronSchedule.FearOfDeath1, new FearOfDeath());
            owner.Add(NecronSchedule.ColdGrip1, new ColdGrip());
            owner.Add(NecronSchedule.MementoMori1, new MementoMori());
            var reaping = new SoulReaping();
            reaping.Wave = owner.Choice(reaping, nameof(SoulReaping.Wave), SoulReapingWave.Any);
            var first = owner.Add(NecronSchedule.SoulReaping1, reaping);
            // 第二次儲存的技能一定與第一次相反（攻略），要到後面的二重波／四重波才放出來。
            owner.Add(NecronSchedule.SoulReaping2, new SoulReaping
            {
                Stored = first.Wings ? SoulReapingStored.Tail : SoulReapingStored.Wings,
                Wave = owner.Choice(reaping, nameof(SoulReaping.Wave), secondWave),
                WaveCastAt = NecronSchedule.Blight2 - NecronSchedule.SoulReaping2
            });
            owner.Add(NecronSchedule.FearOfDeath2, new FearOfDeath());
            owner.Add(NecronSchedule.EndsEmbrace1, new EndsEmbrace());
            // 引導之翼的直線在青藍衝擊讀條開始後 2 秒才結算，走位延後到那之後。
            owner.Add(NecronSchedule.BlueShockwave2, new BlueShockwave { Tanks = tanks, ProvokeBack = true, MoveDelay = 2.2 });
        }
    }
}
