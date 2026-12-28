using System;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Docking
{
    public enum DocumentWorkspaceMode
    {
        Tabbed,
        TileHorizontal,
        TileVertical
    }

    public sealed class DocumentClosingEventArgs : CancelEventArgs
    {
        public string Title { get; }
        public UIElement Document { get; }

        public DocumentClosingEventArgs(string title, UIElement document)
        {
            Title = title;
            Document = document;
        }
    }

    /// <summary>
    /// Tabbed/tiled document host for WPF center MDI-style workspaces mirroring WinForms <c>ZDocumentHost</c>.
    /// </summary>
    public class ZDocumentHost : WpfControlBase
    {
        private readonly Border _root;
        private readonly TabControl _tabs;
        private readonly Grid _tileGrid;
        private DocumentWorkspaceMode _documentMode = DocumentWorkspaceMode.Tabbed;

        public event EventHandler? ActiveDocumentChanged;
        public event EventHandler<DocumentClosingEventArgs>? DocumentClosing;
        public event EventHandler<string>? DocumentClosed;

        public ZDocumentHost()
        {
            _tabs = new TabControl();
            _tabs.SelectionChanged += (s, e) => ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
            _tileGrid = new Grid { Visibility = Visibility.Collapsed };

            var host = new Grid();
            host.Children.Add(_tabs);
            host.Children.Add(_tileGrid);

            _root = new Border { Child = host };
            AddVisualChild(_root);
            AddLogicalChild(_root);
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => _root;

        protected override Size MeasureOverride(Size availableSize)
        {
            _root.Measure(availableSize);
            return _root.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _root.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public TabControl Tabs => _tabs;
        public int DocumentCount => _tabs.Items.Count;
        public TabItem? ActiveDocument => _tabs.SelectedItem as TabItem;

        public DocumentWorkspaceMode DocumentMode
        {
            get => _documentMode;
            set
            {
                if (_documentMode != value)
                {
                    _documentMode = value;
                    ApplyModeLayout();
                }
            }
        }

        public TabItem AddDocument(string title, UIElement content, bool select = true)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var tab = new TabItem { Header = title, Content = content };
            _tabs.Items.Add(tab);
            if (select) _tabs.SelectedItem = tab;
            if (_documentMode != DocumentWorkspaceMode.Tabbed) ApplyModeLayout();
            return tab;
        }

        public bool CloseDocument(TabItem tab)
        {
            if (tab == null || !_tabs.Items.Contains(tab)) return false;
            string title = tab.Header?.ToString() ?? string.Empty;
            var args = new DocumentClosingEventArgs(title, tab.Content as UIElement ?? tab);
            DocumentClosing?.Invoke(this, args);
            if (args.Cancel) return false;

            _tabs.Items.Remove(tab);
            if (_documentMode != DocumentWorkspaceMode.Tabbed) ApplyModeLayout();
            DocumentClosed?.Invoke(this, title);
            return true;
        }

        public bool CloseDocument(string title)
        {
            foreach (var obj in _tabs.Items)
            {
                if (obj is TabItem item && string.Equals(item.Header?.ToString(), title, StringComparison.OrdinalIgnoreCase))
                {
                    return CloseDocument(item);
                }
            }
            return false;
        }

        public int CloseAllDocuments()
        {
            int closed = 0;
            for (int i = _tabs.Items.Count - 1; i >= 0; i--)
            {
                if (_tabs.Items[i] is TabItem item && CloseDocument(item)) closed++;
            }
            return closed;
        }

        public int CloseOtherDocuments(TabItem keepTab)
        {
            int closed = 0;
            for (int i = _tabs.Items.Count - 1; i >= 0; i--)
            {
                if (_tabs.Items[i] is TabItem item && !ReferenceEquals(item, keepTab) && CloseDocument(item)) closed++;
            }
            return closed;
        }

        public string SaveDocumentLayoutJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"mode\":\"").Append(_documentMode).Append("\",");
            sb.Append("\"activeIndex\":").Append(_tabs.SelectedIndex).Append(',');
            sb.Append("\"documents\":[");
            for (int i = 0; i < _tabs.Items.Count; i++)
            {
                if (i > 0) sb.Append(',');
                string title = ((_tabs.Items[i] as TabItem)?.Header?.ToString() ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
                sb.Append("\"").Append(title).Append("\"");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private void ApplyModeLayout()
        {
            _tabs.Visibility = _documentMode == DocumentWorkspaceMode.Tabbed ? Visibility.Visible : Visibility.Collapsed;
            _tileGrid.Visibility = _documentMode == DocumentWorkspaceMode.Tabbed ? Visibility.Collapsed : Visibility.Visible;
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            if (_root == null) return;
            _root.Background = ZeroWpfTheme.BgPrimary;
            _tabs.Background = ZeroWpfTheme.BgPrimary;
            _tabs.Foreground = ZeroWpfTheme.TextPrimary;
        }
    }
}
