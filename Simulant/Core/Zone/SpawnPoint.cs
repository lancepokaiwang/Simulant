using System;
using System.Numerics;

namespace Simulant.Core.Zone
{
    internal enum SpawnPointSource
    {
        EntranceCircle,
        PublicContent,
        PublicContentExit,
        Aetheryte,
        Warp,
        Level,
        EntranceRange,
        PlayerRange,
        GreenScreen,
        DeepDungeonBoss,
        DeepDungeonBossRange,
        MapCenter
    }

    internal sealed class SpawnPoint
    {
        internal SpawnPoint(Vector3 position, SpawnPointSource source, EntranceCircle circle = null)
        {
            Position = position;
            Source = source;
            Circle = circle;
        }

        internal Vector3 Position { get; }
        internal SpawnPointSource Source { get; }
        internal EntranceCircle Circle { get; }

        public override string ToString()
        {
            string source;
            switch (Source)
            {
                case SpawnPointSource.EntranceCircle:
                    source = $"入場圈 {Circle.LayoutId:X}";
                    break;
                case SpawnPointSource.PublicContent:
                    source = "副本入口";
                    break;
                case SpawnPointSource.PublicContentExit:
                    source = "副本出口";
                    break;
                case SpawnPointSource.Aetheryte:
                    source = "傳送水晶";
                    break;
                case SpawnPointSource.Warp:
                    source = "傳送點";
                    break;
                case SpawnPointSource.Level:
                    source = "指定落點";
                    break;
                case SpawnPointSource.EntranceRange:
                    source = "入口範圍";
                    break;
                case SpawnPointSource.GreenScreen:
                    source = "綠幕場地";
                    break;
                case SpawnPointSource.DeepDungeonBoss:
                    source = "首領房間";
                    break;
                case SpawnPointSource.DeepDungeonBossRange:
                    source = "首領區域";
                    break;
                case SpawnPointSource.MapCenter:
                    source = "模型估算";
                    break;
                default:
                    source = "出生範圍";
                    break;
            }

            return FormattableString.Invariant($"{source} ({Position.X:0}, {Position.Y:0}, {Position.Z:0})");
        }
    }

    internal sealed class EntranceCircle
    {
        internal EntranceCircle(uint layoutId, Vector3 position)
        {
            LayoutId = layoutId;
            Position = position;
        }

        internal uint LayoutId { get; }
        internal Vector3 Position { get; }
    }
}
