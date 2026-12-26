using System;
using System.Drawing;
using ZeroUI.Core.Theme;

namespace ZeroUI.WinForms.Theme
{
    public enum ZeroThemeMode
    {
        Light,
        Dark
    }

    public class ZeroThemePalette
    {
        public Color Background { get; set; }
        public Color Surface { get; set; }
        public Color CardBackground { get; set; }
        public Color TextPrimary { get; set; }
        public Color TextSecondary { get; set; }
        public Color Border { get; set; }
        public Color Primary { get; set; }
        public Color PrimaryHover { get; set; }
        public Color Success { get; set; }
        public Color Warning { get; set; }
        public Color Danger { get; set; }
        public Color Info { get; set; }
        public Color Hover { get; set; }
        public Color HeaderBackground { get; set; }

        // Extended full-parity tokens aligned with Core ZeroPaletteTokens & WPF ZeroWpfTheme
        public Color BgActive { get; set; }
        public Color BgDisabled { get; set; }
        public Color BgInput { get; set; }
        public Color BorderSubtle { get; set; }
        public Color BorderFocus { get; set; }
        public Color FocusRing { get; set; }
        public Color TextMuted { get; set; }
        public Color SecondaryAccent { get; set; }
        public Color SelectionBackground { get; set; }
        public Color SelectionForeground { get; set; }
        public Color ScrollThumb { get; set; }
        public Color ScrollThumbHover { get; set; }
        public Color SurfaceElevated { get; set; }
        public Color Divider { get; set; }
        public Color OverlayBackdrop { get; set; }
        public Color OnPrimary { get; set; }
        public Color OnSuccess { get; set; }
        public Color OnWarning { get; set; }
        public Color OnDanger { get; set; }
        public Color OnInfo { get; set; }

        // Token aliases aligned with Core/WPF design token names
        public Color PrimaryAccent => Primary;
        public Color PrimaryAccentDark => PrimaryHover;
        public Color BorderDefault => Border;
        public Color BorderFocused => BorderFocus;
        public Color BgCard => CardBackground;
        public Color BgPrimary => Background;
    }

    /// <summary>
    /// Unified Design Token & Theme Engine for ZeroUI WinForms.
    /// Synchronized with ZeroUI.Core.Theme.ZeroSkinManager for cross-platform skinning.
    /// </summary>
    public static class ZeroTheme
    {
        private static ZeroThemeMode _currentMode = ZeroThemeMode.Light;
        private static ZeroThemePalette _currentPalette;

        public static event EventHandler? ThemeChanged;

        public static readonly ZeroThemePalette Light = CreatePaletteFromTokens(ZeroTokens.Light, false);

        public static readonly ZeroThemePalette Dark = CreatePaletteFromTokens(ZeroTokens.Dark, true);

        static ZeroTheme()
        {
            _currentPalette = Light;

            // Automatically synchronize with central ZeroSkinManager
            ZeroSkinManager.SkinChanged += skin =>
            {
                ApplyPalette(skin.Tokens, skin.IsDark);
            };
        }

        public static ZeroThemeMode CurrentMode
        {
            get => _currentMode;
            set
            {
                if (_currentMode != value)
                {
                    _currentMode = value;
                    _currentPalette = _currentMode == ZeroThemeMode.Dark ? Dark : Light;
                    ThemeChanged?.Invoke(null, EventArgs.Empty);
                }
            }
        }

        public static ZeroThemePalette Colors => _currentPalette;
        public static ZeroThemePalette Palette => _currentPalette;

        public static bool IsDark => _currentMode == ZeroThemeMode.Dark;
        public static ZeroSkin CurrentSkin => ZeroSkinManager.CurrentSkin;

        public static void ApplySkin(string skinName) => ZeroSkinManager.ApplySkin(skinName);
        public static void ApplySkin(ZeroSkin skin) => ZeroSkinManager.ApplySkin(skin);

        public static void ApplyPalette(ZeroPaletteTokens tokens, bool isDark)
        {
            if (tokens == null) throw new ArgumentNullException(nameof(tokens));
            _currentMode = isDark ? ZeroThemeMode.Dark : ZeroThemeMode.Light;
            _currentPalette = CreatePaletteFromTokens(tokens, isDark);
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static ZeroThemePalette CreatePaletteFromTokens(ZeroPaletteTokens tokens, bool isDark)
        {
            if (tokens == null) throw new ArgumentNullException(nameof(tokens));
            ZeroPaletteTokens fb = isDark ? ZeroTokens.Dark : ZeroTokens.Light;
            Color primary = SafeColor(tokens.PrimaryAccent, SafeColor(fb.PrimaryAccent, Color.Indigo));
            Color success = SafeColor(tokens.Success, SafeColor(fb.Success, Color.Green));
            Color warning = SafeColor(tokens.Warning, SafeColor(fb.Warning, Color.Orange));
            Color danger = SafeColor(tokens.Danger, SafeColor(fb.Danger, Color.Red));
            Color info = SafeColor(tokens.Info, SafeColor(fb.Info, Color.SteelBlue));
            Color border = SafeColor(tokens.BorderDefault, SafeColor(fb.BorderDefault, Color.Gray));
            Color borderSubtle = SafeColor(tokens.BorderSubtle, border);
            Color borderFocus = SafeColor(tokens.BorderFocus, primary);
            Color textSecondary = SafeColor(tokens.TextSecondary, SafeColor(fb.TextSecondary, Color.Gray));
            Color bgCard = SafeColor(tokens.BgCard, SafeColor(fb.BgCard, isDark ? Color.Black : Color.White));
            Color bgInput = SafeColor(tokens.BgInput, SafeColor(fb.BgInput, bgCard));
            Color selBg = SafeColor(tokens.SelectionBackground, SafeColor(fb.SelectionBackground, primary));
            return new ZeroThemePalette
            {
                Background = SafeColor(tokens.BgPrimary, SafeColor(fb.BgPrimary, isDark ? Color.Black : Color.White)),
                Surface = bgCard,
                CardBackground = bgCard,
                BgInput = bgInput,
                BgActive = SafeColor(tokens.BgActive, SafeColor(fb.BgActive, bgInput)),
                BgDisabled = SafeColor(tokens.BgDisabled, SafeColor(fb.BgDisabled, bgInput)),
                TextPrimary = SafeColor(tokens.TextPrimary, SafeColor(fb.TextPrimary, isDark ? Color.White : Color.Black)),
                TextSecondary = textSecondary,
                TextMuted = SafeColor(tokens.TextMuted, SafeColor(fb.TextMuted, textSecondary)),
                Border = border,
                BorderSubtle = borderSubtle,
                BorderFocus = borderFocus,
                FocusRing = SafeColor(tokens.FocusRing, borderFocus),
                Primary = primary,
                PrimaryHover = SafeColor(tokens.PrimaryAccentDark, SafeColor(fb.PrimaryAccentDark, primary)),
                SecondaryAccent = SafeColor(tokens.SecondaryAccent, SafeColor(fb.SecondaryAccent, primary)),
                Success = success,
                Warning = warning,
                Danger = danger,
                Info = info,
                OnPrimary = SafeColor(tokens.OnPrimary, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.PrimaryAccent), Color.White)),
                OnSuccess = SafeColor(tokens.OnSuccess, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.Success), Color.White)),
                OnWarning = SafeColor(tokens.OnWarning, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.Warning), Color.Black)),
                OnDanger = SafeColor(tokens.OnDanger, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.Danger), Color.White)),
                OnInfo = SafeColor(tokens.OnInfo, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.Info), Color.White)),
                Hover = SafeColor(tokens.BgHover, SafeColor(fb.BgHover, bgInput)),
                HeaderBackground = bgInput,
                SelectionBackground = selBg,
                SelectionForeground = SafeColor(tokens.SelectionForeground, SafeColor(ZeroColorUtils.GetBestContrastTextColor(tokens.SelectionBackground), Color.White)),
                ScrollThumb = SafeColor(tokens.ScrollThumb, SafeColor(fb.ScrollThumb, border)),
                ScrollThumbHover = SafeColor(tokens.ScrollThumbHover, SafeColor(fb.ScrollThumbHover, textSecondary)),
                SurfaceElevated = SafeColor(tokens.SurfaceElevated, bgCard),
                Divider = SafeColor(tokens.Divider, borderSubtle),
                OverlayBackdrop = SafeColorArgb(tokens.OverlayBackdrop, isDark ? Color.FromArgb(128, 11, 13, 22) : Color.FromArgb(102, 15, 23, 42))
            };
        }

        private static Color SafeColorArgb(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                string clean = hex.Trim().TrimStart('#');
                if (clean.Length == 8)
                {
                    byte a = Convert.ToByte(clean.Substring(0, 2), 16);
                    byte r = Convert.ToByte(clean.Substring(2, 2), 16);
                    byte g = Convert.ToByte(clean.Substring(4, 2), 16);
                    byte b = Convert.ToByte(clean.Substring(6, 2), 16);
                    return Color.FromArgb(a, r, g, b);
                }
                var rgb = ZeroColorUtils.ParseHex(hex);
                return Color.FromArgb(rgb.R, rgb.G, rgb.B);
            }
            catch
            {
                return fallback;
            }
        }

        public static ZeroThemePalette CreatePaletteFromSkin(ZeroSkin skin)
        {
            if (skin == null) throw new ArgumentNullException(nameof(skin));
            return CreatePaletteFromTokens(skin.Tokens, skin.IsDark);
        }

        private static Color SafeColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                var rgb = ZeroColorUtils.ParseHex(hex);
                return Color.FromArgb(rgb.R, rgb.G, rgb.B);
            }
            catch
            {
                return fallback;
            }
        }

        public static void ToggleTheme()
        {
            if (IsDark)
            {
                ApplySkin("clean_light");
            }
            else
            {
                ApplySkin("obsidian_dark");
            }
        }
    }
}
