namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「光輪召喚」的資料（繁中服分支新增）。時間單位為秒，以光輪召喚開始讀條為零點。
    /// <para>來源代號：〔FFLogs〕公開記錄 RrMJFhDNnHYkVfL1 第 3 場；〔使用者〕使用者說明或確認的打法；
    /// 〔推論〕沒有資料、依印象或幾何關係推定；〔自訂〕為了讓模擬隊友站位而定的數值；〔未記錄〕當初沒有留下來源。</para>
    /// </summary>
    internal static class TurnOfHeavensData
    {
        // ── 時間 ──〔FFLogs〕（原始事件：雷燃爆 9.67 結算、光輪 10.08 開始讀條、火燃爆 16.0 擊退、連線 7.98、浮游拘束 18.63、分攤 22.01）
        /// <summary>光輪召喚讀條列顯示的秒數。</summary>
        internal const float CastDuration = 6.7f;
        /// <summary>雷直線開始讀條。</summary>
        internal const double LineCastAt = 0.0;
        /// <summary>直線讀條列顯示的秒數。</summary>
        internal const float LineCastDuration = 7.7f;
        // 繁中 ACT：火直線與擊退同時起讀，顯示的讀條不包含命中前的停頓。
        internal const double FireCastAt = 6.032;
        internal const float BlastburnCast = 9.7f;
        internal const float BurnoutCast = 9.4f;
        internal const float HaloCast = 7.7f;
        /// <summary>兩名玩家被連線（同時光輪出現）。</summary>
        internal const double TetherAt = 7.98;
        /// <summary>雷直線結算。</summary>
        internal const double LightningLineAt = 8.0;
        /// <summary>雷直線擴寬結算。</summary>
        internal const double BurnoutAt = LightningLineAt + 1.7;
        /// <summary>光輪開始讀爆炸。</summary>
        internal const double HaloCastAt = BurnoutAt + 0.4;
        /// <summary>火直線結算。</summary>
        internal const double FireLineAt = HaloCastAt + 3.9;
        /// <summary>火直線的擊退。</summary>
        internal const double KnockbackAt = FireLineAt + 2;
        /// <summary>光輪爆炸。</summary>
        internal const double HalosAt = KnockbackAt + 2.1;
        /// <summary>浮游拘束（被連線的人浮空）。</summary>
        internal const double FettersAt = 18.63;
        /// <summary>浮游拘束的持續時間。</summary>
        internal const float FettersDuration = 3.96f;
        /// <summary>連線四人分攤結算。</summary>
        internal const double StacksAt = HalosAt + 4;

        /// <summary>
        /// 六個分身各自進場、退場的時間（繁中服分支，2026-12-23）。零點是分身暴風破開始讀條（不是光輪召喚的讀條）。
        /// 索引：0 場中（暴風破）、1 西（雷直線）、2 北（火直線）、3 西南與 4 東南（連線）、5 北側讀光輪召喚的分身。
        /// 〔記錄檔〕使用者的 ACT 記錄檔：進場播 7747、退場播 7737。原本六個在零點一起出現、本體回來時一起消失。
        /// </summary>
        internal static readonly (double EnterAt, double LeaveAt)[] ImageTimes =
        {
            (-1.12, 10.41), (6.89, 20.10), (12.92, 26.10), (14.93, 31.80), (14.93, 31.80), (6.89, 17.43)
        };
        /// <summary>退場動作播多久後停到場外。〔推論〕</summary>
        internal const double ImageLeaveSeconds = 1.5;

        // ── 場地 ──
        /// <summary>光輪離場中的距離。〔推論〕</summary>
        internal const float HaloRadius = 15;
        /// <summary>火直線擊退的距離。〔未記錄〕</summary>
        internal const float KnockbackDistance = 15;
        /// <summary>
        /// 火在西側時哪些方位是火光輪：方位 0 為北，順時針遞增，北、西南、西、西北為火。火雷可能整組對調。〔使用者〕
        /// </summary>
        internal static readonly bool[] WestHalo = { true, false, false, false, false, true, true, true };

        // ── 站位 ──
        /// <summary>開場 MT 組在 A 點、ST 組在 C 點時離場中的距離；要在擴寬後的雷直線（半寬 10）之外。〔自訂〕</summary>
        internal const float WaymarkRadius = 12.5f;
        /// <summary>TH 與 DPS 兩條走道離東西中線的距離（TH 偏北、DPS 偏南）。〔自訂〕</summary>
        internal const float LaneOffset = 5.4f;
        /// <summary>等火直線時離南北中線的距離。〔自訂〕</summary>
        internal const float InnerWait = 8.5f;
        /// <summary>準備被擊退時離南北中線的距離。〔自訂〕</summary>
        internal const float KnockbackWait = 2.4f;
        /// <summary>擊退後走回來分攤時離南北中線的距離；南北各 5.4 時離擴大的光輪（半徑 10）約 10.8。〔自訂〕</summary>
        internal const float StackDistance = 5;
        /// <summary>
        /// 兩名被連線的人同組時誰留在原組：依 MT、ST、H1、H2、D1、D2、D3、D4 的順序，數字大的優先留下
        /// （H1 > H2 > ST > MT，D4 > D3 > D2 > D1）。〔使用者〕
        /// </summary>
        internal static readonly int[] Priority = { 0, 1, 3, 2, 0, 1, 2, 3 };
    }
}
