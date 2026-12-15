// 這個檔案由 tools/fflogs/gen_fru_incoming.py 從 FF Logs 公開通關紀錄產生（繁中服分支，2026-12-15，首領傷害 P1），請不要手動修改數值。
// 來源〔FF Logs〕：招式傷害、護盾量、出血、練習者的治療量取 9 場絕伊甸通關紀錄；假隊友的計畫、血量上限取其中一場（日野打法，1117 秒通關）。
// 減傷表的原始值寫在產生器裡〔攻略〕，執行時不讀遊戲資料。資料只有職業與小隊位置，不含玩家名稱。
// 驗證：P1 樣本裡，減傷表算出的倍率和紀錄的 multiplier 差在 ±0.03 以內的比例 98.1%（1364／1391）。
// 位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4（那一場：暗騎、騎士、白魔、賢者、龍騎、奪魂、機工、黑魔）。時間：P1 零點（開怪）起算的秒數。
using System.Collections.Generic;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U7a.Data
{
    /// <summary>絕伊甸 P1 的首領傷害資料（繁中服分支新增）。型別見 FruIncomingTypes.cs。</summary>
    internal static class FruIncomingData
    {
        /// <summary>自然回復（Regeneration）在紀錄裡的技能編號；PlannedHeal.Ability 是這個值時，練習者本人的不放（改用外掛自己的自然回復）。</summary>
        internal const uint RegenerationAbility = 1302;

        /// <summary>參考那一場八個位置的血量上限（P1 最常見的值），順序 MT ST H1 H2 D1 D2 D3 D4。</summary>
        internal static readonly double[] MaxHp = { 236295, 233156, 145158, 143683, 163437, 162865, 161743, 146693 };

        /// <summary>
        /// 每一招：未減傷傷害 ÷ 目標血量上限的中位數（非坦克、坦克），物理或魔法。鍵＝遊戲技能編號；出血是紀錄的編號（BleedAbility）。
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
        };

        /// <summary>
        /// 護盾狀態 → 完整護盾量（紀錄的血量，絕對值）：9 場紀錄裡「被打破」（用完）的那幾次被吸收總量的中位數，坦克與非坦克合併〔FF Logs〕。
        /// 給練習者自己開的盾、和計畫裡沒有實際大小（P1Statuses 的 Shield 為 0）的盾用。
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

        /// <summary>參考那一場 P1 隊員施放的減傷、護盾、無敵（At, Source, Target, Status, Seconds, Buster），依時間排序。Target −1＝首領。</summary>
        internal static readonly PlannedStatus[] P1Statuses =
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
        };

        /// <summary>參考那一場 P1 隊員的技能施放（只有演出；At, Source, Action, Target），依時間排序。Target −1＝首領或範圍技能。</summary>
        internal static readonly PlannedCast[] P1Casts =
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
        };

        /// <summary>參考那一場 P1 的治療（At, Source, Target, Amount, Tick, Ability），依時間排序。Source −1＝非隊員（例如白魔放出的鈴）。不含 FF Logs 的 Combined HoTs（重複的加總）。</summary>
        internal static readonly PlannedHeal[] P1Heals =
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
        };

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

        /// <summary>練習者的治療量：[職業][技能編號（持續回復是 1000000＋狀態編號）] → 每次治療量（含溢出）的 9 場平均，樣本少於 3 次或平均少於 100 的不收。</summary>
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
