// 繁中服分支：依輸出扣血與首領傷害共用的資料型別與純計算，不依賴遊戲，測試專案直接連結這個檔案。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    /// <summary>
    /// 一個目標在一份擊殺紀錄裡被打的過程〔FF Logs〕。第 i 格是開始後 i × Step 秒為止的累計傷害，最後一格是結束時的累計。
    /// </summary>
    internal sealed class DamageCurve
    {
        internal DamageCurve(uint maxHp, double start, double end, double step, string total, params string[] direct)
        {
            MaxHp = maxHp;
            Start = start;
            End = end;
            Step = step;
            _total = Parse(total);
            _direct = direct.Select(Parse).ToArray();
        }

        /// <summary>紀錄結束後照最後這麼多秒的平均速度繼續打〔推論〕，練習者的份不夠時目標才會晚一點倒。</summary>
        private const double TailSeconds = 15;
        private readonly double[] _total;
        private readonly double[][] _direct;

        internal uint MaxHp { get; }
        internal double Start { get; }
        /// <summary>紀錄裡最後一次有人打到它的時間。</summary>
        internal double End { get; }
        internal double Step { get; }

        /// <summary>到 time 為止全隊的累計傷害，包含寵物與持續傷害。</summary>
        internal double Total(double time) => At(_total, time);
        /// <summary>到 time 為止某個位置自己打出的累計傷害，不含寵物與持續傷害。</summary>
        internal double Direct(int slot, double time) => At(_direct[slot], time);

        /// <summary>紀錄結束後的延續傷害。小怪不延續：小怪沒倒時由隊友打首領的份補上（見 DamagePool）。</summary>
        internal double TotalWithTail(double time) => Tail(Total, time);
        internal double DirectWithTail(int slot, double time) => Tail(t => Direct(slot, t), time);

        private double Tail(Func<double, double> value, double time)
        {
            var end = value(End);
            return time <= End ? value(time) : end + (end - value(End - TailSeconds)) / TailSeconds * (time - End);
        }

        private double At(double[] values, double time)
        {
            var last = values.Length - 1;
            if (time <= Start)
                return 0;
            if (time >= End || last == 0)
                return values[last];
            var position = (time - Start) / Step;
            var index = Math.Min((int)position, last - 1);
            var from = Start + index * Step;
            var to = index == last - 1 ? End : from + Step;
            return values[index] + (values[index + 1] - values[index]) * Math.Min(1, (time - from) / (to - from));
        }

        private static double[] Parse(string text)
            => text.Split(',').Select(item => double.Parse(item, CultureInfo.InvariantCulture)).ToArray();
    }

    /// <summary>
    /// 扣血的分配：隊友的輸出照紀錄自動扣，練習者的份要自己打。純計算，由 HeavyweightPreset 每半秒推進一次。
    /// 小怪比紀錄早倒時，紀錄裡剩下的份改打其他小怪或首領；比紀錄晚倒時，隊友打首領的份先拿來打小怪。
    /// </summary>
    internal sealed class DamagePool
    {
        internal sealed class Target
        {
            internal Target(DamageCurve curve, uint maxHp, bool main)
            {
                Curve = curve;
                MaxHp = maxHp;
                Hp = maxHp;
                Main = main;
            }

            internal DamageCurve Curve { get; }
            internal uint MaxHp { get; }
            /// <summary>首領。其他都是小怪。</summary>
            internal bool Main { get; }
            internal double Hp { get; set; }
            /// <summary>已經出現、可以被打。</summary>
            internal bool Active { get; set; }
            internal bool Down => Hp <= 0;
            /// <summary>這個時間之前血量不會低於 1。</summary>
            internal double FloorUntil { get; set; } = double.NegativeInfinity;
            /// <summary>只有練習者自己打得到（關著他的籠子），隊友的輸出不會補上。</summary>
            internal bool Private { get; set; }
            internal double Waiting { get; set; }

            internal void Hit(double amount, double time)
            {
                if (amount <= 0 || Down)
                    return;
                var left = Hp - amount;
                // 剩不到 1 點算打倒，免得浮點誤差留下極小的血量。
                Hp = left >= 1 ? left : time < FloorUntil ? 1 : 0;
            }
        }

        private readonly List<Target> _targets = new List<Target>();
        internal IReadOnlyList<Target> Targets => _targets;
        internal void Add(Target target) => _targets.Add(target);

        /// <param name="practice">練習者的位置，示範模式是 −1（全部自動扣）。</param>
        /// <param name="factor">每個位置目前的輸出倍率：陣亡 0、傷害降低 0.1、其他 1。</param>
        internal void Advance(double from, double to, int practice, Func<int, double> factor)
        {
            if (to <= from)
                return;
            foreach (var target in _targets.Where(target => target.Curve != null).ToArray())
            {
                var curve = target.Curve;
                var amount = target.Main ? curve.TotalWithTail(to) - curve.TotalWithTail(from) : curve.Total(to) - curve.Total(from);
                for (var slot = 0; slot < 8; slot++)
                {
                    var direct = target.Main ? curve.DirectWithTail(slot, to) - curve.DirectWithTail(slot, from) : curve.Direct(slot, to) - curve.Direct(slot, from);
                    amount -= direct * (slot == practice ? 1 : 1 - factor(slot));
                }
                target.Waiting += Math.Max(0, amount);
                var receiver = Receiver(target, to);
                if (receiver == null)
                    continue;
                receiver.Hit(target.Waiting, to);
                target.Waiting = 0;
            }
        }

        /// <summary>還活著的首領血量變成平均值（阿卡狄亞零式登天鬥技場 重量級2的兄弟同心）。</summary>
        internal void AverageMains()
        {
            var alive = _targets.Where(target => target.Main && !target.Down).ToArray();
            if (alive.Length < 2)
                return;
            var average = alive.Average(target => target.Hp / target.MaxHp);
            foreach (var target in alive)
                target.Hp = average * target.MaxHp;
        }

        /// <summary>紀錄裡兩隻首領到 time 為止剩下的血量比例，averages 是血量平均的時間。</summary>
        internal static double[] LoggedFractions(DamageCurve[] curves, double[] averages, double time)
        {
            var hp = curves.Select(curve => (double)curve.MaxHp).ToArray();
            var last = double.NegativeInfinity;
            foreach (var at in averages.Where(value => value < time).OrderBy(value => value).Concat(new[] { time }))
            {
                for (var i = 0; i < hp.Length; i++)
                    hp[i] -= curves[i].Total(at) - curves[i].Total(last);
                last = at;
                if (at < time && hp.Length > 1)
                {
                    var average = hp.Select((value, i) => value / curves[i].MaxHp).Average();
                    for (var i = 0; i < hp.Length; i++)
                        hp[i] = average * curves[i].MaxHp;
                }
            }
            return hp.Select((value, i) => Math.Max(0, value / curves[i].MaxHp)).ToArray();
        }

        private Target Receiver(Target target, double time)
        {
            var adds = _targets.Where(other => !other.Main && !other.Private && other.Active && !other.Down);
            if (target.Main)
                return adds.Where(other => time > other.Curve.End).OrderBy(other => other.Hp).FirstOrDefault() ?? (target.Active && !target.Down ? target
                    : target.Down ? _targets.FirstOrDefault(other => other.Main && other.Active && !other.Down) : null);
            if (!target.Down)
                return target.Active ? target : null;
            return adds.OrderBy(other => other.Hp).FirstOrDefault() ?? _targets.FirstOrDefault(other => other.Main && other.Active && !other.Down);
        }
    }

    /// <summary>一招未減傷的傷害 ÷ 目標血量上限，坦克與其他人分開〔FF Logs〕。</summary>
    internal struct IncomingHit
    {
        internal IncomingHit(double tank, double other, bool physical)
        {
            Tank = tank;
            Other = other;
            Physical = physical;
        }

        internal double Tank { get; }
        internal double Other { get; }
        internal bool Physical { get; }
    }

    /// <summary>隊友在紀錄裡施放的一次減傷或護盾。Target −1 是首領；Shield 是這一次護盾實際吸收的量，0 是沒有被打破。</summary>
    internal struct PlannedBuff
    {
        internal double At, Seconds, Shield;
        internal int Source, Target;
        internal ushort Status;
    }

    /// <summary>
    /// 繁中服分支：一層裡「哪一招打到人會附加哪個減益」。戰報裡附加次數和命中次數相同，所以照招式附加，不看站位對錯〔FF Logs〕。
    /// 機制自己給的狀態（順位、細胞、耐性降低等）由各段落處理，不放在這裡，免得給兩次。
    /// </summary>
    internal sealed class AfflictionTable
    {
        /// <summary>技能 → 狀態與秒數。</summary>
        internal Dictionary<uint, (ushort Status, float Seconds)> OnHit;
        /// <summary>技能 → 屬性耐性降低的狀態；身上有這個狀態時被打到就陣亡。物理與魔法易傷依傷害類型判斷，不用列。</summary>
        internal Dictionary<uint, ushort> Weakness = new Dictionary<uint, ushort>();
    }

    /// <summary>
    /// 繁中服分支：易傷只加重同一類的傷害。登天鬥 16 場戰報：帶著魔法易傷吃魔法傷害，原始傷害是平常的 18 到 60 倍，沒開無敵的全部陣亡；
    /// 吃物理傷害（普通攻擊）則和平常一樣。物理易傷反過來，吃魔法傷害（大火 30 次）也和平常一樣〔FF Logs〕。
    /// </summary>
    internal static class VulnerabilityRules
    {
        internal const ushort PhysicalUp = 2940, MagicUp = 2941;

        /// <summary>這種傷害類型會被哪個易傷加重；0 是沒有。類型是技能表的 AttackType：1 斬擊、2 突刺、3 打擊、5 魔法〔遊戲資料〕。</summary>
        internal static ushort AmplifierOf(uint attackType)
            => attackType == 5 ? MagicUp : attackType >= 1 && attackType <= 3 ? PhysicalUp : (ushort)0;
    }

    internal struct PlannedCure
    {
        internal double At, Amount;
        internal int Source, Target;
    }

    /// <summary>產生的資料以文字存放，載入時才拆開；幾千筆的陣列初始化會讓載入時堆疊溢位。</summary>
    internal static class PlanText
    {
        private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);
        private static IEnumerable<string[]> Rows(string[] lines) => lines.SelectMany(line => line.Split(';')).Select(row => row.Split(','));

        internal static PlannedBuff[] Buffs(params string[] lines) => Rows(lines).Select(row => new PlannedBuff
        {
            At = Number(row[0]), Source = int.Parse(row[1]), Target = int.Parse(row[2]), Status = ushort.Parse(row[3]), Seconds = Number(row[4]), Shield = Number(row[5])
        }).ToArray();

        internal static PlannedCure[] Cures(params string[] lines) => Rows(lines).Select(row => new PlannedCure
        {
            At = Number(row[0]), Source = int.Parse(row[1]), Target = int.Parse(row[2]), Amount = Number(row[3])
        }).ToArray();

        /// <summary>「職業:技能=量,技能=量」。</summary>
        internal static Dictionary<uint, Dictionary<uint, int>> Table(params string[] lines)
            => lines.Select(line => line.Split(':')).ToDictionary(parts => uint.Parse(parts[0]),
                parts => parts[1].Split(',').Select(item => item.Split('=')).ToDictionary(item => uint.Parse(item[0]), item => int.Parse(item[1])));
    }

    /// <summary>一層需要的全部資料。</summary>
    internal sealed class CombatData
    {
        internal uint[] Jobs, MaxHp;
        internal Dictionary<uint, Dictionary<uint, int>> ActionDamage, PlayerHeal;
        internal Dictionary<uint, int> JobAverage;
        internal Dictionary<ushort, double> ShieldSize;
        internal Dictionary<uint, IncomingHit> Hits;
        /// <summary>平均分攤的招式與紀錄裡的分攤人數；人數不同時每個人吃到的量照比例變〔推論〕。</summary>
        internal Dictionary<uint, int> Shared;
        /// <summary>分攤人數少到傷害不照比例的情況：（技能、實際人數）→ 每人的量〔FF Logs〕。</summary>
        internal Dictionary<(uint Action, int Victims), IncomingHit> ByVictims = null;
        /// <summary>不吃首領身上減益（昏亂、牽制、血仇、武裝解除）的招式。沒有資料的層是 null，全部都吃。</summary>
        internal uint[] IgnoreBossDebuffs = null;
        internal PlannedBuff[] Statuses;
        internal PlannedCure[] Heals;

        /// <summary>練習者打一下的傷害：同職業同技能的平均，沒有時用職業的平均，職業也沒有時用同位置那個職業的平均。</summary>
        internal uint DamageFor(uint job, int slot, uint action)
        {
            if (ActionDamage.TryGetValue(job, out var actions))
                return (uint)(actions.TryGetValue(action, out var amount) ? amount : JobAverage[job]);
            return (uint)JobAverage[Jobs[slot]];
        }

        /// <summary>這一招對一個人的傷害占血量上限的比例。沒有資料的招式都是要躲的範圍，用其他要躲的範圍的水準〔推論〕。</summary>
        internal IncomingHit HitOf(uint action, out bool estimated)
        {
            estimated = !Hits.TryGetValue(action, out var hit);
            return estimated ? new IncomingHit(0.25, 0.68, false) : hit;
        }

        internal double Fraction(uint action, int slot, int victims, out bool physical, out bool estimated)
        {
            var hit = HitOf(action, out estimated);
            physical = hit.Physical;
            if (ByVictims != null && ByVictims.TryGetValue((action, victims), out var exact))
                return slot < 2 ? exact.Tank : exact.Other;
            var share = Shared != null && Shared.TryGetValue(action, out var usual) && victims > 0 ? (double)usual / victims : 1;
            return (slot < 2 ? hit.Tank : hit.Other) * share;
        }
    }
}
