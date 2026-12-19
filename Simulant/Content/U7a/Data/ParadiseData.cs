namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P5-2 復樂園的站位數值（繁中服分支新增，2026-12-13）。不碰遊戲，可單元測試（Simulant.Tests/ParadiseDataTests）。
    /// 角度以首塔方向為 0°、正值是安全側（對面 180° 是一仇 MT）；距離是離場中的米數。
    /// </summary>
    internal static class ParadiseData
    {
        /// <summary>三座塔離場中的距離（同原作者 P52复乐园.TowerCenter）。</summary>
        internal const float TowerDistance = 7;
        /// <summary>安全側的塔的方向。</summary>
        internal const double SafeTowerDegrees = 120;

        /// <summary>
        /// 首塔判定前，最後要去危險側塔的那一組（預設 D1、D2）站哪裡。
        /// false：原作者，首塔與安全側塔中間（60°、8 米）。
        /// true：〔攻略〕ぬけまる P5 第 5、6 頁「D1、D2 四人先去 2 點（闇先 10 點）。站塔中央等」，和 D3、D4 一起站進安全側的塔；
        /// 〔自訂〕角度 116°（D3、D4 在 124°，各站塔的一半），距離 7.5 米（闇先「略靠外躲 ST 圓」，比塔中心外移 0.5 米）。
        /// </summary>
        internal static (double Degrees, float Radius) DangerPairWait(bool safeTower)
            => safeTower ? (116d, 7.5f) : (60d, 8f);

        /// <summary>
        /// 第一翼扇形往安全側的邊緣（以首塔為 0°）。扇形 225° 朝亮翼偏 67.5°（P52复乐园.CleaveHeading），
        /// 往暗翼那一側只比一仇多 112.5° − 67.5° = 45°；一仇預定站首塔對面 180°，邊緣就在 135°。
        /// </summary>
        internal const double FirstCleaveSafeEdgeDegrees = 180 - (225 / 2.0 - 67.5);

        /// <summary>
        /// 繁中服分支（2026-12-18）：最後留在安全側塔的那一組（預設 D3、D4）首塔判定前的站位。
        /// 原作者是 124°、7 米（塔中心靠扇形的一側），離扇形邊緣只有 11°：
        /// 〔記錄檔〕使用者的外掛日誌，MT 自認站首塔對面、實際偏 14.3°～16.4°（約 1.8 米），四次 P5 完整都掃死 D3、D4，
        /// 站 116° 的 D1、D2 都沒事。改到塔離扇形較遠的一側：〔自訂〕112°、7.5 米，邊距 23°，扣掉站位誤差 0.65 米（約 5°）還有 18°。
        /// 離塔中心 1.13 米，仍比原作者讓這一組後來踩同一座塔的位置（136°、7 米，離塔中心 1.95 米）靠近塔中心；
        /// 7.5 米讓它離闇先在王腳下引導近連線的 ST 比原作者的位置還遠。替身仍不會看 MT 的位置閃避，偏得更多一樣會掃到。
        /// </summary>
        internal static readonly (double Degrees, float Radius) SafePairWait = (112d, 7.5f);

        /// <summary>P52复乐园 首塔前等待點的站位誤差（米），和原作者相同。</summary>
        internal const float WaitTolerance = 0.65f;
    }
}
