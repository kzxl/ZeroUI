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
    public class ZChoroplethMap : ZChart
    {
        public object Regions { get; set; } public object ColorScale { get; set; } public bool ShowLegend { get; set; }
    }

}

