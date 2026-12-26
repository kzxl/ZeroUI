using System;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.Charts
{
    /// <summary>
    /// Hierarchical tapered pyramid chart for organizational tiers, demographic bands,
    /// and bottom-up manufacturing yield aggregations in WPF.
    /// </summary>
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
