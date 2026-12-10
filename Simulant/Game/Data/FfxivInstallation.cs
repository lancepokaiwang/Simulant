using System;
using System.IO;

namespace Simulant.Game.Data
{
    /// <summary>解析用于离线准备的客户端配置路径。运行中的目标由 FFXIV 解析插件提供。</summary>
    internal static class FfxivInstallation
    {
        internal static string Resolve(string configuredPath)
        {
            var path = configuredPath?.Trim();
            if (string.IsNullOrEmpty(path))
                return null;

            if (!File.Exists(path))
                throw new FileNotFoundException($"配置中的遊戲路徑（{path}）不存在，請在配置頁面中檢查路徑。", path);

            if (!string.Equals(Path.GetFileName(path), "ffxiv_dx11.exe", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("遊戲路徑必須指向 ffxiv_dx11.exe 檔案，請在配置頁面中重新選擇。");

            return Path.GetFullPath(path);
        }
    }
}
