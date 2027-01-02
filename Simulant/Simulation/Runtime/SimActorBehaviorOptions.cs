using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>假玩家的可选行为；每名角色持有自己的副本，不接管真实玩家。</summary>
    public sealed class SimActorBehaviorOptions
    {
        public bool AttackTarget { get; set; } = true;
        public double IdleRadius { get; set; } = 3;
        /// <summary>相对直达方向的初始偏角上限，单位为度。</summary>
        public double RouteAngleDegrees { get; set; } = 30;
        /// <summary>接近目标时间再完成站位；关闭时放弃滑步、贪刀与绕路，立即直达，紧急移动同理。</summary>
        public bool DelayArrival { get; set; } = true;
        /// <summary>
        /// 繁中服分支（2026-12-23）：NPC 空檔走位與身位的行為版本。不是使用者開關（internal，不進設定檔），
        /// 實機模擬一律開啟；重播依紀錄的 behavior 標頭設定，改版前的紀錄沿用舊的首領移動與減傷規則。
        /// </summary>
        internal bool UptimePositioning { get; set; } = true;

        /// <summary>繁中服分支（2026-12-23）：behavior 標頭有 uptime=1 才算開啟；舊紀錄沒有這一項。</summary>
        internal static bool ParseUptime(string behaviorHeader)
            => behaviorHeader != null && Array.IndexOf(behaviorHeader.Split(';'), "uptime=1") >= 0;

        /// <summary>
        /// 繁中服分支（2026-12-26）：絕伊甸 P4-1 光之束縛太近、太遠會拉斷。不是使用者開關，實機模擬一律開啟；
        /// 改版前的紀錄沒有這個判定（假隊友也常常站太近），重播時要關閉，否則會出現紀錄裡沒有的全滅。
        /// </summary>
        internal bool LightTetherRange { get; set; } = true;

        /// <summary>繁中服分支（2026-12-26）：behavior 標頭有 tether=1 才算開啟；舊紀錄沒有這一項。</summary>
        internal static bool ParseLightTether(string behaviorHeader)
            => behaviorHeader != null && Array.IndexOf(behaviorHeader.Split(';'), "tether=1") >= 0;

        /// <summary>繁中服分支（2026-12-26）：絕伊甸 P4 無盡頓悟檢查雙王血量差。用法同 <see cref="LightTetherRange"/>：改版前的紀錄沒有這個判定。</summary>
        internal bool MornAfahHpCheck { get; set; } = true;

        /// <summary>繁中服分支（2026-12-26）：behavior 標頭有 morn=1 才算開啟；舊紀錄沒有這一項。</summary>
        internal static bool ParseMornAfahHpCheck(string behaviorHeader)
            => behaviorHeader != null && Array.IndexOf(behaviorHeader.Split(';'), "morn=1") >= 0;

        /// <summary>
        /// 繁中服分支（2026-12-27）：絕伊甸 P5 光塵之劍每組地火各自抽哪一條向內打光。用法同 <see cref="LightTetherRange"/>：
        /// 改版前的紀錄固定由正向線向內打光，也沒有多抽這幾次亂數，重播時要關閉。
        /// </summary>
        internal bool RandomExaflareLight { get; set; } = true;

        /// <summary>繁中服分支（2026-12-27）：behavior 標頭有 exa=1 才算開啟；舊紀錄沒有這一項。</summary>
        internal static bool ParseRandomExaflareLight(string behaviorHeader)
            => behaviorHeader != null && Array.IndexOf(behaviorHeader.Split(';'), "exa=1") >= 0;

        /// <summary>
        /// 繁中服分支（2026-12-28）：衝刺也趕不到機制站位時再加快到剛好趕上（<see cref="CatchUpSpeed"/>）。只有阿卡狄亞零式登天鬥技場 重量級1~4 開啟：
        /// 模擬的隨機結果會排出跑不到的距離，隊友遲到會連帶害整隊失誤。比真人快，是〔自訂〕的取捨。
        /// </summary>
        internal bool CatchUp { get; set; }

        /// <summary>封包速度（每秒距離 × 10）：在 seconds 秒內跑完 distance，最低 78（衝刺），最高 140。</summary>
        internal static byte CatchUpSpeed(double distance, double seconds)
            => (byte)Math.Max(78, Math.Min(140, seconds <= 0 ? 140 : Math.Ceiling(distance / seconds * 10)));

        internal SimActorBehaviorOptions Copy()
        {
            if (double.IsNaN(IdleRadius) || double.IsInfinity(IdleRadius) || IdleRadius < 0 || IdleRadius > 3)
                throw new ArgumentOutOfRangeException(nameof(IdleRadius), "空閒走動半徑必須在 0 至 3 米之間。");

            if (double.IsNaN(RouteAngleDegrees) || double.IsInfinity(RouteAngleDegrees) || RouteAngleDegrees < 0 || RouteAngleDegrees > 90)
                throw new ArgumentOutOfRangeException(nameof(RouteAngleDegrees), "繞路角度範圍必須在 0 至 90 度之間。");

            return (SimActorBehaviorOptions)MemberwiseClone();
        }
    }
}
