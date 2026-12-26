using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    public enum ZeroButtonStyle
    {
        Primary,
        Secondary,
        Success,
        Danger,
        Ghost
    }

    /// <summary>
    /// Modern theme-aware flat button control for ZeroUI.
    /// Canonical drop-in replacement for standard <see cref="System.Windows.Forms.Button"/>.
    /// Supports stateful hover, click animations, rounded corners, and badge counters.
    /// </summary>
    [ToolboxItem(true)]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroButton.bmp")]
    [Category("ZeroUI - Editors")]
    [DefaultEvent("Click")]
    [DefaultProperty("Text")]
    [Description("Modern theme-aware flat button adhering to the canonical Z-prefix standard")]
    public class ZButton : ControlBase, IButtonControl
    {
        private ZeroButtonStyle _style = ZeroButtonStyle.Primary;
        private int _borderRadius = 6;
        private string? _badgeText;
        private bool _isHovered = false;
        private bool _isPressed = false;
        private DialogResult _dialogResult = DialogResult.None;
        private bool _isDefault = false;

        public ZButton()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);

            Size = new Size(130, 36);
            SetOwnedFont(new Font(ZeroUIConfig.DefaultFont.FontFamily, BaseFontSize, FontStyle.Bold));
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            ZeroUIConfig.CornerStyleChanged += OnCornerStyleChanged;
            ZeroUIConfig.FontChanged += OnGlobalFontChanged;
        }

        private const float BaseFontSize = 9.5f;
        private const float BadgeFontSize = 7.5f;

        // Pressed states mix the hover color further toward the contrast token so that
        // Normal, Hover and Pressed are always visually distinct for every style and skin.
        private const float HoverMix = 0.12f;
        private const float PressedMix = 0.26f;

        private Font? _ownedFont;
        private Region? _ownedRegion;
        private bool _isDisposed;

        private void OnCornerStyleChanged(object? sender, EventArgs e)
        {
            if (_isDisposed || IsDisposed) return;
            UpdateRegion();
            Invalidate();
        }

        private void OnGlobalFontChanged(object? sender, EventArgs e)
        {
            if (_isDisposed || IsDisposed) return;
            SetOwnedFont(new Font(ZeroUIConfig.DefaultFont.FontFamily, BaseFontSize, FontStyle.Bold));
            UpdateRegion();
            Invalidate();
        }

        /// <summary>
        /// Assigns a Font allocated by this control and disposes the previously owned instance.
        /// Fonts assigned by consumers are never disposed by the button.
        /// </summary>
        private void SetOwnedFont(Font font)
        {
            Font? previous = _ownedFont;
            _ownedFont = font;
            Font = font;
            if (previous != null && !ReferenceEquals(previous, font))
            {
                previous.Dispose();
            }
        }

        /// <summary>Gets a value indicating whether the pointer is over the button.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsHovered => _isHovered;

        /// <summary>Gets a value indicating whether the primary mouse button is held down on the button.</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPressed => _isPressed;

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            BackColor = Color.Transparent;
            Invalidate();
        }

        [Category("Appearance")]
        [DefaultValue(ZeroButtonStyle.Primary)]
        public ZeroButtonStyle ButtonStyle
        {
            get => _style;
            set { _style = value; Invalidate(); }
        }

        private int _baseBorderRadius = 6;

        [Category("Appearance")]
        [DefaultValue(6)]
        public int BorderRadius
        {
            get => _borderRadius;
            set
            {
                _baseBorderRadius = (int)Math.Round(value / DpiScale);
                _borderRadius = Math.Max(0, value);
                UpdateRegion();
                Invalidate();
            }
        }

        protected override void OnApplyDpiScaling(float scaleFactor, float factorRatio)
        {
            base.OnApplyDpiScaling(scaleFactor, factorRatio);
            _borderRadius = Math.Max(0, (int)Math.Round(_baseBorderRadius * scaleFactor));
            UpdateRegion();
        }

        [Category("Appearance")]
        [DefaultValue(null)]
        public string? BadgeText
        {
            get => _badgeText;
            set { _badgeText = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isPressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isPressed = false;
            Invalidate();
        }

        [Category("Behavior")]
        [DefaultValue(DialogResult.None)]
        public DialogResult DialogResult
        {
            get => _dialogResult;
            set => _dialogResult = value;
        }

        public void NotifyDefault(bool value)
        {
            if (_isDefault != value)
            {
                _isDefault = value;
                Invalidate();
            }
        }

        public void PerformClick()
        {
            if (CanSelect)
            {
                OnClick(EventArgs.Empty);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_dialogResult != DialogResult.None && FindForm() is Form parentForm)
            {
                parentForm.DialogResult = _dialogResult;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        private void UpdateRegion()
        {
            if (_isDisposed || Width <= 0 || Height <= 0) return;
            int effRadius = ZeroUIConfig.GetEffectiveRadius(_borderRadius);
            Region? next = null;
            if (effRadius > 0)
            {
                using var path = CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), effRadius);
                next = new Region(path);
            }

            ReplaceOwnedRegion(next);
        }

        /// <summary>
        /// Swaps the control clip region and disposes the region previously created by this button.
        /// </summary>
        private void ReplaceOwnedRegion(Region? next)
        {
            Region? previous = _ownedRegion;
            _ownedRegion = next;
            Region = next;
            if (previous != null && !ReferenceEquals(previous, next))
            {
                previous.Dispose();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !_isDisposed)
            {
                _isDisposed = true;
                ZeroUIConfig.CornerStyleChanged -= OnCornerStyleChanged;
                ZeroUIConfig.FontChanged -= OnGlobalFontChanged;
            }

            base.Dispose(disposing);

            if (disposing)
            {
                if (_ownedRegion != null)
                {
                    _ownedRegion.Dispose();
                    _ownedRegion = null;
                }
                if (_ownedFont != null)
                {
                    _ownedFont.Dispose();
                    _ownedFont = null;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            var (bg, fg, border) = GetColors();
            int effRadius = ZeroUIConfig.GetEffectiveRadius(_borderRadius);

            // 1. Draw Button Body & Border
            if (effRadius > 0)
            {
                using var path = CreateRoundedRectangle(new Rectangle(0, 0, Width, Height), effRadius);
                using (var brush = new SolidBrush(bg))
                {
                    g.FillPath(brush, path);
                }

                if (border != Color.Transparent)
                {
                    using var pen = new Pen(border, 1f) { Alignment = PenAlignment.Inset };
                    g.DrawPath(pen, path);
                }
            }
            else
            {
                using (var brush = new SolidBrush(bg))
                {
                    g.FillRectangle(brush, 0, 0, Width, Height);
                }

                if (border != Color.Transparent)
                {
                    using var pen = new Pen(border, 1f) { Alignment = PenAlignment.Inset };
                    g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
                }
            }

            // 2. Draw Optional Badge
            int badgeSpace = 0;
            if (!string.IsNullOrEmpty(_badgeText))
            {
                Size badgeSize = TextRenderer.MeasureText(_badgeText, Font);
                int badgeW = Math.Max(18, badgeSize.Width + 6);
                int badgeH = 18;
                badgeSpace = badgeW + 8;

                var badgeRect = new Rectangle(Width - badgeW - 8, (Height - badgeH) / 2, badgeW, badgeH);
                using var badgePath = CreateRoundedRectangle(badgeRect, 9);
                var badgePalette = CurrentPalette;
                using var badgeBg = new SolidBrush(badgePalette.Danger);
                g.FillPath(badgeBg, badgePath);

                TextRenderer.DrawText(
                    g,
                    _badgeText,
                    ZeroFontCache.Get(Font.Name, BadgeFontSize, FontStyle.Bold),
                    badgeRect,
                    badgePalette.Surface,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            }

            // 3. Draw Button Text (offset if badge exists so they never collide!)
            int hPad = Width <= 36 ? 2 : 6;
            var textRect = new Rectangle(hPad, 0, Math.Max(0, Width - (hPad * 2) - (badgeSpace > 0 ? badgeSpace - 4 : 0)), Height);
            TextRenderer.DrawText(
                g,
                Text,
                Font,
                textRect,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        private (Color bg, Color fg, Color border) GetColors()
        {
            var palette = CurrentPalette;

            if (!Enabled)
            {
                return (palette.Border, palette.TextSecondary, Color.Transparent);
            }

            // Filled styles render their caption with the surface token, which contrasts with every accent token
            // in both light and dark skins.
            Color onAccent = palette.Surface;
            Color contrast = palette.TextPrimary;

            switch (_style)
            {
                case ZeroButtonStyle.Secondary:
                    if (_isPressed) return (Mix(palette.Hover, palette.Primary, PressedMix), contrast, palette.Primary);
                    if (_isHovered) return (palette.Hover, contrast, palette.Primary);
                    return (palette.Surface, contrast, palette.Border);

                case ZeroButtonStyle.Success:
                    return (StateFill(palette.Success, contrast), onAccent, Color.Transparent);

                case ZeroButtonStyle.Danger:
                    return (StateFill(palette.Danger, contrast), onAccent, Color.Transparent);

                case ZeroButtonStyle.Ghost:
                    if (_isPressed) return (Mix(palette.Hover, palette.Primary, PressedMix), contrast, Color.Transparent);
                    if (_isHovered) return (palette.Hover, contrast, Color.Transparent);
                    return (Color.Transparent, contrast, Color.Transparent);

                default:
                    if (_isPressed) return (Mix(palette.PrimaryHover, contrast, PressedMix), onAccent, Color.Transparent);
                    if (_isHovered) return (palette.PrimaryHover, onAccent, Color.Transparent);
                    return (palette.Primary, onAccent, Color.Transparent);
            }
        }

        private Color StateFill(Color baseColor, Color contrast)
        {
            if (_isPressed) return Mix(baseColor, contrast, PressedMix);
            if (_isHovered) return Mix(baseColor, contrast, HoverMix);
            return baseColor;
        }

        /// <summary>Linearly interpolates two opaque theme tokens (amount 0 = <paramref name="from"/>, 1 = <paramref name="to"/>).</summary>
        private static Color Mix(Color from, Color to, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            int r = (int)Math.Round(from.R + (to.R - from.R) * amount);
            int g = (int)Math.Round(from.G + (to.G - from.G) * amount);
            int b = (int)Math.Round(from.B + (to.B - from.B) * amount);
            return Color.FromArgb(255, r, g, b);
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius) =>
            ZeroUIConfig.CreateRoundedRectangle(rect, radius);
    }

    #region Backward Compatibility Shims (5-Release Deprecation Policy)

    /// <summary>
    /// Legacy alias for <see cref="ZButton"/>.
    /// Preserved for backward compatibility across 5 release cycles.
    /// </summary>
    [Obsolete("SimpleButton is deprecated and will be removed in 5 release cycles. Please migrate to ZButton instead.")]
    [ToolboxItem(false)]
    public class SimpleButton : ZButton
    {
    }

    /// <summary>
    /// Legacy alias for <see cref="ZButton"/>.
    /// Preserved for backward compatibility across 5 release cycles.
    /// </summary>
    [Obsolete("ZeroButton is deprecated and will be removed in 5 release cycles. Please migrate to ZButton instead.")]
    [ToolboxItem(false)]
    public class ZeroButton : ZButton
    {
    }

    #endregion
}
