using System;
using System.Collections.Generic;

namespace ZeroUI.Core.Data
{
    /// <summary>
    /// Row descriptor for vertical multi-record grids (<c>ZVGrid</c>).
    /// Each row displays a field caption on the left and values across 1..N record columns.
    /// </summary>
    public class VGridRowDefinition
    {
        public string FieldName { get; set; } = string.Empty;
        public string Caption { get; set; } = string.Empty;
        public string? Category { get; set; }
        public bool ReadOnly { get; set; }
        public int RowHeight { get; set; } = 28;
        public string? FormatString { get; set; }
        public bool IsCategory { get; set; }
        public bool IsExpanded { get; set; } = true;
        public bool Visible { get; set; } = true;
        public List<VGridRowDefinition> Children { get; } = new List<VGridRowDefinition>();
        public object? Tag { get; set; }

        public VGridRowDefinition() { }

        public VGridRowDefinition(string fieldName, string? caption = null, bool isCategory = false)
        {
            FieldName = fieldName ?? string.Empty;
            Caption = string.IsNullOrEmpty(caption) ? FieldName : caption!;
            IsCategory = isCategory;
        }
    }

    public sealed class VGridCellValueChangedEventArgs : EventArgs
    {
        public VGridRowDefinition Row { get; }
        public int RecordIndex { get; }
        public object? OldValue { get; }
        public object? NewValue { get; }

        public VGridCellValueChangedEventArgs(VGridRowDefinition row, int recordIndex, object? oldValue, object? newValue)
        {
            Row = row;
            RecordIndex = recordIndex;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }
}
