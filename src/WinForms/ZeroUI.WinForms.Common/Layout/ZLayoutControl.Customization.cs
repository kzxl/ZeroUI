using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Layout
{
    public partial class ZLayoutControl
    {
        private bool _isCustomizationMode;
        private string? _defaultSnapshotJson;

        public event EventHandler? CustomizationChanged;

        [Category("ZeroUI - Layout")]
        [DefaultValue(false)]
        [Description("Enables runtime customization state for reordering groups/items and toggling visibility.")]
        public bool IsCustomizationMode
        {
            get => _isCustomizationMode;
            set
            {
                if (_isCustomizationMode != value)
                {
                    _isCustomizationMode = value;
                    if (value && string.IsNullOrEmpty(_defaultSnapshotJson))
                    {
                        _defaultSnapshotJson = ExportLayoutJson();
                    }
                    CustomizationChanged?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        public void CaptureDefaultLayoutSnapshot()
        {
            _defaultSnapshotJson = ExportLayoutJson();
        }

        public void ReorderGroup(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _groups.Count) return;
            if (toIndex < 0 || toIndex >= _groups.Count) return;
            if (fromIndex == toIndex) return;

            var group = _groups[fromIndex];
            _groups.RemoveAt(fromIndex);
            _groups.Insert(toIndex, group);
            PerformSmartLayout();
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool ReorderItem(LayoutControlGroup group, int fromIndex, int toIndex)
        {
            if (group == null) return false;
            var itemsList = typeof(LayoutControlGroup).GetField("_items",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(group) as List<LayoutControlItem>;
            if (itemsList == null) return false;
            if (fromIndex < 0 || fromIndex >= itemsList.Count) return false;
            if (toIndex < 0 || toIndex >= itemsList.Count) return false;
            if (fromIndex == toIndex) return false;

            var item = itemsList[fromIndex];
            itemsList.RemoveAt(fromIndex);
            itemsList.Insert(toIndex, item);
            PerformSmartLayout();
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void ResetLayoutToDefaults()
        {
            if (!string.IsNullOrEmpty(_defaultSnapshotJson))
            {
                ImportLayoutJson(_defaultSnapshotJson!);
            }
            else
            {
                foreach (var g in _groups)
                {
                    g.IsExpanded = true;
                    foreach (var it in g.Items)
                    {
                        it.Visible = true;
                    }
                }
                PerformSmartLayout();
            }
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
        }

        public DialogResult ShowCustomizationDialog(IWin32Window? owner = null)
        {
            var palette = ZeroTheme.Palette;
            using var dlg = new Form
            {
                Text = "Customize Layout",
                Size = new Size(460, 420),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.SizableToolWindow,
                BackColor = palette.Surface,
                ForeColor = palette.TextPrimary,
                MinimizeBox = false,
                MaximizeBox = false
            };

            var tree = new CheckedListBox
            {
                Dock = DockStyle.Fill,
                CheckOnClick = true,
                BackColor = palette.SurfaceElevated,
                ForeColor = palette.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle
            };

            var map = new List<(LayoutControlGroup Group, LayoutControlItem Item)>();
            foreach (var g in _groups)
            {
                foreach (var it in g.Items)
                {
                    int idx = tree.Items.Add($"{g.Title} :: {it.LabelText}", it.Visible);
                    map.Add((g, it));
                }
            }

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
            var resetBtn = new Button { Text = "Reset", Dock = DockStyle.Left, Width = 80, FlatStyle = FlatStyle.Flat, BackColor = palette.SurfaceElevated, ForeColor = palette.TextPrimary };
            var okBtn = new Button { Text = "Apply", Dock = DockStyle.Right, Width = 84, DialogResult = DialogResult.OK, FlatStyle = FlatStyle.Flat, BackColor = palette.Primary, ForeColor = palette.OnPrimary };
            var cancelBtn = new Button { Text = "Cancel", Dock = DockStyle.Right, Width = 84, DialogResult = DialogResult.Cancel, FlatStyle = FlatStyle.Flat, BackColor = palette.SurfaceElevated, ForeColor = palette.TextPrimary };

            resetBtn.Click += (s, e) =>
            {
                for (int i = 0; i < tree.Items.Count; i++) tree.SetItemChecked(i, true);
            };
            footer.Controls.Add(resetBtn);
            footer.Controls.Add(okBtn);
            footer.Controls.Add(cancelBtn);
            dlg.Controls.Add(tree);
            dlg.Controls.Add(footer);
            dlg.AcceptButton = okBtn;
            dlg.CancelButton = cancelBtn;

            var result = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
            if (result == DialogResult.OK)
            {
                for (int i = 0; i < map.Count; i++)
                {
                    map[i].Item.Visible = tree.GetItemChecked(i);
                }
                PerformSmartLayout();
                CustomizationChanged?.Invoke(this, EventArgs.Empty);
            }
            return result;
        }
    }
}
