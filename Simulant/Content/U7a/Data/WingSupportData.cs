// 繁中服分支新增（2026-12-16）：P5 復樂園（光與暗的孤翼）在首領傷害下的隊友支援資料。不碰遊戲，可單元測試（Simulant.Tests/WingSupportDataTests）。
//
// 使用者回報（2026-12-16，附日誌）：自己當 ST（騎士），第一輪孤翼開全減（極致防禦、鐵壁、聖盾陣）不開無敵，
// 吃完第一下連線剩約 10.5 萬，約 2.9 秒後第二下物理扇形扣 11～13 萬當場死。
// 原因〔FF Logs〕：參考那一場第一輪 ST 開神聖領域、第二輪 MT 開行屍走肉，那兩次隊友沒有給開無敵的坦克減傷與盾，補師也幾乎沒補他；
// 首領傷害照紀錄重播假隊友，所以沒開無敵的坦克只有自己的減傷。
// 使用者決定（2026-12-16）：這時假隊友照另一輪的方式幫這位坦克上減傷和盾。
//
// 已知差異〔推論〕：另一輪的支援是同一批隊友給的，照搬時可能同一個技能在一輪裡用兩次（例如第一輪 H1 的水流幕已經給了 MT，
// 支援又給 ST 一次），實戰的冷卻時間不允許。這是為了練習把坦克扛得住，數值以紀錄為準，不另外排冷卻。
using System;

namespace Simulant.Content.U7a.Data
{
    internal static class WingSupportData
    {
        /// <summary>P5 兩輪孤翼的第一次出招（FruIncomingData.P5.HitStarts 的第幾次，從 1 數起）：第一輪 56.77 秒、第二輪 174.23 秒。〔FF Logs〕</summary>
        internal const int FirstRoundHit = 3, SecondRoundHit = 13;

        /// <summary>參考那一場在某一輪開無敵（或保命）的坦克。</summary>
        internal struct LoggedInvuln
        {
            internal LoggedInvuln(int tank, int hit, ushort status, double at)
            {
                Tank = tank;
                Hit = hit;
                Status = status;
                At = at;
            }

            /// <summary>坦克的位置（0 MT、1 ST）。</summary>
            internal int Tank;
            /// <summary>這一輪孤翼的第一次出招。</summary>
            internal int Hit;
            /// <summary>紀錄裡開的狀態。</summary>
            internal ushort Status;
            /// <summary>紀錄裡開的時間（P5 零點起算），和 FruIncomingData.P5 的計畫項目相同。</summary>
            internal double At;
        }

        /// <summary>〔FF Logs〕參考那一場：第一輪 ST 開神聖領域，第二輪 MT 開行屍走肉。</summary>
        internal static readonly LoggedInvuln[] Invulns =
        {
            new LoggedInvuln(1, FirstRoundHit, 82, 52.49),    // ST 神聖領域
            new LoggedInvuln(0, SecondRoundHit, 810, 173.03), // MT 行屍走肉
        };

        /// <summary>
        /// 一項支援：在 Hit 那一輪給 Tank，照紀錄裡 Tank 在另一輪（CopiedFromHit）從 Source 拿到的狀態。
        /// Offset 是相對那一輪孤翼第一下的秒數，兩輪照同一個秒數放（負＝之前，正＝之後）。
        /// </summary>
        internal struct SupportItem
        {
            internal SupportItem(int tank, int hit, int source, ushort status, float seconds, double shield, double offset, int copiedFromHit)
            {
                Tank = tank;
                Hit = hit;
                Source = source;
                Status = status;
                Seconds = seconds;
                Shield = shield;
                Offset = offset;
                CopiedFromHit = copiedFromHit;
            }

            internal int Tank;
            internal int Hit;
            internal int Source;
            internal ushort Status;
            internal float Seconds;
            /// <summary>護盾的實際大小（紀錄裡那一次），0＝不是護盾。</summary>
            internal double Shield;
            internal double Offset;
            internal int CopiedFromHit;
        }

        /// <summary>〔FF Logs〕各項取自 FruIncomingData.P5 的計畫項目（測試核對來源、目標、狀態、秒數、護盾量與時間）。</summary>
        internal static readonly SupportItem[] Items =
        {
            // 第一輪 ST：照第二輪 ST 拿到的（第 13 次出招 174.23 秒前後）。
            new SupportItem(1, FirstRoundHit, 0, 2682, 10.0f, 0, -2.67, SecondRoundHit),     // MT → ST 獻奉（171.56）
            new SupportItem(1, FirstRoundHit, 0, 1178, 7.0f, 58289, -2.13, SecondRoundHit),  // MT → ST 至黑之夜（172.10）
            new SupportItem(1, FirstRoundHit, 2, 2708, 8.0f, 0, -2.09, SecondRoundHit),      // H1 → ST 水流幕（172.14）
            new SupportItem(1, FirstRoundHit, 2, 1218, 15.0f, 35254, 0.40, SecondRoundHit),  // H1 → ST 神祝禱（174.63，第一下之後）
            // 第二輪 MT：照第一輪 MT 拿到的（第 3 次出招 56.77 秒前後）。
            new SupportItem(0, SecondRoundHit, 2, 2708, 8.0f, 0, -1.83, FirstRoundHit),      // H1 → MT 水流幕（54.94）
            new SupportItem(0, SecondRoundHit, 1, 1174, 8.0f, 0, -1.43, FirstRoundHit),      // ST → MT 干預（55.35）
            new SupportItem(0, SecondRoundHit, 1, 2675, 4.0f, 0, -1.43, FirstRoundHit),      // ST → MT 騎士的堅守（55.35）
        };

        /// <summary>換成計畫項目：綁在這一輪孤翼的第一次出招上，紀錄的時間＝那一次的開始時間＋Offset。</summary>
        internal static PlannedStatus ToPlanned(SupportItem item, double[] hitStarts)
        {
            if (hitStarts == null || item.Hit < 1 || item.Hit > hitStarts.Length)
                throw new ArgumentOutOfRangeException(nameof(item), "出招次數超出這個階段的出招清單。");
            return new PlannedStatus(hitStarts[item.Hit - 1] + item.Offset, item.Source, item.Tank, item.Status, item.Seconds, 0,
                item.Shield, item.Hit, item.Offset);
        }
    }
}
