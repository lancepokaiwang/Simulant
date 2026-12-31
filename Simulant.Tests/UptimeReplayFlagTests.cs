using Simulant.Simulation.Runtime;
using System.IO;
using System.Xml.Serialization;
using Xunit;

namespace Simulant.Tests
{
    public sealed class UptimeReplayFlagTests
    {
        [Theory]
        [InlineData("attack=True;idleRadius=3;routeAngle=30;delayArrival=True", false)] // 舊檔
        [InlineData("attack=True;uptime=1", true)]
        [InlineData("uptime=0", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        [InlineData("uptime", false)]
        public void Reads_flag(string header, bool expected)
            => Assert.Equal(expected, SimActorBehaviorOptions.ParseUptime(header));

        [Theory]
        [InlineData("attack=True;uptime=1", false)] // 加入連線距離判定以前的紀錄
        [InlineData("attack=True;uptime=1;tether=1", true)]
        [InlineData("tether=0", false)]
        [InlineData("", false)]
        [InlineData(null, false)]
        public void Reads_light_tether_flag(string header, bool expected)
            => Assert.Equal(expected, SimActorBehaviorOptions.ParseLightTether(header));

        [Theory]
        [InlineData("uptime=1;tether=1", false)] // 加入血量差檢查以前的紀錄
        [InlineData("uptime=1;tether=1;morn=1", true)]
        [InlineData("morn=0", false)]
        [InlineData(null, false)]
        public void Reads_morn_afah_flag(string header, bool expected)
            => Assert.Equal(expected, SimActorBehaviorOptions.ParseMornAfahHpCheck(header));

        [Theory]
        [InlineData("tether=1;morn=1", false)] // 地火光暗改成隨機以前的紀錄
        [InlineData("tether=1;morn=1;exa=1", true)]
        [InlineData(null, false)]
        public void Reads_exaflare_flag(string header, bool expected)
            => Assert.Equal(expected, SimActorBehaviorOptions.ParseRandomExaflareLight(header));

        [Fact]
        public void Live_default_is_on()
        {
            Assert.True(new SimActorBehaviorOptions().UptimePositioning);
            Assert.True(new SimActorBehaviorOptions().LightTetherRange);
            Assert.True(new SimActorBehaviorOptions().MornAfahHpCheck);
            Assert.True(new SimActorBehaviorOptions().RandomExaflareLight);
        }

        /// <summary>設定檔用 XmlSerializer：旗標不寫入，讀回既有設定仍是開啟。</summary>
        [Fact]
        public void Flag_stays_out_of_config_file()
        {
            var serializer = new XmlSerializer(typeof(SimActorBehaviorOptions));
            var writer = new StringWriter();
            serializer.Serialize(writer, new SimActorBehaviorOptions { UptimePositioning = false });
            var xml = writer.ToString();

            Assert.DoesNotContain("Uptime", xml);
            var loaded = (SimActorBehaviorOptions)serializer.Deserialize(new StringReader(xml));
            Assert.True(loaded.UptimePositioning);
        }
    }
}
