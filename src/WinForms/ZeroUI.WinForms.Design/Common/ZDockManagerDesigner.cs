using System.ComponentModel;
using System.ComponentModel.Design;
using System.Windows.Forms;
using ZeroUI.WinForms.Docking;

namespace ZeroUI.WinForms.Design.Common
{
    public class ZDockManagerActionList : ZeroActionList<ZDockManager>
    {
        public ZDockManagerActionList(IComponent component) : base(component) { }

        public DockStyle Dock
        {
            get => Control.Dock;
            set => SetProperty(nameof(Control.Dock), value);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionHeaderItem("Dock Layout"));
            items.Add(new DesignerActionPropertyItem(nameof(Dock), "Dock in Container", "Dock Layout", "Dock mode inside parent form"));
            return items;
        }
    }

    public class ZDockManagerDesigner : ZeroParentControlDesigner<ZDockManager>
    {
    }
}
