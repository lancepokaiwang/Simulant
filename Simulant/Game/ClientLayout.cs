namespace Simulant.Game
{
    /// <summary>
    /// 按客户端版本选择偏移与索引。
    /// 默认值对应国服/国际服 7.58；繁中服仍为 7.3x 分支（2026.11.05 客户端），部分结构布局不同。
    /// </summary>
    internal static class ClientLayout
    {
        /// <summary>扫描 EXE 得到的版本；尚未连接游戏时为 null。</summary>
        internal static ClientProfile Detected { get; private set; }

        /// <summary>实际采用的版本（使用者手动指定时可能与检测结果不同）；尚未连接游戏时为国服/国际服。</summary>
        internal static ClientProfile Active { get; private set; } = ClientProfile.Global758;

        /// <summary>当前采用的版型是否为 7.3x 分支（繁中服）。</summary>
        internal static bool IsLegacy73 => Active.Legacy73;

        /// <summary>检测结果与实际采用的版本是否不同（使用者手动指定了另一个版本）。</summary>
        internal static bool Overridden => Detected != null && !ReferenceEquals(Detected, Active);

        /// <summary>连接游戏时调用：由 EXE 预扫时命中的框架入口签名检测版本，再套用使用者的选择。</summary>
        internal static void Apply(GameImageScan image, ClientProfileChoice choice = ClientProfileChoice.Auto)
        {
            Detected = image == null ? null : ClientProfile.Detect(image.IsLegacy73);
            Active = Detected == null ? ClientProfile.Global758 : ClientProfile.Resolve(choice, Detected);
        }

        /// <summary>返回当前客户端应使用的偏移或索引。</summary>
        /// <param name="current">国服/国际服 7.58 的取值。</param>
        /// <param name="legacy73">7.3x 分支的取值，对照 FFXIVClientStructs 1a4e28c19。</param>
        internal static int V(int current, int legacy73) => IsLegacy73 ? legacy73 : current;
    }
}
