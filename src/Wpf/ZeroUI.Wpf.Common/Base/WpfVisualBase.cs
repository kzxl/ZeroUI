using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Base
{
    /// <summary>
    /// Architectural base class for high-performance direct vector rendering controls (FrameworkElement / OnRender) in ZeroUI WPF.
    /// Manages theme lifecycle invalidation, memory-safe event subscription, localized skin scoping,
    /// automated ZeroAnimationClock subscriptions, and standard DrawingContext visual primitives.
    /// </summary>
    public abstract class WpfVisualBase : FrameworkElement, IZeroSkinnable
    {
        private IDisposable? _animSub;
        private IDisposable? _activityLease;
        private int _isRenderPending = 0;

        public static readonly DependencyProperty UseDefaultSkinProperty =
            DependencyProperty.Register(
                nameof(UseDefaultSkin),
                typeof(bool),
                typeof(WpfVisualBase),
                new PropertyMetadata(true, OnSkinPropertyChanged));

        public static readonly DependencyProperty CustomSkinProperty =
            DependencyProperty.Register(
                nameof(CustomSkin),
                typeof(ZeroSkin),
                typeof(WpfVisualBase),
                new PropertyMetadata(null, OnSkinPropertyChanged));

        public bool UseDefaultSkin
        {
            get => (bool)GetValue(UseDefaultSkinProperty);
            set => SetValue(UseDefaultSkinProperty, value);
        }

        public ZeroSkin? CustomSkin
        {
            get => (ZeroSkin?)GetValue(CustomSkinProperty);
            set => SetValue(CustomSkinProperty, value);
        }

        public ZeroSkin EffectiveSkin => ZeroSkinManager.ResolveSkin(this);

        /// <summary>
        /// Determines whether this visualizer automatically subscribes to ZeroAnimationClock for dynamic 60 FPS repainting.
        /// </summary>
        protected virtual bool AutoAnimate => false;

        /// <summary>
        /// Reports whether the control currently has an animation or visual transition in progress.
        /// When this returns <c>false</c> during a tick, the control detaches from the animation clock so it
        /// stops invalidating (and therefore stops waking the WPF render loop) until <see cref="WakeAnimation"/>
        /// is called. The default keeps continuous animation for backward compatibility.
        /// </summary>
        protected virtual bool IsAnimationActive => true;

        /// <summary>
        /// Gets whether this control is currently subscribed to the animation clock.
        /// </summary>
        protected bool IsAnimationSubscribed => _animSub != null;

        protected WpfVisualBase()
        {
            ClipToBounds = true;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            IsVisibleChanged += OnIsVisibleChangedInternal;
        }

        private bool _isAttached;

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (!_isAttached)
            {
                _isAttached = true;
                ZeroWpfTheme.ThemeChanged += OnThemeChangedInternal;
            }
            OnThemeChanged();

            UpdateAnimationSubscription();
            InvalidateVisual();
        }

        /// <summary>
        /// Re-attaches the animation clock after the control reported itself idle through
        /// <see cref="IsAnimationActive"/>. Call when new state requires animated repainting.
        /// </summary>
        protected void WakeAnimation()
        {
            UpdateAnimationSubscription();
        }

        /// <summary>
        /// Subscribes to the animation clock only while the control is attached, visible, auto-animated and
        /// active; otherwise releases the subscription (and its frame-activity lease).
        /// </summary>
        private void UpdateAnimationSubscription()
        {
            bool shouldAnimate = _isAttached && AutoAnimate && IsVisible && IsAnimationActive;
            if (shouldAnimate)
            {
                if (_animSub == null) SubscribeAnimationClock();
            }
            else
            {
                ReleaseAnimationClock();
            }
        }

        private void SubscribeAnimationClock()
        {
            var dispatcher = Dispatcher;
            var clockSub = ZeroAnimationClock.Subscribe((delta, frame) =>
            {
                if (dispatcher.CheckAccess())
                {
                    RunAnimationTick(delta, frame);
                }
                else if (System.Threading.Interlocked.CompareExchange(ref _isRenderPending, 1, 0) == 0)
                {
                    if (dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
                    {
                        System.Threading.Interlocked.Exchange(ref _isRenderPending, 0);
                        return;
                    }

                    dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, new Action(() =>
                    {
                        try
                        {
                            RunAnimationTick(delta, frame);
                        }
                        finally
                        {
                            System.Threading.Interlocked.Exchange(ref _isRenderPending, 0);
                        }
                    }));
                }
            });

            _activityLease = ZeroUI.Wpf.Rendering.Optimizer.ZeroWpfRenderMonitor.Instance.AcquireFrameActivity();
            _animSub = clockSub;
        }

        private void ReleaseAnimationClock()
        {
            var sub = _animSub;
            _animSub = null;
            sub?.Dispose();

            var lease = _activityLease;
            _activityLease = null;
            lease?.Dispose();

            System.Threading.Interlocked.Exchange(ref _isRenderPending, 0);
        }

        private void RunAnimationTick(double delta, long frame)
        {
            if (_animSub == null || !IsLoaded) return;

            if (!IsAnimationActive)
            {
                // Idle: detach so no further invalidations wake the render loop.
                ReleaseAnimationClock();
                return;
            }

            OnAnimationTick(delta, frame);
            InvalidateVisual();
        }

        private void OnIsVisibleChangedInternal(object sender, DependencyPropertyChangedEventArgs e)
        {
            UpdateAnimationSubscription();
        }

        /// <summary>
        /// Invoked on each animation clock tick when AutoAnimate is true. Override to advance kinematics or simulation state.
        /// </summary>
        protected virtual void OnAnimationTick(double delta, long frame)
        {
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_isAttached)
            {
                _isAttached = false;
                ZeroWpfTheme.ThemeChanged -= OnThemeChangedInternal;
            }
            ReleaseAnimationClock();
        }

        private void OnThemeChangedInternal()
        {
            if (UseDefaultSkin)
            {
                OnThemeChanged();
                InvalidateVisual();
            }
        }

        /// <summary>
        /// Applies a localized skin directly to this visualizer and invalidates the surface.
        /// </summary>
        public virtual void ApplySkin(ZeroSkin skin)
        {
            if (skin == null) throw new ArgumentNullException(nameof(skin));
            CustomSkin = skin;
            UseDefaultSkin = false;
            OnThemeChanged();
            InvalidateVisual();
        }

        /// <summary>
        /// Invoked when the active theme is modified globally or locally. Override to update local geometry, brushes, or pens.
        /// </summary>
        protected virtual void OnThemeChanged()
        {
        }

        private static void OnSkinPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is WpfVisualBase visual)
            {
                visual.OnThemeChanged();
                visual.InvalidateVisual();
            }
        }

        #region Cross-Target Text Formatting Helpers

#if NETFRAMEWORK
        protected FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double? dpi = null)
        {
            return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush);
        }
#else
        protected FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double? dpi = null)
        {
            double d = dpi ?? VisualTreeHelper.GetDpi(this).PixelsPerDip;
            return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush, d);
        }
#endif

        /// <summary>
        /// Parses a hex color string (#RRGGBB) to a WPF Color.
        /// </summary>
        protected static Color HexToColor(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Colors.White;
            hex = hex.TrimStart('#');
            if (hex.Length == 6)
            {
                byte r = byte.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
                byte g = byte.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
                byte b = byte.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
                return Color.FromRgb(r, g, b);
            }
            return Colors.White;
        }

        #endregion

        #region Shared Drawing Primitives

        /// <summary>
        /// Draws a container card box with subtle theme-aware background, border, and a header title.
        /// </summary>
        protected void DrawCardBox(DrawingContext dc, Rect bounds, string title, double? dpi = null)
        {
            DrawCardBox(dc, bounds, title, ZeroWpfTheme.BoldTypeface, ZeroWpfTheme.TextSecondary, ZeroWpfTheme.BgCard, ZeroWpfTheme.BorderPen, dpi);
        }

        /// <summary>
        /// Draws a container card box with subtle theme-aware background, border, and a header title with custom styling.
        /// </summary>
        protected void DrawCardBox(DrawingContext dc, Rect bounds, string title, Typeface titleTypeface, Brush textSecondary, Brush bgCard, Pen borderPen, double? dpi = null)
        {
            dc.DrawRoundedRectangle(bgCard, borderPen, bounds, 6, 6);
            if (!string.IsNullOrEmpty(title) && titleTypeface != null)
            {
                var titleText = CreateFormattedText(title, titleTypeface, 9.5, textSecondary, dpi);
                dc.DrawText(titleText, new Point(bounds.X + 14, bounds.Y + 10));
            }
        }

        /// <summary>
        /// Draws a standardized industrial status pill badge (e.g. NORMAL, FAULT, ACTIVE, ENERGIZED).
        /// </summary>
        protected void DrawStatusBadge(DrawingContext dc, Rect bounds, string text, Brush statusBrush, double fontSize = 10, double? dpi = null)
        {
            DrawStatusBadge(dc, bounds, text, statusBrush, ZeroWpfTheme.BoldTypeface, fontSize, dpi);
        }

        /// <summary>
        /// Draws a standardized industrial status pill badge with custom typeface and size.
        /// </summary>
        protected void DrawStatusBadge(DrawingContext dc, Rect bounds, string text, Brush statusBrush, Typeface typeface, double fontSize = 10, double? dpi = null)
        {
            Color baseCol = statusBrush is SolidColorBrush scb ? scb.Color : Color.FromRgb(34, 197, 94);
            Brush pillBg = new SolidColorBrush(Color.FromArgb(25, baseCol.R, baseCol.G, baseCol.B));
            Pen pillBorder = new Pen(statusBrush, 1);
            dc.DrawRoundedRectangle(pillBg, pillBorder, bounds, 4, 4);

            if (!string.IsNullOrEmpty(text) && typeface != null)
            {
                var formatted = CreateFormattedText(text, typeface, fontSize, statusBrush, dpi);
                dc.DrawText(formatted, new Point(bounds.X + (bounds.Width - formatted.Width) / 2, bounds.Y + (bounds.Height - formatted.Height) / 2));
            }
        }

        /// <summary>
        /// Draws a KPI summary cell with a secondary small label and a prominent value.
        /// </summary>
        protected void DrawKpiCell(DrawingContext dc, Rect bounds, string label, string value, Brush valueBrush, double? dpi = null)
        {
            DrawKpiCell(dc, bounds, label, value, valueBrush, ZeroWpfTheme.RegularTypeface, ZeroWpfTheme.BoldTypeface, ZeroWpfTheme.TextSecondary, dpi);
        }

        /// <summary>
        /// Draws a KPI summary cell with a secondary small label and a prominent value with custom typography.
        /// </summary>
        protected void DrawKpiCell(DrawingContext dc, Rect bounds, string label, string value, Brush valueBrush, Typeface labelTypeface, Typeface valueTypeface, Brush textSecondary, double? dpi = null)
        {
            if (!string.IsNullOrEmpty(label) && labelTypeface != null)
            {
                var lText = CreateFormattedText(label, labelTypeface, 9.5, textSecondary, dpi);
                dc.DrawText(lText, new Point(bounds.X + 12, bounds.Y + 6));
            }
            if (!string.IsNullOrEmpty(value) && valueTypeface != null)
            {
                var vText = CreateFormattedText(value, valueTypeface, 12.5, valueBrush, dpi);
                dc.DrawText(vText, new Point(bounds.X + 12, bounds.Y + 22));
            }
        }

        /// <summary>
        /// Draws a two-column key-value data row aligned across a card panel.
        /// </summary>
        protected void DrawDataRow(DrawingContext dc, double left, double right, double y, string label, string value, Brush? labelBrush = null, Brush? valBrush = null, double? dpi = null)
        {
            DrawDataRow(dc, left, right, y, label, value, ZeroWpfTheme.RegularTypeface, ZeroWpfTheme.BoldTypeface, labelBrush ?? ZeroWpfTheme.TextSecondary, valBrush ?? ZeroWpfTheme.TextPrimary, dpi);
        }

        /// <summary>
        /// Draws a two-column key-value data row aligned across a card panel with custom typography.
        /// </summary>
        protected void DrawDataRow(DrawingContext dc, double left, double right, double y, string label, string value, Typeface regTypeface, Typeface boldTypeface, Brush labelBrush, Brush valBrush, double? dpi = null)
        {
            if (!string.IsNullOrEmpty(label) && regTypeface != null)
            {
                var lText = CreateFormattedText(label, regTypeface, 10, labelBrush, dpi);
                dc.DrawText(lText, new Point(left, y));
            }
            if (!string.IsNullOrEmpty(value) && boldTypeface != null)
            {
                var vText = CreateFormattedText(value, boldTypeface, 10.5, valBrush, dpi);
                dc.DrawText(vText, new Point(right - vText.Width, y));
            }
        }

        #endregion
    }

    /// <summary>
    /// Obsolete alias for <see cref="WpfVisualBase"/> to maintain backward compatibility.
    /// </summary>
    [Obsolete("Use WpfVisualBase instead.")]
    public abstract class ZeroWpfVisualBase : WpfVisualBase
    {
    }
}

