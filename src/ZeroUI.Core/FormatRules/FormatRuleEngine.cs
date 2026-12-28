using System;
using System.Collections.Generic;
using System.Globalization;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.FormatRules
{
    /// <summary>
    /// Precomputed per-column summary statistics required by TopN, BottomN, AboveAverage, and BelowAverage rules.
    /// </summary>
    public readonly struct ColumnRuleStats
    {
        public readonly double Min;
        public readonly double Max;
        public readonly double Average;
        public readonly double TopThreshold;
        public readonly double BottomThreshold;
        public readonly bool IsValid;

        public ColumnRuleStats(double min, double max, double average, double topThreshold, double bottomThreshold, bool isValid = true)
        {
            Min = min;
            Max = max;
            Average = average;
            TopThreshold = topThreshold;
            BottomThreshold = bottomThreshold;
            IsValid = isValid;
        }

        public static ColumnRuleStats Empty => default;
    }

    /// <summary>
    /// Evaluates <see cref="ConditionalFormattingRule"/> items into a <see cref="CellStyleToken"/>
    /// for visible cells only. First matching highlight wins; color-scale, data-bar, and icon-set may still apply.
    /// </summary>
    public static class FormatRuleEngine
    {
        public static bool TryApply(
            IReadOnlyList<ConditionalFormattingRule> rules,
            int columnIndex,
            ReadOnlySpan<char> cellText,
            out CellStyleToken token)
        {
            return TryApply(rules, columnIndex, cellText, ColumnRuleStats.Empty, out token);
        }

        public static bool TryApply(
            IReadOnlyList<ConditionalFormattingRule> rules,
            int columnIndex,
            ReadOnlySpan<char> cellText,
            ColumnRuleStats stats,
            out CellStyleToken token)
        {
            token = CellStyleToken.Empty;
            if (rules == null || rules.Count == 0)
                return false;

            bool matched = false;
            double? numeric = null;

            for (int i = 0; i < rules.Count; i++)
            {
                ConditionalFormattingRule rule = rules[i];
                if (rule == null)
                    continue;
                if (rule.ColumnIndex >= 0 && rule.ColumnIndex != columnIndex)
                    continue;

                if (rule.RuleType == ConditionalRuleType.Highlight)
                {
                    if (ConditionalFormattingRule.IsTextOperator(rule.Operator))
                    {
                        if (rule.EvaluateText(cellText, out uint back, out uint text))
                        {
                            ApplyArgb(ref token, back, text);
                            if (rule.IsBold) token.IsBold = true;
                            matched = true;
                            break;
                        }
                    }
                    else if (ConditionalFormattingRule.IsStatisticalOperator(rule.Operator))
                    {
                        if (!stats.IsValid)
                            continue;
                        if (!numeric.HasValue)
                            numeric = TryParseDouble(cellText);
                        if (numeric.HasValue && MatchesStatisticalRule(rule.Operator, numeric.Value, stats))
                        {
                            ApplyArgb(ref token, rule.BackColor, rule.TextColor);
                            if (rule.IsBold) token.IsBold = true;
                            matched = true;
                            break;
                        }
                    }
                    else
                    {
                        if (!numeric.HasValue)
                            numeric = TryParseDouble(cellText);
                        if (numeric.HasValue && rule.EvaluateNumeric(numeric.Value, out uint back, out uint text))
                        {
                            ApplyArgb(ref token, back, text);
                            if (rule.IsBold) token.IsBold = true;
                            matched = true;
                            break;
                        }
                    }
                }
                else if (rule.RuleType == ConditionalRuleType.ColorScale)
                {
                    if (!numeric.HasValue)
                        numeric = TryParseDouble(cellText);
                    if (numeric.HasValue && rule.EvaluateNumeric(numeric.Value, out uint back, out uint text))
                    {
                        ApplyArgb(ref token, back, text);
                        if (rule.IsBold) token.IsBold = true;
                        matched = true;
                    }
                }
                else if (rule.RuleType == ConditionalRuleType.DataBar)
                {
                    if (!numeric.HasValue)
                        numeric = TryParseDouble(cellText);
                    if (numeric.HasValue && rule.MaxScaleValue > rule.MinScaleValue)
                    {
                        double ratio = (numeric.Value - rule.MinScaleValue) / (rule.MaxScaleValue - rule.MinScaleValue);
                        if (ratio < 0.0) ratio = 0.0;
                        if (ratio > 1.0) ratio = 1.0;
                        token.DataBarPercent = (float)ratio;
                        if (rule.DataBarColor != 0)
                            token.DataBarColorBgr = ArgbToBgr(rule.DataBarColor);
                        matched = true;
                    }
                }
                else if (rule.RuleType == ConditionalRuleType.IconSet)
                {
                    if (!numeric.HasValue)
                        numeric = TryParseDouble(cellText);
                    if (numeric.HasValue)
                    {
                        int iconIndex = rule.EvaluateIconIndex(numeric.Value);
                        if (iconIndex >= 0)
                        {
                            token.HasIcon = true;
                            token.IconIndex = iconIndex;
                            token.IconSetStyle = rule.IconSetStyle;
                            matched = true;
                        }
                    }
                }
            }

            return matched;
        }

        private static bool MatchesStatisticalRule(ConditionOperator op, double value, ColumnRuleStats stats)
        {
            switch (op)
            {
                case ConditionOperator.TopN:
                    return value >= stats.TopThreshold;
                case ConditionOperator.BottomN:
                    return value <= stats.BottomThreshold;
                case ConditionOperator.AboveAverage:
                    return value > stats.Average;
                case ConditionOperator.BelowAverage:
                    return value < stats.Average;
                default:
                    return false;
            }
        }

        /// <summary>Converts 0xAARRGGBB rule colors into Win32 BGR used by <see cref="CellValueBuffer"/>.</summary>
        public static uint ArgbToBgr(uint argb)
        {
            byte r = (byte)((argb >> 16) & 0xFF);
            byte g = (byte)((argb >> 8) & 0xFF);
            byte b = (byte)(argb & 0xFF);
            return (uint)(r | (g << 8) | (b << 16));
        }

        private static void ApplyArgb(ref CellStyleToken token, uint backArgb, uint textArgb)
        {
            if (backArgb != 0)
            {
                token.BackColorBgr = ArgbToBgr(backArgb);
                token.HasBackground = true;
            }
            if (textArgb != 0)
            {
                token.TextColorBgr = ArgbToBgr(textArgb);
                token.HasTextColor = true;
            }
        }

        private static double? TryParseDouble(ReadOnlySpan<char> text)
        {
            if (text.IsEmpty)
                return null;
#if NET8_0_OR_GREATER
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return value;
#else
            if (double.TryParse(text.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                return value;
#endif
            return null;
        }
    }
}
