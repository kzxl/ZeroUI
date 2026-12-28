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
    public class ZStackedAreaChart : ZChart
    {
        public object Series { get; set; } public bool Stacked { get; set; } public bool ShowLegend { get; set; }
    }

}

