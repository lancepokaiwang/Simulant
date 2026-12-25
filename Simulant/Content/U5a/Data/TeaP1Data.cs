using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P1（有生命活水）與轉場「限制器減檔」的時間、站位與幾何（繁中服分支新增，2026-12-16）。
    /// 只用 System.Numerics，不依賴遊戲，單元測試直接連結這個檔（Simulant.Tests/TeaP1DataTests.cs）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔，時間取第 6 次開怪（完整的一場），位置取第 1、2、3、4、6、7 次的規範化平均：
    ///   P1 把「缺少龍捲的方位」M 轉到正南；限制器減檔把隊伍先走的那一端 a 轉到正北（角度一律從北順時針）。
    /// 座標：x 往東、y 往南；面向（heading）0 是南、π/2 是東；方位角（compass）0 是北、90 是東。
    /// </summary>
    internal static class TeaP1Data
    {
        internal static readonly Vector2 Center = new Vector2(100, 100);

        // ── 方位與座標 ──

        /// <summary>方位角（度，0 北、順時針）與半徑 → 相對場地中心的位移。</summary>
        internal static Vector2 Offset(double compass, double radius)
        {
            var rad = compass * Math.PI / 180;
            return new Vector2((float)(radius * Math.Sin(rad)), (float)(-radius * Math.Cos(rad)));
        }

        /// <summary>方位角與半徑 → 場地座標。</summary>
        internal static Vector2 Polar(double compass, double radius) => Center + Offset(compass, radius);

        /// <summary>相對中心的方位角（0～360 度）。</summary>
        internal static double CompassOf(Vector2 position)
        {
            var d = position - Center;
            return Normalize(Math.Atan2(d.X, -d.Y) * 180 / Math.PI);
        }

        internal static double Normalize(double degrees)
        {
            var value = degrees % 360;
            return value < 0 ? value + 360 : value;
        }

        /// <summary>兩個方位角的夾角（0～180 度）。</summary>
        internal static double AngleBetween(double a, double b)
        {
            var diff = Math.Abs(Normalize(a) - Normalize(b));
            return diff > 180 ? 360 - diff : diff;
        }

        /// <summary>相對中心的位移順時針（從北往東）轉 degrees 度。</summary>
        internal static Vector2 Rotate(Vector2 offset, double degrees)
        {
            var rad = degrees * Math.PI / 180;
            var cos = (float)Math.Cos(rad);
            var sin = (float)Math.Sin(rad);
            return new Vector2(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
        }

        /// <summary>規範化座標（以「基準方位在 baseCanonCompass」為準的相對中心位移）→ 場地座標，基準方位實際在 baseCompass。</summary>
        internal static Vector2 FromCanon(Vector2 canon, double baseCompass, double baseCanonCompass)
            => Center + Rotate(canon, baseCompass - baseCanonCompass);

        internal static Vector2 ToCanon(Vector2 world, double baseCompass, double baseCanonCompass)
            => Rotate(world - Center, baseCanonCompass - baseCompass);

        /// <summary>遊戲的面向：從 from 看 to（0 南、π/2 東）。</summary>
        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);

        /// <summary>方位角 → 從中心往外看的遊戲面向。</summary>
        internal static float OutwardHeading(double compass)
        {
            var rad = compass * Math.PI / 180;
            return (float)Math.Atan2(Math.Sin(rad), -Math.Cos(rad));
        }

        // ── 幾何判定（只看中心點，同 ActionArea.Contains）──

        internal static bool InCircle(Vector2 origin, Vector2 point, float radius) => Vector2.DistanceSquared(origin, point) <= radius * radius;

        /// <summary>扇形：頂點 origin、面向 heading、半徑 radius、完整張角 fullAngle 度。</summary>
        internal static bool InCone(Vector2 origin, float heading, Vector2 point, float radius, float fullAngle)
        {
            var d = point - origin;
            var length = d.Length();
            if (length > radius)
                return false;
            if (length < 1e-4f)
                return true;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            var cos = Vector2.Dot(d, forward) / length;
            return cos >= Math.Cos(fullAngle / 2 * Math.PI / 180) - 1e-6;
        }

        /// <summary>矩形：從 origin 往 heading 延伸 length、寬 width。</summary>
        internal static bool InRectangle(Vector2 origin, float heading, Vector2 point, float length, float width)
        {
            var d = point - origin;
            var forward = new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));
            var along = Vector2.Dot(d, forward);
            var side = d.X * forward.Y - d.Y * forward.X;
            return along >= 0 && along <= length && Math.Abs(side) <= width / 2;
        }

        /// <summary>離 from 最近的人的索引（null 表示已陣亡或不存在）；沒有人時 -1。</summary>
        internal static int Nearest(Vector2 from, IReadOnlyList<Vector2?> positions)
        {
            var best = -1;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < positions.Count; i++)
            {
                if (!positions[i].HasValue)
                    continue;
                var distance = Vector2.DistanceSquared(from, positions[i].Value);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }
            return best;
        }

        // ── 隊員走位的模型 ──

        /// <summary>假隊員的跑速（原作者 RunSpeed 60＝每秒 6 米）。</summary>
        internal const double RunSpeed = 6;
        /// <summary>比預定到位時間早到的秒數〔自訂〕。</summary>
        internal const double MoveLead = 0.3;

        /// <summary>走位的一個點：At 秒時要在 Offset（相對中心；Canonical 時是規範化座標）。</summary>
        internal struct PathPoint
        {
            internal PathPoint(double at, Vector2 offset, bool canonical, float spread = 0.5f, bool dodge = false)
            {
                At = at;
                Offset = offset;
                Canonical = canonical;
                Spread = spread;
                Dodge = dodge;
            }

            internal double At { get; }
            internal Vector2 Offset { get; }
            internal bool Canonical { get; }
            /// <summary>到位時的隨機範圍半徑。</summary>
            internal float Spread { get; }
            /// <summary>這一點是「閃開看得到的萬變水波」：實際位置在出發時依扇形的方向重算（Offset 是記錄檔的位置，只用來算出發時間）。</summary>
            internal bool Dodge { get; }
        }

        /// <summary>從 from（prevAt 秒時到位）走到 to（at 秒時到位）的出發時間：以跑速直線走，比預定早 MoveLead 秒到，不早於上一點。</summary>
        internal static double Departure(double prevAt, Vector2 from, double at, Vector2 to)
            => Math.Max(prevAt, at - Vector2.Distance(from, to) / RunSpeed - MoveLead);

        /// <summary>依 <see cref="Departure"/> 的模型，走位在時間 t 的位置（各點已換成同一個座標系）。</summary>
        internal static Vector2 PositionAt(IReadOnlyList<(double At, Vector2 Position)> path, double t)
        {
            if (path.Count == 0)
                throw new ArgumentException("走位不能是空的。", nameof(path));
            var position = path[0].Position;
            for (var i = 1; i < path.Count; i++)
            {
                var from = path[i - 1];
                var to = path[i];
                var depart = Departure(from.At, from.Position, to.At, to.Position);
                if (t <= depart)
                    return from.Position;
                var travel = Vector2.Distance(from.Position, to.Position) / RunSpeed;
                if (travel > 0 && t < depart + travel)
                    return Vector2.Lerp(from.Position, to.Position, (float)((t - depart) / travel));
                position = to.Position;
            }
            return position;
        }

        // ── P1 時間（零點＝開怪）〔記錄檔〕第 6 次 ──

        /// <summary>開怪前有生命活水的位置與面向（−21.09 生成在 (100,85)，面向南）。</summary>
        internal static readonly Vector2 LiquidSpawn = new Vector2(100, 85);
        /// <summary>MT 把活水拉到的位置（1.38～2.94 從 (100,86.2) 走到這裡，之後面向北）。</summary>
        internal static readonly Vector2 LiquidOpening = new Vector2(99.96f, 98.22f);
        /// <summary>MT 開怪時對活水用挑釁（0.4～0.6）。</summary>
        internal const double MtProvokeLiquidAt = 0.5;

        /// <summary>有生命活水的普攻（4978，打 MT）。</summary>
        internal static readonly double[] LiquidAutoAttacks =
            { 4.15, 7.18, 10.22, 13.26, 20.31, 23.35, 27.42, 30.46, 33.50, 36.53, 39.57, 42.61, 45.64, 48.68, 51.72, 54.75, 57.79, 60.83, 63.87 };
        /// <summary>活水之手的普攻（4979，打當下的仇恨目標；37.65 那一下和流體強襲同時，略過）。</summary>
        internal static readonly double[] HandAutoAttacks = { 27.51, 30.55, 34.61, 43.72, 46.76, 49.80, 52.83, 55.87, 58.91, 61.95, 64.98 };

        /// <summary>流體擺動（活水的順劈，打 MT）。</summary>
        internal static readonly double[] FluidSwingAt = { 11.25, 37.56, 56.67 };
        /// <summary>流體強襲（手的順劈，打仇恨目標：37.65 MT、56.90 ST）。</summary>
        internal static readonly double[] FluidStrikeAt = { 37.65, 56.90 };
        /// <summary>水屬性耐性大幅降低（401）的秒數：順劈與看不見的萬變水波都給 3.96 秒。</summary>
        internal const float WaterVulnerabilitySeconds = 3.96f;

        internal const double DownpourCastAt = 15.35;
        /// <summary>傾瀉的讀條：記錄檔 3.7 秒（技能表 4.0），生效 19.33。</summary>
        internal const float DownpourCast = 3.7f;
        internal const double DownpourAt = 19.33;

        /// <summary>活水之手（分一半血）與三個活水之怒（龍捲）出現。</summary>
        internal const double SplitAt = 20.46;
        /// <summary>活水連續 8 次 SetAnimationState(0,1)（20.49～20.80，用途不明，模擬只送一次）。</summary>
        internal const double SplitAnimationAt = 20.49;
        /// <summary>手出現後治療仇恨讓手先打 H1（21.19）、再打 H2（22.16）。</summary>
        internal const double HandTargetsH2At = 22.16;

        /// <summary>ST 挑釁手（22.3～23.8），把手拉到 M−128°、r 11.3（規範化 (9.1,−6.8)），27.55 停下。</summary>
        internal const double StProvokeHandAt = 22.5;
        internal static readonly Vector2 HandDrag1Target = new Vector2(9.1f, -6.8f);
        /// <summary>MT 把活水拉到 M、r 13.9（24.2～28.4）。</summary>
        internal static readonly Vector2 LiquidDrag1Target = new Vector2(0.1f, 14.2f);
        /// <summary>手的訊號（SetModelState 0x14＋SetAnimationState(0,1)）＝要和活水疊在一起〔BossMod〕；35.46 結束。</summary>
        internal const double HandSignalAt = 30.46;
        internal const double HandSignalEndAt = 35.46;
        /// <summary>MT 挑釁手（30.7～32.5），31.57～34.70 把手帶到活水旁（規範化 (0.7,13.9)）。</summary>
        internal const double MtProvokeHandAt = 31.0;
        internal static readonly Vector2 HandDrag2Target = new Vector2(0.7f, 13.9f);
        /// <summary>MT 開無敵（六場 33.31～35.10；第 6 次 34.52 行屍走肉）。</summary>
        internal const double MtInvulnerabilityAt = 34.52;
        /// <summary>離別之手（全體；活水與手疊在一起時傷害 0～941）。</summary>
        internal const double HandOfPartingAt = 35.55;
        /// <summary>
        /// 離別之手時活水與手的距離超過這個值就算沒疊好〔推論〕：記錄檔六場都疊在一起（第 6 次相距 0.85 米），
        /// 沒有分開的例子；取 5 米（兩個首領的碰撞圈明顯分開）。
        /// </summary>
        internal const float HandOfPartingMaxDistance = 5;

        /// <summary>龍捲面向當下最近的人（33.45）、讀看得到的萬變水波 49B5（33.54，讀條 2.7），36.53 生效。</summary>
        internal const double CascadeFaceAt = 33.45;
        internal const double CascadeCastAt = 33.54;
        internal const float CascadeCast = 2.7f;
        internal const double CascadeAt = 36.53;
        /// <summary>看不見的萬變水波 49B6：38.59 面向當下最近的人，38.64 生效。</summary>
        internal const double HiddenCascadeFaceAt = 38.59;
        internal const double HiddenCascadeAt = 38.64;
        /// <summary>萬變水波的扇形：30°、射程 40〔遊戲資料〕〔BossMod〕。</summary>
        internal const float CascadeRadius = 40;
        internal const float CascadeAngle = 30;
        /// <summary>MT 的死而不僵在 38.37 出現、41.13 被補滿解除（相隔 2.76 秒）。</summary>
        internal const double WalkingDeadClearsAfter = 2.76;

        /// <summary>狩獵人偶：33.35 生成、34.52 可選中；固定在 r 7、方位 337.5°、247.5°、157.5°、67.5°。</summary>
        internal const double DollSpawnAt = 33.35;
        internal const double DollTargetableAt = 34.52;
        internal static readonly double[] DollCompass = { 337.5, 247.5, 157.5, 67.5 };
        internal const float DollRadius = 7;
        /// <summary>污染蒸氣（人偶的圓形，半徑 8＋人偶半徑 0.8），給光性爆雷 1 層、4.96 秒。</summary>
        internal static readonly double[] VaporAt = { 39.62, 50.25, 60.88 };
        internal const float VaporStatusSeconds = 4.96f;
        /// <summary>
        /// 光性爆雷的層數（狀態參數）。
        /// 繁中服分支（2026-12-19，使用者回報光性爆雷的圖示不對）：原本沒給參數（0），客戶端顯示成寫著「STAS／STAC」的預留圖示。
        /// 〔記錄檔〕26 行的層數欄都是 01；38 行的狀態清單寫成 0102C2（參數 1）；37 行的狀態項後面的層數欄也是 01。
        /// 〔遊戲資料〕Status 0x2C2 的 MaxStacks 是 4，圖示 218121～218124 對應 1～4 層，218120 是預留圖示。
        /// 「圖示＝Icon＋層數−1」是〔推論〕：給 0 層剛好落在 218120；U7a 血印給 0 時的錯誤圖示（217585−1）也是同一張預留圖。
        /// </summary>
        internal const ushort VaporStatusStacks = 1;

        internal const double HandOfPainCastAt = 39.75;
        internal const float HandOfPainCast = 2.7f;
        internal const double HandOfPainAt = 42.74;

        /// <summary>兩個龍捲放填充水壓（41.58），42.10 各生成一個栓塞（面向當下活水的位置）。</summary>
        internal const double FillAt = 41.58;
        internal const double EmbolusSpawnAt = 42.10;
        /// <summary>栓塞生成後 5.15 秒開始直線前進，約每秒 1.95 米，走到場邊消失。</summary>
        internal const double EmbolusMoveDelay = 5.15;
        internal const double EmbolusSpeed = 1.95;
        /// <summary>碰到栓塞的距離〔推論〕：栓塞半徑 1.0〔記錄檔〕加 0.5；記錄檔沒有人碰到。</summary>
        internal const float EmbolusContact = 1.5f;
        /// <summary>栓塞的半徑〔記錄檔〕：碰到活水或手的判定用（加上首領的半徑）。</summary>
        internal const float EmbolusRadius = 1.0f;

        /// <summary>第二次移動：MT 把活水（49.3～51.8）與手（47.3～51.8）帶到 M+45°。</summary>
        internal static readonly Vector2 LiquidDrag3Target = new Vector2(-12.06f, 12.06f);
        internal static readonly Vector2 HandDrag3Target = new Vector2(-14.07f, 11.39f);
        /// <summary>ST 再挑釁手（53.1～55.2）。</summary>
        internal const double StProvokeHand2At = 53.5;

        /// <summary>
        /// 有生命活水血量歸零的時間（第 6 次 65.56；六場 64.43～69.19）。
        /// 依輸出扣血以外的情況照這個時間倒下（見 <see cref="DefeatThreshold"/>）。
        /// </summary>
        internal const double LogDefeatAt = 65.56;

        // 慢場以 cactbot TEA 時間線的最後一次傾瀉 49B3 為界，與玩家的擊殺紀錄分開。
        internal const double EnrageAt = 142.1;
        internal const float EnrageCast = 8;
        internal static double TransitionDelay(double defeatAt) => Math.Max(0, defeatAt - LogDefeatAt);
        internal static bool EnrageFailed(double time, bool defeated) => !defeated && time >= EnrageAt;
        internal static readonly double[] LatePain = { 70, 89.1, 109, 129.3 };
        internal static readonly double[] LateSplash = { 81.1, 127.4 };
        internal static readonly double[] LateWaves = { 69.8, 107.0 };
        /// <summary>
        /// 記錄檔倒下的時間到了、血量剩不到這個比例就當作倒下〔推論〕：
        /// 扣血資料（TeaDamageData.LivingLiquid）只算到 65.52，加上分給手的一半，算到這時還剩約 0.44% 的血（資料的誤差，記錄檔裡活水確實在 65.56 歸零）。
        /// 取 0.7%，比資料的誤差多一點；依輸出扣血時打得比記錄檔少超過這個量仍會 DPS 檢查失敗。
        /// </summary>
        internal const double DefeatThreshold = 0.007;
        /// <summary>倒下後：巡航驅逐者喊話 +0.04、栓塞消失 +0.5、手／龍捲／人偶消失 +0.95（記錄檔 +0.76～1.14）、活水消失 +9.5。</summary>
        internal const double LineAfterDefeat = 0.04;
        internal const double EmbolusVanishAfterDefeat = 0.5;
        internal const double AddsVanishAfterDefeat = 0.95;
        internal const double LiquidVanishAfterDefeat = 9.5;

        /// <summary>
        /// 龍捲底下的水窪（場地物件 1E9998）〔記錄檔〕：分身時在三個龍捲的位置生成（第 6 次 20.34），
        /// 活水倒下後約 +0.3 開始淡出、+3.1 刪除（第 6 次 65.56 倒下、68.68 刪除；第 1、3 次同樣約 3.1 秒）。沒有範圍傷害。
        /// </summary>
        internal const uint PuddleBase = 0x1E9998;
        internal const double PuddleRemoveAfterDefeat = 3.1;
        /// <summary>水窪用的場地物件槽位（0～39；P4 的籠子用 30～37）〔自訂〕。</summary>
        internal const byte PuddleEObjIndex = 24;
        /// <summary>
        /// 水窪的數量（三個龍捲各一個，槽位 <see cref="PuddleEObjIndex"/> 起連續）。
        /// 繁中服分支（2026-12-19）：審查時從 TeaP1 的陣列長度抽出來，讓單元測試檢查絕 亞歷山大殲滅戰各階段的場地物件槽位不重疊（原本測試寫死 3）。
        /// </summary>
        internal const int PuddleCount = 3;

        // ── 龍捲 ──

        /// <summary>龍捲離中心的距離（記錄檔 (100±15,100) 或 (100±10.61,100±10.61)）。</summary>
        internal const float TornadoRadius = 15;

        /// <summary>M（缺少龍捲的方位，0～7：0 北、1 東北……7 西北）的方位角。</summary>
        internal static double MissingCompass(int missing) => Normalize(missing * 45.0);

        /// <summary>三個龍捲的方位角：M−90°、M+180°、M+90°（從北順時針）。</summary>
        internal static double[] TornadoCompass(int missing)
        {
            var m = MissingCompass(missing);
            return new[] { Normalize(m - 90), Normalize(m + 180), Normalize(m + 90) };
        }

        /// <summary>從三個龍捲的位置找出 M（給測試對照記錄檔用）。</summary>
        internal static int MissingFrom(IReadOnlyList<Vector2> tornadoes)
        {
            for (var missing = 0; missing < 8; missing++)
            {
                var expected = TornadoCompass(missing);
                if (tornadoes.All(t => expected.Any(c => AngleBetween(c, CompassOf(t)) < 5)))
                    return missing;
            }
            return -1;
        }

        /// <summary>P1 的規範化座標（M 在正南）→ 場地座標。</summary>
        internal static Vector2 P1World(Vector2 canon, int missing) => FromCanon(canon, MissingCompass(missing), 180);

        internal static Vector2 P1Canon(Vector2 world, int missing) => ToCanon(world, MissingCompass(missing), 180);

        /// <summary>
        /// 閃開看得到的萬變水波：以龍捲為圓心、維持和龍捲的距離，把位置轉到扇形中線外 degrees 度，往 towards（M）那一側轉。
        /// 記錄檔裡 H1、D4 各往內側移約 2.7 米（偏離扇形中線 17～19°）；模擬多轉一點留餘裕〔自訂〕。
        /// </summary>
        internal static Vector2 DodgeFan(Vector2 tornado, float fanHeading, float distance, Vector2 towards, double degrees = DodgeDegrees)
        {
            var rad = degrees * Math.PI / 180;
            Vector2 At(double heading) => tornado + new Vector2((float)(distance * Math.Sin(heading)), (float)(distance * Math.Cos(heading)));
            var left = At(fanHeading + rad);
            var right = At(fanHeading - rad);
            return Vector2.DistanceSquared(left, towards) <= Vector2.DistanceSquared(right, towards) ? left : right;
        }

        internal const double DodgeDegrees = 30;

        /// <summary>
        /// P1 各隊員的走位〔記錄檔〕：分身前用場地座標（相對中心，活水在中心偏北、面向北），之後用規範化座標（M 在正南）。
        /// 以六場平均為基礎，坦克引導點依首領半徑與場邊調整。
        /// H1、D4 的 Dodge 點在出發時依實際的扇形方向重算。
        /// </summary>
        internal static IReadOnlyList<PathPoint> P1Path(int slot) => P1Paths[slot];

        private static PathPoint W(double at, float x, float y, float spread = 0.4f) => new PathPoint(at, new Vector2(x - 100, y - 100), false, spread);
        private static PathPoint C(double at, float x, float y, float spread = 0.4f) => new PathPoint(at, new Vector2(x, y), true, spread);
        private static PathPoint Dodge(double at, float x, float y) => new PathPoint(at, new Vector2(x, y), true, 0.2f, dodge: true);

        /// <summary>開怪前的站位（−1 秒，南邊入口附近）。</summary>
        internal static readonly Vector2[] PrePull =
        {
            new Vector2(100.0f, 110.5f), new Vector2(100.0f, 111.7f), new Vector2(99.9f, 115.5f), new Vector2(101.0f, 113.7f),
            new Vector2(99.9f, 112.5f), new Vector2(101.7f, 110.3f), new Vector2(97.7f, 112.4f), new Vector2(99.8f, 105.4f),
        };

        // 與 UpdateBossFollow 的停距一致。記錄中的座標是首領中心；坦克還要多走一段，
        // 但必須在半徑 20 的電網內，保留抽點、移動誤差及順劈轉向空間。
        internal const float LiquidRadius = 3.5f, HandRadius = 1.6f;
        private const float TankLimit = 19.2f;
        private static Vector2 Lead(Vector2 boss, Vector2 direction, float radius)
        {
            var point = boss + Vector2.Normalize(direction) * (radius + 2.5f);
            return point.Length() > TankLimit ? Vector2.Normalize(point) * TankLimit : point;
        }

        internal static PathPoint[] TankPath(int slot, float radius)
        {
            if (slot == 0)
            {
                if (!(radius > 0)) radius = LiquidRadius;
                var opening = Lead(LiquidOpening - Center, Vector2.UnitY, radius);
                var outer = Lead(LiquidDrag1Target, Vector2.UnitY, radius);
                var finish = Lead(LiquidDrag3Target, new Vector2(-5, -3.4f), radius);
                return new[]
                {
                    // 先停在活水落點南側，再穿到北側讓第一刀背對人群。
                    new PathPoint(1.45, opening, false, 0.1f), W(4.5, 99.9f, 95.4f, 0.2f),
                    // 暫時靠近手，挑釁後退到原位。兩隻一仇相同但停距不同。
                    new PathPoint(28, outer, true, 0.1f),
                    C(30.4, 2.5f, 14.4f, 0.1f), C(MtProvokeHandAt + 0.15, 2.5f, 14.4f, 0.1f),
                    new PathPoint(32.5, outer, true, 0.1f), new PathPoint(47, outer, true, 0.1f),
                    // 沿外圈繞開栓塞的直線，不切過場中。最後一刀朝外，與手的朝內順劈分開。
                    C(49.25, -10.2f, 15.6f, 0.1f), new PathPoint(51.3, finish, true, 0.1f),
                };
            }
            if (slot != 1) throw new ArgumentOutOfRangeException(nameof(slot));
            if (!(radius > 0)) radius = HandRadius;
            var split = Lead(HandDrag1Target, HandDrag1Target, radius);
            var inside = Lead(HandDrag3Target, new Vector2(0.7f, -1), radius);
            return new[]
            {
                W(4.5, 99.8f, 100.6f, 0.3f),
                C(26, 7, -5.5f, 0.2f), new PathPoint(28, split, true, 0.1f),
                C(30, 7.8f, -5.5f, 0.2f), C(33.9, -0.4f, 13.3f, 0.3f),
                C(35, -2.8f, 15.2f, 0.3f), C(47, -3.1f, 15.3f, 0.3f),
                C(51, -6.9f, 14.5f, 0.3f), C(53, -10.7f, 9.8f, 0.3f),
                new PathPoint(55, inside, true, 0.1f),
            };
        }

        private static readonly PathPoint[][] P1Paths =
        {
            TankPath(0, LiquidRadius),
            TankPath(1, HandRadius),
            // H1：活水南側；分身後去 M−90° 的龍捲靠 M 那一側（M−67°、r 19）引導兩道萬變水波，39.5 起回組內。
            new[]
            {
                W(4.0, 100.1f, 109.0f), W(8.0, 100.1f, 107.0f), W(15.0, 100.1f, 105.4f), W(19.3, 100.2f, 103.6f),
                C(26.0, 8.4f, 7.8f), C(29.5, 17.5f, 7.5f, 0.2f), C(34.0, 17.5f, 7.5f, 0.2f),
                Dodge(35.6, 15.2f, 8.4f), Dodge(38.8, 15.2f, 8.4f),
                C(39.5, 12.1f, 10.8f), C(40.5, 8.4f, 12.8f), C(42.0, 1.0f, 15.9f), C(43.5, -4.3f, 16.5f), C(45.0, -6.3f, 16.0f),
                C(49.0, -9.7f, 15.2f), C(55.0, -10.6f, 14.8f),
            },
            // H2：活水南側；分身後在組內（M 附近、r 12～16），47 起往 M+45°。
            new[]
            {
                W(4.0, 100.1f, 107.3f), W(8.0, 100.1f, 106.3f),
                C(28.0, -2.8f, 7.7f), C(29.5, -4.4f, 10.4f), C(33.4, -5.2f, 14.0f), C(47.0, -5.2f, 14.0f),
                C(49.0, -8.0f, 15.0f), C(55.0, -8.7f, 15.4f),
            },
            // D1：活水背後近戰；分身後在組內打活水。
            new[]
            {
                W(4.0, 99.5f, 100.4f, 0.3f), W(8.0, 96.6f, 99.7f, 0.3f), W(15.0, 99.6f, 100.8f, 0.3f),
                C(28.0, -0.1f, 8.2f), C(31.0, -1.1f, 12.7f, 0.3f), C(38.0, -2.9f, 13.5f, 0.3f), C(47.0, -2.9f, 13.5f, 0.3f),
                C(49.0, -8.5f, 14.5f), C(55.0, -10.7f, 14.7f),
            },
            // D2：活水背後近戰（側邊）；分身後在組內。
            new[]
            {
                W(4.5, 102.9f, 99.3f, 0.3f), W(11.5, 101.0f, 101.7f, 0.3f),
                C(28.0, -4.7f, 9.3f), C(31.0, -4.3f, 14.2f), C(33.4, -5.3f, 15.3f, 0.3f), C(47.0, -5.3f, 15.3f, 0.3f),
                C(49.0, -8.5f, 15.5f), C(55.0, -9.4f, 14.7f),
            },
            // D3：活水南側；分身後去 M+146°、r 13.7 引導對面龍捲的看得到的扇形，之後跑回組內前方，讓看不見的那一道從自己身上穿過整組。
            // 繁中服分支（2026-12-18）：六場平均的路線在 38.2～38.8 停在 (−0.5, 6)，那裡一定同時在兩隻人偶的污染蒸氣圈內，
            // 加上光性爆雷 2 層的規則後，39.62 的污染蒸氣會炸死全隊。〔記錄檔〕實戰的 D3 是 38.6 經過離中心約 5 米、39.3 已到 r≈10.6，
            // 判定時只在一個圈內；模擬有判定延遲與起步延遲，追不上這麼緊的時間，所以改成提早 1.2 秒出發、直接停在 M 方向 r 11.2
            // （不論場地方向都只在一個圈內，仍是離對面龍捲最近的人）〔自訂〕。
            new[]
            {
                W(4.0, 100.0f, 104.1f), W(11.0, 100.1f, 103.0f), W(15.0, 100.0f, 102.0f),
                C(26.0, -6.8f, -9.1f), C(28.0, -7.6f, -11.3f, 0.2f), C(33.8, -7.6f, -11.3f, 0.2f),
                C(37.3, 0.0f, 11.2f, 0.2f), C(38.8, 0.0f, 11.2f, 0.2f),
                C(40.5, -2.9f, 15.0f), C(42.0, -4.8f, 16.7f), C(49.0, -9.0f, 15.6f), C(55.0, -9.8f, 15.2f),
            },
            // D4：活水背後；分身後去 M+90° 的龍捲靠 M 那一側（M+66°、r 19）引導兩道萬變水波，39 起回組內。
            new[]
            {
                W(4.0, 100.0f, 100.3f, 0.3f), W(8.0, 99.4f, 101.4f, 0.3f), W(11.0, 99.1f, 101.8f, 0.3f),
                C(29.5, -8.1f, 6.0f), C(31.5, -17.4f, 7.6f, 0.2f), C(34.0, -17.4f, 7.6f, 0.2f),
                Dodge(35.6, -15.4f, 8.9f), Dodge(38.8, -15.4f, 8.9f),
                C(42.0, -11.5f, 13.3f), C(43.5, -11.3f, 13.8f), C(55.0, -10.4f, 15.2f),
            },
        };

        /// <summary>「從哪裡開始」選萬變水波時（19.4 秒）各隊員的位置（場地座標）。</summary>
        internal static Vector2 P1SectionStart(int slot)
            => Center + P1Paths[slot].Where(point => !point.Canonical).Last().Offset;

        /// <summary>規範化的萬變水波目標：記錄檔每一場都由 H1（M−90°）、D3（M+180°）、D4（M+90°）引導。三個龍捲依 <see cref="TornadoCompass"/> 的順序。</summary>
        internal static readonly int[] CascadeBaits = { 2, 6, 7 };

        /// <summary>
        /// 栓塞的終點：從龍捲（start）朝生成當下活水的位置（toward）直線前進，走到離中心 arenaRadius 的場邊。
        /// </summary>
        internal static Vector2 EmbolusEnd(Vector2 start, Vector2 toward, float arenaRadius = 20)
        {
            var direction = Vector2.Normalize(toward - start);
            var p = start - Center;
            // |p + s·d| = R → s² + 2(p·d)s + |p|² − R² = 0，取正根。
            var b = Vector2.Dot(p, direction);
            var c = p.LengthSquared() - arenaRadius * arenaRadius;
            var s = -b + Math.Sqrt(Math.Max(0, b * b - c));
            return start + direction * (float)s;
        }

        /// <summary>栓塞在生成後 secondsSinceSpawn 秒的位置。</summary>
        internal static Vector2 EmbolusPosition(Vector2 start, Vector2 toward, double secondsSinceSpawn, float arenaRadius = 20)
        {
            var end = EmbolusEnd(start, toward, arenaRadius);
            var length = Vector2.Distance(start, end);
            var travelled = Math.Min(length, Math.Max(0, secondsSinceSpawn - EmbolusMoveDelay) * EmbolusSpeed);
            return length < 1e-4 ? start : Vector2.Lerp(start, end, (float)(travelled / length));
        }

        // ── 限制器減檔（零點＝第一個點名，P1 時間 68.69）〔記錄檔〕──

        /// <summary>第一個點名的時間（P1 時間）。</summary>
        internal const double LimitCutAt = 68.69;
        /// <summary>點名 004F～0056（1～8 號），每個間隔約 0.045 秒。</summary>
        internal const uint FirstNumberIcon = 0x4F;
        internal const double IconInterval = 0.045;
        /// <summary>點名後隊員到中心集合（+1.5），P1 結束後 66.5 秒開始走。</summary>
        internal const double GatherDepartAt = -2.2;

        /// <summary>鷹式破壞砲（半徑 10，落點 r 14 或中心）的時間：每一發順時針轉 45°，第 5、10 發在中心。</summary>
        internal static readonly double[] CannonAt = { 2.05, 4.28, 6.47, 8.65, 10.88, 13.07, 15.30, 17.48, 19.66, 21.89 };
        internal const float CannonRadius = 10;
        internal const float CannonDistance = 14;
        /// <summary>巡航驅逐者瞬移（1、3、5、7 號被打前）。</summary>
        internal static readonly double[] TeleportAt = { 8.30, 12.98, 17.62, 22.25 };
        /// <summary>瞬移後 0.08 秒播放動作 0x1E43。</summary>
        internal const double TeleportAnimationDelay = 0.08;
        internal const uint TeleportAnimation = 0x1E43;
        /// <summary>阿爾法之劍（打奇數號）。</summary>
        internal static readonly double[] SwordAt = { 9.51, 14.14, 18.78, 23.41 };
        /// <summary>
        /// 超級摧毀者衝擊（打偶數號）；前 0.04 秒巡航驅逐者用 ActorSetPos 原地瞬間轉向偶數號（〔記錄檔〕271，位置不變），0.55 秒後消失。
        /// 繁中服分支（2026-12-19）：原本寫「轉向」，做法是 ActorMove 內插轉身，衝刺會走成弧線；改成瞬間轉向，註解一起改。
        /// </summary>
        internal static readonly double[] BlasstyAt = { 10.98, 15.61, 20.25, 24.88 };
        internal const double BlasstyTurnLead = 0.04;
        internal const double HideAfterBlassty = 0.55;
        /// <summary>每個人在自己被打之前開防擊退（親疏自行／沉穩詠唱）；模擬在被打前 2 秒〔推論：記錄檔只確認有開〕。</summary>
        internal const double KnockbackImmunityLead = 2.0;
        /// <summary>所有人的 472／2B7 清除、巡航驅逐者 SetAnimationState(1,0)。</summary>
        internal const double ClearAt = 26.89;
        /// <summary>巡航驅逐者回到 (104,100)（96.42）、殘暴正義號到 (94,100)（96.65）、殘暴正義號喊話（96.69）、正義飛踢（96.78）。</summary>
        internal const double CruiseChaserReturnAt = 27.73;
        internal const double BruteJusticeArrivesAt = 27.96;
        internal const double BruteJusticeLineAt = 28.00;
        internal const double JusticeKickAt = 28.09;
        internal static readonly Vector2 CruiseChaserP2 = new Vector2(104, 100);
        internal static readonly Vector2 BruteJusticeP2 = new Vector2(94, 100);

        /// <summary>被打到的號碼拿到的易傷：魔法受傷加重 9.96 秒、物理受傷加重 16.96 秒。</summary>
        internal const float NumberMagicVulnerabilitySeconds = 9.96f;
        internal const float NumberPhysicalVulnerabilitySeconds = 16.96f;

        /// <summary>四組號碼被打的方位（從 a 順時針）：1、2 號 a+45°，3、4 號 a+135°，5、6 號 a+180°，7、8 號 a+224°（六場平均）。</summary>
        internal static readonly double[] PairCompass = { 45, 135, 180, 224 };
        /// <summary>巡航驅逐者瞬移點離中心的距離〔推論〕：24 次瞬移都在奇數號的方向、r 16.3～17.5。</summary>
        internal const float TeleportRadius = 17;

        /// <summary>
        /// 第一發鷹式破壞砲的軸（0 北／南、1 東北／西南、2 東／西、3 東南／西北）→ 隊伍先走的那一端 a。
        /// 起跑只用西北、北、東北、東。東南／西北軸固定從西北起跑。
        /// </summary>
        internal static double BaseEnd(int axis)
        {
            switch (axis)
            {
                case 0: return 0;
                case 1: return 45;
                case 2: return 90;
                case 3: return 315;
                default: throw new ArgumentOutOfRangeException(nameof(axis));
            }
        }

        /// <summary>第 volley 發（0～9）鷹式破壞砲的落點（a 為基準端的方位角）。</summary>
        internal static Vector2[] CannonPoints(double baseCompass, int volley)
        {
            if (volley < 0 || volley >= CannonAt.Length)
                throw new ArgumentOutOfRangeException(nameof(volley));
            if (volley % 5 == 4)
                return new[] { Center };
            var compass = baseCompass + 45 * (volley % 5);
            return new[] { Polar(compass, CannonDistance), Polar(compass + 180, CannonDistance) };
        }

        /// <summary>
        /// 巡航驅逐者的瞬移點〔推論〕：奇數號當下的方向、離中心 min(他的距離, 17)；奇數號太靠中心（不到 3 米）或已陣亡時用預定的方位。
        /// 第 6 次 1 號瞬移那一刻在 r 16.8，巡航驅逐者幾乎落在他身上；其他人在 r≈19，落在內側約 2 米。
        /// </summary>
        internal static Vector2 TeleportPoint(Vector2? oddPlayer, double plannedCompass)
        {
            if (oddPlayer.HasValue)
            {
                var r = Vector2.Distance(oddPlayer.Value, Center);
                if (r >= 3)
                    return Polar(CompassOf(oddPlayer.Value), Math.Min(r, TeleportRadius));
            }
            return Polar(plannedCompass, TeleportRadius);
        }

        private static PathPoint L(double at, double compass, double radius, float spread = 0.3f)
            => new PathPoint(at, Offset(compass, radius), true, spread);

        /// <summary>沒輪到的人一起走的路線：跟在鷹式破壞砲後面一步，順時針繞場，r 維持 13.5～14（六場平均）。</summary>
        // 繁中服分支（2026-12-25，使用者的朋友回報 P1.5 假隊友陣亡）：+14.1、+15.2 兩點與 1、2 號歸隊的路線改成〔自訂〕。
        // 原本照六場平均，第 6 發地火後在 128～133° 等到 +14.1 才走，1 號歸隊全程要用全速；實際起步會晚 0.4～0.6 秒，
        // 4 號被超級摧毀者衝擊（+15.61）時 1 號還在直線裡（離中線 3.9 米，半寬 5），8 次裡被打到 2 次。
        // 現在地火（+13.07）炸完就往下一格走，1、2 號切內側直接歸隊。驗證見 TeaP1DataTests 的起步延遲測試。
        private static readonly PathPoint[] GroupPath =
        {
            new PathPoint(1.5, Vector2.Zero, true, 1.5f),
            L(5.0, -8, 7, 0.8f), L(6.5, 20, 12.5, 0.6f), L(8.0, 52, 13.5, 0.4f), L(9.5, 85, 13.5, 0.4f), L(11.0, 118, 13.7, 0.4f),
            L(12.5, 128, 13.6, 0.4f), L(14.1, 148, 13.5, 0.4f), L(15.2, 167, 14, 0.4f), L(17.0, 195, 13.8, 0.4f), L(18.8, 230, 13.8, 0.4f),
            L(20.3, 252, 14, 0.4f), L(22.0, 280, 14, 0.4f), L(23.4, 284, 14, 0.4f), L(24.9, 288, 14, 0.4f), L(26.5, 290, 11, 0.6f),
            L(28.0, 280, 5, 0.8f),
        };

        /// <summary>各號碼自己的路線（1～8 號，六場平均）與回到組內的時間（之後照 <see cref="GroupPath"/>；7、8 號不回組）。</summary>
        private static readonly (PathPoint[] Own, double Rejoin)[] NumberPaths =
        {
            (new[] { L(8.0, 44, 16.8, 0.2f), L(9.5, 45, 19.0, 0.2f), L(10.8, 64, 18.9), L(13.9, 148, 12.0) }, 15.2),
            (new[] { L(8.0, 40, 13.1, 0.2f), L(9.5, 45, 13.4, 0.2f), L(11.0, 45, 13.4, 0.2f), L(13.9, 148, 12.0) }, 15.2),
            (new[] { L(12.5, 135, 17.7, 0.2f), L(14.1, 135, 19.1, 0.2f), L(15.6, 147, 18.9) }, 17.0),
            (new[] { L(13.9, 134, 13.9, 0.2f), L(15.6, 134, 13.9, 0.2f), L(17.0, 157, 13.8) }, 18.8),
            (new[] { L(17.0, 179, 17.2, 0.2f), L(18.8, 180, 19.1, 0.2f), L(20.3, 191, 18.6), L(22.0, 226, 14.3) }, 23.4),
            (new[] { L(17.0, 174, 13.7, 0.2f), L(18.8, 180, 13.6, 0.2f), L(20.3, 180, 13.6, 0.2f), L(22.0, 211, 13.0) }, 23.4),
            (new[] { L(18.8, 221, 16.1, 0.2f), L(20.3, 224, 18.4, 0.2f), L(22.0, 224, 18.9, 0.2f), L(23.4, 224, 18.9, 0.2f), L(26.5, 235, 16.6), L(28.0, 248, 10.7, 0.5f) }, double.PositiveInfinity),
            (new[] { L(20.3, 218, 13.5, 0.2f), L(22.0, 224, 13.8, 0.2f), L(24.9, 224, 13.8, 0.2f), L(26.5, 227, 12.2), L(28.0, 240, 5.8, 0.5f) }, double.PositiveInfinity),
        };

        /// <summary>number 號（1～8）的完整路線（規範化座標，a 在正北）：先跟組，輪到自己時走自己的點，被打完回組。</summary>
        internal static IReadOnlyList<PathPoint> LimitCutPath(int number)
        {
            if (number < 1 || number > 8)
                throw new ArgumentOutOfRangeException(nameof(number));
            var (own, rejoin) = NumberPaths[number - 1];
            var start = own[0].At;
            return GroupPath.Where(point => point.At < start - 1e-6)
                .Concat(own)
                .Concat(GroupPath.Where(point => point.At >= rejoin - 1e-6))
                .ToArray();
        }

        /// <summary>限制器減檔的規範化座標（a 在正北）→ 場地座標。</summary>
        internal static Vector2 LimitCutWorld(Vector2 canon, double baseCompass) => FromCanon(canon, baseCompass, 0);

        /// <summary>number 號被打的時間（奇數號阿爾法之劍、偶數號超級摧毀者衝擊）。</summary>
        internal static double HitAt(int number)
        {
            var pair = (number - 1) / 2;
            return number % 2 == 1 ? SwordAt[pair] : BlasstyAt[pair];
        }
    }
}
