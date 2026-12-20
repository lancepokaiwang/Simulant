// 繁中服分支新增（2026-12-20）：絕亞首領傷害的保底與責任歸屬（純邏輯，不依賴遊戲記憶體）。
// 使用者 2026-12-20 決定：模擬隊員（含示範模式的替身）被首領傷害打死時，只有「練習者照紀錄做好自己那一份也會死」才保底，
// 留 1 點血並記警告（這是資料或模擬的誤差，要回頭修）；差在練習者（沒補血、沒放減傷或護盾、沒進分攤）時照樣陣亡。〔自訂〕
// 做法：每位隊員記一個「欠量」＝假如練習者照紀錄做好那一格，這位隊員現在會多的血（理想血量 − 實際血量，不超過還沒補滿的部分）。
// 練習者那一格在紀錄裡的治療、補坦克沒有自動放時加上去；練習者本人實際補到這位隊員時扣掉；每一下首領傷害，
// 實際傷害比「照計畫」的傷害多的部分加上去（少的扣掉）。致命的一下時，理想血量扣掉照計畫的傷害還剩 1 點以上，就是差在練習者。
using System;
using System.Collections.Generic;

namespace Simulant.Content.U5a.Data
{
    /// <summary>一下首領傷害結算的結果：活著、陣亡（照常）、保底（留 1 點血並記警告）。</summary>
    internal enum TeaDutyVerdict { Survive, Die, Floor }

    /// <summary>
    /// 練習者那一格在紀錄裡放、但因為由練習者本人操作而沒有自動放的狀態（減傷、護盾），只用來算「照計畫」的傷害，不會真的放在任何人身上。
    /// Target：隊員位置 0～7；−1＝主要首領、−2＝第二個首領（首領方的減傷：雪仇、牽制、昏亂）。Shield：護盾剩下的量（血量），0＝不是護盾。
    /// </summary>
    internal sealed class TeaDutyStatus
    {
        internal TeaDutyStatus(double start, double end, int target, ushort status, double shield)
        {
            Start = start;
            End = end;
            Target = target;
            Status = status;
            Shield = Math.Max(0, shield);
            IsShield = Shield > 0;
        }

        internal readonly double Start;
        internal readonly double End;
        internal readonly int Target;
        internal readonly ushort Status;
        /// <summary>登記時是護盾（Shield＞0）；用完（Shield 歸零）後就不算生效。</summary>
        internal readonly bool IsShield;
        internal double Shield;
    }

    /// <summary>練習者的責任帳：每位隊員的欠量、練習者那一格沒有自動放的狀態。執行緒安全（首領傷害在排程執行緒，治療的掛鉤在管理器那一邊）。</summary>
    internal sealed class TeaIncomingDuty
    {
        internal const int Slots = 8;

        /// <summary>
        /// 分攤招式一組的正確人數：15 場裡同一下、同一個 packetID 被打到的人數中位數〔FF Logs〕（產生器 gen_tea_incoming.py 印出的「一個分攤的人數中位數」）。
        /// 一組的人數比這個少、練習者也不在這一組時，少的那一份算練習者的（模擬隊員照規劃走；隊員先前陣亡，非示範時也是練習者的責任）。
        /// 呼叫端知道這一組本來有誰時用呼叫端的（見 <see cref="IdealShare"/>）。
        /// </summary>
        internal static readonly IReadOnlyDictionary<uint, int> StackSize = new Dictionary<uint, int>
        {
            [18496] = 4, // 衝擊波（水壓縮分攤）
            [18503] = 2, // 雙重火箭拳擊（兩位坦克）
            [18530] = 4, // 連帶神判
            [18573] = 4, // 群體斷罪（兩組各 4 人同時結算）
            [18579] = 1, // 加重誅罰（分攤）
            [18580] = 8, // 株連
            [19025] = 8, // 淨化射線
        };

        private readonly object _gate = new object();
        private readonly double[] _gap = new double[Slots];
        private readonly List<TeaDutyStatus> _planned = new List<TeaDutyStatus>();

        /// <summary>
        /// 「照計畫」時這一組分攤幾份：示範模式、練習者在這一組裡、或不是分攤時照實際的 share；
        /// expected＞0（呼叫端給的這一組本來的人數，而且練習者本來就在這一組）或表裡的正確人數比實際多時，用比較多的那個。
        /// expected＜0：呼叫端知道練習者本來就不在這一組，照實際的。
        /// </summary>
        internal static int IdealShare(uint ability, int share, bool practiceInHit, bool demo, int expected = 0)
        {
            share = Math.Max(1, share);
            if (demo || practiceInHit || expected < 0)
                return share;
            if (expected == 0 && !StackSize.TryGetValue(ability, out expected))
                return share;
            return Math.Max(share, expected);
        }

        /// <summary>欠這位隊員多少血：不超過還沒補滿的部分（maxHp − hp）。</summary>
        internal double Gap(int slot, double hp, double maxHp)
        {
            if (!Valid(slot))
                return 0;
            lock (_gate)
                return Clamp(_gap[slot], hp, maxHp);
        }

        /// <summary>練習者那一格該做沒做：紀錄裡的治療、補坦克（amount 是血量）。</summary>
        internal void Owe(int slot, double amount, double hp, double maxHp)
        {
            if (!Valid(slot) || !(amount > 0))
                return;
            lock (_gate)
                _gap[slot] = Clamp(_gap[slot] + amount, hp, maxHp);
        }

        /// <summary>練習者本人實際補到這位隊員（amount 是補進去的量）。</summary>
        internal void Repay(int slot, double amount)
        {
            if (!Valid(slot) || !(amount > 0))
                return;
            lock (_gate)
                _gap[slot] = Math.Max(0, _gap[slot] - amount);
        }

        /// <summary>血量被其他來源改變後（別人的治療、自然回復），欠量不超過還沒補滿的部分。</summary>
        internal void Observe(int slot, double hp, double maxHp)
        {
            if (!Valid(slot))
                return;
            lock (_gate)
                _gap[slot] = Clamp(_gap[slot], hp, maxHp);
        }

        /// <summary>血量被直接設定（光子爆把全員設成 1、復活、陣亡）時清掉：理想血量也一樣被設定。</summary>
        internal void Clear(int slot)
        {
            if (!Valid(slot))
                return;
            lock (_gate)
                _gap[slot] = 0;
        }

        /// <summary>全部清掉（新的一輪）。</summary>
        internal void Reset()
        {
            lock (_gate)
            {
                Array.Clear(_gap, 0, _gap.Length);
                _planned.Clear();
            }
        }

        /// <summary>登記一項練習者那一格沒有自動放的狀態（在紀錄裡放的那一刻呼叫）。同一目標、同一狀態的舊項目由新的取代（同一個人重放）。</summary>
        internal void AddPlanned(TeaDutyStatus status)
        {
            if (status == null)
                return;
            lock (_gate)
            {
                _planned.RemoveAll(old => old.Target == status.Target && old.Status == status.Status);
                _planned.Add(status);
            }
        }

        /// <summary>now 時對 target 生效的這類狀態編號（護盾用完的不算）。</summary>
        internal List<ushort> ActivePlanned(double now, int target)
        {
            var result = new List<ushort>();
            lock (_gate)
            {
                _planned.RemoveAll(old => old.End <= now);
                foreach (var status in _planned)
                    if (status.Target == target && status.Start <= now && (!status.IsShield || status.Shield > 0))
                        result.Add(status.Status);
            }
            return result;
        }

        /// <summary>照計畫時 target 身上這類護盾吸收 amount 的多少（從先放的用起，用掉的量扣掉）。回傳吸收的量。</summary>
        internal double AbsorbPlanned(double now, int target, double amount)
        {
            if (!(amount > 0))
                return 0;
            var absorbed = 0.0;
            lock (_gate)
            {
                foreach (var status in _planned)
                {
                    if (amount <= 0)
                        break;
                    if (status.Target != target || status.Start > now || status.End <= now || status.Shield <= 0)
                        continue;
                    var take = Math.Min(amount, status.Shield);
                    status.Shield -= take;
                    amount -= take;
                    absorbed += take;
                }
            }
            return absorbed;
        }

        /// <summary>
        /// 結算一下首領傷害。realDamage：護盾吸收後實際要扣的血；idealDamage：練習者照紀錄做好時要扣的血（示範模式不用，傳一樣的）。
        /// 不致命：活著，欠量加上 realDamage − idealDamage。
        /// 致命：練習者本人（非示範）照常陣亡；示範模式一律保底；其他隊員，理想血量（hp ＋ 欠量，不超過 maxHp）扣掉 idealDamage 還剩 1 點以上，
        /// 是差在練習者，照常陣亡；否則保底（呼叫端把血設成 1 並記警告），欠量清掉。
        /// idealHpAfter：理想血量扣掉 idealDamage 之後（給日誌用）。
        /// </summary>
        internal TeaDutyVerdict Settle(int slot, bool practice, bool demo, double hp, double maxHp, double realDamage, double idealDamage,
            out double idealHpAfter)
        {
            realDamage = Math.Max(0, realDamage);
            idealDamage = Math.Max(0, idealDamage);
            idealHpAfter = hp - realDamage;
            if (!Valid(slot))
                return realDamage >= hp && hp > 0 ? TeaDutyVerdict.Die : TeaDutyVerdict.Survive;
            lock (_gate)
            {
                var gap = demo ? 0 : Clamp(_gap[slot], hp, maxHp);
                if (demo)
                    idealDamage = realDamage;
                idealHpAfter = Math.Min(maxHp, hp + gap) - idealDamage;
                if (realDamage < hp || hp <= 0)
                {
                    _gap[slot] = Clamp(gap + realDamage - idealDamage, hp - realDamage, maxHp);
                    return TeaDutyVerdict.Survive;
                }
                if (practice && !demo)
                {
                    _gap[slot] = 0;
                    return TeaDutyVerdict.Die;
                }
                if (!demo && idealHpAfter >= 1)
                {
                    _gap[slot] = 0;
                    return TeaDutyVerdict.Die;
                }
                _gap[slot] = 0;
                return TeaDutyVerdict.Floor;
            }
        }

        private static bool Valid(int slot) => slot >= 0 && slot < Slots;

        private static double Clamp(double gap, double hp, double maxHp)
        {
            var room = Math.Max(0, maxHp - Math.Max(0, hp));
            if (double.IsNaN(gap) || gap < 0)
                return 0;
            return Math.Min(gap, room);
        }
    }
}
