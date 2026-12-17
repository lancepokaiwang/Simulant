using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Core.Latency
{
    /// <summary>
    /// 把遊戲送出的封包和伺服器的回應配對，算出網路來回時間（繁中服分支新增，2026-12-17）。
    /// 心跳比對正文前 4 個位元組（伺服器會照抄回來，2026-12-17 實測可配對）；技能比對技能編號與請求序號。
    /// 只做計算，不碰遊戲記憶體，也不處理多執行緒；呼叫端要自己上鎖。
    /// 結果以最小值為準：心跳的往返含伺服器處理時間，實測 5 個樣本 250～474 毫秒，同時間 TCP 建立連線約 214 毫秒，
    /// 最小值最接近純網路時間（使用者 2026-12-17 決定，樣本數也從 5 改為 9）。
    /// </summary>
    internal sealed class RoundTripMatcher
    {
        internal const int RequiredSamples = 9;
        private const int HeartbeatTimeoutMs = 3000;
        private const int ActionTimeoutMs = 1000; // 讀條技能的結果會晚很多，用時限排除
        private const int MinRoundTripMs = 1;
        private const int MaxRoundTripMs = 1000;

        // 解析外掛（Machina）整理過的封包：標頭 32 位元組，封包編號在 +18（Server_MessageHeader）。
        private const int OpcodeOffset = 18;
        private const int BodyOffset = 32;

        // 技能請求的正文（Game/NetworkC2S/ActionBody.cs）：7.3x 是 ActionBody73，之後是 ActionBody。
        private const int LegacyRequestActionId = 0x04;
        private const int LegacyRequestSequence = 0x08;
        private const int RequestActionId = 0x00;
        private const int RequestSequence = 0x06;

        // 技能結果的正文（ActionEffectHandler.Header）。
        private const int EffectActionId = 0x08;
        private const int EffectSequence = 0x18;

        private readonly ushort _heartbeatOpcode;
        private readonly ICollection<ushort> _actionOpcodes;
        private readonly int _requestActionId;
        private readonly int _requestSequence;
        private readonly Dictionary<uint, long> _pendingHeartbeats = new Dictionary<uint, long>();
        private readonly Dictionary<(uint ActionId, ushort Sequence), long> _pendingActions =
            new Dictionary<(uint ActionId, ushort Sequence), long>();
        // 心跳記下回應的封包編號，只採用占多數的那組，排除碰巧開頭相同的別種封包。
        private readonly List<(int Ms, ushort ReplyOpcode)> _heartbeats = new List<(int Ms, ushort ReplyOpcode)>();
        private readonly List<(int Ms, ushort ReplyOpcode)> _actions = new List<(int Ms, ushort ReplyOpcode)>();

        /// <param name="heartbeatOpcode">心跳的封包編號；0 表示不知道，只用技能量測。</param>
        /// <param name="actionOpcodes">技能請求的封包編號。</param>
        /// <param name="legacy73">技能請求是不是 7.3x 的格式。</param>
        internal RoundTripMatcher(ushort heartbeatOpcode, ICollection<ushort> actionOpcodes, bool legacy73)
        {
            _heartbeatOpcode = heartbeatOpcode;
            _actionOpcodes = actionOpcodes;
            _requestActionId = legacy73 ? LegacyRequestActionId : RequestActionId;
            _requestSequence = legacy73 ? LegacyRequestSequence : RequestSequence;
        }

        internal int HeartbeatSamples => _heartbeats.Count;
        internal IReadOnlyList<int> HeartbeatValues => _heartbeats.Select(sample => sample.Ms).ToArray();
        internal IReadOnlyList<int> ActionValues => _actions.Select(sample => sample.Ms).ToArray();
        internal int ActionSamples => _actions.Count;
        internal int HeartbeatsSent { get; private set; }
        internal int ActionsSent { get; private set; }

        /// <summary>配對到但時間不合理而丟掉的數量。</summary>
        internal int Discarded { get; private set; }

        /// <summary>是不是技能請求。只讀建構後不變的資料，不用上鎖。</summary>
        internal bool IsActionRequest(byte[] message) =>
            TryRead(message, OpcodeOffset, out ushort opcode) && _actionOpcodes.Contains(opcode);

        internal void Sent(byte[] message, long timeMs, bool acceptActions)
        {
            if (!TryRead(message, OpcodeOffset, out ushort opcode) || opcode == 0)
                return;

            if (opcode == _heartbeatOpcode)
            {
                if (!TryRead(message, BodyOffset, out uint key) || key == 0)
                    return;

                RemoveExpired(_pendingHeartbeats, timeMs, HeartbeatTimeoutMs);
                _pendingHeartbeats[key] = timeMs;
                HeartbeatsSent++;
            }
            else if (acceptActions && _actionOpcodes.Contains(opcode))
            {
                // 序號 0 表示不是由玩家的客戶端發起。
                if (!TryRead(message, BodyOffset + _requestActionId, out uint actionId) ||
                    !TryRead(message, BodyOffset + _requestSequence, out ushort sequence) || sequence == 0)
                    return;

                RemoveExpired(_pendingActions, timeMs, ActionTimeoutMs);
                _pendingActions[(actionId, sequence)] = timeMs;
                ActionsSent++;
            }
        }

        internal void Received(byte[] message, long timeMs)
        {
            if (!TryRead(message, OpcodeOffset, out ushort opcode))
                return;

            if (_pendingHeartbeats.Count > 0 && TryRead(message, BodyOffset, out uint key))
                Match(_pendingHeartbeats, key, timeMs, HeartbeatTimeoutMs, _heartbeats, opcode);

            if (_pendingActions.Count > 0 &&
                TryRead(message, BodyOffset + EffectActionId, out uint actionId) &&
                TryRead(message, BodyOffset + EffectSequence, out ushort sequence))
                Match(_pendingActions, (actionId, sequence), timeMs, ActionTimeoutMs, _actions, opcode);
        }

        /// <summary>丟掉還在等回應的封包，保留已經量到的樣本。換區或重新登入時用。</summary>
        internal void Reset()
        {
            _pendingHeartbeats.Clear();
            _pendingActions.Clear();
        }

        /// <summary>
        /// 樣本夠了就回傳結果。兩種都夠時用心跳，因為不含伺服器處理技能的時間。
        /// 技能結果依目標數量有不同的封包編號，所以只有心跳要求回應編號一致。
        /// 取最小值前先排除低於中位數一半的樣本：時間是處理函式開始執行時取的，ACT 卡頓時送出事件可能晚到、
        /// 和回應擠在一起，產生異常低的樣本〔推論，2026-12-17 審查提出〕。排除後不足 9 個就繼續收。
        /// </summary>
        internal bool TryGetResult(out RoundTripResult result)
        {
            var heartbeats = _heartbeats.GroupBy(sample => sample.ReplyOpcode)
                .OrderByDescending(group => group.Count()).FirstOrDefault()?.Select(sample => sample.Ms).ToArray() ?? new int[0];
            var source = "心跳";
            var samples = WithoutLowOutliers(heartbeats, out var dropped);
            if (samples.Length < RequiredSamples)
            {
                source = "技能";
                samples = WithoutLowOutliers(_actions.Select(sample => sample.Ms).ToArray(), out dropped);
            }

            if (samples.Length < RequiredSamples)
            {
                result = default;
                return false;
            }

            result = new RoundTripResult
            {
                MinMs = samples[0],
                MedianMs = samples[samples.Length / 2],
                MaxMs = samples[samples.Length - 1],
                Source = source,
                DroppedLow = dropped,
                Samples = samples
            };
            return true;
        }

        /// <summary>由小到大排好，去掉低於中位數一半的樣本。</summary>
        private static int[] WithoutLowOutliers(int[] samples, out int dropped)
        {
            Array.Sort(samples);
            var median = samples.Length == 0 ? 0 : samples[samples.Length / 2];
            var kept = samples.Where(value => value * 2 >= median).ToArray();
            dropped = samples.Length - kept.Length;
            return kept;
        }

        private void Match<TKey>(Dictionary<TKey, long> pending, TKey key, long timeMs, int timeoutMs,
            List<(int Ms, ushort ReplyOpcode)> samples, ushort replyOpcode)
        {
            if (!pending.TryGetValue(key, out var sentAt))
                return;

            pending.Remove(key);
            var elapsed = timeMs - sentAt;
            if (elapsed > timeoutMs)
                return;

            if (elapsed < MinRoundTripMs || elapsed > MaxRoundTripMs)
                Discarded++;
            else
                samples.Add(((int)elapsed, replyOpcode));
        }

        private static void RemoveExpired<TKey>(Dictionary<TKey, long> pending, long timeMs, int timeoutMs)
        {
            foreach (var key in pending.Where(item => timeMs - item.Value > timeoutMs).Select(item => item.Key).ToArray())
                pending.Remove(key);
        }

        private static bool TryRead(byte[] message, int offset, out ushort value)
        {
            var valid = message != null && message.Length >= offset + sizeof(ushort);
            value = valid ? BitConverter.ToUInt16(message, offset) : (ushort)0;
            return valid;
        }

        private static bool TryRead(byte[] message, int offset, out uint value)
        {
            var valid = message != null && message.Length >= offset + sizeof(uint);
            value = valid ? BitConverter.ToUInt32(message, offset) : 0;
            return valid;
        }
    }

    /// <summary>量測結果。<see cref="MinMs"/> 是採用的值，其餘寫進日誌供比對。</summary>
    internal struct RoundTripResult
    {
        internal int MinMs;
        internal int MedianMs;
        internal int MaxMs;
        /// <summary>「心跳」或「技能」。</summary>
        internal string Source;
        /// <summary>低於中位數一半而排除的樣本數。</summary>
        internal int DroppedLow;
        /// <summary>採用的樣本，由小到大。</summary>
        internal int[] Samples;
    }
}
