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

        /// <summary>訴諸武力：對 MT 的死刑（讀條列顯示 4.7 秒）。〔BossMod：之後換 T〕</summary>
        訴諸武力 = 0xA00A,
        /// <summary>訴諸武力的第二下（打另一名坦克，3.17 秒後）。</summary>
        訴諸武力_第二下 = 0xA00B,
        /// <summary>分治法的讀條（讀條列顯示 7.2 秒）。</summary>
        分治法 = 0xA017,
        /// <summary>分治法：從首領朝被點名的人放的直線（寬 5、長 60），一個一個來。〔BossMod〕</summary>
        分治法_引導 = 0xA018,
        /// <summary>分治法：八條直線在原處重放一次（讀條列顯示 2.7 秒）。</summary>
        分治法_重放 = 0x7729,
        /// <summary>王土：全體傷害（讀條列顯示 4.7 秒）。</summary>
        王土 = 0xA04E,

        /// <summary>虛景切換（土）：全體傷害，場地變成土之虛景。</summary>
        虛景切換_土 = 0xA01A,
        /// <summary>土之律法的讀條（讀條列顯示 3.7 秒）。</summary>
        土之律法 = 0xA028,
        /// <summary>土之律法的塔（半徑 2，一人一座）。〔BossMod〕</summary>
        爆炸 = 0xA029,
        /// <summary>沒人踩的塔：半徑 30 的大爆炸。〔BossMod〕</summary>
        大爆炸 = 0xA02A,
        /// <summary>重力帝國的讀條（讀條列顯示 6.7 秒）。</summary>
        重力帝國 = 0xA02B,
        /// <summary>重力之柱：以被點名的人為中心、半徑 10 的大圈（讀條列顯示 7.7 秒）。〔BossMod〕</summary>
        重力之柱 = 0xA02C,
        /// <summary>重力射線：從首領朝連線的人放的扇形（長 50、張角 60 度）。〔BossMod〕</summary>
        重力射線 = 0xA02D,
        /// <summary>隕石衝擊：首領的動作。</summary>
        隕石衝擊 = 0xA02E,
        /// <summary>隕石落在平台上（半徑 4），留下岩石。〔BossMod〕</summary>
        隕石衝擊_平台 = 0xA02F,
        /// <summary>隕石落到平台外（只打被點名的人）。</summary>
        隕石衝擊_落下 = 0xA030,
        /// <summary>岩石被打碎。</summary>
        岩石碎裂 = 0xA032,
        /// <summary>重力炸裂的讀條（讀條列顯示 4.7 秒）：之後重力球分四波衝向岩石，要躲在岩石後面。</summary>
        重力炸裂 = 0xA033,
        /// <summary>重力球的衝擊（寬 3）。〔BossMod〕</summary>
        重力炸裂_衝擊 = 0xA034,

        /// <summary>終端發射的讀條（讀條列顯示 2.7 秒）：之後兩人一組連到場邊的四個實體。</summary>
        終端發射 = 0xA013,
        /// <summary>王法無情：從場邊實體橫越場地的直線（寬 12、長 100）。〔BossMod〕</summary>
        王法無情 = 0xA014,
        /// <summary>原子射線的讀條（讀條列顯示 2.7 秒）。</summary>
        原子射線 = 0xA015,
        /// <summary>原子射線：每個人身上半徑 16 的分散（讀條列顯示 5.7 秒）。〔BossMod〕</summary>
        原子射線_分散 = 0xA016,

        /// <summary>絕對君權的讀條（讀條列顯示 9.7 秒）。</summary>
        絕對君權 = 0xA041,
        /// <summary>絕對君權：首領開始連續全體傷害的動作。</summary>
        絕對君權_全體開始 = 0xA042,
        /// <summary>絕對君權：腳下的圓形（半徑 8，讀條列顯示 3.7 秒），四個一波。〔BossMod〕</summary>
        絕對君權_圓形 = 0xA043,
        /// <summary>絕對君權：連續全體傷害。</summary>
        絕對君權_全體 = 0xA044,
        /// <summary>絕對君權：擊退（往南 30 米，讀條列顯示 14.7 秒）。〔BossMod〕</summary>
        絕對君權_擊退 = 0xA045,
        /// <summary>絕對君權：DPS 身上的大圈（距離越近傷害越高）。</summary>
        絕對君權_大圈 = 0xA046,
        /// <summary>絕對君權：治療身上的分攤（半徑 6）。〔BossMod〕</summary>
        絕對君權_分攤 = 0xA047,
        /// <summary>絕對君權：每個人身上的雙人分攤（半徑 3，身邊要有人）。〔BossMod〕</summary>
        絕對君權_雙人 = 0xA048,
        /// <summary>永恆君權的讀條（讀條列顯示 9.7 秒）：轉二階段。</summary>
        永恆君權 = 0xA04A,
        /// <summary>永恆君權的全體傷害。</summary>
        永恆君權_全體 = 0xA04B,

        /// <summary>二階段首領出現的動作。</summary>
        二階段開始 = 0xA04D,
        /// <summary>二階段兩隻手的普攻。</summary>
        普攻_二階段 = 0xA009,
        /// <summary>激進切換的讀條（讀條列顯示 10.7 秒）：讀完場地變成左或右邊預告的平台。〔BossMod〕</summary>
        激進切換 = 0xA04F,
        /// <summary>激進切換：每個人身上半徑 5 的分散（讀條列顯示 9.7 秒）。〔BossMod〕</summary>
        激進切換_分散 = 0xA050,
        /// <summary>二階段的世界破碎：全體傷害，場地恢復原狀。</summary>
        世界破碎_二階段 = 0x7692,
        /// <summary>空間扭曲的讀條（讀條列顯示 3.7 秒）。</summary>
        空間扭曲 = 0xA052,
        /// <summary>空間扭曲：往南推進的地火第一下（半徑 6，讀條列顯示 4.7 秒）。〔BossMod〕</summary>
        空間扭曲_第一下 = 0xA053,
        /// <summary>空間扭曲：地火之後每 1.1 秒往南 8.5 米。</summary>
        空間扭曲_推進 = 0xA054,
        /// <summary>女王之手的讀條（讀條列顯示 4.7 秒）。</summary>
        女王之手 = 0xA055,
        /// <summary>女王之手：北半場（長 20、寬 40）。〔BossMod〕</summary>
        女王之手_半場 = 0xA056,
        /// <summary>女王之手：西南的坦克塔（半徑 4，讀條列顯示 5.9 秒）。〔BossMod〕</summary>
        女王之手_塔一 = 0xA057,
        /// <summary>女王之手：東南的坦克塔（讀條列顯示 8.6 秒）。</summary>
        女王之手_塔二 = 0x76D2,
        /// <summary>垂死的記憶：連續全體傷害。</summary>
        垂死的記憶 = 0xA059,
        垂死的記憶_最後 = 0x4E4A,
        /// <summary>放逐射線的讀條（讀條列顯示 4.7 秒）：之後連續的直線分攤（寬 10）。〔BossMod〕</summary>
        放逐射線 = 0xA05A,
        放逐射線_直線 = 0xA05B,
        放逐射線_最後 = 0xA05C,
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
        /// <summary>訴諸武力附加的打擊耐性降低（記錄檔中 4 秒）。再被第二下打到視為陣亡。</summary>
        打擊耐性降低 = 0xC3C,
        /// <summary>重力異常（浮空）。土之虛景踩進平台上的重力井時附加，參數 0x15E；再踩一次就移除。〔記錄檔；BossMod 也用它判斷浮空〕</summary>
        重力異常 = 0xEBA,
        /// <summary>和重力異常同時附加、同時移除，參數 0x21。〔記錄檔〕用途不明（推論：浮空的外觀）。</summary>
        重力異常_附帶1 = 0x9F8,
        /// <summary>和重力異常同時附加、同時移除。〔記錄檔〕用途不明。</summary>
        重力異常_附帶2 = 0xF65,
        /// <summary>重力固定：浮空或落地時附加約 1 秒。〔記錄檔〕推論：這段時間踩重力井不會再切換。</summary>
        重力固定 = 0x117B,
    }
}
