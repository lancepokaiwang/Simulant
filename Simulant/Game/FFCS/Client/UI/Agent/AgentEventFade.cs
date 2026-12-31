using System;

namespace Simulant.Game.FFCS.Client.UI.Agent
{
    // Client::UI::Agent::AgentEventFade
    //   Client::UI::Agent::AgentInterface
    //     Component::GUI::AtkModuleInterface::AtkEventInterface
    // 繁中服分支（2026-12-30，登天鬥第四層轉場）：蓋住整個畫面的淡出與淡入，任務劇情的 WhiteFadeOut／WhiteFadeIn 用它。
    // FFCS 只有編號，沒有收錄函式；國際服與繁中服 7.3 的函式內容相同〔遊戲程式〕。
    internal struct AgentEventFade : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        /// <summary>白色；遊戲自己的 WhiteFadeOut／WhiteFadeIn 都傳這個值〔遊戲程式〕。</summary>
        private const int White = 2;

        /// <summary>0 是沒有淡出；淡出後與進行中都不是 0〔遊戲程式〕。</summary>
        internal MemoryField<int> State => Ptr.Field<int>(0x28);

        [SigPattern("48 89 5C 24 10 48 89 6C 24 18 56 57 41 56 48 81 EC 80 00 00 00 0F 29 74 24 70 48 8B 05 ? ? ? ? 48 33 C4 48 89 44 24 60 BB 04 00 00 00 48 8D 44 24 20 48 8B E9 41 8B F9 8B CB 0F 28 F2 8B F2 45 33 F6")]
        internal static IntPtr FadeFuncPtr { get; set; }

        /// <summary>整個畫面轉白，或從全白退回來。秒數是 0 時立刻完成，這時如果沒有白幕就不會有任何動作。</summary>
        internal void FadeWhite(bool toWhite, float seconds) => FadeFuncPtr.Call<IntPtr>(Ptr, toWhite ? 1 : 0, seconds, White);
    }
}
