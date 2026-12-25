using Simulant.Content.U5a.Data;
using System.Linq;

namespace Simulant.Content.U5a.Presets
{
    // P2 假隊友轉火（繁中服分支新增，2026-12-25）。判斷見 Data/TeaP2TargetSwap.cs，扣血見 TeaBossHealth.Redirect 與 Inherit。
    internal sealed partial class TeaP2
    {
        private bool _swapEnabled;
        private TeaP2TargetSwap _swap;
        private string _swapShown = "";

        private bool SwapAvailable(int slot) => IsAlive(slot) && (IsDemo || slot != Self);

        private void StartTargetSwap()
        {
            if (!_swapEnabled)
                return;
            _swap = new TeaP2TargetSwap();
            _swapShown = "";
            _bruteHealth.Redirect = slot => _swap.Direction < 0 && _swap.Switched(slot) && _cruiseHealth.CanReceive ? _cruiseHealth : null;
            _cruiseHealth.Redirect = slot => _swap.Direction > 0 && _swap.Switched(slot) && _bruteHealth.CanReceive ? _bruteHealth : null;
            ShowSwapTargets();
            Poll(0.5, UpdateTargetSwap, "P2 假隊友轉火檢查", firstDelay: 0.5);
        }

        private bool UpdateTargetSwap()
        {
            if (_phaseOver || _bruteDown || _cruiseDown)
                return false;
            _swap.Update(_bruteHealth.AheadOfLog - _cruiseHealth.AheadOfLog, SwapAvailable);
            ShowSwapTargets();

            var boss = _swap.Direction > 0 ? "殘暴正義號" : "巡航驅逐者";
            var who = string.Join("、", Enumerable.Range(0, 8).Where(slot => _swap.ChangesBoss(slot) && SwapAvailable(slot)).Select(slot => Roles[slot].ToString()));
            var shown = who.Length == 0 ? "" : $"{who} 轉火{boss}";
            if (shown != _swapShown)
                DamageMessage(shown.Length == 0 ? "【轉火】假隊友回到原本的目標。" :
                    $"【轉火】{shown}（殘暴正義號 {_bruteHealth.Percent:0.0}%，巡航驅逐者 {_cruiseHealth.Percent:0.0}%）。", echo: true);
            _swapShown = shown;
            return true;
        }

        /// <summary>
        /// 演出：遠程 D4 平時打巡航驅逐者，轉火的人換打另一隻。只換攻擊與面向，站位仍以共同目標（殘暴正義號）計算，不影響機制走位。
        /// 近戰 D1 平時的演出維持原樣（打共同目標），因為站位離巡航驅逐者太遠時會沒有攻擊動作。
        /// </summary>
        private void ShowSwapTargets()
        {
            for (var slot = 4; slot < 8; slot++)
            {
                if (!SwapAvailable(slot))
                    continue;
                var cruise = _swap.Switched(slot) ? _swap.Direction < 0 : slot == 7;
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], cruise ? Cruise : null, keepPosition: true);
            }
        }

        private void ClearSwapTargets()
        {
            if (_swap == null)
                return;
            for (var slot = 4; slot < 8; slot++)
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], null);
        }

        /// <summary>一隻倒下：活著的假隊友全部打剩下那隻。</summary>
        private void FocusSurvivor()
        {
            if (_swap == null)
                return;
            ClearSwapTargets();
            _bruteHealth.Redirect = _cruiseHealth.Redirect = null;
            if (_finale.BothDown)
                return;
            if (_bruteDown)
                _cruiseHealth.Inherit(_bruteHealth);
            else
                _bruteHealth.Inherit(_cruiseHealth);
            DamageMessage($"【轉火】{(_bruteDown ? "殘暴正義號" : "巡航驅逐者")}倒下，假隊友全部改打{(_bruteDown ? "巡航驅逐者" : "殘暴正義號")}。", echo: true);
        }
    }
}
