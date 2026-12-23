namespace Simulant.Simulation.Runtime.PlayerActions.Jobs
{
    /// <summary>依同步後等級選擇血亂和英雄的掠影。80 級的狀態與掠影技能編號取自絕 亞歷山大殲滅戰記錄。</summary>
    internal static class DarkKnightRules
    {
        internal const ushort Delirium = 1972, EnhancedDelirium = 3836;
        internal const byte Stacks = 3;
        internal const ushort BloodWeaponMp = 600;
        internal const uint Flood = 17907, Shadowbringer = 25881, Carve = 17915, Disesteem = 36933;

        internal static ushort DeliriumStatus(int level) => level >= 96 ? EnhancedDelirium : Delirium;

        // 96 級起改由高階連段或刺穿消耗 3836，不能讓一般血濺、寂滅代扣。
        internal static (byte BloodCost, ushort Mp) BloodSpender(int level, bool hasDelirium, bool area)
        {
            if (DeliriumStatus(level) == Delirium && hasDelirium)
                return (0, (ushort)(area ? 500 : 200));
            return (50, 0);
        }

        internal static bool GrantsScorn(int level) => level >= 100;
        internal static uint ShadowThird(int level) => level >= 90 ? Shadowbringer : Flood;
        internal static uint ShadowLast(int level) => GrantsScorn(level) ? Disesteem : Carve;
    }
}
