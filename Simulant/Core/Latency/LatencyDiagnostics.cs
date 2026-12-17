namespace Simulant.Core.Latency
{
    /// <summary>
    /// 量不到網路來回時間時要寫的日誌（繁中服分支新增，2026-12-17）。
    /// 心跳或技能的數字有變化才再記一次，避免先掛機、後放技能時看不到技能的結果；最多記 <see cref="MaxReports"/> 次。
    /// </summary>
    internal sealed class LatencyDiagnostics
    {
        internal const int MaxReports = 10;

        private bool _waitingLogged;
        private int _reports;
        private (int, int, int, int, int) _last;

        /// <summary>這次要寫的訊息；不用寫時回傳 null。</summary>
        internal string Next(int received, int sent, RoundTripMatcher matcher)
        {
            if (received == 0 && sent == 0)
            {
                // 標題畫面、離線練習沒有伺服器封包。
                if (_waitingLogged)
                    return null;

                _waitingLogged = true;
                return "還沒有收到遊戲的封包，登入後會繼續量網路來回時間。";
            }

            var counts = (matcher.HeartbeatsSent, matcher.HeartbeatSamples, matcher.ActionsSent, matcher.ActionSamples, matcher.Discarded);
            if (_reports >= MaxReports || (_reports > 0 && counts.Equals(_last)))
                return null;

            _reports++;
            _last = counts;
            return $"還沒有量到網路來回時間，會繼續量：收到 {received} 個、送出 {sent} 個封包；" +
                $"心跳送出 {matcher.HeartbeatsSent}、配對 {matcher.HeartbeatSamples}；" +
                $"技能送出 {matcher.ActionsSent}、配對 {matcher.ActionSamples}；時間不合理而丟掉 {matcher.Discarded}。";
        }
    }
}
