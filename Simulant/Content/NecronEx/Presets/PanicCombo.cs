using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰後半的第四組：群體恐慌＋死亡警告＋青藍衝擊（繁中服分支新增）。尚未在遊戲內實測。
    // 把三個預設依記錄檔的實戰時間串起來，時間表在 Data/NecronSchedule.cs，踩塔安排在 Data/MassPanicData.cs。
    [PhaseSelectionOrder(14)]
    internal sealed class PanicCombo : NecronSequence
    {
        public override string Name => "14 群體恐慌＋死亡警告＋青藍衝擊";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "繁中服分支新增，尚未實測。時間與踩法取自實戰的 ACT 記錄檔（同攻略的解法三）。\n\n" +
            "踩十座塔的同時（踩法見上一個預設的說明）：\n" +
            "・第一輪踩完後首領放辣尾，場地中間不能站；接著中間出現紫色的持續傷害區域與五隻觸手，放五條橫向直線：" +
            "有四條直線的那一側只有一排安全，另一側只有一排危險。第二輪踩完後要先躲直線。\n" +
            "・第三輪前後首領讀青藍衝擊：MT 到西北角吃第一段，ST 到東北角挑釁吃第二段。" +
            "第一段會掃到西北的塔，所以第三輪踩的是西南與東北，第四輪才踩東南與西北；橫越場地中間要等紫色區域消失。\n\n" +
            "這是整場最難的一段；模擬隊友的走位是照記錄檔訂的，但時間抓得很緊，可能需要調整。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<BlueShockwaveTanks>(nameof(Tanks), "青藍衝擊的坦克處理方式", BlueShockwaveTanks.Swap, new Map<BlueShockwaveTanks>
            {
                [BlueShockwaveTanks.Swap] = "換坦",
                [BlueShockwaveTanks.Invulnerable] = "吃第一段的坦克無敵單吃"
            })
        };

        [SimOption] public BlueShockwaveTanks Tanks { get; set; }

        protected override double StartsAt => NecronSchedule.MassPanic1;
        protected override double[] AutoAttacks => NecronSchedule.AutoAttacks;
        protected override double EndsAt => NecronSchedule.MassPanic1 + MassPanicData.BurstAt + 1.5;

        protected override void BuildSequence() => AddPanicCombo(this, Tanks);

        /// <summary>加入這一組的各段。整場流程也用這個方法。</summary>
        internal static void AddPanicCombo(NecronSequence owner, BlueShockwaveTanks tanks)
        {
            // 這次的死亡警告後面接的是青藍衝擊，沒有八人分散；走位全部由踩塔那一段負責。
            var memento = owner.Add(NecronSchedule.MementoMori2, new MementoMori { NoSpread = true, SkipMoves = true });
            owner.Add(NecronSchedule.MassPanic1, new MassPanic { EastFourLines = memento.EastFourLines, OddRow = memento.OddRow });
            // 青藍衝擊只指揮坦克，而且等五條直線結算後才去角落。
            owner.Add(NecronSchedule.BlueShockwave3, new BlueShockwave
            {
                Tanks = tanks,
                ProvokeBack = true,
                TanksOnly = true,
                MoveDelay = MementoMoriData.LinesAt - (NecronSchedule.BlueShockwave3 - NecronSchedule.MementoMori2) + 0.25
            });
        }
    }
}
