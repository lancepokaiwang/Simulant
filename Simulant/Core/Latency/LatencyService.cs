using FFXIV_ACT_Plugin.Common;
using Simulant.Game;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace Simulant.Core.Latency
{
    /// <summary>
    /// 連上遊戲後量一次網路來回時間（繁中服分支新增，2026-12-17）。
    /// 從解析外掛的封包事件配對送出與回應，加速器（例如 ExitLag）的路線也算在內。量到就取消訂閱。
    /// 不讀取也不記錄伺服器位址，日誌不寫封包內容。目前只寫日誌，還沒有套用到判定延遲。
    /// </summary>
    internal sealed class LatencyService
    {
        private const int DiagnosticIntervalMs = 60000;

        private readonly PluginHost _host;
        private readonly object _gate = new object();
        private Measurement _current;

        internal LatencyService(PluginHost host) => _host = host;

        /// <summary>量到來回時間（毫秒）。在執行緒集區的執行緒上觸發。</summary>
        internal event Action<int> Measured;

        /// <summary>開始量測；正在量測時會重新開始。要在連上遊戲、找到封包編號之後呼叫。</summary>
        internal void Start(IDataSubscription source)
        {
            Stop();
            if (source == null || _host.Disposed)
                return;

            Measurement measurement = null;
            try
            {
                var heartbeat = ReadOpcode(AddressStore.HeartBeatOpcodeLocatePtr);
                var actions = new HashSet<ushort>();
                AddActionOpcode(actions, AddressStore.ActionRequestOpcodeLocatePtr, heartbeat);
                AddActionOpcode(actions, AddressStore.GroundActionRequestOpcodeLocatePtr, heartbeat);
                // 7.3x 的「帶目標的地面技能」用的是新版正文格式，和另外兩種不同，不拿來量。
                if (!ClientLayout.IsLegacy73)
                    AddActionOpcode(actions, AddressStore.TargetedGroundActionRequestOpcodeLocatePtr, heartbeat);

                if (heartbeat == 0 && actions.Count == 0)
                {
                    _host.LogWarning("找不到心跳與技能請求的封包編號，這次不量網路來回時間。");
                    return;
                }

                measurement = new Measurement(this, source,
                    new RoundTripMatcher(heartbeat, actions, ClientLayout.IsLegacy73));
                lock (_gate)
                    _current = measurement;
                measurement.Begin();
                _host.LogVerbose("開始量網路來回時間。");
            }
            catch (Exception error)
            {
                Stop();
                measurement?.End();
                _host.LogWarning("無法量網路來回時間：" + error.Message);
            }
        }

        internal void Stop()
        {
            Measurement previous;
            lock (_gate)
            {
                previous = _current;
                _current = null;
            }

            previous?.End();
        }

        /// <summary>換區會重新連線，丟掉還在等回應的封包；已經量到的樣本保留。</summary>
        internal void ResetPending()
        {
            lock (_gate)
                _current?.Matcher.Reset();
        }

        private static ushort ReadOpcode(IntPtr instruction) =>
            instruction == IntPtr.Zero ? (ushort)0 : instruction.Read<ushort>(0x4); // 和 AddressStore.HeartBeatOpcode 相同

        private static void AddActionOpcode(HashSet<ushort> opcodes, IntPtr instruction, ushort heartbeat)
        {
            var opcode = ReadOpcode(instruction);
            if (opcode != 0 && opcode != heartbeat)
                opcodes.Add(opcode);
        }

        private bool IsCurrent(Measurement measurement) => ReferenceEquals(_current, measurement);

        /// <summary>結束指定的量測；已經被別的執行緒結束或換掉時回傳 false。</summary>
        private bool TryFinish(Measurement measurement)
        {
            lock (_gate)
            {
                if (!IsCurrent(measurement))
                    return false;

                _current = null;
            }

            measurement.End();
            return true;
        }

        /// <summary>
        /// 一次量測。解析外掛用 BeginInvoke 從執行緒集區送出事件，所以處理函式會同時執行，
        /// 取消訂閱之後也可能還有在途的事件：時間在上鎖前先取，並用 IsCurrent 丟掉過期的事件。
        /// </summary>
        private sealed class Measurement
        {
            private readonly LatencyService _owner;
            private readonly IDataSubscription _source;
            private readonly Stopwatch _clock = Stopwatch.StartNew();
            private readonly Timer _diagnostic;
            private int _sent;
            private int _received;
            private bool _waitingLogged;
            private int _failureLogged;

            internal Measurement(LatencyService owner, IDataSubscription source, RoundTripMatcher matcher)
            {
                _owner = owner;
                _source = source;
                Matcher = matcher;
                _diagnostic = new Timer(_ => Guard(Diagnose));
            }

            internal RoundTripMatcher Matcher { get; }

            internal void Begin()
            {
                _source.NetworkSent += OnSent;
                _source.NetworkReceived += OnReceived;
                _diagnostic.Change(DiagnosticIntervalMs, DiagnosticIntervalMs);
            }

            internal void End()
            {
                _source.NetworkSent -= OnSent;
                _source.NetworkReceived -= OnReceived;
                _diagnostic.Dispose();
            }

            // 不用事件的 epoch：它抄自封包標頭，收到的封包是伺服器的時間，和本機時間相減會混進兩邊的時差。
            private void OnSent(string connection, long epoch, byte[] message)
            {
                var now = _clock.ElapsedMilliseconds;
                Guard(() =>
                {
                    // 防火牆開啟時技能請求不會送到伺服器，不採用。
                    // 查防火牆狀態要等它的鎖，所以只在真的是技能請求時才查。
                    var acceptActions = Matcher.IsActionRequest(message) && !_owner._host.FirewallEnabled;
                    lock (_owner._gate)
                    {
                        if (!_owner.IsCurrent(this))
                            return;

                        _sent++;
                        Matcher.Sent(message, now, acceptActions);
                    }
                });
            }

            private void OnReceived(string connection, long epoch, byte[] message)
            {
                var now = _clock.ElapsedMilliseconds;
                Guard(() =>
                {
                    int median, min, max;
                    string sourceName;
                    lock (_owner._gate)
                    {
                        if (!_owner.IsCurrent(this))
                            return;

                        _received++;
                        Matcher.Received(message, now);
                        if (!Matcher.TryGetResult(out median, out sourceName))
                            return;

                        Matcher.TryGetRange(out min, out max);
                    }

                    if (!_owner.TryFinish(this))
                        return;

                    _owner._host.LogRuntime(
                        $"網路來回時間：{median} 毫秒（{sourceName}，{RoundTripMatcher.RequiredSamples} 個樣本，{min}～{max}）。");
                    _owner.Measured?.Invoke(median);
                });
            }

            private void Diagnose()
            {
                string message;
                lock (_owner._gate)
                {
                    if (!_owner.IsCurrent(this))
                        return;

                    if (_sent == 0 && _received == 0)
                    {
                        // 標題畫面、離線練習沒有伺服器封包；先記一次，登入後再記真正的診斷。
                        if (_waitingLogged)
                            return;

                        _waitingLogged = true;
                        message = "還沒有收到遊戲的封包，登入後會繼續量網路來回時間。";
                    }
                    else
                    {
                        _diagnostic.Change(Timeout.Infinite, Timeout.Infinite);
                        message = $"還沒有量到網路來回時間，會繼續量：收到 {_received} 個、送出 {_sent} 個封包；" +
                            $"心跳送出 {Matcher.HeartbeatsSent}、配對 {Matcher.HeartbeatSamples}；" +
                            $"技能送出 {Matcher.ActionsSent}、配對 {Matcher.ActionSamples}；時間不合理而丟掉 {Matcher.Discarded}。";
                    }
                }

                _owner._host.LogRuntime(message);
            }

            /// <summary>例外不能丟回解析外掛或計時器：記一筆警告並停止這次量測。</summary>
            private void Guard(Action action)
            {
                try
                {
                    action();
                }
                catch (Exception error)
                {
                    try
                    {
                        _owner.TryFinish(this);
                        if (Interlocked.Exchange(ref _failureLogged, 1) == 0)
                            _owner._host.LogWarning("量網路來回時間失敗，已停止量測：" + error.Message);
                    }
                    catch
                    { /* 解析外掛的執行緒上不能再丟例外。 */
                    }
                }
            }
        }
    }
}
