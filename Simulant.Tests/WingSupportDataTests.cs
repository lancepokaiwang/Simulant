// 繁中服分支新增（2026-12-16）：P5 復樂園（光與暗的孤翼）隊友支援的資料測試。
using System;
using System.Linq;
using Simulant.Content.U7a.Data;
using Xunit;

namespace Simulant.Tests {
  public class WingSupportDataTests {
    private static readonly IncomingPhase P5 = FruIncomingData.P5;

    private static double HitStart(int hit) => P5.HitStarts[hit - 1];

    [Fact]
    public void The_two_wing_rounds_are_hits_3_and_13() {
      // 〔FF Logs〕光與暗的孤翼 扇形 56.77／60.38／174.23／177.75 秒（P52复乐园 的註解）。
      Assert.Equal(56.77, HitStart(WingSupportData.FirstRoundHit), 2);
      Assert.Equal(174.23, HitStart(WingSupportData.SecondRoundHit), 2);
    }

    [Fact]
    public void Each_round_has_one_tank_who_used_an_invulnerability_in_the_log() {
      Assert.Equal(2, WingSupportData.Invulns.Length);
      foreach (var invuln in WingSupportData.Invulns) {
        Assert.Contains(P5.Statuses, s => s.Source == invuln.Tank && s.Target == invuln.Tank && s.Status == invuln.Status
          && Math.Abs(s.At - invuln.At) < 0.005);
        var special = FruIncomingData.Mitigations[invuln.Status].Special;
        Assert.NotEqual(MitigationSpecialNone, special);
      }
      Assert.Contains(WingSupportData.Invulns, i => i.Tank == 1 && i.Hit == WingSupportData.FirstRoundHit && i.Status == 82);    // ST 神聖領域
      Assert.Contains(WingSupportData.Invulns, i => i.Tank == 0 && i.Hit == WingSupportData.SecondRoundHit && i.Status == 810); // MT 行屍走肉
    }

    private static readonly Simulant.Simulation.Incoming.MitigationSpecial MitigationSpecialNone = Simulant.Simulation.Incoming.MitigationSpecial.None;

    [Fact]
    public void Every_support_item_is_what_that_tank_got_from_a_teammate_in_the_other_round() {
      Assert.NotEmpty(WingSupportData.Items);
      foreach (var item in WingSupportData.Items) {
        Assert.NotEqual(item.Tank, item.Source);
        var copiedAt = HitStart(item.CopiedFromHit) + item.Offset;
        Assert.True(P5.Statuses.Any(s => s.Source == item.Source && s.Target == item.Tank && s.Status == item.Status
            && Math.Abs(s.Seconds - item.Seconds) < 0.05 && Math.Abs(s.Shield - item.Shield) < 0.5 && Math.Abs(s.At - copiedAt) < 0.015),
          $"紀錄裡找不到 {item.Source} → {item.Tank} 狀態 {item.Status}（{copiedAt:0.00} 秒）。");
      }
    }

    [Fact]
    public void Support_goes_to_the_invulnerable_tank_in_its_round_and_copies_the_other_round() {
      foreach (var item in WingSupportData.Items) {
        Assert.Contains(WingSupportData.Invulns, i => i.Tank == item.Tank && i.Hit == item.Hit);
        Assert.NotEqual(item.Hit, item.CopiedFromHit);
      }
      Assert.Contains(WingSupportData.Items, i => i.Tank == 1 && i.Hit == WingSupportData.FirstRoundHit);
      Assert.Contains(WingSupportData.Items, i => i.Tank == 0 && i.Hit == WingSupportData.SecondRoundHit);
    }

    [Fact]
    public void Every_support_status_actually_mitigates_or_shields() {
      foreach (var item in WingSupportData.Items) {
        if (item.Shield > 0)
          Assert.True(FruIncomingData.ShieldSize.ContainsKey(item.Status), $"狀態 {item.Status} 不在護盾表。");
        else
          Assert.True(FruIncomingData.Mitigations.ContainsKey(item.Status), $"狀態 {item.Status} 不在減傷表。");
      }
    }

    [Fact]
    public void Planned_support_is_anchored_to_the_wing_hit_of_its_own_round() {
      foreach (var item in WingSupportData.Items) {
        var planned = WingSupportData.ToPlanned(item, P5.HitStarts);
        Assert.Equal(item.Hit, planned.Anchor.Hit);
        Assert.Equal(item.Offset, planned.Anchor.Offset, 6);
        Assert.Equal(HitStart(item.Hit) + item.Offset, planned.At, 6);
        Assert.Equal(item.Source, planned.Source);
        Assert.Equal(item.Tank, planned.Target);
        Assert.Equal(item.Status, planned.Status);
        Assert.Equal(0, planned.Buster);
      }
    }

    [Fact]
    public void First_round_support_for_the_st_is_up_before_the_first_wing_hit() {
      // 使用者回報（2026-12-16）：第一下連線就要有減傷；只有神祝禱（紀錄裡在第一下之後 0.40 秒）留到第二下之前。
      var st = WingSupportData.Items.Where(i => i.Tank == 1 && i.Hit == WingSupportData.FirstRoundHit).ToList();
      Assert.Contains(st, i => i.Status == 2682 && i.Offset < 0); // 獻奉
      Assert.Contains(st, i => i.Status == 1178 && i.Offset < 0); // 至黑之夜
      Assert.Contains(st, i => i.Status == 2708 && i.Offset < 0); // 水流幕
      var benison = Assert.Single(st, i => i.Status == 1218);    // 神祝禱
      Assert.True(benison.Offset > 0 && benison.Offset < HitStart(4) - HitStart(3));
    }
  }
}
