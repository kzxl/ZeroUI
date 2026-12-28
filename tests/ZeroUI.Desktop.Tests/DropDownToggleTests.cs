using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Xunit;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Editors;

namespace ZeroUI.Desktop.Tests
{
    /// <summary>
    /// Clicks travel through the real message queue so the framework's click-outside dismissal
    /// (which closes the popup before the owner receives the click) is exercised.
    /// </summary>
    public class DropDownToggleTests
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private const int WM_LBUTTONUP = 0x0202;

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private static void Click(Control target, Point pt)
        {
            IntPtr lParam = (IntPtr)((pt.Y << 16) | (pt.X & 0xFFFF));
            PostMessage(target.Handle, WM_LBUTTONDOWN, (IntPtr)1, lParam);
            Application.DoEvents();
            PostMessage(target.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
            Application.DoEvents();
        }

        private static Control CreateEditor(string name)
        {
            var items = new[] { "One", "Two", "Three" };
            switch (name)
            {
                case nameof(ZComboBox):
                    var combo = new ZComboBox();
                    combo.SetItems(items);
                    return combo;
                case nameof(ZGridLookupEdit): return new ZGridLookupEdit();
                case nameof(ZSearchLookUpEdit): return new ZSearchLookUpEdit();
                case nameof(ZTreeListLookUpEdit): return new ZTreeListLookUpEdit();
                case nameof(ZCheckedComboBox): return new ZCheckedComboBox();
                case nameof(ZColorPicker): return new ZColorPicker();
                case nameof(ZDateEdit): return new ZDateEdit();
                case nameof(ZDateRangePicker): return new ZDateRangePicker();
                case nameof(ZTimeEdit): return new ZTimeEdit();
                case nameof(ZCalcEdit): return new ZCalcEdit();
                case nameof(ZMultiSelect): return new ZMultiSelect { ItemsSource = items };
                case nameof(ZMruEdit):
                    var mru = new ZMruEdit { EditValue = "Recent" };
                    mru.RememberCurrent();
                    return mru;
                default: throw new ArgumentOutOfRangeException(nameof(name));
            }
        }

        [Theory]
        [InlineData(nameof(ZComboBox))]
        [InlineData(nameof(ZGridLookupEdit))]
        [InlineData(nameof(ZSearchLookUpEdit))]
        [InlineData(nameof(ZTreeListLookUpEdit))]
        [InlineData(nameof(ZCheckedComboBox))]
        [InlineData(nameof(ZColorPicker))]
        [InlineData(nameof(ZDateEdit))]
        [InlineData(nameof(ZDateRangePicker))]
        [InlineData(nameof(ZTimeEdit))]
        [InlineData(nameof(ZCalcEdit))]
        [InlineData(nameof(ZMultiSelect))]
        [InlineData(nameof(ZMruEdit))]
        public void ClickingOwnerAgain_ClosesDropDown_AndThirdClickReopens(string editorName)
        {
            StaTestRunner.Run(() =>
            {
                using var form = new Form { Width = 700, Height = 500, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(40, 40) };
                using var editor = CreateEditor(editorName);
                editor.Bounds = new Rectangle(20, 20, 260, 34);
                form.Controls.Add(editor);
                form.Show();
                Application.DoEvents();

                var arrow = new Point(editor.Width - 14, editor.Height / 2);

                Click(editor, arrow);
                Assert.True(IsOpen(editor), $"{editorName}: first click should open the popup");

                Click(editor, arrow);
                Assert.False(IsOpen(editor), $"{editorName}: second click should close the popup");

                Click(editor, arrow);
                Assert.True(IsOpen(editor), $"{editorName}: third click should reopen the popup");

                form.Close();
            });
        }

        [Fact]
        public void PressingOwner_WhenPopupClosesOnFocusChange_DoesNotReopen()
        {
            StaTestRunner.Run(() =>
            {
                using var form = new Form { Width = 700, Height = 500, ShowInTaskbar = false };
                using var editor = new ZGridLookupEdit { Bounds = new Rectangle(20, 20, 260, 34) };
                form.Controls.Add(editor);
                form.Show();
                Application.DoEvents();

                Click(editor, new Point(40, 17));
                Assert.True(IsOpen(editor));

                // A focused popup closes on window activation, after the press was generated but before it is dispatched.
                PostMessage(editor.Handle, WM_LBUTTONDOWN, (IntPtr)1, (IntPtr)((17 << 16) | 40));
                GetDropDown(editor)!.Close(ToolStripDropDownCloseReason.AppFocusChange);
                Application.DoEvents();
                Assert.False(IsOpen(editor));

                PostMessage(editor.Handle, WM_LBUTTONUP, IntPtr.Zero, (IntPtr)((17 << 16) | 40));
                Application.DoEvents();
                Click(editor, new Point(40, 17));
                Assert.True(IsOpen(editor));
                form.Close();
            });
        }

        [Fact]
        public void DismissingElsewhere_ThenClickingOwner_OpensOnFirstClick()
        {
            StaTestRunner.Run(() =>
            {
                using var form = new Form { Width = 700, Height = 500, ShowInTaskbar = false };
                using var editor = new ZGridLookupEdit { Bounds = new Rectangle(20, 20, 260, 34) };
                using var other = new Panel { Bounds = new Rectangle(560, 20, 80, 34) };
                form.Controls.Add(editor);
                form.Controls.Add(other);
                form.Show();
                Application.DoEvents();

                Click(editor, new Point(40, 17));
                Assert.True(IsOpen(editor));

                Click(other, new Point(10, 10));
                Assert.False(IsOpen(editor));

                Click(editor, new Point(40, 17));
                Assert.True(IsOpen(editor));
                form.Close();
            });
        }

        [Fact]
        public void ClickingEmbeddedButtonAgain_ClosesPopupContainer()
        {
            StaTestRunner.Run(() =>
            {
                using var form = new Form { Width = 700, Height = 500, ShowInTaskbar = false };
                using var editor = new ZPopupContainerEdit { Bounds = new Rectangle(20, 20, 260, 34), PopupControl = new Panel { Size = new Size(200, 120) } };
                form.Controls.Add(editor);
                form.Show();
                Application.DoEvents();

                // Button raises Click on release only when its window is topmost under the point,
                // so Click is raised explicitly to keep the test independent of other windows.
                var button = editor.Controls.OfType<Button>().Single();
                IntPtr lParam = (IntPtr)((10 << 16) | 10);

                button.PerformClick();
                Assert.True(editor.IsDroppedDown);

                PostMessage(button.Handle, WM_LBUTTONDOWN, (IntPtr)1, lParam);
                Application.DoEvents();
                button.PerformClick();
                Assert.False(editor.IsDroppedDown);

                PostMessage(button.Handle, WM_LBUTTONUP, IntPtr.Zero, lParam);
                Application.DoEvents();
                Assert.False(editor.IsDroppedDown);

                button.PerformClick();
                Assert.True(editor.IsDroppedDown);
                form.Close();
            });
        }

        private static bool IsOpen(Control editor) => GetDropDown(editor)?.Visible ?? false;

        private static ToolStripDropDown? GetDropDown(Control editor)
        {
            for (var t = editor.GetType(); t != null && t != typeof(Control); t = t.BaseType)
            {
                foreach (var f in t.GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (typeof(ToolStripDropDown).IsAssignableFrom(f.FieldType) && f.GetValue(editor) is ToolStripDropDown dd)
                        return dd;
                }
            }
            return null;
        }
    }
}
