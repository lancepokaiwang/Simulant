using Simulant.Content.HeavyweightShared;
using Simulant.Content.M9S.Data;
using Simulant.Core.Entity;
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

namespace Simulant.Content.M9S.Presets
{
    internal enum M9SSonicOrder
    {
        Any, SharedFirst, SpreadFirst
    }

    /// <summary>繁中服分支：籠中地獄。兩組人輪流踩塔關進籠子，場外的四個人處理音波。</summary>
    [PhaseSelectionOrder(10)]
    internal sealed class M9SHellInACell : M9SSectionPreset
    {
        internal override M9SSection Section => M9SSection.HellInACell;
        public override string Name => "10 籠中地獄、音波、粉碎脈衝";
        public override string Description => "四座塔各一人踩，踩到的人被關進籠子，要打倒自己的籠子才能出來。MT 組踩第一次，ST 組踩第二次，" +
            "從正北起順時針依序是坦克、補師、近戰、遠程。\n" +
            "沒踩塔的四個人處理兩次音波：聚集音波四人一起站在籠子之間最寬的空隙；擴散音波把最寬的空隙當成十二點，坦克站十二點，補師站左後，兩名輸出站右後一起分攤。\n\n" +
            "籠子固定在紀錄中的時間倒下；勾選「依傷害輸出扣血」時，關著你的那一個要自己打倒。塔有三種排法、每次再旋轉 45 度的倍數，兩種音波的先後也是隨機的（旋轉是推論）。" +
            "漏踩一座塔是全體傷害加 15 秒的持續傷害，和紀錄相同。跑出籠子給傷害降低是推論，沒有做拉回去的效果。\n\n" + SourceNote;

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(),
            IncomingOption(),
            new ComboBoxOption<M9SSonicOrder>(nameof(SonicOrder), "音波的順序", M9SSonicOrder.Any, new Map<M9SSonicOrder>
            {
                [M9SSonicOrder.Any] = "隨機",
                [M9SSonicOrder.SharedFirst] = "先聚集再擴散",
                [M9SSonicOrder.SpreadFirst] = "先擴散再聚集"
            }),
            Branch(nameof(TowerPlaces), "第一組塔的方位（第二組是剩下四個）", Enumerable.Range(0, CellData.Patterns).Select(CellData.FirstSetName).ToArray())
        };

        [SimOption] public int TowerPlaces { get; set; }
        [SimOption] public M9SSonicOrder SonicOrder { get; set; }
        protected override bool NeedsCells => true;

        private const ushort AfterEffectStatus = 4730, LockedStatus = 4731, CellStatus = 4739;
        private const uint ChainTether = 353;
        private const double LeaveInterval = 3;

        private int[][] _towers;
        private readonly bool[] _sharedFirst = new bool[CellData.Sets];
        private readonly double[] _afterEffectUntil = new double[8];
        private readonly double[] _nextLeaveHit = new double[8];
        // 每個籠子裡關的是誰，沒有人時是 -1。
        private readonly int[] _prisoner = new int[CellData.Sets * CellData.PerSet];

        protected override void PrepareExercise()
        {
            _towers = CellData.Build(Fix(TowerPlaces, Random.Next(CellData.Patterns)));
            for (var set = 0; set < CellData.Sets; set++)
            {
                var random = Random.Next(2) == 0;
                _sharedFirst[set] = SonicOrder == M9SSonicOrder.Any ? random : SonicOrder == M9SSonicOrder.SharedFirst;
            }
            for (var i = 0; i < _prisoner.Length; i++)
                _prisoner[i] = -1;
        }

        protected override void Build(SimTimeline timeline)
        {
            for (var set = 0; set < CellData.Sets; set++)
            {
                AddTowers(timeline, set);
                for (var round = 0; round < 2; round++)
                    AddSonic(timeline, set, round);
            }
            // 近戰的籠子比第二次音波晚倒，還被關著的人等籠子倒了才走。
            timeline.At(T(M9SSchedule.SonicCast[0][1]) + M9SSchedule.SonicDelay + 0.3, () => ReturnToBoss(slot => !IsCaged(slot)), "第一輪結束，回到首領旁");
            timeline.At(CellsEnd(0) + 0.05, () => ReturnToBoss(slot => CellData.IsOnTowers(slot, 0) && CellData.DownAfterHit[0][slot / 2] >= CellData.DownAfterHit[0].Max()), "最後一個籠子倒下，回到首領旁");
            timeline.At(T(M9SSchedule.SonicCast[1][1]) + M9SSchedule.SonicDelay + 0.15, () => MoveAll(slot => Spot(NeutralSpots[slot], 1),
                T(M9SSchedule.CellPulses[0]) + 0.2, T(M9SSchedule.CellPulses[0]) + 0.3), "第二輪結束，回到首領旁");
            // 從第一次讀條到兩輪音波結束，首領不跟著坦克轉〔FF Logs〕三場相符，第二輪結束後的脈衝才恢復。
            timeline.At(T(M9SSchedule.CellCast[0]) + 0.05, () => Boss.FollowTopEnmity = EnmityFollowMode.Disabled, "首領固定面向");
            timeline.At(T(M9SSchedule.CellPulses[0]) + 1.5, () => FaceTank(), "首領恢復跟著坦克");
            foreach (var pulse in M9SSchedule.CellPulses)
                AddPulse(timeline, T(pulse), PulseData.Many);
        }

        /// <summary>練習者的籠子要自己打倒。</summary>
        private bool OwnCell => DamageActive && !IsDemo;
        private double ForcedOpen => T(M9SSchedule.EndOf(Section)) - 0.2;

        private bool IsCaged(int slot) => _prisoner.Contains(slot);

        /// <summary>這一輪最晚倒下的籠子之後 0.1 秒。</summary>
        private double CellsEnd(int set) => T(M9SSchedule.CellHit[set]) + CellData.DownAfterHit[set].Max() + 0.1;

        private void ReturnToBoss(Func<int, bool> who)
        {
            for (var slot = 0; slot < 8; slot++)
                if (who(slot))
                    Move(slot, Spot(NeutralSpots[slot], 1), (T(M9SSchedule.CellCast[1]) - 1, T(M9SSchedule.CellCast[1])), T(M9SSchedule.CellCast[1]) + 0.2);
        }

        // ── 塔與籠子 ──
        private void AddTowers(SimTimeline timeline, int set)
        {
            var places = _towers[set];
            var cast = T(M9SSchedule.CellCast[set]);
            var hit = T(M9SSchedule.CellHit[set]);
            var last = Math.Max(T(M9SSchedule.SonicCast[set][1]) + M9SSchedule.SonicDelay + 0.1, CellsEnd(set));
            var tower = Define(45974, ActionArea.Circle(CellData.TowerRadius));
            var casters = new SimActor[CellData.PerSet];
            var missed = false;

            timeline.At(cast, () =>
            {
                missed = false;
                BossCast(Plain(45973));
                for (var order = 0; order < CellData.PerSet; order++)
                {
                    casters[order] = Helper(CellData.Tower(places[order]));
                    casters[order].BeginCast(tower);
                }
                for (var slot = 0; slot < 8; slot++)
                    if (CellData.IsOnTowers(slot, set))
                        // 被關住的人留在原地打籠子，出來後也不亂走，免得被音波掃到。
                        Move(slot, Spot(CellData.TowerSpot(places, slot / 2), 0.5f), (cast + 2, hit - 0.8), last);
                    else
                        Move(slot, Spot(CellData.At(CellData.WideGap(places), 4)), (cast + 2, hit - 0.8), T(M9SSchedule.SonicCast[set][0]) + 0.8);
            }, "籠中地獄讀條");

            timeline.At(hit, () => Scene.Run(Enumerable.Range(0, CellData.PerSet).Select(order => new AreaCheck("籠中地獄的塔", tower, CellData.Tower(places[order]))
            {
                MinPlayers = 1,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => casters[order].Execute(tower, result: result),
                Succeeded = result => Lock(set, order, Slots(result), result),
                Failed = result =>
                {
                    missed = true;
                    var owner = new[] { CellData.SlotOf(set, order) };
                    Report(MechanicError.Fixed("籠中地獄的塔", owner, Array.Empty<int>(), "塔沒有人踩").WithAttribution(owner), result);
                }
            }).ToArray()), "籠中地獄的塔判定");
            timeline.At(hit + 0.1, () =>
            {
                if (!missed)
                    return;
                // 紀錄中漏踩一座塔時全隊各受約 3.5 萬傷害並附加持續傷害，沒有人陣亡〔FF Logs〕。
                TowerExplosion(45975);
            }, "塔沒人踩的爆炸");

            for (var i = 0; i < CellData.PerSet; i++)
                AddCell(timeline, set, i, hit);
            timeline.At(hit + CellData.CellAppear, () => Poll(0.1, () => KeepInside(set, OwnCell ? ForcedOpen : last), "籠子邊界"), "開始檢查籠子邊界");
        }

        private void Lock(int set, int order, int[] inside, CheckResult result)
        {
            // 後遺症還在時再被關一次會直接陣亡〔狀態說明〕。
            var again = inside.Where(slot => Now < _afterEffectUntil[slot]).ToArray();
            if (again.Length > 0)
                Punish(MechanicError.Fixed("籠中地獄的塔", Array.Empty<int>(), again, "身上還有後遺症，不能再踩塔").WithAttribution(again), again, HitPenalty.Death, result);
            var fresh = inside.Except(again).ToArray();
            foreach (var slot in fresh)
            {
                _afterEffectUntil[slot] = Now + CellData.AfterEffect;
                Scene.Party[slot].SetStatus(AfterEffectStatus, (float)CellData.AfterEffect, 0, Boss);
            }
            // 每座塔只能一個人。多踩的人給傷害降低〔推論〕。
            if (fresh.Length > 1)
                Punish(MechanicError.Fixed("籠中地獄的塔", new[] { CellData.SlotOf(set, order) }, fresh, "一座塔只能一個人踩").WithAttribution(fresh), fresh, HitPenalty.DamageDown, result);
            var alive = fresh.Where(IsAlive).ToArray();
            var owner = CellData.SlotOf(set, order);
            _prisoner[set * CellData.PerSet + order] = alive.Contains(owner) ? owner : alive.Length > 0 ? alive[0] : -1;
        }

        private void AddCell(SimTimeline timeline, int set, int order, double hit)
        {
            var index = set * CellData.PerSet + order;
            var position = CellData.Tower(_towers[set][order]);
            var down = hit + CellData.DownAfterHit[set][order];
            var lash = Define(order == 0 ? 45977u : order == 1 ? 45978u : 45979u, ActionArea.Circle(CellData.TowerRadius));

            timeline.At(hit + CellData.CellAppear, () =>
            {
                var slot = _prisoner[index];
                if (slot < 0)
                    return;
                Teleport(Cells[index], position);
                Cells[index].TetherTo(Scene.Party[slot], ChainTether);
                Cells[index].SetStatus((ushort)(CellStatus + index), 0, 0, Boss);
                Scene.Party[slot].SetStatus((ushort)(LockedStatus + index), 0, 50, Boss); // 參數 50〔FF Logs〕
                // 只有被關的人打得動自己的籠子〔狀態說明〕。
                SetUntouchable(Cells[index], slot != Self);
            }, "籠子出現");
            timeline.At(hit + CellData.CellTargetable, () =>
            {
                var slot = _prisoner[index];
                if (slot < 0)
                    return;
                Cells[index].SetTargetable(true);
                if (!OwnCell || slot != Self)
                    return;
                FightAdd("自己的籠子", Cells[index], null, M9SCombat.CellHp(slot), Open, practiceOnly: true);
                Poll(0.5, () =>
                {
                    if (!Survived(Cells[index]))
                        return false;
                    if (IsAlive(slot))
                        return true;
                    // 被關的人陣亡，籠子跟著收掉〔自訂〕。
                    AbandonFight(Cells[index]);
                    Open();
                    return false;
                }, "籠子裡的人陣亡");
            }, "籠子可以選中");
            for (var at = hit + CellData.LashFirst; at < (OwnCell ? ForcedOpen : down); at += CellData.LashInterval)
                timeline.At(at, () =>
                {
                    var slot = _prisoner[index];
                    if (slot >= 0 && IsAlive(slot))
                        Cells[index].Execute(lash, hits: new[] { Scene.Party[slot] });
                }, "籠子的鞭打");
            timeline.At(down, () =>
            {
                if (!OwnCell || _prisoner[index] != Self)
                    Open();
            }, "籠子被打倒");
            if (OwnCell)
                timeline.At(ForcedOpen, () =>
                {
                    if (!Survived(Cells[index]))
                        return;
                    // 一直沒打倒的後果沒有資料，段落結束時放開〔自訂〕。
                    Report(MechanicError.Rule("籠中地獄", new[] { Self }, "沒有打倒自己的籠子").WithAttribution(new[] { Self }));
                    AbandonFight(Cells[index]);
                    Open();
                }, "放開沒打倒的籠子");

            void Open()
            {
                var slot = _prisoner[index];
                if (slot < 0)
                    return;
                _prisoner[index] = -1;
                SetUntouchable(Cells[index], false);
                Cells[index].CancelTether();
                Cells[index].SetTargetable(false);
                Cells[index].TakeDamage(uint.MaxValue);
                if (IsAlive(slot))
                    Scene.Party[slot].RemoveStatus((ushort)(LockedStatus + index), Boss);
                Scheduler.ScheduleAfter(0.5, () => FadeAway(Cells[index], () => Teleport(Cells[index], Scene.Parked)), "籠子淡出");
            }
        }

        private bool KeepInside(int set, double end)
        {
            for (var order = 0; order < CellData.PerSet; order++)
            {
                var slot = _prisoner[set * CellData.PerSet + order];
                if (slot < 0 || !IsAlive(slot) || Now < _nextLeaveHit[slot]
                    || Vector2.Distance(Scene.Party[slot].JudgementPosition, CellData.Tower(_towers[set][order])) <= CellData.TowerRadius)
                    continue;
                _nextLeaveHit[slot] = Now + LeaveInterval;
                Helper(Scene.Party[slot].Pos).Execute(Plain(45976), Scene.Party[slot], hits: new[] { Scene.Party[slot] });
                Punish(MechanicError.Rule("籠中地獄", new[] { slot }, "跑出自己的籠子").WithAttribution(new[] { slot }), new[] { slot }, HitPenalty.DamageDown);
            }
            return Now < end;
        }

        // ── 音波 ──
        private void AddSonic(SimTimeline timeline, int set, int round)
        {
            var places = _towers[set];
            var shared = _sharedFirst[set] == (round == 0);
            var cast = T(M9SSchedule.SonicCast[set][round]);
            var hit = cast + M9SSchedule.SonicDelay;
            timeline.At(cast, () => BossCast(Plain(shared ? 45981u : 45980u)), shared ? "聚集音波讀條" : "擴散音波讀條");
            timeline.At(cast + 0.5, () =>
            {
                for (var slot = 0; slot < 8; slot++)
                    if (!CellData.IsOnTowers(slot, set))
                        Move(slot, Spot(CellData.SonicSpot(places, slot, shared)), (cast + 1.8, cast + 4.3), hit + 0.1);
            }, "音波站位");
            timeline.At(hit, () =>
            {
                // 帶著後遺症的人不會被點，被點的是其他四個人〔BossMod〕。
                var free = AliveSlots.Where(slot => Now >= _afterEffectUntil[slot]).ToArray();
                if (free.Length == 0)
                    return;
                if (shared)
                    Scene.Run(SharedCone(free));
                else
                    Scene.Run(SpreadCones(free).ToArray());
            }, shared ? "聚集音波判定" : "擴散音波判定");
        }

        private AreaCheck SharedCone(int[] free)
        {
            // 紀錄中四個人分攤各約 14 萬；三個人還撐得住，再少就會陣亡〔推論〕。
            var minimum = Math.Min(3, free.Length);
            var check = SonicCone("聚集音波", 45983, CellData.WideCone, free.OrderBy(slot => slot).First());
            check.MinPlayers = free.Length < 3 ? 3 : minimum;
            check.Succeeded = result =>
            {
                var absent = result.Skipped ? Array.Empty<int>() : free.Where(IsAlive).Except(Slots(result)).ToArray();
                if (absent.Length > 0)
                    Report(MechanicError.Rule("聚集音波", absent, "沒有進分攤").WithAttribution(absent));
            };
            check.Failed = result => Punish(MechanicError.Fixed("聚集音波", Array.Empty<int>(), Slots(result), "分攤人數不足")
                .WithAttribution(free.Where(IsAlive).Except(Slots(result)).ToArray()), Slots(result), HitPenalty.Death, result);
            return check;
        }

        private IEnumerable<AreaCheck> SpreadCones(int[] free)
        {
            var tank = free.Where(slot => slot < 2).DefaultIfEmpty(-1).First();
            var healer = free.Where(slot => slot == 2 || slot == 3).DefaultIfEmpty(-1).First();
            var damage = free.Where(slot => slot > 3).ToArray();
            // 坦克的扇形是死刑，波及的人直接陣亡。
            if (tank >= 0)
                yield return Alone(SonicCone("擴散音波（坦克）", 47235, CellData.WideCone, tank), tank, HitPenalty.Death);
            if (healer >= 0)
                yield return Alone(SonicCone("擴散音波（補師）", 45982, CellData.NarrowCone, healer), healer, HitPenalty.DamageDown);
            if (damage.Length == 0)
                yield break;
            var target = damage[Random.Next(damage.Length)];
            var check = SonicCone("擴散音波（輸出）", 45982, CellData.NarrowCone, target);
            check.MinPlayers = 2;
            check.Failed = result => Punish(MechanicError.Fixed("擴散音波（輸出）", Array.Empty<int>(), Slots(result), "兩名輸出要一起分攤")
                .WithAttribution(damage.Except(Slots(result)).ToArray()), Slots(result), HitPenalty.Death, result);
            yield return check;
        }

        private AreaCheck Alone(AreaCheck check, int target, HitPenalty penalty)
        {
            check.MaxPlayers = 1;
            check.Failed = result =>
            {
                var others = Slots(result).Where(slot => slot != target).ToArray();
                Punish(MechanicError.Targeted(check.Name, new[] { target }, Slots(result), target)
                    .WithAttribution(others.Contains(Self) || target == Self ? new[] { Self } : Array.Empty<int>(), "可能是自身站錯空隙"), others, penalty, result);
            };
            return check;
        }

        private AreaCheck SonicCone(string name, uint id, float angle, int target)
        {
            var action = Define(id, ActionArea.Cone(CellData.ConeLength, angle));
            var caster = Helper(Center);
            return new AreaCheck(name, action, Center)
            {
                HeadingAtResolve = snapshot => (float)M9SArena.HeadingOf(snapshot.Get(target).Position),
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result => caster.Execute(action, Scene.Party[target], heading: result.Heading, result: result)
            };
        }
    }
}
