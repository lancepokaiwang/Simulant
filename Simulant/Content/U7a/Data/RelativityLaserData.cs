using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Simulant.Utils;

namespace Simulant.Content.U7a.Data
{
    internal enum LaserBaitAngle
    {
        Ok,
        /// <summary>太偏場外：轉完 135° 會掃過另一側的切線、往場內偏。</summary>
        TooOutward,
        /// <summary>太貼切線：初始鐳射往引導那一側的鄰居掃過去。</summary>
        TooTangential
    }

    /// <summary>
    /// P3-1 時間壓縮·絕的沙漏鐳射引導角度（繁中服分支新增，2026-12-14，使用者回報 MT 引導鐳射時把 ST 一起打死，覺得很冤）。
    /// 角度＝「沙漏 → 引導者」和「場中心 → 沙漏」（場外方向）的夾角，單位為度。
    /// <para>
    /// 原作者的規則是小於 70° 就報「過於偏向場外，應控制在 80° 附近」，但〔BossMod〕的引導點是 67.5°，
    /// 原作者自己的假隊員也站 60°；照那條規則練，會越站越貼切線，鐳射就往旁邊記錄回返的隊友掃過去。
    /// </para>
    /// <para>
    /// 幾何〔推論〕：沙漏在半徑 9.5，兩側鄰居記錄回返時站在半徑 8.5、相隔 45° 的方向，從沙漏看過去在離場外方向 ±120°、距離 6.95 碼。
    /// 鐳射半寬 2.5，所以引導那一側在約 99° 起就會打到鄰居（鄰居的目標點有 0.2 碼的隨機偏移，95° 起就有機會打到）。
    /// 鐳射往另一側轉 9 次、每次 15°，共 135°；小於 40° 時轉完會超過另一側約 95°，掃進場內那一側。
    /// 67.5° 正好讓 135° 的旋轉以場外方向為中心左右對稱。
    /// </para>
    /// </summary>
    internal static class RelativityLaserData
    {
        /// <summary>〔BossMod〕UltimateRelativitySinboundMeltdownAOEFirst（40235）「range 60 width 5 rect」，AOEShapeRect(60, 2.5f)。</summary>
        internal const float HalfWidth = 2.5f;

        /// <summary>〔BossMod〕SafeSpot：引導點在沙漏旁 1.5 碼、場外方向減 4.5 次旋轉（每次 15°）＝ 67.5°。</summary>
        internal const double RecommendedDegrees = 67.5;

        /// <summary>〔推論〕小於這個角度，轉完 135° 會超過另一側的切線約 5° 以上。</summary>
        internal const double MinDegrees = 40;

        /// <summary>〔推論〕大於這個角度，引導那一側的鄰居離鐳射中線不到約 2.95 碼，加上鄰居 0.2 碼的偏移就可能被打到。</summary>
        internal const double MaxDegrees = 95;

        internal static LaserBaitAngle Classify(double angleDegrees)
            => angleDegrees < MinDegrees ? LaserBaitAngle.TooOutward
                : angleDegrees > MaxDegrees ? LaserBaitAngle.TooTangential
                : LaserBaitAngle.Ok;

        /// <summary>
        /// 自身引導角度不好時的提醒；角度沒問題時是 null。
        /// 太貼切線只在第一組（<paramref name="firstWave"/>）提醒：只有那時兩側隊友站在沙漏旁記錄回返；
        /// 第二、三組其他人在場中央，另一位引導者在 90° 外的沙漏，要超過約 124° 才掃得到〔推論〕。
        /// </summary>
        internal static string RuleText(double angleDegrees, bool firstWave)
        {
            switch (Classify(angleDegrees))
            {
                case LaserBaitAngle.TooOutward:
                    return Invariant($"自身鐳射引導過於偏向場外（{angleDegrees:0}°）：鐳射轉完 135° 會超過沙漏另一側的切線、往場內偏（離場外方向 {135 - angleDegrees:0}°）。") +
                        Suggestion;
                case LaserBaitAngle.TooTangential when firstWave:
                    return Invariant($"自身鐳射引導太貼近沙漏切線（{angleDegrees:0}°）：初始鐳射會往旁邊記錄回返的隊友掃過去（他站在離中心 8.5 碼時，約 99° 起就會被打到）。") +
                        Suggestion;
                default:
                    return null;
            }
        }

        /// <summary>點到鐳射中線的距離；鐳射範圍是中線左右各 <see cref="HalfWidth"/> 碼（判定只看角色中心點）。</summary>
        internal static double DistanceFromCenterLine(Vector2 origin, double heading, Vector2 point)
            => Math.Abs((point - origin).Project(heading).Right);

        /// <summary>初始鐳射多打到人時的說明：引導者的角度，以及多打到的人各離中線幾碼。</summary>
        internal static string FailureDetail(string baiter, double angleDegrees, IEnumerable<(string Name, double Distance)> clipped)
        {
            var text = Invariant($"{baiter} 的鐳射離場外方向 {angleDegrees:0}°（建議約 {RecommendedDegrees:0.#}°）");
            var victims = clipped.Select(victim => Invariant($"{victim.Name} 離鐳射中線 {victim.Distance:0.00} 碼")).ToArray();
            if (victims.Length > 0)
                text += "；" + string.Join("、", victims);
            return text + Invariant($"（鐳射寬 {HalfWidth * 2:0} 碼，角色中心點進入範圍就算打到）");
        }

        private static string Suggestion
            => Invariant($"建議站在沙漏旁、讓鐳射離場外方向約 {RecommendedDegrees:0.#}°（逆著沙漏旋轉的方向那一側）。");

        private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
