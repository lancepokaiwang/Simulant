using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P4 完整流程的時間表（繁中服分支新增，2026-12-15）。單位為秒，零點是希瓦可以選中：
    /// 賦形開始讀條往前 5.23 秒（和 P4Full 的時間相同）。時間結晶（P4-2）段內的時間另外註明以時間結晶開始讀條為 0。
    /// 資料集中在這裡並標註來源，預設本身只負責演出；修改數值時請同步更新 Simulant.Tests 的對照測試。
    /// </summary>
    internal static class P4Schedule
    {
        /// <summary>
        /// 冰巫女跳到西側（準備死亡輪迴）的時間。〔FF Logs〕9 場都在 64.39。第三段空檔就結束在這一刻，
        /// P4Full 在同一時間排「首領回到場中」的跳躍；兩處共用這個常數，空檔的結束節點才一定和跳躍同一刻、並在跳躍之後執行。
        /// </summary>
        internal const double OracleJumpAt = 64.39;

        /// <summary>
        /// 冰巫女可以被拉動（跟隨一仇）的空檔，(開始, 結束, 結束後不跟隨)。〔FF Logs〕9 場公開紀錄裡冰巫女的座標
        /// （`tools/fflogs/moves_fru.py`：相鄰兩筆變動超過 0.3 公尺算移動，同 P3）：27.65 跳回場中、64.39 跳到西側、84.15 換位，
        /// 以及時間結晶裡的跳躍與光之巨浪是固定機制；被拉動的只有這三段，場數依序是 4、2、4 場。每段取有移動的各場裡最早的開始與最晚的結束。
        /// 第三段是 64.39 跳到西側（準備死亡輪迴）之前被拉動 0.7～5 公尺（三場往東、一場往西北），結束就是那次跳躍。
        /// HoldAfter 是空檔結束後回到哪一種跟隨方式：前兩段在 27.65 跳回場中之前，回到只面向一仇（TurnToTank）；
        /// 第三段在 27.65 起「不跟隨」（HoldBoss）的期間，結束後回到不跟隨（HoldAfter = true），
        /// 因為之後的時間結晶（原作者的 P4-2）用 FaceNetwork 指定冰巫女的面向，靠首領不會自己轉向一仇。
        /// 另有兩場在 26.93～27.68 慢慢移動 0.5～0.7 公尺（每一步都不到 0.3 公尺），和 P3 用同一個門檻，不算。
        /// 其他時間 9 場都沒有被拉動。暗之巫女沒有空檔：她的移動都是跳躍（碎靈一擊、真夜舞蹈、換位）。
        /// </summary>
        internal static readonly (double Start, double End, bool HoldAfter)[] ShivaMovableWindows =
        {
            (11.60, 14.83, false), (22.79, 25.33, false), (63.25, OracleJumpAt, true)
        };

        /// <summary>
        /// 這個空檔是否連模擬坦克拿一仇時也拖動冰巫女（繁中服分支，2026-12-23，使用者決定照紀錄拖動）。〔FF Logs〕9 場的座標：
        /// 22.79～25.33 有 2 場從北或南約 10 米拉到離場中 4～5 米，坦克這時照天光輪迴的走位在對面的斜點。
        /// 11.60～14.83 有 4 場移動，但天光輪迴的站位是使用者指定的，以冰巫女在原地為前提，不拖。
        /// 63.25～64.39 有 4 場從場中移動 0.8～3.4 米、方向不一，沒有明確的目的地，不拖〔自訂〕。
        /// </summary>
        internal static bool NpcPulls(double windowStart) => windowStart == 22.79;

        /// <summary>
        /// 變身動畫結束、冰巫女恢復轉向的時間（繁中服分支，2026-12-23）。〔記錄檔〕14.35 變身後到 22.44 之間她完全沒有移動或轉向，
        /// 而 MT 在 20.5～22 已經走開；〔FF Logs〕22.39 普攻。變身期間轉向或移動會打斷動畫，所以這段不跟隨、不轉向。
        /// </summary>
        internal const double TransformEndsAt = 22.40;

        /// <summary>這個時間是否在變身動畫中（armorAt 是變身的時間）。</summary>
        internal static bool Transforming(double time, double armorAt) => time >= armorAt && time < TransformEndsAt;

        // 變身當下已對齊。只在可拉動期間每 0.1 秒取一次實際位置，最後一次補齊停點；
        // 直接接跳躍的空檔不補，交給 JumpShiva 的延遲落地。取樣頻率為演出用。
        internal static IEnumerable<double> WyrmFollowTimes(double armorAt)
        {
            foreach (var window in ShivaMovableWindows)
            {
                var start = Math.Max(armorAt, window.Start);
                if (start >= window.End)
                    continue;
                for (var tick = 1; start + tick * 0.1 < window.End - 1e-6; tick++)
                    yield return start + tick * 0.1;
                if (window.End < OracleJumpAt)
                    yield return window.End;
            }
        }

        /// <summary>
        /// 冰巫女的普攻（0x9CF1），〔FF Logs〕9 場中位數，9 場都有。暗之巫女在 P4 沒有普攻。
        /// 四次都在 P4 完整自己的時段（光與暗的龍詩 28.84 之前、龍詩結束 61.84 之後），不在 P4-1、P4-2 的範圍裡，所以單獨練習那兩段沒有。
        /// </summary>
        internal static readonly double[] ShivaAutoAttacks = { 22.39, 25.42, 28.45, 63.27 };

        /// <summary>
        /// 時間結晶（P4-2）結尾第二次死亡輪迴開始讀條，以時間結晶開始讀條為 0。原 63.118（原作者的值）。
        /// 〔FF Logs〕9 場中位數：P4 完整 148.39（減 85.37＝63.02）、P4-2 單獨 62.80（逐場以時間結晶開始讀條對齊）。
        /// 原值在 P4-2 單獨時晚 0.32；可選中（讀條前 0.1 秒）、四次分攤（讀條後 4.9 秒起）跟著它移動。
        /// 兩種對齊的中位數差約 0.2 秒（各場後半的時間不一致），取兩者中間，串接與單獨練習都在 0.2 秒內。
        /// </summary>
        internal const double CrystalAkhMornCastAt = 62.90;

        /// <summary>
        /// 第二次死亡輪迴四次分攤的間隔。〔FF Logs〕9 場中位數 1.07（第一次死亡輪迴也是 1.07，見 P4Full.AkhMornInterval）。
        /// 原作者 1.1：第四次會比紀錄晚 0.09 秒，加上讀條起點的取捨後超過 0.2，所以改用紀錄的間隔。
        /// </summary>
        internal const double CrystalAkhMornInterval = 1.07;

        /// <summary>
        /// 時間結晶結尾第二次無盡頓悟開始讀條，以時間結晶開始讀條為 0。原 71.418（原作者的值）。
        /// 〔FF Logs〕9 場中位數：P4 完整 156.53（減 85.37＝71.16）、P4-2 單獨 70.97。原值串接時晚 0.25、單獨時晚 0.45。
        /// 取兩者中間；八人集合與分攤演出跟著它移動，間隔照原作者（分攤在讀條後 6.9 秒，紀錄 6.85～6.88）。
        /// </summary>
        internal const double CrystalMornAfahCastAt = 71.05;

        // ── 無盡頓悟的血量差檢查（繁中服分支，2026-12-26，使用者要求）──
        /// <summary>
        /// 兩位首領的剩餘血量相差超過幾個百分點，無盡頓悟就變成致命傷害。〔攻略〕多份攻略寫 5%。
        /// 〔記錄檔〕絕伊甸 2026-12-25、12-26：開始讀條時差 5.35、6.18、9.17、13.83 都出現連線，差 4.17 以下都沒有。
        /// </summary>
        internal const double MornAfahHpLimit = 5;
        /// <summary>〔記錄檔〕讀條開始後 0.04～0.13 秒兩位首領連線（只在差太多時）。</summary>
        internal const double MornAfahTetherDelay = 0.1;
        /// <summary>〔攻略〕讀條結束那一刻判定，讀條途中壓回 5% 以內就沒事。〔記錄檔〕兩次開始時差太多、讀完前壓回，都是一般傷害。</summary>
        internal const double MornAfahJudgeDelay = 6.0;
        /// <summary>分攤在讀條開始後幾秒打中。〔記錄檔〕6.86～6.89。</summary>
        internal const double MornAfahHitDelay = 6.88;

        internal static bool MornAfahFails(double shivaPercent, double oraclePercent)
            => System.Math.Abs(shivaPercent - oraclePercent) > MornAfahHpLimit;

        /// <summary>兩位首領之間的連線編號，不用連線時傳回 0。〔記錄檔〕希瓦血少是 1（兩次）、希瓦血多是 2（兩次）。</summary>
        internal static uint MornAfahTether(double shivaPercent, double oraclePercent)
            => !MornAfahFails(shivaPercent, oraclePercent) ? 0u : shivaPercent < oraclePercent ? 1u : 2u;

        /// <summary>
        /// 狂暴（記憶終結＋絕對零度）開始讀條。〔FF Logs〕2 場中位數 165.48（165.45、165.50；其他 7 場在這之前已打倒，沒有讀）。
        /// 原 165.7（cactbot 時間軸）。比打倒的時間（P4Full.DefeatedAt 165.66）早，所以是否讀狂暴由 <see cref="EnrageCastStarts"/> 決定。
        /// </summary>
        internal const double EnrageCastAt = 165.48;

        /// <summary>
        /// 狂暴開始讀條的那一刻要不要讀（繁中服分支，2026-12-15）。不扣血時照紀錄在 165.66 打倒，不讀（和改之前相同）；
        /// 依輸出扣血時兩位首領都已歸零也不讀（紀錄裡 7 場在 165.48～165.78 轉場、沒有讀狂暴），165.66 照常轉場；已經結束時也不讀。
        /// </summary>
        internal static bool EnrageCastStarts(bool ended, bool damageActive, bool bothZeroed) => !ended && damageActive && !bothZeroed;

        /// <summary>
        /// 忘卻的此岸（40174，水晶 17841 讀條，全體傷害）讀條開始到結算的秒數（繁中服分支，2026-12-15，首領傷害）。
        /// 〔FF Logs〕9 場 P4 的四次都在 4.96～5.00（參考那一場 4.98、4.98、4.99、4.99），取 4.98。
        /// P4 完整的第一、二次（19.44、58.26 讀條）與時間結晶（P4-2）11 秒的那一次用它排結算。
        /// </summary>
        internal const double EdgeHitDelay = 4.98;

        /// <summary>
        /// 第四次忘卻的此岸開始讀條（P4 完整的時間）。〔FF Logs〕9 場都有，155.15～155.55，中位數 155.40（參考那一場 155.19）。
        /// 原本兩個預設都沒有這一次（cactbot 時間軸的 P4 完整只列兩次、時間結晶只有一次）；繁中服分支（2026-12-15）在 P4 完整補上讀條與結算，只在勾選首領傷害時出現。
        /// </summary>
        internal const double FourthEdgeCastAt = 155.40;
    }
}
