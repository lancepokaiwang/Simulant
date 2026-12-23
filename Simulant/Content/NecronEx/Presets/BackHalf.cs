using Simulant.Content.NecronEx.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的後半：個人場地結束後到第二次大十字之前（繁中服分支新增）。尚未在遊戲內實測。
    // 把 8 到 14 的預設依記錄檔的實戰時間串起來，時間表在 Data/NecronSchedule.cs。
    [PhaseSelectionOrder(15)]
    internal sealed class BackHalf : NecronSequence
    {
        public override string Name => "15 後半完整（個人場地後到狂暴）";
        public override string Author => "Claude（依 ACT 記錄檔串接）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "依實戰的 ACT 記錄檔（打完的那一場）的時間連續演出，約 4 分 40 秒：\n" +
            "黑暗巨腕＋引導之翼＋暗黑死腕 → 青藍連魂＋靈魂輪轉＋青藍浪潮 → 青藍環波（五個）＋黑暗巨腕＋青藍之魂＋二重／四重波 → " +
            "群體恐慌＋死亡警告＋青藍衝擊 → 暗黑死腕 → 青藍連魂＋靈魂輪轉＋青藍浪潮 → 死之恐懼 → 青藍環波（四個）＋黑暗巨腕兩次 → " +
            "死亡警告＋黑暗一擊 → 暗黑死腕 → 第二次大十字（同預設 16）→ 中子環（全體傷害＋恢復場地）→ 狂暴（永世黑暗）。\n" +
            "最後的中子環與狂暴起讀時間依另一場實戰紀錄校正，狂暴結算沿用 cactbot 時間軸" +
            "（開怪後約 666 秒結算，全滅）。不勾「依輸出扣血」時首領打不倒，一定會演到狂暴。\n\n" +
            "機制設定與各組合練習同步。選擇隨機時每次各自抽取，第二次青藍環波仍固定為四環。" +
            "勾選「依輸出扣血」時會計算首領血量（從記錄檔中這個時間點的血量開始）：其他七個位置照記錄檔那一場的輸出自動扣血，你要自己打出你那個位置的傷害，" +
            "結束時在聊天視窗顯示你的傷害與記錄檔同位置的比較。血量歸零就是打倒首領，本輪結束（記錄檔那一場是 610 秒）。" +
            "「暗黑死腕」之後的部分只有一場記錄；第二次青藍環波期間隊友躲巨手的走法是照同樣的原則訂的。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<BlueShockwaveTanks>(nameof(Tanks), "青藍衝擊的坦克處理方式", BlueShockwaveTanks.Swap, new Map<BlueShockwaveTanks>
            {
                [BlueShockwaveTanks.Swap] = "換坦",
                [BlueShockwaveTanks.Invulnerable] = "吃第一段的坦克無敵單吃"
            }),
            new CheckBoxOption(nameof(Hint), "青藍連魂時在聊天視窗提示釋放順序", false,
                "練習用。勾選時，靈魂輪轉讀完後會在聊天視窗顯示接下來四個技能的順序；實戰要自己看輪盤。"),
            DamageOption(nameof(Damage))
        };

        [SimOption] public BlueShockwaveTanks Tanks { get; set; }
        [SimOption(IsOptional = true)] public bool Hint { get; set; }
        [SimOption(IsOptional = true)] public bool Damage { get; set; }
        protected override bool DamageEnabled => Damage;

        protected override double StartsAt => NecronSchedule.Grasp1;
        protected override double[] AutoAttacks => NecronSchedule.AutoAttacks;
        protected override double EndsAt => NecronSchedule.EndingEndsAt;

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 92 + slot * 2.2f), 2);

        protected override void BuildSequence()
        {
            AddBackHalf(this, Tanks, Hint);
            AddEnding();
        }

        /// <summary>加入後半的各段。整場流程也用這個方法，確保兩邊的內容一致。</summary>
        internal static void AddBackHalf(NecronSequence owner, BlueShockwaveTanks tanks, bool hint)
        {
            // 第一次黑暗巨腕：「中排＋南排」或「北排＋南排」（使用者說明：不會同時佔住北排與中排）。
            var grasp = new GraspCombo();
            GraspCombo.AddGraspCombo(owner, owner.Choice(grasp, nameof(GraspCombo.Pattern), GraspPattern.TwoAny));
            owner.Add(NecronSchedule.SoulChain1, new SoulChain { Hint = hint });
            var combo = new RingCombo();
            RingCombo.AddRingCombo(owner,
                owner.Choice(combo, nameof(RingCombo.Pattern), GraspPattern.OneAny),
                owner.Choice(combo, nameof(RingCombo.Stored), SoulReapingStored.AnyOfFour),
                owner.Choice(combo, nameof(RingCombo.Wave), SoulReapingWave.Any));
            PanicCombo.AddPanicCombo(owner, tanks);
            owner.Add(NecronSchedule.ColdGrip3, new ColdGrip());
            owner.Add(NecronSchedule.SoulChain2, new SoulChain { Hint = hint });
            owner.Add(NecronSchedule.FearOfDeath3, new FearOfDeath());

            // 第二次青藍環波：四個月環，期間有兩次黑暗巨腕，時間重疊，用不同的實體；走位由青藍環波負責。
            // 巨手只有「北排＋南排」（兩隻）與「中排」（一隻）兩種，各出現一次（使用者說明）；哪一種先出現隨機。
            // 記錄檔那一場是先北排＋南排、再中排；攻略列的順序相反。
            var twoFirst = owner.Random.Next(2) == 0;
            var first = owner.Add(NecronSchedule.Grasp3, new Grasp
            {
                Pattern = twoFirst ? GraspPattern.NorthSouth : GraspPattern.Middle,
                SkipMoves = true
            });
            var second = owner.Add(NecronSchedule.Grasp4, new Grasp
            {
                Pattern = twoFirst ? GraspPattern.Middle : GraspPattern.NorthSouth,
                SkipMoves = true,
                ActorSet = 1
            });
            var rings = new RingWave { FourRings = true };
            rings.Sweeps.Add(RingCombo.Sweep(first, NecronSchedule.Grasp3 - NecronSchedule.RingWave2));
            rings.Sweeps.Add(RingCombo.Sweep(second, NecronSchedule.Grasp4 - NecronSchedule.RingWave2));
            owner.Add(NecronSchedule.RingWave2, rings);

            owner.Add(NecronSchedule.MementoMori3, new MementoMori());
            owner.Add(NecronSchedule.ColdGrip4, new ColdGrip());
        }
    }
}
