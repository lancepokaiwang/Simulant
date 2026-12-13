namespace Simulant.Content.QueenEternalEx
{
    /// <summary>
    /// 極 永恆女王殲滅戰的技能編號（繁中服分支新增）。
    /// 編號與繁中譯名取自使用者提供的 ACT 記錄檔（2026-12-12，區域 1243）；範圍形狀參考 BossMod 的 Ex3Sphene 模組，標〔BossMod〕。
    /// </summary>
    internal enum ActionId : uint
    {
        /// <summary>一階段兩隻手的普攻（各打一名坦克，約每 3.04 秒）。</summary>
        普攻 = 0xA008,

        /// <summary>乙太稅的讀條（讀條列顯示 2.7 秒）。</summary>
        乙太稅 = 0xA00C,
        /// <summary>乙太稅的多段全體傷害（約每 1.07 秒一次）。</summary>
        乙太稅_全體 = 0xA00D,
        /// <summary>乙太稅的扇形：右側（首領的右手，西南）。〔BossMod：70 度扇形、長 100〕</summary>
        乙太稅_右 = 0xA00E,
        /// <summary>乙太稅的扇形：正前方（南）。</summary>
        乙太稅_中 = 0xA00F,
        /// <summary>乙太稅的扇形：左側（首領的左手，東南）。</summary>
        乙太稅_左 = 0xA010,
        /// <summary>俱是君恩：首領的動作（之後兩條直線分攤）。</summary>
        俱是君恩 = 0xA011,
        /// <summary>俱是君恩的直線分攤：從首領朝兩名治療（寬 8、長 60）。〔BossMod〕</summary>
        俱是君恩_直線 = 0xA012,

        /// <summary>虛景切換（風）：全體傷害，場地變成風之虛景。讀條列顯示 4.7 秒。</summary>
        虛景切換_風 = 0xA019,
        /// <summary>風之律法的讀條（讀條列顯示 3.7 秒）：之後兩名治療身上的四人分攤。</summary>
        風之律法 = 0xA023,
        /// <summary>風爆：以治療為中心、半徑 5 的四人分攤（讀條列顯示 4.7 秒）。〔BossMod〕</summary>
        風爆 = 0xA025,
        /// <summary>大旋風的持續範圍（半徑 5，約每 0.58 秒一次）。〔BossMod〕</summary>
        超勁風 = 0xA027,
        /// <summary>苦痛鎖鏈沒有拉斷時的傷害。〔BossMod：每秒一次並疊易傷〕</summary>
        苦痛鎖鏈 = 0xA026,
        /// <summary>風紋到期時的擊退（往東或往西 20 米）。〔BossMod〕</summary>
        風紋擊退 = 0xA024,

        /// <summary>合法武力（先打東半場、再打西半場）：讀條列顯示 7.7 秒，每段寬 30、長 60。〔BossMod〕</summary>
        合法武力_先東 = 0xA020,
        /// <summary>合法武力的第二段（西半場）。</summary>
        合法武力_後西 = 0xA021,
        /// <summary>合法武力（先打西半場、再打東半場）。</summary>
        合法武力_先西 = 0xA01E,
        /// <summary>合法武力的第二段（東半場）。</summary>
        合法武力_後東 = 0xA022,

        /// <summary>世界破碎：全體傷害，場地恢復原狀。讀條列顯示 4.7 秒。</summary>
        世界破碎 = 0xA01C,
    }

    /// <summary>狀態編號，取自同一份 ACT 記錄檔。</summary>
    internal enum StatusId : ushort
    {
        /// <summary>機制附帶的短時間易傷（約 1 秒）。</summary>
        魔法受傷加重 = 0xB7D,
        /// <summary>本模擬用作非致命失誤的處罰（做法同極 永恆黑暗）。</summary>
        受傷加重 = 0x6FD,
        /// <summary>東風紋：到期時往西擊退 20 米（記錄檔中 19 秒）。〔BossMod〕</summary>
        東風紋 = 0x105D,
        /// <summary>西風紋：到期時往東擊退 20 米。</summary>
        西風紋 = 0x105E,
        /// <summary>苦痛鎖鏈（記錄檔中 22 秒，拉斷就消失）。</summary>
        苦痛鎖鏈 = 0xE03,
    }
}
