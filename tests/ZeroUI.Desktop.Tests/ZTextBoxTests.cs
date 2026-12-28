using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.Desktop.Tests
{
    /// <summary>
    /// Covers the inner text box of <see cref="ZTextBox"/>: font, placeholder and event cleanup.
    /// </summary>
    public class ZTextBoxTests
    {
        private static Form Host(Control control)
        {
            var form = new Form { ClientSize = new Size(900, 500), ShowInTaskbar = false };
            form.Controls.Add(control);
            form.Show();
            Application.DoEvents();
            return form;
        }

        [Fact]
        public void ZTextBox_FontAndDispose_AreHandled()
        {
            StaTestRunner.Run(() =>
            {
                int before = FontSubscribers();
                var box = new ZTextBox();
                var check = new ZCheckBox();
                using var font = new Font("Segoe UI", 12f);
                box.Font = font;
                Assert.Equal(12f, box.Controls.OfType<TextBox>().Single().Font.Size);
                box.Dispose();
                check.Dispose();
                Assert.Equal(before, FontSubscribers());
            });
        }

        [Fact]
        public void ZTextBox_Placeholder_IsVisibleOnlyWhenEmpty()
        {
            StaTestRunner.Run(() =>
            {
                var box = new ZTextBox { Bounds = new Rectangle(10, 60, 220, 36) };
                using var form = Host(new Button { Bounds = new Rectangle(10, 10, 80, 30) });
                form.Controls.Add(box);
                form.Controls[0].Focus();
                var inner = box.Controls.OfType<TextBox>().Single();

                Assert.Equal(1, DistinctColors(inner));
                box.Placeholder = "Search...";
                Assert.True(DistinctColors(inner) > 1);
                box.Placeholder = string.Empty;
                Assert.Equal(1, DistinctColors(inner));
            });
        }

        private static int DistinctColors(Control control)
        {
            using var bmp = new Bitmap(control.Width, control.Height);
            control.DrawToBitmap(bmp, control.ClientRectangle);
            var colors = new HashSet<int>();
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                    colors.Add(bmp.GetPixel(x, y).ToArgb());
            return colors.Count;
        }

        private static int FontSubscribers()
        {
            var field = typeof(ZeroUIConfig).GetField("FontChanged",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
            return ((Delegate?)field.GetValue(null))?.GetInvocationList().Length ?? 0;
        }
    }
}
