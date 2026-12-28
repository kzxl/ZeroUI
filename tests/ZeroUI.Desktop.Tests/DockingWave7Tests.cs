using System;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using WfDock = ZeroUI.WinForms.Docking;
using WpfDock = ZeroUI.Wpf.Docking;

namespace ZeroUI.Desktop.Tests
{
    public class DockingWave7Tests
    {
        [Fact]
        public void WinForms_ZDocumentHost_And_ZDockManager_WorkEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var host = new WfDock.ZDocumentHost();
                    var p1 = host.AddDocument("Orders", new Panel());
                    var p2 = host.AddDocument("Invoices", new Panel());
                    Assert.Equal(2, host.DocumentCount);

                    // Cancel close test
                    bool cancelNext = true;
                    host.DocumentClosing += (s, e) => { if (cancelNext) e.Cancel = true; };
                    Assert.False(host.CloseDocument(p1));
                    Assert.Equal(2, host.DocumentCount);

                    cancelNext = false;
                    host.DocumentMode = WfDock.DocumentWorkspaceMode.TileVertical;
                    string json = host.SaveDocumentLayoutJson();
                    Assert.Contains("TileVertical", json);
                    Assert.Equal(1, host.CloseOtherDocuments(p2));
                    Assert.Equal(1, host.DocumentCount);
                    Assert.Equal(1, host.CloseAllDocuments());
                    Assert.Equal(0, host.DocumentCount);

                    using var dm = new WfDock.ZDockManager();
                    dm.AddDocument("Home", new Panel());
                    Assert.True(dm.CloseDocument("Home"));
                    Assert.False(dm.CloseDocument("Missing"));
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms Docking Wave 7 test failed", error);
        }

        [Fact]
        public void Wpf_ZDocumentHost_And_ZDockManager_WorkEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var host = new WpfDock.ZDocumentHost();
                    var t1 = host.AddDocument("Dashboard", new System.Windows.Controls.Border());
                    var t2 = host.AddDocument("Alarms", new System.Windows.Controls.Border());
                    Assert.Equal(2, host.DocumentCount);

                    bool cancel = true;
                    host.DocumentClosing += (s, e) => { if (cancel) e.Cancel = true; };
                    Assert.False(host.CloseDocument(t1));
                    cancel = false;
                    host.DocumentMode = WpfDock.DocumentWorkspaceMode.TileHorizontal;
                    Assert.Contains("TileHorizontal", host.SaveDocumentLayoutJson());
                    Assert.Equal(1, host.CloseOtherDocuments(t2));
                    Assert.Equal(1, host.CloseAllDocuments());

                    var dm = new WpfDock.ZDockManager();
                    dm.AddDocument("Spec", new System.Windows.Controls.Border());
                    Assert.True(dm.CloseDocument("Spec"));
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF Docking Wave 7 test failed", error);
        }
    }
}
