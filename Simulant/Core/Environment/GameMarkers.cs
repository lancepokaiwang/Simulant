using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.UI;
using Simulant.Game.FFCS.Client.Network;
using System;
using System.Numerics;

namespace Simulant.Core.Environment
{
    internal static class GameMarkers
    {
        /// <summary>通过客户端的 SetTargetSign 收包入口设置或清除目标标记。</summary>
        /// <param name="marker">目标标记的槽位。</param>
        /// <param name="entityId">标记目标的实体编号，传入 <see cref="MarkingController.NoTarget"/> 清除标记。</param>
        /// <param name="sourceEntityId">路由实体编号，缺省时 SetTargetSign 仍会更新标记。</param>
        internal static void Mark(MarkerType marker, uint entityId, uint sourceEntityId = MarkingController.NoTarget)
            => PacketDispatcher.HandleActorControl(sourceEntityId, ActorControlCategory.SetTargetSign,
                (uint)marker, 0, 0, 0, 0, 0, 0, 0, entityId, 0);

        /// <summary>
        /// 試驗用（繁中服分支新增）：實體編號放在不同參數位置的 SetTargetSign。
        /// 原本的寫法（layout 0，編號放在獨立的目標參數）在繁中服客戶端會把標記槽寫成 0，標記不顯示（2026-12-11 日誌）。
        /// layout 1、2 另外把編號放在 a2、a3：實測讀回仍是 0。
        /// layout 3–6 放在 a7、a8、a6、a5：推論是繁中服客戶端這個函式的參數比較少，我們傳的 a7 或 a8 落在它的目標參數位置上。
        /// </summary>
        internal static void Mark(MarkerType marker, uint entityId, uint sourceEntityId, int layout)
            => PacketDispatcher.HandleActorControl(sourceEntityId, ActorControlCategory.SetTargetSign,
                (uint)marker, layout == 1 ? entityId : 0, layout == 2 ? entityId : 0, 0,
                layout == 6 ? entityId : 0, layout == 5 ? entityId : 0, layout == 3 ? entityId : 0, layout == 4 ? entityId : 0, entityId, 0);

        internal static void ClearMarker(MarkerType marker, uint sourceEntityId = MarkingController.NoTarget)
            => Mark(marker, MarkingController.NoTarget, sourceEntityId);

        public static void PlaceWaymarks(WaymarkLayout layout)
        {
            if (layout == null)
                throw new ArgumentNullException(nameof(layout));

            WriteWaymarks(layout);
        }

        public static void ClearWaymarks() => WriteWaymarks(null);

        private static void WriteWaymarks(WaymarkLayout layout)
        {
            MarkingController.Instance.UpdateFieldMarkers(markers =>
            {
                for (var slot = 0; slot < markers.Length; slot++)
                {
                    var position = layout?.Position(slot);
                    var p = position.GetValueOrDefault();
                    ref var marker = ref markers[slot];
                    marker.Position = new Vector3(p.X, p.Z, p.Y);
                    marker.X = (int)(p.X * 1000);
                    marker.Y = (int)(p.Z * 1000);
                    marker.Z = (int)(p.Y * 1000);
                    marker.Active = position.HasValue ? (byte)1 : (byte)0;
                }
            });
        }
    }
}
