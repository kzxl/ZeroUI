using System;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace ZeroUI.Core.DataGrid
{
    /// <summary>
    /// Pre-parsed grid auto-filter criterion. Parsing (trim, operator detection, numeric conversion)
    /// runs once per filter pass so per-cell matching performs span comparisons without heap allocations.
    /// </summary>
    public readonly struct ParsedGridFilter
    {
        public readonly string Query;
        public readonly bool IsNumeric;
        public readonly char Operator;
        public readonly bool HasEqual;
        public readonly double Target;

        private ParsedGridFilter(string query, bool isNumeric, char op, bool hasEqual, double target)
        {
            Query = query;
            IsNumeric = isNumeric;
            Operator = op;
            HasEqual = hasEqual;
            Target = target;
        }

        public static ParsedGridFilter Parse(string? raw)
        {
            string query = (raw ?? string.Empty).Trim();

            if (query.Length > 1 && (query[0] == '>' || query[0] == '<' || query[0] == '='))
            {
                bool hasEqual = query[1] == '=';
                char op = query[0];
                string numStr = query.Substring(hasEqual ? 2 : 1).Trim();
                if (double.TryParse(numStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double target))
                {
                    return new ParsedGridFilter(query, true, op, hasEqual, target);
                }
            }

            return new ParsedGridFilter(query, false, '\0', false, 0d);
        }
    }

    /// <summary>
    /// Platform-neutral, allocation-free cell filter matching and invariant numeric span parsing.
    /// Shared by WinForms and WPF <c>ZGrid</c> implementations.
    /// </summary>
    public static class GridFilterEngine
    {
        public static bool Matches(ReadOnlySpan<char> cellText, in ParsedGridFilter filter)
        {
            if (filter.Query.Length == 0) return true;
            if (cellText.IsEmpty) return false;

            if (filter.IsNumeric && TryParseCellNumber(cellText, out double cellNum))
            {
                char op = filter.Operator;
                double targetNum = filter.Target;
                if (op == '>' && filter.HasEqual) return cellNum >= targetNum;
                if (op == '>') return cellNum > targetNum;
                if (op == '<' && filter.HasEqual) return cellNum <= targetNum;
                if (op == '<') return cellNum < targetNum;
                if (op == '=') return Math.Abs(cellNum - targetNum) < 0.00001;
            }

            return cellText.IndexOf(filter.Query.AsSpan(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Parses a numeric cell value for filter comparison: group separators are removed and
        /// currency / unit decorations ('$', ' ', 'p', 'c', 's') are trimmed from both ends.
        /// </summary>
        public static bool TryParseCellNumber(ReadOnlySpan<char> text, out double value)
        {
            int start = 0;
            int end = text.Length - 1;
            while (start <= end && (text[start] == ',' || IsFilterTrimChar(text[start]))) start++;
            while (end >= start && (text[end] == ',' || IsFilterTrimChar(text[end]))) end--;

            if (start > end)
            {
                value = 0d;
                return false;
            }

            return TryParseInvariantNumber(text.Slice(start, end - start + 1), stripGroupSeparators: true, out value);
        }

        /// <summary>
        /// Parses an invariant-culture number from a span without allocating on modern runtimes.
        /// When <paramref name="stripGroupSeparators"/> is true, ',' characters are removed first.
        /// </summary>
        public static bool TryParseInvariantNumber(ReadOnlySpan<char> text, bool stripGroupSeparators, out double value)
        {
            if (text.IsEmpty)
            {
                value = 0d;
                return false;
            }

            if (stripGroupSeparators && text.IndexOf(',') >= 0)
            {
                if (text.Length <= 128)
                {
                    Span<char> scratch = stackalloc char[text.Length];
                    int len = 0;
                    for (int i = 0; i < text.Length; i++)
                    {
                        char ch = text[i];
                        if (ch != ',') scratch[len++] = ch;
                    }
                    return TryParseInvariantSpan(scratch.Slice(0, len), out value);
                }

                return TryParseInvariantSpan(text.ToString().Replace(",", string.Empty).AsSpan(), out value);
            }

            return TryParseInvariantSpan(text, out value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryParseInvariantSpan(ReadOnlySpan<char> text, out double value)
        {
#if NETFRAMEWORK || NETSTANDARD2_0
            return double.TryParse(text.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out value);
#else
            return double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsFilterTrimChar(char ch) => ch == '$' || ch == ' ' || ch == 'p' || ch == 'c' || ch == 's';
    }
}
