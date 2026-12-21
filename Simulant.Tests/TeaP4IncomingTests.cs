using Simulant.Content.U5a.Data;
using Simulant.Simulation.Incoming;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Simulant.Tests
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P4 的首領傷害（繁中服分支新增，2026-12-19；docs/superpowers/specs/2026-12-19-tea-incoming-p2-p4-design.md、實作計畫的 Task 5）：
    /// P4 的招式表和產生器、技能編號、TeaP4 的呼叫點對得上；同一刻結算的範圍怎麼分成首領傷害的命中組；失誤與陣亡的人不扣。
    /// TeaP4 依賴遊戲記憶體，沒有連結進測試專案，呼叫點與開關改讀原始碼檢查（同 TeaP4DataTests 讀舊選項的做法）。
    /// 繁中服分支（2026-12-20，審查修正）：範圍判定與「每一組要扣誰、分攤算幾人」抽成 TeaP4Data 的純函式（ResolveZoneHits、IncomingTakes），
    /// 這裡用情境直接測（一人吃群體斷罪、分攤人數不足、非坦克進加重誅罰、同時被兩個範圍打到、株連有人因受傷加重陣亡）；
    /// 保留五組原始資料的減傷檢查，另驗證實際打法的分攤人數、無敵與換坦時點。
    /// </summary>
    public class TeaP4IncomingTests
    {
        private const int MT = TeaP4Data.MT, ST = TeaP4Data.ST, H1 = TeaP4Data.H1, H2 = TeaP4Data.H2,
            D1 = TeaP4Data.D1, D2 = TeaP4Data.D2, D3 = TeaP4Data.D3, D4 = TeaP4Data.D4;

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
            // 範圍的招式要真的交給首領傷害：RunZones 結算時用 ResolveZoneHits 判定、分組，ApplyHits 用 IncomingTakes 決定每一組要扣誰，
            // 再交給共用的 JudgeHits 扣血；範圍的規則用 TeaP4Data 的 SpreadRule、StackRule（下面的情境測試測的就是 TeaP4 用的同一套）。
            Assert.Matches(@"IncomingGroups\(", source);
            Assert.Matches(@"\bResolveZoneHits\(", source);
            Assert.Matches(@"\bIncomingTakes\(", source);
            Assert.Matches(@"\bJudgeHits\(\s*take\.Sharers\b", source);
            Assert.Matches(@"Rule\s*=\s*SpreadRule\(", source);
            Assert.Matches(@"Rule\s*=\s*StackRule\(", source);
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
        public void Zone_rules_match_the_action_ids()
        {
            // TeaP4Data 不參考 ActionId，技能編號另外寫一份：要和 Enums.cs 相同。
            var actions = ActionIds(File.ReadAllText(FindRepositoryFile("Simulant", "Content", "U5a", "Enums.cs")));
            Assert.Equal(TeaP4Data.GroupGuidanceAction, actions["群體斷罪"]);
            Assert.Equal(TeaP4Data.SolidarityAction, actions["連帶神判"]);
            Assert.Equal(TeaP4Data.BindingAction, actions["株连"]);
            Assert.Equal(TeaP4Data.PunishmentStackAction, actions["加重誅罰_4893"]);
            // 群體斷罪一人吃發動逃逸之罪；連帶神判一人吃、株連少任何一人吃，吃到的人陣亡；其他分攤只有人數不足的失誤。
            var group = TeaP4Data.StackRule(TeaP4Data.GroupGuidanceAction, MT, 4);
            Assert.True(group.SoloPenalty);
            Assert.Equal(0, group.LethalBelow);
            Assert.True(group.Shared);
            Assert.Null(group.Allowed);
            Assert.Equal(2, TeaP4Data.StackRule(TeaP4Data.SolidarityAction, H1, 4).LethalBelow);
            Assert.Equal(7, TeaP4Data.StackRule(TeaP4Data.BindingAction, D4, 7).LethalBelow);
            var punishment = TeaP4Data.StackRule(TeaP4Data.PunishmentStackAction, MT, 2, IsTank);
            Assert.False(punishment.SoloPenalty);
            Assert.Equal(0, punishment.LethalBelow);
            Assert.True(punishment.Allowed(ST));
            Assert.False(punishment.Allowed(H1));
            // 分散：只有中心的人可以被打到，不分攤。
            var spread = TeaP4Data.SpreadRule(18572, D2);
            Assert.False(spread.Shared);
            Assert.True(spread.Allowed(D2));
            Assert.False(spread.Allowed(D1));
            Assert.Equal(0, spread.Minimum);
        }

        [Fact]
        public void Group_guidance_eaten_alone_kills_and_takes_no_incoming()
        {
            // 群體斷罪兩組（MT、D1 的，各需 4 人）：MT 自己吃，其他七人都進 D1 的。
            var zones = new[] { TeaP4Data.StackRule(18573, MT, 4), TeaP4Data.StackRule(18573, D1, 4) };
            var (hits, takes) = Resolve(zones, new[] { new[] { MT }, new[] { ST, H1, H2, D1, D2, D3, D4 } });
            Assert.Equal((TeaP4Data.ZoneFault.Solo, 0), hits.Lethal[MT]);
            Assert.Single(hits.Lethal);
            Assert.Empty(hits.Wrong);
            Assert.Equal(new[] { 0 }, hits.PenaltyZones);   // 逃逸之罪
            Assert.Equal(new[] { 0 }, hits.ShortZones);
            Assert.Equal(new[] { MT, ST, H1, H2, D1, D2, D3, D4 }, hits.Hit);
            // MT 這一下陣亡：不扣首領傷害，但他站在分攤裡一樣算一份（同 TeaPreset.JudgeHits，繁中服分支 2026-12-20 統一）；D1 的那一組七人照七人分。
            Assert.Equal(2, takes.Count);
            Assert.Empty(takes[0].Takers);
            Assert.Equal(new[] { MT }, takes[0].Sharers);
            Assert.Equal(new[] { ST, H1, H2, D1, D2, D3, D4 }, takes[1].Takers);
            Assert.Equal(7, takes[1].ShareCount);
        }

        [Fact]
        public void Short_stacks_are_mistakes_and_take_no_incoming()
        {
            // 群體斷罪只有三人（需要 4 人）：三人都失誤（受傷加重＋傷害降低），不扣首領傷害；另一組五人照五人分。
            var zones = new[] { TeaP4Data.StackRule(18573, MT, 4), TeaP4Data.StackRule(18573, D1, 4) };
            var (hits, takes) = Resolve(zones, new[] { new[] { MT, ST, H1 }, new[] { H2, D1, D2, D3, D4 } });
            Assert.Empty(hits.Lethal);
            Assert.Empty(hits.PenaltyZones);
            Assert.Equal(new[] { 0 }, hits.ShortZones);
            foreach (var slot in new[] { MT, ST, H1 })
                Assert.Equal((TeaP4Data.ZoneFault.Short, 0), hits.Wrong[slot]);
            Assert.Equal(3, hits.Wrong.Count);
            Assert.Empty(takes[0].Takers);
            Assert.Equal(new[] { MT, ST, H1 }, takes[0].Sharers);
            Assert.Equal(new[] { H2, D1, D2, D3, D4 }, takes[1].Takers);
            Assert.Equal(5, takes[1].ShareCount);

            // 連帶神判一人吃：傷害遠超過血量，陣亡（規則 3），不扣首領傷害。
            (hits, takes) = Resolve(new[] { TeaP4Data.StackRule(18530, H1, 4) }, new[] { new[] { H1 } });
            Assert.Equal((TeaP4Data.ZoneFault.TooFew, 0), hits.Lethal[H1]);
            Assert.Empty(hits.PenaltyZones);
            Assert.Empty(takes[0].Takers);

            // 株連少一人：吃到的七人全部陣亡，沒有人扣首領傷害（七人都站在分攤裡，人數照算）。
            (hits, takes) = Resolve(new[] { TeaP4Data.StackRule(18580, D4, 8) }, new[] { new[] { MT, ST, H1, H2, D1, D2, D4 } });
            Assert.Equal(7, hits.Lethal.Count);
            Assert.All(hits.Lethal.Values, fault => Assert.Equal(TeaP4Data.ZoneFault.TooFew, fault.Fault));
            Assert.Empty(takes[0].Takers);
            Assert.Equal(new[] { MT, ST, H1, H2, D1, D2, D4 }, takes[0].Sharers);
        }

        [Fact]
        public void Non_tank_in_the_punishment_stack_takes_a_share_but_no_incoming()
        {
            // 非坦克進加重誅罰：他是失誤（照處罰，不扣首領傷害），但站在分攤裡分走一份，兩位坦克各扣單吃量的 1/3。
            var zone = TeaP4Data.StackRule(TeaP4Data.PunishmentStackAction, MT, 2, IsTank);
            var (hits, takes) = Resolve(new[] { zone }, new[] { new[] { MT, ST, D2 } });
            Assert.Equal((TeaP4Data.ZoneFault.NotAllowed, 0), hits.Wrong[D2]);
            Assert.Single(hits.Wrong);
            Assert.Empty(hits.Lethal);
            var take = Assert.Single(takes);
            Assert.True(take.Shared);
            Assert.Equal(new[] { MT, ST }, take.Takers);
            Assert.Equal(new[] { MT, ST, D2 }, take.Sharers);
            Assert.Equal(3, take.ShareCount);
            // 同一個數字也是 JudgeHits → IncomingHit 用的（扣的人 2、分攤的人 3）。
            Assert.Equal(3, TeaIncomingChoice.ShareCount(TeaP4Data.PunishmentStackAction, true, 2, 3));

            // 只有一位坦克吃（需要 2 人）：人數不足的失誤，不扣首領傷害（第二下身上有受傷加重就陣亡，規則 2）。
            (hits, takes) = Resolve(new[] { TeaP4Data.StackRule(TeaP4Data.PunishmentStackAction, MT, 2, IsTank) }, new[] { new[] { MT } });
            Assert.Equal((TeaP4Data.ZoneFault.Short, 0), hits.Wrong[MT]);
            Assert.Empty(takes[0].Takers);
        }

        [Fact]
        public void Someone_hit_by_two_zones_takes_no_incoming()
        {
            // 個體斷罪（每人一個分散）：H1 站進 D3 的範圍，被自己的和 D3 的打到：失誤（第一個失誤是「被 D3 的打到」），不扣；其他七人各扣自己的一份。
            var zones = Enumerable.Range(0, TeaP4Data.PartySize).Select(slot => TeaP4Data.SpreadRule(18572, slot)).ToArray();
            var participants = Enumerable.Range(0, TeaP4Data.PartySize).Select(slot => new[] { slot }).ToArray();
            participants[D3] = new[] { D3, H1 };
            var (hits, takes) = Resolve(zones, participants);
            Assert.Equal((TeaP4Data.ZoneFault.NotAllowed, D3), hits.Wrong[H1]);
            Assert.Single(hits.Wrong);
            var take = Assert.Single(takes);   // 分散同一招合成一組
            Assert.False(take.Shared);
            Assert.Equal(new[] { MT, ST, H2, D1, D2, D3, D4 }, take.Takers);
            Assert.Equal(1, take.ShareCount);

            // 群體斷罪兩組都進：同時被兩個打到（誰都可以進分攤，所以是「兩個」這一種失誤），兩組都不扣他、但兩組都算他一份。
            var stacks = new[] { TeaP4Data.StackRule(18573, MT, 4), TeaP4Data.StackRule(18573, D1, 4) };
            (hits, takes) = Resolve(stacks, new[] { new[] { MT, ST, H1, H2 }, new[] { H2, D1, D2, D3, D4 } });
            Assert.Equal((TeaP4Data.ZoneFault.Double, -1), hits.Wrong[H2]);
            Assert.Single(hits.Wrong);
            Assert.Equal(new[] { MT, ST, H1 }, takes[0].Takers);
            Assert.Equal(4, takes[0].ShareCount);
            Assert.Equal(new[] { D1, D2, D3, D4 }, takes[1].Takers);
            Assert.Equal(5, takes[1].ShareCount);
        }

        [Fact]
        public void Binding_shared_with_a_rule_two_death_still_counts_the_dying_share()
        {
            // 株連八人都進，D2 身上還有魔法受傷加重（規則 2）：D2 這一下陣亡、不扣，但他站在分攤裡一樣分走一份
            // （同 TeaPreset.JudgeHits、IncomingAfterJudged：判定前在範圍內還活著的人都算〔推論：遊戲的分攤照範圍內的人數分〕）；其他七人各扣單吃量的 1/8。
            // 繁中服分支（2026-12-20，最終審查修正）：以前 P4 不算這一下陣亡的人（各扣 1/7），和 P2、P3 不同。
            var (hits, takes) = Resolve(new[] { TeaP4Data.StackRule(18580, D4, 8) }, new[] { new[] { MT, ST, H1, H2, D1, D2, D3, D4 } }, D2);
            Assert.Empty(hits.Wrong);
            Assert.Empty(hits.Lethal);
            var take = Assert.Single(takes);
            Assert.Equal(new[] { MT, ST, H1, H2, D1, D3, D4 }, take.Takers);
            Assert.Equal(new[] { MT, ST, H1, H2, D1, D2, D3, D4 }, take.Sharers);
            Assert.Equal(8, take.ShareCount);
            // 之前就已陣亡的人（alive 為 false）也不算。
            var later = TeaP4Data.IncomingTakes(hits.Incoming, new HashSet<int>(), new HashSet<int>(), slot => slot != H1 && slot != D2);
            Assert.Equal(6, Assert.Single(later).ShareCount);
            Assert.Empty(TeaP4Data.IncomingTakes(null, new HashSet<int>(), new HashSet<int>(), slot => true));
        }

        [Fact]
        public void All_three_punishments_match_the_swap_and_invulnerability_plan()
        {
            var owners = new[] { MT, ST, MT };
            var solos = new[] { -1, ST, MT };
            for (var round = 0; round < owners.Length; round++)
            {
                var start = TeaP4Data.PunishmentAt[round];
                var tank = owners[round];
                var swap = start + TeaP4Data.PunishmentProvokeDelay;
                Assert.Equal(solos[round], TeaP4Data.SoloTank(round));
                Assert.Equal(tank, TeaP4Data.ExpectedTankAt(start + TeaP4Data.PunishmentBusterCastDelay));
                Assert.Equal(tank, TeaP4Data.ExpectedTankAt(swap - 0.01));
                Assert.Equal(1 - tank, TeaP4Data.ExpectedTankAt(swap));
                Assert.True(swap < start + TeaP4Data.PunishmentBusterDelay);
                foreach (var delay in TeaP4Data.PunishmentStackDelays)
                    Assert.Equal(tank, TeaP4Data.ExpectedTankAt(start + delay));

                var rule = TeaP4Data.StackRule(18579, tank, TeaP4Data.PunishmentMinimum(round, 2));
                var solo = TeaP4Data.ResolveZoneHits(new[] { rule }, new[] { new[] { tank } });
                if (round == 0)
                {
                    Assert.Single(solo.ShortZones);
                    Assert.Empty(TeaP4Data.ResolveZoneHits(new[] { rule }, new[] { new[] { MT, ST } }).ShortZones);
                    continue;
                }
                Assert.Empty(solo.ShortZones);
                Assert.Empty(solo.Wrong);
                Assert.Empty(solo.Lethal);
                Assert.True(TeaP4Data.PunishmentInvulnerabilityDelay < TeaP4Data.PunishmentStackDelays.First());
                Assert.True(TeaP4Data.PunishmentInvulnerabilityDelay + 10 > TeaP4Data.PunishmentBusterDelay + 1);
            }
            Assert.Equal(ST, TeaP4Data.ExpectedTankAt(TeaP4Data.Beta4895At));
            Assert.Equal(MT, TeaP4Data.ExpectedTankAt(TeaP4Data.GrandJudgmentAt[0]));
            Assert.Equal(ST, TeaP4Data.ExpectedTankAt(TeaP4Data.Prison4895At));
        }

        [Fact]
        public void Warrior_opener_keeps_the_original_healing_budget_and_uses_regular_mitigation()
        {
            var source = TeaIncomingData.P4_C;
            var plan = TeaIncomingChoice.PlaybackPlan(source);
            Assert.Equal(source.Heals.Sum(h => h.Amount), plan.Heals.Sum(h => h.Amount), 5);
            Assert.Contains(plan.Heals, h => h.Target == MT && h.Ability == 3570 && h.At == 172.09);
            Assert.Contains(source.Heals, h => h.Target == MT && h.Ability == 3570 && h.At == 176.09);
            Assert.Contains(plan.Statuses, s => s.Target == MT && s.Status == 1191 && s.At == 165);
            Assert.Contains(plan.Statuses, s => s.Target == MT && s.Status == 89 && s.At == 166);
            Assert.Contains(plan.Statuses, s => s.Target == MT && s.Status == 735 && s.At == 169.6);
            Assert.DoesNotContain(plan.Statuses, s => s.Target == MT && s.Status == 89 && s.At == 265.97);
            Assert.Same(TeaIncomingData.P4_A, TeaIncomingChoice.PlaybackPlan(TeaIncomingData.P4_A));
        }

        [Fact]
        public void P4_replaces_recorded_tank_immunities_only_in_punishment_windows()
        {
            foreach (var id in new ushort[] { 82, 409, 810, 811, 3255, 1836 })
            {
                Assert.True(TeaP4Data.ReplacesTankStatus(310.52, id));
                Assert.False(TeaP4Data.ReplacesTankStatus(50, id));
            }
            foreach (var id in new uint[] { 30, 43, 3638, 16152 })
                Assert.True(TeaP4Data.ReplacesTankCast(266.26, id));
            Assert.False(TeaP4Data.ReplacesTankStatus(266.26, 1191));
            Assert.False(TeaP4Data.ReplacesTankCast(266.26, 7531));
        }

        [Fact]
        public void Recorded_plan_covers_both_tanks_before_strategy_overrides()
        {
            // 此測試只鎖定產生器原始資料（舊版三輪都分攤）。實際生存測試改用本輪打法。
            // 一仇的無敵（或保命）要蓋住三下與誅罰後 1 秒〔自訂〕（產生器檔頭〈P4 加重誅罰〉）。這裡檢查五組配置的結果。
            // 門檻〔自訂〕：紀錄裡兩位坦克一起分攤的那幾次，兩人自己身上的魔法減傷乘數在 0.36～0.68 之間〔FF Logs〕，取 0.70。
            const double MaxMultiplier = 0.70;
            foreach (var lineup in TeaIncomingData.Lineups)
            {
                var statuses = lineup.P4.Statuses;
                for (var k = 0; k < TeaP4Data.PunishmentAt.Length; k++)
                {
                    var start = TeaP4Data.PunishmentAt[k];
                    // 第 1 次 MT 是一仇；ST 在第 1 次誅罰讀條時挑釁（PunishmentProvokeDelay），第 2 次是 ST；第 3 次 MT 挑釁回來。
                    var top = k % 2 == 0 ? MT : ST;
                    foreach (var tank in new[] { MT, ST })
                        foreach (var delay in TeaP4Data.PunishmentStackDelays)
                        {
                            var (floor, multiplier) = TankMitigation(statuses, tank, start + delay);
                            Assert.True(floor || multiplier <= MaxMultiplier,
                                $"配置 {lineup.Name} 第 {k + 1} 次加重誅罰（{start + delay:0.00} 秒）{(tank == MT ? "MT" : "ST")} 的魔法減傷乘數 {multiplier:0.00}，沒有保命也沒有足夠的減傷。");
                        }
                    var buster = start + TeaP4Data.PunishmentBusterDelay;
                    if (TankMitigation(statuses, top, start + TeaP4Data.PunishmentStackDelays[0]).Floor)
                        Assert.True(TankMitigation(statuses, top, buster + 0.99).Floor,
                            $"配置 {lineup.Name} 第 {k + 1} 次 {(top == MT ? "MT" : "ST")} 的無敵（保命）沒有蓋到誅罰（{buster:0.00} 秒）後 1 秒。");
                }
            }
        }

        /// <summary>坦克在 at 秒自己身上（不含加在首領身上的）的保命／無敵與魔法減傷乘數。</summary>
        private static (bool Floor, double Multiplier) TankMitigation(IEnumerable<Simulant.Content.U7a.Data.PlannedStatus> statuses, int tank, double at)
        {
            var floor = false;
            var multiplier = 1.0;
            foreach (var status in statuses.Where(s => s.Target == tank && s.At <= at && at < s.At + s.Seconds).GroupBy(s => s.Status).Select(g => g.First()))
            {
                if (!TeaIncomingData.Mitigations.TryGetValue(status.Status, out var entry) || entry.OnSource)
                    continue;
                if (entry.Special != MitigationSpecial.None)
                    floor = true;
                multiplier *= 1 - entry.Magical;
            }
            return (floor, multiplier);
        }

        /// <summary>坦克（MT、ST）。</summary>
        private static bool IsTank(int slot) => slot == MT || slot == ST;

        /// <summary>
        /// 判定一組範圍，再照 TeaP4.ApplyHits 的規則決定每一組要扣誰：這一下陣亡的是致命（Lethal）的人與身上還有同種受傷加重的人（vulnerable，規則 2）；
        /// 失誤的是 Wrong、Lethal 裡的人。這裡所有人一開始都活著。
        /// </summary>
        private static (TeaP4Data.ZoneHits Hits, IReadOnlyList<TeaP4Data.IncomingTake> Takes) Resolve(TeaP4Data.ZoneRule[] zones, int[][] participants,
            params int[] vulnerable)
        {
            var hits = TeaP4Data.ResolveZoneHits(zones, participants);
            var dying = new HashSet<int>(hits.Hit.Where(slot => hits.Lethal.ContainsKey(slot) || vulnerable.Contains(slot)));
            var mistaken = new HashSet<int>(hits.Wrong.Keys.Concat(hits.Lethal.Keys));
            return (hits, TeaP4Data.IncomingTakes(hits.Incoming, mistaken, dying, slot => true));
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
