using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using WfRibbon = ZeroUI.WinForms.Ribbon;
using WpfRibbon = ZeroUI.Wpf.Ribbon;

namespace ZeroUI.Desktop.Tests
{
    public class RibbonWave7Tests
    {
        [Fact]
        public void WinForms_ZRibbon_QAT_Backstage_Merge_AndStatusBar_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var host = new Form { Size = new Size(900, 500) };
                    using var ribbon = new WfRibbon.ZRibbon
                    {
                        ShowApplicationButton = true,
                        ApplicationButtonText = "File",
                        ShowQuickAccessToolbar = true
                    };
                    var home = ribbon.AddPage("Home");
                    home.AddGroup("Edit").Items.Add(new WfRibbon.RibbonItem("Save"));
                    ribbon.AddQuickAccessItem(new WfRibbon.RibbonItem("Undo"));
                    Assert.Single(ribbon.QuickAccessItems);

                    using var bsContent = new Panel();
                    ribbon.BackstageContent = bsContent;
                    host.Controls.Add(ribbon);

                    bool opened = false, closed = false;
                    ribbon.BackstageOpened += (s, e) => opened = true;
                    ribbon.BackstageClosed += (s, e) => closed = true;
                    ribbon.OpenBackstage();
                    Assert.True(opened);
                    Assert.True(ribbon.IsBackstageOpen);
                    ribbon.CloseBackstage();
                    Assert.True(closed);
                    Assert.False(ribbon.IsBackstageOpen);

                    using var childRibbon = new WfRibbon.ZRibbon();
                    childRibbon.AddPage("Orders");
                    ribbon.MergeRibbon(childRibbon);
                    Assert.True(ribbon.IsMerged);
                    Assert.Equal(2, ribbon.Pages.Count);
                    ribbon.UnmergeRibbon();
                    Assert.False(ribbon.IsMerged);
                    Assert.Single(ribbon.Pages);

                    ribbon.IsMinimized = true;
                    Assert.True(ribbon.IsMinimized);
                    ribbon.IsMinimized = false;

                    ribbon.Size = new Size(800, 140);
                    using var statusBar = new WfRibbon.ZRibbonStatusBar { Size = new Size(800, 26) };
                    statusBar.SetStatusText("Ready");
                    statusBar.RightItems.Add(new WfRibbon.RibbonStatusItem { Text = "Online", BadgeText = "3" });
                    using var bmp = new Bitmap(800, 140);
                    ribbon.DrawToBitmap(bmp, new Rectangle(0, 0, 800, 140));
                    using var sbBmp = new Bitmap(800, 26);
                    statusBar.DrawToBitmap(sbBmp, new Rectangle(0, 0, 800, 26));
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZRibbon Wave 7 test failed", error);
        }

        [Fact]
        public void Wpf_ZRibbon_QAT_Backstage_Merge_AndStatusBar_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var ribbon = new WpfRibbon.ZRibbon
                    {
                        ShowApplicationButton = true,
                        ShowQuickAccessToolbar = true,
                        UserInfo = "Operator A"
                    };
                    var home = ribbon.AddPage("Home");
                    home.AddGroup("General").AddItem(new WpfRibbon.RibbonItem("Save"));
                    ribbon.AddQuickAccessItem(new WpfRibbon.RibbonItem("Redo"));
                    Assert.NotNull(ribbon.FindItem("Save"));

                    bool opened = false, closed = false;
                    ribbon.BackstageOpened += (s, e) => opened = true;
                    ribbon.BackstageClosed += (s, e) => closed = true;
                    ribbon.OpenBackstage();
                    Assert.True(opened);
                    ribbon.CloseBackstage();
                    Assert.True(closed);

                    var child = new WpfRibbon.ZRibbon();
                    child.AddPage("Inventory");
                    ribbon.MergeRibbon(child);
                    Assert.True(ribbon.IsMerged);
                    Assert.Equal(2, ribbon.Pages.Count);
                    ribbon.UnmergeRibbon();
                    Assert.False(ribbon.IsMerged);
                    Assert.Single(ribbon.Pages);

                    var statusBar = new WpfRibbon.ZRibbonStatusBar();
                    statusBar.SetStatusText("Connected");
                    statusBar.RightItems.Add(new WpfRibbon.RibbonStatusItem { Text = "Shift 1" });
                    statusBar.RebuildItems();
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZRibbon Wave 7 test failed", error);
        }
    }
}
