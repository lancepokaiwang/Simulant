using System;
using System.Numerics;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::GameMain
    // 无基类，大小 0x4170。
    // https://github.com/aers/FFXIVClientStructs/blob/80cb4a7b7e11a6702e2eb8839afd301a918c638e/FFXIVClientStructs/FFXIV/Client/Game/GameMain.cs
    public struct GameMain : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("48 8D 0D * * * * 0F 28 F2 48 89 44 24 ?")]
        public static IntPtr InstancePtr { get; set; }
        public static GameMain Instance => InstancePtr.As<GameMain>();
        internal MemoryField<bool> ConnectedToZone => Ptr.Field<bool>(ClientLayout.V(0x40FE, 0x4096));
        public MemoryField<uint> TerritoryLoadState => Ptr.Field<uint>(ClientLayout.V(0x4100, 0x4098)); // 1：加载中，2：已加载，3：卸载中。
        public MemoryField<uint> CurrentTerritoryTypeId => Ptr.Field<uint>(ClientLayout.V(0x4108, 0x40A0));
        internal MemoryField<uint> CurrentTerritoryFilterKey => Ptr.Field<uint>(ClientLayout.V(0x4110, 0x40A8));
        public MemoryField<ushort> CurrentContentFinderConditionId => Ptr.Field<ushort>(ClientLayout.V(0x4114, 0x40AC));
        internal MemoryField<uint> TransitionTerritoryFilterKey => Ptr.Field<uint>(ClientLayout.V(0x411C, 0x40B4));

        // from Hyperborea, 对照 IDA 修改了参数
        [SigPattern("40 55 56 41 54 41 56 41 57 48 81 EC ? ? ? ? 48 8B 05 ? ? ? ? 48 33 C4 48 89 44 24",
            "40 55 41 54 41 55 41 56 41 57 48 83 EC 60 4C 8B F1 45 0F B6 E9 8B CA 45 8B E0 8B EA")] // 繁中服 7.3（2026.11.05）备选签名。
        public static IntPtr LoadZoneFuncPtr { get; set; }

        public IntPtr LoadZone(uint territoryId, int storyProgress = 0, byte unused = 0, bool triggerSomething = true)
            => LoadZoneFuncPtr.Call<IntPtr>(Ptr, territoryId, storyProgress, unused, (byte)(triggerSomething ? 1 : 0));

        [SigPattern("E8 * * * * 66 41 89 B7", "E8 * * * * 8D 46 0A")] // 繁中服 7.3（2026.11.05）备选签名。
        public static IntPtr ExecuteCommandFuncPtr { get; set; }

        /// <summary>按命令类别提交普通请求。</summary>
        public static bool ExecuteCommand(ExecuteCommandCategory command,
            int param1 = 0, int param2 = 0, int param3 = 0, int param4 = 0)
            => ExecuteCommand(unchecked((int)command), param1, param2, param3, param4);

        public static bool ExecuteCommand(int command, int param1 = 0, int param2 = 0, int param3 = 0, int param4 = 0)
            => ExecuteCommandFuncPtr.Call<bool>(command, param1, param2, param3, param4);

        [SigPattern("E8 * * * * 49 8D 54 24 ? B9")]
        public static IntPtr ExecuteLocationCommandFuncPtr { get; set; }

        /// <summary>按命令类别提交带原生坐标的请求。</summary>
        public static bool ExecuteLocationCommand(IntPtr vector3Ptr, ExecuteCommandCategory command,
            int param1 = 0, int param2 = 0, int param3 = 0, int param4 = 0)
            => ExecuteLocationCommand(vector3Ptr, unchecked((int)command), param1, param2, param3, param4);

        public static bool ExecuteLocationCommand(IntPtr vector3Ptr, int command, int param1 = 0, int param2 = 0, int param3 = 0, int param4 = 0)
            => ExecuteLocationCommandFuncPtr.Call<bool>(command, vector3Ptr, param1, param2, param3, param4);

        public struct Festival : IMemoryObject
        {
            public IntPtr Ptr { get; set; }
            public MemoryField<ushort> Id => Ptr.Field<ushort>(0x00);
            public MemoryField<ushort> Phase => Ptr.Field<ushort>(0x02);
        }
    }
}
