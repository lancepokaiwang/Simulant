namespace Simulant.Content.U7a.Data
{
    // 繁中服分支（2026-12-23）：站位停留要涵蓋的判定時刻。預設與測試共用同一份數值，停留不會早於最後一次判定。

    /// <summary>P1 罪壤斷。時間從首領讀條起算；0 是首領自己，1～3 是分身。數值原本寫在 P13罪壤断，沒有改。</summary>
    internal static class FallOfFaithTiming
    {
        internal const double FirstCloneEntrance = 1.9, CloneInterval = 2.51;
        internal const double CloneAppear = 0.1, CloneTether = CloneAppear + 1.035, CloneCast = CloneTether + 0.055;
        internal const double CastDuration = 8.7, CastEffect = CastDuration + 0.3;
        /// <summary>讀條開始後：拘束、衝鋒、判定、雷線扇形。</summary>
        internal const double Lock = CastEffect + 0.58, Charge = Lock + 2.055, HitDelay = 1.37, Hit = Charge + HitDelay, Cones = Hit + 0.33;
        internal const float FettersDuration = 3.956f;

        /// <summary>第 3、4 條線兩側的站位都停到這時，要晚於最後一條線的雷線扇形（約 21.45 秒）。</summary>
        internal const double LastWaveHold = 21.6;

        internal static double CastAt(int wave) => wave == 0 ? 0 : FirstCloneEntrance + CloneInterval * (wave - 1) + CloneCast;
    }

    /// <summary>P3 時間壓縮的引導鐳射。數值原本寫在 P31时间压缩绝，沒有改。</summary>
    internal static class RelativityTiming
    {
        /// <summary>三次引導鐳射的判定。</summary>
        internal static readonly double[] LaserHits = { 26.94, 36.94, 47.90 };
        /// <summary>引導後的旋轉鐳射：第一段的延遲、間隔與段數。</summary>
        internal const double SpinDelay = 2.1, SpinInterval = 1.067;
        internal const int SpinSteps = 9;
        /// <summary>前兩輪引導後，下一次走位的延遲。</summary>
        internal const double NextMoveDelay = 2.05;
        /// <summary>回返的眩暈結束，也是最後一輪之後的下一次走位（破盾一擊集合）。</summary>
        internal const double StunEnds = 54.74;

        /// <summary>引導鐳射的位置停到何時：都不早於下一次走位，中間沒有空檔。</summary>
        internal static double HoldUntil(int round) => round == LaserHits.Length - 1 ? StunEnds : LaserHits[round] + NextMoveDelay + 0.15;
    }

    /// <summary>P3 啟示的地火。數值原本寫在 P32启示，沒有改。</summary>
    internal static class ApocalypseTiming
    {
        internal const int ExplosionCount = 6;
        internal static double ExplosionAt(int volley) => 26.013 + 2.006 * volley;

        /// <summary>
        /// 第二次分攤的站位停到第六輪地火（36.04 秒）爆炸後。原本停到 34.65 秒，
        /// 空檔站位會讓坦克走正北、近戰打身位時走進還沒爆炸的地火。
        /// </summary>
        internal const double SecondStackHold = 36.2;
    }
}
