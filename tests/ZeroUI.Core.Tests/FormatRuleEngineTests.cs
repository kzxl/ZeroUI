using System;
using System.Collections.Generic;
using ZeroUI.Core.Data;
using ZeroUI.Core.FormatRules;
using Xunit;

namespace ZeroUI.Core.Tests
{
    public class FormatRuleEngineTests
    {
        [Fact]
        public void TryApply_HighlightGreaterThan_ProducesBgrToken()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule(0, ConditionOperator.GreaterThan, 100.0, 0xFFFF0000, 0xFFFFFFFF)
            };

            Assert.True(FormatRuleEngine.TryApply(rules, 0, "150".AsSpan(), out CellStyleToken token));
            Assert.True(token.HasBackground);
            Assert.True(token.HasTextColor);
            Assert.Equal(FormatRuleEngine.ArgbToBgr(0xFFFF0000), token.BackColorBgr);
            Assert.Equal(FormatRuleEngine.ArgbToBgr(0xFFFFFFFF), token.TextColorBgr);
        }

        [Fact]
        public void TryApply_SkipsOtherColumns()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule(2, ConditionOperator.GreaterThan, 10.0, 0xFF00FF00, 0)
            };

            Assert.False(FormatRuleEngine.TryApply(rules, 0, "50".AsSpan(), out _));
        }

        [Fact]
        public void TryApply_ContainsText_MatchesCaseInsensitive()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule
                {
                    ColumnIndex = 1,
                    RuleType = ConditionalRuleType.Highlight,
                    Operator = ConditionOperator.Contains,
                    TextPattern = "err",
                    BackColor = 0xFFFFFF00,
                    TextColor = 0xFF000000
                }
            };

            Assert.True(FormatRuleEngine.TryApply(rules, 1, "Critical ERROR".AsSpan(), out CellStyleToken token));
            Assert.True(token.HasBackground);
        }

        [Fact]
        public void ArgbToBgr_SwapsChannels()
        {
            // ARGB red 0xFFFF0000 -> BGR 0x000000FF
            Assert.Equal(0x000000FFu, FormatRuleEngine.ArgbToBgr(0xFFFF0000));
        }

        [Fact]
        public void CellStyleToken_Empty_HasNoIconOrDataBar()
        {
            CellStyleToken empty = CellStyleToken.Empty;
            Assert.False(empty.HasIcon);
            Assert.Equal(-1, empty.IconIndex);
            Assert.Equal(FormatIconSetStyle.None, empty.IconSetStyle);
            Assert.True(empty.DataBarPercent < 0f);
        }

        [Theory]
        [InlineData(ConditionOperator.NotContains, "err", "Nominal OK", true)]
        [InlineData(ConditionOperator.NotContains, "err", "Critical Error", false)]
        [InlineData(ConditionOperator.StartsWith, "WARN", "warning: pressure", true)]
        [InlineData(ConditionOperator.StartsWith, "WARN", "info: warning", false)]
        [InlineData(ConditionOperator.EndsWith, "OK", "Status OK", true)]
        [InlineData(ConditionOperator.EndsWith, "OK", "OK Status", false)]
        [InlineData(ConditionOperator.TextEqual, "active", "ACTIVE", true)]
        [InlineData(ConditionOperator.TextEqual, "active", "INACTIVE", false)]
        [InlineData(ConditionOperator.TextNotEqual, "active", "INACTIVE", true)]
        [InlineData(ConditionOperator.TextNotEqual, "active", "ACTIVE", false)]
        public void TryApply_ExtendedTextOperators_EvaluateCorrectly(
            ConditionOperator op, string pattern, string cellText, bool expected)
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule
                {
                    ColumnIndex = 0,
                    RuleType = ConditionalRuleType.Highlight,
                    Operator = op,
                    TextPattern = pattern,
                    BackColor = 0xFF112233,
                    TextColor = 0xFFFFFFFF,
                    IsBold = true
                }
            };

            bool matched = FormatRuleEngine.TryApply(rules, 0, cellText.AsSpan(), out CellStyleToken token);
            Assert.Equal(expected, matched);
            if (expected)
            {
                Assert.True(token.IsBold);
                Assert.True(token.HasBackground);
            }
        }

        [Fact]
        public void TryApply_StatisticalOperators_RespectColumnStats()
        {
            var stats = new ColumnRuleStats(min: 10, max: 100, average: 50, topThreshold: 90, bottomThreshold: 20);

            var topRule = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule { ColumnIndex = 0, Operator = ConditionOperator.TopN, BackColor = 0xFF00AA00, IsBold = true }
            };
            var bottomRule = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule { ColumnIndex = 0, Operator = ConditionOperator.BottomN, BackColor = 0xFFCC0000 }
            };
            var aboveAvgRule = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule { ColumnIndex = 0, Operator = ConditionOperator.AboveAverage, BackColor = 0xFF0088FF }
            };
            var belowAvgRule = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule { ColumnIndex = 0, Operator = ConditionOperator.BelowAverage, BackColor = 0xFFFF8800 }
            };

            Assert.True(FormatRuleEngine.TryApply(topRule, 0, "95".AsSpan(), stats, out CellStyleToken topTok));
            Assert.True(topTok.IsBold);
            Assert.False(FormatRuleEngine.TryApply(topRule, 0, "80".AsSpan(), stats, out _));
            Assert.False(FormatRuleEngine.TryApply(topRule, 0, "95".AsSpan(), ColumnRuleStats.Empty, out _));

            Assert.True(FormatRuleEngine.TryApply(bottomRule, 0, "15".AsSpan(), stats, out _));
            Assert.False(FormatRuleEngine.TryApply(bottomRule, 0, "25".AsSpan(), stats, out _));

            Assert.True(FormatRuleEngine.TryApply(aboveAvgRule, 0, "60".AsSpan(), stats, out _));
            Assert.False(FormatRuleEngine.TryApply(aboveAvgRule, 0, "40".AsSpan(), stats, out _));

            Assert.True(FormatRuleEngine.TryApply(belowAvgRule, 0, "40".AsSpan(), stats, out _));
            Assert.False(FormatRuleEngine.TryApply(belowAvgRule, 0, "60".AsSpan(), stats, out _));
        }

        [Fact]
        public void TryApply_DataBarColorAndIconSet_ProduceExpectedTokens()
        {
            var rules = new List<ConditionalFormattingRule>
            {
                new ConditionalFormattingRule
                {
                    ColumnIndex = 0,
                    RuleType = ConditionalRuleType.DataBar,
                    MinScaleValue = 0,
                    MaxScaleValue = 100,
                    DataBarColor = 0xFF22AA44
                },
                new ConditionalFormattingRule
                {
                    ColumnIndex = 0,
                    RuleType = ConditionalRuleType.IconSet,
                    IconSetStyle = FormatIconSetStyle.TrafficLights3,
                    MinScaleValue = 0,
                    MaxScaleValue = 100
                }
            };

            Assert.True(FormatRuleEngine.TryApply(rules, 0, "80".AsSpan(), out CellStyleToken high));
            Assert.Equal(0.8f, high.DataBarPercent, 3);
            Assert.Equal(FormatRuleEngine.ArgbToBgr(0xFF22AA44), high.DataBarColorBgr);
            Assert.True(high.HasIcon);
            Assert.Equal(2, high.IconIndex);
            Assert.Equal(FormatIconSetStyle.TrafficLights3, high.IconSetStyle);

            Assert.True(FormatRuleEngine.TryApply(rules, 0, "10".AsSpan(), out CellStyleToken low));
            Assert.True(low.HasIcon);
            Assert.Equal(0, low.IconIndex);

            Assert.True(FormatRuleEngine.TryApply(rules, 0, "50".AsSpan(), out CellStyleToken mid));
            Assert.True(mid.HasIcon);
            Assert.Equal(1, mid.IconIndex);
        }

        [Fact]
        public void EvaluateIconIndex_RatingStars_MapsAcrossFiveBuckets()
        {
            var rule = new ConditionalFormattingRule
            {
                RuleType = ConditionalRuleType.IconSet,
                IconSetStyle = FormatIconSetStyle.RatingStars,
                MinScaleValue = 0,
                MaxScaleValue = 100
            };

            Assert.Equal(0, rule.EvaluateIconIndex(0));
            Assert.Equal(2, rule.EvaluateIconIndex(50));
            Assert.Equal(4, rule.EvaluateIconIndex(100));
        }
    }
}
