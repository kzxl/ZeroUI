using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Core;

namespace ZeroUI.Wpf.Data
{
    public class ZMasterDetail : Control
    {
        public System.Windows.Controls.Control MasterControl { get; set; } public System.Windows.Controls.Control DetailControl { get; set; } public System.Windows.Controls.Orientation Orientation { get; set; } public int SplitterPosition { get; set; } public event EventHandler MasterSelectionChanged; protected virtual void OnMasterSelectionChanged(EventArgs e) => MasterSelectionChanged?.Invoke(this, e);
    }

}
