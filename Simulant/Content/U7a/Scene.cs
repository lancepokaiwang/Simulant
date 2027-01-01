using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Network;
using Simulant.Game.FFCS.Client.Network;
using Simulant.Content.U7a.Entities;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Simulant.Core.Environment;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a
{
    /// <summary>絕 光暗未來殲滅戰的阶段和标点定义，以及本轮练习已生成的阶段实体。</summary>
    [SimTerritory(1238)]
    public sealed class Scene : SimScene
    {
        // 繁中服的標點：A 北、B 東、C 南、D 西，1 東北、2 東南、3 西南、4 西北（使用者確認，2026-12-12）。
        // 原作者是 1 西北、2 東北、3 東南、4 西南（"A1D4C3B2"）。標點只用於顯示，不影響判定。
        public static readonly WaymarkLayout Waymarks = WaymarkLayout.Center(100, 100, 0).Circle("A4D3C2B1", true, 10);

        [PhaseSelectionOrder(1)]
        public static readonly PhaseData P1;
        [PhaseSelectionOrder(1.5)]
        public static readonly PhaseData P1_Fog;
        [PhaseSelectionOrder(2)]
        public static readonly PhaseData P2;
        [PhaseSelectionOrder(2.5)]
        public static readonly PhaseData P25;
        [PhaseSelectionOrder(3)]
        public static readonly PhaseData P3;
        [PhaseSelectionOrder(4)]
        public static readonly PhaseData P4;
        [PhaseSelectionOrder(5)]
        public static readonly PhaseData P5;
        [PhaseSelectionOrder(99.9)]
        public static readonly PhaseData Complete;

        static Scene()
        {

            // 电网属于天气
            var mapEffects = Enumerable.Repeat<ushort?>(0x4, 0x36).ToList();

            var p1Effects = mapEffects.ToList();
            P1 = new PhaseData("P1", 2, 20134, p1Effects);
            P1_Fog = new PhaseData("P1 霧龍", 4, 20134, p1Effects);

            var p2Effects = mapEffects.ToList();
            p2Effects[0x17] = 0x2; // p2 普通地板
            P2 = new PhaseData("P2", 35, 20135, p2Effects);

            var p25Effects = mapEffects.ToList();
            p25Effects[0x17] = 0x20; // p2 结冰地板
            p25Effects[0x18] = 0x2; // 场中冰块
            P25 = new PhaseData("P2.5", 35, 20136, p25Effects);

            var p3Effects = mapEffects.ToList();
            p3Effects[0x28] = 0x2; // 紫色地板（阶段中会变绿）
            p3Effects[0x29] = 0x2; // 六重对称魔法阵花纹（阶段中会变化）
            P3 = new PhaseData("P3", 105, 20105, p3Effects);

            var p4Effects = mapEffects.ToList();
            p4Effects[0x28] = 0x2; // 紫色地板（阶段中会变绿）
            p4Effects[0x29] = 0x2; // 六重对称魔法阵花纹（阶段中会变化）
            p4Effects[0x2E] = 0x2; // 正北水晶
            P4 = new PhaseData("P4", 106, 20137, p4Effects);

            var p5Effects = mapEffects.ToList();
            p5Effects[0x2F] = 0x2; // 场外回忆画面
            P5 = new PhaseData("P5", 108, 20099, p5Effects);

            var completeEffects = mapEffects.ToList();
            Complete = new PhaseData("過本", 1, 18, completeEffects);
        }

        internal static readonly Vector2 Center = new Vector2(100, 100);

        /// <summary>
        /// 階段完整的首領停放點（繁中服分支，使用者要求 2026-12-13）：首領一開始就生成在這裡，不可選中、不顯示，
        /// 到該階段出場時才瞬移到出場位置。原本生成在場中，開場前假隊友會先打首領，首領也會在場中閃現。
        /// 位置沿用原作者停放分身的寫法（場中往北 300 米）。
        /// </summary>
        internal static readonly Vector2 ParkedPosition = Center + new Vector2(0, -300);
        internal const ushort LightShivaModel = 4375;
        internal const ushort LightShivaTransformation = 546;
        internal const byte LightShivaModelAttributes = 0xFC;
        // 繁中服分支（2026-12-16）：P4 希瓦·米特隆的兩種外觀〔遊戲資料〕。BNpcBase 17833 本來的模型是 4375（同 LightShivaModel，白衣），
        // 變身表 Transformation 547 → ModelChara 4376（龍的型態，原作者 P4 各段生成時直接用的模型）。
        // 〔FF Logs 9 場〕賦形開始讀條後 9.08～9.12 秒，冰巫女得到武器狀態（2273，變身狀態）；參數 547、模型狀態 4 見〔記錄檔〕絕伊甸 2026-12-23。
        internal const ushort ArmoredShivaModel = 4376;
        internal const ushort ArmoredShivaTransformation = 547;
        internal const byte ArmoredShivaModelState = 4;
        internal const uint ArmoredShivaStance = 45;
        internal const uint RyneNameId = 9347;
        internal const uint GaiaNameId = 9326;

        internal const uint PandoraNameId = 13561;
        internal SimActor Pandora { get; private set; }
        internal SimActor Oracle { get; private set; }
        internal SimActor Shiva { get; private set; }
        internal SimActor Wyrm { get; private set; }

        /// <summary>
        /// 轉場演出用的蓋婭（繁中服分支，2026-12-15）：P2 絕對零度～永久冰晶時登場，P3 暗之巫女在她的位置出現時回收。
        /// 跨階段保留（ClearPhaseActors 不回收）；沒有生成時是 null。
        /// </summary>
        internal SimActor Gaia { get; private set; }

        /// <summary>
        /// 轉場演出用的希瓦·米特隆（繁中服分支，2026-12-15，使用者回報）：P2 永久冰晶打掉後留在場中，
        /// P3 開頭對蓋婭施法、把她變成暗之巫女後離場（P3 完整）。跨階段保留（ClearPhaseActors 不回收）；沒有時是 null。
        /// 和 Shiva 分開：換階段時 Shiva 的引用會清掉，下一個階段隱藏首領（U7aPreset.ConcealForTransition）時也不會把她藏起來。
        /// </summary>
        internal SimActor TransitionShiva { get; private set; }
        internal 未来的碎片 Crystal { get; private set; }

        /// <summary>在同一节点播放 NPC 语音并记录喊话。</summary>
        internal void Yell(SimActor actor, uint voice, ushort name, ushort text)
        {
            actor.PlayVoice(voice);
            // 上游 bf607e0：喊話交給客戶端顯示（頭頂氣泡或對白框），以前只寫日誌。名字用傳入的編號，不用施放者本身的
            // （P2 永久冰晶替蓋婭喊話）。顯示失敗不影響機制。
            try
            {
                PacketDispatcher.HandleNPCYellPacket(new NpcYellPacket { Speaker = actor.Id, NameId = name, NpcYellRowId = text });
            }
            catch (Exception error)
            {
                _host.LogWarning("NPC 喊話顯示失敗：" + error.Message);
            }
            LogNpcYell(actor.Id, name, text);
        }

        /// <summary>
        /// 繁中服分支（上游 bf607e0）：顯示副本的系統提示。不在絕 光暗未來殲滅戰的副本控制器底下時不送（同 ShowDialogue），
        /// 顯示失敗只記警告，不影響機制。
        /// </summary>
        internal void SystemMessage(uint messageId)
        {
            if (EntityManager.DirectorId != 0x800375BF)
                return;
            try
            {
                SystemLogMessage(messageId);
            }
            catch (Exception error)
            {
                _host.LogWarning($"系統提示 {messageId} 顯示失敗：{error.Message}");
            }
        }

        internal Scene(PluginHost host, SimEntityManager entities) : base(host, entities)
        {
            // 繁中服分支（2026-12-15）：使用者回報首領讀條完常停約一秒才出招（樂園絕技、破盾一擊）。
            // 讀條條結束後保持詠唱姿勢到出招；先只用在絕 光暗未來殲滅戰（見 CastPoseHold）。
            entities.HoldCastPoseUntilEffect = true;
        }

        internal void SpawnMechanicActor(uint id, uint name, ushort model, uint layout, Vector2 position, float heading,
            Action<SimActor> ready, bool visibleInEnemyList = false)
            => SpawnMechanicActor(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = id,
                BNpcNameId = name,
                ModelCharaId = model,
                LayoutId = layout,
                Pos = new Vector3(position, 0),
                Heading = heading,
                EnemyListVisibility = visibleInEnemyList
            }, ready);

        internal void SpawnMechanicActor(NetworkNpcSpawnSpec spec, Action<SimActor> ready, double timeoutSeconds = 5)
        {
            spec.Level = 100;
            spec.Targetable = false;
            EntityManager.SpawnNetworkBNpc(spec, ready, timeoutSeconds);
        }

        internal void PrepareFatebreaker(Action<SimActor> ready)
        {
            EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17819,
                BNpcNameId = 9707,
                ModelCharaId = 3021,
                LayoutId = 0xA55BF4,
                Pos = new Vector3(Center, 0),
                Heading = πf,
                Level = 100
            }, ready);
        }

        internal void PrepareOracle(Action<SimActor> ready, bool parked = false)
            => SpawnOracle(Center, () => ready(Oracle), 17831, 0xA55BFF, parked);

        /// <summary>生成冰巫女并设置开场形态，交给预设安排第一次普攻和建立仇恨的时刻。</summary>
        internal void PrepareIceMaiden(Vector2 position, float heading, bool lightForm, Action<SimActor> ready, bool parked = false)
        {
            var spec = IceMaidenSpec(position, heading, lightForm);
            Park(spec, parked);
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                Shiva = actor;
                if (lightForm)
                    actor.SetStatus(StatusId.武器状态, 0, LightShivaTransformation);
                HideIfParked(actor, parked);
                ready(actor);
            });
        }

        // 繁中服分支（2026-12-15）：冰巫女的生成參數抽出來（原作者的寫法，數值不變），轉場演出（SpawnTransitionShiva）共用。
        private static NetworkNpcSpawnSpec IceMaidenSpec(Vector2 position, float heading, bool lightForm)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17823,
                BNpcNameId = 12809,
                ModelCharaId = lightForm ? LightShivaModel : (ushort)4374,
                LayoutId = 0xA55BF8,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };
            if (lightForm)
            {
                spec.ModelAttributeFlags = LightShivaModelAttributes;
                spec.ModelState = 4;
            }
            return spec;
        }

        /// <summary>
        /// 全程 P2→P3（繁中服分支，2026-12-15）：P2 的冰巫女交給轉場演出（TransitionShiva），換階段時不回收，也不在敵對列表。
        /// </summary>
        internal void KeepShivaForTransition()
        {
            var shiva = Shiva;
            if (shiva == null || !shiva.IsActive)
                return;
            TransitionShiva = shiva;
            shiva.SetTargetable(false);
            shiva.SetEnemyListVisibility(false);
        }

        /// <summary>
        /// 單獨練習 P3 完整時生成轉場演出用的希瓦·米特隆（繁中服分支，2026-12-15）：外觀同 P2 結束時的冰巫女（光之形態），
        /// 不可選中、不在敵對列表。只是演出，呼叫端不必等她生成好。
        /// </summary>
        internal void SpawnTransitionShiva(Vector2 position, float heading)
        {
            var spec = IceMaidenSpec(position, heading, lightForm: true);
            spec.Targetable = false;
            spec.EnemyListVisibility = false;
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                actor.SetStatus(StatusId.武器状态, 0, LightShivaTransformation);
                RaiseUsurperHand(actor);
                TransitionShiva = actor;
            });
        }

        /// <summary>回收轉場演出用的希瓦·米特隆（繁中服分支，2026-12-15）。沒有時不做事。</summary>
        internal void ReleaseTransitionShiva()
        {
            var shiva = TransitionShiva;
            TransitionShiva = null;
            if (shiva == null || !shiva.IsActive)
                return;
            try
            {
                shiva.Despawn();
            }
            catch (Exception)
            {
                // 回收失敗不影響機制；本輪結束時會統一清理。
            }
        }

        /// <summary>按龙诗开场布置暗之巫女、希瓦、圣龙和满血水晶。</summary>
        internal void PrepareDarklit(Action<SimActor> ready, bool parked = false, bool armored = true)
        {
            var actorReady = WhenAllActorsReady(6, () => ready(Oracle));
            SpawnOracle(Center + new Vector2(0, 5), actorReady, parked: parked);
            // 繁中服分支（2026-12-16）：P4 完整從開場演出，希瓦先是白衣（armored: false），賦形之後才變成龍的型態（ArmorShiva）。
            SpawnShiva(Center, πf, actorReady, parked, armored ? ArmoredShivaModel : LightShivaModel);
            SpawnWyrm(Center, πf, actorReady, parked);
            SpawnCrystal(201481, actorReady);
        }

        /// <summary>
        /// 轉場測試用（繁中服分支，2026-12-15）：P4 結束時場上的希瓦·米特隆與暗之巫女。生成參數與站位同 PrepareDarklit，
        /// 不生成聖龍（P4 結束時不在場上〔推論〕）。主首領交給 ready 的是希瓦·米特隆。
        /// </summary>
        internal void PrepareP4Ending(Action<SimActor> ready)
        {
            var actorReady = WhenAllActorsReady(5, () => ready(Shiva));
            SpawnOracle(Center + new Vector2(0, 5), actorReady);
            SpawnShiva(Center, πf, actorReady);
            // 繁中服分支（2026-12-30）：實戰演出開頭北側的水晶、琳與蓋婭都還在。血量同時間結晶的練習。
            SpawnCrystal(169245, actorReady);
        }

        /// <summary>
        /// P4→P5 的演出開頭還看得到水晶裡的琳與蓋婭（繁中服分支，2026-12-30）：換階段前取出來，由 全程.PlayP4ToP5 照記錄檔的時間回收。
        /// </summary>
        internal (SimActor Crystal, SimActor[] Phantoms) TakeCrystalForTransition()
        {
            var result = (Crystal?.Actor, _crystalPhantoms.ToArray());
            _crystalPhantoms.Clear();
            return result;
        }

        private readonly List<SimActor> _crystalPhantoms = new List<SimActor>();

        internal void PrepareDarklitTargets()
        {
            EntityManager.SetSecondaryBossEnmity(Oracle);
            Oracle.FaceNetwork(0);
            Shiva.FaceNetwork(πf);
        }

        /// <summary>按时间结晶双读条的生成顺序、朝向、血量和仇恨布置同一组阶段实体。</summary>
        internal void PrepareCrystallizeTime(Action ready)
        {
            var actorReady = WhenAllActorsReady(6, ready);
            var south = Center + new Vector2(0, 5);
            SpawnShiva(south, 0, () =>
            {
                Shiva.SetPartyEnmity(alsoSetCombatTarget: false, 100, 40, 6, 6, 7, 7, 7, 7);
                actorReady();
            });
            SpawnOracle(Center, () =>
            {
                Oracle.SetPartyEnmity(alsoSetCombatTarget: false, 63, 100, 5, 5, 10, 10, 10, 10);
                actorReady();
            });
            SpawnCrystal(169245, actorReady, message => _host.LogVerbose("[時間結晶] " + message));
            SpawnWyrm(south, 0, actorReady);
        }

        /// <summary>生成本轮 P5 的潘多拉，完整阶段可指定开场血量和朝向。</summary>
        internal void PreparePandora(Action<SimActor> ready, float heading = πf, uint? maxHp = null, bool targetable = true, bool parked = false)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17839,
                BNpcNameId = PandoraNameId,
                LayoutId = 0xA55C06,
                Pos = new Vector3(Center, 0),
                Heading = heading,
                Level = 100
            };
            if (maxHp.HasValue)
                spec.MaxHp = maxHp.Value;
            Park(spec, parked);
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                Pandora = actor;
                if (!targetable)
                    actor.SetTargetable(false);
                HideIfParked(actor, parked);
                actor.SetPartyEnmity(Party.Count == 1 ? new[] { 100 } : new[] { 100, 32, 2, 2, 4, 4, 3, 3 });
                actor.FollowTopEnmity = EnmityFollowMode.FacingOnly;
                ready(actor);
            });
        }

        internal const float PandoraOpeningStunSeconds = 2;

        /// <summary>以满槽极限技开始 P5 练习，完整阶段先由辅助施法者击倒全队。</summary>
        internal void PreparePandoraParty(int playerSlot, bool openingStun)
        {
            if (openingStun)
                foreach (var actor in Party)
                    actor.SetStatus(StatusId.击倒, PandoraOpeningStunSeconds, 3783, Helpers[0]);
            // 繁中服分支：極限技量表是本機的介面，示範模式下要交給本人而不是替身（替身是模擬出來的角色，收不到只給本機的控制）。
            FillLimitBreakGauge(playerSlot);
            if (openingStun)
                EntityManager.Scheduler.ScheduleAfter(PandoraOpeningStunSeconds,
                    () => LogDirector(0x8000001B, 1), "全隊擊倒解除");
        }

        internal void FillLimitBreakGauge(int playerSlot)
            => EntityManager.ShowLimitBreakGauge(LocalPlayer ?? Party[playerSlot], 3, 30_000);

        /// <summary>初始化八人小队的开场仇恨，并让首领选中主坦。</summary>
        internal void SetTankTarget(SimActor boss)
        {
            // 繁中服分支（2026-12-14，使用者要求）：同一首領期間仇恨延續（P1 的罪壤斷、P2 各段開場不再重設成 MT 第一）。
            // 只有 P1完整／P2完整 打開 KeepEnmity；單獨練某一段時開關關著，照舊重設。Scene 每輪新建，開關不會殘留到下一輪。
            // 接續時不動仇恨表，只重新指定共同戰鬥目標，首領選中表裡第一位活著的人（GetPartyEnmityOrder 已排除陣亡者）。
            if (KeepEnmity && EntityManager.HasPartyEnmity(boss))
            {
                EntityManager.SetCombatTarget(boss);
                boss.Entity.SetNetworkTarget((boss.GetPartyEnmityOrder().FirstOrDefault() ?? Party[0]).Entity);
                TankTargetSet?.Invoke(boss);
                return;
            }
            boss.SetPartyEnmity(100, 85, 20, 20, 25, 25, 25, 25);
            boss.Entity.SetNetworkTarget(Party[0].Entity);
            TankTargetSet?.Invoke(boss);
        }

        /// <summary>
        /// 繁中服分支：<see cref="SetTankTarget"/> 指定完首領的仇恨與目標後觸發。重播用它在中途才出現的首領第一次被指定時補還原仇恨（見 U7aPreset.RestoreReplayEnmity）。
        /// 這是安全網〔推論〕：目前沒有任何情形會走到（從段落開始重播跑的是該段落自己的預設，首領開場就在場）。平常沒有人訂閱，不影響行為。
        /// </summary>
        internal event Action<SimActor> TankTargetSet;

        /// <summary>繁中服分支：為 true 時 <see cref="SetTankTarget"/> 沿用首領現有的仇恨表。預設 false。</summary>
        internal bool KeepEnmity { get; set; }

        internal void PointEffect(int helper, ActionId action, Vector2 position, float heading = 0,
            IEnumerable<SimActor> hitTargets = null)
        {
            var actor = PlaceHelper(helper, position, heading);
            actor.ExecuteActionEffect(action, actor, heading, hitTargets);
        }

        internal void TargetEffect(ActionId action, int target, IEnumerable<SimActor> hitTargets = null)
        {
            // 繁中服分支新增：已陣亡的人不會成為技能的目標（合併上游 f0c10d6 前這個檢查在 U7aPreset.TargetEffect）。
            if (Party[target].IsActive && Party[target].Entity.Hp != 0)
                PlaceHelper(target, Party[target].Pos).ExecuteActionEffect(action, Party[target], hitTargets: hitTargets);
        }

        internal void GroundEffect(int helper, ActionId action, Vector2 position, IEnumerable<SimActor> hit = null, float duration = 2.1f)
            => PlaceHelper(helper, position).ExecuteActionEffectAt(action, new Vector3(position, -0.0153f), 0, duration, hit, 8);

        private float _pandoraHeading = πf;
        internal float PandoraHeading => Pandora.FollowTopEnmity == EnmityFollowMode.Disabled ? _pandoraHeading : Pandora.Heading;
        internal int PandoraMainTank => Party.IndexOf(Pandora.GetPartyEnmityOrder().FirstOrDefault() ?? Party[0]);

        internal void FacePandora(float heading)
        {
            _pandoraHeading = heading;
            Pandora.ActorMove(Pandora.Pos3D, heading, 90);
        }

        internal void LockPandoraFacing()
        {
            _pandoraHeading = Pandora.Heading;
            Pandora.FollowTopEnmity = EnmityFollowMode.Disabled;
        }

        /// <summary>让本机通过絕 光暗未來殲滅戰的副本控制器播放指定角色的台词。</summary>
        internal void ShowDialogue(int playerSlot, uint textIndex, uint nameId, SimActor speaker = null)
        {
            var director = _host.ZoneService.ContentDirectorId;
            if (director != 0x800375BF)
                return;
            if (speaker == null && nameId == PandoraNameId)
                speaker = Pandora;
            // 由副本控制器读取原始台词、语音和显示时长。说话者存在时使用本场实体 ID。
            (LocalPlayer ?? Party[playerSlot]).ActorControlSelf(ActorControlCategory.DirectorUpdate, director, 0x80000027,
                // 繁中服分支：P4→P5 轉場臺詞由潘多拉說的時候潘多拉還沒生成，沒有實體時不指定說話者（2026-12-13 曾因此終止）。
                textIndex, 2, nameId, speaker != null && speaker.IsActive ? speaker.Id : SimCombatLog.NoTarget);
        }

        private void SpawnOracle(Vector2 position, Action ready, uint baseId = 17835, uint layoutId = 0xA55C02, bool parked = false)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = 9832,
                LayoutId = layoutId,
                Pos = new Vector3(position, 0),
                Heading = πf,
                Level = 100
            };
            Park(spec, parked);
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                Oracle = actor;
                HideIfParked(actor, parked);
                ready();
            });
        }

        private void SpawnShiva(Vector2 position, float heading, Action ready, bool parked = false, ushort model = ArmoredShivaModel)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17833,
                BNpcNameId = 12809,
                ModelCharaId = model,
                LayoutId = 0xA55C01,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };
            Park(spec, parked);
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                Shiva = actor;
                HideIfParked(actor, parked);
                ready();
            });
        }

        /// <summary>
        /// 繁中服分支（2026-12-16）：P4 希瓦·米特隆從白衣變成龍的型態。做法同原作者 P2 的 SwapArmor（GainEffect 與武器狀態，
        /// 參數是變身表的列）；P2 那邊另外改的模型屬性與姿態是光之形態專用的，這裡不改〔推論〕。
        /// </summary>
        internal void ArmorShiva(bool animate = true)
        {
            if (Shiva == null || !Shiva.IsActive)
                return;
            // 繁中服分支（2026-12-23）：〔記錄檔〕變身當下伺服器先送 SetModelState 4，再給武器狀態 547。原本漏了這個，變身動畫沒有播（使用者回報）。
            // 重播從變身之後接續時（animate: false）不送，直接是變身後的樣子。
            // StanceChange 45 啟動變身流程（動畫 4574 → 換模型 → 4562）〔遊戲資料：StanceChange 45 → Transformation 547〕，做法同原作者 P2 的 SwapArmor。
            // ACT 記錄檔不收這種封包，所以記錄檔裡看不到；變身後 0.73 秒模型重新載入和這個流程相符〔推論〕。
            if (animate)
            {
                Shiva.SetModelState(ArmoredShivaModelState);
                Shiva.ActorControl(ActorControlCategory.StanceChange, ArmoredShivaStance);
            }
            Shiva.ActorControl(ActorControlCategory.GainEffect, (uint)StatusId.武器状态, ArmoredShivaTransformation);
            Shiva.SetStatus(StatusId.武器状态, 0, ArmoredShivaTransformation);
        }

        private void SpawnWyrm(Vector2 position, float heading, Action ready, bool parked = false)
        {
            var spec = new NetworkNpcSpawnSpec
            {
                BNpcBaseId = 17834,
                BNpcNameId = 9324,
                Pos = new Vector3(position, 0),
                Heading = heading,
                Level = 100
            };
            Park(spec, parked);
            EntityManager.SpawnNetworkBNpc(spec, actor =>
            {
                Wyrm = actor;
                Wyrm.SetTargetable(false);
                HideIfParked(actor, parked);
                ready();
            });
        }

        // 繁中服分支：停放的首領生成在停放點、不可選中（假隊員只打可選中的目標），就緒後不顯示；
        // 出場時由各階段移到出場位置、顯示並設為可選中（見 U7aPreset.ParksBosses）。
        private static void Park(NetworkNpcSpawnSpec spec, bool parked)
        {
            if (!parked)
                return;
            spec.Pos = new Vector3(ParkedPosition, 0);
            spec.Targetable = false;
        }

        private static void HideIfParked(SimActor actor, bool parked)
        {
            if (parked)
                actor.Entity.DisableDraw();
        }

        /// <summary>
        /// 整場串接換階段時清場（繁中服分支新增）：回收上一個階段的首領與機制實體，只留下小隊、寵物與輔助施法者。
        /// 階段實體的引用一併清掉，避免後面的階段誤用已回收的水晶。
        /// 繁中服分支（2026-12-15）：keepForTransition 是轉場演出還要用、由呼叫端自己回收的實體（P4→P5 的希瓦與暗之巫女），引用一樣清掉；可以是 null。
        /// </summary>
        internal void ClearPhaseActors(params SimActor[] keepForTransition)
        {
            var keep = new HashSet<SimActor>(Party);
            foreach (var actor in keepForTransition ?? new SimActor[0])
                if (actor != null)
                    keep.Add(actor);
            keep.UnionWith(Helpers);
            if (LocalPlayer != null)
                keep.Add(LocalPlayer);
            // 繁中服分支（2026-12-15）：轉場演出用的蓋婭與希瓦·米特隆跨階段保留，由 P3 完整回收。
            if (Gaia != null)
                keep.Add(Gaia);
            if (TransitionShiva != null)
                keep.Add(TransitionShiva);
            foreach (var actor in EntityManager.SnapshotActors())
            {
                if (keep.Contains(actor) || actor.PetOwner.HasValue || !actor.IsActive)
                    continue;
                try
                {
                    // 留 2 秒讓倒下或離場的動作播完；下一個階段的首領同時開始生成。
                    actor.Despawn(2, "回收上一個階段的實體");
                }
                catch (Exception)
                {
                    // 個別實體回收失敗不影響換階段；本輪結束時會統一清理。
                }
            }
            Crystal = null;
            _crystalPhantoms.Clear();
            Pandora = null;
            Oracle = null;
            Shiva = null;
            Wyrm = null;
        }

        /// <summary>在通关场景北侧生成琳和盖娅。</summary>
        internal void SpawnClearActors()
        {
            Spawn(GaiaBaseId, GaiaNameId, 99, GaiaScale, GaiaEquipment);
            Spawn(10069, RyneNameId, 101, 0.84f,
                new uint[] { 0, 0x123C8, 0x126AF, 0x123C8, 0x123C8, 0, 0, 0, 0, 0 });

            void Spawn(uint baseId, uint nameId, float x, float scale, uint[] equipment)
            {
                var spec = StoryNpcSpec(baseId, nameId, new Vector3(x, 92.5f, 0), 0, equipment);
                EntityManager.SpawnNetworkBNpc(spec, actor => actor.Entity.Scale = scale);
            }
        }

        // 繁中服分支（2026-12-15）：蓋婭的外觀抽出來，轉場演出（SpawnGaia）和原作者的通關場景共用同一份。
        private const uint GaiaBaseId = 17830;
        private const float GaiaScale = 0.83f;
        private static readonly uint[] GaiaEquipment = { 0x10001, 0x10001, 0x10001, 0x10001, 0x10001, 0, 0, 0, 0, 0 };

        /// <summary>通關場景的琳與蓋婭用的生成參數（原作者的寫法，繁中服分支抽成方法）。</summary>
        private static NetworkNpcSpawnSpec StoryNpcSpec(uint baseId, uint nameId, Vector3 position, float heading, uint[] equipment)
            => new NetworkNpcSpawnSpec
            {
                BNpcBaseId = baseId,
                BNpcNameId = nameId,
                Pos = position,
                Heading = heading,
                Equipment = equipment,
                DisplayFlags = 0x40008,
                CharacterDataFlags = 0,
                Targetable = false,
                EnemyListVisibility = false
            };

        /// <summary>
        /// 生成轉場演出用的蓋婭（繁中服分支，2026-12-15）：外觀同原作者的通關場景，不可選中、不在敵對列表。
        /// 只是演出，呼叫端不必等她生成好。生成逾時和其他實體一樣會終止模擬（SimEntityManager 的生成期限）。
        /// </summary>
        internal void SpawnGaia(Vector2 position, float heading, Action<SimActor> ready = null)
            // 繁中服分支（2026-12-23，使用者回報看不到蓋婭搥冰塊）：原本沿用通關場景的生成參數，自己指定了裝備，
            // 生成時就不會補武器，手上沒有槌子；顯示旗標也不是戰鬥用的。改成不指定裝備，由 BNpcBase 17830 的 NpcEquip 2004
            // 補上身體與槌子（主手 w8019 b0004）〔遊戲資料〕，旗標用戰鬥 NPC 的預設值〔推論：和其他首領相同〕。
            => SpawnMechanicActor(new NetworkNpcSpawnSpec
            {
                BNpcBaseId = GaiaBaseId,
                BNpcNameId = GaiaNameId,
                Pos = new Vector3(position, 0),
                Heading = heading,
                CharacterDataFlags = 0,
                Targetable = false,
                EnemyListVisibility = false
            }, actor =>
            {
                actor.Entity.Scale = GaiaScale;
                Gaia = actor;
                ready?.Invoke(actor);
            });

        /// <summary>
        /// 倒下的演出（繁中服分支，2026-12-15）：照原作者 P5 潘多拉倒下（P5完整.DefeatPandora）的寫法，血量歸零、播死亡動作、設成死亡狀態。
        /// 不用 TakeDamage：依輸出扣血時血量可能已經是 0，TakeDamage 不會播死亡動作（審查意見）。
        /// </summary>
        internal static void PlayDeath(SimActor actor)
        {
            if (actor == null || !actor.IsActive)
                return;
            actor.Entity.SetNetworkVitals(0);
            actor.ActorControl(ActorControlCategory.ResetActionTimeline);
            actor.ActorControl(ActorControlCategory.DeathAnimation);
            actor.ActorControl(ActorControlCategory.SetCharacterMode, 2);
        }

        /// <summary>
        /// 讓轉場演出用的蓋婭維持單膝跪地（繁中服分支，2026-12-15，使用者回報碎冰擊後應該一直跪著）。
        /// 設模型狀態（同原作者凍結幻影姿勢的做法），之後出招播完會回到跪姿。沒有蓋婭時不做事。見 TransitionData.GaiaKneelModelState。
        /// </summary>
        internal void KneelGaia()
        {
            var gaia = Gaia;
            if (gaia != null && gaia.IsActive)
                gaia.ActorControl(ActorControlCategory.SetModelState, Data.TransitionData.GaiaKneelModelState);
        }

        /// <summary>永久冰晶破碎後的碎冰（場效 0x19）正在場上（繁中服分支，2026-12-23）。</summary>
        internal bool IceShardsShown { get; set; }

        /// <summary>全程 P2→P3：碎冰留到換階段的演出中途才收（FullRun.EndPhase），P2 收尾時不收。</summary>
        internal bool KeepIceShards { get; set; }

        /// <summary>收起碎冰。沒有顯示時不做事。</summary>
        internal void ClearIceShards()
        {
            KeepIceShards = false;
            if (!IceShardsShown)
                return;
            IceShardsShown = false;
            PlayMapEffect(0x19, 0x8, 4);
        }

        /// <summary>希瓦·米特隆舉著手的姿態（單獨練習 P3 完整、轉場測試時補上 P2 結尾的樣子）。</summary>
        internal static void RaiseUsurperHand(SimActor shiva)
        {
            if (shiva != null && shiva.IsActive)
                shiva.ActorControl(ActorControlCategory.SetModelState, Data.TransitionData.UsurperRaisedModelState);
        }

        /// <summary>回收轉場演出用的蓋婭（繁中服分支，2026-12-15）。沒有蓋婭時不做事。</summary>
        internal void ReleaseGaia()
        {
            var gaia = Gaia;
            Gaia = null;
            if (gaia == null || !gaia.IsActive)
                return;
            try
            {
                gaia.Despawn();
            }
            catch (Exception)
            {
                // 回收失敗不影響機制；本輪結束時會統一清理。
            }
        }

        private void SpawnCrystal(uint health, Action ready, Action<string> logHit = null)
        {
            // 水晶、琳和盖娅是独立实体。幻影先播放动作，再冻结在指定姿势。
            var specs = new[]
            {
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17841, BNpcNameId = 13559, LayoutId = 0xA55C07,
                    Pos = new Vector3(未来的碎片.Position, 0), Heading = 0,
                    MaxHp = 201481, Hp = health, DisplayFlags = 0x40003,
                    EnemyListVisibility = false
                },
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17844, BNpcNameId = 9829, LayoutId = 0xA5AF23,
                    Pos = new Vector3(未来的碎片.Position + new Vector2(0.7124f, 0), 0), Heading = -0.837806f,
                    MaxHp = 188300, ModelState = 7, Targetable = false
                },
                new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = 17845, BNpcNameId = 9830, LayoutId = 0xA5AF24,
                    Pos = new Vector3(未来的碎片.Position - new Vector2(0.7124f, 0), 0), Heading = 1.221691f,
                    MaxHp = 188300, ModelState = 121, Targetable = false
                }
            };

            foreach (var spec in specs)
            {
                spec.Level = 100;
                spec.CharacterDataFlags = 1;

                // 幻影的视觉高度由永久「浮空」状态控制。
                if (spec.BNpcBaseId != 17841)
                    spec.InitialStatuses = new[]
                    {
                        new CommonSpawnData.StatusEffect
                        {
                            StatusId = 1390, Param = 200, SourceObjectId = 0xE0000000
                        }
                    };

                EntityManager.SpawnNetworkBNpc(spec, actor =>
                {
                    if (spec.BNpcBaseId == 17841)
                    {
                        Crystal = new 未来的碎片(actor, (slot, mask) => PlayMapEffect(slot, mask), logHit);
                        ready();
                        return;
                    }

                    // 不继承前一阶段的显示标志；保留不可选中，但让人物正常绘制。
                    var ryne = spec.BNpcBaseId == 17844;
                    _crystalPhantoms.Add(actor);
                    actor.ActorControl(ActorControlCategory.PlayActionTimeline, ryne ? 11415u : 3207u);
                    EntityManager.Scheduler.ScheduleAfter(1.084, () =>
                    {
                        actor.ActorControl(ActorControlCategory.SetModelState, ryne ? 5u : 31u);
                        ready();
                    }, "凍結水晶內的幻影");
                });
            }
        }
    }
}
