using System;
using System.Collections.Generic;

namespace Simulant.Content.NecronEx.Data
{
    // 繁中服 2026-12-10、11 實戰 ACT 33 行，副本控制器 80034E89、事件 80000027。
    // 共 107 筆。名稱參數為 360D，與生成首領的 370D 不同。聲源均為 E0000000。
    // 只重現有記錄的台詞子行，字幕、語言、語音和時長由遊戲資料決定。
    internal static class NecronDialogue
    {
        internal const uint Command = 0x80000027;
        internal const uint NameKind = 2;
        internal const uint NameId = 0x360D;

        // 以讀條或結算為錨點。部分台詞在讀條前約 90 ms 出現。
        // 第二輪大十字後的中子環與狂暴以 12/11 最後一場的時間差為準。
        private static readonly (double Anchor, double Offset, uint Row)[] Cues =
        {
            (0, 0.16, 0x00),
            (NecronSchedule.BlueShockwave1, -0.09, 0x02),
            (NecronSchedule.FearOfDeath1, -0.09, 0x03),
            (NecronSchedule.GrandCross, -0.09, 0x01),
            (NecronSchedule.Neutron1, -0.09, 0x0A),
            (NecronSchedule.Neutron1, 14.12, 0x04),
            (NecronSchedule.EternalDarkness, -0.09, 0x05),
            (NecronSchedule.EternalDarknessEffect, -0.04, 0x0E),
            (NecronSchedule.Grasp1, -0.09, 0x07),
            (NecronSchedule.SoulChain1, -5.09, 0x06),
            (NecronSchedule.RingWave1, -0.09, 0x0B),
            (NecronSchedule.MassPanic1, -0.09, 0x09),
            (NecronSchedule.RingWave2, -0.09, 0x0F),
            (NecronSchedule.Grasp4, -0.09, 0x0D),
            (NecronSchedule.GrandCross2, -0.09, 0x01),
            (NecronSchedule.Neutron2, -2.11, 0x0A),
            (NecronSchedule.Enrage, -0.09, 0x11)
        };

        internal static IEnumerable<(double Anchor, double At, uint Row)> Between(
            double start, double end, Func<double, double> map)
        {
            foreach (var cue in Cues)
            {
                if (cue.Anchor < start || cue.Anchor >= end) continue;
                // 台詞與讀條一起進入等待佇列，不能在小怪還沒打完時先播放永世黑暗。
                var anchor = map(cue.Anchor);
                yield return (anchor, Math.Max(0, anchor + cue.Offset), cue.Row);
            }
        }
    }
}
