using Simulant.UI;
using System.Linq;
using Xunit;

namespace Simulant.Tests
{
    // 繁中服分支（2026-12-15，使用者要求）：選擇階段的清單裡，場地與測試項目預設隱藏，按住 Alt 才列出。
    public class PhaseListFilterTests
    {
        private static readonly string[] Items = { "P1 場地", "P2 場地", "P1 完整", "全程", "工具：轉場演出測試", "P5 完整" };

        private static bool Hidden(string item) => item.EndsWith("場地") || item.StartsWith("工具");

        [Fact]
        public void Hidden_items_are_left_out_by_default()
        {
            var visible = PhaseListFilter.Visible(Items, Hidden, showHidden: false, keep: null);
            Assert.Equal(new[] { "P1 完整", "全程", "P5 完整" }, visible);
        }

        [Fact]
        public void Holding_alt_lists_everything_in_the_original_order()
        {
            var visible = PhaseListFilter.Visible(Items, Hidden, showHidden: true, keep: null);
            Assert.Equal(Items, visible);
        }

        [Fact]
        public void The_selected_item_stays_listed_even_when_it_is_hidden()
        {
            var visible = PhaseListFilter.Visible(Items, Hidden, showHidden: false, keep: "工具：轉場演出測試");
            Assert.Equal(new[] { "P1 完整", "全程", "工具：轉場演出測試", "P5 完整" }, visible);
        }

        [Fact]
        public void A_territory_with_only_hidden_items_lists_them_all()
        {
            var arenas = new[] { "P1 場地", "P2 場地" };
            Assert.Equal(arenas, PhaseListFilter.Visible(arenas, Hidden, showHidden: false, keep: null));
        }

        [Fact]
        public void An_empty_list_stays_empty()
        {
            Assert.Empty(PhaseListFilter.Visible(new string[0], Hidden, showHidden: false, keep: null));
        }

        [Fact]
        public void The_first_visible_item_is_the_default_selection()
        {
            Assert.Equal("P1 完整", PhaseListFilter.DefaultSelection(Items, Hidden));
            Assert.Equal("P1 場地", PhaseListFilter.DefaultSelection(new[] { "P1 場地", "P2 場地" }, Hidden));
            Assert.Null(PhaseListFilter.DefaultSelection(new string[0], Hidden));
            Assert.True(Items.Contains(PhaseListFilter.DefaultSelection(Items, Hidden)));
        }
    }
}
