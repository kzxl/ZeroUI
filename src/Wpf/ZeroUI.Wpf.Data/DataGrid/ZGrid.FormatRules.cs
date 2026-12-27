using System.Collections.ObjectModel;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Alias of <see cref="ConditionalRules"/> matching WinForms <c>ZGrid.FormatRules</c>.
        /// </summary>
        public ObservableCollection<ConditionalFormattingRule> FormatRules => _conditionalRules;
    }
}
