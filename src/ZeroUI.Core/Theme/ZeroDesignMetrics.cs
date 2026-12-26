namespace ZeroUI.Core.Theme
{
    /// <summary>
    /// Canonical layout, spacing, typography, radius, and sizing metrics shared by WinForms and WPF.
    /// Follows a strict 4px/8px rhythm with compact desktop ERP ergonomics.
    /// </summary>
    public static class ZeroDesignMetrics
    {
        // Spacing scale (DIP / logical px at 96 DPI)
        public const int SpaceXXS = 2;
        public const int SpaceXS = 4;
        public const int SpaceSM = 8;
        public const int SpaceMD = 12;
        public const int SpaceLG = 16;
        public const int SpaceXL = 24;
        public const int Space2XL = 32;

        // Corner radii
        public const int RadiusSmall = 4;
        public const int RadiusMedium = 6;
        public const int RadiusLarge = 8;

        // Data grid row densities
        public const int RowHeightCompact = 24;
        public const int RowHeightNormal = 28;
        public const int RowHeightComfortable = 36;

        // Control heights
        public const int ControlHeightCompact = 26;
        public const int ControlHeightStandard = 30;
        public const int ButtonHeight = 32;

        // Icon sizes
        public const int IconSmall = 14;
        public const int IconStandard = 16;
        public const int IconLarge = 20;

        // Type scale (DIP / logical px; WinForms converts as needed via ZeroDpi)
        public const float FontCaption = 11f;
        public const float FontBody = 12.5f;
        public const float FontSubtitle = 14f;
        public const float FontTitle = 16f;
        public const float FontHeading = 20f;

        // Focus ring geometry
        public const float FocusRingThickness = 1.5f;
    }
}
