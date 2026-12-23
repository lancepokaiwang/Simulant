using System;

namespace Simulant.Content.NecronEx.Data
{
    // ACT 1296 (12/10–11) supplies hit targets, school and damage after mitigation.
    // These are estimated pre-mitigation amounts, normalized to the target's max HP.
    // They are not the game's potency table. Avoided mechanics with no samples use the
    // existing failure penalty only. Hard enrage and missed towers retain their wipe logic.
    internal static class NecronIncoming
    {
        // 100 級繁中服 2026-12-11。按 MT、ST、H1、H2、D1～D4 使用各位置
        // 在 AE06 / AE3A / AE31 / AE47 四種命中紀錄的最大血量眾數。
        internal static readonly System.Collections.Generic.IReadOnlyList<uint> PartyHp =
            Array.AsReadOnly(new uint[] { 271555, 257967, 164753, 162104, 184829, 181609, 188141, 162736 });

        internal static bool Physical(uint id) => id == 0xAE08 || id == 0xAE17 || id == 0xAE22 || id == 0xAE23 || id == 0xAE2B;

        internal static double Fraction(uint id, bool tank, int count)
        {
            if (count < 1) return 0;
            switch ((ActionId)id)
            {
                case ActionId.普攻: return tank ? .21 : .45;
                case ActionId.青藍衝擊_扇形: return tank ? .64 : 1.35;
                case ActionId.擊潰: return tank ? .39 : .81;
                case (ActionId)0xAE2B: return .26;
            }
            double share;
            switch ((ActionId)id)
            {
                case ActionId.死之恐懼: share = .40; break;
                case ActionId.壓潰_引導: share = .40; break;
                case ActionId.衝擊波_二重: share = .45 * 4 / count; break;
                case ActionId.衝擊波_四重: share = .46 * 2 / count; break;
                case ActionId.大十字: share = .52; break;
                case ActionId.大十字_分散: share = .48; break;
                case ActionId.放電: share = .20; break;
                case ActionId.大十字_十字: share = .29; break;
                case ActionId.中子環_全體: share = .56; break;
                case ActionId.永世黑暗_全體: share = .67; break;
                case ActionId.黑暗一擊_大圈: share = .50; break;
                case ActionId.恐慌之痕: share = .19; break;
                case ActionId.引導之翼_小圈: share = .32; break;
                case ActionId.死之恐懼_圓:
                case ActionId.暗氣流:
                case ActionId.死亡警告_東側四線:
                case ActionId.死亡警告_西側四線:
                case ActionId.壓潰_場中:
                case ActionId.大十字_雷射:
                case ActionId.大十字_黃圈:
                case ActionId.青藍環波_月環: share = .78; break;
                default: return 0;
            }
            return tank ? share * .60 : share;
        }

        // The short magic debuff is applied by the mechanic, sometimes before its
        // deferred visual. Only a subsequent mechanic hit can consume it. AE47
        // still uses magical mitigation, including just after a correct tank swap.
        internal static double Vulnerability(uint id, bool ordinary, bool magic, bool previousHit)
            => (ordinary ? 1.3 : 1) * (magic && previousHit && !Physical(id) &&
                id != 0 && id != (uint)ActionId.普攻 ? 3 : 1);

        internal static uint Loss(double afterShield, uint hp, bool floor)
            => hp == 0 ? 0 : (uint)Math.Min(floor ? hp - 1 : hp, Math.Max(0, Math.Round(afterShield)));

        // Two simulated healers share the work. A player healer owns their half.
        internal static uint Heal(uint hp, uint max, int healers, bool tank)
            => hp == 0 || hp >= max || healers <= 0 ? 0 :
                Math.Min(max - hp, (uint)Math.Round(max * (tank ? .12 : .075) * Math.Min(2, healers)));
    }
}
