using Simulant.Core.Environment;
using System;
using System.Linq;
using System.Text;
using Xunit;

namespace Simulant.Tests
{
    public class SoundEffectAvfxTests
    {
        private const string Shatter = "bgcommon/sound/spot_wtr/spot_wtr_n4gw_b3561.scd";
        private const string Original = "sound/vfx/monster9/SE_Vfx_Monster_d1041_sp05.scd";

        private static byte[] Block(string tag, byte[] content) => Encoding.ASCII.GetBytes(tag)
            .Concat(BitConverter.GetBytes(content.Length)).Concat(content).Concat(new byte[(4 - content.Length % 4) % 4]).ToArray();

        private static byte[] Carrier() => Block("oNdB", new byte[4])
            .Concat(Block("mNdS", Encoding.ASCII.GetBytes(Original + "\0"))).Concat(Block("oNdS", new byte[4])).ToArray();

        [Fact]
        public void Replaces_the_sound_without_changing_the_layout()
        {
            var carrier = Carrier();
            var result = SoundEffectAvfx.Build(carrier, Shatter);
            Assert.Equal(carrier.Length, result.Length);
            Assert.Equal(Shatter, Encoding.ASCII.GetString(result, 20, Original.Length + 1).TrimEnd('\0'));
            Assert.Equal(carrier.Skip(12).Take(8), result.Skip(12).Take(8));
            Assert.Equal(carrier.Skip(carrier.Length - 12), result.Skip(carrier.Length - 12));
            Assert.Equal(-1, BitConverter.ToInt32(result, 8));
            // 原本的資料不能被改到（載體來自共用的遊戲資料）。
            Assert.Equal(Carrier(), carrier);
        }

        [Fact]
        public void Rejects_paths_that_do_not_fit()
            => Assert.Throws<InvalidOperationException>(() => SoundEffectAvfx.Build(Carrier(), "bgcommon/" + new string('a', 60) + ".scd"));

        [Fact]
        public void Rejects_carriers_without_a_sound()
            => Assert.Throws<InvalidOperationException>(() => SoundEffectAvfx.Build(new byte[64], Shatter));
    }
}
