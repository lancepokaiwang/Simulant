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
    }
}
