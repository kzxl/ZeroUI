using System.ComponentModel;
using System.ComponentModel.Design;
using ZeroUI.WinForms.Layout;

namespace ZeroUI.WinForms.Design.Common
{
    public class ZLayoutControlActionList : ZeroActionList<ZLayoutControl>
    {
        public ZLayoutControlActionList(IComponent component) : base(component) { }

        public int DefaultLabelWidth
        {
            get => GetProperty<int>(nameof(ZLayoutControl.DefaultLabelWidth));
            set => SetProperty(nameof(ZLayoutControl.DefaultLabelWidth), value);
        }

        public int ItemHeight
        {
            get => GetProperty<int>(nameof(ZLayoutControl.ItemHeight));
            set => SetProperty(nameof(ZLayoutControl.ItemHeight), value);
        }

        public int RowSpacing
        {
            get => GetProperty<int>(nameof(ZLayoutControl.RowSpacing));
            set => SetProperty(nameof(ZLayoutControl.RowSpacing), value);
        }

        public bool IsCustomizationMode
        {
            get => GetProperty<bool>(nameof(ZLayoutControl.IsCustomizationMode));
            set => SetProperty(nameof(ZLayoutControl.IsCustomizationMode), value);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionHeaderItem("Form Layout"));
            items.Add(new DesignerActionPropertyItem(nameof(DefaultLabelWidth), "Default Label Width", "Form Layout", "Default field label width in pixels"));
            items.Add(new DesignerActionPropertyItem(nameof(ItemHeight), "Item Height", "Form Layout", "Standard editor row height"));
            items.Add(new DesignerActionPropertyItem(nameof(RowSpacing), "Row Spacing", "Form Layout", "Vertical spacing between rows"));
            items.Add(new DesignerActionPropertyItem(nameof(IsCustomizationMode), "Customization Mode", "Form Layout", "Enable runtime customization"));
            return items;
        }
    }

    public class ZLayoutControlDesigner : ZeroParentControlDesigner<ZLayoutControl>
    {
    }
}
