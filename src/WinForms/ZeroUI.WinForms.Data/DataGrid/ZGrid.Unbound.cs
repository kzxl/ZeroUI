using System;
using System.Collections.Generic;
using System.Text;
using ZeroUI.Core.Data;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>Arguments for supplying or committing unbound column values.</summary>
    /// <remarks>
    /// For value requests (<see cref="IsGet"/> = true) the grid reuses a single instance per grid, so handlers
    /// must not retain the arguments beyond the event invocation.
    /// </remarks>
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

        internal void Reset(int modelRowIndex, int columnIndex, ZeroColumn column, bool isGet, object? value)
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

        // Reused per-cell allocations for unbound resolution.
        private CustomUnboundColumnDataEventArgs? _unboundGetArgs;
        private bool _unboundGetArgsInUse;
        private StringBuilder? _unboundExpressionBuilder;
        private readonly Dictionary<string, UnboundExpressionSegment[]> _parsedUnboundExpressions =
            new Dictionary<string, UnboundExpressionSegment[]>(StringComparer.Ordinal);

        /// <summary>A literal run or a {FieldName} placeholder of a pre-parsed unbound expression.</summary>
        private readonly struct UnboundExpressionSegment
        {
            public readonly string Text;
            public readonly bool IsField;

            public UnboundExpressionSegment(string text, bool isField)
            {
                Text = text;
                IsField = isField;
            }
        }

        /// <summary>
        /// Raised when an unbound column needs a value (IsGet=true) or when an edited value is committed (IsGet=false).
        /// </summary>
        public event EventHandler<CustomUnboundColumnDataEventArgs>? CustomUnboundColumnData;

        /// <summary>Returns display text for a model row/column, including unbound resolution.</summary>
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

            object? value = null;
            if (_unboundValues.TryGetValue((modelRow, columnIndex), out object? stored))
                value = stored;

            var handler = CustomUnboundColumnData;
            if (handler != null)
            {
                // A single argument instance is recycled for value requests to avoid per-cell allocations.
                // Re-entrant requests (a handler resolving another unbound cell) get a private instance.
                CustomUnboundColumnDataEventArgs args;
                bool pooled = !_unboundGetArgsInUse;
                if (pooled)
                {
                    args = _unboundGetArgs ??= new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, isGet: true, value);
                    args.Reset(modelRow, columnIndex, column, isGet: true, value);
                    _unboundGetArgsInUse = true;
                }
                else
                {
                    args = new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, isGet: true, value);
                }

                try
                {
                    handler(this, args);
                    value = args.Value;
                }
                finally
                {
                    if (pooled)
                    {
                        args.Value = null;
                        _unboundGetArgsInUse = false;
                    }
                }
            }

            if (value == null && !string.IsNullOrEmpty(column.UnboundExpression))
                value = EvaluateUnboundExpression(modelRow, column.UnboundExpression!);

            string text = value as string ?? value?.ToString() ?? string.Empty;
            buffer.Text = text.AsSpan();
        }

        private void SetUnboundCellValue(int modelRow, int columnIndex, object? value)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count)
                return;

            ZeroColumn column = _columns[columnIndex];
            if (!column.IsUnbound)
                return;

            _unboundValues[(modelRow, columnIndex)] = value;
            var args = new CustomUnboundColumnDataEventArgs(modelRow, columnIndex, column, isGet: false, value);
            CustomUnboundColumnData?.Invoke(this, args);
        }

        private string EvaluateUnboundExpression(int modelRow, string expression)
        {
            if (_dataSource == null || expression.IndexOf('{') < 0)
                return expression;

            UnboundExpressionSegment[] segments = GetParsedUnboundExpression(expression);

            var sb = _unboundExpressionBuilder ??= new StringBuilder(expression.Length + 16);
            sb.Clear();
            for (int s = 0; s < segments.Length; s++)
            {
                UnboundExpressionSegment segment = segments[s];
                if (!segment.IsField)
                {
                    sb.Append(segment.Text);
                    continue;
                }

                int col = FindColumnIndexByFieldName(segment.Text);
                if (col >= 0)
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    _dataSource.GetCellValue(modelRow, col, ref buf);
                    AppendSpan(sb, buf.Text);
                }
            }

            string result = sb.ToString();
            if (sb.Capacity > 1024) _unboundExpressionBuilder = null; // Do not pin oversized buffers.
            return result;
        }

        /// <summary>
        /// Splits an unbound expression into literal and {FieldName} segments once, caching the result per expression
        /// text so per-cell evaluation performs no Substring allocations. An unterminated '{' is kept as a literal.
        /// </summary>
        private UnboundExpressionSegment[] GetParsedUnboundExpression(string expression)
        {
            if (_parsedUnboundExpressions.TryGetValue(expression, out var cached))
                return cached;

            var segments = new List<UnboundExpressionSegment>();
            var literal = new StringBuilder();
            int i = 0;
            while (i < expression.Length)
            {
                char ch = expression[i];
                if (ch == '{')
                {
                    int end = expression.IndexOf('}', i + 1);
                    if (end < 0)
                    {
                        literal.Append(expression, i, expression.Length - i);
                        break;
                    }

                    if (literal.Length > 0)
                    {
                        segments.Add(new UnboundExpressionSegment(literal.ToString(), isField: false));
                        literal.Clear();
                    }
                    segments.Add(new UnboundExpressionSegment(expression.Substring(i + 1, end - i - 1), isField: true));
                    i = end + 1;
                    continue;
                }

                literal.Append(ch);
                i++;
            }

            if (literal.Length > 0)
                segments.Add(new UnboundExpressionSegment(literal.ToString(), isField: false));

            var parsed = segments.ToArray();
            if (_parsedUnboundExpressions.Count >= 256) _parsedUnboundExpressions.Clear();
            _parsedUnboundExpressions[expression] = parsed;
            return parsed;
        }

        private static unsafe void AppendSpan(StringBuilder sb, ReadOnlySpan<char> text)
        {
            if (text.IsEmpty) return;
#if NETFRAMEWORK
            fixed (char* p = text)
            {
                sb.Append(p, text.Length);
            }
#else
            sb.Append(text);
#endif
        }

        private int FindColumnIndexByFieldName(string fieldName)
        {
            for (int c = 0; c < _columns.Count; c++)
            {
                if (string.Equals(_columns[c].FieldName, fieldName, StringComparison.OrdinalIgnoreCase))
                    return c;
            }
            return -1;
        }
    }
}
