using Simulant.Content.U7a.Data;
using Simulant.Core;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Game;
using Simulant.Game.FFCS.Client.Game.Character;
using Simulant.Game.FFCS.Client.Game.Control;
using Simulant.Simulation;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Checks;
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
    // 繁中服分支（2026-12-14）：例外是勾選「依輸出扣血」時：
    //   光水晶照實際輸出倒下（StartLightCrystalDamage），永久冰晶從最後一個光水晶倒下時才開始照紀錄扣血（StartIceVeilHealth）。
    //   原本只有「P2 完整」「全程」有這個選項；2026-12-16 使用者要求本預設單獨練習也加上（不必每次跑完整個 P2 才能練打水晶），
    //   做法完全相同（DamageActive 在單獨練習時就是本預設自己的選項）。
    [PhaseSelectionOrder(2.4)]
    internal sealed class P24绝对零度 : U7aPreset
    {
        public override PhaseData Phase => Scene.P2;
        public override string Name => "P2-4 絕對零度～永久冰晶";
        public override string Author => "Claude（依 BossMod、cactbot、遊戲資料與日野攻略）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 16);
        public override string Description =>
            "繁中版新增。時間照一份公開通關紀錄（FF Logs）校正過，位置取自公開資料，沒有在遊戲裡實測。" +
            "不勾選「依輸出扣血」時不計算血量：光水晶與永久冰晶照那一場的時間倒下；勾選時光水晶要照實際輸出打掉，永久冰晶在時間切前沒打掉就全滅。\n\n" +
            "絕對零度讀條 9.7 秒，全體傷害後從場中擊退 10 米並凍結約 16 秒。之後場上出現四個光水晶（正點）與四個暗水晶（斜點）。\n" +
            "· 光水晶：對最近的人腳下放圓圈（半徑 7 米，3.3 秒後爆炸）；之後改成連線最近的人，約每 2 秒打一次並留下出血區域（踩到即死）。\n" +
            "· 暗水晶：對最近的人放細長扇形（3.3 秒後發動）。扇形不能打到光水晶和其他人。\n\n" +
            "日野站位：近戰在正點引導光水晶的圓圈，MT 北、ST 南、D1 西、D2 東，各自在自己的光水晶外側；\n" +
            "遠程在斜點引導暗水晶的扇形，D3 西北、H2 東北、H1 西南、D4 東南，站在自己的暗水晶外側，讓扇形朝場外。\n\n" +
            "只判定你自己：踩到圓圈、出血區域，被別人的扇形打到，或你引導的扇形打到光水晶或其他人時提示。\n\n" +
            "演出：冰巫女（琳）冰封後被凍在場中的永久冰晶裡、不會動；蓋婭在場中往南 10 米出現，先用槌子敲出光水晶與暗水晶，連線永久冰晶，最後用碎冰擊打碎它，冰巫女留在場上。" +
            "時間、位置、連線、姿態照 FF Logs 與使用者的 ACT 記錄檔；蓋婭出現的方式是推論，第一次敲冰是依使用者說明加的演出。";

        // 繁中服分支（2026-12-16，使用者要求）：單獨練習也可以勾選「依輸出扣血」（見檔頭）。
        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase> { Role8Option(), DamageOption(), FoodOption() };

        // ── 編號 ──〔BossMod〕〔遊戲資料〕
        private const uint LightCrystalBase = 17827, LightCrystalName = 13555;
        private const ushort LightCrystalModel = 4353;
        private const uint DarkCrystalBase = 17828, DarkCrystalName = 13556;
        private const ushort DarkCrystalModel = 4354;
        private const uint IceVeilBase = 17829, IceVeilName = 9358;
        private const ushort IceVeilModel = 476;
        private const uint AbsoluteZero = 0x9D20, AbsoluteZeroHit = 0x9D8D, AbsoluteZeroWipe = 0x9D8E, SwellingFrost = 0x9D21;
        private const uint HiemalStormVisual = 0x9D3F, HiemalStorm = 0x9D40, HiemalRay = 0x9D41;
        private const uint SinboundBlizzardVisual = 0x9D42, SinboundBlizzard = 0x9D46, EndlessIceAge = 0x9D43;
        private const uint RayTether = 84;
        private const uint RayVoidzoneObject = 0x1EA1CB;
        // 〔FF Logs〕實戰的凍結是狀態 1150（繁中版名稱「凍結」）。
        private const ushort Frozen = 1150;
        private const uint Icecrusher = 0x9CB9;

        // ── 時間 ──以絕對零度開始讀條為 0 秒。〔FF Logs〕除註明的以外都是那份通關紀錄的實測值（開始讀條的時間）。
        // 繁中服分支（2026-12-15）：讀條 9.7 秒〔FF Logs 9 場〕（原本 10 秒）。
        private const float CastSeconds = TransitionData.AbsoluteZeroCastSeconds;
        private const double RaidwideAt = 10.9;
        private const double KnockbackAt = 13.2;
        private const double FreezeAt = 13.71;
        // 〔FF Logs〕光水晶與暗水晶在 32.16 秒有第一個動作，光水晶約 32.7～34.7 秒開始被打；永久冰晶 35.73 秒可以選中。
        // （原本把 35.72 當成水晶出現的時間，2026-12-12 改。）
        private const double CrystalsAppearAt = 32.16;
        private const double CrystalsAt = 35.72;
        // 〔FF Logs〕九場紀錄：光水晶的血量上限 1,628,795；開始被打約在出現後 0.5 秒。
        // 繁中服分支（2026-12-16）：死亡事件比最後一下晚約 2.05 秒，那是紀錄的時間差，實戰最後一下就倒下（使用者確認），
        // 見 LightCrystalData.LogDeathLag。原本照死亡事件在歸零 2 秒後才倒下（LightCrystalDeathDelay），已刪除。
        private const uint LightCrystalMaxHp = 1628795;
        private const double LightCrystalHitsFrom = CrystalsAppearAt + 0.5;
        private const double EnrageCastAt = 36.75;
        private const float EnrageCastSeconds = 40;
        private const float BaitCastSeconds = 3.3f;
        private const float DarkCrystalCastBar = 3.0f;
        private static readonly double[] ConeCastsAt = { 41.83, 47.22, 52.58, 57.97, 63.36, 68.74 };
        private static readonly double[] StormCastsAt = { 42.85, 46.15, 49.50, 52.76, 56.05, 59.35 };
        // 連線攻擊的命中時間（那一場只有三次，之後被連線的光水晶就倒了）。
        private static readonly double[] RayHitsAt = { 52.93, 54.99, 57.04 };
        private const double RayTethersAt = 47.84;
        // 〔自訂〕出血區域持續多久沒有資料（從連線命中算起）。
        private const double VoidzoneSeconds = 8;
        // 〔BossMod〕出血區域在連線命中後約 0.7 秒出現。
        private const double VoidzoneAppearAfter = 0.7;
        // 〔推論〕出現後多久開始傷人沒有資料；使用者選定出現後 1 秒才判定（2026-12-12）。
        // 原本命中後 0.7 秒就判定、而且命中當下就顯示，加上 0.35 秒的位置延遲，實際只有約 0.35 秒可以跑（使用者回報）。
        private const double VoidzoneActiveAfter = VoidzoneAppearAfter + 1.0;
        // 光水晶倒下的時間取自那一場；哪一個先倒沒有資料，〔自訂〕依索引 0～3 的順序。
        // 繁中服分支（2026-12-14）更正：索引 i 在 Dir8 2i（0 北、逆時針），所以順序是北、西、南、東（原本寫北、東、南、西）。
        // 只用在沒有勾選「依輸出扣血」時；依輸出扣血時不排這些節點（見 BuildExercise）。
        // 這些是死亡事件的時間；繁中服分支（2026-12-16）：倒下排在減掉 LightCrystalData.LogDeathLag 的時間（最後一下）。
        private static readonly double[] LightCrystalDiesAt = { 57.12, 58.82, 59.22, 61.62 };
        // 光水晶索引對應的方位（Dir8 2i，0 北、逆時針），日誌用。
        private static readonly string[] LightCrystalDirections = { "北", "西", "南", "東" };
        // 〔FF Logs〕依輸出扣血用的那一場紀錄（和 FruDamageData.LightCrystal 同一場）四個光水晶死亡事件的時間：FruDamageData.LightCrystal.RecordDeathsAt
        // （P2 零點起算、依先後，由 tools/fflogs/gen_fru_damage.py 產生；最後一個等於 RecordLastDeathAt）。
        // 紀錄沒有哪一顆在哪個方位，所以日誌依倒下的先後對照。換成本預設的時間用 LightCrystal.LogAbsoluteZeroAt（179.16，控制者裁定 2026-12-14），
        // 不用下面的 LogAbsoluteZeroAt（179.35 是 LightCrystalDiesAt 那一場的值）。
        // 暗水晶停止、蓋婭放碎冰擊 72.84～72.92；永久冰晶的死亡事件 76.98（實際破碎見 IceVeilBreaksAt）。
        private const double GaiaAt = 72.84;
        // 〔FF Logs〕九場紀錄：碎冰擊在讀條 2.00～2.05 秒後命中永久冰晶，未減傷的傷害都是 1,256,902（血量上限 2,513,805 的 50%）；
        // 永久冰晶剩不到 50% 時剛好打倒，否則由隊伍在無盡冰河讀完前補完（兩場是這樣）。
        private const double GaiaHitAt = GaiaAt + 2;
        private const double GaiaHitShare = 0.5;
        // 繁中服分支（2026-12-23）：〔記錄檔〕永久冰晶的血量在 74.96 秒歸零、場效 75.01 秒破碎（使用者的 ACT 記錄檔）；
        // 原本的 76.98 是死亡事件，和光水晶一樣晚約 2 秒（LightCrystalData.LogDeathLag）。
        internal const double IceVeilBreaksAt = 74.96;
        // 本段結束的時間不變（P2 完整與全程換階段用）。
        internal const double PhaseEndsAt = 77.48;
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
        // 紀錄的時間以 P2 零點計，絕對零度在 LightCrystalDiesAt 那一場的 179.35 秒開始讀條。
        // 繁中服分支（2026-12-14）：依輸出扣血的永久冰晶原本用這個值換算紀錄的時間；現在改從最後一個光水晶倒下時開始
        // （StartIceVeilHealth，offset = LightCrystal.RecordLastDeathAt − Now），光水晶的換算用 LightCrystal.LogAbsoluteZeroAt（179.16），
        // 這個值目前沒有程式使用，留著記錄沒有勾選依輸出扣血時那些時間的出處（控制者裁定：不改）。
        private const double LogAbsoluteZeroAt = 179.35;
        private BossHealth _iceVeilHealth;
        // 依輸出扣血：光水晶（繁中服分支，2026-12-14），見 StartLightCrystalDamage。
        private LightCrystalHealth _lightHealth;
        private double _lightAdvancedTo;
        private bool _lightDamageRunning;
        private int _lightZeroed;
        private int _lightDropped;
        private bool _stopped;
        private static readonly int[] NoTargets = new int[0];
        private static readonly double[] NoRates = new double[0];
        private bool _crystalsActive;
        private bool _iceBlockShown, _iceBroken, _breakIceOnZero, _musicChanged;
        private int _musicWorld;
        private int _voidzoneCount;
        private bool _voidzoneObjectFailed;

        protected override double OpeningLeadIn => 3;

        /// <summary>
        /// 冰巫女沒打到 20% 以下時的滅團原因（繁中服分支，2026-12-23）。由 P2 完整在絕對零度讀完那一刻設定；沒有設定時照常只是全體傷害。
        /// </summary>
        internal string WipeReason { get; set; }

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
            // 繁中服分支（2026-12-15）：轉場演出的蓋婭停在場外，冰封後才出現（見 GaiaAppears）。只是演出，不等她生成好。
            if (Scene.Gaia == null)
                Scene.SpawnGaia(Parked, TransitionData.GaiaHeading);

            void Spawn(uint baseId, uint nameId, ushort model, Action<SimActor> assign, uint maxHp = 10000)
                => Scene.SpawnMechanicActor(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = baseId,
                    BNpcNameId = nameId,
                    ModelCharaId = model,
                    MaxHp = maxHp,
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
            // 〔記錄檔〕16 號在讀條前 1.6 秒，零點之前的節點不能排進時間軸。重播從這一段之後接續時不補。
            if (SeekCut <= 0)
                ScheduleAtOrNow(TransitionData.UsurperTakesLightLineAt,
                    () => Scene.ShowDialogue(Self, 16, UsurperName), "臺詞：絕對零度前：那就利用你體內的光之力吧");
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
                // 繁中服分支（2026-12-15）：〔FF Logs 9 場〕冰巫女本人在 9.97 秒放絕對零度（0x9D20，結束動作 mon_sp004），同一刻無法選中；
                // 全體傷害 0x9D8D 是輔助角色放的。原本這一下沒有送，全體傷害由冰巫女本人放。
                .At(TransitionData.AbsoluteZeroResolveAt, () =>
                {
                    Scene.Shiva.ExecuteActionEffect(AbsoluteZero, Scene.Shiva, null, null, 1, 2.1f);
                    Scene.Shiva.SetTargetable(false);
                }, "冰巫女放絕對零度，無法選中")
                .At(RaidwideAt, () =>
                {
                    var helper = Scene.PlaceHelper(0, Center);
                    // 繁中服分支（2026-12-23）：〔記錄檔〕冰巫女沒打到 20% 以下時，這一下改成 40334（0x9D8E），全員當場倒下。
                    // 判定在讀完那一刻（P2 完整的 CheckAbsoluteZeroHp），陣亡在這裡。
                    if (WipeReason != null)
                    {
                        helper.ExecuteActionEffect(AbsoluteZeroWipe, helper, null, AliveParty, 8, 2.1f);
                        EnrageWipe("絕對零度", WipeReason);
                        return;
                    }
                    helper.ExecuteActionEffect(AbsoluteZeroHit, helper, null, AliveParty, 8, 2.1f);
                    // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。0x9D8D＝40333。
                    IncomingHit(AbsoluteZeroHit, "絕對零度", AliveParty);
                }, "絕對零度全體傷害")
                .At(KnockbackAt, SwellingFrostKnockback, "擊退並凍結")
                .At(KnockbackAt, EncaseShiva, "冰巫女整個人被冰塊包住")
                .At(TransitionData.GaiaAppearsAt, GaiaAppears, "冰巫女換姿態，蓋婭出現")
                .At(FreezeAt, FreezeArena, "全員凍結，冰巫女停在場中")
                .At(TransitionData.GaiaTetherAt, () => TetherIfActive(Scene.Gaia, _iceVeil, TransitionData.GaiaTether), "蓋婭連線永久冰晶")
                .At(TransitionData.GaiaTetherPoseAt, () => PlayIfActive(Scene.Gaia, TransitionData.GaiaTetherTimeline), "蓋婭施法的動作")
                .At(TransitionData.GaiaHoldPoseAt, () => Pose(Scene.Gaia, TransitionData.GaiaHoldModelState), "蓋婭維持施法姿態")
                .At(TransitionData.GaiaReleasePoseAt, () => Pose(Scene.Gaia, 0), "蓋婭收起施法姿態")
                .At(TransitionData.CrystalTethersAt, TetherCrystalsToIceVeil, "光水晶與暗水晶連線永久冰晶")
                // 〔FF Logs 9 場〕冰巫女身上的狀態 2056（作用不明），碎冰擊命中時解除（GaiaHitsIceVeil）。
                // 繁中服分支（2026-12-23）：〔記錄檔〕參數是 0xAB（原本送 0），場中的冰塊（場效 0x18）也在這一刻出現。
                .At(TransitionData.ShivaFrozenStatusAt, ShowIceBlock, "外層的冰被敲碎，冰塊露出上半身")
                .At(FreezeAt + FrozenSeconds, () => MoveAll(slot => Spot(DutyPoint(slot, IsCardinal(slot) ? -12 : 0), 0.3f),
                    CrystalsAt - 1, 200), "解凍後到水晶階段的站位")
                .At(TransitionData.GaiaCracksIceAt, GaiaCracksIce, "蓋婭敲碎外層的冰（推論，只是演出）")
                .At(CrystalsAppearAt, ShowCrystals, "光水晶與暗水晶出現")
                .At(CrystalsAt, ShowIceVeil, "永久冰晶可以選中")
                .At(TransitionData.IceVeilMusicAt, () => SwitchMusic(Scene.P25), "換成永久冰晶的背景音樂")
                .At(EnrageCastAt, () => _iceVeil.Cast(EndlessIceAge, target: _iceVeil, castTime: EnrageCastSeconds, executeOnFinish: false),
                    "永久冰晶讀條（時間切）")
                .At(GaiaAt, GaiaStrikes, "蓋婭的碎冰擊，暗水晶停止")
                .At(GaiaHitAt, GaiaHitsIceVeil, "碎冰擊命中永久冰晶（血量上限的 50%）")
                .At(EnrageCastAt + EnrageCastSeconds, CheckIceVeilEnrage, "無盡冰河讀完")
                .At(IceVeilBreaksAt, BreakIceVeilWhenDown, "永久冰晶被擊碎")
                .At(TransitionData.UsurperRaisesHandAt, UsurperRaisesHand, "希瓦·米特隆舉起手")
                .At(PhaseEndsAt, Complete, "永久冰晶階段結束");

            // 臺詞：灰機 wiki〈絕 光暗未來殲滅戰〉的副本台詞（2026-12-13 使用者提供）。誰說、在哪個機制說取自 wiki；
            // 23、24 號在 P2→P3 轉場（FullRun.TransitionLines）。
            // 繁中服分支（2026-12-23）：秒數改照使用者的 ACT 記錄檔（33 行 80000027），原本都是〔推論〕。16 號見 BeforeMainTimeline。
            foreach (var line in TransitionData.AbsoluteZeroLines)
            {
                var spoken = line;
                timeline.At(spoken.At, () => Scene.ShowDialogue(Self, spoken.Index, spoken.Index <= 18 ? RyneName : GaiaName),
                    $"臺詞：永久冰晶 {spoken.Index} 號");
            }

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
            // 繁中服分支（2026-12-14）：依輸出扣血時光水晶照實際輸出倒下（StartLightCrystalDamage），不排固定時間的倒下節點。
            if (!DamageActive)
                for (var i = 0; i < LightCrystalDiesAt.Length; i++)
                {
                    var index = i;
                    timeline.At(LightCrystalData.KilledAt(LightCrystalDiesAt[index]), () => KillLightCrystal(index), "光水晶被打倒");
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
            // 繁中服分支（2026-12-15）：冰巫女不再隱藏，留在場中被冰封〔推論：琳在冰裡〕。
            FreezeShiva();
            Scene.SetCombatTarget(null);
            // 繁中服分支（2026-12-23）：〔記錄檔〕這一段地板（場效 0x17）沒有換成結冰，場中的冰塊（0x18）在蓋婭敲碎外層的冰時才出現（ShowIceBlock）。
            _iceVeil.ActorSetPos(new Vector3(Center, 0), 0);
        }

        // 外層的冰：和場效 0x18 同一個冰塊特效〔遊戲資料〕，原尺寸約高 7 米，只蓋到冰巫女下半身，所以放大到蓋住全身〔自訂〕。
        private const string OuterIcePath = "bg/ex3/01_nvt_n4/common/vfx/eff/b3561ice01_y1.avfx";
        private static readonly Vector3 OuterIceScale = new Vector3(1.4f, 1.4f, 2.2f);
        private readonly object _outerIce = new object();

        /// <summary>
        /// 擊退的同時冰巫女整個人被冰塊包住，到蓋婭第一次搥冰為止〔使用者說明，2026-12-23〕。
        /// 〔記錄檔〕這一段沒有任何場效或狀態的紀錄，實戰用哪個特效沒有資料；〔推論〕用放大的 0x18 冰塊代替，
        /// 再加上「凍結」（1150）讓她停住。單獨用 1150 只會讓她變色，沒有冰塊（使用者實測）。
        /// </summary>
        private void EncaseShiva()
        {
            if (Scene.Shiva == null || !Scene.Shiva.IsActive)
                return;
            Scene.Shiva.SetStatus(Frozen, 0, 0, Scene.Shiva);
            Diagnose(() =>
            {
                VfxManager.ShowScaledEffect(OuterIcePath, new Vector3(Center, 0), OuterIceScale, _outerIce);
                _host.LogVerbose("[轉場診斷] 外層的冰：已生成。");
            });
        }

        // 碎冰的音效〔遊戲資料〕：0x18 的場景組帶的 scd。使用者實測場效有播、卻聽不到聲音（原因未明），所以另外直接播。
        // 載體是蓋婭碎冰擊動作裡只有聲音、沒有畫面的特效檔。
        private const string ShatterSoundPath = "bgcommon/sound/spot_wtr/spot_wtr_n4gw_b3561.scd";
        private const string SoundCarrierPath = "vfx/monster/d1041/eff/d1041_sp_5_c3v.avfx";
        // 音效約 6.6 秒，比本段結束晚，所以停止時不收，下一次播放前才收（共用同一個持有者）。
        private static readonly object IceSound = new object();

        private void PlayShatterSound()
            => Diagnose(() =>
            {
                VfxManager.Remove(IceSound);
                var carrier = Simulant.Game.Data.GameDataService.Instance.GetFile<Lumina.Data.FileResource>(SoundCarrierPath).Data;
                var path = $"bgcommon/simulant/sound_{Guid.NewGuid():N}.avfx";
                var resource = AvfxResourceInterop.Load(path, SoundEffectAvfx.Build(carrier, ShatterSoundPath));
                try
                {
                    // 原生座標：Y 是高度。
                    VfxManager.ShowStatic(path, resource, new Vector3(Center.X, 1, Center.Y), Quaternion.Identity, Vector3.One, IceSound);
                }
                finally
                {
                    resource.DecRef();
                }
                _host.LogVerbose("[轉場診斷] 碎冰音效：已播放。");
            });

        private void RemoveOuterIce() => Diagnose(() => VfxManager.Remove(_outerIce));

        /// <summary>
        /// 〔記錄檔〕26.11 秒：冰巫女加上狀態 2056（參數 0xAB），同一刻場中出現露出上半身的冰塊（場效 0x18，碎冰音效也在裡面）。
        /// 〔推論〕這是蓋婭第一次搥冰的結果（臺詞「哈——！」也在這一刻），所以同時拿掉外層的冰。
        /// </summary>
        private void ShowIceBlock()
        {
            if (Scene.Shiva != null && Scene.Shiva.IsActive)
            {
                Scene.Shiva.RemoveStatus(Frozen);
                Scene.Shiva.SetStatus(TransitionData.ShivaFrozenStatus, 0, TransitionData.ShivaFrozenStatusParam, Scene.Shiva);
            }
            RemoveOuterIce();
            PlayShatterSound();
            _iceBlockShown = true;
            PlayIceEffect(0x18, 0x2, 1, () => _iceBlockShown, "冰塊");
            Scheduler.ScheduleAfter(StageCheckAfter, () => Diagnose(CheckIceBlock), "檢查場中冰塊有沒有出現");
        }

        /// <summary>
        /// 播放冰塊相關的場效，稍後讀回客戶端狀態，讀不到播放紀錄時直接補播。
        /// 0x18 出現的動畫只有 1 格，讀回時一定已經播完，所以每次都會補播；重播同一段不影響畫面。
        /// </summary>
        private void PlayIceEffect(uint slot, ushort play, ushort save, Func<bool> stillWanted, string name)
        {
            Scene.PlayMapEffect(slot, play, save);
            Scheduler.ScheduleAfter(IceCheckAfter, () => Diagnose(() =>
            {
                if (!stillWanted())
                    return;
                var (started, text) = _host.EnvironmentService.DescribeMapEffect(slot, play);
                _host.LogVerbose($"[轉場診斷] {name}：{text}。");
                if (!started)
                    _host.LogVerbose($"[轉場診斷] {name}沒有播放，直接補播：{(_host.EnvironmentService.PlayMapEffectDirect(slot, play) ? "成功" : "失敗")}。");
            }), $"檢查場效有沒有播放：{name}");
        }

        /// <summary>
        /// 永久冰晶段落的背景音樂（繁中服分支，2026-12-23，使用者回報）。〔記錄檔〕導演事件 0x80000001：
        /// 水晶可以打時 0x4EA8（20136，同原作者的 P2.5），永久冰晶破碎時 0x4E89（20105，同 P3）。
        /// </summary>
        private void SwitchMusic(PhaseData phase)
        {
            _host.EnvironmentService.SetBgm(phase.BGM);
            _musicWorld = _host.WorldGeneration;
            _musicChanged = true;
        }

        /// <summary>中途停止或單獨練習結束時換回 P2 的音樂；全程正常進 P3 時不換（KeepIceShards 只在那時成立）。</summary>
        private void RestoreMusic()
        {
            if (_musicChanged && !Scene.KeepIceShards && _musicWorld == _host.WorldGeneration)
                _host.EnvironmentService.SetBgm(Scene.P2.BGM);
            _musicChanged = false;
        }

        // 繁中服分支（2026-12-23，使用者回報場中沒有大冰塊、蓋婭沒有搥冰的動作與音效）：送出的封包和記錄檔相同、客戶端也有檔案，
        // 離線查不出原因。所以送出後讀回客戶端的實際狀態寫進日誌（[轉場診斷]），確定沒播時才直接補播一次。
        // 日誌確認（2026-12-23）：送出後讀回狀態的間隔；0x18 讀不到播放紀錄是因為動畫只有 1 格，不是沒播（先前誤判）。
        private const double IceCheckAfter = 0.1;
        private const double StageCheckAfter = 0.5;
        private const ushort IcecrusherTimeline = 3205; // 〔遊戲資料〕碎冰擊的 AnimationEnd（mon_sp/[SKL_ID]/mon_sp005，7.2 秒）

        /// <summary>診斷讀取失敗只記日誌，不影響模擬。</summary>
        private void Diagnose(Action check)
        {
            try
            {
                check();
            }
            catch (Exception error)
            {
                _host.LogVerbose($"[轉場診斷] 讀取失敗：{error.Message}");
            }
        }

        private void CheckIceBlock()
        {
            if (!_iceBlockShown)
                return;
            _host.LogVerbose($"[轉場診斷] 冰塊（0.5 秒後）：{_host.EnvironmentService.DescribeMapEffect(0x18, 0x2).Text}。");
            LogStageActor("冰巫女", Scene.Shiva);
            LogStageActor("蓋婭", Scene.Gaia);
        }

        private void CheckGaiaStrike()
        {
            var gaia = Scene.Gaia;
            LogStageActor("蓋婭搥冰", gaia);
            if (gaia == null || !gaia.IsActive || PlayingTimelines(gaia).Contains(IcecrusherTimeline))
                return;
            _host.LogVerbose("[轉場診斷] 蓋婭沒有播放碎冰擊的動作，直接補播。");
            Play(gaia, IcecrusherTimeline);
        }

        private static ushort[] PlayingTimelines(SimActor actor)
        {
            var sequencer = actor.Entity.Native.Timeline.TimelineSequencer;
            return Enumerable.Range(0, ActionTimelineSequencer.TimelineSlotCount).Select(sequencer.GetTimelineId).ToArray();
        }

        private void LogStageActor(string name, SimActor actor)
        {
            if (actor == null || !actor.IsActive)
            {
                _host.LogVerbose($"[轉場診斷] {name}：實體不在。");
                return;
            }
            var native = actor.Entity.Native;
            _host.LogVerbose(FormattableString.Invariant(
                $"[轉場診斷] {name}：位置 ({actor.Pos.X:0.0}, {actor.Pos.Y:0.0})，繪製旗標 0x{(ulong)native.RenderFlags.Get():X}，模型{(native.DrawObject.IsNull() ? "未載入" : "已載入")}，") +
                $"姿態 {native.Timeline.ModelState.Get()}，主手 0x{native.DrawData.Weapon(DrawDataContainer.WeaponSlot.MainHand).ModelId.Get().Value:X}，動作 [{string.Join(", ", PlayingTimelines(actor))}]。");
        }

        private static void Pose(SimActor actor, uint modelState)
        {
            if (actor != null && actor.IsActive)
                actor.ActorControl(ActorControlCategory.SetModelState, modelState);
        }

        private static void PlayIfActive(SimActor actor, uint timeline)
        {
            if (actor != null && actor.IsActive)
                Play(actor, timeline);
        }

        // ── 轉場演出：冰巫女與蓋婭（繁中服分支，2026-12-15）──

        /// <summary>
        /// 使用者回報（2026-12-15）：希瓦應該被大冰塊凍住、不會動。冰巫女移到永久冰晶正中、面朝南邊的蓋婭（TransitionData.ShivaFrozenHeading），
        /// 不再跟隨或轉向一仇。
        /// 繁中服分支（2026-12-23）：原本另外加「凍結」（1150）讓她停住，〔記錄檔〕實戰她身上沒有這個狀態，
        /// 是 12.57 秒換成姿態 7、26.12 秒加上狀態 2056，已照實戰改。
        /// </summary>
        private void FreezeShiva()
        {
            var shiva = Scene.Shiva;
            if (shiva == null || !shiva.IsActive)
                return;
            HoldBoss(shiva);
            shiva.StopMoving();
            shiva.ActorSetPos(new Vector3(Center, 0), TransitionData.ShivaFrozenHeading);
        }

        /// <summary>
        /// 使用者回報（2026-12-15）：蓋婭用槌子敲碎永久冰晶，裂出小水晶才有東西可以打。
        /// 槌子在 26.11 秒落下（臺詞「哈——！」同一刻，見 TransitionData.GaiaCracksIceAt）〔推論〕；只是演出，不扣血、沒有目標。
        /// </summary>
        private void GaiaCracksIce()
        {
            var gaia = Scene.Gaia;
            if (gaia == null || !gaia.IsActive || _iceVeil == null || !_iceVeil.IsActive)
                return;
            gaia.ExecuteActionEffect(Icecrusher, _iceVeil, null, null, 1, 2.1f);
            Scheduler.ScheduleAfter(StageCheckAfter, () => Diagnose(CheckGaiaStrike), "檢查蓋婭第一次搥冰的動作");
        }

        /// <summary>
        /// 蓋婭在場中往南 10 米面北出現〔FF Logs：碎冰擊時的位置〕，播放 7747（warp/warp_end）〔推論〕。
        /// 繁中服分支（2026-12-23）：時間與姿態照〔記錄檔〕（她開始顯示、姿態 4；同一刻冰巫女姿態 7）。
        /// </summary>
        private void GaiaAppears()
        {
            Pose(Scene.Shiva, TransitionData.ShivaFrozenModelState);
            var gaia = Scene.Gaia;
            if (gaia == null || !gaia.IsActive)
            {
                _host.LogVerbose("[絕對零度] 蓋婭沒有生成，略過她的演出。");
                return;
            }
            gaia.ActorSetPos(new Vector3(TransitionData.GaiaPosition, 0), TransitionData.GaiaHeading);
            Play(gaia, 7747);
            Pose(gaia, TransitionData.GaiaAppearModelState);
        }

        private static void TetherIfActive(SimActor source, SimActor target, uint tetherId)
        {
            if (source != null && source.IsActive && target != null && target.IsActive)
                source.TetherTo(target, tetherId);
        }

        /// <summary>〔FF Logs〕光水晶、暗水晶都連線 8 到永久冰晶；光水晶之後在連線攻擊開始時換成 84（AttachRayTethers）。</summary>
        private void TetherCrystalsToIceVeil()
        {
            for (var i = 0; i < 4; i++)
            {
                if (_lightAlive[i])
                    TetherIfActive(_light[i], _iceVeil, TransitionData.IceTether);
                TetherIfActive(_dark[i], _iceVeil, TransitionData.IceTether);
            }
        }

        /// <summary>
        /// 最後一個光水晶倒下時〔FF Logs：同一刻〕，兩個暗水晶連線 37 到蓋婭，另兩個連到其他暗水晶。
        /// 哪幾個沒有資料〔推論〕：南側兩個（索引 1 西南、2 東南，離蓋婭近）連到蓋婭，北側兩個連到同一側南邊的（西北→西南、東北→東南）。
        /// </summary>
        private void TetherDarkCrystalsToGaia()
        {
            var gaia = Scene.Gaia;
            TetherIfActive(_dark[1], gaia, TransitionData.DarkCrystalTether);
            TetherIfActive(_dark[2], gaia, TransitionData.DarkCrystalTether);
            TetherIfActive(_dark[0], _dark[1], TransitionData.DarkCrystalTether);
            TetherIfActive(_dark[3], _dark[2], TransitionData.DarkCrystalTether);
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
                // 繁中服分支（2026-12-14）：依輸出扣血時血量照實際輸出計算（StartLightCrystalDamage），不播放紀錄的時間。
                if (DamageActive)
                    continue;
                // 光水晶的血量照紀錄的時間播放（使用者回報光水晶不扣血）：開始被打到最後一下之間等速下降，
                // 播放到剩 1 點的同一刻倒下（KillLightCrystal 打掉最後 1 點；血量歸零後回放就停止）。不是依實際輸出計算。
                // 繁中服分支（2026-12-16）：原本剩 1 點後再等 2 秒才倒下，見 LightCrystalData.LogDeathLag。
                var lastHitAt = LightCrystalData.KilledAt(LightCrystalDiesAt[i]);
                new SimHpTrack((0, LightCrystalMaxHp), (lastHitAt - LightCrystalHitsFrom, 1u))
                    .Play(_light[i], Scheduler, Origin + LightCrystalHitsFrom);
            }
            _crystalsActive = true;
            if (DamageActive)
                StartLightCrystalDamage();
            else
                _host.LogSim("永久冰晶階段：光水晶在正點，暗水晶在斜點。光水晶的血量照實戰紀錄的時間下降，依北、西、南、東的順序倒下。");
            Poll(0.25, WatchVoidzones, "檢查出血區域");
            AttackNextCrystal();
        }

        private void ShowIceVeil()
        {
            _iceVeil.SetTargetable(true);
            _iceVeil.SetEnemyListVisibility(true);
            // 繁中服分支（2026-12-14）：依輸出扣血的永久冰晶原本在這裡開始扣血，改到最後一個光水晶倒下時（StartIceVeilHealth）。
        }

        // ── 依輸出扣血：光水晶與永久冰晶（繁中服分支，2026-12-14）──

        /// <summary>
        /// 依輸出扣血時的光水晶：四顆各自算血量（Data/LightCrystalData.cs 的 LightCrystalHealth，數值是 FruDamageData.LightCrystal）。
        /// · 模擬隊員照紀錄那一場各位置的每秒直接傷害（SlotRate）打，從紀錄裡各自的第一下（SlotStart）開始，只打分到的那顆
        ///   （LightCrystalData.AssignedTarget：正點打自己那顆、斜點打順時針那顆），那顆血量歸零後就不再打光水晶
        ///   〔FF Logs：紀錄裡 MT、D3 打的那顆倒下後就沒有再打光水晶；控制者裁定 2026-12-14〕。陣亡、減益照 OutputFactor。
        ///   畫面上的攻擊目標仍照 AttackNextCrystal「倒了換下一顆」，只是演出。
        /// · 寵物與持續傷害（OtherRate）從 LightCrystalHitsFrom 起，平均打每顆還活著的光水晶。
        /// · 練習者本人（非示範模式）的份要自己打：四顆都登記，每一下用打光水晶的技能平均（LightCrystal.Lookup）。
        ///   示範模式下替身不會攻擊，那個位置的份也自動扣（否則光水晶打不掉）。
        /// · 血量歸零時取消登記、不再受傷害，立刻倒下，還在讀條的圓圈跟著取消（繁中服分支 2026-12-16，使用者確認；
        ///   原本照紀錄的死亡事件等 2 秒，見 LightCrystalData.LogDeathLag）。
        /// 每 0.5 秒（Poll）結算一次；練習者打到歸零時立刻處理。
        /// </summary>
        private void StartLightCrystalDamage()
        {
            var data = FruDamageData.LightCrystal;
            _lightHealth = new LightCrystalHealth(data.MaxHp);
            _lightAdvancedTo = LightCrystalHitsFrom;
            _lightDamageRunning = true;
            for (var i = 0; i < LightCrystalData.Count; i++)
            {
                var index = i;
                RegisterDamageTarget(_light[index], data.Lookup, amount => LightCrystalHitByPlayer(index, amount));
            }
            _host.LogSim("永久冰晶階段：光水晶在正點，暗水晶在斜點。依輸出扣血：光水晶照模擬隊員與你的輸出扣血，血量歸零就倒下，還在讀條的技能跟著中斷；" +
                "四個光水晶都倒下後，永久冰晶才開始照紀錄扣血。");
            Poll(0.5, AdvanceLightCrystals, "光水晶：依輸出扣血");
        }

        private void LightCrystalHitByPlayer(int index, uint amount)
        {
            // 繁中服分支（模擬重播）：重播時血量只照紀錄（同 BossHealth.Hit）。
            if (!_lightDamageRunning || Simulant.SimReplay.ReplayPlayback.Current != null)
                return;
            _lightHealth.Hit(index, amount);
            ShowLightCrystalHp(index);
            HandleZeroedCrystals(_lightHealth.Advance(0, NoTargets, NoRates, NoRates, 0));
        }

        private bool AdvanceLightCrystals()
        {
            if (!_lightDamageRunning)
                return false;

            var now = Now;
            // 繁中服分支（模擬重播）：重播時光水晶的血量照紀錄的比例（同 BossHealth.Drain），倒下的時間因此和當時相同（最多晚一次結算的間隔）。
            var replay = Simulant.SimReplay.ReplayPlayback.Current;
            if (replay != null)
            {
                for (var i = 0; i < LightCrystalData.Count; i++)
                {
                    if (!_lightHealth.Alive[i] || !replay.RecordedHpFraction(_light[i], out var fraction))
                        continue;
                    var recorded = fraction * FruDamageData.LightCrystal.MaxHp;
                    // 當時血量歸零後顯示的是 1 點（見 ShowLightCrystalHp），所以剩 1 點以下就算歸零。
                    if (recorded <= 1)
                        recorded = 0;
                    if (recorded < _lightHealth.Hp[i])
                        _lightHealth.Hit(i, _lightHealth.Hp[i] - recorded);
                }
                _lightAdvancedTo = Math.Max(_lightAdvancedTo, now);
                HandleZeroedCrystals(_lightHealth.Advance(0, NoTargets, NoRates, NoRates, 0));
                return _lightDamageRunning;
            }

            if (now <= _lightAdvancedTo)
                return true;
            var from = _lightAdvancedTo;
            var seconds = now - from;
            _lightAdvancedTo = now;
            var data = FruDamageData.LightCrystal;
            var self = IsDemo ? -1 : Self;
            var targets = new int[8];
            var factors = new double[8];
            for (var slot = 0; slot < 8; slot++)
            {
                targets[slot] = LightCrystalData.AssignedTarget(JpDir8[slot], _lightHealth.Alive);
                // 紀錄裡這個位置第一下（SlotStart）之前不打：這一段只算 SlotStart 之後的部分。
                factors[slot] = slot == self ? 0 : LightCrystalData.SlotOutputFactor(OutputFactor(slot), from, now, data.SlotStart[slot]);
            }
            HandleZeroedCrystals(_lightHealth.Advance(seconds, targets, data.SlotRate, factors, data.OtherRate));
            for (var i = 0; i < LightCrystalData.Count; i++)
                ShowLightCrystalHp(i);
            return _lightDamageRunning;
        }

        /// <summary>
        /// 血量剛歸零的光水晶：取消登記（不再受傷害），立刻倒下。四顆都歸零後停止結算。
        /// 練習者的傷害回呼不在排程執行緒上，所以倒下交給排程（延遲 0）執行。
        /// </summary>
        private void HandleZeroedCrystals(IReadOnlyList<int> zeroed)
        {
            foreach (var index in zeroed)
            {
                UnregisterDamageTarget(_light[index]);
                ShowLightCrystalHp(index);
                _lightZeroed++;
                Scheduler.ScheduleAfter(0, () => DropLightCrystal(index), "光水晶倒下（血量歸零）");
            }
            if (_lightZeroed >= LightCrystalData.Count)
                _lightDamageRunning = false;
        }

        /// <summary>
        /// 光水晶頭上的血量跟著計算的血量（做法同 BossHealth.Show，依比例）。倒下（KillLightCrystal）前最少留 1 點：
        /// KillLightCrystal 用 TakeDamage 打掉最後的血量才會播放死亡動作（同沒有勾選時血量播放到剩 1 點）。
        /// </summary>
        private void ShowLightCrystalHp(int index)
        {
            var crystal = _light[index];
            if (_lightHealth == null || !_lightAlive[index] || crystal == null || !crystal.IsActive)
                return;
            var max = crystal.Entity.MaxHp;
            if (max < 2)
                return;
            var shown = Math.Ceiling(_lightHealth.Hp[index] / FruDamageData.LightCrystal.MaxHp * max);
            crystal.SetHp((uint)Math.Max(1, Math.Min(max, shown)));
        }

        private void DropLightCrystal(int index)
        {
            if (_stopped || !_lightAlive[index])
                return;
            _lightDropped++;
            var deaths = FruDamageData.LightCrystal.RecordDeathsAt;
            var order = Math.Min(_lightDropped, deaths.Length);
            // 繁中服分支（2026-12-16）：紀錄的死亡事件晚約 2 秒，換成實際倒下（最後一下）的時間再對照。
            var recordAt = LightCrystalData.KilledAt(deaths[order - 1]) - FruDamageData.LightCrystal.LogAbsoluteZeroAt;
            _host.LogSim(FormattableString.Invariant(
                $"光水晶（{LightCrystalDirections[index]}）在 {Now:0.0} 秒倒下（紀錄那一場第 {order} 個在 {recordAt:0.0} 秒倒下）。"));
            KillLightCrystal(index);
        }

        /// <summary>
        /// 依輸出扣血：最後一個光水晶倒下時才開始照紀錄扣永久冰晶。
        /// 〔推論〕四個光水晶倒下後永久冰晶才打得動（見 AttackNextCrystal 的說明「光水晶還在時永久冰晶無敵」），
        /// 所以紀錄的扣血曲線從這一刻開始：offset 讓這一刻對到紀錄裡最後一個光水晶倒下的時間（LightCrystal.RecordLastDeathAt）。
        /// 在這之前永久冰晶沒有登記，練習者打它不計算。
        /// </summary>
        private void StartIceVeilHealth()
        {
            if (_iceVeilHealth != null || _iceVeilFailed || _stopped)
                return;
            var crystals = FruDamageData.LightCrystal;
            var recordBreaksAt = FruDamageData.IceVeil.LogEndsAt - crystals.LogAbsoluteZeroAt;
            // 繁中服分支（2026-12-16）：對到紀錄裡最後一個光水晶實際倒下（最後一下）的時間，不是死亡事件（晚約 2 秒）。
            // 光水晶現在歸零就倒下，比原本早 2 秒；換算後永久冰晶扣血的時間相對光水晶歸零不變，只是不會一開始就跳掉一段。
            var recordKilledAt = LightCrystalData.KilledAt(crystals.RecordLastDeathAt);
            _iceVeilHealth = new BossHealth(this, "永久冰晶", _iceVeil, FruDamageData.IceVeil, recordKilledAt - Now,
                onZero: () =>
                {
                    DamageMessage(FormattableString.Invariant($"永久冰晶的血量在 {Now:0.0} 秒打掉了（紀錄那一場是 {recordBreaksAt:0.0} 秒）。"), echo: true);
                    // 繁中服分支（2026-12-23）：碎冰擊之後才打掉時，打掉的當下就破碎（IceVeilBreaksAt 時還有血，見 BreakIceVeilWhenDown）。
                    if (_breakIceOnZero)
                        Scheduler.ScheduleAfter(0, BreakIceVeil, "永久冰晶被打掉");
                });
            _iceVeilHealth.Start();
            _host.LogSim(FormattableString.Invariant(
                $"依輸出扣血：永久冰晶從 {Now:0.0} 秒起照紀錄扣血（紀錄那一場最後一個光水晶在 {recordKilledAt - crystals.LogAbsoluteZeroAt:0.0} 秒倒下，從那時算起）。"));
        }

        private void GaiaHitsIceVeil()
        {
            if (_iceVeilHealth != null)
            {
                _iceVeilHealth.Strike(FruDamageData.IceVeil.MaxHp * GaiaHitShare);
                return;
            }
            // 繁中服分支（2026-12-14）：依輸出扣血時光水晶還沒全倒，永久冰晶還沒開始扣血（StartIceVeilHealth），碎冰擊不扣。
            if (DamageActive)
                _host.LogSim("依輸出扣血：光水晶還沒全部倒下，永久冰晶還打不動（推論），蓋婭的碎冰擊這次不扣血。");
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
                // 繁中服分支（2026-12-15，讀條後的停頓）：〔FF Logs 9 場〕暗水晶的讀條列 3.0 秒，0.29 秒後本人出招（和扇形同一刻）；
                // 原本讀條列 3.3 秒、本人沒有出招。扇形（輔助角色）的時間不變。
                CastFromWithSelfEffect(_dark[index], (ActionId)SinboundBlizzardVisual, DarkCrystalCastBar);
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
            // 〔攻略〕第二次圓圈時，光水晶連線離它最近的人（使用者說明，2026-12-12）。
            // 繁中服分支（2026-12-23）：〔記錄檔〕連線在 47.84 秒，是第二次圓圈讀條到一半（原本排在判定時 49.45）。
            if (Array.IndexOf(StormCastsAt, castAt) == 1)
                Scheduler.Schedule(Origin + RayTethersAt, AttachRayTethers, "光水晶連線最近的人");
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
                // 繁中服分支（2026-12-15）：首領傷害，沒勾選時不做事。0x9D41＝40257；被連線的人與被波及的人都吃這一下。
                IncomingHit(HiemalRay, "光水晶的連線攻擊", hit.Select(member => member.Actor));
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
            // 施法者倒下，讀條中斷：取消它還沒爆炸的圓圈（輔助施法者 4＋index 專門放這顆光水晶的圓圈）。
            // 〔使用者確認 2026-12-16〕光水晶倒下時還在讀的技能中斷、不會放出來；之後的圓圈、連線、連線攻擊都先檢查 _lightAlive。
            // 倒下前已經命中的連線攻擊，留下的出血區域照常出現。
            Scene.Helpers[4 + index]?.StopCasting();
            crystal.TakeDamage(uint.MaxValue);
            // 繁中服分支：淡出後再回收，不要瞬間消失。
            crystal.FadeAndDespawn(1);
            AttackNextCrystal();
            if (_lightAlive.Any(alive => alive))
                return;

            // 〔攻略：tuufless FRU P2〕四個光水晶倒下後蓋婭喊「My power surges!」，日語語音 8205557「力があふれる」。
            // 灰機 wiki：蓋婭（四個暗水晶都沒有被破壞時）的喊話 18313「力量湧現出來了！」，連同文字一起顯示。
            Scene.Yell(_iceVeil, 8205557, (ushort)GaiaName, 18313);
            TetherDarkCrystalsToGaia();
            _host.LogSim(DamageActive
                ? "四個光水晶都倒下了。永久冰晶要打到 50% 以下，蓋婭的碎冰擊會打掉 50%；在無盡冰河讀完前沒倒下就全滅。"
                : "四個光水晶都倒下了。實戰這時永久冰晶才打得動，要在時間切讀完前打到 50% 以下；模擬不計算永久冰晶的血量。");
            // 繁中服分支（2026-12-14）：依輸出扣血時永久冰晶從這時才開始扣血。
            if (DamageActive)
                StartIceVeilHealth();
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
                crystal.CancelTether();
            }
            // 繁中服分支（2026-12-15）：碎冰擊由蓋婭本人放〔FF Logs：施放者是蓋婭，瞬發，2 秒後命中〕，連線同時取消。
            // 蓋婭沒有生成時退回原本的做法（輔助角色在場中放）。
            var gaia = Scene.Gaia;
            if (gaia != null && gaia.IsActive)
            {
                gaia.CancelTether();
                gaia.ExecuteActionEffect(Icecrusher, _iceVeil, null, null, 1, 2.1f);
                Scheduler.ScheduleAfter(StageCheckAfter, () => Diagnose(CheckGaiaStrike), "檢查蓋婭第二次搥冰的動作");
                // 繁中服分支（2026-12-15）：喊聲「そりゃ！」〔推論，見 TransitionData.GaiaIcecrusherVoice〕。
                Voice(gaia, TransitionData.GaiaIcecrusherVoice);
                // 〔記錄檔〕冰破時換成跪姿（BreakIceVeil 之外獨立排，永久冰晶沒打掉也照換）。
                Scheduler.Schedule(Origin + IceVeilBreaksAt, Scene.KneelGaia, "蓋婭跪下");
            }
            else
            {
                var helper = Scene.PlaceHelper(0, Center);
                helper.ExecuteActionEffect(Icecrusher, _iceVeil, null, null, 1, 2.1f);
            }
        }

        /// <summary>
        /// 模擬隊員的攻擊目標（使用者回報水晶沒人在打，2026-12-12）：光水晶還在時永久冰晶無敵，
        /// 正點的人打自己那一區的光水晶，斜點的人打自己順時針方向 45 度那個正點的光水晶
        /// 〔攻略：日野巨集頁「遠隔：時計回りの光水晶を攻撃」；使用者說明：同組幫忙〕。
        /// 日野站位下（2026-12-14 起）：西北 D3→北 MT、西南 H1→西 D1、東南 D4→南 ST、東北 H2→東 D2。
        /// 自己那個光水晶倒了就去打還在的下一個，四個都倒下後全隊打永久冰晶。只影響攻擊動作，不會讓隊員走過去。
        /// 繁中服分支（2026-12-14）：規則移到 LightCrystalData.TargetOf（和原本的寫法相同，有單元測試），行為不變。
        /// 依輸出扣血時模擬隊員實際扣的是分到的那顆（LightCrystalData.AssignedTarget），見 StartLightCrystalDamage；這裡只是畫面上的目標。
        /// </summary>
        private void AttackNextCrystal()
        {
            try
            {
                Scene.SetCombatTarget(_iceVeil);
                for (var slot = 0; slot < Scene.Party.Count && slot < 8; slot++)
                {
                    var index = LightCrystalData.TargetOf(JpDir8[slot], _lightAlive);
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
            // 繁中服分支（2026-12-23）：已經破碎就不用檢查（破碎改到讀完之前）。
            if (_iceBroken)
                return;
            if (_iceVeilHealth == null)
            {
                // 繁中服分支（2026-12-14）：依輸出扣血時永久冰晶要等四個光水晶倒下才開始扣血（StartIceVeilHealth），
                // 讀完時還沒開始，就是光水晶沒有全部打倒、永久冰晶打不動〔推論〕，同樣全滅（重現規則 1：DPS 檢查沒過）。
                if (DamageActive && !_iceVeilFailed)
                {
                    _iceVeilFailed = true;
                    EnrageWipe("無盡冰河", "光水晶在時間切前沒有全部打倒（永久冰晶要等四個光水晶倒下才打得動，推論），");
                }
                return;
            }
            _iceVeilHealth.Stop(report: true);
            if (_iceVeilHealth.Zeroed)
            {
                BreakIceVeil();
                return;
            }
            _iceVeilFailed = true;
            EnrageWipe("無盡冰河", FormattableString.Invariant($"永久冰晶在時間切前沒有打掉（還剩 {_iceVeilHealth.Percent:0.0}%，蓋婭的碎冰擊固定打 50%，隊伍要先打到 50% 以下），"));
        }

        private bool _iceVeilFailed;

        /// <summary>
        /// 實戰破碎的那一刻。依輸出扣血時血量還沒打掉就先不破，等打掉（onZero）或無盡冰河讀完時處理（繁中服分支，2026-12-23）。
        /// </summary>
        private void BreakIceVeilWhenDown()
        {
            if (DamageActive && (_iceVeilHealth == null || !_iceVeilHealth.Zeroed))
                _breakIceOnZero = true;
            else
                BreakIceVeil();
        }

        /// <summary>〔記錄檔〕75.10 秒希瓦·米特隆播 3239，姿態 0x1F 維持到融合（P3 開頭）；還被冰封時不做。</summary>
        private void UsurperRaisesHand()
        {
            if (_iceBroken)
                PlayIfActive(Scene.Shiva, TransitionData.UsurperRaiseTimeline);
        }

        private void BreakIceVeil()
        {
            if (_iceVeilFailed || _iceBroken)
                return;
            _iceBroken = true;
            _crystalsActive = false;
            _iceVeilHealth?.Stop(report: true);
            _iceVeil.StopCasting();
            _iceVeil.SetTargetable(false);
            // 繁中服分支（2026-12-15）：〔FF Logs 9 場〕永久冰晶是「死亡」（原本直接隱藏）。依輸出扣血時血量已經是 0，所以用 Scene.PlayDeath。
            Scene.PlayDeath(_iceVeil);
            // 繁中服分支（2026-12-15，使用者回報）：永久冰晶打掉後希瓦還在場上，之後對蓋婭施法把她變成暗之巫女（P3 完整）。
            // 原本跟著永久冰晶一起隱藏；改成解凍、留在場中（不可選中）。
            // 〔記錄檔〕同一刻解除狀態 2056、換成姿態 0x1F。
            if (Scene.Shiva != null && Scene.Shiva.IsActive)
            {
                Scene.Shiva.RemoveStatus(Frozen);
                Scene.Shiva.RemoveStatus(TransitionData.ShivaFrozenStatus);
            }
            Pose(Scene.Shiva, TransitionData.UsurperRaisedModelState);
            ClearActorTargets();
            Scene.SetCombatTarget(null);
            ShatterIceBlock();
            SwitchMusic(Scene.P3);
            var message = "永久冰晶被擊碎。接下來是 P3。";
            _host.LogSim(message);
            GameChat.SendEcho(message, playSound: false);
        }

        /// <summary>〔記錄檔〕75.01 秒冰塊（0x18）收起，碎冰（0x19）出現；碎冰在 81.04 秒收起，全程時由換階段的程式收（FullRun.EndPhase）。</summary>
        private void ShatterIceBlock()
        {
            if (!_iceBlockShown)
                return;
            _iceBlockShown = false;
            Scene.IceShardsShown = true;
            PlayShatterSound();
            PlayIceEffect(0x18, 0x8, 4, () => !_iceBlockShown, "冰塊收起");
            PlayIceEffect(0x19, 0x2, 1, () => Scene.IceShardsShown, "碎冰");
        }

        private void ClearIceEffects()
        {
            RemoveOuterIce();
            if (_iceBlockShown)
                Scene.PlayMapEffect(0x18, 0x8, 4);
            _iceBlockShown = false;
            if (!Scene.KeepIceShards)
                Scene.ClearIceShards();
        }

        protected override void OnStop()
        {
            _iceVeilHealth?.Stop(report: false);
            // 繁中服分支（2026-12-14）：依輸出扣血的光水晶停止結算、取消登記，還沒倒下的不再倒下。
            _stopped = true;
            _lightDamageRunning = false;
            if (_lightHealth != null)
                foreach (var crystal in _light)
                    if (crystal != null)
                        UnregisterDamageTarget(crystal);
            try
            {
                RestoreMusic();
                ClearActorTargets();
                ClearIceEffects();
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
