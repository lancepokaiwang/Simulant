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

        /// <summary>
        /// 冰封時冰巫女移到永久冰晶正中、面朝南（0），對著南邊的蓋婭〔使用者說明：希瓦被大冰塊凍住不會動；位置與面向是推論〕。
        /// </summary>
        internal const float ShivaFrozenHeading = 0;

        /// <summary>
        /// 蓋婭用槌子敲碎永久冰晶、裂出小水晶〔使用者說明〕：水晶出現（CrystalsAppearAt）前幾秒播碎冰擊的動作，不扣血。
        /// 〔推論〕和臺詞 21 號「哈——！」同一刻；FF Logs 31～33 秒沒有蓋婭的招式紀錄，所以只是演出。
        /// </summary>
        internal const double GaiaCracksIceBeforeCrystals = 1.0;

        /// <summary>
        /// 最後一次碎冰擊（72.84 秒）時蓋婭的語音。〔遊戲資料〕vo_line 8205558 沒有對應的臺詞列；
        /// 語音辨識是「そりゃ！」，〔推論〕是蓋婭揮槌的喊聲。
        /// </summary>
        internal const uint GaiaIcecrusherVoice = 8205558;

        /// <summary>
        /// 使用者回報（2026-12-15）：蓋婭放完碎冰擊應該一直跪著，模擬裡跪下後下一秒就自己站起來。
        /// 碎冰擊的結束動作（ActionTimeline 3205，mon_sp/[SKL_ID]/mon_sp005）播完就回到站姿，所以出招後把模型狀態設成單膝跪地：
        /// 〔遊戲資料〕ModelState 1 → ActionTimeline 936（event_base/event_base_knee_suffering，常駐、循環）。
        /// 做法同原作者凍結幻影姿勢（Scene.SpawnCrystal：先播動作，再 SetModelState）；用哪個跪姿是〔推論〕，待實測。
        /// </summary>
        internal const uint GaiaKneelModelState = 1;

        /// <summary>出招後幾秒設跪姿〔推論〕：使用者說跪下後約一秒站起來；原作者凍結幻影是在動作開始後 1.084 秒。</summary>
        internal const double GaiaKneelAfterStrike = 1.0;

        // ── P2→P3（零點＝融合的全體傷害，P3 完整的 0 秒）──

        /// <summary>
        /// 希瓦·米特隆對蓋婭施法用的詠唱動作〔使用者說明：舉手對蓋亞施放紫色光束〕。
        /// 融合（40226）本身沒有詠唱動作〔遊戲資料〕，借鏡中奇遇（40179）的讀條：詠唱動作是 battle/mon_sp_a_start〔遊戲資料〕，
        /// 是否是舉手的樣子是〔推論〕，待實測。
        /// </summary>
        internal const uint JunctionCastAction = 40179;

        /// <summary>光束：連線 1＝chn_dark001f〔遊戲資料〕；顏色是否是紫色是〔推論〕，待實測。</summary>
        internal const uint JunctionTether = 1;

        /// <summary>希瓦·米特隆對蓋婭施法的讀條秒數〔推論〕，讀完時蓋婭變成暗之巫女。</summary>
        internal const float JunctionCastSeconds = 3;

        /// <summary>
        /// 蓋婭變成暗之巫女（暗之巫女在蓋婭的位置出現、不可選中）〔推論〕：臺詞 25 號「你是……米特隆？！啊、啊——！」（1 秒）之後。
        /// 〔FF Logs〕暗之巫女 14.26 秒才可以選中；在那之前看得到與否沒有紀錄。
        /// </summary>
        internal const double GaiaBecomesOracleAt = 3.0;

        /// <summary>希瓦·米特隆離場（播 LeaveTimeline，LeaveDespawnDelay 秒後回收）〔推論〕。FF Logs 在 P3 沒有她的任何紀錄。</summary>
        internal const double UsurperLeavesAt = 4.0;

        // ── P3→P4 ──

        /// <summary>暗之巫女本人的記憶終結（40300，結束動作 mon_sp008）比全體傷害（40335）早幾秒。〔FF Logs 9 場〕0.089～0.091。</summary>
        internal const double MemorysEndSelfBeforeRaidwide = 0.09;

        // ── 首領出場、離場、倒下（各階段共用）──

        /// <summary>首領出場：7747＝warp/warp_end〔推論：原作者在冰巫女重新出現時用這個〕。</summary>
        internal const ushort AppearTimeline = 7747;

        /// <summary>首領離場：7737＝warp/warp_start〔推論：原作者在絕命戰士分身退場時用這個〕。</summary>
        internal const ushort LeaveTimeline = 7737;

        /// <summary>播 LeaveTimeline 後幾秒回收〔推論：讓離場動作播完〕。</summary>
        internal const double LeaveDespawnDelay = 1.5;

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

        // 繁中服分支（2026-12-15，使用者回報這段沒有演出、臺詞沒有語音）：客戶端沒有這段的過場動畫檔
        // （〔遊戲資料〕Cutscene 表絕伊甸只有開場 bosrag00310 與過本 bosrag00320），副本控制器也只能播 Cutscene 表的過場，
        // 所以改成在場上演：希瓦·米特隆與暗之巫女靠攏、一起離場，潘多拉在場中出現。以下時間與位置都是〔推論〕。

        /// <summary>暗之巫女站到希瓦·米特隆的對面（場中往東 5.5 米），面朝南〔推論：和 UsurperVisualPosition 對稱〕。</summary>
        internal static readonly Vector2 OracleJoinPosition = new Vector2(105.5f, 100);

        /// <summary>兩位首領往場中走（臺詞 55 號「你我將化為一體」之後）〔推論〕。</summary>
        internal const double MergeMoveAt = 11.5;

        /// <summary>兩位首領在場中一起播離場動作（LeaveTimeline），LeaveDespawnDelay 秒後回收〔推論〕。</summary>
        internal const double MergeLeaveAt = 13.5;

        /// <summary>潘多拉在場中出現（不可選中，播 AppearTimeline）〔推論〕；〔FF Logs〕77.07 秒才可以選中。</summary>
        internal const double PandoraAppearsAt = 14.5;

        /// <summary>P5 的首領（潘多拉）提早在這時生成（隱藏、停在場外），PandoraAppearsAt 才顯示〔自訂〕。</summary>
        internal const double PandoraSpawnAt = 11.0;

        // 繁中服分支（2026-12-15，使用者要求方案 B）：實戰的過場有鏡頭拉近（使用者說明），模擬改成直接寫遊戲鏡頭
        // （CameraShot，選項「P4→P5 鏡頭演出（實驗性）」）。鏡頭轉到本機角色背後、看向場中，拉近並縮小視角，
        // 對話結束後還原距離與視角。以下時間與數值都是〔推論〕／〔自訂〕，實戰過場的鏡頭怎麼動沒有資料。

        /// <summary>鏡頭開始轉向場中：全員擊倒（PullInAt）之後，玩家不會再走動。〔自訂〕</summary>
        internal const double CameraAimAt = 10.0;

        /// <summary>鏡頭轉向與還原各花幾秒。〔自訂〕</summary>
        internal const double CameraMoveSeconds = 2.5;

        /// <summary>鏡頭開始還原：最後一句臺詞（33 號，70 秒）之後，擊倒解除（KnockdownEndsAt）之前還原完。〔自訂〕</summary>
        internal const double CameraReleaseAt = 72.0;

        /// <summary>鏡頭相對注視點的仰角（弧度，接近水平、略高）。〔自訂〕</summary>
        internal const float CameraElevation = 0.05f;

        /// <summary>鏡頭距離（米）。〔自訂〕</summary>
        internal const float CameraDistance = 5f;

        /// <summary>視角（弧度）；遊戲預設約 0.78，縮小有拉近的效果。〔自訂〕</summary>
        internal const float CameraFov = 0.6f;

        /// <summary>鏡頭每隔幾秒寫一次。〔自訂〕</summary>
        internal const double CameraTickSeconds = 1 / 30.0;

        /// <summary>
        /// P4→P5 臺詞補的語音：〔遊戲資料〕副本控制器臺詞 55～61 號的語音欄位是 0（沒有語音），
        /// 這裡的對應是用語音辨識比對沒有臺詞列的 vo_line（日語原音）找出來的〔推論〕。
        /// 信心：55、57、59 高；56、60、61 中；58 低（辨識是「そんな…まさか」，和「這個樣子是？！」不完全相同）。
        /// 其他臺詞（54、33 號等）表裡本來就有語音，回傳 0。
        /// </summary>
        internal static uint P4ToP5VoiceOf(uint line)
        {
            switch (line)
            {
                case 55: return 8205536;
                case 56: return 8205537;
                case 57: return 8205561;
                case 58: return 8205538;
                case 59: return 8205562;
                case 60: return 8205511;
                case 61: return 8205539;
                default: return 0;
            }
        }

        // ── P1 樂園絕技 ──

        /// <summary>
        /// 樂園絕技結算後首領維持離場的動作：7740＝warp/warp_start_no_motion〔遊戲資料〕。
        /// 結算本身的結束動作是 hide/mon_sp005（跳起隱身），所以不在同一刻播 7737（warp_start），改在 2 秒後〔推論〕播這個不帶動作的版本。
        /// </summary>
        internal const ushort UtopianSkyVanishTimeline = 7740;
        internal const double UtopianSkyVanishDelay = 2.0;
    }
}
