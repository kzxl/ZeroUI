using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Containers;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.Desktop.Tests
{
    public class ButtonEdgeRenderingTests
    {
        private static void AssertAllFourBordersPainted(Bitmap bmp, Color hostBg, string controlName)
        {
            int w = bmp.Width;
            int h = bmp.Height;

            Color top = bmp.GetPixel(w / 2, 0);
            Color bottom = bmp.GetPixel(w / 2, h - 1);
            Color left = bmp.GetPixel(0, h / 2);
            Color right = bmp.GetPixel(w - 1, h / 2);

            Assert.True(!SameRgb(top, hostBg), $"{controlName}: top border clipped/missing (got {top}, host {hostBg})");
            Assert.True(!SameRgb(bottom, hostBg), $"{controlName}: bottom border clipped/missing (got {bottom}, host {hostBg})");
            Assert.True(!SameRgb(left, hostBg), $"{controlName}: left border clipped/missing (got {left}, host {hostBg})");
            Assert.True(!SameRgb(right, hostBg), $"{controlName}: right border clipped/missing (got {right}, host {hostBg})");
        }

        private static bool SameRgb(Color a, Color b) =>
            Math.Abs(a.R - b.R) <= 2 && Math.Abs(a.G - b.G) <= 2 && Math.Abs(a.B - b.B) <= 2;

        private static Bitmap RenderOnHost(Control control, Color hostBg)
        {
            using var host = new Panel
            {
                BackColor = hostBg,
                Size = new Size(control.Width + 20, control.Height + 20)
            };
            control.Location = new Point(10, 10);
            host.Controls.Add(control);

            using var hostBmp = new Bitmap(host.Width, host.Height);
            host.DrawToBitmap(hostBmp, new Rectangle(0, 0, host.Width, host.Height));
            return hostBmp.Clone(new Rectangle(10, 10, control.Width, control.Height), hostBmp.PixelFormat);
        }

        [Fact]
        public void WinForms_ButtonsAndRoundedSurfaces_RenderAllFourEdgesWithoutHrgnClipping()
        {
            StaTestRunner.Run(() =>
            {
                var origSkin = ZeroSkinManager.CurrentSkin;
                try
                {
                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.CleanLight);
                    Color hostBg = Color.FromArgb(255, 255, 255);

                    // 1. ZButton Secondary (bordered)
                    using (var btnSec = new ZButton { Text = "Toggle Minimize", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(150, 34), BorderRadius = 6 })
                    {
                        Assert.Null(btnSec.Region);
                        using var bmp = RenderOnHost(btnSec, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZButton(Secondary)");
                        Assert.True(SameRgb(bmp.GetPixel(0, 0), hostBg), "ZButton(Secondary): top-left corner should blend cleanly with parent");
                        Assert.True(SameRgb(bmp.GetPixel(bmp.Width - 1, 0), hostBg), "ZButton(Secondary): top-right corner should blend cleanly with parent");
                        Assert.True(SameRgb(bmp.GetPixel(0, bmp.Height - 1), hostBg), "ZButton(Secondary): bottom-left corner should blend cleanly with parent");
                        Assert.True(SameRgb(bmp.GetPixel(bmp.Width - 1, bmp.Height - 1), hostBg), "ZButton(Secondary): bottom-right corner should blend cleanly with parent");
                    }

                    // 2. ZButton Primary & Success (borderless filled)
                    using (var btnPri = new ZButton { Text = "Primary", ButtonStyle = ZeroButtonStyle.Primary, Size = new Size(140, 34), BorderRadius = 6 })
                    {
                        Assert.Null(btnPri.Region);
                        using var bmp = RenderOnHost(btnPri, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZButton(Primary)");
                    }

                    using (var btnOk = new ZButton { Text = "Success", ButtonStyle = ZeroButtonStyle.Success, Size = new Size(140, 34), BorderRadius = 6 })
                    {
                        Assert.Null(btnOk.Region);
                        using var bmp = RenderOnHost(btnOk, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZButton(Success)");
                    }

                    // 3. ZSplitButton Secondary
                    using (var split = new ZSplitButton { Text = "Export", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(140, 36), BorderRadius = 6 })
                    {
                        Assert.Null(split.Region);
                        using var bmp = RenderOnHost(split, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZSplitButton(Secondary)");
                    }

                    // 4. ZButtonGroup
                    using (var group = new ZButtonGroup { Size = new Size(220, 36), BorderRadius = 6 })
                    {
                        group.AddButton("a", "One");
                        group.AddButton("b", "Two");
                        Assert.Null(group.Region);
                        using var bmp = RenderOnHost(group, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZButtonGroup");
                    }

                    // 5. ZSegmented
                    using (var seg = new ZSegmented { Items = new[] { "Day", "Week" }, Size = new Size(160, 32) })
                    {
                        Assert.Null(seg.Region);
                        using var bmp = RenderOnHost(seg, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZSegmented");
                    }

                    // 6. ZTagControl
                    using (var tag = new ZTagControl { Text = "Active", TagType = TagType.Success, Size = new Size(80, 24) })
                    {
                        Assert.Null(tag.Region);
                        using var bmp = RenderOnHost(tag, hostBg);
                        AssertAllFourBordersPainted(bmp, hostBg, "ZTagControl");
                    }

                    // 7. ZCard (also ensures & is not stripped/underlined)
                    using (var card = new ZCard { Title = "ZRibbonStatusBar & ZForm", Size = new Size(320, 120), AutoFitContent = false })
                    {
                        Assert.Null(card.Region);
                        using var bmp = RenderOnHost(card, Color.FromArgb(245, 246, 250));
                        AssertAllFourBordersPainted(bmp, Color.FromArgb(245, 246, 250), "ZCard");
                    }

                    // 8. ZComboBox (frame must span the full client area like sibling editors)
                    using (var combo = new ZComboBox { Items = { "Auto", "Dual" }, SelectedIndex = 0, Size = new Size(130, 28) })
                    {
                        Assert.Null(combo.Region);
                        Color comboHostBg = Color.FromArgb(245, 246, 250);
                        using var bmp = RenderOnHost(combo, comboHostBg);
                        AssertAllFourBordersPainted(bmp, comboHostBg, "ZComboBox");
                        Assert.True(SameRgb(bmp.GetPixel(0, 0), comboHostBg), "ZComboBox: top-left corner should blend cleanly with parent");
                        Assert.True(SameRgb(bmp.GetPixel(bmp.Width - 1, bmp.Height - 1), comboHostBg), "ZComboBox: bottom-right corner should blend cleanly with parent");
                    }
                }
                finally
                {
                    ZeroSkinManager.ApplySkin(origSkin);
                }
            });
        }
    }
}
