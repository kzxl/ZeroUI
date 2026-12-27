using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Serializes the current column layout (order, widths, visibility, pin state, sort order) to JSON.
        /// </summary>
        public string SaveLayoutToJson()
        {
            return GridLayoutSerializer.SerializeToJson(_columns);
        }

        /// <summary>
        /// Restores a column layout previously produced by <see cref="SaveLayoutToJson"/>.
        /// </summary>
        public bool RestoreLayoutFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;

            var list = new List<ZeroColumn>(_columns);
            if (!GridLayoutSerializer.ApplyFromJson(json, list)) return false;

            ApplyReorderedColumns(list);
            return true;
        }

        /// <summary>
        /// Serializes the current column layout to XML using the shared Core schema.
        /// </summary>
        public string SaveLayoutToXml()
        {
            using var ms = new MemoryStream();
            GridLayoutSerializer.SerializeToXml(ms, _columns);
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        /// <summary>
        /// Restores a column layout previously produced by <see cref="SaveLayoutToXml"/>.
        /// </summary>
        public bool RestoreLayoutFromXml(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return false;

            var list = new List<ZeroColumn>(_columns);
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(xml));
            if (!GridLayoutSerializer.ApplyFromXml(ms, list)) return false;

            ApplyReorderedColumns(list);
            return true;
        }

        private void ApplyReorderedColumns(List<ZeroColumn> reordered)
        {
            BeginUpdate();
            try
            {
                _columns.Clear();
                for (int i = 0; i < reordered.Count; i++)
                {
                    _columns.Add(reordered[i]);
                }
                _pendingInvalidate = true;
            }
            finally
            {
                EndUpdate();
            }
        }
    }
}
