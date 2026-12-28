using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Data
{
    /// <summary>
    /// Full-featured custom-rendered scheduler control for WPF supporting Day, Week, WorkWeek, Month, and Agenda views,
    /// recurrence expansion, resource grouping, CRUD operations, drag/resize, and reminders.
    /// </summary>
    public class ZScheduler : FrameworkElement
    {
        public static readonly DependencyProperty EventSourceProperty = DependencyProperty.Register(
            nameof(EventSource), typeof(IEnumerable<SchedulerEvent>), typeof(ZScheduler),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ActiveViewProperty = DependencyProperty.Register(
            nameof(ActiveView), typeof(SchedulerView), typeof(ZScheduler),
            new FrameworkPropertyMetadata(SchedulerView.Month, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty CurrentDateProperty = DependencyProperty.Register(
            nameof(CurrentDate), typeof(DateTime), typeof(ZScheduler),
            new FrameworkPropertyMetadata(DateTime.Today, FrameworkPropertyMetadataOptions.AffectsRender, OnCurrentDateChanged));

        public static readonly DependencyProperty FirstDayOfWeekProperty = DependencyProperty.Register(
            nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(ZScheduler),
            new FrameworkPropertyMetadata(DayOfWeek.Sunday, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty WorkDayStartProperty = DependencyProperty.Register(
            nameof(WorkDayStart), typeof(TimeSpan), typeof(ZScheduler),
            new FrameworkPropertyMetadata(TimeSpan.FromHours(8), FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty WorkDayEndProperty = DependencyProperty.Register(
            nameof(WorkDayEnd), typeof(TimeSpan), typeof(ZScheduler),
            new FrameworkPropertyMetadata(TimeSpan.FromHours(17), FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty AllowCreateProperty = DependencyProperty.Register(
            nameof(AllowCreate), typeof(bool), typeof(ZScheduler), new PropertyMetadata(true));

        public static readonly DependencyProperty AllowEditProperty = DependencyProperty.Register(
            nameof(AllowEdit), typeof(bool), typeof(ZScheduler), new PropertyMetadata(true));

        public static readonly DependencyProperty ShowNavigationBarProperty = DependencyProperty.Register(
            nameof(ShowNavigationBar), typeof(bool), typeof(ZScheduler),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

        private readonly List<SchedulerEvent> _internalEvents = new List<SchedulerEvent>();
        private readonly List<SchedulerResource> _resources = new List<SchedulerResource>();
        private readonly List<(Rect Bounds, SchedulerEvent Event)> _eventHitBoxes = new List<(Rect, SchedulerEvent)>();
        private SchedulerEvent? _selectedEvent;

        public IEnumerable<SchedulerEvent>? EventSource
        {
            get => (IEnumerable<SchedulerEvent>?)GetValue(EventSourceProperty) ?? _internalEvents;
            set => SetValue(EventSourceProperty, value);
        }

        public List<SchedulerResource> Resources => _resources;
        public bool GroupByResource { get; set; }
        public bool AllowDragDrop { get; set; } = true;
        public bool AllowResize { get; set; } = true;

        public SchedulerEvent? SelectedEvent
        {
            get => _selectedEvent;
            set { _selectedEvent = value; InvalidateVisual(); }
        }

        public SchedulerView ActiveView
        {
            get => (SchedulerView)GetValue(ActiveViewProperty);
            set => SetValue(ActiveViewProperty, value);
        }

        public DateTime CurrentDate
        {
            get => (DateTime)GetValue(CurrentDateProperty);
            set => SetValue(CurrentDateProperty, value);
        }

        public DayOfWeek FirstDayOfWeek
        {
            get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
            set => SetValue(FirstDayOfWeekProperty, value);
        }

        public TimeSpan WorkDayStart
        {
            get => (TimeSpan)GetValue(WorkDayStartProperty);
            set => SetValue(WorkDayStartProperty, value);
        }

        public TimeSpan WorkDayEnd
        {
            get => (TimeSpan)GetValue(WorkDayEndProperty);
            set => SetValue(WorkDayEndProperty, value);
        }

        public bool AllowCreate
        {
            get => (bool)GetValue(AllowCreateProperty);
            set => SetValue(AllowCreateProperty, value);
        }

        public bool AllowEdit
        {
            get => (bool)GetValue(AllowEditProperty);
            set => SetValue(AllowEditProperty, value);
        }

        public bool ShowNavigationBar
        {
            get => (bool)GetValue(ShowNavigationBarProperty);
            set => SetValue(ShowNavigationBarProperty, value);
        }

        public Func<SchedulerEvent, Color>? EventColorResolver { get; set; }

        public event EventHandler<SchedulerEventArgs>? EventCreated;
        public event EventHandler<SchedulerEventArgs>? EventModified;
        public event EventHandler<SchedulerEventArgs>? EventDeleted;
        public event EventHandler<SchedulerEventArgs>? EventDoubleClicked;
        public event EventHandler<SchedulerReminderInfo>? ReminderTriggered;
        public event EventHandler<DateChangedEventArgs>? DateChanged;

        private static void OnCurrentDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ZScheduler scheduler && e.OldValue is DateTime oldDate && e.NewValue is DateTime newDate)
            {
                scheduler.DateChanged?.Invoke(scheduler, new DateChangedEventArgs(oldDate, newDate));
            }
        }

        public ZScheduler()
        {
            Focusable = true;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            ClipToBounds = true;
        }

        private void OnLoaded(object sender, RoutedEventArgs e) => ZeroWpfTheme.ThemeChanged += OnThemeChanged;
        private void OnUnloaded(object sender, RoutedEventArgs e) => ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        private void OnThemeChanged() => InvalidateVisual();

        public void NavigateToday() => CurrentDate = DateTime.Today;
        public void NavigateNext() => CurrentDate = ActiveView == SchedulerView.Month ? CurrentDate.AddMonths(1) : CurrentDate.AddDays(ActiveView == SchedulerView.Week || ActiveView == SchedulerView.WorkWeek ? 7 : 1);
        public void NavigatePrevious() => CurrentDate = ActiveView == SchedulerView.Month ? CurrentDate.AddMonths(-1) : CurrentDate.AddDays(ActiveView == SchedulerView.Week || ActiveView == SchedulerView.WorkWeek ? -7 : -1);

        public (DateTime Start, DateTime End) GetVisibleDateRange()
        {
            return ActiveView switch
            {
                SchedulerView.Day => (CurrentDate.Date, CurrentDate.Date.AddDays(1)),
                SchedulerView.WorkWeek => (CurrentDate.Date.AddDays(-((int)CurrentDate.DayOfWeek == 0 ? 6 : (int)CurrentDate.DayOfWeek - 1)), CurrentDate.Date.AddDays(5)),
                SchedulerView.Week => (CurrentDate.Date.AddDays(-(7 + (CurrentDate.DayOfWeek - FirstDayOfWeek)) % 7), CurrentDate.Date.AddDays(-(7 + (CurrentDate.DayOfWeek - FirstDayOfWeek)) % 7 + 7)),
                SchedulerView.Agenda => (CurrentDate.Date, CurrentDate.Date.AddDays(30)),
                _ => (new DateTime(CurrentDate.Year, CurrentDate.Month, 1).AddDays(-7), new DateTime(CurrentDate.Year, CurrentDate.Month, 1).AddMonths(1).AddDays(14))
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
            InvalidateVisual();
            return evt;
        }

        public bool UpdateEvent(SchedulerEvent evt)
        {
            if (evt == null) return false;
            EventModified?.Invoke(this, new SchedulerEventArgs(evt));
            InvalidateVisual();
            return true;
        }

        public bool DeleteEvent(SchedulerEvent evt)
        {
            if (evt == null) return false;
            bool removed = EnsureMutableList().Remove(evt);
            if (!removed && evt.SeriesId != null)
                removed = EnsureMutableList().RemoveAll(x => x.Id == evt.SeriesId) > 0;
            if (removed)
            {
                if (ReferenceEquals(_selectedEvent, evt)) _selectedEvent = null;
                EventDeleted?.Invoke(this, new SchedulerEventArgs(evt));
                InvalidateVisual();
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
            InvalidateVisual();
            return true;
        }

        public bool ResizeEvent(SchedulerEvent evt, DateTime newEnd)
        {
            if (evt == null || !AllowEdit || newEnd <= evt.Start) return false;
            evt.End = newEnd;
            EventModified?.Invoke(this, new SchedulerEventArgs(evt));
            InvalidateVisual();
            return true;
        }

        public IReadOnlyList<SchedulerReminderInfo> CheckDueReminders(DateTime now)
        {
            var due = SchedulerLayoutHelper.GetDueReminders(GetVisibleOccurrences(), now);
            foreach (var r in due) ReminderTriggered?.Invoke(this, r);
            return due;
        }

        private List<SchedulerEvent> EnsureMutableList()
        {
            var existing = (IEnumerable<SchedulerEvent>?)GetValue(EventSourceProperty);
            if (existing is List<SchedulerEvent> list) return list;
            if (existing != null)
            {
                _internalEvents.Clear();
                _internalEvents.AddRange(existing);
                SetValue(EventSourceProperty, _internalEvents);
            }
            return _internalEvents;
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            Point pt = e.GetPosition(this);
            for (int i = _eventHitBoxes.Count - 1; i >= 0; i--)
            {
                if (_eventHitBoxes[i].Bounds.Contains(pt))
                {
                    _selectedEvent = _eventHitBoxes[i].Event;
                    if (e.ClickCount == 2)
                        EventDoubleClicked?.Invoke(this, new SchedulerEventArgs(_selectedEvent));
                    InvalidateVisual();
                    return;
                }
            }
            if (e.ClickCount == 2 && AllowCreate)
            {
                CreateEvent("New Event", CurrentDate.Date.AddHours(9), CurrentDate.Date.AddHours(10));
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Delete && AllowEdit && _selectedEvent != null)
            {
                DeleteEvent(_selectedEvent);
                e.Handled = true;
            }
        }

#if NETFRAMEWORK
        private static FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double pixelsPerDip = 1.0)
            => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush);
#else
        private static FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double pixelsPerDip = 1.0)
            => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush, pixelsPerDip);
#endif

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            _eventHitBoxes.Clear();
            dc.DrawRectangle(ZeroWpfTheme.BgPrimary, null, new Rect(0, 0, ActualWidth, ActualHeight));

#if NETFRAMEWORK
            double dpi = 1.0;
#else
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
#endif

            double yOffset = 0;
            if (ShowNavigationBar)
            {
                yOffset = 40;
                dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(0, 0, ActualWidth, yOffset));
                dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, yOffset - 1), new Point(ActualWidth, yOffset - 1));
                var hdrFt = CreateFormattedText($"{CurrentDate:MMMM yyyy} ({ActiveView})", ZeroWpfTheme.BoldTypeface, 14.0, ZeroWpfTheme.TextPrimary, dpi);
                dc.DrawText(hdrFt, new Point(12, 10));
            }

            var viewRect = new Rect(0, yOffset, ActualWidth, Math.Max(0, ActualHeight - yOffset));
            var occurrences = GetVisibleOccurrences();

            if (ActiveView == SchedulerView.Month)
                DrawMonthView(dc, viewRect, occurrences, dpi);
            else if (ActiveView == SchedulerView.Agenda)
                DrawAgendaView(dc, viewRect, occurrences, dpi);
            else
                DrawColumnsView(dc, viewRect, occurrences, dpi);
        }

        private void DrawMonthView(DrawingContext dc, Rect rect, IReadOnlyList<SchedulerEvent> events, double dpi)
        {
            DateTime first = new DateTime(CurrentDate.Year, CurrentDate.Month, 1);
            int offset = (7 + (first.DayOfWeek - FirstDayOfWeek)) % 7;
            DateTime gridStart = first.AddDays(-offset);
            double cellW = rect.Width / 7.0;
            double cellH = rect.Height / 6.0;

            for (int r = 0; r < 6; r++)
            {
                for (int c = 0; c < 7; c++)
                {
                    DateTime day = gridStart.AddDays(r * 7 + c);
                    var cellRect = new Rect(rect.X + c * cellW, rect.Y + r * cellH, cellW, cellH);
                    dc.DrawRectangle(null, ZeroWpfTheme.BorderPen, cellRect);

                    var dayBrush = day.Month == CurrentDate.Month ? ZeroWpfTheme.TextPrimary : ZeroWpfTheme.TextSecondary;
                    dc.DrawText(CreateFormattedText(day.Day.ToString(), ZeroWpfTheme.RegularTypeface, 11.0, dayBrush, dpi),
                        new Point(cellRect.X + 4, cellRect.Y + 2));

                    double ey = cellRect.Y + 18;
                    foreach (var ev in SchedulerLayoutHelper.GetEventsForDate(events, day))
                    {
                        if (ey + 18 > cellRect.Bottom) break;
                        DrawEventPill(dc, new Rect(cellRect.X + 3, ey, Math.Max(10, cellW - 6), 16), ev, dpi, false);
                        ey += 18;
                    }
                }
            }
        }

        private void DrawColumnsView(DrawingContext dc, Rect rect, IReadOnlyList<SchedulerEvent> events, double dpi)
        {
            int colCount = GroupByResource && _resources.Count > 0 ? _resources.Count : (ActiveView == SchedulerView.Day ? 1 : (ActiveView == SchedulerView.WorkWeek ? 5 : 7));
            double colW = rect.Width / Math.Max(1, colCount);
            double headerH = 26;
            dc.DrawRectangle(ZeroWpfTheme.BgInput, null, new Rect(rect.X, rect.Y, rect.Width, headerH));

            for (int c = 0; c < colCount; c++)
            {
                double x = rect.X + c * colW;
                dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(x, rect.Y), new Point(x, rect.Bottom));

                string title;
                IReadOnlyList<SchedulerEvent> colEvents;
                if (GroupByResource && _resources.Count > 0)
                {
                    title = _resources[c].Name;
                    colEvents = SchedulerLayoutHelper.FilterByResource(events, _resources[c].Id);
                }
                else
                {
                    DateTime colDate = CurrentDate.Date.AddDays(c);
                    title = colDate.ToString("ddd dd");
                    colEvents = SchedulerLayoutHelper.GetEventsForDate(events, colDate);
                }

                dc.DrawText(CreateFormattedText(title, ZeroWpfTheme.BoldTypeface, 11.5, ZeroWpfTheme.TextPrimary, dpi), new Point(x + 8, rect.Y + 5));
                double ey = rect.Y + headerH + 6;
                foreach (var ev in colEvents)
                {
                    if (ey + 22 > rect.Bottom) break;
                    DrawEventPill(dc, new Rect(x + 4, ey, Math.Max(12, colW - 8), 22), ev, dpi, false);
                    ey += 26;
                }
            }
        }

        private void DrawAgendaView(DrawingContext dc, Rect rect, IReadOnlyList<SchedulerEvent> events, double dpi)
        {
            double y = rect.Y + 8;
            foreach (var ev in events)
            {
                if (y + 26 > rect.Bottom) break;
                DrawEventPill(dc, new Rect(rect.X + 8, y, Math.Max(20, rect.Width - 16), 22), ev, dpi, true);
                y += 26;
            }
        }

        private void DrawEventPill(DrawingContext dc, Rect rect, SchedulerEvent ev, double dpi, bool includeTime)
        {
            _eventHitBoxes.Add((rect, ev));
            Brush bg = ReferenceEquals(_selectedEvent, ev) ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.InfoAccent;
            if (EventColorResolver != null)
            {
                var b = new SolidColorBrush(EventColorResolver(ev));
                b.Freeze();
                bg = b;
            }
            dc.DrawRoundedRectangle(bg, null, rect, 3, 3);
            string text = includeTime ? $"{ev.Start:MMM dd HH:mm}  {ev.Subject}" : ev.Subject;
            var ft = CreateFormattedText(text, ZeroWpfTheme.RegularTypeface, 11.0, ZeroWpfTheme.SelectionForeground, dpi);
            ft.MaxTextWidth = Math.Max(1, rect.Width - 8);
            ft.MaxLineCount = 1;
            ft.Trimming = TextTrimming.CharacterEllipsis;
            dc.DrawText(ft, new Point(rect.X + 4, rect.Y + (rect.Height - ft.Height) / 2.0));
        }
    }
}
