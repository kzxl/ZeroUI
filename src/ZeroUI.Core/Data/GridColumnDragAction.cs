using System;

namespace ZeroUI.Core.Data
{
    /// <summary>
    /// Semantic outcome for an active column header drag operation inside <c>ZGrid</c>.
    /// </summary>
    public enum GridColumnDragAction
    {
        None = 0,
        Reorder = 1,
        Restore = 2,
        Group = 3,
        Hide = 4
    }

    /// <summary>
    /// Pure index math shared across WinForms and WPF <c>ZGrid</c> column drag-and-drop.
    /// </summary>
    public static class GridColumnReorderMath
    {
        /// <summary>
        /// Converts a visual "insert before <paramref name="insertBeforeIndex"/>" slot into the
        /// post-removal index suitable for <c>List.Insert</c>.
        /// </summary>
        public static int ComputeAdjustedInsertIndex(int sourceIndex, int insertBeforeIndex, int totalCount)
        {
            if (totalCount <= 0)
                return 0;

            if (sourceIndex < 0)
                return Math.Max(0, Math.Min(totalCount, insertBeforeIndex));

            int clampedInsert = Math.Max(0, Math.Min(totalCount, insertBeforeIndex));
            int adjusted = sourceIndex < clampedInsert ? clampedInsert - 1 : clampedInsert;
            return Math.Max(0, Math.Min(totalCount - 1, adjusted));
        }
    }
}
