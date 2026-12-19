// 這個檔案由 tools/fflogs/gen_tea_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-19，絕亞首領傷害 P1），請不要手動修改數值。
// 來源〔FF Logs〕：招式傷害、護盾量、練習者的治療量取 15 場 7.3 絕亞通關紀錄；五組假隊友配置（A～E）的職業、血量上限與計畫各取其中一場。
// 減傷表的原始值寫在產生器裡〔攻略〕（等級 80 的技能說明），執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。
// 驗證：減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例，P1 98.9%（1597／1615）；P1A 98.8%（1476／1494）、P1B 100.0%（121／121）。
// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
// 時間：P1A 以開怪起算（各場用第一次流體擺動對齊模擬的 11.25 秒〔推論〕），P1B 以限制器減檔起算（紀錄＝正義飛踢 − 28.09 秒）。
// 紀錄裡活水倒得比模擬慢的場次，P1A 在模擬的限制器減檔（68.69 秒）之後還有項目；照紀錄的時間保留，執行時到限制器減檔就停止 P1A，不會放。
using System.Collections.Generic;
using Simulant.Content.U7a.Data;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U5a.Data
{
    /// <summary>絕亞 P1 的首領傷害資料（繁中服分支新增）。型別見 TeaIncomingTypes.cs 與 U7a 的 FruIncomingTypes.cs。</summary>
    internal static class TeaIncomingData
    {
        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>
        internal const uint RegenerationAbility = 1302;

        /// <summary>
        /// P1 每一招：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克，15 場），物理或魔法（FF Logs 技能類型，用 multiplier 核對）。
        /// 不收慢場才有的招式（萬變水波第二輪 18469、濺開 18866、排水 18471、還原複雜度 18464）與 0 傷害（無敵、迴避）。
        /// IgnoresBossMitigation：紀錄裡首領身上的雪仇、牽制、昏亂不會減輕這一招〔FF Logs〕。
        /// </summary>
        internal static readonly Dictionary<uint, IncomingAbility> Abilities = new Dictionary<uint, IncomingAbility>
        {
            [18462] = new IncomingAbility(0.1390, 0.0577, DamageKind.Magical), // 污染蒸氣：樣本 非坦克 60、坦克 16；不算帶著水屬性耐性大幅降低的 6 筆
            [18470] = new IncomingAbility(0.9168, 0.3900, DamageKind.Magical), // 傾瀉：樣本 非坦克 174、坦克 52
            [18476] = new IncomingAbility(0.0540, 0.0229, DamageKind.Magical), // 離別之手：樣本 非坦克 34、坦克 24
            [18477] = new IncomingAbility(0.1080, 0.0461, DamageKind.Magical), // 苦痛之手：樣本 非坦克 165、坦克 45
            [18484] = new IncomingAbility(0.5351, 0.2086, DamageKind.Physical), // 阿爾法之劍：樣本 非坦克 42、坦克 18
            [18808] = new IncomingAbility(0.5515, 0.2294, DamageKind.Physical), // 普攻（有生命活水）：樣本 非坦克 1、坦克 357
            [18809] = new IncomingAbility(0.5593, 0.2303, DamageKind.Physical), // 普攻（活水之手）：樣本 非坦克 0、坦克 318；非坦克〔推論〕＝坦克 × 2.429
            [18864] = new IncomingAbility(1.3351, 0.5497, DamageKind.Physical), // 流體擺動：樣本 非坦克 0、坦克 43；非坦克〔推論〕＝坦克 × 2.429
            [18869] = new IncomingAbility(2.7039, 1.1134, DamageKind.Magical), // 萬變水波（本體）：樣本 非坦克 0、坦克 3；非坦克〔推論〕＝坦克 × 2.429；物理或魔法〔推論〕：FF Logs 沒有類型，用 multiplier（分辨不出來，用魔法）
            [18870] = new IncomingAbility(0.6101, 0.2507, DamageKind.Magical), // 萬變水波（龍捲）：樣本 非坦克 42、坦克 8；不算帶著水屬性耐性大幅降低的 13 筆
            [18871] = new IncomingAbility(1.3315, 0.5483, DamageKind.Physical), // 流體強襲：樣本 非坦克 0、坦克 27；非坦克〔推論〕＝坦克 × 2.429
            [19278] = new IncomingAbility(0.0415, 0.0171, DamageKind.Physical), // 普攻（狩獵人偶）：樣本 非坦克 106、坦克 0；坦克〔推論〕＝非坦克 ÷ 2.429
            [19279] = new IncomingAbility(0.5350, 0.2086, DamageKind.Physical), // 超級摧毀者衝擊：樣本 非坦克 49、坦克 12
        };

        /// <summary>減傷表：狀態編號 → 物理、魔法減傷（0.10＝10%；負的是易傷）。數值照技能說明〔攻略〕，例外寫在各行的註解。</summary>
        internal static readonly Dictionary<ushort, MitigationEntry> Mitigations = new Dictionary<ushort, MitigationEntry>
        {
            [1191] = new MitigationEntry(0.20, 0.20), // 鐵壁〔攻略〕；紀錄 185／192 符合
            [1193] = new MitigationEntry(0.10, 0.10, onSource: true), // 雪仇〔攻略〕；紀錄 427／435 符合
            [1195] = new MitigationEntry(0.10, 0.05, onSource: true), // 牽制〔攻略〕；紀錄 175／179 符合
            [1203] = new MitigationEntry(0.05, 0.10, onSource: true), // 昏亂〔攻略〕；紀錄 90／91 符合
            [82] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.Invulnerable), // 神聖領域〔攻略〕
            [74] = new MitigationEntry(0.30, 0.30), // 預警（等級 80）〔攻略〕；紀錄 23／23 符合
            [1856] = new MitigationEntry(0.15, 0.15), // 盾陣（等級 80）〔攻略〕；紀錄 31／31 符合
            [1174] = new MitigationEntry(0.10, 0.10), // 干預〔推論〕騎士自己開著鐵壁或預警時實際上比較高，表裡用基本的 10%；紀錄 4／5 符合
            [1176] = new MitigationEntry(0.15, 0.15), // 武裝戍衛（範圍內隊員）〔攻略〕
            [3829] = new MitigationEntry(0.40, 0.40), // 極致防禦〔攻略〕
            [2674] = new MitigationEntry(0.15, 0.15), // 聖盾陣〔攻略〕
            [2675] = new MitigationEntry(0.15, 0.15), // 騎士的堅守〔推論〕見 gen_fru_incoming.py
            [409] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 死鬥〔攻略〕；紀錄 91／91 符合
            [89] = new MitigationEntry(0.30, 0.30), // 復仇（等級 80）〔攻略〕；紀錄 55／55 符合
            [735] = new MitigationEntry(0.10, 0.10), // 原初的直覺（等級 80）〔攻略〕；紀錄 46／47 符合
            [1858] = new MitigationEntry(0.10, 0.10), // 原初的勇猛（對象）〔攻略〕；紀錄 32／34 符合
            [3832] = new MitigationEntry(0.40, 0.40), // 戮罪〔攻略〕
            [2678] = new MitigationEntry(0.10, 0.10), // 原初的血氣〔攻略〕
            [2679] = new MitigationEntry(0.10, 0.10), // 原初的血潮〔攻略〕
            [747] = new MitigationEntry(0.30, 0.30), // 暗影牆（等級 80）〔攻略〕；紀錄 51／52 符合
            [746] = new MitigationEntry(0.10, 0.20), // 棄明投暗〔FF Logs〕物理 10%（絕伊甸的紀錄驗證）；紀錄 30／30 符合
            [1894] = new MitigationEntry(0.05, 0.10), // 暗黑布道〔FF Logs〕物理 5%（絕伊甸的紀錄驗證）；紀錄 149／151 符合
            [810] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 行屍走肉〔攻略〕；紀錄 13／14 符合
            [811] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 死而不僵〔攻略〕；紀錄 10／10 符合
            [3255] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.HpFloor), // 出死入生〔攻略〕；紀錄 12／13 符合
            [3835] = new MitigationEntry(0.40, 0.40), // 暗影衛〔攻略〕
            [2682] = new MitigationEntry(0.10, 0.10), // 獻奉〔攻略〕
            [1836] = new MitigationEntry(0.00, 0.00, special: MitigationSpecial.Invulnerable), // 超火流星〔攻略〕
            [1834] = new MitigationEntry(0.30, 0.30), // 星雲（等級 80）〔攻略〕；紀錄 21／22 符合
            [1840] = new MitigationEntry(0.15, 0.15), // 石之心（等級 80）〔攻略〕；紀錄 39／40 符合
            [1832] = new MitigationEntry(0.10, 0.10), // 偽裝〔攻略〕；紀錄 25／29 符合
            [1839] = new MitigationEntry(0.05, 0.10), // 光之心〔FF Logs〕物理 5%（絕伊甸的紀錄驗證）；紀錄 65／66 符合
            [3838] = new MitigationEntry(0.40, 0.40), // 大星雲〔攻略〕
            [2683] = new MitigationEntry(0.15, 0.15), // 剛玉之心〔攻略〕
            [2684] = new MitigationEntry(0.15, 0.15), // 剛玉之清〔攻略〕
            [1873] = new MitigationEntry(0.10, 0.10), // 節制〔攻略〕；紀錄 166／166 符合
            [1219] = new MitigationEntry(0.00, 0.00), // 全大赦（告解）〔FF Logs〕等級 80 沒有減傷：紀錄裡帶著告解的樣本都不符 10%（絕伊甸等級 100 是 10%）；留在表裡（0），表示查過；紀錄 47／48 符合
            [2708] = new MitigationEntry(0.15, 0.15), // 水流幕〔攻略〕
            [299] = new MitigationEntry(0.10, 0.10), // 野戰治療陣〔攻略〕；紀錄 220／220 符合
            [317] = new MitigationEntry(0.00, 0.05), // 異想的幻光〔FF Logs〕絕伊甸的紀錄驗證魔法 5%；紀錄 42／43 符合
            [1875] = new MitigationEntry(0.00, 0.05), // 熾天的幻光（熾天使）〔FF Logs〕熾天使的幻光，絕伊甸的紀錄驗證魔法 5%；紀錄 22／22 符合
            [2711] = new MitigationEntry(0.10, 0.10), // 疾風怒濤之計（減傷的狀態，2712 是加速）〔FF Logs〕紀錄裡有 10% 減傷的是 2711（Desperate Measures），2712（Expedience）是加速
            [849] = new MitigationEntry(0.10, 0.10), // 命運之輪〔攻略〕；紀錄 123／128 符合
            [3890] = new MitigationEntry(0.10, 0.10), // 世界樹之幹〔攻略〕；紀錄 25／27 符合
            [2717] = new MitigationEntry(0.10, 0.10), // 擢升〔攻略〕
            [3896] = new MitigationEntry(0.10, 0.10), // 太陽星座〔攻略〕
            [2618] = new MitigationEntry(0.10, 0.10), // 堅角清汁〔攻略〕；紀錄 493／503 符合
            [2619] = new MitigationEntry(0.10, 0.10), // 寄生清汁〔攻略〕；紀錄 19／22 符合
            [3003] = new MitigationEntry(0.10, 0.10), // 整體論〔攻略〕；紀錄 204／206 符合
            [1951] = new MitigationEntry(0.10, 0.10), // 策動（等級 80）〔推論〕同防守之桑巴、行吟，等級 80 是 10%（15 場沒有機工，沒有樣本）
            [1934] = new MitigationEntry(0.10, 0.10), // 行吟（等級 80）〔FF Logs〕等級 80 是 10%（同防守之桑巴）；紀錄 34／39 符合
            [1826] = new MitigationEntry(0.10, 0.10), // 防守之桑巴（等級 80）〔FF Logs〕等級 80 是 10%（15% 的樣本大多差一個 0.95；等級 88 的特性才變 15%〔推論〕）；紀錄 215／219 符合
            [860] = new MitigationEntry(0.10, 0.10, onSource: true), // 武裝解除〔攻略〕
            [1232] = new MitigationEntry(0.10, 0.10), // 心眼（等級 80）〔攻略〕；紀錄 19／19 符合
            [1179] = new MitigationEntry(0.20, 0.20), // 金剛極意〔FF Logs〕武僧的金剛極意，絕伊甸的紀錄驗證 20%；紀錄 1／1 符合
            [3853] = new MitigationEntry(0.10, 0.10), // 天眼通〔攻略〕
            [194] = new MitigationEntry(0.20, 0.20), // 盾牆〔攻略〕
            [195] = new MitigationEntry(0.40, 0.40), // 鋼鐵意志〔攻略〕
            [196] = new MitigationEntry(0.80, 0.80), // 終極堡壘〔攻略〕
            [863] = new MitigationEntry(0.80, 0.80), // 大地神的抒情戀歌〔攻略〕
            [864] = new MitigationEntry(0.80, 0.80), // 暗黑之力〔攻略〕
            [1931] = new MitigationEntry(0.80, 0.80), // 援護之魂〔攻略〕
            [2707] = new MitigationEntry(0.00, 0.10), // 抗死〔攻略〕
        };

        /// <summary>
        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：15 場紀錄（整場）裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。
        /// 給練習者自己開的盾、和計畫裡沒有實際大小（Statuses 的 Shield 為 0）的盾用。執行時再乘上 目標的血量上限 ÷ 配置的 MaxHp[目標位置]。
        /// </summary>
        internal static readonly Dictionary<ushort, double> ShieldSize = new Dictionary<ushort, double>
        {
            [168] = 8785, // 魔罩，用完 26 次／全部 30 次（最大 8830）
            [297] = 3400, // 鼓舞，用完 776 次／全部 975 次（最大 9263）
            [488] = 6432, // 殘影，用完 11 次／全部 14 次（最大 6466）
            [1178] = 11619, // 至黑之夜，用完 121 次／全部 159 次（最大 13973）
            [1218] = 6582, // 神祝禱，用完 42 次／全部 46 次（最大 23980）
            [1362] = 4637, // 聖光幕簾，用完 109 次／全部 131 次（最大 4663）
            [1457] = 4841, // 擺脫，用完 399 次／全部 496 次（最大 10631）
            [1889] = 5438, // 天星交錯，用完 66 次／全部 80 次（最大 9242）
            [1898] = 1904, // 殘暴彈，用完 144 次／全部 165 次（最大 3417）
            [1917] = 2919, // 炽天的幕帘，用完 253 次／全部 340 次（最大 5429）
            [1918] = 7365, // 激勵，用完 21 次／全部 25 次（最大 9263）
            [1921] = 4019, // 中間學派，用完 400 次／全部 494 次（最大 9300）
            [2596] = 3277, // 神秘紋，用完 11 次／全部 12 次（最大 3277）
            [2607] = 4812, // 均衡診斷，用完 79 次／全部 88 次（最大 12858）
            [2608] = 7533, // 別離診斷，用完 19 次／全部 24 次（最大 12858）
            [2609] = 2996, // 均衡預後，用完 2175 次／全部 2633 次（最大 8024）
            [2642] = 19710, // 狀態 2642（Haimatinon），用完 15 次／全部 34 次（最大 52461）
            [2643] = 13162, // 狀態 2643（Panhaimatinon），用完 132 次／全部 415 次（最大 26097）
            [2697] = 1612, // 即興表演結束，用完 93 次／全部 100 次（最大 3736）
            [2702] = 5872, // 守護之光，用完 26 次／全部 32 次（最大 5887）
            [3365] = 3818, // 整體論（護盾），用完 343 次／全部 443 次（最大 7178）
            [3686] = 5872, // 坦培拉塗層，用完 13 次／全部 16 次（最大 5890）
            [3892] = 5676, // 建築神之塔，用完 35 次／全部 42 次（最大 22489）
        };

        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 15 場（整場）平均，樣本少於 3 次或平均少於 100 的不收。</summary>
        internal static readonly Dictionary<uint, Dictionary<uint, double>> PlayerHeal = new Dictionary<uint, Dictionary<uint, double>>
        {
            // 騎士
            [19] = new Dictionary<uint, double> { [3541] = 9683 },
            // 武僧
            [20] = new Dictionary<uint, double> { [7541] = 6430, [36944] = 4279, [1000084] = 818, [1001180] = 1126 },
            // 戰士
            [21] = new Dictionary<uint, double> { [31] = 5411, [37] = 5064, [40] = 11151, [42] = 3066, [45] = 4164, [3549] = 4514, [3552] = 13398, [7388] = 3307, [16465] = 6487, [1001857] = 4578, [1001858] = 4687, [1002108] = 1108 },
            // 龍騎
            [22] = new Dictionary<uint, double> { [7541] = 5223, [1000084] = 866, [1000116] = 2083 },
            // 吟遊詩人
            [23] = new Dictionary<uint, double> { [7541] = 4950 },
            // 白魔
            [24] = new Dictionary<uint, double> { [124] = 4251, [131] = 8526, [133] = 3049, [135] = 12162, [140] = 43012, [3570] = 11120, [3571] = 5943, [16531] = 11116, [16534] = 4704, [1000150] = 1578, [1000158] = 3085, [1001219] = 3112, [1001911] = 1631 },
            // 召喚
            [27] = new Dictionary<uint, double> { [25830] = 4408, [1002705] = 2280 },
            // 學者
            [28] = new Dictionary<uint, double> { [167] = 668, [185] = 5347, [186] = 3042, [189] = 9322, [3583] = 6111, [3586] = 3378, [1001220] = 12641, [1001944] = 1528 },
            // 忍者
            [30] = new Dictionary<uint, double> { [7541] = 5033, [1000084] = 552 },
            // 暗騎
            [32] = new Dictionary<uint, double> { [3632] = 3465, [3641] = 5264, [3643] = 5654, [1000811] = 13692 },
            // 占星
            [33] = new Dictionary<uint, double> { [3595] = 3014, [3600] = 4793, [3601] = 3112, [3610] = 10163, [3614] = 11732, [7445] = 5931, [16553] = 2973, [16556] = 3091, [16558] = 5887, [1000835] = 3080, [1000836] = 1592, [1000846] = 4439, [1000956] = 1508, [1001879] = 1527, [1001890] = 2850, [1001891] = 5802, [1003891] = 3124 },
            // 武士
            [34] = new Dictionary<uint, double> { [7541] = 4689, [1000084] = 880 },
            // 赤魔
            [35] = new Dictionary<uint, double> { [7514] = 4234 },
            // 絕槍
            [37] = new Dictionary<uint, double> { [16139] = 2167, [1001835] = 3363 },
            // 舞者
            [38] = new Dictionary<uint, double> { [7541] = 5405, [16015] = 3368, [1002695] = 1149 },
            // 賢者
            [40] = new Dictionary<uint, double> { [24284] = 6253, [24286] = 4251, [24291] = 4619, [24292] = 1521, [24296] = 8830, [24299] = 6054, [24301] = 4949, [24303] = 10797, [24310] = 4342, [1002604] = 1974, [1002620] = 1935, [1002642] = 6446, [1002643] = 5174, [1002938] = 1489 },
        };

        /// <summary>
        /// 配置 A 的 P1A（開怪 → 限制器減檔）：那一場 71.50 秒。出招 6 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1A_A = new IncomingPhase(1, 1.49, // 出招間隔（秒）
            new uint[] { 18808, 18809, 19278, 18462, 18869 }, // 不算出招：普攻（有生命活水）、普攻（活水之手）、普攻（狩獵人偶）、污染蒸氣、萬變水波（本體）
            new double[] { 11.25, 19.32, 35.56, 37.52, 42.74, 56.64 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 3, 0, 2607, 30.0f, 0, 7268), // H2 → MT 均衡診斷
                new PlannedStatus(0.00, 3, 0, 2608, 30.0f, 0, 7268), // H2 → MT 別離診斷
                new PlannedStatus(6.44, 2, 0, 3892, 30.0f, 0, 5676), // H1 → MT 建築神之塔
                new PlannedStatus(6.44, 3, 0, 2642, 14.7f, 0), // H2 → MT 狀態 2642（Haimatinon）
                new PlannedStatus(7.56, 0, 0, 1178, 7.0f, 0, 11592), // MT → MT 至黑之夜
                new PlannedStatus(8.22, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(10.40, 2, 0, 1889, 30.0f, 0, 5360, 1, -0.85), // H1 → MT 天星交錯
                new PlannedStatus(14.99, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(15.04, 1, 0, 1858, 6.0f, 0), // ST → MT 原初的勇猛（對象）
                new PlannedStatus(15.13, 3, 0, 2609, 30.0f, 0, 4675), // H2 → MT 均衡預後
                new PlannedStatus(15.13, 3, 1, 2609, 30.0f, 0, 4567), // H2 → ST 均衡預後
                new PlannedStatus(15.13, 3, 2, 2609, 30.0f, 0, 7550), // H2 → H1 均衡預後
                new PlannedStatus(15.13, 3, 3, 2609, 30.0f, 0, 4533), // H2 → H2 均衡預後
                new PlannedStatus(15.13, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(15.13, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(15.13, 3, 6, 2609, 30.0f, 0, 7242), // H2 → D3 均衡預後
                new PlannedStatus(15.13, 3, 7, 2609, 30.0f, 0, 4655), // H2 → D4 均衡預後
                new PlannedStatus(17.00, 4, 4, 1232, 3.6f, 0), // D1 → D1 心眼（等級 80）
                new PlannedStatus(22.39, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(22.39, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(22.39, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(22.39, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(22.39, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(22.39, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(22.39, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(22.39, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(22.97, 2, 0, 1921, 30.0f, 0), // H1 → MT 中間學派
                new PlannedStatus(22.97, 2, 1, 1921, 30.0f, 0, 7270), // H1 → ST 中間學派
                new PlannedStatus(22.97, 2, 2, 1921, 30.0f, 0, 4456), // H1 → H1 中間學派
                new PlannedStatus(22.97, 2, 3, 1921, 30.0f, 0), // H1 → H2 中間學派
                new PlannedStatus(22.97, 2, 4, 1921, 30.0f, 0, 7191), // H1 → D1 中間學派
                new PlannedStatus(22.97, 2, 5, 1921, 30.0f, 0, 4505), // H1 → D2 中間學派
                new PlannedStatus(22.97, 2, 6, 1921, 30.0f, 0), // H1 → D3 中間學派
                new PlannedStatus(22.97, 2, 7, 1921, 30.0f, 0, 4423), // H1 → D4 中間學派
                new PlannedStatus(24.88, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(24.88, 3, 1, 2609, 30.0f, 0, 4958), // H2 → ST 均衡預後
                new PlannedStatus(24.88, 3, 2, 2609, 30.0f, 0, 3077), // H2 → H1 均衡預後
                new PlannedStatus(24.88, 3, 3, 2609, 30.0f, 0, 3008), // H2 → H2 均衡預後
                new PlannedStatus(24.88, 3, 4, 2609, 30.0f, 0, 3019), // H2 → D1 均衡預後
                new PlannedStatus(24.88, 3, 5, 2609, 30.0f, 0, 3035), // H2 → D2 均衡預後
                new PlannedStatus(24.88, 3, 6, 2609, 30.0f, 0, 3031), // H2 → D3 均衡預後
                new PlannedStatus(24.88, 3, 7, 2609, 30.0f, 0, 4823), // H2 → D4 均衡預後
                new PlannedStatus(27.47, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(27.47, 3, 0, 3365, 30.0f, 0, 3906), // H2 → MT 整體論（護盾）
                new PlannedStatus(27.47, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(27.47, 3, 1, 3365, 30.0f, 0, 3881), // H2 → ST 整體論（護盾）
                new PlannedStatus(27.47, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(27.47, 3, 2, 3365, 30.0f, 0, 3947), // H2 → H1 整體論（護盾）
                new PlannedStatus(27.47, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(27.47, 3, 3, 3365, 30.0f, 0), // H2 → H2 整體論（護盾）
                new PlannedStatus(27.47, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(27.47, 3, 4, 3365, 30.0f, 0, 4001), // H2 → D1 整體論（護盾）
                new PlannedStatus(27.47, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(27.47, 3, 5, 3365, 30.0f, 0, 6458), // H2 → D2 整體論（護盾）
                new PlannedStatus(27.47, 3, 6, 3003, 16.3f, 0), // H2 → D3 整體論
                new PlannedStatus(27.47, 3, 6, 3365, 30.0f, 0, 3912), // H2 → D3 整體論（護盾）
                new PlannedStatus(27.47, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(27.47, 3, 7, 3365, 30.0f, 0, 4084), // H2 → D4 整體論（護盾）
                new PlannedStatus(30.36, 3, 3, 2618, 8.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(30.49, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(30.62, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(30.76, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(30.89, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(31.02, 3, 6, 2618, 12.8f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(31.16, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(31.29, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(33.47, 1, -1, 1193, 10.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(33.60, 1, -1, 1193, 10.0f, 0, 0, 3, -1.96), // ST → 首領 雪仇
                new PlannedStatus(34.23, 4, -1, 1195, 10.0f, 0, 0, 3, -1.33), // D1 → 首領 牽制
                new PlannedStatus(34.90, 3, 0, 2643, 15.0f, 0, 0, 3, -0.66), // H2 → MT 狀態 2643（Panhaimatinon）
                new PlannedStatus(34.90, 3, 3, 2643, 15.0f, 0, 0, 3, -0.66), // H2 → H2 狀態 2643（Panhaimatinon）
                new PlannedStatus(34.94, 3, 4, 2643, 14.9f, 0, 0, 3, -0.62), // H2 → D1 狀態 2643（Panhaimatinon）
                new PlannedStatus(34.98, 3, 1, 2643, 14.9f, 0, 0, 3, -0.58), // H2 → ST 狀態 2643（Panhaimatinon）
                new PlannedStatus(35.12, 0, 0, 1894, 15.0f, 0, 0, 3, -0.44), // MT → MT 暗黑布道
                new PlannedStatus(35.21, 3, 5, 2643, 14.7f, 0, 0, 3, -0.35), // H2 → D2 狀態 2643（Panhaimatinon）
                new PlannedStatus(35.21, 3, 6, 2643, 14.7f, 0, 0, 3, -0.35), // H2 → D3 狀態 2643（Panhaimatinon）
                new PlannedStatus(35.21, 3, 7, 2643, 14.7f, 0, 0, 3, -0.35), // H2 → D4 狀態 2643（Panhaimatinon）
                new PlannedStatus(35.21, 6, 0, 1826, 16.3f, 0, 0, 3, -0.35), // D3 → MT 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 1, 1826, 15.8f, 0, 0, 3, -0.35), // D3 → ST 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 3, 1826, 16.0f, 0, 0, 3, -0.35), // D3 → H2 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 4, 1826, 15.9f, 0, 0, 3, -0.35), // D3 → D1 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 5, 1826, 16.2f, 0, 0, 3, -0.35), // D3 → D2 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 6, 1826, 8.6f, 0, 0, 3, -0.35), // D3 → D3 防守之桑巴（等級 80）
                new PlannedStatus(35.21, 6, 7, 1826, 15.6f, 0, 0, 3, -0.35), // D3 → D4 防守之桑巴（等級 80）
                new PlannedStatus(35.25, 0, 4, 1894, 15.0f, 0, 0, 3, -0.31), // MT → D1 暗黑布道
                new PlannedStatus(35.25, 1, 0, 1457, 30.0f, 0, 6955, 3, -0.31), // ST → MT 擺脫
                new PlannedStatus(35.25, 1, 1, 1457, 30.0f, 0, 6970, 3, -0.31), // ST → ST 擺脫
                new PlannedStatus(35.25, 1, 2, 1457, 30.0f, 0, 4387, 3, -0.31), // ST → H1 擺脫
                new PlannedStatus(35.25, 1, 3, 1457, 30.0f, 0, 0, 3, -0.31), // ST → H2 擺脫
                new PlannedStatus(35.25, 1, 4, 1457, 30.0f, 0, 4853, 3, -0.31), // ST → D1 擺脫
                new PlannedStatus(35.25, 1, 5, 1457, 30.0f, 0, 4916, 3, -0.31), // ST → D2 擺脫
                new PlannedStatus(35.25, 1, 6, 1457, 30.0f, 0, 4810, 3, -0.31), // ST → D3 擺脫
                new PlannedStatus(35.25, 1, 7, 1457, 30.0f, 0, 4389, 3, -0.31), // ST → D4 擺脫
                new PlannedStatus(35.25, 3, 2, 2643, 14.6f, 0, 0, 3, -0.31), // H2 → H1 狀態 2643（Panhaimatinon）
                new PlannedStatus(35.38, 0, 3, 1894, 15.0f, 0, 0, 3, -0.18), // MT → H2 暗黑布道
                new PlannedStatus(35.52, 0, 1, 1894, 15.0f, 0, 0, 3, -0.05), // MT → ST 暗黑布道
                new PlannedStatus(35.65, 0, 5, 1894, 15.0f, 0, 0, 3, 0.09), // MT → D2 暗黑布道
                new PlannedStatus(35.79, 0, 7, 1894, 15.0f, 0, 0, 3, 0.22), // MT → D4 暗黑布道
                new PlannedStatus(35.92, 0, 2, 1894, 15.0f, 0, 0, 3, 0.36), // MT → H1 暗黑布道
                new PlannedStatus(36.59, 2, 2, 3890, 15.0f, 0, 0, 4, -0.94), // H1 → H1 世界樹之幹
                new PlannedStatus(37.17, 0, 0, 810, 2.5f, 0, 0, 4, -0.36), // MT → MT 行屍走肉
                new PlannedStatus(38.32, 3, 3, 2619, 15.0f, 0, 0, 4, 0.80), // H2 → H2 寄生清汁
                new PlannedStatus(39.57, 2, 0, 1921, 30.0f, 0, 0, 4, 2.05), // H1 → MT 中間學派
                new PlannedStatus(39.57, 2, 1, 1921, 30.0f, 0, 7832, 4, 2.05), // H1 → ST 中間學派
                new PlannedStatus(39.57, 2, 6, 1921, 30.0f, 0, 0, 4, 2.05), // H1 → D3 中間學派
                new PlannedStatus(39.62, 0, 0, 811, 2.3f, 0, 0, 4, 2.10), // MT → MT 死而不僵
                new PlannedStatus(40.33, 0, 7, 1178, 7.0f, 0, 7316, 4, 2.81), // MT → D4 至黑之夜
                new PlannedStatus(40.38, 2, 0, 849, 5.0f, 0, 0, 4, 2.85), // H1 → MT 命運之輪
                new PlannedStatus(40.38, 2, 1, 849, 5.3f, 0, 0, 4, 2.85), // H1 → ST 命運之輪
                new PlannedStatus(40.38, 2, 2, 849, 5.3f, 0, 0, 4, 2.85), // H1 → H1 命運之輪
                new PlannedStatus(40.38, 2, 3, 849, 5.3f, 0, 0, 4, 2.85), // H1 → H2 命運之輪
                new PlannedStatus(40.38, 2, 4, 849, 5.3f, 0, 0, 4, 2.85), // H1 → D1 命運之輪
                new PlannedStatus(40.38, 2, 5, 849, 5.3f, 0, 0, 4, 2.85), // H1 → D2 命運之輪
                new PlannedStatus(40.38, 2, 6, 849, 3.4f, 0, 0, 4, 2.85), // H1 → D3 命運之輪
                new PlannedStatus(40.38, 2, 7, 849, 5.0f, 0, 0, 4, 2.85), // H1 → D4 命運之輪
                new PlannedStatus(40.91, 4, 4, 1232, 2.7f, 0, 0, 5, -1.83), // D1 → D1 心眼（等級 80）
                new PlannedStatus(41.23, 7, -1, 1203, 10.0f, 0, 0, 5, -1.51), // D4 → 首領 昏亂
                new PlannedStatus(41.80, 3, 0, 2609, 30.0f, 0, 0, 5, -0.94), // H2 → MT 均衡預後
                new PlannedStatus(41.80, 3, 1, 2609, 30.0f, 0, 3645, 5, -0.94), // H2 → ST 均衡預後
                new PlannedStatus(41.80, 3, 2, 2609, 30.0f, 0, 3061, 5, -0.94), // H2 → H1 均衡預後
                new PlannedStatus(41.80, 3, 3, 2609, 30.0f, 0, 0, 5, -0.94), // H2 → H2 均衡預後
                new PlannedStatus(41.80, 3, 4, 2609, 30.0f, 0, 3070, 5, -0.94), // H2 → D1 均衡預後
                new PlannedStatus(41.80, 3, 5, 2609, 30.0f, 0, 3100, 5, -0.94), // H2 → D2 均衡預後
                new PlannedStatus(41.80, 3, 6, 2609, 30.0f, 0, 0, 5, -0.94), // H2 → D3 均衡預後
                new PlannedStatus(41.80, 3, 7, 2609, 30.0f, 0, 2969, 5, -0.94), // H2 → D4 均衡預後
                new PlannedStatus(41.80, 5, 5, 2596, 5.0f, 0, 3277, 5, -0.94), // D2 → D2 神秘紋
                new PlannedStatus(41.94, 0, 0, 3255, 7.7f, 0, 0, 5, -0.80), // MT → MT 出死入生
                new PlannedStatus(45.77, 0, 0, 747, 15.0f, 0), // MT → MT 暗影牆（等級 80）
                new PlannedStatus(50.05, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(55.79, 0, 0, 1178, 7.0f, 0, 0, 6, -0.85), // MT → MT 至黑之夜
                new PlannedStatus(55.93, 1, 0, 1858, 6.0f, 0, 0, 6, -0.71), // ST → MT 原初的勇猛（對象）
            },
            new PlannedCast[]
            {
                new PlannedCast(5.82, 2, 37025, 0), // H1 建築神之塔
                new PlannedCast(6.22, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(7.60, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(10.40, 2, 16556, 0), // H1 技能 16556（Celestial Intersection）
                new PlannedCast(13.70, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(14.37, 0, 7535, -1), // MT 雪仇
                new PlannedCast(14.41, 1, 16464, 0), // ST 技能 16464（Nascent Flash）
                new PlannedCast(15.13, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(17.00, 4, 7498, 4), // D1 心眼
                new PlannedCast(20.56, 3, 24299, -1), // H2 技能 24299（Ixochole）
                new PlannedCast(21.19, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(22.07, 2, 16559, 2), // H1 中間學派
                new PlannedCast(22.39, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(22.97, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(24.88, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(27.47, 3, 24310, -1), // H2 整體論
                new PlannedCast(29.56, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(29.87, 0, 3643, -1), // MT 技能 3643（Carve and Spit）
                new PlannedCast(32.80, 1, 7535, -1), // ST 雪仇
                new PlannedCast(33.69, 4, 7549, -1), // D1 牽制
                new PlannedCast(34.45, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(35.21, 6, 16012, -1), // D3 技能 16012（Shield Samba）
                new PlannedCast(35.25, 1, 7388, -1), // ST 擺脫
                new PlannedCast(35.96, 2, 37027, 2), // H1 技能 37027（The Bole）
                new PlannedCast(36.27, 1, 40, 1), // ST 技能 40（Thrill of Battle）
                new PlannedCast(37.17, 0, 3638, 0), // MT 行屍走肉
                new PlannedCast(37.66, 3, 24303, 3), // H2 寄生清汁
                new PlannedCast(39.57, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(40.38, 2, 3613, -1), // H1 技能 3613（Collective Unconscious）
                new PlannedCast(40.60, 7, 7560, -1), // D4 昏亂
                new PlannedCast(40.91, 4, 7498, 4), // D1 心眼
                new PlannedCast(41.27, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(41.27, 2, 3614, 0), // H1 技能 3614（Essential Dignity）
                new PlannedCast(41.80, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(42.21, 4, 7542, 4), // D1 技能 7542（Bloodbath）
                new PlannedCast(45.10, 2, 7445, -1), // H1 技能 7445（Lady of Crowns）
                new PlannedCast(45.15, 0, 3636, 0), // MT 暗影牆
                new PlannedCast(45.81, 2, 16553, -1), // H1 技能 16553（Celestial Opposition）
                new PlannedCast(49.42, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(51.25, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(55.30, 1, 16464, 0), // ST 技能 16464（Nascent Flash）
                new PlannedCast(56.06, 2, 3614, 6), // H1 技能 3614（Essential Dignity）
                new PlannedCast(58.74, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(59.00, 3, 24299, -1), // H2 技能 24299（Ixochole）
                new PlannedCast(59.23, 2, 3595, 0), // H1 技能 3595（Aspected Benefic）
                new PlannedCast(66.23, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(71.35, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
            },
            new PlannedHeal[]
            {
                new PlannedHeal(1.90, 2, 0, 2874, true, 1000835),
                new PlannedHeal(2.03, 3, 0, 2698, true, 1002604),
                new PlannedHeal(3.77, 3, 0, 1699, true, 1002604),
                new PlannedHeal(4.88, 2, 0, 2780, true, 1000835),
                new PlannedHeal(5.91, 3, 0, 1673, true, 1002604),
                new PlannedHeal(7.91, 2, 0, 4414, true, 1000835),
                new PlannedHeal(8.58, 3, 0, 1678, true, 1002604),
                new PlannedHeal(10.58, 3, 0, 1584, true, 1002604),
                new PlannedHeal(10.89, 2, 0, 2890, true, 1000835),
                new PlannedHeal(11.03, 2, 0, 2680, false, 16556, 1, -1.03),
                new PlannedHeal(12.94, 3, 0, 1573, true, 1002604),
                new PlannedHeal(13.88, 3, 3, 1686, true, 1002620),
                new PlannedHeal(13.97, 3, 4, 2683, true, 1002620),
                new PlannedHeal(14.32, 0, 0, 4429, false, 3632),
                new PlannedHeal(14.37, 3, 2, 1639, true, 1002620),
                new PlannedHeal(14.37, 3, 7, 1669, true, 1002620),
                new PlannedHeal(16.06, 3, 3, 1971, false, 24292),
                new PlannedHeal(16.20, 3, 4, 3201, false, 24292),
                new PlannedHeal(16.33, 3, 6, 3149, false, 24292),
                new PlannedHeal(16.46, 3, 7, 2024, false, 24292),
                new PlannedHeal(16.60, 3, 2, 3283, false, 24292),
                new PlannedHeal(16.69, 1, 0, 7214, true, 1001858),
                new PlannedHeal(16.73, 3, 1, 1986, false, 24292),
                new PlannedHeal(16.82, 3, 5, 2683, true, 1002620),
                new PlannedHeal(16.82, 3, 6, 2716, true, 1002620),
                new PlannedHeal(16.86, 3, 5, 1950, false, 24292),
                new PlannedHeal(16.91, 3, 0, 1670, true, 1002620),
                new PlannedHeal(16.91, 3, 3, 1648, true, 1002620),
                new PlannedHeal(16.95, 3, 4, 2783, true, 1002620),
                new PlannedHeal(17.00, 3, 0, 2033, false, 24292),
                new PlannedHeal(17.00, 3, 1, 1734, true, 1002620),
                new PlannedHeal(17.40, 3, 2, 1614, true, 1002620),
                new PlannedHeal(17.40, 3, 7, 1621, true, 1002620),
                new PlannedHeal(18.20, 3, 0, 1867, true, 1002604),
                new PlannedHeal(19.80, 3, 5, 1654, true, 1002620),
                new PlannedHeal(19.80, 3, 6, 1578, true, 1002620),
                new PlannedHeal(19.89, 3, 0, 2592, true, 1002620),
                new PlannedHeal(19.89, 3, 3, 1721, true, 1002620),
                new PlannedHeal(19.94, 3, 4, 1708, true, 1002620),
                new PlannedHeal(19.98, 3, 1, 2685, true, 1002620),
                new PlannedHeal(20.16, 1, 0, 4512, true, 1001858),
                new PlannedHeal(20.16, 1, 1, 4512, false, 1001857, 2, -0.31),
                new PlannedHeal(20.38, 3, 2, 2538, true, 1002620),
                new PlannedHeal(20.38, 3, 7, 1727, true, 1002620),
                new PlannedHeal(20.56, 3, 0, 1851, true, 1002604),
                new PlannedHeal(21.36, 3, 3, 9597, false, 24299, 2, 0.89),
                new PlannedHeal(21.50, 3, 2, 5777, false, 24299, 2, 1.02),
                new PlannedHeal(21.63, 3, 4, 5685, false, 24299, 2, 1.16),
                new PlannedHeal(21.63, 4, 4, 323, true, 1302),
                new PlannedHeal(21.76, 3, 6, 5858, false, 24299, 2, 1.29),
                new PlannedHeal(21.81, 0, 0, 5540, false, 3632, 2, 1.33),
                new PlannedHeal(21.90, 3, 0, 2017, true, 1002642),
                new PlannedHeal(21.90, 3, 7, 9466, false, 24299, 2, 1.42),
                new PlannedHeal(22.03, 3, 1, 9167, false, 24299, 2, 1.55),
                new PlannedHeal(22.12, 1, 1, 464, true, 1302),
                new PlannedHeal(22.16, 0, 0, 463, true, 1302),
                new PlannedHeal(22.16, 3, 5, 5850, false, 24299, 2, 1.69),
                new PlannedHeal(22.30, 3, 0, 5850, false, 24299, 2, 1.82),
                new PlannedHeal(22.61, 5, 5, 327, true, 1302),
                new PlannedHeal(22.70, 3, 3, 292, true, 1302),
                new PlannedHeal(22.79, 3, 5, 1619, true, 1002620),
                new PlannedHeal(22.79, 3, 6, 1734, true, 1002620),
                new PlannedHeal(22.92, 3, 0, 1686, true, 1002620),
                new PlannedHeal(22.92, 3, 3, 1668, true, 1002620),
                new PlannedHeal(22.92, 7, 7, 292, true, 1302),
                new PlannedHeal(22.97, 3, 4, 1583, true, 1002620),
                new PlannedHeal(23.01, 3, 1, 1622, true, 1002620),
                new PlannedHeal(23.06, 6, 6, 320, true, 1302),
                new PlannedHeal(23.32, 3, 3, 1481, false, 24292),
                new PlannedHeal(23.37, 3, 2, 1730, true, 1002620),
                new PlannedHeal(23.37, 3, 7, 1695, true, 1002620),
                new PlannedHeal(23.46, 3, 2, 2407, false, 24292),
                new PlannedHeal(23.50, 2, 2, 292, true, 1302),
                new PlannedHeal(23.55, -1, 3, 10474, false, 7441),
                new PlannedHeal(23.59, 3, 4, 1486, false, 24292),
                new PlannedHeal(23.68, -1, 2, 10150, false, 7441),
                new PlannedHeal(23.72, 3, 6, 1498, false, 24292),
                new PlannedHeal(23.81, -1, 7, 9953, false, 7441),
                new PlannedHeal(23.86, 3, 1, 1496, false, 24292),
                new PlannedHeal(23.95, -1, 4, 10303, false, 7441),
                new PlannedHeal(24.04, 2, 2, 3565, false, 3601),
                new PlannedHeal(24.12, 3, 5, 2356, false, 24292),
                new PlannedHeal(24.17, 2, 3, 3429, false, 3601),
                new PlannedHeal(24.21, -1, 6, 10406, false, 7441),
                new PlannedHeal(24.30, 2, 4, 5753, false, 3601),
                new PlannedHeal(24.35, -1, 5, 16907, false, 7441),
                new PlannedHeal(24.43, 2, 6, 3586, false, 3601),
                new PlannedHeal(24.57, 2, 1, 5816, false, 3601),
                new PlannedHeal(24.70, 2, 5, 3604, false, 3601),
                new PlannedHeal(24.84, 2, 7, 3539, false, 3601),
                new PlannedHeal(24.97, 2, 0, 3555, false, 3601),
                new PlannedHeal(25.82, 2, 5, 1839, true, 1000836),
                new PlannedHeal(25.82, 2, 6, 1820, true, 1000836),
                new PlannedHeal(25.82, 3, 3, 1308, false, 24292),
                new PlannedHeal(25.82, 3, 5, 1628, true, 1002620),
                new PlannedHeal(25.82, 3, 6, 1611, true, 1002620),
                new PlannedHeal(25.90, 2, 0, 2372, true, 1000836),
                new PlannedHeal(25.90, 2, 3, 1888, true, 1000836),
                new PlannedHeal(25.90, 3, 0, 2100, true, 1002620),
                new PlannedHeal(25.90, 3, 3, 1671, true, 1002620),
                new PlannedHeal(25.95, 2, 4, 2402, true, 1000836),
                new PlannedHeal(25.95, 3, 2, 1338, false, 24292),
                new PlannedHeal(25.95, 3, 4, 2127, true, 1002620),
                new PlannedHeal(25.99, 2, 1, 2353, true, 1000836),
                new PlannedHeal(25.99, 3, 1, 2083, true, 1002620),
                new PlannedHeal(26.08, 3, 6, 1318, false, 24292),
                new PlannedHeal(26.22, 3, 4, 1313, false, 24292),
                new PlannedHeal(26.35, 3, 5, 1320, false, 24292),
                new PlannedHeal(26.39, 2, 2, 2472, true, 1000836),
                new PlannedHeal(26.39, 2, 7, 2991, true, 1000836),
                new PlannedHeal(26.39, 3, 2, 2189, true, 1002620),
                new PlannedHeal(26.39, 3, 7, 2648, true, 1002620),
                new PlannedHeal(26.48, 3, 7, 2097, false, 24292),
                new PlannedHeal(26.62, 3, 1, 2156, false, 24292),
                new PlannedHeal(26.75, 3, 0, 1310, false, 24292),
                new PlannedHeal(27.69, 3, 0, 2760, true, 1002604),
                new PlannedHeal(28.14, 0, 0, 463, true, 1302),
                new PlannedHeal(28.14, 3, 3, 6550, false, 24310),
                new PlannedHeal(28.27, 3, 5, 6458, false, 24310),
                new PlannedHeal(28.40, 3, 4, 4001, false, 24310),
                new PlannedHeal(28.54, 3, 2, 3947, false, 24310),
                new PlannedHeal(28.67, 3, 0, 3906, false, 24310),
                new PlannedHeal(28.80, 2, 5, 2969, true, 1000836),
                new PlannedHeal(28.80, 2, 6, 2438, true, 1000836),
                new PlannedHeal(28.80, 3, 5, 2628, true, 1002620),
                new PlannedHeal(28.80, 3, 6, 3912, false, 24310),
                new PlannedHeal(28.80, 3, 6, 2159, true, 1002620),
                new PlannedHeal(28.89, 2, 0, 1845, true, 1000836),
                new PlannedHeal(28.89, 2, 3, 1782, true, 1000836),
                new PlannedHeal(28.89, 3, 0, 1634, true, 1002620),
                new PlannedHeal(28.93, 2, 4, 3136, true, 1000836),
                new PlannedHeal(28.93, 3, 1, 3881, false, 24310),
                new PlannedHeal(28.98, 2, 1, 1901, true, 1000836),
                new PlannedHeal(28.98, 3, 1, 1684, true, 1002620),
                new PlannedHeal(29.07, 3, 7, 4084, false, 24310),
                new PlannedHeal(29.38, 2, 2, 3044, true, 1000836),
                new PlannedHeal(29.38, 2, 7, 1847, true, 1000836),
                new PlannedHeal(29.47, 3, 0, 1686, true, 1002604),
                new PlannedHeal(31.11, 1, 1, 464, true, 1302),
                new PlannedHeal(31.16, 0, 0, 463, true, 1302),
                new PlannedHeal(31.34, 0, 0, 5157, false, 3643),
                new PlannedHeal(31.82, 2, 5, 2890, true, 1000836),
                new PlannedHeal(31.82, 2, 6, 1854, true, 1000836),
                new PlannedHeal(31.82, 3, 5, 2174, true, 1002938),
                new PlannedHeal(31.82, 3, 6, 1395, true, 1002938),
                new PlannedHeal(31.91, 2, 0, 1890, true, 1000836),
                new PlannedHeal(31.91, 2, 3, 1929, true, 1000836),
                new PlannedHeal(31.91, 3, 0, 1422, true, 1002938),
                new PlannedHeal(31.91, 3, 3, 1452, true, 1002938),
                new PlannedHeal(31.96, 2, 4, 2375, true, 1000836),
                new PlannedHeal(31.96, 3, 4, 1787, true, 1002938),
                new PlannedHeal(32.00, 2, 1, 1867, true, 1000836),
                new PlannedHeal(32.00, 3, 1, 1405, true, 1002938),
                new PlannedHeal(32.40, 2, 2, 1895, true, 1000836),
                new PlannedHeal(32.40, 2, 7, 1815, true, 1000836),
                new PlannedHeal(32.40, 3, 2, 1426, true, 1002938),
                new PlannedHeal(32.40, 3, 7, 1365, true, 1002938),
                new PlannedHeal(32.89, 3, 0, 1709, true, 1002604),
                new PlannedHeal(34.09, 1, 1, 464, true, 1302),
                new PlannedHeal(34.14, 0, 0, 463, true, 1302),
                new PlannedHeal(34.36, 3, 0, 1678, true, 1002604),
                new PlannedHeal(34.81, 2, 5, 1849, true, 1000836),
                new PlannedHeal(34.81, 2, 6, 1893, true, 1000836),
                new PlannedHeal(34.81, 3, 5, 1391, true, 1002938),
                new PlannedHeal(34.81, 3, 6, 1424, true, 1002938),
                new PlannedHeal(34.90, 2, 0, 1812, true, 1000836),
                new PlannedHeal(34.90, 2, 3, 1857, true, 1000836),
                new PlannedHeal(34.90, 3, 0, 1363, true, 1002938),
                new PlannedHeal(34.90, 3, 3, 1397, true, 1002938),
                new PlannedHeal(34.94, 2, 4, 1806, true, 1000836),
                new PlannedHeal(34.94, 3, 4, 1359, true, 1002938),
                new PlannedHeal(34.98, 2, 1, 2993, true, 1000836),
                new PlannedHeal(34.98, 3, 1, 2253, true, 1002938),
                new PlannedHeal(35.38, 1, 2, 1317, true, 1002108),
                new PlannedHeal(35.38, 1, 7, 988, true, 1002108),
                new PlannedHeal(35.38, 2, 2, 2434, true, 1000836),
                new PlannedHeal(35.38, 2, 7, 1826, true, 1000836),
                new PlannedHeal(35.38, 3, 2, 1832, true, 1002938),
                new PlannedHeal(35.38, 3, 7, 1374, true, 1002938),
                new PlannedHeal(36.05, 1, 1, 5040, false, 7388, 3, -0.31),
                new PlannedHeal(36.19, 1, 4, 3100, false, 7388, 3, -0.18),
                new PlannedHeal(36.32, 1, 3, 3106, false, 7388, 3, -0.04),
                new PlannedHeal(36.45, 1, 5, 3102, false, 7388, 3, 0.09),
                new PlannedHeal(36.59, 1, 0, 3050, false, 7388, 3, 0.22),
                new PlannedHeal(36.72, 1, 7, 4990, false, 7388, 3, 0.36),
                new PlannedHeal(36.85, 1, 2, 3051, false, 7388, 3, 0.49),
                new PlannedHeal(36.90, 1, 1, 11152, false, 40, 3, 0.54),
                new PlannedHeal(36.99, 1, 6, 3062, false, 7388, 3, 0.62),
                new PlannedHeal(37.17, 0, 0, 463, true, 1302),
                new PlannedHeal(37.61, 3, 0, 2812, true, 1002604),
                new PlannedHeal(37.79, 1, 5, 1036, true, 1002108),
                new PlannedHeal(37.79, 1, 6, 1175, true, 1002108),
                new PlannedHeal(37.79, 2, 5, 1915, true, 1000836),
                new PlannedHeal(37.79, 2, 6, 2172, true, 1000836),
                new PlannedHeal(37.79, 3, 5, 1441, true, 1002938),
                new PlannedHeal(37.79, 3, 6, 1634, true, 1002938),
                new PlannedHeal(37.88, 1, 0, 1146, true, 1002108),
                new PlannedHeal(37.88, 1, 3, 1281, true, 1002108),
                new PlannedHeal(37.88, 2, 0, 2119, true, 1000836),
                new PlannedHeal(37.88, 2, 3, 2367, true, 1000836),
                new PlannedHeal(37.88, 3, 0, 1595, true, 1002938),
                new PlannedHeal(37.88, 3, 3, 1781, true, 1002938),
                new PlannedHeal(37.97, 1, 4, 1032, true, 1002108),
                new PlannedHeal(37.97, 2, 4, 1908, true, 1000836),
                new PlannedHeal(37.97, 3, 4, 1436, true, 1002938),
                new PlannedHeal(38.01, 1, 1, 1187, true, 1002108),
                new PlannedHeal(38.01, 2, 1, 2194, true, 1000836),
                new PlannedHeal(38.01, 3, 1, 1651, true, 1002938),
                new PlannedHeal(38.32, 3, 3, 9407, false, 24303, 4, 0.00),
                new PlannedHeal(38.37, 1, 2, 1017, true, 1002108),
                new PlannedHeal(38.37, 1, 7, 1670, true, 1002108),
                new PlannedHeal(38.37, 2, 2, 1879, true, 1000836),
                new PlannedHeal(38.37, 2, 7, 3086, true, 1000836),
                new PlannedHeal(38.37, 3, 2, 1414, true, 1002938),
                new PlannedHeal(38.37, 3, 7, 2322, true, 1002938),
                new PlannedHeal(39.98, 3, 0, 1722, true, 1002604),
                new PlannedHeal(40.15, 0, 0, 463, true, 1302),
                new PlannedHeal(40.64, 2, 2, 3170, false, 3601, 4, 2.32),
                new PlannedHeal(40.78, 2, 3, 3126, false, 3601, 4, 2.45),
                new PlannedHeal(40.82, 1, 5, 1171, true, 1002108),
                new PlannedHeal(40.82, 1, 6, 1171, true, 1002108),
                new PlannedHeal(40.82, 2, 5, 1750, true, 1000956),
                new PlannedHeal(40.82, 2, 6, 1081, true, 1000956),
                new PlannedHeal(40.82, 3, 5, 1629, true, 1002938),
                new PlannedHeal(40.82, 3, 6, 1629, true, 1002938),
                new PlannedHeal(40.91, 1, 0, 1157, true, 1002108),
                new PlannedHeal(40.91, 1, 3, 1171, true, 1002108),
                new PlannedHeal(40.91, 2, 0, 3244, true, 1003891),
                new PlannedHeal(40.91, 2, 3, 763, true, 1000956),
                new PlannedHeal(40.91, 2, 3, 1969, true, 1000836),
                new PlannedHeal(40.91, 2, 5, 3272, false, 3601, 4, 2.59),
                new PlannedHeal(40.91, 3, 0, 1608, true, 1002938),
                new PlannedHeal(40.91, 3, 3, 1629, true, 1002938),
                new PlannedHeal(40.96, 1, 4, 1171, true, 1002108),
                new PlannedHeal(40.96, 2, 4, 2547, true, 1000956),
                new PlannedHeal(40.96, 3, 4, 1629, true, 1002938),
                new PlannedHeal(41.00, 1, 1, 1171, true, 1002108),
                new PlannedHeal(41.00, 2, 1, 2954, true, 1000956),
                new PlannedHeal(41.00, 3, 1, 1629, true, 1002938),
                new PlannedHeal(41.05, 2, 4, 3182, false, 3601, 4, 2.72),
                new PlannedHeal(41.18, 2, 1, 6266, false, 3601, 4, 2.86),
                new PlannedHeal(41.31, 2, 6, 3265, false, 3601, 4, 2.99),
                new PlannedHeal(41.40, 1, 2, 1171, true, 1002108),
                new PlannedHeal(41.40, 1, 7, 1038, true, 1002108),
                new PlannedHeal(41.40, 2, 2, 1969, true, 1000836),
                new PlannedHeal(41.40, 2, 2, 764, true, 1000956),
                new PlannedHeal(41.40, 3, 2, 1629, true, 1002938),
                new PlannedHeal(41.40, 3, 7, 1443, true, 1002938),
                new PlannedHeal(41.45, 2, 0, 3110, false, 3601, 4, 3.12),
                new PlannedHeal(41.94, 0, 0, 25267, false, 1000811, 5, -1.61),
                new PlannedHeal(41.94, 0, 0, 3095, false, 1000811, 5, -1.61),
                new PlannedHeal(41.94, 2, 0, 19070, false, 3614, 5, -1.61),
                new PlannedHeal(42.74, 3, 3, 1319, false, 24292, 5, -0.80),
                new PlannedHeal(42.87, 3, 6, 1359, false, 24292, 5, -0.67),
                new PlannedHeal(43.01, 3, 2, 1331, false, 24292, 5, -0.54),
                new PlannedHeal(43.14, 3, 5, 1348, false, 24292, 5, -0.40),
                new PlannedHeal(43.27, 3, 1, 1585, false, 24292, 5, -0.27),
                new PlannedHeal(43.41, 3, 4, 1335, false, 24292, 5, -0.14),
                new PlannedHeal(43.67, 3, 7, 1291, false, 24292, 5, 0.13),
                new PlannedHeal(43.81, 1, 5, 1171, true, 1002108),
                new PlannedHeal(43.81, 2, 5, 2026, true, 1000956),
                new PlannedHeal(43.81, 2, 5, 1969, true, 1000836),
                new PlannedHeal(43.81, 3, 5, 1629, true, 1002938),
                new PlannedHeal(43.90, 1, 0, 1157, true, 1002108),
                new PlannedHeal(43.90, 1, 3, 1171, true, 1002108),
                new PlannedHeal(43.90, 2, 0, 3246, true, 1003891),
                new PlannedHeal(43.90, 2, 0, 1945, true, 1000836),
                new PlannedHeal(43.90, 2, 3, 1388, true, 1000956),
                new PlannedHeal(43.90, 2, 3, 1969, true, 1000836),
                new PlannedHeal(43.90, 3, 0, 1609, true, 1002938),
                new PlannedHeal(43.90, 3, 3, 1629, true, 1002938),
                new PlannedHeal(43.94, 1, 4, 1171, true, 1002108),
                new PlannedHeal(43.94, 2, 4, 2542, true, 1000956),
                new PlannedHeal(43.94, 2, 4, 1969, true, 1000836),
                new PlannedHeal(43.94, 3, 4, 1629, true, 1002938),
                new PlannedHeal(43.94, 7, 7, 292, true, 1302),
                new PlannedHeal(43.99, 1, 1, 1171, true, 1002108),
                new PlannedHeal(43.99, 2, 1, 2303, true, 1000956),
                new PlannedHeal(43.99, 2, 1, 2362, true, 1000836),
                new PlannedHeal(43.99, 3, 1, 1629, true, 1002938),
                new PlannedHeal(44.03, 4, 4, 285, false, 1000084, 5, 0.49),
                new PlannedHeal(44.39, 1, 2, 1171, true, 1002108),
                new PlannedHeal(44.39, 1, 7, 1041, true, 1002108),
                new PlannedHeal(44.39, 2, 2, 1969, true, 1000836),
                new PlannedHeal(44.39, 2, 2, 1494, true, 1000956),
                new PlannedHeal(44.39, 3, 2, 1629, true, 1002938),
                new PlannedHeal(44.39, 3, 7, 1447, true, 1002938),
                new PlannedHeal(44.52, 2, 2, 292, true, 1302),
                new PlannedHeal(44.52, 3, 0, 1684, true, 1002604),
                new PlannedHeal(44.52, 4, 4, 1321, false, 1000084, 5, 0.98),
                new PlannedHeal(45.63, 4, 4, 323, true, 1302),
                new PlannedHeal(45.72, 2, 2, 5379, false, 7445, 5, 2.18),
                new PlannedHeal(45.86, 2, 5, 5271, false, 7445),
                new PlannedHeal(45.99, 2, 1, 6265, false, 7445),
                new PlannedHeal(46.12, 0, 0, 463, true, 1302),
                new PlannedHeal(46.12, 2, 4, 5215, false, 7445),
                new PlannedHeal(46.26, 2, 3, 8762, false, 7445),
                new PlannedHeal(46.39, 2, 7, 8384, false, 7445),
                new PlannedHeal(46.52, 2, 0, 5184, false, 7445),
                new PlannedHeal(46.61, 4, 4, 599, false, 1000084),
                new PlannedHeal(46.61, 5, 5, 327, true, 1302),
                new PlannedHeal(46.66, 3, 3, 292, true, 1302),
                new PlannedHeal(46.79, 1, 5, 1171, true, 1002108),
                new PlannedHeal(46.79, 2, 5, 3000, true, 1000956),
                new PlannedHeal(46.79, 2, 5, 1969, true, 1000836),
                new PlannedHeal(46.88, 1, 0, 1002, true, 1002108),
                new PlannedHeal(46.88, 1, 3, 1171, true, 1002108),
                new PlannedHeal(46.88, 2, 0, 2812, true, 1003891),
                new PlannedHeal(46.88, 2, 0, 1685, true, 1000836),
                new PlannedHeal(46.88, 2, 2, 2594, false, 16553),
                new PlannedHeal(46.88, 2, 3, 965, true, 1000956),
                new PlannedHeal(46.88, 2, 3, 1969, true, 1000836),
                new PlannedHeal(46.93, 7, 7, 292, true, 1302),
                new PlannedHeal(46.97, 1, 1, 1171, true, 1002108),
                new PlannedHeal(46.97, 1, 4, 1171, true, 1002108),
                new PlannedHeal(46.97, 2, 1, 1315, true, 1000956),
                new PlannedHeal(46.97, 2, 1, 2362, true, 1000836),
                new PlannedHeal(46.97, 2, 4, 1844, true, 1000956),
                new PlannedHeal(46.97, 2, 4, 1969, true, 1000836),
                new PlannedHeal(47.02, 2, 5, 2612, false, 16553),
                new PlannedHeal(47.15, 2, 3, 2643, false, 16553),
                new PlannedHeal(47.24, 3, 0, 4410, true, 1002604),
                new PlannedHeal(47.28, 2, 1, 3241, false, 16553),
                new PlannedHeal(47.33, 4, 4, 1089, false, 1000084),
                new PlannedHeal(47.37, 1, 2, 1171, true, 1002108),
                new PlannedHeal(47.37, 1, 7, 1618, true, 1002108),
                new PlannedHeal(47.37, 2, 2, 1969, true, 1000836),
                new PlannedHeal(47.37, 2, 2, 2661, true, 1000956),
                new PlannedHeal(47.37, 2, 2, 1641, true, 1001879),
                new PlannedHeal(47.37, 4, 4, 455, false, 1000084),
                new PlannedHeal(47.42, 2, 4, 4406, false, 16553),
                new PlannedHeal(47.51, 2, 2, 292, true, 1302),
                new PlannedHeal(47.55, 2, 7, 2590, false, 16553),
                new PlannedHeal(47.68, 2, 0, 2647, false, 16553),
                new PlannedHeal(48.89, 4, 4, 722, false, 1000084),
                new PlannedHeal(49.16, 0, 0, 463, true, 1302),
                new PlannedHeal(49.24, 3, 0, 4367, true, 1002604),
                new PlannedHeal(49.65, 5, 5, 327, true, 1302),
                new PlannedHeal(49.83, 1, 5, 1172, true, 1002108),
                new PlannedHeal(49.83, 2, 5, 1539, true, 1000956),
                new PlannedHeal(49.83, 2, 5, 1969, true, 1000836),
                new PlannedHeal(49.83, 2, 5, 1640, true, 1001879),
                new PlannedHeal(49.91, 1, 0, 1032, true, 1002108),
                new PlannedHeal(49.91, 1, 3, 1171, true, 1002108),
                new PlannedHeal(49.91, 2, 0, 2894, true, 1003891),
                new PlannedHeal(49.91, 2, 0, 1734, true, 1000836),
                new PlannedHeal(49.91, 2, 0, 1445, true, 1001879),
                new PlannedHeal(49.91, 2, 3, 1763, true, 1000956),
                new PlannedHeal(49.91, 2, 3, 1969, true, 1000836),
                new PlannedHeal(49.91, 2, 3, 1641, true, 1001879),
                new PlannedHeal(49.91, 7, 7, 292, true, 1302),
                new PlannedHeal(49.96, 1, 4, 1171, true, 1002108),
                new PlannedHeal(49.96, 2, 4, 3422, true, 1000956),
                new PlannedHeal(49.96, 2, 4, 1969, true, 1000836),
                new PlannedHeal(49.96, 2, 4, 1641, true, 1001879),
                new PlannedHeal(50.00, 1, 1, 1171, true, 1002108),
                new PlannedHeal(50.00, 2, 1, 2037, true, 1000956),
                new PlannedHeal(50.00, 2, 1, 2362, true, 1000836),
                new PlannedHeal(50.00, 2, 1, 1969, true, 1001879),
                new PlannedHeal(50.41, 2, 2, 1968, true, 1000836),
                new PlannedHeal(50.41, 2, 2, 1981, true, 1000956),
                new PlannedHeal(50.41, 2, 2, 1640, true, 1001879),
                new PlannedHeal(50.41, 2, 7, 1448, true, 1001879),
                new PlannedHeal(50.49, 3, 3, 6588, true, 1002643),
                new PlannedHeal(50.63, 3, 5, 6719, true, 1002643),
                new PlannedHeal(50.76, 3, 4, 7027, true, 1002643),
                new PlannedHeal(51.03, 3, 1, 4373, true, 1002643),
                new PlannedHeal(51.16, 3, 2, 6798, true, 1002643),
                new PlannedHeal(51.30, 3, 7, 4090, true, 1002643),
                new PlannedHeal(51.88, 0, 0, 4545, false, 3632),
                new PlannedHeal(51.96, 3, 0, 2638, true, 1002604),
                new PlannedHeal(52.14, 0, 0, 463, true, 1302),
                new PlannedHeal(52.81, 2, 5, 991, true, 1000956),
                new PlannedHeal(52.81, 2, 5, 1969, true, 1000836),
                new PlannedHeal(52.81, 2, 5, 1641, true, 1001879),
                new PlannedHeal(52.90, 2, 0, 4066, true, 1003891),
                new PlannedHeal(52.90, 2, 0, 2436, true, 1000836),
                new PlannedHeal(52.90, 2, 0, 2030, true, 1001879),
                new PlannedHeal(52.90, 2, 3, 1869, true, 1000956),
                new PlannedHeal(52.90, 2, 3, 1969, true, 1000836),
                new PlannedHeal(52.90, 2, 3, 1641, true, 1001879),
                new PlannedHeal(52.95, 2, 4, 1838, true, 1000956),
                new PlannedHeal(52.95, 2, 4, 1969, true, 1000836),
                new PlannedHeal(52.95, 2, 4, 1641, true, 1001879),
                new PlannedHeal(52.99, 2, 1, 1118, true, 1000956),
                new PlannedHeal(52.99, 2, 1, 2362, true, 1000836),
                new PlannedHeal(52.99, 2, 1, 1969, true, 1001879),
                new PlannedHeal(53.39, 2, 2, 1969, true, 1000836),
                new PlannedHeal(53.39, 2, 2, 1748, true, 1000956),
                new PlannedHeal(53.39, 2, 2, 1641, true, 1001879),
                new PlannedHeal(53.39, 2, 7, 1394, true, 1001879),
                new PlannedHeal(53.79, 4, 4, 2511, false, 1000084),
                new PlannedHeal(54.28, 3, 0, 2599, true, 1002604),
                new PlannedHeal(54.63, 6, 6, 321, true, 1302),
                new PlannedHeal(55.12, 0, 0, 463, true, 1302),
                new PlannedHeal(55.79, 2, 5, 1633, true, 1000836),
                new PlannedHeal(55.79, 2, 5, 1360, true, 1001879),
                new PlannedHeal(55.88, 2, 0, 1689, true, 1000836),
                new PlannedHeal(55.88, 2, 0, 1407, true, 1001879),
                new PlannedHeal(55.88, 2, 3, 1425, true, 1001879),
                new PlannedHeal(55.97, 2, 1, 1951, true, 1000836),
                new PlannedHeal(55.97, 2, 1, 1626, true, 1001879),
                new PlannedHeal(55.97, 2, 4, 2185, true, 1000836),
                new PlannedHeal(55.97, 2, 4, 1820, true, 1001879),
                new PlannedHeal(56.38, 2, 2, 1401, true, 1001879),
                new PlannedHeal(56.38, 2, 7, 2168, true, 1001879),
                new PlannedHeal(56.64, 3, 0, 1532, true, 1002604),
                new PlannedHeal(56.69, 2, 6, 11048, false, 3614, 6, -0.76),
                new PlannedHeal(57.44, 1, 0, 3813, true, 1001858),
                new PlannedHeal(57.62, 6, 6, 320, true, 1302),
                new PlannedHeal(58.16, 0, 0, 463, true, 1302),
                new PlannedHeal(58.83, 2, 5, 2213, true, 1001879),
                new PlannedHeal(58.91, 2, 0, 1369, true, 1001879),
                new PlannedHeal(58.91, 2, 3, 1456, true, 1001879),
                new PlannedHeal(58.96, 2, 4, 1423, true, 1001879),
                new PlannedHeal(59.00, 2, 1, 1652, true, 1001879),
                new PlannedHeal(59.00, 3, 0, 2530, true, 1002604),
                new PlannedHeal(59.36, 0, 0, 2719, false, 3632, 6, 1.92),
                new PlannedHeal(59.40, 2, 2, 1485, true, 1001879),
                new PlannedHeal(59.40, 2, 7, 2170, true, 1001879),
                new PlannedHeal(59.49, 2, 2, 292, true, 1302),
                new PlannedHeal(59.76, 3, 3, 7698, false, 24299),
                new PlannedHeal(59.90, 3, 7, 4873, false, 24299),
                new PlannedHeal(60.03, 1, 0, 3728, true, 1001858),
                new PlannedHeal(60.21, 2, 0, 3909, false, 3595),
                new PlannedHeal(60.43, 3, 6, 4866, false, 24299),
                new PlannedHeal(60.56, 3, 0, 7954, false, 24299),
                new PlannedHeal(60.65, 6, 6, 320, true, 1302),
                new PlannedHeal(60.70, 3, 2, 4854, false, 24299),
                new PlannedHeal(61.14, 0, 0, 463, true, 1302),
                new PlannedHeal(61.37, 3, 0, 1608, true, 1002604),
                new PlannedHeal(61.81, 2, 5, 1370, true, 1001879),
                new PlannedHeal(61.90, 2, 0, 1946, true, 1001879),
                new PlannedHeal(61.90, 2, 0, 3545, true, 1000835),
                new PlannedHeal(61.90, 2, 3, 1469, true, 1001879),
                new PlannedHeal(61.95, 2, 4, 1373, true, 1001879),
                new PlannedHeal(61.99, 2, 1, 1637, true, 1001879),
                new PlannedHeal(62.39, 2, 7, 2373, true, 1001879),
                new PlannedHeal(62.48, 2, 2, 292, true, 1302),
                new PlannedHeal(63.64, 6, 6, 320, true, 1302),
                new PlannedHeal(63.73, 3, 0, 1521, true, 1002604),
                new PlannedHeal(64.13, 0, 0, 463, true, 1302),
                new PlannedHeal(64.89, 2, 0, 2698, true, 1000835),
                new PlannedHeal(65.38, 3, 0, 1581, true, 1002604),
                new PlannedHeal(65.52, 2, 2, 292, true, 1302),
                new PlannedHeal(66.63, 6, 6, 320, true, 1302),
                new PlannedHeal(66.85, 0, 0, 2791, false, 3632),
                new PlannedHeal(67.16, 0, 0, 463, true, 1302),
                new PlannedHeal(67.92, 2, 0, 2482, true, 1000835),
                new PlannedHeal(68.50, 2, 2, 292, true, 1302),
                new PlannedHeal(69.66, 6, 6, 320, true, 1302),
                new PlannedHeal(70.15, 0, 0, 463, true, 1302),
                new PlannedHeal(70.90, 2, 0, 2462, true, 1000835),
                new PlannedHeal(71.48, 2, 2, 292, true, 1302),
            });

        /// <summary>
        /// 配置 A 的 P1B（限制器減檔 → 正義飛踢）：那一場 28.09 秒。出招 4 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1B_A = new IncomingPhase(1, 2.24, // 出招間隔（秒）
            new uint[0], // 不算出招：沒有
            new double[] { 9.52, 14.15, 18.78, 23.41 },
            new PlannedStatus[]
            {
                new PlannedStatus(6.22, 3, 0, 2609, 30.0f, 0, 2739), // H2 → MT 均衡預後
                new PlannedStatus(6.22, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(6.22, 3, 2, 2609, 30.0f, 0, 2769), // H2 → H1 均衡預後
                new PlannedStatus(6.22, 3, 3, 2609, 30.0f, 0, 4365), // H2 → H2 均衡預後
                new PlannedStatus(6.22, 3, 4, 2609, 30.0f, 0, 2704), // H2 → D1 均衡預後
                new PlannedStatus(6.22, 3, 5, 2609, 30.0f, 0, 4383), // H2 → D2 均衡預後
                new PlannedStatus(6.22, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(6.22, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
                new PlannedStatus(9.65, 4, 4, 1232, 1.9f, 0, 0, 1, 0.13), // D1 → D1 心眼（等級 80）
                new PlannedStatus(18.29, 3, 3, 2618, 9.8f, 0, 0, 3, -0.49), // H2 → H2 堅角清汁
                new PlannedStatus(18.42, 3, 2, 2618, 9.7f, 0, 0, 3, -0.36), // H2 → H1 堅角清汁
                new PlannedStatus(18.56, 3, 7, 2618, 9.5f, 0, 0, 3, -0.22), // H2 → D4 堅角清汁
                new PlannedStatus(18.69, 3, 6, 2618, 9.4f, 0, 0, 3, -0.09), // H2 → D3 堅角清汁
                new PlannedStatus(18.82, 3, 0, 2618, 9.3f, 0, 0, 3, 0.04), // H2 → MT 堅角清汁
                new PlannedStatus(18.96, 3, 5, 2618, 9.1f, 0, 0, 3, 0.18), // H2 → D2 堅角清汁
                new PlannedStatus(19.09, 3, 4, 2618, 9.0f, 0, 0, 3, 0.31), // H2 → D1 堅角清汁
                new PlannedStatus(19.22, 3, 1, 2618, 8.9f, 0, 0, 3, 0.44), // H2 → ST 堅角清汁
                new PlannedStatus(20.25, 3, 0, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → MT 均衡預後
                new PlannedStatus(20.25, 3, 1, 2609, 30.0f, 0, 2824, 3, 1.47), // H2 → ST 均衡預後
                new PlannedStatus(20.25, 3, 2, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → H1 均衡預後
                new PlannedStatus(20.25, 3, 3, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → H2 均衡預後
                new PlannedStatus(20.25, 3, 4, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → D1 均衡預後
                new PlannedStatus(20.25, 3, 6, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → D3 均衡預後
                new PlannedStatus(20.25, 3, 7, 2609, 30.0f, 0, 0, 3, 1.47), // H2 → D4 均衡預後
                new PlannedStatus(26.58, 3, 0, 2609, 30.0f, 0, 0, 4, 3.16), // H2 → MT 均衡預後
                new PlannedStatus(26.58, 3, 5, 2609, 30.0f, 0, 0, 4, 3.16), // H2 → D2 均衡預後
                new PlannedStatus(26.58, 3, 6, 2609, 30.0f, 0, 0, 4, 3.16), // H2 → D3 均衡預後
                new PlannedStatus(26.58, 3, 7, 2609, 30.0f, 0, 0, 4, 3.16), // H2 → D4 均衡預後
                new PlannedStatus(26.80, 4, 4, 1232, 1.3f, 0, 0, 4, 3.38), // D1 → D1 心眼（等級 80）
                new PlannedStatus(27.20, 5, 5, 2596, 5.0f, 0), // D2 → D2 神秘紋
            },
            new PlannedCast[]
            {
                new PlannedCast(3.42, 3, 24286, -1), // H2 技能 24286（Prognosis）
                new PlannedCast(6.22, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(9.65, 4, 7498, 4), // D1 心眼
                new PlannedCast(16.60, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(17.49, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(20.25, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(25.15, 2, 3600, -1), // H1 技能 3600（Helios）
                new PlannedCast(26.58, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(26.80, 4, 7498, 4), // D1 心眼
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.52, 3, 0, 11358, false, 24296),
                new PlannedHeal(0.92, 2, 2, 2460, false, 3601),
                new PlannedHeal(1.05, 2, 6, 2408, false, 3601),
                new PlannedHeal(1.14, 6, 6, 320, true, 1302),
                new PlannedHeal(1.18, 2, 4, 2432, false, 3601),
                new PlannedHeal(1.32, 2, 3, 2461, false, 3601),
                new PlannedHeal(1.45, 2, 0, 4000, false, 3601),
                new PlannedHeal(1.59, 2, 1, 2370, false, 3601),
                new PlannedHeal(1.63, 0, 0, 463, true, 1302),
                new PlannedHeal(1.72, 2, 7, 2426, false, 3601),
                new PlannedHeal(1.85, 2, 5, 2420, false, 3601),
                new PlannedHeal(2.30, 2, 5, 1267, true, 1000836),
                new PlannedHeal(2.30, 2, 6, 1327, true, 1000836),
                new PlannedHeal(2.39, 2, 0, 2574, true, 1000835),
                new PlannedHeal(2.39, 2, 0, 1285, true, 1000836),
                new PlannedHeal(2.39, 2, 3, 1315, true, 1000836),
                new PlannedHeal(2.43, 2, 4, 1321, true, 1000836),
                new PlannedHeal(2.48, 2, 1, 2136, true, 1000836),
                new PlannedHeal(2.88, 2, 2, 1224, true, 1000836),
                new PlannedHeal(2.88, 2, 7, 1337, true, 1000836),
                new PlannedHeal(3.01, 2, 2, 292, true, 1302),
                new PlannedHeal(4.13, 3, 6, 5668, false, 24286),
                new PlannedHeal(4.53, 3, 2, 3666, false, 24286),
                new PlannedHeal(4.66, 0, 0, 463, true, 1302),
                new PlannedHeal(4.80, 3, 0, 3589, false, 24286),
                new PlannedHeal(5.29, 2, 5, 1240, true, 1000836),
                new PlannedHeal(5.29, 2, 6, 1294, true, 1000836),
                new PlannedHeal(5.38, 2, 0, 1234, true, 1000836),
                new PlannedHeal(5.38, 2, 3, 1314, true, 1000836),
                new PlannedHeal(5.47, 2, 4, 2028, true, 1000836),
                new PlannedHeal(5.51, 2, 1, 1230, true, 1000836),
                new PlannedHeal(5.87, 2, 2, 2124, true, 1000836),
                new PlannedHeal(5.87, 2, 7, 1270, true, 1000836),
                new PlannedHeal(7.16, 3, 3, 1898, false, 24292),
                new PlannedHeal(7.29, 3, 1, 1228, false, 24292),
                new PlannedHeal(7.42, 3, 4, 1176, false, 24292),
                new PlannedHeal(7.56, 3, 5, 1906, false, 24292),
                new PlannedHeal(7.65, 0, 0, 463, true, 1302),
                new PlannedHeal(7.69, 3, 7, 1950, false, 24292),
                new PlannedHeal(7.82, 3, 6, 1185, false, 24292),
                new PlannedHeal(7.96, 3, 0, 1191, false, 24292, 1, -1.87),
                new PlannedHeal(8.09, 3, 2, 1204, false, 24292, 1, -1.74),
                new PlannedHeal(8.31, 2, 5, 1232, true, 1000836),
                new PlannedHeal(8.31, 2, 6, 1322, true, 1000836),
                new PlannedHeal(8.40, 2, 0, 1269, true, 1000836),
                new PlannedHeal(8.40, 2, 3, 1283, true, 1000836),
                new PlannedHeal(8.45, 2, 4, 1347, true, 1000836),
                new PlannedHeal(8.49, 2, 1, 1320, true, 1000836),
                new PlannedHeal(8.89, 2, 2, 2036, true, 1000836),
                new PlannedHeal(8.89, 2, 7, 2108, true, 1000836),
                new PlannedHeal(10.63, 0, 0, 463, true, 1302),
                new PlannedHeal(11.30, 2, 5, 1343, true, 1000836),
                new PlannedHeal(11.30, 2, 6, 1275, true, 1000836),
                new PlannedHeal(11.39, 2, 0, 1289, true, 1000836),
                new PlannedHeal(11.39, 2, 3, 2107, true, 1000836),
                new PlannedHeal(11.43, 2, 4, 1230, true, 1000836),
                new PlannedHeal(11.48, 2, 1, 1223, true, 1000836),
                new PlannedHeal(11.88, 2, 2, 1245, true, 1000836),
                new PlannedHeal(11.88, 2, 7, 1286, true, 1000836),
                new PlannedHeal(12.01, 2, 2, 292, true, 1302),
                new PlannedHeal(13.12, 4, 4, 323, true, 1302),
                new PlannedHeal(13.66, 0, 0, 463, true, 1302),
                new PlannedHeal(14.33, 2, 5, 1320, true, 1000836),
                new PlannedHeal(14.33, 2, 6, 1314, true, 1000836),
                new PlannedHeal(14.41, 2, 0, 2139, true, 1000836),
                new PlannedHeal(14.41, 2, 3, 1333, true, 1000836),
                new PlannedHeal(14.46, 2, 4, 1339, true, 1000836),
                new PlannedHeal(14.50, 2, 1, 1271, true, 1000836),
                new PlannedHeal(14.90, 2, 2, 1973, true, 1000836),
                new PlannedHeal(14.90, 2, 7, 2158, true, 1000836),
                new PlannedHeal(14.99, 2, 2, 292, true, 1302),
                new PlannedHeal(16.11, 4, 4, 323, true, 1302),
                new PlannedHeal(16.15, 6, 6, 320, true, 1302),
                new PlannedHeal(16.64, 0, 0, 463, true, 1302),
                new PlannedHeal(17.18, 3, 3, 292, true, 1302),
                new PlannedHeal(17.67, 2, 2, 2454, false, 3601, 3, -1.42),
                new PlannedHeal(17.80, 2, 5, 3950, false, 3601, 3, -1.29),
                new PlannedHeal(17.89, 2, 2, 1225, true, 1000836),
                new PlannedHeal(17.93, 2, 7, 2416, false, 3601, 3, -1.16),
                new PlannedHeal(17.98, 2, 2, 292, true, 1302),
                new PlannedHeal(18.07, 2, 0, 2448, false, 3601, 3, -1.02),
                new PlannedHeal(18.20, 2, 4, 2432, false, 3601, 3, -0.89),
                new PlannedHeal(18.34, 2, 1, 2369, false, 3601, 3, -0.76),
                new PlannedHeal(18.47, 2, 3, 2382, false, 3601, 3, -0.62),
                new PlannedHeal(18.60, 2, 6, 2362, false, 3601, 3, -0.49),
                new PlannedHeal(19.14, 4, 4, 323, true, 1302),
                new PlannedHeal(19.14, 6, 6, 320, true, 1302),
                new PlannedHeal(19.63, 0, 0, 463, true, 1302),
                new PlannedHeal(20.16, 3, 3, 292, true, 1302),
                new PlannedHeal(20.29, 2, 5, 2030, true, 1000836),
                new PlannedHeal(20.29, 2, 6, 1318, true, 1000836),
                new PlannedHeal(20.29, 3, 5, 2004, true, 1002938),
                new PlannedHeal(20.29, 3, 6, 1302, true, 1002938),
                new PlannedHeal(20.38, 2, 0, 1273, true, 1000836),
                new PlannedHeal(20.38, 2, 3, 1729, true, 1000836),
                new PlannedHeal(20.38, 3, 0, 1257, true, 1002938),
                new PlannedHeal(20.38, 3, 3, 1707, true, 1002938),
                new PlannedHeal(20.47, 2, 1, 2048, true, 1000836),
                new PlannedHeal(20.47, 2, 4, 1246, true, 1000836),
                new PlannedHeal(20.47, 3, 1, 2022, true, 1002938),
                new PlannedHeal(20.47, 3, 4, 1230, true, 1002938),
                new PlannedHeal(20.87, 2, 2, 1666, true, 1000836),
                new PlannedHeal(20.87, 2, 7, 1263, true, 1000836),
                new PlannedHeal(20.87, 3, 2, 1646, true, 1002938),
                new PlannedHeal(20.87, 3, 7, 1248, true, 1002938),
                new PlannedHeal(21.01, 2, 2, 292, true, 1302),
                new PlannedHeal(21.19, 3, 3, 1227, false, 24292, 3, 2.09),
                new PlannedHeal(21.32, 3, 6, 1210, false, 24292, 3, 2.23),
                new PlannedHeal(21.45, 3, 2, 1950, false, 24292, 3, 2.36),
                new PlannedHeal(21.58, 3, 4, 1210, false, 24292, 3, 2.49),
                new PlannedHeal(21.72, 3, 1, 1228, false, 24292, 3, 2.63),
                new PlannedHeal(21.98, 3, 0, 1204, false, 24292, 3, 2.89),
                new PlannedHeal(22.12, 3, 7, 1219, false, 24292, 3, 3.03),
                new PlannedHeal(22.12, 4, 4, 323, true, 1302),
                new PlannedHeal(22.12, 6, 6, 320, true, 1302),
                new PlannedHeal(22.65, 0, 0, 463, true, 1302),
                new PlannedHeal(23.19, 3, 3, 292, true, 1302),
                new PlannedHeal(23.32, 2, 5, 1573, true, 1000836),
                new PlannedHeal(23.32, 2, 6, 1408, true, 1000836),
                new PlannedHeal(23.32, 3, 5, 1554, true, 1002938),
                new PlannedHeal(23.32, 3, 6, 1390, true, 1002938),
                new PlannedHeal(23.32, 6, 5, 917, true, 1002695),
                new PlannedHeal(23.32, 6, 6, 821, true, 1002695),
                new PlannedHeal(23.41, 2, 0, 1247, true, 1000836),
                new PlannedHeal(23.41, 2, 3, 1430, true, 1000836),
                new PlannedHeal(23.41, 3, 0, 1231, true, 1002938),
                new PlannedHeal(23.41, 3, 3, 1412, true, 1002938),
                new PlannedHeal(23.41, 6, 0, 727, true, 1002695),
                new PlannedHeal(23.41, 6, 3, 832, true, 1002695),
                new PlannedHeal(23.41, 7, 7, 292, true, 1302),
                new PlannedHeal(23.46, 2, 4, 1429, true, 1000836),
                new PlannedHeal(23.46, 3, 4, 1411, true, 1002938),
                new PlannedHeal(23.46, 6, 4, 833, true, 1002695),
                new PlannedHeal(23.50, 2, 1, 1796, true, 1000836),
                new PlannedHeal(23.50, 3, 1, 1774, true, 1002938),
                new PlannedHeal(23.50, 6, 1, 1047, true, 1002695),
                new PlannedHeal(23.90, 2, 2, 1558, true, 1000836),
                new PlannedHeal(23.90, 2, 7, 1298, true, 1000836),
                new PlannedHeal(23.90, 3, 2, 1539, true, 1002938),
                new PlannedHeal(23.90, 3, 7, 1282, true, 1002938),
                new PlannedHeal(23.90, 6, 2, 909, true, 1002695),
                new PlannedHeal(25.15, 6, 6, 320, true, 1302),
                new PlannedHeal(25.59, 1, 1, 464, true, 1302),
                new PlannedHeal(26.13, 5, 5, 327, true, 1302),
                new PlannedHeal(26.31, 2, 5, 1525, true, 1000836),
                new PlannedHeal(26.31, 2, 6, 1285, true, 1000836),
                new PlannedHeal(26.31, 3, 5, 1506, true, 1002938),
                new PlannedHeal(26.31, 3, 6, 1268, true, 1002938),
                new PlannedHeal(26.31, 6, 5, 889, true, 1002695),
                new PlannedHeal(26.31, 6, 6, 749, true, 1002695),
                new PlannedHeal(26.40, 2, 0, 1588, true, 1000836),
                new PlannedHeal(26.40, 2, 3, 1595, true, 1000836),
                new PlannedHeal(26.40, 3, 0, 1569, true, 1002938),
                new PlannedHeal(26.40, 3, 3, 1575, true, 1002938),
                new PlannedHeal(26.40, 6, 0, 926, true, 1002695),
                new PlannedHeal(26.40, 6, 3, 929, true, 1002695),
                new PlannedHeal(26.44, 2, 4, 1287, true, 1000836),
                new PlannedHeal(26.44, 3, 4, 1271, true, 1002938),
                new PlannedHeal(26.44, 6, 4, 749, true, 1002695),
                new PlannedHeal(26.44, 7, 7, 292, true, 1302),
                new PlannedHeal(26.48, 2, 1, 1278, true, 1000836),
                new PlannedHeal(26.48, 2, 7, 4079, false, 3600, 4, 2.76),
                new PlannedHeal(26.48, 3, 1, 1262, true, 1002938),
                new PlannedHeal(26.48, 6, 1, 744, true, 1002695),
                new PlannedHeal(26.89, 2, 2, 1708, true, 1000836),
                new PlannedHeal(26.89, 2, 7, 1687, true, 1000836),
                new PlannedHeal(26.89, 3, 2, 1687, true, 1002938),
                new PlannedHeal(26.89, 3, 7, 1667, true, 1002938),
                new PlannedHeal(26.89, 6, 2, 996, true, 1002695),
                new PlannedHeal(27.02, 2, 1, 6605, false, 3600, 4, 3.30),
                new PlannedHeal(27.16, 2, 5, 3963, false, 3600, 4, 3.43),
                new PlannedHeal(27.78, 3, 7, 1224, false, 24292),
                new PlannedHeal(27.91, 3, 6, 1920, false, 24292),
            });

        /// <summary>
        /// 配置 B 的 P1A（開怪 → 限制器減檔）：那一場 123.11 秒。出招 11 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1A_B = new IncomingPhase(1, 1.49, // 出招間隔（秒）
            new uint[] { 18808, 18809, 19278, 18462, 18869 }, // 不算出招：普攻（有生命活水）、普攻（活水之手）、普攻（狩獵人偶）、污染蒸氣、萬變水波（本體）
            new double[] { 11.25, 19.42, 35.66, 37.75, 42.90, 56.89, 70.25, 89.40, 92.01, 109.19, 115.50 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.69, 0, 0, 1191, 14.8f, 0), // MT → MT 鐵壁
                new PlannedStatus(0.69, 2, 0, 1218, 11.1f, 0), // H1 → MT 神祝禱
                new PlannedStatus(0.69, 3, 0, 2607, 22.0f, 0), // H2 → MT 均衡診斷
                new PlannedStatus(11.12, 6, -1, 1203, 10.0f, 0, 0, 1, -0.13), // D3 → 首領 昏亂
                new PlannedStatus(11.56, 0, 0, 746, 10.0f, 0, 0, 1, 0.31), // MT → MT 棄明投暗
                new PlannedStatus(12.31, 0, 0, 1178, 7.0f, 0, 0, 1, 1.06), // MT → MT 至黑之夜
                new PlannedStatus(14.04, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(14.04, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(14.18, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(14.31, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(14.45, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(14.58, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(14.71, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(14.84, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(14.98, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(17.46, 7, 7, 2702, 30.0f, 0, 5887, 2, -1.95), // D4 → D4 守護之光
                new PlannedStatus(17.73, 5, 0, 1826, 16.4f, 0, 0, 2, -1.69), // D2 → MT 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 1, 1826, 16.3f, 0, 0, 2, -1.69), // D2 → ST 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 2, 1826, 15.8f, 0, 0, 2, -1.69), // D2 → H1 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 3, 1826, 15.6f, 0, 0, 2, -1.69), // D2 → H2 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 4, 1826, 16.0f, 0, 0, 2, -1.69), // D2 → D1 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 5, 1826, 15.5f, 0, 0, 2, -1.69), // D2 → D2 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 6, 1826, 16.2f, 0, 0, 2, -1.69), // D2 → D3 防守之桑巴（等級 80）
                new PlannedStatus(17.73, 5, 7, 1826, 15.9f, 0, 0, 2, -1.69), // D2 → D4 防守之桑巴（等級 80）
                new PlannedStatus(18.66, 4, 4, 1232, 2.0f, 0, 0, 2, -0.75), // D1 → D1 心眼（等級 80）
                new PlannedStatus(29.31, 2, 0, 1218, 15.0f, 0, 5753), // H1 → MT 神祝禱
                new PlannedStatus(32.64, 3, 5, 2607, 30.0f, 0, 4782), // H2 → D2 均衡診斷
                new PlannedStatus(33.58, 0, 0, 810, 5.0f, 0), // MT → MT 行屍走肉
                new PlannedStatus(38.55, 0, 0, 811, 5.8f, 0, 0, 4, 0.80), // MT → MT 死而不僵
                new PlannedStatus(38.77, 2, 0, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → MT 節制
                new PlannedStatus(38.77, 2, 1, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → ST 節制
                new PlannedStatus(38.77, 2, 2, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → H1 節制
                new PlannedStatus(38.77, 2, 3, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → H2 節制
                new PlannedStatus(38.77, 2, 4, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → D1 節制
                new PlannedStatus(38.77, 2, 5, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → D2 節制
                new PlannedStatus(38.77, 2, 6, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → D3 節制
                new PlannedStatus(38.77, 2, 7, 1873, 3.9f, 0, 0, 4, 1.02), // H1 → D4 節制
                new PlannedStatus(39.57, 6, 6, 168, 20.0f, 0, 0, 4, 1.82), // D3 → D3 魔罩
                new PlannedStatus(42.67, 2, 0, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → MT 節制
                new PlannedStatus(42.67, 2, 1, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → ST 節制
                new PlannedStatus(42.67, 2, 2, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → H1 節制
                new PlannedStatus(42.67, 2, 3, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → H2 節制
                new PlannedStatus(42.67, 2, 4, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → D1 節制
                new PlannedStatus(42.67, 2, 5, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → D2 節制
                new PlannedStatus(42.67, 2, 6, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → D3 節制
                new PlannedStatus(42.67, 2, 7, 1873, 3.0f, 0, 0, 5, -0.22), // H1 → D4 節制
                new PlannedStatus(43.96, 3, 0, 2607, 30.0f, 0, 5198, 5, 1.06), // H2 → MT 均衡診斷
                new PlannedStatus(44.09, 0, 0, 1894, 15.0f, 0, 0, 5, 1.20), // MT → MT 暗黑布道
                new PlannedStatus(44.09, 3, 3, 2618, 15.0f, 0, 0, 5, 1.20), // H2 → H2 堅角清汁
                new PlannedStatus(44.23, 0, 1, 1894, 15.0f, 0, 0, 5, 1.33), // MT → ST 暗黑布道
                new PlannedStatus(44.23, 3, 2, 2618, 15.0f, 0, 0, 5, 1.33), // H2 → H1 堅角清汁
                new PlannedStatus(44.32, 0, 0, 3255, 4.2f, 0, 0, 5, 1.42), // MT → MT 出死入生
                new PlannedStatus(44.36, 0, 4, 1894, 15.0f, 0, 0, 5, 1.46), // MT → D1 暗黑布道
                new PlannedStatus(44.36, 3, 4, 2618, 15.0f, 0, 0, 5, 1.46), // H2 → D1 堅角清汁
                new PlannedStatus(44.49, 0, 3, 1894, 15.0f, 0, 0, 5, 1.60), // MT → H2 暗黑布道
                new PlannedStatus(44.49, 3, 5, 2618, 15.0f, 0, 0, 5, 1.60), // H2 → D2 堅角清汁
                new PlannedStatus(44.63, 0, 2, 1894, 15.0f, 0, 0, 5, 1.73), // MT → H1 暗黑布道
                new PlannedStatus(44.63, 3, 7, 2618, 15.0f, 0, 0, 5, 1.73), // H2 → D4 堅角清汁
                new PlannedStatus(44.76, 0, 7, 1894, 15.0f, 0, 0, 5, 1.86), // MT → D4 暗黑布道
                new PlannedStatus(44.76, 3, 1, 2618, 15.0f, 0, 0, 5, 1.86), // H2 → ST 堅角清汁
                new PlannedStatus(44.90, 0, 6, 1894, 15.0f, 0, 0, 5, 2.00), // MT → D3 暗黑布道
                new PlannedStatus(44.90, 3, 0, 2618, 15.0f, 0, 0, 5, 2.00), // H2 → MT 堅角清汁
                new PlannedStatus(45.03, 0, 5, 1894, 15.0f, 0), // MT → D2 暗黑布道
                new PlannedStatus(45.03, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(45.65, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(45.65, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(45.65, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(45.65, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(45.65, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(45.65, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(45.65, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(45.65, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(46.62, 0, 0, 1178, 7.0f, 0, 11625), // MT → MT 至黑之夜
                new PlannedStatus(48.67, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(48.67, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(48.67, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(48.67, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(48.67, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(48.67, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(48.67, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(48.67, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(49.47, 4, 4, 1232, 2.6f, 0), // D1 → D1 心眼（等級 80）
                new PlannedStatus(49.74, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(49.74, 3, 1, 2609, 30.0f, 0, 4961), // H2 → ST 均衡預後
                new PlannedStatus(49.74, 3, 2, 2609, 30.0f, 0, 3098), // H2 → H1 均衡預後
                new PlannedStatus(49.74, 3, 3, 2609, 30.0f, 0, 3139), // H2 → H2 均衡預後
                new PlannedStatus(49.74, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(49.74, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(49.74, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(49.74, 3, 7, 2609, 30.0f, 0, 4997), // H2 → D4 均衡預後
                new PlannedStatus(51.66, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(51.66, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(51.66, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(51.66, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(51.66, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(51.66, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(51.66, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(51.66, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(51.70, 1, 1, 1191, 20.0f, 0), // ST → ST 鐵壁
                new PlannedStatus(53.79, 1, -1, 1193, 10.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(53.92, 1, -1, 1193, 10.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(54.32, 1, 1, 1856, 6.7f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(54.63, 0, 0, 747, 15.0f, 0), // MT → MT 暗影牆（等級 80）
                new PlannedStatus(54.68, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(54.68, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(54.68, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(54.68, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(54.68, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(54.68, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(54.68, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(54.68, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(56.67, 2, 2, 1219, 10.0f, 0, 0, 6, -0.22), // H1 → H1 全大赦（告解）
                new PlannedStatus(56.80, 2, 3, 1219, 10.0f, 0, 0, 6, -0.09), // H1 → H2 全大赦（告解）
                new PlannedStatus(56.93, 2, 4, 1219, 10.0f, 0, 0, 6, 0.04), // H1 → D1 全大赦（告解）
                new PlannedStatus(57.07, 2, 5, 1219, 10.0f, 0, 0, 6, 0.18), // H1 → D2 全大赦（告解）
                new PlannedStatus(57.20, 2, 6, 1219, 10.0f, 0, 0, 6, 0.31), // H1 → D3 全大赦（告解）
                new PlannedStatus(57.33, 2, 7, 1219, 10.0f, 0, 0, 6, 0.44), // H1 → D4 全大赦（告解）
                new PlannedStatus(57.47, 2, 0, 1219, 10.0f, 0, 0, 6, 0.58), // H1 → MT 全大赦（告解）
                new PlannedStatus(57.60, 2, 1, 1219, 10.0f, 0, 0, 6, 0.71), // H1 → ST 全大赦（告解）
                new PlannedStatus(57.64, 2, 0, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → MT 節制
                new PlannedStatus(57.64, 2, 1, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → ST 節制
                new PlannedStatus(57.64, 2, 2, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → H1 節制
                new PlannedStatus(57.64, 2, 5, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → D2 節制
                new PlannedStatus(57.64, 2, 6, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → D3 節制
                new PlannedStatus(57.64, 2, 7, 1873, 5.0f, 0, 0, 6, 0.75), // H1 → D4 節制
                new PlannedStatus(57.64, 2, 3, 1873, 5.0f, 0, 0, 6, 0.76), // H1 → H2 節制
                new PlannedStatus(57.64, 2, 4, 1873, 5.0f, 0, 0, 6, 0.76), // H1 → D1 節制
                new PlannedStatus(61.24, 1, 1, 1856, 6.7f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(61.59, 2, 1, 1218, 15.0f, 0, 5753), // H1 → ST 神祝禱
                new PlannedStatus(70.30, 4, 4, 1232, 2.7f, 0, 0, 7, 0.04), // D1 → D1 心眼（等級 80）
                new PlannedStatus(70.48, 0, 0, 1178, 7.0f, 0, 0, 7, 0.22), // MT → MT 至黑之夜
                new PlannedStatus(76.74, 3, 0, 3003, 20.0f, 0), // H2 → MT 整體論
                new PlannedStatus(76.74, 3, 0, 3365, 30.0f, 0, 3828), // H2 → MT 整體論（護盾）
                new PlannedStatus(76.74, 3, 1, 3003, 20.0f, 0), // H2 → ST 整體論
                new PlannedStatus(76.74, 3, 1, 3365, 30.0f, 0, 3817), // H2 → ST 整體論（護盾）
                new PlannedStatus(76.74, 3, 2, 3003, 20.0f, 0), // H2 → H1 整體論
                new PlannedStatus(76.74, 3, 2, 3365, 30.0f, 0, 3663), // H2 → H1 整體論（護盾）
                new PlannedStatus(76.74, 3, 3, 3003, 20.0f, 0), // H2 → H2 整體論
                new PlannedStatus(76.74, 3, 3, 3365, 30.0f, 0, 5762), // H2 → H2 整體論（護盾）
                new PlannedStatus(76.74, 3, 4, 3003, 20.0f, 0), // H2 → D1 整體論
                new PlannedStatus(76.74, 3, 4, 3365, 30.0f, 0, 3778), // H2 → D1 整體論（護盾）
                new PlannedStatus(76.74, 3, 5, 3003, 20.0f, 0), // H2 → D2 整體論
                new PlannedStatus(76.74, 3, 5, 3365, 30.0f, 0, 3750), // H2 → D2 整體論（護盾）
                new PlannedStatus(76.74, 3, 6, 3003, 20.0f, 0), // H2 → D3 整體論
                new PlannedStatus(76.74, 3, 6, 3365, 30.0f, 0, 3693), // H2 → D3 整體論（護盾）
                new PlannedStatus(76.74, 3, 7, 3003, 20.0f, 0), // H2 → D4 整體論
                new PlannedStatus(76.74, 3, 7, 3365, 30.0f, 0, 3650), // H2 → D4 整體論（護盾）
                new PlannedStatus(77.32, 1, 1, 74, 15.0f, 0), // ST → ST 預警（等級 80）
                new PlannedStatus(77.45, 3, 0, 2643, 15.0f, 0, 13140), // H2 → MT 狀態 2643（Panhaimatinon）
                new PlannedStatus(77.45, 3, 1, 2643, 15.0f, 0, 13140), // H2 → ST 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.12, 3, 3, 2643, 15.0f, 0, 13140), // H2 → H2 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.25, 3, 4, 2643, 15.0f, 0, 13140), // H2 → D1 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.38, 3, 5, 2643, 15.0f, 0, 13140), // H2 → D2 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.47, 3, 7, 2643, 14.0f, 0, 13140), // H2 → D4 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.52, 3, 2, 2643, 15.0f, 0, 13140), // H2 → H1 狀態 2643（Panhaimatinon）
                new PlannedStatus(78.65, 3, 6, 2643, 15.0f, 0, 13140), // H2 → D3 狀態 2643（Panhaimatinon）
                new PlannedStatus(81.98, 7, -1, 1203, 10.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(82.73, 1, 1, 1856, 6.6f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(83.40, 3, 3, 2618, 15.0f, 0), // H2 → H2 堅角清汁
                new PlannedStatus(83.53, 3, 2, 2618, 15.0f, 0), // H2 → H1 堅角清汁
                new PlannedStatus(83.67, 3, 4, 2618, 15.0f, 0), // H2 → D1 堅角清汁
                new PlannedStatus(83.80, 3, 5, 2618, 15.0f, 0), // H2 → D2 堅角清汁
                new PlannedStatus(83.94, 3, 7, 2618, 15.0f, 0), // H2 → D4 堅角清汁
                new PlannedStatus(84.07, 3, 6, 2618, 15.0f, 0), // H2 → D3 堅角清汁
                new PlannedStatus(84.20, 3, 0, 2618, 15.0f, 0), // H2 → MT 堅角清汁
                new PlannedStatus(84.34, 3, 1, 2618, 15.0f, 0), // H2 → ST 堅角清汁
                new PlannedStatus(84.64, 0, 0, 746, 10.0f, 0), // MT → MT 棄明投暗
                new PlannedStatus(85.49, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(86.24, 5, 5, 2697, 30.0f, 0, 1612), // D2 → D2 即興表演結束
                new PlannedStatus(86.38, 5, 7, 2697, 30.0f, 0, 1471), // D2 → D4 即興表演結束
                new PlannedStatus(86.51, 5, 3, 2697, 30.0f, 0, 1468), // D2 → H2 即興表演結束
                new PlannedStatus(86.64, 5, 4, 2697, 30.0f, 0, 1614), // D2 → D1 即興表演結束
                new PlannedStatus(86.78, 5, 2, 2697, 30.0f, 0, 1471), // D2 → H1 即興表演結束
                new PlannedStatus(86.91, 5, 6, 2697, 30.0f, 0, 1464), // D2 → D3 即興表演結束
                new PlannedStatus(86.95, 0, 0, 1178, 7.0f, 0, 9346), // MT → MT 至黑之夜
                new PlannedStatus(87.67, 4, -1, 1195, 10.0f, 0, 0, 8, -1.73), // D1 → 首領 牽制
                new PlannedStatus(90.28, 0, -1, 1193, 10.0f, 0, 0, 8, 0.89), // MT → 首領 雪仇
                new PlannedStatus(90.42, 0, -1, 1193, 10.0f, 0, 0, 8, 1.02), // MT → 首領 雪仇
                new PlannedStatus(90.55, 1, 0, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → MT 聖光幕簾
                new PlannedStatus(90.55, 1, 1, 1362, 30.0f, 0, 0, 8, 1.15), // ST → ST 聖光幕簾
                new PlannedStatus(90.55, 1, 2, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → H1 聖光幕簾
                new PlannedStatus(90.55, 1, 3, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → H2 聖光幕簾
                new PlannedStatus(90.55, 1, 4, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → D1 聖光幕簾
                new PlannedStatus(90.55, 1, 5, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → D2 聖光幕簾
                new PlannedStatus(90.55, 1, 6, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → D3 聖光幕簾
                new PlannedStatus(90.55, 1, 7, 1362, 30.0f, 0, 4637, 8, 1.15), // ST → D4 聖光幕簾
                new PlannedStatus(91.30, 4, 4, 1232, 2.1f, 0, 0, 9, -0.71), // D1 → D1 心眼（等級 80）
                new PlannedStatus(95.88, 2, 1, 1218, 15.0f, 0, 6329), // H1 → ST 神祝禱
                new PlannedStatus(106.13, 3, 4, 2607, 30.0f, 0), // H2 → D1 均衡診斷
                new PlannedStatus(106.13, 3, 4, 2608, 30.0f, 0), // H2 → D1 別離診斷
                new PlannedStatus(108.48, 3, 1, 2619, 14.6f, 0, 0, 10, -0.71), // H2 → ST 寄生清汁
                new PlannedStatus(110.44, 3, 7, 2607, 30.0f, 0, 4721, 10, 1.24), // H2 → D4 均衡診斷
                new PlannedStatus(110.53, 7, 7, 2702, 30.0f, 0, 5887, 10, 1.33), // D4 → D4 守護之光
                new PlannedStatus(111.77, 1, 1, 1856, 6.7f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(112.30, 4, 4, 1232, 4.0f, 0), // D1 → D1 心眼（等級 80）
                new PlannedStatus(121.90, 3, 0, 2609, 30.0f, 0), // H2 → MT 均衡預後
                new PlannedStatus(121.90, 3, 1, 2609, 30.0f, 0), // H2 → ST 均衡預後
                new PlannedStatus(121.90, 3, 2, 2609, 30.0f, 0), // H2 → H1 均衡預後
                new PlannedStatus(121.90, 3, 3, 2609, 30.0f, 0), // H2 → H2 均衡預後
                new PlannedStatus(121.90, 3, 4, 2609, 30.0f, 0), // H2 → D1 均衡預後
                new PlannedStatus(121.90, 3, 5, 2609, 30.0f, 0), // H2 → D2 均衡預後
                new PlannedStatus(121.90, 3, 6, 2609, 30.0f, 0), // H2 → D3 均衡預後
                new PlannedStatus(121.90, 3, 7, 2609, 30.0f, 0), // H2 → D4 均衡預後
            },
            new PlannedCast[]
            {
                new PlannedCast(10.49, 6, 7560, -1), // D3 昏亂
                new PlannedCast(10.94, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(13.25, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(13.38, 0, 7535, -1), // MT 雪仇
                new PlannedCast(14.09, 0, 3643, -1), // MT 技能 3643（Carve and Spit）
                new PlannedCast(17.37, 7, 25799, 7), // D4 守護之光
                new PlannedCast(17.68, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(17.73, 5, 16012, -1), // D2 技能 16012（Shield Samba）
                new PlannedCast(18.66, 4, 7498, 4), // D1 心眼
                new PlannedCast(21.55, 3, 24299, -1), // H2 技能 24299（Ixochole）
                new PlannedCast(21.63, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(23.32, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(27.71, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(28.51, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(32.64, 3, 24291, 5), // H2 均衡診斷
                new PlannedCast(33.58, 0, 3638, 0), // MT 行屍走肉
                new PlannedCast(35.22, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(38.15, 2, 16536, 2), // H1 節制
                new PlannedCast(38.46, 6, 157, 6), // D3 魔罩
                new PlannedCast(41.17, 2, 3570, 5), // H1 技能 3570（Tetragrammaton）
                new PlannedCast(41.88, 2, 16531, 6), // H1 技能 16531（Afflatus Solace）
                new PlannedCast(42.76, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(43.12, 4, 7542, 4), // D1 技能 7542（Bloodbath）
                new PlannedCast(43.29, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(43.43, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(43.65, 2, 140, 0), // H1 技能 140（Benediction）
                new PlannedCast(43.96, 3, 24291, 0), // H2 均衡診斷
                new PlannedCast(49.25, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(49.47, 4, 7498, 4), // D1 心眼
                new PlannedCast(49.74, 3, 24292, -1), // H2 均衡預後
                new PlannedCast(51.08, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(53.12, 1, 7535, -1), // ST 雪仇
                new PlannedCast(53.25, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(54.01, 0, 3636, 0), // MT 暗影牆
                new PlannedCast(54.32, 1, 3542, 1), // ST 盾陣
                new PlannedCast(58.62, 5, 16015, -1), // D2 技能 16015（Curing Waltz）
                new PlannedCast(59.02, 3, 24299, -1), // H2 技能 24299（Ixochole）
                new PlannedCast(60.04, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(60.71, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(60.80, 2, 7432, 1), // H1 神祝禱
                new PlannedCast(61.24, 1, 3542, 1), // ST 盾陣
                new PlannedCast(62.88, 7, 25830, 7), // D4 技能 25830（Rekindle）
                new PlannedCast(64.92, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(70.30, 4, 7498, 4), // D1 心眼
                new PlannedCast(74.12, 0, 3643, -1), // MT 技能 3643（Carve and Spit）
                new PlannedCast(76.74, 3, 24310, -1), // H2 整體論
                new PlannedCast(76.79, 1, 17, 1), // ST 預警
                new PlannedCast(77.85, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(79.94, 0, 3632, -1), // MT 技能 3632（Souleater）
                new PlannedCast(81.36, 7, 7560, -1), // D4 昏亂
                new PlannedCast(82.11, 2, 16531, 1), // H1 技能 16531（Afflatus Solace）
                new PlannedCast(82.60, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(82.73, 1, 3542, 1), // ST 盾陣
                new PlannedCast(83.98, 0, 3634, 0), // MT 棄明投暗
                new PlannedCast(84.87, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(85.53, 5, 25789, -1), // D2 即興表演結束
                new PlannedCast(87.13, 4, 7549, -1), // D1 牽制
                new PlannedCast(89.62, 0, 7535, -1), // MT 雪仇
                new PlannedCast(90.55, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(91.30, 4, 7498, 4), // D1 心眼
                new PlannedCast(93.44, 2, 131, -1), // H1 技能 131（Cure III）
                new PlannedCast(94.46, 3, 24299, -1), // H2 技能 24299（Ixochole）
                new PlannedCast(95.08, 2, 7432, 1), // H1 神祝禱
                new PlannedCast(106.13, 3, 24291, 4), // H2 均衡診斷
                new PlannedCast(107.82, 3, 24303, 1), // H2 寄生清汁
                new PlannedCast(110.44, 3, 24291, 7), // H2 均衡診斷
                new PlannedCast(110.44, 7, 25799, 7), // D4 守護之光
                new PlannedCast(111.28, 2, 3570, 7), // H1 技能 3570（Tetragrammaton）
                new PlannedCast(111.77, 1, 3542, 1), // ST 盾陣
                new PlannedCast(112.30, 4, 7498, 4), // D1 心眼
                new PlannedCast(112.83, 2, 16531, 4), // H1 技能 16531（Afflatus Solace）
                new PlannedCast(113.94, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(115.23, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(119.14, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(121.90, 3, 24292, -1), // H2 均衡預後
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.69, 2, 0, 1398, true, 1001911),
                new PlannedHeal(0.69, 2, 1, 1395, true, 1001911),
                new PlannedHeal(0.69, 2, 2, 2248, true, 1001911),
                new PlannedHeal(0.69, 2, 3, 1380, true, 1001911),
                new PlannedHeal(0.69, 2, 4, 1431, true, 1001911),
                new PlannedHeal(0.69, 2, 5, 1446, true, 1001911),
                new PlannedHeal(0.69, 2, 6, 1439, true, 1001911),
                new PlannedHeal(0.69, 2, 7, 2163, true, 1001911),
                new PlannedHeal(1.22, 3, 0, 1783, true, 1002604),
                new PlannedHeal(3.13, 3, 0, 2852, true, 1002604),
                new PlannedHeal(3.48, 2, 0, 2718, true, 1000158),
                new PlannedHeal(3.66, 2, 0, 2249, true, 1001911),
                new PlannedHeal(3.66, 2, 1, 1394, true, 1001911),
                new PlannedHeal(3.66, 2, 2, 1405, true, 1001911),
                new PlannedHeal(3.66, 2, 3, 1447, true, 1001911),
                new PlannedHeal(3.66, 2, 4, 1404, true, 1001911),
                new PlannedHeal(3.66, 2, 5, 2155, true, 1001911),
                new PlannedHeal(3.66, 2, 6, 1434, true, 1001911),
                new PlannedHeal(3.66, 2, 7, 1452, true, 1001911),
                new PlannedHeal(5.66, 3, 0, 2910, true, 1002604),
                new PlannedHeal(6.50, 2, 0, 2722, true, 1000158),
                new PlannedHeal(6.68, 2, 0, 2179, true, 1001911),
                new PlannedHeal(6.68, 2, 1, 1450, true, 1001911),
                new PlannedHeal(6.68, 2, 2, 1436, true, 1001911),
                new PlannedHeal(6.68, 2, 3, 1446, true, 1001911),
                new PlannedHeal(6.68, 2, 4, 1389, true, 1001911),
                new PlannedHeal(6.68, 2, 5, 1419, true, 1001911),
                new PlannedHeal(6.68, 2, 6, 1446, true, 1001911),
                new PlannedHeal(6.68, 2, 7, 1391, true, 1001911),
                new PlannedHeal(7.96, 0, 0, 465, true, 1302),
                new PlannedHeal(8.27, 3, 0, 1821, true, 1002604),
                new PlannedHeal(9.47, 2, 0, 2737, true, 1000158),
                new PlannedHeal(9.65, 2, 0, 1372, true, 1001911),
                new PlannedHeal(9.65, 2, 1, 2246, true, 1001911),
                new PlannedHeal(9.65, 2, 2, 1384, true, 1001911),
                new PlannedHeal(9.65, 2, 3, 1388, true, 1001911),
                new PlannedHeal(9.65, 2, 4, 1413, true, 1001911),
                new PlannedHeal(9.65, 2, 5, 1413, true, 1001911),
                new PlannedHeal(9.65, 2, 6, 1454, true, 1001911),
                new PlannedHeal(9.65, 2, 7, 1382, true, 1001911),
                new PlannedHeal(10.76, 3, 0, 1754, true, 1002604),
                new PlannedHeal(10.98, 0, 0, 465, true, 1302),
                new PlannedHeal(12.49, 2, 0, 2716, true, 1000158),
                new PlannedHeal(12.67, 2, 0, 1416, true, 1001911),
                new PlannedHeal(12.67, 2, 1, 1386, true, 1001911),
                new PlannedHeal(12.67, 2, 2, 1386, true, 1001911),
                new PlannedHeal(12.67, 2, 3, 1384, true, 1001911),
                new PlannedHeal(12.67, 2, 4, 1401, true, 1001911),
                new PlannedHeal(12.67, 2, 5, 1393, true, 1001911),
                new PlannedHeal(12.67, 2, 6, 1384, true, 1001911),
                new PlannedHeal(12.67, 2, 7, 2180, true, 1001911),
                new PlannedHeal(13.29, 3, 0, 1727, true, 1002604),
                new PlannedHeal(14.00, 0, 0, 465, true, 1302),
                new PlannedHeal(15.46, 3, 0, 1340, true, 1002938),
                new PlannedHeal(15.46, 3, 7, 1419, true, 1002938),
                new PlannedHeal(15.55, 0, 0, 5123, false, 3643),
                new PlannedHeal(15.60, 3, 1, 2120, true, 1002938),
                new PlannedHeal(15.60, 3, 5, 2203, true, 1002938),
                new PlannedHeal(15.64, 3, 0, 4908, true, 1002604),
                new PlannedHeal(15.69, 3, 2, 1406, true, 1002938),
                new PlannedHeal(15.69, 3, 6, 1370, true, 1002938),
                new PlannedHeal(15.78, 3, 4, 1307, true, 1002938),
                new PlannedHeal(15.87, 3, 3, 2280, true, 1002938),
                new PlannedHeal(16.97, 0, 0, 465, true, 1302),
                new PlannedHeal(18.31, 0, 0, 2884, false, 3632),
                new PlannedHeal(18.48, 3, 0, 1392, true, 1002938),
                new PlannedHeal(18.48, 3, 7, 1360, true, 1002938),
                new PlannedHeal(18.57, 3, 1, 1350, true, 1002938),
                new PlannedHeal(18.57, 3, 5, 2181, true, 1002938),
                new PlannedHeal(18.66, 3, 2, 1304, true, 1002938),
                new PlannedHeal(18.66, 3, 6, 1343, true, 1002938),
                new PlannedHeal(18.79, 3, 4, 1307, true, 1002938),
                new PlannedHeal(18.84, 3, 3, 1378, true, 1002938),
                new PlannedHeal(19.15, 3, 0, 2702, true, 1002604),
                new PlannedHeal(19.99, 0, 0, 442, true, 1302),
                new PlannedHeal(21.50, 3, 0, 1381, true, 1002938),
                new PlannedHeal(21.50, 3, 7, 1415, true, 1002938),
                new PlannedHeal(21.59, 3, 1, 1324, true, 1002938),
                new PlannedHeal(21.59, 3, 5, 1362, true, 1002938),
                new PlannedHeal(21.63, 3, 0, 2796, true, 1002604),
                new PlannedHeal(21.68, 3, 2, 1395, true, 1002938),
                new PlannedHeal(21.68, 3, 6, 1395, true, 1002938),
                new PlannedHeal(21.81, 3, 4, 2141, true, 1002938),
                new PlannedHeal(21.86, 3, 3, 2272, true, 1002938),
                new PlannedHeal(22.34, 3, 3, 8034, false, 24299, 2, 1.77),
                new PlannedHeal(22.48, 2, 2, 2465, false, 133, 2, 1.91),
                new PlannedHeal(22.48, 3, 6, 5082, false, 24299, 2, 1.91),
                new PlannedHeal(22.61, 2, 4, 3883, false, 133, 2, 2.04),
                new PlannedHeal(22.61, 3, 2, 5044, false, 24299, 2, 2.04),
                new PlannedHeal(22.74, 2, 7, 3883, false, 133, 2, 2.17),
                new PlannedHeal(22.74, 3, 4, 8088, false, 24299, 2, 2.17),
                new PlannedHeal(22.87, 2, 3, 4007, false, 133, 2, 2.31),
                new PlannedHeal(22.87, 3, 5, 5043, false, 24299, 2, 2.31),
                new PlannedHeal(23.01, 0, 0, 465, true, 1302),
                new PlannedHeal(23.01, 2, 5, 2506, false, 133),
                new PlannedHeal(23.01, 3, 7, 4852, false, 24299),
                new PlannedHeal(23.01, 7, 7, 294, true, 1302),
                new PlannedHeal(23.09, 1, 1, 463, true, 1302),
                new PlannedHeal(23.09, 5, 5, 322, true, 1302),
                new PlannedHeal(23.14, 2, 6, 2561, false, 133),
                new PlannedHeal(23.14, 3, 1, 4907, false, 24299),
                new PlannedHeal(23.19, 2, 2, 294, true, 1302),
                new PlannedHeal(23.19, 6, 6, 292, true, 1302),
                new PlannedHeal(23.27, 2, 1, 2514, false, 133),
                new PlannedHeal(23.27, 3, 0, 8086, false, 24299),
                new PlannedHeal(23.27, 4, 4, 322, true, 1302),
                new PlannedHeal(23.36, 3, 3, 293, true, 1302),
                new PlannedHeal(23.41, 2, 0, 2498, false, 133),
                new PlannedHeal(23.98, 2, 2, 4915, false, 3571),
                new PlannedHeal(24.12, 3, 0, 2705, true, 1002604),
                new PlannedHeal(24.25, 2, 4, 4873, false, 3571),
                new PlannedHeal(24.47, 2, 0, 1503, true, 1000150),
                new PlannedHeal(24.47, 2, 7, 2020, true, 1000150),
                new PlannedHeal(24.47, 3, 0, 1160, true, 1002938),
                new PlannedHeal(24.47, 3, 7, 1559, true, 1002938),
                new PlannedHeal(24.56, 2, 1, 1527, true, 1000150),
                new PlannedHeal(24.56, 2, 5, 1857, true, 1000150),
                new PlannedHeal(24.56, 3, 1, 1179, true, 1002938),
                new PlannedHeal(24.56, 3, 5, 1433, true, 1002938),
                new PlannedHeal(24.65, 2, 2, 1519, true, 1000150),
                new PlannedHeal(24.65, 2, 3, 8027, false, 3571),
                new PlannedHeal(24.65, 2, 6, 1507, true, 1000150),
                new PlannedHeal(24.65, 3, 2, 1172, true, 1002938),
                new PlannedHeal(24.65, 3, 6, 1164, true, 1002938),
                new PlannedHeal(24.79, 2, 4, 1540, true, 1000150),
                new PlannedHeal(24.79, 2, 6, 7830, false, 3571),
                new PlannedHeal(24.79, 3, 4, 1189, true, 1002938),
                new PlannedHeal(24.83, 2, 3, 1515, true, 1000150),
                new PlannedHeal(24.83, 3, 3, 1169, true, 1002938),
                new PlannedHeal(24.92, 2, 1, 4972, false, 3571),
                new PlannedHeal(25.05, 2, 5, 8040, false, 3571),
                new PlannedHeal(25.19, 2, 0, 7692, false, 3571),
                new PlannedHeal(26.16, 2, 2, 294, true, 1302),
                new PlannedHeal(26.61, 3, 0, 1586, true, 1002604),
                new PlannedHeal(27.49, 2, 0, 1930, true, 1000150),
                new PlannedHeal(27.49, 2, 7, 1893, true, 1000150),
                new PlannedHeal(27.49, 3, 0, 1490, true, 1002938),
                new PlannedHeal(27.49, 3, 7, 1462, true, 1002938),
                new PlannedHeal(27.58, 2, 1, 1923, true, 1000150),
                new PlannedHeal(27.58, 2, 5, 1553, true, 1000150),
                new PlannedHeal(27.58, 3, 1, 1484, true, 1002938),
                new PlannedHeal(27.58, 3, 5, 1198, true, 1002938),
                new PlannedHeal(27.67, 2, 2, 1489, true, 1000150),
                new PlannedHeal(27.67, 2, 6, 1454, true, 1000150),
                new PlannedHeal(27.67, 3, 2, 1149, true, 1002938),
                new PlannedHeal(27.67, 3, 6, 1123, true, 1002938),
                new PlannedHeal(27.80, 2, 4, 1896, true, 1000150),
                new PlannedHeal(27.80, 3, 4, 1463, true, 1002938),
                new PlannedHeal(27.85, 2, 3, 1457, true, 1000150),
                new PlannedHeal(27.85, 3, 3, 1125, true, 1002938),
                new PlannedHeal(28.38, 0, 0, 2843, false, 3632),
                new PlannedHeal(29.00, 0, 0, 465, true, 1302),
                new PlannedHeal(29.09, 1, 1, 463, true, 1302),
                new PlannedHeal(30.24, 3, 0, 2563, true, 1002604),
                new PlannedHeal(30.51, 2, 0, 2090, true, 1000150),
                new PlannedHeal(30.51, 2, 0, 3291, true, 1000158),
                new PlannedHeal(30.51, 2, 7, 1270, true, 1000150),
                new PlannedHeal(30.60, 2, 1, 1256, true, 1000150),
                new PlannedHeal(30.60, 2, 5, 1311, true, 1000150),
                new PlannedHeal(30.69, 2, 2, 1233, true, 1000150),
                new PlannedHeal(30.69, 2, 6, 1305, true, 1000150),
                new PlannedHeal(30.82, 2, 4, 1920, true, 1000150),
                new PlannedHeal(30.86, 2, 3, 1280, true, 1000150),
                new PlannedHeal(31.98, 0, 0, 465, true, 1302),
                new PlannedHeal(32.06, 1, 1, 463, true, 1302),
                new PlannedHeal(33.31, 3, 5, 3826, false, 24291),
                new PlannedHeal(33.49, 2, 0, 1485, true, 1000150),
                new PlannedHeal(33.49, 2, 0, 2337, true, 1000158),
                new PlannedHeal(33.49, 2, 7, 1338, true, 1000150),
                new PlannedHeal(33.58, 2, 1, 1232, true, 1000150),
                new PlannedHeal(33.58, 2, 5, 1315, true, 1000150),
                new PlannedHeal(33.67, 2, 2, 1259, true, 1000150),
                new PlannedHeal(33.67, 2, 6, 1986, true, 1000150),
                new PlannedHeal(33.80, 2, 4, 1284, true, 1000150),
                new PlannedHeal(33.84, 2, 3, 1336, true, 1000150),
                new PlannedHeal(35.00, 0, 0, 465, true, 1302),
                new PlannedHeal(35.09, 1, 1, 463, true, 1302),
                new PlannedHeal(35.84, 0, 0, 2866, false, 3632, 3, -0.62),
                new PlannedHeal(35.93, 3, 0, 1604, true, 1002604),
                new PlannedHeal(36.51, 2, 0, 1550, true, 1000150),
                new PlannedHeal(36.51, 2, 0, 2439, true, 1000158),
                new PlannedHeal(36.51, 2, 7, 1321, true, 1000150),
                new PlannedHeal(36.59, 2, 1, 1222, true, 1000150),
                new PlannedHeal(36.59, 2, 5, 1258, true, 1000150),
                new PlannedHeal(36.68, 2, 2, 1332, true, 1000150),
                new PlannedHeal(36.68, 2, 6, 2023, true, 1000150),
                new PlannedHeal(36.82, 2, 4, 1335, true, 1000150),
                new PlannedHeal(36.86, 2, 3, 1252, true, 1000150),
                new PlannedHeal(37.97, 0, 0, 465, true, 1302),
                new PlannedHeal(37.97, 7, 7, 294, true, 1302),
                new PlannedHeal(38.06, 1, 1, 463, true, 1302),
                new PlannedHeal(38.15, 2, 2, 294, true, 1302),
                new PlannedHeal(38.15, 6, 6, 292, true, 1302),
                new PlannedHeal(38.28, 4, 4, 322, true, 1302),
                new PlannedHeal(38.33, 3, 3, 293, true, 1302),
                new PlannedHeal(39.31, 3, 0, 1629, true, 1002604),
                new PlannedHeal(39.48, 2, 0, 4008, true, 1000158),
                new PlannedHeal(40.86, 0, 0, 14052, false, 1000811, 4, 2.31),
                new PlannedHeal(40.99, 0, 0, 465, true, 1302),
                new PlannedHeal(40.99, 7, 7, 294, true, 1302),
                new PlannedHeal(41.08, 1, 1, 463, true, 1302),
                new PlannedHeal(41.08, 5, 5, 322, true, 1302),
                new PlannedHeal(41.17, 2, 2, 294, true, 1302),
                new PlannedHeal(41.17, 6, 6, 292, true, 1302),
                new PlannedHeal(41.30, 4, 4, 322, true, 1302),
                new PlannedHeal(41.34, 3, 3, 293, true, 1302),
                new PlannedHeal(41.70, 2, 5, 13828, false, 3570, 5, -1.99),
                new PlannedHeal(42.41, 2, 6, 10682, false, 16531, 5, -1.29),
                new PlannedHeal(42.50, 2, 0, 2484, true, 1000158),
                new PlannedHeal(42.85, 3, 3, 1564, true, 1002620),
                new PlannedHeal(43.43, 0, 0, 14238, false, 1000811, 5, -0.27),
                new PlannedHeal(43.43, 0, 0, 2769, false, 1000811, 5, -0.27),
                new PlannedHeal(44.00, 0, 0, 465, true, 1302),
                new PlannedHeal(44.00, 7, 7, 294, true, 1302),
                new PlannedHeal(44.09, 1, 1, 463, true, 1302),
                new PlannedHeal(44.09, 5, 5, 322, true, 1302),
                new PlannedHeal(44.18, 2, 2, 294, true, 1302),
                new PlannedHeal(44.18, 6, 6, 292, true, 1302),
                new PlannedHeal(44.32, 2, 0, 46503, false, 140, 5, 0.62),
                new PlannedHeal(44.32, 4, 4, 322, true, 1302),
                new PlannedHeal(44.36, 3, 3, 293, true, 1302),
                new PlannedHeal(44.63, 3, 0, 4159, false, 24291, 5, 0.93),
                new PlannedHeal(45.16, 4, 4, 857, false, 1000084, 5, 1.47),
                new PlannedHeal(45.47, 2, 0, 3434, true, 1000158),
                new PlannedHeal(45.47, 3, 0, 1991, true, 1002620),
                new PlannedHeal(45.47, 3, 0, 1531, true, 1002938),
                new PlannedHeal(45.47, 3, 7, 1618, true, 1002620),
                new PlannedHeal(45.47, 3, 7, 1368, true, 1002938),
                new PlannedHeal(45.56, 3, 1, 2037, true, 1002620),
                new PlannedHeal(45.56, 3, 1, 1723, true, 1002938),
                new PlannedHeal(45.56, 3, 5, 2111, true, 1002620),
                new PlannedHeal(45.56, 3, 5, 1785, true, 1002938),
                new PlannedHeal(45.65, 3, 2, 2095, true, 1002620),
                new PlannedHeal(45.65, 3, 2, 1772, true, 1002938),
                new PlannedHeal(45.65, 3, 6, 1552, true, 1002620),
                new PlannedHeal(45.65, 3, 6, 1195, true, 1002938),
                new PlannedHeal(45.78, 3, 4, 1647, true, 1002620),
                new PlannedHeal(45.78, 3, 4, 1394, true, 1002938),
                new PlannedHeal(45.83, 3, 3, 1652, true, 1002620),
                new PlannedHeal(45.83, 3, 3, 1397, true, 1002938),
                new PlannedHeal(46.09, 4, 4, 342, false, 1000084),
                new PlannedHeal(46.98, 7, 7, 294, true, 1302),
                new PlannedHeal(47.07, 1, 1, 463, true, 1302),
                new PlannedHeal(47.07, 5, 5, 322, true, 1302),
                new PlannedHeal(47.16, 2, 2, 294, true, 1302),
                new PlannedHeal(47.16, 6, 6, 292, true, 1302),
                new PlannedHeal(47.29, 4, 4, 322, true, 1302),
                new PlannedHeal(47.34, 3, 3, 293, true, 1302),
                new PlannedHeal(47.43, 4, 4, 723, false, 1000084),
                new PlannedHeal(48.40, 4, 4, 279, false, 1000084),
                new PlannedHeal(48.41, 3, 0, 2798, true, 1002604),
                new PlannedHeal(48.49, 3, 0, 2194, true, 1002620),
                new PlannedHeal(48.49, 3, 0, 1688, true, 1002938),
                new PlannedHeal(48.49, 3, 7, 2154, true, 1002620),
                new PlannedHeal(48.49, 3, 7, 1822, true, 1002938),
                new PlannedHeal(48.58, 3, 1, 2092, true, 1002620),
                new PlannedHeal(48.58, 3, 1, 1770, true, 1002938),
                new PlannedHeal(48.58, 3, 5, 1618, true, 1002620),
                new PlannedHeal(48.58, 3, 5, 1368, true, 1002938),
                new PlannedHeal(48.67, 3, 2, 1646, true, 1002620),
                new PlannedHeal(48.67, 3, 2, 1393, true, 1002938),
                new PlannedHeal(48.67, 3, 6, 1589, true, 1002620),
                new PlannedHeal(48.67, 3, 6, 1222, true, 1002938),
                new PlannedHeal(48.80, 3, 4, 2571, true, 1002620),
                new PlannedHeal(48.80, 3, 4, 2174, true, 1002938),
                new PlannedHeal(48.85, 3, 3, 1621, true, 1002620),
                new PlannedHeal(48.85, 3, 3, 1372, true, 1002938),
                new PlannedHeal(49.38, 4, 4, 931, false, 1000084),
                new PlannedHeal(50.01, 7, 7, 294, true, 1302),
                new PlannedHeal(50.10, 1, 1, 463, true, 1302),
                new PlannedHeal(50.10, 2, 2, 3359, false, 133),
                new PlannedHeal(50.10, 5, 5, 322, true, 1302),
                new PlannedHeal(50.18, 2, 2, 294, true, 1302),
                new PlannedHeal(50.19, 6, 6, 292, true, 1302),
                new PlannedHeal(50.23, 2, 3, 5152, false, 133),
                new PlannedHeal(50.32, 4, 4, 322, true, 1302),
                new PlannedHeal(50.36, 2, 0, 3360, false, 133),
                new PlannedHeal(50.36, 3, 3, 293, true, 1302),
                new PlannedHeal(50.50, 2, 7, 3220, false, 133),
                new PlannedHeal(50.63, 2, 1, 5317, false, 133),
                new PlannedHeal(50.67, 3, 3, 1365, false, 24292),
                new PlannedHeal(50.72, 4, 4, 360, false, 1000084),
                new PlannedHeal(50.76, 2, 4, 5254, false, 133),
                new PlannedHeal(50.81, 3, 2, 1347, false, 24292),
                new PlannedHeal(50.90, 2, 5, 5024, false, 133),
                new PlannedHeal(50.94, 3, 0, 2158, false, 24292),
                new PlannedHeal(51.03, 2, 6, 3336, false, 133),
                new PlannedHeal(51.08, 3, 7, 2173, false, 24292),
                new PlannedHeal(51.21, 3, 1, 2157, false, 24292),
                new PlannedHeal(51.34, 3, 4, 1343, false, 24292),
                new PlannedHeal(51.48, 2, 0, 2408, true, 1000150),
                new PlannedHeal(51.48, 2, 7, 1940, true, 1000150),
                new PlannedHeal(51.48, 3, 0, 1789, true, 1002620),
                new PlannedHeal(51.48, 3, 0, 1377, true, 1002938),
                new PlannedHeal(51.48, 3, 5, 1326, false, 24292),
                new PlannedHeal(51.48, 3, 7, 1441, true, 1002620),
                new PlannedHeal(51.48, 3, 7, 1219, true, 1002938),
                new PlannedHeal(51.57, 2, 1, 2132, true, 1000150),
                new PlannedHeal(51.57, 2, 1, 3774, true, 1000158),
                new PlannedHeal(51.57, 2, 5, 2335, true, 1000150),
                new PlannedHeal(51.57, 3, 1, 1584, true, 1002620),
                new PlannedHeal(51.57, 3, 1, 1340, true, 1002938),
                new PlannedHeal(51.57, 3, 5, 1734, true, 1002620),
                new PlannedHeal(51.57, 3, 5, 1467, true, 1002938),
                new PlannedHeal(51.61, 3, 6, 1381, false, 24292),
                new PlannedHeal(51.66, 2, 2, 1996, true, 1000150),
                new PlannedHeal(51.66, 2, 6, 1957, true, 1000150),
                new PlannedHeal(51.66, 3, 2, 1483, true, 1002620),
                new PlannedHeal(51.66, 3, 2, 1254, true, 1002938),
                new PlannedHeal(51.66, 3, 6, 1454, true, 1002620),
                new PlannedHeal(51.66, 3, 6, 1119, true, 1002938),
                new PlannedHeal(51.79, 2, 4, 1929, true, 1000150),
                new PlannedHeal(51.79, 3, 4, 1433, true, 1002620),
                new PlannedHeal(51.79, 3, 4, 1212, true, 1002938),
                new PlannedHeal(51.83, 2, 3, 2441, true, 1000150),
                new PlannedHeal(51.83, 3, 3, 1815, true, 1002620),
                new PlannedHeal(51.83, 3, 3, 1535, true, 1002938),
                new PlannedHeal(52.99, 0, 0, 465, true, 1302),
                new PlannedHeal(52.99, 7, 7, 294, true, 1302),
                new PlannedHeal(53.03, 4, 4, 216, false, 1000084),
                new PlannedHeal(53.08, 1, 1, 442, true, 1302),
                new PlannedHeal(53.08, 5, 5, 322, true, 1302),
                new PlannedHeal(53.16, 2, 2, 294, true, 1302),
                new PlannedHeal(53.16, 6, 6, 292, true, 1302),
                new PlannedHeal(53.30, 4, 4, 322, true, 1302),
                new PlannedHeal(53.34, 3, 3, 293, true, 1302),
                new PlannedHeal(53.74, 3, 0, 2638, true, 1002604),
                new PlannedHeal(53.74, 4, 4, 752, false, 1000084),
                new PlannedHeal(53.88, 0, 0, 3176, false, 3632),
                new PlannedHeal(54.28, 4, 4, 808, false, 1000084),
                new PlannedHeal(54.50, 2, 0, 2007, true, 1000150),
                new PlannedHeal(54.50, 2, 7, 1948, true, 1000150),
                new PlannedHeal(54.50, 3, 0, 1491, true, 1002620),
                new PlannedHeal(54.50, 3, 0, 1147, true, 1002938),
                new PlannedHeal(54.50, 3, 7, 1448, true, 1002620),
                new PlannedHeal(54.50, 3, 7, 1225, true, 1002938),
                new PlannedHeal(54.59, 2, 1, 1933, true, 1000150),
                new PlannedHeal(54.59, 2, 1, 3423, true, 1000158),
                new PlannedHeal(54.59, 2, 5, 2309, true, 1000150),
                new PlannedHeal(54.59, 3, 1, 1437, true, 1002620),
                new PlannedHeal(54.59, 3, 1, 1215, true, 1002938),
                new PlannedHeal(54.59, 3, 5, 1716, true, 1002620),
                new PlannedHeal(54.59, 3, 5, 1451, true, 1002938),
                new PlannedHeal(54.68, 2, 2, 1935, true, 1000150),
                new PlannedHeal(54.68, 2, 6, 2267, true, 1000150),
                new PlannedHeal(54.68, 3, 2, 1437, true, 1002620),
                new PlannedHeal(54.68, 3, 2, 1216, true, 1002938),
                new PlannedHeal(54.68, 3, 6, 1684, true, 1002620),
                new PlannedHeal(54.68, 3, 6, 1296, true, 1002938),
                new PlannedHeal(54.81, 2, 4, 2012, true, 1000150),
                new PlannedHeal(54.81, 3, 4, 1495, true, 1002620),
                new PlannedHeal(54.81, 3, 4, 1265, true, 1002938),
                new PlannedHeal(54.85, 2, 3, 1908, true, 1000150),
                new PlannedHeal(54.85, 3, 3, 1417, true, 1002620),
                new PlannedHeal(54.85, 3, 3, 1199, true, 1002938),
                new PlannedHeal(56.00, 0, 0, 465, true, 1302),
                new PlannedHeal(56.09, 5, 5, 322, true, 1302),
                new PlannedHeal(56.18, 2, 2, 161, true, 1302),
                new PlannedHeal(56.18, 6, 6, 292, true, 1302),
                new PlannedHeal(56.22, 3, 0, 2547, true, 1002604),
                new PlannedHeal(56.36, 3, 3, 293, true, 1302),
                new PlannedHeal(56.49, 4, 4, 3371, false, 1000084, 6, -1.20),
                new PlannedHeal(57.47, 2, 0, 1983, true, 1000150),
                new PlannedHeal(57.47, 2, 7, 1940, true, 1000150),
                new PlannedHeal(57.47, 3, 0, 1473, true, 1002620),
                new PlannedHeal(57.47, 3, 0, 1133, true, 1002938),
                new PlannedHeal(57.47, 3, 7, 1441, true, 1002620),
                new PlannedHeal(57.47, 3, 7, 1219, true, 1002938),
                new PlannedHeal(57.55, 2, 1, 2369, true, 1000150),
                new PlannedHeal(57.55, 2, 1, 4193, true, 1000158),
                new PlannedHeal(57.55, 2, 5, 2759, true, 1000150),
                new PlannedHeal(57.55, 3, 1, 1759, true, 1002620),
                new PlannedHeal(57.55, 3, 1, 1488, true, 1002938),
                new PlannedHeal(57.55, 3, 5, 2049, true, 1002620),
                new PlannedHeal(57.55, 3, 5, 1734, true, 1002938),
                new PlannedHeal(57.64, 2, 2, 1945, true, 1000150),
                new PlannedHeal(57.64, 2, 6, 2659, true, 1000150),
                new PlannedHeal(57.64, 3, 2, 1445, true, 1002620),
                new PlannedHeal(57.64, 3, 2, 1222, true, 1002938),
                new PlannedHeal(57.64, 3, 6, 1976, true, 1002620),
                new PlannedHeal(57.64, 3, 6, 1520, true, 1002938),
                new PlannedHeal(57.78, 2, 4, 1962, true, 1000150),
                new PlannedHeal(57.78, 3, 4, 1458, true, 1002620),
                new PlannedHeal(57.78, 3, 4, 1233, true, 1002938),
                new PlannedHeal(57.78, 4, 4, 3226, false, 1000084, 6, 0.09),
                new PlannedHeal(57.86, 2, 3, 1920, true, 1000150),
                new PlannedHeal(57.86, 3, 3, 1207, true, 1002938),
                new PlannedHeal(58.49, 4, 4, 261, false, 1000084, 6, 0.80),
                new PlannedHeal(58.93, 3, 0, 1591, true, 1002604),
                new PlannedHeal(58.97, 0, 0, 465, true, 1302),
                new PlannedHeal(58.97, 7, 7, 294, true, 1302),
                new PlannedHeal(59.06, 1, 1, 463, true, 1302),
                new PlannedHeal(59.06, 5, 5, 322, true, 1302),
                new PlannedHeal(59.15, 2, 2, 294, true, 1302),
                new PlannedHeal(59.15, 6, 6, 292, true, 1302),
                new PlannedHeal(59.20, 5, 5, 2840, false, 16015, 6, 1.51),
                new PlannedHeal(59.28, 4, 4, 322, true, 1302),
                new PlannedHeal(59.33, 3, 3, 293, true, 1302),
                new PlannedHeal(59.33, 5, 4, 2952, false, 16015, 6, 1.64),
                new PlannedHeal(59.46, 5, 3, 2927, false, 16015, 6, 1.78),
                new PlannedHeal(59.60, 5, 6, 4504, false, 16015, 6, 1.91),
                new PlannedHeal(59.73, 5, 2, 2887, false, 16015, 6, 2.04),
                new PlannedHeal(59.77, 3, 3, 5072, false, 24299, 6, 2.09),
                new PlannedHeal(59.82, 4, 4, 840, false, 1000084, 6, 2.13),
                new PlannedHeal(59.86, 5, 7, 2816, false, 16015, 6, 2.18),
                new PlannedHeal(59.91, 3, 4, 5034, false, 24299, 6, 2.22),
                new PlannedHeal(60.00, 5, 6, 2820, false, 16015),
                new PlannedHeal(60.04, 3, 2, 4818, false, 24299),
                new PlannedHeal(60.13, 5, 5, 2897, false, 16015),
                new PlannedHeal(60.17, 3, 6, 7901, false, 24299),
                new PlannedHeal(60.26, 5, 4, 2897, false, 16015),
                new PlannedHeal(60.31, 3, 5, 4920, false, 24299),
                new PlannedHeal(60.40, 5, 3, 2931, false, 16015),
                new PlannedHeal(60.44, 3, 7, 4846, false, 24299),
                new PlannedHeal(60.48, 2, 0, 1693, true, 1000150),
                new PlannedHeal(60.48, 2, 7, 1688, true, 1000150),
                new PlannedHeal(60.53, 5, 2, 2923, false, 16015),
                new PlannedHeal(60.57, 2, 1, 1873, true, 1000150),
                new PlannedHeal(60.57, 2, 1, 3316, true, 1000158),
                new PlannedHeal(60.57, 2, 5, 2634, true, 1000150),
                new PlannedHeal(60.57, 3, 0, 5032, false, 24299),
                new PlannedHeal(60.62, 2, 2, 3714, false, 16534),
                new PlannedHeal(60.62, 2, 2, 2476, true, 1001219),
                new PlannedHeal(60.66, 2, 2, 1769, true, 1000150),
                new PlannedHeal(60.66, 2, 6, 1733, true, 1000150),
                new PlannedHeal(60.66, 5, 7, 2865, false, 16015),
                new PlannedHeal(60.71, 3, 1, 8157, false, 24299),
                new PlannedHeal(60.75, 2, 3, 5794, false, 16534),
                new PlannedHeal(60.75, 2, 3, 2528, true, 1001219),
                new PlannedHeal(60.80, 2, 4, 1618, true, 1000150),
                new PlannedHeal(60.84, 2, 3, 1686, true, 1000150),
                new PlannedHeal(60.88, 2, 4, 2447, true, 1001219),
                new PlannedHeal(61.02, 2, 6, 2652, true, 1001219),
                new PlannedHeal(61.15, 2, 5, 5848, false, 16534),
                new PlannedHeal(61.15, 2, 5, 2701, true, 1001219),
                new PlannedHeal(61.28, 2, 7, 3673, false, 16534),
                new PlannedHeal(61.28, 2, 7, 2470, true, 1001219),
                new PlannedHeal(61.37, 0, 0, 2775, false, 3632),
                new PlannedHeal(61.42, 2, 0, 3789, false, 16534),
                new PlannedHeal(61.42, 2, 0, 2659, true, 1001219),
                new PlannedHeal(61.55, 2, 1, 3758, false, 16534),
                new PlannedHeal(61.55, 2, 1, 4041, true, 1001219),
                new PlannedHeal(61.99, 3, 0, 1593, true, 1002604),
                new PlannedHeal(62.08, 1, 1, 463, true, 1302),
                new PlannedHeal(63.50, 2, 0, 1663, true, 1000150),
                new PlannedHeal(63.50, 2, 7, 1624, true, 1000150),
                new PlannedHeal(63.59, 2, 1, 2160, true, 1000150),
                new PlannedHeal(63.59, 2, 1, 3825, true, 1000158),
                new PlannedHeal(63.59, 2, 5, 1751, true, 1000150),
                new PlannedHeal(63.68, 2, 2, 1768, true, 1000150),
                new PlannedHeal(63.68, 2, 6, 2554, true, 1000150),
                new PlannedHeal(63.81, 2, 4, 1781, true, 1000150),
                new PlannedHeal(63.86, 2, 3, 2573, true, 1000150),
                new PlannedHeal(63.90, 3, 0, 2557, true, 1002604),
                new PlannedHeal(63.90, 7, 7, 3667, false, 25830),
                new PlannedHeal(64.97, 0, 0, 465, true, 1302),
                new PlannedHeal(65.72, 2, 2, 4888, false, 3571),
                new PlannedHeal(66.39, 2, 7, 7885, false, 3571),
                new PlannedHeal(66.48, -1, 0, 758, true, 1001868),
                new PlannedHeal(66.48, -1, 7, 1107, true, 1001868),
                new PlannedHeal(66.56, -1, 1, 997, true, 1001868),
                new PlannedHeal(66.56, -1, 5, 1195, true, 1001868),
                new PlannedHeal(66.56, 2, 1, 5271, true, 1000158),
                new PlannedHeal(66.65, -1, 2, 703, true, 1001868),
                new PlannedHeal(66.65, -1, 6, 708, true, 1001868),
                new PlannedHeal(66.65, 2, 0, 5103, false, 3571),
                new PlannedHeal(66.79, -1, 4, 704, true, 1001868),
                new PlannedHeal(66.79, 2, 1, 4988, false, 3571),
                new PlannedHeal(66.83, -1, 3, 732, true, 1001868),
                new PlannedHeal(67.41, 3, 0, 1637, true, 1002604),
                new PlannedHeal(67.99, 0, 0, 465, true, 1302),
                new PlannedHeal(69.50, -1, 0, 731, true, 1001868),
                new PlannedHeal(69.50, -1, 7, 1214, true, 1001868),
                new PlannedHeal(69.59, -1, 1, 710, true, 1001868),
                new PlannedHeal(69.59, -1, 5, 769, true, 1001868),
                new PlannedHeal(69.68, -1, 2, 730, true, 1001868),
                new PlannedHeal(69.68, -1, 6, 750, true, 1001868),
                new PlannedHeal(69.72, 3, 0, 1644, true, 1002604),
                new PlannedHeal(69.81, -1, 4, 696, true, 1001868),
                new PlannedHeal(69.85, -1, 3, 762, true, 1001868),
                new PlannedHeal(70.97, 0, 0, 465, true, 1302),
                new PlannedHeal(71.28, 4, 4, 322, true, 1302),
                new PlannedHeal(71.37, 3, 3, 293, true, 1302),
                new PlannedHeal(72.48, -1, 0, 722, true, 1001868),
                new PlannedHeal(72.48, -1, 7, 730, true, 1001868),
                new PlannedHeal(72.56, -1, 1, 726, true, 1001868),
                new PlannedHeal(72.56, -1, 5, 1165, true, 1001868),
                new PlannedHeal(72.65, -1, 2, 752, true, 1001868),
                new PlannedHeal(72.65, -1, 6, 726, true, 1001868),
                new PlannedHeal(72.65, 3, 0, 2598, true, 1002604),
                new PlannedHeal(72.79, -1, 4, 766, true, 1001868),
                new PlannedHeal(72.83, -1, 3, 706, true, 1001868),
                new PlannedHeal(73.98, 0, 0, 465, true, 1302),
                new PlannedHeal(73.98, 7, 7, 294, true, 1302),
                new PlannedHeal(74.07, 1, 1, 463, true, 1302),
                new PlannedHeal(74.07, 5, 5, 322, true, 1302),
                new PlannedHeal(74.16, 2, 2, 294, true, 1302),
                new PlannedHeal(74.16, 6, 6, 292, true, 1302),
                new PlannedHeal(74.30, 4, 4, 322, true, 1302),
                new PlannedHeal(74.34, 3, 3, 293, true, 1302),
                new PlannedHeal(74.74, 3, 0, 2551, true, 1002604),
                new PlannedHeal(75.50, -1, 0, 705, true, 1001868),
                new PlannedHeal(75.50, -1, 7, 721, true, 1001868),
                new PlannedHeal(75.50, 7, 7, 1986, true, 1002705),
                new PlannedHeal(75.59, -1, 1, 1200, true, 1001868),
                new PlannedHeal(75.59, -1, 5, 1195, true, 1001868),
                new PlannedHeal(75.59, 0, 0, 7764, false, 3643),
                new PlannedHeal(75.67, -1, 2, 766, true, 1001868),
                new PlannedHeal(75.67, -1, 6, 740, true, 1001868),
                new PlannedHeal(75.81, -1, 4, 707, true, 1001868),
                new PlannedHeal(75.85, -1, 3, 700, true, 1001868),
                new PlannedHeal(76.97, 7, 7, 294, true, 1302),
                new PlannedHeal(77.10, 1, 1, 463, true, 1302),
                new PlannedHeal(77.10, 5, 5, 322, true, 1302),
                new PlannedHeal(77.19, 2, 2, 294, true, 1302),
                new PlannedHeal(77.19, 6, 6, 292, true, 1302),
                new PlannedHeal(77.23, 3, 0, 1614, true, 1002604),
                new PlannedHeal(77.28, 4, 4, 322, true, 1302),
                new PlannedHeal(77.36, 3, 3, 293, true, 1302),
                new PlannedHeal(77.41, 3, 3, 5762, false, 24310),
                new PlannedHeal(77.54, 3, 5, 3750, false, 24310),
                new PlannedHeal(77.67, 3, 2, 3663, false, 24310),
                new PlannedHeal(77.81, 3, 6, 3693, false, 24310),
                new PlannedHeal(77.94, 3, 4, 3778, false, 24310),
                new PlannedHeal(78.07, 3, 0, 3828, false, 24310),
                new PlannedHeal(78.21, 3, 7, 3650, false, 24310),
                new PlannedHeal(78.34, 3, 1, 3817, false, 24310),
                new PlannedHeal(78.47, -1, 0, 754, true, 1001868),
                new PlannedHeal(78.47, -1, 7, 729, true, 1001868),
                new PlannedHeal(78.47, 7, 7, 2009, true, 1002705),
                new PlannedHeal(78.56, -1, 1, 715, true, 1001868),
                new PlannedHeal(78.56, -1, 5, 751, true, 1001868),
                new PlannedHeal(78.65, -1, 2, 1146, true, 1001868),
                new PlannedHeal(78.65, -1, 6, 1176, true, 1001868),
                new PlannedHeal(78.69, 2, 2, 2459, false, 133),
                new PlannedHeal(78.78, -1, 4, 698, true, 1001868),
                new PlannedHeal(78.83, -1, 3, 746, true, 1001868),
                new PlannedHeal(78.83, 2, 6, 2492, false, 133),
                new PlannedHeal(78.96, 2, 4, 2494, false, 133),
                new PlannedHeal(79.09, 2, 3, 2470, false, 133),
                new PlannedHeal(79.23, 2, 5, 2487, false, 133),
                new PlannedHeal(79.36, 2, 7, 2527, false, 133),
                new PlannedHeal(79.49, 2, 0, 2508, false, 133),
                new PlannedHeal(79.63, 2, 1, 2450, false, 133),
                new PlannedHeal(79.85, 2, 0, 1427, true, 1001911),
                new PlannedHeal(79.85, 2, 1, 1438, true, 1001911),
                new PlannedHeal(79.85, 2, 2, 1378, true, 1001911),
                new PlannedHeal(79.85, 2, 3, 1377, true, 1001911),
                new PlannedHeal(79.85, 2, 4, 1402, true, 1001911),
                new PlannedHeal(79.85, 2, 5, 2207, true, 1001911),
                new PlannedHeal(79.85, 2, 6, 1398, true, 1001911),
                new PlannedHeal(79.85, 2, 7, 1434, true, 1001911),
                new PlannedHeal(79.98, 0, 0, 465, true, 1302),
                new PlannedHeal(79.98, 7, 7, 294, true, 1302),
                new PlannedHeal(80.07, 1, 1, 463, true, 1302),
                new PlannedHeal(80.07, 5, 5, 322, true, 1302),
                new PlannedHeal(80.16, 6, 6, 292, true, 1302),
                new PlannedHeal(80.16, 3, 0, 1808, true, 1002604),
                new PlannedHeal(80.29, 4, 4, 322, true, 1302),
                new PlannedHeal(80.34, 3, 3, 293, true, 1302),
                new PlannedHeal(81.49, -1, 0, 673, true, 1001868),
                new PlannedHeal(81.49, -1, 7, 779, true, 1001868),
                new PlannedHeal(81.49, 2, 0, 1634, true, 1000150),
                new PlannedHeal(81.49, 2, 7, 1893, true, 1000150),
                new PlannedHeal(81.49, 7, 7, 2145, true, 1002705),
                new PlannedHeal(81.58, -1, 1, 588, true, 1001868),
                new PlannedHeal(81.58, -1, 5, 680, true, 1001868),
                new PlannedHeal(81.58, 2, 1, 1430, true, 1000150),
                new PlannedHeal(81.58, 2, 5, 1651, true, 1000150),
                new PlannedHeal(81.67, -1, 2, 598, true, 1001868),
                new PlannedHeal(81.67, -1, 6, 569, true, 1001868),
                new PlannedHeal(81.67, 2, 0, 1388, true, 1001911),
                new PlannedHeal(81.67, 2, 1, 1382, true, 1001911),
                new PlannedHeal(81.67, 2, 2, 1453, true, 1000150),
                new PlannedHeal(81.67, 2, 2, 1395, true, 1001911),
                new PlannedHeal(81.67, 2, 3, 2215, true, 1001911),
                new PlannedHeal(81.67, 2, 4, 2188, true, 1001911),
                new PlannedHeal(81.67, 2, 5, 1439, true, 1001911),
                new PlannedHeal(81.67, 2, 6, 1384, true, 1000150),
                new PlannedHeal(81.67, 2, 6, 1439, true, 1001911),
                new PlannedHeal(81.67, 2, 7, 1447, true, 1001911),
                new PlannedHeal(81.80, -1, 4, 594, true, 1001868),
                new PlannedHeal(81.80, 2, 4, 1443, true, 1000150),
                new PlannedHeal(81.85, -1, 3, 611, true, 1001868),
                new PlannedHeal(81.85, 2, 3, 1484, true, 1000150),
                new PlannedHeal(82.64, 2, 1, 9637, false, 16531),
                new PlannedHeal(82.64, 3, 0, 2899, true, 1002604),
                new PlannedHeal(83.00, 0, 0, 465, true, 1302),
                new PlannedHeal(83.09, 1, 1, 463, true, 1302),
                new PlannedHeal(83.09, 5, 5, 322, true, 1302),
                new PlannedHeal(83.18, 2, 2, 294, true, 1302),
                new PlannedHeal(83.18, 6, 6, 292, true, 1302),
                new PlannedHeal(83.31, 4, 4, 322, true, 1302),
                new PlannedHeal(83.36, 3, 3, 293, true, 1302),
                new PlannedHeal(84.47, -1, 0, 631, true, 1001868),
                new PlannedHeal(84.47, -1, 7, 899, true, 1001868),
                new PlannedHeal(84.47, 2, 0, 1533, true, 1000150),
                new PlannedHeal(84.47, 2, 7, 2185, true, 1000150),
                new PlannedHeal(84.47, 3, 0, 1184, true, 1002938),
                new PlannedHeal(84.47, 3, 7, 1687, true, 1002938),
                new PlannedHeal(84.47, 7, 7, 2475, true, 1002705),
                new PlannedHeal(84.56, -1, 1, 643, true, 1001868),
                new PlannedHeal(84.56, -1, 5, 635, true, 1001868),
                new PlannedHeal(84.56, 2, 1, 1561, true, 1000150),
                new PlannedHeal(84.56, 2, 5, 1543, true, 1000150),
                new PlannedHeal(84.56, 3, 1, 1205, true, 1002938),
                new PlannedHeal(84.56, 3, 5, 1191, true, 1002938),
                new PlannedHeal(84.64, -1, 2, 792, true, 1001868),
                new PlannedHeal(84.64, -1, 6, 940, true, 1001868),
                new PlannedHeal(84.64, 2, 0, 1375, true, 1001911),
                new PlannedHeal(84.64, 2, 1, 1457, true, 1001911),
                new PlannedHeal(84.64, 2, 2, 1925, true, 1000150),
                new PlannedHeal(84.64, 2, 2, 1378, true, 1001911),
                new PlannedHeal(84.64, 2, 3, 1379, true, 1001911),
                new PlannedHeal(84.64, 2, 4, 1405, true, 1001911),
                new PlannedHeal(84.64, 2, 5, 1422, true, 1001911),
                new PlannedHeal(84.64, 2, 6, 2284, true, 1000150),
                new PlannedHeal(84.64, 2, 6, 1456, true, 1001911),
                new PlannedHeal(84.64, 2, 7, 2207, true, 1001911),
                new PlannedHeal(84.64, 3, 2, 1486, true, 1002938),
                new PlannedHeal(84.64, 3, 6, 1763, true, 1002938),
                new PlannedHeal(84.78, -1, 4, 864, true, 1001868),
                new PlannedHeal(84.78, 2, 4, 2100, true, 1000150),
                new PlannedHeal(84.78, 3, 4, 1621, true, 1002938),
                new PlannedHeal(84.82, -1, 3, 703, true, 1001868),
                new PlannedHeal(84.82, 2, 3, 1709, true, 1000150),
                new PlannedHeal(84.82, 3, 3, 1319, true, 1002938),
                new PlannedHeal(85.49, 3, 0, 2895, true, 1002604),
                new PlannedHeal(85.98, 0, 0, 465, true, 1302),
                new PlannedHeal(85.98, 7, 7, 294, true, 1302),
                new PlannedHeal(86.06, 1, 1, 463, true, 1302),
                new PlannedHeal(86.06, 5, 5, 322, true, 1302),
                new PlannedHeal(86.15, 2, 2, 294, true, 1302),
                new PlannedHeal(86.15, 6, 6, 292, true, 1302),
                new PlannedHeal(86.29, 4, 4, 322, true, 1302),
                new PlannedHeal(86.33, 3, 3, 293, true, 1302),
                new PlannedHeal(87.49, 2, 0, 1945, true, 1000150),
                new PlannedHeal(87.49, 2, 7, 2361, true, 1000150),
                new PlannedHeal(87.49, 3, 0, 1501, true, 1002938),
                new PlannedHeal(87.49, 3, 7, 1823, true, 1002938),
                new PlannedHeal(87.49, 5, 7, 1265, true, 1002695),
                new PlannedHeal(87.49, 7, 7, 2676, true, 1002705),
                new PlannedHeal(87.58, 2, 1, 1501, true, 1000150),
                new PlannedHeal(87.58, 2, 5, 1557, true, 1000150),
                new PlannedHeal(87.58, 3, 1, 1159, true, 1002938),
                new PlannedHeal(87.58, 3, 5, 1202, true, 1002938),
                new PlannedHeal(87.58, 5, 5, 834, true, 1002695),
                new PlannedHeal(87.67, 2, 0, 2199, true, 1001911),
                new PlannedHeal(87.67, 2, 1, 2205, true, 1001911),
                new PlannedHeal(87.67, 2, 2, 1988, true, 1000150),
                new PlannedHeal(87.67, 2, 2, 2158, true, 1001911),
                new PlannedHeal(87.67, 2, 3, 1387, true, 1001911),
                new PlannedHeal(87.67, 2, 4, 1408, true, 1001911),
                new PlannedHeal(87.67, 2, 5, 1437, true, 1001911),
                new PlannedHeal(87.67, 2, 6, 1568, true, 1000150),
                new PlannedHeal(87.67, 2, 6, 1428, true, 1001911),
                new PlannedHeal(87.67, 2, 7, 1390, true, 1001911),
                new PlannedHeal(87.67, 3, 2, 1535, true, 1002938),
                new PlannedHeal(87.67, 3, 6, 1210, true, 1002938),
                new PlannedHeal(87.67, 5, 2, 1065, true, 1002695),
                new PlannedHeal(87.67, 5, 6, 840, true, 1002695),
                new PlannedHeal(87.80, 2, 4, 1609, true, 1000150),
                new PlannedHeal(87.80, 3, 4, 1242, true, 1002938),
                new PlannedHeal(87.80, 5, 4, 862, true, 1002695),
                new PlannedHeal(87.84, 2, 3, 1576, true, 1000150),
                new PlannedHeal(87.84, 3, 3, 1217, true, 1002938),
                new PlannedHeal(87.84, 5, 3, 844, true, 1002695),
                new PlannedHeal(88.16, 3, 0, 2902, true, 1002604),
                new PlannedHeal(89.00, 0, 0, 465, true, 1302),
                new PlannedHeal(89.09, 1, 1, 463, true, 1302),
                new PlannedHeal(89.09, 5, 5, 322, true, 1302),
                new PlannedHeal(89.17, 2, 2, 294, true, 1302),
                new PlannedHeal(89.17, 6, 6, 292, true, 1302),
                new PlannedHeal(89.31, 4, 4, 322, true, 1302),
                new PlannedHeal(89.35, 3, 3, 293, true, 1302),
                new PlannedHeal(90.50, 2, 0, 1590, true, 1000150),
                new PlannedHeal(90.50, 2, 0, 2730, true, 1000158),
                new PlannedHeal(90.50, 2, 7, 1589, true, 1000150),
                new PlannedHeal(90.50, 3, 0, 1227, true, 1002938),
                new PlannedHeal(90.50, 3, 7, 1226, true, 1002938),
                new PlannedHeal(90.50, 5, 7, 851, true, 1002695),
                new PlannedHeal(90.59, 2, 1, 1510, true, 1000150),
                new PlannedHeal(90.59, 2, 5, 1606, true, 1000150),
                new PlannedHeal(90.59, 3, 1, 1166, true, 1002938),
                new PlannedHeal(90.59, 3, 5, 1240, true, 1002938),
                new PlannedHeal(90.59, 5, 5, 861, true, 1002695),
                new PlannedHeal(90.64, 3, 0, 2816, true, 1002604),
                new PlannedHeal(90.68, 2, 0, 1425, true, 1001911),
                new PlannedHeal(90.68, 2, 1, 1417, true, 1001911),
                new PlannedHeal(90.68, 2, 2, 1586, true, 1000150),
                new PlannedHeal(90.68, 2, 2, 1397, true, 1001911),
                new PlannedHeal(90.68, 2, 3, 1391, true, 1001911),
                new PlannedHeal(90.68, 2, 4, 1444, true, 1001911),
                new PlannedHeal(90.68, 2, 5, 1428, true, 1001911),
                new PlannedHeal(90.68, 2, 6, 1859, true, 1000150),
                new PlannedHeal(90.68, 2, 6, 1425, true, 1001911),
                new PlannedHeal(90.68, 2, 7, 2193, true, 1001911),
                new PlannedHeal(90.68, 3, 2, 1225, true, 1002938),
                new PlannedHeal(90.68, 3, 6, 1435, true, 1002938),
                new PlannedHeal(90.68, 5, 2, 850, true, 1002695),
                new PlannedHeal(90.68, 5, 6, 996, true, 1002695),
                new PlannedHeal(90.81, 2, 4, 1634, true, 1000150),
                new PlannedHeal(90.81, 3, 4, 1261, true, 1002938),
                new PlannedHeal(90.81, 5, 4, 875, true, 1002695),
                new PlannedHeal(90.86, 2, 3, 1568, true, 1000150),
                new PlannedHeal(90.86, 3, 3, 1211, true, 1002938),
                new PlannedHeal(90.86, 5, 3, 840, true, 1002695),
                new PlannedHeal(91.97, 0, 0, 465, true, 1302),
                new PlannedHeal(92.06, 1, 1, 463, true, 1302),
                new PlannedHeal(92.06, 5, 5, 322, true, 1302),
                new PlannedHeal(92.15, 6, 6, 292, true, 1302),
                new PlannedHeal(92.28, 4, 4, 322, true, 1302),
                new PlannedHeal(93.12, 3, 0, 1739, true, 1002604),
                new PlannedHeal(93.48, 2, 0, 1589, true, 1000150),
                new PlannedHeal(93.48, 2, 0, 2728, true, 1000158),
                new PlannedHeal(93.48, 2, 7, 1795, true, 1000150),
                new PlannedHeal(93.48, 3, 0, 1227, true, 1002938),
                new PlannedHeal(93.48, 3, 7, 1386, true, 1002938),
                new PlannedHeal(93.48, 5, 7, 961, true, 1002695),
                new PlannedHeal(93.57, 2, 1, 1511, true, 1000150),
                new PlannedHeal(93.57, 2, 5, 1603, true, 1000150),
                new PlannedHeal(93.57, 3, 1, 1166, true, 1002938),
                new PlannedHeal(93.57, 3, 5, 1238, true, 1002938),
                new PlannedHeal(93.57, 5, 5, 859, true, 1002695),
                new PlannedHeal(93.66, 2, 0, 1386, true, 1001911),
                new PlannedHeal(93.66, 2, 1, 1410, true, 1001911),
                new PlannedHeal(93.66, 2, 2, 1407, true, 1000150),
                new PlannedHeal(93.66, 2, 2, 1388, true, 1001911),
                new PlannedHeal(93.66, 2, 3, 1438, true, 1001911),
                new PlannedHeal(93.66, 2, 4, 1443, true, 1001911),
                new PlannedHeal(93.66, 2, 5, 1378, true, 1001911),
                new PlannedHeal(93.66, 2, 6, 1548, true, 1000150),
                new PlannedHeal(93.66, 2, 6, 2210, true, 1001911),
                new PlannedHeal(93.66, 2, 7, 1426, true, 1001911),
                new PlannedHeal(93.66, 3, 2, 1086, true, 1002938),
                new PlannedHeal(93.66, 3, 6, 1195, true, 1002938),
                new PlannedHeal(93.66, 5, 2, 754, true, 1002695),
                new PlannedHeal(93.66, 5, 6, 829, true, 1002695),
                new PlannedHeal(93.79, 2, 4, 1666, true, 1000150),
                new PlannedHeal(93.79, 3, 4, 1286, true, 1002938),
                new PlannedHeal(93.79, 5, 4, 892, true, 1002695),
                new PlannedHeal(93.84, 2, 3, 1593, true, 1000150),
                new PlannedHeal(93.84, 3, 3, 1230, true, 1002938),
                new PlannedHeal(93.84, 5, 3, 854, true, 1002695),
                new PlannedHeal(94.41, 2, 2, 11750, false, 131, 9, 1.24),
                new PlannedHeal(94.54, 2, 1, 7568, false, 131, 9, 1.38),
                new PlannedHeal(94.68, 2, 0, 7669, false, 131, 9, 1.51),
                new PlannedHeal(94.81, 2, 6, 7763, false, 131, 9, 1.64),
                new PlannedHeal(94.95, 2, 7, 7636, false, 131, 9, 1.78),
                new PlannedHeal(94.99, 0, 0, 465, true, 1302),
                new PlannedHeal(94.99, 7, 7, 294, true, 1302),
                new PlannedHeal(95.08, 1, 1, 463, true, 1302),
                new PlannedHeal(95.08, 2, 4, 7349, false, 131, 9, 1.91),
                new PlannedHeal(95.08, 5, 5, 322, true, 1302),
                new PlannedHeal(95.17, 6, 6, 292, true, 1302),
                new PlannedHeal(95.21, 2, 3, 7624, false, 131, 9, 2.04),
                new PlannedHeal(95.21, 3, 3, 5465, false, 24299, 9, 2.04),
                new PlannedHeal(95.30, 4, 4, 322, true, 1302),
                new PlannedHeal(95.35, 2, 5, 7528, false, 131, 9, 2.18),
                new PlannedHeal(95.35, 3, 4, 5427, false, 24299, 9, 2.18),
                new PlannedHeal(95.48, 3, 7, 5399, false, 24299, 9, 2.31),
                new PlannedHeal(95.61, 3, 5, 8874, false, 24299),
                new PlannedHeal(95.75, 3, 6, 8548, false, 24299),
                new PlannedHeal(96.01, 3, 1, 5321, false, 24299),
                new PlannedHeal(96.14, 3, 0, 8527, false, 24299),
                new PlannedHeal(96.50, 2, 0, 2915, true, 1000158),
                new PlannedHeal(96.50, 3, 0, 1310, true, 1002938),
                new PlannedHeal(96.50, 3, 7, 1891, true, 1002938),
                new PlannedHeal(96.50, 5, 7, 1313, true, 1002695),
                new PlannedHeal(96.59, 2, 1, 2920, true, 1000158),
                new PlannedHeal(96.59, 3, 1, 1312, true, 1002938),
                new PlannedHeal(96.59, 3, 5, 1712, true, 1002938),
                new PlannedHeal(96.59, 5, 5, 1188, true, 1002695),
                new PlannedHeal(96.68, 2, 0, 1436, true, 1001911),
                new PlannedHeal(96.68, 2, 1, 1415, true, 1001911),
                new PlannedHeal(96.68, 2, 2, 1448, true, 1001911),
                new PlannedHeal(96.68, 2, 3, 1416, true, 1001911),
                new PlannedHeal(96.68, 2, 4, 2158, true, 1001911),
                new PlannedHeal(96.68, 2, 5, 1413, true, 1001911),
                new PlannedHeal(96.68, 2, 6, 1409, true, 1001911),
                new PlannedHeal(96.68, 2, 7, 1436, true, 1001911),
                new PlannedHeal(96.68, 3, 2, 1413, true, 1002938),
                new PlannedHeal(96.68, 3, 6, 1701, true, 1002938),
                new PlannedHeal(96.68, 5, 2, 980, true, 1002695),
                new PlannedHeal(96.68, 5, 6, 1180, true, 1002695),
                new PlannedHeal(96.81, 3, 4, 1423, true, 1002938),
                new PlannedHeal(96.81, 5, 4, 987, true, 1002695),
                new PlannedHeal(96.86, 3, 3, 1404, true, 1002938),
                new PlannedHeal(96.86, 5, 3, 975, true, 1002695),
                new PlannedHeal(97.96, 0, 0, 465, true, 1302),
                new PlannedHeal(98.10, 1, 1, 463, true, 1302),
                new PlannedHeal(99.47, 2, 0, 2965, true, 1000158),
                new PlannedHeal(99.47, 5, 7, 1072, true, 1002695),
                new PlannedHeal(99.56, 2, 1, 2907, true, 1000158),
                new PlannedHeal(99.56, 5, 5, 1038, true, 1002695),
                new PlannedHeal(99.65, 2, 0, 1426, true, 1001911),
                new PlannedHeal(99.65, 2, 1, 1398, true, 1001911),
                new PlannedHeal(99.65, 2, 2, 1399, true, 1001911),
                new PlannedHeal(99.65, 2, 3, 1409, true, 1001911),
                new PlannedHeal(99.65, 2, 4, 1386, true, 1001911),
                new PlannedHeal(99.65, 2, 5, 1405, true, 1001911),
                new PlannedHeal(99.65, 2, 6, 1375, true, 1001911),
                new PlannedHeal(99.65, 2, 7, 1400, true, 1001911),
                new PlannedHeal(99.65, 5, 2, 1010, true, 1002695),
                new PlannedHeal(99.65, 5, 6, 1073, true, 1002695),
                new PlannedHeal(99.78, 5, 4, 1094, true, 1002695),
                new PlannedHeal(99.83, 5, 3, 1063, true, 1002695),
                new PlannedHeal(100.98, 0, 0, 465, true, 1302),
                new PlannedHeal(101.07, 1, 1, 463, true, 1302),
                new PlannedHeal(102.49, 2, 0, 2870, true, 1000158),
                new PlannedHeal(102.58, 2, 1, 4600, true, 1000158),
                new PlannedHeal(102.67, 2, 0, 1391, true, 1001911),
                new PlannedHeal(102.67, 2, 1, 1448, true, 1001911),
                new PlannedHeal(102.67, 2, 2, 1424, true, 1001911),
                new PlannedHeal(102.67, 2, 3, 1420, true, 1001911),
                new PlannedHeal(102.67, 2, 4, 1375, true, 1001911),
                new PlannedHeal(102.67, 2, 5, 1448, true, 1001911),
                new PlannedHeal(102.67, 2, 6, 1406, true, 1001911),
                new PlannedHeal(102.67, 2, 7, 2207, true, 1001911),
                new PlannedHeal(104.00, 0, 0, 465, true, 1302),
                new PlannedHeal(104.09, 1, 1, 463, true, 1302),
                new PlannedHeal(105.47, 2, 0, 2960, true, 1000158),
                new PlannedHeal(105.56, 2, 1, 2852, true, 1000158),
                new PlannedHeal(106.80, 3, 4, 6527, false, 24291),
                new PlannedHeal(106.97, 0, 0, 465, true, 1302),
                new PlannedHeal(107.06, 1, 1, 463, true, 1302),
                new PlannedHeal(108.48, 3, 1, 13720, false, 24303, 10, -1.51),
                new PlannedHeal(108.57, 2, 1, 2755, true, 1000158),
                new PlannedHeal(109.99, 0, 0, 465, true, 1302),
                new PlannedHeal(109.99, 7, 7, 294, true, 1302),
                new PlannedHeal(110.08, 1, 1, 463, true, 1302),
                new PlannedHeal(110.17, 2, 2, 294, true, 1302),
                new PlannedHeal(110.30, 4, 4, 322, true, 1302),
                new PlannedHeal(110.35, 3, 3, 293, true, 1302),
                new PlannedHeal(111.10, 3, 7, 3777, false, 24291, 10, 1.11),
                new PlannedHeal(111.59, 2, 1, 4606, true, 1000158),
                new PlannedHeal(111.81, 2, 7, 13671, false, 3570, 10, 1.82),
                new PlannedHeal(112.97, 0, 0, 465, true, 1302),
                new PlannedHeal(112.97, 7, 7, 294, true, 1302),
                new PlannedHeal(113.06, 1, 1, 463, true, 1302),
                new PlannedHeal(113.06, 5, 5, 322, true, 1302),
                new PlannedHeal(113.14, 2, 2, 294, true, 1302),
                new PlannedHeal(113.14, 6, 6, 292, true, 1302),
                new PlannedHeal(113.28, 4, 4, 322, true, 1302),
                new PlannedHeal(113.32, 3, 3, 293, true, 1302),
                new PlannedHeal(113.37, 2, 4, 8852, false, 16531),
                new PlannedHeal(114.56, 3, 0, 1598, true, 1002604),
                new PlannedHeal(114.74, 2, 2, 4875, false, 3571, 11, -1.56),
                new PlannedHeal(114.88, 2, 6, 4938, false, 3571, 11, -1.42),
                new PlannedHeal(115.01, 2, 3, 5118, false, 3571, 11, -1.29),
                new PlannedHeal(115.14, 2, 0, 5081, false, 3571, 11, -1.16),
                new PlannedHeal(115.28, 2, 5, 4913, false, 3571, 11, -1.02),
                new PlannedHeal(115.54, 2, 1, 4878, false, 3571, 11, -0.76),
                new PlannedHeal(115.81, 2, 2, 3742, false, 16534, 11, -0.49),
                new PlannedHeal(115.81, 2, 7, 7749, false, 3571, 11, -0.49),
                new PlannedHeal(115.94, 2, 3, 3716, false, 16534, 11, -0.36),
                new PlannedHeal(115.98, 0, 0, 465, true, 1302),
                new PlannedHeal(116.07, 1, 1, 463, true, 1302),
                new PlannedHeal(116.07, 2, 5, 3776, false, 16534, 11, -0.23),
                new PlannedHeal(116.07, 5, 5, 322, true, 1302),
                new PlannedHeal(116.16, 2, 2, 294, true, 1302),
                new PlannedHeal(116.16, 6, 6, 292, true, 1302),
                new PlannedHeal(116.21, 2, 6, 3717, false, 16534, 11, -0.09),
                new PlannedHeal(116.30, 4, 4, 322, true, 1302),
                new PlannedHeal(116.34, 2, 0, 3798, false, 16534, 11, 0.04),
                new PlannedHeal(116.34, 3, 3, 293, true, 1302),
                new PlannedHeal(116.48, 2, 1, 5808, false, 16534, 11, 0.18),
                new PlannedHeal(116.61, 2, 4, 5779, false, 16534, 11, 0.31),
                new PlannedHeal(116.74, 2, 7, 3689, false, 16534, 11, 0.44),
                new PlannedHeal(117.05, 3, 0, 2624, true, 1002604),
                new PlannedHeal(118.97, 0, 0, 465, true, 1302),
                new PlannedHeal(118.97, 7, 7, 294, true, 1302),
                new PlannedHeal(119.06, 1, 1, 463, true, 1302),
                new PlannedHeal(119.06, 5, 5, 322, true, 1302),
                new PlannedHeal(119.14, 2, 2, 294, true, 1302),
                new PlannedHeal(119.14, 6, 6, 292, true, 1302),
                new PlannedHeal(119.28, 4, 4, 322, true, 1302),
                new PlannedHeal(119.32, 3, 3, 293, true, 1302),
                new PlannedHeal(119.59, 3, 0, 1639, true, 1002604),
                new PlannedHeal(119.99, 2, 2, 2563, false, 133),
                new PlannedHeal(120.12, 2, 3, 2517, false, 133),
                new PlannedHeal(120.26, 2, 5, 2436, false, 133),
                new PlannedHeal(120.39, 2, 6, 2487, false, 133),
                new PlannedHeal(120.52, 2, 4, 2424, false, 133),
                new PlannedHeal(120.57, 2, 5, 1279, true, 1000150),
                new PlannedHeal(120.66, 2, 0, 2455, false, 133),
                new PlannedHeal(120.66, 2, 2, 1345, true, 1000150),
                new PlannedHeal(120.66, 2, 6, 1286, true, 1000150),
                new PlannedHeal(120.79, 2, 1, 2451, false, 133),
                new PlannedHeal(120.79, 2, 4, 1971, true, 1000150),
                new PlannedHeal(120.83, 2, 3, 1317, true, 1000150),
                new PlannedHeal(120.92, 2, 7, 2540, false, 133),
                new PlannedHeal(121.99, 0, 0, 465, true, 1302),
                new PlannedHeal(121.99, 7, 7, 294, true, 1302),
                new PlannedHeal(122.08, 1, 1, 463, true, 1302),
                new PlannedHeal(122.08, 5, 5, 322, true, 1302),
                new PlannedHeal(122.16, 2, 2, 294, true, 1302),
                new PlannedHeal(122.16, 6, 6, 292, true, 1302),
                new PlannedHeal(122.30, 4, 4, 322, true, 1302),
                new PlannedHeal(122.34, 3, 3, 293, true, 1302),
                new PlannedHeal(122.83, 3, 3, 1269, false, 24292),
                new PlannedHeal(122.96, 3, 6, 1260, false, 24292),
                new PlannedHeal(123.09, 3, 2, 1243, false, 24292),
            });

        /// <summary>
        /// 配置 B 的 P1B（限制器減檔 → 正義飛踢）：那一場 28.09 秒。出招 4 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1B_B = new IncomingPhase(1, 2.24, // 出招間隔（秒）
            new uint[0], // 不算出招：沒有
            new double[] { 9.49, 14.15, 18.77, 23.43 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 3, 0, 2609, 28.8f, 0), // H2 → MT 均衡預後
                new PlannedStatus(0.00, 3, 1, 2609, 28.8f, 0, 2849), // H2 → ST 均衡預後
                new PlannedStatus(0.00, 3, 1, 2619, 0.3f, 0), // H2 → ST 寄生清汁
                new PlannedStatus(0.00, 3, 2, 2609, 28.8f, 0, 2858), // H2 → H1 均衡預後
                new PlannedStatus(0.00, 3, 3, 2609, 28.8f, 0, 2918), // H2 → H2 均衡預後
                new PlannedStatus(0.00, 3, 4, 2609, 28.8f, 0, 4657), // H2 → D1 均衡預後
                new PlannedStatus(0.00, 3, 5, 2609, 28.8f, 0, 2792), // H2 → D2 均衡預後
                new PlannedStatus(0.00, 3, 6, 2609, 28.8f, 0, 2898), // H2 → D3 均衡預後
                new PlannedStatus(0.00, 3, 7, 2609, 28.8f, 0, 2819), // H2 → D4 均衡預後
                new PlannedStatus(18.19, 4, 4, 1232, 2.6f, 0, 0, 3, -0.58), // D1 → D1 心眼（等級 80）
                new PlannedStatus(20.45, 5, 0, 1826, 7.6f, 0, 0, 3, 1.69), // D2 → MT 防守之桑巴（等級 80）
                new PlannedStatus(20.45, 5, 2, 1826, 7.6f, 0, 0, 3, 1.69), // D2 → H1 防守之桑巴（等級 80）
                new PlannedStatus(20.45, 5, 4, 1826, 5.6f, 0, 0, 3, 1.69), // D2 → D1 防守之桑巴（等級 80）
                new PlannedStatus(20.45, 5, 5, 1826, 7.6f, 0, 0, 3, 1.69), // D2 → D2 防守之桑巴（等級 80）
                new PlannedStatus(20.45, 5, 7, 1826, 7.6f, 0, 0, 3, 1.69), // D2 → D4 防守之桑巴（等級 80）
                new PlannedStatus(25.47, 3, 3, 2618, 2.6f, 0, 0, 4, 2.04), // H2 → H2 堅角清汁
                new PlannedStatus(25.60, 3, 6, 2618, 2.5f, 0, 0, 4, 2.17), // H2 → D3 堅角清汁
                new PlannedStatus(25.73, 3, 7, 2618, 2.4f, 0, 0, 4, 2.31), // H2 → D4 堅角清汁
                new PlannedStatus(25.87, 3, 4, 2618, 2.2f, 0, 0, 4, 2.44), // H2 → D1 堅角清汁
                new PlannedStatus(26.00, 3, 2, 2618, 2.1f, 0, 0, 4, 2.57), // H2 → H1 堅角清汁
                new PlannedStatus(26.13, 3, 1, 2618, 2.0f, 0, 0, 4, 2.70), // H2 → ST 堅角清汁
                new PlannedStatus(26.27, 3, 0, 2618, 1.8f, 0, 0, 4, 2.84), // H2 → MT 堅角清汁
                new PlannedStatus(26.35, 0, 0, 1894, 1.7f, 0, 0, 4, 2.93), // MT → MT 暗黑布道
                new PlannedStatus(26.40, 3, 5, 2618, 1.7f, 0, 0, 4, 2.97), // H2 → D2 堅角清汁
                new PlannedStatus(26.49, 0, 3, 1894, 1.6f, 0, 0, 4, 3.06), // MT → H2 暗黑布道
                new PlannedStatus(26.62, 0, 6, 1894, 1.5f, 0, 0, 4, 3.19), // MT → D3 暗黑布道
                new PlannedStatus(26.71, 3, 0, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → MT 均衡預後
                new PlannedStatus(26.71, 3, 1, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → ST 均衡預後
                new PlannedStatus(26.71, 3, 2, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → H1 均衡預後
                new PlannedStatus(26.71, 3, 3, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → H2 均衡預後
                new PlannedStatus(26.71, 3, 4, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → D1 均衡預後
                new PlannedStatus(26.71, 3, 5, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → D2 均衡預後
                new PlannedStatus(26.71, 3, 6, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → D3 均衡預後
                new PlannedStatus(26.71, 3, 7, 2609, 30.0f, 0, 0, 4, 3.28), // H2 → D4 均衡預後
                new PlannedStatus(26.75, 0, 7, 1894, 1.3f, 0, 0, 4, 3.33), // MT → D4 暗黑布道
                new PlannedStatus(26.89, 0, 5, 1894, 1.2f, 0, 0, 4, 3.46), // MT → D2 暗黑布道
                new PlannedStatus(27.02, 0, 4, 1894, 1.1f, 0), // MT → D1 暗黑布道
                new PlannedStatus(27.16, 0, 1, 1894, 0.9f, 0), // MT → ST 暗黑布道
                new PlannedStatus(27.29, 0, 2, 1894, 0.8f, 0), // MT → H1 暗黑布道
                new PlannedStatus(27.64, 1, 0, 1176, 0.4f, 0), // ST → MT 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 2, 1176, 0.4f, 0), // ST → H1 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 3, 1176, 0.4f, 0), // ST → H2 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 4, 1176, 0.4f, 0), // ST → D1 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 5, 1176, 0.4f, 0), // ST → D2 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 6, 1176, 0.4f, 0), // ST → D3 武裝戍衛（範圍內隊員）
                new PlannedStatus(27.64, 1, 7, 1176, 0.4f, 0), // ST → D4 武裝戍衛（範圍內隊員）
            },
            new PlannedCast[]
            {
                new PlannedCast(18.19, 4, 7498, 4), // D1 心眼
                new PlannedCast(20.45, 5, 16012, -1), // D2 技能 16012（Shield Samba）
                new PlannedCast(24.67, 3, 24298, -1), // H2 堅角清汁
                new PlannedCast(25.69, 0, 16471, -1), // MT 暗黑布道
                new PlannedCast(26.04, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(26.71, 3, 24292, -1), // H2 均衡預後
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.12, 3, 5, 1214, false, 24292),
                new PlannedHeal(0.26, 3, 4, 2025, false, 24292),
                new PlannedHeal(0.39, 2, 0, 1308, true, 1000150),
                new PlannedHeal(0.39, 2, 7, 2095, true, 1000150),
                new PlannedHeal(0.39, 3, 1, 1239, false, 24292),
                new PlannedHeal(0.48, 2, 1, 1834, true, 1000150),
                new PlannedHeal(0.48, 2, 1, 2887, true, 1000158),
                new PlannedHeal(0.48, 2, 5, 1336, true, 1000150),
                new PlannedHeal(0.52, 3, 0, 1230, false, 24292),
                new PlannedHeal(0.57, 2, 2, 1339, true, 1000150),
                new PlannedHeal(0.57, 2, 6, 2091, true, 1000150),
                new PlannedHeal(0.65, 3, 7, 1226, false, 24292),
                new PlannedHeal(0.70, 2, 4, 1973, true, 1000150),
                new PlannedHeal(0.74, 2, 3, 1341, true, 1000150),
                new PlannedHeal(1.90, 0, 0, 465, true, 1302),
                new PlannedHeal(1.98, 1, 1, 463, true, 1302),
                new PlannedHeal(1.98, 5, 5, 322, true, 1302),
                new PlannedHeal(2.07, 2, 2, 294, true, 1302),
                new PlannedHeal(2.07, 6, 6, 292, true, 1302),
                new PlannedHeal(2.21, 4, 4, 322, true, 1302),
                new PlannedHeal(2.25, 3, 3, 293, true, 1302),
                new PlannedHeal(3.36, 2, 0, 1262, true, 1000150),
                new PlannedHeal(3.36, 2, 7, 1334, true, 1000150),
                new PlannedHeal(3.45, 2, 1, 1558, true, 1000150),
                new PlannedHeal(3.45, 2, 1, 2453, true, 1000158),
                new PlannedHeal(3.45, 2, 5, 1334, true, 1000150),
                new PlannedHeal(3.54, 2, 2, 1234, true, 1000150),
                new PlannedHeal(3.54, 2, 6, 1311, true, 1000150),
                new PlannedHeal(3.68, 2, 4, 1318, true, 1000150),
                new PlannedHeal(3.72, 2, 3, 1283, true, 1000150),
                new PlannedHeal(4.87, 0, 0, 465, true, 1302),
                new PlannedHeal(4.96, 1, 1, 463, true, 1302),
                new PlannedHeal(4.96, 5, 5, 322, true, 1302),
                new PlannedHeal(5.05, 2, 2, 294, true, 1302),
                new PlannedHeal(5.05, 6, 6, 292, true, 1302),
                new PlannedHeal(5.19, 4, 4, 322, true, 1302),
                new PlannedHeal(5.23, 3, 3, 293, true, 1302),
                new PlannedHeal(6.38, 2, 0, 1327, true, 1000150),
                new PlannedHeal(6.38, 2, 7, 1343, true, 1000150),
                new PlannedHeal(6.47, 2, 1, 1467, true, 1000150),
                new PlannedHeal(6.47, 2, 1, 2310, true, 1000158),
                new PlannedHeal(6.47, 2, 5, 1259, true, 1000150),
                new PlannedHeal(6.56, 2, 2, 1982, true, 1000150),
                new PlannedHeal(6.56, 2, 6, 1269, true, 1000150),
                new PlannedHeal(6.69, 2, 4, 1266, true, 1000150),
                new PlannedHeal(6.74, 2, 3, 1299, true, 1000150),
                new PlannedHeal(7.89, 0, 0, 465, true, 1302),
                new PlannedHeal(7.98, 1, 1, 463, true, 1302),
                new PlannedHeal(7.98, 5, 5, 322, true, 1302),
                new PlannedHeal(8.07, 2, 2, 294, true, 1302),
                new PlannedHeal(8.07, 6, 6, 292, true, 1302),
                new PlannedHeal(8.24, 3, 3, 293, true, 1302),
                new PlannedHeal(9.40, 2, 0, 1329, true, 1000150),
                new PlannedHeal(9.40, 2, 7, 1973, true, 1000150),
                new PlannedHeal(9.49, 2, 1, 1456, true, 1000150),
                new PlannedHeal(9.49, 2, 1, 2291, true, 1000158),
                new PlannedHeal(9.49, 2, 5, 1336, true, 1000150),
                new PlannedHeal(9.58, 2, 2, 1292, true, 1000150),
                new PlannedHeal(9.58, 2, 6, 2111, true, 1000150),
                new PlannedHeal(9.71, 2, 4, 1982, true, 1000150),
                new PlannedHeal(9.75, 2, 3, 1329, true, 1000150),
                new PlannedHeal(10.86, 0, 0, 465, true, 1302),
                new PlannedHeal(10.86, 7, 7, 294, true, 1302),
                new PlannedHeal(10.95, 1, 1, 463, true, 1302),
                new PlannedHeal(10.95, 5, 5, 322, true, 1302),
                new PlannedHeal(12.37, 2, 0, 1351, true, 1000150),
                new PlannedHeal(12.37, 2, 7, 1259, true, 1000150),
                new PlannedHeal(12.46, 2, 1, 2075, true, 1000150),
                new PlannedHeal(12.46, 2, 1, 3267, true, 1000158),
                new PlannedHeal(13.88, 0, 0, 465, true, 1302),
                new PlannedHeal(13.88, 7, 7, 294, true, 1302),
                new PlannedHeal(13.97, 1, 1, 463, true, 1302),
                new PlannedHeal(13.97, 5, 5, 18, true, 1302),
                new PlannedHeal(15.48, 2, 1, 2474, true, 1000158),
                new PlannedHeal(16.90, 0, 0, 465, true, 1302),
                new PlannedHeal(16.90, 7, 7, 294, true, 1302),
                new PlannedHeal(16.99, 1, 1, 463, true, 1302),
                new PlannedHeal(17.08, 6, 6, 292, true, 1302),
                new PlannedHeal(17.26, 3, 3, 293, true, 1302),
                new PlannedHeal(19.88, 0, 0, 465, true, 1302),
                new PlannedHeal(19.88, 7, 7, 294, true, 1302),
                new PlannedHeal(19.97, 1, 1, 463, true, 1302),
                new PlannedHeal(19.97, 5, 5, 322, true, 1302),
                new PlannedHeal(20.06, 6, 6, 292, true, 1302),
                new PlannedHeal(20.23, 3, 3, 293, true, 1302),
                new PlannedHeal(21.74, 2, 3, 3961, true, 1000158),
                new PlannedHeal(22.90, 0, 0, 465, true, 1302),
                new PlannedHeal(22.90, 7, 7, 294, true, 1302),
                new PlannedHeal(22.99, 1, 1, 463, true, 1302),
                new PlannedHeal(22.99, 5, 5, 322, true, 1302),
                new PlannedHeal(23.07, 6, 6, 292, true, 1302),
                new PlannedHeal(23.21, 4, 4, 322, true, 1302),
                new PlannedHeal(23.25, 3, 3, 293, true, 1302),
                new PlannedHeal(24.58, 2, 6, 2494, true, 1000158),
                new PlannedHeal(24.76, 2, 3, 3937, true, 1000158),
                new PlannedHeal(25.87, 0, 0, 465, true, 1302),
                new PlannedHeal(25.87, 7, 7, 294, true, 1302),
                new PlannedHeal(25.96, 1, 1, 463, true, 1302),
                new PlannedHeal(25.96, 5, 5, 322, true, 1302),
                new PlannedHeal(26.04, 2, 2, 294, true, 1302),
                new PlannedHeal(26.04, 6, 6, 292, true, 1302),
                new PlannedHeal(26.18, 4, 4, 322, true, 1302),
                new PlannedHeal(26.22, 3, 3, 293, true, 1302),
                new PlannedHeal(26.62, 2, 2, 3644, false, 16534, 4, 2.88),
                new PlannedHeal(26.75, 2, 1, 3849, false, 16534, 4, 3.02),
                new PlannedHeal(26.89, 2, 4, 3765, false, 16534, 4, 3.15),
                new PlannedHeal(27.02, 2, 7, 3861, false, 16534, 4, 3.28),
                new PlannedHeal(27.16, 2, 3, 5942, false, 16534, 4, 3.42),
                new PlannedHeal(27.29, 2, 6, 3684, false, 16534, 4, 3.55),
                new PlannedHeal(27.38, 3, 0, 1183, true, 1002938),
                new PlannedHeal(27.38, 3, 7, 2058, true, 1002938),
                new PlannedHeal(27.42, 2, 0, 5956, false, 16534, 4, 3.68),
                new PlannedHeal(27.47, 3, 1, 1230, true, 1002938),
                new PlannedHeal(27.47, 3, 5, 1203, true, 1002938),
                new PlannedHeal(27.56, 2, 5, 3819, false, 16534),
                new PlannedHeal(27.56, 2, 6, 2727, true, 1000158),
                new PlannedHeal(27.56, 3, 2, 1274, true, 1002938),
                new PlannedHeal(27.56, 3, 6, 1216, true, 1002938),
                new PlannedHeal(27.64, 3, 3, 1229, false, 24292),
                new PlannedHeal(27.69, 3, 4, 2027, true, 1002938),
                new PlannedHeal(27.73, 2, 3, 2571, true, 1000158),
                new PlannedHeal(27.73, 3, 3, 1147, true, 1002938),
                new PlannedHeal(27.78, 3, 5, 1239, false, 24292),
                new PlannedHeal(27.91, 3, 7, 1994, false, 24292),
                new PlannedHeal(28.05, 3, 6, 1243, false, 24292),
            });

        /// <summary>
        /// 配置 C 的 P1A（開怪 → 限制器減檔）：那一場 123.01 秒。出招 11 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1A_C = new IncomingPhase(1, 1.49, // 出招間隔（秒）
            new uint[] { 18808, 18809, 19278, 18462, 18869 }, // 不算出招：普攻（有生命活水）、普攻（活水之手）、普攻（狩獵人偶）、污染蒸氣、萬變水波（本體）
            new double[] { 11.25, 19.34, 35.54, 37.54, 42.70, 56.67, 69.96, 89.13, 91.86, 109.03, 115.28 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 3, 0, 297, 30.0f, 0, 4380), // H2 → MT 鼓舞
                new PlannedStatus(0.00, 3, 1, 297, 30.0f, 0, 2733), // H2 → ST 鼓舞
                new PlannedStatus(0.00, 3, 2, 297, 30.0f, 0, 2732), // H2 → H1 鼓舞
                new PlannedStatus(0.00, 3, 3, 297, 30.0f, 0, 2737), // H2 → H2 鼓舞
                new PlannedStatus(0.00, 3, 4, 297, 30.0f, 0, 2803), // H2 → D1 鼓舞
                new PlannedStatus(0.00, 3, 5, 297, 30.0f, 0, 2720), // H2 → D2 鼓舞
                new PlannedStatus(0.00, 3, 6, 297, 30.0f, 0, 2764), // H2 → D3 鼓舞
                new PlannedStatus(0.00, 3, 7, 297, 30.0f, 0, 2846), // H2 → D4 鼓舞
                new PlannedStatus(3.74, 1, 1, 1898, 30.0f, 0), // ST → ST 殘暴彈
                new PlannedStatus(7.43, 3, 0, 299, 4.8f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(7.43, 3, 1, 299, 4.8f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(7.43, 3, 2, 299, 4.8f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(7.43, 3, 3, 299, 4.8f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(7.43, 3, 4, 299, 4.8f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(7.43, 3, 5, 299, 4.8f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(7.43, 3, 6, 299, 4.8f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(7.43, 3, 7, 299, 4.8f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(9.82, 1, 0, 1840, 7.0f, 0, 0, 1, -1.43), // ST → MT 石之心（等級 80）
                new PlannedStatus(9.82, 1, 0, 1898, 30.0f, 0, 1900, 1, -1.43), // ST → MT 殘暴彈
                new PlannedStatus(12.27, 0, 0, 735, 6.0f, 0, 0, 1, 1.02), // MT → MT 原初的直覺（等級 80）
                new PlannedStatus(12.27, 3, 0, 299, 3.0f, 0, 0, 1, 1.02), // H2 → MT 野戰治療陣
                new PlannedStatus(12.27, 3, 1, 299, 3.0f, 0, 0, 1, 1.02), // H2 → ST 野戰治療陣
                new PlannedStatus(12.27, 3, 2, 299, 3.0f, 0, 0, 1, 1.02), // H2 → H1 野戰治療陣
                new PlannedStatus(12.27, 3, 3, 299, 3.0f, 0, 0, 1, 1.02), // H2 → H2 野戰治療陣
                new PlannedStatus(12.27, 3, 4, 299, 3.0f, 0, 0, 1, 1.02), // H2 → D1 野戰治療陣
                new PlannedStatus(12.27, 3, 5, 299, 3.0f, 0, 0, 1, 1.02), // H2 → D2 野戰治療陣
                new PlannedStatus(12.27, 3, 6, 299, 3.0f, 0, 0, 1, 1.02), // H2 → D3 野戰治療陣
                new PlannedStatus(12.27, 3, 7, 299, 3.0f, 0, 0, 1, 1.02), // H2 → D4 野戰治療陣
                new PlannedStatus(14.18, 7, -1, 1203, 10.0f, 0), // D4 → 首領 昏亂
                new PlannedStatus(15.25, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(15.25, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(15.25, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(15.25, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(15.25, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(15.25, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(15.25, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(15.25, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(17.25, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(18.14, 4, -1, 1195, 10.0f, 0, 0, 2, -1.20), // D1 → 首領 牽制
                new PlannedStatus(18.27, 3, 0, 299, 3.0f, 0, 0, 2, -1.07), // H2 → MT 野戰治療陣
                new PlannedStatus(18.27, 3, 1, 299, 3.0f, 0, 0, 2, -1.07), // H2 → ST 野戰治療陣
                new PlannedStatus(18.27, 3, 2, 299, 3.0f, 0, 0, 2, -1.07), // H2 → H1 野戰治療陣
                new PlannedStatus(18.27, 3, 3, 299, 3.0f, 0, 0, 2, -1.07), // H2 → H2 野戰治療陣
                new PlannedStatus(18.27, 3, 4, 299, 3.0f, 0, 0, 2, -1.07), // H2 → D1 野戰治療陣
                new PlannedStatus(18.27, 3, 5, 299, 3.0f, 0, 0, 2, -1.07), // H2 → D2 野戰治療陣
                new PlannedStatus(18.27, 3, 6, 299, 3.0f, 0, 0, 2, -1.07), // H2 → D3 野戰治療陣
                new PlannedStatus(18.27, 3, 7, 299, 3.0f, 0, 0, 2, -1.07), // H2 → D4 野戰治療陣
                new PlannedStatus(20.59, 1, 1, 1898, 30.0f, 0, 0, 2, 1.25), // ST → ST 殘暴彈
                new PlannedStatus(21.26, 3, 0, 299, 5.0f, 0, 0, 2, 1.92), // H2 → MT 野戰治療陣
                new PlannedStatus(21.26, 3, 1, 299, 5.0f, 0, 0, 2, 1.92), // H2 → ST 野戰治療陣
                new PlannedStatus(21.26, 3, 2, 299, 5.0f, 0, 0, 2, 1.92), // H2 → H1 野戰治療陣
                new PlannedStatus(21.26, 3, 3, 299, 5.0f, 0, 0, 2, 1.92), // H2 → H2 野戰治療陣
                new PlannedStatus(21.26, 3, 4, 299, 5.0f, 0, 0, 2, 1.92), // H2 → D1 野戰治療陣
                new PlannedStatus(21.26, 3, 5, 299, 5.0f, 0, 0, 2, 1.92), // H2 → D2 野戰治療陣
                new PlannedStatus(21.26, 3, 6, 299, 5.0f, 0, 0, 2, 1.92), // H2 → D3 野戰治療陣
                new PlannedStatus(21.26, 3, 7, 299, 5.0f, 0, 0, 2, 1.92), // H2 → D4 野戰治療陣
                new PlannedStatus(22.06, 3, 0, 297, 30.0f, 0, 3723), // H2 → MT 鼓舞
                new PlannedStatus(22.06, 3, 1, 297, 30.0f, 0, 3685), // H2 → ST 鼓舞
                new PlannedStatus(22.06, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(22.06, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(22.06, 3, 4, 297, 30.0f, 0), // H2 → D1 鼓舞
                new PlannedStatus(22.06, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(22.06, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(22.06, 3, 7, 297, 30.0f, 0, 5894), // H2 → D4 鼓舞
                new PlannedStatus(30.16, 1, 1, 1898, 30.0f, 0, 1722), // ST → ST 殘暴彈
                new PlannedStatus(35.14, 0, 0, 409, 10.0f, 0, 0, 3, -0.40), // MT → MT 死鬥
                new PlannedStatus(37.14, 3, 3, 297, 30.0f, 0, 0, 4, -0.40), // H2 → H2 鼓舞
                new PlannedStatus(37.14, 3, 3, 1918, 30.0f, 0, 1438, 4, -0.40), // H2 → H2 激勵
                new PlannedStatus(38.66, 3, 5, 297, 29.0f, 0, 8600, 4, 1.12), // H2 → D2 鼓舞
                new PlannedStatus(38.79, 3, 1, 297, 29.0f, 0, 8600, 4, 1.25), // H2 → ST 鼓舞
                new PlannedStatus(38.92, 3, 4, 297, 29.0f, 0, 8600, 4, 1.38), // H2 → D1 鼓舞
                new PlannedStatus(39.05, 3, 6, 297, 29.0f, 0, 0, 4, 1.51), // H2 → D3 鼓舞
                new PlannedStatus(39.19, 3, 0, 297, 29.0f, 0, 8600, 4, 1.65), // H2 → MT 鼓舞
                new PlannedStatus(39.32, 3, 2, 297, 29.0f, 0, 8600, 4, 1.78), // H2 → H1 鼓舞
                new PlannedStatus(40.17, 0, 0, 735, 4.1f, 0, 0, 4, 2.63), // MT → MT 原初的直覺（等級 80）
                new PlannedStatus(41.06, 3, 1, 299, 4.2f, 0, 0, 5, -1.64), // H2 → ST 野戰治療陣
                new PlannedStatus(41.06, 3, 2, 299, 4.2f, 0, 0, 5, -1.64), // H2 → H1 野戰治療陣
                new PlannedStatus(41.06, 3, 4, 299, 4.2f, 0, 0, 5, -1.64), // H2 → D1 野戰治療陣
                new PlannedStatus(41.06, 3, 5, 299, 6.2f, 0, 0, 5, -1.64), // H2 → D2 野戰治療陣
                new PlannedStatus(41.06, 3, 7, 299, 4.2f, 0, 0, 5, -1.64), // H2 → D4 野戰治療陣
                new PlannedStatus(42.26, 3, 3, 299, 3.0f, 0, 0, 5, -0.44), // H2 → H2 野戰治療陣
                new PlannedStatus(42.26, 3, 6, 299, 3.0f, 0, 0, 5, -0.44), // H2 → D3 野戰治療陣
                new PlannedStatus(44.26, 1, 1, 1839, 15.0f, 0, 0, 5, 1.56), // ST → ST 光之心
                new PlannedStatus(44.26, 0, 0, 1457, 30.0f, 0, 7945, 5, 1.56), // MT → MT 擺脫
                new PlannedStatus(44.26, 0, 1, 1457, 30.0f, 0, 7892, 5, 1.56), // MT → ST 擺脫
                new PlannedStatus(44.26, 0, 2, 1457, 30.0f, 0, 4991, 5, 1.56), // MT → H1 擺脫
                new PlannedStatus(44.26, 0, 3, 1457, 30.0f, 0, 0, 5, 1.56), // MT → H2 擺脫
                new PlannedStatus(44.26, 0, 4, 1457, 30.0f, 0, 5590, 5, 1.56), // MT → D1 擺脫
                new PlannedStatus(44.26, 0, 5, 1457, 30.0f, 0, 5467, 5, 1.56), // MT → D2 擺脫
                new PlannedStatus(44.26, 0, 6, 1457, 30.0f, 0, 0, 5, 1.56), // MT → D3 擺脫
                new PlannedStatus(44.26, 0, 7, 1457, 30.0f, 0, 0, 5, 1.56), // MT → D4 擺脫
                new PlannedStatus(44.40, 1, 4, 1839, 15.0f, 0, 0, 5, 1.69), // ST → D1 光之心
                new PlannedStatus(44.53, 1, 0, 1839, 15.0f, 0, 0, 5, 1.83), // ST → MT 光之心
                new PlannedStatus(44.66, 1, 3, 1839, 15.0f, 0, 0, 5, 1.96), // ST → H2 光之心
                new PlannedStatus(44.80, 1, 7, 1839, 15.0f, 0), // ST → D4 光之心
                new PlannedStatus(44.93, 1, 5, 1839, 15.0f, 0), // ST → D2 光之心
                new PlannedStatus(45.06, 1, 2, 1839, 15.0f, 0), // ST → H1 光之心
                new PlannedStatus(45.20, 1, 6, 1839, 15.0f, 0), // ST → D3 光之心
                new PlannedStatus(45.29, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(45.29, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(45.29, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(45.29, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(45.29, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(45.29, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(45.29, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(45.55, 3, 0, 297, 30.0f, 0, 2755), // H2 → MT 鼓舞
                new PlannedStatus(45.55, 3, 1, 297, 30.0f, 0), // H2 → ST 鼓舞
                new PlannedStatus(45.55, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(45.55, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(45.55, 3, 4, 297, 30.0f, 0), // H2 → D1 鼓舞
                new PlannedStatus(45.55, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(45.55, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(45.55, 3, 7, 297, 30.0f, 0), // H2 → D4 鼓舞
                new PlannedStatus(48.09, 1, 1, 1836, 10.0f, 0), // ST → ST 超火流星
                new PlannedStatus(48.09, 3, 3, 317, 20.0f, 0), // H2 → H2 異想的幻光
                new PlannedStatus(48.22, 3, 2, 317, 20.0f, 0), // H2 → H1 異想的幻光
                new PlannedStatus(48.27, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(48.27, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(48.27, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(48.27, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(48.27, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(48.27, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(48.27, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(48.27, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(48.36, 3, 6, 317, 20.0f, 0), // H2 → D3 異想的幻光
                new PlannedStatus(48.49, 3, 0, 317, 20.0f, 0), // H2 → MT 異想的幻光
                new PlannedStatus(48.62, 3, 7, 317, 20.0f, 0), // H2 → D4 異想的幻光
                new PlannedStatus(48.76, 3, 1, 317, 20.0f, 0), // H2 → ST 異想的幻光
                new PlannedStatus(48.89, 3, 4, 317, 20.0f, 0), // H2 → D1 異想的幻光
                new PlannedStatus(49.02, 3, 5, 317, 20.0f, 0), // H2 → D2 異想的幻光
                new PlannedStatus(49.11, 3, 0, 297, 30.0f, 0), // H2 → MT 鼓舞
                new PlannedStatus(49.11, 3, 1, 297, 30.0f, 0, 5268), // H2 → ST 鼓舞
                new PlannedStatus(49.11, 3, 2, 297, 30.0f, 0, 3359), // H2 → H1 鼓舞
                new PlannedStatus(49.11, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(49.11, 3, 4, 297, 30.0f, 0, 3397), // H2 → D1 鼓舞
                new PlannedStatus(49.11, 3, 5, 297, 30.0f, 0, 3441), // H2 → D2 鼓舞
                new PlannedStatus(49.11, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(49.11, 3, 7, 297, 30.0f, 0), // H2 → D4 鼓舞
                new PlannedStatus(50.62, 1, -1, 1193, 10.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(50.75, 1, -1, 1193, 10.0f, 0), // ST → 首領 雪仇
                new PlannedStatus(51.29, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(51.29, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(51.29, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(51.29, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(51.29, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(51.29, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(51.29, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(51.29, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(54.27, 3, 0, 299, 5.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(54.27, 3, 1, 299, 5.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(54.27, 3, 2, 299, 5.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(54.27, 3, 3, 299, 5.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(54.27, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(54.27, 3, 5, 299, 5.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(54.27, 3, 6, 299, 5.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(54.27, 3, 7, 299, 5.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(54.49, 3, 0, 297, 30.0f, 0, 3399), // H2 → MT 鼓舞
                new PlannedStatus(54.49, 3, 2, 297, 30.0f, 0, 3349), // H2 → H1 鼓舞
                new PlannedStatus(54.49, 3, 3, 297, 30.0f, 0, 3432), // H2 → H2 鼓舞
                new PlannedStatus(54.49, 3, 4, 297, 30.0f, 0, 3392), // H2 → D1 鼓舞
                new PlannedStatus(54.49, 3, 5, 297, 30.0f, 0, 3364), // H2 → D2 鼓舞
                new PlannedStatus(54.49, 3, 6, 297, 30.0f, 0, 5376), // H2 → D3 鼓舞
                new PlannedStatus(54.49, 3, 7, 297, 30.0f, 0, 3284), // H2 → D4 鼓舞
                new PlannedStatus(56.00, 0, 0, 89, 15.0f, 0, 0, 6, -0.67), // MT → MT 復仇（等級 80）
                new PlannedStatus(56.40, 1, 0, 1840, 7.0f, 0, 0, 6, -0.27), // ST → MT 石之心（等級 80）
                new PlannedStatus(59.30, 3, 0, 297, 30.0f, 0, 3362), // H2 → MT 鼓舞
                new PlannedStatus(59.30, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(59.30, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(59.30, 3, 4, 297, 30.0f, 0, 3269), // H2 → D1 鼓舞
                new PlannedStatus(59.30, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(59.30, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(59.30, 3, 7, 297, 30.0f, 0), // H2 → D4 鼓舞
                new PlannedStatus(60.50, 2, 0, 1218, 15.0f, 0, 7337), // H1 → MT 神祝禱
                new PlannedStatus(68.89, 1, 1, 1191, 20.0f, 0, 0, 7, -1.07), // ST → ST 鐵壁
                new PlannedStatus(71.66, 3, 0, 297, 30.0f, 0, 4947, 7, 1.70), // H2 → MT 鼓舞
                new PlannedStatus(71.66, 3, 1, 297, 30.0f, 0, 3031, 7, 1.70), // H2 → ST 鼓舞
                new PlannedStatus(71.66, 3, 2, 297, 30.0f, 0, 0, 7, 1.70), // H2 → H1 鼓舞
                new PlannedStatus(71.66, 3, 3, 297, 30.0f, 0, 0, 7, 1.70), // H2 → H2 鼓舞
                new PlannedStatus(71.66, 3, 4, 297, 30.0f, 0, 3027, 7, 1.70), // H2 → D1 鼓舞
                new PlannedStatus(71.66, 3, 5, 297, 30.0f, 0, 3017, 7, 1.70), // H2 → D2 鼓舞
                new PlannedStatus(71.66, 3, 6, 297, 30.0f, 0, 0, 7, 1.70), // H2 → D3 鼓舞
                new PlannedStatus(71.66, 3, 7, 297, 30.0f, 0, 0, 7, 1.70), // H2 → D4 鼓舞
                new PlannedStatus(74.03, 3, 0, 299, 4.2f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(74.03, 3, 1, 299, 4.2f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(74.03, 3, 2, 299, 4.2f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(74.03, 3, 3, 299, 4.2f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(74.03, 3, 4, 299, 4.2f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(74.03, 3, 5, 299, 4.2f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(74.03, 3, 6, 299, 4.2f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(74.03, 3, 7, 299, 4.2f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(75.14, 1, 1, 1834, 15.0f, 0), // ST → ST 星雲（等級 80）
                new PlannedStatus(77.42, 3, 0, 297, 30.0f, 0, 2702), // H2 → MT 鼓舞
                new PlannedStatus(77.42, 3, 1, 297, 30.0f, 0, 2739), // H2 → ST 鼓舞
                new PlannedStatus(77.42, 3, 2, 297, 30.0f, 0, 4451), // H2 → H1 鼓舞
                new PlannedStatus(77.42, 3, 3, 297, 30.0f, 0, 2787), // H2 → H2 鼓舞
                new PlannedStatus(77.42, 3, 4, 297, 30.0f, 0, 2814), // H2 → D1 鼓舞
                new PlannedStatus(77.42, 3, 5, 297, 30.0f, 0, 2745), // H2 → D2 鼓舞
                new PlannedStatus(77.42, 3, 6, 297, 30.0f, 0, 4488), // H2 → D3 鼓舞
                new PlannedStatus(77.42, 3, 7, 297, 30.0f, 0, 2785), // H2 → D4 鼓舞
                new PlannedStatus(78.04, 3, 5, 1917, 30.0f, 0, 2585), // H2 → D2 炽天的幕帘
                new PlannedStatus(78.27, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(78.27, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(78.27, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(78.27, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(78.27, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(78.27, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(78.27, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(78.27, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(79.12, 3, 0, 1917, 30.0f, 0), // H2 → MT 炽天的幕帘
                new PlannedStatus(79.12, 3, 1, 1917, 30.0f, 0), // H2 → ST 炽天的幕帘
                new PlannedStatus(79.12, 3, 2, 1917, 30.0f, 0, 2648), // H2 → H1 炽天的幕帘
                new PlannedStatus(79.12, 3, 3, 1917, 30.0f, 0, 2735), // H2 → H2 炽天的幕帘
                new PlannedStatus(79.12, 3, 4, 1917, 30.0f, 0), // H2 → D1 炽天的幕帘
                new PlannedStatus(79.12, 3, 6, 1917, 30.0f, 0, 2667), // H2 → D3 炽天的幕帘
                new PlannedStatus(79.12, 3, 7, 1917, 30.0f, 0, 4348), // H2 → D4 炽天的幕帘
                new PlannedStatus(80.19, 6, 0, 1826, 16.4f, 0), // D3 → MT 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 1, 1826, 16.3f, 0), // D3 → ST 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 2, 1826, 16.2f, 0), // D3 → H1 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 3, 1826, 15.8f, 0), // D3 → H2 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 4, 1826, 15.6f, 0), // D3 → D1 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 5, 1826, 16.0f, 0), // D3 → D2 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 6, 1826, 15.5f, 0), // D3 → D3 防守之桑巴（等級 80）
                new PlannedStatus(80.19, 6, 7, 1826, 15.9f, 0), // D3 → D4 防守之桑巴（等級 80）
                new PlannedStatus(81.04, 2, 0, 1873, 2.8f, 0), // H1 → MT 節制
                new PlannedStatus(81.04, 2, 1, 1873, 2.8f, 0), // H1 → ST 節制
                new PlannedStatus(81.04, 2, 2, 1873, 2.8f, 0), // H1 → H1 節制
                new PlannedStatus(81.04, 2, 3, 1873, 2.8f, 0), // H1 → H2 節制
                new PlannedStatus(81.04, 2, 4, 1873, 2.8f, 0), // H1 → D1 節制
                new PlannedStatus(81.04, 2, 5, 1873, 2.8f, 0), // H1 → D2 節制
                new PlannedStatus(81.04, 2, 6, 1873, 2.8f, 0), // H1 → D3 節制
                new PlannedStatus(81.04, 2, 7, 1873, 2.8f, 0), // H1 → D4 節制
                new PlannedStatus(81.26, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(81.26, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(81.26, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(81.26, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(81.26, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(81.26, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(81.26, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(81.26, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(81.40, 3, 1, 1917, 30.0f, 0, 1574), // H2 → ST 炽天的幕帘
                new PlannedStatus(82.11, 1, 0, 1840, 7.0f, 0), // ST → MT 石之心（等級 80）
                new PlannedStatus(82.83, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(83.86, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(83.86, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(83.86, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(83.86, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(83.86, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(83.86, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(83.86, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(83.86, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(84.26, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(84.26, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(84.26, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(84.26, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(84.26, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(84.26, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(84.26, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(84.26, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(85.33, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(85.47, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(85.51, 3, 7, 1917, 30.0f, 0), // H2 → D4 炽天的幕帘
                new PlannedStatus(86.18, 3, 0, 297, 30.0f, 0, 3401), // H2 → MT 鼓舞
                new PlannedStatus(86.18, 3, 1, 297, 30.0f, 0, 2714), // H2 → ST 鼓舞
                new PlannedStatus(86.18, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(86.18, 3, 3, 297, 30.0f, 0, 2839), // H2 → H2 鼓舞
                new PlannedStatus(86.18, 3, 4, 297, 30.0f, 0, 4426), // H2 → D1 鼓舞
                new PlannedStatus(86.18, 3, 5, 297, 30.0f, 0, 4352), // H2 → D2 鼓舞
                new PlannedStatus(86.18, 3, 6, 297, 30.0f, 0, 4314), // H2 → D3 鼓舞
                new PlannedStatus(86.18, 3, 7, 297, 30.0f, 0, 2857), // H2 → D4 鼓舞
                new PlannedStatus(86.31, 0, 1, 1858, 6.0f, 0), // MT → ST 原初的勇猛（對象）
                new PlannedStatus(86.85, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(86.85, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(86.85, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(86.85, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(86.85, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(86.85, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(86.85, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(86.85, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(86.94, 2, 2, 1219, 10.0f, 0), // H1 → H1 全大赦（告解）
                new PlannedStatus(87.08, 2, 6, 1219, 10.0f, 0), // H1 → D3 全大赦（告解）
                new PlannedStatus(87.21, 2, 7, 1219, 10.0f, 0, 0, 8, -1.92), // H1 → D4 全大赦（告解）
                new PlannedStatus(87.25, 3, 0, 299, 5.0f, 0, 0, 8, -1.88), // H2 → MT 野戰治療陣
                new PlannedStatus(87.25, 3, 1, 299, 5.0f, 0, 0, 8, -1.88), // H2 → ST 野戰治療陣
                new PlannedStatus(87.25, 3, 2, 299, 5.0f, 0, 0, 8, -1.88), // H2 → H1 野戰治療陣
                new PlannedStatus(87.25, 3, 3, 299, 5.0f, 0, 0, 8, -1.88), // H2 → H2 野戰治療陣
                new PlannedStatus(87.25, 3, 4, 299, 5.0f, 0, 0, 8, -1.88), // H2 → D1 野戰治療陣
                new PlannedStatus(87.25, 3, 5, 299, 5.0f, 0, 0, 8, -1.88), // H2 → D2 野戰治療陣
                new PlannedStatus(87.25, 3, 6, 299, 5.0f, 0, 0, 8, -1.88), // H2 → D3 野戰治療陣
                new PlannedStatus(87.25, 3, 7, 299, 5.0f, 0, 0, 8, -1.88), // H2 → D4 野戰治療陣
                new PlannedStatus(87.34, 2, 3, 1219, 10.0f, 0, 0, 8, -1.79), // H1 → H2 全大赦（告解）
                new PlannedStatus(87.48, 2, 5, 1219, 10.0f, 0, 0, 8, -1.66), // H1 → D2 全大赦（告解）
                new PlannedStatus(87.48, 3, 0, 1917, 30.0f, 0, 3295, 8, -1.66), // H2 → MT 炽天的幕帘
                new PlannedStatus(87.48, 3, 1, 1917, 30.0f, 0, 4295, 8, -1.66), // H2 → ST 炽天的幕帘
                new PlannedStatus(87.48, 3, 2, 1917, 30.0f, 0, 2634, 8, -1.66), // H2 → H1 炽天的幕帘
                new PlannedStatus(87.48, 3, 3, 1917, 30.0f, 0, 4178, 8, -1.66), // H2 → H2 炽天的幕帘
                new PlannedStatus(87.48, 3, 4, 1917, 30.0f, 0, 4152, 8, -1.66), // H2 → D1 炽天的幕帘
                new PlannedStatus(87.48, 3, 5, 1917, 30.0f, 0, 4144, 8, -1.66), // H2 → D2 炽天的幕帘
                new PlannedStatus(87.48, 3, 6, 1917, 30.0f, 0, 0, 8, -1.66), // H2 → D3 炽天的幕帘
                new PlannedStatus(87.48, 3, 7, 1917, 30.0f, 0, 2763, 8, -1.66), // H2 → D4 炽天的幕帘
                new PlannedStatus(87.61, 2, 4, 1219, 10.0f, 0, 0, 8, -1.52), // H1 → D1 全大赦（告解）
                new PlannedStatus(87.74, 2, 0, 1219, 10.0f, 0, 0, 8, -1.39), // H1 → MT 全大赦（告解）
                new PlannedStatus(87.88, 2, 1, 1219, 10.0f, 0, 0, 8, -1.25), // H1 → ST 全大赦（告解）
                new PlannedStatus(87.88, 5, -1, 1195, 10.0f, 0, 0, 8, -1.25), // D2 → 首領 牽制
                new PlannedStatus(89.49, 3, 0, 297, 30.0f, 0, 3364, 8, 0.36), // H2 → MT 鼓舞
                new PlannedStatus(89.49, 3, 1, 297, 30.0f, 0, 2794, 8, 0.36), // H2 → ST 鼓舞
                new PlannedStatus(89.49, 3, 2, 297, 30.0f, 0, 2699, 8, 0.36), // H2 → H1 鼓舞
                new PlannedStatus(89.49, 3, 3, 297, 30.0f, 0, 2735, 8, 0.36), // H2 → H2 鼓舞
                new PlannedStatus(89.49, 3, 4, 297, 30.0f, 0, 2831, 8, 0.36), // H2 → D1 鼓舞
                new PlannedStatus(89.49, 3, 5, 297, 30.0f, 0, 2846, 8, 0.36), // H2 → D2 鼓舞
                new PlannedStatus(89.49, 3, 6, 297, 30.0f, 0, 0, 8, 0.36), // H2 → D3 鼓舞
                new PlannedStatus(89.49, 3, 7, 297, 30.0f, 0, 2781, 8, 0.36), // H2 → D4 鼓舞
                new PlannedStatus(89.85, 2, 0, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → MT 節制
                new PlannedStatus(89.85, 2, 1, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → ST 節制
                new PlannedStatus(89.85, 2, 2, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → H1 節制
                new PlannedStatus(89.85, 2, 3, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → H2 節制
                new PlannedStatus(89.85, 2, 4, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → D1 節制
                new PlannedStatus(89.85, 2, 5, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → D2 節制
                new PlannedStatus(89.85, 2, 6, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → D3 節制
                new PlannedStatus(89.85, 2, 7, 1873, 3.0f, 0, 0, 8, 0.72), // H1 → D4 節制
                new PlannedStatus(92.89, 2, 0, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → MT 節制
                new PlannedStatus(92.89, 2, 1, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → ST 節制
                new PlannedStatus(92.89, 2, 2, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → H1 節制
                new PlannedStatus(92.89, 2, 3, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → H2 節制
                new PlannedStatus(92.89, 2, 4, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → D1 節制
                new PlannedStatus(92.89, 2, 5, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → D2 節制
                new PlannedStatus(92.89, 2, 6, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → D3 節制
                new PlannedStatus(92.89, 2, 7, 1873, 3.0f, 0, 0, 9, 1.03), // H1 → D4 節制
                new PlannedStatus(93.11, 3, 2, 1917, 30.0f, 0, 2517, 9, 1.25), // H2 → H1 炽天的幕帘
                new PlannedStatus(94.31, 3, 0, 297, 30.0f, 0, 2705), // H2 → MT 鼓舞
                new PlannedStatus(94.31, 3, 1, 297, 30.0f, 0, 2754), // H2 → ST 鼓舞
                new PlannedStatus(94.31, 3, 2, 297, 30.0f, 0, 4376), // H2 → H1 鼓舞
                new PlannedStatus(94.31, 3, 3, 297, 30.0f, 0, 4420), // H2 → H2 鼓舞
                new PlannedStatus(94.31, 3, 4, 297, 30.0f, 0, 2860), // H2 → D1 鼓舞
                new PlannedStatus(94.31, 3, 5, 297, 30.0f, 0, 2817), // H2 → D2 鼓舞
                new PlannedStatus(94.31, 3, 6, 297, 30.0f, 0, 4406), // H2 → D3 鼓舞
                new PlannedStatus(94.31, 3, 7, 297, 30.0f, 0, 2822), // H2 → D4 鼓舞
                new PlannedStatus(94.72, 1, 1, 1832, 20.0f, 0), // ST → ST 偽裝
                new PlannedStatus(95.88, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(95.88, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(95.88, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(95.88, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(95.88, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(95.88, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(95.88, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(95.88, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(96.41, 3, 1, 1917, 30.0f, 0, 1644), // H2 → ST 炽天的幕帘
                new PlannedStatus(98.87, 2, 0, 1873, 5.0f, 0), // H1 → MT 節制
                new PlannedStatus(98.87, 2, 1, 1873, 5.0f, 0), // H1 → ST 節制
                new PlannedStatus(98.87, 2, 2, 1873, 5.0f, 0), // H1 → H1 節制
                new PlannedStatus(98.87, 2, 3, 1873, 5.0f, 0), // H1 → H2 節制
                new PlannedStatus(98.87, 2, 4, 1873, 5.0f, 0), // H1 → D1 節制
                new PlannedStatus(98.87, 2, 5, 1873, 5.0f, 0), // H1 → D2 節制
                new PlannedStatus(98.87, 2, 6, 1873, 5.0f, 0), // H1 → D3 節制
                new PlannedStatus(98.87, 2, 7, 1873, 5.0f, 0), // H1 → D4 節制
                new PlannedStatus(107.19, 1, 1, 1898, 30.0f, 0, 0, 10, -1.83), // ST → ST 殘暴彈
                new PlannedStatus(107.19, 3, 0, 299, 4.1f, 0, 0, 10, -1.83), // H2 → MT 野戰治療陣
                new PlannedStatus(107.19, 3, 1, 299, 4.1f, 0, 0, 10, -1.83), // H2 → ST 野戰治療陣
                new PlannedStatus(107.19, 3, 2, 299, 4.1f, 0, 0, 10, -1.83), // H2 → H1 野戰治療陣
                new PlannedStatus(107.19, 3, 4, 299, 4.1f, 0, 0, 10, -1.83), // H2 → D1 野戰治療陣
                new PlannedStatus(107.19, 3, 5, 299, 4.1f, 0, 0, 10, -1.83), // H2 → D2 野戰治療陣
                new PlannedStatus(107.19, 3, 6, 299, 4.1f, 0, 0, 10, -1.83), // H2 → D3 野戰治療陣
                new PlannedStatus(107.19, 3, 7, 299, 4.1f, 0, 0, 10, -1.83), // H2 → D4 野戰治療陣
                new PlannedStatus(108.89, 1, 1, 1840, 7.0f, 0, 0, 10, -0.13), // ST → ST 石之心（等級 80）
                new PlannedStatus(111.26, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(111.26, 3, 1, 299, 5.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(111.26, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(111.26, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(111.26, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(111.26, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(111.26, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(111.26, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(111.39, 1, -1, 1193, 8.5f, 0), // ST → 首領 雪仇
                new PlannedStatus(111.53, 1, -1, 1193, 11.5f, 0), // ST → 首領 雪仇
                new PlannedStatus(112.47, 5, 5, 488, 20.0f, 0, 6432), // D2 → D2 殘影
                new PlannedStatus(113.72, 3, 0, 297, 30.0f, 0, 4383, 11, -1.56), // H2 → MT 鼓舞
                new PlannedStatus(113.72, 3, 1, 297, 30.0f, 0, 0, 11, -1.56), // H2 → ST 鼓舞
                new PlannedStatus(113.72, 3, 2, 297, 30.0f, 0, 0, 11, -1.56), // H2 → H1 鼓舞
                new PlannedStatus(113.72, 3, 3, 297, 30.0f, 0, 0, 11, -1.56), // H2 → H2 鼓舞
                new PlannedStatus(113.72, 3, 4, 297, 30.0f, 0, 2749, 11, -1.56), // H2 → D1 鼓舞
                new PlannedStatus(113.72, 3, 5, 297, 30.0f, 0, 2743, 11, -1.56), // H2 → D2 鼓舞
                new PlannedStatus(113.72, 3, 6, 297, 30.0f, 0, 0, 11, -1.56), // H2 → D3 鼓舞
                new PlannedStatus(113.72, 3, 7, 297, 30.0f, 0, 0, 11, -1.56), // H2 → D4 鼓舞
                new PlannedStatus(114.25, 3, 0, 299, 3.0f, 0, 0, 11, -1.03), // H2 → MT 野戰治療陣
                new PlannedStatus(114.25, 3, 2, 299, 3.0f, 0, 0, 11, -1.03), // H2 → H1 野戰治療陣
                new PlannedStatus(114.25, 3, 3, 299, 3.0f, 0, 0, 11, -1.03), // H2 → H2 野戰治療陣
                new PlannedStatus(114.25, 3, 5, 299, 3.0f, 0, 0, 11, -1.03), // H2 → D2 野戰治療陣
                new PlannedStatus(114.25, 3, 6, 299, 3.0f, 0, 0, 11, -1.03), // H2 → D3 野戰治療陣
                new PlannedStatus(114.25, 3, 7, 299, 3.0f, 0, 0, 11, -1.03), // H2 → D4 野戰治療陣
                new PlannedStatus(117.25, 3, 0, 299, 3.0f, 0, 0, 11, 1.97), // H2 → MT 野戰治療陣
                new PlannedStatus(117.25, 3, 2, 299, 3.0f, 0, 0, 11, 1.97), // H2 → H1 野戰治療陣
                new PlannedStatus(117.25, 3, 3, 299, 3.0f, 0, 0, 11, 1.97), // H2 → H2 野戰治療陣
                new PlannedStatus(117.25, 3, 4, 299, 3.0f, 0, 0, 11, 1.97), // H2 → D1 野戰治療陣
                new PlannedStatus(117.25, 3, 5, 299, 3.0f, 0, 0, 11, 1.97), // H2 → D2 野戰治療陣
                new PlannedStatus(117.25, 3, 6, 299, 3.0f, 0, 0, 11, 1.97), // H2 → D3 野戰治療陣
                new PlannedStatus(117.25, 3, 7, 299, 3.0f, 0, 0, 11, 1.97), // H2 → D4 野戰治療陣
                new PlannedStatus(120.28, 3, 0, 299, 2.7f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(120.28, 3, 1, 299, 2.7f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(120.28, 3, 2, 299, 2.7f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(120.28, 3, 3, 299, 2.7f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(120.28, 3, 4, 299, 2.7f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(120.28, 3, 5, 299, 2.7f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(120.28, 3, 6, 299, 2.7f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(120.28, 3, 7, 299, 2.7f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(122.43, 3, 0, 297, 30.0f, 0), // H2 → MT 鼓舞
                new PlannedStatus(122.43, 3, 1, 297, 30.0f, 0), // H2 → ST 鼓舞
                new PlannedStatus(122.43, 3, 4, 297, 30.0f, 0), // H2 → D1 鼓舞
                new PlannedStatus(122.43, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(122.43, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(122.43, 3, 7, 297, 30.0f, 0), // H2 → D4 鼓舞
            },
            new PlannedCast[]
            {
                new PlannedCast(3.47, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(3.74, 1, 16139, -1), // ST 殘暴彈
                new PlannedCast(6.80, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(8.45, 0, 45, -1), // MT 技能 45（Storm's Eye）
                new PlannedCast(9.20, 1, 16161, 0), // ST 石之心
                new PlannedCast(11.60, 0, 3551, 0), // MT 原初的直覺
                new PlannedCast(12.14, 4, 83, 4), // D1 技能 83（Life Surge）
                new PlannedCast(13.43, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(13.56, 7, 7560, -1), // D4 昏亂
                new PlannedCast(15.96, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(16.63, 0, 7535, -1), // MT 雪仇
                new PlannedCast(17.61, 4, 7549, -1), // D1 牽制
                new PlannedCast(18.45, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(20.59, 1, 16139, -1), // ST 殘暴彈
                new PlannedCast(21.35, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(22.06, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(22.55, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(23.53, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(28.56, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(30.16, 1, 16139, -1), // ST 殘暴彈
                new PlannedCast(31.05, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(31.89, 5, 7542, 5), // D2 技能 7542（Bloodbath）
                new PlannedCast(35.14, 0, 43, 0), // MT 死鬥
                new PlannedCast(36.03, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(37.14, 3, 185, 3), // H2 技能 185（Adloquium）
                new PlannedCast(39.45, 6, 7541, 6), // D3 內丹
                new PlannedCast(39.54, 0, 3551, 0), // MT 原初的直覺
                new PlannedCast(40.43, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(41.06, 0, 45, -1), // MT 技能 45（Storm's Eye）
                new PlannedCast(41.24, 2, 3570, 7), // H1 技能 3570（Tetragrammaton）
                new PlannedCast(42.39, 2, 140, 0), // H1 技能 140（Benediction）
                new PlannedCast(43.59, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(43.64, 1, 16160, -1), // ST 光之心
                new PlannedCast(44.26, 0, 7388, -1), // MT 擺脫
                new PlannedCast(45.55, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(46.80, 3, 16538, 3), // H2 技能 16538（Fey Illumination）
                new PlannedCast(48.09, 1, 16152, 1), // ST 超火流星
                new PlannedCast(48.62, 0, 45, -1), // MT 技能 45（Storm's Eye）
                new PlannedCast(49.11, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(49.95, 1, 7535, -1), // ST 雪仇
                new PlannedCast(51.29, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(54.49, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(55.38, 0, 44, 0), // MT 復仇
                new PlannedCast(55.56, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(55.78, 1, 16161, 0), // ST 石之心
                new PlannedCast(56.58, 3, 3583, -1), // H2 技能 3583（Indomitability）
                new PlannedCast(57.11, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(59.30, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(59.61, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(59.70, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(62.11, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(63.09, 7, 25830, 7), // D4 技能 25830（Rekindle）
                new PlannedCast(67.11, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(68.22, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(71.08, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(71.66, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(73.40, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(73.58, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(74.60, 1, 16148, 1), // ST 星雲
                new PlannedCast(75.58, 4, 83, 4), // D1 技能 83（Life Surge）
                new PlannedCast(76.30, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(76.52, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(76.97, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(77.42, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(78.98, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(80.19, 6, 16012, -1), // D3 技能 16012（Shield Samba）
                new PlannedCast(80.41, 2, 16536, 2), // H1 節制
                new PlannedCast(81.49, 1, 16161, 0), // ST 石之心
                new PlannedCast(82.20, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(82.92, 0, 40, 0), // MT 技能 40（Thrill of Battle）
                new PlannedCast(84.03, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(84.70, 0, 7535, -1), // MT 雪仇
                new PlannedCast(85.69, 0, 16464, 1), // MT 技能 16464（Nascent Flash）
                new PlannedCast(86.18, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(86.94, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(87.34, 5, 7549, -1), // D2 牽制
                new PlannedCast(89.04, 0, 45, -1), // MT 技能 45（Storm's Eye）
                new PlannedCast(89.49, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(91.54, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(93.33, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(94.09, 1, 16140, 1), // ST 偽裝
                new PlannedCast(94.31, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(94.36, 6, 16015, -1), // D3 技能 16015（Curing Waltz）
                new PlannedCast(96.32, 3, 3583, -1), // H2 技能 3583（Indomitability）
                new PlannedCast(96.55, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(99.05, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(101.56, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(106.57, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(106.57, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(107.19, 1, 16139, -1), // ST 殘暴彈
                new PlannedCast(108.27, 1, 16161, 1), // ST 石之心
                new PlannedCast(109.07, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(110.77, 1, 7535, -1), // ST 雪仇
                new PlannedCast(111.53, 5, 7541, 5), // D2 內丹
                new PlannedCast(112.06, 5, 2241, 5), // D2 殘影
                new PlannedCast(113.72, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(114.07, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(114.25, 0, 45, -1), // MT 技能 45（Storm's Eye）
                new PlannedCast(116.26, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(116.75, 0, 3549, -1), // MT 技能 3549（Fell Cleave）
                new PlannedCast(119.30, 0, 31, -1), // MT 技能 31（Heavy Swing）
                new PlannedCast(122.43, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(122.88, 2, 133, -1), // H1 技能 133（Medica II）
            },
            new PlannedHeal[]
            {
                new PlannedHeal(4.80, 1, 1, 1900, false, 16139),
                new PlannedHeal(5.60, -1, 0, 1784, false, 802),
                new PlannedHeal(6.85, 0, 0, 467, true, 1302),
                new PlannedHeal(7.43, 3, 0, 1363, true, 1001944),
                new PlannedHeal(7.43, 3, 1, 1367, true, 1001944),
                new PlannedHeal(7.43, 3, 2, 1366, true, 1001944),
                new PlannedHeal(7.43, 3, 3, 1362, true, 1001944),
                new PlannedHeal(7.43, 3, 4, 1378, true, 1001944),
                new PlannedHeal(7.43, 3, 5, 1388, true, 1001944),
                new PlannedHeal(7.43, 3, 6, 2170, true, 1001944),
                new PlannedHeal(7.43, 3, 7, 1351, true, 1001944),
                new PlannedHeal(8.80, -1, 0, 1823, false, 802),
                new PlannedHeal(9.25, 3, 0, 1380, true, 1001944),
                new PlannedHeal(9.25, 3, 1, 1362, true, 1001944),
                new PlannedHeal(9.25, 3, 2, 1347, true, 1001944),
                new PlannedHeal(9.25, 3, 3, 1405, true, 1001944),
                new PlannedHeal(9.25, 3, 4, 2142, true, 1001944),
                new PlannedHeal(9.25, 3, 5, 1385, true, 1001944),
                new PlannedHeal(9.25, 3, 6, 1410, true, 1001944),
                new PlannedHeal(9.25, 3, 7, 1354, true, 1001944),
                new PlannedHeal(9.87, 0, 0, 467, true, 1302),
                new PlannedHeal(11.96, 1, 0, 2850, true, 1001835),
                new PlannedHeal(12.00, -1, 0, 2759, false, 802, 1, -0.04),
                new PlannedHeal(12.27, 3, 0, 1365, true, 1001944),
                new PlannedHeal(12.27, 3, 1, 2169, true, 1001944),
                new PlannedHeal(12.27, 3, 2, 1383, true, 1001944),
                new PlannedHeal(12.27, 3, 3, 1382, true, 1001944),
                new PlannedHeal(12.27, 3, 4, 2200, true, 1001944),
                new PlannedHeal(12.27, 3, 5, 2243, true, 1001944),
                new PlannedHeal(12.27, 3, 6, 2242, true, 1001944),
                new PlannedHeal(12.27, 3, 7, 2156, true, 1001944),
                new PlannedHeal(12.85, 0, 0, 467, true, 1302),
                new PlannedHeal(14.09, 0, 0, 4112, false, 3549),
                new PlannedHeal(14.85, -1, 2, 978, true, 1000315),
                new PlannedHeal(14.98, -1, 0, 1096, true, 1000315),
                new PlannedHeal(14.98, 1, 0, 4526, true, 1001835),
                new PlannedHeal(15.16, -1, 6, 1024, true, 1000315),
                new PlannedHeal(15.16, -1, 7, 1366, true, 1000315),
                new PlannedHeal(15.25, -1, 3, 989, true, 1000315),
                new PlannedHeal(15.25, -1, 5, 935, true, 1000315),
                new PlannedHeal(15.25, 3, 0, 1411, true, 1001944),
                new PlannedHeal(15.25, 3, 1, 1409, true, 1001944),
                new PlannedHeal(15.25, 3, 2, 1349, true, 1001944),
                new PlannedHeal(15.25, 3, 3, 1383, true, 1001944),
                new PlannedHeal(15.25, 3, 4, 1338, true, 1001944),
                new PlannedHeal(15.25, 3, 5, 1336, true, 1001944),
                new PlannedHeal(15.25, 3, 6, 1394, true, 1001944),
                new PlannedHeal(15.25, 3, 7, 1389, true, 1001944),
                new PlannedHeal(15.34, -1, 4, 991, true, 1000315),
                new PlannedHeal(15.47, -1, 1, 1350, true, 1000315),
                new PlannedHeal(15.65, 4, 4, 2585, false, 1000116),
                new PlannedHeal(15.87, 0, 0, 467, true, 1302),
                new PlannedHeal(16.58, 0, 0, 4249, false, 3549),
                new PlannedHeal(17.87, -1, 2, 937, true, 1000315),
                new PlannedHeal(17.96, -1, 0, 756, true, 1000315),
                new PlannedHeal(17.96, 1, 0, 3125, true, 1001835),
                new PlannedHeal(18.14, -1, 6, 953, true, 1000315),
                new PlannedHeal(18.14, -1, 7, 966, true, 1000315),
                new PlannedHeal(18.27, -1, 3, 1412, true, 1000315),
                new PlannedHeal(18.27, -1, 5, 1346, true, 1000315),
                new PlannedHeal(18.27, 3, 0, 2161, true, 1001944),
                new PlannedHeal(18.27, 3, 1, 1350, true, 1001944),
                new PlannedHeal(18.27, 3, 2, 1397, true, 1001944),
                new PlannedHeal(18.27, 3, 3, 2245, true, 1001944),
                new PlannedHeal(18.27, 3, 4, 1349, true, 1001944),
                new PlannedHeal(18.27, 3, 5, 1399, true, 1001944),
                new PlannedHeal(18.27, 3, 6, 2170, true, 1001944),
                new PlannedHeal(18.27, 3, 7, 1334, true, 1001944),
                new PlannedHeal(18.32, -1, 4, 965, true, 1000315),
                new PlannedHeal(18.49, -1, 1, 1430, true, 1000315),
                new PlannedHeal(18.85, 0, 0, 467, true, 1302),
                new PlannedHeal(20.72, 1, 1, 464, true, 1302),
                new PlannedHeal(20.81, 4, 4, 328, true, 1302),
                new PlannedHeal(20.85, -1, 2, 1342, true, 1000315),
                new PlannedHeal(20.94, -1, 0, 808, true, 1000315),
                new PlannedHeal(20.94, 1, 0, 3338, true, 1001835),
                new PlannedHeal(20.94, 2, 0, 3152, true, 1000158),
                new PlannedHeal(21.12, -1, 6, 1011, true, 1000315),
                new PlannedHeal(21.12, -1, 7, 962, true, 1000315),
                new PlannedHeal(21.26, -1, 3, 975, true, 1000315),
                new PlannedHeal(21.26, -1, 5, 1303, true, 1000315),
                new PlannedHeal(21.26, 3, 0, 1402, true, 1001944),
                new PlannedHeal(21.26, 3, 1, 1381, true, 1001944),
                new PlannedHeal(21.26, 3, 2, 1399, true, 1001944),
                new PlannedHeal(21.26, 3, 3, 1388, true, 1001944),
                new PlannedHeal(21.26, 3, 4, 1391, true, 1001944),
                new PlannedHeal(21.26, 3, 5, 2239, true, 1001944),
                new PlannedHeal(21.26, 3, 6, 1396, true, 1001944),
                new PlannedHeal(21.26, 3, 7, 1365, true, 1001944),
                new PlannedHeal(21.30, -1, 4, 938, true, 1000315),
                new PlannedHeal(21.48, -1, 1, 1002, true, 1000315),
                new PlannedHeal(21.66, 1, 1, 1938, false, 16139, 2, 1.16),
                new PlannedHeal(21.88, 0, 0, 467, true, 1302),
                new PlannedHeal(21.92, 2, 2, 6630, false, 16534, 2, 1.43),
                new PlannedHeal(22.06, 2, 2, 293, true, 1302),
                new PlannedHeal(22.06, 2, 6, 4052, false, 16534, 2, 1.56),
                new PlannedHeal(22.19, 2, 5, 4217, false, 16534, 2, 1.69),
                new PlannedHeal(22.19, 5, 5, 321, true, 1302),
                new PlannedHeal(22.33, 2, 3, 4173, false, 16534, 2, 1.83),
                new PlannedHeal(22.46, 2, 7, 4061, false, 16534, 2, 1.96),
                new PlannedHeal(22.59, 2, 4, 4057, false, 16534, 2, 2.09),
                new PlannedHeal(22.73, 2, 1, 4046, false, 16534, 2, 2.23),
                new PlannedHeal(22.86, 2, 0, 6834, false, 16534),
                new PlannedHeal(23.04, 6, 6, 322, true, 1302),
                new PlannedHeal(23.08, 3, 3, 293, true, 1302),
                new PlannedHeal(23.17, 3, 3, 5116, false, 186),
                new PlannedHeal(23.31, 3, 2, 5170, false, 186),
                new PlannedHeal(23.35, 2, 2, 9003, false, 3571),
                new PlannedHeal(23.44, 3, 7, 5126, false, 186),
                new PlannedHeal(23.49, 2, 6, 5578, false, 3571),
                new PlannedHeal(23.57, 3, 6, 3193, false, 186),
                new PlannedHeal(23.62, 2, 5, 5661, false, 3571),
                new PlannedHeal(23.71, 3, 5, 3243, false, 186),
                new PlannedHeal(23.75, 7, 7, 293, true, 1302),
                new PlannedHeal(23.80, 4, 4, 328, true, 1302),
                new PlannedHeal(23.84, 3, 4, 3205, false, 186),
                new PlannedHeal(23.89, -1, 2, 930, true, 1000315),
                new PlannedHeal(23.89, 2, 3, 5386, false, 3571),
                new PlannedHeal(23.98, -1, 0, 1180, true, 1000315),
                new PlannedHeal(23.98, 1, 0, 4875, true, 1001835),
                new PlannedHeal(23.98, 2, 0, 4605, true, 1000158),
                new PlannedHeal(23.98, 3, 1, 3205, false, 186),
                new PlannedHeal(24.02, 2, 7, 5557, false, 3571),
                new PlannedHeal(24.11, 3, 0, 3238, false, 186),
                new PlannedHeal(24.15, -1, 6, 953, true, 1000315),
                new PlannedHeal(24.15, -1, 7, 974, true, 1000315),
                new PlannedHeal(24.15, 2, 4, 8845, false, 3571),
                new PlannedHeal(24.29, -1, 3, 1414, true, 1000315),
                new PlannedHeal(24.29, -1, 5, 1377, true, 1000315),
                new PlannedHeal(24.33, -1, 4, 935, true, 1000315),
                new PlannedHeal(24.42, 2, 0, 9038, false, 3571),
                new PlannedHeal(24.47, -1, 1, 948, true, 1000315),
                new PlannedHeal(26.02, 6, 6, 322, true, 1302),
                new PlannedHeal(26.74, 1, 1, 464, true, 1302),
                new PlannedHeal(26.87, -1, 2, 1012, true, 1000315),
                new PlannedHeal(26.96, -1, 0, 980, true, 1000315),
                new PlannedHeal(26.96, 1, 0, 4048, true, 1001835),
                new PlannedHeal(26.96, 2, 0, 3824, true, 1000158),
                new PlannedHeal(27.14, -1, 6, 989, true, 1000315),
                new PlannedHeal(27.14, -1, 7, 1380, true, 1000315),
                new PlannedHeal(27.27, -1, 3, 1335, true, 1000315),
                new PlannedHeal(27.27, -1, 5, 1000, true, 1000315),
                new PlannedHeal(27.31, -1, 4, 961, true, 1000315),
                new PlannedHeal(27.49, -1, 1, 991, true, 1000315),
                new PlannedHeal(29.05, 6, 6, 322, true, 1302),
                new PlannedHeal(29.71, 1, 1, 464, true, 1302),
                new PlannedHeal(29.85, -1, 2, 1362, true, 1000315),
                new PlannedHeal(29.98, -1, 0, 778, true, 1000315),
                new PlannedHeal(29.98, 2, 0, 3035, true, 1000158),
                new PlannedHeal(30.07, 0, 0, 2544, false, 42),
                new PlannedHeal(30.16, -1, 6, 946, true, 1000315),
                new PlannedHeal(30.16, -1, 7, 1017, true, 1000315),
                new PlannedHeal(30.25, -1, 3, 946, true, 1000315),
                new PlannedHeal(30.25, -1, 5, 969, true, 1000315),
                new PlannedHeal(30.34, -1, 4, 1008, true, 1000315),
                new PlannedHeal(30.47, -1, 1, 1384, true, 1000315),
                new PlannedHeal(30.87, 0, 0, 467, true, 1302),
                new PlannedHeal(31.22, 1, 1, 1722, false, 16139),
                new PlannedHeal(32.73, 1, 1, 464, true, 1302),
                new PlannedHeal(32.87, -1, 2, 943, true, 1000315),
                new PlannedHeal(32.96, -1, 0, 858, true, 1000315),
                new PlannedHeal(32.96, 2, 0, 3350, true, 1000158),
                new PlannedHeal(33.13, -1, 6, 945, true, 1000315),
                new PlannedHeal(33.13, -1, 7, 1425, true, 1000315),
                new PlannedHeal(33.27, -1, 3, 946, true, 1000315),
                new PlannedHeal(33.27, -1, 5, 946, true, 1000315),
                new PlannedHeal(33.31, -1, 4, 940, true, 1000315),
                new PlannedHeal(33.49, -1, 1, 1356, true, 1000315),
                new PlannedHeal(33.85, 0, 0, 467, true, 1302),
                new PlannedHeal(35.72, 1, 1, 464, true, 1302),
                new PlannedHeal(35.94, 2, 0, 2664, true, 1000158),
                new PlannedHeal(36.87, 0, 0, 467, true, 1302),
                new PlannedHeal(38.12, 3, 3, 6880, false, 185, 4, -0.22),
                new PlannedHeal(38.74, 1, 1, 464, true, 1302),
                new PlannedHeal(39.85, 0, 0, 467, true, 1302),
                new PlannedHeal(40.08, 6, 6, 7330, false, 7541, 4, 1.74),
                new PlannedHeal(41.02, 6, 6, 322, true, 1302),
                new PlannedHeal(41.06, 3, 1, 1219, true, 1001944),
                new PlannedHeal(41.06, 3, 2, 2015, true, 1001944),
                new PlannedHeal(41.06, 3, 4, 1934, true, 1001944),
                new PlannedHeal(41.06, 3, 5, 1227, true, 1001944),
                new PlannedHeal(41.06, 3, 7, 1241, true, 1001944),
                new PlannedHeal(41.73, 1, 1, 464, true, 1302),
                new PlannedHeal(41.77, 2, 7, 8707, false, 3570, 5, -1.74),
                new PlannedHeal(41.77, 7, 7, 293, true, 1302),
                new PlannedHeal(42.26, 3, 1, 1271, true, 1001944),
                new PlannedHeal(42.26, 3, 2, 1228, true, 1001944),
                new PlannedHeal(42.26, 3, 3, 1940, true, 1001944),
                new PlannedHeal(42.26, 3, 4, 1943, true, 1001944),
                new PlannedHeal(42.26, 3, 5, 1276, true, 1001944),
                new PlannedHeal(42.26, 3, 6, 1996, true, 1001944),
                new PlannedHeal(42.26, 3, 7, 2035, true, 1001944),
                new PlannedHeal(42.70, 0, 0, 3674, false, 45, 5, -0.80),
                new PlannedHeal(42.88, 0, 0, 467, true, 1302),
                new PlannedHeal(43.02, 2, 0, 46736, false, 140, 5, -0.49),
                new PlannedHeal(44.04, 6, 6, 322, true, 1302),
                new PlannedHeal(44.13, 0, 0, 3717, false, 31, 5, 0.62),
                new PlannedHeal(44.71, 1, 1, 464, true, 1302),
                new PlannedHeal(44.75, 7, 7, 293, true, 1302),
                new PlannedHeal(44.80, 4, 4, 328, true, 1302),
                new PlannedHeal(44.89, 0, 2, 902, true, 1002108),
                new PlannedHeal(44.98, 0, 0, 941, true, 1002108),
                new PlannedHeal(45.06, 0, 0, 4524, false, 7388, 5, 1.56),
                new PlannedHeal(45.15, 0, 6, 1466, true, 1002108),
                new PlannedHeal(45.15, 0, 7, 1493, true, 1002108),
                new PlannedHeal(45.20, 0, 4, 4519, false, 7388, 5, 1.69),
                new PlannedHeal(45.29, 0, 5, 1548, true, 1002108),
                new PlannedHeal(45.29, 0, 3, 912, true, 1002108),
                new PlannedHeal(45.29, 3, 0, 1253, true, 1001944),
                new PlannedHeal(45.29, 3, 1, 1258, true, 1001944),
                new PlannedHeal(45.29, 3, 2, 1270, true, 1001944),
                new PlannedHeal(45.29, 3, 3, 1234, true, 1001944),
                new PlannedHeal(45.29, 3, 4, 1986, true, 1001944),
                new PlannedHeal(45.29, 3, 6, 1250, true, 1001944),
                new PlannedHeal(45.29, 3, 7, 2007, true, 1001944),
                new PlannedHeal(45.33, 0, 1, 4614, false, 7388, 5, 1.83),
                new PlannedHeal(45.33, 0, 4, 1464, true, 1002108),
                new PlannedHeal(45.47, 0, 1, 987, true, 1002108),
                new PlannedHeal(45.47, 0, 3, 2874, false, 7388, 5, 1.96),
                new PlannedHeal(45.60, 0, 7, 2841, false, 7388, 5, 2.09),
                new PlannedHeal(45.73, 0, 5, 2776, false, 7388, 5, 2.23),
                new PlannedHeal(45.87, 0, 0, 467, true, 1302),
                new PlannedHeal(45.87, 0, 2, 4710, false, 7388),
                new PlannedHeal(46.00, 0, 6, 4667, false, 7388),
                new PlannedHeal(46.04, 2, 2, 293, true, 1302),
                new PlannedHeal(46.09, 5, 5, 230, false, 1000084),
                new PlannedHeal(46.18, -1, 2, 1656, false, 802),
                new PlannedHeal(46.18, 5, 5, 321, true, 1302),
                new PlannedHeal(46.40, 5, 5, 522, false, 1000084),
                new PlannedHeal(46.67, 3, 3, 2416, false, 186),
                new PlannedHeal(46.80, 3, 2, 2366, false, 186),
                new PlannedHeal(46.89, 2, 0, 1354, true, 1001911),
                new PlannedHeal(46.89, 2, 1, 2260, true, 1001911),
                new PlannedHeal(46.89, 2, 2, 1424, true, 1001911),
                new PlannedHeal(46.89, 2, 3, 1426, true, 1001911),
                new PlannedHeal(46.89, 2, 4, 1399, true, 1001911),
                new PlannedHeal(46.89, 2, 5, 1399, true, 1001911),
                new PlannedHeal(46.89, 2, 6, 2204, true, 1001911),
                new PlannedHeal(46.89, 2, 7, 1427, true, 1001911),
                new PlannedHeal(46.93, 3, 1, 2477, false, 186),
                new PlannedHeal(47.02, 6, 6, 322, true, 1302),
                new PlannedHeal(47.07, 3, 7, 2462, false, 186),
                new PlannedHeal(47.20, 3, 6, 2357, false, 186),
                new PlannedHeal(47.33, 3, 0, 2396, false, 186),
                new PlannedHeal(47.47, 3, 4, 2484, false, 186),
                new PlannedHeal(47.60, 3, 5, 2408, false, 186),
                new PlannedHeal(47.73, 1, 1, 464, true, 1302),
                new PlannedHeal(47.78, 7, 7, 293, true, 1302),
                new PlannedHeal(47.87, 0, 2, 1448, true, 1002108),
                new PlannedHeal(47.87, 2, 0, 2158, true, 1001911),
                new PlannedHeal(47.87, 2, 1, 1419, true, 1001911),
                new PlannedHeal(47.87, 2, 2, 2196, true, 1001911),
                new PlannedHeal(47.87, 2, 3, 2214, true, 1001911),
                new PlannedHeal(47.87, 2, 4, 2215, true, 1001911),
                new PlannedHeal(47.87, 2, 5, 1399, true, 1001911),
                new PlannedHeal(47.87, 2, 6, 1375, true, 1001911),
                new PlannedHeal(47.87, 2, 7, 1384, true, 1001911),
                new PlannedHeal(47.96, 0, 0, 1600, true, 1002108),
                new PlannedHeal(48.13, 0, 6, 917, true, 1002108),
                new PlannedHeal(48.13, 0, 7, 910, true, 1002108),
                new PlannedHeal(48.27, 0, 3, 989, true, 1002108),
                new PlannedHeal(48.27, 0, 5, 961, true, 1002108),
                new PlannedHeal(48.27, 3, 0, 1338, true, 1001944),
                new PlannedHeal(48.27, 3, 1, 1402, true, 1001944),
                new PlannedHeal(48.27, 3, 2, 1334, true, 1001944),
                new PlannedHeal(48.27, 3, 3, 1388, true, 1001944),
                new PlannedHeal(48.27, 3, 4, 1362, true, 1001944),
                new PlannedHeal(48.27, 3, 5, 2121, true, 1001944),
                new PlannedHeal(48.27, 3, 6, 1390, true, 1001944),
                new PlannedHeal(48.27, 3, 7, 1364, true, 1001944),
                new PlannedHeal(48.27, 5, 5, 176, false, 1000084),
                new PlannedHeal(48.31, 0, 4, 950, true, 1002108),
                new PlannedHeal(48.49, 0, 1, 906, true, 1002108),
                new PlannedHeal(48.89, 0, 0, 467, true, 1302),
                new PlannedHeal(49.24, -1, 0, 1718, false, 802),
                new PlannedHeal(50.22, 3, 3, 2883, false, 186),
                new PlannedHeal(50.35, 3, 2, 2921, false, 186),
                new PlannedHeal(50.49, 3, 0, 2840, false, 186),
                new PlannedHeal(50.62, 3, 1, 4581, false, 186),
                new PlannedHeal(50.71, 1, 1, 464, true, 1302),
                new PlannedHeal(50.75, 3, 4, 2954, false, 186),
                new PlannedHeal(50.89, 0, 2, 989, true, 1002108),
                new PlannedHeal(50.89, 2, 0, 1421, true, 1001911),
                new PlannedHeal(50.89, 2, 1, 1431, true, 1001911),
                new PlannedHeal(50.89, 2, 2, 1382, true, 1001911),
                new PlannedHeal(50.89, 2, 3, 1359, true, 1001911),
                new PlannedHeal(50.89, 2, 4, 1382, true, 1001911),
                new PlannedHeal(50.89, 2, 5, 1423, true, 1001911),
                new PlannedHeal(50.89, 2, 6, 1358, true, 1001911),
                new PlannedHeal(50.89, 2, 7, 1384, true, 1001911),
                new PlannedHeal(50.89, 3, 7, 2937, false, 186),
                new PlannedHeal(50.98, 0, 0, 1526, true, 1002108),
                new PlannedHeal(51.02, 3, 5, 2993, false, 186),
                new PlannedHeal(51.15, 0, 6, 976, true, 1002108),
                new PlannedHeal(51.15, 0, 7, 1464, true, 1002108),
                new PlannedHeal(51.15, 3, 6, 4517, false, 186),
                new PlannedHeal(51.29, 0, 3, 1564, true, 1002108),
                new PlannedHeal(51.29, 0, 5, 1560, true, 1002108),
                new PlannedHeal(51.29, 3, 0, 1389, true, 1001944),
                new PlannedHeal(51.29, 3, 1, 1353, true, 1001944),
                new PlannedHeal(51.29, 3, 2, 1356, true, 1001944),
                new PlannedHeal(51.29, 3, 3, 1410, true, 1001944),
                new PlannedHeal(51.29, 3, 4, 1402, true, 1001944),
                new PlannedHeal(51.29, 3, 5, 2158, true, 1001944),
                new PlannedHeal(51.29, 3, 6, 1393, true, 1001944),
                new PlannedHeal(51.29, 3, 7, 1393, true, 1001944),
                new PlannedHeal(51.33, 0, 4, 965, true, 1002108),
                new PlannedHeal(51.47, 0, 1, 935, true, 1002108),
                new PlannedHeal(51.86, 0, 0, 467, true, 1302),
                new PlannedHeal(52.17, 5, 5, 321, true, 1302),
                new PlannedHeal(52.48, -1, 1, 2786, false, 802),
                new PlannedHeal(52.66, 5, 5, 181, false, 1000084),
                new PlannedHeal(53.02, 6, 6, 322, true, 1302),
                new PlannedHeal(53.06, 3, 3, 65, true, 1302),
                new PlannedHeal(53.73, 1, 1, 464, true, 1302),
                new PlannedHeal(53.78, 4, 4, 328, true, 1302),
                new PlannedHeal(53.78, 7, 7, 293, true, 1302),
                new PlannedHeal(53.87, 0, 2, 1552, true, 1002108),
                new PlannedHeal(53.87, 2, 0, 1367, true, 1001911),
                new PlannedHeal(53.87, 2, 1, 2175, true, 1001911),
                new PlannedHeal(53.87, 2, 2, 2186, true, 1001911),
                new PlannedHeal(53.87, 2, 3, 2158, true, 1001911),
                new PlannedHeal(53.87, 2, 4, 1375, true, 1001911),
                new PlannedHeal(53.87, 2, 5, 2223, true, 1001911),
                new PlannedHeal(53.87, 2, 6, 2170, true, 1001911),
                new PlannedHeal(53.87, 2, 7, 1390, true, 1001911),
                new PlannedHeal(53.95, 0, 0, 919, true, 1002108),
                new PlannedHeal(54.13, 0, 6, 913, true, 1002108),
                new PlannedHeal(54.13, 0, 7, 1577, true, 1002108),
                new PlannedHeal(54.27, 0, 3, 941, true, 1002108),
                new PlannedHeal(54.27, 0, 5, 929, true, 1002108),
                new PlannedHeal(54.27, 3, 0, 2188, true, 1001944),
                new PlannedHeal(54.27, 3, 1, 1350, true, 1001944),
                new PlannedHeal(54.27, 3, 2, 1364, true, 1001944),
                new PlannedHeal(54.27, 3, 3, 1406, true, 1001944),
                new PlannedHeal(54.27, 3, 4, 1343, true, 1001944),
                new PlannedHeal(54.27, 3, 5, 2153, true, 1001944),
                new PlannedHeal(54.27, 3, 6, 1406, true, 1001944),
                new PlannedHeal(54.27, 3, 7, 1337, true, 1001944),
                new PlannedHeal(54.31, 0, 4, 956, true, 1002108),
                new PlannedHeal(54.49, 0, 1, 907, true, 1002108),
                new PlannedHeal(54.84, 0, 0, 467, true, 1302),
                new PlannedHeal(55.60, 3, 3, 2985, false, 186, 6, -1.24),
                new PlannedHeal(55.69, -1, 1, 1763, false, 802, 6, -1.16),
                new PlannedHeal(55.73, 3, 2, 2913, false, 186, 6, -1.11),
                new PlannedHeal(55.87, 3, 4, 2950, false, 186, 6, -0.98),
                new PlannedHeal(56.00, 3, 5, 2926, false, 186, 6, -0.85),
                new PlannedHeal(56.05, 6, 6, 322, true, 1302),
                new PlannedHeal(56.09, 3, 3, 293, true, 1302),
                new PlannedHeal(56.13, 2, 2, 4429, false, 16534, 6, -0.71),
                new PlannedHeal(56.13, 3, 6, 4675, false, 186, 6, -0.71),
                new PlannedHeal(56.27, 2, 4, 4549, false, 16534, 6, -0.58),
                new PlannedHeal(56.27, 3, 7, 2856, false, 186, 6, -0.58),
                new PlannedHeal(56.40, 2, 3, 4643, false, 16534, 6, -0.45),
                new PlannedHeal(56.40, 3, 1, 2841, false, 186, 6, -0.45),
                new PlannedHeal(56.54, 2, 5, 4461, false, 16534, 6, -0.31),
                new PlannedHeal(56.54, 3, 0, 2956, false, 186, 6, -0.31),
                new PlannedHeal(56.67, 2, 6, 4434, false, 16534, 6, -0.18),
                new PlannedHeal(56.76, 7, 7, 293, true, 1302),
                new PlannedHeal(56.80, 2, 7, 4578, false, 16534, 6, -0.05),
                new PlannedHeal(56.80, 4, 4, 328, true, 1302),
                new PlannedHeal(56.85, 0, 2, 906, true, 1002108),
                new PlannedHeal(56.85, 2, 0, 1411, true, 1001911),
                new PlannedHeal(56.85, 2, 1, 2161, true, 1001911),
                new PlannedHeal(56.85, 2, 2, 2230, true, 1001911),
                new PlannedHeal(56.85, 2, 3, 1425, true, 1001911),
                new PlannedHeal(56.85, 2, 4, 1389, true, 1001911),
                new PlannedHeal(56.85, 2, 5, 1421, true, 1001911),
                new PlannedHeal(56.85, 2, 6, 1425, true, 1001911),
                new PlannedHeal(56.85, 2, 7, 2262, true, 1001911),
                new PlannedHeal(56.94, 2, 1, 7180, false, 16534, 6, 0.09),
                new PlannedHeal(56.98, 0, 0, 920, true, 1002108),
                new PlannedHeal(57.07, 2, 0, 4428, false, 16534, 6, 0.22),
                new PlannedHeal(57.16, 0, 6, 925, true, 1002108),
                new PlannedHeal(57.16, 0, 7, 930, true, 1002108),
                new PlannedHeal(57.20, 3, 3, 5394, false, 3583, 6, 0.35),
                new PlannedHeal(57.25, 0, 3, 1558, true, 1002108),
                new PlannedHeal(57.25, 0, 5, 961, true, 1002108),
                new PlannedHeal(57.34, 0, 4, 1501, true, 1002108),
                new PlannedHeal(57.34, 3, 6, 5384, false, 3583, 6, 0.49),
                new PlannedHeal(57.47, 0, 1, 909, true, 1002108),
                new PlannedHeal(57.47, 3, 2, 5364, false, 3583, 6, 0.62),
                new PlannedHeal(57.60, 3, 4, 5382, false, 3583, 6, 0.76),
                new PlannedHeal(57.74, 3, 7, 5436, false, 3583, 6, 0.89),
                new PlannedHeal(57.87, 0, 0, 467, true, 1302),
                new PlannedHeal(57.87, 3, 5, 5183, false, 3583, 6, 1.02),
                new PlannedHeal(58.14, 3, 0, 5351, false, 3583, 6, 1.29),
                new PlannedHeal(58.63, 0, 0, 2649, false, 42, 6, 1.78),
                new PlannedHeal(58.98, -1, 0, 2843, false, 802, 6, 2.14),
                new PlannedHeal(59.79, 7, 7, 293, true, 1302),
                new PlannedHeal(59.88, 2, 0, 2194, true, 1001911),
                new PlannedHeal(59.88, 2, 1, 2188, true, 1001911),
                new PlannedHeal(59.88, 2, 2, 2180, true, 1001911),
                new PlannedHeal(59.88, 2, 3, 2233, true, 1001911),
                new PlannedHeal(59.88, 2, 4, 1394, true, 1001911),
                new PlannedHeal(59.88, 2, 5, 1408, true, 1001911),
                new PlannedHeal(59.88, 2, 6, 1427, true, 1001911),
                new PlannedHeal(59.88, 2, 7, 2218, true, 1001911),
                new PlannedHeal(60.41, 3, 3, 2846, false, 186),
                new PlannedHeal(60.55, 3, 2, 2929, false, 186),
                new PlannedHeal(60.68, 3, 6, 2929, false, 186),
                new PlannedHeal(60.81, 3, 7, 4563, false, 186),
                new PlannedHeal(60.86, 0, 0, 467, true, 1302),
                new PlannedHeal(60.94, 3, 5, 2886, false, 186),
                new PlannedHeal(61.08, 3, 4, 2843, false, 186),
                new PlannedHeal(61.35, 3, 0, 2924, false, 186),
                new PlannedHeal(62.87, 2, 0, 1412, true, 1001911),
                new PlannedHeal(62.87, 2, 1, 1376, true, 1001911),
                new PlannedHeal(62.87, 2, 2, 2281, true, 1001911),
                new PlannedHeal(62.87, 2, 3, 1419, true, 1001911),
                new PlannedHeal(62.87, 2, 4, 2198, true, 1001911),
                new PlannedHeal(62.87, 2, 5, 1373, true, 1001911),
                new PlannedHeal(62.87, 2, 6, 1351, true, 1001911),
                new PlannedHeal(62.87, 2, 7, 2175, true, 1001911),
                new PlannedHeal(63.09, -1, 0, 3725, true, 1001223),
                new PlannedHeal(63.85, 0, 0, 467, true, 1302),
                new PlannedHeal(64.11, 7, 7, 4048, false, 25830),
                new PlannedHeal(65.72, 1, 1, 464, true, 1302),
                new PlannedHeal(65.86, -1, 2, 758, true, 1001868),
                new PlannedHeal(65.86, 2, 0, 1403, true, 1001911),
                new PlannedHeal(65.86, 2, 1, 1373, true, 1001911),
                new PlannedHeal(65.86, 2, 2, 1380, true, 1001911),
                new PlannedHeal(65.86, 2, 3, 1393, true, 1001911),
                new PlannedHeal(65.86, 2, 4, 2246, true, 1001911),
                new PlannedHeal(65.86, 2, 5, 1403, true, 1001911),
                new PlannedHeal(65.86, 2, 6, 1383, true, 1001911),
                new PlannedHeal(65.86, 2, 7, 1421, true, 1001911),
                new PlannedHeal(65.95, -1, 0, 795, true, 1001868),
                new PlannedHeal(66.08, -1, 0, 3708, true, 1001223),
                new PlannedHeal(66.12, -1, 6, 801, true, 1001868),
                new PlannedHeal(66.12, -1, 7, 752, true, 1001868),
                new PlannedHeal(66.26, -1, 3, 793, true, 1001868),
                new PlannedHeal(66.26, -1, 5, 779, true, 1001868),
                new PlannedHeal(66.30, -1, 4, 776, true, 1001868),
                new PlannedHeal(66.48, -1, 1, 779, true, 1001868),
                new PlannedHeal(66.88, 0, 0, 467, true, 1302),
                new PlannedHeal(68.62, 0, 0, 4304, false, 42),
                new PlannedHeal(68.71, 1, 1, 464, true, 1302),
                new PlannedHeal(68.89, -1, 2, 743, true, 1001868),
                new PlannedHeal(68.89, 2, 0, 2241, true, 1001911),
                new PlannedHeal(68.89, 2, 1, 1430, true, 1001911),
                new PlannedHeal(68.89, 2, 2, 1423, true, 1001911),
                new PlannedHeal(68.89, 2, 3, 1430, true, 1001911),
                new PlannedHeal(68.89, 2, 4, 1408, true, 1001911),
                new PlannedHeal(68.89, 2, 5, 1367, true, 1001911),
                new PlannedHeal(68.89, 2, 6, 1426, true, 1001911),
                new PlannedHeal(68.89, 2, 7, 1412, true, 1001911),
                new PlannedHeal(68.97, -1, 0, 1235, true, 1001868),
                new PlannedHeal(69.06, -1, 0, 3811, true, 1001223),
                new PlannedHeal(69.15, -1, 6, 1184, true, 1001868),
                new PlannedHeal(69.15, -1, 7, 809, true, 1001868),
                new PlannedHeal(69.29, -1, 3, 783, true, 1001868),
                new PlannedHeal(69.29, -1, 5, 794, true, 1001868),
                new PlannedHeal(69.33, -1, 4, 1240, true, 1001868),
                new PlannedHeal(69.47, -1, 1, 1242, true, 1001868),
                new PlannedHeal(69.87, 0, 0, 467, true, 1302),
                new PlannedHeal(69.91, -1, 1, 1743, false, 802, 7, -0.85),
                new PlannedHeal(71.75, 1, 1, 464, true, 1302),
                new PlannedHeal(71.79, 4, 4, 80, true, 1302),
                new PlannedHeal(71.88, -1, 2, 805, true, 1001868),
                new PlannedHeal(71.97, -1, 0, 795, true, 1001868),
                new PlannedHeal(72.15, -1, 6, 1304, true, 1001868),
                new PlannedHeal(72.15, -1, 7, 785, true, 1001868),
                new PlannedHeal(72.28, -1, 3, 1250, true, 1001868),
                new PlannedHeal(72.28, -1, 5, 747, true, 1001868),
                new PlannedHeal(72.33, -1, 4, 788, true, 1001868),
                new PlannedHeal(72.50, -1, 1, 698, true, 1001868),
                new PlannedHeal(72.50, 1, 1, 2873, true, 1001835),
                new PlannedHeal(72.77, 3, 3, 2702, false, 186, 7, 2.01),
                new PlannedHeal(72.86, 0, 0, 467, true, 1302),
                new PlannedHeal(72.91, 3, 6, 2590, false, 186, 7, 2.14),
                new PlannedHeal(73.04, 3, 5, 2624, false, 186, 7, 2.28),
                new PlannedHeal(73.09, -1, 1, 2835, false, 802),
                new PlannedHeal(73.17, 3, 0, 4302, false, 186),
                new PlannedHeal(73.17, 5, 5, 321, true, 1302),
                new PlannedHeal(73.31, 3, 4, 2633, false, 186),
                new PlannedHeal(73.44, 3, 1, 2636, false, 186),
                new PlannedHeal(73.58, 3, 2, 2691, false, 186),
                new PlannedHeal(73.71, 3, 7, 2634, false, 186),
                new PlannedHeal(74.03, 3, 0, 2005, true, 1001944),
                new PlannedHeal(74.03, 3, 1, 1246, true, 1001944),
                new PlannedHeal(74.03, 3, 2, 1255, true, 1001944),
                new PlannedHeal(74.03, 3, 3, 1210, true, 1001944),
                new PlannedHeal(74.03, 3, 4, 1281, true, 1001944),
                new PlannedHeal(74.03, 3, 5, 1942, true, 1001944),
                new PlannedHeal(74.03, 3, 6, 1932, true, 1001944),
                new PlannedHeal(74.03, 3, 7, 1245, true, 1001944),
                new PlannedHeal(74.74, 1, 1, 464, true, 1302),
                new PlannedHeal(74.78, 4, 4, 328, true, 1302),
                new PlannedHeal(74.87, -1, 2, 1300, true, 1001868),
                new PlannedHeal(74.96, -1, 0, 1227, true, 1001868),
                new PlannedHeal(75.14, -1, 6, 757, true, 1001868),
                new PlannedHeal(75.14, -1, 7, 777, true, 1001868),
                new PlannedHeal(75.27, -1, 3, 796, true, 1001868),
                new PlannedHeal(75.27, -1, 5, 745, true, 1001868),
                new PlannedHeal(75.27, 3, 0, 1282, true, 1001944),
                new PlannedHeal(75.27, 3, 1, 1241, true, 1001944),
                new PlannedHeal(75.27, 3, 2, 1259, true, 1001944),
                new PlannedHeal(75.27, 3, 3, 1224, true, 1001944),
                new PlannedHeal(75.27, 3, 4, 1210, true, 1001944),
                new PlannedHeal(75.27, 3, 5, 2015, true, 1001944),
                new PlannedHeal(75.27, 3, 6, 1282, true, 1001944),
                new PlannedHeal(75.27, 3, 7, 1267, true, 1001944),
                new PlannedHeal(75.31, -1, 4, 1205, true, 1001868),
                new PlannedHeal(75.49, -1, 1, 806, true, 1001868),
                new PlannedHeal(75.49, 1, 1, 3319, true, 1001835),
                new PlannedHeal(75.85, 0, 0, 467, true, 1302),
                new PlannedHeal(76.03, 2, 2, 293, true, 1302),
                new PlannedHeal(76.21, 5, 5, 321, true, 1302),
                new PlannedHeal(77.01, 6, 6, 322, true, 1302),
                new PlannedHeal(77.10, 2, 2, 8270, false, 3571),
                new PlannedHeal(77.10, 3, 3, 293, true, 1302),
                new PlannedHeal(77.37, 2, 7, 8072, false, 3571),
                new PlannedHeal(77.51, 2, 3, 5089, false, 3571),
                new PlannedHeal(77.55, 2, 2, 3811, false, 16534),
                new PlannedHeal(77.64, 2, 6, 4951, false, 3571),
                new PlannedHeal(77.69, 2, 7, 6213, false, 16534),
                new PlannedHeal(77.73, 1, 1, 464, true, 1302),
                new PlannedHeal(77.78, 2, 1, 4893, false, 3571),
                new PlannedHeal(77.78, 4, 4, 328, true, 1302),
                new PlannedHeal(77.82, 2, 6, 3711, false, 16534),
                new PlannedHeal(77.86, -1, 2, 770, true, 1001868),
                new PlannedHeal(77.91, 2, 4, 8023, false, 3571),
                new PlannedHeal(77.95, -1, 0, 1190, true, 1001868),
                new PlannedHeal(77.95, 2, 3, 3776, false, 16534),
                new PlannedHeal(78.04, 2, 5, 5088, false, 3571),
                new PlannedHeal(78.09, 2, 5, 3847, false, 16534),
                new PlannedHeal(78.13, -1, 6, 794, true, 1001868),
                new PlannedHeal(78.13, -1, 7, 1160, true, 1001868),
                new PlannedHeal(78.13, 7, 7, 2676, true, 1002705),
                new PlannedHeal(78.18, 2, 0, 4909, false, 3571),
                new PlannedHeal(78.22, 2, 1, 3843, false, 16534),
                new PlannedHeal(78.27, -1, 3, 786, true, 1001868),
                new PlannedHeal(78.27, -1, 5, 743, true, 1001868),
                new PlannedHeal(78.27, 3, 0, 1248, true, 1001944),
                new PlannedHeal(78.27, 3, 1, 1218, true, 1001944),
                new PlannedHeal(78.27, 3, 2, 1238, true, 1001944),
                new PlannedHeal(78.27, 3, 3, 1230, true, 1001944),
                new PlannedHeal(78.27, 3, 4, 1243, true, 1001944),
                new PlannedHeal(78.27, 3, 5, 1229, true, 1001944),
                new PlannedHeal(78.27, 3, 6, 1220, true, 1001944),
                new PlannedHeal(78.27, 3, 7, 1243, true, 1001944),
                new PlannedHeal(78.31, -1, 4, 1229, true, 1001868),
                new PlannedHeal(78.36, 2, 4, 3670, false, 16534),
                new PlannedHeal(78.49, -1, 1, 695, true, 1001868),
                new PlannedHeal(78.49, 1, 1, 2860, true, 1001835),
                new PlannedHeal(78.49, 2, 0, 6167, false, 16534),
                new PlannedHeal(78.53, 3, 3, 2424, false, 186),
                new PlannedHeal(78.58, 4, 4, 1814, false, 1000116),
                new PlannedHeal(78.67, 3, 6, 3903, false, 186),
                new PlannedHeal(78.80, 3, 5, 2387, false, 186),
                new PlannedHeal(78.85, 0, 0, 467, true, 1302),
                new PlannedHeal(78.94, 3, 2, 3871, false, 186),
                new PlannedHeal(79.07, -1, 5, 2585, false, 16548),
                new PlannedHeal(79.07, 3, 7, 2422, false, 186),
                new PlannedHeal(79.20, 3, 1, 2382, false, 186),
                new PlannedHeal(79.34, 3, 0, 2350, false, 186),
                new PlannedHeal(79.47, 3, 4, 2447, false, 186),
                new PlannedHeal(80.01, -1, 3, 2735, false, 16547),
                new PlannedHeal(80.14, -1, 7, 4348, false, 16547),
                new PlannedHeal(80.28, -1, 2, 2648, false, 16547),
                new PlannedHeal(80.41, -1, 4, 2739, false, 16547),
                new PlannedHeal(80.55, -1, 6, 2667, false, 16547),
                new PlannedHeal(80.68, -1, 5, 2642, false, 16547),
                new PlannedHeal(80.73, 1, 1, 464, true, 1302),
                new PlannedHeal(80.82, -1, 0, 2666, false, 16547),
                new PlannedHeal(80.86, -1, 2, 739, true, 1001868),
                new PlannedHeal(80.95, -1, 0, 1075, true, 1001868),
                new PlannedHeal(80.95, -1, 1, 2616, false, 16547),
                new PlannedHeal(81.13, -1, 6, 800, true, 1001868),
                new PlannedHeal(81.13, -1, 7, 961, true, 1001868),
                new PlannedHeal(81.13, 7, 7, 2217, true, 1002705),
                new PlannedHeal(81.26, -1, 3, 753, true, 1001868),
                new PlannedHeal(81.26, -1, 5, 746, true, 1001868),
                new PlannedHeal(81.26, 3, 0, 1954, true, 1001944),
                new PlannedHeal(81.26, 3, 1, 1281, true, 1001944),
                new PlannedHeal(81.26, 3, 2, 1221, true, 1001944),
                new PlannedHeal(81.26, 3, 3, 2031, true, 1001944),
                new PlannedHeal(81.26, 3, 4, 1277, true, 1001944),
                new PlannedHeal(81.26, 3, 5, 1241, true, 1001944),
                new PlannedHeal(81.26, 3, 6, 1268, true, 1001944),
                new PlannedHeal(81.26, 3, 7, 1219, true, 1001944),
                new PlannedHeal(81.31, -1, 4, 801, true, 1001868),
                new PlannedHeal(81.49, -1, 1, 811, true, 1001868),
                new PlannedHeal(81.49, 1, 1, 3341, true, 1001835),
                new PlannedHeal(81.89, 0, 0, 467, true, 1302),
                new PlannedHeal(82.43, -1, 1, 1574, false, 16548),
                new PlannedHeal(83.01, 6, 6, 322, true, 1302),
                new PlannedHeal(83.10, 3, 3, 293, true, 1302),
                new PlannedHeal(83.54, 0, 0, 11216, false, 40),
                new PlannedHeal(83.72, 1, 1, 464, true, 1302),
                new PlannedHeal(83.77, 7, 7, 293, true, 1302),
                new PlannedHeal(83.81, 4, 4, 328, true, 1302),
                new PlannedHeal(83.86, -1, 2, 1114, true, 1001868),
                new PlannedHeal(83.95, -1, 0, 755, true, 1001868),
                new PlannedHeal(84.12, -1, 6, 1044, true, 1001868),
                new PlannedHeal(84.12, -1, 7, 865, true, 1001868),
                new PlannedHeal(84.12, 7, 7, 1996, true, 1002705),
                new PlannedHeal(84.26, -1, 3, 761, true, 1001868),
                new PlannedHeal(84.26, -1, 5, 792, true, 1001868),
                new PlannedHeal(84.26, 3, 0, 1506, true, 1001944),
                new PlannedHeal(84.26, 3, 1, 1996, true, 1001944),
                new PlannedHeal(84.26, 3, 2, 1251, true, 1001944),
                new PlannedHeal(84.26, 3, 3, 1260, true, 1001944),
                new PlannedHeal(84.26, 3, 4, 1252, true, 1001944),
                new PlannedHeal(84.26, 3, 5, 1240, true, 1001944),
                new PlannedHeal(84.26, 3, 6, 1220, true, 1001944),
                new PlannedHeal(84.26, 3, 7, 1213, true, 1001944),
                new PlannedHeal(84.30, -1, 4, 795, true, 1001868),
                new PlannedHeal(84.48, -1, 1, 1135, true, 1001868),
                new PlannedHeal(84.48, 1, 1, 4671, true, 1001835),
                new PlannedHeal(84.88, 0, 0, 560, true, 1302),
                new PlannedHeal(85.02, 2, 2, 293, true, 1302),
                new PlannedHeal(85.20, 5, 5, 321, true, 1302),
                new PlannedHeal(86.05, 6, 6, 322, true, 1302),
                new PlannedHeal(86.09, 3, 3, 293, true, 1302),
                new PlannedHeal(86.54, -1, 7, 1560, false, 16548),
                new PlannedHeal(86.72, 1, 1, 464, true, 1302),
                new PlannedHeal(86.76, 7, 7, 293, true, 1302),
                new PlannedHeal(86.81, 4, 4, 328, true, 1302),
                new PlannedHeal(86.85, -1, 2, 914, true, 1001874),
                new PlannedHeal(86.94, -1, 0, 1092, true, 1001874),
                new PlannedHeal(87.17, -1, 6, 1338, true, 1001874),
                new PlannedHeal(87.17, -1, 7, 1527, true, 1001874),
                new PlannedHeal(87.17, 0, 0, 7488, false, 1001857),
                new PlannedHeal(87.17, 0, 1, 7488, true, 1001858),
                new PlannedHeal(87.17, 7, 7, 3124, true, 1002705),
                new PlannedHeal(87.25, -1, 3, 1389, true, 1001874),
                new PlannedHeal(87.25, -1, 5, 1440, true, 1001874),
                new PlannedHeal(87.25, 3, 0, 1470, true, 1001944),
                new PlannedHeal(87.25, 3, 1, 1211, true, 1001944),
                new PlannedHeal(87.25, 3, 2, 1216, true, 1001944),
                new PlannedHeal(87.25, 3, 3, 1228, true, 1001944),
                new PlannedHeal(87.25, 3, 4, 1226, true, 1001944),
                new PlannedHeal(87.25, 3, 5, 1213, true, 1001944),
                new PlannedHeal(87.25, 3, 6, 1222, true, 1001944),
                new PlannedHeal(87.25, 3, 7, 1214, true, 1001944),
                new PlannedHeal(87.30, 3, 3, 2469, false, 186),
                new PlannedHeal(87.34, -1, 4, 843, true, 1001874),
                new PlannedHeal(87.43, 3, 7, 2485, false, 186),
                new PlannedHeal(87.48, -1, 1, 780, true, 1001874),
                new PlannedHeal(87.48, 1, 1, 2848, true, 1001835),
                new PlannedHeal(87.52, 2, 2, 7074, false, 16534),
                new PlannedHeal(87.52, 2, 2, 2597, true, 1001219),
                new PlannedHeal(87.56, 3, 2, 3825, false, 186),
                new PlannedHeal(87.66, 2, 7, 4492, false, 16534),
                new PlannedHeal(87.66, 2, 7, 3916, true, 1001219),
                new PlannedHeal(87.70, 3, 6, 3752, false, 186),
                new PlannedHeal(87.79, 2, 3, 4599, false, 16534),
                new PlannedHeal(87.79, 2, 3, 2549, true, 1001219),
                new PlannedHeal(87.83, 3, 5, 3785, false, 186),
                new PlannedHeal(87.88, 0, 0, 560, true, 1302),
                new PlannedHeal(87.92, 2, 6, 4558, false, 16534),
                new PlannedHeal(87.92, 2, 6, 2513, true, 1001219),
                new PlannedHeal(87.97, 3, 4, 3849, false, 186),
                new PlannedHeal(88.06, 2, 5, 4446, false, 16534),
                new PlannedHeal(88.06, 2, 5, 2601, true, 1001219),
                new PlannedHeal(88.10, 3, 0, 2958, false, 186),
                new PlannedHeal(88.19, 2, 4, 4394, false, 16534),
                new PlannedHeal(88.19, 2, 4, 2535, true, 1001219),
                new PlannedHeal(88.24, 3, 1, 2360, false, 186),
                new PlannedHeal(88.33, 2, 0, 8690, false, 16534, 8, -1.92),
                new PlannedHeal(88.33, 2, 0, 3033, true, 1001219),
                new PlannedHeal(88.37, -1, 6, 2610, false, 16547, 8, -1.88),
                new PlannedHeal(88.46, 2, 1, 4476, false, 16534, 8, -1.79),
                new PlannedHeal(88.46, 2, 1, 2456, true, 1001219),
                new PlannedHeal(88.50, -1, 5, 4144, false, 16547, 8, -1.74),
                new PlannedHeal(88.64, -1, 7, 2763, false, 16547, 8, -1.61),
                new PlannedHeal(88.77, -1, 3, 4178, false, 16547, 8, -1.47),
                new PlannedHeal(88.91, -1, 2, 2634, false, 16547, 8, -1.34),
                new PlannedHeal(89.04, -1, 4, 4152, false, 16547, 8, -1.20),
                new PlannedHeal(89.09, 3, 3, 225, true, 1302),
                new PlannedHeal(89.17, -1, 0, 3295, false, 16547, 8, -1.07),
                new PlannedHeal(89.31, -1, 1, 4295, false, 16547, 8, -0.94),
                new PlannedHeal(89.85, -1, 2, 907, true, 1001874),
                new PlannedHeal(89.98, -1, 0, 1635, true, 1001874),
                new PlannedHeal(90.16, -1, 0, 1933, false, 16548, 8, -0.09),
                new PlannedHeal(90.16, -1, 6, 906, true, 1001874),
                new PlannedHeal(90.16, -1, 7, 1145, true, 1001874),
                new PlannedHeal(90.16, 7, 7, 2342, true, 1002705),
                new PlannedHeal(90.25, -1, 3, 922, true, 1001874),
                new PlannedHeal(90.25, -1, 5, 874, true, 1001874),
                new PlannedHeal(90.34, -1, 4, 915, true, 1001874),
                new PlannedHeal(90.47, -1, 1, 886, true, 1001874),
                new PlannedHeal(90.61, 3, 3, 2379, false, 186, 8, 0.36),
                new PlannedHeal(90.69, 0, 0, 4447, false, 1001857, 8, 0.45),
                new PlannedHeal(90.69, 0, 1, 4447, true, 1001858),
                new PlannedHeal(90.74, 3, 7, 2419, false, 186, 8, 0.49),
                new PlannedHeal(90.87, 0, 0, 560, true, 1302),
                new PlannedHeal(90.87, 3, 2, 2347, false, 186, 8, 0.63),
                new PlannedHeal(91.01, 3, 6, 2382, false, 186, 8, 0.76),
                new PlannedHeal(91.14, 3, 4, 2462, false, 186, 8, 0.89),
                new PlannedHeal(91.28, 3, 5, 2475, false, 186, 8, 1.03),
                new PlannedHeal(91.41, 3, 1, 2430, false, 186, 8, 1.16),
                new PlannedHeal(91.54, 3, 0, 2926, false, 186, 8, 1.30),
                new PlannedHeal(92.08, 0, 1, 4456, true, 1001858),
                new PlannedHeal(92.89, -1, 2, 899, true, 1001874),
                new PlannedHeal(92.97, -1, 0, 1091, true, 1001874),
                new PlannedHeal(93.15, -1, 6, 896, true, 1001874),
                new PlannedHeal(93.15, -1, 7, 894, true, 1001874),
                new PlannedHeal(93.29, -1, 3, 1397, true, 1001874),
                new PlannedHeal(93.29, -1, 5, 892, true, 1001874),
                new PlannedHeal(93.33, -1, 4, 856, true, 1001874),
                new PlannedHeal(93.46, -1, 1, 927, true, 1001874),
                new PlannedHeal(93.87, 0, 0, 467, true, 1302),
                new PlannedHeal(94.04, 2, 2, 293, true, 1302),
                new PlannedHeal(94.13, -1, 2, 2517, false, 16548, 9, 1.11),
                new PlannedHeal(94.18, 2, 2, 3055, false, 133, 9, 1.16),
                new PlannedHeal(94.18, 2, 2, 2640, true, 1001219),
                new PlannedHeal(94.18, 5, 5, 321, true, 1302),
                new PlannedHeal(94.31, 2, 6, 3003, false, 133, 9, 1.29),
                new PlannedHeal(94.31, 2, 6, 2446, true, 1001219),
                new PlannedHeal(94.45, 2, 3, 3006, false, 133, 9, 1.43),
                new PlannedHeal(94.45, 2, 3, 2413, true, 1001219),
                new PlannedHeal(94.58, 2, 5, 4856, false, 133, 9, 1.56),
                new PlannedHeal(94.58, 2, 5, 3960, true, 1001219),
                new PlannedHeal(94.72, 2, 7, 3010, false, 133, 9, 1.70),
                new PlannedHeal(94.72, 2, 7, 2515, true, 1001219),
                new PlannedHeal(94.85, 2, 1, 3033, false, 133, 9, 1.83),
                new PlannedHeal(94.85, 2, 1, 2586, true, 1001219),
                new PlannedHeal(94.94, 6, 5, 2897, false, 16015, 9, 1.92),
                new PlannedHeal(94.98, 2, 4, 2954, false, 133, 9, 1.96),
                new PlannedHeal(94.98, 2, 4, 2610, true, 1001219),
                new PlannedHeal(95.07, 6, 6, 2802, false, 16015, 9, 2.05),
                new PlannedHeal(95.12, 2, 0, 3052, false, 133, 9, 2.10),
                new PlannedHeal(95.12, 2, 0, 3110, true, 1001219),
                new PlannedHeal(95.21, 6, 1, 2808, false, 16015, 9, 2.19),
                new PlannedHeal(95.34, 6, 2, 2892, false, 16015),
                new PlannedHeal(95.43, 3, 3, 3844, false, 186),
                new PlannedHeal(95.47, 6, 3, 2876, false, 16015),
                new PlannedHeal(95.56, 3, 4, 2487, false, 186),
                new PlannedHeal(95.61, 6, 7, 2903, false, 16015),
                new PlannedHeal(95.70, 3, 7, 2454, false, 186),
                new PlannedHeal(95.74, 1, 1, 464, true, 1302),
                new PlannedHeal(95.74, 6, 4, 2760, false, 16015),
                new PlannedHeal(95.74, 7, 7, 293, true, 1302),
                new PlannedHeal(95.79, 4, 4, 328, true, 1302),
                new PlannedHeal(95.83, 3, 6, 3832, false, 186),
                new PlannedHeal(95.88, -1, 2, 860, true, 1001874),
                new PlannedHeal(95.88, 2, 2, 1487, true, 1000150),
                new PlannedHeal(95.88, 6, 1, 2765, false, 16015),
                new PlannedHeal(95.97, -1, 0, 1446, true, 1001874),
                new PlannedHeal(95.97, 2, 0, 2084, true, 1000150),
                new PlannedHeal(95.97, 3, 2, 3806, false, 186),
                new PlannedHeal(96.01, 6, 5, 2766, false, 16015),
                new PlannedHeal(96.01, 6, 6, 2817, false, 16015),
                new PlannedHeal(96.10, 3, 1, 2395, false, 186),
                new PlannedHeal(96.14, -1, 6, 1072, true, 1001874),
                new PlannedHeal(96.14, -1, 7, 1398, true, 1001874),
                new PlannedHeal(96.14, 2, 6, 1853, true, 1000150),
                new PlannedHeal(96.14, 2, 7, 2418, true, 1000150),
                new PlannedHeal(96.23, 3, 5, 2450, false, 186),
                new PlannedHeal(96.28, -1, 3, 860, true, 1001874),
                new PlannedHeal(96.28, -1, 5, 864, true, 1001874),
                new PlannedHeal(96.28, 2, 3, 1486, true, 1000150),
                new PlannedHeal(96.28, 2, 5, 1493, true, 1000150),
                new PlannedHeal(96.32, -1, 4, 1204, true, 1001874),
                new PlannedHeal(96.32, 2, 4, 2082, true, 1000150),
                new PlannedHeal(96.37, 3, 0, 2353, false, 186),
                new PlannedHeal(96.50, -1, 1, 879, true, 1001874),
                new PlannedHeal(96.50, 2, 1, 1519, true, 1000150),
                new PlannedHeal(97.08, 3, 1, 4942, false, 3583),
                new PlannedHeal(97.22, 3, 6, 4907, false, 3583),
                new PlannedHeal(97.89, 3, 0, 4934, false, 3583),
                new PlannedHeal(98.87, -1, 2, 875, true, 1001874),
                new PlannedHeal(98.87, 2, 2, 1513, true, 1000150),
                new PlannedHeal(98.96, -1, 0, 1458, true, 1001874),
                new PlannedHeal(98.96, 2, 0, 2100, true, 1000150),
                new PlannedHeal(99.14, -1, 6, 1196, true, 1001874),
                new PlannedHeal(99.14, -1, 7, 901, true, 1001874),
                new PlannedHeal(99.14, 2, 6, 2068, true, 1000150),
                new PlannedHeal(99.14, 2, 7, 1558, true, 1000150),
                new PlannedHeal(99.28, -1, 3, 889, true, 1001874),
                new PlannedHeal(99.28, -1, 5, 869, true, 1001874),
                new PlannedHeal(99.28, 2, 3, 1537, true, 1000150),
                new PlannedHeal(99.28, 2, 5, 1503, true, 1000150),
                new PlannedHeal(99.32, -1, 4, 862, true, 1001874),
                new PlannedHeal(99.32, 2, 4, 1492, true, 1000150),
                new PlannedHeal(99.50, -1, 1, 1034, true, 1001874),
                new PlannedHeal(99.50, 2, 1, 1788, true, 1000150),
                new PlannedHeal(101.73, 1, 1, 464, true, 1302),
                new PlannedHeal(101.87, -1, 2, 869, true, 1001874),
                new PlannedHeal(101.87, 2, 2, 1504, true, 1000150),
                new PlannedHeal(101.96, -1, 0, 1059, true, 1001874),
                new PlannedHeal(101.96, 2, 0, 1526, true, 1000150),
                new PlannedHeal(102.14, -1, 6, 1212, true, 1001874),
                new PlannedHeal(102.14, -1, 7, 899, true, 1001874),
                new PlannedHeal(102.14, 2, 6, 2095, true, 1000150),
                new PlannedHeal(102.14, 2, 7, 1554, true, 1000150),
                new PlannedHeal(102.27, -1, 3, 883, true, 1001874),
                new PlannedHeal(102.27, -1, 5, 867, true, 1001874),
                new PlannedHeal(102.27, 2, 3, 1528, true, 1000150),
                new PlannedHeal(102.27, 2, 5, 1499, true, 1000150),
                new PlannedHeal(102.32, -1, 4, 1345, true, 1001874),
                new PlannedHeal(102.32, 2, 4, 2327, true, 1000150),
                new PlannedHeal(102.45, -1, 1, 1624, false, 802),
                new PlannedHeal(102.50, -1, 1, 890, true, 1001874),
                new PlannedHeal(102.50, 2, 1, 1539, true, 1000150),
                new PlannedHeal(102.85, 0, 0, 467, true, 1302),
                new PlannedHeal(104.73, 1, 1, 464, true, 1302),
                new PlannedHeal(104.87, -1, 2, 897, true, 1001874),
                new PlannedHeal(104.87, 2, 2, 1552, true, 1000150),
                new PlannedHeal(104.96, -1, 0, 1418, true, 1001874),
                new PlannedHeal(104.96, 2, 0, 2043, true, 1000150),
                new PlannedHeal(105.13, -1, 6, 879, true, 1001874),
                new PlannedHeal(105.13, -1, 7, 857, true, 1001874),
                new PlannedHeal(105.13, 2, 6, 1521, true, 1000150),
                new PlannedHeal(105.13, 2, 7, 1482, true, 1000150),
                new PlannedHeal(105.27, -1, 3, 865, true, 1001874),
                new PlannedHeal(105.27, -1, 5, 854, true, 1001874),
                new PlannedHeal(105.27, 2, 3, 1496, true, 1000150),
                new PlannedHeal(105.27, 2, 5, 1476, true, 1000150),
                new PlannedHeal(105.31, -1, 4, 1220, true, 1001874),
                new PlannedHeal(105.31, 2, 4, 2109, true, 1000150),
                new PlannedHeal(105.49, -1, 1, 1336, true, 1001874),
                new PlannedHeal(105.49, 2, 1, 2311, true, 1000150),
                new PlannedHeal(105.67, -1, 0, 1566, false, 802),
                new PlannedHeal(105.85, 0, 0, 467, true, 1302),
                new PlannedHeal(107.19, 3, 0, 1282, true, 1001944),
                new PlannedHeal(107.19, 3, 1, 2023, true, 1001944),
                new PlannedHeal(107.19, 3, 2, 1231, true, 1001944),
                new PlannedHeal(107.19, 3, 4, 1989, true, 1001944),
                new PlannedHeal(107.19, 3, 5, 1918, true, 1001944),
                new PlannedHeal(107.19, 3, 6, 2024, true, 1001944),
                new PlannedHeal(107.19, 3, 7, 1216, true, 1001944),
                new PlannedHeal(107.73, 1, 1, 464, true, 1302),
                new PlannedHeal(107.86, 2, 2, 1443, true, 1000150),
                new PlannedHeal(107.95, 2, 0, 1475, true, 1000150),
                new PlannedHeal(108.09, 0, 0, 2364, false, 42, 10, -1.74),
                new PlannedHeal(108.13, 2, 6, 1544, true, 1000150),
                new PlannedHeal(108.13, 2, 7, 2446, true, 1000150),
                new PlannedHeal(108.27, 1, 1, 1752, false, 16139, 10, -1.56),
                new PlannedHeal(108.27, 2, 3, 2415, true, 1000150),
                new PlannedHeal(108.27, 2, 5, 1469, true, 1000150),
                new PlannedHeal(108.27, 3, 0, 1943, true, 1001944),
                new PlannedHeal(108.27, 3, 1, 1260, true, 1001944),
                new PlannedHeal(108.27, 3, 2, 1271, true, 1001944),
                new PlannedHeal(108.27, 3, 4, 1926, true, 1001944),
                new PlannedHeal(108.27, 3, 5, 1929, true, 1001944),
                new PlannedHeal(108.27, 3, 6, 1264, true, 1001944),
                new PlannedHeal(108.27, 3, 7, 1255, true, 1001944),
                new PlannedHeal(108.31, 2, 4, 2323, true, 1000150),
                new PlannedHeal(108.49, 2, 1, 1544, true, 1000150),
                new PlannedHeal(108.85, 0, 0, 467, true, 1302),
                new PlannedHeal(109.61, -1, 1, 1613, false, 802, 10, -0.22),
                new PlannedHeal(110.72, 1, 1, 464, true, 1302),
                new PlannedHeal(110.81, 4, 4, 328, true, 1302),
                new PlannedHeal(111.26, 3, 0, 1981, true, 1001944),
                new PlannedHeal(111.26, 3, 1, 1215, true, 1001944),
                new PlannedHeal(111.26, 3, 2, 1252, true, 1001944),
                new PlannedHeal(111.26, 3, 3, 1244, true, 1001944),
                new PlannedHeal(111.26, 3, 4, 1270, true, 1001944),
                new PlannedHeal(111.26, 3, 5, 1275, true, 1001944),
                new PlannedHeal(111.26, 3, 6, 1248, true, 1001944),
                new PlannedHeal(111.26, 3, 7, 1217, true, 1001944),
                new PlannedHeal(111.75, -1, 1, 3449, false, 16544, 10, 1.92),
                new PlannedHeal(111.89, -1, 4, 5325, false, 16544, 10, 2.06),
                new PlannedHeal(111.89, 0, 0, 467, true, 1302),
                new PlannedHeal(112.16, 5, 5, 4553, false, 7541),
                new PlannedHeal(112.20, 5, 5, 321, true, 1302),
                new PlannedHeal(112.42, -1, 5, 3359, false, 16544),
                new PlannedHeal(112.56, -1, 0, 5514, false, 16544),
                new PlannedHeal(113.09, 3, 3, 293, true, 1302),
                new PlannedHeal(113.27, -1, 4, 1581, false, 802),
                new PlannedHeal(113.72, 1, 1, 464, true, 1302),
                new PlannedHeal(113.76, 7, 7, 293, true, 1302),
                new PlannedHeal(113.81, 4, 4, 328, true, 1302),
                new PlannedHeal(114.25, 3, 0, 1226, true, 1001944),
                new PlannedHeal(114.25, 3, 2, 1257, true, 1001944),
                new PlannedHeal(114.25, 3, 3, 1259, true, 1001944),
                new PlannedHeal(114.25, 3, 5, 2029, true, 1001944),
                new PlannedHeal(114.25, 3, 6, 1254, true, 1001944),
                new PlannedHeal(114.25, 3, 7, 1247, true, 1001944),
                new PlannedHeal(114.66, 2, 2, 3668, false, 16534, 11, -1.43),
                new PlannedHeal(114.79, 2, 7, 3867, false, 16534, 11, -1.30),
                new PlannedHeal(114.84, 3, 3, 2471, false, 186, 11, -1.25),
                new PlannedHeal(114.88, 0, 0, 467, true, 1302),
                new PlannedHeal(114.92, 2, 3, 3790, false, 16534, 11, -1.16),
                new PlannedHeal(114.97, 3, 7, 2470, false, 186, 11, -1.12),
                new PlannedHeal(115.06, 2, 2, 293, true, 1302),
                new PlannedHeal(115.06, 2, 6, 3730, false, 16534, 11, -1.03),
                new PlannedHeal(115.10, 3, 6, 2479, false, 186, 11, -0.98),
                new PlannedHeal(115.19, 2, 0, 3691, false, 16534, 11, -0.89),
                new PlannedHeal(115.19, 5, 5, 321, true, 1302),
                new PlannedHeal(115.24, 3, 2, 3915, false, 186, 11, -0.85),
                new PlannedHeal(115.33, 2, 5, 3857, false, 16534, 11, -0.76),
                new PlannedHeal(115.37, 3, 0, 3812, false, 186, 11, -0.72),
                new PlannedHeal(115.46, 2, 1, 3841, false, 16534, 11, -0.63),
                new PlannedHeal(115.50, 3, 4, 2391, false, 186, 11, -0.58),
                new PlannedHeal(115.59, 2, 4, 6055, false, 16534, 11, -0.49),
                new PlannedHeal(115.64, 3, 5, 2386, false, 186, 11, -0.45),
                new PlannedHeal(115.77, 3, 1, 2356, false, 186, 11, -0.31),
                new PlannedHeal(116.04, 6, 6, 322, true, 1302),
                new PlannedHeal(116.09, 3, 3, 293, true, 1302),
                new PlannedHeal(116.71, 1, 1, 464, true, 1302),
                new PlannedHeal(116.75, 7, 7, 293, true, 1302),
                new PlannedHeal(116.80, 4, 4, 328, true, 1302),
                new PlannedHeal(116.93, 2, 2, 8078, false, 3571, 11, 0.85),
                new PlannedHeal(117.07, 2, 7, 4900, false, 3571, 11, 0.98),
                new PlannedHeal(117.25, 3, 0, 1224, true, 1001944),
                new PlannedHeal(117.25, 3, 2, 1212, true, 1001944),
                new PlannedHeal(117.25, 3, 3, 1241, true, 1001944),
                new PlannedHeal(117.25, 3, 4, 1268, true, 1001944),
                new PlannedHeal(117.25, 3, 5, 2005, true, 1001944),
                new PlannedHeal(117.25, 3, 6, 1926, true, 1001944),
                new PlannedHeal(117.25, 3, 7, 1268, true, 1001944),
                new PlannedHeal(117.34, 2, 3, 5063, false, 3571, 11, 1.25),
                new PlannedHeal(117.47, 2, 6, 8134, false, 3571, 11, 1.38),
                new PlannedHeal(117.60, 2, 0, 4877, false, 3571, 11, 1.52),
                new PlannedHeal(117.87, 2, 1, 7986, false, 3571, 11, 1.79),
                new PlannedHeal(118.00, 2, 5, 8282, false, 3571, 11, 1.92),
                new PlannedHeal(118.14, 2, 4, 8193, false, 3571),
                new PlannedHeal(118.18, -1, 1, 3249, true, 1001223),
                new PlannedHeal(119.70, 1, 1, 464, true, 1302),
                new PlannedHeal(119.79, 4, 4, 328, true, 1302),
                new PlannedHeal(120.28, 3, 0, 1213, true, 1001944),
                new PlannedHeal(120.28, 3, 1, 1227, true, 1001944),
                new PlannedHeal(120.28, 3, 2, 1265, true, 1001944),
                new PlannedHeal(120.28, 3, 3, 1258, true, 1001944),
                new PlannedHeal(120.28, 3, 4, 1233, true, 1001944),
                new PlannedHeal(120.28, 3, 5, 1223, true, 1001944),
                new PlannedHeal(120.28, 3, 6, 1227, true, 1001944),
                new PlannedHeal(120.28, 3, 7, 2005, true, 1001944),
                new PlannedHeal(120.86, 0, 0, 467, true, 1302),
                new PlannedHeal(121.45, -1, 4, 1632, false, 802),
                new PlannedHeal(122.74, 1, 1, 464, true, 1302),
                new PlannedHeal(122.79, 4, 4, 328, true, 1302),
            });

        /// <summary>
        /// 配置 C 的 P1B（限制器減檔 → 正義飛踢）：那一場 28.09 秒。出招 4 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1B_C = new IncomingPhase(1, 2.24, // 出招間隔（秒）
            new uint[0], // 不算出招：沒有
            new double[] { 9.51, 14.15, 18.80, 23.44 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 1, -1, 1193, 28.1f, 0), // ST → 首領 雪仇
                new PlannedStatus(0.00, 3, 0, 297, 29.4f, 0), // H2 → MT 鼓舞
                new PlannedStatus(0.00, 3, 0, 299, 2.2f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(0.00, 3, 1, 297, 29.4f, 0, 2835), // H2 → ST 鼓舞
                new PlannedStatus(0.00, 3, 1, 299, 2.2f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(0.00, 3, 2, 297, 20.7f, 0, 4502), // H2 → H1 鼓舞
                new PlannedStatus(0.00, 3, 2, 299, 2.2f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(0.00, 3, 3, 297, 20.7f, 0), // H2 → H2 鼓舞
                new PlannedStatus(0.00, 3, 3, 299, 2.2f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(0.00, 3, 4, 297, 29.4f, 0, 2797), // H2 → D1 鼓舞
                new PlannedStatus(0.00, 3, 4, 299, 2.3f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(0.00, 3, 5, 297, 29.4f, 0, 2700), // H2 → D2 鼓舞
                new PlannedStatus(0.00, 3, 5, 299, 2.3f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(0.00, 3, 6, 297, 29.4f, 0, 4320), // H2 → D3 鼓舞
                new PlannedStatus(0.00, 3, 6, 299, 2.2f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(0.00, 3, 7, 297, 29.4f, 0, 2861), // H2 → D4 鼓舞
                new PlannedStatus(0.00, 3, 7, 299, 2.2f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(20.32, 3, 0, 299, 3.9f, 0, 0, 3, 1.52), // H2 → MT 野戰治療陣
                new PlannedStatus(20.32, 3, 1, 299, 3.9f, 0, 0, 3, 1.52), // H2 → ST 野戰治療陣
                new PlannedStatus(20.32, 3, 3, 299, 3.9f, 0, 0, 3, 1.52), // H2 → H2 野戰治療陣
                new PlannedStatus(21.26, 3, 5, 299, 3.0f, 0, 0, 3, 2.46), // H2 → D2 野戰治療陣
                new PlannedStatus(24.25, 3, 0, 299, 3.0f, 0, 0, 4, 0.81), // H2 → MT 野戰治療陣
                new PlannedStatus(24.25, 3, 1, 299, 3.0f, 0, 0, 4, 0.81), // H2 → ST 野戰治療陣
                new PlannedStatus(24.25, 3, 2, 299, 3.0f, 0, 0, 4, 0.81), // H2 → H1 野戰治療陣
                new PlannedStatus(24.25, 3, 3, 299, 3.0f, 0, 0, 4, 0.81), // H2 → H2 野戰治療陣
                new PlannedStatus(24.25, 3, 5, 299, 3.0f, 0, 0, 4, 0.81), // H2 → D2 野戰治療陣
                new PlannedStatus(24.25, 3, 7, 299, 3.0f, 0, 0, 4, 0.81), // H2 → D4 野戰治療陣
                new PlannedStatus(25.86, 1, 1, 1839, 2.2f, 0, 0, 4, 2.41), // ST → ST 光之心
                new PlannedStatus(25.99, 1, 0, 1839, 2.1f, 0, 0, 4, 2.54), // ST → MT 光之心
                new PlannedStatus(26.12, 1, 7, 1839, 2.0f, 0, 0, 4, 2.68), // ST → D4 光之心
                new PlannedStatus(26.26, 1, 2, 1839, 1.8f, 0, 0, 4, 2.81), // ST → H1 光之心
                new PlannedStatus(26.39, 1, 3, 1839, 1.7f, 0, 0, 4, 2.95), // ST → H2 光之心
                new PlannedStatus(26.53, 1, 5, 1839, 1.6f, 0, 0, 4, 3.08), // ST → D2 光之心
                new PlannedStatus(26.57, 3, 0, 297, 30.0f, 0, 0, 4, 3.13), // H2 → MT 鼓舞
                new PlannedStatus(26.57, 3, 1, 297, 30.0f, 0, 0, 4, 3.13), // H2 → ST 鼓舞
                new PlannedStatus(26.57, 3, 2, 297, 30.0f, 0, 0, 4, 3.13), // H2 → H1 鼓舞
                new PlannedStatus(26.57, 3, 3, 297, 30.0f, 0, 0, 4, 3.13), // H2 → H2 鼓舞
                new PlannedStatus(26.57, 3, 4, 297, 30.0f, 0, 0, 4, 3.13), // H2 → D1 鼓舞
                new PlannedStatus(26.57, 3, 5, 297, 30.0f, 0, 0, 4, 3.13), // H2 → D2 鼓舞
                new PlannedStatus(26.57, 3, 6, 297, 30.0f, 0, 0, 4, 3.13), // H2 → D3 鼓舞
                new PlannedStatus(26.57, 3, 7, 297, 30.0f, 0, 0, 4, 3.13), // H2 → D4 鼓舞
                new PlannedStatus(26.66, 1, 4, 1839, 1.4f, 0, 0, 4, 3.21), // ST → D1 光之心
                new PlannedStatus(26.79, 1, 6, 1839, 1.3f, 0, 0, 4, 3.35), // ST → D3 光之心
                new PlannedStatus(27.24, 3, 0, 299, 0.8f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(27.24, 3, 1, 299, 0.8f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(27.24, 3, 2, 299, 0.8f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(27.24, 3, 3, 299, 0.8f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(27.24, 3, 4, 299, 0.8f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(27.24, 3, 5, 299, 0.8f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(27.24, 3, 6, 299, 0.8f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(27.24, 3, 7, 299, 0.8f, 0), // H2 → D4 野戰治療陣
            },
            new PlannedCast[]
            {
                new PlannedCast(13.35, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(19.69, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(25.23, 1, 16160, -1), // ST 光之心
                new PlannedCast(26.57, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(26.84, 2, 16534, -1), // H1 狂喜之心
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.67, 3, 6, 3757, false, 186),
                new PlannedHeal(0.71, 2, 2, 2480, false, 133),
                new PlannedHeal(0.80, 3, 1, 2466, false, 186),
                new PlannedHeal(0.85, 0, 0, 467, true, 1302),
                new PlannedHeal(0.85, 2, 4, 3995, false, 133),
                new PlannedHeal(0.94, 3, 7, 2488, false, 186),
                new PlannedHeal(0.98, 2, 0, 2544, false, 133),
                new PlannedHeal(1.07, 3, 4, 2433, false, 186),
                new PlannedHeal(1.11, 2, 7, 2557, false, 133),
                new PlannedHeal(1.25, 2, 3, 2454, false, 133),
                new PlannedHeal(1.34, 3, 0, 3750, false, 186),
                new PlannedHeal(1.38, 2, 5, 2560, false, 133),
                new PlannedHeal(1.47, 3, 5, 2348, false, 186),
                new PlannedHeal(1.52, 2, 6, 4055, false, 133),
                new PlannedHeal(1.65, 2, 1, 2540, false, 133),
                new PlannedHeal(1.79, -1, 1, 2543, false, 802),
                new PlannedHeal(2.73, 1, 1, 464, true, 1302),
                new PlannedHeal(2.86, 2, 2, 1324, true, 1000150),
                new PlannedHeal(2.95, 2, 0, 2124, true, 1000150),
                new PlannedHeal(3.13, 2, 6, 1227, true, 1000150),
                new PlannedHeal(3.13, 2, 7, 1999, true, 1000150),
                new PlannedHeal(3.26, 2, 3, 1282, true, 1000150),
                new PlannedHeal(3.26, 2, 5, 1204, true, 1000150),
                new PlannedHeal(3.31, 2, 4, 1255, true, 1000150),
                new PlannedHeal(3.48, 2, 1, 1268, true, 1000150),
                new PlannedHeal(5.31, -1, 1, 1599, false, 802),
                new PlannedHeal(5.72, 1, 1, 464, true, 1302),
                new PlannedHeal(5.85, 2, 2, 1290, true, 1000150),
                new PlannedHeal(5.94, 2, 0, 1319, true, 1000150),
                new PlannedHeal(6.12, 2, 6, 1211, true, 1000150),
                new PlannedHeal(6.12, 2, 7, 2025, true, 1000150),
                new PlannedHeal(6.25, 2, 3, 1292, true, 1000150),
                new PlannedHeal(6.25, 2, 5, 1964, true, 1000150),
                new PlannedHeal(6.30, 2, 4, 1214, true, 1000150),
                new PlannedHeal(6.47, 2, 1, 2102, true, 1000150),
                new PlannedHeal(8.71, 1, 1, 464, true, 1302),
                new PlannedHeal(8.84, 2, 2, 1966, true, 1000150),
                new PlannedHeal(8.89, -1, 1, 1654, false, 802, 1, -0.94),
                new PlannedHeal(8.93, 2, 0, 1301, true, 1000150),
                new PlannedHeal(9.11, 2, 6, 1204, true, 1000150),
                new PlannedHeal(9.11, 2, 7, 1200, true, 1000150),
                new PlannedHeal(9.24, 2, 3, 1299, true, 1000150),
                new PlannedHeal(9.24, 2, 5, 1256, true, 1000150),
                new PlannedHeal(9.29, 2, 4, 1256, true, 1000150),
                new PlannedHeal(9.47, 2, 1, 1203, true, 1000150),
                new PlannedHeal(10.00, 2, 2, 293, true, 1302),
                new PlannedHeal(11.70, 1, 1, 279, true, 1302),
                new PlannedHeal(11.74, 7, 7, 293, true, 1302),
                new PlannedHeal(11.83, 2, 2, 1204, true, 1000150),
                new PlannedHeal(11.92, 2, 0, 1293, true, 1000150),
                new PlannedHeal(12.15, 2, 6, 1315, true, 1000150),
                new PlannedHeal(12.15, 2, 7, 2028, true, 1000150),
                new PlannedHeal(12.24, 2, 3, 1253, true, 1000150),
                new PlannedHeal(12.24, 2, 5, 1999, true, 1000150),
                new PlannedHeal(12.32, 2, 4, 1312, true, 1000150),
                new PlannedHeal(12.46, 2, 1, 1294, true, 1000150),
                new PlannedHeal(13.04, 2, 2, 293, true, 1302),
                new PlannedHeal(13.22, -1, 7, 2500, false, 802, 2, -1.25),
                new PlannedHeal(14.20, 2, 2, 2521, false, 133, 2, -0.27),
                new PlannedHeal(14.33, 2, 0, 2531, false, 133, 2, -0.13),
                new PlannedHeal(14.47, 2, 7, 2572, false, 133, 2, 0.00),
                new PlannedHeal(14.60, 2, 1, 2478, false, 133, 2, 0.13),
                new PlannedHeal(14.73, 7, 7, 293, true, 1302),
                new PlannedHeal(14.78, 4, 4, 328, true, 1302),
                new PlannedHeal(14.87, 2, 2, 1245, true, 1000150),
                new PlannedHeal(14.96, 2, 0, 2026, true, 1000150),
                new PlannedHeal(15.14, 2, 6, 1217, true, 1000150),
                new PlannedHeal(15.14, 2, 7, 1990, true, 1000150),
                new PlannedHeal(15.27, 2, 3, 2028, true, 1000150),
                new PlannedHeal(15.27, 2, 5, 1302, true, 1000150),
                new PlannedHeal(15.31, 2, 4, 2023, true, 1000150),
                new PlannedHeal(15.49, 2, 1, 1994, true, 1000150),
                new PlannedHeal(16.03, 2, 2, 293, true, 1302),
                new PlannedHeal(16.21, -1, 4, 1655, false, 802, 2, 1.74),
                new PlannedHeal(17.01, 6, 6, 322, true, 1302),
                new PlannedHeal(17.77, 4, 4, 328, true, 1302),
                new PlannedHeal(17.77, 7, 7, 293, true, 1302),
                new PlannedHeal(17.86, 2, 2, 1320, true, 1000150),
                new PlannedHeal(17.95, 2, 0, 2020, true, 1000150),
                new PlannedHeal(18.13, 2, 7, 2044, true, 1000150),
                new PlannedHeal(18.49, 2, 1, 2089, true, 1000150),
                new PlannedHeal(19.02, 2, 2, 293, true, 1302),
                new PlannedHeal(20.00, 6, 6, 322, true, 1302),
                new PlannedHeal(20.27, -1, 6, 2585, false, 802, 3, 1.16),
                new PlannedHeal(20.32, 3, 0, 1240, true, 1001944),
                new PlannedHeal(20.32, 3, 1, 1255, true, 1001944),
                new PlannedHeal(20.32, 3, 3, 1251, true, 1001944),
                new PlannedHeal(20.72, 1, 1, 464, true, 1302),
                new PlannedHeal(20.76, 4, 4, 328, true, 1302),
                new PlannedHeal(20.76, 7, 7, 293, true, 1302),
                new PlannedHeal(20.85, 2, 2, 1224, true, 1000150),
                new PlannedHeal(20.94, 2, 0, 1224, true, 1000150),
                new PlannedHeal(21.12, 2, 7, 1224, true, 1000150),
                new PlannedHeal(21.26, 3, 0, 1271, true, 1001944),
                new PlannedHeal(21.26, 3, 1, 1247, true, 1001944),
                new PlannedHeal(21.26, 3, 3, 1279, true, 1001944),
                new PlannedHeal(21.26, 3, 5, 1243, true, 1001944),
                new PlannedHeal(21.48, 2, 1, 1311, true, 1000150),
                new PlannedHeal(21.84, 0, 0, 467, true, 1302),
                new PlannedHeal(22.02, 2, 2, 293, true, 1302),
                new PlannedHeal(23.00, 6, 6, 322, true, 1302),
                new PlannedHeal(23.71, 1, 1, 464, true, 1302),
                new PlannedHeal(23.80, 4, 4, 328, true, 1302),
                new PlannedHeal(23.85, 2, 2, 1253, true, 1000150),
                new PlannedHeal(23.94, 2, 0, 2033, true, 1000150),
                new PlannedHeal(24.07, -1, 6, 1633, false, 802, 4, 0.31),
                new PlannedHeal(24.12, 2, 0, 2249, true, 1001911),
                new PlannedHeal(24.12, 2, 1, 1405, true, 1001911),
                new PlannedHeal(24.12, 2, 2, 2236, true, 1001911),
                new PlannedHeal(24.12, 2, 3, 1421, true, 1001911),
                new PlannedHeal(24.12, 2, 5, 2231, true, 1001911),
                new PlannedHeal(24.12, 2, 7, 1999, true, 1000150),
                new PlannedHeal(24.12, 2, 7, 1379, true, 1001911),
                new PlannedHeal(24.25, 3, 0, 1388, true, 1001944),
                new PlannedHeal(24.25, 3, 1, 1409, true, 1001944),
                new PlannedHeal(24.25, 3, 2, 1401, true, 1001944),
                new PlannedHeal(24.25, 3, 3, 1386, true, 1001944),
                new PlannedHeal(24.25, 3, 5, 2208, true, 1001944),
                new PlannedHeal(24.25, 3, 7, 2148, true, 1001944),
                new PlannedHeal(24.47, 2, 1, 1232, true, 1000150),
                new PlannedHeal(26.03, 6, 6, 322, true, 1302),
                new PlannedHeal(26.08, 3, 3, 293, true, 1302),
                new PlannedHeal(26.79, 4, 4, 328, true, 1302),
                new PlannedHeal(26.84, 2, 0, 2159, true, 1001911),
                new PlannedHeal(26.84, 2, 1, 1423, true, 1001911),
                new PlannedHeal(26.84, 2, 2, 1266, true, 1000150),
                new PlannedHeal(26.84, 2, 2, 1372, true, 1001911),
                new PlannedHeal(26.84, 2, 3, 1409, true, 1001911),
                new PlannedHeal(26.84, 2, 4, 2191, true, 1001911),
                new PlannedHeal(26.84, 2, 5, 2291, true, 1001911),
                new PlannedHeal(26.84, 2, 6, 2178, true, 1001911),
                new PlannedHeal(26.84, 2, 7, 2247, true, 1001911),
                new PlannedHeal(26.93, 2, 0, 1929, true, 1000150),
                new PlannedHeal(27.15, -1, 5, 1718, false, 802, 4, 3.39),
                new PlannedHeal(27.15, 2, 7, 2022, true, 1000150),
                new PlannedHeal(27.24, 3, 0, 1349, true, 1001944),
                new PlannedHeal(27.24, 3, 1, 1328, true, 1001944),
                new PlannedHeal(27.24, 3, 2, 1366, true, 1001944),
                new PlannedHeal(27.24, 3, 3, 1399, true, 1001944),
                new PlannedHeal(27.24, 3, 4, 1401, true, 1001944),
                new PlannedHeal(27.24, 3, 5, 1335, true, 1001944),
                new PlannedHeal(27.24, 3, 6, 2118, true, 1001944),
                new PlannedHeal(27.24, 3, 7, 1395, true, 1001944),
                new PlannedHeal(27.46, 2, 1, 1318, true, 1000150),
                new PlannedHeal(27.55, 2, 6, 6769, false, 16534),
                new PlannedHeal(27.69, 3, 3, 2624, false, 186),
                new PlannedHeal(27.82, 2, 5, 4149, false, 16534),
                new PlannedHeal(27.82, 3, 4, 2372, false, 186),
                new PlannedHeal(27.96, 2, 4, 4216, false, 16534),
                new PlannedHeal(27.96, 3, 6, 3941, false, 186),
            });

        /// <summary>
        /// 配置 D 的 P1A（開怪 → 限制器減檔）：那一場 121.62 秒。出招 11 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1A_D = new IncomingPhase(1, 1.49, // 出招間隔（秒）
            new uint[] { 18808, 18809, 19278, 18462, 18869 }, // 不算出招：普攻（有生命活水）、普攻（活水之手）、普攻（狩獵人偶）、污染蒸氣、萬變水波（本體）
            new double[] { 11.25, 19.31, 35.52, 37.53, 42.74, 56.64, 70.01, 89.17, 91.75, 108.90, 115.09 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 2, 0, 1889, 30.0f, 0, 5056), // H1 → MT 天星交錯
                new PlannedStatus(0.00, 2, 0, 3892, 30.0f, 0, 6464), // H1 → MT 建築神之塔
                new PlannedStatus(0.00, 3, 0, 297, 30.0f, 0, 9263), // H2 → MT 鼓舞
                new PlannedStatus(0.00, 3, 0, 1918, 30.0f, 0, 9263), // H2 → MT 激勵
                new PlannedStatus(0.00, 3, 1, 297, 30.0f, 0, 9263), // H2 → ST 鼓舞
                new PlannedStatus(0.00, 3, 2, 297, 30.0f, 0, 9263), // H2 → H1 鼓舞
                new PlannedStatus(0.00, 3, 3, 297, 30.0f, 0, 9263), // H2 → H2 鼓舞
                new PlannedStatus(0.00, 3, 4, 297, 30.0f, 0, 9263), // H2 → D1 鼓舞
                new PlannedStatus(0.00, 3, 5, 297, 30.0f, 0, 9263), // H2 → D2 鼓舞
                new PlannedStatus(0.00, 3, 6, 297, 30.0f, 0, 9263), // H2 → D3 鼓舞
                new PlannedStatus(0.00, 3, 7, 297, 30.0f, 0, 9263), // H2 → D4 鼓舞
                new PlannedStatus(6.62, 1, 0, 1174, 6.0f, 0), // ST → MT 干預
                new PlannedStatus(11.56, 0, -1, 1193, 10.0f, 0, 0, 1, 0.31), // MT → 首領 雪仇
                new PlannedStatus(11.87, 3, 0, 299, 3.2f, 0, 0, 1, 0.62), // H2 → MT 野戰治療陣
                new PlannedStatus(11.87, 3, 1, 299, 3.2f, 0, 0, 1, 0.62), // H2 → ST 野戰治療陣
                new PlannedStatus(11.87, 3, 2, 299, 3.2f, 0, 0, 1, 0.62), // H2 → H1 野戰治療陣
                new PlannedStatus(11.87, 3, 3, 299, 3.2f, 0, 0, 1, 0.62), // H2 → H2 野戰治療陣
                new PlannedStatus(11.87, 3, 4, 299, 3.2f, 0, 0, 1, 0.62), // H2 → D1 野戰治療陣
                new PlannedStatus(11.87, 3, 5, 299, 3.2f, 0, 0, 1, 0.62), // H2 → D2 野戰治療陣
                new PlannedStatus(11.87, 3, 6, 299, 3.2f, 0, 0, 1, 0.62), // H2 → D3 野戰治療陣
                new PlannedStatus(11.87, 3, 7, 299, 3.2f, 0, 0, 1, 0.62), // H2 → D4 野戰治療陣
                new PlannedStatus(13.03, 5, -1, 1195, 10.0f, 0, 0, 1, 1.78), // D2 → 首領 牽制
                new PlannedStatus(15.08, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(15.08, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(15.08, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(15.08, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(15.08, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(15.08, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(15.08, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(15.08, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(17.62, 2, 0, 849, 5.4f, 0, 0, 2, -1.69), // H1 → MT 命運之輪
                new PlannedStatus(17.62, 2, 1, 849, 5.4f, 0, 0, 2, -1.69), // H1 → ST 命運之輪
                new PlannedStatus(17.62, 2, 2, 849, 5.4f, 0, 0, 2, -1.69), // H1 → H1 命運之輪
                new PlannedStatus(17.62, 2, 3, 849, 5.4f, 0, 0, 2, -1.69), // H1 → H2 命運之輪
                new PlannedStatus(17.62, 2, 4, 849, 5.4f, 0, 0, 2, -1.69), // H1 → D1 命運之輪
                new PlannedStatus(17.62, 2, 5, 849, 5.4f, 0, 0, 2, -1.69), // H1 → D2 命運之輪
                new PlannedStatus(17.62, 2, 6, 849, 5.4f, 0, 0, 2, -1.69), // H1 → D3 命運之輪
                new PlannedStatus(17.62, 2, 7, 849, 5.4f, 0, 0, 2, -1.69), // H1 → D4 命運之輪
                new PlannedStatus(17.62, 5, 5, 1232, 3.0f, 0, 0, 2, -1.69), // D2 → D2 心眼（等級 80）
                new PlannedStatus(18.11, 3, 0, 299, 3.0f, 0, 0, 2, -1.20), // H2 → MT 野戰治療陣
                new PlannedStatus(18.11, 3, 1, 299, 3.0f, 0, 0, 2, -1.20), // H2 → ST 野戰治療陣
                new PlannedStatus(18.11, 3, 2, 299, 3.0f, 0, 0, 2, -1.20), // H2 → H1 野戰治療陣
                new PlannedStatus(18.11, 3, 3, 299, 3.0f, 0, 0, 2, -1.20), // H2 → H2 野戰治療陣
                new PlannedStatus(18.11, 3, 4, 299, 3.0f, 0, 0, 2, -1.20), // H2 → D1 野戰治療陣
                new PlannedStatus(18.11, 3, 5, 299, 3.0f, 0, 0, 2, -1.20), // H2 → D2 野戰治療陣
                new PlannedStatus(18.11, 3, 6, 299, 3.0f, 0, 0, 2, -1.20), // H2 → D3 野戰治療陣
                new PlannedStatus(18.11, 3, 7, 299, 3.0f, 0, 0, 2, -1.20), // H2 → D4 野戰治療陣
                new PlannedStatus(18.59, 0, 0, 735, 5.0f, 0, 0, 2, -0.71), // MT → MT 原初的直覺（等級 80）
                new PlannedStatus(21.09, 3, 0, 299, 3.0f, 0, 0, 2, 1.78), // H2 → MT 野戰治療陣
                new PlannedStatus(21.09, 3, 1, 299, 3.0f, 0, 0, 2, 1.78), // H2 → ST 野戰治療陣
                new PlannedStatus(21.09, 3, 2, 299, 3.0f, 0, 0, 2, 1.78), // H2 → H1 野戰治療陣
                new PlannedStatus(21.09, 3, 3, 299, 3.0f, 0, 0, 2, 1.78), // H2 → H2 野戰治療陣
                new PlannedStatus(21.09, 3, 4, 299, 3.0f, 0, 0, 2, 1.78), // H2 → D1 野戰治療陣
                new PlannedStatus(21.09, 3, 5, 299, 3.0f, 0, 0, 2, 1.78), // H2 → D2 野戰治療陣
                new PlannedStatus(21.09, 3, 6, 299, 3.0f, 0, 0, 2, 1.78), // H2 → D3 野戰治療陣
                new PlannedStatus(21.09, 3, 7, 299, 3.0f, 0, 0, 2, 1.78), // H2 → D4 野戰治療陣
                new PlannedStatus(21.18, 3, 0, 297, 30.0f, 0, 3037, 2, 1.87), // H2 → MT 鼓舞
                new PlannedStatus(21.18, 3, 1, 297, 30.0f, 0, 2991, 2, 1.87), // H2 → ST 鼓舞
                new PlannedStatus(21.18, 3, 2, 297, 30.0f, 0, 2921, 2, 1.87), // H2 → H1 鼓舞
                new PlannedStatus(21.18, 3, 3, 297, 30.0f, 0, 3003, 2, 1.87), // H2 → H2 鼓舞
                new PlannedStatus(21.18, 3, 4, 297, 30.0f, 0, 0, 2, 1.87), // H2 → D1 鼓舞
                new PlannedStatus(21.18, 3, 5, 297, 30.0f, 0, 3009, 2, 1.87), // H2 → D2 鼓舞
                new PlannedStatus(21.18, 3, 6, 297, 30.0f, 0, 2887, 2, 1.87), // H2 → D3 鼓舞
                new PlannedStatus(21.18, 3, 7, 297, 30.0f, 0, 2929, 2, 1.87), // H2 → D4 鼓舞
                new PlannedStatus(23.63, 0, 0, 1457, 30.0f, 0, 7940), // MT → MT 擺脫
                new PlannedStatus(23.63, 0, 1, 1457, 30.0f, 0, 7928), // MT → ST 擺脫
                new PlannedStatus(23.63, 0, 2, 1457, 30.0f, 0, 5003), // MT → H1 擺脫
                new PlannedStatus(23.63, 0, 3, 1457, 30.0f, 0, 4994), // MT → H2 擺脫
                new PlannedStatus(23.63, 0, 4, 1457, 30.0f, 0), // MT → D1 擺脫
                new PlannedStatus(23.63, 0, 5, 1457, 30.0f, 0, 5496), // MT → D2 擺脫
                new PlannedStatus(23.63, 0, 6, 1457, 30.0f, 0, 5473), // MT → D3 擺脫
                new PlannedStatus(23.63, 0, 7, 1457, 30.0f, 0, 4978), // MT → D4 擺脫
                new PlannedStatus(24.08, 3, 0, 299, 5.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(24.08, 3, 1, 299, 5.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(24.08, 3, 2, 299, 5.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(24.08, 3, 3, 299, 5.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(24.08, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(24.08, 3, 5, 299, 5.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(24.08, 3, 6, 299, 5.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(24.08, 3, 7, 299, 5.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(25.73, 3, 0, 1917, 30.0f, 0, 2861), // H2 → MT 炽天的幕帘
                new PlannedStatus(25.73, 3, 1, 1917, 30.0f, 0, 2840), // H2 → ST 炽天的幕帘
                new PlannedStatus(25.73, 3, 2, 1917, 30.0f, 0, 2856), // H2 → H1 炽天的幕帘
                new PlannedStatus(25.73, 3, 3, 1917, 30.0f, 0, 4592), // H2 → H2 炽天的幕帘
                new PlannedStatus(25.73, 3, 4, 1917, 30.0f, 0), // H2 → D1 炽天的幕帘
                new PlannedStatus(25.73, 3, 5, 1917, 30.0f, 0, 2820), // H2 → D2 炽天的幕帘
                new PlannedStatus(25.73, 3, 6, 1917, 30.0f, 0, 4567), // H2 → D3 炽天的幕帘
                new PlannedStatus(25.73, 3, 7, 1917, 30.0f, 0, 4565), // H2 → D4 炽天的幕帘
                new PlannedStatus(29.60, 7, 7, 168, 20.0f, 0, 8785), // D4 → D4 魔罩
                new PlannedStatus(31.03, 3, 0, 1917, 30.0f, 0, 1731), // H2 → MT 炽天的幕帘
                new PlannedStatus(34.23, 3, 0, 1917, 30.0f, 0, 1749, 3, -1.29), // H2 → MT 炽天的幕帘
                new PlannedStatus(35.53, 0, 0, 409, 10.0f, 0, 0, 3, 0.00), // MT → MT 死鬥
                new PlannedStatus(37.40, 3, 4, 1875, 20.0f, 0, 0, 4, -0.13), // H2 → D1 熾天的幻光（熾天使）
                new PlannedStatus(37.53, 3, 5, 1875, 20.0f, 0, 0, 4, 0.00), // H2 → D2 熾天的幻光（熾天使）
                new PlannedStatus(37.66, 3, 6, 1875, 20.0f, 0, 0, 4, 0.13), // H2 → D3 熾天的幻光（熾天使）
                new PlannedStatus(37.80, 3, 3, 1875, 20.0f, 0, 0, 4, 0.27), // H2 → H2 熾天的幻光（熾天使）
                new PlannedStatus(37.93, 3, 0, 1917, 30.0f, 0, 1740, 4, 0.40), // H2 → MT 炽天的幕帘
                new PlannedStatus(37.93, 3, 2, 1875, 20.0f, 0, 0, 4, 0.40), // H2 → H1 熾天的幻光（熾天使）
                new PlannedStatus(38.06, 3, 7, 1875, 20.0f, 0, 0, 4, 0.53), // H2 → D4 熾天的幻光（熾天使）
                new PlannedStatus(38.20, 3, 1, 1875, 20.0f, 0, 0, 4, 0.67), // H2 → ST 熾天的幻光（熾天使）
                new PlannedStatus(38.33, 3, 0, 1875, 20.0f, 0, 0, 4, 0.80), // H2 → MT 熾天的幻光（熾天使）
                new PlannedStatus(41.45, 3, 7, 1917, 30.0f, 0, 2749, 5, -1.29), // H2 → D4 炽天的幕帘
                new PlannedStatus(42.52, 3, 0, 1917, 30.0f, 0, 0, 5, -0.22), // H2 → MT 炽天的幕帘
                new PlannedStatus(42.52, 3, 1, 1917, 30.0f, 0, 0, 5, -0.22), // H2 → ST 炽天的幕帘
                new PlannedStatus(42.52, 3, 2, 1917, 30.0f, 0, 2836, 5, -0.22), // H2 → H1 炽天的幕帘
                new PlannedStatus(42.52, 3, 3, 1917, 30.0f, 0, 4489, 5, -0.22), // H2 → H2 炽天的幕帘
                new PlannedStatus(42.52, 3, 4, 1917, 30.0f, 0, 2808, 5, -0.22), // H2 → D1 炽天的幕帘
                new PlannedStatus(42.52, 3, 5, 1917, 30.0f, 0, 4515, 5, -0.22), // H2 → D2 炽天的幕帘
                new PlannedStatus(42.52, 3, 6, 1917, 30.0f, 0, 4510, 5, -0.22), // H2 → D3 炽天的幕帘
                new PlannedStatus(43.94, 1, 1, 1191, 20.0f, 0, 0, 5, 1.20), // ST → ST 鐵壁
                new PlannedStatus(44.61, 3, 0, 1917, 30.0f, 0, 0, 5, 1.87), // H2 → MT 炽天的幕帘
                new PlannedStatus(44.70, 3, 0, 299, 3.4f, 0, 0, 5, 1.96), // H2 → MT 野戰治療陣
                new PlannedStatus(44.70, 3, 1, 299, 3.4f, 0, 0, 5, 1.96), // H2 → ST 野戰治療陣
                new PlannedStatus(44.70, 3, 2, 299, 3.4f, 0, 0, 5, 1.96), // H2 → H1 野戰治療陣
                new PlannedStatus(44.70, 3, 3, 299, 3.4f, 0, 0, 5, 1.96), // H2 → H2 野戰治療陣
                new PlannedStatus(44.70, 3, 4, 299, 3.4f, 0, 0, 5, 1.96), // H2 → D1 野戰治療陣
                new PlannedStatus(44.70, 3, 6, 299, 3.4f, 0, 0, 5, 1.96), // H2 → D3 野戰治療陣
                new PlannedStatus(44.70, 3, 7, 299, 3.4f, 0, 0, 5, 1.96), // H2 → D4 野戰治療陣
                new PlannedStatus(45.81, 2, 0, 1921, 30.0f, 0, 4257), // H1 → MT 中間學派
                new PlannedStatus(45.81, 2, 1, 1921, 30.0f, 0), // H1 → ST 中間學派
                new PlannedStatus(45.81, 2, 2, 1921, 30.0f, 0, 6820), // H1 → H1 中間學派
                new PlannedStatus(45.81, 2, 3, 1921, 30.0f, 0), // H1 → H2 中間學派
                new PlannedStatus(45.81, 2, 4, 1921, 30.0f, 0), // H1 → D1 中間學派
                new PlannedStatus(45.81, 2, 5, 1921, 30.0f, 0), // H1 → D2 中間學派
                new PlannedStatus(45.81, 2, 6, 1921, 30.0f, 0), // H1 → D3 中間學派
                new PlannedStatus(45.81, 2, 7, 1921, 30.0f, 0), // H1 → D4 中間學派
                new PlannedStatus(46.17, 0, 1, 1858, 6.0f, 0), // MT → ST 原初的勇猛（對象）
                new PlannedStatus(48.08, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(48.08, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(48.08, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(48.08, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(48.08, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(48.08, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(48.08, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(48.08, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(48.40, 2, 1, 1921, 30.0f, 0, 6576), // H1 → ST 中間學派
                new PlannedStatus(48.40, 2, 3, 1921, 30.0f, 0), // H1 → H2 中間學派
                new PlannedStatus(48.40, 2, 4, 1921, 30.0f, 0, 4320), // H1 → D1 中間學派
                new PlannedStatus(48.40, 2, 6, 1921, 30.0f, 0), // H1 → D3 中間學派
                new PlannedStatus(48.40, 2, 7, 1921, 30.0f, 0), // H1 → D4 中間學派
                new PlannedStatus(49.07, 3, 0, 297, 30.0f, 0, 3797), // H2 → MT 鼓舞
                new PlannedStatus(49.07, 3, 1, 297, 30.0f, 0, 3920), // H2 → ST 鼓舞
                new PlannedStatus(49.07, 3, 2, 297, 30.0f, 0, 6307), // H2 → H1 鼓舞
                new PlannedStatus(49.07, 3, 3, 297, 30.0f, 0, 3785), // H2 → H2 鼓舞
                new PlannedStatus(49.07, 3, 4, 297, 30.0f, 0, 3985), // H2 → D1 鼓舞
                new PlannedStatus(49.07, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(49.07, 3, 6, 297, 30.0f, 0, 3903), // H2 → D3 鼓舞
                new PlannedStatus(49.07, 3, 7, 297, 30.0f, 0, 3858), // H2 → D4 鼓舞
                new PlannedStatus(51.11, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(51.11, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(51.11, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(51.11, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(51.11, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(51.11, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(51.11, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(51.11, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(51.47, 0, 0, 89, 15.0f, 0), // MT → MT 復仇（等級 80）
                new PlannedStatus(52.67, 5, 5, 1232, 3.2f, 0), // D2 → D2 心眼（等級 80）
                new PlannedStatus(53.29, 1, 1, 1856, 6.6f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(53.29, 2, 0, 1921, 30.0f, 0), // H1 → MT 中間學派
                new PlannedStatus(53.29, 2, 1, 1921, 30.0f, 0, 4245), // H1 → ST 中間學派
                new PlannedStatus(53.29, 2, 2, 1921, 30.0f, 0, 4258), // H1 → H1 中間學派
                new PlannedStatus(53.29, 2, 3, 1921, 30.0f, 0, 4133), // H1 → H2 中間學派
                new PlannedStatus(53.29, 2, 4, 1921, 30.0f, 0, 4235), // H1 → D1 中間學派
                new PlannedStatus(53.29, 2, 5, 1921, 30.0f, 0), // H1 → D2 中間學派
                new PlannedStatus(53.29, 2, 6, 1921, 30.0f, 0, 4176), // H1 → D3 中間學派
                new PlannedStatus(53.29, 2, 7, 1921, 30.0f, 0), // H1 → D4 中間學派
                new PlannedStatus(54.10, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(54.10, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(54.10, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(54.10, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(54.10, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(54.10, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(54.10, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(54.10, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(54.76, 1, -1, 1193, 10.0f, 0, 0, 6, -1.88), // ST → 首領 雪仇
                new PlannedStatus(54.90, 1, -1, 1193, 10.0f, 0, 0, 6, -1.74), // ST → 首領 雪仇
                new PlannedStatus(56.02, 2, 0, 1921, 30.0f, 0, 4322, 6, -0.62), // H1 → MT 中間學派
                new PlannedStatus(56.02, 2, 1, 1921, 30.0f, 0, 4276, 6, -0.62), // H1 → ST 中間學派
                new PlannedStatus(56.02, 2, 2, 1921, 30.0f, 0, 6566, 6, -0.62), // H1 → H1 中間學派
                new PlannedStatus(56.02, 2, 3, 1921, 30.0f, 0, 4236, 6, -0.62), // H1 → H2 中間學派
                new PlannedStatus(56.02, 2, 4, 1921, 30.0f, 0, 4086, 6, -0.62), // H1 → D1 中間學派
                new PlannedStatus(56.02, 2, 5, 1921, 30.0f, 0, 4175, 6, -0.62), // H1 → D2 中間學派
                new PlannedStatus(56.02, 2, 6, 1921, 30.0f, 0, 6542, 6, -0.62), // H1 → D3 中間學派
                new PlannedStatus(56.02, 2, 7, 1921, 30.0f, 0, 4133, 6, -0.62), // H1 → D4 中間學派
                new PlannedStatus(56.59, 3, 1, 297, 30.0f, 0, 6353, 6, -0.04), // H2 → ST 鼓舞
                new PlannedStatus(57.08, 3, 0, 299, 5.0f, 0, 0, 6, 0.44), // H2 → MT 野戰治療陣
                new PlannedStatus(57.08, 3, 1, 299, 5.0f, 0, 0, 6, 0.44), // H2 → ST 野戰治療陣
                new PlannedStatus(57.08, 3, 2, 299, 5.0f, 0, 0, 6, 0.44), // H2 → H1 野戰治療陣
                new PlannedStatus(57.08, 3, 3, 299, 5.0f, 0, 0, 6, 0.44), // H2 → H2 野戰治療陣
                new PlannedStatus(57.08, 3, 4, 299, 5.0f, 0, 0, 6, 0.44), // H2 → D1 野戰治療陣
                new PlannedStatus(57.08, 3, 5, 299, 5.0f, 0, 0, 6, 0.44), // H2 → D2 野戰治療陣
                new PlannedStatus(57.08, 3, 6, 299, 5.0f, 0, 0, 6, 0.44), // H2 → D3 野戰治療陣
                new PlannedStatus(57.08, 3, 7, 299, 5.0f, 0, 0, 6, 0.44), // H2 → D4 野戰治療陣
                new PlannedStatus(61.59, 3, 0, 297, 30.0f, 0, 3550), // H2 → MT 鼓舞
                new PlannedStatus(61.59, 3, 1, 297, 30.0f, 0, 5549), // H2 → ST 鼓舞
                new PlannedStatus(61.59, 3, 2, 297, 30.0f, 0, 3463), // H2 → H1 鼓舞
                new PlannedStatus(61.59, 3, 3, 297, 30.0f, 0, 3568), // H2 → H2 鼓舞
                new PlannedStatus(61.59, 3, 4, 297, 30.0f, 0, 5750), // H2 → D1 鼓舞
                new PlannedStatus(61.59, 3, 5, 297, 30.0f, 0, 3617), // H2 → D2 鼓舞
                new PlannedStatus(61.59, 3, 6, 297, 30.0f, 0, 5823), // H2 → D3 鼓舞
                new PlannedStatus(61.59, 3, 7, 297, 30.0f, 0, 3605), // H2 → D4 鼓舞
                new PlannedStatus(69.38, 5, 5, 1232, 1.5f, 0, 0, 7, -0.62), // D2 → D2 心眼（等級 80）
                new PlannedStatus(74.77, 3, 3, 299, 3.3f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(74.77, 3, 0, 299, 3.3f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(74.77, 3, 1, 299, 3.3f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(74.77, 3, 2, 299, 3.3f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(74.77, 3, 4, 299, 3.3f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(74.77, 3, 5, 299, 3.3f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(74.77, 3, 6, 299, 3.3f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(74.77, 3, 7, 299, 3.3f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(76.65, 3, 0, 297, 30.0f, 0, 3630), // H2 → MT 鼓舞
                new PlannedStatus(76.65, 3, 1, 297, 30.0f, 0), // H2 → ST 鼓舞
                new PlannedStatus(76.65, 3, 2, 297, 30.0f, 0, 3560), // H2 → H1 鼓舞
                new PlannedStatus(76.65, 3, 3, 297, 30.0f, 0, 3498), // H2 → H2 鼓舞
                new PlannedStatus(76.65, 3, 4, 297, 30.0f, 0, 3570), // H2 → D1 鼓舞
                new PlannedStatus(76.65, 3, 5, 297, 30.0f, 0, 5867), // H2 → D2 鼓舞
                new PlannedStatus(76.65, 3, 6, 297, 30.0f, 0, 3558), // H2 → D3 鼓舞
                new PlannedStatus(76.65, 3, 7, 297, 30.0f, 0, 3512), // H2 → D4 鼓舞
                new PlannedStatus(77.80, 6, 0, 1826, 16.3f, 0), // D3 → MT 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 1, 1826, 16.4f, 0), // D3 → ST 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 2, 1826, 15.8f, 0), // D3 → H1 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 3, 1826, 15.6f, 0), // D3 → H2 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 4, 1826, 16.2f, 0), // D3 → D1 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 5, 1826, 15.9f, 0), // D3 → D2 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 6, 1826, 15.5f, 0), // D3 → D3 防守之桑巴（等級 80）
                new PlannedStatus(77.80, 6, 7, 1826, 16.0f, 0), // D3 → D4 防守之桑巴（等級 80）
                new PlannedStatus(78.12, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(78.12, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(78.12, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(78.12, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(78.12, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(78.12, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(78.12, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(78.12, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(78.30, 1, 0, 1362, 30.0f, 0, 4663), // ST → MT 聖光幕簾
                new PlannedStatus(78.30, 1, 1, 1362, 30.0f, 0), // ST → ST 聖光幕簾
                new PlannedStatus(78.30, 1, 2, 1362, 30.0f, 0, 4663), // ST → H1 聖光幕簾
                new PlannedStatus(78.30, 1, 3, 1362, 30.0f, 0, 4663), // ST → H2 聖光幕簾
                new PlannedStatus(78.30, 1, 4, 1362, 30.0f, 0, 4663), // ST → D1 聖光幕簾
                new PlannedStatus(78.30, 1, 5, 1362, 30.0f, 0, 4663), // ST → D2 聖光幕簾
                new PlannedStatus(78.30, 1, 6, 1362, 30.0f, 0, 4663), // ST → D3 聖光幕簾
                new PlannedStatus(78.30, 1, 7, 1362, 30.0f, 0, 4663), // ST → D4 聖光幕簾
                new PlannedStatus(79.68, 1, 1, 74, 15.0f, 0), // ST → ST 預警（等級 80）
                new PlannedStatus(80.88, 1, 1, 1856, 6.6f, 0), // ST → ST 盾陣（等級 80）
                new PlannedStatus(81.11, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(81.11, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(81.11, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(81.11, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(81.11, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(81.11, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(81.11, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(81.11, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(84.09, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(84.09, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(84.09, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(84.09, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(84.09, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(84.09, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(84.09, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(84.09, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(84.71, 4, -1, 1195, 10.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(85.25, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(85.38, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(86.85, 3, 0, 297, 30.0f, 0, 3617), // H2 → MT 鼓舞
                new PlannedStatus(86.85, 3, 1, 297, 30.0f, 0, 4901), // H2 → ST 鼓舞
                new PlannedStatus(86.85, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(86.85, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(86.85, 3, 4, 297, 30.0f, 0), // H2 → D1 鼓舞
                new PlannedStatus(86.85, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(86.85, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
                new PlannedStatus(86.85, 3, 7, 297, 30.0f, 0), // H2 → D4 鼓舞
                new PlannedStatus(87.08, 3, 0, 299, 5.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(87.08, 3, 1, 299, 5.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(87.08, 3, 2, 299, 5.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(87.08, 3, 3, 299, 5.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(87.08, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(87.08, 3, 5, 299, 5.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(87.08, 3, 6, 299, 5.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(87.08, 3, 7, 299, 5.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(87.21, 0, 1, 1858, 6.0f, 0, 0, 8, -1.96), // MT → ST 原初的勇猛（對象）
                new PlannedStatus(88.50, 7, -1, 1203, 10.0f, 0, 0, 8, -0.67), // D4 → 首領 昏亂
                new PlannedStatus(89.57, 5, 5, 1232, 3.5f, 0, 0, 8, 0.40), // D2 → D2 心眼（等級 80）
                new PlannedStatus(91.53, 2, 0, 849, 5.3f, 0, 0, 9, -0.22), // H1 → MT 命運之輪
                new PlannedStatus(91.53, 2, 1, 849, 5.3f, 0, 0, 9, -0.22), // H1 → ST 命運之輪
                new PlannedStatus(91.53, 2, 2, 849, 5.3f, 0, 0, 9, -0.22), // H1 → H1 命運之輪
                new PlannedStatus(91.53, 2, 3, 849, 5.3f, 0, 0, 9, -0.22), // H1 → H2 命運之輪
                new PlannedStatus(91.53, 2, 4, 849, 5.3f, 0, 0, 9, -0.22), // H1 → D1 命運之輪
                new PlannedStatus(91.53, 2, 5, 849, 5.3f, 0, 0, 9, -0.22), // H1 → D2 命運之輪
                new PlannedStatus(91.53, 2, 6, 849, 5.3f, 0, 0, 9, -0.22), // H1 → D3 命運之輪
                new PlannedStatus(91.53, 2, 7, 849, 5.3f, 0, 0, 9, -0.22), // H1 → D4 命運之輪
                new PlannedStatus(91.84, 3, 0, 297, 30.0f, 0, 0, 9, 0.09), // H2 → MT 鼓舞
                new PlannedStatus(91.84, 3, 1, 297, 30.0f, 0, 0, 9, 0.09), // H2 → ST 鼓舞
                new PlannedStatus(91.84, 3, 2, 297, 30.0f, 0, 0, 9, 0.09), // H2 → H1 鼓舞
                new PlannedStatus(91.84, 3, 3, 297, 30.0f, 0, 0, 9, 0.09), // H2 → H2 鼓舞
                new PlannedStatus(91.84, 3, 4, 297, 30.0f, 0, 0, 9, 0.09), // H2 → D1 鼓舞
                new PlannedStatus(91.84, 3, 5, 297, 30.0f, 0, 0, 9, 0.09), // H2 → D2 鼓舞
                new PlannedStatus(91.84, 3, 6, 297, 30.0f, 0, 4907, 9, 0.09), // H2 → D3 鼓舞
                new PlannedStatus(91.84, 3, 7, 297, 30.0f, 0, 2963, 9, 0.09), // H2 → D4 鼓舞
                new PlannedStatus(94.34, 3, 0, 297, 30.0f, 0, 3038), // H2 → MT 鼓舞
                new PlannedStatus(94.34, 3, 1, 297, 30.0f, 0, 4631), // H2 → ST 鼓舞
                new PlannedStatus(94.34, 3, 2, 297, 30.0f, 0, 2948), // H2 → H1 鼓舞
                new PlannedStatus(94.34, 3, 3, 297, 30.0f, 0, 4863), // H2 → H2 鼓舞
                new PlannedStatus(99.28, 4, 4, 488, 20.0f, 0), // D1 → D1 殘影
                new PlannedStatus(104.94, 3, 0, 299, 3.2f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(104.94, 3, 1, 299, 3.2f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(104.94, 3, 2, 299, 3.2f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(104.94, 3, 3, 299, 3.2f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(104.94, 3, 4, 299, 3.2f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(104.94, 3, 5, 299, 3.2f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(104.94, 3, 6, 299, 3.2f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(104.94, 3, 7, 299, 3.2f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(105.02, 5, -1, 1195, 10.0f, 0), // D2 → 首領 牽制
                new PlannedStatus(108.10, 3, 0, 299, 3.0f, 0, 0, 10, -0.80), // H2 → MT 野戰治療陣
                new PlannedStatus(108.10, 3, 1, 299, 3.0f, 0, 0, 10, -0.80), // H2 → ST 野戰治療陣
                new PlannedStatus(108.10, 3, 2, 299, 3.0f, 0, 0, 10, -0.80), // H2 → H1 野戰治療陣
                new PlannedStatus(108.10, 3, 3, 299, 3.0f, 0, 0, 10, -0.80), // H2 → H2 野戰治療陣
                new PlannedStatus(108.10, 3, 4, 299, 3.0f, 0, 0, 10, -0.80), // H2 → D1 野戰治療陣
                new PlannedStatus(108.10, 3, 5, 299, 3.0f, 0, 0, 10, -0.80), // H2 → D2 野戰治療陣
                new PlannedStatus(108.10, 3, 6, 299, 3.0f, 0, 0, 10, -0.80), // H2 → D3 野戰治療陣
                new PlannedStatus(108.10, 3, 7, 299, 3.0f, 0, 0, 10, -0.80), // H2 → D4 野戰治療陣
                new PlannedStatus(108.54, 5, 5, 1232, 1.2f, 0, 0, 10, -0.36), // D2 → D2 心眼（等級 80）
                new PlannedStatus(109.17, 1, 1, 1856, 6.6f, 0, 0, 10, 0.27), // ST → ST 盾陣（等級 80）
                new PlannedStatus(111.08, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(111.08, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(111.08, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(111.08, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(111.08, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(111.08, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(111.08, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(111.08, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(113.67, 3, 0, 297, 30.0f, 0, 2952, 11, -1.42), // H2 → MT 鼓舞
                new PlannedStatus(113.67, 3, 1, 297, 30.0f, 0, 0, 11, -1.42), // H2 → ST 鼓舞
                new PlannedStatus(113.67, 3, 2, 297, 30.0f, 0, 0, 11, -1.42), // H2 → H1 鼓舞
                new PlannedStatus(113.67, 3, 3, 297, 30.0f, 0, 0, 11, -1.42), // H2 → H2 鼓舞
                new PlannedStatus(113.67, 3, 4, 297, 30.0f, 0, 0, 11, -1.42), // H2 → D1 鼓舞
                new PlannedStatus(113.67, 3, 5, 297, 30.0f, 0, 0, 11, -1.42), // H2 → D2 鼓舞
                new PlannedStatus(113.67, 3, 6, 297, 30.0f, 0, 0, 11, -1.42), // H2 → D3 鼓舞
                new PlannedStatus(113.67, 3, 7, 297, 30.0f, 0, 0, 11, -1.42), // H2 → D4 鼓舞
                new PlannedStatus(114.11, 3, 0, 299, 3.0f, 0, 0, 11, -0.98), // H2 → MT 野戰治療陣
                new PlannedStatus(114.11, 3, 1, 299, 5.0f, 0, 0, 11, -0.98), // H2 → ST 野戰治療陣
                new PlannedStatus(114.11, 3, 2, 299, 3.0f, 0, 0, 11, -0.98), // H2 → H1 野戰治療陣
                new PlannedStatus(114.11, 3, 3, 299, 3.0f, 0, 0, 11, -0.98), // H2 → H2 野戰治療陣
                new PlannedStatus(114.11, 3, 5, 299, 3.0f, 0, 0, 11, -0.98), // H2 → D2 野戰治療陣
                new PlannedStatus(114.11, 3, 6, 299, 3.0f, 0, 0, 11, -0.98), // H2 → D3 野戰治療陣
                new PlannedStatus(114.11, 3, 7, 299, 3.0f, 0, 0, 11, -0.98), // H2 → D4 野戰治療陣
                new PlannedStatus(117.10, 3, 0, 299, 4.5f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(117.10, 3, 2, 299, 4.5f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(117.10, 3, 3, 299, 4.5f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(117.10, 3, 5, 299, 4.5f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(117.10, 3, 6, 299, 4.5f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(117.10, 3, 7, 299, 4.5f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(120.98, 3, 0, 297, 30.0f, 0), // H2 → MT 鼓舞
                new PlannedStatus(120.98, 3, 1, 297, 30.0f, 0), // H2 → ST 鼓舞
                new PlannedStatus(120.98, 3, 2, 297, 30.0f, 0), // H2 → H1 鼓舞
                new PlannedStatus(120.98, 3, 4, 297, 30.0f, 0), // H2 → D1 鼓舞
                new PlannedStatus(120.98, 3, 5, 297, 30.0f, 0), // H2 → D2 鼓舞
                new PlannedStatus(120.98, 3, 6, 297, 30.0f, 0), // H2 → D3 鼓舞
            },
            new PlannedCast[]
            {
                new PlannedCast(5.82, 1, 7382, 0), // ST 干預
                new PlannedCast(10.89, 0, 7535, -1), // MT 雪仇
                new PlannedCast(11.25, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(12.50, 5, 7549, -1), // D2 牽制
                new PlannedCast(17.62, 2, 3613, -1), // H1 技能 3613（Collective Unconscious）
                new PlannedCast(17.62, 5, 7498, 5), // D2 心眼
                new PlannedCast(17.97, 0, 3551, 0), // MT 原初的直覺
                new PlannedCast(19.80, 0, 16465, -1), // MT 技能 16465（Inner Chaos）
                new PlannedCast(21.18, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(22.29, 0, 16465, -1), // MT 技能 16465（Inner Chaos）
                new PlannedCast(23.63, 0, 7388, -1), // MT 擺脫
                new PlannedCast(28.49, 7, 157, 7), // D4 魔罩
                new PlannedCast(29.78, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(35.52, 0, 43, -1), // MT 死鬥
                new PlannedCast(37.31, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(38.42, 2, 16559, 2), // H1 中間學派
                new PlannedCast(40.20, 2, 3610, 0), // H1 技能 3610（Benefic II）
                new PlannedCast(40.96, 2, 3614, 0), // H1 技能 3614（Essential Dignity）
                new PlannedCast(41.80, 6, 16015, -1), // D3 技能 16015（Curing Waltz）
                new PlannedCast(43.32, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(43.72, 0, 3552, 0), // MT 技能 3552（Equilibrium）
                new PlannedCast(43.85, 2, 16553, -1), // H1 技能 16553（Celestial Opposition）
                new PlannedCast(44.08, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(45.55, 0, 16464, 1), // MT 技能 16464（Nascent Flash）
                new PlannedCast(45.81, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(48.40, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(49.07, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(50.85, 0, 44, 0), // MT 復仇
                new PlannedCast(50.89, 3, 3583, -1), // H2 技能 3583（Indomitability）
                new PlannedCast(52.67, 5, 7498, 5), // D2 心眼
                new PlannedCast(53.29, 1, 3542, 1), // ST 盾陣
                new PlannedCast(53.29, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(54.14, 1, 7535, -1), // ST 雪仇
                new PlannedCast(55.61, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(55.70, 6, 7541, 6), // D3 內丹
                new PlannedCast(56.02, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
                new PlannedCast(56.59, 3, 185, 1), // H2 技能 185（Adloquium）
                new PlannedCast(59.18, 3, 189, 0), // H2 技能 189（Lustrate）
                new PlannedCast(61.59, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(69.38, 5, 7498, 5), // D2 心眼
                new PlannedCast(74.15, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(76.65, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(77.80, 6, 16012, -1), // D3 技能 16012（Shield Samba）
                new PlannedCast(78.21, 2, 3600, -1), // H1 技能 3600（Helios）
                new PlannedCast(78.30, 1, 3540, -1), // ST 聖光幕簾
                new PlannedCast(79.14, 1, 17, 1), // ST 預警
                new PlannedCast(80.88, 1, 3542, 1), // ST 盾陣
                new PlannedCast(83.20, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(83.73, 3, 3583, -1), // H2 技能 3583（Indomitability）
                new PlannedCast(83.91, 0, 40, 0), // MT 技能 40（Thrill of Battle）
                new PlannedCast(84.18, 4, 7549, -1), // D1 牽制
                new PlannedCast(84.62, 0, 7535, -1), // MT 雪仇
                new PlannedCast(86.58, 0, 16464, 1), // MT 技能 16464（Nascent Flash）
                new PlannedCast(86.85, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(87.88, 7, 7560, -1), // D4 昏亂
                new PlannedCast(89.57, 5, 7498, 5), // D2 心眼
                new PlannedCast(90.68, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(91.53, 2, 3613, -1), // H1 技能 3613（Collective Unconscious）
                new PlannedCast(91.84, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(93.27, 0, 16465, -1), // MT 技能 16465（Inner Chaos）
                new PlannedCast(94.34, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(98.30, 0, 16465, -1), // MT 技能 16465（Inner Chaos）
                new PlannedCast(98.88, 4, 2241, 4), // D1 殘影
                new PlannedCast(99.55, 4, 7542, 4), // D1 技能 7542（Bloodbath）
                new PlannedCast(104.31, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(104.49, 5, 7549, -1), // D2 牽制
                new PlannedCast(105.96, 0, 42, -1), // MT 技能 42（Storm's Path）
                new PlannedCast(108.54, 5, 7498, 5), // D2 心眼
                new PlannedCast(109.17, 1, 3542, 1), // ST 盾陣
                new PlannedCast(111.75, 4, 7541, 4), // D1 內丹
                new PlannedCast(113.67, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(120.98, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(121.56, 2, 3601, -1), // H1 技能 3601（Aspected Helios）
            },
            new PlannedHeal[]
            {
                new PlannedHeal(2.97, 2, 0, 1616, true, 1000836),
                new PlannedHeal(2.97, 2, 6, 2088, true, 1000836),
                new PlannedHeal(2.97, 2, 7, 1956, true, 1000836),
                new PlannedHeal(3.01, 2, 2, 1305, true, 1000836),
                new PlannedHeal(3.10, 2, 3, 2063, true, 1000836),
                new PlannedHeal(3.19, 2, 4, 1296, true, 1000836),
                new PlannedHeal(3.19, 2, 5, 2118, true, 1000836),
                new PlannedHeal(3.24, 2, 1, 1312, true, 1000836),
                new PlannedHeal(5.95, 2, 0, 1482, true, 1000836),
                new PlannedHeal(5.95, 2, 6, 1291, true, 1000836),
                new PlannedHeal(5.95, 2, 7, 1225, true, 1000836),
                new PlannedHeal(6.00, 2, 2, 1234, true, 1000836),
                new PlannedHeal(6.08, 2, 3, 1231, true, 1000836),
                new PlannedHeal(6.17, 2, 4, 1330, true, 1000836),
                new PlannedHeal(6.17, 2, 5, 1351, true, 1000836),
                new PlannedHeal(6.22, 2, 1, 1278, true, 1000836),
                new PlannedHeal(11.87, 3, 0, 1263, true, 1001944),
                new PlannedHeal(11.87, 3, 1, 1245, true, 1001944),
                new PlannedHeal(11.87, 3, 2, 1253, true, 1001944),
                new PlannedHeal(11.87, 3, 3, 2060, true, 1001944),
                new PlannedHeal(11.87, 3, 4, 2041, true, 1001944),
                new PlannedHeal(11.87, 3, 5, 2009, true, 1001944),
                new PlannedHeal(11.87, 3, 6, 2041, true, 1001944),
                new PlannedHeal(11.87, 3, 7, 1317, true, 1001944),
                new PlannedHeal(12.05, 3, 0, 16960, true, 1001220),
                new PlannedHeal(12.10, 3, 0, 1266, true, 1001944),
                new PlannedHeal(12.10, 3, 1, 1291, true, 1001944),
                new PlannedHeal(12.10, 3, 2, 2081, true, 1001944),
                new PlannedHeal(12.10, 3, 3, 1291, true, 1001944),
                new PlannedHeal(12.10, 3, 4, 2060, true, 1001944),
                new PlannedHeal(12.10, 3, 5, 2060, true, 1001944),
                new PlannedHeal(12.10, 3, 6, 1315, true, 1001944),
                new PlannedHeal(12.10, 3, 7, 1311, true, 1001944),
                new PlannedHeal(13.48, 0, 0, 467, true, 1302),
                new PlannedHeal(13.66, -1, 0, 1711, false, 802, 1, 1.61),
                new PlannedHeal(15.08, 3, 0, 1297, true, 1001944),
                new PlannedHeal(15.08, 3, 1, 1310, true, 1001944),
                new PlannedHeal(15.08, 3, 2, 2054, true, 1001944),
                new PlannedHeal(15.08, 3, 3, 1306, true, 1001944),
                new PlannedHeal(15.08, 3, 4, 1263, true, 1001944),
                new PlannedHeal(15.08, 3, 5, 1253, true, 1001944),
                new PlannedHeal(15.08, 3, 6, 2118, true, 1001944),
                new PlannedHeal(15.08, 3, 7, 1279, true, 1001944),
                new PlannedHeal(16.46, 0, 0, 467, true, 1302),
                new PlannedHeal(17.53, -1, 0, 1672, false, 802),
                new PlannedHeal(18.02, 2, 2, 1223, true, 1000956),
                new PlannedHeal(18.11, 2, 3, 1287, true, 1000956),
                new PlannedHeal(18.11, 3, 0, 2021, true, 1001944),
                new PlannedHeal(18.11, 3, 1, 1278, true, 1001944),
                new PlannedHeal(18.11, 3, 2, 1303, true, 1001944),
                new PlannedHeal(18.11, 3, 3, 2060, true, 1001944),
                new PlannedHeal(18.11, 3, 4, 2125, true, 1001944),
                new PlannedHeal(18.11, 3, 5, 1278, true, 1001944),
                new PlannedHeal(18.11, 3, 6, 2118, true, 1001944),
                new PlannedHeal(18.11, 3, 7, 2020, true, 1001944),
                new PlannedHeal(18.19, 2, 4, 1227, true, 1000956),
                new PlannedHeal(18.19, 2, 5, 2044, true, 1000956),
                new PlannedHeal(18.24, 2, 1, 2124, true, 1000956),
                new PlannedHeal(19.44, 0, 0, 467, true, 1302),
                new PlannedHeal(20.56, 0, 0, 6578, false, 16465, 2, 0.09),
                new PlannedHeal(20.95, -1, 0, 1059, true, 1000315),
                new PlannedHeal(20.95, -1, 6, 1059, true, 1000315),
                new PlannedHeal(20.95, -1, 7, 1059, true, 1000315),
                new PlannedHeal(20.95, 2, 0, 1117, true, 1000956),
                new PlannedHeal(20.95, 2, 6, 1862, true, 1000956),
                new PlannedHeal(20.95, 2, 7, 1190, true, 1000956),
                new PlannedHeal(21.00, -1, 2, 1059, true, 1000315),
                new PlannedHeal(21.00, 2, 2, 1202, true, 1000956),
                new PlannedHeal(21.09, -1, 3, 1059, true, 1000315),
                new PlannedHeal(21.09, 2, 2, 4967, true, 1001891),
                new PlannedHeal(21.09, 2, 3, 1627, true, 1000956),
                new PlannedHeal(21.09, 3, 0, 1254, true, 1001944),
                new PlannedHeal(21.09, 3, 1, 2030, true, 1001944),
                new PlannedHeal(21.09, 3, 2, 1306, true, 1001944),
                new PlannedHeal(21.09, 3, 3, 1277, true, 1001944),
                new PlannedHeal(21.09, 3, 4, 1292, true, 1001944),
                new PlannedHeal(21.09, 3, 5, 1242, true, 1001944),
                new PlannedHeal(21.09, 3, 6, 1255, true, 1001944),
                new PlannedHeal(21.09, 3, 7, 1295, true, 1001944),
                new PlannedHeal(21.18, -1, 4, 1059, true, 1000315),
                new PlannedHeal(21.18, -1, 5, 1059, true, 1000315),
                new PlannedHeal(21.18, 2, 4, 2323, true, 1000956),
                new PlannedHeal(21.18, 2, 5, 1141, true, 1000956),
                new PlannedHeal(21.22, -1, 1, 1060, true, 1000315),
                new PlannedHeal(21.22, 2, 1, 1158, true, 1000956),
                new PlannedHeal(21.22, 2, 7, 4968, true, 1001891),
                new PlannedHeal(21.36, 2, 0, 5221, true, 1001891),
                new PlannedHeal(21.49, 2, 4, 4940, true, 1001891),
                new PlannedHeal(21.62, 2, 1, 8039, true, 1001891),
                new PlannedHeal(21.76, 2, 6, 5015, true, 1001891),
                new PlannedHeal(21.89, 2, 5, 5102, true, 1001891),
                new PlannedHeal(21.94, -1, 0, 1703, false, 802, 2, 1.47),
                new PlannedHeal(22.02, 2, 3, 5230, true, 1001891),
                new PlannedHeal(22.29, 3, 3, 2612, false, 186, 2, 1.83),
                new PlannedHeal(22.43, 3, 4, 2550, false, 186, 2, 1.96),
                new PlannedHeal(22.47, 0, 0, 467, true, 1302),
                new PlannedHeal(22.47, 6, 6, 321, true, 1302),
                new PlannedHeal(22.47, 7, 7, 292, true, 1302),
                new PlannedHeal(22.52, 2, 2, 294, true, 1302),
                new PlannedHeal(22.56, 3, 6, 2511, false, 186, 2, 2.09),
                new PlannedHeal(22.70, 3, 1, 2601, false, 186, 2, 2.23),
                new PlannedHeal(22.70, 5, 5, 215, true, 1302),
                new PlannedHeal(22.83, 3, 7, 2547, false, 186),
                new PlannedHeal(22.96, 3, 5, 2617, false, 186),
                new PlannedHeal(23.05, 0, 0, 6602, false, 16465),
                new PlannedHeal(23.09, 3, 2, 2540, false, 186),
                new PlannedHeal(23.23, 3, 0, 2641, false, 186),
                new PlannedHeal(23.94, -1, 0, 1059, true, 1000315),
                new PlannedHeal(23.94, -1, 6, 1059, true, 1000315),
                new PlannedHeal(23.94, -1, 7, 1059, true, 1000315),
                new PlannedHeal(23.94, 0, 0, 1207, true, 1002108),
                new PlannedHeal(23.94, 0, 6, 1207, true, 1002108),
                new PlannedHeal(23.94, 0, 7, 1207, true, 1002108),
                new PlannedHeal(23.94, 2, 0, 963, true, 1000956),
                new PlannedHeal(23.94, 2, 6, 1290, true, 1000956),
                new PlannedHeal(23.94, 2, 7, 1282, true, 1000956),
                new PlannedHeal(24.03, -1, 2, 1059, true, 1000315),
                new PlannedHeal(24.03, 0, 2, 1207, true, 1002108),
                new PlannedHeal(24.03, 2, 2, 1264, true, 1000956),
                new PlannedHeal(24.08, -1, 3, 1059, true, 1000315),
                new PlannedHeal(24.08, 0, 3, 1207, true, 1002108),
                new PlannedHeal(24.08, 2, 3, 1327, true, 1000956),
                new PlannedHeal(24.08, 3, 0, 1245, true, 1001944),
                new PlannedHeal(24.08, 3, 1, 1275, true, 1001944),
                new PlannedHeal(24.08, 3, 2, 1295, true, 1001944),
                new PlannedHeal(24.08, 3, 3, 1273, true, 1001944),
                new PlannedHeal(24.08, 3, 4, 2049, true, 1001944),
                new PlannedHeal(24.08, 3, 5, 1268, true, 1001944),
                new PlannedHeal(24.08, 3, 6, 1294, true, 1001944),
                new PlannedHeal(24.08, 3, 7, 1246, true, 1001944),
                new PlannedHeal(24.16, -1, 4, 1059, true, 1000315),
                new PlannedHeal(24.16, -1, 5, 1059, true, 1000315),
                new PlannedHeal(24.16, 0, 4, 1207, true, 1002108),
                new PlannedHeal(24.16, 0, 5, 1207, true, 1002108),
                new PlannedHeal(24.16, 2, 4, 1004, true, 1000956),
                new PlannedHeal(24.16, 2, 5, 2124, true, 1000956),
                new PlannedHeal(24.25, -1, 1, 1059, true, 1000315),
                new PlannedHeal(24.25, 0, 1, 1207, true, 1002108),
                new PlannedHeal(24.25, 2, 1, 1950, true, 1000956),
                new PlannedHeal(24.43, 0, 0, 3028, false, 7388),
                new PlannedHeal(24.56, 0, 4, 3132, false, 7388),
                new PlannedHeal(24.70, 0, 7, 3208, false, 7388),
                new PlannedHeal(24.83, 0, 6, 3094, false, 7388),
                new PlannedHeal(24.97, 0, 5, 3154, false, 7388),
                new PlannedHeal(25.10, 0, 3, 3029, false, 7388),
                new PlannedHeal(25.23, 0, 1, 3060, false, 7388),
                new PlannedHeal(25.37, 0, 2, 5075, false, 7388),
                new PlannedHeal(26.62, -1, 6, 4567, false, 16547),
                new PlannedHeal(26.75, -1, 4, 2918, false, 16547),
                new PlannedHeal(26.88, -1, 7, 4565, false, 16547),
                new PlannedHeal(26.97, -1, 0, 1059, true, 1000315),
                new PlannedHeal(26.97, -1, 6, 1059, true, 1000315),
                new PlannedHeal(26.97, -1, 7, 1059, true, 1000315),
                new PlannedHeal(26.97, 0, 0, 1207, true, 1002108),
                new PlannedHeal(26.97, 0, 6, 1207, true, 1002108),
                new PlannedHeal(26.97, 0, 7, 1207, true, 1002108),
                new PlannedHeal(26.97, 2, 0, 1210, true, 1000956),
                new PlannedHeal(26.97, 2, 0, 2936, true, 1003891),
                new PlannedHeal(26.97, 2, 6, 981, true, 1000956),
                new PlannedHeal(26.97, 2, 7, 1607, true, 1000956),
                new PlannedHeal(27.02, -1, 2, 1059, true, 1000315),
                new PlannedHeal(27.02, -1, 5, 2820, false, 16547),
                new PlannedHeal(27.02, 0, 2, 1207, true, 1002108),
                new PlannedHeal(27.02, 2, 2, 1371, true, 1000956),
                new PlannedHeal(27.11, -1, 3, 1059, true, 1000315),
                new PlannedHeal(27.11, 0, 3, 1207, true, 1002108),
                new PlannedHeal(27.11, 2, 3, 906, true, 1000956),
                new PlannedHeal(27.15, -1, 0, 2861, false, 16547),
                new PlannedHeal(27.20, -1, 4, 1059, true, 1000315),
                new PlannedHeal(27.20, -1, 5, 1059, true, 1000315),
                new PlannedHeal(27.20, 0, 4, 1207, true, 1002108),
                new PlannedHeal(27.20, 0, 5, 1207, true, 1002108),
                new PlannedHeal(27.20, 2, 4, 993, true, 1000956),
                new PlannedHeal(27.20, 2, 5, 2218, true, 1000956),
                new PlannedHeal(27.24, -1, 1, 1059, true, 1000315),
                new PlannedHeal(27.24, 0, 1, 1207, true, 1002108),
                new PlannedHeal(27.24, 2, 1, 1587, true, 1000956),
                new PlannedHeal(27.42, -1, 3, 4592, false, 16547),
                new PlannedHeal(27.55, -1, 2, 2856, false, 16547),
                new PlannedHeal(29.96, -1, 0, 1059, true, 1000315),
                new PlannedHeal(29.96, -1, 6, 1059, true, 1000315),
                new PlannedHeal(29.96, -1, 7, 1059, true, 1000315),
                new PlannedHeal(29.96, 0, 0, 1207, true, 1002108),
                new PlannedHeal(29.96, 0, 6, 1207, true, 1002108),
                new PlannedHeal(29.96, 0, 7, 1207, true, 1002108),
                new PlannedHeal(29.96, 2, 0, 3125, true, 1000956),
                new PlannedHeal(29.96, 2, 0, 2936, true, 1003891),
                new PlannedHeal(29.96, 2, 6, 964, true, 1000956),
                new PlannedHeal(29.96, 2, 7, 1708, true, 1000956),
                new PlannedHeal(30.00, -1, 2, 1059, true, 1000315),
                new PlannedHeal(30.00, 0, 2, 1207, true, 1002108),
                new PlannedHeal(30.00, 2, 2, 1031, true, 1000956),
                new PlannedHeal(30.09, -1, 3, 1059, true, 1000315),
                new PlannedHeal(30.09, 0, 3, 1207, true, 1002108),
                new PlannedHeal(30.09, 2, 3, 1590, true, 1000956),
                new PlannedHeal(30.18, -1, 4, 1059, true, 1000315),
                new PlannedHeal(30.18, -1, 5, 1059, true, 1000315),
                new PlannedHeal(30.18, 0, 4, 1207, true, 1002108),
                new PlannedHeal(30.18, 0, 5, 1207, true, 1002108),
                new PlannedHeal(30.18, 2, 4, 1531, true, 1000956),
                new PlannedHeal(30.18, 2, 5, 1010, true, 1000956),
                new PlannedHeal(30.22, -1, 1, 1059, true, 1000315),
                new PlannedHeal(30.22, 0, 1, 1207, true, 1002108),
                new PlannedHeal(30.22, 2, 1, 1541, true, 1000956),
                new PlannedHeal(31.30, 0, 0, 2646, false, 42),
                new PlannedHeal(31.47, 0, 0, 467, true, 1302),
                new PlannedHeal(32.05, -1, 0, 1731, false, 16548),
                new PlannedHeal(32.94, -1, 0, 1260, true, 1000315),
                new PlannedHeal(32.94, -1, 6, 1569, true, 1000315),
                new PlannedHeal(32.94, -1, 7, 1963, true, 1000315),
                new PlannedHeal(32.94, 0, 0, 1435, true, 1002108),
                new PlannedHeal(32.94, 0, 6, 1788, true, 1002108),
                new PlannedHeal(32.94, 0, 7, 2237, true, 1002108),
                new PlannedHeal(32.94, 2, 0, 3490, true, 1003891),
                new PlannedHeal(33.03, -1, 2, 939, true, 1000315),
                new PlannedHeal(33.03, 0, 2, 1069, true, 1002108),
                new PlannedHeal(33.07, -1, 3, 1111, true, 1000315),
                new PlannedHeal(33.07, 0, 3, 1266, true, 1002108),
                new PlannedHeal(33.16, -1, 4, 951, true, 1000315),
                new PlannedHeal(33.16, -1, 5, 1216, true, 1000315),
                new PlannedHeal(33.16, 0, 4, 1084, true, 1002108),
                new PlannedHeal(33.16, 0, 5, 1386, true, 1002108),
                new PlannedHeal(33.25, -1, 1, 1094, true, 1000315),
                new PlannedHeal(33.25, 0, 1, 1247, true, 1002108),
                new PlannedHeal(34.45, 0, 0, 467, true, 1302),
                new PlannedHeal(35.25, -1, 0, 1749, false, 16548, 3, -1.07),
                new PlannedHeal(35.97, -1, 0, 932, true, 1000315),
                new PlannedHeal(35.97, -1, 6, 1058, true, 1000315),
                new PlannedHeal(35.97, -1, 7, 912, true, 1000315),
                new PlannedHeal(35.97, 0, 0, 1061, true, 1002108),
                new PlannedHeal(35.97, 0, 6, 1206, true, 1002108),
                new PlannedHeal(35.97, 0, 7, 1040, true, 1002108),
                new PlannedHeal(35.97, 2, 0, 2581, true, 1003891),
                new PlannedHeal(36.02, -1, 2, 930, true, 1000315),
                new PlannedHeal(36.02, 0, 2, 1059, true, 1002108),
                new PlannedHeal(36.10, -1, 3, 907, true, 1000315),
                new PlannedHeal(36.10, 0, 3, 1034, true, 1002108),
                new PlannedHeal(36.20, -1, 4, 903, true, 1000315),
                new PlannedHeal(36.20, -1, 5, 919, true, 1000315),
                new PlannedHeal(36.20, 0, 4, 1028, true, 1002108),
                new PlannedHeal(36.20, 0, 5, 1048, true, 1002108),
                new PlannedHeal(36.24, -1, 1, 923, true, 1000315),
                new PlannedHeal(36.24, 0, 1, 1051, true, 1002108),
                new PlannedHeal(37.44, 0, 0, 467, true, 1302),
                new PlannedHeal(37.75, 1, 1, 466, true, 1302),
                new PlannedHeal(38.82, 0, 0, 2669, false, 42, 4, 0.49),
                new PlannedHeal(38.95, -1, 0, 1740, false, 16548, 4, 0.62),
                new PlannedHeal(38.95, -1, 0, 237, true, 1000315),
                new PlannedHeal(38.95, -1, 6, 897, true, 1000315),
                new PlannedHeal(38.95, -1, 7, 873, true, 1000315),
                new PlannedHeal(38.95, 2, 0, 656, true, 1003891),
                new PlannedHeal(39.00, -1, 2, 939, true, 1000315),
                new PlannedHeal(39.09, -1, 3, 888, true, 1000315),
                new PlannedHeal(39.18, -1, 4, 875, true, 1000315),
                new PlannedHeal(39.18, -1, 5, 910, true, 1000315),
                new PlannedHeal(39.22, -1, 1, 924, true, 1000315),
                new PlannedHeal(40.47, 0, 0, 467, true, 1302),
                new PlannedHeal(40.47, 6, 6, 321, true, 1302),
                new PlannedHeal(40.47, 7, 7, 292, true, 1302),
                new PlannedHeal(40.73, 1, 1, 466, true, 1302),
                new PlannedHeal(41.27, 2, 0, 11941, false, 3610, 4, 2.94),
                new PlannedHeal(41.27, 2, 0, 4776, true, 1000846),
                new PlannedHeal(41.58, 2, 0, 11568, false, 3614, 5, -1.96),
                new PlannedHeal(42.38, 6, 6, 2860, false, 16015, 5, -1.16),
                new PlannedHeal(42.47, -1, 7, 2749, false, 16548, 5, -1.07),
                new PlannedHeal(43.45, 0, 0, 467, true, 1302),
                new PlannedHeal(43.45, 6, 6, 321, true, 1302),
                new PlannedHeal(43.54, -1, 3, 4489, false, 16547, 5, 0.00),
                new PlannedHeal(43.67, -1, 2, 2836, false, 16547, 5, 0.13),
                new PlannedHeal(43.72, 1, 1, 466, true, 1302),
                new PlannedHeal(43.81, -1, 5, 4515, false, 16547, 5, 0.27),
                new PlannedHeal(43.94, -1, 6, 4510, false, 16547, 5, 0.40),
                new PlannedHeal(44.08, -1, 1, 2863, false, 16547, 5, 0.53),
                new PlannedHeal(44.21, -1, 7, 2936, false, 16547, 5, 0.67),
                new PlannedHeal(44.35, -1, 0, 2785, false, 16547, 5, 0.80),
                new PlannedHeal(44.35, 0, 0, 11485, false, 3552, 5, 0.80),
                new PlannedHeal(44.70, 3, 0, 1288, true, 1001944),
                new PlannedHeal(44.70, 3, 1, 1278, true, 1001944),
                new PlannedHeal(44.70, 3, 2, 1265, true, 1001944),
                new PlannedHeal(44.70, 3, 3, 1252, true, 1001944),
                new PlannedHeal(44.70, 3, 4, 1256, true, 1001944),
                new PlannedHeal(44.70, 3, 6, 1249, true, 1001944),
                new PlannedHeal(44.70, 3, 7, 1267, true, 1001944),
                new PlannedHeal(44.92, 2, 2, 2525, false, 16553, 5, 1.38),
                new PlannedHeal(45.01, 2, 2, 1222, true, 1001879),
                new PlannedHeal(45.06, 2, 3, 2474, false, 16553, 5, 1.52),
                new PlannedHeal(45.10, 2, 3, 1263, true, 1001879),
                new PlannedHeal(45.10, 3, 0, 1293, true, 1001944),
                new PlannedHeal(45.10, 3, 1, 1265, true, 1001944),
                new PlannedHeal(45.10, 3, 2, 1283, true, 1001944),
                new PlannedHeal(45.10, 3, 3, 1253, true, 1001944),
                new PlannedHeal(45.10, 3, 4, 1295, true, 1001944),
                new PlannedHeal(45.10, 3, 6, 1303, true, 1001944),
                new PlannedHeal(45.10, 3, 7, 1282, true, 1001944),
                new PlannedHeal(45.19, 2, 6, 2564, false, 16553, 5, 1.65),
                new PlannedHeal(45.32, 2, 4, 2498, false, 16553, 5, 1.78),
                new PlannedHeal(45.46, 2, 7, 2490, false, 16553, 5, 1.91),
                new PlannedHeal(45.59, 2, 1, 2494, false, 16553, 5, 2.05),
                new PlannedHeal(45.72, 2, 5, 2499, false, 16553, 5, 2.18),
                new PlannedHeal(46.48, 0, 0, 467, true, 1302),
                new PlannedHeal(46.48, 6, 6, 321, true, 1302),
                new PlannedHeal(46.48, 7, 7, 292, true, 1302),
                new PlannedHeal(46.53, 2, 2, 294, true, 1302),
                new PlannedHeal(46.62, 3, 3, 293, true, 1302),
                new PlannedHeal(46.66, 4, 4, 322, true, 1302),
                new PlannedHeal(46.66, 5, 5, 323, true, 1302),
                new PlannedHeal(46.75, 1, 1, 466, true, 1302),
                new PlannedHeal(46.88, 2, 2, 5456, false, 3601),
                new PlannedHeal(47.02, 2, 3, 3280, false, 3601),
                new PlannedHeal(47.15, 2, 4, 3350, false, 3601),
                new PlannedHeal(47.28, 2, 6, 3273, false, 3601),
                new PlannedHeal(47.42, 2, 1, 3309, false, 3601),
                new PlannedHeal(47.55, 2, 0, 3406, false, 3601),
                new PlannedHeal(47.68, 2, 7, 3429, false, 3601),
                new PlannedHeal(47.82, 2, 5, 3410, false, 3601),
                new PlannedHeal(47.95, 2, 7, 1310, true, 1001879),
                new PlannedHeal(47.95, 2, 7, 1728, true, 1000836),
                new PlannedHeal(47.95, 2, 0, 2620, true, 1000836),
                new PlannedHeal(47.95, 2, 6, 1327, true, 1001879),
                new PlannedHeal(47.95, 2, 6, 1751, true, 1000836),
                new PlannedHeal(47.99, 2, 2, 1666, true, 1001879),
                new PlannedHeal(47.99, 2, 2, 2199, true, 1000836),
                new PlannedHeal(48.08, 2, 3, 1309, true, 1001879),
                new PlannedHeal(48.08, 2, 3, 1726, true, 1000836),
                new PlannedHeal(48.08, 3, 0, 1283, true, 1001944),
                new PlannedHeal(48.08, 3, 1, 1252, true, 1001944),
                new PlannedHeal(48.08, 3, 2, 1310, true, 1001944),
                new PlannedHeal(48.08, 3, 3, 1278, true, 1001944),
                new PlannedHeal(48.08, 3, 4, 1285, true, 1001944),
                new PlannedHeal(48.08, 3, 5, 1251, true, 1001944),
                new PlannedHeal(48.08, 3, 6, 1287, true, 1001944),
                new PlannedHeal(48.08, 3, 7, 1254, true, 1001944),
                new PlannedHeal(48.17, 2, 4, 1269, true, 1001879),
                new PlannedHeal(48.17, 2, 4, 1674, true, 1000836),
                new PlannedHeal(48.17, 2, 5, 1720, true, 1001879),
                new PlannedHeal(48.17, 2, 5, 2270, true, 1000836),
                new PlannedHeal(48.22, 2, 1, 1615, true, 1001879),
                new PlannedHeal(48.22, 2, 1, 2130, true, 1000836),
                new PlannedHeal(49.02, 0, 0, 6202, false, 1001857),
                new PlannedHeal(49.02, 0, 1, 6202, true, 1001858),
                new PlannedHeal(49.47, 0, 0, 467, true, 1302),
                new PlannedHeal(49.47, 2, 2, 3280, false, 3601),
                new PlannedHeal(49.47, 6, 6, 321, true, 1302),
                new PlannedHeal(49.47, 7, 7, 292, true, 1302),
                new PlannedHeal(49.60, 2, 1, 5261, false, 3601),
                new PlannedHeal(49.69, 4, 4, 310, true, 1302),
                new PlannedHeal(49.73, 2, 3, 5349, false, 3601),
                new PlannedHeal(49.87, 2, 5, 3375, false, 3601),
                new PlannedHeal(50.00, 2, 0, 3316, false, 3601),
                new PlannedHeal(50.13, 2, 4, 3456, false, 3601),
                new PlannedHeal(50.18, 3, 3, 3292, false, 186),
                new PlannedHeal(50.27, 2, 6, 3370, false, 3601),
                new PlannedHeal(50.31, 3, 5, 5526, false, 186),
                new PlannedHeal(50.40, 2, 7, 5469, false, 3601),
                new PlannedHeal(50.44, 3, 1, 3409, false, 186),
                new PlannedHeal(50.58, 3, 2, 5485, false, 186),
                new PlannedHeal(50.67, 0, 0, 3676, false, 1001857),
                new PlannedHeal(50.67, 0, 1, 3676, true, 1001858),
                new PlannedHeal(50.71, 3, 0, 3302, false, 186),
                new PlannedHeal(50.85, 3, 6, 3394, false, 186),
                new PlannedHeal(50.98, 2, 0, 1707, true, 1000836),
                new PlannedHeal(50.98, 2, 6, 1633, true, 1001879),
                new PlannedHeal(50.98, 2, 6, 2154, true, 1000836),
                new PlannedHeal(50.98, 2, 7, 2034, true, 1001879),
                new PlannedHeal(50.98, 2, 7, 2683, true, 1000836),
                new PlannedHeal(50.98, 3, 7, 3355, false, 186),
                new PlannedHeal(51.02, 2, 2, 2081, true, 1001879),
                new PlannedHeal(51.02, 2, 2, 2746, true, 1000836),
                new PlannedHeal(51.11, 2, 3, 1670, true, 1001879),
                new PlannedHeal(51.11, 2, 3, 2204, true, 1000836),
                new PlannedHeal(51.11, 3, 0, 1310, true, 1001944),
                new PlannedHeal(51.11, 3, 1, 1276, true, 1001944),
                new PlannedHeal(51.11, 3, 2, 1308, true, 1001944),
                new PlannedHeal(51.11, 3, 3, 2055, true, 1001944),
                new PlannedHeal(51.11, 3, 4, 3466, false, 186),
                new PlannedHeal(51.11, 3, 4, 1290, true, 1001944),
                new PlannedHeal(51.11, 3, 5, 1310, true, 1001944),
                new PlannedHeal(51.11, 3, 6, 1286, true, 1001944),
                new PlannedHeal(51.11, 3, 7, 1299, true, 1001944),
                new PlannedHeal(51.20, 2, 4, 2004, true, 1001879),
                new PlannedHeal(51.20, 2, 4, 2643, true, 1000836),
                new PlannedHeal(51.20, 2, 5, 1686, true, 1001879),
                new PlannedHeal(51.20, 2, 5, 2225, true, 1000836),
                new PlannedHeal(51.25, 2, 1, 1596, true, 1001879),
                new PlannedHeal(51.25, 2, 1, 2105, true, 1000836),
                new PlannedHeal(52.18, 3, 1, 8438, false, 3583),
                new PlannedHeal(53.96, 2, 0, 1753, true, 1000836),
                new PlannedHeal(53.96, 2, 6, 1613, true, 1001879),
                new PlannedHeal(53.96, 2, 6, 2127, true, 1000836),
                new PlannedHeal(53.96, 2, 7, 1254, true, 1001879),
                new PlannedHeal(53.96, 2, 7, 1655, true, 1000836),
                new PlannedHeal(54.01, 2, 2, 1306, true, 1001879),
                new PlannedHeal(54.01, 2, 2, 1723, true, 1000836),
                new PlannedHeal(54.10, 2, 3, 1260, true, 1001879),
                new PlannedHeal(54.10, 2, 3, 1663, true, 1000836),
                new PlannedHeal(54.10, 3, 0, 2063, true, 1001944),
                new PlannedHeal(54.10, 3, 1, 2005, true, 1001944),
                new PlannedHeal(54.10, 3, 2, 2036, true, 1001944),
                new PlannedHeal(54.10, 3, 3, 2010, true, 1001944),
                new PlannedHeal(54.10, 3, 4, 1310, true, 1001944),
                new PlannedHeal(54.10, 3, 5, 1301, true, 1001944),
                new PlannedHeal(54.10, 3, 6, 1277, true, 1001944),
                new PlannedHeal(54.10, 3, 7, 1257, true, 1001944),
                new PlannedHeal(54.19, 2, 4, 1259, true, 1001879),
                new PlannedHeal(54.19, 2, 4, 1662, true, 1000836),
                new PlannedHeal(54.19, 2, 5, 1284, true, 1001879),
                new PlannedHeal(54.19, 2, 5, 1694, true, 1000836),
                new PlannedHeal(54.23, 2, 1, 1652, true, 1001879),
                new PlannedHeal(54.23, 2, 1, 2179, true, 1000836),
                new PlannedHeal(54.36, 2, 2, 3407, false, 3601),
                new PlannedHeal(54.50, 2, 5, 3262, false, 3601),
                new PlannedHeal(54.63, 2, 4, 3388, false, 3601),
                new PlannedHeal(54.76, 2, 6, 3341, false, 3601),
                new PlannedHeal(54.90, 2, 7, 3340, false, 3601),
                new PlannedHeal(55.03, 2, 0, 5297, false, 3601),
                new PlannedHeal(55.16, 2, 3, 3307, false, 3601),
                new PlannedHeal(55.30, 2, 1, 3396, false, 3601),
                new PlannedHeal(55.48, 0, 0, 467, true, 1302),
                new PlannedHeal(56.32, 6, 6, 4793, false, 7541, 6, -1.11),
                new PlannedHeal(56.95, 2, 0, 1681, true, 1000836),
                new PlannedHeal(56.95, 2, 6, 1280, true, 1001879),
                new PlannedHeal(56.95, 2, 6, 1688, true, 1000836),
                new PlannedHeal(56.95, 2, 7, 1649, true, 1001879),
                new PlannedHeal(56.95, 2, 7, 2175, true, 1000836),
                new PlannedHeal(56.99, 2, 2, 1251, true, 1001879),
                new PlannedHeal(56.99, 2, 2, 1651, true, 1000836),
                new PlannedHeal(57.08, 2, 2, 5253, false, 3601, 6, -0.35),
                new PlannedHeal(57.08, 2, 3, 1295, true, 1001879),
                new PlannedHeal(57.08, 2, 3, 1709, true, 1000836),
                new PlannedHeal(57.08, 3, 0, 2094, true, 1001944),
                new PlannedHeal(57.08, 3, 1, 2049, true, 1001944),
                new PlannedHeal(57.08, 3, 2, 1287, true, 1001944),
                new PlannedHeal(57.08, 3, 3, 1268, true, 1001944),
                new PlannedHeal(57.08, 3, 4, 1280, true, 1001944),
                new PlannedHeal(57.08, 3, 5, 1313, true, 1001944),
                new PlannedHeal(57.08, 3, 6, 1285, true, 1001944),
                new PlannedHeal(57.08, 3, 7, 1290, true, 1001944),
                new PlannedHeal(57.13, 0, 0, 2322, false, 42, 6, -0.31),
                new PlannedHeal(57.17, 2, 4, 1301, true, 1001879),
                new PlannedHeal(57.17, 2, 4, 1717, true, 1000836),
                new PlannedHeal(57.17, 2, 5, 1565, true, 1001879),
                new PlannedHeal(57.17, 2, 5, 2065, true, 1000836),
                new PlannedHeal(57.22, 2, 1, 1274, true, 1001879),
                new PlannedHeal(57.22, 2, 1, 1682, true, 1000836),
                new PlannedHeal(57.22, 2, 5, 3340, false, 3601, 6, -0.22),
                new PlannedHeal(57.35, 2, 6, 5234, false, 3601, 6, -0.09),
                new PlannedHeal(57.48, 2, 4, 3269, false, 3601, 6, 0.05),
                new PlannedHeal(57.57, 3, 1, 5083, false, 185, 6, 0.13),
                new PlannedHeal(57.62, 2, 3, 3389, false, 3601, 6, 0.18),
                new PlannedHeal(57.75, 2, 7, 3307, false, 3601, 6, 0.31),
                new PlannedHeal(57.88, 2, 0, 3458, false, 3601, 6, 0.45),
                new PlannedHeal(58.02, 2, 1, 3421, false, 3601, 6, 0.58),
                new PlannedHeal(58.46, 0, 0, 467, true, 1302),
                new PlannedHeal(58.46, 6, 6, 321, true, 1302),
                new PlannedHeal(58.46, 7, 7, 292, true, 1302),
                new PlannedHeal(58.51, 2, 2, 294, true, 1302),
                new PlannedHeal(58.60, 3, 3, 293, true, 1302),
                new PlannedHeal(58.69, 4, 4, 322, true, 1302),
                new PlannedHeal(58.69, 5, 5, 323, true, 1302),
                new PlannedHeal(58.73, 1, 1, 466, true, 1302),
                new PlannedHeal(59.80, 3, 0, 7616, false, 189),
                new PlannedHeal(59.98, 2, 0, 1767, true, 1000836),
                new PlannedHeal(59.98, 2, 6, 1316, true, 1001879),
                new PlannedHeal(59.98, 2, 6, 1736, true, 1000836),
                new PlannedHeal(59.98, 2, 7, 1619, true, 1001879),
                new PlannedHeal(59.98, 2, 7, 2137, true, 1000836),
                new PlannedHeal(60.03, 2, 2, 1652, true, 1000836),
                new PlannedHeal(60.11, 2, 3, 1634, true, 1000836),
                new PlannedHeal(60.20, 2, 4, 1298, true, 1001879),
                new PlannedHeal(60.20, 2, 4, 1713, true, 1000836),
                new PlannedHeal(60.20, 2, 5, 1555, true, 1001879),
                new PlannedHeal(60.20, 2, 5, 2052, true, 1000836),
                new PlannedHeal(60.25, 2, 1, 1294, true, 1001879),
                new PlannedHeal(60.25, 2, 1, 1708, true, 1000836),
                new PlannedHeal(61.45, 0, 0, 467, true, 1302),
                new PlannedHeal(61.45, 7, 7, 292, true, 1302),
                new PlannedHeal(61.50, 2, 2, 294, true, 1302),
                new PlannedHeal(61.59, 3, 3, 293, true, 1302),
                new PlannedHeal(61.68, 4, 4, 322, true, 1302),
                new PlannedHeal(61.68, 5, 5, 323, true, 1302),
                new PlannedHeal(61.72, 1, 1, 466, true, 1302),
                new PlannedHeal(62.70, 3, 3, 3103, false, 186),
                new PlannedHeal(62.83, 3, 6, 5064, false, 186),
                new PlannedHeal(62.97, 2, 0, 1640, true, 1000836),
                new PlannedHeal(62.97, 2, 6, 1683, true, 1000836),
                new PlannedHeal(62.97, 2, 7, 1642, true, 1000836),
                new PlannedHeal(62.97, 3, 2, 3012, false, 186),
                new PlannedHeal(63.01, 2, 2, 1724, true, 1000836),
                new PlannedHeal(63.10, 2, 3, 1656, true, 1000836),
                new PlannedHeal(63.10, 3, 7, 3135, false, 186),
                new PlannedHeal(63.19, 2, 4, 1656, true, 1000836),
                new PlannedHeal(63.19, 2, 5, 1669, true, 1000836),
                new PlannedHeal(63.23, 2, 1, 2807, true, 1000836),
                new PlannedHeal(63.23, 3, 5, 3146, false, 186),
                new PlannedHeal(63.37, 3, 4, 5000, false, 186),
                new PlannedHeal(63.50, 3, 0, 3087, false, 186),
                new PlannedHeal(63.64, 3, 1, 4826, false, 186),
                new PlannedHeal(64.48, 0, 0, 467, true, 1302),
                new PlannedHeal(64.75, 1, 1, 466, true, 1302),
                new PlannedHeal(65.95, 2, 0, 1777, true, 1000836),
                new PlannedHeal(65.95, 2, 6, 1627, true, 1000836),
                new PlannedHeal(65.95, 2, 7, 2788, true, 1000836),
                new PlannedHeal(66.00, 2, 2, 2704, true, 1000836),
                new PlannedHeal(66.09, 2, 3, 1720, true, 1000836),
                new PlannedHeal(66.18, 2, 4, 1741, true, 1000836),
                new PlannedHeal(66.18, 2, 5, 2588, true, 1000836),
                new PlannedHeal(66.22, 2, 1, 1736, true, 1000836),
                new PlannedHeal(67.47, 0, 0, 467, true, 1302),
                new PlannedHeal(67.73, 1, 1, 466, true, 1302),
                new PlannedHeal(68.98, 2, 0, 1678, true, 1000836),
                new PlannedHeal(68.98, 2, 6, 1716, true, 1000836),
                new PlannedHeal(68.98, 2, 7, 1696, true, 1000836),
                new PlannedHeal(69.03, 2, 2, 1656, true, 1000836),
                new PlannedHeal(69.12, 2, 3, 1661, true, 1000836),
                new PlannedHeal(69.16, 2, 4, 2786, true, 1000836),
                new PlannedHeal(69.16, 2, 5, 1643, true, 1000836),
                new PlannedHeal(69.25, 2, 1, 1711, true, 1000836),
                new PlannedHeal(70.45, 0, 0, 467, true, 1302),
                new PlannedHeal(70.72, 1, 1, 466, true, 1302),
                new PlannedHeal(71.97, 2, 0, 1730, true, 1000836),
                new PlannedHeal(71.97, 2, 6, 1713, true, 1000836),
                new PlannedHeal(71.97, 2, 7, 2567, true, 1000836),
                new PlannedHeal(72.01, 2, 2, 1690, true, 1000836),
                new PlannedHeal(72.10, 2, 3, 1674, true, 1000836),
                new PlannedHeal(72.19, 2, 4, 1669, true, 1000836),
                new PlannedHeal(72.23, 2, 1, 1679, true, 1000836),
                new PlannedHeal(73.39, 3, 1, 10667, true, 1001220),
                new PlannedHeal(73.48, 0, 0, 467, true, 1302),
                new PlannedHeal(73.70, 4, 4, 322, true, 1302),
                new PlannedHeal(73.70, 5, 5, 323, true, 1302),
                new PlannedHeal(73.75, 1, 1, 466, true, 1302),
                new PlannedHeal(74.77, 3, 0, 1311, true, 1001944),
                new PlannedHeal(74.77, 3, 1, 1248, true, 1001944),
                new PlannedHeal(74.77, 3, 2, 1247, true, 1001944),
                new PlannedHeal(74.77, 3, 3, 1315, true, 1001944),
                new PlannedHeal(74.77, 3, 4, 1263, true, 1001944),
                new PlannedHeal(74.77, 3, 5, 1250, true, 1001944),
                new PlannedHeal(74.77, 3, 6, 2089, true, 1001944),
                new PlannedHeal(74.77, 3, 7, 2021, true, 1001944),
                new PlannedHeal(75.09, 3, 0, 1263, true, 1001944),
                new PlannedHeal(75.09, 3, 1, 1266, true, 1001944),
                new PlannedHeal(75.09, 3, 2, 1276, true, 1001944),
                new PlannedHeal(75.09, 3, 3, 1312, true, 1001944),
                new PlannedHeal(75.09, 3, 4, 2012, true, 1001944),
                new PlannedHeal(75.09, 3, 5, 1305, true, 1001944),
                new PlannedHeal(75.09, 3, 6, 1261, true, 1001944),
                new PlannedHeal(75.09, 3, 7, 1279, true, 1001944),
                new PlannedHeal(76.47, 0, 0, 467, true, 1302),
                new PlannedHeal(76.47, 6, 6, 321, true, 1302),
                new PlannedHeal(76.47, 7, 7, 292, true, 1302),
                new PlannedHeal(76.51, 2, 2, 294, true, 1302),
                new PlannedHeal(76.60, 3, 3, 293, true, 1302),
                new PlannedHeal(76.69, 4, 4, 322, true, 1302),
                new PlannedHeal(76.69, 5, 5, 323, true, 1302),
                new PlannedHeal(76.73, 1, 1, 466, true, 1302),
                new PlannedHeal(77.76, 3, 3, 3042, false, 186),
                new PlannedHeal(77.89, 3, 6, 3094, false, 186),
                new PlannedHeal(78.03, 3, 2, 3096, false, 186),
                new PlannedHeal(78.12, 3, 0, 1259, true, 1001944),
                new PlannedHeal(78.12, 3, 1, 2041, true, 1001944),
                new PlannedHeal(78.12, 3, 2, 1242, true, 1001944),
                new PlannedHeal(78.12, 3, 3, 2081, true, 1001944),
                new PlannedHeal(78.12, 3, 4, 1282, true, 1001944),
                new PlannedHeal(78.12, 3, 5, 1253, true, 1001944),
                new PlannedHeal(78.12, 3, 6, 2065, true, 1001944),
                new PlannedHeal(78.12, 3, 7, 1284, true, 1001944),
                new PlannedHeal(78.16, 3, 7, 3054, false, 186),
                new PlannedHeal(78.30, 3, 0, 3157, false, 186),
                new PlannedHeal(78.43, 3, 1, 3068, false, 186),
                new PlannedHeal(78.56, -1, 1, 1670, false, 802),
                new PlannedHeal(78.56, 3, 4, 3105, false, 186),
                new PlannedHeal(78.69, 3, 5, 5102, false, 186),
                new PlannedHeal(79.28, 2, 2, 4157, false, 3600),
                new PlannedHeal(79.41, 2, 7, 4178, false, 3600),
                new PlannedHeal(79.45, 0, 0, 467, true, 1302),
                new PlannedHeal(79.45, 6, 6, 321, true, 1302),
                new PlannedHeal(79.45, 7, 7, 292, true, 1302),
                new PlannedHeal(79.46, 2, 2, 8286, true, 1001891),
                new PlannedHeal(79.54, 2, 3, 4239, false, 3600),
                new PlannedHeal(79.59, 3, 3, 293, true, 1302),
                new PlannedHeal(79.59, 2, 1, 7873, true, 1001891),
                new PlannedHeal(79.68, 2, 5, 4278, false, 3600),
                new PlannedHeal(79.68, 4, 4, 322, true, 1302),
                new PlannedHeal(79.72, 1, 1, 466, true, 1302),
                new PlannedHeal(79.72, 2, 3, 8123, true, 1001891),
                new PlannedHeal(79.81, 2, 4, 4200, false, 3600),
                new PlannedHeal(79.86, 2, 5, 8216, true, 1001891),
                new PlannedHeal(79.94, 2, 6, 4259, false, 3600),
                new PlannedHeal(79.99, 2, 0, 8050, true, 1001891),
                new PlannedHeal(80.08, 2, 1, 4276, false, 3600),
                new PlannedHeal(80.12, 2, 4, 5054, true, 1001891),
                new PlannedHeal(80.21, 2, 0, 4085, false, 3600),
                new PlannedHeal(80.26, 2, 6, 7905, true, 1001891),
                new PlannedHeal(80.39, 2, 7, 8193, true, 1001891),
                new PlannedHeal(80.97, -1, 6, 879, true, 1000315),
                new PlannedHeal(81.02, -1, 2, 913, true, 1000315),
                new PlannedHeal(81.11, -1, 3, 952, true, 1000315),
                new PlannedHeal(81.11, 3, 0, 2073, true, 1001944),
                new PlannedHeal(81.11, 3, 1, 1270, true, 1001944),
                new PlannedHeal(81.11, 3, 2, 1263, true, 1001944),
                new PlannedHeal(81.11, 3, 3, 1305, true, 1001944),
                new PlannedHeal(81.11, 3, 4, 2044, true, 1001944),
                new PlannedHeal(81.11, 3, 5, 2060, true, 1001944),
                new PlannedHeal(81.11, 3, 6, 1251, true, 1001944),
                new PlannedHeal(81.11, 3, 7, 1271, true, 1001944),
                new PlannedHeal(81.19, -1, 4, 942, true, 1000315),
                new PlannedHeal(81.19, -1, 5, 926, true, 1000315),
                new PlannedHeal(81.95, -1, 1, 2798, false, 802),
                new PlannedHeal(82.44, 0, 0, 467, true, 1302),
                new PlannedHeal(82.75, 1, 1, 466, true, 1302),
                new PlannedHeal(83.02, -1, 2, 6041, false, 16544),
                new PlannedHeal(83.15, -1, 6, 5761, false, 16544),
                new PlannedHeal(83.29, -1, 7, 3552, false, 16544),
                new PlannedHeal(83.42, -1, 3, 5990, false, 16544),
                new PlannedHeal(83.55, -1, 5, 3727, false, 16544),
                new PlannedHeal(83.69, -1, 4, 3706, false, 16544),
                new PlannedHeal(83.82, -1, 0, 3577, false, 16544),
                new PlannedHeal(83.96, -1, 0, 948, true, 1000315),
                new PlannedHeal(83.96, -1, 1, 3649, false, 16544),
                new PlannedHeal(83.96, -1, 6, 1543, true, 1000315),
                new PlannedHeal(83.96, -1, 7, 918, true, 1000315),
                new PlannedHeal(84.00, -1, 2, 882, true, 1000315),
                new PlannedHeal(84.09, -1, 3, 1469, true, 1000315),
                new PlannedHeal(84.09, 3, 0, 1495, true, 1001944),
                new PlannedHeal(84.09, 3, 1, 1246, true, 1001944),
                new PlannedHeal(84.09, 3, 2, 2097, true, 1001944),
                new PlannedHeal(84.09, 3, 3, 1292, true, 1001944),
                new PlannedHeal(84.09, 3, 4, 1269, true, 1001944),
                new PlannedHeal(84.09, 3, 5, 1249, true, 1001944),
                new PlannedHeal(84.09, 3, 6, 1260, true, 1001944),
                new PlannedHeal(84.09, 3, 7, 2080, true, 1001944),
                new PlannedHeal(84.18, -1, 4, 868, true, 1000315),
                new PlannedHeal(84.18, -1, 5, 945, true, 1000315),
                new PlannedHeal(84.22, -1, 1, 949, true, 1000315),
                new PlannedHeal(84.36, 3, 3, 8310, false, 3583),
                new PlannedHeal(84.49, 3, 7, 8383, false, 3583),
                new PlannedHeal(84.53, 0, 0, 11210, false, 40),
                new PlannedHeal(84.62, 3, 6, 8285, false, 3583),
                new PlannedHeal(84.71, 0, 0, 3692, false, 42),
                new PlannedHeal(84.76, 3, 2, 8466, false, 3583),
                new PlannedHeal(84.89, 3, 5, 8493, false, 3583),
                new PlannedHeal(85.03, 3, 4, 8391, false, 3583),
                new PlannedHeal(85.16, 3, 0, 8482, false, 3583),
                new PlannedHeal(85.25, -1, 0, 2107, false, 802),
                new PlannedHeal(85.29, 3, 1, 8412, false, 3583),
                new PlannedHeal(85.47, 0, 0, 560, true, 1302),
                new PlannedHeal(85.47, 6, 6, 321, true, 1302),
                new PlannedHeal(85.47, 7, 7, 292, true, 1302),
                new PlannedHeal(85.52, 2, 2, 294, true, 1302),
                new PlannedHeal(85.60, 3, 3, 293, true, 1302),
                new PlannedHeal(85.69, 4, 4, 322, true, 1302),
                new PlannedHeal(85.69, 5, 5, 323, true, 1302),
                new PlannedHeal(85.74, 1, 1, 466, true, 1302),
                new PlannedHeal(86.94, -1, 0, 1524, true, 1000315),
                new PlannedHeal(86.94, -1, 6, 954, true, 1000315),
                new PlannedHeal(86.94, -1, 7, 904, true, 1000315),
                new PlannedHeal(87.03, -1, 2, 954, true, 1000315),
                new PlannedHeal(87.08, -1, 3, 873, true, 1000315),
                new PlannedHeal(87.08, 3, 0, 2422, true, 1001944),
                new PlannedHeal(87.08, 3, 1, 1301, true, 1001944),
                new PlannedHeal(87.08, 3, 2, 1277, true, 1001944),
                new PlannedHeal(87.08, 3, 3, 1266, true, 1001944),
                new PlannedHeal(87.08, 3, 4, 1263, true, 1001944),
                new PlannedHeal(87.08, 3, 5, 1286, true, 1001944),
                new PlannedHeal(87.08, 3, 6, 2114, true, 1001944),
                new PlannedHeal(87.08, 3, 7, 1270, true, 1001944),
                new PlannedHeal(87.16, -1, 4, 914, true, 1000315),
                new PlannedHeal(87.16, -1, 5, 935, true, 1000315),
                new PlannedHeal(87.25, -1, 1, 928, true, 1000315),
                new PlannedHeal(87.97, 3, 3, 2556, false, 186),
                new PlannedHeal(88.10, 3, 7, 4238, false, 186, 8, -1.87),
                new PlannedHeal(88.23, 3, 2, 2517, false, 186, 8, -1.74),
                new PlannedHeal(88.37, 3, 6, 2573, false, 186, 8, -1.60),
                new PlannedHeal(88.46, 0, 0, 560, true, 1302),
                new PlannedHeal(88.46, 6, 6, 321, true, 1302),
                new PlannedHeal(88.46, 7, 7, 292, true, 1302),
                new PlannedHeal(88.50, 2, 2, 294, true, 1302),
                new PlannedHeal(88.50, 3, 5, 2574, false, 186, 8, -1.47),
                new PlannedHeal(88.59, 3, 3, 293, true, 1302),
                new PlannedHeal(88.63, 3, 4, 2536, false, 186, 8, -1.34),
                new PlannedHeal(88.68, 4, 4, 322, true, 1302),
                new PlannedHeal(88.68, 5, 5, 323, true, 1302),
                new PlannedHeal(88.72, 1, 1, 466, true, 1302),
                new PlannedHeal(88.77, 3, 0, 3146, false, 186, 8, -1.20),
                new PlannedHeal(88.81, 0, 0, 4473, false, 1001857, 8, -1.16),
                new PlannedHeal(88.81, 0, 1, 4473, true, 1001858),
                new PlannedHeal(88.86, -1, 5, 1751, false, 802, 8, -1.11),
                new PlannedHeal(88.90, 3, 1, 4262, false, 186, 8, -1.07),
                new PlannedHeal(89.97, -1, 0, 919, true, 1000315),
                new PlannedHeal(89.97, -1, 6, 911, true, 1000315),
                new PlannedHeal(89.97, -1, 7, 916, true, 1000315),
                new PlannedHeal(90.02, -1, 2, 910, true, 1000315),
                new PlannedHeal(90.10, -1, 3, 913, true, 1000315),
                new PlannedHeal(90.19, -1, 4, 1435, true, 1000315),
                new PlannedHeal(90.19, -1, 5, 1471, true, 1000315),
                new PlannedHeal(90.24, -1, 1, 889, true, 1000315),
                new PlannedHeal(91.44, 0, 0, 560, true, 1302),
                new PlannedHeal(91.44, 6, 6, 321, true, 1302),
                new PlannedHeal(91.44, 7, 7, 292, true, 1302),
                new PlannedHeal(91.53, 2, 2, 294, true, 1302),
                new PlannedHeal(91.58, 3, 3, 293, true, 1302),
                new PlannedHeal(91.66, 4, 4, 322, true, 1302),
                new PlannedHeal(91.66, 5, 5, 323, true, 1302),
                new PlannedHeal(91.75, 1, 1, 466, true, 1302),
                new PlannedHeal(92.16, -1, 0, 2108, false, 802, 9, -0.76),
                new PlannedHeal(92.20, 0, 0, 7377, false, 1001857, 9, -0.71),
                new PlannedHeal(92.20, 0, 0, 4600, false, 1001857, 9, -0.71),
                new PlannedHeal(92.20, 0, 1, 7377, true, 1001858),
                new PlannedHeal(92.96, -1, 0, 1059, true, 1000315),
                new PlannedHeal(92.96, -1, 6, 1059, true, 1000315),
                new PlannedHeal(92.96, -1, 7, 1059, true, 1000315),
                new PlannedHeal(92.96, 2, 0, 1933, true, 1000956),
                new PlannedHeal(92.96, 2, 6, 2009, true, 1000956),
                new PlannedHeal(92.96, 2, 7, 1809, true, 1000956),
                new PlannedHeal(92.96, 3, 3, 2539, false, 186, 9, 0.05),
                new PlannedHeal(93.00, -1, 2, 1059, true, 1000315),
                new PlannedHeal(93.00, 2, 2, 1813, true, 1000956),
                new PlannedHeal(93.09, -1, 3, 1059, true, 1000315),
                new PlannedHeal(93.09, 2, 3, 1106, true, 1000956),
                new PlannedHeal(93.09, 3, 7, 2577, false, 186, 9, 0.18),
                new PlannedHeal(93.18, -1, 4, 1059, true, 1000315),
                new PlannedHeal(93.18, -1, 5, 1059, true, 1000315),
                new PlannedHeal(93.18, 2, 4, 1947, true, 1000956),
                new PlannedHeal(93.18, 2, 5, 1161, true, 1000956),
                new PlannedHeal(93.22, -1, 1, 1059, true, 1000315),
                new PlannedHeal(93.22, 2, 1, 1602, true, 1000956),
                new PlannedHeal(93.22, 3, 6, 4267, false, 186, 9, 0.31),
                new PlannedHeal(93.36, 3, 5, 4180, false, 186, 9, 0.45),
                new PlannedHeal(93.49, 3, 2, 2495, false, 186, 9, 0.58),
                new PlannedHeal(93.62, 3, 4, 2623, false, 186, 9, 0.71),
                new PlannedHeal(93.76, 3, 0, 3106, false, 186, 9, 0.85),
                new PlannedHeal(93.89, 3, 1, 2641, false, 186, 9, 0.98),
                new PlannedHeal(94.47, 0, 0, 467, true, 1302),
                new PlannedHeal(94.47, 6, 6, 321, true, 1302),
                new PlannedHeal(94.47, 7, 7, 292, true, 1302),
                new PlannedHeal(94.52, 2, 2, 294, true, 1302),
                new PlannedHeal(94.61, 3, 3, 293, true, 1302),
                new PlannedHeal(94.69, 4, 4, 322, true, 1302),
                new PlannedHeal(94.69, 5, 5, 323, true, 1302),
                new PlannedHeal(94.74, 1, 1, 466, true, 1302),
                new PlannedHeal(95.45, 3, 3, 4229, false, 186),
                new PlannedHeal(95.58, 3, 6, 2628, false, 186),
                new PlannedHeal(95.72, -1, 5, 1754, false, 802),
                new PlannedHeal(95.72, 3, 7, 2566, false, 186),
                new PlannedHeal(95.85, 3, 5, 2536, false, 186),
                new PlannedHeal(95.94, -1, 0, 1059, true, 1000315),
                new PlannedHeal(95.94, -1, 6, 1059, true, 1000315),
                new PlannedHeal(95.94, -1, 7, 1059, true, 1000315),
                new PlannedHeal(95.94, 2, 0, 1364, true, 1000956),
                new PlannedHeal(95.94, 2, 6, 1095, true, 1000956),
                new PlannedHeal(95.94, 2, 7, 1630, true, 1000956),
                new PlannedHeal(95.98, 3, 2, 2564, false, 186),
                new PlannedHeal(96.03, -1, 2, 1059, true, 1000315),
                new PlannedHeal(96.03, 2, 2, 1691, true, 1000956),
                new PlannedHeal(96.08, -1, 3, 1059, true, 1000315),
                new PlannedHeal(96.08, 2, 3, 2432, true, 1000956),
                new PlannedHeal(96.12, 3, 4, 2565, false, 186),
                new PlannedHeal(96.16, -1, 5, 1059, true, 1000315),
                new PlannedHeal(96.16, 2, 5, 1058, true, 1000956),
                new PlannedHeal(96.16, -1, 4, 1059, true, 1000315),
                new PlannedHeal(96.16, 2, 4, 1062, true, 1000956),
                new PlannedHeal(96.25, -1, 1, 1059, true, 1000315),
                new PlannedHeal(96.25, 2, 1, 1892, true, 1000956),
                new PlannedHeal(96.25, 3, 1, 4027, false, 186),
                new PlannedHeal(96.39, 3, 0, 2642, false, 186),
                new PlannedHeal(96.83, -1, 3, 14251, false, 7441),
                new PlannedHeal(96.97, -1, 6, 13892, false, 7441),
                new PlannedHeal(97.10, -1, 4, 9003, false, 7441),
                new PlannedHeal(97.23, -1, 7, 8971, false, 7441),
                new PlannedHeal(97.36, -1, 1, 8707, false, 7441),
                new PlannedHeal(97.45, 0, 0, 467, true, 1302),
                new PlannedHeal(97.50, -1, 5, 8885, false, 7441),
                new PlannedHeal(97.50, 2, 2, 294, true, 1302),
                new PlannedHeal(97.63, -1, 0, 13799, false, 7441),
                new PlannedHeal(97.72, 1, 1, 466, true, 1302),
                new PlannedHeal(97.77, -1, 2, 8728, false, 7441),
                new PlannedHeal(98.97, -1, 0, 1059, true, 1000315),
                new PlannedHeal(98.97, -1, 6, 1059, true, 1000315),
                new PlannedHeal(98.97, -1, 7, 1059, true, 1000315),
                new PlannedHeal(98.97, 2, 0, 1459, true, 1000956),
                new PlannedHeal(98.97, 2, 6, 1124, true, 1000956),
                new PlannedHeal(98.97, 2, 7, 1968, true, 1000956),
                new PlannedHeal(99.01, -1, 2, 1059, true, 1000315),
                new PlannedHeal(99.01, 2, 2, 1127, true, 1000956),
                new PlannedHeal(99.10, -1, 3, 1059, true, 1000315),
                new PlannedHeal(99.10, 2, 3, 1713, true, 1000956),
                new PlannedHeal(99.19, -1, 4, 1059, true, 1000315),
                new PlannedHeal(99.19, -1, 5, 1059, true, 1000315),
                new PlannedHeal(99.19, 2, 4, 1133, true, 1000956),
                new PlannedHeal(99.19, 2, 5, 1114, true, 1000956),
                new PlannedHeal(99.23, -1, 1, 1059, true, 1000315),
                new PlannedHeal(99.23, 2, 1, 1071, true, 1000956),
                new PlannedHeal(99.28, -1, 1, 2741, false, 802),
                new PlannedHeal(100.48, 0, 0, 467, true, 1302),
                new PlannedHeal(100.53, 2, 2, 294, true, 1302),
                new PlannedHeal(100.75, 1, 1, 466, true, 1302),
                new PlannedHeal(101.95, -1, 0, 1059, true, 1000315),
                new PlannedHeal(101.95, -1, 7, 1059, true, 1000315),
                new PlannedHeal(101.95, 2, 0, 1392, true, 1000956),
                new PlannedHeal(101.95, 2, 6, 1253, true, 1000956),
                new PlannedHeal(101.95, 2, 7, 1206, true, 1000956),
                new PlannedHeal(102.00, 2, 2, 1291, true, 1000956),
                new PlannedHeal(102.08, 2, 3, 2113, true, 1000956),
                new PlannedHeal(102.17, 2, 4, 1303, true, 1000956),
                new PlannedHeal(102.17, 2, 5, 1337, true, 1000956),
                new PlannedHeal(102.22, -1, 1, 1059, true, 1000315),
                new PlannedHeal(102.22, 2, 1, 1137, true, 1000956),
                new PlannedHeal(102.84, -1, 0, 2824, false, 802),
                new PlannedHeal(103.47, 0, 0, 467, true, 1302),
                new PlannedHeal(103.73, 1, 1, 466, true, 1302),
                new PlannedHeal(104.94, 3, 0, 1318, true, 1001944),
                new PlannedHeal(104.94, 3, 1, 1311, true, 1001944),
                new PlannedHeal(104.94, 3, 2, 1282, true, 1001944),
                new PlannedHeal(104.94, 3, 3, 1252, true, 1001944),
                new PlannedHeal(104.94, 3, 4, 2047, true, 1001944),
                new PlannedHeal(104.94, 3, 5, 1270, true, 1001944),
                new PlannedHeal(104.94, 3, 6, 2038, true, 1001944),
                new PlannedHeal(104.94, 3, 7, 1252, true, 1001944),
                new PlannedHeal(104.98, 2, 0, 1468, true, 1000956),
                new PlannedHeal(104.98, 2, 6, 1966, true, 1000956),
                new PlannedHeal(104.98, 2, 7, 1279, true, 1000956),
                new PlannedHeal(105.02, 2, 2, 1324, true, 1000956),
                new PlannedHeal(105.11, 2, 3, 1234, true, 1000956),
                new PlannedHeal(105.11, 3, 0, 2018, true, 1001944),
                new PlannedHeal(105.11, 3, 1, 1243, true, 1001944),
                new PlannedHeal(105.11, 3, 2, 1287, true, 1001944),
                new PlannedHeal(105.11, 3, 3, 1269, true, 1001944),
                new PlannedHeal(105.11, 3, 4, 1274, true, 1001944),
                new PlannedHeal(105.11, 3, 5, 2067, true, 1001944),
                new PlannedHeal(105.11, 3, 6, 1303, true, 1001944),
                new PlannedHeal(105.11, 3, 7, 1299, true, 1001944),
                new PlannedHeal(105.20, 2, 4, 1258, true, 1000956),
                new PlannedHeal(105.20, 2, 5, 2050, true, 1000956),
                new PlannedHeal(105.25, 2, 1, 1222, true, 1000956),
                new PlannedHeal(105.74, 4, 4, 175, false, 1000084),
                new PlannedHeal(106.27, -1, 0, 1688, false, 802),
                new PlannedHeal(106.45, 0, 0, 467, true, 1302),
                new PlannedHeal(106.72, 1, 1, 466, true, 1302),
                new PlannedHeal(107.47, 0, 0, 2315, false, 42),
                new PlannedHeal(108.10, 3, 0, 1305, true, 1001944),
                new PlannedHeal(108.10, 3, 1, 2010, true, 1001944),
                new PlannedHeal(108.10, 3, 2, 1307, true, 1001944),
                new PlannedHeal(108.10, 3, 3, 1296, true, 1001944),
                new PlannedHeal(108.10, 3, 4, 2091, true, 1001944),
                new PlannedHeal(108.10, 3, 5, 2078, true, 1001944),
                new PlannedHeal(108.10, 3, 6, 2130, true, 1001944),
                new PlannedHeal(108.10, 3, 7, 1299, true, 1001944),
                new PlannedHeal(109.48, 0, 0, 467, true, 1302),
                new PlannedHeal(109.75, 1, 1, 466, true, 1302),
                new PlannedHeal(109.88, 3, 1, 16734, true, 1001220),
                new PlannedHeal(110.10, -1, 1, 1668, false, 802, 10, 0.40),
                new PlannedHeal(110.10, 4, 4, 178, false, 1000084, 10, 0.40),
                new PlannedHeal(111.08, 3, 0, 1305, true, 1001944),
                new PlannedHeal(111.08, 3, 1, 1259, true, 1001944),
                new PlannedHeal(111.08, 3, 2, 1263, true, 1001944),
                new PlannedHeal(111.08, 3, 3, 1278, true, 1001944),
                new PlannedHeal(111.08, 3, 4, 2093, true, 1001944),
                new PlannedHeal(111.08, 3, 5, 2060, true, 1001944),
                new PlannedHeal(111.08, 3, 6, 2028, true, 1001944),
                new PlannedHeal(111.08, 3, 7, 1302, true, 1001944),
                new PlannedHeal(111.44, 4, 4, 641, false, 1000084, 10, 1.74),
                new PlannedHeal(112.38, 4, 4, 4675, false, 7541),
                new PlannedHeal(112.47, 0, 0, 467, true, 1302),
                new PlannedHeal(112.69, 4, 4, 322, true, 1302),
                new PlannedHeal(112.69, 5, 5, 323, true, 1302),
                new PlannedHeal(112.73, 1, 1, 466, true, 1302),
                new PlannedHeal(113.49, -1, 0, 2762, false, 802),
                new PlannedHeal(114.11, 3, 0, 2036, true, 1001944),
                new PlannedHeal(114.11, 3, 1, 1297, true, 1001944),
                new PlannedHeal(114.11, 3, 2, 1263, true, 1001944),
                new PlannedHeal(114.11, 3, 3, 1312, true, 1001944),
                new PlannedHeal(114.11, 3, 5, 2054, true, 1001944),
                new PlannedHeal(114.11, 3, 6, 1288, true, 1001944),
                new PlannedHeal(114.11, 3, 7, 1290, true, 1001944),
                new PlannedHeal(114.78, 3, 3, 2588, false, 186, 11, -1.12),
                new PlannedHeal(114.92, 3, 7, 2529, false, 186, 11, -0.98),
                new PlannedHeal(115.05, 3, 6, 2594, false, 186, 11, -0.85),
                new PlannedHeal(115.18, 3, 2, 2521, false, 186, 11, -0.72),
                new PlannedHeal(115.32, 3, 0, 2567, false, 186, 11, -0.58),
                new PlannedHeal(115.45, 0, 0, 467, true, 1302),
                new PlannedHeal(115.45, 3, 5, 4176, false, 186, 11, -0.45),
                new PlannedHeal(115.45, 6, 6, 321, true, 1302),
                new PlannedHeal(115.45, 7, 7, 292, true, 1302),
                new PlannedHeal(115.50, 2, 2, 294, true, 1302),
                new PlannedHeal(115.59, 3, 1, 4213, false, 186, 11, -0.31),
                new PlannedHeal(115.59, 3, 3, 293, true, 1302),
                new PlannedHeal(115.68, 4, 4, 322, true, 1302),
                new PlannedHeal(115.68, 5, 5, 323, true, 1302),
                new PlannedHeal(115.72, 1, 1, 466, true, 1302),
                new PlannedHeal(115.72, 3, 4, 2568, false, 186, 11, -0.18),
                new PlannedHeal(116.30, 4, 4, 267, false, 1000084, 11, 0.40),
                new PlannedHeal(117.10, 3, 0, 2005, true, 1001944),
                new PlannedHeal(117.10, 3, 2, 1311, true, 1001944),
                new PlannedHeal(117.10, 3, 3, 2102, true, 1001944),
                new PlannedHeal(117.10, 3, 5, 1258, true, 1001944),
                new PlannedHeal(117.10, 3, 6, 1263, true, 1001944),
                new PlannedHeal(117.10, 3, 7, 2070, true, 1001944),
                new PlannedHeal(117.14, -1, 7, 1715, false, 802, 11, 1.25),
                new PlannedHeal(118.30, 4, 4, 1136, false, 1000084),
                new PlannedHeal(118.44, 4, 4, 173, false, 1000084),
                new PlannedHeal(118.48, 0, 0, 467, true, 1302),
                new PlannedHeal(118.48, 6, 6, 321, true, 1302),
                new PlannedHeal(118.48, 7, 7, 292, true, 1302),
                new PlannedHeal(118.53, 2, 2, 294, true, 1302),
                new PlannedHeal(118.61, 3, 3, 293, true, 1302),
                new PlannedHeal(118.70, 4, 4, 322, true, 1302),
                new PlannedHeal(118.70, 5, 5, 323, true, 1302),
                new PlannedHeal(118.75, 1, 1, 466, true, 1302),
                new PlannedHeal(120.75, -1, 5, 1706, false, 802),
                new PlannedHeal(121.47, 0, 0, 467, true, 1302),
                new PlannedHeal(121.47, 6, 6, 321, true, 1302),
                new PlannedHeal(121.47, 7, 7, 292, true, 1302),
                new PlannedHeal(121.51, 2, 2, 294, true, 1302),
                new PlannedHeal(121.60, 3, 3, 293, true, 1302),
            });

        /// <summary>
        /// 配置 D 的 P1B（限制器減檔 → 正義飛踢）：那一場 28.09 秒。出招 4 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1B_D = new IncomingPhase(1, 2.24, // 出招間隔（秒）
            new uint[0], // 不算出招：沒有
            new double[] { 9.51, 14.14, 18.77, 23.41 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 3, 0, 297, 29.4f, 0, 4713), // H2 → MT 鼓舞
                new PlannedStatus(0.00, 3, 0, 299, 0.5f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(0.00, 3, 1, 297, 29.4f, 0, 3017), // H2 → ST 鼓舞
                new PlannedStatus(0.00, 3, 2, 297, 29.4f, 0, 4642), // H2 → H1 鼓舞
                new PlannedStatus(0.00, 3, 2, 299, 0.5f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(0.00, 3, 3, 297, 22.0f, 0, 2976), // H2 → H2 鼓舞
                new PlannedStatus(0.00, 3, 3, 299, 0.5f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(0.00, 3, 4, 297, 29.4f, 0, 2944), // H2 → D1 鼓舞
                new PlannedStatus(0.00, 3, 5, 297, 29.4f, 0, 2972), // H2 → D2 鼓舞
                new PlannedStatus(0.00, 3, 5, 299, 0.5f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(0.00, 3, 6, 297, 29.4f, 0, 4782), // H2 → D3 鼓舞
                new PlannedStatus(0.00, 3, 6, 299, 0.5f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(0.00, 3, 7, 297, 22.0f, 0), // H2 → D4 鼓舞
                new PlannedStatus(0.00, 3, 7, 299, 0.5f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(19.04, 3, 0, 299, 3.4f, 0, 0, 3, 0.27), // H2 → MT 野戰治療陣
                new PlannedStatus(19.04, 3, 1, 299, 3.4f, 0, 0, 3, 0.27), // H2 → ST 野戰治療陣
                new PlannedStatus(19.04, 3, 2, 299, 3.4f, 0, 0, 3, 0.27), // H2 → H1 野戰治療陣
                new PlannedStatus(19.04, 3, 7, 299, 3.4f, 0, 0, 3, 0.27), // H2 → D4 野戰治療陣
                new PlannedStatus(22.47, 3, 0, 299, 3.0f, 0, 0, 4, -0.94), // H2 → MT 野戰治療陣
                new PlannedStatus(22.47, 3, 1, 299, 3.0f, 0, 0, 4, -0.94), // H2 → ST 野戰治療陣
                new PlannedStatus(22.47, 3, 2, 299, 3.0f, 0, 0, 4, -0.94), // H2 → H1 野戰治療陣
                new PlannedStatus(22.47, 3, 3, 299, 3.0f, 0, 0, 4, -0.94), // H2 → H2 野戰治療陣
                new PlannedStatus(22.47, 3, 7, 299, 3.0f, 0, 0, 4, -0.94), // H2 → D4 野戰治療陣
                new PlannedStatus(25.46, 3, 0, 299, 2.6f, 0, 0, 4, 2.05), // H2 → MT 野戰治療陣
                new PlannedStatus(25.46, 3, 1, 299, 2.6f, 0, 0, 4, 2.05), // H2 → ST 野戰治療陣
                new PlannedStatus(25.46, 3, 2, 299, 2.6f, 0, 0, 4, 2.05), // H2 → H1 野戰治療陣
                new PlannedStatus(25.46, 3, 3, 299, 2.6f, 0, 0, 4, 2.05), // H2 → H2 野戰治療陣
                new PlannedStatus(25.46, 3, 4, 299, 2.6f, 0, 0, 4, 2.05), // H2 → D1 野戰治療陣
                new PlannedStatus(25.46, 3, 5, 299, 2.6f, 0, 0, 4, 2.05), // H2 → D2 野戰治療陣
                new PlannedStatus(25.46, 3, 6, 299, 2.6f, 0, 0, 4, 2.05), // H2 → D3 野戰治療陣
                new PlannedStatus(25.46, 3, 7, 299, 2.6f, 0, 0, 4, 2.05), // H2 → D4 野戰治療陣
                new PlannedStatus(25.77, 3, 0, 297, 30.0f, 0, 0, 4, 2.36), // H2 → MT 鼓舞
                new PlannedStatus(25.77, 3, 1, 297, 30.0f, 0, 0, 4, 2.36), // H2 → ST 鼓舞
                new PlannedStatus(25.77, 3, 2, 297, 30.0f, 0, 0, 4, 2.36), // H2 → H1 鼓舞
                new PlannedStatus(25.77, 3, 3, 297, 30.0f, 0, 0, 4, 2.36), // H2 → H2 鼓舞
                new PlannedStatus(25.77, 3, 4, 297, 30.0f, 0, 0, 4, 2.36), // H2 → D1 鼓舞
                new PlannedStatus(25.77, 3, 5, 297, 30.0f, 0, 0, 4, 2.36), // H2 → D2 鼓舞
                new PlannedStatus(25.77, 3, 6, 297, 30.0f, 0, 0, 4, 2.36), // H2 → D3 鼓舞
                new PlannedStatus(25.77, 3, 7, 297, 30.0f, 0, 0, 4, 2.36), // H2 → D4 鼓舞
                new PlannedStatus(26.04, 0, 0, 1457, 30.0f, 0, 0, 4, 2.63), // MT → MT 擺脫
                new PlannedStatus(26.04, 0, 1, 1457, 30.0f, 0, 0, 4, 2.63), // MT → ST 擺脫
                new PlannedStatus(26.04, 0, 2, 1457, 30.0f, 0, 0, 4, 2.63), // MT → H1 擺脫
                new PlannedStatus(26.04, 0, 3, 1457, 30.0f, 0, 0, 4, 2.63), // MT → H2 擺脫
                new PlannedStatus(26.04, 0, 4, 1457, 30.0f, 0, 0, 4, 2.63), // MT → D1 擺脫
                new PlannedStatus(26.04, 0, 5, 1457, 30.0f, 0, 0, 4, 2.63), // MT → D2 擺脫
                new PlannedStatus(26.04, 0, 6, 1457, 30.0f, 0, 0, 4, 2.63), // MT → D3 擺脫
                new PlannedStatus(26.04, 0, 7, 1457, 30.0f, 0, 0, 4, 2.63), // MT → D4 擺脫
            },
            new PlannedCast[]
            {
                new PlannedCast(18.42, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(25.77, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(26.04, 0, 7388, -1), // MT 擺脫
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.06, 4, 4, 322, true, 1302),
                new PlannedHeal(0.06, 5, 5, 323, true, 1302),
                new PlannedHeal(0.11, 1, 1, 466, true, 1302),
                new PlannedHeal(0.47, 3, 3, 2497, false, 186),
                new PlannedHeal(0.60, 3, 5, 2585, false, 186),
                new PlannedHeal(0.73, 3, 7, 2503, false, 186),
                new PlannedHeal(0.87, 3, 6, 4159, false, 186),
                new PlannedHeal(1.00, 2, 2, 2520, false, 3601),
                new PlannedHeal(1.00, 3, 4, 2560, false, 186),
                new PlannedHeal(1.14, 2, 6, 2607, false, 3601),
                new PlannedHeal(1.14, 3, 2, 4037, false, 186),
                new PlannedHeal(1.27, 2, 5, 2556, false, 3601),
                new PlannedHeal(1.27, 3, 1, 2624, false, 186),
                new PlannedHeal(1.36, 2, 6, 1347, true, 1000836),
                new PlannedHeal(1.40, 2, 2, 1239, true, 1000836),
                new PlannedHeal(1.40, 2, 4, 2499, false, 3601),
                new PlannedHeal(1.40, 3, 0, 4099, false, 186),
                new PlannedHeal(1.54, 2, 3, 2616, false, 3601),
                new PlannedHeal(1.54, 2, 4, 1345, true, 1000836),
                new PlannedHeal(1.54, 2, 5, 1339, true, 1000836),
                new PlannedHeal(1.67, 2, 1, 2609, false, 3601),
                new PlannedHeal(1.80, 2, 0, 2561, false, 3601),
                new PlannedHeal(1.94, 2, 7, 2476, false, 3601),
                new PlannedHeal(2.78, -1, 0, 2768, false, 802),
                new PlannedHeal(2.83, 0, 0, 467, true, 1302),
                new PlannedHeal(2.83, 6, 6, 318, true, 1302),
                new PlannedHeal(2.83, 7, 7, 292, true, 1302),
                new PlannedHeal(2.87, 2, 2, 294, true, 1302),
                new PlannedHeal(2.96, 3, 3, 189, true, 1302),
                new PlannedHeal(3.05, 4, 4, 322, true, 1302),
                new PlannedHeal(3.05, 5, 5, 323, true, 1302),
                new PlannedHeal(3.09, 1, 1, 466, true, 1302),
                new PlannedHeal(4.34, 2, 0, 1336, true, 1000836),
                new PlannedHeal(4.34, 2, 6, 1272, true, 1000836),
                new PlannedHeal(4.34, 2, 7, 2029, true, 1000836),
                new PlannedHeal(4.39, 2, 2, 1333, true, 1000836),
                new PlannedHeal(4.48, 2, 3, 1262, true, 1000836),
                new PlannedHeal(4.57, 2, 4, 1974, true, 1000836),
                new PlannedHeal(4.57, 2, 5, 1321, true, 1000836),
                new PlannedHeal(4.61, 2, 1, 1338, true, 1000836),
                new PlannedHeal(5.86, 0, 0, 467, true, 1302),
                new PlannedHeal(6.08, 4, 4, 322, true, 1302),
                new PlannedHeal(6.08, 5, 5, 323, true, 1302),
                new PlannedHeal(6.12, 1, 1, 466, true, 1302),
                new PlannedHeal(6.48, -1, 4, 1724, false, 802),
                new PlannedHeal(7.33, 2, 0, 1282, true, 1000836),
                new PlannedHeal(7.33, 2, 6, 1301, true, 1000836),
                new PlannedHeal(7.33, 2, 7, 1322, true, 1000836),
                new PlannedHeal(7.37, 2, 2, 1308, true, 1000836),
                new PlannedHeal(7.46, 2, 3, 1330, true, 1000836),
                new PlannedHeal(7.55, 2, 4, 1300, true, 1000836),
                new PlannedHeal(7.55, 2, 5, 1264, true, 1000836),
                new PlannedHeal(7.59, 2, 1, 1278, true, 1000836),
                new PlannedHeal(8.84, 0, 0, 467, true, 1302),
                new PlannedHeal(9.06, 5, 5, 323, true, 1302),
                new PlannedHeal(9.11, 1, 1, 466, true, 1302),
                new PlannedHeal(10.31, -1, 1, 1673, false, 802, 1, 0.49),
                new PlannedHeal(10.36, 2, 0, 1321, true, 1000836),
                new PlannedHeal(10.36, 2, 6, 1319, true, 1000836),
                new PlannedHeal(10.36, 2, 7, 1246, true, 1000836),
                new PlannedHeal(10.40, 2, 2, 1307, true, 1000836),
                new PlannedHeal(10.49, 2, 3, 1259, true, 1000836),
                new PlannedHeal(10.58, 2, 4, 1272, true, 1000836),
                new PlannedHeal(10.58, 2, 5, 1291, true, 1000836),
                new PlannedHeal(10.62, 2, 1, 2042, true, 1000836),
                new PlannedHeal(11.83, 6, 6, 321, true, 1302),
                new PlannedHeal(12.05, 4, 4, 322, true, 1302),
                new PlannedHeal(12.05, 5, 5, 323, true, 1302),
                new PlannedHeal(12.09, 1, 1, 466, true, 1302),
                new PlannedHeal(13.34, 2, 0, 1286, true, 1000836),
                new PlannedHeal(13.34, 2, 6, 1323, true, 1000836),
                new PlannedHeal(13.34, 2, 7, 1331, true, 1000836),
                new PlannedHeal(13.39, 2, 2, 1958, true, 1000836),
                new PlannedHeal(13.47, 2, 3, 1249, true, 1000836),
                new PlannedHeal(13.56, 2, 4, 1295, true, 1000836),
                new PlannedHeal(13.56, 2, 5, 1334, true, 1000836),
                new PlannedHeal(13.61, 2, 1, 1319, true, 1000836),
                new PlannedHeal(13.70, -1, 5, 1749, false, 802, 2, -0.76),
                new PlannedHeal(14.85, 6, 6, 321, true, 1302),
                new PlannedHeal(15.07, 4, 4, 322, true, 1302),
                new PlannedHeal(15.07, 5, 5, 323, true, 1302),
                new PlannedHeal(15.12, 1, 1, 466, true, 1302),
                new PlannedHeal(16.32, 2, 0, 1312, true, 1000836),
                new PlannedHeal(16.32, 2, 7, 1256, true, 1000836),
                new PlannedHeal(16.46, 2, 3, 1266, true, 1000836),
                new PlannedHeal(16.59, 2, 1, 1279, true, 1000836),
                new PlannedHeal(16.90, -1, 5, 1678, false, 802, 2, 2.45),
                new PlannedHeal(17.84, 6, 6, 321, true, 1302),
                new PlannedHeal(17.97, 3, 3, 293, true, 1302),
                new PlannedHeal(18.06, 4, 4, 322, true, 1302),
                new PlannedHeal(18.06, 5, 5, 323, true, 1302),
                new PlannedHeal(18.10, 1, 1, 466, true, 1302),
                new PlannedHeal(19.04, 3, 0, 1272, true, 1001944),
                new PlannedHeal(19.04, 3, 1, 2063, true, 1001944),
                new PlannedHeal(19.04, 3, 2, 1270, true, 1001944),
                new PlannedHeal(19.04, 3, 7, 1274, true, 1001944),
                new PlannedHeal(19.49, 3, 0, 1301, true, 1001944),
                new PlannedHeal(19.49, 3, 1, 1272, true, 1001944),
                new PlannedHeal(19.49, 3, 2, 1265, true, 1001944),
                new PlannedHeal(19.49, 3, 7, 1259, true, 1001944),
                new PlannedHeal(20.33, -1, 1, 1677, false, 802, 3, 1.25),
                new PlannedHeal(20.82, 0, 0, 467, true, 1302),
                new PlannedHeal(20.82, 6, 6, 321, true, 1302),
                new PlannedHeal(20.91, 2, 2, 294, true, 1302),
                new PlannedHeal(20.96, 3, 3, 293, true, 1302),
                new PlannedHeal(21.05, 4, 4, 322, true, 1302),
                new PlannedHeal(21.05, 5, 5, 323, true, 1302),
                new PlannedHeal(21.09, 1, 1, 466, true, 1302),
                new PlannedHeal(22.47, 3, 0, 1315, true, 1001944),
                new PlannedHeal(22.47, 3, 1, 1278, true, 1001944),
                new PlannedHeal(22.47, 3, 2, 1261, true, 1001944),
                new PlannedHeal(22.47, 3, 3, 2007, true, 1001944),
                new PlannedHeal(22.47, 3, 7, 1294, true, 1001944),
                new PlannedHeal(23.54, -1, 3, 1696, false, 802, 4, -0.18),
                new PlannedHeal(23.85, 0, 0, 467, true, 1302),
                new PlannedHeal(23.85, 6, 6, 321, true, 1302),
                new PlannedHeal(23.85, 7, 7, 292, true, 1302),
                new PlannedHeal(23.90, 2, 2, 294, true, 1302),
                new PlannedHeal(23.99, 3, 3, 293, true, 1302),
                new PlannedHeal(24.08, 4, 4, 322, true, 1302),
                new PlannedHeal(24.08, 5, 5, 323, true, 1302),
                new PlannedHeal(25.46, 3, 0, 2034, true, 1001944),
                new PlannedHeal(25.46, 3, 1, 1291, true, 1001944),
                new PlannedHeal(25.46, 3, 2, 1298, true, 1001944),
                new PlannedHeal(25.46, 3, 3, 2007, true, 1001944),
                new PlannedHeal(25.46, 3, 4, 2041, true, 1001944),
                new PlannedHeal(25.46, 3, 5, 1286, true, 1001944),
                new PlannedHeal(25.46, 3, 6, 1244, true, 1001944),
                new PlannedHeal(25.46, 3, 7, 1298, true, 1001944),
                new PlannedHeal(26.84, 0, 0, 2893, false, 7388, 4, 3.12),
                new PlannedHeal(26.84, 6, 6, 321, true, 1302),
                new PlannedHeal(26.84, 7, 7, 292, true, 1302),
                new PlannedHeal(26.89, 2, 2, 294, true, 1302),
                new PlannedHeal(26.89, 3, 3, 4102, false, 186, 4, 3.17),
                new PlannedHeal(26.98, 0, 2, 4671, false, 7388, 4, 3.26),
                new PlannedHeal(27.02, 3, 5, 2499, false, 186, 4, 3.30),
                new PlannedHeal(27.06, 4, 4, 322, true, 1302),
                new PlannedHeal(27.06, 5, 5, 323, true, 1302),
                new PlannedHeal(27.11, 0, 4, 2772, false, 7388, 4, 3.39),
                new PlannedHeal(27.11, 1, 1, 466, true, 1302),
                new PlannedHeal(27.16, -1, 6, 1696, false, 802, 4, 3.44),
                new PlannedHeal(27.16, 3, 6, 4122, false, 186, 4, 3.44),
                new PlannedHeal(27.24, 0, 5, 4483, false, 7388, 4, 3.52),
                new PlannedHeal(27.29, 3, 1, 4206, false, 186, 4, 3.57),
                new PlannedHeal(27.38, 0, 6, 4526, false, 7388, 4, 3.66),
                new PlannedHeal(27.42, 3, 7, 2493, false, 186),
                new PlannedHeal(27.51, 0, 3, 4533, false, 7388),
                new PlannedHeal(27.56, 3, 2, 4031, false, 186),
                new PlannedHeal(27.65, 0, 7, 4531, false, 7388),
                new PlannedHeal(27.69, 3, 0, 2516, false, 186),
                new PlannedHeal(27.78, 0, 1, 2866, false, 7388),
                new PlannedHeal(27.82, 3, 4, 2577, false, 186),
            });

        /// <summary>
        /// 配置 E 的 P1A（開怪 → 限制器減檔）：那一場 113.63 秒。出招 10 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1A_E = new IncomingPhase(1, 1.49, // 出招間隔（秒）
            new uint[] { 18808, 18809, 19278, 18462, 18869 }, // 不算出招：普攻（有生命活水）、普攻（活水之手）、普攻（狩獵人偶）、污染蒸氣、萬變水波（本體）
            new double[] { 11.25, 19.31, 35.56, 37.52, 42.81, 56.67, 70.07, 89.20, 91.74, 108.92 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 0, 0, 1191, 14.6f, 0), // MT → MT 鐵壁
                new PlannedStatus(0.00, 0, 0, 1832, 14.1f, 0), // MT → MT 偽裝
                new PlannedStatus(0.00, 3, 0, 297, 30.0f, 0, 4548), // H2 → MT 鼓舞
                new PlannedStatus(0.00, 3, 1, 297, 30.0f, 0, 2830), // H2 → ST 鼓舞
                new PlannedStatus(0.00, 3, 2, 297, 30.0f, 0, 2880), // H2 → H1 鼓舞
                new PlannedStatus(0.00, 3, 3, 297, 30.0f, 0, 2797), // H2 → H2 鼓舞
                new PlannedStatus(0.00, 3, 4, 297, 30.0f, 0, 2733), // H2 → D1 鼓舞
                new PlannedStatus(0.00, 3, 5, 297, 30.0f, 0, 4568), // H2 → D2 鼓舞
                new PlannedStatus(0.00, 3, 6, 297, 30.0f, 0, 2728), // H2 → D3 鼓舞
                new PlannedStatus(0.00, 3, 7, 297, 30.0f, 0, 2802), // H2 → D4 鼓舞
                new PlannedStatus(3.46, 0, 0, 1898, 30.0f, 0, 3070), // MT → MT 殘暴彈
                new PlannedStatus(7.82, 1, 0, 1178, 7.0f, 0, 11539), // ST → MT 至黑之夜
                new PlannedStatus(9.47, 0, -1, 1193, 10.0f, 0, 0, 1, -1.78), // MT → 首領 雪仇
                new PlannedStatus(10.00, 0, 0, 1840, 7.0f, 0, 0, 1, -1.25), // MT → MT 石之心（等級 80）
                new PlannedStatus(11.38, 3, 0, 299, 2.9f, 0, 0, 1, 0.13), // H2 → MT 野戰治療陣
                new PlannedStatus(11.38, 3, 1, 299, 2.9f, 0, 0, 1, 0.13), // H2 → ST 野戰治療陣
                new PlannedStatus(11.38, 3, 2, 299, 2.9f, 0, 0, 1, 0.13), // H2 → H1 野戰治療陣
                new PlannedStatus(11.38, 3, 3, 299, 2.9f, 0, 0, 1, 0.13), // H2 → H2 野戰治療陣
                new PlannedStatus(11.38, 3, 4, 299, 2.9f, 0, 0, 1, 0.13), // H2 → D1 野戰治療陣
                new PlannedStatus(11.38, 3, 5, 299, 2.9f, 0, 0, 1, 0.13), // H2 → D2 野戰治療陣
                new PlannedStatus(11.38, 3, 6, 299, 2.9f, 0, 0, 1, 0.13), // H2 → D3 野戰治療陣
                new PlannedStatus(11.38, 3, 7, 299, 2.9f, 0, 0, 1, 0.13), // H2 → D4 野戰治療陣
                new PlannedStatus(12.01, 7, -1, 1203, 10.0f, 0, 0, 1, 0.76), // D4 → 首領 昏亂
                new PlannedStatus(14.33, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(14.33, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(14.33, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(14.33, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(14.33, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(14.33, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(14.33, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(14.33, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(17.35, 3, 0, 299, 3.0f, 0, 0, 2, -1.96), // H2 → MT 野戰治療陣
                new PlannedStatus(17.35, 3, 1, 299, 3.0f, 0, 0, 2, -1.96), // H2 → ST 野戰治療陣
                new PlannedStatus(17.35, 3, 2, 299, 3.0f, 0, 0, 2, -1.96), // H2 → H1 野戰治療陣
                new PlannedStatus(17.35, 3, 3, 299, 3.0f, 0, 0, 2, -1.96), // H2 → H2 野戰治療陣
                new PlannedStatus(17.35, 3, 4, 299, 3.0f, 0, 0, 2, -1.96), // H2 → D1 野戰治療陣
                new PlannedStatus(17.35, 3, 5, 299, 3.0f, 0, 0, 2, -1.96), // H2 → D2 野戰治療陣
                new PlannedStatus(17.35, 3, 6, 299, 3.0f, 0, 0, 2, -1.96), // H2 → D3 野戰治療陣
                new PlannedStatus(17.35, 3, 7, 299, 3.0f, 0, 0, 2, -1.96), // H2 → D4 野戰治療陣
                new PlannedStatus(20.34, 0, 0, 1898, 30.0f, 0, 2003, 2, 1.02), // MT → MT 殘暴彈
                new PlannedStatus(20.34, 3, 0, 299, 3.0f, 0, 0, 2, 1.02), // H2 → MT 野戰治療陣
                new PlannedStatus(20.34, 3, 1, 299, 3.0f, 0, 0, 2, 1.02), // H2 → ST 野戰治療陣
                new PlannedStatus(20.34, 3, 2, 299, 3.0f, 0, 0, 2, 1.02), // H2 → H1 野戰治療陣
                new PlannedStatus(20.34, 3, 3, 299, 3.0f, 0, 0, 2, 1.02), // H2 → H2 野戰治療陣
                new PlannedStatus(20.34, 3, 4, 299, 3.0f, 0, 0, 2, 1.02), // H2 → D1 野戰治療陣
                new PlannedStatus(20.34, 3, 5, 299, 3.0f, 0, 0, 2, 1.02), // H2 → D2 野戰治療陣
                new PlannedStatus(20.34, 3, 6, 299, 3.0f, 0, 0, 2, 1.02), // H2 → D3 野戰治療陣
                new PlannedStatus(20.34, 3, 7, 299, 3.0f, 0, 0, 2, 1.02), // H2 → D4 野戰治療陣
                new PlannedStatus(22.78, 1, 0, 1178, 7.0f, 0, 11539), // ST → MT 至黑之夜
                new PlannedStatus(23.32, 3, 0, 299, 5.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(23.32, 3, 1, 299, 5.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(23.32, 3, 2, 299, 5.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(23.32, 3, 3, 299, 5.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(23.32, 3, 4, 299, 5.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(23.32, 3, 5, 299, 5.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(23.32, 3, 6, 299, 5.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(23.32, 3, 7, 299, 5.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(23.76, 2, 0, 1218, 15.0f, 0, 5735), // H1 → MT 神祝禱
                new PlannedStatus(25.10, 3, 0, 297, 30.0f, 0, 3808), // H2 → MT 鼓舞
                new PlannedStatus(25.10, 3, 1, 297, 30.0f, 0, 3675), // H2 → ST 鼓舞
                new PlannedStatus(25.10, 3, 2, 297, 30.0f, 0, 3675), // H2 → H1 鼓舞
                new PlannedStatus(25.10, 3, 3, 297, 30.0f, 0, 3816), // H2 → H2 鼓舞
                new PlannedStatus(25.10, 3, 4, 297, 30.0f, 0, 3770), // H2 → D1 鼓舞
                new PlannedStatus(25.10, 3, 5, 297, 30.0f, 0, 3631), // H2 → D2 鼓舞
                new PlannedStatus(25.10, 3, 6, 297, 30.0f, 0, 3728), // H2 → D3 鼓舞
                new PlannedStatus(25.10, 3, 7, 297, 30.0f, 0, 3819), // H2 → D4 鼓舞
                new PlannedStatus(27.81, 6, 6, 168, 20.0f, 0, 8762), // D3 → D3 魔罩
                new PlannedStatus(32.44, 0, 0, 1898, 30.0f, 0, 1797), // MT → MT 殘暴彈
                new PlannedStatus(33.78, 0, 0, 1836, 10.0f, 0, 0, 3, -1.78), // MT → MT 超火流星
                new PlannedStatus(36.00, 2, 0, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → MT 節制
                new PlannedStatus(36.00, 2, 1, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → ST 節制
                new PlannedStatus(36.00, 2, 2, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → H1 節制
                new PlannedStatus(36.00, 2, 3, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → H2 節制
                new PlannedStatus(36.00, 2, 4, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → D1 節制
                new PlannedStatus(36.00, 2, 5, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → D2 節制
                new PlannedStatus(36.00, 2, 6, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → D3 節制
                new PlannedStatus(36.00, 2, 7, 1873, 2.6f, 0, 0, 3, 0.44), // H1 → D4 節制
                new PlannedStatus(38.58, 2, 0, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → MT 節制
                new PlannedStatus(38.58, 2, 1, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → ST 節制
                new PlannedStatus(38.58, 2, 2, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → H1 節制
                new PlannedStatus(38.58, 2, 3, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → H2 節制
                new PlannedStatus(38.58, 2, 4, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → D1 節制
                new PlannedStatus(38.58, 2, 5, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → D2 節制
                new PlannedStatus(38.58, 2, 6, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → D3 節制
                new PlannedStatus(38.58, 2, 7, 1873, 3.0f, 0, 0, 4, 1.07), // H1 → D4 節制
                new PlannedStatus(40.50, 3, 3, 297, 30.0f, 0, 0, 4, 2.98), // H2 → H2 鼓舞
                new PlannedStatus(40.50, 3, 3, 1918, 30.0f, 0, 1034, 4, 2.98), // H2 → H2 激勵
                new PlannedStatus(41.57, 2, 0, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → MT 節制
                new PlannedStatus(41.57, 2, 1, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → ST 節制
                new PlannedStatus(41.57, 2, 2, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → H1 節制
                new PlannedStatus(41.57, 2, 3, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → H2 節制
                new PlannedStatus(41.57, 2, 4, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → D1 節制
                new PlannedStatus(41.57, 2, 5, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → D2 節制
                new PlannedStatus(41.57, 2, 6, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → D3 節制
                new PlannedStatus(41.57, 2, 7, 1873, 3.0f, 0, 0, 5, -1.25), // H1 → D4 節制
                new PlannedStatus(42.06, 3, 2, 297, 29.0f, 0, 8921, 5, -0.76), // H2 → H1 鼓舞
                new PlannedStatus(42.19, 3, 4, 297, 29.0f, 0, 8921, 5, -0.62), // H2 → D1 鼓舞
                new PlannedStatus(42.32, 3, 6, 297, 29.0f, 0, 8921, 5, -0.49), // H2 → D3 鼓舞
                new PlannedStatus(42.41, 3, 0, 299, 4.9f, 0, 0, 5, -0.40), // H2 → MT 野戰治療陣
                new PlannedStatus(42.41, 3, 1, 299, 4.9f, 0, 0, 5, -0.40), // H2 → ST 野戰治療陣
                new PlannedStatus(42.41, 3, 2, 299, 2.1f, 0, 0, 5, -0.40), // H2 → H1 野戰治療陣
                new PlannedStatus(42.41, 3, 3, 299, 4.9f, 0, 0, 5, -0.40), // H2 → H2 野戰治療陣
                new PlannedStatus(42.41, 3, 4, 299, 2.1f, 0, 0, 5, -0.40), // H2 → D1 野戰治療陣
                new PlannedStatus(42.41, 3, 6, 299, 4.9f, 0, 0, 5, -0.40), // H2 → D3 野戰治療陣
                new PlannedStatus(42.41, 3, 7, 299, 4.9f, 0, 0, 5, -0.40), // H2 → D4 野戰治療陣
                new PlannedStatus(42.46, 3, 5, 297, 29.0f, 0, 8921, 5, -0.36), // H2 → D2 鼓舞
                new PlannedStatus(42.59, 3, 7, 297, 29.0f, 0, 0, 5, -0.22), // H2 → D4 鼓舞
                new PlannedStatus(42.72, 3, 0, 297, 29.0f, 0, 8921, 5, -0.09), // H2 → MT 鼓舞
                new PlannedStatus(42.86, 3, 1, 297, 29.0f, 0, 8921, 5, 0.04), // H2 → ST 鼓舞
                new PlannedStatus(43.39, 1, 1, 1894, 15.0f, 0, 0, 5, 0.58), // ST → ST 暗黑布道
                new PlannedStatus(43.48, 0, 0, 1839, 15.0f, 0, 0, 5, 0.67), // MT → MT 光之心
                new PlannedStatus(43.53, 1, 0, 1894, 15.0f, 0, 0, 5, 0.71), // ST → MT 暗黑布道
                new PlannedStatus(43.61, 0, 1, 1839, 15.0f, 0, 0, 5, 0.80), // MT → ST 光之心
                new PlannedStatus(43.66, 1, 4, 1894, 15.0f, 0, 0, 5, 0.84), // ST → D1 暗黑布道
                new PlannedStatus(43.75, 0, 4, 1839, 15.0f, 0, 0, 5, 0.93), // MT → D1 光之心
                new PlannedStatus(43.79, 1, 3, 1894, 15.0f, 0, 0, 5, 0.98), // ST → H2 暗黑布道
                new PlannedStatus(43.88, 0, 3, 1839, 15.0f, 0, 0, 5, 1.07), // MT → H2 光之心
                new PlannedStatus(43.93, 1, 2, 1894, 15.0f, 0, 0, 5, 1.11), // ST → H1 暗黑布道
                new PlannedStatus(44.02, 0, 7, 1839, 15.0f, 0, 0, 5, 1.20), // MT → D4 光之心
                new PlannedStatus(44.06, 1, 7, 1894, 15.0f, 0, 0, 5, 1.25), // ST → D4 暗黑布道
                new PlannedStatus(44.15, 0, 2, 1839, 15.0f, 0, 0, 5, 1.33), // MT → H1 光之心
                new PlannedStatus(44.19, 1, 6, 1894, 15.0f, 0, 0, 5, 1.38), // ST → D3 暗黑布道
                new PlannedStatus(44.28, 0, 6, 1839, 15.0f, 0, 0, 5, 1.47), // MT → D3 光之心
                new PlannedStatus(44.33, 1, 5, 1894, 15.0f, 0, 0, 5, 1.51), // ST → D2 暗黑布道
                new PlannedStatus(44.42, 0, 5, 1839, 15.0f, 0, 0, 5, 1.60), // MT → D2 光之心
                new PlannedStatus(44.55, 2, 0, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → MT 節制
                new PlannedStatus(44.55, 2, 1, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → ST 節制
                new PlannedStatus(44.55, 2, 2, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → H1 節制
                new PlannedStatus(44.55, 2, 3, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → H2 節制
                new PlannedStatus(44.55, 2, 4, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → D1 節制
                new PlannedStatus(44.55, 2, 5, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → D2 節制
                new PlannedStatus(44.55, 2, 6, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → D3 節制
                new PlannedStatus(44.55, 2, 7, 1873, 3.0f, 0, 0, 5, 1.74), // H1 → D4 節制
                new PlannedStatus(44.55, 3, 2, 299, 2.8f, 0, 0, 5, 1.74), // H2 → H1 野戰治療陣
                new PlannedStatus(44.55, 3, 4, 299, 2.8f, 0, 0, 5, 1.74), // H2 → D1 野戰治療陣
                new PlannedStatus(47.36, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(47.36, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(47.36, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(47.36, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(47.36, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(47.36, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(47.36, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(47.58, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(47.58, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(47.58, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(47.58, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(47.58, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(47.58, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(47.58, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(47.58, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(48.16, 1, 1, 747, 15.0f, 0), // ST → ST 暗影牆（等級 80）
                new PlannedStatus(48.78, 0, 0, 1834, 15.0f, 0), // MT → MT 星雲（等級 80）
                new PlannedStatus(50.34, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(50.34, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(50.34, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(50.34, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(50.34, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(50.34, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(50.34, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(50.34, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(50.57, 2, 0, 1873, 3.0f, 0), // H1 → MT 節制
                new PlannedStatus(50.57, 2, 1, 1873, 3.0f, 0), // H1 → ST 節制
                new PlannedStatus(50.57, 2, 2, 1873, 3.0f, 0), // H1 → H1 節制
                new PlannedStatus(50.57, 2, 3, 1873, 3.0f, 0), // H1 → H2 節制
                new PlannedStatus(50.57, 2, 4, 1873, 3.0f, 0), // H1 → D1 節制
                new PlannedStatus(50.57, 2, 5, 1873, 3.0f, 0), // H1 → D2 節制
                new PlannedStatus(50.57, 2, 6, 1873, 3.0f, 0), // H1 → D3 節制
                new PlannedStatus(50.57, 2, 7, 1873, 3.0f, 0), // H1 → D4 節制
                new PlannedStatus(50.92, 1, 1, 1178, 7.0f, 0, 11652), // ST → ST 至黑之夜
                new PlannedStatus(53.33, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(53.33, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(53.33, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(53.33, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(53.33, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(53.33, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(53.33, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(53.33, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(53.37, 0, 0, 1840, 7.0f, 0), // MT → MT 石之心（等級 80）
                new PlannedStatus(53.55, 2, 0, 1873, 5.0f, 0), // H1 → MT 節制
                new PlannedStatus(53.55, 2, 1, 1873, 5.0f, 0), // H1 → ST 節制
                new PlannedStatus(53.55, 2, 2, 1873, 5.0f, 0), // H1 → H1 節制
                new PlannedStatus(53.55, 2, 3, 1873, 5.0f, 0), // H1 → H2 節制
                new PlannedStatus(53.55, 2, 4, 1873, 5.0f, 0), // H1 → D1 節制
                new PlannedStatus(53.55, 2, 5, 1873, 5.0f, 0), // H1 → D2 節制
                new PlannedStatus(53.55, 2, 6, 1873, 5.0f, 0), // H1 → D3 節制
                new PlannedStatus(53.55, 2, 7, 1873, 5.0f, 0), // H1 → D4 節制
                new PlannedStatus(56.36, 3, 0, 299, 5.0f, 0, 0, 6, -0.31), // H2 → MT 野戰治療陣
                new PlannedStatus(56.36, 3, 1, 299, 5.0f, 0, 0, 6, -0.31), // H2 → ST 野戰治療陣
                new PlannedStatus(56.36, 3, 2, 299, 5.0f, 0, 0, 6, -0.31), // H2 → H1 野戰治療陣
                new PlannedStatus(56.36, 3, 3, 299, 5.0f, 0, 0, 6, -0.31), // H2 → H2 野戰治療陣
                new PlannedStatus(56.36, 3, 4, 299, 5.0f, 0, 0, 6, -0.31), // H2 → D1 野戰治療陣
                new PlannedStatus(56.36, 3, 5, 299, 5.0f, 0, 0, 6, -0.31), // H2 → D2 野戰治療陣
                new PlannedStatus(56.36, 3, 6, 299, 5.0f, 0, 0, 6, -0.31), // H2 → D3 野戰治療陣
                new PlannedStatus(56.36, 3, 7, 299, 5.0f, 0, 0, 6, -0.31), // H2 → D4 野戰治療陣
                new PlannedStatus(64.15, 3, 0, 297, 30.0f, 0, 2753), // H2 → MT 鼓舞
                new PlannedStatus(64.15, 3, 1, 297, 30.0f, 0, 2800), // H2 → ST 鼓舞
                new PlannedStatus(64.15, 3, 2, 297, 30.0f, 0, 2852), // H2 → H1 鼓舞
                new PlannedStatus(64.15, 3, 3, 297, 30.0f, 0, 2831), // H2 → H2 鼓舞
                new PlannedStatus(64.15, 3, 4, 297, 30.0f, 0, 2761), // H2 → D1 鼓舞
                new PlannedStatus(64.15, 3, 5, 297, 30.0f, 0, 2758), // H2 → D2 鼓舞
                new PlannedStatus(64.15, 3, 6, 297, 30.0f, 0, 4465), // H2 → D3 鼓舞
                new PlannedStatus(64.15, 3, 7, 297, 30.0f, 0, 2780), // H2 → D4 鼓舞
                new PlannedStatus(68.82, 1, -1, 1193, 10.0f, 0, 0, 7, -1.25), // ST → 首領 雪仇
                new PlannedStatus(68.95, 1, -1, 1193, 10.0f, 0, 0, 7, -1.11), // ST → 首領 雪仇
                new PlannedStatus(70.69, 1, 1, 1191, 20.0f, 0, 0, 7, 0.62), // ST → ST 鐵壁
                new PlannedStatus(73.23, 1, 1, 1178, 7.0f, 0, 11652), // ST → ST 至黑之夜
                new PlannedStatus(74.39, 3, 3, 317, 20.0f, 0), // H2 → H2 異想的幻光
                new PlannedStatus(74.52, 3, 5, 317, 20.0f, 0), // H2 → D2 異想的幻光
                new PlannedStatus(74.65, 3, 7, 317, 20.0f, 0), // H2 → D4 異想的幻光
                new PlannedStatus(74.79, 3, 2, 317, 20.0f, 0), // H2 → H1 異想的幻光
                new PlannedStatus(74.92, 3, 0, 317, 20.0f, 0), // H2 → MT 異想的幻光
                new PlannedStatus(75.06, 3, 6, 317, 20.0f, 0), // H2 → D3 異想的幻光
                new PlannedStatus(75.19, 3, 4, 317, 20.0f, 0), // H2 → D1 異想的幻光
                new PlannedStatus(75.32, 3, 1, 317, 20.0f, 0), // H2 → ST 異想的幻光
                new PlannedStatus(77.55, 5, 0, 1826, 16.2f, 0), // D2 → MT 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 1, 1826, 16.5f, 0), // D2 → ST 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 2, 1826, 15.8f, 0), // D2 → H1 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 3, 1826, 15.9f, 0), // D2 → H2 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 4, 1826, 16.1f, 0), // D2 → D1 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 5, 1826, 15.5f, 0), // D2 → D2 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 6, 1826, 16.3f, 0), // D2 → D3 防守之桑巴（等級 80）
                new PlannedStatus(77.55, 5, 7, 1826, 15.7f, 0), // D2 → D4 防守之桑巴（等級 80）
                new PlannedStatus(78.53, 3, 3, 1917, 30.0f, 0, 1930), // H2 → H2 炽天的幕帘
                new PlannedStatus(79.60, 3, 0, 1917, 30.0f, 0), // H2 → MT 炽天的幕帘
                new PlannedStatus(79.60, 3, 1, 1917, 30.0f, 0, 3270), // H2 → ST 炽天的幕帘
                new PlannedStatus(79.60, 3, 2, 1917, 30.0f, 0, 5193), // H2 → H1 炽天的幕帘
                new PlannedStatus(79.60, 3, 4, 1917, 30.0f, 0, 3307), // H2 → D1 炽天的幕帘
                new PlannedStatus(79.60, 3, 5, 1917, 30.0f, 0, 5168), // H2 → D2 炽天的幕帘
                new PlannedStatus(79.60, 3, 6, 1917, 30.0f, 0, 5404), // H2 → D3 炽天的幕帘
                new PlannedStatus(79.60, 3, 7, 1917, 30.0f, 0, 3274), // H2 → D4 炽天的幕帘
                new PlannedStatus(79.73, 3, 0, 299, 3.6f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(79.73, 3, 3, 299, 3.6f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(79.73, 3, 6, 299, 3.6f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(79.73, 3, 1, 299, 3.6f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(79.73, 3, 2, 299, 3.6f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(79.73, 3, 4, 299, 3.6f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(79.73, 3, 5, 299, 3.6f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(79.73, 3, 7, 299, 3.6f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(80.62, 2, 2, 1219, 10.0f, 0), // H1 → H1 全大赦（告解）
                new PlannedStatus(80.75, 0, 0, 1840, 7.0f, 0), // MT → MT 石之心（等級 80）
                new PlannedStatus(80.75, 2, 7, 1219, 10.0f, 0), // H1 → D4 全大赦（告解）
                new PlannedStatus(80.89, 2, 3, 1219, 10.0f, 0), // H1 → H2 全大赦（告解）
                new PlannedStatus(81.02, 2, 5, 1219, 10.0f, 0), // H1 → D2 全大赦（告解）
                new PlannedStatus(81.15, 2, 4, 1219, 10.0f, 0), // H1 → D1 全大赦（告解）
                new PlannedStatus(81.29, 2, 6, 1219, 10.0f, 0), // H1 → D3 全大赦（告解）
                new PlannedStatus(81.42, 2, 0, 1219, 10.0f, 0), // H1 → MT 全大赦（告解）
                new PlannedStatus(81.51, 1, 1, 746, 10.0f, 0), // ST → ST 棄明投暗
                new PlannedStatus(81.55, 2, 1, 1219, 10.0f, 0), // H1 → ST 全大赦（告解）
                new PlannedStatus(82.22, 3, 4, 1917, 30.0f, 0), // H2 → D1 炽天的幕帘
                new PlannedStatus(82.36, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(82.49, 0, -1, 1193, 10.0f, 0), // MT → 首領 雪仇
                new PlannedStatus(83.34, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(83.34, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(83.34, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(83.34, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(83.34, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(83.34, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(83.34, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(83.34, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(83.69, 4, -1, 1195, 10.0f, 0), // D1 → 首領 牽制
                new PlannedStatus(84.80, 0, 0, 1832, 20.0f, 0), // MT → MT 偽裝
                new PlannedStatus(85.33, 0, 0, 1191, 20.0f, 0), // MT → MT 鐵壁
                new PlannedStatus(86.09, 3, 7, 1917, 30.0f, 0, 1938), // H2 → D4 炽天的幕帘
                new PlannedStatus(86.36, 3, 0, 299, 3.0f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(86.36, 3, 1, 299, 3.0f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(86.36, 3, 2, 299, 3.0f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(86.36, 3, 3, 299, 3.0f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(86.36, 3, 4, 299, 3.0f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(86.36, 3, 5, 299, 3.0f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(86.36, 3, 6, 299, 3.0f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(86.36, 3, 7, 299, 3.0f, 0), // H2 → D4 野戰治療陣
                new PlannedStatus(87.69, 3, 0, 1917, 30.0f, 0, 4678, 8, -1.51), // H2 → MT 炽天的幕帘
                new PlannedStatus(87.69, 3, 1, 1917, 30.0f, 0, 3019, 8, -1.51), // H2 → ST 炽天的幕帘
                new PlannedStatus(87.69, 3, 2, 1917, 30.0f, 0, 4807, 8, -1.51), // H2 → H1 炽天的幕帘
                new PlannedStatus(87.69, 3, 3, 1917, 30.0f, 0, 3008, 8, -1.51), // H2 → H2 炽天的幕帘
                new PlannedStatus(87.69, 3, 4, 1917, 30.0f, 0, 2915, 8, -1.51), // H2 → D1 炽天的幕帘
                new PlannedStatus(87.69, 3, 5, 1917, 30.0f, 0, 3039, 8, -1.51), // H2 → D2 炽天的幕帘
                new PlannedStatus(87.69, 3, 6, 1917, 30.0f, 0, 2890, 8, -1.51), // H2 → D3 炽天的幕帘
                new PlannedStatus(87.69, 3, 7, 1917, 30.0f, 0, 3025, 8, -1.51), // H2 → D4 炽天的幕帘
                new PlannedStatus(88.54, 1, 1, 1178, 7.0f, 0, 11652, 8, -0.67), // ST → ST 至黑之夜
                new PlannedStatus(89.34, 3, 0, 299, 3.0f, 0, 0, 8, 0.13), // H2 → MT 野戰治療陣
                new PlannedStatus(89.34, 3, 1, 299, 3.0f, 0, 0, 8, 0.13), // H2 → ST 野戰治療陣
                new PlannedStatus(89.34, 3, 2, 299, 3.0f, 0, 0, 8, 0.13), // H2 → H1 野戰治療陣
                new PlannedStatus(89.34, 3, 3, 299, 3.0f, 0, 0, 8, 0.13), // H2 → H2 野戰治療陣
                new PlannedStatus(89.34, 3, 4, 299, 3.0f, 0, 0, 8, 0.13), // H2 → D1 野戰治療陣
                new PlannedStatus(89.34, 3, 5, 299, 3.0f, 0, 0, 8, 0.13), // H2 → D2 野戰治療陣
                new PlannedStatus(89.34, 3, 6, 299, 3.0f, 0, 0, 8, 0.13), // H2 → D3 野戰治療陣
                new PlannedStatus(89.34, 3, 7, 299, 3.0f, 0, 0, 8, 0.13), // H2 → D4 野戰治療陣
                new PlannedStatus(90.80, 3, 0, 297, 30.0f, 0, 3347, 9, -0.93), // H2 → MT 鼓舞
                new PlannedStatus(90.80, 3, 1, 297, 30.0f, 0, 3444, 9, -0.93), // H2 → ST 鼓舞
                new PlannedStatus(90.80, 3, 2, 297, 30.0f, 0, 3318, 9, -0.93), // H2 → H1 鼓舞
                new PlannedStatus(90.80, 3, 3, 297, 30.0f, 0, 3306, 9, -0.93), // H2 → H2 鼓舞
                new PlannedStatus(90.80, 3, 4, 297, 30.0f, 0, 3487, 9, -0.93), // H2 → D1 鼓舞
                new PlannedStatus(90.80, 3, 5, 297, 30.0f, 0, 5326, 9, -0.93), // H2 → D2 鼓舞
                new PlannedStatus(90.80, 3, 6, 297, 30.0f, 0, 3291, 9, -0.93), // H2 → D3 鼓舞
                new PlannedStatus(90.80, 3, 7, 297, 30.0f, 0, 5594, 9, -0.93), // H2 → D4 鼓舞
                new PlannedStatus(92.32, 3, 0, 299, 5.0f, 0, 0, 9, 0.58), // H2 → MT 野戰治療陣
                new PlannedStatus(92.32, 3, 1, 299, 5.0f, 0, 0, 9, 0.58), // H2 → ST 野戰治療陣
                new PlannedStatus(92.32, 3, 2, 299, 5.0f, 0, 0, 9, 0.58), // H2 → H1 野戰治療陣
                new PlannedStatus(92.32, 3, 3, 299, 5.0f, 0, 0, 9, 0.58), // H2 → H2 野戰治療陣
                new PlannedStatus(92.32, 3, 4, 299, 5.0f, 0, 0, 9, 0.58), // H2 → D1 野戰治療陣
                new PlannedStatus(92.32, 3, 5, 299, 5.0f, 0, 0, 9, 0.58), // H2 → D2 野戰治療陣
                new PlannedStatus(92.32, 3, 6, 299, 5.0f, 0, 0, 9, 0.58), // H2 → D3 野戰治療陣
                new PlannedStatus(92.32, 3, 7, 299, 5.0f, 0, 0, 9, 0.58), // H2 → D4 野戰治療陣
                new PlannedStatus(93.08, 3, 1, 1917, 30.0f, 0, 1815, 9, 1.34), // H2 → ST 炽天的幕帘
                new PlannedStatus(97.13, 3, 7, 1917, 30.0f, 0, 1739), // H2 → D4 炽天的幕帘
                new PlannedStatus(103.94, 1, 1, 1178, 7.0f, 0, 11652), // ST → ST 至黑之夜
                new PlannedStatus(106.52, 0, 1, 1840, 7.0f, 0), // MT → ST 石之心（等級 80）
                new PlannedStatus(112.44, 4, 4, 1179, 1.2f, 0), // D1 → D1 金剛極意
            },
            new PlannedCast[]
            {
                new PlannedCast(3.46, 0, 16139, -1), // MT 殘暴彈
                new PlannedCast(5.41, 1, 3643, -1), // ST 技能 3643（Carve and Spit）
                new PlannedCast(8.84, 0, 7535, -1), // MT 雪仇
                new PlannedCast(9.38, 0, 16161, 0), // MT 石之心
                new PlannedCast(10.76, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(11.38, 7, 7560, -1), // D4 昏亂
                new PlannedCast(14.01, 1, 3632, -1), // ST 技能 3632（Souleater）
                new PlannedCast(20.34, 0, 16139, -1), // MT 殘暴彈
                new PlannedCast(21.31, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(21.94, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(22.96, 2, 7432, 0), // H1 神祝禱
                new PlannedCast(24.21, 1, 3632, -1), // ST 技能 3632（Souleater）
                new PlannedCast(25.10, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(26.70, 6, 157, 6), // D3 魔罩
                new PlannedCast(31.24, 4, 7542, 4), // D1 技能 7542（Bloodbath）
                new PlannedCast(31.77, 1, 3632, -1), // ST 技能 3632（Souleater）
                new PlannedCast(32.44, 0, 16139, -1), // MT 殘暴彈
                new PlannedCast(33.78, 0, 16152, 0), // MT 超火流星
                new PlannedCast(35.38, 2, 16536, 2), // H1 節制
                new PlannedCast(40.50, 3, 185, 3), // H2 技能 185（Adloquium）
                new PlannedCast(40.85, 2, 140, 0), // H1 技能 140（Benediction）
                new PlannedCast(41.79, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(42.72, 1, 16471, -1), // ST 暗黑布道
                new PlannedCast(42.81, 0, 16160, -1), // MT 光之心
                new PlannedCast(47.54, 1, 3636, 1), // ST 暗影牆
                new PlannedCast(48.25, 0, 16148, 0), // MT 星雲
                new PlannedCast(49.19, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(49.32, 3, 189, 5), // H2 技能 189（Lustrate）
                new PlannedCast(49.81, 2, 3570, 5), // H1 技能 3570（Tetragrammaton）
                new PlannedCast(52.75, 0, 16161, 0), // MT 石之心
                new PlannedCast(59.75, 5, 16015, -1), // D2 技能 16015（Curing Waltz）
                new PlannedCast(61.71, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(62.33, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(64.15, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(67.53, 1, 3643, -1), // ST 技能 3643（Carve and Spit）
                new PlannedCast(68.20, 1, 7535, -1), // ST 雪仇
                new PlannedCast(70.07, 1, 7531, 1), // ST 鐵壁
                new PlannedCast(73.00, 3, 16538, 3), // H2 技能 16538（Fey Illumination）
                new PlannedCast(77.55, 5, 16012, -1), // D2 技能 16012（Shield Samba）
                new PlannedCast(79.11, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(80.13, 0, 16161, 0), // MT 石之心
                new PlannedCast(80.84, 1, 3634, 1), // ST 棄明投暗
                new PlannedCast(81.73, 0, 7535, -1), // MT 雪仇
                new PlannedCast(82.22, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(83.16, 4, 7549, -1), // D1 牽制
                new PlannedCast(84.13, 0, 16140, 0), // MT 偽裝
                new PlannedCast(84.71, 0, 7531, 0), // MT 鐵壁
                new PlannedCast(88.22, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(90.80, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(94.90, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(103.62, 2, 3571, -1), // H1 技能 3571（Assize）
                new PlannedCast(105.90, 0, 16161, 1), // MT 石之心
                new PlannedCast(112.44, 4, 7394, 4), // D1 技能 7394（Riddle of Earth）
            },
            new PlannedHeal[]
            {
                new PlannedHeal(2.92, -1, 0, 1833, false, 802),
                new PlannedHeal(3.72, 0, 0, 190, true, 1302),
                new PlannedHeal(4.52, 0, 0, 3070, false, 16139),
                new PlannedHeal(5.55, 0, 0, 3009, true, 1001835),
                new PlannedHeal(6.70, 0, 0, 461, true, 1302),
                new PlannedHeal(6.84, -1, 0, 1821, false, 802),
                new PlannedHeal(6.88, 1, 1, 8378, false, 3643),
                new PlannedHeal(8.53, 0, 0, 2894, true, 1001835),
                new PlannedHeal(11.38, 3, 0, 1368, true, 1001944),
                new PlannedHeal(11.38, 3, 1, 1406, true, 1001944),
                new PlannedHeal(11.38, 3, 2, 2183, true, 1001944),
                new PlannedHeal(11.38, 3, 3, 1390, true, 1001944),
                new PlannedHeal(11.38, 3, 4, 2282, true, 1001944),
                new PlannedHeal(11.38, 3, 5, 1389, true, 1001944),
                new PlannedHeal(11.38, 3, 6, 2227, true, 1001944),
                new PlannedHeal(11.38, 3, 7, 2233, true, 1001944),
                new PlannedHeal(11.52, 0, 0, 4855, true, 1001835),
                new PlannedHeal(12.72, 0, 0, 461, true, 1302),
                new PlannedHeal(12.90, -1, 0, 1843, false, 802, 1, 0.85),
                new PlannedHeal(14.33, 3, 0, 1375, true, 1001944),
                new PlannedHeal(14.33, 3, 1, 1401, true, 1001944),
                new PlannedHeal(14.33, 3, 2, 2257, true, 1001944),
                new PlannedHeal(14.33, 3, 3, 1404, true, 1001944),
                new PlannedHeal(14.33, 3, 4, 1357, true, 1001944),
                new PlannedHeal(14.33, 3, 5, 2227, true, 1001944),
                new PlannedHeal(14.33, 3, 6, 2240, true, 1001944),
                new PlannedHeal(14.33, 3, 7, 1397, true, 1001944),
                new PlannedHeal(14.55, 0, 0, 2953, true, 1001835),
                new PlannedHeal(15.70, 0, 0, 461, true, 1302),
                new PlannedHeal(16.11, -1, 0, 1777, false, 802),
                new PlannedHeal(17.35, 3, 0, 1411, true, 1001944),
                new PlannedHeal(17.35, 3, 1, 1411, true, 1001944),
                new PlannedHeal(17.35, 3, 2, 1368, true, 1001944),
                new PlannedHeal(17.35, 3, 3, 1371, true, 1001944),
                new PlannedHeal(17.35, 3, 4, 1364, true, 1001944),
                new PlannedHeal(17.35, 3, 5, 2207, true, 1001944),
                new PlannedHeal(17.35, 3, 6, 1432, true, 1001944),
                new PlannedHeal(17.35, 3, 7, 1392, true, 1001944),
                new PlannedHeal(17.53, 0, 0, 4958, true, 1001835),
                new PlannedHeal(18.73, 0, 0, 461, true, 1302),
                new PlannedHeal(19.49, -1, 0, 2951, false, 802, 2, -0.98),
                new PlannedHeal(20.34, 3, 0, 1413, true, 1001944),
                new PlannedHeal(20.34, 3, 1, 1416, true, 1001944),
                new PlannedHeal(20.34, 3, 2, 1365, true, 1001944),
                new PlannedHeal(20.34, 3, 3, 1423, true, 1001944),
                new PlannedHeal(20.34, 3, 4, 1429, true, 1001944),
                new PlannedHeal(20.34, 3, 5, 2217, true, 1001944),
                new PlannedHeal(20.34, 3, 6, 2209, true, 1001944),
                new PlannedHeal(20.34, 3, 7, 1402, true, 1001944),
                new PlannedHeal(20.51, 0, 0, 4519, true, 1001835),
                new PlannedHeal(21.00, 5, 5, 323, true, 1302),
                new PlannedHeal(21.31, 4, 4, 322, true, 1302),
                new PlannedHeal(21.40, 0, 0, 2003, false, 16139, 2, 0.93),
                new PlannedHeal(21.40, 7, 7, 294, true, 1302),
                new PlannedHeal(21.71, 0, 0, 461, true, 1302),
                new PlannedHeal(21.89, 2, 2, 6724, false, 16534, 2, 1.42),
                new PlannedHeal(22.02, 2, 7, 6927, false, 16534, 2, 1.55),
                new PlannedHeal(22.16, 2, 1, 6736, false, 16534, 2, 1.69),
                new PlannedHeal(22.29, 2, 3, 6671, false, 16534, 2, 1.82),
                new PlannedHeal(22.43, 2, 5, 4222, false, 16534, 2, 1.96),
                new PlannedHeal(22.56, 2, 6, 7045, false, 16534, 2, 2.09),
                new PlannedHeal(22.60, 2, 2, 9427, false, 3571, 2, 2.13),
                new PlannedHeal(22.69, 2, 4, 4180, false, 16534, 2, 2.22),
                new PlannedHeal(22.74, 3, 3, 293, true, 1302),
                new PlannedHeal(22.83, 2, 0, 4151, false, 16534),
                new PlannedHeal(22.87, 2, 7, 9063, false, 3571),
                new PlannedHeal(23.01, 2, 2, 294, true, 1302),
                new PlannedHeal(23.05, 1, 1, 466, true, 1302),
                new PlannedHeal(23.14, 2, 1, 9133, false, 3571),
                new PlannedHeal(23.27, 2, 3, 5544, false, 3571),
                new PlannedHeal(23.32, -1, 3, 966, true, 1000315),
                new PlannedHeal(23.32, -1, 4, 949, true, 1000315),
                new PlannedHeal(23.32, -1, 6, 1002, true, 1000315),
                new PlannedHeal(23.32, 3, 0, 1371, true, 1001944),
                new PlannedHeal(23.32, 3, 1, 2243, true, 1001944),
                new PlannedHeal(23.32, 3, 2, 2241, true, 1001944),
                new PlannedHeal(23.32, 3, 3, 2304, true, 1001944),
                new PlannedHeal(23.32, 3, 4, 1388, true, 1001944),
                new PlannedHeal(23.32, 3, 5, 1378, true, 1001944),
                new PlannedHeal(23.32, 3, 6, 1431, true, 1001944),
                new PlannedHeal(23.32, 3, 7, 2261, true, 1001944),
                new PlannedHeal(23.41, 2, 5, 9137, false, 3571),
                new PlannedHeal(23.50, -1, 5, 1394, true, 1000315),
                new PlannedHeal(23.50, -1, 7, 1015, true, 1000315),
                new PlannedHeal(23.50, 6, 6, 292, true, 1302),
                new PlannedHeal(23.54, -1, 0, 1028, true, 1000315),
                new PlannedHeal(23.54, 2, 6, 9208, false, 3571),
                new PlannedHeal(23.59, -1, 1, 1392, true, 1000315),
                new PlannedHeal(23.59, -1, 2, 998, true, 1000315),
                new PlannedHeal(23.67, 2, 4, 5697, false, 3571),
                new PlannedHeal(23.81, 2, 0, 5584, false, 3571),
                new PlannedHeal(23.98, 5, 5, 286, true, 1302),
                new PlannedHeal(24.30, 4, 4, 322, true, 1302),
                new PlannedHeal(24.70, 0, 0, 461, true, 1302),
                new PlannedHeal(25.77, 3, 3, 293, true, 1302),
                new PlannedHeal(26.03, 1, 1, 466, true, 1302),
                new PlannedHeal(26.21, 3, 3, 3319, false, 186),
                new PlannedHeal(26.35, -1, 3, 1027, true, 1000315),
                new PlannedHeal(26.35, -1, 4, 977, true, 1000315),
                new PlannedHeal(26.35, -1, 6, 1032, true, 1000315),
                new PlannedHeal(26.35, 3, 2, 3196, false, 186),
                new PlannedHeal(26.48, -1, 5, 979, true, 1000315),
                new PlannedHeal(26.48, -1, 7, 971, true, 1000315),
                new PlannedHeal(26.48, 3, 6, 3242, false, 186),
                new PlannedHeal(26.52, -1, 0, 1019, true, 1000315),
                new PlannedHeal(26.57, -1, 1, 996, true, 1000315),
                new PlannedHeal(26.57, -1, 2, 1404, true, 1000315),
                new PlannedHeal(26.61, 3, 1, 3196, false, 186),
                new PlannedHeal(26.75, 3, 4, 3279, false, 186),
                new PlannedHeal(26.88, 3, 0, 3312, false, 186),
                new PlannedHeal(27.01, 3, 7, 3321, false, 186),
                new PlannedHeal(27.15, 3, 5, 3158, false, 186),
                new PlannedHeal(27.32, 4, 4, 322, true, 1302),
                new PlannedHeal(29.02, 1, 1, 466, true, 1302),
                new PlannedHeal(29.33, -1, 3, 1004, true, 1000315),
                new PlannedHeal(29.33, -1, 4, 1001, true, 1000315),
                new PlannedHeal(29.33, -1, 6, 954, true, 1000315),
                new PlannedHeal(29.46, -1, 5, 1346, true, 1000315),
                new PlannedHeal(29.46, -1, 7, 1372, true, 1000315),
                new PlannedHeal(29.51, -1, 0, 953, true, 1000315),
                new PlannedHeal(29.55, -1, 1, 1029, true, 1000315),
                new PlannedHeal(29.55, -1, 2, 975, true, 1000315),
                new PlannedHeal(32.04, 1, 1, 466, true, 1302),
                new PlannedHeal(32.35, -1, 3, 1007, true, 1000315),
                new PlannedHeal(32.35, -1, 4, 1024, true, 1000315),
                new PlannedHeal(32.35, -1, 6, 1453, true, 1000315),
                new PlannedHeal(32.40, 1, 1, 5215, false, 3632),
                new PlannedHeal(32.49, -1, 5, 978, true, 1000315),
                new PlannedHeal(32.49, -1, 7, 1003, true, 1000315),
                new PlannedHeal(32.53, -1, 0, 965, true, 1000315),
                new PlannedHeal(32.58, -1, 1, 995, true, 1000315),
                new PlannedHeal(32.58, -1, 2, 989, true, 1000315),
                new PlannedHeal(33.47, 4, 4, 1092, false, 1000084),
                new PlannedHeal(33.51, 0, 0, 1797, false, 16139),
                new PlannedHeal(33.69, 0, 0, 461, true, 1302),
                new PlannedHeal(35.03, 1, 1, 466, true, 1302),
                new PlannedHeal(35.34, -1, 3, 1038, true, 1000315),
                new PlannedHeal(35.34, -1, 4, 1344, true, 1000315),
                new PlannedHeal(35.34, -1, 6, 1379, true, 1000315),
                new PlannedHeal(35.47, -1, 5, 1026, true, 1000315),
                new PlannedHeal(35.47, -1, 7, 965, true, 1000315),
                new PlannedHeal(35.52, -1, 0, 1023, true, 1000315),
                new PlannedHeal(35.56, -1, 1, 1360, true, 1000315),
                new PlannedHeal(35.56, -1, 2, 1036, true, 1000315),
                new PlannedHeal(36.00, 4, 4, 213, false, 1000084, 3, 0.44),
                new PlannedHeal(36.18, 4, 4, 759, false, 1000084, 3, 0.62),
                new PlannedHeal(36.72, 0, 0, 461, true, 1302),
                new PlannedHeal(38.05, 1, 1, 466, true, 1302),
                new PlannedHeal(38.32, -1, 3, 1034, true, 1000315),
                new PlannedHeal(38.32, -1, 4, 1365, true, 1000315),
                new PlannedHeal(38.32, -1, 6, 948, true, 1000315),
                new PlannedHeal(38.50, -1, 5, 964, true, 1000315),
                new PlannedHeal(38.50, -1, 7, 1031, true, 1000315),
                new PlannedHeal(38.54, -1, 0, 988, true, 1000315),
                new PlannedHeal(38.58, -1, 1, 985, true, 1000315),
                new PlannedHeal(38.58, -1, 2, 955, true, 1000315),
                new PlannedHeal(39.07, 4, 4, 182, false, 1000084, 4, 1.56),
                new PlannedHeal(39.65, 4, 4, 1722, false, 1000084, 4, 2.13),
                new PlannedHeal(39.69, 0, 0, 461, true, 1302),
                new PlannedHeal(40.76, 3, 3, 293, true, 1302),
                new PlannedHeal(40.99, 2, 2, 294, true, 1302),
                new PlannedHeal(41.03, 1, 1, 466, true, 1302),
                new PlannedHeal(41.17, 4, 4, 181, false, 1000084, 4, 3.65),
                new PlannedHeal(41.34, -1, 3, 967, true, 1000315),
                new PlannedHeal(41.34, -1, 4, 1402, true, 1000315),
                new PlannedHeal(41.34, -1, 6, 975, true, 1000315),
                new PlannedHeal(41.34, 4, 4, 784, false, 1000084, 4, 3.83),
                new PlannedHeal(41.48, -1, 5, 1040, true, 1000315),
                new PlannedHeal(41.48, -1, 7, 1035, true, 1000315),
                new PlannedHeal(41.48, 3, 3, 7137, false, 185),
                new PlannedHeal(41.52, -1, 0, 966, true, 1000315),
                new PlannedHeal(41.52, 2, 0, 46158, false, 140),
                new PlannedHeal(41.52, 6, 6, 292, true, 1302),
                new PlannedHeal(41.57, -1, 1, 1016, true, 1000315),
                new PlannedHeal(41.57, -1, 2, 1324, true, 1000315),
                new PlannedHeal(42.01, 5, 5, 323, true, 1302),
                new PlannedHeal(42.32, 4, 4, 322, true, 1302),
                new PlannedHeal(42.41, 3, 0, 2002, true, 1001944),
                new PlannedHeal(42.41, 3, 1, 1988, true, 1001944),
                new PlannedHeal(42.41, 3, 2, 1261, true, 1001944),
                new PlannedHeal(42.41, 3, 3, 1296, true, 1001944),
                new PlannedHeal(42.41, 3, 4, 1261, true, 1001944),
                new PlannedHeal(42.41, 3, 6, 1279, true, 1001944),
                new PlannedHeal(42.41, 3, 7, 2065, true, 1001944),
                new PlannedHeal(42.41, 7, 7, 295, true, 1302),
                new PlannedHeal(43.21, 4, 4, 220, false, 1000084, 5, -0.40),
                new PlannedHeal(43.35, 4, 4, 896, false, 1000084, 5, -0.27),
                new PlannedHeal(44.02, 1, 1, 466, true, 1302),
                new PlannedHeal(44.33, 3, 0, 1226, true, 1001944),
                new PlannedHeal(44.33, 3, 1, 1275, true, 1001944),
                new PlannedHeal(44.33, 3, 2, 1287, true, 1001944),
                new PlannedHeal(44.33, 3, 3, 1228, true, 1001944),
                new PlannedHeal(44.33, 3, 4, 1275, true, 1001944),
                new PlannedHeal(44.33, 3, 6, 1266, true, 1001944),
                new PlannedHeal(44.33, 3, 7, 1252, true, 1001944),
                new PlannedHeal(44.50, 6, 6, 292, true, 1302),
                new PlannedHeal(44.99, 5, 5, 323, true, 1302),
                new PlannedHeal(45.31, 4, 4, 284, false, 1000084, 5, 1.69),
                new PlannedHeal(46.42, 4, 4, 905, false, 1000084),
                new PlannedHeal(47.05, 1, 1, 466, true, 1302),
                new PlannedHeal(47.36, 3, 0, 1248, true, 1001944),
                new PlannedHeal(47.36, 3, 1, 1280, true, 1001944),
                new PlannedHeal(47.36, 3, 2, 2014, true, 1001944),
                new PlannedHeal(47.36, 3, 3, 1281, true, 1001944),
                new PlannedHeal(47.36, 3, 4, 1977, true, 1001944),
                new PlannedHeal(47.36, 3, 6, 2004, true, 1001944),
                new PlannedHeal(47.36, 3, 7, 1237, true, 1001944),
                new PlannedHeal(47.36, 4, 4, 355, false, 1000084),
                new PlannedHeal(47.49, 6, 6, 245, true, 1302),
                new PlannedHeal(47.89, 4, 4, 1724, false, 1000084),
                new PlannedHeal(47.98, 5, 5, 323, true, 1302),
                new PlannedHeal(48.30, 4, 4, 322, true, 1302),
                new PlannedHeal(48.43, 7, 7, 294, true, 1302),
                new PlannedHeal(48.70, 0, 0, 461, true, 1302),
                new PlannedHeal(49.41, 4, 4, 173, false, 1000084),
                new PlannedHeal(49.81, 4, 4, 1019, false, 1000084),
                new PlannedHeal(49.99, 2, 2, 294, true, 1302),
                new PlannedHeal(49.99, 3, 5, 11886, false, 189),
                new PlannedHeal(50.03, 1, 1, 466, true, 1302),
                new PlannedHeal(50.03, 2, 2, 3072, false, 133),
                new PlannedHeal(50.16, 2, 0, 4898, false, 133),
                new PlannedHeal(50.30, 2, 4, 3090, false, 133),
                new PlannedHeal(50.34, 2, 4, 1512, true, 1000150),
                new PlannedHeal(50.34, 2, 5, 8953, false, 3570),
                new PlannedHeal(50.34, 3, 0, 1274, true, 1001944),
                new PlannedHeal(50.34, 3, 1, 1239, true, 1001944),
                new PlannedHeal(50.34, 3, 2, 1245, true, 1001944),
                new PlannedHeal(50.34, 3, 3, 1280, true, 1001944),
                new PlannedHeal(50.34, 3, 4, 1294, true, 1001944),
                new PlannedHeal(50.34, 3, 5, 1245, true, 1001944),
                new PlannedHeal(50.34, 3, 6, 2070, true, 1001944),
                new PlannedHeal(50.34, 3, 7, 1253, true, 1001944),
                new PlannedHeal(50.43, 2, 3, 3122, false, 133),
                new PlannedHeal(50.52, 2, 0, 1515, true, 1000150),
                new PlannedHeal(50.52, 6, 6, 292, true, 1302),
                new PlannedHeal(50.57, 2, 1, 4855, false, 133),
                new PlannedHeal(50.57, 2, 1, 1580, true, 1000150),
                new PlannedHeal(50.57, 2, 2, 2603, true, 1000150),
                new PlannedHeal(50.70, 2, 6, 3164, false, 133),
                new PlannedHeal(50.83, 2, 5, 3021, false, 133),
                new PlannedHeal(50.97, 2, 7, 5017, false, 133),
                new PlannedHeal(51.01, 5, 5, 323, true, 1302),
                new PlannedHeal(51.50, 4, 4, 279, false, 1000084),
                new PlannedHeal(51.72, 0, 0, 461, true, 1302),
                new PlannedHeal(52.08, 4, 4, 1368, false, 1000084),
                new PlannedHeal(53.02, 1, 1, 466, true, 1302),
                new PlannedHeal(53.33, 2, 3, 2470, true, 1000150),
                new PlannedHeal(53.33, 2, 4, 1499, true, 1000150),
                new PlannedHeal(53.33, 2, 6, 1574, true, 1000150),
                new PlannedHeal(53.33, 3, 0, 1286, true, 1001944),
                new PlannedHeal(53.33, 3, 1, 1292, true, 1001944),
                new PlannedHeal(53.33, 3, 2, 1245, true, 1001944),
                new PlannedHeal(53.33, 3, 3, 1235, true, 1001944),
                new PlannedHeal(53.33, 3, 4, 1294, true, 1001944),
                new PlannedHeal(53.33, 3, 5, 1244, true, 1001944),
                new PlannedHeal(53.33, 3, 6, 1253, true, 1001944),
                new PlannedHeal(53.33, 3, 7, 1297, true, 1001944),
                new PlannedHeal(53.46, 2, 5, 1607, true, 1000150),
                new PlannedHeal(53.46, 2, 7, 1475, true, 1000150),
                new PlannedHeal(53.51, 2, 0, 1598, true, 1000150),
                new PlannedHeal(53.51, 6, 6, 292, true, 1302),
                new PlannedHeal(53.55, 2, 1, 2521, true, 1000150),
                new PlannedHeal(53.55, 2, 2, 1478, true, 1000150),
                new PlannedHeal(54.00, 5, 5, 323, true, 1302),
                new PlannedHeal(54.53, -1, 5, 1657, false, 802),
                new PlannedHeal(54.71, 0, 0, 461, true, 1302),
                new PlannedHeal(55.73, 3, 3, 293, true, 1302),
                new PlannedHeal(56.00, 2, 2, 294, true, 1302),
                new PlannedHeal(56.05, 1, 1, 466, true, 1302),
                new PlannedHeal(56.36, 2, 3, 2579, true, 1000150),
                new PlannedHeal(56.36, 2, 4, 1478, true, 1000150),
                new PlannedHeal(56.36, 2, 6, 2446, true, 1000150),
                new PlannedHeal(56.36, 3, 0, 1225, true, 1001944),
                new PlannedHeal(56.36, 3, 1, 1280, true, 1001944),
                new PlannedHeal(56.36, 3, 2, 2019, true, 1001944),
                new PlannedHeal(56.36, 3, 3, 1229, true, 1001944),
                new PlannedHeal(56.36, 3, 4, 2007, true, 1001944),
                new PlannedHeal(56.36, 3, 5, 1256, true, 1001944),
                new PlannedHeal(56.36, 3, 6, 1255, true, 1001944),
                new PlannedHeal(56.36, 3, 7, 1287, true, 1001944),
                new PlannedHeal(56.49, 2, 5, 1522, true, 1000150),
                new PlannedHeal(56.49, 2, 7, 1550, true, 1000150),
                new PlannedHeal(56.49, 6, 6, 292, true, 1302),
                new PlannedHeal(56.54, 2, 0, 1606, true, 1000150),
                new PlannedHeal(56.58, 2, 1, 1490, true, 1000150),
                new PlannedHeal(56.58, 2, 2, 2587, true, 1000150),
                new PlannedHeal(56.98, 5, 5, 323, true, 1302),
                new PlannedHeal(57.30, 4, 4, 322, true, 1302),
                new PlannedHeal(57.43, 7, 7, 294, true, 1302),
                new PlannedHeal(57.70, 0, 0, 461, true, 1302),
                new PlannedHeal(57.92, 3, 1, 10326, true, 1001220),
                new PlannedHeal(57.96, -1, 5, 5582, false, 16544, 6, 0.49),
                new PlannedHeal(58.10, -1, 3, 5454, false, 16544, 6, 0.62),
                new PlannedHeal(58.23, -1, 6, 3407, false, 16544, 6, 0.76),
                new PlannedHeal(58.36, -1, 2, 3541, false, 16544, 6, 0.89),
                new PlannedHeal(58.50, -1, 7, 5631, false, 16544, 6, 1.02),
                new PlannedHeal(58.63, -1, 4, 3401, false, 16544, 6, 1.16),
                new PlannedHeal(58.77, -1, 0, 3407, false, 16544, 6, 1.29),
                new PlannedHeal(58.77, 3, 3, 293, true, 1302),
                new PlannedHeal(58.90, -1, 1, 5677, false, 16544, 6, 1.43),
                new PlannedHeal(58.99, 2, 2, 294, true, 1302),
                new PlannedHeal(59.03, 1, 1, 466, true, 1302),
                new PlannedHeal(59.35, 2, 3, 1577, true, 1000150),
                new PlannedHeal(59.35, 2, 4, 1559, true, 1000150),
                new PlannedHeal(59.35, 2, 6, 1523, true, 1000150),
                new PlannedHeal(59.48, -1, 0, 2604, false, 802, 6, 2.01),
                new PlannedHeal(59.48, 2, 5, 1480, true, 1000150),
                new PlannedHeal(59.48, 2, 7, 1461, true, 1000150),
                new PlannedHeal(59.48, 6, 6, 292, true, 1302),
                new PlannedHeal(59.53, 2, 0, 1462, true, 1000150),
                new PlannedHeal(59.57, 2, 1, 1560, true, 1000150),
                new PlannedHeal(59.57, 2, 2, 1466, true, 1000150),
                new PlannedHeal(59.97, 5, 5, 323, true, 1302),
                new PlannedHeal(60.33, 4, 4, 322, true, 1302),
                new PlannedHeal(60.33, 5, 5, 2773, false, 16015),
                new PlannedHeal(60.42, 7, 7, 294, true, 1302),
                new PlannedHeal(60.46, 5, 4, 2645, false, 16015),
                new PlannedHeal(60.59, 5, 2, 2733, false, 16015),
                new PlannedHeal(60.73, 0, 0, 461, true, 1302),
                new PlannedHeal(60.73, 5, 7, 4460, false, 16015),
                new PlannedHeal(60.86, 5, 6, 2648, false, 16015),
                new PlannedHeal(61.00, 5, 3, 4500, false, 16015),
                new PlannedHeal(61.13, 5, 2, 2793, false, 16015),
                new PlannedHeal(61.26, 5, 7, 2753, false, 16015),
                new PlannedHeal(61.40, 5, 5, 2717, false, 16015),
                new PlannedHeal(61.53, 5, 4, 2664, false, 16015),
                new PlannedHeal(61.80, 5, 6, 4404, false, 16015),
                new PlannedHeal(61.93, 5, 1, 4467, false, 16015),
                new PlannedHeal(61.97, 2, 2, 294, true, 1302),
                new PlannedHeal(62.02, 1, 1, 466, true, 1302),
                new PlannedHeal(62.06, 5, 0, 2650, false, 16015),
                new PlannedHeal(62.28, 2, 2, 3819, false, 16534),
                new PlannedHeal(62.33, 2, 3, 2467, true, 1000150),
                new PlannedHeal(62.33, 2, 4, 1554, true, 1000150),
                new PlannedHeal(62.33, 2, 6, 2403, true, 1000150),
                new PlannedHeal(62.42, 2, 7, 3807, false, 16534),
                new PlannedHeal(62.46, 2, 5, 1567, true, 1000150),
                new PlannedHeal(62.46, 2, 7, 1508, true, 1000150),
                new PlannedHeal(62.51, 2, 0, 1467, true, 1000150),
                new PlannedHeal(62.51, 6, 6, 292, true, 1302),
                new PlannedHeal(62.55, 2, 1, 1483, true, 1000150),
                new PlannedHeal(62.55, 2, 2, 1547, true, 1000150),
                new PlannedHeal(62.55, 2, 5, 6066, false, 16534),
                new PlannedHeal(62.69, -1, 0, 1650, false, 802),
                new PlannedHeal(62.69, 2, 6, 3905, false, 16534),
                new PlannedHeal(62.95, 2, 4, 3871, false, 16534),
                new PlannedHeal(63.00, 2, 2, 5016, false, 3571),
                new PlannedHeal(63.00, 5, 5, 256, true, 1302),
                new PlannedHeal(63.09, 2, 1, 3947, false, 16534),
                new PlannedHeal(63.22, 2, 0, 6386, false, 16534),
                new PlannedHeal(63.31, 4, 4, 322, true, 1302),
                new PlannedHeal(63.71, 0, 0, 461, true, 1302),
                new PlannedHeal(63.93, 2, 4, 8196, false, 3571),
                new PlannedHeal(64.06, 2, 1, 8407, false, 3571),
                new PlannedHeal(64.20, 2, 0, 5270, false, 3571),
                new PlannedHeal(65.04, 1, 1, 466, true, 1302),
                new PlannedHeal(65.26, 3, 3, 2462, false, 186),
                new PlannedHeal(65.35, 2, 3, 1608, true, 1000150),
                new PlannedHeal(65.35, 2, 6, 1554, true, 1000150),
                new PlannedHeal(65.40, 3, 6, 3883, false, 186),
                new PlannedHeal(65.48, 2, 5, 1514, true, 1000150),
                new PlannedHeal(65.48, 2, 7, 2479, true, 1000150),
                new PlannedHeal(65.53, 0, 0, 2592, true, 1001835),
                new PlannedHeal(65.53, 3, 2, 2480, false, 186),
                new PlannedHeal(65.66, 3, 5, 2399, false, 186),
                new PlannedHeal(65.80, 3, 7, 2418, false, 186),
                new PlannedHeal(65.88, -1, 0, 1637, false, 802),
                new PlannedHeal(65.93, 3, 4, 2401, false, 186),
                new PlannedHeal(66.06, 3, 1, 2435, false, 186),
                new PlannedHeal(66.20, 3, 0, 2394, false, 186),
                new PlannedHeal(66.73, 0, 0, 461, true, 1302),
                new PlannedHeal(68.02, 1, 1, 466, true, 1302),
                new PlannedHeal(68.51, 0, 0, 2743, true, 1001835),
                new PlannedHeal(69.00, 1, 1, 4647, false, 3643, 7, -1.87),
                new PlannedHeal(69.62, -1, 0, 2642, false, 802, 7, -1.25),
                new PlannedHeal(69.71, 0, 0, 461, true, 1302),
                new PlannedHeal(71.05, 1, 1, 466, true, 1302),
                new PlannedHeal(71.54, 0, 0, 4095, true, 1001835),
                new PlannedHeal(71.98, 5, 5, 248, true, 1302),
                new PlannedHeal(72.29, 4, 4, 178, true, 1302),
                new PlannedHeal(72.43, 7, 7, 156, true, 1302),
                new PlannedHeal(72.69, 0, 0, 461, true, 1302),
                new PlannedHeal(72.74, -1, 1, 1747, false, 802, 7, 1.87),
                new PlannedHeal(73.05, 2, 0, 1562, true, 1001911),
                new PlannedHeal(73.05, 2, 1, 2501, true, 1001911),
                new PlannedHeal(73.05, 2, 2, 2542, true, 1001911),
                new PlannedHeal(73.05, 2, 3, 2559, true, 1001911),
                new PlannedHeal(73.05, 2, 4, 1538, true, 1001911),
                new PlannedHeal(73.05, 2, 5, 2504, true, 1001911),
                new PlannedHeal(73.05, 2, 6, 1534, true, 1001911),
                new PlannedHeal(73.05, 2, 7, 2542, true, 1001911),
                new PlannedHeal(74.03, 1, 1, 466, true, 1302),
                new PlannedHeal(74.52, 0, 0, 4130, true, 1001835),
                new PlannedHeal(74.57, 2, 0, 2441, true, 1001911),
                new PlannedHeal(74.57, 2, 1, 1530, true, 1001911),
                new PlannedHeal(74.57, 2, 2, 1513, true, 1001911),
                new PlannedHeal(74.57, 2, 3, 1513, true, 1001911),
                new PlannedHeal(74.57, 2, 4, 1589, true, 1001911),
                new PlannedHeal(74.57, 2, 5, 2569, true, 1001911),
                new PlannedHeal(74.57, 2, 6, 1574, true, 1001911),
                new PlannedHeal(74.57, 2, 7, 2514, true, 1001911),
                new PlannedHeal(75.32, 4, 4, 322, true, 1302),
                new PlannedHeal(75.41, 7, 7, 294, true, 1302),
                new PlannedHeal(75.72, 0, 0, 461, true, 1302),
                new PlannedHeal(76.03, -1, 4, 1907, false, 802),
                new PlannedHeal(76.74, 3, 3, 293, true, 1302),
                new PlannedHeal(76.97, 2, 2, 294, true, 1302),
                new PlannedHeal(77.01, 1, 1, 466, true, 1302),
                new PlannedHeal(77.50, 6, 6, 292, true, 1302),
                new PlannedHeal(77.55, 0, 0, 2571, true, 1001835),
                new PlannedHeal(77.55, 2, 0, 1514, true, 1001911),
                new PlannedHeal(77.55, 2, 1, 1529, true, 1001911),
                new PlannedHeal(77.55, 2, 2, 1540, true, 1001911),
                new PlannedHeal(77.55, 2, 3, 1553, true, 1001911),
                new PlannedHeal(77.55, 2, 4, 1555, true, 1001911),
                new PlannedHeal(77.55, 2, 5, 1566, true, 1001911),
                new PlannedHeal(77.55, 2, 6, 1509, true, 1001911),
                new PlannedHeal(77.55, 2, 7, 1556, true, 1001911),
                new PlannedHeal(77.99, 5, 5, 323, true, 1302),
                new PlannedHeal(78.30, 4, 4, 322, true, 1302),
                new PlannedHeal(78.39, 7, 7, 294, true, 1302),
                new PlannedHeal(78.70, 0, 0, 461, true, 1302),
                new PlannedHeal(79.55, -1, 3, 1930, false, 16548),
                new PlannedHeal(79.73, 3, 0, 1540, true, 1001944),
                new PlannedHeal(79.73, 3, 1, 2498, true, 1001944),
                new PlannedHeal(79.73, 3, 2, 2459, true, 1001944),
                new PlannedHeal(79.73, 3, 3, 1483, true, 1001944),
                new PlannedHeal(79.73, 3, 4, 1546, true, 1001944),
                new PlannedHeal(79.73, 3, 5, 1545, true, 1001944),
                new PlannedHeal(79.73, 3, 6, 1529, true, 1001944),
                new PlannedHeal(79.73, 3, 7, 1551, true, 1001944),
                new PlannedHeal(80.00, 2, 2, 294, true, 1302),
                new PlannedHeal(80.04, 1, 1, 466, true, 1302),
                new PlannedHeal(80.35, 3, 0, 2427, true, 1001944),
                new PlannedHeal(80.35, 3, 1, 1565, true, 1001944),
                new PlannedHeal(80.35, 3, 2, 1556, true, 1001944),
                new PlannedHeal(80.35, 3, 3, 1531, true, 1001944),
                new PlannedHeal(80.35, 3, 4, 2427, true, 1001944),
                new PlannedHeal(80.35, 3, 5, 2530, true, 1001944),
                new PlannedHeal(80.35, 3, 6, 1545, true, 1001944),
                new PlannedHeal(80.35, 3, 7, 1567, true, 1001944),
                new PlannedHeal(80.49, -1, 5, 5168, false, 16547),
                new PlannedHeal(80.49, 6, 6, 292, true, 1302),
                new PlannedHeal(80.53, 0, 0, 2647, true, 1001835),
                new PlannedHeal(80.58, 2, 0, 1585, true, 1001911),
                new PlannedHeal(80.58, 2, 1, 2516, true, 1001911),
                new PlannedHeal(80.58, 2, 2, 1592, true, 1001911),
                new PlannedHeal(80.58, 2, 3, 1595, true, 1001911),
                new PlannedHeal(80.58, 2, 4, 1525, true, 1001911),
                new PlannedHeal(80.58, 2, 5, 1591, true, 1001911),
                new PlannedHeal(80.58, 2, 6, 1503, true, 1001911),
                new PlannedHeal(80.58, 2, 7, 1549, true, 1001911),
                new PlannedHeal(80.62, -1, 4, 3307, false, 16547),
                new PlannedHeal(80.75, -1, 3, 3291, false, 16547),
                new PlannedHeal(80.89, -1, 6, 5404, false, 16547),
                new PlannedHeal(80.98, 5, 5, 323, true, 1302),
                new PlannedHeal(81.02, -1, 2, 5193, false, 16547),
                new PlannedHeal(81.15, -1, 7, 3274, false, 16547),
                new PlannedHeal(81.29, -1, 0, 3328, false, 16547),
                new PlannedHeal(81.33, 4, 4, 322, true, 1302),
                new PlannedHeal(81.42, -1, 1, 3270, false, 16547),
                new PlannedHeal(81.42, 7, 7, 294, true, 1302),
                new PlannedHeal(81.73, 0, 0, 461, true, 1302),
                new PlannedHeal(82.75, 3, 3, 293, true, 1302),
                new PlannedHeal(82.98, 2, 2, 294, true, 1302),
                new PlannedHeal(83.02, 1, 1, 466, true, 1302),
                new PlannedHeal(83.07, 2, 2, 5600, false, 133),
                new PlannedHeal(83.07, 2, 2, 3014, true, 1001219),
                new PlannedHeal(83.20, 2, 7, 3383, false, 133),
                new PlannedHeal(83.20, 2, 7, 3051, true, 1001219),
                new PlannedHeal(83.25, -1, 4, 1933, false, 16548),
                new PlannedHeal(83.34, 2, 3, 5559, false, 133),
                new PlannedHeal(83.34, 2, 3, 1687, true, 1000150),
                new PlannedHeal(83.34, 2, 3, 3188, true, 1001219),
                new PlannedHeal(83.34, 3, 0, 1542, true, 1001944),
                new PlannedHeal(83.34, 3, 1, 1488, true, 1001944),
                new PlannedHeal(83.34, 3, 2, 1551, true, 1001944),
                new PlannedHeal(83.34, 3, 3, 1556, true, 1001944),
                new PlannedHeal(83.34, 3, 4, 1500, true, 1001944),
                new PlannedHeal(83.34, 3, 5, 2453, true, 1001944),
                new PlannedHeal(83.34, 3, 6, 1479, true, 1001944),
                new PlannedHeal(83.34, 3, 7, 1503, true, 1001944),
                new PlannedHeal(83.47, 2, 5, 3491, false, 133),
                new PlannedHeal(83.47, 2, 5, 2793, true, 1000150),
                new PlannedHeal(83.47, 2, 5, 4990, true, 1001219),
                new PlannedHeal(83.47, 2, 7, 2747, true, 1000150),
                new PlannedHeal(83.51, 6, 6, 292, true, 1302),
                new PlannedHeal(83.56, 2, 0, 2493, true, 1001911),
                new PlannedHeal(83.56, 2, 1, 1510, true, 1001911),
                new PlannedHeal(83.56, 2, 2, 2869, true, 1000150),
                new PlannedHeal(83.56, 2, 2, 2564, true, 1001911),
                new PlannedHeal(83.56, 2, 3, 1560, true, 1001911),
                new PlannedHeal(83.56, 2, 4, 2495, true, 1001911),
                new PlannedHeal(83.56, 2, 5, 2501, true, 1001911),
                new PlannedHeal(83.56, 2, 6, 1510, true, 1001911),
                new PlannedHeal(83.56, 2, 7, 1522, true, 1001911),
                new PlannedHeal(83.60, 2, 6, 3385, false, 133),
                new PlannedHeal(83.60, 2, 6, 4820, true, 1001219),
                new PlannedHeal(83.73, 2, 4, 3488, false, 133),
                new PlannedHeal(83.73, 2, 4, 5066, true, 1001219),
                new PlannedHeal(83.87, 2, 0, 3336, false, 133),
                new PlannedHeal(83.87, 2, 0, 5203, true, 1001219),
                new PlannedHeal(84.00, 2, 1, 3324, false, 133),
                new PlannedHeal(84.00, 2, 1, 4780, true, 1001219),
                new PlannedHeal(84.00, 5, 5, 323, true, 1302),
                new PlannedHeal(84.31, 4, 4, 322, true, 1302),
                new PlannedHeal(84.40, 7, 7, 294, true, 1302),
                new PlannedHeal(84.71, 0, 0, 461, true, 1302),
                new PlannedHeal(85.73, 3, 3, 293, true, 1302),
                new PlannedHeal(86.00, 2, 2, 294, true, 1302),
                new PlannedHeal(86.05, 1, 1, 466, true, 1302),
                new PlannedHeal(86.36, 2, 3, 1703, true, 1000150),
                new PlannedHeal(86.36, 2, 4, 2823, true, 1000150),
                new PlannedHeal(86.36, 2, 6, 1698, true, 1000150),
                new PlannedHeal(86.36, 3, 0, 1408, true, 1001944),
                new PlannedHeal(86.36, 3, 1, 2293, true, 1001944),
                new PlannedHeal(86.36, 3, 2, 2293, true, 1001944),
                new PlannedHeal(86.36, 3, 3, 1501, true, 1001944),
                new PlannedHeal(86.36, 3, 4, 1398, true, 1001944),
                new PlannedHeal(86.36, 3, 5, 1512, true, 1001944),
                new PlannedHeal(86.36, 3, 6, 1367, true, 1001944),
                new PlannedHeal(86.36, 3, 7, 1388, true, 1001944),
                new PlannedHeal(86.49, 2, 5, 1659, true, 1000150),
                new PlannedHeal(86.49, 2, 7, 1617, true, 1000150),
                new PlannedHeal(86.49, 6, 6, 292, true, 1302),
                new PlannedHeal(86.53, 2, 0, 1771, true, 1000150),
                new PlannedHeal(86.58, 2, 0, 1379, true, 1001911),
                new PlannedHeal(86.58, 2, 1, 2874, true, 1000150),
                new PlannedHeal(86.58, 2, 1, 1395, true, 1001911),
                new PlannedHeal(86.58, 2, 2, 2813, true, 1000150),
                new PlannedHeal(86.58, 2, 2, 1382, true, 1001911),
                new PlannedHeal(86.58, 2, 3, 1513, true, 1001911),
                new PlannedHeal(86.58, 2, 4, 1437, true, 1001911),
                new PlannedHeal(86.58, 2, 5, 1377, true, 1001911),
                new PlannedHeal(86.58, 2, 6, 1370, true, 1001911),
                new PlannedHeal(86.58, 2, 7, 1425, true, 1001911),
                new PlannedHeal(86.98, 5, 5, 323, true, 1302),
                new PlannedHeal(87.11, -1, 7, 1938, false, 16548),
                new PlannedHeal(87.34, 4, 4, 322, true, 1302),
                new PlannedHeal(87.43, 7, 7, 294, true, 1302),
                new PlannedHeal(87.69, 0, 0, 461, true, 1302),
                new PlannedHeal(88.58, -1, 4, 2915, false, 16547, 8, -1.42),
                new PlannedHeal(88.72, -1, 2, 4807, false, 16547, 8, -1.29),
                new PlannedHeal(88.76, 3, 3, 293, true, 1302),
                new PlannedHeal(88.80, 2, 2, 7591, false, 16534, 8, -1.20),
                new PlannedHeal(88.80, 2, 2, 5075, true, 1001219),
                new PlannedHeal(88.85, -1, 5, 3039, false, 16547, 8, -1.15),
                new PlannedHeal(88.94, 2, 7, 7572, false, 16534, 8, -1.07),
                new PlannedHeal(88.94, 2, 7, 2961, true, 1001219),
                new PlannedHeal(88.98, -1, 3, 3008, false, 16547, 8, -1.02),
                new PlannedHeal(89.03, 1, 1, 466, true, 1302),
                new PlannedHeal(89.07, 2, 3, 4665, false, 16534, 8, -0.93),
                new PlannedHeal(89.07, 2, 3, 3147, true, 1001219),
                new PlannedHeal(89.11, -1, 7, 3025, false, 16547, 8, -0.89),
                new PlannedHeal(89.20, 2, 5, 4543, false, 16534, 8, -0.80),
                new PlannedHeal(89.20, 2, 5, 2961, true, 1001219),
                new PlannedHeal(89.25, -1, 6, 2890, false, 16547, 8, -0.76),
                new PlannedHeal(89.34, 2, 3, 2873, true, 1000150),
                new PlannedHeal(89.34, 2, 4, 2684, true, 1000150),
                new PlannedHeal(89.34, 2, 6, 7639, false, 16534, 8, -0.67),
                new PlannedHeal(89.34, 2, 6, 2651, true, 1000150),
                new PlannedHeal(89.34, 2, 6, 3113, true, 1001219),
                new PlannedHeal(89.34, 3, 0, 1425, true, 1001944),
                new PlannedHeal(89.34, 3, 1, 1377, true, 1001944),
                new PlannedHeal(89.34, 3, 2, 1425, true, 1001944),
                new PlannedHeal(89.34, 3, 3, 1427, true, 1001944),
                new PlannedHeal(89.34, 3, 4, 2266, true, 1001944),
                new PlannedHeal(89.34, 3, 5, 1424, true, 1001944),
                new PlannedHeal(89.34, 3, 6, 1353, true, 1001944),
                new PlannedHeal(89.34, 3, 7, 1404, true, 1001944),
                new PlannedHeal(89.38, -1, 0, 4678, false, 16547, 8, -0.62),
                new PlannedHeal(89.47, 2, 4, 7559, false, 16534, 8, -0.53),
                new PlannedHeal(89.47, 2, 4, 4903, true, 1001219),
                new PlannedHeal(89.47, 2, 5, 1776, true, 1000150),
                new PlannedHeal(89.47, 2, 7, 1662, true, 1000150),
                new PlannedHeal(89.52, -1, 1, 3019, false, 16547, 8, -0.49),
                new PlannedHeal(89.52, 2, 0, 1672, true, 1000150),
                new PlannedHeal(89.56, 2, 0, 2302, true, 1001911),
                new PlannedHeal(89.56, 2, 1, 1709, true, 1000150),
                new PlannedHeal(89.56, 2, 1, 2333, true, 1001911),
                new PlannedHeal(89.56, 2, 2, 1635, true, 1000150),
                new PlannedHeal(89.56, 2, 2, 1394, true, 1001911),
                new PlannedHeal(89.56, 2, 3, 1369, true, 1001911),
                new PlannedHeal(89.56, 2, 4, 1421, true, 1001911),
                new PlannedHeal(89.56, 2, 5, 1433, true, 1001911),
                new PlannedHeal(89.56, 2, 6, 1403, true, 1001911),
                new PlannedHeal(89.56, 2, 7, 1387, true, 1001911),
                new PlannedHeal(89.61, 2, 0, 4714, false, 16534, 8, -0.40),
                new PlannedHeal(89.61, 2, 0, 3193, true, 1001219),
                new PlannedHeal(89.74, 2, 1, 4649, false, 16534, 8, -0.27),
                new PlannedHeal(89.74, 2, 1, 5113, true, 1001219),
                new PlannedHeal(90.45, -1, 1, 1763, false, 16548, 8, 0.45),
                new PlannedHeal(90.72, 0, 0, 461, true, 1302),
                new PlannedHeal(91.92, 3, 3, 2875, false, 186, 9, -0.98),
                new PlannedHeal(92.05, 1, 1, 466, true, 1302),
                new PlannedHeal(92.05, 3, 7, 4865, false, 186, 9, -0.85),
                new PlannedHeal(92.19, 3, 5, 4632, false, 186, 9, -0.71),
                new PlannedHeal(92.32, 3, 6, 2862, false, 186, 9, -0.58),
                new PlannedHeal(92.32, 2, 3, 2692, true, 1000150),
                new PlannedHeal(92.32, 2, 4, 1667, true, 1000150),
                new PlannedHeal(92.32, 2, 6, 1688, true, 1000150),
                new PlannedHeal(92.32, 3, 0, 1379, true, 1001944),
                new PlannedHeal(92.32, 3, 1, 1367, true, 1001944),
                new PlannedHeal(92.32, 3, 2, 1406, true, 1001944),
                new PlannedHeal(92.32, 3, 3, 1350, true, 1001944),
                new PlannedHeal(92.32, 3, 4, 2293, true, 1001944),
                new PlannedHeal(92.32, 3, 5, 1397, true, 1001944),
                new PlannedHeal(92.32, 3, 6, 1367, true, 1001944),
                new PlannedHeal(92.32, 3, 7, 2232, true, 1001944),
                new PlannedHeal(92.45, 2, 5, 1630, true, 1000150),
                new PlannedHeal(92.45, 2, 7, 1627, true, 1000150),
                new PlannedHeal(92.45, 3, 2, 2886, false, 186, 9, -0.45),
                new PlannedHeal(92.54, 2, 0, 1764, true, 1000150),
                new PlannedHeal(92.59, 2, 0, 1367, true, 1001911),
                new PlannedHeal(92.59, 2, 1, 1714, true, 1000150),
                new PlannedHeal(92.59, 2, 1, 1430, true, 1001911),
                new PlannedHeal(92.59, 2, 2, 1677, true, 1000150),
                new PlannedHeal(92.59, 2, 2, 1401, true, 1001911),
                new PlannedHeal(92.59, 2, 3, 2291, true, 1001911),
                new PlannedHeal(92.59, 2, 4, 1394, true, 1001911),
                new PlannedHeal(92.59, 2, 5, 1432, true, 1001911),
                new PlannedHeal(92.59, 2, 6, 1386, true, 1001911),
                new PlannedHeal(92.59, 2, 7, 1423, true, 1001911),
                new PlannedHeal(92.59, 3, 1, 2995, false, 186, 9, -0.31),
                new PlannedHeal(92.72, 3, 4, 3033, false, 186, 9, -0.18),
                new PlannedHeal(92.85, 3, 0, 2911, false, 186, 9, -0.05),
                new PlannedHeal(93.30, 4, 4, 322, true, 1302),
                new PlannedHeal(93.39, 7, 7, 294, true, 1302),
                new PlannedHeal(93.70, 0, 0, 461, true, 1302),
                new PlannedHeal(94.14, -1, 1, 1815, false, 16548, 9, 1.25),
                new PlannedHeal(94.77, 3, 3, 293, true, 1302),
                new PlannedHeal(94.99, 2, 2, 294, true, 1302),
                new PlannedHeal(95.04, 1, 1, 466, true, 1302),
                new PlannedHeal(95.35, 2, 3, 1638, true, 1000150),
                new PlannedHeal(95.35, 2, 4, 2621, true, 1000150),
                new PlannedHeal(95.35, 2, 6, 1761, true, 1000150),
                new PlannedHeal(95.48, 2, 5, 1759, true, 1000150),
                new PlannedHeal(95.48, 2, 7, 1646, true, 1000150),
                new PlannedHeal(95.48, 6, 6, 292, true, 1302),
                new PlannedHeal(95.53, 2, 0, 1669, true, 1000150),
                new PlannedHeal(95.57, 2, 0, 1430, true, 1001911),
                new PlannedHeal(95.57, 2, 1, 1657, true, 1000150),
                new PlannedHeal(95.57, 2, 1, 1422, true, 1001911),
                new PlannedHeal(95.57, 2, 2, 1765, true, 1000150),
                new PlannedHeal(95.57, 2, 2, 2220, true, 1001911),
                new PlannedHeal(95.57, 2, 3, 1406, true, 1001911),
                new PlannedHeal(95.57, 2, 4, 1445, true, 1001911),
                new PlannedHeal(95.57, 2, 5, 1389, true, 1001911),
                new PlannedHeal(95.57, 2, 6, 1411, true, 1001911),
                new PlannedHeal(95.57, 2, 7, 1376, true, 1001911),
                new PlannedHeal(95.75, 2, 2, 2785, false, 133),
                new PlannedHeal(95.88, 2, 7, 4629, false, 133),
                new PlannedHeal(95.97, 5, 5, 323, true, 1302),
                new PlannedHeal(96.02, 2, 6, 2820, false, 133),
                new PlannedHeal(96.15, 2, 3, 2742, false, 133),
                new PlannedHeal(96.28, 2, 1, 2817, false, 133),
                new PlannedHeal(96.33, 4, 4, 322, true, 1302),
                new PlannedHeal(96.42, 2, 5, 2827, false, 133),
                new PlannedHeal(96.42, 7, 7, 294, true, 1302),
                new PlannedHeal(96.55, 2, 4, 2880, false, 133),
                new PlannedHeal(96.68, 2, 0, 2844, false, 133),
                new PlannedHeal(96.73, 0, 0, 461, true, 1302),
                new PlannedHeal(97.75, 3, 3, 293, true, 1302),
                new PlannedHeal(97.97, 2, 2, 294, true, 1302),
                new PlannedHeal(98.02, 1, 1, 466, true, 1302),
                new PlannedHeal(98.33, -1, 3, 1027, true, 1001874),
                new PlannedHeal(98.33, -1, 4, 1338, true, 1001874),
                new PlannedHeal(98.33, -1, 6, 1627, true, 1001874),
                new PlannedHeal(98.33, 2, 3, 1472, true, 1000150),
                new PlannedHeal(98.33, 2, 4, 1917, true, 1000150),
                new PlannedHeal(98.33, 2, 6, 2331, true, 1000150),
                new PlannedHeal(98.46, -1, 5, 1213, true, 1001874),
                new PlannedHeal(98.46, -1, 7, 973, true, 1001874),
                new PlannedHeal(98.46, 2, 5, 1739, true, 1000150),
                new PlannedHeal(98.46, 2, 7, 1394, true, 1000150),
                new PlannedHeal(98.51, -1, 0, 969, true, 1001874),
                new PlannedHeal(98.51, 2, 0, 1388, true, 1000150),
                new PlannedHeal(98.51, 6, 6, 292, true, 1302),
                new PlannedHeal(98.55, -1, 1, 1002, true, 1001874),
                new PlannedHeal(98.55, -1, 2, 1335, true, 1001874),
                new PlannedHeal(98.55, 2, 1, 1437, true, 1000150),
                new PlannedHeal(98.55, 2, 2, 1913, true, 1000150),
                new PlannedHeal(99.00, 5, 5, 323, true, 1302),
                new PlannedHeal(99.31, 4, 4, 322, true, 1302),
                new PlannedHeal(99.40, 7, 7, 294, true, 1302),
                new PlannedHeal(99.71, 0, 0, 461, true, 1302),
                new PlannedHeal(100.73, 3, 3, 293, true, 1302),
                new PlannedHeal(101.00, 2, 2, 294, true, 1302),
                new PlannedHeal(101.05, 1, 1, 466, true, 1302),
                new PlannedHeal(101.36, -1, 3, 1363, true, 1001874),
                new PlannedHeal(101.36, -1, 4, 979, true, 1001874),
                new PlannedHeal(101.36, -1, 6, 979, true, 1001874),
                new PlannedHeal(101.36, 2, 3, 1953, true, 1000150),
                new PlannedHeal(101.36, 2, 4, 1402, true, 1000150),
                new PlannedHeal(101.36, 2, 6, 1403, true, 1000150),
                new PlannedHeal(101.49, -1, 5, 1555, true, 1001874),
                new PlannedHeal(101.49, -1, 7, 969, true, 1001874),
                new PlannedHeal(101.49, 2, 5, 2229, true, 1000150),
                new PlannedHeal(101.49, 2, 7, 1388, true, 1000150),
                new PlannedHeal(101.49, 6, 6, 292, true, 1302),
                new PlannedHeal(101.53, -1, 0, 984, true, 1001874),
                new PlannedHeal(101.53, 2, 0, 1411, true, 1000150),
                new PlannedHeal(101.58, -1, 1, 1594, true, 1001874),
                new PlannedHeal(101.58, -1, 2, 1180, true, 1001874),
                new PlannedHeal(101.58, 2, 1, 2285, true, 1000150),
                new PlannedHeal(101.58, 2, 2, 1693, true, 1000150),
                new PlannedHeal(101.98, 5, 5, 323, true, 1302),
                new PlannedHeal(102.16, -1, 1, 1619, false, 802),
                new PlannedHeal(102.29, 4, 4, 322, true, 1302),
                new PlannedHeal(102.69, 0, 0, 461, true, 1302),
                new PlannedHeal(103.76, 3, 3, 248, true, 1302),
                new PlannedHeal(104.03, 1, 1, 466, true, 1302),
                new PlannedHeal(104.29, 2, 2, 5212, false, 3571),
                new PlannedHeal(104.34, -1, 3, 981, true, 1001874),
                new PlannedHeal(104.34, -1, 4, 1006, true, 1001874),
                new PlannedHeal(104.34, -1, 6, 968, true, 1001874),
                new PlannedHeal(104.34, 2, 3, 1406, true, 1000150),
                new PlannedHeal(104.34, 2, 4, 1442, true, 1000150),
                new PlannedHeal(104.34, 2, 6, 1389, true, 1000150),
                new PlannedHeal(104.43, 2, 1, 8452, false, 3571),
                new PlannedHeal(104.47, -1, 5, 1008, true, 1001874),
                new PlannedHeal(104.47, -1, 7, 973, true, 1001874),
                new PlannedHeal(104.47, 2, 5, 1445, true, 1000150),
                new PlannedHeal(104.47, 2, 7, 1395, true, 1000150),
                new PlannedHeal(104.52, -1, 0, 962, true, 1001874),
                new PlannedHeal(104.52, 2, 0, 1378, true, 1000150),
                new PlannedHeal(104.56, -1, 1, 1302, true, 1001874),
                new PlannedHeal(104.56, -1, 2, 1377, true, 1001874),
                new PlannedHeal(104.56, 2, 0, 5069, false, 3571),
                new PlannedHeal(104.56, 2, 1, 1865, true, 1000150),
                new PlannedHeal(104.56, 2, 2, 1973, true, 1000150),
                new PlannedHeal(105.50, 2, 5, 5288, false, 3571),
                new PlannedHeal(105.72, 0, 0, 461, true, 1302),
                new PlannedHeal(105.77, -1, 1, 1619, false, 802),
                new PlannedHeal(107.01, 1, 1, 466, true, 1302),
                new PlannedHeal(107.32, -1, 3, 1366, true, 1001874),
                new PlannedHeal(107.32, -1, 4, 991, true, 1001874),
                new PlannedHeal(107.32, -1, 6, 1471, true, 1001874),
                new PlannedHeal(107.32, 2, 3, 1957, true, 1000150),
                new PlannedHeal(107.32, 2, 4, 1419, true, 1000150),
                new PlannedHeal(107.32, 2, 6, 2109, true, 1000150),
                new PlannedHeal(107.46, -1, 5, 983, true, 1001874),
                new PlannedHeal(107.46, -1, 7, 1458, true, 1001874),
                new PlannedHeal(107.46, 2, 5, 1409, true, 1000150),
                new PlannedHeal(107.46, 2, 7, 2090, true, 1000150),
                new PlannedHeal(107.55, -1, 0, 961, true, 1001874),
                new PlannedHeal(107.55, -1, 1, 1517, true, 1001874),
                new PlannedHeal(107.55, -1, 2, 998, true, 1001874),
                new PlannedHeal(107.55, 2, 0, 1378, true, 1000150),
                new PlannedHeal(107.55, 2, 1, 2174, true, 1000150),
                new PlannedHeal(107.55, 2, 2, 1430, true, 1000150),
                new PlannedHeal(108.70, 0, 0, 461, true, 1302),
                new PlannedHeal(109.59, -1, 0, 1667, false, 802, 10, -0.13),
                new PlannedHeal(109.99, 2, 2, 294, true, 1302),
                new PlannedHeal(110.04, 1, 1, 466, true, 1302),
                new PlannedHeal(110.35, -1, 3, 1003, true, 1001874),
                new PlannedHeal(110.35, -1, 4, 1139, true, 1001874),
                new PlannedHeal(110.35, -1, 6, 967, true, 1001874),
                new PlannedHeal(110.35, 2, 3, 1438, true, 1000150),
                new PlannedHeal(110.35, 2, 4, 1632, true, 1000150),
                new PlannedHeal(110.35, 2, 6, 1386, true, 1000150),
                new PlannedHeal(110.48, -1, 5, 1003, true, 1001874),
                new PlannedHeal(110.48, -1, 7, 1372, true, 1001874),
                new PlannedHeal(110.48, 2, 5, 1437, true, 1000150),
                new PlannedHeal(110.48, 2, 7, 1966, true, 1000150),
                new PlannedHeal(110.48, 6, 6, 292, true, 1302),
                new PlannedHeal(110.53, -1, 0, 1004, true, 1001874),
                new PlannedHeal(110.53, 2, 0, 1439, true, 1000150),
                new PlannedHeal(110.57, -1, 1, 1110, true, 1001874),
                new PlannedHeal(110.57, -1, 2, 1144, true, 1001874),
                new PlannedHeal(110.57, 2, 1, 1591, true, 1000150),
                new PlannedHeal(110.57, 2, 2, 1639, true, 1000150),
                new PlannedHeal(110.97, 5, 5, 323, true, 1302),
                new PlannedHeal(111.32, 4, 4, 322, true, 1302),
                new PlannedHeal(111.41, 7, 7, 294, true, 1302),
                new PlannedHeal(111.72, 0, 0, 461, true, 1302),
                new PlannedHeal(112.75, 3, 3, 293, true, 1302),
                new PlannedHeal(113.01, -1, 5, 1627, false, 802),
                new PlannedHeal(113.01, 1, 1, 466, true, 1302),
                new PlannedHeal(113.32, -1, 3, 943, true, 1001874),
                new PlannedHeal(113.32, -1, 4, 1022, true, 1001874),
                new PlannedHeal(113.32, -1, 6, 1015, true, 1001874),
                new PlannedHeal(113.45, -1, 5, 1405, true, 1001874),
                new PlannedHeal(113.45, -1, 7, 1028, true, 1001874),
                new PlannedHeal(113.54, -1, 0, 1011, true, 1001874),
                new PlannedHeal(113.59, -1, 1, 1352, true, 1001874),
                new PlannedHeal(113.59, -1, 2, 936, true, 1001874),
            });

        /// <summary>
        /// 配置 E 的 P1B（限制器減檔 → 正義飛踢）：那一場 28.09 秒。出招 4 次（綁定用，不含 Autos 的招式；和上一下相隔超過 HitGap 秒算下一次）。
        /// 計畫：狀態（At, Source, Target, Status, Seconds, Buster）Target −1＝P1 的敵人（活水、手、人偶、巡航驅逐者）、演出（At, Source, Action, Target）、
        /// 治療（At, Source, Target, Amount, Tick, Ability；Source −1＝非隊員，例如寵物；不含 FF Logs 的 Combined HoTs），都依時間排序。
        /// </summary>
        internal static readonly IncomingPhase P1B_E = new IncomingPhase(1, 2.24, // 出招間隔（秒）
            new uint[0], // 不算出招：沒有
            new double[] { 9.50, 14.13, 18.76, 23.42 },
            new PlannedStatus[]
            {
                new PlannedStatus(0.00, 4, 4, 1179, 9.5f, 0), // D1 → D1 金剛極意
                new PlannedStatus(0.09, 3, 0, 297, 30.0f, 0, 2735), // H2 → MT 鼓舞
                new PlannedStatus(0.09, 3, 1, 297, 30.0f, 0, 2829), // H2 → ST 鼓舞
                new PlannedStatus(0.09, 3, 2, 297, 30.0f, 0, 2800), // H2 → H1 鼓舞
                new PlannedStatus(0.09, 3, 3, 297, 30.0f, 0), // H2 → H2 鼓舞
                new PlannedStatus(0.09, 3, 4, 297, 30.0f, 0, 2780), // H2 → D1 鼓舞
                new PlannedStatus(0.09, 3, 5, 297, 30.0f, 0, 2726), // H2 → D2 鼓舞
                new PlannedStatus(0.09, 3, 6, 297, 30.0f, 0, 2756), // H2 → D3 鼓舞
                new PlannedStatus(0.09, 3, 7, 297, 30.0f, 0, 2760), // H2 → D4 鼓舞
                new PlannedStatus(25.29, 3, 0, 297, 30.0f, 0, 0, 4, 1.87), // H2 → MT 鼓舞
                new PlannedStatus(25.29, 3, 1, 297, 30.0f, 0, 0, 4, 1.87), // H2 → ST 鼓舞
                new PlannedStatus(25.29, 3, 2, 297, 30.0f, 0, 0, 4, 1.87), // H2 → H1 鼓舞
                new PlannedStatus(25.29, 3, 3, 297, 30.0f, 0, 0, 4, 1.87), // H2 → H2 鼓舞
                new PlannedStatus(25.29, 3, 4, 297, 30.0f, 0, 0, 4, 1.87), // H2 → D1 鼓舞
                new PlannedStatus(25.29, 3, 5, 297, 30.0f, 0, 0, 4, 1.87), // H2 → D2 鼓舞
                new PlannedStatus(25.29, 3, 6, 297, 30.0f, 0, 0, 4, 1.87), // H2 → D3 鼓舞
                new PlannedStatus(25.29, 3, 7, 297, 30.0f, 0, 0, 4, 1.87), // H2 → D4 鼓舞
                new PlannedStatus(25.37, 0, 0, 1839, 2.7f, 0, 0, 4, 1.95), // MT → MT 光之心
                new PlannedStatus(25.51, 0, 5, 1839, 2.6f, 0, 0, 4, 2.09), // MT → D2 光之心
                new PlannedStatus(25.64, 0, 3, 1839, 2.4f, 0, 0, 4, 2.22), // MT → H2 光之心
                new PlannedStatus(25.77, 0, 4, 1839, 2.3f, 0, 0, 4, 2.35), // MT → D1 光之心
                new PlannedStatus(25.91, 0, 2, 1839, 2.2f, 0, 0, 4, 2.49), // MT → H1 光之心
                new PlannedStatus(26.04, 0, 1, 1839, 2.0f, 0, 0, 4, 2.62), // MT → ST 光之心
                new PlannedStatus(26.17, 0, 7, 1839, 1.9f, 0, 0, 4, 2.75), // MT → D4 光之心
                new PlannedStatus(26.31, 0, 6, 1839, 1.8f, 0, 0, 4, 2.89), // MT → D3 光之心
                new PlannedStatus(26.31, 1, 1, 1894, 1.8f, 0, 0, 4, 2.89), // ST → ST 暗黑布道
                new PlannedStatus(26.44, 1, 4, 1894, 1.6f, 0, 0, 4, 3.02), // ST → D1 暗黑布道
                new PlannedStatus(26.57, 1, 6, 1894, 1.5f, 0, 0, 4, 3.15), // ST → D3 暗黑布道
                new PlannedStatus(26.71, 1, 2, 1894, 1.4f, 0, 0, 4, 3.29), // ST → H1 暗黑布道
                new PlannedStatus(26.84, 1, 0, 1894, 1.2f, 0, 0, 4, 3.42), // ST → MT 暗黑布道
                new PlannedStatus(26.97, 1, 7, 1894, 1.1f, 0), // ST → D4 暗黑布道
                new PlannedStatus(27.11, 1, 3, 1894, 1.0f, 0), // ST → H2 暗黑布道
                new PlannedStatus(27.24, 1, 5, 1894, 0.8f, 0), // ST → D2 暗黑布道
                new PlannedStatus(27.38, 7, 7, 3686, 10.0f, 0), // D4 → D4 坦培拉塗層
                new PlannedStatus(27.96, 3, 0, 299, 0.1f, 0), // H2 → MT 野戰治療陣
                new PlannedStatus(27.96, 3, 1, 299, 0.1f, 0), // H2 → ST 野戰治療陣
                new PlannedStatus(27.96, 3, 2, 299, 0.1f, 0), // H2 → H1 野戰治療陣
                new PlannedStatus(27.96, 3, 3, 299, 0.1f, 0), // H2 → H2 野戰治療陣
                new PlannedStatus(27.96, 3, 4, 299, 0.1f, 0), // H2 → D1 野戰治療陣
                new PlannedStatus(27.96, 3, 5, 299, 0.1f, 0), // H2 → D2 野戰治療陣
                new PlannedStatus(27.96, 3, 6, 299, 0.1f, 0), // H2 → D3 野戰治療陣
                new PlannedStatus(27.96, 3, 7, 299, 0.1f, 0), // H2 → D4 野戰治療陣
            },
            new PlannedCast[]
            {
                new PlannedCast(0.09, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(1.07, 3, 3586, 3), // H2 技能 3586（Emergency Tactics）
                new PlannedCast(2.71, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(3.11, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(18.35, 2, 16534, -1), // H1 狂喜之心
                new PlannedCast(24.71, 0, 16160, -1), // MT 光之心
                new PlannedCast(25.29, 3, 186, -1), // H2 技能 186（Succor）
                new PlannedCast(25.64, 1, 16471, -1), // ST 暗黑布道
                new PlannedCast(25.95, 2, 133, -1), // H1 技能 133（Medica II）
                new PlannedCast(27.29, 3, 188, -1), // H2 技能 188（Sacred Soil）
                new PlannedCast(27.38, 7, 34685, 7), // D4 坦培拉塗層
            },
            new PlannedHeal[]
            {
                new PlannedHeal(0.67, 4, 4, 322, true, 1302),
                new PlannedHeal(0.76, 7, 7, 294, true, 1302),
                new PlannedHeal(0.98, 4, 4, 4446, false, 36944),
                new PlannedHeal(1.07, 0, 0, 461, true, 1302),
                new PlannedHeal(1.11, 4, 1, 4389, false, 36944),
                new PlannedHeal(1.20, 3, 3, 2509, false, 186),
                new PlannedHeal(1.24, 4, 7, 4195, false, 36944),
                new PlannedHeal(1.33, 3, 5, 2371, false, 186),
                new PlannedHeal(1.47, 3, 7, 2400, false, 186),
                new PlannedHeal(1.51, 4, 3, 2687, false, 36944),
                new PlannedHeal(1.60, 3, 2, 2435, false, 186),
                new PlannedHeal(1.64, 4, 0, 4366, false, 36944),
                new PlannedHeal(1.73, 3, 1, 2460, false, 186),
                new PlannedHeal(1.87, 3, 4, 2418, false, 186),
                new PlannedHeal(2.00, 3, 6, 2397, false, 186),
                new PlannedHeal(2.13, 3, 0, 2379, false, 186),
                new PlannedHeal(2.40, 1, 1, 466, true, 1302),
                new PlannedHeal(2.62, -1, 0, 1603, false, 802),
                new PlannedHeal(2.71, -1, 3, 966, true, 1001874),
                new PlannedHeal(2.71, -1, 4, 985, true, 1001874),
                new PlannedHeal(2.71, -1, 6, 1316, true, 1001874),
                new PlannedHeal(2.84, -1, 5, 967, true, 1001874),
                new PlannedHeal(2.84, -1, 7, 1017, true, 1001874),
                new PlannedHeal(2.89, -1, 0, 1346, true, 1001874),
                new PlannedHeal(2.93, -1, 1, 1446, true, 1001874),
                new PlannedHeal(2.93, -1, 2, 1024, true, 1001874),
                new PlannedHeal(3.55, 2, 2, 2522, false, 133),
                new PlannedHeal(3.69, 2, 6, 2590, false, 133),
                new PlannedHeal(3.69, 4, 4, 322, true, 1302),
                new PlannedHeal(3.78, 7, 7, 294, true, 1302),
                new PlannedHeal(3.82, 2, 7, 4247, false, 133),
                new PlannedHeal(3.95, 2, 0, 2521, false, 133),
                new PlannedHeal(4.09, 0, 0, 461, true, 1302),
                new PlannedHeal(4.09, 2, 1, 2569, false, 133),
                new PlannedHeal(4.22, 2, 4, 4238, false, 133),
                new PlannedHeal(4.35, 2, 3, 2622, false, 133),
                new PlannedHeal(4.49, 2, 5, 4251, false, 133),
                new PlannedHeal(4.49, 3, 1, 2467, false, 186),
                new PlannedHeal(4.49, 3, 1, 2837, false, 3586),
                new PlannedHeal(4.62, 3, 0, 2422, false, 186),
                new PlannedHeal(4.62, 3, 0, 2785, false, 3586),
                new PlannedHeal(4.75, 3, 7, 2369, false, 186),
                new PlannedHeal(4.75, 3, 7, 2724, false, 3586),
                new PlannedHeal(5.15, 3, 4, 2449, false, 186),
                new PlannedHeal(5.15, 3, 4, 2816, false, 3586),
                new PlannedHeal(5.42, 1, 1, 466, true, 1302),
                new PlannedHeal(5.68, 2, 3, 1318, true, 1000150),
                new PlannedHeal(5.68, 2, 4, 1237, true, 1000150),
                new PlannedHeal(5.68, 2, 6, 1303, true, 1000150),
                new PlannedHeal(5.86, 2, 5, 1289, true, 1000150),
                new PlannedHeal(5.86, 2, 7, 1337, true, 1000150),
                new PlannedHeal(5.91, 2, 0, 1976, true, 1000150),
                new PlannedHeal(5.95, 2, 1, 1292, true, 1000150),
                new PlannedHeal(5.95, 2, 2, 1330, true, 1000150),
                new PlannedHeal(8.70, 2, 3, 2151, true, 1000150),
                new PlannedHeal(8.70, 2, 4, 1262, true, 1000150),
                new PlannedHeal(8.70, 2, 6, 1281, true, 1000150),
                new PlannedHeal(8.84, 2, 5, 1997, true, 1000150),
                new PlannedHeal(8.84, 2, 7, 1237, true, 1000150),
                new PlannedHeal(8.88, 2, 0, 1218, true, 1000150),
                new PlannedHeal(8.92, 2, 1, 1340, true, 1000150),
                new PlannedHeal(8.92, 2, 2, 1306, true, 1000150),
                new PlannedHeal(11.14, -1, 1, 1585, false, 802, 1, 1.33),
                new PlannedHeal(11.41, 1, 1, 466, true, 1302),
                new PlannedHeal(11.72, 2, 3, 1298, true, 1000150),
                new PlannedHeal(11.72, 2, 4, 1230, true, 1000150),
                new PlannedHeal(11.72, 2, 6, 1312, true, 1000150),
                new PlannedHeal(11.86, 2, 5, 1299, true, 1000150),
                new PlannedHeal(11.86, 2, 7, 1300, true, 1000150),
                new PlannedHeal(11.86, 6, 6, 292, true, 1302),
                new PlannedHeal(11.90, 2, 0, 2067, true, 1000150),
                new PlannedHeal(11.95, 2, 1, 1968, true, 1000150),
                new PlannedHeal(11.95, 2, 2, 1290, true, 1000150),
                new PlannedHeal(14.35, -1, 6, 1598, false, 802, 2, -0.09),
                new PlannedHeal(14.40, 1, 1, 466, true, 1302),
                new PlannedHeal(14.71, 2, 3, 2162, true, 1000150),
                new PlannedHeal(14.71, 2, 4, 1281, true, 1000150),
                new PlannedHeal(14.71, 2, 6, 1305, true, 1000150),
                new PlannedHeal(14.84, 2, 5, 2131, true, 1000150),
                new PlannedHeal(14.84, 2, 7, 1256, true, 1000150),
                new PlannedHeal(14.89, 2, 0, 2118, true, 1000150),
                new PlannedHeal(14.89, 6, 6, 292, true, 1302),
                new PlannedHeal(14.93, 2, 1, 1332, true, 1000150),
                new PlannedHeal(14.93, 2, 2, 1323, true, 1000150),
                new PlannedHeal(15.38, 5, 5, 323, true, 1302),
                new PlannedHeal(17.33, 2, 2, 294, true, 1302),
                new PlannedHeal(17.42, 1, 1, 466, true, 1302),
                new PlannedHeal(17.69, 2, 3, 1309, true, 1000150),
                new PlannedHeal(17.69, 2, 4, 2170, true, 1000150),
                new PlannedHeal(17.69, 2, 6, 1976, true, 1000150),
                new PlannedHeal(17.82, 2, 5, 1294, true, 1000150),
                new PlannedHeal(17.82, 2, 7, 1293, true, 1000150),
                new PlannedHeal(17.87, 6, 6, 292, true, 1302),
                new PlannedHeal(17.91, 2, 0, 1252, true, 1000150),
                new PlannedHeal(17.96, 2, 1, 1310, true, 1000150),
                new PlannedHeal(17.96, 2, 2, 1259, true, 1000150),
                new PlannedHeal(18.31, -1, 2, 1613, false, 802, 3, -0.76),
                new PlannedHeal(18.35, 5, 5, 323, true, 1302),
                new PlannedHeal(18.93, 2, 2, 3923, false, 16534, 3, -0.13),
                new PlannedHeal(19.47, 2, 5, 3966, false, 16534, 3, 0.40),
                new PlannedHeal(20.35, 2, 2, 294, true, 1302),
                new PlannedHeal(20.89, 6, 6, 292, true, 1302),
                new PlannedHeal(21.38, 5, 5, 323, true, 1302),
                new PlannedHeal(21.69, -1, 2, 1594, false, 802, 3, 2.62),
                new PlannedHeal(21.69, 4, 4, 322, true, 1302),
                new PlannedHeal(21.78, 7, 7, 294, true, 1302),
                new PlannedHeal(23.38, 2, 2, 294, true, 1302),
                new PlannedHeal(23.86, 6, 6, 292, true, 1302),
                new PlannedHeal(24.35, 5, 5, 323, true, 1302),
                new PlannedHeal(24.66, 4, 4, 322, true, 1302),
                new PlannedHeal(24.80, 7, 7, 294, true, 1302),
                new PlannedHeal(25.06, 0, 0, 461, true, 1302),
                new PlannedHeal(25.51, -1, 7, 1605, false, 802, 4, 1.78),
                new PlannedHeal(26.13, 3, 3, 293, true, 1302),
                new PlannedHeal(26.35, 2, 2, 294, true, 1302),
                new PlannedHeal(26.40, 3, 3, 2420, false, 186, 4, 2.67),
                new PlannedHeal(26.53, 3, 0, 2393, false, 186, 4, 2.80),
                new PlannedHeal(26.66, 3, 2, 2461, false, 186, 4, 2.93),
                new PlannedHeal(26.80, 2, 2, 4121, false, 133, 4, 3.07),
                new PlannedHeal(26.80, 3, 4, 2402, false, 186, 4, 3.07),
                new PlannedHeal(26.89, 6, 6, 292, true, 1302),
                new PlannedHeal(26.93, 2, 2, 1269, true, 1000150),
                new PlannedHeal(26.93, 2, 4, 2514, false, 133, 4, 3.20),
                new PlannedHeal(26.93, 3, 5, 2429, false, 186, 4, 3.20),
                new PlannedHeal(27.06, 2, 1, 2581, false, 133, 4, 3.33),
                new PlannedHeal(27.06, 3, 1, 2423, false, 186, 4, 3.33),
                new PlannedHeal(27.20, 2, 0, 2605, false, 133, 4, 3.47),
                new PlannedHeal(27.20, 3, 6, 2385, false, 186, 4, 3.47),
                new PlannedHeal(27.33, 2, 6, 2633, false, 133, 4, 3.60),
                new PlannedHeal(27.33, 3, 7, 2405, false, 186, 4, 3.60),
                new PlannedHeal(27.38, 5, 5, 323, true, 1302),
                new PlannedHeal(27.47, 2, 7, 2520, false, 133),
                new PlannedHeal(27.60, 2, 3, 2490, false, 133),
                new PlannedHeal(27.69, 4, 4, 322, true, 1302),
                new PlannedHeal(27.73, 2, 5, 4161, false, 133),
                new PlannedHeal(27.78, 7, 7, 294, true, 1302),
                new PlannedHeal(27.96, 3, 0, 1266, true, 1001944),
                new PlannedHeal(27.96, 3, 1, 1291, true, 1001944),
                new PlannedHeal(27.96, 3, 2, 1273, true, 1001944),
                new PlannedHeal(27.96, 3, 3, 1235, true, 1001944),
                new PlannedHeal(27.96, 3, 4, 2035, true, 1001944),
                new PlannedHeal(27.96, 3, 5, 1270, true, 1001944),
                new PlannedHeal(27.96, 3, 6, 1241, true, 1001944),
                new PlannedHeal(27.96, 3, 7, 1233, true, 1001944),
            });

        /// <summary>
        /// 五組假隊友配置（A～E，設計文件〈五組配置〉）：職業與血量上限（那一場 P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。
        /// 放在各段資料的後面：靜態欄位照文字順序初始化，Lineups 要用到上面的 P1A_*／P1B_*。
        /// </summary>
        internal static readonly TeaLineup[] Lineups =
        {
            // 配置 A：暗騎、戰士、占星、賢者、武士、奪魂、舞者、赤魔
            new TeaLineup("A", new uint[] { 32, 21, 33, 40, 34, 39, 38, 35 }, new double[] { 46370, 46470, 29247, 29247, 32354, 32774, 32067, 29266 }, P1A_A, P1B_A),
            // 配置 B：暗騎、騎士、白魔、賢者、武士、舞者、黑魔、召喚
            new TeaLineup("B", new uint[] { 32, 19, 24, 40, 34, 38, 25, 27 }, new double[] { 46503, 46370, 29435, 29360, 32297, 32255, 29284, 29435 }, P1A_B, P1B_B),
            // 配置 C：戰士、絕槍、白魔、學者、龍騎、忍者、舞者、召喚
            new TeaLineup("C", new uint[] { 21, 37, 24, 28, 22, 30, 38, 27 }, new double[] { 46736, 46424, 29360, 29378, 32887, 32164, 32274, 29360 }, P1A_C, P1B_C),
            // 配置 D：戰士、騎士、占星、學者、忍者、武士、舞者、黑魔
            new TeaLineup("D", new uint[] { 21, 19, 33, 28, 30, 34, 38, 25 }, new double[] { 46710, 46636, 29435, 29378, 32202, 32335, 32198, 29284 }, P1A_D, P1B_D),
            // 配置 E：絕槍、暗騎、白魔、學者、武僧、舞者、黑魔、繪靈
            new TeaLineup("E", new uint[] { 37, 32, 24, 28, 20, 38, 25, 42 }, new double[] { 46158, 46610, 29435, 29322, 32242, 32349, 29209, 29454 }, P1A_E, P1B_E),
        };
    }
}
