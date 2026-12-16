using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>分鏡看的對象：地面位置（遊戲座標 X 東、Y 上、Z 南）與高度。</summary>
    internal struct CameraSubject
    {
        internal Vector3 Ground;
        internal float Height;
    }

    /// <summary>
    /// 一個分鏡（繁中服分支，2026-12-15，P4→P5 鏡頭演出）。At 秒開始，花 Blend 秒從上一個分鏡平順地轉過來（0＝直接切換）。
    /// Elevation 為 null 時鏡頭穿過注視點對準對象的 HeightRatio 高度（畫面中心就是那一點）；
    /// 有值時鏡頭水平方向朝著對象、仰角固定。OriginalView 為 true 時朝著對象，但仰角、距離、視角用演出前的鏡頭。
    /// </summary>
    internal struct CameraCue
    {
        internal double At, Blend;
        internal int Subject;
        internal float HeightRatio;
        internal float? Elevation;
        internal float Distance, FoV;
        internal bool OriginalView;
    }

    /// <summary>依時間求分鏡表的鏡頭姿勢（不碰遊戲記憶體）。</summary>
    internal sealed class CameraSequence
    {
        /// <summary>
        /// 對象和注視點的水平距離小於這個值時方位角沒有意義（審查意見：示範模式下本人可以走到對象正上方），沿用前一個分鏡。〔自訂〕
        /// </summary>
        internal const float MinHorizontalDistance = 1f;

        private readonly IReadOnlyList<CameraCue> _cues;

        internal CameraSequence(IReadOnlyList<CameraCue> cues)
        {
            for (var i = 1; i < cues.Count; i++)
                if (cues[i].At < cues[i - 1].At)
                    throw new ArgumentException("分鏡要依時間排序。", nameof(cues));
            _cues = cues;
        }

        /// <param name="t">從演出零點算起的秒數。</param>
        /// <param name="lookAt">目前的注視點（遊戲座標）。</param>
        /// <param name="original">演出前的鏡頭姿勢。</param>
        /// <param name="resolve">對象編號換成位置與高度；對象不在場時回傳 null。</param>
        internal CameraPose Evaluate(double t, Vector3 lookAt, CameraPose original, Func<int, CameraSubject?> resolve)
        {
            var index = -1;
            for (var i = 0; i < _cues.Count && _cues[i].At <= t; i++)
                index = i;
            if (index < 0)
                return original;

            // 對象不在場的分鏡沿用前一個看得到的分鏡。
            var current = PoseAt(index, lookAt, original, resolve, out var shown);
            var cue = _cues[shown < 0 ? 0 : shown];
            if (shown != index || shown < 0 || cue.Blend <= 0 || t >= cue.At + cue.Blend)
                return current;

            var previous = PoseAt(shown - 1, lookAt, original, resolve, out _);
            return CameraMath.Blend(previous, current, CameraMath.SmoothStep((t - cue.At) / cue.Blend));
        }

        private CameraPose PoseAt(int index, Vector3 lookAt, CameraPose original, Func<int, CameraSubject?> resolve, out int shown)
        {
            for (var i = index; i >= 0; i--)
            {
                var pose = PoseOf(_cues[i], lookAt, original, resolve);
                if (pose.HasValue)
                {
                    shown = i;
                    return pose.Value;
                }
            }

            shown = -1;
            return original;
        }

        private static CameraPose? PoseOf(CameraCue cue, Vector3 lookAt, CameraPose original, Func<int, CameraSubject?> resolve)
        {
            var subject = resolve(cue.Subject);
            if (!subject.HasValue)
                return null;
            var target = subject.Value.Ground + new Vector3(0, subject.Value.Height * cue.HeightRatio, 0);
            var dx = lookAt.X - target.X;
            var dz = lookAt.Z - target.Z;
            if (dx * dx + dz * dz < MinHorizontalDistance * MinHorizontalDistance)
                return null;
            if (cue.OriginalView)
                return CameraMath.Facing(lookAt, target, original.Elevation, original.Distance, original.FoV);
            if (cue.Elevation.HasValue)
                return CameraMath.Facing(lookAt, target, cue.Elevation.Value, cue.Distance, cue.FoV);
            return CameraMath.Through(lookAt, target, cue.Distance, cue.FoV);
        }
    }
}
