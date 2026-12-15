using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-11，依使用者要求「就算跟真實副本有落差也無所謂」製作，沒有實戰記錄檔可對照）。
    //
    // 資料來源與可信度：
    // 〔BossMod〕awgil/ffxiv_bossmod 的 FRU 模組（FRUEnums、FRUStates、P2AbsoluteZero）：實體與技能編號、技能範圍、
    //   光水晶在離場中 15 米的正點、暗水晶在離場中 8 米的斜點、擊退 10 米、各段相隔的秒數。
    // 〔cactbot〕futures_rewritten.txt：暗水晶扇形與光水晶圓圈每一次的時間。
    // 〔遊戲資料〕繁中服客戶端的 BNpcBase、BNpcName、Action、Status 表：模型編號、名稱編號、讀條時間、範圍、凍結狀態的編號。
    // 〔攻略〕使用者提供的日野攻略（Lily Doll 巨集）：站位與分工。
    // 〔FF Logs〕2026-12-12 用一份公開的通關紀錄（FF Logs API 抓的敵方事件）校正：凍結的狀態編號與秒數、水晶出現、
    //   每一次扇形／圓圈／連線攻擊的讀條時間、光水晶倒下、蓋婭擊碎永久冰晶的時間。這些是一場的實測值，光水晶倒下的時間取決於輸出。
    // 〔自訂〕沒有資料、自己定的：出血區域持續多久、隊員的走位。模擬不計算血量，光水晶和永久冰晶都是時間到就倒。
    [PhaseSelectionOrder(2.4)]
    internal sealed class P24绝对零度 : U7aPreset
    {
        public override PhaseData Phase => Scene.P2;
        public override string Name => "P2-4 絕對零度～永久冰晶";
        public override string Author => "Claude（依 BossMod、cactbot、遊戲資料與日野攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 14);
        public override string Description =>
            "繁中版新增。時間照一份公開通關紀錄（FF Logs）校正過，位置取自公開資料，沒有在遊戲裡實測。不計算血量：光水晶與永久冰晶照那一場的時間倒下。\n\n" +
            "絕對零度讀條 10 秒，全體傷害後從場中擊退 10 米並凍結約 16 秒。之後場上出現四個光水晶（正點）與四個暗水晶（斜點）。\n" +
            "· 光水晶：對最近的人腳下放圓圈（半徑 7 米，3.3 秒後爆炸）；之後改成連線最近的人，約每 2 秒打一次並留下出血區域（踩到即死）。\n" +
            "· 暗水晶：對最近的人放細長扇形（3.3 秒後發動）。扇形不能打到光水晶和其他人。\n\n" +
            "日野站位：近戰在正點引導光水晶的圓圈，MT 北、ST 南、D1 西、D2 東，各自在自己的光水晶外側；\n" +
            "遠程在斜點引導暗水晶的扇形，D3 西北、H2 東北、H1 西南、D4 東南，站在自己的暗水晶外側，讓扇形朝場外。\n\n" +
            "只判定你自己：踩到圓圈、出血區域，被別人的扇形打到，或你引導的扇形打到光水晶或其他人時提示。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option() };

        // ── 編號 ──〔BossMod〕〔遊戲資料〕
        private const uint LightCrystalBase = 17827, LightCrystalName = 13555;
        private const ushort LightCrystalModel = 4353;
        private const uint DarkCrystalBase = 17828, DarkCrystalName = 13556;
        private const ushort DarkCrystalModel = 4354;
        private const uint IceVeilBase = 17829, IceVeilName = 9358;
        private const ushort IceVeilModel = 476;
        private const uint AbsoluteZero = 0x9D20, AbsoluteZeroHit = 0x9D8D, SwellingFrost = 0x9D21;
        private const uint HiemalStormVisual = 0x9D3F, HiemalStorm = 0x9D40, HiemalRay = 0x9D41;
        private const uint SinboundBlizzardVisual = 0x9D42, SinboundBlizzard = 0x9D46, EndlessIceAge = 0x9D43;
        private const uint RayTether = 84;
        private const uint RayVoidzoneObject = 0x1EA1CB;
        // 〔FF Logs〕實戰的凍結是狀態 1150（繁中版名稱「凍結」）。
        private const ushort Frozen = 1150;
        private const uint Icecrusher = 0x9CB9;

        // ── 時間 ──以絕對零度開始讀條為 0 秒。〔FF Logs〕除註明的以外都是那份通關紀錄的實測值（開始讀條的時間）。
        private const float CastSeconds = 10;
        private const double RaidwideAt = 10.9;
        private const double KnockbackAt = 13.2;
        private const double FreezeAt = 13.71;
        // 〔FF Logs〕光水晶與暗水晶在 32.16 秒有第一個動作，光水晶約 32.7～34.7 秒開始被打；永久冰晶 35.73 秒可以選中。
        // （原本把 35.72 當成水晶出現的時間，2026-12-12 改。）
        private const double CrystalsAppearAt = 32.16;
        private const double CrystalsAt = 35.72;
        // 〔FF Logs〕九場紀錄：光水晶的血量上限 1,628,795；最後一下在倒下（死亡事件）前約 2.0 秒，開始被打約在出現後 0.5 秒。
        private const uint LightCrystalMaxHp = 1628795;
        private const double LightCrystalHitsFrom = CrystalsAppearAt + 0.5;
        private const double LightCrystalDeathDelay = 2.0;
        private const double EnrageCastAt = 36.75;
        private const float EnrageCastSeconds = 40;
        private const float BaitCastSeconds = 3.3f;
        private static readonly double[] ConeCastsAt = { 41.83, 47.22, 52.58, 57.97, 63.36, 68.74 };
        private static readonly double[] StormCastsAt = { 42.85, 46.15, 49.50, 52.76, 56.05, 59.35 };
        // 連線攻擊的命中時間（那一場只有三次，之後被連線的光水晶就倒了）。
        private static readonly double[] RayHitsAt = { 52.93, 54.99, 57.04 };
        // 〔自訂〕出血區域持續多久沒有資料（從連線命中算起）。
        private const double VoidzoneSeconds = 8;
        // 〔BossMod〕出血區域在連線命中後約 0.7 秒出現。
        private const double VoidzoneAppearAfter = 0.7;
        // 〔推論〕出現後多久開始傷人沒有資料；使用者選定出現後 1 秒才判定（2026-12-12）。
        // 原本命中後 0.7 秒就判定、而且命中當下就顯示，加上 0.35 秒的位置延遲，實際只有約 0.35 秒可以跑（使用者回報）。
        private const double VoidzoneActiveAfter = VoidzoneAppearAfter + 1.0;
        // 光水晶倒下的時間取自那一場；哪一個先倒沒有資料，〔自訂〕依北、東、南、西的順序。
        private static readonly double[] LightCrystalDiesAt = { 57.12, 58.82, 59.22, 61.62 };
        // 暗水晶停止、蓋婭放碎冰擊 72.84～72.92；永久冰晶消失 76.98。
        private const double GaiaAt = 72.84;
        // 〔FF Logs〕九場紀錄：碎冰擊在讀條 2.00～2.05 秒後命中永久冰晶，未減傷的傷害都是 1,256,902（血量上限 2,513,805 的 50%）；
        // 永久冰晶剩不到 50% 時剛好打倒，否則由隊伍在無盡冰河讀完前補完（兩場是這樣）。
        private const double GaiaHitAt = GaiaAt + 2;
        private const double GaiaHitShare = 0.5;
        internal const double IceVeilBreaksAt = 76.98;
        // 凍結 13.71 到 29.62。
        private const double FrozenSeconds = 15.91;

        // ── 位置 ──〔BossMod〕
        private const float LightCrystalRadius = 15;
        private const float DarkCrystalRadius = 8;
        private const float KnockbackDistance = 10;
        private static readonly ActionArea StormArea = ActionArea.Circle(7);
        private static readonly ActionArea RayArea = ActionArea.Circle(4);
        // 〔BossMod〕扇形的半角是 10 度，長 50 米。
        private static readonly ActionArea ConeArea = ActionArea.Cone(50, 20);
        // 〔攻略〕日野站位，以 Dir8 表示（0 北、逆時針）：近戰在正點引導光水晶，MT 北、ST 南、D1 西、D2 東；
        //   遠程在斜點引導暗水晶，D3 西北、H2 東北、H1 西南、D4 東南。
        // 2026-12-14 使用者指出暗水晶應由遠程引導，並給了上面的方位；日野攻略的巨集頁（Lodestone 5500375，P2 雜魚階段）
        //   也寫「近接：円AoE誘導、誘導する光水晶を攻撃」「遠隔：扇誘導、時計回りの光水晶を攻撃」。
        // 2026-12-12 曾改成和光之海嘯同一套八方（MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北），
        //   那樣補師站光水晶、近戰 DPS 站暗水晶，和上面的分工不合，2026-12-14 改掉。
        // 之前照「擊退時 MT 組在 1、A、4、D，ST 組在 B、2、C、3」排成 H1 東北、H2 西南、D1 西、D2 東，
        // 使用者後來說明那句是口誤，講的是鑽石星塵的擊退（P21 已照那樣做），絕對零度沒有另外的擊退分組。
        private static readonly int[] JpDir8 = { 0, 4, 3, 7, 2, 6, 1, 5 };
        // 水晶與永久冰晶在進入 P2 時就生成，待命到冰晶階段。原本放在 60 米外，場上看得到（使用者回報場外有一顆紫色水晶），
        // 改成和 P1 樂園絕技的分身一樣放在 300 米外。
        private static Vector2 Parked => Center + new Vector2(0, -300);

        private readonly SimActor[] _light = new SimActor[4];
        private readonly SimActor[] _dark = new SimActor[4];
        private readonly bool[] _lightAlive = new bool[4];
        private readonly int[] _stormStep = new int[8];
        private readonly List<(Vector2 Center, double From, double Until, bool[] Reported)> _voidzones
            = new List<(Vector2, double, double, bool[])>();
        private SimActor _iceVeil;
        // 依輸出扣血：永久冰晶。紀錄的時間以 P2 零點計，絕對零度在那一場的 179.35 秒開始讀條。
        private const double LogAbsoluteZeroAt = 179.35;
        private BossHealth _iceVeilHealth;
        private bool _crystalsActive;
        private bool _floorFrozen;
        private int _voidzoneCount;
        private bool _voidzoneObjectFailed;

        protected override double OpeningLeadIn => 3;

        // 輔助施法者：0–3 扇形、4–7 圓圈、8–11 連線攻擊。
        public P24绝对零度() : base(12, LightCrystalName)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready)
            => Scene.PrepareIceMaiden(Center, 0, lightForm: true, ready: ready);

        protected override SimPosition InitialPartyPosition(int slot) => PreKnockbackSpot(slot);

        protected override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(9, ready);
            for (var i = 0; i < 4; i++)
            {
                var index = i;
                Spawn(LightCrystalBase, LightCrystalName, LightCrystalModel, actor => _light[index] = actor, LightCrystalMaxHp);
                Spawn(DarkCrystalBase, DarkCrystalName, DarkCrystalModel, actor => _dark[index] = actor);
            }
            Spawn(IceVeilBase, IceVeilName, IceVeilModel, actor => _iceVeil = actor);

            void Spawn(uint baseId, uint nameId, ushort model, Action<SimActor> assign, uint maxHp = 10000)
                => Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = baseId,
                    BNpcNameId = nameId,
                    ModelCharaId = model,
                    MaxHealthPoints = maxHp,
                    Pos = new Vector3(Parked, 0),
                    Heading = 0
                }, actor =>
                {
                    assign(actor);
                    actorReady();
                });
        }

        protected override void BeforeMainTimeline()
        {
            ScheduleAtOrNow(-3, () => Scene.SetTankTarget(Scene.Shiva), "冰巫女仇恨");
            // 繁中服分支（2026-12-14）：串接執行（P2 完整、全程）時不放這次普攻。
            // 〔FF Logs〕9 場公開通關紀錄裡，絕對零度開始讀條前的普攻在 −6.33、−3.30 秒，−2.94 秒原地跳躍一次，
            // −2 秒沒有普攻；這三個動作由 P2 完整安排。單獨練習時照舊。
            if (!Embedded)
                ScheduleAtOrNow(-2, () => AttackTopEnmity(ActionId.AA_P2), "冰巫女普攻");
            ScheduleAtOrNow(-3, () => MoveAll(PreKnockbackSpot, 0.5, KnockbackAt - 0.2), "擊退前各自站在自己的方位");
        }

        // ── 站位 ──

        private static bool IsCardinal(int slot) => JpDir8[slot] % 2 == 0;

        /// <summary>擊退前離場中 6 米，擊退 10 米後落在 16 米處，不會碰到場邊。〔自訂〕</summary>
        private static SimPosition PreKnockbackSpot(int slot)
            => SimPosition.AnnularSector(Center, 6, JpDir8[slot].Dir8ToRad(), 0.3f, 2.0.Deg());

        /// <summary>水晶階段的基本站位：正點的人在光水晶外側（離場中 19 米），斜點的人在暗水晶外側（離場中 9.5 米）。</summary>
        private static Vector2 DutyPoint(int slot, double offsetDegrees = 0)
            => Center + Polar(IsCardinal(slot) ? 19 : 9.5f, JpDir8[slot].Dir8ToRad() + offsetDegrees.Deg());

        private static Vector2 LightCrystalPosition(int index) => Center + PolarDir8(LightCrystalRadius, index * 2);
        private static Vector2 DarkCrystalPosition(int index) => Center + PolarDir8(DarkCrystalRadius, index * 2 + 1);

        /// <summary>
        /// 正點隊員躲圓圈的走法〔自訂〕：前三次圓圈在自己方位兩側各 12 度的兩個點之間來回（相距約 7.9 米）。
        /// </summary>
        private void StepCardinals()
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsCardinal(slot) || !_lightAlive[JpDir8[slot] / 2])
                    continue;
                var angle = ++_stormStep[slot] % 2 == 0 ? -12 : 12;
                Move(slot, Spot(DutyPoint(slot, angle), 0.3f), Now + 1.6, Now + 30, urgent: true);
            }
        }

        /// <summary>
        /// 連線攻擊開始後正點隊員的走法〔自訂，2026-12-12 改〕：每個時間點衝刺到下一個點（半徑、相對自己方位的角度）。
        /// 原本沿場邊每次走 13 度，會走回剛放下的圓圈裡（使用者回報示範替身陣亡）。
        /// 第一版在遊戲裡失敗：判定用 0.35 秒前的位置，被打到才起跑的話圓圈會放在起跑點、出血區域也跑不出去。
        /// 現在在機制前提早起跑（Lead 秒），讓圓圈與出血區域落在身後。
        /// 這組點用 tools/sim/p24_dodge_check.py 檢查過（跑速 6、衝刺 7.8 米／秒，反應延遲 0.35～0.65 秒都試過）：
        /// 不進入圓圈與出血區域、圓圈與連線攻擊不波及斜點的隊友、自己仍是離自己的光水晶最近的人，最小安全距離約 0.5 米。
        /// </summary>
        internal static readonly (double At, double Lead, float Radius, double Degrees)[] CardinalDodges =
        {
            (52.76, 0.6, 11, 32),      // 第四次圓圈＋第一次連線：往內退到光水晶內側
            (54.99, 1.2, 19.5f, -32),  // 第二次連線
            (57.04, 0.6, 19.5f, 0),    // 第三次連線
            (59.35, 0, 14, -24)        // 第六次圓圈（只剩最後一個光水晶時）
        };

        private void DodgeCardinals(float radius, double degrees)
        {
            for (var slot = 0; slot < 8; slot++)
            {
                if (!IsCardinal(slot) || !_lightAlive[JpDir8[slot] / 2])
                    continue;
                var position = Center + Polar(radius, JpDir8[slot].Dir8ToRad() + degrees.Deg());
                // 到位時間故意排得很緊，讓隊員衝刺（7.8 米／秒）。
                Move(slot, Spot(position, 0.2f), Now + 0.3, Now + 30, urgent: true);
            }
        }

        // ── 時間軸 ──

        protected override SimTimeline BuildExercise()
        {
            var timeline = new SimTimeline()
                .At(0, () => CastFrom(Scene.Shiva, (ActionId)AbsoluteZero, CastSeconds), "絕對零度讀條")
                // 〔FF Logs 兩場〕冰巫女在絕對零度讀完的那一刻（讀條開始後約 10.0 秒、全體傷害前 0.9 秒）變成無法選中。
                .At(RaidwideAt - 0.9, () => Scene.Shiva.SetTargetable(false), "冰巫女無法選中")
                .At(RaidwideAt, () => Scene.Shiva.ExecuteActionEffect(AbsoluteZeroHit, Scene.Shiva, null, AliveParty, 8, 2.1f), "絕對零度全體傷害")
                .At(KnockbackAt, SwellingFrostKnockback, "擊退並凍結")
                .At(FreezeAt, FreezeArena, "冰巫女被冰封，場地結冰")
                .At(FreezeAt + FrozenSeconds, () => MoveAll(slot => Spot(DutyPoint(slot, IsCardinal(slot) ? -12 : 0), 0.3f),
                    CrystalsAt - 1, 200), "解凍後到水晶階段的站位")
                .At(CrystalsAppearAt, ShowCrystals, "光水晶與暗水晶出現")
                .At(CrystalsAt, ShowIceVeil, "永久冰晶可以選中")
                .At(EnrageCastAt, () => _iceVeil.Cast(EndlessIceAge, target: _iceVeil, castTime: EnrageCastSeconds, executeOnFinish: false),
                    "永久冰晶讀條（時間切）")
                .At(GaiaAt, GaiaStrikes, "蓋婭的碎冰擊，暗水晶停止")
                .At(GaiaHitAt, () => _iceVeilHealth?.Strike(FruDamageData.IceVeil.MaxHp * GaiaHitShare), "碎冰擊命中永久冰晶（血量上限的 50%）")
                .At(EnrageCastAt + EnrageCastSeconds, CheckIceVeilEnrage, "無盡冰河讀完")
                .At(IceVeilBreaksAt, BreakIceVeil, "永久冰晶被擊碎")
                .At(IceVeilBreaksAt + 0.5, Complete, "永久冰晶階段結束");

            // 臺詞：灰機 wiki〈光暗未来绝境战〉的副本台詞（2026-12-13 使用者提供）。誰說、在哪個機制說取自 wiki；
            // wiki 沒寫觸發條件的句子只知道順序，秒數是〔推論〕。23、24 號在 P2→P3 轉場（FullRun.TransitionLines）。
            InferredLine(timeline, 0, 16, UsurperName, "絕對零度讀條：那就利用你體內的光之力吧");
            InferredLine(timeline, 3.5, 17, RyneName, "絕對零度讀條：不行……不會讓你得逞的");
            InferredLine(timeline, FreezeAt, 18, RyneName, "永久冰晶：啊——");
            InferredLine(timeline, FreezeAt + 3, 19, GaiaName, "永久冰晶：琳！");
            InferredLine(timeline, FreezeAt + 6, 20, GaiaName, "永久冰晶：她的靈魂會承受不住");
            InferredLine(timeline, CrystalsAppearAt - 1, 21, GaiaName, "永久冰晶：哈——");
            InferredLine(timeline, CrystalsAppearAt + 1.5, 22, GaiaName, "永久冰晶：延遲詠唱！");

            foreach (var at in ConeCastsAt)
            {
                var castAt = at;
                timeline.At(castAt, () => CastCones(castAt), "暗水晶瞄準最近的人");
            }
            foreach (var at in StormCastsAt)
            {
                var castAt = at;
                timeline.At(castAt, () => CastStorms(castAt), "光水晶在最近的人腳下放圓圈");
            }
            foreach (var at in RayHitsAt)
                timeline.At(at, HitRays, "光水晶的連線攻擊");
            foreach (var dodge in CardinalDodges)
            {
                var step = dodge;
                timeline.At(step.At - step.Lead, () => DodgeCardinals(step.Radius, step.Degrees), "正點隊員躲圓圈與出血區域");
            }
            for (var i = 0; i < LightCrystalDiesAt.Length; i++)
            {
                var index = i;
                timeline.At(LightCrystalDiesAt[index], () => KillLightCrystal(index), "光水晶被打倒");
            }
            return timeline;
        }

        private void SwellingFrostKnockback()
        {
            var helper = Scene.PlaceHelper(0, Center);
            helper.ExecuteActionEffect(SwellingFrost, helper, null, AliveParty, 8, 2.1f);
            SimKnockback.Resolve(Scheduler, AliveParty, KnockbackEffect.Radial(Center, KnockbackDistance, 0.6f),
                suspendFor: FreezeAt - KnockbackAt + FrozenSeconds, name: "從場中擊退");
        }

        private void FreezeArena()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                if (IsAlive(slot))
                    Scene.Party[slot].SetStatus(Frozen, (float)FrozenSeconds, 0, Scene.Shiva);

            Scene.Shiva.StopCasting();
            Scene.Shiva.SetTargetable(false);
            Scene.Shiva.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
            Scene.SetCombatTarget(null);
            // 場地效果的編號與數值取自原作者的 Scene.P25 與「P2-1 鑽石星塵」。
            Scene.PlayMapEffect(0x17, 0x20, 16);
            Scene.PlayMapEffect(0x18, 0x2, 1);
            _floorFrozen = true;
            _iceVeil.ActorSetPos(new Vector3(Center, 0), 0);
        }

        private void ShowCrystals()
        {
            for (var i = 0; i < 4; i++)
            {
                _light[i].ActorSetPos(new Vector3(LightCrystalPosition(i), 0), 0);
                _light[i].SetTargetable(true);
                _light[i].SetEnemyListVisibility(true);
                _lightAlive[i] = true;
                _dark[i].ActorSetPos(new Vector3(DarkCrystalPosition(i), 0), 0);
                _dark[i].SetTargetable(true);
                // 光水晶的血量照紀錄的時間播放（使用者回報光水晶不扣血）：開始被打到最後一下之間等速下降，
                // 倒下（KillLightCrystal）前約 2 秒剩 1 點。不是依實際輸出計算。
                var lastHitAt = LightCrystalDiesAt[i] - LightCrystalDeathDelay;
                new SimHealthTrack((0, LightCrystalMaxHp), (lastHitAt - LightCrystalHitsFrom, 1u))
                    .Play(_light[i], Scheduler, Origin + LightCrystalHitsFrom);
            }
            _crystalsActive = true;
            _host.LogSim("永久冰晶階段：光水晶在正點，暗水晶在斜點。光水晶的血量照實戰紀錄的時間下降，依北、東、南、西的順序倒下。");
            Poll(0.25, WatchVoidzones, "檢查出血區域");
            AttackNextCrystal();
        }

        private void ShowIceVeil()
        {
            _iceVeil.SetTargetable(true);
            _iceVeil.SetEnemyListVisibility(true);
            if (DamageActive)
            {
                // 光水晶沒有計算血量，照紀錄的時間倒下；永久冰晶照紀錄扣血，要在被擊碎（時間切）前打掉。
                _iceVeilHealth = new BossHealth(this, "永久冰晶", _iceVeil, FruDamageData.IceVeil, LogAbsoluteZeroAt,
                    onZero: () => DamageMessage(FormattableString.Invariant($"永久冰晶的血量在 {Now:0.0} 秒打掉了（紀錄那一場是 74.9 秒）。"), echo: true));
                _iceVeilHealth.Start();
            }
        }

        // ── 暗水晶的扇形 ──

        private void CastCones(double castAt)
        {
            // 永久冰晶被擊碎前來不及發動的那一次不讀條。
            if (!_crystalsActive || castAt + BaitCastSeconds >= GaiaAt)
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < 4; i++)
            {
                var index = i;
                var origin = DarkCrystalPosition(index);
                var nearest = snapshot.Nearest(origin);
                if (!nearest.HasValue)
                    continue;

                var target = nearest.Value;
                var heading = (float)origin.HeadingTo(target.Position);
                _dark[index].ActorMove(_dark[index].Pos3D, heading, 90);
                _dark[index].Cast(SinboundBlizzardVisual, target: _dark[index], castTime: BaitCastSeconds, executeOnFinish: false);
                var helper = Scene.PlaceHelper(index, origin, heading);
                helper.Cast(SinboundBlizzard, target: helper, omenHeading: heading, castTime: BaitCastSeconds, executeOnFinish: false);
                Scheduler.Schedule(Origin + castAt + BaitCastSeconds, () => ResolveCone(index, origin, heading, target.Slot), "暗水晶的扇形發動");
            }
        }

        private void ResolveCone(int index, Vector2 origin, float heading, int baiter)
        {
            if (!_crystalsActive)
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hit = snapshot.InArea(ConeArea, origin, heading);
            var helper = Scene.PlaceHelper(index, origin, heading);
            helper.ExecuteActionEffect(SinboundBlizzard, helper, heading, hit.Select(member => member.Actor), 8, 0.6f);

            const string name = "暗水晶的扇形";
            if (baiter == Self)
            {
                // 光水晶的身體半徑 1.5 米〔BossMod〕；這裡只看中心點，擦邊不算。
                var crystals = Enumerable.Range(0, 4).Where(i => _lightAlive[i] && ConeArea.Contains(LightCrystalPosition(i), origin, heading)).ToArray();
                if (crystals.Length != 0)
                    Warn(name, "你引導的扇形打到了光水晶（實戰中被打到的光水晶會獲得 90% 減傷）。");
                if (hit.Any(member => member.Slot != Self))
                    Warn(name, "你引導的扇形打到了其他人。");
            }
            // 引導的人自己不算（九場紀錄裡沒有人被扇形打到）；其他被打到的人：易傷＋傷害降低，易傷中再被打到陣亡。
            foreach (var member in hit.Where(member => member.Slot != baiter).ToArray())
                PunishHit(member.Slot, name, "被別人引導的扇形打到。", helper);
        }

        // ── 光水晶的圓圈與連線攻擊 ──

        private void CastStorms(double castAt)
        {
            if (!_crystalsActive)
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < 4; i++)
            {
                if (!_lightAlive[i])
                    continue;
                var index = i;
                var nearest = snapshot.Nearest(LightCrystalPosition(index));
                if (!nearest.HasValue)
                    continue;

                var position = nearest.Value.Position;
                _light[index].ExecuteActionEffect(HiemalStormVisual, _light[index], null, null, 1, 0.6f);
                var helper = Scene.PlaceHelper(4 + index, position);
                helper.Cast(HiemalStorm, target: helper, omenPosition: new Vector3(position, 0), castTime: BaitCastSeconds, executeOnFinish: false);
                Scheduler.Schedule(Origin + castAt + BaitCastSeconds, () => ResolveStorm(index, position), "光水晶的圓圈爆炸");
            }
            // 前三次圓圈：隊員在圓圈出現後離開原地；之後照 CardinalDodges。
            if (castAt < CardinalDodges[0].At - CardinalDodges[0].Lead)
                StepCardinals();
            // 〔攻略〕第二次圓圈判定時，光水晶連線離它最近的人（使用者說明，2026-12-12）。原本到連線攻擊命中時才顯示連線。
            if (Array.IndexOf(StormCastsAt, castAt) == 1)
                Scheduler.Schedule(Origin + castAt + BaitCastSeconds, AttachRayTethers, "光水晶連線最近的人");
        }

        private void AttachRayTethers()
        {
            if (!_crystalsActive)
                return;
            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < 4; i++)
            {
                var nearest = _lightAlive[i] ? snapshot.Nearest(LightCrystalPosition(i)) : null;
                if (nearest.HasValue)
                    _light[i].TetherTo(nearest.Value.Actor, RayTether);
            }
        }

        private void ResolveStorm(int index, Vector2 position)
        {
            // 光水晶倒下時，它還在讀條的圓圈跟著取消（使用者回報光水晶倒了還會放地板 AOE，2026-12-12）。
            if (!_crystalsActive || !_lightAlive[index])
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            var hit = snapshot.InArea(StormArea, position);
            var helper = Scene.PlaceHelper(4 + index, position);
            helper.ExecuteActionEffectAt(HiemalStorm, new Vector3(position, 0), 0, 0.6f, hit.Select(member => member.Actor), 8);
            foreach (var member in hit.ToArray())
                PunishHit(member.Slot, "光水晶的圓圈", "站在圓圈裡。", helper);
        }

        private void HitRays()
        {
            if (!_crystalsActive)
                return;

            var snapshot = PartySnapshot.Capture(Scene.Party);
            for (var i = 0; i < 4; i++)
            {
                if (!_lightAlive[i])
                    continue;
                var nearest = snapshot.Nearest(LightCrystalPosition(i));
                if (!nearest.HasValue)
                    continue;

                var target = nearest.Value;
                _light[i].TetherTo(target.Actor, RayTether);
                var hit = snapshot.InArea(RayArea, target.Position);
                var helper = Scene.PlaceHelper(8 + i, target.Position);
                helper.ExecuteActionEffect(HiemalRay, target.Actor, null, hit.Select(member => member.Actor), 8, 0.6f);
                // 連線攻擊本來就是打被連線的人（紀錄裡約 18% 血量、不附加易傷）；旁邊被波及的人才算失誤。
                foreach (var member in hit.Where(member => member.Slot != target.Slot).ToArray())
                    PunishHit(member.Slot, "光水晶的連線攻擊", "站在被連線的人旁邊。", helper);
                AddVoidzone(target.Position);
            }
        }

        private void AddVoidzone(Vector2 position)
        {
            var index = _voidzoneCount++;
            _voidzones.Add((position, Now + VoidzoneActiveAfter, Now + VoidzoneSeconds, new bool[1]));
            Scheduler.ScheduleAfter(VoidzoneAppearAfter, () => SpawnVoidzoneObject(index, position), "出血區域出現");
        }

        private void SpawnVoidzoneObject(int index, Vector2 position)
        {
            if (_voidzoneObjectFailed)
                return;

            // 出血區域的地面特效〔BossMod：物件編號〕。生成的其他參數沒有資料，照原作者冰圈的寫法；顯示不出來時只影響外觀，判定照常。
            try
            {
                var puddle = Scene.SpawnEObj(new EventObjectSpawnSpec
                {
                    // 場地物件槽只有 0–39（原本寫 40 起，生成失敗）；24 起是原作者冰圈用的後段空閒區，這時冰圈已經清掉。
                    Index = (byte)(24 + index % 16),
                    BaseId = RayVoidzoneObject,
                    EventId = 0x800375BF,
                    TargetableFlags = 5,
                    Pos = new Vector3(position, 0)
                });
                Scheduler.ScheduleAfter(VoidzoneSeconds - VoidzoneAppearAfter, () => Scene.RemoveEObj(puddle), "回收出血區域");
            }
            catch (Exception ex)
            {
                _voidzoneObjectFailed = true;
                _host.LogWarning($"出血區域的地面特效生成失敗，之後只做判定、不顯示：{ex.Message}");
            }
        }

        private bool WatchVoidzones()
        {
            if (!_crystalsActive && _voidzones.Count == 0)
                return false;

            var now = Now;
            _voidzones.RemoveAll(zone => now >= zone.Until);
            if (!IsAlive(Self))
                return true;
            var position = Scene.Party[Self].JudgementPosition;
            foreach (var zone in _voidzones)
            {
                if (now < zone.From || zone.Reported[0] || Vector2.Distance(position, zone.Center) > 4)
                    continue;
                zone.Reported[0] = true;
                // 〔攻略〕使用者提供的攻略：連線判定後在玩家腳下留下印記，踩到會受到即死級的持續傷害（2026-12-12）。
                PunishHit(Self, "光水晶留下的出血區域", "踩進出血區域（即死級的持續傷害）。", _iceVeil, lethal: true);
            }
            return true;
        }

        private void KillLightCrystal(int index)
        {
            if (!_lightAlive[index])
                return;
            _lightAlive[index] = false;
            var crystal = _light[index];
            crystal.CancelTether();
            // 〔推論〕施法者倒下，讀條中斷：取消它還沒爆炸的圓圈（輔助施法者 4＋index 專門放這顆光水晶的圓圈）。
            // 倒下前已經命中的連線攻擊，留下的出血區域照常出現。
            Scene.Helpers[4 + index]?.StopCasting();
            crystal.TakeDamage(uint.MaxValue);
            crystal.Despawn(2, "回收光水晶");
            AttackNextCrystal();
            if (_lightAlive.Any(alive => alive))
                return;

            // 〔攻略：tuufless FRU P2〕四個光水晶倒下後蓋婭喊「My power surges!」，日語語音 8205557「力があふれる」。
            // 灰機 wiki：蓋婭（四個暗水晶都沒有被破壞時）的喊話 18313「力量湧現出來了！」，連同文字一起顯示。
            Scene.Yell(_iceVeil, 8205557, (ushort)GaiaName, 18313);
            _host.LogSim(DamageActive
                ? "四個光水晶都倒下了。永久冰晶要打到 50% 以下，蓋婭的碎冰擊會打掉 50%；在無盡冰河讀完前沒倒下就全滅。"
                : "四個光水晶都倒下了。實戰這時永久冰晶才打得動，要在時間切讀完前打到 50% 以下；模擬不計算永久冰晶的血量。");
            // 剩下的人等出血區域消失後回到各自方位，離場中 12 米（途中不穿過出血區域）。
            var after = Math.Max(Now, _voidzones.Count == 0 ? Now : _voidzones.Max(zone => zone.Until)) + 0.2;
            for (var slot = 0; slot < 8; slot++)
                if (IsCardinal(slot))
                {
                    var member = slot;
                    Scheduler.Schedule(Origin + after, () => Move(member, Spot(Center + PolarDir8(12, JpDir8[member]), 0.5f), Now + 3, Now + 30, urgent: true),
                        "正點隊員回到各自方位");
                }
        }

        private void GaiaStrikes()
        {
            _crystalsActive = false;
            foreach (var crystal in _dark)
            {
                crystal.StopCasting();
                crystal.SetTargetable(false);
            }
            // 蓋婭本人沒有生成（她的外觀資料沒有對過），只在永久冰晶上播碎冰擊的技能演出。
            var helper = Scene.PlaceHelper(0, Center);
            helper.ExecuteActionEffect(Icecrusher, _iceVeil, null, null, 1, 2.1f);
        }

        /// <summary>
        /// 模擬隊員的攻擊目標（使用者回報水晶沒人在打，2026-12-12）：光水晶還在時永久冰晶無敵，
        /// 正點的人打自己那一區的光水晶，斜點的人打自己順時針方向 45 度那個正點的光水晶
        /// 〔攻略：日野巨集頁「遠隔：時計回りの光水晶を攻撃」；使用者說明：同組幫忙〕。
        /// 日野站位下（2026-12-14 起）：西北 D3→北 MT、西南 H1→西 D1、東南 D4→南 ST、東北 H2→東 D2。
        /// 自己那個光水晶倒了就去打還在的下一個，四個都倒下後全隊打永久冰晶。只影響攻擊動作，不會讓隊員走過去。
        /// </summary>
        private void AttackNextCrystal()
        {
            try
            {
                Scene.SetCombatTarget(_iceVeil);
                for (var slot = 0; slot < Scene.Party.Count && slot < 8; slot++)
                {
                    var dir = JpDir8[slot];
                    var own = IsCardinal(slot) ? dir / 2 : (dir + 7) % 8 / 2;
                    var index = Enumerable.Range(0, 4).Select(step => (own + step) % 4).Where(i => _lightAlive[i]).DefaultIfEmpty(-1).First();
                    Scene.EntityManager.SetActorTarget(Scene.Party[slot], index < 0 ? null : _light[index]);
                }
            }
            catch (ArgumentException error)
            {
                _host.LogWarning($"模擬隊員無法以水晶為攻擊目標：{error.Message}");
            }
        }

        private void ClearActorTargets()
        {
            for (var slot = 0; slot < Scene.Party.Count; slot++)
                Scene.EntityManager.SetActorTarget(Scene.Party[slot], null);
        }

        // 依輸出扣血：無盡冰河讀完時永久冰晶還在就全滅（九場紀錄裡永久冰晶都在讀完前倒下）。
        private void CheckIceVeilEnrage()
        {
            if (_iceVeilHealth == null)
                return;
            _iceVeilHealth.Stop(report: true);
            if (_iceVeilHealth.Zeroed)
                return;
            _iceVeilFailed = true;
            EnrageWipe("無盡冰河", FormattableString.Invariant($"永久冰晶在時間切前沒有打掉（還剩 {_iceVeilHealth.Percent:0.0}%，蓋婭的碎冰擊固定打 50%，隊伍要先打到 50% 以下），"));
        }

        private bool _iceVeilFailed;

        private void BreakIceVeil()
        {
            if (_iceVeilFailed)
                return;
            _crystalsActive = false;
            _iceVeil.StopCasting();
            _iceVeil.SetTargetable(false);
            _iceVeil.ActorControl(ActorControlCategory.SetRenderVisibility, 0);
            ClearActorTargets();
            Scene.SetCombatTarget(null);
            RestoreFloor();
            var message = "永久冰晶被擊碎（蓋婭本人沒有生成，只有碎冰擊的技能演出）。接下來是 P3。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
        }

        private void RestoreFloor()
        {
            if (!_floorFrozen)
                return;
            _floorFrozen = false;
            // 數值取自原作者「P2-1 鑽石星塵」恢復地板與關閉場地物件的寫法。
            Scene.PlayMapEffect(0x17, 0x40, 1);
            Scene.PlayMapEffect(0x18, 0x8, 4);
        }

        protected override void OnStop()
        {
            _iceVeilHealth?.Stop(report: false);
            try
            {
                ClearActorTargets();
                RestoreFloor();
            }
            catch (Exception)
            {
                // 停止時場景可能已經在清理，恢復失敗不影響停止。
            }
            finally
            {
                base.OnStop();
            }
        }

        private void Warn(string name, string reason)
            => Report(MechanicError.Rule(name, new[] { Self }, reason).WithAttribution(new[] { Self }));
    }
}
