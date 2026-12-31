using Simulant.Content.U5a.Data;
using Simulant.Core.Entity;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Object;
using Simulant.Simulation;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using static Simulant.Content.U5a.Data.TeaP4Data;

namespace Simulant.Content.U5a.Presets
{
    /// <summary>
    /// P3→P4 的原生演出（繁中服分支新增，2026-12-31，使用者要求轉場和遊戲內建的一樣；做法同絕 光暗未來殲滅戰的 P4→P5）。
    /// 播的是遊戲原生的動作：五個角色各一個 38.67 秒的動作，鏡頭、特效、音效都在裡面（見 <see cref="TeaTransitionData"/>）；
    /// 這裡只照使用者記錄檔的伺服器事件排時間，另外處理暫停、停止、出錯、重播快轉時的還原。
    /// </summary>
    internal sealed partial class TeaP4
    {
        /// <summary>演出專用的角色（和 P1～P3 的首領分開，避免沾到倒下、仇恨、模型狀態）。〔記錄檔〕實戰也是另外生成的一組。</summary>
        internal const string ScenePrimeKey = "TransitionPrime", SceneBruteKey = "TransitionBrute",
            SceneCruiseKey = "TransitionCruise", SceneMergedKey = "TransitionMerged";
        private static readonly string[] SceneExtraKeys = { ScenePrimeKey, SceneBruteKey, SceneCruiseKey, SceneMergedKey };

        // 暫停會從別的執行緒中斷演出，進出演出都要先拿這個鎖。
        private readonly object _sceneGate = new object();
        // _nativeScene：已進入演出、還沒退出；_screenHeld：暫停中，不能進入演出；_sceneInterrupted：演出被中斷，不再接著演。
        private bool _nativeScene, _screenHeld, _sceneInterrupted;
        // 完美亞歷山大已在演出中現身，50.68 秒不用再顯示一次。
        private bool _bossRevealedByScene;
        // 完美亞歷山大已經留在場上（50.68 秒之後），再中斷只還介面，不能又把她藏起來。
        private bool _bossSettled;
        // 用 SetRenderVisibility 0 藏起來、還沒解除的角色。
        private readonly HashSet<SimActor> _concealed = new HashSet<SimActor>();
        // 動作開始後的真實時間：重播可以變速，但遊戲播的動作一定是 38.67 秒。
        private readonly Stopwatch _sceneClock = new Stopwatch();

        private void ResetTransition()
        {
            lock (_sceneGate)
            {
                _sceneInterrupted = false;
                _bossRevealedByScene = false;
                _bossSettled = false;
                _primeAppeared = _standByWarned = false;
                _concealed.Clear();
                _sceneClock.Reset();
            }
        }

        /// <summary>演出用的角色；從後面的段落開始時不需要。</summary>
        private IEnumerable<(string, Action<Action<SimActor>>)> SceneActors()
        {
            if (StartSectionTime > 0)
                yield break;
            // 〔記錄檔〕11422、11340、11421、11423，名稱 9220、9216、9218、9042。
            yield return SceneActor(ScenePrimeKey, Scene.FutureAlexanderPrimeBase, Scene.AlexanderPrimeName, TeaTransitionData.PrimeWithoutWings);
            yield return SceneActor(SceneBruteKey, Scene.BruteJusticeBase, Scene.BruteJusticeName);
            yield return SceneActor(SceneCruiseKey, Scene.FutureCruiseChaserBase, Scene.CruiseChaserName);
            yield return SceneActor(SceneMergedKey, Scene.FuturePerfectAlexanderBase, Scene.PerfectAlexanderName);
        }

        private (string, Action<Action<SimActor>>) SceneActor(string key, uint baseId, uint nameId, byte modelAttributes = 0)
            => (key, done => Scene.SpawnTransitionActor(baseId, nameId, modelAttributes, actor =>
            {
                actor.Entity.DisableDraw();
                done(actor);
            }));

        private void AddNativeScene(SimTimeline timeline)
        {
            timeline.At(TeaTransitionData.ActorsStandByAt, () =>
            {
                foreach (var key in SceneExtraKeys)
                    StandBy(Actor(key));
                StandBy(Boss());
                Poll(StandByCheckInterval, KeepStandByHidden, "轉場：核對演出角色的隱藏", StandByCheckInterval);
            }, "轉場：演出角色隱藏待命");
            timeline.At(TeaTransitionData.PrimeUnveilAt, () => TryScene("解除至尊亞歷山大的隱藏", () =>
            {
                lock (_sceneGate)
                {
                    _primeAppeared = true;
                    var prime = Actor(ScenePrimeKey);
                    if (prime == null || !prime.IsActive)
                        return;
                    InOneFrame(() => PlaceForScene(prime, TeaTransitionData.BelowArena));
                    Unveil(prime);
                }
            }), "轉場：至尊亞歷山大在場地下方解除隱藏");
            timeline.At(TeaTransitionData.PrimeAppearsAt, () => TryScene("至尊亞歷山大出現", () =>
            {
                var prime = Actor(ScenePrimeKey);
                InOneFrame(() => Play(prime, TeaTransitionData.PrimeAppearTimeline));
                Scheduler.ScheduleAfter(RealSeconds(TeaTransitionData.PrimeRaiseDelay), () => TryScene("至尊亞歷山大出現", () =>
                {
                    lock (_sceneGate)
                        if (prime != null && prime.IsActive && !_sceneClock.IsRunning)
                            InOneFrame(() => PlaceForScene(prime));
                }), "轉場：至尊亞歷山大放到場中");
            }), "轉場：至尊亞歷山大在場中出現");
            timeline.At(TeaTransitionData.SceneEnterAt, EnterNativeScene, "轉場：進入演出，介面隱藏");
            timeline.At(TeaTransitionData.BossUnveilAt, UnveilBossBelow, "轉場：完美亞歷山大在場地下方解除隱藏");
            timeline.At(TeaTransitionData.SceneStartAt - TeaTransitionData.SceneSendLead, PlayNativeScene, "轉場：合體演出開始");
            // 從後面的段落開始時沒有這些角色，不做事。
            timeline.At(TeaTransitionData.ActorsGoneAt, RetireSceneActors, "轉場：演出角色離場");
            timeline.At(TeaTransitionData.SceneLeaveAt, () =>
            {
                StopUnfinishedScene();
                LeaveNativeScene();
            }, "轉場：演出結束，介面恢復");
        }

        /// <summary>
        /// 在場中面朝南待命，用遊戲的顯示指令藏起來，讓客戶端先載入模型。
        /// 〔記錄檔〕實戰是生成時帶隱藏旗標 0x4000，由動作自己解除；直接寫這個旗標，模型仍然看得到（2026-12-31 遊戲內錄影：
        /// 五個模型從待命起就疊在場中），所以用 SetRenderVisibility。只用 DisableDraw 的話播不了動作。
        /// </summary>
        private void StandBy(SimActor actor) => TryScene("演出角色待命", () =>
        {
            lock (_sceneGate)
            {
                if (actor == null || !actor.IsActive)
                    return;
                actor.StopMoving();
                _concealed.Add(actor);
                actor.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
                InOneFrame(() => PlaceForScene(actor));
                actor.EnableDraw();
            }
        });

        // 至尊亞歷山大 5.5 秒在地下解除隱藏後本來就看得見，之後不再核對她。
        private bool _primeAppeared, _standByWarned;

        /// <summary>
        /// 待命到演出開始之間，隱藏旗標被清掉（例如模型載入時）就補回去；沒有補的話五個模型會疊在場中。
        /// 絕 光暗未來殲滅戰的潘多拉也有同樣的核對。
        /// </summary>
        private bool KeepStandByHidden()
        {
            lock (_sceneGate)
            {
                if (_sceneInterrupted || _sceneClock.IsRunning)
                    return false;
                TryScene("核對演出角色的隱藏", () =>
                {
                    foreach (var key in SceneExtraKeys.Concat(new[] { BossKey }))
                    {
                        var actor = Actor(key);
                        if (actor == null || !actor.IsActive || key == ScenePrimeKey && _primeAppeared
                            || !_concealed.Contains(actor) || HasRenderFlag(actor, TeaTransitionData.HiddenFlag))
                            continue;
                        actor.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
                        if (!_standByWarned)
                            _host.LogWarning($"P3→P4：{key} 待命時的隱藏旗標被清掉，已補回（之後不再記錄）。");
                        _standByWarned = true;
                    }
                });
                return true;
            }
        }

        private const double StandByCheckInterval = 0.1;

        private static bool HasRenderFlag(SimActor actor, ulong flag) => ((ulong)actor.Entity.Native.RenderFlags.Get() & flag) != 0;

        // 在 RunInFrame 裡執行，不能拿模擬的鎖：StopMoving 由呼叫端先做。
        private static void PlaceForScene(SimActor actor, float height = 0)
        {
            var position = new Vector3(Center, height);
            actor.ActorSetPos(position, TeaTransitionData.SceneHeading);
            // 隱藏中的角色只送位置封包時，模型會留在原地（見絕 光暗未來殲滅戰全程的 PlaceWithModel）。
            actor.Entity.Pos3D = position;
            actor.Entity.Heading = TeaTransitionData.SceneHeading;
        }

        /// <summary>解除 SetRenderVisibility 0 的隱藏。這個旗標不會自己消失。</summary>
        private void Unveil(SimActor actor)
        {
            if (actor == null || !actor.IsActive || !_concealed.Contains(actor))
                return;
            actor.ActorControl(ActorControlCategory.SetRenderVisibility, 1);
            _concealed.Remove(actor);
        }

        private void SendDirector(DirectorCommand command)
            => Me.ActorControlSelf(ActorControlCategory.DirectorUpdate, Scene.DirectorId, (uint)command);

        private void EnterNativeScene()
        {
            lock (_sceneGate)
            {
                if (_screenHeld)
                {
                    InterruptScene();
                    return;
                }
                var boss = Boss();
                if (_host.ZoneService.ContentDirectorId != Scene.DirectorId || boss == null || !boss.IsActive)
                {
                    _host.LogWarning("P3→P4：副本控制器或完美亞歷山大不在，略過轉場演出。");
                    InterruptScene();
                    return;
                }
                // 先記下來再送：送出途中出錯時也會還原。
                _nativeScene = true;
                TryScene("隱藏介面", () => SendDirector(DirectorCommand.EnterPreparedScene));
                _host.LogSim("P3→P4：進入原生演出，介面隱藏。");
            }
        }

        /// <summary>
        /// 解除隱藏後模型要幾個影格淡入，在場中解除的話，切鏡頭前會看到她的羽翼淡淡浮出來 3～4 格〔遊戲內實測，60 格錄影連跑五場〕；
        /// 藏著開始動作的話鏡頭又不會播。所以先在看不到的地方淡入完〔自訂〕。
        /// </summary>
        private void UnveilBossBelow() => TryScene("解除完美亞歷山大的隱藏", () =>
        {
            lock (_sceneGate)
            {
                var boss = Boss();
                if (!_nativeScene || _sceneInterrupted || boss == null || !boss.IsActive)
                    return;
                boss.StopMoving();
                InOneFrame(() => PlaceForScene(boss, TeaTransitionData.BelowArena));
                Unveil(boss);
            }
        });

        private void PlayNativeScene()
        {
            lock (_sceneGate)
            {
                if (!_nativeScene || _sceneInterrupted)
                    return;
                _sceneClock.Restart();
                var cast = new[]
                {
                    (Boss(), TeaTransitionData.PerfectTimeline),
                    (Actor(ScenePrimeKey), TeaTransitionData.PrimeTimeline),
                    (Actor(SceneBruteKey), TeaTransitionData.BruteJusticeTimeline),
                    (Actor(SceneCruiseKey), TeaTransitionData.CruiseChaserTimeline),
                    (Actor(SceneMergedKey), TeaTransitionData.MergedTimeline),
                };
                if (cast.Any(item => item.Item1 == null || !item.Item1.IsActive))
                    _host.LogWarning("P3→P4：少了演出角色，合體演出會不完整。");
                TryScene("播放合體演出", () =>
                {
                    foreach (var (actor, _) in cast)
                        actor?.StopMoving();
                    // 五人在同一個影格開始，動作才會和鏡頭對齊。完美亞歷山大帶著鏡頭：先在場地下方開始，
                    // 等開頭的透明（C094）生效才放到場中（見 BossRaiseDelay）。
                    InOneFrame(() =>
                    {
                        StartSceneActions(cast.Take(1), TeaTransitionData.BelowArena);
                        StartSceneActions(cast.Skip(1));
                    });
                    Scheduler.ScheduleAfter(RealSeconds(TeaTransitionData.BossRaiseDelay), () => TryScene("播放合體演出", () =>
                    {
                        lock (_sceneGate)
                            if (!_sceneInterrupted)
                                InOneFrame(() =>
                                {
                                    var (boss, _) = cast[0];
                                    if (boss != null && boss.IsActive)
                                        PlaceForScene(boss);
                                });
                    }), "轉場：完美亞歷山大放到場中");
                    // 動作一開始是透明的（C094），但要隔幾個影格才生效；太早解除的話，切鏡頭前會閃過疊在一起的模型。
                    // 其他三人等透明生效之後才解除，早在現身的格數（125、685、896）之前。
                    // 完美亞歷山大平常已經在場地下方解除；沒有解除成功的話這裡補做，藏著的時候鏡頭不會播。
                    InOneFrame(() => Unveil(Boss()));
                    Scheduler.ScheduleAfter(RealSeconds(UnveilDelay), UnveilSceneActors, "轉場：解除演出角色的隱藏");
                    _bossRevealedByScene = true;
                });
                if (!_bossRevealedByScene)
                {
                    AbortNativeScene();
                    return;
                }
                // 最慢的 0.25× 也要排程 9 秒以上才播得完，之前不用核對。
                Poll(0.25, FinishSlowScene, "轉場：核對演出是否已播完", 9);
            }
        }

        // 在 RunInFrame 裡執行，不能拿模擬的鎖。
        private static void StartSceneActions(IEnumerable<(SimActor, uint)> cast, float height = 0)
        {
            foreach (var (actor, action) in cast)
            {
                if (actor == null || !actor.IsActive)
                    continue;
                PlaceForScene(actor, height);
                Play(actor, action);
            }
        }

        /// <summary>
        /// 把真實秒數換成排程秒數：重播變速時排程跟著快慢，遊戲播動作與切鏡頭卻一律照真實時間。
        /// 不換算的話，0.25× 進入演出時，白色閃光的開頭會漏掉，完美亞歷山大也會在切鏡頭之後才放到場中。
        /// </summary>
        private double RealSeconds(double seconds) => seconds * Scheduler.ReplayRate;

        // 從送出首領的動作算起，要比 BossRaiseDelay 晚。
        private const double UnveilDelay = 0.4;

        private void UnveilSceneActors() => TryScene("解除演出角色的隱藏", () =>
        {
            lock (_sceneGate)
            {
                if (_sceneInterrupted)
                    return;
                foreach (var key in SceneExtraKeys)
                    Unveil(Actor(key));
            }
        });

        /// <summary>
        /// 重播慢速（0.25×、0.5×）時，動作照真實時間 38.67 秒就播完，排程的離場與退出卻還沒到：
        /// 改照真實時間讓演出角色離場、還介面與鏡頭，不讓介面一直藏著。正常速度時排程的節點先執行，這裡不做事。
        /// </summary>
        private bool FinishSlowScene()
        {
            lock (_sceneGate)
            {
                if (!_nativeScene || _sceneInterrupted)
                    return false;
                var elapsed = _sceneClock.Elapsed.TotalSeconds;
                if (elapsed > TeaTransitionData.ActorsGoneAt - TeaTransitionData.SceneStartAt + SlowSceneMargin)
                    RetireSceneActors();
                if (elapsed <= TeaTransitionData.SceneLeaveAt - TeaTransitionData.SceneStartAt + SlowSceneMargin)
                    return true;
                LeaveNativeScene();
                _host.LogSim("P3→P4：播放速度比演出慢，演出已播完，先還原介面與鏡頭。");
                return false;
            }
        }

        // 正常速度下排程的誤差在這之內，不會搶在排程的節點前面〔自訂〕。
        private const double SlowSceneMargin = 0.6;

        private static void InOneFrame(Action action)
        {
            var connection = GameInterop.Connection;
            if (connection == null)
                action();
            else
                connection.RunInFrame(action);
        }

        /// <summary>
        /// 不是接著 P3 開始時，場地先擺成 P3 剛結束的樣子（進場時是 P4 打完轉場的場地，齒輪與橫樑已經在）。全程串接時由 P3 留下。
        /// 停止後的還原由模擬本身做（SimSession 的 ApplyInitialMapEffects）。
        /// </summary>
        private void PrepareArena()
        {
            // 全程從 P4 開始時，進場是 P1 的地板與背景，平常由 P3 的結尾換掉。
            if (DirectEntry)
                SwitchEnvironment(Scene.P4, music: false);
            MapEffect(3, TeaTransitionData.ArenaBeforeScene, TeaTransitionData.ArenaBeforeScene);
            MapEffect(4, TeaTransitionData.ArenaBeforeScene, TeaTransitionData.ArenaBeforeScene);
        }

        // 時間軸的離場節點和暫停可能同時回收，所以也要拿鎖（鎖可以重複拿）。
        private void RetireSceneActors()
        {
            lock (_sceneGate)
                foreach (var key in SceneExtraKeys)
                    TryScene("回收演出角色", () =>
                    {
                        var actor = Actor(key);
                        if (actor == null || !actor.IsActive)
                            return;
                        actor.Despawn();
                    });
        }

        /// <summary>完美亞歷山大留在場上（50.68 秒）。演出正常播完時她已經站在場中，不再重新顯示。</summary>
        private void SettleBoss()
        {
            lock (_sceneGate)
            {
                _bossSettled = true;
                var boss = Boss();
                if (_bossRevealedByScene && !_sceneInterrupted)
                {
                    Unveil(boss);
                    // 待命時沒有顯示成功的話，停放時的隱藏（0x800）還在，會看不到她卻選得到。
                    if (boss != null && boss.IsActive && HasRenderFlag(boss, TeaTransitionData.DrawDisabledFlag))
                        boss.EnableDraw();
                    boss?.SetTargetable(false);
                    return;
                }
                Unveil(boss);
                ShowBoss(boss, Center, TeaTransitionData.SceneHeading, targetable: false);
            }
        }

        /// <summary>
        /// 演出被暫停、停止或出錯中斷（呼叫前先拿 _sceneGate）：動作都停下，之後不再接著演；演出由遊戲播放，沒有辦法停在一半再接著播。
        /// 只停動作時特效會繼續播〔遊戲內實測，絕 光暗未來殲滅戰 P4→P5〕，所以演出角色直接離場，完美亞歷山大藏到 50.68 秒才出現〔自訂〕。
        /// </summary>
        private void InterruptScene()
        {
            _sceneInterrupted = true;
            // 介面一直還不了、已經開打之後才中斷：她留在場上。
            if (_bossSettled)
                return;
            var boss = Boss();
            TryScene("停下演出動作", () =>
            {
                if (boss == null || !boss.IsActive)
                    return;
                boss.ActorControl(ActorControlCategory.StopActorTimeline);
                // 先記下來再送：送到一半出錯時，50.68 秒也會解除。
                _concealed.Add(boss);
                boss.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
                boss.Entity.DisableDraw();
            });
            foreach (var key in SceneExtraKeys)
                TryScene("停下演出動作", () =>
                {
                    var actor = Actor(key);
                    if (actor != null && actor.IsActive)
                        actor.ActorControl(ActorControlCategory.StopActorTimeline);
                });
            RetireSceneActors();
        }

        /// <summary>重播快轉時，退出演出的時間到了動作還沒播完：和暫停一樣中斷演出，特效與鏡頭才不會留到 P4。</summary>
        private void StopUnfinishedScene()
        {
            lock (_sceneGate)
            {
                if (!_nativeScene || _sceneInterrupted || _sceneClock.Elapsed.TotalSeconds >= TeaTransitionData.SceneSeconds - LateStartTolerance)
                    return;
                InterruptScene();
                _host.LogSim("P3→P4：播放速度比演出快，沒播完的演出在這裡停下。");
            }
        }

        // 正常速度下電腦卡頓讓演出晚開始時不算快轉：最後 3 秒只剩她站在場中，直接退出不會留下特效〔自訂〕。
        private const double LateStartTolerance = 3;

        /// <summary>退出演出，最多試三次；都失敗時記警告，機制仍會繼續，停止時會再試。</summary>
        private void LeaveNativeScene()
        {
            lock (_sceneGate)
                for (var attempt = 0; attempt < 3 && _nativeScene; attempt++)
                    TryScene("還原介面與鏡頭", () =>
                    {
                        // 送出成功才清旗標：失敗時停止流程還會再送一次。
                        SendDirector(DirectorCommand.LeavePreparedScene);
                        _nativeScene = false;
                        _host.LogSim("P3→P4：已還原介面與鏡頭。");
                    });
        }

        private void AbortNativeScene()
        {
            lock (_sceneGate)
            {
                if (!_nativeScene)
                    return;
                InterruptScene();
                LeaveNativeScene();
            }
        }

        internal override void ReturnScreen() => AbortNativeScene();

        internal override void HoldScreen(bool held)
        {
            lock (_sceneGate)
            {
                _screenHeld = held;
                if (held)
                    AbortNativeScene();
            }
        }

        /// <summary>演出的步驟失敗時只記警告，機制仍會繼續。</summary>
        private void TryScene(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception error) when (!(error is SimMechanicFailedException))
            {
                _host.LogWarning($"P3→P4：{what}失敗，機制仍會繼續：{error.Message}");
            }
        }
    }
}
