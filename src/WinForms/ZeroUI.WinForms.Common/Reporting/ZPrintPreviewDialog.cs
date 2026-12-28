using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;

namespace ZeroUI.WinForms.Reporting
{
    /// <summary>
    /// Skinnable ZeroUI print preview dialog replacing the legacy Win32 <see cref="PrintPreviewDialog"/>.
    /// Hosts <see cref="ZPrintPreviewControl"/> with custom <see cref="ZForm"/> chrome,
    /// full ZeroUI toolbar actions, and <c>Ctrl + Scroll</c> zooming.
    /// </summary>
    public class ZPrintPreviewDialog : ZForm
    {
        private readonly ZPrintPreviewControl _previewControl;

        public ZPrintPreviewDialog()
        {
            Text = "Print Preview";
            Subtitle = "ZeroUI Vector Print";
            Size = new Size(1080, 740);
            MinimumSize = new Size(760, 480);
            StartPosition = FormStartPosition.CenterParent;
            EnableCustomChrome = true;
            ShowIconInTitleBar = false;

            _previewControl = new ZPrintPreviewControl
            {
                Dock = DockStyle.Fill,
                ShowCloseButton = true
            };
            _previewControl.CloseRequested += (_, _) => Close();
            Controls.Add(_previewControl);
        }

        [Browsable(false)]
        public ZPrintPreviewControl PreviewControl => _previewControl;

        [Category("Printing")]
        public PrintDocument? Document
        {
            get => _previewControl.Document;
            set => _previewControl.Document = value;
        }

        [Category("Printing")]
        public double Zoom
        {
            get => _previewControl.Zoom;
            set => _previewControl.Zoom = value;
        }

        [Category("Printing")]
        public bool AutoZoom
        {
            get => _previewControl.AutoZoom;
            set => _previewControl.AutoZoom = value;
        }

        [Category("Printing")]
        public int StartPage
        {
            get => _previewControl.StartPage;
            set => _previewControl.StartPage = value;
        }

        [Browsable(false)]
        public int TotalPages => _previewControl.TotalPages;

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}
