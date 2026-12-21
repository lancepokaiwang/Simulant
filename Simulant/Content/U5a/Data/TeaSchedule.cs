namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰各階段的起點與臺詞時間（繁中服分支新增，2026-12-16）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔的第 6 次開怪（開場到 P4 時間切的完整一場），時間以開怪（戰鬥開始）為零點。
    /// 各階段預設的時間軸以該階段的起點為零點；全程依這裡的起點把各階段串起來。
    /// </summary>
    internal static class TeaSchedule
    {
        /// <summary>P1（有生命活水）的零點：開怪。</summary>
        internal const double P1 = 0;
        /// <summary>極限分割（P1 轉場）的起點：巡航驅逐者喊話〔記錄檔〕64.31（聊天訊息），臺詞 24000 的 BattleTalk 在 65.6。</summary>
        internal const double LimitCut = 64.31;
        /// <summary>P2（殘暴正義號與巡航驅逐者）的零點：殘暴正義號的正義飛踢〔記錄檔〕96.78（同一刻換 P2 音樂 2D3）。</summary>
        internal const double P2 = 96.78;
        /// <summary>P3（至尊亞歷山大）的零點：時間停止開始讀條〔記錄檔〕278.63。</summary>
        internal const double P3 = 278.63;
        /// <summary>相對 P3 零點，時間停止的三位首領先行就位。全程的 P2、P3 共用同一批實體。</summary>
        internal const double TemporalBossEntry = -3.25;
        /// <summary>P4（完美亞歷山大）的零點：P4 音樂 2D6〔記錄檔〕581.68（P3→P4 的轉場音樂 2C9 在 578.65）。</summary>
        internal const double P4 = 581.68;
        /// <summary>記錄檔結束：P4 時間切（時間牢獄）讀完全滅〔記錄檔〕998.88。</summary>
        internal const double LogEnd = 998.88;

        // ── 臺詞〔記錄檔〕267 行（BattleTalk）的時間與 InstanceContentTextData 的列 ──
        // 說話者的 BNpcName：巡航驅逐者 9218、殘暴正義號 9216、至尊亞歷山大 9220、完美亞歷山大 9042、亞歷山大（倒數）5174。
        internal const uint LineCruiseChaserLimitCut = 24000;   // 65.6 「代號『摧毀者』！……開始殲滅！」
        internal const uint LineBruteJusticeP2 = 24001;          // 96.69「代號『殘暴正義號』！……降下正義的鐵錘！」
        internal const uint LineBruteJusticeFinalMode = 24002;   // 175.4「戰鬥系統……變更為最終審判模式！」
        internal const uint LineBruteJusticeVerdict = 24003;     // 227.96「下達了最終審判……經受試煉、證明清白吧！」
        internal const uint LineAlexanderPrimeP3 = 24005;        // 274.3 「我是亞歷山大……乃機械之神……」
        internal const uint LineAlexanderPrimeJudgment = 24006;  // 483.4 「神聖審判的時刻到來了……」
        /// <summary>神聖審判倒數「距神聖審判還有 10 秒」：24007 在 560.87；5、4、3、2、1 秒是 24008～24012，在 565.87～569.87。</summary>
        internal const uint LineCountdown10 = 24007;
        internal const uint LineAlexanderPrimeP4 = 24013;        // 587.7 「我乃機械之神，我將改良自身……」
        internal const uint LineBruteJusticeMerge = 24014;       // 596.3 「代號『殘暴正義號』！合神準備就緒！」
        internal const uint LineCruiseChaserMerge = 24015;       // 615.3 「代號『摧毀者』！合神準備就緒！」
        internal const uint LinePerfectAlexanderMerged = 24016;  // 629.8 「合神完畢……將引領你體驗最深的絕望……」
        internal const uint LinePerfectAlexanderFuture = 24017;  // 692.1 「差分機關最大功率運轉，『未來觀測』開始……」
        internal const uint LinePerfectAlexanderPrison = 24018;  // 938.6 「時空干涉限制解除，你會在『時間牢獄』中被永遠囚禁……」
        // 24004「下達了最終審判……以命贖罪吧！」記錄檔那一場沒有出現（〔推論〕是另一種審判結果的版本）。

        /// <summary>
        /// 對話框的顯示秒數（267 行 BattleTalk2 的毫秒數）。
        /// 繁中服分支（2026-12-19）：使用者回報神聖審判倒數 5、4、3、2、1 的對話框每個都顯示 4 秒。原本所有臺詞一律 4 秒。
        /// 〔記錄檔〕第 6 次的 267 行：倒數 5～1 秒（24008～24012，P3 +287.24～+291.20，每秒一句）各 1000 毫秒；
        /// 「還有 10 秒」（24007）和其他臺詞（24000～24003、24005、24006、24013～24018）都是 4000 毫秒。
        /// </summary>
        internal static float DialogueSeconds(uint row)
            => row >= LineCountdown10 + 1 && row <= LineCountdown10 + 5 ? 1f : 4f;
    }
}
