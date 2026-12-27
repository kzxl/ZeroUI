using System;
using System.Collections.Generic;
using System.Text;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    /// <summary>
    /// Event arguments for supplying or committing unbound column values in WPF <see cref="ZGrid"/>.
    /// </summary>
    public sealed class CustomUnboundColumnDataEventArgs : EventArgs
    {
        public int ModelRowIndex { get; private set; }
        public int ColumnIndex { get; private set; }
        public ZeroColumn Column { get; private set; }
        public bool IsGet { get; private set; }
        public object? Value { get; set; }

        public CustomUnboundColumnDataEventArgs(int modelRowIndex, int columnIndex, ZeroColumn column, bool isGet, object? value)
        {
            ModelRowIndex = modelRowIndex;
            ColumnIndex = columnIndex;
            Column = column;
            IsGet = isGet;
            Value = value;
        }
    }

    public partial class ZGrid
    {
        private readonly Dictionary<(int Row, int Col), object?> _unboundValues = new Dictionary<(int, int), object?>();
        private readonly Dictionary<string, UnboundSegment[]> _parsedUnboundExpressions =
            new Dictionary<string, UnboundSegment[]>(StringComparer.Ordinal);

        private readonly struct UnboundSegment
        {
            public readonly string Text;
            public readonly bool IsField;

            public UnboundSegment(string text, bool isField)
            {
                Text = text;
                IsField = isField;
            }
        }

        public event EventHandler<CustomUnboundColumnDataEventArgs>? CustomUnboundColumnData;

        /// <summary>
        /// Sets a cached value for an unbound column cell.
        /// </summary>
        public void SetUnboundValue(int modelRow, int columnIndex, object? value)
        {
            _unboundValues[(modelRow, columnIndex)] = value;
            if (columnIndex >= 0 && columnIndex < _columns.Count)
            {
                CustomUnboundColumnData?.Invoke(this, new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, _columns[columnIndex], false, value));
            }
            RequestInvalidateVisual();
        }

        /// <summary>
        /// Returns display text for a model row and column, resolving unbound expressions and events.
        /// </summary>
        public string GetModelCellDisplayText(int modelRow, int columnIndex)
        {
            CellValueBuffer buffer = new CellValueBuffer();
            GetCellValueResolved(modelRow, columnIndex, ref buffer);
            return buffer.Text.ToString();
        }

        private void GetCellValueResolved(int modelRow, int columnIndex, ref CellValueBuffer buffer)
        {
            if (_dataSource == null || columnIndex < 0 || columnIndex >= _columns.Count)
            {
                buffer.Reset();
                return;
            }

            ZeroColumn column = _columns[columnIndex];
            if (!column.IsUnbound)
            {
                _dataSource.GetCellValue(modelRow, columnIndex, ref buffer);
                return;
            }

            buffer.Reset();
            object? value = null;
            if (_unboundValues.TryGetValue((modelRow, columnIndex), out object? stored))
            {
                value = stored;
            }

            if (CustomUnboundColumnData != null)
            {
                var args = new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, true, value);
                CustomUnboundColumnData.Invoke(this, args);
                value = args.Value;
            }

            if (value == null && !string.IsNullOrEmpty(column.UnboundExpression))
            {
                value = EvaluateUnboundExpression(modelRow, column.UnboundExpression!);
            }

            if (value != null)
            {
                string text = value as string ?? value.ToString() ?? string.Empty;
                buffer.Text = text.AsSpan();
            }
        }

        private string EvaluateUnboundExpression(int modelRow, string expression)
        {
            if (!_parsedUnboundExpressions.TryGetValue(expression, out var segments))
            {
                segments = ParseUnboundExpression(expression);
                _parsedUnboundExpressions[expression] = segments;
            }

            var sb = new StringBuilder(expression.Length + 16);
            CellValueBuffer tempBuf = new CellValueBuffer();
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (!seg.IsField)
                {
                    sb.Append(seg.Text);
                    continue;
                }

                int fieldCol = FindColumnIndexByFieldName(seg.Text);
                if (fieldCol >= 0 && _dataSource != null)
                {
                    tempBuf.Reset();
                    _dataSource.GetCellValue(modelRow, fieldCol, ref tempBuf);
                    sb.Append(tempBuf.Text.ToString());
                }
            }

            return sb.ToString();
        }

        private int FindColumnIndexByFieldName(string fieldName)
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (string.Equals(_columns[i].FieldName, fieldName, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(_columns[i].HeaderText, fieldName, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private static UnboundSegment[] ParseUnboundExpression(string expression)
        {
            var list = new List<UnboundSegment>();
            int pos = 0;
            while (pos < expression.Length)
            {
                int open = expression.IndexOf('{', pos);
                if (open < 0)
                {
                    list.Add(new UnboundSegment(expression.Substring(pos), false));
                    break;
                }
                if (open > pos)
                {
                    list.Add(new UnboundSegment(expression.Substring(pos, open - pos), false));
                }
                int close = expression.IndexOf('}', open + 1);
                if (close < 0)
                {
                    list.Add(new UnboundSegment(expression.Substring(open), false));
                    break;
                }
                list.Add(new UnboundSegment(expression.Substring(open + 1, close - open - 1).Trim(), true));
                pos = close + 1;
            }
            return list.ToArray();
        }
    }
}
