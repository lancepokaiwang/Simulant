using Simulant.Content.U7a.Data;
using Simulant.Content.U7a.Presets;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Abilities
{
    /// <summary>
    /// 絕 光暗未來殲滅戰 P1「暴風破」的扇形連發與隨後的分攤／分散（繁中服分支新增）。
    /// 開場的本體版與光輪召喚前的分身版共用這一份，差別只有扇形的起點與使用哪幾個輔助施法者。
    /// 第一發瞄準每名還活著的隊員；第二發落在第一發的原方向，第三、四發各再順時針轉半格。
    /// 數值在 <see cref="CyclonicBreakData"/>。
    /// </summary>
    internal sealed class CyclonicBreak
    {
        private readonly U7aPreset _fight;
        private readonly int _helperStart;
        private readonly Func<Vector2> _origin;
        private readonly float[] _headings = new float[8];
        private readonly bool[] _active = new bool[8];

        /// <param name="helperStart">八個扇形使用的輔助施法者起始編號（每名隊員一個）。</param>
        /// <param name="origin">扇形的起點；每次發射時取一次。</param>
        internal CyclonicBreak(U7aPreset fight, int helperStart, Func<Vector2> origin)
        {
            _fight = fight ?? throw new ArgumentNullException(nameof(fight));
            _helperStart = helperStart;
            _origin = origin ?? throw new ArgumentNullException(nameof(origin));
        }

        /// <summary>引導第一發扇形的站位。</summary>
        internal static Vector2 SpotPosition(Vector2 center, int slot)
            => center + CyclonicBreakData.SpotRadius * UnitVector(CyclonicBreakData.SpotHeadings[slot]);

        /// <summary>第一發之後走半格的站位：分攤時 DPS 順時針、坦克與治療逆時針，兩人在中間會合；分散時全員順時針並站遠。</summary>
        internal static Vector2 HalfStepPosition(Vector2 center, int slot, bool stack)
        {
            var clockwise = !stack || slot >= 4;
            var heading = CyclonicBreakData.SpotHeadings[slot] + (clockwise ? -CyclonicBreakData.HalfStep : CyclonicBreakData.HalfStep);
            return center + (stack ? CyclonicBreakData.PairRadius : CyclonicBreakData.SpreadRadius) * UnitVector(heading);
        }

        private static ActionArea Cone => ActionArea.Cone(CyclonicBreakData.ConeRange, CyclonicBreakData.ConeAngle);

        /// <summary>第一發：瞄準每名還活著的隊員，並記下方向供後續三發使用。</summary>
        internal void FirstCones()
        {
            var snapshot = PartySnapshot.Capture(_fight.Scene.Party);
            var origin = _origin();
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                var slot = i;
                // 扇形只瞄準還活著的人；沒有被瞄準的人，後續三發也不存在。
                _active[slot] = _fight.IsAlive(slot);
                if (!_active[slot])
                    continue;
                var heading = (float)origin.HeadingTo(snapshot.Get(slot).Position);
                _headings[slot] = heading;
                var cone = _fight.HitArea("第一發扇形引導", Cone, origin, heading, result =>
                {
                    var helper = _fight.Scene.PlaceHelper(_helperStart + slot, origin, heading);
                    helper.ExecuteActionEffect(ActionId.旋风破_首发, helper, heading, result.HitActors, 1, 0.6f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。
                    _fight.IncomingHit(ActionId.旋风破_首发, result.HitActors);
                }, new[] { slot });
                cone.LockedSnapshot = snapshot;
                cones.Add(cone);
            }
            _fight.Scene.Run(cones);
        }

        /// <summary>後續的扇形：steps 為相對第一發順時針偏轉的半格數（第二發 0、第三發 1、第四發 2）。</summary>
        internal void FollowUpCones(string name, int steps)
        {
            var origin = _origin();
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                if (!_active[i])
                    continue;
                var heading = (float)(_headings[i] - steps * CyclonicBreakData.HalfStep);
                cones.Add(_fight.Avoid(name, ActionId.旋风破_后续, origin, _helperStart + i, Cone, heading,
                    MechanicFailureSeverity.Fatal));
            }
            _fight.Scene.Run(cones);
        }

        /// <summary>與第二發同時結算的雙人分攤（點四名坦補或四名 DPS）或八人分散。</summary>
        internal void ResolveStackOrSpread(bool stack, bool stackOnSupports)
        {
            var mechanics = new List<SimMechanic>();
            if (stack)
            {
                for (var i = 0; i < 4; i++)
                {
                    var original = stackOnSupports ? i : i + 4;
                    var pair = new[] { original, CyclonicBreakData.Partners[original] };
                    // 點名的人已陣亡時改點別人（使用者說明）。改點誰沒有資料，這裡選他的搭檔，兩人原本的站位才仍然成立。
                    var target = _fight.RetargetIfDead(original, slot => pair.Contains(slot));
                    if (target < 0)
                        continue;
                    var mechanic = _fight.Stack("雙人分攤", target, 2, pair, ActionId.旋风破_双人分摊);
                    mechanic.MaxPlayers = 2;
                    mechanics.Add(mechanic);
                }
            }
            else
            {
                for (var slot = 0; slot < 8; slot++)
                    mechanics.Add(_fight.Spread("八人分散", slot, ActionId.旋风破_分散, protectCrystal: false));
            }
            _fight.Scene.Run(mechanics);
        }
    }
}
