using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Docking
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
        public Control Document { get; }

        public DocumentClosingEventArgs(string title, Control document)
        {
            Title = title;
            Document = document;
        }
    }

    /// <summary>
    /// Tabbed/tiled document host for center MDI-style workspaces with cancellable close events,
    /// leak-free theme synchronization, and JSON workspace metadata export.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Layout")]
    [Description("Tabbed document host for multi-document workspaces")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroTabControl.bmp")]
    public class ZDocumentHost : Control
    {
        private readonly ZTabControl _tabs = new ZTabControl
        {
            Dock = DockStyle.Fill,
            TabStyle = TabStyle.Card
        };
        private readonly Panel _tilePanel = new Panel { Dock = DockStyle.Fill, Visible = false };
        private readonly List<(string Title, Control Content)> _documents = new List<(string, Control)>();
        private DocumentWorkspaceMode _documentMode = DocumentWorkspaceMode.Tabbed;
        private readonly EventHandler _themeHandler;

        public event EventHandler? ActiveDocumentChanged;
        public event EventHandler<DocumentClosingEventArgs>? DocumentClosing;
        public event EventHandler<string>? DocumentClosed;

        public ZDocumentHost()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            Controls.Add(_tabs);
            Controls.Add(_tilePanel);
            _tabs.SelectedIndexChanged += (s, e) => ActiveDocumentChanged?.Invoke(this, EventArgs.Empty);
            _themeHandler = (s, e) =>
            {
                if (IsDisposed) return;
                BackColor = ZeroTheme.Colors.Background;
                _tilePanel.BackColor = ZeroTheme.Colors.Background;
                Invalidate(true);
            };
            ZeroTheme.ThemeChanged += _themeHandler;
            BackColor = ZeroTheme.Colors.Background;
        }

        [Browsable(false)]
        public ZTabControl Tabs => _tabs;

        [Browsable(false)]
        public int DocumentCount => _documents.Count;

        [Browsable(false)]
        public Control? ActiveDocument =>
            _tabs.SelectedIndex >= 0 && _tabs.SelectedIndex < _tabs.TabPages.Count
                ? _tabs.TabPages[_tabs.SelectedIndex]
                : null;

        [Category("Layout")]
        [DefaultValue(DocumentWorkspaceMode.Tabbed)]
        public DocumentWorkspaceMode DocumentMode
        {
            get => _documentMode;
            set
            {
                if (_documentMode != value)
                {
                    _documentMode = value;
                    ApplyDocumentModeLayout();
                }
            }
        }

        public TabPageEx AddDocument(string title, Control content, bool select = true)
        {
            if (content == null) throw new ArgumentNullException(nameof(content));
            var page = _tabs.AddTab(title);
            content.Dock = DockStyle.Fill;
            page.Controls.Add(content);
            _documents.Add((title, page));
            if (select)
                _tabs.SelectedIndex = _tabs.TabPages.Count - 1;
            if (_documentMode != DocumentWorkspaceMode.Tabbed)
                ApplyDocumentModeLayout();
            return page;
        }

        public bool CloseDocument(TabPageEx page)
        {
            if (page == null || !_tabs.TabPages.Contains(page)) return false;
            string pageTitle = !string.IsNullOrEmpty(page.Title) ? page.Title : page.Text;
            var args = new DocumentClosingEventArgs(pageTitle, page);
            DocumentClosing?.Invoke(this, args);
            if (args.Cancel) return false;

            _tabs.TabPages.Remove(page);
            _documents.RemoveAll(d => ReferenceEquals(d.Content, page));
            page.Dispose();
            if (_documentMode != DocumentWorkspaceMode.Tabbed)
                ApplyDocumentModeLayout();
            DocumentClosed?.Invoke(this, pageTitle);
            return true;
        }

        public bool CloseDocument(string title)
        {
            for (int i = 0; i < _tabs.TabPages.Count; i++)
            {
                var p = _tabs.TabPages[i];
                string pageTitle = !string.IsNullOrEmpty(p.Title) ? p.Title : p.Text;
                if (string.Equals(pageTitle, title, StringComparison.OrdinalIgnoreCase))
                {
                    return CloseDocument(p);
                }
            }
            return false;
        }

        public int CloseAllDocuments()
        {
            int closed = 0;
            for (int i = _tabs.TabPages.Count - 1; i >= 0; i--)
            {
                if (CloseDocument(_tabs.TabPages[i])) closed++;
            }
            return closed;
        }

        public int CloseOtherDocuments(TabPageEx keepPage)
        {
            int closed = 0;
            for (int i = _tabs.TabPages.Count - 1; i >= 0; i--)
            {
                var p = _tabs.TabPages[i];
                if (!ReferenceEquals(p, keepPage) && CloseDocument(p)) closed++;
            }
            return closed;
        }

        public string SaveDocumentLayoutJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"mode\":\"").Append(_documentMode).Append("\",");
            sb.Append("\"activeIndex\":").Append(_tabs.SelectedIndex).Append(',');
            sb.Append("\"documents\":[");
            for (int i = 0; i < _tabs.TabPages.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var tp = _tabs.TabPages[i];
                string rawTitle = !string.IsNullOrEmpty(tp.Title) ? tp.Title : (tp.Text ?? string.Empty);
                string title = rawTitle.Replace("\\", "\\\\").Replace("\"", "\\\"");
                sb.Append("\"").Append(title).Append("\"");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public void RestoreDocumentLayoutJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            if (json.IndexOf("\"TileHorizontal\"", StringComparison.OrdinalIgnoreCase) >= 0)
                DocumentMode = DocumentWorkspaceMode.TileHorizontal;
            else if (json.IndexOf("\"TileVertical\"", StringComparison.OrdinalIgnoreCase) >= 0)
                DocumentMode = DocumentWorkspaceMode.TileVertical;
            else
                DocumentMode = DocumentWorkspaceMode.Tabbed;
        }

        private void ApplyDocumentModeLayout()
        {
            if (IsDisposed) return;
            _tabs.Visible = _documentMode == DocumentWorkspaceMode.Tabbed;
            _tilePanel.Visible = _documentMode != DocumentWorkspaceMode.Tabbed;
            _tilePanel.Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= _themeHandler;
            }
            base.Dispose(disposing);
        }
    }
}
