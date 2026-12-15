// 繁中服分支新增（2026-12-15）：首領傷害（P1）資料的型別。資料本身由 tools/fflogs/gen_fru_incoming.py 產生到 FruIncomingData.cs。
// 位置的編號：0 MT、1 ST、2 H1、3 H2、4 D1、5 D2、6 D3、7 D4。
using Simulant.Simulation.Incoming;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// 一招首領傷害：未減傷傷害 ÷ 目標血量上限（九場紀錄的中位數），坦克與非坦克分開。〔FF Logs〕
    /// IgnoresBossMitigation：首領身上的雪仇、牽制、昏亂、武裝解除不會減輕這一招（實作計畫沒有這個欄位，Task 2 依紀錄補上）。
    /// </summary>
    internal struct IncomingAbility
    {
        internal IncomingAbility(double nonTank, double tank, DamageKind kind, bool ignoresBossMitigation = false)
        {
            NonTank = nonTank;
            Tank = tank;
            Kind = kind;
            IgnoresBossMitigation = ignoresBossMitigation;
        }

        internal double NonTank;
        internal double Tank;
        internal DamageKind Kind;
        internal bool IgnoresBossMitigation;
    }

    /// <summary>
    /// 參考那一場隊員施放的減傷、護盾或無敵狀態。Target −1＝首領；Buster 0＝一般，1、2＝第幾次連鎖爆印銘刻那一組。
    /// Shield：這一次護盾的實際大小（紀錄的血量）；紀錄裡被打破（用完）時才知道完整大小，否則 0＝改用 ShieldSize（中位數）。〔FF Logs〕
    /// </summary>
    internal struct PlannedStatus
    {
        internal PlannedStatus(double at, int source, int target, ushort status, float seconds, int buster, double shield = 0)
        {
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
        internal PlannedHeal(double at, int source, int target, double amount, bool tick, uint ability)
        {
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
    }
}
