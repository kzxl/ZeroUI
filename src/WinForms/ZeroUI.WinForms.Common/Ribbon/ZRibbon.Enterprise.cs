using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Ribbon
{
    public partial class ZRibbon
    {
        private bool _showQuickAccessToolbar;
        private readonly List<RibbonItem> _quickAccessItems = new List<RibbonItem>();
        private readonly List<(Rectangle Rect, RibbonItem Item)> _qatHitAreas = new List<(Rectangle, RibbonItem)>();

        private bool _showApplicationButton;
        private string _applicationButtonText = "File";
        private Rectangle _appButtonRect = Rectangle.Empty;
        private Control? _backstageContent;
        private Panel? _backstageOverlay;
        private bool _isBackstageOpen;

        private ZRibbon? _mergedChildRibbon;
        private readonly List<RibbonPage> _mergedPages = new List<RibbonPage>();

        public event EventHandler? BackstageOpened;
        public event EventHandler? BackstageClosed;

        #region Quick Access Toolbar (QAT)

        [Category("ZeroUI - Behavior")]
        [DefaultValue(false)]
        public bool ShowQuickAccessToolbar
        {
            get => _showQuickAccessToolbar;
            set
            {
                if (_showQuickAccessToolbar != value)
                {
                    _showQuickAccessToolbar = value;
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        public List<RibbonItem> QuickAccessItems => _quickAccessItems;

        public RibbonItem AddQuickAccessItem(RibbonItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _quickAccessItems.Add(item);
            Invalidate();
            return item;
        }

        public bool RemoveQuickAccessItem(string id)
        {
            int removed = _quickAccessItems.RemoveAll(i => string.Equals(i.Id, id, StringComparison.OrdinalIgnoreCase));
            if (removed > 0) Invalidate();
            return removed > 0;
        }

        #endregion

        #region Backstage View

        [Category("ZeroUI - Behavior")]
        [DefaultValue(false)]
        public bool ShowApplicationButton
        {
            get => _showApplicationButton;
            set
            {
                if (_showApplicationButton != value)
                {
                    _showApplicationButton = value;
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue("File")]
        public string ApplicationButtonText
        {
            get => _applicationButtonText;
            set
            {
                _applicationButtonText = string.IsNullOrEmpty(value) ? "File" : value;
                Invalidate();
            }
        }

        [Browsable(false)]
        public Control? BackstageContent
        {
            get => _backstageContent;
            set => _backstageContent = value;
        }

        [Browsable(false)]
        public bool IsBackstageOpen => _isBackstageOpen;

        public void OpenBackstage()
        {
            if (_isBackstageOpen) return;
            _isBackstageOpen = true;

            if (Parent != null && !Parent.IsDisposed)
            {
                EnsureBackstageOverlay();
                if (_backstageOverlay != null)
                {
                    var p = CurrentPalette;
                    _backstageOverlay.BackColor = p.Surface;
                    _backstageOverlay.Bounds = new Rectangle(
                        0,
                        Top + _tabHeight,
                        Parent.ClientSize.Width,
                        Math.Max(0, Parent.ClientSize.Height - (Top + _tabHeight)));
                    if (_backstageContent != null && !_backstageOverlay.Controls.Contains(_backstageContent))
                    {
                        _backstageContent.Dock = DockStyle.Fill;
                        _backstageOverlay.Controls.Add(_backstageContent);
                        _backstageContent.BringToFront();
                    }
                    if (!Parent.Controls.Contains(_backstageOverlay))
                        Parent.Controls.Add(_backstageOverlay);
                    _backstageOverlay.Visible = true;
                    _backstageOverlay.BringToFront();
                }
            }

            BackstageOpened?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void CloseBackstage()
        {
            if (!_isBackstageOpen) return;
            _isBackstageOpen = false;
            if (_backstageOverlay != null && !_backstageOverlay.IsDisposed)
            {
                _backstageOverlay.Visible = false;
            }
            BackstageClosed?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void ToggleBackstage()
        {
            if (_isBackstageOpen) CloseBackstage();
            else OpenBackstage();
        }

        private void EnsureBackstageOverlay()
        {
            if (_backstageOverlay != null && !_backstageOverlay.IsDisposed) return;
            var p = CurrentPalette;
            _backstageOverlay = new Panel { Visible = false, BackColor = p.Surface };
            var bar = new Panel { Dock = DockStyle.Left, Width = 48, BackColor = p.Primary };
            var backBtn = new Button
            {
                Text = "←",
                Dock = DockStyle.Top,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                ForeColor = p.OnPrimary,
                BackColor = p.Primary
            };
            backBtn.FlatAppearance.BorderSize = 0;
            backBtn.Click += (s, e) => CloseBackstage();
            bar.Controls.Add(backBtn);
            _backstageOverlay.Controls.Add(bar);
        }

        #endregion

        #region MDI Ribbon Merging

        [Browsable(false)]
        public bool IsMerged => _mergedChildRibbon != null;

        [Browsable(false)]
        public ZRibbon? MergedChildRibbon => _mergedChildRibbon;

        public void MergeRibbon(ZRibbon childRibbon)
        {
            if (childRibbon == null || ReferenceEquals(childRibbon, this)) return;
            UnmergeRibbon();

            _mergedChildRibbon = childRibbon;
            foreach (var page in childRibbon.Pages)
            {
                if (page == null) continue;
                _mergedPages.Add(page);
                if (!_pages.Contains(page))
                {
                    _pages.Add(page);
                }
            }
            Invalidate();
        }

        public void UnmergeRibbon()
        {
            if (_mergedChildRibbon == null) return;
            foreach (var page in _mergedPages)
            {
                _pages.Remove(page);
            }
            _mergedPages.Clear();
            _mergedChildRibbon = null;
            if (_selectedPageIndex >= _pages.Count)
                _selectedPageIndex = Math.Max(0, _pages.Count - 1);
            Invalidate();
        }

        #endregion

        #region Rendering & Hit-Testing Hooks

        private int RenderEnterpriseTabStripPrefix(Graphics g, ZeroThemePalette pal)
        {
            _qatHitAreas.Clear();
            _appButtonRect = Rectangle.Empty;

            int x = 12;
            if (_showApplicationButton)
            {
                Size sz = TextRenderer.MeasureText(g, _applicationButtonText, Font);
                int w = Math.Max(48, sz.Width + 18);
                _appButtonRect = new Rectangle(4, 2, w, _tabHeight - 2);
                using (var brush = new SolidBrush(pal.Primary))
                {
                    g.FillRectangle(brush, _appButtonRect);
                }
                TextRenderer.DrawText(g, _applicationButtonText, Font, _appButtonRect, pal.OnPrimary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                x = _appButtonRect.Right + 8;
            }

            if (_showQuickAccessToolbar && _quickAccessItems.Count > 0)
            {
                foreach (var qItem in _quickAccessItems)
                {
                    if (qItem == null || !qItem.Visible) continue;
                    int qW = qItem.Icon != null && string.IsNullOrEmpty(qItem.Text) ? 24 : Math.Max(26, TextRenderer.MeasureText(g, qItem.Text, Font).Width + 10);
                    var qRect = new Rectangle(x, 4, qW, _tabHeight - 8);
                    _qatHitAreas.Add((qRect, qItem));
                    using (var pen = new Pen(pal.Border, 1f))
                    {
                        g.DrawRectangle(pen, qRect.X, qRect.Y, qRect.Width - 1, qRect.Height - 1);
                    }
                    if (qItem.Icon != null)
                    {
                        g.DrawImage(qItem.Icon, qRect.X + (qRect.Width - 16) / 2, qRect.Y + (qRect.Height - 16) / 2, 16, 16);
                    }
                    else
                    {
                        TextRenderer.DrawText(g, qItem.Text, Font, qRect, pal.TextPrimary,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                    }
                    x = qRect.Right + 4;
                }
                x += 6;
            }

            return x;
        }

        private bool HandleEnterpriseMouseDown(Point pt)
        {
            if (_showApplicationButton && _appButtonRect.Contains(pt))
            {
                ToggleBackstage();
                return true;
            }
            if (_showQuickAccessToolbar)
            {
                foreach (var hit in _qatHitAreas)
                {
                    if (hit.Rect.Contains(pt) && hit.Item.Enabled)
                    {
                        hit.Item.PerformClick();
                        var activePage = _selectedPageIndex >= 0 && _selectedPageIndex < _pages.Count
                            ? _pages[_selectedPageIndex]
                            : new RibbonPage("Quick Access");
                        ItemClick?.Invoke(this, new RibbonItemClickEventArgs(hit.Item, new RibbonGroup("Quick Access"), activePage));
                        return true;
                    }
                }
            }
            return false;
        }

        #endregion
    }
}
