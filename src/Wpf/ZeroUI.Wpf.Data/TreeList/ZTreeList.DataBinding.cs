using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.TreeList
{
    public sealed class WpfVirtualNodeExpandingEventArgs : EventArgs
    {
        public TreeNode Node { get; }
        public bool Cancel { get; set; }

        public WpfVirtualNodeExpandingEventArgs(TreeNode node) => Node = node;
    }

    public partial class ZTreeList
    {
        private object? _dataSource;
        private string _keyFieldName = "Id";
        private string _parentFieldName = "ParentId";
        private object? _rootValue;
        private bool _autoGenerateColumns = true;

        public event EventHandler<WpfVirtualNodeExpandingEventArgs>? VirtualNodeExpanding;

        public object? DataSource
        {
            get => _dataSource;
            set { _dataSource = value; BindDataSource(); }
        }

        public IEnumerable? ItemsSource
        {
            get => _dataSource as IEnumerable;
            set => DataSource = value;
        }

        public string KeyFieldName
        {
            get => _keyFieldName;
            set => _keyFieldName = value ?? "Id";
        }

        public string ParentFieldName
        {
            get => _parentFieldName;
            set => _parentFieldName = value ?? "ParentId";
        }

        public object? RootValue
        {
            get => _rootValue;
            set => _rootValue = value;
        }

        public bool AutoGenerateColumns
        {
            get => _autoGenerateColumns;
            set => _autoGenerateColumns = value;
        }

        public void SetDataSource(IEnumerable source, string keyFieldName, string parentFieldName, object? rootValue = null)
        {
            _keyFieldName = keyFieldName ?? "Id";
            _parentFieldName = parentFieldName ?? "ParentId";
            _rootValue = rootValue;
            _dataSource = source;
            BindDataSource();
        }

        public void BindDataSource()
        {
            _model.Clear();
            if (!(_dataSource is IEnumerable seq))
            {
                InvalidateVisual();
                return;
            }

            var items = new List<object>();
            foreach (var obj in seq)
            {
                if (obj != null) items.Add(obj);
            }
            if (items.Count == 0)
            {
                InvalidateVisual();
                return;
            }

            var itemType = items[0].GetType();
            var props = itemType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var keyProp = itemType.GetProperty(_keyFieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            var parentProp = itemType.GetProperty(_parentFieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

            if (_autoGenerateColumns && _columns.Count == 0)
            {
                foreach (var p in props)
                {
                    if (string.Equals(p.Name, _parentFieldName, StringComparison.OrdinalIgnoreCase)) continue;
                    _columns.Add(new ZeroColumn(p.Name, p.Name, 140));
                }
            }

            var nodesByKey = new Dictionary<string, TreeNode>(StringComparer.OrdinalIgnoreCase);
            var pending = new List<(TreeNode Node, string? ParentKey)>();

            foreach (var item in items)
            {
                var node = new TreeNode { Tag = item };
                for (int c = 0; c < _columns.Count; c++)
                {
                    var prop = itemType.GetProperty(_columns[c].FieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                    node.SetValue(c, prop?.GetValue(item)?.ToString() ?? string.Empty);
                }

                string? key = keyProp?.GetValue(item)?.ToString();
                string? parentKey = parentProp?.GetValue(item)?.ToString();
                if (!string.IsNullOrEmpty(key)) nodesByKey[key!] = node;
                pending.Add((node, parentKey));
            }

            string? rootStr = _rootValue?.ToString();
            foreach (var entry in pending)
            {
                bool isRoot = string.IsNullOrEmpty(entry.ParentKey) ||
                              (rootStr != null && string.Equals(entry.ParentKey, rootStr, StringComparison.OrdinalIgnoreCase)) ||
                              !nodesByKey.ContainsKey(entry.ParentKey!);
                if (isRoot)
                {
                    _model.AddRoot(entry.Node);
                }
                else
                {
                    nodesByKey[entry.ParentKey!].AddChild(entry.Node);
                }
            }

            _model.Invalidate();
            if (_showFooter) RecalculateSummaries();
            InvalidateVisual();
        }

        public bool TriggerLazyLoad(TreeNode node)
        {
            if (node == null) return false;
            var args = new WpfVirtualNodeExpandingEventArgs(node);
            VirtualNodeExpanding?.Invoke(this, args);
            if (!args.Cancel)
            {
                _model.Invalidate();
                InvalidateVisual();
                return true;
            }
            return false;
        }
    }
}
