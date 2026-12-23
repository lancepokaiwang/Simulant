using System.Collections.Generic;

namespace Simulant.Core
{
    /// <summary>
    /// 繁中服常用打法的預設選項（繁中服分支新增）。
    /// 原作者各預設的預設值是國服打法；繁中服依使用者說明是「日野＋跡部王國改」，招募用語「單逆、自標、安區、Y字」。
    /// 這裡只列出能和原作者現有選項明確對上的項目，在使用者沒有選過（也沒有同副本共用的選擇）時套用，
    /// 不去改原作者檔案裡的預設值，合併上游時不會衝突。值的寫法與設定檔相同（列舉名稱或 True／False）。
    /// </summary>
    internal static class TcDefaults
    {
        private static readonly Dictionary<string, string> Values = new Dictionary<string, string>
        {
            ["FullFight.Gap"] = "Personal",
            ["GraspCombo.Pattern"] = "TwoAny",
            // P2：日野巨集（Lily Doll）。「單逆」是鑽石星塵日野打法原本的預設（另一個選項不勾）。
            ["P21钻石星尘.JpStyle"] = "True",
            ["P22镜中奇遇.JpStyle"] = "True",
            // 巨集：「就近或順時針移動到紅鏡」。
            ["P22镜中奇遇.RedAssignment"] = "Clockwise",
            ["P23光之失控.Strategy"] = "Jp",
            // P3：時間壓縮用跡部王國改（使用者確認）。
            ["P31时间压缩绝.Solution"] = "JP",
            // 巨集：「負責標點色：TH 組 D-1／DPS 組 B-3」（日野場標 D 西、1 東北），對應原作者的「東北至正西為 MT 組（日服）」。
            ["P32启示.Half"] = "NortheastToWest",
            // 攻略 PDF（ぬけまる的兩套解法，和日野巨集「TH 組／DPS 組各自 MTSTH1H2、D1D2D3D4」一致）：TH／DPS 換組＋Z 字站位。
            ["P32启示.Solution"] = "SingleTcZ",
            // 使用者說明（2026-12-13）：繁中服由 ST 引導至黑之舞。
            ["P32启示.BaitTank"] = "ST",
            // 使用者決定（2026-12-18）：至黑之舞的模擬引導坦克預設開無敵。程式裡的預設不勾，是為了讓沒有這個選項的舊重播檔照當時的行為。
            ["P32启示.DanceInvulnerable"] = "True",
            ["全程.P3DanceInvulnerable"] = "True",
            // P4：巨集「北：H1H2MTST／南：D1D2D3D4」，對應原作者標示日服的翻繩與方形換位。
            ["P41光与暗的龙诗.Solution"] = "RopeHTMR",
            ["P41光与暗的龙诗.SquareSwap"] = "Right",
            // 攻略 PDF（ぬけまる P4，2026-12-13）：「本冊跟影片，在隨機圓後換」；真夜舞蹈「雙坦接力方案」MT 最遠、ST 最近。
            // 兩項都是開打前要約定的事（「扇前調整」「一坦無敵雙吃」也有人用），全程裡仍可調，只在沒選過時套用。
            ["P41光与暗的龙诗.WaterSwap"] = "AfterSpiritTaker",
            ["P41光与暗的龙诗.TankBait"] = "MTThenST",
            ["全程.P4WaterSwap"] = "AfterSpiritTaker",
            ["全程.P4TankBait"] = "MTThenST",
            // 巨集：「紅冰／風優先度（西← H1 MT ST D1 D2 D3 D4 H2 →東）」，對應原作者的「H1 MT ST D1-4 H2（日服）」。
            // 「Y字」是原作者時間結晶原本的預設解法，不必另外設定。
            ["P42时间结晶.RedPriority"] = "23184567",
            // 巨集：「青 Debuff：attack me 巨集」，招募用語的「自標」。
            ["P42时间结晶.SelfMark"] = "True",
            // P5：攻略 PDF（ぬけまる P5，2026-12-13）：首塔前 DPS 四人先站安全側的塔。踩塔分配與星靈之劍順序就是原作者的預設，不必另外設定。
            ["P52复乐园.Wait"] = "SafeTower",
            ["全程.P5Wait"] = "SafeTower"
        };

        /// <summary>取得某個預設的某個選項在繁中服的預設值；沒有列出時為 null（沿用原作者的預設值）。</summary>
        internal static string Find(string presetTypeName, string propertyName)
            => presetTypeName != null && propertyName != null && Values.TryGetValue(presetTypeName + "." + propertyName, out var value)
                ? value : null;

        internal static IEnumerable<string> Keys => Values.Keys;
    }
}
