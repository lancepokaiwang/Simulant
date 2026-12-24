using System;
using System.Linq;
using System.Reflection;

namespace Simulant.Core
{
    /// <summary>
    /// 繁中服分支的版本資訊（繁中服分支新增）。組件版本沿用原版（例如 0.5.0.0），方便對照是從原版哪一版改的；
    /// 繁中版自己的編號寫成「原版版本-tc.N」，一般發布把 <see cref="Revision"/> 加一、<see cref="Patch"/> 歸零；
    /// 小版本寫成「原版版本-tc.N.M」，只把 <see cref="Patch"/> 加一。
    /// </summary>
    internal static class TcBuild
    {
        /// <summary>繁中版的發布序號（tc.N 的 N）。</summary>
        internal const int Revision = 16;

        /// <summary>小版本序號（tc.N.M 的 M）。0 表示不是小版本，編號只寫 tc.N。</summary>
        internal const int Patch = 0;

        /// <summary>繁中版的發布頁面。原版的發布頁面不提供繁中服可用的檔案。</summary>
        internal const string ReleasesUrl = "https://github.com/lancepokaiwang/Simulant/releases";

        /// <summary>繁中版編號，例如原版 0.5.0.0 對應「0.5.0-tc.2」。</summary>
        internal static string Label(Version upstream)
        {
            if (upstream == null)
                throw new ArgumentNullException(nameof(upstream));

            // 原版版本的第四段不是 0 時保留（例如 0.4.1.2），否則省略。
            var numbers = upstream.Revision > 0 ? upstream.ToString(4) : upstream.ToString(3);
            return numbers + "-tc." + Number(Revision, Patch);
        }

        /// <summary>tc 後面的數字：「15」或小版本的「15.1」。</summary>
        internal static string Number(int revision, int patch) => patch > 0 ? revision + "." + patch : revision.ToString();

        /// <summary>
        /// 這份外掛的 build 號，例如「build 1018」。號碼是建置時的 git 提交數，由 Simulant.csproj 的 ResolveTcBuild 寫進組件。
        /// 發布標籤與更新紀錄用 <see cref="Label"/> 比對，不含 build 號。
        /// </summary>
        internal static string Build { get; } = FormatBuild(Metadata("TcBuildNumber"), Metadata("TcBuildStamp"));

        private static readonly string BuildWithCommit = AppendCommit(Build, Metadata("TcBuildCommit"));

        /// <summary>「build 提交數」；建置時有未提交的修改就加上「+月日-時分」。沒有提交數時是「build 不明」。</summary>
        internal static string FormatBuild(string number, string stamp)
        {
            if (string.IsNullOrEmpty(number))
                return "build 不明";
            return "build " + number + (string.IsNullOrEmpty(stamp) ? string.Empty : "+" + stamp);
        }

        /// <summary>加上提交代碼。不同分支的提交數可能相同，要靠代碼區分。</summary>
        internal static string AppendCommit(string build, string commit)
            => string.IsNullOrEmpty(commit) ? build : build + "，" + commit;

        /// <summary>顯示在介面與日誌的完整說明，例如「繁中版 0.5.0-tc.2 build 1018，9b8dd3f（基於原版 0.5.0.0）」。</summary>
        internal static string Describe(Version upstream)
            => "繁中版 " + Label(upstream) + " " + BuildWithCommit + "（基於原版 " + upstream + "）";

        private static string Metadata(string key) => typeof(TcBuild).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(item => item.Key == key)?.Value;
    }
}
