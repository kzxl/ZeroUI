using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using ZeroUI.WinForms.Charts.Model;

namespace ZeroUI.WinForms.Charts
{
    [ToolboxItem(false)]
    [Category("ZeroUI - Charts")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZMiniChart : ZChart
    {
        public double[] Values { get; set; } public string ChartType { get; set; } public bool HighlightMin { get; set; } public bool HighlightMax { get; set; }
    }

}

