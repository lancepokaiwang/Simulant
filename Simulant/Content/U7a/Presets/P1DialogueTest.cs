using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服移植時新增的工具：依序播放副本控制器的臺詞，用來找出各階段首領臺詞的編號。
    // 原作者只記錄了 P5 的編號（34 到 50），其餘編號對應哪一句、在什麼時間點說，沒有資料。
    [PhaseSelectionOrder(1.99)]
    // 繁中服分支（2026-12-15，使用者要求）：工具，按住 Alt 打開選擇清單時才列出。
    [TestPreset]
    internal sealed class P1台词试听 : U7aPreset
    {
        public override string Name => "工具：臺詞試聽";
        public override string Author => "Claude";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "依序播放副本內建的臺詞與語音，每句之間間隔可調。聊天紀錄與 ACT 紀錄會顯示目前的編號。\n\n" +
            "用途：找出絕命戰士（P1）各句臺詞的編號。聽到 P1 的臺詞時，把編號和它在實戰中出現的時機告訴 Claude，就能加進各機制。\n\n" +
            "已知 34 到 50 是 P5 的臺詞。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new IntegerOption(nameof(First), "起始編號", 0, 200, 0),
            new IntegerOption(nameof(Count), "播放幾句", 34, 100, 1),
            new IntegerOption(nameof(Interval), "每句間隔（秒）", 6, 30, 2)
        };

        [SimOption] public int First { get; set; }
        [SimOption] public int Count { get; set; } = 34;
        [SimOption] public int Interval { get; set; } = 6;
        protected override double OpeningLeadIn => 2;

        public P1台词试听() : base(8, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Scene.PrepareFatebreaker(ready);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline();
            for (var i = 0; i < Count; i++)
            {
                var index = (uint)(First + i);
                timeline.At(i * Interval, () =>
                {
                    var message = $"臺詞編號 {index}";
                    _host.LogSim(message);
                    GameChat.SendEcho(message);
                    Scene.ShowDialogue(Self, index, 9707);
                }, "播放臺詞");
            }
            return timeline.At(Count * Interval, Complete, "臺詞試聽結束");
        }
    }
}
