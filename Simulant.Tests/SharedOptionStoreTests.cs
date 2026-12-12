using Simulant.Core;
using System.Collections.Generic;
using Xunit;

namespace Simulant.Tests
{
    // 同一個副本裡各預設共用的選項值（繁中服分支新增）。
    public class SharedOptionStoreTests
    {
        private static KeyValuePair<string, string> Pair(string key, string value) => new KeyValuePair<string, string>(key, value);

        [Fact]
        public void Value_saved_in_one_preset_is_found_for_the_same_option_in_the_same_territory()
        {
            var shared = new List<SharedOptionConfiguration>();
            var key = SharedOptionStore.Key("PlayerSlot", "ComboBoxOption`1[Role8]", "自身職能");

            Assert.True(SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "ST") }));

            Assert.Equal("ST", SharedOptionStore.Find(shared, 1296, key));
        }

        [Fact]
        public void Other_territories_do_not_see_the_value()
        {
            var shared = new List<SharedOptionConfiguration>();
            var key = SharedOptionStore.Key("PlayerSlot", "ComboBoxOption`1[Role8]", "自身職能");
            SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "ST") });

            Assert.Null(SharedOptionStore.Find(shared, 1238, key));
        }

        [Fact]
        public void Same_property_name_with_a_different_type_or_label_is_a_different_setting()
        {
            var shared = new List<SharedOptionConfiguration>();
            SharedOptionStore.Update(shared, 1296, new[] { Pair(SharedOptionStore.Key("Tanks", "ComboBoxOption`1[A]", "坦克"), "Swap") });

            Assert.Null(SharedOptionStore.Find(shared, 1296, SharedOptionStore.Key("Tanks", "ComboBoxOption`1[B]", "坦克")));
            Assert.Null(SharedOptionStore.Find(shared, 1296, SharedOptionStore.Key("Tanks", "ComboBoxOption`1[A]", "另一種說明")));
        }

        [Fact]
        public void Update_overwrites_the_previous_choice_and_reports_whether_anything_changed()
        {
            var shared = new List<SharedOptionConfiguration>();
            var key = SharedOptionStore.Key("Countdown", "IntegerOption", "倒數");
            SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "5") });

            Assert.False(SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "5") }));
            Assert.True(SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "10") }));
            Assert.Equal("10", SharedOptionStore.Find(shared, 1296, key));
            Assert.Single(shared);
        }

        [Fact]
        public void Options_without_a_key_or_value_are_skipped()
        {
            var shared = new List<SharedOptionConfiguration>();

            Assert.False(SharedOptionStore.Update(shared, 1296, new[] { Pair(null, "x"), Pair("label-only", null) }));
            Assert.Empty(shared);
        }

        [Fact]
        public void Copy_is_independent_of_the_original()
        {
            var shared = new List<SharedOptionConfiguration>();
            var key = SharedOptionStore.Key("DemoMode", "CheckBoxOption", "示範（旁觀）");
            SharedOptionStore.Update(shared, 1296, new[] { Pair(key, "True") });

            var copy = SharedOptionStore.Copy(shared);
            SharedOptionStore.Update(copy, 1296, new[] { Pair(key, "False") });

            Assert.Equal("True", SharedOptionStore.Find(shared, 1296, key));
        }
    }
}
