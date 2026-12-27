using System;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Common;

namespace ZeroUI.WinForms.DataGrid
{
    /// <summary>
    /// Attaches natural-language and shorthand smart search onto a WinForms <see cref="ZGrid"/>.
    /// Zero overhead when unused; delegates parsing to <see cref="SmartSearchEngine"/>.
    /// </summary>
    public sealed class ZSmartSearchBehavior
    {
        public ZGrid Grid { get; }
        public IZeroAiClient? Client { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }
        public SmartSearchTranslation? LastTranslation { get; private set; }

        public event EventHandler<SmartSearchTranslation>? SearchApplied;
        public event EventHandler<ZeroAiGuardrailResult>? SearchBlocked;

        public ZSmartSearchBehavior(ZGrid grid, IZeroAiClient? client = null, ZeroAiGuardrailPipeline? guardrails = null)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Client = client;
            Guardrails = guardrails;
        }

        public async Task<SmartSearchResult> ExecuteQueryAsync(string query, CancellationToken cancellationToken = default)
        {
            var result = await SmartSearchEngine.TranslateAsync(query, Grid.Columns, Client, Guardrails, cancellationToken)
                .ConfigureAwait(true);

            if (result.IsBlocked)
            {
                if (result.GuardrailResult != null)
                {
                    SearchBlocked?.Invoke(this, result.GuardrailResult);
                }
                return result;
            }

            LastTranslation = result.Translation;
            Grid.ClearAllColumnFilters();

            foreach (var kvp in result.Translation.ColumnFilters)
            {
                int colIndex = FindColumnIndex(kvp.Key);
                if (colIndex >= 0)
                {
                    Grid.SetColumnFilter(colIndex, kvp.Value);
                }
            }

            if (!string.IsNullOrEmpty(result.Translation.SortColumn))
            {
                int sortIdx = FindColumnIndex(result.Translation.SortColumn!);
                if (sortIdx >= 0)
                {
                    var dir = result.Translation.SortDescending ? SortDirection.Descending : SortDirection.Ascending;
                    await Grid.SortColumnAsync(sortIdx, dir).ConfigureAwait(true);
                }
            }

            SearchApplied?.Invoke(this, result.Translation);
            return result;
        }

        public void Clear()
        {
            LastTranslation = null;
            Grid.ClearAllColumnFilters();
        }

        private int FindColumnIndex(string name)
        {
            for (int i = 0; i < Grid.Columns.Count; i++)
            {
                var c = Grid.Columns[i];
                if (string.Equals(c.FieldName, name, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.HeaderText, name, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
