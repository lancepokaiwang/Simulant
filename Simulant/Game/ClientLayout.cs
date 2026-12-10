namespace Simulant.Game
{
    /// <summary>
    /// 按已连接客户端的版本选择结构偏移与虚表索引。<br />
    /// 默认值对应国服/国际服 7.58；繁中服仍为 7.3x 分支（2026.11.05 客户端），部分结构布局不同。
    /// </summary>
    internal static class ClientLayout
    {
        /// <summary>当前客户端是否为 7.3x 分支（繁中服）。由 EXE 预扫时命中的框架入口签名决定。</summary>
        internal static bool IsLegacy73 { get; private set; }

        internal static void Apply(GameImageScan image)
        {
            IsLegacy73 = image != null && image.IsLegacy73;
        }

        /// <summary>返回当前客户端应使用的偏移或索引。</summary>
        /// <param name="current">国服/国际服 7.58 的取值。</param>
        /// <param name="legacy73">7.3x 分支的取值，对照 FFXIVClientStructs 1a4e28c19。</param>
        internal static int V(int current, int legacy73) => IsLegacy73 ? legacy73 : current;
    }
}
