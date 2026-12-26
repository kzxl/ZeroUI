using System.Collections.Generic;

namespace ZeroUI.Core.Icons
{
    /// <summary>
    /// Normalized 16x16 vector SVG path data for every <see cref="IconKey"/> glyph.
    /// Pure BCL Single Source of Truth shared by WPF, WinForms, and web/report renderers.
    /// </summary>
    public static class ZeroSvgPaths
    {
        private static readonly Dictionary<IconKey, string> Paths = new Dictionary<IconKey, string>
        {
            // CRUD & Actions
            [IconKey.Add] = "M8 2.5V13.5 M2.5 8H13.5",
            [IconKey.Edit] = "M11.2 2.3L13.7 4.8L5.3 13.2H2.8V10.7L11.2 2.3Z M9.7 3.8L12.2 6.3",
            [IconKey.Delete] = "M2.5 4.5H13.5 M5.5 4.5V2.5H10.5V4.5 M4 4.5L4.8 13.5H11.2L12 4.5 M6.8 7V11 M9.2 7V11",
            [IconKey.Save] = "M3 2.5H11L13.5 5V13.5H3V2.5Z M5.5 2.5V6H10V2.5 M5 13.5V9H11V13.5",
            [IconKey.Refresh] = "M13 7.5A5 5 0 1 1 11.4 4.1 M11.5 2V4.5H9",
            [IconKey.Search] = "M7 2.5A4.5 4.5 0 1 1 6.99 2.5Z M10.3 10.3L13.5 13.5",
            [IconKey.Filter] = "M2 3H14L9.5 8.2V12.5L6.5 13.8V8.2L2 3Z",
            [IconKey.Clear] = "M3.5 3.5L12.5 12.5 M12.5 3.5L3.5 12.5",
            [IconKey.Close] = "M3.5 3.5L12.5 12.5 M12.5 3.5L3.5 12.5",
            [IconKey.Copy] = "M5.5 5.5H13V13.5H5.5V5.5Z M3 10.5V2.5H10.5",
            [IconKey.Cut] = "M4.5 4A1.8 1.8 0 1 1 4.49 4Z M4.5 12A1.8 1.8 0 1 1 4.49 12Z M5.8 5.2L13.5 12.2 M5.8 10.8L13.5 3.8",
            [IconKey.Paste] = "M5.5 3.5H3.5V13.5H12.5V3.5H10.5 M6 2H10V4.5H6V2Z",
            [IconKey.Duplicate] = "M5 5H13V13.5H5V5Z M3 10V2.5H10.5",
            [IconKey.Undo] = "M5 3.5L2 6.5L5 9.5 M2.5 6.5H10A3.5 3.5 0 0 1 10 13.5H7.5",
            [IconKey.Redo] = "M11 3.5L14 6.5L11 9.5 M13.5 6.5H6A3.5 3.5 0 0 0 6 13.5H8.5",

            // File & Data Transfer
            [IconKey.Export] = "M3 10.5V13.5H13V10.5 M8 10V2.5 M5 5.5L8 2.5L11 5.5",
            [IconKey.Import] = "M3 10.5V13.5H13V10.5 M8 2.5V10 M5 7L8 10L11 7",
            [IconKey.Print] = "M4.5 5.5V2.5H11.5V5.5 M3 5.5H13V10.5H11.5 M4.5 10.5H3 M4.5 8.5H11.5V13.5H4.5V8.5Z",
            [IconKey.Download] = "M8 2.5V10.5 M4.8 7.3L8 10.5L11.2 7.3 M3 13.5H13",
            [IconKey.Upload] = "M8 10.5V2.5 M4.8 5.7L8 2.5L11.2 5.7 M3 13.5H13",
            [IconKey.Folder] = "M2 4H6.5L8 5.5H14V13H2V4Z",
            [IconKey.Document] = "M3.5 2H9.8L12.5 4.8V14H3.5V2Z M9.5 2V5H12.5 M5.5 8H10.5 M5.5 10.8H10.5",
            [IconKey.File] = "M3.5 2H9.8L12.5 4.8V14H3.5V2Z M9.5 2V5H12.5",

            // Navigation
            [IconKey.ArrowLeft] = "M13 8H3 M6.8 4.2L3 8L6.8 11.8",
            [IconKey.ArrowRight] = "M3 8H13 M9.2 4.2L13 8L9.2 11.8",
            [IconKey.ArrowUp] = "M8 13V3 M4.2 6.8L8 3L11.8 6.8",
            [IconKey.ArrowDown] = "M8 3V13 M4.2 9.2L8 13L11.8 9.2",
            [IconKey.Back] = "M10.5 3L5.5 8L10.5 13",
            [IconKey.Forward] = "M5.5 3L10.5 8L5.5 13",
            [IconKey.Home] = "M2 7.8L8 2.5L14 7.8 M3.8 7V13.5H12.2V7 M6.8 13.5V9.5H9.2V13.5",
            [IconKey.Menu] = "M2.5 4H13.5 M2.5 8H13.5 M2.5 12H13.5",
            [IconKey.More] = "M3.5 8A0.9 0.9 0 1 1 3.49 8Z M8 8A0.9 0.9 0 1 1 7.99 8Z M12.5 8A0.9 0.9 0 1 1 12.49 8Z",

            // Alignment & Distribution
            [IconKey.AlignLeft] = "M2.5 2.5V13.5 M5 4.5H12.5V7H5V4.5Z M5 9H10V11.5H5V9Z",
            [IconKey.AlignCenter] = "M8 2.5V13.5 M3.5 4.5H12.5V7H3.5V4.5Z M5 9H11V11.5H5V9Z",
            [IconKey.AlignRight] = "M13.5 2.5V13.5 M3.5 4.5H11V7H3.5V4.5Z M6 9H11V11.5H6V9Z",
            [IconKey.AlignTop] = "M2.5 2.5H13.5 M4.5 5V12.5H7V5H4.5Z M9 5V10H11.5V5H9Z",
            [IconKey.AlignMiddle] = "M2.5 8H13.5 M4.5 3.5V12.5H7V3.5H4.5Z M9 5V11H11.5V5H9Z",
            [IconKey.AlignBottom] = "M2.5 13.5H13.5 M4.5 3.5V11H7V3.5H4.5Z M9 6V11H11.5V6H9Z",
            [IconKey.DistributeHorizontal] = "M2.5 2.5V13.5 M13.5 2.5V13.5 M6.5 4.5H9.5V11.5H6.5V4.5Z",
            [IconKey.DistributeVertical] = "M2.5 2.5H13.5 M2.5 13.5H13.5 M4.5 6.5H11.5V9.5H4.5V6.5Z",

            // Industrial, Workflow & SCADA
            [IconKey.Connect] = "M6.5 9.5L9.5 6.5 M5.2 12.2A2.6 2.6 0 0 1 3.8 8.5L5.5 6.8 M10.8 3.8A2.6 2.6 0 0 1 12.2 7.5L10.5 9.2",
            [IconKey.Unlink] = "M4.5 7.5L6.5 5.5 M9.5 10.5L11.5 8.5 M3 3L13 13",
            [IconKey.Shape] = "M8 2L14 8L8 14L2 8L8 2Z",
            [IconKey.Palette] = "M8 2A6 6 0 1 0 11 13.2A1.6 1.6 0 0 0 10.2 10.3H9.5A1.5 1.5 0 0 1 9.5 7.3H13.8A6 6 0 0 0 8 2Z",
            [IconKey.Settings] = "M8 5.5A2.5 2.5 0 1 1 7.99 5.5Z M8 2V3.5 M8 12.5V14 M2 8H3.5 M12.5 8H14 M3.8 3.8L4.9 4.9 M11.1 11.1L12.2 12.2 M12.2 3.8L11.1 4.9 M4.9 11.1L3.8 12.2",
            [IconKey.Info] = "M8 2A6 6 0 1 1 7.99 2Z M8 7.2V11.2 M8 4.8V5.2",
            [IconKey.Warning] = "M8 2.2L14 13.2H2L8 2.2Z M8 6.2V9.5 M8 11.2V11.6",
            [IconKey.Success] = "M8 2A6 6 0 1 1 7.99 2Z M5.3 8.2L7.2 10.1L10.9 6.1",
            [IconKey.Error] = "M8 2A6 6 0 1 1 7.99 2Z M5.6 5.6L10.4 10.4 M10.4 5.6L5.6 10.4",
            [IconKey.Lock] = "M3.5 7.5H12.5V13.5H3.5V7.5Z M5.5 7.5V5A2.5 2.5 0 0 1 10.5 5V7.5",
            [IconKey.Unlock] = "M3.5 7.5H12.5V13.5H3.5V7.5Z M5.5 7.5V5A2.5 2.5 0 0 1 10 3.5",
            [IconKey.ZoomIn] = "M7 2.5A4.5 4.5 0 1 1 6.99 2.5Z M10.3 10.3L13.5 13.5 M7 5V9 M5 7H9",
            [IconKey.ZoomOut] = "M7 2.5A4.5 4.5 0 1 1 6.99 2.5Z M10.3 10.3L13.5 13.5 M5 7H9",
            [IconKey.ZoomFit] = "M2.5 6V2.5H6 M10 2.5H13.5V6 M13.5 10V13.5H10 M6 13.5H2.5V10 M6.5 8A1.5 1.5 0 1 1 6.49 8Z",
            [IconKey.Play] = "M4.5 3L12.5 8L4.5 13V3Z",
            [IconKey.Pause] = "M4.5 3H6.8V13H4.5V3Z M9.2 3H11.5V13H9.2V3Z",
            [IconKey.Stop] = "M3.5 3.5H12.5V12.5H3.5V3.5Z",
            [IconKey.Step] = "M2.5 4H13.5V12H2.5V4Z M5.5 8H10.5",
            [IconKey.Swimlane] = "M2 2.5H14V13.5H2V2.5Z M2 6H14 M6 6V13.5",
            [IconKey.AutoLayout] = "M2.5 2.5H6.5V6.5H2.5V2.5Z M9.5 9.5H13.5V13.5H9.5V9.5Z M6.5 4.5H11.5V9.5",
            [IconKey.Fullscreen] = "M2.5 6V2.5H6 M10 2.5H13.5V6 M13.5 10V13.5H10 M6 13.5H2.5V10"
        };

        /// <summary>
        /// Gets the normalized 16x16 SVG path data string for <paramref name="key"/>.
        /// </summary>
        public static string GetPath(IconKey key)
        {
            return Paths.TryGetValue(key, out string? data) ? data : Paths[IconKey.Document];
        }

        /// <summary>
        /// Attempts to retrieve the SVG path data string for <paramref name="key"/>.
        /// </summary>
        public static bool TryGetPath(IconKey key, out string pathData)
        {
            return Paths.TryGetValue(key, out pathData!);
        }
    }
}
