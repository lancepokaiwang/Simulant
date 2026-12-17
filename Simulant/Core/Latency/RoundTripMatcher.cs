using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Core.Latency
{
    /// <summary>
    /// 把遊戲送出的封包和伺服器的回應配對，算出網路來回時間（繁中服分支新增，2026-12-17）。
    /// 心跳比對正文前 4 個位元組〔推論：伺服器會照抄回來，未實測〕；技能比對技能編號與請求序號。
    /// 只做計算，不碰遊戲記憶體，也不處理多執行緒；呼叫端要自己上鎖。
    /// </summary>
    internal sealed class RoundTripMatcher
    {
        internal const int RequiredSamples = 5;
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
        private readonly List<int> _heartbeats = new List<int>();
        private readonly List<int> _actions = new List<int>();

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
            if (_pendingHeartbeats.Count > 0 && TryRead(message, BodyOffset, out uint key))
                Match(_pendingHeartbeats, key, timeMs, HeartbeatTimeoutMs, _heartbeats);

            if (_pendingActions.Count > 0 &&
                TryRead(message, BodyOffset + EffectActionId, out uint actionId) &&
                TryRead(message, BodyOffset + EffectSequence, out ushort sequence))
                Match(_pendingActions, (actionId, sequence), timeMs, ActionTimeoutMs, _actions);
        }

        /// <summary>丟掉還在等回應的封包，保留已經量到的樣本。換區或重新登入時用。</summary>
        internal void Reset()
        {
            _pendingHeartbeats.Clear();
            _pendingActions.Clear();
        }

        /// <summary>樣本夠了就回傳中位數；兩種都夠時用心跳，因為不會混到伺服器處理技能的時間。</summary>
        internal bool TryGetResult(out int medianMs, out string source)
        {
            var samples = _heartbeats.Count >= RequiredSamples ? _heartbeats : _actions;
            if (samples.Count < RequiredSamples)
            {
                medianMs = 0;
                source = null;
                return false;
            }

            medianMs = samples.OrderBy(value => value).ElementAt(samples.Count / 2);
            source = ReferenceEquals(samples, _heartbeats) ? "心跳" : "技能";
            return true;
        }

        /// <summary>目前樣本的最小與最大值；來源的選法和 <see cref="TryGetResult"/> 相同，都不夠時取比較多的那種。</summary>
        internal bool TryGetRange(out int minMs, out int maxMs)
        {
            var samples = _heartbeats.Count >= RequiredSamples || _heartbeats.Count >= _actions.Count ? _heartbeats : _actions;
            minMs = samples.Count == 0 ? 0 : samples.Min();
            maxMs = samples.Count == 0 ? 0 : samples.Max();
            return samples.Count > 0;
        }

        private void Match<TKey>(Dictionary<TKey, long> pending, TKey key, long timeMs, int timeoutMs, List<int> samples)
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
                samples.Add((int)elapsed);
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
}
