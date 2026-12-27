using Simulant.Content.U6b.ActionDefs;
using Simulant.Content.U6b.Presets;
using Simulant.Content.U6b.StatusDefs;
using Simulant.Simulation.Checks;
using Simulant.Simulation.Runtime;
using System.Linq;
using System.Numerics;

namespace Simulant.Content.U6b.Mechanics
{
    /// <summary>你好世界和德尔塔共用的单对实线。异味结束后两端各有一份回归方程，断线或超时只结算一次。</summary>
    internal static class 回归方程
    {
        internal static void Activate(U6bPreset preset, SimTether line, StatusDef regression, string name, string vulnerabilitySource)
        {
            var scene = preset.Scene;
            var near = line.Id == 200;
            line.Apply(near ? 224u : 225u);
            line.Source.SetStatus(regression);
            line.Target.SetStatus(regression.OnExpire(_ => Resolve(true)));

            // 激活时立即初检。你好世界末轮近线已在分摊点，须留出 1 秒让补丁易伤消失。
            preset.Poll(0.1, CheckDistance, name + "距離判定");

            bool CheckDistance()
            {
                if (!line.IsActive)
                    return false;

                var distance = Vector2.DistanceSquared(line.Source.JudgementPosition, line.Target.JudgementPosition);
                if ((distance < 9 * 9) != near)
                    return true;

                line.Source.RemoveStatus(regression);
                line.Target.RemoveStatus(regression);
                Resolve(false);
                return false;
            }

            void Resolve(bool timedOut)
            {
                line.Cancel();
                var action = timedOut ? Actions.补丁_超时 : Actions.补丁;
                var overlap = false;
                var vulnerable = false;

                // 两端独立判定命中。客户端一次同步同一组补丁的最终层数，来源为最后命中的木人。
                var first = scene.NextDummy(line.Target.JudgementPosition3D, line.Target.JudgementHeading).Execute(action);
                var second = scene.NextDummy(line.Source.JudgementPosition3D, line.Source.JudgementHeading).Execute(action);
                foreach (var actor in first.HitActors.Union(second.HitActors))
                {
                    var hitSecond = second.HitActors.Contains(actor);
                    var caster = hitSecond ? second.Caster : first.Caster;
                    var count = hitSecond && first.HitActors.Contains(actor) ? 2 : 1;
                    actor.AdjustStatusStacks(Statuses.魔法受伤加重_补丁, count, caster);
                    if (timedOut)
                        continue;

                    vulnerable |= actor.HasStatus(Statuses.魔法受伤加重);
                    var marks = actor.StatusStacks(Statuses.破灭之印_叁) + count;
                    // 第三发消耗印记并施加死亡宣告。若还有第四发，由它重新叠一层。
                    if (marks >= 3)
                    {
                        overlap = true;
                        actor.RemoveStatus(Statuses.破灭之印_叁);
                        actor.SetStatus(Statuses.死亡宣告, source: marks == 4 ? first.Caster : caster);
                        marks -= 3;
                    }
                    if (marks > 0)
                        actor.RefreshStatus(Statuses.破灭之印_叁, (ushort)marks, caster);
                }

                if (timedOut)
                {
                    var rule = near ? "近線須靠近到不足 9 米" : "遠線須拉開到至少 9 米";
                    Fail($"迴歸方程持續 {regression.Seconds} 秒仍未斷線。{rule}。");
                }
                if (overlap)
                    Fail("上一組補丁的破滅之印仍在，兩組斷線須間隔至少 1 秒。");
                if (vulnerable)
                    Fail($"補丁命中時仍有{vulnerabilitySource}留下的魔法受傷加重，須等易傷消失後再斷線。");
            }

            void Fail(string reason)
                => preset.Fail(MechanicError.Rule(name, new[] { scene.Party.IndexOf(line.Source), scene.Party.IndexOf(line.Target) }, reason));
        }
    }
}
