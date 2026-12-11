using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Data
{
    /// <summary>群體恐慌的一座塔。</summary>
    internal struct PanicTower
    {
        internal Vector2 Position;
        /// <summary>要同時站進幾個人才會踩掉。</summary>
        internal int Required;
        /// <summary>塔的場地效果槽位。</summary>
        internal uint MapSlot;
    }

    /// <summary>模擬隊友踩一座塔的安排。</summary>
    internal struct PanicLeg
    {
        /// <summary>要踩的塔（MassPanicData.Towers 的索引）。</summary>
        internal int Tower;
        /// <summary>出發前先待著的位置；沒有時留在原地。</summary>
        internal Vector2? Hold;
        /// <summary>最早什麼時候可以離開 Hold 往塔走。</summary>
        internal double DepartAt;
        /// <summary>塔外面等待的位置（身上還有魔法受傷加重時不能進塔）。</summary>
        internal Vector2 Wait;
        /// <summary>最早什麼時候可以進塔。</summary>
        internal double EnterAt;
    }

    /// <summary>
    /// 極 永恆黑暗殲滅戰「群體恐慌」（十座塔）的資料與踩塔安排（繁中服分支新增）。時間單位為秒，以群體恐慌開始讀條為零點。
    /// <para>來源代號：〔記錄檔〕使用者提供的 ACT 記錄檔（2026-12-10）；〔遊戲資料〕繁中服客戶端的技能表；〔攻略〕xivstrat.cn 的解法三（正攻）；
    /// 〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊友站位而定的數值。</para>
    /// </summary>
    internal static class MassPanicData
    {
        // ── 時間 ──〔記錄檔〕
        internal const float CastShown = 3.7f;
        internal const double CastEffectAt = 3.98;
        /// <summary>十座塔出現。</summary>
        internal const double TowersAppearAt = 5.10;
        /// <summary>塔開始計算裡面的人數（兩場分別是 6.11 與 6.39，取中間）。</summary>
        internal const double TowersActiveAt = 6.2;
        /// <summary>時限：還沒踩掉的塔在這時消失，約 2.2 秒後爆炸全滅。〔記錄檔〕最後一場沒踩完的那次。</summary>
        internal const double Deadline = 28.07;
        internal const double BurstAt = 30.26;
        /// <summary>塔踩掉後場地效果消失的延遲。</summary>
        internal const double RemoveDelay = 0.45;
        /// <summary>這一段裡死亡警告與青藍衝擊開始讀條的時間。</summary>
        internal const double MementoCastAt = 6.13;
        internal const double ShockwaveCastAt = 15.78;

        /// <summary>辣尾（場中直條）結算。</summary>
        internal const double TailAt = MementoCastAt + MementoMoriData.TailAt;
        /// <summary>五條橫向直線結算。</summary>
        internal const double LinesAt = MementoCastAt + MementoMoriData.LinesAt;
        /// <summary>場中紫色區域存在的時間。</summary>
        internal const double ZoneFrom = MementoCastAt + MementoMoriData.ZoneAppearsAt;
        internal const double ZoneTo = MementoCastAt + MementoMoriData.ZoneEndsAt;
        /// <summary>青藍衝擊的兩段扇形（第一段打西北角的坦克，第二段打東北角的坦克）。</summary>
        internal const double FirstConeAt = ShockwaveCastAt + BlueShockwaveData.FirstHitAt;
        internal const double SecondConeAt = ShockwaveCastAt + BlueShockwaveData.SecondHitAt;

        // ── 塔 ──
        /// <summary>塔的半徑。〔遊戲資料〕恐慌之痕 AF13：EffectRange 3。</summary>
        internal const float TowerRadius = 3;
        /// <summary>踩塔後附加的魔法受傷加重秒數。〔記錄檔〕身上有這個狀態時再踩塔會陣亡〔攻略〕。</summary>
        internal const float DebuffDuration = 4;

        /// <summary>
        /// 十座塔，依場地效果槽位 0x1A 到 0x23 的順序（由北到南、同一排先西後東）。
        /// 〔記錄檔〕位置來自塔的實體，槽位與人數由每次踩塔時的場地效果與被打到的人對照而得；〔攻略〕中間兩座四人、兩側由北到南 3-2-2-3。
        /// </summary>
        internal static readonly PanicTower[] Towers =
        {
            new PanicTower { Position = new Vector2(91, 88), Required = 3, MapSlot = 0x1A },
            new PanicTower { Position = new Vector2(109, 88), Required = 3, MapSlot = 0x1B },
            new PanicTower { Position = new Vector2(100, 94), Required = 4, MapSlot = 0x1C },
            new PanicTower { Position = new Vector2(85, 97), Required = 2, MapSlot = 0x1D },
            new PanicTower { Position = new Vector2(115, 97), Required = 2, MapSlot = 0x1E },
            new PanicTower { Position = new Vector2(85, 103), Required = 2, MapSlot = 0x1F },
            new PanicTower { Position = new Vector2(115, 103), Required = 2, MapSlot = 0x20 },
            new PanicTower { Position = new Vector2(100, 106), Required = 4, MapSlot = 0x21 },
            new PanicTower { Position = new Vector2(91, 112), Required = 3, MapSlot = 0x22 },
            new PanicTower { Position = new Vector2(109, 112), Required = 3, MapSlot = 0x23 }
        };
        internal const int NorthWest = 0, NorthEast = 1, MiddleNorth = 2, WestUpper = 3, EastUpper = 4,
            WestLower = 5, EastLower = 6, MiddleSouth = 7, SouthWest = 8, SouthEast = 9;

        /// <summary>塔出現、消失時的場地效果數值。</summary>
        internal const ushort AppearValue = 0x0002;
        internal const ushort RemoveValue = 0x0008;

        /// <summary>
        /// 塔裡有 count 個人時的場地效果數值。〔記錄檔〕0 人 0x0002、1 人 0x0020、2 人 0x0080、3 人 0x0200、4 人 0x0800，人離開時會往回變。
        /// </summary>
        internal static ushort CountValue(int count)
        {
            switch (Math.Max(0, Math.Min(4, count)))
            {
                case 0: return AppearValue;
                case 1: return 0x0020;
                case 2: return 0x0080;
                case 3: return 0x0200;
                default: return 0x0800;
            }
        }

        internal static bool InTower(int tower, Vector2 position) => Vector2.Distance(Towers[tower].Position, position) <= TowerRadius;

        // ── 踩塔安排 ──〔記錄檔〕打完的那一場實際的踩法，和〔攻略〕解法三相同：
        //   第一輪（四人塔）：MT、ST、D1、D2 踩北邊那座，H1、H2、D3、D4 踩南邊那座。
        //   第二輪（兩人塔）：MT＋H1 西下、D3＋D4 西上、D1＋D2 東上、ST＋H2 東下。
        //   第三輪（三人塔）：H1、D3、D4 西南；D1、D2、H2 東北。同時 MT 在西北角吃青藍衝擊第一段。
        //   第四輪（三人塔）：H1、D3、D4 東南；D1、D2、H2 西北。同時 ST 在東北角吃第二段。
        /// <summary>隊友在塔外等待與進塔時的取點半徑。</summary>
        internal const float SpotRadius = 0.3f;

        /// <summary>
        /// 站在塔裡的位置，每個小隊位置錯開。西南與東南那兩座往場地中線偏一點：
        /// 青藍衝擊的扇形（推論為 90 度）會掃到這兩座塔靠外側的部分。
        /// </summary>
        internal static Vector2 TowerSpot(int tower, int slot)
        {
            var center = Towers[tower].Position;
            if (tower == SouthWest)
                center = new Vector2(92.4f, 112);
            else if (tower == SouthEast)
                center = new Vector2(107.6f, 112);
            var angle = slot * Math.PI / 4;
            return center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
        }

        private static readonly int[] WestSide = { 0, 2, 6, 7 };
        private static readonly int[] EastSide = { 1, 3, 4, 5 };
        internal static bool OnWestSide(int slot) => Array.IndexOf(WestSide, slot) >= 0;

        /// <summary>
        /// 自己那一側有四條直線時，躲在唯一沒有直線的那一排裡的位置。〔自訂〕
        /// </summary>
        internal static Vector2 BandPosition(int slot, int oddRow)
        {
            var west = OnWestSide(slot);
            var index = Array.IndexOf(west ? WestSide : EastSide, slot);
            var x = west ? 91.8f - index * 1.8f : 108.2f + index * 1.8f;
            return new Vector2(x, MementoMoriData.RowY[oddRow] + (index % 2 == 0 ? -0.9f : 0.9f));
        }

        /// <summary>直線結算後才能離開躲避的位置。</summary>
        internal const double LinesDoneAt = LinesAt + 0.1;
        /// <summary>紫色區域消失後才能橫越場地中間。</summary>
        internal const double ZoneGoneAt = ZoneTo + 0.15;
        /// <summary>青藍衝擊第一段（打向西北角）結算後才能靠近西北的塔。</summary>
        internal const double FirstConeDoneAt = FirstConeAt + 0.1;

        /// <summary>
        /// 某個小隊位置的踩塔安排。eastFourLines 為死亡警告哪一側有四條直線（沒有死亡警告時為 null），oddRow 為反向觸手在第幾排。
        /// </summary>
        internal static PanicLeg[] Legs(int slot, bool? eastFourLines, int oddRow)
        {
            // 自己那一側有四條直線時，第二輪踩完先躲進沒有直線的那一排，直線結算後再走。
            var mustHide = eastFourLines.HasValue && eastFourLines.Value != OnWestSide(slot);
            Vector2? band = mustHide ? BandPosition(slot, oddRow) : (Vector2?)null;
            var afterLines = mustHide ? LinesDoneAt : 0;

            PanicLeg First(int tower) => new PanicLeg { Tower = tower, Wait = TowerSpot(tower, slot) };
            PanicLeg Second(int tower, float x, float y) => new PanicLeg { Tower = tower, Wait = new Vector2(x, y), EnterAt = TailAt - 0.4 };
            PanicLeg Third(int tower, float x, float y)
                => new PanicLeg { Tower = tower, Hold = band, DepartAt = afterLines, Wait = new Vector2(x, y), EnterAt = LinesDoneAt };
            // 第四輪要橫越場地中間：西邊那組等紫色區域消失，東邊那組還要等青藍衝擊第一段結算。
            PanicLeg Fourth(int tower, int from, double departAt, float x, float y)
                => new PanicLeg { Tower = tower, Hold = TowerSpot(from, slot), DepartAt = departAt, Wait = new Vector2(x, y), EnterAt = departAt + 1 };

            switch (slot)
            {
                case 0: return new[] { First(MiddleNorth), Second(WestLower, 89.5f, 104.6f) };
                case 1: return new[] { First(MiddleNorth), Second(EastLower, 110.5f, 104.6f) };
                case 2:
                    return new[]
                    {
                        First(MiddleSouth), Second(WestLower, 89.5f, 101.5f), Third(SouthWest, 86.6f, 113.3f),
                        Fourth(SouthEast, SouthWest, ZoneGoneAt, 104.6f, 112.8f)
                    };
                case 6:
                    return new[]
                    {
                        First(MiddleSouth), Second(WestUpper, 89.5f, 95.6f), Third(SouthWest, 87.0f, 110.7f),
                        Fourth(SouthEast, SouthWest, ZoneGoneAt, 104.8f, 110.9f)
                    };
                case 7:
                    return new[]
                    {
                        First(MiddleSouth), Second(WestUpper, 89.3f, 98.5f), Third(SouthWest, 86.0f, 111.9f),
                        Fourth(SouthEast, SouthWest, ZoneGoneAt, 104.4f, 114.0f)
                    };
                case 4:
                    return new[]
                    {
                        First(MiddleNorth), Second(EastUpper, 110.5f, 95.6f), Third(NorthEast, 113.4f, 86.6f),
                        Fourth(NorthWest, NorthEast, FirstConeDoneAt, 95.4f, 88.6f)
                    };
                case 5:
                    return new[]
                    {
                        First(MiddleNorth), Second(EastUpper, 110.7f, 98.5f), Third(NorthEast, 113.7f, 88.5f),
                        Fourth(NorthWest, NorthEast, FirstConeDoneAt, 95.2f, 90.4f)
                    };
                case 3:
                    return new[]
                    {
                        First(MiddleSouth), Second(EastLower, 110.5f, 101.5f), Third(NorthEast, 112.9f, 90.2f),
                        Fourth(NorthWest, NorthEast, FirstConeDoneAt, 94.8f, 86.3f)
                    };
                default: throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        /// <summary>
        /// 坦克踩完兩輪後、去角落吃青藍衝擊之前待著的位置：自己那一側有四條直線時躲進沒有直線的那一排，否則站在北邊。〔自訂〕
        /// </summary>
        internal static Vector2 TankRest(int slot, bool? eastFourLines, int oddRow)
        {
            var mustHide = eastFourLines.HasValue && eastFourLines.Value != OnWestSide(slot);
            if (mustHide)
                return BandPosition(slot, oddRow);
            return slot == 0 ? new Vector2(85.5f, 88.5f) : new Vector2(115.8f, 88.2f);
        }

        /// <summary>從首領位置看某個位置的方位角（度）：正南為 0，往東為正。</summary>
        internal static double BearingFromBoss(Vector2 position)
            => Math.Atan2(position.X - BlueShockwaveData.BossPosition.X, position.Y - BlueShockwaveData.BossPosition.Y) * 180 / Math.PI;

        /// <summary>位置是否在打向某個坦克站位的扇形裡。</summary>
        internal static bool InCone(Vector2 tankSpot, Vector2 position)
        {
            var difference = Math.Abs(BearingFromBoss(position) - BearingFromBoss(tankSpot));
            return difference <= BlueShockwaveData.ConeAngle / 2;
        }
    }
}
