using Simulant.Content.U7a.Data;
using Simulant.Core.Entity;
using Simulant.Core.Environment;
using Simulant.Core;
using Simulant.Game;
using Simulant.Simulation.Geometry;
using Simulant.Simulation.Mechanics;
using Simulant.Simulation.Options;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Timeline;
using Simulant.Simulation;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System;
using static Simulant.Utils.Maths;

namespace Simulant.Content.U7a.Presets
{
    internal enum TurnOfHeavensVariant
    {
        Any, Fire, Lightning
    }

    internal enum TurnOfHeavensLayout
    {
        Any, FireWest, FireEast
    }

    // 繁中服移植時新增。原作者沒有這段機制的預設，沒有實戰回放可對照。
    // 有資料依據的部分（BossMod FRUStates.P1TurnOfTheHeavensBoundOfFaith、P1BoundOfFaith.cs、P1Blastburn.cs、FRUEnums.cs，
    // 以及一份公開 FFLogs 記錄的技能時間）：
    //   光輪召喚讀條 7 秒；雷直線（長 80 寬 10）在讀條開始後 8.1 秒，1.7 秒後擴為寬 20；
    //   再 4.3 秒後火直線（寬 10），2 秒後向兩側擊退 15；再 2.1 秒後光輪爆炸（擴大的半徑 10，其餘半徑 5）；
    //   火連線在四人分攤（半徑 6）前 10.6 秒出現，分攤在光輪爆炸後 4 秒結算。
    // 依使用者提供的攻略圖與說明：光輪配置、第一組直線（雷，兩段）沿東西向、第二組直線（火，第二段擊退）沿南北向、
    // 開場兩組在 A、C 點、各時間點的站位、連線交換規則。
    // 推論的部分：光輪距中心的距離（由圖量得約 15）、雷屬擴大時改站西側、五個分身的位置、
    // 浮游拘束的時間（借用罪壤斷的間隔）。光輪本體用資料表的模型生成，是否與實戰外觀相同未驗證。
    [PhaseSelectionOrder(1.2)]
    internal sealed class P12b光轮召唤 : U7aPreset
    {
        public override string Name => "P1-2 暴風破（分身）＋光輪召喚";
        public override string Author => "Claude（依 BossMod 資料與攻略圖）";
        public override DateTime LastUpdated => new DateTime(2026, 12, 9);
        public override PhaseData Phase => Scene.P1;
        public override string Description => "繁中服移植時新增，沒有實戰回放可對照，演出細節可能與實戰有出入。\n\n" +
            "先是中央分身的暴風破：四發扇形連發，規則與開場相同（站位 MT 北、ST 南、H1 西、H2 東、D1 西南、D2 東南、D3 西北、D4 東北）。" +
            "第一發後不久光輪召喚開始讀條、光輪出現；第四發躲完後 MT 組到 A 點、ST 組到 C 點。\n\n" +
            "光輪分成兩組：北、西北、西、西南一組，東北、東、東南、南一組，一組火一組雷，哪組是火每次可能不同。讀條為火就是火光輪擴大，讀條為雷就是雷光輪擴大，站到沒有擴大的那一側。\n\n" +
            "走法：MT 組在 A 點、ST 組在 C 點等東西向的兩段直線結束，接著 TH 往偏北、DPS 往偏南，靠在南北中線旁的安全側等第二組直線的第一段，判定後水平走進場中吃擊退，擊退時持續往場中走，" +
            "回到中線旁處理兩組四人分攤。安全側是沒有擴大的那種光輪所在的一側。\n\n" +
            "分攤分為 TH 組（北）與 DPS 組（南）。同組兩人被連線時，優先級低的那位換到另一組，另一組由 MT 或 D1 換過來。" +
            "組內優先級 H1 > H2 > ST > MT、D4 > D3 > D2 > D1。\n\n" +
            "分身的位置是推論；光輪本體的外觀未經實戰比對。";

        public override List<SimOptionBase> Options { get; } = new List<SimOptionBase>
        {
            RoleOption<Role8>(nameof(PlayerSlot)),
            new ComboBoxOption<TurnOfHeavensVariant>(nameof(Variant), "擴大的屬性", TurnOfHeavensVariant.Any, new Map<TurnOfHeavensVariant>
            {
                [TurnOfHeavensVariant.Any] = "隨機",
                [TurnOfHeavensVariant.Fire] = "火",
                [TurnOfHeavensVariant.Lightning] = "雷"
            }),
            new ComboBoxOption<TurnOfHeavensLayout>(nameof(Layout), "光輪配置", TurnOfHeavensLayout.Any, new Map<TurnOfHeavensLayout>
            {
                [TurnOfHeavensLayout.Any] = "隨機",
                [TurnOfHeavensLayout.FireWest] = "火在西側（北、西北、西、西南）",
                [TurnOfHeavensLayout.FireEast] = "火在東側（東北、東、東南、南）"
            }),
            new ComboBoxOption<CyclonicBreakVariant>(nameof(ConeVariant), "暴風破：分攤或分散", CyclonicBreakVariant.Any, new Map<CyclonicBreakVariant>
            {
                [CyclonicBreakVariant.Any] = "隨機",
                [CyclonicBreakVariant.Stack] = "雙人分攤",
                [CyclonicBreakVariant.Spread] = "八人分散"
            }),
            new ComboBoxOption<CyclonicBreakStackRole>(nameof(ConeStackRole), "暴風破：分攤點名對象", CyclonicBreakStackRole.Any, new Map<CyclonicBreakStackRole>
            {
                [CyclonicBreakStackRole.Any] = "隨機",
                [CyclonicBreakStackRole.Supports] = "坦克與治療",
                [CyclonicBreakStackRole.Dps] = "DPS"
            })
        };

        // 暴風破（分身）：讀條 7 秒，結束後 0.7 秒第一發，之後每 2 秒一發。光輪召喚在第一發後 0.2 秒開始讀條
        // （cactbot 時間軸：暴風破第一發 56.6、光輪召喚讀條結束 63.8，讀條 7 秒）。
        // 依公開 FFLogs 記錄（RrMJFhDNnHYkVfL1 fight 3）：分身 48.895 秒開始讀暴風破（顯示 6.7 秒）、56.480 秒第一發；
        // 56.924 秒開始讀光輪召喚（顯示 6.7 秒），即暴風破讀條開始後 8.03 秒。
        // 暴風破的數值集中在 Data/CyclonicBreakData.cs（與本體版共用，含各項來源）；這裡保留原本的名稱。
        private const float ConeCastDuration = CyclonicBreakData.ImageCastDuration;
        private const double FirstConeAt = CyclonicBreakData.ImageFirstConeAt;
        private const double ConeInterval = CyclonicBreakData.ConeInterval;
        private const double LastConeAt = FirstConeAt + ConeInterval * 3;
        private const double T = CyclonicBreakData.TurnOfHeavensCastAt;
        private const float ConeRange = CyclonicBreakData.ConeRange;
        private const float ConeAngle = CyclonicBreakData.ConeAngle;
        private const float SpotRadius = CyclonicBreakData.SpotRadius;
        private const float PairRadius = CyclonicBreakData.PairRadius;
        private const float SpreadRadius = CyclonicBreakData.SpreadRadius;
        private static readonly double HalfStep = CyclonicBreakData.HalfStep;
        private static readonly double[] SpotHeadings = CyclonicBreakData.SpotHeadings;
        private static readonly int[] Partners = CyclonicBreakData.Partners;
        private readonly float[] _coneHeadings = new float[8];
        private readonly bool[] _coneActive = new bool[8];
        private bool _coneStack;
        private bool _coneStackOnSupports;

        private const int BurnoutHelper = 8;
        private const int BlastburnHelper = 9;
        private const int HaloHelperStart = 10;
        // 以下以光輪召喚開始讀條為零點，依同一份 FFLogs 記錄：雷燃燒擊與雷燃爆同時開始讀條（顯示 7.7、9.4 秒），雷燃爆 9.67 秒結算；
        // 火燃燒擊與火燃爆 6.02 秒開始讀條（顯示 7.7、9.7 秒），火燃爆 16.0 秒擊退；7.98 秒兩名玩家獲得獵物與死爆印（連線），
        // 8.02 秒連線分身開始讀罪壤刺（顯示 9.7 秒）；光輪 10.08 秒開始讀光炎（顯示 7.7 秒）；18.63 秒浮游拘束（3.96 秒）；22.01 秒分攤。
        // 光輪召喚的數值集中在 Data/TurnOfHeavensData.cs（含各項來源）；這裡保留原本的名稱。
        private const float CastDuration = TurnOfHeavensData.CastDuration;
        private const double LineCastAt = TurnOfHeavensData.LineCastAt;
        private const float LineCastDuration = TurnOfHeavensData.LineCastDuration;
        private const double LightningLineAt = TurnOfHeavensData.LightningLineAt;
        private const double BurnoutAt = TurnOfHeavensData.BurnoutAt;
        private const double HaloCastAt = TurnOfHeavensData.HaloCastAt;
        private const double FireLineAt = TurnOfHeavensData.FireLineAt;
        private const double KnockbackAt = TurnOfHeavensData.KnockbackAt;
        private const double HalosAt = TurnOfHeavensData.HalosAt;
        private const double StacksAt = TurnOfHeavensData.StacksAt;
        private const double TetherAt = TurnOfHeavensData.TetherAt;
        private const float FettersDuration = TurnOfHeavensData.FettersDuration;
        private const double FettersAt = TurnOfHeavensData.FettersAt;
        private const float HaloRadius = TurnOfHeavensData.HaloRadius;
        private const float LaneOffset = TurnOfHeavensData.LaneOffset;
        private const float WaymarkRadius = TurnOfHeavensData.WaymarkRadius;
        private const float InnerWait = TurnOfHeavensData.InnerWait;
        private const float KnockbackWait = TurnOfHeavensData.KnockbackWait;
        private const float KnockbackDistance = TurnOfHeavensData.KnockbackDistance;
        private const float StackDistance = TurnOfHeavensData.StackDistance;
        private static readonly bool[] WestHalo = TurnOfHeavensData.WestHalo;
        private static readonly int[] Priority = TurnOfHeavensData.Priority;

        private readonly SimActor[] _images = new SimActor[6];
        private readonly SimActor[] _halos = new SimActor[8];
        private readonly int[] _lanes = new int[8];
        private int[] _tethered;
        private bool _fire;
        private bool _fireWest;
        private int _safeSide;

        [SimOption] public TurnOfHeavensVariant Variant { get; set; }
        [SimOption] public TurnOfHeavensLayout Layout { get; set; }
        [SimOption] public CyclonicBreakVariant ConeVariant { get; set; }
        [SimOption] public CyclonicBreakStackRole ConeStackRole { get; set; }
        protected override double OpeningLeadIn => 4;

        public P12b光轮召唤() : base(18, 9707)
        {
        }

        protected override void PrepareBosses(Action<SimActor> ready) => Eden.PrepareFatebreaker(ready);

        protected override void PrepareExercise()
        {
            _coneStack = ConeVariant == CyclonicBreakVariant.Any ? Random.Next(2) == 0 : ConeVariant == CyclonicBreakVariant.Stack;
            _coneStackOnSupports = ConeStackRole == CyclonicBreakStackRole.Any ? Random.Next(2) == 0 : ConeStackRole == CyclonicBreakStackRole.Supports;
            _fire = Variant == TurnOfHeavensVariant.Any ? Random.Next(2) == 0 : Variant == TurnOfHeavensVariant.Fire;
            _fireWest = Layout == TurnOfHeavensLayout.Any ? Random.Next(2) == 0 : Layout == TurnOfHeavensLayout.FireWest;
            // 沒有擴大的那種光輪所在的一側安全。
            _safeSide = _fire == _fireWest ? 1 : -1;
            var first = Random.Next(8);
            var second = (first + 1 + Random.Next(7)) % 8;
            _tethered = new[] { first, second };
            AssignLanes();
        }

        // 依被連線的兩人決定 TH 與 DPS 各走哪一側；兩人同組時依優先級換位。連線改選後要重新計算。
        private void AssignLanes()
        {
            for (var slot = 0; slot < 8; slot++)
                _lanes[slot] = slot < 4 ? -1 : 1;

            var first = _tethered[0];
            var second = _tethered[1];
            if (first < 0 || second < 0 || _lanes[first] != _lanes[second])
                return;

            var flex = Priority[first] < Priority[second] ? first : second;
            // 另一組固定由 MT 或 D1 換過來。
            var partner = _lanes[flex] < 0 ? 4 : 0;
            _lanes[flex] = -_lanes[flex];
            _lanes[partner] = -_lanes[partner];
        }

        // 原定被連線的人若已陣亡，改連還活著的人（首領的機制不會對陣亡者使用）；沒有人可選時取消那條連線。
        private void RetargetTethers()
        {
            var changed = false;
            for (var i = 0; i < _tethered.Length; i++)
            {
                var other = _tethered[1 - i];
                var chosen = RetargetIfDead(_tethered[i], slot => slot != other);
                changed |= chosen != _tethered[i];
                _tethered[i] = chosen;
            }

            if (changed)
                AssignLanes();
        }

        private static Vector2 HaloPosition(int clockSpot) => Center + HaloRadius * UnitVector(Math.PI - clockSpot * Math.PI / 4);
        private Vector2 LanePosition(int slot, float distance) => Center + new Vector2(_safeSide * distance, _lanes[slot] * LaneOffset);
        private static readonly Vector2[] ImagePositions =
        {
            new Vector2(0, 0), new Vector2(-20, 0), new Vector2(0, -20), new Vector2(20, 0), new Vector2(0, 20),
            // 讀光輪召喚的分身站在 A 點附近（使用者說明）。
            new Vector2(0, -12)
        };

        // 開場 MT 組（MT、H1、D1、D3）在 A 點（北）、ST 組（ST、H2、D2、D4）在 C 點（南），光輪召喚開始後才出現光輪（使用者說明）。
        // A、C 點距中心約 10，由攻略圖量得。
        private SimPosition GroupPosition(int slot)
            => Spot(Center + new Vector2(0, slot % 2 == 0 ? -WaymarkRadius : WaymarkRadius), 1.2f);

        protected override SimPosition InitialPartyPosition(int slot) => Spot(SpotPosition(slot), 0.3f);

        private static Vector2 SpotPosition(int slot) => Center + SpotRadius * UnitVector(SpotHeadings[slot]);

        private Vector2 HalfStepPosition(int slot)
        {
            // 分攤時 DPS 順時針、坦克與治療逆時針，兩人在中間會合；分散時全員順時針並站遠。
            var clockwise = !_coneStack || slot >= 4;
            var heading = SpotHeadings[slot] + (clockwise ? -HalfStep : HalfStep);
            return Center + (_coneStack ? PairRadius : SpreadRadius) * UnitVector(heading);
        }

        private void FirstCones()
        {
            var snapshot = PartySnapshot.Capture(Eden.Party);
            var origin = Center;
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                var slot = i;
                // 扇形只瞄準還活著的人；沒有被瞄準的人，後續三發也不存在。
                _coneActive[slot] = IsAlive(slot);
                if (!_coneActive[slot])
                    continue;
                var heading = (float)origin.HeadingTo(snapshot.Get(slot).Position);
                _coneHeadings[slot] = heading;
                var cone = HitArea("第一發扇形引導", ActionArea.Cone(ConeRange, ConeAngle), origin, heading, result =>
                {
                    var helper = Helper(HaloHelperStart + slot, origin, heading);
                    helper.ExecuteActionEffect(ActionId.旋风破_首发, helper, heading, result.HitActors, 1, 0.6f);
                }, new[] { slot });
                cone.LockedSnapshot = snapshot;
                cones.Add(cone);
            }
            Run(cones);
        }

        private void FollowUpCones(string name, int steps)
        {
            var cones = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                if (!_coneActive[i])
                    continue;
                var heading = (float)(_coneHeadings[i] - steps * HalfStep);
                cones.Add(Avoid(name, ActionId.旋风破_后续, Center, HaloHelperStart + i, ActionArea.Cone(ConeRange, ConeAngle), heading,
                    MechanicFailureSeverity.Fatal));
            }
            Run(cones);
        }

        private void ResolveConeStackOrSpread()
        {
            var mechanics = new List<SimMechanic>();
            if (_coneStack)
            {
                for (var i = 0; i < 4; i++)
                {
                    var original = _coneStackOnSupports ? i : i + 4;
                    var pair = new[] { original, Partners[original] };
                    // 點名的人已陣亡時改點別人（使用者說明）。改點誰沒有資料，這裡選他的搭檔，兩人原本的站位才仍然成立。
                    var target = RetargetIfDead(original, slot => pair.Contains(slot));
                    if (target < 0)
                        continue;
                    var stack = Stack("雙人分攤", target, 2, pair, ActionId.旋风破_双人分摊);
                    stack.MaxPlayers = 2;
                    mechanics.Add(stack);
                }
            }
            else
            {
                for (var slot = 0; slot < 8; slot++)
                    mechanics.Add(Spread("八人分散", slot, ActionId.旋风破_分散, protectCrystal: false));
            }
            Run(mechanics);
        }

        private SimTimeline BuildCones()
        {
            var castAction = _coneStack ? ActionId.旋风破_分身分摊读条 : ActionId.旋风破_分身分散读条;
            return new SimTimeline()
                .At(0, () =>
                {
                    if (Embedded)
                        ShowImages(true);
                    CastFrom(_images[0], castAction, ConeCastDuration);
                }, "分身暴風破讀條")
                .At(EmbedDelay, () => MoveAll(slot => Spot(SpotPosition(slot), 0.3f), EmbedDelay + 1.5, FirstConeAt + 0.05, urgent: true),
                    "全隊就引導位")
                .At(FirstConeAt, FirstCones, "第一發扇形：瞄準每名玩家")
                .At(FirstConeAt + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + 1.4, FirstConeAt + ConeInterval + 0.1, urgent: true), "走半格，準備分攤或分散")
                .At(FirstConeAt + ConeInterval, () =>
                {
                    FollowUpCones("第二發扇形", 0);
                    ResolveConeStackOrSpread();
                }, "第二發扇形與分攤/分散結算")
                .At(FirstConeAt + ConeInterval + 0.1, () => MoveAll(slot => Spot(SpotPosition(slot), 0.3f),
                    FirstConeAt + ConeInterval + 1.4, FirstConeAt + ConeInterval * 2 + 0.1, urgent: true), "回原位")
                .At(FirstConeAt + ConeInterval * 2, () => FollowUpCones("第三發扇形", 1), "第三發扇形")
                .At(FirstConeAt + ConeInterval * 2 + 0.1, () => MoveAll(slot => Spot(HalfStepPosition(slot), 0.25f),
                    FirstConeAt + ConeInterval * 2 + 1.4, LastConeAt + 0.1, urgent: true), "再走半格")
                .At(LastConeAt, () => FollowUpCones("第四發扇形", 2), "第四發扇形")
                .At(LastConeAt + 0.1, () => MoveAll(GroupPosition, T + LightningLineAt - 0.3, T + BurnoutAt + 0.1, urgent: true),
                    "MT 組到 A 點、ST 組到 C 點");
        }

        /// <summary>串接執行時，前一段機制還沒結束，隊友延後這麼多秒才去引導位。</summary>
        internal double EmbedDelay;

        internal void ShowImages(bool show)
        {
            for (var i = 0; i < _images.Length; i++)
            {
                var image = _images[i];
                if (show)
                {
                    var position = Center + ImagePositions[i];
                    image.ActorSetPos(new Vector3(position, 0), i == 0 ? 0 : (float)position.HeadingTo(Center));
                    image.EnableDraw();
                }
                else
                {
                    image.Entity.DisableDraw();
                    image.ActorSetPos(new Vector3(Center + new Vector2(0, -300), 0), 0);
                }
            }
        }

        internal void HideEverything()
        {
            ShowImages(false);
            ShowHalos(false);
        }

        private void ShowHalos(bool show)
        {
            for (var i = 0; i < _halos.Length; i++)
            {
                var halo = _halos[i];
                if (show)
                {
                    halo.ActorSetPos(new Vector3(HaloPosition(i), 0), 0);
                    halo.EnableDraw();
                }
                else
                {
                    halo.Entity.DisableDraw();
                    halo.ActorSetPos(new Vector3(Center + new Vector2(0, -300), 0), 0);
                }
            }
        }

        protected override void PrepareAdditionalActors(Action ready)
        {
            var actorReady = SimScene.WhenAllActorsReady(_images.Length + _halos.Length, ready);
            for (var i = 0; i < _halos.Length; i++)
            {
                var index = i;
                // 光輪本體：火為 BNpcBase 17821、雷為 17822（BossMod FRUEnums 的 0x459D、0x459E），模型由資料表決定。
                Eden.EntityManager.SpawnNetworkBNpc(new NetworkNpcSpawnSpec
                {
                    BNpcBaseId = (WestHalo[index] == _fireWest) ? 17821u : 17822u,
                    // 光輪召喚開始前不該看到光輪，先生成在場外遠處。
                    Pos = new Vector3(Center + new Vector2(0, -300), 0),
                    Heading = 0,
                    Level = 100,
                    Targetable = false,
                    EnemyListVisibility = false
                }, actor =>
                {
                    _halos[index] = actor;
                    actorReady();
                });
            }
            for (var i = 0; i < _images.Length; i++)
            {
                var index = i;
                var position = Center + ImagePositions[index];
                var heading = index == 0 ? 0 : (float)position.HeadingTo(Center);
                // 串接執行時分身要到這段機制才出現，先生成在場外遠處。
                SpawnMechanicActor(17820, 9708, 3021, 0xA55BF5, Embedded ? Center + new Vector2(0, -300) : position, heading, actor =>
                {
                    _images[index] = actor;
                    actorReady();
                });
            }
        }

        protected override void SchedulePrelude()
        {
            // 實戰這段期間絕命戰士本體不在場上。
            BeforeOpening(-4, () =>
            {
                Play(Boss, 7737);
                Boss.SetTargetable(false);
                Eden.EntityManager.SetEnemyListVisibility(Boss, false);
                // 分身不可選中，放進敵對列表才看得到讀條（罪壤斷的分身也是這樣處理）。
                foreach (var image in new[] { _images[0], _images[1], _images[2], _images[5] })
                    Eden.EntityManager.SetEnemyListVisibility(image, true);
            }, "絕命戰士本體退場，讀條的分身進敵對列表");
            foreach (var time in new[] { -3.9, -2.0, -0.1 })
                BeforeOpening(time, () => ShowHalos(false), "光輪召喚前隱藏光輪");
        }

        protected override SimTimeline BuildExercise() => BuildCones().At(T, BuildTurnOfHeavens());

        private SimTimeline BuildTurnOfHeavens()
        {
            var north = _images[1];
            var south = _images[2];
            return new SimTimeline()
                .At(0, () =>
                {
                    CastFrom(_images[5], _fire ? ActionId.光轮召唤_火 : ActionId.光轮召唤_雷, CastDuration);
                    // 看不到光輪本體，改用訊息告知這一輪的配置。
                    _host.LogSim($"光輪配置：火在{(_fireWest ? "西" : "東")}側，雷在{(_fireWest ? "東" : "西")}側。");
                }, "光輪召喚讀條")
                .At(TetherAt, () =>
                {
                    // 光輪召喚讀條結束時，光輪與連線同時出現（連線時間取自 FFLogs 記錄的獵物狀態；光輪出現時間依使用者說明與連線同時）。
                    ShowHalos(true);
                    RetargetTethers();
                    for (var i = 0; i < _tethered.Length; i++)
                    {
                        if (_tethered[i] < 0)
                            continue;
                        var image = _images[3 + i];
                        var player = Eden.Party[_tethered[i]];
                        image.TetherTo(player, 249u);
                        player.SetStatus(StatusId.连线点名, (float)(StacksAt - TetherAt), 0, image);
                        player.SetStatus(StatusId.死爆印, 15, 0, image);
                        CastFrom(image, ActionId.光轮召唤_罪壤刺, 9.7f);
                    }
                }, "光輪與火連線出現，連線分身讀罪壤刺")
                .At(LineCastAt, () =>
                {
                    CastFrom(north, ActionId.光轮召唤_燃烧击雷, LineCastDuration);
                    CastFrom(Helper(BurnoutHelper, north.Pos, north.Heading), ActionId.光轮召唤_雷燃爆, (float)(BurnoutAt - LineCastAt), north.Heading);
                }, "雷直線讀條")
                .At(LightningLineAt, () => Run(Line("雷直線", ActionId.光轮召唤_燃烧击雷, north, 10)), "雷直線結算")
                .At(BurnoutAt, () => Run(Avoid("雷直線擴寬", ActionId.光轮召唤_雷燃爆, north.Pos, BurnoutHelper,
                    ActionArea.Rectangle(80, 20), north.Heading, MechanicFailureSeverity.Fatal)), "雷直線擴寬結算")
                .At(BurnoutAt + 0.1, () => MoveAll(slot => Spot(LanePosition(slot, InnerWait), 0.6f),
                    T + FireLineAt - 0.8, T + FireLineAt + 0.1, urgent: true), "TH 往偏北、DPS 往偏南的安全側，靠在中線旁等火直線")
                .At(HaloCastAt - LineCastDuration + (FireLineAt - HaloCastAt), () =>
                {
                    CastFrom(south, ActionId.光轮召唤_燃烧击火, LineCastDuration);
                }, "火直線讀條")
                .At(HaloCastAt, StartHalos, "光輪爆炸讀條")
                .At(FireLineAt, () => Run(Line("火直線", ActionId.光轮召唤_燃烧击火, south, 10)), "火直線結算")
                .At(FireLineAt + 0.1, () => MoveAll(slot => Spot(LanePosition(slot, KnockbackWait), 0.4f),
                    T + KnockbackAt - 0.4, T + KnockbackAt + 0.05, urgent: true), "穿進場中準備擊退")
                .At(KnockbackAt, ResolveKnockback, "向兩側擊退")
                .At(KnockbackAt + 0.05, () => MoveAll(slot => Spot(LanePosition(slot, StackDistance), 0.5f),
                    T + KnockbackAt + 2.6, T + StacksAt + 0.2, urgent: true), "擊退中持續往場中走，回到中線旁準備分攤")
                .At(HalosAt, ResolveHalos, "光輪爆炸")
                .At(FettersAt, ApplyFetters, "浮游拘束")
                // 以下三步的間隔與姿態編號沿用原作者罪壤斷的回放數值（蓄力姿態 28、衝鋒後 1.37 秒結算）。
                .At(FettersAt + 0.52, () =>
                {
                    foreach (var image in _images.Skip(3))
                        image.ActorControl(ActorControlCategory.SetModelState, 28);
                }, "連線分身蓄力姿態")
                .At(StacksAt - 1.37, () =>
                {
                    for (var i = 0; i < _tethered.Length; i++)
                    {
                        if (!IsAlive(_tethered[i]))
                            continue;
                        var image = _images[3 + i];
                        var player = Eden.Party[_tethered[i]];
                        image.ExecuteActionEffect(ActionId.光轮召唤_急冲刺, player, (float)image.Pos.HeadingTo(player.Pos), null, 1, 3.1f);
                    }
                }, "分身持劍衝向被連線的人")
                .At(StacksAt + 0.12, () =>
                {
                    foreach (var image in _images.Skip(3))
                        image.ActorControl(ActorControlCategory.SetModelState, 0);
                }, "連線分身恢復姿態")
                .At(StacksAt, ResolveStacks, "四人分攤結算")
                .At(StacksAt + 2, Complete, "光輪召喚結束");
        }

        private SimMechanic Line(string name, ActionId action, SimActor image, float width)
        {
            var heading = image.Heading;
            var line = Avoid(name, action, image.Pos, null, ActionArea.Rectangle(80, width), heading, MechanicFailureSeverity.Fatal);
            line.Visual = result => image.ExecuteActionEffect(action, image, heading, result.HitActors, 1, 0.6f);
            return line;
        }

        private bool Expands(int clockSpot) => (WestHalo[clockSpot] == _fireWest) == _fire;

        private void StartHalos()
        {
            for (var i = 0; i < 8; i++)
            {
                var action = Expands(i) ? ActionId.光轮召唤_光炎大 : ActionId.光轮召唤_光炎小;
                CastFrom(_halos[i], action, (float)(HalosAt - HaloCastAt));
            }
        }

        private void ResolveHalos()
        {
            var halos = new List<SimMechanic>();
            for (var i = 0; i < 8; i++)
            {
                var large = Expands(i);
                var action = large ? ActionId.光轮召唤_光炎大 : ActionId.光轮召唤_光炎小;
                var halo = _halos[i];
                var circle = Avoid(large ? "擴大的光輪" : "光輪", action, HaloPosition(i), null, ActionArea.Circle(large ? 10 : 5), 0,
                    MechanicFailureSeverity.Fatal);
                circle.Visual = result => halo.ExecuteActionEffect(action, halo, 0, result.HitActors, 1, 0.6f);
                halos.Add(circle);
            }
            Run(halos);
        }

        private void ResolveKnockback()
        {
            PointEffect(BlastburnHelper, ActionId.光轮召唤_火燃爆, Center, 0, Eden.Party);
            var east = Eden.Party.Where(actor => actor.Pos.X >= Center.X).ToArray();
            var west = Eden.Party.Where(actor => actor.Pos.X < Center.X).ToArray();
            if (east.Length != 0)
                SimKnockback.Resolve(Scheduler, east, KnockbackEffect.Directional((float)(Math.PI / 2), KnockbackDistance, 0.8f));
            if (west.Length != 0)
                SimKnockback.Resolve(Scheduler, west, KnockbackEffect.Directional((float)(-Math.PI / 2), KnockbackDistance, 0.8f));
        }

        private void ApplyFetters()
        {
            for (var i = 0; i < _tethered.Length; i++)
            {
                var image = _images[3 + i];
                image.CancelTether();
                // 被連線的人在這之前陣亡：連線消失，這一側不再有拘束與分攤。
                if (!IsAlive(_tethered[i]))
                {
                    _tethered[i] = -1;
                    continue;
                }

                var player = Eden.Party[_tethered[i]];
                image.ExecuteActionEffect(ActionId.浮游拘束, player, (float)image.Pos.HeadingTo(player.Pos), null, 1, 2.1f);
                Eden.EntityManager.SetMovementLockStatus(player, (ushort)StatusId.浮游拘束, FettersDuration, 0xC8, image);
                player.SuspendBehavior(FettersDuration);

                // 被浮空的人停在原地，同組的人改到他的位置集合分攤（使用者說明）。
                var anchor = player.Pos;
                var target = _tethered[i];
                for (var slot = 0; slot < 8; slot++)
                {
                    if (slot != target && _lanes[slot] == _lanes[target])
                        Move(slot, Spot(anchor, 0.8f), T + FettersAt + 1.5, T + StacksAt + 0.2, urgent: true);
                }
            }
        }

        private void ResolveStacks()
        {
            var stacks = new List<SimMechanic>();
            for (var i = 0; i < _tethered.Length; i++)
            {
                var target = _tethered[i];
                if (target < 0)
                    continue;
                var image = _images[3 + i];
                var lane = _lanes[target];
                var group = Enumerable.Range(0, 8).Where(slot => _lanes[slot] == lane).ToArray();
                var stack = Stack("連線四人分攤", target, 4, group, ActionId.光轮召唤_罪炎分摊);
                stack.MaxPlayers = 4;
                // 輔助施法者放不出命中特效，改由衝過來的分身本體施放。
                stack.Visual = result => image.ExecuteActionEffect(ActionId.光轮召唤_罪炎分摊, Eden.Party[target], null, result.HitActors, 8, 0.6f);
                stacks.Add(stack);
            }
            Run(stacks);
        }
    }
}
