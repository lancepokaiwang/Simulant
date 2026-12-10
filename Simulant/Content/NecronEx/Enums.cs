namespace Simulant.Content.NecronEx
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰的技能編號（繁中服分支新增）。
    /// 編號與繁中譯名取自使用者提供的 ACT 記錄檔（2026-12-10，區域 1296）。
    /// </summary>
    internal enum ActionId : uint
    {
        /// <summary>首領普攻，約每 3 秒一次。</summary>
        普攻 = 0xAE47,
        /// <summary>青藍衝擊的讀條（記錄檔顯示 5.7 秒，首領對自己施放）。</summary>
        青藍衝擊_讀條 = 0xAE30,
    }
}
