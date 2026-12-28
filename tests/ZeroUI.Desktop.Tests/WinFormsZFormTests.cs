using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.Desktop.Tests
{
    public class WinFormsZFormTests
    {
        [Fact]
        public void ZForm_CustomChrome_Skinning_MaximizeToggle_AndDispose_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var form = new ZForm
                    {
                        Text = "Operations Console",
                        Subtitle = "Plant A",
                        Size = new Size(800, 500)
                    };

                    Assert.True(form.EnableCustomChrome);
                    Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);
                    Assert.Equal(36, form.TitleBarHeight);
                    Assert.True(form.Padding.Top >= 36);

                    var hostPanel = new Panel { Width = 120, Height = 24 };
                    form.TitleBarContent = hostPanel;
                    Assert.True(form.Controls.Contains(hostPanel));

                    // Toggle custom chrome off/on
                    form.EnableCustomChrome = false;
                    Assert.Equal(FormBorderStyle.Sizable, form.FormBorderStyle);
                    Assert.Equal(Padding.Empty, form.Padding);
                    form.EnableCustomChrome = true;
                    Assert.Equal(FormBorderStyle.None, form.FormBorderStyle);

                    // Local skin override
                    var lightSkin = ZeroSkinDefaults.CleanLight;
                    form.ApplySkin(lightSkin);
                    Assert.False(form.UseDefaultSkin);
                    Assert.Same(lightSkin, form.CustomSkin);
                    Assert.Same(lightSkin, form.EffectiveSkin);

                    // Global theme switch does not throw
                    var prevMode = ZeroTheme.CurrentMode;
                    try
                    {
                        ZeroTheme.CurrentMode = prevMode == ZeroThemeMode.Dark ? ZeroThemeMode.Light : ZeroThemeMode.Dark;
                        form.UseDefaultSkin = true;
                    }
                    finally
                    {
                        ZeroTheme.CurrentMode = prevMode;
                    }

                    // Render paint check
                    using var bmp = new Bitmap(800, 500);
                    form.DrawToBitmap(bmp, new Rectangle(0, 0, 800, 500));

                    // Maximize toggle
                    form.ToggleMaximize();
                    Assert.Equal(FormWindowState.Maximized, form.WindowState);
                    form.ToggleMaximize();
                    Assert.Equal(FormWindowState.Normal, form.WindowState);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZForm tests failed", error);
        }
    }
}
