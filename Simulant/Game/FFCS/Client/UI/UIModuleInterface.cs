using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.UI.Info;
using Simulant.Game.FFCS.Client.UI.Misc;
using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // 原生 Client::UI::UIModuleInterface，无基类，大小 0x08，是 UIModule 的基类。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIModuleInterface.cs
    internal struct UIModuleInterface : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal RaptureAtkModule GetRaptureAtkModule2() 
            => Ptr.CallVFunc<IntPtr>(8).As<RaptureAtkModule>();

        internal RaptureHotbarModule GetRaptureHotbarModule()
            => Ptr.CallVFunc<IntPtr>(13).As<RaptureHotbarModule>();

        internal AddonConfig GetAddonConfig() 
            => Ptr.CallVFunc<IntPtr>(19).As<AddonConfig>();

        internal InfoModule GetInfoModule()
            => Ptr.CallVFunc<IntPtr>(35).As<InfoModule>();

        // 繁中服分支：7.3x 的 78（GetUIInputData）與下方 ToggleUi 的 156 已和繁中服衛月附帶的 FFXIVClientStructs（第 6966 版）核對（2026-12-15）。
        internal UIInputData GetUIInputData()
            => Ptr.CallVFunc<IntPtr>(ClientLayout.V(81, 78)).As<UIInputData>();

        // FFCS 未声明。国服 7.58、7.59，国际服 7.58。
        // AgentLobby 原生登出使用虚槽 2 清除输入掩码，该入口按 ushort 掩码更新 UIInputModule。
        // 沿 UIInputModule 检查 CMD_CHAT 的路径确认掩码 2 控制聊天键位。
        internal void EnableChatInput()
            => Ptr.CallVFunc(2, (ushort)2, true);

        // 繁中服分支：虛槽編號沿用合併前 HandlePacket 的 ClientLayout.V(125, 122)。7.3x 的 122 已和繁中服衛月附帶的
        // FFXIVClientStructs（第 6966 版，UIModuleVirtualTable.HandlePacket）核對（2026-12-15）。
        // ZoneInit 在 7.3x 不送（原因見 ZoneService.SwitchTerritoryInFrame）。
        /// <summary>通过 UIModule.HandlePacket 通知界面切换区域，按指针传入进图包。</summary>
        internal void HandleZoneInitPacket(ZoneInitPacket packet)
            => Ptr.CallVFunc(ClientLayout.V(125, 122), (int)UIModulePacketType.ZoneInit, 0u, RemoteInput.Struct(packet));

        /// <summary>通过 UIModule.HandlePacket 通知界面切换职业，职业编号由 uintParam 传入，包指针为空。</summary>
        internal void HandleClassJobChange(Job job)
            => Ptr.CallVFunc(ClientLayout.V(125, 122), (int)UIModulePacketType.ClassJobChange, (uint)job, IntPtr.Zero);

        internal void ToggleUi(UiFlags flags, bool enable, bool disableTransition = true)
            => Ptr.CallVFunc(ClientLayout.V(159, 156), (int)flags, enable, disableTransition);
    }

    internal enum UIModulePacketType
    {
        ClassJobChange = 2,
        ZoneInit = 5,
    }
}
