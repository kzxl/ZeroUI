using System;

namespace ZeroUI.Core.Data
{
    public enum ConditionalRuleType
    {
        Highlight,
        ColorScale,
        DataBar,
        IconSet
    }

    public enum ConditionOperator
    {
        None,
        Equal,
        NotEqual,
        GreaterThan,
        GreaterThanOrEqual,
        LessThan,
        LessThanOrEqual,
        Between,
        Contains,
        NotContains,
        StartsWith,
        EndsWith,
        TextEqual,
        TextNotEqual,
        TopN,
        BottomN,
        AboveAverage,
        BelowAverage
    }

    public enum FormatIconSetStyle
    {
        None = 0,
        TrafficLights3 = 1,
        Arrows3 = 2,
        Flags3 = 3,
        RatingStars = 4
    }

    /// <summary>
    /// High-performance conditional formatting rule evaluated per cell during rendering without GC allocations.
    /// </summary>
    public class ConditionalFormattingRule
    {
        public int ColumnIndex { get; set; } = -1;
        public ConditionalRuleType RuleType { get; set; } = ConditionalRuleType.Highlight;
        public ConditionOperator Operator { get; set; } = ConditionOperator.GreaterThan;

        public double Value1 { get; set; }
        public double Value2 { get; set; }
        public string? TextPattern { get; set; }

        public uint BackColor { get; set; }
        public uint TextColor { get; set; }
        public bool IsBold { get; set; }
        public uint DataBarColor { get; set; }
        public FormatIconSetStyle IconSetStyle { get; set; } = FormatIconSetStyle.None;
        public int TopBottomCount { get; set; } = 10;

        public double MinScaleValue { get; set; }
        public double MaxScaleValue { get; set; }
        public uint MinColor { get; set; } = 0xFF2E7D32; // Greenish
        public uint MaxColor { get; set; } = 0xFFC62828; // Reddish

        public ConditionalFormattingRule()
        {
        }

        public ConditionalFormattingRule(int columnIndex, ConditionOperator op, double value1, uint backColor, uint textColor = 0)
        {
            ColumnIndex = columnIndex;
            RuleType = ConditionalRuleType.Highlight;
            Operator = op;
            Value1 = value1;
            BackColor = backColor;
            TextColor = textColor;
        }

        public bool EvaluateNumeric(double cellValue, out uint appliedBackColor, out uint appliedTextColor)
        {
            appliedBackColor = 0;
            appliedTextColor = 0;

            if (RuleType == ConditionalRuleType.Highlight)
            {
                bool match = false;
                switch (Operator)
                {
                    case ConditionOperator.Equal:
                        match = Math.Abs(cellValue - Value1) < 0.000001;
                        break;
                    case ConditionOperator.NotEqual:
                        match = Math.Abs(cellValue - Value1) >= 0.000001;
                        break;
                    case ConditionOperator.GreaterThan:
                        match = cellValue > Value1;
                        break;
                    case ConditionOperator.GreaterThanOrEqual:
                        match = cellValue >= Value1;
                        break;
                    case ConditionOperator.LessThan:
                        match = cellValue < Value1;
                        break;
                    case ConditionOperator.LessThanOrEqual:
                        match = cellValue <= Value1;
                        break;
                    case ConditionOperator.Between:
                        match = cellValue >= Value1 && cellValue <= Value2;
                        break;
                }

                if (match)
                {
                    appliedBackColor = BackColor;
                    appliedTextColor = TextColor;
                    return true;
                }
            }
            else if (RuleType == ConditionalRuleType.ColorScale)
            {
                if (MaxScaleValue > MinScaleValue)
                {
                    double ratio = (cellValue - MinScaleValue) / (MaxScaleValue - MinScaleValue);
                    if (ratio < 0.0) ratio = 0.0;
                    if (ratio > 1.0) ratio = 1.0;

                    appliedBackColor = InterpolateColor(MinColor, MaxColor, ratio);
                    appliedTextColor = 0xFFFFFFFF; // White text for color scale
                    return true;
                }
            }

            return false;
        }

        public bool EvaluateText(string? text, out uint appliedBackColor, out uint appliedTextColor)
        {
            if (text == null)
            {
                appliedBackColor = 0;
                appliedTextColor = 0;
                return false;
            }
            return EvaluateText(text.AsSpan(), out appliedBackColor, out appliedTextColor);
        }

        public bool EvaluateText(ReadOnlySpan<char> text, out uint appliedBackColor, out uint appliedTextColor)
        {
            appliedBackColor = 0;
            appliedTextColor = 0;

            if (RuleType != ConditionalRuleType.Highlight || string.IsNullOrEmpty(TextPattern))
                return false;

            bool match = false;
#if NET8_0_OR_GREATER
            ReadOnlySpan<char> pattern = TextPattern.AsSpan();
            switch (Operator)
            {
                case ConditionOperator.Contains:
                    match = text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.NotContains:
                    match = !text.Contains(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.StartsWith:
                    match = text.StartsWith(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.EndsWith:
                    match = text.EndsWith(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.TextEqual:
                    match = text.Equals(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.TextNotEqual:
                    match = !text.Equals(pattern, StringComparison.OrdinalIgnoreCase);
                    break;
            }
#else
            string str = text.ToString();
            switch (Operator)
            {
                case ConditionOperator.Contains:
                    match = str.IndexOf(TextPattern, StringComparison.OrdinalIgnoreCase) >= 0;
                    break;
                case ConditionOperator.NotContains:
                    match = str.IndexOf(TextPattern, StringComparison.OrdinalIgnoreCase) < 0;
                    break;
                case ConditionOperator.StartsWith:
                    match = str.StartsWith(TextPattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.EndsWith:
                    match = str.EndsWith(TextPattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.TextEqual:
                    match = string.Equals(str, TextPattern, StringComparison.OrdinalIgnoreCase);
                    break;
                case ConditionOperator.TextNotEqual:
                    match = !string.Equals(str, TextPattern, StringComparison.OrdinalIgnoreCase);
                    break;
            }
#endif
            if (match)
            {
                appliedBackColor = BackColor;
                appliedTextColor = TextColor;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Evaluates an icon index for <see cref="ConditionalRuleType.IconSet"/> rules.
        /// Returns -1 when no icon applies, 0..2 for 3-state sets, or 0..4 for 5-state rating stars.
        /// </summary>
        public int EvaluateIconIndex(double cellValue)
        {
            if (RuleType != ConditionalRuleType.IconSet || IconSetStyle == FormatIconSetStyle.None)
                return -1;
            if (MaxScaleValue <= MinScaleValue)
                return -1;

            double ratio = (cellValue - MinScaleValue) / (MaxScaleValue - MinScaleValue);
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;

            if (IconSetStyle == FormatIconSetStyle.RatingStars)
            {
                int starIndex = (int)Math.Floor(ratio * 5.0);
                return starIndex > 4 ? 4 : starIndex;
            }

            if (ratio < 1.0 / 3.0) return 0;
            if (ratio < 2.0 / 3.0) return 1;
            return 2;
        }

        public static bool IsTextOperator(ConditionOperator op)
        {
            switch (op)
            {
                case ConditionOperator.Contains:
                case ConditionOperator.NotContains:
                case ConditionOperator.StartsWith:
                case ConditionOperator.EndsWith:
                case ConditionOperator.TextEqual:
                case ConditionOperator.TextNotEqual:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsStatisticalOperator(ConditionOperator op)
        {
            switch (op)
            {
                case ConditionOperator.TopN:
                case ConditionOperator.BottomN:
                case ConditionOperator.AboveAverage:
                case ConditionOperator.BelowAverage:
                    return true;
                default:
                    return false;
            }
        }

        private static uint InterpolateColor(uint colorA, uint colorB, double factor)
        {
            byte a1 = (byte)((colorA >> 24) & 0xFF);
            byte r1 = (byte)((colorA >> 16) & 0xFF);
            byte g1 = (byte)((colorA >> 8) & 0xFF);
            byte b1 = (byte)(colorA & 0xFF);

            byte a2 = (byte)((colorB >> 24) & 0xFF);
            byte r2 = (byte)((colorB >> 16) & 0xFF);
            byte g2 = (byte)((colorB >> 8) & 0xFF);
            byte b2 = (byte)(colorB & 0xFF);

            byte a = (byte)(a1 + (a2 - a1) * factor);
            byte r = (byte)(r1 + (r2 - r1) * factor);
            byte g = (byte)(g1 + (g2 - g1) * factor);
            byte b = (byte)(b1 + (b2 - b1) * factor);

            return ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
        }
    }
}
