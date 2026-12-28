using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace ZeroUI.Wpf.Ribbon
{
    public enum RibbonItemStyle
    {
        Large,
        Small,
        DropDown
    }

    public class RibbonItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public string? BadgeText { get; set; }
        public ImageSource? Icon { get; set; }
        public RibbonItemStyle Style { get; set; } = RibbonItemStyle.Large;
        public bool Enabled { get; set; } = true;
        public bool Visible { get; set; } = true;
        public string? ToolTipText { get; set; }
        public object? Tag { get; set; }

        public event EventHandler? Click;

        public RibbonItem() { }

        public RibbonItem(string text, RibbonItemStyle style = RibbonItemStyle.Large, EventHandler? onClick = null)
        {
            Text = text;
            Style = style;
            if (onClick != null) Click += onClick;
        }

        internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
    }

    public class RibbonGroup
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public bool Visible { get; set; } = true;
        public List<RibbonItem> Items { get; } = new List<RibbonItem>();

        public RibbonGroup() { }
        public RibbonGroup(string text) { Text = text; }

        public RibbonItem AddItem(RibbonItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            Items.Add(item);
            return item;
        }
    }

    public class RibbonPage
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public bool Visible { get; set; } = true;
        public List<RibbonGroup> Groups { get; } = new List<RibbonGroup>();

        public RibbonPage() { }
        public RibbonPage(string text) { Text = text; }

        public RibbonGroup AddGroup(string text)
        {
            var group = new RibbonGroup(text);
            Groups.Add(group);
            return group;
        }
    }

    public class RibbonStatusItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public string? BadgeText { get; set; }
        public bool Enabled { get; set; } = true;
        public bool Visible { get; set; } = true;
        public object? Tag { get; set; }
        public event EventHandler? Click;

        internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
    }

    public class RibbonItemClickEventArgs : EventArgs
    {
        public RibbonItem Item { get; }
        public RibbonGroup Group { get; }
        public RibbonPage Page { get; }

        public RibbonItemClickEventArgs(RibbonItem item, RibbonGroup group, RibbonPage page)
        {
            Item = item;
            Group = group;
            Page = page;
        }
    }
}
