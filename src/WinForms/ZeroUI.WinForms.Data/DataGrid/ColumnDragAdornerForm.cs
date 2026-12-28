using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Borderless, click-through floating preview badge displayed beside the cursor
    /// while dragging a grid column header or restoring a hidden column from Column Chooser.
    /// </summary>
    internal sealed class ColumnDragAdornerForm : Form
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private string _columnTitle = string.Empty;
        private string _statusDetail = string.Empty;
        private GridColumnDragAction _action = GridColumnDragAction.None;

        public ColumnDragAdornerForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            Opacity = 0.94;
            DoubleBuffered = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(180, 44);
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void UpdateFeedback(string columnTitle, GridColumnDragAction action, string statusDetail, Point screenCursor)
        {
            _columnTitle = string.IsNullOrWhiteSpace(columnTitle) ? "Column" : columnTitle;
            _action = action;
            _statusDetail = statusDetail ?? string.Empty;

            using (var titleFont = new Font("Segoe UI", 9.0f, FontStyle.Bold))
            using (var detailFont = new Font("Segoe UI", 7.8f, FontStyle.Regular))
            {
                Size titleSize = TextRenderer.MeasureText(_columnTitle, titleFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                Size detailSize = TextRenderer.MeasureText(_statusDetail, detailFont, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                int width = Math.Max(140, Math.Min(320, Math.Max(titleSize.Width, detailSize.Width) + 34));
                int height = string.IsNullOrEmpty(_statusDetail) ? 30 : 46;
                Size = new Size(width, height);
            }

            Location = new Point(screenCursor.X + 14, screenCursor.Y + 14);
            if (!Visible)
            {
                Show();
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var colors = ZeroTheme.Colors;
            Color accent = _action switch
            {
                GridColumnDragAction.Hide => colors.Danger,
                GridColumnDragAction.None => colors.TextSecondary,
                _ => colors.Primary
            };

            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var bg = new SolidBrush(colors.Surface))
            using (var border = new Pen(accent, 1.5f))
            {
                g.FillRectangle(bg, rect);
                g.DrawRectangle(border, rect);
            }

            // Left accent indicator bar
            using (var strip = new SolidBrush(accent))
            {
                g.FillRectangle(strip, 0, 0, 4, Height);
            }

            string badge = _action switch
            {
                GridColumnDragAction.Hide => "X",
                GridColumnDragAction.Restore => "+",
                GridColumnDragAction.Group => "G",
                GridColumnDragAction.Reorder => "<>",
                _ => "-"
            };

            using (var badgeFont = new Font("Segoe UI", 8.0f, FontStyle.Bold))
            using (var badgeBrush = new SolidBrush(accent))
            {
                TextRenderer.DrawText(
                    g,
                    badge,
                    badgeFont,
                    new Rectangle(8, 5, 20, 18),
                    accent,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            using (var titleFont = new Font("Segoe UI", 9.0f, FontStyle.Bold))
            {
                var titleRect = new Rectangle(28, 4, Math.Max(20, Width - 34), 19);
                TextRenderer.DrawText(
                    g,
                    _columnTitle,
                    titleFont,
                    titleRect,
                    colors.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (!string.IsNullOrEmpty(_statusDetail))
            {
                using (var detailFont = new Font("Segoe UI", 7.8f, FontStyle.Regular))
                {
                    var detailRect = new Rectangle(10, 23, Math.Max(20, Width - 16), 18);
                    TextRenderer.DrawText(
                        g,
                        _statusDetail,
                        detailFont,
                        detailRect,
                        _action == GridColumnDragAction.Hide ? colors.Danger : colors.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
        }
    }
}
