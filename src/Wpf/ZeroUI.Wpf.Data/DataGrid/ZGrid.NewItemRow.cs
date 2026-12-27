using System;

namespace ZeroUI.Wpf.DataGrid
{
    public enum ZGridNewItemRowPosition
    {
        None,
        Top,
        Bottom
    }

    public sealed class NewItemRowEventArgs : EventArgs
    {
        public NewItemRowEventArgs(ZGridNewItemRowPosition position)
        {
            Position = position;
        }

        public ZGridNewItemRowPosition Position { get; }
        public object? NewItem { get; set; }
        public bool Cancel { get; set; }
    }

    public partial class ZGrid
    {
        private bool _showNewItemRow;
        private ZGridNewItemRowPosition _newItemRowPosition = ZGridNewItemRowPosition.Top;
        private string _newItemRowPrompt = "Click here to add a new row...";

        public event EventHandler<NewItemRowEventArgs>? NewItemRowAdding;
        public event EventHandler<NewItemRowEventArgs>? NewItemRowCommitted;

        public bool ShowNewItemRow
        {
            get => _showNewItemRow;
            set
            {
                if (_showNewItemRow == value) return;
                _showNewItemRow = value;
                RequestInvalidateVisual();
            }
        }

        public ZGridNewItemRowPosition NewItemRowPosition
        {
            get => _newItemRowPosition;
            set
            {
                if (_newItemRowPosition == value) return;
                _newItemRowPosition = value;
                RequestInvalidateVisual();
            }
        }

        public string NewItemRowPrompt
        {
            get => _newItemRowPrompt;
            set
            {
                _newItemRowPrompt = value ?? string.Empty;
                RequestInvalidateVisual();
            }
        }

        public int NewItemRowBandHeight => _showNewItemRow && _newItemRowPosition != ZGridNewItemRowPosition.None ? _rowHeight : 0;

        public bool ActivateNewItemRow()
        {
            if (!_showNewItemRow || _newItemRowPosition == ZGridNewItemRowPosition.None)
            {
                return false;
            }

            var args = new NewItemRowEventArgs(_newItemRowPosition);
            NewItemRowAdding?.Invoke(this, args);
            if (args.Cancel)
            {
                return false;
            }

            NewItemRowCommitted?.Invoke(this, args);
            RequestInvalidateVisual();
            return true;
        }
    }
}
