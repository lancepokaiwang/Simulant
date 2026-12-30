using System.Numerics;

namespace Simulant.Content.M12S.Data
{
    /// <summary>
    /// 繁中服分支：門神倒下到本體開打的過場。單位是秒，零點是門神放出最後一招（46393）的那一刻，在〔實戰影片〕的 490.41 秒。
    /// 臺詞、心跳、鏡頭、換背景的時間都是拿客戶端的語音與音效檔和影片的聲音比對出來的，誤差約 0.05 秒。
    /// 沒有音效的動作用影片畫面和動作檔的格數對出來：心臟升起、長出肉塊、伸出手腳、變成人形，都符合「和鏡頭同一刻開始」。
    /// </summary>
    internal static class DoorTransition
    {
        /// <summary>解說員的臺詞（第 55 列）。</summary>
        internal static readonly (double At, uint Row)[] Dialogue = { (5.83, 16), (14.51, 17), (25.93, 18), (47.18, 19), (70.23, 20) };

        // ── 門神爆開 ──
        /// <summary>動作 hide/mon_sp001 在第 150 格爆炸、第 170 格完全看不見，全長 230 格〔遊戲資料〕。</summary>
        internal const double BossGone = 7.7;

        // ── 懸在空中的心臟（m0992，和蛇頭同一個模型）──
        /// <summary>心臟是這個模型的第 4 個部位，肉塊是第 3 個〔遊戲資料：動作檔的 C202 與骨架〕。</summary>
        internal const byte HeartParts = 0x8, FleshParts = 0xC;
        /// <summary>姿勢 6＝idle_sp_3：只有心臟懸在 4 公尺高，其餘部位都在地下 20 公尺〔遊戲資料〕。</summary>
        internal const byte HeartPose = 6;
        /// <summary>
        /// 心臟的模型就在門神的位置：從影片的平台邊緣與場邊預兆的圓弧反推鏡頭（誤差 0.3～0.5 像素），
        /// 心臟該在畫面 (751, 417)，實際是 (753, 415)〔實戰影片〕。
        /// </summary>
        internal static readonly Vector2 HeartSpot = DoorData.BossSpot;
        /// <summary>藏在爆炸的閃光後面出現〔實戰影片〕。</summary>
        internal const double HeartAppears = 5.2;
        /// <summary>心跳一次：mon_sp001，30 格，附光環與音效。間隔越來越短。</summary>
        internal const uint HeartbeatTimeline = 3201;
        internal static readonly double[] Heartbeats = { 19.83, 22.95, 26.15, 29.23, 31.31, 33.53, 34.63, 35.81, 36.93, 38.10 };

        // ── 吸到場中、倒地 ──
        /// <summary>場邊的環形預兆（46395，內徑 20、外徑 30），讀條 5 秒；判定時全員已經被吸走〔BossMod〕〔cactbot〕。</summary>
        internal const double RimCast = 33.9, RimCastSeconds = 5;
        internal const float RimInner = 20, RimOuter = 30;
        /// <summary>
        /// 吸引（48028）的時間由音效比對。紫色光圈的中心反推在 (100, 105)，全隊先跪倒，再被拖到那裡疊在一起；
        /// 拖行的速度量出來是每秒 19～20 公尺〔實戰影片〕。倒地的秒數〔cactbot〕。
        /// </summary>
        internal const double Pull = 35.8, Knockdown = 36.4, KnockdownSeconds = 42, PullMoves = 36.7;
        internal const float PullSpeed = 20;
        internal static readonly Vector2 PullSpot = new Vector2(100, 105);

        // ── 鏡頭帶著看的變身 ──
        /// <summary>
        /// 本體的 show/mon_sp001（4561，1140 格）自己帶鏡頭〔遊戲資料：動作檔的 C168〕，前 530 格看不見本體，拍的是另外兩個模型：
        /// 心臟被火龍纏繞、長成肉塊（m0992 的 hide/mon_sp004＝4576），肉塊再長出手腳（m0979 的 hide/mon_sp002＝4574）。三個同時開始。
        /// </summary>
        internal const double Birth = 40.16;
        /// <summary>本體開打時站的位置，面朝南〔FF Logs，三場都一樣〕。三個模型的動作檔對得上同一個原點，所以都放這裡〔推論〕。</summary>
        internal static readonly Vector2 BirthSpot = new Vector2(100, 92.5f);
        internal const uint LordTimeline = 4561, ShapeTimeline = 4574, FleshTimeline = 4576;
        internal const double LordSeconds = 38, ShapeSeconds = 640 / 30.0, FleshSeconds = 340 / 30.0;
        /// <summary>人形用到第 2 到第 4 個部位。</summary>
        internal const byte ShapeParts = 0xE;
        /// <summary>模型提早這麼多秒在場外載入，才接得上鏡頭〔自訂〕。</summary>
        internal const double PreloadLead = 1.5;

        /// <summary>地板換成圓形。鏡頭切走前影片裡還是門神的地板，所以排在切走之後〔推論〕。</summary>
        internal const double Floor = Birth + 0.6;
        /// <summary>紫色的雲捲過、背景換成燃燒的城市，本體的音樂同時開始。這之前從門神倒下起沒有音樂〔實戰影片：聲音〕。</summary>
        internal const double Backdrop = 67.2;

        // ── 回到場上 ──
        internal const double Targetable = 80.9;
        /// <summary>遊戲倒數 5 秒，歸零就是本體開打〔實戰影片〕。</summary>
        internal const int CountdownSeconds = 5;
        internal const double Start = 83.4;

        /// <summary>不播過場時，讓爆開的動作和第一句臺詞播完就結束〔自訂〕。</summary>
        internal const double ShortSeconds = 9;
    }
}
