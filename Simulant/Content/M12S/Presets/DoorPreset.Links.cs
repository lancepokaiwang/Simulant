using Simulant.Content.HeavyweightShared;
using Simulant.Content.M12S.Data;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M12S.Presets
{
    // 繁中服分支：細胞連線（中期與末期共用）。
    internal abstract partial class DoorPreset
    {
        private const uint CellTether = 366, CellTetherIcon = 657;

        /// <summary>把兩個人連起來，拉到 <paramref name="distance"/> 公尺就斷，兩端各炸一個半徑 4 的圓。有人陣亡也算斷。</summary>
        protected void Connect(int a, int b, ushort statusA, ushort statusB, float distance, Action broken)
        {
            if (Finished)
                return;
            var started = Now;
            var punished = 0;
            if (IsAlive(a) && IsAlive(b))
            {
                Scene.Party[a].TetherTo(Scene.Party[b], CellTether);
                Icon(a, CellTetherIcon);
                Icon(b, CellTetherIcon);
                Scene.Party[a].SetStatus(statusA, 60, 0, Boss);
                Scene.Party[b].SetStatus(statusB, 60, 0, Boss);
            }
            Poll(0.1, () =>
            {
                if (Finished)
                    return false;
                var alive = IsAlive(a) && IsAlive(b);
                if (alive && Vector2.Distance(Scene.Party[a].JudgementPosition, Scene.Party[b].JudgementPosition) < distance)
                {
                    // 六秒沒拉斷，之後每秒受罰一次〔cactbot〕。
                    // 連線還在時，看不見的施法者從第 2 秒起約每 1.07 秒放一次，六秒內不打人；同時有好幾對也只放一份〔FF Logs〕。
                    if (Now - started >= 2 && Now >= _nextLysis)
                    {
                        _nextLysis = Now + 1.07;
                        Raidless(46261);
                    }
                    if (Now - started < DoorSchedule.TetherLimit + punished)
                        return true;
                    punished++;
                    Raidless(46261, a, b);
                    PunishStruck("細胞連線", new[] { a, b }, HitPenalty.DamageDown, "六秒內沒有拉斷");
                    return true;
                }
                foreach (var (slot, status) in new[] { (a, statusA), (b, statusB) })
                    if (IsAlive(slot))
                    {
                        Scene.Party[slot].CancelTether();
                        Scene.Party[slot].RemoveStatus(status, Boss);
                    }
                if (alive)
                    Protean("細胞爆炸", new[] { (a, BurstOn(46260, a, DoorData.BreakRadius)), (b, BurstOn(46260, b, DoorData.BreakRadius)) });
                broken?.Invoke();
                return false;
            }, "細胞連線");
        }

        private double _nextLysis;

        private void Raidless(uint action, params int[] slots)
            => Helper(DoorData.Center).Execute(Plain(action), hits: slots.Where(IsAlive).Select(slot => Scene.Party[slot]).ToArray());
    }
}
