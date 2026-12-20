// 繁中服分支新增（2026-12-15）：首領傷害資料的型別（P1 起，同日延伸到 P1～P5 的階段表）。資料本身由 tools/fflogs/gen_fru_incoming.py 產生到 FruIncomingData.cs。
// 位置的編號：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
using System;
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 一個階段（P1～P5）的首領傷害資料：參考那一場的計畫與出招清單，時間都以該階段的零點起算（零點見開發說明 09〈階段表〉）。
    /// 招式傷害、減傷表、護盾量、練習者治療量是全場共用的，在 FruIncomingData 的最上層。
    /// </summary>
    internal sealed class IncomingPhase
    {
        internal IncomingPhase(int number, double hitGap, uint[] autos, double[] hitStarts, PlannedStatus[] statuses, PlannedCast[] casts, PlannedHeal[] heals)
        {
            Number = number;
            HitGap = hitGap;
            Autos = autos;
            HitStarts = hitStarts;
            Statuses = statuses;
            Casts = casts;
            Heals = heals;
        }

        /// <summary>第幾個階段（1～5）。</summary>
        internal readonly int Number;
        /// <summary>
        /// 出招的間隔（秒）：和上一下相隔超過這麼多秒算下一次出招。P1 是 1.0（用使用者的日誌核對過）；P2～P5 由產生器從 9 場紀錄的
        /// 相鄰傷害間隔裡，找 0.3～3 秒之間最寬、沒有觀測到任何間隔的區間取中點〔FF Logs〕〔自訂〕。
        /// </summary>
        internal readonly double HitGap;
        /// <summary>這個階段首領的普攻編號（不算出招，綁定的計數不含它們）。</summary>
        internal readonly uint[] Autos;
        /// <summary>參考那一場每一次出招第一下的結算時間（階段零點起算），驗證與日誌用。</summary>
        internal readonly double[] HitStarts;
        /// <summary>隊員施放的減傷、護盾、無敵，依時間排序。Target −1＝該階段主要首領，−2＝第二個首領（只有 P4 的暗之巫女）。</summary>
        internal readonly PlannedStatus[] Statuses;
        /// <summary>隊員的技能施放（只有演出），依時間排序。</summary>
        internal readonly PlannedCast[] Casts;
        /// <summary>治療，依時間排序。</summary>
        internal readonly PlannedHeal[] Heals;

        // 繁中服分支（2026-12-20）：光錘換位要整批移轉群體盾，否則施放者那一筆留在原位，
        // 另一筆又轉回施放者，會重複給盾並漏掉隊友。單人減傷與自然回復仍留在自己身上。
        internal int StatusTarget(PlannedStatus item, int[] map)
        {
            if (map == null || item.Source != item.Target)
                return IncomingTargetSwap.MapItem(map, item.Source, item.Target);
            if (Number != 2 || item.Buster != 0 || (item.Status != 2609 && item.Status != 1362))
                return item.Target;

            // 〔FF Logs〕均衡預後、聖光幕簾按同一來源、時間與出招錨點分組。只移轉計畫中已有的紀錄。
            foreach (var other in Statuses)
                if (other.Source == item.Source && other.Status == item.Status && other.At == item.At &&
                    other.Anchor.Hit == item.Anchor.Hit && other.Anchor.Offset == item.Anchor.Offset &&
                    other.Buster == 0 && other.Target != item.Target && other.Target >= 0 && other.Target < map.Length)
                    return IncomingTargetSwap.Map(map, item.Target);
            return item.Target;
        }
    }

    /// <summary>
    /// 一招首領傷害：未減傷傷害 ÷ 目標血量上限（九場紀錄的中位數），坦克與非坦克分開。〔FF Logs〕
    /// IgnoresBossMitigation：首領身上的雪仇、牽制、昏亂、武裝解除不會減輕這一招（實作計畫沒有這個欄位，Task 2 依紀錄補上）。
    /// TankWithParty：坦克和隊員一起吃時的比例；NaN＝沒有分開（坦克一律用 Tank）。有值時 Tank 是一位坦克單獨吃的量，
    /// 只有坦克被打到時 k 位坦克各吃 Tank ÷ k（2026-12-15，死亡輪迴：紀錄裡單吃約 0.71、兩位坦克一起約 0.35、和六人一起約 0.10）〔FF Logs〕。
    /// </summary>
    internal struct IncomingAbility
    {
        internal IncomingAbility(double nonTank, double tank, DamageKind kind, bool ignoresBossMitigation = false, double tankWithParty = double.NaN)
        {
            NonTank = nonTank;
            Tank = tank;
            Kind = kind;
            IgnoresBossMitigation = ignoresBossMitigation;
            TankWithParty = tankWithParty;
        }

        internal double NonTank;
        internal double Tank;
        internal DamageKind Kind;
        internal bool IgnoresBossMitigation;
        internal double TankWithParty;

        /// <summary>
        /// 坦克這一次的比例：沒有分開時就是 Tank；分開時，這一次有隊員一起被打到用 TankWithParty，只有坦克時用 Tank ÷ 坦克人數。
        /// </summary>
        internal double TankRatio(bool withParty, int tanks)
            => double.IsNaN(TankWithParty) ? Tank : withParty ? TankWithParty : Tank / Math.Max(1, tanks);
    }

    /// <summary>
    /// 參考那一場隊員施放的減傷、護盾或無敵狀態。Target −1＝該階段主要首領，−2＝第二個首領（只有 P4 的暗之巫女 17835）；
    /// Buster 0＝一般，1、2＝第幾次連鎖爆印銘刻那一組（只有 P1）。
    /// Shield：這一次護盾的實際大小（紀錄的血量）；紀錄裡被打破（用完）時才知道完整大小，否則 0＝改用 ShieldSize（中位數）。〔FF Logs〕
    /// Anchor：綁定到首領的第幾次出招（相對那一次的秒數；負＝之前，正＝之後），見 IncomingAnchor。0＝不綁，照時間放。
    /// </summary>
    internal struct PlannedStatus
    {
        internal PlannedStatus(double at, int source, int target, ushort status, float seconds, int buster, double shield = 0,
            int anchorHit = 0, double anchorOffset = 0)
        {
            Anchor = new IncomingAnchor(anchorHit, anchorOffset);
            At = at;
            Source = source;
            Target = target;
            Status = status;
            Seconds = seconds;
            Buster = buster;
            Shield = shield;
        }

        internal double At;
        internal int Source;
        internal int Target;
        internal ushort Status;
        internal float Seconds;
        internal int Buster;
        internal double Shield;
        internal IncomingAnchor Anchor;
    }

    /// <summary>
    /// 計畫項目綁定到首領的某一招（2026-12-15）：模擬機制的時間和紀錄差零點幾秒，緊貼某一招的護盾、減傷、治療會先後顛倒，
    /// 所以紀錄裡在某一次出招前後 2 秒內的項目改成看模擬實際打下來的那一次。〔自訂〕
    /// Hit＝首領在該階段的第幾次出招（不含該階段的普攻與出血、不分技能；和上一下相隔超過 1 秒算下一次；從 1 數起），0＝不綁；
    /// Offset＝相對那一次第一下的秒數。
    /// Offset ≤ 0：照時間放，但最晚在那一次第一下結算前放。Offset ＞ 0：模擬的那一次第一下打下來後再隔 Offset 秒放。
    /// </summary>
    internal struct IncomingAnchor
    {
        internal IncomingAnchor(int hit, double offset)
        {
            Hit = hit;
            Offset = offset;
        }

        internal int Hit;
        internal double Offset;
    }

    /// <summary>參考那一場隊員的技能施放（只有演出）。Target −1＝首領。</summary>
    internal struct PlannedCast
    {
        internal PlannedCast(double at, int source, uint action, int target)
        {
            At = at;
            Source = source;
            Action = action;
            Target = target;
        }

        internal double At;
        internal int Source;
        internal uint Action;
        internal int Target;
    }

    /// <summary>
    /// 參考那一場的一筆治療。Source −1＝環境或非隊員（一定放，例如白魔放出的鈴）。
    /// FF Logs 的 Combined HoTs 是個別持續回復每一跳的重複加總，產生器不收，所以沒有 −2（控制者裁定，2026-12-15）。
    /// Amount＝治療量含溢出（紀錄的血量單位）。
    /// Ability＝紀錄的技能編號（持續回復是 1000000＋狀態編號）；自然回復是 FruIncomingData.RegenerationAbility，
    /// 用來分辨「練習者本人的自然回復不放」（實作計畫的 PlannedHeal 沒有這個欄位，Task 2 補上）。
    /// </summary>
    internal struct PlannedHeal
    {
        internal PlannedHeal(double at, int source, int target, double amount, bool tick, uint ability,
            int anchorHit = 0, double anchorOffset = 0)
        {
            Anchor = new IncomingAnchor(anchorHit, anchorOffset);
            At = at;
            Source = source;
            Target = target;
            Amount = amount;
            Tick = tick;
            Ability = ability;
        }

        internal double At;
        internal int Source;
        internal int Target;
        internal double Amount;
        internal bool Tick;
        internal uint Ability;
        internal IncomingAnchor Anchor;
    }
}
