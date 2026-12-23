namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰死刑的頭上標記編號（Lockon 表的列編號，繁中服分支新增）。
    /// 〔FF Logs〕9 場一致：讀條開始的同一刻，標記出現在讀條對象身上。
    /// </summary>
    internal static class HeadMarkerData
    {
        /// <summary>死刑標記。用於連鎖爆印銘刻（0x9CE8）與四劍斬（0x9CFF）。〔FF Logs〕</summary>
        internal const uint TankBuster = 218;

        /// <summary>黑色光環（0x9D62）的標記。〔FF Logs〕</summary>
        internal const uint BlackHalo = 259;

        /// <summary>
        /// 神聖射線的標記：掛在希瓦身上、指向被瞄準的人（27 行的對象是希瓦，參數是被瞄準的人）。
        /// 〔記錄檔〕使用者的 ACT 記錄檔三場（繁中服分支，2026-12-23）。
        /// </summary>
        internal const uint HolyRay = 0x20D;
    }
}
