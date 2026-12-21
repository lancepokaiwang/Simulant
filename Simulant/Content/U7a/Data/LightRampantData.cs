using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P2-3 光之失控「日野」解法放光圈（光之錘）的路線（繁中服分支新增）。
    /// <para>表裡的距離與方位（北 0、順時針）是從 3 號點（西南）起跑那人的；從 1 號點（東北）起跑那人點對稱。
    /// P23光之失控 會把整條路線轉 60 度（Rotate），所以 <see cref="JpTrail"/> 存的是轉之前的座標（x 往東、y 往南）。</para>
    /// <para>來源代號：〔使用者〕使用者說明的放法（2026-12-13）；〔FF Logs〕公開記錄的第 12 場
    /// （同樣在 1、3 號點放光圈）；〔原作者〕P23光之失控 的數值；〔自訂〕為了讓 NPC 跑得到、不出事而定的數值。</para>
    /// <para>使用者的放法：第一個在 1、3 號點前；第二個往場外走到第一個圈的邊上；第三、四個順時針，不碰到前面的圈、盡量靠內；
    /// 第五個場內沒空間，稍微往場外放，同時往 A／C 附近的集合點走。</para>
    /// </summary>
    internal static class LightRampantData
    {
        /// <summary>光之錘與冰圈的半徑，和 P23光之失控.PuddleRadius 相同。〔原作者〕</summary>
        internal const float HammerRadius = 6;

        /// <summary>
        /// 第一個落點離場中的距離（1、3 號點在離場中 10 米）。〔FF Logs〕3.35／3.37 米；取 3.5 米讓兩人相距 7 米。〔自訂〕
        /// </summary>
        internal const float JpFirstDropRadius = 3.5f;

        /// <summary>
        /// NPC 落點的隨機誤差。第一輪兩人只相距 7 米，之後每個圈也貼著前面的圈放，原作者的 1 米誤差會讓圈互相碰到。〔自訂〕
        /// </summary>
        internal const float JpDropTolerance = 0.25f;

        /// <summary>
        /// 五個落點（離場中的距離、方位）。用本機的幾何檢查找出（.local/analysis/fru_light_rampant，不進版本庫）；
        /// 每個都離前面所有的圈（自己的與對面那人的）6.5 米以上：半徑 6 加兩邊誤差。
        /// <list type="number">
        /// <item>3.5 米 225°：3 號點前。〔使用者〕〔FF Logs〕</item>
        /// <item>9.2 米 225°：同方向往外，離第一個 5.7 米（貼著半徑 6 的圈邊）。〔使用者〕〔FF Logs〕5.7 米、使用者那場 5.6 米。
        /// 貼到 6 米（9.5 米處）時光錘會擦到西南塔偏 3 號點那側的 NPC（離場中 15.5 米、228°）。</item>
        /// <item>8.6 米 268.5°：順時針、不碰前兩個圈的最內側。〔使用者〕〔自訂〕</item>
        /// <item>8.2 米 315°：同上；從第三個走過來不穿過第一個圈（16.8 秒起有判定）。〔使用者〕〔自訂〕</item>
        /// <item>10.5 米 355°：往外放，圈的內緣離場中 4.5 米，不蓋住中央塔（半徑 4，第五個冰圈 29.7 秒才消失）。〔使用者〕〔自訂〕
        /// 第五輪時西北塔的人正經過北塔去分攤，所以那人改走場邊（<see cref="JpSoakerViaRadius"/>）。</item>
        /// </list>
        /// 對照：使用者那場（換到 3 號點這側）7.6 米 223.5°、8.7 米 263°、9.7 米 313°、11.5 米 351°；
        /// FF Logs 那場 7.87 米 222°、10.44 米 246°、9.2 米 277°、8.91 米 331°。
        /// </summary>
        internal static readonly (float Radius, float Bearing)[] JpDrops =
        {
            (3.5f, 225f), (9.2f, 225f), (8.6f, 268.5f), (8.2f, 315f), (10.5f, 355f)
        };

        /// <summary>
        /// 放完第五個後先經過的場邊點，再去東北（A 附近）的分攤點。直接走的話，分攤點在 42° 時會穿過
        /// 對面那人第二個圈（8.2～9.2 米、45°，18.4～25.1 秒有判定）。〔自訂〕
        /// </summary>
        internal static readonly (float Radius, float Bearing) JpStackWaypoint = (15f, 15f);

        /// <summary>
        /// 西北、東南塔的人去分攤時經過的點離場中的距離，方位是北、南塔（P23光之失控.StackViaTower）。
        /// 原作者經過塔中心（16 米），第五輪光錘（19.085 秒）時正好在第五個落點旁邊，模擬重播量到 5.5 米、被擦到。
        /// 本機模型（.local/analysis/fru_light_rampant；取光錘時間前後 0.3 秒內離落點最近的距離）：16 米 5.47 米、
        /// 17 米 6.2 米、18 米 6.88 米，而且仍趕得上分攤。〔自訂〕
        /// </summary>
        internal const float JpSoakerViaRadius = 18;

        /// <summary>
        /// P23光之失控.PuddleWaypoint 給的點是不是真的繞路點：不是終點本身，而且從那裡直走到終點不碰到任何圓。
        /// 暫時過不去時它給的是直線上、圈外的等待點，從那裡還是過不去，不算繞路點。
        /// 「碰到」的判斷和 PuddleWaypoint 相同：線段離圓心不超過半徑就算。
        /// </summary>
        internal static bool IsDetour(Vector2 waypoint, Vector2 destination, IEnumerable<(Vector2 Center, float Radius)> circles)
        {
            if (waypoint == destination)
                return false;

            var travel = destination - waypoint;
            var lengthSquared = travel.LengthSquared();
            foreach (var circle in circles)
            {
                var offset = waypoint - circle.Center;
                var fraction = Math.Max(0, Math.Min(1, -Vector2.Dot(offset, travel) / lengthSquared));
                if ((offset + travel * fraction).LengthSquared() <= circle.Radius * circle.Radius)
                    return false;
            }
            return true;
        }

        /// <summary>中央塔（半徑 4 米）裡改站的點離場中最遠多少，留 1 米餘裕。〔自訂〕</summary>
        internal const float TowerSpotLimit = 3;

        /// <summary>
        /// 要進中央塔的人抽到的落點（相對場中）被冰圈蓋住時，換成塔內離它最近、沒被蓋住的點；沒被蓋住或整座塔都被蓋住時不變。
        /// <para>練習者把第五個圈放得太靠內時會蓋住塔的一側（2026-12-17 回報：離場中 8.5 米，路線是 10.5 米）。落點在圈裡的 NPC 會在圈外
        /// 等到 29.717 秒冰圈消失才走，趕不上 30.906 秒的結算。</para>
        /// </summary>
        internal static Vector2 ClearTowerSpot(Vector2 spot, IReadOnlyList<(Vector2 Center, float Radius)> circles)
        {
            // 比圈邊多留 0.1 米，免得站在邊上。
            bool Covered(Vector2 point) => circles.Any(circle => Vector2.Distance(point, circle.Center) <= circle.Radius + 0.1f);

            if (!Covered(spot))
                return spot;

            var best = spot;
            var bestDistance = float.PositiveInfinity;
            for (var ring = 0; ring <= 6; ring++)
                for (var step = 0; step < 32; step++)
                {
                    var radius = TowerSpotLimit * ring / 6;
                    var angle = step * Math.PI / 16;
                    var point = new Vector2((float)(radius * Math.Sin(angle)), (float)(radius * Math.Cos(angle)));
                    var distance = Vector2.Distance(point, spot);
                    if (distance >= bestDistance || Covered(point))
                        continue;
                    best = point;
                    bestDistance = distance;
                }
            return best;
        }

        /// <summary><see cref="JpDrops"/> 轉 60 度之前的座標，給 P23光之失控.HammerOffset 用。</summary>
        internal static readonly Vector2[] JpTrail = JpDrops.Select(drop => Unrotated(drop.Radius, drop.Bearing)).ToArray();

        /// <summary><see cref="JpStackWaypoint"/> 轉 60 度之前的座標。</summary>
        internal static readonly Vector2 JpStackWaypointOffset = Unrotated(JpStackWaypoint.Radius, JpStackWaypoint.Bearing);

        // P23光之失控.Rotate 讓方位減 60 度，所以先加回去。
        private static Vector2 Unrotated(float radius, float bearing)
        {
            var radians = (bearing + 60) * Math.PI / 180;
            return new Vector2((float)(radius * Math.Sin(radians)), (float)(-radius * Math.Cos(radians)));
        }
    }
}
