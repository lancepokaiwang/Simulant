namespace Simulant.Content.U5a.Data
{
    /// <summary>
    /// 絕 亞歷山大殲滅戰 P3→P4（完美亞歷山大合體）的原生演出資料（繁中服分支新增，2026-12-31，使用者要求轉場和遊戲內建的一樣）。
    /// 單位為秒，零點＝P4 的零點（P4 音樂，TeaSchedule.P4）。
    /// 〔遊戲資料〕整段演出是五個角色各一個 1160 格（38.67 秒）的 ActionTimeline，同時播就是完整的合體：
    ///   完美亞歷山大 m0598 show/mon_sp001（鏡頭軌，最後 4 秒現身與展翼特效）、完成體 m0598 show/mon_sp002（第 906～1028 格，接合後的新面甲）、
    ///   至尊亞歷山大 m0597 show/mon_sp001（音效 UltAlex_Transform 三段、特效，第 906 格隱去）、
    ///   殘暴正義號 m0300 show/mon_sp006（第 135～250 格）、巡航驅逐者 m0360 show/mon_sp001（第 695～906 格）。
    /// 〔記錄檔〕伺服器事件的時間：使用者 2026-12-15 與 2026-12-24 兩次打到 P4，兩次相差不到 0.02 秒（實體移除除外：49.51、49.96）。
    /// 修改數值時請同步更新 Simulant.Tests 的 TeaTransitionDataTests。
    /// </summary>
    internal static class TeaTransitionData
    {
        /// <summary>
        /// 演出角色提早就位、隱藏待命，讓客戶端先載入模型〔自訂〕。
        /// </summary>
        internal const double ActorsStandByAt = 0.5;

        /// <summary>至尊亞歷山大（11422）在場中重新出現：放到場中 6.00、播 7747 6.09。〔記錄檔〕兩次相同。</summary>
        internal const double PrimeAppearsAt = 6.09;
        internal const uint PrimeAppearTimeline = 7747;

        /// <summary>
        /// 她現身前先在場地下方解除隱藏，開始動作後晚 0.1 秒才放到場中〔自訂〕。直接在場中解除的話，時機怎麼選都會出錯〔遊戲內實測 2026-12-31〕：
        /// 早 2 個影格解除，閃光前會先閃過整個模型（六場有三場）；晚 0.1 秒解除，動作裡的白色閃光不會播（四場有兩場）。
        /// </summary>
        internal const double PrimeUnveilAt = 5.5, PrimeRaiseDelay = 0.1;

        /// <summary>演出角色藏在場地下方的高度，同 TeaP4Data 停放完美亞歷山大的地方。</summary>
        internal const float BelowArena = -600;

        /// <summary>
        /// 至尊亞歷山大（m0597）生成時的模型部件：第 0 項（翅膀）改成 0。〔實戰影片〕P4 6～11 秒的她沒有翅膀；預設會有。
        /// 〔遊戲內實測 2026-12-31〕逐一試過部件、動畫、模型狀態與武器，只有這一項管翅膀。記錄檔沒有這個欄位，用生成參數設定是〔推論〕。
        /// </summary>
        internal const byte PrimeWithoutWings = 0x10;

        /// <summary>進入演出：副本指令 0x80000008，介面隱藏。〔記錄檔〕10.539、10.541。</summary>
        internal const double SceneEnterAt = 10.54;

        /// <summary>
        /// 五個角色放到場中、面朝南（0），同時播各自的動作。〔記錄檔〕放位置的封包 11.563、11.567。
        /// ACT 不記播放動作的封包，同一刻播是〔推論〕；依據：加上 38.67 秒的長度是 50.23 秒，
        /// 和實戰影片鏡頭回到玩家視角的時間（介面消失後 39.70 秒＝50.24 秒）相同，切入低角度的時間（介面消失後 1.07～1.10 秒）也相同。
        /// </summary>
        internal const double SceneStartAt = 11.56;

        /// <summary>
        /// 提早送出演出動作的秒數〔遊戲內實測〕：送出後約 0.2 秒才切鏡頭。「介面消失到切鏡頭」〔實戰影片〕是 1.07～1.10 秒
        /// （30 格影片，切換那一格新舊畫面混在一起）；提早 0.1 秒時模擬是 1.00～1.05 秒。
        /// </summary>
        internal const double SceneSendLead = 0.04;

        /// <summary>
        /// 完美亞歷山大在場地下方開始動作後，晚這麼多真實秒數才放到場中〔自訂〕。
        /// 動作開頭的透明要幾個影格才生效，太早放上來會看到她的羽翼；又要比切鏡頭（送出後約 0.2 秒）早，鏡頭是跟著她的位置。
        /// 其他四人不能跟著延後：晚 0.1 秒的話，角色的動作會比鏡頭慢，和實戰影片逐段比對就對不齊〔遊戲內實測〕。
        /// </summary>
        internal const double BossRaiseDelay = 0.08;

        /// <summary>完美亞歷山大在演出開始前先到場地下方解除隱藏的時間〔自訂〕：介面已經隱藏，又來得及淡入完。</summary>
        internal const double BossUnveilAt = 11.0;

        /// <summary>動作的長度。〔遊戲資料〕1160 格、每秒 30 格。</summary>
        internal const double SceneSeconds = 1160 / 30.0;

        /// <summary>ActionTimeline 編號〔遊戲資料〕：mon_sp/[SKL_ID]/show/ 底下的 mon_sp001、mon_sp002、mon_sp006。</summary>
        internal const uint PerfectTimeline = 4561, MergedTimeline = 4562, PrimeTimeline = 4561,
            BruteJusticeTimeline = 4566, CruiseChaserTimeline = 4561;

        /// <summary>除了完美亞歷山大，演出用的角色移除。〔記錄檔〕49.51、49.96；這時動作裡都已經看不見。</summary>
        internal const double ActorsGoneAt = 49.51;

        /// <summary>退出演出：副本指令 0x80000009，介面與鏡頭還給玩家。〔記錄檔〕50.672、50.686。</summary>
        internal const double SceneLeaveAt = 50.68;

        /// <summary>SetRenderVisibility 0 設的隱藏旗標（GameObject.RenderFlags）〔遊戲內實測，同絕 光暗未來殲滅戰 P4→P5〕。</summary>
        internal const ulong HiddenFlag = 0x10000;

        /// <summary>DisableDraw 設的隱藏旗標（同 TeaPreset 的 HiddenDrawFlag，日誌觀察）。</summary>
        internal const ulong DrawDisabledFlag = 0x800;

        /// <summary>
        /// 擊倒狀態（0x30F）的參數。〔記錄檔〕兩次都是 0xEC7（3783）；帶這個參數，角色才會躺在地上，只給 0 會站著。
        /// </summary>
        internal const ushort KnockdownParam = 0xEC7;

        /// <summary>
        /// 場外的齒輪與橫樑（場地效果槽位 4）還沒出現的狀態。〔記錄檔〕46.72 秒才播出現（2，1）；〔實戰影片〕在那之前背景只有星雲。
        /// 4 是原作者 Scene 裡 P1～P3 的值。槽位 3（P3 結尾北側的超大亞歷山大）在 P3 的 +215.18 也留在 4，P4 的 2.00 秒才換。
        /// </summary>
        internal const ushort ArenaBeforeScene = 4;

        /// <summary>完美亞歷山大在演出中面朝南（0），可以選中之後才轉向一仇。〔記錄檔〕53.07 秒的面向才是 3.13。</summary>
        internal const float SceneHeading = 0;
    }
}
