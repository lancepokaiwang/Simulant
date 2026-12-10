using System.Collections.Generic;

namespace Lumina.Excel
{
    /// <summary>
    /// 7.3x 客户端（繁中服 2026.11.05）的表结构兼容层。<br />
    /// Stable 定义按国服/国际服 7.5x 生成；下列表在 7.3x 的列布局不同，
    /// 对应的 Generated/Stable 文件已按 EXDSchema ver/2025.07.30.0000.0000 加入旧版偏移。
    /// </summary>
    public static class LegacySchema
    {
        /// <summary>当前读取的客户端是否为 7.3x 表结构。打开带兼容偏移的表时按实际列哈希更新。</summary>
        public static bool On { get; private set; }

        // 表名 → 7.3x 的列哈希。Quest 只接受哈希，未重映射字段，旧版客户端上只能使用 RowId。
        private static readonly Dictionary<string, uint> LegacyHashes = new Dictionary<string, uint>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "Action", 0xF87A2103 },
            { "Status", 0x67A22FC0 },
            { "ClassJob", 0x2F570F13 },
            { "TerritoryType", 0x77B34BBB },
            { "BNpcBase", 0xD5D82616 },
            { "Pet", 0x9416A25D },
            { "ContentFinderCondition", 0x2651C5EE },
            { "InstanceContent", 0x30DDFD5B },
            { "Quest", 0x1F8C7430 },
        };

        /// <summary>核对带兼容偏移的表。命中旧版哈希时切换到旧版偏移并返回 true。</summary>
        internal static bool Accept(string sheet, uint expected, uint actual)
        {
            uint legacy;
            if (!LegacyHashes.TryGetValue(sheet, out legacy))
                return false;

            if (actual == legacy)
            {
                On = true;
                return true;
            }

            if (actual == expected)
                On = false;

            return false;
        }

        /// <summary>返回当前客户端应使用的列偏移或位序号。</summary>
        public static uint O(uint current, uint legacy) => On ? legacy : current;
    }
}
