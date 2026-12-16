using System;
using System.Collections.Generic;

namespace Simulant.Content.U7a.Data
{
    /// <summary>
    /// P2 絕對零度的四顆光水晶（繁中服分支新增，2026-12-14）：依輸出扣血時模擬隊員的攻擊目標規則。
    /// 光水晶 i 在 Dir8 2i（0 北、逆時針）：0 北、1 西、2 南、3 東。
    /// </summary>
    internal static class LightCrystalData
    {
        /// <summary>光水晶的數量。</summary>
        internal const int Count = 4;

        /// <summary>
        /// 繁中服分支（2026-12-16）：紀錄的死亡事件比實際倒下晚的秒數。
        /// 〔FF Logs〕九場紀錄：光水晶、P1 首領、永久冰晶的死亡事件都在最後一下後 2.04～2.09 秒（多數 2.05），
        /// 光水晶在這段時間沒有施放任何技能，隊伍也在死亡事件之前就開始打永久冰晶；
        /// 使用者確認實戰光水晶血量歸零就倒下、還在讀的技能跟著中斷（2026-12-16）。
        /// </summary>
        internal const double LogDeathLag = 2.05;

        /// <summary>紀錄的死亡事件時間換成實際倒下（最後一下）的時間。</summary>
        internal static double KilledAt(double loggedDeathAt) => loggedDeathAt - LogDeathLag;

        /// <summary>
        /// 站在 dir8（0 北、逆時針）的隊員要打哪一顆光水晶，同 P24AbsoluteZero.AttackNextCrystal 的規則：
        /// 正點打自己那顆（dir8 / 2），斜點打順時針 45 度那個正點的光水晶（(dir8 + 7) % 8 / 2）〔攻略：日野巨集頁〕；
        /// 那顆倒了就從它往後找第一顆還活著的。四顆都倒下時回傳 -1。
        /// </summary>
        internal static int TargetOf(int dir8, bool[] alive)
        {
            var dir = (dir8 % 8 + 8) % 8;
            var own = dir % 2 == 0 ? dir / 2 : (dir + 7) % 8 / 2;
            for (var step = 0; step < Count; step++)
            {
                var index = (own + step) % Count;
                if (index < alive.Length && alive[index])
                    return index;
            }
            return -1;
        }

        /// <summary>
        /// 繁中服分支：模擬隊員在區間 [from, now] 內的傷害比例。紀錄裡這個位置第一下（slotStart）之前不打，
        /// 所以只算 slotStart 之後的部分：<c>outputFactor * max(0, now - max(from, slotStart)) / (now - from)</c>。
        /// 區間長度（now - from）必須大於 0。
        /// </summary>
        internal static double SlotOutputFactor(double outputFactor, double from, double now, double slotStart)
        {
            var active = Math.Max(0, now - Math.Max(from, slotStart));
            return outputFactor * active / (now - from);
        }

        /// <summary>
        /// 站在 dir8 的模擬隊員分到的那顆光水晶（四顆都活著時 TargetOf 選的那顆）；那顆已經倒下時回傳 -1。
        /// 控制者裁定（2026-12-14）：依輸出扣血時模擬隊員只打分到的那顆，倒了就不再打光水晶〔FF Logs：紀錄裡 MT、D3 打的那顆倒下後就沒有再打光水晶〕。
        /// 「倒了換下一顆」（TargetOf）只用在畫面上的攻擊目標。
        /// </summary>
        internal static int AssignedTarget(int dir8, bool[] alive)
        {
            var own = TargetOf(dir8, new[] { true, true, true, true });
            return own < alive.Length && alive[own] ? own : -1;
        }
    }

    /// <summary>
    /// 依輸出扣血時四顆光水晶各自的血量（繁中服分支新增，2026-12-14）。純計算，不碰遊戲物件：
    /// 呼叫端照時間呼叫 Advance 扣模擬隊員與其他來源的傷害、練習者打到時呼叫 Hit，再把回傳的光水晶打倒。
    /// 回傳的是血量歸零的光水晶，呼叫端讓它立刻倒下（繁中服分支 2026-12-16，使用者確認；原本照紀錄的死亡事件再等 2 秒，見 LogDeathLag）。
    /// 剩不到 1 點就算歸零（同 FruDamageShare.Subtract，避免浮點誤差留下打不倒的血量）。
    /// </summary>
    internal sealed class LightCrystalHealth
    {
        private readonly bool[] _reported = new bool[LightCrystalData.Count];

        internal LightCrystalHealth(uint maxHp)
        {
            Hp = new double[LightCrystalData.Count];
            Alive = new bool[LightCrystalData.Count];
            for (var i = 0; i < LightCrystalData.Count; i++)
            {
                Hp[i] = maxHp;
                Alive[i] = true;
            }
        }

        /// <summary>各顆目前的血量。</summary>
        internal double[] Hp { get; }

        /// <summary>各顆是否還活著；血量歸零的同時設為 false。</summary>
        internal bool[] Alive { get; }

        /// <summary>對某一顆造成傷害（練習者的攻擊）。已經倒下或索引超出範圍時不做事；歸零的那顆在下一次 Advance 回報。</summary>
        internal void Hit(int index, double amount)
        {
            if (index < 0 || index >= LightCrystalData.Count || !Alive[index])
                return;
            Hp[index] = FruDamageShare.Subtract(Hp[index], amount);
            if (Hp[index] <= 0)
                Alive[index] = false;
        }

        /// <summary>
        /// 經過 seconds 秒：每個位置把 slotRate × seconds × outputFactor 打到它的目標（targetOfSlot，-1 略過），
        /// 其他來源（寵物、持續傷害）otherRate × seconds 打到每顆還活著的光水晶。
        /// 回傳這次歸零的光水晶索引（由小到大），包含上次 Advance 之後被 Hit 打倒、還沒回報的；每顆只回報一次。
        /// 練習者本人的位置由呼叫端把 outputFactor 設 0（示範模式下照常，由替身的份自動扣）。
        /// </summary>
        internal IReadOnlyList<int> Advance(double seconds, int[] targetOfSlot, double[] slotRate, double[] outputFactor, double otherRate)
        {
            if (seconds > 0)
            {
                var slots = Math.Min(targetOfSlot.Length, Math.Min(slotRate.Length, outputFactor.Length));
                for (var slot = 0; slot < slots; slot++)
                    Hit(targetOfSlot[slot], slotRate[slot] * seconds * outputFactor[slot]);
                if (otherRate > 0)
                    for (var i = 0; i < LightCrystalData.Count; i++)
                        Hit(i, otherRate * seconds);
            }

            List<int> died = null;
            for (var i = 0; i < LightCrystalData.Count; i++)
            {
                if (Alive[i] || _reported[i])
                    continue;
                _reported[i] = true;
                (died ?? (died = new List<int>())).Add(i);
            }
            return (IReadOnlyList<int>)died ?? Array.Empty<int>();
        }
    }
}
