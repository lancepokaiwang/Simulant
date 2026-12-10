using Simulant.ACT;
using Simulant.Game;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        /// <summary>防火墙开启期间拦截区域收包的补丁。</summary>
        private Patch _receivePatch;

        private static Patch CreateReceivePatch()
            => Patch.Overwrite(() => AddressStore.ForwardZonePacketFuncPtr, new byte[] { 0xC3 }); // ret

        private void EnableReceiveHook()
        {
            if (_receivePatch?.Enabled == true)
                return;

            _receivePatch = CreateReceivePatch();

            if (!XivPluginInterop.TrySuspendNetworkTimeout())
                _host.LogWarning("禁用解析外掛收包計時器失敗，如果右下角出現無法接收資料的 ACT 彈窗屬於正常現象。");

            // 在 Zone 回调转发处返回，保留 NetworkModule 的出队和连接维护。
            _receivePatch.Enable(_host.LogWarning);
            _host.LogRuntime("收包 Hook 已開啟，攔截區域包分發。");
        }

        private void DisableReceiveHook()
        {
            if (_receivePatch == null)
                return;

            XivPluginInterop.TryRestoreNetworkTimeout();
            if (Patch.Disable(ref _receivePatch))
                _host.LogRuntime("收包 Hook 已關閉，恢復正常收包。");
        }
    }
}
