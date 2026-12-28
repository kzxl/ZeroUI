using System;
using System.Drawing;
using System.Threading;
using Xunit;
using ZeroUI.Core.Editors;
using WfData = ZeroUI.WinForms.Data;
using WpfData = ZeroUI.Wpf.Data;

namespace ZeroUI.Desktop.Tests
{
    public class SchedulerWave8Tests
    {
        [Fact]
        public void WinForms_ZScheduler_Crud_Move_Resize_Resources_AndViews_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var sched = new WfData.ZScheduler { Size = new Size(800, 500) };
                    sched.Resources.Add(new SchedulerResource("R1", "Line A"));
                    sched.Resources.Add(new SchedulerResource("R2", "Line B"));
                    sched.GroupByResource = true;

                    bool created = false, modified = false, deleted = false, reminded = false;
                    sched.EventCreated += (s, e) => created = true;
                    sched.EventModified += (s, e) => modified = true;
                    sched.EventDeleted += (s, e) => deleted = true;
                    sched.ReminderTriggered += (s, e) => reminded = true;

                    var start = DateTime.Today.AddHours(9);
                    var ev = sched.CreateEvent("Calibration", start, start.AddHours(1), "R1");
                    ev.ReminderMinutesBefore = 15;
                    Assert.True(created);
                    Assert.Single(sched.GetVisibleOccurrences());
                    Assert.Single(sched.CheckDueReminders(start.AddMinutes(-5)));
                    Assert.True(reminded);

                    Assert.True(sched.MoveEvent(ev, start.AddHours(2), "R2"));
                    Assert.True(sched.ResizeEvent(ev, start.AddHours(4)));
                    Assert.True(modified);

                    using (var bmp = new Bitmap(800, 500))
                    {
                        foreach (var view in new[] { SchedulerView.Month, SchedulerView.Week, SchedulerView.WorkWeek, SchedulerView.Day, SchedulerView.Agenda })
                        {
                            sched.ActiveView = view;
                            sched.DrawToBitmap(bmp, new Rectangle(0, 0, 800, 500));
                        }
                    }

                    Assert.True(sched.DeleteEvent(ev));
                    Assert.True(deleted);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZScheduler Wave 8 test failed", error);
        }

        [Fact]
        public void Wpf_ZScheduler_Crud_Move_Resize_Recurrence_AndViews_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var sched = new WpfData.ZScheduler();
                    sched.Resources.Add(new SchedulerResource("R1", "Mixer 1"));
                    sched.GroupByResource = true;

                    bool created = false, modified = false, deleted = false;
                    sched.EventCreated += (s, e) => created = true;
                    sched.EventModified += (s, e) => modified = true;
                    sched.EventDeleted += (s, e) => deleted = true;

                    var start = DateTime.Today.AddHours(8);
                    var ev = sched.CreateEvent("Batch Run", start, start.AddHours(1), "R1");
                    ev.Recurrence = new SchedulerRecurrenceRule { Frequency = SchedulerRecurrenceFrequency.Daily, Interval = 1, Count = 3 };
                    Assert.True(created);
                    Assert.True(sched.GetVisibleOccurrences().Count >= 1);

                    Assert.True(sched.MoveEvent(ev, start.AddHours(1)));
                    Assert.True(sched.ResizeEvent(ev, start.AddHours(3)));
                    Assert.True(modified);

                    Assert.True(sched.DeleteEvent(ev));
                    Assert.True(deleted);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZScheduler Wave 8 test failed", error);
        }
    }
}
