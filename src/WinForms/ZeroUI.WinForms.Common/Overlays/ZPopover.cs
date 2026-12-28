using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Overlays
{
    public enum PopoverPlacement
    {
        Bottom,
        Top,
        Left,
        Right
    }

    /// <summary>
    /// Anchored floating popover overlay with header title, directional placement,
    /// boundary clamping, click-outside dismissal, and dynamic theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Overlays")]
    [Description("Anchored floating popover overlay with themed chrome and auto-dismiss")]
    public class ZPopover : ControlBase
    {
        private readonly DropDownHost _dropDownHost = new DropDownHost { AllowActivation = true };
        private readonly Panel _surface = new Panel { Padding = new Padding(10) };
        private readonly Label _titleLabel = new Label { Dock = DockStyle.Top, Height = 22, AutoEllipsis = true };
        private Control? _hostedControl;
        private Label? _fallbackTextLabel;
        private string _title = string.Empty;
        private PopoverPlacement _placement = PopoverPlacement.Bottom;
        private bool _closeOnClickOutside = true;
        private bool _showArrow = true;

        public event EventHandler? Opened;
        public event EventHandler? Closed;

        public ZPopover()
        {
            Size = new Size(260, 140);
            _dropDownHost.Opened += (s, e) => Opened?.Invoke(this, EventArgs.Empty);
            _dropDownHost.Closed += (s, e) => Closed?.Invoke(this, EventArgs.Empty);
            _titleLabel.Visible = false;
            _surface.Controls.Add(_titleLabel);
            _dropDownHost.Content = _surface;
            ApplyThemeColors();
        }

        [Category("Appearance")]
        [DefaultValue("")]
        public string Title
        {
            get => _title;
            set
            {
                _title = value ?? string.Empty;
                _titleLabel.Text = _title;
                _titleLabel.Visible = !string.IsNullOrEmpty(_title);
            }
        }

        [Browsable(false)]
        public Control? PopoverContent
        {
            get => _hostedControl;
            set
            {
                if (_hostedControl == value) return;
                if (_hostedControl != null && _surface.Controls.Contains(_hostedControl))
                    _surface.Controls.Remove(_hostedControl);
                if (_fallbackTextLabel != null && _surface.Controls.Contains(_fallbackTextLabel))
                    _surface.Controls.Remove(_fallbackTextLabel);

                _hostedControl = value;
                if (_hostedControl != null)
                {
                    _hostedControl.Dock = DockStyle.Fill;
                    _surface.Controls.Add(_hostedControl);
                    _hostedControl.BringToFront();
                }
            }
        }

        [Category("Behavior")]
        [DefaultValue(PopoverPlacement.Bottom)]
        public PopoverPlacement Placement
        {
            get => _placement;
            set => _placement = value;
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowArrow
        {
            get => _showArrow;
            set { _showArrow = value; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        public bool CloseOnClickOutside
        {
            get => _closeOnClickOutside;
            set
            {
                _closeOnClickOutside = value;
                _dropDownHost.AutoClose = value;
            }
        }

        [Browsable(false)]
        public bool IsOpen => _dropDownHost.Visible;

        /// <summary>
        /// Non-breaking static helper accepting a Control or string content and a Control anchor or PopoverPlacement.
        /// </summary>
        public static void Show(object content, object placement)
        {
            if (content == null) return;
            var pop = new ZPopover();
            if (content is Control ctrl)
            {
                pop.PopoverContent = ctrl;
            }
            else
            {
                pop.SetTextContent(content.ToString() ?? string.Empty);
            }

            if (placement is Control anchor && anchor.IsHandleCreated)
            {
                pop.Closed += (s, e) => pop.Dispose();
                pop.ShowFor(anchor);
            }
            else if (placement is PopoverPlacement pp)
            {
                pop.Placement = pp;
                var active = Form.ActiveForm;
                if (active != null && active.IsHandleCreated)
                {
                    pop.Closed += (s, e) => pop.Dispose();
                    pop.ShowFor(active);
                }
                else
                {
                    pop.Dispose();
                }
            }
            else
            {
                pop.Dispose();
            }
        }

        public void SetTextContent(string text)
        {
            if (_fallbackTextLabel == null)
            {
                _fallbackTextLabel = new Label
                {
                    Dock = DockStyle.Fill,
                    AutoSize = false
                };
            }
            _fallbackTextLabel.Text = text ?? string.Empty;
            _fallbackTextLabel.ForeColor = CurrentPalette.TextPrimary;
            PopoverContent = _fallbackTextLabel;
        }

        public void ShowFor(Control anchor, int? width = null, int? height = null)
        {
            if (IsDisposed || anchor == null || !anchor.IsHandleCreated) return;
            ApplyThemeColors();
            int w = width ?? Math.Max(220, Width);
            int h = height ?? Math.Max(100, Height);
            DropDownAlignment align = _placement == PopoverPlacement.Top
                ? DropDownAlignment.Above
                : (_placement == PopoverPlacement.Bottom ? DropDownAlignment.Below : DropDownAlignment.Auto);
            _dropDownHost.ShowDropDown(anchor, w, h, align);
        }

        public void HidePopover()
        {
            if (_dropDownHost.Visible)
                _dropDownHost.Close();
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
            Invalidate();
        }

        private void ApplyThemeColors()
        {
            if (IsDisposed || _surface == null || _titleLabel == null) return;
            var p = CurrentPalette;
            BackColor = p.SurfaceElevated;
            _surface.BackColor = p.SurfaceElevated;
            _titleLabel.ForeColor = p.TextPrimary;
            if (_titleLabel.Font.Style != FontStyle.Bold)
            {
                _titleLabel.Font = new Font(Font.FontFamily, Font.Size, FontStyle.Bold);
            }
            if (_fallbackTextLabel != null)
            {
                _fallbackTextLabel.ForeColor = p.TextPrimary;
                _fallbackTextLabel.BackColor = p.SurfaceElevated;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dropDownHost.Dispose();
                _fallbackTextLabel?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
