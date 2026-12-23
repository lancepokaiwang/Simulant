using Simulant.Content.NecronEx.Data;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Concurrent;

namespace Simulant.Content.NecronEx.Presets
{
    // 依輸出扣血（繁中服分支新增）。規則與數值見 Data/DamageShare.cs。
    internal abstract partial class NecronPreset
    {
        /// <summary>這個預設是否依輸出扣血。由流程最上層的預設決定。</summary>
        protected virtual bool DamageEnabled => false;
        /// <summary>目前的流程是否依輸出扣血。</summary>
        protected bool DamageActive => Root.DamageEnabled;

        // 查詢發生在玩家技能的執行緒，登記與移除發生在副本的執行緒。
        private readonly ConcurrentDictionary<uint, Action<uint>> _damageTargets = new ConcurrentDictionary<uint, Action<uint>>();

        /// <summary>開始接收練習者的傷害：傷害數值改用記錄檔的平均，結算時交給登記的目標處理。</summary>
        private void EnableDamage()
        {
            if (Embedded || (!DamageEnabled && !(this is FullFight fight && fight.Gap == PersonalArenaGap.Personal)))
                return;

            if (IsDemo)
            {
                // 示範模式：替身不會攻擊，練習者那個位置的份也由自動扣血補上；本人的攻擊不計算。
                _damageTargets.Clear();
                _host.LogSim("依輸出扣血：開啟（示範模式，八個位置的輸出都自動扣血）。");
                return;
            }

            var job = (uint)Arena.Party[Self].Entity.Job;
            var slot = Self;
            _damageTargets.Clear();
            _host.LogSim(FormattableString.Invariant($"依輸出扣血：開啟。練習者職業編號 {job}，") +
                (DamageLogData.ActionDamage.ContainsKey(job) ? "使用記錄檔裡這個職業每個技能的平均傷害。" : "記錄檔沒有這個職業，每一下都用這個位置的平均傷害。"));
            Arena.EntityManager.PlayerDamageResolver = (source, action, target) =>
                _damageTargets.ContainsKey(target.Id) ? DamageShare.DamageFor(job, slot, action) : (uint?)null;
            Arena.EntityManager.PlayerDamageApplied = (source, action, target, amount) =>
            {
                if (_damageTargets.TryGetValue(target.Id, out var handler))
                    handler(amount);
            };
        }

        /// <summary>登記一個會被練習者打的目標；onPlayerDamage 在每次命中結算時收到傷害數值。</summary>
        protected void RegisterDamageTarget(SimActor actor, Action<uint> onPlayerDamage) => Root._damageTargets[actor.Id] = onPlayerDamage;

        protected void UnregisterDamageTarget(SimActor actor) => Root._damageTargets.TryRemove(actor.Id, out _);

        /// <summary>「依輸出扣血」的選項，各預設共用同一段說明。</summary>
        protected static CheckBoxOption DamageOption(string name)
            => new CheckBoxOption(name, "依輸出扣血（要自己打出該位置的傷害）", false,
                "勾選時，其他七個位置照記錄檔那一場的輸出自動扣血，你要用自己的攻擊打掉你那個位置的份；" +
                "你的每一下傷害用記錄檔裡同職業同技能的平均（記錄檔沒有你的職業時用該位置的平均）。不勾選時不計算血量。");
    }
}
