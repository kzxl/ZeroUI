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
    public enum BatchTaskStatus
    {
        Pending,
        Running,
        Completed,
        Failed,
        Canceled,
        Paused
    }

    public sealed class BatchTaskItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = string.Empty;
        public BatchTaskStatus Status { get; set; } = BatchTaskStatus.Pending;
        public double Progress { get; set; }
        public string? ErrorMessage { get; set; }
    }

    /// <summary>
    /// Batch media task queue panel with status badges, progress bars, pause/resume, and clear completed actions (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Displays batch media processing tasks with progress bars and status badges")]
    public class ZBatchTaskQueue : ControlBase
    {
        private readonly List<BatchTaskItemModel> _tasks = new List<BatchTaskItemModel>();
        private string _headerTitle = "Batch Queue";
        private int _maxParallel = 2;
        private bool _isPaused;
        private string _emptyMessage = "Queue is empty";
        private bool _readOnly;

        public event EventHandler<bool>? PauseResumeClicked;
        public event EventHandler? ClearCompletedClicked;
        public event EventHandler<BatchTaskItemModel>? RetryTaskClicked;
        public event EventHandler<BatchTaskItemModel>? RemoveTaskClicked;
        public event EventHandler<BatchTaskItemModel>? TaskDoubleClicked;
        public event EventHandler<int>? MaxParallelChanged;
        public event EventHandler? EditValueChanged;

        public ZBatchTaskQueue()
        {
            Size = new Size(340, 220);
            MinimumSize = new Size(200, 120);
        }

        [Category("Appearance")]
        [DefaultValue("Batch Queue")]
        public string HeaderTitle { get => _headerTitle; set { _headerTitle = value ?? string.Empty; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(2)]
        public int MaxParallel
        {
            get => _maxParallel;
            set
            {
                int clamped = Math.Max(1, Math.Min(32, value));
                if (_maxParallel == clamped) return;
                _maxParallel = clamped;
                MaxParallelChanged?.Invoke(this, _maxParallel);
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool IsPaused { get => _isPaused; set { _isPaused = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue("Queue is empty")]
        public string EmptyMessage { get => _emptyMessage; set { _emptyMessage = value ?? string.Empty; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        [Browsable(false)]
        public IList<BatchTaskItemModel> Tasks => _tasks;

        public void AddTask(BatchTaskItemModel task)
        {
            if (task == null) return;
            _tasks.Add(task);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void TogglePause()
        {
            if (_readOnly) return;
            _isPaused = !_isPaused;
            PauseResumeClicked?.Invoke(this, _isPaused);
            Invalidate();
        }

        public void ClearCompleted()
        {
            if (_readOnly) return;
            _tasks.RemoveAll(t => t.Status == BatchTaskStatus.Completed);
            ClearCompletedClicked?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void RaiseRetry(BatchTaskItemModel task) => RetryTaskClicked?.Invoke(this, task);
        public void RaiseRemove(BatchTaskItemModel task) => RemoveTaskClicked?.Invoke(this, task);
        public void RaiseDoubleClick(BatchTaskItemModel task) => TaskDoubleClicked?.Invoke(this, task);

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var hdrBg = new SolidBrush(p.SurfaceElevated))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.FillRectangle(hdrBg, 0, 0, Width - 1, 28);
                g.DrawLine(border, 0, 28, Width - 1, 28);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            var titleFont = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            var bodyFont = ZeroFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular);
            TextRenderer.DrawText(g, $"{_headerTitle} ({_tasks.Count})", titleFont, new Rectangle(10, 0, Width - 20, 28), p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            if (_tasks.Count == 0)
            {
                TextRenderer.DrawText(g, _emptyMessage, bodyFont, new Rectangle(0, 28, Width, Math.Max(20, Height - 28)), p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int y = 34;
            for (int i = 0; i < _tasks.Count && y + 32 <= Height; i++)
            {
                var t = _tasks[i];
                TextRenderer.DrawText(g, t.Name, bodyFont, new Rectangle(10, y, Width - 96, 16), p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                Color badgeColor = t.Status == BatchTaskStatus.Completed ? p.Success
                    : (t.Status == BatchTaskStatus.Failed ? p.Danger
                    : (t.Status == BatchTaskStatus.Running ? p.Primary : p.TextMuted));
                TextRenderer.DrawText(g, t.Status.ToString(), bodyFont, new Rectangle(Width - 84, y, 74, 16), badgeColor, TextFormatFlags.Right | TextFormatFlags.NoPrefix);

                var barRect = new Rectangle(10, y + 18, Math.Max(20, Width - 20), 6);
                using var track = new SolidBrush(p.Divider);
                using var fill = new SolidBrush(badgeColor);
                g.FillRectangle(track, barRect);
                int fw = (int)(barRect.Width * Math.Max(0.0, Math.Min(1.0, t.Progress / 100.0)));
                if (fw > 0) g.FillRectangle(fill, barRect.Left, barRect.Top, fw, barRect.Height);
                y += 34;
            }
        }
    }
}
