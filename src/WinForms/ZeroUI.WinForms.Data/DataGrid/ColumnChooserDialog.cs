using System;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Runtime Column Chooser tool window for ZeroUI WinForms <see cref="ZGrid"/>.
    /// Supports live search filtering, two-way drag-and-drop to/from the grid header,
    /// drop-zone highlighting, and double-click restoration.
    /// </summary>
    public class ColumnChooserDialog : ZForm
    {
        private readonly ZGrid _grid;
        private readonly Panel _searchHost;
        private readonly TextBox _txtSearch;
        private readonly Label _lblInfo;
        private readonly Panel _dropBanner;
        private readonly Label _lblDropBanner;
        private readonly ListBox _hiddenColumnsList;
        private readonly Label _lblEmptyHint;
        private readonly Panel _bottomPanel;
        private readonly ZButton _btnShowColumn;
        private readonly ZButton _btnShowAll;

        private ZeroColumn? _potentialDragColumn;
        private Point _dragStartPoint;
        private bool _isDraggingOut;
        private bool _dropHighlightActive;

        public ColumnChooserDialog(ZGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));

            Text = "Column Chooser";
            Subtitle = "Drag columns to/from grid";
            EnableCustomChrome = true;
            ShowIconInTitleBar = false;
            ShowMinimizeButton = false;
            ShowMaximizeButton = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(280, 410);
            MinimumSize = new Size(230, 280);
            TopMost = true;
            ShowInTaskbar = false;

            var colors = ZeroTheme.Colors;

            _lblInfo = new Label
            {
                Text = "Drag to grid header or double-click:",
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = colors.TextSecondary,
                Padding = new Padding(10, 6, 10, 2)
            };

            _searchHost = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(8, 4, 8, 6),
                BackColor = colors.Surface
            };
            _txtSearch = new TextBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9f),
                BackColor = colors.Background,
                ForeColor = colors.TextPrimary
            };
            _txtSearch.TextChanged += (_, _) => RefreshColumns();
            _searchHost.Controls.Add(_txtSearch);

            _dropBanner = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                Visible = false,
                BackColor = colors.Danger
            };
            _lblDropBanner = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "Drop here to hide column"
            };
            _dropBanner.Controls.Add(_lblDropBanner);

            _hiddenColumnsList = new ListBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.25f),
                BackColor = colors.Background,
                ForeColor = colors.TextPrimary,
                BorderStyle = BorderStyle.None,
                IntegralHeight = false,
                DisplayMember = nameof(ZeroColumn.HeaderText),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 30
            };

            _lblEmptyHint = new Label
            {
                Text = "Drag a column header here\nto hide it from the grid.",
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Italic),
                ForeColor = colors.TextSecondary,
                BackColor = colors.Background,
                Enabled = false,
                Visible = false
            };

            _hiddenColumnsList.DrawItem += OnListDrawItem;
            _hiddenColumnsList.DoubleClick += (_, _) => ShowSelectedColumn();
            _hiddenColumnsList.KeyDown += OnListKeyDown;
            _hiddenColumnsList.MouseDown += OnListMouseDown;
            _hiddenColumnsList.MouseMove += OnListMouseMove;
            _hiddenColumnsList.MouseUp += OnListMouseUp;
            _hiddenColumnsList.MouseCaptureChanged += OnListMouseCaptureChanged;

            _bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = colors.Surface,
                Padding = new Padding(8)
            };

            _btnShowColumn = new ZButton
            {
                Text = "Add Column",
                ButtonStyle = ZeroButtonStyle.Primary,
                Dock = DockStyle.Left,
                Width = 112
            };
            _btnShowColumn.Click += (_, _) => ShowSelectedColumn();

            _btnShowAll = new ZButton
            {
                Text = "Show All",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Right,
                Width = 92
            };
            _btnShowAll.Click += (_, _) => ShowAllColumns();

            _bottomPanel.Controls.Add(_btnShowColumn);
            _bottomPanel.Controls.Add(_btnShowAll);

            var listContainer = new Panel { Dock = DockStyle.Fill };
            listContainer.Controls.Add(_lblEmptyHint);
            listContainer.Controls.Add(_hiddenColumnsList);

            Controls.Add(listContainer);
            Controls.Add(_dropBanner);
            Controls.Add(_searchHost);
            Controls.Add(_lblInfo);
            Controls.Add(_bottomPanel);

            RefreshColumns();
        }

        public string SearchText
        {
            get => _txtSearch.Text;
            set
            {
                _txtSearch.Text = value ?? string.Empty;
                RefreshColumns();
            }
        }

        public int HiddenColumnCount => _hiddenColumnsList.Items.Count;

        public bool IsDropHighlightActive => _dropHighlightActive;

        public void SetDropHighlight(bool active, string? columnTitle)
        {
            if (_dropHighlightActive == active &&
                (!active || _lblDropBanner.Text.Contains(columnTitle ?? string.Empty)))
            {
                return;
            }

            _dropHighlightActive = active;
            _dropBanner.Visible = active;
            if (active)
            {
                string title = string.IsNullOrWhiteSpace(columnTitle) ? "column" : columnTitle!;
                _lblDropBanner.Text = $"Drop here to hide '{title}'";
            }
            Invalidate();
        }

        public void RefreshColumns()
        {
            string query = (_txtSearch.Text ?? string.Empty).Trim();

            _hiddenColumnsList.BeginUpdate();
            _hiddenColumnsList.Items.Clear();

            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                var col = _grid.Columns[i];
                if (col.IsVisible)
                    continue;

                if (query.Length > 0)
                {
                    string header = col.HeaderText ?? string.Empty;
                    string field = col.FieldName ?? string.Empty;
                    if (header.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        field.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                }

                _hiddenColumnsList.Items.Add(col);
            }

            _hiddenColumnsList.EndUpdate();

            bool hasItems = _hiddenColumnsList.Items.Count > 0;
            _btnShowColumn.Enabled = hasItems;
            _btnShowAll.Enabled = hasItems;
            _lblEmptyHint.Visible = !hasItems;
            if (!hasItems)
            {
                _lblEmptyHint.Text = query.Length > 0
                    ? "No hidden columns match filter."
                    : "Drag a column header here\nto hide it from the grid.";
                _lblEmptyHint.BringToFront();
            }
            else
            {
                _hiddenColumnsList.BringToFront();
            }
        }

        private void OnListDrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _hiddenColumnsList.Items.Count) return;
            if (_hiddenColumnsList.Items[e.Index] is not ZeroColumn col) return;

            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            var g = e.Graphics;
            var bounds = e.Bounds;
            var themeColors = ZeroTheme.Colors;

            Color bgColor = isSelected ? themeColors.Hover : themeColors.Background;
            using (var brushBg = new SolidBrush(bgColor))
            {
                g.FillRectangle(brushBg, bounds);
            }

            if (isSelected)
            {
                using var penBorder = new Pen(themeColors.Primary);
                g.DrawRectangle(penBorder, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            }

            // Crisp 2x3 drag-grip dots
            using (var dotBrush = new SolidBrush(isSelected ? themeColors.Primary : themeColors.TextSecondary))
            {
                int baseX = bounds.X + 9;
                int baseY = bounds.Y + (bounds.Height - 10) / 2;
                for (int r = 0; r < 3; r++)
                {
                    g.FillRectangle(dotBrush, baseX, baseY + r * 4, 2, 2);
                    g.FillRectangle(dotBrush, baseX + 4, baseY + r * 4, 2, 2);
                }
            }

            string title = !string.IsNullOrEmpty(col.HeaderText) ? col.HeaderText : col.FieldName;
            if (string.IsNullOrWhiteSpace(title)) title = $"Column #{e.Index + 1}";

            using (var fText = new Font("Segoe UI", 9.0f, isSelected ? FontStyle.Bold : FontStyle.Regular))
            {
                var rectText = new Rectangle(bounds.X + 24, bounds.Y, Math.Max(10, bounds.Width - 32), bounds.Height);
                TextRenderer.DrawText(
                    g,
                    title,
                    fText,
                    rectText,
                    isSelected ? themeColors.Primary : themeColors.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void OnListKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                ShowSelectedColumn();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape && _isDraggingOut)
            {
                CancelDragOut();
                e.Handled = true;
            }
        }

        private void OnListMouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;

            int idx = _hiddenColumnsList.IndexFromPoint(e.Location);
            if (idx >= 0 && idx < _hiddenColumnsList.Items.Count &&
                _hiddenColumnsList.Items[idx] is ZeroColumn col)
            {
                _hiddenColumnsList.SelectedIndex = idx;
                _potentialDragColumn = col;
                _dragStartPoint = e.Location;
            }
            else
            {
                _potentialDragColumn = null;
            }
        }

        private void OnListMouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _potentialDragColumn == null)
                return;

            if (!_isDraggingOut &&
                (Math.Abs(e.X - _dragStartPoint.X) > 6 || Math.Abs(e.Y - _dragStartPoint.Y) > 6))
            {
                _isDraggingOut = true;
                _hiddenColumnsList.Capture = true;
                _grid.BeginExternalColumnDrag(_potentialDragColumn, Cursor.Position);
            }

            if (_isDraggingOut)
            {
                _grid.UpdateExternalColumnDrag(Cursor.Position);
            }
        }

        private void OnListMouseUp(object? sender, MouseEventArgs e)
        {
            if (_isDraggingOut)
            {
                _isDraggingOut = false;
                _potentialDragColumn = null;
                _hiddenColumnsList.Capture = false;
                _grid.CompleteExternalColumnDrag(Cursor.Position);
                RefreshColumns();
            }
            else
            {
                _potentialDragColumn = null;
            }
        }

        private void OnListMouseCaptureChanged(object? sender, EventArgs e)
        {
            if (_isDraggingOut && !_hiddenColumnsList.Capture)
            {
                CancelDragOut();
            }
        }

        private void CancelDragOut()
        {
            _isDraggingOut = false;
            _potentialDragColumn = null;
            if (_hiddenColumnsList.Capture)
            {
                _hiddenColumnsList.Capture = false;
            }
            _grid.CancelColumnDrag();
        }

        private void ShowSelectedColumn()
        {
            if (_hiddenColumnsList.SelectedItem is ZeroColumn col)
            {
                col.IsVisible = true;
                _grid.UpdateScrollBars();
                _grid.Invalidate();
                RefreshColumns();
            }
        }

        private void ShowAllColumns()
        {
            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                _grid.Columns[i].IsVisible = true;
            }
            _grid.UpdateScrollBars();
            _grid.Invalidate();
            RefreshColumns();
        }

        protected override void ApplyThemeColors()
        {
            base.ApplyThemeColors();
            var colors = ZeroTheme.Colors;
            if (_lblInfo != null) _lblInfo.ForeColor = colors.TextSecondary;
            if (_searchHost != null) _searchHost.BackColor = colors.Surface;
            if (_txtSearch != null)
            {
                _txtSearch.BackColor = colors.Background;
                _txtSearch.ForeColor = colors.TextPrimary;
            }
            if (_hiddenColumnsList != null)
            {
                _hiddenColumnsList.BackColor = colors.Background;
                _hiddenColumnsList.ForeColor = colors.TextPrimary;
                _hiddenColumnsList.Invalidate();
            }
            if (_lblEmptyHint != null)
            {
                _lblEmptyHint.BackColor = colors.Background;
                _lblEmptyHint.ForeColor = colors.TextSecondary;
            }
            if (_bottomPanel != null) _bottomPanel.BackColor = colors.Surface;
            if (_dropBanner != null) _dropBanner.BackColor = colors.Danger;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                if (_isDraggingOut) CancelDragOut();
                e.Cancel = true;
                Hide();
            }
            base.OnFormClosing(e);
        }
    }
}
