using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P4（完美亞歷山大）的時間、站位與點名規則（繁中服分支新增，2026-12-16）。只做計算，不碰遊戲，單元測試直接連結這個檔案。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔的第 6 次開怪（打到 P4 時間切的完整一場）。
    /// 時間一律以 P4 的零點（P4 音樂 2D6，記錄檔 581.68，見 TeaSchedule.P4）為 0 秒。
    /// 座標：x 往東、y 往南，場地中心 (100, 100)。「方位角」是從北順時針量的角度（北 0°、東 90°、南 180°、西 270°）。
    /// 小隊位置的編號同 Role8：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
    /// </summary>
    internal static class TeaP4Data
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        internal const uint PerfectBaseId = 11349;
        /// <summary>轉場演出的「完成體」，和本體同一個模型（m0598）。</summary>
        internal const uint MergedBaseId = 11423;

        // 客戶端載入模型時會清掉隱藏旗標。保留平面停放點供隱藏巡檢辨識，本體、四個分身與完成體先置於地下。
        internal static Vector3 ActorPosition(uint baseId, Vector2 position, Vector2 parking)
            => new Vector3(position, (baseId == PerfectBaseId || baseId == MergedBaseId) && position == parking ? -600f : 0f);
        internal const int MT = 0, ST = 1, H1 = 2, H2 = 3, D1 = 4, D2 = 5, D3 = 6, D4 = 7;
        internal const int PartySize = 8;

        // ── 共用的幾何 ──

        /// <summary>以場地中心為原點、方位角 bearing 度、距離 radius 的位置。</summary>
        internal static Vector2 Compass(double bearing, double radius)
        {
            var radians = bearing * Math.PI / 180;
            return Center + new Vector2((float)(radius * Math.Sin(radians)), (float)(-radius * Math.Cos(radians)));
        }

        /// <summary>位置相對場地中心的方位角（0～360 度）。</summary>
        internal static double BearingOf(Vector2 position)
        {
            var offset = position - Center;
            var degrees = Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI;
            return degrees < 0 ? degrees + 360 : degrees;
        }

        /// <summary>繞場地中心順時針（北→東→南）轉 degrees 度。</summary>
        internal static Vector2 Rotate(Vector2 position, double degrees)
        {
            var radians = degrees * Math.PI / 180;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            var offset = position - Center;
            return Center + new Vector2((float)(offset.X * cos - offset.Y * sin), (float)(offset.X * sin + offset.Y * cos));
        }

        /// <summary>ACT 的面向：從 from 看向 to（0 朝南、π/2 朝東）。</summary>
        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);

        /// <summary>隨機排列：回傳 0～count-1 的一個排列（Fisher–Yates）。</summary>
        internal static int[] Shuffle(Random random, int count)
        {
            var result = Enumerable.Range(0, count).ToArray();
            for (var i = count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = result[i];
                result[i] = result[j];
                result[j] = swap;
            }
            return result;
        }

        // ── 轉場與開場 ──

        // 臺詞〔記錄檔〕267 行：24013 至尊亞歷山大 6.00、24014 殘暴正義號 14.59、24015 巡航驅逐者 33.59、24016 完美亞歷山大 48.14。
        internal const double LineAlexanderPrimeAt = 6.00, LineBruteJusticeAt = 14.59, LineCruiseChaserAt = 33.59, LineMergedAt = 48.14;
        /// <summary>〔記錄檔〕場地效果：2.00 槽位 3、46.72 槽位 4（播放 2、保存 1）。</summary>
        internal const double ArenaEffect3At = 2.00, ArenaEffect4At = 46.72;
        /// <summary>〔記錄檔〕副本控制器 80000009（完美亞歷山大出現）50.68；可選中 51.70。</summary>
        internal const double BossAppearsAt = 50.68, TargetableAt = 51.70;
        /// <summary>〔記錄檔〕P3 結尾的神聖審判給全員 57 秒的擊倒（575.80～575.98 起），P4 的 51.4 秒左右解除。單獨練習時從 0 秒補上。</summary>
        internal const double KnockdownEndsAt = 51.39;

        /// <summary>〔記錄檔〕完美亞歷山大的普攻（4A8B）時間；打的是當時的一仇。沒有判定，只有演出。</summary>
        internal static readonly double[] AutoAttackAt =
        {
            56.75, 59.78, 66.84, 86.13, 89.17, 95.24, 101.32, 104.36, 107.40, 178.37, 181.41,
            259.98, 275.30, 278.34, 286.47, 289.51, 292.55, 300.58, 317.96, 320.99, 324.03, 327.06,
            334.16, 337.20, 340.23, 348.27, 351.31,
        };

        /// <summary>
        /// 可選中之後到終審判決之前的站位〔記錄檔〕640（P4 58.3 秒）：MT 在北邊拉住首領、ST 在西邊，其他人在南邊排成一列。
        /// </summary>
        internal static readonly Vector2[] OpeningSpots =
        {
            new Vector2(100.1f, 93.5f), new Vector2(92.9f, 99.2f), new Vector2(100.2f, 103.6f), new Vector2(99.8f, 108.3f),
            new Vector2(100.1f, 101.5f), new Vector2(100.0f, 110.8f), new Vector2(99.8f, 107.2f), new Vector2(99.8f, 110.1f),
        };

        /// <summary>
        /// 平常輸出的站位：坦克在首領北邊（〔記錄檔〕加重誅罰時兩位坦克在 (99～100.4, 88.9～90.2)），其他人在南邊
        /// （〔記錄檔〕(100, 108～111)，這裡左右稍微分開〔自訂〕）。
        /// </summary>
        internal static readonly Vector2[] UptimeSpots =
        {
            new Vector2(100.0f, 90.5f), new Vector2(100.8f, 90.0f), new Vector2(98.8f, 109.0f), new Vector2(101.2f, 109.0f),
            new Vector2(98.2f, 110.4f), new Vector2(101.8f, 110.4f), new Vector2(99.4f, 111.2f), new Vector2(100.6f, 111.2f),
        };

        // 停點和 UpdateBossFollow 一致。保留 1 米給站位散布與電網。
        private static float PullDistance(float hitbox) => Math.Min(19f, Math.Max(0f, hitbox) + 2.5f);

        // 一仇走過場心到對側，首領追到停距時正好回場心。中心附近維持朝北，避免小誤差反覆翻向。
        internal static Vector2 PerfectPullSpot(Vector2 boss, float hitbox)
        {
            var inward = Center - boss;
            var direction = inward.LengthSquared() > 1f ? Vector2.Normalize(inward) : -Vector2.UnitY;
            return Center + direction * PullDistance(hitbox);
        }

        private static Vector2 InsidePullArea(Vector2 point)
        {
            var offset = point - Center;
            return offset.LengthSquared() > 19f * 19f ? Center + Vector2.Normalize(offset) * 19f : point;
        }

        // 交接以首領當前的目標圈為準。輸出期的回中拉點在圈外，不能拿來換坦。
        internal static Vector2 PunishmentLead(Vector2 boss, float hitbox)
            => InsidePullArea(boss - Vector2.UnitY * hitbox);

        internal static Vector2 PunishmentPartner(Vector2 boss, Vector2 tank, float hitbox, bool separate)
        {
            var offset = tank - boss;
            var axis = offset.LengthSquared() < 0.01f ? -Vector2.UnitY : Vector2.Normalize(offset);
            var side = new Vector2(-axis.Y, axis.X);
            // 同一側分攤、退開，避免靠近正北時被微小的位置誤差翻到另一邊。
            if (Vector2.Dot(side, boss - Center) > 1f)
                side = -side;
            if (!separate)
                return InsidePullArea(tank + side * 1.8f);

            // 沿圈選相距約 6.4 米的點，留出誅罰 5 米半徑。即使本人不在圈上也以實際位置複核。
            var radius = Math.Max(0, hitbox);
            var half = Math.Min(1f, 3.2f / Math.Max(radius, 0.1f));
            var cosine = 1 - 2 * half * half;
            var sine = 2 * half * (float)Math.Sqrt(1 - half * half);
            var point = boss + (axis * cosine + side * sine) * radius;
            if (Vector2.Distance(point, Center) <= 19 && Vector2.Distance(point, tank) >= 6)
                return point;

            // 王貼牆或練習者偏離北側時，找仍在場內、離點名者夠遠的圈上位置。
            var best = InsidePullArea(point);
            var score = float.MaxValue;
            for (var i = 0; i < 36; i++)
            {
                var angle = i * Math.PI / 18;
                var candidate = boss + (axis * (float)Math.Cos(angle) + side * (float)Math.Sin(angle)) * radius;
                if (Vector2.Distance(candidate, Center) > 19 || Vector2.Distance(candidate, tank) < 6)
                    continue;
                var distance = Vector2.DistanceSquared(candidate, point);
                if (distance < score)
                {
                    best = candidate;
                    score = distance;
                }
            }
            return best;
        }

        // ── 終審判決 ──

        // 〔記錄檔〕讀條 61.84（3.7 秒，結算 65.82）；判決的狀態 66.58（10 秒）；第一道命令讀條 68.99、判定 73.05；
        // 強制移動 76.53～81.53（5 秒）；第二道命令讀條 80.14、判定 84.20。命令讀條 3.7 秒，讀完 0.09 秒後判定。
        internal const double VerdictCastAt = 61.84, VerdictEffectAt = 65.82, VerdictStatusAt = 66.58;
        internal const double VerdictCommand1CastAt = 68.99, VerdictCommand1At = 73.05;
        internal const double VerdictMarchAt = 76.53;
        internal const double VerdictCommand2CastAt = 80.14, VerdictCommand2At = 84.20;
        /// <summary>命令讀條結束到判定的秒數〔記錄檔〕72.96→73.05、84.11→84.20。</summary>
        internal const double CommandCastSeconds = 3.7, CommandEffectDelay = 3.97;

        /// <summary>終審判決的分工：橘色誘導（接觸保護）、紫色誘導（逃亡監察）、橘色三人（接觸禁止）、紫色三人（逃亡禁止）。</summary>
        internal enum VerdictRole
        {
            OrangeBait,
            PurpleBait,
            Orange,
            Purple,
        }

        /// <summary>隨機分配終審判決（〔記錄檔〕一場只有一個樣本，分配是隨機的〔推論〕）。回傳每個位子的分工。</summary>
        internal static VerdictRole[] VerdictRoles(Random random)
        {
            var pool = new[]
            {
                VerdictRole.OrangeBait, VerdictRole.PurpleBait, VerdictRole.Orange, VerdictRole.Orange, VerdictRole.Orange,
                VerdictRole.Purple, VerdictRole.Purple, VerdictRole.Purple,
            };
            var order = Shuffle(random, PartySize);
            return order.Select(index => pool[index]).ToArray();
        }

        internal static bool IsOrange(VerdictRole role) => role == VerdictRole.OrangeBait || role == VerdictRole.Orange;

        /// <summary>
        /// 〔記錄檔〕站位：橘色誘導到北邊 (100, 86)，模擬時兩個誘導在強制移動期間定身；紫色誘導站南邊；其他六人站在紫色誘導北邊 2 米。
        /// 強制移動時，橘色三人往橘色誘導（北）走、紫色三人背向紫色誘導（也是往北）走，都走 20 米停在場地北半。
        /// </summary>
        internal static readonly Vector2 VerdictOrangeBaitSpot = new Vector2(100, 86);
        internal static readonly Vector2 VerdictPurpleBaitSpot = new Vector2(100, 112.5f);
        internal static readonly Vector2 VerdictCrowdSpot = new Vector2(100, 110.5f);

        internal static Vector2 VerdictSpot(VerdictRole role)
        {
            switch (role)
            {
                case VerdictRole.OrangeBait:
                    return VerdictOrangeBaitSpot;
                case VerdictRole.PurpleBait:
                    return VerdictPurpleBaitSpot;
                default:
                    return VerdictCrowdSpot;
            }
        }

        /// <summary>
        /// 強制移動：5 秒走 20 米〔推論〕（記錄檔裡 5 秒內約走了 20 米），方向在開始時固定〔推論〕。
        /// 實際上是被迫一直往前走、可以轉向；模擬器用一段直線位移近似。
        /// </summary>
        internal const float MarchDistance = 20, MarchSeconds = 5;
        /// <summary>橘色碰到橘色誘導就陣亡的距離〔推論〕：兩個角色的中心距離 1 米以內算碰到。</summary>
        internal const float ContactDistance = 1.0f;
        /// <summary>
        /// 逃亡禁止命令：強制移動期間離紫色誘導（逃亡監察命令）超過這個距離就陣亡〔攻略：灰機「離太遠就即死」，距離沒寫〕。
        /// 〔推論〕FF Logs 15 場通關紀錄裡，紫色的人走完 20 米後離誘導 13～27.5 米，沒有人陣亡（開始時都貼著誘導 1～4 米），
        /// 暫取 30 米（開始時離誘導超過 10 米，走完就會超過）。繁中服分支（2026-12-19，使用者決定依照正式副本處理）。
        /// </summary>
        internal const float EscapeMaxDistance = 30;

        // 誘導定身，隊員沿兩人連線直走。只計入已走過的路段，避免提早判死，
        // 也避免跳幀漏掉接觸、判定位置延遲或取到 β 解除後往場邊跑的位置。
        internal static float MarchDistanceSoFar(double elapsed)
            => MarchDistance * (float)Math.Max(0, Math.Min(1, elapsed / MarchSeconds));

        internal static bool MarchFailed(float initialDistance, bool toward, double elapsed)
        {
            var traveled = MarchDistanceSoFar(elapsed);
            return toward ? initialDistance <= traveled + ContactDistance : initialDistance + traveled > EscapeMaxDistance;
        }

        /// <summary>強制移動的方向（ACT 面向）：toward 為 true 時朝 source 走（橘色），否則背向 source（紫色）。兩者重疊時往北。</summary>
        internal static float MarchHeading(Vector2 position, Vector2 source, bool toward)
        {
            var direction = toward ? source - position : position - source;
            if (direction.LengthSquared() < 1e-4f)
                return (float)Math.PI;
            return (float)Math.Atan2(direction.X, direction.Y);
        }

        internal static Vector2 MarchEnd(Vector2 position, Vector2 source, bool toward)
        {
            var heading = MarchHeading(position, source, toward);
            return position + new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading)) * MarchDistance;
        }

        // ── 制導（個體斷罪／群體斷罪）──

        // 〔記錄檔〕第一次讀條 91.31（2.7 秒，同時點名），結算 96.41；第二次讀條 97.47，結算 102.57。
        internal const double Guidance1CastAt = 91.31, Guidance1At = 96.41, Guidance2CastAt = 97.47, Guidance2At = 102.57;
        internal const double GuidanceCastSeconds = 2.7, GuidanceEffectDelay = 2.99;
        /// <summary>個體斷罪（分散）、群體斷罪（分攤）的半徑〔記錄檔〕技能表 6 米；附加 3.96 秒魔法受傷加重。</summary>
        internal const float GuidanceRadius = 6;

        /// <summary>個體斷罪（分散）每個位子的站位〔記錄檔〕678.09 結算時各人的位置（兩兩相距 7.6 米以上）。</summary>
        internal static readonly Vector2[] GuidanceSpreadSpots =
        {
            new Vector2(99.2f, 92.2f), new Vector2(90.2f, 96.0f), new Vector2(106.5f, 94.6f), new Vector2(101.3f, 102.3f),
            new Vector2(95.5f, 109.4f), new Vector2(105.9f, 111.9f), new Vector2(83.6f, 105.0f), new Vector2(113.3f, 106.3f),
        };

        /// <summary>群體斷罪（兩組分攤）：坦克與治療在北、DPS 在南〔記錄檔〕684.25 結算時兩組的位置。</summary>
        internal static readonly Vector2 GuidanceNorthStack = new Vector2(100.7f, 93.5f);
        internal static readonly Vector2 GuidanceSouthStack = new Vector2(100.3f, 108.0f);

        /// <summary>
        /// 兩組分攤的分組：預設坦克與治療（MT、ST、H1、H2）北、DPS 南。兩個點名都在同一組時，編號較大的那位點名者
        /// 和他的搭檔（MT↔D1、ST↔D2、H1↔D3、H2↔D4）交換〔推論〕（記錄檔那一場點名 ST、D4，不用換）。回傳每個位子是否站北邊。
        /// </summary>
        internal static bool[] GuidanceStackNorth(int first, int second)
        {
            var north = Enumerable.Range(0, PartySize).Select(slot => slot < 4).ToArray();
            if (north[first] == north[second])
            {
                var mover = Math.Max(first, second);
                var partner = mover ^ 4;
                north[mover] = !north[mover];
                north[partner] = !north[partner];
            }
            return north;
        }

        // ── 未來的分身（未來觀測α／β）──

        /// <summary>分身出現的四個位置，由西往東排列。</summary>
        internal enum CloneSpot
        {
            WestNorthWest,
            NorthNorthWest,
            NorthNorthEast,
            EastNorthEast,
        }

        /// <summary>〔記錄檔〕分身在離中心 23.5 米、面向中心：西北偏西 (78.29, 91.01)、北偏西 (91.01, 78.29)、北偏東 (108.99, 78.29)、東北偏東 (121.71, 91.01)。</summary>
        internal const double CloneRadius = 23.5;

        internal static double CloneBearing(CloneSpot spot)
        {
            switch (spot)
            {
                case CloneSpot.WestNorthWest:
                    return 292.5;
                case CloneSpot.NorthNorthWest:
                    return 337.5;
                case CloneSpot.NorthNorthEast:
                    return 22.5;
                default:
                    return 67.5;
            }
        }

        internal static Vector2 ClonePosition(CloneSpot spot) => Compass(CloneBearing(spot), CloneRadius);
        internal static float CloneHeading(CloneSpot spot) => HeadingTo(ClonePosition(spot), Center);

        internal static string CloneName(CloneSpot spot)
        {
            switch (spot)
            {
                case CloneSpot.WestNorthWest:
                    return "西北偏西";
                case CloneSpot.NorthNorthWest:
                    return "北偏西";
                case CloneSpot.NorthNorthEast:
                    return "北偏東";
                default:
                    return "東北偏東";
            }
        }

        /// <summary>〔記錄檔〕四個分身（實體 B74～B77）在α的位置：東北偏東、北偏東、北偏西、西北偏西。</summary>
        internal static readonly CloneSpot[] AlphaClones = { CloneSpot.EastNorthEast, CloneSpot.NorthNorthEast, CloneSpot.NorthNorthWest, CloneSpot.WestNorthWest };
        /// <summary>〔記錄檔〕四個分身（實體 B74～B77）在β的位置：北偏東、東北偏東、北偏西、西北偏西。</summary>
        internal static readonly CloneSpot[] BetaClones = { CloneSpot.NorthNorthEast, CloneSpot.EastNorthEast, CloneSpot.NorthNorthWest, CloneSpot.WestNorthWest };

        internal static int CloneIndex(CloneSpot[] layout, CloneSpot spot) => Array.IndexOf(layout, spot);

        /// <summary>〔記錄檔〕分身出現（播放 1E43）與消失（1E39）的動作編號。首領離場、回場也用同一組。</summary>
        internal const uint AppearTimeline = 0x1E43, DisappearTimeline = 0x1E39;

        // ── 未來觀測α ──

        // 〔記錄檔〕4895 107.71；臺詞 24017 110.44；未來觀測α讀條 110.53（4.7 秒，結算 115.49，首領轉向南）；
        // 場地效果與連線 116.61～116.65；分身出現 116.69；未來確定α讀條 118.66（21.7 秒，結算 140.64）。
        internal const double Alpha4895At = 107.71, LineFutureAt = 110.44, AlphaCastAt = 110.53, AlphaEffectAt = 115.49;
        internal const double AlphaVisionAt = 116.61, AlphaTetherAt = 116.65, AlphaClonesAt = 116.69;
        internal const double AlphaConfirmCastAt = 118.66, AlphaConfirmSeconds = 21.7, AlphaConfirmEffectAt = 140.64;
        // 未來的演出〔記錄檔〕：第一道命令 4898 讀條 123.75（0.7 秒，結算 124.74）、命中未來的自己 124.83；
        // 污名 48A4 130.77、連帶 48A6 131.31、重罰 48A5 131.84；第二道命令 49AA 讀條 131.84（結算 132.83）、命中 133.63；
        // 十字 489F 133.85、134.39、134.92。
        internal const double AlphaFutureCommand1CastAt = 123.75, AlphaFutureCommand1EffectAt = 124.74, AlphaFutureCommand1At = 124.83;
        internal const double AlphaFutureDefamationAt = 130.77, AlphaFutureSolidarityAt = 131.31, AlphaFutureSeverityAt = 131.84;
        internal const double AlphaFutureCommand2CastAt = 131.84, AlphaFutureCommand2EffectAt = 132.83, AlphaFutureCommand2At = 133.63;
        internal static readonly double[] AlphaFutureCrossAt = { 133.85, 134.39, 134.92 };
        // 〔記錄檔〕分身消失 138.95、再出現 140.78；場地效果恢復 141.76；首領模型 141.80；首領不可選中 143.72、消失動作 143.81。
        internal const double AlphaClonesFadeAt = 138.95, AlphaClonesBackAt = 140.78, AlphaVisionEndsAt = 141.76, AlphaModelResetAt = 141.80;
        internal const double AlphaBossLeavesAt = 143.72, AlphaBossFadeAt = 143.81;
        // 〔記錄檔〕現實：第一道命令 49AB 147.81、判定 147.86；污名 4860 150.84；連帶 4862 151.38；
        // 重罰 4861、第二道命令 49AB、第一道十字 151.91，判定 151.96；第二、三道十字 152.45、152.98。
        internal const double AlphaCommand1EffectAt = 147.81, AlphaCommand1At = 147.86;
        internal const double AlphaDefamationAt = 150.84, AlphaSolidarityAt = 151.38, AlphaSeverityAt = 151.91;
        internal const double AlphaCommand2EffectAt = 151.91, AlphaCommand2At = 151.96;
        internal static readonly double[] AlphaCrossAt = { 151.91, 152.45, 152.98 };
        // 〔記錄檔〕分身消失 156.99；首領回場、可選中 157.88，出現動作 157.97。
        internal const double AlphaClonesLeaveAt = 156.99, AlphaBossReturnsAt = 157.88, AlphaBossAppearAt = 157.97;

        /// <summary>〔記錄檔〕污名神判以點名者為中心半徑 30 米；連帶神判半徑 4 米分攤；十字聖禮臂長 100、寬 16。</summary>
        internal const float DefamationRadius = 30, SolidarityRadius = 4, CrossLength = 100, CrossWidth = 16;

        /// <summary>未來觀測α的分工：連帶（分攤）、污名（大圈）、重罰（單體）、無。</summary>
        internal enum AlphaRole
        {
            Solidarity,
            Defamation,
            Severity,
            None,
        }

        /// <summary>
        /// 隨機分配α的分工：連帶 1、污名 1、重罰 3、無 3（〔記錄檔〕未來的 8 個分身各一種，依實體編號排列；實戰是隨機分配〔推論〕）。
        /// </summary>
        internal static AlphaRole[] AlphaRoles(Random random)
        {
            var pool = new[]
            {
                AlphaRole.Solidarity, AlphaRole.Defamation, AlphaRole.Severity, AlphaRole.Severity, AlphaRole.Severity,
                AlphaRole.None, AlphaRole.None, AlphaRole.None,
            };
            return Shuffle(random, PartySize).Select(index => pool[index]).ToArray();
        }

        /// <summary>
        /// α的安全分身：〔記錄檔〕那一場是北偏西（第二道命令也由它下達）。〔推論〕安全的只會是北邊兩個之一，
        /// 第一道命令一律由東北偏東下達（記錄檔只有一場）。
        /// </summary>
        internal static readonly CloneSpot[] AlphaSafeCandidates = { CloneSpot.NorthNorthWest, CloneSpot.NorthNorthEast };
        internal const CloneSpot AlphaFirstIssuer = CloneSpot.EastNorthEast;

        /// <summary>
        /// 十字聖禮的順序：安全分身以外的三個，由西往東〔記錄檔〕安全在北偏西時是西北偏西、北偏東、東北偏東；其他情況照同一個規則〔推論〕。
        /// </summary>
        internal static CloneSpot[] AlphaCrossOrder(CloneSpot safe)
            => new[] { CloneSpot.WestNorthWest, CloneSpot.NorthNorthWest, CloneSpot.NorthNorthEast, CloneSpot.EastNorthEast }
                .Where(spot => spot != safe).ToArray();

        /// <summary>α的兩種分組：照記錄（重罰在順時針那側）、照攻略（左右相反）。</summary>
        internal enum AlphaLayout
        {
            Record,
            Guide,
        }

        /// <summary>
        /// α現實時的站位：污名站在安全分身前面（同方位、離中心 17.5 米）；其他人到對面（安全方位＋180°），分兩組：
        /// 〔記錄檔〕729.54：重罰組在對面方位＋10.4°、離中心 18 米，連帶與無在對面方位－4.6°、17.8 米
        /// （從場地南邊看，重罰組在西、連帶組在東）。兩組相距只有 4.7 米，模擬器拉開成＋11°／－6°（約 5.3 米，連帶半徑 4 米）〔自訂〕。
        /// 照攻略時兩組對調〔攻略〕。這些位置都不在三道十字聖禮裡，也在污名的 30 米外（單元測試檢查）。
        /// 〔記錄檔〕那一場 ST（連帶）跑錯到重罰組，連帶神判打到重罰組三人，接著重罰神判讓他們陣亡。
        /// </summary>
        internal static Vector2 AlphaSpot(AlphaRole role, CloneSpot safe, AlphaLayout layout)
        {
            var safeBearing = CloneBearing(safe);
            var far = safeBearing + 180;
            const double clockwise = 11, counterClockwise = -6;
            switch (role)
            {
                case AlphaRole.Defamation:
                    return Compass(safeBearing, 17.5);
                case AlphaRole.Severity:
                    return Compass(far + (layout == AlphaLayout.Record ? clockwise : counterClockwise), 18.0);
                default:
                    return Compass(far + (layout == AlphaLayout.Record ? counterClockwise : clockwise), 17.8);
            }
        }

        /// <summary>模擬隊員站α位置時的隨機偏移半徑〔自訂〕。</summary>
        internal const float AlphaJitter = 0.45f;

        /// <summary>
        /// 行動命令時，模擬隊員（含示範替身）在判定前往場地中心踏出的距離〔自訂〕（踏出去、走回來的路上都不能進十字聖禮，單元測試檢查）。
        /// 繁中服分支（2026-12-19）議題 12：原本只有選「照攻略」時才踏步，現在不管選項都會踏（使用者回報行動命令時隊員都站著不動）。
        /// </summary>
        internal const float MotionStep = 1.0f;

        /// <summary>
        /// 行動命令時模擬隊員踏出去的點：從 home 往場地中心 <see cref="MotionStep"/> 米；離中心 3 米內時改往北〔自訂〕。
        /// 繁中服分支（2026-12-19）議題 12：從 TeaP4.StepForMotion 搬過來（規則沒有改），單元測試要沿著整段踏步路線檢查十字聖禮。
        /// </summary>
        internal static Vector2 MotionStepTarget(Vector2 home)
        {
            var inward = Center - home;
            var direction = inward.Length() > 3 ? Vector2.Normalize(inward) : new Vector2(0, -1);
            return home + direction * MotionStep;
        }

        /// <summary>
        /// 隊員現在的位置離站位多遠以內時，從現在的位置踏步〔自訂〕：站位的隨機偏移最大 0.6 米（終審判決的集合點），再留 0.4 米。
        /// </summary>
        internal const float MotionStepOriginRadius = 1.0f;

        /// <summary>
        /// 行動命令踏步的起點，也是踏完回去站著的點。
        /// 繁中服分支（2026-12-19）議題 12 審查後修正：原本從站位 home 出發、回到 home，但 home 沒有隨機偏移（零容差），
        /// 同一職責的隊員（終審判決的橘色與紫色各 3 人、α的重罰 3 人與連帶加無 4 人）踏一次就收到同一點，看起來疊成一個人；
        /// 終審判決第一道是行動命令時，同色 3 人還會從同一點走強制移動（ForcedMarch 用現在的位置算方向與終點）。
        /// 改成從現在的位置出發、回到原處（原地踏步，保留隨機偏移）。現在的位置離站位超過 <see cref="MotionStepOriginRadius"/>
        /// （還在路上，照理不會發生）時照舊從站位出發，免得踏完停在半路。
        /// </summary>
        internal static Vector2 MotionStepOrigin(Vector2 current, Vector2 home)
            => Vector2.Distance(current, home) <= MotionStepOriginRadius ? current : home;

        // ── 行動命令與靜止命令的判定（繁中服分支（2026-12-19）新增，議題 12：使用者決定「照攻略」）──
        // 〔攻略：灰機、MR、CGW、Elemental〕行動命令：判定那一刻要在動，移動、跳、轉動角色、讀條都算（讀完到下一個 GCD 之間不算）；
        // 靜止命令：判定那一刻要完全不動，移動、跳、轉身、讀條、用技能、普攻都算動（「坦克和近戰要收刀或取消選中首領」）。
        // 〔記錄檔〕第 6 次開打：終審判決的行動命令（P4+84.20）判定時 ST、D2 在空中（z 1.47）、H1 在跳（0.44）、D4 轉身並放了技能；
        // α兩道行動命令判定時多數人 z 1.63～1.79（在跳）。但α第一道有 3 人（判定前約 1.0 秒跳過）、第二道有 1 人（約 0.6 秒前跳過）
        // 判定時人在地上、位置與面向都沒變，也都通過。記錄檔裡別人的位置是伺服器轉送的，本來就晚了那幾位玩家的延遲，
        // 所以可能是遊戲看判定前一小段時間，也可能只是記錄的時間差〔推論〕。行動命令的判定窗取 0.5 秒（〔自訂〕），
        // 練習者本人再往前移判定延遲（和其他機制的判定位置相同）；只在判定前 1 秒跳過、沒有判定延遲的話，模擬器會判失敗（比記錄嚴）。
        // 〔記錄檔〕靜止命令是瞬間判定：判定前 1.47 秒普攻、判定後 0.40 秒出手的人都沒有陣亡，判定時還在移動的人陣亡。

        /// <summary>
        /// 舊版選項「行動命令的判定」的值（繁中服分支新增）。
        /// 繁中服分支（2026-12-19）議題 12：選項改成 <see cref="TeaP4CommandRule"/>（屬性 CommandRule，預設照攻略），這個列舉只供舊重播檔還原
        /// （見 TeaP4.MotionRule）。重播檔的 O 行、OV 行記的是名稱（「MotionRule Record」），所以不要改名；
        /// 審查後從 TeaP4.cs 搬到這裡（TeaP4.cs 沒有連結進測試專案），單元測試檢查名稱和轉換。
        /// </summary>
        internal enum TeaP4MotionRule
        {
            /// <summary>舊的「照記錄」（現在的「寬鬆」）：行動命令站著也通過，只有靜止命令會讓還在移動的人陣亡。</summary>
            Record,
            /// <summary>舊的「照攻略」：只看水平移動，行動命令判定時沒在移動也會陣亡。</summary>
            Guide,
        }

        /// <summary>「行動／靜止命令的判定」選項（繁中服分支（2026-12-19）新增，議題 12）。</summary>
        internal enum TeaP4CommandRule
        {
            /// <summary>照攻略（預設，使用者決定）：行動命令要有動作，靜止命令完全不能動（見 <see cref="CommandFailed"/>）。</summary>
            Guide,
            /// <summary>
            /// 寬鬆：舊版的預設（原本叫「照記錄」）。行動命令一律通過；靜止命令只比判定前 0.25 秒和判定時的水平位置，差超過 0.1 米就陣亡。
            /// </summary>
            Lenient,
        }

        /// <summary>實際採用的判定方式。<see cref="LegacyGuide"/> 只會來自舊重播檔（舊選項「照攻略」：只看水平移動，行動命令沒走動就陣亡）。</summary>
        internal enum CommandJudging
        {
            Guide,
            Lenient,
            LegacyGuide,
        }

        /// <summary>
        /// 決定判定方式。legacyGuide 是舊重播檔裡舊選項 MotionRule 的值（null：沒有，也就是新的紀錄或一般練習；false：照記錄；true：照攻略）。
        /// 舊紀錄一律照當時的判定（舊的「照記錄」就是現在的「寬鬆」），新的「照攻略」不套用到舊紀錄，重播結果才會和當時相同。
        /// </summary>
        internal static CommandJudging ResolveCommandJudging(TeaP4CommandRule rule, bool? legacyGuide)
        {
            if (legacyGuide.HasValue)
                return legacyGuide.Value ? CommandJudging.LegacyGuide : CommandJudging.Lenient;
            return rule == TeaP4CommandRule.Lenient ? CommandJudging.Lenient : CommandJudging.Guide;
        }

        /// <summary>
        /// 舊版的判定（寬鬆與舊紀錄的「照攻略」，內容沒有改）：distance 是判定前 0.25 秒和判定時的水平距離（判定前 0.25 秒已陣亡等沒有取樣時為 null）。
        /// 靜止命令移動超過 <see cref="LegacyMotionThreshold"/> 就失敗；行動命令只有 motionRequired（舊的照攻略）時，沒移動才失敗。
        /// </summary>
        internal static bool LegacyCommandFailed(bool motion, bool motionRequired, float? distance)
        {
            var moved = distance.HasValue && distance.Value > LegacyMotionThreshold;
            return motion ? motionRequired && !moved : moved;
        }

        /// <summary>舊版判定的取樣間隔與門檻：判定前 0.25 秒到判定時移動超過 0.1 米〔推論〕。</summary>
        internal const double LegacyMotionWindow = 0.25;
        internal const float LegacyMotionThreshold = 0.1f;

        /// <summary>判定看到的動作（可以同時有好幾種）。</summary>
        [Flags]
        internal enum CommandActivity
        {
            None = 0,
            /// <summary>水平位置變了（走動、被推動）。</summary>
            Moved = 1,
            /// <summary>高度變了（跳）。</summary>
            Jumped = 2,
            /// <summary>面向變了（轉身）。</summary>
            Turned = 4,
            /// <summary>在讀條。</summary>
            Casting = 8,
            /// <summary>用了瞬發的技能或一般動作（只有練習者本人查得到，見 SimScene.LocalPlayerActedBetween）。</summary>
            UsedAction = 16,
            /// <summary>普攻（自動攻擊）出手（只有練習者本人查得到）。</summary>
            AutoAttacked = 32,
        }

        /// <summary>行動命令認得的動作：移動、跳、轉身、讀條〔攻略〕；瞬發技能與普攻本身不算（攻略沒有寫，〔推論〕）。</summary>
        internal const CommandActivity MotionActivities = CommandActivity.Moved | CommandActivity.Jumped | CommandActivity.Turned | CommandActivity.Casting;

        /// <summary>
        /// 判定窗（判定前幾秒到判定時）：行動命令 0.5 秒（理由見上方〔記錄檔〕，〔自訂〕），靜止命令 0.25 秒（沿用舊版的 0.25 秒〔推論〕，
        /// 和記錄檔「判定前 1.47 秒普攻沒有陣亡」不衝突）。練習者本人另外依判定延遲往前移（見 TeaP4.ObserveCommandSlot）。
        /// </summary>
        internal const double MotionCommandWindow = 0.5, StillnessCommandWindow = 0.25;

        /// <summary>判定窗內的取樣間隔〔自訂〕。</summary>
        internal const double CommandSampleInterval = 0.05;

        /// <summary>
        /// 靜止命令時模擬隊員（含示範替身）的停手〔自訂〕：判定前 <see cref="CommandHoldLead"/> 秒呼叫 SimActor.HoldStill，
        /// 停手時段是判定前 <see cref="StillnessHoldBefore"/> 秒到判定後 <see cref="StillnessHoldAfter"/> 秒。
        /// 提早 4 秒是共用程式的建議：呼叫時才開始的讀條（模擬隊員最長 1.7 秒）加上出招動作（0.7 秒）都在時段開始前結束，不會被打斷。
        /// </summary>
        internal const double CommandHoldLead = 4.0, StillnessHoldBefore = 1.5, StillnessHoldAfter = 0.5;

        /// <summary>模擬隊員最長的讀條（技能表 2.0 秒減 0.3）與出招動作的秒數（SimActor.HoldStill 的說明），測試用。</summary>
        internal const double LongestMemberCast = 1.7, MemberActionTail = 0.7;

        /// <summary>
        /// 行動命令時模擬隊員的踏步〔自訂〕：判定前 <see cref="MotionStepLead"/> 秒出發，往中心 1 米來回兩趟（約 4 米，跑速每秒 6 米約 0.7 秒），
        /// 判定那一刻一定在走。目標時間給到判定後 <see cref="MotionStepArrive"/> 秒（共用程式預估路程時每個轉折多算 0.2 秒，約 1.8 秒；給太短會開衝刺）。
        /// 從 0.3 秒前出發，α第二道命令的踏步也晚於連帶神判（151.38），重罰組不會被帶進分攤圈（單元測試檢查）。
        /// </summary>
        internal const double MotionStepLead = 0.3, MotionStepArrive = 2.0;

        /// <summary>踏步的路程（米）：往中心踏出、走回、再踏出、再走回。</summary>
        internal const float MotionStepPath = 4 * MotionStep;

        /// <summary>
        /// 終審判決的模擬隊員在第一道命令前幾秒到位〔自訂〕。繁中服分支（2026-12-19）議題 12：原本是 1.2 秒，
        /// 一般走位會在到位時間前 0.25～0.6 秒才到，可能遲到進停手時段；第一道是靜止命令時，走位要在停手時段開始前走完。
        /// </summary>
        internal const double VerdictSettleLead = 2.5;

        /// <summary>
        /// 「有動」的門檻〔自訂〕：水平移動 0.1 米（沿用舊版）、高度變化 0.1 米、面向變化 0.05 弧度（約 3 度，和重播送出轉向的門檻相同）。
        /// 站著不動時本機角色的座標與面向不會變（讀的是自己的記憶體，沒有網路抖動）；模擬隊員停手時也完全不動。門檻只用來避開內插與浮點誤差。
        /// </summary>
        internal const float CommandMoveThreshold = 0.1f, CommandJumpThreshold = 0.1f, CommandTurnThreshold = 0.05f;

        /// <summary>判定窗內的一次取樣：位置（x 往東、y 往南、z 高度）與面向（弧度）。</summary>
        internal readonly struct CommandSample
        {
            internal CommandSample(Vector3 position, float heading)
            {
                Position = position;
                Heading = heading;
            }

            internal Vector3 Position { get; }
            internal float Heading { get; }
        }

        /// <summary>判定窗內看到的結果：動作的種類，以及和第一筆取樣比的最大水平位移、高度變化、面向變化（弧度）。</summary>
        internal struct CommandObservation
        {
            internal CommandActivity Activity;
            internal float Distance;
            internal float Rise;
            internal float Turn;
        }

        /// <summary>
        /// 從判定窗內的取樣（依時間排序）看出有沒有動：每一筆都和第一筆比，水平位移、高度、面向任一項超過門檻就算動。
        /// 用多筆取樣，原地往返（前後位置相同）或跳起又落地也看得出來。extra 是另外查到的讀條、技能、普攻。
        /// </summary>
        internal static CommandObservation ObserveCommand(IReadOnlyList<CommandSample> samples, CommandActivity extra = CommandActivity.None)
        {
            var observation = new CommandObservation { Activity = extra };
            if (samples == null || samples.Count == 0)
                return observation;

            var first = samples[0];
            foreach (var sample in samples)
            {
                var dx = sample.Position.X - first.Position.X;
                var dy = sample.Position.Y - first.Position.Y;
                observation.Distance = Math.Max(observation.Distance, (float)Math.Sqrt(dx * dx + dy * dy));
                observation.Rise = Math.Max(observation.Rise, Math.Abs(sample.Position.Z - first.Position.Z));
                observation.Turn = Math.Max(observation.Turn, AngleDifference(sample.Heading, first.Heading));
            }

            if (observation.Distance > CommandMoveThreshold)
                observation.Activity |= CommandActivity.Moved;
            if (observation.Rise > CommandJumpThreshold)
                observation.Activity |= CommandActivity.Jumped;
            if (observation.Turn > CommandTurnThreshold)
                observation.Activity |= CommandActivity.Turned;
            return observation;
        }

        /// <summary>兩個面向（弧度）的夾角，0～π。</summary>
        internal static float AngleDifference(float a, float b)
        {
            var difference = Math.IEEERemainder(a - b, 2 * Math.PI);
            return (float)Math.Abs(difference);
        }

        /// <summary>照攻略判定：行動命令沒有 <see cref="MotionActivities"/> 任何一種就失敗；靜止命令有任何動作就失敗。</summary>
        internal static bool CommandFailed(bool motion, CommandActivity activity)
            => motion ? (activity & MotionActivities) == CommandActivity.None : activity != CommandActivity.None;

        /// <summary>
        /// 照攻略判定失敗時的原因（陣亡訊息用，說清楚是哪一種動作）。lag 是練習者本人的判定延遲（其他人 0），見 <see cref="CommandLagNote"/>。
        /// </summary>
        internal static string CommandFailureText(bool motion, CommandObservation observation, double lag = 0)
        {
            if (motion)
                return FormattableString.Invariant($"行動命令時沒有動作（判定前 {MotionCommandWindow:0.##} 秒內沒有移動、跳、轉身或讀條）。")
                    + CommandLagNote(true, MotionCommandWindow, lag);

            var parts = new List<string>();
            var activity = observation.Activity;
            if ((activity & CommandActivity.Moved) != 0)
                parts.Add(FormattableString.Invariant($"移動了（{observation.Distance:0.00} 米）"));
            if ((activity & CommandActivity.Jumped) != 0)
                parts.Add(FormattableString.Invariant($"跳了（高度變化 {observation.Rise:0.00} 米）"));
            if ((activity & CommandActivity.Turned) != 0)
                parts.Add(FormattableString.Invariant($"轉身了（{observation.Turn * 180 / Math.PI:0} 度）"));
            if ((activity & CommandActivity.Casting) != 0)
                parts.Add("在讀條");
            if ((activity & CommandActivity.UsedAction) != 0)
                parts.Add("使用了技能");
            if ((activity & CommandActivity.AutoAttacked) != 0)
                parts.Add("普攻（自動攻擊）出手了");
            // 繁中服分支（2026-12-19）議題 12 審查後：靜止命令也寫出判定窗，並補上判定延遲的說明。
            return (parts.Count == 0 ? "靜止命令時有動作" : "靜止命令時" + string.Join("、", parts))
                + FormattableString.Invariant($"（判定前 {StillnessCommandWindow:0.##} 秒內）。")
                + CommandLagNote(false, StillnessCommandWindow, lag);
        }

        /// <summary>
        /// 練習者本人有判定延遲時，陣亡訊息補一句實際看的時段（繁中服分支（2026-12-19）議題 12 審查後新增）：
        /// 位置用往回取延遲的判定位置，讀條與出手紀錄的時段也往前移延遲（TeaP4.ObserveCommandSlot），
        /// 所以看的是畫面上判定前 lag～lag＋window 秒，不是畫面上的判定那一刻。只看訊息的話，練習者會以為在畫面上判定前一點點才動也算。
        /// 延遲不到 0.005 秒（模擬隊員、示範替身、沒有延遲）時不加。
        /// </summary>
        internal static string CommandLagNote(bool motion, double window, double lag)
        {
            if (!(lag >= 0.005))
                return string.Empty;
            return FormattableString.Invariant($"含判定延遲 {lag:0.00} 秒：看的是你畫面上判定前 {lag:0.00}～{lag + window:0.00} 秒這段時間，")
                + (motion ? FormattableString.Invariant($"動作要比畫面上的判定提早 {lag:0.00} 秒。")
                    : FormattableString.Invariant($"要比畫面上的判定提早 {lag:0.00} 秒停下來。"));
        }

        /// <summary>
        /// 舊版（寬鬆）判定失敗時的原因。lag 是練習者本人的判定延遲（舊版判定一樣用往回取延遲的判定位置）；
        /// 繁中服分支（2026-12-19）議題 12 審查後補上判定延遲的說明（重播只比判定名稱、結果和位子，原因文字改了不影響重播比對）。
        /// </summary>
        internal static string LegacyCommandFailureText(bool motion, float? distance, double lag = 0)
            => (motion ? "行動命令時沒有移動（舊版判定只看水平移動）。"
                : FormattableString.Invariant($"靜止命令時移動了（{distance ?? 0:0.00} 米）。"))
                + CommandLagNote(motion, LegacyMotionWindow, lag);

        internal static string AlphaRoleName(AlphaRole role)
        {
            switch (role)
            {
                case AlphaRole.Solidarity:
                    return "連帶（分攤）";
                case AlphaRole.Defamation:
                    return "污名（大圈）";
                case AlphaRole.Severity:
                    return "重罰（單體）";
                default:
                    return "無";
            }
        }

        // ── 加重誅罰 ──

        /// <summary>〔記錄檔〕三次加重誅罰的讀條時間（2.7 秒）。</summary>
        internal static readonly double[] PunishmentAt = { 163.15, 263.11, 302.72 };

        // 每次誅罰鎖定後才換坦。只用於跳段還原和示範計畫，實際出招仍取當時一仇。
        internal static int ExpectedTankAt(double at)
            => PunishmentAt.Count(start => at >= start + PunishmentProvokeDelay) % 2;

        // 第一次兩坦分攤，第二次 ST、第三次 MT 分別開本職無敵單吃三下與接著的誅罰。
        internal static int SoloTank(int round) => round == 0 ? -1 : ExpectedTankAt(PunishmentAt[round]);
        internal const double PunishmentInvulnerabilityDelay = 4.5;
        internal static int PunishmentMinimum(int round, int livingTanks)
            => SoloTank(round) < 0 && livingTanks == 2 ? 2 : 1;

        // 參考紀錄的無敵時點與本輪打法不同，移除舊無敵及其後續狀態，保留其他減傷。
        private static bool DuringPunishment(double at)
            => PunishmentAt.Any(start => at >= start && at <= start + PunishmentBusterDelay + 5);
        internal static bool ReplacesTankStatus(double at, ushort status)
            => (status == 82 || status == 409 || status == 810 || status == 811 || status == 3255 || status == 1836)
                && DuringPunishment(at);
        internal static bool ReplacesTankCast(double at, uint action)
            => (action == 30 || action == 43 || action == 3638 || action == 16152) && DuringPunishment(at);

        /// <summary>
        /// 〔記錄檔〕相對加重誅罰讀條：結算 2.99；三次分攤 6.16、7.23、8.30（打當時的一仇）；誅罰讀條 7.19（4.7 秒，目標是讀條開始時的一仇），
        /// 結算 12.15（附加 30 秒物理受傷加重）；另一位坦克在誅罰讀條開始後 2.28 秒挑釁（第三次的記錄）。
        /// </summary>
        internal const double PunishmentEffectDelay = 2.99, PunishmentCastSeconds = 2.7;
        internal static readonly double[] PunishmentStackDelays = { 6.16, 7.23, 8.30 };
        internal const double PunishmentBusterCastDelay = 7.19, PunishmentBusterSeconds = 4.7, PunishmentBusterDelay = 12.15, PunishmentProvokeDelay = 9.47;
        /// <summary>〔記錄檔〕加重誅罰分攤半徑 4、誅罰半徑 5；誅罰附加 30 秒物理受傷加重。</summary>
        internal const float PunishmentStackRadius = 4, PunishmentBusterRadius = 5, PunishmentVulnerabilitySeconds = 30;
        // 若練習者把分攤帶到原本的輸出位置，模擬隊員改在另一側輸出。
        internal static Vector2 PunishmentPartySpot(int slot, Vector2 tank)
        {
            var usual = UptimeSpots[slot];
            return Vector2.Distance(usual, tank) > PunishmentBusterRadius + 1f
                ? usual : Center - (usual - Center);
        }

        // ── 未來觀測β ──

        // 〔記錄檔〕4895 182.61；未來觀測β讀條 185.42（4.7 秒，結算 190.39）；場地效果 191.50；連線 191.55；分身出現 191.59；
        // 未來確定β讀條 193.56（34.7 秒，結算 228.53）。
        internal const double Beta4895At = 182.61, BetaCastAt = 185.42, BetaEffectAt = 190.39;
        internal const double BetaVisionAt = 191.50, BetaTetherAt = 191.55, BetaClonesAt = 191.59;
        internal const double BetaConfirmCastAt = 193.56, BetaConfirmSeconds = 34.7, BetaConfirmEffectAt = 228.53;
        // 未來的演出〔記錄檔〕：未來的自己之間的連線 203.58；489C（紫）205.45 與 206.66、489B（橘）206.66；連帶 48A6 207.78；
        // 正義之躍 489D 208.67；制導 48A0 214.21；48A2 打兩位誘導的未來 216.31；拜火聖禮 489E 219.74。
        internal const double BetaFutureTetherAt = 203.58, BetaFuturePurple1At = 205.45, BetaFutureColorsAt = 206.66;
        internal const double BetaFutureSolidarityAt = 207.78, BetaFutureJumpAt = 208.67, BetaFutureGuidanceAt = 214.21;
        internal const double BetaFutureBaitsAt = 216.31, BetaFutureDonutAt = 219.74;
        // 〔記錄檔〕分身消失 224.74、再出現 228.67；場地效果恢復 229.65；首領模型 229.69；首領不可選中 231.61、消失動作 231.70。
        internal const double BetaClonesFadeAt = 224.74, BetaClonesBackAt = 228.67, BetaVisionEndsAt = 229.65, BetaModelResetAt = 229.69;
        internal const double BetaBossLeavesAt = 231.61, BetaBossFadeAt = 231.70;
        // 〔記錄檔〕現實：判決（強制移動 5 秒、強制接近／禁止接近）233.61；強制接近／禁止接近解除 240.66；
        // 誓約神判與連帶神判 240.74；正義之躍 241.73；制導 49AD 245.74；個體斷罪（分散）247.84；拜火聖禮 252.75。
        internal const double BetaMarchAt = 233.61, BetaTethersEndAt = 240.66, BetaPairsAt = 240.74, BetaJumpAt = 241.73;
        internal const double BetaGuidanceEffectAt = 245.74, BetaGuidanceAt = 247.84, BetaDonutAt = 252.75;
        // 〔記錄檔〕分身消失 256.76；首領回場、可選中 257.79，出現動作 257.88。
        internal const double BetaClonesLeaveAt = 256.76, BetaBossReturnsAt = 257.79, BetaBossAppearAt = 257.88;

        /// <summary>〔記錄檔〕正義之躍半徑 10（物理受傷加重 4.96 秒）。拜火聖禮是月環，外徑 60（技能表），內徑沒有預兆可查〔推論〕6 米（記錄檔裡全員站在 2.8 米內）。</summary>
        internal const float JumpRadius = 10, DonutInner = 6, DonutOuter = 60;
        /// <summary>誓約神判：強制接近的兩人要在 5 米內、禁止接近的兩人要相距 30 米以上〔推論〕（記錄檔 3.4 米、32.3 米都通過）。</summary>
        internal const float NearPairDistance = 5, FarPairDistance = 30;

        /// <summary>
        /// 未來觀測β的分工（編號）：0 紫色誘導（逃亡監察，被跳）、1 橘色誘導（接觸保護）、2 紫色無連線（被跳）、3 橘色無連線（連帶分攤）、
        /// 4 紫色強制接近、5 橘色強制接近、6 紫色禁止接近（被跳）、7 橘色禁止接近。偶數是紫色、奇數是橘色。
        /// 〔記錄檔〕那一場：MT 0、H1 1、D4 2、ST 3、D2 4、D3 5、D1 6、H2 7。
        /// </summary>
        internal static int[] BetaRoles(Random random) => Shuffle(random, PartySize);

        internal static bool IsPurple(int betaRole) => betaRole % 2 == 0;

        // 繁中 ACT 38：八個影子在互相連線時同時出現 840893（光）或 850893（暗），持續 4 秒。
        // 這是影子的演出。玩家本人的接觸／逃亡命令仍由 BetaMarch 在現實階段施加。
        internal const ushort BetaShadowStatus = 0x893;
        internal static ushort BetaShadowParam(int role) => IsPurple(role) ? (ushort)0x85 : (ushort)0x84;

        // 生成晚到只補剩餘時間。SetStatus 的 0 秒代表常駐，呼叫端必須跳過。
        internal static float BetaShadowRemaining(int role, double now)
            => now >= BetaShadowPaths[role].DeathAt ? 0 : (float)Math.Max(0, Math.Min(4, BetaFutureTetherAt + 4 - now));

        internal const int BetaPurpleBait = 0, BetaOrangeBait = 1, BetaSolidarity = 3;
        internal static readonly int[] BetaNearPair = { 4, 5 };
        internal static readonly int[] BetaFarPair = { 6, 7 };
        /// <summary>被正義之躍跳的三人（紫色誘導、紫色無連線、紫色禁止接近），其他五人一起吃連帶分攤。</summary>
        internal static readonly int[] BetaJumpRoles = { 0, 2, 6 };
        internal static readonly int[] BetaStackRoles = { 1, 3, 4, 5, 7 };

        internal static string BetaRoleName(int role)
        {
            switch (role)
            {
                case 0:
                    return "紫色誘導（逃亡監察，之後站東邊被跳）";
                case 1:
                    return "橘色誘導（接觸保護，站北偏西）";
                case 2:
                    return "紫色無連線（往西走，之後在西邊被跳）";
                case 3:
                    return "橘色無連線（連帶分攤）";
                case 4:
                    return "紫色強制接近（和橘色強制接近一起分攤）";
                case 5:
                    return "橘色強制接近（和紫色強制接近一起分攤）";
                case 6:
                    return "紫色禁止接近（往西南走，之後在南邊被跳）";
                default:
                    return "橘色禁止接近（分攤組，和紫色禁止接近相距 30 米以上）";
            }
        }

        /// <summary>
        /// 強制移動前的站位〔記錄檔〕815.29：紫色誘導站東邊（離中心 16.7 米）；橘色誘導站北偏西的場邊；
        /// 橘色三人與紫色強制接近站在紫色誘導西北約 2 米；紫色無連線站在紫色誘導正西 1.5 米；紫色禁止接近站在紫色誘導西南約 2.3 米。
        /// 紫色背向紫色誘導走，所以紫色誘導和三位紫色的相對位置決定了他們的方向（西、西北、西南）。
        /// </summary>
        internal static Vector2 BetaStartSpot(int role)
        {
            switch (role)
            {
                case 0:
                    return new Vector2(116.7f, 100.1f);
                case 1:
                    return new Vector2(92.0f, 82.7f);
                case 2:
                    return new Vector2(115.25f, 100.2f);
                case 6:
                    return new Vector2(115.2f, 101.8f);
                default:
                    return new Vector2(115.5f, 98.4f);
            }
        }

        /// <summary>
        /// 強制移動之後的站位〔記錄檔〕822.42～823.41：連帶分攤組（橘色誘導、橘色三人、紫色強制接近）在北 (98.5, 85.5)；
        /// 紫色無連線到西邊場邊 (81.3, 100)、紫色禁止接近到南邊場邊 (100.5, 118.5)、紫色誘導留在東邊。
        /// </summary>
        internal static Vector2 BetaAfterMarchSpot(int role)
        {
            switch (role)
            {
                case 0:
                    return BetaStartSpot(0);
                case 2:
                    return new Vector2(81.3f, 100.0f);
                case 6:
                    return new Vector2(100.5f, 118.5f);
                default:
                    return BetaStackSpot;
            }
        }

        internal static readonly Vector2 BetaStackSpot = new Vector2(98.5f, 85.5f);

        /// <summary>模擬的紫色四人站β起始位置的隨機偏移半徑〔自訂〕（強制移動的方向對位置很敏感，單元測試檢查走完仍在場內）。</summary>
        internal const float BetaPurpleJitter = 0.05f;

        /// <summary>
        /// 正義之躍：每個分身跳離自己最遠的人〔記錄檔〕東北偏東→西邊的人、北偏西→南邊的人、西北偏西→東邊的人。
        /// 回傳 positions 裡離 from 最遠的索引（null 表示已陣亡，不算）；都沒有時回傳 -1。
        /// </summary>
        internal static int Farthest(Vector2 from, IReadOnlyList<Vector2?> positions)
        {
            var best = -1;
            var bestDistance = -1f;
            for (var i = 0; i < positions.Count; i++)
            {
                if (!positions[i].HasValue)
                    continue;
                var distance = Vector2.DistanceSquared(from, positions[i].Value);
                if (distance > bestDistance)
                {
                    best = i;
                    bestDistance = distance;
                }
            }
            return best;
        }

        /// <summary>β跳躍的三個分身（東北偏東、北偏西、西北偏西）；北偏東的分身下達制導。</summary>
        internal static readonly CloneSpot[] BetaJumpers = { CloneSpot.EastNorthEast, CloneSpot.NorthNorthWest, CloneSpot.WestNorthWest };
        internal const CloneSpot BetaGuidanceIssuer = CloneSpot.NorthNorthEast;

        /// <summary>
        /// 未來裡三個分身的 489D 都跳到自己原本位置的正對面、離中心 19 米，面向不變；放拜火聖禮的那一隻就在這裡放〔記錄檔〕(117.5, 107.3)。
        /// </summary>
        internal static Vector2 BetaFutureDonutSpot(CloneSpot jumper) => Compass(CloneBearing(jumper) + 180, 19);

        /// <summary>
        /// 分身跳躍從演出到落地的秒數〔記錄檔〕：489D 790.35 演出（封包帶落點）、791.29 移到落點；正義之躍 823.41 演出、824.34 移到落點。
        /// 中間的位置是客戶端照技能動畫內插的。
        /// </summary>
        internal const double CloneJumpLandsAfter = 0.94;

        /// <summary>
        /// 個體斷罪（分散）的站位〔記錄檔〕829.52，那一場拜火聖禮的分身落在東邊（紫色誘導身上）：
        /// 0 (116.7, 100.1)、1 (85.3, 89.2)、2 (81.6, 102.0)、3 (113.9, 88.5)、4 (106.1, 83.9)、5 (98.6, 84.7)、6 (103.6, 109.3)、
        /// 7 (95.8, 91.0)（記錄是 (96.4, 90.5)，和 5 只差 6.15 米，模擬器挪開一點〔自訂〕）。
        /// </summary>
        internal static readonly Vector2[] BetaSpreadRecord =
        {
            new Vector2(116.7f, 100.1f), new Vector2(85.3f, 89.2f), new Vector2(81.6f, 102.0f), new Vector2(113.9f, 88.5f),
            new Vector2(106.1f, 83.9f), new Vector2(98.6f, 84.7f), new Vector2(103.6f, 109.3f), new Vector2(95.8f, 91.0f),
        };

        /// <summary>
        /// 個體斷罪的站位，依拜火聖禮分身的落點調整〔推論〕：把記錄的配置繞中心轉到落點的方位（記錄是東邊 90°），
        /// 被那個分身跳的人站在落點不動，另外兩位被跳的人分到轉過去的兩個「被跳者位置」（取兩人走最遠的距離較小的分法）；
        /// 分身跳到的人不是被跳的三人時，三人分到轉過去的三個位置。
        /// donutRole 是拜火聖禮分身跳到的人的分工；jumpPositions 是三位被跳者（分工 0、2、6）跳躍時的位置。
        /// </summary>
        internal static Vector2[] BetaSpreadSpots(Vector2 donutLanding, int donutRole, IReadOnlyDictionary<int, Vector2> jumpPositions)
        {
            var rotation = BearingOf(donutLanding) - 90;
            var spots = BetaSpreadRecord.Select(spot => Rotate(spot, rotation)).ToArray();
            int[] movers;
            Vector2[] targets;
            if (BetaJumpRoles.Contains(donutRole))
            {
                // 記錄裡紫色誘導（分工 0）的位置轉過去之後就在落點，由被拜火聖禮分身跳的人站（站在落點不動）。
                movers = BetaJumpRoles.Where(role => role != donutRole).ToArray();
                targets = new[] { spots[2], spots[6] };
                spots[donutRole] = donutLanding;
            }
            else
            {
                movers = BetaJumpRoles;
                targets = new[] { spots[0], spots[2], spots[6] };
            }
            var assignment = BestAssignment(movers.Select(role => jumpPositions.TryGetValue(role, out var position) ? position : spots[role]).ToArray(), targets);
            for (var i = 0; i < movers.Length; i++)
                spots[movers[i]] = targets[assignment[i]];
            return spots;
        }

        /// <summary>把 from 的每個人分到 to 的位置（數量相同、最多 3 個），讓走最遠的人走得最少；平手時總距離較小。</summary>
        internal static int[] BestAssignment(IReadOnlyList<Vector2> from, IReadOnlyList<Vector2> to)
        {
            int[] best = null;
            var bestMax = double.MaxValue;
            var bestSum = double.MaxValue;
            foreach (var permutation in Permutations(Enumerable.Range(0, to.Count).ToArray()))
            {
                double max = 0, sum = 0;
                for (var i = 0; i < from.Count; i++)
                {
                    var distance = Vector2.Distance(from[i], to[permutation[i]]);
                    max = Math.Max(max, distance);
                    sum += distance;
                }
                if (max < bestMax - 1e-6 || Math.Abs(max - bestMax) <= 1e-6 && sum < bestSum)
                {
                    best = permutation;
                    bestMax = max;
                    bestSum = sum;
                }
            }
            return best ?? Array.Empty<int>();
        }

        private static IEnumerable<int[]> Permutations(int[] items)
        {
            if (items.Length <= 1)
            {
                yield return items.ToArray();
                yield break;
            }
            for (var i = 0; i < items.Length; i++)
            {
                var rest = items.Where((_, index) => index != i).ToArray();
                foreach (var tail in Permutations(rest))
                    yield return new[] { items[i] }.Concat(tail).ToArray();
            }
        }

        /// <summary>
        /// 群體斷罪（β的分攤版）的站位：橘色（光，接觸）四人在北、紫色（暗，逃亡）四人在南各一組分攤，讀完再進月環。
        /// 繁中服分支（2026-12-19，使用者回報兩組都在南邊並排；使用者：光組在北、暗組在南）：原本〔自訂〕兩組站在拜火聖禮落點往中心 7 米、
        /// 左右各 4.5 米，位置跟著落點走、和分組無關，落點在南邊時兩組都在南邊並排。
        /// 〔攻略：Elemental〕「Light players stack around mid and Dark players stack south」，方向一致；
        /// 位置沿用這一隊平常制導的兩個分攤點〔記錄檔〕（<see cref="GuidanceNorthStack"/>、<see cref="GuidanceSouthStack"/>，相距 14.5 米）。
        /// 光暗和顏色的對應〔遊戲資料〕：869 接觸保護命令、BEF 接觸禁止命令是橘色（光）；86B 逃亡監察命令、BF1 逃亡禁止命令是紫色（暗）。
        /// 記錄檔那一場是分散，沒有分攤的樣本；點名兩位誘導〔推論〕（未來裡 48A2 打的是兩位誘導）。
        /// </summary>
        internal static readonly Vector2 BetaLightStack = GuidanceNorthStack, BetaDarkStack = GuidanceSouthStack;

        /// <summary>β群體斷罪時這個分工要站的分攤點：紫色（偶數）在南、橘色（奇數）在北。</summary>
        internal static Vector2 BetaGuidanceStackSpot(int betaRole) => IsPurple(betaRole) ? BetaDarkStack : BetaLightStack;

        /// <summary>
        /// 月環的聚集點：落點離中心超過 17 米時沿半徑往內收（月環內圈 6 米〔推論〕，收 2 米仍在內圈裡）。
        /// 繁中服分支（2026-12-19）：從 TeaP4 搬到這裡，單元測試要檢查β分攤點走得到聚集點（內容沒有改）。
        /// </summary>
        internal static Vector2 DonutGatherPoint(Vector2 landing)
        {
            const float limit = 17f;
            var offset = landing - Center;
            var distance = offset.Length();
            return distance <= limit ? landing : Center + offset / distance * limit;
        }

        // ── 神聖大審判 ──

        /// <summary>〔記錄檔〕兩次神聖大審判的讀條時間（2.7 秒，結算 +2.99）。</summary>
        internal static readonly double[] GrandJudgmentAt = { 279.41, 327.87 };
        internal const double GrandJudgmentEffectDelay = 2.99;
        /// <summary>〔記錄檔〕相對讀條：三組預兆 6.12、8.09、10.10（讀條 1.2 秒）；爆炸 14.16、16.13、18.14（第 k 組預兆後 8.04 秒）。</summary>
        internal static readonly double[] GrandJudgmentOmenDelays = { 6.12, 8.09, 10.10 };
        internal static readonly double[] GrandJudgmentBlastDelays = { 14.16, 16.13, 18.14 };
        /// <summary>〔記錄檔〕株連讀條 14.21（4.7 秒），結算 19.15；目標隨機（第一次 D1、第二次 D3）。目標陣亡時不發生（第一次 D1 被爆炸打死，沒有結算）。</summary>
        internal const double BindingCastDelay = 14.21, BindingSeconds = 4.7, BindingDelay = 19.15;
        internal const float BlastRadius = 6, BindingRadius = 6;

        /// <summary>
        /// 〔原作者〕P4神圣大审判.cs 的地火配置：北起五行、西起五列，座標 84～116、間隔 8 米；每個字是所屬的組
        /// （第 4 行中間三格 (92,108)、(100,108)、(108,108) 依次是左、中、右）。〔記錄檔〕兩次的預兆位置都符合這個配置。
        /// </summary>
        internal static readonly string[] JudgmentLayout =
        {
            "左右中右左",
            "中中右左右",
            "右左左左中",
            "中左中右右",
            "左中右中左",
        };

        /// <summary>三組爆炸的六種順序〔原作者〕。〔記錄檔〕第一次是左右中、第二次是右中左，爆炸照預兆的順序。</summary>
        internal static readonly string[] JudgmentOrders = { "左中右", "左右中", "中左右", "中右左", "右左中", "右中左" };

        internal static Vector2 JudgmentCell(int row, int column) => new Vector2(84 + 8 * column, 84 + 8 * row);

        internal static Vector2[] JudgmentGroup(char group)
        {
            var cells = new List<Vector2>();
            for (var row = 0; row < 5; row++)
                for (var column = 0; column < 5; column++)
                    if (JudgmentLayout[row][column] == group)
                        cells.Add(JudgmentCell(row, column));
            return cells.ToArray();
        }

        /// <summary>〔記錄檔〕兩次都在首領南邊附近：第一次 (100,108)→(92,108)、第二次 (108,100)→(108,108)。</summary>
        internal static readonly Vector2 JudgmentReference = new Vector2(100, 108);

        // 讀條開始就讓雙坦到南邊待命。看到第三組預兆再一起走進最後爆炸的格子。
        internal const double JudgmentTankReadyDelay = 5.0;
        internal static double JudgmentMoveDelay => GrandJudgmentOmenDelays[2] + 0.15;

        /// <summary>走位只用離中心 19 米內的格子（電網 20 米）。</summary>
        internal const float JudgmentUsableRadius = 19;

        /// <summary>
        /// 神聖大審判的走法〔記錄檔〕：先站在最後爆炸那一組的格子（Start），第一組爆炸後走到隔壁（8 米）第一組的格子（Then），
        /// 在那裡吃株連分攤。僅使用南側三格和東南格正北方的相鄰一格。
        /// </summary>
        internal static (Vector2 Start, Vector2 Then) JudgmentRoute(string order)
        {
            bool Allowed(Vector2 cell) => (cell.Y == 108 && cell.X >= 92 && cell.X <= 108)
                || (cell.X == 108 && cell.Y == 100);
            return (from start in JudgmentGroup(order[2]).Where(Allowed)
                    from then in JudgmentGroup(order[0]).Where(Allowed)
                    where Vector2.Distance(start, then) == 8
                    select (Start: start, Then: then)).Single();
        }

        // ── 時間牢獄 ──

        // 〔記錄檔〕4895 354.21；臺詞 24018 356.94；時空干涉讀條 357.03（4.7 秒，結算 361.98）；首領模型 363.14；
        // 時間牢獄讀條 365.15（41.7 秒）→ 407.14 全員命中（時間切），同時換音樂 2C9。
        internal const double Prison4895At = 354.21, LinePrisonAt = 356.94, PrisonInterferenceAt = 357.03, PrisonInterferenceEffectAt = 361.98;
        internal const double PrisonModelAt = 363.14, PrisonCastAt = 365.15, PrisonCastSeconds = 41.7, PrisonHitAt = 407.14;

        /// <summary>
        /// 時間牢獄命中後（繁中服分支，2026-12-20）：〔記錄檔〕命中打到 8 人、沒有人陣亡；北格的籠子在命中後 1.12 秒關上（019D），
        /// 北格的人在 1.47 秒得到時間停止與 808（凍結）；滅團的導演指令在命中後約 10 秒。
        /// 判全滅的時間〔自訂〕：命中後 3 秒（記錄的 10 秒太長，八個人都凍住後就判）。
        /// </summary>
        internal const double PrisonLastCageDelay = 1.12, PrisonLastFreezeDelay = 1.47, PrisonWipeDelay = 3.0;

        /// <summary>
        /// 〔記錄檔〕八個格子依序亮起（367.07 起每 5 秒），亮起 8.04 秒後把站在格子上的人凍結（時間停止＋808 狀態），最後北格在時間牢獄命中後 1.47 秒（見 PrisonLastFreezeDelay）。
        /// 每人站的格子（從東北順時針）：東北 H1、東 H2、東南 ST、南 MT、西南 D3、西 D4、西北 D1、北 D2。
        /// 繁中服分支（2026-12-19，使用者指定 H1 H2 ST MT D3 D4 D1 D2）：〔攻略：MR、CGW〕輸出低的先進，補 → 坦 → 遠 → 近；
        /// 〔FF Logs〕有 2 人以上被凍結的 7 場通關紀錄裡，6 場前兩個被凍結的都是補師。記錄檔第 6 次開怪那一隊的實際順序是 H1 ST H2 MT D3 D1 D2 D4，和攻略不同，
        /// 原本照那一場固定。格子的位置照記錄，順序照攻略。格子本身的模型見 <see cref="PrisonCageLayouts"/>。
        /// </summary>
        internal static readonly int[] PrisonOrder = { H1, H2, ST, MT, D3, D4, D1, D2 };
        internal static readonly Vector2[] PrisonCells =
        {
            new Vector2(108.57f, 92.09f), new Vector2(111.28f, 99.72f), new Vector2(108.72f, 108.26f), new Vector2(100.77f, 110.78f),
            new Vector2(91.26f, 108.45f), new Vector2(88.06f, 99.93f), new Vector2(91.45f, 90.68f), new Vector2(99.96f, 85.71f),
        };
        internal static readonly string[] PrisonCellNames = { "東北", "東", "東南", "南", "西南", "西", "西北", "北" };
        /// <summary>前七格亮起與凍結的時間〔記錄檔〕；第八格（北）沒有亮起的記錄，在時間牢獄命中後 1.47 秒凍結（PrisonLastFreezeDelay）。</summary>
        internal static readonly double[] PrisonActivateAt = { 367.07, 372.07, 377.07, 382.07, 387.07, 392.07, 397.12 };
        internal static readonly double[] PrisonFreezeAt = { 375.11, 380.11, 385.11, 390.11, 395.11, 400.11, 405.14 };
        /// <summary>站在格子上的判定距離〔推論〕：格子的位置取自那一場站在上面的人，判定半徑取 3 米。</summary>
        internal const float PrisonCellRadius = 3;

        /// <summary>
        /// 繁中服分支（2026-12-18）：時間牢獄的籠子。〔記錄檔〕八個 EObj 0x1EA1A1 都在 (100,100)、面向 0，開打前就在場上。
        /// 位置靠版面編號決定：繁中服客戶端區域 887 的版面檔 planmap.lgb（圖層 LVD_gimmick_01）有這八個 EObj，各綁到 bg.lgb（圖層 boss4）
        /// 一個放在中心、旋轉過的共享組（sgbg_d2az_p4_cka0.sgb；北格用 ckb0）。旋轉角 135°、90°、45°、0°、−45°、−90°、−135°、180°
        /// 照本專案的面向（0 南、π/2 東）是東北、東、東南、南、西南、西、西北、北〔推論〕，和記錄檔亮起的順序（東北起順時針，北格最後）一致。
        /// 順序同 <see cref="PrisonCells"/>。
        /// </summary>
        internal const uint PrisonCageBase = 0x1EA1A1;
        internal static readonly uint[] PrisonCageLayouts = { 0x7C86C6, 0x7C86C8, 0x7C86C9, 0x7C86CA, 0x7C86CB, 0x7C86CC, 0x7C86CD, 0x7C86CE };
        /// <summary>
        /// 籠子用的 EObj 槽位（0～39）〔自訂〕：八格依序用 30～37，避開其他副本常用的低號槽位。
        /// 繁中服分支（2026-12-19）：審查時從 TeaP4（原本是私有常數 CageEObjIndex）搬到這裡，讓單元測試直接檢查和 P1 水窪、P3 懺悔水池的槽位不重疊
        /// （原本測試寫死 30）。值沒有改。
        /// </summary>
        internal const byte PrisonCageEObjIndex = 30;
        /// <summary>
        /// 繁中服分支（2026-12-19，使用者回報籠子沒有出現）：每個籠子 EObj 綁定的 bg.lgb 共享組（順序同 <see cref="PrisonCells"/>）。
        /// 〔遊戲資料〕繁中服客戶端區域 887 的 planmap.lgb（圖層 LVD_gimmick_01）裡，0x7C86C6、0x7C86C8～0x7C86CE 這八個 EventObject 的
        /// BoundInstanceId 依序是 bg.lgb（圖層 boss4）的共享組 0x7C5C3E～0x7C5C45（前七個是 sgbg_d2az_p4_cka0.sgb，北格是 ckb0）。
        /// EObj 0x1EA1A1 沒有自己的模型（SgbPath 0），畫面上的籠子就是這些共享組。用途：生成封包的 GimmickId，
        /// 以及 EObj 沒有綁定時直接播放共享組的時間軸。
        /// </summary>
        internal static readonly uint[] PrisonCageGroups = { 0x7C5C3E, 0x7C5C3F, 0x7C5C40, 0x7C5C41, 0x7C5C42, 0x7C5C43, 0x7C5C44, 0x7C5C45 };
        /// <summary>〔遊戲資料〕和籠子同一個圖層（LVD_gimmick_01）的場地中心特效場地組（sgvf_d2az_b1745.sgb），作用未查證；只用來記錄診斷。</summary>
        internal const uint PrisonCenterEffectGroup = 0x7D13FB;
        /// <summary>
        /// 〔記錄檔〕籠子的動畫（ActorControl 019D 的兩個參數）：P4 開始前 (1, 2)、時空干涉結算 362.03 全部 (0x10, 0x20)、
        /// 格子亮起 (0x400, 0x840)、凍結 (0x1000, 0x2000)。北格沒有亮起，在時間牢獄命中後 408.26 才凍結。
        /// </summary>
        internal const ushort CageIdleState = 1, CageIdleMask = 2, CageShowState = 0x10, CageShowMask = 0x20;
        internal const ushort CageActiveState = 0x400, CageActiveMask = 0x840, CageFrozenState = 0x1000, CageFrozenMask = 0x2000;
        internal const double PrisonCagesShowAt = 362.03;

        /// <summary>每個位子要站的格子（照 <see cref="PrisonOrder"/>：補 → 坦 → 遠 → 近）。</summary>
        internal static int PrisonCellOf(int slot) => Array.IndexOf(PrisonOrder, slot);

        /// <summary>
        /// 〔記錄檔〕格子凍結時附加的兩個狀態（都是 9999 秒）：時間停止 0x875（〔遊戲資料〕鎖移動、技能與操作）與 0x808（永久狀態，沒有鎖定）。
        /// 繁中服分支（2026-12-19，使用者要求）：依輸出扣血時在時間切前打倒首領，這兩個狀態要從所有人身上移除〔自訂〕。
        /// 凍結（TeaP4.FreezeCell）和解除（TeaP4.ReleasePrison）都用這一份；順序有意義：[0] 是時間停止，[1] 是 808（凍結時帶參數）。
        /// </summary>
        internal static readonly ushort[] PrisonFreezeStatuses = { 0x875, 0x808 };

        // ── 未來觀測：「未來的自己」（影子）──
        // 繁中服分支（2026-12-18）：使用者回報影子沒有出現也沒有亂走。〔記錄檔〕影子是另外生成的戰鬥 NPC（BNpcBase 0x2C56、名稱 0x6C，
        // 外觀複製隊員、血量 38,418），連線前 0.25 秒在各人當時的位置生成，以 6 米／秒（270 行的速度參數 0x3C）走兩到三段，
        // 讀條結束前被「未來」的技能打死（命中後約 0.63 秒血量歸零），倒下約 9.5 秒後移除。

        /// <summary>〔記錄檔〕影子的戰鬥 NPC 編號、名稱編號、血量上限與走路速度（米／秒）。</summary>
        internal const uint ShadowBase = 0x2C56, ShadowName = 0x6C, ShadowHp = 38418;
        internal const float ShadowSpeed = 6;
        /// <summary>〔記錄檔〕影子比連線早 0.25 秒生成（α 116.40／連線 116.65）。</summary>
        internal const double ShadowSpawnLead = 0.25;

        /// <summary>一個影子的路線：依序在 Arrive[i] 走到 Points[i]，DeathAt 倒下、RemoveAt 移除。</summary>
        internal sealed class ShadowPath
        {
            internal readonly double[] Arrive;
            internal readonly Vector2[] Points;
            internal readonly double DeathAt, RemoveAt;

            internal ShadowPath(double deathAt, double removeAt, params (double At, float X, float Y)[] legs)
            {
                DeathAt = deathAt;
                RemoveAt = removeAt;
                Arrive = legs.Select(leg => leg.At).ToArray();
                Points = legs.Select(leg => new Vector2(leg.X, leg.Y)).ToArray();
            }

            /// <summary>從 from 走到第 leg 段終點要在幾秒出發（照記錄的到達時間倒推，6 米／秒；不早於上一段到達）。</summary>
            internal double DepartAt(int leg, Vector2 from)
            {
                var depart = Arrive[leg] - Vector2.Distance(from, Points[leg]) / ShadowSpeed;
                return leg == 0 ? depart : Math.Max(depart, Arrive[leg - 1]);
            }
        }

        /// <summary>
        /// 〔記錄檔〕未來觀測α那一場八個影子的路線，依記錄檔的小隊位置排（0 MT～7 D4），未來角色見 <see cref="AlphaShadowRoles"/>。
        /// 先走到東西兩側約 8～9 米處，再走到半徑 10 米、偏離正方位 22.5° 的八個點之一，停下等死。
        /// 看起來沒有固定的規則（使用者也說不確定），模擬時依未來角色套用同一條路線〔推論〕。
        /// </summary>
        internal static readonly ShadowPath[] AlphaShadowPaths =
        {
            new ShadowPath(132.47, 142.09, (122.64, 107.29f, 99.78f), (125.37, 103.81f, 90.78f)),   // MT 重罰
            new ShadowPath(131.93, 141.31, (122.64, 108.45f, 100.36f), (127.02, 90.75f, 96.15f)),   // ST 連帶
            new ShadowPath(134.26, 143.75, (122.95, 92.45f, 100.36f), (126.71, 109.21f, 96.15f)),   // H1 污名
            new ShadowPath(134.26, 143.75, (122.01, 91.33f, 102.98f), (126.13, 103.81f, 109.21f)),  // H2 無
            new ShadowPath(134.26, 143.75, (121.39, 106.86f, 96.88f), (126.93, 90.75f, 103.81f)),   // D1 無
            new ShadowPath(132.47, 142.09, (123.26, 91.29f, 99.84f), (127.02, 109.21f, 103.81f)),   // D2 重罰
            new ShadowPath(134.26, 143.75, (123.74, 92.17f, 98.38f), (126.08, 96.15f, 109.21f)),    // D3 無
            new ShadowPath(132.47, 142.09, (122.01, 107.35f, 102.98f), (126.80, 96.15f, 90.75f)),   // D4 重罰
        };
        internal static readonly AlphaRole[] AlphaShadowRoles =
        {
            AlphaRole.Severity, AlphaRole.Solidarity, AlphaRole.Defamation, AlphaRole.None,
            AlphaRole.None, AlphaRole.Severity, AlphaRole.None, AlphaRole.Severity,
        };

        /// <summary>
        /// 〔記錄檔〕未來觀測β八個影子的路線，依β角色編號排（同 <see cref="BetaRoles"/>）。前兩段亂走，第三段走到未來機制的位置
        /// （三位被正義之躍跳的人到跳躍落點、兩位誘導往內走），再被未來的技能打死。
        /// 紫色無連線（角色 2）的影子沒有血量歸零的記錄：〔推論〕在正義之躍落地（208.67 讀條後約 1 秒）時倒下，移除時間照記錄。
        /// </summary>
        internal static readonly ShadowPath[] BetaShadowPaths =
        {
            new ShadowPath(216.66, 226.04, (195.97, 107.59f, 107.50f), (200.58, 107.26f, 117.54f), (216.44, 105.52f, 113.33f)), // 0 紫色誘導（記錄 MT）
            new ShadowPath(216.66, 226.04, (195.03, 93.46f, 107.50f), (202.73, 117.54f, 107.26f), (216.66, 112.35f, 105.12f)),  // 1 橘色誘導（H1）
            new ShadowPath(209.70, 219.22, (195.35, 103.78f, 107.35f), (200.22, 104.60f, 116.41f), (207.78, 82.44f, 107.26f)),  // 2 紫、無連線（D4）
            new ShadowPath(208.40, 218.04, (198.17, 89.65f, 107.32f), (200.67, 90.75f, 96.15f), (207.82, 112.96f, 105.24f)),    // 3 連帶（ST）
            new ShadowPath(207.29, 216.83, (195.35, 106.86f, 107.93f), (206.66, 106.65f, 89.59f)),                              // 4 紫、強制接近（D2）
            new ShadowPath(207.29, 216.83, (198.17, 92.73f, 107.93f), (202.23, 107.04f, 92.91f), (206.66, 117.54f, 107.26f)),   // 5 橘、強制接近（D3）
            new ShadowPath(206.08, 215.61, (195.97, 108.81f, 105.73f), (201.52, 92.91f, 107.04f), (205.36, 84.70f, 101.09f)),   // 6 紫、禁止接近（D1）
            new ShadowPath(207.33, 216.83, (196.60, 94.65f, 105.73f), (199.91, 99.99f, 109.97f), (206.89, 117.54f, 107.26f)),   // 7 橘、禁止接近（H2）
        };

        /// <summary>
        /// 每位隊員的影子要走哪一條α路線：同一個未來角色的人依小隊位置順序，對應記錄檔同角色的人（也依小隊位置順序）。
        /// </summary>
        internal static int[] AlphaShadowAssignment(AlphaRole[] roles)
        {
            var result = new int[PartySize];
            foreach (var role in roles.Distinct())
            {
                var slots = Enumerable.Range(0, PartySize).Where(slot => roles[slot] == role).ToArray();
                var paths = Enumerable.Range(0, PartySize).Where(index => AlphaShadowRoles[index] == role).ToArray();
                if (slots.Length != paths.Length)
                    throw new ArgumentException("未來觀測α的角色數量和記錄檔不同。", nameof(roles));
                for (var i = 0; i < slots.Length; i++)
                    result[slots[i]] = paths[i];
            }
            return result;
        }

        // ── 首領傷害（繁中服分支，2026-12-19；docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md）──
        // 勾選「首領傷害」時，P4 處理成功的人照 FF Logs 通關紀錄的比例扣血（TeaPreset.Incoming.cs）；失誤被打到的人照處罰（受傷加重、傷害降低、陣亡），
        // 不另外扣首領傷害；這一下就陣亡的人不扣。沒勾選時 TeaP4 不呼叫這裡，行為不變。

        /// <summary>
        /// P4 處理成功時要扣首領傷害的招式與 TeaP4 的呼叫點：TeaIncomingData.Abilities 裡 P4 的十招（同產生器 tools/fflogs/gen_tea_incoming.py 的 P4_NAMES）。
        /// Name 是 Enums.cs 的 ActionId 名稱（TeaP4 用 ActionId.Name 傳給首領傷害）；Shared：分攤（同 TeaIncomingData.SharedAbilities，資料是一人單吃的量，照人數分）。
        /// 不收的（產生器的 EXCLUDED_P4）：行動／靜止命令成功（0 傷害）、命令失敗與它的處罰、十字聖禮、拜火聖禮、神聖大審判的結算，
        /// 以及表外的逃逸之罪（只有失誤才會打到，照機制的處罰）；誓約神判 P4 幾乎 0 傷害〔FF Logs：中位數 &lt; 0.1%〕，資料裡的 18531 是 P3 的值，P4 不扣。
        /// 單元測試（TeaP4IncomingTests）檢查這張表和產生器、Enums.cs、資料、TeaP4 的呼叫點一致。
        /// </summary>
        internal static readonly (uint Id, string Name, bool Shared, string CallSite)[] IncomingAbilities =
        {
            (19083, "未命名_4A8B", false, "AddAutoAttacks：首領普攻，先判誅罰後有沒有換坦，再扣一仇"),
            (18572, "個體斷罪", false, "AddGuidanceRound、BetaGuidance：分散（每人一個範圍，同一刻的合成一組）"),
            (18573, "群體斷罪", true, "AddGuidanceRound、BetaGuidance：兩組分攤，每組各算一次"),
            (18528, "污名神判", false, "AddAlpha：污名神判"),
            (18530, "連帶神判", true, "AddAlpha、BetaPairsAndSolidarity：連帶分攤"),
            (18529, "重罰神判", false, "AddAlpha：重罰神判（三人各自單體）"),
            (18579, "加重誅罰_4893", true, "PunishmentStack：坦克分攤（每次加重誅罰三下）"),
            (18577, "誅罰", false, "ResolveBuster：只扣誅罰的目標"),
            (18565, "正義之躍", false, "BetaJumps：只扣被跳的人（出招的是分身，讀分身身上的狀態）"),
            (18580, "株连", true, "AddGrandJudgment：株連結算（全員分攤）"),
        };

        /// <summary>id 是不是 P4 處理成功時要扣首領傷害的招式（<see cref="IncomingAbilities"/>）。</summary>
        internal static bool IsIncomingAbility(uint id) => id != 0 && IncomingAbilities.Any(ability => ability.Id == id);

        /// <summary>首領傷害的一組命中：同一招、同一次結算打到的人。分攤的一組要整組一起交給首領傷害（人數照組內分），逐人交時每人會吃到整份。</summary>
        internal sealed class IncomingHitGroup
        {
            internal uint Id;
            internal int[] Slots;
            internal bool Shared;
        }

        /// <summary>
        /// 同一刻結算的範圍（招式、打到的人、是不是分攤）分成首領傷害的命中組：分攤一個範圍一組（群體斷罪兩組各算一次）；
        /// 分散同一招合成一組（個體斷罪每人一個範圍，打到的人都是自己吃自己的，不必分開）。同一組裡重複的人只算一次；
        /// 招式 0、不在 <see cref="IncomingAbilities"/> 裡的招式（例如誓約神判）、沒有打到人的範圍不收。順序照第一次出現的位置。
        /// </summary>
        internal static IReadOnlyList<IncomingHitGroup> IncomingGroups(IEnumerable<(uint Id, int[] Slots, bool Shared)> zones)
        {
            var groups = new List<IncomingHitGroup>();
            foreach (var zone in zones)
            {
                if (!IsIncomingAbility(zone.Id) || zone.Slots == null || zone.Slots.Length == 0)
                    continue;
                var merged = zone.Shared ? null : groups.FirstOrDefault(group => !group.Shared && group.Id == zone.Id);
                if (merged == null)
                    groups.Add(new IncomingHitGroup { Id = zone.Id, Slots = zone.Slots.Distinct().ToArray(), Shared = zone.Shared });
                else
                    merged.Slots = merged.Slots.Concat(zone.Slots).Distinct().ToArray();
            }
            return groups;
        }

        /// <summary>
        /// 這一下要不要扣這個人的首領傷害：處理成功的人扣；失誤被打到的人（mistaken：不該被打到、人數不足、同時被兩個範圍打到、致命）照處罰、不扣；
        /// 這一下就陣亡的人（dying：致命或身上還有同種受傷加重）不扣（同 TeaPreset.JudgeHits：機制判定失敗本來就會處罰的，不重複扣血）。
        /// </summary>
        internal static bool TakesIncoming(int slot, ICollection<int> dying, ICollection<int> mistaken)
            => !dying.Contains(slot) && !mistaken.Contains(slot);

        // 分攤的人數（IncomingTakes 的 Sharers）：判定前在範圍內還活著的都算，包括失誤被打到、不扣首領傷害的人，也包括這一下被判陣亡的人
        // （他們也站在分攤裡，一樣分走一份〔推論：遊戲的分攤照範圍內的人數分〕，見 TeaIncomingChoice.ShareCount）：例如株連八人裡一人因受傷加重陣亡，
        // 其他七人各扣 1/8。同 TeaPreset.JudgeHits、IncomingAfterJudged（P2、P3）。
        // 繁中服分支（2026-12-20，最終審查修正）：以前有 SharesIncoming 把這一下陣亡的人排除（各扣 1/7），註解卻寫「同 JudgeHits」，
        // 和 P2、P3 的規則不同；統一成判定前的人數，拿掉 SharesIncoming。

        // ── 範圍判定與首領傷害的分配（繁中服分支，2026-12-20，審查修正）──
        // 同一刻結算的範圍「誰失誤、誰陣亡、每一組要扣誰、分攤算幾人」原本寫在 TeaP4.ResolveZones、ApplyHits 裡，抽成下面的純函式
        // （ResolveZoneHits、IncomingTakes），TeaP4 呼叫、單元測試（TeaP4IncomingTests）用情境直接測。判定的順序與結果同原本。

        /// <summary>群體斷罪、連帶神判、株連、加重誅罰（分攤）的技能編號（同 Enums.cs 的 ActionId；這個檔案不參考 ActionId，單元測試檢查一致）。</summary>
        internal const uint GroupGuidanceAction = 18573, SolidarityAction = 18530, BindingAction = 18580, PunishmentStackAction = 18579;

        /// <summary>一個以隊員為中心的範圍（分散、分攤）的判定規則。TeaP4 的 Zone 帶著它（演出、訊息、應該進來的人另外放在 TeaP4）。</summary>
        internal sealed class ZoneRule
        {
            /// <summary>技能編號（首領傷害用；不在 <see cref="IncomingAbilities"/> 裡的不扣）。</summary>
            internal uint Action;
            /// <summary>範圍中心的隊員。</summary>
            internal int Owner;
            /// <summary>可以被打到的人；其他人被打到是失誤。null 表示誰都可以（分攤）。</summary>
            internal Func<int, bool> Allowed;
            /// <summary>分攤至少要幾人（0 為不限）。</summary>
            internal int Minimum;
            /// <summary>只有中心的人自己吃時發動懲罰全場技能（群體斷罪→逃逸之罪），那個人陣亡。</summary>
            internal bool SoloPenalty;
            /// <summary>吃的人數少於這個數時，吃到的人全部陣亡（規則 3，傷害遠超過血量）；0 為不判。</summary>
            internal int LethalBelow;
            /// <summary>分攤（首領傷害照組內人數分）。</summary>
            internal bool Shared;
        }

        /// <summary>分散：每人一個範圍，只有中心的人可以被打到，不分攤。</summary>
        internal static ZoneRule SpreadRule(uint action, int owner)
            => new ZoneRule { Action = action, Owner = owner, Allowed = slot => slot == owner };

        /// <summary>
        /// 分攤：至少 minimum 人；allowed 是可以吃的人（null＝誰都可以；加重誅罰只有坦克）。
        /// 繁中服分支（2026-12-18，使用者決定照攻略）：〔攻略：灰機〕群體斷罪只有一人吃時發動逃逸之罪（全場＋傷害降低），那個人陣亡。
        /// 繁中服分支（2026-12-19，稽核）：連帶神判（共約 8.6 萬〔攻略：灰機〕）一人吃；株連（共約 30～33 萬〔攻略：灰機〕，〔FF Logs〕全員分攤時
        /// 非坦克每人未減傷仍約 3.9 萬，已超過非坦克的血量約 2.9 萬）少任何一人〔推論〕：吃到的人陣亡（規則 3）。
        /// </summary>
        internal static ZoneRule StackRule(uint action, int owner, int minimum, Func<int, bool> allowed = null) => new ZoneRule
        {
            Action = action,
            Owner = owner,
            Minimum = minimum,
            Allowed = allowed,
            Shared = true,
            SoloPenalty = action == GroupGuidanceAction,
            LethalBelow = action == SolidarityAction ? 2 : action == BindingAction ? minimum : 0,
        };

        /// <summary>範圍判定的失誤種類（TeaP4 依種類組訊息）。</summary>
        internal enum ZoneFault
        {
            /// <summary>不該被打到的人被打到（被別人的分散打到、非坦克吃到加重誅罰）：失誤。</summary>
            NotAllowed,
            /// <summary>分攤只有中心的人自己吃，發動懲罰全場技能（群體斷罪）：陣亡。</summary>
            Solo,
            /// <summary>分攤人數少於 LethalBelow（連帶神判、株連）：吃到的人陣亡。</summary>
            TooFew,
            /// <summary>分攤人數不足 Minimum：失誤（受傷加重＋傷害降低）。</summary>
            Short,
            /// <summary>同時被兩個範圍打到：失誤。</summary>
            Double,
        }

        /// <summary>一組範圍的判定結果（<see cref="ResolveZoneHits"/>）。Zone 是規則的索引；Double 不屬於單一範圍，是 −1。</summary>
        internal sealed class ZoneHits
        {
            /// <summary>被打到的人（照第一次被打到的順序，不重複）。</summary>
            internal readonly List<int> Hit = new List<int>();
            /// <summary>失誤被打到的人與他的第一個失誤（之後的失誤不蓋掉）。</summary>
            internal readonly Dictionary<int, (ZoneFault Fault, int Zone)> Wrong = new Dictionary<int, (ZoneFault Fault, int Zone)>();
            /// <summary>這一下陣亡的人（規則 3）與原因（後面的範圍蓋掉前面的）。</summary>
            internal readonly Dictionary<int, (ZoneFault Fault, int Zone)> Lethal = new Dictionary<int, (ZoneFault Fault, int Zone)>();
            /// <summary>發動懲罰全場技能的範圍（照順序）。</summary>
            internal readonly List<int> PenaltyZones = new List<int>();
            /// <summary>人數不足（Solo、TooFew、Short）的範圍（照順序）：呼叫端回報應該進來卻沒進的人。</summary>
            internal readonly List<int> ShortZones = new List<int>();
            /// <summary>首領傷害的命中組（<see cref="IncomingGroups"/>；失誤、人數不足的範圍也收，誰扣誰不扣由 <see cref="IncomingTakes"/> 決定）。</summary>
            internal IReadOnlyList<IncomingHitGroup> Incoming = new IncomingHitGroup[0];
        }

        /// <summary>
        /// 同一刻結算的一組範圍：participants[i] 是第 i 個範圍打到的人（null＝這個範圍略過，例如中心的人已陣亡；比 zones 短的部分也當作略過）。
        /// 順序：逐一範圍，先記不該被打到的人；一人吃發動懲罰（陣亡）、人數少於 LethalBelow（陣亡）時這個範圍到此為止，
        /// 否則人數不足 Minimum 的人記為失誤；最後被兩個以上範圍打到的人記為失誤。每個人只記第一個失誤；陣亡的另外記在 Lethal。
        /// </summary>
        internal static ZoneHits ResolveZoneHits(IReadOnlyList<ZoneRule> zones, IReadOnlyList<int[]> participants)
        {
            var result = new ZoneHits();
            var counts = new Dictionary<int, int>();
            var incoming = new List<(uint Id, int[] Slots, bool Shared)>();
            for (var i = 0; i < zones.Count && i < participants.Count; i++)
            {
                var slots = participants[i];
                if (slots == null)
                    continue;
                var zone = zones[i];
                incoming.Add((zone.Action, slots, zone.Shared));
                foreach (var slot in slots)
                {
                    if (counts.TryGetValue(slot, out var count))
                        counts[slot] = count + 1;
                    else
                    {
                        counts[slot] = 1;
                        result.Hit.Add(slot);
                    }
                    if (zone.Allowed != null && !zone.Allowed(slot) && !result.Wrong.ContainsKey(slot))
                        result.Wrong[slot] = (ZoneFault.NotAllowed, i);
                }
                if (zone.SoloPenalty && zone.Minimum >= 2 && slots.Length == 1)
                {
                    result.Lethal[slots[0]] = (ZoneFault.Solo, i);
                    result.PenaltyZones.Add(i);
                    result.ShortZones.Add(i);
                    continue;
                }
                if (zone.LethalBelow > 0 && slots.Length < zone.LethalBelow)
                {
                    foreach (var slot in slots)
                        result.Lethal[slot] = (ZoneFault.TooFew, i);
                    result.ShortZones.Add(i);
                    continue;
                }
                if (zone.Minimum > 0 && slots.Length < zone.Minimum)
                {
                    foreach (var slot in slots)
                        if (!result.Wrong.ContainsKey(slot))
                            result.Wrong[slot] = (ZoneFault.Short, i);
                    result.ShortZones.Add(i);
                }
            }
            foreach (var slot in result.Hit)
                if (counts[slot] > 1 && !result.Wrong.ContainsKey(slot))
                    result.Wrong[slot] = (ZoneFault.Double, -1);
            result.Incoming = IncomingGroups(incoming);
            return result;
        }

        /// <summary>首領傷害的一組要扣誰（<see cref="IncomingTakes"/>）。</summary>
        internal sealed class IncomingTake
        {
            internal uint Id;
            internal bool Shared;
            /// <summary>算進分攤人數的人：這一組裡判定前還活著的人（失誤被打到的、這一下被判陣亡的也算，見 <see cref="IncomingTakes"/> 上方的說明）。</summary>
            internal int[] Sharers;
            /// <summary>要扣首領傷害的人：Sharers 裡處理成功的人（<see cref="TakesIncoming"/>）。</summary>
            internal int[] Takers;
            /// <summary>
            /// 每人扣單吃量的 1/ShareCount（TeaIncomingChoice.ShareCount；分散與單體是 1）。TeaP4.ApplyHits 把 Sharers、Takers 交給 JudgeHits，
            /// JudgeHits 再用同樣的人數（扣的人 Takers、分攤的人 Sharers）呼叫 IncomingHit，算出來的人數和這裡相同。
            /// </summary>
            internal int ShareCount;
        }

        /// <summary>
        /// 首領傷害的命中組各要扣誰、分攤算幾人：mistaken 是失誤被打到的人（不扣、照處罰），dying 是這一下陣亡的人（不扣，但算人數，見上方的說明），
        /// alive 判斷之前就已陣亡的人（不算）。groups 是 null 時是空的。
        /// </summary>
        internal static IReadOnlyList<IncomingTake> IncomingTakes(IReadOnlyList<IncomingHitGroup> groups, ICollection<int> mistaken, ICollection<int> dying,
            Func<int, bool> alive)
        {
            var takes = new List<IncomingTake>();
            if (groups == null)
                return takes;
            foreach (var group in groups)
            {
                var sharers = group.Slots.Distinct().Where(alive).ToArray();
                var takers = sharers.Where(slot => TakesIncoming(slot, dying, mistaken)).ToArray();
                takes.Add(new IncomingTake
                {
                    Id = group.Id,
                    Shared = group.Shared,
                    Sharers = sharers,
                    Takers = takers,
                    ShareCount = TeaIncomingChoice.ShareCount(group.Id, group.Shared, takers.Length, sharers.Length),
                });
            }
            return takes;
        }

        // ── 首領血量的關鍵時間（不扣血，只供參考）──
        // 〔記錄檔〕完美亞歷山大 7,535,109：654 秒 88.6%、697 秒 77.4%、740 秒 68.9%、811 秒 51.4%、850 秒 47.8%、900 秒 33.1%、
        // 943 秒 16.1%、961 秒 8.6%、981 秒 3.0%，時間切時剩 97,381（1.29%）。可選中約 315 秒，需要約 23,900 DPS 才打得完。
    }
}
