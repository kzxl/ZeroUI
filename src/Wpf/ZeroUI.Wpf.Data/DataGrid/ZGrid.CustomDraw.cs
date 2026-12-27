using System;
using System.Windows.Media;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    /// <summary>
    /// Identifies the region being styled or drawn by WPF <see cref="ZGrid"/>.
    /// </summary>
    public enum ZGridDrawRegion
    {
        Row,
        Cell,
        Header
    }

    /// <summary>
    /// Event arguments for customizing row and cell appearance during WPF <see cref="ZGrid"/> rendering.
    /// </summary>
    public sealed class ZGridStyleEventArgs : EventArgs
    {
        public int RowHandle { get; internal set; }
        public int ModelRowIndex { get; internal set; }
        public int ColumnIndex { get; internal set; }
        public ZeroColumn? Column { get; internal set; }
        public bool IsSelected { get; internal set; }
        public bool IsGroupRow { get; internal set; }
        public Brush? Background { get; set; }
        public Brush? Foreground { get; set; }
    }

    public partial class ZGrid
    {
        /// <summary>
        /// Raised per visible row before painting when subscribed. Zero allocations when null.
        /// </summary>
        public event EventHandler<ZGridStyleEventArgs>? RowStyle;

        /// <summary>
        /// Raised per visible cell before painting when subscribed. Zero allocations when null.
        /// </summary>
        public event EventHandler<ZGridStyleEventArgs>? CellStyle;

        private ZGridStyleEventArgs? _styleArgsPool;

        internal ZGridStyleEventArgs RentStyleArgs(int rowHandle, int modelRow, int colIndex, ZeroColumn? col, bool isSelected, bool isGroupRow)
        {
            var args = _styleArgsPool ??= new ZGridStyleEventArgs();
            args.RowHandle = rowHandle;
            args.ModelRowIndex = modelRow;
            args.ColumnIndex = colIndex;
            args.Column = col;
            args.IsSelected = isSelected;
            args.IsGroupRow = isGroupRow;
            args.Background = null;
            args.Foreground = null;
            return args;
        }
    }
}
