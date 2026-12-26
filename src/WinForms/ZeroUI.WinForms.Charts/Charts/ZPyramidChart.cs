using System.ComponentModel;
using System.Drawing;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Icons;

namespace ZeroUI.WinForms.Charts
{
    /// <summary>
    /// Hierarchical tapered pyramid chart for organizational tiers, demographic bands,
    /// and bottom-up manufacturing yield aggregations.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Charts")]
    [DefaultProperty("Stages")]
    [DefaultEvent("SelectedStageChanged")]
    [Description("Hierarchical pyramid chart visualizing tiered structures and cumulative yield metrics")]
    [ToolboxBitmap(typeof(ZeroIcons), "PyramidChart.bmp")]
    public class ZPyramidChart : ZFunnelChart
    {
        public ZPyramidChart()
        {
            Mode = FunnelChartMode.Pyramid;
        }
    }

    #region Backward Compatibility Shims (5-Release Deprecation Policy)
    #endregion
}
