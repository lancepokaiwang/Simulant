using Simulant.Game.FFCS.Client.Game.UI;
using System;
using System.Linq;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P3-1 時間壓縮·絕「依巨集標記」的純計算（繁中服分支新增，2026-12-13，使用者要求）。不碰遊戲，可單元測試（Simulant.Tests/RelativityMacroDataTests）。
    /// 〔攻略〕巨集：ぽにこね「時間圧縮・絶カンペマクロ」（ぬけまる固定，參考跡部王國），
    /// https://jp.finalfantasyxiv.com/lodestone/character/13307902/blog/5491265/ ；使用者提供的 TH 巨集是它的繁中翻譯。
    /// 〔攻略〕站位圖：https://jp.finalfantasyxiv.com/lodestone/character/34120564/blog/5500375/ 的【時間圧縮・絶】跡部王国改（△頂点の黄時計基準）：
    /// <code>
    ///         遅③/氷
    ///    早①       早②
    /// 中①               中②
    ///    遅①       遅②
    ///         早③/氷
    /// </code>
    /// 圖上的 ①②③ 等於巨集的標記編號〔推論：原文沒有明說，但巨集剛好用攻擊 1～3、禁止 1～2、鎖鏈 1～3〕。
    /// 點名代碼同 P31时间压缩绝.Codes：0 TH 短火、1 TH 冰、2 TH 中火、3／4 TH 長火（左／右）、5／6 DPS 短火（左／右）、
    /// 7 DPS 中火、8 DPS 長火、9 DPS 冰。dir8 以黃色沙漏三角形的頂點為北（0）、逆時針遞增（1 西北、2 西……）。
    /// </summary>
    internal static class RelativityMacroData
    {
        /// <summary>日服（跡部王國改）與國服解法的方位，依點名代碼（同原作者 P31时间压缩绝.RelativeDir8 的非美服表）。</summary>
        internal static readonly int[] Dir8 = { 4, 4, 2, 3, 5, 1, 7, 6, 0, 0 };

        /// <summary>
        /// 巨集標的頭上標記：TH 短火／冰 attack3、TH 中火 stop1、TH 長火 bind（依按下順序 bind1、bind2）、
        /// DPS 短火 attack（依按下順序 attack1、attack2）、DPS 中火 stop2、DPS 長火／冰 bind3。
        /// </summary>
        internal static MarkerType Marker(int code)
        {
            switch (code)
            {
                case 0:
                case 1: return MarkerType.Attack3;
                case 2: return MarkerType.Stop1;
                case 3: return MarkerType.Bind1;
                case 4: return MarkerType.Bind2;
                case 5: return MarkerType.Attack1;
                case 6: return MarkerType.Attack2;
                case 7: return MarkerType.Stop2;
                case 8:
                case 9: return MarkerType.Bind3;
                default: throw new ArgumentOutOfRangeException(nameof(code));
            }
        }

        /// <summary>標記在巨集裡的寫法（/mk 後面那個字），提示訊息與文件都用這個，避免標記中文名稱和客戶端不一致。</summary>
        internal static string MarkerName(int code)
        {
            switch (Marker(code))
            {
                case MarkerType.Attack1: return "attack1";
                case MarkerType.Attack2: return "attack2";
                case MarkerType.Attack3: return "attack3";
                case MarkerType.Bind1: return "bind1";
                case MarkerType.Bind2: return "bind2";
                case MarkerType.Bind3: return "bind3";
                case MarkerType.Stop1: return "stop1";
                default: return "stop2";
            }
        }

        internal static string DebuffName(int code)
            => new[] { "TH 短火", "TH 冰", "TH 中火", "TH 長火", "TH 長火", "DPS 短火", "DPS 短火", "DPS 中火", "DPS 長火", "DPS 冰" }[code];

        /// <summary>位置的說法，上＝黃色沙漏三角形的頂點。</summary>
        internal static string PositionName(int code)
            => new[] { "正上", "左上", "左中", "左下", "正下", "右下", "右中", "右上" }[Dir8[code]];

        /// <summary>
        /// 同點名的兩人（TH 長火 3／4、DPS 短火 5／6）改依誰先按巨集決定左右：先按的拿 1 號（左），另一人 2 號（右）。
        /// 誰先按每場隨機。其他代碼不變。代碼陣列直接修改。
        /// </summary>
        internal static void AssignByPressOrder(int[] codes, Random random)
        {
            Assign(3, 4);
            Assign(5, 6);

            void Assign(int left, int right)
            {
                var pair = Enumerable.Range(0, codes.Length).Where(slot => codes[slot] == left || codes[slot] == right).ToArray();
                if (pair.Length != 2)
                    throw new InvalidOperationException($"時間壓縮點名有誤：代碼 {left}／{right} 應該剛好兩人，實際 {pair.Length} 人。");
                var first = random.Next(2);
                codes[pair[first]] = left;
                codes[pair[1 - first]] = right;
            }
        }
    }
}
