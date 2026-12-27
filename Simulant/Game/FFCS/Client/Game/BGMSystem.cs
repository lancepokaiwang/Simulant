using System;

namespace Simulant.Game.FFCS.Client.Game
{
    // Client::Game::BGMSystem
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Client/Game/BGMSystem.cs
    public struct BGMSystem : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        [SigPattern("4C 8B 15 * * * * 4D 85 D2 74 77 41 83 7A",
                    "48 8B 05 * * * * 48 85 C0 74 51 83 78 08 0B")]
        public static IntPtr InstancePtr { get; set; }

        public static BGMSystem Instance()
            => InstancePtr.ReadPtr().As<BGMSystem>();

        [SigPattern("4C 8B 1D ? ? ? ? 4D 85 DB 0F 84 ? ? ? ? 41 3B 53")]
        public static IntPtr SetBGMFuncPtr { get; set; }

        public static void SetBGM(
            ushort bgmId,
            uint sceneId,
            byte a3 = 0,
            bool enableCustomFade = false,
            uint fadeOutMs = 0,
            uint fadeInMs = 0,
            uint fadeInStartMs = 0,
            byte a8 = 0,
            byte a9 = 0,
            float initialVolume = 1f)
            => SetBGMFuncPtr.Call(bgmId, sceneId, a3, enableCustomFade, fadeOutMs, fadeInMs, fadeInStartMs, a8, a9, initialVolume);

        // 首条指令读取 BGM 单例指针，位移仅作通配（不是 *），保留函数入口。
        [SigPattern("4C 8B 05 ? ? ? ? 4D 85 C0 74 3D")]
        public static IntPtr ResetBGMFuncPtr { get; set; }

        public void ResetBGM(uint sceneId)
            => ResetBGMFuncPtr.Call(Ptr, sceneId);

        /// <summary>
        /// 繁中服分支（2026-12-27，查國際服沒有音樂）：列出有內容的音樂槽，只供日誌診斷，不寫入遊戲。
        /// 槽位數 +0x08、槽位陣列 +0xC0、每槽 0x60、指定的音樂 +0x0C 取自 7.58 執行檔的 SetBGM 機器碼；
        /// +0x0E（實際的音樂）是〔推論〕，所以日誌同時留下原始位元組。
        /// </summary>
        internal static string DescribeScenes()
        {
            var instance = InstancePtr.ReadPtr();
            if (instance == IntPtr.Zero)
                return "音樂系統尚未建立";

            var count = Math.Min(BitConverter.ToInt32(instance.ReadBytes(4, 0x08), 0), 16);
            var scenes = instance.ReadPtr(0xC0);
            if (count <= 0 || scenes == IntPtr.Zero)
                return $"沒有音樂槽（數量 {count}）";

            var text = new global::System.Text.StringBuilder();
            for (var i = 0; i < count; i++)
            {
                var bytes = scenes.ReadBytes(0x20, i * 0x60);
                var requested = BitConverter.ToUInt16(bytes, 0x0C);
                var actual = BitConverter.ToUInt16(bytes, 0x0E);
                if (requested != 0 || actual != 0)
                    text.Append($"[槽 {i}：指定 {requested}、實際 {actual}、{BitConverter.ToString(bytes)}] ");
            }

            return text.Length == 0 ? "所有音樂槽都是空的" : text.ToString().TrimEnd();
        }
    }
}
