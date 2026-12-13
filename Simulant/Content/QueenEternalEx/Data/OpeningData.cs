using System.Numerics;

namespace Simulant.Content.QueenEternalEx.Data
{
    /// <summary>
    /// 開場的乙太稅與風之虛景（繁中服分支新增）。時間以開怪為零點，取自使用者提供的 ACT 記錄檔（2026-12-12）的第二次通關；
    /// 第一次通關的時間只差 0.1 秒以內。位置是相對場地中心 (100, 100) 的偏移量，北為 −Y。
    /// </summary>
    internal static class OpeningData
    {
        // ── 乙太稅 ──
        internal const double AethertitheCastAt = 12.53;
        internal const float AethertitheCastShown = 2.7f;
        internal const double AethertitheEffectAt = 15.49;
        /// <summary>多段全體傷害：三段，各段第一下的時間與次數；每下間隔約 1.0745 秒。</summary>
        internal static readonly (double At, int Count)[] RaidwideBursts = { (16.29, 9), (29.71, 5), (38.88, 5) };
        internal const double RaidwideInterval = 1.0745;

        /// <summary>
        /// 三次扇形：場地效果（槽 0）出現 5.1 秒後放扇形。順序在兩次通關裡都是「中、右、左」。
        /// 右＝首領的右手（西南，朝向 −55 度），左＝東南（+55 度）。〔BossMod：70 度扇形、長 100〕
        /// </summary>
        internal static readonly (double SignAt, uint MapFlags, double ConeAt, ActionId Action, float HeadingDegrees)[] Cones =
        {
            (20.49, 0x08000100, 25.60, ActionId.乙太稅_中, 0),
            (29.66, 0x04000100, 34.76, ActionId.乙太稅_右, -55),
            (38.83, 0x10000100, 43.94, ActionId.乙太稅_左, 55),
        };
        internal const float ConeRadius = 100;
        internal const float ConeAngle = 70;
        /// <summary>乙太稅讀完時的場地效果，與三次扇形之後的收尾。〔記錄檔〕</summary>
        internal const uint StartMapFlags = 0x02000100;
        internal const double EndMapAt = 48.00;
        internal const uint EndMapFlags = 0x00080004;

        /// <summary>每次扇形之後首領的動作（俱是君恩），0.81 秒後兩條直線分攤打兩名治療。</summary>
        internal static readonly double[] RetributeAt = { 27.65, 36.82, 45.99 };
        internal const double RetributeHitDelay = 0.81;
        internal const float LineWidth = 8;
        internal const float LineLength = 60;

        /// <summary>
        /// 兩組的位置（記錄檔中各組圍在自己的治療旁邊）：MT 組（MT、H1、D1、D3）與 ST 組（ST、H2、D2、D4）。
        /// 中扇形時兩組分站西北與東北；右扇形（西南被打）時 MT 組到中間；左扇形（東南被打）時 ST 組到中間。
        /// </summary>
        internal static readonly Vector2 GroupWest = new Vector2(-11, -11);
        internal static readonly Vector2 GroupEast = new Vector2(10, -12);
        internal static readonly Vector2 GroupMiddleNorth = new Vector2(0, -8);
        internal static readonly Vector2 GroupMiddleSouth = new Vector2(0, -3);

        /// <summary>開場站位：坦克在首領前面，其他人在南邊一點。〔記錄檔：開怪後 5 秒〕</summary>
        internal static readonly Vector2[] OpeningPositions =
        {
            new Vector2(-2.3f, -0.5f), new Vector2(7.8f, 1.1f), new Vector2(-9, 2), new Vector2(1.3f, 2.7f),
            new Vector2(0, 1.6f), new Vector2(1, -1), new Vector2(-5, 3), new Vector2(0.6f, 1.2f),
        };

        // ── 風之虛景 ──
        internal const double WindCastAt = 54.26;
        internal const float WindCastShown = 4.7f;
        internal const double WindEffectAt = 59.23;
        internal const double WindArenaAt = 60.75;
        internal const double LawsOfWindCastAt = 64.42;
        internal const float LawsOfWindCastShown = 3.7f;
        internal const double AeroquellCastAt = 68.44;
        internal const float AeroquellCastShown = 4.7f;
        internal const double AeroquellAt = 73.40;
        internal const float AeroquellRadius = 5;
        /// <summary>兩組在斜通道上分攤的位置（記錄檔：都在西北－東南那條通道上）。</summary>
        internal static readonly Vector2 AeroquellWest = new Vector2(-5.5f, -11);
        internal static readonly Vector2 AeroquellEast = new Vector2(6, -3.5f);
        /// <summary>風紋（東或西，隨機）與大旋風出現的時間；風紋 19 秒後到期時擊退。</summary>
        internal const double WindStatusAt = 73.72;
        internal const float WindStatusSeconds = 19;
        internal const double TwisterSpawnAt = 73.72;
        /// <summary>大旋風第一下與最後一下（約每 0.58 秒一次），之後消失。〔記錄檔〕</summary>
        internal const double TwisterActiveAt = 78.77;
        internal const double TwisterTick = 0.58;
        internal const double TwisterRemoveAt = 103.28;
        internal const float TwisterRadius = 5;
        /// <summary>兩條斜通道的交叉點：分攤完大家先回到這裡等鎖鏈。〔記錄檔〕</summary>
        internal static readonly Vector2 Crossing = new Vector2(0, -7.5f);

        internal const double ChainMarkerAt = 74.34;
        internal const uint ChainMarker = 0x146;
        internal const double ChainAt = 79.35;
        internal const uint ChainTether = 0xA3;
        internal const float ChainSeconds = 22;
        /// <summary>鎖鏈要在 5 秒內拉斷，距離 25 米以上就斷。〔BossMod〕記錄檔中大約 3.1～3.6 秒拉斷。</summary>
        internal const double ChainLimit = 5;
        internal const float ChainBreakDistance = 25;

        internal const double LegitimateForceCastAt = 78.59;
        internal const float LegitimateForceCastShown = 7.7f;
        internal const double LegitimateForceFirstAt = 86.55;
        internal const double LegitimateForceSecondAt = 89.68;
        /// <summary>合法武力：以首領為起點往南的長方形（寬 30、長 60），中心線偏左或偏右 15 米。〔BossMod〕</summary>
        internal const float LegitimateForceWidth = 30;
        internal const float LegitimateForceLength = 60;

        internal const double KnockbackAt = 92.80;
        internal const float KnockbackDistance = 20;

        internal const double WorldShatterCastAt = 95.86;
        internal const float WorldShatterCastShown = 4.7f;
        internal const double WorldShatterAt = 100.82;
        internal const double NormalArenaAt = 102.34;
        internal const double EndAt = 104;

        /// <summary>
        /// 拉鎖鏈：坦克與治療去南平台，DPS 去北平台（記錄檔八場都是這樣；鎖鏈一定是一名坦克或治療連一名 DPS）。
        /// 南平台走西南那條通道，北平台走東北那條，避開分攤後留在西北－東南通道上的大旋風。
        /// </summary>
        internal static readonly Vector2 SouthLanding = new Vector2(-7, 1.5f);
        internal static readonly Vector2 NorthLanding = new Vector2(7, -16.5f);
        /// <summary>合法武力第一段時大家在西半邊，第二段時在東半邊（以「先東」為例；「先西」左右相反）。</summary>
        internal const float DodgeX = 5;
        internal const float SouthPlatformY = 2.5f;
        internal const float NorthPlatformY = -17.5f;
        /// <summary>擊退前站的 x：東風紋（往西推）站東邊，西風紋站西邊；推 20 米後還在平台上（平台半寬 12.5）。〔記錄檔〕</summary>
        internal const float KnockbackStandX = 10.5f;
    }
}
