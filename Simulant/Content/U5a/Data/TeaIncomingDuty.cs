// 繁中服分支新增（2026-12-20）：絕 亞歷山大殲滅戰首領傷害的保底與責任歸屬（純邏輯，不依賴遊戲記憶體）。
// 使用者 2026-12-20 決定：模擬隊員（含示範模式的替身）被首領傷害打死時，只有「練習者照紀錄做好自己那一份也會死」才保底，
// 留 1 點血並記警告（這是資料或模擬的誤差，要回頭修）；差在練習者（沒補血、沒放減傷或護盾、沒進分攤）時照樣陣亡。〔自訂〕
// 做法：每位隊員記一個「欠量」＝假如練習者照紀錄做好那一格，這位隊員現在會多的血（理想血量 − 實際血量；理想血量在 0 到血量上限之間，
// 所以欠量在 −目前血量 到 血量上限 − 目前血量 之間，負的表示練習者做得比紀錄多）。
// 練習者那一格在紀錄裡的治療、補坦克沒有自動放時加上去；每一下首領傷害，實際傷害比「照計畫」的傷害多的部分加上去（少的扣掉）。
// 練習者本人的治療不逐一攔：模擬隊員的治療（紀錄的治療、假補師補坦克）都經過首領傷害這一邊並登記血量（Mark），
// 所以兩次登記之間血量變多（Sync 時發現）就是練習者補的〔推論：非示範模式只有練習者會在這條路以外補隊員〕，從欠量扣掉；
// 變少（機制處罰等不經過首領傷害的傷害）理想血量也一樣扣，欠量不變。
// 致命的一下時，理想血量扣掉照計畫的傷害還剩 1 點以上，就是差在練習者。
using System;
using System.Collections.Generic;
using System.Linq;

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
        private readonly double[] _lastHp = { double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN };
        private readonly List<TeaDutyStatus> _planned = new List<TeaDutyStatus>();
        /// <summary>這一輪練習者已經陣亡、或已經有模擬隊員因為練習者而陣亡（Settle 判定陣亡）。之後的致命傷害不再保底（連帶）。</summary>
        private bool _faulted;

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

        /// <summary>欠這位隊員多少血（見檔頭；負的表示練習者做得比紀錄多）。</summary>
        internal double Gap(int slot, double hp, double maxHp)
        {
            if (!Valid(slot))
                return 0;
            lock (_gate)
                return Bound(_gap[slot], hp, maxHp);
        }

        /// <summary>
        /// 首領傷害這一邊要結算或改變這位隊員的血量之前呼叫：上次登記（Mark）之後血量變多的部分算練習者補的，從欠量扣掉；
        /// 變少的不動欠量（理想血量也一樣扣）。之後以目前的血量為準。
        /// </summary>
        internal void Sync(int slot, double hp, double maxHp)
        {
            if (!Valid(slot))
                return;
            lock (_gate)
            {
                var last = _lastHp[slot];
                if (!double.IsNaN(last) && hp > last)
                    _gap[slot] -= hp - last;
                _gap[slot] = Bound(_gap[slot], hp, maxHp);
                _lastHp[slot] = hp;
            }
        }

        /// <summary>首領傷害這一邊改變這位隊員的血量之後呼叫（模擬隊員的治療、扣血、保底），登記新的血量；這段變化不算練習者的。</summary>
        internal void Mark(int slot, double hp, double maxHp)
        {
            if (!Valid(slot))
                return;
            lock (_gate)
            {
                _gap[slot] = Bound(_gap[slot], hp, maxHp);
                _lastHp[slot] = hp;
            }
        }

        /// <summary>練習者那一格該做沒做：紀錄裡的治療、補坦克（amount 是血量）。先呼叫 Sync。</summary>
        internal void Owe(int slot, double amount, double hp, double maxHp)
        {
            if (!Valid(slot) || !(amount > 0))
                return;
            lock (_gate)
                _gap[slot] = Bound(_gap[slot] + amount, hp, maxHp);
        }

        /// <summary>
        /// 出招前的血量（繁中服分支 2026-12-20，整合）：假補師把這位隊員補到 goal（只補不扣），照計畫時也一樣補到 goal。
        /// hpBefore：補之前的實際血量（先 Sync），hpAfter：補之後的實際血量（補完先 Mark）；補師是練習者本人時沒有真的補，hpAfter ＝ hpBefore，
        /// 沒補到的部分就成了欠量。
        /// </summary>
        internal void TopUpTo(int slot, double goal, double hpBefore, double hpAfter, double maxHp)
        {
            if (!Valid(slot) || double.IsNaN(goal))
                return;
            lock (_gate)
            {
                var ideal = Math.Min(maxHp, Math.Max(0, hpBefore) + Bound(_gap[slot], hpBefore, maxHp));
                var idealAfter = Math.Max(ideal, Math.Min(maxHp, goal));
                _gap[slot] = Bound(idealAfter - hpAfter, hpAfter, maxHp);
            }
        }

        /// <summary>
        /// 直接指定照計畫的血量（繁中服分支 2026-12-20：保命狀態把血量扣到剩 1 的那一下，照計畫的那一下另外算，見 TeaPreset.ResolveIncoming）。
        /// 先 Mark 實際的血量再呼叫。
        /// </summary>
        internal void SetIdeal(int slot, double idealHp, double hp, double maxHp)
        {
            if (!Valid(slot) || double.IsNaN(idealHp))
                return;
            lock (_gate)
                _gap[slot] = Bound(Math.Min(maxHp, Math.Max(0, idealHp)) - hp, hp, maxHp);
        }

        /// <summary>血量被直接設定（光子爆把全員設成 1、陣亡）時清掉並登記新的血量：理想血量也一樣被設定。</summary>
        internal void Clear(int slot, double hp)
        {
            if (!Valid(slot))
                return;
            lock (_gate)
            {
                _gap[slot] = 0;
                _lastHp[slot] = hp;
            }
        }

        /// <summary>練習者陣亡了（不管是不是首領傷害打死的，呼叫端發現時呼叫）：之後的致命傷害不再保底。</summary>
        internal void MarkFaulted()
        {
            lock (_gate)
                _faulted = true;
        }

        /// <summary>這一輪練習者是否已經陣亡、或已經有模擬隊員因為練習者而陣亡（之後的致命傷害不再保底）。</summary>
        internal bool Faulted
        {
            get
            {
                lock (_gate)
                    return _faulted;
            }
        }

        /// <summary>全部清掉（新的一輪）。</summary>
        internal void Reset()
        {
            lock (_gate)
            {
                _faulted = false;
                Array.Clear(_gap, 0, _gap.Length);
                for (var i = 0; i < _lastHp.Length; i++)
                    _lastHp[i] = double.NaN;
                _planned.Clear();
            }
        }

        /// <summary>登記一項練習者那一格沒有自動放的狀態（在紀錄裡放的那一刻呼叫）。同一目標、同一狀態的舊項目由新的取代（同一個人重放）。</summary>
        /// 繁中服分支（2026-12-20，離線推算找到的）：onlyIfMissing（接續上一段時零點已生效的狀態，TeaIncomingChoice.CarriedOnlyIfMissing）時，
        /// 同一目標、同一狀態的舊項目照持續時間還沒到期就不放（同 TeaIncomingChoice.PlaceCarried：用掉的護盾不會被補成滿的）。
        internal void AddPlanned(TeaDutyStatus status, bool onlyIfMissing = false)
        {
            if (status == null)
                return;
            lock (_gate)
            {
                if (onlyIfMissing && _planned.Any(old => old.Target == status.Target && old.Status == status.Status && old.End > status.Start))
                    return;
                _planned.RemoveAll(old => old.Target == status.Target && old.Status == status.Status);
                _planned.Add(status);
            }
        }

        /// <summary>換段落（首領換了）時呼叫：放在首領身上的（Target ＜ 0）不再算，隊員身上的照舊。</summary>
        internal void ClearBossPlanned()
        {
            lock (_gate)
                _planned.RemoveAll(old => old.Target < 0);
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
        /// 結算一下首領傷害（先呼叫 Sync，扣完血再呼叫 Mark）。realDamage：護盾吸收後實際要扣的血；idealDamage：練習者照紀錄做好時要扣的血（示範模式不用）。
        /// 不致命：活著，欠量加上 realDamage − idealDamage。
        /// 致命：練習者本人（非示範）照常陣亡；示範模式一律保底；其他隊員，理想血量（hp ＋ 欠量，不超過 maxHp）扣掉 idealDamage 還剩 1 點以上，
        /// 是差在練習者，照常陣亡；否則保底（呼叫端把血設成 1 並記警告），欠量清掉。
        /// 繁中服分支（2026-12-20，連帶）：這一輪練習者已經陣亡、或已經有模擬隊員因為練習者陣亡（Faulted）之後，其他隊員的致命傷害也照常陣亡、不保底：
        /// 少了那位隊員（分攤少一份、補師沒了、減傷沒了、坦克只剩一位）之後的傷害是練習者失誤的後果，不是模擬的誤差（離線推算 TeaIncomingSurvival 找到的：
        /// 不補血時先死一位，之後的水分攤、淨化射線少一份而保底；練習坦克不放減傷先死，另一位坦克單吃加重誅罰而保底；都還記成「資料或模擬的誤差」）。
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
                var gap = demo ? 0 : Bound(_gap[slot], hp, maxHp);
                if (demo)
                    idealDamage = realDamage;
                idealHpAfter = Math.Min(maxHp, hp + gap) - idealDamage;
                if (realDamage < hp || hp <= 0)
                {
                    _gap[slot] = Bound(gap + realDamage - idealDamage, hp - realDamage, maxHp);
                    return TeaDutyVerdict.Survive;
                }
                if (practice && !demo)
                {
                    _gap[slot] = 0;
                    _faulted = true;
                    return TeaDutyVerdict.Die;
                }
                if (!demo && (idealHpAfter >= 1 || _faulted))
                {
                    _gap[slot] = 0;
                    _faulted = true;
                    return TeaDutyVerdict.Die;
                }
                _gap[slot] = 0;
                return TeaDutyVerdict.Floor;
            }
        }

        private static bool Valid(int slot) => slot >= 0 && slot < Slots;

        /// <summary>欠量的範圍：理想血量（hp ＋ 欠量）在 0 到 maxHp 之間。</summary>
        private static double Bound(double gap, double hp, double maxHp)
        {
            hp = Math.Max(0, hp);
            if (double.IsNaN(gap))
                return 0;
            return Math.Max(-hp, Math.Min(gap, Math.Max(0, maxHp - hp)));
        }
    }
}
