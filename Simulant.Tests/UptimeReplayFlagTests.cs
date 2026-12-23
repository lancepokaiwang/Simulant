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

        [Fact]
        public void Live_default_is_on()
            => Assert.True(new SimActorBehaviorOptions().UptimePositioning);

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
