using System.Numerics;
using System.Runtime.InteropServices;

namespace Simulant.Game.NetworkC2S
{
    // FFCS 未声明。国服/国际服 7.58。
    // 从 ActionManager.UseActionLocation 的三个构包分支核对正文，按描述符长度选取尾部布局。
    // CastProc 取自 GetAdjustedCastTime 的 outOptProc，opcode 由各客户端的构包指令确定。
    /// <summary>三种技能请求的正文布局。</summary>
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct ActionBody
    {
        /// <summary>普通技能的正文字节数。</summary>
        internal const int NormalSize = 0x20;
        /// <summary>地面技能的正文字节数。</summary>
        internal const int GroundSize = 0x18;
        /// <summary>最长技能请求的正文字节数。</summary>
        internal const int Size = 0x28;

        /// <summary>客户端调整后的动作 ID。</summary>
        [FieldOffset(0x00)] internal uint ActionId;
        /// <summary>GetAdjustedCastTime 写出的咏唱修正。</summary>
        [FieldOffset(0x04)] internal byte CastProc;
        /// <summary>包内的动作类型。</summary>
        [FieldOffset(0x05)] internal byte ActionType;
        /// <summary>技能请求序号。</summary>
        [FieldOffset(0x06)] internal ushort SourceSequence;
        /// <summary>压缩后的施法者朝向。</summary>
        [FieldOffset(0x08)] internal ushort Rotation;
        /// <summary>压缩后的动作朝向。</summary>
        [FieldOffset(0x0A)] internal ushort Facing;
        /// <summary>地面请求的原生落点。</summary>
        [FieldOffset(0x0C)] internal Vector3 GroundPosition;
        /// <summary>普通或带目标地面请求的完整目标身份。</summary>
        [FieldOffset(0x10)] internal ulong TargetId;
        /// <summary>普通技能的附加参数。</summary>
        [FieldOffset(0x18)] internal uint ExtraParam;
        /// <summary>带目标地面请求的原生落点。</summary>
        [FieldOffset(0x18)] internal Vector3 TargetedGroundPosition;
    }

    // 繁中服 7.3（2026.11.05）。普通与地面技能请求的描述符长度同为 0x30，正文头部字段顺序与 7.58 不同；
    // 带目标地面请求（长度 0x38）与 7.58 布局一致，仍用 ActionBody 读取。
    // 普通请求构包函数 RVA 0xA709C0，地面请求 0xA70AC0：CastProc、ActionType 在前，ActionId 在 +0x04，
    // 请求序号、施法者朝向、动作朝向依次在 +0x08、+0x0A、+0x0C。
    /// <summary>7.3x 客户端普通和地面技能请求的正文布局。</summary>
    [StructLayout(LayoutKind.Explicit, Size = Size)]
    internal struct ActionBody73
    {
        internal const int Size = 0x28;

        [FieldOffset(0x00)] internal byte CastProc;
        [FieldOffset(0x01)] internal byte ActionType;
        [FieldOffset(0x04)] internal uint ActionId;
        [FieldOffset(0x08)] internal ushort SourceSequence;
        [FieldOffset(0x0A)] internal ushort Rotation;
        [FieldOffset(0x0C)] internal ushort Facing;
        /// <summary>普通请求的完整目标身份。</summary>
        [FieldOffset(0x10)] internal ulong TargetId;
        /// <summary>地面请求的原生落点。</summary>
        [FieldOffset(0x10)] internal Vector3 GroundPosition;
        /// <summary>普通请求的附加参数。</summary>
        [FieldOffset(0x18)] internal uint ExtraParam;
    }
}
