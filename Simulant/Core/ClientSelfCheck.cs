using System;
using System.Collections.Generic;
using System.Globalization;

namespace Simulant.Core
{
    /// <summary>
    /// 連線後的自我檢查（繁中服分支新增）：用外掛自己的記憶體版型讀出本機角色的幾項基本資料，
    /// 和 FFXIV 解析外掛讀到的同一個角色互相比對。兩邊是各自獨立的讀法，
    /// 版型選錯（例如把繁中服當成國際服）時，這幾項通常會對不上。
    /// 這裡只有比對規則，不碰遊戲記憶體，方便單元測試。
    /// </summary>
    internal static class ClientSelfCheck
    {
        /// <summary>一個角色的基本資料快照。</summary>
        internal struct Sample
        {
            public uint Id;
            public uint Hp;
            public uint MaxHp;
            public int Level;
            public int Job;
            public float X;
            public float Y;
            public float Z;
        }

        /// <summary>兩次讀取之間角色可能在移動，座標允許的誤差（公尺）。</summary>
        internal const float PositionTolerance = 3f;

        /// <summary>回傳對不上的項目說明；全部一致時回傳空清單。</summary>
        internal static IReadOnlyList<string> Compare(Sample ours, Sample reference)
        {
            var problems = new List<string>();

            if (ours.Id != reference.Id)
                problems.Add(string.Format(CultureInfo.InvariantCulture, "角色編號：外掛讀到 {0:X8}，解析外掛為 {1:X8}", ours.Id, reference.Id));

            if (ours.MaxHp == 0 || ours.MaxHp != reference.MaxHp)
                problems.Add(string.Format(CultureInfo.InvariantCulture, "血量上限：外掛讀到 {0}，解析外掛為 {1}", ours.MaxHp, reference.MaxHp));

            // 當前血量隨時會變，只檢查不超過上限。
            if (ours.Hp > ours.MaxHp)
                problems.Add(string.Format(CultureInfo.InvariantCulture, "當前血量 {0} 超過血量上限 {1}", ours.Hp, ours.MaxHp));

            if (ours.Level != reference.Level)
                problems.Add(string.Format(CultureInfo.InvariantCulture, "等級：外掛讀到 {0}，解析外掛為 {1}", ours.Level, reference.Level));

            if (ours.Job != reference.Job)
                problems.Add(string.Format(CultureInfo.InvariantCulture, "職業編號：外掛讀到 {0}，解析外掛為 {1}", ours.Job, reference.Job));

            var dx = ours.X - reference.X;
            var dy = ours.Y - reference.Y;
            var dz = ours.Z - reference.Z;
            var distance = Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (double.IsNaN(distance) || distance > PositionTolerance)
                problems.Add(string.Format(CultureInfo.InvariantCulture,
                    "座標相差 {0:0.0} 公尺：外掛讀到 ({1:0.0}, {2:0.0}, {3:0.0})，解析外掛為 ({4:0.0}, {5:0.0}, {6:0.0})",
                    distance, ours.X, ours.Y, ours.Z, reference.X, reference.Y, reference.Z));

            return problems;
        }
    }
}
