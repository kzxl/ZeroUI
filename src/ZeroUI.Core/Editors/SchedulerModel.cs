using System;
using System.Collections.Generic;
using System.Linq;

namespace ZeroUI.Core.Editors
{
    public enum SchedulerRecurrenceFrequency
    {
        None = 0,
        Daily = 1,
        Weekly = 2,
        Monthly = 3,
        Yearly = 4
    }

    public sealed class SchedulerRecurrenceRule
    {
        public SchedulerRecurrenceFrequency Frequency { get; set; } = SchedulerRecurrenceFrequency.None;
        public int Interval { get; set; } = 1;
        public int? Count { get; set; }
        public DateTime? Until { get; set; }
        public DayOfWeek[]? DaysOfWeek { get; set; }
    }

    public sealed class SchedulerResource
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = string.Empty;
        public string? ColorHex { get; set; }
        public object? Tag { get; set; }

        public SchedulerResource() { }

        public SchedulerResource(string id, string name, string? colorHex = null)
        {
            Id = id;
            Name = name;
            ColorHex = colorHex;
        }
    }

    public sealed class SchedulerReminderInfo
    {
        public SchedulerEvent Event { get; }
        public DateTime TriggerTime { get; }

        public SchedulerReminderInfo(SchedulerEvent evt, DateTime triggerTime)
        {
            Event = evt;
            TriggerTime = triggerTime;
        }
    }

    /// <summary>
    /// Represents an event in the scheduler.
    /// </summary>
    public class SchedulerEvent
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Subject { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public bool AllDay { get; set; }
        public string? Category { get; set; }
        public string? Location { get; set; }
        public string? ResourceId { get; set; }
        public SchedulerRecurrenceRule? Recurrence { get; set; }
        public int? ReminderMinutesBefore { get; set; }
        public bool IsReminderDismissed { get; set; }
        public string? Status { get; set; }
        public bool IsOccurrence { get; set; }
        public string? SeriesId { get; set; }
        public object? ColorTag { get; set; } // Color stored as object for cross-platform
        public object? Tag { get; set; }
    }

    /// <summary>
    /// Represents the view mode of the scheduler.
    /// </summary>
    public enum SchedulerView { Day, Week, WorkWeek, Month, Agenda }

    /// <summary>
    /// Event arguments for scheduler events.
    /// </summary>
    public class SchedulerEventArgs : EventArgs
    {
        public SchedulerEvent Event { get; }
        public SchedulerEventArgs(SchedulerEvent evt) { Event = evt; }
    }

    /// <summary>
    /// Event arguments for date changes.
    /// </summary>
    public class DateChangedEventArgs : EventArgs
    {
        public DateTime OldDate { get; }
        public DateTime NewDate { get; }
        public DateChangedEventArgs(DateTime oldDate, DateTime newDate) { OldDate = oldDate; NewDate = newDate; }
    }

    /// <summary>
    /// Bounded recurrence expander for Daily, Weekly, Monthly, and Yearly rules.
    /// </summary>
    public static class SchedulerRecurrenceEngine
    {
        public const int MaxGeneratedOccurrences = 2000;

        public static List<SchedulerEvent> ExpandOccurrences(IEnumerable<SchedulerEvent>? source, DateTime rangeStart, DateTime rangeEnd)
        {
            var results = new List<SchedulerEvent>();
            if (source == null || rangeEnd <= rangeStart) return results;

            foreach (var ev in source)
            {
                if (ev == null) continue;
                var rule = ev.Recurrence;
                if (rule == null || rule.Frequency == SchedulerRecurrenceFrequency.None)
                {
                    if (ev.Start < rangeEnd && ev.End > rangeStart)
                        results.Add(ev);
                    continue;
                }

                int interval = Math.Max(1, rule.Interval);
                TimeSpan duration = ev.End > ev.Start ? ev.End - ev.Start : TimeSpan.FromMinutes(30);
                int maxCount = rule.Count.HasValue ? Math.Max(0, Math.Min(rule.Count.Value, MaxGeneratedOccurrences)) : MaxGeneratedOccurrences;
                DateTime hardEnd = rule.Until.HasValue && rule.Until.Value < rangeEnd ? rule.Until.Value : rangeEnd;

                int generated = 0;
                int guard = 0;
                DateTime cursor = ev.Start;

                if (rule.Frequency == SchedulerRecurrenceFrequency.Weekly && rule.DaysOfWeek != null && rule.DaysOfWeek.Length > 0)
                {
                    var allowed = new HashSet<DayOfWeek>(rule.DaysOfWeek);
                    DateTime weekStart = ev.Start.Date.AddDays(-(int)ev.Start.DayOfWeek);
                    while (weekStart <= hardEnd && generated < maxCount && guard++ < MaxGeneratedOccurrences)
                    {
                        foreach (var dow in allowed.OrderBy(d => (int)d))
                        {
                            DateTime candidateStart = weekStart.AddDays((int)dow).Add(ev.Start.TimeOfDay);
                            if (candidateStart < ev.Start) continue;
                            if (candidateStart > hardEnd || generated >= maxCount) break;
                            DateTime candidateEnd = candidateStart + duration;
                            generated++;
                            if (candidateStart < rangeEnd && candidateEnd > rangeStart)
                                results.Add(CloneOccurrence(ev, candidateStart, candidateEnd));
                        }
                        weekStart = weekStart.AddDays(7 * interval);
                    }
                    continue;
                }

                while (cursor <= hardEnd && generated < maxCount && guard++ < MaxGeneratedOccurrences)
                {
                    DateTime occEnd = cursor + duration;
                    generated++;
                    if (cursor < rangeEnd && occEnd > rangeStart)
                    {
                        results.Add(CloneOccurrence(ev, cursor, occEnd));
                    }

                    cursor = rule.Frequency switch
                    {
                        SchedulerRecurrenceFrequency.Daily => cursor.AddDays(interval),
                        SchedulerRecurrenceFrequency.Weekly => cursor.AddDays(7 * interval),
                        SchedulerRecurrenceFrequency.Monthly => cursor.AddMonths(interval),
                        SchedulerRecurrenceFrequency.Yearly => cursor.AddYears(interval),
                        _ => rangeEnd.AddDays(1)
                    };
                }
            }

            return results.OrderBy(e => e.Start).ToList();
        }

        private static SchedulerEvent CloneOccurrence(SchedulerEvent master, DateTime start, DateTime end)
        {
            return new SchedulerEvent
            {
                Id = $"{master.Id}#{start:yyyyMMddHHmm}",
                SeriesId = master.Id,
                IsOccurrence = true,
                Subject = master.Subject,
                Description = master.Description,
                Start = start,
                End = end,
                AllDay = master.AllDay,
                Category = master.Category,
                Location = master.Location,
                ResourceId = master.ResourceId,
                ReminderMinutesBefore = master.ReminderMinutesBefore,
                IsReminderDismissed = master.IsReminderDismissed,
                Status = master.Status,
                ColorTag = master.ColorTag,
                Tag = master.Tag
            };
        }
    }

    /// <summary>
    /// Helper methods for scheduling layouts.
    /// </summary>
    public static class SchedulerLayoutHelper
    {
        public static List<SchedulerEvent> GetEventsForDate(IEnumerable<SchedulerEvent> events, DateTime date)
        {
            if (events == null) return new List<SchedulerEvent>();
            return events.Where(e => e.Start.Date <= date.Date && e.End.Date >= date.Date).ToList();
        }

        public static List<SchedulerEvent> GetEventsInRange(IEnumerable<SchedulerEvent> events, DateTime start, DateTime end)
        {
            if (events == null) return new List<SchedulerEvent>();
            return events.Where(e => e.Start < end && e.End > start).ToList();
        }

        public static List<SchedulerEvent> FilterByResource(IEnumerable<SchedulerEvent>? events, string? resourceId)
        {
            if (events == null) return new List<SchedulerEvent>();
            if (string.IsNullOrEmpty(resourceId)) return events.ToList();
            return events.Where(e => string.Equals(e.ResourceId, resourceId, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public static List<SchedulerReminderInfo> GetDueReminders(IEnumerable<SchedulerEvent>? events, DateTime now)
        {
            var due = new List<SchedulerReminderInfo>();
            if (events == null) return due;
            foreach (var ev in events)
            {
                if (ev == null || ev.IsReminderDismissed || !ev.ReminderMinutesBefore.HasValue) continue;
                DateTime trigger = ev.Start.AddMinutes(-Math.Max(0, ev.ReminderMinutesBefore.Value));
                if (now >= trigger && now <= ev.End)
                {
                    due.Add(new SchedulerReminderInfo(ev, trigger));
                }
            }
            return due.OrderBy(r => r.TriggerTime).ToList();
        }

        public static List<(SchedulerEvent Event, int Column, int TotalColumns)> LayoutOverlapping(List<SchedulerEvent> events)
        {
            var result = new List<(SchedulerEvent, int, int)>();
            if (events == null || !events.Any()) return result;

            var sortedEvents = events.OrderBy(e => e.Start).ThenByDescending(e => e.End).ToList();
            var columns = new List<List<SchedulerEvent>>();

            foreach (var ev in sortedEvents)
            {
                bool placed = false;
                for (int i = 0; i < columns.Count; i++)
                {
                    if (columns[i].Last().End <= ev.Start)
                    {
                        columns[i].Add(ev);
                        placed = true;
                        break;
                    }
                }
                if (!placed)
                {
                    columns.Add(new List<SchedulerEvent> { ev });
                }
            }

            foreach (var ev in sortedEvents)
            {
                int colIndex = columns.FindIndex(c => c.Contains(ev));
                result.Add((ev, colIndex, columns.Count));
            }

            return result;
        }
    }
}
