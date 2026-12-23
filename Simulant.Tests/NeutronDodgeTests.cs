using Simulant.Content.NecronEx.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 小怪階段隊友躲直線的走法（NeutronData.Dodge）。用固定的亂數種子把整個階段跑過一遍：
    /// 小觸手每次隨機瞄準一個人，隊友以每秒 4.6 到 6 的速度走，每 0.2 秒重新決定一次目的地，統計直線結算時還站在線裡的人次。
    /// </summary>
    public class NeutronDodgeTests
    {
        private static Vector2 Step(Vector2 from, Vector2 to, float length)
        {
            var distance = Vector2.Distance(from, to);
            return distance <= length || distance < 1e-5f ? to : from + (to - from) / distance * length;
        }

        /// <summary>傳回（被直線打到的人次，直線數，被小圈打到的人次，小圈數）。小怪配置每次重抽，小圈從讀條開始才知道位置。allAlive 為 true 時小怪都活到計量槽全滿（依輸出扣血時最壞的情況）。</summary>
        private static (int Hits, int Lines, int CircleHits, int Circles) Simulate(int seed, bool allAlive, int user)
        {
            var random = new Random(seed);
            var end = allAlive ? NeutronData.GaugeFullAt : NeutronData.EndsAt;
            var waves = NeutronData.Layout(random);
            var circles = new List<NeutronCircle>();
            var pending = waves.SelectMany((adds, wave) => adds.Select(add => new NeutronCircle
            {
                Center = add.Position, At = NeutronData.WaveAt[wave] + NeutronData.CircleDelay
            })).ToList();
            var circleCount = pending.Count;
            var circleHits = 0;
            var casts = new List<(double At, Vector2 Origin, bool Big, int Target)>();
            for (var wave = 0; wave < waves.Length; wave++)
            {
                for (var index = 0; index < waves[wave].Length; index++)
                {
                    var add = waves[wave][index];
                    var start = NeutronData.WaveAt[wave];
                    var dies = allAlive ? end : Math.Min(start + add.DiesAfter, NeutronData.EndsAt - 0.3);
                    if (add.Big)
                    {
                        if (start + NeutronData.BigCast < dies)
                            casts.Add((start + NeutronData.BigCast, add.Position, true, NeutronData.InitialTopEnmity(wave, index, add)));
                        continue;
                    }

                    for (var cast = start + NeutronData.SmallFirstCast; cast < dies && cast < end - 3.5; cast += NeutronData.SmallCastInterval)
                        casts.Add((cast, add.Position, false, random.Next(8)));
                }
            }
            casts.Sort((a, b) => a.At.CompareTo(b.At));

            var positions = NeutronData.Anchors.ToArray();
            var held = new Vector2?[8];
            var lines = new List<NeutronLine>();
            var wander = new Vector2(100, 100);
            var next = 0;
            var hits = 0;
            for (var now = 6.2; now < end + 1; now += 0.2)
            {
                // 練習者自己在場內亂走。
                if (random.NextDouble() < 0.05)
                    wander = new Vector2(86 + (float)random.NextDouble() * 28, 88 + (float)random.NextDouble() * 24);
                positions[user] = Step(positions[user], wander, 1.2f);

                for (; next < casts.Count && casts[next].At <= now; next++)
                {
                    var cast = casts[next];
                    var offset = positions[cast.Target] - cast.Origin;
                    lines.Add(new NeutronLine
                    {
                        Origin = cast.Origin,
                        Heading = (float)Math.Atan2(offset.X, offset.Y),
                        Length = cast.Big ? NeutronData.BigLineLength : NeutronData.SmallLineLength,
                        Target = cast.Big ? cast.Target : -1,
                        At = cast.At + NeutronData.LineDelay
                    });
                }

                foreach (var line in lines.Where(line => line.At <= now).ToArray())
                {
                    lines.Remove(line);
                    hits += Enumerable.Range(0, 8).Count(slot => slot != user && slot != line.Target && NeutronData.InLine(line, positions[slot]));
                }

                foreach (var circle in pending.Where(circle => circle.At - NeutronData.CircleDelay <= now).ToArray())
                {
                    pending.Remove(circle);
                    circles.Add(circle);
                }

                foreach (var circle in circles.Where(circle => circle.At <= now).ToArray())
                {
                    circles.Remove(circle);
                    circleHits += Enumerable.Range(0, 8).Count(slot => slot != user
                        && Vector2.Distance(positions[slot], circle.Center) <= NeutronData.CircleRadius);
                }

                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot == user)
                        continue;
                    held[slot] = NeutronData.Dodge(slot, positions[slot], held[slot], lines, now, circles);
                    positions[slot] = Step(positions[slot], held[slot].Value, (float)(4.6 + random.NextDouble() * 1.4) * 0.2f);
                }
            }
            return (hits, casts.Count, circleHits, circleCount);
        }

        [Theory]
        [InlineData(false, 0)]
        [InlineData(false, 4)]
        [InlineData(true, 0)]
        [InlineData(true, 4)]
        public void Teammates_almost_never_stand_in_a_line_or_circle_when_it_resolves(bool allAlive, int user)
        {
            var hits = 0;
            var pairs = 0;
            var circleHits = 0;
            var circlePairs = 0;
            for (var seed = 0; seed < 60; seed++)
            {
                var result = Simulate(seed, allAlive, user);
                hits += result.Hits;
                pairs += result.Lines * 7;
                circleHits += result.CircleHits;
                circlePairs += result.Circles * 7;
            }

            // 原本的走法在使用者實測的一場（十幾條線）就有 12 人次被打到。這裡要求低於千分之二。
            Assert.True(hits <= pairs * 0.002, $"{hits} 人次被打到（共 {pairs} 人次）");
            // 〔使用者日誌 2026-12-22〕示範時 H2 躲直線躲進第 2 波小圈，第 3 波又有 MT、H1、D2 站在小圈裡：原本完全沒有考慮小圈。
            Assert.True(circleHits <= circlePairs * 0.002, $"小圈 {circleHits} 人次（共 {circlePairs} 人次），直線 {hits} 人次（共 {pairs} 人次）");
        }

        [Fact]
        public void Without_lines_everyone_returns_to_the_anchor()
        {
            for (var slot = 0; slot < 8; slot++)
                Assert.Equal(NeutronData.Anchors[slot], NeutronData.Dodge(slot, new Vector2(90, 90), new Vector2(95, 95), new NeutronLine[0], 10));
        }

        [Fact]
        public void Leaves_a_destination_that_is_about_to_be_hit_by_a_circle()
        {
            // 〔使用者日誌 2026-12-22〕第 2 波：H2 躲直線走到 (105.8,108.3)，小圈在 (106,108)。
            var current = new Vector2(105.8f, 108.34f);
            var circle = new NeutronCircle { Center = new Vector2(106, 108), At = 12.99 };
            var line = new NeutronLine { Origin = new Vector2(111, 97), Heading = (float)(-Math.PI * 0.6), Length = 24, Target = -1, At = 12.2 };
            var destination = NeutronData.Dodge(3, current, current, new[] { line }, 10, new[] { circle });
            Assert.True(Vector2.Distance(destination, circle.Center) > NeutronData.CircleRadius, destination.ToString());
        }

        [Fact]
        public void Waits_for_an_imminent_line_instead_of_walking_into_it()
        {
            // 站在安全的位置；固定站位那邊有一條 0.5 秒後結算的線擋在中間，另一條新的線 2.9 秒後才會打到現在的位置。
            // 這時應該先留在原地，等前一條結算。
            var current = new Vector2(100, 92);
            var blocking = new NeutronLine { Origin = new Vector2(88, 96), Heading = (float)(Math.PI / 2), Length = 24, Target = -1, At = 10.5 };
            var later = new NeutronLine { Origin = new Vector2(100, 86), Heading = 0, Length = 24, Target = -1, At = 12.9 };
            Assert.True(NeutronData.InLine(later, current));
            Assert.False(NeutronData.InLine(blocking, current, 0.8f));
            var destination = NeutronData.Dodge(4, current, null, new[] { blocking, later }, 10.0);
            Assert.False(NeutronData.InLine(blocking, destination, 0.3f));
        }
    }
}
