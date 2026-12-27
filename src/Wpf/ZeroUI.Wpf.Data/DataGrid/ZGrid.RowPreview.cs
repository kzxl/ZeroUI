using System;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    public sealed class PreviewRowContentEventArgs : EventArgs
    {
        public int VisualRowIndex { get; internal set; }
        public int ModelRowIndex { get; internal set; }
        public string? PreviewText { get; set; }
    }

    public partial class ZGrid
    {
        private string? _previewFieldName;
        private int _previewRowExtraHeight = 20;

        public event EventHandler<PreviewRowContentEventArgs>? PreviewRowContent;

        public string? PreviewFieldName
        {
            get => _previewFieldName;
            set
            {
                if (string.Equals(_previewFieldName, value, StringComparison.Ordinal)) return;
                _previewFieldName = value;
                RequestInvalidateVisual();
            }
        }

        public int PreviewRowExtraHeight
        {
            get => _previewRowExtraHeight;
            set
            {
                int clamped = Math.Max(14, Math.Min(120, value));
                if (_previewRowExtraHeight == clamped) return;
                _previewRowExtraHeight = clamped;
                RequestInvalidateVisual();
            }
        }

        public bool IsRowPreviewEnabled => !string.IsNullOrWhiteSpace(_previewFieldName) || PreviewRowContent != null;

        public string? GetRowPreviewText(int visualRow)
        {
            if (!IsRowPreviewEnabled || _dataSource == null || visualRow < 0 || visualRow >= VisualRowCount)
            {
                return null;
            }

            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0) return null;

            string? text = null;
            if (!string.IsNullOrWhiteSpace(_previewFieldName))
            {
                int colIdx = FindColumnIndexByFieldName(_previewFieldName!);
                if (colIdx >= 0)
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    GetCellValueResolved(modelRow, colIdx, ref buf);
                    text = buf.Text.ToString();
                }
            }

            if (PreviewRowContent != null)
            {
                var args = new PreviewRowContentEventArgs
                {
                    VisualRowIndex = visualRow,
                    ModelRowIndex = modelRow,
                    PreviewText = text
                };
                PreviewRowContent.Invoke(this, args);
                text = args.PreviewText;
            }

            return text;
        }
    }
}
