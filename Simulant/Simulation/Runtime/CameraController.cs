using System;
using System.Globalization;
using System.Numerics;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 鏡頭的一次取樣。角度單位是弧度；Position 與 LookAt 是遊戲座標（X 東、Y 上、Z 南）。
    /// </summary>
    internal struct CameraSample
    {
        internal float DirH, DirV, Distance, FoV, MinFoV, MaxFoV, MinDistance, MaxDistance, DirVMin, DirVMax;
        internal Vector3 Position, LookAt;
    }

    /// <summary>遊戲限制鏡頭視角與距離的上下限。</summary>
    internal struct CameraLimits
    {
        internal float MinFoV, MaxFoV, MinDistance, MaxDistance;
    }

    /// <summary>
    /// 鏡頭相對注視點的姿勢（世界方位，不是遊戲的水平角、垂直角）：
    /// Azimuth 是注視點到鏡頭的水平方位（0＝鏡頭在注視點南邊、往北看，π/2＝在東邊），Elevation 正值是鏡頭比注視點高。
    /// </summary>
    internal struct CameraPose
    {
        internal float Azimuth, Elevation, Distance, FoV;
    }

    /// <summary>讀寫遊戲鏡頭的介面；遊戲版本在 GameCameraRig，單元測試用假鏡頭。</summary>
    internal interface ICameraRig
    {
        /// <summary>讀取鏡頭；鏡頭不存在、不是一般遊戲鏡頭或讀取失敗時回傳 false。</summary>
        bool TryRead(out CameraSample sample);

        void Write(float dirH, float dirV, float distance, float fov);

        void WriteLimits(CameraLimits limits);
    }

    /// <summary>鏡頭姿勢的計算（不碰遊戲記憶體）。</summary>
    internal static class CameraMath
    {
        private const float TwoPi = (float)(2 * Math.PI);

        /// <summary>角度換算到 -π～π。</summary>
        internal static float Normalize(float angle) => (float)Math.IEEERemainder(angle, TwoPi);

        internal static double SmoothStep(double t)
        {
            var x = t < 0 ? 0 : t > 1 ? 1 : t;
            return x * x * (3 - 2 * x);
        }

        /// <summary>鏡頭在 position 時，相對注視點的方位角。</summary>
        internal static float AzimuthOf(Vector3 position, Vector3 lookAt)
        {
            var d = position - lookAt;
            return (float)Math.Atan2(d.X, d.Z);
        }

        /// <summary>鏡頭在 position 時，相對注視點的仰角。</summary>
        internal static float ElevationOf(Vector3 position, Vector3 lookAt)
        {
            var d = position - lookAt;
            return (float)Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z));
        }

        /// <summary>鏡頭放在注視點相對目標的另一側，讓目標、注視點、鏡頭在同一直線上（畫面中心對準目標）。</summary>
        internal static CameraPose Through(Vector3 lookAt, Vector3 target, float distance, float fov)
        {
            var d = lookAt - target;
            var horizontal = Math.Sqrt(d.X * d.X + d.Z * d.Z);
            return new CameraPose
            {
                Azimuth = (float)Math.Atan2(d.X, d.Z),
                Elevation = (float)Math.Atan2(d.Y, horizontal),
                Distance = distance,
                FoV = fov
            };
        }

        /// <summary>鏡頭水平方向朝著目標（在注視點相對目標的另一側），仰角固定。</summary>
        internal static CameraPose Facing(Vector3 lookAt, Vector3 target, float elevation, float distance, float fov)
        {
            var d = lookAt - target;
            return new CameraPose { Azimuth = (float)Math.Atan2(d.X, d.Z), Elevation = elevation, Distance = distance, FoV = fov };
        }

        /// <summary>兩個姿勢之間的混合；方位角取較短的方向。</summary>
        internal static CameraPose Blend(CameraPose a, CameraPose b, double t)
        {
            var f = (float)t;
            return new CameraPose
            {
                Azimuth = a.Azimuth + Normalize(b.Azimuth - a.Azimuth) * f,
                Elevation = a.Elevation + (b.Elevation - a.Elevation) * f,
                Distance = a.Distance + (b.Distance - a.Distance) * f,
                FoV = a.FoV + (b.FoV - a.FoV) * f
            };
        }

        /// <summary>
        /// 寫入的角度從 dir0 變成 dir1 時，實際量到的角度從 measured0 變成 measured1；
        /// 回傳哪個正負號（實際＝常數＋正負號×寫入）比較能解釋這次移動。
        /// </summary>
        internal static int ChooseSign(float dir0, float measured0, float dir1, float measured1)
        {
            var written = Normalize(dir1 - dir0);
            var measured = Normalize(measured1 - measured0);
            return Math.Abs(Normalize(measured - written)) <= Math.Abs(Normalize(measured + written)) ? 1 : -1;
        }
    }

    /// <summary>
    /// 鏡頭控制（繁中服分支，2026-12-15，P4→P5 鏡頭演出）：把世界方位的姿勢（CameraPose）換算成遊戲鏡頭的水平角、垂直角後寫入。
    /// 〔推論〕水平角、垂直角和實際方位的對應（零點、正負方向）沒有資料，所以不寫死：
    /// Begin 從鏡頭位置與注視點算出起點的實際方位與仰角，正負號先假設（水平角 +1，垂直角由起點推），
    /// 寫入的角度離起點超過 <see cref="SignCheckAngle"/> 且鏡頭實際也動了時，用移動方向確認正負號，錯了就改用正確的對應。
    /// Begin 時把視角與距離的上下限放寬到需要的範圍（只放寬不縮小），Finish／Abort 還原。
    /// Begin 讀不到鏡頭或數值不合理時不寫，讓遊戲鏡頭維持原狀。演出中某一次讀不到時那一次不寫、之後繼續；
    /// Finish／Abort 讀不到鏡頭時照樣寫回原本的值（審查意見：否則鏡頭會停在特寫、上下限不還原；遊戲版寫入時自己會檢查鏡頭）。
    /// 仰角修正（2026-12-15，使用者回報「一直看地板」）：遊戲讀到的注視點不在鏡頭繞的中心（實測距離 20 時高約 3.5 米），
    /// 仰角和垂直角不是固定差值，只在起點附近準。每次寫入後用實際量到的仰角慢慢修正差值（<see cref="CorrectionGain"/>）；
    /// 鏡頭被推近（地面、牆）、遊戲沒採用寫入的垂直角、鏡頭位置還沒更新時不修正。〔推論：注視點與角度的關係沒有資料〕
    /// </summary>
    internal sealed class CameraController
    {
        /// <summary>寫入的角度離起點多遠才確認正負方向。〔自訂〕</summary>
        internal const float SignCheckAngle = 0.15f;

        /// <summary>確認方向時，鏡頭實際方位至少要動這麼多，避免鏡頭位置還沒更新時誤判。〔自訂〕</summary>
        private const float MeasuredMoveThreshold = 0.05f;

        /// <summary>鏡頭到注視點的距離最多可以比鏡頭距離多多少。〔自訂〕</summary>
        private const float LookAtTolerance = 3f;

        /// <summary>每次修正量到的仰角誤差的比例。〔自訂：約 10 幀收斂，不會來回擺盪〕</summary>
        internal const float CorrectionGain = 0.3f;

        /// <summary>仰角修正的上限（弧度）；誤差超過 MaxCorrectionError 的取樣不採用。〔自訂〕</summary>
        private const float MaxCorrection = 0.6f, MaxCorrectionError = 0.6f;

        /// <summary>鏡頭到注視點的距離小於鏡頭距離的這個比例時，視為被推近，不修正。〔自訂〕</summary>
        private const float MinSpanRatio = 0.7f;

        private readonly ICameraRig _rig;
        private readonly Action<string> _log;

        private CameraSample _start;
        private float _azimuth0, _elevation0;
        private int _signH = 1, _signV = -1;
        private bool _signHKnown, _signVKnown;
        private float _offsetH, _offsetV;
        private CameraLimits _limits;
        /// <summary>最後一次寫入（或讀到）的水平角；Finish 讀不到鏡頭時用它保留方向。</summary>
        private float _lastDirH;
        /// <summary>仰角修正（實際仰角＝正負號×垂直角＋差值＋修正）。</summary>
        private float _correctionV;
        private bool _written;
        private float _writtenDirV, _previousWrittenDirV;
        private Vector3 _lastPosition;

        internal CameraController(ICameraRig rig, Action<string> log = null)
        {
            _rig = rig;
            _log = log;
        }

        /// <summary>演出進行中（Begin 成功，還沒還原或中止）。</summary>
        internal bool Active { get; private set; }

        /// <summary>Begin 時的鏡頭姿勢（世界方位）。</summary>
        internal CameraPose OriginalPose { get; private set; }

        /// <summary>開始控制：記下目前鏡頭，放寬上下限。鏡頭讀不到或數值不合理時回傳 false，什麼都不寫。</summary>
        internal bool Begin(CameraLimits needed)
        {
            Active = false;
            if (!_rig.TryRead(out var s) || !Plausible(s))
            {
                Log("鏡頭演出略過：讀不到鏡頭或數值不合理。");
                return false;
            }

            // 鏡頭到注視點的距離不會比鏡頭距離大很多（牆壁會把鏡頭推近，不會推遠）；
            // 對不上表示讀到的不是注視點，不知道該往哪轉，就不動鏡頭。〔推論〕
            var span = (s.Position - s.LookAt).Length();
            if (span > s.Distance + LookAtTolerance)
            {
                Log(string.Format(CultureInfo.InvariantCulture,
                    "鏡頭演出略過：鏡頭到注視點 {0:F2}，鏡頭距離 {1:F2}，兩者對不上。", span, s.Distance));
                return false;
            }

            _start = s;
            _lastDirH = s.DirH;
            _azimuth0 = CameraMath.AzimuthOf(s.Position, s.LookAt);
            _elevation0 = CameraMath.ElevationOf(s.Position, s.LookAt);
            _signH = 1;
            _signHKnown = false;
            // 垂直角：起點夠傾斜時從取樣推出正負；否則先假設正值是往上看（垂直角變小鏡頭變高）。〔推論〕
            _signV = Math.Abs(s.DirV) > MeasuredMoveThreshold && Math.Abs(_elevation0) > MeasuredMoveThreshold
                ? Math.Sign(_elevation0) * Math.Sign(s.DirV)
                : -1;
            _signVKnown = false;
            _correctionV = 0;
            _written = false;
            UpdateOffsets();
            OriginalPose = new CameraPose { Azimuth = _azimuth0, Elevation = _elevation0, Distance = s.Distance, FoV = s.FoV };

            _limits = new CameraLimits
            {
                MinFoV = Math.Min(s.MinFoV, needed.MinFoV),
                MaxFoV = Math.Max(s.MaxFoV, needed.MaxFoV),
                MinDistance = Math.Min(s.MinDistance, needed.MinDistance),
                MaxDistance = Math.Max(s.MaxDistance, needed.MaxDistance)
            };
            _rig.WriteLimits(_limits);

            Active = true;
            Log(string.Format(CultureInfo.InvariantCulture,
                "鏡頭演出開始：水平角 {0:F3}、垂直角 {1:F3}（範圍 {2:F3}～{3:F3}）、距離 {4:F2}（{5:F2}～{6:F2}）、視角 {7:F3}（{8:F3}～{9:F3}）；" +
                "實際方位 {10:F3}、仰角 {11:F3}、注視點 ({12:F2}, {13:F2}, {14:F2})；垂直角方向假設 {15}。",
                s.DirH, s.DirV, s.DirVMin, s.DirVMax, s.Distance, s.MinDistance, s.MaxDistance, s.FoV, s.MinFoV, s.MaxFoV,
                _azimuth0, _elevation0, s.LookAt.X, s.LookAt.Y, s.LookAt.Z, _signV));
            return true;
        }

        /// <summary>
        /// 讀取鏡頭，用目前的注視點算出姿勢（poseFor）後寫入，回傳這一次有沒有寫。
        /// 讀不到鏡頭時這一次不寫（回傳 false），仍在控制中，下一次再試。
        /// </summary>
        internal bool Apply(Func<Vector3, CameraPose> poseFor)
        {
            if (!Active)
                return false;
            if (!_rig.TryRead(out var s) || !Plausible(s))
            {
                if (!_unreadableLogged)
                {
                    _unreadableLogged = true;
                    Log("鏡頭演出：讀不到鏡頭，這段時間不寫，結束時照樣還原。");
                }
                return false;
            }

            CheckSigns(s);
            CorrectElevation(s);
            var pose = poseFor(s.LookAt);
            var desiredH = _signH * (pose.Azimuth - _offsetH);
            var dirH = s.DirH + CameraMath.Normalize(desiredH - s.DirH);
            var dirV = _signV * (pose.Elevation - _offsetV - _correctionV);
            if (_start.DirVMin < _start.DirVMax)
                dirV = Math.Max(_start.DirVMin, Math.Min(_start.DirVMax, dirV));
            // 上限只在遊戲改回去時才重寫（每幀寫入，省掉多餘的記憶體寫入）。
            if (s.MinFoV != _limits.MinFoV || s.MaxFoV != _limits.MaxFoV
                || s.MinDistance != _limits.MinDistance || s.MaxDistance != _limits.MaxDistance)
                _rig.WriteLimits(_limits);
            _rig.Write(dirH, dirV, pose.Distance, pose.FoV);
            _lastDirH = dirH;
            _previousWrittenDirV = _written ? _writtenDirV : dirV;
            _writtenDirV = dirV;
            _written = true;
            return true;
        }

        /// <summary>用上一次寫入後實際量到的仰角修正差值（見類別說明）。</summary>
        private void CorrectElevation(CameraSample s)
        {
            var position = s.Position;
            var stale = position == _lastPosition && Math.Abs(_writtenDirV - _previousWrittenDirV) > 1e-4f;
            _lastPosition = position;
            if (!_written || stale || Math.Abs(s.DirV - _writtenDirV) > 1e-3f)
                return;
            if ((position - s.LookAt).Length() < MinSpanRatio * s.Distance)
                return;
            var measured = CameraMath.ElevationOf(position, s.LookAt);
            var predicted = _signV * s.DirV + _offsetV + _correctionV;
            var error = predicted - measured;
            if (Math.Abs(error) > MaxCorrectionError)
                return;
            _correctionV = Math.Max(-MaxCorrection, Math.Min(MaxCorrection, _correctionV - CorrectionGain * error));
        }

        /// <summary>目前的仰角修正（弧度），寫日誌用。</summary>
        internal float ElevationCorrection => _correctionV;

        private bool _unreadableLogged;

        /// <summary>結束：還原垂直角、距離、視角與上下限，水平角留在目前的方向（讀不到時用最後寫入的方向）。</summary>
        internal void Finish()
        {
            if (!Active)
                return;
            Active = false;
            var dirH = _rig.TryRead(out var s) && Plausible(s) ? s.DirH : _lastDirH;
            _rig.Write(dirH, _start.DirV, _start.Distance, _start.FoV);
            RestoreLimits();
            Log("鏡頭演出結束，已還原距離、視角與上下限。");
        }

        /// <summary>立刻還原演出前的鏡頭（模擬中止時），讀不到鏡頭時也照樣寫。</summary>
        internal void Abort()
        {
            if (!Active)
                return;
            Active = false;
            _rig.Write(_start.DirH, _start.DirV, _start.Distance, _start.FoV);
            RestoreLimits();
            Log("鏡頭演出中止，已還原鏡頭。");
        }

        private void RestoreLimits() => _rig.WriteLimits(new CameraLimits
        {
            MinFoV = _start.MinFoV,
            MaxFoV = _start.MaxFoV,
            MinDistance = _start.MinDistance,
            MaxDistance = _start.MaxDistance
        });

        private void UpdateOffsets()
        {
            _offsetH = _azimuth0 - _signH * _start.DirH;
            _offsetV = _elevation0 - _signV * _start.DirV;
        }

        private void CheckSigns(CameraSample s)
        {
            if (!_signHKnown && Math.Abs(CameraMath.Normalize(s.DirH - _start.DirH)) > SignCheckAngle)
            {
                var azimuth = CameraMath.AzimuthOf(s.Position, s.LookAt);
                if (Math.Abs(CameraMath.Normalize(azimuth - _azimuth0)) > MeasuredMoveThreshold)
                {
                    _signHKnown = true;
                    var sign = CameraMath.ChooseSign(_start.DirH, _azimuth0, s.DirH, azimuth);
                    Log($"鏡頭水平角方向確認為 {sign}（原假設 {_signH}）。");
                    _signH = sign;
                }
            }

            if (!_signVKnown && Math.Abs(s.DirV - _start.DirV) > SignCheckAngle)
            {
                var elevation = CameraMath.ElevationOf(s.Position, s.LookAt);
                if (Math.Abs(elevation - _elevation0) > MeasuredMoveThreshold)
                {
                    _signVKnown = true;
                    var sign = CameraMath.ChooseSign(_start.DirV, _elevation0, s.DirV, elevation);
                    Log($"鏡頭垂直角方向確認為 {sign}（原假設 {_signV}）。");
                    if (sign != _signV)
                        _correctionV = 0;
                    _signV = sign;
                }
            }

            UpdateOffsets();
        }

        private void Log(string message) => _log?.Invoke(message);

        private static bool Plausible(CameraSample s)
            => Finite(s.DirH) && Finite(s.DirV) && Finite(s.Distance) && Finite(s.FoV) && Finite(s.MinFoV) && Finite(s.MaxFoV)
               && Finite(s.MinDistance) && Finite(s.MaxDistance) && Finite(s.DirVMin) && Finite(s.DirVMax)
               && Finite(s.Position.X) && Finite(s.Position.Y) && Finite(s.Position.Z)
               && Finite(s.LookAt.X) && Finite(s.LookAt.Y) && Finite(s.LookAt.Z)
               && s.Distance >= 0.1f && s.Distance <= 50f
               && s.FoV >= 0.05f && s.FoV <= 3f
               && (s.Position - s.LookAt).Length() > 0.05f;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
