using System;
using System.Collections.Generic;
using Xunit;
using ZeroUI.Core.Editors;

namespace ZeroUI.Core.Tests
{
    public class SchedulerEngineWave8Tests
    {
        [Fact]
        public void ExpandOccurrences_SupportsDailyWeeklyMonthlyYearly_WithCaps()
        {
            var start = new DateTime(2026, 1, 1, 9, 0, 0);
            var daily = new SchedulerEvent
            {
                Id = "d1",
                Subject = "Standup",
                Start = start,
                End = start.AddMinutes(30),
                Recurrence = new SchedulerRecurrenceRule { Frequency = SchedulerRecurrenceFrequency.Daily, Interval = 1, Count = 5 }
            };
            var occ = SchedulerRecurrenceEngine.ExpandOccurrences(new[] { daily }, start, start.AddDays(30));
            Assert.Equal(5, occ.Count);
            Assert.All(occ, o => Assert.True(o.IsOccurrence && o.SeriesId == "d1"));

            var weekly = new SchedulerEvent
            {
                Id = "w1",
                Subject = "Review",
                Start = start,
                End = start.AddHours(1),
                Recurrence = new SchedulerRecurrenceRule
                {
                    Frequency = SchedulerRecurrenceFrequency.Weekly,
                    Interval = 1,
                    DaysOfWeek = new[] { DayOfWeek.Monday, DayOfWeek.Thursday },
                    Until = start.AddDays(14)
                }
            };
            var wOcc = SchedulerRecurrenceEngine.ExpandOccurrences(new[] { weekly }, start, start.AddDays(21));
            Assert.True(wOcc.Count >= 3);

            var monthly = new SchedulerEvent
            {
                Id = "m1",
                Subject = "PM",
                Start = start,
                End = start.AddHours(2),
                Recurrence = new SchedulerRecurrenceRule { Frequency = SchedulerRecurrenceFrequency.Monthly, Interval = 1, Count = 3 }
            };
            Assert.Equal(3, SchedulerRecurrenceEngine.ExpandOccurrences(new[] { monthly }, start, start.AddMonths(6)).Count);

            var yearly = new SchedulerEvent
            {
                Id = "y1",
                Subject = "Audit",
                Start = start,
                End = start.AddHours(4),
                Recurrence = new SchedulerRecurrenceRule { Frequency = SchedulerRecurrenceFrequency.Yearly, Interval = 1, Count = 2 }
            };
            Assert.Equal(2, SchedulerRecurrenceEngine.ExpandOccurrences(new[] { yearly }, start, start.AddYears(5)).Count);
        }

        [Fact]
        public void SchedulerLayoutHelper_FiltersByResource_AndDetectsDueReminders()
        {
            var now = new DateTime(2026, 6, 1, 9, 50, 0);
            var list = new List<SchedulerEvent>
            {
                new SchedulerEvent { Subject = "Line 1", ResourceId = "R1", Start = now.AddMinutes(10), End = now.AddHours(1), ReminderMinutesBefore = 15 },
                new SchedulerEvent { Subject = "Line 2", ResourceId = "R2", Start = now.AddHours(3), End = now.AddHours(4), ReminderMinutesBefore = 10 }
            };

            Assert.Single(SchedulerLayoutHelper.FilterByResource(list, "R1"));
            var due = SchedulerLayoutHelper.GetDueReminders(list, now);
            Assert.Single(due);
            Assert.Equal("Line 1", due[0].Event.Subject);
        }
    }
}
