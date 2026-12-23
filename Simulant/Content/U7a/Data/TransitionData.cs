using System;
using System.Numerics;
using Simulant.Simulation.Runtime;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰轉場演出的資料（繁中服分支新增，2026-12-15，使用者要求還原轉場演出）。單位為秒；各值的零點在各自的註解寫明。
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

        /// <summary>
        /// 蓋婭開始顯示、姿態 4；同一刻冰巫女換成姿態 7（繁中服分支，2026-12-23）。
        /// 〔記錄檔〕使用者的 ACT 記錄檔兩場都在絕對零度讀條後 12.57 秒（原本推論冰封後 2.5 秒）。
        /// </summary>
        internal const double GaiaAppearsAt = 12.57;
        internal const uint GaiaAppearModelState = 4, ShivaFrozenModelState = 7;

        /// <summary>
        /// 蓋婭連線後的施法動作：33.76 秒播 7654（mon_sp/d1041/mon_sp001，蓋婭專用），34.70 秒換成姿態 5，
        /// 放碎冰擊前（72.86 秒，和出招同一刻，這裡排在出招前一點）收回。〔記錄檔〕
        /// </summary>
        internal const double GaiaTetherPoseAt = 33.76, GaiaHoldPoseAt = 34.70, GaiaReleasePoseAt = 72.80;
        internal const uint GaiaTetherTimeline = 7654, GaiaHoldModelState = 5;

        /// <summary>
        /// 絕對零度到永久冰晶的臺詞（17、18 號是琳，19 號起是蓋婭）。〔記錄檔〕秒數從絕對零度讀條算起；16 號在讀條前。
        /// </summary>
        internal const double UsurperTakesLightLineAt = -1.6;
        internal static readonly (double At, uint Index)[] AbsoluteZeroLines =
        {
            (5.95, 17), (12.84, 18), (17.55, 19), (21.56, 20), (26.30, 21), (33.67, 22)
        };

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
        /// 冰巫女身上的狀態 2056（沒有名稱、永久）：絕對零度開始後 26.11 秒加上〔FF Logs 9 場、記錄檔〕，永久冰晶破碎時解除。
        /// 〔記錄檔〕參數 0xAB，同一刻有場效 0x18 的封包；是蓋婭敲碎外層的冰之後露出上半身的樣子（P24AbsoluteZero.ShowIceBlock）。
        /// </summary>
        internal const ushort ShivaFrozenStatus = 2056;
        internal const byte ShivaFrozenStatusParam = 0xAB;
        internal const double ShivaFrozenStatusAt = 26.11;

        /// <summary>
        /// 冰封時冰巫女移到永久冰晶正中、面朝南（0），對著南邊的蓋婭〔使用者說明：希瓦被大冰塊凍住不會動；位置與面向是推論〕。
        /// </summary>
        internal const float ShivaFrozenHeading = 0;

        /// <summary>
        /// 蓋婭第一次用槌子搥冰〔使用者說明〕：敲碎包住冰巫女的外層冰塊，不扣血。
        /// 〔遊戲資料〕碎冰擊的動作（mon_sp/d1041/mon_sp005，全長 7.2 秒）在第 56 格＝1.87 秒槌子落下。
        /// 〔推論〕落下的那一刻是 26.11 秒：〔記錄檔〕臺詞「哈——！」、場效 0x18、冰巫女的狀態 2056 都在這時候，
        /// 所以提早 1.87 秒出招（2026-12-23；原本排在水晶出現前）。FF Logs 與記錄檔都沒有這一下的招式紀錄。
        /// </summary>
        internal const double GaiaHammerLandsAfter = 1.87;
        internal const double GaiaCracksIceAt = ShivaFrozenStatusAt - GaiaHammerLandsAfter;

        /// <summary>換成永久冰晶背景音樂的時間〔記錄檔：兩次開怪都是水晶可以打的那一刻〕。</summary>
        internal const double IceVeilMusicAt = 35.77;

        /// <summary>
        /// 最後一次碎冰擊（72.84 秒）時蓋婭的語音。〔遊戲資料〕vo_line 8205558 沒有對應的臺詞列；
        /// 語音辨識是「そりゃ！」，〔推論〕是蓋婭揮槌的喊聲。
        /// </summary>
        internal const uint GaiaIcecrusherVoice = 8205558;

        /// <summary>
        /// 使用者回報（2026-12-15）：蓋婭放完碎冰擊應該一直跪著。
        /// 繁中服分支（2026-12-23）：〔記錄檔〕永久冰晶破碎時（74.96 秒）她換成姿態 0x21（ActionTimeline 6849，idle_sp/idle_sp_7，
        /// 每個模型自己的特殊待機），一直維持到變身。原本用通用的單膝跪地（姿態 1）是推論。
        /// </summary>
        internal const uint GaiaKneelModelState = 0x21;

        /// <summary>
        /// 希瓦·米特隆舉起手〔使用者說明：舉手對蓋婭施放紫色光束〕：永久冰晶破碎時換成姿態 0x1F（idle_sp/idle_sp_5），
        /// 75.10 秒播 3239（mon_sp/[SKL_ID]/mon_sp039），融合前 0.07 秒收回。〔記錄檔〕（繁中服分支，2026-12-23）
        /// </summary>
        internal const double UsurperRaisesHandAt = 75.10, UsurperLowersHandAt = -0.07;
        internal const uint UsurperRaiseTimeline = 3239, UsurperRaisedModelState = 0x1F;

        /// <summary>融合在絕對零度開始讀條後幾秒〔FF Logs、記錄檔〕；碎冰（場效 0x19）在融合前幾秒收起〔記錄檔：絕對零度後 81.04 秒〕。</summary>
        internal const double JunctionAfterAbsoluteZero = 88.24, IceShardsClearBeforeJunction = 7.20;

        // ── P2→P3（零點＝融合的全體傷害，P3 完整的 0 秒）──

        /// <summary>
        /// 蓋婭變成暗之巫女（繁中服分支，2026-12-23，使用者要求還原動畫）。零點＝融合。
        /// 〔記錄檔〕兩場都是：暗之巫女在 −2.4 秒開始顯示，蓋婭在 12.6 秒隱去，相隔 15.0 秒。
        /// 〔遊戲資料〕蓋婭專用的隱去動作 mon_sp/d1041/hide/mon_sp002（4574）與暗之巫女專用的現身動作 mon_sp/d1049/show/mon_sp003（4563）
        /// 長度都剛好是 450 格＝15.0 秒：蓋婭身上從第 110 格起有特效，兩個模型在第 330～360 格交接（約融合後 8.6～9.6 秒）。
        /// 記錄檔沒有記到播放這兩個動作的封包，「同時播這一對」是由長度與顯示、隱去的時間推得〔推論〕。
        /// 原本（2026-12-15）是希瓦讀條加光束、3 秒後直接換成暗之巫女，記錄檔裡沒有那個讀條和連線，已刪除。
        /// </summary>
        internal const double TransformAt = -2.42, TransformSeconds = 15.0;
        internal const uint GaiaTransformTimeline = 4574, OracleTransformTimeline = 4563;

        /// <summary>
        /// 暗之巫女在變身開始前先在場外顯示（讓客戶端載入模型），開始播現身動作（一開始是透明的）後 OracleMoveDelay 秒才移到蓋婭的位置，
        /// 避免看到兩個人重疊。〔自訂〕
        /// </summary>
        internal const double OracleLoadAt = -3.0, OracleMoveDelay = 0.1;

        /// <summary>變身的演出結束、蓋婭回收。〔記錄檔〕12.58～12.60 秒隱去。</summary>
        internal const double GaiaBecomesOracleAt = TransformAt + TransformSeconds;

        /// <summary>希瓦·米特隆離場：12.05 秒播 4581（mon_sp/[SKL_ID]/hide/mon_sp009），13.76 秒隱去後回收。〔記錄檔〕</summary>
        internal const double UsurperLeavesAt = 12.05, UsurperGoneAt = 13.76;
        internal const uint UsurperLeaveTimeline = 4581;

        /// <summary>
        /// P3 的地板在融合後幾秒才換（場效 0x17、0x28、0x29），和暗之巫女可以選中同一刻。〔記錄檔〕14.22～14.24。
        /// 天氣跟著地板一起換、音樂在融合時換，沒有資料〔推論〕。
        /// </summary>
        internal const double P3FloorAt = 14.22;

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

        // 繁中服分支（2026-12-16，使用者回報轉場前首領會把所有人拉到南邊，沒做的話運鏡會怪）：0x9D28 是吸引，之前只播特效。
        // 〔FF Logs〕10 場 80 人：招式後 0.31～0.58 秒還在原位，0.89 秒起移動，約 1.5 秒內都停在離 PullInPosition 1.00～1.03 米處
        // （從場中來的停在 (100, 114)），一直留到擊倒解除。

        /// <summary>吸引停在離施法點多遠（米）。〔FF Logs〕</summary>
        internal const float PullStopDistance = 1f;

        /// <summary>招式後幾秒開始被拉。〔FF Logs〕介於 0.58 與 0.89 之間，取 0.85〔推論〕。</summary>
        internal const double PullStartDelay = 0.85;

        /// <summary>
        /// 被拉的速度（米／秒）。〔推論〕FF Logs 途中的位置換算約每秒 20～30 米（拉之前的位置有些是 1～2 秒前的，不精確）；
        /// 遊戲資料 Attract 表很多列的速度是 25。
        /// </summary>
        internal const float PullSpeed = 25f;

        /// <summary>
        /// 場標在拉人時（0x9D28）隱藏、擊倒解除時放回（繁中服分支 2026-12-16，使用者要求：場標會影響過場的視覺效果）。
        /// 隱藏時間照使用者的要求；放回的時間是〔自訂〕：起身後 P5 要用場標。
        /// </summary>
        internal const double WaymarksHiddenAt = PullInAt, WaymarksBackAt = KnockdownEndsAt;

        /// <summary>從 position 被拉到哪裡：沿著到施法點的直線，停在離施法點 PullStopDistance 米；本來就在這個距離內的不動。</summary>
        internal static Vector2 PullTarget(Vector2 position)
        {
            var away = position - PullInPosition;
            var distance = away.Length();
            return distance <= PullStopDistance ? position : PullInPosition + away * (PullStopDistance / distance);
        }

        // 繁中服分支（2026-12-15，使用者回報這段沒有演出、臺詞沒有語音）：客戶端沒有這段的過場動畫檔
        // （〔遊戲資料〕Cutscene 表絕 光暗未來殲滅戰只有開場 bosrag00310 與過本 bosrag00320），副本控制器也只能播 Cutscene 表的過場，
        // 所以改成在場上演。第二版（使用者提供的過場分析報告，影片 00:45～01:52）：
        // 兩位首領發光 → 化成兩顆光球逆時針繞場、在場中相撞 → 閃光後場中留下光核 → 潘多拉出現、擺姿勢。
        // 〔推論〕影片與模擬的對應：模擬秒數 ≈ 影片秒數 − 35.2（過場 67 秒對上擊倒 9.64～76.85 秒的 67.2 秒）。
        // 以下時間、位置都是依影片換算的〔推論〕；動作、特效用遊戲裡現成的代替（見各常數說明）。

        /// <summary>暗之巫女站到希瓦·米特隆的對面（場中往東 5.5 米），面朝南〔推論：和 UsurperVisualPosition 對稱〕。</summary>
        internal static readonly Vector2 OracleJoinPosition = new Vector2(105.5f, 100);

        /// <summary>
        /// 兩位首領身上發光（影片 00:49、00:50）。用施法舉手的光（ActionTimeline 3202，mon_sp/[SKL_ID]/mon_sp002）代替
        /// 〔遊戲資料：暗之巫女的時間結晶等招式用這個〕；是否像影片的發光是〔推論〕，待實測。
        /// </summary>
        internal const double UsurperGlowAt = 14.0, OracleGlowAt = 15.0;
        internal const uint GlowTimeline = 3202;

        /// <summary>兩顆光球提早生成（隱藏），BossesBecomeOrbsAt 才放到首領的位置〔自訂〕。</summary>
        internal const double OrbSpawnAt = 12.0;

        /// <summary>
        /// 兩位首領化成光球（影片 00:52）：首領播離場動作後回收，光球出現在首領的位置。
        /// 光球用 P2 的「聖光」〔遊戲資料：BNpcBase 17826〕；影片一顆白一顆紫，遊戲資料沒有紫色的光球，兩顆都用聖光。
        /// </summary>
        internal const double BossesBecomeOrbsAt = 17.0;

        /// <summary>兩顆光球在場中相撞（影片 00:57.4），閃光（聖光的爆炸）後只留一顆在場中當光核。</summary>
        internal const double OrbsCollideAt = 22.2;

        /// <summary>光球繞場：繞 1.25 圈；半徑從 5.5 米放大到 9 米（OrbitPeakAt），再收到場中。〔推論：依影片〕</summary>
        internal const double OrbitTurns = 1.25;
        internal const float OrbitMaxRadius = 9f;
        internal const double OrbitPeakAt = 19.5;

        /// <summary>
        /// 光球的移動封包（繁中服分支，2026-12-15，使用者回報光球繞場「幀率很低」：原本每 0.2 秒重新下一次移動指令，每次都先停下再起步）：
        /// 改成每 OrbPacketSeconds 直接送一次位置封包（同 SimMovementController 一般移動的做法，客戶端會平順地追上），
        /// 位置取軌道前方 OrbLeadSeconds，讓光球在下一個封包到之前不會先到點停下。〔自訂〕
        /// </summary>
        internal const double OrbPacketSeconds = 0.1, OrbLeadSeconds = 0.15;

        /// <summary>第 orb 顆光球在 t 秒要送出的位置（軌道前方 OrbLeadSeconds）。</summary>
        internal static Vector2 OrbPacketTarget(int orb, double t) => OrbPosition(orb, t + OrbLeadSeconds);

        /// <summary>第 orb 顆光球在 t 秒沿軌道的速度，換成移動封包的速度參數（每秒 0.1 米為 1，至少 1）。</summary>
        internal static byte OrbSpeedParam(int orb, double t)
        {
            const double h = 0.01;
            var speed = (OrbPosition(orb, t + h) - OrbPosition(orb, t - h)).Length() / (2 * h);
            return (byte)Math.Max(1, Math.Min(255, Math.Round(speed * 10)));
        }

        /// <summary>
        /// 第 orb 顆光球（0＝希瓦·米特隆、1＝暗之巫女）在 t 秒的位置（模擬座標，y 往南）。
        /// 北在上時逆時針繞場，兩顆始終在場中兩側對稱；BossesBecomeOrbsAt 前在首領的位置，OrbsCollideAt 後在場中。
        /// </summary>
        internal static Vector2 OrbPosition(int orb, double t)
        {
            var center = new Vector2(100, 100);
            var start = orb == 0 ? UsurperVisualPosition : OracleJoinPosition;
            if (t <= BossesBecomeOrbsAt)
                return start;
            if (t >= OrbsCollideAt)
                return center;

            var startRadius = (start - center).Length();
            double radius;
            if (t <= OrbitPeakAt)
                radius = startRadius + (OrbitMaxRadius - startRadius) * SmoothStep((t - BossesBecomeOrbsAt) / (OrbitPeakAt - BossesBecomeOrbsAt));
            else
                radius = OrbitMaxRadius * (1 - SmoothStep((t - OrbitPeakAt) / (OrbsCollideAt - OrbitPeakAt)));

            var u = (t - BossesBecomeOrbsAt) / (OrbsCollideAt - BossesBecomeOrbsAt);
            var angle = (orb == 0 ? Math.PI : 0) + 2 * Math.PI * OrbitTurns * u;
            return center + new Vector2((float)(radius * Math.Cos(angle)), (float)(-radius * Math.Sin(angle)));
        }

        private static double SmoothStep(double t)
        {
            var x = t < 0 ? 0 : t > 1 ? 1 : t;
            return x * x * (3 - 2 * x);
        }

        /// <summary>潘多拉在場中出現（不可選中，播 AppearTimeline），光核同時回收（影片 01:09.7）〔推論〕；〔FF Logs〕77.07 秒才可以選中。</summary>
        internal const double PandoraAppearsAt = 34.5;

        /// <summary>P5 的首領（潘多拉）提早在這時生成（隱藏、停在場外），PandoraAppearsAt 才顯示〔自訂〕。</summary>
        internal const double PandoraSpawnAt = 11.0;

        /// <summary>
        /// 潘多拉在隱藏中提早幾秒移到場中（連模型位置一起寫），出現後幾秒核對模型位置。〔自訂〕
        /// 繁中服分支（2026-12-15，使用者回報潘多拉出現在北邊很遠的地方）：當時推論出現時才移動的話模型會留在待命點；
        /// 2026-12-16 的日誌顯示模型有移到場中，使用者看到的是她停放時沒有隱藏住（見下面 BehindCameraPosition）。保留提早移動與核對。
        /// </summary>
        internal const double PandoraPlaceLead = 0.5, PandoraModelCheckDelay = 0.3;

        // 繁中服分支（2026-12-16，使用者回報潘多拉還是在北邊很遠的地方看得到、出現時沒有瞬移特效）：
        // 1. 停放點在場中往北 300 米（Scene.ParkedPosition），剛好在玩家往北看場中的視線後面。上一版 22～34 秒（潘多拉還沒出現）
        //    使用者就看到她，表示生成時的 DisableDraw 沒有維持住〔推論，原因待日誌的繪製旗標確認〕。改成生成後移到鏡頭後方、再隱藏一次。
        // 2. 7747（warp/warp_end）只播 cbbm_warp_3 這段動畫〔遊戲資料：TMB 只有一個 C010〕；原作者的希瓦是先播自己模型的
        //    hide/mon_sp009（有音效、特效、透明淡出）再播 7747，潘多拉的模型 m0914 沒有任何 hide 動作，所以看不到瞬移特效。
        //    改用使用者提的做法：光核炸開成強光（同 22.2 秒相撞的閃光），潘多拉在閃光裡出現。

        /// <summary>鏡頭後方的待命點：場中往南 300 米。分鏡都從玩家（被拉到南邊）背後往北看，這裡在鏡頭後面。〔自訂〕</summary>
        internal static readonly Vector2 BehindCameraPosition = new Vector2(100, 400);

        /// <summary>潘多拉生成後這時移到鏡頭後方待命。〔自訂：生成要一點時間〕</summary>
        internal const double PandoraWaitAt = PandoraSpawnAt + 1.0;

        /// <summary>光核炸開後幾秒潘多拉出現、幾秒回收光核（太早回收，閃光的特效可能跟著消失）。〔自訂〕</summary>
        internal const double PandoraRevealAfterFlash = 0.1, CoreDespawnAfterFlash = 0.5;

        /// <summary>
        /// 潘多拉擺姿勢：臺詞 61 號「啊——！」時爆發（影片 01:34），33 號之前拔雙劍（影片 01:42）。
        /// 用 P5 招式的動作代替〔遊戲資料〕：3208＝mon_sp008（潘朵拉魔盒）、3206＝mon_sp006（雙劍技）；像不像是〔推論〕，待實測。
        /// </summary>
        internal const double PandoraBurstAt = 59.0, PandoraSwordsAt = 66.8;
        internal const uint PandoraBurstTimeline = 3208, PandoraSwordsTimeline = 3206;

        /// <summary>臺詞時間（影片換算）。〔推論〕</summary>
        internal const double Line55At = 12.3, Line56At = 24.5, Line57At = 30.0, Line58At = 43.0,
            Line59At = 47.0, Line60At = 51.0, Line61At = 59.0, Line33At = 69.0;

        // 繁中服分支（2026-12-15，使用者回報第一版鏡頭「很陽春」、拉近後只看到潘多拉的下半身）：改成分鏡表。
        // 遊戲鏡頭只能繞著本機角色的注視點轉，所以每個分鏡都是「從玩家背後、隔著玩家看對象的某個高度」，
        // 拉近用縮小視角（FoV）。
        // 對象的高度：第一版用模型的 GameObject.Height，實測首領都只有約 1 米（日誌 2026-12-15：希瓦·米特隆 0.98、縮放 3.50），
        // 不是畫面上的身高，鏡頭因此一直對著首領腳邊（使用者回報「一直看地板」）。改用縮放×模型高度（CameraSubjectHeight）。
        // 第三版先用 1.6 米（人的身高）當模型高度，使用者回報特寫「焦點全是潘多拉的腰」；改用遊戲資料 ModelChara 的模型高度（約 2.3 米）。
        // 以下分鏡依過場分析報告排，時間是影片換算的〔推論〕，距離、視角、高度比例是〔自訂〕。

        /// <summary>分鏡看的對象。</summary>
        internal const int CameraSubjectBossPair = 0, CameraSubjectUsurper = 1, CameraSubjectOracle = 2,
            CameraSubjectCenter = 3, CameraSubjectPandora = 4;

        /// <summary>開始控制鏡頭（全員擊倒之後；約 10.5～11.1 秒玩家被拉到南邊，鏡頭每幀照玩家當下的位置算，會跟著移動）與還原鏡頭的時間。〔自訂〕</summary>
        internal const double CameraStartAt = 9.8, CameraFinishAt = 76.6;

        /// <summary>
        /// 縮放 1 時的模型高度（米）。〔遊戲資料〕ModelChara 的 Unknown1：希瓦·米特隆（BNpcBase 17833 → ModelChara 4375，m0640）2.25455、
        /// 暗之巫女（17835 → 3057）2.3899、潘多拉（17839 → 4293，m0914）2.28399。這一欄是模型高度是〔推論〕：
        /// 換算潘多拉約 8 米，和使用者實測（瞄 4.8～5.2 米時特寫對到腰）相符。
        /// </summary>
        internal const float UsurperModelHeight = 2.25455f, OracleModelHeight = 2.3899f, PandoraModelHeight = 2.28399f;

        /// <summary>讀不到縮放時用的身高（米），等於縮放 3.5 的潘多拉。〔推論〕</summary>
        internal const float CameraDefaultHeight = 3.5f * PandoraModelHeight;

        /// <summary>場中（光球、光核）的參考高度（米）；分鏡用它的比例取高度。〔自訂，沿用第二版〕</summary>
        internal const float CameraCenterHeight = 8f;

        /// <summary>縮放 scale、模型高度 modelHeight 的對象在畫面上的身高（米）；縮放不合理時用 CameraDefaultHeight。</summary>
        internal static float CameraSubjectHeight(float scale, float modelHeight)
            => !float.IsNaN(scale) && scale >= 0.1f && scale <= 20f ? scale * modelHeight : CameraDefaultHeight;

        /// <summary>演出時放寬的鏡頭限制（只放寬，結束時還原）。〔自訂〕</summary>
        internal static readonly CameraLimits CameraLimits = new CameraLimits { MinFoV = 0.1f, MaxFoV = 1.0f, MinDistance = 1.0f, MaxDistance = 30f };

        /// <summary>
        /// 鏡頭跟著遊戲畫面每幀寫一次（CameraPump，繁中服分支 2026-12-15：原本每 1/30 秒輪詢，實際約 47 毫秒才一次，使用者回報幀率很低）；
        /// 對象位置每 CameraSubjectSeconds 讀一次（對象幾乎不動）；每 CameraReportSeconds 在日誌記一次仰角修正。〔自訂〕
        /// </summary>
        internal const double CameraSubjectSeconds = 0.1, CameraReportSeconds = 5;

        /// <summary>分鏡對象的數量（CameraSubjectBossPair～CameraSubjectPandora）。</summary>
        internal const int CameraSubjectCount = 5;

        /// <summary>P4→P5 分鏡表（零點同上）。括號裡是影片的時間。</summary>
        internal static readonly CameraCue[] P4ToP5Camera =
        {
            // 擊倒後看向兩位首領（00:45）
            Cue(9.9, 1.5, CameraSubjectBossPair, 0.35f, 6, 0.9f),
            // 希瓦·米特隆臉部特寫，說「你我將化為一體」（00:47）
            Cue(11.4, 1.6, CameraSubjectUsurper, 0.86f, 3, 0.22f),
            // 暗之巫女特寫（00:50）
            Cue(14.8, 0.6, CameraSubjectOracle, 0.84f, 3, 0.24f),
            // 兩位一起發光（00:51）
            Cue(15.8, 1.2, CameraSubjectBossPair, 0.5f, 4, 0.75f),
            // 俯瞰光球繞場（00:52～00:57）
            High(17.3, 0, CameraSubjectCenter, 1.1f, 8, 0.9f),
            High(17.6, 1.4, CameraSubjectCenter, 1.1f, 24, 1.0f),
            // 相撞、閃光，看著光核（00:57～01:09）
            Cue(22.3, 0.4, CameraSubjectCenter, 0.3f, 5, 0.6f),
            Cue(26.0, 4.0, CameraSubjectCenter, 0.3f, 4, 0.32f),
            // 潘多拉出現：腳 → 臉（01:10～01:14）
            Cue(34.8, 0, CameraSubjectPandora, 0.8f, 3, 0.2f),
            Cue(38.3, 0, CameraSubjectPandora, 0.72f, 3, 0.14f),
            Cue(39.3, 3.0, CameraSubjectPandora, 0.5f, 4, 0.8f),
            // 「這個樣子是？！」臉部特寫（01:18）
            Cue(42.8, 0, CameraSubjectPandora, 0.92f, 2, 0.2f),
            // 「琳，你在嗎？！」（01:22）
            Cue(46.8, 0.8, CameraSubjectPandora, 0.92f, 3, 0.17f),
            // 由上往下看潘多拉（01:25）
            High(50.3, 0, CameraSubjectPandora, 0.75f, 14, 0.85f),
            // 「蓋亞！」之後的掙扎（01:30～01:32）
            Cue(54.8, 0, CameraSubjectPandora, 0.6f, 2, 0.5f),
            Cue(56.5, 2.0, CameraSubjectPandora, 0.85f, 2, 0.3f),
            // 「啊——！」爆發，俯瞰拉遠（01:34～01:37）
            High(58.8, 0, CameraSubjectPandora, 1.1f, 12, 0.9f),
            High(59.3, 2.5, CameraSubjectPandora, 1.1f, 22, 1.0f),
            // 眼睛特寫（01:39～01:41）
            Cue(63.8, 0, CameraSubjectPandora, 0.9f, 1.8f, 0.16f),
            Cue(65.0, 1.5, CameraSubjectPandora, 0.9f, 1.8f, 0.13f),
            // 拔雙劍（01:42～01:44）
            Cue(66.8, 0, CameraSubjectPandora, 0.75f, 3, 0.3f),
            Cue(68.8, 0.8, CameraSubjectPandora, 0.6f, 3, 0.45f),
            // 「還沒完！」全身（01:46）
            Cue(70.8, 0, CameraSubjectPandora, 0.45f, 2, 0.85f),
            // 轉回原本的鏡頭，面向潘多拉（01:49～）
            new CameraCue { At = 74.0, Blend = 2.5, Subject = CameraSubjectPandora, HeightRatio = 0.5f, OriginalView = true },
        };

        private static CameraCue Cue(double at, double blend, int subject, float heightRatio, float distance, float fov)
            => new CameraCue { At = at, Blend = blend, Subject = subject, HeightRatio = heightRatio, Distance = distance, FoV = fov };

        private static CameraCue High(double at, double blend, int subject, float elevation, float distance, float fov)
            => new CameraCue { At = at, Blend = blend, Subject = subject, Elevation = elevation, Distance = distance, FoV = fov };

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
