using Simulant.Simulation;
using Simulant.Simulation.Runtime;
using Simulant.Simulation.Options;
using Simulant.Simulation.Timeline;
using System;

namespace Simulant.Content.U7a.Presets
{
    // 繁中服分支新增（2026-12-12，使用者要求「盡量都還原出來，錯了也無所謂」）：P1～P4 與轉場的臺詞。
    //
    // 臺詞本身在客戶端：副本控制器的臺詞 n 號＝InstanceContentTextData 第 41800＋n 列（繁中客戶端，共 62 句），
    // 文字與語音由遊戲播放（Scene.ShowDialogue）。原作者 P5 用的 34～50 號與這個對應吻合。
    // 說話者的名稱編號取自 BNpcName（繁中客戶端）。
    //
    // 時機：公開攻略只寫了 P4「來吧！聖龍！」（5 號）的時機，其餘每一句的時機與說話者都是〔推論〕：
    // 依臺詞內容推斷對應的機制或轉場，沒有紀錄或影片可以對照，可能說錯時機或說錯人。可以用選項關掉。
    internal abstract partial class U7aPreset
    {
        /// <summary>播放依內容推論時機的臺詞。由最上層的預設（各「完整」預設或全程）決定。</summary>
        [SimOption(IsOptional = true)]
        public bool InferredDialogue { get; set; } = true;

        protected bool InferredDialogueActive => (_root ?? this).InferredDialogue;

        protected static CheckBoxOption DialogueOption()
            => new CheckBoxOption(nameof(InferredDialogue), "播放推論時機的臺詞", true,
                "P1～P4 與轉場的臺詞（文字與語音取自遊戲）。公開資料沒有這些臺詞的時機，是依臺詞內容推論的，可能說錯時機或說錯人；取消勾選就不播放。");

        // 說話者（BNpcName，繁中客戶端）。
        internal const uint FatebreakerName = 9707;     // 絕命戰士
        internal const uint UsurperName = 12809;        // 濕婆・米特隆（冰巫女）
        internal const uint OracleName = 9832;          // 暗之巫女
        internal const uint MitronName = 9831;          // 無影米特隆
        internal const uint GaiaName = 9326;            // 蓋亞
        internal const uint RyneName = 9347;            // 琳
        internal const uint RyneImageName = 9829;       // 琳的幻影
        internal const uint GaiaImageName = 9830;       // 蓋亞的幻影
        internal const uint RyneAndGaiaName = 13699;    // 琳＆蓋亞
        internal const uint UsurperAndOracleName = 13700; // 濕婆・米特隆＆暗之巫女

        /// <summary>
        /// 只有語音、沒有文字的喊話（vo_line 的語音編號）。編號與內容：2026-12-12 從繁中客戶端取出 sound/voice/vo_line/*_ja.scd
        /// 做日語語音辨識（sherpa-onnx reazonspeech）得知；絕伊甸是 8205508～8205581。時機一樣是〔推論〕。
        /// </summary>
        protected void InferredVoice(SimTimeline timeline, double at, Func<SimActor> speaker, uint voice, string note)
        {
            if (!InferredDialogueActive)
                return;
            timeline.At(at, () =>
            {
                var actor = speaker();
                if (actor != null && actor.IsActive)
                    Voice(actor, voice);
            }, "語音（推論）：" + note);
        }

        /// <summary>在時間軸上排一句推論時機的臺詞；選項關掉時不排。when 不成立時不播放（例如首領已經倒下）。</summary>
        protected void InferredLine(SimTimeline timeline, double at, uint index, uint speaker, string note, Func<bool> when = null)
        {
            if (!InferredDialogueActive)
                return;
            timeline.At(at, () =>
            {
                if (when == null || when())
                    Scene.ShowDialogue(Self, index, speaker);
            }, "臺詞（推論）：" + note);
        }
    }
}
