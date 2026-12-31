using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M11S.Data
{
    /// <summary>繁中服分支：流星雨、王者隕石、隕石狂奔的幾何與站位。範圍取自〔BossMod〕，站位照〔攻略〕MMW，和〔FF Logs〕核對過。</summary>
    internal static class MeteorData
    {
        private static readonly Vector2 Center = WeaponData.Center;

        // ── 流星雨 ──
        internal const float KissRadius = 4, StoneBlast = 8, FireballHalfWidth = 3, StoneRadius = 2.16f, StoneSpacing = 6;
        /// <summary>三輪放石頭的人與位置。</summary>
        internal static readonly int[][] KissSlots = { new[] { 2, 3 }, new[] { 6, 7 }, new[] { 4, 5 } };
        internal static readonly Vector2[][] KissSpots =
        {
            new[] { new Vector2(84.6f, 114.9f), new Vector2(104.7f, 94.9f) }, new[] { new Vector2(89.7f, 109.5f), new Vector2(104.2f, 103.7f) },
            new[] { new Vector2(95.3f, 103.9f), new Vector2(103.8f, 95.2f) }
        };
        /// <summary>被點名前要離首領最近的兩個位置，避開前一顆石頭的爆炸。</summary>
        internal static readonly Vector2[] KissWait = { new Vector2(97.3f, 101), new Vector2(98.8f, 103) };
        /// <summary>第一次大火：坦克排在最前面，隊伍在東南。</summary>
        internal static readonly Vector2 FirstTank = new Vector2(103.4f, 103.2f), FirstSecond = new Vector2(104.6f, 104.3f), FirstParty = new Vector2(107.2f, 106.7f);
        /// <summary>第二、三、四次大火後先退到這裡，躲開石頭的爆炸；也避開正要落下的石頭。</summary>
        internal static readonly Vector2[] BlastFlee = { new Vector2(110, 108), new Vector2(112, 92.5f), new Vector2(93.5f, 91.5f) };
        internal static readonly Vector2 ShockwaveSpot = new Vector2(82.8f, 116.7f);

        /// <summary>石頭後面、從首領看過去的直線上。</summary>
        internal static Vector2 Behind(Vector2 stone, float gap = 3.8f) => stone + Vector2.Normalize(stone - Center) * gap;
        internal static bool OnRay(Vector2 position, Vector2 from, Vector2 toward, float halfWidth)
        {
            var direction = Vector2.Normalize(toward - from);
            var offset = position - from;
            return Vector2.Dot(offset, direction) >= 0 && Math.Abs(offset.X * direction.Y - offset.Y * direction.X) <= halfWidth;
        }
        /// <summary>有石頭擋在首領與這個位置之間。寬度比石頭的半徑多留一點〔自訂〕。</summary>
        internal static bool Covered(Vector2 position, IEnumerable<Vector2> stones)
            => stones.Any(stone => OnRay(position, Center, stone, StoneRadius + 0.6f) && Vector2.Distance(position, Center) > Vector2.Distance(stone, Center));

        internal static readonly Vector2[] Magnets = { new Vector2(100, 75), new Vector2(125, 100), new Vector2(100, 125), new Vector2(75, 100) };

        // 另一顆石頭在東北（第一、三輪）：三場擊殺紀錄的 6 輪裡，坦克接線的路線都符合「南、西、東、北」依序優先連西南石〔FF Logs〕，
        // 影片 1012 秒的「西連西南、東連東北」也是〔攻略〕MMW。
        // 另一顆在東南（第二輪）：影片 1056 秒是北連西南、南連東南〔攻略〕MMW。紀錄的打法放在西北，把它對著西南的對角線鏡射後
        // 是「西先於南、南先於東」〔FF Logs〕；北與西一起出現時兩邊都沒有資料，取兩條線不交叉的那種〔推論〕。
        private static readonly int[] OrderNorthEast = { 2, 3, 1, 0 }, OrderSouthEast = { 3, 0, 2, 1 };
        /// <summary>兩個魔法陣各連哪一顆石頭：回傳的第一個連西南那顆，第二個連另一顆。</summary>
        internal static int[] ChainMagnets(IEnumerable<int> magnets, int round)
            => magnets.OrderBy(magnet => Array.IndexOf(round == 1 ? OrderSouthEast : OrderNorthEast, magnet)).ToArray();

        /// <summary>接線時離首領多遠。影片 1059～1068 秒 MT 在西北 8 公尺、ST 在南邊 5.6 公尺，都貼著目標圈〔攻略〕MMW。</summary>
        internal const float InterceptDistance = 8.2f;
        /// <summary>線離首領比這個遠時，要先到石頭旁邊接線，再把線帶回首領旁邊。</summary>
        internal const float InterceptFar = 9.5f;

        /// <summary>坦克接奪命鏈的位置：在魔法陣與石頭之間貼近首領的一點；那裡危險時沿線找最近的安全點，都不安全就取最安全的。</summary>
        internal static Vector2 Intercept(Vector2 magnet, Vector2 stone, Func<Vector2, float> clearance)
        {
            var direction = Vector2.Normalize(magnet - stone);
            var length = Vector2.Distance(magnet, stone);
            var best = stone + direction * 3;
            float score = float.MinValue, off = float.MaxValue;
            for (var along = length - 5; along >= 3; along -= 0.25f)
            {
                var spot = stone + direction * along;
                if (Math.Abs(spot.X - 100) > 18.8f || Math.Abs(spot.Y - 100) > 18.8f)
                    continue;
                var value = Math.Min(clearance(spot), 0.5f);
                // 從魔法陣往首領找，第一個進到範圍內的點：別人不會站在坦克與魔法陣之間把線搶走。
                var apart = Math.Max(0, Vector2.Distance(spot, Center) - InterceptDistance);
                if (value < score - 0.001f || value < score + 0.001f && apart >= off)
                    continue;
                score = value;
                off = apart;
                best = spot;
            }
            return best;
        }

        /// <summary>
        /// 線不經過首領旁邊時，接到線之後回來等判定的位置：貼著目標圈、朝魔法陣那一側；那裡危險就往兩旁找最近的安全點。
        /// 影片 1036～1037 秒 MT 在西南石頭旁接線後衝回首領旁〔攻略〕MMW；三場紀錄判定時坦克離場中 5.8～11 公尺，都在魔法陣那一側〔FF Logs〕。
        /// </summary>
        internal static Vector2 HoldNearBoss(Vector2 magnet, Func<Vector2, float> clearance)
        {
            var toward = Vector2.Normalize(magnet - Center);
            var best = Center + toward * InterceptDistance;
            var score = float.MinValue;
            for (var step = 0; step <= 9; step++)
                foreach (var side in new[] { 1, -1 })
                {
                    var turn = side * step * Math.PI / 18;
                    var spot = Center + new Vector2((float)(toward.X * Math.Cos(turn) - toward.Y * Math.Sin(turn)),
                        (float)(toward.X * Math.Sin(turn) + toward.Y * Math.Cos(turn))) * InterceptDistance;
                    var value = Math.Min(clearance(spot), 0.5f);
                    if (value <= score + 0.001f)
                        continue;
                    score = value;
                    best = spot;
                }
            return best;
        }

        // ── 分割場地 ──
        internal const float TowerRadius = 4, TowerKnockback = 23, FlatlinerKnockback = 15, LineHalfWidth = 5, BreathHalfWidth = 3, SafeTether = 48;
        internal static bool OnPlatform(Vector2 position, bool west, float margin = 0)
            => Math.Abs(position.X - (west ? 84 : 116)) <= 10 - margin && Math.Abs(position.Y - 100) <= 20 - margin;
        internal static Vector2 Tower(bool west, bool north) => new Vector2(west ? 84 : 116, north ? 89 : 111);
        /// <summary>塔裡的站位：往對岸飛就靠場地內側，留在原平台就靠場中的南北側〔攻略〕MMW。
        /// 沒有連線的人踩塔內靠場中的菱形花紋（toBoss），直接落進對岸首領的目標圈；位置由影片 1176 秒的圖量出。</summary>
        internal static Vector2 TowerStand(bool west, bool north, bool fly, bool toBoss = false)
            => Tower(west, north) + (!fly ? new Vector2(0, north ? 1.6f : -1.6f)
                : toBoss ? new Vector2(west ? 2.9f : -2.9f, north ? 1.3f : -1.3f) : new Vector2(west ? 1.7f : -1.7f, 0));
        internal static Vector2 TowerLanding(Vector2 stand, bool west, bool north) => stand + Vector2.Normalize(stand - Tower(west, north)) * TowerKnockback;

        /// <summary>連線來源：前兩個在西側，後兩個在東側〔cactbot〕〔FF Logs〕。</summary>
        internal static Vector2[] Sources(bool outerWest)
        {
            float outer = 15, inner = 5, west = outerWest ? outer : inner, east = outerWest ? inner : outer;
            return new[] { new Vector2(69, 100 - west), new Vector2(69, 100 + west), new Vector2(131, 100 - east), new Vector2(131, 100 + east) };
        }

        /// <summary>等點名的位置：沒連線的人靠內側，要是離首領最近的四人。</summary>
        internal static Vector2 Gather(bool west, bool north, bool tethered)
            => new Vector2(100 + (tethered ? 12.2f : 7.7f) * (west ? -1 : 1), north ? 97.8f : 102.4f);
        /// <summary>三圈隕石的引導位置，沿平台長邊往南北兩端走；第三圈不要壓到場邊〔攻略〕。</summary>
        internal static Vector2 Trail(bool west, bool north, int round)
            => new Vector2(west ? 92 : 108, 100 + (north ? -1 : 1) * new[] { 0.7f, 7.35f, 14 }[round]);
        /// <summary>直線危險的那一半：rainWest 是兩塊平台的西半。</summary>
        internal static bool InRain(Vector2 position, bool rainWest)
            => new[] { rainWest ? 79 : 89, rainWest ? 111 : 121 }.Any(x => Math.Abs(position.X - x) <= 5);
        internal static Vector2 Final(bool west, bool north, bool tethered, bool rainWest)
            => new Vector2(west ? rainWest ? 85.2f : 82.6f : rainWest ? 117.4f : 114.8f, 100 + (north ? -1 : 1) * (tethered ? 19.2f : 12));

        internal static Vector2 Massive(bool west) => new Vector2(west ? 91.5f : 108.5f, 100);
        /// <summary>登天碎地在剩下的平台打出的 40×40 矩形〔FF Logs〕：從場中朝這個方向。</summary>
        internal static double AvalancheHeading(bool eastLeft, bool safeNorth) => (eastLeft ? safeNorth ? 60 : 120 : safeNorth ? 300 : 240) * Math.PI / 180;
        internal static bool InAvalanche(Vector2 position, bool eastLeft, bool safeNorth)
        {
            var forward = WeaponData.Direction(AvalancheHeading(eastLeft, safeNorth));
            var offset = position - Center;
            var along = Vector2.Dot(offset, forward);
            return along >= 0 && along <= 40 && Math.Abs(offset.X * forward.Y - offset.Y * forward.X) <= 20;
        }
        internal static Vector2 AvalancheSafe(bool eastLeft, bool safeNorth) => new Vector2(eastLeft ? 121 : 79, safeNorth ? 83 : 117);

        // ── 隕石狂奔 ──
        internal const float MammothDanger = 20, AtomicRadius = 5, ImpactRadius = 4;
        /// <summary>點名前遠程與補師在西側排成一列：H1、D3、D4、H2 由北到南〔攻略〕MMW。</summary>
        internal static Vector2 StampedeWait(int slot)
        {
            switch (slot)
            {
                case 2: return new Vector2(91.3f, 91.6f);
                case 6: return new Vector2(91.3f, 96.9f);
                case 7: return new Vector2(91.3f, 103.3f);
                case 3: return new Vector2(91.3f, 108.8f);
                default: return Center;
            }
        }
        // 北側那個人放的六個火圈，遮天隕石在東北時從西北開始。南側是點對稱。
        private static readonly Vector2[] Fires =
        {
            new Vector2(88.8f, 81.6f), new Vector2(95.8f, 81.4f), new Vector2(102.6f, 81.4f), new Vector2(109.4f, 81.4f),
            new Vector2(105.9f, 87), new Vector2(98.6f, 87.2f)
        };
        internal static Vector2 Fire(bool north, bool mammothNorthEast, int index)
        {
            var spot = Fires[index];
            if (!mammothNorthEast)
                spot.X = 200 - spot.X;
            return north ? spot : new Vector2(200 - spot.X, 200 - spot.Y);
        }
        /// <summary>放完最後一個火圈後站的位置：在首領旁邊，火圈與四座塔都碰不到〔自訂〕。</summary>
        internal static Vector2 AfterFires(bool north) => new Vector2(100, north ? 95 : 105);
        /// <summary>
        /// 其他六人順時針繞首領放六圈，最後停在第七個位置〔BossMod〕。第一圈放在場中偏南 0.6 公尺〔自訂〕：
        /// 第二圈走到第三圈的路上第一圈才爆炸，放在正中央只離 6.35 公尺，加上每人站位的誤差會被打到（2026-12-30 遊戲內整場發生過）。
        /// </summary>
        internal static readonly Vector2[] Laps =
        {
            new Vector2(100, 100.6f), new Vector2(100, 92.6f), new Vector2(107.2f, 96.9f), new Vector2(106.6f, 103.8f),
            new Vector2(100, 107.2f), new Vector2(93.5f, 103.8f), new Vector2(92.5f, 97)
        };
        /// <summary>四座塔：東北、東南、西南、西北〔FF Logs〕。</summary>
        internal static readonly Vector2[] Towers = { new Vector2(107.8f, 92.2f), new Vector2(107.8f, 107.8f), new Vector2(92.2f, 107.8f), new Vector2(92.2f, 92.2f) };

        /// <summary>
        /// 每座塔由誰踩。順時針數：單人塔 MT、ST；雙人塔 D1 配順位高的、D2 配順位低的遠程，順位 H1、D3、D4、H2〔攻略〕MMW。
        /// </summary>
        /// <remarks>被點火圈的人不踩。近戰被點或有人陣亡時，雙人塔由剩下的人遞補；單人塔只有坦克能踩，沒有坦克就空著〔推論〕。</remarks>
        internal static int[][] TowerSlots(bool[] single, int[] marked, Func<int, bool> alive = null)
        {
            int[] Free(params int[] slots) => slots.Where(slot => !marked.Contains(slot) && (alive == null || alive(slot))).ToArray();
            var tanks = new Queue<int>(Free(0, 1));
            var alone = single.Select(one => one && tanks.Count > 0 ? new[] { tanks.Dequeue() } : new int[0]).ToArray();
            var melee = new Queue<int>(Free(4, 5));
            var ranged = new Queue<int>(Free(2, 6, 7, 3).Concat(tanks));
            var pairs = single.Select(_ => new List<int>()).ToArray();
            foreach (var second in new[] { false, true })
                for (var tower = 0; tower < single.Length; tower++)
                {
                    if (single[tower])
                        continue;
                    var from = !second && melee.Count > 0 ? melee : ranged.Count > 0 ? ranged : melee;
                    if (from.Count > 0)
                        pairs[tower].Add(from.Dequeue());
                }
            return single.Select((one, tower) => one ? alone[tower] : pairs[tower].ToArray()).ToArray();
        }
        /// <summary>塔裡的站位：坦克與遠程站塔的中心，近戰站靠首領那一側，連線就會連到坦克與遠程〔攻略〕MMW。</summary>
        internal static Vector2 TowerSpot(int tower, bool melee) => Center + Vector2.Normalize(Towers[tower] - Center) * (melee ? 8.3f : 11);

        /// <summary>以自己的魔法陣為 12 點，往右下角拉〔攻略〕MMW。</summary>
        internal static readonly Vector2[] StretchCorners = { new Vector2(118, 118), new Vector2(82, 118), new Vector2(82, 82), new Vector2(118, 82) };
        /// <summary>去角落與回來時經過的點，避開南北兩邊的火圈。</summary>
        internal static Vector2 StretchVia(Vector2 corner) => new Vector2(corner.X, 100 + Math.Sign(corner.Y - 100) * 7);

        /// <summary>沒連線的四人在首領腳下：依序 D1 西、D2 東、北側放火的人、南側放火的人。</summary>
        internal static readonly Vector2[] Inner = { new Vector2(96.6f, 100), new Vector2(103.6f, 100), new Vector2(100.1f, 96.4f), new Vector2(100.1f, 103.4f) };
        /// <summary>四向：場中四人留在原位各引導一條，拉完線的四人各去一個方向，站在他們後面〔攻略〕MMW。哪個角落去哪個方向〔自訂〕：順時針最近的那個。</summary>
        internal static Vector2 FourWayOuter(Vector2 corner)
            => corner.Y < 100 ? corner.X < 100 ? new Vector2(100, 93.4f) : new Vector2(107.2f, 100) : corner.X < 100 ? new Vector2(92.8f, 100) : new Vector2(100, 106.6f);
        /// <summary>二向：放過火的兩人在內圈的南北站最前面，D1 站北側、D2 站南側的目標圈外環〔攻略〕MMW。</summary>
        internal static readonly Vector2[] TwoWayInner = { new Vector2(100, 95), new Vector2(100, 105), new Vector2(100, 96.6f), new Vector2(100, 103.4f) };
        /// <summary>拉完線的人回到同一側的南北，站在 D1、D2 後面；離首領多遠〔自訂〕，再外面就是火圈。</summary>
        internal static Vector2 TwoWayOuter(Vector2 corner) => new Vector2(corner.X < 100 ? 99.4f : 100.6f, corner.Y < 100 ? 93.4f : 106.6f);
    }
}
