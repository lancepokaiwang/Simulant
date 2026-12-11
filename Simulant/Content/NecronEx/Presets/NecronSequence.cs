using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Content.NecronEx.Presets
{
    /// <summary>
    /// 把數個單獨的預設依實戰時間串成一段連續的流程（繁中服分支新增）。
    /// 各段共用首領、輔助施法者與觸手；各段自己的開場前置動作不執行，仇恨與普攻由這裡統一安排。
    /// </summary>
    internal abstract class NecronSequence : NecronPreset
    {
        private readonly List<(double At, NecronPreset Part)> _parts = new List<(double, NecronPreset)>();
        private const int HandCount = 8;

        // 各段最多用到八個輔助施法者與八隻觸手。
        protected NecronSequence() : base(8)
        {
        }

        protected override double OpeningLeadIn => 4;

        /// <summary>流程開始的時間（以開怪為零點）。從中途開始的流程用它把實戰時間換算成自己的時間軸。</summary>
        protected virtual double StartsAt => 0;
        /// <summary>
        /// 略過一段實戰時間：SkipFrom（以開怪為零點）之後的所有段落與普攻都提早 SkipSeconds 秒。
        /// 用於模擬器無法重現的個人場地階段。預設不略過。
        /// </summary>
        protected virtual double SkipFrom => double.MaxValue;
        protected virtual double SkipSeconds => 0;

        /// <summary>把實戰時間（以開怪為零點）換算成這個流程時間軸上的時間。</summary>
        protected double Map(double at) => (at >= SkipFrom ? at - SkipSeconds : at) - StartsAt;

        /// <summary>首領普攻的時間（以開怪為零點）。</summary>
        protected abstract double[] AutoAttacks { get; }
        /// <summary>流程結束的時間（以開怪為零點）。</summary>
        protected abstract double EndsAt { get; }
        /// <summary>用 Add 依序加入各段。每輪開始時呼叫一次。</summary>
        protected abstract void BuildSequence();

        /// <summary>加入一段：at 為該段零點的實戰時間（以開怪為零點）。加入時就會決定該段的隨機結果。</summary>
        internal T Add<T>(double at, T part) where T : NecronPreset
        {
            part.Embed(this);
            _parts.Add((Map(at), part));
            return part;
        }

        protected sealed override void PrepareExercise()
        {
            _parts.Clear();
            BuildSequence();
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(new Vector2(100, 100), 3);

        protected override void PrepareAdditionalActors(Action ready)
        {
            HandPool = new SimActor[HandCount];
            SpawnHands(HandPool, () => Next(0));

            // 依序讓各段取得自己要用的實體，全部就緒後才開始。
            void Next(int index)
            {
                if (index == _parts.Count)
                    ready();
                else
                    _parts[index].Part.EmbedActors(this, () => Next(index + 1));
            }
        }

        protected override void SchedulePrelude()
            => BeforeOpening(-1, SetOpeningEnmity, "開場仇恨");

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            foreach (var time in AutoAttacks)
                if (time >= StartsAt && time < EndsAt)
                    timeline.At(Map(time), AttackTopEnmity, "首領普攻");
            foreach (var (at, part) in _parts)
                part.EmbedInto(timeline, this, at);
            AddExtras(timeline);
            timeline.At(Map(EndsAt), Complete, Name + "結束");
            return timeline;
        }

        /// <summary>加入不屬於任何一段的節點。</summary>
        protected virtual void AddExtras(SimTimeline timeline)
        {
        }

        protected override void OnStop()
        {
            foreach (var (_, part) in _parts)
                part.EmbedStop();
            base.OnStop();
        }
    }
}
