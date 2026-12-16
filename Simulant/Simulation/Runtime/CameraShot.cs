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
        internal float DirH, DirV, Distance, FoV, MinFoV, DirVMin, DirVMax;
        internal Vector3 Position, LookAt;
    }

    /// <summary>讀寫遊戲鏡頭的介面；遊戲版本在 GameCameraRig，單元測試用假鏡頭。</summary>
    internal interface ICameraRig
    {
        /// <summary>讀取鏡頭；鏡頭不存在、不是一般遊戲鏡頭或讀取失敗時回傳 false。</summary>
        bool TryRead(out CameraSample sample);

        void Write(float dirH, float dirV, float distance, float fov);

        void WriteMinFoV(float minFoV);
    }

    /// <summary>
    /// 鏡頭演出（繁中服分支，2026-12-15，P4→P5 方案 B）：實戰的 P4→P5 有鏡頭轉向場中、拉近的過場，
    /// 模擬無法播放原生過場（遊戲資料沒有這段的 .cutb），改成直接寫遊戲鏡頭的水平角、垂直角、距離與視角。
    /// 〔推論〕水平角、垂直角和實際方位的對應（零點、正負方向）沒有資料，所以不寫死：
    /// 起點從鏡頭位置與注視點算出實際方位，水平角的正負先假設為正，轉動超過 <see cref="SignCheckAngle"/> 後
    /// 用鏡頭實際移動的方向確認，錯了就從當下位置平順地改往正確方向。
    /// 讀不到鏡頭或數值不合理時一律不寫，讓遊戲鏡頭維持原狀。
    /// </summary>
    internal sealed class CameraShot
    {
        /// <summary>寫入的角度離起點多遠才確認正負方向。〔自訂〕</summary>
        internal const float SignCheckAngle = 0.15f;

        /// <summary>確認方向時，鏡頭實際方位至少要動這麼多，避免鏡頭位置還沒更新時誤判。〔自訂〕</summary>
        private const float MeasuredMoveThreshold = 0.05f;

        /// <summary>鏡頭到注視點的距離最多可以比鏡頭距離多多少。〔自訂〕</summary>
        private const float LookAtTolerance = 3f;

        private const float TwoPi = (float)(2 * Math.PI);

        private struct Pose
        {
            internal float DirH, DirV, Distance, FoV;
        }

        private readonly ICameraRig _rig;
        private readonly Action<string> _log;

        private CameraSample _start;
        private float _orbit0, _elevation0, _orbitDelta, _elevationDelta;
        private int _signH = 1, _signV = -1;
        private bool _signHKnown, _signVKnown;
        private float _fov, _distance;
        private Pose _target, _from, _last;
        private double _fromT;
        private bool _released;
        private Pose _releaseFrom;

        internal CameraShot(ICameraRig rig, Action<string> log = null)
        {
            _rig = rig;
            _log = log;
        }

        /// <summary>演出進行中（Begin 成功，還沒還原或中止）。</summary>
        internal bool Active { get; private set; }

        /// <summary>
        /// 開始演出：記下目前鏡頭，計算轉向 <paramref name="target"/>（模擬座標）的目標角度。
        /// 鏡頭讀不到或數值不合理時回傳 false，什麼都不寫。
        /// </summary>
        /// <param name="target">鏡頭要看向的點（模擬座標 x 東、y 南）。</param>
        /// <param name="elevation">鏡頭相對注視點的仰角（弧度，正值在上方）。</param>
        /// <param name="distance">鏡頭距離。</param>
        /// <param name="fov">視角（弧度）。</param>
        internal bool Begin(Vector2 target, float elevation, float distance, float fov)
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
            _orbit0 = OrbitOf(s);
            _elevation0 = ElevationOf(s);
            var look = new Vector2(s.LookAt.X, s.LookAt.Z);
            var away = look - target;
            // 鏡頭在注視點相對目標的另一側，往目標看；注視點和目標幾乎重疊時不轉。
            var desiredOrbit = away.Length() < 0.5f ? _orbit0 : (float)Math.Atan2(away.X, away.Y);
            _orbitDelta = Normalize(desiredOrbit - _orbit0);
            _elevationDelta = elevation - _elevation0;

            _signH = 1;
            _signHKnown = false;
            // 垂直角：起點夠傾斜時從取樣推出正負；否則先假設正值是往下看（垂直角變小鏡頭變高）。〔推論〕
            if (Math.Abs(s.DirV) > MeasuredMoveThreshold && Math.Abs(_elevation0) > MeasuredMoveThreshold)
                _signV = Math.Sign(_elevation0) * Math.Sign(s.DirV);
            else
                _signV = -1;
            _signVKnown = false;

            _distance = distance;
            _fov = fov;
            _target = TargetPose();
            _from = _last = StartPose();
            _fromT = 0;
            _released = false;

            if (fov < s.MinFoV)
                _rig.WriteMinFoV(fov);

            Active = true;
            Log(string.Format(CultureInfo.InvariantCulture,
                "鏡頭演出開始：水平角 {0:F3}、垂直角 {1:F3}、距離 {2:F2}、視角 {3:F3}（下限 {4:F3}）、垂直角範圍 {5:F3}～{6:F3}；" +
                "實際方位 {7:F3}、仰角 {8:F3}；要轉 {9:F3}、仰角改變 {10:F3}；垂直角方向假設 {11}。",
                s.DirH, s.DirV, s.Distance, s.FoV, s.MinFoV, s.DirVMin, s.DirVMax, _orbit0, _elevation0, _orbitDelta, _elevationDelta, _signV));
            return true;
        }

        /// <summary>轉向目標；blend 從 0 到 1（之後保持在 1）。讀不到鏡頭時停止演出。</summary>
        internal void Aim(double blend)
        {
            if (!Active || _released)
                return;
            if (!_rig.TryRead(out var s) || !Plausible(s))
            {
                Active = false;
                Log("鏡頭演出中止：讀不到鏡頭。");
                return;
            }

            var t = SmoothStep(blend);
            CheckSigns(s, t);
            var u = _fromT >= 1 ? 1 : Clamp01((t - _fromT) / (1 - _fromT));
            WritePose(Lerp(_from, _target, u));
        }

        /// <summary>還原距離、視角與垂直角，水平角留在轉好的方向；blend 從 0 到 1，到 1 時結束。</summary>
        internal void Release(double blend)
        {
            if (!Active)
                return;
            if (!_rig.TryRead(out var s) || !Plausible(s))
            {
                Active = false;
                Log("鏡頭演出中止：還原時讀不到鏡頭。");
                return;
            }

            if (!_released)
            {
                _released = true;
                _releaseFrom = _last;
            }

            var restore = StartPose();
            restore.DirH = _releaseFrom.DirH;
            var t = SmoothStep(blend);
            WritePose(Lerp(_releaseFrom, restore, t));
            if (blend >= 1)
                Finish("鏡頭演出結束，已還原距離與視角。");
        }

        /// <summary>立刻還原演出前的鏡頭（模擬中止時）；鏡頭讀不到時不寫。</summary>
        internal void Abort()
        {
            if (!Active)
                return;
            if (_rig.TryRead(out var s) && Plausible(s))
            {
                WritePose(StartPose());
                Finish("鏡頭演出中止，已還原鏡頭。");
            }
            else
            {
                Active = false;
                Log("鏡頭演出中止：讀不到鏡頭，沒有還原。");
            }
        }

        private void Finish(string message)
        {
            if (_fov < _start.MinFoV)
                _rig.WriteMinFoV(_start.MinFoV);
            Active = false;
            Log(message);
        }

        private void CheckSigns(CameraSample s, double t)
        {
            var changed = false;
            if (!_signHKnown && Math.Abs(Normalize(s.DirH - _start.DirH)) > SignCheckAngle)
            {
                var measured = Normalize(OrbitOf(s) - _orbit0);
                if (Math.Abs(measured) > MeasuredMoveThreshold)
                {
                    _signHKnown = true;
                    var sign = ChooseSign(_start.DirH, _orbit0, s.DirH, OrbitOf(s));
                    Log($"鏡頭水平角方向確認為 {sign}（原假設 {_signH}）。");
                    if (sign != _signH)
                    {
                        _signH = sign;
                        changed = true;
                    }
                }
            }

            if (!_signVKnown && Math.Abs(s.DirV - _start.DirV) > SignCheckAngle)
            {
                var measured = ElevationOf(s) - _elevation0;
                if (Math.Abs(measured) > MeasuredMoveThreshold)
                {
                    _signVKnown = true;
                    var sign = ChooseSign(_start.DirV, _elevation0, s.DirV, ElevationOf(s));
                    Log($"鏡頭垂直角方向確認為 {sign}（原假設 {_signV}）。");
                    if (sign != _signV)
                    {
                        _signV = sign;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                // 從目前寫入的位置平順地轉往修正後的目標，不跳格。
                _target = TargetPose();
                _from = _last;
                _fromT = t;
            }
        }

        private Pose StartPose() => new Pose { DirH = _start.DirH, DirV = _start.DirV, Distance = _start.Distance, FoV = _start.FoV };

        private Pose TargetPose()
        {
            var dirV = _start.DirV + _signV * _elevationDelta;
            if (_start.DirVMin < _start.DirVMax)
                dirV = Math.Max(_start.DirVMin, Math.Min(_start.DirVMax, dirV));
            return new Pose { DirH = _start.DirH + _signH * _orbitDelta, DirV = dirV, Distance = _distance, FoV = _fov };
        }

        private void WritePose(Pose pose)
        {
            _rig.Write(pose.DirH, pose.DirV, pose.Distance, pose.FoV);
            _last = pose;
        }

        private void Log(string message) => _log?.Invoke(message);

        private static Pose Lerp(Pose a, Pose b, double t)
        {
            var f = (float)t;
            return new Pose
            {
                DirH = a.DirH + (b.DirH - a.DirH) * f,
                DirV = a.DirV + (b.DirV - a.DirV) * f,
                Distance = a.Distance + (b.Distance - a.Distance) * f,
                FoV = a.FoV + (b.FoV - a.FoV) * f
            };
        }

        private static float OrbitOf(CameraSample s)
        {
            var d = s.Position - s.LookAt;
            return (float)Math.Atan2(d.X, d.Z);
        }

        private static float ElevationOf(CameraSample s)
        {
            var d = s.Position - s.LookAt;
            return (float)Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z));
        }

        private static bool Plausible(CameraSample s)
            => Finite(s.DirH) && Finite(s.DirV) && Finite(s.Distance) && Finite(s.FoV) && Finite(s.MinFoV)
               && Finite(s.DirVMin) && Finite(s.DirVMax)
               && Finite(s.Position.X) && Finite(s.Position.Y) && Finite(s.Position.Z)
               && Finite(s.LookAt.X) && Finite(s.LookAt.Y) && Finite(s.LookAt.Z)
               && s.Distance >= 0.1f && s.Distance <= 50f
               && s.FoV >= 0.05f && s.FoV <= 3f
               && (s.Position - s.LookAt).Length() > 0.05f;

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static double Clamp01(double value) => value < 0 ? 0 : value > 1 ? 1 : value;

        private static double SmoothStep(double blend)
        {
            var t = Clamp01(blend);
            return t * t * (3 - 2 * t);
        }

        /// <summary>角度換算到 -π～π。</summary>
        internal static float Normalize(float angle)
        {
            var a = (float)Math.IEEERemainder(angle, TwoPi);
            return a;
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
}
