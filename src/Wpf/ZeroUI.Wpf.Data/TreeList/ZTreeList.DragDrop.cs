using System;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.TreeList
{
    public enum TreeListDropPosition
    {
        Before,
        After,
        Into
    }

    public sealed class WpfTreeListNodeDroppedEventArgs : EventArgs
    {
        public TreeNode DragNode { get; }
        public TreeNode TargetNode { get; }
        public TreeListDropPosition Position { get; }

        public WpfTreeListNodeDroppedEventArgs(TreeNode dragNode, TreeNode targetNode, TreeListDropPosition position)
        {
            DragNode = dragNode;
            TargetNode = targetNode;
            Position = position;
        }
    }

    public partial class ZTreeList
    {
        private bool _allowDragDrop;

        public event EventHandler<WpfTreeListNodeDroppedEventArgs>? NodeDropped;

        public bool AllowDragDrop
        {
            get => _allowDragDrop;
            set => _allowDragDrop = value;
        }

        /// <summary>
        /// Reparents <paramref name="source"/> relative to <paramref name="target"/> with cycle protection.
        /// </summary>
        public bool MoveNode(TreeNode source, TreeNode target, TreeListDropPosition position)
        {
            if (source == null || target == null || ReferenceEquals(source, target)) return false;
            if (IsDescendant(source, target)) return false;

            if (source.Parent != null)
                source.Parent.RemoveChild(source);
            else
                _model.RemoveRoot(source);

            if (position == TreeListDropPosition.Into)
            {
                target.AddChild(source);
                target.IsExpanded = true;
            }
            else if (target.Parent != null)
            {
                target.Parent.AddChild(source);
            }
            else
            {
                _model.AddRoot(source);
            }

            _model.Invalidate();
            if (_showFooter) RecalculateSummaries();
            InvalidateVisual();
            NodeDropped?.Invoke(this, new WpfTreeListNodeDroppedEventArgs(source, target, position));
            return true;
        }

        private static bool IsDescendant(TreeNode ancestor, TreeNode candidate)
        {
            var cur = candidate.Parent;
            while (cur != null)
            {
                if (ReferenceEquals(cur, ancestor)) return true;
                cur = cur.Parent;
            }
            return false;
        }
    }
}
