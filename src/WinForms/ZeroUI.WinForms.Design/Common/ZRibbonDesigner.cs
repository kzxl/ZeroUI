using System.ComponentModel;
using System.ComponentModel.Design;
using ZeroUI.WinForms.Ribbon;

namespace ZeroUI.WinForms.Design.Common
{
    public class ZRibbonActionList : ZeroActionList<ZRibbon>
    {
        public ZRibbonActionList(IComponent component) : base(component) { }

        public bool IsMinimized
        {
            get => GetProperty<bool>(nameof(ZRibbon.IsMinimized));
            set => SetProperty(nameof(ZRibbon.IsMinimized), value);
        }

        public bool ShowApplicationButton
        {
            get => GetProperty<bool>(nameof(ZRibbon.ShowApplicationButton));
            set => SetProperty(nameof(ZRibbon.ShowApplicationButton), value);
        }

        public bool ShowQuickAccessToolbar
        {
            get => GetProperty<bool>(nameof(ZRibbon.ShowQuickAccessToolbar));
            set => SetProperty(nameof(ZRibbon.ShowQuickAccessToolbar), value);
        }

        public RibbonApprovalDisplayMode ApprovalDisplayMode
        {
            get => GetProperty<RibbonApprovalDisplayMode>(nameof(ZRibbon.ApprovalDisplayMode));
            set => SetProperty(nameof(ZRibbon.ApprovalDisplayMode), value);
        }

        public override DesignerActionItemCollection GetSortedActionItems()
        {
            var items = new DesignerActionItemCollection();
            items.Add(new DesignerActionHeaderItem("Ribbon Chrome"));
            items.Add(new DesignerActionPropertyItem(nameof(ShowApplicationButton), "Show Application Button", "Ribbon Chrome", "Toggle backstage application button"));
            items.Add(new DesignerActionPropertyItem(nameof(ShowQuickAccessToolbar), "Show Quick Access Toolbar", "Ribbon Chrome", "Display quick access toolbar beside tabs"));
            items.Add(new DesignerActionPropertyItem(nameof(IsMinimized), "Minimized", "Ribbon Chrome", "Collapse ribbon body into tab strip"));
            items.Add(new DesignerActionPropertyItem(nameof(ApprovalDisplayMode), "Approval Display Mode", "Ribbon Chrome", "Auto, Expanded, or Compact"));
            return items;
        }
    }

    public class ZRibbonDesigner : ZeroControlDesigner<ZRibbon>
    {
        protected override DesignerActionList CreateActionList() => new ZRibbonActionList(Component);
    }
}
