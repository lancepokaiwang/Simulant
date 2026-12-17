using Simulant.Core.Latency;
using System;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 網路來回時間的封包配對（繁中服分支，2026-12-17）。
    /// 封包格式：標頭 32 位元組，封包編號在 +18；心跳比對正文前 4 個位元組，技能比對技能編號與請求序號。
    /// </summary>
    public class RoundTripMatcherTests
    {
        private const ushort Heartbeat = 0x013C;
        private const ushort Action = 0x0200;
        private const ushort ServerOpcode = 0x0300;

        private static RoundTripMatcher Create(bool legacy73 = true) =>
            new RoundTripMatcher(Heartbeat, new[] { Action }, legacy73);

        private static byte[] Message(ushort opcode, int bodyLength)
        {
            var message = new byte[32 + bodyLength];
            BitConverter.GetBytes(opcode).CopyTo(message, 18);
            return message;
        }

        private static byte[] WithKey(ushort opcode, uint key)
        {
            var message = Message(opcode, 16);
            BitConverter.GetBytes(key).CopyTo(message, 32);
            return message;
        }

        private static byte[] Request(bool legacy73, uint actionId, ushort sequence)
        {
            var message = Message(Action, 0x20);
            BitConverter.GetBytes(actionId).CopyTo(message, 32 + (legacy73 ? 4 : 0));
            BitConverter.GetBytes(sequence).CopyTo(message, 32 + (legacy73 ? 8 : 6));
            return message;
        }

        private static byte[] Effect(uint actionId, ushort sequence)
        {
            var message = Message(ServerOpcode, 0x30);
            BitConverter.GetBytes(actionId).CopyTo(message, 32 + 0x08);
            BitConverter.GetBytes(sequence).CopyTo(message, 32 + 0x18);
            return message;
        }

        private static void AddHeartbeat(RoundTripMatcher matcher, uint key, int roundTrip)
        {
            var start = key * 10000L;
            matcher.Sent(WithKey(Heartbeat, key), start, true);
            matcher.Received(WithKey(ServerOpcode, key), start + roundTrip);
        }

        private static void AddAction(RoundTripMatcher matcher, ushort sequence, int roundTrip)
        {
            var start = sequence * 10000L;
            matcher.Sent(Request(true, 7531, sequence), start, true);
            matcher.Received(Effect(7531, sequence), start + roundTrip);
        }

        [Fact]
        public void Heartbeat_MatchesEchoedBody()
        {
            var matcher = Create();
            matcher.Sent(WithKey(Heartbeat, 0x12345678), 1000, true);
            matcher.Received(WithKey(ServerOpcode, 0x12345679), 1100);
            Assert.Equal(0, matcher.HeartbeatSamples);

            matcher.Received(WithKey(ServerOpcode, 0x12345678), 1180);
            Assert.Equal(1, matcher.HeartbeatSamples);
            Assert.Equal(1, matcher.HeartbeatsSent);
            Assert.True(matcher.TryGetRange(out var min, out var max));
            Assert.Equal(180, min);
            Assert.Equal(180, max);

            // 同一個心跳只算一次。
            matcher.Received(WithKey(ServerOpcode, 0x12345678), 1190);
            Assert.Equal(1, matcher.HeartbeatSamples);
        }

        [Fact]
        public void Heartbeat_ZeroBody_IsIgnored()
        {
            var matcher = Create();
            matcher.Sent(WithKey(Heartbeat, 0), 1000, true);
            matcher.Received(WithKey(ServerOpcode, 0), 1180);
            Assert.Equal(0, matcher.HeartbeatSamples);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Action_MatchesIdAndSequence(bool legacy73)
        {
            var matcher = Create(legacy73);
            matcher.Sent(Request(legacy73, 7531, 42), 1000, true);
            matcher.Received(Effect(7532, 42), 1100);
            matcher.Received(Effect(7531, 43), 1100);
            Assert.Equal(0, matcher.ActionSamples);

            matcher.Received(Effect(7531, 42), 1200);
            Assert.Equal(1, matcher.ActionSamples);
            Assert.Equal(1, matcher.ActionsSent);
            Assert.True(matcher.TryGetRange(out var min, out _));
            Assert.Equal(200, min);
        }

        [Fact]
        public void Action_IgnoredWhenNotAccepted()
        {
            var matcher = Create();
            matcher.Sent(Request(true, 7531, 42), 1000, false);
            matcher.Received(Effect(7531, 42), 1200);
            Assert.Equal(0, matcher.ActionSamples);

            // 心跳不受影響。
            matcher.Sent(WithKey(Heartbeat, 5), 2000, false);
            matcher.Received(WithKey(ServerOpcode, 5), 2200);
            Assert.Equal(1, matcher.HeartbeatSamples);
        }

        [Theory]
        [InlineData(3000, 1)] // 等待時限內：配對到，但超過 1 秒所以丟掉
        [InlineData(3001, 0)] // 逾時：不配對
        public void Timeout_DropsPendingHeartbeat(int elapsed, int discarded)
        {
            var matcher = Create();
            AddHeartbeat(matcher, 7, elapsed);
            Assert.Equal(0, matcher.HeartbeatSamples);
            Assert.Equal(discarded, matcher.Discarded);
        }

        [Theory]
        [InlineData(1000, 1)]
        [InlineData(1001, 0)]
        public void Timeout_DropsPendingAction(int elapsed, int samples)
        {
            var matcher = Create();
            AddAction(matcher, 7, elapsed);
            Assert.Equal(samples, matcher.ActionSamples);
            Assert.Equal(0, matcher.Discarded);
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(1000, 1)]
        [InlineData(1001, 0)]
        public void OutOfRangeSamples_AreDropped(int elapsed, int samples)
        {
            var matcher = Create();
            AddHeartbeat(matcher, 7, elapsed);
            Assert.Equal(samples, matcher.HeartbeatSamples);
            Assert.Equal(1 - samples, matcher.Discarded);
        }

        [Fact]
        public void Median_NeedsFiveSamples()
        {
            var matcher = Create();
            AddHeartbeat(matcher, 1, 900);
            AddHeartbeat(matcher, 2, 110);
            AddHeartbeat(matcher, 3, 130);
            AddHeartbeat(matcher, 4, 100);
            Assert.False(matcher.TryGetResult(out _, out _));

            AddHeartbeat(matcher, 5, 120);
            Assert.True(matcher.TryGetResult(out var median, out var source));
            Assert.Equal(120, median);
            Assert.Equal("心跳", source);
            Assert.True(matcher.TryGetRange(out var min, out var max));
            Assert.Equal(100, min);
            Assert.Equal(900, max);
        }

        [Fact]
        public void HeartbeatPreferredOverAction()
        {
            var matcher = Create();
            for (ushort i = 1; i <= 5; i++)
                AddAction(matcher, i, 300);
            Assert.True(matcher.TryGetResult(out var median, out var source));
            Assert.Equal(300, median);
            Assert.Equal("技能", source);

            for (uint i = 11; i <= 15; i++)
                AddHeartbeat(matcher, i, 200);
            Assert.True(matcher.TryGetResult(out median, out source));
            Assert.Equal(200, median);
            Assert.Equal("心跳", source);
        }

        [Fact]
        public void Reset_DropsPending()
        {
            var matcher = Create();
            AddHeartbeat(matcher, 1, 200);
            matcher.Sent(WithKey(Heartbeat, 2), 20000, true);
            matcher.Sent(Request(true, 7531, 3), 20000, true);
            matcher.Reset();
            matcher.Received(WithKey(ServerOpcode, 2), 20100);
            matcher.Received(Effect(7531, 3), 20100);
            Assert.Equal(1, matcher.HeartbeatSamples);
            Assert.Equal(0, matcher.ActionSamples);
        }

        [Fact]
        public void IsActionRequest_OnlyForActionOpcodes()
        {
            var matcher = Create();
            Assert.True(matcher.IsActionRequest(Request(true, 7531, 42)));
            Assert.False(matcher.IsActionRequest(WithKey(Heartbeat, 5)));
            Assert.False(matcher.IsActionRequest(WithKey(ServerOpcode, 5)));
            Assert.False(matcher.IsActionRequest(new byte[10]));
            Assert.False(matcher.IsActionRequest(null));
        }

        [Fact]
        public void Diagnostics_WaitingIsLoggedOnce()
        {
            var matcher = Create();
            var diagnostics = new LatencyDiagnostics();
            Assert.Contains("登入後", diagnostics.Next(0, 0, matcher));
            Assert.Null(diagnostics.Next(0, 0, matcher));
            Assert.Contains("收到 10 個", diagnostics.Next(10, 2, matcher));
        }

        /// <summary>先掛機、後放技能：第一次診斷之後的技能數字也要看得到，否則分不出是沒送出還是配不到。</summary>
        [Fact]
        public void Diagnostics_LoggedAgainWhenCountsChange()
        {
            var matcher = Create();
            var diagnostics = new LatencyDiagnostics();
            Assert.Contains("技能送出 0", diagnostics.Next(10, 2, matcher));
            Assert.Null(diagnostics.Next(500, 90, matcher)); // 只有一般封包變多

            matcher.Sent(Request(true, 7531, 42), 1000, true);
            Assert.Contains("技能送出 1、配對 0", diagnostics.Next(900, 100, matcher));
            Assert.Null(diagnostics.Next(950, 110, matcher));

            matcher.Received(Effect(7531, 42), 1200);
            Assert.Contains("技能送出 1、配對 1", diagnostics.Next(990, 120, matcher));
        }

        [Fact]
        public void Diagnostics_StopAfterLimit()
        {
            var matcher = Create();
            var diagnostics = new LatencyDiagnostics();
            for (uint i = 1; i <= LatencyDiagnostics.MaxReports; i++)
            {
                matcher.Sent(WithKey(Heartbeat, i), i * 10000L, true);
                Assert.NotNull(diagnostics.Next(1, 1, matcher));
            }

            matcher.Sent(WithKey(Heartbeat, 99), 990000, true);
            Assert.Null(diagnostics.Next(1, 1, matcher));
        }

        /// <summary>解析外掛從執行緒集區送出事件，順序可能顛倒：先處理到回應時不能產生錯的樣本。</summary>
        [Fact]
        public void ResponseBeforeRequest_ProducesNoSample()
        {
            var matcher = Create();
            matcher.Received(WithKey(ServerOpcode, 5), 1200);
            matcher.Sent(WithKey(Heartbeat, 5), 1000, true);
            Assert.Equal(0, matcher.HeartbeatSamples);

            // 回應的時間比送出早（時鐘取值順序顛倒）。
            matcher.Received(WithKey(ServerOpcode, 5), 999);
            Assert.Equal(0, matcher.HeartbeatSamples);
            Assert.Equal(1, matcher.Discarded);
        }

        [Fact]
        public void ShortMessages_AreIgnored()
        {
            var matcher = Create();
            matcher.Sent(WithKey(Heartbeat, 9), 1000, true);
            foreach (var message in new[] { null, new byte[0], new byte[31], new byte[40] })
            {
                matcher.Sent(message, 1000, true);
                matcher.Received(message, 1100);
            }

            // 編號正確但正文不夠長。
            matcher.Sent(Message(Heartbeat, 3), 1000, true);
            matcher.Sent(Message(Action, 8), 1000, true);
            Assert.Equal(1, matcher.HeartbeatsSent);
            Assert.Equal(0, matcher.ActionsSent);
            Assert.Equal(0, matcher.HeartbeatSamples);
            Assert.Equal(0, matcher.ActionSamples);

            matcher.Received(WithKey(ServerOpcode, 9), 1150);
            Assert.Equal(1, matcher.HeartbeatSamples);
        }
    }
}
