using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroData.Core;

using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Input;
using ZeroUI.Core.Layout;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Virtualization;
using ZeroUI.WinForms.DataGrid.Repositories;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Native;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    [ToolboxItem(true)]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroGridControl.bmp")]
    [Category("ZeroUI - DataGrid")]
    [DefaultProperty("DataSource")]
    [Description("High-performance virtual DataGrid with direct Win32 DIBSection rendering")]
    [Designer("ZeroUI.WinForms.Design.Data.ZGridDesigner, ZeroUI.WinForms.Design")]
    public partial class ZGrid : Control, IAnimationFrameListener
    {
        private readonly List<ZeroColumn> _columns = new List<ZeroColumn>();

        private readonly RowIndexMap _rowIndexMap = new RowIndexMap(10000);
        private readonly GroupedRowIndexMap _groupedMap = new GroupedRowIndexMap();
        private int[] _groupColumnIndices = Array.Empty<int>();
        private readonly MemoryDIBSection _dibSection = new MemoryDIBSection();

        private IntPtr _hFont = IntPtr.Zero;
        private IntPtr _hHeaderFont = IntPtr.Zero;
        private Font? _cachedFont;

        private IZeroVirtualSource? _dataSource;
        private readonly List<GridBand> _bands = new List<GridBand>();
        private int _baseHeaderHeight = 28;
        private int _baseRowHeight = 26;
        private int _baseAutoFilterRowHeight = 26;
        private int _baseFooterHeight = 28;
        private int _baseDetailRowHeight = 140;
        private int _baseMasterDetailColumnWidth = 28;
        private int _baseCheckBoxColWidth = 34;

        private float _currentDpiScale = 1.0f;

        /// <summary>
        /// Gets the active High-DPI Per-Monitor V2 scale factor applied to this GridControl.
        /// </summary>
        [Browsable(false)]
        public float DpiScale => _currentDpiScale;

        private int _headerHeight = 28;
        private int _rowHeight = 26;
        private int _scrollX = 0;
        private int _scrollY = 0;

        // Presentation View Type (Table / CardView / TileView)
        private GridViewType _viewType = GridViewType.Table;
        private readonly GridCardLayoutManager _cardLayout = new GridCardLayoutManager();

        // High-Frequency Scroll Conflation & Adaptive Display Clock
        private int _pendingScrollDeltaY;
        private int _pendingScrollDeltaX;
        private int _idleScrollFrames;
        private volatile bool _hasPendingScroll;
        private bool _isClockSubscribed;
        private readonly Action _flushScrollConflationAction;
        private bool _enableAdaptiveHighRefresh = true;

        /// <summary>
        /// When true, enables adaptive display refresh rate synchronization and high-frequency scroll event conflation.
        /// Throttles continuous scroll events to the monitor's exact refresh rate (e.g. 60Hz, 120Hz, 144Hz, 240Hz).
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Enables adaptive display refresh rate synchronization and high-frequency scroll event conflation.")]
        public bool EnableAdaptiveHighRefresh
        {
            get => _enableAdaptiveHighRefresh;
            set => _enableAdaptiveHighRefresh = value;
        }

        [Category("View")]
        [DefaultValue(GridViewType.Table)]
        [Description("Presentation mode of the grid (Table, CardView, or TileView).")]
        public GridViewType ViewType
        {
            get => _viewType;
            set
            {
                if (_viewType != value)
                {
                    _viewType = value;
                    UpdateScrollBars();
                    Invalidate();
                }
            }
        }

        [Category("View")]
        [DefaultValue(240)]
        [Description("Width of each card in CardView mode.")]
        public int CardWidth
        {
            get => _cardLayout.CardWidth;
            set { _cardLayout.CardWidth = Math.Max(80, value); UpdateScrollBars(); Invalidate(); }
        }

        [Category("View")]
        [DefaultValue(120)]
        [Description("Height of each card in CardView mode.")]
        public int CardHeight
        {
            get => _cardLayout.CardHeight;
            set { _cardLayout.CardHeight = Math.Max(40, value); UpdateScrollBars(); Invalidate(); }
        }

        // Selection & Interaction
        private int _selectedVisualRow = -1;
        private readonly HashSet<int> _selectedVisualRows = new HashSet<int>();
        private bool _isAllSelected = false;
        private readonly HashSet<int> _deselectedVisualRows = new HashSet<int>();
        private ZeroGridSelectionMode _selectionMode = ZeroGridSelectionMode.SingleRow;
        private CellRange _selectedBlock = CellRange.Empty;
        private bool _isSelectingBlock = false;
        private bool _isResizingColumn = false;
        private int _resizingColIndex = -1;
        private int _resizeStartX = 0;
        private int _resizeStartWidth = 0;

        // CheckBox Selector Column & Drag-and-Drop Reordering
        private bool _showCheckBoxSelectorColumn = false;
        private int _checkBoxColWidth = 34;
        private int CheckBoxColWidth => _checkBoxColWidth;
        private bool _allowColumnReordering = true;
        private bool _allowColumnHiding = true;
        private bool _isDraggingColumn = false;
        private bool _isExternalColumnDrag = false;
        private int _potentialDragColIndex = -1;
        private int _dragTargetColIndex = -1;
        private bool _dragTargetIsPinnedZone = false;
        private ZeroColumn? _dragSourceColumn;
        private GridColumnDragAction _dragAction = GridColumnDragAction.None;
        private string _dragStatusText = string.Empty;
        private ColumnDragAdornerForm? _dragAdorner;
        private Point _dragStartPoint;

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Allows hiding columns by dragging headers away or into Column Chooser.")]
        public bool AllowColumnHiding
        {
            get => _allowColumnHiding;
            set => _allowColumnHiding = value;
        }

        // Auto Filter Row
        private bool _showAutoFilterRow = false;
        private int _autoFilterRowHeight = 26;
        private readonly Dictionary<int, string> _columnFilters = new Dictionary<int, string>();
        private readonly TextBox _autoFilterEditor;
        private int _editingAutoFilterCol = -1;

        // In-Place Floating Editors (Pluggable)
        private readonly TextBox _inPlaceEditor;
        private readonly ZSpinEdit _numericEditor;
        private readonly ZDateEdit _dateEditor;
        private readonly ZMaskBox _maskedEditor;
        private Control? _activeInPlaceEditor;
        private bool _isEditing = false;
        private int _editingVisualRow = -1;
        private int _editingColIndex = -1;

        // Summary Footer
        private bool _showFooter = false;
        private int _footerHeight = 28;
        private readonly Dictionary<int, string> _cachedSummaryTexts = new Dictionary<int, string>();
        private bool _summariesDirty = true;
        private System.Threading.CancellationTokenSource? _summaryCts;
        private bool _isCalculatingSummaries;

        // Visual Options & In-Place Editing
        private bool _showAlternatingRowColors = true;
        private bool _showGridLines = true;
        private bool _allowCellEditing = true;
        private bool _findHighlightMatches = true;

        // Asynchronous Sorting
        private bool _isSorting = false;
        private int _sortingColumnIndex = -1;
        private System.Threading.CancellationTokenSource? _sortCts;

        [Browsable(false)]
        public bool IsSorting => _isSorting;

        public event EventHandler? SortingStarted;
        public event EventHandler<TimeSpan>? SortingCompleted;
        public event EventHandler<CellValueChangedEventArgs>? CellValueChanged;
        public event EventHandler<CellValidatingEventArgs>? CellValidating;
        public event EventHandler<CellEditorShowingEventArgs>? CellEditorShowing;
        public event EventHandler? CellBeginEdit;
        public event EventHandler? CellEndEdit;
        public event EventHandler? SelectionChanged;
        public event EventHandler<CustomRowCellEditEventArgs>? CustomRowCellEdit;

        // Color Palettes (Win32 0x00BBGGRR format). Every value is resolved from the active
        // ZeroTheme palette tokens in UpdateTheme(), which runs from the constructor.
        private uint _headerBgColor;
        private uint _headerTextColor;
        private uint _rowBgColor;
        private uint _altRowBgColor;
        private uint _selectedBgColor;
        private uint _gridLineColor;
        private uint _cellTextColor;
        private uint _footerBgColor;
        private uint _pinnedBorderColor;
        private uint _headerSeparatorColor;
        private uint _footerTextColor;
        private uint _secondaryTextColor;
        private uint _cardBgColor;
        private uint _cardBorderColor;
        private uint _selectedTextColor;

        // Font ownership & cached metrics
        private Font? _ownedFont;
        private int _cachedFontHeight;

        // Reusable per-frame buffers
        private int[] _visibleColWidths = Array.Empty<int>();
        private readonly CellMergeRowCache _mergeCache = new CellMergeRowCache();

        public ZGrid()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.Opaque |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);

            DoubleBuffered = false; // We use our own zero-copy DIB Section
            TabStop = true;
            _ownedFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            Font = _ownedFont;

            _flushScrollConflationAction = FlushScrollConflation;
            ZeroAnimationClock.AutoSynchronizeWithDisplay();

            // Auto filter floating editor setup
            _autoFilterEditor = new TextBox
            {
                Visible = false,
                BorderStyle = BorderStyle.None,
                Font = Font
            };
            _autoFilterEditor.TextChanged += AutoFilterEditor_TextChanged;
            _autoFilterEditor.KeyDown += AutoFilterEditor_KeyDown;
            _autoFilterEditor.LostFocus += (s, e) =>
            {
                _autoFilterEditor.Visible = false;
                _editingAutoFilterCol = -1;
                Invalidate();
            };
            Controls.Add(_autoFilterEditor);

            // In-place floating editor setup
            _inPlaceEditor = new TextBox
            {
                Visible = false,
                BorderStyle = BorderStyle.None,
                Font = Font
            };
            _inPlaceEditor.KeyDown += InPlaceEditor_KeyDown;
            _inPlaceEditor.LostFocus += (s, e) => CommitEdit();
            Controls.Add(_inPlaceEditor);

            _numericEditor = new ZSpinEdit
            {
                Visible = false,
                Font = Font
            };
            _numericEditor.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) CommitEdit();
                else if (e.KeyCode == Keys.Escape) CancelEdit();
            };
            _numericEditor.LostFocus += (s, e) => CommitEdit();
            Controls.Add(_numericEditor);

            _dateEditor = new ZDateEdit
            {
                Visible = false,
                Font = Font
            };
            _dateEditor.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) CommitEdit();
                else if (e.KeyCode == Keys.Escape) CancelEdit();
            };
            _dateEditor.LostFocus += (s, e) => CommitEdit();
            Controls.Add(_dateEditor);

            _maskedEditor = new ZMaskBox
            {
                Visible = false,
                Font = Font
            };
            _maskedEditor.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) CommitEdit();
                else if (e.KeyCode == Keys.Escape) CancelEdit();
            };
            _maskedEditor.LostFocus += (s, e) => CommitEdit();
            Controls.Add(_maskedEditor);

            ZeroTheme.ThemeChanged += OnThemeChanged;
            UpdateTheme();
        }

        private static uint ToBgr(Color c) => (uint)(c.R | (c.G << 8) | (c.B << 16));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsTruthy(ReadOnlySpan<char> span)
        {
            if (span.IsEmpty) return false;
            if (span.Length == 1)
            {
                char c = span[0];
                return c == '1' || c == 't' || c == 'T' || c == 'y' || c == 'Y';
            }
            if (span.Length == 4)
            {
                return (span[0] == 't' || span[0] == 'T') &&
                       (span[1] == 'r' || span[1] == 'R') &&
                       (span[2] == 'u' || span[2] == 'U') &&
                       (span[3] == 'e' || span[3] == 'E');
            }
            if (span.Length == 3)
            {
                return (span[0] == 'y' || span[0] == 'Y') &&
                       (span[1] == 'e' || span[1] == 'E') &&
                       (span[2] == 's' || span[2] == 'S');
            }
            return false;
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            UpdateTheme();
        }

        public void UpdateTheme()
        {
            var p = ZeroTheme.Colors;
            _headerBgColor = ToBgr(p.HeaderBackground);
            _headerTextColor = ToBgr(p.TextPrimary);
            _rowBgColor = ToBgr(p.Surface);
            _altRowBgColor = ToBgr(MixColors(p.Surface, p.Hover, 0.35f));
            _selectedBgColor = ToBgr(MixColors(p.Surface, p.Primary, 0.18f));
            _gridLineColor = ToBgr(p.Border);
            _cellTextColor = ToBgr(p.TextPrimary);
            _footerBgColor = ToBgr(p.HeaderBackground);
            _pinnedBorderColor = ToBgr(p.Primary);
            _headerSeparatorColor = ToBgr(p.Border);
            _footerTextColor = ToBgr(p.TextPrimary);
            _secondaryTextColor = ToBgr(p.TextSecondary);
            _cardBgColor = ToBgr(p.CardBackground);
            _cardBorderColor = ToBgr(p.Border);
            _selectedTextColor = ToBgr(p.TextPrimary);

            _inPlaceEditor.BackColor = p.Surface;
            _inPlaceEditor.ForeColor = p.TextPrimary;

            Invalidate();
        }

        /// <summary>Linearly interpolates two opaque theme tokens (amount 0 = <paramref name="from"/>, 1 = <paramref name="to"/>).</summary>
        private static Color MixColors(Color from, Color to, float amount)
        {
            amount = Math.Max(0f, Math.Min(1f, amount));
            int r = (int)Math.Round(from.R + (to.R - from.R) * amount);
            int g = (int)Math.Round(from.G + (to.G - from.G) * amount);
            int b = (int)Math.Round(from.B + (to.B - from.B) * amount);
            return Color.FromArgb(255, r, g, b);
        }

        private void EnsureFonts()
        {
            if (_cachedFont != Font || _hFont == IntPtr.Zero)
            {
                ReleaseNativeFonts();

                Font font = Font;
                _cachedFont = font;
                _cachedFontHeight = font.Height;
                _hFont = font.ToHfont();
                using var boldFont = new Font(font, FontStyle.Bold);
                _hHeaderFont = boldFont.ToHfont();
            }
        }

        /// <summary>
        /// Gets the cached pixel height of the active grid font, refreshed only when the font changes.
        /// </summary>
        private int ActiveFontHeight
        {
            get
            {
                if (_cachedFont != Font || _cachedFontHeight <= 0)
                {
                    _cachedFontHeight = Font.Height;
                }
                return _cachedFontHeight;
            }
        }

        /// <summary>
        /// Deletes the GDI font handles. The fonts are first deselected from the memory DC (restoring the
        /// original object) so a handle is never deleted while it is still selected into a device context.
        /// </summary>
        private void ReleaseNativeFonts()
        {
            if (_hFont != IntPtr.Zero || _hHeaderFont != IntPtr.Zero)
            {
                _dibSection.DeselectFont();
            }
            if (_hFont != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_hFont);
                _hFont = IntPtr.Zero;
            }
            if (_hHeaderFont != IntPtr.Zero)
            {
                NativeMethods.DeleteObject(_hHeaderFont);
                _hHeaderFont = IntPtr.Zero;
            }
            _cachedFont = null;
            _cachedFontHeight = 0;
        }

        /// <summary>
        /// Assigns a Font allocated by this grid. The previous owned instance is disposed only once the
        /// grid itself is disposed, because in-place editors may still reference it.
        /// </summary>
        private void AdoptOwnedFont(Font font)
        {
            Font? previous = _ownedFont;
            _ownedFont = font;
            Font = font;
            if (previous != null && !ReferenceEquals(previous, font))
            {
                _retiredFonts ??= new List<Font>();
                _retiredFonts.Add(previous);
            }
        }

        private List<Font>? _retiredFonts;

        #region High-DPI Per-Monitor V2 Dynamic Scaling

        /// <summary>
        /// Scales an integer measurement based on the grid's effective DPI scale factor.
        /// </summary>
        public int ScaleDpi(int value) => ZeroDpi.Scale(value, _currentDpiScale);

        /// <summary>
        /// Applies High-DPI Per-Monitor V2 scaling to grid metrics (row heights, header heights, column widths).
        /// </summary>
        public void ApplyDpiScaling(float scaleFactor)
        {
            if (scaleFactor <= 0f) scaleFactor = 1.0f;
            float ratio = scaleFactor / _currentDpiScale;
            _currentDpiScale = scaleFactor;

            _headerHeight = Math.Max(20, (int)Math.Round(_baseHeaderHeight * scaleFactor));
            _rowHeight = Math.Max(16, (int)Math.Round(_baseRowHeight * scaleFactor));
            _autoFilterRowHeight = Math.Max(16, (int)Math.Round(_baseAutoFilterRowHeight * scaleFactor));
            _footerHeight = Math.Max(20, (int)Math.Round(_baseFooterHeight * scaleFactor));
            _detailRowHeight = Math.Max(60, (int)Math.Round(_baseDetailRowHeight * scaleFactor));
            _masterDetailColumnWidth = Math.Max(20, (int)Math.Round(_baseMasterDetailColumnWidth * scaleFactor));
            _checkBoxColWidth = Math.Max(24, (int)Math.Round(_baseCheckBoxColWidth * scaleFactor));

            if (Math.Abs(ratio - 1.0f) > 0.001f)
            {
                foreach (var col in _columns)
                {
                    col.Width = Math.Max(30, (int)Math.Round(col.Width * ratio));
                }
            }

            ReleaseNativeFonts();

            UpdateScrollBars();
            Invalidate();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            float factor = ZeroDpi.GetScaleFactor(this);
            if (Math.Abs(factor - _currentDpiScale) > 0.001f)
            {
                ApplyDpiScaling(factor);
            }
        }

        protected override void ScaleControl(SizeF factor, BoundsSpecified specified)
        {
            base.ScaleControl(factor, specified);
            float effectiveFactor = factor.Height > 0f ? factor.Height : factor.Width;
            if (effectiveFactor > 0f && Math.Abs(effectiveFactor - 1.0f) > 0.001f)
            {
                ApplyDpiScaling(_currentDpiScale * effectiveFactor);
            }
        }

        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_autoFilterEditor != null)
            {
                _autoFilterEditor.Font = Font;
            }
            if (_inPlaceEditor != null)
            {
                _inPlaceEditor.Font = Font;
            }
            ReleaseNativeFonts();
            Invalidate();
        }

        #endregion

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        public List<ZeroColumn> Columns => _columns;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroVirtualSource? DataSource
        {
            get => _dataSource;
            set => SetVirtualSourceInternal(value);
        }


        [Category("Appearance")]
        [DefaultValue(false)]
        public bool ShowFooter
        {
            get => _showFooter || HasAnySummaryColumns();
            set { _showFooter = value; InvalidateSummaries(); UpdateScrollBars(); Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(28)]
        public int FooterHeight
        {
            get => _footerHeight;
            set { _footerHeight = Math.Max(20, value); UpdateScrollBars(); Invalidate(); }
        }

        [Browsable(false)]
        public bool IsEditing => _isEditing;

        [Browsable(false)]
        public int EditingVisualRow => _editingVisualRow;

        [Browsable(false)]
        public int EditingColumnIndex => _editingColIndex;


        private GridLevelTree _levelTree = new GridLevelTree();

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public GridLevelTree LevelTree
        {
            get => _levelTree;
            set => _levelTree = value ?? new GridLevelTree();
        }

        private readonly HashSet<int> _expandedMasterRows = new HashSet<int>();
        private readonly Dictionary<int, Control> _detailControls = new Dictionary<int, Control>();
        private bool _enableMasterDetail = false;
        private bool _isUpdatingDetailLayout = false;
        private int _detailRowHeight = 140;
        private int _masterDetailColumnWidth = 28;
        private int _bandRowCount = 1;



        [Category("ZeroUI - Layout")]
        [DefaultValue(1)]
        [Description("Number of sub-rows per logical record in AdvBanded mode.")]
        public int BandRowCount
        {
            get => _bandRowCount;
            set
            {
                int next = Math.Max(1, value);
                if (_bandRowCount == next) return;
                _bandRowCount = next;
                UpdateScrollBars();
                Invalidate();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                UnwireAsyncVirtualSource();
                RemoveClockSubscribed();
                ZeroTheme.ThemeChanged -= OnThemeChanged;
                CancelAndDisposeSummaryCts();
                var sortCts = _sortCts;
                _sortCts = null;
                if (sortCts != null)
                {
                    try { sortCts.Cancel(); } catch (ObjectDisposedException) { }
                    sortCts.Dispose();
                }
                _dragAdorner?.Dispose();
                _dragAdorner = null;
                _columnChooser?.Dispose();
                _columnChooser = null;
                _autoFilterEditor.Dispose();
                _inPlaceEditor.Dispose();
                _numericEditor.Dispose();
                _dateEditor.Dispose();
                _maskedEditor.Dispose();

                // Deselect the fonts from the memory DC before deleting the HFONT handles.
                ReleaseNativeFonts();
                _dibSection.Dispose();
            }
            base.Dispose(disposing);

            if (disposing)
            {
                if (_retiredFonts != null)
                {
                    foreach (var retired in _retiredFonts) retired.Dispose();
                    _retiredFonts = null;
                }
                if (_ownedFont != null)
                {
                    _ownedFont.Dispose();
                    _ownedFont = null;
                }
            }
        }


    }

}
