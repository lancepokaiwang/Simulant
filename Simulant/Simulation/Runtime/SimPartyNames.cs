using Simulant.Game.FFCS.Client.Game.Character;
using System;
using System.Collections.Generic;

namespace Simulant.Simulation.Runtime
{
    /// <summary>模拟队员采用职能加职业简称，便于辨认点名与走位。</summary>
    internal static class SimPartyNames
    {
        internal static readonly IReadOnlyList<string> Names8 = Array.AsReadOnly(Enum.GetNames(typeof(Role8)));
        internal static readonly IReadOnlyList<string> Names4 = Array.AsReadOnly(Enum.GetNames(typeof(Role4)));
        private static readonly string[] Jobs =
        {
            "冒險者",
            "劍術",
            "格鬥",
            "斧術",
            "槍術",
            "弓箭",
            "幻術",
            "咒術",
            "刻木",
            "鍛鐵",
            "鑄甲",
            "雕金",
            "製革",
            "裁衣",
            "鍊金",
            "烹調",
            "採礦",
            "園藝",
            "捕魚",
            "騎士",
            "武僧",
            "戰士",
            "龍騎",
            "詩人",
            "白魔",
            "黑魔",
            "秘術",
            "召喚",
            "學者",
            "雙劍",
            "忍者",
            "機工",
            "黑騎",
            "占星",
            "武士",
            "赤魔",
            "青魔",
            "絕槍",
            "舞者",
            "釤鐮",
            "賢者",
            "蝰蛇",
            "繪靈"
        };

        internal static string Get(int partyIndex, Job job, int partySize = 8)
        {
            var roles = partySize == 4 ? Names4 : Names8;
            if (partyIndex < 1 || partyIndex > roles.Count)
                throw new ArgumentOutOfRangeException(nameof(partyIndex), $"模擬職能序號必須在 1 至 {roles.Count} 之間。");

            if ((byte)job >= Jobs.Length)
                throw new ArgumentOutOfRangeException(nameof(job), "尚未定義該職業的中文簡稱。");

            return roles[partyIndex - 1] + Jobs[(byte)job];
        }
    }
}
