using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Validation;
using ZeroUI.Core.Barcode;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Notification;
using ZeroUI.WinForms.Containers;
using ZeroUI.WinForms.Data;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Feedback;
using ZeroUI.WinForms.Media;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Validation;
using TabPageEx = ZeroUI.WinForms.Navigation.TabPageEx;

namespace ZeroUI.Desktop.Tests
{
    public class CoreInputInspectionTests
    {
        [Fact]
        public void TestCoreInputShowcaseInitialization()
        {
            StaTestRunner.Run(() =>
            {
                var tab = new TabPageEx("Core Input Controls", "🎛️");
                var colors = ZeroTheme.Colors;
                tab.BackColor = colors.Background;

                var leftPanel = new Panel
                {
                    Name = "leftShowcasePanel",
                    Dock = DockStyle.Left,
                    Width = 460,
                    Padding = new Padding(20),
                    AutoScroll = true,
                    BackColor = colors.Surface
                };

                // Section 1
                var btnPrimary = new ZButton { Text = "Primary Action", ButtonStyle = ZeroButtonStyle.Primary };
                var btnBadge = new ZButton { Text = "Notifications", ButtonStyle = ZeroButtonStyle.Primary, BadgeText = "9+" };
                leftPanel.Controls.Add(btnPrimary);
                leftPanel.Controls.Add(btnBadge);

                // Section 2
                var prog1 = new ZProgressBar { Value = 78 };
                var prog2 = new ZProgressBar { IsIndeterminate = true };
                leftPanel.Controls.Add(prog1);
                leftPanel.Controls.Add(prog2);

                // Section 3
                var searchDemo = new ZSearchControl { PlaceholderText = "Search..." };
                leftPanel.Controls.Add(searchDemo);

                // Section 4
                var swDemo = new ZToggleSwitch { Checked = true };
                var tag1 = new ZTagControl { TagType = TagType.Success, Text = "Active" };
                leftPanel.Controls.Add(swDemo);
                leftPanel.Controls.Add(tag1);

                // Section 5
                var segDemo = new ZSegmented { Items = new[] { "All", "Daily" } };
                leftPanel.Controls.Add(segDemo);

                // Section 6
                var stat1 = new ZStatCard { Title = "TOTAL INVENTORY", Value = "1,248,500" };
                leftPanel.Controls.Add(stat1);

                // Section 7
                var cmbDeliveryMode = new ComboBox();
                cmbDeliveryMode.Items.AddRange(new object[] {
                    ZeroNotificationDeliveryMode.Auto,
                    ZeroNotificationDeliveryMode.InAppOnly,
                    ZeroNotificationDeliveryMode.SystemOnly,
                    ZeroNotificationDeliveryMode.Dual
                });
                cmbDeliveryMode.SelectedItem = ToastStackManager.DeliveryMode;
                var chkRouteAlarms = new ZCheckBox { Checked = ToastStackManager.RouteAlarmsToSystem };
                leftPanel.Controls.Add(cmbDeliveryMode);
                leftPanel.Controls.Add(chkRouteAlarms);

                // Section 8
                var txtRegular = new ZTextBox { PlaceholderText = "Enter...", ShowClearButton = true };
                var txtPassword = new ZTextBox { UseSystemPasswordChar = true, ShowClearButton = true };
                leftPanel.Controls.Add(txtRegular);
                leftPanel.Controls.Add(txtPassword);

                // Section 9
                var chk1 = new ZCheckBox { Text = "Enable", Checked = true };
                leftPanel.Controls.Add(chk1);

                // Section 10
                var datePicker = new ZDateEdit { Value = DateTime.Today };
                var numBox = new ZSpinEdit { Value = 12500 };
                leftPanel.Controls.Add(datePicker);
                leftPanel.Controls.Add(numBox);

                // Section 11
                var txtValidate = new ZTextBox { Text = "TEST-9999" };
                var orderCodeValidator = new Validator<string?>()
                    .NotEmpty("Required")
                    .Must(text => text != null && text.StartsWith("ORD-"), "Must start with ORD-", ValidationSeverity.Warning);
                var errorProvider = new ValidationProvider();
                errorProvider.SetResult(txtValidate, orderCodeValidator.Validate(txtValidate.Text));
                leftPanel.Controls.Add(txtValidate);

                // Section 12
                var radioGroup = new ZRadioGroup { Items = new[] { "A", "B" } };
                leftPanel.Controls.Add(radioGroup);

                // Section 13
                var cmbOptions = new ZComboBox();
                cmbOptions.SetItems(new[] { "Option 1", "Option 2" });
                leftPanel.Controls.Add(cmbOptions);

                // Section 14
                var memoEdit = new ZMemoEdit { Text = "Sample memo text" };
                leftPanel.Controls.Add(memoEdit);

                // Section 15
                var sliderDemo = new ZTrackBar { Minimum = 0, Maximum = 100, Value = 75 };
                leftPanel.Controls.Add(sliderDemo);

                // Section 16
                var timePicker1 = new ZTimeEdit { Value = new TimeSpan(8, 0, 0) };
                leftPanel.Controls.Add(timePicker1);

                // Section 17
                var txtIp = new ZMaskBox { Mask = "000.000.000.000", Text = "192.168.001.100" };
                leftPanel.Controls.Add(txtIp);

                // Right panel
                var rightPanel = new Panel { Dock = DockStyle.Fill };
                var showcaseLog = new ZListView { Dock = DockStyle.Fill };
                showcaseLog.AddLog(LogSeverity.Info, "Init");
                rightPanel.Controls.Add(showcaseLog);

                // Mid panel
                var midPanel = new Panel { Dock = DockStyle.Left, Width = 470 };
                var btnEdit = new ZButtonEdit { Text = "C:\\test.bin" };
                var calcEdit = new ZCalcEdit { Value = 18450.75m };
                var colorPick = new ZColorPicker { SelectedColor = Color.Blue };
                var ratingCtrl = new ZRating { Value = 4.5m };
                var rangeSlider = new ZRangeSlider { Minimum = 0, Maximum = 120, LowerValue = 25, UpperValue = 85 };
                var timeSpanEdit = new ZTimeSpanEdit { Value = TimeSpan.FromHours(7.5) };
                var ipEdit = new ZIPAddressEdit { Text = "192.168.10.45" };
                var linkEdit = new ZHyperlinkEdit { TargetUrl = "https://github.com", DisplayText = "Github" };
                var barcode128 = new ZBarcodeBox { Text = "LOT-123", Symbology = BarcodeSymbology.Code128 };
                var barcodeQr = new ZBarcodeBox { Text = "LOT-123", Symbology = BarcodeSymbology.QrCode };
                var pic1 = new ZPictureEdit { FallbackText = "PV", Status = AvatarStatus.Online };

                midPanel.Controls.Add(btnEdit);
                midPanel.Controls.Add(calcEdit);
                midPanel.Controls.Add(colorPick);
                midPanel.Controls.Add(ratingCtrl);
                midPanel.Controls.Add(rangeSlider);
                midPanel.Controls.Add(timeSpanEdit);
                midPanel.Controls.Add(ipEdit);
                midPanel.Controls.Add(linkEdit);
                midPanel.Controls.Add(barcode128);
                midPanel.Controls.Add(barcodeQr);
                midPanel.Controls.Add(pic1);

                tab.Controls.Add(rightPanel);
                tab.Controls.Add(midPanel);
                tab.Controls.Add(leftPanel);

                Assert.Equal(3, tab.Controls.Count);
            });
        }
    }
}
