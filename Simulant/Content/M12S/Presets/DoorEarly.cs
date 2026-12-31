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
    /// <summary>繁中服分支：細胞附身・早期（一運）。</summary>
    [PhaseSelectionOrder(2)]
    internal sealed class DoorEarly : DoorPreset
    {
        internal override DoorSection Section => DoorSection.Early;
        public override string Name => "門神 2 細胞附身・早期";
        public override string Description => "每個人身上長出一根觸手（前、後、左、右），最後會朝那個方向噴出扇形，方向跟著角色的面向轉。\n\n" +
            "・四輪腳下圈：全隊疊在一起，從北邊偏西開始往東走，每出現一圈就往下一點移動（照擊殺紀錄；MMW 從北邊往西走，方向相反）。\n" +
            "・蛇頭往西就是西邊安全，往東就是東邊安全；去安全的那半場。\n" +
            "・坦補或輸出其中一整組身上是分散，由北到南依 MT、ST、H1、H2（或 D1、D2、D3、D4）散開；另一組四人在北邊並排分攤。\n" +
            "・站好後轉面向，讓觸手的扇形朝場外沒有人的地方。\n" +
            "・五塊肉爆炸前，六個人留在原本的半場進安全區分攤；兩位坦克去另一半場的安全區疊在一起，各開無敵。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            Branch(nameof(MyTentacle), "我的觸手方向", "前", "右", "後", "左"),
            Branch(nameof(MyBurst), "我這一組", "分散", "分攤"),
            Branch(nameof(FeralSafe), "極餓伸展的安全側", "西邊", "東邊"),
            Branch(nameof(Flesh), "肉塊的安全區", "西北與東", "西與東北")
        };

        [SimOption] public int MyTentacle { get; set; }
        [SimOption] public int MyBurst { get; set; }
        [SimOption] public int FeralSafe { get; set; }
        [SimOption] public int Flesh { get; set; }

        protected override void PrepareExercise()
        {
            base.PrepareExercise();
            FixOwn(MyTentacle, Rolled.Tentacle, Self);
            Rolled.EarlySpreadSupport = FixMine(MyBurst, Rolled.EarlySpreadSupport);
            Rolled.EarlyWestSafe = Fix(FeralSafe, Rolled.EarlyWestSafe);
            Rolled.EarlyFlesh = Fix(Flesh, Rolled.EarlyFlesh);
        }

        private bool Spreads(int slot) => DoorData.IsSupport(slot) == Rolled.EarlySpreadSupport;

        private int StackTarget => (Rolled.EarlySpreadSupport ? 4 : 0) + Rolled.EarlyStack;

        private int _share;

        protected override void Build(SimTimeline timeline)
        {
            var west = Rolled.EarlyWestSafe;
            double burst = T(DoorSchedule.EarlyBurst), buster = T(DoorSchedule.SplitBuster), feral = T(DoorSchedule.FeralHit);
            timeline.At(T(DoorSchedule.EarlyCast), () => BossCast(48829), "細胞附身・早期讀條");
            timeline.At(T(DoorSchedule.EarlyStatus), GiveStatuses, "附加觸手");
            AddPuddleRounds(timeline, DoorSchedule.EarlyPuddles, () => DoorData.EarlyPath);
            AddFeral(timeline, T(DoorSchedule.FeralCast), feral, west, hit => PunishStruck("極餓伸展", hit));

            // 第三圈落地後才出發，否則會踩回去。
            timeline.At(T(DoorSchedule.EarlyPuddles[2]) + DoorSchedule.PuddleCast + 0.1, () => MoveAll(slot => Spot(DoorData.EarlySpot(west, Spreads(slot), slot % 4), 0.1f),
                (feral - 2.5, feral - 0.8), burst + 0.05, urgent: true), "分散與分攤站位");
            // 扇形跟著面向轉，移動停下來之後再轉一次。
            foreach (var before in new[] { 1.1, 0.5 })
                timeline.At(burst - before, () =>
                {
                    foreach (var slot in AliveSlots)
                        FaceMember(slot, DoorData.EarlyWave(west, Spreads(slot), slot % 4) - DoorData.TentacleOffset(Rolled.Tentacle[slot]), before + 0.2);
                }, "轉向讓扇形朝場外");
            timeline.At(burst, ResolveBurst, "分散、分攤與觸手判定");

            AddFlesh(timeline, T(DoorSchedule.EarlyFlesh), () => DoorData.EarlyFlesh[Rolled.EarlyFlesh]);
            // 兩位坦克先往另一半場走，看到肉塊再進安全區。
            timeline.At(burst + 0.1, () =>
            {
                foreach (var tank in new[] { 0, 1 })
                    Move(tank, Spot(new Vector2(west ? 109 : 91, 93), 0.4f), (burst + 1, burst + 3), burst + 3.5, urgent: true);
            }, "坦克去另一半場");
            timeline.At(T(DoorSchedule.EarlyFlesh) - DoorSchedule.FleshLead + 0.4, () => MoveAll(slot => Spot(DoorData.EarlySafe(Rolled.EarlyFlesh, slot < 2 ? !west : west), 0.15f),
                (buster - 5, buster - 1.4), buster + 0.1, urgent: true), "進安全區");
            timeline.At(T(93), () =>
            {
                if (Finished)
                    return;
                foreach (var tank in new[] { 0, 1 }.Where(IsAlive))
                    Icon(tank, 344);
                var others = AliveSlots.Where(slot => slot > 1).ToArray();
                _share = others.Length == 0 ? -1 : others[Random.Next(others.Length)];
                if (_share >= 0)
                    Icon(_share, 161);
            }, "死刑與分攤點名");
            timeline.At(buster - 1.2, () =>
            {
                foreach (var tank in new[] { 0, 1 })
                    if (IsAlive(tank) && IsSimulated(tank) && !Scene.Party[tank].UseInvulnerability())
                        _host.LogWarning($"{Roles[tank]} 沒有開出無敵。");
            }, "雙坦開無敵");
            timeline.At(buster, ResolveBuster, "臟腑爆裂與細胞轟炸判定");
        }

        private void GiveStatuses()
        {
            if (Finished)
                return;
            foreach (var slot in AliveSlots.ToArray())
            {
                var actor = Scene.Party[slot];
                actor.SetStatus(4976, 17, 0, Boss);
                actor.SetStatus(3558, 17, (ushort)(1036 + Rolled.Tentacle[slot]), Boss);
                if (Spreads(slot))
                    actor.SetStatus(4761, 17, 0, Boss);
            }
            if (IsAlive(StackTarget))
                Scene.Party[StackTarget].SetStatus(4762, 17, 0, Boss);
        }

        private void ResolveBurst()
        {
            if (Finished)
                return;
            // 實戰裡同時中扇形和分散的人，先中分散的陣亡、先中扇形的活著，各一次〔FF Logs〕；這裡固定先算扇形。
            var waves = new List<int>();
            foreach (var slot in AliveSlots.ToArray())
            {
                var actor = Scene.Party[slot];
                Vector2 origin = actor.JudgementPosition;
                // 0.6 公尺內的人不算，免得站在同一點分攤的人因為誤差互相打到〔自訂〕。
                waves.AddRange(Fan(46255, origin, actor.JudgementHeading + DoorData.TentacleOffset(Rolled.Tentacle[slot]), DoorData.WaveLength, DoorData.WaveDegrees, except: slot, ignoreWithin: 0.6f));
            }
            // 處罰排在分攤之後：重複失誤而陣亡的人這一刻仍然算一份分攤。
            Blame(waves);
            SpreadAndStack("引爆細胞", 46250, 46254, AliveSlots.Where(Spreads).ToArray(), StackTarget,
                // 四人分攤；有人已經陣亡時照剩下的人數〔自訂〕。
                Math.Max(1, AliveSlots.Count(slot => !Spreads(slot))));
            PunishStruck("指向性衝擊波", waves, HitPenalty.DamageDown, "被別人的觸手扇形打到");
        }

        private void ResolveBuster()
        {
            if (Finished)
                return;
            var hits = new[] { 0, 1 }.Where(IsAlive).Select(tank => BurstOn(46294, tank, DoorData.SpreadRadius)).SelectMany(hit => hit).ToArray();
            PunishStruck("臟腑爆裂", hits.Where(slot => slot > 1), HitPenalty.Death, "坦克以外的人吃到死刑");
            // 兩位坦克疊在一起會各吃兩發，要靠無敵〔攻略〕。
            PunishStruck("臟腑爆裂", hits.Where(slot => slot < 2).GroupBy(slot => slot).Where(group => group.Count() > 1 && !Invulnerable(group.Key)).Select(group => group.Key),
                HitPenalty.Death, "吃到兩發死刑，沒有開無敵");
            if (_share < 0 || !IsAlive(_share))
                return;
            // 六人分攤的傷害約是血量的 92%，少一人時約 111%，有減傷才撐得住；少兩人以上當作陣亡〔推論，由 FF Logs 換算〕。
            RequireShare("細胞轟炸", BurstOn(47545, _share, DoorData.SpreadRadius), 5);
        }
    }
}
