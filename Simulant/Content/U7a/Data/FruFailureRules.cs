using Simulant.Simulation.Incoming;

namespace Simulant.Content.U7a.Data
{
    // 絕 光暗未來殲滅戰，灰機「光暗未来绝境战」機制總則與潘多拉段落。
    internal static class FruFailureRules
    {
        internal const int PenaltySeconds = 180;
        internal const int ResistanceSeconds = 16;
        internal const int SplitVulnerabilitySeconds = 2;

        internal static bool GazeHits(int target, int slot, bool facing)
            => slot != target && facing;

        internal static bool TowerExplodes(int? minimum, int participants)
            => minimum.HasValue && participants < minimum.Value;

        internal static StatusId WaveResistance(ActionId action)
        {
            switch (action)
            {
                case ActionId.光之波动_首段:
                case ActionId.光之波动_推进:
                case ActionId.光之波涛_余波:
                    return StatusId.光属性耐性大幅降低;
                case ActionId.暗之波动_首段:
                case ActionId.暗之波动_推进:
                case ActionId.暗之波涛_余波:
                    return StatusId.暗属性耐性大幅降低;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(action));
            }
        }

        // 通關樣本沒有漏塔。P1 火、雷大爆炸合併估算，非坦克 9 筆實受傷害／滿血中位數。
        // 未還原當時的減傷，可能低估。坦克 4 筆受個人減傷干擾，沿用資料產生器的 2.406 換算。
        internal static bool TryEstimateExplosion(uint id, out IncomingAbility ability)
        {
            if (id == 40132 || id == 40136)
            {
                ability = new IncomingAbility(0.9504, 0.9504 / 2.406, DamageKind.Magical);
                return true;
            }
            ability = default;
            return false;
        }
    }
}
