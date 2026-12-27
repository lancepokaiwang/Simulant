using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.M12S
{
    /// <summary>
    /// 繁中服分支（試作，2026-12-27）：阿卡狄亞登天鬥祭場零式第四層後半（林德布魯姆）的場景。
    /// 編號來自〔BossMod〕與國際服客戶端資料；後半的場地效果還沒查到，試作用區域預設的場地。
    /// </summary>
    [SimTerritory(Territory)]
    public sealed class Scene : SimScene
    {
        internal const int Territory = 1327;
        internal static readonly Vector2 Center = M12SPrototypeData.Center;

        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0)
            .Circle("A1D4C3B2", true, 12, 12 * Math.Sqrt(2));

        private static readonly EntityDef Lindwurm = new EntityDef(19202, 14379, 100);

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
        }

        internal SimActor Boss { get; private set; }

        internal void PrepareBoss() => Boss = SpawnEnemy(Lindwurm, Center, πf);

        /// <summary>玩家分身的生成資料：編號來自〔BossMod〕，外觀、位置與面向複製指定的隊員。</summary>
        internal static NetworkNpcSpawnSpec UnderstudyOf(SimActor member)
        {
            var look = PlayerAppearanceSnapshot.Capture(member.Entity);
            return new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 19210,
                BNpcNameId = 14383,
                Level = 100,
                ModelCharaId = 0,
                Pos = new Vector3(member.Pos, 0),
                Heading = member.Heading,
                Targetable = false,
                EnemyListVisibility = false,
                Customize = look.Customize,
                Equipment = look.Equipment,
                MainhandWeaponModel = look.MainhandWeaponModel,
                OffhandWeaponModel = look.OffhandWeaponModel,
            };
        }
    }
}
