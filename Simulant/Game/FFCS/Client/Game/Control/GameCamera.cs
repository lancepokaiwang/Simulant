using System;
using System.Numerics;

namespace Simulant.Game.FFCS.Client.Game.Control
{
    // Client::Game::Camera（一般遊戲鏡頭，大小 0x2C0）。
    // 繁中服分支（2026-12-15，P4→P5 鏡頭演出）：原作者沒有這個結構。
    // 偏移取自繁中服衛月附的 FFXIVClientStructs（第 6966 版 e95eb0de7）的 FieldOffset，
    // 國際服衛月 15.0.4.3 附的版本同樣欄位偏移相同，所以不分版本。
    // Position、LookAt 是內含的 Graphics::Scene::Camera（+0x10）的 Position（+0x50）與 LookAtVector（+0x80）。
    // 座標是遊戲座標（X 東、Y 上、Z 南）。
    internal struct GameCamera : IMemoryObject
    {
        public IntPtr Ptr { get; set; }

        internal MemoryField<Vector3> Position => Ptr.Field<Vector3>(0x10 + 0x50);
        internal MemoryField<Vector3> LookAt => Ptr.Field<Vector3>(0x10 + 0x80);
        internal MemoryField<float> Distance => Ptr.Field<float>(0x124);
        internal MemoryField<float> MinDistance => Ptr.Field<float>(0x128);
        internal MemoryField<float> MaxDistance => Ptr.Field<float>(0x12C);
        internal MemoryField<float> FoV => Ptr.Field<float>(0x130);
        internal MemoryField<float> MinFoV => Ptr.Field<float>(0x134);
        internal MemoryField<float> MaxFoV => Ptr.Field<float>(0x138);
        internal MemoryField<float> DirH => Ptr.Field<float>(0x140);
        internal MemoryField<float> DirV => Ptr.Field<float>(0x144);
        internal MemoryField<float> DirVMin => Ptr.Field<float>(0x158);
        internal MemoryField<float> DirVMax => Ptr.Field<float>(0x15C);
        /// <summary>滾輪縮放時距離逐漸靠近的目標值；只改 Distance 時遊戲會把距離拉回這個值〔推論〕，所以兩個一起寫。</summary>
        internal MemoryField<float> InterpDistance => Ptr.Field<float>(0x18C);
    }
}
