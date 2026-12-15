using Simulant.Game;
using Simulant.Game.FFCS.Client.Game;
using System.Numerics;

namespace Simulant.Core.Firewall
{
    internal sealed partial class FirewallService
    {
        private static ActionRequest ReadActionRequest(QueueSlot slot, ushort executeCommandOpcode,
            ushort executeLocationCommandOpcode, ushort groundActionRequestOpcode)
        {
            var opcode = (ushort)slot.Opcode;
            var length = slot.Length;
            if (length == ExecuteCommandRequestsLength)
            {
                var command = slot.Command;
                if (opcode == executeCommandOpcode && command.Category == ExecuteCommandCategory.CancelCast)
                    return new ActionRequest(opcode, length);
                if (opcode == executeCommandOpcode && command.Category == ExecuteCommandCategory.StatusOff)
                {
                    var statusId = command.Param1;
                    var source = command.Param3;
                    return new ActionRequest(opcode, length, statusId, source == 0xE0000000u ? (uint?)null : source);
                }

                if (command.Category == ExecuteCommandCategory.PetOrder && (opcode == executeCommandOpcode || opcode == executeLocationCommandOpcode))
                {
                    var hasPosition = opcode == executeLocationCommandOpcode;
                    var target = hasPosition ? (ulong?)null : command.TargetId;
                    var position = hasPosition ? ToActPosition(command.Position) : (Vector3?)null;
                    return new ActionRequest(ActionRequestKind.PetCommand, opcode, length, command.Param1, ActionType.PetAction,
                        0, 0, 0, 0, target, position, null);
                }
            }

            if (ClientLayout.IsLegacy73 && length != TargetedGroundActionRequestLength)
            {
                // 7.3x：普通与地面请求等长，按 opcode 区分；正文布局见 ActionBody73。
                var legacy = slot.Action73;
                var legacyRotation = PacketCodec.DecodeUShortHeading(legacy.Rotation);
                var legacyFacing = PacketCodec.DecodeUShortHeading(legacy.Facing);
                if (groundActionRequestOpcode != 0 && opcode == groundActionRequestOpcode)
                    return new ActionRequest(ActionRequestKind.Ground, opcode, length, legacy.ActionId, (ActionType)legacy.ActionType,
                        legacy.SourceSequence, legacy.CastProc, legacyRotation, legacyFacing, null, ToActPosition(legacy.GroundPosition), null);

                return new ActionRequest(ActionRequestKind.Normal, opcode, length, legacy.ActionId, (ActionType)legacy.ActionType,
                    legacy.SourceSequence, legacy.CastProc, legacyRotation, legacyFacing, legacy.TargetId, null, legacy.ExtraParam);
            }

            var action = slot.Action;
            var rotation = PacketCodec.DecodeUShortHeading(action.Rotation);
            var facing = PacketCodec.DecodeUShortHeading(action.Facing);
            ActionRequestKind kind;
            ulong? targetId = null;
            Vector3? groundPosition = null;
            uint? extraParam = null;
            // 三种技能请求的长度各自唯一，用它选择正文布局。
            switch (length)
            {
                case GroundActionRequestLength:
                    kind = ActionRequestKind.Ground;
                    groundPosition = ToActPosition(action.GroundPosition);
                    break;
                case TargetedGroundActionRequestLength:
                    kind = ActionRequestKind.TargetedGround;
                    targetId = action.TargetId;
                    groundPosition = ToActPosition(action.TargetedGroundPosition);
                    break;
                default:
                    kind = ActionRequestKind.Normal;
                    targetId = action.TargetId;
                    extraParam = action.ExtraParam;
                    break;
            }

            return new ActionRequest(kind, opcode, length, action.ActionId, (ActionType)action.ActionType,
                action.SourceSequence, action.CastProc, rotation, facing, targetId, groundPosition, extraParam);
        }

        private static Vector3 ToActPosition(Vector3 position)
            => new Vector3(position.X, position.Z, position.Y);
    }
}
