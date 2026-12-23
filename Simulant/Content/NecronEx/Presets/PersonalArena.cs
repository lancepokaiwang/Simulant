using Simulant.Content.NecronEx.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Content.NecronEx.Data.NecronSchedule;
using static Simulant.Utils.Maths;

namespace Simulant.Content.NecronEx.Presets
{
    // ACT 2026-12-10、11 共七次：0x124B、0xB87、0xD88、坦克觸手與兩個讀條。
    // 職能規則參考 https://www.icy-veins.com/ffxiv/necrons-embrace-extreme-trial-guide 2.2.3。
    // 原場地備援用三個既有場標代替跳台，僅隱藏模擬隊員。
    [PhaseSelectionOrder(19)]
    internal sealed partial class PersonalArena : NecronPreset
    {
        public override string Name => "19 個人場地（職能練習）";
        public override string Author => "Simulant";
        public override DateTime LastUpdated => new DateTime(2026, 12, 22);
        public override string Description => "永世黑暗後的個人挑戰，限時 50 秒。小怪一律需自己打倒，模擬隊友不會幫忙。"
            + "進入個人場地後擊殺小怪，再經跳台抵達出口。無法確認房間地板時在原場地練習，改走 A → D → 3。\n\n"
            + "坦克　用插言中斷散佈，接著開減傷承受壓潰。\n"
            + "治療　出血時自補，減速時用康復。\n"
            + "輸出　平均削減兩隻手的血量並躲直線，優先擊殺正在讀散佈的手。\n\n"
            + "練習減傷和自補請開啟「首領傷害」。治療及輸出的敵人血量、直線、狂暴時點與傷害為練習估值。";
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };
        public PersonalArena() : base(1) { }
        protected override bool DamageEnabled => true;
        protected override double OpeningLeadIn => 3;

        private const ushort Doom = 0x124B, Bleed = 0xB87, Slow = 0xD88;
        private const uint ScatterCast = 0xAE2A, Crush = 0xAE2B;
        private static readonly string[] Gates = { "A", "D", "3" };
        private static readonly Vector2[] Exits =
        {
            new Vector2(95.5f, 86.5f), new Vector2(104.5f, 86.5f), new Vector2(107.32f, 98.21f)
        };
        private sealed class Hand
        {
            internal SimActor Actor;
            internal uint Hp, Max;
            internal bool Alive => Hp > 0 && Actor?.IsActive == true;
        }
        private readonly Hand[] _hands = { new Hand(), new Hand() };
        private int _defeated, _gate;
        private bool _active, _native, _replayingRoom;
        private Vector2 _roomCenter;
        private float _roomHeight;
        private SimActor Player => Arena.Party[Self];
        private bool Replay => Simulant.SimReplay.ReplayPlayback.Current != null;
        private bool Fighting => _active && IsAlive(Self);
        private bool Healer => Self >= 2 && Self < 4;
        private int Count => PersonalHandCount(Self);

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline().At(0, Enter, "進入個人場地");
            if (Self < 2)
            {
                timeline.At(PersonalInterruptAt, () => Enrage(0, true), "散佈（插言）");
                timeline.Repeat(PersonalBusterAt, PersonalBusterInterval, 5, _ => Buster(), "壓潰");
            }
            else if (Healer)
            {
                timeline.At(PersonalBleedAt, () =>
                {
                    if (!Fighting || !_hands[0].Alive) return;
                    Player.SetStatus(Bleed, 35, 0, Boss);
                    _hands[0].Actor.SetStatus(Bleed, 35, 0, Boss);
                    Say("出血，注意自補。");
                }, "個人場地出血");
                timeline.Repeat(PersonalBleedAt + 3, 3, 11, _ => BleedTick(), "出血傷害");
                timeline.At(PersonalSlowAt, () =>
                {
                    if (!Fighting || !_hands[0].Alive) return;
                    Player.SetStatus(Slow, 60, 0, Boss);
                    Say("減速，請對自己使用康復。");
                    if (IsDemo) Scheduler.ScheduleAfter(1.5, () => { if (_active) Player.RemoveStatus(Slow, Boss); }, "示範康復");
                }, "個人場地減速");
                timeline.Repeat(17, 7, 4, _ => Buster(), "治療壓潰");
            }
            else
            {
                // 練習值。借用前段同種觸手的壓潰直線，並非宣稱是個人場地的動作編號。
                timeline.Repeat(4, 7, 3, _ => Line(0), "左手直線");
                timeline.Repeat(7.5, 7, 3, _ => Line(1), "右手直線");
                var first = ReplayableSetting("Personal.First", (OpeningRandom ?? Random).Next(2));
                timeline.At(22, () => Enrage(first, false), "先擊殺讀條的手");
                timeline.At(31, () => Enrage(1 - first, false), "第二隻手散佈");
            }
            timeline.Repeat(0.1, 0.1, 499, _ => Tick(), "個人場地進度");
            timeline.At(PersonalArenaDuration, () =>
            {
                if (!_active) return;
                if (IsAlive(Self) && !Replay) Fail("死亡宣告", "未在 50 秒內擊殺小怪並走完返回路線。");
                else Leave();
            }, "死亡宣告結算");
            return timeline;
        }

        private void Enter()
        {
            if (!IsAlive(Self)) { Complete(); return; }
            _active = true;
            SetPersonalArena(true);
            if (!Replay)
            {
                // Hidden party members outside the loaded room cannot finish their
                // main-arena network moves. Drop both queued and in-flight movement
                // before moving the observer. Explicit demo gate moves remain allowed.
                Arena.SetCombatTarget(null);
                var now = Scheduler.ElapsedSeconds;
                int parked = 0;
                for (int i = 0; i < Arena.Party.Count; ++i)
                {
                    var member = Arena.Party[i];
                    if (!IsSimulated(i) || !member.IsActive) continue;
                    member.StopMoving();
                    member.HoldStill(now, Origin + PersonalArenaDuration);
                    ++parked;
                }
                _host.LogSim($"[個人場地] 已取消 {parked} 名模擬隊員的主場移動。");
                PrepareRoom();
                Scheduler.ScheduleAfter(.45, () =>
                {
                    if (!_active) return;
                    if (!IsAlive(Self)) { Leave(); return; }
                    StartChallenge();
                }, "個人場地載入完成");
            }
            else StartChallenge();
        }

        private void StartChallenge()
        {
            _native = !Replay && TryEnterNativeRoom(out _roomCenter, out _roomHeight);
            if (!_native)
            {
                _roomCenter = Center;
                _roomHeight = 0;
            }
            Arena.SetCombatTarget(null);
            Boss.SetTargetable(false);
            Boss.ActorControl(ActorControlCategory.ToggleInvisible, 1);
            for (var slot = 0; slot < Arena.Party.Count; slot++)
                if (slot != Self && IsSimulated(slot) && IsAlive(slot))
                    Arena.Party[slot].ActorControl(ActorControlCategory.ToggleInvisible, 1);
            Player.SetStatus(Doom, PersonalArenaDuration, 0, Boss);
            Say((_native ? "進入個人場地。" : "原場地練習，擊殺後走 A → D → 3。") +
                (Self < 2 ? "50 秒內返回。打斷散佈，減傷承受壓潰。" :
                Healer ? "50 秒內返回。自補並用康復解除減速。" : "50 秒內返回。平均削血，優先打倒讀散佈的手。"));
            for (int i = 0; i < Count; i++) Spawn(i);
        }

        private void Spawn(int index)
        {
            var hand = _hands[index];
            hand.Max = hand.Hp = Self < 2 ? PersonalTankHp : Healer ? 360000u : 320000u;
            Arena.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 18703, BNpcNameId = Scene.HandNameId, MaxHealthPoints = hand.Max,
                Pos = new Vector3(_roomCenter + new Vector2(Count == 1 ? 0 : index == 0 ? -4 : 4, -7.5f), _roomHeight),
                Heading = 0, Level = 100, Targetable = true, EnemyListVisibility = true
            }, actor =>
            {
                if (!_active) { if (actor.IsActive) Arena.EntityManager.Delete(actor); return; }
                hand.Actor = actor;
                Arena.EntityManager.SetPartyEnmity(actor, false,
                    Enumerable.Range(0, 8).Select(slot => slot == Self ? 100 : 0).ToArray());
                if (!Replay && !IsDemo) RegisterDamageTarget(actor, amount => Hit(hand, amount));
            });
        }

        private void Hit(Hand hand, uint amount)
        {
            if (!Fighting || !hand.Alive || amount == 0) return;
            if (amount < hand.Hp)
            {
                hand.Hp -= amount;
                hand.Actor.SetHp(hand.Hp);
                return;
            }
            hand.Hp = 0;
            hand.Actor.StopCasting();
            UnregisterDamageTarget(hand.Actor);
            hand.Actor.TakeDamage(uint.MaxValue);
            if (++_defeated != Count) return;
            if (_native)
            {
                ShowPads(true);
                _nextPad = Now + 1.5;
                Say(IsDemo ? "小怪已倒下，示範返回主場。" : "小怪已倒下，走到房間北側中央的手原位，開始返回。");
            }
            else NextGate();
        }

        private void NextGate()
        {
            Say($"返回路線 A → D → 3　請前往 {Gates[_gate]}。");
            if (IsDemo && !Replay) Move(Self, Spot(Exits[_gate], .4f), Now + 3, Now + 4, urgent: true);
        }

        private void Tick()
        {
            if (!_active) return;
            if (!IsAlive(Self)) { Leave(); return; }
            if (_native && !RoomStable()) return;
            foreach (var hand in _hands)
            {
                if (!hand.Alive) continue;
                if (Replay)
                {
                    if (Simulant.SimReplay.ReplayPlayback.Current.RecordedHpFraction(hand.Actor, out var fraction))
                    {
                        var recorded = (uint)Math.Ceiling(hand.Max * Math.Max(0, fraction));
                        if (recorded < hand.Hp) Hit(hand, hand.Hp - recorded);
                    }
                }
                else if (IsDemo) Hit(hand, hand.Max / 240);
            }
            if (Replay && Player.Pos3D.Z < -300) _replayingRoom = true;
            if (_defeated < Count) return;
            if (_replayingRoom)
            {
                if (Player.Pos3D.Z < -1) return;
                Leave();
                return;
            }
            if (_native)
            {
                if (!NativeExitReached() || Now >= PersonalArenaDuration) return;
            }
            else
            {
                if (_gate >= Gates.Length || Vector2.Distance(Player.JudgementPosition, Exits[_gate]) > 2) return;
                if (++_gate < Gates.Length) { NextGate(); return; }
                if (!PersonalCanExit(_defeated, Self, _gate, Now)) return;
            }
            Say(Embedded ? "職能挑戰完成，等待首領返回。" : "職能挑戰完成。");
            Leave();
        }

        private void Enrage(int index, bool interruptible)
        {
            var hand = _hands[index];
            if (!Fighting || !hand.Alive) return;
            float duration = interruptible ? 4.7f : 8f;
            hand.Actor.Cast(ScatterCast, target: hand.Actor, castTime: duration, interruptible: interruptible);
            Say(interruptible ? "散佈，請使用插言。" : $"優先擊殺{(index == 0 ? "左" : "右")}側讀條的手。");
            if (IsDemo && interruptible)
                Scheduler.ScheduleAfter(1.5, () => { if (Fighting && hand.Alive) hand.Actor.StopActiveCast(true); }, "示範插言");
            // 讀條結束與演出之間保留 0.3 秒。插言會移除待結算的技能。
            Scheduler.ScheduleAfter(duration, () =>
            {
                if (Fighting && hand.Alive && hand.Actor.HasPendingAction && !Replay)
                    Fail("散佈", interruptible ? "散佈未被打斷。" : "讀條結束前未擊殺指定的手。");
            }, "個人場地散佈判定");
        }

        private void Buster()
        {
            var hand = _hands[0];
            if (!Fighting || !hand.Alive) return;
            hand.Actor.Cast(Crush, target: Player, castTime: 4.7f);
            Scheduler.ScheduleAfter(5.05, () =>
            {
                if (Fighting && hand.Alive && !IsDemo && !Replay)
                    IncomingPersonalHit(Self, Crush, Healer ? .15 : 0);
            }, "個人壓潰命中");
        }

        private void BleedTick()
        {
            if (!Fighting || Replay || IsDemo) return;
            if (Player.Entity.HasStatus(Bleed)) IncomingPersonalHit(Self, 0, .08);
            if (_hands[0].Alive) Hit(_hands[0], _hands[0].Max / 15);
        }

        private void Line(int index)
        {
            var hand = _hands[index];
            if (!Fighting || !hand.Alive) return;
            var actor = hand.Actor;
            var line = new NeutronLine
            {
                Origin = actor.Pos, Heading = (float)actor.Pos.HeadingTo(Player.Pos),
                Length = NeutronData.SmallLineLength, Target = -1
            };
            actor.Cast(ActionId.壓潰_小怪, target: actor, omenHeading: line.Heading,
                castTime: NeutronData.LineCastShown, executeOnFinish: false);
            Scheduler.ScheduleAfter(NeutronData.LineDelay, () =>
            {
                if (!Fighting || !hand.Alive) return;
                bool hit = NeutronData.InLine(line, Player.JudgementPosition);
                actor.ExecuteActionEffect(ActionId.壓潰_小怪, actor, line.Heading,
                    hit ? new[] { Player } : Array.Empty<SimActor>(), 1);
                if (hit && !Replay && !IsDemo)
                {
                    Report(MechanicError.Rule("個人場地直線", new[] { Self }, "沒有躲開招死之手的直線。"));
                    IncomingPersonalHit(Self, 0xAE23, .30);
                }
            }, "個人場地直線結算");
        }

        private void Fail(string name, string reason)
        {
            Report(MechanicError.Rule(name, new[] { Self }, reason).WithAttribution(new[] { Self }));
            try { Kill(new[] { Self }, name); }
            finally { Leave(); }
        }

        private void ReturnToArena()
        {
            if (_native)
            {
                LeaveNativeRoom();
                _native = false;
            }
            ResetRoom();
            SetPersonalArena(false);
            _active = false;
        }

        protected override void OnStop()
        {
            if (_active)
            {
                ReturnToArena();
                // 停止時實體由會話統一回收。先清掉本段對玩家施加的狀態。
                try { ClearPlayerStatuses(); }
                catch (Exception error) { _host.LogWarning("個人場地清理狀態：" + error.Message); }
            }
            base.OnStop();
        }

        private void ClearPlayerStatuses()
        {
            if (!Player.IsActive) return;
            Player.RemoveStatus(Doom, Boss);
            Player.RemoveStatus(Bleed, Boss);
            Player.RemoveStatus(Slow, Boss);
        }

        private void Leave()
        {
            if (!_active) return;
            ReturnToArena();
            foreach (var hand in _hands)
            {
                if (hand.Actor?.IsActive != true) continue;
                UnregisterDamageTarget(hand.Actor);
                Arena.EntityManager.Delete(hand.Actor);
            }
            ClearPlayerStatuses();
            for (var slot = 0; slot < Arena.Party.Count; slot++)
                if (slot != Self && IsSimulated(slot) && Arena.Party[slot].IsActive)
                    Arena.Party[slot].ActorControl(ActorControlCategory.ToggleInvisible, 0);
            if (Embedded && Boss.IsActive) Arena.SetCombatTarget(Boss);
            Complete();
        }

        private static void Say(string message) => GameChat.SendEcho("【個人場地】" + message, playSound: true);
    }
}
