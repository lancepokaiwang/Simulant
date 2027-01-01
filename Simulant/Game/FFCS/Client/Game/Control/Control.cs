using System;
using System.Numerics;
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

        internal CameraManager CameraManager => Ptr.As<CameraManager>();
        internal MemoryField<uint> LocalPlayerEntityId => Ptr.Field<uint>(0x7698);
        internal BattleChara LocalPlayer => Ptr.ReadPtr(0x76A0).As<BattleChara>();
        // 繁中服分支：只有國際服的位移，7.3x 沒有核對過。目前沒有程式使用；要用之前先用 ClientLayout 區分（CameraManager、Camera 也是）。
        internal MemoryField<Matrix4x4> ViewProjectionMatrix => Ptr.Field<Matrix4x4>(0x76B0);
    }
}
