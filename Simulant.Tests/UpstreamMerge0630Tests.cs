using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>合併原作者 v0.6.2.0～v0.6.3.0 帶進來、不需要遊戲就能檢查的部分。</summary>
    public sealed class UpstreamMerge0630Tests
    {
        private static readonly Vector2 Center = new Vector2(100, 100);

        // 用編號取形狀：SimPosition 不能當測試參數，否則三筆結果會算成同一個測試，離線驗收會判定漏測
        private static readonly (SimPosition Padded, SimPosition Original, float Padding)[] Shapes =
        {
            (SimPosition.Ellipse(Center, 5, 3, 0.4, 1), SimPosition.Ellipse(Center, 5, 3, 0.4), 1f),
            (SimPosition.Rectangle(Center, 6, 2, 1.1, 0.5f), SimPosition.Rectangle(Center, 6, 2, 1.1), 0.5f),
            (SimPosition.AnnularSector(Center, 10, 2, 4, 0.5, 1), SimPosition.AnnularSector(Center, 10, 2, 4, 0.5), 1f)
        };

        // 內縮後取到的點，往任何方向再走一個邊距都還在原本的範圍裡
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        public void Padding_keeps_samples_away_from_the_edge(int shape)
        {
            var (padded, original, padding) = Shapes[shape];
            var random = new Random(1);
            for (var i = 0; i < 500; i++)
            {
                var point = padded.Sample(random);
                for (var k = 0; k < 16; k++)
                {
                    var angle = k * Math.PI / 8;
                    var edge = point + (padding - 0.01f) * new Vector2((float)Math.Sin(angle), (float)Math.Cos(angle));
                    Assert.True(original.Contains(edge), $"{point} 往 {angle:F2} 走 {padding} 就出界");
                }
            }
        }

        [Fact]
        public void Padding_larger_than_the_shape_is_rejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SimPosition.Ellipse(Center, 5, 3, 0, 3.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => SimPosition.Rectangle(Center, 6, 2, 0, 2.1f));
        }

        // 外掛啟動時逐行解析這個檔，任何一行格式錯誤都會讓額外日誌整個用不了
        [Fact]
        public void Actor_control_table_parses_and_has_no_duplicate_ids()
        {
            using (var stream = typeof(UpstreamMerge0630Tests).Assembly.GetManifestResourceStream("Simulant.Data.ActorControlCategories.tsv"))
            using (var reader = new StreamReader(stream))
            {
                reader.ReadLine();
                var ids = new HashSet<ushort>();
                while (reader.ReadLine() is string line)
                {
                    var fields = line.Split('\t');
                    Assert.Equal(3, fields.Length);
                    Assert.True(ids.Add(ushort.Parse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture)), "重複：" + line);
                    Assert.NotEqual("", fields[1]);
                    Assert.True(double.Parse(fields[2], CultureInfo.InvariantCulture) >= -1); // -1 是沒有統計到
                }
                Assert.True(ids.Count > 800);
            }
        }

        // 原作者改了三個名稱，繁中版自己的副本也用到：名稱可以換，送給客戶端的數值不能變
        [Theory]
        [InlineData("SetCharacterMode", 2)]
        [InlineData("UpdatePetState", 0x104)]
        [InlineData("MonkBeastChakraConsumptionEffect", 0x600)]
        [InlineData("DeathAnimation", 0x0E)]
        [InlineData("SetBattle", 4)]
        public void Renamed_categories_keep_their_values(string name, int expected)
            => Assert.Equal(expected, Convert.ToInt32(typeof(ActorControlCategory).GetField(name, BindingFlags.Public | BindingFlags.Static).GetRawConstantValue()));
    }
}
