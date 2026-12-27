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
            "冒险者",
            "剑术",
            "格斗",
            "斧术",
            "枪术",
            "弓箭",
            "幻术",
            "咒术",
            "刻木",
            "锻铁",
            "铸甲",
            "雕金",
            "制革",
            "裁衣",
            "炼金",
            "烹调",
            "采矿",
            "园艺",
            "捕鱼",
            "骑士",
            "武僧",
            "战士",
            "龙骑",
            "诗人",
            "白魔",
            "黑魔",
            "秘术",
            "召唤",
            "学者",
            "双剑",
            "忍者",
            "机工",
            "黑骑",
            "占星",
            "武士",
            "赤魔",
            "青魔",
            "绝枪",
            "舞者",
            "钐镰",
            "贤者",
            "蝰蛇",
            "绘灵"
        };

        // 繁中服客户端的字体缺少部分简体字，会显示为“=”。读取繁体中文数据时改用繁体简称，顺序与上表一致。
        private static readonly string[] JobsTraditional =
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
            "暗騎",
            "占星",
            "武士",
            "赤魔",
            "青魔",
            "絕槍",
            "舞者",
            "奪魂",
            "賢者",
            "毒蛇",
            "繪靈"
        };

        internal static string Get(int partyIndex, Job job, int partySize = 8)
        {
            var roles = partySize == 4 ? Names4 : Names8;
            if (partyIndex < 1 || partyIndex > roles.Count)
                throw new ArgumentOutOfRangeException(nameof(partyIndex), $"模擬職能序號必須在 1 至 {roles.Count} 之間。");

            if ((byte)job >= Jobs.Length)
                throw new ArgumentOutOfRangeException(nameof(job), "尚未定義該職業的中文簡稱。");

            var language = Simulant.Game.Data.GameDataService.Instance?.Language;
            var traditional = language == Lumina.Data.Language.TraditionalChinese || language == Lumina.Data.Language.ChineseTraditional;
            if (traditional)
                return roles[partyIndex - 1] + JobsTraditional[(byte)job];

            // 繁中服分支（2026-12-27，使用者回報國際服上隊員名字缺字）：國際服的字型沒有大部分簡體字，
            // 繁體簡稱只缺「鍊、黑、絕」三個字，改用字型裡有的日文字形。只有讀簡體中文資料時才用簡體簡稱。
            var international = language == Lumina.Data.Language.Japanese || language == Lumina.Data.Language.English
                || language == Lumina.Data.Language.German || language == Lumina.Data.Language.French;
            var name = international
                ? JobsTraditional[(byte)job].Replace('鍊', '錬').Replace('黑', '黒').Replace('絕', '絶')
                : Jobs[(byte)job];
            return roles[partyIndex - 1] + name;
        }
    }
}
