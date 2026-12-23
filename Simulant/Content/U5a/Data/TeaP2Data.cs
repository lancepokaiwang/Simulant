using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U5a.Data
{
    /// <summary>蒸氣戰輪的兩個位置（場地的一條直徑）。〔記錄檔〕看到東北／西南、西北／東南、東／西三種；南／北是〔推論〕。</summary>
    internal enum ChakramLayout
    {
        NortheastSouthwest,
        NorthwestSoutheast,
        EastWest,
        NorthSouth,
    }

    /// <summary>
    /// 絕 亞歷山大殲滅戰 P2（殘暴正義號＋巡航驅逐者）每輪開始時隨機決定的內容（繁中服分支新增，2026-12-16）。
    /// 字母編號：0 α、1 β、2 γ、3 δ。小隊位置：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
    /// </summary>
    internal sealed class TeaP2Plan
    {
        internal ChakramLayout Chakrams;
        /// <summary>兩個蒸氣戰輪的面向偏離正對中心的弧度〔推論〕。</summary>
        internal float[] ChakramJitter = new float[2];
        /// <summary>非判決一開始給四名坦補（true）或四名 DPS（false）。</summary>
        internal bool NisiOnSupports;
        /// <summary>一開始的非判決字母；沒有的是 -1。</summary>
        internal int[] InitialNisi = Enumerable.Repeat(-1, 8).ToArray();
        /// <summary>終審判決的字母（每種字母一名坦補、一名 DPS）。</summary>
        internal int[] Judgment = new int[8];
        internal int WaterStart;
        internal int ThunderStart;
        /// <summary>三次水、雷分攤時，水分攤的成員站哪個點（打亂順序，誰最靠近持有者就接下一個水）。</summary>
        internal int[][] WaterOrder = { new[] { 0, 1, 2 }, new[] { 0, 1, 2 }, new[] { 0, 1, 2 } };
        internal int IceTank;
        internal int[] Enumeration = new int[2];
    }

    /// <summary>一次水、雷分攤的成員（第一個是持有者）。</summary>
    internal sealed class TeaP2WaterThunder
    {
        internal int[] Water = Array.Empty<int>();
        internal int[] Thunder = Array.Empty<int>();
        internal readonly Dictionary<int, Vector2> Spots = new Dictionary<int, Vector2>();
        internal int NextWater = -1;
        internal int NextThunder = -1;
    }

    /// <summary>建立一段走位時的狀況。預設值是預定的站位（單元測試用）；模擬時由實際的狀態與位置填入。</summary>
    internal sealed class TeaP2Context
    {
        internal TeaP2Context(TeaP2Plan plan)
        {
            Plan = plan;
            Rounds = TeaP2Data.PlannedWaterThunder(plan);
            TeaP2Data.EnumerationGroups(plan.Enumeration[0], plan.Enumeration[1], out NorthOther, out SouthOther);
            Holding = TeaP2Data.HoldingAfterPass2(plan, NorthOther, SouthOther);
        }

        internal TeaP2Plan Plan;
        internal TeaP2WaterThunder[] Rounds;
        internal int NorthOther, SouthOther;
        /// <summary>目前身上的非判決字母（-1 為沒有）。第 3 次傳遞用。</summary>
        internal int[] Holding;
        internal Vector2 LiquidRage1 = TeaP2Data.WaterSpots[0][0];
        internal Vector2 LiquidRage2 = TeaP2Data.WaterSpots[1][0];
        internal Vector2 Prison = TeaP2Data.WaterSpots[0][0];
        internal Vector2 BruteJustice = new Vector2(106.55f, 90.84f);
        // 沒有現場首領（跳段前的站位推算）時沿用記錄值，不把推算當成實際位置。
        internal bool GuideBrute, GuideCruise;
        internal float BruteRadius = TeaP2Data.BruteJusticeHitbox, CruiseRadius = TeaP2Data.CruiseChaserHitbox;
        internal bool CheckRowPositions;
        internal Vector2? KickOrigin;
        internal float? KickHeading;
        internal Vector2 CruiseChaserHide = new Vector2(87.30f, 105.97f);
        internal Vector2[] Mines = { TeaP2Data.MineD3, TeaP2Data.MineD4 };
        internal Vector2 JumpLanding = TeaP2Data.SuperJumpBait;
        internal Func<int, Vector2> Position = slot => TeaP2Data.Center;
        internal Func<int, bool> Alive = slot => true;

        // 以下給走位規劃用（繁中服分支新增，2026-12-16）。

        internal Vector2 LiquidRage3 = TeaP2Data.WaterSpots[2][0];
        /// <summary>三隻活水之怒消失的時間；沒有照預定消除（例如沒被凍住）時由模擬改成更晚。</summary>
        internal double[] RageGone = (double[])TeaP2Data.RageGoneAt.Clone();
        /// <summary>大地飛彈的落點（讀條時兩個目標的位置）。</summary>
        internal Vector2[] Missiles = { TeaP2Data.MissileD3, TeaP2Data.MissileD4 };
        /// <summary>地雷有效到什麼時候。</summary>
        internal double MinesUntil = TeaP2Data.MinesDetonate;
        /// <summary>移動預測；null 時不規劃路線（只算目標位置，例如從段落中途開始時推算站位）。</summary>
        internal TeaP2Motion Motion;
        /// <summary>這一段開始時每個人身上的非判決字母（-1 為沒有）與到期時間。</summary>
        internal int[] Nisi = Enumerable.Repeat(-1, 8).ToArray();
        internal double[] NisiUntil = new double[8];
        /// <summary>會照指示走位的人（練習者本人在示範模式以外不算：規劃時預測照原路線直走）。</summary>
        internal Func<int, bool> Directed = slot => true;
        /// <summary>
        /// 判定位置落後實際位置的秒數：本人操作的角色（示範模式以外）為設定的延遲（預設 0.35 秒，SimActor.JudgementPosition），
        /// 模擬隊員與示範模式的替身為 0。以跑速 6 米／秒算最多差 2 米，規劃時模擬隊員要和兩種位置都保持距離。
        /// </summary>
        internal Func<int, double> JudgementLag = slot => 0;
    }

    /// <summary>
    /// 模擬隊員的移動預測（繁中服分支新增，2026-12-16）：同 SimActorBehaviorController 的緊急移動與指定途經點的移動——
    /// 出發後沿路線以跑速 6 米／秒前進；照跑速來不及在預定時間到位時，一出發就衝刺（7.8 米／秒）。
    /// 走位規劃用它預測每個人在各個時間的位置；單元測試也用同一套。
    /// </summary>
    internal sealed class TeaP2Motion
    {
        internal const double RunSpeed = 6, SprintSpeed = 7.8;

        /// <summary>
        /// 下指令到以全速移動的等效延遲〔自訂，依模擬重播量測〕（繁中服分支，2026-12-18）：
        /// 使用者回報水雷①時 H2（α）與 D3（β）碰到陣亡。重播檔的位置顯示：起步後要加速，巡航約每秒 5.8 米，
        /// 12.6 米走了 2.5 秒（預測 2.1 秒）；各次量到的等效延遲 0.40～0.51 秒。原本的預測沒有這段，
        /// H2 只被排晚 0.3 秒出發讓 D3 先過，實際上兩人在途中相遇。
        /// 取 0.5 秒：單元測試掃描過，規劃用 0.5 秒時實際延遲 0.35～0.55 秒都不會碰到（涵蓋量到的範圍）；用 0.45 秒時實際晚到 0.48 秒以上就會有少數組合碰到。
        /// 加了延遲之後，各段的到位時限也一起往後移（見 StagePlanner.Choose），實際的到位時間和以前一樣。
        /// 已知限制：傳遞的先後靠字母到期的時間，實際延遲到 0.6 秒以上時，少數組合在傳遞③、④會拿錯字母。
        /// </summary>
        internal const double StartLag = 0.5;

        private sealed class Leg
        {
            internal double Depart, Speed;
            internal Vector2[] Path;
            internal float Length;
        }

        private readonly List<Leg>[] _legs = Enumerable.Range(0, 8).Select(_ => new List<Leg>()).ToArray();

        /// <summary>之前各段的傳遞配對與有效到什麼時候（之後幾段規劃時這兩人仍然可以互相靠近）。</summary>
        internal readonly List<(int A, int B, double Until)> Exemptions = new List<(int A, int B, double Until)>();

        internal TeaP2Motion(IReadOnlyList<Vector2> start, double time)
        {
            for (var slot = 0; slot < 8 && slot < start.Count; slot++)
                Anchor(slot, start[slot], time);
        }

        /// <summary>從 time 起站在 position 不動（取代 time 之後的移動）。</summary>
        internal void Anchor(int slot, Vector2 position, double time) => Push(slot, time, new[] { position }, RunSpeed);

        /// <summary>
        /// 在 depart 從當時的位置出發，依序經過 points（途經點與終點），預定 arrive 到位。取代 depart 之後的移動。
        /// sprint 為 true 時一律衝刺（繁中服分支，2026-12-20：走位規劃為了及時離開危險範圍而選擇衝刺，見 StagePlanner.ChooseCore）。
        /// </summary>
        internal void Add(int slot, double depart, double arrive, IEnumerable<Vector2> points, bool sprint = false)
        {
            var path = new List<Vector2> { PositionAt(slot, depart) };
            path.AddRange(points);
            Push(slot, depart, path.ToArray(), sprint ? SprintSpeed : Speed(path, depart, arrive));
        }

        /// <summary>照指定的速度加入一次移動（繁中服分支，2026-12-20 第二次審查：不受指揮的人的預測用，繞路不改變速度，見 StagePlanner.ChooseUndirected）。</summary>
        internal void AddWithSpeed(int slot, double depart, IEnumerable<Vector2> points, double speed)
        {
            var path = new List<Vector2> { PositionAt(slot, depart) };
            path.AddRange(points);
            Push(slot, depart, path.ToArray(), speed);
        }

        /// <summary>
        /// 每段規劃前把預測對齊實際位置（TeaP2Data.SyncPositions 呼叫，TeaP2 與執行模型共用，繁中服分支，2026-12-20）。
        /// 不受指揮的人（練習者本人）見 FollowActual（2026-12-20 審查前一律站在實際位置）。受指揮的人：預測還在走、實際位置離預測的終點不到 SettleDistance（到了或快到了），
        /// 或還沒過 SettleTime（客戶端還在追），都沿用預測（終點就是下指令的位置）；超過 SettleTime 還離終點很遠（被擋住、指令沒有執行）才改成站在實際位置。
        /// <para>
        /// 原因（2026-12-20 審查）：客戶端的位置是伺服器位置的平滑（〔記錄檔〕2026-12-19 模擬重播擬合 τ 約 0.35 秒），預測走完的那一刻客戶端常常還差 1 米左右、
        /// 仍在往終點走。原本這時就定在實際位置，規劃器以為人停在半路，結果隨規劃花的時間跳動（執行模型：大地飛彈閃避規劃 0.3～0.45 秒時，
        /// 計數集合與寒冰有 60～100% 的組合找不到路線，0.5 秒時反而 0）。快到時也不定在實際位置：D3 的地雷位置離自己的大地飛彈落點 5.56 米，
        /// 只比危險範圍加餘量（5.5 米）多 0.06 米，定在還差 0.1 米的客戶端位置就被當成站在範圍內。
        /// </para>
        /// </summary>
        internal void Sync(int slot, Vector2 actual, double now, bool directed)
        {
            if (!directed)
            {
                FollowActual(slot, actual, now);
                return;
            }
            var end = EndOf(slot);
            if (end > now || now < end + SettleTime || Vector2.Distance(actual, PositionAt(slot, now)) <= SettleDistance)
                return;
            Anchor(slot, actual, now);
        }

        /// <summary>
        /// 不受指揮的人（練習者本人）對齊實際位置（繁中服分支，2026-12-20 審查）。
        /// 實際位置在目前這次移動的路線旁 FollowTolerance 米內、離終點還超過 SettleDistance 時，當作照這條路線走、只是早到或晚到：
        /// 預測改成沿同一條路線、同樣的速度，「現在」剛好走到實際位置（之後不再加起步延遲；現在之前的位置沿原路線往回推，規劃器看判定延遲時用得到）。
        /// 還站在起點的人出發時間不早於原本的預測。已經走完、沒有在走或離路線太遠時站在實際位置（同審查前的做法）。
        /// 比現在晚才出發的移動（前幾段晚出發的部分）保留，起點改成新預測在出發時的位置。
        /// <para>
        /// 原因（2026-12-20 審查）：提前規劃（最多提早 PlanLeadMax 秒）時，練習者常常還在走上一段的路線；原本一律站在實際位置，
        /// 規劃器以為人停在半路，例如 DPS 在「活水之怒①：坦補再走」規劃時（+52.7）離上一段的位置還有約 5 米（+53.6 才到）。
        /// </para>
        /// </summary>
        private void FollowActual(int slot, Vector2 actual, double now)
        {
            var legs = _legs[slot];
            var future = legs.Where(leg => leg.Depart > now + 1e-9).ToList();
            var current = legs.LastOrDefault(leg => leg.Depart <= now + 1e-9);
            if (current == null || !Retime(slot, current, actual, now))
                Anchor(slot, actual, now);
            foreach (var leg in future)
            {
                var path = (Vector2[])leg.Path.Clone();
                path[0] = PositionAt(slot, leg.Depart);
                Push(slot, leg.Depart, path, leg.Speed);
            }
        }

        /// <summary>FollowActual 的「照路線走」：實際位置離 leg 的路線夠近、還沒走完時，把這次移動改成現在剛好走到實際位置，回傳 true。</summary>
        private bool Retime(int slot, Leg leg, Vector2 actual, double now)
        {
            if (leg.Length <= SettleDistance)
                return false;
            var best = float.MaxValue;
            var along = 0f;
            var travelled = 0f;
            var segment = 1;
            for (var i = 1; i < leg.Path.Length; i++)
            {
                var a = leg.Path[i - 1];
                var ab = leg.Path[i] - a;
                var length = ab.Length();
                var t = length > 1e-6f ? Math.Max(0f, Math.Min(1f, Vector2.Dot(actual - a, ab) / (length * length))) : 0f;
                var distance = Vector2.Distance(actual, a + ab * t);
                if (distance < best)
                {
                    best = distance;
                    along = travelled + length * t;
                    segment = i;
                }
                travelled += length;
            }
            if (best > FollowTolerance || leg.Length - along <= SettleDistance)
                return false;
            // 原路線到這一段為止的點，接實際位置，再接剩下的點。
            var path = new List<Vector2>(leg.Path.Length + 1);
            for (var i = 0; i < segment; i++)
                path.Add(leg.Path[i]);
            path.Add(actual);
            for (var i = segment; i < leg.Path.Length; i++)
                path.Add(leg.Path[i]);
            var depart = now - StartLag - Length(path.Take(segment + 1).ToList()) / leg.Speed;
            if (along < SettleDistance)
                depart = Math.Max(depart, leg.Depart);
            Push(slot, depart, path.ToArray(), leg.Speed);
            return true;
        }

        /// <summary>
        /// 練習者本人離預測的路線在這個距離內，就當作照路線走（FollowActual）〔自訂〕（繁中服分支，2026-12-20 審查）：
        /// 走位規劃對每個人的預測只預留約 1 米的誤差（TimingSlack 0.15 秒×6 米／秒＋PathSlack），離路線更遠的人改成站在實際位置，
        /// 開始時間再用 EarlyPlanStale 檢查（差超過 ReplanDistance 就重新規劃）。
        /// </summary>
        internal const float FollowTolerance = 1.5f;

        /// <summary>預測走完後，實際位置離終點在這個距離內就算到了〔自訂〕（2026-12-20）。</summary>
        internal const float SettleDistance = 0.3f;
        /// <summary>
        /// 預測走完後最多再等客戶端追上的秒數〔自訂〕（2026-12-20）：約 3 倍的客戶端平滑時間常數（〔記錄檔〕重播擬合 0.34～0.36 秒）。
        /// 超過還沒到（例如被擋住、指令沒有執行）就改用實際位置。
        /// </summary>
        internal const double SettleTime = 1.0;

        /// <summary>在 depart 出發的那一次移動的路線（含起點）與速度（繁中服分支，2026-12-20：延後後重新檢查用）。</summary>
        internal bool TryLeg(int slot, double depart, out Vector2[] path, out double speed)
        {
            foreach (var leg in _legs[slot])
                if (Math.Abs(leg.Depart - depart) < 1e-6)
                {
                    path = leg.Path;
                    speed = leg.Speed;
                    return true;
                }
            path = null;
            speed = RunSpeed;
            return false;
        }

        /// <summary>移除 depart 或之後才出發的移動（繁中服分支，2026-12-20：延後後重新選路線前，先拿掉原本的那一次）。</summary>
        internal void Truncate(int slot, double depart) => _legs[slot].RemoveAll(leg => leg.Depart >= depart - 1e-9);

        /// <summary>記下目前的預測（規劃一段時換順序重排用）。</summary>
        internal object Snapshot() => _legs.Select(legs => legs.ToList()).ToArray();

        internal void Restore(object snapshot)
        {
            var saved = (List<Leg>[])snapshot;
            for (var slot = 0; slot < _legs.Length; slot++)
            {
                _legs[slot].Clear();
                _legs[slot].AddRange(saved[slot]);
            }
        }

        private void Push(int slot, double depart, Vector2[] path, double speed)
        {
            var legs = _legs[slot];
            legs.RemoveAll(leg => leg.Depart >= depart - 1e-9);
            legs.Add(new Leg { Depart = depart, Speed = speed, Path = path, Length = Length(path) });
        }

        /// <summary>把在 depart 出發的那一次移動改成晚 delay 秒出發（路線與速度不變；繁中服分支，2026-12-19，見 TeaP2Data.Postpone）。</summary>
        internal void Delay(int slot, double depart, double delay)
        {
            var legs = _legs[slot];
            for (var i = 0; i < legs.Count; i++)
                if (Math.Abs(legs[i].Depart - depart) < 1e-6)
                    // 換成新的物件：Snapshot 只複製清單，舊的快照和這裡共用同一批 Leg。
                    legs[i] = new Leg { Depart = legs[i].Depart + delay, Speed = legs[i].Speed, Path = legs[i].Path, Length = legs[i].Length };
        }

        /// <summary>在 depart 出發的那一次移動是否衝刺（規劃完後給模擬端下指令用；繁中服分支，2026-12-19，見 TeaP2Data.CommandArrive）。</summary>
        internal bool SprintsAt(int slot, double depart)
            => _legs[slot].Any(leg => Math.Abs(leg.Depart - depart) < 1e-6 && leg.Speed > RunSpeed);

        /// <summary>
        /// 照跑速來不及在 arrive 到位就衝刺（路程÷6 超過「arrive－depart」；沒有移動的不算）。
        /// 繁中服分支（2026-12-19）：SimActorBehaviorController.TrySprint 的判斷和這裡不同（另外加了 TravelTime 的餘量、用下指令的時間、
        /// 沒有途經點的移動還會在途中改判），所以模擬端照這裡的結果下指令（TeaP2Stage.Sprint、TeaP2Data.CommandArrive），不讓控制器自己判斷。
        /// <para>
        /// 2026-12-20 試過改成和控制器一樣加上「0.2 秒×點數＋0.2 秒」（衝刺比較多，客戶端比較慢時計數集合比較不會晚到），
        /// 但 TeaP2DataTests 的起步一早一晚（0.45／0.55 秒）掃描會出現不同字母相撞（躲冰牢：DPS 排隊等，200 輪中約 25 次），沒有採用。
        /// </para>
        /// </summary>
        internal static double Speed(IReadOnlyList<Vector2> path, double depart, double arrive)
        {
            var length = Length(path);
            return length > 0.01f && length / RunSpeed > arrive - depart + 1e-9 ? SprintSpeed : RunSpeed;
        }

        internal Vector2 PositionAt(int slot, double time) => PositionAt(slot, time, StartLag);

        /// <summary>同 PositionAt，但起步延遲用 lag（單元測試用不同的延遲模擬實際執行）。</summary>
        internal Vector2 PositionAt(int slot, double time, double lag)
        {
            var legs = _legs[slot];
            for (var i = legs.Count - 1; i >= 0; i--)
                if (legs[i].Depart <= time + 1e-9)
                    return Along(legs[i].Path, (float)(Travelled(time - legs[i].Depart, lag) * legs[i].Speed));
            return legs.Count > 0 ? legs[0].Path[0] : TeaP2Data.Center;
        }

        /// <summary>出發後 elapsed 秒實際移動的秒數（扣掉起步延遲）。</summary>
        internal static double Travelled(double elapsed, double lag = StartLag) => Math.Max(0, elapsed - lag);

        // 只改正在執行的最後一段，避免覆蓋已排好、尚未出發的下一段。
        internal bool IsMoving(int slot, double now, double? depart = null)
        {
            var legs = _legs[slot];
            if (legs.Count == 0)
                return false;
            var last = legs[legs.Count - 1];
            return last.Depart <= now && EndOf(slot) > now && (!depart.HasValue || Math.Abs(last.Depart - depart.Value) < 1e-6);
        }

        internal double LastDepart(int slot) => _legs[slot].Last().Depart;

        /// <summary>最後一次移動到位的時間。</summary>
        internal double EndOf(int slot)
        {
            var legs = _legs[slot];
            if (legs.Count == 0)
                return double.MinValue;
            var last = legs[legs.Count - 1];
            return last.Depart + (last.Length > 0 ? StartLag : 0) + last.Length / last.Speed;
        }

        internal static float Length(IReadOnlyList<Vector2> path)
        {
            var total = 0f;
            for (var i = 1; i < path.Count; i++)
                total += Vector2.Distance(path[i - 1], path[i]);
            return total;
        }

        /// <summary>沿路線走 distance 米的位置（走完就停在終點）。</summary>
        internal static Vector2 Along(IReadOnlyList<Vector2> path, float distance)
        {
            for (var i = 1; i < path.Count; i++)
            {
                var leg = Vector2.Distance(path[i - 1], path[i]);
                if (distance <= leg)
                    return leg <= 0 ? path[i] : Vector2.Lerp(path[i - 1], path[i], Math.Max(0, distance) / leg);
                distance -= leg;
            }
            return path[path.Count - 1];
        }
    }

    /// <summary>走位時要避開的範圍（活水之怒的吸取、大地飛彈、地雷）。</summary>
    internal struct TeaP2Hazard
    {
        internal Vector2 Center;
        internal float Radius;
        internal double From, Until;
        /// <summary>不受影響的人（地雷由 ST 踩）；-1 為沒有。</summary>
        internal int Exempt;
    }

    /// <summary>一段走位：每個要走的人的目標與途經點。</summary>
    internal sealed class TeaP2Stage
    {
        internal TeaP2Stage(int id, string name, double start, double arrive, double deadline)
        {
            Id = id;
            Name = name;
            Start = start;
            Arrive = arrive;
            Deadline = Math.Max(arrive, deadline);
        }

        internal int Id { get; }
        internal string Name { get; }
        internal double Start { get; }
        internal double Arrive { get; }
        /// <summary>最晚到位的時間（走位規劃讓人晚走或繞路時不能超過）。</summary>
        internal double Deadline { get; }
        internal readonly Dictionary<int, Vector2> Targets = new Dictionary<int, Vector2>();
        internal readonly Dictionary<int, List<Vector2>> Waypoints = new Dictionary<int, List<Vector2>>();
        /// <summary>坦補先走到這裡（排的內側），再走進自己的排。</summary>
        internal readonly Dictionary<int, Vector2> Approach = new Dictionary<int, Vector2>();
        /// <summary>這一段可以互相靠近的人（傳遞非判決的配對、身上是同一字母的人）。</summary>
        internal readonly HashSet<int> ExemptPairs = new HashSet<int>();
        /// <summary>比這一段的開始時間晚出發的人與出發時間（例如等大地飛彈落下才走、走位規劃讓別人先過）。</summary>
        internal readonly Dictionary<int, double> Depart = new Dictionary<int, double>();
        /// <summary>
        /// 照 Depart 出發找不到預留完整誤差的路線時，最早可以提前到什麼時間出發（不早於這一段的開始時間；規劃器照樣檢查危險範圍與其他人）。
        /// 繁中服分支（2026-12-20，第二次審查）：只在需要時用，示範模式平常的走法不變（見 StagePlanner.ChooseStrict）。
        /// </summary>
        internal readonly Dictionary<int, double> Earliest = new Dictionary<int, double>();
        /// <summary>走位規劃找不到完全避開的路線、照原路線走的人（記錄用）。</summary>
        internal readonly List<int> Unresolved = new List<int>();
        /// <summary>找不到預留誤差（TimingSlack、PathSlack）的路線、只好用原本條件規劃的人（2026-12-18，日誌與單元測試用來統計）。</summary>
        internal readonly List<int> Tight = new List<int>();
        /// <summary>找不到完整預留誤差、改用一半預留誤差（NarrowFactor）規劃的人（繁中服分支，2026-12-20；日誌與單元測試用來統計）。</summary>
        internal readonly List<int> Narrow = new List<int>();
        /// <summary>
        /// 規劃時預測要衝刺的人（TeaP2Motion.Speed）。繁中服分支（2026-12-19）：模擬端照這個決定下指令（見 CommandArrive），
        /// 不再讓 SimActorBehaviorController 自己判斷，兩邊的速度才會一致。
        /// </summary>
        internal readonly HashSet<int> Sprint = new HashSet<int>();

        /// <summary>規劃完才下指令，整段往後延的秒數（繁中服分支，2026-12-19；見 TeaP2Data.Postpone）。</summary>
        internal double Delay { get; set; }
        /// <summary>整段延後後重新選了路線的人（繁中服分支，2026-12-20；見 TeaP2Data.Revise，模擬端寫日誌）。</summary>
        internal readonly List<int> Revised = new List<int>();
        /// <summary>重新選路線的人原本規劃的出發時間（不含 Delay；規劃時 TeaP2Motion.Add 從這個時間起取代舊的預測）。</summary>
        internal readonly Dictionary<int, double> PlannedDepart = new Dictionary<int, double>();
        /// <summary>整段延後後路線會碰到危險範圍、又找不到其他走法的人（繁中服分支，2026-12-20；模擬端寫日誌）。</summary>
        internal readonly List<int> Late = new List<int>();
        /// <summary>等傳遞完成會晚過最晚到位時間、只等到最晚出發時間的人（繁中服分支，2026-12-20；見 WaitForPendingPasses，模擬端寫日誌）。</summary>
        internal readonly List<int> PassWaitCapped = new List<int>();
        /// <summary>
        /// 這一段讓兩人等傳遞完成、延長了豁免的前幾段配對（同 ExemptPairs 的編號；繁中服分支，2026-12-20 審查，見 WaitForPendingPasses）。
        /// 整段延後（Postpone）時這些豁免也一起延後。
        /// </summary>
        internal readonly HashSet<int> HeldPairs = new HashSet<int>();

        /// <summary>這個人在這一段什麼時候出發（不早於這一段的開始時間；含 Delay）。</summary>
        internal double DepartOf(int slot) => (Depart.TryGetValue(slot, out var time) ? Math.Max(time, Start) : Start) + Delay;

        /// <summary>
        /// 這一段的指令從什麼時間起取代舊的指令（繁中服分支，2026-12-20，審查）：規劃時的出發時間（不含 Delay，Revise 改過的人用原本規劃的），
        /// 和 TeaP2Motion.Add 移除舊預測的時間一致。模擬端 RunStage 取消舊的待出發指令用。
        /// </summary>
        internal double ReplaceFrom(int slot) => PlannedDepart.TryGetValue(slot, out var time) ? time : DepartOf(slot) - Delay;

        internal void Exempt(int a, int b) => ExemptPairs.Add(Math.Min(a, b) * 8 + Math.Max(a, b));
        internal bool IsExempt(int a, int b) => ExemptPairs.Contains(Math.Min(a, b) * 8 + Math.Max(a, b));
        /// <summary>這一段讓 a、b 等傳遞完成（HeldPairs）。</summary>
        internal bool IsHeld(int a, int b) => HeldPairs.Contains(Math.Min(a, b) * 8 + Math.Max(a, b));

        internal void Via(int slot, Vector2 point)
        {
            if (!Waypoints.TryGetValue(slot, out var list))
                Waypoints[slot] = list = new List<Vector2>();
            list.Add(point);
        }

        /// <summary>從 from 出發的完整路線（起點、途經點、終點）。</summary>
        internal List<Vector2> Path(int slot, Vector2 from)
        {
            var path = new List<Vector2> { from };
            if (Waypoints.TryGetValue(slot, out var list))
                path.AddRange(list);
            path.Add(Targets[slot]);
            return path;
        }
    }

    /// <summary>
    /// 絕 亞歷山大殲滅戰 P2 的時間、範圍與模擬隊員的站位規則（繁中服分支新增，2026-12-16）。不依賴遊戲，單元測試直接編譯這個檔案。
    /// 時間以 P2 的零點（殘暴正義號的正義飛踢，TeaSchedule.P2）為 0，單位秒。
    /// <para>來源：〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔（第 6 次是完整的 P2，第 3 次也完整，第 1、2、4、7 次是滅團或部分）；
    /// 〔遊戲資料〕國際服 Action 表；〔BossMod〕awgil/ffxiv_bossmod 的 TEA 模組；〔推論〕由記錄檔推得；〔自訂〕為了讓模擬隊員站位而定。</para>
    /// </summary>
    internal static class TeaP2Data
    {
        internal const int MT = 0, ST = 1, H1 = 2, H2 = 3, D1 = 4, D2 = 5, D3 = 6, D4 = 7;
        internal static readonly Vector2 Center = new Vector2(100, 100);
        internal static readonly string[] LetterNames = { "α", "β", "γ", "δ" };

        internal static bool IsSupport(int slot) => slot >= 0 && slot < 4;
        internal static bool IsTank(int slot) => slot == MT || slot == ST;
        internal static bool IsHealer(int slot) => slot == H1 || slot == H2;
        internal static bool IsDps(int slot) => slot >= D1 && slot <= D4;

        // ── 時間〔記錄檔〕第 6 次（各次換算成 P2 秒後相差 ±0.16 秒內）──

        internal const double BossesTargetable = 3.04;
        /// <summary>第一下普攻，之後每 3.04 秒（讀條與移動時暫停）。殘暴正義號打 MT、巡航驅逐者打 ST。</summary>
        internal const double FirstAutoAttack = 8.05, AutoAttackInterval = 3.04;
        /// <summary>龍捲風（巡航驅逐者讀條 3.7 秒，讀條開始後 3.98 秒全場傷害）。</summary>
        internal static readonly double[] TornadoCast = { 8.14, 97.90, 165.51 };
        internal const float TornadoCastTime = 3.7f;
        internal const double TornadoDelay = 3.98;
        internal const double NisiCast = 11.18, NisiGiven = 15.96;
        internal const float NisiCastTime = 3.7f;
        /// <summary>非判決的持續時間（每次複製都是新的 36 秒）。</summary>
        internal const double NisiSeconds = 36;
        internal const double LinkUpCast = 18.32;
        internal const float LinkUpCastTime = 2.7f;
        /// <summary>水、雷壓縮與頭標、蒸氣戰輪出現。</summary>
        internal const double CompressionGiven = 22.11;
        internal const double CompressionSeconds = 29;
        /// <summary>水、雷壓縮引爆（取得後 29 秒），之後 0.63 秒活水之怒出現、0.67 秒給下一組壓縮。</summary>
        internal static readonly double[] CompressionBurst = { 51.18, 80.94, 110.69 };
        internal const double LiquidRageDelay = 0.63, NextCompressionDelay = 0.67;
        /// <summary>耐性大幅降低的秒數。</summary>
        internal const double ResistanceDownSeconds = 31;
        internal const double ChakramCast = 24.21, ChakramEffect = 30.20, ChakramsVanish = 32.12;
        internal const float ChakramCastTime = 5.7f;
        internal const double GuidanceCast = 27.30;
        internal const float GuidanceCastTime = 1.7f;
        internal const double HawkCast = 29.48, HawkEffect = 34.48;
        internal const float HawkCastTime = 4.7f;
        internal static readonly double[] PhotonCast = { 33.41, 138.32 };
        internal static readonly double[] PhotonHit = { 36.76, 141.67 };
        internal const float PhotonCastTime = 2.7f;

        /// <summary>
        /// 光子砲之後首領恢復普攻的時間。繁中服分支（2026-12-19，首領傷害）：〔記錄檔〕第 6 次光子砲①之後第一下普攻在 43.40～43.47 秒、
        /// 光子砲②之後在 151.41～151.48 秒（讀條前最後一下在 30.27～30.32、136.38～138.41 秒）；〔FF Logs〕15 場是 44.01～44.11、151.88～152.03 秒
        /// （光子砲②之後有普攻的 7 場）。取記錄檔的值。
        /// </summary>
        internal static readonly double[] PhotonAutoResume = { 43.40, 151.41 };

        /// <summary>
        /// 光子砲①之前兩隻首領最後一下普攻的時間（之後到 <see cref="PhotonAutoResume"/>[0] 不再普攻）。繁中服分支（2026-12-19，首領傷害，審查修正）：
        /// 〔記錄檔〕第 1～5 次巡航驅逐者 24.21～24.28 秒、殘暴正義號 30.27～30.32 秒；〔FF Logs〕15 場（cast）巡航驅逐者 24.15～25.25 秒（中位數 24.21）、
        /// 殘暴正義號 29.23～31.31 秒（中位數 30.25）。取記錄檔的最大值。模擬的普攻節拍（+8.05 起每 3.04 秒，只有讀條時跳過）沒有這段停頓，
        /// 巡航驅逐者會多打 26.29、29.33、32.37 三下、殘暴正義號多打 32.37 一下；勾選首領傷害時這幾下會真的扣血、吃掉坦克光子砲前的護盾。
        /// 光子砲②讀條（138.32）前兩隻都還在打（記錄檔最後一下 136.38～138.41），從讀條開始停。
        /// </summary>
        internal const double CruiseLastAutoBeforePhoton = 24.28, BruteLastAutoBeforePhoton = 30.32;

        /// <summary>
        /// now（P2 秒）時這隻首領（cruise：true 巡航驅逐者、false 殘暴正義號）因為光子砲而不普攻嗎：
        /// 光子砲①是這隻首領紀錄裡最後一下普攻之後（<see cref="CruiseLastAutoBeforePhoton"/>、<see cref="BruteLastAutoBeforePhoton"/>）到恢復普攻，
        /// 光子砲②是開始讀條到恢復普攻。勾選首領傷害、而且首領傷害實際在跑時才用（光子砲把血量打到 1，這時被普攻打到坦克會直接死；
        /// 沒勾選時血量不計算，普攻照舊）。
        /// </summary>
        internal static bool PhotonPausesAutoAttack(double now, bool cruise)
        {
            if (now > (cruise ? CruiseLastAutoBeforePhoton : BruteLastAutoBeforePhoton) && now < PhotonAutoResume[0])
                return true;
            for (var k = 1; k < PhotonCast.Length; k++)
                if (now >= PhotonCast[k] && now < PhotonAutoResume[k])
                    return true;
            return false;
        }
        internal const double SpinKickCast = 43.59, SpinKickEffect = 46.58;
        internal const float SpinKickCastTime = 2.7f;
        internal const double MissileCommandCast = 55.52;
        internal const float MissileCommandCastTime = 2.7f;
        internal const double EarthMissileCast = 59.67, EarthMissileEffect = 62.66;
        internal const float EarthMissileCastTime = 2.7f;
        internal const double MarkersGiven = 61.59;
        internal const double MineCast = 61.68, MinesArmed = 64.68;
        internal const float MineCastTime = 2.7f;
        /// <summary>計數與寒冰飛彈同時生效；冰牢 2.17 秒後出現。</summary>
        internal const double EnumerationEffect = 66.69, IcePrisonAppears = 68.86;
        /// <summary>沒有人踩的地雷爆炸（地雷大爆炸，全場＋傷害降低）〔記錄檔〕第 2 次 +73.92。</summary>
        internal const double MinesDetonate = 73.92;
        internal const double FinalModeLine = 78.62;
        internal const double JudgmentCast = 78.71, JudgmentsGiven = 83.48;
        internal const float JudgmentCastTime = 3.7f;
        internal const double LimiterCutCast = 85.76, InvincibleFrom = 88.35, InvincibleUntil = 93.08;
        internal const float LimiterCutCastTime = 1.7f;
        internal const double FlamethrowerCast = 85.85, FlamethrowerEffect = 90.05;
        internal const float FlamethrowerCastTime = 3.6f;
        internal const double FireResistanceSeconds = 5.96;
        /// <summary>活水之怒②被大火炎放射消除、電漿護盾出現；護盾〔記錄檔〕在 +92.28～92.46 被打破，+96.49 消失。</summary>
        internal const double ShieldAppears = 90.88, ShieldBroken = 92.40, ShieldGone = 96.49;
        internal const double PropellerCast = 123.06, PropellerEffect = 129.04;
        internal const float PropellerCastTime = 5.7f;
        internal const double VerdictCast = 126.18, VerdictEffect = 131.18;
        internal const float VerdictCastTime = 4.7f;
        internal const double PrisonGone = 133.05, StatusesCleared = 133.23;
        /// <summary>三隻活水之怒照預定消失的時間：①被凍成冰牢、②被大火炎放射消除（電漿護盾出現）、③在冰牢消失時一起消失。</summary>
        internal static readonly double[] RageGoneAt = { IcePrisonAppears, ShieldAppears, PrisonGone };
        internal const double RocketPunchCast = 145.38, RocketPunchEffect = 149.35;
        internal const float RocketPunchCastTime = 3.7f;
        internal const double SuperJumpCast = 152.53, SuperJumpEffect = 156.81;
        internal const float SuperJumpCastTime = 3.6f;
        internal const double ApocalypseLock = 159.18;
        internal static readonly double[] ApocalypseHits = { 159.80, 160.87, 161.94, 163.01, 164.09 };
        /// <summary>首領擊破〔記錄檔〕：巡航驅逐者 +172.57 不可選中，1.25 秒後殘暴正義號讀死刑判決（7.7 秒），+174.35 殘暴正義號倒下。</summary>
        internal const double CruiseChaserDefeated = 172.57, DeathSentenceDelay = 1.25, BruteJusticeDefeated = 174.35;
        internal const float DeathSentenceCastTime = 7.7f;

        // 〔FF Logs〕慢場以正義飛踢為零，末世宣言後第二次龍捲風、雙王同時讀條。
        internal const double LastTornadoCast = 173.78, LastTornadoHit = 177.74, BothEnrageAt = 185.98;
        internal const float EternalDarknessP2CastTime = 7.7f; // 483A，非 P3 的 4875

        internal sealed class Finale
        {
            internal bool BruteDown { get; private set; }
            internal bool CruiseDown { get; private set; }
            internal bool BothDown => BruteDown && CruiseDown;
            internal bool Casting { get; private set; }
            internal bool Wiped { get; private set; }
            internal double Shift { get; private set; }
            internal double StartAt { get; private set; } = BothEnrageAt;
            internal double ResolveAt { get; private set; } = double.PositiveInfinity;
            internal bool CanTornado => !CruiseDown && !Casting && !Wiped;

            internal void Defeat(bool brute, double at)
            {
                if (Wiped || (brute ? BruteDown : CruiseDown))
                    return;
                if (brute) BruteDown = true;
                else CruiseDown = true;
                if (BothDown)
                    Shift = Math.Max(0, at - BruteJusticeDefeated);
                else if (!Casting)
                {
                    // 先倒一隻時給另一隻收尾；不能蓋掉已經開始的龍捲風。
                    var ready = at + DeathSentenceDelay;
                    if (brute && at >= LastTornadoCast && at < LastTornadoHit)
                        ready = Math.Max(ready, LastTornadoHit);
                    StartAt = Math.Min(ready, BothEnrageAt);
                }
            }

            internal bool TryStart(double at)
            {
                if (BothDown || Casting || Wiped || at + 1e-7 < StartAt)
                    return false;
                Casting = true;
                ResolveAt = at + (BruteDown ? EternalDarknessP2CastTime : DeathSentenceCastTime);
                return true;
            }

            internal bool TryWipe(double at)
            {
                if (!Casting || Wiped || BothDown || at + 1e-7 < ResolveAt)
                    return false;
                Wiped = true;
                return true;
            }
        }
        /// <summary>退場動作（ActionTimeline 1E39）在不可選中後約 0.09 秒。</summary>
        internal const double ExitAnimationDelay = 0.09;
        internal const double P3FloorEffect = 175.51, AlexanderLine = 177.52;
        internal const double AlexanderAppears = TeaSchedule.P3 - TeaSchedule.P2 + TeaSchedule.TemporalBossEntry;

        // 全程的 P3 會在 P2 結束前先放好兩隻首領。退場回呼延後執行時不能再把它們藏起來。
        internal static bool CanExitP2Boss(bool embedded, double now) => !embedded || now < AlexanderAppears;

        // ── 範圍〔遊戲資料〕〔BossMod〕〔推論〕──

        internal const float BruteJusticeHitbox = 5.4f, CruiseChaserHitbox = 4.998f;
        internal const float ChakramDistance = 21.5f;
        /// <summary>雷射戰輪：從戰輪沿面向的長方形，長 70＋目標圈 3，寬 6。</summary>
        internal const float ChakramLength = 73, ChakramHalfWidth = 3;
        internal const float HawkRadius = 10;
        /// <summary>迴旋碎踢：正面扇形，半徑 5＋目標圈；角度表裡沒有，〔BossMod〕用 90 度。</summary>
        internal const float SpinKickRadius = 5 + CruiseChaserHitbox, SpinKickAngle = 90;
        internal const float CompressionRadius = 8;
        /// <summary>水分攤至少 3 人〔推論〕（記錄檔是 3、3、4 人）；雷分攤恰好 2 人〔BossMod〕〔記錄檔〕。</summary>
        internal const int WaterMinimum = 3, ThunderPlayers = 2;
        internal const float EarthMissileRadius = 5, MineRadius = 5;
        /// <summary>踩地雷的距離〔推論〕：記錄檔生效時踩雷的人離地雷 3.9～5.8 米，但位置取樣有延遲（跑速約 6 米/秒）。</summary>
        internal const float MineTriggerRadius = 3;
        internal const float IceMissileRadius = 6;
        /// <summary>寒冰飛彈的冰圈長到半徑 10〔BossMod〕；活水之怒在這個距離內才會被凍成冰牢〔推論〕（記錄檔 9.26～9.76 米都成功）。</summary>
        internal const float FreezeRadius = 10;
        internal const float EnumerationRadius = 5;
        internal const int EnumerationPlayers = 3;
        /// <summary>活水之怒的吸取〔BossMod〕8 米；〔記錄檔〕第 7 次出現後約 3.9 秒連線到 5.9 米外的 H1（145,120 傷害），第 6 次所有人至少 9 米。</summary>
        internal const float DrainRadius = 8;
        internal const double DrainArmDelay = 3.9;
        internal const float PrisonRadius = 2.88f;
        /// <summary>大火炎放射：朝殘暴正義號目標的扇形，射程 100；角度〔BossMod〕90 度（記錄檔偏 13 度的活水之怒有被消除）。</summary>
        internal const float FlamethrowerRadius = 100, FlamethrowerAngle = 90;
        internal const float RocketPunchRadius = 3;
        internal const int RocketPunchPlayers = 2;
        internal const float SuperJumpRadius = 10;
        /// <summary>
        /// 末世宣言：扇形 90 度〔BossMod〕。射程〔推論〕25.5（25＋輔助施法者的目標圈）：用 25＋殘暴正義號目標圈的 30.4 時，
        /// 記錄檔第 6 次 29.5 米外的 H2 會被打到，但記錄檔 0 人命中。
        /// </summary>
        internal const float ApocalypseRadius = 25.5f, ApocalypseAngle = 90;
        /// <summary>非判決的複製距離〔推論〕：記錄檔傳遞時兩人的取樣距離 0.2～2.9 米，2.1～2.5 米有多次沒有傳遞。</summary>
        internal const float NisiPassRadius = 2;
        // 不同字母實際碰撞採兩個角色各 0.5 米的近身距離，與主動傳遞、規劃餘裕分開。
        internal const float NisiClashRadius = 1f;

        // ── 首領位置〔記錄檔〕第 6 次（坦克把首領拉到的位置；模擬裡由時間軸移動）──

        internal static readonly Vector2 BruteJusticeStart = new Vector2(94, 100), CruiseChaserStart = new Vector2(104, 100);
        internal static readonly Vector2 AlexanderPrimePosition = new Vector2(100, 88);

        /// <summary>首領的移動：從 Start 秒開始走，到 Arrive 秒到達 Position。</summary>
        internal struct BossMove
        {
            internal BossMove(double start, double arrive, float x, float y)
            {
                Start = start;
                Arrive = arrive;
                Position = new Vector2(x, y);
            }

            internal double Start;
            internal double Arrive;
            internal Vector2 Position;
        }

        /// <summary>殘暴正義號（MT 拉）。超級跳躍跳到最遠的人身上（位置由當時決定），之後再走回西南。</summary>
        internal static readonly BossMove[] BruteJusticeMoves =
        {
            new BossMove(3.5, 6.5, 99.44f, 99.90f),
            new BossMove(24.0, 26.5, 96.36f, 90.75f),
            new BossMove(40.0, 43.0, 90.87f, 92.03f),
            new BossMove(72.0, 75.0, 106.55f, 90.84f),
            new BossMove(103.0, 105.0, 102.77f, 87.02f),
            new BossMove(105.0, 107.5, 95.23f, 86.87f),
            new BossMove(107.5, 109.0, 91.33f, 90.01f),
            new BossMove(113.0, 114.5, 94.13f, 88.94f),
            new BossMove(124.0, 125.0, 92.85f, 90.59f),
            new BossMove(133.3, 137.0, 89.04f, 99.14f),
            new BossMove(166.5, 170.5, 91.81f, 103.62f),
        };

        /// <summary>巡航驅逐者（ST 拉）。</summary>
        internal static readonly BossMove[] CruiseChaserMoves =
        {
            new BossMove(3.5, 6.5, 100.11f, 99.87f),
            new BossMove(25.5, 27.2, 102.40f, 107.68f),
            new BossMove(40.0, 43.0, 101.03f, 111.16f),
            new BossMove(64.5, 66.0, 95.47f, 111.11f),
            new BossMove(66.0, 67.5, 93.37f, 111.01f),
            new BossMove(69.0, 71.0, 100.91f, 114.09f),
            new BossMove(76.0, 79.0, 96.21f, 113.15f),
            new BossMove(113.0, 115.5, 87.30f, 105.97f),
            new BossMove(133.3, 137.0, 86.78f, 97.80f),
        };

        /// <summary>某個時刻首領照時間軸應該在的位置（從段落中途開始時用）。超級跳躍之後的殘暴正義號不在這裡處理。</summary>
        internal static Vector2 BossPositionAt(BossMove[] moves, Vector2 start, double time)
        {
            var position = start;
            foreach (var move in moves)
            {
                if (time <= move.Start)
                    break;
                if (time >= move.Arrive)
                {
                    position = move.Position;
                    continue;
                }
                var t = (float)((time - move.Start) / (move.Arrive - move.Start));
                return Vector2.Lerp(position, move.Position, t);
            }
            return position;
        }

        /// <summary>巡航驅逐者限制器減檔時的面向〔記錄檔〕（朝北，電漿護盾出現在正面 4.27 米）。</summary>
        internal const float LimiterCutHeading = -3.04f;
        internal const float ShieldDistance = 4.27f, ShieldHeading = -3.07f;

        // ── 幾何 ──

        /// <summary>以北為 0 度、順時針的方位角（度）與距離中心的距離換算成座標（x 往東、y 往南）。</summary>
        internal static Vector2 Compass(double degrees, float radius)
        {
            var radians = degrees * Math.PI / 180;
            return Center + new Vector2((float)(radius * Math.Sin(radians)), (float)(-radius * Math.Cos(radians)));
        }

        /// <summary>遊戲的面向（0 南、π/2 東）。</summary>
        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);

        internal static Vector2 Forward(float heading) => new Vector2((float)Math.Sin(heading), (float)Math.Cos(heading));

        internal static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            var lengthSquared = ab.LengthSquared();
            if (lengthSquared < 1e-9f)
                return Vector2.Distance(point, a);
            var t = Math.Max(0, Math.Min(1, Vector2.Dot(point - a, ab) / lengthSquared));
            return Vector2.Distance(point, a + ab * t);
        }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

        /// <summary>兩條線段之間的最短距離（相交時為 0）。</summary>
        internal static float SegmentDistance(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
        {
            var da = a2 - a1;
            var db = b2 - b1;
            var denominator = Cross(da, db);
            if (Math.Abs(denominator) > 1e-9f)
            {
                var s = Cross(b1 - a1, db) / denominator;
                var t = Cross(b1 - a1, da) / denominator;
                if (s >= 0 && s <= 1 && t >= 0 && t <= 1)
                    return 0;
            }
            return Math.Min(Math.Min(DistanceToSegment(a1, b1, b2), DistanceToSegment(a2, b1, b2)),
                Math.Min(DistanceToSegment(b1, a1, a2), DistanceToSegment(b2, a1, a2)));
        }

        /// <summary>扇形判定：angle 是全角（度）。</summary>
        internal static bool InCone(Vector2 origin, float heading, float radius, float angle, Vector2 point)
        {
            var offset = point - origin;
            var distance = offset.Length();
            if (distance > radius)
                return false;
            if (distance < 1e-4f)
                return true;
            var cos = Vector2.Dot(offset / distance, Forward(heading));
            return cos >= Math.Cos(angle / 2 * Math.PI / 180) - 1e-6;
        }

        /// <summary>從 origin 沿面向的長方形。</summary>
        internal static bool InRectangle(Vector2 origin, float heading, float length, float halfWidth, Vector2 point)
        {
            var forward = Forward(heading);
            var offset = point - origin;
            var along = Vector2.Dot(offset, forward);
            var across = Math.Abs(Cross(forward, offset));
            return along >= 0 && along <= length && across <= halfWidth;
        }

        /// <summary>
        /// 冰牢遮蔽〔推論〕：從 source（巡航驅逐者）到 point 的線段穿過冰牢（圓），而且 point 在冰牢的另一側，才算躲在冰牢後面。
        /// 記錄檔第 6 次全員站在這個範圍內，0 人被螺旋槳強風打到。
        /// </summary>
        internal static bool Shadowed(Vector2 source, Vector2 blocker, float blockerRadius, Vector2 point)
        {
            var toBlocker = Vector2.Distance(source, blocker);
            if (Vector2.Distance(source, point) <= toBlocker)
                return false;
            return DistanceToSegment(blocker, source, point) <= blockerRadius;
        }

        // ── 蒸氣戰輪與散開〔記錄檔〕──

        /// <summary>兩個戰輪的方位角（度）。</summary>
        internal static double[] ChakramAngles(ChakramLayout layout)
        {
            switch (layout)
            {
                case ChakramLayout.NortheastSouthwest: return new double[] { 45, 225 };
                case ChakramLayout.NorthwestSoutheast: return new double[] { 315, 135 };
                case ChakramLayout.EastWest: return new double[] { 90, 270 };
                default: return new double[] { 0, 180 };
            }
        }

        internal static Vector2 ChakramPosition(ChakramLayout layout, int index) => Compass(ChakramAngles(layout)[index], ChakramDistance);

        /// <summary>戰輪的面向：正對中心再偏 jitter 弧度〔記錄檔〕偏差 0～0.14 弧度（第 1 次有一個 0.52）。</summary>
        internal static float ChakramHeading(ChakramLayout layout, int index, float jitter)
            => HeadingTo(ChakramPosition(layout, index), Center) + jitter;

        /// <summary>每組（坦補＋DPS）原本的方向：MT＋D2 北、H2＋D4 東、ST＋D1 南、H1＋D3 西〔記錄檔〕。</summary>
        internal static double PairHome(int slot)
        {
            switch (slot)
            {
                case MT: case D2: return 0;
                case H2: case D4: return 90;
                case ST: case D1: return 180;
                default: return 270;
            }
        }

        /// <summary>
        /// 散開的方向（度）〔記錄檔〕第 1～7 次：雷射戰輪在斜線時，每組從原本的方向往遠離較近那一道雷射的一側轉 22.5 度；
        /// 雷射穿過原本的方向時順時針轉 45 度；和雷射垂直時不動。南／北的雷射沒有出現過（〔推論〕照同一規則）。
        /// </summary>
        internal static double SpreadAngle(int slot, ChakramLayout layout)
        {
            var home = PairHome(slot);
            var rays = ChakramAngles(layout);
            var nearest = rays.Select(ray => SignedDifference(ray, home)).OrderBy(Math.Abs).First();
            double angle;
            if (Math.Abs(nearest) < 1)
                angle = home + 45;
            else if (Math.Abs(Math.Abs(nearest) - 90) < 1)
                angle = home;
            else
                angle = home + Math.Sign(nearest) * 22.5;
            return Normalize(angle);
        }

        /// <summary>從 from 轉到 to 的角度差（度，−180～180）。</summary>
        internal static double SignedDifference(double from, double to) => Normalize(to - from + 180) - 180;

        internal static double Normalize(double degrees)
        {
            degrees %= 360;
            return degrees < 0 ? degrees + 360 : degrees;
        }

        /// <summary>散開的半徑〔記錄檔〕16～19 米，取 17.5。同一組的坦補在逆時針側、DPS 在順時針側，各偏 10 度。</summary>
        internal const float SpreadRadius = 17.5f;

        /// <summary>
        /// 雷射戰輪時的散開位置。戰輪的面向有偏差時，離雷射中線不到 4.5 米就沿圓周往外推〔自訂〕。
        /// </summary>
        internal static Vector2 SpreadSpot(int slot, TeaP2Plan plan)
        {
            var angle = SpreadAngle(slot, plan.Chakrams) + (IsSupport(slot) ? -10 : 10);
            for (var step = 0; step < 15; step++)
            {
                var spot = Compass(angle, SpreadRadius);
                var nearest = Enumerable.Range(0, 2)
                    .Select(i => new { Index = i, Distance = LaserDistance(plan, i, spot) })
                    .OrderBy(x => x.Distance).First();
                if (nearest.Distance >= 4.5f)
                    return spot;
                // 往遠離這道雷射的方向轉。
                var origin = ChakramPosition(plan.Chakrams, nearest.Index);
                var forward = Forward(ChakramHeading(plan.Chakrams, nearest.Index, plan.ChakramJitter[nearest.Index]));
                var side = Cross(forward, spot - origin);
                var ahead = Cross(forward, Compass(angle + 2, SpreadRadius) - origin);
                angle += Math.Abs(ahead) > Math.Abs(side) ? 2 : -2;
            }
            return Compass(angle, SpreadRadius);
        }

        /// <summary>某點離一道雷射中線的距離。</summary>
        internal static float LaserDistance(TeaP2Plan plan, int chakram, Vector2 point)
        {
            var origin = ChakramPosition(plan.Chakrams, chakram);
            var forward = Forward(ChakramHeading(plan.Chakrams, chakram, plan.ChakramJitter[chakram]));
            return DistanceToSegment(point, origin, origin + forward * ChakramLength);
        }

        // ── 環狀站位：開場、鷹式破壞砲回中與收尾，每人照職能站正八方 ──
        //
        // 繁中服分支（2026-12-18，使用者回報「開場是正八方，現在是斜八方」）：〔記錄檔〕第 3、4、6 次開場（P2 +11～+21）
        // MT 北、ST 南、H1 西、H2 東、D2 東北、D4 東南、D1 西南、D3 西北（各次差 5 度以內，D1 在 226～237 度），
        // 鷹式破壞砲回中（+34.5）也一樣。原本是〔自訂〕的斜八方（整組少 22.5 度）。

        internal static readonly double[] RingAngle = { 0, 180, 270, 90, 225, 45, 315, 135 };

        internal static Vector2 RingSpot(int slot, float radius) => Compass(RingAngle[slot], radius);

        /// <summary>
        /// 開場（正義飛踢到雷射戰輪前）的半徑，首領在中心（目標圈 5.4）。
        /// 繁中服分支（2026-12-18，使用者要求照記錄檔）：〔記錄檔〕第 3、4、6 次離中心約 2.5～3.6 米（原本〔自訂〕7 米）。
        /// 取 3.2 米〔自訂〕：開場時已經有非判決（+15.96），正八方相鄰的兩人一個有、一個沒有，3.2 米時相隔 2.45 米，
        /// 不會進到複製距離（2 米，〔推論〕），也符合走位規劃的 NisiClearance（3 米時只隔 2.30 米）。
        /// </summary>
        internal const float OpeningRadius = 3.2f;
        /// <summary>躲鷹式破壞砲時回到中心的半徑：同開場〔記錄檔〕（原本〔自訂〕5 米）；離各自的落點至少 12.5 米。</summary>
        internal const float HawkRadiusSafe = 3.2f;

        // ── 非判決（Nisi）〔記錄檔，由 38 行狀態清單驗證〕──

        /// <summary>第 1 次傳遞的固定配對：MT↔D2、ST↔D1、H1↔D3、H2↔D4（第 2、3、4、6、7 次相同）。</summary>
        internal static int Partner(int slot)
        {
            switch (slot)
            {
                case MT: return D2;
                case D2: return MT;
                case ST: return D1;
                case D1: return ST;
                case H1: return D3;
                case D3: return H1;
                case H2: return D4;
                default: return H2;
            }
        }

        /// <summary>第 1 次傳遞（+37～47）會合的位置〔自訂〕，依記錄檔第 6 次的大致位置。ST 與 D1 在迴旋碎踢之後另外會合。</summary>
        // 與 SimActorBehaviorController.Enmity.UpdateBossFollow 同一停距。只改坦克的走位目標，
        // 不給首領下移動指令。場邊以可走的最遠點為限，達不到記錄點時接受實際停點。
        internal static Vector2 PullSpot(Vector2 boss, Vector2 desired, float hitbox)
        {
            var delta = desired - boss;
            if (delta.LengthSquared() < 0.01f)
                return InArena(desired);
            return InArena(desired + Vector2.Normalize(delta) * (hitbox + 2.5f));
        }

        private static Vector2 InArena(Vector2 target)
        {
            var delta = target - Center;
            return delta.LengthSquared() > PlanArena * PlanArena
                ? Center + Vector2.Normalize(delta) * PlanArena : target;
        }

        // 迴旋碎踢以讀條當刻的方向判定。優先保留原交接點，若被掃到則往安全側跨步。
        internal static Vector2 KickDodge(Vector2 origin, float heading, float hitbox)
        {
            var reach = hitbox + 5;
            if (!InCone(origin, heading, reach + 0.5f, SpinKickAngle + 10, SpinKickTankSpot))
                return SpinKickTankSpot;
            var side = Forward(heading + (float)Math.PI / 2);
            var a = InArena(origin + side * 5);
            var b = InArena(origin - side * 5);
            if (InCone(origin, heading, reach, SpinKickAngle, a))
                return b;
            if (InCone(origin, heading, reach, SpinKickAngle, b))
                return a;
            return Vector2.DistanceSquared(a, SpinKickPartnerSpot) < Vector2.DistanceSquared(b, SpinKickPartnerSpot) ? a : b;
        }

        internal static readonly Vector2 FlameBossSpot = Compass(22.5, 11.5f);

        // 被拉動後，直接朝活水之怒可能把南側待命人員一起掃入扇形。
        // 從正對開始微調，保留 10 度命中餘裕，也避開場邊與吸取。
        internal static Vector2 AimFlame(TeaP2Context context)
        {
            var origin = context.BruteJustice;
            var rage = context.LiquidRage2;
            var direct = FlamethrowerTankSpot(origin, rage);
            if (!context.GuideBrute || !context.Directed(MT))
                return InArena(direct);
            // 活水之怒②閃避與 MT 引導重疊；此時 DPS 還在東側撤離中。
            // 扇形要看命中時已排定的站位，練習者仍取現場位置。
            var positions = new Vector2[8];
            for (var slot = 1; slot < 8; slot++)
                if (context.Alive(slot))
                    positions[slot] = context.Motion != null && context.Directed(slot)
                        ? context.Motion.PositionAt(slot, FlamethrowerEffect) : context.Position(slot);
            var axis = HeadingTo(origin, rage);
            for (var i = 0; i <= 14; i++)
            {
                var offset = ((i + 1) / 2) * (i % 2 == 0 ? 5 : -5);
                var heading = axis + (float)(offset * Math.PI / 180);
                var point = origin + Forward(heading) * 3.4f;
                if (Vector2.Distance(point, Center) > PlanArena || Vector2.Distance(point, rage) <= DrainRadius + 0.5f)
                    continue;
                var safe = true;
                for (var slot = 1; slot < 8 && safe; slot++)
                    if (context.Alive(slot))
                    {
                        var other = positions[slot];
                        safe = Vector2.Distance(point, other) >= NisiClearance &&
                            !InCone(origin, heading, FlamethrowerRadius, FlamethrowerAngle + 10, other);
                    }
                if (safe)
                    return point;
            }
            return InArena(direct);
        }

        // 規劃後首領仍可能追擊。停下讀條時以實際位置複核，只允許模擬 MT 短距離修正。
        internal static Vector2? AdjustFlameAtCast(TeaP2Context context)
        {
            if (!context.GuideBrute || !context.Directed(MT) || !context.Alive(MT))
                return null;
            var origin = context.BruteJustice;
            var current = context.Position(MT);
            var rage = context.LiquidRage2;
            bool Safe(Vector2 point)
            {
                var heading = HeadingTo(origin, point);
                if (!InCone(origin, heading, FlamethrowerRadius, FlamethrowerAngle - 10, rage))
                    return false;
                for (var slot = 1; slot < 8; slot++)
                    if (context.Alive(slot) && InCone(origin, heading, FlamethrowerRadius, FlamethrowerAngle + 10, context.Position(slot)))
                        return false;
                return true;
            }
            if (Safe(current))
                return null;
            var target = AimFlame(context);
            if (!Safe(target) || Vector2.Distance(current, target) > 6 || DistanceToSegment(rage, current, target) <= DrainRadius)
                return null;
            for (var slot = 1; slot < 8; slot++)
                if (context.Alive(slot) && DistanceToSegment(context.Position(slot), current, target) < NisiClearance)
                    return null;
            return target;
        }

        internal static Vector2 Pass1Spot(int slot)
        {
            switch (slot)
            {
                case MT: return new Vector2(96.5f, 93.0f);
                case D2: return new Vector2(97.4f, 93.5f);
                case H1: return new Vector2(95.0f, 100.0f);
                case D3: return new Vector2(95.2f, 101.0f);
                case H2: return new Vector2(105.0f, 100.0f);
                case D4: return new Vector2(105.2f, 101.0f);
                case ST: return new Vector2(100.5f, 117.5f);
                default: return new Vector2(96.0f, 106.5f);
            }
        }

        /// <summary>迴旋碎踢時 ST 側閃到巡航驅逐者西側，之後 D1 過來會合（第 6 次 D1 在 +47.07 拿到）。</summary>
        internal static readonly Vector2 SpinKickTankSpot = new Vector2(95.5f, 111.0f), SpinKickPartnerSpot = new Vector2(95.6f, 110.0f);

        /// <summary>
        /// 計數的分組〔記錄檔〕：北組 H1＋D2＋D3、南組 H2＋D1＋D4；兩個計數頭標在同一組時 D3 與 D4 對調（第 3 次頭標 D2、D3）。
        /// 回傳北組、南組的「另一名 DPS」（不是 D2、D1 的那一位）。
        /// </summary>
        internal static void EnumerationGroups(int markerA, int markerB, out int northOther, out int southOther)
        {
            northOther = D3;
            southOther = D4;
            bool North(int slot) => slot == D2 || slot == D3;
            if (North(markerA) == North(markerB))
            {
                northOther = D4;
                southOther = D3;
            }
        }

        internal static int[] NorthGroup(int northOther) => new[] { H1, D2, northOther };
        internal static int[] SouthGroup(int southOther) => new[] { H2, D1, southOther };

        /// <summary>計數的站位〔記錄檔〕第 6 次北組在 (100,93.5) 附近、南組在 (100.5,104) 附近；彼此至少 3.3 米（避免非判決被複製）〔自訂〕。</summary>
        internal static readonly Vector2 NorthHealer = new Vector2(99.0f, 97.4f), NorthD2 = new Vector2(100.0f, 93.8f), NorthOther = new Vector2(102.5f, 97.0f);
        internal static readonly Vector2 SouthHealer = new Vector2(99.0f, 102.6f), SouthD1 = new Vector2(100.0f, 106.2f), SouthOther = new Vector2(102.5f, 103.0f);

        /// <summary>第 2 次傳遞（+68～72）的配對：MT↔D2、ST↔D1、H1↔北組另一名 DPS、H2↔南組另一名 DPS。</summary>
        internal static int Pass2Partner(int slot, int northOther, int southOther)
        {
            switch (slot)
            {
                case MT: return D2;
                case D2: return MT;
                case ST: return D1;
                case D1: return ST;
                case H1: return northOther;
                case H2: return southOther;
                default: return slot == northOther ? H1 : H2;
            }
        }

        /// <summary>
        /// 第 3 次傳遞（+96～100）：非判決在坦補身上時，DPS 走到「持有自己判決字母」的坦補旁邊；
        /// 在 DPS 身上時，走到「判決是自己持有字母」的坦補旁邊（第 7 次的方向）。找不到時回傳 -1。
        /// </summary>
        internal static int Pass3Target(int dps, int[] holding, int[] judgment)
        {
            if (holding[dps] >= 0)
                return Enumerable.Range(0, 4).Where(t => judgment[t] == holding[dps]).DefaultIfEmpty(-1).First();
            return Enumerable.Range(0, 4).Where(t => holding[t] >= 0 && holding[t] == judgment[dps]).DefaultIfEmpty(-1).First();
        }

        // 練習時 NPC 的擦撞不算交接。每次只接受該段指定的配對，不能因靠得更近而搶走字母。
        // 路線壓力測試仍用未套保護的 StepNisi 來找實際相撞的路徑。
        internal static bool PracticeContact(int a, int b, double now, int[] letters, int[] judgment,
            Func<int, bool> simulated, Func<int, TeaP2Stage> stage)
        {
            if (!simulated(a) && !simulated(b))
                return true;
            if (letters[a] >= 0 && letters[b] >= 0)
                return false;
            bool Pair(int id) => now >= Stages[id].Start && stage(id)?.IsExempt(a, b) == true;
            if (now < Stages[StagePass2Healers].Start)
                return Pair(StagePass1) || Pair(StagePass1OffTank);
            if (now < Stages[StagePass3].Start)
                return Pair(StagePass2Healers) || Pair(StagePass2MainTank) || Pair(StagePass2OffTank);
            // 第三次傳完後舊字母陸續到期，禁止在水雷③或冰牢排隊時提早回傳。
            var recipient = letters[a] < 0 ? a : b;
            var incoming = letters[a] < 0 ? letters[b] : letters[a];
            if (incoming < 0 || judgment[recipient] != incoming)
                return false;
            if (now < Stages[StageWater3Dps].Start)
                return Pair(StagePass3);
            return Pair(StageRowsSupport);
        }

        /// <summary>
        /// 終審閉庭〔記錄檔〕第 4 次一人沒拿到就全滅：每個活著的人身上的非判決字母都要和自己的判決相同。回傳不符合的人。
        /// </summary>
        internal static int[] VerdictFailures(int[] holding, int[] judgment, Func<int, bool> alive)
            => Enumerable.Range(0, holding.Length).Where(slot => alive(slot) && judgment[slot] >= 0 && holding[slot] != judgment[slot]).ToArray();

        /// <summary>躲螺旋槳強風時一字排開的順序（離冰牢由近到遠）〔記錄檔〕第 3、4、6 次都是 α、β、δ、γ。</summary>
        internal static readonly int[] RowOfLetter = { 0, 1, 3, 2 };

        /// <summary>
        /// 躲螺旋槳強風的四排位置〔自訂〕：沿巡航驅逐者經過冰牢的方向排在冰牢後面，同一排是同一字母的坦補與 DPS（互相傳非判決）。
        /// 排的方向在冰牢遮蔽範圍內往場地中心轉，讓四排都在場地半徑 17 米內；直排放不下時改用 HideCluster 的四個點，任何情況都不排到電網外。回傳各排中心與指向場地中心那一側的單位向量。
        /// </summary>
        internal static Vector2[] HideRows(Vector2 cruiseChaser, Vector2 prison, out Vector2 inward)
        {
            // 優先固定 X，從冰牢往正北排。整條線一起平移，不能逐點裁切。
            foreach (var spacing in new[] { 2.8f, 2.65f, 2.5f })
                for (var step = 0; step <= 24; step++)
                {
                    var x = prison.X + 0.1f * step;
                    var line = Enumerable.Range(0, 4).Select(k =>
                        new Vector2(x, prison.Y - PrisonRadius - 0.65f - k * spacing)).ToArray();
                    if (line.All(point => Vector2.Distance(point, Center) <= PlanArena - 0.25f &&
                        Shadowed(cruiseChaser, prison, PrisonRadius, point - Vector2.UnitX * 0.5f) &&
                        Shadowed(cruiseChaser, prison, PrisonRadius, point + Vector2.UnitX * 0.5f)))
                    {
                        inward = Vector2.UnitX;
                        return line;
                    }
                }
            var toPrison = prison - cruiseChaser;
            var distance = toPrison.Length();
            var baseHeading = HeadingTo(cruiseChaser, prison);
            var half = Math.Asin(Math.Min(1, PrisonRadius / Math.Max(PrisonRadius, distance)));
            // 留 0.9 米的餘裕：排的中心線離冰牢邊緣至少這麼多。
            var limit = Math.Max(0, half - Math.Atan2(0.9, distance));
            Vector2[] rows = null;
            var chosenInward = Vector2.UnitX;
            // 先找全部在半徑 17 米內的排法，找不到再放寬到 18.5 米（電網在 20 米）。
            // 冰牢靠牆時，改以冰牢為軸轉向場內，逐排檢查陰影。場外直排逐點拉回會壓縮不同字母的間距。
            foreach (var (arena, pivot) in new[] { (17f, false), (PlanArena, false), (PlanArena, true) })
            {
                var origin = pivot ? prison : cruiseChaser;
                var lead = pivot ? 0f : distance;
                foreach (var (gap, spacing) in new[] { (1.2f, 2.9f), (1.2f, 2.6f), (0.8f, 2.5f), (0.6f, 2.4f) })
                {
                    for (var step = 0; step <= 40 && rows == null; step++)
                    {
                        foreach (var sign in step == 0 ? new[] { 1 } : new[] { 1, -1 })
                        {
                            var offset = sign * step * Math.PI / 180;
                            if (!pivot && Math.Abs(offset) > limit)
                                continue;
                            var heading = (float)(baseHeading + offset);
                            var forward = Forward(heading);
                            var candidate = Enumerable.Range(0, 4)
                                .Select(k => origin + forward * (lead + PrisonRadius + gap + spacing * k)).ToArray();
                            var normal = new Vector2(-forward.Y, forward.X);
                            if (Vector2.Dot(normal, Center - candidate[1]) < 0)
                                normal = -normal;
                            if (candidate.All(row => Vector2.Distance(row + normal * 1.0f, Center) <= arena && Vector2.Distance(row - normal * 1.0f, Center) <= arena)
                                && candidate.All(row => Shadowed(cruiseChaser, prison, PrisonRadius, row - normal * 0.6f)
                                    && Shadowed(cruiseChaser, prison, PrisonRadius, row + normal * 0.6f)))
                            {
                                rows = candidate;
                                chosenInward = normal;
                                break;
                            }
                        }
                    }
                    if (rows != null)
                        break;
                }
                if (rows != null)
                    break;
            }
            if (rows == null)
            {
                // 繁中服分支（使用者日誌 2026-12-22）：練習者把巡航驅逐者拉到冰牢東北方時，冰牢後方到電網只剩 3 米多，直排放不下。
                // 原本照樣往外排，把 ST 送進電網。改在陰影裡找彼此分開的四點；連四點都找不到時，至少留在電網內。
                var forward = Forward(baseHeading);
                chosenInward = new Vector2(-forward.Y, forward.X);
                if (Vector2.Dot(chosenInward, Center - prison) < 0)
                    chosenInward = -chosenInward;
                rows = HideCluster(cruiseChaser, prison, forward, chosenInward)
                    ?? Enumerable.Range(0, 4).Select(k => InArena(prison + forward * (PrisonRadius + 0.6f + 2.4f * k))).ToArray();
            }
            inward = chosenInward;
            return rows;
        }

        /// <summary>
        /// 直排放不下時的四個躲藏點〔自訂〕：在冰牢的陰影與電網內的格點裡，選彼此最近距離最大的四點。
        /// 依離冰牢的遠近排列（和直排相同）；可用的點不到四個時回傳 null。
        /// </summary>
        private static Vector2[] HideCluster(Vector2 cruiseChaser, Vector2 prison, Vector2 forward, Vector2 inward)
        {
            const float step = 0.75f, margin = 0.4f;
            var points = new List<Vector2>();
            for (var depth = PrisonRadius + 0.4f; depth <= PrisonRadius + 8; depth += step)
                for (var k = -6; k <= 6; k++)
                {
                    var point = prison + forward * depth + inward * (k * step);
                    if (Vector2.Distance(point, Center) <= PlanArena
                        && Shadowed(cruiseChaser, prison, PrisonRadius - margin, point))
                        points.Add(point);
                }
            if (points.Count < 4)
                return null;

            Vector2[] best = null;
            var widest = 0f;
            for (var a = 0; a < points.Count; a++)
                for (var b = a + 1; b < points.Count; b++)
                {
                    var ab = Vector2.DistanceSquared(points[a], points[b]);
                    if (ab <= widest)
                        continue;
                    for (var c = b + 1; c < points.Count; c++)
                    {
                        var abc = Math.Min(ab, Math.Min(Vector2.DistanceSquared(points[a], points[c]), Vector2.DistanceSquared(points[b], points[c])));
                        if (abc <= widest)
                            continue;
                        for (var d = c + 1; d < points.Count; d++)
                        {
                            var all = Math.Min(abc, Math.Min(Vector2.DistanceSquared(points[a], points[d]),
                                Math.Min(Vector2.DistanceSquared(points[b], points[d]), Vector2.DistanceSquared(points[c], points[d]))));
                            if (all <= widest)
                                continue;
                            widest = all;
                            best = new[] { points[a], points[b], points[c], points[d] };
                        }
                    }
                }
            return best;
        }

        /// <summary>相同字母在同一點交接，不分內外兩列。</summary>
        internal const float RowHalfGap = 0f;
        /// <summary>坦補走進排之前先在內側 4 米等〔自訂〕（離其他排的 DPS 至少 4.9 米）。</summary>
        internal const float RowApproach = 4f;

        // ── 水、雷壓縮〔記錄檔〕第 2、3、4、6、7 次 ──

        /// <summary>
        /// 一次水、雷分攤的成員。round 為 1～3。規則〔推論，記錄檔第 3、4、6 次一致〕：
        /// 雷＝雷持有者＋（第 1 次）沒有水的補師／（第 2、3 次）上一個水持有者；
        /// 水＝水持有者＋（第 1、2 次）D1 與雷的人以外的 DPS／（第 3 次）雷的人以外的所有非坦克。坦克不參加；D1 第 1、2 次跟著 ST。
        /// </summary>
        internal static TeaP2WaterThunder WaterThunderGroups(int round, int waterHolder, int thunderHolder, int previousWaterHolder, Func<int, bool> alive)
        {
            var result = new TeaP2WaterThunder();
            var partner = round == 1
                ? (waterHolder == H1 ? H2 : waterHolder == H2 ? H1 : -1)
                : previousWaterHolder;
            var thunder = new List<int>();
            if (thunderHolder >= 0)
                thunder.Add(thunderHolder);
            if (partner >= 0 && partner != thunderHolder && partner != waterHolder && alive(partner))
                thunder.Add(partner);
            var water = new List<int>();
            if (waterHolder >= 0)
                water.Add(waterHolder);
            var pool = round == 3 ? new[] { H1, H2, D1, D2, D3, D4 } : new[] { D2, D3, D4 };
            if (round != 3 && waterHolder == D1)
                pool = new[] { D1, D2, D3, D4 };
            foreach (var slot in pool)
                if (!water.Contains(slot) && !thunder.Contains(slot) && alive(slot))
                    water.Add(slot);
            result.Water = water.ToArray();
            result.Thunder = thunder.ToArray();
            return result;
        }

        /// <summary>水分攤的位置〔記錄檔〕第 6 次：第 1 次在西、第 2、3 次在東邊場邊。第一個是持有者。</summary>
        internal static readonly Vector2[][] WaterSpots =
        {
            new[] { new Vector2(86.0f, 100.0f), new Vector2(87.1f, 96.2f), new Vector2(90.3f, 100.5f), new Vector2(86.8f, 105.5f) },
            new[] { new Vector2(117.4f, 100.0f), new Vector2(117.4f, 102.9f), new Vector2(113.4f, 102.2f), new Vector2(113.6f, 97.0f) },
            new[] { new Vector2(117.8f, 99.8f), new Vector2(113.3f, 96.4f), new Vector2(112.0f, 99.6f), new Vector2(112.8f, 103.2f) },
        };

        /// <summary>雷分攤的位置〔記錄檔〕第 6 次：第 1 次在中央偏東、第 2 次在中央、第 3 次在西。第一個是持有者。</summary>
        internal static readonly Vector2[][] ThunderSpots =
        {
            new[] { new Vector2(104.5f, 99.5f), new Vector2(100.5f, 99.8f) },
            new[] { new Vector2(99.8f, 97.3f), new Vector2(99.8f, 102.0f) },
            new[] { new Vector2(89.6f, 100.3f), new Vector2(91.3f, 96.2f) },
        };

        /// <summary>不參加分攤的人的位置。</summary>
        internal static Vector2 OutsideSpot(int round, int slot)
        {
            switch (round)
            {
                case 1:
                    // D1 離開 ST 3 米以上：+51.96 起始持有者的非判決到期，之後再靠近會太早複製到〔自訂〕。
                    return slot == MT ? new Vector2(91.5f, 88.5f) : slot == ST ? SpinKickTankSpot : new Vector2(98.6f, 108.6f);
                case 2:
                    return slot == MT ? new Vector2(104.7f, 85.0f) : slot == ST ? new Vector2(90.9f, 112.8f) : new Vector2(101.5f, 111.0f);
                default:
                    return slot == MT ? new Vector2(93.2f, 84.5f) : new Vector2(91.1f, 112.5f);
            }
        }

        /// <summary>依打亂的順序把水分攤的其他成員放到各點，雷分攤照持有者、搭檔。</summary>
        internal static void AssignSpots(TeaP2WaterThunder groups, int round, int[] order)
        {
            var water = WaterSpots[round - 1];
            if (groups.Water.Length > 0)
                groups.Spots[groups.Water[0]] = water[0];
            var others = groups.Water.Skip(1).ToArray();
            // 4 人時三個點都用；3 人時用打亂後的前兩個點。
            var slots = order.Where(i => i < 3).ToArray();
            for (var i = 0; i < others.Length && i < slots.Length; i++)
                groups.Spots[others[i]] = water[1 + slots[i]];
            var thunder = ThunderSpots[round - 1];
            for (var i = 0; i < groups.Thunder.Length && i < thunder.Length; i++)
                groups.Spots[groups.Thunder[i]] = thunder[i];
        }

        /// <summary>
        /// 下一個水持有者：被打到的其他人裡離持有者最近的（〔記錄檔〕11 次中 8 次符合，〔自訂〕一律用最近）；
        /// 下一個雷持有者：雷分攤裡的另一個人（雷分攤恰好 2 人）。
        /// </summary>
        internal static int Nearest(int holder, IEnumerable<int> hit, Func<int, Vector2> position)
            => hit.Where(slot => slot != holder).OrderBy(slot => Vector2.DistanceSquared(position(slot), position(holder))).DefaultIfEmpty(-1).First();

        /// <summary>照預定的站位推算三次水、雷分攤的成員與接手的人（從段落中途開始時設定狀態用）。</summary>
        internal static TeaP2WaterThunder[] PlannedWaterThunder(TeaP2Plan plan)
        {
            var rounds = new TeaP2WaterThunder[3];
            var water = plan.WaterStart;
            var thunder = plan.ThunderStart;
            var previous = -1;
            for (var round = 1; round <= 3; round++)
            {
                var groups = WaterThunderGroups(round, water, thunder, previous, _ => true);
                AssignSpots(groups, round, plan.WaterOrder[round - 1]);
                groups.NextWater = Nearest(water, groups.Water, slot => groups.Spots[slot]);
                groups.NextThunder = groups.Thunder.Where(slot => slot != thunder).DefaultIfEmpty(-1).First();
                rounds[round - 1] = groups;
                previous = water;
                water = groups.NextWater;
                thunder = groups.NextThunder;
            }
            return rounds;
        }

        // ── 其他站位〔記錄檔〕第 6 次與〔自訂〕──

        /// <summary>大地飛彈的兩個目標（離殘暴正義號最遠的兩人，記錄檔一律是 D3、D4）站的位置，以及之後往外閃的位置（地雷放在這裡）。</summary>
        internal static readonly Vector2 MissileD3 = new Vector2(113.0f, 113.0f), MissileD4 = new Vector2(99.2f, 118.9f);
        internal static readonly Vector2 MineD3 = new Vector2(108.6f, 116.4f), MineD4 = new Vector2(104.8f, 117.9f);
        /// <summary>D3、D4 從地雷那裡回到計數位置時，北組的人先繞到東邊再往北（不穿過南組）〔自訂〕。</summary>
        internal static readonly Vector2 NorthReturnWaypoint = new Vector2(108.5f, 103.0f);
        /// <summary>
        /// D3、D4 等大地飛彈落下（+62.66）才從地雷那裡回去集合〔記錄檔〕第 6 次：D3 在 +62.66 還在閃開的位置，
        /// +63.72 已經往北 5.8 米（約 +62.75 出發）。
        /// </summary>
        internal const double MissileReturnDepart = 62.75;

        /// <summary>
        /// 飛彈齊發時 ST 在巡航驅逐者南邊（比 D3、D4 近殘暴正義號，不會被大地飛彈選中）〔記錄檔〕第 6 次 +58.7～+62.66 在 (95.5,111.4)。
        /// 原本是 (95.5,116.5)，離 D4 的落點只有 4.4 米（範圍 5 米），只靠 +61.8 走開才沒被打到（2026-12-16 改回記錄檔的位置）。
        /// </summary>
        internal static readonly Vector2 MissileTankSouth = new Vector2(95.5f, 111.4f);
        /// <summary>寒冰飛彈的位置：ST 在活水之怒①西南 9.3 米、MT 在北 9.4 米〔記錄檔〕；不是寒冰的 MT 在西北等〔記錄檔〕9.0 米。</summary>
        internal static Vector2 IceSpot(int tank, Vector2 liquidRage)
            => tank == ST ? liquidRage + new Vector2(0.4f, 9.3f) : liquidRage + new Vector2(0.0f, -9.4f);
        internal static Vector2 MainTankWait(Vector2 liquidRage) => liquidRage + new Vector2(-0.3f, -9.1f);
        /// <summary>不是寒冰的 ST 在巡航驅逐者附近等，之後踩地雷。</summary>
        internal static readonly Vector2 OffTankMineWait = new Vector2(99.0f, 112.0f);

        /// <summary>第 2 次傳遞：MT 沿 y≈90.5 往東走，D2 過去會合；ST 踩完地雷後在東南等 D1〔記錄檔〕+70.57、+72.23。</summary>
        internal static readonly Vector2 Pass2MainTank = new Vector2(97.0f, 90.4f), Pass2D2 = new Vector2(97.6f, 91.2f);
        internal static readonly Vector2 Pass2OffTank = new Vector2(105.5f, 113.5f), Pass2D1 = new Vector2(105.0f, 112.6f);

        /// <summary>大火炎放射：MT 站在殘暴正義號往活水之怒②方向 3.4 米處〔記錄檔〕(109.59,92.40)，讓扇形蓋到活水之怒②。</summary>
        internal static Vector2 FlamethrowerTankSpot(Vector2 bruteJustice, Vector2 liquidRage)
        {
            var direction = liquidRage - bruteJustice;
            return direction.LengthSquared() < 1e-6f ? bruteJustice + new Vector2(3.4f, 0) : bruteJustice + Vector2.Normalize(direction) * 3.4f;
        }

        /// <summary>
        /// 水、雷②之後 DPS 在南邊等（D1、D4 從北側打電漿護盾），避開大火炎放射的扇形〔自訂〕。
        /// 彼此至少 2.9 米（2026-12-16 改：原本 D1–D4 只差 2.28 米，DPS 身上是不同字母時太近）。
        /// <para>
        /// 繁中服分支（2026-12-20）：原本 D4 (98.4,106.6)–D2 (101.0,107.0) 只差 2.63 米，不符合上面的 2.9 米。
        /// D2 改成 (101.3,107.3)（往東南 0.42 米）、D3 改成 (104.2,106.4)（往東 0.45 米，免得 D2–D3 變成 2.69 米）；
        /// 由西到東 D1、D4、D2、D3 的順序與南邊的位置不變，間距 2.97、2.98、3.04 米，D3 離大火炎放射扇形的邊緣仍有約 13 度。
        /// 執行模型（TeaP2ExecutionTests）：非判決傳遞③時相鄰的 DPS 字母不同、起點只差 2.63 米，走位規劃 400 種組合裡有 165 次只能用沒有預留誤差的路線，
        /// 改間距後 83 次（其餘由 WaitingClear 解決）。
        /// </para>
        /// </summary>
        internal static Vector2 DpsWaitSpot(int slot)
        {
            switch (slot)
            {
                case D1: return new Vector2(95.6f, 105.6f);
                case D4: return new Vector2(98.4f, 106.6f);
                case D2: return new Vector2(101.3f, 107.3f);
                default: return new Vector2(104.2f, 106.4f);
            }
        }

        /// <summary>水、雷③之後，原本在東邊水分攤的補師先到東南等（離活水之怒③超過 8 米，不擋 DPS 的路）〔自訂〕。</summary>
        internal static readonly Vector2 SupportStaging = new Vector2(105.5f, 108.5f);

        /// <summary>終審閉庭之後：MT、ST 在西南分攤雙重火箭拳擊〔記錄檔〕，其他人在西北。</summary>
        internal static Vector2 AfterVerdictSpot(int slot)
        {
            switch (slot)
            {
                case MT: return new Vector2(85.8f, 104.8f);
                case ST: return new Vector2(84.9f, 104.7f);
                case H1: return new Vector2(87.0f, 91.0f);
                case H2: return new Vector2(88.5f, 93.5f);
                case D1: return new Vector2(85.0f, 93.0f);
                case D2: return new Vector2(86.5f, 95.5f);
                case D3: return new Vector2(89.0f, 90.5f);
                default: return new Vector2(85.5f, 90.0f);
            }
        }

        /// <summary>超級跳躍：D3 跑到東邊當最遠的人〔記錄檔〕第 3、6 次都是 D3；末世宣言時站到首領南側 5.4 米。</summary>
        internal static readonly Vector2 SuperJumpBait = new Vector2(115.65f, 101.88f);
        internal const float ApocalypseSideStep = 5.4f;

        /// <summary>擊破之後全員回到中央〔自訂〕。</summary>
        internal const float EndRadius = 3;

        // ── 非判決的預定持有（從段落中途開始時設定狀態、單元測試用）──

        /// <summary>第 1 次傳遞後：起始持有者保留自己的，配對的另一人拿到同一字母。</summary>
        internal static int[] HoldingAfterPass1(TeaP2Plan plan)
        {
            var holding = (int[])plan.InitialNisi.Clone();
            for (var slot = 0; slot < 8; slot++)
                if (plan.InitialNisi[slot] < 0)
                    holding[slot] = plan.InitialNisi[Partner(slot)];
            return holding;
        }

        /// <summary>第 2 次傳遞後：起始持有者（的舊非判決已到期）從計數分組的搭檔拿回一份；另一組身上的是第 1 次拿到的。</summary>
        internal static int[] HoldingAfterPass2(TeaP2Plan plan, int northOther, int southOther)
        {
            var pass1 = HoldingAfterPass1(plan);
            var holding = (int[])pass1.Clone();
            for (var slot = 0; slot < 8; slot++)
                if (plan.InitialNisi[slot] >= 0)
                    holding[slot] = pass1[Pass2Partner(slot, northOther, southOther)];
            return holding;
        }

        /// <summary>起始持有者那一組（第 2 次傳遞後持有、第 3 次傳遞時給出）。</summary>
        internal static bool InStartingGroup(TeaP2Plan plan, int slot) => plan.InitialNisi[slot] >= 0;

        // ── 模擬隊員的走位（依時間排列的各段）〔自訂〕──
        //
        // 非判決只要靠近就會複製，不同字母碰在一起兩人都會陣亡，所以各段的路線由 PlanStage 依時間安排（見下方「走位規劃」）。

        /// <summary>
        /// 各段的名稱、開始走與預定到位的時間，以及最晚到位的時間（Deadline，下一個機制之前；走位規劃讓人晚走或繞路時不能超過）〔自訂〕。
        /// </summary>
        internal static readonly (string Name, double Start, double Arrive, double Deadline)[] Stages =
        {
            ("開場站位", 0.0, 3.0, 3.5),
            ("雙坦回八方", 6.5, 9.5, 10.5),
            ("雷射戰輪散開", 23.0, 28.0, 29.7),                     // 雷射戰輪 30.20
            ("鷹式破壞砲回中", 30.3, 33.8, 34.0),                   // 鷹式破壞砲 34.48
            ("非判決傳遞①", 37.0, 39.5, 41.0),
            ("非判決傳遞①：散開", 40.1, 41.1, 44.0),
            ("迴旋碎踢側閃", 44.2, 45.8, 46.1),                     // 迴旋碎踢 46.58
            ("非判決傳遞①：D1 與 ST", 46.7, 47.5, 47.8),
            ("水雷①", 47.8, 50.6, 50.9),                            // 引爆 51.18
            // 繁中服分支（2026-12-20，第二次審查）：最晚到位 56.0 → 57.0〔自訂〕。吸取另外避開，下一個要站好的是大地飛彈
            // （59.67 打離殘暴正義號最遠的兩人，D3、D4 要在落點），56.0 沒有對應的機制。原因：練習者本人是 D2 時不會讓 D3 先過，
            // D3 要等他過了再走，56.0 來不及（執行模型 100 種組合有 3 種 D3 找不到路線）；示範模式照樣先試準時的走法。
            ("活水之怒①：DPS 先走", 51.3, 53.6, 57.0),              // 吸取 55.71 另外避開；大地飛彈 59.67
            ("活水之怒①：坦補再走", 53.7, 56.0, 57.0),
            ("大地飛彈閃避", 59.9, 61.4, 62.0),                     // 大地飛彈 62.66
            ("計數集合與寒冰", 61.8, 65.8, 66.3),                   // 計數 66.69
            ("非判決傳遞②：補師", 66.9, 67.8, 68.5),
            ("踩地雷與 MT 東移", 66.9, 70.6, 71.5),                 // 地雷爆炸 73.92
            ("非判決傳遞②：補師散開", 68.4, 69.4, 69.6),
            ("非判決傳遞②：D2 與 MT", 69.6, 70.5, 71.2),
            ("非判決傳遞②：D1 與 ST", 70.9, 72.2, 72.5),
            ("非判決傳遞②：D2 散開", 71.1, 71.9, 72.5),
            ("水雷②：DPS 先走", 72.5, 76.4, 78.5),
            ("非判決傳遞②：D1 散開", 72.8, 73.6, 76.0),
            ("水雷②：坦補再走", 76.5, 79.6, 80.5),                  // 引爆 80.94
            ("活水之怒②閃避", 81.3, 84.0, 87.0),                    // 吸取 85.47 另外避開；大火炎放射 90.05
            ("大火炎放射：MT 對準活水之怒②", 82.4, 84.5, 86.0),     // 大火炎放射讀條 85.85
            ("非判決傳遞③", 96.0, 98.5, 100.5),
            ("非判決傳遞③：散開", 99.1, 100.1, 101.0),
            ("水雷③：DPS 先走", 101.0, 104.4, 106.5),
            ("水雷③：坦補再走", 104.5, 109.6, 110.2),               // 引爆 110.69
            ("活水之怒③：補師先離開", 110.8, 112.6, 113.5),
            ("躲冰牢：持毒者先排隊", 112.7, 118.5, 120.0),
            ("躲冰牢：同字母接毒（非判決傳遞④）", 119.2, 126.5, 128.8), // 螺旋槳強風 129.04
            ("雙重火箭拳擊站位", 133.4, 137.5, 138.0),
            ("超級跳躍：D3 跑到最遠", 150.5, 154.5, 155.0),
            ("末世宣言：D3 側閃", 157.0, 158.8, 159.1),             // 末世宣言 159.18
            ("回到西邊", 164.6, 168.5, 169.0),
            ("收尾", 175.6, 178.5, 179.0),
        };

        internal const int StageOpening = 0, StageOpeningRing = 1, StageSpread = 2, StageHawk = 3, StagePass1 = 4, StagePass1Apart = 5, StageSpinKick = 6,
            StagePass1OffTank = 7, StageWater1 = 8, StageRage1Dps = 9, StageRage1Support = 10, StageEarthMissile = 11, StageEnumeration = 12,
            StagePass2Healers = 13, StageMines = 14, StagePass2HealersApart = 15, StagePass2MainTank = 16, StagePass2OffTank = 17,
            StagePass2MainTankApart = 18, StageWater2Dps = 19, StagePass2OffTankApart = 20, StageWater2Support = 21, StageRage2 = 22,
            StageFlamethrower = 23, StagePass3 = 24, StagePass3Apart = 25, StageWater3Dps = 26, StageWater3Support = 27, StageRage3 = 28,
            StageRowsDps = 29, StageRowsSupport = 30, StageRocketPunch = 31, StageSuperJump = 32, StageApocalypse = 33, StageReturn = 34,
            StageEnd = 35;

        /// <summary>傳完非判決後退開的距離（離搭檔）與離其他人至少的距離〔自訂〕。</summary>
        internal const float ApartDistance = 3.2f, ApartClear = 3.0f;

        /// <summary>
        /// 傳完非判決後退開的位置〔自訂〕（繁中服分支，2026-12-18）：離搭檔 ApartDistance，先試原本從搭檔指向自己的方向，
        /// 再每 30 度往兩側試；要在場內、離其他人至少 ApartClear。都不行時取離其他人最遠的一點。
        /// </summary>
        internal static Vector2 ApartSpot(int slot, int partner, TeaP2Context context)
        {
            var from = context.Position(partner);
            var away = context.Position(slot) - from;
            var baseAngle = away.LengthSquared() < 1e-4f ? 0 : Math.Atan2(away.X, -away.Y) * 180 / Math.PI;
            var others = Enumerable.Range(0, 8).Where(other => other != slot && context.Alive(other)).Select(context.Position).ToArray();
            Vector2 best = from;
            var bestClear = float.MinValue;
            for (var k = 0; k <= 12; k++)
            {
                var offset = (k + 1) / 2 * 30 * (k % 2 == 1 ? 1 : -1);
                var radians = (baseAngle + offset) * Math.PI / 180;
                var point = from + new Vector2((float)Math.Sin(radians), (float)-Math.Cos(radians)) * ApartDistance;
                if (Vector2.Distance(point, Center) > PlanArena - 1)
                    continue;
                var clear = others.Length == 0 ? float.MaxValue : others.Min(other => Vector2.Distance(other, point));
                if (clear >= ApartClear)
                    return point;
                if (clear > bestClear)
                {
                    bestClear = clear;
                    best = point;
                }
            }
            return best;
        }

        /// <summary>
        /// 建立一段走位：目標位置與途經點。context 提供當下的狀況（水雷的持有者、活水之怒與冰牢的位置、非判決的持有、隊員現在的位置）。
        /// 已陣亡的人不在清單裡。
        /// </summary>
        internal static TeaP2Stage BuildStage(int id, TeaP2Context context)
        {
            if (id != StageRowsDps || context.Motion == null)
                return BuildRoute(id, context, false);
            var before = context.Motion.Snapshot();
            var direct = BuildRoute(id, context, false);
            if (direct.Unresolved.Count == 0)
                return direct;
            // 玩家從東側橫穿時，改讓持毒 DPS 從自己字母的側面進入，再檢查整組路線。
            var original = context.Motion.Snapshot();
            context.Motion.Restore(before);
            var alternate = BuildRoute(id, context, true);
            if (alternate.Unresolved.Count < direct.Unresolved.Count)
                return alternate;
            context.Motion.Restore(original);
            return direct;
        }

        private static TeaP2Stage BuildRoute(int id, TeaP2Context context, bool sideEntry)
        {
            var plan = context.Plan;
            var stage = new TeaP2Stage(id, Stages[id].Name, Stages[id].Start, Stages[id].Arrive, Stages[id].Deadline);
            void Set(int slot, Vector2 target)
            {
                if (context.Alive(slot))
                    stage.Targets[slot] = target;
            }
            void All(Func<int, Vector2> target)
            {
                for (var slot = 0; slot < 8; slot++)
                    Set(slot, target(slot));
            }
            void Apart(int slot)
            {
                if (!context.Alive(slot))
                    return;
                var partner = Enumerable.Range(0, 8).Where(other => other != slot && context.Alive(other))
                    .OrderBy(other => Vector2.Distance(context.Position(other), context.Position(slot))).DefaultIfEmpty(-1).First();
                // 還沒傳完（兩人身上不是同一個字母）就不退開，免得傳到一半被拉走。
                if (partner < 0 || context.Nisi[slot] < 0 || context.Nisi[slot] != context.Nisi[partner])
                    return;
                Set(slot, ApartSpot(slot, partner, context));
                stage.Exempt(slot, partner);
            }
            var rounds = context.Rounds;
            switch (id)
            {
                case StageOpening:
                    All(slot => RingSpot(slot, OpeningRadius));
                    if (context.GuideBrute && context.Directed(MT))
                        Set(MT, PullSpot(context.BruteJustice, BruteJusticeMoves[0].Position, context.BruteRadius));
                    if (context.GuideCruise && context.Directed(ST))
                        Set(ST, PullSpot(context.CruiseChaserHide, CruiseChaserMoves[0].Position, context.CruiseRadius));
                    break;
                case StageOpeningRing:
                    Set(MT, RingSpot(MT, OpeningRadius));
                    Set(ST, RingSpot(ST, OpeningRadius));
                    break;
                case StageSpread:
                    All(slot => SpreadSpot(slot, plan));
                    break;
                case StageHawk:
                    All(slot => RingSpot(slot, HawkRadiusSafe));
                    break;
                case StagePass1:
                    All(Pass1Spot);
                    stage.Exempt(MT, D2);
                    stage.Exempt(H1, D3);
                    stage.Exempt(H2, D4);
                    break;
                // 繁中服分支（2026-12-18，使用者要求「傳完毒之後盡量散開，不然沒有毒的人很快又會沾到毒」）：
                // 傳完後走過去的人退開（傳遞①是接毒的人）。傳遞①的 D1 與 ST 之後 0.3 秒就接水雷①、傳遞④要排到終審閉庭，這兩次不另外散開。
                case StagePass1Apart:
                    foreach (var slot in new[] { D2, D3, D4, MT, H1, H2 })
                        if (!InStartingGroup(plan, slot))
                            Apart(slot);
                    break;
                case StagePass2HealersApart:
                    Apart(H1);
                    Apart(H2);
                    break;
                case StagePass2MainTankApart:
                    Apart(D2);
                    break;
                case StagePass2OffTankApart:
                    Apart(D1);
                    break;
                case StagePass3Apart:
                    foreach (var dps in new[] { D1, D2, D3, D4 })
                        Apart(dps);
                    break;
                case StageSpinKick:
                    Set(ST, context.KickHeading.HasValue && context.Directed(ST)
                        ? KickDodge(context.KickOrigin ?? context.CruiseChaserHide, context.KickHeading.Value, context.CruiseRadius)
                        : SpinKickTankSpot);
                    break;
                case StagePass1OffTank:
                    // ST 因實際扇形改側閃時，D1 仍要到同一個交接點。
                    Set(D1, context.KickHeading.HasValue && context.Directed(ST)
                        ? InArena(KickDodge(context.KickOrigin ?? context.CruiseChaserHide, context.KickHeading.Value, context.CruiseRadius)
                            + (SpinKickPartnerSpot - SpinKickTankSpot))
                        : SpinKickPartnerSpot);
                    stage.Exempt(ST, D1);
                    break;
                case StageWater1:
                    WaterThunderTargets(stage, rounds[0], 1, context);
                    break;
                case StageRage1Dps:
                    Set(D1, SouthD1);
                    Set(D2, NorthD2);
                    Set(D3, MissileD3);
                    Set(D4, MissileD4);
                    break;
                case StageRage1Support:
                    Set(H1, NorthHealer);
                    Set(H2, SouthHealer);
                    Set(MT, OutsideSpot(1, MT));
                    Set(ST, MissileTankSouth);
                    break;
                case StageEarthMissile:
                    Set(D3, MineD3);
                    Set(D4, MineD4);
                    break;
                case StageEnumeration:
                    Set(context.NorthOther, NorthOther);
                    stage.Via(context.NorthOther, NorthReturnWaypoint);
                    Set(context.SouthOther, SouthOther);
                    // 北組、南組的另一名 DPS 就是大地飛彈的兩個目標（D3、D4），回來的路線會穿過自己的落點，
                    // 要等飛彈落下才走（2026-12-16 使用者回報：示範模式 D3 提早出發被大地飛彈打到）。
                    stage.Depart[context.NorthOther] = MissileReturnDepart;
                    stage.Depart[context.SouthOther] = MissileReturnDepart;
                    // 繁中服分支（2026-12-20，第二次審查）：路線沒有經過飛彈落點的人，照 MissileReturnDepart 找不到路線時可以提早出發（Earliest；
                    // 規劃器檢查大地飛彈的範圍）。原因：北組是 D4 時，他從 D3 的西邊出發、繞到東邊，一定會穿過 D3 回南組的路線；
                    // 示範模式由 D3 等他先過，練習者本人是 D3 時不會等，D4 晚走又趕不上計數（66.69），執行模型 8 個職能輪流當練習者、
                    // 各 100 種組合時，D3 當練習者有 18 種組合 D4 找不到路線（最近 2.26 米，非判決 2 米就複製）。
                    stage.Earliest[context.NorthOther] = stage.Start;
                    stage.Earliest[context.SouthOther] = stage.Start;
                    Set(plan.IceTank, IceSpot(plan.IceTank, context.LiquidRage1));
                    if (plan.IceTank == ST)
                        Set(MT, MainTankWait(context.LiquidRage1));
                    else
                        Set(ST, OffTankMineWait);
                    break;
                case StagePass2Healers:
                    Set(H1, NorthOther + new Vector2(-0.9f, 0.1f));
                    Set(H2, SouthOther + new Vector2(-0.9f, -0.1f));
                    stage.Exempt(H1, context.NorthOther);
                    stage.Exempt(H2, context.SouthOther);
                    break;
                case StageMines:
                    Set(MT, Pass2MainTank);
                    if (context.Alive(ST))
                    {
                        var from = context.Position(ST);
                        var mines = context.Mines.OrderBy(m => Vector2.Distance(from, m)).ToArray();
                        Set(ST, Pass2OffTank);
                        foreach (var mine in mines)
                            stage.Via(ST, mine);
                    }
                    break;
                case StagePass2MainTank:
                    Set(D2, Pass2D2);
                    stage.Exempt(MT, D2);
                    break;
                case StagePass2OffTank:
                    Set(D1, Pass2D1);
                    stage.Exempt(ST, D1);
                    break;
                case StageWater2Dps:
                    // 不豁免傳遞②的配對（2026-12-16 改）：兩人字母相同時本來就不算衝突；豁免時規劃器會讓 DPS 在搭檔旁邊等到
                    // 自己的非判決到期，又從搭檔複製一份，傳遞③就拿不到判決的字母。
                    WaterThunderTargets(stage, rounds[1], 2, context, dps: true);
                    // D2 已經離開交接點。趁判決讀條前先拉到北北東，留出南側待命區。
                    if (context.GuideBrute && context.Directed(MT) && !rounds[1].Spots.ContainsKey(MT))
                        Set(MT, PullSpot(context.BruteJustice, FlameBossSpot, context.BruteRadius));
                    break;
                case StageWater2Support:
                    WaterThunderTargets(stage, rounds[1], 2, context, dps: false);
                    break;
                case StageRage2:
                    foreach (var slot in new[] { D1, D2, D3, D4 })
                        Set(slot, DpsWaitSpot(slot));
                    break;
                case StageFlamethrower:
                    Set(MT, AimFlame(context));
                    break;
                case StagePass3:
                    foreach (var dps in new[] { D1, D2, D3, D4 })
                    {
                        if (!context.Alive(dps))
                            continue;
                        var target = Pass3Target(dps, context.Holding, plan.Judgment);
                        if (target < 0 || !context.Alive(target))
                            continue;
                        var at = context.Position(target);
                        var from = context.Position(dps);
                        var away = from - at;
                        Set(dps, at + (away.LengthSquared() < 1e-4f ? new Vector2(0, 1) : Vector2.Normalize(away)) * 1.0f);
                        stage.Exempt(dps, target);
                    }
                    break;
                case StageWater3Dps:
                    WaterThunderTargets(stage, rounds[2], 3, context, dps: true);
                    break;
                case StageWater3Support:
                    WaterThunderTargets(stage, rounds[2], 3, context, dps: false);
                    // ST 不分攤時先沿西南側繞開雷圈，再從西側把 CC 拉到冰牢南方。
                    if (context.GuideCruise && context.Directed(ST) && !rounds[2].Spots.ContainsKey(ST))
                        Set(ST, new Vector2(83.8f, 108.5f));
                    break;
                case StageRage3:
                    if (context.GuideCruise && context.Directed(ST))
                        Set(ST, PullSpot(context.CruiseChaserHide, context.Prison + new Vector2(1.3f, 5.97f), context.CruiseRadius));
                    foreach (var slot in new[] { H1, H2 })
                    {
                        if (rounds[2].Water.Contains(slot))
                            Set(slot, SupportStaging);
                        else if (rounds[2].Thunder.Contains(slot))
                            Set(slot, ThunderSupportStaging);
                    }
                    break;
                case StageRowsDps:
                case StageRowsSupport:
                {
                    var rows = HideRows(context.CruiseChaserHide, context.Prison, out var inward);
                    var first = id == StageRowsDps;
                    var guide = context.GuideCruise && context.Directed(ST);
                    for (var letter = 0; letter < 4; letter++)
                    {
                        var support = Enumerable.Range(0, 4).First(slot => plan.Judgment[slot] == letter);
                        var dps = Enumerable.Range(4, 4).First(slot => plan.Judgment[slot] == letter);
                        var row = rows[RowOfLetter[letter]];
                        var supportHas = context.Nisi[support] == letter;
                        var dpsHas = context.Nisi[dps] == letter;
                        // 傳遞③後，起始組的舊狀態會先消失。兩人同時有或都無時才依原分組推算。
                        var holder = (supportHas != dpsHas ? supportHas : !InStartingGroup(plan, support)) ? support : dps;
                        var receiver = holder == support ? dps : support;
                        var approach = InArena(row + inward * RowApproach);
                        if (first)
                        {
                            if (!guide || holder != ST)
                                Set(holder, row);
                            if (holder == support && (!guide || holder != ST))
                            {
                                stage.Depart[holder] = stage.Start + (holder == MT ? 0 : holder == ST ? 2.2 : 1.3);
                                stage.Approach[holder] = approach;
                            }
                            // 第三個水池在東側，無毒 DPS 需先離開吸取範圍，在接毒線外等待。
                            if (sideEntry && holder == dps && context.Directed(dps))
                                stage.Approach[holder] = approach;
                            if (receiver == dps)
                                Set(dps, InArena(row + inward * 15));
                            continue;
                        }

                        if (guide && support == ST)
                        {
                            stage.Depart[ST] = PropellerCast;
                            stage.Approach[ST] = approach;
                        }
                        if ((guide && holder == ST) || (context.CheckRowPositions && context.Directed(holder)
                            && Vector2.Distance(context.Position(holder), row) > 0.1f))
                            Set(holder, row);
                        Set(receiver, row);
                        if (receiver == support)
                            stage.Approach[receiver] = approach;
                        if (guide && context.Nisi[ST] == plan.Judgment[ST])
                            stage.Depart[receiver] = 125.9;
                        stage.Exempt(support, dps);
                    }
                    break;
                }
                case StageRocketPunch:
                    All(AfterVerdictSpot);
                    break;
                case StageSuperJump:
                    Set(D3, SuperJumpBait);
                    break;
                case StageApocalypse:
                    Set(D3, context.JumpLanding + new Vector2(0, ApocalypseSideStep));
                    break;
                case StageReturn:
                    Set(D3, AfterVerdictSpot(D3));
                    Set(MT, context.GuideBrute && context.Directed(MT)
                        ? PullSpot(context.BruteJustice, BruteJusticeMoves[BruteJusticeMoves.Length - 1].Position, context.BruteRadius)
                        : new Vector2(86.5f, 104.0f));
                    break;
                case StageEnd:
                    All(slot => RingSpot(slot, EndRadius));
                    break;
            }
            PlanStage(stage, context);
            return stage;
        }

        /// <summary>水雷③之後，雷分攤的補師先往中央挪開（讓 DPS 走到冰牢後面排隊）〔自訂〕。</summary>
        internal static readonly Vector2 ThunderSupportStaging = new Vector2(95.5f, 101.0f);

        /// <summary>一次水雷的站位：分攤的成員到各自的點，沒參加的人到 OutsideSpot。dps 有值時只排 DPS（true）或坦補（false）。</summary>
        private static void WaterThunderTargets(TeaP2Stage stage, TeaP2WaterThunder groups, int round, TeaP2Context context, bool? dps = null)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!context.Alive(slot) || dps.HasValue && dps.Value != IsDps(slot))
                    continue;
                if (groups.Spots.TryGetValue(slot, out var spot))
                    stage.Targets[slot] = spot;
                else if (IsTank(slot) || slot == D1)
                    stage.Targets[slot] = OutsideSpot(round, slot);
            }
        }

        // ── 非判決的判定 ──

        /// <summary>
        /// 非判決的一次判定（模擬每 0.1 秒一次，單元測試用同一套）：先清掉過期與陣亡的人；
        /// 兩名持有不同字母的人在 NisiClashRadius 內——兩人都陣亡（〔攻略〕Materia Raiding：不同的非判決碰在一起，兩人都會死；距離是〔推論〕），
        /// 記在 clashes；沒有非判決的人在持有者的 NisiPassRadius 內——從最近的持有者複製一份新的 36 秒〔記錄檔〕，記在 copies。
        /// 身上已有字母的人不會再拿到〔推論〕；相撞的人不再複製給別人〔自訂〕。
        /// </summary>
        internal static void StepNisi(int[] letter, double[] until, double time, Func<int, Vector2> position, Func<int, bool> alive,
            List<(int A, int B)> clashes, List<(int Slot, int From)> copies,
            Func<int, int, bool> mayTouch = null)
        {
            var count = letter.Length;
            for (var slot = 0; slot < count; slot++)
                if (letter[slot] >= 0 && (time >= until[slot] - 1e-3 || !alive(slot)))
                    letter[slot] = -1;
            var positions = new Vector2[count];
            for (var slot = 0; slot < count; slot++)
                positions[slot] = position(slot);
            var clashed = new bool[count];
            for (var a = 0; a < count; a++)
                for (var b = a + 1; b < count; b++)
                    if (letter[a] >= 0 && letter[b] >= 0 && letter[a] != letter[b]
                        && Vector2.Distance(positions[a], positions[b]) <= NisiClashRadius
                        && (mayTouch == null || mayTouch(a, b)))
                    {
                        clashes?.Add((a, b));
                        clashed[a] = clashed[b] = true;
                    }
            var before = (int[])letter.Clone();
            for (var slot = 0; slot < count; slot++)
            {
                if (before[slot] >= 0 || !alive(slot))
                    continue;
                var from = -1;
                var nearest = float.MaxValue;
                for (var other = 0; other < count; other++)
                {
                    if (before[other] < 0 || clashed[other])
                        continue;
                    var distance = Vector2.Distance(positions[other], positions[slot]);
                    if (distance <= NisiPassRadius && distance < nearest && (mayTouch == null || mayTouch(slot, other)))
                    {
                        nearest = distance;
                        from = other;
                    }
                }
                if (from < 0)
                    continue;
                letter[slot] = before[from];
                until[slot] = time + NisiSeconds;
                copies?.Add((slot, from));
            }
        }

        // ── 走位規劃〔自訂〕──
        //
        // 「可能一人有非判決、一人沒有」或「可能拿著不同字母」的兩人（這一段與前一段還沒結束的傳遞配對除外），
        // 在任何時刻都要相距 NisiClearance 以上；也要避開活水之怒的吸取、大地飛彈與地雷。
        // 做法：照移動預測（TeaP2Motion）每 0.1 秒檢查；有衝突時先晚一點出發，再繞路，到位不能比原定晚。

        /// <summary>
        /// 規劃時上述兩人至少保持的距離〔自訂〕。複製距離 NisiPassRadius 2 米是〔推論〕；
        /// 〔記錄檔〕第 6 次不同字母的兩人最近 2.40 米（沒有人陣亡）。
        /// </summary>
        internal const float NisiClearance = 2.35f;
        /// <summary>
        /// 規劃時預留的時間誤差（秒）〔自訂〕（繁中服分支，2026-12-18）：某人在某個時刻的位置，當作「預測位置前後 TimingSlack 秒內路線上的任何一點」。
        /// 使用者回報水雷①時 H1 與 D4 相向交錯而陣亡：規劃器預測兩人最近 2.44 米（門檻 2.35），只差 0.09 米；
        /// 實際起步早晚差零點幾秒，相向跑時每 0.1 秒就差 1.3 米，所以交錯的時間點要錯開，不能只看同一個時刻的距離。
        /// 取 0.15 秒：單元測試讓一半人早、一半人晚起步掃描過（亂數種子 19 的 200 輪；0.15 秒另用種子 23、29 各 200 輪確認結果相同）——
        /// 不預留時，早晚差 0.1 秒（±0.05）就有 16～25% 的組合碰到、差 0.2 秒有 59～74%；
        /// 0.15 秒時差 0.1 秒為 0、差 0.2 秒約 5%（0.1、0.12、0.2 秒都比較差：太小擋不住誤差，太大則更多人找不到路線、只能退回原本條件）。
        /// 重播量到的起步延遲是 0.40～0.51 秒。
        /// </summary>
        internal const double TimingSlack = 0.15;
        /// <summary>
        /// 正在轉彎的人再多留的距離〔自訂〕（繁中服分支，2026-12-18）：客戶端把位置封包平滑成曲線，經過途經點時會切彎。
        /// 重播檔（同一次回報）量到 H1 在途經點切了約 0.45 米。直線走到終點是準的，所以只在前後 TimingSlack 秒內有轉彎時才加
        /// （冰牢後方的行列只隔 2.35～3.0 米，直線走進去不能多要求距離）。
        /// </summary>
        internal const float PathSlack = 0.3f;
        /// <summary>危險範圍外再留的距離〔自訂〕。</summary>
        internal const float HazardMargin = 0.5f;
        /// <summary>還在傳遞的兩人預測靠到這個距離內才算碰到〔自訂〕（比傳遞距離 NisiPassRadius 少 0.6 米，涵蓋起步早晚約 0.1 秒）。</summary>
        internal const float PassContact = NisiPassRadius - 0.6f;
        /// <summary>還在傳遞的兩人預測碰到後至少再留的秒數〔自訂〕（非判決每 0.1 秒判定一次；下指令後還要約 0.45 秒才真的起步）。</summary>
        internal const double PassHold = 0.3;
        /// <summary>
        /// 還在傳遞的兩人在預測裡已經停下、相距不到 NisiPassRadius＋PassReach 時，這一段至少等到開始後 PassSettle 秒才走〔自訂〕。
        /// 走完的人在下一段開始時改用實際（客戶端）位置預測（當時的 TeaP2.SyncMotion，現在是 SyncPositions），客戶端還在追伺服器位置，預測裡就永遠碰不到；
        /// 執行模型量到（TeaP2ExecutionTests）傳遞②的 D1 在水雷②開始時離 ST 2.2 米，只要再等 0.3 秒就會碰到，取 0.5 秒。
        /// </summary>
        internal const double PassSettle = 0.5;
        /// <summary>
        /// 見 PassSettle：兩人實際相距不到 NisiPassRadius＋PassReach（3.5 米）才等〔自訂〕（繁中服分支，2026-12-19）。
        /// 客戶端追伺服器位置時最多還差約 1.5 米（執行模型量到傳遞②的 D1 與 ST 在水雷②開始時相距 2.2 米）。
        /// </summary>
        internal const float PassReach = 1.5f;
        /// <summary>
        /// 走位規劃用嚴格條件時，危險範圍的開始時間再提前的秒數〔自訂〕（繁中服分支，2026-12-20）。
        /// 原因（審查）：規劃完才下指令，整段照規劃花的時間延後（Postpone），原本離開活水之怒①吸取範圍只留約 0.1 秒，
        /// 執行模型只讓「活水之怒①：坦補再走」的規劃慢 0.2 秒，40 種組合有 6 種被吸取。
        /// 取 TimingSlack＋0.2 秒：涵蓋起步早晚（TimingSlack）與遊戲裡多數段落的規劃時間；嚴格條件找不到時退回原本的時間（見 StagePlanner.Choose）。
        /// 更晚的延後由 Revise 處理。
        /// </summary>
        internal const double HazardLead = TimingSlack + 0.2;
        /// <summary>Revise 試著照原本的時間出發時，至少要早這麼多秒才重新選〔自訂〕（繁中服分支，2026-12-20；規劃多數只花 0.01～0.05 秒，不值得為這點時間重新規劃）。</summary>
        internal const double ReviseGain = 0.05;
        /// <summary>
        /// 這一段還沒規劃的人，在自己的出發時間＋StartLag（起步前）之後再算 WaitingClear 秒，先規劃的人都要把他當成站在原地避開〔自訂〕（繁中服分支，2026-12-20）。
        /// <para>
        /// 原因：PlanStage 依序規劃，原本還沒規劃的人完全不看（_waiting），先規劃的人可能直接從還沒出發的人身邊或腳下經過，
        /// 後規劃的人起步前就被擦過，怎麼晚出發、繞路都躲不掉，只能退回沒有預留誤差的路線（Tight），客戶端起步早晚不同時就相撞。
        /// 執行模型（TeaP2ExecutionTests，2026-12-20）：活水之怒②閃避時 D4 衝刺從 D3、D2 的起點旁邊經過、非判決傳遞③ D4 從 D1 身邊經過，
        /// 400 種組合裡傳遞③有 Tight 的 83 次、活水之怒②閃避 16 次（已修正 DpsWaitSpot 的間距之後），每人起步不同（0.10～0.25 秒、平滑 0.20～0.38 秒）時 2 種組合相撞。
        /// 取 2×TimingSlack（0.3 秒，起步後約 1.8 米，接近 NisiClearance）：只站到起步前時傳遞③還有 30 次 Tight；0.3 秒時 400 種組合 0 次；0.6、1.0 秒時躲冰牢：DPS 排隊反而出現 2～3 次。
        /// </para>
        /// </summary>
        internal const double WaitingClear = 2 * TimingSlack;
        /// <summary>
        /// 完整的預留誤差（TimingSlack、PathSlack）找不到路線時，先改用這個比例的預留誤差再找，還是找不到才退回只保持 NisiClearance 的原本條件〔自訂〕（繁中服分支，2026-12-20）。
        /// 記在 TeaP2Stage.Narrow（模擬端寫一般日誌）。
        /// <para>
        /// 原因：原本直接退回沒有預留誤差的條件，執行模型（TeaP2ExecutionTests）裡這些路線在每人起步不同時會相撞（躲冰牢：DPS 排隊，400 種組合 1～2 種）。
        /// 其他改善（試其他順序、衝刺）之後，一般情況已經用不到；目前只在「大地飛彈閃避」的規劃特別慢（0.5 秒）時出現：
        /// D3、D4 晚到閃避位置，地雷放得偏了 0.4 米，計數集合與寒冰時 D3 要在地雷啟動前離開、又要讓穿過來的 D4 先過，
        /// 100 種組合 9～18 種只能預留一半誤差（沒有人陣亡）。
        /// </para>
        /// </summary>
        internal const double NarrowFactor = 0.5;
        /// <summary>
        /// 規劃檢查危險範圍時，客戶端切彎用的平滑時間常數〔自訂〕（繁中服分支，2026-12-20；見 StagePlanner.ClientPath）。
        /// <para>
        /// 原因：判定用客戶端位置（伺服器位置的一階低通），經過途經點時往內側切彎；危險範圍原本只檢查預測的路線（多留 HazardMargin 0.5 米）。
        /// 一階低通以 7.8 米／秒經過 90 度轉彎，往內切的距離〔推論，數值模擬〕：τ 0.35 秒約 0.98 米、0.38 秒約 1.06 米、0.45 秒約 1.23 米。
        /// 執行模型：活水之怒①：坦補再走時，拿水分攤的補師往南繞再往東，轉彎點離活水之怒① 只有約 8.9 米（吸取 8 米），
        /// 客戶端較慢（起步 0.2～0.3 秒、平滑 0.4～0.5 秒）時 400 種組合有 64 種被吸取；加上這個檢查後 10 種。
        /// 取 0.38 秒（〔記錄檔〕重播擬合 0.34～0.36 秒，加一點餘量）。加上這個檢查找不到路線時，照原本的條件（不看切彎）再找（見 StagePlanner.ChooseStrict），
        /// 不會因此多出只能退回原本條件的人。
        /// </para>
        /// </summary>
        internal const double CutTau = 0.38;
        /// <summary>
        /// 客戶端切彎從出發前多久開始推〔自訂〕（繁中服分支，2026-12-20 第二次審查；見 StagePlanner.ClientPath）：約 4 倍 CutTau，之前的差距衰減到 2% 以下。
        /// </summary>
        internal const double CutWarmup = 1.5;

        /// <summary>
        /// 一段走位最多比開始時間提早多少秒規劃〔自訂〕（繁中服分支，2026-12-20；見 PlanTime）。
        /// <para>
        /// 原因：模擬端在排程執行緒上規劃，規劃完才下指令，花的時間整段延後（Postpone）。延後對時間固定的機制是直接的風險：
        /// 「活水之怒①：坦補再走」的水分攤持有者站在活水之怒①腳下，53.7 才走、55.71 吸取，用跑的、不繞路也只剩約 0.1 秒；
        /// 執行模型（TeaP2ExecutionTests）只讓這一段規劃慢 0.5 秒，100 種組合 8 種（每人起步不同時 26 種）被吸取，Revise 也救不回來（衝刺都來不及）。
        /// 離線量到一段規劃平均約 6 毫秒、最慢的段落（躲冰牢：DPS 排隊、活水之怒②閃避、非判決傳遞③）0.1～0.8 秒；遊戲裡日誌量過 0.03～0.9 秒
        /// （同一天加上粗篩後，單執行緒量 400 種組合平均約 2 毫秒、最慢約 0.22 秒，在躲冰牢：DPS 排隊）。
        /// 取 1 秒：涵蓋量到的規劃時間；再提早，練習者本人（不受指揮）的位置就越舊（規劃時用當下的位置預測他照原路線走）。
        /// </para>
        /// </summary>
        internal const double PlanLeadMax = 1.0;
        /// <summary>規劃用到的狀況改變之後，至少再等這麼久才提前規劃〔自訂〕（同一時刻的節點順序、活水之怒是引爆後另外排程出現的）。</summary>
        internal const double PlanInputMargin = 0.05;

        /// <summary>
        /// 走位規劃用到的狀況（TeaP2Context）會改變的時間（繁中服分支，2026-12-20；見 PlanTime）：三隻活水之怒出現（位置改成實際的持有者位置）、
        /// 大地飛彈與地雷讀條（落點改成 D3、D4 當時的位置）、活水之怒照預定消失的時間（沒消失時改成一直都在）、狀態清除（非判決清掉）、超級跳躍落地（側閃的位置）。
        /// </summary>
        internal static readonly double[] PlanInputChanges =
        {
            CompressionBurst[0] + LiquidRageDelay, CompressionBurst[1] + LiquidRageDelay, CompressionBurst[2] + LiquidRageDelay,
            EarthMissileCast, MineCast, IcePrisonAppears, ShieldAppears, PrisonGone, StatusesCleared, SuperJumpEffect,
        };

        /// <summary>傳完非判決後退開的段落：要看傳遞是否已經完成（BuildStage 的 Apart），不提前規劃。</summary>
        internal static bool PlansOnPassResult(int id)
            => id == StagePass1Apart || id == StagePass2HealersApart || id == StagePass2MainTankApart || id == StagePass2OffTankApart || id == StagePass3Apart;

        /// <summary>
        /// 這一段什麼時候規劃（繁中服分支，2026-12-20）：開始時間前 PlanLeadMax 秒，但不早於規劃用到的狀況最後一次改變（PlanInputChanges）＋PlanInputMargin、
        /// 不早於上一段的規劃時間（依序規劃）；開場站位與傳完非判決後退開的段落（PlansOnPassResult）在開始時間才規劃。
        /// 提前規劃時，受指揮的人的位置用移動預測在開始時間的位置（TeaP2Motion.PositionAt），出發時間仍不早於開始時間，
        /// 規劃花的時間只要不超過提前的時間，就不會延後出發（超過的部分照舊由 Postpone、Revise 處理）。
        /// 非判決與活著的人用規劃當下的狀況：提前的這段時間裡才完成的傳遞，由 WaitForPendingPasses 讓兩人等到傳完（並延長兩人的豁免）。
        /// </summary>
        internal static double PlanTime(int id)
        {
            var start = Stages[id].Start;
            if (id <= 0 || PlansOnPassResult(id))
                return start;
            var at = start - PlanLeadMax;
            // 鎖定扇形後才能選側閃點，不能在讀條前取一仇的面向。
            if (id == StageSpinKick)
                at = Math.Max(at, SpinKickCast + PlanInputMargin);
            foreach (var change in PlanInputChanges)
                if (change <= start + 1e-9 && change + PlanInputMargin > at)
                    at = change + PlanInputMargin;
            return Math.Min(start, Math.Max(at, PlanTime(id - 1)));
        }

        /// <summary>
        /// 提前規劃前先看前幾段排定、還沒送出的出發（比所屬段落的開始時間晚出發的人；departures 是排定的時間）：有排在這一段開始時間之前的
        /// （含已經到時間、排在同一時刻後面還沒送出的），改在最後一個出發之後（不早於現在）PlanInputMargin 秒才規劃
        /// （繁中服分支，2026-12-20 第二次審查；TeaP2.PlanStageAhead 與執行模型共用）。
        /// 回傳 null 為現在規劃；否則是改規劃的時間（不晚於開始時間；等於開始時間時由開始時間的節點規劃，同 2026-12-19 以前）。
        /// <para>
        /// 原因：規劃期間排程執行緒停住，排在這段時間的出發要等規劃完才送出，那個人實際比預測晚走，這一段卻照他準時出發規劃。
        /// 執行模型（示範模式，每段輪流假設規劃花 0.5 秒）：活水之怒①：坦補再走在 +52.7 提前規劃時，活水之怒①：DPS 先走的 D2（排在 +52.8 出發）
        /// 晚 0.4 秒才走，和照預測出發的 H1 最近只差 1.92 米，H1 複製到 D2 的字母，之後的傳遞一連串相撞（3500 輪有 1 輪）。
        /// 等出發送出再規劃，提前的時間變短；規劃超過開始時間的部分照舊由 Postpone、Revise 處理。
        /// </para>
        /// </summary>
        internal static double? DeferPlanTime(double now, double start, IEnumerable<double> departures)
        {
            var last = double.NaN;
            foreach (var depart in departures)
                if (depart < start - 1e-9 && !(depart <= last))
                    last = depart;
            return double.IsNaN(last) ? (double?)null : Math.Min(start, Math.Max(now, last) + PlanInputMargin);
        }

        /// <summary>
        /// 規劃一段之前：把移動預測對齊實際位置（TeaP2Motion.Sync），回傳規劃用的位置（繁中服分支，2026-12-20 第二次審查：TeaP2.PlanAndIssue 與執行模型共用，
        /// 原本兩邊各寫一次，執行模型只照示範模式寫，沒有測到練習者本人的情況）。
        /// 提前規劃（now 早於開始時間 start）時，活著的人都用移動預測在開始時間的位置：受指揮的人照指令的預測，練習者本人照 FollowActual 的預測
        /// （離路線太遠時站在實際位置）。active 為 false 的人（實體不存在）不對齊，位置照 actual。
        /// </summary>
        internal static Vector2[] SyncPositions(TeaP2Motion motion, IReadOnlyList<Vector2> actual, Func<int, bool> active, Func<int, bool> alive,
            Func<int, bool> directed, double now, double start)
        {
            var positions = actual.ToArray();
            for (var slot = 0; slot < positions.Length; slot++)
                if (active(slot))
                    motion.Sync(slot, actual[slot], now, directed(slot));
            if (now < start - 1e-6)
                for (var slot = 0; slot < positions.Length; slot++)
                    if (active(slot) && alive(slot))
                        positions[slot] = motion.PositionAt(slot, start);
            return positions;
        }

        /// <summary>
        /// 提前規劃的段落在開始時間重新規劃的門檻：練習者本人的實際位置離規劃時預測的位置超過這個距離〔自訂〕（繁中服分支，2026-12-20 第二次審查）。
        /// 規劃器對每個人的預測預留約 1 米的誤差（TimingSlack 0.15 秒×6 米／秒＋PathSlack），超過就照開始時間的實際位置重新規劃（同 2026-12-19 以前在開始時間規劃）。
        /// </summary>
        internal const float ReplanDistance = 1.0f;

        internal static bool BossPlanStale(Vector2? planned, Vector2 actual)
            => !planned.HasValue || Vector2.DistanceSquared(planned.Value, actual) > 0.25f * 0.25f;

        /// <summary>提前規劃時記下的狀況（繁中服分支，2026-12-20 第二次審查；見 EarlyPlan、EarlyPlanStale）。</summary>
        internal sealed class TeaP2EarlyPlan
        {
            internal TeaP2EarlyPlan(TeaP2Stage stage, bool[] alive, Vector2?[] expected)
            {
                Stage = stage;
                Alive = alive;
                Expected = expected;
            }

            internal TeaP2Stage Stage { get; }
            /// <summary>規劃時每個人是否活著。</summary>
            internal bool[] Alive { get; }
            /// <summary>練習者本人（不受指揮、活著的人）規劃時預測在開始時間的位置；其他人為 null。</summary>
            internal Vector2?[] Expected { get; }
        }

        /// <summary>提前規劃完記下狀況（positions 是 SyncPositions 回傳的位置）。</summary>
        internal static TeaP2EarlyPlan EarlyPlan(TeaP2Stage stage, IReadOnlyList<Vector2> positions, Func<int, bool> active, Func<int, bool> alive, Func<int, bool> directed)
            => new TeaP2EarlyPlan(stage, Enumerable.Range(0, 8).Select(alive).ToArray(),
                Enumerable.Range(0, 8).Select(slot => active(slot) && alive(slot) && !directed(slot) ? positions[slot] : (Vector2?)null).ToArray());

        /// <summary>
        /// 提前規劃的段落到了開始時間要不要重新規劃（繁中服分支，2026-12-20 第二次審查）：規劃後到開始時間之間有人陣亡（或復活），
        /// 或練習者本人離規劃時預測的位置超過 ReplanDistance。回傳 true 時 slot 是那個人，distance 是離預測的距離（存活改變時為 -1）。
        /// <para>
        /// 原因：提前規劃用的是規劃當下的狀況。陣亡的人原本在開始時間規劃會排除（水雷分攤的成員與站位也會重排），提前規劃時要等到開始時間才知道；
        /// 練習者本人沒有照預測走時，規劃器以為的位置和實際差很多，模擬隊員可能和他相撞。開始時間重新規劃就和 2026-12-19 以前一樣用實際的位置與存活。
        /// </para>
        /// </summary>
        internal static bool EarlyPlanStale(TeaP2EarlyPlan plan, Func<int, bool> active, Func<int, bool> alive, Func<int, Vector2> actual, out int slot, out float distance)
        {
            for (slot = 0; slot < 8; slot++)
            {
                distance = -1;
                if (!active(slot))
                    continue;
                if (plan.Alive[slot] != alive(slot))
                    return true;
                if (plan.Expected[slot] is Vector2 expected && (distance = Vector2.Distance(actual(slot), expected)) > ReplanDistance)
                    return true;
            }
            slot = -1;
            distance = -1;
            return false;
        }

        /// <summary>
        /// 作廢一段已經規劃的走位（繁中服分支，2026-12-20 第二次審查；在開始時間重新規劃前）：移除這一段排進移動預測的移動（從規劃時的出發時間起，
        /// 同 TeaP2Stage.ReplaceFrom）。之後的段落要先作廢（它們的預測接在這一段後面）。模擬端另外取消這一段排定的指令。
        /// </summary>
        internal static void DiscardPlan(TeaP2Stage stage, TeaP2Motion motion)
        {
            foreach (var slot in stage.Targets.Keys)
                motion.Truncate(slot, stage.ReplaceFrom(slot));
        }

        /// <summary>玩家停步或即將橫穿路線時，從隊員目前位置繞過玩家。保留尚未經過的途經點、終點與交接豁免。</summary>
        internal static List<Vector2> AvoidPlayer(TeaP2Context context, TeaP2Stage stage, int slot, int player, double now, Vector2 velocity = default)
        {
            var motion = context.Motion;
            if (!context.Directed(slot) || context.Directed(player) || !context.Alive(slot) || !context.Alive(player)
                || context.Nisi[slot] == context.Nisi[player] || !motion.IsMoving(slot, now))
                return null;
            // 改道後使用新路線的起步時間。不同字母不可沿用先前傳遞的豁免。
            var depart = motion.LastDepart(slot);
            if (depart < stage.DepartOf(slot) - 1e-6 || !motion.TryLeg(slot, depart, out var path, out var speed))
                return null;
            if ((context.Nisi[slot] < 0 || context.Nisi[player] < 0) &&
                (stage.IsExempt(slot, player) || motion.Exemptions.Any(pair => pair.Until >= now &&
                    (pair.A == slot && pair.B == player || pair.B == slot && pair.A == player))))
                return null;
            var obstacle = context.Position(player);
            var current = context.Position(slot);
            if (Vector2.Distance(obstacle, current) <= NisiClashRadius)
                return null;

            var travelled = TeaP2Motion.Travelled(now - depart) * speed;
            var next = 1;
            while (next < path.Length - 1)
            {
                var length = Vector2.Distance(path[next - 1], path[next]);
                if (travelled < length)
                    break;
                travelled -= length;
                next++;
            }
            // 檢查下一秒的相對移動，涵蓋橫穿及迎面。真人停步時仍檢查當前整段。
            var closest = NisiClearance;
            if (velocity.LengthSquared() >= 0.25f)
            {
                for (var tick = 1; tick <= 12; tick++)
                {
                    var seconds = tick * 0.1f;
                    var predicted = obstacle + velocity * seconds;
                    var gap = Vector2.Distance(predicted, motion.PositionAt(slot, now + seconds));
                    if (gap >= closest)
                        continue;
                    closest = gap;
                }
                if (closest >= NisiClearance)
                    return null;
            }
            else if (DistanceToSegment(obstacle, current, path[next]) >= NisiClearance)
                return null;

            // 試走要沿用玩家的移動方向。把交會點視為靜止障礙，可能反而繞到玩家前方。
            var saved = motion.Snapshot();
            List<Vector2> route;
            try
            {
                if (velocity.LengthSquared() >= 0.25f)
                {
                    var since = now - TeaP2Motion.StartLag;
                    motion.Anchor(player, obstacle, since);
                    motion.AddWithSpeed(player, since, new[] { obstacle + velocity * 2.2f }, velocity.Length());
                }
                else
                    motion.Anchor(player, obstacle, now);
                motion.Anchor(slot, current, now);
                var remaining = new TeaP2Stage(stage.Id, stage.Name, now, stage.Arrive, stage.Deadline);
                var planner = new StagePlanner(remaining, context, Array.Empty<int>());
                route = planner.AvoidPlayer(slot, player, path.Skip(next).ToList(), now, speed);
            }
            finally
            {
                motion.Restore(saved);
            }
            if (route != null)
            {
                motion.Anchor(slot, current, now);
                motion.AddWithSpeed(slot, now, route, speed);
            }
            return route;
        }

        internal const double PlanStep = 0.1, PlanHold = 1.5, PlanHorizon = 6;
        /// <summary>原路線已經趕不上最晚到位時間時，晚出發或繞路最多再晚的秒數〔自訂〕。</summary>
        private const double PlanSlack = 0.3;
        /// <summary>有人找不到路線時，把他們排到最前面重新規劃的次數上限。</summary>
        private const int PlanAttempts = 4;
        private const float PlanArena = 18.5f;
        private static readonly double[] ShortDelays = { 0.3, 0.6, 1.0 }, LongDelays = { 1.5, 2.0, 2.5, 3.0 };
        /// <summary>可以提早出發的人（TeaP2Stage.Earliest）依序試的提早秒數〔自訂〕（繁中服分支，2026-12-20 第二次審查）。</summary>
        private static readonly double[] EarlyAdvances = { 0.3, 0.6, 1.0 };
        /// <summary>字母到期前後這段時間內，持有的人和任何人都不靠近〔自訂〕（實際到期的時間依複製的那一刻，會和預測差零點幾秒）。</summary>
        internal const double ExpiryMargin = 0.5;
        private static readonly float[] DetourExtras = { 0.4f, 1.2f, 2.5f };
        /// <summary>BroadSearch 試的途經點：路線上的位置（比例）與往旁邊的距離（米）〔自訂〕。</summary>
        private static readonly float[] BroadFractions = { 0.1f, 0.25f, 0.5f, 0.75f }, BroadOffsets = { 1.5f, 2.5f, 3.5f, 5.0f, 6.5f };

        /// <summary>
        /// 這一段要避開的範圍：活水之怒出現 3.9 秒後的吸取 8 米、大地飛彈落下前 0.6 秒起的 5 米、地雷有效期間 3 米（ST 除外）。
        /// lead 是開始時間再提前的秒數（繁中服分支，2026-12-20；見 HazardLead）。
        /// </summary>
        internal static List<TeaP2Hazard> Hazards(TeaP2Context context, double lead = 0)
        {
            var hazards = new List<TeaP2Hazard>();
            var rages = new[] { context.LiquidRage1, context.LiquidRage2, context.LiquidRage3 };
            for (var k = 0; k < 3; k++)
                hazards.Add(new TeaP2Hazard
                {
                    Center = rages[k], Radius = DrainRadius, Exempt = -1,
                    From = CompressionBurst[k] + LiquidRageDelay + DrainArmDelay - lead, Until = context.RageGone[k],
                });
            foreach (var missile in context.Missiles)
                hazards.Add(new TeaP2Hazard
                {
                    Center = missile, Radius = EarthMissileRadius, Exempt = -1,
                    From = EarthMissileEffect - 0.6 - lead, Until = EarthMissileEffect + 0.05,
                });
            foreach (var mine in context.Mines)
                hazards.Add(new TeaP2Hazard { Center = mine, Radius = MineTriggerRadius, Exempt = ST, From = MinesArmed - lead, Until = context.MinesUntil });
            return hazards;
        }

        /// <summary>
        /// 替這一段要走的人安排路線（2026-12-16 繁中服分支新增，取代原本「另一組不動、照不動的人繞路」的做法）。
        /// 依序規劃（有指定途經點的人先、路線長的人先），每個人只看已經規劃好的人與這一段不走的人。
        /// 每個人的順序：原路線 → 晚 0.3～1 秒出發 → 繞路（最多兩個途經點，取最短）→ 晚 1.5～3 秒出發 → 晚出發再繞路；
        /// 到位不能晚於這一段的 Deadline。
        /// 有人找不到時把他們排到最前面重排（最多 PlanAttempts 次，取找不到的人最少的一次）；仍找不到的人照原路線走並記在 Unresolved。
        /// 規劃好的移動記進 context.Motion。
        /// </summary>
        private static void PlanStage(TeaP2Stage stage, TeaP2Context context)
        {
            var motion = context.Motion;
            if (motion == null)
                return;
            // 不受指揮的人（練習者本人）照原本的出發時間走，模擬隊員避開他的路線；實際位置在下一段規劃時對齊（TeaP2Motion.FollowActual）。
            // 繁中服分支（2026-12-20，第二次審查）：他的路線也避開危險範圍與站在原地的人（StagePlanner.ChooseUndirected，原本預測直線走），
            // 預測的路線記在 stage.Waypoints（同模擬隊員：途經點含坦補入列前的等待點，最後一點是目標）。
            var movers = stage.Targets.Keys.Where(slot => context.Alive(slot) && context.Directed(slot)).ToList();
            var undirected = stage.Targets.Keys.Where(slot => context.Alive(slot) && !context.Directed(slot)).OrderBy(slot => slot).ToList();
            if (undirected.Count > 0)
            {
                var guide = new StagePlanner(stage, context, movers.Concat(undirected));
                foreach (var slot in undirected)
                {
                    var basePoints = BasePoints(stage, slot);
                    var route = guide.ChooseUndirected(slot, basePoints, stage.DepartOf(slot), out var speed) ?? basePoints;
                    stage.Waypoints[slot] = route.Take(route.Count - 1).ToList();
                    motion.AddWithSpeed(slot, stage.DepartOf(slot), route, speed);
                    // 預測他衝刺時也記在 stage.Sprint（模擬端不對他下指令；執行模型照這個決定他的速度）。
                    if (speed > TeaP2Motion.RunSpeed)
                        stage.Sprint.Add(slot);
                    guide.Planned(slot);
                }
            }
            WaitForPendingPasses(stage, context, movers);
            var points = movers.ToDictionary(slot => slot, slot => BasePoints(stage, slot));
            var before = motion.Snapshot();
            var order = movers
                .OrderByDescending(slot => stage.Waypoints.ContainsKey(slot) || stage.Approach.ContainsKey(slot))
                .ThenByDescending(slot => TeaP2Motion.Length(new[] { motion.PositionAt(slot, stage.DepartOf(slot)) }.Concat(points[slot]).ToList()))
                .ThenBy(slot => slot)
                .ToList();
            Dictionary<int, (List<Vector2> Points, double Depart, bool Sprint)> best = null;
            List<int> bestUnresolved = null, bestTight = null, bestNarrow = null;
            object bestMotion = null;
            var tried = new HashSet<string>();
            for (var attempt = 0; attempt < PlanAttempts; attempt++)
            {
                tried.Add(string.Join(",", order));
                motion.Restore(before);
                var planner = new StagePlanner(stage, context, movers);
                var chosen = new Dictionary<int, (List<Vector2> Points, double Depart, bool Sprint)>();
                var unresolved = new List<int>();
                foreach (var slot in order)
                {
                    var depart = stage.DepartOf(slot);
                    var choice = planner.Choose(slot, points[slot], depart);
                    if (choice == null)
                    {
                        unresolved.Add(slot);
                        choice = (points[slot], depart, false);
                    }
                    chosen[slot] = choice.Value;
                    motion.Add(slot, choice.Value.Depart, stage.Arrive, choice.Value.Points, choice.Value.Sprint);
                    planner.Planned(slot);
                }
                // 找不到路線的人越少越好，其次是只能用原本條件（沒有預留誤差）的人越少越好，再其次是只預留一半誤差的人越少越好（繁中服分支，2026-12-20）。
                if (best == null || unresolved.Count < bestUnresolved.Count ||
                    unresolved.Count == bestUnresolved.Count && (planner.Tight.Count < bestTight.Count ||
                        planner.Tight.Count == bestTight.Count && planner.Narrow.Count < bestNarrow.Count))
                {
                    best = chosen;
                    bestUnresolved = unresolved;
                    bestTight = planner.Tight.ToList();
                    bestNarrow = planner.Narrow.ToList();
                    bestMotion = motion.Snapshot();
                }
                if (unresolved.Count == 0 && planner.Tight.Count == 0 && planner.Narrow.Count == 0)
                    break;
                var stuck = unresolved.Concat(planner.Tight).Concat(planner.Narrow).ToList();
                var next = stuck.Concat(order.Except(stuck)).ToList();
                if (tried.Contains(string.Join(",", next)))
                    break;
                order = next;
            }
            // 繁中服分支（2026-12-20）：上面的順序都有人找不到完整預留誤差的路線時，要走的人不超過 PermuteLimit 就試其他所有順序，
            // 每個人都只用完整的預留誤差（StagePlanner.ChooseStrict）；有人找不到就放棄這個順序，同樣開頭的順序也跳過（依序規劃，結果只由開頭決定）。
            // 找到每個人都有完整預留誤差的順序就採用，否則照上面最好的一次。
            if (bestUnresolved.Count + bestTight.Count + bestNarrow.Count > 0 && movers.Count <= PermuteLimit)
            {
                var failed = new HashSet<string>();
                var budget = PermuteBudget;
                foreach (var permutation in Permutations(order))
                {
                    if (budget <= 0)
                        break;
                    if (tried.Contains(string.Join(",", permutation)) ||
                        Enumerable.Range(1, permutation.Count).Any(k => failed.Contains(string.Join(",", permutation.Take(k)))))
                        continue;
                    motion.Restore(before);
                    var planner = new StagePlanner(stage, context, movers);
                    var chosen = new Dictionary<int, (List<Vector2> Points, double Depart, bool Sprint)>();
                    for (var k = 0; k < permutation.Count; k++)
                    {
                        var slot = permutation[k];
                        budget--;
                        var choice = planner.ChooseStrict(slot, points[slot], stage.DepartOf(slot));
                        if (choice == null)
                        {
                            failed.Add(string.Join(",", permutation.Take(k + 1)));
                            chosen = null;
                            break;
                        }
                        chosen[slot] = choice.Value;
                        motion.Add(slot, choice.Value.Depart, stage.Arrive, choice.Value.Points, choice.Value.Sprint);
                        planner.Planned(slot);
                    }
                    if (chosen == null)
                        continue;
                    best = chosen;
                    bestUnresolved = new List<int>();
                    bestTight = new List<int>();
                    bestNarrow = new List<int>();
                    bestMotion = motion.Snapshot();
                    break;
                }
            }
            motion.Restore(bestMotion);
            foreach (var pair in best)
            {
                var (route, when, _) = pair.Value;
                stage.Waypoints[pair.Key] = route.Take(route.Count - 1).ToList();
                // 繁中服分支（2026-12-20，第二次審查）：提早出發（TeaP2Stage.Earliest）時也要改（原本只在晚於開始時間時記）。
                if (Math.Abs(when - stage.DepartOf(pair.Key)) > 1e-6)
                    stage.Depart[pair.Key] = when;
            }
            stage.Unresolved.AddRange(bestUnresolved);
            stage.Tight.AddRange(bestTight);
            stage.Narrow.AddRange(bestNarrow);
            foreach (var slot in best.Keys)
                if (motion.SprintsAt(slot, best[slot].Depart))
                    stage.Sprint.Add(slot);
            motion.Exemptions.RemoveAll(exemption => exemption.Until < stage.Start);
            // 繁中服分支（2026-12-18）：豁免到兩人都走完（晚出發、繞路的人會比預定晚到），不是只到預定到位的時間。
            foreach (var key in stage.ExemptPairs)
                motion.Exemptions.Add((key / 8, key % 8, Math.Max(stage.Arrive, Math.Max(motion.EndOf(key / 8), motion.EndOf(key % 8))) + PlanHold));
        }

        /// <summary>
        /// 模擬端給 MoveVia 的到位時間（繁中服分支，2026-12-19）：讓 SimActorBehaviorController 照規劃決定的速度走。
        /// <para>
        /// 原因（使用者 2026-12-19 回報躲冰牢傳遞④時 ST 與 H2 相撞）：規劃用 TeaP2Motion.Speed（當時是路程÷6 超過「到位時間－出發時間」才衝刺），
        /// 控制器的 TrySprint 卻是「現在＋TravelTime」超過到位時間就衝刺，TravelTime 另外加 0.2 秒×點數＋0.2 秒，「現在」又比規劃的出發時間晚
        /// （規劃花的時間）；沒有途經點的移動還會在途中因為起步慢而改成衝刺。那一輪 ST 的路線 27.65 米、2 個點，規劃 6 米／秒，
        /// 控制器算 119.336＋5.209＞124.5 就衝刺（重播量到 7.5～7.8 米／秒），比預測早約 0.8 秒到交會點，和往西走的 H2 相距 1.45 米。
        /// </para>
        /// 規劃要衝刺的人給「現在」（TrySprint 一定成立，一出發就衝刺）；其他人給 hold（整段的停留時間，TrySprint 一定不成立，
        /// 停留時間和原本相同）。指令的到位時間只影響衝刺的判斷（緊急移動與指定途經點的移動都立即出發），不影響出發與停留。
        /// </summary>
        internal static double CommandArrive(TeaP2Stage stage, int slot, double now, double hold)
            => stage.Sprint.Contains(slot) ? now : Math.Max(now, hold);

        /// <summary>
        /// 規劃花了 delay 秒才下指令時，整段（每個人的出發時間、移動預測、傳遞配對的豁免）一起往後延（繁中服分支，2026-12-19）。
        /// 原因：模擬端在排程執行緒上規劃，規劃完才下指令。使用者 2026-12-19 的外掛日誌量到規劃花 0.03～0.9 秒（非判決傳遞③ 0.895 秒）；
        /// 原本立即出發的人照規劃完的時間出發、晚出發的人照排定的時間，兩邊差了規劃的時間（規劃時預留的時間誤差 TimingSlack 只有 0.15 秒），
        /// 下一段也照沒延後的預測規劃。整段一起延後，這一段的人彼此的先後不變，下一段看到的預測也和實際一致。
        /// <para>
        /// 2026-12-20（審查）：只延後受指揮的人（練習者本人不會因為外掛在規劃而晚出發）；revise 為 true 時延後後再用 Revise 檢查危險範圍與到位時間。
        /// 2026-12-20（第二次審查）：這一段讓兩人等傳遞完成時延長的前幾段配對豁免（TeaP2Stage.HeldPairs）也一起延後，
        /// 原本只延後這一段自己的配對，等傳遞的兩人出發時間延後了，豁免卻照沒延後的時間到期。
        /// </para>
        /// </summary>
        internal static void Postpone(TeaP2Stage stage, TeaP2Context context, double delay, bool revise = true)
        {
            if (delay <= 0)
                return;
            var motion = context.Motion;
            if (motion != null)
            {
                foreach (var slot in stage.Targets.Keys)
                    if (context.Directed(slot))
                        motion.Delay(slot, stage.DepartOf(slot), delay);
                for (var i = 0; i < motion.Exemptions.Count; i++)
                {
                    var (a, b, until) = motion.Exemptions[i];
                    if (stage.IsExempt(a, b) || stage.IsHeld(a, b))
                        motion.Exemptions[i] = (a, b, until + delay);
                }
            }
            stage.Delay += delay;
            if (motion != null && revise)
                Revise(stage, context);
        }

        /// <summary>
        /// 整段延後後重新檢查每個要走的人（繁中服分支，2026-12-20），用同一個規劃器（其他人照延後後的預測）重新選走法：
        /// <list type="bullet">
        /// <item>延後後的路線碰到危險範圍（吸取、大地飛彈、地雷；不含 HazardLead 的提前量）：從最早能出發的時間重新選，找得到就換。</item>
        /// <item>照延後的出發時間，用跑的趕不上這一段的 Arrive（TeaP2Motion.Speed 會改判衝刺；規劃器如果是在延後的時間規劃，本來就會讓他衝刺）：
        /// 重新選的走法到位不晚於延後的走法才換。</item>
        /// <item>原本排定的出發時間在規劃完之後（例如 D3、D4 等大地飛彈落下才回去計數）：試著照原本的時間出發，到位不晚於延後的走法才換。</item>
        /// </list>
        /// 重新選的走法照規劃器的規則檢查非判決、危險範圍與最晚到位時間；碰到危險範圍又找不到其他走法的人照原本的走法，記在 stage.Late（模擬端寫日誌）。
        /// <para>
        /// 原因（審查）：2026-12-19 起模擬隊員照規劃的速度走（CommandArrive），控制器不再自己衝刺追趕，整段延後後吸取、計數這類時間固定的機制就沒有重新檢查。
        /// 執行模型（TeaP2ExecutionTests）量到：只讓「活水之怒①：坦補再走」的規劃慢 0.3 秒，40 種組合有 29 種被吸取；
        /// 「計數集合與寒冰」慢 0.5 秒，30 種有 11 種計數失敗（改之前控制器會追趕，都是 0）。
        /// </para>
        /// </summary>
        private static void Revise(TeaP2Stage stage, TeaP2Context context)
        {
            var motion = context.Motion;
            var movers = stage.Targets.Keys.Where(slot => context.Alive(slot) && context.Directed(slot))
                .OrderBy(stage.DepartOf).ThenBy(slot => slot).ToList();
            if (movers.Count == 0)
                return;
            // 不提早出發（TeaP2Stage.Earliest）：比下指令的時間早的出發時間已經趕不上，最早只到 earliest（下方）。
            var planner = new StagePlanner(stage, context, Enumerable.Empty<int>()) { LooseSprint = true, AllowEarly = false };
            // 下指令的時間（規劃完的時間）：比這更早的出發時間已經趕不上。
            var issued = stage.Start + stage.Delay;
            // 照原本的時間出發只早不到 ReviseGain 秒時不必重新選（省規劃時間）。
            foreach (var slot in movers)
            {
                var depart = stage.DepartOf(slot);
                if (!motion.TryLeg(slot, depart, out var path, out var speed))
                    continue;
                var route = path.ToList();
                var earliest = Math.Max(depart - stage.Delay, issued);
                var catchUp = speed <= TeaP2Motion.RunSpeed && TeaP2Motion.Speed(route, depart, stage.Arrive) > TeaP2Motion.RunSpeed;
                var hazard = planner.HitsHazard(slot, route, depart, speed);
                if (!catchUp && !hazard && earliest > depart - ReviseGain)
                    continue;
                var saved = motion.Snapshot();
                var delayedEnd = motion.EndOf(slot);
                var tight = planner.Tight.Count;
                var narrow = planner.Narrow.Count;
                motion.Truncate(slot, depart);
                var choice = planner.Choose(slot, route.Skip(1).ToList(), earliest);
                if (choice != null)
                {
                    motion.Add(slot, choice.Value.Depart, stage.Arrive, choice.Value.Points, choice.Value.Sprint);
                    // 沒有碰到危險範圍時，比延後的走法晚到就不換（例如衝刺會碰到別人，改成再晚一點出發）。
                    if (!hazard && motion.EndOf(slot) > delayedEnd + 1e-6)
                        choice = null;
                }
                if (choice == null)
                {
                    motion.Restore(saved);
                    planner.Tight.RemoveRange(tight, planner.Tight.Count - tight);
                    planner.Narrow.RemoveRange(narrow, planner.Narrow.Count - narrow);
                    if (hazard)
                        stage.Late.Add(slot);
                    continue;
                }
                var (points, when, _) = choice.Value;
                if (!stage.PlannedDepart.ContainsKey(slot))
                    stage.PlannedDepart[slot] = depart - stage.Delay;
                stage.Waypoints[slot] = points.Take(points.Count - 1).ToList();
                if (Math.Abs(when - depart) > 1e-6)
                    stage.Depart[slot] = when - stage.Delay;
                stage.Sprint.Remove(slot);
                if (motion.SprintsAt(slot, when))
                    stage.Sprint.Add(slot);
                stage.Revised.Add(slot);
            }
            foreach (var slot in planner.Tight)
                if (!stage.Tight.Contains(slot))
                    stage.Tight.Add(slot);
            foreach (var slot in planner.Narrow)
                if (!stage.Narrow.Contains(slot))
                    stage.Narrow.Add(slot);
            // 重新選的人到位時間可能改變：這一段的傳遞配對豁免到兩人都走完（同 PlanStage）。
            // 繁中服分支（2026-12-20，第二次審查）：等傳遞完成的配對（HeldPairs）豁免至少到兩人裡要走的人出發後 StartLag＋PlanHold（同 WaitForPendingPasses）。
            for (var i = 0; i < motion.Exemptions.Count; i++)
            {
                var (a, b, until) = motion.Exemptions[i];
                if (stage.IsExempt(a, b))
                    motion.Exemptions[i] = (a, b, Math.Max(until, Math.Max(stage.Arrive, Math.Max(motion.EndOf(a), motion.EndOf(b))) + PlanHold));
                else if (stage.IsHeld(a, b))
                    foreach (var slot in new[] { a, b }.Where(movers.Contains))
                        motion.Exemptions[i] = (a, b, Math.Max(motion.Exemptions[i].Until, stage.DepartOf(slot) + TeaP2Motion.StartLag + PlanHold));
            }
        }

        /// <summary>
        /// 傳遞還沒完成的人先不走（繁中服分支，2026-12-19）：前幾段的傳遞配對（Motion.Exemptions）這一段開始時身上還是一人有字母、一人沒有，
        /// 照移動預測找兩人第一次靠到 PassContact 內的時間，兩人在這一段的出發時間都不早於那之後 PassHold 秒；
        /// 預測裡兩人已經停下卻沒有靠到（見 PassSettle），兩人相距不到 NisiPassRadius＋PassReach 時至少等到這一段開始後 PassSettle 秒。
        /// 原因：執行模型（TeaP2ExecutionTests）測到傳遞②的 D1 與 ST——D1 衝刺過去預定 +72.2 到位，水雷②（+72.5）就把 D1 叫走，
        /// 客戶端位置慢一點就差 0.2 米沒碰到，傳遞③、④跟著拿錯字母、終審閉庭全滅（使用者 2026-12-19 那一輪的模擬重播裡，這次傳遞發生在 +72.31，只早 0.19 秒）。
        /// <para>
        /// 繁中服分支（2026-12-20）：等傳遞的兩人豁免至少延到「等到的出發時間＋StartLag＋PlanHold」。
        /// 原因：豁免原本只到前一段預測走完＋PlanHold，兩人被留在原地等傳遞時豁免可能先到期，規劃器就把「站在一起等傳遞」當成衝突，
        /// 等的人怎麼走都找不到路線、只能照原路線走（執行模型：非判決傳遞③：散開的規劃慢 0.5 秒時 D1 晚 0.5 秒才走到 MT 身邊，
        /// 水雷③提前規劃時傳遞還沒發生，100 種組合裡 D1 找不到路線 15 次、相撞 4 次）。豁免只讓這兩人可以靠近：
        /// 兩人字母相同時本來就不衝突；傳遞還沒發生時靠近就是傳遞本身。
        /// </para>
        /// </summary>
        private static void WaitForPendingPasses(TeaP2Stage stage, TeaP2Context context, List<int> movers)
        {
            var motion = context.Motion;
            for (var index = 0; index < motion.Exemptions.Count; index++)
            {
                var (a, b, until) = motion.Exemptions[index];
                if (until < stage.Start || !context.Alive(a) || !context.Alive(b) || !movers.Contains(a) && !movers.Contains(b))
                    continue;
                // 字母相同（已經傳完）或兩人都沒有、都有，就不是還在傳的配對。
                if (context.Nisi[a] >= 0 == context.Nisi[b] >= 0)
                    continue;
                var expires = context.NisiUntil[context.Nisi[a] >= 0 ? a : b];
                void Hold(double from)
                {
                    foreach (var slot in new[] { a, b })
                        if (movers.Contains(slot))
                        {
                            // 繁中服分支（2026-12-20，審查）：最多等到「衝刺也能在 Deadline 前到位」的出發時間（到位時限同 StagePlanner 的 Deadline＋StartLag）。
                            // 原本沒有上限，等很久的人規劃器的到位時限會跟著往後移，永遠不會記成找不到路線，晚到也沒有日誌。
                            var length = TeaP2Motion.Length(new[] { motion.PositionAt(slot, stage.Start) }.Concat(BasePoints(stage, slot)).ToList());
                            var latest = stage.Deadline - length / TeaP2Motion.SprintSpeed;
                            if (from > latest + 1e-6 && !stage.PassWaitCapped.Contains(slot))
                                stage.PassWaitCapped.Add(slot);
                            stage.Depart[slot] = Math.Max(stage.DepartOf(slot), Math.Min(from, latest));
                        }
                    var hold = from + TeaP2Motion.StartLag + PlanHold;
                    if (hold > motion.Exemptions[index].Until)
                        motion.Exemptions[index] = (a, b, hold);
                    // 繁中服分支（2026-12-20，第二次審查）：整段延後時這個豁免也要一起延後（見 Postpone）。
                    stage.HeldPairs.Add(Math.Min(a, b) * 8 + Math.Max(a, b));
                }
                var contact = false;
                for (var time = stage.Start; time <= stage.Start + PlanHorizon && time < expires - ExpiryMargin; time += PlanStep)
                {
                    if (Vector2.Distance(motion.PositionAt(a, time), motion.PositionAt(b, time)) > PassContact)
                        continue;
                    Hold(time + PassHold);
                    contact = true;
                    break;
                }
                if (!contact && stage.Start + PassSettle < expires - ExpiryMargin &&
                    Vector2.Distance(context.Position(a), context.Position(b)) <= NisiPassRadius + PassReach)
                    Hold(stage.Start + PassSettle);
            }
        }

        /// <summary>
        /// 要走的人不超過這個數目時，PlanStage 的幾種順序都有人缺預留誤差，就再試其他所有順序〔自訂〕（繁中服分支，2026-12-20）。
        /// <para>
        /// 原因：依序規劃時，先規劃的人會擋住後規劃的人。躲冰牢：DPS 排隊時 DPS 從東邊跑到冰牢後方的行列，排的順序和出發位置的南北順序常常相反，
        /// 三、四人互相穿過；原本只試 PlanAttempts 種順序（找不到的人移到最前面），執行模型 1200 種組合（亂數種子 19、23、29 各 400）有 9 種
        /// 只能退回沒有預留誤差的路線，每人起步不同（0.10～0.25 秒、平滑 0.20～0.38 秒）時其中 2～3 種相撞。試其他順序後 0 種。
        /// </para>
        /// </summary>
        internal const int PermuteLimit = 4;
        /// <summary>
        /// 試其他順序時最多規劃幾次（每個順序裡每規劃一人算一次）〔自訂〕（繁中服分支，2026-12-20）：限制最慢的情況（規劃在排程執行緒上，太慢會延後整段）。
        /// 上述 1200 種組合裡 8 次就夠（4 次時仍有 9 種缺預留誤差）；取 24 次。
        /// </summary>
        internal const int PermuteBudget = 24;

        /// <summary>所有排列（依 items 的順序列舉）。</summary>
        private static IEnumerable<List<int>> Permutations(List<int> items)
        {
            if (items.Count <= 1)
            {
                yield return items.ToList();
                yield break;
            }
            for (var i = 0; i < items.Count; i++)
            {
                var rest = items.Where((_, j) => j != i).ToList();
                foreach (var tail in Permutations(rest))
                {
                    tail.Insert(0, items[i]);
                    yield return tail;
                }
            }
        }

        /// <summary>原定的路線（不含起點）：指定的途經點、坦補入列前的等待點、目標（繁中服分支，2026-12-20 審查：執行模型的練習者照這條路線走，改成 internal）。</summary>
        internal static List<Vector2> BasePoints(TeaP2Stage stage, int slot)
        {
            var points = new List<Vector2>();
            if (stage.Waypoints.TryGetValue(slot, out var list))
                points.AddRange(list);
            if (stage.Approach.TryGetValue(slot, out var approach))
                points.Add(approach);
            points.Add(stage.Targets[slot]);
            return points;
        }

        private sealed class StagePlanner
        {
            private readonly TeaP2Stage _stage;
            private readonly TeaP2Context _context;
            private readonly TeaP2Motion _motion;
            /// <summary>危險範圍：嚴格條件用提前 HazardLead 的（繁中服分支，2026-12-20），不嚴格時用原本的時間。</summary>
            private readonly List<TeaP2Hazard> _hazards, _strictHazards;
            /// <summary>這一段要走、還沒規劃的人（規劃別人時只當成站在原地到出發後不久，見 WaitingClear；繁中服分支 2026-12-20 前完全不看）。</summary>
            private readonly HashSet<int> _waiting;
            /// <summary>
            /// 可以靠近的配對與豁免到什麼時候。這一段的傳遞配對整段有效；前一段留下來的只到 TeaP2Motion.Exemptions 記的時間
            /// （繁中服分支，2026-12-18：原本整段都豁免，單元測試測到水雷③時 D1 晚出發、從剛傳過非判決給他的 H2 身邊 1.3 米擦過，
            /// 那時 H2 的字母剛到期而又沾到一次，終審閉庭時字母不對）。
            /// </summary>
            private readonly Dictionary<int, double> _exempt = new Dictionary<int, double>();
            /// <summary>
            /// 是否預留 TimingSlack 與 PathSlack（2026-12-18）。先用嚴格的條件找路線，找不到才退回只看同一時刻相距 NisiClearance。
            /// </summary>
            private bool _strict = true;
            /// <summary>嚴格條件時預留的時間與切彎誤差（繁中服分支，2026-12-20：完整的找不到時先試一半，見 NarrowFactor）。</summary>
            private double _slack = TimingSlack;
            private float _pathSlack = PathSlack;
            /// <summary>危險範圍是否另外檢查客戶端切彎後的位置（繁中服分支，2026-12-20；見 CutTau）。</summary>
            private bool _cutCheck = true;
            /// <summary>這次規劃裡只能用原本條件的人。</summary>
            internal readonly List<int> Tight = new List<int>();
            /// <summary>這次規劃裡只預留一半誤差的人（繁中服分支，2026-12-20）。</summary>
            internal readonly List<int> Narrow = new List<int>();
            /// <summary>不嚴格時也試「原路線衝刺」（繁中服分支，2026-12-20：只給 Revise 用，見 ChooseCore）。</summary>
            internal bool LooseSprint { get; set; }
            /// <summary>BroadSearch 只試原本的出發時間（繁中服分支，2026-12-20 第二次審查：ChooseUndirected 用）。</summary>
            private bool _fixedDepart;
            /// <summary>照原本的時間找不到時，可以提早的人（TeaP2Stage.Earliest）試著提早出發（繁中服分支，2026-12-20 第二次審查；Revise 不用）。</summary>
            internal bool AllowEarly { get; set; } = true;
            /// <summary>這一段可能從傳遞配對拿到的字母。</summary>
            private readonly List<int>[] _extra = Enumerable.Range(0, 8).Select(_ => new List<int>()).ToArray();

            internal StagePlanner(TeaP2Stage stage, TeaP2Context context, IEnumerable<int> movers)
            {
                _stage = stage;
                _context = context;
                _motion = context.Motion;
                _hazards = Hazards(context);
                _strictHazards = Hazards(context, HazardLead);
                _waiting = new HashSet<int>(movers);
                foreach (var (a, b, until) in _motion.Exemptions)
                    if (until >= stage.Start)
                    {
                        var key = Math.Min(a, b) * 8 + Math.Max(a, b);
                        _exempt[key] = Math.Max(until, _exempt.TryGetValue(key, out var old) ? old : double.MinValue);
                    }
                foreach (var key in stage.ExemptPairs)
                    _exempt[key] = double.MaxValue;
                foreach (var key in _exempt.Keys)
                {
                    int a = key / 8, b = key % 8;
                    if (context.Nisi[b] >= 0 && !_extra[a].Contains(context.Nisi[b]))
                        _extra[a].Add(context.Nisi[b]);
                    if (context.Nisi[a] >= 0 && !_extra[b].Contains(context.Nisi[a]))
                        _extra[b].Add(context.Nisi[a]);
                }
            }

            internal void Planned(int slot) => _waiting.Remove(slot);

            private int Letter(int slot, double time)
                => _context.Nisi[slot] >= 0 && time < _context.NisiUntil[slot] - 1e-3 ? _context.Nisi[slot] : -1;

            /// <summary>字母在這個時刻前後 ExpiryMargin 秒內到期（實際到期的時間會和預測差一點，這段時間可能有、也可能沒有）。</summary>
            private bool Expiring(int slot, double time)
                => _context.Nisi[slot] >= 0 && Math.Abs(time - _context.NisiUntil[slot]) < ExpiryMargin;

            /// <summary>兩人在這個時刻是否不能靠近：可能一人有非判決、一人沒有，或可能拿著不同字母。</summary>
            private bool Conflict(int a, int b, double time)
            {
                if (_exempt.TryGetValue(Math.Min(a, b) * 8 + Math.Max(a, b), out var until) && time <= until)
                    return false;
                // 繁中服分支（2026-12-18，使用者要求「傳完毒之後盡量散開，不然沒有毒的人很快又會沾到毒」）：
                // 字母快到期的人和任何人都保持距離。單元測試測到水雷②時 D3、D4 的字母相差 0.1 秒到期，兩人一起走去分攤，互相複製了對方的字母。
                if (Expiring(a, time) || Expiring(b, time))
                    return true;
                var la = Letter(a, time);
                var lb = Letter(b, time);
                if (la != lb)
                    return true;
                foreach (var x in _extra[a])
                    if (x != lb)
                        return true;
                foreach (var y in _extra[b])
                {
                    if (y != la)
                        return true;
                    foreach (var x in _extra[a])
                        if (x != y)
                            return true;
                }
                return false;
            }

            /// <summary>
            /// 兩人在 time 前後 TimingSlack 秒內走過的路線是否靠得比 NisiClearance（正在轉彎的人各加 PathSlack）近；clearance 是要保持的距離。
            /// 不嚴格（_strict 為 false）時只比同一時刻的距離（2026-12-18 以前的做法）。
            /// 路線各取前、中、後三點連成兩段比較，取樣間隔 0.1 秒小於 2 × TimingSlack，前後兩次取樣的範圍相連，不會漏掉兩次取樣之間的交錯。
            /// </summary>
            private bool TooClose(Func<double, Vector2> a, Func<double, Vector2> b, double time, out float clearance)
            {
                clearance = NisiClearance;
                if (!_strict)
                    return Vector2.Distance(a(time), b(time)) < NisiClearance;
                var pa = new[] { a(time - _slack), a(time), a(time + _slack) };
                var pb = new[] { b(time - _slack), b(time), b(time + _slack) };
                clearance = NisiClearance + (Turning(pa) ? _pathSlack : 0) + (Turning(pb) ? _pathSlack : 0);
                for (var i = 0; i < 2; i++)
                    for (var j = 0; j < 2; j++)
                        if (SegmentDistance(pa[i], pa[i + 1], pb[j], pb[j + 1]) < clearance)
                            return true;
                return false;
            }

            /// <summary>
            /// 客戶端照這條路線走時的位置（繁中服分支，2026-12-20）：伺服器位置在 depart＋(StartLag－CutTau) 起以 speed 沿路線前進，
            /// 客戶端是它的一階低通（時間常數 CutTau）。直線上和 TeaP2Motion 的預測一致（穩定後同樣晚 StartLag），轉彎時會往內側切。
            /// <para>
            /// 繁中服分支（2026-12-20，第二次審查）：before 是出發前的移動預測時，先從出發前 CutWarmup 秒起照它推（伺服器位置比預測早 CutTau，
            /// 到 path[0] 為止），客戶端在出發時可能還沒追上上一段的終點，接著轉向時會切掉段落之間的轉角。
            /// 原因：執行模型讓練習者本人當 D4、規劃時間隨機時，D1 在水雷①晚出發、到位的那一刻接著走活水之怒①：DPS 先走（幾乎反方向），
            /// 客戶端離水雷①的位置還差 1.35 米就轉向，預測離站在原地的 H2 2.75 米，實際只有 1.99 米，H2 在字母到期後複製到 D1 的字母，之後一連串相撞。
            /// </para>
            /// </summary>
            private static Func<double, Vector2> ClientPath(List<Vector2> path, double depart, double speed, double end, Func<double, Vector2> before = null)
            {
                const double dt = 0.02;
                var count = Math.Max(2, (int)Math.Ceiling((end - depart) / dt) + 2);
                var points = new Vector2[count];
                var client = path[0];
                var serverLag = Math.Max(0, TeaP2Motion.StartLag - CutTau);
                var alpha = (float)(1 - Math.Exp(-dt / CutTau));
                if (before != null)
                {
                    var warm = (int)Math.Ceiling(CutWarmup / dt);
                    client = before(depart - warm * dt);
                    for (var i = warm - 1; i >= 0; i--)
                        client += (before(Math.Min(depart - i * dt + CutTau, depart)) - client) * alpha;
                }
                for (var i = 0; i < count; i++)
                {
                    points[i] = client;
                    var server = TeaP2Motion.Along(path, (float)(Math.Max(0, (i + 1) * dt - serverLag) * speed));
                    client += (server - client) * alpha;
                }
                return time =>
                {
                    var x = (time - depart) / dt;
                    if (x <= 0)
                        return points[0];
                    var i = (int)x;
                    return i >= count - 1 ? points[count - 1] : Vector2.Lerp(points[i], points[i + 1], (float)(x - i));
                };
            }

            /// <summary>這個人（self）與 other 在 time 是否太近；有判定延遲時另外比較判定用的位置（見 TooClose）。</summary>
            private bool PairTooClose(Func<double, Vector2> self, int other, double time, double lag, double otherLag, out float clearance)
            {
                if (TooClose(self, moment => _motion.PositionAt(other, moment), time, out clearance))
                    return true;
                return (lag > 0 || otherLag > 0) && TooClose(moment => self(moment - lag), moment => _motion.PositionAt(other, moment - otherLag), time, out clearance);
            }

            /// <summary>三點不在一直線上（這段時間內經過途經點轉彎）。</summary>
            private static bool Turning(Vector2[] points) => DistanceToSegment(points[1], points[0], points[2]) > 0.05f;

            internal struct Hit
            {
                internal double Time;
                /// <summary>撞到的人；-1 為危險範圍；-2 為來不及到位。</summary>
                internal int Other;
                internal Vector2 Self, Obstacle;
                internal float Clearance;
                /// <summary>出發後走了多遠（還沒出發時為 -1）。</summary>
                internal float Travelled;
            }

            private List<Vector2> Full(int slot, double depart, List<Vector2> points)
            {
                var path = new List<Vector2>(points.Count + 1) { _motion.PositionAt(slot, depart) };
                path.AddRange(points);
                return path;
            }

            /// <summary>
            /// 這條路線（含起點）在 depart 出發是否安全、不晚於 latest 到位；不安全時 hit 是第一個衝突。
            /// speed 為 0 時照 TeaP2Motion.Speed 決定；hazardsOnly 時只檢查危險範圍（繁中服分支，2026-12-20：衝刺選項與 Revise 用）。
            /// </summary>
            private bool Check(int slot, List<Vector2> path, double depart, double latest, out Hit hit, double speed = 0, bool hazardsOnly = false)
            {
                hit = new Hit { Other = -2, Travelled = -1 };
                var length = TeaP2Motion.Length(path);
                if (speed <= 0)
                    speed = TeaP2Motion.Speed(path, depart, _stage.Arrive);
                var arrival = depart + (length > 0 ? TeaP2Motion.StartLag : 0) + length / speed;
                if (arrival > latest + 1e-6)
                    return false;
                var end = Math.Max(arrival, _stage.Arrive);
                for (var other = 0; other < 8; other++)
                    if (other != slot && !_waiting.Contains(other))
                        end = Math.Max(end, _motion.EndOf(other));
                end = Math.Min(end + PlanHold, _stage.Arrive + PlanHorizon);
                var lag = _context.JudgementLag(slot);
                var reach = NisiClearance + 2 * _pathSlack + 2 * (float)(TeaP2Motion.SprintSpeed * _slack) + 0.05f;
                Vector2 PositionAt(double time)
                    => time < depart ? _motion.PositionAt(slot, time) : TeaP2Motion.Along(path, (float)(TeaP2Motion.Travelled(time - depart) * speed));
                // 繁中服分支（2026-12-20）：有轉彎的路線，危險範圍另外用客戶端切彎後的位置檢查（見 CutTau；第一次用到時才算）。
                // 2026-12-20（第二次審查）：出發前 CutWarmup 秒內還在走（客戶端可能還沒追上）的人也檢查，並從出發前推起（見 ClientPath 的 before）。
                Func<double, Vector2> cut = null;
                var turns = path.Count >= 3 || Vector2.DistanceSquared(_motion.PositionAt(slot, depart - CutWarmup), path[0]) > 0.0025f;
                Vector2 Before(double time) => _motion.PositionAt(slot, time);
                bool CutInside(double time, Vector2 center, float clearance)
                {
                    if (!_cutCheck || !turns || time <= depart)
                        return false;
                    if (cut == null)
                        cut = ClientPath(path, depart, speed, end, Before);
                    return Vector2.Distance(cut(time), center) < clearance ||
                        lag > 0 && time - lag > depart && Vector2.Distance(cut(time - lag), center) < clearance;
                }
                // 繁中服分支（2026-12-20，第二次審查）：有轉彎的路線，另外用客戶端切彎後的位置和其他人比較（同危險範圍的 CutInside），保持 NisiClearance。
                // 原因：執行模型讓練習者本人照預測走時，水雷③：DPS 先走的 D3 衝刺繞過站在目標的 D1（練習者），兩個途經點都轉 70 度以上，
                // 預測離 D1 3.5 米（轉彎時另加 PathSlack 0.3 米也夠），客戶端切彎後只剩 1.96 米而相撞。
                bool CutTooClose(double time, int other, double otherLag, out float clearance)
                {
                    clearance = NisiClearance;
                    if (!_cutCheck || !turns || time <= depart)
                        return false;
                    if (cut == null)
                        cut = ClientPath(path, depart, speed, end, Before);
                    return Vector2.Distance(cut(time), _motion.PositionAt(other, time)) < NisiClearance ||
                        (lag > 0 || otherLag > 0) && time - lag > depart &&
                        Vector2.Distance(cut(time - lag), _motion.PositionAt(other, time - otherLag)) < NisiClearance;
                }
                for (var step = 0; ; step++)
                {
                    var time = _stage.Start + step * PlanStep;
                    if (time > end + 1e-9)
                        break;
                    var travelled = time < depart ? -1f : (float)(TeaP2Motion.Travelled(time - depart) * speed);
                    var self = PositionAt(time);
                    var judged = lag > 0 ? PositionAt(time - lag) : self;
                    foreach (var hazard in _strict ? _strictHazards : _hazards)
                    {
                        if (hazard.Exempt == slot || time < hazard.From || time > hazard.Until)
                            continue;
                        var clearance = hazard.Radius + HazardMargin;
                        if (Vector2.Distance(self, hazard.Center) < clearance || Vector2.Distance(judged, hazard.Center) < clearance ||
                            CutInside(time, hazard.Center, clearance))
                        {
                            hit = new Hit { Time = time, Other = -1, Self = self, Obstacle = hazard.Center, Clearance = clearance, Travelled = travelled };
                            return false;
                        }
                        // 繁中服分支（2026-12-20）：危險範圍在兩次取樣之間開始時，另外檢查開始的那一刻。原本只看 0.1 秒一格的取樣，
                        // 吸取 55.71 開始、取樣在 55.7（還沒開始）與 55.8，離開範圍的人在 55.71 其實還差約 0.6 米（執行模型：活水之怒①：坦補再走延後 0.5 秒後
                        // Revise 選的衝刺路線，預測 55.8 離活水之怒① 8.58 米、剛好超過 8.5 米，55.71 只有 7.88 米，被吸取）。
                        if (hazard.From >= _stage.Start && time - PlanStep < hazard.From - 1e-9)
                        {
                            var atFrom = PositionAt(hazard.From);
                            var judgedFrom = lag > 0 ? PositionAt(hazard.From - lag) : atFrom;
                            if (Vector2.Distance(atFrom, hazard.Center) < clearance || Vector2.Distance(judgedFrom, hazard.Center) < clearance ||
                                CutInside(hazard.From, hazard.Center, clearance))
                            {
                                hit = new Hit
                                {
                                    Time = hazard.From, Other = -1, Self = atFrom, Obstacle = hazard.Center, Clearance = clearance,
                                    Travelled = hazard.From < depart ? -1f : (float)(TeaP2Motion.Travelled(hazard.From - depart) * speed),
                                };
                                return false;
                            }
                        }
                    }
                    if (hazardsOnly)
                        continue;
                    for (var other = 0; other < 8; other++)
                    {
                        if (other == slot || !_context.Alive(other) || !Conflict(slot, other, time))
                            continue;
                        // 繁中服分支（2026-12-20）：這一段還沒規劃的人，出發前與剛起步時還站在原地（見 WaitingClear）。
                        if (_waiting.Contains(other) && time > _stage.DepartOf(other) + TeaP2Motion.StartLag + WaitingClear + 1e-9)
                            continue;
                        var at = _motion.PositionAt(other, time);
                        var otherLag = _context.JudgementLag(other);
                        // 繁中服分支（2026-12-20）：先用同一時刻的距離粗篩（省規劃時間，結果不變）：前後 _slack 秒內每人最多走 SprintSpeed×_slack 米，
                        // 同一時刻相距超過 NisiClearance＋兩人的切彎餘量＋這段距離時，TooClose 一定不成立。
                        if (Vector2.Distance(self, at) > reach &&
                            (lag <= 0 && otherLag <= 0 || Vector2.Distance(judged, _motion.PositionAt(other, time - otherLag)) > reach))
                            continue;
                        // 繁中服分支（2026-12-18）：比較兩人前後 TimingSlack 秒內走過的路線，而不是同一個時刻的兩個點（見 TimingSlack）。
                        if (PairTooClose(PositionAt, other, time, lag, otherLag, out var clearance) || CutTooClose(time, other, otherLag, out clearance))
                        {
                            hit = new Hit { Time = time, Other = other, Self = self, Obstacle = at, Clearance = clearance, Travelled = travelled };
                            return false;
                        }
                    }
                }
                return true;
            }

            /// <summary>延後後的路線用 speed 走會不會碰到危險範圍（不含 HazardLead 的提前量；繁中服分支，2026-12-20，Revise 用）。</summary>
            internal bool HitsHazard(int slot, List<Vector2> path, double depart, double speed)
            {
                var strict = _strict;
                var cutCheck = _cutCheck;
                _strict = false;
                _cutCheck = false;
                try
                {
                    return !Check(slot, path, depart, double.MaxValue, out _, speed, hazardsOnly: true);
                }
                finally
                {
                    _strict = strict;
                    _cutCheck = cutCheck;
                }
            }

            /// <summary>
            /// 選一個安全的走法（不含起點的路線、出發時間、是否一律衝刺）；找不到時回傳 null。
            /// 先找預留誤差的走法；找不到時退回原本的條件，並把這個人記在 stage.Tight（2026-12-18）。
            /// </summary>
            /// <summary>只用完整的預留誤差選走法（繁中服分支，2026-12-20：PlanStage 試其他順序時用）；找不到時回傳 null。</summary>
            internal (List<Vector2> Points, double Depart, bool Sprint)? ChooseStrict(int slot, List<Vector2> points, double depart)
            {
                _strict = true;
                _slack = TimingSlack;
                _pathSlack = PathSlack;
                try
                {
                    _cutCheck = true;
                    var choice = ChooseCore(slot, points, depart);
                    if (choice != null)
                        return choice;
                    // 加上切彎的檢查找不到時，照 2026-12-20 以前的條件（不看切彎）再找一次。
                    _cutCheck = false;
                    choice = ChooseCore(slot, points, depart);
                    if (choice != null || !AllowEarly || !_stage.Earliest.TryGetValue(slot, out var earliest))
                        return choice;
                    // 繁中服分支（2026-12-20，第二次審查）：可以提早的人（TeaP2Stage.Earliest）依序提早 EarlyAdvances 秒再找（同樣先加上切彎的檢查）。
                    foreach (var advance in EarlyAdvances)
                    {
                        var when = Math.Max(earliest, depart - advance);
                        if (when >= depart - 1e-6)
                            break;
                        _cutCheck = true;
                        choice = ChooseCore(slot, points, when);
                        if (choice == null)
                        {
                            _cutCheck = false;
                            choice = ChooseCore(slot, points, when);
                        }
                        if (choice != null || when <= earliest + 1e-6)
                            return choice;
                    }
                    return null;
                }
                finally
                {
                    _cutCheck = true;
                }
            }

            internal (List<Vector2> Points, double Depart, bool Sprint)? Choose(int slot, List<Vector2> points, double depart)
            {
                try
                {
                    var choice = ChooseStrict(slot, points, depart);
                    if (choice != null)
                        return choice;
                    // 繁中服分支（2026-12-20）：完整的預留誤差找不到時，先試一半（NarrowFactor），還是找不到才退回原本的條件。
                    _slack = TimingSlack * NarrowFactor;
                    _pathSlack = PathSlack * (float)NarrowFactor;
                    _cutCheck = false;
                    choice = ChooseCore(slot, points, depart);
                    if (choice != null)
                    {
                        Narrow.Add(slot);
                        return choice;
                    }
                    _strict = false;
                    choice = ChooseCore(slot, points, depart);
                    if (choice != null)
                        Tight.Add(slot);
                    return choice;
                }
                finally
                {
                    _strict = true;
                    _slack = TimingSlack;
                    _pathSlack = PathSlack;
                    _cutCheck = true;
                }
            }

            /// <summary>
            /// 不受指揮的人（練習者本人）的預測路線（繁中服分支，2026-12-20 第二次審查）：出發時間照原本（他不會等模擬隊員）、
            /// 速度（speed）照原路線的 TeaP2Motion.Speed；原路線用跑的碰到危險範圍時先試同一條路線衝刺（同 ChooseCore），繞路不改變速度、
            /// 不檢查切彎（他的位置沒有網路平滑）。原路線碰到危險範圍、站在原地的人或其他人之前的移動時，依序用完整、一半、原本的預留誤差找繞路
            /// （BestDetour，再 BroadSearch 只試原本的出發時間）；都找不到回傳 null（照原路線）。這一段還沒規劃的模擬隊員只當成站在原地到出發後不久（WaitingClear），
            /// 之後由他們避開這條路線。不記在 Tight、Narrow。
            /// <para>
            /// 繞路不改變速度的原因：繞路變長時 TeaP2Motion.Speed 會改判衝刺，規劃器就會選「繞一大圈衝刺」來躲開原路線上的危險範圍。
            /// 執行模型：躲冰牢：DPS 排隊時 D2 從活水之怒③ 中心出發，判定位置晚 0.35 秒（約 2 米），直線跑出吸取範圍差一點，
            /// 預測成先往南繞 9 米再衝刺往西，模擬隊員照這條路線避開，排隊的 D1、D3 互相找不到路線而相撞。實際的玩家會直接往目標跑。
            /// </para>
            /// <para>
            /// 原因（第二次審查，執行模型加入練習者本人後）：原本預測他沿原路線直線走。原路線常常穿過站在原地的模擬隊員（例如 D4 從水分攤的位置走到大地飛彈的位置，
            /// 直線經過站在南邊的 ST）或活水之怒的吸取範圍，模擬隊員只能避開正在走的人，站在原地的人避不開，規劃器就把「直線穿過去」當成預測。
            /// 實際的玩家會繞過去；預測照會繞的路線，模擬隊員才會避開他實際走的地方。8 個職能輪流當練習者、各 50 種組合，直線預測時
            /// 有 306 輪有模擬隊員出問題（相撞、找不到路線、終審閉庭字母不對，含少數只是預留誤差不足）。
            /// </para>
            /// </summary>
            internal List<Vector2> ChooseUndirected(int slot, List<Vector2> points, double depart, out double speed)
            {
                var levels = new[] { (Strict: true, Slack: TimingSlack, Path: PathSlack), (Strict: true, Slack: TimingSlack * NarrowFactor, Path: PathSlack * (float)NarrowFactor), (Strict: false, Slack: TimingSlack, Path: PathSlack) };
                var basePath = Full(slot, depart, points);
                speed = TeaP2Motion.Speed(basePath, depart, _stage.Arrive);
                var latest = Math.Max(_stage.Deadline + TeaP2Motion.StartLag,
                    depart + TeaP2Motion.StartLag + TeaP2Motion.Length(basePath) / speed + PlanSlack);
                _cutCheck = false;
                _fixedDepart = true;
                try
                {
                    foreach (var level in levels)
                    {
                        _strict = level.Strict;
                        _slack = level.Slack;
                        _pathSlack = level.Path;
                        if (Check(slot, basePath, depart, latest, out var hit, speed))
                            return points;
                        // 原路線用跑的碰到危險範圍（例如活水之怒①出現後，拿水分攤的補師要在吸取前離開 8 米）：同一條路線衝刺（同 ChooseCore）。
                        if (hit.Other == -1 && speed <= TeaP2Motion.RunSpeed &&
                            Check(slot, basePath, depart, latest, out _, TeaP2Motion.SprintSpeed))
                        {
                            speed = TeaP2Motion.SprintSpeed;
                            return points;
                        }
                        var detour = BestDetour(slot, points, depart, latest, hit, 2, speed);
                        if (detour != null)
                            return detour;
                        var broad = BroadSearch(slot, points, depart, latest, speed);
                        if (broad != null)
                            return broad.Value.Points;
                    }
                    return null;
                }
                finally
                {
                    _strict = true;
                    _slack = TimingSlack;
                    _pathSlack = PathSlack;
                    _cutCheck = true;
                    _fixedDepart = false;
                }
            }

            private (List<Vector2> Points, double Depart, bool Sprint)? ChooseCore(int slot, List<Vector2> points, double depart)
            {
                var basePath = Full(slot, depart, points);
                var baseLength = TeaP2Motion.Length(basePath);
                // 繁中服分支（2026-12-18）：各段的到位時限是照「立刻全速出發」訂的，實際移動本來就晚 StartLag 到位（加入 StartLag 之前在遊戲裡也是這樣），
                // 所以時限一起往後移，只讓位置預測變準，不改變實際的到位時間。
                var latest = Math.Max(_stage.Deadline + TeaP2Motion.StartLag,
                    depart + TeaP2Motion.StartLag + baseLength / TeaP2Motion.Speed(basePath, depart, _stage.Arrive) + PlanSlack);
                if (Check(slot, basePath, depart, latest, out var hit))
                    return (points, depart, false);
                // 繁中服分支（2026-12-20，審查）：原路線碰到危險範圍時先試同一條路線衝刺（例如活水之怒①出現後，水分攤的持有者要在吸取前離開 8 米；
                // 嚴格條件另外提前 HazardLead，用跑的來不及）。衝刺一樣檢查非判決與其他範圍。
                // 只在嚴格條件（預留 TimingSlack）時試：不嚴格時也試，TeaP2DataTests 的起步一早一晚掃描會出現不同字母相撞（200 輪中約 25 次）。
                // Revise（整段延後後，不換就會被吸取等打到）例外，不嚴格時也試（LooseSprint）。
                if ((_strict || LooseSprint) && hit.Other == -1 && TeaP2Motion.Speed(basePath, depart, _stage.Arrive) <= TeaP2Motion.RunSpeed &&
                    Check(slot, basePath, depart, latest, out _, TeaP2Motion.SprintSpeed))
                    return (points, depart, true);
                foreach (var delay in ShortDelays)
                    if (Check(slot, Full(slot, depart + delay, points), depart + delay, latest, out _))
                        return (points, depart + delay, false);
                var detour = BestDetour(slot, points, depart, latest, hit, 2);
                if (detour != null)
                    return (detour, depart, false);
                foreach (var delay in LongDelays)
                    if (Check(slot, Full(slot, depart + delay, points), depart + delay, latest, out _))
                        return (points, depart + delay, false);
                foreach (var delay in ShortDelays.Concat(LongDelays))
                {
                    var later = depart + delay;
                    Check(slot, Full(slot, later, points), later, latest, out var lateHit);
                    if (lateHit.Other == -2)
                        break;
                    detour = BestDetour(slot, points, later, latest, lateHit, 1);
                    if (detour != null)
                        return (detour, later, false);
                }
                var broad = BroadSearch(slot, points, depart, latest);
                if (broad != null || !_strict)
                    return broad;
                // 繁中服分支（2026-12-20）：預留誤差的條件下上面都找不到時，最後試一律衝刺（原路線晚 0～1 秒出發、繞路、大範圍繞路）。
                // 原因：執行模型（TeaP2ExecutionTests）躲冰牢：DPS 排隊時，從最南邊斜穿到最北一排的 DPS 要在活水之怒③吸取前離開，
                // 用跑的只能和別人並排跑（找不到預留誤差的路線）；衝刺才能先穿過別人的路線。
                // 只在最後才試，其他情況的走法不變；拿掉這一步時 1200 種組合裡有 2 種只能預留一半誤差（見 NarrowFactor）。
                foreach (var delay in new[] { 0.0 }.Concat(ShortDelays))
                {
                    var when = depart + delay;
                    if (Check(slot, Full(slot, when, points), when, latest, out var sprintHit, TeaP2Motion.SprintSpeed))
                        return (points, when, true);
                    var sprintDetour = BestDetour(slot, points, when, latest, sprintHit, 2, TeaP2Motion.SprintSpeed);
                    if (sprintDetour != null)
                        return (sprintDetour, when, true);
                }
                var broadSprint = BroadSearch(slot, points, depart, latest, TeaP2Motion.SprintSpeed);
                return broadSprint == null ? ((List<Vector2>, double, bool)?)null : (broadSprint.Value.Points, broadSprint.Value.Depart, true);
            }

            /// <summary>
            /// 繞路的最後手段（繁中服分支，2026-12-18）：在路線上 BroadFractions 的位置往左右各試 BroadOffsets 的途經點，
            /// 搭配不同的晚出發，取到位最早的安全走法。用在只在撞到的那一點旁邊繞不過去的情況（例如預留誤差後，相向的兩人要從更遠的地方錯開）。
            /// </summary>
            private (List<Vector2> Points, double Depart, bool Sprint)? BroadSearch(int slot, List<Vector2> points, double depart, double latest, double speed = 0)
            {
                (List<Vector2> Points, double Depart, bool Sprint)? best = null;
                var bestArrival = double.MaxValue;
                foreach (var delay in _fixedDepart ? new[] { 0.0 } : new[] { 0.0 }.Concat(ShortDelays).Concat(LongDelays))
                {
                    var when = depart + delay;
                    if (when + TeaP2Motion.StartLag >= bestArrival)
                        break;
                    var path = Full(slot, when, points);
                    var total = TeaP2Motion.Length(path);
                    if (total < 0.5f)
                        continue;
                    foreach (var fraction in BroadFractions)
                    {
                        var distance = total * fraction;
                        var segment = 0;
                        var walked = 0f;
                        while (segment + 2 < path.Count && walked + Vector2.Distance(path[segment], path[segment + 1]) < distance)
                        {
                            walked += Vector2.Distance(path[segment], path[segment + 1]);
                            segment++;
                        }
                        var direction = path[segment + 1] - path[segment];
                        if (direction.LengthSquared() < 1e-4f)
                            continue;
                        direction = Vector2.Normalize(direction);
                        var normal = new Vector2(-direction.Y, direction.X);
                        var at = TeaP2Motion.Along(path, distance);
                        foreach (var offset in BroadOffsets)
                            foreach (var side in new[] { 1f, -1f })
                            {
                                var point = at + normal * side * offset;
                                if (Vector2.Distance(point, Center) > PlanArena)
                                    continue;
                                var candidatePoints = new List<Vector2>(points);
                                candidatePoints.Insert(segment, point);
                                var candidate = Full(slot, when, candidatePoints);
                                var length = TeaP2Motion.Length(candidate);
                                var arrival = when + TeaP2Motion.StartLag + length / (speed > 0 ? speed : TeaP2Motion.Speed(candidate, when, _stage.Arrive));
                                if (arrival >= bestArrival || !Check(slot, candidate, when, latest, out _, speed))
                                    continue;
                                best = (candidatePoints, when, false);
                                bestArrival = arrival;
                            }
                    }
                }
                return best;
            }

            // 每次輪詢最多嘗試左右各三個繞路點，仍須滿足危險範圍、其他隊員、切彎與到位時限。
            internal List<Vector2> AvoidPlayer(int slot, int player, List<Vector2> points, double now, double speed)
            {
                if (Check(slot, Full(slot, now, points), now, double.MaxValue, out var hit, speed) || hit.Other != player)
                    return null;
                return BestDetour(slot, points, now, _stage.Deadline + TeaP2Motion.StartLag, hit, 1, speed);
            }

            /// <summary>在衝突的那一段插入途經點繞過去（depth 為最多再插幾個），回傳最短的安全路線（不含起點）。</summary>
            private List<Vector2> BestDetour(int slot, List<Vector2> points, double depart, double latest, Hit hit, int depth, double speed = 0)
            {
                if (hit.Other == -2 || hit.Travelled < 0)
                    return null;
                var path = Full(slot, depart, points);
                List<Vector2> best = null;
                var bestLength = float.MaxValue;
                foreach (var candidate in Detours(path, hit))
                {
                    var length = TeaP2Motion.Length(candidate);
                    if (length >= bestLength)
                        continue;
                    var candidatePoints = candidate.GetRange(1, candidate.Count - 1);
                    if (Check(slot, candidate, depart, latest, out var next, speed))
                    {
                        best = candidatePoints;
                        bestLength = length;
                        continue;
                    }
                    if (depth <= 1)
                        continue;
                    var deeper = BestDetour(slot, candidatePoints, depart, latest, next, depth - 1, speed);
                    if (deeper == null)
                        continue;
                    var deeperLength = TeaP2Motion.Length(Full(slot, depart, deeper));
                    if (deeperLength < bestLength)
                    {
                        best = deeper;
                        bestLength = deeperLength;
                    }
                }
                return best;
            }

            /// <summary>從衝突點往路線的左右兩側（先走原本就在的那一側）各試三種距離的途經點。衝突在到位之後時不繞路。</summary>
            private static IEnumerable<List<Vector2>> Detours(List<Vector2> path, Hit hit)
            {
                if (path.Count < 2 || hit.Travelled >= TeaP2Motion.Length(path) - 0.01f)
                    yield break;
                var segment = 0;
                var travelled = hit.Travelled;
                while (segment + 2 < path.Count)
                {
                    var leg = Vector2.Distance(path[segment], path[segment + 1]);
                    if (travelled <= leg)
                        break;
                    travelled -= leg;
                    segment++;
                }
                var direction = path[segment + 1] - path[segment];
                if (direction.LengthSquared() < 1e-4f)
                    yield break;
                direction = Vector2.Normalize(direction);
                var normal = new Vector2(-direction.Y, direction.X);
                var preferred = Vector2.Dot(hit.Self - hit.Obstacle, normal) >= 0 ? 1f : -1f;
                foreach (var side in new[] { preferred, -preferred })
                    foreach (var extra in DetourExtras)
                    {
                        var point = hit.Obstacle + normal * side * (hit.Clearance + extra);
                        if (Vector2.Distance(point, Center) > PlanArena)
                            continue;
                        var detour = new List<Vector2>(path);
                        detour.Insert(segment + 1, point);
                        yield return detour;
                    }
            }
        }

        /// <summary>產生一輪的隨機內容。</summary>
        internal static TeaP2Plan CreatePlan(Random random)
        {
            var plan = new TeaP2Plan
            {
                Chakrams = (ChakramLayout)random.Next(4),
                NisiOnSupports = random.Next(2) == 0,
                WaterStart = random.Next(2) == 0 ? H1 : H2,
                ThunderStart = D1 + random.Next(4),
                IceTank = random.Next(2) == 0 ? MT : ST,
            };
            for (var i = 0; i < 2; i++)
                plan.ChakramJitter[i] = (float)((random.NextDouble() * 2 - 1) * 0.10);
            var group = plan.NisiOnSupports ? new[] { MT, ST, H1, H2 } : new[] { D1, D2, D3, D4 };
            var letters = Shuffle(random, new[] { 0, 1, 2, 3 });
            for (var i = 0; i < 4; i++)
                plan.InitialNisi[group[i]] = letters[i];
            var supportLetters = Shuffle(random, new[] { 0, 1, 2, 3 });
            var dpsLetters = Shuffle(random, new[] { 0, 1, 2, 3 });
            for (var i = 0; i < 4; i++)
            {
                plan.Judgment[i] = supportLetters[i];
                plan.Judgment[4 + i] = dpsLetters[i];
            }
            for (var round = 0; round < 3; round++)
                plan.WaterOrder[round] = Shuffle(random, new[] { 0, 1, 2 });
            var dps = Shuffle(random, new[] { D1, D2, D3, D4 });
            plan.Enumeration[0] = dps[0];
            plan.Enumeration[1] = dps[1];
            return plan;
        }

        internal static int[] Shuffle(Random random, int[] items)
        {
            for (var i = items.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                var swap = items[i];
                items[i] = items[j];
                items[j] = swap;
            }
            return items;
        }
    }
}
