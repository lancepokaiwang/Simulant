using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Control;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        /// <summary>拦截场景交互，避免本地操作等待服务器响应。</summary>
        private Patch _interactionPatch;

        private static Patch CreateObjectInteractionPatch()
            => Patch.Overwrite(() => TargetSystem.InteractWithObjectFuncPtr, Patch.ReturnZero, warnOnByteMismatch: false);

        private void EnableInteractionHook()
        {
            if (_interactionPatch?.Enabled == true)
                return;

            // 交互若开始等待服务器响应，会影响防火墙期间的本地操作。
            EnableOptionalHook(ref _interactionPatch, CreateObjectInteractionPatch(), "場景互動攔截未能啟用，可能與其他外掛衝突。防火牆開啟期間，請勿與旅館門、僱員鈴等實體互動。");
        }

        private void DisableInteractionHook()
        {
            if (Patch.Disable(ref _interactionPatch))
                _host.LogRuntime("場景互動攔截已關閉。");
        }
    }
}
