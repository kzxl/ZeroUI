using System.ComponentModel;
using System.ComponentModel.Design;
using ZeroUI.WinForms.Data;

namespace ZeroUI.WinForms.Design.Data
{
    public class ZVGridActionList : ZeroActionList<ZVGrid>
    {
        public ZVGridActionList(IComponent component) : base(component) { }

        public bool AutoGenerateRows
        {
            get => GetProperty<bool>(nameof(ZVGrid.AutoGenerateRows));
            set => SetProperty(nameof(ZVGrid.AutoGenerateRows), value);
        }

        public int RowHeaderWidth
        {
            get => GetProperty<int>(nameof(ZVGrid.RowHeaderWidth));
            set => SetProperty(nameof(ZVGrid.RowHeaderWidth), value);
        }

        public int RecordWidth
        {
            get => GetProperty<int>(nameof(ZVGrid.RecordWidth));
            set => SetProperty(nameof(ZVGrid.RecordWidth), value);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionHeaderItem("Vertical Grid"));
            items.Add(new DesignerActionPropertyItem(nameof(AutoGenerateRows), "Auto Generate Rows", "Vertical Grid", "Automatically generate rows from record properties"));
            items.Add(new DesignerActionPropertyItem(nameof(RowHeaderWidth), "Row Header Width", "Vertical Grid", "Width of the field caption column"));
            items.Add(new DesignerActionPropertyItem(nameof(RecordWidth), "Record Column Width", "Vertical Grid", "Width of each record column"));
            return items;
        }
    }

    public class ZVGridDesigner : ZeroControlDesigner<ZVGrid>
    {
        protected override DesignerActionList CreateActionList() => new ZVGridActionList(Component);
    }
}
