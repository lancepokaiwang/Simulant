using System;
using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕伊甸轉場演出的資料（繁中服分支新增，2026-12-15，使用者要求還原轉場演出）。單位為秒；各值的零點在各自的註解寫明。
    /// 來源：〔FF Logs〕9 場公開通關紀錄（敵方事件、連線、可否選中、狀態）的中位數；〔遊戲資料〕繁中服客戶端的表；
    /// 〔推論〕沒有資料、自己定的。FF Logs 沒有角色動作、特效、鏡頭，出現方式都是推論。
    /// 修改數值時請同步更新 Simulant.Tests 的 TransitionDataTests。
    /// </summary>
    internal static class TransitionData
    {
        // ── P2 絕對零度～永久冰晶（零點＝絕對零度開始讀條）──

        /// <summary>絕對零度的讀條秒數。〔FF Logs〕9 場都是 9.7。</summary>
        internal const float AbsoluteZeroCastSeconds = 9.7f;

        /// <summary>冰巫女本人放絕對零度（0x9D20，結束動作 mon_sp004），同一刻無法選中。〔FF Logs〕9 場中位數 9.974（9.957～9.989）。</summary>
        internal const double AbsoluteZeroResolveAt = 9.97;

        /// <summary>冰封（FreezeAt）後幾秒蓋婭出現。〔推論〕在臺詞「琳！」之前；FF Logs 第一次記到她是 33.6 秒的連線。</summary>
        internal const double GaiaAppearsAfterFreeze = 2.5;

        /// <summary>蓋婭對永久冰晶連線（112）。〔FF Logs〕9 場中位數 33.646（33.624～33.708）。</summary>
        internal const double GaiaTetherAt = 33.65;

        /// <summary>光水晶、暗水晶對永久冰晶連線（8）。〔FF Logs〕9 場中位數 35.738（35.72～35.796）。</summary>
        internal const double CrystalTethersAt = 35.74;

        /// <summary>蓋婭的位置：場中往南 10 米。〔FF Logs〕碎冰擊時在 (100, 110)；P3 暗之巫女也在這裡出現。</summary>
        internal static readonly Vector2 GaiaPosition = new Vector2(100, 110);

        /// <summary>蓋婭面朝北（π）。〔FF Logs〕facing −158（換算後是北）。</summary>
        internal const float GaiaHeading = (float)Math.PI;

        /// <summary>連線編號。〔遊戲資料〕112＝chn_d1041_0v（蓋婭專用）、8＝chn_ice001f、37＝chn_m055_64page0f。</summary>
        internal const uint GaiaTether = 112, IceTether = 8, DarkCrystalTether = 37;

        /// <summary>
        /// 冰巫女身上的狀態 2056（沒有名稱、永久，作用不明）〔FF Logs 9 場〕：絕對零度開始後 26.11 秒（26.09～26.15）加上，
        /// 碎冰擊命中永久冰晶時解除。〔遊戲資料〕沒有特效欄位；照實戰送出，看得出效果再補說明。
        /// </summary>
        internal const ushort ShivaFrozenStatus = 2056;
        internal const double ShivaFrozenStatusAt = 26.11;

        // ── P3→P4 ──

        /// <summary>暗之巫女本人的記憶終結（40300，結束動作 mon_sp008）比全體傷害（40335）早幾秒。〔FF Logs 9 場〕0.089～0.091。</summary>
        internal const double MemorysEndSelfBeforeRaidwide = 0.09;

        // ── 首領出場、離場、倒下（各階段共用）──

        /// <summary>首領出場：7747＝warp/warp_end〔推論：原作者在冰巫女重新出現時用這個〕。</summary>
        internal const ushort AppearTimeline = 7747;

        /// <summary>首領離場：7737＝warp/warp_start〔推論：原作者在絕命戰士分身退場時用這個〕。</summary>
        internal const ushort LeaveTimeline = 7737;

        /// <summary>P1 絕命戰士倒下〔FF Logs：死亡事件，2.19 秒後冰巫女可以選中〕後幾秒開始淡出〔推論〕。</summary>
        internal const double DefeatFadeOutAfter = 0.3;

        // ── P4→P5（零點＝P4 兩位首領都無法選中）──

        /// <summary>希瓦·米特隆的演出招式 0x9D27（結束動作 mon_sp002）。〔FF Logs〕9 場中位數 8.744（8.697～8.763）。</summary>
        internal const double UsurperVisualAt = 8.74;
        internal static readonly Vector2 UsurperVisualPosition = new Vector2(94.5f, 100);
        /// <summary>面朝南（0）。〔FF Logs〕facing −472（換算後是南）。</summary>
        internal const float UsurperVisualHeading = 0;

        /// <summary>演出招式 0x9D28（結束動作 alexthree_magnet_hikiyose），同一刻全員「擊倒」。〔FF Logs〕9 場中位數 9.636（9.594～9.657）。</summary>
        internal const double PullInAt = 9.64;
        internal static readonly Vector2 PullInPosition = new Vector2(100, 115);
        /// <summary>面朝北（π）。〔FF Logs〕facing −158。</summary>
        internal const float PullInHeading = (float)Math.PI;

        /// <summary>全員的擊倒解除。〔FF Logs〕9 場中位數 76.853（76.803～76.893）；潘朵拉 77.07 可以選中。</summary>
        internal const double KnockdownEndsAt = 76.85;

        internal const uint UsurperVisual = 0x9D27, PullIn = 0x9D28;

        // ── P1 樂園絕技 ──

        /// <summary>
        /// 樂園絕技結算後首領維持離場的動作：7740＝warp/warp_start_no_motion〔遊戲資料〕。
        /// 結算本身的結束動作是 hide/mon_sp005（跳起隱身），所以不在同一刻播 7737（warp_start），改在 2 秒後〔推論〕播這個不帶動作的版本。
        /// </summary>
        internal const ushort UtopianSkyVanishTimeline = 7740;
        internal const double UtopianSkyVanishDelay = 2.0;
    }
}
