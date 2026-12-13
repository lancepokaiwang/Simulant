using System;
using System.Windows.Forms;

namespace Simulant.UI
{
    // 繁中服分支新增（2026-12-13，使用者要求）：執行日誌摺起來時，上下分隔容器 workspace 的下半部縮成日誌標題列的高度，
    // 分隔線固定、視窗縮放時下半部高度不變；展開時回到摺起來之前的分隔比例（與 FixedPanel.None 時 SplitContainer 本身的縮放方式一致）。
    // 每次載入外掛都是摺起來的，不存設定。不改 Designer 檔（同 SimulantUI.Compact.cs）。
    // 設計見 docs/superpowers/specs/2026-12-13-log-collapse-design.md。
    public partial class SimulantUI
    {
        /// <summary>SimulantUI.Designer.cs 裡 workspace 的 Panel2MinSize，展開時還原。</summary>
        private const int ExpandedLogMinSize = 150;

        /// <summary>上半部占 workspace 高度的比例。第一次展開用 Designer 的分隔位置 316／高度 656。</summary>
        private double _logSplitRatio = 316.0 / 656;
        private bool _logCollapsedApplied;

        private void ApplyLogCollapse()
        {
            // 建構時 workspace 還沒排版（實測高度只有 10、分隔位置仍是 316），不能從這時的位置記比例；
            // 當成「已經摺起來」，第一次展開就用 Designer 的比例。
            _logCollapsedApplied = logView.Collapsed;
            logView.CollapsedChanged += ApplyLogSplit;
            // 排版完成或視窗縮放後，依實際高度重新放好摺起來的標題列。
            workspace.SizeChanged += (sender, e) =>
            {
                if (logView.Collapsed)
                    ApplyLogSplit();
            };
            ApplyLogSplit();
        }

        private void ApplyLogSplit()
        {
            var height = workspace.Height;
            if (logView.Collapsed)
            {
                // 標題列高度改變時也會再進來；只有從展開變成摺起來的那一次記下比例。
                // 視窗矮到放不下兩邊的最小高度時，SplitContainer 的分隔位置會超出高度（實測），這時不記。
                if (!_logCollapsedApplied && workspace.SplitterDistance + workspace.SplitterWidth < height)
                    _logSplitRatio = (double)workspace.SplitterDistance / height;

                var collapsedHeight = logView.CollapsedHeight;
                workspace.IsSplitterFixed = true;
                workspace.FixedPanel = FixedPanel.Panel2;
                workspace.Panel2MinSize = collapsedHeight;
                SetLogSplitterDistance(height - workspace.SplitterWidth - collapsedHeight);
                _logCollapsedApplied = true;
                return;
            }

            workspace.IsSplitterFixed = false;
            workspace.FixedPanel = FixedPanel.None;
            var distance = (int)Math.Round(height * _logSplitRatio);
            var maxWithFullMinimum = height - workspace.SplitterWidth - ExpandedLogMinSize;
            if (maxWithFullMinimum >= workspace.Panel1MinSize)
            {
                SetLogSplitterDistance(Math.Min(distance, maxWithFullMinimum));
                workspace.Panel2MinSize = ExpandedLogMinSize;
            }
            else
            {
                // 視窗太矮放不下 150 的日誌區：保留摺起來時的最小值，避免 SplitContainer 丟例外。
                SetLogSplitterDistance(distance);
            }

            _logCollapsedApplied = false;
        }

        /// <summary>把分隔位置夾在 SplitContainer 允許的範圍內再設定；範圍不存在就不動。</summary>
        private void SetLogSplitterDistance(int distance)
        {
            var max = workspace.Height - workspace.SplitterWidth - workspace.Panel2MinSize;
            if (max < workspace.Panel1MinSize)
                return;

            distance = Math.Max(workspace.Panel1MinSize, Math.Min(max, distance));
            if (workspace.SplitterDistance != distance)
                workspace.SplitterDistance = distance;
        }
    }
}
