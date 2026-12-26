using System.Collections.Generic;

namespace ZeroUI.Core.Theme
{
    /// <summary>
    /// Built-in enterprise skins and palette catalog.
    /// Provides 9 curated enterprise palettes: Obsidian, Clean Light, Nordic, Cyberpunk,
    /// Emerald, Solar Amber, Amethyst Violet, Crimson Ruby, and OLED Midnight.
    /// </summary>
    public static class ZeroSkinDefaults
    {
        public static readonly ZeroSkin ObsidianDark = new ZeroSkin(
            "obsidian_dark",
            "Obsidian Dark",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#11131F",
                BgCard = "#181A28",
                BgInput = "#1D2034",
                BgHover = "#262A44",
                BgActive = "#32385C",
                BgDisabled = "#151824",
                BorderDefault = "#2E344E",
                BorderSubtle = "#23273C",
                BorderFocus = "#818CF8",
                TextPrimary = "#F1F5F9",
                TextSecondary = "#94A3B8",
                TextMuted = "#8A97B0",
                PrimaryAccent = "#818CF8",
                PrimaryAccentDark = "#6366F1",
                SecondaryAccent = "#A78BFA",
                Success = "#A6E3A1",
                Warning = "#F9E2AF",
                Danger = "#F38BA8",
                Info = "#89DCEB",
                SelectionBackground = "#1E3A8A",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#334155",
                ScrollThumbHover = "#64748B",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#22253A",
                FocusRing = "#818CF8",
                Divider = "#23273C",
                OverlayBackdrop = "#800B0D16"
            });

        public static readonly ZeroSkin CleanLight = new ZeroSkin(
            "clean_light",
            "Clean Light",
            isDark: false,
            new ZeroPaletteTokens
            {
                BgPrimary = "#F8F9FC",
                BgCard = "#FFFFFF",
                BgInput = "#F1F3F9",
                BgHover = "#E8EDF8",
                BgActive = "#D9E2F5",
                BgDisabled = "#E2E8F0",
                BorderDefault = "#DCE1EE",
                BorderSubtle = "#EAEFF8",
                BorderFocus = "#4F46E5",
                TextPrimary = "#0F172A",
                TextSecondary = "#475569",
                TextMuted = "#5B677B",
                PrimaryAccent = "#4F46E5",
                PrimaryAccentDark = "#4338CA",
                SecondaryAccent = "#7C3AED",
                Success = "#16A34A",
                Warning = "#D97706",
                Danger = "#DC2626",
                Info = "#0369A1",
                SelectionBackground = "#DBEAFE",
                SelectionForeground = "#1E3A8A",
                ScrollThumb = "#CBD5E1",
                ScrollThumbHover = "#94A3B8",
                ScrollTrack = "Transparent",
                OnPrimary = "#FFFFFF",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#FFFFFF",
                OnInfo = "#FFFFFF",
                SurfaceElevated = "#FFFFFF",
                FocusRing = "#4F46E5",
                Divider = "#E2E8F0",
                OverlayBackdrop = "#660F172A"
            });

        public static readonly ZeroSkin NordicFrost = new ZeroSkin(
            "nordic_frost",
            "Nordic Frost",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#0F172A",
                BgCard = "#1E293B",
                BgInput = "#243044",
                BgHover = "#334155",
                BgActive = "#3B4A63",
                BgDisabled = "#151F30",
                BorderDefault = "#334155",
                BorderSubtle = "#1E293B",
                BorderFocus = "#38BDF8",
                TextPrimary = "#F8FAFC",
                TextSecondary = "#94A3B8",
                TextMuted = "#8BA0B8",
                PrimaryAccent = "#38BDF8",
                PrimaryAccentDark = "#0284C7",
                SecondaryAccent = "#2DD4BF",
                Success = "#34D399",
                Warning = "#FBBF24",
                Danger = "#F87171",
                Info = "#38BDF8",
                SelectionBackground = "#0369A1",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#475569",
                ScrollThumbHover = "#64748B",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#253347",
                FocusRing = "#38BDF8",
                Divider = "#1E293B",
                OverlayBackdrop = "#80090F1A"
            });

        public static readonly ZeroSkin CyberpunkNeon = new ZeroSkin(
            "cyberpunk_neon",
            "Cyberpunk Neon",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#0E0A1F",
                BgCard = "#181236",
                BgInput = "#211847",
                BgHover = "#2D215E",
                BgActive = "#3A2B78",
                BgDisabled = "#130E29",
                BorderDefault = "#3A2A6E",
                BorderSubtle = "#241849",
                BorderFocus = "#F43F5E",
                TextPrimary = "#F8FAFC",
                TextSecondary = "#C084FC",
                TextMuted = "#B784F7",
                PrimaryAccent = "#F43F5E",
                PrimaryAccentDark = "#E11D48",
                SecondaryAccent = "#06B6D4",
                Success = "#10B981",
                Warning = "#F59E0B",
                Danger = "#EF4444",
                Info = "#06B6D4",
                SelectionBackground = "#701A75",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#581C87",
                ScrollThumbHover = "#7E22CE",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#241B4D",
                FocusRing = "#F43F5E",
                Divider = "#241849",
                OverlayBackdrop = "#80090616"
            });

        public static readonly ZeroSkin EmeraldEnterprise = new ZeroSkin(
            "emerald_enterprise",
            "Emerald Enterprise",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#06140E",
                BgCard = "#0D241B",
                BgInput = "#133327",
                BgHover = "#1A4233",
                BgActive = "#215441",
                BgDisabled = "#091C14",
                BorderDefault = "#1F4D3C",
                BorderSubtle = "#122E23",
                BorderFocus = "#10B981",
                TextPrimary = "#ECFDF5",
                TextSecondary = "#6EE7B7",
                TextMuted = "#44BE94",
                PrimaryAccent = "#10B981",
                PrimaryAccentDark = "#059669",
                SecondaryAccent = "#34D399",
                Success = "#34D399",
                Warning = "#FBBF24",
                Danger = "#F87171",
                Info = "#38BDF8",
                SelectionBackground = "#065F46",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#047857",
                ScrollThumbHover = "#059669",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#143326",
                FocusRing = "#10B981",
                Divider = "#122E23",
                OverlayBackdrop = "#80040E0A"
            });

        public static readonly ZeroSkin SolarAmber = new ZeroSkin(
            "solar_amber",
            "Solar Amber",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#14120C",
                BgCard = "#1E1A11",
                BgInput = "#262115",
                BgHover = "#332B1A",
                BgActive = "#423821",
                BgDisabled = "#18150D",
                BorderDefault = "#3D341F",
                BorderSubtle = "#262012",
                BorderFocus = "#F59E0B",
                TextPrimary = "#FFFBEB",
                TextSecondary = "#FDE68A",
                TextMuted = "#DF9E38",
                PrimaryAccent = "#F59E0B",
                PrimaryAccentDark = "#D97706",
                SecondaryAccent = "#FBBF24",
                Success = "#10B981",
                Warning = "#F59E0B",
                Danger = "#EF4444",
                Info = "#38BDF8",
                SelectionBackground = "#78350F",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#451A03",
                ScrollThumbHover = "#92400E",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#292316",
                FocusRing = "#F59E0B",
                Divider = "#262012",
                OverlayBackdrop = "#800D0B07"
            });

        public static readonly ZeroSkin AmethystViolet = new ZeroSkin(
            "amethyst_violet",
            "Amethyst Violet",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#120B20",
                BgCard = "#1A102E",
                BgInput = "#23153D",
                BgHover = "#2E1B50",
                BgActive = "#3B2266",
                BgDisabled = "#150D24",
                BorderDefault = "#3C2469",
                BorderSubtle = "#251642",
                BorderFocus = "#8B5CF6",
                TextPrimary = "#F5F3FF",
                TextSecondary = "#C4B5FD",
                TextMuted = "#B191FA",
                PrimaryAccent = "#A78BFA",
                PrimaryAccentDark = "#7C3AED",
                SecondaryAccent = "#EC4899",
                Success = "#10B981",
                Warning = "#F59E0B",
                Danger = "#EF4444",
                Info = "#06B6D4",
                SelectionBackground = "#5B21B6",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#4C1D95",
                ScrollThumbHover = "#6D28D9",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#251742",
                FocusRing = "#8B5CF6",
                Divider = "#251642",
                OverlayBackdrop = "#800B0615"
            });

        public static readonly ZeroSkin CrimsonRuby = new ZeroSkin(
            "crimson_ruby",
            "Crimson Ruby",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#18080C",
                BgCard = "#240E14",
                BgInput = "#30131B",
                BgHover = "#3F1823",
                BgActive = "#521E2E",
                BgDisabled = "#1A090E",
                BorderDefault = "#4A1B28",
                BorderSubtle = "#2E1018",
                BorderFocus = "#E11D48",
                TextPrimary = "#FFF1F2",
                TextSecondary = "#FECDD3",
                TextMuted = "#EC7D99",
                PrimaryAccent = "#E11D48",
                PrimaryAccentDark = "#BE123C",
                SecondaryAccent = "#F43F5E",
                Success = "#10B981",
                Warning = "#F59E0B",
                Danger = "#EF4444",
                Info = "#38BDF8",
                SelectionBackground = "#881337",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#4C0519",
                ScrollThumbHover = "#9F1239",
                ScrollTrack = "Transparent",
                OnPrimary = "#FFFFFF",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#30141C",
                FocusRing = "#E11D48",
                Divider = "#2E1018",
                OverlayBackdrop = "#80100508"
            });

        public static readonly ZeroSkin OledMidnight = new ZeroSkin(
            "oled_midnight",
            "OLED Midnight",
            isDark: true,
            new ZeroPaletteTokens
            {
                BgPrimary = "#000000",
                BgCard = "#080808",
                BgInput = "#121212",
                BgHover = "#1C1C1C",
                BgActive = "#282828",
                BgDisabled = "#050505",
                BorderDefault = "#242424",
                BorderSubtle = "#141414",
                BorderFocus = "#38BDF8",
                TextPrimary = "#FFFFFF",
                TextSecondary = "#A1A1AA",
                TextMuted = "#8B8B95",
                PrimaryAccent = "#38BDF8",
                PrimaryAccentDark = "#0284C7",
                SecondaryAccent = "#818CF8",
                Success = "#22C55E",
                Warning = "#EAB308",
                Danger = "#EF4444",
                Info = "#38BDF8",
                SelectionBackground = "#0369A1",
                SelectionForeground = "#FFFFFF",
                ScrollThumb = "#27272A",
                ScrollThumbHover = "#3F3F46",
                ScrollTrack = "Transparent",
                OnPrimary = "#0F172A",
                OnSuccess = "#0F172A",
                OnWarning = "#0F172A",
                OnDanger = "#0F172A",
                OnInfo = "#0F172A",
                SurfaceElevated = "#141414",
                FocusRing = "#38BDF8",
                Divider = "#141414",
                OverlayBackdrop = "#99000000"
            });

        public static IEnumerable<ZeroSkin> GetAllDefaults()
        {
            yield return ObsidianDark;
            yield return CleanLight;
            yield return NordicFrost;
            yield return CyberpunkNeon;
            yield return EmeraldEnterprise;
            yield return SolarAmber;
            yield return AmethystViolet;
            yield return CrimsonRuby;
            yield return OledMidnight;
        }
    }
}
