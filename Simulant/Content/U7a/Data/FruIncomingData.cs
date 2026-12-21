// 這個檔案由 tools/fflogs/gen_fru_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-15，首領傷害 P1～P5），請不要手動修改數值。
// 來源〔FF Logs〕：招式傷害、護盾量、出血、練習者的治療量取 9 場絕 光暗未來殲滅戰通關紀錄；假隊友的計畫、血量上限取其中一場（日野打法，1117 秒通關）。
// 減傷表的原始值寫在產生器裡〔攻略〕，執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。
// 驗證：減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例，全場 95.8%（6603／6890）；P1 98.1%（1364／1391）、P2 92.5%（1199／1296）、P3 95.9%（1071／1117）、P4 95.7%（1441／1505）、P5 96.6%（1528／1581）。
// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4（那一場：暗騎、騎士、白魔、賢者、龍騎、奪魂、機工、黑魔）。時間：各階段零點起算的秒數（零點見開發說明 09〈階段表〉）。
using System.Collections.Generic;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U7a.Data
{
    /// <summary>絕 光暗未來殲滅戰 P1～P5 的首領傷害資料（繁中服分支新增）。型別見 FruIncomingTypes.cs。</summary>
    internal static class FruIncomingData
    {
        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>
        internal const uint RegenerationAbility = 1302;

        /// <summary>參考那一場八個位置的血量上限（P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。</summary>
        internal static readonly double[] MaxHp = { 236295, 233156, 145158, 143683, 163437, 162865, 161743, 146693 };

        /// <summary>
        /// 每一招（全場 P1～P5，含各階段的普攻與非首領來源）：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克），物理或魔法。
        /// 鍵＝遊戲技能編號；出血是紀錄的編號（BleedAbility）。依第一次出現的階段分組。
        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。
        /// </summary>
        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>
        {
            [40116] = new IncomingAbility(0.6695, 0.2653, DamageKind.Physical), // 普攻：樣本 非坦克 2、坦克 70
            [40124] = new IncomingAbility(0.2839, 0.1180, DamageKind.Magical), // 爆炸：樣本 非坦克 4、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40125] = new IncomingAbility(0.2797, 0.1162, DamageKind.Magical), // 爆炸：樣本 非坦克 10、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40126] = new IncomingAbility(0.2846, 0.1183, DamageKind.Magical), // 爆炸：樣本 非坦克 6、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40135] = new IncomingAbility(0.2839, 0.1180, DamageKind.Magical), // 爆炸：樣本 非坦克 4、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40142] = new IncomingAbility(0.7650, 0.3205, DamageKind.Magical, ignoresBossMitigation: true), // 罪火：樣本 非坦克 14、坦克 3
            [40143] = new IncomingAbility(0.7743, 0.3208, DamageKind.Magical, ignoresBossMitigation: true), // 弓形衝波：樣本 非坦克 35、坦克 15
            [40145] = new IncomingAbility(0.6014, 0.2299, DamageKind.Physical), // 暴風破：樣本 非坦克 70、坦克 23
            [40147] = new IncomingAbility(0.5757, 0.2438, DamageKind.Magical), // 罪煙：樣本 非坦克 60、坦克 20
            [40149] = new IncomingAbility(0.5946, 0.2489, DamageKind.Magical), // 罪火：樣本 非坦克 39、坦克 10
            [40156] = new IncomingAbility(0.7576, 0.3247, DamageKind.Magical, ignoresBossMitigation: true), // 罪烈焰：樣本 非坦克 59、坦克 17
            [40159] = new IncomingAbility(0.7762, 0.3121, DamageKind.Magical), // 罪雷：樣本 非坦克 18、坦克 6；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40160] = new IncomingAbility(0.7626, 0.3223, DamageKind.Magical), // 罪雷：樣本 非坦克 36、坦克 12；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40167] = new IncomingAbility(0.7614, 0.3229, DamageKind.Magical), // 罪煙：樣本 非坦克 54、坦克 16
            [40168] = new IncomingAbility(6.9108, 2.8718, DamageKind.Magical), // 連鎖爆印銘刻：樣本 非坦克 0、坦克 10；非坦克〔推論〕＝坦克 × 2.406
            [40169] = new IncomingAbility(2.8501, 1.1844, DamageKind.Magical), // 爆印：樣本 非坦克 0、坦克 30；非坦克〔推論〕＝坦克 × 2.406
            [40170] = new IncomingAbility(0.9034, 0.3951, DamageKind.Magical), // 光焰圓光：樣本 非坦克 73、坦克 12
            [1002951] = new IncomingAbility(0.5551, 0.2357, DamageKind.Magical), // 出血：樣本 非坦克 524、坦克 139
            // P2（冰巫女）
            [40176] = new IncomingAbility(0.6312, 0.2623, DamageKind.Physical), // 普攻（P2）：樣本 非坦克 0、坦克 136；非坦克〔推論〕＝坦克 × 2.406
            [40188] = new IncomingAbility(0.7683, 0.3234, DamageKind.Magical), // 光之海嘯（失控扇形）：樣本 非坦克 54、坦克 17
            [40191] = new IncomingAbility(5.4895, 2.2812, DamageKind.Magical), // 四劍斬第一擊：樣本 非坦克 0、坦克 7；非坦克〔推論〕＝坦克 × 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40192] = new IncomingAbility(10.3907, 4.3179, DamageKind.Physical), // 四劍斬第二擊：樣本 非坦克 0、坦克 7；非坦克〔推論〕＝坦克 × 2.406
            [40197] = new IncomingAbility(1.2160, 0.5238, DamageKind.Magical), // 鑽石星塵：樣本 非坦克 54、坦克 17
            [40199] = new IncomingAbility(0.7519, 0.3104, DamageKind.Magical, ignoresBossMitigation: true), // 冰石：樣本 非坦克 30、坦克 4
            [40206] = new IncomingAbility(0.7624, 0.3209, DamageKind.Magical), // 光之海嘯（扇形）：樣本 非坦克 130、坦克 41
            [40207] = new IncomingAbility(0.1921, 0.0798, DamageKind.Magical, ignoresBossMitigation: true), // 天降一擊：樣本 非坦克 14、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.406
            [40209] = new IncomingAbility(0.4345, 0.1867, DamageKind.Magical), // 罪神聖（分攤）：樣本 非坦克 190、坦克 51
            [40211] = new IncomingAbility(1.1842, 0.4996, DamageKind.Magical), // 神聖射線（結算）：樣本 非坦克 54、坦克 17
            [40212] = new IncomingAbility(1.2342, 0.5125, DamageKind.Magical), // 光之失控：樣本 非坦克 54、坦克 17
            [40213] = new IncomingAbility(0.2880, 0.1227, DamageKind.Magical), // 侵蝕光：樣本 非坦克 58、坦克 12
            [40217] = new IncomingAbility(0.7716, 0.3334, DamageKind.Magical), // 光爆：樣本 非坦克 54、坦克 18
            [40218] = new IncomingAbility(0.1420, 0.0617, DamageKind.Magical), // 光流侵蝕：樣本 非坦克 24、坦克 8
            [40222] = new IncomingAbility(0.5756, 0.2434, DamageKind.Magical), // 強放逐（分攤）：樣本 非坦克 54、坦克 16
            [40223] = new IncomingAbility(0.5679, 0.2369, DamageKind.Magical), // 分裂強放逐：樣本 非坦克 53、坦克 15
            [40257] = new IncomingAbility(0.2799, 0.1220, DamageKind.Magical), // Hiemal Ray：樣本 非坦克 23、坦克 26；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40333] = new IncomingAbility(1.2287, 0.5292, DamageKind.Magical), // 絕對零度：樣本 非坦克 53、坦克 15
            // P3（暗之巫女）
            [40182] = new IncomingAbility(7.9262, 3.2938, DamageKind.Physical), // 至黑之舞（死刑）：樣本 非坦克 0、坦克 7；非坦克〔推論〕＝坦克 × 2.406
            [40183] = new IncomingAbility(0.0994, 0.0418, DamageKind.Magical), // 至黑之舞（跳躍）：樣本 非坦克 41、坦克 13
            [40226] = new IncomingAbility(1.0958, 0.4588, DamageKind.Magical), // 融合：樣本 非坦克 54、坦克 18
            [40235] = new IncomingAbility(0.7644, 0.3317, DamageKind.Magical), // 罪熔毀（初始）：樣本 非坦克 50、坦克 15
            [40264] = new IncomingAbility(0.6221, 0.2585, DamageKind.Magical), // 普攻（P3）：樣本 非坦克 0、坦克 78；非坦克〔推論〕＝坦克 × 2.406
            [40266] = new IncomingAbility(1.2100, 0.5266, DamageKind.Magical), // 時間壓縮·絕：樣本 非坦克 54、坦克 16
            [40271] = new IncomingAbility(0.4812, 0.2037, DamageKind.Magical), // 黑暗狂水（分攤）：樣本 非坦克 258、坦克 69
            [40274] = new IncomingAbility(0.4821, 0.2026, DamageKind.Magical), // 暗炎噴發（結算）：樣本 非坦克 74、坦克 13；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40276] = new IncomingAbility(0.9598, 0.3982, DamageKind.Magical), // 黑暗爆炎：樣本 非坦克 43、坦克 9
            [40277] = new IncomingAbility(0.6642, 0.3236, DamageKind.Magical), // 黑暗神聖：樣本 非坦克 128、坦克 35
            [40282] = new IncomingAbility(0.9970, 0.4222, DamageKind.Magical), // 脈衝星震波：樣本 非坦克 107、坦克 33
            [40287] = new IncomingAbility(0.7606, 0.3209, DamageKind.Magical), // 破盾一擊（結算）：樣本 非坦克 54、坦克 17
            [40289] = new IncomingAbility(0.4783, 0.1782, DamageKind.Physical), // 碎靈一擊（結算）：樣本 非坦克 12、坦克 8
            [40290] = new IncomingAbility(6.1806, 2.5684, DamageKind.Physical), // 黑色光環：樣本 非坦克 0、坦克 9；非坦克〔推論〕＝坦克 × 2.406
            [40335] = new IncomingAbility(1.2083, 0.5227, DamageKind.Magical), // 記憶終結（全體）：樣本 非坦克 53、坦克 15
            // P4（冰巫女與暗之巫女）
            [40174] = new IncomingAbility(0.3820, 0.1618, DamageKind.Magical, ignoresBossMitigation: true), // 忘卻的此岸：樣本 非坦克 177、坦克 49
            [40177] = new IncomingAbility(0.6322, 0.2627, DamageKind.Magical), // 普攻（P4）：樣本 非坦克 0、坦克 32；非坦克〔推論〕＝坦克 × 2.406
            [40178] = new IncomingAbility(0.6092, 0.2532, DamageKind.Magical, ignoresBossMitigation: true), // 普攻（P4 巨龍）：樣本 非坦克 0、坦克 31；非坦克〔推論〕＝坦克 × 2.406
            [40190] = new IncomingAbility(0.7715, 0.3265, DamageKind.Magical), // 光之波動（引導）：樣本 非坦克 27、坦克 9
            [40239] = new IncomingAbility(1.2204, 0.5183, DamageKind.Magical), // 光與暗的龍詩（光）：樣本 非坦克 54、坦克 18
            [40241] = new IncomingAbility(0.6699, 0.2836, DamageKind.Magical), // 聖龍吐息：樣本 非坦克 28、坦克 5；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40248] = new IncomingAbility(0.2519, 0.7302, DamageKind.Magical, tankWithParty: 0.1040), // 死亡輪迴（光結算）：樣本 非坦克 128、坦克 60；坦克單獨吃 42 筆（兩位坦克一起吃時 × 人數）、和隊員一起吃 18 筆（0.1040）分開算
            [40250] = new IncomingAbility(1.1426, 0.4896, DamageKind.Magical), // 無盡頓悟（光結算）：樣本 非坦克 107、坦克 34
            [40280] = new IncomingAbility(0.1650, 0.0701, DamageKind.Magical), // 黑暗暴風：樣本 非坦克 23、坦克 8；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40281] = new IncomingAbility(0.1284, 0.0539, DamageKind.Magical), // 寂滅：樣本 非坦克 121、坦克 34；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40284] = new IncomingAbility(2.7953, 1.1616, DamageKind.Magical), // 真夜舞蹈（最遠）：樣本 非坦克 0、坦克 8；非坦克〔推論〕＝坦克 × 2.406；物理或魔法〔推論〕：沒有能分辨的樣本，用魔法
            [40285] = new IncomingAbility(2.9257, 1.2158, DamageKind.Physical), // 真夜舞蹈（最近）：樣本 非坦克 0、坦克 6；坦克〔FF Logs〕＝通關排行 96 場裡換手吃第二下（沒有受傷加重）的中位數，九場紀錄都帶著受傷加重不能用；非坦克〔推論〕＝坦克 × 2.406
            [40298] = new IncomingAbility(1.2130, 0.5103, DamageKind.Magical), // 時間結晶（暗）：樣本 非坦克 54、坦克 18
            [40303] = new IncomingAbility(0.2520, 0.7251, DamageKind.Magical, tankWithParty: 0.1010), // 死亡輪迴（暗結算）：樣本 非坦克 191、坦克 38；坦克單獨吃 25 筆（兩位坦克一起吃時 × 人數）、和隊員一起吃 13 筆（0.1010）分開算
            [40332] = new IncomingAbility(0.4264, 0.8054, DamageKind.Magical), // 神聖之翼（擊退）：樣本 非坦克 38、坦克 12
            // P5（潘多拉）
            [39879] = new IncomingAbility(4.8176, 2.0020, DamageKind.Magical), // 光與暗的孤翼（遠連線）：樣本 非坦克 0、坦克 10；非坦克〔推論〕＝坦克 × 2.406
            [39880] = new IncomingAbility(4.8188, 2.0025, DamageKind.Magical), // 光與暗的孤翼（近連線）：樣本 非坦克 0、坦克 12；非坦克〔推論〕＝坦克 × 2.406
            [40115] = new IncomingAbility(0.6309, 0.2622, DamageKind.Physical), // 普攻（P5 結算）：樣本 非坦克 0、坦克 397；非坦克〔推論〕＝坦克 × 2.406
            [40306] = new IncomingAbility(1.2017, 0.4903, DamageKind.Physical), // 光塵之劍：樣本 非坦克 162、坦克 52
            [40311] = new IncomingAbility(1.2190, 0.5111, DamageKind.Magical), // 死亡輪迴（分攤1）：樣本 非坦克 70、坦克 26
            [40312] = new IncomingAbility(1.2173, 0.5156, DamageKind.Magical), // 死亡輪迴（分攤2）：樣本 非坦克 81、坦克 26
            [40314] = new IncomingAbility(4.8089, 1.9984, DamageKind.Physical), // 光與暗的孤翼（光扇形）：樣本 非坦克 0、坦克 13；非坦克〔推論〕＝坦克 × 2.406
            [40315] = new IncomingAbility(4.8542, 2.0172, DamageKind.Physical), // 光與暗的孤翼（暗扇形）：樣本 非坦克 0、坦克 13；非坦克〔推論〕＝坦克 × 2.406
            [40317] = new IncomingAbility(0.7236, 0.3070, DamageKind.Magical), // 光之波濤（直線）：樣本 非坦克 207、坦克 60
            [40318] = new IncomingAbility(0.7292, 0.3054, DamageKind.Magical), // 暗之波濤（直線）：樣本 非坦克 208、坦克 63
            [40320] = new IncomingAbility(0.2868, 0.1252, DamageKind.Magical), // 爆炸（塔）：樣本 非坦克 108、坦克 1
            [40326] = new IncomingAbility(4.9276, 2.1045, DamageKind.Magical), // 潘多拉魔盒：樣本 非坦克 54、坦克 18
        };

        /// <summary>減傷表：狀態編號 → 物理、魔法減傷（0.10＝10%）。數值照技能說明〔攻略〕，例外寫在各行的註解。</summary>
        internal static readonly Dictionary<ushort, MitigationEntry> Mitigations = new Dictionary<ushort, MitigationEntry>
        {
            [1191] = new MitigationEntry(0.20, 0.20), // 鐵壁〔攻略〕
            [1193] = new MitigationEntry(0.10, 0.10, onSource: true), // 雪仇〔攻略〕
            [1195] = new MitigationEntry(0.10, 0.05, onSource: true), // 牽制〔攻略〕
            [1203] = new MitigationEntry(0.05, 0.10, onSource: true), // 昏亂〔攻略〕
            [82] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.Invulnerable), // 神聖領域〔攻略〕
            [3829] = new MitigationEntry(0.40, 0.40), // 極致防禦〔攻略〕
            [2674] = new MitigationEntry(0.15, 0.15), // 聖盾陣〔攻略〕
            [2675] = new MitigationEntry(0.15, 0.15), // 騎士的堅守〔推論〕自己的聖盾陣給 15%；騎士用干預給別人時紀錄比較像 10%，表裡只能有一個值，用 15%（對被保護的人有利）
            [1174] = new MitigationEntry(0.10, 0.10), // 干預〔推論〕騎士自己開著鐵壁或極致防禦時紀錄比較像 20%，表裡用基本的 10%
            [1176] = new MitigationEntry(0.15, 0.15), // 武裝戍衛（範圍內隊員）〔攻略〕
            [409] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 死鬥〔攻略〕
            [3832] = new MitigationEntry(0.40, 0.40), // 戮罪〔攻略〕
            [2678] = new MitigationEntry(0.10, 0.10), // 原初的血氣〔攻略〕
            [2679] = new MitigationEntry(0.10, 0.10), // 原初的血潮〔攻略〕
            [1858] = new MitigationEntry(0.10, 0.10), // 原初的勇猛（對象）〔攻略〕
            [3835] = new MitigationEntry(0.40, 0.40), // 暗影衛〔攻略〕
            [746] = new MitigationEntry(0.10, 0.20), // 棄明投暗〔FF Logs〕物理 10%：原本只算魔法時，普攻（物理）有這個狀態的樣本都剛好差一個 0.9，改成 10% 後相符
            [2682] = new MitigationEntry(0.10, 0.10), // 獻奉〔攻略〕
            [1894] = new MitigationEntry(0.05, 0.10), // 暗黑布道〔FF Logs〕物理 5%：原本只算魔法時，普攻（物理）有這個狀態的樣本都剛好差一個 0.95，改成 5% 後相符
            [810] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 行屍走肉〔攻略〕
            [811] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 死而不僵〔攻略〕
            [3255] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 出死入生〔攻略〕
            [1836] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.Invulnerable), // 超火流星〔攻略〕
            [3838] = new MitigationEntry(0.40, 0.40), // 大星雲〔攻略〕
            [1832] = new MitigationEntry(0.10, 0.10), // 偽裝〔攻略〕
            [1839] = new MitigationEntry(0.05, 0.10), // 光之心〔FF Logs〕物理 5%：原本只算魔法時，普攻（物理）有這個狀態的樣本差一個 0.95，改成 5% 後相符
            [2683] = new MitigationEntry(0.15, 0.15), // 剛玉之心〔攻略〕
            [2684] = new MitigationEntry(0.15, 0.15), // 剛玉之清〔攻略〕
            [1873] = new MitigationEntry(0.10, 0.10), // 節制〔攻略〕
            [2708] = new MitigationEntry(0.15, 0.15), // 水流幕〔攻略〕
            [1219] = new MitigationEntry(0.10, 0.10), // 全大赦（告解）〔FF Logs〕7.x 全大赦附帶的減傷；九場裡有一場（10 筆）不符，其餘相符
            [299] = new MitigationEntry(0.10, 0.10), // 野戰治療陣〔攻略〕
            [2711] = new MitigationEntry(0.10, 0.10), // 疾風怒濤之計（減傷的狀態，2712 是加速）〔FF Logs〕紀錄裡有 10% 減傷的是 2711（Desperate Measures），2712（Expedience）是加速
            [317] = new MitigationEntry(0.00, 0.05), // 異想的幻光〔FF Logs〕紀錄驗證魔法 5%
            [1875] = new MitigationEntry(0.00, 0.05), // 熾天的幻光（熾天使）〔FF Logs〕熾天使的幻光，紀錄驗證魔法 5%
            [849] = new MitigationEntry(0.10, 0.10), // 命運之輪〔攻略〕
            [2717] = new MitigationEntry(0.10, 0.10), // 擢升〔攻略〕
            [3890] = new MitigationEntry(0.10, 0.10), // 世界樹之幹〔攻略〕
            [3896] = new MitigationEntry(0.10, 0.10), // 太陽星座〔攻略〕
            [2618] = new MitigationEntry(0.10, 0.10), // 堅角清汁〔攻略〕
            [2619] = new MitigationEntry(0.10, 0.10), // 寄生清汁〔攻略〕
            [3003] = new MitigationEntry(0.10, 0.10), // 整體論〔攻略〕
            [1951] = new MitigationEntry(0.15, 0.15), // 策動〔攻略〕
            [1934] = new MitigationEntry(0.15, 0.15), // 行吟〔攻略〕
            [1826] = new MitigationEntry(0.15, 0.15), // 防守之桑巴〔攻略〕
            [860] = new MitigationEntry(0.10, 0.10, onSource: true), // 武裝解除〔攻略〕
            [3853] = new MitigationEntry(0.10, 0.10), // 天眼通〔攻略〕
            [1179] = new MitigationEntry(0.20, 0.20), // 金剛極意〔FF Logs〕武僧的金剛極意，紀錄驗證 20%
            [194] = new MitigationEntry(0.20, 0.20), // 盾牆〔攻略〕
            [195] = new MitigationEntry(0.40, 0.40), // 鋼鐵意志〔攻略〕
            [196] = new MitigationEntry(0.80, 0.80), // 終極堡壘〔攻略〕
            [863] = new MitigationEntry(0.80, 0.80), // 大地神的抒情戀歌〔攻略〕
            [864] = new MitigationEntry(0.80, 0.80), // 暗黑之力〔攻略〕
            [1931] = new MitigationEntry(0.80, 0.80), // 援護之魂〔攻略〕
            [2707] = new MitigationEntry(0.00, 0.10), // 抗死〔攻略〕
            [4162] = new MitigationEntry(-1.00, 0.00), // 物理易傷（P2 四劍斬第一擊給坦克，15 秒）〔FF Logs〕易傷：物理樣本 8 筆（倍率 ÷ 不算易傷的預測，中位數 2.000），魔法樣本 0 筆（沒有，當作不影響〔推論〕）
            [2940] = new MitigationEntry(-1.84, 0.00), // 物理易傷〔FF Logs〕易傷：物理樣本 9 筆（倍率 ÷ 不算易傷的預測，中位數 2.840），魔法樣本 21 筆（中位數 0.997）
        };

        /// <summary>
        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：9 場紀錄（全場）裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。
        /// 給練習者自己開的盾、和計畫裡沒有實際大小（Statuses 的 Shield 為 0）的盾用。
        /// 執行時用 ShieldSize[狀態] × HpScale(目標)，HpScale＝目標的血量上限 ÷ MaxHp[目標位置]。
        /// </summary>
        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>
        {
            [168] = 44314, // 魔罩，用完 5 次／全部 5 次（最大 44314）
            [297] = 25340, // 鼓舞，用完 2092 次／全部 2418 次（最大 73881）
            [488] = 32248, // 殘影，用完 4 次／全部 5 次（最大 32390）
            [1178] = 57482, // 至黑之夜，用完 95 次／全部 109 次（最大 64307）
            [1218] = 30967, // 神祝禱，用完 34 次／全部 35 次（最大 39018）
            [1362] = 23311, // 聖光幕簾，用完 563 次／全部 609 次（最大 23436）
            [1457] = 24080, // 擺脫，用完 53 次／全部 55 次（最大 43050）
            [1889] = 25104, // 天星交錯，用完 98 次／全部 103 次（最大 57704）
            [1898] = 8661, // 殘暴彈，用完 72 次／全部 84 次（最大 15527）
            [1917] = 13217, // 狀態 1917，用完 698 次／全部 799 次（最大 27031）
            [1918] = 58209, // 激勵，用完 60 次／全部 66 次（最大 72608）
            [1921] = 23958, // 中間學派，用完 443 次／全部 491 次（最大 49637）
            [2597] = 16286, // 神秘紋，用完 17 次／全部 19 次（最大 16286）
            [2607] = 38086, // 均衡診斷，用完 11 次／全部 11 次（最大 65444）
            [2608] = 64420, // 狀態 2608，用完 4 次／全部 4 次（最大 65444）
            [2609] = 22500, // 均衡預後，用完 378 次／全部 461 次（最大 53611）
            [2642] = 48140, // 狀態 2642，用完 0 次／全部 3 次（最大 72210）
            [2643] = 60780, // 狀態 2643，用完 13 次／全部 32 次（最大 66860）
            [2680] = 20716, // 狀態 2680，用完 19 次／全部 19 次（最大 24859）
            [2697] = 8026, // 即興表演結束，用完 111 次／全部 115 次（最大 23319）
            [2702] = 29326, // 守護之光，用完 17 次／全部 17 次（最大 29326）
            [3365] = 18996, // 狀態 3365，用完 48 次／全部 56 次（最大 30860）
            [3686] = 28872, // 坦培拉塗層，用完 6 次／全部 8 次（最大 29326）
            [3687] = 16053, // 油性坦培拉塗層，用完 117 次／全部 143 次（最大 23021）
            [3830] = 52258, // 狀態 3830，用完 29 次／全部 39 次（最大 57541）
            [3892] = 24704, // 建築神之塔，用完 43 次／全部 45 次（最大 34339）
            [3903] = 26488, // 狀態 3903，用完 171 次／全部 175 次（最大 33762）
        };

        /// <summary>第 number 個階段（1～5）的資料；其他回傳 null。</summary>
        internal static IncomingPhase Phase(int number)
        {
            switch (number)
            {
                case 1: return P1;
                case 2: return P2;
                case 3: return P3;
                case 4: return P4;
                case 5: return P5;
                default: return null;
            }
        }

        /// <summary>
        /// P1（絕命戰士）：零點＝樂園絕技開始讀條 − 31.11 秒；到絕命戰士倒下（那一場 158.60 秒）。
        /// 普攻 40116；出招 16 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝首領（17819）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1 = new IncomingPhase(1, 1.00, // 出招間隔（秒）
            new uint[] { 40116 }, // 普攻：普攻
            new double[] { 14.62, 16.72, 24.47, 40.60, 50.18, 56.48, 58.57, 78.92, 86.50, 106.14, 109.17, 111.70, 114.24, 121.95, 130.47, 145.99 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 2, 0, 1218, 15.0f, 0, 30656), // H1 → MT 神祝禱
                new PlannedStatus(0.00, 3, 0, 2609, 30.0f, 0, 21153), // H2 → MT 均衡預後
                new PlannedStatus(0.00, 3, 1, 2609, 30.0f, 0, 31928), // H2 → ST 均衡預後
                new PlannedStatus(0.00, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(0.00, 3, 3, 2609, 30.0f, 0, 20844), // H2 → H2 均衡預後
                new PlannedStatus(0.00, 3, 4, 2609, 30.0f, 0, 20412), // H2 → D1 均衡預後
                new PlannedStatus(0.00, 3, 5, 2609, 30.0f, 0, 20955), // H2 → D2 均衡預後
                new PlannedStatus(0.00, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(0.00, 3, 7, 2609, 30.0f, 0, 20530), // H2 → D4 均衡預後
                new PlannedStatus(5.27, 6, 6, 1951, 15.0f, 0), // D3 → D3 策動
                new PlannedStatus(5.40, 6, 2, 1951, 15.0f, 0), // D3 → H1 策動
                new PlannedStatus(5.54, 6, 0, 1951, 15.0f, 0), // D3 → MT 策動
                new PlannedStatus(5.67, 6, 1, 1951, 15.0f, 0), // D3 → ST 策動
                new PlannedStatus(5.80, 6, 5, 1951, 15.0f, 0), // D3 → D2 策動
                new PlannedStatus(5.94, 6, 3, 1951, 15.0f, 0), // D3 → H2 策動
                new PlannedStatus(6.07, 6, 4, 1951, 15.0f, 0), // D3 → D1 策動
                new PlannedStatus(6.21, 6, 7, 1951, 15.0f, 0), // D3 → D4 策動
                new PlannedStatus(9.23, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(9.37, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(9.50, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(9.63, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(9.77, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(9.90, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(10.03, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(10.17, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(11.01, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(12.88, 5, -1, 1195, 15.0f, 0, 0, 1, -1.74), // D2 → 首領 牽制
                new PlannedStatus(13.11, 1, -1, 1193, 15.0f, 0, 0, 1, -1.52), // ST → 首領 雪仇
                new PlannedStatus(16.81, 0, 0, 3835, 15.0f, 1), // MT → MT 暗影衛
                new PlannedStatus(18.59, 0, 0, 746, 10.0f, 1), // MT → MT 棄明投暗
                new PlannedStatus(19.48, 0, 0, 2682, 10.0f, 1), // MT → MT 獻奉
                new PlannedStatus(21.84, 2, 0, 1218, 15.0f, 1, 35561), // H1 → MT 神祝禱
                new PlannedStatus(23.62, 0, 0, 1178, 7.0f, 1, 59073), // MT → MT 至黑之夜
                new PlannedStatus(23.80, 1, 0, 1174, 8.0f, 1), // ST → MT 干預
                new PlannedStatus(23.80, 1, 0, 2675, 4.0f, 1), // ST → MT 騎士的堅守
                new PlannedStatus(32.22, 2, 1, 1218, 15.0f, 0, 30656), // H1 → ST 神祝禱
                new PlannedStatus(34.50, 2, 1, 2708, 8.0f, 0), // H1 → ST 水流幕
                new PlannedStatus(35.26, 3, 0, 2607, 30.0f, 0, 38086), // H2 → MT 均衡診斷
                new PlannedStatus(36.59, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(36.73, 3, 1, 2619, 11.4f, 0), // H2 → ST 寄生清汁
                new PlannedStatus(36.91, 1, 1, 1191, 20.0f, 0), // ST → ST 鐵壁
                new PlannedStatus(37.44, 0, 0, 2682, 10.0f, 0), // MT → MT 獻奉
                new PlannedStatus(37.84, 1, 1, 2674, 8.0f, 0), // ST → ST 聖盾陣
                new PlannedStatus(37.84, 1, 1, 2675, 4.0f, 0), // ST → ST 騎士的堅守
                new PlannedStatus(45.68, 3, 0, 2609, 30.0f, 0, 24289), // H2 → MT 均衡預後
                new PlannedStatus(45.68, 3, 1, 2609, 30.0f, 0, 38340), // H2 → ST 均衡預後
                new PlannedStatus(45.68, 3, 2, 2609, 30.0f, 0, 20566), // H2 → H1 均衡預後
                new PlannedStatus(45.68, 3, 3, 2609, 30.0f, 0, 33454), // H2 → H2 均衡預後
                new PlannedStatus(45.68, 3, 4, 2609, 30.0f, 0, 21200), // H2 → D1 均衡預後
                new PlannedStatus(45.68, 3, 5, 2609, 30.0f, 0, 20239), // H2 → D2 均衡預後
                new PlannedStatus(45.68, 3, 6, 2609, 30.0f, 0, 20386), // H2 → D3 均衡預後
                new PlannedStatus(45.68, 3, 7, 2609, 30.0f, 0, 21204), // H2 → D4 均衡預後
                new PlannedStatus(47.28, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(47.42, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(47.55, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(47.64, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(47.69, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(47.82, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(47.95, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(48.09, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(48.22, 3, 5, 2618, 15.0f, 0, 0, 5, -1.96), // H2 → D2 堅角清汁
                new PlannedStatus(52.37, 2, 2, 1219, 10.0f, 0), // H1 → H1 全大赦（告解）
                new PlannedStatus(52.50, 2, 5, 1219, 10.0f, 0), // H1 → D2 全大赦（告解）
                new PlannedStatus(52.64, 2, 0, 1219, 10.0f, 0), // H1 → MT 全大赦（告解）
                new PlannedStatus(52.77, 2, 6, 1219, 10.0f, 0), // H1 → D3 全大赦（告解）
                new PlannedStatus(52.91, 2, 3, 1219, 10.0f, 0), // H1 → H2 全大赦（告解）
                new PlannedStatus(53.04, 2, 7, 1219, 10.0f, 0), // H1 → D4 全大赦（告解）
                new PlannedStatus(53.08, 3, 0, 2609, 30.0f, 0, 23436), // H2 → MT 均衡預後
                new PlannedStatus(53.08, 3, 1, 2609, 30.0f, 0, 23932), // H2 → ST 均衡預後
                new PlannedStatus(53.08, 3, 2, 2609, 30.0f, 0, 20905), // H2 → H1 均衡預後
                new PlannedStatus(53.08, 3, 3, 2609, 30.0f, 0, 20293), // H2 → H2 均衡預後
                new PlannedStatus(53.08, 3, 4, 2609, 30.0f, 0, 20077), // H2 → D1 均衡預後
                new PlannedStatus(53.08, 3, 5, 2609, 30.0f, 0, 20361), // H2 → D2 均衡預後
                new PlannedStatus(53.08, 3, 6, 2609, 30.0f, 0, 20016), // H2 → D3 均衡預後
                new PlannedStatus(53.08, 3, 7, 2609, 30.0f, 0, 20800), // H2 → D4 均衡預後
                new PlannedStatus(53.17, 2, 1, 1219, 10.0f, 0), // H1 → ST 全大赦（告解）
                new PlannedStatus(53.31, 2, 4, 1219, 10.0f, 0), // H1 → D1 全大赦（告解）
                new PlannedStatus(69.28, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(69.28, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(69.28, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(69.28, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(69.28, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(69.28, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(69.28, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(69.28, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(76.95, 0, 0, 1894, 15.0f, 0, 0, 8, -1.96), // MT → MT 暗黑布道
                new PlannedStatus(77.09, 0, 5, 1894, 15.0f, 0, 0, 8, -1.83), // MT → D2 暗黑布道
                new PlannedStatus(77.22, 0, 1, 1894, 15.0f, 0, 0, 8, -1.70), // MT → ST 暗黑布道
                new PlannedStatus(77.35, 0, 3, 1894, 15.0f, 0, 0, 8, -1.56), // MT → H2 暗黑布道
                new PlannedStatus(77.49, 0, 6, 1894, 15.0f, 0, 0, 8, -1.43), // MT → D3 暗黑布道
                new PlannedStatus(77.58, 3, 3, 2618, 15.0f, 0, 0, 8, -1.34), // H2 → H2 堅角清汁
                new PlannedStatus(77.62, 0, 2, 1894, 15.0f, 0, 0, 8, -1.29), // MT → H1 暗黑布道
                new PlannedStatus(77.62, 5, 5, 2597, 5.0f, 0, 16286, 8, -1.29), // D2 → D2 神秘紋
                new PlannedStatus(77.71, 3, 5, 2618, 15.0f, 0, 0, 8, -1.20), // H2 → D2 堅角清汁
                new PlannedStatus(77.76, 0, 7, 1894, 15.0f, 0, 0, 8, -1.16), // MT → D4 暗黑布道
                new PlannedStatus(77.84, 3, 1, 2618, 15.0f, 0, 0, 8, -1.07), // H2 → ST 堅角清汁
                new PlannedStatus(77.89, 0, 4, 1894, 15.0f, 0, 0, 8, -1.03), // MT → D1 暗黑布道
                new PlannedStatus(77.98, 3, 0, 2618, 15.0f, 0, 0, 8, -0.94), // H2 → MT 堅角清汁
                new PlannedStatus(78.11, 3, 6, 2618, 15.0f, 0, 0, 8, -0.80), // H2 → D3 堅角清汁
                new PlannedStatus(78.24, 3, 2, 2618, 15.0f, 0, 0, 8, -0.67), // H2 → H1 堅角清汁
                new PlannedStatus(78.38, 3, 7, 2618, 15.0f, 0, 0, 8, -0.54), // H2 → D4 堅角清汁
                new PlannedStatus(78.51, 3, 4, 2618, 15.0f, 0, 0, 8, -0.40), // H2 → D1 堅角清汁
                new PlannedStatus(79.32, 3, 0, 2609, 30.0f, 0, 33555, 8, 0.40), // H2 → MT 均衡預後
                new PlannedStatus(79.32, 3, 1, 2609, 30.0f, 0, 20088, 8, 0.40), // H2 → ST 均衡預後
                new PlannedStatus(79.32, 3, 2, 2609, 30.0f, 0, 20908, 8, 0.40), // H2 → H1 均衡預後
                new PlannedStatus(79.32, 3, 3, 2609, 30.0f, 0, 20062, 8, 0.40), // H2 → H2 均衡預後
                new PlannedStatus(79.32, 3, 4, 2609, 30.0f, 0, 20743, 8, 0.40), // H2 → D1 均衡預後
                new PlannedStatus(79.32, 3, 5, 2609, 30.0f, 0, 21139, 8, 0.40), // H2 → D2 均衡預後
                new PlannedStatus(79.32, 3, 6, 2609, 30.0f, 0, 21060, 8, 0.40), // H2 → D3 均衡預後
                new PlannedStatus(79.32, 3, 7, 2609, 30.0f, 0, 32241, 8, 0.40), // H2 → D4 均衡預後
                new PlannedStatus(82.00, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(82.98, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(84.40, 6, -1, 860, 10.0f, 0), // D3 → 首領 武裝解除
                new PlannedStatus(84.58, 1, 0, 1362, 30.0f, 0, 0, 9, -1.92), // ST → MT 聖光幕簾
                new PlannedStatus(84.58, 1, 1, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → ST 聖光幕簾
                new PlannedStatus(84.58, 1, 2, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → H1 聖光幕簾
                new PlannedStatus(84.58, 1, 3, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → H2 聖光幕簾
                new PlannedStatus(84.58, 1, 4, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → D1 聖光幕簾
                new PlannedStatus(84.58, 1, 5, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → D2 聖光幕簾
                new PlannedStatus(84.58, 1, 6, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → D3 聖光幕簾
                new PlannedStatus(84.58, 1, 7, 1362, 30.0f, 0, 23315, 9, -1.92), // ST → D4 聖光幕簾
                new PlannedStatus(85.25, 4, -1, 1195, 15.0f, 0, 0, 9, -1.25), // D1 → 首領 牽制
                new PlannedStatus(104.41, 3, 0, 2609, 30.0f, 0, 23058, 10, -1.73), // H2 → MT 均衡預後
                new PlannedStatus(104.41, 3, 1, 2609, 30.0f, 0, 0, 10, -1.73), // H2 → ST 均衡預後
                new PlannedStatus(104.41, 3, 2, 2609, 30.0f, 0, 22150, 10, -1.73), // H2 → H1 均衡預後
                new PlannedStatus(104.41, 3, 3, 2609, 30.0f, 0, 22892, 10, -1.73), // H2 → H2 均衡預後
                new PlannedStatus(104.41, 3, 4, 2609, 30.0f, 0, 22914, 10, -1.73), // H2 → D1 均衡預後
                new PlannedStatus(104.41, 3, 5, 2609, 30.0f, 0, 22651, 10, -1.73), // H2 → D2 均衡預後
                new PlannedStatus(104.41, 3, 6, 2609, 30.0f, 0, 0, 10, -1.73), // H2 → D3 均衡預後
                new PlannedStatus(104.41, 3, 7, 2609, 30.0f, 0, 0, 10, -1.73), // H2 → D4 均衡預後
                new PlannedStatus(104.98, 2, 0, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → MT 節制
                new PlannedStatus(104.98, 2, 1, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → ST 節制
                new PlannedStatus(104.98, 2, 2, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → H1 節制
                new PlannedStatus(104.98, 2, 3, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → H2 節制
                new PlannedStatus(104.98, 2, 4, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → D1 節制
                new PlannedStatus(104.98, 2, 5, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → D2 節制
                new PlannedStatus(104.98, 2, 6, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → D3 節制
                new PlannedStatus(104.98, 2, 7, 1873, 4.5f, 0, 0, 10, -1.15), // H1 → D4 節制
                new PlannedStatus(105.16, 3, 0, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → MT 整體論
                new PlannedStatus(105.16, 3, 0, 3365, 30.0f, 0, 18825, 10, -0.98), // H2 → MT 狀態 3365
                new PlannedStatus(105.16, 3, 1, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → ST 整體論
                new PlannedStatus(105.16, 3, 1, 3365, 30.0f, 0, 29953, 10, -0.98), // H2 → ST 狀態 3365
                new PlannedStatus(105.16, 3, 2, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → H1 整體論
                new PlannedStatus(105.16, 3, 2, 3365, 30.0f, 0, 18607, 10, -0.98), // H2 → H1 狀態 3365
                new PlannedStatus(105.16, 3, 3, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → H2 整體論
                new PlannedStatus(105.16, 3, 3, 3365, 30.0f, 0, 18937, 10, -0.98), // H2 → H2 狀態 3365
                new PlannedStatus(105.16, 3, 4, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → D1 整體論
                new PlannedStatus(105.16, 3, 4, 3365, 30.0f, 0, 18953, 10, -0.98), // H2 → D1 狀態 3365
                new PlannedStatus(105.16, 3, 5, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → D2 整體論
                new PlannedStatus(105.16, 3, 5, 3365, 30.0f, 0, 18762, 10, -0.98), // H2 → D2 狀態 3365
                new PlannedStatus(105.16, 3, 6, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → D3 整體論
                new PlannedStatus(105.16, 3, 6, 3365, 30.0f, 0, 0, 10, -0.98), // H2 → D3 狀態 3365
                new PlannedStatus(105.16, 3, 7, 3003, 20.0f, 0, 0, 10, -0.98), // H2 → D4 整體論
                new PlannedStatus(105.16, 3, 7, 3365, 30.0f, 0, 0, 10, -0.98), // H2 → D4 狀態 3365
                new PlannedStatus(108.68, 5, 5, 2597, 5.0f, 0, 16286, 11, -0.49), // D2 → D2 神秘紋
                new PlannedStatus(109.52, 2, 1, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → ST 節制
                new PlannedStatus(109.52, 2, 5, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → D2 節制
                new PlannedStatus(109.52, 2, 6, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → D3 節制
                new PlannedStatus(109.53, 2, 0, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → MT 節制
                new PlannedStatus(109.53, 2, 2, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → H1 節制
                new PlannedStatus(109.53, 2, 3, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → H2 節制
                new PlannedStatus(109.53, 2, 4, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → D1 節制
                new PlannedStatus(109.53, 2, 7, 1873, 3.0f, 0, 0, 11, 0.36), // H1 → D4 節制
                new PlannedStatus(109.57, 1, -1, 1193, 15.0f, 0, 0, 11, 0.40), // ST → 首領 雪仇
                new PlannedStatus(110.86, 3, 3, 2618, 15.0f, 0, 0, 12, -0.84), // H2 → H2 堅角清汁
                new PlannedStatus(110.99, 3, 4, 2618, 15.0f, 0, 0, 12, -0.71), // H2 → D1 堅角清汁
                new PlannedStatus(111.12, 3, 2, 2618, 15.0f, 0, 0, 12, -0.58), // H2 → H1 堅角清汁
                new PlannedStatus(111.26, 3, 0, 2618, 15.0f, 0, 0, 12, -0.44), // H2 → MT 堅角清汁
                new PlannedStatus(111.39, 3, 5, 2618, 15.0f, 0, 0, 12, -0.31), // H2 → D2 堅角清汁
                new PlannedStatus(111.53, 3, 1, 2618, 15.0f, 0, 0, 12, -0.17), // H2 → ST 堅角清汁
                new PlannedStatus(111.66, 3, 6, 2618, 15.0f, 0, 0, 12, -0.04), // H2 → D3 堅角清汁
                new PlannedStatus(111.79, 3, 7, 2618, 15.0f, 0, 0, 12, 0.09), // H2 → D4 堅角清汁
                new PlannedStatus(112.37, 2, 2, 1219, 10.0f, 0, 0, 12, 0.67), // H1 → H1 全大赦（告解）
                new PlannedStatus(112.50, 2, 4, 1219, 10.0f, 0, 0, 12, 0.80), // H1 → D1 全大赦（告解）
                new PlannedStatus(112.55, 2, 0, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → MT 節制
                new PlannedStatus(112.55, 2, 1, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → ST 節制
                new PlannedStatus(112.55, 2, 2, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → H1 節制
                new PlannedStatus(112.55, 2, 3, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → H2 節制
                new PlannedStatus(112.55, 2, 4, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → D1 節制
                new PlannedStatus(112.55, 2, 5, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → D2 節制
                new PlannedStatus(112.55, 2, 6, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → D3 節制
                new PlannedStatus(112.55, 2, 7, 1873, 3.0f, 0, 0, 12, 0.85), // H1 → D4 節制
                new PlannedStatus(112.64, 2, 3, 1219, 10.0f, 0, 0, 12, 0.94), // H1 → H2 全大赦（告解）
                new PlannedStatus(112.77, 2, 0, 1219, 10.0f, 0, 0, 12, 1.07), // H1 → MT 全大赦（告解）
                new PlannedStatus(112.91, 2, 7, 1219, 10.0f, 0, 0, 12, 1.20), // H1 → D4 全大赦（告解）
                new PlannedStatus(113.04, 2, 1, 1219, 10.0f, 0, 0, 12, 1.34), // H1 → ST 全大赦（告解）
                new PlannedStatus(113.17, 2, 5, 1219, 10.0f, 0, 0, 13, -1.07), // H1 → D2 全大赦（告解）
                new PlannedStatus(113.31, 2, 6, 1219, 10.0f, 0, 0, 13, -0.94), // H1 → D3 全大赦（告解）
                new PlannedStatus(115.53, 2, 0, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → MT 節制
                new PlannedStatus(115.53, 2, 1, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → ST 節制
                new PlannedStatus(115.53, 2, 2, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → H1 節制
                new PlannedStatus(115.53, 2, 3, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → H2 節制
                new PlannedStatus(115.53, 2, 4, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → D1 節制
                new PlannedStatus(115.53, 2, 5, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → D2 節制
                new PlannedStatus(115.53, 2, 6, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → D3 節制
                new PlannedStatus(115.53, 2, 7, 1873, 3.0f, 0, 0, 13, 1.29), // H1 → D4 節制
                new PlannedStatus(116.52, 2, 0, 3903, 10.0f, 0), // H1 → MT 狀態 3903
                new PlannedStatus(116.52, 2, 1, 3903, 10.0f, 0), // H1 → ST 狀態 3903
                new PlannedStatus(116.52, 2, 2, 3903, 10.0f, 0, 26977), // H1 → H1 狀態 3903
                new PlannedStatus(116.52, 2, 3, 3903, 10.0f, 0, 26977), // H1 → H2 狀態 3903
                new PlannedStatus(116.52, 2, 4, 3903, 10.0f, 0, 26977), // H1 → D1 狀態 3903
                new PlannedStatus(116.52, 2, 5, 3903, 10.0f, 0, 26977), // H1 → D2 狀態 3903
                new PlannedStatus(116.52, 2, 6, 3903, 10.0f, 0, 26977), // H1 → D3 狀態 3903
                new PlannedStatus(116.52, 2, 7, 3903, 10.0f, 0, 26977), // H1 → D4 狀態 3903
                new PlannedStatus(116.92, 3, 0, 2609, 30.0f, 0, 22978), // H2 → MT 均衡預後
                new PlannedStatus(116.92, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(116.92, 3, 2, 2609, 30.0f, 0, 22838), // H2 → H1 均衡預後
                new PlannedStatus(116.92, 3, 3, 2609, 30.0f, 0, 22615), // H2 → H2 均衡預後
                new PlannedStatus(116.92, 3, 4, 2609, 30.0f, 0, 36792), // H2 → D1 均衡預後
                new PlannedStatus(116.92, 3, 5, 2609, 30.0f, 0, 22665), // H2 → D2 均衡預後
                new PlannedStatus(116.92, 3, 6, 2609, 30.0f, 0, 36720), // H2 → D3 均衡預後
                new PlannedStatus(116.92, 3, 7, 2609, 30.0f, 0, 22611), // H2 → D4 均衡預後
                new PlannedStatus(116.96, 5, -1, 1195, 15.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(117.90, 3, 7, 2643, 14.8f, 0, 66860), // H2 → D4 狀態 2643
                new PlannedStatus(118.21, 3, 1, 2643, 14.5f, 0), // H2 → ST 狀態 2643
                new PlannedStatus(118.21, 3, 4, 2643, 14.5f, 0, 66860), // H2 → D1 狀態 2643
                new PlannedStatus(118.21, 3, 5, 2643, 14.5f, 0, 66860), // H2 → D2 狀態 2643
                new PlannedStatus(118.21, 3, 6, 2643, 14.5f, 0, 66860), // H2 → D3 狀態 2643
                new PlannedStatus(118.34, 3, 3, 2643, 15.0f, 0), // H2 → H2 狀態 2643
                new PlannedStatus(118.52, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(118.52, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(118.52, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(118.52, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(118.52, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(118.52, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(118.52, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(118.52, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(118.52, 3, 0, 2643, 14.2f, 0, 66860), // H2 → MT 狀態 2643
                new PlannedStatus(118.52, 3, 2, 2643, 14.2f, 0, 66860), // H2 → H1 狀態 2643
                new PlannedStatus(119.77, 6, 6, 1951, 15.0f, 0), // D3 → D3 策動
                new PlannedStatus(119.90, 6, 2, 1951, 15.0f, 0), // D3 → H1 策動
                new PlannedStatus(120.04, 6, 3, 1951, 15.0f, 0, 0, 14, -1.92), // D3 → H2 策動
                new PlannedStatus(120.17, 6, 5, 1951, 15.0f, 0, 0, 14, -1.78), // D3 → D2 策動
                new PlannedStatus(120.30, 6, 4, 1951, 15.0f, 0, 0, 14, -1.65), // D3 → D1 策動
                new PlannedStatus(120.44, 6, 7, 1951, 15.0f, 0, 0, 14, -1.52), // D3 → D4 策動
                new PlannedStatus(120.57, 6, 1, 1951, 15.0f, 0, 0, 14, -1.38), // D3 → ST 策動
                new PlannedStatus(120.71, 6, 0, 1951, 15.0f, 0, 0, 14, -1.25), // D3 → MT 策動
                new PlannedStatus(121.56, 2, 0, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → MT 節制
                new PlannedStatus(121.56, 2, 1, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → ST 節制
                new PlannedStatus(121.56, 2, 2, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → H1 節制
                new PlannedStatus(121.56, 2, 3, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → H2 節制
                new PlannedStatus(121.56, 2, 4, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → D1 節制
                new PlannedStatus(121.56, 2, 5, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → D2 節制
                new PlannedStatus(121.56, 2, 6, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → D3 節制
                new PlannedStatus(121.56, 2, 7, 1873, 3.0f, 0, 0, 14, -0.40), // H1 → D4 節制
                new PlannedStatus(124.54, 2, 0, 1873, 5.0f, 0), // H1 → MT 節制
                new PlannedStatus(124.54, 2, 1, 1873, 5.0f, 0), // H1 → ST 節制
                new PlannedStatus(124.54, 2, 2, 1873, 5.0f, 0), // H1 → H1 節制
                new PlannedStatus(124.54, 2, 3, 1873, 5.0f, 0), // H1 → H2 節制
                new PlannedStatus(124.54, 2, 4, 1873, 5.0f, 0), // H1 → D1 節制
                new PlannedStatus(124.54, 2, 5, 1873, 5.0f, 0), // H1 → D2 節制
                new PlannedStatus(124.54, 2, 6, 1873, 5.0f, 0), // H1 → D3 節制
                new PlannedStatus(124.54, 2, 7, 1873, 5.0f, 0), // H1 → D4 節制
                new PlannedStatus(124.63, 1, 1, 82, 10.0f, 2), // ST → ST 神聖領域
                new PlannedStatus(139.57, 1, 1, 3829, 15.0f, 0), // ST → ST 極致防禦
                new PlannedStatus(139.57, 1, 1, 3830, 15.0f, 0, 50024), // ST → ST 狀態 3830
                new PlannedStatus(140.06, 0, 0, 3835, 15.0f, 0), // MT → MT 暗影衛
                new PlannedStatus(140.77, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(142.69, 0, 0, 2682, 10.0f, 0), // MT → MT 獻奉
                new PlannedStatus(143.22, 0, 0, 1178, 7.0f, 0), // MT → MT 至黑之夜
                new PlannedStatus(143.98, 1, 1, 2674, 8.0f, 0), // ST → ST 聖盾陣
                new PlannedStatus(143.98, 1, 1, 2675, 4.0f, 0), // ST → ST 騎士的堅守
            },
            new PlannedCast[]
            {
                new PlannedCast(4.65, 6, 16889, -1), // D3 策動
                new PlannedCast(7.23, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(8.43, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(8.61, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(12.30, 4, 83, 4), // D1 龍劍
                new PlannedCast(12.35, 5, 7549, -1), // D2 牽制
                new PlannedCast(12.48, 1, 7535, -1), // ST 雪仇
                new PlannedCast(16.18, 0, 36927, 0), // MT 暗影衛
                new PlannedCast(17.52, 2, 3571, -1), // H1 法令
                new PlannedCast(17.97, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(18.68, 0, 25754, 0), // MT 獻奉
                new PlannedCast(19.93, 4, 83, 4), // D1 龍劍
                new PlannedCast(20.06, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(21.04, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(21.53, 1, 7384, -1), // ST 聖靈
                new PlannedCast(23.00, 1, 7382, 0), // ST 干預
                new PlannedCast(25.00, 1, 7384, -1), // ST 聖靈
                new PlannedCast(27.23, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(27.46, 1, 7384, -1), // ST 聖靈
                new PlannedCast(31.42, 2, 7432, 1), // H1 神祝禱
                new PlannedCast(33.88, 2, 25861, 1), // H1 水流幕
                new PlannedCast(34.77, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(35.26, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(35.97, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(36.06, 3, 24303, 1), // H2 寄生清汁
                new PlannedCast(36.28, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(36.64, 0, 25754, 0), // MT 獻奉
                new PlannedCast(37.84, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(41.18, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(45.33, 2, 3570, 0), // H1 神名
                new PlannedCast(45.68, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(46.48, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(51.83, 6, 7541, 6), // D3 內丹
                new PlannedCast(53.08, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(53.80, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(54.02, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(57.32, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(60.36, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(62.81, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(69.28, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(71.43, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(76.29, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(76.78, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(78.74, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(79.32, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(81.37, 7, 7560, -1), // D4 昏亂
                new PlannedCast(82.35, 0, 7535, -1), // MT 雪仇
                new PlannedCast(84.58, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(84.72, 4, 7549, -1), // D1 牽制
                new PlannedCast(84.90, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(85.92, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(87.34, 2, 3571, -1), // H1 法令
                new PlannedCast(88.90, 4, 83, 4), // D1 龍劍
                new PlannedCast(94.92, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(96.39, 4, 83, 4), // D1 龍劍
                new PlannedCast(99.68, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(103.20, 1, 7384, -1), // ST 聖靈
                new PlannedCast(103.69, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(104.36, 2, 16536, 2), // H1 節制
                new PlannedCast(104.41, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(105.16, 3, 24310, -1), // H2 整體論
                new PlannedCast(108.90, 1, 7535, -1), // ST 雪仇
                new PlannedCast(109.39, 3, 24318, -1), // H2 魂靈風息
                new PlannedCast(109.97, 3, 27524, -1), // H2 魂靈風息
                new PlannedCast(110.06, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(113.66, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(115.67, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(116.43, 5, 7549, -1), // D2 牽制
                new PlannedCast(116.52, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(116.92, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(119.14, 6, 16889, -1), // D3 策動
                new PlannedCast(120.71, 1, 7384, -1), // ST 聖靈
                new PlannedCast(121.15, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(124.63, 1, 30, 1), // ST 神聖領域
                new PlannedCast(128.69, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(135.42, 2, 3571, -1), // H1 法令
                new PlannedCast(139.03, 1, 36920, 1), // ST 極致防禦
                new PlannedCast(139.25, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(139.43, 0, 36927, 0), // MT 暗影衛
                new PlannedCast(140.15, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(141.22, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(141.26, 4, 83, 4), // D1 龍劍
                new PlannedCast(141.89, 0, 25754, 0), // MT 獻奉
                new PlannedCast(143.27, 1, 7384, -1), // ST 聖靈
                new PlannedCast(143.98, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(146.75, 1, 7384, -1), // ST 聖靈
                new PlannedCast(146.75, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(149.24, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(149.38, 0, 3632, -1), // MT 噬魂斬
            },
            new PlannedHeal[]
            {
                new PlannedHeal(1.52, 3, 0, 15579, true, 1002604),
                new PlannedHeal(1.88, 2, 0, 14142, true, 1000158),
                new PlannedHeal(3.08, 2, 0, 7240, true, 1001911),
                new PlannedHeal(3.08, 2, 1, 7108, true, 1001911),
                new PlannedHeal(3.08, 2, 2, 6829, true, 1001911),
                new PlannedHeal(3.08, 2, 3, 11263, true, 1001911),
                new PlannedHeal(3.08, 2, 4, 6862, true, 1001911),
                new PlannedHeal(3.08, 2, 5, 7246, true, 1001911),
                new PlannedHeal(3.08, 2, 6, 6923, true, 1001911),
                new PlannedHeal(3.08, 2, 7, 7183, true, 1001911),
                new PlannedHeal(3.57, 3, 0, 11639, true, 1002604),
                new PlannedHeal(4.51, 2, 0, 7209, true, 1001911),
                new PlannedHeal(4.51, 2, 1, 7079, true, 1001911),
                new PlannedHeal(4.51, 2, 2, 6947, true, 1001911),
                new PlannedHeal(4.51, 2, 3, 6936, true, 1001911),
                new PlannedHeal(4.51, 2, 4, 6990, true, 1001911),
                new PlannedHeal(4.51, 2, 5, 7079, true, 1001911),
                new PlannedHeal(4.51, 2, 6, 6835, true, 1001911),
                new PlannedHeal(4.51, 2, 7, 6870, true, 1001911),
                new PlannedHeal(4.87, 2, 0, 14512, true, 1000158),
                new PlannedHeal(5.94, 3, 0, 11712, true, 1002604),
                new PlannedHeal(6.52, 0, 0, 2362, true, 1302),
                new PlannedHeal(7.54, 2, 0, 7166, true, 1001911),
                new PlannedHeal(7.54, 2, 1, 6870, true, 1001911),
                new PlannedHeal(7.54, 2, 2, 6832, true, 1001911),
                new PlannedHeal(7.54, 2, 3, 11035, true, 1001911),
                new PlannedHeal(7.54, 2, 4, 7041, true, 1001911),
                new PlannedHeal(7.54, 2, 5, 7195, true, 1001911),
                new PlannedHeal(7.54, 2, 6, 6886, true, 1001911),
                new PlannedHeal(7.54, 2, 7, 11418, true, 1001911),
                new PlannedHeal(7.85, 0, 0, 15871, false, 3632),
                new PlannedHeal(7.90, 2, 0, 14339, true, 1000158),
                new PlannedHeal(8.43, 3, 0, 11541, true, 1002604),
                new PlannedHeal(9.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(9.95, 3, 0, 11829, true, 1002604),
                new PlannedHeal(10.08, 0, 0, 27178, false, 3643),
                new PlannedHeal(10.39, 3, 1, 6970, true, 1002938),
                new PlannedHeal(10.39, 3, 6, 10532, true, 1002938),
                new PlannedHeal(10.44, 3, 5, 7193, true, 1002938),
                new PlannedHeal(10.48, 3, 3, 6960, true, 1002938),
                new PlannedHeal(10.52, 2, 0, 11471, true, 1001911),
                new PlannedHeal(10.52, 2, 1, 7030, true, 1001911),
                new PlannedHeal(10.52, 2, 2, 7210, true, 1001911),
                new PlannedHeal(10.52, 2, 3, 7062, true, 1001911),
                new PlannedHeal(10.52, 2, 4, 7063, true, 1001911),
                new PlannedHeal(10.52, 2, 5, 7190, true, 1001911),
                new PlannedHeal(10.52, 2, 6, 6906, true, 1001911),
                new PlannedHeal(10.52, 2, 7, 11285, true, 1001911),
                new PlannedHeal(10.52, 3, 2, 6981, true, 1002938),
                new PlannedHeal(10.84, 3, 4, 10489, true, 1002938),
                new PlannedHeal(10.88, 2, 0, 17390, true, 1000158),
                new PlannedHeal(10.88, 3, 0, 8123, true, 1002938),
                new PlannedHeal(10.93, 3, 7, 7165, true, 1002938),
                new PlannedHeal(13.38, 3, 1, 11421, true, 1002938),
                new PlannedHeal(13.38, 3, 6, 6656, true, 1002938),
                new PlannedHeal(13.46, 3, 0, 18925, true, 1002604),
                new PlannedHeal(13.46, 3, 3, 7125, true, 1002938),
                new PlannedHeal(13.46, 3, 5, 6594, true, 1002938),
                new PlannedHeal(13.51, 2, 0, 7183, true, 1001911),
                new PlannedHeal(13.51, 2, 1, 7143, true, 1001911),
                new PlannedHeal(13.51, 2, 2, 7051, true, 1001911),
                new PlannedHeal(13.51, 2, 3, 7021, true, 1001911),
                new PlannedHeal(13.51, 2, 4, 7220, true, 1001911),
                new PlannedHeal(13.51, 2, 5, 6957, true, 1001911),
                new PlannedHeal(13.51, 2, 6, 7219, true, 1001911),
                new PlannedHeal(13.51, 2, 7, 7015, true, 1001911),
                new PlannedHeal(13.51, 3, 2, 6963, true, 1002938),
                new PlannedHeal(13.82, 3, 4, 6615, true, 1002938),
                new PlannedHeal(13.87, 3, 0, 7102, true, 1002938),
                new PlannedHeal(13.91, 3, 7, 7174, true, 1002938),
                new PlannedHeal(14.80, 4, 4, 15919, false, 1000116, 1, -0.44),
                new PlannedHeal(15.29, 3, 3, 1436, true, 1302),
                new PlannedHeal(15.52, 0, 0, 2362, true, 1302),
                new PlannedHeal(15.56, 5, 5, 1628, true, 1302),
                new PlannedHeal(15.92, 3, 0, 18341, true, 1002604),
                new PlannedHeal(16.41, 3, 1, 6915, true, 1002938),
                new PlannedHeal(16.41, 3, 6, 9431, true, 1002938),
                new PlannedHeal(16.41, 5, 1, 2851, true, 1002598),
                new PlannedHeal(16.41, 5, 6, 3889, true, 1002598),
                new PlannedHeal(16.41, 6, 6, 1617, true, 1302),
                new PlannedHeal(16.45, 3, 5, 6900, true, 1002938),
                new PlannedHeal(16.45, 5, 5, 2845, true, 1002598),
                new PlannedHeal(16.50, 3, 3, 6797, true, 1002938),
                new PlannedHeal(16.50, 5, 3, 2803, true, 1002598),
                new PlannedHeal(16.54, 3, 2, 6607, true, 1002938),
                new PlannedHeal(16.54, 5, 2, 2725, true, 1002598),
                new PlannedHeal(16.54, 2, 0, 6897, true, 1001911),
                new PlannedHeal(16.54, 2, 1, 6862, true, 1001911),
                new PlannedHeal(16.54, 2, 2, 6886, true, 1001911),
                new PlannedHeal(16.54, 2, 3, 7032, true, 1001911),
                new PlannedHeal(16.54, 2, 4, 11413, true, 1001911),
                new PlannedHeal(16.54, 2, 5, 7038, true, 1001911),
                new PlannedHeal(16.54, 2, 7, 11049, true, 1001911),
                new PlannedHeal(16.63, 4, 4, 1634, true, 1302),
                new PlannedHeal(16.85, 3, 4, 6736, true, 1002938),
                new PlannedHeal(16.85, 5, 4, 2777, true, 1002598),
                new PlannedHeal(16.90, 3, 0, 6992, true, 1002938),
                new PlannedHeal(16.90, 5, 0, 2883, true, 1002598),
                new PlannedHeal(16.94, 3, 7, 7174, true, 1002938),
                new PlannedHeal(17.30, 7, 7, 1466, true, 1302),
                new PlannedHeal(17.70, 2, 2, 1451, true, 1302),
                new PlannedHeal(18.01, 3, 0, 11926, true, 1002604),
                new PlannedHeal(18.19, 2, 2, 27383, false, 3571, 2, 0.85),
                new PlannedHeal(18.28, 3, 3, 1436, true, 1302),
                new PlannedHeal(18.46, 2, 5, 45381, false, 3571, 2, 1.12),
                new PlannedHeal(18.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(18.59, 2, 0, 27759, false, 3571, 2, 1.25),
                new PlannedHeal(18.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(18.72, 2, 4, 28279, false, 3571, 2, 1.38),
                new PlannedHeal(18.86, 2, 1, 45262, false, 3571, 2, 1.52),
                new PlannedHeal(18.99, 2, 3, 28337, false, 3571, 2, 1.65),
                new PlannedHeal(19.12, 2, 6, 28712, false, 3571, 2, 1.78),
                new PlannedHeal(19.39, 3, 1, 6743, true, 1002938),
                new PlannedHeal(19.39, 3, 6, 6961, true, 1002938),
                new PlannedHeal(19.39, 5, 1, 2781, true, 1002598),
                new PlannedHeal(19.39, 5, 6, 2870, true, 1002598),
                new PlannedHeal(19.39, 6, 6, 1617, true, 1302),
                new PlannedHeal(19.44, 3, 5, 6672, true, 1002938),
                new PlannedHeal(19.44, 5, 5, 2751, true, 1002598),
                new PlannedHeal(19.48, 3, 3, 6647, true, 1002938),
                new PlannedHeal(19.48, 5, 3, 2741, true, 1002598),
                new PlannedHeal(19.53, 2, 0, 11349, true, 1001911),
                new PlannedHeal(19.53, 2, 1, 6954, true, 1001911),
                new PlannedHeal(19.53, 2, 2, 11378, true, 1001911),
                new PlannedHeal(19.53, 2, 3, 7191, true, 1001911),
                new PlannedHeal(19.53, 2, 4, 6892, true, 1001911),
                new PlannedHeal(19.53, 2, 5, 6938, true, 1001911),
                new PlannedHeal(19.53, 2, 6, 11150, true, 1001911),
                new PlannedHeal(19.53, 2, 7, 11022, true, 1001911),
                new PlannedHeal(19.53, 3, 2, 6816, true, 1002938),
                new PlannedHeal(19.53, 5, 2, 2810, true, 1002598),
                new PlannedHeal(19.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(19.84, 3, 4, 6637, true, 1002938),
                new PlannedHeal(19.84, 5, 4, 2736, true, 1002598),
                new PlannedHeal(19.88, 3, 0, 6952, true, 1002938),
                new PlannedHeal(19.88, 5, 0, 2867, true, 1002598),
                new PlannedHeal(19.93, 3, 7, 6566, true, 1002938),
                new PlannedHeal(19.97, 3, 0, 11356, true, 1002604),
                new PlannedHeal(20.28, 7, 7, 1466, true, 1302),
                new PlannedHeal(20.68, 2, 2, 1451, true, 1302),
                new PlannedHeal(20.82, 3, 3, 26826, false, 24299),
                new PlannedHeal(21.09, 3, 4, 27184, false, 24299),
                new PlannedHeal(21.22, 3, 2, 27450, false, 24299),
                new PlannedHeal(21.31, 3, 3, 1108, true, 1302),
                new PlannedHeal(21.62, 3, 7, 44421, false, 24299),
                new PlannedHeal(21.75, 3, 6, 43836, false, 24299),
                new PlannedHeal(22.37, 3, 1, 9395, true, 1002938),
                new PlannedHeal(22.37, 3, 6, 6814, true, 1002938),
                new PlannedHeal(22.37, 5, 1, 3874, true, 1002598),
                new PlannedHeal(22.37, 5, 6, 2809, true, 1002598),
                new PlannedHeal(22.46, 3, 5, 6714, true, 1002938),
                new PlannedHeal(22.46, 5, 5, 2768, true, 1002598),
                new PlannedHeal(22.51, 3, 3, 6595, true, 1002938),
                new PlannedHeal(22.51, 5, 3, 2720, true, 1002598),
                new PlannedHeal(22.55, 2, 0, 6968, true, 1001911),
                new PlannedHeal(22.55, 2, 1, 6930, true, 1001911),
                new PlannedHeal(22.55, 2, 2, 6901, true, 1001911),
                new PlannedHeal(22.55, 2, 3, 10974, true, 1001911),
                new PlannedHeal(22.55, 2, 4, 11009, true, 1001911),
                new PlannedHeal(22.55, 2, 5, 7115, true, 1001911),
                new PlannedHeal(22.55, 2, 6, 6964, true, 1001911),
                new PlannedHeal(22.55, 2, 7, 7236, true, 1001911),
                new PlannedHeal(22.55, 3, 2, 6852, true, 1002938),
                new PlannedHeal(22.55, 5, 2, 2825, true, 1002598),
                new PlannedHeal(22.82, 3, 4, 6634, true, 1002938),
                new PlannedHeal(22.82, 5, 4, 2735, true, 1002598),
                new PlannedHeal(22.86, 3, 0, 6536, true, 1002938),
                new PlannedHeal(22.86, 5, 0, 2695, true, 1002598),
                new PlannedHeal(22.91, 3, 7, 7150, true, 1002938),
                new PlannedHeal(23.49, 3, 0, 11632, true, 1002604),
                new PlannedHeal(25.41, 5, 1, 2741, true, 1002598),
                new PlannedHeal(25.41, 5, 6, 2666, true, 1002598),
                new PlannedHeal(25.45, 5, 5, 2623, true, 1002598),
                new PlannedHeal(25.50, 5, 3, 2499, true, 1002598),
                new PlannedHeal(25.54, 2, 0, 10961, true, 1001911),
                new PlannedHeal(25.54, 2, 1, 11317, true, 1001911),
                new PlannedHeal(25.54, 2, 2, 6992, true, 1001911),
                new PlannedHeal(25.54, 2, 3, 7183, true, 1001911),
                new PlannedHeal(25.54, 2, 4, 7175, true, 1001911),
                new PlannedHeal(25.54, 2, 5, 7143, true, 1001911),
                new PlannedHeal(25.54, 2, 6, 6908, true, 1001911),
                new PlannedHeal(25.54, 2, 7, 6912, true, 1001911),
                new PlannedHeal(25.54, 5, 2, 2738, true, 1002598),
                new PlannedHeal(25.85, 5, 4, 2548, true, 1002598),
                new PlannedHeal(25.90, 1, 0, 19648, true, 1002676),
                new PlannedHeal(25.90, 5, 0, 4130, true, 1002598),
                new PlannedHeal(25.99, 3, 0, 18154, true, 1002604),
                new PlannedHeal(27.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(27.86, 0, 0, 16186, false, 3632),
                new PlannedHeal(28.21, 1, 1, 20443, false, 7384),
                new PlannedHeal(28.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(28.39, 5, 1, 2686, true, 1002598),
                new PlannedHeal(28.39, 5, 6, 2638, true, 1002598),
                new PlannedHeal(28.44, 3, 0, 18196, true, 1002604),
                new PlannedHeal(28.44, 5, 5, 2683, true, 1002598),
                new PlannedHeal(28.48, 5, 3, 2723, true, 1002598),
                new PlannedHeal(28.53, 5, 2, 2528, true, 1002598),
                new PlannedHeal(28.84, 5, 4, 2500, true, 1002598),
                new PlannedHeal(28.88, 1, 0, 19187, true, 1002676),
                new PlannedHeal(28.88, 5, 0, 4033, true, 1002598),
                new PlannedHeal(30.93, 3, 0, 16913, true, 1002604),
                new PlannedHeal(31.38, 1, 1, 2331, true, 1302),
                new PlannedHeal(31.87, 1, 0, 21709, true, 1002676),
                new PlannedHeal(33.43, 3, 0, 15146, true, 1002604),
                new PlannedHeal(34.37, 1, 1, 2331, true, 1302),
                new PlannedHeal(34.90, 1, 0, 21055, true, 1002676),
                new PlannedHeal(35.93, 3, 0, 21159, false, 24291),
                new PlannedHeal(36.73, 3, 1, 40253, false, 24303),
                new PlannedHeal(36.77, 0, 0, 61515, true, 1003902),
                new PlannedHeal(37.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(37.40, 2, 1, 14885, true, 1000158),
                new PlannedHeal(40.38, 1, 1, 2331, true, 1302),
                new PlannedHeal(40.38, 1, 1, 15722, true, 1002676),
                new PlannedHeal(40.38, 2, 1, 18292, true, 1000158),
                new PlannedHeal(40.87, 2, 0, 20080, true, 1000158),
                new PlannedHeal(42.03, 2, 2, 14032, false, 37010, 4, 0.80),
                new PlannedHeal(42.16, 2, 6, 23526, false, 37010, 4, 0.94),
                new PlannedHeal(42.30, 2, 5, 14447, false, 37010, 4, 1.07),
                new PlannedHeal(42.52, 0, 0, 2362, true, 1302),
                new PlannedHeal(43.36, 1, 1, 2331, true, 1302),
                new PlannedHeal(43.41, 1, 1, 12865, true, 1002676),
                new PlannedHeal(43.41, 2, 1, 14969, true, 1000158),
                new PlannedHeal(43.41, 2, 6, 10049, true, 1003880),
                new PlannedHeal(43.45, 2, 5, 9836, true, 1003880),
                new PlannedHeal(43.54, 2, 2, 10350, true, 1003880),
                new PlannedHeal(43.90, 2, 0, 20442, true, 1000158),
                new PlannedHeal(45.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(45.86, 2, 0, 47124, false, 3570),
                new PlannedHeal(46.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(46.39, 1, 1, 12300, true, 1002676),
                new PlannedHeal(46.39, 2, 1, 14312, true, 1000158),
                new PlannedHeal(46.39, 2, 6, 9758, true, 1003880),
                new PlannedHeal(46.44, 2, 5, 9743, true, 1003880),
                new PlannedHeal(46.53, 2, 2, 16270, true, 1003880),
                new PlannedHeal(46.62, 3, 3, 9293, false, 37034),
                new PlannedHeal(46.75, 3, 4, 5889, false, 37034),
                new PlannedHeal(46.88, 2, 0, 19712, true, 1000158),
                new PlannedHeal(46.88, 3, 2, 5713, false, 37034),
                new PlannedHeal(47.02, 3, 0, 6747, false, 37034),
                new PlannedHeal(47.15, 3, 7, 5890, false, 37034),
                new PlannedHeal(47.28, 3, 6, 5663, false, 37034),
                new PlannedHeal(47.42, 3, 5, 5622, false, 37034),
                new PlannedHeal(47.55, 3, 1, 10650, false, 37034),
                new PlannedHeal(48.53, 0, 0, 2362, true, 1302),
                new PlannedHeal(49.38, 1, 1, 2331, true, 1302),
                new PlannedHeal(49.38, 1, 1, 12130, true, 1002676),
                new PlannedHeal(49.38, 2, 1, 14114, true, 1000158),
                new PlannedHeal(49.38, 2, 6, 10241, true, 1003880),
                new PlannedHeal(49.38, 3, 1, 6551, true, 1002938),
                new PlannedHeal(49.38, 3, 6, 5740, true, 1002938),
                new PlannedHeal(49.43, 2, 5, 10285, true, 1003880),
                new PlannedHeal(49.43, 3, 5, 5764, true, 1002938),
                new PlannedHeal(49.47, 3, 3, 5743, true, 1002938),
                new PlannedHeal(49.52, 2, 2, 10170, true, 1003880),
                new PlannedHeal(49.52, 3, 2, 5699, true, 1002938),
                new PlannedHeal(49.83, 3, 4, 9006, true, 1002938),
                new PlannedHeal(49.87, 2, 0, 19350, true, 1000158),
                new PlannedHeal(49.87, 3, 0, 6441, true, 1002938),
                new PlannedHeal(49.92, 3, 7, 8861, true, 1002938),
                new PlannedHeal(51.30, 3, 3, 1436, true, 1302),
                new PlannedHeal(51.52, 0, 0, 2362, true, 1302),
                new PlannedHeal(51.57, 5, 5, 1628, true, 1302),
                new PlannedHeal(52.37, 1, 1, 2331, true, 1302),
                new PlannedHeal(52.37, 2, 1, 14738, true, 1000158),
                new PlannedHeal(52.37, 2, 6, 10007, true, 1003880),
                new PlannedHeal(52.37, 3, 1, 6841, true, 1002938),
                new PlannedHeal(52.37, 3, 6, 5608, true, 1002938),
                new PlannedHeal(52.37, 5, 6, 2148, true, 1002598),
                new PlannedHeal(52.37, 6, 6, 1617, true, 1302),
                new PlannedHeal(52.46, 2, 5, 12370, true, 1003880),
                new PlannedHeal(52.46, 3, 5, 6933, true, 1002938),
                new PlannedHeal(52.46, 5, 5, 2655, true, 1002598),
                new PlannedHeal(52.46, 6, 6, 55889, false, 7541, 5, 1.65),
                new PlannedHeal(52.50, 3, 3, 5459, true, 1002938),
                new PlannedHeal(52.55, 2, 2, 14103, true, 1003880),
                new PlannedHeal(52.55, 3, 2, 7904, true, 1002938),
                new PlannedHeal(52.55, 5, 2, 3027, true, 1002598),
                new PlannedHeal(52.64, 4, 4, 1634, true, 1302),
                new PlannedHeal(52.81, 3, 4, 8865, true, 1002938),
                new PlannedHeal(52.91, 2, 0, 20223, true, 1000158),
                new PlannedHeal(52.91, 3, 0, 6732, true, 1002938),
                new PlannedHeal(52.91, 5, 0, 2415, true, 1002598),
                new PlannedHeal(52.95, 3, 7, 5553, true, 1002938),
                new PlannedHeal(53.31, 7, 7, 1466, true, 1302),
                new PlannedHeal(53.71, 2, 2, 1451, true, 1302),
                new PlannedHeal(54.02, 3, 3, 5637, false, 37034),
                new PlannedHeal(54.15, 3, 7, 5778, false, 37034),
                new PlannedHeal(54.29, 3, 2, 5807, false, 37034),
                new PlannedHeal(54.29, 3, 3, 1436, true, 1302),
                new PlannedHeal(54.42, 3, 4, 5577, false, 37034),
                new PlannedHeal(54.51, 0, 0, 2362, true, 1302),
                new PlannedHeal(54.56, 3, 1, 6648, false, 37034),
                new PlannedHeal(54.56, 3, 3, 25168, false, 24299),
                new PlannedHeal(54.56, 5, 5, 1628, true, 1302),
                new PlannedHeal(54.69, 3, 0, 6510, false, 37034),
                new PlannedHeal(54.69, 3, 5, 25010, false, 24299),
                new PlannedHeal(54.82, 3, 4, 25932, false, 24299),
                new PlannedHeal(54.82, 3, 5, 5656, false, 37034),
                new PlannedHeal(54.86, 2, 2, 16318, false, 37010),
                new PlannedHeal(54.86, 2, 2, 17750, true, 1001219),
                new PlannedHeal(54.95, 3, 0, 26272, false, 24299),
                new PlannedHeal(54.95, 3, 6, 5560, false, 37034),
                new PlannedHeal(55.00, 2, 0, 28924, false, 37010),
                new PlannedHeal(55.00, 2, 0, 13876, true, 1001219),
                new PlannedHeal(55.09, 3, 2, 24858, false, 24299),
                new PlannedHeal(55.13, 2, 6, 22616, false, 37010, 6, -1.97),
                new PlannedHeal(55.13, 2, 6, 11180, true, 1001219),
                new PlannedHeal(55.27, 2, 5, 25744, false, 37010, 6, -1.83),
                new PlannedHeal(55.27, 2, 5, 11176, true, 1001219),
                new PlannedHeal(55.36, 3, 7, 24678, false, 24299, 6, -1.74),
                new PlannedHeal(55.40, 2, 3, 15847, false, 37010, 6, -1.70),
                new PlannedHeal(55.40, 2, 3, 11245, true, 1001219),
                new PlannedHeal(55.40, 2, 6, 10305, true, 1003880),
                new PlannedHeal(55.40, 3, 1, 6594, true, 1002938),
                new PlannedHeal(55.40, 3, 1, 8426, true, 1002620),
                new PlannedHeal(55.40, 3, 6, 5775, true, 1002938),
                new PlannedHeal(55.40, 3, 6, 7677, true, 1002620),
                new PlannedHeal(55.40, 5, 6, 2212, true, 1002598),
                new PlannedHeal(55.45, 2, 5, 13060, true, 1003880),
                new PlannedHeal(55.45, 3, 5, 6540, true, 1002938),
                new PlannedHeal(55.45, 3, 5, 8692, true, 1002620),
                new PlannedHeal(55.45, 5, 5, 2505, true, 1002598),
                new PlannedHeal(55.49, 2, 3, 12509, true, 1003880),
                new PlannedHeal(55.49, 3, 3, 6264, true, 1002938),
                new PlannedHeal(55.49, 3, 3, 8327, true, 1002620),
                new PlannedHeal(55.54, 2, 2, 11129, true, 1003880),
                new PlannedHeal(55.54, 2, 7, 15752, false, 37010, 6, -1.56),
                new PlannedHeal(55.54, 2, 7, 11718, true, 1001219),
                new PlannedHeal(55.54, 3, 2, 5573, true, 1002938),
                new PlannedHeal(55.54, 3, 2, 7408, true, 1002620),
                new PlannedHeal(55.54, 5, 2, 2135, true, 1002598),
                new PlannedHeal(55.62, 4, 4, 1634, true, 1302),
                new PlannedHeal(55.67, 2, 4, 16034, false, 37010, 6, -1.43),
                new PlannedHeal(55.67, 2, 4, 11632, true, 1001219),
                new PlannedHeal(55.80, 2, 1, 28585, false, 37010, 6, -1.30),
                new PlannedHeal(55.80, 2, 1, 21569, true, 1001219),
                new PlannedHeal(55.85, 2, 4, 11203, true, 1003880),
                new PlannedHeal(55.85, 3, 4, 5610, true, 1002938),
                new PlannedHeal(55.85, 3, 4, 7457, true, 1002620),
                new PlannedHeal(55.89, 2, 0, 25324, true, 1000158),
                new PlannedHeal(55.89, 2, 0, 16183, true, 1003880),
                new PlannedHeal(55.89, 3, 0, 8430, true, 1002938),
                new PlannedHeal(55.89, 3, 0, 10772, true, 1002620),
                new PlannedHeal(55.89, 5, 0, 3024, true, 1002598),
                new PlannedHeal(55.94, 2, 7, 11086, true, 1003880),
                new PlannedHeal(55.94, 3, 7, 5552, true, 1002938),
                new PlannedHeal(55.94, 3, 7, 7380, true, 1002620),
                new PlannedHeal(57.32, 3, 3, 1436, true, 1302),
                new PlannedHeal(57.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(57.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(57.90, 2, 2, 25029, false, 16534, 6, 0.80),
                new PlannedHeal(57.90, 2, 2, 11299, true, 1001219),
                new PlannedHeal(58.03, 2, 5, 25638, false, 16534, 6, 0.93),
                new PlannedHeal(58.03, 2, 5, 11013, true, 1001219),
                new PlannedHeal(58.17, 2, 3, 40709, false, 16534, 7, -1.03),
                new PlannedHeal(58.17, 2, 3, 11987, true, 1001219),
                new PlannedHeal(58.30, 2, 4, 41586, false, 16534, 7, -0.89),
                new PlannedHeal(58.30, 2, 4, 19425, true, 1001219),
                new PlannedHeal(58.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(58.39, 2, 1, 14327, true, 1003880),
                new PlannedHeal(58.39, 2, 6, 12055, true, 1003880),
                new PlannedHeal(58.39, 3, 1, 7463, true, 1002938),
                new PlannedHeal(58.39, 3, 1, 9537, true, 1002620),
                new PlannedHeal(58.39, 3, 6, 6756, true, 1002938),
                new PlannedHeal(58.39, 3, 6, 8981, true, 1002620),
                new PlannedHeal(58.39, 5, 6, 2588, true, 1002598),
                new PlannedHeal(58.39, 6, 6, 1617, true, 1302),
                new PlannedHeal(58.44, 2, 5, 11446, true, 1003880),
                new PlannedHeal(58.44, 2, 6, 39508, false, 16534, 7, -0.76),
                new PlannedHeal(58.44, 3, 5, 5731, true, 1002938),
                new PlannedHeal(58.44, 3, 5, 7619, true, 1002620),
                new PlannedHeal(58.44, 5, 5, 2195, true, 1002598),
                new PlannedHeal(58.44, 2, 6, 11607, true, 1001219),
                new PlannedHeal(58.48, 2, 3, 13507, true, 1003880),
                new PlannedHeal(58.48, 3, 3, 6764, true, 1002938),
                new PlannedHeal(58.48, 3, 3, 8991, true, 1002620),
                new PlannedHeal(58.53, 2, 2, 13318, true, 1003880),
                new PlannedHeal(58.53, 3, 2, 6669, true, 1002938),
                new PlannedHeal(58.53, 3, 2, 8864, true, 1002620),
                new PlannedHeal(58.53, 5, 2, 2554, true, 1002598),
                new PlannedHeal(58.57, 2, 1, 13468, true, 1001219),
                new PlannedHeal(58.70, 2, 0, 25193, false, 16534, 7, -0.49),
                new PlannedHeal(58.70, 2, 0, 12942, true, 1001219),
                new PlannedHeal(58.84, 2, 4, 14551, true, 1003880),
                new PlannedHeal(58.84, 2, 7, 25989, false, 16534, 7, -0.36),
                new PlannedHeal(58.84, 2, 7, 11319, true, 1001219),
                new PlannedHeal(58.84, 3, 4, 7287, true, 1002938),
                new PlannedHeal(58.84, 3, 4, 9686, true, 1002620),
                new PlannedHeal(58.88, 2, 0, 14618, true, 1003880),
                new PlannedHeal(58.88, 3, 0, 7615, true, 1002938),
                new PlannedHeal(58.88, 3, 0, 9730, true, 1002620),
                new PlannedHeal(58.88, 5, 0, 2732, true, 1002598),
                new PlannedHeal(58.93, 2, 7, 12752, true, 1003880),
                new PlannedHeal(58.93, 3, 7, 6386, true, 1002938),
                new PlannedHeal(58.93, 3, 7, 8489, true, 1002620),
                new PlannedHeal(59.28, 7, 7, 1466, true, 1302),
                new PlannedHeal(59.69, 2, 2, 1451, true, 1302),
                new PlannedHeal(60.31, 3, 3, 1436, true, 1302),
                new PlannedHeal(60.54, 0, 0, 2362, true, 1302),
                new PlannedHeal(60.58, 5, 5, 1628, true, 1302),
                new PlannedHeal(60.94, 2, 2, 25533, false, 16534, 7, 1.74),
                new PlannedHeal(60.94, 2, 2, 12040, true, 1001219),
                new PlannedHeal(61.07, 2, 5, 25609, false, 16534, 7, 1.88),
                new PlannedHeal(61.07, 2, 5, 11682, true, 1001219),
                new PlannedHeal(61.20, 2, 6, 25884, false, 16534, 7, 2.01),
                new PlannedHeal(61.20, 2, 6, 11143, true, 1001219),
                new PlannedHeal(61.34, 2, 1, 25881, false, 16534),
                new PlannedHeal(61.34, 2, 1, 13593, true, 1001219),
                new PlannedHeal(61.38, 2, 1, 14706, true, 1003880),
                new PlannedHeal(61.38, 2, 6, 12136, true, 1003880),
                new PlannedHeal(61.38, 3, 1, 7660, true, 1002938),
                new PlannedHeal(61.38, 3, 1, 9789, true, 1002620),
                new PlannedHeal(61.38, 3, 6, 6801, true, 1002938),
                new PlannedHeal(61.38, 3, 6, 9041, true, 1002620),
                new PlannedHeal(61.38, 5, 6, 2605, true, 1002598),
                new PlannedHeal(61.43, 2, 5, 13290, true, 1003880),
                new PlannedHeal(61.43, 3, 5, 6655, true, 1002938),
                new PlannedHeal(61.43, 3, 5, 8846, true, 1002620),
                new PlannedHeal(61.43, 5, 5, 2549, true, 1002598),
                new PlannedHeal(61.47, 2, 0, 25413, false, 16534),
                new PlannedHeal(61.47, 2, 0, 12674, true, 1001219),
                new PlannedHeal(61.47, 2, 3, 11316, true, 1003880),
                new PlannedHeal(61.47, 3, 3, 5667, true, 1002938),
                new PlannedHeal(61.47, 3, 3, 7533, true, 1002620),
                new PlannedHeal(61.52, 2, 2, 11107, true, 1003880),
                new PlannedHeal(61.52, 3, 2, 5562, true, 1002938),
                new PlannedHeal(61.52, 3, 2, 7393, true, 1002620),
                new PlannedHeal(61.52, 5, 2, 2130, true, 1002598),
                new PlannedHeal(61.61, 2, 3, 40607, false, 16534),
                new PlannedHeal(61.61, 2, 3, 11157, true, 1001219),
                new PlannedHeal(61.65, 4, 4, 1634, true, 1302),
                new PlannedHeal(61.74, 2, 7, 24723, false, 16534),
                new PlannedHeal(61.74, 2, 7, 11927, true, 1001219),
                new PlannedHeal(61.83, 2, 4, 11134, true, 1003880),
                new PlannedHeal(61.83, 3, 4, 5576, true, 1002938),
                new PlannedHeal(61.83, 3, 4, 7412, true, 1002620),
                new PlannedHeal(61.87, 2, 0, 12797, true, 1003880),
                new PlannedHeal(61.87, 2, 4, 25148, false, 16534),
                new PlannedHeal(61.87, 2, 4, 12035, true, 1001219),
                new PlannedHeal(61.87, 3, 0, 6666, true, 1002938),
                new PlannedHeal(61.87, 3, 0, 8518, true, 1002620),
                new PlannedHeal(61.87, 5, 0, 2392, true, 1002598),
                new PlannedHeal(61.92, 2, 7, 13006, true, 1003880),
                new PlannedHeal(61.92, 3, 7, 6513, true, 1002938),
                new PlannedHeal(61.92, 3, 7, 8658, true, 1002620),
                new PlannedHeal(63.39, 2, 2, 25375, false, 16534),
                new PlannedHeal(63.79, 2, 6, 25699, false, 16534),
                new PlannedHeal(63.93, 2, 7, 25243, false, 16534),
                new PlannedHeal(64.06, 2, 5, 24886, false, 16534),
                new PlannedHeal(64.33, 2, 4, 40551, false, 16534),
                new PlannedHeal(64.37, 2, 1, 15264, true, 1003880),
                new PlannedHeal(64.37, 2, 6, 10159, true, 1003880),
                new PlannedHeal(64.37, 3, 1, 10161, true, 1002620),
                new PlannedHeal(64.37, 3, 6, 7567, true, 1002620),
                new PlannedHeal(64.37, 5, 6, 2181, true, 1002598),
                new PlannedHeal(64.46, 2, 5, 17527, true, 1003880),
                new PlannedHeal(64.46, 3, 5, 11667, true, 1002620),
                new PlannedHeal(64.46, 5, 5, 3362, true, 1002598),
                new PlannedHeal(64.50, 2, 3, 10730, true, 1003880),
                new PlannedHeal(64.50, 3, 3, 7142, true, 1002620),
                new PlannedHeal(64.55, 2, 2, 15060, true, 1003880),
                new PlannedHeal(64.55, 3, 2, 10024, true, 1002620),
                new PlannedHeal(64.55, 5, 2, 2888, true, 1002598),
                new PlannedHeal(64.82, 2, 4, 10876, true, 1003880),
                new PlannedHeal(64.82, 3, 4, 7239, true, 1002620),
                new PlannedHeal(64.86, 2, 0, 13310, true, 1003880),
                new PlannedHeal(64.86, 3, 0, 8860, true, 1002620),
                new PlannedHeal(64.86, 5, 0, 2487, true, 1002598),
                new PlannedHeal(64.95, 2, 7, 11255, true, 1003880),
                new PlannedHeal(64.95, 3, 7, 7491, true, 1002620),
                new PlannedHeal(67.41, 2, 1, 12891, true, 1003880),
                new PlannedHeal(67.41, 2, 6, 15973, true, 1003880),
                new PlannedHeal(67.41, 3, 1, 8580, true, 1002620),
                new PlannedHeal(67.41, 3, 6, 11899, true, 1002620),
                new PlannedHeal(67.45, 2, 5, 11439, true, 1003880),
                new PlannedHeal(67.45, 3, 5, 7614, true, 1002620),
                new PlannedHeal(67.49, 2, 3, 14875, true, 1003880),
                new PlannedHeal(67.49, 3, 3, 9902, true, 1002620),
                new PlannedHeal(67.54, 2, 2, 15079, true, 1003880),
                new PlannedHeal(67.54, 3, 2, 10037, true, 1002620),
                new PlannedHeal(67.85, 2, 4, 13877, true, 1003880),
                new PlannedHeal(67.85, 3, 4, 9237, true, 1002620),
                new PlannedHeal(67.90, 2, 0, 12559, true, 1003880),
                new PlannedHeal(67.90, 3, 0, 8360, true, 1002620),
                new PlannedHeal(67.94, 2, 7, 10979, true, 1003880),
                new PlannedHeal(67.94, 3, 7, 7308, true, 1002620),
                new PlannedHeal(70.22, 3, 3, 5591, false, 37034),
                new PlannedHeal(70.36, 3, 5, 9051, false, 37034),
                new PlannedHeal(70.40, 2, 1, 12539, true, 1003880),
                new PlannedHeal(70.49, 3, 4, 5704, false, 37034),
                new PlannedHeal(70.62, 3, 7, 5867, false, 37034),
                new PlannedHeal(70.76, 3, 2, 5567, false, 37034),
                new PlannedHeal(70.89, 3, 0, 5637, false, 37034),
                new PlannedHeal(71.02, 3, 1, 5737, false, 37034),
                new PlannedHeal(71.16, 3, 6, 5826, false, 37034),
                new PlannedHeal(72.27, 2, 2, 14363, false, 37010),
                new PlannedHeal(72.40, 2, 7, 14757, false, 37010),
                new PlannedHeal(72.54, 2, 6, 14298, false, 37010),
                new PlannedHeal(72.67, 2, 4, 22866, false, 37010),
                new PlannedHeal(72.81, 2, 5, 14569, false, 37010),
                new PlannedHeal(72.94, 2, 0, 23655, false, 37010),
                new PlannedHeal(73.08, 2, 1, 14635, false, 37010),
                new PlannedHeal(73.21, 2, 3, 23611, false, 37010),
                new PlannedHeal(73.39, 2, 1, 16298, true, 1003880),
                new PlannedHeal(73.39, 2, 6, 15478, true, 1003880),
                new PlannedHeal(73.43, 2, 5, 9719, true, 1003880),
                new PlannedHeal(73.48, 2, 3, 10549, true, 1003880),
                new PlannedHeal(73.52, 2, 2, 9895, true, 1003880),
                new PlannedHeal(73.83, 2, 4, 10456, true, 1003880),
                new PlannedHeal(73.88, 2, 0, 10486, true, 1003880),
                new PlannedHeal(73.92, 2, 7, 10244, true, 1003880),
                new PlannedHeal(76.38, 2, 1, 9835, true, 1003880),
                new PlannedHeal(76.38, 2, 6, 10286, true, 1003880),
                new PlannedHeal(76.47, 2, 3, 16064, true, 1003880),
                new PlannedHeal(76.47, 2, 5, 10557, true, 1003880),
                new PlannedHeal(76.55, 2, 2, 16915, true, 1003880),
                new PlannedHeal(76.82, 2, 4, 9775, true, 1003880),
                new PlannedHeal(76.86, 2, 0, 9994, true, 1003880),
                new PlannedHeal(76.95, 2, 7, 10364, true, 1003880),
                new PlannedHeal(79.41, 2, 1, 10437, true, 1003880),
                new PlannedHeal(79.41, 2, 6, 10318, true, 1003880),
                new PlannedHeal(79.41, 3, 1, 5850, true, 1002938),
                new PlannedHeal(79.41, 3, 6, 5783, true, 1002938),
                new PlannedHeal(79.45, 2, 5, 9690, true, 1003880),
                new PlannedHeal(79.45, 3, 5, 5431, true, 1002938),
                new PlannedHeal(79.50, 2, 3, 11795, true, 1003880),
                new PlannedHeal(79.50, 3, 3, 6610, true, 1002938),
                new PlannedHeal(79.54, 2, 2, 10113, true, 1003880),
                new PlannedHeal(79.54, 3, 2, 5668, true, 1002938),
                new PlannedHeal(79.54, 5, 2, 2171, true, 1002598),
                new PlannedHeal(79.58, 2, 2, 23361, false, 37010, 8, 0.13),
                new PlannedHeal(79.63, 4, 4, 1634, true, 1302),
                new PlannedHeal(79.72, 2, 6, 14383, false, 37010, 8, 0.27),
                new PlannedHeal(79.85, 2, 4, 23288, false, 37010, 8, 0.40),
                new PlannedHeal(79.85, 2, 4, 13826, true, 1003880),
                new PlannedHeal(79.85, 3, 4, 7749, true, 1002938),
                new PlannedHeal(79.85, 5, 4, 2968, true, 1002598),
                new PlannedHeal(79.90, 2, 0, 10098, true, 1003880),
                new PlannedHeal(79.90, 3, 0, 5659, true, 1002938),
                new PlannedHeal(79.90, 5, 0, 2168, true, 1002598),
                new PlannedHeal(79.94, -1, 7, 36401, false, 25863, 8, 0.49),
                new PlannedHeal(79.94, 2, 7, 12021, true, 1003880),
                new PlannedHeal(79.94, 3, 7, 6737, true, 1002938),
                new PlannedHeal(79.94, 5, 7, 2580, true, 1002598),
                new PlannedHeal(79.99, 2, 7, 14021, false, 37010, 8, 0.54),
                new PlannedHeal(80.08, -1, 1, 21864, false, 25863, 8, 0.62),
                new PlannedHeal(80.12, 2, 1, 14645, false, 37010, 8, 0.67),
                new PlannedHeal(80.21, -1, 2, 21776, false, 25863, 8, 0.76),
                new PlannedHeal(80.25, 2, 0, 14325, false, 37010, 8, 0.80),
                new PlannedHeal(80.25, 3, 0, 14060, true, 1003899),
                new PlannedHeal(80.25, 3, 1, 8550, true, 1003899),
                new PlannedHeal(80.25, 3, 2, 13652, true, 1003899),
                new PlannedHeal(80.25, 3, 3, 5573, false, 37034, 8, 0.80),
                new PlannedHeal(80.25, 3, 3, 8823, true, 1003899),
                new PlannedHeal(80.25, 3, 5, 8836, true, 1003899),
                new PlannedHeal(80.25, 3, 6, 8506, true, 1003899),
                new PlannedHeal(80.30, 7, 7, 1466, true, 1302),
                new PlannedHeal(80.34, -1, 6, 36346, false, 25863, 8, 0.89),
                new PlannedHeal(80.39, 2, 5, 14581, false, 37010, 8, 0.94),
                new PlannedHeal(80.39, 3, 5, 5872, false, 37034, 8, 0.94),
                new PlannedHeal(80.48, -1, 5, 22091, false, 25863, 8, 1.03),
                new PlannedHeal(80.52, 2, 3, 14465, false, 37010, 8, 1.07),
                new PlannedHeal(80.52, 3, 0, 9321, false, 37034, 8, 1.07),
                new PlannedHeal(80.61, -1, 4, 22651, false, 25863, 8, 1.16),
                new PlannedHeal(80.66, 3, 1, 5580, false, 37034, 8, 1.20),
                new PlannedHeal(80.79, 3, 6, 5850, false, 37034, 8, 1.34),
                new PlannedHeal(80.88, -1, 3, 21764, false, 25863, 8, 1.43),
                new PlannedHeal(80.92, 3, 2, 5808, false, 37034, 8, 1.47),
                new PlannedHeal(81.06, 3, 7, 8956, false, 37034, 8, 1.61),
                new PlannedHeal(81.19, 3, 4, 5762, false, 37034, 8, 1.74),
                new PlannedHeal(81.28, 3, 3, 1436, true, 1302),
                new PlannedHeal(81.59, 5, 5, 1549, true, 1302),
                new PlannedHeal(82.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(82.40, 2, 1, 10043, true, 1003880),
                new PlannedHeal(82.40, 2, 6, 13324, true, 1003880),
                new PlannedHeal(82.40, 3, 1, 5628, true, 1002938),
                new PlannedHeal(82.40, 3, 6, 7467, true, 1002938),
                new PlannedHeal(82.40, 5, 1, 2156, true, 1002598),
                new PlannedHeal(82.40, 5, 6, 2860, true, 1002598),
                new PlannedHeal(82.40, 6, 6, 1617, true, 1302),
                new PlannedHeal(82.44, 2, 5, 10408, true, 1003880),
                new PlannedHeal(82.44, 3, 5, 5833, true, 1002938),
                new PlannedHeal(82.44, 5, 5, 2234, true, 1002598),
                new PlannedHeal(82.49, 2, 3, 10166, true, 1003880),
                new PlannedHeal(82.49, 3, 3, 5698, true, 1002938),
                new PlannedHeal(82.49, 5, 3, 2182, true, 1002598),
                new PlannedHeal(82.53, 2, 2, 12255, true, 1003880),
                new PlannedHeal(82.53, 3, 2, 6868, true, 1002938),
                new PlannedHeal(82.53, 5, 2, 2631, true, 1002598),
                new PlannedHeal(82.58, 3, 0, 9634, true, 1002604),
                new PlannedHeal(82.58, 3, 0, 13392, true, 1003899),
                new PlannedHeal(82.58, 3, 1, 13553, true, 1003899),
                new PlannedHeal(82.58, 3, 2, 8818, true, 1003899),
                new PlannedHeal(82.58, 3, 3, 8615, true, 1003899),
                new PlannedHeal(82.58, 3, 4, 13894, true, 1003899),
                new PlannedHeal(82.58, 3, 5, 8706, true, 1003899),
                new PlannedHeal(82.58, 3, 6, 8811, true, 1003899),
                new PlannedHeal(82.58, 3, 7, 8373, true, 1003899),
                new PlannedHeal(82.84, 2, 4, 10441, true, 1003880),
                new PlannedHeal(82.84, 3, 4, 5852, true, 1002938),
                new PlannedHeal(82.84, 5, 4, 2241, true, 1002598),
                new PlannedHeal(82.89, 2, 0, 10506, true, 1003880),
                new PlannedHeal(82.89, 3, 0, 5888, true, 1002938),
                new PlannedHeal(82.89, 5, 0, 2255, true, 1002598),
                new PlannedHeal(82.93, 2, 7, 9808, true, 1003880),
                new PlannedHeal(82.93, 3, 7, 5497, true, 1002938),
                new PlannedHeal(82.93, 5, 7, 2105, true, 1002598),
                new PlannedHeal(84.98, 3, 0, 15436, true, 1002604),
                new PlannedHeal(84.98, 3, 0, 8414, true, 1003899),
                new PlannedHeal(84.98, 3, 1, 13664, true, 1003899),
                new PlannedHeal(84.98, 3, 2, 13672, true, 1003899),
                new PlannedHeal(84.98, 3, 3, 14058, true, 1003899),
                new PlannedHeal(84.98, 3, 4, 8547, true, 1003899),
                new PlannedHeal(84.98, 3, 5, 13621, true, 1003899),
                new PlannedHeal(84.98, 3, 6, 8786, true, 1003899),
                new PlannedHeal(84.98, 3, 7, 8522, true, 1003899),
                new PlannedHeal(85.21, 1, 1, 17568, false, 3540),
                new PlannedHeal(85.34, 1, 3, 17251, false, 3540, 9, -1.96),
                new PlannedHeal(85.38, 2, 1, 9997, true, 1003880),
                new PlannedHeal(85.38, 2, 6, 13501, true, 1003880),
                new PlannedHeal(85.38, 3, 1, 5603, true, 1002938),
                new PlannedHeal(85.38, 3, 6, 7567, true, 1002938),
                new PlannedHeal(85.38, 5, 1, 2146, true, 1002598),
                new PlannedHeal(85.38, 5, 6, 2898, true, 1002598),
                new PlannedHeal(85.43, 2, 5, 10235, true, 1003880),
                new PlannedHeal(85.43, 3, 5, 5736, true, 1002938),
                new PlannedHeal(85.43, 5, 5, 2197, true, 1002598),
                new PlannedHeal(85.47, 1, 4, 27546, false, 3540, 9, -1.83),
                new PlannedHeal(85.47, 2, 3, 11849, true, 1003880),
                new PlannedHeal(85.47, 3, 3, 6641, true, 1002938),
                new PlannedHeal(85.47, 5, 3, 2543, true, 1002598),
                new PlannedHeal(85.52, 2, 2, 11926, true, 1003880),
                new PlannedHeal(85.52, 3, 2, 6684, true, 1002938),
                new PlannedHeal(85.52, 5, 2, 2560, true, 1002598),
                new PlannedHeal(85.61, 1, 5, 17088, false, 3540, 9, -1.69),
                new PlannedHeal(85.74, 1, 7, 16986, false, 3540, 9, -1.56),
                new PlannedHeal(85.83, 2, 4, 10485, true, 1003880),
                new PlannedHeal(85.83, 3, 4, 5876, true, 1002938),
                new PlannedHeal(85.83, 5, 4, 2250, true, 1002598),
                new PlannedHeal(85.87, 1, 6, 17606, false, 3540, 9, -1.43),
                new PlannedHeal(85.87, 2, 0, 15250, true, 1003880),
                new PlannedHeal(85.87, 3, 0, 8547, true, 1002938),
                new PlannedHeal(85.87, 5, 0, 3274, true, 1002598),
                new PlannedHeal(85.92, 2, 7, 11904, true, 1003880),
                new PlannedHeal(85.92, 3, 7, 6671, true, 1002938),
                new PlannedHeal(85.92, 5, 7, 2555, true, 1002598),
                new PlannedHeal(86.01, 1, 2, 28196, false, 3540, 9, -1.29),
                new PlannedHeal(86.14, 1, 0, 17249, false, 3540, 9, -1.16),
                new PlannedHeal(86.37, 0, 0, 21751, false, 3643, 9, -0.93),
                new PlannedHeal(86.54, 0, 0, 13200, false, 3632, 9, -0.76),
                new PlannedHeal(87.48, 3, 0, 10027, true, 1002604),
                new PlannedHeal(87.48, 3, 0, 8652, true, 1003899),
                new PlannedHeal(87.48, 3, 1, 13433, true, 1003899),
                new PlannedHeal(87.48, 3, 2, 8530, true, 1003899),
                new PlannedHeal(87.48, 3, 3, 8418, true, 1003899),
                new PlannedHeal(87.48, 3, 4, 13596, true, 1003899),
                new PlannedHeal(87.48, 3, 5, 8793, true, 1003899),
                new PlannedHeal(87.48, 3, 6, 8452, true, 1003899),
                new PlannedHeal(87.48, 3, 7, 13495, true, 1003899),
                new PlannedHeal(87.57, 5, 5, 1628, true, 1302),
                new PlannedHeal(88.01, 2, 2, 22610, false, 3571, 9, 0.71),
                new PlannedHeal(88.10, -1, 1, 22855, false, 25863, 9, 0.80),
                new PlannedHeal(88.23, -1, 5, 22553, false, 25863, 9, 0.93),
                new PlannedHeal(88.28, 2, 3, 23466, false, 3571, 9, 0.98),
                new PlannedHeal(88.37, 2, 1, 10123, true, 1003880),
                new PlannedHeal(88.37, 2, 6, 10495, true, 1003880),
                new PlannedHeal(88.37, 3, 1, 5673, true, 1002938),
                new PlannedHeal(88.37, 3, 6, 5882, true, 1002938),
                new PlannedHeal(88.37, 5, 1, 2173, true, 1002598),
                new PlannedHeal(88.37, 5, 6, 2253, true, 1002598),
                new PlannedHeal(88.41, 6, 6, 1617, true, 1302),
                new PlannedHeal(88.46, 2, 5, 10157, true, 1003880),
                new PlannedHeal(88.46, 3, 5, 5692, true, 1002938),
                new PlannedHeal(88.46, 5, 5, 2180, true, 1002598),
                new PlannedHeal(88.50, -1, 4, 22553, false, 25863, 9, 1.20),
                new PlannedHeal(88.50, 2, 3, 13608, true, 1003880),
                new PlannedHeal(88.50, 3, 3, 7626, true, 1002938),
                new PlannedHeal(88.50, 5, 3, 2921, true, 1002598),
                new PlannedHeal(88.55, 2, 1, 22422, false, 3571, 9, 1.25),
                new PlannedHeal(88.55, 2, 2, 12133, true, 1003880),
                new PlannedHeal(88.55, 3, 2, 6800, true, 1002938),
                new PlannedHeal(88.55, 5, 2, 2604, true, 1002598),
                new PlannedHeal(88.64, -1, 3, 22618, false, 25863, 9, 1.34),
                new PlannedHeal(88.68, 2, 5, 37299, false, 3571, 9, 1.38),
                new PlannedHeal(88.77, -1, 6, 22771, false, 25863, 9, 1.47),
                new PlannedHeal(88.81, 2, 4, 10276, true, 1003880),
                new PlannedHeal(88.81, 3, 4, 5759, true, 1002938),
                new PlannedHeal(88.81, 5, 4, 2206, true, 1002598),
                new PlannedHeal(88.90, -1, 7, 22733, false, 25863, 9, 1.60),
                new PlannedHeal(88.90, 2, 0, 10308, true, 1003880),
                new PlannedHeal(88.90, 3, 0, 5777, true, 1002938),
                new PlannedHeal(88.90, 5, 0, 2212, true, 1002598),
                new PlannedHeal(88.95, 2, 6, 37505, false, 3571, 9, 1.65),
                new PlannedHeal(88.95, 2, 7, 9993, true, 1003880),
                new PlannedHeal(88.95, 3, 7, 5600, true, 1002938),
                new PlannedHeal(88.95, 5, 7, 2145, true, 1002598),
                new PlannedHeal(88.99, 3, 0, 9823, true, 1002604),
                new PlannedHeal(88.99, 3, 0, 8721, true, 1003899),
                new PlannedHeal(88.99, 3, 1, 8677, true, 1003899),
                new PlannedHeal(88.99, 3, 2, 13798, true, 1003899),
                new PlannedHeal(88.99, 3, 3, 8590, true, 1003899),
                new PlannedHeal(88.99, 3, 4, 13469, true, 1003899),
                new PlannedHeal(88.99, 3, 5, 13719, true, 1003899),
                new PlannedHeal(88.99, 3, 6, 8600, true, 1003899),
                new PlannedHeal(88.99, 3, 7, 8646, true, 1003899),
                new PlannedHeal(89.04, -1, 2, 22184, false, 25863, 9, 1.74),
                new PlannedHeal(89.08, 2, 7, 23400, false, 3571, 9, 1.78),
                new PlannedHeal(91.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(91.40, 2, 1, 13798, true, 1003880),
                new PlannedHeal(91.40, 2, 6, 9908, true, 1003880),
                new PlannedHeal(91.40, 3, 1, 7733, true, 1002938),
                new PlannedHeal(91.40, 3, 6, 5553, true, 1002938),
                new PlannedHeal(91.40, 5, 1, 2961, true, 1002598),
                new PlannedHeal(91.40, 5, 6, 2127, true, 1002598),
                new PlannedHeal(91.44, 2, 5, 12291, true, 1003880),
                new PlannedHeal(91.44, 3, 5, 6888, true, 1002938),
                new PlannedHeal(91.44, 5, 5, 2638, true, 1002598),
                new PlannedHeal(91.49, 2, 3, 10230, true, 1003880),
                new PlannedHeal(91.49, 3, 3, 5733, true, 1002938),
                new PlannedHeal(91.49, 5, 3, 2196, true, 1002598),
                new PlannedHeal(91.53, 2, 2, 12275, true, 1003880),
                new PlannedHeal(91.53, 3, 2, 6880, true, 1002938),
                new PlannedHeal(91.53, 5, 2, 2635, true, 1002598),
                new PlannedHeal(91.62, 4, 4, 1634, true, 1302),
                new PlannedHeal(91.84, 2, 4, 10397, true, 1003880),
                new PlannedHeal(91.84, 3, 4, 5827, true, 1002938),
                new PlannedHeal(91.84, 5, 4, 2232, true, 1002598),
                new PlannedHeal(91.89, 2, 0, 10142, true, 1003880),
                new PlannedHeal(91.89, 3, 0, 5684, true, 1002938),
                new PlannedHeal(91.89, 5, 0, 2177, true, 1002598),
                new PlannedHeal(91.93, 2, 7, 10435, true, 1003880),
                new PlannedHeal(91.93, 3, 7, 5848, true, 1002938),
                new PlannedHeal(91.93, 5, 7, 2240, true, 1002598),
                new PlannedHeal(92.07, -1, 1, 34487, false, 25863),
                new PlannedHeal(92.20, -1, 4, 35796, false, 25863),
                new PlannedHeal(92.20, 4, 4, 8983, false, 1000116),
                new PlannedHeal(92.29, 7, 7, 1466, true, 1302),
                new PlannedHeal(92.33, -1, 5, 21983, false, 25863),
                new PlannedHeal(92.47, -1, 0, 35173, false, 25863),
                new PlannedHeal(92.51, 3, 0, 9763, true, 1002604),
                new PlannedHeal(92.51, 3, 0, 8406, true, 1003899),
                new PlannedHeal(92.51, 3, 1, 8424, true, 1003899),
                new PlannedHeal(92.51, 3, 2, 13832, true, 1003899),
                new PlannedHeal(92.51, 3, 3, 8489, true, 1003899),
                new PlannedHeal(92.51, 3, 4, 8614, true, 1003899),
                new PlannedHeal(92.51, 3, 5, 8823, true, 1003899),
                new PlannedHeal(92.51, 3, 6, 14037, true, 1003899),
                new PlannedHeal(92.51, 3, 7, 8714, true, 1003899),
                new PlannedHeal(92.60, -1, 3, 22294, false, 25863),
                new PlannedHeal(92.69, 2, 2, 1451, true, 1302),
                new PlannedHeal(92.73, -1, 6, 22532, false, 25863),
                new PlannedHeal(92.87, -1, 7, 35799, false, 25863),
                new PlannedHeal(93.00, -1, 2, 21671, false, 25863),
                new PlannedHeal(93.45, 2, 0, 6394, true, 1001911),
                new PlannedHeal(93.45, 2, 1, 6200, true, 1001911),
                new PlannedHeal(93.45, 2, 2, 6333, true, 1001911),
                new PlannedHeal(93.45, 2, 3, 6298, true, 1001911),
                new PlannedHeal(93.45, 2, 4, 6218, true, 1001911),
                new PlannedHeal(93.45, 2, 5, 10369, true, 1001911),
                new PlannedHeal(93.45, 2, 6, 10140, true, 1001911),
                new PlannedHeal(93.45, 2, 7, 6530, true, 1001911),
                new PlannedHeal(94.38, 1, 1, 2331, true, 1302),
                new PlannedHeal(94.38, 2, 1, 14523, true, 1003880),
                new PlannedHeal(94.38, 2, 6, 10071, true, 1003880),
                new PlannedHeal(94.38, 5, 1, 3118, true, 1002598),
                new PlannedHeal(94.38, 5, 6, 2162, true, 1002598),
                new PlannedHeal(94.43, 2, 5, 9795, true, 1003880),
                new PlannedHeal(94.43, 5, 5, 2102, true, 1002598),
                new PlannedHeal(94.47, 2, 3, 15641, true, 1003880),
                new PlannedHeal(94.52, 2, 0, 10359, true, 1001911),
                new PlannedHeal(94.52, 2, 1, 6281, true, 1001911),
                new PlannedHeal(94.52, 2, 2, 10611, true, 1003880),
                new PlannedHeal(94.52, 2, 2, 6382, true, 1001911),
                new PlannedHeal(94.52, 2, 3, 10131, true, 1001911),
                new PlannedHeal(94.52, 2, 4, 6491, true, 1001911),
                new PlannedHeal(94.52, 2, 5, 6295, true, 1001911),
                new PlannedHeal(94.52, 2, 6, 6404, true, 1001911),
                new PlannedHeal(94.52, 2, 7, 10436, true, 1001911),
                new PlannedHeal(94.87, 2, 0, 9941, true, 1003880),
                new PlannedHeal(94.92, 2, 7, 16915, true, 1003880),
                new PlannedHeal(95.01, 3, 0, 10899, true, 1002604),
                new PlannedHeal(95.01, 3, 0, 9592, true, 1003899),
                new PlannedHeal(95.01, 3, 1, 15002, true, 1003899),
                new PlannedHeal(95.01, 3, 2, 9387, true, 1003899),
                new PlannedHeal(95.01, 3, 3, 9192, true, 1003899),
                new PlannedHeal(95.01, 3, 4, 15216, true, 1003899),
                new PlannedHeal(95.01, 3, 5, 9209, true, 1003899),
                new PlannedHeal(95.01, 3, 6, 9317, true, 1003899),
                new PlannedHeal(95.01, 3, 7, 9641, true, 1003899),
                new PlannedHeal(95.05, -1, 1, 39493, false, 25863),
                new PlannedHeal(95.18, -1, 4, 25045, false, 25863),
                new PlannedHeal(95.27, 7, 7, 1466, true, 1302),
                new PlannedHeal(95.32, -1, 5, 24346, false, 25863),
                new PlannedHeal(95.45, -1, 0, 24592, false, 25863),
                new PlannedHeal(95.58, -1, 3, 40128, false, 25863),
                new PlannedHeal(95.67, 3, 3, 25821, false, 24299),
                new PlannedHeal(95.72, -1, 6, 24506, false, 25863),
                new PlannedHeal(95.85, -1, 7, 38060, false, 25863),
                new PlannedHeal(95.94, 3, 2, 25881, false, 24299),
                new PlannedHeal(96.08, 3, 1, 25742, false, 24299),
                new PlannedHeal(96.34, 3, 4, 25850, false, 24299),
                new PlannedHeal(97.41, 6, 6, 1617, true, 1302),
                new PlannedHeal(97.55, -1, 5, 12362, false, 25864),
                new PlannedHeal(97.55, 2, 0, 9989, true, 1001911),
                new PlannedHeal(97.55, 2, 1, 9995, true, 1001911),
                new PlannedHeal(97.55, 2, 2, 10332, true, 1001911),
                new PlannedHeal(97.55, 2, 3, 6271, true, 1001911),
                new PlannedHeal(97.55, 2, 4, 6287, true, 1001911),
                new PlannedHeal(97.55, 2, 5, 10160, true, 1001911),
                new PlannedHeal(97.55, 2, 6, 10219, true, 1001911),
                new PlannedHeal(97.55, 2, 7, 6290, true, 1001911),
                new PlannedHeal(97.55, 3, 0, 16595, true, 1002604),
                new PlannedHeal(97.55, 3, 0, 9353, true, 1003899),
                new PlannedHeal(97.55, 3, 1, 14609, true, 1003899),
                new PlannedHeal(97.55, 3, 2, 14996, true, 1003899),
                new PlannedHeal(97.55, 3, 3, 9307, true, 1003899),
                new PlannedHeal(97.55, 3, 4, 9572, true, 1003899),
                new PlannedHeal(97.55, 3, 5, 9279, true, 1003899),
                new PlannedHeal(97.55, 3, 6, 15297, true, 1003899),
                new PlannedHeal(97.55, 3, 7, 15128, true, 1003899),
                new PlannedHeal(97.81, -1, 6, 12094, false, 25864),
                new PlannedHeal(98.08, -1, 2, 12117, false, 25864),
                new PlannedHeal(98.30, 7, 7, 1466, true, 1302),
                new PlannedHeal(98.70, 2, 2, 1451, true, 1302),
                new PlannedHeal(98.79, 4, 4, 8974, false, 1000116),
                new PlannedHeal(99.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(99.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(100.04, 3, 0, 10489, true, 1002604),
                new PlannedHeal(100.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(100.40, 6, 6, 1617, true, 1302),
                new PlannedHeal(100.53, 2, 2, 15734, false, 37010),
                new PlannedHeal(100.53, 2, 2, 10730, true, 1003880),
                new PlannedHeal(100.53, 2, 0, 6290, true, 1001911),
                new PlannedHeal(100.53, 2, 1, 6528, true, 1001911),
                new PlannedHeal(100.53, 2, 2, 6238, true, 1001911),
                new PlannedHeal(100.53, 2, 3, 6519, true, 1001911),
                new PlannedHeal(100.53, 2, 4, 9973, true, 1001911),
                new PlannedHeal(100.53, 2, 5, 6518, true, 1001911),
                new PlannedHeal(100.53, 2, 6, 6496, true, 1001911),
                new PlannedHeal(100.53, 2, 7, 6260, true, 1001911),
                new PlannedHeal(100.66, 2, 3, 16049, false, 37010),
                new PlannedHeal(100.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(100.80, 2, 0, 16104, false, 37010),
                new PlannedHeal(100.89, 2, 0, 11193, true, 1003880),
                new PlannedHeal(100.93, 2, 1, 26045, false, 37010),
                new PlannedHeal(101.06, 2, 4, 16315, false, 37010),
                new PlannedHeal(101.20, 2, 5, 24576, false, 37010),
                new PlannedHeal(101.29, 7, 7, 1466, true, 1302),
                new PlannedHeal(101.33, 2, 6, 24654, false, 37010),
                new PlannedHeal(101.46, 2, 7, 15683, false, 37010),
                new PlannedHeal(101.69, 2, 2, 1451, true, 1302),
                new PlannedHeal(102.31, 3, 3, 1436, true, 1302),
                new PlannedHeal(102.54, 0, 0, 2363, true, 1302),
                new PlannedHeal(102.54, 3, 0, 17428, true, 1002604),
                new PlannedHeal(102.58, 5, 5, 1628, true, 1302),
                new PlannedHeal(103.38, 1, 1, 2331, true, 1302),
                new PlannedHeal(103.38, 2, 1, 18245, true, 1003880),
                new PlannedHeal(103.38, 2, 6, 10829, true, 1003880),
                new PlannedHeal(103.38, 6, 6, 1617, true, 1302),
                new PlannedHeal(103.47, 2, 3, 17903, true, 1003880),
                new PlannedHeal(103.47, 2, 5, 18509, true, 1003880),
                new PlannedHeal(103.51, 2, 0, 6273, true, 1001911),
                new PlannedHeal(103.51, 2, 1, 6510, true, 1001911),
                new PlannedHeal(103.51, 2, 2, 11453, true, 1003880),
                new PlannedHeal(103.51, 2, 2, 6309, true, 1001911),
                new PlannedHeal(103.51, 2, 3, 10227, true, 1001911),
                new PlannedHeal(103.51, 2, 4, 6320, true, 1001911),
                new PlannedHeal(103.51, 2, 5, 6438, true, 1001911),
                new PlannedHeal(103.51, 2, 6, 10129, true, 1001911),
                new PlannedHeal(103.51, 2, 7, 10097, true, 1001911),
                new PlannedHeal(103.65, 4, 4, 1634, true, 1302),
                new PlannedHeal(103.82, 2, 4, 11406, true, 1003880),
                new PlannedHeal(103.87, 2, 0, 18336, true, 1003880),
                new PlannedHeal(103.91, 2, 7, 10718, true, 1003880),
                new PlannedHeal(104.27, 7, 7, 1466, true, 1302),
                new PlannedHeal(104.72, 2, 2, 1451, true, 1302),
                new PlannedHeal(105.30, 3, 3, 1436, true, 1302),
                new PlannedHeal(105.34, 3, 3, 6359, false, 37034, 10, -1.42),
                new PlannedHeal(105.47, 3, 0, 6405, false, 37034, 10, -1.29),
                new PlannedHeal(105.56, 5, 5, 1628, true, 1302),
                new PlannedHeal(105.61, 3, 4, 6365, false, 37034, 10, -1.16),
                new PlannedHeal(105.74, 3, 2, 6153, false, 37034, 10, -1.03),
                new PlannedHeal(105.83, 3, 3, 18937, false, 24310, 10, -0.94),
                new PlannedHeal(105.87, 3, 5, 6292, false, 37034, 10, -0.89),
                new PlannedHeal(105.96, 3, 0, 18825, false, 24310, 10, -0.80),
                new PlannedHeal(106.00, 3, 6, 6306, false, 37034, 10, -0.76),
                new PlannedHeal(106.09, 3, 2, 18607, false, 24310, 10, -0.67),
                new PlannedHeal(106.14, 3, 1, 6295, false, 37034, 10, -0.62),
                new PlannedHeal(106.23, 3, 4, 18953, false, 24310, 10, -0.53),
                new PlannedHeal(106.27, 3, 7, 10330, false, 37034, 10, -0.49),
                new PlannedHeal(106.36, 3, 5, 18762, false, 24310, 10, -0.40),
                new PlannedHeal(106.41, 2, 1, 18611, true, 1003880),
                new PlannedHeal(106.41, 2, 6, 11590, true, 1003880),
                new PlannedHeal(106.45, 2, 5, 17140, true, 1003880),
                new PlannedHeal(106.49, 2, 3, 11108, true, 1003880),
                new PlannedHeal(106.49, 3, 6, 19153, false, 24310, 10, -0.27),
                new PlannedHeal(106.54, 2, 0, 9950, true, 1001911),
                new PlannedHeal(106.54, 2, 1, 6473, true, 1001911),
                new PlannedHeal(106.54, 2, 2, 11663, true, 1003880),
                new PlannedHeal(106.54, 2, 2, 6451, true, 1001911),
                new PlannedHeal(106.54, 2, 3, 6507, true, 1001911),
                new PlannedHeal(106.54, 2, 4, 6380, true, 1001911),
                new PlannedHeal(106.54, 2, 5, 6189, true, 1001911),
                new PlannedHeal(106.54, 2, 6, 6329, true, 1001911),
                new PlannedHeal(106.54, 2, 7, 6517, true, 1001911),
                new PlannedHeal(106.63, 3, 1, 29953, false, 24310, 10, -0.14),
                new PlannedHeal(106.63, 4, 4, 1634, true, 1302),
                new PlannedHeal(106.76, 3, 7, 30860, false, 24310, 10, 0.00),
                new PlannedHeal(106.85, 2, 4, 11362, true, 1003880),
                new PlannedHeal(106.90, 2, 0, 18060, true, 1003880),
                new PlannedHeal(106.94, 2, 7, 11557, true, 1003880),
                new PlannedHeal(107.56, 3, 0, 10575, true, 1002604),
                new PlannedHeal(107.70, 2, 2, 1451, true, 1302),
                new PlannedHeal(108.32, 3, 3, 1436, true, 1302),
                new PlannedHeal(109.39, 2, 1, 11268, true, 1003880),
                new PlannedHeal(109.39, 2, 6, 10704, true, 1003880),
                new PlannedHeal(109.43, 2, 5, 11214, true, 1003880),
                new PlannedHeal(109.48, 2, 3, 11700, true, 1003880),
                new PlannedHeal(109.53, 2, 0, 6528, true, 1001911),
                new PlannedHeal(109.53, 2, 1, 6506, true, 1001911),
                new PlannedHeal(109.53, 2, 2, 11084, true, 1003880),
                new PlannedHeal(109.53, 2, 2, 9926, true, 1001911),
                new PlannedHeal(109.53, 2, 3, 9962, true, 1001911),
                new PlannedHeal(109.53, 2, 4, 10481, true, 1001911),
                new PlannedHeal(109.53, 2, 5, 6244, true, 1001911),
                new PlannedHeal(109.53, 2, 6, 6331, true, 1001911),
                new PlannedHeal(109.53, 2, 7, 10420, true, 1001911),
                new PlannedHeal(109.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(109.84, 2, 4, 11083, true, 1003880),
                new PlannedHeal(109.84, 5, 4, 2362, true, 1002598),
                new PlannedHeal(109.88, 2, 0, 11490, true, 1003880),
                new PlannedHeal(109.88, 5, 0, 2449, true, 1002598),
                new PlannedHeal(109.92, 2, 7, 16143, true, 1003880),
                new PlannedHeal(109.92, 5, 7, 3440, true, 1002598),
                new PlannedHeal(109.97, 3, 0, 10509, true, 1002604),
                new PlannedHeal(110.06, 3, 3, 36811, false, 27524, 11, 0.36),
                new PlannedHeal(110.19, 3, 4, 37156, false, 27524, 11, 0.49),
                new PlannedHeal(110.28, 7, 7, 1466, true, 1302),
                new PlannedHeal(110.33, 3, 2, 36869, false, 27524, 11, 0.62),
                new PlannedHeal(110.59, 3, 5, 60046, false, 27524, 11, 0.89),
                new PlannedHeal(110.86, 3, 6, 38064, false, 27524, 11, 1.16),
                new PlannedHeal(110.99, 3, 7, 38144, false, 27524, 11, 1.29),
                new PlannedHeal(112.37, 2, 1, 11591, true, 1003880),
                new PlannedHeal(112.37, 2, 6, 13319, true, 1003880),
                new PlannedHeal(112.37, 3, 1, 6360, true, 1002938),
                new PlannedHeal(112.37, 3, 6, 7308, true, 1002938),
                new PlannedHeal(112.37, 5, 1, 2470, true, 1002598),
                new PlannedHeal(112.37, 5, 6, 2838, true, 1002598),
                new PlannedHeal(112.37, 6, 6, 1617, true, 1302),
                new PlannedHeal(112.46, 2, 5, 11220, true, 1003880),
                new PlannedHeal(112.46, 3, 5, 6156, true, 1002938),
                new PlannedHeal(112.46, 5, 5, 2391, true, 1002598),
                new PlannedHeal(112.50, 2, 3, 11289, true, 1003880),
                new PlannedHeal(112.50, 3, 3, 6193, true, 1002938),
                new PlannedHeal(112.50, 5, 3, 2406, true, 1002598),
                new PlannedHeal(112.55, 2, 2, 15091, true, 1003880),
                new PlannedHeal(112.55, 3, 2, 8279, true, 1002938),
                new PlannedHeal(112.55, 5, 2, 3216, true, 1002598),
                new PlannedHeal(112.55, 2, 0, 10455, true, 1001911),
                new PlannedHeal(112.55, 2, 1, 6294, true, 1001911),
                new PlannedHeal(112.55, 2, 2, 6359, true, 1001911),
                new PlannedHeal(112.55, 2, 3, 6468, true, 1001911),
                new PlannedHeal(112.55, 2, 4, 6482, true, 1001911),
                new PlannedHeal(112.55, 2, 5, 6464, true, 1001911),
                new PlannedHeal(112.55, 2, 6, 6502, true, 1001911),
                new PlannedHeal(112.55, 2, 7, 6200, true, 1001911),
                new PlannedHeal(112.64, 4, 4, 1634, true, 1302),
                new PlannedHeal(112.68, 3, 0, 10912, true, 1002604),
                new PlannedHeal(112.82, 2, 4, 13326, true, 1003880),
                new PlannedHeal(112.82, 3, 4, 7311, true, 1002938),
                new PlannedHeal(112.82, 5, 4, 2840, true, 1002598),
                new PlannedHeal(112.86, 2, 0, 15089, true, 1003880),
                new PlannedHeal(112.86, 3, 0, 8279, true, 1002938),
                new PlannedHeal(112.86, 5, 0, 3215, true, 1002598),
                new PlannedHeal(112.95, 2, 7, 11045, true, 1003880),
                new PlannedHeal(112.95, 3, 7, 6060, true, 1002938),
                new PlannedHeal(112.95, 5, 7, 2354, true, 1002598),
                new PlannedHeal(113.71, 2, 2, 1451, true, 1302),
                new PlannedHeal(114.29, 0, 0, 15019, false, 3632, 13, -0.58),
                new PlannedHeal(114.29, 3, 3, 1436, true, 1302),
                new PlannedHeal(114.51, 0, 0, 2362, true, 1302),
                new PlannedHeal(115.04, 3, 0, 16580, true, 1002604),
                new PlannedHeal(115.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(115.40, 2, 1, 11373, true, 1003880),
                new PlannedHeal(115.40, 2, 6, 13532, true, 1003880),
                new PlannedHeal(115.40, 3, 1, 6239, true, 1002938),
                new PlannedHeal(115.40, 3, 6, 7425, true, 1002938),
                new PlannedHeal(115.40, 5, 1, 2424, true, 1002598),
                new PlannedHeal(115.40, 5, 6, 2884, true, 1002598),
                new PlannedHeal(115.40, 6, 6, 1617, true, 1302),
                new PlannedHeal(115.44, 2, 5, 11331, true, 1003880),
                new PlannedHeal(115.44, 3, 5, 6217, true, 1002938),
                new PlannedHeal(115.44, 5, 5, 2415, true, 1002598),
                new PlannedHeal(115.49, 2, 3, 11350, true, 1003880),
                new PlannedHeal(115.49, 3, 3, 6227, true, 1002938),
                new PlannedHeal(115.49, 5, 3, 2419, true, 1002598),
                new PlannedHeal(115.53, 2, 0, 6243, true, 1001911),
                new PlannedHeal(115.53, 2, 1, 6536, true, 1001911),
                new PlannedHeal(115.53, 2, 2, 6396, true, 1001911),
                new PlannedHeal(115.53, 2, 3, 6295, true, 1001911),
                new PlannedHeal(115.53, 2, 4, 10206, true, 1001911),
                new PlannedHeal(115.53, 2, 5, 6229, true, 1001911),
                new PlannedHeal(115.53, 2, 6, 6351, true, 1001911),
                new PlannedHeal(115.53, 2, 7, 6377, true, 1001911),
                new PlannedHeal(115.53, 3, 2, 6397, true, 1002938),
                new PlannedHeal(115.53, 5, 2, 2484, true, 1002598),
                new PlannedHeal(115.62, 4, 4, 1634, true, 1302),
                new PlannedHeal(115.85, 2, 4, 13769, true, 1003880),
                new PlannedHeal(115.85, 3, 4, 7555, true, 1002938),
                new PlannedHeal(115.85, 5, 4, 2934, true, 1002598),
                new PlannedHeal(115.89, 3, 0, 6314, true, 1002938),
                new PlannedHeal(115.89, 5, 0, 2452, true, 1002598),
                new PlannedHeal(115.93, 2, 7, 11506, true, 1003880),
                new PlannedHeal(115.93, 3, 7, 6313, true, 1002938),
                new PlannedHeal(115.93, 5, 7, 2452, true, 1002598),
                new PlannedHeal(116.25, 2, 2, 30129, false, 16534, 13, 1.38),
                new PlannedHeal(116.25, 2, 2, 13232, true, 1001219),
                new PlannedHeal(116.29, 7, 7, 1466, true, 1302),
                new PlannedHeal(116.38, 2, 4, 31218, false, 16534, 13, 1.52),
                new PlannedHeal(116.38, 2, 4, 12596, true, 1001219),
                new PlannedHeal(116.52, 2, 3, 48803, false, 16534, 13, 1.65),
                new PlannedHeal(116.52, 2, 3, 12929, true, 1001219),
                new PlannedHeal(116.65, 2, 0, 12176, true, 1001219),
                new PlannedHeal(116.78, 2, 7, 29796, false, 16534, 13, 1.92),
                new PlannedHeal(116.78, 2, 7, 12430, true, 1001219),
                new PlannedHeal(116.92, 2, 1, 30487, false, 16534, 13, 2.05),
                new PlannedHeal(116.92, 2, 1, 13305, true, 1001219),
                new PlannedHeal(117.05, 2, 5, 47843, false, 16534),
                new PlannedHeal(117.05, 2, 5, 13091, true, 1001219),
                new PlannedHeal(117.18, 2, 6, 30605, false, 16534),
                new PlannedHeal(117.18, 2, 6, 20454, true, 1001219),
                new PlannedHeal(117.85, 3, 3, 6282, false, 37034),
                new PlannedHeal(117.98, 3, 2, 6344, false, 37034),
                new PlannedHeal(118.12, 3, 5, 6296, false, 37034),
                new PlannedHeal(118.25, 3, 4, 10220, false, 37034),
                new PlannedHeal(118.39, 1, 1, 2331, true, 1302),
                new PlannedHeal(118.39, 3, 1, 6133, true, 1002938),
                new PlannedHeal(118.39, 3, 6, 10200, false, 37034),
                new PlannedHeal(118.39, 3, 6, 6415, true, 1002938),
                new PlannedHeal(118.39, 5, 1, 2383, true, 1002598),
                new PlannedHeal(118.39, 5, 6, 2491, true, 1002598),
                new PlannedHeal(118.43, 3, 5, 6079, true, 1002938),
                new PlannedHeal(118.43, 5, 5, 2361, true, 1002598),
                new PlannedHeal(118.48, 3, 3, 6046, true, 1002938),
                new PlannedHeal(118.48, 5, 3, 2348, true, 1002598),
                new PlannedHeal(118.52, 3, 2, 6099, true, 1002938),
                new PlannedHeal(118.52, 3, 7, 6281, false, 37034),
                new PlannedHeal(118.52, 5, 2, 2369, true, 1002598),
                new PlannedHeal(118.66, 3, 1, 6151, false, 37034),
                new PlannedHeal(118.79, 3, 0, 6383, false, 37034),
                new PlannedHeal(118.83, 3, 4, 6011, true, 1002938),
                new PlannedHeal(118.83, 5, 4, 2335, true, 1002598),
                new PlannedHeal(118.88, 3, 0, 6369, true, 1002938),
                new PlannedHeal(118.88, 5, 0, 2474, true, 1002598),
                new PlannedHeal(118.92, 3, 7, 6403, true, 1002938),
                new PlannedHeal(118.92, 5, 7, 2488, true, 1002598),
                new PlannedHeal(119.72, 2, 2, 1451, true, 1302),
                new PlannedHeal(120.13, 3, 0, 10989, true, 1002604),
                new PlannedHeal(121.38, 3, 1, 9161, true, 1002938),
                new PlannedHeal(121.38, 3, 6, 9155, true, 1002938),
                new PlannedHeal(121.38, 5, 1, 3558, true, 1002598),
                new PlannedHeal(121.38, 5, 6, 3556, true, 1002598),
                new PlannedHeal(121.47, 3, 3, 8908, true, 1002938),
                new PlannedHeal(121.47, 3, 5, 6474, true, 1002938),
                new PlannedHeal(121.47, 5, 3, 3460, true, 1002598),
                new PlannedHeal(121.47, 5, 5, 2514, true, 1002598),
                new PlannedHeal(121.56, 3, 2, 6334, true, 1002938),
                new PlannedHeal(121.56, 5, 2, 2460, true, 1002598),
                new PlannedHeal(121.82, 3, 4, 6080, true, 1002938),
                new PlannedHeal(121.82, 5, 4, 2362, true, 1002598),
                new PlannedHeal(121.87, 3, 0, 6233, true, 1002938),
                new PlannedHeal(121.87, 5, 0, 2421, true, 1002598),
                new PlannedHeal(121.91, 3, 7, 6297, true, 1002938),
                new PlannedHeal(121.91, 5, 7, 2446, true, 1002598),
                new PlannedHeal(122.62, 3, 0, 9645, true, 1002604),
                new PlannedHeal(123.56, 5, 5, 1628, true, 1302),
                new PlannedHeal(124.41, 2, 1, 11676, true, 1003904),
                new PlannedHeal(124.41, 2, 6, 13915, true, 1003904),
                new PlannedHeal(124.41, 3, 1, 6216, true, 1002938),
                new PlannedHeal(124.41, 3, 6, 7409, true, 1002938),
                new PlannedHeal(124.41, 5, 1, 2414, true, 1002598),
                new PlannedHeal(124.41, 5, 6, 2878, true, 1002598),
                new PlannedHeal(124.45, 2, 5, 13366, true, 1003904),
                new PlannedHeal(124.45, 3, 5, 7116, true, 1002938),
                new PlannedHeal(124.45, 5, 5, 2764, true, 1002598),
                new PlannedHeal(124.50, 2, 3, 15958, true, 1003904),
                new PlannedHeal(124.50, 3, 3, 8497, true, 1002938),
                new PlannedHeal(124.50, 5, 3, 3301, true, 1002598),
                new PlannedHeal(124.55, 2, 2, 11601, true, 1003904),
                new PlannedHeal(124.55, 3, 2, 6176, true, 1002938),
                new PlannedHeal(124.55, 5, 2, 2399, true, 1002598),
                new PlannedHeal(124.86, 2, 4, 13844, true, 1003904),
                new PlannedHeal(124.86, 3, 4, 7371, true, 1002938),
                new PlannedHeal(124.90, 2, 0, 11325, true, 1003904),
                new PlannedHeal(124.90, 3, 0, 6029, true, 1002938),
                new PlannedHeal(124.95, 2, 7, 14272, true, 1003904),
                new PlannedHeal(124.95, 3, 7, 7599, true, 1002938),
                new PlannedHeal(125.12, 3, 0, 9963, true, 1002604),
                new PlannedHeal(125.30, 7, 7, 1466, true, 1302),
                new PlannedHeal(126.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(127.39, 2, 1, 18926, true, 1003904),
                new PlannedHeal(127.39, 2, 6, 17721, true, 1003904),
                new PlannedHeal(127.39, 6, 6, 1139, true, 1302),
                new PlannedHeal(127.44, 2, 5, 11633, true, 1003904),
                new PlannedHeal(127.48, 2, 3, 12078, true, 1003904),
                new PlannedHeal(127.53, 2, 2, 17733, true, 1003904),
                new PlannedHeal(127.62, 3, 0, 9920, true, 1002604),
                new PlannedHeal(127.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(127.84, 2, 4, 11850, true, 1003904),
                new PlannedHeal(127.88, 2, 0, 11061, true, 1003904),
                new PlannedHeal(127.93, 2, 7, 17624, true, 1003904),
                new PlannedHeal(128.28, 7, 7, 1466, true, 1302),
                new PlannedHeal(128.69, 2, 2, 1451, true, 1302),
                new PlannedHeal(129.31, 3, 3, 1436, true, 1302),
                new PlannedHeal(129.58, 5, 5, 1628, true, 1302),
                new PlannedHeal(130.11, 3, 0, 9986, true, 1002604),
                new PlannedHeal(130.38, 2, 1, 17868, true, 1003904),
                new PlannedHeal(130.38, 2, 6, 11885, true, 1003904),
                new PlannedHeal(130.38, 6, 6, 1617, true, 1302),
                new PlannedHeal(130.47, 2, 3, 17707, true, 1003904),
                new PlannedHeal(130.47, 2, 5, 11987, true, 1003904),
                new PlannedHeal(130.51, 2, 2, 11033, true, 1003904),
                new PlannedHeal(130.64, 4, 4, 1634, true, 1302),
                new PlannedHeal(130.82, 2, 4, 11156, true, 1003904),
                new PlannedHeal(130.87, 2, 0, 18680, true, 1003904),
                new PlannedHeal(130.91, 2, 7, 18751, true, 1003904),
                new PlannedHeal(131.27, 7, 7, 1466, true, 1302),
                new PlannedHeal(131.62, 3, 0, 15660, true, 1002604),
                new PlannedHeal(131.71, 2, 2, 1451, true, 1302),
                new PlannedHeal(132.30, 3, 3, 1436, true, 1302),
                new PlannedHeal(132.57, 5, 5, 1628, true, 1302),
                new PlannedHeal(133.32, 3, 3, 10152, true, 1002643),
                new PlannedHeal(133.41, 2, 1, 12051, true, 1003904),
                new PlannedHeal(133.41, 2, 6, 17847, true, 1003904),
                new PlannedHeal(133.41, 3, 6, 12126, true, 1002620),
                new PlannedHeal(133.41, 6, 6, 1617, true, 1302),
                new PlannedHeal(133.46, 2, 5, 11424, true, 1003904),
                new PlannedHeal(133.46, 3, 5, 7761, true, 1002620),
                new PlannedHeal(133.50, 2, 3, 11605, true, 1003904),
                new PlannedHeal(133.50, 3, 3, 7885, true, 1002620),
                new PlannedHeal(133.54, 2, 2, 14905, true, 1003904),
                new PlannedHeal(133.54, 3, 2, 10126, true, 1002620),
                new PlannedHeal(133.63, 4, 4, 1634, true, 1302),
                new PlannedHeal(133.86, 2, 4, 11405, true, 1003904),
                new PlannedHeal(133.86, 3, 4, 7749, true, 1002620),
                new PlannedHeal(133.90, 2, 0, 11437, true, 1003904),
                new PlannedHeal(133.90, 3, 0, 7770, true, 1002620),
                new PlannedHeal(133.94, 2, 7, 11136, true, 1003904),
                new PlannedHeal(133.94, 3, 7, 7565, true, 1002620),
                new PlannedHeal(134.12, 3, 1, 30007, true, 1002643),
                new PlannedHeal(134.30, 7, 7, 1466, true, 1302),
                new PlannedHeal(134.71, 2, 2, 1451, true, 1302),
                new PlannedHeal(135.11, 3, 0, 10719, true, 1002604),
                new PlannedHeal(135.29, 3, 3, 1436, true, 1302),
                new PlannedHeal(135.51, 0, 0, 2362, true, 1302),
                new PlannedHeal(135.55, 5, 5, 1628, true, 1302),
                new PlannedHeal(136.09, 2, 2, 26046, false, 3571),
                new PlannedHeal(136.35, 2, 3, 26020, false, 3571),
                new PlannedHeal(136.40, 2, 1, 11684, true, 1003904),
                new PlannedHeal(136.40, 2, 6, 11438, true, 1003904),
                new PlannedHeal(136.40, 3, 1, 7937, true, 1002620),
                new PlannedHeal(136.40, 3, 6, 7771, true, 1002620),
                new PlannedHeal(136.40, 6, 6, 1617, true, 1302),
                new PlannedHeal(136.45, 2, 5, 11405, true, 1003904),
                new PlannedHeal(136.45, 3, 5, 7748, true, 1002620),
                new PlannedHeal(136.49, 2, 3, 14176, true, 1003904),
                new PlannedHeal(136.49, 2, 6, 25826, false, 3571),
                new PlannedHeal(136.49, 3, 3, 9631, true, 1002620),
                new PlannedHeal(136.53, 2, 2, 15395, true, 1003904),
                new PlannedHeal(136.53, 3, 2, 10460, true, 1002620),
                new PlannedHeal(136.62, 2, 4, 25779, false, 3571),
                new PlannedHeal(136.62, 4, 4, 1634, true, 1302),
                new PlannedHeal(136.76, 2, 5, 39526, false, 3571),
                new PlannedHeal(136.85, 2, 4, 11240, true, 1003904),
                new PlannedHeal(136.85, 3, 4, 7636, true, 1002620),
                new PlannedHeal(136.89, 2, 0, 13940, true, 1003904),
                new PlannedHeal(136.89, 2, 7, 25699, false, 3571),
                new PlannedHeal(136.89, 3, 0, 9471, true, 1002620),
                new PlannedHeal(136.94, 2, 7, 11832, true, 1003904),
                new PlannedHeal(136.94, 3, 7, 8039, true, 1002620),
                new PlannedHeal(137.16, 2, 0, 39589, false, 3571),
                new PlannedHeal(137.29, 7, 7, 1466, true, 1302),
                new PlannedHeal(137.61, 3, 0, 10430, true, 1002604),
                new PlannedHeal(137.70, 2, 2, 1045, true, 1302),
                new PlannedHeal(138.32, 3, 3, 1436, true, 1302),
                new PlannedHeal(138.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(139.17, 3, 0, 10557, true, 1002604),
                new PlannedHeal(139.39, 2, 1, 6824, true, 1003904),
                new PlannedHeal(139.39, 3, 1, 4636, true, 1002620),
                new PlannedHeal(139.39, 3, 6, 11941, true, 1002620),
                new PlannedHeal(139.39, 6, 6, 1617, true, 1302),
                new PlannedHeal(139.43, 3, 5, 12288, true, 1002620),
                new PlannedHeal(139.48, 3, 3, 7128, true, 1002620),
                new PlannedHeal(139.52, 3, 2, 12082, true, 1002620),
                new PlannedHeal(139.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(139.83, 3, 4, 7363, true, 1002620),
                new PlannedHeal(139.88, 2, 0, 4416, true, 1003904),
                new PlannedHeal(139.88, 3, 0, 3000, true, 1002620),
                new PlannedHeal(139.92, 3, 7, 7382, true, 1002620),
                new PlannedHeal(140.01, 3, 3, 25012, false, 24299),
                new PlannedHeal(140.15, 3, 5, 25796, false, 24299),
                new PlannedHeal(140.68, 3, 4, 25957, false, 24299),
                new PlannedHeal(140.95, 3, 1, 25423, false, 24299),
                new PlannedHeal(142.38, 3, 1, 7304, true, 1002620),
                new PlannedHeal(142.38, 3, 6, 7093, true, 1002620),
                new PlannedHeal(142.47, 3, 3, 7268, true, 1002620),
                new PlannedHeal(142.47, 3, 5, 7543, true, 1002620),
                new PlannedHeal(142.51, 3, 2, 7399, true, 1002620),
                new PlannedHeal(142.69, 3, 0, 10742, true, 1002604),
                new PlannedHeal(142.82, 3, 4, 7592, true, 1002620),
                new PlannedHeal(142.87, 3, 0, 11894, true, 1002620),
                new PlannedHeal(142.91, 3, 7, 7271, true, 1002620),
                new PlannedHeal(144.78, 4, 4, 11710, false, 1000116, 16, -1.83),
                new PlannedHeal(145.28, 3, 0, 11008, true, 1002604),
                new PlannedHeal(145.41, 1, 1, 14230, true, 1002676),
                new PlannedHeal(145.41, 3, 1, 8960, true, 1002620),
                new PlannedHeal(145.41, 3, 6, 11898, true, 1002620),
                new PlannedHeal(145.45, 3, 5, 7394, true, 1002620),
                new PlannedHeal(145.50, 3, 3, 7553, true, 1002620),
                new PlannedHeal(145.54, 3, 2, 12154, true, 1002620),
                new PlannedHeal(145.85, 3, 4, 7506, true, 1002620),
                new PlannedHeal(145.90, 3, 0, 12044, true, 1002620),
                new PlannedHeal(145.94, 3, 7, 12304, true, 1002620),
                new PlannedHeal(146.70, 2, 2, 1451, true, 1302),
                new PlannedHeal(147.28, 3, 3, 1436, true, 1302),
                new PlannedHeal(147.33, 2, 2, 25160, false, 16534, 16, 0.72),
                new PlannedHeal(147.46, 2, 5, 25995, false, 16534, 16, 0.85),
                new PlannedHeal(147.50, 0, 0, 2362, true, 1302),
                new PlannedHeal(147.50, 1, 1, 30174, false, 7384, 16, 0.89),
                new PlannedHeal(147.59, 2, 6, 25319, false, 16534, 16, 0.98),
                new PlannedHeal(147.59, 5, 5, 1628, true, 1302),
                new PlannedHeal(147.64, 3, 0, 10466, true, 1002604),
                new PlannedHeal(147.72, 2, 3, 25338, false, 16534, 16, 1.11),
                new PlannedHeal(147.86, 2, 4, 25092, false, 16534, 16, 1.25),
                new PlannedHeal(147.99, 2, 0, 39578, false, 16534, 16, 1.38),
                new PlannedHeal(148.12, 2, 7, 25687, false, 16534, 16, 1.51),
                new PlannedHeal(148.35, 1, 1, 2331, true, 1302),
                new PlannedHeal(148.39, 1, 1, 16533, true, 1002676),
                new PlannedHeal(148.39, 3, 1, 10410, true, 1002620),
                new PlannedHeal(148.39, 6, 6, 1617, true, 1302),
                new PlannedHeal(148.66, 4, 4, 1634, true, 1302),
                new PlannedHeal(149.28, 7, 7, 1466, true, 1302),
                new PlannedHeal(149.69, 2, 2, 1451, true, 1302),
                new PlannedHeal(149.82, 2, 2, 23309, false, 16534),
                new PlannedHeal(150.00, 0, 0, 13646, false, 3632),
                new PlannedHeal(150.09, 2, 4, 23517, false, 16534),
                new PlannedHeal(150.13, 3, 0, 10015, true, 1002604),
                new PlannedHeal(150.22, 2, 5, 37057, false, 16534),
                new PlannedHeal(150.31, 3, 3, 1436, true, 1302),
                new PlannedHeal(150.35, 2, 0, 23712, false, 16534),
                new PlannedHeal(150.49, 2, 3, 23300, false, 16534),
                new PlannedHeal(150.53, 0, 0, 2362, true, 1302),
                new PlannedHeal(150.62, 2, 7, 36303, false, 16534),
                new PlannedHeal(150.76, 2, 6, 36071, false, 16534),
                new PlannedHeal(151.38, 1, 1, 11367, true, 1002676),
                new PlannedHeal(152.63, 3, 0, 9750, true, 1002604),
                new PlannedHeal(153.52, 0, 0, 2362, true, 1302),
                new PlannedHeal(154.37, 1, 1, 17924, true, 1002676),
                new PlannedHeal(155.13, 3, 0, 9960, true, 1002604),
            });

        /// <summary>
        /// P2（冰巫女）：零點＝四劍斬第一擊開始讀條 − 10.3 秒；到 P3 零點（那一場 267.43 秒）。
        /// 普攻 40176；出招 27 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝首領（17823）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P2 = new IncomingPhase(2, 0.84, // 出招間隔（秒）
            new uint[] { 40176 }, // 普攻：普攻（P2）
            new double[] { 15.29, 19.44, 36.04, 45.73, 47.25, 51.53, 55.59, 57.15, 58.71, 60.27, 83.88, 107.87, 117.86, 123.38, 132.71, 140.60, 142.16, 143.72, 145.28, 146.84, 149.61, 158.58, 161.79, 170.74, 190.02, 232.05, 234.10 },
            new PlannedStatus[]
            {
                new PlannedStatus(13.02, 0, 0, 810, 3.0f, 0), // MT → MT 行屍走肉
                new PlannedStatus(16.05, 0, 0, 811, 6.7f, 0, 0, 1, 0.76), // MT → MT 死而不僵
                new PlannedStatus(18.24, 3, 0, 2619, 13.5f, 0, 0, 2, -1.20), // H2 → MT 寄生清汁
                new PlannedStatus(19.18, 2, 0, 2708, 8.0f, 0, 0, 2, -0.27), // H1 → MT 水流幕
                new PlannedStatus(22.79, 0, 0, 3255, 3.3f, 0), // MT → MT 出死入生
                new PlannedStatus(26.76, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(26.89, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(27.03, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(27.16, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(27.30, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(27.43, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(27.43, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(27.56, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(27.70, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(28.68, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(30.82, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(30.95, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(31.09, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(31.22, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(31.35, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(31.49, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(31.62, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(31.76, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(31.89, 3, 0, 2609, 30.0f, 0, 20991), // H2 → MT 均衡預後
                new PlannedStatus(31.89, 3, 1, 2609, 30.0f, 0, 33343), // H2 → ST 均衡預後
                new PlannedStatus(31.89, 3, 2, 2609, 30.0f, 0, 32745), // H2 → H1 均衡預後
                new PlannedStatus(31.89, 3, 3, 2609, 30.0f, 0, 20901), // H2 → H2 均衡預後
                new PlannedStatus(31.89, 3, 4, 2609, 30.0f, 0, 20916), // H2 → D1 均衡預後
                new PlannedStatus(31.89, 3, 5, 2609, 30.0f, 0, 20649), // H2 → D2 均衡預後
                new PlannedStatus(31.89, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(31.89, 3, 7, 2609, 30.0f, 0, 32796), // H2 → D4 均衡預後
                new PlannedStatus(32.61, 4, -1, 1195, 15.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(42.48, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(42.48, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(42.48, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(42.48, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(42.48, 3, 4, 2609, 30.0f, 0, 35211), // H2 → D1 均衡預後
                new PlannedStatus(42.48, 3, 5, 2609, 30.0f, 0, 23133), // H2 → D2 均衡預後
                new PlannedStatus(42.48, 3, 6, 2609, 30.0f, 0, 23302), // H2 → D3 均衡預後
                new PlannedStatus(42.48, 3, 7, 2609, 30.0f, 0, 23047), // H2 → D4 均衡預後
                new PlannedStatus(47.70, 1, 0, 1362, 30.0f, 0, 0, 5, 0.45), // ST → MT 聖光幕簾
                new PlannedStatus(47.70, 1, 1, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → ST 聖光幕簾
                new PlannedStatus(47.70, 1, 2, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → H1 聖光幕簾
                new PlannedStatus(47.70, 1, 3, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → H2 聖光幕簾
                new PlannedStatus(47.70, 1, 4, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → D1 聖光幕簾
                new PlannedStatus(47.70, 1, 5, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → D2 聖光幕簾
                new PlannedStatus(47.70, 1, 6, 1362, 30.0f, 0, 23315, 5, 0.45), // ST → D3 聖光幕簾
                new PlannedStatus(47.70, 1, 7, 1362, 30.0f, 0, 0, 5, 0.45), // ST → D4 聖光幕簾
                new PlannedStatus(50.37, 0, 3, 1178, 7.0f, 0, 35920, 6, -1.16), // MT → H2 至黑之夜
                new PlannedStatus(50.91, 3, 0, 2609, 30.0f, 0, 0, 6, -0.62), // H2 → MT 均衡預後
                new PlannedStatus(50.91, 3, 1, 2609, 30.0f, 0, 0, 6, -0.62), // H2 → ST 均衡預後
                new PlannedStatus(50.91, 3, 2, 2609, 30.0f, 0, 44221, 6, -0.62), // H2 → H1 均衡預後
                new PlannedStatus(50.91, 3, 3, 2609, 30.0f, 0, 15435, 6, -0.62), // H2 → H2 均衡預後
                new PlannedStatus(50.91, 3, 4, 2609, 30.0f, 0, 34675, 6, -0.62), // H2 → D1 均衡預後
                new PlannedStatus(50.91, 3, 5, 2609, 30.0f, 0, 33980, 6, -0.62), // H2 → D2 均衡預後
                new PlannedStatus(50.91, 3, 6, 2609, 30.0f, 0, 33760, 6, -0.62), // H2 → D3 均衡預後
                new PlannedStatus(50.91, 3, 7, 2609, 30.0f, 0, 53611, 6, -0.62), // H2 → D4 均衡預後
                new PlannedStatus(51.35, 0, 2, 2682, 10.0f, 0, 0, 6, -0.18), // MT → H1 獻奉
                new PlannedStatus(51.49, 2, 2, 1219, 10.0f, 0, 0, 6, -0.04), // H1 → H1 全大赦（告解）
                new PlannedStatus(51.58, 5, 5, 2597, 5.0f, 0, 16286, 6, 0.04), // D2 → D2 神秘紋
                new PlannedStatus(51.62, 2, 5, 1219, 10.0f, 0, 0, 6, 0.09), // H1 → D2 全大赦（告解）
                new PlannedStatus(51.75, 2, 0, 1219, 10.0f, 0, 0, 6, 0.22), // H1 → MT 全大赦（告解）
                new PlannedStatus(51.89, 2, 6, 1219, 10.0f, 0, 0, 6, 0.36), // H1 → D3 全大赦（告解）
                new PlannedStatus(52.02, 2, 3, 1219, 10.0f, 0, 0, 6, 0.49), // H1 → H2 全大赦（告解）
                new PlannedStatus(52.16, 2, 4, 1219, 10.0f, 0, 0, 6, 0.63), // H1 → D1 全大赦（告解）
                new PlannedStatus(52.29, 2, 7, 1219, 10.0f, 0, 0, 6, 0.76), // H1 → D4 全大赦（告解）
                new PlannedStatus(52.42, 2, 1, 1219, 10.0f, 0, 0, 6, 0.89), // H1 → ST 全大赦（告解）
                new PlannedStatus(53.00, 6, 6, 1951, 15.0f, 0, 0, 6, 1.47), // D3 → D3 策動
                new PlannedStatus(53.14, 6, 2, 1951, 15.0f, 0, 0, 6, 1.60), // D3 → H1 策動
                new PlannedStatus(53.27, 6, 5, 1951, 15.0f, 0, 0, 6, 1.74), // D3 → D2 策動
                new PlannedStatus(53.40, 6, 0, 1951, 15.0f, 0, 0, 6, 1.87), // D3 → MT 策動
                new PlannedStatus(53.54, 6, 1, 1951, 15.0f, 0), // D3 → ST 策動
                new PlannedStatus(53.67, 6, 3, 1951, 15.0f, 0, 0, 7, -1.92), // D3 → H2 策動
                new PlannedStatus(53.81, 6, 4, 1951, 15.0f, 0, 0, 7, -1.78), // D3 → D1 策動
                new PlannedStatus(53.94, 6, 7, 1951, 15.0f, 0, 0, 7, -1.65), // D3 → D4 策動
                new PlannedStatus(56.30, 1, 7, 1174, 8.0f, 0, 0, 7, 0.71), // ST → D4 干預
                new PlannedStatus(56.30, 1, 7, 2675, 4.0f, 0, 0, 7, 0.71), // ST → D4 騎士的堅守
                new PlannedStatus(56.48, 3, 1, 2609, 30.0f, 0, 0, 8, -0.67), // H2 → ST 均衡預後
                new PlannedStatus(56.48, 3, 3, 2609, 30.0f, 0, 31993, 8, -0.67), // H2 → H2 均衡預後
                new PlannedStatus(56.48, 3, 4, 2609, 30.0f, 0, 20170, 8, -0.67), // H2 → D1 均衡預後
                new PlannedStatus(56.48, 3, 7, 2609, 30.0f, 0, 0, 8, -0.67), // H2 → D4 均衡預後
                new PlannedStatus(59.56, 3, 1, 2609, 30.0f, 0, 0, 10, -0.72), // H2 → ST 均衡預後
                new PlannedStatus(59.56, 3, 3, 2609, 30.0f, 0, 21193, 10, -0.72), // H2 → H2 均衡預後
                new PlannedStatus(59.56, 3, 4, 2609, 30.0f, 0, 20138, 10, -0.72), // H2 → D1 均衡預後
                new PlannedStatus(59.56, 3, 7, 2609, 30.0f, 0, 32799, 10, -0.72), // H2 → D4 均衡預後
                new PlannedStatus(73.34, 3, 0, 2609, 30.0f, 0, 20534), // H2 → MT 均衡預後
                new PlannedStatus(73.34, 3, 1, 2609, 30.0f, 0, 32569), // H2 → ST 均衡預後
                new PlannedStatus(73.34, 3, 2, 2609, 30.0f, 0, 32662), // H2 → H1 均衡預後
                new PlannedStatus(73.34, 3, 3, 2609, 30.0f, 0, 20379), // H2 → H2 均衡預後
                new PlannedStatus(73.34, 3, 4, 2609, 30.0f, 0, 31950), // H2 → D1 均衡預後
                new PlannedStatus(73.34, 3, 5, 2609, 30.0f, 0, 20451), // H2 → D2 均衡預後
                new PlannedStatus(73.34, 3, 6, 2609, 30.0f, 0, 20012), // H2 → D3 均衡預後
                new PlannedStatus(73.34, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(78.67, 6, -1, 860, 10.0f, 0), // D3 → 首領 武裝解除
                new PlannedStatus(80.19, 5, -1, 1195, 15.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(80.45, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(80.59, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(80.72, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(80.85, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(80.99, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(81.08, 1, -1, 1193, 15.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(81.12, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(81.25, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(81.39, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(81.79, 1, 0, 1176, 5.0f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 2, 1176, 5.0f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 3, 1176, 5.0f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 4, 1176, 5.0f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 5, 1176, 5.0f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 6, 1176, 5.0f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(81.79, 1, 7, 1176, 5.0f, 0), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(82.05, 5, 5, 2597, 5.0f, 0, 16286, 11, -1.82), // D2 → D2 神秘紋
                new PlannedStatus(96.80, 3, 0, 2609, 30.0f, 0, 43840), // H2 → MT 均衡預後
                new PlannedStatus(96.80, 3, 1, 2609, 30.0f, 0, 36817), // H2 → ST 均衡預後
                new PlannedStatus(96.80, 3, 2, 2609, 30.0f, 0, 35766), // H2 → H1 均衡預後
                new PlannedStatus(96.80, 3, 3, 2609, 30.0f, 0, 22564), // H2 → H2 均衡預後
                new PlannedStatus(96.80, 3, 4, 2609, 30.0f, 0, 22460), // H2 → D1 均衡預後
                new PlannedStatus(96.80, 3, 5, 2609, 30.0f, 0, 22320), // H2 → D2 均衡預後
                new PlannedStatus(96.80, 3, 6, 2609, 30.0f, 0, 22255), // H2 → D3 均衡預後
                new PlannedStatus(96.80, 3, 7, 2609, 30.0f, 0, 36676), // H2 → D4 均衡預後
                new PlannedStatus(97.51, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(97.51, 3, 0, 3365, 30.0f, 0, 23252), // H2 → MT 狀態 3365
                new PlannedStatus(97.51, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(97.51, 3, 1, 3365, 30.0f, 0, 18690), // H2 → ST 狀態 3365
                new PlannedStatus(97.51, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(97.51, 3, 2, 3365, 30.0f, 0, 19057), // H2 → H1 狀態 3365
                new PlannedStatus(97.51, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(97.51, 3, 3, 3365, 30.0f, 0, 19038), // H2 → H2 狀態 3365
                new PlannedStatus(97.51, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(97.51, 3, 4, 3365, 30.0f, 0, 18346), // H2 → D1 狀態 3365
                new PlannedStatus(97.51, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(97.51, 3, 5, 3365, 30.0f, 0, 30728), // H2 → D2 狀態 3365
                new PlannedStatus(97.51, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(97.51, 3, 6, 3365, 30.0f, 0, 18636), // H2 → D3 狀態 3365
                new PlannedStatus(97.51, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(97.51, 3, 7, 3365, 30.0f, 0, 18397), // H2 → D4 狀態 3365
                new PlannedStatus(98.45, 1, 0, 1174, 8.0f, 0), // ST → MT 干預
                new PlannedStatus(98.45, 1, 0, 2675, 4.0f, 0), // ST → MT 騎士的堅守
                new PlannedStatus(99.88, 3, 0, 2642, 14.4f, 0), // H2 → MT 狀態 2642
                new PlannedStatus(110.50, 3, 0, 2609, 30.0f, 0, 20804), // H2 → MT 均衡預後
                new PlannedStatus(110.50, 3, 1, 2609, 30.0f, 0, 32367), // H2 → ST 均衡預後
                new PlannedStatus(110.50, 3, 2, 2609, 30.0f, 0, 20696), // H2 → H1 均衡預後
                new PlannedStatus(110.50, 3, 3, 2609, 30.0f, 0, 33480), // H2 → H2 均衡預後
                new PlannedStatus(110.50, 3, 4, 2609, 30.0f, 0, 21027), // H2 → D1 均衡預後
                new PlannedStatus(110.50, 3, 5, 2609, 30.0f, 0, 20188), // H2 → D2 均衡預後
                new PlannedStatus(110.50, 3, 6, 2609, 30.0f, 0, 33822), // H2 → D3 均衡預後
                new PlannedStatus(110.50, 3, 7, 2609, 30.0f, 0, 21178), // H2 → D4 均衡預後
                new PlannedStatus(113.44, 2, 0, 1873, 4.4f, 0), // H1 → MT 節制
                new PlannedStatus(113.44, 2, 1, 1873, 4.4f, 0), // H1 → ST 節制
                new PlannedStatus(113.44, 2, 2, 1873, 4.4f, 0), // H1 → H1 節制
                new PlannedStatus(113.44, 2, 3, 1873, 4.4f, 0), // H1 → H2 節制
                new PlannedStatus(113.44, 2, 4, 1873, 4.4f, 0), // H1 → D1 節制
                new PlannedStatus(113.44, 2, 5, 1873, 4.4f, 0), // H1 → D2 節制
                new PlannedStatus(113.44, 2, 6, 1873, 4.4f, 0), // H1 → D3 節制
                new PlannedStatus(113.44, 2, 7, 1873, 4.4f, 0), // H1 → D4 節制
                new PlannedStatus(115.09, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(117.81, 2, 0, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → MT 節制
                new PlannedStatus(117.81, 2, 1, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → ST 節制
                new PlannedStatus(117.81, 2, 2, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → H1 節制
                new PlannedStatus(117.81, 2, 3, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → H2 節制
                new PlannedStatus(117.81, 2, 4, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → D1 節制
                new PlannedStatus(117.81, 2, 5, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → D2 節制
                new PlannedStatus(117.81, 2, 6, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → D3 節制
                new PlannedStatus(117.81, 2, 7, 1873, 3.0f, 0, 0, 13, -0.04), // H1 → D4 節制
                new PlannedStatus(120.81, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(120.81, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(120.81, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(120.81, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(120.81, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(120.81, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(120.81, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(120.81, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(120.89, 3, 0, 2609, 30.0f, 0, 32778), // H2 → MT 均衡預後
                new PlannedStatus(120.89, 3, 2, 2609, 30.0f, 0, 20584), // H2 → H1 均衡預後
                new PlannedStatus(120.89, 3, 3, 2609, 30.0f, 0, 20142), // H2 → H2 均衡預後
                new PlannedStatus(120.89, 3, 5, 2609, 30.0f, 0, 20008), // H2 → D2 均衡預後
                new PlannedStatus(120.89, 3, 6, 2609, 30.0f, 0, 20581), // H2 → D3 均衡預後
                new PlannedStatus(120.89, 3, 7, 2609, 30.0f, 0, 21225), // H2 → D4 均衡預後
                new PlannedStatus(122.45, 3, 3, 2618, 15.0f, 0, 0, 14, -0.94), // H2 → H2 堅角清汁
                new PlannedStatus(122.58, 3, 7, 2618, 15.0f, 0, 0, 14, -0.81), // H2 → D4 堅角清汁
                new PlannedStatus(122.71, 3, 2, 2618, 15.0f, 0, 0, 14, -0.67), // H2 → H1 堅角清汁
                new PlannedStatus(122.85, 3, 5, 2618, 15.0f, 0, 0, 14, -0.54), // H2 → D2 堅角清汁
                new PlannedStatus(122.98, 3, 0, 2618, 15.0f, 0, 0, 14, -0.40), // H2 → MT 堅角清汁
                new PlannedStatus(123.11, 3, 6, 2618, 15.0f, 0, 0, 14, -0.27), // H2 → D3 堅角清汁
                new PlannedStatus(123.25, 3, 4, 2618, 15.0f, 0, 0, 14, -0.13), // H2 → D1 堅角清汁
                new PlannedStatus(123.38, 3, 1, 2618, 15.0f, 0, 0, 14, 0.00), // H2 → ST 堅角清汁
                new PlannedStatus(123.69, 2, 2, 1219, 10.0f, 0, 0, 14, 0.31), // H1 → H1 全大赦（告解）
                new PlannedStatus(123.78, 2, 0, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → MT 節制
                new PlannedStatus(123.78, 2, 1, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → ST 節制
                new PlannedStatus(123.78, 2, 2, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → H1 節制
                new PlannedStatus(123.78, 2, 3, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → H2 節制
                new PlannedStatus(123.78, 2, 4, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → D1 節制
                new PlannedStatus(123.78, 2, 5, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → D2 節制
                new PlannedStatus(123.78, 2, 6, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → D3 節制
                new PlannedStatus(123.78, 2, 7, 1873, 3.0f, 0, 0, 14, 0.40), // H1 → D4 節制
                new PlannedStatus(123.83, 2, 6, 1219, 10.0f, 0, 0, 14, 0.44), // H1 → D3 全大赦（告解）
                new PlannedStatus(123.96, 2, 4, 1219, 10.0f, 0, 0, 14, 0.58), // H1 → D1 全大赦（告解）
                new PlannedStatus(124.09, 2, 1, 1219, 10.0f, 0, 0, 14, 0.71), // H1 → ST 全大赦（告解）
                new PlannedStatus(124.10, 3, 4, 2607, 30.0f, 0, 33231, 14, 0.71), // H2 → D1 均衡診斷
                new PlannedStatus(124.23, 2, 7, 1219, 10.0f, 0, 0, 14, 0.84), // H1 → D4 全大赦（告解）
                new PlannedStatus(124.36, 2, 3, 1219, 10.0f, 0, 0, 14, 0.98), // H1 → H2 全大赦（告解）
                new PlannedStatus(124.49, 2, 5, 1219, 10.0f, 0, 0, 14, 1.11), // H1 → D2 全大赦（告解）
                new PlannedStatus(124.63, 2, 0, 1219, 10.0f, 0, 0, 14, 1.25), // H1 → MT 全大赦（告解）
                new PlannedStatus(126.68, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(126.68, 3, 1, 2609, 30.0f, 0, 36756), // H2 → ST 均衡預後
                new PlannedStatus(126.68, 3, 2, 2609, 30.0f, 0, 36997), // H2 → H1 均衡預後
                new PlannedStatus(126.68, 3, 3, 2609, 30.0f, 0, 22802), // H2 → H2 均衡預後
                new PlannedStatus(126.68, 3, 5, 2609, 30.0f, 0, 22482), // H2 → D2 均衡預後
                new PlannedStatus(126.68, 3, 6, 2609, 30.0f, 0, 36716), // H2 → D3 均衡預後
                new PlannedStatus(126.68, 3, 7, 2609, 30.0f, 0, 22834), // H2 → D4 均衡預後
                new PlannedStatus(126.77, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(126.77, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(126.77, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(126.77, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(126.77, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(126.77, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(126.77, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(126.77, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(127.75, 2, 0, 3903, 10.0f, 0), // H1 → MT 狀態 3903
                new PlannedStatus(127.75, 2, 1, 3903, 10.0f, 0, 26977), // H1 → ST 狀態 3903
                new PlannedStatus(127.75, 2, 2, 3903, 10.0f, 0, 26977), // H1 → H1 狀態 3903
                new PlannedStatus(127.75, 2, 3, 3903, 10.0f, 0, 26977), // H1 → H2 狀態 3903
                new PlannedStatus(127.75, 2, 4, 3903, 10.0f, 0, 26977), // H1 → D1 狀態 3903
                new PlannedStatus(127.75, 2, 5, 3903, 10.0f, 0, 26977), // H1 → D2 狀態 3903
                new PlannedStatus(127.75, 2, 6, 3903, 10.0f, 0, 26977), // H1 → D3 狀態 3903
                new PlannedStatus(127.75, 2, 7, 3903, 10.0f, 0, 26977), // H1 → D4 狀態 3903
                new PlannedStatus(129.80, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(129.80, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(129.80, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(129.80, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(129.80, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(129.80, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(129.80, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(129.80, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(132.80, 2, 0, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → MT 節制
                new PlannedStatus(132.80, 2, 1, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → ST 節制
                new PlannedStatus(132.80, 2, 2, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → H1 節制
                new PlannedStatus(132.80, 2, 3, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → H2 節制
                new PlannedStatus(132.80, 2, 4, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → D1 節制
                new PlannedStatus(132.80, 2, 5, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → D2 節制
                new PlannedStatus(132.80, 2, 6, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → D3 節制
                new PlannedStatus(132.80, 2, 7, 1873, 5.0f, 0, 0, 15, 0.09), // H1 → D4 節制
                new PlannedStatus(134.31, 4, -1, 1195, 15.0f, 0, 0, 15, 1.60), // D1 → 首領 牽制
                new PlannedStatus(137.66, 1, 0, 1362, 30.0f, 0, 23315), // ST → MT 聖光幕簾
                new PlannedStatus(137.66, 1, 1, 1362, 30.0f, 0), // ST → ST 聖光幕簾
                new PlannedStatus(137.66, 1, 2, 1362, 30.0f, 0), // ST → H1 聖光幕簾
                new PlannedStatus(137.66, 1, 3, 1362, 30.0f, 0, 23315), // ST → H2 聖光幕簾
                new PlannedStatus(137.66, 1, 4, 1362, 30.0f, 0, 23315), // ST → D1 聖光幕簾
                new PlannedStatus(137.66, 1, 5, 1362, 30.0f, 0, 23315), // ST → D2 聖光幕簾
                new PlannedStatus(137.66, 1, 6, 1362, 30.0f, 0), // ST → D3 聖光幕簾
                new PlannedStatus(137.66, 1, 7, 1362, 30.0f, 0, 23315), // ST → D4 聖光幕簾
                new PlannedStatus(139.26, 3, 0, 2609, 30.0f, 0, 20977, 16, -1.34), // H2 → MT 均衡預後
                new PlannedStatus(139.26, 3, 1, 2609, 30.0f, 0, 0, 16, -1.34), // H2 → ST 均衡預後
                new PlannedStatus(139.26, 3, 2, 2609, 30.0f, 0, 0, 16, -1.34), // H2 → H1 均衡預後
                new PlannedStatus(139.26, 3, 3, 2609, 30.0f, 0, 33022, 16, -1.34), // H2 → H2 均衡預後
                new PlannedStatus(139.26, 3, 4, 2609, 30.0f, 0, 0, 16, -1.34), // H2 → D1 均衡預後
                new PlannedStatus(139.26, 3, 5, 2609, 30.0f, 0, 0, 16, -1.34), // H2 → D2 均衡預後
                new PlannedStatus(139.26, 3, 7, 2609, 30.0f, 0, 0, 16, -1.34), // H2 → D4 均衡預後
                new PlannedStatus(142.07, 5, 5, 2597, 5.0f, 0, 16286, 17, -0.09), // D2 → D2 神秘紋
                new PlannedStatus(148.76, 3, 2, 2609, 30.0f, 0, 0, 21, -0.85), // H2 → H1 均衡預後
                new PlannedStatus(148.76, 3, 3, 2609, 30.0f, 0, 21114, 21, -0.85), // H2 → H2 均衡預後
                new PlannedStatus(148.76, 3, 5, 2609, 30.0f, 0, 21099, 21, -0.85), // H2 → D2 均衡預後
                new PlannedStatus(148.76, 3, 6, 2609, 30.0f, 0, 20232, 21, -0.85), // H2 → D3 均衡預後
                new PlannedStatus(158.44, 3, 3, 2618, 15.0f, 0, 0, 22, -0.13), // H2 → H2 堅角清汁
                new PlannedStatus(158.58, 3, 6, 2618, 15.0f, 0, 0, 22, 0.00), // H2 → D3 堅角清汁
                new PlannedStatus(158.71, 3, 2, 2618, 15.0f, 0, 0, 22, 0.13), // H2 → H1 堅角清汁
                new PlannedStatus(158.84, 3, 7, 2618, 15.0f, 0, 0, 22, 0.27), // H2 → D4 堅角清汁
                new PlannedStatus(158.98, 3, 4, 2618, 15.0f, 0, 0, 22, 0.40), // H2 → D1 堅角清汁
                new PlannedStatus(159.11, 3, 5, 2618, 15.0f, 0, 0, 22, 0.53), // H2 → D2 堅角清汁
                new PlannedStatus(159.25, 3, 1, 2618, 15.0f, 0, 0, 22, 0.67), // H2 → ST 堅角清汁
                new PlannedStatus(159.38, 3, 0, 2618, 15.0f, 0, 0, 22, 0.80), // H2 → MT 堅角清汁
                new PlannedStatus(159.38, 6, 6, 1951, 15.0f, 0, 0, 22, 0.80), // D3 → D3 策動
                new PlannedStatus(159.38, 3, 0, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → MT 均衡預後
                new PlannedStatus(159.38, 3, 1, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → ST 均衡預後
                new PlannedStatus(159.38, 3, 2, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → H1 均衡預後
                new PlannedStatus(159.38, 3, 3, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → H2 均衡預後
                new PlannedStatus(159.38, 3, 4, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → D1 均衡預後
                new PlannedStatus(159.38, 3, 5, 2609, 30.0f, 0, 0, 22, 0.80), // H2 → D2 均衡預後
                new PlannedStatus(159.38, 3, 6, 2609, 30.0f, 0, 20782, 22, 0.80), // H2 → D3 均衡預後
                new PlannedStatus(159.38, 3, 7, 2609, 30.0f, 0, 20592, 22, 0.80), // H2 → D4 均衡預後
                new PlannedStatus(159.51, 6, 2, 1951, 15.0f, 0, 0, 22, 0.94), // D3 → H1 策動
                new PlannedStatus(159.65, 6, 3, 1951, 15.0f, 0, 0, 22, 1.07), // D3 → H2 策動
                new PlannedStatus(159.78, 6, 7, 1951, 15.0f, 0, 0, 22, 1.20), // D3 → D4 策動
                new PlannedStatus(159.91, 6, 1, 1951, 15.0f, 0, 0, 22, 1.34), // D3 → ST 策動
                new PlannedStatus(160.05, 6, 0, 1951, 15.0f, 0, 0, 22, 1.47), // D3 → MT 策動
                new PlannedStatus(160.18, 6, 5, 1951, 15.0f, 0, 0, 22, 1.60), // D3 → D2 策動
                new PlannedStatus(160.31, 6, 4, 1951, 15.0f, 0, 0, 23, -1.47), // D3 → D1 策動
                new PlannedStatus(162.72, 3, 0, 2609, 30.0f, 0, 20307, 23, 0.94), // H2 → MT 均衡預後
                new PlannedStatus(162.72, 3, 1, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → ST 均衡預後
                new PlannedStatus(162.72, 3, 2, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → H1 均衡預後
                new PlannedStatus(162.72, 3, 3, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → H2 均衡預後
                new PlannedStatus(162.72, 3, 4, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → D1 均衡預後
                new PlannedStatus(162.72, 3, 5, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → D2 均衡預後
                new PlannedStatus(162.72, 3, 6, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → D3 均衡預後
                new PlannedStatus(162.72, 3, 7, 2609, 30.0f, 0, 0, 23, 0.94), // H2 → D4 均衡預後
                new PlannedStatus(177.65, 3, 0, 2609, 30.0f, 0, 22978), // H2 → MT 均衡預後
                new PlannedStatus(177.65, 3, 1, 2609, 30.0f, 0, 36835), // H2 → ST 均衡預後
                new PlannedStatus(177.65, 3, 2, 2609, 30.0f, 0, 22701), // H2 → H1 均衡預後
                new PlannedStatus(177.65, 3, 3, 2609, 30.0f, 0, 37166), // H2 → H2 均衡預後
                new PlannedStatus(177.65, 3, 4, 2609, 30.0f, 0, 35128), // H2 → D1 均衡預後
                new PlannedStatus(177.65, 3, 5, 2609, 30.0f, 0, 22446), // H2 → D2 均衡預後
                new PlannedStatus(177.65, 3, 6, 2609, 30.0f, 0, 36637), // H2 → D3 均衡預後
                new PlannedStatus(177.65, 3, 7, 2609, 30.0f, 0, 36975), // H2 → D4 均衡預後
                new PlannedStatus(181.26, 5, -1, 1195, 15.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(182.15, 1, -1, 1193, 15.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(186.10, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(188.15, 5, 5, 2597, 5.0f, 0, 16286, 25, -1.87), // D2 → D2 神秘紋
                new PlannedStatus(189.18, 3, 3, 2618, 15.0f, 0, 0, 25, -0.85), // H2 → H2 堅角清汁
                new PlannedStatus(189.31, 3, 4, 2618, 15.0f, 0, 0, 25, -0.71), // H2 → D1 堅角清汁
                new PlannedStatus(189.44, 3, 2, 2618, 15.0f, 0, 0, 25, -0.58), // H2 → H1 堅角清汁
                new PlannedStatus(189.58, 3, 1, 2618, 15.0f, 0, 0, 25, -0.45), // H2 → ST 堅角清汁
                new PlannedStatus(189.71, 3, 7, 2618, 15.0f, 0, 0, 25, -0.31), // H2 → D4 堅角清汁
                new PlannedStatus(189.85, 3, 5, 2618, 15.0f, 0, 0, 25, -0.18), // H2 → D2 堅角清汁
                new PlannedStatus(189.98, 3, 0, 2618, 15.0f, 0, 0, 25, -0.04), // H2 → MT 堅角清汁
                new PlannedStatus(190.11, 3, 6, 2618, 15.0f, 0, 0, 25, 0.09), // H2 → D3 堅角清汁
                new PlannedStatus(224.77, 2, 5, 1218, 15.0f, 0, 32189), // H1 → D2 神祝禱
                new PlannedStatus(226.82, 2, 4, 1218, 15.0f, 0, 32189), // H1 → D1 神祝禱
                new PlannedStatus(256.10, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(256.10, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(256.10, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(256.10, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(256.10, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(256.10, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(256.10, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(256.10, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(257.61, 3, 3, 2618, 9.8f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(257.75, 3, 4, 2618, 9.7f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(257.88, 1, 0, 1176, 3.8f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 2, 1176, 3.8f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 3, 1176, 3.8f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 4, 1176, 3.8f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 5, 1176, 3.8f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 6, 1176, 3.8f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 1, 7, 1176, 3.8f, 0), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(257.88, 3, 5, 2618, 9.5f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(258.01, 3, 1, 2618, 9.4f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(258.15, 3, 0, 2618, 9.3f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(258.28, 3, 2, 2618, 9.1f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(258.41, 3, 7, 2618, 9.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(258.55, 3, 6, 2618, 8.9f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(261.66, 1, 0, 1176, 3.0f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 2, 1176, 3.0f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 3, 1176, 3.0f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 4, 1176, 3.0f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 5, 1176, 3.0f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 6, 1176, 3.0f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(261.66, 1, 7, 1176, 3.0f, 0), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 0, 1176, 2.8f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 2, 1176, 2.8f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 3, 1176, 2.8f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 4, 1176, 2.8f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 5, 1176, 2.8f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 6, 1176, 2.8f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(264.63, 1, 7, 1176, 2.8f, 0), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(266.05, 5, 5, 2597, 5.0f, 0), // D2 → D2 神秘紋
            },
            new PlannedCast[]
            {
                new PlannedCast(6.15, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(7.22, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(13.02, 0, 3638, 0), // MT 技能 3638
                new PlannedCast(15.03, 3, 24296, 3), // H2 技能 24296
                new PlannedCast(17.57, 3, 24303, 0), // H2 寄生清汁
                new PlannedCast(18.55, 2, 25861, 0), // H1 水流幕
                new PlannedCast(23.55, 2, 140, 0), // H1 技能 140
                new PlannedCast(26.09, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(26.81, 0, 7535, -1), // MT 雪仇
                new PlannedCast(27.52, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(28.06, 7, 7560, -1), // D4 昏亂
                new PlannedCast(28.46, 2, 3570, 0), // H1 神名
                new PlannedCast(30.02, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(31.89, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(32.07, 4, 7549, -1), // D1 牽制
                new PlannedCast(34.35, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(35.02, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(36.85, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(37.74, 2, 3571, -1), // H1 法令
                new PlannedCast(39.26, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(42.48, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(47.70, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(49.12, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(50.55, 0, 25754, 2), // MT 獻奉
                new PlannedCast(50.91, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(52.38, 6, 16889, -1), // D3 策動
                new PlannedCast(55.50, 1, 7382, 7), // ST 干預
                new PlannedCast(56.48, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(57.82, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(58.84, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(59.56, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(59.78, 6, 7541, 6), // D3 內丹
                new PlannedCast(61.03, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(64.95, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(73.34, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(73.52, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(79.65, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(79.65, 5, 7549, -1), // D2 牽制
                new PlannedCast(80.45, 1, 7535, -1), // ST 雪仇
                new PlannedCast(81.57, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(82.67, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(87.88, 2, 3571, -1), // H1 法令
                new PlannedCast(89.66, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(94.17, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(96.04, 4, 83, 4), // D1 龍劍
                new PlannedCast(96.66, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(96.80, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(97.51, 3, 24310, -1), // H2 整體論
                new PlannedCast(97.64, 1, 7382, 0), // ST 干預
                new PlannedCast(99.21, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(101.44, 4, 83, 4), // D1 龍劍
                new PlannedCast(105.68, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(110.50, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(112.15, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(112.82, 2, 16536, 2), // H1 節制
                new PlannedCast(114.47, 0, 7535, -1), // MT 雪仇
                new PlannedCast(115.67, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(120.89, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(121.65, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(122.09, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(122.40, 3, 24296, 4), // H2 技能 24296
                new PlannedCast(123.25, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(124.10, 3, 24291, 4), // H2 均衡診斷
                new PlannedCast(126.68, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(127.04, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(127.75, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(133.24, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(133.64, 2, 3571, -1), // H1 法令
                new PlannedCast(133.78, 4, 7549, -1), // D1 牽制
                new PlannedCast(135.74, 3, 24318, -1), // H2 魂靈風息
                new PlannedCast(136.32, 3, 27524, -1), // H2 魂靈風息
                new PlannedCast(137.66, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(139.13, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(139.26, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(147.96, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(148.76, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(156.17, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(157.64, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(158.62, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(158.75, 6, 16889, -1), // D3 策動
                new PlannedCast(159.38, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(160.14, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(161.07, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(162.72, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(168.29, 3, 24296, 7), // H2 技能 24296
                new PlannedCast(170.20, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(173.24, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(173.42, 4, 83, 4), // D1 龍劍
                new PlannedCast(174.00, 2, 3571, -1), // H1 法令
                new PlannedCast(175.74, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(177.65, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(177.70, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(178.27, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(180.72, 5, 7549, -1), // D2 牽制
                new PlannedCast(181.48, 1, 7535, -1), // ST 雪仇
                new PlannedCast(185.22, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(185.48, 7, 7560, -1), // D4 昏亂
                new PlannedCast(188.38, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(191.27, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(192.29, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(213.48, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(214.54, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(215.44, 2, 3571, -1), // H1 法令
                new PlannedCast(220.46, 4, 83, 4), // D1 龍劍
                new PlannedCast(223.97, 2, 7432, 5), // H1 神祝禱
                new PlannedCast(226.02, 2, 7432, 4), // H1 神祝禱
                new PlannedCast(227.94, 4, 83, 4), // D1 龍劍
                new PlannedCast(231.47, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(234.02, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(236.51, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(238.21, 3, 24296, 4), // H2 技能 24296
                new PlannedCast(238.48, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(241.15, 3, 24296, 5), // H2 技能 24296
                new PlannedCast(242.12, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(249.65, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(255.17, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(256.10, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(256.81, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(257.61, 2, 16534, -1), // H1 狂喜之心
            },
            new PlannedHeal[]
            {
                new PlannedHeal(3.30, 0, 0, 95803, true, 1003902),
                new PlannedHeal(5.17, 3, 0, 9920, true, 1002604),
                new PlannedHeal(7.58, 3, 0, 15951, true, 1002604),
                new PlannedHeal(7.62, 0, 0, 22527, false, 3643),
                new PlannedHeal(7.85, 0, 0, 13121, false, 3632),
                new PlannedHeal(10.08, 3, 0, 9674, true, 1002604),
                new PlannedHeal(12.57, 3, 0, 9935, true, 1002604),
                new PlannedHeal(15.07, 3, 0, 9516, true, 1002604),
                new PlannedHeal(15.78, 3, 3, 53828, false, 24296, 1, -0.27),
                new PlannedHeal(17.57, 3, 0, 9637, true, 1002604),
                new PlannedHeal(17.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(17.97, 0, 0, 66322, false, 1000811, 1, 1.92),
                new PlannedHeal(18.24, 3, 0, 40878, false, 24303),
                new PlannedHeal(20.07, 3, 0, 9732, true, 1002604),
                new PlannedHeal(20.47, 0, 0, 65814, false, 1000811, 2, 0.22),
                new PlannedHeal(20.78, 0, 0, 2362, true, 1302),
                new PlannedHeal(22.57, 3, 0, 15785, true, 1002604),
                new PlannedHeal(22.79, 0, 0, 65172, false, 1000811),
                new PlannedHeal(23.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(24.17, 2, 0, 236295, false, 140),
                new PlannedHeal(25.06, 3, 0, 15778, true, 1002604),
                new PlannedHeal(26.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(27.56, 3, 0, 9900, true, 1002604),
                new PlannedHeal(28.14, 0, 0, 13293, false, 3632),
                new PlannedHeal(28.99, 2, 0, 39179, false, 3570),
                new PlannedHeal(29.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(30.06, 3, 0, 9700, true, 1002604),
                new PlannedHeal(31.09, 3, 4, 8923, true, 1002938),
                new PlannedHeal(32.78, 0, 0, 2362, true, 1302),
                new PlannedHeal(32.83, 3, 3, 5806, false, 37034),
                new PlannedHeal(32.96, 3, 5, 5736, false, 37034),
                new PlannedHeal(33.10, 3, 4, 5810, false, 37034),
                new PlannedHeal(33.23, 3, 1, 9262, false, 37034),
                new PlannedHeal(33.37, 3, 2, 9096, false, 37034),
                new PlannedHeal(33.50, 3, 6, 8885, false, 37034),
                new PlannedHeal(33.63, 3, 1, 9043, true, 1002938),
                new PlannedHeal(33.63, 3, 6, 5815, true, 1002938),
                new PlannedHeal(33.63, 3, 7, 9110, false, 37034),
                new PlannedHeal(33.72, 3, 5, 5502, true, 1002938),
                new PlannedHeal(33.77, 3, 0, 5831, false, 37034),
                new PlannedHeal(33.77, 3, 3, 5638, true, 1002938),
                new PlannedHeal(33.81, 3, 2, 8841, true, 1002938),
                new PlannedHeal(34.08, 3, 4, 5937, true, 1002938),
                new PlannedHeal(34.13, 3, 0, 6001, true, 1002938),
                new PlannedHeal(34.17, 3, 7, 5887, true, 1002938),
                new PlannedHeal(35.06, 3, 0, 15625, true, 1002604),
                new PlannedHeal(36.67, 3, 1, 5908, true, 1002938),
                new PlannedHeal(36.67, 3, 6, 9051, true, 1002938),
                new PlannedHeal(36.72, 3, 5, 9006, true, 1002938),
                new PlannedHeal(36.76, 3, 3, 5507, true, 1002938),
                new PlannedHeal(36.80, 3, 2, 9468, true, 1002938),
                new PlannedHeal(37.07, 3, 4, 9253, true, 1002938),
                new PlannedHeal(37.16, 3, 0, 5967, true, 1002938),
                new PlannedHeal(37.21, 3, 7, 5493, true, 1002938),
                new PlannedHeal(37.57, 3, 0, 9488, true, 1002604),
                new PlannedHeal(37.57, 7, 7, 1466, true, 1302),
                new PlannedHeal(37.74, 1, 1, 16676, false, 25749, 3, 0.80),
                new PlannedHeal(37.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(38.55, 2, 2, 37009, false, 3571, 3, 1.61),
                new PlannedHeal(38.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(38.68, 2, 6, 23367, false, 3571, 3, 1.74),
                new PlannedHeal(38.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(38.82, 2, 5, 37436, false, 3571, 3, 1.88),
                new PlannedHeal(38.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(38.95, 2, 0, 23591, false, 3571, 3, 2.01),
                new PlannedHeal(39.08, 2, 1, 37198, false, 3571, 3, 2.15),
                new PlannedHeal(39.08, 3, 0, 9839, true, 1002604),
                new PlannedHeal(39.22, 2, 3, 36172, false, 3571, 3, 2.28),
                new PlannedHeal(39.35, 2, 7, 23546, false, 3571),
                new PlannedHeal(39.49, 2, 4, 23490, false, 3571),
                new PlannedHeal(39.67, 3, 1, 5926, true, 1002938),
                new PlannedHeal(39.67, 3, 6, 9400, true, 1002938),
                new PlannedHeal(39.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(39.71, 3, 5, 8763, true, 1002938),
                new PlannedHeal(39.76, 3, 3, 5859, true, 1002938),
                new PlannedHeal(39.80, 3, 2, 5588, true, 1002938),
                new PlannedHeal(39.85, 2, 2, 22763, false, 16534),
                new PlannedHeal(39.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(39.98, 2, 6, 37345, false, 16534),
                new PlannedHeal(40.11, 2, 5, 37683, false, 16534),
                new PlannedHeal(40.11, 3, 4, 5820, true, 1002938),
                new PlannedHeal(40.16, 3, 0, 5621, true, 1002938),
                new PlannedHeal(40.20, 3, 7, 5841, true, 1002938),
                new PlannedHeal(40.25, 2, 0, 22867, false, 16534),
                new PlannedHeal(40.52, 2, 3, 22713, false, 16534),
                new PlannedHeal(40.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(40.65, 2, 7, 22627, false, 16534),
                new PlannedHeal(40.78, 2, 4, 22713, false, 16534),
                new PlannedHeal(40.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(41.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(41.86, 5, 5, 1628, true, 1302),
                new PlannedHeal(42.66, 3, 1, 5568, true, 1002938),
                new PlannedHeal(42.66, 3, 1, 7402, true, 1002620),
                new PlannedHeal(42.66, 3, 6, 9059, true, 1002938),
                new PlannedHeal(42.66, 3, 6, 12042, true, 1002620),
                new PlannedHeal(42.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(42.70, 3, 5, 7714, true, 1002938),
                new PlannedHeal(42.70, 3, 5, 10253, true, 1002620),
                new PlannedHeal(42.75, 3, 3, 5576, true, 1002938),
                new PlannedHeal(42.75, 3, 3, 7412, true, 1002620),
                new PlannedHeal(42.79, 3, 2, 7259, true, 1002938),
                new PlannedHeal(42.79, 3, 2, 9649, true, 1002620),
                new PlannedHeal(42.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(43.10, 3, 4, 7458, true, 1002938),
                new PlannedHeal(43.10, 3, 4, 9914, true, 1002620),
                new PlannedHeal(43.15, 3, 0, 9125, true, 1002938),
                new PlannedHeal(43.15, 3, 0, 12129, true, 1002620),
                new PlannedHeal(43.19, 3, 7, 5613, true, 1002938),
                new PlannedHeal(43.19, 3, 7, 7462, true, 1002620),
                new PlannedHeal(43.41, 3, 3, 6441, false, 37034),
                new PlannedHeal(43.55, 3, 4, 9781, false, 37034),
                new PlannedHeal(43.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(43.68, 3, 1, 9781, false, 37034),
                new PlannedHeal(43.82, 3, 7, 6402, false, 37034),
                new PlannedHeal(43.95, 3, 2, 6163, false, 37034),
                new PlannedHeal(44.08, 3, 5, 6426, false, 37034),
                new PlannedHeal(44.22, 3, 6, 6473, false, 37034),
                new PlannedHeal(44.35, 3, 0, 9938, false, 37034),
                new PlannedHeal(44.58, 3, 3, 556, true, 1302),
                new PlannedHeal(45.65, 3, 1, 7591, true, 1002938),
                new PlannedHeal(45.65, 3, 1, 10090, true, 1002620),
                new PlannedHeal(45.65, 3, 6, 5722, true, 1002938),
                new PlannedHeal(45.65, 3, 6, 7605, true, 1002620),
                new PlannedHeal(45.69, 3, 5, 5724, true, 1002938),
                new PlannedHeal(45.69, 3, 5, 7608, true, 1002620),
                new PlannedHeal(45.73, 3, 3, 7492, true, 1002938),
                new PlannedHeal(45.73, 3, 3, 9959, true, 1002620),
                new PlannedHeal(45.78, 3, 2, 7527, true, 1002938),
                new PlannedHeal(45.78, 3, 2, 10006, true, 1002620),
                new PlannedHeal(45.91, 4, 4, 1634, true, 1302),
                new PlannedHeal(46.09, 3, 4, 11445, true, 1002620),
                new PlannedHeal(46.14, 3, 0, 8949, true, 1002938),
                new PlannedHeal(46.14, 3, 0, 11895, true, 1002620),
                new PlannedHeal(46.18, 3, 7, 5553, true, 1002938),
                new PlannedHeal(46.18, 3, 7, 7381, true, 1002620),
                new PlannedHeal(46.98, 2, 2, 1451, true, 1302),
                new PlannedHeal(47.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(47.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(47.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(48.32, 1, 1, 29261, false, 3540, 5, 0.76),
                new PlannedHeal(48.45, 1, 3, 18994, false, 3540, 5, 0.89),
                new PlannedHeal(48.59, 1, 0, 18848, false, 3540, 5, 1.02),
                new PlannedHeal(48.63, 3, 1, 7524, true, 1002620),
                new PlannedHeal(48.63, 3, 6, 7338, true, 1002620),
                new PlannedHeal(48.63, 6, 6, 1617, true, 1302),
                new PlannedHeal(48.72, 1, 2, 19243, false, 3540, 5, 1.16),
                new PlannedHeal(48.72, 3, 5, 7642, true, 1002620),
                new PlannedHeal(48.77, 3, 3, 7438, true, 1002620),
                new PlannedHeal(48.81, 3, 2, 11988, true, 1002620),
                new PlannedHeal(48.85, 1, 7, 19149, false, 3540, 5, 1.29),
                new PlannedHeal(48.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(48.99, 1, 6, 30692, false, 3540, 5, 1.43),
                new PlannedHeal(49.08, 3, 4, 7661, true, 1002620),
                new PlannedHeal(49.12, 1, 5, 19142, false, 3540, 5, 1.56),
                new PlannedHeal(49.12, 3, 0, 7455, true, 1002620),
                new PlannedHeal(49.17, 3, 7, 7319, true, 1002620),
                new PlannedHeal(49.26, 1, 4, 19369, false, 3540, 5, 1.69),
                new PlannedHeal(49.52, 7, 7, 1466, true, 1302),
                new PlannedHeal(49.97, 2, 2, 25241, false, 37010),
                new PlannedHeal(49.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(50.10, 2, 0, 16088, false, 37010),
                new PlannedHeal(50.24, 2, 4, 16317, false, 37010),
                new PlannedHeal(50.37, 2, 1, 16118, false, 37010),
                new PlannedHeal(50.50, 2, 5, 15536, false, 37010, 6, -1.92),
                new PlannedHeal(50.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(50.64, 2, 3, 25588, false, 37010, 6, -1.79),
                new PlannedHeal(50.77, 2, 6, 15387, false, 37010, 6, -1.65),
                new PlannedHeal(50.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(50.91, 2, 7, 16227, false, 37010, 6, -1.52),
                new PlannedHeal(51.66, 2, 1, 14373, true, 1003880),
                new PlannedHeal(51.66, 2, 6, 10923, true, 1003880),
                new PlannedHeal(51.66, 3, 1, 9567, true, 1002620),
                new PlannedHeal(51.66, 3, 6, 7270, true, 1002620),
                new PlannedHeal(51.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(51.71, 2, 5, 17628, true, 1003880),
                new PlannedHeal(51.71, 3, 5, 11734, true, 1002620),
                new PlannedHeal(51.75, 2, 3, 11509, true, 1003880),
                new PlannedHeal(51.75, 3, 3, 7660, true, 1002620),
                new PlannedHeal(51.80, 2, 2, 15769, true, 1003880),
                new PlannedHeal(51.80, 3, 2, 10497, true, 1002620),
                new PlannedHeal(51.84, 3, 3, 9722, false, 37034, 6, -0.58),
                new PlannedHeal(51.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(51.98, 3, 7, 14892, false, 37034, 6, -0.45),
                new PlannedHeal(52.11, 2, 4, 13697, true, 1003880),
                new PlannedHeal(52.11, 3, 4, 9632, false, 37034, 6, -0.31),
                new PlannedHeal(52.11, 3, 4, 9117, true, 1002620),
                new PlannedHeal(52.16, 2, 0, 15544, true, 1003880),
                new PlannedHeal(52.16, 3, 0, 10347, true, 1002620),
                new PlannedHeal(52.20, 2, 7, 13223, true, 1003880),
                new PlannedHeal(52.20, 3, 7, 8802, true, 1002620),
                new PlannedHeal(52.24, 3, 1, 14813, false, 37034, 6, -0.18),
                new PlannedHeal(52.38, 3, 6, 9378, false, 37034, 6, -0.04),
                new PlannedHeal(52.51, 3, 0, 14837, false, 37034, 6, 0.09),
                new PlannedHeal(52.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(52.65, 3, 5, 9439, false, 37034, 6, 0.22),
                new PlannedHeal(52.78, 3, 2, 14653, false, 37034, 6, 0.36),
                new PlannedHeal(53.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(54.65, 2, 1, 11350, true, 1003880),
                new PlannedHeal(54.65, 2, 6, 11496, true, 1003880),
                new PlannedHeal(54.65, 3, 1, 7555, true, 1002620),
                new PlannedHeal(54.65, 3, 6, 7652, true, 1002620),
                new PlannedHeal(54.65, 6, 6, 1617, true, 1302),
                new PlannedHeal(54.70, 2, 5, 13363, true, 1003880),
                new PlannedHeal(54.70, 3, 5, 8894, true, 1002620),
                new PlannedHeal(54.74, 2, 3, 14121, true, 1003880),
                new PlannedHeal(54.74, 3, 3, 9399, true, 1002620),
                new PlannedHeal(54.79, 2, 2, 10715, true, 1003880),
                new PlannedHeal(54.79, 3, 2, 7133, true, 1002620),
                new PlannedHeal(54.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(55.10, 2, 4, 15226, true, 1003880),
                new PlannedHeal(55.10, 3, 4, 10135, true, 1002620),
                new PlannedHeal(55.14, 2, 0, 10968, true, 1003880),
                new PlannedHeal(55.14, 3, 0, 7300, true, 1002620),
                new PlannedHeal(55.19, 2, 7, 13757, true, 1003880),
                new PlannedHeal(55.19, 3, 7, 9158, true, 1002620),
                new PlannedHeal(56.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(57.42, 3, 3, 8887, false, 37034, 8, -0.36),
                new PlannedHeal(57.55, 3, 4, 5603, false, 37034, 8, -0.22),
                new PlannedHeal(57.64, 2, 1, 10691, true, 1003880),
                new PlannedHeal(57.64, 2, 6, 11220, true, 1003880),
                new PlannedHeal(57.64, 5, 6, 2152, true, 1002598),
                new PlannedHeal(57.64, 6, 6, 1617, true, 1302),
                new PlannedHeal(57.69, 2, 5, 17430, true, 1003880),
                new PlannedHeal(57.69, 3, 7, 5681, false, 37034, 8, -0.09),
                new PlannedHeal(57.69, 5, 5, 3343, true, 1002598),
                new PlannedHeal(57.73, 2, 3, 10613, true, 1003880),
                new PlannedHeal(57.77, 2, 2, 11356, true, 1003880),
                new PlannedHeal(57.77, 5, 2, 2178, true, 1002598),
                new PlannedHeal(57.82, 3, 1, 5880, false, 37034, 8, 0.04),
                new PlannedHeal(57.91, 4, 4, 1634, true, 1302),
                new PlannedHeal(58.09, 2, 4, 10811, true, 1003880),
                new PlannedHeal(58.13, 2, 0, 11572, true, 1003880),
                new PlannedHeal(58.13, 5, 0, 2219, true, 1002598),
                new PlannedHeal(58.18, 1, 7, 15063, true, 1002676),
                new PlannedHeal(58.18, 2, 7, 14279, true, 1003880),
                new PlannedHeal(58.40, 2, 2, 23439, false, 16534, 8, 0.62),
                new PlannedHeal(58.40, 2, 2, 20230, true, 1001219),
                new PlannedHeal(58.53, 2, 0, 12700, true, 1001219),
                new PlannedHeal(58.67, 2, 5, 23210, false, 16534, 9, -0.67),
                new PlannedHeal(58.67, 2, 5, 12716, true, 1001219),
                new PlannedHeal(58.80, 2, 6, 36388, false, 16534, 9, -0.53),
                new PlannedHeal(58.80, 2, 6, 12537, true, 1001219),
                new PlannedHeal(59.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(59.60, 3, 3, 23124, false, 24299, 9, 0.27),
                new PlannedHeal(59.73, 3, 7, 23023, false, 24299, 9, 0.40),
                new PlannedHeal(59.78, 0, 0, 2362, true, 1302),
                new PlannedHeal(59.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(59.87, 3, 1, 22606, false, 24299, 9, 0.53),
                new PlannedHeal(60.00, 3, 4, 23109, false, 24299, 9, 0.67),
                new PlannedHeal(60.41, 6, 6, 34195, false, 7541, 10, -0.49),
                new PlannedHeal(60.49, 3, 3, 5887, false, 37034, 10, -0.40),
                new PlannedHeal(60.63, 2, 1, 11045, true, 1003880),
                new PlannedHeal(60.63, 2, 6, 16389, true, 1003880),
                new PlannedHeal(60.63, 3, 7, 9111, false, 37034, 10, -0.27),
                new PlannedHeal(60.63, 5, 6, 3143, true, 1002598),
                new PlannedHeal(60.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(60.72, 2, 5, 16619, true, 1003880),
                new PlannedHeal(60.72, 5, 5, 3187, true, 1002598),
                new PlannedHeal(60.76, 2, 3, 10696, true, 1003880),
                new PlannedHeal(60.76, 3, 1, 5611, false, 37034, 10, -0.13),
                new PlannedHeal(60.81, 2, 2, 11399, true, 1003880),
                new PlannedHeal(60.81, 5, 2, 2186, true, 1002598),
                new PlannedHeal(60.90, 3, 4, 5594, false, 37034, 10, 0.00),
                new PlannedHeal(60.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(61.08, 2, 4, 10716, true, 1003880),
                new PlannedHeal(61.16, 2, 0, 11218, true, 1003880),
                new PlannedHeal(61.16, 5, 0, 2151, true, 1002598),
                new PlannedHeal(61.21, 1, 7, 15200, true, 1002676),
                new PlannedHeal(61.21, 2, 7, 14409, true, 1003880),
                new PlannedHeal(61.61, 2, 2, 23046, false, 16534, 10, 0.71),
                new PlannedHeal(61.75, 2, 5, 23637, false, 16534, 10, 0.85),
                new PlannedHeal(61.88, 2, 6, 23550, false, 16534, 10, 0.98),
                new PlannedHeal(61.88, 2, 6, 19700, true, 1001219),
                new PlannedHeal(61.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(62.01, 2, 0, 23672, false, 16534, 10, 1.12),
                new PlannedHeal(62.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(62.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(62.81, 5, 5, 1628, true, 1302),
                new PlannedHeal(63.62, 1, 1, 2331, true, 1302),
                new PlannedHeal(63.66, 2, 1, 11102, true, 1003880),
                new PlannedHeal(63.66, 2, 6, 10900, true, 1003880),
                new PlannedHeal(63.66, 5, 6, 2091, true, 1002598),
                new PlannedHeal(63.71, 2, 5, 11613, true, 1003880),
                new PlannedHeal(63.71, 5, 5, 2227, true, 1002598),
                new PlannedHeal(63.75, 2, 3, 10913, true, 1003880),
                new PlannedHeal(63.80, 2, 2, 11563, true, 1003880),
                new PlannedHeal(63.80, 5, 2, 2218, true, 1002598),
                new PlannedHeal(63.88, 4, 4, 1634, true, 1302),
                new PlannedHeal(64.11, 2, 4, 10643, true, 1003880),
                new PlannedHeal(64.15, 2, 0, 10674, true, 1003880),
                new PlannedHeal(64.15, 5, 0, 2047, true, 1002598),
                new PlannedHeal(64.20, 1, 7, 14981, true, 1002676),
                new PlannedHeal(64.20, 2, 7, 14202, true, 1003880),
                new PlannedHeal(64.95, 2, 2, 1451, true, 1302),
                new PlannedHeal(65.58, 3, 3, 1436, true, 1302),
                new PlannedHeal(65.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(65.80, 2, 2, 14799, false, 37010),
                new PlannedHeal(65.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(65.94, 2, 0, 14279, false, 37010),
                new PlannedHeal(66.07, 2, 5, 14208, false, 37010),
                new PlannedHeal(66.20, 2, 6, 14388, false, 37010),
                new PlannedHeal(66.65, 2, 6, 9883, true, 1003880),
                new PlannedHeal(66.65, 5, 6, 2122, true, 1002598),
                new PlannedHeal(66.69, 2, 5, 10141, true, 1003880),
                new PlannedHeal(66.69, 5, 5, 2177, true, 1002598),
                new PlannedHeal(66.78, 2, 2, 15218, true, 1003880),
                new PlannedHeal(66.78, 5, 2, 3267, true, 1002598),
                new PlannedHeal(66.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(67.14, 2, 0, 10303, true, 1003880),
                new PlannedHeal(67.14, 5, 0, 2212, true, 1002598),
                new PlannedHeal(67.18, 1, 7, 12237, true, 1002676),
                new PlannedHeal(67.94, 2, 2, 1451, true, 1302),
                new PlannedHeal(68.57, 3, 3, 1436, true, 1302),
                new PlannedHeal(68.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(69.64, 2, 6, 9914, true, 1003880),
                new PlannedHeal(69.64, 5, 6, 2128, true, 1002598),
                new PlannedHeal(69.73, 2, 5, 10056, true, 1003880),
                new PlannedHeal(69.73, 5, 5, 2159, true, 1002598),
                new PlannedHeal(69.77, 2, 2, 10474, true, 1003880),
                new PlannedHeal(69.77, 5, 2, 2249, true, 1002598),
                new PlannedHeal(69.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(70.13, 2, 0, 10317, true, 1003880),
                new PlannedHeal(70.13, 5, 0, 2215, true, 1002598),
                new PlannedHeal(71.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(71.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(72.67, 2, 6, 9667, true, 1003880),
                new PlannedHeal(72.71, 2, 5, 16265, true, 1003880),
                new PlannedHeal(72.80, 2, 2, 16687, true, 1003880),
                new PlannedHeal(72.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(73.16, 2, 0, 9756, true, 1003880),
                new PlannedHeal(74.27, 3, 3, 5661, false, 37034),
                new PlannedHeal(74.36, 2, 2, 14620, false, 37010),
                new PlannedHeal(74.40, 3, 7, 9188, false, 37034),
                new PlannedHeal(74.49, 2, 7, 14628, false, 37010),
                new PlannedHeal(74.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(74.54, 3, 6, 5559, false, 37034),
                new PlannedHeal(74.63, 2, 6, 23379, false, 37010),
                new PlannedHeal(74.67, 3, 2, 9073, false, 37034),
                new PlannedHeal(74.76, 2, 1, 23126, false, 37010),
                new PlannedHeal(74.81, 3, 0, 5704, false, 37034),
                new PlannedHeal(74.89, 2, 0, 14442, false, 37010),
                new PlannedHeal(74.94, 3, 1, 9047, false, 37034),
                new PlannedHeal(75.03, 2, 3, 14351, false, 37010),
                new PlannedHeal(75.07, 3, 4, 8875, false, 37034),
                new PlannedHeal(75.16, 2, 4, 14714, false, 37010),
                new PlannedHeal(75.21, 3, 5, 5681, false, 37034),
                new PlannedHeal(75.29, 2, 5, 14300, false, 37010),
                new PlannedHeal(75.43, 2, 0, 6403, true, 1001911),
                new PlannedHeal(75.43, 2, 1, 6337, true, 1001911),
                new PlannedHeal(75.43, 2, 2, 6359, true, 1001911),
                new PlannedHeal(75.43, 2, 3, 6253, true, 1001911),
                new PlannedHeal(75.43, 2, 4, 6343, true, 1001911),
                new PlannedHeal(75.43, 2, 5, 6534, true, 1001911),
                new PlannedHeal(75.43, 2, 6, 10185, true, 1001911),
                new PlannedHeal(75.43, 2, 7, 10049, true, 1001911),
                new PlannedHeal(75.65, 2, 1, 15575, true, 1003880),
                new PlannedHeal(75.65, 2, 6, 16418, true, 1003880),
                new PlannedHeal(75.70, 2, 5, 10341, true, 1003880),
                new PlannedHeal(75.74, 2, 3, 10227, true, 1003880),
                new PlannedHeal(75.78, 2, 0, 10267, true, 1001911),
                new PlannedHeal(75.78, 2, 1, 9984, true, 1001911),
                new PlannedHeal(75.78, 2, 2, 10287, true, 1003880),
                new PlannedHeal(75.78, 2, 2, 6283, true, 1001911),
                new PlannedHeal(75.78, 2, 3, 6328, true, 1001911),
                new PlannedHeal(75.78, 2, 4, 6532, true, 1001911),
                new PlannedHeal(75.78, 2, 5, 6340, true, 1001911),
                new PlannedHeal(75.78, 2, 6, 6471, true, 1001911),
                new PlannedHeal(75.78, 2, 7, 6250, true, 1001911),
                new PlannedHeal(75.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(76.10, 2, 4, 10408, true, 1003880),
                new PlannedHeal(76.14, 2, 0, 10310, true, 1003880),
                new PlannedHeal(76.18, 2, 7, 10090, true, 1003880),
                new PlannedHeal(77.25, 3, 0, 16725, true, 1002604),
                new PlannedHeal(78.63, 2, 1, 10120, true, 1003880),
                new PlannedHeal(78.63, 2, 6, 9846, true, 1003880),
                new PlannedHeal(78.72, 2, 5, 10009, true, 1003880),
                new PlannedHeal(78.76, 2, 3, 10435, true, 1003880),
                new PlannedHeal(78.81, 2, 0, 10182, true, 1001911),
                new PlannedHeal(78.81, 2, 1, 10481, true, 1001911),
                new PlannedHeal(78.81, 2, 2, 9812, true, 1003880),
                new PlannedHeal(78.81, 2, 2, 10184, true, 1001911),
                new PlannedHeal(78.81, 2, 3, 6388, true, 1001911),
                new PlannedHeal(78.81, 2, 4, 6261, true, 1001911),
                new PlannedHeal(78.81, 2, 5, 10223, true, 1001911),
                new PlannedHeal(78.81, 2, 6, 6433, true, 1001911),
                new PlannedHeal(78.81, 2, 7, 6491, true, 1001911),
                new PlannedHeal(78.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(79.07, 2, 4, 10544, true, 1003880),
                new PlannedHeal(79.16, 2, 0, 10119, true, 1003880),
                new PlannedHeal(79.21, 2, 7, 9696, true, 1003880),
                new PlannedHeal(79.65, 3, 0, 10661, true, 1002604),
                new PlannedHeal(80.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(81.65, 2, 1, 13616, true, 1003880),
                new PlannedHeal(81.65, 2, 6, 12550, true, 1003880),
                new PlannedHeal(81.65, 3, 1, 8361, true, 1002938),
                new PlannedHeal(81.65, 3, 6, 7706, true, 1002938),
                new PlannedHeal(81.70, 2, 5, 10172, true, 1003880),
                new PlannedHeal(81.70, 3, 5, 6246, true, 1002938),
                new PlannedHeal(81.74, 2, 3, 10184, true, 1003880),
                new PlannedHeal(81.74, 3, 3, 6254, true, 1002938),
                new PlannedHeal(81.79, 2, 0, 9917, true, 1001911),
                new PlannedHeal(81.79, 2, 1, 6530, true, 1001911),
                new PlannedHeal(81.79, 2, 2, 10277, true, 1003880),
                new PlannedHeal(81.79, 2, 2, 6446, true, 1001911),
                new PlannedHeal(81.79, 2, 3, 6471, true, 1001911),
                new PlannedHeal(81.79, 2, 4, 6340, true, 1001911),
                new PlannedHeal(81.79, 2, 5, 6299, true, 1001911),
                new PlannedHeal(81.79, 2, 6, 10075, true, 1001911),
                new PlannedHeal(81.79, 2, 7, 10374, true, 1001911),
                new PlannedHeal(81.79, 3, 2, 6310, true, 1002938),
                new PlannedHeal(82.10, 2, 4, 12208, true, 1003880),
                new PlannedHeal(82.10, 3, 4, 7497, true, 1002938),
                new PlannedHeal(82.14, 2, 0, 9783, true, 1003880),
                new PlannedHeal(82.14, 3, 0, 6008, true, 1002938),
                new PlannedHeal(82.14, 3, 0, 10611, true, 1002604),
                new PlannedHeal(82.19, 2, 7, 13881, true, 1003880),
                new PlannedHeal(82.19, 3, 7, 8523, true, 1002938),
                new PlannedHeal(83.03, 0, 0, 24313, false, 3643, 11, -1.73),
                new PlannedHeal(83.34, 0, 0, 23640, false, 3632, 11, -1.42),
                new PlannedHeal(84.63, 2, 1, 10040, true, 1003880),
                new PlannedHeal(84.63, 2, 6, 12323, true, 1003880),
                new PlannedHeal(84.63, 3, 0, 10430, true, 1002604),
                new PlannedHeal(84.63, 3, 1, 6165, true, 1002938),
                new PlannedHeal(84.63, 3, 6, 7567, true, 1002938),
                new PlannedHeal(84.72, 2, 5, 10431, true, 1003880),
                new PlannedHeal(84.72, 3, 5, 6406, true, 1002938),
                new PlannedHeal(84.77, 2, 3, 10392, true, 1003880),
                new PlannedHeal(84.77, 3, 3, 6381, true, 1002938),
                new PlannedHeal(84.81, 2, 0, 10053, true, 1001911),
                new PlannedHeal(84.81, 2, 1, 9973, true, 1001911),
                new PlannedHeal(84.81, 2, 2, 10083, true, 1003880),
                new PlannedHeal(84.81, 2, 2, 10434, true, 1001911),
                new PlannedHeal(84.81, 2, 3, 6493, true, 1001911),
                new PlannedHeal(84.81, 2, 4, 6460, true, 1001911),
                new PlannedHeal(84.81, 2, 5, 6198, true, 1001911),
                new PlannedHeal(84.81, 2, 6, 6515, true, 1001911),
                new PlannedHeal(84.81, 2, 7, 6398, true, 1001911),
                new PlannedHeal(84.81, 3, 2, 6192, true, 1002938),
                new PlannedHeal(85.08, 2, 4, 10254, true, 1003880),
                new PlannedHeal(85.08, 3, 4, 6297, true, 1002938),
                new PlannedHeal(85.08, 5, 4, 2446, true, 1002598),
                new PlannedHeal(85.17, 2, 0, 10424, true, 1003880),
                new PlannedHeal(85.17, 3, 0, 6401, true, 1002938),
                new PlannedHeal(85.17, 5, 0, 2486, true, 1002598),
                new PlannedHeal(85.21, 2, 7, 15557, true, 1003880),
                new PlannedHeal(85.21, 3, 7, 9553, true, 1002938),
                new PlannedHeal(85.21, 5, 7, 3710, true, 1002598),
                new PlannedHeal(85.57, 7, 7, 1466, true, 1302),
                new PlannedHeal(85.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(86.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(86.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(86.86, 5, 5, 1628, true, 1302),
                new PlannedHeal(87.12, 3, 0, 10679, true, 1002604),
                new PlannedHeal(87.61, 1, 1, 2331, true, 1302),
                new PlannedHeal(87.66, 2, 1, 10067, true, 1003880),
                new PlannedHeal(87.66, 2, 6, 9873, true, 1003880),
                new PlannedHeal(87.66, 3, 1, 6181, true, 1002938),
                new PlannedHeal(87.66, 3, 6, 6063, true, 1002938),
                new PlannedHeal(87.66, 5, 1, 2401, true, 1002598),
                new PlannedHeal(87.66, 5, 6, 2355, true, 1002598),
                new PlannedHeal(87.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(87.70, 2, 5, 12226, true, 1003880),
                new PlannedHeal(87.70, 3, 5, 7507, true, 1002938),
                new PlannedHeal(87.70, 5, 5, 2916, true, 1002598),
                new PlannedHeal(87.75, 2, 3, 13059, true, 1003880),
                new PlannedHeal(87.75, 3, 3, 8019, true, 1002938),
                new PlannedHeal(87.75, 5, 3, 3114, true, 1002598),
                new PlannedHeal(87.79, 2, 0, 6391, true, 1001911),
                new PlannedHeal(87.79, 2, 1, 6252, true, 1001911),
                new PlannedHeal(87.79, 2, 2, 9873, true, 1003880),
                new PlannedHeal(87.79, 2, 2, 6271, true, 1001911),
                new PlannedHeal(87.79, 2, 3, 6418, true, 1001911),
                new PlannedHeal(87.79, 2, 4, 6347, true, 1001911),
                new PlannedHeal(87.79, 2, 5, 9896, true, 1001911),
                new PlannedHeal(87.79, 2, 6, 10192, true, 1001911),
                new PlannedHeal(87.79, 2, 7, 6537, true, 1001911),
                new PlannedHeal(87.79, 3, 2, 6062, true, 1002938),
                new PlannedHeal(87.79, 5, 2, 2355, true, 1002598),
                new PlannedHeal(87.88, 4, 4, 1634, true, 1302),
                new PlannedHeal(88.10, 2, 4, 9879, true, 1003880),
                new PlannedHeal(88.10, 3, 4, 6066, true, 1002938),
                new PlannedHeal(88.10, 5, 4, 2356, true, 1002598),
                new PlannedHeal(88.15, 2, 0, 12229, true, 1003880),
                new PlannedHeal(88.15, 3, 0, 7509, true, 1002938),
                new PlannedHeal(88.15, 5, 0, 2917, true, 1002598),
                new PlannedHeal(88.19, 2, 7, 10198, true, 1003880),
                new PlannedHeal(88.19, 3, 7, 6262, true, 1002938),
                new PlannedHeal(88.19, 5, 7, 2432, true, 1002598),
                new PlannedHeal(88.55, 2, 2, 40485, false, 3571),
                new PlannedHeal(88.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(88.68, 2, 6, 25125, false, 3571),
                new PlannedHeal(88.81, 2, 4, 25979, false, 3571),
                new PlannedHeal(88.95, 2, 2, 1451, true, 1302),
                new PlannedHeal(88.95, 2, 3, 25683, false, 3571),
                new PlannedHeal(89.21, 2, 1, 25786, false, 3571),
                new PlannedHeal(89.35, 2, 7, 25852, false, 3571),
                new PlannedHeal(89.48, 2, 5, 24721, false, 3571),
                new PlannedHeal(89.57, 3, 3, 1436, true, 1302),
                new PlannedHeal(89.62, 2, 0, 24962, false, 3571),
                new PlannedHeal(89.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(89.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(89.97, 3, 0, 10663, true, 1002604),
                new PlannedHeal(90.42, 3, 3, 25773, false, 24299),
                new PlannedHeal(90.55, 3, 6, 24988, false, 24299),
                new PlannedHeal(90.64, 3, 1, 6325, true, 1002938),
                new PlannedHeal(90.64, 3, 6, 6072, true, 1002938),
                new PlannedHeal(90.64, 5, 1, 2456, true, 1002598),
                new PlannedHeal(90.64, 5, 6, 2359, true, 1002598),
                new PlannedHeal(90.64, 6, 6, 1617, true, 1302),
                new PlannedHeal(90.69, 3, 2, 39840, false, 24299),
                new PlannedHeal(90.69, 3, 5, 6180, true, 1002938),
                new PlannedHeal(90.69, 5, 5, 2400, true, 1002598),
                new PlannedHeal(90.73, 3, 3, 6030, true, 1002938),
                new PlannedHeal(90.73, 5, 3, 2342, true, 1002598),
                new PlannedHeal(90.78, 2, 0, 6314, true, 1001911),
                new PlannedHeal(90.78, 2, 1, 6234, true, 1001911),
                new PlannedHeal(90.78, 2, 2, 6378, true, 1001911),
                new PlannedHeal(90.78, 2, 3, 6539, true, 1001911),
                new PlannedHeal(90.78, 2, 4, 10077, true, 1001911),
                new PlannedHeal(90.78, 2, 5, 6282, true, 1001911),
                new PlannedHeal(90.78, 2, 6, 10265, true, 1001911),
                new PlannedHeal(90.78, 2, 7, 10070, true, 1001911),
                new PlannedHeal(90.78, 3, 2, 6375, true, 1002938),
                new PlannedHeal(90.78, 5, 2, 2476, true, 1002598),
                new PlannedHeal(90.82, 3, 4, 24660, false, 24299),
                new PlannedHeal(91.09, 3, 4, 6404, true, 1002938),
                new PlannedHeal(91.09, 5, 4, 2487, true, 1002598),
                new PlannedHeal(91.13, 3, 0, 6454, true, 1002938),
                new PlannedHeal(91.13, 5, 0, 2507, true, 1002598),
                new PlannedHeal(91.18, 3, 7, 6265, true, 1002938),
                new PlannedHeal(91.18, 5, 7, 2433, true, 1002598),
                new PlannedHeal(91.36, 3, 0, 41188, false, 24299),
                new PlannedHeal(92.47, 3, 0, 10976, true, 1002604),
                new PlannedHeal(93.63, 3, 1, 9204, true, 1002938),
                new PlannedHeal(93.63, 3, 6, 6169, true, 1002938),
                new PlannedHeal(93.63, 5, 1, 3575, true, 1002598),
                new PlannedHeal(93.63, 5, 6, 2396, true, 1002598),
                new PlannedHeal(93.72, 3, 5, 6432, true, 1002938),
                new PlannedHeal(93.72, 5, 5, 2498, true, 1002598),
                new PlannedHeal(93.76, 3, 3, 6450, true, 1002938),
                new PlannedHeal(93.76, 5, 3, 2505, true, 1002598),
                new PlannedHeal(93.81, 2, 0, 6400, true, 1001911),
                new PlannedHeal(93.81, 2, 1, 6189, true, 1001911),
                new PlannedHeal(93.81, 2, 2, 6449, true, 1001911),
                new PlannedHeal(93.81, 2, 3, 6334, true, 1001911),
                new PlannedHeal(93.81, 2, 4, 6444, true, 1001911),
                new PlannedHeal(93.81, 2, 5, 6184, true, 1001911),
                new PlannedHeal(93.81, 2, 6, 6241, true, 1001911),
                new PlannedHeal(93.81, 2, 7, 6250, true, 1001911),
                new PlannedHeal(93.81, 3, 2, 6317, true, 1002938),
                new PlannedHeal(93.81, 5, 2, 2454, true, 1002598),
                new PlannedHeal(93.99, 3, 0, 10986, true, 1002604),
                new PlannedHeal(94.08, 3, 4, 8955, true, 1002938),
                new PlannedHeal(94.08, 5, 4, 3478, true, 1002598),
                new PlannedHeal(94.17, 3, 0, 8881, true, 1002938),
                new PlannedHeal(94.17, 5, 0, 3450, true, 1002598),
                new PlannedHeal(94.21, 3, 7, 6299, true, 1002938),
                new PlannedHeal(94.21, 5, 7, 2447, true, 1002598),
                new PlannedHeal(96.66, 5, 1, 2447, true, 1002598),
                new PlannedHeal(96.66, 5, 6, 2279, true, 1002598),
                new PlannedHeal(96.71, 5, 5, 2438, true, 1002598),
                new PlannedHeal(96.75, 5, 3, 2288, true, 1002598),
                new PlannedHeal(96.80, 2, 0, 12130, true, 1001911),
                new PlannedHeal(96.80, 2, 1, 10166, true, 1001911),
                new PlannedHeal(96.80, 2, 2, 6202, true, 1001911),
                new PlannedHeal(96.80, 2, 3, 6286, true, 1001911),
                new PlannedHeal(96.80, 2, 4, 6482, true, 1001911),
                new PlannedHeal(96.80, 2, 5, 6462, true, 1001911),
                new PlannedHeal(96.80, 2, 6, 6221, true, 1001911),
                new PlannedHeal(96.80, 2, 7, 6551, true, 1001911),
                new PlannedHeal(96.80, 5, 2, 2262, true, 1002598),
                new PlannedHeal(97.11, 5, 4, 2299, true, 1002598),
                new PlannedHeal(97.15, 5, 0, 2346, true, 1002598),
                new PlannedHeal(97.20, 5, 7, 2444, true, 1002598),
                new PlannedHeal(97.73, 3, 3, 6268, false, 37034),
                new PlannedHeal(97.87, 3, 1, 10227, false, 37034),
                new PlannedHeal(98.00, 3, 4, 6239, false, 37034),
                new PlannedHeal(98.14, 3, 7, 10188, false, 37034),
                new PlannedHeal(98.18, 3, 3, 19038, false, 24310),
                new PlannedHeal(98.27, 3, 5, 6200, false, 37034),
                new PlannedHeal(98.31, 3, 1, 18690, false, 24310),
                new PlannedHeal(98.40, 3, 6, 6182, false, 37034),
                new PlannedHeal(98.45, 3, 4, 18346, false, 24310),
                new PlannedHeal(98.54, 3, 2, 9935, false, 37034),
                new PlannedHeal(98.58, 3, 7, 18397, false, 24310),
                new PlannedHeal(98.67, 3, 0, 12178, false, 37034),
                new PlannedHeal(98.71, 3, 5, 30728, false, 24310),
                new PlannedHeal(98.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(98.85, 3, 6, 18636, false, 24310),
                new PlannedHeal(98.94, 3, 0, 12626, true, 1002604),
                new PlannedHeal(98.98, 3, 0, 23252, false, 24310),
                new PlannedHeal(99.12, 3, 2, 19057, false, 24310),
                new PlannedHeal(99.65, 5, 1, 2405, true, 1002598),
                new PlannedHeal(99.65, 5, 6, 2294, true, 1002598),
                new PlannedHeal(99.70, 5, 5, 2389, true, 1002598),
                new PlannedHeal(99.74, 5, 3, 2391, true, 1002598),
                new PlannedHeal(99.79, 5, 2, 2275, true, 1002598),
                new PlannedHeal(100.10, 1, 1, 18964, false, 25750),
                new PlannedHeal(100.15, 1, 0, 14329, true, 1002676),
                new PlannedHeal(102.33, 3, 0, 11485, true, 1002604),
                new PlannedHeal(103.13, 1, 0, 14542, true, 1002676),
                new PlannedHeal(103.93, 4, 4, 12070, false, 1000116),
                new PlannedHeal(105.59, 3, 0, 11598, true, 1002604),
                new PlannedHeal(106.12, 1, 0, 23608, true, 1002676),
                new PlannedHeal(108.18, 3, 0, 15914, true, 1002604),
                new PlannedHeal(108.62, 1, 1, 2331, true, 1302),
                new PlannedHeal(108.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(108.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(108.98, -1, 5, 21989, false, 25863, 12, 0.49),
                new PlannedHeal(109.12, -1, 4, 22067, false, 25863, 12, 0.62),
                new PlannedHeal(109.16, 1, 0, 14671, true, 1002676),
                new PlannedHeal(109.25, -1, 1, 22718, false, 25863, 12, 0.76),
                new PlannedHeal(109.38, -1, 0, 21756, false, 25863, 12, 0.89),
                new PlannedHeal(109.52, -1, 7, 21669, false, 25863, 12, 1.03),
                new PlannedHeal(109.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(109.65, -1, 6, 36095, false, 25863, 12, 1.16),
                new PlannedHeal(109.78, -1, 3, 36258, false, 25863, 12, 1.29),
                new PlannedHeal(109.92, -1, 2, 22047, false, 25863, 12, 1.43),
                new PlannedHeal(109.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(110.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(110.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(110.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(111.43, 3, 3, 9300, false, 37034),
                new PlannedHeal(111.57, 3, 5, 5608, false, 37034),
                new PlannedHeal(111.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(111.70, 3, 2, 5749, false, 37034),
                new PlannedHeal(111.83, 3, 7, 5883, false, 37034),
                new PlannedHeal(111.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(111.97, 3, 6, 9395, false, 37034),
                new PlannedHeal(112.10, 3, 4, 5841, false, 37034),
                new PlannedHeal(112.24, 3, 0, 5779, false, 37034),
                new PlannedHeal(112.37, 3, 1, 8991, false, 37034),
                new PlannedHeal(112.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(112.73, 2, 2, 22474, false, 16534),
                new PlannedHeal(112.86, 2, 3, 35946, false, 16534),
                new PlannedHeal(113.00, 2, 7, 22509, false, 16534),
                new PlannedHeal(113.13, 2, 6, 23160, false, 16534),
                new PlannedHeal(113.22, 3, 0, 15336, true, 1002604),
                new PlannedHeal(113.26, 2, 5, 23639, false, 16534),
                new PlannedHeal(113.80, 0, 0, 2362, true, 1302),
                new PlannedHeal(113.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(114.91, 4, 4, 1634, true, 1302),
                new PlannedHeal(115.00, 3, 0, 23100, true, 1002642),
                new PlannedHeal(116.12, 3, 0, 9538, true, 1002604),
                new PlannedHeal(116.30, 0, 0, 13211, false, 3632),
                new PlannedHeal(116.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(116.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(117.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(118.53, 7, 7, 1466, true, 1302),
                new PlannedHeal(118.57, 3, 0, 9678, true, 1002604),
                new PlannedHeal(118.97, -1, 5, 22172, false, 25863, 13, 0.49),
                new PlannedHeal(118.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(119.11, -1, 7, 35501, false, 25863, 13, 0.62),
                new PlannedHeal(119.24, -1, 6, 22219, false, 25863, 13, 0.76),
                new PlannedHeal(119.37, -1, 4, 21949, false, 25863, 13, 0.89),
                new PlannedHeal(119.51, -1, 3, 22843, false, 25863, 13, 1.02),
                new PlannedHeal(119.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(119.64, -1, 1, 22290, false, 25863, 13, 1.16),
                new PlannedHeal(119.77, -1, 2, 35212, false, 25863, 13, 1.29),
                new PlannedHeal(119.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(119.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(119.91, -1, 0, 22891, false, 25863, 13, 1.42),
                new PlannedHeal(120.62, 1, 1, 2331, true, 1302),
                new PlannedHeal(120.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(120.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(121.20, 3, 7, 7394, true, 1002620),
                new PlannedHeal(121.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(121.82, 3, 3, 5595, false, 37034),
                new PlannedHeal(121.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(121.96, 3, 7, 5896, false, 37034),
                new PlannedHeal(122.09, 3, 2, 5718, false, 37034, 14, -1.92),
                new PlannedHeal(122.22, 3, 6, 5717, false, 37034, 14, -1.78),
                new PlannedHeal(122.36, 3, 5, 5558, false, 37034, 14, -1.65),
                new PlannedHeal(122.49, 3, 0, 9105, false, 37034, 14, -1.52),
                new PlannedHeal(122.58, 3, 3, 1436, true, 1302),
                new PlannedHeal(122.67, 2, 2, 29579, false, 16534, 14, -1.34),
                new PlannedHeal(122.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(122.80, 2, 6, 30030, false, 16534, 14, -1.20),
                new PlannedHeal(122.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(122.94, 2, 7, 47681, false, 16534, 14, -1.07),
                new PlannedHeal(123.07, 2, 3, 30976, false, 16534, 14, -0.94),
                new PlannedHeal(123.16, 3, 4, 38276, false, 24296, 14, -0.85),
                new PlannedHeal(123.20, 2, 5, 29885, false, 16534, 14, -0.80),
                new PlannedHeal(123.34, 2, 0, 29675, false, 16534, 14, -0.67),
                new PlannedHeal(123.47, 2, 4, 29859, false, 16534, 14, -0.54),
                new PlannedHeal(123.61, 2, 1, 50081, false, 16534, 14, -0.40),
                new PlannedHeal(123.65, 3, 1, 7575, true, 1002620),
                new PlannedHeal(123.65, 3, 1, 5699, true, 1002938),
                new PlannedHeal(123.65, 3, 6, 7259, true, 1002620),
                new PlannedHeal(123.65, 3, 6, 5984, true, 1002938),
                new PlannedHeal(123.65, 6, 6, 1617, true, 1302),
                new PlannedHeal(123.69, 3, 5, 7413, true, 1002620),
                new PlannedHeal(123.69, 3, 5, 6111, true, 1002938),
                new PlannedHeal(123.74, 3, 3, 12104, true, 1002620),
                new PlannedHeal(123.74, 3, 3, 9977, true, 1002938),
                new PlannedHeal(123.78, 3, 2, 7744, true, 1002620),
                new PlannedHeal(123.78, 3, 2, 6384, true, 1002938),
                new PlannedHeal(123.87, 0, 0, 14856, false, 3632, 14, -0.13),
                new PlannedHeal(123.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(124.10, 3, 4, 9792, true, 1002620),
                new PlannedHeal(124.10, 3, 4, 7366, true, 1002938),
                new PlannedHeal(124.14, 3, 0, 7393, true, 1002620),
                new PlannedHeal(124.14, 3, 0, 5562, true, 1002938),
                new PlannedHeal(124.18, 3, 7, 9487, true, 1002620),
                new PlannedHeal(124.18, 3, 7, 7820, true, 1002938),
                new PlannedHeal(124.54, -1, 2, 24572, false, 25863, 14, 0.53),
                new PlannedHeal(124.54, 7, 7, 1466, true, 1302),
                new PlannedHeal(124.67, -1, 6, 38131, false, 25863, 14, 0.67),
                new PlannedHeal(124.76, 3, 4, 18462, false, 24291, 14, 0.76),
                new PlannedHeal(124.81, -1, 4, 24267, false, 25863, 14, 0.80),
                new PlannedHeal(124.94, -1, 1, 24377, false, 25863, 14, 0.93),
                new PlannedHeal(124.94, 2, 2, 1451, true, 1302),
                new PlannedHeal(125.07, -1, 7, 24393, false, 25863, 14, 1.07),
                new PlannedHeal(125.21, -1, 3, 23904, false, 25863, 14, 1.20),
                new PlannedHeal(125.34, -1, 5, 25176, false, 25863, 14, 1.34),
                new PlannedHeal(125.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(125.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(125.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(126.64, 1, 1, 2331, true, 1302),
                new PlannedHeal(126.64, 3, 1, 9831, true, 1002620),
                new PlannedHeal(126.64, 3, 1, 7396, true, 1002938),
                new PlannedHeal(126.64, 3, 6, 7542, true, 1002620),
                new PlannedHeal(126.64, 3, 6, 6215, true, 1002938),
                new PlannedHeal(126.64, 6, 6, 1617, true, 1302),
                new PlannedHeal(126.73, 3, 3, 7872, true, 1002620),
                new PlannedHeal(126.73, 3, 3, 6489, true, 1002938),
                new PlannedHeal(126.73, 3, 5, 9951, true, 1002620),
                new PlannedHeal(126.73, 3, 5, 8202, true, 1002938),
                new PlannedHeal(126.77, 3, 2, 12039, true, 1002620),
                new PlannedHeal(126.77, 3, 2, 9923, true, 1002938),
                new PlannedHeal(126.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(127.08, 3, 4, 9282, true, 1002620),
                new PlannedHeal(127.08, 3, 4, 6982, true, 1002938),
                new PlannedHeal(127.13, 3, 0, 9711, true, 1002620),
                new PlannedHeal(127.13, 3, 0, 7305, true, 1002938),
                new PlannedHeal(127.17, -1, 3, 24612, false, 25864),
                new PlannedHeal(127.17, 3, 7, 7326, true, 1002620),
                new PlannedHeal(127.17, 3, 7, 6039, true, 1002938),
                new PlannedHeal(127.31, -1, 4, 39752, false, 25864),
                new PlannedHeal(127.44, -1, 0, 38099, false, 25864),
                new PlannedHeal(127.57, -1, 5, 24556, false, 25864),
                new PlannedHeal(127.62, 2, 2, 13237, true, 1001219),
                new PlannedHeal(127.62, 3, 3, 6334, false, 37034),
                new PlannedHeal(127.75, 3, 6, 10199, false, 37034),
                new PlannedHeal(127.75, 2, 3, 12927, true, 1001219),
                new PlannedHeal(127.89, 2, 6, 12585, true, 1001219),
                new PlannedHeal(127.89, 3, 2, 10277, false, 37034),
                new PlannedHeal(128.02, 3, 5, 6245, false, 37034),
                new PlannedHeal(128.02, 2, 4, 30255, false, 16534),
                new PlannedHeal(128.02, 2, 4, 19627, true, 1001219),
                new PlannedHeal(128.15, 2, 5, 13091, true, 1001219),
                new PlannedHeal(128.15, 3, 4, 6419, false, 37034),
                new PlannedHeal(128.29, 2, 0, 12908, true, 1001219),
                new PlannedHeal(128.29, 3, 0, 6263, false, 37034),
                new PlannedHeal(128.42, 2, 1, 12823, true, 1001219),
                new PlannedHeal(128.42, 3, 7, 6343, false, 37034),
                new PlannedHeal(128.55, 2, 7, 13257, true, 1001219),
                new PlannedHeal(128.55, 3, 1, 10210, false, 37034),
                new PlannedHeal(129.67, 3, 1, 7541, true, 1002620),
                new PlannedHeal(129.67, 3, 1, 5673, true, 1002938),
                new PlannedHeal(129.67, 3, 6, 7361, true, 1002620),
                new PlannedHeal(129.67, 3, 6, 6068, true, 1002938),
                new PlannedHeal(129.71, 3, 5, 11784, true, 1002620),
                new PlannedHeal(129.71, 3, 5, 9713, true, 1002938),
                new PlannedHeal(129.76, 3, 3, 7583, true, 1002620),
                new PlannedHeal(129.76, 3, 3, 6251, true, 1002938),
                new PlannedHeal(129.80, 3, 2, 9798, true, 1002620),
                new PlannedHeal(129.80, 3, 2, 8076, true, 1002938),
                new PlannedHeal(129.89, 3, 0, 17345, true, 1002604),
                new PlannedHeal(130.12, 3, 4, 11561, true, 1002620),
                new PlannedHeal(130.12, 3, 4, 8698, true, 1002938),
                new PlannedHeal(130.16, 3, 0, 9966, true, 1002620),
                new PlannedHeal(130.16, 3, 0, 7497, true, 1002938),
                new PlannedHeal(130.21, 3, 7, 7404, true, 1002620),
                new PlannedHeal(130.21, 3, 7, 6103, true, 1002938),
                new PlannedHeal(132.39, 3, 0, 10767, true, 1002604),
                new PlannedHeal(132.66, 3, 1, 10225, true, 1002620),
                new PlannedHeal(132.66, 3, 1, 7693, true, 1002938),
                new PlannedHeal(132.66, 3, 6, 7387, true, 1002620),
                new PlannedHeal(132.66, 3, 6, 6089, true, 1002938),
                new PlannedHeal(132.71, 3, 5, 7662, true, 1002620),
                new PlannedHeal(132.71, 3, 5, 6316, true, 1002938),
                new PlannedHeal(132.75, 3, 3, 9595, true, 1002620),
                new PlannedHeal(132.75, 3, 3, 7909, true, 1002938),
                new PlannedHeal(132.80, 3, 2, 7786, true, 1002620),
                new PlannedHeal(132.80, 3, 2, 6418, true, 1002938),
                new PlannedHeal(133.11, 3, 4, 7338, true, 1002620),
                new PlannedHeal(133.11, 3, 4, 5520, true, 1002938),
                new PlannedHeal(133.15, 3, 0, 10109, true, 1002620),
                new PlannedHeal(133.15, 3, 0, 7605, true, 1002938),
                new PlannedHeal(133.19, 3, 7, 7599, true, 1002620),
                new PlannedHeal(133.19, 3, 7, 6263, true, 1002938),
                new PlannedHeal(133.86, 0, 0, 14604, false, 3632, 15, 0.27),
                new PlannedHeal(133.95, 2, 2, 1451, true, 1302),
                new PlannedHeal(134.31, 2, 2, 25802, false, 3571, 15, 0.71),
                new PlannedHeal(134.58, 2, 3, 41023, false, 3571, 15, 0.98),
                new PlannedHeal(134.58, 3, 3, 1436, true, 1302),
                new PlannedHeal(134.71, 2, 1, 39757, false, 3571, 15, 1.11),
                new PlannedHeal(134.75, 0, 0, 2362, true, 1302),
                new PlannedHeal(134.84, 2, 7, 26048, false, 3571, 15, 1.25),
                new PlannedHeal(134.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(134.89, 3, 0, 17025, true, 1002604),
                new PlannedHeal(134.98, 2, 0, 26141, false, 3571, 15, 1.38),
                new PlannedHeal(135.11, 2, 6, 26009, false, 3571, 15, 1.52),
                new PlannedHeal(135.25, 2, 5, 24973, false, 3571, 15, 1.65),
                new PlannedHeal(135.38, 2, 4, 41156, false, 3571, 15, 1.78),
                new PlannedHeal(135.65, 2, 1, 14469, true, 1003904),
                new PlannedHeal(135.65, 2, 6, 18454, true, 1003904),
                new PlannedHeal(135.65, 3, 1, 8464, true, 1002620),
                new PlannedHeal(135.65, 3, 1, 6367, true, 1002938),
                new PlannedHeal(135.65, 3, 6, 10795, true, 1002620),
                new PlannedHeal(135.65, 3, 6, 8898, true, 1002938),
                new PlannedHeal(135.65, 6, 6, 1617, true, 1302),
                new PlannedHeal(135.69, 2, 5, 14572, true, 1003904),
                new PlannedHeal(135.69, 3, 5, 8525, true, 1002620),
                new PlannedHeal(135.69, 3, 5, 7027, true, 1002938),
                new PlannedHeal(135.74, 2, 3, 12772, true, 1003904),
                new PlannedHeal(135.74, 3, 3, 7472, true, 1002620),
                new PlannedHeal(135.74, 3, 3, 6159, true, 1002938),
                new PlannedHeal(135.78, 2, 2, 18604, true, 1003904),
                new PlannedHeal(135.78, 3, 2, 10883, true, 1002620),
                new PlannedHeal(135.78, 3, 2, 8971, true, 1002938),
                new PlannedHeal(135.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(136.09, 2, 4, 14437, true, 1003904),
                new PlannedHeal(136.09, 3, 4, 8445, true, 1002620),
                new PlannedHeal(136.09, 3, 4, 6353, true, 1002938),
                new PlannedHeal(136.14, 2, 0, 14440, true, 1003904),
                new PlannedHeal(136.14, 3, 0, 8447, true, 1002620),
                new PlannedHeal(136.14, 3, 0, 6355, true, 1002938),
                new PlannedHeal(136.18, 2, 7, 9308, true, 1003904),
                new PlannedHeal(136.18, 3, 7, 5446, true, 1002620),
                new PlannedHeal(136.18, 3, 7, 4489, true, 1002938),
                new PlannedHeal(136.41, 3, 3, 55519, false, 27524),
                new PlannedHeal(136.54, 3, 7, 33745, false, 27524),
                new PlannedHeal(136.54, 7, 7, 1466, true, 1302),
                new PlannedHeal(136.67, 3, 2, 37774, false, 27524),
                new PlannedHeal(136.81, 3, 5, 38769, false, 27524),
                new PlannedHeal(137.07, 3, 6, 38265, false, 27524),
                new PlannedHeal(137.21, 3, 4, 38648, false, 27524),
                new PlannedHeal(137.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(138.28, 1, 1, 17009, false, 3540),
                new PlannedHeal(138.41, 1, 4, 26773, false, 3540),
                new PlannedHeal(138.55, 1, 0, 17591, false, 3540),
                new PlannedHeal(138.64, 2, 1, 13359, true, 1003904),
                new PlannedHeal(138.64, 2, 6, 19641, true, 1003904),
                new PlannedHeal(138.68, 1, 3, 26756, false, 3540),
                new PlannedHeal(138.73, 2, 3, 12803, true, 1003904),
                new PlannedHeal(138.73, 2, 5, 12343, true, 1003904),
                new PlannedHeal(138.77, 2, 2, 19698, true, 1003904),
                new PlannedHeal(138.81, 1, 2, 16920, false, 3540),
                new PlannedHeal(138.95, 1, 7, 17608, false, 3540),
                new PlannedHeal(139.08, 1, 6, 17190, false, 3540),
                new PlannedHeal(139.08, 2, 4, 13026, true, 1003904),
                new PlannedHeal(139.13, 2, 0, 12151, true, 1003904),
                new PlannedHeal(139.17, 2, 7, 12775, true, 1003904),
                new PlannedHeal(139.22, 1, 5, 16676, false, 3540),
                new PlannedHeal(139.97, 2, 2, 14221, false, 37010, 16, -1.25),
                new PlannedHeal(140.11, 2, 3, 23055, false, 37010, 16, -1.11),
                new PlannedHeal(140.20, 3, 3, 9173, false, 37034, 16, -1.02),
                new PlannedHeal(140.24, 2, 0, 14656, false, 37010, 16, -0.98),
                new PlannedHeal(140.33, 3, 2, 9059, false, 37034, 16, -0.89),
                new PlannedHeal(140.37, 2, 6, 14187, false, 37010, 16, -0.85),
                new PlannedHeal(140.46, 3, 0, 5827, false, 37034, 16, -0.76),
                new PlannedHeal(140.51, 2, 5, 14249, false, 37010, 16, -0.71),
                new PlannedHeal(140.60, 3, 4, 5884, false, 37034, 16, -0.62),
                new PlannedHeal(140.64, 2, 1, 14560, false, 37010, 16, -0.58),
                new PlannedHeal(140.73, 3, 7, 5890, false, 37034, 16, -0.49),
                new PlannedHeal(140.78, 2, 4, 14158, false, 37010, 16, -0.44),
                new PlannedHeal(140.86, 3, 1, 5582, false, 37034, 16, -0.36),
                new PlannedHeal(141.00, 3, 5, 5789, false, 37034, 16, -0.22),
                new PlannedHeal(141.67, 2, 1, 16915, true, 1003904),
                new PlannedHeal(141.67, 2, 1, 13283, true, 1003880),
                new PlannedHeal(141.67, 2, 6, 13025, true, 1003904),
                new PlannedHeal(141.67, 2, 6, 10227, true, 1003880),
                new PlannedHeal(141.71, 2, 5, 12929, true, 1003904),
                new PlannedHeal(141.71, 2, 5, 10153, true, 1003880),
                new PlannedHeal(141.75, 2, 3, 12641, true, 1003904),
                new PlannedHeal(141.75, 2, 3, 9926, true, 1003880),
                new PlannedHeal(141.75, 2, 3, 14216, true, 1000158),
                new PlannedHeal(141.80, 2, 2, 12597, true, 1003904),
                new PlannedHeal(141.80, 2, 2, 9891, true, 1003880),
                new PlannedHeal(142.11, 2, 4, 16357, true, 1003904),
                new PlannedHeal(142.11, 2, 4, 12845, true, 1003880),
                new PlannedHeal(142.16, 2, 0, 12947, true, 1003904),
                new PlannedHeal(142.16, 2, 0, 10167, true, 1003880),
                new PlannedHeal(142.20, 2, 7, 12821, true, 1003904),
                new PlannedHeal(144.66, 2, 1, 17335, true, 1003904),
                new PlannedHeal(144.66, 2, 1, 13612, true, 1003880),
                new PlannedHeal(144.66, 2, 6, 12640, true, 1003904),
                new PlannedHeal(144.66, 2, 6, 9925, true, 1003880),
                new PlannedHeal(144.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(144.70, 2, 5, 16068, true, 1003904),
                new PlannedHeal(144.70, 2, 5, 12617, true, 1003880),
                new PlannedHeal(144.70, 5, 5, 2708, true, 1002598),
                new PlannedHeal(144.74, 2, 3, 15233, true, 1003904),
                new PlannedHeal(144.74, 2, 3, 11962, true, 1003880),
                new PlannedHeal(144.74, 2, 3, 17132, true, 1000158),
                new PlannedHeal(144.74, 5, 3, 2567, true, 1002598),
                new PlannedHeal(144.79, 2, 2, 12662, true, 1003904),
                new PlannedHeal(144.79, 2, 2, 9943, true, 1003880),
                new PlannedHeal(144.79, 2, 2, 14240, true, 1000158),
                new PlannedHeal(144.79, 5, 2, 2133, true, 1002598),
                new PlannedHeal(145.10, 2, 4, 16054, true, 1003904),
                new PlannedHeal(145.10, 2, 4, 12607, true, 1003880),
                new PlannedHeal(145.15, 2, 0, 12344, true, 1003904),
                new PlannedHeal(145.15, 2, 0, 9693, true, 1003880),
                new PlannedHeal(145.19, 2, 7, 12124, true, 1003904),
                new PlannedHeal(146.57, 3, 3, 1436, true, 1302),
                new PlannedHeal(146.80, 0, 0, 2362, true, 1302),
                new PlannedHeal(147.65, 2, 1, 12951, true, 1003904),
                new PlannedHeal(147.65, 2, 1, 10169, true, 1003880),
                new PlannedHeal(147.65, 2, 6, 17608, true, 1003904),
                new PlannedHeal(147.65, 2, 6, 13826, true, 1003880),
                new PlannedHeal(147.69, 2, 5, 12356, true, 1003904),
                new PlannedHeal(147.69, 2, 5, 9702, true, 1003880),
                new PlannedHeal(147.69, 5, 5, 2083, true, 1002598),
                new PlannedHeal(147.73, 2, 3, 12670, true, 1003904),
                new PlannedHeal(147.73, 2, 3, 9949, true, 1003880),
                new PlannedHeal(147.73, 2, 3, 14249, true, 1000158),
                new PlannedHeal(147.73, 5, 3, 2136, true, 1002598),
                new PlannedHeal(147.78, 2, 2, 18020, true, 1003904),
                new PlannedHeal(147.78, 2, 2, 14150, true, 1003880),
                new PlannedHeal(147.78, 2, 2, 20265, true, 1000158),
                new PlannedHeal(147.78, 5, 2, 3037, true, 1002598),
                new PlannedHeal(148.09, 2, 4, 12810, true, 1003904),
                new PlannedHeal(148.09, 2, 4, 10059, true, 1003880),
                new PlannedHeal(148.14, 2, 0, 13154, true, 1003904),
                new PlannedHeal(148.14, 2, 0, 10329, true, 1003880),
                new PlannedHeal(148.18, 2, 7, 13099, true, 1003904),
                new PlannedHeal(148.81, 2, 2, 14038, false, 37010, 20, 1.34),
                new PlannedHeal(148.94, 2, 5, 14443, false, 37010, 21, -1.30),
                new PlannedHeal(149.07, 2, 6, 14096, false, 37010, 21, -1.16),
                new PlannedHeal(149.21, 2, 3, 14399, false, 37010, 21, -1.03),
                new PlannedHeal(149.70, 3, 3, 5865, false, 37034, 21, -0.54),
                new PlannedHeal(149.83, 3, 5, 5861, false, 37034, 21, -0.40),
                new PlannedHeal(149.97, 3, 6, 5620, false, 37034, 21, -0.27),
                new PlannedHeal(150.10, 3, 2, 5634, false, 37034, 21, -0.13),
                new PlannedHeal(150.64, 1, 1, 2331, true, 1302),
                new PlannedHeal(150.64, 2, 1, 9757, true, 1003880),
                new PlannedHeal(150.64, 2, 6, 10438, true, 1003880),
                new PlannedHeal(150.64, 6, 6, 1617, true, 1302),
                new PlannedHeal(150.73, 2, 3, 10261, true, 1003880),
                new PlannedHeal(150.73, 2, 3, 14696, true, 1000158),
                new PlannedHeal(150.73, 2, 5, 10367, true, 1003880),
                new PlannedHeal(150.73, 5, 3, 2203, true, 1002598),
                new PlannedHeal(150.73, 5, 5, 2225, true, 1002598),
                new PlannedHeal(150.77, 2, 2, 12715, true, 1003880),
                new PlannedHeal(150.77, 2, 2, 18210, true, 1000158),
                new PlannedHeal(150.77, 5, 2, 2729, true, 1002598),
                new PlannedHeal(150.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(151.08, 2, 4, 10612, true, 1003880),
                new PlannedHeal(151.13, 2, 0, 10610, true, 1003880),
                new PlannedHeal(151.53, 7, 7, 1466, true, 1302),
                new PlannedHeal(151.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(152.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(152.78, 0, 0, 2362, true, 1302),
                new PlannedHeal(152.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(153.63, 1, 1, 2331, true, 1302),
                new PlannedHeal(153.67, 2, 1, 16591, true, 1003880),
                new PlannedHeal(153.67, 2, 6, 9997, true, 1003880),
                new PlannedHeal(153.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(153.72, 2, 5, 14805, true, 1003880),
                new PlannedHeal(153.72, 5, 5, 3178, true, 1002598),
                new PlannedHeal(153.76, 2, 3, 10111, true, 1003880),
                new PlannedHeal(153.76, 2, 3, 14481, true, 1000158),
                new PlannedHeal(153.76, 5, 3, 2170, true, 1002598),
                new PlannedHeal(153.81, 2, 2, 9986, true, 1003880),
                new PlannedHeal(153.81, 2, 2, 14302, true, 1000158),
                new PlannedHeal(153.81, 5, 2, 2144, true, 1002598),
                new PlannedHeal(153.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(154.07, 2, 4, 10107, true, 1003880),
                new PlannedHeal(154.16, 2, 0, 10090, true, 1003880),
                new PlannedHeal(154.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(154.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(155.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(155.77, 0, 0, 2362, true, 1302),
                new PlannedHeal(155.86, 5, 5, 1628, true, 1302),
                new PlannedHeal(156.62, 1, 1, 2331, true, 1302),
                new PlannedHeal(156.66, 2, 6, 10637, true, 1003880),
                new PlannedHeal(156.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(156.71, 2, 5, 15487, true, 1003880),
                new PlannedHeal(156.71, 5, 5, 3325, true, 1002598),
                new PlannedHeal(156.75, 2, 3, 15516, true, 1003880),
                new PlannedHeal(156.75, 2, 3, 22222, true, 1000158),
                new PlannedHeal(156.75, 5, 3, 3331, true, 1002598),
                new PlannedHeal(156.79, 2, 2, 10087, true, 1003880),
                new PlannedHeal(156.79, 2, 2, 14447, true, 1000158),
                new PlannedHeal(156.79, 5, 2, 2165, true, 1002598),
                new PlannedHeal(156.88, 4, 4, 1634, true, 1302),
                new PlannedHeal(157.02, 2, 2, 14696, false, 37010),
                new PlannedHeal(157.15, 2, 3, 14050, false, 37010),
                new PlannedHeal(157.29, 2, 7, 13995, false, 37010, 22, -1.91),
                new PlannedHeal(157.42, 2, 6, 14522, false, 37010, 22, -1.78),
                new PlannedHeal(157.55, 2, 4, 14074, false, 37010, 22, -1.65),
                new PlannedHeal(157.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(157.69, 2, 5, 14457, false, 37010, 22, -1.51),
                new PlannedHeal(157.82, 2, 1, 14332, false, 37010, 22, -1.38),
                new PlannedHeal(157.95, 2, 0, 22538, false, 37010, 22, -1.25),
                new PlannedHeal(158.75, 0, 0, 2362, true, 1302),
                new PlannedHeal(158.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(159.33, 2, 6, 23194, false, 16534, 22, 0.13),
                new PlannedHeal(159.47, 2, 3, 22645, false, 16534, 22, 0.27),
                new PlannedHeal(159.60, 2, 7, 23056, false, 16534, 22, 0.40),
                new PlannedHeal(159.65, 1, 1, 2331, true, 1302),
                new PlannedHeal(159.65, 2, 1, 10353, true, 1003880),
                new PlannedHeal(159.65, 2, 6, 10182, true, 1003880),
                new PlannedHeal(159.65, 3, 1, 5802, true, 1002938),
                new PlannedHeal(159.65, 3, 6, 5706, true, 1002938),
                new PlannedHeal(159.65, 6, 6, 1617, true, 1302),
                new PlannedHeal(159.69, 2, 5, 13585, true, 1003880),
                new PlannedHeal(159.69, 3, 5, 7614, true, 1002938),
                new PlannedHeal(159.74, 2, 3, 10014, true, 1003880),
                new PlannedHeal(159.74, 3, 3, 5613, true, 1002938),
                new PlannedHeal(159.78, 2, 2, 10229, true, 1003880),
                new PlannedHeal(159.78, 2, 2, 14650, true, 1000158),
                new PlannedHeal(159.78, 3, 2, 5733, true, 1002938),
                new PlannedHeal(159.91, 4, 4, 1634, true, 1302),
                new PlannedHeal(160.00, 2, 0, 23289, false, 16534, 22, 0.80),
                new PlannedHeal(160.09, 2, 4, 10081, true, 1003880),
                new PlannedHeal(160.09, 3, 4, 5649, true, 1002938),
                new PlannedHeal(160.14, 2, 0, 12850, true, 1003880),
                new PlannedHeal(160.14, 2, 4, 22855, false, 16534, 22, 0.94),
                new PlannedHeal(160.14, 3, 0, 7203, true, 1002938),
                new PlannedHeal(160.18, 2, 7, 12115, true, 1003880),
                new PlannedHeal(160.18, 3, 7, 6789, true, 1002938),
                new PlannedHeal(160.31, 3, 3, 5648, false, 37034, 22, 1.11),
                new PlannedHeal(160.45, 3, 6, 5773, false, 37034, 22, 1.25),
                new PlannedHeal(160.54, 7, 7, 1466, true, 1302),
                new PlannedHeal(160.58, 3, 2, 5699, false, 37034, 22, 1.38),
                new PlannedHeal(160.71, 3, 7, 5720, false, 37034, 22, 1.51),
                new PlannedHeal(160.85, 3, 1, 5735, false, 37034, 22, 1.65),
                new PlannedHeal(160.89, 3, 3, 23400, false, 24299, 23, -1.52),
                new PlannedHeal(160.98, 2, 2, 1451, true, 1302),
                new PlannedHeal(160.98, 3, 4, 5866, false, 37034, 23, -1.43),
                new PlannedHeal(161.03, 3, 2, 37223, false, 24299, 23, -1.38),
                new PlannedHeal(161.12, 3, 5, 5609, false, 37034, 23, -1.30),
                new PlannedHeal(161.16, 3, 6, 36605, false, 24299, 23, -1.25),
                new PlannedHeal(161.25, 3, 0, 5760, false, 37034, 23, -1.16),
                new PlannedHeal(161.29, 3, 4, 35912, false, 24299, 23, -1.12),
                new PlannedHeal(161.70, 3, 7, 23331, false, 24299, 23, -0.71),
                new PlannedHeal(161.79, 2, 6, 23174, false, 16534, 23, -0.62),
                new PlannedHeal(162.32, 2, 7, 22946, false, 16534, 23, -0.09),
                new PlannedHeal(162.45, 2, 5, 37144, false, 16534, 23, 0.04),
                new PlannedHeal(162.59, 2, 4, 23460, false, 16534, 23, 0.18),
                new PlannedHeal(162.63, 1, 1, 2331, true, 1302),
                new PlannedHeal(162.63, 2, 1, 14400, true, 1003880),
                new PlannedHeal(162.63, 2, 6, 12447, true, 1003880),
                new PlannedHeal(162.63, 3, 1, 8070, true, 1002938),
                new PlannedHeal(162.63, 3, 6, 6976, true, 1002938),
                new PlannedHeal(162.63, 6, 6, 1617, true, 1302),
                new PlannedHeal(162.72, 2, 5, 9999, true, 1003880),
                new PlannedHeal(162.72, 3, 5, 5604, true, 1002938),
                new PlannedHeal(162.77, 2, 3, 12614, true, 1003880),
                new PlannedHeal(162.77, 3, 3, 7070, true, 1002938),
                new PlannedHeal(162.81, 2, 2, 12843, true, 1003880),
                new PlannedHeal(162.81, 3, 2, 7198, true, 1002938),
                new PlannedHeal(162.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(163.08, 2, 4, 12457, true, 1003880),
                new PlannedHeal(163.08, 3, 4, 6981, true, 1002938),
                new PlannedHeal(163.12, 2, 0, 10191, true, 1003880),
                new PlannedHeal(163.12, 3, 0, 5712, true, 1002938),
                new PlannedHeal(163.21, 2, 7, 10234, true, 1003880),
                new PlannedHeal(163.21, 3, 7, 5736, true, 1002938),
                new PlannedHeal(163.57, 7, 7, 1466, true, 1302),
                new PlannedHeal(163.66, 3, 3, 9388, false, 37034, 23, 1.25),
                new PlannedHeal(163.79, 3, 4, 5799, false, 37034, 23, 1.38),
                new PlannedHeal(163.92, 3, 5, 5570, false, 37034, 23, 1.51),
                new PlannedHeal(163.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(164.06, 3, 2, 5874, false, 37034, 23, 1.65),
                new PlannedHeal(164.19, 3, 1, 5683, false, 37034, 23, 1.78),
                new PlannedHeal(164.32, 3, 7, 5735, false, 37034, 23, 1.91),
                new PlannedHeal(164.46, 3, 6, 9275, false, 37034),
                new PlannedHeal(164.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(164.59, 3, 0, 5641, false, 37034),
                new PlannedHeal(165.66, 2, 1, 14072, true, 1003880),
                new PlannedHeal(165.66, 2, 6, 12437, true, 1003880),
                new PlannedHeal(165.66, 3, 1, 7886, true, 1002938),
                new PlannedHeal(165.66, 3, 6, 6969, true, 1002938),
                new PlannedHeal(165.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(165.70, 2, 5, 10332, true, 1003880),
                new PlannedHeal(165.70, 3, 5, 5791, true, 1002938),
                new PlannedHeal(165.75, 2, 3, 10634, true, 1003880),
                new PlannedHeal(165.75, 3, 3, 5959, true, 1002938),
                new PlannedHeal(165.79, 2, 2, 13865, true, 1003880),
                new PlannedHeal(165.79, 3, 2, 7770, true, 1002938),
                new PlannedHeal(165.88, 4, 4, 1634, true, 1302),
                new PlannedHeal(165.93, 3, 0, 15904, true, 1002604),
                new PlannedHeal(166.10, 2, 4, 10216, true, 1003880),
                new PlannedHeal(166.10, 3, 4, 5726, true, 1002938),
                new PlannedHeal(166.15, 2, 0, 10024, true, 1003880),
                new PlannedHeal(166.15, 3, 0, 5618, true, 1002938),
                new PlannedHeal(166.19, 2, 7, 10421, true, 1003880),
                new PlannedHeal(166.19, 3, 7, 5840, true, 1002938),
                new PlannedHeal(166.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(166.86, 2, 0, 6506, true, 1001911),
                new PlannedHeal(166.86, 2, 1, 10409, true, 1001911),
                new PlannedHeal(166.86, 2, 2, 6233, true, 1001911),
                new PlannedHeal(166.86, 2, 3, 6310, true, 1001911),
                new PlannedHeal(166.86, 2, 4, 6318, true, 1001911),
                new PlannedHeal(166.86, 2, 5, 6209, true, 1001911),
                new PlannedHeal(166.86, 2, 6, 6450, true, 1001911),
                new PlannedHeal(166.86, 2, 7, 6329, true, 1001911),
                new PlannedHeal(168.33, 3, 0, 10446, true, 1002604),
                new PlannedHeal(168.64, 2, 1, 10284, true, 1003880),
                new PlannedHeal(168.64, 2, 6, 10248, true, 1003880),
                new PlannedHeal(168.64, 3, 1, 5763, true, 1002938),
                new PlannedHeal(168.64, 3, 6, 5743, true, 1002938),
                new PlannedHeal(168.69, 2, 5, 16882, true, 1003880),
                new PlannedHeal(168.69, 3, 5, 9462, true, 1002938),
                new PlannedHeal(168.73, 2, 3, 9927, true, 1003880),
                new PlannedHeal(168.73, 3, 3, 5563, true, 1002938),
                new PlannedHeal(168.78, 2, 0, 6254, true, 1001911),
                new PlannedHeal(168.78, 2, 1, 6558, true, 1001911),
                new PlannedHeal(168.78, 2, 2, 9865, true, 1003880),
                new PlannedHeal(168.78, 2, 2, 6237, true, 1001911),
                new PlannedHeal(168.78, 2, 3, 6191, true, 1001911),
                new PlannedHeal(168.78, 2, 4, 6198, true, 1001911),
                new PlannedHeal(168.78, 2, 5, 6230, true, 1001911),
                new PlannedHeal(168.78, 2, 6, 6261, true, 1001911),
                new PlannedHeal(168.78, 2, 7, 10033, true, 1001911),
                new PlannedHeal(168.78, 3, 2, 5529, true, 1002938),
                new PlannedHeal(169.05, 3, 7, 37995, false, 24296),
                new PlannedHeal(169.09, 2, 4, 16528, true, 1003880),
                new PlannedHeal(169.09, 3, 4, 9263, true, 1002938),
                new PlannedHeal(169.13, 2, 0, 10039, true, 1003880),
                new PlannedHeal(169.13, 3, 0, 5627, true, 1002938),
                new PlannedHeal(169.18, 2, 7, 10015, true, 1003880),
                new PlannedHeal(169.18, 3, 7, 5613, true, 1002938),
                new PlannedHeal(170.83, 3, 0, 10441, true, 1002604),
                new PlannedHeal(171.63, 1, 1, 2331, true, 1302),
                new PlannedHeal(171.63, 2, 1, 13820, true, 1003880),
                new PlannedHeal(171.63, 2, 6, 10173, true, 1003880),
                new PlannedHeal(171.63, 3, 1, 7745, true, 1002938),
                new PlannedHeal(171.63, 3, 6, 5702, true, 1002938),
                new PlannedHeal(171.63, 6, 6, 1617, true, 1302),
                new PlannedHeal(171.72, 2, 5, 10198, true, 1003880),
                new PlannedHeal(171.72, 3, 5, 5716, true, 1002938),
                new PlannedHeal(171.77, 2, 3, 14488, true, 1003880),
                new PlannedHeal(171.77, 3, 3, 8119, true, 1002938),
                new PlannedHeal(171.81, 2, 0, 6519, true, 1001911),
                new PlannedHeal(171.81, 2, 1, 6266, true, 1001911),
                new PlannedHeal(171.81, 2, 2, 14190, true, 1003880),
                new PlannedHeal(171.81, 2, 2, 6506, true, 1001911),
                new PlannedHeal(171.81, 2, 3, 6465, true, 1001911),
                new PlannedHeal(171.81, 2, 4, 6195, true, 1001911),
                new PlannedHeal(171.81, 2, 5, 6209, true, 1001911),
                new PlannedHeal(171.81, 2, 6, 6457, true, 1001911),
                new PlannedHeal(171.81, 2, 7, 10163, true, 1001911),
                new PlannedHeal(171.81, 3, 2, 7953, true, 1002938),
                new PlannedHeal(171.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(172.08, 2, 4, 13627, true, 1003880),
                new PlannedHeal(172.08, 3, 4, 7637, true, 1002938),
                new PlannedHeal(172.12, 2, 0, 12113, true, 1003880),
                new PlannedHeal(172.12, 3, 0, 6789, true, 1002938),
                new PlannedHeal(172.17, 2, 7, 9993, true, 1003880),
                new PlannedHeal(172.17, 3, 7, 5600, true, 1002938),
                new PlannedHeal(172.53, 7, 7, 1466, true, 1302),
                new PlannedHeal(172.97, 2, 2, 1451, true, 1302),
                new PlannedHeal(173.33, 3, 0, 10632, true, 1002604),
                new PlannedHeal(173.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(173.78, 0, 0, 2362, true, 1302),
                new PlannedHeal(173.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(173.87, 1, 1, 30307, false, 25748),
                new PlannedHeal(174.67, 6, 6, 1617, true, 1302),
                new PlannedHeal(174.80, 2, 0, 10035, true, 1001911),
                new PlannedHeal(174.80, 2, 1, 6454, true, 1001911),
                new PlannedHeal(174.80, 2, 2, 25462, false, 3571),
                new PlannedHeal(174.80, 2, 2, 6319, true, 1001911),
                new PlannedHeal(174.80, 2, 3, 6308, true, 1001911),
                new PlannedHeal(174.80, 2, 4, 10255, true, 1001911),
                new PlannedHeal(174.80, 2, 5, 9978, true, 1001911),
                new PlannedHeal(174.80, 2, 6, 6521, true, 1001911),
                new PlannedHeal(174.80, 2, 7, 6189, true, 1001911),
                new PlannedHeal(174.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(174.94, 2, 5, 25220, false, 3571),
                new PlannedHeal(175.20, 2, 6, 41291, false, 3571),
                new PlannedHeal(175.34, 2, 4, 39322, false, 3571),
                new PlannedHeal(175.47, 2, 3, 25443, false, 3571),
                new PlannedHeal(175.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(175.60, 2, 0, 41297, false, 3571),
                new PlannedHeal(175.74, 2, 7, 24877, false, 3571),
                new PlannedHeal(175.83, 3, 0, 10413, true, 1002604),
                new PlannedHeal(175.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(176.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(176.76, 4, 4, 10522, false, 1000116),
                new PlannedHeal(176.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(177.79, 2, 0, 6329, true, 1001911),
                new PlannedHeal(177.79, 2, 1, 10335, true, 1001911),
                new PlannedHeal(177.79, 2, 2, 6393, true, 1001911),
                new PlannedHeal(177.79, 2, 3, 6470, true, 1001911),
                new PlannedHeal(177.79, 2, 4, 6231, true, 1001911),
                new PlannedHeal(177.79, 2, 5, 6474, true, 1001911),
                new PlannedHeal(177.79, 2, 6, 6253, true, 1001911),
                new PlannedHeal(177.79, 2, 7, 6388, true, 1001911),
                new PlannedHeal(178.36, 0, 0, 23612, false, 3632),
                new PlannedHeal(178.54, 7, 7, 1466, true, 1302),
                new PlannedHeal(178.59, 3, 3, 10324, false, 37034),
                new PlannedHeal(178.72, 3, 4, 9758, false, 37034),
                new PlannedHeal(178.85, 3, 2, 6306, false, 37034),
                new PlannedHeal(178.99, 3, 1, 10232, false, 37034),
                new PlannedHeal(179.12, 3, 6, 10177, false, 37034),
                new PlannedHeal(179.25, 3, 7, 10271, false, 37034),
                new PlannedHeal(179.39, 3, 0, 6383, false, 37034),
                new PlannedHeal(179.52, 3, 5, 6235, false, 37034),
                new PlannedHeal(179.79, 0, 0, 2362, true, 1302),
                new PlannedHeal(180.81, 2, 0, 6310, true, 1001911),
                new PlannedHeal(180.81, 2, 1, 6410, true, 1001911),
                new PlannedHeal(180.81, 2, 2, 6496, true, 1001911),
                new PlannedHeal(180.81, 2, 3, 6417, true, 1001911),
                new PlannedHeal(180.81, 2, 4, 6293, true, 1001911),
                new PlannedHeal(180.81, 2, 5, 6216, true, 1001911),
                new PlannedHeal(180.81, 2, 6, 6483, true, 1001911),
                new PlannedHeal(180.81, 2, 7, 6261, true, 1001911),
                new PlannedHeal(180.81, 3, 0, 10568, true, 1002604),
                new PlannedHeal(182.77, 0, 0, 364, true, 1302),
                new PlannedHeal(183.30, 3, 0, 10522, true, 1002604),
                new PlannedHeal(183.79, 2, 0, 6449, true, 1001911),
                new PlannedHeal(183.79, 2, 1, 10436, true, 1001911),
                new PlannedHeal(183.79, 2, 2, 9909, true, 1001911),
                new PlannedHeal(183.79, 2, 3, 6279, true, 1001911),
                new PlannedHeal(183.79, 2, 4, 10452, true, 1001911),
                new PlannedHeal(183.79, 2, 5, 10458, true, 1001911),
                new PlannedHeal(183.79, 2, 6, 6329, true, 1001911),
                new PlannedHeal(183.79, 2, 7, 6484, true, 1001911),
                new PlannedHeal(185.79, 3, 0, 17530, true, 1002604),
                new PlannedHeal(186.77, 2, 0, 6520, true, 1001911),
                new PlannedHeal(186.77, 2, 1, 6403, true, 1001911),
                new PlannedHeal(186.77, 2, 2, 10014, true, 1001911),
                new PlannedHeal(186.77, 2, 3, 6226, true, 1001911),
                new PlannedHeal(186.77, 2, 4, 6520, true, 1001911),
                new PlannedHeal(186.77, 2, 5, 10040, true, 1001911),
                new PlannedHeal(186.77, 2, 6, 6516, true, 1001911),
                new PlannedHeal(186.77, 2, 7, 6303, true, 1001911),
                new PlannedHeal(188.29, 3, 0, 10433, true, 1002604),
                new PlannedHeal(189.67, 3, 1, 6202, true, 1002938),
                new PlannedHeal(189.76, 3, 3, 6240, true, 1002938),
                new PlannedHeal(189.80, 2, 0, 10171, true, 1001911),
                new PlannedHeal(189.80, 2, 1, 6490, true, 1001911),
                new PlannedHeal(189.80, 2, 2, 6355, true, 1001911),
                new PlannedHeal(189.80, 2, 3, 6460, true, 1001911),
                new PlannedHeal(189.80, 2, 4, 6365, true, 1001911),
                new PlannedHeal(189.80, 2, 5, 6339, true, 1001911),
                new PlannedHeal(189.80, 2, 6, 6252, true, 1001911),
                new PlannedHeal(189.80, 2, 7, 10407, true, 1001911),
                new PlannedHeal(189.80, 3, 2, 6378, true, 1002938),
                new PlannedHeal(190.11, 3, 4, 10177, true, 1002938),
                new PlannedHeal(190.16, 3, 0, 9634, true, 1002938),
                new PlannedHeal(190.20, 3, 7, 6240, true, 1002938),
                new PlannedHeal(190.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(190.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(191.58, 3, 3, 1436, true, 1302),
                new PlannedHeal(191.76, 0, 0, 2362, true, 1302),
                new PlannedHeal(191.85, 5, 5, 1628, true, 1302),
                new PlannedHeal(192.11, 2, 2, 15631, false, 37010, 25, 1.91),
                new PlannedHeal(192.25, 2, 4, 15880, false, 37010, 25, 2.04),
                new PlannedHeal(192.38, 2, 3, 15803, false, 37010, 25, 2.18),
                new PlannedHeal(192.51, 2, 1, 15580, false, 37010, 25, 2.31),
                new PlannedHeal(192.65, 1, 1, 2331, true, 1302),
                new PlannedHeal(192.65, 2, 1, 11258, true, 1003880),
                new PlannedHeal(192.65, 2, 5, 16093, false, 37010),
                new PlannedHeal(192.65, 3, 1, 6177, true, 1002938),
                new PlannedHeal(192.65, 3, 6, 6094, true, 1002938),
                new PlannedHeal(192.65, 5, 1, 2399, true, 1002598),
                new PlannedHeal(192.65, 5, 6, 2367, true, 1002598),
                new PlannedHeal(192.65, 6, 6, 1617, true, 1302),
                new PlannedHeal(192.69, 2, 5, 10842, true, 1003880),
                new PlannedHeal(192.69, 3, 5, 5949, true, 1002938),
                new PlannedHeal(192.69, 5, 5, 2311, true, 1002598),
                new PlannedHeal(192.74, 2, 3, 11220, true, 1003880),
                new PlannedHeal(192.74, 3, 3, 6156, true, 1002938),
                new PlannedHeal(192.74, 5, 3, 2391, true, 1002598),
                new PlannedHeal(192.78, 2, 2, 11350, true, 1003880),
                new PlannedHeal(192.78, 2, 6, 16155, false, 37010),
                new PlannedHeal(192.78, 3, 2, 6228, true, 1002938),
                new PlannedHeal(192.78, 5, 2, 2419, true, 1002598),
                new PlannedHeal(192.87, 2, 2, 25315, false, 16534),
                new PlannedHeal(192.92, 2, 0, 25963, false, 37010),
                new PlannedHeal(192.92, 4, 4, 1634, true, 1302),
                new PlannedHeal(193.00, 2, 4, 25568, false, 16534),
                new PlannedHeal(193.05, 2, 7, 24788, false, 37010),
                new PlannedHeal(193.09, 2, 4, 11599, true, 1003880),
                new PlannedHeal(193.09, 3, 4, 6364, true, 1002938),
                new PlannedHeal(193.09, 5, 4, 2472, true, 1002598),
                new PlannedHeal(193.14, 2, 0, 11255, true, 1003880),
                new PlannedHeal(193.14, 2, 3, 25177, false, 16534),
                new PlannedHeal(193.14, 3, 0, 6176, true, 1002938),
                new PlannedHeal(193.14, 5, 0, 2399, true, 1002598),
                new PlannedHeal(193.18, 2, 7, 11652, true, 1003880),
                new PlannedHeal(193.18, 3, 7, 6393, true, 1002938),
                new PlannedHeal(193.18, 5, 7, 2483, true, 1002598),
                new PlannedHeal(193.27, 2, 1, 39705, false, 16534),
                new PlannedHeal(193.40, 2, 5, 41082, false, 16534),
                new PlannedHeal(193.54, 2, 6, 41111, false, 16534),
                new PlannedHeal(193.54, 7, 7, 1466, true, 1302),
                new PlannedHeal(193.67, 2, 0, 24646, false, 16534),
                new PlannedHeal(193.80, 2, 7, 24823, false, 16534),
                new PlannedHeal(193.98, 2, 2, 1451, true, 1302),
                new PlannedHeal(194.55, 3, 3, 1436, true, 1302),
                new PlannedHeal(194.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(195.66, 2, 1, 11355, true, 1003880),
                new PlannedHeal(195.66, 2, 6, 10964, true, 1003880),
                new PlannedHeal(195.66, 3, 1, 6230, true, 1002938),
                new PlannedHeal(195.66, 3, 6, 6016, true, 1002938),
                new PlannedHeal(195.66, 5, 1, 2420, true, 1002598),
                new PlannedHeal(195.66, 5, 6, 2337, true, 1002598),
                new PlannedHeal(195.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(195.71, 2, 5, 11329, true, 1003880),
                new PlannedHeal(195.71, 3, 5, 6216, true, 1002938),
                new PlannedHeal(195.71, 5, 5, 2415, true, 1002598),
                new PlannedHeal(195.75, 2, 3, 10898, true, 1003880),
                new PlannedHeal(195.75, 3, 3, 5980, true, 1002938),
                new PlannedHeal(195.75, 5, 3, 2323, true, 1002598),
                new PlannedHeal(195.80, 2, 2, 11672, true, 1003880),
                new PlannedHeal(195.80, 3, 2, 6404, true, 1002938),
                new PlannedHeal(195.80, 5, 2, 2487, true, 1002598),
                new PlannedHeal(195.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(196.11, 2, 4, 13219, true, 1003880),
                new PlannedHeal(196.11, 3, 4, 7253, true, 1002938),
                new PlannedHeal(196.11, 5, 4, 2817, true, 1002598),
                new PlannedHeal(196.15, 2, 0, 11571, true, 1003880),
                new PlannedHeal(196.15, 3, 0, 6349, true, 1002938),
                new PlannedHeal(196.15, 5, 0, 2466, true, 1002598),
                new PlannedHeal(196.20, 2, 7, 11202, true, 1003880),
                new PlannedHeal(196.20, 3, 7, 6146, true, 1002938),
                new PlannedHeal(196.20, 5, 7, 2387, true, 1002598),
                new PlannedHeal(196.55, 7, 7, 1466, true, 1302),
                new PlannedHeal(196.95, 2, 2, 1451, true, 1302),
                new PlannedHeal(197.57, 3, 3, 1436, true, 1302),
                new PlannedHeal(198.64, 2, 1, 11082, true, 1003880),
                new PlannedHeal(198.64, 2, 6, 11601, true, 1003880),
                new PlannedHeal(198.64, 3, 1, 6080, true, 1002938),
                new PlannedHeal(198.64, 3, 6, 6365, true, 1002938),
                new PlannedHeal(198.64, 5, 1, 2361, true, 1002598),
                new PlannedHeal(198.64, 5, 6, 2472, true, 1002598),
                new PlannedHeal(198.64, 6, 6, 1617, true, 1302),
                new PlannedHeal(198.72, 2, 5, 17608, true, 1003880),
                new PlannedHeal(198.72, 3, 5, 9661, true, 1002938),
                new PlannedHeal(198.72, 5, 5, 3752, true, 1002598),
                new PlannedHeal(198.77, 2, 3, 15267, true, 1003880),
                new PlannedHeal(198.77, 3, 3, 8376, true, 1002938),
                new PlannedHeal(198.77, 5, 3, 3254, true, 1002598),
                new PlannedHeal(198.81, 2, 2, 11097, true, 1003880),
                new PlannedHeal(198.81, 3, 2, 6088, true, 1002938),
                new PlannedHeal(198.81, 5, 2, 2365, true, 1002598),
                new PlannedHeal(198.90, 4, 4, 1634, true, 1302),
                new PlannedHeal(199.08, 2, 4, 17089, true, 1003880),
                new PlannedHeal(199.08, 3, 4, 9376, true, 1002938),
                new PlannedHeal(199.08, 5, 4, 3642, true, 1002598),
                new PlannedHeal(199.12, 2, 0, 13552, true, 1003880),
                new PlannedHeal(199.12, 3, 0, 7436, true, 1002938),
                new PlannedHeal(199.12, 5, 0, 2888, true, 1002598),
                new PlannedHeal(199.17, 2, 7, 15607, true, 1003880),
                new PlannedHeal(199.17, 3, 7, 8563, true, 1002938),
                new PlannedHeal(199.17, 5, 7, 3326, true, 1002598),
                new PlannedHeal(199.97, 2, 2, 184, true, 1302),
                new PlannedHeal(201.66, 2, 1, 11078, true, 1003880),
                new PlannedHeal(201.66, 2, 6, 13789, true, 1003880),
                new PlannedHeal(201.66, 3, 1, 6078, true, 1002938),
                new PlannedHeal(201.66, 3, 6, 7566, true, 1002938),
                new PlannedHeal(201.66, 5, 1, 2361, true, 1002598),
                new PlannedHeal(201.66, 5, 6, 2938, true, 1002598),
                new PlannedHeal(201.66, 6, 6, 1617, true, 1302),
                new PlannedHeal(201.70, 2, 5, 16590, true, 1003880),
                new PlannedHeal(201.70, 3, 5, 9102, true, 1002938),
                new PlannedHeal(201.70, 5, 5, 3536, true, 1002598),
                new PlannedHeal(201.75, 2, 3, 11120, true, 1003880),
                new PlannedHeal(201.75, 3, 3, 6102, true, 1002938),
                new PlannedHeal(201.75, 5, 3, 2370, true, 1002598),
                new PlannedHeal(201.79, 2, 2, 13364, true, 1003880),
                new PlannedHeal(201.79, 3, 2, 7332, true, 1002938),
                new PlannedHeal(201.79, 5, 2, 2848, true, 1002598),
                new PlannedHeal(202.10, 2, 4, 11246, true, 1003880),
                new PlannedHeal(202.10, 3, 4, 6170, true, 1002938),
                new PlannedHeal(202.10, 5, 4, 2396, true, 1002598),
                new PlannedHeal(202.14, 2, 0, 14713, true, 1003880),
                new PlannedHeal(202.14, 3, 0, 8073, true, 1002938),
                new PlannedHeal(202.14, 5, 0, 3135, true, 1002598),
                new PlannedHeal(202.19, 2, 7, 11339, true, 1003880),
                new PlannedHeal(202.19, 3, 7, 6222, true, 1002938),
                new PlannedHeal(202.19, 5, 7, 2417, true, 1002598),
                new PlannedHeal(204.63, 2, 1, 17072, true, 1003880),
                new PlannedHeal(204.63, 2, 6, 13689, true, 1003880),
                new PlannedHeal(204.63, 3, 6, 7511, true, 1002938),
                new PlannedHeal(204.63, 5, 1, 3638, true, 1002598),
                new PlannedHeal(204.63, 5, 6, 2917, true, 1002598),
                new PlannedHeal(204.72, 2, 5, 15577, true, 1003880),
                new PlannedHeal(204.72, 3, 5, 8547, true, 1002938),
                new PlannedHeal(204.72, 5, 5, 3319, true, 1002598),
                new PlannedHeal(204.76, 2, 3, 11020, true, 1003880),
                new PlannedHeal(204.76, 5, 3, 2348, true, 1002598),
                new PlannedHeal(204.81, 2, 2, 16108, true, 1003880),
                new PlannedHeal(204.81, 5, 2, 3433, true, 1002598),
                new PlannedHeal(205.08, 2, 4, 11154, true, 1003880),
                new PlannedHeal(205.08, 5, 4, 2377, true, 1002598),
                new PlannedHeal(205.17, 2, 0, 11554, true, 1003880),
                new PlannedHeal(205.17, 5, 0, 2461, true, 1002598),
                new PlannedHeal(205.21, 2, 7, 11175, true, 1003880),
                new PlannedHeal(205.21, 5, 7, 2381, true, 1002598),
                new PlannedHeal(207.65, 2, 6, 10639, true, 1003880),
                new PlannedHeal(208.53, 7, 7, 1466, true, 1302),
                new PlannedHeal(208.98, 2, 2, 1451, true, 1302),
                new PlannedHeal(209.56, 3, 3, 1436, true, 1302),
                new PlannedHeal(209.78, 0, 0, 2061, true, 1302),
                new PlannedHeal(209.82, 5, 5, 1628, true, 1302),
                new PlannedHeal(210.62, 1, 1, 2023, true, 1302),
                new PlannedHeal(210.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(211.56, 7, 7, 1466, true, 1302),
                new PlannedHeal(211.96, 2, 2, 1451, true, 1302),
                new PlannedHeal(212.41, 3, 0, 10465, true, 1002604),
                new PlannedHeal(212.54, 3, 3, 1436, true, 1302),
                new PlannedHeal(212.85, 5, 5, 1622, true, 1302),
                new PlannedHeal(213.92, 4, 4, 1632, true, 1302),
                new PlannedHeal(214.54, 7, 7, 109, true, 1302),
                new PlannedHeal(214.81, 3, 0, 17548, true, 1002604),
                new PlannedHeal(214.95, 0, 0, 39518, false, 3643),
                new PlannedHeal(214.95, 2, 2, 228, true, 1302),
                new PlannedHeal(215.17, 0, 0, 14971, false, 3632),
                new PlannedHeal(215.57, 3, 3, 238, true, 1302),
                new PlannedHeal(216.11, 2, 2, 40474, false, 3571),
                new PlannedHeal(216.33, 3, 0, 10799, true, 1002604),
                new PlannedHeal(217.04, 2, 4, 41750, false, 3571),
                new PlannedHeal(218.86, 3, 0, 17492, true, 1002604),
                new PlannedHeal(222.37, 3, 0, 17588, true, 1002604),
                new PlannedHeal(222.90, 4, 4, 16962, false, 1000116),
                new PlannedHeal(224.86, 3, 0, 17023, true, 1002604),
                new PlannedHeal(227.36, 3, 0, 10631, true, 1002604),
                new PlannedHeal(229.82, 3, 0, 16848, true, 1002604),
                new PlannedHeal(232.27, 3, 0, 10457, true, 1002604),
                new PlannedHeal(233.84, 5, 5, 1628, true, 1302),
                new PlannedHeal(234.33, 3, 0, 10434, true, 1002604),
                new PlannedHeal(234.64, 1, 1, 2331, true, 1302),
                new PlannedHeal(234.91, 1, 1, 29669, false, 25749, 27, 0.40),
                new PlannedHeal(234.91, 4, 4, 1634, true, 1302),
                new PlannedHeal(236.83, 5, 5, 1628, true, 1302),
                new PlannedHeal(237.40, 1, 1, 29574, false, 25750),
                new PlannedHeal(237.89, 4, 4, 1634, true, 1302),
                new PlannedHeal(238.21, 3, 0, 10860, true, 1002604),
                new PlannedHeal(238.96, 3, 4, 37762, false, 24296),
                new PlannedHeal(239.19, 2, 5, 25099, false, 16534),
                new PlannedHeal(239.32, 2, 4, 25574, false, 16534),
                new PlannedHeal(239.86, 5, 5, 1628, true, 1302),
                new PlannedHeal(241.19, 3, 0, 9896, true, 1002604),
                new PlannedHeal(241.90, 3, 5, 33336, false, 24296),
                new PlannedHeal(243.91, 3, 0, 15689, true, 1002604),
                new PlannedHeal(246.40, 3, 0, 9953, true, 1002604),
                new PlannedHeal(248.89, 3, 0, 15559, true, 1002604),
                new PlannedHeal(251.38, 3, 0, 9593, true, 1002604),
                new PlannedHeal(253.87, 3, 0, 9628, true, 1002604),
                new PlannedHeal(257.03, 3, 3, 5594, false, 37034),
                new PlannedHeal(257.17, 3, 4, 5715, false, 37034),
                new PlannedHeal(257.30, 3, 1, 8980, false, 37034),
                new PlannedHeal(257.44, 3, 5, 5679, false, 37034),
                new PlannedHeal(257.57, 3, 2, 9386, false, 37034),
                new PlannedHeal(257.70, 3, 0, 5557, false, 37034),
                new PlannedHeal(257.84, 3, 7, 5758, false, 37034),
                new PlannedHeal(257.97, 3, 6, 5591, false, 37034),
                new PlannedHeal(258.64, 3, 1, 5916, true, 1002938),
                new PlannedHeal(258.64, 3, 6, 5956, true, 1002938),
                new PlannedHeal(258.73, 3, 3, 5824, true, 1002938),
                new PlannedHeal(258.73, 3, 5, 5901, true, 1002938),
                new PlannedHeal(258.77, 3, 2, 9312, true, 1002938),
                new PlannedHeal(259.08, 3, 4, 6017, true, 1002938),
                new PlannedHeal(259.13, 3, 0, 5625, true, 1002938),
                new PlannedHeal(259.17, 3, 7, 5485, true, 1002938),
                new PlannedHeal(261.66, 3, 1, 5857, true, 1002938),
                new PlannedHeal(261.66, 3, 6, 9311, true, 1002938),
                new PlannedHeal(261.70, 3, 5, 5525, true, 1002938),
                new PlannedHeal(261.75, 3, 3, 5500, true, 1002938),
                new PlannedHeal(261.79, 3, 2, 8930, true, 1002938),
                new PlannedHeal(262.10, 3, 4, 5503, true, 1002938),
                new PlannedHeal(262.15, 3, 0, 5979, true, 1002938),
                new PlannedHeal(262.19, 3, 7, 9413, true, 1002938),
                new PlannedHeal(264.63, 3, 1, 5873, true, 1002938),
                new PlannedHeal(264.63, 3, 6, 5939, true, 1002938),
                new PlannedHeal(264.72, 3, 5, 5601, true, 1002938),
                new PlannedHeal(264.77, 3, 3, 5641, true, 1002938),
                new PlannedHeal(264.81, 3, 2, 5658, true, 1002938),
                new PlannedHeal(265.08, 3, 4, 8896, true, 1002938),
                new PlannedHeal(265.16, 3, 0, 9115, true, 1002938),
                new PlannedHeal(265.21, 3, 7, 5757, true, 1002938),
            });

        /// <summary>
        /// P3（暗之巫女）：零點＝融合（0x9D22）；到 P4 零點（那一場 181.17 秒）。
        /// 普攻 40264；出招 21 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝首領（17831）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P3 = new IncomingPhase(3, 1.09, // 出招間隔（秒）
            new uint[] { 40264 }, // 普攻：普攻（P3）
            new double[] { 0.00, 32.58, 44.50, 49.63, 54.49, 59.62, 64.47, 70.62, 76.48, 80.89, 88.99, 97.50, 125.45, 127.41, 138.52, 144.45, 146.41, 149.22, 153.45, 158.52, 172.30 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 1, 0, 1176, 0.2f, 0, 0, 1, 0.00), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 2, 1176, 0.2f, 0, 0, 1, 0.00), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 3, 1176, 0.2f, 0, 0, 1, 0.00), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 4, 1176, 0.2f, 0, 0, 1, 0.00), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 5, 1176, 0.2f, 0, 0, 1, 0.00), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 6, 1176, 0.2f, 0, 0, 1, 0.00), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 1, 7, 1176, 0.2f, 0, 0, 1, 0.00), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.00, 3, 0, 2609, 18.7f, 0, 20005, 1, 0.00), // H2 → MT 均衡預後
                new PlannedStatus(0.00, 3, 0, 2618, 5.7f, 0, 0, 1, 0.00), // H2 → MT 堅角清汁
                new PlannedStatus(0.00, 3, 1, 2609, 18.7f, 0, 32328, 1, 0.00), // H2 → ST 均衡預後
                new PlannedStatus(0.00, 3, 1, 2618, 5.6f, 0, 0, 1, 0.00), // H2 → ST 堅角清汁
                new PlannedStatus(0.00, 3, 2, 2609, 18.7f, 0, 33789, 1, 0.00), // H2 → H1 均衡預後
                new PlannedStatus(0.00, 3, 2, 2618, 5.8f, 0, 0, 1, 0.00), // H2 → H1 堅角清汁
                new PlannedStatus(0.00, 3, 3, 2609, 18.7f, 0, 20138, 1, 0.00), // H2 → H2 均衡預後
                new PlannedStatus(0.00, 3, 3, 2618, 5.1f, 0, 0, 1, 0.00), // H2 → H2 堅角清汁
                new PlannedStatus(0.00, 3, 4, 2609, 18.7f, 0, 20574, 1, 0.00), // H2 → D1 均衡預後
                new PlannedStatus(0.00, 3, 4, 2618, 5.3f, 0, 0, 1, 0.00), // H2 → D1 堅角清汁
                new PlannedStatus(0.00, 3, 5, 2609, 18.7f, 0, 20444, 1, 0.00), // H2 → D2 均衡預後
                new PlannedStatus(0.00, 3, 5, 2618, 5.4f, 0, 0, 1, 0.00), // H2 → D2 堅角清汁
                new PlannedStatus(0.00, 3, 6, 2609, 18.7f, 0, 0, 1, 0.00), // H2 → D3 均衡預後
                new PlannedStatus(0.00, 3, 6, 2618, 6.1f, 0, 0, 1, 0.00), // H2 → D3 堅角清汁
                new PlannedStatus(0.00, 3, 7, 2609, 18.7f, 0, 20728, 1, 0.00), // H2 → D4 均衡預後
                new PlannedStatus(0.00, 3, 7, 2618, 5.9f, 0, 0, 1, 0.00), // H2 → D4 堅角清汁
                new PlannedStatus(0.00, 5, 5, 2597, 3.6f, 0, 16286, 1, 0.00), // D2 → D2 神秘紋
                new PlannedStatus(0.22, 1, 0, 1176, 3.0f, 0, 0, 1, 0.22), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 2, 1176, 3.0f, 0, 0, 1, 0.22), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 3, 1176, 3.0f, 0, 0, 1, 0.22), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 4, 1176, 3.0f, 0, 0, 1, 0.22), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 5, 1176, 3.0f, 0, 0, 1, 0.22), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 6, 1176, 3.0f, 0, 0, 1, 0.22), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(0.22, 1, 7, 1176, 5.0f, 0, 0, 1, 0.22), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 0, 1176, 3.0f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 2, 1176, 5.0f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 3, 1176, 3.0f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 4, 1176, 3.0f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 5, 1176, 3.0f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(3.20, 1, 6, 1176, 3.0f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(6.22, 1, 0, 1176, 5.0f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(6.22, 1, 3, 1176, 5.0f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(6.22, 1, 4, 1176, 5.0f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(6.22, 1, 5, 1176, 5.0f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(6.22, 1, 6, 1176, 5.0f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(21.97, 3, 0, 2609, 30.0f, 0, 22640), // H2 → MT 均衡預後
                new PlannedStatus(21.97, 3, 1, 2609, 30.0f, 0, 22561), // H2 → ST 均衡預後
                new PlannedStatus(21.97, 3, 2, 2609, 30.0f, 0, 23079), // H2 → H1 均衡預後
                new PlannedStatus(21.97, 3, 3, 2609, 30.0f, 0, 22305), // H2 → H2 均衡預後
                new PlannedStatus(21.97, 3, 4, 2609, 30.0f, 0, 22050), // H2 → D1 均衡預後
                new PlannedStatus(21.97, 3, 5, 2609, 30.0f, 0, 35168), // H2 → D2 均衡預後
                new PlannedStatus(21.97, 3, 6, 2609, 30.0f, 0, 23079), // H2 → D3 均衡預後
                new PlannedStatus(21.97, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(22.90, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(23.44, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(23.57, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(23.70, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(23.84, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(23.97, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(24.10, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(24.24, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(24.37, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(26.02, 6, -1, 860, 10.0f, 0), // D3 → 首領 武裝解除
                new PlannedStatus(27.14, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(27.27, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(27.40, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(27.54, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(27.67, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(27.80, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(27.94, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(28.07, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(29.05, 4, -1, 1195, 15.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(29.32, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(34.45, 3, 0, 2609, 30.0f, 0, 33397, 2, 1.88), // H2 → MT 均衡預後
                new PlannedStatus(34.45, 3, 1, 2609, 30.0f, 0, 34462, 2, 1.88), // H2 → ST 均衡預後
                new PlannedStatus(34.45, 3, 2, 2609, 30.0f, 0, 34142, 2, 1.88), // H2 → H1 均衡預後
                new PlannedStatus(34.45, 3, 3, 2609, 30.0f, 0, 34437, 2, 1.88), // H2 → H2 均衡預後
                new PlannedStatus(34.45, 3, 4, 2609, 30.0f, 0, 33433, 2, 1.88), // H2 → D1 均衡預後
                new PlannedStatus(34.45, 3, 5, 2609, 30.0f, 0, 34239, 2, 1.88), // H2 → D2 均衡預後
                new PlannedStatus(34.45, 3, 6, 2609, 30.0f, 0, 52938, 2, 1.88), // H2 → D3 均衡預後
                new PlannedStatus(34.45, 3, 7, 2609, 30.0f, 0, 34347, 2, 1.88), // H2 → D4 均衡預後
                new PlannedStatus(40.12, 3, 0, 2643, 15.0f, 0), // H2 → MT 狀態 2643
                new PlannedStatus(40.25, 3, 7, 2643, 14.8f, 0), // H2 → D4 狀態 2643
                new PlannedStatus(40.30, 3, 4, 2643, 14.8f, 0), // H2 → D1 狀態 2643
                new PlannedStatus(40.74, 3, 3, 2643, 15.0f, 0), // H2 → H2 狀態 2643
                new PlannedStatus(40.88, 3, 2, 2643, 15.0f, 0), // H2 → H1 狀態 2643
                new PlannedStatus(41.01, 3, 5, 2643, 15.0f, 0), // H2 → D2 狀態 2643
                new PlannedStatus(41.28, 3, 6, 2643, 15.0f, 0), // H2 → D3 狀態 2643
                new PlannedStatus(41.68, 3, 1, 2643, 15.0f, 0), // H2 → ST 狀態 2643
                new PlannedStatus(46.73, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(46.73, 3, 0, 3365, 30.0f, 0, 18363), // H2 → MT 狀態 3365
                new PlannedStatus(46.73, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(46.73, 3, 1, 3365, 30.0f, 0), // H2 → ST 狀態 3365
                new PlannedStatus(46.73, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(46.73, 3, 2, 3365, 30.0f, 0, 19153), // H2 → H1 狀態 3365
                new PlannedStatus(46.73, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(46.73, 3, 3, 3365, 30.0f, 0, 29723), // H2 → H2 狀態 3365
                new PlannedStatus(46.73, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(46.73, 3, 4, 3365, 30.0f, 0), // H2 → D1 狀態 3365
                new PlannedStatus(46.73, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(46.73, 3, 5, 3365, 30.0f, 0, 18345), // H2 → D2 狀態 3365
                new PlannedStatus(46.73, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(46.73, 3, 6, 3365, 30.0f, 0, 30816), // H2 → D3 狀態 3365
                new PlannedStatus(46.73, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(46.73, 3, 7, 3365, 30.0f, 0), // H2 → D4 狀態 3365
                new PlannedStatus(48.34, 2, 0, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → MT 節制
                new PlannedStatus(48.34, 2, 1, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → ST 節制
                new PlannedStatus(48.34, 2, 2, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → H1 節制
                new PlannedStatus(48.34, 2, 3, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → H2 節制
                new PlannedStatus(48.34, 2, 4, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → D1 節制
                new PlannedStatus(48.34, 2, 5, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → D2 節制
                new PlannedStatus(48.34, 2, 6, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → D3 節制
                new PlannedStatus(48.34, 2, 7, 1873, 3.0f, 0, 0, 4, -1.29), // H1 → D4 節制
                new PlannedStatus(50.57, 3, 0, 2609, 30.0f, 0, 0, 4, 0.94), // H2 → MT 均衡預後
                new PlannedStatus(50.57, 3, 1, 2609, 30.0f, 0, 0, 4, 0.94), // H2 → ST 均衡預後
                new PlannedStatus(50.57, 3, 2, 2609, 30.0f, 0, 32598, 4, 0.94), // H2 → H1 均衡預後
                new PlannedStatus(50.57, 3, 3, 2609, 30.0f, 0, 21218, 4, 0.94), // H2 → H2 均衡預後
                new PlannedStatus(50.57, 3, 4, 2609, 30.0f, 0, 0, 4, 0.94), // H2 → D1 均衡預後
                new PlannedStatus(50.57, 3, 5, 2609, 30.0f, 0, 32004, 4, 0.94), // H2 → D2 均衡預後
                new PlannedStatus(50.57, 3, 6, 2609, 30.0f, 0, 20617, 4, 0.94), // H2 → D3 均衡預後
                new PlannedStatus(50.57, 3, 7, 2609, 30.0f, 0, 32709, 4, 0.94), // H2 → D4 均衡預後
                new PlannedStatus(50.93, 2, 0, 3903, 10.0f, 0, 0, 4, 1.30), // H1 → MT 狀態 3903
                new PlannedStatus(50.93, 2, 1, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → ST 狀態 3903
                new PlannedStatus(50.93, 2, 2, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → H1 狀態 3903
                new PlannedStatus(50.93, 2, 3, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → H2 狀態 3903
                new PlannedStatus(50.93, 2, 4, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → D1 狀態 3903
                new PlannedStatus(50.93, 2, 5, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → D2 狀態 3903
                new PlannedStatus(50.93, 2, 6, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → D3 狀態 3903
                new PlannedStatus(50.93, 2, 7, 3903, 10.0f, 0, 24525, 4, 1.30), // H1 → D4 狀態 3903
                new PlannedStatus(51.37, 2, 0, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → MT 節制
                new PlannedStatus(51.37, 2, 1, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → ST 節制
                new PlannedStatus(51.37, 2, 2, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → H1 節制
                new PlannedStatus(51.37, 2, 3, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → H2 節制
                new PlannedStatus(51.37, 2, 4, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → D1 節制
                new PlannedStatus(51.37, 2, 5, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → D2 節制
                new PlannedStatus(51.37, 2, 6, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → D3 節制
                new PlannedStatus(51.37, 2, 7, 1873, 3.0f, 0, 0, 4, 1.74), // H1 → D4 節制
                new PlannedStatus(53.24, 1, 0, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → MT 聖光幕簾
                new PlannedStatus(53.24, 1, 1, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → ST 聖光幕簾
                new PlannedStatus(53.24, 1, 2, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → H1 聖光幕簾
                new PlannedStatus(53.24, 1, 3, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → H2 聖光幕簾
                new PlannedStatus(53.24, 1, 4, 1362, 30.0f, 0, 0, 5, -1.25), // ST → D1 聖光幕簾
                new PlannedStatus(53.24, 1, 5, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → D2 聖光幕簾
                new PlannedStatus(53.24, 1, 6, 1362, 30.0f, 0, 23315, 5, -1.25), // ST → D3 聖光幕簾
                new PlannedStatus(53.24, 1, 7, 1362, 30.0f, 0, 0, 5, -1.25), // ST → D4 聖光幕簾
                new PlannedStatus(54.36, 2, 0, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → MT 節制
                new PlannedStatus(54.36, 2, 1, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → ST 節制
                new PlannedStatus(54.36, 2, 2, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → H1 節制
                new PlannedStatus(54.36, 2, 3, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → H2 節制
                new PlannedStatus(54.36, 2, 4, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → D1 節制
                new PlannedStatus(54.36, 2, 5, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → D2 節制
                new PlannedStatus(54.36, 2, 6, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → D3 節制
                new PlannedStatus(54.36, 2, 7, 1873, 3.0f, 0, 0, 5, -0.13), // H1 → D4 節制
                new PlannedStatus(54.49, 3, 3, 2618, 15.0f, 0, 0, 5, 0.00), // H2 → H2 堅角清汁
                new PlannedStatus(54.63, 3, 7, 2618, 15.0f, 0, 0, 5, 0.13), // H2 → D4 堅角清汁
                new PlannedStatus(54.76, 3, 4, 2618, 15.0f, 0, 0, 5, 0.27), // H2 → D1 堅角清汁
                new PlannedStatus(54.89, 3, 6, 2618, 15.0f, 0, 0, 5, 0.40), // H2 → D3 堅角清汁
                new PlannedStatus(55.03, 3, 2, 2618, 15.0f, 0, 0, 5, 0.54), // H2 → H1 堅角清汁
                new PlannedStatus(55.16, 3, 1, 2618, 15.0f, 0, 0, 5, 0.67), // H2 → ST 堅角清汁
                new PlannedStatus(55.30, 3, 0, 2618, 15.0f, 0, 0, 5, 0.80), // H2 → MT 堅角清汁
                new PlannedStatus(55.43, 3, 5, 2618, 15.0f, 0, 0, 5, 0.94), // H2 → D2 堅角清汁
                new PlannedStatus(57.35, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(57.35, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(57.35, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(57.35, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(57.35, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(57.35, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(57.35, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(57.35, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(60.37, 2, 0, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → MT 節制
                new PlannedStatus(60.37, 2, 1, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → ST 節制
                new PlannedStatus(60.37, 2, 2, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → H1 節制
                new PlannedStatus(60.37, 2, 3, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → H2 節制
                new PlannedStatus(60.37, 2, 4, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → D1 節制
                new PlannedStatus(60.37, 2, 5, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → D2 節制
                new PlannedStatus(60.37, 2, 6, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → D3 節制
                new PlannedStatus(60.37, 2, 7, 1873, 3.0f, 0, 0, 6, 0.76), // H1 → D4 節制
                new PlannedStatus(63.36, 2, 0, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → MT 節制
                new PlannedStatus(63.36, 2, 1, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → ST 節制
                new PlannedStatus(63.36, 2, 2, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → H1 節制
                new PlannedStatus(63.36, 2, 3, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → H2 節制
                new PlannedStatus(63.36, 2, 4, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → D1 節制
                new PlannedStatus(63.36, 2, 5, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → D2 節制
                new PlannedStatus(63.36, 2, 6, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → D3 節制
                new PlannedStatus(63.36, 2, 7, 1873, 3.0f, 0, 0, 7, -1.11), // H1 → D4 節制
                new PlannedStatus(66.38, 2, 0, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → MT 節制
                new PlannedStatus(66.38, 2, 1, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → ST 節制
                new PlannedStatus(66.38, 2, 2, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → H1 節制
                new PlannedStatus(66.38, 2, 3, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → H2 節制
                new PlannedStatus(66.38, 2, 4, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → D1 節制
                new PlannedStatus(66.38, 2, 5, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → D2 節制
                new PlannedStatus(66.38, 2, 6, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → D3 節制
                new PlannedStatus(66.38, 2, 7, 1873, 5.0f, 0, 0, 7, 1.91), // H1 → D4 節制
                new PlannedStatus(67.59, 3, 0, 2609, 30.0f, 0, 20055), // H2 → MT 均衡預後
                new PlannedStatus(67.59, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(67.59, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(67.59, 3, 3, 2609, 30.0f, 0, 33238), // H2 → H2 均衡預後
                new PlannedStatus(67.59, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(67.59, 3, 5, 2609, 30.0f, 0, 20527), // H2 → D2 均衡預後
                new PlannedStatus(67.59, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(67.59, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(69.10, 5, 5, 2597, 5.0f, 0, 16286, 8, -1.52), // D2 → D2 神秘紋
                new PlannedStatus(72.57, 3, 0, 2609, 30.0f, 0, 33516, 8, 1.96), // H2 → MT 均衡預後
                new PlannedStatus(72.57, 3, 1, 2609, 30.0f, 0, 32324, 8, 1.96), // H2 → ST 均衡預後
                new PlannedStatus(72.57, 3, 2, 2609, 30.0f, 0, 20070, 8, 1.96), // H2 → H1 均衡預後
                new PlannedStatus(72.57, 3, 4, 2609, 30.0f, 0, 20487, 8, 1.96), // H2 → D1 均衡預後
                new PlannedStatus(72.57, 3, 5, 2609, 30.0f, 0, 20059, 8, 1.96), // H2 → D2 均衡預後
                new PlannedStatus(72.57, 3, 6, 2609, 30.0f, 0, 32461, 8, 1.96), // H2 → D3 均衡預後
                new PlannedStatus(72.57, 3, 7, 2609, 30.0f, 0, 21139, 8, 1.96), // H2 → D4 均衡預後
                new PlannedStatus(78.88, 5, -1, 1195, 15.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(79.73, 2, 2, 1219, 10.0f, 0, 0, 10, -1.16), // H1 → H1 全大赦（告解）
                new PlannedStatus(79.86, 2, 6, 1219, 10.0f, 0, 0, 10, -1.03), // H1 → D3 全大赦（告解）
                new PlannedStatus(79.95, 6, 6, 1951, 15.0f, 0, 0, 10, -0.94), // D3 → D3 策動
                new PlannedStatus(80.00, 2, 5, 1219, 10.0f, 0, 0, 10, -0.89), // H1 → D2 全大赦（告解）
                new PlannedStatus(80.09, 6, 2, 1951, 15.0f, 0, 0, 10, -0.80), // D3 → H1 策動
                new PlannedStatus(80.13, 2, 3, 1219, 10.0f, 0, 0, 10, -0.76), // H1 → H2 全大赦（告解）
                new PlannedStatus(80.22, 6, 5, 1951, 15.0f, 0, 0, 10, -0.67), // D3 → D2 策動
                new PlannedStatus(80.27, 2, 7, 1219, 10.0f, 0, 0, 10, -0.62), // H1 → D4 全大赦（告解）
                new PlannedStatus(80.36, 6, 7, 1951, 15.0f, 0, 0, 10, -0.53), // D3 → D4 策動
                new PlannedStatus(80.40, 2, 0, 1219, 10.0f, 0, 0, 10, -0.49), // H1 → MT 全大赦（告解）
                new PlannedStatus(80.49, 1, -1, 1193, 15.0f, 0, 0, 10, -0.40), // ST → 首領 雪仇
                new PlannedStatus(80.49, 6, 3, 1951, 15.0f, 0, 0, 10, -0.40), // D3 → H2 策動
                new PlannedStatus(80.53, 2, 1, 1219, 10.0f, 0, 0, 10, -0.36), // H1 → ST 全大赦（告解）
                new PlannedStatus(80.62, 6, 0, 1951, 15.0f, 0, 0, 10, -0.27), // D3 → MT 策動
                new PlannedStatus(80.67, 2, 4, 1219, 10.0f, 0, 0, 10, -0.22), // H1 → D1 全大赦（告解）
                new PlannedStatus(80.76, 6, 1, 1951, 15.0f, 0, 0, 10, -0.13), // D3 → ST 策動
                new PlannedStatus(80.89, 6, 4, 1951, 15.0f, 0, 0, 10, 0.00), // D3 → D1 策動
                new PlannedStatus(81.56, 3, 1, 2609, 30.0f, 0, 0, 10, 0.67), // H2 → ST 均衡預後
                new PlannedStatus(81.56, 3, 4, 2609, 30.0f, 0, 21139, 10, 0.67), // H2 → D1 均衡預後
                new PlannedStatus(81.56, 3, 0, 2609, 30.0f, 0, 20131, 10, 0.67), // H2 → MT 均衡預後
                new PlannedStatus(81.56, 3, 2, 2609, 30.0f, 0, 20764, 10, 0.67), // H2 → H1 均衡預後
                new PlannedStatus(81.56, 3, 3, 2609, 30.0f, 0, 20480, 10, 0.67), // H2 → H2 均衡預後
                new PlannedStatus(81.56, 3, 5, 2609, 30.0f, 0, 20980, 10, 0.67), // H2 → D2 均衡預後
                new PlannedStatus(81.56, 3, 6, 2609, 30.0f, 0, 20268, 10, 0.67), // H2 → D3 均衡預後
                new PlannedStatus(81.56, 3, 7, 2609, 30.0f, 0, 32828, 10, 0.67), // H2 → D4 均衡預後
                new PlannedStatus(87.16, 3, 3, 2618, 15.0f, 0, 0, 11, -1.82), // H2 → H2 堅角清汁
                new PlannedStatus(87.30, 3, 1, 2618, 15.0f, 0, 0, 11, -1.69), // H2 → ST 堅角清汁
                new PlannedStatus(87.43, 3, 7, 2618, 15.0f, 0, 0, 11, -1.56), // H2 → D4 堅角清汁
                new PlannedStatus(87.56, 3, 5, 2618, 15.0f, 0, 0, 11, -1.42), // H2 → D2 堅角清汁
                new PlannedStatus(87.70, 3, 6, 2618, 15.0f, 0, 0, 11, -1.29), // H2 → D3 堅角清汁
                new PlannedStatus(87.83, 3, 4, 2618, 15.0f, 0, 0, 11, -1.16), // H2 → D1 堅角清汁
                new PlannedStatus(87.96, 3, 0, 2618, 15.0f, 0, 0, 11, -1.02), // H2 → MT 堅角清汁
                new PlannedStatus(88.10, 3, 2, 2618, 15.0f, 0, 0, 11, -0.89), // H2 → H1 堅角清汁
                new PlannedStatus(90.32, 0, 0, 3835, 15.0f, 0, 0, 11, 1.34), // MT → MT 暗影衛
                new PlannedStatus(92.46, 2, 0, 2708, 8.0f, 0), // H1 → MT 水流幕
                new PlannedStatus(95.36, 2, 0, 1218, 15.0f, 0, 33721), // H1 → MT 神祝禱
                new PlannedStatus(95.49, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(96.48, 1, 0, 1174, 8.0f, 0, 0, 12, -1.03), // ST → MT 干預
                new PlannedStatus(96.48, 1, 0, 2675, 4.0f, 0, 0, 12, -1.03), // ST → MT 騎士的堅守
                new PlannedStatus(97.28, 0, 0, 1178, 7.0f, 0, 59073, 12, -0.22), // MT → MT 至黑之夜
                new PlannedStatus(119.80, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(119.93, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(120.02, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(120.06, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(120.15, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(120.19, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(120.28, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(120.33, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(120.42, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(120.46, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(120.51, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(120.55, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(120.59, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(120.68, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(120.73, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(120.82, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(120.82, 5, 5, 2597, 5.0f, 0), // D2 → D2 神秘紋
                new PlannedStatus(120.95, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(120.95, 3, 0, 2609, 30.0f, 0, 22701), // H2 → MT 均衡預後
                new PlannedStatus(120.95, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(120.95, 3, 2, 2609, 30.0f, 0, 36846), // H2 → H1 均衡預後
                new PlannedStatus(120.95, 3, 3, 2609, 30.0f, 0, 22730), // H2 → H2 均衡預後
                new PlannedStatus(120.95, 3, 4, 2609, 30.0f, 0, 22255), // H2 → D1 均衡預後
                new PlannedStatus(120.95, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(120.95, 3, 6, 2609, 30.0f, 0, 22669), // H2 → D3 均衡預後
                new PlannedStatus(120.95, 3, 7, 2609, 30.0f, 0, 22939), // H2 → D4 均衡預後
                new PlannedStatus(135.97, 1, 1, 1191, 20.0f, 0), // ST → ST 鐵壁
                new PlannedStatus(138.43, 1, 1, 3829, 15.0f, 0, 0, 15, -0.09), // ST → ST 極致防禦
                new PlannedStatus(138.43, 1, 1, 3830, 15.0f, 0, 0, 15, -0.09), // ST → ST 狀態 3830
                new PlannedStatus(141.37, 3, 0, 2609, 30.0f, 0, 33181), // H2 → MT 均衡預後
                new PlannedStatus(141.37, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(141.37, 3, 2, 2609, 30.0f, 0, 20984), // H2 → H1 均衡預後
                new PlannedStatus(141.37, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(141.37, 3, 4, 2609, 30.0f, 0, 21218), // H2 → D1 均衡預後
                new PlannedStatus(141.37, 3, 5, 2609, 30.0f, 0, 20458), // H2 → D2 均衡預後
                new PlannedStatus(141.37, 3, 6, 2609, 30.0f, 0, 20401), // H2 → D3 均衡預後
                new PlannedStatus(141.37, 3, 7, 2609, 30.0f, 0, 20736), // H2 → D4 均衡預後
                new PlannedStatus(142.44, 0, 1, 1178, 7.0f, 0), // MT → ST 至黑之夜
                new PlannedStatus(143.47, 0, 1, 2682, 10.0f, 0, 0, 16, -0.98), // MT → ST 獻奉
                new PlannedStatus(146.14, 1, 1, 2674, 8.0f, 0, 0, 17, -0.27), // ST → ST 聖盾陣
                new PlannedStatus(146.14, 1, 1, 2675, 4.0f, 0, 0, 17, -0.27), // ST → ST 騎士的堅守
                new PlannedStatus(147.08, 3, 0, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → MT 均衡預後
                new PlannedStatus(147.08, 3, 2, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → H1 均衡預後
                new PlannedStatus(147.08, 3, 3, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → H2 均衡預後
                new PlannedStatus(147.08, 3, 4, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → D1 均衡預後
                new PlannedStatus(147.08, 3, 5, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → D2 均衡預後
                new PlannedStatus(147.08, 3, 6, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → D3 均衡預後
                new PlannedStatus(147.08, 3, 7, 2609, 30.0f, 0, 0, 17, 0.67), // H2 → D4 均衡預後
                new PlannedStatus(150.24, 3, 3, 2618, 15.0f, 0, 0, 18, 1.02), // H2 → H2 堅角清汁
                new PlannedStatus(150.37, 3, 7, 2618, 15.0f, 0, 0, 18, 1.16), // H2 → D4 堅角清汁
                new PlannedStatus(150.51, 3, 5, 2618, 15.0f, 0, 0, 18, 1.29), // H2 → D2 堅角清汁
                new PlannedStatus(150.64, 3, 4, 2618, 15.0f, 0, 0, 18, 1.42), // H2 → D1 堅角清汁
                new PlannedStatus(150.77, 3, 0, 2618, 15.0f, 0, 0, 18, 1.56), // H2 → MT 堅角清汁
                new PlannedStatus(150.91, 3, 1, 2618, 10.1f, 0, 0, 18, 1.69), // H2 → ST 堅角清汁
                new PlannedStatus(151.04, 3, 2, 2618, 15.0f, 0, 0, 18, 1.83), // H2 → H1 堅角清汁
                new PlannedStatus(151.17, 3, 6, 2618, 15.0f, 0, 0, 18, 1.96), // H2 → D3 堅角清汁
                new PlannedStatus(151.98, 2, 2, 1219, 10.0f, 0, 0, 19, -1.47), // H1 → H1 全大赦（告解）
                new PlannedStatus(152.11, 2, 6, 1219, 10.0f, 0, 0, 19, -1.34), // H1 → D3 全大赦（告解）
                new PlannedStatus(152.24, 2, 3, 1219, 10.0f, 0, 0, 19, -1.20), // H1 → H2 全大赦（告解）
                new PlannedStatus(152.38, 2, 5, 1219, 10.0f, 0, 0, 19, -1.07), // H1 → D2 全大赦（告解）
                new PlannedStatus(152.51, 2, 1, 1219, 8.5f, 0, 0, 19, -0.94), // H1 → ST 全大赦（告解）
                new PlannedStatus(152.64, 2, 0, 1219, 10.0f, 0, 0, 19, -0.80), // H1 → MT 全大赦（告解）
                new PlannedStatus(152.78, 2, 4, 1219, 10.0f, 0, 0, 19, -0.67), // H1 → D1 全大赦（告解）
                new PlannedStatus(152.91, 2, 7, 1219, 10.0f, 0, 0, 19, -0.53), // H1 → D4 全大赦（告解）
                new PlannedStatus(152.91, 3, 0, 2609, 30.0f, 0, 33015, 19, -0.53), // H2 → MT 均衡預後
                new PlannedStatus(152.91, 3, 1, 2609, 30.0f, 0, 0, 19, -0.53), // H2 → ST 均衡預後
                new PlannedStatus(152.91, 3, 2, 2609, 30.0f, 0, 33292, 19, -0.53), // H2 → H1 均衡預後
                new PlannedStatus(152.91, 3, 3, 2609, 30.0f, 0, 20725, 19, -0.53), // H2 → H2 均衡預後
                new PlannedStatus(152.91, 3, 4, 2609, 30.0f, 0, 33411, 19, -0.53), // H2 → D1 均衡預後
                new PlannedStatus(152.91, 3, 5, 2609, 30.0f, 0, 20095, 19, -0.53), // H2 → D2 均衡預後
                new PlannedStatus(152.91, 3, 6, 2609, 30.0f, 0, 33508, 19, -0.53), // H2 → D3 均衡預後
                new PlannedStatus(152.91, 3, 7, 2609, 30.0f, 0, 20736, 19, -0.53), // H2 → D4 均衡預後
                new PlannedStatus(157.36, 4, -1, 1195, 15.0f, 0, 0, 20, -1.16), // D1 → 首領 牽制
                new PlannedStatus(157.95, 1, 0, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → MT 聖光幕簾
                new PlannedStatus(157.95, 1, 1, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → ST 聖光幕簾
                new PlannedStatus(157.95, 1, 2, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → H1 聖光幕簾
                new PlannedStatus(157.95, 1, 3, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → H2 聖光幕簾
                new PlannedStatus(157.95, 1, 4, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → D1 聖光幕簾
                new PlannedStatus(157.95, 1, 5, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → D2 聖光幕簾
                new PlannedStatus(157.95, 1, 6, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → D3 聖光幕簾
                new PlannedStatus(157.95, 1, 7, 1362, 30.0f, 0, 23315, 20, -0.58), // ST → D4 聖光幕簾
                new PlannedStatus(158.08, 3, 0, 2609, 30.0f, 0, 20872, 20, -0.45), // H2 → MT 均衡預後
                new PlannedStatus(158.08, 3, 1, 2609, 30.0f, 0, 20502, 20, -0.45), // H2 → ST 均衡預後
                new PlannedStatus(158.08, 3, 2, 2609, 30.0f, 0, 20192, 20, -0.45), // H2 → H1 均衡預後
                new PlannedStatus(158.08, 3, 3, 2609, 30.0f, 0, 20487, 20, -0.45), // H2 → H2 均衡預後
                new PlannedStatus(158.08, 3, 4, 2609, 30.0f, 0, 20872, 20, -0.45), // H2 → D1 均衡預後
                new PlannedStatus(158.08, 3, 5, 2609, 30.0f, 0, 20466, 20, -0.45), // H2 → D2 均衡預後
                new PlannedStatus(158.08, 3, 6, 2609, 30.0f, 0, 20635, 20, -0.45), // H2 → D3 均衡預後
                new PlannedStatus(158.08, 3, 7, 2609, 30.0f, 0, 19998, 20, -0.45), // H2 → D4 均衡預後
                new PlannedStatus(159.32, 1, -1, 1193, 15.0f, 0, 0, 20, 0.80), // ST → 首領 雪仇
                new PlannedStatus(161.64, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(165.57, 3, 0, 2609, 30.0f, 0, 32274), // H2 → MT 均衡預後
                new PlannedStatus(165.57, 3, 2, 2609, 30.0f, 0, 32295), // H2 → H1 均衡預後
                new PlannedStatus(165.57, 3, 3, 2609, 30.0f, 0, 33361), // H2 → H2 均衡預後
                new PlannedStatus(165.57, 3, 4, 2609, 30.0f, 0, 33015), // H2 → D1 均衡預後
                new PlannedStatus(165.57, 3, 5, 2609, 30.0f, 0, 21117), // H2 → D2 均衡預後
                new PlannedStatus(165.57, 3, 6, 2609, 30.0f, 0, 20527), // H2 → D3 均衡預後
                new PlannedStatus(165.57, 3, 7, 2609, 30.0f, 0, 20998), // H2 → D4 均衡預後
                new PlannedStatus(168.02, 0, 3, 1178, 7.0f, 0, 35920), // MT → H2 至黑之夜
                new PlannedStatus(170.69, 5, 5, 2597, 5.0f, 0, 16286, 21, -1.61), // D2 → D2 神秘紋
            },
            new PlannedCast[]
            {
                new PlannedCast(4.62, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(10.80, 2, 124, -1), // H1 技能 124
                new PlannedCast(19.43, 3, 24318, -1), // H2 魂靈風息
                new PlannedCast(19.56, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(20.01, 3, 27524, -1), // H2 魂靈風息
                new PlannedCast(20.50, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(21.97, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(22.28, 7, 7560, -1), // D4 昏亂
                new PlannedCast(22.50, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(22.63, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(24.42, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(25.00, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(25.13, 2, 3571, -1), // H1 法令
                new PlannedCast(26.47, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(27.49, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(28.52, 4, 7549, -1), // D1 牽制
                new PlannedCast(29.99, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(34.45, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(35.79, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(38.07, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(38.69, 4, 83, 4), // D1 龍劍
                new PlannedCast(45.03, 1, 7384, -1), // ST 聖靈
                new PlannedCast(45.61, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(46.73, 3, 24310, -1), // H2 整體論
                new PlannedCast(47.71, 2, 16536, 2), // H1 節制
                new PlannedCast(50.57, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(50.93, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(53.24, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(53.69, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(56.10, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(62.55, 1, 7384, -1), // ST 聖靈
                new PlannedCast(66.07, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(67.32, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(67.59, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(68.03, 2, 3571, -1), // H1 法令
                new PlannedCast(71.24, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(72.44, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(72.57, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(73.28, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(78.35, 5, 7549, -1), // D2 牽制
                new PlannedCast(78.40, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(79.33, 6, 16889, -1), // D3 策動
                new PlannedCast(79.86, 1, 7535, -1), // ST 雪仇
                new PlannedCast(81.56, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(84.58, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(85.96, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(86.36, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(86.72, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(87.12, 1, 7384, -1), // ST 聖靈
                new PlannedCast(88.63, 4, 83, 4), // D1 龍劍
                new PlannedCast(89.70, 0, 36927, 0), // MT 暗影衛
                new PlannedCast(91.84, 2, 25861, 0), // H1 水流幕
                new PlannedCast(92.10, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(94.56, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(94.60, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(94.87, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(95.67, 1, 7382, 0), // ST 干預
                new PlannedCast(96.07, 4, 83, 4), // D1 龍劍
                new PlannedCast(97.10, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(104.87, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(105.94, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(108.30, 2, 3571, -1), // H1 法令
                new PlannedCast(114.63, 1, 7384, -1), // ST 聖靈
                new PlannedCast(115.97, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(119.13, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(119.22, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(119.84, 0, 7535, -1), // MT 雪仇
                new PlannedCast(120.95, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(123.44, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(125.63, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(126.65, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(132.18, 1, 7384, -1), // ST 聖靈
                new PlannedCast(133.48, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(135.35, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(137.89, 1, 36920, 1), // ST 極致防禦
                new PlannedCast(140.66, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(141.01, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(141.37, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(142.08, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(142.66, 0, 25754, 1), // MT 獻奉
                new PlannedCast(144.63, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(144.72, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(145.61, 4, 83, 4), // D1 龍劍
                new PlannedCast(146.14, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(147.08, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(147.22, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(149.44, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(149.70, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(152.20, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(152.91, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(154.60, 2, 3571, -1), // H1 法令
                new PlannedCast(155.54, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(156.83, 4, 7549, -1), // D1 牽制
                new PlannedCast(157.95, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(157.99, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(158.08, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(158.66, 1, 7535, -1), // ST 雪仇
                new PlannedCast(158.75, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(161.02, 7, 7560, -1), // D4 昏亂
                new PlannedCast(161.95, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(165.57, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(166.24, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(174.89, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(177.11, 3, 24286, -1), // H2 技能 24286
                new PlannedCast(177.38, 2, 124, -1), // H1 技能 124
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.22, 3, 1, 5604, true, 1002938),
                new PlannedHeal(0.22, 3, 6, 5718, true, 1002938),
                new PlannedHeal(0.27, 3, 5, 9360, true, 1002938),
                new PlannedHeal(0.31, 3, 3, 6003, true, 1002938),
                new PlannedHeal(0.36, 3, 2, 9118, true, 1002938),
                new PlannedHeal(0.67, 3, 4, 8004, true, 1002938),
                new PlannedHeal(0.67, 5, 4, 3065, true, 1002598),
                new PlannedHeal(0.71, 3, 0, 5694, true, 1002938),
                new PlannedHeal(0.71, 5, 0, 2181, true, 1002598),
                new PlannedHeal(0.76, 3, 7, 5787, true, 1002938),
                new PlannedHeal(0.76, 5, 7, 2217, true, 1002598),
                new PlannedHeal(1.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(1.51, 2, 2, 1451, true, 1302),
                new PlannedHeal(2.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(2.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(2.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(3.20, 1, 1, 2331, true, 1302),
                new PlannedHeal(3.20, 3, 1, 5539, true, 1002938),
                new PlannedHeal(3.20, 3, 6, 5828, true, 1002938),
                new PlannedHeal(3.20, 5, 1, 2122, true, 1002598),
                new PlannedHeal(3.20, 5, 6, 2232, true, 1002598),
                new PlannedHeal(3.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(3.29, 3, 5, 7920, true, 1002938),
                new PlannedHeal(3.29, 5, 5, 3033, true, 1002598),
                new PlannedHeal(3.33, 3, 3, 7917, true, 1002938),
                new PlannedHeal(3.33, 5, 3, 3033, true, 1002598),
                new PlannedHeal(3.38, 3, 2, 5539, true, 1002938),
                new PlannedHeal(3.38, 5, 2, 2122, true, 1002598),
                new PlannedHeal(3.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(3.69, 3, 4, 5811, true, 1002938),
                new PlannedHeal(3.69, 5, 4, 2226, true, 1002598),
                new PlannedHeal(3.73, 3, 0, 5779, true, 1002938),
                new PlannedHeal(3.73, 5, 0, 2213, true, 1002598),
                new PlannedHeal(3.78, 3, 7, 5891, true, 1002938),
                new PlannedHeal(3.78, 5, 7, 2256, true, 1002598),
                new PlannedHeal(4.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(4.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(5.15, 3, 3, 1436, true, 1302),
                new PlannedHeal(5.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(5.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(5.46, 2, 2, 14615, false, 37010),
                new PlannedHeal(5.59, 2, 0, 13998, false, 37010),
                new PlannedHeal(5.73, 2, 5, 14520, false, 37010),
                new PlannedHeal(5.86, 2, 6, 14794, false, 37010),
                new PlannedHeal(5.99, 2, 3, 14261, false, 37010),
                new PlannedHeal(6.13, 2, 4, 22700, false, 37010),
                new PlannedHeal(6.22, 1, 1, 2331, true, 1302),
                new PlannedHeal(6.22, 2, 6, 10225, true, 1003880),
                new PlannedHeal(6.22, 5, 1, 2125, true, 1002598),
                new PlannedHeal(6.22, 5, 6, 2195, true, 1002598),
                new PlannedHeal(6.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(6.26, 2, 5, 10476, true, 1003880),
                new PlannedHeal(6.26, 2, 7, 23002, false, 37010),
                new PlannedHeal(6.26, 5, 5, 2249, true, 1002598),
                new PlannedHeal(6.31, 2, 3, 9665, true, 1003880),
                new PlannedHeal(6.31, 5, 3, 2075, true, 1002598),
                new PlannedHeal(6.35, 2, 2, 9655, true, 1003880),
                new PlannedHeal(6.35, 5, 2, 2072, true, 1002598),
                new PlannedHeal(6.39, 2, 1, 14331, false, 37010),
                new PlannedHeal(6.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(6.66, 2, 4, 9958, true, 1003880),
                new PlannedHeal(6.66, 5, 4, 2138, true, 1002598),
                new PlannedHeal(6.71, 2, 0, 9981, true, 1003880),
                new PlannedHeal(6.71, 5, 0, 2143, true, 1002598),
                new PlannedHeal(6.75, 2, 7, 15296, true, 1003880),
                new PlannedHeal(6.75, 5, 7, 3283, true, 1002598),
                new PlannedHeal(7.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(7.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(8.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(8.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(8.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(9.20, 1, 1, 2331, true, 1302),
                new PlannedHeal(9.24, 2, 1, 10285, true, 1003880),
                new PlannedHeal(9.24, 2, 6, 9716, true, 1003880),
                new PlannedHeal(9.24, 5, 1, 2207, true, 1002598),
                new PlannedHeal(9.24, 5, 6, 2086, true, 1002598),
                new PlannedHeal(9.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(9.29, 2, 5, 9979, true, 1003880),
                new PlannedHeal(9.29, 5, 5, 2142, true, 1002598),
                new PlannedHeal(9.33, 2, 3, 9783, true, 1003880),
                new PlannedHeal(9.33, 5, 3, 2100, true, 1002598),
                new PlannedHeal(9.38, 2, 2, 9949, true, 1003880),
                new PlannedHeal(9.38, 5, 2, 2136, true, 1002598),
                new PlannedHeal(9.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(9.69, 2, 4, 10162, true, 1003880),
                new PlannedHeal(9.69, 5, 4, 2181, true, 1002598),
                new PlannedHeal(9.73, 2, 0, 9871, true, 1003880),
                new PlannedHeal(9.73, 5, 0, 2119, true, 1002598),
                new PlannedHeal(9.77, 2, 7, 9997, true, 1003880),
                new PlannedHeal(9.77, 5, 7, 2146, true, 1002598),
                new PlannedHeal(10.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(10.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(11.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(11.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(11.82, 2, 2, 22987, false, 124),
                new PlannedHeal(11.96, 2, 7, 22739, false, 124),
                new PlannedHeal(12.22, 2, 1, 10307, true, 1003880),
                new PlannedHeal(12.22, 2, 5, 23256, false, 124),
                new PlannedHeal(12.22, 2, 6, 9930, true, 1003880),
                new PlannedHeal(12.22, 5, 1, 2212, true, 1002598),
                new PlannedHeal(12.22, 5, 6, 2132, true, 1002598),
                new PlannedHeal(12.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(12.27, 2, 5, 15422, true, 1003880),
                new PlannedHeal(12.27, 5, 5, 3311, true, 1002598),
                new PlannedHeal(12.31, 2, 3, 10045, true, 1003880),
                new PlannedHeal(12.31, 5, 3, 2156, true, 1002598),
                new PlannedHeal(12.36, 2, 2, 14389, true, 1003880),
                new PlannedHeal(12.36, 2, 6, 22704, false, 124),
                new PlannedHeal(12.36, 5, 2, 3089, true, 1002598),
                new PlannedHeal(12.49, 2, 3, 23415, false, 124),
                new PlannedHeal(12.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(12.62, 2, 4, 22601, false, 124),
                new PlannedHeal(12.67, 2, 4, 9981, true, 1003880),
                new PlannedHeal(12.67, 5, 4, 2142, true, 1002598),
                new PlannedHeal(12.71, 2, 0, 10352, true, 1003880),
                new PlannedHeal(12.71, 5, 0, 2222, true, 1002598),
                new PlannedHeal(12.76, 2, 7, 15354, true, 1003880),
                new PlannedHeal(12.76, 5, 7, 3295, true, 1002598),
                new PlannedHeal(14.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(14.40, 5, 5, 937, true, 1302),
                new PlannedHeal(15.20, 2, 1, 10430, true, 1003880),
                new PlannedHeal(15.20, 2, 6, 10570, true, 1003880),
                new PlannedHeal(15.20, 5, 1, 2239, true, 1002598),
                new PlannedHeal(15.20, 5, 6, 2269, true, 1002598),
                new PlannedHeal(15.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(15.25, 3, 0, 15242, true, 1002604),
                new PlannedHeal(15.29, 2, 5, 9933, true, 1003880),
                new PlannedHeal(15.29, 5, 5, 2132, true, 1002598),
                new PlannedHeal(15.33, 2, 3, 9734, true, 1003880),
                new PlannedHeal(15.33, 5, 3, 2090, true, 1002598),
                new PlannedHeal(15.38, 2, 2, 10407, true, 1003880),
                new PlannedHeal(15.38, 5, 2, 2234, true, 1002598),
                new PlannedHeal(15.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(15.64, 2, 4, 16206, true, 1003880),
                new PlannedHeal(15.73, 2, 0, 9955, true, 1003880),
                new PlannedHeal(15.78, 2, 7, 10540, true, 1003880),
                new PlannedHeal(17.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(17.60, 3, 0, 9513, true, 1002604),
                new PlannedHeal(18.23, 2, 1, 10277, true, 1003880),
                new PlannedHeal(18.23, 2, 6, 9728, true, 1003880),
                new PlannedHeal(18.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(18.27, 2, 5, 9641, true, 1003880),
                new PlannedHeal(18.32, 2, 3, 16035, true, 1003880),
                new PlannedHeal(18.36, 2, 2, 10463, true, 1003880),
                new PlannedHeal(18.67, 2, 4, 9888, true, 1003880),
                new PlannedHeal(18.67, 3, 4, 7366, true, 1002620),
                new PlannedHeal(18.72, 2, 0, 15626, true, 1003880),
                new PlannedHeal(18.76, 2, 7, 9907, true, 1003880),
                new PlannedHeal(19.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(20.01, 3, 0, 10607, true, 1002604),
                new PlannedHeal(20.10, 3, 3, 60672, false, 27524),
                new PlannedHeal(20.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(20.23, 3, 4, 36788, false, 27524),
                new PlannedHeal(20.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(20.36, 3, 1, 36809, false, 27524),
                new PlannedHeal(20.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(20.50, 3, 0, 37511, false, 27524),
                new PlannedHeal(20.63, 3, 5, 61141, false, 27524),
                new PlannedHeal(20.76, 3, 6, 37420, false, 27524),
                new PlannedHeal(20.90, 3, 7, 37156, false, 27524),
                new PlannedHeal(21.03, 0, 0, 23839, false, 3643),
                new PlannedHeal(21.03, 3, 2, 37578, false, 27524),
                new PlannedHeal(21.12, 0, 0, 15012, false, 3632),
                new PlannedHeal(21.21, 1, 1, 2331, true, 1302),
                new PlannedHeal(21.21, 2, 1, 10373, true, 1003880),
                new PlannedHeal(21.21, 3, 1, 7727, true, 1002620),
                new PlannedHeal(21.21, 3, 6, 7453, true, 1002620),
                new PlannedHeal(21.21, 6, 6, 1617, true, 1302),
                new PlannedHeal(21.25, 3, 5, 7650, true, 1002620),
                new PlannedHeal(21.30, 3, 3, 7088, true, 1002620),
                new PlannedHeal(21.34, 3, 2, 7230, true, 1002620),
                new PlannedHeal(21.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(21.65, 3, 4, 11996, true, 1002620),
                new PlannedHeal(21.70, 3, 0, 12071, true, 1002620),
                new PlannedHeal(21.75, 3, 7, 7447, true, 1002620),
                new PlannedHeal(22.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(22.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(22.90, 3, 3, 6196, false, 37034),
                new PlannedHeal(23.03, 3, 4, 6125, false, 37034),
                new PlannedHeal(23.12, 1, 1, 19255, false, 16459),
                new PlannedHeal(23.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(23.17, 3, 1, 6267, false, 37034),
                new PlannedHeal(23.30, 3, 0, 6289, false, 37034),
                new PlannedHeal(23.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(23.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(23.44, 3, 5, 9769, false, 37034),
                new PlannedHeal(23.57, 2, 0, 7008, true, 1001911),
                new PlannedHeal(23.57, 2, 1, 6926, true, 1001911),
                new PlannedHeal(23.57, 2, 2, 6809, true, 1001911),
                new PlannedHeal(23.57, 2, 3, 6806, true, 1001911),
                new PlannedHeal(23.57, 2, 4, 6881, true, 1001911),
                new PlannedHeal(23.57, 2, 5, 11362, true, 1001911),
                new PlannedHeal(23.57, 2, 6, 7057, true, 1001911),
                new PlannedHeal(23.57, 2, 7, 7085, true, 1001911),
                new PlannedHeal(23.57, 3, 6, 6411, false, 37034),
                new PlannedHeal(23.70, 3, 7, 6345, false, 37034),
                new PlannedHeal(23.84, 3, 2, 6411, false, 37034),
                new PlannedHeal(24.15, 3, 0, 11425, true, 1002604),
                new PlannedHeal(24.19, 1, 1, 2331, true, 1302),
                new PlannedHeal(24.24, 3, 1, 7510, true, 1002620),
                new PlannedHeal(24.24, 3, 1, 6191, true, 1002938),
                new PlannedHeal(24.24, 3, 6, 7581, true, 1002620),
                new PlannedHeal(24.24, 3, 6, 6248, true, 1002938),
                new PlannedHeal(24.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(24.28, 3, 5, 12294, true, 1002620),
                new PlannedHeal(24.28, 3, 5, 10134, true, 1002938),
                new PlannedHeal(24.33, 3, 3, 7665, true, 1002620),
                new PlannedHeal(24.33, 3, 3, 6318, true, 1002938),
                new PlannedHeal(24.37, 2, 0, 6815, true, 1001911),
                new PlannedHeal(24.37, 2, 1, 6957, true, 1001911),
                new PlannedHeal(24.37, 2, 2, 11073, true, 1001911),
                new PlannedHeal(24.37, 2, 3, 7132, true, 1001911),
                new PlannedHeal(24.37, 2, 4, 11273, true, 1001911),
                new PlannedHeal(24.37, 2, 5, 7129, true, 1001911),
                new PlannedHeal(24.37, 2, 6, 7055, true, 1001911),
                new PlannedHeal(24.37, 2, 7, 6853, true, 1001911),
                new PlannedHeal(24.37, 3, 2, 7833, true, 1002620),
                new PlannedHeal(24.37, 3, 2, 6456, true, 1002938),
                new PlannedHeal(24.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(24.68, 3, 4, 9467, true, 1002620),
                new PlannedHeal(24.68, 3, 4, 7803, true, 1002938),
                new PlannedHeal(24.73, 3, 0, 10079, true, 1002620),
                new PlannedHeal(24.73, 3, 0, 8307, true, 1002938),
                new PlannedHeal(24.77, 3, 7, 7497, true, 1002620),
                new PlannedHeal(24.77, 3, 7, 6179, true, 1002938),
                new PlannedHeal(25.00, 2, 2, 27178, false, 16534),
                new PlannedHeal(25.13, 2, 0, 45443, false, 16534),
                new PlannedHeal(25.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(25.26, 2, 5, 27469, false, 16534),
                new PlannedHeal(25.40, 2, 1, 28702, false, 16534),
                new PlannedHeal(25.53, 2, 7, 45694, false, 16534),
                new PlannedHeal(25.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(25.62, 1, 1, 20469, false, 25748),
                new PlannedHeal(25.67, 2, 3, 27129, false, 16534),
                new PlannedHeal(25.80, 2, 4, 28741, false, 16534),
                new PlannedHeal(25.93, 2, 2, 27627, false, 3571),
                new PlannedHeal(25.93, 2, 6, 27878, false, 16534),
                new PlannedHeal(26.07, 2, 0, 27440, false, 3571),
                new PlannedHeal(26.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(26.20, 2, 1, 44734, false, 3571),
                new PlannedHeal(26.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(26.33, 2, 7, 45919, false, 3571),
                new PlannedHeal(26.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(26.47, 2, 5, 28130, false, 3571),
                new PlannedHeal(26.60, 2, 4, 27691, false, 3571),
                new PlannedHeal(26.73, 2, 6, 45452, false, 3571),
                new PlannedHeal(26.87, 2, 3, 28200, false, 3571),
                new PlannedHeal(27.18, 1, 1, 2331, true, 1302),
                new PlannedHeal(27.22, 3, 1, 7522, true, 1002620),
                new PlannedHeal(27.22, 3, 1, 6200, true, 1002938),
                new PlannedHeal(27.22, 3, 6, 9558, true, 1002620),
                new PlannedHeal(27.22, 3, 6, 7878, true, 1002938),
                new PlannedHeal(27.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(27.27, 3, 5, 9671, true, 1002620),
                new PlannedHeal(27.27, 3, 5, 7972, true, 1002938),
                new PlannedHeal(27.31, 3, 3, 7386, true, 1002620),
                new PlannedHeal(27.31, 3, 3, 6088, true, 1002938),
                new PlannedHeal(27.36, 2, 0, 11242, true, 1001911),
                new PlannedHeal(27.36, 2, 1, 6861, true, 1001911),
                new PlannedHeal(27.36, 2, 2, 11493, true, 1001911),
                new PlannedHeal(27.36, 2, 3, 7203, true, 1001911),
                new PlannedHeal(27.36, 2, 4, 11255, true, 1001911),
                new PlannedHeal(27.36, 2, 5, 11121, true, 1001911),
                new PlannedHeal(27.36, 2, 6, 7112, true, 1001911),
                new PlannedHeal(27.36, 2, 7, 6994, true, 1001911),
                new PlannedHeal(27.36, 3, 2, 10027, true, 1002620),
                new PlannedHeal(27.36, 3, 2, 8265, true, 1002938),
                new PlannedHeal(27.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(27.63, 3, 0, 11837, true, 1002604),
                new PlannedHeal(27.67, 3, 4, 7512, true, 1002620),
                new PlannedHeal(27.67, 3, 4, 6192, true, 1002938),
                new PlannedHeal(27.71, 3, 0, 7296, true, 1002620),
                new PlannedHeal(27.71, 3, 0, 6013, true, 1002938),
                new PlannedHeal(27.76, 3, 7, 10252, true, 1002620),
                new PlannedHeal(27.76, 3, 7, 8451, true, 1002938),
                new PlannedHeal(28.38, 1, 1, 33935, false, 25749),
                new PlannedHeal(30.12, 3, 0, 11563, true, 1002604),
                new PlannedHeal(30.21, 3, 1, 7616, true, 1002620),
                new PlannedHeal(30.21, 3, 1, 6278, true, 1002938),
                new PlannedHeal(30.21, 3, 6, 9719, true, 1002620),
                new PlannedHeal(30.21, 3, 6, 8011, true, 1002938),
                new PlannedHeal(30.26, 3, 5, 7731, true, 1002620),
                new PlannedHeal(30.26, 3, 5, 6373, true, 1002938),
                new PlannedHeal(30.30, 3, 3, 9737, true, 1002620),
                new PlannedHeal(30.30, 3, 3, 8026, true, 1002938),
                new PlannedHeal(30.35, 2, 0, 6905, true, 1001911),
                new PlannedHeal(30.35, 2, 1, 6807, true, 1001911),
                new PlannedHeal(30.35, 2, 2, 6965, true, 1001911),
                new PlannedHeal(30.35, 2, 3, 6890, true, 1001911),
                new PlannedHeal(30.35, 2, 4, 6882, true, 1001911),
                new PlannedHeal(30.35, 2, 5, 7175, true, 1001911),
                new PlannedHeal(30.35, 2, 6, 7133, true, 1001911),
                new PlannedHeal(30.35, 2, 7, 7118, true, 1001911),
                new PlannedHeal(30.35, 3, 2, 7713, true, 1002620),
                new PlannedHeal(30.35, 3, 2, 6357, true, 1002938),
                new PlannedHeal(30.66, 3, 4, 9864, true, 1002620),
                new PlannedHeal(30.66, 3, 4, 8130, true, 1002938),
                new PlannedHeal(30.70, 3, 0, 7498, true, 1002620),
                new PlannedHeal(30.70, 3, 0, 6181, true, 1002938),
                new PlannedHeal(30.75, 3, 7, 9529, true, 1002620),
                new PlannedHeal(30.75, 3, 7, 7854, true, 1002938),
                new PlannedHeal(32.58, 3, 0, 19252, true, 1002604),
                new PlannedHeal(33.20, 3, 1, 9280, true, 1002620),
                new PlannedHeal(33.20, 3, 1, 7649, true, 1002938),
                new PlannedHeal(33.20, 3, 6, 7306, true, 1002620),
                new PlannedHeal(33.20, 3, 6, 6023, true, 1002938),
                new PlannedHeal(33.29, 3, 5, 9792, true, 1002620),
                new PlannedHeal(33.29, 3, 5, 8072, true, 1002938),
                new PlannedHeal(33.34, 3, 3, 9347, true, 1002620),
                new PlannedHeal(33.34, 3, 3, 7705, true, 1002938),
                new PlannedHeal(33.38, 2, 0, 7132, true, 1001911),
                new PlannedHeal(33.38, 2, 1, 6853, true, 1001911),
                new PlannedHeal(33.38, 2, 2, 7119, true, 1001911),
                new PlannedHeal(33.38, 2, 3, 6437, true, 1001911),
                new PlannedHeal(33.38, 2, 4, 7038, true, 1001911),
                new PlannedHeal(33.38, 2, 5, 7030, true, 1001911),
                new PlannedHeal(33.38, 2, 6, 7005, true, 1001911),
                new PlannedHeal(33.38, 2, 7, 7209, true, 1001911),
                new PlannedHeal(33.38, 3, 2, 7672, true, 1002620),
                new PlannedHeal(33.38, 3, 2, 6324, true, 1002938),
                new PlannedHeal(33.65, 3, 4, 8542, true, 1002938),
                new PlannedHeal(33.69, 3, 0, 9244, true, 1002620),
                new PlannedHeal(33.69, 3, 0, 7620, true, 1002938),
                new PlannedHeal(33.69, 5, 0, 3255, true, 1002598),
                new PlannedHeal(33.78, 3, 7, 9057, true, 1002620),
                new PlannedHeal(33.78, 3, 7, 7465, true, 1002938),
                new PlannedHeal(33.78, 5, 7, 3189, true, 1002598),
                new PlannedHeal(34.09, 7, 7, 1466, true, 1302),
                new PlannedHeal(34.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(35.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(35.34, 0, 0, 2362, true, 1302),
                new PlannedHeal(35.39, 3, 3, 9566, false, 37034, 2, 1.92),
                new PlannedHeal(35.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(35.52, 3, 7, 9541, false, 37034, 2, 2.05),
                new PlannedHeal(35.66, 3, 0, 9277, false, 37034, 2, 2.19),
                new PlannedHeal(35.79, 3, 1, 9573, false, 37034),
                new PlannedHeal(35.93, 3, 5, 9511, false, 37034),
                new PlannedHeal(36.06, 3, 6, 14705, false, 37034),
                new PlannedHeal(36.19, 1, 1, 2331, true, 1302),
                new PlannedHeal(36.19, 3, 2, 9484, false, 37034),
                new PlannedHeal(36.24, 3, 1, 6414, true, 1002938),
                new PlannedHeal(36.24, 3, 6, 6190, true, 1002938),
                new PlannedHeal(36.24, 5, 1, 2491, true, 1002598),
                new PlannedHeal(36.24, 5, 6, 2644, true, 1002598),
                new PlannedHeal(36.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(36.28, 3, 5, 6401, true, 1002938),
                new PlannedHeal(36.28, 5, 5, 2734, true, 1002598),
                new PlannedHeal(36.33, 3, 3, 6081, true, 1002938),
                new PlannedHeal(36.33, 3, 4, 9287, false, 37034),
                new PlannedHeal(36.33, 5, 3, 2362, true, 1002598),
                new PlannedHeal(36.37, 2, 0, 10080, true, 1001911),
                new PlannedHeal(36.37, 2, 1, 6327, true, 1001911),
                new PlannedHeal(36.37, 2, 2, 6251, true, 1001911),
                new PlannedHeal(36.37, 2, 3, 6361, true, 1001911),
                new PlannedHeal(36.37, 2, 4, 6367, true, 1001911),
                new PlannedHeal(36.37, 2, 5, 6419, true, 1001911),
                new PlannedHeal(36.37, 2, 6, 6210, true, 1001911),
                new PlannedHeal(36.37, 2, 7, 6458, true, 1001911),
                new PlannedHeal(36.37, 3, 2, 6118, true, 1002938),
                new PlannedHeal(36.37, 5, 2, 2614, true, 1002598),
                new PlannedHeal(36.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(36.64, 2, 2, 15907, false, 37010),
                new PlannedHeal(36.68, 3, 4, 6157, true, 1002938),
                new PlannedHeal(36.68, 5, 4, 2391, true, 1002598),
                new PlannedHeal(36.73, 3, 0, 8970, true, 1002938),
                new PlannedHeal(36.73, 5, 0, 3832, true, 1002598),
                new PlannedHeal(36.77, 2, 0, 16096, false, 37010),
                new PlannedHeal(36.77, 3, 7, 6474, true, 1002938),
                new PlannedHeal(36.77, 5, 7, 2766, true, 1002598),
                new PlannedHeal(36.91, 2, 7, 16228, false, 37010),
                new PlannedHeal(37.04, 2, 1, 15570, false, 37010),
                new PlannedHeal(37.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(37.18, 2, 5, 16100, false, 37010),
                new PlannedHeal(37.31, 2, 3, 16258, false, 37010),
                new PlannedHeal(37.44, 2, 6, 15745, false, 37010),
                new PlannedHeal(37.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(37.58, 2, 4, 25545, false, 37010),
                new PlannedHeal(37.62, 3, 0, 10830, true, 1002604),
                new PlannedHeal(38.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(38.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(39.18, 1, 1, 2331, true, 1302),
                new PlannedHeal(39.23, 2, 1, 11166, true, 1003880),
                new PlannedHeal(39.23, 2, 6, 16060, true, 1003880),
                new PlannedHeal(39.23, 5, 1, 2379, true, 1002598),
                new PlannedHeal(39.23, 5, 6, 3765, true, 1002598),
                new PlannedHeal(39.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(39.27, 2, 5, 11679, true, 1003880),
                new PlannedHeal(39.27, 5, 5, 2737, true, 1002598),
                new PlannedHeal(39.32, 2, 3, 15899, true, 1003880),
                new PlannedHeal(39.32, 5, 3, 3388, true, 1002598),
                new PlannedHeal(39.36, 2, 0, 6515, true, 1001911),
                new PlannedHeal(39.36, 2, 1, 6343, true, 1001911),
                new PlannedHeal(39.36, 2, 2, 11691, true, 1003880),
                new PlannedHeal(39.36, 2, 2, 10206, true, 1001911),
                new PlannedHeal(39.36, 2, 3, 10297, true, 1001911),
                new PlannedHeal(39.36, 2, 4, 6318, true, 1001911),
                new PlannedHeal(39.36, 2, 5, 6237, true, 1001911),
                new PlannedHeal(39.36, 2, 6, 10144, true, 1001911),
                new PlannedHeal(39.36, 2, 7, 6189, true, 1001911),
                new PlannedHeal(39.36, 3, 2, 6414, true, 1002938),
                new PlannedHeal(39.36, 5, 2, 2740, true, 1002598),
                new PlannedHeal(39.50, 4, 4, 1634, true, 1302),
                new PlannedHeal(39.67, 2, 4, 16298, true, 1003880),
                new PlannedHeal(39.67, 5, 4, 3473, true, 1002598),
                new PlannedHeal(39.72, 2, 0, 10676, true, 1003880),
                new PlannedHeal(39.72, 5, 0, 2503, true, 1002598),
                new PlannedHeal(39.76, 2, 7, 11098, true, 1003880),
                new PlannedHeal(39.76, 5, 7, 2601, true, 1002598),
                new PlannedHeal(40.12, 3, 0, 10723, true, 1002604),
                new PlannedHeal(40.12, 7, 7, 1024, true, 1302),
                new PlannedHeal(40.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(41.01, 4, 4, 10581, false, 1000116),
                new PlannedHeal(41.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(41.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(42.22, 2, 1, 11287, true, 1003880),
                new PlannedHeal(42.22, 2, 6, 15876, true, 1003880),
                new PlannedHeal(42.22, 5, 1, 2405, true, 1002598),
                new PlannedHeal(42.22, 5, 6, 3722, true, 1002598),
                new PlannedHeal(42.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(42.26, 2, 5, 10787, true, 1003880),
                new PlannedHeal(42.26, 5, 5, 2529, true, 1002598),
                new PlannedHeal(42.31, 2, 3, 16102, true, 1003880),
                new PlannedHeal(42.31, 5, 3, 3431, true, 1002598),
                new PlannedHeal(42.35, 2, 0, 10263, true, 1001911),
                new PlannedHeal(42.35, 2, 1, 6282, true, 1001911),
                new PlannedHeal(42.35, 2, 2, 10675, true, 1003880),
                new PlannedHeal(42.35, 2, 2, 6560, true, 1001911),
                new PlannedHeal(42.35, 2, 3, 6399, true, 1001911),
                new PlannedHeal(42.35, 2, 4, 9933, true, 1001911),
                new PlannedHeal(42.35, 2, 5, 6354, true, 1001911),
                new PlannedHeal(42.35, 2, 6, 6535, true, 1001911),
                new PlannedHeal(42.35, 5, 2, 2502, true, 1002598),
                new PlannedHeal(42.62, 3, 0, 10488, true, 1002604),
                new PlannedHeal(42.66, 2, 4, 16915, true, 1003880),
                new PlannedHeal(42.66, 5, 4, 3604, true, 1002598),
                new PlannedHeal(42.71, 2, 0, 10956, true, 1003880),
                new PlannedHeal(42.71, 5, 0, 2568, true, 1002598),
                new PlannedHeal(42.75, 2, 7, 11434, true, 1003880),
                new PlannedHeal(42.75, 5, 7, 2680, true, 1002598),
                new PlannedHeal(45.21, 1, 1, 2331, true, 1302),
                new PlannedHeal(45.21, 2, 1, 11313, true, 1003880),
                new PlannedHeal(45.21, 2, 6, 16533, true, 1003880),
                new PlannedHeal(45.21, 3, 0, 10494, true, 1002604),
                new PlannedHeal(45.21, 5, 1, 2411, true, 1002598),
                new PlannedHeal(45.21, 5, 6, 3875, true, 1002598),
                new PlannedHeal(45.30, 2, 3, 11064, true, 1003880),
                new PlannedHeal(45.30, 2, 5, 16640, true, 1003880),
                new PlannedHeal(45.30, 5, 3, 2358, true, 1002598),
                new PlannedHeal(45.30, 5, 5, 3900, true, 1002598),
                new PlannedHeal(45.34, 2, 0, 10014, true, 1001911),
                new PlannedHeal(45.34, 2, 2, 11416, true, 1003880),
                new PlannedHeal(45.34, 2, 2, 6449, true, 1001911),
                new PlannedHeal(45.34, 2, 3, 6292, true, 1001911),
                new PlannedHeal(45.34, 2, 4, 6394, true, 1001911),
                new PlannedHeal(45.34, 2, 5, 6441, true, 1001911),
                new PlannedHeal(45.34, 2, 6, 6471, true, 1001911),
                new PlannedHeal(45.34, 5, 2, 2676, true, 1002598),
                new PlannedHeal(45.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(45.65, 2, 4, 11213, true, 1003880),
                new PlannedHeal(45.65, 5, 4, 2390, true, 1002598),
                new PlannedHeal(45.70, 2, 0, 16326, true, 1003880),
                new PlannedHeal(45.70, 5, 0, 3827, true, 1002598),
                new PlannedHeal(45.74, 2, 7, 11114, true, 1003880),
                new PlannedHeal(45.74, 5, 7, 2605, true, 1002598),
                new PlannedHeal(45.79, 1, 1, 18563, false, 7384, 3, 0.67),
                new PlannedHeal(46.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(46.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(47.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(47.17, 3, 0, 10901, true, 1002604),
                new PlannedHeal(47.40, 3, 3, 29723, false, 24310, 3, 2.28),
                new PlannedHeal(47.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(47.53, 3, 5, 18345, false, 24310),
                new PlannedHeal(47.67, 3, 6, 30816, false, 24310),
                new PlannedHeal(47.80, 3, 0, 18363, false, 24310),
                new PlannedHeal(47.93, 3, 1, 29348, false, 24310),
                new PlannedHeal(48.07, 3, 2, 19153, false, 24310),
                new PlannedHeal(48.20, 3, 7, 27220, false, 24310),
                new PlannedHeal(48.20, 2, 1, 11509, true, 1003880),
                new PlannedHeal(48.20, 2, 6, 17084, true, 1003880),
                new PlannedHeal(48.20, 5, 1, 2452, true, 1002598),
                new PlannedHeal(48.20, 5, 6, 4004, true, 1002598),
                new PlannedHeal(48.20, 6, 6, 1617, true, 1302),
                new PlannedHeal(48.29, 2, 5, 10881, true, 1003880),
                new PlannedHeal(48.29, 5, 5, 2551, true, 1002598),
                new PlannedHeal(48.34, 2, 3, 17040, true, 1003880),
                new PlannedHeal(48.34, 3, 4, 19168, false, 24310, 4, -1.92),
                new PlannedHeal(48.34, 5, 3, 3631, true, 1002598),
                new PlannedHeal(48.38, 2, 2, 16209, true, 1003880),
                new PlannedHeal(48.38, 5, 2, 3799, true, 1002598),
                new PlannedHeal(48.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(48.65, 2, 4, 10794, true, 1003880),
                new PlannedHeal(48.74, 2, 0, 17798, true, 1003880),
                new PlannedHeal(48.78, 2, 7, 11244, true, 1003880),
                new PlannedHeal(49.14, 7, 7, 1466, true, 1302),
                new PlannedHeal(49.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(50.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(50.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(51.24, 2, 1, 11074, true, 1003880),
                new PlannedHeal(51.24, 2, 6, 11000, true, 1003880),
                new PlannedHeal(51.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(51.28, 2, 5, 11593, true, 1003880),
                new PlannedHeal(51.33, 2, 3, 11221, true, 1003880),
                new PlannedHeal(51.37, 2, 2, 11501, true, 1003880),
                new PlannedHeal(51.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(51.50, 3, 3, 5894, false, 37034, 4, 1.25),
                new PlannedHeal(51.64, 3, 5, 8890, false, 37034, 4, 1.38),
                new PlannedHeal(51.68, 2, 4, 10868, true, 1003880),
                new PlannedHeal(51.73, 2, 0, 11353, true, 1003880),
                new PlannedHeal(51.77, 2, 7, 11416, true, 1003880),
                new PlannedHeal(51.77, 3, 1, 5636, false, 37034, 4, 1.52),
                new PlannedHeal(51.90, 3, 7, 9086, false, 37034, 4, 1.65),
                new PlannedHeal(52.04, 3, 2, 9055, false, 37034, 4, 1.78),
                new PlannedHeal(52.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(52.17, 3, 4, 9098, false, 37034, 4, 1.92),
                new PlannedHeal(52.31, 3, 6, 5727, false, 37034),
                new PlannedHeal(52.44, 3, 0, 5888, false, 37034),
                new PlannedHeal(52.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(53.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(53.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(53.69, 3, 0, 9656, true, 1002604),
                new PlannedHeal(53.87, 1, 1, 17276, false, 3540, 5, -1.25),
                new PlannedHeal(54.00, 1, 6, 16797, false, 3540, 5, -1.11),
                new PlannedHeal(54.14, 1, 7, 17529, false, 3540, 5, -0.98),
                new PlannedHeal(54.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(54.27, 1, 3, 16788, false, 3540, 5, -0.85),
                new PlannedHeal(54.40, 1, 4, 17124, false, 3540, 5, -0.71),
                new PlannedHeal(54.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(54.54, 1, 2, 17280, false, 3540, 5, -0.58),
                new PlannedHeal(54.67, 1, 0, 17407, false, 3540, 5, -0.45),
                new PlannedHeal(54.76, 3, 7, 5783, true, 1002938),
                new PlannedHeal(54.81, 1, 5, 16755, false, 3540, 5, -0.31),
                new PlannedHeal(55.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(55.74, 3, 3, 20315, true, 1002643),
                new PlannedHeal(55.88, 3, 2, 13121, true, 1002643),
                new PlannedHeal(56.01, 3, 5, 18220, true, 1002643),
                new PlannedHeal(56.14, 3, 0, 18634, true, 1002643),
                new PlannedHeal(56.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(56.28, 3, 6, 20919, true, 1002643),
                new PlannedHeal(56.41, 3, 7, 19082, true, 1002643),
                new PlannedHeal(56.46, 3, 0, 9700, true, 1002604),
                new PlannedHeal(56.55, 3, 4, 19206, true, 1002643),
                new PlannedHeal(56.68, 3, 1, 28975, true, 1002643),
                new PlannedHeal(57.21, 2, 1, 16060, true, 1003904),
                new PlannedHeal(57.21, 2, 6, 11213, true, 1003904),
                new PlannedHeal(57.21, 3, 1, 7804, true, 1002938),
                new PlannedHeal(57.21, 3, 6, 5450, true, 1002938),
                new PlannedHeal(57.21, 6, 6, 1617, true, 1302),
                new PlannedHeal(57.26, 2, 5, 11524, true, 1003904),
                new PlannedHeal(57.26, 3, 5, 5599, true, 1002938),
                new PlannedHeal(57.31, 2, 3, 11576, true, 1003904),
                new PlannedHeal(57.31, 3, 3, 5625, true, 1002938),
                new PlannedHeal(57.35, 2, 2, 11402, true, 1003904),
                new PlannedHeal(57.35, 3, 2, 5541, true, 1002938),
                new PlannedHeal(57.66, 2, 4, 11678, true, 1003904),
                new PlannedHeal(57.66, 3, 4, 5675, true, 1002938),
                new PlannedHeal(57.70, 2, 0, 16535, true, 1003904),
                new PlannedHeal(57.70, 3, 0, 8034, true, 1002938),
                new PlannedHeal(57.75, 2, 7, 11339, true, 1003904),
                new PlannedHeal(57.75, 3, 7, 5510, true, 1002938),
                new PlannedHeal(58.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(58.99, 3, 0, 9746, true, 1002604),
                new PlannedHeal(60.24, 2, 1, 16225, true, 1003904),
                new PlannedHeal(60.24, 2, 6, 16909, true, 1003904),
                new PlannedHeal(60.24, 3, 1, 7884, true, 1002938),
                new PlannedHeal(60.24, 3, 6, 8216, true, 1002938),
                new PlannedHeal(60.28, 2, 5, 16864, true, 1003904),
                new PlannedHeal(60.28, 3, 5, 8194, true, 1002938),
                new PlannedHeal(60.33, 2, 3, 11466, true, 1003904),
                new PlannedHeal(60.33, 3, 3, 5572, true, 1002938),
                new PlannedHeal(60.37, 2, 2, 16584, true, 1003904),
                new PlannedHeal(60.37, 3, 2, 8059, true, 1002938),
                new PlannedHeal(60.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(60.69, 2, 4, 11773, true, 1003904),
                new PlannedHeal(60.69, 3, 4, 5721, true, 1002938),
                new PlannedHeal(60.73, 2, 0, 14460, true, 1003904),
                new PlannedHeal(60.73, 3, 0, 7026, true, 1002938),
                new PlannedHeal(60.77, 2, 7, 11656, true, 1003904),
                new PlannedHeal(60.77, 3, 7, 5664, true, 1002938),
                new PlannedHeal(61.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(62.82, 3, 0, 9596, true, 1002604),
                new PlannedHeal(63.22, 2, 1, 11671, true, 1003904),
                new PlannedHeal(63.22, 2, 6, 11513, true, 1003904),
                new PlannedHeal(63.22, 3, 1, 5671, true, 1002938),
                new PlannedHeal(63.22, 3, 6, 5594, true, 1002938),
                new PlannedHeal(63.27, 2, 5, 14457, true, 1003904),
                new PlannedHeal(63.27, 3, 5, 7025, true, 1002938),
                new PlannedHeal(63.31, 2, 3, 11716, true, 1003904),
                new PlannedHeal(63.31, 3, 3, 5693, true, 1002938),
                new PlannedHeal(63.36, 2, 2, 12168, true, 1003904),
                new PlannedHeal(63.36, 3, 2, 5912, true, 1002938),
                new PlannedHeal(63.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(63.67, 2, 4, 11181, true, 1003904),
                new PlannedHeal(63.67, 3, 4, 5432, true, 1002938),
                new PlannedHeal(63.72, 2, 0, 11765, true, 1003904),
                new PlannedHeal(63.72, 3, 0, 5717, true, 1002938),
                new PlannedHeal(63.76, 2, 7, 11242, true, 1003904),
                new PlannedHeal(63.76, 3, 7, 5463, true, 1002938),
                new PlannedHeal(65.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(65.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(65.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(65.58, -1, 5, 22873, false, 25863, 7, 0.49),
                new PlannedHeal(65.72, -1, 7, 22828, false, 25863, 7, 0.62),
                new PlannedHeal(65.76, 3, 0, 15417, true, 1002604),
                new PlannedHeal(65.98, -1, 6, 22683, false, 25863, 7, 0.89),
                new PlannedHeal(66.12, -1, 4, 22907, false, 25863, 7, 1.02),
                new PlannedHeal(66.20, 1, 1, 2331, true, 1302),
                new PlannedHeal(66.20, 2, 1, 19105, true, 1003904),
                new PlannedHeal(66.20, 2, 6, 13787, true, 1003904),
                new PlannedHeal(66.20, 3, 1, 9283, true, 1002938),
                new PlannedHeal(66.20, 3, 6, 6699, true, 1002938),
                new PlannedHeal(66.20, 6, 6, 1617, true, 1302),
                new PlannedHeal(66.29, 2, 5, 16350, true, 1003904),
                new PlannedHeal(66.29, 3, 5, 7945, true, 1002938),
                new PlannedHeal(66.34, 2, 3, 13717, true, 1003904),
                new PlannedHeal(66.34, 3, 3, 6665, true, 1002938),
                new PlannedHeal(66.38, -1, 2, 36212, false, 25863, 7, 1.29),
                new PlannedHeal(66.38, 2, 2, 13980, true, 1003904),
                new PlannedHeal(66.38, 3, 2, 6793, true, 1002938),
                new PlannedHeal(66.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(66.52, -1, 3, 22726, false, 25863, 7, 1.42),
                new PlannedHeal(66.65, 2, 4, 14162, true, 1003904),
                new PlannedHeal(66.65, 3, 4, 6881, true, 1002938),
                new PlannedHeal(66.70, 2, 0, 14202, true, 1003904),
                new PlannedHeal(66.70, 3, 0, 6901, true, 1002938),
                new PlannedHeal(66.74, 2, 7, 13785, true, 1003904),
                new PlannedHeal(66.74, 3, 7, 6698, true, 1002938),
                new PlannedHeal(67.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(67.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(67.90, 2, 2, 28297, false, 16534),
                new PlannedHeal(68.03, 2, 7, 43483, false, 16534),
                new PlannedHeal(68.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(68.16, 2, 6, 28182, false, 16534),
                new PlannedHeal(68.30, 2, 5, 27405, false, 16534),
                new PlannedHeal(68.43, 2, 4, 27337, false, 16534),
                new PlannedHeal(68.52, 3, 3, 9233, false, 37034),
                new PlannedHeal(68.65, 3, 4, 5643, false, 37034),
                new PlannedHeal(68.70, 2, 3, 43212, false, 16534),
                new PlannedHeal(68.79, 3, 5, 5702, false, 37034),
                new PlannedHeal(68.83, 2, 2, 22866, false, 3571),
                new PlannedHeal(68.92, 3, 6, 5769, false, 37034),
                new PlannedHeal(69.06, 3, 0, 5571, false, 37034),
                new PlannedHeal(69.19, 3, 7, 5752, false, 37034),
                new PlannedHeal(69.23, 2, 1, 12010, true, 1003904),
                new PlannedHeal(69.23, 2, 6, 11962, true, 1003904),
                new PlannedHeal(69.23, 3, 1, 5836, true, 1002938),
                new PlannedHeal(69.23, 3, 6, 5813, true, 1002938),
                new PlannedHeal(69.28, 2, 5, 12010, true, 1003904),
                new PlannedHeal(69.28, 3, 5, 5836, true, 1002938),
                new PlannedHeal(69.32, 2, 3, 11511, true, 1003904),
                new PlannedHeal(69.32, 3, 1, 5705, false, 37034, 8, -1.96),
                new PlannedHeal(69.32, 3, 3, 5594, true, 1002938),
                new PlannedHeal(69.37, 2, 2, 13614, true, 1003904),
                new PlannedHeal(69.37, 3, 2, 6615, true, 1002938),
                new PlannedHeal(69.46, 3, 2, 5566, false, 37034, 8, -1.82),
                new PlannedHeal(69.68, 2, 4, 11245, true, 1003904),
                new PlannedHeal(69.68, 3, 4, 5464, true, 1002938),
                new PlannedHeal(69.72, 2, 0, 13846, true, 1003904),
                new PlannedHeal(69.72, 3, 0, 6728, true, 1002938),
                new PlannedHeal(69.77, 2, 7, 17745, true, 1003904),
                new PlannedHeal(70.70, 3, 0, 15055, true, 1002604),
                new PlannedHeal(71.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(71.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(72.08, 2, 2, 14077, false, 37010, 8, 0.80),
                new PlannedHeal(72.21, 2, 1, 22486, false, 37010, 8, 0.93),
                new PlannedHeal(72.21, 2, 1, 10517, true, 1003880),
                new PlannedHeal(72.21, 5, 1, 2258, true, 1002598),
                new PlannedHeal(72.21, 5, 6, 2117, true, 1002598),
                new PlannedHeal(72.26, 5, 5, 2218, true, 1002598),
                new PlannedHeal(72.30, 5, 3, 2094, true, 1002598),
                new PlannedHeal(72.35, 2, 2, 15420, true, 1003880),
                new PlannedHeal(72.35, 2, 3, 23613, false, 37010, 8, 1.07),
                new PlannedHeal(72.35, 5, 2, 3310, true, 1002598),
                new PlannedHeal(72.48, 2, 4, 23471, false, 37010, 8, 1.20),
                new PlannedHeal(72.62, 2, 6, 23008, false, 37010, 8, 1.34),
                new PlannedHeal(72.66, 2, 4, 10471, true, 1003880),
                new PlannedHeal(72.66, 5, 4, 2248, true, 1002598),
                new PlannedHeal(72.75, 2, 7, 14512, false, 37010, 8, 1.47),
                new PlannedHeal(72.75, 2, 7, 9958, true, 1003880),
                new PlannedHeal(72.75, 5, 7, 2137, true, 1002598),
                new PlannedHeal(72.88, 2, 5, 14809, false, 37010, 8, 1.60),
                new PlannedHeal(73.02, 2, 0, 14068, false, 37010, 8, 1.73),
                new PlannedHeal(73.15, 2, 1, 22616, false, 16534, 8, 1.87),
                new PlannedHeal(73.28, 2, 5, 23114, false, 16534, 8, 2.00),
                new PlannedHeal(73.64, 3, 4, 5691, false, 37034),
                new PlannedHeal(73.77, 3, 6, 9017, false, 37034),
                new PlannedHeal(73.91, 3, 7, 5872, false, 37034),
                new PlannedHeal(73.95, 2, 0, 22615, false, 16534),
                new PlannedHeal(74.04, 3, 3, 22843, false, 24299),
                new PlannedHeal(74.04, 3, 5, 5572, false, 37034),
                new PlannedHeal(74.17, 3, 2, 5575, false, 37034),
                new PlannedHeal(74.31, 3, 1, 8979, false, 37034),
                new PlannedHeal(74.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(74.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(74.44, 3, 0, 9310, false, 37034),
                new PlannedHeal(74.71, 3, 5, 23504, false, 24299),
                new PlannedHeal(75.24, 2, 1, 10461, true, 1003880),
                new PlannedHeal(75.24, 2, 6, 10411, true, 1003880),
                new PlannedHeal(75.24, 5, 1, 2245, true, 1002598),
                new PlannedHeal(75.24, 5, 6, 2235, true, 1002598),
                new PlannedHeal(75.28, 2, 5, 10294, true, 1003880),
                new PlannedHeal(75.28, 5, 5, 2210, true, 1002598),
                new PlannedHeal(75.33, 2, 3, 10153, true, 1003880),
                new PlannedHeal(75.33, 5, 3, 2179, true, 1002598),
                new PlannedHeal(75.37, 2, 2, 10285, true, 1003880),
                new PlannedHeal(75.37, 5, 2, 2208, true, 1002598),
                new PlannedHeal(75.68, 2, 4, 9721, true, 1003880),
                new PlannedHeal(75.68, 5, 4, 2087, true, 1002598),
                new PlannedHeal(75.73, 2, 0, 9856, true, 1003880),
                new PlannedHeal(75.77, 2, 7, 9720, true, 1003880),
                new PlannedHeal(75.77, 5, 7, 2087, true, 1002598),
                new PlannedHeal(77.15, 3, 3, 1436, true, 1302),
                new PlannedHeal(77.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(77.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(77.59, -1, 6, 22219, false, 25863, 9, 0.62),
                new PlannedHeal(77.73, -1, 5, 22848, false, 25863, 9, 0.75),
                new PlannedHeal(77.86, -1, 2, 22618, false, 25863, 9, 0.89),
                new PlannedHeal(78.00, -1, 3, 36128, false, 25863, 9, 1.02),
                new PlannedHeal(78.13, -1, 1, 22885, false, 25863, 9, 1.16),
                new PlannedHeal(78.22, 2, 1, 15490, true, 1003880),
                new PlannedHeal(78.22, 2, 6, 15632, true, 1003880),
                new PlannedHeal(78.22, 5, 1, 3325, true, 1002598),
                new PlannedHeal(78.22, 5, 6, 3355, true, 1002598),
                new PlannedHeal(78.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(78.26, -1, 4, 36330, false, 25863, 9, 1.29),
                new PlannedHeal(78.26, 2, 5, 10310, true, 1003880),
                new PlannedHeal(78.26, 5, 5, 2213, true, 1002598),
                new PlannedHeal(78.31, 2, 3, 15720, true, 1003880),
                new PlannedHeal(78.31, 5, 3, 3374, true, 1002598),
                new PlannedHeal(78.35, 2, 2, 10334, true, 1003880),
                new PlannedHeal(78.35, 5, 2, 2218, true, 1002598),
                new PlannedHeal(78.39, -1, 0, 22075, false, 25863, 9, 1.42),
                new PlannedHeal(78.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(78.53, -1, 7, 22857, false, 25863, 9, 1.56),
                new PlannedHeal(78.66, 2, 4, 15712, true, 1003880),
                new PlannedHeal(78.66, 5, 4, 3373, true, 1002598),
                new PlannedHeal(78.71, 2, 0, 10080, true, 1003880),
                new PlannedHeal(78.75, 2, 7, 10098, true, 1003880),
                new PlannedHeal(78.75, 5, 7, 2168, true, 1002598),
                new PlannedHeal(79.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(79.51, 3, 0, 9654, true, 1002604),
                new PlannedHeal(79.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(80.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(81.20, 2, 1, 10355, true, 1003880),
                new PlannedHeal(81.20, 2, 6, 9987, true, 1003880),
                new PlannedHeal(81.20, 5, 1, 2223, true, 1002598),
                new PlannedHeal(81.20, 5, 6, 2144, true, 1002598),
                new PlannedHeal(81.20, 6, 6, 1532, true, 1302),
                new PlannedHeal(81.29, 2, 5, 10456, true, 1003880),
                new PlannedHeal(81.29, 5, 5, 2245, true, 1002598),
                new PlannedHeal(81.33, 2, 3, 10540, true, 1003880),
                new PlannedHeal(81.33, 5, 3, 2263, true, 1002598),
                new PlannedHeal(81.38, 2, 2, 10520, true, 1003880),
                new PlannedHeal(81.38, 5, 2, 2258, true, 1002598),
                new PlannedHeal(81.64, 2, 4, 9864, true, 1003880),
                new PlannedHeal(81.64, 5, 4, 2117, true, 1002598),
                new PlannedHeal(81.73, 2, 0, 15500, true, 1003880),
                new PlannedHeal(81.78, 2, 7, 10198, true, 1003880),
                new PlannedHeal(81.78, 5, 7, 2189, true, 1002598),
                new PlannedHeal(82.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(82.18, -1, 2, 33081, false, 25864, 10, 0.40),
                new PlannedHeal(82.31, -1, 6, 53241, false, 25864, 10, 0.53),
                new PlannedHeal(82.44, -1, 5, 54197, false, 25864, 10, 0.67),
                new PlannedHeal(82.49, 3, 3, 5689, false, 37034, 10, 0.71),
                new PlannedHeal(82.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(82.58, -1, 7, 52647, false, 25864, 10, 0.80),
                new PlannedHeal(82.62, 3, 1, 5774, false, 37034, 10, 0.84),
                new PlannedHeal(82.71, -1, 4, 33198, false, 25864, 10, 0.93),
                new PlannedHeal(82.76, 3, 4, 5872, false, 37034, 10, 0.98),
                new PlannedHeal(82.84, -1, 1, 53856, false, 25864, 10, 1.07),
                new PlannedHeal(82.89, 3, 5, 5828, false, 37034, 10, 1.11),
                new PlannedHeal(82.98, -1, 3, 33807, false, 25864, 10, 1.20),
                new PlannedHeal(83.02, 3, 2, 5768, false, 37034, 10, 1.24),
                new PlannedHeal(83.11, -1, 0, 33783, false, 25864, 10, 1.33),
                new PlannedHeal(83.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(83.16, 3, 6, 5630, false, 37034, 10, 1.38),
                new PlannedHeal(83.29, 3, 7, 9119, false, 37034, 10, 1.51),
                new PlannedHeal(83.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(83.42, 3, 0, 5592, false, 37034, 10, 1.65),
                new PlannedHeal(83.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(84.22, 2, 1, 15453, true, 1003880),
                new PlannedHeal(84.22, 2, 6, 14783, true, 1003880),
                new PlannedHeal(84.22, 5, 1, 3317, true, 1002598),
                new PlannedHeal(84.22, 5, 6, 3173, true, 1002598),
                new PlannedHeal(84.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(84.27, 2, 5, 9679, true, 1003880),
                new PlannedHeal(84.27, 5, 5, 2078, true, 1002598),
                new PlannedHeal(84.31, 2, 3, 10514, true, 1003880),
                new PlannedHeal(84.31, 5, 3, 2257, true, 1002598),
                new PlannedHeal(84.36, 2, 2, 10289, true, 1003880),
                new PlannedHeal(84.36, 5, 2, 2209, true, 1002598),
                new PlannedHeal(84.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(84.67, 2, 4, 15805, true, 1003880),
                new PlannedHeal(84.67, 5, 4, 3393, true, 1002598),
                new PlannedHeal(84.71, 2, 0, 16711, true, 1003880),
                new PlannedHeal(84.76, 2, 7, 10237, true, 1003880),
                new PlannedHeal(84.76, 5, 7, 2197, true, 1002598),
                new PlannedHeal(84.85, 3, 0, 9712, true, 1002604),
                new PlannedHeal(85.12, 7, 7, 1466, true, 1302),
                new PlannedHeal(85.51, 2, 2, 1451, true, 1302),
                new PlannedHeal(86.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(86.36, 3, 0, 15929, true, 1002604),
                new PlannedHeal(86.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(86.58, 0, 0, 12961, false, 3632),
                new PlannedHeal(87.21, 2, 6, 10269, true, 1003880),
                new PlannedHeal(87.30, 2, 3, 10395, true, 1003880),
                new PlannedHeal(87.30, 2, 5, 16939, true, 1003880),
                new PlannedHeal(87.30, 3, 3, 5826, true, 1002938),
                new PlannedHeal(87.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(87.70, 2, 0, 16401, true, 1003880),
                new PlannedHeal(87.74, 2, 7, 3845, true, 1003880),
                new PlannedHeal(87.74, 3, 7, 2155, true, 1002938),
                new PlannedHeal(88.19, 0, 0, 21651, false, 3643, 11, -1.60),
                new PlannedHeal(88.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(88.90, 3, 0, 9920, true, 1002604),
                new PlannedHeal(89.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(90.19, 1, 1, 2331, true, 1302),
                new PlannedHeal(90.23, 3, 1, 6003, true, 1002938),
                new PlannedHeal(90.23, 3, 6, 5602, true, 1002938),
                new PlannedHeal(90.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(90.28, 3, 5, 5566, true, 1002938),
                new PlannedHeal(90.32, 3, 3, 5625, true, 1002938),
                new PlannedHeal(90.37, 3, 2, 5753, true, 1002938),
                new PlannedHeal(90.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(90.68, 3, 4, 9309, true, 1002938),
                new PlannedHeal(90.72, 3, 0, 6004, true, 1002938),
                new PlannedHeal(90.77, 3, 7, 5984, true, 1002938),
                new PlannedHeal(91.08, 4, 4, 12068, false, 1000116, 11, 1.29),
                new PlannedHeal(91.12, 7, 7, 1466, true, 1302),
                new PlannedHeal(91.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(92.15, 3, 3, 1436, true, 1302),
                new PlannedHeal(92.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(92.41, 3, 0, 15095, true, 1002604),
                new PlannedHeal(92.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(92.73, 1, 1, 17459, false, 25748),
                new PlannedHeal(93.22, 1, 1, 2331, true, 1302),
                new PlannedHeal(93.22, 3, 1, 9475, true, 1002938),
                new PlannedHeal(93.22, 3, 6, 9102, true, 1002938),
                new PlannedHeal(93.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(93.26, 3, 5, 8992, true, 1002938),
                new PlannedHeal(93.31, 3, 3, 8626, true, 1002938),
                new PlannedHeal(93.31, 3, 3, 12060, true, 1002620),
                new PlannedHeal(93.35, 3, 2, 5641, true, 1002938),
                new PlannedHeal(93.35, 3, 2, 7888, true, 1002620),
                new PlannedHeal(93.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(93.66, 3, 4, 6830, true, 1002938),
                new PlannedHeal(93.66, 3, 4, 9549, true, 1002620),
                new PlannedHeal(93.71, 3, 0, 5776, true, 1002938),
                new PlannedHeal(93.75, 3, 7, 5667, true, 1002938),
                new PlannedHeal(94.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(94.51, 2, 2, 1451, true, 1302),
                new PlannedHeal(94.91, 3, 0, 10492, true, 1002604),
                new PlannedHeal(95.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(95.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(95.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(95.49, 1, 1, 19004, false, 25749),
                new PlannedHeal(96.21, 3, 1, 6904, true, 1002938),
                new PlannedHeal(96.21, 3, 1, 9652, true, 1002620),
                new PlannedHeal(96.21, 3, 6, 5392, true, 1002938),
                new PlannedHeal(96.21, 3, 6, 7539, true, 1002620),
                new PlannedHeal(96.21, 6, 6, 1617, true, 1302),
                new PlannedHeal(96.30, 3, 3, 5497, true, 1002938),
                new PlannedHeal(96.30, 3, 3, 7686, true, 1002620),
                new PlannedHeal(96.30, 3, 5, 7278, true, 1002938),
                new PlannedHeal(96.30, 3, 5, 10176, true, 1002620),
                new PlannedHeal(96.34, 3, 2, 5322, true, 1002938),
                new PlannedHeal(96.34, 3, 2, 7442, true, 1002620),
                new PlannedHeal(96.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(96.65, 3, 4, 5660, true, 1002938),
                new PlannedHeal(96.65, 3, 4, 7913, true, 1002620),
                new PlannedHeal(96.70, 1, 0, 12062, true, 1002676),
                new PlannedHeal(96.70, 3, 0, 5441, true, 1002938),
                new PlannedHeal(96.70, 3, 0, 7608, true, 1002620),
                new PlannedHeal(96.74, 3, 7, 7296, true, 1002938),
                new PlannedHeal(96.74, 3, 7, 10202, true, 1002620),
                new PlannedHeal(97.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(97.41, 3, 0, 10920, true, 1002604),
                new PlannedHeal(97.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(97.68, 4, 4, 12212, false, 1000116, 12, -0.58),
                new PlannedHeal(98.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(98.26, 0, 0, 53000, true, 1003902),
                new PlannedHeal(98.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(98.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(99.24, 3, 1, 5367, true, 1002938),
                new PlannedHeal(99.24, 3, 1, 7504, true, 1002620),
                new PlannedHeal(99.24, 3, 6, 7490, true, 1002938),
                new PlannedHeal(99.24, 3, 6, 10472, true, 1002620),
                new PlannedHeal(99.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(99.29, 3, 5, 5572, true, 1002938),
                new PlannedHeal(99.29, 3, 5, 7791, true, 1002620),
                new PlannedHeal(99.33, 3, 3, 5346, true, 1002938),
                new PlannedHeal(99.33, 3, 3, 7474, true, 1002620),
                new PlannedHeal(99.38, 3, 2, 7263, true, 1002938),
                new PlannedHeal(99.38, 3, 2, 10156, true, 1002620),
                new PlannedHeal(99.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(99.64, 3, 4, 5530, true, 1002938),
                new PlannedHeal(99.64, 3, 4, 7731, true, 1002620),
                new PlannedHeal(99.73, 1, 0, 17212, true, 1002676),
                new PlannedHeal(99.73, 3, 0, 7765, true, 1002938),
                new PlannedHeal(99.73, 3, 0, 10856, true, 1002620),
                new PlannedHeal(99.78, 3, 7, 5355, true, 1002938),
                new PlannedHeal(99.78, 3, 7, 7487, true, 1002620),
                new PlannedHeal(99.91, 3, 0, 10885, true, 1002604),
                new PlannedHeal(100.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(100.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(101.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(101.34, 0, 0, 2362, true, 1302),
                new PlannedHeal(101.38, 5, 5, 1628, true, 1302),
                new PlannedHeal(102.23, 3, 1, 7157, true, 1002938),
                new PlannedHeal(102.23, 3, 1, 10007, true, 1002620),
                new PlannedHeal(102.23, 3, 6, 5368, true, 1002938),
                new PlannedHeal(102.23, 3, 6, 7506, true, 1002620),
                new PlannedHeal(102.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(102.28, 3, 5, 6716, true, 1002938),
                new PlannedHeal(102.28, 3, 5, 9390, true, 1002620),
                new PlannedHeal(102.32, 3, 3, 7276, true, 1002620),
                new PlannedHeal(102.37, 3, 2, 5553, true, 1002938),
                new PlannedHeal(102.37, 3, 2, 7764, true, 1002620),
                new PlannedHeal(102.41, 3, 0, 10487, true, 1002604),
                new PlannedHeal(102.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(102.68, 3, 4, 7520, true, 1002938),
                new PlannedHeal(102.68, 3, 4, 10515, true, 1002620),
                new PlannedHeal(102.72, 1, 0, 11776, true, 1002676),
                new PlannedHeal(102.72, 3, 0, 5312, true, 1002938),
                new PlannedHeal(102.72, 3, 0, 7428, true, 1002620),
                new PlannedHeal(102.77, 3, 7, 7424, true, 1002620),
                new PlannedHeal(103.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(104.15, 3, 3, 1436, true, 1302),
                new PlannedHeal(104.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(104.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(104.91, 3, 0, 17163, true, 1002604),
                new PlannedHeal(105.22, 3, 1, 7192, true, 1002620),
                new PlannedHeal(105.22, 3, 6, 7410, true, 1002620),
                new PlannedHeal(105.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(105.27, 3, 5, 7187, true, 1002620),
                new PlannedHeal(105.31, 3, 3, 7716, true, 1002620),
                new PlannedHeal(105.35, 3, 2, 7674, true, 1002620),
                new PlannedHeal(105.62, 3, 3, 25685, false, 24299),
                new PlannedHeal(105.67, 3, 4, 7244, true, 1002620),
                new PlannedHeal(105.71, 1, 0, 16567, true, 1002676),
                new PlannedHeal(105.71, 3, 0, 10449, true, 1002620),
                new PlannedHeal(105.76, 3, 2, 24494, false, 24299),
                new PlannedHeal(105.76, 3, 7, 11718, true, 1002620),
                new PlannedHeal(106.29, 3, 0, 39240, false, 24299),
                new PlannedHeal(107.41, 3, 0, 17185, true, 1002604),
                new PlannedHeal(108.21, 3, 1, 7417, true, 1002620),
                new PlannedHeal(108.21, 3, 6, 12001, true, 1002620),
                new PlannedHeal(108.30, 3, 5, 7534, true, 1002620),
                new PlannedHeal(108.70, 3, 0, 11361, true, 1002620),
                new PlannedHeal(108.74, 3, 7, 11756, true, 1002620),
                new PlannedHeal(108.97, 2, 2, 37780, false, 3571),
                new PlannedHeal(109.50, 2, 0, 24932, false, 3571),
                new PlannedHeal(109.99, 3, 0, 9714, true, 1002604),
                new PlannedHeal(110.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(112.40, 3, 0, 15042, true, 1002604),
                new PlannedHeal(113.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(114.41, 2, 0, 10297, true, 1001911),
                new PlannedHeal(114.41, 2, 1, 6405, true, 1001911),
                new PlannedHeal(114.41, 2, 2, 6420, true, 1001911),
                new PlannedHeal(114.41, 2, 3, 6252, true, 1001911),
                new PlannedHeal(114.41, 2, 4, 10302, true, 1001911),
                new PlannedHeal(114.41, 2, 5, 6299, true, 1001911),
                new PlannedHeal(114.41, 2, 6, 6217, true, 1001911),
                new PlannedHeal(114.41, 2, 7, 6189, true, 1001911),
                new PlannedHeal(114.90, 3, 0, 17095, true, 1002604),
                new PlannedHeal(117.35, 2, 0, 6479, true, 1001911),
                new PlannedHeal(117.35, 2, 1, 6255, true, 1001911),
                new PlannedHeal(117.35, 2, 2, 6419, true, 1001911),
                new PlannedHeal(117.35, 2, 3, 6358, true, 1001911),
                new PlannedHeal(117.35, 2, 4, 6295, true, 1001911),
                new PlannedHeal(117.35, 2, 5, 10465, true, 1001911),
                new PlannedHeal(117.35, 2, 6, 10163, true, 1001911),
                new PlannedHeal(117.35, 2, 7, 10037, true, 1001911),
                new PlannedHeal(117.39, 3, 0, 10447, true, 1002604),
                new PlannedHeal(119.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(120.33, 3, 3, 6041, true, 1002938),
                new PlannedHeal(120.37, 2, 0, 6294, true, 1001911),
                new PlannedHeal(120.37, 2, 1, 6427, true, 1001911),
                new PlannedHeal(120.37, 2, 2, 6353, true, 1001911),
                new PlannedHeal(120.37, 2, 3, 10409, true, 1001911),
                new PlannedHeal(120.37, 2, 4, 6332, true, 1001911),
                new PlannedHeal(120.37, 2, 5, 6520, true, 1001911),
                new PlannedHeal(120.37, 2, 6, 6474, true, 1001911),
                new PlannedHeal(120.37, 2, 7, 6207, true, 1001911),
                new PlannedHeal(120.68, 3, 4, 6605, true, 1002938),
                new PlannedHeal(120.73, 3, 0, 6206, true, 1002938),
                new PlannedHeal(121.88, 3, 3, 6314, false, 37034),
                new PlannedHeal(122.02, 3, 4, 6182, false, 37034),
                new PlannedHeal(122.15, 3, 7, 6372, false, 37034),
                new PlannedHeal(122.29, 3, 5, 6327, false, 37034),
                new PlannedHeal(122.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(122.42, 3, 0, 6306, false, 37034),
                new PlannedHeal(122.55, 3, 1, 6120, false, 37034),
                new PlannedHeal(122.69, 3, 2, 10235, false, 37034),
                new PlannedHeal(122.82, 3, 6, 6297, false, 37034),
                new PlannedHeal(123.22, 3, 1, 9967, true, 1002938),
                new PlannedHeal(123.22, 3, 6, 10274, true, 1002938),
                new PlannedHeal(123.26, 3, 5, 10024, true, 1002938),
                new PlannedHeal(123.31, 3, 3, 6348, true, 1002938),
                new PlannedHeal(123.35, 2, 0, 6281, true, 1001911),
                new PlannedHeal(123.35, 2, 1, 6295, true, 1001911),
                new PlannedHeal(123.35, 2, 2, 6380, true, 1001911),
                new PlannedHeal(123.35, 2, 3, 10048, true, 1001911),
                new PlannedHeal(123.35, 2, 4, 10291, true, 1001911),
                new PlannedHeal(123.35, 2, 5, 6506, true, 1001911),
                new PlannedHeal(123.35, 2, 6, 6377, true, 1001911),
                new PlannedHeal(123.35, 2, 7, 6405, true, 1001911),
                new PlannedHeal(123.35, 3, 2, 10346, true, 1002938),
                new PlannedHeal(123.67, 3, 4, 9838, true, 1002938),
                new PlannedHeal(123.71, 3, 0, 6123, true, 1002938),
                new PlannedHeal(123.75, 3, 7, 6183, true, 1002938),
                new PlannedHeal(124.07, 0, 0, 14648, false, 3632, 13, -1.87),
                new PlannedHeal(124.38, 3, 0, 10969, true, 1002604),
                new PlannedHeal(125.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(126.21, 1, 1, 2331, true, 1302),
                new PlannedHeal(126.21, 3, 1, 6217, true, 1002938),
                new PlannedHeal(126.21, 3, 6, 6252, true, 1002938),
                new PlannedHeal(126.21, 5, 1, 2415, true, 1002598),
                new PlannedHeal(126.21, 5, 6, 2428, true, 1002598),
                new PlannedHeal(126.21, 6, 6, 1617, true, 1302),
                new PlannedHeal(126.30, 3, 3, 6333, true, 1002938),
                new PlannedHeal(126.30, 3, 5, 6224, true, 1002938),
                new PlannedHeal(126.30, 5, 3, 2460, true, 1002598),
                new PlannedHeal(126.30, 5, 5, 2417, true, 1002598),
                new PlannedHeal(126.34, 2, 0, 10078, true, 1001911),
                new PlannedHeal(126.34, 2, 1, 6215, true, 1001911),
                new PlannedHeal(126.34, 2, 2, 10246, true, 1001911),
                new PlannedHeal(126.34, 2, 3, 10377, true, 1001911),
                new PlannedHeal(126.34, 2, 4, 6513, true, 1001911),
                new PlannedHeal(126.34, 2, 5, 6481, true, 1001911),
                new PlannedHeal(126.34, 2, 6, 6228, true, 1001911),
                new PlannedHeal(126.34, 2, 7, 6292, true, 1001911),
                new PlannedHeal(126.34, 3, 2, 6252, true, 1002938),
                new PlannedHeal(126.34, 5, 2, 2428, true, 1002598),
                new PlannedHeal(126.43, 3, 0, 10545, true, 1002604),
                new PlannedHeal(126.47, 2, 2, 25627, false, 37010, 13, 0.53),
                new PlannedHeal(126.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(126.61, 2, 1, 16082, false, 37010, 13, 0.67),
                new PlannedHeal(126.65, 3, 4, 9129, true, 1002938),
                new PlannedHeal(126.65, 5, 4, 3545, true, 1002598),
                new PlannedHeal(126.70, 3, 0, 6274, true, 1002938),
                new PlannedHeal(126.70, 5, 0, 2437, true, 1002598),
                new PlannedHeal(126.74, 2, 6, 16124, false, 37010, 13, 0.80),
                new PlannedHeal(126.74, 3, 7, 6154, true, 1002938),
                new PlannedHeal(126.74, 5, 7, 2390, true, 1002598),
                new PlannedHeal(126.88, 2, 0, 15447, false, 37010, 13, 0.93),
                new PlannedHeal(127.01, 2, 4, 15761, false, 37010, 13, 1.07),
                new PlannedHeal(127.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(127.14, 2, 7, 15533, false, 37010, 13, 1.20),
                new PlannedHeal(127.28, 2, 5, 24813, false, 37010, 14, -1.02),
                new PlannedHeal(127.37, 2, 6, 25161, false, 16534, 14, -0.94),
                new PlannedHeal(127.41, 2, 3, 24724, false, 37010, 14, -0.89),
                new PlannedHeal(127.64, 2, 1, 41022, false, 16534, 14, -0.67),
                new PlannedHeal(127.77, 2, 4, 25358, false, 16534, 14, -0.53),
                new PlannedHeal(129.06, 3, 0, 10586, true, 1002604),
                new PlannedHeal(129.24, 2, 1, 15019, true, 1003880),
                new PlannedHeal(129.24, 2, 6, 15469, true, 1003880),
                new PlannedHeal(129.24, 3, 1, 8240, true, 1002938),
                new PlannedHeal(129.24, 3, 6, 8488, true, 1002938),
                new PlannedHeal(129.24, 5, 1, 3201, true, 1002598),
                new PlannedHeal(129.24, 5, 6, 3297, true, 1002598),
                new PlannedHeal(129.28, 2, 5, 11411, true, 1003880),
                new PlannedHeal(129.28, 3, 5, 6261, true, 1002938),
                new PlannedHeal(129.28, 5, 5, 2432, true, 1002598),
                new PlannedHeal(129.33, 2, 3, 11563, true, 1003880),
                new PlannedHeal(129.33, 3, 3, 6344, true, 1002938),
                new PlannedHeal(129.33, 5, 3, 2464, true, 1002598),
                new PlannedHeal(129.37, 2, 0, 6201, true, 1001911),
                new PlannedHeal(129.37, 2, 1, 6542, true, 1001911),
                new PlannedHeal(129.37, 2, 2, 13898, true, 1003880),
                new PlannedHeal(129.37, 2, 4, 6392, true, 1001911),
                new PlannedHeal(129.37, 2, 5, 6389, true, 1001911),
                new PlannedHeal(129.37, 3, 2, 7625, true, 1002938),
                new PlannedHeal(129.37, 5, 2, 2962, true, 1002598),
                new PlannedHeal(129.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(129.69, 2, 4, 11073, true, 1003880),
                new PlannedHeal(129.69, 3, 4, 6075, true, 1002938),
                new PlannedHeal(129.69, 5, 4, 2360, true, 1002598),
                new PlannedHeal(129.73, 2, 0, 15464, true, 1003880),
                new PlannedHeal(129.73, 3, 0, 8485, true, 1002938),
                new PlannedHeal(129.73, 5, 0, 3295, true, 1002598),
                new PlannedHeal(129.77, 2, 7, 13689, true, 1003880),
                new PlannedHeal(129.77, 3, 7, 7511, true, 1002938),
                new PlannedHeal(129.77, 5, 7, 2917, true, 1002598),
                new PlannedHeal(132.14, 3, 0, 10717, true, 1002604),
                new PlannedHeal(132.23, 2, 1, 11377, true, 1003880),
                new PlannedHeal(132.23, 2, 6, 10975, true, 1003880),
                new PlannedHeal(132.23, 3, 1, 6242, true, 1002938),
                new PlannedHeal(132.23, 3, 6, 6022, true, 1002938),
                new PlannedHeal(132.23, 5, 1, 2424, true, 1002598),
                new PlannedHeal(132.23, 5, 6, 2339, true, 1002598),
                new PlannedHeal(132.27, 2, 5, 17441, true, 1003880),
                new PlannedHeal(132.27, 3, 5, 9569, true, 1002938),
                new PlannedHeal(132.27, 5, 5, 3717, true, 1002598),
                new PlannedHeal(132.32, 2, 3, 15290, true, 1003880),
                new PlannedHeal(132.32, 3, 3, 8389, true, 1002938),
                new PlannedHeal(132.32, 5, 3, 3258, true, 1002598),
                new PlannedHeal(132.36, 2, 0, 6458, true, 1001911),
                new PlannedHeal(132.36, 2, 1, 6433, true, 1001911),
                new PlannedHeal(132.36, 2, 2, 11118, true, 1003880),
                new PlannedHeal(132.36, 2, 3, 6436, true, 1001911),
                new PlannedHeal(132.36, 2, 4, 6338, true, 1001911),
                new PlannedHeal(132.36, 2, 5, 6551, true, 1001911),
                new PlannedHeal(132.36, 2, 7, 10439, true, 1001911),
                new PlannedHeal(132.36, 3, 2, 6100, true, 1002938),
                new PlannedHeal(132.36, 5, 2, 2369, true, 1002598),
                new PlannedHeal(132.45, 4, 4, 1634, true, 1302),
                new PlannedHeal(132.67, 2, 4, 13023, true, 1003880),
                new PlannedHeal(132.67, 3, 4, 7145, true, 1002938),
                new PlannedHeal(132.67, 5, 4, 2775, true, 1002598),
                new PlannedHeal(132.72, 2, 0, 11044, true, 1003880),
                new PlannedHeal(132.72, 3, 0, 6060, true, 1002938),
                new PlannedHeal(132.72, 5, 0, 2354, true, 1002598),
                new PlannedHeal(132.76, 2, 7, 11560, true, 1003880),
                new PlannedHeal(132.76, 3, 7, 6343, true, 1002938),
                new PlannedHeal(132.76, 5, 7, 2463, true, 1002598),
                new PlannedHeal(134.59, 3, 0, 10997, true, 1002604),
                new PlannedHeal(135.21, 2, 1, 15146, true, 1003880),
                new PlannedHeal(135.21, 2, 6, 11331, true, 1003880),
                new PlannedHeal(135.21, 3, 1, 8310, true, 1002938),
                new PlannedHeal(135.21, 3, 6, 6217, true, 1002938),
                new PlannedHeal(135.21, 5, 1, 3228, true, 1002598),
                new PlannedHeal(135.21, 5, 6, 2415, true, 1002598),
                new PlannedHeal(135.26, 2, 5, 11263, true, 1003880),
                new PlannedHeal(135.26, 3, 5, 6180, true, 1002938),
                new PlannedHeal(135.26, 5, 5, 2400, true, 1002598),
                new PlannedHeal(135.30, 2, 3, 10808, true, 1003880),
                new PlannedHeal(135.30, 5, 3, 2303, true, 1002598),
                new PlannedHeal(135.35, 2, 0, 6196, true, 1001911),
                new PlannedHeal(135.35, 2, 1, 6560, true, 1001911),
                new PlannedHeal(135.35, 2, 2, 15138, true, 1003880),
                new PlannedHeal(135.35, 2, 4, 6383, true, 1001911),
                new PlannedHeal(135.35, 2, 5, 6402, true, 1001911),
                new PlannedHeal(135.35, 2, 7, 6296, true, 1001911),
                new PlannedHeal(135.35, 3, 2, 8306, true, 1002938),
                new PlannedHeal(135.35, 5, 2, 3226, true, 1002598),
                new PlannedHeal(135.66, 2, 4, 7661, true, 1003880),
                new PlannedHeal(135.66, 3, 4, 4203, true, 1002938),
                new PlannedHeal(135.66, 5, 4, 1633, true, 1002598),
                new PlannedHeal(135.71, 2, 0, 10800, true, 1003880),
                new PlannedHeal(135.71, 5, 0, 2302, true, 1002598),
                new PlannedHeal(135.75, 2, 7, 11386, true, 1003880),
                new PlannedHeal(135.75, 3, 7, 6248, true, 1002938),
                new PlannedHeal(135.75, 5, 7, 2427, true, 1002598),
                new PlannedHeal(137.85, 3, 0, 10957, true, 1002604),
                new PlannedHeal(138.20, 2, 1, 11026, true, 1003880),
                new PlannedHeal(138.20, 2, 6, 10960, true, 1003880),
                new PlannedHeal(138.20, 5, 1, 2350, true, 1002598),
                new PlannedHeal(138.20, 5, 6, 2335, true, 1002598),
                new PlannedHeal(138.29, 2, 5, 16535, true, 1003880),
                new PlannedHeal(138.29, 5, 5, 3524, true, 1002598),
                new PlannedHeal(138.34, 2, 3, 11483, true, 1003880),
                new PlannedHeal(138.34, 5, 3, 2447, true, 1002598),
                new PlannedHeal(138.38, 2, 2, 16329, true, 1003880),
                new PlannedHeal(138.38, 5, 2, 3480, true, 1002598),
                new PlannedHeal(138.65, 2, 4, 11482, true, 1003880),
                new PlannedHeal(138.65, 5, 4, 2447, true, 1002598),
                new PlannedHeal(138.69, 2, 0, 11274, true, 1003880),
                new PlannedHeal(138.69, 5, 0, 2402, true, 1002598),
                new PlannedHeal(138.78, 2, 7, 16803, true, 1003880),
                new PlannedHeal(138.78, 5, 7, 3581, true, 1002598),
                new PlannedHeal(139.14, 7, 7, 1466, true, 1302),
                new PlannedHeal(139.54, 2, 2, 1451, true, 1302),
                new PlannedHeal(140.12, 3, 3, 1436, true, 1302),
                new PlannedHeal(140.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(140.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(141.24, 2, 1, 18595, true, 1003880),
                new PlannedHeal(141.24, 2, 2, 36267, false, 16534),
                new PlannedHeal(141.24, 2, 6, 17808, true, 1003880),
                new PlannedHeal(141.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(141.28, 2, 5, 10944, true, 1003880),
                new PlannedHeal(141.32, 2, 3, 11144, true, 1003880),
                new PlannedHeal(141.37, 2, 0, 22949, false, 16534),
                new PlannedHeal(141.37, 2, 2, 18649, true, 1003880),
                new PlannedHeal(141.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(141.50, 2, 1, 26712, false, 16534),
                new PlannedHeal(141.64, 0, 0, 13247, false, 3632),
                new PlannedHeal(141.64, 2, 4, 36745, false, 16534),
                new PlannedHeal(141.68, 2, 4, 11250, true, 1003880),
                new PlannedHeal(141.73, 2, 0, 11554, true, 1003880),
                new PlannedHeal(141.77, 2, 5, 23762, false, 16534),
                new PlannedHeal(141.77, 2, 7, 10956, true, 1003880),
                new PlannedHeal(141.90, 2, 6, 22649, false, 16534),
                new PlannedHeal(142.04, 2, 7, 22639, false, 16534),
                new PlannedHeal(142.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(142.17, 2, 3, 23562, false, 16534),
                new PlannedHeal(142.31, 3, 3, 5629, false, 37034),
                new PlannedHeal(142.44, 3, 5, 5683, false, 37034),
                new PlannedHeal(142.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(142.57, 3, 7, 5760, false, 37034),
                new PlannedHeal(142.71, 3, 4, 5894, false, 37034),
                new PlannedHeal(142.84, 3, 0, 9217, false, 37034),
                new PlannedHeal(142.84, 3, 3, 23271, false, 24299),
                new PlannedHeal(142.98, 3, 1, 6460, false, 37034, 16, -1.96),
                new PlannedHeal(142.98, 3, 5, 22626, false, 24299, 16, -1.96),
                new PlannedHeal(143.11, 3, 2, 5829, false, 37034, 16, -1.83),
                new PlannedHeal(143.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(143.11, 3, 7, 22649, false, 24299, 16, -1.83),
                new PlannedHeal(143.25, 3, 4, 36306, false, 24299, 16, -1.69),
                new PlannedHeal(143.25, 3, 6, 5667, false, 37034, 16, -1.69),
                new PlannedHeal(143.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(143.51, 3, 6, 22455, false, 24299, 16, -1.43),
                new PlannedHeal(143.78, 3, 2, 37150, false, 24299, 16, -1.16),
                new PlannedHeal(144.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(145.07, 3, 0, 9729, true, 1002604),
                new PlannedHeal(145.12, 7, 7, 1466, true, 1302),
                new PlannedHeal(145.47, 2, 2, 14431, false, 37010, 16, 0.54),
                new PlannedHeal(145.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(145.61, 2, 1, 16514, false, 37010, 16, 0.67),
                new PlannedHeal(145.74, 2, 6, 14209, false, 37010, 16, 0.80),
                new PlannedHeal(145.88, 2, 0, 14758, false, 37010, 16, 0.94),
                new PlannedHeal(146.01, 2, 4, 14349, false, 37010, 16, 1.07),
                new PlannedHeal(146.14, 2, 7, 23559, false, 37010, 16, 1.20),
                new PlannedHeal(146.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(146.28, 2, 5, 14141, false, 37010, 16, 1.34),
                new PlannedHeal(146.41, 2, 3, 14562, false, 37010, 17, -1.16),
                new PlannedHeal(146.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(147.22, 1, 1, 15315, true, 1002676),
                new PlannedHeal(147.22, 2, 1, 14518, true, 1003880),
                new PlannedHeal(147.22, 2, 6, 10600, true, 1003880),
                new PlannedHeal(147.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(147.26, 2, 5, 15605, true, 1003880),
                new PlannedHeal(147.30, 2, 3, 10062, true, 1003880),
                new PlannedHeal(147.35, 2, 2, 10061, true, 1003880),
                new PlannedHeal(147.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(147.66, 2, 4, 16511, true, 1003880),
                new PlannedHeal(147.70, 2, 0, 16543, true, 1003880),
                new PlannedHeal(147.75, 2, 7, 10154, true, 1003880),
                new PlannedHeal(147.88, 1, 1, 19613, false, 25748, 17, 0.31),
                new PlannedHeal(148.02, 3, 3, 5853, false, 37034, 17, 0.44),
                new PlannedHeal(148.10, 4, 4, 11136, false, 1000116, 17, 0.53),
                new PlannedHeal(148.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(148.15, 3, 7, 5578, false, 37034, 17, 0.58),
                new PlannedHeal(148.28, 3, 5, 5637, false, 37034, 17, 0.71),
                new PlannedHeal(148.41, 3, 4, 5627, false, 37034, 17, 0.84),
                new PlannedHeal(148.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(148.55, 3, 0, 9002, false, 37034, 17, 0.98),
                new PlannedHeal(148.68, 3, 2, 5611, false, 37034, 17, 1.11),
                new PlannedHeal(148.82, 3, 6, 5761, false, 37034, 18, -1.20),
                new PlannedHeal(149.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(149.39, 5, 5, 1628, true, 1302),
                new PlannedHeal(149.88, 3, 0, 15709, true, 1002604),
                new PlannedHeal(150.19, 1, 1, 2331, true, 1302),
                new PlannedHeal(150.24, 1, 1, 12837, true, 1002676),
                new PlannedHeal(150.24, 2, 1, 12168, true, 1003880),
                new PlannedHeal(150.24, 2, 6, 10276, true, 1003880),
                new PlannedHeal(150.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(150.28, 2, 5, 10424, true, 1003880),
                new PlannedHeal(150.33, 2, 3, 12187, true, 1003880),
                new PlannedHeal(150.33, 3, 3, 6830, true, 1002938),
                new PlannedHeal(150.37, 2, 2, 15604, true, 1003880),
                new PlannedHeal(150.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(150.60, 1, 1, 19990, false, 25749, 18, 0.58),
                new PlannedHeal(150.68, 2, 4, 12308, true, 1003880),
                new PlannedHeal(150.68, 3, 4, 6898, true, 1002938),
                new PlannedHeal(150.73, 2, 0, 16873, true, 1003880),
                new PlannedHeal(150.77, 2, 7, 14151, true, 1003880),
                new PlannedHeal(150.77, 3, 7, 7931, true, 1002938),
                new PlannedHeal(151.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(152.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(152.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(153.09, 1, 1, 19531, false, 25750, 19, -0.85),
                new PlannedHeal(153.22, 1, 1, 15600, true, 1002676),
                new PlannedHeal(153.22, 2, 1, 14788, true, 1003880),
                new PlannedHeal(153.22, 2, 6, 12292, true, 1003880),
                new PlannedHeal(153.22, 3, 1, 8426, true, 1002938),
                new PlannedHeal(153.22, 3, 6, 6890, true, 1002938),
                new PlannedHeal(153.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(153.27, 2, 5, 14393, true, 1003880),
                new PlannedHeal(153.27, 3, 5, 8066, true, 1002938),
                new PlannedHeal(153.31, 2, 3, 13877, true, 1003880),
                new PlannedHeal(153.31, 3, 3, 7777, true, 1002938),
                new PlannedHeal(153.36, 2, 2, 13842, true, 1003880),
                new PlannedHeal(153.36, 3, 2, 7758, true, 1002938),
                new PlannedHeal(153.67, 2, 4, 9843, true, 1003880),
                new PlannedHeal(153.67, 3, 4, 5516, true, 1002938),
                new PlannedHeal(153.71, 2, 0, 10287, true, 1003880),
                new PlannedHeal(153.71, 3, 0, 5765, true, 1002938),
                new PlannedHeal(153.76, 2, 7, 14299, true, 1003880),
                new PlannedHeal(153.76, 3, 7, 8014, true, 1002938),
                new PlannedHeal(153.85, 3, 3, 5757, false, 37034, 19, -0.09),
                new PlannedHeal(153.98, 3, 7, 5760, false, 37034, 19, 0.04),
                new PlannedHeal(154.11, 3, 4, 9281, false, 37034, 19, 0.18),
                new PlannedHeal(154.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(154.25, 3, 5, 5582, false, 37034, 19, 0.31),
                new PlannedHeal(154.38, 3, 0, 9171, false, 37034, 19, 0.44),
                new PlannedHeal(154.51, 2, 2, 1451, true, 1302),
                new PlannedHeal(154.51, 3, 6, 9308, false, 37034, 19, 0.58),
                new PlannedHeal(154.65, 3, 2, 9248, false, 37034, 19, 0.71),
                new PlannedHeal(154.78, 3, 1, 6656, false, 37034, 19, 0.85),
                new PlannedHeal(155.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(155.27, 2, 2, 23675, false, 3571, 19, 1.34),
                new PlannedHeal(155.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(155.41, 2, 6, 23349, false, 3571, 19, 1.47),
                new PlannedHeal(155.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(155.54, 2, 0, 22963, false, 3571, 19, 1.60),
                new PlannedHeal(155.94, 2, 3, 23369, false, 3571, 19, 2.01),
                new PlannedHeal(156.07, 2, 5, 22533, false, 3571),
                new PlannedHeal(156.21, 1, 1, 11975, true, 1002676),
                new PlannedHeal(156.21, 2, 1, 11351, true, 1003880),
                new PlannedHeal(156.21, 2, 4, 36638, false, 3571),
                new PlannedHeal(156.21, 2, 6, 10150, true, 1003880),
                new PlannedHeal(156.21, 3, 0, 10016, true, 1002604),
                new PlannedHeal(156.21, 3, 1, 6467, true, 1002938),
                new PlannedHeal(156.21, 3, 6, 5688, true, 1002938),
                new PlannedHeal(156.30, 2, 3, 9794, true, 1003880),
                new PlannedHeal(156.30, 2, 5, 10622, true, 1003880),
                new PlannedHeal(156.30, 3, 3, 5489, true, 1002938),
                new PlannedHeal(156.30, 3, 5, 5952, true, 1002938),
                new PlannedHeal(156.34, 2, 7, 23144, false, 3571),
                new PlannedHeal(156.34, 2, 2, 10175, true, 1003880),
                new PlannedHeal(156.34, 3, 2, 5703, true, 1002938),
                new PlannedHeal(156.65, 2, 4, 10273, true, 1003880),
                new PlannedHeal(156.65, 3, 4, 5758, true, 1002938),
                new PlannedHeal(156.70, 2, 0, 10291, true, 1003880),
                new PlannedHeal(156.70, 3, 0, 5767, true, 1002938),
                new PlannedHeal(156.74, 2, 7, 10003, true, 1003880),
                new PlannedHeal(156.74, 3, 7, 5607, true, 1002938),
                new PlannedHeal(157.01, 0, 0, 22690, false, 3643),
                new PlannedHeal(158.57, 1, 1, 27801, false, 3540, 20, -0.76),
                new PlannedHeal(158.57, 2, 2, 11678, true, 1001219),
                new PlannedHeal(158.70, 1, 5, 16838, false, 3540, 20, -0.62),
                new PlannedHeal(158.70, 2, 6, 11242, true, 1001219),
                new PlannedHeal(158.83, 1, 6, 27031, false, 3540, 20, -0.49),
                new PlannedHeal(158.83, 2, 0, 11553, true, 1001219),
                new PlannedHeal(158.83, 2, 2, 22520, false, 16534, 20, -0.49),
                new PlannedHeal(158.97, 1, 2, 17051, false, 3540, 20, -0.36),
                new PlannedHeal(158.97, 2, 3, 12126, true, 1001219),
                new PlannedHeal(159.01, 3, 3, 5691, false, 37034, 20, -0.31),
                new PlannedHeal(159.10, 1, 0, 17423, false, 3540, 20, -0.22),
                new PlannedHeal(159.10, 2, 4, 22596, false, 16534, 20, -0.22),
                new PlannedHeal(159.10, 2, 4, 11857, true, 1001219),
                new PlannedHeal(159.14, 3, 4, 5798, false, 37034, 20, -0.18),
                new PlannedHeal(159.24, 1, 3, 27319, false, 3540, 20, -0.09),
                new PlannedHeal(159.24, 2, 1, 11405, true, 1003880),
                new PlannedHeal(159.24, 2, 6, 10036, true, 1003880),
                new PlannedHeal(159.24, 2, 7, 11981, true, 1001219),
                new PlannedHeal(159.24, 3, 1, 6498, true, 1002938),
                new PlannedHeal(159.24, 3, 6, 5624, true, 1002938),
                new PlannedHeal(159.28, 2, 5, 13944, true, 1003880),
                new PlannedHeal(159.28, 3, 5, 7815, true, 1002938),
                new PlannedHeal(159.28, 3, 7, 5555, false, 37034, 20, -0.04),
                new PlannedHeal(159.32, 2, 3, 10114, true, 1003880),
                new PlannedHeal(159.32, 3, 3, 5669, true, 1002938),
                new PlannedHeal(159.37, 1, 4, 27510, false, 3540, 20, 0.04),
                new PlannedHeal(159.37, 2, 2, 10141, true, 1003880),
                new PlannedHeal(159.37, 2, 5, 23587, false, 16534, 20, 0.05),
                new PlannedHeal(159.37, 2, 5, 11630, true, 1001219),
                new PlannedHeal(159.37, 3, 2, 5683, true, 1002938),
                new PlannedHeal(159.41, 3, 2, 5609, false, 37034, 20, 0.09),
                new PlannedHeal(159.50, 1, 7, 16853, false, 3540, 20, 0.18),
                new PlannedHeal(159.50, 2, 1, 22818, false, 16534, 20, 0.18),
                new PlannedHeal(159.50, 2, 1, 13437, true, 1001219),
                new PlannedHeal(159.55, 3, 6, 5732, false, 37034, 20, 0.22),
                new PlannedHeal(159.68, 2, 4, 10455, true, 1003880),
                new PlannedHeal(159.68, 3, 0, 5798, false, 37034, 20, 0.36),
                new PlannedHeal(159.68, 3, 4, 5860, true, 1002938),
                new PlannedHeal(159.72, 2, 0, 10514, true, 1003880),
                new PlannedHeal(159.72, 3, 0, 5892, true, 1002938),
                new PlannedHeal(159.77, 2, 7, 10384, true, 1003880),
                new PlannedHeal(159.77, 3, 7, 5820, true, 1002938),
                new PlannedHeal(159.81, 3, 5, 5685, false, 37034, 20, 0.49),
                new PlannedHeal(159.95, 3, 1, 5695, false, 37034, 20, 0.62),
                new PlannedHeal(160.13, 7, 7, 1466, true, 1302),
                new PlannedHeal(160.53, 2, 2, 1451, true, 1302),
                new PlannedHeal(161.15, 3, 3, 1436, true, 1302),
                new PlannedHeal(161.24, 3, 0, 9988, true, 1002604),
                new PlannedHeal(161.33, 0, 0, 2362, true, 1302),
                new PlannedHeal(161.42, 5, 5, 1628, true, 1302),
                new PlannedHeal(162.22, 3, 6, 5729, true, 1002938),
                new PlannedHeal(162.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(162.26, 3, 5, 5761, true, 1002938),
                new PlannedHeal(162.31, 3, 3, 5934, true, 1002938),
                new PlannedHeal(162.35, 3, 2, 5636, true, 1002938),
                new PlannedHeal(162.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(162.66, 3, 4, 5810, true, 1002938),
                new PlannedHeal(162.71, 3, 0, 6007, true, 1002938),
                new PlannedHeal(162.75, 3, 7, 5809, true, 1002938),
                new PlannedHeal(162.80, 2, 2, 14386, false, 37010),
                new PlannedHeal(162.93, 2, 6, 14562, false, 37010),
                new PlannedHeal(163.07, 2, 3, 14758, false, 37010),
                new PlannedHeal(163.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(163.20, 2, 7, 14747, false, 37010),
                new PlannedHeal(163.34, 2, 4, 14140, false, 37010),
                new PlannedHeal(163.47, 2, 0, 14265, false, 37010),
                new PlannedHeal(163.51, 2, 2, 1451, true, 1302),
                new PlannedHeal(163.60, 2, 5, 22419, false, 37010),
                new PlannedHeal(163.74, 3, 0, 9645, true, 1002604),
                new PlannedHeal(164.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(164.36, 0, 0, 2362, true, 1302),
                new PlannedHeal(164.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(165.21, 2, 6, 12182, true, 1003880),
                new PlannedHeal(165.21, 3, 6, 6828, true, 1002938),
                new PlannedHeal(165.21, 6, 6, 1617, true, 1302),
                new PlannedHeal(165.30, 2, 3, 16169, true, 1003880),
                new PlannedHeal(165.30, 2, 5, 12142, true, 1003880),
                new PlannedHeal(165.30, 3, 5, 6805, true, 1002938),
                new PlannedHeal(165.34, 2, 2, 13651, true, 1003880),
                new PlannedHeal(165.34, 3, 2, 7650, true, 1002938),
                new PlannedHeal(165.48, 4, 4, 1634, true, 1302),
                new PlannedHeal(165.65, 2, 4, 9742, true, 1003880),
                new PlannedHeal(165.70, 2, 0, 10109, true, 1003880),
                new PlannedHeal(165.70, 3, 0, 5665, true, 1002938),
                new PlannedHeal(165.74, 2, 7, 16648, true, 1003880),
                new PlannedHeal(166.10, 7, 7, 1466, true, 1302),
                new PlannedHeal(166.50, 3, 3, 9267, false, 37034),
                new PlannedHeal(166.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(166.64, 3, 7, 5833, false, 37034),
                new PlannedHeal(166.77, 3, 6, 5702, false, 37034),
                new PlannedHeal(166.90, 3, 4, 9171, false, 37034),
                new PlannedHeal(167.04, 3, 2, 8971, false, 37034),
                new PlannedHeal(167.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(167.17, 3, 0, 8965, false, 37034),
                new PlannedHeal(167.30, 3, 5, 5866, false, 37034),
                new PlannedHeal(168.24, 2, 6, 9965, true, 1003880),
                new PlannedHeal(168.24, 6, 6, 1617, true, 1302),
                new PlannedHeal(168.29, 2, 5, 16849, true, 1003880),
                new PlannedHeal(168.33, 2, 3, 10461, true, 1003880),
                new PlannedHeal(168.38, 2, 2, 15869, true, 1003880),
                new PlannedHeal(168.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(168.69, 2, 4, 16469, true, 1003880),
                new PlannedHeal(168.73, 2, 0, 10248, true, 1003880),
                new PlannedHeal(168.77, 2, 7, 10240, true, 1003880),
                new PlannedHeal(169.09, 3, 0, 9978, true, 1002604),
                new PlannedHeal(170.11, 3, 3, 1436, true, 1302),
                new PlannedHeal(171.23, 2, 6, 10180, true, 1003880),
                new PlannedHeal(171.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(171.27, 2, 5, 10184, true, 1003880),
                new PlannedHeal(171.32, 2, 3, 9978, true, 1003880),
                new PlannedHeal(171.36, 2, 2, 9676, true, 1003880),
                new PlannedHeal(171.58, 3, 0, 9954, true, 1002604),
                new PlannedHeal(171.67, 2, 4, 10628, true, 1003880),
                new PlannedHeal(171.72, 2, 0, 10504, true, 1003880),
                new PlannedHeal(171.76, 2, 7, 9773, true, 1003880),
                new PlannedHeal(172.52, 2, 2, 1451, true, 1302),
                new PlannedHeal(173.14, 3, 3, 1436, true, 1302),
                new PlannedHeal(173.37, 0, 0, 2362, true, 1302),
                new PlannedHeal(173.41, 5, 5, 1628, true, 1302),
                new PlannedHeal(174.08, 3, 0, 9878, true, 1002604),
                new PlannedHeal(174.22, 2, 6, 15432, true, 1003880),
                new PlannedHeal(174.22, 5, 6, 3312, true, 1002598),
                new PlannedHeal(174.22, 6, 6, 1617, true, 1302),
                new PlannedHeal(174.26, 2, 5, 10435, true, 1003880),
                new PlannedHeal(174.26, 5, 5, 2240, true, 1002598),
                new PlannedHeal(174.31, 2, 3, 14973, true, 1003880),
                new PlannedHeal(174.31, 5, 3, 3214, true, 1002598),
                new PlannedHeal(174.35, 2, 2, 9877, true, 1003880),
                new PlannedHeal(174.35, 5, 2, 2120, true, 1002598),
                new PlannedHeal(174.49, 4, 4, 1634, true, 1302),
                new PlannedHeal(174.66, 2, 4, 9753, true, 1003880),
                new PlannedHeal(174.66, 5, 4, 2094, true, 1002598),
                new PlannedHeal(174.71, 2, 0, 9706, true, 1003880),
                new PlannedHeal(174.71, 5, 0, 2083, true, 1002598),
                new PlannedHeal(174.75, 2, 7, 10307, true, 1003880),
                new PlannedHeal(174.75, 5, 7, 2213, true, 1002598),
                new PlannedHeal(175.11, 7, 7, 1466, true, 1302),
                new PlannedHeal(175.55, 2, 2, 1451, true, 1302),
                new PlannedHeal(175.73, 2, 2, 14759, false, 37010),
                new PlannedHeal(175.87, 2, 6, 14731, false, 37010),
                new PlannedHeal(176.00, 2, 3, 14657, false, 37010),
                new PlannedHeal(176.13, 2, 4, 23085, false, 37010),
                new PlannedHeal(176.13, 3, 3, 1436, true, 1302),
                new PlannedHeal(176.26, 2, 7, 22378, false, 37010),
                new PlannedHeal(176.35, 0, 0, 2362, true, 1302),
                new PlannedHeal(176.40, 2, 5, 14827, false, 37010),
                new PlannedHeal(176.40, 5, 5, 1628, true, 1302),
                new PlannedHeal(176.53, 2, 0, 23662, false, 37010),
                new PlannedHeal(177.20, 2, 6, 10583, true, 1003880),
                new PlannedHeal(177.20, 5, 6, 2272, true, 1002598),
                new PlannedHeal(177.25, 6, 6, 1617, true, 1302),
                new PlannedHeal(177.29, 2, 5, 10525, true, 1003880),
                new PlannedHeal(177.29, 5, 5, 2259, true, 1002598),
                new PlannedHeal(177.33, 2, 3, 10254, true, 1003880),
                new PlannedHeal(177.33, 5, 3, 2201, true, 1002598),
                new PlannedHeal(177.38, 2, 2, 15097, true, 1003880),
                new PlannedHeal(177.38, 5, 2, 3241, true, 1002598),
                new PlannedHeal(177.47, 4, 4, 1634, true, 1302),
                new PlannedHeal(177.65, 2, 4, 9983, true, 1003880),
                new PlannedHeal(177.65, 5, 4, 2143, true, 1002598),
                new PlannedHeal(177.69, 3, 3, 17633, false, 24286),
                new PlannedHeal(177.74, 2, 0, 9864, true, 1003880),
                new PlannedHeal(177.74, 5, 0, 2118, true, 1002598),
                new PlannedHeal(177.78, 2, 7, 10384, true, 1003880),
                new PlannedHeal(177.78, 5, 7, 2229, true, 1002598),
                new PlannedHeal(177.82, 3, 4, 17620, false, 24286),
                new PlannedHeal(177.96, 3, 2, 26829, false, 24286),
                new PlannedHeal(178.09, 3, 1, 17182, false, 24286),
                new PlannedHeal(178.14, 1, 1, 2331, true, 1302),
                new PlannedHeal(178.14, 7, 7, 1466, true, 1302),
                new PlannedHeal(178.36, 3, 6, 27201, false, 24286),
                new PlannedHeal(178.40, 2, 2, 36209, false, 124),
                new PlannedHeal(178.49, 3, 5, 16777, false, 24286),
                new PlannedHeal(178.54, 2, 3, 36287, false, 124),
                new PlannedHeal(178.63, 3, 7, 16875, false, 24286),
                new PlannedHeal(178.67, 2, 1, 37235, false, 124),
                new PlannedHeal(178.94, 2, 4, 37109, false, 124),
                new PlannedHeal(179.07, 2, 5, 22957, false, 124),
                new PlannedHeal(179.21, 2, 6, 23637, false, 124),
                new PlannedHeal(179.34, 2, 7, 22502, false, 124),
                new PlannedHeal(179.38, 5, 5, 1628, true, 1302),
                new PlannedHeal(180.23, 2, 6, 10529, true, 1003880),
                new PlannedHeal(180.23, 5, 6, 2260, true, 1002598),
                new PlannedHeal(180.23, 6, 6, 1617, true, 1302),
                new PlannedHeal(180.28, 2, 5, 9857, true, 1003880),
                new PlannedHeal(180.28, 5, 5, 2116, true, 1002598),
                new PlannedHeal(180.32, 2, 3, 9873, true, 1003880),
                new PlannedHeal(180.32, 5, 3, 2119, true, 1002598),
                new PlannedHeal(180.37, 2, 2, 9761, true, 1003880),
                new PlannedHeal(180.37, 5, 2, 2095, true, 1002598),
                new PlannedHeal(180.46, 4, 4, 1634, true, 1302),
                new PlannedHeal(180.68, 2, 4, 15216, true, 1003880),
                new PlannedHeal(180.68, 5, 4, 3267, true, 1002598),
                new PlannedHeal(180.72, 2, 0, 10530, true, 1003880),
                new PlannedHeal(180.72, 5, 0, 2260, true, 1002598),
                new PlannedHeal(180.77, 2, 7, 15472, true, 1003880),
                new PlannedHeal(180.77, 5, 7, 3321, true, 1002598),
                new PlannedHeal(181.12, 1, 1, 2331, true, 1302),
                new PlannedHeal(181.12, 7, 7, 1466, true, 1302),
            });

        /// <summary>
        /// P4（冰巫女與暗之巫女）：零點＝冰巫女可以選中；到 P5 零點（那一場 248.53 秒）。
        /// 普攻 40177、40178；出招 21 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝首領（17833）、−2＝暗之巫女（17835）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P4 = new IncomingPhase(4, 2.02, // 出招間隔（秒）
            new uint[] { 40177, 40178 }, // 普攻：普攻（P4）、普攻（P4 巨龍）
            new double[] { 24.42, 33.82, 45.01, 48.31, 52.94, 56.59, 59.84, 63.18, 70.53, 80.70, 95.36, 101.41, 108.28, 113.27, 127.26, 132.96, 138.35, 142.85, 153.01, 160.18, 163.17 },
            new PlannedStatus[]
            {
                new PlannedStatus(19.70, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(19.84, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(19.97, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(20.10, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(20.24, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(20.37, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(20.50, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(20.64, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(20.82, 3, 0, 2609, 30.0f, 0, 21193), // H2 → MT 均衡預後
                new PlannedStatus(20.82, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(20.82, 3, 2, 2609, 30.0f, 0, 20113), // H2 → H1 均衡預後
                new PlannedStatus(20.82, 3, 3, 2609, 30.0f, 0, 21124), // H2 → H2 均衡預後
                new PlannedStatus(20.82, 3, 4, 2609, 30.0f, 0, 20286), // H2 → D1 均衡預後
                new PlannedStatus(20.82, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(20.82, 3, 6, 2609, 30.0f, 0, 20214), // H2 → D3 均衡預後
                new PlannedStatus(20.82, 3, 7, 2609, 30.0f, 0, 20980), // H2 → D4 均衡預後
                new PlannedStatus(22.73, 0, 0, 1191, 20.0f, 0, 0, 1, -1.69), // MT → MT 鐵壁
                new PlannedStatus(25.80, 5, -1, 1195, 15.0f, 0, 0, 1, 1.38), // D2 → 首領 牽制
                new PlannedStatus(29.32, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(29.32, 3, 0, 3365, 30.0f, 0, 21381), // H2 → MT 狀態 3365
                new PlannedStatus(29.32, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(29.32, 3, 1, 3365, 30.0f, 0, 30004), // H2 → ST 狀態 3365
                new PlannedStatus(29.32, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(29.32, 3, 2, 3365, 30.0f, 0, 29560), // H2 → H1 狀態 3365
                new PlannedStatus(29.32, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(29.32, 3, 3, 3365, 30.0f, 0, 18774), // H2 → H2 狀態 3365
                new PlannedStatus(29.32, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(29.32, 3, 4, 3365, 30.0f, 0, 18887), // H2 → D1 狀態 3365
                new PlannedStatus(29.32, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(29.32, 3, 5, 3365, 30.0f, 0, 19153), // H2 → D2 狀態 3365
                new PlannedStatus(29.32, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(29.32, 3, 6, 3365, 30.0f, 0, 18929), // H2 → D3 狀態 3365
                new PlannedStatus(29.32, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(29.32, 3, 7, 3365, 30.0f, 0, 19200), // H2 → D4 狀態 3365
                new PlannedStatus(30.75, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(30.88, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(31.02, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(31.06, 3, 0, 2609, 30.0f, 0, 25772), // H2 → MT 均衡預後
                new PlannedStatus(31.06, 3, 1, 2609, 30.0f, 0, 23133), // H2 → ST 均衡預後
                new PlannedStatus(31.06, 3, 2, 2609, 30.0f, 0, 22975), // H2 → H1 均衡預後
                new PlannedStatus(31.06, 3, 3, 2609, 30.0f, 0, 22478), // H2 → H2 均衡預後
                new PlannedStatus(31.06, 3, 4, 2609, 30.0f, 0, 22363), // H2 → D1 均衡預後
                new PlannedStatus(31.06, 3, 5, 2609, 30.0f, 0, 23151), // H2 → D2 均衡預後
                new PlannedStatus(31.06, 3, 6, 2609, 30.0f, 0, 35449), // H2 → D3 均衡預後
                new PlannedStatus(31.06, 3, 7, 2609, 30.0f, 0, 22928), // H2 → D4 均衡預後
                new PlannedStatus(31.15, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(31.28, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(31.42, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(31.46, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(31.55, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(31.59, 0, -2, 1193, 15.0f, 0), // MT → 暗之巫女 雪仇
                new PlannedStatus(31.68, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(40.29, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(40.29, 3, 1, 2609, 30.0f, 0, 26935), // H2 → ST 均衡預後
                new PlannedStatus(40.29, 3, 2, 2609, 30.0f, 0, 27572), // H2 → H1 均衡預後
                new PlannedStatus(40.29, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(40.29, 3, 4, 2609, 30.0f, 0, 43520), // H2 → D1 均衡預後
                new PlannedStatus(40.29, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(40.29, 3, 6, 2609, 30.0f, 0, 28108), // H2 → D3 均衡預後
                new PlannedStatus(40.29, 3, 7, 2609, 30.0f, 0, 28108), // H2 → D4 均衡預後
                new PlannedStatus(43.32, 2, 2, 1219, 10.0f, 0, 0, 3, -1.69), // H1 → H1 全大赦（告解）
                new PlannedStatus(43.45, 2, 1, 1219, 10.0f, 0, 0, 3, -1.56), // H1 → ST 全大赦（告解）
                new PlannedStatus(43.58, 2, 4, 1219, 10.0f, 0, 0, 3, -1.42), // H1 → D1 全大赦（告解）
                new PlannedStatus(43.58, 5, 5, 2597, 5.0f, 0, 16286, 3, -1.42), // D2 → D2 神秘紋
                new PlannedStatus(43.72, 2, 0, 1219, 10.0f, 0, 0, 3, -1.29), // H1 → MT 全大赦（告解）
                new PlannedStatus(43.85, 2, 7, 1219, 10.0f, 0, 0, 3, -1.16), // H1 → D4 全大赦（告解）
                new PlannedStatus(43.98, 2, 3, 1219, 10.0f, 0, 0, 3, -1.02), // H1 → H2 全大赦（告解）
                new PlannedStatus(44.12, 2, 5, 1219, 10.0f, 0, 0, 3, -0.89), // H1 → D2 全大赦（告解）
                new PlannedStatus(44.25, 2, 6, 1219, 10.0f, 0, 0, 3, -0.76), // H1 → D3 全大赦（告解）
                new PlannedStatus(50.85, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(50.98, 3, 0, 2618, 15.0f, 0, 0, 5, -1.96), // H2 → MT 堅角清汁
                new PlannedStatus(51.11, 3, 4, 2618, 15.0f, 0, 0, 5, -1.83), // H2 → D1 堅角清汁
                new PlannedStatus(51.25, 3, 2, 2618, 15.0f, 0, 0, 5, -1.69), // H2 → H1 堅角清汁
                new PlannedStatus(51.38, 3, 7, 2618, 15.0f, 0, 0, 5, -1.56), // H2 → D4 堅角清汁
                new PlannedStatus(51.51, 3, 1, 2618, 15.0f, 0, 0, 5, -1.43), // H2 → ST 堅角清汁
                new PlannedStatus(51.64, 3, 5, 2618, 15.0f, 0, 0, 5, -1.29), // H2 → D2 堅角清汁
                new PlannedStatus(51.78, 3, 6, 2618, 15.0f, 0, 0, 5, -1.16), // H2 → D3 堅角清汁
                new PlannedStatus(53.30, 3, 0, 2609, 30.0f, 0, 24840, 5, 0.36), // H2 → MT 均衡預後
                new PlannedStatus(53.30, 3, 1, 2609, 30.0f, 0, 0, 5, 0.36), // H2 → ST 均衡預後
                new PlannedStatus(53.30, 3, 2, 2609, 30.0f, 0, 40996, 5, 0.36), // H2 → H1 均衡預後
                new PlannedStatus(53.30, 3, 3, 2609, 30.0f, 0, 25030, 5, 0.36), // H2 → H2 均衡預後
                new PlannedStatus(53.30, 3, 4, 2609, 30.0f, 0, 39812, 5, 0.36), // H2 → D1 均衡預後
                new PlannedStatus(53.30, 3, 5, 2609, 30.0f, 0, 24465, 5, 0.36), // H2 → D2 均衡預後
                new PlannedStatus(53.30, 3, 6, 2609, 30.0f, 0, 25408, 5, 0.36), // H2 → D3 均衡預後
                new PlannedStatus(53.30, 3, 7, 2609, 30.0f, 0, 24346, 5, 0.36), // H2 → D4 均衡預後
                new PlannedStatus(54.41, 0, 0, 810, 6.6f, 0, 0, 5, 1.47), // MT → MT 行屍走肉
                new PlannedStatus(61.00, 0, 0, 811, 1.0f, 0, 0, 7, 1.16), // MT → MT 死而不僵
                new PlannedStatus(62.02, 0, 0, 3255, 9.0f, 0, 0, 8, -1.16), // MT → MT 出死入生
                new PlannedStatus(65.77, 3, 0, 2609, 30.0f, 0, 31226), // H2 → MT 均衡預後
                new PlannedStatus(65.77, 3, 1, 2609, 30.0f, 0, 30024), // H2 → ST 均衡預後
                new PlannedStatus(65.77, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(65.77, 3, 3, 2609, 30.0f, 0, 31762), // H2 → H2 均衡預後
                new PlannedStatus(65.77, 3, 4, 2609, 30.0f, 0, 31226), // H2 → D1 均衡預後
                new PlannedStatus(65.77, 3, 5, 2609, 30.0f, 0, 31071), // H2 → D2 均衡預後
                new PlannedStatus(65.77, 3, 6, 2609, 30.0f, 0, 30729), // H2 → D3 均衡預後
                new PlannedStatus(65.77, 3, 7, 2609, 30.0f, 0, 30780), // H2 → D4 均衡預後
                new PlannedStatus(67.24, 1, 0, 1174, 8.0f, 0), // ST → MT 干預
                new PlannedStatus(67.24, 1, 0, 2675, 4.0f, 0), // ST → MT 騎士的堅守
                new PlannedStatus(67.42, 0, 0, 3835, 15.0f, 0), // MT → MT 暗影衛
                new PlannedStatus(68.13, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(68.93, 3, 0, 2643, 15.0f, 0, 0, 9, -1.60), // H2 → MT 狀態 2643
                new PlannedStatus(68.93, 3, 5, 2643, 15.0f, 0, 60780, 9, -1.60), // H2 → D2 狀態 2643
                new PlannedStatus(69.11, 3, 7, 2643, 14.8f, 0, 60780, 9, -1.42), // H2 → D4 狀態 2643
                new PlannedStatus(69.42, 3, 1, 2643, 14.5f, 0, 60780, 9, -1.11), // H2 → ST 狀態 2643
                new PlannedStatus(69.56, 3, 3, 2643, 15.0f, 0, 60780, 9, -0.98), // H2 → H2 狀態 2643
                new PlannedStatus(69.82, 3, 6, 2643, 15.0f, 0, 60780, 9, -0.71), // H2 → D3 狀態 2643
                new PlannedStatus(69.96, 3, 2, 2643, 15.0f, 0, 60780, 9, -0.58), // H2 → H1 狀態 2643
                new PlannedStatus(70.13, 0, 0, 2682, 10.0f, 0, 0, 9, -0.40), // MT → MT 獻奉
                new PlannedStatus(70.22, 3, 4, 2643, 15.0f, 0, 60780, 9, -0.31), // H2 → D1 狀態 2643
                new PlannedStatus(70.71, 0, 0, 1178, 7.0f, 0, 59073, 9, 0.18), // MT → MT 至黑之夜
                new PlannedStatus(73.16, 2, 0, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → MT 節制
                new PlannedStatus(73.16, 2, 1, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → ST 節制
                new PlannedStatus(73.16, 2, 2, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → H1 節制
                new PlannedStatus(73.16, 2, 3, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → H2 節制
                new PlannedStatus(73.16, 2, 4, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → D1 節制
                new PlannedStatus(73.16, 2, 5, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → D2 節制
                new PlannedStatus(73.16, 2, 6, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → D3 節制
                new PlannedStatus(73.16, 2, 7, 1873, 4.0f, 0, 0, 9, 2.63), // H1 → D4 節制
                new PlannedStatus(74.10, 5, 5, 2597, 5.0f, 0, 0, 9, 3.56), // D2 → D2 神秘紋
                new PlannedStatus(75.79, 3, 0, 2609, 30.0f, 0, 20703), // H2 → MT 均衡預後
                new PlannedStatus(75.79, 3, 1, 2609, 30.0f, 0, 20721), // H2 → ST 均衡預後
                new PlannedStatus(75.79, 3, 2, 2609, 30.0f, 0, 20725), // H2 → H1 均衡預後
                new PlannedStatus(75.79, 3, 3, 2609, 30.0f, 0, 32292), // H2 → H2 均衡預後
                new PlannedStatus(75.79, 3, 4, 2609, 30.0f, 0, 20246), // H2 → D1 均衡預後
                new PlannedStatus(75.79, 3, 5, 2609, 30.0f, 0, 20012), // H2 → D2 均衡預後
                new PlannedStatus(75.79, 3, 6, 2609, 30.0f, 0, 20473), // H2 → D3 均衡預後
                new PlannedStatus(75.79, 3, 7, 2609, 30.0f, 0, 32277), // H2 → D4 均衡預後
                new PlannedStatus(77.18, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(77.18, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(77.18, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(77.18, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(77.18, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(77.18, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(77.18, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(77.18, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(80.21, 2, 0, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → MT 節制
                new PlannedStatus(80.21, 2, 1, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → ST 節制
                new PlannedStatus(80.21, 2, 2, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → H1 節制
                new PlannedStatus(80.21, 2, 3, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → H2 節制
                new PlannedStatus(80.21, 2, 4, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → D1 節制
                new PlannedStatus(80.21, 2, 5, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → D2 節制
                new PlannedStatus(80.21, 2, 6, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → D3 節制
                new PlannedStatus(80.21, 2, 7, 1873, 3.0f, 0, 0, 10, -0.49), // H1 → D4 節制
                new PlannedStatus(83.19, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(83.19, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(83.19, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(83.19, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(83.19, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(83.19, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(83.19, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(83.19, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(86.18, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(86.18, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(86.18, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(86.18, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(86.18, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(86.18, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(86.18, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(86.18, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(87.16, 7, -2, 1203, 15.0f, 0), // D4 → 暗之巫女 昏亂
                new PlannedStatus(87.87, 1, -2, 1193, 15.0f, 0), // ST → 暗之巫女 雪仇
                new PlannedStatus(88.00, 1, -1, 1193, 15.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(88.13, 4, -2, 1195, 15.0f, 0), // D1 → 暗之巫女 牽制
                new PlannedStatus(89.21, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(89.21, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(89.21, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(89.21, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(89.21, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(89.21, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(89.21, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(89.21, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(92.06, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(92.19, 2, 0, 1873, 5.0f, 0), // H1 → MT 節制
                new PlannedStatus(92.19, 2, 1, 1873, 5.0f, 0), // H1 → ST 節制
                new PlannedStatus(92.19, 2, 2, 1873, 5.0f, 0), // H1 → H1 節制
                new PlannedStatus(92.19, 2, 3, 1873, 5.0f, 0), // H1 → H2 節制
                new PlannedStatus(92.19, 2, 4, 1873, 5.0f, 0), // H1 → D1 節制
                new PlannedStatus(92.19, 2, 5, 1873, 5.0f, 0), // H1 → D2 節制
                new PlannedStatus(92.19, 2, 6, 1873, 5.0f, 0), // H1 → D3 節制
                new PlannedStatus(92.19, 2, 7, 1873, 5.0f, 0), // H1 → D4 節制
                new PlannedStatus(92.19, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(92.32, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(92.46, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(92.59, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(92.72, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(92.86, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(92.99, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(93.44, 3, 0, 2609, 30.0f, 0, 21182, 11, -1.92), // H2 → MT 均衡預後
                new PlannedStatus(93.44, 3, 1, 2609, 30.0f, 0, 21106, 11, -1.92), // H2 → ST 均衡預後
                new PlannedStatus(93.44, 3, 2, 2609, 30.0f, 0, 20822, 11, -1.92), // H2 → H1 均衡預後
                new PlannedStatus(93.44, 3, 3, 2609, 30.0f, 0, 20037, 11, -1.92), // H2 → H2 均衡預後
                new PlannedStatus(93.44, 3, 4, 2609, 30.0f, 0, 20322, 11, -1.92), // H2 → D1 均衡預後
                new PlannedStatus(93.44, 3, 5, 2609, 30.0f, 0, 21182, 11, -1.92), // H2 → D2 均衡預後
                new PlannedStatus(93.44, 3, 6, 2609, 30.0f, 0, 33066, 11, -1.92), // H2 → D3 均衡預後
                new PlannedStatus(93.44, 3, 7, 2609, 30.0f, 0, 20397, 11, -1.92), // H2 → D4 均衡預後
                new PlannedStatus(99.14, 2, 0, 3903, 10.0f, 0, 26977), // H1 → MT 狀態 3903
                new PlannedStatus(99.14, 2, 1, 3903, 10.0f, 0, 26977), // H1 → ST 狀態 3903
                new PlannedStatus(99.14, 2, 2, 3903, 10.0f, 0, 26977), // H1 → H1 狀態 3903
                new PlannedStatus(99.14, 2, 3, 3903, 10.0f, 0, 26977), // H1 → H2 狀態 3903
                new PlannedStatus(99.14, 2, 4, 3903, 10.0f, 0, 26977), // H1 → D1 狀態 3903
                new PlannedStatus(99.14, 2, 5, 3903, 10.0f, 0, 26977), // H1 → D2 狀態 3903
                new PlannedStatus(99.14, 2, 6, 3903, 10.0f, 0, 26977), // H1 → D3 狀態 3903
                new PlannedStatus(99.14, 2, 7, 3903, 10.0f, 0, 26977), // H1 → D4 狀態 3903
                new PlannedStatus(99.14, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(99.14, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(99.14, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(99.14, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(99.14, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(99.14, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(99.14, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(99.14, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(100.65, 6, 6, 1951, 15.0f, 0, 0, 12, -0.76), // D3 → D3 策動
                new PlannedStatus(100.79, 6, 0, 1951, 15.0f, 0, 0, 12, -0.62), // D3 → MT 策動
                new PlannedStatus(100.92, 6, 7, 1951, 15.0f, 0, 0, 12, -0.49), // D3 → D4 策動
                new PlannedStatus(101.05, 6, 2, 1951, 15.0f, 0, 0, 12, -0.36), // D3 → H1 策動
                new PlannedStatus(101.19, 6, 3, 1951, 15.0f, 0, 0, 12, -0.22), // D3 → H2 策動
                new PlannedStatus(101.32, 6, 4, 1951, 15.0f, 0, 0, 12, -0.09), // D3 → D1 策動
                new PlannedStatus(101.46, 6, 5, 1951, 15.0f, 0, 0, 12, 0.04), // D3 → D2 策動
                new PlannedStatus(101.59, 6, 1, 1951, 15.0f, 0, 0, 12, 0.18), // D3 → ST 策動
                new PlannedStatus(102.31, 3, 0, 2609, 30.0f, 0, 22316, 12, 0.89), // H2 → MT 均衡預後
                new PlannedStatus(102.31, 3, 1, 2609, 30.0f, 0, 0, 12, 0.89), // H2 → ST 均衡預後
                new PlannedStatus(102.31, 3, 2, 2609, 30.0f, 0, 23054, 12, 0.89), // H2 → H1 均衡預後
                new PlannedStatus(102.31, 3, 3, 2609, 30.0f, 0, 23259, 12, 0.89), // H2 → H2 均衡預後
                new PlannedStatus(102.31, 3, 4, 2609, 30.0f, 0, 23310, 12, 0.89), // H2 → D1 均衡預後
                new PlannedStatus(102.31, 3, 5, 2609, 30.0f, 0, 22492, 12, 0.89), // H2 → D2 均衡預後
                new PlannedStatus(102.31, 3, 6, 2609, 30.0f, 0, 22716, 12, 0.89), // H2 → D3 均衡預後
                new PlannedStatus(102.31, 3, 7, 2609, 30.0f, 0, 22960, 12, 0.89), // H2 → D4 均衡預後
                new PlannedStatus(105.33, 5, 5, 2597, 5.0f, 0), // D2 → D2 神秘紋
                new PlannedStatus(112.78, 3, 0, 2609, 30.0f, 0, 35866, 14, -0.49), // H2 → MT 均衡預後
                new PlannedStatus(112.78, 3, 1, 2609, 30.0f, 0, 36082, 14, -0.49), // H2 → ST 均衡預後
                new PlannedStatus(112.78, 3, 2, 2609, 30.0f, 0, 22694, 14, -0.49), // H2 → H1 均衡預後
                new PlannedStatus(112.78, 3, 3, 2609, 30.0f, 0, 22190, 14, -0.49), // H2 → H2 均衡預後
                new PlannedStatus(112.78, 3, 4, 2609, 30.0f, 0, 23256, 14, -0.49), // H2 → D1 均衡預後
                new PlannedStatus(128.86, 3, 0, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → MT 均衡預後
                new PlannedStatus(128.86, 3, 1, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → ST 均衡預後
                new PlannedStatus(128.86, 3, 2, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → H1 均衡預後
                new PlannedStatus(128.86, 3, 3, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → H2 均衡預後
                new PlannedStatus(128.86, 3, 4, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → D1 均衡預後
                new PlannedStatus(128.86, 3, 5, 2609, 30.0f, 0, 20858, 15, 1.60), // H2 → D2 均衡預後
                new PlannedStatus(128.86, 3, 6, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → D3 均衡預後
                new PlannedStatus(128.86, 3, 7, 2609, 30.0f, 0, 0, 15, 1.60), // H2 → D4 均衡預後
                new PlannedStatus(130.38, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(130.51, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(130.64, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(130.78, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(130.91, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(131.05, 3, 5, 2618, 15.0f, 0, 0, 16, -1.91), // H2 → D2 堅角清汁
                new PlannedStatus(131.18, 3, 0, 2618, 15.0f, 0, 0, 16, -1.78), // H2 → MT 堅角清汁
                new PlannedStatus(131.31, 3, 1, 2618, 15.0f, 0, 0, 16, -1.65), // H2 → ST 堅角清汁
                new PlannedStatus(131.36, 3, 0, 2609, 30.0f, 0, 0, 16, -1.60), // H2 → MT 均衡預後
                new PlannedStatus(131.36, 3, 1, 2609, 30.0f, 0, 0, 16, -1.60), // H2 → ST 均衡預後
                new PlannedStatus(131.36, 3, 4, 2609, 30.0f, 0, 0, 16, -1.60), // H2 → D1 均衡預後
                new PlannedStatus(131.36, 3, 6, 2609, 30.0f, 0, 0, 16, -1.60), // H2 → D3 均衡預後
                new PlannedStatus(131.36, 3, 7, 2609, 30.0f, 0, 0, 16, -1.60), // H2 → D4 均衡預後
                new PlannedStatus(132.38, 2, 2, 1218, 15.0f, 0, 30656, 16, -0.58), // H1 → H1 神祝禱
                new PlannedStatus(133.18, 0, 0, 1191, 20.0f, 0, 0, 16, 0.22), // MT → MT 鐵壁
                new PlannedStatus(133.85, 3, 1, 2607, 30.0f, 0, 30848, 16, 0.89), // H2 → ST 均衡診斷
                new PlannedStatus(133.85, 7, 7, 168, 20.0f, 0, 44007, 16, 0.89), // D4 → D4 魔罩
                new PlannedStatus(134.52, 0, 0, 746, 10.0f, 0, 0, 16, 1.56), // MT → MT 棄明投暗
                new PlannedStatus(134.56, 2, 0, 1218, 15.0f, 0, 35254, 16, 1.60), // H1 → MT 神祝禱
                new PlannedStatus(134.61, 1, 1, 1191, 20.0f, 0, 0, 16, 1.65), // ST → ST 鐵壁
                new PlannedStatus(134.70, 1, 0, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → MT 聖光幕簾
                new PlannedStatus(134.70, 1, 1, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → ST 聖光幕簾
                new PlannedStatus(134.70, 1, 2, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → H1 聖光幕簾
                new PlannedStatus(134.70, 1, 3, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → H2 聖光幕簾
                new PlannedStatus(134.70, 1, 4, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → D1 聖光幕簾
                new PlannedStatus(134.70, 1, 6, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → D3 聖光幕簾
                new PlannedStatus(134.70, 1, 7, 1362, 30.0f, 0, 23315, 16, 1.74), // ST → D4 聖光幕簾
                new PlannedStatus(135.41, 5, 5, 2597, 5.0f, 0), // D2 → D2 神秘紋
                new PlannedStatus(135.45, 0, 0, 2682, 10.0f, 0), // MT → MT 獻奉
                new PlannedStatus(135.45, 1, 1, 2674, 8.0f, 0), // ST → ST 聖盾陣
                new PlannedStatus(135.45, 1, 1, 2675, 4.0f, 0), // ST → ST 騎士的堅守
                new PlannedStatus(136.08, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(136.21, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(136.35, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(136.48, 0, 2, 1894, 15.0f, 0, 0, 17, -1.87), // MT → H1 暗黑布道
                new PlannedStatus(136.61, 0, 4, 1894, 15.0f, 0, 0, 17, -1.74), // MT → D1 暗黑布道
                new PlannedStatus(136.61, 2, 2, 2708, 8.0f, 0, 0, 17, -1.74), // H1 → H1 水流幕
                new PlannedStatus(136.75, 0, 6, 1894, 15.0f, 0, 0, 17, -1.60), // MT → D3 暗黑布道
                new PlannedStatus(136.88, 0, 5, 1894, 15.0f, 0, 0, 17, -1.47), // MT → D2 暗黑布道
                new PlannedStatus(145.97, 3, 0, 2609, 30.0f, 0, 24033), // H2 → MT 均衡預後
                new PlannedStatus(145.97, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(145.97, 3, 2, 2609, 30.0f, 0, 20671), // H2 → H1 均衡預後
                new PlannedStatus(145.97, 3, 3, 2609, 30.0f, 0, 20934), // H2 → H2 均衡預後
                new PlannedStatus(145.97, 3, 4, 2609, 30.0f, 0, 21099), // H2 → D1 均衡預後
                new PlannedStatus(145.97, 3, 5, 2609, 30.0f, 0, 20851), // H2 → D2 均衡預後
                new PlannedStatus(145.97, 3, 6, 2609, 30.0f, 0, 20908), // H2 → D3 均衡預後
                new PlannedStatus(145.97, 3, 7, 2609, 30.0f, 0, 20217), // H2 → D4 均衡預後
                new PlannedStatus(146.73, 1, 1, 3829, 15.0f, 0), // ST → ST 極致防禦
                new PlannedStatus(146.73, 1, 1, 3830, 15.0f, 0, 10729), // ST → ST 狀態 3830
                new PlannedStatus(147.84, 1, 1, 2674, 8.0f, 0), // ST → ST 聖盾陣
                new PlannedStatus(147.84, 1, 1, 2675, 4.0f, 0), // ST → ST 騎士的堅守
                new PlannedStatus(149.31, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(149.31, 3, 0, 3365, 30.0f, 0, 21803), // H2 → MT 狀態 3365
                new PlannedStatus(149.31, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(149.31, 3, 1, 3365, 30.0f, 0, 21492), // H2 → ST 狀態 3365
                new PlannedStatus(149.31, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(149.31, 3, 2, 3365, 30.0f, 0, 18375), // H2 → H1 狀態 3365
                new PlannedStatus(149.31, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(149.31, 3, 3, 3365, 30.0f, 0, 29466), // H2 → H2 狀態 3365
                new PlannedStatus(149.31, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(149.31, 3, 4, 3365, 30.0f, 0, 18939), // H2 → D1 狀態 3365
                new PlannedStatus(149.31, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(149.31, 3, 5, 3365, 30.0f, 0, 18729), // H2 → D2 狀態 3365
                new PlannedStatus(149.31, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(149.31, 3, 6, 3365, 30.0f, 0), // H2 → D3 狀態 3365
                new PlannedStatus(149.31, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(149.31, 3, 7, 3365, 30.0f, 0), // H2 → D4 狀態 3365
                new PlannedStatus(150.60, 5, -1, 1195, 15.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(152.74, 0, 1, 1178, 7.0f, 0, 18319, 19, -0.27), // MT → ST 至黑之夜
                new PlannedStatus(153.67, 0, 1, 2682, 10.0f, 0, 0, 19, 0.67), // MT → ST 獻奉
                new PlannedStatus(154.83, 3, 0, 2609, 30.0f, 0, 23274, 19, 1.83), // H2 → MT 均衡預後
                new PlannedStatus(154.83, 3, 2, 2609, 30.0f, 0, 22071, 19, 1.83), // H2 → H1 均衡預後
                new PlannedStatus(154.83, 3, 3, 2609, 30.0f, 0, 22575, 19, 1.83), // H2 → H2 均衡預後
                new PlannedStatus(154.83, 3, 4, 2609, 30.0f, 0, 22827, 19, 1.83), // H2 → D1 均衡預後
                new PlannedStatus(154.83, 3, 5, 2609, 30.0f, 0, 36100, 19, 1.83), // H2 → D2 均衡預後
                new PlannedStatus(154.83, 3, 6, 2609, 30.0f, 0, 0, 19, 1.83), // H2 → D3 均衡預後
                new PlannedStatus(154.83, 3, 7, 2609, 30.0f, 0, 22161, 19, 1.83), // H2 → D4 均衡預後
                new PlannedStatus(157.28, 2, 2, 1219, 10.0f, 0, 0, 19, 4.27), // H1 → H1 全大赦（告解）
                new PlannedStatus(157.42, 2, 0, 1219, 10.0f, 0, 0, 19, 4.41), // H1 → MT 全大赦（告解）
                new PlannedStatus(157.55, 2, 7, 1219, 10.0f, 0, 0, 19, 4.54), // H1 → D4 全大赦（告解）
                new PlannedStatus(157.55, 3, 0, 2609, 30.0f, 0, 0, 19, 4.54), // H2 → MT 均衡預後
                new PlannedStatus(157.55, 3, 1, 2609, 30.0f, 0, 0, 19, 4.54), // H2 → ST 均衡預後
                new PlannedStatus(157.55, 3, 2, 2609, 30.0f, 0, 37076, 19, 4.54), // H2 → H1 均衡預後
                new PlannedStatus(157.55, 3, 3, 2609, 30.0f, 0, 22136, 19, 4.54), // H2 → H2 均衡預後
                new PlannedStatus(157.55, 3, 4, 2609, 30.0f, 0, 22946, 19, 4.54), // H2 → D1 均衡預後
                new PlannedStatus(157.55, 3, 5, 2609, 30.0f, 0, 23194, 19, 4.54), // H2 → D2 均衡預後
                new PlannedStatus(157.55, 3, 6, 2609, 30.0f, 0, 0, 19, 4.54), // H2 → D3 均衡預後
                new PlannedStatus(157.55, 3, 7, 2609, 30.0f, 0, 36302, 19, 4.54), // H2 → D4 均衡預後
                new PlannedStatus(157.68, 2, 3, 1219, 10.0f, 0, 0, 19, 4.67), // H1 → H2 全大赦（告解）
                new PlannedStatus(157.82, 2, 6, 1219, 10.0f, 0, 0, 19, 4.81), // H1 → D3 全大赦（告解）
                new PlannedStatus(157.95, 2, 4, 1219, 10.0f, 0, 0, 19, 4.94), // H1 → D1 全大赦（告解）
                new PlannedStatus(158.08, 2, 5, 1219, 10.0f, 0, 0, 19, 5.08), // H1 → D2 全大赦（告解）
                new PlannedStatus(158.22, 2, 1, 1219, 10.0f, 0, 0, 20, -1.96), // H1 → ST 全大赦（告解）
                new PlannedStatus(160.36, 3, 3, 2618, 15.0f, 0, 0, 20, 0.18), // H2 → H2 堅角清汁
                new PlannedStatus(160.49, 3, 1, 2618, 15.0f, 0, 0, 20, 0.31), // H2 → ST 堅角清汁
                new PlannedStatus(160.63, 3, 4, 2618, 15.0f, 0, 0, 20, 0.45), // H2 → D1 堅角清汁
                new PlannedStatus(160.76, 3, 2, 2618, 15.0f, 0, 0, 20, 0.58), // H2 → H1 堅角清汁
                new PlannedStatus(160.89, 3, 7, 2618, 15.0f, 0, 0, 20, 0.71), // H2 → D4 堅角清汁
                new PlannedStatus(161.03, 3, 0, 2618, 15.0f, 0, 0, 20, 0.85), // H2 → MT 堅角清汁
                new PlannedStatus(161.16, 3, 5, 2618, 15.0f, 0, 0, 20, 0.98), // H2 → D2 堅角清汁
                new PlannedStatus(161.29, 3, 6, 2618, 15.0f, 0, 0, 20, 1.11), // H2 → D3 堅角清汁
                new PlannedStatus(162.54, 3, 0, 2609, 30.0f, 0, 23349, 21, -0.62), // H2 → MT 均衡預後
                new PlannedStatus(162.54, 3, 1, 2609, 30.0f, 0, 23338, 21, -0.62), // H2 → ST 均衡預後
                new PlannedStatus(162.54, 3, 2, 2609, 30.0f, 0, 36028, 21, -0.62), // H2 → H1 均衡預後
                new PlannedStatus(162.54, 3, 3, 2609, 30.0f, 0, 22507, 21, -0.62), // H2 → H2 均衡預後
                new PlannedStatus(162.54, 3, 4, 2609, 30.0f, 0, 22442, 21, -0.62), // H2 → D1 均衡預後
                new PlannedStatus(162.54, 3, 5, 2609, 30.0f, 0, 23007, 21, -0.62), // H2 → D2 均衡預後
                new PlannedStatus(162.54, 3, 6, 2609, 30.0f, 0, 22240, 21, -0.62), // H2 → D3 均衡預後
                new PlannedStatus(162.54, 3, 7, 2609, 30.0f, 0, 22323, 21, -0.62), // H2 → D4 均衡預後
            },
            new PlannedCast[]
            {
                new PlannedCast(1.20, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(1.60, 3, 24296, 1), // H2 技能 24296
                new PlannedCast(8.69, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(12.88, 1, 7384, -1), // ST 聖靈
                new PlannedCast(15.42, 2, 3571, -1), // H1 法令
                new PlannedCast(16.36, 1, 7384, -1), // ST 聖靈
                new PlannedCast(18.68, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(18.90, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(20.82, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(22.11, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(25.23, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(25.27, 5, 7549, -1), // D2 牽制
                new PlannedCast(26.25, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(28.17, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(29.32, 3, 24310, -1), // H2 整體論
                new PlannedCast(30.08, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(30.66, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(30.79, 0, 7535, -1), // MT 雪仇
                new PlannedCast(31.06, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(34.67, 4, 83, 4), // D1 龍劍
                new PlannedCast(35.47, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(35.69, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(40.29, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(42.47, 4, 83, 4), // D1 龍劍
                new PlannedCast(47.24, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(48.22, 1, 7384, -1), // ST 聖靈
                new PlannedCast(48.53, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(50.04, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(53.30, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(54.41, 0, 3638, 0), // MT 技能 3638
                new PlannedCast(57.04, 2, 3571, -1), // H1 法令
                new PlannedCast(58.24, 1, 7384, -1), // ST 聖靈
                new PlannedCast(61.00, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(61.40, 2, 140, 0), // H1 技能 140
                new PlannedCast(65.77, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(66.44, 1, 7382, 0), // ST 干預
                new PlannedCast(66.79, 0, 36927, 0), // MT 暗影衛
                new PlannedCast(66.93, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(67.51, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(69.33, 0, 25754, 0), // MT 獻奉
                new PlannedCast(71.07, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(72.54, 2, 16536, 2), // H1 節制
                new PlannedCast(75.71, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(75.79, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(78.56, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(80.79, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(83.86, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(84.71, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(85.73, 1, 7384, -1), // ST 聖靈
                new PlannedCast(86.53, 7, 7560, -1), // D4 昏亂
                new PlannedCast(87.20, 1, 7535, -1), // ST 雪仇
                new PlannedCast(87.60, 4, 7549, -1), // D1 牽制
                new PlannedCast(88.27, 3, 24318, -1), // H2 魂靈風息
                new PlannedCast(88.54, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(88.63, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(88.85, 3, 27524, -1), // H2 魂靈風息
                new PlannedCast(91.17, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(91.25, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(93.44, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(95.18, 4, 83, 4), // D1 龍劍
                new PlannedCast(96.16, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(96.78, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(97.23, 2, 131, -1), // H1 技能 131
                new PlannedCast(98.25, 2, 3571, -1), // H1 法令
                new PlannedCast(99.14, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(99.14, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(99.99, 6, 16889, -1), // D3 策動
                new PlannedCast(102.31, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(112.78, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(114.69, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(114.78, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(118.04, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(128.64, 2, 37010, -1), // H1 技能 37010
                new PlannedCast(128.86, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(129.58, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(131.36, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(131.58, 2, 7432, 2), // H1 神祝禱
                new PlannedCast(132.07, 3, 24301, -1), // H2 技能 24301
                new PlannedCast(132.51, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(132.74, 7, 157, 7), // D4 魔罩
                new PlannedCast(132.87, 2, 3570, 7), // H1 神名
                new PlannedCast(133.76, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(133.85, 3, 24291, 1), // H2 均衡診斷
                new PlannedCast(133.90, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(133.99, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(134.61, 3, 24296, 7), // H2 技能 24296
                new PlannedCast(134.65, 0, 25754, 0), // MT 獻奉
                new PlannedCast(134.70, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(135.41, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(135.45, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(135.99, 2, 25861, 2), // H1 水流幕
                new PlannedCast(145.97, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(146.19, 1, 36920, 1), // ST 極致防禦
                new PlannedCast(147.84, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(149.31, 3, 24310, -1), // H2 整體論
                new PlannedCast(149.98, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(150.07, 5, 7549, -1), // D2 牽制
                new PlannedCast(152.87, 0, 25754, 1), // MT 獻奉
                new PlannedCast(153.76, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(154.83, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(155.01, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(155.55, 2, 3571, -1), // H1 法令
                new PlannedCast(157.15, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(157.28, 4, 83, 4), // D1 龍劍
                new PlannedCast(157.55, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(159.56, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(160.05, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(161.25, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(162.54, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(162.54, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(169.09, 2, 37010, -1), // H1 技能 37010
            },
            new PlannedHeal[]
            {
                new PlannedHeal(1.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(1.52, 3, 0, 9800, true, 1002604),
                new PlannedHeal(2.05, 2, 1, 14531, true, 1000158),
                new PlannedHeal(2.05, 2, 6, 9801, true, 1003880),
                new PlannedHeal(2.05, 5, 6, 2104, true, 1002598),
                new PlannedHeal(2.05, 6, 6, 1617, true, 1302),
                new PlannedHeal(2.10, 2, 5, 10347, true, 1003880),
                new PlannedHeal(2.10, 5, 5, 2221, true, 1002598),
                new PlannedHeal(2.14, 2, 3, 9902, true, 1003880),
                new PlannedHeal(2.14, 5, 3, 2125, true, 1002598),
                new PlannedHeal(2.18, 2, 2, 9859, true, 1003880),
                new PlannedHeal(2.18, 5, 2, 2116, true, 1002598),
                new PlannedHeal(2.36, 3, 1, 33563, false, 24296),
                new PlannedHeal(2.50, 2, 4, 10209, true, 1003880),
                new PlannedHeal(2.50, 5, 4, 2192, true, 1002598),
                new PlannedHeal(2.54, 2, 0, 9729, true, 1003880),
                new PlannedHeal(2.54, 5, 0, 2088, true, 1002598),
                new PlannedHeal(2.58, 2, 7, 15711, true, 1003880),
                new PlannedHeal(2.58, 5, 7, 3373, true, 1002598),
                new PlannedHeal(2.94, 1, 1, 2331, true, 1302),
                new PlannedHeal(4.01, 3, 0, 9466, true, 1002604),
                new PlannedHeal(4.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(5.03, 2, 1, 14975, true, 1000158),
                new PlannedHeal(5.03, 2, 6, 10210, true, 1003880),
                new PlannedHeal(5.03, 5, 6, 2192, true, 1002598),
                new PlannedHeal(5.03, 6, 6, 1617, true, 1302),
                new PlannedHeal(5.12, 2, 5, 10071, true, 1003880),
                new PlannedHeal(5.12, 5, 5, 2161, true, 1002598),
                new PlannedHeal(5.17, 2, 3, 10505, true, 1003880),
                new PlannedHeal(5.17, 5, 3, 2255, true, 1002598),
                new PlannedHeal(5.21, 2, 2, 10003, true, 1003880),
                new PlannedHeal(5.21, 5, 2, 2147, true, 1002598),
                new PlannedHeal(5.48, 2, 4, 10355, true, 1003880),
                new PlannedHeal(5.48, 5, 4, 2223, true, 1002598),
                new PlannedHeal(5.52, 2, 0, 9934, true, 1003880),
                new PlannedHeal(5.52, 5, 0, 2132, true, 1002598),
                new PlannedHeal(5.61, 2, 7, 15302, true, 1003880),
                new PlannedHeal(5.61, 5, 7, 3285, true, 1002598),
                new PlannedHeal(5.93, 1, 1, 2331, true, 1302),
                new PlannedHeal(6.50, 3, 0, 9486, true, 1002604),
                new PlannedHeal(8.07, 2, 1, 14411, true, 1000158),
                new PlannedHeal(8.07, 2, 6, 9857, true, 1003880),
                new PlannedHeal(8.11, 2, 5, 9637, true, 1003880),
                new PlannedHeal(8.16, 2, 3, 10507, true, 1003880),
                new PlannedHeal(8.20, 2, 2, 16576, true, 1003880),
                new PlannedHeal(8.51, 2, 4, 15815, true, 1003880),
                new PlannedHeal(8.56, 2, 0, 16872, true, 1003880),
                new PlannedHeal(8.60, 2, 7, 10440, true, 1003880),
                new PlannedHeal(8.96, 1, 1, 2331, true, 1302),
                new PlannedHeal(8.96, 3, 0, 9824, true, 1002604),
                new PlannedHeal(11.05, 2, 1, 15056, true, 1000158),
                new PlannedHeal(11.46, 3, 0, 9651, true, 1002604),
                new PlannedHeal(11.94, 1, 1, 2331, true, 1302),
                new PlannedHeal(13.64, 1, 1, 20342, false, 7384),
                new PlannedHeal(13.95, 3, 0, 15660, true, 1002604),
                new PlannedHeal(14.04, 2, 1, 14092, true, 1000158),
                new PlannedHeal(16.09, 2, 2, 37021, false, 3571),
                new PlannedHeal(16.45, 3, 0, 9930, true, 1002604),
                new PlannedHeal(16.49, 2, 5, 22573, false, 3571),
                new PlannedHeal(17.03, 2, 1, 14461, true, 1000158),
                new PlannedHeal(18.95, 3, 0, 9827, true, 1002604),
                new PlannedHeal(20.06, 3, 1, 5530, true, 1002938),
                new PlannedHeal(20.15, 3, 3, 5809, true, 1002938),
                new PlannedHeal(20.50, 3, 4, 5951, true, 1002938),
                new PlannedHeal(20.59, 3, 7, 8767, true, 1002938),
                new PlannedHeal(21.75, 3, 3, 5868, false, 37034),
                new PlannedHeal(21.88, 3, 6, 5615, false, 37034),
                new PlannedHeal(22.02, 3, 5, 5618, false, 37034),
                new PlannedHeal(22.15, 3, 1, 5798, false, 37034),
                new PlannedHeal(22.29, 3, 7, 5828, false, 37034),
                new PlannedHeal(22.42, 3, 4, 5635, false, 37034),
                new PlannedHeal(22.55, 3, 0, 5887, false, 37034),
                new PlannedHeal(22.69, 3, 2, 5587, false, 37034),
                new PlannedHeal(23.04, 3, 1, 5531, true, 1002938),
                new PlannedHeal(23.04, 3, 6, 5564, true, 1002938),
                new PlannedHeal(23.08, 3, 5, 9199, true, 1002938),
                new PlannedHeal(23.13, 3, 3, 5970, true, 1002938),
                new PlannedHeal(23.17, 3, 2, 5921, true, 1002938),
                new PlannedHeal(23.49, 3, 4, 5804, true, 1002938),
                new PlannedHeal(23.53, 3, 0, 6016, true, 1002938),
                new PlannedHeal(23.58, 3, 7, 8869, true, 1002938),
                new PlannedHeal(23.93, 1, 1, 2331, true, 1302),
                new PlannedHeal(24.20, 3, 0, 10987, true, 1002604),
                new PlannedHeal(25.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(26.07, 2, 2, 14575, false, 37010, 1, 1.02),
                new PlannedHeal(26.07, 3, 1, 5831, true, 1002938),
                new PlannedHeal(26.07, 3, 6, 5985, true, 1002938),
                new PlannedHeal(26.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(26.12, 3, 5, 5584, true, 1002938),
                new PlannedHeal(26.16, 3, 3, 5506, true, 1002938),
                new PlannedHeal(26.20, 2, 2, 15835, true, 1003880),
                new PlannedHeal(26.20, 2, 7, 22549, false, 37010, 1, 1.16),
                new PlannedHeal(26.20, 3, 2, 8875, true, 1002938),
                new PlannedHeal(26.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(26.34, 2, 0, 16108, false, 37010, 1, 1.29),
                new PlannedHeal(26.47, 2, 6, 14599, false, 37010, 1, 1.42),
                new PlannedHeal(26.52, 3, 4, 5667, true, 1002938),
                new PlannedHeal(26.56, 2, 0, 11851, true, 1003880),
                new PlannedHeal(26.56, 3, 0, 5692, true, 1002938),
                new PlannedHeal(26.61, 2, 1, 14290, false, 37010, 1, 1.56),
                new PlannedHeal(26.61, 2, 7, 9704, true, 1003880),
                new PlannedHeal(26.61, 3, 7, 5439, true, 1002938),
                new PlannedHeal(26.70, 3, 0, 11325, true, 1002604),
                new PlannedHeal(26.74, 2, 5, 14658, false, 37010, 1, 1.69),
                new PlannedHeal(26.88, 0, 0, 16799, false, 3632, 1, 1.83),
                new PlannedHeal(26.88, 2, 3, 14747, false, 37010, 1, 1.83),
                new PlannedHeal(26.96, 1, 1, 2331, true, 1302),
                new PlannedHeal(27.01, 2, 4, 22517, false, 37010, 1, 1.96),
                new PlannedHeal(27.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(28.12, 2, 0, 11583, true, 1001911),
                new PlannedHeal(28.12, 2, 1, 10027, true, 1001911),
                new PlannedHeal(28.12, 2, 2, 6411, true, 1001911),
                new PlannedHeal(28.12, 2, 3, 6446, true, 1001911),
                new PlannedHeal(28.12, 2, 4, 6277, true, 1001911),
                new PlannedHeal(28.12, 2, 5, 6333, true, 1001911),
                new PlannedHeal(28.12, 2, 6, 10315, true, 1001911),
                new PlannedHeal(28.12, 2, 7, 10348, true, 1001911),
                new PlannedHeal(28.17, 0, 0, 2362, true, 1302),
                new PlannedHeal(28.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(28.79, 1, 1, 13566, false, 16459),
                new PlannedHeal(29.05, 2, 1, 10052, true, 1003880),
                new PlannedHeal(29.05, 2, 6, 10172, true, 1003880),
                new PlannedHeal(29.05, 3, 1, 5634, true, 1002938),
                new PlannedHeal(29.05, 3, 6, 5700, true, 1002938),
                new PlannedHeal(29.05, 6, 6, 67, true, 1302),
                new PlannedHeal(29.10, 2, 5, 12597, true, 1003880),
                new PlannedHeal(29.10, 3, 5, 7060, true, 1002938),
                new PlannedHeal(29.14, 2, 3, 10106, true, 1003880),
                new PlannedHeal(29.14, 3, 3, 5663, true, 1002938),
                new PlannedHeal(29.19, 2, 0, 7484, true, 1001911),
                new PlannedHeal(29.19, 2, 1, 6538, true, 1001911),
                new PlannedHeal(29.19, 2, 2, 13931, true, 1003880),
                new PlannedHeal(29.19, 2, 2, 10102, true, 1001911),
                new PlannedHeal(29.19, 2, 3, 6224, true, 1001911),
                new PlannedHeal(29.19, 2, 4, 10247, true, 1001911),
                new PlannedHeal(29.19, 2, 5, 10481, true, 1001911),
                new PlannedHeal(29.19, 2, 6, 6217, true, 1001911),
                new PlannedHeal(29.19, 2, 7, 6304, true, 1001911),
                new PlannedHeal(29.19, 3, 2, 7808, true, 1002938),
                new PlannedHeal(29.50, 2, 4, 9961, true, 1003880),
                new PlannedHeal(29.50, 3, 4, 5582, true, 1002938),
                new PlannedHeal(29.55, 2, 0, 11776, true, 1003880),
                new PlannedHeal(29.55, 3, 0, 5656, true, 1002938),
                new PlannedHeal(29.59, 2, 7, 10503, true, 1003880),
                new PlannedHeal(29.59, 3, 0, 19776, true, 1002604),
                new PlannedHeal(29.59, 3, 7, 5886, true, 1002938),
                new PlannedHeal(29.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(29.99, 3, 3, 18774, false, 24310),
                new PlannedHeal(30.12, 3, 1, 30004, false, 24310),
                new PlannedHeal(30.26, 3, 4, 18887, false, 24310),
                new PlannedHeal(30.39, 3, 5, 19153, false, 24310),
                new PlannedHeal(30.52, 3, 0, 21381, false, 24310),
                new PlannedHeal(30.66, 3, 2, 29560, false, 24310),
                new PlannedHeal(30.79, 3, 6, 18929, false, 24310),
                new PlannedHeal(30.93, 3, 7, 19200, false, 24310),
                new PlannedHeal(31.28, 1, 1, 14091, false, 25748),
                new PlannedHeal(32.00, 3, 3, 6244, false, 37034),
                new PlannedHeal(32.04, 2, 1, 13709, true, 1003880),
                new PlannedHeal(32.04, 2, 6, 10126, true, 1003880),
                new PlannedHeal(32.04, 3, 1, 7683, true, 1002938),
                new PlannedHeal(32.04, 3, 6, 5675, true, 1002938),
                new PlannedHeal(32.09, 2, 5, 14403, true, 1003880),
                new PlannedHeal(32.09, 3, 5, 8072, true, 1002938),
                new PlannedHeal(32.13, 2, 3, 9713, true, 1003880),
                new PlannedHeal(32.13, 3, 1, 6426, false, 37034),
                new PlannedHeal(32.13, 3, 3, 5444, true, 1002938),
                new PlannedHeal(32.18, 2, 0, 7198, true, 1001911),
                new PlannedHeal(32.18, 2, 1, 9902, true, 1001911),
                new PlannedHeal(32.18, 2, 2, 14188, true, 1003880),
                new PlannedHeal(32.18, 2, 2, 10075, true, 1001911),
                new PlannedHeal(32.18, 2, 3, 9901, true, 1001911),
                new PlannedHeal(32.18, 2, 4, 6552, true, 1001911),
                new PlannedHeal(32.18, 2, 5, 6289, true, 1001911),
                new PlannedHeal(32.18, 2, 6, 6433, true, 1001911),
                new PlannedHeal(32.18, 2, 7, 10410, true, 1001911),
                new PlannedHeal(32.18, 3, 2, 7952, true, 1002938),
                new PlannedHeal(32.26, 3, 0, 7159, false, 37034),
                new PlannedHeal(32.40, 3, 2, 6382, false, 37034),
                new PlannedHeal(32.49, 2, 4, 16102, true, 1003880),
                new PlannedHeal(32.49, 3, 4, 9024, true, 1002938),
                new PlannedHeal(32.53, 2, 0, 11300, true, 1003880),
                new PlannedHeal(32.53, 3, 0, 5427, true, 1002938),
                new PlannedHeal(32.53, 3, 7, 6369, false, 37034),
                new PlannedHeal(32.58, 2, 7, 10487, true, 1003880),
                new PlannedHeal(32.58, 3, 7, 5877, true, 1002938),
                new PlannedHeal(32.66, 3, 6, 9847, false, 37034),
                new PlannedHeal(32.80, 3, 5, 6431, false, 37034, 2, -1.91),
                new PlannedHeal(32.93, 1, 1, 1562, true, 1302),
                new PlannedHeal(32.93, 3, 4, 6212, false, 37034, 2, -1.78),
                new PlannedHeal(33.24, 3, 0, 13767, true, 1002604),
                new PlannedHeal(35.07, 2, 1, 10060, true, 1003880),
                new PlannedHeal(35.07, 2, 6, 10148, true, 1003880),
                new PlannedHeal(35.07, 3, 6, 5687, true, 1002938),
                new PlannedHeal(35.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(35.11, 2, 5, 10579, true, 1003880),
                new PlannedHeal(35.11, 3, 5, 5929, true, 1002938),
                new PlannedHeal(35.16, 2, 3, 10314, true, 1003880),
                new PlannedHeal(35.16, 3, 3, 9186, true, 1002620),
                new PlannedHeal(35.20, 2, 0, 7121, true, 1001911),
                new PlannedHeal(35.20, 2, 1, 6882, true, 1001911),
                new PlannedHeal(35.20, 2, 2, 14417, true, 1003880),
                new PlannedHeal(35.20, 2, 2, 6931, true, 1001911),
                new PlannedHeal(35.20, 2, 3, 7062, true, 1001911),
                new PlannedHeal(35.20, 2, 4, 10216, true, 1001911),
                new PlannedHeal(35.20, 2, 5, 6268, true, 1001911),
                new PlannedHeal(35.20, 2, 6, 6244, true, 1001911),
                new PlannedHeal(35.20, 2, 7, 10000, true, 1001911),
                new PlannedHeal(35.20, 3, 2, 8080, true, 1002938),
                new PlannedHeal(35.20, 3, 2, 12839, true, 1002620),
                new PlannedHeal(35.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(35.51, 2, 4, 10222, true, 1003880),
                new PlannedHeal(35.56, 2, 0, 16379, true, 1003880),
                new PlannedHeal(35.56, 3, 0, 7867, true, 1002938),
                new PlannedHeal(35.56, 3, 0, 14375, true, 1002620),
                new PlannedHeal(35.60, 2, 7, 10337, true, 1003880),
                new PlannedHeal(35.60, 3, 7, 9205, true, 1002620),
                new PlannedHeal(35.78, 3, 0, 14922, true, 1002604),
                new PlannedHeal(35.96, 1, 1, 2331, true, 1302),
                new PlannedHeal(35.96, 7, 7, 1466, true, 1302),
                new PlannedHeal(36.36, 2, 2, 1451, true, 1302),
                new PlannedHeal(36.58, 1, 1, 14800, false, 25750, 2, 1.87),
                new PlannedHeal(36.94, 0, 0, 52598, false, 3643, 2, 2.23),
                new PlannedHeal(36.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(37.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(37.30, 4, 4, 13638, false, 1000116),
                new PlannedHeal(38.06, 2, 1, 10342, true, 1003880),
                new PlannedHeal(38.06, 2, 6, 9957, true, 1003880),
                new PlannedHeal(38.06, 3, 1, 9210, true, 1002620),
                new PlannedHeal(38.06, 3, 6, 8868, true, 1002620),
                new PlannedHeal(38.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(38.10, 2, 5, 10244, true, 1003880),
                new PlannedHeal(38.10, 3, 5, 9123, true, 1002620),
                new PlannedHeal(38.14, 2, 3, 10055, true, 1003880),
                new PlannedHeal(38.14, 3, 3, 8954, true, 1002620),
                new PlannedHeal(38.19, 2, 0, 7894, true, 1001911),
                new PlannedHeal(38.19, 2, 1, 6986, true, 1001911),
                new PlannedHeal(38.19, 2, 2, 16719, true, 1003880),
                new PlannedHeal(38.19, 2, 2, 6839, true, 1001911),
                new PlannedHeal(38.19, 2, 3, 11167, true, 1001911),
                new PlannedHeal(38.19, 2, 4, 7096, true, 1001911),
                new PlannedHeal(38.19, 2, 5, 7095, true, 1001911),
                new PlannedHeal(38.19, 2, 6, 11068, true, 1001911),
                new PlannedHeal(38.19, 2, 7, 6977, true, 1001911),
                new PlannedHeal(38.19, 3, 2, 14890, true, 1002620),
                new PlannedHeal(38.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(38.50, 2, 4, 10359, true, 1003880),
                new PlannedHeal(38.50, 3, 4, 9226, true, 1002620),
                new PlannedHeal(38.55, 2, 0, 14652, true, 1003880),
                new PlannedHeal(38.55, 3, 0, 12859, true, 1002620),
                new PlannedHeal(38.59, 2, 7, 10167, true, 1003880),
                new PlannedHeal(38.59, 3, 7, 9054, true, 1002620),
                new PlannedHeal(38.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(39.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(40.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(41.04, 2, 1, 10028, true, 1003880),
                new PlannedHeal(41.04, 2, 6, 9937, true, 1003880),
                new PlannedHeal(41.04, 3, 1, 8931, true, 1002620),
                new PlannedHeal(41.04, 3, 6, 8848, true, 1002620),
                new PlannedHeal(41.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(41.09, 2, 5, 9950, true, 1003880),
                new PlannedHeal(41.09, 3, 5, 8862, true, 1002620),
                new PlannedHeal(41.13, 2, 3, 10297, true, 1003880),
                new PlannedHeal(41.13, 3, 3, 9171, true, 1002620),
                new PlannedHeal(41.18, 3, 2, 13962, true, 1002620),
                new PlannedHeal(41.18, 2, 0, 7943, true, 1001911),
                new PlannedHeal(41.18, 2, 1, 6961, true, 1001911),
                new PlannedHeal(41.18, 2, 2, 6925, true, 1001911),
                new PlannedHeal(41.18, 2, 3, 6872, true, 1001911),
                new PlannedHeal(41.18, 2, 4, 7157, true, 1001911),
                new PlannedHeal(41.18, 2, 5, 6955, true, 1001911),
                new PlannedHeal(41.18, 2, 6, 6810, true, 1001911),
                new PlannedHeal(41.18, 2, 7, 11212, true, 1001911),
                new PlannedHeal(41.22, 3, 3, 11842, false, 37034),
                new PlannedHeal(41.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(41.35, 3, 0, 8955, false, 37034),
                new PlannedHeal(41.49, 2, 4, 16085, true, 1003880),
                new PlannedHeal(41.49, 3, 2, 7659, false, 37034),
                new PlannedHeal(41.49, 3, 4, 14325, true, 1002620),
                new PlannedHeal(41.53, 3, 0, 10694, true, 1002620),
                new PlannedHeal(41.58, 3, 7, 8646, true, 1002620),
                new PlannedHeal(41.62, 3, 7, 7808, false, 37034),
                new PlannedHeal(41.75, 3, 1, 7482, false, 37034),
                new PlannedHeal(41.89, 3, 4, 12089, false, 37034),
                new PlannedHeal(42.02, 3, 6, 7808, false, 37034),
                new PlannedHeal(42.16, 3, 5, 7558, false, 37034),
                new PlannedHeal(43.45, 3, 0, 12708, true, 1002604),
                new PlannedHeal(44.03, 3, 1, 9324, true, 1002620),
                new PlannedHeal(44.03, 3, 6, 13820, true, 1002620),
                new PlannedHeal(44.12, 3, 5, 9327, true, 1002620),
                new PlannedHeal(44.16, 3, 3, 14916, true, 1002620),
                new PlannedHeal(44.21, 2, 0, 11287, true, 1001911),
                new PlannedHeal(44.21, 2, 1, 6881, true, 1001911),
                new PlannedHeal(44.21, 2, 2, 7022, true, 1001911),
                new PlannedHeal(44.21, 2, 3, 6838, true, 1001911),
                new PlannedHeal(44.21, 2, 4, 6851, true, 1001911),
                new PlannedHeal(44.21, 2, 5, 6868, true, 1001911),
                new PlannedHeal(44.21, 2, 6, 7093, true, 1001911),
                new PlannedHeal(44.21, 2, 7, 7019, true, 1001911),
                new PlannedHeal(44.21, 3, 2, 13698, true, 1002620),
                new PlannedHeal(44.47, 3, 4, 8660, true, 1002620),
                new PlannedHeal(44.56, 3, 0, 17389, true, 1002620),
                new PlannedHeal(44.61, 3, 7, 9077, true, 1002620),
                new PlannedHeal(45.95, 3, 0, 20270, true, 1002604),
                new PlannedHeal(47.06, 3, 1, 13281, true, 1002620),
                new PlannedHeal(47.06, 3, 6, 9104, true, 1002620),
                new PlannedHeal(47.06, 5, 1, 4488, true, 1002598),
                new PlannedHeal(47.06, 5, 6, 3076, true, 1002598),
                new PlannedHeal(47.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(47.10, 3, 5, 9322, true, 1002620),
                new PlannedHeal(47.10, 5, 5, 3150, true, 1002598),
                new PlannedHeal(47.15, 3, 3, 8633, true, 1002620),
                new PlannedHeal(47.19, 3, 2, 12692, true, 1002620),
                new PlannedHeal(47.19, 5, 2, 4288, true, 1002598),
                new PlannedHeal(47.19, 2, 0, 11028, true, 1001911),
                new PlannedHeal(47.19, 2, 1, 6960, true, 1001911),
                new PlannedHeal(47.19, 2, 2, 6972, true, 1001911),
                new PlannedHeal(47.19, 2, 3, 6954, true, 1001911),
                new PlannedHeal(47.19, 2, 4, 7177, true, 1001911),
                new PlannedHeal(47.19, 2, 5, 6937, true, 1001911),
                new PlannedHeal(47.19, 2, 6, 7118, true, 1001911),
                new PlannedHeal(47.19, 2, 7, 7221, true, 1001911),
                new PlannedHeal(47.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(47.50, 3, 4, 8663, true, 1002620),
                new PlannedHeal(47.50, 5, 4, 2927, true, 1002598),
                new PlannedHeal(47.55, 3, 0, 10148, true, 1002620),
                new PlannedHeal(47.59, 3, 7, 9112, true, 1002620),
                new PlannedHeal(47.59, 5, 7, 3079, true, 1002598),
                new PlannedHeal(47.82, 2, 2, 31331, false, 16534, 3, 2.18),
                new PlannedHeal(47.82, 2, 2, 23605, true, 1001219),
                new PlannedHeal(47.95, 2, 1, 24113, true, 1001219),
                new PlannedHeal(47.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(47.99, 3, 0, 20862, true, 1002604),
                new PlannedHeal(48.08, 2, 0, 29373, true, 1001219),
                new PlannedHeal(48.22, 2, 5, 24911, true, 1001219),
                new PlannedHeal(48.35, 2, 3, 15360, true, 1001219),
                new PlannedHeal(48.48, 2, 7, 49868, false, 16534, 4, -0.71),
                new PlannedHeal(48.48, 2, 7, 23568, true, 1001219),
                new PlannedHeal(48.62, 2, 6, 24517, true, 1001219),
                new PlannedHeal(50.04, 3, 1, 8697, true, 1002620),
                new PlannedHeal(50.04, 3, 6, 9166, true, 1002620),
                new PlannedHeal(50.04, 5, 1, 2938, true, 1002598),
                new PlannedHeal(50.04, 5, 6, 3097, true, 1002598),
                new PlannedHeal(50.09, 3, 5, 9317, true, 1002620),
                new PlannedHeal(50.09, 5, 5, 3148, true, 1002598),
                new PlannedHeal(50.18, 2, 0, 7081, true, 1001911),
                new PlannedHeal(50.18, 2, 1, 10348, true, 1001911),
                new PlannedHeal(50.18, 2, 2, 6447, true, 1001911),
                new PlannedHeal(50.18, 2, 3, 6294, true, 1001911),
                new PlannedHeal(50.18, 2, 4, 6996, true, 1001911),
                new PlannedHeal(50.18, 2, 5, 6943, true, 1001911),
                new PlannedHeal(50.18, 2, 6, 11290, true, 1001911),
                new PlannedHeal(50.18, 2, 7, 6939, true, 1001911),
                new PlannedHeal(50.18, 5, 2, 2907, true, 1002598),
                new PlannedHeal(50.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(50.49, 3, 0, 18964, true, 1002604),
                new PlannedHeal(50.49, 3, 4, 9146, true, 1002620),
                new PlannedHeal(50.49, 5, 4, 3090, true, 1002598),
                new PlannedHeal(50.58, 5, 7, 2911, true, 1002598),
                new PlannedHeal(50.93, 1, 1, 2331, true, 1302),
                new PlannedHeal(53.07, 3, 1, 10643, true, 1002938),
                new PlannedHeal(53.07, 3, 6, 10175, true, 1002938),
                new PlannedHeal(53.07, 5, 1, 4472, true, 1002598),
                new PlannedHeal(53.07, 5, 6, 4276, true, 1002598),
                new PlannedHeal(53.12, 3, 5, 10606, true, 1002938),
                new PlannedHeal(53.12, 5, 5, 4457, true, 1002598),
                new PlannedHeal(53.16, 3, 3, 6975, true, 1002938),
                new PlannedHeal(53.20, 3, 2, 6870, true, 1002938),
                new PlannedHeal(53.20, 5, 2, 3176, true, 1002598),
                new PlannedHeal(53.52, 3, 4, 10590, true, 1002938),
                new PlannedHeal(53.52, 5, 4, 4450, true, 1002598),
                new PlannedHeal(53.56, 3, 0, 12409, true, 1002938),
                new PlannedHeal(53.61, 3, 7, 7574, true, 1002938),
                new PlannedHeal(53.61, 5, 7, 3183, true, 1002598),
                new PlannedHeal(53.96, 1, 1, 2331, true, 1302),
                new PlannedHeal(53.96, 7, 7, 1466, true, 1302),
                new PlannedHeal(54.23, 3, 3, 6953, false, 37034, 5, 0.80),
                new PlannedHeal(54.36, 2, 2, 1451, true, 1302),
                new PlannedHeal(54.36, 3, 2, 11388, false, 37034, 5, 0.93),
                new PlannedHeal(54.50, 3, 4, 11059, false, 37034, 5, 1.07),
                new PlannedHeal(54.63, 3, 0, 6900, false, 37034, 5, 1.20),
                new PlannedHeal(54.76, 3, 7, 6763, false, 37034, 5, 1.34),
                new PlannedHeal(54.90, 3, 1, 6866, false, 37034, 5, 1.47),
                new PlannedHeal(54.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(55.03, 3, 5, 6796, false, 37034, 5, 1.60),
                new PlannedHeal(55.17, 0, 0, 2362, true, 1302),
                new PlannedHeal(55.17, 3, 6, 7058, false, 37034, 5, 1.74),
                new PlannedHeal(55.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(56.06, 3, 1, 10431, true, 1002938),
                new PlannedHeal(56.06, 3, 6, 7159, true, 1002938),
                new PlannedHeal(56.06, 5, 1, 4384, true, 1002598),
                new PlannedHeal(56.06, 5, 6, 3008, true, 1002598),
                new PlannedHeal(56.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(56.10, 3, 5, 11040, true, 1002938),
                new PlannedHeal(56.10, 5, 5, 4640, true, 1002598),
                new PlannedHeal(56.15, 3, 3, 6862, true, 1002938),
                new PlannedHeal(56.19, 3, 2, 9233, true, 1002938),
                new PlannedHeal(56.19, 5, 2, 4268, true, 1002598),
                new PlannedHeal(56.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(56.41, 3, 0, 17055, true, 1002604),
                new PlannedHeal(56.50, 3, 4, 7308, true, 1002938),
                new PlannedHeal(56.50, 5, 4, 3071, true, 1002598),
                new PlannedHeal(56.55, 3, 0, 7697, true, 1002938),
                new PlannedHeal(56.59, 3, 7, 7354, true, 1002938),
                new PlannedHeal(56.59, 5, 7, 3091, true, 1002598),
                new PlannedHeal(56.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(56.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(57.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(57.84, 2, 2, 25074, false, 3571, 6, 0.09),
                new PlannedHeal(57.97, 2, 4, 40280, false, 3571, 6, 0.22),
                new PlannedHeal(57.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(58.20, 0, 0, 2362, true, 1302),
                new PlannedHeal(58.24, 2, 3, 26060, false, 3571, 6, 0.49),
                new PlannedHeal(58.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(58.38, 2, 1, 24754, false, 3571, 6, 0.62),
                new PlannedHeal(58.51, 2, 5, 24944, false, 3571, 6, 0.76),
                new PlannedHeal(58.64, 2, 6, 25568, false, 3571, 6, 0.89),
                new PlannedHeal(58.77, 2, 7, 25419, false, 3571, 6, 1.02),
                new PlannedHeal(59.04, 3, 0, 10960, true, 1002604),
                new PlannedHeal(59.04, 3, 1, 10636, true, 1002938),
                new PlannedHeal(59.04, 3, 6, 7396, true, 1002938),
                new PlannedHeal(59.04, 5, 1, 4469, true, 1002598),
                new PlannedHeal(59.04, 5, 6, 3108, true, 1002598),
                new PlannedHeal(59.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(59.09, 3, 5, 11068, true, 1002938),
                new PlannedHeal(59.09, 5, 5, 4651, true, 1002598),
                new PlannedHeal(59.13, 3, 3, 6706, true, 1002938),
                new PlannedHeal(59.18, 3, 2, 6673, true, 1002938),
                new PlannedHeal(59.18, 5, 2, 3084, true, 1002598),
                new PlannedHeal(59.49, 3, 4, 7320, true, 1002938),
                new PlannedHeal(59.49, 5, 4, 3076, true, 1002598),
                new PlannedHeal(59.53, 3, 0, 12371, true, 1002938),
                new PlannedHeal(59.58, 3, 7, 7285, true, 1002938),
                new PlannedHeal(59.58, 5, 7, 3061, true, 1002598),
                new PlannedHeal(61.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(61.45, 3, 0, 10440, true, 1002604),
                new PlannedHeal(61.62, 0, 0, 64899, false, 1000811, 7, 0.62),
                new PlannedHeal(61.62, 0, 0, 13254, false, 1000811, 7, 0.62),
                new PlannedHeal(62.02, 2, 0, 236295, false, 140, 7, 1.02),
                new PlannedHeal(62.07, 3, 1, 7294, true, 1002938),
                new PlannedHeal(62.07, 3, 6, 7847, true, 1002938),
                new PlannedHeal(62.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(62.12, 3, 5, 7550, true, 1002938),
                new PlannedHeal(62.16, 3, 3, 11552, true, 1002938),
                new PlannedHeal(62.20, 3, 2, 11178, true, 1002938),
                new PlannedHeal(62.51, 3, 4, 7485, true, 1002938),
                new PlannedHeal(62.56, 3, 0, 7770, true, 1002938),
                new PlannedHeal(62.60, 3, 7, 7735, true, 1002938),
                new PlannedHeal(63.94, 3, 0, 10007, true, 1002604),
                new PlannedHeal(63.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(64.16, 0, 0, 2362, true, 1302),
                new PlannedHeal(64.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(65.06, 3, 1, 12691, true, 1002938),
                new PlannedHeal(65.06, 3, 6, 7965, true, 1002938),
                new PlannedHeal(65.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(65.10, 3, 5, 7337, true, 1002938),
                new PlannedHeal(65.15, 3, 3, 6806, true, 1002938),
                new PlannedHeal(65.19, 3, 2, 11554, true, 1002938),
                new PlannedHeal(65.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(65.50, 3, 4, 7770, true, 1002938),
                new PlannedHeal(65.55, 3, 0, 7425, true, 1002938),
                new PlannedHeal(65.59, 3, 7, 7426, true, 1002938),
                new PlannedHeal(65.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(65.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(66.71, 3, 3, 8823, false, 37034),
                new PlannedHeal(66.84, 3, 6, 8536, false, 37034),
                new PlannedHeal(66.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(66.97, 3, 5, 8631, false, 37034),
                new PlannedHeal(67.10, 3, 2, 8500, false, 37034),
                new PlannedHeal(67.19, 0, 0, 2362, true, 1302),
                new PlannedHeal(67.24, 3, 4, 8674, false, 37034),
                new PlannedHeal(67.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(67.37, 3, 1, 8340, false, 37034),
                new PlannedHeal(67.51, 3, 7, 8550, false, 37034),
                new PlannedHeal(67.64, 3, 0, 8674, false, 37034),
                new PlannedHeal(67.77, 2, 2, 14242, false, 37010),
                new PlannedHeal(67.91, 2, 5, 22825, false, 37010),
                new PlannedHeal(68.04, 2, 1, 14591, false, 37010),
                new PlannedHeal(68.04, 2, 1, 10562, true, 1003880),
                new PlannedHeal(68.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(68.09, 2, 5, 10590, true, 1003880),
                new PlannedHeal(68.18, 2, 2, 16990, true, 1003880),
                new PlannedHeal(68.18, 2, 3, 23482, false, 37010),
                new PlannedHeal(68.31, 2, 4, 14568, false, 37010),
                new PlannedHeal(68.44, 2, 6, 14140, false, 37010),
                new PlannedHeal(68.49, 2, 4, 10019, true, 1003880),
                new PlannedHeal(68.53, 1, 0, 8201, true, 1002676),
                new PlannedHeal(68.58, 2, 7, 14475, false, 37010),
                new PlannedHeal(68.58, 2, 7, 15692, true, 1003880),
                new PlannedHeal(68.71, 2, 0, 14741, false, 37010),
                new PlannedHeal(68.93, 1, 1, 2331, true, 1302),
                new PlannedHeal(68.93, 3, 0, 9585, true, 1002604),
                new PlannedHeal(70.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(71.07, 2, 1, 16985, true, 1003880),
                new PlannedHeal(71.07, 2, 6, 10488, true, 1003880),
                new PlannedHeal(71.11, 2, 5, 10649, true, 1003880),
                new PlannedHeal(71.16, 2, 3, 10128, true, 1003880),
                new PlannedHeal(71.20, 2, 2, 15412, true, 1003880),
                new PlannedHeal(71.43, 3, 0, 15669, true, 1002604),
                new PlannedHeal(71.51, 2, 4, 15736, true, 1003880),
                new PlannedHeal(71.56, 1, 0, 10517, true, 1002676),
                new PlannedHeal(71.56, 2, 0, 12981, true, 1003880),
                new PlannedHeal(71.60, 2, 7, 9874, true, 1003880),
                new PlannedHeal(71.74, 0, 0, 21303, false, 3632, 9, 0.58),
                new PlannedHeal(72.36, 2, 2, 1451, true, 1302),
                new PlannedHeal(72.98, 3, 3, 1436, true, 1302),
                new PlannedHeal(73.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(73.92, 3, 0, 15836, true, 1002604),
                new PlannedHeal(74.05, 2, 1, 10097, true, 1003880),
                new PlannedHeal(74.05, 2, 6, 9736, true, 1003880),
                new PlannedHeal(74.05, 6, 6, 1617, true, 1302),
                new PlannedHeal(74.10, 2, 5, 10129, true, 1003880),
                new PlannedHeal(74.14, 2, 3, 9803, true, 1003880),
                new PlannedHeal(74.19, 2, 2, 9963, true, 1003880),
                new PlannedHeal(74.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(74.50, 2, 4, 10269, true, 1003880),
                new PlannedHeal(74.55, 1, 0, 9967, true, 1002676),
                new PlannedHeal(74.55, 2, 0, 12303, true, 1003880),
                new PlannedHeal(74.59, 2, 7, 16100, true, 1003880),
                new PlannedHeal(74.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(74.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(75.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(75.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(76.20, 0, 0, 2362, true, 1302),
                new PlannedHeal(76.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(76.28, 2, 2, 27333, false, 16534, 9, 5.12),
                new PlannedHeal(76.42, 2, 5, 27348, false, 16534, 9, 5.26),
                new PlannedHeal(76.55, 2, 1, 27438, false, 16534, 9, 5.39),
                new PlannedHeal(76.69, 2, 3, 28387, false, 16534),
                new PlannedHeal(76.73, 3, 3, 8970, false, 37034),
                new PlannedHeal(76.82, 2, 7, 27909, false, 16534),
                new PlannedHeal(76.87, 3, 5, 5559, false, 37034),
                new PlannedHeal(76.95, 2, 4, 27530, false, 16534),
                new PlannedHeal(77.00, 3, 7, 8966, false, 37034),
                new PlannedHeal(77.04, 2, 1, 10466, true, 1003880),
                new PlannedHeal(77.04, 2, 6, 9803, true, 1003880),
                new PlannedHeal(77.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(77.09, 2, 5, 15827, true, 1003880),
                new PlannedHeal(77.09, 2, 6, 28506, false, 16534),
                new PlannedHeal(77.13, 2, 3, 10357, true, 1003880),
                new PlannedHeal(77.13, 3, 6, 5687, false, 37034),
                new PlannedHeal(77.18, 2, 2, 10592, true, 1003880),
                new PlannedHeal(77.22, 2, 0, 28328, false, 16534),
                new PlannedHeal(77.27, 3, 2, 5757, false, 37034),
                new PlannedHeal(77.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(77.40, 3, 1, 5756, false, 37034),
                new PlannedHeal(77.49, 2, 4, 10488, true, 1003880),
                new PlannedHeal(77.53, 1, 0, 8161, true, 1002676),
                new PlannedHeal(77.53, 2, 0, 10074, true, 1003880),
                new PlannedHeal(77.53, 3, 4, 5624, false, 37034),
                new PlannedHeal(77.58, 2, 7, 9776, true, 1003880),
                new PlannedHeal(77.67, 3, 0, 5751, false, 37034),
                new PlannedHeal(77.93, 7, 7, 1466, true, 1302),
                new PlannedHeal(78.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(78.91, 3, 0, 9641, true, 1002604),
                new PlannedHeal(78.96, 3, 3, 1436, true, 1302),
                new PlannedHeal(79.18, 0, 0, 20592, false, 3632),
                new PlannedHeal(79.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(80.03, 2, 1, 9742, true, 1003880),
                new PlannedHeal(80.03, 2, 6, 10121, true, 1003880),
                new PlannedHeal(80.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(80.12, 2, 5, 10080, true, 1003880),
                new PlannedHeal(80.16, 2, 3, 10580, true, 1003880),
                new PlannedHeal(80.21, 2, 2, 10646, true, 1003880),
                new PlannedHeal(80.30, 4, 4, 1634, true, 1302),
                new PlannedHeal(80.47, 2, 4, 9905, true, 1003880),
                new PlannedHeal(80.56, 2, 0, 10023, true, 1003880),
                new PlannedHeal(80.61, 2, 7, 10261, true, 1003880),
                new PlannedHeal(81.36, 2, 2, 27326, false, 16534, 10, 0.04),
                new PlannedHeal(81.41, 3, 0, 9837, true, 1002604),
                new PlannedHeal(81.50, 2, 5, 28220, false, 16534, 10, 0.18),
                new PlannedHeal(81.63, 2, 1, 28413, false, 16534, 10, 0.31),
                new PlannedHeal(81.76, 2, 3, 27181, false, 16534, 10, 0.44),
                new PlannedHeal(81.90, 2, 7, 44079, false, 16534, 10, 0.58),
                new PlannedHeal(81.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(82.03, 2, 0, 27919, false, 16534, 10, 0.71),
                new PlannedHeal(82.17, 2, 6, 27392, false, 16534, 10, 0.85),
                new PlannedHeal(82.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(82.30, 2, 4, 27495, false, 16534, 10, 0.98),
                new PlannedHeal(83.06, 2, 6, 10629, true, 1003880),
                new PlannedHeal(83.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(83.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(83.55, 2, 0, 9937, true, 1003880),
                new PlannedHeal(83.91, 3, 0, 9681, true, 1002604),
                new PlannedHeal(83.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(83.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(84.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(84.62, 3, 3, 23385, false, 24299),
                new PlannedHeal(84.88, 3, 7, 36066, false, 24299),
                new PlannedHeal(84.98, 3, 3, 1436, true, 1302),
                new PlannedHeal(85.02, 3, 5, 37372, false, 24299),
                new PlannedHeal(85.15, 3, 6, 37000, false, 24299),
                new PlannedHeal(85.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(85.29, 3, 1, 35576, false, 24299),
                new PlannedHeal(85.42, 3, 4, 22874, false, 24299),
                new PlannedHeal(85.47, 3, 0, 5498, true, 1002643),
                new PlannedHeal(85.55, 2, 2, 27211, false, 37010),
                new PlannedHeal(85.55, 3, 2, 36919, false, 24299),
                new PlannedHeal(85.69, 2, 4, 17684, false, 37010),
                new PlannedHeal(85.82, 2, 1, 17216, false, 37010),
                new PlannedHeal(85.95, 2, 7, 17713, false, 37010),
                new PlannedHeal(86.04, 2, 1, 18622, true, 1003880),
                new PlannedHeal(86.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(86.09, 2, 3, 17120, false, 37010),
                new PlannedHeal(86.13, 2, 3, 11726, true, 1003880),
                new PlannedHeal(86.18, 2, 2, 11783, true, 1003880),
                new PlannedHeal(86.22, 2, 6, 27853, false, 37010),
                new PlannedHeal(86.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(86.35, 2, 0, 17161, false, 37010),
                new PlannedHeal(86.44, 3, 0, 15116, true, 1002604),
                new PlannedHeal(86.49, 2, 4, 18852, true, 1003880),
                new PlannedHeal(86.49, 2, 5, 28160, false, 37010),
                new PlannedHeal(86.53, 2, 0, 11882, true, 1003880),
                new PlannedHeal(86.58, 2, 7, 12742, true, 1003880),
                new PlannedHeal(86.93, 7, 7, 1466, true, 1302),
                new PlannedHeal(87.38, 0, 0, 52859, true, 1003902),
                new PlannedHeal(87.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(87.96, 3, 3, 1436, true, 1302),
                new PlannedHeal(88.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(88.85, 3, 0, 9933, true, 1002604),
                new PlannedHeal(88.94, 3, 3, 35001, false, 27524),
                new PlannedHeal(89.07, 2, 1, 12603, true, 1003880),
                new PlannedHeal(89.07, 2, 6, 12340, true, 1003880),
                new PlannedHeal(89.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(89.12, 2, 5, 11909, true, 1003880),
                new PlannedHeal(89.16, 0, 0, 13284, false, 3632),
                new PlannedHeal(89.16, 2, 3, 12204, true, 1003880),
                new PlannedHeal(89.21, 2, 2, 12562, true, 1003880),
                new PlannedHeal(89.21, 3, 7, 34305, false, 27524),
                new PlannedHeal(89.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(89.47, 3, 4, 53581, false, 27524),
                new PlannedHeal(89.52, 2, 4, 11609, true, 1003880),
                new PlannedHeal(89.56, 2, 0, 11957, true, 1003880),
                new PlannedHeal(89.61, 2, 7, 12103, true, 1003880),
                new PlannedHeal(89.61, 3, 2, 55392, false, 27524),
                new PlannedHeal(89.74, 3, 5, 54479, false, 27524),
                new PlannedHeal(89.87, 3, 6, 33712, false, 27524),
                new PlannedHeal(90.59, 3, 0, 15142, true, 1002604),
                new PlannedHeal(92.06, 2, 1, 12635, true, 1003880),
                new PlannedHeal(92.06, 2, 6, 11840, true, 1003880),
                new PlannedHeal(92.10, 2, 5, 18775, true, 1003880),
                new PlannedHeal(92.14, 2, 3, 11974, true, 1003880),
                new PlannedHeal(92.14, 3, 3, 5526, true, 1002938),
                new PlannedHeal(92.19, 2, 2, 19152, true, 1003880),
                new PlannedHeal(92.50, 2, 4, 19087, true, 1003880),
                new PlannedHeal(92.55, 2, 0, 12337, true, 1003880),
                new PlannedHeal(92.55, 3, 0, 5694, true, 1002938),
                new PlannedHeal(92.59, 2, 7, 12328, true, 1003880),
                new PlannedHeal(92.59, 3, 7, 5689, true, 1002938),
                new PlannedHeal(94.37, 3, 3, 5566, false, 37034, 11, -1.87),
                new PlannedHeal(94.51, 3, 7, 5666, false, 37034, 11, -1.74),
                new PlannedHeal(94.64, 3, 0, 5884, false, 37034, 11, -1.60),
                new PlannedHeal(94.77, 3, 1, 5863, false, 37034, 11, -1.47),
                new PlannedHeal(94.91, 3, 5, 5884, false, 37034, 11, -1.34),
                new PlannedHeal(95.04, 2, 1, 20140, true, 1003880),
                new PlannedHeal(95.04, 2, 6, 16679, true, 1003880),
                new PlannedHeal(95.04, 3, 1, 9295, true, 1002938),
                new PlannedHeal(95.04, 3, 4, 5645, false, 37034, 11, -1.20),
                new PlannedHeal(95.04, 3, 6, 7698, true, 1002938),
                new PlannedHeal(95.09, 2, 5, 17401, true, 1003880),
                new PlannedHeal(95.09, 3, 5, 8030, true, 1002938),
                new PlannedHeal(95.13, 2, 3, 17707, true, 1003880),
                new PlannedHeal(95.13, 3, 3, 8172, true, 1002938),
                new PlannedHeal(95.18, 2, 2, 12546, true, 1003880),
                new PlannedHeal(95.18, 3, 2, 5784, false, 37034, 11, -1.07),
                new PlannedHeal(95.18, 3, 2, 5790, true, 1002938),
                new PlannedHeal(95.31, 3, 6, 9185, false, 37034, 11, -0.94),
                new PlannedHeal(95.49, 2, 4, 12062, true, 1003880),
                new PlannedHeal(95.49, 3, 4, 5566, true, 1002938),
                new PlannedHeal(95.53, 2, 0, 12425, true, 1003880),
                new PlannedHeal(95.53, 3, 0, 5734, true, 1002938),
                new PlannedHeal(95.58, 2, 7, 12537, true, 1003880),
                new PlannedHeal(95.58, 3, 7, 5786, true, 1002938),
                new PlannedHeal(96.87, 4, 4, 13591, false, 1000116, 11, 0.62),
                new PlannedHeal(96.96, 3, 3, 1436, true, 1302),
                new PlannedHeal(97.05, 1, 1, 18801, false, 25750, 11, 0.80),
                new PlannedHeal(97.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(97.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(97.23, 3, 0, 9927, true, 1002604),
                new PlannedHeal(98.07, 2, 1, 12695, true, 1003880),
                new PlannedHeal(98.07, 2, 6, 11973, true, 1003880),
                new PlannedHeal(98.07, 3, 1, 5859, true, 1002938),
                new PlannedHeal(98.07, 3, 6, 5526, true, 1002938),
                new PlannedHeal(98.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(98.12, 2, 5, 16590, true, 1003880),
                new PlannedHeal(98.12, 3, 5, 7657, true, 1002938),
                new PlannedHeal(98.16, 2, 3, 17535, true, 1003880),
                new PlannedHeal(98.16, 3, 3, 8093, true, 1002938),
                new PlannedHeal(98.16, 3, 3, 10757, true, 1002620),
                new PlannedHeal(98.20, 2, 2, 33676, false, 131, 11, 1.96),
                new PlannedHeal(98.20, 2, 2, 12150, true, 1003880),
                new PlannedHeal(98.20, 3, 2, 5608, true, 1002938),
                new PlannedHeal(98.25, 0, 0, 35641, false, 3643, 11, 2.00),
                new PlannedHeal(98.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(98.34, 2, 4, 35365, false, 131, 11, 2.09),
                new PlannedHeal(98.47, 2, 5, 33928, false, 131, 11, 2.23),
                new PlannedHeal(98.52, 2, 4, 12028, true, 1003880),
                new PlannedHeal(98.52, 3, 4, 5551, true, 1002938),
                new PlannedHeal(98.56, 2, 0, 12035, true, 1003880),
                new PlannedHeal(98.56, 3, 0, 5554, true, 1002938),
                new PlannedHeal(98.56, 3, 0, 7383, true, 1002620),
                new PlannedHeal(98.61, 2, 6, 35231, false, 131),
                new PlannedHeal(98.61, 2, 7, 11965, true, 1003880),
                new PlannedHeal(98.61, 3, 7, 5522, true, 1002938),
                new PlannedHeal(98.61, 3, 7, 7340, true, 1002620),
                new PlannedHeal(98.74, 2, 1, 35540, false, 131),
                new PlannedHeal(98.96, 7, 7, 1466, true, 1302),
                new PlannedHeal(99.01, 2, 7, 34747, false, 131),
                new PlannedHeal(99.14, 2, 3, 34946, false, 131),
                new PlannedHeal(99.19, 2, 2, 23332, false, 3571),
                new PlannedHeal(99.32, 2, 4, 22521, false, 3571),
                new PlannedHeal(99.36, 2, 2, 1451, true, 1302),
                new PlannedHeal(99.45, 2, 6, 22842, false, 3571),
                new PlannedHeal(99.72, 2, 5, 23282, false, 3571),
                new PlannedHeal(99.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(99.99, 2, 7, 40927, false, 3571),
                new PlannedHeal(100.08, 3, 3, 6116, false, 37034, 12, -1.96),
                new PlannedHeal(100.12, 2, 3, 25232, false, 3571, 12, -1.92),
                new PlannedHeal(100.21, 3, 7, 6155, false, 37034, 12, -1.83),
                new PlannedHeal(100.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(100.34, 3, 0, 6359, false, 37034, 12, -1.70),
                new PlannedHeal(100.48, 3, 1, 6345, false, 37034, 12, -1.56),
                new PlannedHeal(100.61, 3, 6, 6177, false, 37034, 12, -1.43),
                new PlannedHeal(100.74, 3, 5, 6442, false, 37034, 12, -1.30),
                new PlannedHeal(100.88, 3, 4, 6452, false, 37034, 12, -1.16),
                new PlannedHeal(101.01, 3, 2, 6392, false, 37034, 12, -1.03),
                new PlannedHeal(101.05, 2, 6, 13752, true, 1003880),
                new PlannedHeal(101.05, 3, 1, 5671, true, 1002938),
                new PlannedHeal(101.05, 3, 1, 7539, true, 1002620),
                new PlannedHeal(101.05, 3, 6, 6347, true, 1002938),
                new PlannedHeal(101.05, 3, 6, 8437, true, 1002620),
                new PlannedHeal(101.10, 2, 5, 14283, true, 1003880),
                new PlannedHeal(101.10, 3, 5, 6592, true, 1002938),
                new PlannedHeal(101.10, 3, 5, 8762, true, 1002620),
                new PlannedHeal(101.14, 3, 3, 5799, true, 1002938),
                new PlannedHeal(101.14, 3, 3, 7709, true, 1002620),
                new PlannedHeal(101.19, 3, 2, 5600, true, 1002938),
                new PlannedHeal(101.19, 3, 2, 7443, true, 1002620),
                new PlannedHeal(101.50, 3, 4, 7152, true, 1002938),
                new PlannedHeal(101.50, 3, 4, 9507, true, 1002620),
                new PlannedHeal(101.55, 3, 0, 5674, true, 1002938),
                new PlannedHeal(101.55, 3, 0, 7542, true, 1002620),
                new PlannedHeal(101.59, 3, 7, 7508, true, 1002938),
                new PlannedHeal(101.59, 3, 7, 9980, true, 1002620),
                new PlannedHeal(103.24, 3, 3, 6461, false, 37034, 12, 1.20),
                new PlannedHeal(103.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(103.38, 3, 1, 9940, false, 37034, 12, 1.34),
                new PlannedHeal(103.51, 3, 6, 6310, false, 37034, 12, 1.47),
                new PlannedHeal(103.64, 3, 2, 6404, false, 37034, 12, 1.60),
                new PlannedHeal(103.77, 3, 4, 6475, false, 37034, 12, 1.74),
                new PlannedHeal(103.91, 3, 0, 6199, false, 37034, 12, 1.87),
                new PlannedHeal(104.04, 2, 1, 14611, true, 1003904),
                new PlannedHeal(104.04, 2, 6, 14732, true, 1003904),
                new PlannedHeal(104.04, 3, 1, 6430, true, 1002938),
                new PlannedHeal(104.04, 3, 1, 8547, true, 1002620),
                new PlannedHeal(104.04, 3, 5, 6248, false, 37034, 12, 2.00),
                new PlannedHeal(104.04, 3, 6, 6484, true, 1002938),
                new PlannedHeal(104.04, 3, 6, 8619, true, 1002620),
                new PlannedHeal(104.09, 2, 5, 14719, true, 1003904),
                new PlannedHeal(104.09, 3, 5, 6478, true, 1002938),
                new PlannedHeal(104.09, 3, 5, 8610, true, 1002620),
                new PlannedHeal(104.13, 2, 3, 15015, true, 1003904),
                new PlannedHeal(104.13, 3, 3, 6608, true, 1002938),
                new PlannedHeal(104.13, 3, 3, 8783, true, 1002620),
                new PlannedHeal(104.18, 2, 2, 12864, true, 1003904),
                new PlannedHeal(104.18, 3, 2, 5662, true, 1002938),
                new PlannedHeal(104.18, 3, 2, 7526, true, 1002620),
                new PlannedHeal(104.18, 3, 7, 6378, false, 37034, 12, 2.14),
                new PlannedHeal(104.49, 2, 4, 15607, true, 1003904),
                new PlannedHeal(104.49, 3, 4, 6868, true, 1002938),
                new PlannedHeal(104.49, 3, 4, 9130, true, 1002620),
                new PlannedHeal(104.53, 2, 0, 12797, true, 1003904),
                new PlannedHeal(104.53, 3, 0, 5632, true, 1002938),
                new PlannedHeal(104.53, 3, 0, 7486, true, 1002620),
                new PlannedHeal(104.58, 2, 7, 20785, true, 1003904),
                new PlannedHeal(104.58, 3, 7, 9147, true, 1002938),
                new PlannedHeal(104.58, 3, 7, 12159, true, 1002620),
                new PlannedHeal(107.07, 2, 1, 16695, true, 1003904),
                new PlannedHeal(107.07, 2, 6, 12881, true, 1003904),
                new PlannedHeal(107.07, 3, 1, 7347, true, 1002938),
                new PlannedHeal(107.07, 3, 1, 9766, true, 1002620),
                new PlannedHeal(107.07, 3, 6, 5668, true, 1002938),
                new PlannedHeal(107.07, 3, 6, 7535, true, 1002620),
                new PlannedHeal(107.12, 2, 5, 14698, true, 1003904),
                new PlannedHeal(107.12, 3, 5, 6468, true, 1002938),
                new PlannedHeal(107.12, 3, 5, 8598, true, 1002620),
                new PlannedHeal(107.16, 2, 3, 15201, true, 1003904),
                new PlannedHeal(107.16, 3, 3, 8892, true, 1002620),
                new PlannedHeal(107.21, 2, 2, 13115, true, 1003904),
                new PlannedHeal(107.21, 3, 2, 5771, true, 1002938),
                new PlannedHeal(107.21, 3, 2, 7672, true, 1002620),
                new PlannedHeal(107.47, 2, 4, 16663, true, 1003904),
                new PlannedHeal(107.47, 3, 4, 7333, true, 1002938),
                new PlannedHeal(107.47, 3, 4, 9748, true, 1002620),
                new PlannedHeal(107.56, 2, 0, 12615, true, 1003904),
                new PlannedHeal(107.56, 3, 0, 7380, true, 1002620),
                new PlannedHeal(107.61, 2, 7, 17213, true, 1003904),
                new PlannedHeal(107.61, 3, 7, 10070, true, 1002620),
                new PlannedHeal(109.17, 0, 0, 2362, true, 1302),
                new PlannedHeal(109.52, -1, 0, 39189, false, 25863, 13, 0.76),
                new PlannedHeal(109.66, -1, 2, 24955, false, 25863, 13, 0.89),
                new PlannedHeal(109.79, -1, 4, 25053, false, 25863, 13, 1.02),
                new PlannedHeal(110.06, -1, 7, 24602, false, 25863, 13, 1.29),
                new PlannedHeal(110.06, 2, 1, 12837, true, 1003904),
                new PlannedHeal(110.06, 2, 6, 13170, true, 1003904),
                new PlannedHeal(110.06, 3, 1, 7510, true, 1002620),
                new PlannedHeal(110.06, 3, 6, 7705, true, 1002620),
                new PlannedHeal(110.10, 2, 5, 12779, true, 1003904),
                new PlannedHeal(110.10, 3, 5, 7476, true, 1002620),
                new PlannedHeal(110.15, 2, 3, 18032, true, 1003904),
                new PlannedHeal(110.15, 3, 3, 10548, true, 1002620),
                new PlannedHeal(110.19, 2, 2, 15848, true, 1003904),
                new PlannedHeal(110.19, 3, 2, 9271, true, 1002620),
                new PlannedHeal(110.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(110.51, 2, 4, 13183, true, 1003904),
                new PlannedHeal(110.51, 3, 4, 7712, true, 1002620),
                new PlannedHeal(110.55, 2, 0, 12863, true, 1003904),
                new PlannedHeal(110.55, 3, 0, 7525, true, 1002620),
                new PlannedHeal(110.59, 2, 7, 12955, true, 1003904),
                new PlannedHeal(110.59, 3, 7, 7579, true, 1002620),
                new PlannedHeal(110.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(110.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(111.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(111.53, -1, 1, 23795, false, 25863, 13, 2.76),
                new PlannedHeal(111.66, -1, 6, 25067, false, 25863, 13, 2.89),
                new PlannedHeal(111.80, -1, 4, 24941, false, 25863, 13, 3.03),
                new PlannedHeal(111.93, -1, 0, 24049, false, 25863, 13, 3.16),
                new PlannedHeal(111.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(112.06, -1, 2, 38104, false, 25863, 13, 3.30),
                new PlannedHeal(112.33, -1, 7, 23975, false, 25863, 13, 3.56),
                new PlannedHeal(112.47, -1, 3, 24388, false, 25863, 13, 3.70),
                new PlannedHeal(113.04, 2, 1, 12596, true, 1003904),
                new PlannedHeal(113.04, 2, 6, 17584, true, 1003904),
                new PlannedHeal(113.04, 3, 1, 7368, true, 1002620),
                new PlannedHeal(113.04, 3, 6, 10286, true, 1002620),
                new PlannedHeal(113.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(113.09, 2, 5, 15212, true, 1003904),
                new PlannedHeal(113.09, 3, 5, 8899, true, 1002620),
                new PlannedHeal(113.09, 5, 5, 2849, true, 1002598),
                new PlannedHeal(113.13, 2, 3, 13303, true, 1003904),
                new PlannedHeal(113.18, 2, 2, 15395, true, 1003904),
                new PlannedHeal(113.18, 3, 2, 9006, true, 1002620),
                new PlannedHeal(113.49, 2, 4, 17401, true, 1003904),
                new PlannedHeal(113.49, 3, 4, 10179, true, 1002620),
                new PlannedHeal(113.53, 2, 0, 21335, true, 1003904),
                new PlannedHeal(113.58, 2, 7, 13021, true, 1003904),
                new PlannedHeal(113.71, 3, 3, 6164, false, 37034, 14, -0.31),
                new PlannedHeal(113.85, 3, 1, 10023, false, 37034, 14, -0.18),
                new PlannedHeal(113.98, 3, 4, 6460, false, 37034, 14, -0.04),
                new PlannedHeal(114.11, 3, 0, 9963, false, 37034, 14, 0.09),
                new PlannedHeal(114.25, 3, 2, 6304, false, 37034, 14, 0.22),
                new PlannedHeal(114.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(114.83, -1, 6, 35706, false, 25863, 14, 0.80),
                new PlannedHeal(114.96, -1, 4, 21746, false, 25863, 14, 0.93),
                new PlannedHeal(114.96, 3, 3, 1436, true, 1302),
                new PlannedHeal(115.09, -1, 1, 35054, false, 25863, 14, 1.07),
                new PlannedHeal(115.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(115.23, -1, 2, 35274, false, 25863, 14, 1.20),
                new PlannedHeal(115.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(115.36, -1, 0, 36541, false, 25863, 14, 1.34),
                new PlannedHeal(115.36, 2, 2, 23063, false, 16534, 14, 1.34),
                new PlannedHeal(115.45, 3, 3, 22648, false, 24299, 14, 1.43),
                new PlannedHeal(115.49, -1, 3, 22102, false, 25863, 14, 1.47),
                new PlannedHeal(115.63, 2, 3, 23572, false, 16534, 14, 1.60),
                new PlannedHeal(115.72, 3, 2, 23009, false, 24299, 14, 1.69),
                new PlannedHeal(115.90, 2, 4, 23138, false, 16534, 14, 1.87),
                new PlannedHeal(115.99, 3, 4, 37100, false, 24299, 14, 1.96),
                new PlannedHeal(116.03, 2, 1, 13341, true, 1003904),
                new PlannedHeal(116.03, 2, 6, 12289, true, 1003904),
                new PlannedHeal(116.12, 2, 5, 13159, true, 1003904),
                new PlannedHeal(116.12, 5, 5, 2464, true, 1002598),
                new PlannedHeal(116.16, 2, 3, 12723, true, 1003904),
                new PlannedHeal(116.21, 2, 2, 20053, true, 1003904),
                new PlannedHeal(116.48, 2, 4, 13206, true, 1003904),
                new PlannedHeal(116.57, 2, 0, 12270, true, 1003904),
                new PlannedHeal(116.61, 2, 7, 12832, true, 1003904),
                new PlannedHeal(116.97, 7, 7, 1466, true, 1302),
                new PlannedHeal(118.21, 5, 5, 1628, true, 1302),
                new PlannedHeal(118.88, 2, 2, 14373, false, 37010),
                new PlannedHeal(119.02, 2, 3, 14334, false, 37010),
                new PlannedHeal(119.11, 5, 5, 2337, true, 1002598),
                new PlannedHeal(119.15, 2, 3, 10181, true, 1003880),
                new PlannedHeal(119.15, 2, 4, 14616, false, 37010),
                new PlannedHeal(119.20, 2, 2, 9657, true, 1003880),
                new PlannedHeal(119.28, 2, 0, 22947, false, 37010),
                new PlannedHeal(119.42, 2, 1, 14278, false, 37010),
                new PlannedHeal(119.51, 2, 4, 10002, true, 1003880),
                new PlannedHeal(119.55, 2, 0, 9970, true, 1003880),
                new PlannedHeal(119.55, 2, 6, 23668, false, 37010),
                new PlannedHeal(119.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(121.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(122.05, 2, 1, 10388, true, 1003880),
                new PlannedHeal(122.05, 2, 6, 16436, true, 1003880),
                new PlannedHeal(122.09, 5, 5, 2359, true, 1002598),
                new PlannedHeal(122.14, 2, 3, 9739, true, 1003880),
                new PlannedHeal(122.18, 2, 2, 16243, true, 1003880),
                new PlannedHeal(122.49, 2, 4, 15934, true, 1003880),
                new PlannedHeal(122.54, 2, 0, 10228, true, 1003880),
                new PlannedHeal(122.94, 7, 7, 1466, true, 1302),
                new PlannedHeal(124.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(124.99, -1, 5, 36124, false, 25864),
                new PlannedHeal(125.03, 2, 1, 10286, true, 1003880),
                new PlannedHeal(125.03, 2, 6, 9695, true, 1003880),
                new PlannedHeal(125.12, -1, 7, 22096, false, 25864),
                new PlannedHeal(125.12, 5, 5, 2355, true, 1002598),
                new PlannedHeal(125.16, 2, 3, 10242, true, 1003880),
                new PlannedHeal(125.21, 2, 2, 10453, true, 1003880),
                new PlannedHeal(125.48, 2, 4, 10375, true, 1003880),
                new PlannedHeal(125.57, 2, 0, 16008, true, 1003880),
                new PlannedHeal(125.97, 7, 7, 1466, true, 1302),
                new PlannedHeal(127.26, 5, 5, 1628, true, 1302),
                new PlannedHeal(128.06, 2, 1, 10279, true, 1003880),
                new PlannedHeal(128.06, 2, 6, 10334, true, 1003880),
                new PlannedHeal(128.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(128.15, 2, 3, 10561, true, 1003880),
                new PlannedHeal(128.19, 2, 2, 9723, true, 1003880),
                new PlannedHeal(128.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(128.50, 2, 4, 16096, true, 1003880),
                new PlannedHeal(128.55, 2, 0, 9937, true, 1003880),
                new PlannedHeal(128.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(128.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(129.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(129.48, 2, 2, 14344, false, 37010, 15, 1.60),
                new PlannedHeal(129.62, 2, 5, 14836, false, 37010, 15, 1.74),
                new PlannedHeal(129.75, 2, 6, 14424, false, 37010, 15, 1.87),
                new PlannedHeal(129.80, 3, 3, 5797, false, 37034, 15, 1.92),
                new PlannedHeal(129.89, 2, 0, 14127, false, 37010, 15, 2.00),
                new PlannedHeal(129.93, 3, 6, 5602, false, 37034, 15, 2.05),
                new PlannedHeal(129.98, 3, 3, 1436, true, 1302),
                new PlannedHeal(130.02, 2, 7, 14390, false, 37010, 15, 2.14),
                new PlannedHeal(130.07, 3, 7, 5846, false, 37034, 15, 2.18),
                new PlannedHeal(130.15, 2, 4, 14600, false, 37010, 15, 2.27),
                new PlannedHeal(130.20, 0, 0, 2362, true, 1302),
                new PlannedHeal(130.20, 3, 4, 5636, false, 37034, 15, 2.32),
                new PlannedHeal(130.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(130.29, 2, 3, 14777, false, 37010),
                new PlannedHeal(130.33, 3, 5, 5794, false, 37034),
                new PlannedHeal(130.42, 2, 1, 23210, false, 37010),
                new PlannedHeal(130.47, 3, 2, 9202, false, 37034),
                new PlannedHeal(130.60, 3, 0, 5635, false, 37034),
                new PlannedHeal(130.74, 3, 1, 5594, false, 37034),
                new PlannedHeal(131.05, 2, 1, 10486, true, 1003880),
                new PlannedHeal(131.05, 2, 6, 11781, true, 1003880),
                new PlannedHeal(131.05, 3, 6, 6602, true, 1002938),
                new PlannedHeal(131.05, 6, 6, 1617, true, 1302),
                new PlannedHeal(131.09, 2, 5, 10515, true, 1003880),
                new PlannedHeal(131.09, 3, 5, 5893, true, 1002938),
                new PlannedHeal(131.13, 2, 3, 12488, true, 1003880),
                new PlannedHeal(131.13, 3, 3, 6998, true, 1002938),
                new PlannedHeal(131.18, 2, 2, 10383, true, 1003880),
                new PlannedHeal(131.18, 3, 2, 5819, true, 1002938),
                new PlannedHeal(131.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(131.49, 2, 4, 10138, true, 1003880),
                new PlannedHeal(131.49, 3, 4, 5681, true, 1002938),
                new PlannedHeal(131.54, 2, 0, 12206, true, 1003880),
                new PlannedHeal(131.54, 3, 0, 6840, true, 1002938),
                new PlannedHeal(131.58, 2, 7, 10025, true, 1003880),
                new PlannedHeal(131.58, 3, 7, 5618, true, 1002938),
                new PlannedHeal(131.94, 7, 7, 1466, true, 1302),
                new PlannedHeal(132.29, 3, 3, 5704, false, 37034, 16, -1.56),
                new PlannedHeal(132.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(132.43, 3, 2, 5623, false, 37034, 16, -1.43),
                new PlannedHeal(132.56, 3, 4, 5872, false, 37034, 16, -1.29),
                new PlannedHeal(132.96, 3, 7, 9333, false, 37034, 16, -0.89),
                new PlannedHeal(133.09, 3, 6, 8974, false, 37034, 16, -0.76),
                new PlannedHeal(133.23, 5, 5, 1628, true, 1302),
                new PlannedHeal(133.36, 3, 2, 19566, false, 24301, 16, -0.49),
                new PlannedHeal(133.40, 2, 7, 41580, false, 3570, 16, -0.45),
                new PlannedHeal(133.76, 3, 4, 19663, false, 24301, 16, -0.09),
                new PlannedHeal(133.90, 3, 7, 19774, false, 24301, 16, 0.04),
                new PlannedHeal(134.03, 2, 1, 10171, true, 1003880),
                new PlannedHeal(134.03, 2, 6, 13837, true, 1003880),
                new PlannedHeal(134.03, 3, 1, 5700, true, 1002938),
                new PlannedHeal(134.03, 3, 6, 20488, false, 24301, 16, 0.18),
                new PlannedHeal(134.03, 3, 6, 7754, true, 1002938),
                new PlannedHeal(134.12, 2, 5, 12098, true, 1003880),
                new PlannedHeal(134.12, 3, 5, 6780, true, 1002938),
                new PlannedHeal(134.16, 2, 3, 9721, true, 1003880),
                new PlannedHeal(134.16, 3, 3, 5448, true, 1002938),
                new PlannedHeal(134.21, 2, 2, 12248, true, 1003880),
                new PlannedHeal(134.21, 3, 2, 6864, true, 1002938),
                new PlannedHeal(134.48, 2, 4, 10068, true, 1003880),
                new PlannedHeal(134.48, 3, 4, 5642, true, 1002938),
                new PlannedHeal(134.52, 3, 1, 17138, false, 24291, 16, 0.67),
                new PlannedHeal(134.56, 2, 0, 11761, true, 1003880),
                new PlannedHeal(134.56, 3, 0, 6591, true, 1002938),
                new PlannedHeal(134.61, 2, 7, 10240, true, 1003880),
                new PlannedHeal(134.61, 3, 7, 5739, true, 1002938),
                new PlannedHeal(135.32, 1, 1, 19377, false, 3540, 16, 1.47),
                new PlannedHeal(135.37, 2, 2, 1451, true, 1302),
                new PlannedHeal(135.45, 1, 0, 19257, false, 3540, 16, 1.60),
                new PlannedHeal(135.59, 1, 3, 16752, false, 3540, 16, 1.74),
                new PlannedHeal(135.72, 1, 4, 17608, false, 3540, 16, 1.87),
                new PlannedHeal(135.86, 1, 2, 28145, false, 3540),
                new PlannedHeal(135.99, 1, 6, 28100, false, 3540),
                new PlannedHeal(136.12, 1, 7, 16656, false, 3540),
                new PlannedHeal(136.26, 5, 5, 1628, true, 1302),
                new PlannedHeal(137.06, 1, 1, 15156, true, 1002676),
                new PlannedHeal(137.06, 2, 1, 12313, true, 1003880),
                new PlannedHeal(137.06, 2, 6, 14438, true, 1003880),
                new PlannedHeal(137.06, 3, 1, 6901, true, 1002938),
                new PlannedHeal(137.06, 3, 6, 8092, true, 1002938),
                new PlannedHeal(137.10, 2, 5, 10300, true, 1003880),
                new PlannedHeal(137.10, 3, 5, 5773, true, 1002938),
                new PlannedHeal(137.15, 2, 3, 9905, true, 1003880),
                new PlannedHeal(137.15, 3, 3, 5551, true, 1002938),
                new PlannedHeal(137.19, 2, 2, 12400, true, 1003880),
                new PlannedHeal(137.19, 3, 2, 6950, true, 1002938),
                new PlannedHeal(137.50, 2, 4, 13958, true, 1003880),
                new PlannedHeal(137.50, 3, 4, 7823, true, 1002938),
                new PlannedHeal(137.55, 2, 0, 14148, true, 1003880),
                new PlannedHeal(137.55, 3, 0, 7929, true, 1002938),
                new PlannedHeal(137.59, 2, 7, 10485, true, 1003880),
                new PlannedHeal(137.59, 3, 7, 5876, true, 1002938),
                new PlannedHeal(140.04, 1, 1, 12474, true, 1002676),
                new PlannedHeal(140.04, 2, 1, 10134, true, 1003880),
                new PlannedHeal(140.04, 2, 6, 10423, true, 1003880),
                new PlannedHeal(140.04, 3, 1, 5680, true, 1002938),
                new PlannedHeal(140.04, 3, 6, 5841, true, 1002938),
                new PlannedHeal(140.09, 2, 5, 10555, true, 1003880),
                new PlannedHeal(140.09, 3, 5, 5916, true, 1002938),
                new PlannedHeal(140.13, 2, 3, 10057, true, 1003880),
                new PlannedHeal(140.13, 3, 3, 5637, true, 1002938),
                new PlannedHeal(140.18, 2, 2, 10568, true, 1003880),
                new PlannedHeal(140.18, 3, 2, 5922, true, 1002938),
                new PlannedHeal(140.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(140.49, 2, 4, 13942, true, 1003880),
                new PlannedHeal(140.49, 3, 4, 7814, true, 1002938),
                new PlannedHeal(140.53, 2, 0, 10243, true, 1003880),
                new PlannedHeal(140.53, 3, 0, 5740, true, 1002938),
                new PlannedHeal(140.58, 2, 7, 9899, true, 1003880),
                new PlannedHeal(140.58, 3, 7, 5547, true, 1002938),
                new PlannedHeal(143.07, 1, 1, 18425, true, 1002676),
                new PlannedHeal(143.07, 2, 1, 14969, true, 1003880),
                new PlannedHeal(143.07, 2, 6, 12039, true, 1003880),
                new PlannedHeal(143.07, 3, 1, 8389, true, 1002938),
                new PlannedHeal(143.07, 3, 6, 6747, true, 1002938),
                new PlannedHeal(143.12, 2, 5, 10489, true, 1003880),
                new PlannedHeal(143.12, 3, 5, 5879, true, 1002938),
                new PlannedHeal(143.16, 2, 3, 9918, true, 1003880),
                new PlannedHeal(143.16, 3, 3, 5558, true, 1002938),
                new PlannedHeal(143.21, 2, 2, 10282, true, 1003880),
                new PlannedHeal(143.21, 3, 2, 5762, true, 1002938),
                new PlannedHeal(143.30, 4, 4, 1634, true, 1302),
                new PlannedHeal(143.47, 2, 4, 13793, true, 1003880),
                new PlannedHeal(143.47, 3, 4, 7731, true, 1002938),
                new PlannedHeal(143.56, 2, 0, 13696, true, 1003880),
                new PlannedHeal(143.56, 3, 0, 7675, true, 1002938),
                new PlannedHeal(143.61, 2, 7, 9800, true, 1003880),
                new PlannedHeal(143.61, 3, 7, 5493, true, 1002938),
                new PlannedHeal(144.95, 3, 3, 1436, true, 1302),
                new PlannedHeal(145.17, 0, 0, 1716, true, 1302),
                new PlannedHeal(145.26, 5, 5, 1628, true, 1302),
                new PlannedHeal(146.06, 1, 1, 17701, true, 1002676),
                new PlannedHeal(146.06, 3, 1, 8059, true, 1002938),
                new PlannedHeal(146.06, 6, 6, 1617, true, 1302),
                new PlannedHeal(146.28, 4, 4, 1634, true, 1302),
                new PlannedHeal(146.90, 3, 3, 5815, false, 37034),
                new PlannedHeal(146.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(146.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(147.04, 2, 0, 7230, true, 1001911),
                new PlannedHeal(147.04, 2, 1, 11543, true, 1001911),
                new PlannedHeal(147.04, 2, 2, 6430, true, 1001911),
                new PlannedHeal(147.04, 2, 3, 6474, true, 1001911),
                new PlannedHeal(147.04, 2, 4, 10016, true, 1001911),
                new PlannedHeal(147.04, 2, 5, 6377, true, 1001911),
                new PlannedHeal(147.04, 2, 7, 6510, true, 1001911),
                new PlannedHeal(147.04, 3, 4, 5861, false, 37034),
                new PlannedHeal(147.17, 3, 1, 10478, false, 37034),
                new PlannedHeal(147.30, 3, 7, 5616, false, 37034),
                new PlannedHeal(147.44, 3, 0, 6676, false, 37034),
                new PlannedHeal(147.57, 3, 5, 5792, false, 37034),
                new PlannedHeal(147.70, 3, 6, 5808, false, 37034),
                new PlannedHeal(147.84, 3, 2, 5742, false, 37034),
                new PlannedHeal(147.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(148.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(149.04, 1, 1, 14136, true, 1002676),
                new PlannedHeal(149.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(149.18, 2, 0, 7287, true, 1001911),
                new PlannedHeal(149.18, 2, 1, 7417, true, 1001911),
                new PlannedHeal(149.18, 2, 2, 6314, true, 1001911),
                new PlannedHeal(149.18, 2, 3, 6250, true, 1001911),
                new PlannedHeal(149.18, 2, 4, 6468, true, 1001911),
                new PlannedHeal(149.18, 2, 5, 6221, true, 1001911),
                new PlannedHeal(149.18, 2, 6, 6311, true, 1001911),
                new PlannedHeal(149.18, 2, 7, 10305, true, 1001911),
                new PlannedHeal(149.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(149.93, 7, 7, 1466, true, 1302),
                new PlannedHeal(149.98, 3, 3, 29466, false, 24310),
                new PlannedHeal(150.11, 3, 4, 18939, false, 24310),
                new PlannedHeal(150.25, 3, 0, 21803, false, 24310),
                new PlannedHeal(150.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(150.38, 3, 5, 18729, false, 24310),
                new PlannedHeal(150.51, 3, 7, 19148, false, 24310),
                new PlannedHeal(150.65, 3, 6, 29852, false, 24310),
                new PlannedHeal(150.78, 3, 2, 18375, false, 24310),
                new PlannedHeal(150.92, 3, 1, 21492, false, 24310),
                new PlannedHeal(151.50, 3, 0, 12467, true, 1002604),
                new PlannedHeal(152.07, 1, 1, 22113, true, 1002676),
                new PlannedHeal(152.21, 2, 0, 7333, true, 1001911),
                new PlannedHeal(152.21, 2, 1, 7476, true, 1001911),
                new PlannedHeal(152.21, 2, 2, 6513, true, 1001911),
                new PlannedHeal(152.21, 2, 3, 6463, true, 1001911),
                new PlannedHeal(152.21, 2, 4, 6376, true, 1001911),
                new PlannedHeal(152.21, 2, 5, 6334, true, 1001911),
                new PlannedHeal(152.21, 2, 6, 6513, true, 1001911),
                new PlannedHeal(152.21, 2, 7, 10120, true, 1001911),
                new PlannedHeal(155.05, 1, 1, 13413, true, 1002676),
                new PlannedHeal(155.05, 6, 6, 1617, true, 1302),
                new PlannedHeal(155.19, 2, 0, 6293, true, 1001911),
                new PlannedHeal(155.19, 2, 1, 9944, true, 1001911),
                new PlannedHeal(155.19, 2, 2, 6303, true, 1001911),
                new PlannedHeal(155.19, 2, 3, 10300, true, 1001911),
                new PlannedHeal(155.19, 2, 4, 6376, true, 1001911),
                new PlannedHeal(155.19, 2, 5, 10235, true, 1001911),
                new PlannedHeal(155.19, 2, 6, 6411, true, 1001911),
                new PlannedHeal(155.19, 2, 7, 6361, true, 1001911),
                new PlannedHeal(155.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(155.77, 3, 3, 6271, false, 37034, 19, 2.09),
                new PlannedHeal(155.90, 3, 4, 6341, false, 37034, 19, 2.23),
                new PlannedHeal(155.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(156.03, 3, 2, 6131, false, 37034, 19, 2.36),
                new PlannedHeal(156.17, 3, 7, 6156, false, 37034, 19, 2.50),
                new PlannedHeal(156.30, 3, 0, 6465, false, 37034, 19, 2.63),
                new PlannedHeal(156.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(156.44, 3, 6, 6187, false, 37034, 19, 2.76),
                new PlannedHeal(156.48, 2, 2, 25852, false, 3571, 19, 2.81),
                new PlannedHeal(156.57, 3, 5, 10028, false, 37034, 19, 2.89),
                new PlannedHeal(156.75, 2, 7, 25560, false, 3571, 19, 3.07),
                new PlannedHeal(156.88, 2, 3, 25966, false, 3571, 19, 3.21),
                new PlannedHeal(157.01, 2, 6, 25439, false, 3571, 19, 3.34),
                new PlannedHeal(157.15, 2, 4, 25076, false, 3571, 19, 3.47),
                new PlannedHeal(157.19, 0, 0, 2362, true, 1302),
                new PlannedHeal(157.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(157.28, 2, 5, 24931, false, 3571, 19, 3.61),
                new PlannedHeal(157.42, 2, 1, 25152, false, 3571, 19, 3.74),
                new PlannedHeal(157.73, 2, 2, 25202, false, 16534, 19, 4.05),
                new PlannedHeal(157.73, 2, 2, 12561, true, 1001219),
                new PlannedHeal(157.86, 2, 0, 25336, false, 16534, 19, 4.19),
                new PlannedHeal(157.86, 2, 0, 20235, true, 1001219),
                new PlannedHeal(158.00, 2, 7, 24801, false, 16534, 19, 4.32),
                new PlannedHeal(158.00, 2, 7, 12951, true, 1001219),
                new PlannedHeal(158.04, 1, 1, 20620, true, 1002676),
                new PlannedHeal(158.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(158.13, 2, 3, 24926, false, 16534, 19, 4.46),
                new PlannedHeal(158.13, 2, 3, 19815, true, 1001219),
                new PlannedHeal(158.18, 2, 0, 6342, true, 1001911),
                new PlannedHeal(158.18, 2, 1, 6393, true, 1001911),
                new PlannedHeal(158.18, 2, 2, 6475, true, 1001911),
                new PlannedHeal(158.18, 2, 3, 6298, true, 1001911),
                new PlannedHeal(158.18, 2, 4, 6433, true, 1001911),
                new PlannedHeal(158.18, 2, 5, 10155, true, 1001911),
                new PlannedHeal(158.18, 2, 6, 10252, true, 1001911),
                new PlannedHeal(158.18, 2, 7, 6278, true, 1001911),
                new PlannedHeal(158.26, 2, 6, 24684, false, 16534, 19, 4.59),
                new PlannedHeal(158.26, 2, 6, 13026, true, 1001219),
                new PlannedHeal(158.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(158.40, 2, 4, 25128, false, 16534, 19, 4.72),
                new PlannedHeal(158.40, 2, 4, 20455, true, 1001219),
                new PlannedHeal(158.49, 3, 3, 6149, false, 37034, 19, 4.81),
                new PlannedHeal(158.53, 2, 5, 25204, false, 16534, 19, 4.86),
                new PlannedHeal(158.53, 2, 5, 12753, true, 1001219),
                new PlannedHeal(158.62, 3, 4, 6374, false, 37034, 19, 4.95),
                new PlannedHeal(158.67, 2, 1, 13244, true, 1001219),
                new PlannedHeal(158.75, 3, 2, 10299, false, 37034, 19, 5.08),
                new PlannedHeal(158.89, 3, 7, 10084, false, 37034, 19, 5.21),
                new PlannedHeal(159.02, 3, 0, 9898, false, 37034, 20, -1.79),
                new PlannedHeal(159.16, 3, 5, 6443, false, 37034, 20, -1.65),
                new PlannedHeal(159.29, 3, 6, 6190, false, 37034, 20, -1.52),
                new PlannedHeal(159.42, 3, 1, 10243, false, 37034, 20, -1.38),
                new PlannedHeal(160.72, 4, 4, 13758, false, 1000116, 20, -0.09),
                new PlannedHeal(161.07, 3, 1, 6485, true, 1002938),
                new PlannedHeal(161.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(161.16, 3, 3, 6510, true, 1002938),
                new PlannedHeal(161.21, 2, 0, 6376, true, 1001911),
                new PlannedHeal(161.21, 2, 1, 6186, true, 1001911),
                new PlannedHeal(161.21, 2, 2, 6376, true, 1001911),
                new PlannedHeal(161.21, 2, 3, 6198, true, 1001911),
                new PlannedHeal(161.21, 2, 4, 6201, true, 1001911),
                new PlannedHeal(161.21, 2, 5, 6245, true, 1001911),
                new PlannedHeal(161.21, 2, 6, 6487, true, 1001911),
                new PlannedHeal(161.21, 2, 7, 6424, true, 1001911),
                new PlannedHeal(161.21, 3, 2, 6466, true, 1002938),
                new PlannedHeal(161.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(161.52, 3, 4, 6149, true, 1002938),
                new PlannedHeal(161.56, 3, 0, 9558, true, 1002938),
                new PlannedHeal(161.61, 3, 7, 6350, true, 1002938),
                new PlannedHeal(162.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(163.12, 2, 2, 20420, true, 1001219),
                new PlannedHeal(163.25, 2, 7, 13308, true, 1001219),
                new PlannedHeal(163.25, 5, 5, 1628, true, 1302),
                new PlannedHeal(163.39, 2, 0, 12162, true, 1001219),
                new PlannedHeal(163.48, 3, 3, 6252, false, 37034, 21, -0.31),
                new PlannedHeal(163.52, 2, 1, 20674, true, 1001219),
                new PlannedHeal(163.61, 3, 1, 6483, false, 37034, 21, -0.18),
                new PlannedHeal(163.66, 2, 3, 26015, false, 16534, 21, -0.13),
                new PlannedHeal(163.66, 2, 3, 13198, true, 1001219),
                new PlannedHeal(163.74, 3, 4, 6234, false, 37034, 21, -0.04),
                new PlannedHeal(163.79, 2, 4, 25305, false, 16534, 21, 0.00),
                new PlannedHeal(163.79, 2, 4, 20441, true, 1001219),
                new PlannedHeal(163.88, 3, 2, 10008, false, 37034, 21, 0.09),
                new PlannedHeal(163.92, 2, 6, 24681, false, 16534, 21, 0.13),
                new PlannedHeal(163.92, 2, 6, 12435, true, 1001219),
                new PlannedHeal(164.01, 3, 7, 6201, false, 37034, 21, 0.22),
                new PlannedHeal(164.06, 2, 5, 25529, false, 16534, 21, 0.27),
                new PlannedHeal(164.06, 2, 5, 20665, true, 1001219),
                new PlannedHeal(164.06, 3, 1, 6064, true, 1002938),
                new PlannedHeal(164.06, 3, 6, 6436, true, 1002938),
                new PlannedHeal(164.10, 3, 5, 6386, true, 1002938),
                new PlannedHeal(164.14, 3, 0, 6486, false, 37034, 21, 0.36),
                new PlannedHeal(164.14, 3, 3, 6099, true, 1002938),
                new PlannedHeal(164.19, 2, 0, 6471, true, 1001911),
                new PlannedHeal(164.19, 2, 1, 9898, true, 1001911),
                new PlannedHeal(164.19, 2, 2, 9965, true, 1001911),
                new PlannedHeal(164.19, 2, 3, 6552, true, 1001911),
                new PlannedHeal(164.19, 2, 4, 6545, true, 1001911),
                new PlannedHeal(164.19, 2, 5, 6397, true, 1001911),
                new PlannedHeal(164.19, 2, 6, 6230, true, 1001911),
                new PlannedHeal(164.19, 2, 7, 10150, true, 1001911),
                new PlannedHeal(164.19, 3, 2, 6243, true, 1002938),
                new PlannedHeal(164.28, 3, 5, 6391, false, 37034, 21, 0.49),
                new PlannedHeal(164.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(164.41, 3, 6, 6178, false, 37034, 21, 0.62),
                new PlannedHeal(164.50, 3, 4, 6187, true, 1002938),
                new PlannedHeal(164.54, 3, 0, 6381, true, 1002938),
                new PlannedHeal(164.59, 3, 7, 6466, true, 1002938),
                new PlannedHeal(164.95, 1, 1, 2331, true, 1302),
                new PlannedHeal(164.95, 7, 7, 1466, true, 1302),
                new PlannedHeal(165.35, 2, 2, 1451, true, 1302),
                new PlannedHeal(165.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(166.19, 0, 0, 2362, true, 1302),
                new PlannedHeal(166.24, 5, 5, 1628, true, 1302),
                new PlannedHeal(167.04, 3, 1, 10325, true, 1002938),
                new PlannedHeal(167.04, 3, 6, 6265, true, 1002938),
                new PlannedHeal(167.04, 6, 6, 1617, true, 1302),
                new PlannedHeal(167.08, 3, 5, 10080, true, 1002938),
                new PlannedHeal(167.13, 3, 3, 6232, true, 1002938),
                new PlannedHeal(167.18, 2, 0, 6490, true, 1001911),
                new PlannedHeal(167.18, 2, 1, 9984, true, 1001911),
                new PlannedHeal(167.18, 2, 2, 10196, true, 1001911),
                new PlannedHeal(167.18, 2, 3, 6465, true, 1001911),
                new PlannedHeal(167.18, 2, 4, 6362, true, 1001911),
                new PlannedHeal(167.18, 2, 5, 6328, true, 1001911),
                new PlannedHeal(167.18, 2, 6, 6557, true, 1001911),
                new PlannedHeal(167.18, 2, 7, 6318, true, 1001911),
                new PlannedHeal(167.18, 3, 2, 6415, true, 1002938),
                new PlannedHeal(167.31, 4, 4, 1634, true, 1302),
                new PlannedHeal(167.48, 3, 4, 10528, true, 1002938),
                new PlannedHeal(167.53, 3, 0, 6132, true, 1002938),
                new PlannedHeal(167.57, 3, 7, 6029, true, 1002938),
                new PlannedHeal(167.93, 1, 1, 2331, true, 1302),
                new PlannedHeal(167.93, 7, 7, 1466, true, 1302),
                new PlannedHeal(168.38, 2, 2, 1451, true, 1302),
                new PlannedHeal(168.96, 3, 3, 1436, true, 1302),
                new PlannedHeal(169.18, 0, 0, 2362, true, 1302),
                new PlannedHeal(169.22, 5, 5, 1628, true, 1302),
                new PlannedHeal(169.94, 2, 2, 15622, false, 37010),
                new PlannedHeal(170.07, 2, 1, 16209, false, 37010),
                new PlannedHeal(170.07, 2, 1, 15665, true, 1003880),
                new PlannedHeal(170.07, 3, 1, 8595, true, 1002938),
                new PlannedHeal(170.07, 3, 6, 6620, true, 1002938),
                new PlannedHeal(170.07, 6, 6, 1617, true, 1302),
                new PlannedHeal(170.12, 3, 5, 10526, true, 1002938),
                new PlannedHeal(170.16, 3, 3, 6058, true, 1002938),
                new PlannedHeal(170.21, 2, 0, 6218, true, 1001911),
                new PlannedHeal(170.21, 2, 1, 6328, true, 1001911),
                new PlannedHeal(170.21, 2, 2, 11052, true, 1003880),
                new PlannedHeal(170.21, 2, 2, 6246, true, 1001911),
                new PlannedHeal(170.21, 2, 3, 24836, false, 37010),
                new PlannedHeal(170.21, 2, 3, 10096, true, 1001911),
                new PlannedHeal(170.21, 2, 4, 9915, true, 1001911),
                new PlannedHeal(170.21, 2, 5, 6262, true, 1001911),
                new PlannedHeal(170.21, 2, 6, 6452, true, 1001911),
                new PlannedHeal(170.21, 2, 7, 10279, true, 1001911),
                new PlannedHeal(170.21, 3, 2, 6064, true, 1002938),
                new PlannedHeal(170.29, 4, 4, 1634, true, 1302),
                new PlannedHeal(170.34, 2, 7, 15669, false, 37010),
                new PlannedHeal(170.47, 2, 0, 15431, false, 37010),
                new PlannedHeal(170.52, 3, 4, 9734, true, 1002938),
                new PlannedHeal(170.56, 2, 0, 11427, true, 1003880),
                new PlannedHeal(170.56, 3, 0, 6270, true, 1002938),
                new PlannedHeal(170.60, 2, 4, 15970, false, 37010),
                new PlannedHeal(170.60, 2, 7, 15356, true, 1003880),
                new PlannedHeal(170.60, 3, 7, 8426, true, 1002938),
                new PlannedHeal(170.74, 2, 6, 16238, false, 37010),
                new PlannedHeal(170.87, 2, 5, 25949, false, 37010),
                new PlannedHeal(170.96, 7, 7, 1466, true, 1302),
                new PlannedHeal(171.94, 3, 3, 1436, true, 1302),
                new PlannedHeal(173.05, 2, 1, 17870, true, 1003880),
                new PlannedHeal(173.05, 2, 6, 11428, true, 1003880),
                new PlannedHeal(173.05, 3, 1, 9805, true, 1002938),
                new PlannedHeal(173.05, 3, 6, 6269, true, 1002938),
                new PlannedHeal(173.05, 6, 6, 1617, true, 1302),
                new PlannedHeal(173.10, 2, 5, 14141, true, 1003880),
                new PlannedHeal(173.10, 3, 5, 7759, true, 1002938),
                new PlannedHeal(173.14, 2, 3, 14135, true, 1003880),
                new PlannedHeal(173.14, 3, 3, 7755, true, 1002938),
                new PlannedHeal(173.19, 2, 2, 15029, true, 1003880),
                new PlannedHeal(173.19, 3, 2, 8246, true, 1002938),
                new PlannedHeal(173.32, 4, 4, 1634, true, 1302),
                new PlannedHeal(173.50, 2, 4, 17704, true, 1003880),
                new PlannedHeal(173.50, 3, 4, 9713, true, 1002938),
                new PlannedHeal(173.54, 2, 0, 13745, true, 1003880),
                new PlannedHeal(173.54, 3, 0, 7542, true, 1002938),
                new PlannedHeal(173.59, 2, 7, 13884, true, 1003880),
                new PlannedHeal(173.59, 3, 7, 7617, true, 1002938),
                new PlannedHeal(174.97, 3, 3, 1436, true, 1302),
                new PlannedHeal(176.04, 2, 1, 11633, true, 1003880),
                new PlannedHeal(176.04, 2, 6, 13999, true, 1003880),
                new PlannedHeal(176.04, 3, 6, 7681, true, 1002938),
                new PlannedHeal(176.13, 2, 3, 18285, true, 1003880),
                new PlannedHeal(176.13, 2, 5, 11662, true, 1003880),
                new PlannedHeal(176.13, 3, 5, 6398, true, 1002938),
                new PlannedHeal(176.17, 2, 2, 17089, true, 1003880),
                new PlannedHeal(176.31, 4, 4, 1495, true, 1302),
                new PlannedHeal(176.48, 2, 4, 11029, true, 1003880),
                new PlannedHeal(176.53, 2, 0, 11374, true, 1003880),
                new PlannedHeal(176.57, 2, 7, 16956, true, 1003880),
                new PlannedHeal(179.07, 2, 1, 17047, true, 1003880),
                new PlannedHeal(179.07, 2, 6, 17552, true, 1003880),
                new PlannedHeal(179.11, 2, 5, 11605, true, 1003880),
                new PlannedHeal(179.15, 2, 3, 10812, true, 1003880),
                new PlannedHeal(179.20, 2, 2, 18547, true, 1003880),
                new PlannedHeal(179.51, 2, 4, 11346, true, 1003880),
                new PlannedHeal(179.55, 2, 0, 18010, true, 1003880),
                new PlannedHeal(179.60, 2, 7, 11019, true, 1003880),
                new PlannedHeal(182.05, 2, 1, 11073, true, 1003880),
                new PlannedHeal(182.05, 2, 6, 11628, true, 1003880),
                new PlannedHeal(182.10, 2, 5, 18541, true, 1003880),
                new PlannedHeal(182.14, 2, 3, 10747, true, 1003880),
                new PlannedHeal(182.18, 2, 2, 11478, true, 1003880),
                new PlannedHeal(182.50, 2, 4, 10839, true, 1003880),
                new PlannedHeal(182.54, 2, 0, 17182, true, 1003880),
                new PlannedHeal(182.58, 2, 7, 18365, true, 1003880),
                new PlannedHeal(185.04, 2, 6, 11277, true, 1003880),
                new PlannedHeal(185.12, 2, 5, 11374, true, 1003880),
                new PlannedHeal(185.48, 2, 4, 18466, true, 1003880),
            });

        /// <summary>
        /// P5（潘多拉）：零點＝潘多拉可以選中；到戰鬥結束（那一場 263.07 秒）。
        /// 普攻 40115；出招 21 次（綁定用，不含普攻；和上一下相隔超過 HitGap 秒算下一次）。計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝首領（17839）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如白魔放出的鈴；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P5 = new IncomingPhase(5, 1.56, // 出招間隔（秒）
            new uint[] { 40115 }, // 普攻：普攻（P5 結算）
            new double[] { 11.23, 38.24, 56.77, 60.38, 63.90, 78.51, 83.15, 87.78, 92.42, 112.25, 124.42, 151.45, 174.23, 177.75, 181.27, 190.76, 195.40, 200.03, 204.66, 215.36, 242.38 },
            new PlannedStatus[]
            {
                new PlannedStatus(6.86, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(6.99, 3, 1, 2618, 14.8f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(7.13, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(7.26, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(7.39, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(7.53, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(7.66, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(7.79, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(7.84, 3, 0, 2609, 30.0f, 0, 22323), // H2 → MT 均衡預後
                new PlannedStatus(7.84, 3, 1, 2609, 30.0f, 0, 22662), // H2 → ST 均衡預後
                new PlannedStatus(7.84, 3, 2, 2609, 30.0f, 0, 36496), // H2 → H1 均衡預後
                new PlannedStatus(7.84, 3, 3, 2609, 30.0f, 0, 36684), // H2 → H2 均衡預後
                new PlannedStatus(7.84, 3, 4, 2609, 30.0f, 0, 22867), // H2 → D1 均衡預後
                new PlannedStatus(7.84, 3, 5, 2609, 30.0f, 0, 35726), // H2 → D2 均衡預後
                new PlannedStatus(7.84, 3, 6, 2609, 30.0f, 0, 36518), // H2 → D3 均衡預後
                new PlannedStatus(7.84, 3, 7, 2609, 30.0f, 0, 22921), // H2 → D4 均衡預後
                new PlannedStatus(7.88, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(7.88, 4, -1, 1195, 15.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(8.02, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(8.15, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(8.29, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(8.42, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(8.55, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(8.55, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(8.69, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(8.82, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(9.76, 2, 2, 1219, 10.0f, 0, 0, 1, -1.47), // H1 → H1 全大赦（告解）
                new PlannedStatus(9.89, 2, 3, 1219, 10.0f, 0, 0, 1, -1.34), // H1 → H2 全大赦（告解）
                new PlannedStatus(10.02, 2, 6, 1219, 10.0f, 0, 0, 1, -1.20), // H1 → D3 全大赦（告解）
                new PlannedStatus(10.16, 2, 7, 1219, 10.0f, 0, 0, 1, -1.07), // H1 → D4 全大赦（告解）
                new PlannedStatus(10.29, 2, 1, 1219, 10.0f, 0, 0, 1, -0.94), // H1 → ST 全大赦（告解）
                new PlannedStatus(10.42, 2, 5, 1219, 10.0f, 0, 0, 1, -0.80), // H1 → D2 全大赦（告解）
                new PlannedStatus(10.56, 2, 4, 1219, 10.0f, 0, 0, 1, -0.67), // H1 → D1 全大赦（告解）
                new PlannedStatus(10.69, 2, 0, 1219, 10.0f, 0, 0, 1, -0.54), // H1 → MT 全大赦（告解）
                new PlannedStatus(10.83, 5, 5, 2597, 5.0f, 0, 16286, 1, -0.40), // D2 → D2 神秘紋
                new PlannedStatus(17.87, 3, 0, 2607, 30.0f, 0, 65440), // H2 → MT 均衡診斷
                new PlannedStatus(17.87, 3, 0, 2608, 30.0f, 0, 65440), // H2 → MT 狀態 2608
                new PlannedStatus(18.98, 3, 0, 2642, 14.6f, 0), // H2 → MT 狀態 2642
                new PlannedStatus(20.40, 3, 1, 2607, 30.0f, 0, 33377), // H2 → ST 均衡診斷
                new PlannedStatus(21.79, 3, 1, 2619, 15.0f, 0), // H2 → ST 寄生清汁
                new PlannedStatus(32.62, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(34.27, 1, 0, 1362, 30.0f, 0, 23315), // ST → MT 聖光幕簾
                new PlannedStatus(34.27, 1, 1, 1362, 30.0f, 0, 23315), // ST → ST 聖光幕簾
                new PlannedStatus(34.27, 1, 2, 1362, 30.0f, 0), // ST → H1 聖光幕簾
                new PlannedStatus(34.27, 1, 3, 1362, 30.0f, 0, 23315), // ST → H2 聖光幕簾
                new PlannedStatus(34.27, 1, 4, 1362, 30.0f, 0, 23315), // ST → D1 聖光幕簾
                new PlannedStatus(34.27, 1, 5, 1362, 30.0f, 0, 23315), // ST → D2 聖光幕簾
                new PlannedStatus(34.27, 1, 6, 1362, 30.0f, 0, 23315), // ST → D3 聖光幕簾
                new PlannedStatus(34.27, 1, 7, 1362, 30.0f, 0), // ST → D4 聖光幕簾
                new PlannedStatus(35.43, 3, 0, 2609, 30.0f, 0, 21106), // H2 → MT 均衡預後
                new PlannedStatus(35.43, 3, 1, 2609, 30.0f, 0, 20437), // H2 → ST 均衡預後
                new PlannedStatus(35.43, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(35.43, 3, 3, 2609, 30.0f, 0, 21027), // H2 → H2 均衡預後
                new PlannedStatus(35.43, 3, 4, 2609, 30.0f, 0, 32511), // H2 → D1 均衡預後
                new PlannedStatus(35.43, 3, 5, 2609, 30.0f, 0, 20923), // H2 → D2 均衡預後
                new PlannedStatus(35.43, 3, 6, 2609, 30.0f, 0, 32857), // H2 → D3 均衡預後
                new PlannedStatus(35.43, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(35.61, 1, -1, 1193, 15.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(36.72, 5, -1, 1195, 15.0f, 0, 0, 2, -1.52), // D2 → 首領 牽制
                new PlannedStatus(36.99, 3, 3, 2618, 15.0f, 0, 0, 2, -1.25), // H2 → H2 堅角清汁
                new PlannedStatus(37.12, 3, 0, 2618, 15.0f, 0, 0, 2, -1.12), // H2 → MT 堅角清汁
                new PlannedStatus(37.25, 3, 1, 2618, 15.0f, 0, 0, 2, -0.98), // H2 → ST 堅角清汁
                new PlannedStatus(37.39, 3, 4, 2618, 15.0f, 0, 0, 2, -0.85), // H2 → D1 堅角清汁
                new PlannedStatus(37.52, 3, 2, 2618, 15.0f, 0, 0, 2, -0.71), // H2 → H1 堅角清汁
                new PlannedStatus(37.66, 3, 7, 2618, 15.0f, 0, 0, 2, -0.58), // H2 → D4 堅角清汁
                new PlannedStatus(37.79, 3, 6, 2618, 15.0f, 0, 0, 2, -0.45), // H2 → D3 堅角清汁
                new PlannedStatus(37.92, 3, 5, 2618, 15.0f, 0, 0, 2, -0.31), // H2 → D2 堅角清汁
                new PlannedStatus(38.82, 6, -1, 860, 10.0f, 0, 0, 2, 0.58), // D3 → 首領 武裝解除
                new PlannedStatus(51.56, 0, 0, 3835, 15.0f, 0), // MT → MT 暗影衛
                new PlannedStatus(52.36, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(52.49, 1, 1, 82, 10.0f, 0), // ST → ST 神聖領域
                new PlannedStatus(53.74, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(54.63, 0, 0, 2682, 10.0f, 0), // MT → MT 獻奉
                new PlannedStatus(54.94, 2, 0, 2708, 8.0f, 0, 0, 3, -1.83), // H1 → MT 水流幕
                new PlannedStatus(55.35, 1, 0, 1174, 8.0f, 0, 0, 3, -1.43), // ST → MT 干預
                new PlannedStatus(55.35, 1, 0, 2675, 4.0f, 0, 0, 3, -1.43), // ST → MT 騎士的堅守
                new PlannedStatus(56.28, 0, 0, 1178, 7.0f, 0, 59073, 3, -0.49), // MT → MT 至黑之夜
                new PlannedStatus(60.87, 3, 0, 2607, 30.0f, 0, 34534, 4, 0.49), // H2 → MT 均衡診斷
                new PlannedStatus(68.41, 3, 0, 2609, 30.0f, 0, 24282), // H2 → MT 均衡預後
                new PlannedStatus(68.41, 3, 1, 2609, 30.0f, 0, 21196), // H2 → ST 均衡預後
                new PlannedStatus(68.41, 3, 2, 2609, 30.0f, 0, 32565), // H2 → H1 均衡預後
                new PlannedStatus(68.41, 3, 3, 2609, 30.0f, 0, 32490), // H2 → H2 均衡預後
                new PlannedStatus(68.41, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(68.41, 3, 5, 2609, 30.0f, 0, 20102), // H2 → D2 均衡預後
                new PlannedStatus(68.41, 3, 6, 2609, 30.0f, 0, 33224), // H2 → D3 均衡預後
                new PlannedStatus(68.41, 3, 7, 2609, 30.0f, 0, 33462), // H2 → D4 均衡預後
                new PlannedStatus(69.12, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(69.12, 3, 0, 3365, 30.0f, 0, 20300), // H2 → MT 狀態 3365
                new PlannedStatus(69.12, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(69.12, 3, 1, 3365, 30.0f, 0, 17559), // H2 → ST 狀態 3365
                new PlannedStatus(69.12, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(69.12, 3, 2, 3365, 30.0f, 0, 17554), // H2 → H1 狀態 3365
                new PlannedStatus(69.12, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(69.12, 3, 3, 3365, 30.0f, 0, 17561), // H2 → H2 狀態 3365
                new PlannedStatus(69.12, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(69.12, 3, 4, 3365, 30.0f, 0), // H2 → D1 狀態 3365
                new PlannedStatus(69.12, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(69.12, 3, 5, 3365, 30.0f, 0, 16745), // H2 → D2 狀態 3365
                new PlannedStatus(69.12, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(69.12, 3, 6, 3365, 30.0f, 0, 26968), // H2 → D3 狀態 3365
                new PlannedStatus(69.12, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(69.12, 3, 7, 3365, 30.0f, 0, 16768), // H2 → D4 狀態 3365
                new PlannedStatus(69.83, 2, 0, 1873, 4.8f, 0), // H1 → MT 節制
                new PlannedStatus(69.83, 2, 1, 1873, 4.8f, 0), // H1 → ST 節制
                new PlannedStatus(69.83, 2, 2, 1873, 4.8f, 0), // H1 → H1 節制
                new PlannedStatus(69.83, 2, 3, 1873, 4.8f, 0), // H1 → H2 節制
                new PlannedStatus(69.83, 2, 4, 1873, 4.8f, 0), // H1 → D1 節制
                new PlannedStatus(69.83, 2, 5, 1873, 4.8f, 0), // H1 → D2 節制
                new PlannedStatus(69.83, 2, 6, 1873, 4.8f, 0), // H1 → D3 節制
                new PlannedStatus(69.83, 2, 7, 1873, 4.8f, 0), // H1 → D4 節制
                new PlannedStatus(74.64, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(74.64, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(74.64, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(74.64, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(74.64, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(74.64, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(74.64, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(74.64, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(76.47, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(76.78, 6, 6, 1951, 15.0f, 0, 0, 6, -1.74), // D3 → D3 策動
                new PlannedStatus(76.91, 6, 2, 1951, 15.0f, 0, 0, 6, -1.60), // D3 → H1 策動
                new PlannedStatus(77.04, 6, 5, 1951, 15.0f, 0, 0, 6, -1.47), // D3 → D2 策動
                new PlannedStatus(77.18, 6, 0, 1951, 15.0f, 0, 0, 6, -1.34), // D3 → MT 策動
                new PlannedStatus(77.31, 6, 1, 1951, 15.0f, 0, 0, 6, -1.20), // D3 → ST 策動
                new PlannedStatus(77.45, 6, 4, 1951, 15.0f, 0, 0, 6, -1.07), // D3 → D1 策動
                new PlannedStatus(77.49, 3, 3, 2618, 15.0f, 0, 0, 6, -1.02), // H2 → H2 堅角清汁
                new PlannedStatus(77.58, 6, 7, 1951, 15.0f, 0, 0, 6, -0.94), // D3 → D4 策動
                new PlannedStatus(77.62, 3, 7, 2618, 15.0f, 0, 0, 6, -0.89), // H2 → D4 堅角清汁
                new PlannedStatus(77.67, 2, 0, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → MT 節制
                new PlannedStatus(77.67, 2, 1, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → ST 節制
                new PlannedStatus(77.67, 2, 2, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → H1 節制
                new PlannedStatus(77.67, 2, 3, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → H2 節制
                new PlannedStatus(77.67, 2, 4, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → D1 節制
                new PlannedStatus(77.67, 2, 5, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → D2 節制
                new PlannedStatus(77.67, 2, 6, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → D3 節制
                new PlannedStatus(77.67, 2, 7, 1873, 3.0f, 0, 0, 6, -0.85), // H1 → D4 節制
                new PlannedStatus(77.71, 6, 3, 1951, 15.0f, 0, 0, 6, -0.80), // D3 → H2 策動
                new PlannedStatus(77.76, 3, 4, 2618, 15.0f, 0, 0, 6, -0.76), // H2 → D1 堅角清汁
                new PlannedStatus(77.89, 3, 1, 2618, 15.0f, 0, 0, 6, -0.62), // H2 → ST 堅角清汁
                new PlannedStatus(78.02, 3, 0, 2618, 15.0f, 0, 0, 6, -0.49), // H2 → MT 堅角清汁
                new PlannedStatus(78.16, 3, 5, 2618, 15.0f, 0, 0, 6, -0.36), // H2 → D2 堅角清汁
                new PlannedStatus(78.29, 3, 2, 2618, 15.0f, 0, 0, 6, -0.22), // H2 → H1 堅角清汁
                new PlannedStatus(78.43, 3, 6, 2618, 15.0f, 0, 0, 6, -0.09), // H2 → D3 堅角清汁
                new PlannedStatus(80.17, 2, 2, 1219, 10.0f, 0, 0, 6, 1.65), // H1 → H1 全大赦（告解）
                new PlannedStatus(80.30, 2, 6, 1219, 10.0f, 0, 0, 6, 1.78), // H1 → D3 全大赦（告解）
                new PlannedStatus(80.43, 2, 5, 1219, 10.0f, 0, 0, 6, 1.92), // H1 → D2 全大赦（告解）
                new PlannedStatus(80.57, 2, 0, 1219, 10.0f, 0), // H1 → MT 全大赦（告解）
                new PlannedStatus(80.66, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(80.66, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(80.66, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(80.66, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(80.66, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(80.66, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(80.66, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(80.66, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(80.70, 2, 1, 1219, 10.0f, 0), // H1 → ST 全大赦（告解）
                new PlannedStatus(80.84, 2, 7, 1219, 10.0f, 0), // H1 → D4 全大赦（告解）
                new PlannedStatus(80.97, 2, 4, 1219, 10.0f, 0), // H1 → D1 全大赦（告解）
                new PlannedStatus(81.10, 2, 3, 1219, 10.0f, 0), // H1 → H2 全大赦（告解）
                new PlannedStatus(81.82, 2, 0, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → MT 狀態 3903
                new PlannedStatus(81.82, 2, 1, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → ST 狀態 3903
                new PlannedStatus(81.82, 2, 2, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → H1 狀態 3903
                new PlannedStatus(81.82, 2, 3, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → H2 狀態 3903
                new PlannedStatus(81.82, 2, 4, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → D1 狀態 3903
                new PlannedStatus(81.82, 2, 5, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → D2 狀態 3903
                new PlannedStatus(81.82, 2, 6, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → D3 狀態 3903
                new PlannedStatus(81.82, 2, 7, 3903, 10.0f, 0, 24525, 7, -1.34), // H1 → D4 狀態 3903
                new PlannedStatus(83.64, 2, 0, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → MT 節制
                new PlannedStatus(83.64, 2, 1, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → ST 節制
                new PlannedStatus(83.64, 2, 2, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → H1 節制
                new PlannedStatus(83.64, 2, 3, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → H2 節制
                new PlannedStatus(83.64, 2, 4, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → D1 節制
                new PlannedStatus(83.64, 2, 5, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → D2 節制
                new PlannedStatus(83.64, 2, 6, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → D3 節制
                new PlannedStatus(83.64, 2, 7, 1873, 3.0f, 0, 0, 7, 0.49), // H1 → D4 節制
                new PlannedStatus(86.09, 3, 0, 2609, 30.0f, 0, 20412, 8, -1.69), // H2 → MT 均衡預後
                new PlannedStatus(86.09, 3, 1, 2609, 30.0f, 0, 20239, 8, -1.69), // H2 → ST 均衡預後
                new PlannedStatus(86.09, 3, 2, 2609, 30.0f, 0, 0, 8, -1.69), // H2 → H1 均衡預後
                new PlannedStatus(86.09, 3, 3, 2609, 30.0f, 0, 0, 8, -1.69), // H2 → H2 均衡預後
                new PlannedStatus(86.09, 3, 4, 2609, 30.0f, 0, 20707, 8, -1.69), // H2 → D1 均衡預後
                new PlannedStatus(86.09, 3, 5, 2609, 30.0f, 0, 20440, 8, -1.69), // H2 → D2 均衡預後
                new PlannedStatus(86.09, 3, 6, 2609, 30.0f, 0, 20988, 8, -1.69), // H2 → D3 均衡預後
                new PlannedStatus(86.09, 3, 7, 2609, 30.0f, 0, 20707, 8, -1.69), // H2 → D4 均衡預後
                new PlannedStatus(86.67, 2, 0, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → MT 節制
                new PlannedStatus(86.67, 2, 1, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → ST 節制
                new PlannedStatus(86.67, 2, 2, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → H1 節制
                new PlannedStatus(86.67, 2, 3, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → H2 節制
                new PlannedStatus(86.67, 2, 4, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → D1 節制
                new PlannedStatus(86.67, 2, 5, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → D2 節制
                new PlannedStatus(86.67, 2, 6, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → D3 節制
                new PlannedStatus(86.67, 2, 7, 1873, 3.0f, 0, 0, 8, -1.11), // H1 → D4 節制
                new PlannedStatus(89.65, 2, 0, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → MT 節制
                new PlannedStatus(89.65, 2, 1, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → ST 節制
                new PlannedStatus(89.65, 2, 2, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → H1 節制
                new PlannedStatus(89.65, 2, 3, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → H2 節制
                new PlannedStatus(89.65, 2, 4, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → D1 節制
                new PlannedStatus(89.65, 2, 5, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → D2 節制
                new PlannedStatus(89.65, 2, 6, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → D3 節制
                new PlannedStatus(89.65, 2, 7, 1873, 5.0f, 0, 0, 8, 1.87), // H1 → D4 節制
                new PlannedStatus(91.17, 3, 0, 2609, 30.0f, 0, 32594, 9, -1.25), // H2 → MT 均衡預後
                new PlannedStatus(91.17, 3, 1, 2609, 30.0f, 0, 20955, 9, -1.25), // H2 → ST 均衡預後
                new PlannedStatus(91.17, 3, 2, 2609, 30.0f, 0, 20948, 9, -1.25), // H2 → H1 均衡預後
                new PlannedStatus(91.17, 3, 3, 2609, 30.0f, 0, 20451, 9, -1.25), // H2 → H2 均衡預後
                new PlannedStatus(91.17, 3, 4, 2609, 30.0f, 0, 20088, 9, -1.25), // H2 → D1 均衡預後
                new PlannedStatus(91.17, 3, 5, 2609, 30.0f, 0, 20458, 9, -1.25), // H2 → D2 均衡預後
                new PlannedStatus(91.17, 3, 6, 2609, 30.0f, 0, 20206, 9, -1.25), // H2 → D3 均衡預後
                new PlannedStatus(91.17, 3, 7, 2609, 30.0f, 0, 33073, 9, -1.25), // H2 → D4 均衡預後
                new PlannedStatus(103.64, 3, 0, 2609, 30.0f, 0, 22161), // H2 → MT 均衡預後
                new PlannedStatus(103.64, 3, 1, 2609, 30.0f, 0, 22842), // H2 → ST 均衡預後
                new PlannedStatus(103.64, 3, 2, 2609, 30.0f, 0, 22752), // H2 → H1 均衡預後
                new PlannedStatus(103.64, 3, 3, 2609, 30.0f, 0, 23072), // H2 → H2 均衡預後
                new PlannedStatus(103.64, 3, 4, 2609, 30.0f, 0, 36561), // H2 → D1 均衡預後
                new PlannedStatus(103.64, 3, 5, 2609, 30.0f, 0, 22867), // H2 → D2 均衡預後
                new PlannedStatus(103.64, 3, 6, 2609, 30.0f, 0, 22262), // H2 → D3 均衡預後
                new PlannedStatus(103.64, 3, 7, 2609, 30.0f, 0, 22435), // H2 → D4 均衡預後
                new PlannedStatus(108.24, 5, 5, 2597, 5.0f, 0), // D2 → D2 神秘紋
                new PlannedStatus(111.62, 1, -1, 1193, 15.0f, 0, 0, 10, -0.62), // ST → 首領 雪仇
                new PlannedStatus(111.66, 3, 3, 2618, 15.0f, 0, 0, 10, -0.58), // H2 → H2 堅角清汁
                new PlannedStatus(111.80, 3, 5, 2618, 15.0f, 0, 0, 10, -0.45), // H2 → D2 堅角清汁
                new PlannedStatus(111.93, 3, 6, 2618, 15.0f, 0, 0, 10, -0.31), // H2 → D3 堅角清汁
                new PlannedStatus(112.07, 3, 7, 2618, 15.0f, 0, 0, 10, -0.18), // H2 → D4 堅角清汁
                new PlannedStatus(112.20, 3, 2, 2618, 15.0f, 0, 0, 10, -0.04), // H2 → H1 堅角清汁
                new PlannedStatus(112.33, 3, 0, 2618, 15.0f, 0, 0, 10, 0.09), // H2 → MT 堅角清汁
                new PlannedStatus(112.47, 3, 1, 2618, 15.0f, 0, 0, 10, 0.22), // H2 → ST 堅角清汁
                new PlannedStatus(112.60, 3, 4, 2618, 15.0f, 0, 0, 10, 0.36), // H2 → D1 堅角清汁
                new PlannedStatus(118.66, 3, 0, 2609, 30.0f, 0, 35960), // H2 → MT 均衡預後
                new PlannedStatus(118.66, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(118.66, 3, 2, 2609, 30.0f, 0, 36248), // H2 → H1 均衡預後
                new PlannedStatus(118.66, 3, 3, 2609, 30.0f, 0, 22179), // H2 → H2 均衡預後
                new PlannedStatus(118.66, 3, 4, 2609, 30.0f, 0, 36633), // H2 → D1 均衡預後
                new PlannedStatus(118.66, 3, 5, 2609, 30.0f, 0, 35888), // H2 → D2 均衡預後
                new PlannedStatus(118.66, 3, 6, 2609, 30.0f, 0, 22762), // H2 → D3 均衡預後
                new PlannedStatus(118.66, 3, 7, 2609, 30.0f, 0, 35341), // H2 → D4 均衡預後
                new PlannedStatus(121.07, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(121.21, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(121.34, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(121.47, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(121.52, 4, -1, 1195, 15.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(121.61, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(121.74, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(121.88, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(122.01, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(131.15, 3, 0, 2607, 30.0f, 0, 65444), // H2 → MT 均衡診斷
                new PlannedStatus(131.15, 3, 0, 2608, 30.0f, 0, 65444), // H2 → MT 狀態 2608
                new PlannedStatus(133.64, 3, 1, 2607, 30.0f, 0, 54756), // H2 → ST 均衡診斷
                new PlannedStatus(133.64, 3, 1, 2608, 30.0f, 0, 54756), // H2 → ST 狀態 2608
                new PlannedStatus(135.02, 3, 1, 2619, 10.8f, 0), // H2 → ST 寄生清汁
                new PlannedStatus(145.44, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(145.58, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(145.71, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(145.71, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(145.84, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(145.98, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(146.11, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(146.24, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(146.38, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(147.09, 3, 0, 2609, 30.0f, 0, 20368), // H2 → MT 均衡預後
                new PlannedStatus(147.09, 3, 1, 2609, 30.0f, 0, 20062), // H2 → ST 均衡預後
                new PlannedStatus(147.09, 3, 2, 2609, 30.0f, 0, 32760), // H2 → H1 均衡預後
                new PlannedStatus(147.09, 3, 3, 2609, 30.0f, 0, 20887), // H2 → H2 均衡預後
                new PlannedStatus(147.09, 3, 4, 2609, 30.0f, 0, 20358), // H2 → D1 均衡預後
                new PlannedStatus(147.09, 3, 5, 2609, 30.0f, 0, 20458), // H2 → D2 均衡預後
                new PlannedStatus(147.09, 3, 6, 2609, 30.0f, 0, 20761), // H2 → D3 均衡預後
                new PlannedStatus(147.09, 3, 7, 2609, 30.0f, 0, 32360), // H2 → D4 均衡預後
                new PlannedStatus(147.58, 1, 0, 1362, 30.0f, 0, 23315), // ST → MT 聖光幕簾
                new PlannedStatus(147.58, 1, 1, 1362, 30.0f, 0, 23315), // ST → ST 聖光幕簾
                new PlannedStatus(147.58, 1, 2, 1362, 30.0f, 0, 23315), // ST → H1 聖光幕簾
                new PlannedStatus(147.58, 1, 3, 1362, 30.0f, 0, 23315), // ST → H2 聖光幕簾
                new PlannedStatus(147.58, 1, 4, 1362, 30.0f, 0, 23315), // ST → D1 聖光幕簾
                new PlannedStatus(147.58, 1, 5, 1362, 30.0f, 0, 23315), // ST → D2 聖光幕簾
                new PlannedStatus(147.58, 1, 6, 1362, 30.0f, 0, 23315), // ST → D3 聖光幕簾
                new PlannedStatus(147.58, 1, 7, 1362, 30.0f, 0, 23315), // ST → D4 聖光幕簾
                new PlannedStatus(150.29, 5, -1, 1195, 15.0f, 0, 0, 12, -1.16), // D2 → 首領 牽制
                new PlannedStatus(151.59, 5, 5, 2597, 5.0f, 0, 0, 12, 0.13), // D2 → D2 神秘紋
                new PlannedStatus(152.12, 2, 2, 1219, 10.0f, 0, 0, 12, 0.67), // H1 → H1 全大赦（告解）
                new PlannedStatus(152.25, 2, 0, 1219, 10.0f, 0, 0, 12, 0.80), // H1 → MT 全大赦（告解）
                new PlannedStatus(152.39, 2, 6, 1219, 10.0f, 0, 0, 12, 0.93), // H1 → D3 全大赦（告解）
                new PlannedStatus(152.52, 2, 5, 1219, 10.0f, 0, 0, 12, 1.07), // H1 → D2 全大赦（告解）
                new PlannedStatus(152.65, 2, 1, 1219, 10.0f, 0, 0, 12, 1.20), // H1 → ST 全大赦（告解）
                new PlannedStatus(152.79, 2, 3, 1219, 10.0f, 0, 0, 12, 1.34), // H1 → H2 全大赦（告解）
                new PlannedStatus(152.92, 2, 7, 1219, 10.0f, 0, 0, 12, 1.47), // H1 → D4 全大赦（告解）
                new PlannedStatus(153.05, 2, 4, 1219, 10.0f, 0, 0, 12, 1.60), // H1 → D1 全大赦（告解）
                new PlannedStatus(167.24, 3, 0, 2609, 30.0f, 0, 20379), // H2 → MT 均衡預後
                new PlannedStatus(167.24, 3, 1, 2609, 30.0f, 0, 33109), // H2 → ST 均衡預後
                new PlannedStatus(167.24, 3, 2, 2609, 30.0f, 0, 32680), // H2 → H1 均衡預後
                new PlannedStatus(167.24, 3, 3, 2609, 30.0f, 0, 20354), // H2 → H2 均衡預後
                new PlannedStatus(167.24, 3, 4, 2609, 30.0f, 0, 20970), // H2 → D1 均衡預後
                new PlannedStatus(167.24, 3, 5, 2609, 30.0f, 0, 20458), // H2 → D2 均衡預後
                new PlannedStatus(167.24, 3, 6, 2609, 30.0f, 0, 21214), // H2 → D3 均衡預後
                new PlannedStatus(167.24, 3, 7, 2609, 30.0f, 0, 20023), // H2 → D4 均衡預後
                new PlannedStatus(169.11, 1, 1, 3829, 15.0f, 0), // ST → ST 極致防禦
                new PlannedStatus(169.11, 1, 1, 3830, 15.0f, 0), // ST → ST 狀態 3830
                new PlannedStatus(171.25, 1, 1, 1191, 20.0f, 0), // ST → ST 鐵壁
                new PlannedStatus(171.56, 0, 1, 2682, 10.0f, 0), // MT → ST 獻奉
                new PlannedStatus(172.10, 0, 1, 1178, 7.0f, 0, 58289), // MT → ST 至黑之夜
                new PlannedStatus(172.14, 2, 1, 2708, 8.0f, 0), // H1 → ST 水流幕
                new PlannedStatus(172.81, 1, 1, 2674, 8.0f, 0, 0, 13, -1.42), // ST → ST 聖盾陣
                new PlannedStatus(172.81, 1, 1, 2675, 4.0f, 0, 0, 13, -1.42), // ST → ST 騎士的堅守
                new PlannedStatus(173.03, 0, 0, 810, 2.1f, 0, 0, 13, -1.20), // MT → MT 行屍走肉
                new PlannedStatus(174.63, 2, 1, 1218, 15.0f, 0, 35254, 13, 0.40), // H1 → ST 神祝禱
                new PlannedStatus(175.12, 0, 0, 811, 5.1f, 0, 0, 13, 0.89), // MT → MT 死而不僵
                new PlannedStatus(177.31, 3, 0, 2607, 30.0f, 0, 30225, 14, -0.44), // H2 → MT 均衡診斷
                new PlannedStatus(180.25, 0, 0, 3255, 4.9f, 0, 0, 15, -1.02), // MT → MT 出死入生
                new PlannedStatus(184.97, 3, 0, 2609, 30.0f, 0, 20145), // H2 → MT 均衡預後
                new PlannedStatus(184.97, 3, 1, 2609, 30.0f, 0, 24224), // H2 → ST 均衡預後
                new PlannedStatus(184.97, 3, 2, 2609, 30.0f, 0, 32976), // H2 → H1 均衡預後
                new PlannedStatus(184.97, 3, 3, 2609, 30.0f, 0, 20152), // H2 → H2 均衡預後
                new PlannedStatus(184.97, 3, 4, 2609, 30.0f, 0, 20152), // H2 → D1 均衡預後
                new PlannedStatus(184.97, 3, 5, 2609, 30.0f, 0, 20221), // H2 → D2 均衡預後
                new PlannedStatus(184.97, 3, 6, 2609, 30.0f, 0, 32014), // H2 → D3 均衡預後
                new PlannedStatus(184.97, 3, 7, 2609, 30.0f, 0, 20671), // H2 → D4 均衡預後
                new PlannedStatus(186.08, 3, 1, 2643, 14.8f, 0), // H2 → ST 狀態 2643
                new PlannedStatus(186.30, 3, 4, 2643, 14.6f, 0), // H2 → D1 狀態 2643
                new PlannedStatus(186.53, 3, 3, 2643, 15.0f, 0), // H2 → H2 狀態 2643
                new PlannedStatus(186.62, 3, 5, 2643, 14.2f, 0), // H2 → D2 狀態 2643
                new PlannedStatus(186.62, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(186.66, 3, 7, 2643, 15.0f, 0), // H2 → D4 狀態 2643
                new PlannedStatus(186.93, 3, 6, 2643, 15.0f, 0), // H2 → D3 狀態 2643
                new PlannedStatus(187.02, 3, 0, 2643, 13.8f, 0), // H2 → MT 狀態 2643
                new PlannedStatus(187.33, 3, 2, 2643, 15.0f, 0), // H2 → H1 狀態 2643
                new PlannedStatus(189.29, 3, 3, 2618, 15.0f, 0, 0, 16, -1.47), // H2 → H2 堅角清汁
                new PlannedStatus(189.42, 3, 7, 2618, 15.0f, 0, 0, 16, -1.34), // H2 → D4 堅角清汁
                new PlannedStatus(189.56, 3, 4, 2618, 15.0f, 0, 0, 16, -1.21), // H2 → D1 堅角清汁
                new PlannedStatus(189.69, 3, 1, 2618, 15.0f, 0, 0, 16, -1.07), // H2 → ST 堅角清汁
                new PlannedStatus(189.82, 3, 0, 2618, 15.0f, 0, 0, 16, -0.94), // H2 → MT 堅角清汁
                new PlannedStatus(189.82, 6, 6, 1951, 15.0f, 0, 0, 16, -0.94), // D3 → D3 策動
                new PlannedStatus(189.96, 3, 5, 2618, 15.0f, 0, 0, 16, -0.80), // H2 → D2 堅角清汁
                new PlannedStatus(189.96, 6, 2, 1951, 15.0f, 0, 0, 16, -0.80), // D3 → H1 策動
                new PlannedStatus(190.09, 3, 2, 2618, 15.0f, 0, 0, 16, -0.67), // H2 → H1 堅角清汁
                new PlannedStatus(190.09, 6, 5, 1951, 15.0f, 0, 0, 16, -0.67), // D3 → D2 策動
                new PlannedStatus(190.22, 3, 6, 2618, 15.0f, 0, 0, 16, -0.54), // H2 → D3 堅角清汁
                new PlannedStatus(190.22, 6, 0, 1951, 15.0f, 0, 0, 16, -0.54), // D3 → MT 策動
                new PlannedStatus(190.36, 6, 1, 1951, 15.0f, 0, 0, 16, -0.40), // D3 → ST 策動
                new PlannedStatus(190.49, 6, 4, 1951, 15.0f, 0, 0, 16, -0.27), // D3 → D1 策動
                new PlannedStatus(190.63, 6, 7, 1951, 15.0f, 0, 0, 16, -0.13), // D3 → D4 策動
                new PlannedStatus(190.76, 6, 3, 1951, 15.0f, 0, 0, 16, 0.00), // D3 → H2 策動
                new PlannedStatus(191.03, 2, 0, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → MT 節制
                new PlannedStatus(191.03, 2, 1, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → ST 節制
                new PlannedStatus(191.03, 2, 2, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → H1 節制
                new PlannedStatus(191.03, 2, 3, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → H2 節制
                new PlannedStatus(191.03, 2, 4, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → D1 節制
                new PlannedStatus(191.03, 2, 5, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → D2 節制
                new PlannedStatus(191.03, 2, 6, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → D3 節制
                new PlannedStatus(191.03, 2, 7, 1873, 3.6f, 0, 0, 16, 0.27), // H1 → D4 節制
                new PlannedStatus(193.57, 2, 0, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → MT 狀態 3903
                new PlannedStatus(193.57, 2, 1, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → ST 狀態 3903
                new PlannedStatus(193.57, 2, 2, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → H1 狀態 3903
                new PlannedStatus(193.57, 2, 3, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → H2 狀態 3903
                new PlannedStatus(193.57, 2, 4, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → D1 狀態 3903
                new PlannedStatus(193.57, 2, 5, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → D2 狀態 3903
                new PlannedStatus(193.57, 2, 6, 3903, 10.0f, 0, 26977, 17, -1.83), // H1 → D3 狀態 3903
                new PlannedStatus(193.57, 2, 7, 3903, 10.0f, 0, 0, 17, -1.83), // H1 → D4 狀態 3903
                new PlannedStatus(194.64, 2, 0, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → MT 節制
                new PlannedStatus(194.64, 2, 1, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → ST 節制
                new PlannedStatus(194.64, 2, 2, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → H1 節制
                new PlannedStatus(194.64, 2, 3, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → H2 節制
                new PlannedStatus(194.64, 2, 4, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → D1 節制
                new PlannedStatus(194.64, 2, 5, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → D2 節制
                new PlannedStatus(194.64, 2, 6, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → D3 節制
                new PlannedStatus(194.64, 2, 7, 1873, 3.0f, 0, 0, 17, -0.76), // H1 → D4 節制
                new PlannedStatus(197.66, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(197.66, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(197.66, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(197.66, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(197.66, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(197.66, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(197.66, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(197.66, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(198.15, 3, 0, 2609, 30.0f, 0, 22716, 18, -1.87), // H2 → MT 均衡預後
                new PlannedStatus(198.15, 3, 1, 2609, 30.0f, 0, 36374, 18, -1.87), // H2 → ST 均衡預後
                new PlannedStatus(198.15, 3, 2, 2609, 30.0f, 0, 0, 18, -1.87), // H2 → H1 均衡預後
                new PlannedStatus(198.15, 3, 3, 2609, 30.0f, 0, 22003, 18, -1.87), // H2 → H2 均衡預後
                new PlannedStatus(198.15, 3, 4, 2609, 30.0f, 0, 22312, 18, -1.87), // H2 → D1 均衡預後
                new PlannedStatus(198.15, 3, 5, 2609, 30.0f, 0, 23115, 18, -1.87), // H2 → D2 均衡預後
                new PlannedStatus(198.15, 3, 6, 2609, 30.0f, 0, 23238, 18, -1.87), // H2 → D3 均衡預後
                new PlannedStatus(198.15, 3, 7, 2609, 30.0f, 0, 22010, 18, -1.87), // H2 → D4 均衡預後
                new PlannedStatus(200.65, 2, 0, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → MT 節制
                new PlannedStatus(200.65, 2, 1, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → ST 節制
                new PlannedStatus(200.65, 2, 2, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → H1 節制
                new PlannedStatus(200.65, 2, 3, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → H2 節制
                new PlannedStatus(200.65, 2, 4, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → D1 節制
                new PlannedStatus(200.65, 2, 5, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → D2 節制
                new PlannedStatus(200.65, 2, 6, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → D3 節制
                new PlannedStatus(200.65, 2, 7, 1873, 3.0f, 0, 0, 18, 0.62), // H1 → D4 節制
                new PlannedStatus(203.68, 2, 0, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → MT 節制
                new PlannedStatus(203.68, 2, 1, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → ST 節制
                new PlannedStatus(203.68, 2, 2, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → H1 節制
                new PlannedStatus(203.68, 2, 3, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → H2 節制
                new PlannedStatus(203.68, 2, 4, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → D1 節制
                new PlannedStatus(203.68, 2, 5, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → D2 節制
                new PlannedStatus(203.68, 2, 6, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → D3 節制
                new PlannedStatus(203.68, 2, 7, 1873, 3.0f, 0, 0, 19, -0.98), // H1 → D4 節制
                new PlannedStatus(205.95, 3, 0, 2609, 30.0f, 0, 22359, 19, 1.30), // H2 → MT 均衡預後
                new PlannedStatus(205.95, 3, 1, 2609, 30.0f, 0, 22096, 19, 1.30), // H2 → ST 均衡預後
                new PlannedStatus(205.95, 3, 2, 2609, 30.0f, 0, 37105, 19, 1.30), // H2 → H1 均衡預後
                new PlannedStatus(205.95, 3, 3, 2609, 30.0f, 0, 22294, 19, 1.30), // H2 → H2 均衡預後
                new PlannedStatus(205.95, 3, 4, 2609, 30.0f, 0, 22730, 19, 1.30), // H2 → D1 均衡預後
                new PlannedStatus(205.95, 3, 5, 2609, 30.0f, 0, 22863, 19, 1.30), // H2 → D2 均衡預後
                new PlannedStatus(205.95, 3, 6, 2609, 30.0f, 0, 22032, 19, 1.30), // H2 → D3 均衡預後
                new PlannedStatus(205.95, 3, 7, 2609, 30.0f, 0, 36295, 19, 1.30), // H2 → D4 均衡預後
                new PlannedStatus(206.66, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(206.66, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(206.66, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(206.66, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(206.66, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(206.66, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(206.66, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(206.66, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(209.65, 2, 6, 1873, 5.0f, 0), // H1 → D3 節制
                new PlannedStatus(209.65, 2, 0, 1873, 5.0f, 0), // H1 → MT 節制
                new PlannedStatus(209.65, 2, 1, 1873, 5.0f, 0), // H1 → ST 節制
                new PlannedStatus(209.65, 2, 2, 1873, 5.0f, 0), // H1 → H1 節制
                new PlannedStatus(209.65, 2, 3, 1873, 5.0f, 0), // H1 → H2 節制
                new PlannedStatus(209.65, 2, 4, 1873, 5.0f, 0), // H1 → D1 節制
                new PlannedStatus(209.65, 2, 5, 1873, 5.0f, 0), // H1 → D2 節制
                new PlannedStatus(209.65, 2, 7, 1873, 5.0f, 0), // H1 → D4 節制
                new PlannedStatus(211.48, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(211.48, 3, 0, 3365, 30.0f, 0, 18679), // H2 → MT 狀態 3365
                new PlannedStatus(211.48, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(211.48, 3, 1, 3365, 30.0f, 0, 29858), // H2 → ST 狀態 3365
                new PlannedStatus(211.48, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(211.48, 3, 2, 3365, 30.0f, 0, 19058), // H2 → H1 狀態 3365
                new PlannedStatus(211.48, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(211.48, 3, 3, 3365, 30.0f, 0, 19399), // H2 → H2 狀態 3365
                new PlannedStatus(211.48, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(211.48, 3, 4, 3365, 30.0f, 0, 18790), // H2 → D1 狀態 3365
                new PlannedStatus(211.48, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(211.48, 3, 5, 3365, 30.0f, 0, 19237), // H2 → D2 狀態 3365
                new PlannedStatus(211.48, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(211.48, 3, 6, 3365, 30.0f, 0, 29562), // H2 → D3 狀態 3365
                new PlannedStatus(211.48, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(211.48, 3, 7, 3365, 30.0f, 0, 29294), // H2 → D4 狀態 3365
                new PlannedStatus(212.68, 4, -1, 1195, 15.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(213.44, 1, -1, 1193, 15.0f, 0, 0, 20, -1.91), // ST → 首領 雪仇
                new PlannedStatus(213.57, 2, 2, 1219, 10.0f, 0, 0, 20, -1.78), // H1 → H1 全大赦（告解）
                new PlannedStatus(213.70, 2, 1, 1219, 10.0f, 0, 0, 20, -1.65), // H1 → ST 全大赦（告解）
                new PlannedStatus(213.84, 2, 7, 1219, 10.0f, 0, 0, 20, -1.52), // H1 → D4 全大赦（告解）
                new PlannedStatus(213.97, 2, 3, 1219, 10.0f, 0, 0, 20, -1.38), // H1 → H2 全大赦（告解）
                new PlannedStatus(214.11, 2, 0, 1219, 10.0f, 0, 0, 20, -1.25), // H1 → MT 全大赦（告解）
                new PlannedStatus(214.20, 1, 0, 1176, 5.0f, 0, 0, 20, -1.16), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.20, 1, 3, 1176, 5.0f, 0, 0, 20, -1.16), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.20, 1, 4, 1176, 5.0f, 0, 0, 20, -1.16), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.20, 1, 5, 1176, 5.0f, 0, 0, 20, -1.16), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.20, 1, 6, 1176, 5.0f, 0, 0, 20, -1.16), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.20, 1, 7, 1176, 5.0f, 0, 0, 20, -1.16), // ST → D4 武裝戍衛（範圍內隊員）
                new PlannedStatus(214.24, 2, 5, 1219, 10.0f, 0, 0, 20, -1.12), // H1 → D2 全大赦（告解）
                new PlannedStatus(214.37, 2, 6, 1219, 10.0f, 0, 0, 20, -0.98), // H1 → D3 全大赦（告解）
                new PlannedStatus(214.51, 2, 4, 1219, 10.0f, 0, 0, 20, -0.85), // H1 → D1 全大赦（告解）
                new PlannedStatus(223.50, 3, 0, 2607, 30.0f, 0, 63399), // H2 → MT 均衡診斷
                new PlannedStatus(223.50, 3, 0, 2608, 30.0f, 0, 63399), // H2 → MT 狀態 2608
                new PlannedStatus(225.02, 3, 0, 2642, 15.0f, 0), // H2 → MT 狀態 2642
                new PlannedStatus(226.00, 3, 1, 2607, 30.0f, 0, 40748), // H2 → ST 均衡診斷
                new PlannedStatus(227.33, 3, 1, 2619, 13.2f, 0), // H2 → ST 寄生清汁
                new PlannedStatus(236.99, 0, 0, 1894, 15.0f, 0), // MT → MT 暗黑布道
                new PlannedStatus(237.13, 0, 3, 1894, 15.0f, 0), // MT → H2 暗黑布道
                new PlannedStatus(237.26, 0, 2, 1894, 15.0f, 0), // MT → H1 暗黑布道
                new PlannedStatus(237.40, 0, 4, 1894, 15.0f, 0), // MT → D1 暗黑布道
                new PlannedStatus(237.53, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(237.66, 0, -1, 1193, 15.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(237.66, 0, 6, 1894, 15.0f, 0), // MT → D3 暗黑布道
                new PlannedStatus(237.80, 0, 1, 1894, 15.0f, 0), // MT → ST 暗黑布道
                new PlannedStatus(237.93, 0, 7, 1894, 15.0f, 0), // MT → D4 暗黑布道
                new PlannedStatus(238.33, 7, -1, 1203, 15.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(238.78, 3, 0, 2609, 30.0f, 0, 21049), // H2 → MT 均衡預後
                new PlannedStatus(238.78, 3, 1, 2609, 30.0f, 0, 20466), // H2 → ST 均衡預後
                new PlannedStatus(238.78, 3, 2, 2609, 30.0f, 0, 20023), // H2 → H1 均衡預後
                new PlannedStatus(238.78, 3, 3, 2609, 30.0f, 0, 33444), // H2 → H2 均衡預後
                new PlannedStatus(238.78, 3, 4, 2609, 30.0f, 0, 21063), // H2 → D1 均衡預後
                new PlannedStatus(238.78, 3, 5, 2609, 30.0f, 0, 20242), // H2 → D2 均衡預後
                new PlannedStatus(238.78, 3, 6, 2609, 30.0f, 0, 20757), // H2 → D3 均衡預後
                new PlannedStatus(238.78, 3, 7, 2609, 30.0f, 0, 20833), // H2 → D4 均衡預後
                new PlannedStatus(239.98, 1, 0, 1362, 30.0f, 0, 23315), // ST → MT 聖光幕簾
                new PlannedStatus(239.98, 1, 1, 1362, 30.0f, 0, 23315), // ST → ST 聖光幕簾
                new PlannedStatus(239.98, 1, 2, 1362, 30.0f, 0, 23315), // ST → H1 聖光幕簾
                new PlannedStatus(239.98, 1, 3, 1362, 30.0f, 0, 23315), // ST → H2 聖光幕簾
                new PlannedStatus(239.98, 1, 4, 1362, 30.0f, 0, 23315), // ST → D1 聖光幕簾
                new PlannedStatus(239.98, 1, 5, 1362, 30.0f, 0, 23315), // ST → D2 聖光幕簾
                new PlannedStatus(239.98, 1, 6, 1362, 30.0f, 0, 23315), // ST → D3 聖光幕簾
                new PlannedStatus(239.98, 1, 7, 1362, 30.0f, 0, 23315), // ST → D4 聖光幕簾
                new PlannedStatus(240.24, 5, 5, 2597, 5.0f, 0, 16286), // D2 → D2 神秘紋
                new PlannedStatus(240.29, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(240.42, 3, 6, 2618, 15.0f, 0, 0, 21, -1.96), // H2 → D3 堅角清汁
                new PlannedStatus(240.56, 3, 1, 2618, 15.0f, 0, 0, 21, -1.83), // H2 → ST 堅角清汁
                new PlannedStatus(240.69, 3, 7, 2618, 15.0f, 0, 0, 21, -1.69), // H2 → D4 堅角清汁
                new PlannedStatus(240.82, 3, 5, 2618, 15.0f, 0, 0, 21, -1.56), // H2 → D2 堅角清汁
                new PlannedStatus(240.96, 3, 0, 2618, 15.0f, 0, 0, 21, -1.43), // H2 → MT 堅角清汁
                new PlannedStatus(241.09, 3, 2, 2618, 15.0f, 0, 0, 21, -1.29), // H2 → H1 堅角清汁
                new PlannedStatus(241.23, 3, 4, 2618, 15.0f, 0, 0, 21, -1.16), // H2 → D1 堅角清汁
            },
            new PlannedCast[]
            {
                new PlannedCast(6.06, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(6.46, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(7.22, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(7.35, 4, 7549, -1), // D1 牽制
                new PlannedCast(7.84, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(7.93, 0, 7535, -1), // MT 雪仇
                new PlannedCast(8.42, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(10.69, 4, 83, 4), // D1 龍劍
                new PlannedCast(10.92, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(12.70, 2, 3571, -1), // H1 法令
                new PlannedCast(12.84, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(13.41, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(13.50, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(15.96, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(17.87, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(18.27, 4, 83, 4), // D1 龍劍
                new PlannedCast(20.40, 3, 24291, 1), // H2 均衡診斷
                new PlannedCast(21.12, 3, 24303, 1), // H2 寄生清汁
                new PlannedCast(26.47, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(32.00, 7, 7560, -1), // D4 昏亂
                new PlannedCast(33.60, 1, 7384, -1), // ST 聖靈
                new PlannedCast(34.27, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(34.98, 1, 7535, -1), // ST 雪仇
                new PlannedCast(35.43, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(36.18, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(36.18, 5, 7549, -1), // D2 牽制
                new PlannedCast(36.63, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(39.88, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(44.20, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(46.16, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(49.87, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(50.93, 0, 36927, 0), // MT 暗影衛
                new PlannedCast(51.11, 1, 7384, -1), // ST 聖靈
                new PlannedCast(51.69, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(52.49, 1, 30, 1), // ST 神聖領域
                new PlannedCast(53.12, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(53.83, 0, 25754, 0), // MT 獻奉
                new PlannedCast(54.32, 2, 25861, 0), // H1 水流幕
                new PlannedCast(54.54, 1, 7382, 0), // ST 干預
                new PlannedCast(54.90, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(56.60, 2, 3571, -1), // H1 法令
                new PlannedCast(60.87, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(64.98, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(65.06, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(68.41, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(69.12, 3, 24310, -1), // H2 整體論
                new PlannedCast(69.21, 2, 16536, 2), // H1 節制
                new PlannedCast(69.25, 4, 83, 4), // D1 龍劍
                new PlannedCast(71.43, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(73.26, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(73.97, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(76.15, 6, 16889, -1), // D3 策動
                new PlannedCast(76.47, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(76.69, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(79.01, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(81.50, 1, 7384, -1), // ST 聖靈
                new PlannedCast(81.82, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(82.53, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(86.09, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(90.01, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(90.10, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(91.17, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(99.01, 1, 7384, -1), // ST 聖靈
                new PlannedCast(100.04, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(103.64, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(104.45, 2, 3571, -1), // H1 法令
                new PlannedCast(110.86, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(110.95, 1, 7535, -1), // ST 雪仇
                new PlannedCast(111.84, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(115.27, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(116.12, 3, 24318, -1), // H2 魂靈風息
                new PlannedCast(116.66, 1, 7384, -1), // ST 聖靈
                new PlannedCast(116.70, 3, 27524, -1), // H2 魂靈風息
                new PlannedCast(117.77, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(118.66, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(120.40, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(120.98, 4, 7549, -1), // D1 牽制
                new PlannedCast(121.83, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(129.32, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(131.15, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(133.64, 3, 24291, 1), // H2 均衡診斷
                new PlannedCast(134.36, 3, 24303, 1), // H2 寄生清汁
                new PlannedCast(136.00, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(136.67, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(136.76, 4, 83, 4), // D1 龍劍
                new PlannedCast(139.25, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(139.43, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(141.75, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(144.02, 4, 83, 4), // D1 龍劍
                new PlannedCast(144.28, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(144.64, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(144.73, 2, 3571, -1), // H1 法令
                new PlannedCast(145.08, 7, 7560, -1), // D4 昏亂
                new PlannedCast(146.82, 1, 7384, -1), // ST 聖靈
                new PlannedCast(147.09, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(147.58, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(149.76, 5, 7549, -1), // D2 牽制
                new PlannedCast(152.34, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(157.15, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(159.79, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(164.34, 1, 7384, -1), // ST 聖靈
                new PlannedCast(167.24, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(168.57, 1, 36920, 1), // ST 極致防禦
                new PlannedCast(169.82, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(170.62, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(170.76, 0, 25754, 1), // MT 獻奉
                new PlannedCast(171.52, 2, 25861, 1), // H1 水流幕
                new PlannedCast(172.81, 1, 25746, 1), // ST 聖盾陣
                new PlannedCast(173.03, 0, 3638, 0), // MT 技能 3638
                new PlannedCast(173.83, 2, 7432, 1), // H1 神祝禱
                new PlannedCast(177.31, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(179.62, 2, 140, 0), // H1 技能 140
                new PlannedCast(180.07, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(182.07, 1, 7384, -1), // ST 聖靈
                new PlannedCast(183.23, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(184.97, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(188.49, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(189.20, 6, 16889, -1), // D3 策動
                new PlannedCast(189.60, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(190.18, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(190.40, 2, 16536, 2), // H1 節制
                new PlannedCast(193.57, 2, 37011, -1), // H1 技能 37011
                new PlannedCast(194.64, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(196.02, 2, 3571, -1), // H1 法令
                new PlannedCast(196.19, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(197.13, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(198.15, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(199.62, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(199.67, 4, 83, 4), // D1 龍劍
                new PlannedCast(201.76, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(205.95, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(207.11, 1, 7384, -1), // ST 聖靈
                new PlannedCast(207.82, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(209.03, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(211.48, 3, 24310, -1), // H2 整體論
                new PlannedCast(211.70, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(212.14, 4, 7549, -1), // D1 牽制
                new PlannedCast(212.82, 1, 7535, -1), // ST 雪仇
                new PlannedCast(215.31, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(222.84, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(223.50, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(226.00, 3, 24291, 1), // H2 均衡診斷
                new PlannedCast(226.66, 3, 24303, 1), // H2 寄生清汁
                new PlannedCast(229.20, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(229.96, 1, 7384, -1), // ST 聖靈
                new PlannedCast(233.03, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(236.33, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(236.68, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(237.04, 0, 7535, -1), // MT 雪仇
                new PlannedCast(237.71, 7, 7560, -1), // D4 昏亂
                new PlannedCast(238.78, 3, 37034, -1), // H2 均衡預後II
                new PlannedCast(239.49, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(239.98, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(240.56, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(243.81, 3, 24299, -1), // H2 靈橡清汁
                new PlannedCast(247.42, 2, 3571, -1), // H1 法令
                new PlannedCast(248.04, 0, 3632, -1), // MT 噬魂斬
                new PlannedCast(250.81, 4, 83, 4), // D1 龍劍
                new PlannedCast(252.45, 1, 16459, -1), // ST 技能 16459
                new PlannedCast(254.95, 1, 25748, -1), // ST 技能 25748
                new PlannedCast(257.00, 0, 3643, -1), // MT 精雕怒斬
                new PlannedCast(257.45, 1, 25749, -1), // ST 技能 25749
                new PlannedCast(259.94, 1, 25750, -1), // ST 技能 25750
                new PlannedCast(262.44, 1, 7384, -1), // ST 聖靈
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.94, 3, 0, 15948, true, 1002604),
                new PlannedHeal(3.30, 3, 0, 15912, true, 1002604),
                new PlannedHeal(4.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(4.81, 3, 0, 15726, true, 1002604),
                new PlannedHeal(4.95, 2, 0, 10364, true, 1001911),
                new PlannedHeal(4.95, 2, 1, 10105, true, 1001911),
                new PlannedHeal(4.95, 2, 2, 6208, true, 1001911),
                new PlannedHeal(4.95, 2, 3, 10045, true, 1001911),
                new PlannedHeal(4.95, 2, 4, 6257, true, 1001911),
                new PlannedHeal(4.95, 2, 5, 6381, true, 1001911),
                new PlannedHeal(4.95, 2, 6, 10236, true, 1001911),
                new PlannedHeal(4.95, 2, 7, 6374, true, 1001911),
                new PlannedHeal(5.66, 2, 0, 10037, true, 1001911),
                new PlannedHeal(5.66, 2, 1, 10319, true, 1001911),
                new PlannedHeal(5.66, 2, 2, 6288, true, 1001911),
                new PlannedHeal(5.66, 2, 3, 9952, true, 1001911),
                new PlannedHeal(5.66, 2, 4, 6378, true, 1001911),
                new PlannedHeal(5.66, 2, 5, 10260, true, 1001911),
                new PlannedHeal(5.66, 2, 6, 6284, true, 1001911),
                new PlannedHeal(5.66, 2, 7, 10069, true, 1001911),
                new PlannedHeal(6.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(7.13, 0, 0, 23073, false, 3632),
                new PlannedHeal(8.51, 3, 1, 6105, true, 1002938),
                new PlannedHeal(8.51, 3, 6, 6197, true, 1002938),
                new PlannedHeal(8.55, 3, 5, 9959, true, 1002938),
                new PlannedHeal(8.60, 3, 3, 6616, true, 1002938),
                new PlannedHeal(8.64, 2, 0, 6198, true, 1001911),
                new PlannedHeal(8.64, 2, 1, 6530, true, 1001911),
                new PlannedHeal(8.64, 2, 2, 10078, true, 1001911),
                new PlannedHeal(8.64, 2, 3, 6190, true, 1001911),
                new PlannedHeal(8.64, 2, 4, 10378, true, 1001911),
                new PlannedHeal(8.64, 2, 5, 6333, true, 1001911),
                new PlannedHeal(8.64, 2, 6, 6527, true, 1001911),
                new PlannedHeal(8.64, 2, 7, 10342, true, 1001911),
                new PlannedHeal(8.64, 3, 2, 10104, true, 1002938),
                new PlannedHeal(8.78, 3, 3, 10190, false, 37034),
                new PlannedHeal(8.91, 3, 2, 10138, false, 37034),
                new PlannedHeal(8.96, 3, 4, 10488, true, 1002938),
                new PlannedHeal(9.00, 3, 0, 6294, true, 1002938),
                new PlannedHeal(9.04, 1, 1, 19339, false, 16459),
                new PlannedHeal(9.04, 3, 6, 10144, false, 37034),
                new PlannedHeal(9.04, 3, 7, 6003, true, 1002938),
                new PlannedHeal(9.18, 3, 7, 6367, false, 37034),
                new PlannedHeal(9.31, 3, 5, 9924, false, 37034),
                new PlannedHeal(9.44, 3, 1, 6295, false, 37034),
                new PlannedHeal(9.58, 3, 4, 6352, false, 37034),
                new PlannedHeal(9.71, 3, 0, 6201, false, 37034),
                new PlannedHeal(10.96, 3, 0, 16755, true, 1002604),
                new PlannedHeal(11.54, 3, 1, 6608, true, 1002938),
                new PlannedHeal(11.54, 3, 6, 6518, true, 1002938),
                new PlannedHeal(11.58, 3, 5, 6477, true, 1002938),
                new PlannedHeal(11.63, 3, 3, 9554, true, 1002938),
                new PlannedHeal(11.67, 2, 0, 10105, true, 1001911),
                new PlannedHeal(11.67, 2, 1, 6240, true, 1001911),
                new PlannedHeal(11.67, 2, 2, 6296, true, 1001911),
                new PlannedHeal(11.67, 2, 3, 10482, true, 1001911),
                new PlannedHeal(11.67, 2, 4, 9926, true, 1001911),
                new PlannedHeal(11.67, 2, 5, 10096, true, 1001911),
                new PlannedHeal(11.67, 2, 6, 6374, true, 1001911),
                new PlannedHeal(11.67, 2, 7, 10054, true, 1001911),
                new PlannedHeal(11.67, 3, 2, 9873, true, 1002938),
                new PlannedHeal(11.99, 3, 4, 6275, true, 1002938),
                new PlannedHeal(12.03, 3, 0, 6517, true, 1002938),
                new PlannedHeal(12.08, 3, 7, 6308, true, 1002938),
                new PlannedHeal(12.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(12.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(12.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(13.28, 4, 4, 12330, false, 1000116, 1, 1.20),
                new PlannedHeal(13.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(13.46, 3, 0, 10500, true, 1002604),
                new PlannedHeal(13.50, 2, 2, 41110, false, 3571, 1, 1.42),
                new PlannedHeal(13.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(13.63, 2, 6, 40960, false, 3571, 1, 1.56),
                new PlannedHeal(13.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(13.77, 2, 7, 25268, false, 3571, 1, 1.69),
                new PlannedHeal(13.90, 2, 3, 25460, false, 3571, 1, 1.83),
                new PlannedHeal(14.04, 2, 5, 41500, false, 3571, 1, 1.96),
                new PlannedHeal(14.17, 2, 4, 25257, false, 3571, 1, 2.10),
                new PlannedHeal(14.26, 3, 3, 24649, false, 24299, 1, 2.18),
                new PlannedHeal(14.30, 0, 0, 24147, false, 3643, 1, 2.23),
                new PlannedHeal(14.30, 1, 1, 29560, false, 25749, 1, 2.23),
                new PlannedHeal(14.30, 2, 1, 41322, false, 3571, 1, 2.23),
                new PlannedHeal(14.39, 3, 2, 25736, false, 24299),
                new PlannedHeal(14.44, 2, 0, 41170, false, 3571),
                new PlannedHeal(14.53, 3, 1, 8933, true, 1002938),
                new PlannedHeal(14.53, 3, 6, 8757, true, 1002938),
                new PlannedHeal(14.53, 3, 7, 25583, false, 24299),
                new PlannedHeal(14.53, 5, 1, 3469, true, 1002598),
                new PlannedHeal(14.53, 5, 6, 3400, true, 1002598),
                new PlannedHeal(14.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(14.57, 3, 5, 6150, true, 1002938),
                new PlannedHeal(14.57, 5, 5, 2388, true, 1002598),
                new PlannedHeal(14.61, 3, 3, 6316, true, 1002938),
                new PlannedHeal(14.61, 5, 3, 2453, true, 1002598),
                new PlannedHeal(14.66, 2, 0, 6550, true, 1001911),
                new PlannedHeal(14.66, 2, 1, 10027, true, 1001911),
                new PlannedHeal(14.66, 2, 2, 6382, true, 1001911),
                new PlannedHeal(14.66, 2, 3, 10423, true, 1001911),
                new PlannedHeal(14.66, 2, 4, 6193, true, 1001911),
                new PlannedHeal(14.66, 2, 5, 6352, true, 1001911),
                new PlannedHeal(14.66, 2, 6, 6519, true, 1001911),
                new PlannedHeal(14.66, 2, 7, 6476, true, 1001911),
                new PlannedHeal(14.66, 3, 2, 5999, true, 1002938),
                new PlannedHeal(14.66, 3, 6, 25577, false, 24299),
                new PlannedHeal(14.66, 5, 2, 2329, true, 1002598),
                new PlannedHeal(14.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(14.93, 3, 4, 25911, false, 24299),
                new PlannedHeal(14.97, 3, 4, 6408, true, 1002938),
                new PlannedHeal(14.97, 5, 4, 2489, true, 1002598),
                new PlannedHeal(15.02, 3, 0, 6356, true, 1002938),
                new PlannedHeal(15.02, 5, 0, 2468, true, 1002598),
                new PlannedHeal(15.06, 3, 7, 6377, true, 1002938),
                new PlannedHeal(15.06, 5, 7, 2476, true, 1002598),
                new PlannedHeal(15.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(15.96, 3, 0, 16986, true, 1002604),
                new PlannedHeal(16.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(16.67, 0, 0, 2362, true, 1302),
                new PlannedHeal(16.84, 1, 1, 29306, false, 25750),
                new PlannedHeal(17.51, 3, 1, 6458, true, 1002938),
                new PlannedHeal(17.51, 3, 6, 6084, true, 1002938),
                new PlannedHeal(17.51, 5, 1, 2508, true, 1002598),
                new PlannedHeal(17.51, 5, 6, 2362, true, 1002598),
                new PlannedHeal(17.56, 3, 5, 6285, true, 1002938),
                new PlannedHeal(17.56, 5, 5, 2440, true, 1002598),
                new PlannedHeal(17.60, 3, 3, 8924, true, 1002938),
                new PlannedHeal(17.60, 5, 3, 3465, true, 1002598),
                new PlannedHeal(17.64, 2, 0, 7702, true, 1001911),
                new PlannedHeal(17.64, 2, 1, 6450, true, 1001911),
                new PlannedHeal(17.64, 2, 2, 6233, true, 1001911),
                new PlannedHeal(17.64, 2, 3, 10128, true, 1001911),
                new PlannedHeal(17.64, 2, 4, 10008, true, 1001911),
                new PlannedHeal(17.64, 2, 5, 6495, true, 1001911),
                new PlannedHeal(17.64, 2, 6, 6471, true, 1001911),
                new PlannedHeal(17.64, 2, 7, 6466, true, 1001911),
                new PlannedHeal(17.64, 3, 2, 6245, true, 1002938),
                new PlannedHeal(17.64, 5, 2, 2425, true, 1002598),
                new PlannedHeal(17.96, 3, 4, 6486, true, 1002938),
                new PlannedHeal(17.96, 5, 4, 2518, true, 1002598),
                new PlannedHeal(18.00, 3, 0, 6267, true, 1002938),
                new PlannedHeal(18.00, 5, 0, 2433, true, 1002598),
                new PlannedHeal(18.05, 3, 7, 6251, true, 1002938),
                new PlannedHeal(18.05, 5, 7, 2427, true, 1002598),
                new PlannedHeal(18.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(18.53, 3, 0, 36356, false, 24291),
                new PlannedHeal(20.54, 3, 1, 6340, true, 1002938),
                new PlannedHeal(20.54, 3, 6, 8722, true, 1002938),
                new PlannedHeal(20.54, 5, 1, 2461, true, 1002598),
                new PlannedHeal(20.54, 5, 6, 3387, true, 1002598),
                new PlannedHeal(20.58, 3, 5, 6201, true, 1002938),
                new PlannedHeal(20.58, 5, 5, 2408, true, 1002598),
                new PlannedHeal(20.63, 3, 3, 6481, true, 1002938),
                new PlannedHeal(20.63, 5, 3, 2517, true, 1002598),
                new PlannedHeal(20.67, 2, 0, 7493, true, 1001911),
                new PlannedHeal(20.67, 2, 1, 10131, true, 1001911),
                new PlannedHeal(20.67, 2, 2, 6422, true, 1001911),
                new PlannedHeal(20.67, 2, 3, 6531, true, 1001911),
                new PlannedHeal(20.67, 2, 4, 6465, true, 1001911),
                new PlannedHeal(20.67, 2, 5, 6541, true, 1001911),
                new PlannedHeal(20.67, 2, 6, 10449, true, 1001911),
                new PlannedHeal(20.67, 2, 7, 10375, true, 1001911),
                new PlannedHeal(20.67, 3, 2, 5979, true, 1002938),
                new PlannedHeal(20.67, 5, 2, 2321, true, 1002598),
                new PlannedHeal(20.98, 3, 4, 8946, true, 1002938),
                new PlannedHeal(20.98, 5, 4, 3474, true, 1002598),
                new PlannedHeal(21.03, 3, 0, 6314, true, 1002938),
                new PlannedHeal(21.03, 5, 0, 2451, true, 1002598),
                new PlannedHeal(21.07, 3, 1, 18543, false, 24291),
                new PlannedHeal(21.07, 3, 7, 6261, true, 1002938),
                new PlannedHeal(21.07, 5, 7, 2431, true, 1002598),
                new PlannedHeal(21.43, 1, 1, 389, true, 1302),
                new PlannedHeal(21.79, 3, 1, 43732, false, 24303),
                new PlannedHeal(23.52, 5, 1, 2336, true, 1002598),
                new PlannedHeal(23.52, 5, 6, 2489, true, 1002598),
                new PlannedHeal(23.57, 3, 0, 19881, true, 1002604),
                new PlannedHeal(23.57, 5, 5, 2333, true, 1002598),
                new PlannedHeal(23.61, 5, 3, 2293, true, 1002598),
                new PlannedHeal(23.66, 2, 0, 7850, true, 1001911),
                new PlannedHeal(23.66, 2, 1, 6365, true, 1001911),
                new PlannedHeal(23.66, 2, 2, 6419, true, 1001911),
                new PlannedHeal(23.66, 2, 3, 6400, true, 1001911),
                new PlannedHeal(23.66, 2, 4, 6307, true, 1001911),
                new PlannedHeal(23.66, 2, 5, 6205, true, 1001911),
                new PlannedHeal(23.66, 2, 6, 6349, true, 1001911),
                new PlannedHeal(23.66, 2, 7, 10147, true, 1001911),
                new PlannedHeal(23.66, 5, 2, 2407, true, 1002598),
                new PlannedHeal(23.97, 5, 4, 2303, true, 1002598),
                new PlannedHeal(24.01, 5, 0, 2294, true, 1002598),
                new PlannedHeal(24.06, 5, 7, 2394, true, 1002598),
                new PlannedHeal(25.08, 3, 0, 20563, true, 1002604),
                new PlannedHeal(26.51, 5, 1, 2416, true, 1002598),
                new PlannedHeal(26.51, 5, 6, 2455, true, 1002598),
                new PlannedHeal(26.56, 5, 5, 2271, true, 1002598),
                new PlannedHeal(26.60, 5, 3, 2486, true, 1002598),
                new PlannedHeal(26.64, 2, 0, 7540, true, 1001911),
                new PlannedHeal(26.64, 2, 1, 6507, true, 1001911),
                new PlannedHeal(26.64, 2, 2, 6380, true, 1001911),
                new PlannedHeal(26.64, 2, 3, 10382, true, 1001911),
                new PlannedHeal(26.64, 2, 4, 6228, true, 1001911),
                new PlannedHeal(26.64, 2, 5, 6290, true, 1001911),
                new PlannedHeal(26.64, 2, 6, 6312, true, 1001911),
                new PlannedHeal(26.64, 2, 7, 6420, true, 1001911),
                new PlannedHeal(26.64, 5, 2, 2300, true, 1002598),
                new PlannedHeal(26.96, 5, 4, 2385, true, 1002598),
                new PlannedHeal(27.00, 5, 0, 2454, true, 1002598),
                new PlannedHeal(27.04, 5, 7, 2483, true, 1002598),
                new PlannedHeal(27.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(28.61, 3, 0, 10859, true, 1002604),
                new PlannedHeal(28.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(30.39, 1, 1, 2331, true, 1302),
                new PlannedHeal(31.19, 3, 0, 17266, true, 1002604),
                new PlannedHeal(33.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(33.60, 3, 0, 9532, true, 1002604),
                new PlannedHeal(34.31, 3, 0, 35282, true, 1002642),
                new PlannedHeal(34.36, 1, 1, 17176, false, 7384),
                new PlannedHeal(34.89, 1, 1, 17494, false, 3540),
                new PlannedHeal(35.03, 1, 7, 16642, false, 3540),
                new PlannedHeal(35.16, 1, 5, 16597, false, 3540),
                new PlannedHeal(35.29, 1, 2, 16640, false, 3540),
                new PlannedHeal(35.43, 1, 0, 17151, false, 3540),
                new PlannedHeal(35.56, 1, 3, 17334, false, 3540),
                new PlannedHeal(35.70, 1, 6, 28093, false, 3540),
                new PlannedHeal(35.83, 1, 4, 28039, false, 3540),
                new PlannedHeal(36.36, 3, 3, 5841, false, 37034),
                new PlannedHeal(36.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(36.50, 3, 1, 5677, false, 37034),
                new PlannedHeal(36.63, 3, 5, 5812, false, 37034, 2, -1.96),
                new PlannedHeal(36.76, 3, 7, 5853, false, 37034, 2, -1.83),
                new PlannedHeal(36.90, 3, 4, 9031, false, 37034, 2, -1.70),
                new PlannedHeal(37.03, 3, 2, 5609, false, 37034, 2, -1.56),
                new PlannedHeal(37.16, 3, 0, 5863, false, 37034, 2, -1.43),
                new PlannedHeal(37.30, 3, 6, 9127, false, 37034, 2, -1.30),
                new PlannedHeal(38.33, 3, 0, 9923, true, 1002604),
                new PlannedHeal(38.50, 3, 1, 5501, true, 1002938),
                new PlannedHeal(38.50, 3, 6, 5781, true, 1002938),
                new PlannedHeal(38.59, 3, 3, 5580, true, 1002938),
                new PlannedHeal(38.59, 3, 5, 5517, true, 1002938),
                new PlannedHeal(38.64, 3, 2, 9478, true, 1002938),
                new PlannedHeal(38.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(38.95, 3, 4, 5718, true, 1002938),
                new PlannedHeal(39.00, 3, 0, 5991, true, 1002938),
                new PlannedHeal(39.04, 3, 7, 5932, true, 1002938),
                new PlannedHeal(39.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(39.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(39.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(40.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(40.46, 2, 2, 23305, false, 16534, 2, 1.87),
                new PlannedHeal(40.60, 2, 0, 36264, false, 16534, 2, 2.00),
                new PlannedHeal(40.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(40.73, 2, 5, 22853, false, 16534),
                new PlannedHeal(40.86, 2, 6, 23347, false, 16534),
                new PlannedHeal(41.00, 2, 7, 23535, false, 16534),
                new PlannedHeal(41.13, 2, 1, 37732, false, 16534),
                new PlannedHeal(41.22, 3, 0, 9498, true, 1002604),
                new PlannedHeal(41.27, 2, 3, 23501, false, 16534),
                new PlannedHeal(41.40, 2, 4, 37292, false, 16534),
                new PlannedHeal(41.53, 3, 1, 6008, true, 1002938),
                new PlannedHeal(41.53, 3, 6, 5762, true, 1002938),
                new PlannedHeal(41.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(41.58, 3, 5, 5455, true, 1002938),
                new PlannedHeal(41.62, 3, 3, 5592, true, 1002938),
                new PlannedHeal(41.66, 3, 2, 5496, true, 1002938),
                new PlannedHeal(41.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(41.98, 3, 4, 5568, true, 1002938),
                new PlannedHeal(42.02, 3, 0, 5703, true, 1002938),
                new PlannedHeal(42.07, 3, 7, 8829, true, 1002938),
                new PlannedHeal(42.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(42.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(42.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(43.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(43.62, 0, 0, 2362, true, 1302),
                new PlannedHeal(43.71, 3, 0, 9612, true, 1002604),
                new PlannedHeal(43.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(44.51, 3, 1, 5559, true, 1002938),
                new PlannedHeal(44.51, 3, 6, 5677, true, 1002938),
                new PlannedHeal(44.51, 6, 6, 1617, true, 1302),
                new PlannedHeal(44.56, 3, 5, 5606, true, 1002938),
                new PlannedHeal(44.60, 3, 3, 8994, true, 1002938),
                new PlannedHeal(44.65, 3, 2, 5595, true, 1002938),
                new PlannedHeal(44.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(44.83, 0, 0, 13327, false, 3632),
                new PlannedHeal(44.96, 3, 4, 5702, true, 1002938),
                new PlannedHeal(45.00, 3, 0, 5564, true, 1002938),
                new PlannedHeal(45.05, 3, 7, 5650, true, 1002938),
                new PlannedHeal(45.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(45.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(45.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(46.21, 3, 0, 9445, true, 1002604),
                new PlannedHeal(46.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(46.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(46.92, 3, 3, 23478, false, 24299),
                new PlannedHeal(47.06, 3, 7, 35802, false, 24299),
                new PlannedHeal(47.19, 3, 5, 36891, false, 24299),
                new PlannedHeal(47.32, 3, 1, 22326, false, 24299),
                new PlannedHeal(47.46, 3, 2, 22891, false, 24299),
                new PlannedHeal(47.50, 3, 1, 5964, true, 1002938),
                new PlannedHeal(47.50, 3, 6, 5560, true, 1002938),
                new PlannedHeal(47.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(47.59, 3, 5, 5634, true, 1002938),
                new PlannedHeal(47.63, 3, 3, 5750, true, 1002938),
                new PlannedHeal(47.68, 3, 2, 5488, true, 1002938),
                new PlannedHeal(47.72, 3, 6, 36753, false, 24299),
                new PlannedHeal(47.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(47.86, 3, 4, 22426, false, 24299),
                new PlannedHeal(47.95, 3, 4, 5467, true, 1002938),
                new PlannedHeal(47.99, 3, 0, 5694, true, 1002938),
                new PlannedHeal(48.08, 3, 7, 5461, true, 1002938),
                new PlannedHeal(48.39, 1, 1, 2331, true, 1302),
                new PlannedHeal(48.71, 3, 0, 9993, true, 1002604),
                new PlannedHeal(48.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(49.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(49.69, 5, 5, 131, true, 1302),
                new PlannedHeal(50.44, 2, 2, 23553, false, 16534),
                new PlannedHeal(50.53, 3, 1, 5740, true, 1002938),
                new PlannedHeal(50.53, 3, 6, 5786, true, 1002938),
                new PlannedHeal(50.58, 3, 5, 9575, true, 1002938),
                new PlannedHeal(50.62, 3, 3, 5978, true, 1002938),
                new PlannedHeal(50.67, 3, 2, 5958, true, 1002938),
                new PlannedHeal(50.71, 2, 1, 36276, false, 16534),
                new PlannedHeal(50.98, 2, 4, 23312, false, 16534),
                new PlannedHeal(50.98, 3, 4, 5637, true, 1002938),
                new PlannedHeal(51.02, 3, 0, 5629, true, 1002938),
                new PlannedHeal(51.07, 3, 7, 5563, true, 1002938),
                new PlannedHeal(51.20, 3, 0, 15725, true, 1002604),
                new PlannedHeal(53.74, 3, 0, 17582, true, 1002604),
                new PlannedHeal(56.24, 3, 0, 11422, true, 1002604),
                new PlannedHeal(57.00, 1, 0, 12870, true, 1002676),
                new PlannedHeal(57.26, 2, 2, 36271, false, 3571, 3, -0.22),
                new PlannedHeal(57.53, 2, 3, 37562, false, 3571, 3, 0.05),
                new PlannedHeal(57.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(58.33, 2, 0, 41197, false, 3571, 3, 0.85),
                new PlannedHeal(58.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(58.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(59.13, 3, 0, 11083, true, 1002604),
                new PlannedHeal(60.03, 1, 0, 19978, true, 1002676),
                new PlannedHeal(60.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(61.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(61.54, 3, 0, 19186, false, 24291, 4, 0.98),
                new PlannedHeal(62.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(63.01, 1, 0, 12060, true, 1002676),
                new PlannedHeal(63.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(63.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(63.99, 3, 0, 18176, true, 1002604),
                new PlannedHeal(64.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(64.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(64.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(65.51, 6, 6, 1617, true, 1302),
                new PlannedHeal(65.60, 0, 0, 24854, false, 3632, 5, 1.07),
                new PlannedHeal(65.64, 2, 2, 22797, false, 16534, 5, 1.11),
                new PlannedHeal(65.78, 2, 0, 42267, false, 16534, 5, 1.25),
                new PlannedHeal(65.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(65.91, 2, 3, 23672, false, 16534, 5, 1.38),
                new PlannedHeal(66.00, 1, 0, 12308, true, 1002676),
                new PlannedHeal(66.04, 2, 4, 37683, false, 16534, 5, 1.52),
                new PlannedHeal(66.18, 2, 5, 35821, false, 16534, 5, 1.65),
                new PlannedHeal(66.31, 2, 7, 23738, false, 16534, 5, 1.78),
                new PlannedHeal(66.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(66.45, 2, 6, 36906, false, 16534, 5, 1.92),
                new PlannedHeal(66.49, 3, 0, 10875, true, 1002604),
                new PlannedHeal(66.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(67.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(67.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(68.54, 6, 6, 1617, true, 1302),
                new PlannedHeal(68.76, 4, 4, 1634, true, 1302),
                new PlannedHeal(69.34, 3, 3, 9025, false, 37034),
                new PlannedHeal(69.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(69.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(69.47, 3, 0, 6745, false, 37034),
                new PlannedHeal(69.61, 3, 7, 9295, false, 37034),
                new PlannedHeal(69.74, 3, 4, 5666, false, 37034),
                new PlannedHeal(69.79, 3, 3, 17561, false, 24310),
                new PlannedHeal(69.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(69.88, 3, 5, 5584, false, 37034),
                new PlannedHeal(69.92, 3, 7, 16768, false, 24310),
                new PlannedHeal(70.01, 3, 6, 9229, false, 37034),
                new PlannedHeal(70.05, 3, 4, 17366, false, 24310),
                new PlannedHeal(70.14, 3, 2, 9046, false, 37034),
                new PlannedHeal(70.19, 3, 0, 20300, false, 24310),
                new PlannedHeal(70.28, 3, 1, 5888, false, 37034),
                new PlannedHeal(70.32, 3, 5, 16745, false, 24310),
                new PlannedHeal(70.45, 3, 2, 17554, false, 24310),
                new PlannedHeal(70.59, 3, 1, 17559, false, 24310),
                new PlannedHeal(70.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(70.72, 3, 6, 26968, false, 24310),
                new PlannedHeal(71.52, 0, 0, 51651, true, 1003902),
                new PlannedHeal(71.57, 3, 0, 11077, true, 1002604),
                new PlannedHeal(72.06, 1, 1, 17532, false, 16459),
                new PlannedHeal(72.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(74.24, 3, 0, 9777, true, 1002604),
                new PlannedHeal(74.60, 1, 1, 17471, false, 25748),
                new PlannedHeal(74.73, 0, 0, 21903, false, 3643),
                new PlannedHeal(75.40, 1, 1, 305, true, 1302),
                new PlannedHeal(76.73, 3, 0, 9997, true, 1002604),
                new PlannedHeal(77.62, 3, 3, 8729, true, 1002938),
                new PlannedHeal(77.98, 3, 4, 5576, true, 1002938),
                new PlannedHeal(78.02, 3, 0, 5928, true, 1002938),
                new PlannedHeal(78.07, 3, 7, 6016, true, 1002938),
                new PlannedHeal(79.23, 3, 0, 9512, true, 1002604),
                new PlannedHeal(79.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(79.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(79.72, -1, 0, 21747, false, 25863, 6, 0.58),
                new PlannedHeal(79.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(79.86, -1, 1, 21978, false, 25863, 6, 0.72),
                new PlannedHeal(79.90, 1, 1, 16875, false, 25750, 6, 0.76),
                new PlannedHeal(79.99, -1, 5, 21892, false, 25863, 6, 0.85),
                new PlannedHeal(80.12, -1, 4, 21667, false, 25863, 6, 0.98),
                new PlannedHeal(80.25, -1, 7, 34574, false, 25863, 6, 1.12),
                new PlannedHeal(80.39, -1, 2, 35026, false, 25863, 6, 1.25),
                new PlannedHeal(80.52, -1, 6, 22283, false, 25863, 6, 1.38),
                new PlannedHeal(80.52, 3, 1, 5848, true, 1002938),
                new PlannedHeal(80.52, 3, 6, 5824, true, 1002938),
                new PlannedHeal(80.52, 5, 1, 2240, true, 1002598),
                new PlannedHeal(80.52, 5, 6, 2231, true, 1002598),
                new PlannedHeal(80.57, 3, 5, 8142, true, 1002938),
                new PlannedHeal(80.57, 5, 5, 3119, true, 1002598),
                new PlannedHeal(80.61, 3, 3, 8095, true, 1002938),
                new PlannedHeal(80.61, 5, 3, 3100, true, 1002598),
                new PlannedHeal(80.66, -1, 3, 22159, false, 25863, 6, 1.52),
                new PlannedHeal(80.66, 3, 2, 5675, true, 1002938),
                new PlannedHeal(80.66, 5, 2, 2174, true, 1002598),
                new PlannedHeal(80.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(80.97, 3, 4, 5651, true, 1002938),
                new PlannedHeal(80.97, 5, 4, 2164, true, 1002598),
                new PlannedHeal(81.01, 3, 0, 5778, true, 1002938),
                new PlannedHeal(81.01, 5, 0, 2214, true, 1002598),
                new PlannedHeal(81.06, 3, 7, 8175, true, 1002938),
                new PlannedHeal(81.06, 5, 7, 3131, true, 1002598),
                new PlannedHeal(81.24, 3, 0, 15563, true, 1002604),
                new PlannedHeal(83.20, 3, 0, 15689, true, 1002604),
                new PlannedHeal(83.51, 3, 1, 5675, true, 1002938),
                new PlannedHeal(83.51, 3, 6, 5509, true, 1002938),
                new PlannedHeal(83.51, 5, 1, 2174, true, 1002598),
                new PlannedHeal(83.51, 5, 6, 2110, true, 1002598),
                new PlannedHeal(83.60, 3, 3, 8511, true, 1002938),
                new PlannedHeal(83.60, 3, 5, 5690, true, 1002938),
                new PlannedHeal(83.60, 5, 3, 3260, true, 1002598),
                new PlannedHeal(83.60, 5, 5, 2179, true, 1002598),
                new PlannedHeal(83.64, 3, 2, 5830, true, 1002938),
                new PlannedHeal(83.64, 5, 2, 2233, true, 1002598),
                new PlannedHeal(83.77, 4, 4, 990, true, 1302),
                new PlannedHeal(83.95, 2, 4, 11315, true, 1003904),
                new PlannedHeal(83.95, 3, 4, 5498, true, 1002938),
                new PlannedHeal(83.95, 5, 4, 2106, true, 1002598),
                new PlannedHeal(84.00, 2, 0, 11596, true, 1003904),
                new PlannedHeal(84.00, 3, 0, 5634, true, 1002938),
                new PlannedHeal(84.00, 5, 0, 2158, true, 1002598),
                new PlannedHeal(84.04, 2, 7, 11457, true, 1003904),
                new PlannedHeal(84.04, 3, 7, 5567, true, 1002938),
                new PlannedHeal(84.04, 5, 7, 2132, true, 1002598),
                new PlannedHeal(84.40, -1, 4, 22433, false, 25863, 7, 0.58),
                new PlannedHeal(84.40, 1, 1, 1514, true, 1302),
                new PlannedHeal(84.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(84.53, -1, 5, 22177, false, 25863, 7, 0.71),
                new PlannedHeal(84.66, -1, 7, 36324, false, 25863, 7, 0.84),
                new PlannedHeal(84.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(85.07, -1, 2, 34899, false, 25863, 7, 1.25),
                new PlannedHeal(85.20, -1, 6, 21652, false, 25863, 7, 1.38),
                new PlannedHeal(85.33, -1, 3, 21976, false, 25863, 7, 1.51),
                new PlannedHeal(85.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(85.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(86.54, 2, 1, 11423, true, 1003904),
                new PlannedHeal(86.54, 2, 6, 14016, true, 1003904),
                new PlannedHeal(86.54, 3, 1, 5551, true, 1002938),
                new PlannedHeal(86.54, 3, 6, 6810, true, 1002938),
                new PlannedHeal(86.54, 5, 1, 2126, true, 1002598),
                new PlannedHeal(86.54, 5, 6, 2608, true, 1002598),
                new PlannedHeal(86.54, 6, 6, 1617, true, 1302),
                new PlannedHeal(86.58, 2, 5, 11422, true, 1003904),
                new PlannedHeal(86.58, 3, 5, 5550, true, 1002938),
                new PlannedHeal(86.58, 5, 5, 2125, true, 1002598),
                new PlannedHeal(86.62, 2, 3, 11585, true, 1003904),
                new PlannedHeal(86.62, 3, 3, 5630, true, 1002938),
                new PlannedHeal(86.62, 5, 3, 2157, true, 1002598),
                new PlannedHeal(86.67, 2, 2, 11879, true, 1003904),
                new PlannedHeal(86.67, 3, 2, 5771, true, 1002938),
                new PlannedHeal(86.67, 5, 2, 2211, true, 1002598),
                new PlannedHeal(86.98, 2, 4, 11612, true, 1003904),
                new PlannedHeal(86.98, 3, 4, 5643, true, 1002938),
                new PlannedHeal(86.98, 5, 4, 2161, true, 1002598),
                new PlannedHeal(87.02, 2, 0, 11560, true, 1003904),
                new PlannedHeal(87.02, 3, 0, 5618, true, 1002938),
                new PlannedHeal(87.02, 3, 3, 5607, false, 37034, 8, -1.38),
                new PlannedHeal(87.02, 5, 0, 2152, true, 1002598),
                new PlannedHeal(87.07, 2, 7, 17193, true, 1003904),
                new PlannedHeal(87.07, 3, 7, 8355, true, 1002938),
                new PlannedHeal(87.07, 5, 7, 3200, true, 1002598),
                new PlannedHeal(87.16, 3, 0, 5670, false, 37034, 8, -1.25),
                new PlannedHeal(87.29, 3, 5, 5678, false, 37034, 8, -1.12),
                new PlannedHeal(87.42, 3, 7, 5752, false, 37034, 8, -0.98),
                new PlannedHeal(87.56, 3, 4, 5752, false, 37034, 8, -0.85),
                new PlannedHeal(87.69, 3, 2, 5890, false, 37034, 8, -0.71),
                new PlannedHeal(87.83, 3, 1, 5622, false, 37034, 8, -0.58),
                new PlannedHeal(87.96, 3, 6, 5830, false, 37034, 8, -0.44),
                new PlannedHeal(88.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(88.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(89.03, -1, 7, 21887, false, 25863, 8, 0.62),
                new PlannedHeal(89.16, -1, 6, 21970, false, 25863, 8, 0.76),
                new PlannedHeal(89.30, -1, 5, 22257, false, 25863, 8, 0.89),
                new PlannedHeal(89.30, 3, 0, 10007, true, 1002604),
                new PlannedHeal(89.43, -1, 0, 22659, false, 25863, 8, 1.03),
                new PlannedHeal(89.52, 2, 1, 11457, true, 1003904),
                new PlannedHeal(89.52, 2, 6, 13317, true, 1003904),
                new PlannedHeal(89.52, 3, 1, 5567, true, 1002938),
                new PlannedHeal(89.52, 3, 6, 6471, true, 1002938),
                new PlannedHeal(89.52, 5, 1, 2132, true, 1002598),
                new PlannedHeal(89.52, 5, 6, 2478, true, 1002598),
                new PlannedHeal(89.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(89.56, -1, 4, 22489, false, 25863, 8, 1.16),
                new PlannedHeal(89.56, 2, 5, 11732, true, 1003904),
                new PlannedHeal(89.56, 3, 5, 5702, true, 1002938),
                new PlannedHeal(89.56, 5, 5, 2184, true, 1002598),
                new PlannedHeal(89.61, 2, 3, 11706, true, 1003904),
                new PlannedHeal(89.61, 3, 3, 5688, true, 1002938),
                new PlannedHeal(89.61, 5, 3, 2179, true, 1002598),
                new PlannedHeal(89.65, 2, 2, 11295, true, 1003904),
                new PlannedHeal(89.65, 3, 2, 5488, true, 1002938),
                new PlannedHeal(89.65, 5, 2, 2102, true, 1002598),
                new PlannedHeal(89.70, -1, 1, 35633, false, 25863, 8, 1.29),
                new PlannedHeal(89.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(89.83, -1, 2, 21967, false, 25863, 8, 1.43),
                new PlannedHeal(89.97, -1, 3, 22349, false, 25863, 8, 1.56),
                new PlannedHeal(89.97, 2, 4, 12094, true, 1003904),
                new PlannedHeal(89.97, 3, 4, 5877, true, 1002938),
                new PlannedHeal(89.97, 5, 4, 2251, true, 1002598),
                new PlannedHeal(90.01, 2, 0, 11649, true, 1003904),
                new PlannedHeal(90.01, 3, 0, 5661, true, 1002938),
                new PlannedHeal(90.01, 5, 0, 2168, true, 1002598),
                new PlannedHeal(90.06, 2, 7, 11189, true, 1003904),
                new PlannedHeal(90.06, 3, 7, 5437, true, 1002938),
                new PlannedHeal(90.06, 5, 7, 2083, true, 1002598),
                new PlannedHeal(90.68, 2, 2, 22608, false, 16534),
                new PlannedHeal(90.95, 2, 4, 11747, true, 1001219),
                new PlannedHeal(91.44, 3, 3, 837, true, 1302),
                new PlannedHeal(92.10, 3, 3, 5681, false, 37034, 9, -0.94),
                new PlannedHeal(92.24, 3, 5, 5683, false, 37034, 9, -0.80),
                new PlannedHeal(92.37, 3, 0, 9054, false, 37034, 9, -0.67),
                new PlannedHeal(92.51, 2, 1, 13799, true, 1003904),
                new PlannedHeal(92.51, 2, 6, 13694, true, 1003904),
                new PlannedHeal(92.51, 3, 1, 6705, true, 1002938),
                new PlannedHeal(92.51, 3, 6, 5613, false, 37034, 9, -0.53),
                new PlannedHeal(92.51, 3, 6, 6654, true, 1002938),
                new PlannedHeal(92.51, 5, 1, 2568, true, 1002598),
                new PlannedHeal(92.51, 5, 6, 2549, true, 1002598),
                new PlannedHeal(92.60, 2, 3, 18188, true, 1003904),
                new PlannedHeal(92.60, 2, 5, 15472, true, 1003904),
                new PlannedHeal(92.60, 3, 5, 7519, true, 1002938),
                new PlannedHeal(92.60, 5, 3, 3385, true, 1002598),
                new PlannedHeal(92.60, 5, 5, 2880, true, 1002598),
                new PlannedHeal(92.64, 2, 2, 11984, true, 1003904),
                new PlannedHeal(92.64, 3, 2, 5819, false, 37034, 9, -0.40),
                new PlannedHeal(92.64, 3, 2, 5824, true, 1002938),
                new PlannedHeal(92.64, 5, 2, 2231, true, 1002598),
                new PlannedHeal(92.77, 3, 4, 5580, false, 37034, 9, -0.27),
                new PlannedHeal(92.91, 3, 1, 5821, false, 37034, 9, -0.13),
                new PlannedHeal(92.95, 2, 4, 11966, true, 1003904),
                new PlannedHeal(92.95, 5, 4, 2227, true, 1002598),
                new PlannedHeal(93.00, 2, 0, 12686, true, 1003904),
                new PlannedHeal(93.00, 3, 0, 6165, true, 1002938),
                new PlannedHeal(93.00, 5, 0, 2361, true, 1002598),
                new PlannedHeal(93.04, 3, 7, 9187, false, 37034, 9, 0.00),
                new PlannedHeal(93.04, 2, 7, 11164, true, 1003904),
                new PlannedHeal(93.04, 5, 7, 2078, true, 1002598),
                new PlannedHeal(93.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(93.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(93.53, -1, 3, 22660, false, 25863, 9, 0.49),
                new PlannedHeal(93.66, -1, 2, 21820, false, 25863, 9, 0.62),
                new PlannedHeal(93.80, -1, 5, 35728, false, 25863, 9, 0.76),
                new PlannedHeal(93.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(93.84, 3, 0, 9970, true, 1002604),
                new PlannedHeal(93.93, -1, 0, 22081, false, 25863, 9, 0.89),
                new PlannedHeal(94.06, -1, 4, 22009, false, 25863, 9, 1.02),
                new PlannedHeal(94.20, -1, 1, 22434, false, 25863, 9, 1.16),
                new PlannedHeal(94.33, -1, 7, 36183, false, 25863, 9, 1.29),
                new PlannedHeal(94.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(94.47, -1, 6, 21785, false, 25863, 9, 1.43),
                new PlannedHeal(94.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(95.09, -1, 2, 17996, false, 25864, 9, 2.05),
                new PlannedHeal(95.22, -1, 7, 11224, false, 25864),
                new PlannedHeal(95.36, -1, 5, 11183, false, 25864),
                new PlannedHeal(95.49, -1, 4, 17615, false, 25864),
                new PlannedHeal(95.53, 2, 1, 11173, true, 1003904),
                new PlannedHeal(95.53, 2, 6, 11505, true, 1003904),
                new PlannedHeal(95.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(95.58, 2, 0, 10070, true, 1001911),
                new PlannedHeal(95.58, 2, 1, 6488, true, 1001911),
                new PlannedHeal(95.58, 2, 2, 6441, true, 1001911),
                new PlannedHeal(95.58, 2, 3, 6311, true, 1001911),
                new PlannedHeal(95.58, 2, 4, 6372, true, 1001911),
                new PlannedHeal(95.58, 2, 5, 11784, true, 1003904),
                new PlannedHeal(95.58, 2, 5, 6463, true, 1001911),
                new PlannedHeal(95.58, 2, 6, 6252, true, 1001911),
                new PlannedHeal(95.58, 2, 7, 6227, true, 1001911),
                new PlannedHeal(95.62, -1, 1, 11093, false, 25864),
                new PlannedHeal(95.62, 2, 3, 18194, true, 1003904),
                new PlannedHeal(95.67, 2, 0, 6439, true, 1001911),
                new PlannedHeal(95.67, 2, 1, 6287, true, 1001911),
                new PlannedHeal(95.67, 2, 2, 11951, true, 1003904),
                new PlannedHeal(95.67, 2, 2, 6561, true, 1001911),
                new PlannedHeal(95.67, 2, 3, 6397, true, 1001911),
                new PlannedHeal(95.67, 2, 4, 6259, true, 1001911),
                new PlannedHeal(95.67, 2, 5, 6294, true, 1001911),
                new PlannedHeal(95.67, 2, 6, 6344, true, 1001911),
                new PlannedHeal(95.67, 2, 7, 6516, true, 1001911),
                new PlannedHeal(95.76, -1, 0, 11163, false, 25864),
                new PlannedHeal(95.76, 4, 4, 1634, true, 1302),
                new PlannedHeal(95.98, 2, 4, 18819, true, 1003904),
                new PlannedHeal(96.02, -1, 6, 11420, false, 25864),
                new PlannedHeal(96.02, 2, 0, 11190, true, 1003904),
                new PlannedHeal(96.07, 2, 7, 11592, true, 1003904),
                new PlannedHeal(96.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(96.83, 3, 0, 17564, true, 1002604),
                new PlannedHeal(98.52, 2, 1, 17651, true, 1003904),
                new PlannedHeal(98.52, 2, 6, 11815, true, 1003904),
                new PlannedHeal(98.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(98.56, 2, 5, 11048, true, 1003904),
                new PlannedHeal(98.61, 2, 3, 11165, true, 1003904),
                new PlannedHeal(98.65, 2, 0, 6433, true, 1001911),
                new PlannedHeal(98.65, 2, 1, 6260, true, 1001911),
                new PlannedHeal(98.65, 2, 2, 18052, true, 1003904),
                new PlannedHeal(98.65, 2, 2, 6211, true, 1001911),
                new PlannedHeal(98.65, 2, 3, 10474, true, 1001911),
                new PlannedHeal(98.65, 2, 4, 6343, true, 1001911),
                new PlannedHeal(98.65, 2, 5, 10393, true, 1001911),
                new PlannedHeal(98.65, 2, 6, 6560, true, 1001911),
                new PlannedHeal(98.65, 2, 7, 9957, true, 1001911),
                new PlannedHeal(99.32, 3, 0, 16782, true, 1002604),
                new PlannedHeal(99.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(99.77, 1, 1, 31023, false, 7384),
                new PlannedHeal(100.66, 0, 0, 22755, false, 3632),
                new PlannedHeal(100.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(101.64, 2, 0, 6221, true, 1001911),
                new PlannedHeal(101.64, 2, 1, 6402, true, 1001911),
                new PlannedHeal(101.64, 2, 2, 6439, true, 1001911),
                new PlannedHeal(101.64, 2, 3, 6503, true, 1001911),
                new PlannedHeal(101.64, 2, 4, 6472, true, 1001911),
                new PlannedHeal(101.64, 2, 5, 6338, true, 1001911),
                new PlannedHeal(101.64, 2, 6, 6502, true, 1001911),
                new PlannedHeal(101.64, 2, 7, 9987, true, 1001911),
                new PlannedHeal(101.77, 3, 0, 10525, true, 1002604),
                new PlannedHeal(102.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(104.58, 3, 3, 6409, false, 37034),
                new PlannedHeal(104.67, 2, 0, 6282, true, 1001911),
                new PlannedHeal(104.67, 2, 1, 6256, true, 1001911),
                new PlannedHeal(104.67, 2, 2, 6480, true, 1001911),
                new PlannedHeal(104.67, 2, 3, 6474, true, 1001911),
                new PlannedHeal(104.67, 2, 4, 6187, true, 1001911),
                new PlannedHeal(104.67, 2, 5, 6267, true, 1001911),
                new PlannedHeal(104.67, 2, 6, 6252, true, 1001911),
                new PlannedHeal(104.67, 2, 7, 10067, true, 1001911),
                new PlannedHeal(104.71, 3, 1, 6345, false, 37034),
                new PlannedHeal(104.85, 3, 5, 6352, false, 37034),
                new PlannedHeal(104.98, 3, 6, 6184, false, 37034),
                new PlannedHeal(105.12, 3, 7, 6232, false, 37034),
                new PlannedHeal(105.25, 2, 2, 25025, false, 3571),
                new PlannedHeal(105.25, 3, 4, 10156, false, 37034),
                new PlannedHeal(105.38, 3, 2, 6320, false, 37034),
                new PlannedHeal(105.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(105.52, 2, 1, 25300, false, 3571),
                new PlannedHeal(105.52, 3, 0, 6156, false, 37034),
                new PlannedHeal(105.78, 2, 4, 25769, false, 3571),
                new PlannedHeal(106.81, 3, 0, 10536, true, 1002604),
                new PlannedHeal(107.66, 2, 0, 9917, true, 1001911),
                new PlannedHeal(107.66, 2, 1, 10017, true, 1001911),
                new PlannedHeal(107.66, 2, 2, 6418, true, 1001911),
                new PlannedHeal(107.66, 2, 3, 6558, true, 1001911),
                new PlannedHeal(107.66, 2, 4, 6243, true, 1001911),
                new PlannedHeal(107.66, 2, 5, 6507, true, 1001911),
                new PlannedHeal(107.66, 2, 6, 6553, true, 1001911),
                new PlannedHeal(107.66, 2, 7, 6505, true, 1001911),
                new PlannedHeal(109.31, 3, 0, 17263, true, 1002604),
                new PlannedHeal(110.64, 2, 0, 6433, true, 1001911),
                new PlannedHeal(110.64, 2, 1, 6432, true, 1001911),
                new PlannedHeal(110.64, 2, 2, 6400, true, 1001911),
                new PlannedHeal(110.64, 2, 3, 6286, true, 1001911),
                new PlannedHeal(110.64, 2, 4, 6234, true, 1001911),
                new PlannedHeal(110.64, 2, 5, 6420, true, 1001911),
                new PlannedHeal(110.64, 2, 6, 6356, true, 1001911),
                new PlannedHeal(110.64, 2, 7, 6459, true, 1001911),
                new PlannedHeal(111.35, 3, 0, 17048, true, 1002604),
                new PlannedHeal(113.54, 3, 1, 6117, true, 1002938),
                new PlannedHeal(113.54, 3, 6, 9307, true, 1002938),
                new PlannedHeal(113.54, 5, 1, 2376, true, 1002598),
                new PlannedHeal(113.54, 5, 6, 3615, true, 1002598),
                new PlannedHeal(113.59, 3, 5, 6499, true, 1002938),
                new PlannedHeal(113.59, 5, 5, 2524, true, 1002598),
                new PlannedHeal(113.63, 3, 3, 8620, true, 1002938),
                new PlannedHeal(113.63, 5, 3, 3348, true, 1002598),
                new PlannedHeal(113.67, 3, 2, 5988, true, 1002938),
                new PlannedHeal(113.67, 5, 2, 2326, true, 1002598),
                new PlannedHeal(113.67, 2, 0, 10069, true, 1001911),
                new PlannedHeal(113.67, 2, 1, 6240, true, 1001911),
                new PlannedHeal(113.67, 2, 2, 6326, true, 1001911),
                new PlannedHeal(113.67, 2, 3, 6370, true, 1001911),
                new PlannedHeal(113.67, 2, 4, 6222, true, 1001911),
                new PlannedHeal(113.67, 2, 5, 6264, true, 1001911),
                new PlannedHeal(113.67, 2, 6, 6461, true, 1001911),
                new PlannedHeal(113.67, 2, 7, 6473, true, 1001911),
                new PlannedHeal(113.94, 3, 4, 6429, true, 1002938),
                new PlannedHeal(113.94, 5, 4, 2497, true, 1002598),
                new PlannedHeal(114.03, 3, 0, 6241, true, 1002938),
                new PlannedHeal(114.03, 5, 0, 2424, true, 1002598),
                new PlannedHeal(114.08, 3, 7, 6072, true, 1002938),
                new PlannedHeal(114.08, 5, 7, 2358, true, 1002598),
                new PlannedHeal(114.30, 3, 0, 10752, true, 1002604),
                new PlannedHeal(114.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(115.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(115.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(115.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(115.85, 2, 2, 25408, false, 16534, 10, 1.29),
                new PlannedHeal(115.99, 2, 3, 24923, false, 16534, 10, 1.42),
                new PlannedHeal(116.12, 2, 5, 39534, false, 16534, 10, 1.56),
                new PlannedHeal(116.25, 2, 1, 26122, false, 16534, 10, 1.69),
                new PlannedHeal(116.39, 2, 6, 41122, false, 16534, 10, 1.82),
                new PlannedHeal(116.52, 2, 0, 24711, false, 16534, 10, 1.96),
                new PlannedHeal(116.52, 3, 1, 6314, true, 1002938),
                new PlannedHeal(116.52, 3, 6, 6127, true, 1002938),
                new PlannedHeal(116.52, 5, 1, 2452, true, 1002598),
                new PlannedHeal(116.52, 5, 6, 2380, true, 1002598),
                new PlannedHeal(116.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(116.57, 3, 5, 6197, true, 1002938),
                new PlannedHeal(116.57, 5, 5, 2407, true, 1002598),
                new PlannedHeal(116.61, 3, 3, 6206, true, 1002938),
                new PlannedHeal(116.61, 5, 3, 2411, true, 1002598),
                new PlannedHeal(116.66, 2, 7, 24678, false, 16534, 10, 2.09),
                new PlannedHeal(116.66, 3, 2, 6401, true, 1002938),
                new PlannedHeal(116.66, 5, 2, 2486, true, 1002598),
                new PlannedHeal(116.66, 2, 0, 10364, true, 1001911),
                new PlannedHeal(116.66, 2, 1, 6472, true, 1001911),
                new PlannedHeal(116.66, 2, 2, 6483, true, 1001911),
                new PlannedHeal(116.66, 2, 3, 6366, true, 1001911),
                new PlannedHeal(116.66, 2, 4, 6396, true, 1001911),
                new PlannedHeal(116.66, 2, 5, 6201, true, 1001911),
                new PlannedHeal(116.66, 2, 6, 6561, true, 1001911),
                new PlannedHeal(116.66, 2, 7, 6259, true, 1001911),
                new PlannedHeal(116.70, 3, 0, 10696, true, 1002604),
                new PlannedHeal(116.79, 2, 4, 41419, false, 16534, 10, 2.23),
                new PlannedHeal(116.79, 3, 3, 38137, false, 27524, 10, 2.23),
                new PlannedHeal(116.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(116.93, 3, 0, 38788, false, 27524),
                new PlannedHeal(116.97, 3, 4, 8805, true, 1002938),
                new PlannedHeal(116.97, 5, 4, 3420, true, 1002598),
                new PlannedHeal(117.02, 3, 0, 6163, true, 1002938),
                new PlannedHeal(117.02, 5, 0, 2393, true, 1002598),
                new PlannedHeal(117.06, 3, 5, 37789, false, 27524),
                new PlannedHeal(117.06, 3, 7, 9233, true, 1002938),
                new PlannedHeal(117.06, 5, 7, 3586, true, 1002598),
                new PlannedHeal(117.19, 3, 6, 38233, false, 27524),
                new PlannedHeal(117.33, 3, 7, 38804, false, 27524),
                new PlannedHeal(117.42, 1, 1, 19313, false, 7384),
                new PlannedHeal(117.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(117.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(117.46, 3, 4, 37165, false, 27524),
                new PlannedHeal(117.59, 3, 2, 38142, false, 27524),
                new PlannedHeal(117.73, 3, 1, 37039, false, 27524),
                new PlannedHeal(117.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(118.35, 2, 2, 26013, false, 16534),
                new PlannedHeal(118.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(118.48, 2, 3, 40698, false, 16534),
                new PlannedHeal(119.02, 2, 6, 25511, false, 16534),
                new PlannedHeal(119.15, 2, 7, 24865, false, 16534),
                new PlannedHeal(119.29, 2, 4, 25922, false, 16534),
                new PlannedHeal(119.51, 3, 1, 9196, true, 1002938),
                new PlannedHeal(119.51, 3, 6, 6461, true, 1002938),
                new PlannedHeal(119.51, 5, 1, 3572, true, 1002598),
                new PlannedHeal(119.51, 5, 6, 2510, true, 1002598),
                new PlannedHeal(119.56, 3, 5, 6325, true, 1002938),
                new PlannedHeal(119.56, 5, 5, 2457, true, 1002598),
                new PlannedHeal(119.60, 3, 3, 6161, false, 37034),
                new PlannedHeal(119.60, 3, 3, 6073, true, 1002938),
                new PlannedHeal(119.60, 5, 3, 2359, true, 1002598),
                new PlannedHeal(119.64, 3, 2, 8959, true, 1002938),
                new PlannedHeal(119.64, 5, 2, 3480, true, 1002598),
                new PlannedHeal(119.74, 3, 0, 9989, false, 37034),
                new PlannedHeal(119.87, 3, 5, 9969, false, 37034),
                new PlannedHeal(119.96, 3, 4, 6150, true, 1002938),
                new PlannedHeal(119.96, 5, 4, 2388, true, 1002598),
                new PlannedHeal(120.00, 3, 0, 6441, true, 1002938),
                new PlannedHeal(120.00, 3, 2, 10069, false, 37034),
                new PlannedHeal(120.00, 5, 0, 2502, true, 1002598),
                new PlannedHeal(120.05, 3, 7, 6194, true, 1002938),
                new PlannedHeal(120.05, 5, 7, 2406, true, 1002598),
                new PlannedHeal(120.13, 3, 6, 6323, false, 37034),
                new PlannedHeal(120.27, 3, 1, 6124, false, 37034),
                new PlannedHeal(120.40, 3, 7, 9817, false, 37034),
                new PlannedHeal(120.54, 3, 4, 10176, false, 37034),
                new PlannedHeal(121.78, 3, 0, 15492, true, 1002604),
                new PlannedHeal(122.50, 3, 1, 6232, true, 1002938),
                new PlannedHeal(122.50, 3, 6, 6385, true, 1002938),
                new PlannedHeal(122.50, 5, 1, 2421, true, 1002598),
                new PlannedHeal(122.50, 5, 6, 2480, true, 1002598),
                new PlannedHeal(122.59, 3, 5, 6189, true, 1002938),
                new PlannedHeal(122.59, 5, 5, 2404, true, 1002598),
                new PlannedHeal(122.63, 3, 3, 6194, true, 1002938),
                new PlannedHeal(122.63, 5, 3, 2406, true, 1002598),
                new PlannedHeal(122.67, 3, 2, 5995, true, 1002938),
                new PlannedHeal(122.67, 5, 2, 2328, true, 1002598),
                new PlannedHeal(122.94, 3, 4, 6007, true, 1002938),
                new PlannedHeal(122.94, 5, 4, 2333, true, 1002598),
                new PlannedHeal(123.03, 3, 0, 6352, true, 1002938),
                new PlannedHeal(123.03, 5, 0, 2467, true, 1002598),
                new PlannedHeal(123.08, 3, 7, 6183, true, 1002938),
                new PlannedHeal(123.08, 5, 7, 2401, true, 1002598),
                new PlannedHeal(124.28, 3, 0, 9919, true, 1002604),
                new PlannedHeal(125.53, 3, 1, 6142, true, 1002938),
                new PlannedHeal(125.53, 3, 6, 6227, true, 1002938),
                new PlannedHeal(125.53, 5, 1, 2385, true, 1002598),
                new PlannedHeal(125.53, 5, 6, 2418, true, 1002598),
                new PlannedHeal(125.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(125.58, 3, 5, 6307, true, 1002938),
                new PlannedHeal(125.58, 5, 5, 2449, true, 1002598),
                new PlannedHeal(125.62, 3, 3, 6208, true, 1002938),
                new PlannedHeal(125.62, 5, 3, 2411, true, 1002598),
                new PlannedHeal(125.67, 3, 2, 6463, true, 1002938),
                new PlannedHeal(125.67, 5, 2, 2510, true, 1002598),
                new PlannedHeal(125.76, 4, 4, 1634, true, 1302),
                new PlannedHeal(125.98, 3, 4, 6327, true, 1002938),
                new PlannedHeal(125.98, 5, 4, 2458, true, 1002598),
                new PlannedHeal(126.02, 3, 0, 6536, true, 1002938),
                new PlannedHeal(126.02, 5, 0, 2539, true, 1002598),
                new PlannedHeal(126.07, 3, 7, 6328, true, 1002938),
                new PlannedHeal(126.07, 5, 7, 2458, true, 1002598),
                new PlannedHeal(126.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(126.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(126.78, 3, 0, 10020, true, 1002604),
                new PlannedHeal(126.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(127.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(127.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(127.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(128.30, 3, 0, 15933, true, 1002604),
                new PlannedHeal(128.52, 3, 1, 11839, true, 1002620),
                new PlannedHeal(128.52, 3, 6, 7674, true, 1002620),
                new PlannedHeal(128.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(128.56, 3, 5, 12066, true, 1002620),
                new PlannedHeal(128.61, 3, 3, 12049, true, 1002620),
                new PlannedHeal(128.65, 3, 2, 7712, true, 1002620),
                new PlannedHeal(128.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(128.97, 3, 4, 7101, true, 1002620),
                new PlannedHeal(129.01, 3, 0, 11944, true, 1002620),
                new PlannedHeal(129.06, 3, 7, 7178, true, 1002620),
                new PlannedHeal(129.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(129.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(129.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(129.95, 0, 0, 15016, false, 3632),
                new PlannedHeal(130.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(130.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(130.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(131.50, 3, 1, 7289, true, 1002620),
                new PlannedHeal(131.50, 3, 6, 7731, true, 1002620),
                new PlannedHeal(131.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(131.59, 3, 5, 11785, true, 1002620),
                new PlannedHeal(131.64, 3, 3, 7201, true, 1002620),
                new PlannedHeal(131.68, 3, 2, 11439, true, 1002620),
                new PlannedHeal(131.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(131.82, 3, 0, 36358, false, 24291),
                new PlannedHeal(131.95, 3, 4, 7299, true, 1002620),
                new PlannedHeal(131.99, 3, 0, 11585, true, 1002620),
                new PlannedHeal(132.04, 3, 7, 7194, true, 1002620),
                new PlannedHeal(132.39, 1, 1, 2331, true, 1302),
                new PlannedHeal(132.39, 7, 7, 1466, true, 1302),
                new PlannedHeal(132.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(133.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(133.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(134.31, 3, 1, 30420, false, 24291),
                new PlannedHeal(134.53, 3, 1, 11323, true, 1002620),
                new PlannedHeal(134.53, 3, 6, 11767, true, 1002620),
                new PlannedHeal(134.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(134.58, 3, 5, 7790, true, 1002620),
                new PlannedHeal(134.62, 3, 3, 11714, true, 1002620),
                new PlannedHeal(134.67, 3, 2, 7638, true, 1002620),
                new PlannedHeal(134.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(134.98, 3, 4, 7282, true, 1002620),
                new PlannedHeal(135.02, 3, 0, 7591, true, 1002620),
                new PlannedHeal(135.02, 3, 1, 42820, false, 24303),
                new PlannedHeal(135.07, 3, 7, 11652, true, 1002620),
                new PlannedHeal(135.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(135.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(135.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(136.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(136.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(136.80, 3, 0, 12562, true, 1002604),
                new PlannedHeal(137.29, 1, 1, 34103, false, 16459),
                new PlannedHeal(137.47, 0, 0, 28408, false, 3643),
                new PlannedHeal(137.52, 3, 1, 7706, true, 1002620),
                new PlannedHeal(137.52, 3, 6, 11746, true, 1002620),
                new PlannedHeal(137.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(137.56, 3, 5, 7791, true, 1002620),
                new PlannedHeal(137.61, 3, 3, 7815, true, 1002620),
                new PlannedHeal(137.65, 3, 2, 7319, true, 1002620),
                new PlannedHeal(137.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(137.96, 3, 4, 7689, true, 1002620),
                new PlannedHeal(138.01, 3, 0, 12339, true, 1002620),
                new PlannedHeal(138.05, 3, 7, 7766, true, 1002620),
                new PlannedHeal(138.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(138.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(139.43, 3, 0, 12577, true, 1002604),
                new PlannedHeal(139.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(139.48, 4, 4, 11743, false, 1000116),
                new PlannedHeal(139.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(139.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(140.19, 3, 3, 39739, false, 24299),
                new PlannedHeal(140.32, 3, 0, 29635, false, 24299),
                new PlannedHeal(140.46, 3, 4, 39223, false, 24299),
                new PlannedHeal(140.50, 3, 1, 11445, true, 1002620),
                new PlannedHeal(140.50, 3, 6, 12320, true, 1002620),
                new PlannedHeal(140.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(140.59, 3, 5, 41350, false, 24299),
                new PlannedHeal(140.59, 3, 5, 11421, true, 1002620),
                new PlannedHeal(140.63, 3, 3, 12006, true, 1002620),
                new PlannedHeal(140.68, 3, 2, 11882, true, 1002620),
                new PlannedHeal(140.86, 3, 6, 24649, false, 24299),
                new PlannedHeal(140.94, 3, 4, 12313, true, 1002620),
                new PlannedHeal(140.99, 3, 2, 24583, false, 24299),
                new PlannedHeal(141.03, 3, 0, 7307, true, 1002620),
                new PlannedHeal(141.08, 3, 7, 7321, true, 1002620),
                new PlannedHeal(141.12, 3, 7, 24962, false, 24299),
                new PlannedHeal(141.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(141.52, 3, 0, 16941, true, 1002604),
                new PlannedHeal(141.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(142.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(142.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(142.68, 1, 1, 32457, false, 25749),
                new PlannedHeal(143.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(144.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(144.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(144.60, 3, 0, 9533, true, 1002604),
                new PlannedHeal(144.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(145.17, 1, 1, 19101, false, 25750),
                new PlannedHeal(145.40, 2, 2, 39902, false, 3571),
                new PlannedHeal(145.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(145.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(145.66, 2, 6, 24845, false, 3571),
                new PlannedHeal(145.93, 2, 3, 25845, false, 3571),
                new PlannedHeal(146.20, 2, 0, 40144, false, 3571),
                new PlannedHeal(146.33, 2, 7, 41501, false, 3571),
                new PlannedHeal(146.51, 3, 1, 5661, true, 1002938),
                new PlannedHeal(146.51, 3, 6, 8965, true, 1002938),
                new PlannedHeal(146.56, 3, 5, 9111, true, 1002938),
                new PlannedHeal(146.60, 3, 3, 6014, true, 1002938),
                new PlannedHeal(146.65, 3, 2, 5935, true, 1002938),
                new PlannedHeal(146.96, 3, 4, 5798, true, 1002938),
                new PlannedHeal(147.00, 3, 0, 5604, true, 1002938),
                new PlannedHeal(147.05, 3, 7, 8764, true, 1002938),
                new PlannedHeal(148.03, 3, 3, 5802, false, 37034),
                new PlannedHeal(148.16, 3, 7, 8989, false, 37034),
                new PlannedHeal(148.20, 1, 1, 18561, false, 3540),
                new PlannedHeal(148.29, 3, 0, 5658, false, 37034),
                new PlannedHeal(148.34, 1, 7, 18772, false, 3540),
                new PlannedHeal(148.43, 3, 6, 5767, false, 37034),
                new PlannedHeal(148.47, 1, 3, 18487, false, 3540),
                new PlannedHeal(148.56, 3, 1, 5573, false, 37034),
                new PlannedHeal(148.60, 1, 0, 30766, false, 3540),
                new PlannedHeal(148.69, 3, 5, 5683, false, 37034),
                new PlannedHeal(148.74, 1, 6, 18535, false, 3540),
                new PlannedHeal(148.83, 3, 2, 9100, false, 37034),
                new PlannedHeal(148.87, 1, 5, 18714, false, 3540),
                new PlannedHeal(148.96, 3, 4, 5655, false, 37034),
                new PlannedHeal(149.00, 1, 4, 29871, false, 3540),
                new PlannedHeal(149.14, 1, 2, 18869, false, 3540),
                new PlannedHeal(149.54, 3, 1, 9118, true, 1002938),
                new PlannedHeal(149.54, 3, 6, 5461, true, 1002938),
                new PlannedHeal(149.58, 3, 5, 8962, true, 1002938),
                new PlannedHeal(149.63, 3, 3, 8689, true, 1002938),
                new PlannedHeal(149.67, 3, 2, 5795, true, 1002938),
                new PlannedHeal(149.98, 3, 4, 5811, true, 1002938),
                new PlannedHeal(150.02, 3, 0, 5862, true, 1002938),
                new PlannedHeal(150.07, 3, 7, 9194, true, 1002938),
                new PlannedHeal(150.43, 3, 0, 15712, true, 1002604),
                new PlannedHeal(152.52, 3, 1, 5550, true, 1002938),
                new PlannedHeal(152.52, 3, 6, 9212, true, 1002938),
                new PlannedHeal(152.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(152.56, 3, 5, 5720, true, 1002938),
                new PlannedHeal(152.61, 3, 3, 5825, true, 1002938),
                new PlannedHeal(152.65, 3, 2, 8850, true, 1002938),
                new PlannedHeal(152.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(152.92, 3, 0, 9685, true, 1002604),
                new PlannedHeal(152.97, 0, 0, 13221, false, 3632, 12, 1.16),
                new PlannedHeal(152.97, 3, 4, 5629, true, 1002938),
                new PlannedHeal(153.01, 3, 0, 5458, true, 1002938),
                new PlannedHeal(153.05, 3, 7, 5452, true, 1002938),
                new PlannedHeal(153.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(153.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(153.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(154.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(154.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(154.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(155.42, 3, 0, 15399, true, 1002604),
                new PlannedHeal(155.51, 3, 1, 5833, true, 1002938),
                new PlannedHeal(155.51, 3, 6, 5877, true, 1002938),
                new PlannedHeal(155.51, 6, 6, 1617, true, 1302),
                new PlannedHeal(155.60, 3, 3, 5870, true, 1002938),
                new PlannedHeal(155.60, 3, 5, 9581, true, 1002938),
                new PlannedHeal(155.64, 3, 2, 9556, true, 1002938),
                new PlannedHeal(155.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(155.95, 3, 4, 9188, true, 1002938),
                new PlannedHeal(156.00, 3, 0, 5848, true, 1002938),
                new PlannedHeal(156.04, 3, 7, 8858, true, 1002938),
                new PlannedHeal(156.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(156.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(156.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(157.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(157.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(157.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(157.74, 2, 2, 23738, false, 16534),
                new PlannedHeal(157.74, 2, 2, 13243, true, 1001219),
                new PlannedHeal(157.87, 2, 1, 23366, false, 16534),
                new PlannedHeal(157.87, 2, 1, 20997, true, 1001219),
                new PlannedHeal(157.91, 3, 0, 9838, true, 1002604),
                new PlannedHeal(158.00, 2, 3, 23484, false, 16534),
                new PlannedHeal(158.00, 2, 3, 12556, true, 1001219),
                new PlannedHeal(158.14, 2, 5, 23268, false, 16534),
                new PlannedHeal(158.14, 2, 5, 20842, true, 1001219),
                new PlannedHeal(158.27, 2, 6, 36354, false, 16534),
                new PlannedHeal(158.27, 2, 6, 19730, true, 1001219),
                new PlannedHeal(158.40, 2, 0, 23418, false, 16534),
                new PlannedHeal(158.40, 2, 0, 12317, true, 1001219),
                new PlannedHeal(158.54, 2, 7, 23352, false, 16534),
                new PlannedHeal(158.54, 2, 7, 13121, true, 1001219),
                new PlannedHeal(158.54, 3, 1, 8712, true, 1002938),
                new PlannedHeal(158.54, 3, 6, 6002, true, 1002938),
                new PlannedHeal(158.58, 3, 5, 5845, true, 1002938),
                new PlannedHeal(158.63, 3, 3, 5897, true, 1002938),
                new PlannedHeal(158.67, 2, 4, 22746, false, 16534),
                new PlannedHeal(158.67, 2, 4, 20387, true, 1001219),
                new PlannedHeal(158.67, 3, 2, 6008, true, 1002938),
                new PlannedHeal(158.94, 3, 4, 8951, true, 1002938),
                new PlannedHeal(159.03, 3, 0, 5730, true, 1002938),
                new PlannedHeal(159.08, 3, 7, 6006, true, 1002938),
                new PlannedHeal(159.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(160.41, 0, 0, 13238, false, 3632),
                new PlannedHeal(160.41, 3, 0, 15699, true, 1002604),
                new PlannedHeal(160.73, 5, 5, 1628, true, 1302),
                new PlannedHeal(161.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(161.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(162.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(162.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(162.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(162.91, 3, 0, 9814, true, 1002604),
                new PlannedHeal(163.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(163.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(164.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(164.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(165.10, 1, 1, 16625, false, 7384),
                new PlannedHeal(165.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(165.41, 3, 0, 9673, true, 1002604),
                new PlannedHeal(165.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(165.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(166.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(166.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(167.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(167.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(168.17, 3, 3, 5654, false, 37034),
                new PlannedHeal(168.31, 3, 1, 9197, false, 37034),
                new PlannedHeal(168.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(168.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(168.44, 3, 6, 5893, false, 37034),
                new PlannedHeal(168.57, 3, 4, 5825, false, 37034),
                new PlannedHeal(168.71, 3, 5, 5683, false, 37034),
                new PlannedHeal(168.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(168.84, 3, 2, 9078, false, 37034),
                new PlannedHeal(168.97, 3, 7, 5562, false, 37034),
                new PlannedHeal(169.11, 3, 0, 5661, false, 37034),
                new PlannedHeal(169.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(169.68, 5, 5, 1628, true, 1302),
                new PlannedHeal(170.53, 3, 0, 15241, true, 1002604),
                new PlannedHeal(170.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(170.76, 4, 4, 1634, true, 1302),
                new PlannedHeal(171.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(171.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(171.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(172.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(172.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(172.94, 3, 0, 10009, true, 1002604),
                new PlannedHeal(173.52, 1, 1, 11926, true, 1002676),
                new PlannedHeal(173.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(173.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(174.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(174.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(175.44, 3, 0, 15840, true, 1002604),
                new PlannedHeal(175.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(175.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(176.51, 1, 1, 19091, true, 1002676),
                new PlannedHeal(176.51, 6, 6, 1617, true, 1302),
                new PlannedHeal(176.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(177.39, 7, 7, 1466, true, 1302),
                new PlannedHeal(177.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(177.97, 3, 0, 16792, false, 24291, 14, -0.40),
                new PlannedHeal(178.33, 0, 0, 67268, false, 1000811, 14, -0.04),
                new PlannedHeal(178.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(178.64, 0, 0, 2362, true, 1302),
                new PlannedHeal(178.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(179.53, 1, 1, 20079, true, 1002676),
                new PlannedHeal(179.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(179.76, 4, 4, 1634, true, 1302),
                new PlannedHeal(180.25, 2, 0, 236295, false, 140, 14, 1.87),
                new PlannedHeal(180.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(180.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(180.65, 3, 0, 9929, true, 1002604),
                new PlannedHeal(180.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(181.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(181.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(182.52, 1, 1, 12654, true, 1002676),
                new PlannedHeal(182.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(182.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(182.83, 1, 1, 32002, false, 7384, 15, 0.93),
                new PlannedHeal(183.14, 3, 0, 9593, true, 1002604),
                new PlannedHeal(183.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(183.81, 2, 2, 36625, false, 16534, 15, 1.91),
                new PlannedHeal(184.08, 2, 3, 23443, false, 16534),
                new PlannedHeal(184.21, 2, 4, 36387, false, 16534),
                new PlannedHeal(184.34, 2, 5, 22515, false, 16534),
                new PlannedHeal(184.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(184.48, 2, 7, 22451, false, 16534),
                new PlannedHeal(184.61, 2, 6, 23532, false, 16534),
                new PlannedHeal(184.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(184.75, 2, 1, 25879, false, 16534),
                new PlannedHeal(185.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(185.90, 3, 3, 5598, false, 37034),
                new PlannedHeal(186.04, 3, 6, 8893, false, 37034),
                new PlannedHeal(186.17, 3, 4, 5598, false, 37034),
                new PlannedHeal(186.30, 3, 7, 5742, false, 37034),
                new PlannedHeal(186.44, 3, 0, 5596, false, 37034),
                new PlannedHeal(186.57, 3, 5, 5617, false, 37034),
                new PlannedHeal(186.70, 3, 1, 6729, false, 37034),
                new PlannedHeal(186.84, 3, 2, 9160, false, 37034),
                new PlannedHeal(187.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(187.68, 5, 5, 1628, true, 1302),
                new PlannedHeal(188.31, 2, 0, 6196, true, 1001911),
                new PlannedHeal(188.31, 2, 1, 7349, true, 1001911),
                new PlannedHeal(188.31, 2, 2, 6211, true, 1001911),
                new PlannedHeal(188.31, 2, 3, 10305, true, 1001911),
                new PlannedHeal(188.31, 2, 4, 6253, true, 1001911),
                new PlannedHeal(188.31, 2, 5, 10434, true, 1001911),
                new PlannedHeal(188.31, 2, 6, 6563, true, 1001911),
                new PlannedHeal(188.31, 2, 7, 6223, true, 1001911),
                new PlannedHeal(188.49, 3, 0, 10847, true, 1002604),
                new PlannedHeal(188.67, 2, 0, 6369, true, 1001911),
                new PlannedHeal(188.67, 2, 1, 7373, true, 1001911),
                new PlannedHeal(188.67, 2, 2, 6541, true, 1001911),
                new PlannedHeal(188.67, 2, 3, 6560, true, 1001911),
                new PlannedHeal(188.67, 2, 4, 9990, true, 1001911),
                new PlannedHeal(188.67, 2, 5, 6389, true, 1001911),
                new PlannedHeal(188.67, 2, 6, 10418, true, 1001911),
                new PlannedHeal(188.67, 2, 7, 6476, true, 1001911),
                new PlannedHeal(190.81, 0, 0, 14723, false, 3632, 16, -0.58),
                new PlannedHeal(191.30, 3, 0, 10609, true, 1002604),
                new PlannedHeal(191.52, 3, 1, 7344, true, 1002938),
                new PlannedHeal(191.52, 3, 6, 8668, true, 1002938),
                new PlannedHeal(191.52, 5, 1, 2411, true, 1002598),
                new PlannedHeal(191.52, 5, 6, 3366, true, 1002598),
                new PlannedHeal(191.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(191.56, 3, 5, 6333, true, 1002938),
                new PlannedHeal(191.56, 5, 5, 2460, true, 1002598),
                new PlannedHeal(191.61, 3, 3, 9178, true, 1002938),
                new PlannedHeal(191.61, 5, 3, 3565, true, 1002598),
                new PlannedHeal(191.65, 2, 0, 6212, true, 1001911),
                new PlannedHeal(191.65, 2, 1, 6187, true, 1001911),
                new PlannedHeal(191.65, 2, 2, 6281, true, 1001911),
                new PlannedHeal(191.65, 2, 3, 6398, true, 1001911),
                new PlannedHeal(191.65, 2, 4, 6565, true, 1001911),
                new PlannedHeal(191.65, 2, 5, 9968, true, 1001911),
                new PlannedHeal(191.65, 2, 6, 6315, true, 1001911),
                new PlannedHeal(191.65, 2, 7, 6244, true, 1001911),
                new PlannedHeal(191.65, 3, 2, 6263, true, 1002938),
                new PlannedHeal(191.65, 5, 2, 2433, true, 1002598),
                new PlannedHeal(191.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(191.96, 3, 4, 6255, true, 1002938),
                new PlannedHeal(191.96, 5, 4, 2429, true, 1002598),
                new PlannedHeal(192.01, 3, 0, 6170, true, 1002938),
                new PlannedHeal(192.01, 5, 0, 2396, true, 1002598),
                new PlannedHeal(192.05, 3, 7, 9154, true, 1002938),
                new PlannedHeal(192.05, 5, 7, 3556, true, 1002598),
                new PlannedHeal(192.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(192.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(193.35, 3, 0, 10419, true, 1002604),
                new PlannedHeal(193.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(193.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(194.50, 3, 1, 7407, true, 1002938),
                new PlannedHeal(194.50, 3, 6, 6227, true, 1002938),
                new PlannedHeal(194.50, 5, 1, 2432, true, 1002598),
                new PlannedHeal(194.50, 5, 6, 2418, true, 1002598),
                new PlannedHeal(194.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(194.60, 3, 3, 6439, true, 1002938),
                new PlannedHeal(194.60, 3, 5, 9011, true, 1002938),
                new PlannedHeal(194.60, 5, 3, 2501, true, 1002598),
                new PlannedHeal(194.60, 5, 5, 3500, true, 1002598),
                new PlannedHeal(194.64, 3, 2, 6011, true, 1002938),
                new PlannedHeal(194.64, 5, 2, 2335, true, 1002598),
                new PlannedHeal(194.64, 2, 0, 6320, true, 1001911),
                new PlannedHeal(194.64, 2, 1, 6264, true, 1001911),
                new PlannedHeal(194.64, 2, 2, 6492, true, 1001911),
                new PlannedHeal(194.64, 2, 3, 6238, true, 1001911),
                new PlannedHeal(194.64, 2, 4, 6536, true, 1001911),
                new PlannedHeal(194.64, 2, 5, 6356, true, 1001911),
                new PlannedHeal(194.64, 2, 6, 6360, true, 1001911),
                new PlannedHeal(194.64, 2, 7, 6528, true, 1001911),
                new PlannedHeal(194.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(194.95, 3, 4, 9060, true, 1002938),
                new PlannedHeal(194.95, 5, 4, 3519, true, 1002598),
                new PlannedHeal(194.99, 3, 0, 6427, true, 1002938),
                new PlannedHeal(194.99, 5, 0, 2496, true, 1002598),
                new PlannedHeal(195.04, 3, 7, 6252, true, 1002938),
                new PlannedHeal(195.04, 5, 7, 2428, true, 1002598),
                new PlannedHeal(195.31, 3, 0, 10855, true, 1002604),
                new PlannedHeal(195.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(195.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(196.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(196.64, 0, 0, 2362, true, 1302),
                new PlannedHeal(196.68, 2, 2, 40016, false, 3571, 17, 0.62),
                new PlannedHeal(196.68, 5, 5, 1628, true, 1302),
                new PlannedHeal(196.82, 2, 1, 39534, false, 3571, 17, 0.76),
                new PlannedHeal(196.95, 2, 6, 24702, false, 3571, 17, 0.89),
                new PlannedHeal(197.22, 2, 5, 24731, false, 3571, 17, 1.16),
                new PlannedHeal(197.35, 2, 4, 24834, false, 3571, 17, 1.29),
                new PlannedHeal(197.48, 2, 0, 25007, false, 3571, 17, 1.42),
                new PlannedHeal(197.53, 2, 1, 12515, true, 1003904),
                new PlannedHeal(197.53, 2, 6, 13123, true, 1003904),
                new PlannedHeal(197.53, 3, 1, 7139, true, 1002938),
                new PlannedHeal(197.53, 3, 6, 6327, true, 1002938),
                new PlannedHeal(197.53, 5, 1, 2344, true, 1002598),
                new PlannedHeal(197.53, 5, 6, 2458, true, 1002598),
                new PlannedHeal(197.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(197.57, 2, 5, 13007, true, 1003904),
                new PlannedHeal(197.57, 3, 5, 6273, true, 1002938),
                new PlannedHeal(197.57, 5, 5, 2436, true, 1002598),
                new PlannedHeal(197.62, 2, 3, 12525, true, 1003904),
                new PlannedHeal(197.62, 2, 7, 25800, false, 3571, 17, 1.56),
                new PlannedHeal(197.62, 3, 3, 6039, true, 1002938),
                new PlannedHeal(197.62, 5, 3, 2346, true, 1002598),
                new PlannedHeal(197.66, 0, 0, 24556, false, 3643, 17, 1.60),
                new PlannedHeal(197.66, 2, 0, 6209, true, 1001911),
                new PlannedHeal(197.66, 2, 1, 6386, true, 1001911),
                new PlannedHeal(197.66, 2, 2, 12682, true, 1003904),
                new PlannedHeal(197.66, 2, 2, 6259, true, 1001911),
                new PlannedHeal(197.66, 2, 3, 6234, true, 1001911),
                new PlannedHeal(197.66, 2, 4, 6293, true, 1001911),
                new PlannedHeal(197.66, 2, 5, 10069, true, 1001911),
                new PlannedHeal(197.66, 2, 6, 6251, true, 1001911),
                new PlannedHeal(197.66, 2, 7, 10268, true, 1001911),
                new PlannedHeal(197.66, 3, 2, 6115, true, 1002938),
                new PlannedHeal(197.66, 5, 2, 2375, true, 1002598),
                new PlannedHeal(197.75, 2, 3, 40164, false, 3571, 17, 1.69),
                new PlannedHeal(197.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(197.97, 2, 4, 15317, true, 1003904),
                new PlannedHeal(197.97, 3, 4, 7386, true, 1002938),
                new PlannedHeal(197.97, 5, 4, 2868, true, 1002598),
                new PlannedHeal(198.02, 2, 0, 12641, true, 1003904),
                new PlannedHeal(198.02, 3, 0, 6095, true, 1002938),
                new PlannedHeal(198.02, 5, 0, 2367, true, 1002598),
                new PlannedHeal(198.06, 2, 7, 12529, true, 1003904),
                new PlannedHeal(198.06, 3, 7, 6041, true, 1002938),
                new PlannedHeal(198.06, 5, 7, 2346, true, 1002598),
                new PlannedHeal(199.09, 3, 3, 6112, false, 37034, 18, -1.60),
                new PlannedHeal(199.22, 3, 0, 6310, false, 37034, 18, -1.47),
                new PlannedHeal(199.36, 3, 5, 6421, false, 37034, 18, -1.33),
                new PlannedHeal(199.49, 3, 7, 6114, false, 37034, 18, -1.20),
                new PlannedHeal(199.62, 3, 4, 6198, false, 37034, 18, -1.07),
                new PlannedHeal(199.76, 3, 1, 10104, false, 37034, 18, -0.93),
                new PlannedHeal(199.89, 3, 2, 6348, false, 37034, 18, -0.80),
                new PlannedHeal(200.03, 3, 6, 6455, false, 37034, 18, -0.67),
                new PlannedHeal(200.51, 2, 1, 17033, true, 1003904),
                new PlannedHeal(200.51, 2, 6, 12757, true, 1003904),
                new PlannedHeal(200.51, 3, 1, 9716, true, 1002938),
                new PlannedHeal(200.51, 3, 6, 6151, true, 1002938),
                new PlannedHeal(200.51, 5, 1, 3190, true, 1002598),
                new PlannedHeal(200.51, 5, 6, 2389, true, 1002598),
                new PlannedHeal(200.56, 2, 5, 14674, true, 1003904),
                new PlannedHeal(200.56, 3, 5, 7075, true, 1002938),
                new PlannedHeal(200.56, 5, 5, 2748, true, 1002598),
                new PlannedHeal(200.60, 2, 3, 13141, true, 1003904),
                new PlannedHeal(200.60, 3, 3, 6336, true, 1002938),
                new PlannedHeal(200.60, 5, 3, 2461, true, 1002598),
                new PlannedHeal(200.65, 2, 0, 6319, true, 1001911),
                new PlannedHeal(200.65, 2, 1, 6499, true, 1001911),
                new PlannedHeal(200.65, 2, 2, 14943, true, 1003904),
                new PlannedHeal(200.65, 2, 2, 6218, true, 1001911),
                new PlannedHeal(200.65, 2, 3, 6187, true, 1001911),
                new PlannedHeal(200.65, 2, 4, 6327, true, 1001911),
                new PlannedHeal(200.65, 2, 5, 10160, true, 1001911),
                new PlannedHeal(200.65, 2, 6, 10420, true, 1001911),
                new PlannedHeal(200.65, 2, 7, 6316, true, 1001911),
                new PlannedHeal(200.65, 3, 2, 7206, true, 1002938),
                new PlannedHeal(200.65, 5, 2, 2799, true, 1002598),
                new PlannedHeal(200.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(200.96, 2, 4, 12436, true, 1003904),
                new PlannedHeal(200.96, 3, 4, 5996, true, 1002938),
                new PlannedHeal(200.96, 5, 4, 2329, true, 1002598),
                new PlannedHeal(201.00, 2, 0, 12884, true, 1003904),
                new PlannedHeal(201.00, 3, 0, 6212, true, 1002938),
                new PlannedHeal(201.00, 5, 0, 2413, true, 1002598),
                new PlannedHeal(201.05, 2, 7, 17416, true, 1003904),
                new PlannedHeal(201.05, 3, 7, 8398, true, 1002938),
                new PlannedHeal(201.05, 5, 7, 3262, true, 1002598),
                new PlannedHeal(201.32, 4, 4, 10916, false, 1000116, 18, 0.62),
                new PlannedHeal(201.40, 7, 7, 1466, true, 1302),
                new PlannedHeal(201.45, 3, 0, 10582, true, 1002604),
                new PlannedHeal(201.49, 3, 3, 17409, true, 1002643),
                new PlannedHeal(201.63, 3, 7, 11150, true, 1002643),
                new PlannedHeal(201.76, 3, 4, 11351, true, 1002643),
                new PlannedHeal(201.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(201.89, 3, 6, 11268, true, 1002643),
                new PlannedHeal(202.03, 3, 1, 20454, true, 1002643),
                new PlannedHeal(202.16, 3, 0, 11666, true, 1002643),
                new PlannedHeal(202.29, 3, 2, 11596, true, 1002643),
                new PlannedHeal(202.34, 2, 2, 30258, false, 16534, 18, 1.65),
                new PlannedHeal(202.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(202.43, 3, 5, 11494, true, 1002643),
                new PlannedHeal(202.47, 2, 1, 48573, false, 16534, 18, 1.78),
                new PlannedHeal(202.60, 2, 4, 47201, false, 16534, 18, 1.91),
                new PlannedHeal(202.69, 5, 5, 1628, true, 1302),
                new PlannedHeal(202.74, 2, 6, 49956, false, 16534, 18, 2.05),
                new PlannedHeal(203.00, 2, 5, 30153, false, 16534),
                new PlannedHeal(203.27, 2, 3, 31189, false, 16534),
                new PlannedHeal(203.54, 2, 1, 13185, true, 1003904),
                new PlannedHeal(203.54, 2, 6, 12464, true, 1003904),
                new PlannedHeal(203.54, 3, 0, 10599, true, 1002604),
                new PlannedHeal(203.54, 3, 1, 7521, true, 1002938),
                new PlannedHeal(203.54, 3, 6, 6010, true, 1002938),
                new PlannedHeal(203.54, 5, 1, 2469, true, 1002598),
                new PlannedHeal(203.54, 5, 6, 2334, true, 1002598),
                new PlannedHeal(203.59, 2, 5, 14419, true, 1003904),
                new PlannedHeal(203.59, 3, 5, 6953, true, 1002938),
                new PlannedHeal(203.59, 5, 5, 2700, true, 1002598),
                new PlannedHeal(203.63, 2, 3, 12544, true, 1003904),
                new PlannedHeal(203.63, 3, 3, 6048, true, 1002938),
                new PlannedHeal(203.63, 5, 3, 2349, true, 1002598),
                new PlannedHeal(203.68, 2, 0, 6329, true, 1001911),
                new PlannedHeal(203.68, 2, 1, 6372, true, 1001911),
                new PlannedHeal(203.68, 2, 2, 13158, true, 1003904),
                new PlannedHeal(203.68, 2, 2, 6448, true, 1001911),
                new PlannedHeal(203.68, 2, 3, 6549, true, 1001911),
                new PlannedHeal(203.68, 2, 4, 6293, true, 1001911),
                new PlannedHeal(203.68, 2, 5, 6499, true, 1001911),
                new PlannedHeal(203.68, 2, 6, 10388, true, 1001911),
                new PlannedHeal(203.68, 2, 7, 6506, true, 1001911),
                new PlannedHeal(203.68, 3, 2, 6344, true, 1002938),
                new PlannedHeal(203.68, 5, 2, 2464, true, 1002598),
                new PlannedHeal(203.99, 2, 4, 17543, true, 1003904),
                new PlannedHeal(203.99, 3, 4, 8459, true, 1002938),
                new PlannedHeal(203.99, 5, 4, 3285, true, 1002598),
                new PlannedHeal(204.03, 2, 0, 14589, true, 1003904),
                new PlannedHeal(204.03, 3, 0, 7035, true, 1002938),
                new PlannedHeal(204.03, 5, 0, 2732, true, 1002598),
                new PlannedHeal(204.08, 2, 7, 16964, true, 1003904),
                new PlannedHeal(204.08, 3, 7, 8180, true, 1002938),
                new PlannedHeal(204.08, 5, 7, 3177, true, 1002598),
                new PlannedHeal(205.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(205.64, 0, 0, 2362, true, 1302),
                new PlannedHeal(205.68, 5, 5, 1628, true, 1302),
                new PlannedHeal(206.53, 2, 1, 13103, true, 1003904),
                new PlannedHeal(206.53, 2, 6, 13310, true, 1003904),
                new PlannedHeal(206.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(206.57, 2, 5, 13062, true, 1003904),
                new PlannedHeal(206.62, 2, 3, 12412, true, 1003904),
                new PlannedHeal(206.66, 2, 0, 6491, true, 1001911),
                new PlannedHeal(206.66, 2, 1, 6186, true, 1001911),
                new PlannedHeal(206.66, 2, 2, 12921, true, 1003904),
                new PlannedHeal(206.66, 2, 2, 6268, true, 1001911),
                new PlannedHeal(206.66, 2, 3, 6495, true, 1001911),
                new PlannedHeal(206.66, 2, 4, 6393, true, 1001911),
                new PlannedHeal(206.66, 2, 5, 6266, true, 1001911),
                new PlannedHeal(206.66, 2, 6, 6397, true, 1001911),
                new PlannedHeal(206.66, 2, 7, 6231, true, 1001911),
                new PlannedHeal(206.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(206.88, 3, 3, 6193, false, 37034, 19, 1.60),
                new PlannedHeal(206.97, 2, 4, 13032, true, 1003904),
                new PlannedHeal(207.02, 2, 0, 13225, true, 1003904),
                new PlannedHeal(207.02, 3, 5, 6351, false, 37034, 19, 1.74),
                new PlannedHeal(207.06, 2, 7, 12420, true, 1003904),
                new PlannedHeal(207.15, 3, 0, 6211, false, 37034, 19, 1.87),
                new PlannedHeal(207.29, 3, 6, 6120, false, 37034, 19, 2.01),
                new PlannedHeal(207.42, 3, 1, 6138, false, 37034),
                new PlannedHeal(207.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(207.55, 3, 7, 10082, false, 37034),
                new PlannedHeal(207.69, 3, 4, 6314, false, 37034),
                new PlannedHeal(207.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(207.82, 3, 2, 10307, false, 37034),
                new PlannedHeal(207.87, 1, 1, 19065, false, 7384),
                new PlannedHeal(208.44, 0, 0, 14710, false, 3632),
                new PlannedHeal(208.44, 3, 3, 1436, true, 1302),
                new PlannedHeal(208.62, 0, 0, 2362, true, 1302),
                new PlannedHeal(208.71, 5, 5, 1628, true, 1302),
                new PlannedHeal(209.07, 3, 0, 16654, true, 1002604),
                new PlannedHeal(209.52, 2, 1, 12867, true, 1003904),
                new PlannedHeal(209.52, 2, 6, 12167, true, 1003904),
                new PlannedHeal(209.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(209.56, 2, 5, 21326, true, 1003904),
                new PlannedHeal(209.61, 2, 3, 21188, true, 1003904),
                new PlannedHeal(209.65, 2, 0, 10206, true, 1001911),
                new PlannedHeal(209.65, 2, 1, 9899, true, 1001911),
                new PlannedHeal(209.65, 2, 2, 13217, true, 1003904),
                new PlannedHeal(209.65, 2, 2, 6561, true, 1001911),
                new PlannedHeal(209.65, 2, 3, 6274, true, 1001911),
                new PlannedHeal(209.65, 2, 4, 6376, true, 1001911),
                new PlannedHeal(209.65, 2, 5, 6562, true, 1001911),
                new PlannedHeal(209.65, 2, 6, 6426, true, 1001911),
                new PlannedHeal(209.65, 2, 7, 10481, true, 1001911),
                new PlannedHeal(209.78, 3, 3, 40205, false, 24299),
                new PlannedHeal(209.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(209.92, 3, 5, 25940, false, 24299),
                new PlannedHeal(209.96, 2, 4, 12719, true, 1003904),
                new PlannedHeal(210.01, 2, 0, 19740, true, 1003904),
                new PlannedHeal(210.05, 2, 7, 12363, true, 1003904),
                new PlannedHeal(210.05, 3, 6, 39684, false, 24299),
                new PlannedHeal(210.32, 3, 4, 25712, false, 24299),
                new PlannedHeal(210.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(210.59, 3, 7, 24519, false, 24299),
                new PlannedHeal(210.72, 3, 2, 24631, false, 24299),
                new PlannedHeal(211.52, 3, 0, 17266, true, 1002604),
                new PlannedHeal(212.14, 3, 3, 19399, false, 24310),
                new PlannedHeal(212.28, 3, 5, 19237, false, 24310),
                new PlannedHeal(212.41, 3, 6, 29562, false, 24310),
                new PlannedHeal(212.55, 3, 0, 18679, false, 24310),
                new PlannedHeal(212.68, 3, 4, 18790, false, 24310),
                new PlannedHeal(212.82, 3, 7, 29294, false, 24310),
                new PlannedHeal(212.95, 3, 1, 29858, false, 24310),
                new PlannedHeal(213.08, 3, 2, 19058, false, 24310),
                new PlannedHeal(214.02, 3, 0, 10760, true, 1002604),
                new PlannedHeal(216.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(216.42, 7, 7, 1466, true, 1302),
                new PlannedHeal(216.51, 3, 0, 9670, true, 1002604),
                new PlannedHeal(216.83, 2, 2, 1451, true, 1302),
                new PlannedHeal(217.45, 3, 3, 1436, true, 1302),
                new PlannedHeal(217.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(217.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(218.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(218.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(219.01, 3, 0, 9880, true, 1002604),
                new PlannedHeal(219.01, 3, 0, 8406, true, 1003899),
                new PlannedHeal(219.01, 3, 2, 8836, true, 1003899),
                new PlannedHeal(219.01, 3, 3, 8844, true, 1003899),
                new PlannedHeal(219.01, 3, 5, 8596, true, 1003899),
                new PlannedHeal(219.01, 3, 6, 8828, true, 1003899),
                new PlannedHeal(219.01, 3, 7, 8430, true, 1003899),
                new PlannedHeal(219.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(219.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(219.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(220.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(220.65, 0, 0, 2362, true, 1302),
                new PlannedHeal(220.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(221.50, 3, 1, 11794, true, 1002620),
                new PlannedHeal(221.50, 3, 6, 11726, true, 1002620),
                new PlannedHeal(221.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(221.59, 3, 5, 7699, true, 1002620),
                new PlannedHeal(221.63, 3, 3, 7568, true, 1002620),
                new PlannedHeal(221.68, 3, 0, 10503, true, 1002604),
                new PlannedHeal(221.68, 3, 0, 14842, true, 1003899),
                new PlannedHeal(221.68, 3, 1, 9238, true, 1003899),
                new PlannedHeal(221.68, 3, 2, 11546, true, 1002620),
                new PlannedHeal(221.68, 3, 2, 15082, true, 1003899),
                new PlannedHeal(221.68, 3, 3, 9262, true, 1003899),
                new PlannedHeal(221.68, 3, 4, 9410, true, 1003899),
                new PlannedHeal(221.68, 3, 5, 14975, true, 1003899),
                new PlannedHeal(221.68, 3, 6, 9599, true, 1003899),
                new PlannedHeal(221.68, 3, 7, 15439, true, 1003899),
                new PlannedHeal(221.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(221.94, 3, 4, 7564, true, 1002620),
                new PlannedHeal(222.04, 3, 0, 7156, true, 1002620),
                new PlannedHeal(222.08, 3, 7, 7289, true, 1002620),
                new PlannedHeal(222.43, 1, 1, 2331, true, 1302),
                new PlannedHeal(222.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(222.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(223.41, 3, 3, 1436, true, 1302),
                new PlannedHeal(223.46, 0, 0, 23369, false, 3632),
                new PlannedHeal(223.64, 0, 0, 2362, true, 1302),
                new PlannedHeal(223.72, 5, 5, 1628, true, 1302),
                new PlannedHeal(224.17, 3, 0, 35222, false, 24291),
                new PlannedHeal(224.17, 3, 0, 9698, true, 1003899),
                new PlannedHeal(224.17, 3, 1, 9406, true, 1003899),
                new PlannedHeal(224.17, 3, 2, 9411, true, 1003899),
                new PlannedHeal(224.17, 3, 3, 9335, true, 1003899),
                new PlannedHeal(224.17, 3, 4, 9572, true, 1003899),
                new PlannedHeal(224.17, 3, 5, 15232, true, 1003899),
                new PlannedHeal(224.17, 3, 6, 9411, true, 1003899),
                new PlannedHeal(224.17, 3, 7, 9301, true, 1003899),
                new PlannedHeal(224.53, 3, 1, 7147, true, 1002620),
                new PlannedHeal(224.53, 3, 6, 7732, true, 1002620),
                new PlannedHeal(224.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(224.57, 3, 5, 7797, true, 1002620),
                new PlannedHeal(224.62, 3, 3, 7335, true, 1002620),
                new PlannedHeal(224.66, 3, 2, 11415, true, 1002620),
                new PlannedHeal(224.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(224.97, 3, 4, 7211, true, 1002620),
                new PlannedHeal(225.02, 3, 0, 7522, true, 1002620),
                new PlannedHeal(225.06, 3, 7, 7259, true, 1002620),
                new PlannedHeal(225.42, 1, 1, 2331, true, 1302),
                new PlannedHeal(225.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(226.66, 3, 0, 9236, true, 1003899),
                new PlannedHeal(226.66, 3, 1, 22638, false, 24291),
                new PlannedHeal(226.66, 3, 1, 9627, true, 1003899),
                new PlannedHeal(226.66, 3, 2, 9168, true, 1003899),
                new PlannedHeal(226.66, 3, 3, 9531, true, 1003899),
                new PlannedHeal(226.66, 3, 4, 9460, true, 1003899),
                new PlannedHeal(226.66, 3, 5, 9170, true, 1003899),
                new PlannedHeal(226.66, 3, 6, 9282, true, 1003899),
                new PlannedHeal(226.66, 3, 7, 9205, true, 1003899),
                new PlannedHeal(227.33, 3, 1, 44412, false, 24303),
                new PlannedHeal(227.51, 3, 1, 7135, true, 1002620),
                new PlannedHeal(227.51, 3, 6, 7185, true, 1002620),
                new PlannedHeal(227.55, 3, 5, 11356, true, 1002620),
                new PlannedHeal(227.60, 3, 3, 7615, true, 1002620),
                new PlannedHeal(227.64, 3, 2, 7815, true, 1002620),
                new PlannedHeal(227.78, 4, 4, 1634, true, 1302),
                new PlannedHeal(227.95, 3, 4, 7354, true, 1002620),
                new PlannedHeal(228.00, 3, 0, 7307, true, 1002620),
                new PlannedHeal(228.04, 3, 7, 7152, true, 1002620),
                new PlannedHeal(228.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(229.25, 3, 0, 17245, true, 1002604),
                new PlannedHeal(229.25, 3, 0, 9633, true, 1003899),
                new PlannedHeal(229.25, 3, 1, 9164, true, 1003899),
                new PlannedHeal(229.25, 3, 2, 9347, true, 1003899),
                new PlannedHeal(229.25, 3, 3, 9176, true, 1003899),
                new PlannedHeal(229.25, 3, 4, 9538, true, 1003899),
                new PlannedHeal(229.25, 3, 5, 9321, true, 1003899),
                new PlannedHeal(229.25, 3, 6, 9440, true, 1003899),
                new PlannedHeal(229.25, 3, 7, 9413, true, 1003899),
                new PlannedHeal(230.45, 2, 1, 39857, false, 16534),
                new PlannedHeal(230.54, 3, 1, 7111, true, 1002620),
                new PlannedHeal(230.54, 3, 6, 11490, true, 1002620),
                new PlannedHeal(230.58, 3, 5, 7417, true, 1002620),
                new PlannedHeal(230.63, 3, 3, 11598, true, 1002620),
                new PlannedHeal(230.67, 3, 2, 7500, true, 1002620),
                new PlannedHeal(230.98, 3, 4, 7270, true, 1002620),
                new PlannedHeal(231.03, 3, 0, 7237, true, 1002620),
                new PlannedHeal(231.07, 3, 7, 7383, true, 1002620),
                new PlannedHeal(231.88, 3, 0, 16868, true, 1002604),
                new PlannedHeal(231.88, 3, 0, 9524, true, 1003899),
                new PlannedHeal(231.88, 3, 1, 9592, true, 1003899),
                new PlannedHeal(231.88, 3, 2, 9352, true, 1003899),
                new PlannedHeal(231.88, 3, 3, 9452, true, 1003899),
                new PlannedHeal(231.88, 3, 4, 9463, true, 1003899),
                new PlannedHeal(231.88, 3, 5, 15463, true, 1003899),
                new PlannedHeal(231.88, 3, 6, 15089, true, 1003899),
                new PlannedHeal(231.88, 3, 7, 15094, true, 1003899),
                new PlannedHeal(233.43, 3, 0, 10627, true, 1002604),
                new PlannedHeal(233.43, 3, 0, 9687, true, 1003899),
                new PlannedHeal(233.43, 3, 1, 9366, true, 1003899),
                new PlannedHeal(233.43, 3, 2, 15072, true, 1003899),
                new PlannedHeal(233.43, 3, 3, 9480, true, 1003899),
                new PlannedHeal(233.43, 3, 4, 9367, true, 1003899),
                new PlannedHeal(233.43, 3, 5, 9449, true, 1003899),
                new PlannedHeal(233.43, 3, 6, 15043, true, 1003899),
                new PlannedHeal(233.43, 3, 7, 9485, true, 1003899),
                new PlannedHeal(233.52, 3, 1, 7086, true, 1002620),
                new PlannedHeal(233.52, 3, 6, 11303, true, 1002620),
                new PlannedHeal(233.57, 3, 5, 7802, true, 1002620),
                new PlannedHeal(233.61, 3, 3, 7125, true, 1002620),
                new PlannedHeal(233.65, 3, 2, 7746, true, 1002620),
                new PlannedHeal(233.97, 3, 4, 7798, true, 1002620),
                new PlannedHeal(234.01, 3, 0, 7342, true, 1002620),
                new PlannedHeal(234.06, 3, 7, 7573, true, 1002620),
                new PlannedHeal(234.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(236.50, 3, 0, 15535, true, 1002604),
                new PlannedHeal(236.50, 3, 0, 8414, true, 1003899),
                new PlannedHeal(236.50, 3, 1, 13377, true, 1003899),
                new PlannedHeal(236.50, 3, 2, 8442, true, 1003899),
                new PlannedHeal(236.50, 3, 3, 8642, true, 1003899),
                new PlannedHeal(236.50, 3, 4, 8767, true, 1003899),
                new PlannedHeal(236.50, 3, 5, 8622, true, 1003899),
                new PlannedHeal(236.50, 3, 6, 8524, true, 1003899),
                new PlannedHeal(236.50, 3, 7, 8795, true, 1003899),
                new PlannedHeal(237.40, 1, 1, 2331, true, 1302),
                new PlannedHeal(237.80, 2, 5, 23024, false, 16534),
                new PlannedHeal(238.20, 2, 1, 22967, false, 16534),
                new PlannedHeal(239.71, 3, 3, 9290, false, 37034),
                new PlannedHeal(239.84, 3, 6, 5766, false, 37034),
                new PlannedHeal(239.98, 3, 1, 5685, false, 37034),
                new PlannedHeal(239.98, 3, 0, 29316, true, 1002642),
                new PlannedHeal(240.11, 3, 7, 5787, false, 37034),
                new PlannedHeal(240.24, 3, 5, 5623, false, 37034),
                new PlannedHeal(240.38, 3, 0, 5847, false, 37034),
                new PlannedHeal(240.51, 3, 2, 5562, false, 37034),
                new PlannedHeal(240.60, 1, 1, 16586, false, 3540),
                new PlannedHeal(240.65, 3, 4, 5851, false, 37034),
                new PlannedHeal(240.73, 1, 6, 17379, false, 3540),
                new PlannedHeal(240.87, 1, 3, 17571, false, 3540, 21, -1.87),
                new PlannedHeal(241.00, 1, 7, 17419, false, 3540, 21, -1.74),
                new PlannedHeal(241.14, 1, 5, 27429, false, 3540, 21, -1.60),
                new PlannedHeal(241.27, 1, 4, 17380, false, 3540, 21, -1.47),
                new PlannedHeal(241.40, 1, 0, 17066, false, 3540, 21, -1.34),
                new PlannedHeal(241.54, 1, 2, 16990, false, 3540, 21, -1.20),
                new PlannedHeal(241.72, 3, 0, 9817, true, 1002604),
                new PlannedHeal(242.52, 3, 1, 5622, true, 1002938),
                new PlannedHeal(242.52, 3, 6, 5737, true, 1002938),
                new PlannedHeal(242.56, 3, 5, 9309, true, 1002938),
                new PlannedHeal(242.61, 3, 3, 5770, true, 1002938),
                new PlannedHeal(242.65, 3, 2, 8736, true, 1002938),
                new PlannedHeal(242.96, 3, 4, 5584, true, 1002938),
                new PlannedHeal(242.96, 5, 4, 2377, true, 1002598),
                new PlannedHeal(243.01, 3, 0, 5558, true, 1002938),
                new PlannedHeal(243.01, 5, 0, 2365, true, 1002598),
                new PlannedHeal(243.05, 3, 7, 5429, true, 1002938),
                new PlannedHeal(243.05, 5, 7, 2311, true, 1002598),
                new PlannedHeal(243.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(243.41, 7, 7, 1466, true, 1302),
                new PlannedHeal(243.85, 2, 2, 1451, true, 1302),
                new PlannedHeal(244.21, 3, 0, 9518, true, 1002604),
                new PlannedHeal(244.43, 3, 3, 1436, true, 1302),
                new PlannedHeal(244.56, 3, 3, 23136, false, 24299, 21, 1.82),
                new PlannedHeal(244.70, 3, 1, 22712, false, 24299, 21, 1.96),
                new PlannedHeal(244.70, 5, 5, 1628, true, 1302),
                new PlannedHeal(244.83, 3, 7, 36541, false, 24299, 21, 2.09),
                new PlannedHeal(244.96, 3, 4, 22891, false, 24299),
                new PlannedHeal(245.23, 3, 6, 22877, false, 24299),
                new PlannedHeal(245.37, 3, 2, 22653, false, 24299),
                new PlannedHeal(245.50, 3, 1, 5605, true, 1002938),
                new PlannedHeal(245.50, 3, 5, 23579, false, 24299),
                new PlannedHeal(245.50, 3, 6, 8320, true, 1002938),
                new PlannedHeal(245.50, 5, 1, 2385, true, 1002598),
                new PlannedHeal(245.50, 5, 6, 3540, true, 1002598),
                new PlannedHeal(245.50, 6, 6, 1617, true, 1302),
                new PlannedHeal(245.59, 3, 5, 7895, true, 1002938),
                new PlannedHeal(245.59, 5, 5, 3360, true, 1002598),
                new PlannedHeal(245.63, 3, 3, 5507, true, 1002938),
                new PlannedHeal(245.63, 5, 3, 2344, true, 1002598),
                new PlannedHeal(245.68, 3, 2, 5481, true, 1002938),
                new PlannedHeal(245.68, 5, 2, 2332, true, 1002598),
                new PlannedHeal(245.77, 4, 4, 1634, true, 1302),
                new PlannedHeal(245.94, 3, 4, 5647, true, 1002938),
                new PlannedHeal(245.94, 5, 4, 2403, true, 1002598),
                new PlannedHeal(246.03, 3, 0, 5537, true, 1002938),
                new PlannedHeal(246.03, 5, 0, 2356, true, 1002598),
                new PlannedHeal(246.08, 3, 7, 5910, true, 1002938),
                new PlannedHeal(246.08, 5, 7, 2515, true, 1002598),
                new PlannedHeal(246.43, 1, 1, 350, true, 1302),
                new PlannedHeal(246.43, 7, 7, 1466, true, 1302),
                new PlannedHeal(246.84, 2, 2, 1451, true, 1302),
                new PlannedHeal(247.15, 3, 0, 9505, true, 1002604),
                new PlannedHeal(247.42, 3, 3, 1436, true, 1302),
                new PlannedHeal(247.64, 0, 0, 2362, true, 1302),
                new PlannedHeal(247.68, 5, 5, 1628, true, 1302),
                new PlannedHeal(248.09, 2, 2, 23287, false, 3571),
                new PlannedHeal(248.35, 2, 0, 22508, false, 3571),
                new PlannedHeal(248.49, 2, 6, 22814, false, 3571),
                new PlannedHeal(248.53, 3, 1, 5669, true, 1002938),
                new PlannedHeal(248.53, 3, 6, 8146, true, 1002938),
                new PlannedHeal(248.53, 5, 1, 2413, true, 1002598),
                new PlannedHeal(248.53, 5, 6, 3466, true, 1002598),
                new PlannedHeal(248.53, 6, 6, 1617, true, 1302),
                new PlannedHeal(248.58, 3, 5, 5838, true, 1002938),
                new PlannedHeal(248.58, 5, 5, 2485, true, 1002598),
                new PlannedHeal(248.62, 2, 1, 36573, false, 3571),
                new PlannedHeal(248.62, 3, 3, 5422, true, 1002938),
                new PlannedHeal(248.62, 5, 3, 2308, true, 1002598),
                new PlannedHeal(248.66, 0, 0, 23022, false, 3632),
                new PlannedHeal(248.66, 3, 2, 5640, true, 1002938),
                new PlannedHeal(248.66, 5, 2, 2400, true, 1002598),
                new PlannedHeal(248.75, 2, 5, 22889, false, 3571),
                new PlannedHeal(248.75, 4, 4, 1634, true, 1302),
                new PlannedHeal(248.89, 2, 4, 22423, false, 3571),
                new PlannedHeal(248.98, 3, 4, 5646, true, 1002938),
                new PlannedHeal(248.98, 5, 4, 2403, true, 1002598),
                new PlannedHeal(249.02, 2, 3, 22936, false, 3571),
                new PlannedHeal(249.02, 3, 0, 5810, true, 1002938),
                new PlannedHeal(249.02, 5, 0, 2473, true, 1002598),
                new PlannedHeal(249.07, 3, 7, 5637, true, 1002938),
                new PlannedHeal(249.07, 5, 7, 2399, true, 1002598),
                new PlannedHeal(249.15, 2, 7, 23142, false, 3571),
                new PlannedHeal(249.42, 1, 1, 950, true, 1302),
                new PlannedHeal(249.78, 3, 0, 10994, true, 1002604),
                new PlannedHeal(249.82, 2, 2, 1451, true, 1302),
                new PlannedHeal(250.63, 0, 0, 2362, true, 1302),
                new PlannedHeal(251.52, 3, 1, 5584, true, 1002938),
                new PlannedHeal(251.52, 3, 6, 5707, true, 1002938),
                new PlannedHeal(251.52, 5, 1, 2377, true, 1002598),
                new PlannedHeal(251.52, 5, 6, 2428, true, 1002598),
                new PlannedHeal(251.52, 6, 6, 1617, true, 1302),
                new PlannedHeal(251.56, 3, 5, 5523, true, 1002938),
                new PlannedHeal(251.56, 5, 5, 2350, true, 1002598),
                new PlannedHeal(251.61, 3, 3, 7856, true, 1002938),
                new PlannedHeal(251.61, 5, 3, 3343, true, 1002598),
                new PlannedHeal(251.65, 3, 2, 5612, true, 1002938),
                new PlannedHeal(251.65, 5, 2, 2388, true, 1002598),
                new PlannedHeal(251.79, 4, 4, 1634, true, 1302),
                new PlannedHeal(251.96, 3, 4, 5819, true, 1002938),
                new PlannedHeal(251.96, 5, 4, 2477, true, 1002598),
                new PlannedHeal(252.01, 3, 0, 5721, true, 1002938),
                new PlannedHeal(252.01, 5, 0, 2434, true, 1002598),
                new PlannedHeal(252.05, 3, 7, 5474, true, 1002938),
                new PlannedHeal(252.05, 5, 7, 2329, true, 1002598),
                new PlannedHeal(252.28, 3, 0, 10614, true, 1002604),
                new PlannedHeal(252.32, 4, 4, 12750, false, 1000116),
                new PlannedHeal(252.41, 1, 1, 2331, true, 1302),
                new PlannedHeal(252.81, 2, 2, 1451, true, 1302),
                new PlannedHeal(253.08, 1, 1, 16620, false, 16459),
                new PlannedHeal(253.66, 0, 0, 2362, true, 1302),
                new PlannedHeal(254.50, 3, 1, 5611, true, 1002938),
                new PlannedHeal(254.50, 3, 6, 7941, true, 1002938),
                new PlannedHeal(254.50, 5, 1, 2388, true, 1002598),
                new PlannedHeal(254.50, 5, 6, 3380, true, 1002598),
                new PlannedHeal(254.59, 3, 5, 5764, true, 1002938),
                new PlannedHeal(254.59, 5, 5, 2453, true, 1002598),
                new PlannedHeal(254.64, 3, 3, 5902, true, 1002938),
                new PlannedHeal(254.64, 5, 3, 2512, true, 1002598),
                new PlannedHeal(254.68, 3, 2, 8125, true, 1002938),
                new PlannedHeal(254.68, 5, 2, 3457, true, 1002598),
                new PlannedHeal(254.77, 3, 0, 11052, true, 1002604),
                new PlannedHeal(254.95, 3, 4, 5871, true, 1002938),
                new PlannedHeal(254.95, 5, 4, 2499, true, 1002598),
                new PlannedHeal(254.99, 3, 0, 5510, true, 1002938),
                new PlannedHeal(254.99, 5, 0, 2345, true, 1002598),
                new PlannedHeal(255.04, 3, 7, 5620, true, 1002938),
                new PlannedHeal(255.04, 5, 7, 2392, true, 1002598),
                new PlannedHeal(255.39, 1, 1, 2331, true, 1302),
                new PlannedHeal(255.57, 1, 1, 16965, false, 25748),
                new PlannedHeal(256.29, 3, 0, 17469, true, 1002604),
                new PlannedHeal(257.54, 5, 1, 2466, true, 1002598),
                new PlannedHeal(257.54, 5, 6, 2478, true, 1002598),
                new PlannedHeal(257.58, 5, 5, 2343, true, 1002598),
                new PlannedHeal(257.62, 5, 3, 2375, true, 1002598),
                new PlannedHeal(257.67, 5, 2, 2329, true, 1002598),
                new PlannedHeal(258.47, 0, 0, 24478, false, 3643),
                new PlannedHeal(259.81, 3, 0, 10927, true, 1002604),
                new PlannedHeal(262.26, 3, 0, 16953, true, 1002604),
            });

        /// <summary>參考那一場兩次連鎖爆印銘刻命中的時間（P1 時間）。</summary>
        internal static readonly double[] BusterHitAt = { 24.47, 130.47 };
        /// <summary>那兩次被打的位置。</summary>
        internal static readonly int[] BusterTarget = { 0, 1 };

        /// <summary>光焰圓光的出血在紀錄裡的編號（0xF4DC7）。</summary>
        internal const uint BleedAbility = 1002951;
        /// <summary>
        /// 光焰圓光命中後出血每一跳的秒數（9 場、144 組裡最常見的 5 跳，中位數）〔FF Logs〕。
        /// 紀錄裡出血每一跳的倍率等於光焰圓光那一下的倍率：出血的減傷在光焰圓光命中時就決定了，之後開的減傷不影響。
        /// </summary>
        internal static readonly double[] BleedOffsets = { 1.60, 4.59, 7.57, 10.60, 13.59 };

        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 9 場（全場）平均，樣本少於 3 次或平均少於 100 的不收。</summary>
        internal static readonly Dictionary<uint, Dictionary<uint, double>> PlayerHeal = new Dictionary<uint, Dictionary<uint, double>>
        {
            // 騎士
            [19] = new Dictionary<uint, double> { [3540] = 20417, [3541] = 51786, [7384] = 20449, [16459] = 21582, [25748] = 22201, [25749] = 22453, [25750] = 21070, [1002676] = 14052 },
            // 武僧
            [20] = new Dictionary<uint, double> { [7541] = 38647, [36944] = 23190, [1000084] = 4661, [1001180] = 5343 },
            // 戰士
            [21] = new Dictionary<uint, double> { [40] = 55252, [42] = 13356, [3552] = 76421, [7388] = 15906, [1001857] = 24745, [1001858] = 26918, [1002108] = 5483, [1002678] = 24093, [1002681] = 11295, [1003900] = 19914 },
            // 龍騎
            [22] = new Dictionary<uint, double> { [7541] = 35533, [1000084] = 5630, [1000116] = 13090 },
            // 吟遊詩人
            [23] = new Dictionary<uint, double> { [7541] = 49894 },
            // 白魔
            [24] = new Dictionary<uint, double> { [124] = 27149, [131] = 36117, [140] = 213864, [3570] = 50183, [3571] = 29243, [16534] = 28863, [37010] = 18047, [1000158] = 16976, [1001219] = 14656, [1001911] = 7616, [1003880] = 12813, [1003904] = 14331 },
            // 召喚
            [27] = new Dictionary<uint, double> { [25830] = 19694, [36997] = 25933, [1002705] = 10832 },
            // 學者
            [28] = new Dictionary<uint, double> { [167] = 3814, [185] = 31301, [3583] = 29102, [25867] = 15587, [37013] = 14116, [37015] = 26474, [37016] = 16359, [1001220] = 54973, [1001944] = 7005, [1003885] = 6985 },
            // 機工
            [31] = new Dictionary<uint, double> { [7541] = 39876 },
            // 暗騎
            [32] = new Dictionary<uint, double> { [3632] = 16138, [3643] = 27081, [1000811] = 61384, [1003902] = 69728 },
            // 占星
            [33] = new Dictionary<uint, double> { [3595] = 17819, [3600] = 27767, [3614] = 48711, [7445] = 27486, [16553] = 13920, [16556] = 14009, [16558] = 25481, [37030] = 18379, [1000835] = 17842, [1000956] = 6303, [1001879] = 7127, [1001890] = 13926, [1001891] = 28230, [1002717] = 36828, [1002718] = 72249, [1003891] = 15052, [1003894] = 13170 },
            // 武士
            [34] = new Dictionary<uint, double> { [1000084] = 5574, [1003854] = 10357 },
            // 絕槍
            [37] = new Dictionary<uint, double> { [16139] = 9879, [36935] = 46222, [1001835] = 15606, [1002685] = 49335 },
            // 舞者
            [38] = new Dictionary<uint, double> { [7541] = 38751, [16015] = 15093, [1002695] = 5245 },
            // 奪魂
            [39] = new Dictionary<uint, double> { [1002598] = 2620 },
            // 賢者
            [40] = new Dictionary<uint, double> { [24286] = 20017, [24291] = 24752, [24296] = 39127, [24299] = 28504, [24301] = 19873, [24303] = 42419, [24310] = 21799, [27524] = 41337, [37034] = 7064, [1002604] = 12418, [1002620] = 8959, [1002642] = 29233, [1002643] = 16343, [1002938] = 6787, [1003899] = 10495 },
            // 毒蛇
            [41] = new Dictionary<uint, double> { [1000084] = 4278 },
            // 繪靈
            [42] = new Dictionary<uint, double> { [34682] = 21045 },
        };
    }
}
