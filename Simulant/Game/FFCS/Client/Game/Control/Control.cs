using System;
using BattleChara = Simulant.Game.FFCS.Client.Game.Character.Character;

namespace Simulant.Game.FFCS.Client.Game.Control
{
    // Client::Game::Control::Control
    // 无基类，大小 0x76F0。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/Control/Control.cs
    internal struct Control : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("4C 8D 35 * * * * 48 8B 09")]
        internal static IntPtr InstancePtr { get; set; }

        internal static Control Instance() => InstancePtr.As<Control>();

        // 繁中服分支（2026-12-15，P4→P5 鏡頭演出）：CameraManager 在 Control 開頭（+0x0），
        // 第一個欄位是一般遊戲鏡頭的指標，+0x48 是目前使用中的鏡頭編號（0＝一般鏡頭）。
        // 偏移取自繁中服衛月附的 FFXIVClientStructs（第 6966 版 e95eb0de7），國際服 15.0.4.3 版相同。
        internal GameCamera Camera => Ptr.ReadPtr(0x0).As<GameCamera>();
        internal MemoryField<int> ActiveCameraIndex => Ptr.Field<int>(0x48);

        // 繁中服分支（2026-12-30，登天鬥第四層轉場）：動作檔裡的鏡頭軌（TMB 的 C168）要有這個物件才會接管鏡頭，
        // 平常是空的，副本流程（Director）需要時才建立、結束時釋放〔遊戲程式：國際服與繁中服 7.3 相同〕。FFCS 沒有收錄。
        internal IntPtr TimelineCamera => Ptr.ReadPtr(0x7690);

        [SigPattern("40 53 48 83 EC 20 48 83 B9 ? ? ? ? 00 48 8B D9 75 2B 33 D2 45 33 C0 8D 4A 02 E8")]
        internal static IntPtr CreateTimelineCameraFuncPtr { get; set; }

        /// <summary>已經有的時候不會重複建立。</summary>
        internal void CreateTimelineCamera() => CreateTimelineCameraFuncPtr.Call(Ptr);

        [SigPattern("48 89 5C 24 08 57 48 83 EC 20 48 8B F9 48 8B 89 ? ? ? ? 48 85 C9 74 ? 80 39 00 48 8B D9 74 ? 83 3D ? ? ? ? 03")]
        internal static IntPtr ReleaseTimelineCameraFuncPtr { get; set; }

        /// <summary>正在接管鏡頭時會先切回一般鏡頭；沒有物件時什麼都不做。</summary>
        internal void ReleaseTimelineCamera() => ReleaseTimelineCameraFuncPtr.Call(Ptr);

        internal MemoryField<uint> LocalPlayerEntityId => Ptr.Field<uint>(0x7698);
        internal BattleChara LocalPlayer => Ptr.ReadPtr(0x76A0).As<BattleChara>();
    }
}
