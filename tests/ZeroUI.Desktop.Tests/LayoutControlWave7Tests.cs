using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using WfLayout = ZeroUI.WinForms.Layout;
using WpfLayout = ZeroUI.Wpf.Layout;

namespace ZeroUI.Desktop.Tests
{
    public class LayoutControlWave7Tests
    {
        [Fact]
        public void WinForms_ZLayoutControl_TabbedGroups_Customization_JsonRoundTrip()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var layout = new WfLayout.ZLayoutControl { Size = new Size(700, 400) };
                    var g1 = layout.AddGroup("General", columnsCount: 2);
                    g1.IsTabbedGroup = true;
                    g1.TabKey = "main";
                    g1.ActiveTabIndex = 1;
                    var i1 = g1.AddItem("Code", new TextBox());
                    var i2 = g1.AddItem("Name", new TextBox(), isRequired: true);

                    var g2 = layout.AddGroup("Audit", columnsCount: 1);
                    g2.AddItem("Owner", new TextBox());

                    layout.CaptureDefaultLayoutSnapshot();
                    layout.IsCustomizationMode = true;
                    i2.Visible = false;
                    i1.ColumnSpan = 2;
                    g2.IsExpanded = false;
                    layout.ReorderGroup(1, 0);
                    Assert.Equal("Audit", layout.Groups[0].Title);

                    string json = layout.ExportLayoutJson();
                    Assert.Contains("\"isTabbed\":true", json);

                    // Reset & re-import
                    layout.ResetLayoutToDefaults();
                    Assert.Equal("General", layout.Groups[0].Title);
                    Assert.True(i2.Visible);
                    Assert.True(g2.IsExpanded);

                    layout.ImportLayoutJson(json);
                    Assert.Equal("Audit", layout.Groups[0].Title);
                    Assert.False(i2.Visible);
                    Assert.Equal(2, i1.ColumnSpan);
                    Assert.False(g2.IsExpanded);

                    Assert.True(layout.ReorderItem(g1, 0, 1));
                    Assert.Same(i2, g1.Items[0]);

                    using var bmp = new Bitmap(700, 400);
                    layout.DrawToBitmap(bmp, new Rectangle(0, 0, 700, 400));
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZLayoutControl Wave 7 test failed", error);
        }

        [Fact]
        public void Wpf_ZLayoutControl_Groups_Reorder_AndJsonRoundTrip()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var layout = new WpfLayout.ZLayoutControl();
                    var g1 = layout.AddGroup("General", columnsCount: 2);
                    g1.IsTabbedGroup = true;
                    var i1 = g1.AddItem("Code", new System.Windows.Controls.TextBox());
                    var i2 = g1.AddItem("Name", new System.Windows.Controls.TextBox(), isRequired: true);
                    var g2 = layout.AddGroup("Details", columnsCount: 1);
                    g2.AddItem("Notes", new System.Windows.Controls.TextBox());

                    layout.IsCustomizationMode = true;
                    i2.Visible = false;
                    g2.IsExpanded = false;
                    layout.ReorderGroup(1, 0);
                    string json = layout.ExportLayoutJson();

                    layout.ResetLayoutToDefaults();
                    Assert.Equal("General", layout.Groups[0].Title);
                    Assert.True(i2.Visible);

                    layout.ImportLayoutJson(json);
                    Assert.Equal("Details", layout.Groups[0].Title);
                    Assert.False(i2.Visible);
                    Assert.False(g2.IsExpanded);

                    Assert.True(layout.ReorderItem(g1, 0, 1));
                    Assert.Same(i2, g1.Items[0]);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZLayoutControl Wave 7 test failed", error);
        }
    }
}
