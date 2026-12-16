using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Control;
using System;

namespace Simulant.Simulation.Runtime
{
    /// <summary>
    /// 讀寫遊戲的一般鏡頭（繁中服分支，2026-12-15，P4→P5 鏡頭演出）。
    /// 每次讀寫都重新找鏡頭；使用中的不是一般鏡頭（例如過場鏡頭）或讀寫失敗時不寫，回報讀不到。
    /// </summary>
    internal sealed class GameCameraRig : ICameraRig
    {
        public bool TryRead(out CameraSample sample)
        {
            sample = default;
            try
            {
                if (!TryGetCamera(out var camera))
                    return false;
                sample = new CameraSample
                {
                    DirH = camera.DirH,
                    DirV = camera.DirV,
                    Distance = camera.Distance,
                    FoV = camera.FoV,
                    MinFoV = camera.MinFoV,
                    MaxFoV = camera.MaxFoV,
                    MinDistance = camera.MinDistance,
                    MaxDistance = camera.MaxDistance,
                    DirVMin = camera.DirVMin,
                    DirVMax = camera.DirVMax,
                    Position = camera.Position,
                    LookAt = camera.LookAt
                };
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public void Write(float dirH, float dirV, float distance, float fov)
        {
            try
            {
                if (!TryGetCamera(out var camera))
                    return;
                camera.DirH.Set(dirH);
                camera.DirV.Set(dirV);
                camera.Distance.Set(distance);
                camera.InterpDistance.Set(distance);
                camera.FoV.Set(fov);
            }
            catch (Exception)
            {
                // 寫入失敗時維持遊戲鏡頭原狀；下一次讀取會失敗並結束演出。
            }
        }

        public void WriteLimits(CameraLimits limits)
        {
            try
            {
                if (!TryGetCamera(out var camera))
                    return;
                camera.MinFoV.Set(limits.MinFoV);
                camera.MaxFoV.Set(limits.MaxFoV);
                camera.MinDistance.Set(limits.MinDistance);
                camera.MaxDistance.Set(limits.MaxDistance);
            }
            catch (Exception)
            {
                // 同上。
            }
        }

        private static bool TryGetCamera(out GameCamera camera)
        {
            camera = default;
            var control = Control.Instance();
            if (control.IsNull() || control.ActiveCameraIndex.Get() != 0)
                return false;
            camera = control.Camera;
            return !camera.IsNull();
        }
    }

    /// <summary>
    /// 遊戲畫面的幀數（繁中服分支，2026-12-15，P4→P5 鏡頭演出跟著畫面寫入）：
    /// SimuMagic 的掛鉤裝在遊戲主執行緒每幀一次的 Framework UI 更新入口（GameInterop.Connect），每次進入把 Executor.FrameCount 加一〔反組譯 SimuMagic.dll：掛鉤開頭 inc dword [frameCount]〕。
    /// 讀不到時回傳 false，CameraPump 改用固定間隔。
    /// </summary>
    internal sealed class GameFrameCounter : IFrameCounter
    {
        public bool TryRead(out uint frame)
        {
            frame = 0;
            try
            {
                var executor = GameInterop.Connection?.Memory?.Executor;
                if (executor == null)
                    return false;
                frame = executor.FrameCount;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
