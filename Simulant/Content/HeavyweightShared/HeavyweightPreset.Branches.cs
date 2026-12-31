using Simulant.Simulation.Options;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Simulant.Content.HeavyweightShared
{
    // 繁中服分支：把隨機的部分做成選項。一律先照原樣抽，選了才蓋掉，沒有固定時結果和沒有選項一樣。
    internal abstract partial class HeavyweightPreset<TScene>
    {
        // 同副本裡屬性與文字相同的選項原本會共用同一個值。隨機分支各段各自記：同樣的文字在不同段落可能是不同的結果，數量也可能不同。
        protected HeavyweightPreset()
        {
            foreach (var option in Options.Where(item => item.StartsRandom))
                option.LinkedKey = $"branch/{GetType().Name}/{option.PropertyName}";
        }

        /// <summary>隨機分支的選項。0 是隨機，之後依序是各種結果。</summary>
        protected static ComboBoxOption<int> Branch(string property, string label, params string[] results)
            => BranchOption(property, label, results, "固定後，前半、後半與整場練習到這一段時也會照這個選項。");

        /// <summary>前面的段落已經決定、只有單獨練習這一段時才能選的分支。</summary>
        protected static ComboBoxOption<int> SoloBranch(string property, string label, params string[] results)
            => BranchOption(property, label + "（只影響單項練習）", results, "連續練習時由前面的段落決定；前半、後半或整場從這一段開始時是隨機。");

        private static ComboBoxOption<int> BranchOption(string property, string label, string[] results, string hint)
            => new ComboBoxOption<int>(property, label, 0, new[] { (0, "隨機") }.Concat(results.Select((name, i) => (i + 1, name))).ToArray(), hint);

        protected static int Fix(int choice, int rolled) => choice > 0 ? choice - 1 : rolled;
        /// <summary>兩種結果的分支，第一個選項是 true。</summary>
        protected static bool Fix(int choice, bool rolled) => choice > 0 ? choice == 1 : rolled;

        /// <summary>「坦克與補師是不是這一組」的分支，選項寫成自己是不是這一組。</summary>
        protected bool FixMine(int choice, bool supportRolled) => choice > 0 ? (choice == 1) == (Self < 4) : supportRolled;

        /// <summary>讓 <paramref name="index"/> 拿到選的結果，和原本拿到的人交換。</summary>
        protected static void FixOwn(int choice, int[] values, int index) => Trade(choice, values, index, choice - 1);

        /// <summary>同上，結果不是從 0 開始編號時用。</summary>
        protected static void Trade(int choice, int[] values, int index, int wanted)
        {
            if (choice <= 0 || values[index] == wanted)
                return;
            var other = Array.IndexOf(values, wanted);
            (values[index], values[other]) = (values[other], values[index]);
        }

        /// <summary>點名的順序：1 是能點就點我，2 是不點我，其他人的順序不變。</summary>
        protected IEnumerable<int> Prefer(int choice, IEnumerable<int> order)
            => choice == 1 ? order.OrderByDescending(slot => slot == Self) : choice == 2 ? order.OrderBy(slot => slot == Self) : order;
    }
}
