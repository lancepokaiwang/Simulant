using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    // 極 永恆黑暗殲滅戰的「中子環＋小怪階段」（繁中服分支新增）。尚未在遊戲內實測。
    // 數值、來源與站位在 Data/NeutronData.cs。
    [PhaseSelectionOrder(17)]
    internal sealed class NeutronPhase : NecronPreset
    {
        public override string Name => "17 中子環＋小怪階段";
        public override string Author => "Claude（依 ACT 記錄檔與 xivstrat 攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 10);
        public override string Description => "小怪出現的時間、位置與技能取自實戰的 ACT 記錄檔（打完的那一場）。\n\n" +
            "首領讀中子環（全體傷害，被大十字破壞的場地在這時恢復），接著分三波出現觸手小怪，每一隻出現的位置會先有一個小圈：\n" +
            "・招死之手（小觸手）每隔約 10 秒朝牠的仇恨第一位放一條直線，可以躲。每次瞄準的人是從活著的隊員裡隨機抽的" +
            "（記錄檔中坦克、治療、DPS 都有被瞄準過）。\n" +
            "・邀死之手（大觸手）會對牠的仇恨第一位放帶死刑標記的直線，其他人不要站在線上；所以實戰由坦克去接大觸手。\n\n" +
            "實戰這是輸出檢測：計量槽滿之前要打完所有小怪。\n" +
            "・不勾「依輸出扣血」：小怪打不死，照記錄檔那一場的時間消失，只能練躲技能。\n" +
            "・勾選「依輸出扣血」：小怪有血量。隊友照記錄檔的輸出把每隻小怪打到只剩你那個位置該打的份（記錄檔中該位置對十隻小怪的直接傷害比例），" +
            "剩下的要你自己打；你打在哪一隻都算，多打的會算到其他小怪身上。計量槽全滿的時間（中子環讀條後約 69 秒，由記錄檔的累積速度推算）" +
            "還有小怪活著就全滅。計量槽本身沒有顯示，結束時在聊天視窗顯示用時與換算的計量槽數值。\n\n" +
            "小怪全部倒下之前首領不能選中（同記錄檔）。\n" +
            "洞的位置隨機：總共 12 個洞、分三組，每場用其中 10 個（三波各 3、4、3 個；第二波固定是同一組的四個洞），同一場不會重複出洞。" +
            "大觸手每場兩隻，隨機落在三波中的兩波、該波隨機一個洞，同一波不會有兩隻（使用者說明）。" +
            "這一場的第一隻大觸手一開始瞄準 ST、第二隻瞄準 MT。\n\n" +
            "隊友會把目標切到小怪身上（面向牠、做出攻擊動作）；依輸出扣血時，隊友的傷害是照記錄檔另外扣的，可以從小怪的血條看到。\n\n" +
            "仇恨：每隻小怪有自己的仇恨表。" +
            "你是坦克時可以用挑釁把小怪拉到自己身上，被你挑釁的小觸手之後會一直瞄準你。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            DamageOption(nameof(Damage))
        };

        [SimOption(IsOptional = true)] public bool Damage { get; set; }
        protected override bool DamageEnabled => Damage;

        private const int BusterHelper = 7;
        private const double PollSeconds = 0.2;
        private readonly List<NeutronLine> _lines = new List<NeutronLine>();
        /// <summary>讀條中的小圈，隊友走位時和直線一起避開（繁中服分支，2026-12-22）。</summary>
        private readonly List<NeutronCircle> _circles = new List<NeutronCircle>();
        private readonly Vector2?[] _target = new Vector2?[8];
        private readonly Dictionary<int, SimActor> _adds = new Dictionary<int, SimActor>();
        /// <summary>每隻小觸手上一次由這裡指定的仇恨第一位；被挑釁走之後記為 -1，不再重抽。</summary>
        private readonly Dictionary<int, int> _assignedTop = new Dictionary<int, int>();

        // ── 依輸出扣血 ──
        /// <summary>隊友（與練習者位置的寵物、持續傷害）已經對各隻小怪打掉的血量。</summary>
        private readonly Dictionary<int, double> _scripted = new Dictionary<int, double>();
        /// <summary>還沒用掉的傷害：練習者打超過的部分，以及小怪提早倒下時隊友原本要打在牠身上的部分。會分給隊友已經打完、還活著的小怪。</summary>
        private double _credit;
        /// <summary>各隻小怪目前的血量（依輸出扣血時）。</summary>
        private readonly Dictionary<int, double> _hp = new Dictionary<int, double>();
        /// <summary>隊友目前一起攻擊的小怪。</summary>
        private SimActor _focus;
        private double _playerDealt;
        private int _spawned;
        private int _killed;
        private bool _finished;

        protected override double OpeningLeadIn => 3;

        public NeutronPhase() : base(8)
        {
        }

        /// <summary>這一輪的小怪配置（哪些洞、哪個洞是大手），每輪開始時抽一次。</summary>
        private NeutronAdd[][] _waves = NeutronData.Waves;

        protected override void PrepareExercise()
        {
            _waves = NeutronData.Layout(Random);
            _lines.Clear();
            _circles.Clear();
            _adds.Clear();
            _assignedTop.Clear();
            _scripted.Clear();
            _hp.Clear();
            _focus = null;
            _credit = 0;
            _playerDealt = 0;
            _spawned = 0;
            _killed = 0;
            _finished = false;
            Array.Clear(_target, 0, _target.Length);
        }

        protected override SimPosition InitialPartyPosition(int slot) => Spot(NeutronData.Anchors[slot], NeutronData.AnchorRadius);

        protected override void SchedulePrelude()
        {
            ScheduleAtOrNow(-3, SetOpeningEnmity, "開場仇恨");
            ScheduleAtOrNow(-2, AttackTopEnmity, "首領普攻");
        }

        private static int Key(int wave, int index) => wave * 10 + index;

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () =>
                {
                    _host.LogSim("小怪階段的配置：" + string.Join("；", _waves.Select((adds, wave) => $"第 {wave + 1} 波 " +
                        string.Join(" ", adds.Select(add => FormattableString.Invariant($"{(add.Big ? "大" : "小")}<{add.Position.X:0}, {add.Position.Y:0}>"))))));
                    CastBoss(ActionId.中子環, NeutronData.CastShown);
                    MoveAll(slot => Spot(NeutronData.Anchors[slot], NeutronData.AnchorRadius), 4, 6, urgent: true);
                }, "中子環讀條")
                .At(NeutronData.CastEffectAt, () => Boss.ExecuteActionEffect(ActionId.中子環, Boss, null, null, 1, 0.6f), "中子環讀條結算")
                .At(NeutronData.ArenaRestoresAt, RestoreArena, "場地恢復")
                .At(NeutronData.RaidwideAt, () => Raidwide(ActionId.中子環_全體), "中子環全體傷害");
            // 依輸出扣血時，小怪活到被打倒為止，時限是計量槽全滿；否則照記錄檔的時間結束。
            var damage = DamageActive;
            var lastsUntil = damage ? NeutronData.GaugeFullAt : NeutronData.EndsAt;
            // 小怪全部倒下之前首領不能選中。依輸出扣血時在最後一隻倒下的時候恢復，否則照記錄檔的時間。
            timeline.At(NeutronData.BossUntargetableAt, () => Boss.SetTargetable(false), "首領變成不能選中");
            if (damage)
                timeline.At(NeutronData.GaugeFullAt, GaugeFull, "計量槽全滿");
            else
                timeline
                    .At(NeutronData.BossTargetableAt, () => Boss.SetTargetable(true), "首領恢復成可以選中")
                    .At(NeutronData.EndsAt + 0.5, Complete, "小怪階段結束");

            for (var w = 0; w < _waves.Length; w++)
            {
                var wave = w;
                var adds = _waves[wave];
                var start = NeutronData.WaveAt[wave];
                timeline
                    .At(start - 0.25, () => SpawnWave(wave), $"第 {wave + 1} 波小怪出現")
                    .At(start, () =>
                    {
                        for (var i = 0; i < adds.Length; i++)
                        {
                            CastGround(i, ActionId.死之恐懼_小怪, adds[i].Position, NeutronData.CircleCastShown);
                            _circles.Add(new NeutronCircle { Center = adds[i].Position, At = start + NeutronData.CircleDelay });
                        }
                    }, $"第 {wave + 1} 波小圈讀條")
                    .At(start + NeutronData.CircleDelay, () => Run(adds.Select((add, i) => (SimCheck)Avoid($"第 {wave + 1} 波的小圈",
                        ActionId.死之恐懼_小怪, add.Position, i, ActionArea.Circle(NeutronData.CircleRadius),
                        severity: MechanicFailureSeverity.Warning))), $"第 {wave + 1} 波小圈結算");

                for (var i = 0; i < adds.Length; i++)
                {
                    var index = i;
                    var add = adds[index];
                    var dies = damage ? lastsUntil : Math.Min(start + add.DiesAfter, NeutronData.EndsAt - 0.3);
                    if (!damage)
                        timeline.At(dies, () => RemoveAdd(wave, index), "小怪倒下");
                    if (add.Big)
                    {
                        // 記錄檔中大觸手都在第二次讀條前倒下，之後會不會再放沒有資料，這裡只放一次。
                        var cast = start + NeutronData.BigCast;
                        if (cast < dies)
                            timeline.At(cast, () => CastLine(wave, index, dies), "邀死之手讀條死刑");
                        continue;
                    }

                    for (var cast = start + NeutronData.SmallFirstCast; cast < dies && cast < lastsUntil - 3.5; cast += NeutronData.SmallCastInterval)
                    {
                        var at = cast;
                        timeline.At(at, () => CastLine(wave, index, dies), "招死之手讀條直線");
                    }
                }
            }

            for (var time = 6.2; time < lastsUntil; time += PollSeconds)
            {
                timeline.At(time, Direct, "小怪階段走位");
                if (damage && time > NeutronData.WaveAt[0])
                    timeline.At(time, DrainAdds, "隊友對小怪的傷害");
            }
            return timeline;
        }

        private void SpawnWave(int wave)
        {
            var adds = _waves[wave];
            for (var i = 0; i < adds.Length; i++)
            {
                var index = i;
                var add = adds[index];
                // 小怪可以選中、會出現在敵人列表。不依輸出扣血時打不掉牠的血。
                Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = add.Big ? Scene.BigAddBaseId : Scene.SmallAddBaseId,
                    BNpcNameId = add.Big ? Scene.BigAddNameId : Scene.HandNameId,
                    MaxHp = Scene.AddMaxHp,
                    Pos = new Vector3(add.Position, 0),
                    Heading = 0,
                    Level = 100,
                    Targetable = true,
                    EnemyListVisibility = true
                }, actor =>
                {
                    _adds[Key(wave, index)] = actor;
                    _assignedTop[Key(wave, index)] = NeutronData.InitialTopEnmity(wave, index, adds[index]);
                    if (DamageActive)
                    {
                        _spawned++;
                        _scripted[Key(wave, index)] = 0;
                        _hp[Key(wave, index)] = DamageLogData.AddMaxHp;
                        RegisterDamageTarget(actor, amount => PlayerHit(wave, index, amount));
                    }
                    // 每隻小怪有自己的仇恨表；不改變隊友共同攻擊的目標。
                    Arena.EntityManager.SetPartyEnmity(actor, false, NeutronData.InitialEnmity(wave, index, adds[index]));
                });
            }
        }

        private SimActor Add(int wave, int index)
            => _adds.TryGetValue(Key(wave, index), out var actor) && actor != null && actor.IsActive ? actor : null;

        private void RemoveAdd(int wave, int index)
        {
            var actor = Add(wave, index);
            _adds.Remove(Key(wave, index));
            if (actor == null)
                return;
            UnregisterDamageTarget(actor);
            Arena.EntityManager.Delete(actor);
        }

        // ── 依輸出扣血 ──

        /// <summary>隊友要對一隻小怪打掉的血量：全部血量扣掉練習者那個位置該打的份。</summary>
        private double ScriptedShare => DamageLogData.AddMaxHp * (IsDemo ? 1 : 1 - DamageShare.AddPlayerShare(Self));

        /// <summary>
        /// 扣一隻小怪的血，傳回沒有用掉的部分。血量歸零時小怪倒下，隊友原本還要打在牠身上的部分留給其他小怪。
        /// 血量由這裡自己記（_hp）：實體身上的血量要等遊戲處理完封包才會更新，連續兩次扣血時讀到的會是舊值——
        /// 原本直接讀實體的血量，結果是打到零的小怪沒有被當成倒下（2026-12-11 使用者實測：小怪清不完）。
        /// </summary>
        private double HitAdd(int wave, int index, double amount)
        {
            var key = Key(wave, index);
            var actor = Add(wave, index);
            if (actor == null || !_hp.TryGetValue(key, out var hp))
                return amount;

            var used = Math.Min(amount, hp);
            hp -= used;
            if (hp >= 1)
            {
                _hp[key] = hp;
                actor.SetHp((uint)Math.Ceiling(hp));
                return 0;
            }

            // 倒下：播放倒下的動作，之後不再讀條、不再扣血；過一會兒才把實體移除。
            _hp.Remove(key);
            _adds.Remove(key);
            _credit += Math.Max(0, ScriptedShare - _scripted[key]);
            actor.TakeDamage(uint.MaxValue);
            Scheduler.ScheduleAfter(NeutronData.RemovedAfterDown, () =>
            {
                if (actor.IsActive)
                    Arena.EntityManager.Delete(actor);
            }, "移除倒下的小怪");
            _killed++;
            if (_killed == _spawned && _spawned == DamageShare.AddCount)
                AllAddsDown();
            return amount - used;
        }

        private void PlayerHit(int wave, int index, uint amount)
        {
            _playerDealt += amount;
            _credit += HitAdd(wave, index, amount);
        }

        /// <summary>
        /// 隊友的傷害：每隻小怪從出現到記錄檔中倒下的時間，等速打掉隊友該打的份。
        /// 記錄檔裡每個人打哪幾隻差很多，這裡不照每個人的目標重現，只保留每隻小怪倒下的時間。
        /// </summary>
        private void DrainAdds()
        {
            // 繁中服分支（模擬重播）：重播時小怪血量照紀錄的比例，倒下的時間與順序因此和當時相同。
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null)
            {
                for (var wave = 0; wave < _waves.Length; wave++)
                {
                    for (var index = 0; index < _waves[wave].Length; index++)
                    {
                        var actor = Add(wave, index);
                        if (actor == null || !_hp.TryGetValue(Key(wave, index), out var hp) || !replay.RecordedHpFraction(actor, out var fraction))
                            continue;
                        var recorded = fraction * DamageLogData.AddMaxHp;
                        if (recorded < hp)
                            HitAdd(wave, index, hp - recorded);
                    }
                }
                return;
            }

            for (var wave = 0; wave < _waves.Length; wave++)
            {
                for (var index = 0; index < _waves[wave].Length; index++)
                {
                    if (Add(wave, index) == null || !_scripted.TryGetValue(Key(wave, index), out var done))
                        continue;

                    var progress = Math.Min(1, Math.Max(0, (Now - NeutronData.WaveAt[wave]) / _waves[wave][index].DiesAfter));
                    var delta = ScriptedShare * progress - done;
                    if (delta >= 1)
                    {
                        _scripted[Key(wave, index)] = done + delta;
                        HitAdd(wave, index, delta);
                    }

                    // 隊友的份打完了還活著：用掉還沒用掉的傷害。
                    if (progress >= 1 && _credit >= 1 && Add(wave, index) != null)
                    {
                        var credit = _credit;
                        _credit = 0;
                        _credit += HitAdd(wave, index, credit);
                    }
                }
            }
        }

        private string DamageSummary()
        {
            if (IsDemo)
                return "（示範模式，傷害全部自動計算。）";

            var expected = DamageShare.AddPlayerShare(Self) * DamageShare.AddCount * DamageLogData.AddMaxHp;
            var percent = expected < 1 ? 100 : 100 * _playerDealt / expected;
            return FormattableString.Invariant($"你對小怪的直接傷害 {_playerDealt:0}，記錄檔同位置是 {expected:0}（達成 {percent:0.0}%）。");
        }

        private void AllAddsDown()
        {
            if (_finished)
                return;
            _finished = true;
            var message = FormattableString.Invariant($"【小怪階段】小怪全部打完：中子環讀條後 {Now:0.0} 秒，計量槽約 {NeutronData.GaugeAt(Now):0}／100") +
                FormattableString.Invariant($"（記錄檔那一場約 {NeutronData.LoggedGauge / (NeutronData.GaugeFull / 100):0}）。") + DamageSummary();
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
            Scheduler.ScheduleAfter(NeutronData.TargetableAfterAddsDown, () => Boss.SetTargetable(true), "首領恢復成可以選中");
            // 串接的流程：永世黑暗與之後的內容從現在開始。
            NotifyAddsCleared();
            // 單獨練習時，至少演到記錄檔中這個階段結束的時間。
            Scheduler.Schedule(Origin + Math.Max(Now + 1, NeutronData.EndsAt + 0.5), Complete, "小怪階段結束");
        }

        /// <summary>計量槽全滿時還有小怪活著：實戰是全滅（攻略：計量槽滿 100 前沒有打完全部小怪則團滅）。</summary>
        private void GaugeFull()
        {
            if (_finished)
                return;
            _finished = true;
            var message = FormattableString.Invariant($"【小怪階段】計量槽全滿時還有 {_spawned - _killed} 隻小怪沒打完，全滅。") + DamageSummary();
            _host.LogWarning(message);
            GameChat.SendEcho(message, playSound: true);
            foreach (var key in _adds.Keys.ToArray())
                RemoveAdd(key / 10, key % 10);
            Kill(Enumerable.Range(0, Arena.Party.Count), "小怪階段的輸出檢測");
        }

        /// <summary>
        /// 小觸手每次讀條前重新抽一位活著的隊員當仇恨第一位（依據見 NeutronData.InitialTopEnmity 的說明）。
        /// 如果仇恨第一位已經不是上次指定的人，表示有人用挑釁拉走了：之後這隻就留在那個人身上，不再重抽。
        /// </summary>
        private void RedrawTopEnmity(int wave, int index, SimActor actor)
        {
            var key = Key(wave, index);
            if (!_assignedTop.TryGetValue(key, out var assigned) || assigned < 0)
                return;

            var top = Arena.EntityManager.GetPartyEnmityOrder(actor).FirstOrDefault(member => member.IsActive && member.Entity.Hp != 0);
            if (top != null && Arena.Party.IndexOf(top) != assigned && IsAlive(assigned))
            {
                _assignedTop[key] = -1;
                return;
            }

            var alive = Enumerable.Range(0, Arena.Party.Count).Where(IsAlive).ToArray();
            if (alive.Length == 0)
                return;
            var pick = alive[Random.Next(alive.Length)];
            _assignedTop[key] = pick;
            Arena.EntityManager.SetPartyEnmity(actor, false, Enumerable.Range(0, Arena.Party.Count).Select(slot => slot == pick ? 100 : 20).ToArray());
        }

        /// <summary>小怪開始讀條直線：方向在這時鎖定，瞄準這隻小怪當下的仇恨第一位（不一定是坦克）。</summary>
        private void CastLine(int wave, int index, double dies)
        {
            var actor = Add(wave, index);
            if (actor == null)
                return;

            var add = _waves[wave][index];
            if (!add.Big)
                RedrawTopEnmity(wave, index, actor);
            var top = Arena.EntityManager.GetPartyEnmityOrder(actor).FirstOrDefault(member => member.IsActive && member.Entity.Hp != 0)
                ?? AliveParty.FirstOrDefault();
            var target = top == null ? -1 : Arena.Party.IndexOf(top);
            if (target < 0)
                return;

            var heading = (float)add.Position.HeadingTo(Arena.Party[target].Pos);
            var action = add.Big ? ActionId.擊潰 : ActionId.壓潰_小怪;
            actor.ActorSetPos(new Vector3(add.Position, 0), heading);
            actor.Cast(action, target: add.Big ? Arena.Party[target] : actor, castTime: NeutronData.LineCastShown, omenHeading: heading,
                executeOnFinish: false);
            if (add.Big)
                Arena.Party[target].ActorControl(ActorControlCategory.TargetIcon, NeutronData.BusterMarker, Arena.Party[target].Id);

            var line = new NeutronLine
            {
                Origin = add.Position,
                Heading = heading,
                Length = add.Big ? NeutronData.BigLineLength : NeutronData.SmallLineLength,
                Target = add.Big ? target : -1,
                At = Now + NeutronData.LineDelay
            };
            _lines.Add(line);
            Scheduler.Schedule(Origin + line.At, () => ResolveLine(wave, index, line, action), "小怪的直線結算");
        }

        private void ResolveLine(int wave, int index, NeutronLine line, ActionId action)
        {
            _lines.Remove(line);
            // 讀條期間被打倒的話就沒有這一下。
            var actor = Add(wave, index);
            if (actor == null)
                return;

            var name = line.Target >= 0 ? "邀死之手的死刑直線" : "招死之手的直線";
            var target = line.Target >= 0 ? Arena.Party[line.Target] : null;
            Run(new AreaCheck(name, ActionArea.Rectangle(line.Length, NeutronData.LineWidth), line.Origin)
            {
                Heading = line.Heading,
                Exclude = target,
                MaxPlayers = 0,
                FailureSeverity = MechanicFailureSeverity.Warning,
                Visual = result =>
                {
                    var hits = target != null && IsAlive(line.Target) && NeutronData.InLine(line, target.JudgementPosition)
                        ? new[] { target }.Concat(result.HitActors)
                        : result.HitActors;
                    Strike(actor, action, target ?? actor, line.Heading, hits, 8, 0.6f);
                },
                Failed = result => Report(MechanicError.Fixed(name, Array.Empty<int>(), result.Participants.Select(member => member.Slot))
                    .WithAttribution(result.Participants.Select(member => member.Slot)), result)
            });
        }

        /// <summary>
        /// 讓隊友把目標切到小怪身上（會面向牠並做出攻擊動作）：選還活著、記錄檔中最早倒下的那一隻；沒有小怪時切回首領。
        /// 隊友實際造成的傷害是另外照記錄檔扣的（DrainAdds），和這裡的動作無關。
        /// </summary>
        private void UpdateFocus()
        {
            SimActor focus = null;
            var earliest = double.MaxValue;
            for (var wave = 0; wave < _waves.Length; wave++)
            {
                for (var index = 0; index < _waves[wave].Length; index++)
                {
                    var actor = Add(wave, index);
                    var dies = NeutronData.WaveAt[wave] + _waves[wave][index].DiesAfter;
                    if (actor == null || dies >= earliest)
                        continue;
                    earliest = dies;
                    focus = actor;
                }
            }

            focus = focus ?? Boss;
            if (ReferenceEquals(focus, _focus))
                return;
            _focus = focus;
            try
            {
                Arena.EntityManager.SetCombatTarget(focus);
            }
            catch (ArgumentException exception)
            {
                // 只影響隊友的動作，不影響機制；記下來就好。
                _host.LogWarning("小怪階段：無法把隊友的目標切到小怪身上。" + exception.Message);
            }
        }

        /// <summary>隊友平常站在固定的位置；有直線或小圈在讀條時，站在範圍裡的人讓開（死刑的目標留在原地承受）。</summary>
        private void Direct()
        {
            UpdateFocus();
            // 依輸出扣血時走位會持續到計量槽全滿；小怪都打完、也過了記錄檔中階段結束的時間就停下。
            if (_finished && Now > NeutronData.EndsAt + 0.5)
                return;

            _circles.RemoveAll(circle => circle.At <= Now);
            for (var slot = 0; slot < Arena.Party.Count; slot++)
            {
                if (!IsSimulated(slot) || !IsAlive(slot))
                    continue;

                var destination = NeutronData.Dodge(slot, Arena.Party[slot].Pos, _target[slot], _lines, Now, _circles);
                if (_target[slot].HasValue && Vector2.Distance(_target[slot].Value, destination) < 0.05f)
                    continue;
                _target[slot] = destination;
                Move(slot, Spot(destination, 0.1f), Now + 1.2, Math.Max(Now + 1.4, NeutronData.EndsAt + 1), urgent: true);
            }
        }
    }
}
