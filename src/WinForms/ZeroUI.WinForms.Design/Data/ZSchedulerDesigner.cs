using System.ComponentModel;
using System.ComponentModel.Design;
using ZeroUI.Core.Editors;
using ZeroUI.WinForms.Data;

namespace ZeroUI.WinForms.Design.Data
{
    public class ZSchedulerActionList : ZeroActionList<ZScheduler>
    {
        public ZSchedulerActionList(IComponent component) : base(component) { }

        public SchedulerView ActiveView
        {
            get => GetProperty<SchedulerView>(nameof(ZScheduler.ActiveView));
            set => SetProperty(nameof(ZScheduler.ActiveView), value);
        }

        public bool GroupByResource
        {
            get => GetProperty<bool>(nameof(ZScheduler.GroupByResource));
            set => SetProperty(nameof(ZScheduler.GroupByResource), value);
        }

        public bool ShowNavigationBar
        {
            get => GetProperty<bool>(nameof(ZScheduler.ShowNavigationBar));
            set => SetProperty(nameof(ZScheduler.ShowNavigationBar), value);
        }

        public bool AllowCreate
        {
            get => GetProperty<bool>(nameof(ZScheduler.AllowCreate));
            set => SetProperty(nameof(ZScheduler.AllowCreate), value);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionHeaderItem("Scheduler Options"));
            items.Add(new DesignerActionPropertyItem(nameof(ActiveView), "Active View", "Scheduler Options", "Day, Week, WorkWeek, Month, or Agenda"));
            items.Add(new DesignerActionPropertyItem(nameof(GroupByResource), "Group By Resource", "Scheduler Options", "Display resource columns"));
            items.Add(new DesignerActionPropertyItem(nameof(ShowNavigationBar), "Show Navigation Bar", "Scheduler Options", "Display date navigation header"));
            items.Add(new DesignerActionPropertyItem(nameof(AllowCreate), "Allow Create", "Scheduler Options", "Double-click empty slots to create events"));
            return items;
        }
    }

    public class ZSchedulerDesigner : ZeroControlDesigner<ZScheduler>
    {
        protected override DesignerActionList CreateActionList() => new ZSchedulerActionList(Component);
    }
}
