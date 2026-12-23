using System;
using System.Text;

namespace Simulant.Core.Environment
{
    /// <summary>
    /// 繁中服分支（2026-12-23）：把遊戲裡「只有聲音、沒有畫面」的特效檔換成另一個音效檔，用來在固定位置播放指定的遊戲音效。
    /// 只在記憶體裡改，不動遊戲檔案。
    /// </summary>
    internal static class SoundEffectAvfx
    {
        // AVFX 的區塊名稱是反過來存的：SdNm（音效路徑）、BdNo（綁定點）。後面接 4 位元組長度與內容，補齊到 4 的倍數。
        private static readonly byte[] SoundName = Encoding.ASCII.GetBytes("mNdS");
        private static readonly byte[] BinderNumber = Encoding.ASCII.GetBytes("oNdB");

        internal static byte[] Build(byte[] carrier, string soundPath)
        {
            if (carrier == null)
                throw new ArgumentNullException(nameof(carrier));
            if (string.IsNullOrEmpty(soundPath) || !soundPath.EndsWith(".scd", StringComparison.Ordinal))
                throw new ArgumentException("需要有效的 .scd 音效路徑。", nameof(soundPath));

            var result = (byte[])carrier.Clone();
            var sound = Find(result, SoundName, 0);
            if (sound < 0 || Find(result, SoundName, sound + 4) >= 0)
                throw new InvalidOperationException("載體特效必須剛好有一個音效。");

            // 沿用原本的區塊長度，不必重排整個檔案；路徑後面補零。
            var size = BitConverter.ToInt32(result, sound + 4);
            var path = Encoding.ASCII.GetBytes(soundPath);
            if (size <= 0 || sound + 8 + size > result.Length || path.Length + 1 > size)
                throw new InvalidOperationException("音效路徑放不進載體特效。");
            Array.Clear(result, sound + 8, size);
            Array.Copy(path, 0, result, sound + 8, path.Length);

            // 載體原本綁在角色身上；放在固定位置時沒有角色，改成不綁定（-1）。
            for (var at = Find(result, BinderNumber, 0); at >= 0; at = Find(result, BinderNumber, at + 8))
                if (at + 12 <= result.Length && BitConverter.ToInt32(result, at + 4) == 4)
                    for (var i = 0; i < 4; i++)
                        result[at + 8 + i] = 0xFF;
            return result;
        }

        private static int Find(byte[] data, byte[] tag, int from)
        {
            for (var i = from; i + 8 <= data.Length; i++)
                if (data[i] == tag[0] && data[i + 1] == tag[1] && data[i + 2] == tag[2] && data[i + 3] == tag[3])
                    return i;
            return -1;
        }
    }
}
