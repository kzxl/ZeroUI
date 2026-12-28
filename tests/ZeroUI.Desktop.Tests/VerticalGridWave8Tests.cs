using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Xunit;
using ZeroUI.Core.Data;
using WfData = ZeroUI.WinForms.Data;
using WpfData = ZeroUI.Wpf.Data;

namespace ZeroUI.Desktop.Tests
{
    public class VerticalGridWave8Tests
    {
        private sealed class MachineSpec
        {
            public string Code { get; set; } = string.Empty;
            public int PowerKw { get; set; }
        }

        [Fact]
        public void WinForms_And_Wpf_ZVGrid_AutoRows_Category_InlineEdit_AndRender_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var wfModel = new MachineSpec { Code = "M-01", PowerKw = 15 };
                    using var wf = new WfData.ZVGrid { Size = new System.Drawing.Size(500, 260) };
                    wf.SelectedObject = wfModel;
                    Assert.Equal(1, wf.RecordCount);
                    Assert.Equal(2, wf.Rows.Count);
                    Assert.True(wf.StartEdit(1, 0));
                    var wfEditor = (System.Windows.Forms.TextBox)typeof(WfData.ZVGrid)
                        .GetField("_editor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(wf)!;
                    wfEditor.Text = "22";
                    wf.CommitEdit();
                    Assert.Equal(22, wfModel.PowerKw);

                    var cat = new VGridRowDefinition("Specs", "Specs", isCategory: true);
                    cat.Children.Add(new VGridRowDefinition("Code", "Code"));
                    wf.Rows.Clear();
                    wf.Rows.Add(cat);
                    wf.RebuildVisibleLayout();
                    using (var bmp = new Bitmap(500, 260))
                        wf.DrawToBitmap(bmp, new Rectangle(0, 0, 500, 260));

                    var wpfRecords = new List<MachineSpec>
                    {
                        new MachineSpec { Code = "M-01", PowerKw = 15 },
                        new MachineSpec { Code = "M-02", PowerKw = 30 }
                    };
                    var wpf = new WpfData.ZVGrid();
                    wpf.ItemsSource = wpfRecords;
                    Assert.Equal(2, wpf.RecordCount);
                    Assert.True(wpf.StartEdit(0, 1));
                    var wpfEditor = (System.Windows.Controls.TextBox)typeof(WpfData.ZVGrid)
                        .GetField("_editor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(wpf)!;
                    wpfEditor.Text = "M-02-X";
                    wpf.CommitEdit();
                    Assert.Equal("M-02-X", wpfRecords[1].Code);

                    wpf.Measure(new System.Windows.Size(500, 260));
                    wpf.Arrange(new Rect(0, 0, 500, 260));
                    var dv = new DrawingVisual();
                    using (var dc = dv.RenderOpen())
                    {
                        typeof(WpfData.ZVGrid).GetMethod("OnRender", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                            .Invoke(wpf, new object[] { dc });
                    }
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("ZVGrid Wave 8 test failed", error);
        }
    }
}
