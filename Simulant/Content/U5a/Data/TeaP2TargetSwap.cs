using System;

namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// P2 假隊友轉火的判斷（繁中服分支新增，2026-12-25）。只在依輸出扣血時使用。
    /// 比的是「血量差距比紀錄同一時間多出多少」，因為紀錄裡兩隻的差距本來就會到 14%，最後仍差不多時間倒下〔記錄檔〕。
    /// 門檻與轉火順序都是〔自訂〕。
    /// </summary>
    internal sealed class TeaP2TargetSwap
    {
        internal const double StartAt = 3, MoreAt = 6, StopAt = 1;
        private const int D1 = 4, D2 = 5, D3 = 6, D4 = 7;

        /// <summary>+1：改打殘暴正義號；−1：改打巡航驅逐者；0：照紀錄。</summary>
        internal int Direction { get; private set; }
        internal bool MeleeToo { get; private set; }

        /// <summary>excess 是殘暴正義號比巡航驅逐者多出的差距（百分點，已扣掉紀錄的差距）。</summary>
        internal void Update(double excess, Func<int, bool> available)
        {
            if (Direction != 0 && Direction * excess < StopAt)
            {
                Direction = 0;
                MeleeToo = false;
            }
            if (Direction == 0 && Math.Abs(excess) > StartAt)
                Direction = Math.Sign(excess);
            // 該轉的遠程陣亡或是練習者時，近戰直接補上。
            if (Direction != 0 && (Direction * excess > MoreAt || !available(Direction > 0 ? D4 : D3)))
                MeleeToo = true;
        }

        internal bool Switched(int slot) => Direction != 0 && (slot == D3 || slot == D4 || MeleeToo && (slot == D1 || slot == D2));

        /// <summary>這個位置在紀錄裡主要打巡航驅逐者（D1、D4）。</summary>
        internal static bool MainlyCruise(int slot) => slot == D1 || slot == D4;

        /// <summary>真的換了首領的人（原本主要就打那一隻的不算）；提示與演出用。</summary>
        internal bool ChangesBoss(int slot) => Switched(slot) && MainlyCruise(slot) == Direction > 0;
    }
}
