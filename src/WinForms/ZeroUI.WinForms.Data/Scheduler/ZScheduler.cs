using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Editors;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Data
{
    /// <summary>
    /// Full-featured custom-painted scheduler control supporting Day, Week, WorkWeek, Month, and Agenda views,
    /// recurrence expansion, resource grouping, CRUD operations, drag move, resize, and reminder checks.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Data")]
    [ToolboxBitmap(typeof(MonthCalendar))]
    public partial class ZScheduler : Control
    {
        private readonly List<SchedulerEvent> _internalEvents = new List<SchedulerEvent>();
        private readonly List<SchedulerResource> _resources = new List<SchedulerResource>();
        private readonly List<(Rectangle Bounds, SchedulerEvent Event)> _eventHitBoxes = new List<(Rectangle, SchedulerEvent)>();
        private IEnumerable<SchedulerEvent>? _eventSource;
        private SchedulerView _activeView = SchedulerView.Month;
        private DateTime _currentDate = DateTime.Today;
        private SchedulerEvent? _selectedEvent;
        private readonly VScrollBar _vScrollBar;
        private readonly EventHandler _themeHandler;
        private bool _draggingEvent;
        private bool _resizingEvent;
        private Point _dragStart;
        private DateTime _dragOriginalStart;
        private DateTime _dragOriginalEnd;

        public event EventHandler<SchedulerEventArgs>? EventCreated;
        public event EventHandler<SchedulerEventArgs>? EventModified;
        public event EventHandler<SchedulerEventArgs>? EventDeleted;
        public event EventHandler<SchedulerEventArgs>? EventDoubleClicked;
        public event EventHandler<SchedulerReminderInfo>? ReminderTriggered;
        public event EventHandler<DateChangedEventArgs>? DateChanged;

        [Category("ZeroUI")]
        public IEnumerable<SchedulerEvent>? EventSource
        {
            get => _eventSource ?? _internalEvents;
            set { _eventSource = value; Invalidate(); }
        }

        [Browsable(false)]
        public List<SchedulerResource> Resources => _resources;

        [Category("ZeroUI")]
        [DefaultValue(false)]
        public bool GroupByResource { get; set; }

        [Browsable(false)]
        public SchedulerEvent? SelectedEvent
        {
            get => _selectedEvent;
            set { _selectedEvent = value; Invalidate(); }
        }

        [Category("ZeroUI")]
        public SchedulerView ActiveView
        {
            get => _activeView;
            set { _activeView = value; Invalidate(); }
        }

        [Category("ZeroUI")]
        public DateTime CurrentDate
        {
            get => _currentDate;
            set
            {
                if (_currentDate != value)
                {
                    var old = _currentDate;
                    _currentDate = value;
                    DateChanged?.Invoke(this, new DateChangedEventArgs(old, value));
                    Invalidate();
                }
            }
        }

        [Category("ZeroUI")]
        public DayOfWeek FirstDayOfWeek { get; set; } = DayOfWeek.Sunday;
        [Category("ZeroUI")]
        public TimeSpan WorkDayStart { get; set; } = TimeSpan.FromHours(8);
        [Category("ZeroUI")]
        public TimeSpan WorkDayEnd { get; set; } = TimeSpan.FromHours(17);
        [Category("ZeroUI")]
        public bool AllowCreate { get; set; } = true;
        [Category("ZeroUI")]
        public bool AllowEdit { get; set; } = true;
        [Category("ZeroUI")]
        public bool AllowDragDrop { get; set; } = true;
        [Category("ZeroUI")]
        public bool AllowResize { get; set; } = true;
        [Category("ZeroUI")]
        public bool ShowNavigationBar { get; set; } = true;
        [Category("ZeroUI")]
        public bool ShowAllDayArea { get; set; } = true;
        [Category("ZeroUI")]
        public bool HighlightCurrentTime { get; set; } = true;

        [Browsable(false)]
        public Func<SchedulerEvent, Color>? EventColorResolver { get; set; }

        public ZScheduler()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(760, 480);
            _vScrollBar = new VScrollBar { Visible = false };
            _vScrollBar.Scroll += (s, e) => Invalidate();
            Controls.Add(_vScrollBar);
            _themeHandler = (s, e) => { if (!IsDisposed) Invalidate(); };
            ZeroTheme.ThemeChanged += _themeHandler;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_vScrollBar != null && !_vScrollBar.IsDisposed)
            {
                _vScrollBar.Location = new Point(Width - _vScrollBar.Width, ShowNavigationBar ? 40 : 0);
                _vScrollBar.Height = Math.Max(0, Height - (ShowNavigationBar ? 40 : 0));
            }
        }

        public void NavigateToday() => CurrentDate = DateTime.Today;
        public void NavigateNext() => CurrentDate = _activeView == SchedulerView.Month ? CurrentDate.AddMonths(1) : CurrentDate.AddDays(_activeView == SchedulerView.Week || _activeView == SchedulerView.WorkWeek ? 7 : 1);
        public void NavigatePrevious() => CurrentDate = _activeView == SchedulerView.Month ? CurrentDate.AddMonths(-1) : CurrentDate.AddDays(_activeView == SchedulerView.Week || _activeView == SchedulerView.WorkWeek ? -7 : -1);

        public (DateTime Start, DateTime End) GetVisibleDateRange()
        {
            return _activeView switch
            {
                SchedulerView.Day => (_currentDate.Date, _currentDate.Date.AddDays(1)),
                SchedulerView.WorkWeek => (_currentDate.Date.AddDays(-((int)_currentDate.DayOfWeek == 0 ? 6 : (int)_currentDate.DayOfWeek - 1)), _currentDate.Date.AddDays(5)),
                SchedulerView.Week => (_currentDate.Date.AddDays(-(7 + (_currentDate.DayOfWeek - FirstDayOfWeek)) % 7), _currentDate.Date.AddDays(-(7 + (_currentDate.DayOfWeek - FirstDayOfWeek)) % 7 + 7)),
                SchedulerView.Agenda => (_currentDate.Date, _currentDate.Date.AddDays(30)),
                _ => (new DateTime(_currentDate.Year, _currentDate.Month, 1).AddDays(-7), new DateTime(_currentDate.Year, _currentDate.Month, 1).AddMonths(1).AddDays(14))
            };
        }

        public IReadOnlyList<SchedulerEvent> GetVisibleOccurrences()
        {
            var (start, end) = GetVisibleDateRange();
            return SchedulerRecurrenceEngine.ExpandOccurrences(EventSource, start, end);
        }

        public SchedulerEvent CreateEvent(string subject, DateTime start, DateTime end, string? resourceId = null)
        {
            var evt = new SchedulerEvent
            {
                Subject = subject ?? "New Appointment",
                Start = start,
                End = end > start ? end : start.AddHours(1),
                ResourceId = resourceId
            };
            EnsureMutableList().Add(evt);
            _selectedEvent = evt;
            EventCreated?.Invoke(this, new SchedulerEventArgs(evt));
            Invalidate();
            return evt;
        }

        public bool UpdateEvent(SchedulerEvent evt)
        {
            if (evt == null) return false;
            EventModified?.Invoke(this, new SchedulerEventArgs(evt));
            Invalidate();
            return true;
        }

        public bool DeleteEvent(SchedulerEvent evt)
        {
            if (evt == null) return false;
            bool removed = EnsureMutableList().Remove(evt);
            if (!removed && evt.SeriesId != null)
            {
                removed = EnsureMutableList().RemoveAll(x => x.Id == evt.SeriesId) > 0;
            }
            if (removed)
            {
                if (ReferenceEquals(_selectedEvent, evt)) _selectedEvent = null;
                EventDeleted?.Invoke(this, new SchedulerEventArgs(evt));
                Invalidate();
            }
            return removed;
        }

        public bool MoveEvent(SchedulerEvent evt, DateTime newStart, string? newResourceId = null)
        {
            if (evt == null || !AllowEdit) return false;
            TimeSpan dur = evt.End > evt.Start ? evt.End - evt.Start : TimeSpan.FromHours(1);
            evt.Start = newStart;
            evt.End = newStart + dur;
            if (newResourceId != null) evt.ResourceId = newResourceId;
            EventModified?.Invoke(this, new SchedulerEventArgs(evt));
            Invalidate();
            return true;
        }

        public bool ResizeEvent(SchedulerEvent evt, DateTime newEnd)
        {
            if (evt == null || !AllowEdit || newEnd <= evt.Start) return false;
            evt.End = newEnd;
            EventModified?.Invoke(this, new SchedulerEventArgs(evt));
            Invalidate();
            return true;
        }

        public IReadOnlyList<SchedulerReminderInfo> CheckDueReminders(DateTime now)
        {
            var due = SchedulerLayoutHelper.GetDueReminders(GetVisibleOccurrences(), now);
            foreach (var r in due)
                ReminderTriggered?.Invoke(this, r);
            return due;
        }

        private List<SchedulerEvent> EnsureMutableList()
        {
            if (_eventSource is List<SchedulerEvent> list) return list;
            if (_eventSource != null)
            {
                _internalEvents.Clear();
                _internalEvents.AddRange(_eventSource);
                _eventSource = _internalEvents;
            }
            return _internalEvents;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            var hit = HitTestEvent(e.Location);
            if (hit.Event != null)
            {
                _selectedEvent = hit.Event;
                if (e.Clicks == 2)
                {
                    EventDoubleClicked?.Invoke(this, new SchedulerEventArgs(hit.Event));
                }
                else if (AllowEdit)
                {
                    _dragStart = e.Location;
                    _dragOriginalStart = hit.Event.Start;
                    _dragOriginalEnd = hit.Event.End;
                    if (AllowResize && e.Y >= hit.Bounds.Bottom - 6)
                        _resizingEvent = true;
                    else if (AllowDragDrop)
                        _draggingEvent = true;
                }
                Invalidate();
            }
            else if (e.Clicks == 2 && AllowCreate)
            {
                CreateEvent("New Event", _currentDate.Date.AddHours(9), _currentDate.Date.AddHours(10));
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_selectedEvent != null && (_draggingEvent || _resizingEvent))
            {
                int dy = e.Y - _dragStart.Y;
                if (Math.Abs(dy) >= 8)
                {
                    int deltaHours = dy / 24;
                    if (_resizingEvent && _dragOriginalEnd.AddHours(deltaHours) > _dragOriginalStart)
                        ResizeEvent(_selectedEvent, _dragOriginalEnd.AddHours(deltaHours));
                    else if (_draggingEvent)
                        MoveEvent(_selectedEvent, _dragOriginalStart.AddHours(deltaHours));
                }
            }
            _draggingEvent = false;
            _resizingEvent = false;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Delete && AllowEdit && _selectedEvent != null)
            {
                DeleteEvent(_selectedEvent);
                e.Handled = true;
            }
        }

        private (Rectangle Bounds, SchedulerEvent? Event) HitTestEvent(Point pt)
        {
            for (int i = _eventHitBoxes.Count - 1; i >= 0; i--)
            {
                if (_eventHitBoxes[i].Bounds.Contains(pt))
                    return _eventHitBoxes[i];
            }
            return (Rectangle.Empty, null);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (IsDisposed) return;
            var g = e.Graphics;
            var p = ZeroTheme.Palette;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            _eventHitBoxes.Clear();

            using (var backBrush = new SolidBrush(p.Background))
                g.FillRectangle(backBrush, ClientRectangle);

            int yOffset = 0;
            if (ShowNavigationBar)
            {
                yOffset = 40;
                DrawNavigationBar(g, p);
            }

            var viewRect = new Rectangle(0, yOffset, Math.Max(1, Width - (_vScrollBar.Visible ? _vScrollBar.Width : 0)), Math.Max(1, Height - yOffset));
            var occurrences = GetVisibleOccurrences();

            switch (ActiveView)
            {
                case SchedulerView.Month:
                    DrawMonthView(g, viewRect, occurrences, p);
                    break;
                case SchedulerView.Agenda:
                    DrawAgendaView(g, viewRect, occurrences, p);
                    break;
                default:
                    DrawColumnsView(g, viewRect, occurrences, p);
                    break;
            }
        }

        private void DrawNavigationBar(Graphics g, ZeroThemePalette p)
        {
            var rect = new Rectangle(0, 0, Width, 40);
            using (var brush = new SolidBrush(p.Surface))
            using (var borderPen = new Pen(p.Border))
            {
                g.FillRectangle(brush, rect);
                g.DrawLine(borderPen, 0, 39, Width, 39);
            }

            string caption = $"{_currentDate:MMMM yyyy} ({_activeView})";
            using (var font = ZeroFontCache.Get(11.5f, FontStyle.Bold))
            {
                TextRenderer.DrawText(g, caption, font, new Rectangle(12, 0, Math.Max(100, Width - 24), 40), p.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private void DrawMonthView(Graphics g, Rectangle rect, IReadOnlyList<SchedulerEvent> events, ZeroThemePalette p)
        {
            DateTime first = new DateTime(_currentDate.Year, _currentDate.Month, 1);
            int offset = (7 + (first.DayOfWeek - FirstDayOfWeek)) % 7;
            DateTime gridStart = first.AddDays(-offset);

            int cellW = Math.Max(1, rect.Width / 7);
            int cellH = Math.Max(1, rect.Height / 6);

            using (var borderPen = new Pen(p.Border))
            using (var font = ZeroFontCache.Get(8.5f, FontStyle.Regular))
            {
                for (int r = 0; r < 6; r++)
                {
                    for (int c = 0; c < 7; c++)
                    {
                        DateTime day = gridStart.AddDays(r * 7 + c);
                        var cellRect = new Rectangle(rect.X + c * cellW, rect.Y + r * cellH, cellW, cellH);
                        g.DrawRectangle(borderPen, cellRect);

                        Color dayColor = day.Month == _currentDate.Month ? p.TextPrimary : p.TextSecondary;
                        TextRenderer.DrawText(g, day.Day.ToString(), font, new Rectangle(cellRect.X + 4, cellRect.Y + 2, 28, 16), dayColor, TextFormatFlags.Left);

                        int ey = cellRect.Y + 20;
                        foreach (var ev in SchedulerLayoutHelper.GetEventsForDate(events, day))
                        {
                            if (ey + 18 > cellRect.Bottom) break;
                            var evRect = new Rectangle(cellRect.X + 3, ey, Math.Max(10, cellW - 6), 16);
                            DrawEventPill(g, evRect, ev, p, font);
                            ey += 18;
                        }
                    }
                }
            }
        }

        private void DrawColumnsView(Graphics g, Rectangle rect, IReadOnlyList<SchedulerEvent> events, ZeroThemePalette p)
        {
            int colCount = GroupByResource && _resources.Count > 0 ? _resources.Count : (_activeView == SchedulerView.Day ? 1 : (_activeView == SchedulerView.WorkWeek ? 5 : 7));
            int colW = Math.Max(40, rect.Width / Math.Max(1, colCount));
            int headerH = 26;

            using (var borderPen = new Pen(p.Border))
            using (var hdrBrush = new SolidBrush(p.SurfaceElevated))
            using (var font = ZeroFontCache.Get(8.5f, FontStyle.Regular))
            {
                g.FillRectangle(hdrBrush, rect.X, rect.Y, rect.Width, headerH);
                for (int c = 0; c < colCount; c++)
                {
                    int x = rect.X + c * colW;
                    g.DrawLine(borderPen, x, rect.Y, x, rect.Bottom);

                    string colTitle;
                    IReadOnlyList<SchedulerEvent> colEvents;
                    if (GroupByResource && _resources.Count > 0)
                    {
                        colTitle = _resources[c].Name;
                        colEvents = SchedulerLayoutHelper.FilterByResource(events, _resources[c].Id);
                    }
                    else
                    {
                        DateTime colDate = _currentDate.Date.AddDays(c);
                        colTitle = colDate.ToString("ddd dd");
                        colEvents = SchedulerLayoutHelper.GetEventsForDate(events, colDate);
                    }

                    TextRenderer.DrawText(g, colTitle, font, new Rectangle(x + 4, rect.Y, colW - 8, headerH), p.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                    int ey = rect.Y + headerH + 6;
                    foreach (var ev in colEvents)
                    {
                        if (ey + 22 > rect.Bottom) break;
                        var evRect = new Rectangle(x + 4, ey, Math.Max(12, colW - 8), 22);
                        DrawEventPill(g, evRect, ev, p, font);
                        ey += 26;
                    }
                }
            }
        }

        private void DrawAgendaView(Graphics g, Rectangle rect, IReadOnlyList<SchedulerEvent> events, ZeroThemePalette p)
        {
            using (var font = ZeroFontCache.Get(9f, FontStyle.Regular))
            {
                int y = rect.Y + 8;
                foreach (var ev in events)
                {
                    if (y + 28 > rect.Bottom) break;
                    var rowRect = new Rectangle(rect.X + 8, y, Math.Max(20, rect.Width - 16), 24);
                    DrawEventPill(g, rowRect, ev, p, font, includeTime: true);
                    y += 28;
                }
            }
        }

        private void DrawEventPill(Graphics g, Rectangle rect, SchedulerEvent ev, ZeroThemePalette p, Font font, bool includeTime = false)
        {
            _eventHitBoxes.Add((rect, ev));
            Color bg = EventColorResolver != null ? EventColorResolver(ev) : (ReferenceEquals(_selectedEvent, ev) ? p.Primary : p.Info);
            using (var brush = new SolidBrush(bg))
            {
                g.FillRectangle(brush, rect);
            }
            string text = includeTime ? $"{ev.Start:MMM dd HH:mm}  {ev.Subject}" : ev.Subject;
            TextRenderer.DrawText(g, text, font, rect, p.OnPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= _themeHandler;
            }
            base.Dispose(disposing);
        }
    }
}
