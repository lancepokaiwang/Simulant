using System;

namespace Simulant.Core
{
    /// <summary>
    /// 繁中服分支的版本資訊（繁中服分支新增）。組件版本沿用原版（例如 0.5.0.0），方便對照是從原版哪一版改的；
    /// 繁中版自己的編號寫成「原版版本-tc.N」，每次發布把 <see cref="Revision"/> 加一。
    /// </summary>
    internal static class TcBuild
    {
        /// <summary>繁中版的發布序號（tc.N 的 N）。</summary>
        internal const int Revision = 10;

        /// <summary>繁中版的發布頁面。原版的發布頁面不提供繁中服可用的檔案。</summary>
        internal const string ReleasesUrl = "https://github.com/lancepokaiwang/Simulant/releases";

        /// <summary>繁中版編號，例如原版 0.5.0.0 對應「0.5.0-tc.2」。</summary>
        internal static string Label(Version upstream)
        {
            if (upstream == null)
                throw new ArgumentNullException(nameof(upstream));

            // 原版版本的第四段不是 0 時保留（例如 0.4.1.2），否則省略。
            var numbers = upstream.Revision > 0 ? upstream.ToString(4) : upstream.ToString(3);
            return numbers + "-tc." + Revision;
        }

        /// <summary>顯示在介面與日誌的完整說明，例如「繁中版 0.5.0-tc.2（基於原版 0.5.0.0）」。</summary>
        internal static string Describe(Version upstream) => "繁中版 " + Label(upstream) + "（基於原版 " + upstream + "）";
    }
}
