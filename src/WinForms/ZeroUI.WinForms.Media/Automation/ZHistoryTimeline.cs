using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public sealed class HistoryTimelineItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Label { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public sealed class HistorySnapshotItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// Non-destructive edit history stack with jump-to-step, undo/redo events, and snapshots (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Non-destructive edit history timeline with undo/redo and snapshot support")]
    public class ZHistoryTimeline : ControlBase
    {
        private readonly List<HistoryTimelineItemModel> _steps = new List<HistoryTimelineItemModel>();
        private readonly List<HistorySnapshotItemModel> _snapshots = new List<HistorySnapshotItemModel>();
        private readonly List<Rectangle> _stepRects = new List<Rectangle>();
        private string _headerTitle = "History";
        private string _emptyMessage = "No edits yet";
        private int _currentIndex = -1;
        private bool _showSnapshots = true;
        private bool _readOnly;

        public event EventHandler<int>? StepSelected;
        public event EventHandler? UndoRequested;
        public event EventHandler? RedoRequested;
        public event EventHandler? ClearRequested;
        public event EventHandler? SnapshotSaved;
        public event EventHandler<string>? SnapshotSelected;
        public event EventHandler<string>? SnapshotDeleted;
        public event EventHandler? EditValueChanged;

        public ZHistoryTimeline()
        {
            Size = new Size(240, 260);
            MinimumSize = new Size(140, 100);
        }

        [Category("Appearance")]
        [DefaultValue("History")]
        public string HeaderTitle { get => _headerTitle; set { _headerTitle = value ?? string.Empty; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue("No edits yet")]
        public string EmptyMessage { get => _emptyMessage; set { _emptyMessage = value ?? string.Empty; Invalidate(); } }

        [Browsable(false)]
        public int CurrentIndex
        {
            get => _currentIndex;
            set
            {
                _currentIndex = value;
                StepSelected?.Invoke(this, value);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowSnapshots { get => _showSnapshots; set { _showSnapshots = value; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        [Browsable(false)]
        public IList<HistoryTimelineItemModel> Steps => _steps;

        [Browsable(false)]
        public IList<HistorySnapshotItemModel> Snapshots => _snapshots;

        public void AddStep(string label)
        {
            if (_currentIndex < _steps.Count - 1)
            {
                _steps.RemoveRange(_currentIndex + 1, _steps.Count - _currentIndex - 1);
            }
            _steps.Add(new HistoryTimelineItemModel { Label = label ?? string.Empty });
            _currentIndex = _steps.Count - 1;
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void RequestUndo() { if (!_readOnly) UndoRequested?.Invoke(this, EventArgs.Empty); }
        public void RequestRedo() { if (!_readOnly) RedoRequested?.Invoke(this, EventArgs.Empty); }
        public void RequestClear() { if (!_readOnly) { _steps.Clear(); _currentIndex = -1; ClearRequested?.Invoke(this, EventArgs.Empty); Invalidate(); } }
        public void SaveSnapshot(string name) { if (!_readOnly) { _snapshots.Add(new HistorySnapshotItemModel { Name = name }); SnapshotSaved?.Invoke(this, EventArgs.Empty); Invalidate(); } }
        public void SelectSnapshot(string id) => SnapshotSelected?.Invoke(this, id);
        public void DeleteSnapshot(string id) { _snapshots.RemoveAll(s => s.Id == id); SnapshotDeleted?.Invoke(this, id); Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _stepRects.Count && i < _steps.Count; i++)
            {
                if (_stepRects[i].Contains(e.Location))
                {
                    CurrentIndex = i;
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var hdr = new SolidBrush(p.SurfaceElevated))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.FillRectangle(hdr, 0, 0, Width - 1, 28);
                g.DrawLine(border, 0, 28, Width - 1, 28);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            var titleFont = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            var bodyFont = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Regular);
            TextRenderer.DrawText(g, _headerTitle, titleFont, new Rectangle(10, 0, Width - 20, 28), p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            _stepRects.Clear();
            if (_steps.Count == 0)
            {
                TextRenderer.DrawText(g, _emptyMessage, bodyFont, new Rectangle(0, 28, Width, Math.Max(20, Height - 28)), p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int y = 32;
            for (int i = 0; i < _steps.Count && y + 24 <= Height; i++)
            {
                var r = new Rectangle(4, y, Width - 8, 22);
                _stepRects.Add(r);
                bool active = i == _currentIndex;
                bool future = i > _currentIndex;
                if (active)
                {
                    using var sel = new SolidBrush(p.SelectionBackground);
                    g.FillRectangle(sel, r);
                }
                TextRenderer.DrawText(g, _steps[i].Label, bodyFont, new Rectangle(10, y, Width - 20, 22), future ? p.TextMuted : p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 24;
            }
        }
    }
}
