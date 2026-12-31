using Simulant.Content.HeavyweightShared;
using Simulant.Content.M11S.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Utils;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.M11S.Presets
{
    /// <summary>最後的狂暴要怎麼結束。</summary>
    public enum M11SEnding { Kill, Wipe }

    /// <summary>繁中服分支：三座碎心踢與狂暴。</summary>
    [PhaseSelectionOrder(10)]
    internal sealed class M11SHeartbreak : M11SPreset
    {
        internal override M11SSection Section => M11SSection.Heartbreak;
        public override string Name => "10 碎心踢與狂暴";
        public override string Description => "場中央依序出現三座塔，每座連續踢 5、6、7 下，每一下都要有人踩。\n\n" +
            "・第一座：MT 開無敵單吃 5 下。\n" +
            "・第二座：兩位坦克先一起吃第 1 下，接著 ST 開無敵單吃後 5 下。\n" +
            "・第三座：兩位坦克一起分攤 7 下，減傷全開。\n" +
            "有坦克陣亡時就改成全隊分攤。單獨一名坦克沒有開無敵、或非坦克人數不足 5 人會陣亡（人數的界線是推論）。\n" +
            "踢完馬上開始狂暴讀條。\n\n" + SourceNote;
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)), DamageOption(), IncomingOption(),
            new ComboBoxOption<M11SEnding>(nameof(Ending), "狂暴怎麼結束（沒有勾依輸出扣血時）", M11SEnding.Kill, new Map<M11SEnding>
            {
                [M11SEnding.Kill] = "狂暴讀條中擊倒首領", [M11SEnding.Wipe] = "狂暴讀完，全滅"
            })
        };
        [SimOption] public M11SEnding Ending { get; set; }

        private const float KickRadius = 4;

        protected override void Build(SimTimeline timeline)
        {
            for (var i = 0; i < 3; i++)
                AddKick(timeline, i);
            // 碎心踢前的動作（46172）之後轉向正北，一直到戰鬥結束都不跟坦克轉〔FF Logs〕三場相符。
            timeline.At(T(589.5) + 0.3, () =>
            {
                Boss.FollowTopEnmity = EnmityFollowMode.Disabled;
                FaceNorth();
            }, "首領面向正北");
            timeline.At(T(M11SSchedule.Enrage), () => BossCast(46178), "狂暴讀條");
            if (!DamageActive && Ending == M11SEnding.Kill)
                timeline.At(T(661), () =>
                {
                    if (Finished)
                        return;
                    _host.LogSim("霸王在狂暴讀條中被擊倒。");
                    DefeatBoss();
                    Victory();
                }, "擊倒首領");
            else
                timeline.At(T(M11SSchedule.EnrageHit), () =>
                {
                    if (Finished)
                        return;
                    Raidwide(46179);
                    Kill(AliveSlots.ToArray(), "碎心踢（狂暴）");
                }, "狂暴");
        }

        private static Vector2 Aside(int slot) => Scene.Center + WeaponData.Direction(Math.PI + (slot - 3.5) * 0.62) * 9;

        private void AddKick(SimTimeline timeline, int tower)
        {
            double cast = T(M11SSchedule.KickCast[tower]), first = T(M11SSchedule.KickFirst[tower]);
            var count = M11SSchedule.KickCount[tower];
            var last = first + (count - 1) * M11SSchedule.KickInterval;
            EventObject marker = null;
            var filled = false;
            // 該單吃或兩人一起分攤的坦克陣亡時，剩下的人全部進塔分攤〔推論〕。
            bool TankMissing() => !IsAlive(0) || tower > 0 && !IsAlive(1);
            void Fill()
            {
                if (filled || Finished)
                    return;
                filled = true;
                foreach (var slot in AliveSlots.ToArray())
                    Move(slot, Spot(Scene.Center + WeaponData.Direction(slot * Math.PI / 4) * 2, 0.4f), (Now + 1, Now + 1.5), last + 0.2, urgent: true);
            }
            timeline.At(cast, () =>
            {
                BossCast(46173);
                if (!Finished)
                    marker = SpawnTower();
                for (var slot = 0; slot < 8; slot++)
                    Move(slot, // 第三座由兩位坦克分攤〔攻略〕MMW。
                        Spot(slot == 0 || slot == 1 && tower > 0 ? Scene.Center + WeaponData.Direction(slot * Math.PI / 4) * 2 : Aside(slot), 0.4f),
                        (cast + 2, first - 1.5), tower == 1 && slot < 2 ? first + 0.1 : last + 0.2);
                if (TankMissing())
                    Fill();
            }, $"第 {tower + 1} 座碎心踢");
            // 無敵持續 10 秒，在需要單吃的第一下之前開。
            var solo = tower == 0 ? 0 : tower == 1 ? 1 : -1;
            if (solo >= 0)
                timeline.At(tower == 0 ? first - 0.8 : first + 1, () =>
                {
                    if (IsAlive(solo) && IsSimulated(solo) && !Scene.Party[solo].UseInvulnerability())
                        _host.LogWarning($"{Roles[solo]} 沒有開出無敵。");
                }, $"{(solo == 0 ? "MT" : "ST")} 開無敵");
            if (tower == 1)
                timeline.At(first + 0.15, () =>
                {
                    if (filled)
                        return;
                    Move(0, Spot(Aside(0), 0.4f), (first + 1, first + 1.6), last + 0.2, urgent: true);
                    Move(1, Spot(Scene.Center, 0.4f), (first + 0.5, first + 1), last + 0.2, urgent: true);
                }, "MT 離開，ST 單吃");
            for (var i = 0; i < count; i++)
            {
                var order = i;
                timeline.At(first + i * M11SSchedule.KickInterval, () => Kick(solo), $"第 {tower + 1} 座第 {i + 1} 下");
                timeline.At(first + i * M11SSchedule.KickInterval + 0.2, () =>
                {
                    // 第二座的第一下過後 MT 本來就會離開，只看單吃的坦克。
                    if (order < count - 1 && (solo >= 0 ? !IsAlive(solo) : TankMissing()))
                        Fill();
                }, $"第 {tower + 1} 座第 {i + 1} 下後補位");
            }
            timeline.At(last + 0.3, () =>
            {
                if (marker != null)
                    Scene.RemoveEObj(marker, 7, 1.5, "碎心踢的塔消失");
            }, $"第 {tower + 1} 座結束");
            timeline.At(last + 1.96, () => Gesture(Boss, 46175), $"第 {tower + 1} 座後首領收腳");
        }

        private EventObject SpawnTower()
        {
            try
            {
                return SpawnGroundObject(0x1EBF23, Scene.Center);
            }
            catch (Exception error) when (error is InvalidOperationException || error is ArgumentException)
            {
                _host.LogWarning($"碎心踢的塔生成失敗（{error.Message}），判定仍然有效。");
                return null;
            }
        }

        private void Kick(int solo)
        {
            if (Finished)
                return;
            var hit = Burst(46174, Scene.Center, KickRadius);
            if (hit.Length == 0)
            {
                PunishAll("碎心踢", 46177, solo >= 0 ? new[] { solo } : AliveSlots.ToArray(), "沒有人踩塔");
                return;
            }
            var tanks = hit.Where(slot => slot < 2).ToArray();
            var others = hit.Where(slot => slot > 1).ToArray();
            if (hit.Length >= 5)
                return;
            // 分攤人數不足：非坦克陣亡；坦克只有自己、沒有開無敵也陣亡〔推論〕。
            PunishStruck("碎心踢", others, HitPenalty.Death, "分攤人數不足");
            if (tanks.Length == 1 && !Invulnerable(tanks[0]))
                PunishStruck("碎心踢", tanks, HitPenalty.Death, "一名坦克單吃，沒有開無敵");
        }
    }
}
