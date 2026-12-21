using Simulant.Game.FFCS.Client.UI.Agent;
using Simulant.Game.FFCS.Component.GUI;
using System;

namespace Simulant.Game.FFCS.Client.UI
{
    // Client::UI::UIModule
    //   Client::UI::UIModuleInterface
    //   Component::GUI::AtkModuleEvent
    //   Component::Excel::ExcelLanguageEvent
    //   Common::Configuration::ConfigBase::ChangeEventInterface
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/UI/UIModule.cs
    public struct UIModule : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        public AgentModule AgentModule
            => Ptr.CallVFunc<IntPtr>(37).As<AgentModule>();

        internal RaptureShellModule ShellModule => Ptr.CallVFunc<IntPtr>(9).As<RaptureShellModule>();

        public AtkModule AtkModule => Ptr.CallVFunc<IntPtr>(7).As<AtkModule>();

        // FFCS 未声明。国服/国际服 7.58。
        // 从 WarpInfo 完成入区时的界面调用复核淡入虚槽，再沿相邻虚槽对 RaptureAtkModule 的调用核对淡出。
        // 淡入和淡出分别使用虚槽 148、149。
        /// <summary>使用区域切换的 FadeMiddle 层，帧数按 59.94 帧/秒计算。</summary>
        internal void FadeMiddle(bool toBlack, uint frames)
        {
            // 繁中服分支新增：虛槽 148、149 是國服／國際服 7.58 的編號，繁中服（7.3x）的對應編號沒有查到。
            // 使用者實測（2026-12-11）：絕 光暗未來殲滅戰 P5 過本黑屏之後整個操作卡死（不能轉視角、按鍵沒反應），不開示範也一樣，要小退才恢復。
            // 推論是在 7.3x 上這兩個編號是別的函式；查到正確編號之前，繁中服不做黑屏淡入淡出。
            if (ClientLayout.IsLegacy73)
                return;

            Ptr.CallVFunc(toBlack ? 149 : 148, 0u, frames, 1u, (byte)0, 0u);
        }
    }

    [Flags]
    internal enum UiFlags
    {
        None = 0,
        Shortcuts = 1 << 0, // disable ui shortcuts
        Hud = 1 << 1,
        Nameplates = 1 << 2,
        Chat = 1 << 3,
        ActionBars = 1 << 4,
        Unk32 = 1 << 5, // same as 1 ?
        TargetInfo = 1 << 6, // + disable system menu / ESC key

        // 项目组合掩码，用于统一恢复临时隐藏的界面。
        All = Shortcuts | Hud | Nameplates | Chat | ActionBars | Unk32 | TargetInfo
    }
}
