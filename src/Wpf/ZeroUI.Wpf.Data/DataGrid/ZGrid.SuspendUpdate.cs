using System;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private int _updateSuspendCount;
        private bool _pendingInvalidate;

        /// <summary>
        /// Gets a value indicating whether visual/layout refreshes are suspended via <see cref="BeginUpdate"/>.
        /// </summary>
        public bool IsUpdating => _updateSuspendCount > 0;

        /// <summary>
        /// Suspends grid visual refreshes until a matching <see cref="EndUpdate"/> call completes.
        /// Nested calls are reference-counted.
        /// </summary>
        public void BeginUpdate()
        {
            _updateSuspendCount++;
        }

        /// <summary>
        /// Resumes grid visual refreshes after <see cref="BeginUpdate"/> and invalidates once if needed.
        /// </summary>
        public void EndUpdate()
        {
            if (_updateSuspendCount <= 0)
            {
                _updateSuspendCount = 0;
                return;
            }

            _updateSuspendCount--;
            if (_updateSuspendCount == 0 && _pendingInvalidate)
            {
                _pendingInvalidate = false;
                InvalidateVisual();
            }
        }

        internal void RequestInvalidateVisual()
        {
            if (_updateSuspendCount > 0)
            {
                _pendingInvalidate = true;
                return;
            }

            InvalidateVisual();
        }
    }
}
