using Simulant.Content.QueenEternalEx.Data;

namespace Simulant.Content.QueenEternalEx.Presets
{
    /// <summary>
    /// 場地變形的演出（繁中服分支新增）：副本控制器指令 0x8000000D 與場地效果，數值全部取自記錄檔（2026-12-12 兩次通關都相同）。
    /// </summary>
    internal static class ArenaEffects
    {
        internal const uint ArenaCommand = 0x8000000D;

        internal static void Play(QueenPreset preset, ArenaShape from, ArenaShape to)
        {
            switch (to)
            {
                case ArenaShape.Wind:
                    // 〔記錄檔〕虛景切換（風）結算 1.52 秒後：指令 0、2，場地效果槽 0 與 1 都是 0x00020001。
                    preset.SendDirector(ArenaCommand, 0, 2);
                    preset.MapEffect(0, 0x00020001);
                    preset.MapEffect(1, 0x00020001);
                    break;
                case ArenaShape.Earth:
                    // 〔記錄檔〕虛景切換（土）結算 1.52 秒後：指令 0、4，槽 0、1、2 都是 0x00020001；再 1.56 秒後槽 0x0E、0x0F。
                    preset.SendDirector(ArenaCommand, 0, 4);
                    preset.MapEffect(0, 0x00020001);
                    preset.MapEffect(1, 0x00020001);
                    preset.MapEffect(2, 0x00020001);
                    break;
                case ArenaShape.EarthPlatforms:
                    // 〔記錄檔〕二階段變成土平台：指令 0、4。
                    preset.SendDirector(ArenaCommand, 0, 4);
                    break;
                case ArenaShape.Ice:
                    // 〔記錄檔〕二階段變成冰平台：指令 0，接著逐步加到 0x3FFF8（這裡直接送最後的值）。
                    preset.SendDirector(ArenaCommand, 0, 0x3FFF8);
                    break;
                case ArenaShape.Normal:
                    // 〔記錄檔〕世界破碎結算 1.52 秒後：指令 0、1；從風之虛景恢復時槽 0 是 0x00080004、槽 1 是 0x00040004。
                    preset.SendDirector(ArenaCommand, 0, 1);
                    if (from == ArenaShape.Wind)
                    {
                        preset.MapEffect(0, 0x00080004);
                        preset.MapEffect(1, 0x00040004);
                    }
                    else if (from == ArenaShape.Earth)
                    {
                        // 〔記錄檔〕從土之虛景恢復：槽 2 是 0x00400004，槽 0、0x0E、0x0F 是 0x00080004，槽 1 是 0x00040004。
                        preset.MapEffect(2, 0x00400004);
                        preset.MapEffect(0, 0x00080004);
                        preset.MapEffect(0x0E, 0x00080004);
                        preset.MapEffect(0x0F, 0x00080004);
                        preset.MapEffect(1, 0x00040004);
                    }
                    break;
            }
        }
    }
}
