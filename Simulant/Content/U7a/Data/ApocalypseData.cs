using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P3-2 啟示的純計算（繁中服分支新增，2026-12-13）：換組、固定散開、兩種基準的安全點、跳劈端點、預站位的座標軸。
    /// 不碰遊戲，可單元測試（Simulant.Tests/ApocalypseDataTests）。
    /// 〔攻略〕使用者提供的 PDF（Nukemaru 兩套解法，安置基準／啟示基準；和日野巨集「TH 組 D～1、DPS 組 B～3」一致）。
    /// 點名種類 0 無水、1 短水、2 中水、3 長水（同 P32启示.Orders）；組別 0＝TH 組（原作者的 0 組、左）、1＝DPS 組；
    /// 位子 0 內左、1 內右、2 外左、3 外右（面向王）。dir8 以北為 0、逆時針遞增；turn 順時針為 +1。
    /// </summary>
    internal static class ApocalypseData
    {
        /// <summary>
        /// 換組優先順序 H2、H1、ST、MT、D1～D4（等於原作者的「單分組：H21 > T21 > D1-4（日服）」）。
        /// 同一種水的兩人，排前者在 TH 組、排後者在 DPS 組；結果等於 PDF 的「原組內排在我後面的人和我相同就換組」
        /// （MT＞ST＞H1＞H2、D1＞D2＞D3＞D4，由排前者移動）。
        /// </summary>
        internal static readonly int[] TcSwapPriority = { 3, 2, 1, 0, 4, 5, 6, 7 };

        /// <summary>
        /// 預站位的座標軸要轉的 dir8 步數：原作者單分組的 0 組在正西（dir8 2），
        /// 〔攻略〕繁中服 TH 組在 A 和 4 中間（dir8 0.5）、DPS 組在 2 和 C 中間。
        /// </summary>
        internal const double TcFrameSteps = -1.5;

        /// <summary>原作者非平衡分組的算法：依優先順序對點名種類穩定排序，第 i 個人的組別為 i % 2。</summary>
        internal static int[] Groups(int[] kinds, int[] priority)
        {
            var groups = new int[kinds.Length];
            var ordered = priority.OrderBy(slot => kinds[slot]).ToArray();
            for (var i = 0; i < ordered.Length; i++)
                groups[ordered[i]] = i % 2;
            return groups;
        }

        /// <summary>
        /// 第一水只讓換組的人互補空位。未換組的人（包括真人）保留原位。
        /// 換組者繼承空位的散開方向，碎靈一擊及地火不再按職業重排。
        /// </summary>
        internal static void AssignSingleGroup(int[] groups, int[] stackOwners)
        {
            var left = Enumerable.Range(0, 4).Where(slot => groups[slot] == 1).ToArray();
            var right = Enumerable.Range(4, 4).Where(slot => groups[slot] == 0).ToArray();
            for (var slot = 0; slot < 8; slot++)
                stackOwners[slot] = slot;
            for (var i = 0; i < left.Length; i++)
            {
                stackOwners[left[i]] = right[i];
                stackOwners[right[i]] = left[i];
            }
        }

        // 左右互換以座位為單位。預站、補位及散開必須查同一張表。
        internal static int Seat(int owner, bool swapInner, bool swapOuter)
        {
            var index = owner % 4;
            return (index < 2 ? swapInner : swapOuter) ? index ^ 1 : index;
        }

        // 面向王固定左右。逆時針時旁邊的安全點在左，順時針在右。
        // 外圈與其餘打法保留原來路線。散開與回中必須沿同一條放射線。
        internal static int FireDirection(int groupDir, int turn, int seat, bool fixedSides)
        {
            int adjacentSeat = fixedSides && turn < 0 ? 0 : 1;
            return seat == adjacentSeat ? Mod(groupDir + turn, 8) : groupDir;
        }

        // 以下三個是原作者 P32启示.AssignPositions 的公式（照抄，回傳值未取模）。halfStart：正北至西南為 0、東北至正西為 -1。
        /// <summary>初始地火基準，然後反向找安全區（美服；日服啟示基準）。</summary>
        internal static int FirstFireDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8, 4, halfStart) + turn;

        /// <summary>三人安全區基準（日服安置基準／安地基準）。</summary>
        internal static int GroupSafeDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8 + turn, 4, halfStart);

        /// <summary>單人安全區基準。</summary>
        internal static int DriverSafeDir8(int firstDir8, int turn, int halfStart) => Mod(firstDir8 + 2, 4, halfStart) - turn;

        /// <summary>
        /// 至黑之舞引導坦的方向：起點軸轉 90° 那條軸上、換組後所在那一組的地火安全點旁邊那一端（原作者的算法）。
        /// 使用者說明（2026-12-13）繁中服就是這樣跑：AC 順時針、ST 沒換組跑 D，跑 B 來不及。
        /// </summary>
        internal static int BaitDir8(int threeDir8, int turn, int group) => Mod(threeDir8 + turn + group * 4, 8);

        /// <summary>把原作者單分組的偏移量（0 組在西）轉到繁中服的座標軸（TH 組在北偏西）；左右不變。</summary>
        internal static Vector2 TcFrame(Vector2 westFrameOffset) => westFrameOffset.RotateDir(TcFrameSteps, 8);

        /// <summary>
        /// 至黑之舞跳躍後多久採用畫面上首領的位置當落點（秒，從死刑判定起算）。繁中服分支（2026-12-16）。
        /// 〔記錄檔〕ST 回報的重播：跳躍動畫約 0.6 秒開始移動、1.0 秒時還在減速；〔FF Logs〕9 場實戰約 0.75～1.6 秒移動完。
        /// 取 1.5 秒〔推論〕：動畫已經走完，離擊退鎖定（死刑後 2.79 秒）還有時間讓模擬隊員改站位。
        /// </summary>
        internal const double DanceLandingAdoptDelay = 1.5;

        /// <summary>畫面位置和程式算的落點最多差幾米還採用（再遠視為讀錯，照程式算的）〔自訂〕。</summary>
        internal const float DanceLandingMaxOffset = 8f;

        /// <summary>
        /// 至黑之舞的落點（繁中服分支，2026-12-16，使用者回報「boss 引導完會後退一步」）。
        /// 遊戲的跳躍動畫跟著目標當下的位置落地，程式的落點用的是死刑判定那一刻（練習者有延遲補償，是更早的位置），
        /// 目標還在移動時兩者會差好幾米；原本在跳躍後 1.02 秒把首領拉到程式的落點，畫面上首領就往回走。
        /// 改成採用畫面位置 <paramref name="onScreen"/>；首領沒有跳出去（離起點不到 2 米、也不到程式落點距離的一半）、
        /// 位置不是有限值、或和程式落點差超過 <see cref="DanceLandingMaxOffset"/> 時照程式算的 <paramref name="computed"/>。
        /// </summary>
        internal static Vector2 AdoptDanceLanding(Vector2 computed, Vector2 start, Vector2 onScreen)
        {
            if (float.IsNaN(onScreen.X) || float.IsNaN(onScreen.Y) || float.IsInfinity(onScreen.X) || float.IsInfinity(onScreen.Y))
                return computed;
            if (Vector2.Distance(onScreen, start) < System.Math.Min(2f, Vector2.Distance(computed, start) / 2))
                return computed;
            return Vector2.Distance(onScreen, computed) > DanceLandingMaxOffset ? computed : onScreen;
        }

        /// <summary>
        /// 至黑之舞死刑：假的引導坦克開無敵的時間（P3-2 時間軸的秒數）。繁中服分支（2026-12-18，使用者要求加「引導坦克開無敵」選項）。
        /// 〔自訂〕第二輪四人水分攤（34.53）之後、死刑判定（36.81，BeginDance）之前；坦克的無敵都至少 10 秒，蓋得住死刑。
        /// </summary>
        internal const double DanceInvulnerabilityAt = 35.6;

        /// <summary>
        /// 參考那一場（FF Logs，P3 資料時間）ST 為至黑之舞死刑自己開的減傷所在的時段：鐵壁 135.35 開、極致防禦 137.89、
        /// 聖盾陣與騎士的堅守 146.14，死刑約 146.4〔FF Logs〕。時段的頭尾〔自訂〕。
        /// </summary>
        internal const double DanceSelfMitigationFrom = 135.0, DanceSelfMitigationTo = 147.0;

        /// <summary>上面那幾個減傷的狀態：鐵壁、極致防禦、極致防禦附帶的 3830、聖盾陣、騎士的堅守〔FF Logs〕（參考那一場的 ST 是騎士）。</summary>
        internal static readonly ushort[] DanceSelfMitigationStatuses = { 1191, 3829, 3830, 2674, 2675 };

        /// <summary>上面那幾個減傷的技能演出：鐵壁、極致防禦、聖盾陣〔FF Logs〕。</summary>
        internal static readonly uint[] DanceSelfMitigationActions = { 7531, 36920, 25746 };

        /// <summary>
        /// 首領傷害的假隊友計畫裡，這一項是不是「引導坦克為至黑之舞自己開的減傷」（引導坦克開無敵時不放）。
        /// 繁中服分支（2026-12-18，使用者決定：開無敵時那些減傷就不用了）。只看自己給自己的；隊友給的（例如 MT 的獻奉、至黑之夜）照放。
        /// </summary>
        internal static bool IsDanceSelfMitigation(double at, int source, int target, int tankSlot, ushort status)
            => IsDanceSelf(at, source, target, tankSlot) && DanceSelfMitigationStatuses.Contains(status);

        /// <inheritdoc cref="IsDanceSelfMitigation"/>
        internal static bool IsDanceSelfMitigationCast(double at, int source, int target, int tankSlot, uint action)
            => IsDanceSelf(at, source, target, tankSlot) && DanceSelfMitigationActions.Contains(action);

        private static bool IsDanceSelf(double at, int source, int target, int tankSlot)
            => source == tankSlot && target == tankSlot && at >= DanceSelfMitigationFrom && at <= DanceSelfMitigationTo;
    }
}
