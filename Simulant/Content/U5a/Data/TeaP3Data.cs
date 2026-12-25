using Simulant.Simulation.Geometry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P3（至尊亞歷山大）的純計算（繁中服分支新增，2026-12-16）：判決與點名的分配、各機制的站位規則、範圍幾何、易傷致死的例外。
    /// 不依賴遊戲，單元測試直接連結這個檔案。座標都以場地中心 (100,100) 為原點（x 往東、y 往南），時間以 P3 零點（至尊亞歷山大開始讀時間停止，
    /// <see cref="TeaSchedule.P3"/>）起算。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔：第 6 次開打（完整的一場）為主，第 3 次（次元斷絕全滅）交叉比對。
    /// 小隊位置：0 MT、1 ST、2 H1、3 H2、4～7 D1～D4。
    /// </summary>
    internal static class TeaP3Data
    {
        internal static bool IsTankHealer(int slot) => slot >= 0 && slot < 4;
        internal static bool IsDps(int slot) => slot >= 4 && slot < 8;

        /// <summary>模擬隊員跑步的速度（米／秒），用來檢查走位來不來得及。</summary>
        internal const float RunSpeed = 6;

        // ── 時間停止 ──

        /// <summary>〔記錄檔〕全員附加時間停止（0x45F，9 秒）的時間與解除的時間。</summary>
        internal const double FreezeStart = 9.10, FreezeEnd = 18.10;

        /// <summary>
        /// 凍結期間附加的狀態，計時從凍結結束才開始〔記錄檔〕：遊戲在凍結期間一直以原本的秒數重新附加，最後一次在 +18.10。
        /// 例如 +11.02 的重罰神判給 4 秒魔法受傷加重，實際在 +22.12 消失。凍結結束後附加的照原本的秒數。
        /// </summary>
        internal static float FrozenSeconds(float baseSeconds, double hitAt)
            => hitAt >= FreezeEnd ? baseSeconds : baseSeconds + (float)(FreezeEnd - Math.Max(hitAt, FreezeStart));

        internal enum Verdict
        {
            None,
            /// <summary>禁止接近命令（0x464）：連線的兩人要離遠。</summary>
            Restraining,
            /// <summary>強制接近命令（0x463）：連線的兩人要靠近。</summary>
            HouseArrest,
            /// <summary>加重罪（0x461）：結算時重罰神判（單體）。</summary>
            Aggravated,
            /// <summary>集團罪（0x462，只在時空潛行）：結算時連帶神判（圓 r4 分攤）。</summary>
            Shared,
        }

        /// <summary>
        /// 時間停止的判決〔記錄檔〕：禁止接近、強制接近、加重罪各給一名坦補＋一名 DPS，剩下一名坦補＋一名 DPS 沒有判決（第 6 次、第 3 次都是）。
        /// 誰拿到哪一種是隨機。回傳依小隊位置排列的判決。
        /// </summary>
        internal static Verdict[] TemporalVerdicts(Random random)
        {
            var kinds = new[] { Verdict.Restraining, Verdict.HouseArrest, Verdict.Aggravated, Verdict.None };
            var tankHealers = Shuffle(new[] { 0, 1, 2, 3 }, random);
            var dps = Shuffle(new[] { 4, 5, 6, 7 }, random);
            var result = new Verdict[8];
            for (var i = 0; i < 4; i++)
            {
                result[tankHealers[i]] = kinds[i];
                result[dps[i]] = kinds[i];
            }
            return result;
        }

        /// <summary>
        /// 時間停止凍結時（+9.10）的站位。CC 在東時〔記錄檔：第 6 次與第 3 次相同〕：
        /// 禁止接近的坦補在最西、DPS 在最東；加重罪兩人和禁止接近的坦補一起在最西（離 CC、BJ 都最遠）；
        /// 強制接近兩人在 CC (106,100) 旁，坦補北、DPS 南（吃 CC 最近的兩刀）；沒有判決的兩人在 BJ (94,100) 旁，坦補北、DPS 南（吃 BJ 兩次大火炎放射）；
        /// 禁止接近的 DPS 在東邊吃 CC 第三刀。
        /// 短線固定東、無判決固定西，CC 在西時無判決吃前兩刀、短線吃兩次大火炎放射。
        /// 只有外側的禁止接近與加重罪跟著首領換邊。
        /// </summary>
        internal static Vector2 TemporalSpot(Verdict verdict, bool tankHealer, bool cruiseChaserEast)
        {
            Vector2 spot;
            switch (verdict)
            {
                case Verdict.Restraining:
                    spot = tankHealer ? new Vector2(-18.7f, 0.1f) : new Vector2(16.0f, 0);
                    break;
                case Verdict.Aggravated:
                    spot = tankHealer ? new Vector2(-19.0f, -0.8f) : new Vector2(-18.3f, 0.8f);
                    break;
                case Verdict.HouseArrest:
                    return tankHealer ? new Vector2(6.1f, -0.9f) : new Vector2(6.3f, 2.0f);
                default:
                    return tankHealer ? new Vector2(-6.1f, -1.3f) : new Vector2(-5.9f, 2.0f);
            }
            return TemporalSide(spot, cruiseChaserEast);
        }

        /// <summary>CC 在東時的位置照原樣；CC 在西時左右鏡像（x 取反）。</summary>
        internal static Vector2 TemporalSide(Vector2 eastLayout, bool cruiseChaserEast)
            => cruiseChaserEast ? eastLayout : new Vector2(-eastLayout.X, eastLayout.Y);

        /// <summary>
        /// 時間停止時 CC 與 BJ 的位置（不動），離中心 6 米、一東一西。CC 在東時 CC (106,100)、BJ (94,100)〔記錄檔：第 6 次與第 3 次〕。
        /// 繁中服分支（2026-12-19）：使用者回報左右是隨機的〔FF Logs：15 場中 7 場 CC 在東、8 場 CC 在西〕，原本寫死 CC 在東。
        /// </summary>
        internal static Vector2 TemporalCruiseChaser(bool cruiseChaserEast) => TemporalSide(new Vector2(6, 0), cruiseChaserEast);
        internal static Vector2 TemporalBruteJustice(bool cruiseChaserEast) => TemporalSide(new Vector2(-6, 0), cruiseChaserEast);
        /// <summary>〔記錄檔〕時間停止時至尊亞歷山大的位置 (100,88)。</summary>
        internal static readonly Vector2 TemporalAlexander = new Vector2(0, -12);

        /// <summary>強制接近：兩人距離不能超過 5 米〔BossMod：TEAEnums 的註解，4.93 沒事、5.34 致死〕。</summary>
        internal const float HouseArrestMaxDistance = 5;
        /// <summary>禁止接近：兩人距離至少 30 米〔BossMod：25.45 致死、31.25 沒事〕。記錄檔成功的距離是 30.8～36.9。</summary>
        internal const float RestrainingMinDistance = 30;

        /// <summary>連線判決是否成功；不是連線判決時一律成功。</summary>
        internal static bool TetherSatisfied(Verdict verdict, float distance)
        {
            if (verdict == Verdict.HouseArrest)
                return distance <= HouseArrestMaxDistance;
            if (verdict == Verdict.Restraining)
                return distance >= RestrainingMinDistance;
            return true;
        }

        /// <summary>同一種連線判決的另一個人；沒有時回傳 -1。</summary>
        internal static int Partner(Verdict[] verdicts, int slot)
        {
            if (slot < 0 || slot >= verdicts.Length)
                return -1;
            var verdict = verdicts[slot];
            if (verdict != Verdict.Restraining && verdict != Verdict.HouseArrest)
                return -1;
            for (var other = 0; other < verdicts.Length; other++)
                if (other != slot && verdicts[other] == verdict)
                    return other;
            return -1;
        }

        /// <summary>
        /// 選第 k 個目標：依和 source 的距離排序，跳過 skip 回傳 true 的人（例如大火炎放射跳過已有火屬性耐性降低的人）。
        /// positions 的索引是小隊位置，null 表示已陣亡。沒有可選的人時回傳 -1。
        /// </summary>
        internal static int NearestEligible(IReadOnlyList<Vector2?> positions, Vector2 source, Func<int, bool> skip = null, int rank = 0)
        {
            var order = Enumerable.Range(0, positions.Count)
                .Where(slot => positions[slot].HasValue && (skip == null || !skip(slot)))
                .OrderBy(slot => Vector2.DistanceSquared(positions[slot].Value, source))
                .ToArray();
            return rank < order.Length ? order[rank] : -1;
        }

        /// <summary>離 source 最遠、還活著的人（超級跳躍）。</summary>
        internal static int Farthest(IReadOnlyList<Vector2?> positions, Vector2 source)
            => Enumerable.Range(0, positions.Count)
                .Where(slot => positions[slot].HasValue)
                .OrderByDescending(slot => Vector2.DistanceSquared(positions[slot].Value, source))
                .DefaultIfEmpty(-1)
                .First();

        // ── 範圍 ──

        /// <summary>阿爾法之劍（486B、4834）：扇形 30 米、90 度〔BossMod：AOEShapeCone(30, 45°)，角度待確認〕。技能表是 25 米，不含首領本身的半徑。</summary>
        internal static readonly ActionArea AlphaSwordArea = ActionArea.Cone(30, 90);
        /// <summary>大火炎放射（486C）：扇形 100 米、90 度〔BossMod：角度待確認〕。</summary>
        internal static readonly ActionArea FlamethrowerArea = ActionArea.Cone(100, 90);
        /// <summary>神罰射線（4A80）：以坦克為中心圓形 5 米〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea ChasteningHeatArea = ActionArea.Circle(5);
        /// <summary>神聖火焰（4A82）：扇形 24.2 米、90 度〔BossMod：DivineSpear〕。技能表是 17 米，不含首領本身的半徑。</summary>
        internal static readonly ActionArea DivineSpearArea = ActionArea.Cone(24.2f, 90);
        /// <summary>審判結晶落下（485C）：圓形 5 米〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea CrystalArea = ActionArea.Circle(5);
        /// <summary>乙太炸彈（4872）：圓形 6 米〔記錄檔：技能表〕。</summary>
        // 4872 命中後出現的場地物件，約 +87.2 秒同時隱藏。
        internal const uint AetherFieldBase = 0x1EA1C9;
        internal const double AetherFieldEnd = 87.2;
        internal static byte AetherFieldSlot(int index) => (byte)(20 + index);
        internal static float SphereScale(double time) => SphereRadius(time) / SphereRadius(0);
        internal static readonly ActionArea AetheroplasmArea = ActionArea.Circle(6);
        /// <summary>連帶神判（4862）：圓形 4 米分攤〔記錄檔：技能表；另一組在 4.5 米外沒被打到〕。</summary>
        internal static readonly ActionArea SharedSentenceArea = ActionArea.Circle(4);
        /// <summary>十字聖禮（485F、4857）：以至尊亞歷山大為中心的十字，各臂長 100、寬 16〔記錄檔：技能表；BossMod：->self〕。</summary>
        internal static readonly ActionArea SacramentArea = ActionArea.Cross(100, 16);
        /// <summary>超級跳躍（484A）：落點圓形 10 米〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea SuperJumpArea = ActionArea.Circle(10);
        /// <summary>超級摧毀者衝擊（49C3）：矩形長 50、寬 10〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea ShockwaveArea = ActionArea.Rectangle(50, 10);
        /// <summary>雷射戰輪（4855）：矩形長 70、寬 6〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea LaserArea = ActionArea.Rectangle(70, 6);
        /// <summary>
        /// 末世宣言（484C）：扇形 25.5 米、90 度〔BossMod：AOEShapeCone(25.5, 45°)；記錄檔：第 3 次差 43° 被打到、第 6 次差 48.4° 沒有〕。
        /// </summary>
        internal static readonly ActionArea ApocalypticRayArea = ActionArea.Cone(25.5f, 90);
        /// <summary>淨化射線（4A51）：圓形 5 米分攤〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea IncineratingHeatArea = ActionArea.Circle(5);
        /// <summary>計數（4850）：圓形 5 米〔記錄檔：技能表〕。</summary>
        internal static readonly ActionArea EnumerationArea = ActionArea.Circle(5);

        /// <summary>
        /// 末世宣言打不打得到某一點：扇形的頂點（BJ 的落點）也在範圍內，退到 BJ 身後（扇形的反方向）才安全。
        /// 繁中服分支（2026-12-19，使用者：「要留退路，不然會被掃到」）：原本把離頂點 1.5 米內的點排除〔推論〕，
        /// 被跳的 4 號站在落點上也不會被打到。〔記錄檔〕實戰的 4 號落地後都往外退：第 6 次 MT 在 +159.60～+162.35 之間退了約 2.2 米，
        /// 第 2～5 下時在 484C 施法點後方 2.18 米（第 1 下的位置記錄裡沒有樣本）；第 3 次 H2 在 +160.89～+163.38 之間退了約 2 米。
        /// </summary>
        internal static bool ApocalypticRayHits(Vector2 point, Vector2 origin, float heading)
            => ApocalypticRayArea.Contains(point, origin, heading);

        /// <summary>某一點朝向另一點的面向（0 南、π/2 東，同 ACT）。</summary>
        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);

        // ── 易傷致死的規則（專案規則 2 與例外） ──

        internal enum HitKind
        {
            /// <summary>一般：身上有任何易傷（魔法受傷加重、物理受傷加重、受傷加重）就致死（規則 2）。</summary>
            Default,
            /// <summary>CC 的阿爾法之劍與超級摧毀者衝擊（物理）。</summary>
            CruiseChaser,
            /// <summary>罪惡感（懺悔水池，魔法）。</summary>
            Confession,
            /// <summary>超級跳躍（484A）。</summary>
            SuperJump,
            /// <summary>大火炎放射（火）。</summary>
            Flamethrower,
        }

        /// <summary>
        /// 帶著易傷被打到會不會致死。例外都有記錄檔的證據（規則 5）：
        /// <list type="bullet">
        /// <item>CC 的阿爾法之劍、超級摧毀者衝擊是物理：帶物理受傷加重（2B7）或受傷加重（1BC）致死〔記錄檔第 3 次：H2 帶 472＋2B7 吃 114758、D3 帶 472＋1BC 吃 108241、MT 帶 472＋1BC 吃 447664，都死〕；
        /// 只帶魔法受傷加重（472）不致死〔記錄檔第 6 次：D4 16658、D3 14980、ST 6481、D1 15982 都存活〕。</item>
        /// <item>罪惡感是魔法：帶 472 或 1BC 致死〔記錄檔第 3 次：H1 帶 472（＋2B7）踩池 58870 死〕；只帶 2B7 不致死〔記錄檔第 6 次：D2 8945、H1 8390 存活〕。</item>
        /// <item>超級跳躍：只帶 2B7 不致死〔記錄檔：時空潛行 ST 帶 2B7 被跳，第 6 次 19812、第 3 次 14253 都存活〕；帶 472 或 1BC 沒有證據，照規則 2 致死。</item>
        /// <item>大火炎放射：照規則 2，另外帶火屬性耐性大幅降低（832）也致死〔推論：記錄檔裡每一下都避開有 832 的人〕。</item>
        /// </list>
        /// </summary>
        internal static bool IsLethal(HitKind kind, bool magicVulnerable, bool physicalVulnerable, bool generalVulnerable, bool fireVulnerable = false)
        {
            switch (kind)
            {
                case HitKind.CruiseChaser:
                    return physicalVulnerable || generalVulnerable;
                case HitKind.Confession:
                case HitKind.SuperJump:
                    return magicVulnerable || generalVulnerable;
                case HitKind.Flamethrower:
                    return magicVulnerable || physicalVulnerable || generalVulnerable || fireVulnerable;
                default:
                    return magicVulnerable || physicalVulnerable || generalVulnerable;
            }
        }

        // ── 時空潛行 ──

        /// <summary>至尊亞歷山大那一側的 y 方向：在北是 -1，在南是 +1。夏諾雅在對面。</summary>
        internal static float AlexanderSide(bool alexanderNorth) => alexanderNorth ? -1 : 1;

        /// <summary>〔記錄檔〕時空潛行時 BJ 在西、CC 在東，離中心 21.5 米；至尊亞歷山大在北或南（兩次各一種），夏諾雅在對面。</summary>
        internal static readonly Vector2 InceptionBruteJustice = new Vector2(-21.5f, 0), InceptionCruiseChaser = new Vector2(21.5f, 0);
        internal static Vector2 InceptionAlexander(bool alexanderNorth) => new Vector2(0, 21.5f * AlexanderSide(alexanderNorth));
        internal static Vector2 InceptionShanoa(bool alexanderNorth) => -InceptionAlexander(alexanderNorth);

        /// <summary>
        /// 四顆電漿球出現的位置〔記錄檔〕：0 西側靠近軸線（|dy| 6.38）、1 西側離軸線遠（|dy| 10.08）、2 東側靠近、3 東側遠。
        /// 西側兩顆在至尊亞歷山大那一側、東側兩顆在夏諾雅那一側（點對稱），跟著至尊亞歷山大的南北一起鏡像。
        /// </summary>
        internal static Vector2[] Plasmaspheres(bool alexanderNorth)
        {
            var side = AlexanderSide(alexanderNorth);
            return new[]
            {
                new Vector2(-20.63f, 6.38f * side),
                new Vector2(-19.10f, 10.08f * side),
                new Vector2(20.63f, -6.38f * side),
                new Vector2(19.10f, -10.08f * side),
            };
        }

        /// <summary>電漿球的目標要把球帶到的位置與爆炸點的半徑〔記錄檔：爆炸點離中心約 17.5 米〕。</summary>
        internal const float SphereSpotRadius = 17.5f;

        /// <summary>
        /// 電漿球的碰撞半徑：每 2 秒多一層 0x3F8，球就縮小一點〔記錄檔：第 6 次 +61.20、+63.21、+65.22、+67.22 各加一層，
        /// 記錄到的半徑依序約 2.59→2.55→2.14→2.10→1.69→1.65→1.23→1.20〕。加層前取 3 米〔推論：記錄檔第一層之前沒有半徑可比〕。
        /// </summary>
        internal static float SphereRadius(double time)
        {
            if (time < 61.20)
                return 3.0f;
            if (time < 63.21)
                return 2.55f;
            if (time < 65.22)
                return 2.10f;
            if (time < 67.22)
                return 1.65f;
            return 1.20f;
        }

        /// <summary>
        /// 被電漿球指向的人要去的位置（＝爆炸點）〔記錄檔：第 6 次與第 3 次規則一致；BossMod P3Inception1 的分配相同〕：
        /// 西側靠近軸線的球 → 東側、至尊亞歷山大那邊的斜角；西側遠的球 → 東邊正位；東側靠近的球 → 西邊正位；東側遠的球 → 西側、至尊亞歷山大那邊的斜角。
        /// 也就是把球拉到對面、拉最遠。
        /// </summary>
        internal static Vector2 SphereDestination(int sphere, bool alexanderNorth)
        {
            var side = AlexanderSide(alexanderNorth);
            var diagonal = SphereSpotRadius / (float)Math.Sqrt(2);
            switch (sphere)
            {
                case 0:
                    return new Vector2(diagonal, diagonal * side);
                case 1:
                    return new Vector2(SphereSpotRadius, 0);
                case 2:
                    return new Vector2(-SphereSpotRadius, 0);
                default:
                    return new Vector2(-diagonal, diagonal * side);
            }
        }

        /// <summary>
        /// 審判結晶的落點〔記錄檔〕：x＝±5，在夏諾雅那一側離中心 7.7 與 18 米。0 近西、1 近東、2 遠西、3 遠東。
        /// </summary>
        internal static Vector2 CrystalSpot(int index, bool alexanderNorth)
        {
            var shanoa = -AlexanderSide(alexanderNorth);
            var x = index % 2 == 0 ? -5f : 5f;
            var y = index < 2 ? 7.7f : 18f;
            return new Vector2(x, y * shanoa);
        }

        /// <summary>
        /// 結晶點名的人各去哪一格〔自訂〕：記錄檔兩次看不出規則（第 6 次近東 ST、近西 D3、遠東 D4、遠西 D2；第 3 次遠東 MT、遠西 H1、近東 D1、近西 ST），
        /// 依本輪洗牌順序填 近西 → 近東 → 遠西 → 遠東。回傳每個小隊位置對應的格子（沒有結晶的人是 -1）。
        /// </summary>
        internal static int[] AssignCrystals(IEnumerable<int> crystalSlots)
        {
            var result = Enumerable.Repeat(-1, 8).ToArray();
            var index = 0;
            foreach (var slot in crystalSlots)
                if (slot >= 0 && slot < 8 && result[slot] < 0 && index < 4)
                    result[slot] = index++;
            return result;
        }

        // ── 審判結晶與電漿球的失敗條件（繁中服分支，2026-12-19 稽核後補上）──

        /// <summary>
        /// 真心碰到審判結晶的距離：結晶中心離真心的路線（出現點到停下的位置）不超過這個距離才吸收得到。
        /// 〔記錄檔〕真心碰到時離結晶約 5～5.5 米；照記錄檔的擺法，近側結晶離路線終點 5.27 米。取 6 米，留站位誤差〔推論〕。
        /// </summary>
        internal const float HeartContact = 6;
        /// <summary>
        /// 兩個結晶區重疊就破碎〔攻略：灰機、MR〕。結晶區的大小攻略沒寫；記錄檔的擺法相鄰兩顆剛好相距 10 米（落下的圓是 5 米），
        /// 所以結晶區一定比 5 米小。取中心距離小於 8 米算重疊〔推論〕。
        /// </summary>
        internal const float CrystalOverlapDistance = 8;
        /// <summary>結晶碰到至尊亞歷山大就破碎〔攻略：灰機、MR〕：中心距離小於 4 米（同上推論的結晶區）加上至尊亞歷山大的半徑〔推論〕。</summary>
        internal const float CrystalAlexanderMargin = 4;
        /// <summary>兩個乙太炸彈（圓 6 米）的範圍重疊 → 超電磁爆發（團滅）〔攻略：灰機、MR、CGW〕：中心距離小於 12 米。照記錄檔的落點相鄰兩顆約 13.4 米。</summary>
        internal const float AetheroplasmOverlapDistance = 12;

        /// <summary>未經過 P3 結晶判定的單段練習保留影子。全程只在真心吃滿四顆時顯示。</summary>
        internal static bool CanSeeFutureSelf(int? absorbed) => !absorbed.HasValue || absorbed.Value == 4;

        internal enum CrystalFate
        {
            /// <summary>沒有落下（沒有點名或點名的人不在）。</summary>
            Missing,
            /// <summary>真心吸收得到。</summary>
            Absorbed,
            /// <summary>和另一顆的結晶區重疊，落下就破碎。</summary>
            Overlap,
            /// <summary>碰到至尊亞歷山大，落下就破碎。</summary>
            TouchedAlexander,
            /// <summary>不在真心的路線上，真心吸收不到。</summary>
            OffPath,
        }

        /// <summary>
        /// 四顆審判結晶的結果。positions：各顆的落點（相對場地中心，沒有落下為 null）；alexander：至尊亞歷山大的位置與半徑。
        /// 重疊與碰到至尊亞歷山大優先（落下就破碎），其次看在不在真心的路線上。
        /// </summary>
        internal static CrystalFate[] JudgeCrystals(IReadOnlyList<Vector2?> positions, bool alexanderNorth, Vector2 alexander, float alexanderHitbox)
        {
            var fates = new CrystalFate[positions.Count];
            var start = TrueHeartStart(alexanderNorth);
            for (var i = 0; i < positions.Count; i++)
            {
                if (!positions[i].HasValue)
                {
                    fates[i] = CrystalFate.Missing;
                    continue;
                }
                var p = positions[i].Value;
                if (Enumerable.Range(0, positions.Count).Any(j => j != i && positions[j].HasValue && Vector2.Distance(p, positions[j].Value) < CrystalOverlapDistance))
                    fates[i] = CrystalFate.Overlap;
                else if (Vector2.Distance(p, alexander) < CrystalAlexanderMargin + alexanderHitbox)
                    fates[i] = CrystalFate.TouchedAlexander;
                else if (DistanceToSegment(p, start, TrueHeartStop(alexanderNorth)) > HeartContact)
                    fates[i] = CrystalFate.OffPath;
                else
                    fates[i] = CrystalFate.Absorbed;
            }
            return fates;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var t = ab.LengthSquared() < 1e-6f ? 0 : Math.Max(0, Math.Min(1, Vector2.Dot(point - a, ab) / ab.LengthSquared()));
            return Vector2.Distance(point, a + ab * t);
        }

        /// <summary>真心出現的位置（夏諾雅腳下往中心 0.5 米）與停下的位置〔記錄檔：第 6 次 (100,121) → (100,109.36)；第 3 次 (100,79) → (100,93.74)〕。</summary>
        internal static Vector2 TrueHeartStart(bool alexanderNorth) => new Vector2(0, 21 * -AlexanderSide(alexanderNorth));
        internal static Vector2 TrueHeartStop(bool alexanderNorth) => new Vector2(0, 9.36f * -AlexanderSide(alexanderNorth));

        /// <summary>
        /// 大火炎放射（BJ 在西）的站位〔記錄檔：第 6 次〕：MT 在西邊 (−18.2,0)、ST 往夏諾雅那側偏 5 米，其他人在至尊亞歷山大那側的西斜角 (−13,∓13)。
        /// 第 1 下打 MT、第 2 下打 ST、第 3 下打到人群（記錄檔兩次都這樣，各約 20k，是打法）。others 是人群裡的第幾個（0～5），稍微錯開。
        /// </summary>
        internal static Vector2 FlamethrowerSpot(int slot, bool alexanderNorth, int others)
        {
            var side = AlexanderSide(alexanderNorth);
            if (slot == 0)
                return new Vector2(-18.2f, 0);
            if (slot == 1)
                return new Vector2(-18.2f, 5 * -side);
            var dx = (others % 3 - 1) * 0.9f;
            var dy = (others / 3) * 0.9f;
            return new Vector2(-13 + dx, (13 - dy) * side);
        }

        /// <summary>
        /// 時空潛行的判決〔記錄檔：第 6 次與第 3 次都是 MT、H1、H2 沒有判決，禁止接近都是 ST＋一名 DPS〕：
        /// DPS 裡一名禁止接近、一名集團罪、兩名加重罪（隨機）。這裡先給 ST，坦克由 <see cref="WithRestrainingTank"/> 再抽。
        /// </summary>
        internal static Verdict[] InceptionVerdicts(Random random)
        {
            var result = new Verdict[8];
            result[1] = Verdict.Restraining;
            var dps = Shuffle(new[] { 4, 5, 6, 7 }, random);
            result[dps[0]] = Verdict.Restraining;
            result[dps[1]] = Verdict.Shared;
            result[dps[2]] = Verdict.Aggravated;
            result[dps[3]] = Verdict.Aggravated;
            return result;
        }

        /// <summary>
        /// 繁中服分支（2026-12-19，使用者：「MT 或 ST 都有可能拿到」）：時空潛行拿禁止接近的坦克改成 MT（0）或 ST（1）。
        /// 記錄檔兩次都是 ST，所以以前固定給 ST。回傳新的陣列；tank 是 1 時內容不變。
        /// </summary>
        internal static Verdict[] WithRestrainingTank(Verdict[] verdicts, int tank)
        {
            var result = (Verdict[])verdicts.Clone();
            var other = tank == 0 ? 1 : 0;
            var held = result[0] == Verdict.Restraining ? 0 : result[1] == Verdict.Restraining ? 1 : -1;
            if (held >= 0 && held != tank)
            {
                result[tank] = result[held];
                result[other] = Verdict.None;
            }
            return result;
        }

        /// <summary>時空潛行拿禁止接近的坦克（沒有時回傳 -1）。</summary>
        internal static int RestrainingTank(Verdict[] verdicts)
            => verdicts[0] == Verdict.Restraining ? 0 : verdicts[1] == Verdict.Restraining ? 1 : -1;

        /// <summary>
        /// 時空潛行最後至尊亞歷山大出現的位置〔記錄檔〕：第 6 次 (80.14,91.77) 西北、第 3 次 (119.86,91.77) 東北。
        /// 兩次都在北半，東西不同，規則不明，所以隨機選東或西〔推論〕。
        /// </summary>
        internal static Vector2 InceptionAppearPoint(bool east) => new Vector2(east ? 19.86f : -19.86f, -8.23f);

        /// <summary>出現後面向場地中心〔記錄檔：第 6 次 1.18、第 3 次 −1.18〕。</summary>
        internal static float InceptionAppearHeading(bool east) => HeadingTo(InceptionAppearPoint(east), Vector2.Zero);

        /// <summary>
        /// 十字聖禮（485F）外的兩個「口袋」：從出現點朝中心 20 米、往兩側 18 米〔記錄檔：第 6 次集團罪組 (90.4,115.7)、其他 (108.6,84)；
        /// 第 3 次 (94.6,82.5)、(100.3,116.5)。兩組都離十字主軸約 17～18 米〕。以真心消失點為北，集團罪 DPS 和雙坦在左，其他人在右。
        /// </summary>
        internal static Vector2 InceptionPocket(bool appearEast, bool sharedGroup)
        {
            var origin = InceptionAppearPoint(appearEast);
            var north = Vector2.Normalize(origin);
            var left = new Vector2(north.Y, -north.X);
            return ClampRadius(origin - north * 20 + left * (sharedGroup ? 18 : -18), 18.2f);
        }

        /// <summary>
        /// 時空潛行最後到最東邊引導殘暴正義號超級跳躍的坦克：ST（1）。
        /// 繁中服分支（2026-12-19）：使用者回報 MT 拿禁止接近時是 MT 去 B 點，使用者的打法是 ST 去。
        /// 12-19 早先把「去最東邊」綁在「拿禁止接近的坦克」上，那是推論（記錄檔兩次 ST 都同時拿禁止接近，分不出來）。
        /// 〔記錄檔：第 6 次、第 3 次都是 ST 被跳〕〔FF Logs：15 場中 9 場被跳的坦克不是拿禁止接近的那位，遊戲沒有規定，是各隊的打法〕〔自訂：使用者決定 ST 固定去〕。
        /// </summary>
        internal const int InceptionSuperJumpTank = 1;

        /// <summary>
        /// CC 三刀時在東邊 7 米排一排的人（<see cref="InceptionBladeSpot"/> 的 others）：除了 ST（引導超級跳躍）、H1、H2、禁止接近的 DPS 以外的人，
        /// 依小隊位置排列（4 人：MT、集團罪 DPS、兩名加重罪 DPS）。MT 拿禁止接近時也在這一排（他帶著連帶神判的物理受傷加重，不能吃刀）。
        /// </summary>
        internal static List<int> InceptionBladeOthers(Verdict[] verdicts)
            => Enumerable.Range(0, 8)
                .Where(slot => slot != InceptionSuperJumpTank && slot != 2 && slot != 3 && !(IsDps(slot) && verdicts[slot] == Verdict.Restraining))
                .ToList();

        /// <summary>
        /// 時空潛行十字聖禮之後、CC 在中心連砍三刀時的站位〔記錄檔：第 6 次〕：沒有易傷的 H1 在 CC 北 2 米、H2 在南 2 米、禁止接近的 DPS 在西 2 米，
        /// 吃最近的三刀；ST 到最東吃超級跳躍（BJ 在西，跳最遠的人）；其他人（帶著判決易傷）在東邊 7 米。
        /// others 是第幾個（0～3，見 <see cref="InceptionBladeOthers"/>）。
        /// 繁中服分支（2026-12-19）：使用者決定。不管誰拿禁止接近，都是 ST 去最東（<see cref="InceptionSuperJumpTank"/>）。
        /// 吃第三刀的只有禁止接近的 DPS：MT 拿禁止接近時在東邊 7 米那一排（他和集團罪一起分攤、帶著物理受傷加重，吃刀會死）。
        /// </summary>
        internal static Vector2 InceptionBladeSpot(int slot, Verdict verdict, int others)
        {
            if (slot == 2)
                return new Vector2(0, -2);
            if (slot == 3)
                return new Vector2(0, 2);
            if (slot == InceptionSuperJumpTank)
                return new Vector2(19.2f, 0);
            if (IsDps(slot) && verdict == Verdict.Restraining)
                return new Vector2(-2, 0);
            return new Vector2(7.2f, -1.8f + 1.2f * others);
        }

        // ── 次元斷絕 ──

        /// <summary>〔記錄檔〕次元斷絕時 BJ 在西北 (84.8,84.8)、CC 在東北 (115.2,84.8)、至尊亞歷山大在南 (100,121.5) 面向北。</summary>
        internal static readonly Vector2 WormholeAlexander = new Vector2(0, 21.5f);

        // 繁中服分支（2026-12-25，使用者：實戰不是固定的）：BJ、CC 的左右每輪隨機，原本固定照記錄檔（BJ 西北）。
        // 〔FF Logs〕15 場中 10 場是 BJ 在東北；〔攻略：MR〕兩邊都可能。
        internal static Vector2 WormholeBruteJustice(bool bruteJusticeEast) => new Vector2(bruteJusticeEast ? 15.2f : -15.2f, -15.2f);
        internal static Vector2 WormholeCruiseChaser(bool bruteJusticeEast) => WormholeBruteJustice(!bruteJusticeEast);

        /// <summary>
        /// 被超級跳躍跳的編號（BJ 對角的人）與末世宣言瞄準的編號〔攻略：MR〕：BJ 在西北是 4 號與 1 號，在東北是 3 號與 2 號。
        /// 單數固定在西、雙數固定在東，不跟著 BJ 換邊。
        /// </summary>
        internal static int WormholeJumpNumber(bool bruteJusticeEast) => bruteJusticeEast ? 3 : 4;
        internal static int WormholeRayNumber(bool bruteJusticeEast) => bruteJusticeEast ? 2 : 1;
        internal const float WormholeAlexanderHeading = (float)Math.PI;

        /// <summary>BJ 在東北時沿用同一組位置〔推論：沒有記錄；雷射貫穿全場，戰輪換到對面時範圍相同〕。〔記錄檔〕蒸氣戰輪在西 (78.5,100) 面向東、北 (100,78.5) 面向南，雷射戰輪沿 y＝100 與 x＝100。</summary>
        internal static readonly (Vector2 Position, float Heading)[] SteamChakrams =
        {
            (new Vector2(-21.5f, 0), (float)(Math.PI / 2)),
            (new Vector2(0, -21.5f), 0),
        };

        /// <summary>次元斷絕的編號（1～8）完全隨機〔記錄檔：兩次沒有規則〕。回傳每個小隊位置的編號。</summary>
        internal static int[] WormholeNumbers(Random random)
        {
            var numbers = Shuffle(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, random);
            return numbers;
        }

        /// <summary>
        /// 把 value 換到 index，原本在 index 的值換到 value 原本的位置，其餘不變。繁中服分支（2026-12-25）：單獨練習指定號碼用。
        /// </summary>
        internal static void SwapInto(int[] items, int index, int value)
        {
            var from = Array.IndexOf(items, value);
            if (from < 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            items[from] = items[index];
            items[index] = value;
        }

        /// <summary>
        /// 懺悔水池〔記錄檔〕：兩個、點對稱，有兩種：第 6 次西池偏南 (88.91,104.59)、東池偏北 (111.09,95.41)；第 3 次相反。
        /// westPoolSouth 為 true 是第 6 次那種。
        /// </summary>
        internal static Vector2 ConfessionPool(bool west, bool westPoolSouth)
        {
            var sy = westPoolSouth ? 1 : -1;
            return west ? new Vector2(-11.09f, 4.59f * sy) : new Vector2(11.09f, -4.59f * sy);
        }

        /// <summary>踩池的三輪〔記錄檔〕：+163.73、+167.97、+172.20；半徑 8、6、3〔BossMod：P3WormholeRepentance〕。</summary>
        internal static readonly double[] ConfessionTimes = { 163.73, 167.97, 172.20 };
        internal static readonly float[] ConfessionRadius = { 8, 6, 3 };

        // ── 懺悔水池的場地物件（繁中服分支，2026-12-19）──
        // 使用者回報懺悔水池畫成橘色的範圍預兆，實戰是黑色的水池、會縮小。原本用通用的圓形預兆（general_1bf）畫範圍。

        /// <summary>
        /// 懺悔水池三個階段的場地物件（EObj）〔記錄檔＋遊戲資料〕：1EA1DF → 1EA1E0 → 1EA1E1，SGB 依序是 sgvf_d2ac_b0982／b0983／b0984，
        /// 縮放 1／0.75／0.385，PopType 都是 2；區域 887 的版面（planmap、planevent、planlive、bg.lgb）裡沒有，所以生成時不帶版面編號。
        /// 縮放對應半徑 8／6／約 3 米（<see cref="ConfessionRadius"/>）是推論。判定只用 <see cref="ConfessionPool"/> 與 <see cref="ConfessionRadius"/>，和場地物件無關。
        /// </summary>
        internal static readonly uint[] RepentancePoolBases = { 0x1EA1DF, 0x1EA1E0, 0x1EA1E1 };

        /// <summary>
        /// 各階段生成的時間〔記錄檔 261 行 Add：第 1 階段第 6 次 +152.52（懺悔區讀完後約 1 秒，同 BossMod）；
        /// 第 2、3 階段第 3 次 +163.64、+167.72，第 6 次 +163.79、+167.74（261 行是輪詢的，只會偏晚）〕。
        /// 第 2、3 階段在前一輪罪惡感前約 0.1～0.2 秒生成。
        /// </summary>
        internal static readonly double[] RepentancePoolSpawnTimes = { 152.52, 163.64, 167.74 };
        /// <summary>各階段亮起的時間〔記錄檔：273 行 ActorControl 019D 參數 (1,2)，第 6 次〕。</summary>
        internal static readonly double[] RepentancePoolLightTimes = { 153.60, 164.66, 168.90 };
        /// <summary>各階段熄滅的時間〔記錄檔：019D 參數 (4,8)，第 6 次〕，都比該輪罪惡感早約 0.09 秒。</summary>
        internal static readonly double[] RepentancePoolDimTimes = { 163.64, 167.88, 172.11 };
        /// <summary>各階段刪除的時間〔記錄檔：261 行 Remove，第 6 次；第 3 次 +164.49、+168.98、+172.95〕。</summary>
        internal static readonly double[] RepentancePoolRemoveTimes = { 164.52, 169.08, 173.09 };
        /// <summary>〔記錄檔〕273 行 019D 的兩個參數：亮起 (1,2)、熄滅 (4,8)（同 P4 籠子的 PlayEObjAnimation）。</summary>
        internal const ushort RepentancePoolLightState = 1, RepentancePoolLightMask = 2, RepentancePoolDimState = 4, RepentancePoolDimMask = 8;

        /// <summary>
        /// 懺悔水池用的場地物件槽位（0～39）〔自訂〕：第 1、3 階段用 27（西）／28（東），第 2 階段用 38（西）／39（東）。
        /// 前後兩個階段會同時存在約 1 秒（下一階段生成後，前一階段約 1 秒後才刪除），同一個槽位再生成會先刪掉舊的，所以相鄰階段要交替。
        /// 絕 亞歷山大殲滅戰用到的槽位：P1 龍捲的水窪 24～26（TeaP1Data.PuddleEObjIndex）、P3 懺悔水池 27／28 與 38／39（這裡）、
        /// P4 時間牢獄的籠子 30～37（<see cref="TeaP4Data.PrisonCageEObjIndex"/>）。模擬替練習者的技能生成地面區域時用最低的空槽位，所以都避開低號槽位。
        /// </summary>
        internal static byte RepentancePoolSlot(int stage, bool west) => (byte)((stage == 1 ? 38 : 27) + (west ? 0 : 1));

        /// <summary>每一輪踩池的編號〔記錄檔：兩次都是 5、6 → 7、8 → 1、2；單數踩西池、雙數踩東池，3、4 號不踩〕。</summary>
        internal static int ConfessionSoaker(int round, bool west)
        {
            var odd = round == 0 ? 5 : round == 1 ? 7 : 1;
            return west ? odd : odd + 1;
        }

        /// <summary>
        /// 各編號被 CC 打的時間與招式〔記錄檔〕：單數號阿爾法之劍（CC 瞬移到他往中心 2 米處、面向他），雙數號超級摧毀者衝擊（CC 從當時的位置衝向他）。
        /// </summary>
        internal static readonly double[] CruiseChaserHits = { 159.13, 160.61, 163.37, 164.84, 167.61, 169.08, 171.85, 173.32 };

        /// <summary>CC 在每一刀阿爾法之劍前多久瞬移到位〔記錄檔：+157.77 出現、+159.13 出招〕。</summary>
        internal const double CruiseChaserTeleportLead = 1.36;

        /// <summary>單數號的阿爾法之劍：CC 瞬移到目標往中心 2 米處〔記錄檔：第 6 次 1 號 D2 (86.6,86.6)、CC (88.15,87.85)〕。</summary>
        internal static Vector2 CruiseChaserSpot(Vector2 target)
        {
            var length = target.Length();
            return length < 2.5f ? target : target - target / length * 2;
        }

        /// <summary>
        /// 各編號被打的位置（角落）〔記錄檔：第 6 次、第 3 次相同〕：1、5 號西北，2、6 號東北，3、7 號西南，4、8 號東南。
        /// CC 一律從西邊（單數號身邊）衝向東邊（雙數號）。
        /// </summary>
        internal static Vector2 WormholeCorner(int number, bool bruteJusticeEast)
        {
            // BJ 在東北〔推論〕：3 號的角落是被跳後的退路，4 號是射程外的位置（和西北側左右鏡像）。
            if (bruteJusticeEast && (number - 1) % 4 >= 2)
                return (number - 1) % 4 == 2 ? new Vector2(-13.4f, 13.4f) : new Vector2(13.9f, 13.2f);
            switch ((number - 1) % 4)
            {
                case 0:
                    return new Vector2(-13.4f, -13.4f);
                case 1:
                    return new Vector2(13.4f, -13.4f);
                case 2:
                    // 繁中服分支（2026-12-25，使用者回報 3 號被末世宣言打死）：原本 (−13.0,14.0) 離落點 25.46 米，在射程 25.5 米內，
                    // 引導的 1 號提早往南走時扇形轉過來就會掃到。改到 26.3 米（射程外），也離開十字聖禮的範圍（y≥13.5）。
                    // 〔記錄檔〕第 6 次 3 號在 (86.78,113.24)，和這裡差約 0.7 米。
                    return new Vector2(-13.9f, 13.2f);
                default:
                    return new Vector2(13.4f, 13.4f);
            }
        }

        /// <summary>
        /// 每個編號在次元斷絕裡的走位：At 是出發的時間，Spot 是目的地。照記錄檔第 6 次的打法整理，位置微調成在兩種水池都不會被
        /// 雷射戰輪、超級跳躍、末世宣言、十字聖禮、CC 的刀與衝擊、懺悔水池誤中（單元測試逐一檢查）。
        /// 規則〔記錄檔〕：1～4 號在四個角落等 CC；5、7 號在西邊，6、8 號在東邊；踩池順序 5、6 → 7、8 → 1、2；4 號被超級跳躍跳；
        /// 末世宣言從東南的落點朝 +161.54 時離 BJ 最遠的人打（照計畫是留在西北角的 1 號，方向和朝中心相同），
        /// 踩池的人站在水池外側、避開扇形〔推論：第 6 次的實際位置〕。最後全員到中心分攤淨化射線。
        /// 繁中服分支（2026-12-19，使用者回報引導超級跳躍的 4 號站在場邊、落地後沒有退到 BJ 身後）：4 號改成先在引導點
        /// （<see cref="WormholeJumpBait"/>）被跳，<see cref="WormholeJumpRetreatAt"/> 退到原本的角落（BJ 身後約 1.4 米）；
        /// 1 號留在西北角到 <see cref="WormholeRayBaitLeaveAt"/>（末世宣言朝最遠的人，使用者決定）；8 號的等待點往中線靠 0.3 米
        /// （4 號比 8 號離 BJ 遠的差距從 0.43 米變成 0.58 米）。
        /// </summary>
        internal static IReadOnlyList<(double At, Vector2 Spot)> WormholePlan(int number, bool westPoolSouth, bool bruteJusticeEast)
        {
            if (bruteJusticeEast)
                return WormholePlanEast(number, westPoolSouth);
            var sy = westPoolSouth ? 1f : -1f;
            var westPool = ConfessionPool(true, westPoolSouth);
            var eastPool = ConfessionPool(false, westPoolSouth);
            var corner = WormholeCorner(number, false);
            var plan = new List<(double, Vector2)>();
            // 繁中服分支（2026-12-19，使用者回報全程裡 D4（5 號）在次元斷絕被 6 號的超級摧毀者衝擊波及暴斃）：
            // 模擬隊員出發晚約 0.4 秒、判定又用約 0.57 秒前的位置，5 號在 CC 瞬移時還在往角落的路上，6 號的衝擊擦過 5 號（離中線 5.02 米）。
            // 以下的位置與出發時間用 .local 的搜尋指令稿調整〔自訂〕：延遲 0～1.5 秒都只打到該打的人、離範圍邊界至少 0.3 米、踩池的人在池裡 0.3 米內
            // （單元測試逐一檢查）；和原本照記錄檔整理的走位相差 1 米、0.5 秒以內，只有 5 號的等待點往南 3 米、7 號的踩池點往池中心約 1.8 米。
            switch (number)
            {
                case 1:
                    plan.Add((WormholeMoveAt, corner));
                    // 繁中服分支（2026-12-19）：原本 159.3 就離開西北角。
                    plan.Add((WormholeRayBaitLeaveAt, new Vector2(-18.5f, -0.51f * sy)));
                    plan.Add((169.65, westPool));
                    break;
                case 2:
                    plan.Add((WormholeMoveAt, corner));
                    plan.Add((164.17, new Vector2(18.3f, -3.5f * sy)));
                    plan.Add((169.8, eastPool));
                    break;
                case 3:
                    plan.Add((WormholeMoveAt, corner));
                    plan.Add((164.0, new Vector2(-18.3f, 4.4f * sy)));
                    break;
                case 4:
                    // 繁中服分支（2026-12-19）：原本從 150.0 到 164.66 一直站在角落（離中心 18.95 米），BJ 直接落在場邊、身後沒有退路。
                    // 角落 (13.4,13.4) 是記錄檔第 6 次 MT 退完、吃 CC 4 號的位置；退路不能更往南（十字聖禮東西那一臂在 y≥13.5）。
                    plan.Add((WormholeMoveAt, WormholeJumpBait(false)));
                    plan.Add((WormholeJumpRetreatAt, corner));
                    plan.Add((164.66, new Vector2(18.6f, -0.6f * sy)));
                    break;
                case 5:
                    plan.Add((WormholeMoveAt, new Vector2(-17.0f, 6.55f * sy)));
                    plan.Add((163.61, corner));
                    break;
                case 6:
                    // 東池偏南時（第 3 次那種）先在北邊等，避開雷射戰輪與超級跳躍，再進水池。
                    plan.Add((WormholeMoveAt, westPoolSouth ? new Vector2(17.6f, -4.6f) : new Vector2(17.5f, -4.0f)));
                    plan.Add((159.3, westPoolSouth ? new Vector2(17.6f, -4.6f) : new Vector2(17.4f, 2.5f)));
                    plan.Add((164.06, corner));
                    break;
                case 7:
                    plan.Add((WormholeMoveAt, new Vector2(-16.6f, -7.5f * sy)));
                    plan.Add((165.02, new Vector2(-14.47f, 6.06f * sy)));
                    plan.Add((168.1, corner));
                    break;
                default:
                    // 繁中服分支（2026-12-19）：等待點原本是 (18.4, 3.8·sy)。西池偏南時 8 號是離 BJ 第二遠的人，
                    // 往中線（y＝0）靠 0.3 米讓 4 號（被跳的人）多出 0.58 米的差距；離雷射戰輪（|y|≤3）0.5 米、離超級跳躍的落點 10.7 米。
                    plan.Add((WormholeMoveAt, new Vector2(18.4f, 3.5f * sy)));
                    plan.Add((165.38, new Vector2(15.6f, -4.59f * sy)));
                    plan.Add((168.1, corner));
                    break;
            }
            plan.Add((WormholeStackAt, StackSpot(number)));
            return plan;
        }

        /// <summary>
        /// BJ 在東北時的走位〔推論：沒有記錄〕。繁中服分支（2026-12-25）：單數在西、雙數在東〔攻略：MR〕，工作由西北側的走位左右對調
        /// （3 號做 4 號的、2 號做 1 號的）。CC 一樣先打單數再打雙數，所以時間與部分位置另外調整；單元測試檢查兩種水池、延遲 0～1.5 秒，
        /// 每個機制只打到該打的人，並離範圍邊界至少 0.3 米。
        /// </summary>
        private static IReadOnlyList<(double At, Vector2 Spot)> WormholePlanEast(int number, bool westPoolSouth)
        {
            // 東池偏南時為 1（等於西北側走位左右鏡像後的 sy）。
            var sy = westPoolSouth ? -1f : 1f;
            var corner = WormholeCorner(number, true);
            var plan = new List<(double, Vector2)>();
            switch (number)
            {
                case 1:
                    plan.Add((WormholeMoveAt, corner));
                    plan.Add((164.17, new Vector2(-18.3f, -3.5f * sy)));
                    plan.Add((169.65, ConfessionPool(true, westPoolSouth)));
                    break;
                case 2:
                    // 留在東北角引導末世宣言。
                    plan.Add((WormholeMoveAt, corner));
                    plan.Add((WormholeRayBaitLeaveAt, new Vector2(18.5f, -0.51f * sy)));
                    plan.Add((169.65, ConfessionPool(false, westPoolSouth)));
                    break;
                case 3:
                    // 引導超級跳躍，落地後退到 BJ 身後；CC 砍完（+163.37）再沿西邊往北。
                    plan.Add((WormholeMoveAt, WormholeJumpBait(true)));
                    plan.Add((WormholeJumpRetreatAt, corner));
                    plan.Add((164.2, new Vector2(-18.6f, -0.6f * sy)));
                    break;
                case 4:
                    // 等末世宣言第五下（+166.45）打完才往北走。
                    plan.Add((WormholeMoveAt, corner));
                    plan.Add((166.6, new Vector2(18.5f, 5.0f * sy)));
                    break;
                case 5:
                    // 西池偏南時先在池外等雷射戰輪與超級跳躍，再進池的北緣。
                    plan.Add((WormholeMoveAt, westPoolSouth ? new Vector2(-14.0f, -4.6f) : new Vector2(-17.2f, -6.0f)));
                    plan.Add((159.3, westPoolSouth ? new Vector2(-13.0f, -1.6f) : new Vector2(-17.2f, -6.0f)));
                    plan.Add((163.61, corner));
                    break;
                case 6:
                    plan.Add((WormholeMoveAt, new Vector2(17.0f, 6.55f * sy)));
                    plan.Add((164.06, corner));
                    break;
                case 7:
                    plan.Add((WormholeMoveAt, new Vector2(-18.4f, 3.5f * sy)));
                    plan.Add((165.2, westPoolSouth ? new Vector2(-14.47f, 6.06f) : new Vector2(-14.47f, -4.59f)));
                    plan.Add((168.1, corner));
                    break;
                default:
                    plan.Add((WormholeMoveAt, new Vector2(16.6f, -7.5f * sy)));
                    plan.Add((165.02, new Vector2(14.47f, 6.06f * sy)));
                    plan.Add((168.1, corner));
                    break;
            }
            plan.Add((WormholeStackAt, StackSpot(number)));
            return plan;
        }

        /// <summary>走位計畫裡 <see cref="WormholeMoveAt"/> 之後所有的出發時間（BJ 左右、兩種水池、八個編號），時間軸在這些時間呼叫走位。</summary>
        internal static double[] WormholePlanTimes()
            => Enumerable.Range(1, 8)
                .SelectMany(number => new[] { true, false }.SelectMany(south =>
                    WormholePlan(number, south, false).Concat(WormholePlan(number, south, true))))
                .Select(step => step.At)
                .Where(at => at > WormholeMoveAt)
                .Distinct()
                .OrderBy(at => at)
                .ToArray();

        /// <summary>看到編號後出發去等待位置的時間（編號在 +149.63～149.90 出現）。</summary>
        internal const double WormholeMoveAt = 150.0;

        /// <summary>
        /// 4 號引導超級跳躍的位置（離中心 17.54 米）。繁中服分支（2026-12-19）。〔記錄檔〕第 6 次 MT 在 (111.42,111.86) 被跳（16.46 米）、
        /// 第 3 次 H2 在 (111.89,113.08)（17.68 米）。〔自訂〕再往內（例如 (12,12)）時 4 號和 8 號（西池偏南時的等待點 (18.4,3.5)）
        /// 離 BJ 幾乎一樣遠（38.467 對 38.453 米，差不到 0.3 米的邊距），超級跳躍可能跳錯人。
        /// 繁中服分支（2026-12-19，審查修正）：原本寫「8 號會變成最遠的人」，那是 8 號等待點還在 (18.4,3.8) 時算的。
        /// </summary>
        internal static Vector2 WormholeJumpBait(bool bruteJusticeEast) => new Vector2(bruteJusticeEast ? -12.4f : 12.4f, 12.4f);
        /// <summary>
        /// 4 號被跳之後往外退到角落（BJ 身後約 1.4 米）的出發時間〔自訂〕。〔記錄檔〕第 6 次 MT 在 +159.60～+162.35 之間退、
        /// 第 3 次 H2 在 +160.89～+163.38 之間退；末世宣言第 1 下在 +162.17。
        /// </summary>
        internal const double WormholeJumpRetreatAt = 159.6;
        /// <summary>
        /// 1 號離開西北角的時間。繁中服分支（2026-12-19，使用者決定末世宣言朝 +161.54 時最遠的人）：1 號要留在西北角引導方向，
        /// 原本 159.3 就走，+161.54 時最遠的會變成 7 號（西北偏西），扇形會往西南角的 3 號轉〔自訂；3 號在 2026-12-25 移到射程外〕。
        /// 〔記錄檔〕第 6 次 1 號 +159.54 還在 (86.56,86.59)、+164.76 已在 (83.25,90.74)，用 6 米／秒回推約 +163.9 離開〔推論〕；
        /// 第 3 次 1 號在 +160.03 已離開角落 1.6 米。
        /// </summary>
        internal const double WormholeRayBaitLeaveAt = 163.6;

        /// <summary>
        /// 模擬隊員走位目的地的隨機範圍半徑（米）。一般 0.2 米〔自訂〕；4 號（被跳的人）與 8 號（西池偏南時離 BJ 第二遠）用 0.05 米，
        /// 讓兩人離 BJ 的距離差在隨機偏移後仍有 0.3 米以上（名目差距 0.58 米，最壞少 0.1 米）。繁中服分支（2026-12-19）。
        /// </summary>
        /// <remarks>BJ 在東北時對應的是 3 號與 7 號。</remarks>
        internal static float WormholeSpotRadius(int number, bool bruteJusticeEast)
            => (bruteJusticeEast ? number == 3 || number == 7 : number == 4 || number == 8) ? 0.05f : 0.2f;

        /// <summary>8 號被衝擊（+173.32）之後全員到中心分攤淨化射線（+178.18）。</summary>
        internal const double WormholeStackAt = 173.5;

        /// <summary>淨化射線的分攤位置：中心附近稍微錯開。</summary>
        internal static Vector2 StackSpot(int index)
        {
            var angle = index * Math.PI / 4;
            return new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle)) * 1.2f;
        }

        /// <summary>
        /// 照走位計畫，某個時間的位置：出發後以 <see cref="RunSpeed"/> 直線前進，到了就停。start 是計畫開始前的位置。
        /// </summary>
        internal static Vector2 PlannedPosition(IReadOnlyList<(double At, Vector2 Spot)> plan, double time, Vector2 start)
        {
            var position = start;
            for (var i = 0; i < plan.Count; i++)
            {
                var (at, spot) = plan[i];
                if (time <= at)
                    break;
                var nextAt = i + 1 < plan.Count ? plan[i + 1].At : double.PositiveInfinity;
                var until = Math.Min(time, nextAt);
                var distance = Vector2.Distance(position, spot);
                var travelled = (float)((until - at) * RunSpeed);
                position = travelled >= distance || distance < 1e-4f ? spot : position + (spot - position) / distance * travelled;
            }
            return position;
        }

        /// <summary>
        /// 末世宣言的方向：從 BJ 的落點朝向 target（+161.54 讀 484B 時離 BJ 最遠的人），五下方向固定。
        /// 繁中服分支（2026-12-19，使用者決定）：原本固定朝場地中心〔BossMod：P3 的 ApocalypticRay 用 faceCenter〕。
        /// 〔攻略：灰機、MR、CGW〕朝最遠的目標。〔記錄檔〕第 6 次實際 −2.3644，朝當時最遠的 1 號 −2.364、朝中心 −2.3746；
        /// 第 3 次實際 −2.3081，朝最遠的 1 號 −2.338、朝中心 −2.4038。兩次都比較接近「朝最遠的人」。
        /// </summary>
        internal static float ApocalypticRayHeading(Vector2 landing, Vector2 target) => HeadingTo(landing, target);

        /// <summary>從落點朝向場地中心（沒有活著的目標時的備用方向）。</summary>
        internal static float ApocalypticRayHeading(Vector2 landing) => ApocalypticRayHeading(landing, Vector2.Zero);

        /// <summary>〔記錄檔〕末世宣言五下的時間。</summary>
        internal static readonly double[] ApocalypticRayTimes = { 162.17, 163.24, 164.30, 165.38, 166.45 };

        /// <summary>
        /// 淨化射線（圓形分攤）會不會致死〔記錄檔：第 6 次 8 人分攤各 5.8k～19k；第 3 次 3 人分攤，兩名 DPS 各吃 55551、51158 死，坦克 27631 存活〕。
        /// 推論：3 人以下分攤時非坦克致死。
        /// </summary>
        internal static bool IncineratingHeatLethal(int hitCount, bool tank) => !tank && hitCount <= 3;

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-19）：正義衝擊狂潮（4877）第 n 下（1 起算）的傷害是第一下的幾倍：1 ＋ CrashingWaveStep × (n − 1)。
        /// 殘暴正義號每下加一層傷害提高，越打越痛〔記錄檔：+219.25 起每 3.04 秒一下、每下加一層〕。
        /// 倍數〔FF Logs〕：15 場各下的中位數 ÷ 第一下的估計中位數（<see cref="TeaIncomingData.CrashingWaveStep"/>＝0.19；
        /// 計畫原本寫 0.1，是推論，依資料改用 0.19）。n 小於 1 時當作第一下。
        /// </summary>
        internal static double CrashingWaveScale(int n) => 1 + TeaIncomingData.CrashingWaveStep * Math.Max(0, n - 1);

        /// <summary>
        /// 〔記錄檔〕正義衝擊狂潮（4877）+219.25 起每 3.04 秒一下、共 8 下（沒開依輸出扣血時固定打完；依輸出扣血時殘暴正義號倒下就停）。
        /// 繁中服分支（2026-12-20，審查修正）：時間從 TeaP3 的時間軸搬來，資料產生器（P3 正義衝擊狂潮的空窗）與測試也用。
        /// </summary>
        internal const double CrashingWaveFirstAt = 219.25, CrashingWaveInterval = 3.04;
        internal const int CrashingWaveCount = 8;
        // 上面的 8 下是紀錄與治療計畫的長度，實際排程不受此限制。
        internal const double DivineJudgmentCastEnd = 289.97;

        // 只有成功中斷 4878 才開始轉場。保留紀錄中各段的間隔。
        internal sealed class JudgmentFinale
        {
            internal bool Resolved { get; private set; }
            internal bool Enraged { get; private set; }
            internal double Start { get; private set; }
            internal double Impact => Start + 15.46;
            internal double End => Start + 21.52;

            internal bool TryResolve(double now, bool addsDown, bool depleted)
            {
                if (Resolved) return false;
                var success = addsDown && depleted;
                if (!success && now < DivineJudgmentCastEnd) return false;
                Resolved = true;
                Enraged = !success;
                Start = now;
                return true;
            }
        }

        internal static bool CanContinueWaves(int n) => CrashingWaveAt(n) < DivineJudgmentCastEnd;

        /// <summary>第 n 下正義衝擊狂潮（1 起算）的時間。</summary>
        internal static double CrashingWaveAt(int n) => CrashingWaveFirstAt + CrashingWaveInterval * (n - 1);

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-20，審查修正）：超級跳躍（484A，資料的 18506）這一下是招式表的量的幾倍。
        /// 招式表的 18506 是 P2 與次元斷絕打最遠的人的量；時空潛行由 ST 在最東邊引導的那一下另外是 <see cref="TeaIncomingData.InceptionSuperJump"/>
        /// （坦克約 0.60 對 0.10 倍血量〔FF Logs〕），inception 為 true 時換成那一下的量。只有被跳的那一個人扣首領傷害，所以倍數看他是不是坦克。
        /// </summary>
        internal static double SuperJumpScale(bool inception, bool tank)
        {
            if (!inception)
                return 1;
            var table = TeaIncomingData.Abilities[SuperJumpAbility];
            var bait = TeaIncomingData.InceptionSuperJump;
            return tank ? bait.Tank / table.Tank : bait.NonTank / table.NonTank;
        }

        /// <summary>超級跳躍在資料裡的技能編號（0x484A）。</summary>
        internal const uint SuperJumpAbility = 18506;

        /// <summary>
        /// 計數（4850）的站位〔記錄檔：第 6 次 D2＋MT＋ST 在北、D3＋H1＋H2 在南、D1、D4 在西〕：點名的兩名 DPS（兩次都是 DPS，推論只點 DPS）
        /// 小隊位置小的去北邊和坦克一起，大的去南邊和補師一起，沒點名的 DPS 在西邊〔推論：只有一次記錄〕。每個圈正好 3 人。
        /// </summary>
        internal static Vector2 EnumerationSpot(int slot, int[] marked)
        {
            var ordered = (marked ?? Array.Empty<int>()).OrderBy(s => s).ToArray();
            var north = ordered.Length > 0 ? ordered[0] : -1;
            var south = ordered.Length > 1 ? ordered[1] : -1;
            if (slot == north)
                return new Vector2(0, -6);
            if (slot == south)
                return new Vector2(0, 7);
            switch (slot)
            {
                case 0:
                    return new Vector2(-0.8f, -6.8f);
                case 1:
                    return new Vector2(0.8f, -5.4f);
                case 2:
                    return new Vector2(-0.8f, 7.6f);
                case 3:
                    return new Vector2(0.8f, 6.2f);
            }
            // 沒點名的兩名 DPS：依小隊位置排在西邊。
            var westIndex = Enumerable.Range(4, 4).Where(s => s != north && s != south).ToList().IndexOf(slot);
            return westIndex == 0 ? new Vector2(-8.5f, 1.0f) : new Vector2(-9.5f, -1.0f);
        }

        /// <summary>計數成功的條件：每個圈裡正好 3 人〔攻略：consolegameswiki「一律要 3 人站在圈內」；BossMod：UniformStackSpread 3～3 人〕。</summary>
        internal const int EnumerationCount = 3;

        /// <summary>百萬神聖的站位〔記錄檔：坦克在北約 7 米、其他人在南約 7 米，站位沒有判定意義〕。</summary>
        internal static Vector2 MegaholySpot(int slot)
        {
            if (slot == 0)
                return new Vector2(-0.4f, -7.0f);
            if (slot == 1)
                return new Vector2(0.4f, -7.5f);
            var index = slot - 2;
            return new Vector2(-2.5f + index, 7.0f + (index % 2) * 0.8f);
        }

        // ── 神罰射線＋神聖火焰的時間（繁中服分支，2026-12-20，審查修正：從 TeaP3 的時間軸搬來，首領傷害的提早開無敵與測試也用）──

        /// <summary>〔記錄檔〕神罰射線命中的時間（第一輪 ST、第二輪 MT）。</summary>
        internal static readonly double[] BeamHitAt = { 29.45, 118.88 };

        /// <summary>〔記錄檔〕神罰射線之後三下神聖火焰的時間（第一輪、第二輪）。</summary>
        internal static readonly double[][] HolyFlameAt = { new[] { 32.62, 34.72, 36.82 }, new[] { 124.05, 126.15, 128.25 } };

        /// <summary>
        /// 坦克無敵的秒數：模擬的 UseInvulnerability 一律給 10 秒（7.3 的神聖領域、死鬥、行屍走肉、超火流星都是 10 秒〔攻略〕）。
        /// </summary>
        internal const double InvulnerabilitySeconds = 10;

        /// <summary>
        /// 首領傷害（繁中服分支，2026-12-20，審查修正）：勾選首領傷害時，模擬的坦克在神罰射線命中「前」開無敵的時間（round：0 第一輪、1 第二輪）。
        /// 射線本身坦克未減傷約 1.38 倍血量〔FF Logs〕，原本的時間（第一輪 +32.35、第二輪 +123.75）在命中之後，只蓋神聖火焰。
        /// 10 秒的無敵要同時蓋住命中與第三下神聖火焰：取「第三下 − 10 秒」到「命中」這個區間的正中間（兩邊留一樣多），
        /// 第一輪 28.135（區間 26.82～29.45）、第二輪 118.565（區間 118.25～118.88，兩邊各約 0.3 秒）〔自訂〕。
        /// 〔FF Logs〕五組配置的坦克在 27.93～29.40 開無敵吃第一輪的不少（配置 A、D、E）。
        /// </summary>
        internal static double EarlyInvulnerabilityAt(int round)
        {
            var flames = HolyFlameAt[round];
            return (flames[flames.Length - 1] - InvulnerabilitySeconds + BeamHitAt[round]) / 2;
        }

        // ── 神罰射線與神聖審判的站位 ──

        // 預先到場中北側接王。停距與 UpdateBossFollow 一致，留出走位散布及場邊餘裕。
        internal static Vector2 PrimePullSpot(float hitbox, Vector2 boss)
        {
            var direction = boss.LengthSquared() > 1f ? -Vector2.Normalize(boss) : -Vector2.UnitY;
            return direction * Math.Min(19f, Math.Max(0f, hitbox) + 2.5f);
        }

        // 讀條時以首領當下的位置為基準。場邊用同方向的內側點，不把隊員送進電網。
        internal static Vector2 PrimeBeamSpot(int slot, int tank, float hitbox, Vector2 boss)
        {
            var spot = boss + (slot == tank ? PrimePullSpot(hitbox, Vector2.Zero) : BeamSpot(slot, tank));
            return spot.LengthSquared() > 19f * 19f ? Vector2.Normalize(spot) * 19f : spot;
        }

        /// <summary>
        /// 神罰射線＋神聖火焰時的站位〔推論：記錄檔只看得出坦克在首領面前、其他人沒被打到〕：
        /// 吃射線的坦克在至尊亞歷山大（中心）北邊 3.5 米，首領面向北，神聖火焰的扇形朝北；另一名坦克與其他人都在首領南邊。
        /// </summary>
        internal static Vector2 BeamSpot(int slot, int beamTank)
        {
            if (slot == beamTank)
                return new Vector2(0, -3.5f);
            if (slot == 0 || slot == 1)
                return new Vector2(-1.5f, 4.0f);
            switch (slot)
            {
                case 2:
                    return new Vector2(-3.0f, 6.5f);
                case 3:
                    return new Vector2(3.0f, 6.5f);
                case 4:
                    return new Vector2(-4.5f, 8.5f);
                case 5:
                    return new Vector2(-1.5f, 9.0f);
                case 6:
                    return new Vector2(1.5f, 9.0f);
                default:
                    return new Vector2(4.5f, 8.5f);
            }
        }

        /// <summary>〔記錄檔〕神聖審判時 BJ 在 (91,106)、CC 在 (109,106)、至尊亞歷山大在 (100,88)，面向都是南。</summary>
        internal static readonly Vector2 JudgmentBruteJustice = new Vector2(-9, 6), JudgmentCruiseChaser = new Vector2(9, 6),
            JudgmentAlexander = new Vector2(0, -12);

        /// <summary>
        /// 神聖審判的站位〔記錄檔：第 6 次〕：stage 0 先打 CC，全隊在 (105,107) 附近；stage 1 CC 倒下後打 BJ，在 (96.5,107) 附近；
        /// stage 2 BJ 倒下後打至尊亞歷山大，在 (100,98) 附近、MT 在 (100,94)。各人在圓周上錯開 1.5 米〔自訂〕。
        /// </summary>
        internal static Vector2 JudgmentSpot(int slot, int stage)
        {
            var ring = StackSpot(slot) * 1.25f;
            switch (stage)
            {
                case 0:
                    return new Vector2(5.5f, 7.5f) + ring;
                case 1:
                    return new Vector2(-3.5f, 7.0f) + ring;
                default:
                    return slot == 0 ? new Vector2(0, -6) : new Vector2(0, -2) + ring;
            }
        }

        // ── 共用 ──

        internal static Vector2 ClampRadius(Vector2 point, float radius)
        {
            var length = point.Length();
            return length <= radius || length < 1e-4f ? point : point / length * radius;
        }

        internal static T[] Shuffle<T>(T[] items, Random random)
        {
            var result = (T[])items.Clone();
            for (var i = result.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = result[i];
                result[i] = result[j];
                result[j] = swap;
            }
            return result;
        }
    }
}
