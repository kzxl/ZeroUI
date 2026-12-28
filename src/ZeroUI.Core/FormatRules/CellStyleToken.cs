using ZeroUI.Core.Data;

namespace ZeroUI.Core.FormatRules
{
    /// <summary>
    /// Style overrides produced by <see cref="FormatRuleEngine"/> for a visible cell.
    /// Colors are Win32 COLORREF (0x00BBGGRR). A zero text/back color means "leave grid default".
    /// </summary>
    public struct CellStyleToken
    {
        public uint BackColorBgr;
        public uint TextColorBgr;
        public bool HasBackground;
        public bool HasTextColor;
        public bool IsBold;
        public float DataBarPercent;
        public uint DataBarColorBgr;
        public bool HasIcon;
        public int IconIndex;
        public FormatIconSetStyle IconSetStyle;

        public static CellStyleToken Empty => new CellStyleToken
        {
            DataBarPercent = -1.0f,
            IconIndex = -1,
            HasIcon = false,
            IconSetStyle = FormatIconSetStyle.None
        };
    }
}
