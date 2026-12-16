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

        internal MemoryField<uint> LocalPlayerEntityId => Ptr.Field<uint>(0x7698);
        internal BattleChara LocalPlayer => Ptr.ReadPtr(0x76A0).As<BattleChara>();
    }
}
