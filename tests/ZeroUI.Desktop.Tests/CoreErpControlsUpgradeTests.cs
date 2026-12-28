using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Workflow;
using ZeroUI.WinForms.Theme;
using WfCommon = ZeroUI.WinForms.Overlays;
using WfData = ZeroUI.WinForms.Data;
using WfDocs = ZeroUI.WinForms.Documents;
using WfEditors = ZeroUI.WinForms.Editors;
using WpfCommon = ZeroUI.Wpf.Overlays;
using WpfData = ZeroUI.Wpf.Data;
using WpfDocs = ZeroUI.Wpf.Documents;

namespace ZeroUI.Desktop.Tests
{
    public class CoreErpControlsUpgradeTests
    {
        private sealed class CardItem
        {
            public string Title { get; set; } = string.Empty;
            public string Subtitle { get; set; } = string.Empty;
        }

        [Fact]
        public void WinForms_FiveUpgradedErpControls_WorkAndDisposeCleanly()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    // 1. ZPopover
                    using var pop = new WfCommon.ZPopover { Title = "Details", Placement = WfCommon.PopoverPlacement.Top };
                    pop.SetTextContent("Sensor nominal");
                    Assert.False(pop.IsOpen);
                    pop.HidePopover();

                    // 2. ZCardView
                    using var cards = new WfData.ZCardView { TitleMember = "Title", SubtitleMember = "Subtitle", ColumnCount = 2 };
                    cards.ItemsSource = new List<CardItem>
                    {
                        new CardItem { Title = "Pump A", Subtitle = "Running" },
                        new CardItem { Title = "Valve B", Subtitle = "Closed" }
                    };
                    Assert.Equal(2, cards.VisibleCardCount);
                    cards.SearchText = "Pump";
                    Assert.Equal(1, cards.VisibleCardCount);
                    cards.SelectedIndex = 0;
                    Assert.NotNull(cards.SelectedItem);
                    using (var bmp = new Bitmap(400, 300))
                        cards.DrawToBitmap(bmp, new Rectangle(0, 0, 400, 300));

                    // 3. ZMasterDetail
                    using var md = new WfData.ZMasterDetail { Size = new Size(700, 400), SplitterPosition = 250 };
                    using var master = new Panel();
                    using var detail = new Panel();
                    md.MasterControl = master;
                    md.DetailControl = detail;
                    Assert.Equal(250, master.Width);
                    Assert.True(detail.Width > 0);
                    bool changed = false;
                    md.MasterSelectionChanged += (s, e) => changed = true;
                    md.RaiseMasterSelectionChanged();
                    Assert.True(changed);

                    // 4. ZRichTextViewer
                    using var rtv = new WfDocs.ZRichTextViewer { ZoomLevel = 1.25, ShowToolbar = true };
                    rtv.HtmlContent = "<h1>Report</h1><p>Status: <b>OK</b></p>";
                    Assert.Contains("Report", rtv.PlainText);
                    Assert.Contains("OK", rtv.PlainText);
                    Assert.Equal(1.25, rtv.ZoomLevel);

                    // 5. ZFacetedFilterBar
                    using var ffb = new WfEditors.ZFacetedFilterBar();
                    ffb.Facets.Add(new Facet { Key = "open", Label = "Open", Count = 12 });
                    ffb.Facets.Add(new Facet { Key = "closed", Label = "Closed", Count = 5 });
                    bool filterFired = false;
                    ffb.FilterChanged += (s, e) => filterFired = true;
                    ffb.ToggleFacet("open");
                    Assert.True(filterFired);
                    Assert.Contains("open", ffb.SelectedKeys);
                    using (var bmp = new Bitmap(500, 44))
                        ffb.DrawToBitmap(bmp, new Rectangle(0, 0, 500, 44));
                    ffb.ClearAll();
                    Assert.Empty(ffb.SelectedKeys);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ERP controls upgrade test failed", error);
        }

        [Fact]
        public void Wpf_FourUpgradedErpControls_WorkEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    // 1. ZPopover
                    var pop = new WpfCommon.ZPopover { Title = "Info", Placement = WpfCommon.PopoverPlacement.Bottom, PopoverContent = "Hello" };
                    Assert.False(pop.IsOpen);
                    pop.HidePopover();

                    // 2. ZCardView
                    var cards = new WpfData.ZCardView { TitleMember = "Title", SubtitleMember = "Subtitle", ColumnCount = 2 };
                    cards.ItemsSource = new List<CardItem>
                    {
                        new CardItem { Title = "Motor 1", Subtitle = "Active" },
                        new CardItem { Title = "Pump 2", Subtitle = "Standby" }
                    };
                    Assert.Equal(2, cards.VisibleCardCount);
                    cards.SearchText = "Motor";
                    Assert.Equal(1, cards.VisibleCardCount);
                    cards.SelectedIndex = 0;
                    Assert.NotNull(cards.SelectedItem);

                    // 3. ZMasterDetail
                    var md = new WpfData.ZMasterDetail { SplitterPosition = 220 };
                    md.MasterControl = new System.Windows.Controls.ContentControl();
                    md.DetailControl = new System.Windows.Controls.ContentControl();
                    bool selChanged = false;
                    md.MasterSelectionChanged += (s, e) => selChanged = true;
                    md.RaiseMasterSelectionChanged();
                    Assert.True(selChanged);

                    // 4. ZRichTextViewer
                    var rtv = new WpfDocs.ZRichTextViewer { ZoomLevel = 1.5 };
                    rtv.HtmlContent = "<h2>Summary</h2><p>Value: <b>42</b></p>";
                    Assert.Contains("Summary", rtv.PlainText);
                    Assert.Contains("42", rtv.PlainText);
                    Assert.Equal(1.5, rtv.ZoomLevel);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ERP controls upgrade test failed", error);
        }
    }
}
