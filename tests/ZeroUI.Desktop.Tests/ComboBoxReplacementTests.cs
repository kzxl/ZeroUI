using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Data;
using ZeroUI.WinForms.DataGrid;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Reporting;

namespace ZeroUI.Desktop.Tests
{
    /// <summary>
    /// Guards the replacement of native ComboBox instances inside composite controls with <see cref="ZComboBox"/>.
    /// </summary>
    public class ComboBoxReplacementTests
    {
        private const int WM_KEYDOWN = 0x0100;

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool SetKeyboardState(byte[] state);

        private static void PressKey(Control target, Keys key)
        {
            // Posted keys are translated with the thread's key state: a modifier held by the person at the machine
            // would turn letters into control characters.
            SetKeyboardState(new byte[256]);
            PostMessage(target.Handle, WM_KEYDOWN, (IntPtr)(int)key, (IntPtr)1);
            Application.DoEvents();
        }

        private static IEnumerable<Control> Descendants(Control root) =>
            root.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));

        private static Form Host(Control control)
        {
            var form = new Form { ClientSize = new Size(900, 500), ShowInTaskbar = false };
            form.Controls.Add(control);
            form.Show();
            Application.DoEvents();
            return form;
        }

        private sealed class ChoiceTarget
        {
            public DayOfWeek Day { get; set; } = DayOfWeek.Tuesday;
        }

        [Fact]
        public void CompositeControls_DoNotUseNativeComboBox()
        {
            StaTestRunner.Run(() =>
            {
                var controls = new Control[] { new ZFilterControl(), new ZPdfViewer(), new ZCronEditor(), new ZImageComboBoxEdit(), new ZMruEdit() };
                foreach (var control in controls)
                {
                    using (control)
                    {
                        Assert.DoesNotContain(Descendants(control), c => c is ComboBox);
                    }
                }
            });
        }

        [Fact]
        public void ZComboBox_Keyboard_OpensNavigatesAndCommits()
        {
            StaTestRunner.Run(() =>
            {
                var combo = new ZComboBox { Bounds = new Rectangle(10, 10, 200, 32) };
                combo.SetItems(new[] { "A", "B", "C" });
                combo.SelectedIndex = 0;
                using var form = Host(combo);
                combo.Focus();

                PressKey(combo, Keys.Down);
                Assert.True(combo.IsDroppedDown);
                PressKey(combo, Keys.Down);
                PressKey(combo, Keys.Enter);
                Assert.False(combo.IsDroppedDown);
                Assert.Equal(1, combo.SelectedIndex);

                PressKey(combo, Keys.Down);
                PressKey(combo, Keys.Escape);
                Assert.False(combo.IsDroppedDown);
                Assert.Equal(1, combo.SelectedIndex);
            });
        }

        private static ZComboBox CreateZoomCombo()
        {
            var combo = new ZComboBox { Bounds = new Rectangle(10, 10, 200, 32) };
            combo.SetItems(new[] { "Fit Width", "Fit Page", "Actual Size", "Automatic" });
            return combo;
        }

        [Fact]
        public void ZComboBox_TypeAhead_SelectsWhileClosed()
        {
            StaTestRunner.Run(() =>
            {
                var combo = CreateZoomCombo();
                using var form = Host(combo);
                // A plain character must reach the combo instead of triggering a mnemonic on the form.
                int clicks = 0;
                var button = new Button { Text = "&Apply", Bounds = new Rectangle(10, 80, 80, 30) };
                button.Click += (s, e) => clicks++;
                form.Controls.Add(button);
                combo.Focus();

                PressKey(combo, Keys.A);
                Assert.Equal("Actual Size", combo.SelectedItem);
                PressKey(combo, Keys.A);
                Assert.Equal("Automatic", combo.SelectedItem);
                PressKey(combo, Keys.A);
                Assert.Equal("Actual Size", combo.SelectedItem);
                Assert.Equal(0, clicks);
                Assert.False(combo.IsDroppedDown);

                PressKey(combo, Keys.Escape); // starts a new prefix
                foreach (var key in new[] { Keys.F, Keys.I, Keys.T, Keys.Space, Keys.P }) PressKey(combo, key);
                Assert.Equal("Fit Page", combo.SelectedItem);
                Assert.False(combo.IsDroppedDown);

                PressKey(combo, Keys.Z);
                Assert.Equal("Fit Page", combo.SelectedItem);
            });
        }

        [Fact]
        public void ZComboBox_TypeAhead_HighlightsWhileOpenAndCommitsOnEnter()
        {
            StaTestRunner.Run(() =>
            {
                var combo = CreateZoomCombo();
                combo.SelectedIndex = 0;
                using var form = Host(combo);
                combo.Focus();
                int changes = 0;
                combo.SelectedIndexChanged += (s, e) => changes++;

                PressKey(combo, Keys.Down);
                foreach (var key in new[] { Keys.F, Keys.I, Keys.T, Keys.Space, Keys.P }) PressKey(combo, key);
                Assert.True(combo.IsDroppedDown);
                Assert.Equal(0, changes);

                PressKey(combo, Keys.Enter);
                Assert.False(combo.IsDroppedDown);
                Assert.Equal("Fit Page", combo.SelectedItem);
                Assert.Equal(1, changes);
            });
        }

        [Fact]
        public void ZComboBox_TypeAhead_IgnoredWhenReadOnly()
        {
            StaTestRunner.Run(() =>
            {
                var combo = CreateZoomCombo();
                combo.SelectedIndex = 0;
                combo.ReadOnly = true;
                using var form = Host(combo);
                combo.Focus();
                PressKey(combo, Keys.A);
                Assert.Equal(0, combo.SelectedIndex);
            });
        }

        private static bool IsHistoryOpen(ZMruEdit editor) =>
            ((ToolStripDropDown)typeof(ZMruEdit).GetField("_dropdown", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(editor)!).Visible;

        [Fact]
        public void ZFilterControl_OperatorChange_RebuildsAndDisposesOldRows()
        {
            StaTestRunner.Run(() =>
            {
                var filter = new ZFilterControl { Dock = DockStyle.Fill };
                using var form = Host(filter);
                var oldCombos = Descendants(filter).OfType<ZComboBox>().ToList();
                Assert.Equal(2, oldCombos.Count);

                int changes = 0;
                filter.FilterChanged += (s, e) => changes++;
                var op = oldCombos[1];
                op.SelectedIndex = op.Items.Select(i => i.ToString()).ToList()
                    .IndexOf(FilterComparisonOperator.Between.GetLocalizedName());
                Application.DoEvents();

                Assert.Equal(1, changes);
                Assert.All(oldCombos, c => Assert.True(c.IsDisposed));
                Assert.Equal(2, Descendants(filter).OfType<ZComboBox>().Count());
            });
        }

        [Fact]
        public void ZPropertyGrid_EnumProperty_UsesZComboBoxAndWritesBack()
        {
            StaTestRunner.Run(() =>
            {
                var target = new ChoiceTarget();
                var grid = new ZPropertyGrid { Dock = DockStyle.Fill, SelectedObject = target };
                using var form = Host(grid);
                grid.RebuildPropertyTree();
                Application.DoEvents();

                Assert.DoesNotContain(Descendants(grid), c => c is ComboBox);
                var combo = Descendants(grid).OfType<ZComboBox>().Single();
                Assert.Equal("Tuesday", combo.SelectedItem?.ToString());

                combo.SelectedIndex = combo.Items.Select(i => i.ToString()).ToList().IndexOf("Friday");
                Assert.Equal(DayOfWeek.Friday, target.Day);

                grid.RebuildPropertyTree();
                Application.DoEvents();
                Assert.True(combo.IsDisposed);
            });
        }

        [Fact]
        public void ZMruEdit_SelectingHistoryEntry_UpdatesValue()
        {
            StaTestRunner.Run(() =>
            {
                var mru = new ZMruEdit { Bounds = new Rectangle(10, 10, 220, 32) };
                using var form = Host(mru);
                foreach (var value in new[] { "Alpha", "Beta", "Gamma" })
                {
                    mru.EditValue = value;
                    mru.RememberCurrent();
                }

                var inner = mru.Controls.OfType<TextBox>().Single();
                inner.Focus();
                PressKey(inner, Keys.Down);
                Assert.True(IsHistoryOpen(mru));
                PressKey(inner, Keys.Down);
                PressKey(inner, Keys.Enter);

                Assert.False(IsHistoryOpen(mru));
                Assert.Equal("Beta", mru.EditValue);
                Assert.Equal("Beta", mru.History[0]);

                // Typing while the list is open goes to the text box.
                PressKey(inner, Keys.Down);
                Assert.True(IsHistoryOpen(mru));
                inner.SelectAll();
                PressKey(inner, Keys.X);
                Assert.False(IsHistoryOpen(mru));
                Assert.Equal("X", mru.EditValue?.ToString(), ignoreCase: true);
            });
        }

        [Fact]
        public void ZImageComboBoxEdit_RefreshItems_KeepsSelectionWithoutRaisingEvents()
        {
            StaTestRunner.Run(() =>
            {
                using var combo = new ZImageComboBoxEdit();
                combo.Items.Add(new ZImageComboBoxItem("OK", "Operational"));
                combo.Items.Add(new ZImageComboBoxItem("ERR", "Fault"));
                combo.EditValue = "ERR";

                int changes = 0;
                combo.EditValueChanged += (s, e) => changes++;
                combo.RefreshItems();
                Assert.Equal(0, changes);
                Assert.Equal("ERR", combo.EditValue);

                combo.EditValue = "OK";
                Assert.Equal(1, changes);
                Assert.Equal(0, combo.SelectedIndex);
            });
        }

        [Fact]
        public void ZPdfViewer_ZoomPresetSync_KeepsSelectionForCustomZoom()
        {
            StaTestRunner.Run(() =>
            {
                using var viewer = new ZPdfViewer();
                var combo = (ZComboBox)typeof(ZPdfViewer).GetField("_comboZoom", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(viewer)!;

                viewer.Zoom = 1.5;
                Assert.Equal("150%", combo.SelectedItem);
                viewer.Zoom = 1.37;
                Assert.Equal(1.37, viewer.Zoom, 3);
                Assert.Equal("150%", combo.SelectedItem);
            });
        }

        [Fact]
        public void DesignTimeForms_OpenAndUseZComboBox()
        {
            StaTestRunner.Run(() =>
            {
                using var gridForm = new ZeroUI.WinForms.Design.Forms.GridDesignerForm(new ZGrid());
                using var chartForm = new ZeroUI.WinForms.Design.Forms.ChartWizardForm(new ZeroUI.WinForms.Charts.ZChart());
                foreach (Form form in new Form[] { gridForm, chartForm })
                {
                    Assert.Contains(Descendants(form), c => c is ZComboBox);
                    Assert.DoesNotContain(Descendants(form), c => c is ComboBox);
                }
            });
        }

        [Fact]
        public void EmbeddedTextInputs_UseThemedBackgroundOnDarkSkin()
        {
            StaTestRunner.Run(() =>
            {
                var original = ZeroSkinManager.CurrentSkin;
                try
                {
                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.ObsidianDark);
                    using var form = Host(new ZCronEditor());
                    form.Controls.Add(new ZFilterControl());
                    form.Controls.Add(new ZPropertyGrid { SelectedObject = new ChoiceTarget() });
                    form.Controls.Add(new ZTextBox { Text = "Sample" });
                    Application.DoEvents();

                    var boxes = Descendants(form).OfType<TextBox>().ToList();
                    Assert.True(boxes.Count >= 9);
                    Assert.All(boxes, b => Assert.True(b.BackColor.GetBrightness() < 0.4f, $"{b.Parent?.GetType().Name}: {b.BackColor}"));
                    Assert.DoesNotContain(Descendants(form), c => c is CheckBox);
                }
                finally
                {
                    ZeroSkinManager.ApplySkin(original);
                }
            });
        }

        [Fact]
        public void ZFilterControl_EditingValue_UpdatesConditionAndTabsIntoText()
        {
            StaTestRunner.Run(() =>
            {
                var filter = new ZFilterControl { Dock = DockStyle.Fill };
                using var form = Host(filter);
                int changes = 0;
                filter.FilterChanged += (s, e) => changes++;

                var box = Descendants(filter).OfType<ZTextBox>().Single();
                box.Controls.OfType<TextBox>().Single().Text = "Closed";
                Assert.Equal(1, changes);
                Assert.Contains("Closed", filter.GetSqlWhere());

                var combo = Descendants(filter).OfType<ZComboBox>().Last();
                combo.Focus();
                form.SelectNextControl(combo, true, true, true, true);
                Assert.True(box.Controls.OfType<TextBox>().Single().Focused);
            });
        }

        [Fact]
        public void MenuComboBox_KeepsPublicComboBoxContract()
        {
            StaTestRunner.Run(() =>
            {
                object? selected = null;
                using var item = new MenuItemComboBox("Mode", new object[] { "One", "Two" }, 0, v => selected = v);
                item.SelectedIndex = 1;
                Assert.Equal("Two", selected);
                Assert.IsAssignableFrom<ComboBox>(item.TypedControl.InnerComboBox);
            });
        }
    }
}
