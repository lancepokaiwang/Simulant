using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>死刑頭上標記編號對照測試（來源〔FF Logs〕9 場公開紀錄）。</summary>
    public class HeadMarkerDataTests
    {
        [Fact]
        public void Marker_ids_match_the_logs()
        {
            Assert.Equal(218u, HeadMarkerData.TankBuster);
            Assert.Equal(259u, HeadMarkerData.BlackHalo);
        }
    }
}
