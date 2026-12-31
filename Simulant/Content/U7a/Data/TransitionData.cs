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
        //
        // 繁中服分支（2026-12-30，使用者要求轉場和遊戲內建的一樣）：整段演出改成播遊戲原生的動作，取代之前自製的光球、運鏡與補語音。
        // 〔遊戲資料〕三位首領各有一個 1950 格（65 秒）的動作，同時播就是整段轉場：
        //   潘多拉 show/mon_sp001（鏡頭軌、11 組特效、字幕、語音，650 格起淡入）、
        //   希瓦·米特隆 hide/mon_sp006（字幕、語音）、暗之巫女 hide/mon_sp001。
        // 以前只查 Cutscene 表就以為客戶端沒有這段，是錯的。
        // 〔記錄檔〕伺服器事件的順序與時間：使用者 2026-12-26 的兩次實戰，兩次相差不到 0.1 秒。
        // 兩位首領無法選中（網路行 34）在 0x9D28 之前 9.64 秒，以下都換算成這個零點。

        /// <summary>兩位首領原地隱去：暗之巫女 4576、希瓦·米特隆 4581。〔記錄檔〕0.09 秒。</summary>
        internal const double P4BossesHideAt = 0.09;
        internal const uint OracleHideTimeline = 4576, UsurperHideTimeline = 4581;

        /// <summary>隱去時移到場中兩側，面朝南。〔記錄檔〕3.30 秒。</summary>
        internal const double P4BossesPlacedAt = 3.30;
        internal static readonly Vector2 UsurperVisualPosition = new Vector2(94.5f, 100);
        internal static readonly Vector2 OracleVisualPosition = new Vector2(105.5f, 100);
        internal const float UsurperVisualHeading = 0;

        /// <summary>在兩側重新出現：暗之巫女 4564、希瓦·米特隆 7747。〔記錄檔〕3.53 秒。</summary>
        internal const double P4BossesReturnAt = 3.53;
        internal const uint OracleReturnTimeline = 4564, UsurperReturnTimeline = 7747;

        /// <summary>P5 的首領（潘多拉）提早在這時生成（隱藏）。〔記錄檔〕3.4 秒生成在場中；這裡先停在鏡頭後方（見 BehindCameraPosition）。</summary>
        internal const double PandoraSpawnAt = 3.4;

        /// <summary>希瓦·米特隆的臺詞（54 號）。〔記錄檔〕5.63 秒。</summary>
        internal const double UsurperLineAt = 5.63;

        /// <summary>希瓦·米特隆的演出招式 0x9D27（結束動作 mon_sp002）。〔FF Logs〕9 場中位數 8.744；〔記錄檔〕8.75。</summary>
        internal const double UsurperVisualAt = 8.74;

        /// <summary>演出招式 0x9D28（結束動作 alexthree_magnet_hikiyose），同一刻全員「擊倒」。〔FF Logs〕9 場中位數 9.636（9.594～9.657）。</summary>
        internal const double PullInAt = 9.64;
        internal static readonly Vector2 PullInPosition = new Vector2(100, 115);
        /// <summary>面朝北（π）。〔FF Logs〕facing −158。</summary>
        internal const float PullInHeading = (float)Math.PI;

        /// <summary>
        /// 原生演出開始：進入演出介面（導演事件 0x8000001A）。〔記錄檔〕10.76 秒。
        /// 三個動作也在這一刻播：ACT 不記這種封包，時間是〔推論〕，依據是潘多拉在 10.4～10.8 秒解除隱藏，
        /// 而且影片從介面消失到潘多拉的動作結束正好是動作的長度。
        /// </summary>
        internal const double SceneStartAt = 10.76;
        internal const uint PandoraSceneTimeline = 4561, UsurperSceneTimeline = 4578, OracleSceneTimeline = 4573;

        /// <summary>三個動作的長度（秒）。〔遊戲資料〕1950 格、每秒 30 格。</summary>
        internal const double SceneSeconds = 65;

        /// <summary>演出中的場地效果（時間、槽位、播放、保存）：北邊的水晶收起；白光時地板換成 P5。〔記錄檔〕</summary>
        internal static readonly (double At, uint Slot, ushort Play, ushort Save)[] SceneMapEffects =
        {
            (12.76, 0x2E, 0x8, 0x4),
            (32.79, 0x28, 0x8, 0x4), (32.79, 0x29, 0x4, 0x4), (32.79, 0x2F, 0x2, 0x1)
        };

        /// <summary>天氣換成 P5：ACT 不記天氣，和地板同一刻〔推論：那時畫面全白〕。</summary>
        internal const double SceneWeatherAt = 32.79;

        /// <summary>音樂停下（曲目 1），遮嘴後吉他響起時換成 P5 的音樂。〔記錄檔〕導演事件 0x80000001。</summary>
        internal const double SceneSilenceAt = 25.78, SceneMusicAt = 65.31;
        internal const ushort SilentBgm = 1;

        /// <summary>兩位舊首領隱藏、回收。〔記錄檔〕75.25 秒隱藏（動作還沒播完），約 1 秒後移除。</summary>
        internal const double P4BossesGoneAt = 75.25;

        /// <summary>退出演出介面（導演事件 0x8000001B）、全員的擊倒解除。〔記錄檔〕76.80 與 76.86；〔FF Logs〕擊倒 9 場中位數 76.853；潘朵拉 77.07 可以選中。</summary>
        internal const double SceneEndAt = 76.80;
        internal const double KnockdownEndsAt = SceneEndAt;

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

        /// <summary>
        /// 鏡頭後方的待命點：場中往南 300 米。潘多拉生成後在這裡等到演出開始（使用者曾在她出現前就看到她停在北邊）。
        /// 戰鬥中的鏡頭大多從南邊往北看〔自訂〕。
        /// </summary>
        internal static readonly Vector2 BehindCameraPosition = new Vector2(100, 400);

        // ── P1 樂園絕技 ──

        /// <summary>
        /// 樂園絕技結算後首領維持離場的動作：7740＝warp/warp_start_no_motion〔遊戲資料〕。
        /// 結算本身的結束動作是 hide/mon_sp005（跳起隱身），所以不在同一刻播 7737（warp_start），改在 2 秒後〔推論〕播這個不帶動作的版本。
        /// </summary>
        internal const ushort UtopianSkyVanishTimeline = 7740;
        internal const double UtopianSkyVanishDelay = 2.0;
    }
}
