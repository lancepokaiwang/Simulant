using Simulant.Game.FFCS.Client.LayoutEngine.Node;
using System;

namespace Simulant.Game.FFCS.Client.LayoutEngine.Group
{
    // Client::LayoutEngine::Group::SharedGroupLayoutInstance
    //   Client::LayoutEngine::ILayoutInstance
    //   Client::System::Resource::ResourceEventListener
    // https://github.com/aers/FFXIVClientStructs/blob/aad0de66f0a6b49f257d224499dd685ceba567da/FFXIVClientStructs/FFXIV/Client/LayoutEngine/Group/SharedGroupLayoutInstance.cs
    internal struct SharedGroupLayoutInstance : IMemoryObject
    {
        // 从 FFCS 的 FixedSizeArray16<byte> _timelineIndices 取长度，供项目的 MemoryArray 使用。
        internal const int TimelineSlotCount = 16;

        // 项目的远程内存视图。ILayoutInstance 是上游声明的首个基类。
        public IntPtr Ptr { get; set; }

        internal ILayoutInstance LayoutInstance => Ptr.As<ILayoutInstance>();
        internal ChildNodeContainer Instances => Ptr.As<ChildNodeContainer>(0x080);
        internal TimeLineContainer TimeLineContainer => Ptr.As<TimeLineContainer>(0x0D0);
        internal MemoryField<uint> PrefabFlags2 => Ptr.Field<uint>(0x12C);
        // 繁中服分支（2026-12-20）：繁中服 7.3x 在 +0x14C（StopTimeline 的「0F B6 94 08 disp32」與 PlayTimeline 的「0F B6 8C 08 disp32」，
        // 繁中服是 0x14C、國際服 7.58 是 0x154，兩個客戶端的執行檔對照過）。原本兩邊都讀 0x154，繁中服讀到的是後 8 格加上別的欄位，
        // 有時間軸的槽位、播放中的時間軸都讀錯（絕 亞歷山大殲滅戰時間牢獄的籠子因此誤判 019D 沒有播放）。
        internal MemoryArray<byte> TimelineIndices => Ptr.ArrayField<byte>(ClientLayout.V(0x154, 0x14C), TimelineSlotCount);

        // FFCS 未声明。国服/国际服 7.58。
        // PlayTimeline 及处理待播放时间轴的入口在查到时间轴后写入 +0x138 的低四位，并设置 PrefabFlags2 的 bit 0。
        // 构造函数清除此标记。FFCS 的 PlayingTimelineIndex（+0x16D）用于加载前排队。
        // 繁中服分支（2026-12-20）：繁中服 7.3x 的 PlayTimeline 不寫 +0x138（執行檔對照：國際服有「and [rbx+138h],0F0h；or [rbx+138h],edi」，
        // 繁中服沒有，只設 PrefabFlags2 的 bit 0），所以繁中服沒有「最近啟動」可讀，見 HasLastStartedTimeline。
        internal static bool HasLastStartedTimeline => !ClientLayout.IsLegacy73;
        internal const uint LastStartedTimelineFlag = 1;
        internal MemoryField<uint> LastStartedTimelineState => Ptr.Field<uint>(0x138);

        [SigPattern("E8 * * * * EB ?? 41 80 F9",
            "48 83 EC ? 4C 8B C1 83 FA ? 73 ? 8B C2 0F B6 94 08 ? ? ? ?")] // 备选为函数入口签名，繁中服 7.3 与国际服均唯一命中。
        internal static IntPtr StopTimelineFuncPtr { get; set; }

        [SigPattern("E8 * * * * 0F B6 B6")]
        internal static IntPtr PlayTimelineFuncPtr { get; set; }

        /// <summary> Stops this timeline's playback. </summary>
        /// <param name="index">Index into TimelineIndices.</param>
        internal bool StopTimeline(uint index) => StopTimelineFuncPtr.Call<bool>(Ptr, index);

        /// <summary> Start playing this timeline. </summary>
        /// <param name="index">Index into TimelineIndices.</param>
        /// <param name="a1"></param>
        internal bool PlayTimeline(uint index, uint a1) => PlayTimelineFuncPtr.Call<bool>(Ptr, index, a1);
    }
}
