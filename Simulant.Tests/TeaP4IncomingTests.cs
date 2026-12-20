using Simulant.Content.U5a.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕亞 P4 的首領傷害（繁中服分支新增，2026-12-19；docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md、實作計畫的 Task 5）：
    /// P4 的招式表和產生器、技能編號、TeaP4 的呼叫點對得上；同一刻結算的範圍怎麼分成首領傷害的命中組；失誤與陣亡的人不扣。
    /// TeaP4 依賴遊戲記憶體，沒有連結進測試專案，呼叫點與開關改讀原始碼檢查（同 TeaP4DataTests 讀舊選項的做法）。
    /// </summary>
    public class TeaP4IncomingTests
    {
        [Fact]
        public void P4_incoming_abilities_match_the_generator()
        {
            // 產生器的 P4_NAMES 是「P4 處理成功時會打到人的招式」〔FF Logs〕，EXCLUDED_P4 是不收的（失誤才會打到、0 傷害）。
            var generator = File.ReadAllText(FindRepositoryFile("tools", "fflogs", "gen_tea_incoming.py"));
            var p4 = PythonDictKeys(generator, "P4_NAMES");
            var excluded = PythonDictKeys(generator, "EXCLUDED_P4");
            Assert.NotEmpty(p4);
            var ids = TeaP4Data.IncomingAbilities.Select(ability => ability.Id).ToArray();
            Assert.Equal(ids.Length, ids.Distinct().Count());
            Assert.Equal(p4.OrderBy(id => id), ids.OrderBy(id => id));
            Assert.Empty(ids.Intersect(excluded));
            // 誓約神判：P4 這一招幾乎 0 傷害，資料裡的 18531 是 P3 的值，P4 不能扣。
            Assert.Contains(18531u, excluded);
            Assert.DoesNotContain(18531u, ids);
            foreach (var ability in TeaP4Data.IncomingAbilities)
            {
                Assert.True(TeaIncomingData.Abilities.TryGetValue(ability.Id, out var data), $"{ability.Name}（{ability.Id}）不在招式表。");
                Assert.True(data.NonTank > 0 && data.Tank > 0, $"{ability.Name} 的比例要大於 0。");
                Assert.True(TeaIncomingData.Names.ContainsKey(ability.Id), $"{ability.Name} 沒有中文名稱。");
                // 分攤的資料是一個人單吃的量：標記要和資料的 SharedAbilities 一致，否則每人會吃到整份（例如株連約 10 倍血量）。
                Assert.Equal(TeaIncomingData.SharedAbilities.Contains(ability.Id), ability.Shared);
                Assert.True(TeaP4Data.IsIncomingAbility(ability.Id));
            }
            Assert.False(TeaP4Data.IsIncomingAbility(18531));
            Assert.False(TeaP4Data.IsIncomingAbility(0));
        }

        [Fact]
        public void P4_incoming_ability_names_are_the_action_ids()
        {
            // Name 是 Enums.cs 的 ActionId 名稱，呼叫點用 ActionId.Name 傳給首領傷害；編號要和招式表的鍵相同。
            var actions = ActionIds(File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Enums.cs")));
            foreach (var ability in TeaP4Data.IncomingAbilities)
            {
                Assert.True(actions.TryGetValue(ability.Name, out var value), $"Enums.cs 的 ActionId 沒有 {ability.Name}。");
                Assert.Equal(ability.Id, value);
            }
        }

        [Fact]
        public void Every_P4_incoming_ability_has_a_call_site()
        {
            var source = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaP4.cs"));
            foreach (var ability in TeaP4Data.IncomingAbilities)
            {
                var name = Regex.Escape(ability.Name);
                // 分攤：StackZone（RunZones 結算時一個範圍一組，照人數分）；其他：分散 SpreadZone、普攻 IncomingAutoAttack、單體 SingleIncoming（交給 ApplyHits）。
                var pattern = ability.Shared
                    ? $@"\bStackZone\([^;]*?ActionId\.{name}\b"
                    : $@"\b(?:SpreadZone|IncomingAutoAttack|SingleIncoming)\([^;]*?ActionId\.{name}\b";
                Assert.True(Regex.IsMatch(source, pattern), $"{ability.Name}（{ability.Id}）在 TeaP4.cs 沒有{(ability.Shared ? "分攤（StackZone）" : "")}的首領傷害呼叫點。");
            }
            // 範圍的招式要真的交給首領傷害：RunZones 結算時分組、ApplyHits 用共用的 JudgeHits 扣血。
            Assert.Matches(@"IncomingGroups\(", source);
            Assert.Matches(@"\bJudgeHits\(", source);
            // 誓約神判 P4 不扣。
            Assert.DoesNotMatch(@"\b(?:StackZone|SpreadZone|IncomingAutoAttack|SingleIncoming|JudgeHits|IncomingHit)\([^;]*?ActionId\.誓約神判\b", source);
        }

        [Fact]
        public void P4_preset_starts_and_stops_incoming()
        {
            var source = File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Presets", "TeaP4.cs"));
            // 選項（單獨練習 P4 也能用）與勾選時固定的職業、血量上限。
            Assert.Matches(@"\bIncomingOption\(\)", source);
            Assert.Matches(@"\bIncomingLineupOption\(\)", source);
            Assert.Matches(@"override\s+IReadOnlyList<AutoRole>\s+PartyRoles\s*=>\s*IncomingPartyRoles\(\)", source);
            Assert.Matches(@"override\s+IReadOnlyList<uint>\s+PartyMaxHp\s*=>\s*IncomingPartyMaxHp\(\)", source);
            Assert.Matches(@"override\s+SimActor\s+IncomingBoss\s*=>\s*Boss\(\)", source);
            // 段落只在勾選時、在第 0 秒的「設定：」節點開始（從中途開始也會執行；不能放在 BeforeMainTimeline，全程會提早執行它）。
            Assert.Matches(@"if\s*\(IncomingActive\)\s*Setup\(timeline,\s*0,\s*\(\)\s*=>\s*StartIncoming\(TeaIncomingSegment\.P4,\s*TeaIncomingChoice\.Cut\(TeaIncomingSegment\.P4,\s*StartSectionTime\)\)", source);
            var before = Regex.Match(source, @"protected override void BeforeMainTimeline\(\)\s*\{(?<body>.*?)\n        \}", RegexOptions.Singleline);
            Assert.True(before.Success);
            Assert.DoesNotContain("StartIncoming", before.Groups["body"].Value);
            // 停止：單獨練習時 OnStop 關（串接時不關，由全程最後關）；打倒首領（最後一個階段）時關。
            var stop = Regex.Match(source, @"protected override void OnStop\(\)\s*\{(?<body>.*?)\n        \}", RegexOptions.Singleline);
            Assert.True(stop.Success);
            Assert.Contains("StopIncomingOnEnd();", stop.Groups["body"].Value);
            var defeated = Regex.Match(source, @"private void Defeated\(\)\s*\{(?<body>.*?)\n        \}", RegexOptions.Singleline);
            Assert.True(defeated.Success);
            Assert.Contains("StopIncoming();", defeated.Groups["body"].Value);
        }

        [Fact]
        public void Spreads_merge_and_stacks_stay_separate()
        {
            var groups = TeaP4Data.IncomingGroups(new[]
            {
                // 個體斷罪（分散）：每人一個範圍，合成一組；重複的人只算一次。
                (18572u, new[] { 2 }, false), (18572u, new[] { 0, 5 }, false), (18572u, new[] { 5 }, false),
                // 群體斷罪（分攤）：兩組各一次。
                (18573u, new[] { 0, 1, 2, 3 }, true), (18573u, new[] { 4, 5, 6, 7, 6 }, true),
                // 招式 0、不扣的招式（誓約神判）、沒有打到人的範圍不收。
                (0u, new[] { 1 }, false), (18531u, new[] { 1, 2 }, false), (18580u, new int[0], true), (18528u, (int[])null, false),
            });
            Assert.Equal(3, groups.Count);
            Assert.Equal(18572u, groups[0].Id);
            Assert.False(groups[0].Shared);
            Assert.Equal(new[] { 2, 0, 5 }, groups[0].Slots);
            Assert.Equal(18573u, groups[1].Id);
            Assert.True(groups[1].Shared);
            Assert.Equal(new[] { 0, 1, 2, 3 }, groups[1].Slots);
            Assert.Equal(18573u, groups[2].Id);
            Assert.True(groups[2].Shared);
            Assert.Equal(new[] { 4, 5, 6, 7 }, groups[2].Slots);
            Assert.Empty(TeaP4Data.IncomingGroups(new (uint, int[], bool)[0]));
        }

        [Fact]
        public void Mistakes_and_deaths_take_no_incoming()
        {
            var dying = new HashSet<int> { 3 };
            var mistaken = new HashSet<int> { 5 };
            // 處理成功的人扣；失誤被打到的照處罰、不扣；這一下就陣亡的不扣（同一下不重複扣血）。
            Assert.True(TeaP4Data.TakesIncoming(0, dying, mistaken));
            Assert.False(TeaP4Data.TakesIncoming(5, dying, mistaken));
            Assert.False(TeaP4Data.TakesIncoming(3, dying, mistaken));
            // 分攤的人數：失誤被打到的也站在分攤裡，分走一份；這一下陣亡的不算。
            Assert.True(TeaP4Data.SharesIncoming(0, dying));
            Assert.True(TeaP4Data.SharesIncoming(5, dying));
            Assert.False(TeaP4Data.SharesIncoming(3, dying));
        }

        /// <summary>Python 字典（產生器的 NAME = { 編號: '說明', … }）的鍵。</summary>
        private static uint[] PythonDictKeys(string source, string name)
        {
            var match = Regex.Match(source, @"^" + Regex.Escape(name) + @"\s*=\s*\{(?<body>[^}]*)\}", RegexOptions.Multiline);
            Assert.True(match.Success, $"產生器裡找不到 {name}。");
            return Regex.Matches(match.Groups["body"].Value, @"(?:^|[{,\s])(?<id>\d{4,6})\s*:", RegexOptions.Multiline).Cast<Match>()
                .Select(key => uint.Parse(key.Groups["id"].Value)).ToArray();
        }

        /// <summary>Enums.cs 的 ActionId：名稱 → 編號。</summary>
        private static Dictionary<string, uint> ActionIds(string source)
        {
            var block = Regex.Match(source, @"enum\s+ActionId\s*:\s*uint\s*\{(?<body>.*?)\n    \}", RegexOptions.Singleline);
            Assert.True(block.Success, "Enums.cs 裡找不到 ActionId。");
            var result = new Dictionary<string, uint>();
            foreach (Match entry in Regex.Matches(block.Groups["body"].Value, @"^\s*(?<name>\w+)\s*=\s*(?<value>0x[0-9A-Fa-f]+|\d+)\s*,", RegexOptions.Multiline))
            {
                var text = entry.Groups["value"].Value;
                result[entry.Groups["name"].Value] = text.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? Convert.ToUInt32(text.Substring(2), 16) : uint.Parse(text);
            }
            return result;
        }

        /// <summary>往上找版本庫裡的檔案（同 TeaP4DataTests.FindRepositoryFile）。</summary>
        private static string FindRepositoryFile(params string[] parts)
        {
            var relative = Path.Combine(parts);
            var starts = new List<string> { AppDomain.CurrentDomain.BaseDirectory, Directory.GetCurrentDirectory() };
            var codeBase = typeof(TeaP4IncomingTests).Assembly.CodeBase;
            if (Uri.TryCreate(codeBase, UriKind.Absolute, out var uri) && uri.IsFile)
                starts.Insert(0, Path.GetDirectoryName(uri.LocalPath));
            foreach (var start in starts.Where(start => !string.IsNullOrEmpty(start)))
            {
                for (var directory = new DirectoryInfo(start); directory != null; directory = directory.Parent)
                {
                    var candidate = Path.Combine(directory.FullName, relative);
                    if (File.Exists(candidate))
                        return candidate;
                }
            }
            throw new FileNotFoundException("往上找不到版本庫裡的檔案。", relative);
        }
    }
}
