using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U5a
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰依使用者記錄檔重現用的場景資料與演出（繁中服分支新增，2026-12-16）。
    /// 〔記錄檔〕使用者 2026-12-15 繁中服 ACT 記錄檔（區域 887）：實體編號、血量、場標、副本控制器、臺詞編號都取自那份記錄。
    /// </summary>
    public sealed partial class Scene
    {
        internal const int TerritoryId = 887;
        /// <summary>〔記錄檔〕絕 亞歷山大殲滅戰的副本控制器編號（33 行的 80037586）。不在這個副本裡時不送副本控制器的指令。</summary>
        internal const uint DirectorId = 0x80037586;
        internal static readonly Vector2 Center = new Vector2(100, 100);
        /// <summary>不用的實體停在場外遠處（同絕 光暗未來殲滅戰 Scene.ParkedPosition 的做法）。</summary>
        internal static readonly Vector2 ParkedPosition = Center + new Vector2(0, -300);

        /// <summary>
        /// 〔記錄檔〕使用者隊伍放的場標（28 行，開打前 23:59:02 放置，整晚沒有改）：
        /// A 北、B 東、C 南、D 西；1 東南內側、2 東邊內側、3、4 在東邊外側（B 的南北兩側）。和原作者 P4 神聖大審判用的配置不同。
        /// </summary>
        public static readonly WaymarkLayout TcWaymarks = WaymarkLayout.Center(100, 100, 0)
            .At("A", 0.05, -13.96)
            .At("B", 17.51, -0.01)
            .At("C", 0.02, 13.62)
            .At("D", -13.81, -0.13)
            .At("1", 7.36, 7.43)
            .At("2", 7.49, 0.02)
            .At("3", 15.44, 1.81)
            .At("4", 15.53, -1.54);

        // ── 實體編號〔記錄檔〕：BNpcBase、BNpcName、最大血量 ──
        internal const uint LivingLiquidBase = 11335, LivingLiquidName = 9211, LivingLiquidHp = 3356051;
        internal const uint LiquidHandBase = 11336, LiquidHandName = 9212, LiquidHandHp = 3356051;
        internal const uint LiquidRageBase = 11337, LiquidRageName = 9213, LiquidRageHp = 3103771;
        internal const uint JagdDollBase = 11338, JagdDollName = 9214, JagdDollHp = 43540;
        internal const uint EmbolusBase = 11339, EmbolusName = 9215;
        internal const uint BruteJusticeBase = 11340, BruteJusticeName = 9216, BruteJusticeHp = 2168926;
        internal const uint SteamChakramBase = 11341, SteamChakramName = 9217;
        internal const uint CruiseChaserBase = 11342, CruiseChaserName = 9218, CruiseChaserHp = 2168926;
        internal const uint PlasmaShieldBase = 11343, PlasmaShieldName = 8658, PlasmaShieldHp = 32442;
        internal const uint PlasmasphereBase = 11344, PlasmasphereName = 9221;
        internal const uint ShanoaBase = 11345, ShanoaName = 9222;
        internal const uint TrueHeartBase = 11346, TrueHeartName = 9223, TrueHeartHp = 262098;
        internal const uint AlexanderPrimeBase = 11347, AlexanderPrimeName = 9220, AlexanderPrimeHp = 3180181;
        internal const uint JudgmentCrystalBase = 11348, JudgmentCrystalName = 9224;
        internal const uint PerfectAlexanderBase = Data.TeaP4Data.PerfectBaseId, PerfectAlexanderName = 9042, PerfectAlexanderHp = 7535109;
        internal const uint IcePrisonBase = 11393, IcePrisonName = 9219;
        /// <summary>未來觀測裡的分身（巡航驅逐者、至尊亞歷山大、完美亞歷山大的另一組 BNpcBase）。</summary>
        internal const uint FutureCruiseChaserBase = 11421, FutureAlexanderPrimeBase = 11422, FuturePerfectAlexanderBase = Data.TeaP4Data.MergedBaseId;
        /// <summary>P3 結尾倒數臺詞的說話者「亞歷山大」（BNpcName 9225；臺詞列用的名稱編號是 5174）。</summary>
        internal const uint AlexanderName = 9225;
        internal const uint AlexanderCountdownSpeaker = 5174;

        /// <summary>副本控制器臺詞的第 0 號是 InstanceContentTextData 第 24000 列（〔遊戲資料〕InstanceContent 30086 的 ObjectiveStart）。</summary>
        internal const uint DialogueTextBase = 24000;

        /// <summary>
        /// 顯示首領臺詞的對話框（只有文字；實戰也沒有配音）。row 是 InstanceContentTextData 的列（24000～24018），
        /// speaker 是說話者的實體（可為 null）。不在絕 亞歷山大殲滅戰時不顯示。
        /// 繁中服分支（2026-12-19）：原本照絕 光暗未來殲滅戰送 DirectorUpdate 0x80000027，但那是讀副本控制器的臺詞表
        /// （ContentDirectorBattleTalk），絕 亞歷山大殲滅戰（InstanceContent 30086）的對應列是 0、沒有內容，遊戲什麼都不顯示
        /// （使用者回報完全沒有字幕）。實戰是伺服器送 BattleTalk2 封包，這裡改用遊戲的對話框函式顯示同一段文字。
        /// 〔記錄檔〕267 行（BattleTalk2）的後四個參數是 0、2、0、0。
        /// 繁中服分支（2026-12-19）：使用者回報倒數的對話框太久。顯示秒數照記錄檔逐列決定（倒數 5～1 秒各 1 秒、其他 4 秒），
        /// 見 <see cref="Data.TeaSchedule.DialogueSeconds"/>；原本一律 4 秒。
        /// </summary>
        internal void ShowDialogue(int playerSlot, uint row, uint nameId, SimActor speaker = null)
        {
            if (_host.ZoneService.ContentDirectorId != DirectorId || row < DialogueTextBase)
                return;
            ShowBattleTalk(row, nameId, speaker, Data.TeaSchedule.DialogueSeconds(row), 0, 0, 2, 0, 0);
        }

        /// <summary>生成首領（可選中、顯示在敵人列表）。parked 為 true 時生成在場外、不可選中，要用時再移到位置並顯示。</summary>
        internal void SpawnBoss(uint baseId, uint nameId, uint maxHp, Vector2 position, float heading, Action<SimActor> ready, bool parked = false)
        {
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = 80,
                MaxHp = maxHp,
                Pos = Data.TeaP4Data.ActorPosition(baseId, parked ? ParkedPosition : position, ParkedPosition),
                Heading = heading,
                Targetable = !parked,
            }, actor =>
            {
                if (parked)
                    actor.Entity.DisableDraw();
                ready(actor);
            });
        }

        /// <summary>生成機制用的實體（不可選中、不顯示在敵人列表）。</summary>
        internal void SpawnMechanicActor(uint baseId, uint nameId, Vector2 position, float heading, Action<SimActor> ready,
            bool visibleInEnemyList = false, uint? maxHp = null)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = 80,
                Pos = Data.TeaP4Data.ActorPosition(baseId, position, ParkedPosition),
                Heading = heading,
                Targetable = false,
                EnemyListVisibility = visibleInEnemyList,
            };
            if (maxHp.HasValue)
                spec.MaxHp = maxHp.Value;
            EntityManager.SpawnNetworkBNpc(spec, ready);
        }

        /// <summary>
        /// 生成 P3→P4 演出用的角色（繁中服分支，2026-12-31）。和機制用的實體不同的是非戰鬥狀態
        /// （顯示旗標 0x40008、只設敵對，寫法同原作者的劇情角色與召喚物）與模型部件（modelAttributes：低 4 位是值、高 4 位是要改哪幾項）。
        /// </summary>
        internal void SpawnTransitionActor(uint baseId, uint nameId, byte modelAttributes, Action<SimActor> ready)
            => EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Level = 80,
                Pos = Data.TeaP4Data.ActorPosition(baseId, ParkedPosition, ParkedPosition),
                Targetable = false,
                EnemyListVisibility = false,
                DisplayFlags = 0x40008,
                CharacterDataFlags = 1,
                ModelAttributeFlags = modelAttributes,
            }, ready);

        /// <summary>設定開場仇恨（MT 第一、ST 第二），首領選中 MT。KeepEnmity 開著而且首領已有仇恨表時沿用（同絕 光暗未來殲滅戰）。</summary>
        internal void SetTankTarget(SimActor boss)
        {
            if (KeepEnmity && EntityManager.HasPartyEnmity(boss))
            {
                EntityManager.SetCombatTarget(boss);
                boss.Entity.SetNetworkTarget((boss.GetPartyEnmityOrder().FirstOrDefault() ?? Party[0]).Entity);
                return;
            }
            boss.SetPartyEnmity(100, 85, 20, 20, 25, 25, 25, 25);
            boss.Entity.SetNetworkTarget(Party[0].Entity);
        }

        /// <summary>為 true 時 <see cref="SetTankTarget"/> 沿用首領現有的仇恨表（整場串接時同一首領不重設）。</summary>
        internal bool KeepEnmity { get; set; }

        /// <summary>以某位隊員為目標的技能演出（由輔助施法者放）。已陣亡的人不會是目標。</summary>
        internal void TargetEffect(ActionId action, int target, System.Collections.Generic.IEnumerable<SimActor> hitTargets = null, int helper = -1)
        {
            if (target < 0 || target >= Party.Count || !Party[target].IsActive || Party[target].Entity.Hp == 0)
                return;
            PlaceHelper(helper < 0 ? target : helper, Party[target].Pos).ExecuteActionEffect(action, Party[target], hitTargets: hitTargets);
        }

        /// <summary>在指定位置的技能演出（由輔助施法者放）。</summary>
        internal void PointEffect(int helper, ActionId action, Vector2 position, float heading = 0,
            System.Collections.Generic.IEnumerable<SimActor> hitTargets = null)
        {
            var actor = PlaceHelper(helper, position, heading);
            actor.ExecuteActionEffect(action, actor, heading, hitTargets);
        }

        /// <summary>倒下的演出（同絕 光暗未來殲滅戰 Scene.PlayDeath）：血量歸零、播死亡動作、設成死亡狀態。</summary>
        internal static void PlayDeath(SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.Entity.SetNetworkVitals(0);
            actor.ActorControl(ActorControlCategory.ResetActionTimeline);
            actor.ActorControl(ActorControlCategory.DeathAnimation);
            actor.ActorControl(ActorControlCategory.SetCharacterMode, 2);
        }

        /// <summary>隱藏並設為不可選中（離場或還沒出場）。</summary>
        internal static void Conceal(SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.SetTargetable(false);
            actor.Entity.DisableDraw();
        }

        /// <summary>移到位置並顯示（不改可選中）。</summary>
        internal static void Reveal(SimActor actor, Vector2 position, float heading)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.ActorSetPos(new Vector3(position, 0), heading);
            actor.EnableDraw();
        }

        internal static float HeadingTo(Vector2 from, Vector2 to) => (float)Math.Atan2(to.X - from.X, to.Y - from.Y);
    }
}
