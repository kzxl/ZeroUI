using System;
using System.Collections.Generic;
using System.Text;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private bool _showFilterPanel;
        private string _filterSummaryText = "No active filters";

        /// <summary>
        /// Gets or sets whether the filter summary panel is visible.
        /// </summary>
        public bool ShowFilterPanel
        {
            get => _showFilterPanel;
            set
            {
                if (_showFilterPanel == value) return;
                _showFilterPanel = value;
                if (_showFilterPanel)
                {
                    RefreshFilterPanelSummary();
                }
                RequestInvalidateVisual();
            }
        }

        /// <summary>
        /// Gets the human-readable summary of active text and distinct-value column filters.
        /// </summary>
        public string FilterSummaryText => _filterSummaryText;

        /// <summary>
        /// Clears all active text expression filters and distinct-value filters.
        /// </summary>
        public void ClearFilters()
        {
            bool changed = _columnDistinctFilters.Count > 0 || _columnTextFilters.Count > 0;
            _columnDistinctFilters.Clear();
            _columnTextFilters.Clear();
            if (changed)
            {
                ReapplyAllFilters();
            }
            RefreshFilterPanelSummary();
            RequestInvalidateVisual();
        }

        /// <summary>
        /// Rebuilds <see cref="FilterSummaryText"/> from active column filter dictionaries.
        /// </summary>
        public void RefreshFilterPanelSummary()
        {
            var parts = new List<string>();
            foreach (var kv in _columnTextFilters)
            {
                if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                parts.Add($"{GetColumnCaptionSafe(kv.Key)}: {kv.Value.Trim()}");
            }

            foreach (var kv in _columnDistinctFilters)
            {
                if (kv.Value == null || kv.Value.Count == 0) continue;
                var sb = new StringBuilder();
                int i = 0;
                foreach (string val in kv.Value)
                {
                    if (i > 0) sb.Append(", ");
                    sb.Append(val);
                    i++;
                    if (i >= 3)
                    {
                        int rem = kv.Value.Count - i;
                        if (rem > 0) sb.Append($" +{rem}");
                        break;
                    }
                }
                parts.Add($"{GetColumnCaptionSafe(kv.Key)}: {sb}");
            }

            _filterSummaryText = parts.Count == 0 ? "No active filters" : string.Join(" | ", parts);
        }

        private string GetColumnCaptionSafe(int colIndex)
        {
            if (colIndex < 0 || colIndex >= _columns.Count) return $"Col {colIndex}";
            var col = _columns[colIndex];
            if (!string.IsNullOrWhiteSpace(col.HeaderText)) return col.HeaderText;
            if (!string.IsNullOrWhiteSpace(col.FieldName)) return col.FieldName;
            return $"Col {colIndex}";
        }
    }
}
