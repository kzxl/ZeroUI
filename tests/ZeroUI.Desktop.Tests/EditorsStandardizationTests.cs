using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.WinForms.Theme;
using ZeroUI.Wpf.Theme;
using WfEditors = ZeroUI.WinForms.Editors;
using WpfEditors = ZeroUI.Wpf.Editors;

namespace ZeroUI.Desktop.Tests
{
    public class EditorsStandardizationTests
    {
        private sealed class LookupRow
        {
            public string Id { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
        }

        [Fact]
        public void WinForms_HardenedEditors_SupportThemeSyncAndDisposeCleanly()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var memo = new WfEditors.ZMemoExEdit { Placeholder = "Enter notes" };
                    memo.EditValue = "Line1\r\nLine2";
                    Assert.True(memo.IsModified);
                    memo.HasError = true;
                    memo.ErrorText = "Required";
                    memo.Reset();
                    Assert.False(memo.IsModified);
                    Assert.False(memo.HasError);

                    var mru = new WfEditors.ZMruEdit { MaxHistory = 3 };
                    mru.EditValue = "Alpha"; mru.RememberCurrent();
                    mru.EditValue = "Beta"; mru.RememberCurrent();
                    mru.EditValue = "Gamma"; mru.RememberCurrent();
                    mru.EditValue = "Delta"; mru.RememberCurrent();
                    Assert.Equal(3, mru.History.Count);
                    Assert.Equal("Delta", mru.History[0]);
                    mru.ClearHistory();
                    Assert.Empty(mru.History);

                    var popup = new WfEditors.ZPopupContainerEdit { Placeholder = "Pick..." };
                    popup.PopupControl = new Panel { Width = 220, Height = 160 };
                    popup.EditValue = "Chosen";
                    Assert.Equal("Chosen", popup.EditValue);
                    popup.Reset();
                    Assert.Null(popup.EditValue);

                    var imgCombo = new WfEditors.ZImageComboBoxEdit { Placeholder = "State" };
                    imgCombo.Items.Add(new WfEditors.ZImageComboBoxItem("OK", "Operational"));
                    imgCombo.Items.Add(new WfEditors.ZImageComboBoxItem("ERR", "Fault"));
                    imgCombo.RefreshItems();
                    imgCombo.EditValue = "ERR";
                    Assert.Equal(1, imgCombo.SelectedIndex);
                    imgCombo.Reset();
                    Assert.Equal(-1, imgCombo.SelectedIndex);

                    var checkedList = new WfEditors.ZCheckedListBox();
                    checkedList.Items.Add("A");
                    checkedList.Items.Add("B");
                    checkedList.CheckAll();
                    Assert.Equal(2, checkedList.CheckedItems.Count);
                    checkedList.UncheckAll();
                    Assert.Empty(checkedList.CheckedItems);

                    // Dispose all, then flip theme — no leaked callbacks should throw
                    memo.Dispose();
                    mru.Dispose();
                    popup.Dispose();
                    imgCombo.Dispose();
                    checkedList.Dispose();

                    var prev = ZeroTheme.CurrentMode;
                    try
                    {
                        ZeroTheme.CurrentMode = prev == ZeroThemeMode.Dark ? ZeroThemeMode.Light : ZeroThemeMode.Dark;
                    }
                    finally
                    {
                        ZeroTheme.CurrentMode = prev;
                    }
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms hardened editors test failed", error);
        }

        [Fact]
        public void Wpf_ComboBoxAndEightPortedEditors_WorkEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    // 1. Upgraded ZComboBox (IZeroEditor)
                    var combo = new WpfEditors.ZComboBox { Placeholder = "Choose..." };
                    Assert.IsAssignableFrom<IZeroEditor>(combo);
                    combo.Items.Add("One");
                    combo.Items.Add("Two");
                    combo.EditValue = "Two";
                    Assert.Equal("Two", combo.EditValue);
                    combo.Reset();
                    Assert.Equal(-1, combo.SelectedIndex);

                    // 2. ZCalcEdit
                    var calc = new WpfEditors.ZCalcEdit();
                    Assert.True(calc.EvaluateExpression("(10 + 5) * 2"));
                    Assert.Equal(30m, calc.Value);
                    calc.Reset();
                    Assert.Equal(0m, calc.Value);

                    // 3. ZCheckedListBox
                    var clb = new WpfEditors.ZCheckedListBox();
                    clb.Items.Add("Pump");
                    clb.Items.Add("Valve");
                    clb.CheckAll();
                    Assert.Equal(2, clb.CheckedItems.Count);
                    clb.UncheckAll();
                    Assert.Empty(clb.CheckedItems);

                    // 4. ZImageComboBoxEdit
                    var imgCb = new WpfEditors.ZImageComboBoxEdit { Placeholder = "Priority" };
                    imgCb.Items.Add(new WpfEditors.ZImageComboBoxItem(1, "Low", null, "●"));
                    imgCb.Items.Add(new WpfEditors.ZImageComboBoxItem(2, "High", null, "▲"));
                    imgCb.RefreshItems();
                    imgCb.EditValue = 2;
                    Assert.Equal(1, imgCb.SelectedIndex);
                    imgCb.Reset();
                    Assert.Equal(-1, imgCb.SelectedIndex);

                    // 5. ZMemoExEdit
                    var memo = new WpfEditors.ZMemoExEdit { Placeholder = "Notes..." };
                    memo.EditValue = "First\nSecond";
                    Assert.Equal("First\nSecond", memo.EditValue);
                    memo.Reset();
                    Assert.Equal(string.Empty, memo.EditValue);

                    // 6. ZMruEdit
                    var mru = new WpfEditors.ZMruEdit { MaxHistory = 2 };
                    mru.EditValue = "A"; mru.RememberCurrent();
                    mru.EditValue = "B"; mru.RememberCurrent();
                    mru.EditValue = "C"; mru.RememberCurrent();
                    Assert.Equal(2, mru.History.Count);
                    Assert.Equal("C", mru.History[0]);

                    // 7. ZPopupContainerEdit
                    var pce = new WpfEditors.ZPopupContainerEdit();
                    pce.PopupControl = new System.Windows.Controls.TextBlock { Text = "Custom" };
                    pce.EditValue = "Val1";
                    Assert.Equal("Val1", pce.EditValue);
                    pce.Reset();
                    Assert.Null(pce.EditValue);

                    // 8. ZGridLookupEdit (in ZeroUI.Wpf.Data/LookupEditors, namespace ZeroUI.Wpf.Editors)
                    var glu = new WpfEditors.ZGridLookupEdit();
                    Assert.Equal("ZeroUI.Wpf.Data", typeof(WpfEditors.ZGridLookupEdit).Assembly.GetName().Name);
                    glu.GridView.Columns.Add(new ZeroColumn("Id", "ID", 80));
                    glu.GridView.Columns.Add(new ZeroColumn("Name", "Name", 160));
                    glu.ItemsSource = new List<LookupRow> { new LookupRow { Id = "1", Name = "Boiler" } };
                    glu.EditValue = "1";
                    Assert.Equal("1", glu.EditValue);

                    // 9. ZTreeListLookUpEdit (in ZeroUI.Wpf.Data/LookupEditors, namespace ZeroUI.Wpf.Editors)
                    var tlu = new WpfEditors.ZTreeListLookUpEdit();
                    Assert.Equal("ZeroUI.Wpf.Data", typeof(WpfEditors.ZTreeListLookUpEdit).Assembly.GetName().Name);
                    tlu.EditValue = "Root";
                    Assert.Equal("Root", tlu.EditValue);
                    tlu.Reset();
                    Assert.Null(tlu.EditValue);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF editors standardization test failed", error);
        }
    }
}
