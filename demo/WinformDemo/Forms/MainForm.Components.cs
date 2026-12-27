using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using ZeroUI.Core.Analytics;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Input.Date;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Runtime;
using ZeroUI.Core.Scada;
using ZeroUI.Core.Theme;
using ZeroUI.Demo.Data;
using ZeroUI.Samples.WinformDemo.Diagnostics;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Charts;
using ZeroUI.WinForms.Charts.Model;
using ZeroUI.WinForms.DataGrid;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Feedback;
using ZeroUI.WinForms.Containers;
using ZeroUI.WinForms.Data;
using ZeroUI.Core.Barcode;
using ZeroUI.Core.Pivot;
using ZeroUI.WinForms.PivotGrid;
using ZeroUI.WinForms.Industrial;
using ZeroUI.WinForms.Layout;
using ZeroUI.WinForms.Media;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Reporting;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Workflow;
using ZeroCard = ZeroUI.WinForms.Containers.ZCard;
using ZeroGridCard = ZeroUI.WinForms.Containers.ZGridCard;
using ZeroDescriptions = ZeroUI.WinForms.Containers.ZDescriptions;
using ZeroDescriptionItem = ZeroUI.WinForms.Containers.DescriptionItem;
using ZeroTabControl = ZeroUI.WinForms.Navigation.TabControlEx;
using ZeroTabPage = ZeroUI.WinForms.Navigation.TabPageEx;
using ZeroToolbar = ZeroUI.WinForms.Navigation.ZToolBar;
using ZeroSteps = ZeroUI.WinForms.Workflow.ZStepsControl;
using ZeroStepItem = ZeroUI.WinForms.Workflow.StepsControlItem;
using ZeroStepStatus = ZeroUI.WinForms.Workflow.StepsControlStatus;
using ZeroStepGlyph = ZeroUI.WinForms.Workflow.StepsControlGlyph;
using ZeroListView = ZeroUI.WinForms.Data.ZListView;
using TreeNode = ZeroUI.WinForms.Data.ZTreeNode;
using BarcodeBox = ZeroUI.WinForms.Editors.ZBarcodeBox;
using TabPageEx = ZeroUI.WinForms.Navigation.TabPageEx;
using System.Drawing.Printing;
using ZeroUI.WinForms.Warehouse;
using ZeroUI.WinForms.Warehouse.Models;
using ZeroUI.WinForms.Validation;
using ZeroUI.Core.Validation;
using ZeroUI.Core.Communication;
using ZeroUI.Core.Historian;
using ZeroUI.Core.Scene;
using ZeroUI.Core.Network;
using ZeroUI.WinForms.Network;
using ZeroUI.WinForms.Docking;
using ZeroUI.Core.Range;
using ZeroUI.Core.Pdf;
using ZeroUI.Core.Spreadsheet;
using ZeroUI.Core.Scada.Safety;
using ZeroUI.Core.Notification;

namespace ZeroUI.Samples.WinformDemo.Forms


{
    public sealed partial class MainForm : BaseForm
    {
        private void InitializeComponentsShowcase()
        {
            var colors = ZeroTheme.Colors;
            _tabControls.BackColor = colors.Background;

            // Left Panel: Controls showcase
            var leftPanel = new Panel
            {
                Name = "leftShowcasePanel",
                Dock = DockStyle.Left,
                Width = 460,
                Padding = new Padding(20),
                AutoScroll = true,
                BackColor = colors.Surface
            };

            // Section 1: Buttons
            var lblBtnTitle = new Label
            {
                Text = "1. ZButton (Stateful Flat Buttons & Badges)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, 16)
            };
            int btnY = 48;
            var btnPrimary = new ZButton { Text = "Primary Action", ButtonStyle = ZeroButtonStyle.Primary, Location = new Point(16, btnY), Size = new Size(130, 36) };
            var btnSuccess = new ZButton { Text = "Success", ButtonStyle = ZeroButtonStyle.Success, Location = new Point(156, btnY), Size = new Size(120, 36) };
            var btnDanger = new ZButton { Text = "Delete / Danger", ButtonStyle = ZeroButtonStyle.Danger, Location = new Point(286, btnY), Size = new Size(130, 36) };
            leftPanel.Controls.Add(btnPrimary);
            leftPanel.Controls.Add(btnSuccess);
            leftPanel.Controls.Add(btnDanger);

            btnY += 46;
            var btnSecondary = new ZButton { Text = "Secondary", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(16, btnY), Size = new Size(130, 36) };
            var btnBadge = new ZButton { Text = "Notifications", ButtonStyle = ZeroButtonStyle.Primary, BadgeText = "9+", Location = new Point(156, btnY), Size = new Size(140, 36) };
            leftPanel.Controls.Add(btnSecondary);
            leftPanel.Controls.Add(btnBadge);

            // Section 2: Progress Bars
            int progY = btnY + 60;
            var lblProgTitle = new Label
            {
                Text = "2. ZProgressBar (Smooth Subpixel Antialiased)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, progY)
            };
            leftPanel.Controls.Add(lblProgTitle);

            progY += 32;
            var lblDeterminate = new Label { Text = "Determinate Progress (78%):", AutoSize = true, Location = new Point(16, progY), Font = new Font("Segoe UI", 9f), ForeColor = colors.TextSecondary };
            leftPanel.Controls.Add(lblDeterminate);
            progY += 22;
            var prog1 = new ZProgressBar { Location = new Point(16, progY), Size = new Size(390, 24), Value = 78, ProgressColor = Color.FromArgb(16, 185, 129) };
            leftPanel.Controls.Add(prog1);

            progY += 34;
            var lblIndeterminate = new Label { Text = "Indeterminate Progress (Marquee 60 FPS):", AutoSize = true, Location = new Point(16, progY), Font = new Font("Segoe UI", 9f), ForeColor = colors.TextSecondary };
            leftPanel.Controls.Add(lblIndeterminate);
            progY += 22;
            var prog2 = new ZProgressBar { Location = new Point(16, progY), Size = new Size(390, 24), IsIndeterminate = true, ProgressColor = Color.FromArgb(79, 70, 229) };
            leftPanel.Controls.Add(prog2);

            // Section 3: Search Box
            int searchY = progY + 44;
            var lblSearchTitle = new Label
            {
                Text = "3. ZSearchBox (Placeholder & Fast Clear)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, searchY)
            };
            leftPanel.Controls.Add(lblSearchTitle);

            searchY += 30;
            var searchDemo = new ZSearchControl { Location = new Point(16, searchY), Width = 390, PlaceholderText = "🔍 Enter keywords to test..." };
            leftPanel.Controls.Add(searchDemo);

            // Section 4: ZeroSwitch & ZeroTag
            int tagY = searchY + 44;
            var lblTagTitle = new Label
            {
                Text = "4. ZSwitch & ZTag (State & Toggle Controls)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, tagY)
            };
            leftPanel.Controls.Add(lblTagTitle);

            tagY += 30;
            var swDemo = new ZToggleSwitch { Location = new Point(16, tagY), Checked = true };
            var tag1 = new ZTagControl { Location = new Point(78, tagY), Size = new Size(72, 26), TagType = TagType.Success, Text = "Active" };
            var tag2 = new ZTagControl { Location = new Point(156, tagY), Size = new Size(80, 26), TagType = TagType.Processing, Text = "Processing" };
            var tag3 = new ZTagControl { Location = new Point(242, tagY), Size = new Size(72, 26), TagType = TagType.Warning, Text = "Warning" };
            var tag4 = new ZTagControl { Location = new Point(320, tagY), Size = new Size(60, 26), TagType = TagType.Error, Text = "Error" };
            swDemo.CheckedChanged += (s, e) =>
            {
                tag1.TagType = swDemo.Checked ? TagType.Success : TagType.Default;
                tag1.Text = swDemo.Checked ? "Active" : "Disabled";
            };
            leftPanel.Controls.Add(swDemo);
            leftPanel.Controls.Add(tag1);
            leftPanel.Controls.Add(tag2);
            leftPanel.Controls.Add(tag3);
            leftPanel.Controls.Add(tag4);

            // Section 5: ZeroSegmented (Pill Switcher)
            int segY = tagY + 38;
            var lblSegTitle = new Label
            {
                Text = "5. ZSegmented (Pill Switcher)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, segY)
            };
            leftPanel.Controls.Add(lblSegTitle);

            segY += 30;
            var segDemo = new ZSegmented
            {
                Location = new Point(16, segY),
                Width = 390,
                Items = new[] { "All", "Daily", "Weekly", "Monthly" }
            };
            segDemo.SelectedIndexChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Selected view: {segDemo.SelectedItem}");
            };
            leftPanel.Controls.Add(segDemo);

            // Section 6: ZeroStatistic (KPI Card)
            int statY = segY + 44;
            var lblStatTitle = new Label
            {
                Text = "6. ZStatistic (KPI Dashboard Cards)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, statY)
            };
            leftPanel.Controls.Add(lblStatTitle);

            statY += 30;
            var stat1 = new ZStatCard
            {
                Location = new Point(16, statY),
                Size = new Size(190, 95),
                Title = "TOTAL INVENTORY",
                Value = "1,248,500",
                Suffix = "pcs",
                Trend = TrendDirection.Up,
                TrendText = "+12.4% vs last month"
            };
            var stat2 = new ZStatCard
            {
                Location = new Point(216, statY),
                Size = new Size(190, 95),
                Title = "ACTUAL REVENUE",
                Value = "3.85",
                Prefix = "$",
                Suffix = "B",
                Trend = TrendDirection.Down,
                TrendText = "-2.1% cycle"
            };
            leftPanel.Controls.Add(stat1);
            leftPanel.Controls.Add(stat2);

            // Section 7: ZeroToast & Windows Action Center Bridge
            int toastY = statY + 105;
            var lblToastTitle = new Label
            {
                Text = "7. ZToast & Windows Action Center Bridge",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, toastY)
            };
            leftPanel.Controls.Add(lblToastTitle);

            toastY += 30;
            var btnToastSuccess = new ZButton { Text = "Success", ButtonStyle = ZeroButtonStyle.Success, Location = new Point(16, toastY), Size = new Size(95, 30), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnToastSuccess.Click += (s, e) => ZToastNotification.Success(this, "10 million rows synchronized into RAM successfully!");

            var btnToastWarn = new ZButton { Text = "Warning", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(118, toastY), Size = new Size(95, 30), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnToastWarn.Click += (s, e) => ZToastNotification.Warning(this, "System detected rapid memory bandwidth consumption.");

            var btnToastError = new ZButton { Text = "Error", ButtonStyle = ZeroButtonStyle.Danger, Location = new Point(220, toastY), Size = new Size(90, 30), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnToastError.Click += (s, e) => ZToastNotification.Error(this, "Database server connection timeout!");

            var btnToastAlarm = new ZButton { Text = "⚡ Alarm", ButtonStyle = ZeroButtonStyle.Danger, Location = new Point(317, toastY), Size = new Size(95, 30), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            btnToastAlarm.Click += (s, e) => ZToastNotification.Alarm(this, "Critical: High-temperature limit exceeded on Reactor RX-401 (94.8°C)!");

            leftPanel.Controls.Add(btnToastSuccess);
            leftPanel.Controls.Add(btnToastWarn);
            leftPanel.Controls.Add(btnToastError);
            leftPanel.Controls.Add(btnToastAlarm);

            toastY += 38;
            var lblDeliveryMode = new Label
            {
                Text = "Mode:",
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = colors.TextSecondary,
                AutoSize = true,
                Location = new Point(16, toastY + 4)
            };
            var cmbDeliveryMode = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(62, toastY),
                Size = new Size(130, 26),
                Font = new Font("Segoe UI", 8.5f)
            };
            cmbDeliveryMode.Items.AddRange(new object[] {
                ZeroNotificationDeliveryMode.Auto,
                ZeroNotificationDeliveryMode.InAppOnly,
                ZeroNotificationDeliveryMode.SystemOnly,
                ZeroNotificationDeliveryMode.Dual
            });
            cmbDeliveryMode.SelectedItem = ToastStackManager.DeliveryMode;
            cmbDeliveryMode.SelectedIndexChanged += (s, e) =>
            {
                if (cmbDeliveryMode.SelectedItem is ZeroNotificationDeliveryMode mode)
                {
                    ToastStackManager.DeliveryMode = mode;
                    ZToastNotification.Info(this, $"Delivery mode: {mode}");
                }
            };

            var chkRouteAlarms = new ZCheckBox
            {
                Location = new Point(200, toastY + 2),
                Size = new Size(210, 24),
                Text = "Route Alarms to OS",
                Checked = ToastStackManager.RouteAlarmsToSystem
            };
            chkRouteAlarms.CheckedChanged += (s, e) =>
            {
                ToastStackManager.RouteAlarmsToSystem = chkRouteAlarms.Checked;
            };

            leftPanel.Controls.Add(lblDeliveryMode);
            leftPanel.Controls.Add(cmbDeliveryMode);
            leftPanel.Controls.Add(chkRouteAlarms);

            toastY += 34;
            var btnWindowsToast = new ZButton
            {
                Text = "🔔 Test Windows OS Notification",
                ButtonStyle = ZeroButtonStyle.Primary,
                Location = new Point(16, toastY),
                Size = new Size(240, 30),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };
            btnWindowsToast.Click += (s, e) =>
            {
                WindowsNotificationBridge.ShowNotification(
                    "ZeroUI Industrial Alert",
                    "Reactor RX-401 pressure threshold exceeded (4.8 Bar). Click to inspect.",
                    ToastType.Alarm,
                    onClick: () => ZToastNotification.Info(this, "Application focused via Windows Action Center notification.")
                );
            };

            var lblBridgeTip = new Label
            {
                Text = "(Minimize app to test Auto mode)",
                Font = new Font("Segoe UI", 8f),
                ForeColor = colors.TextSecondary,
                AutoSize = true,
                Location = new Point(262, toastY + 7)
            };

            leftPanel.Controls.Add(btnWindowsToast);
            leftPanel.Controls.Add(lblBridgeTip);

            // Section 8: ZeroTextBox (Modern Enterprise Text Input)
            int txtY = toastY + 44;
            var lblTxtTitle = new Label
            {
                Text = "8. ZTextBox (Placeholder, Clear ✕, Password)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, txtY)
            };
            leftPanel.Controls.Add(lblTxtTitle);

            txtY += 30;
            var txtRegular = new ZTextBox
            {
                Location = new Point(16, txtY),
                Size = new Size(390, 32),
                PlaceholderText = "Enter full name or code...",
                ShowClearButton = true
            };
            leftPanel.Controls.Add(txtRegular);

            txtY += 40;
            var txtPassword = new ZTextBox
            {
                Location = new Point(16, txtY),
                Size = new Size(390, 32),
                PlaceholderText = "Enter secure password...",
                UseSystemPasswordChar = true,
                ShowClearButton = true
            };
            leftPanel.Controls.Add(txtPassword);

            // Section 9: ZeroCheckBox (Vector Flat & Tri-State)
            int chkY = txtY + 44;
            var lblChkTitle = new Label
            {
                Text = "9. ZCheckBox (Vector Flat, Tri-State, Spacebar)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, chkY)
            };
            leftPanel.Controls.Add(lblChkTitle);

            chkY += 30;
            var chk1 = new ZCheckBox
            {
                Location = new Point(16, chkY),
                Size = new Size(180, 24),
                Text = "Enable Notifications",
                Checked = true
            };
            var chk2 = new ZCheckBox
            {
                Location = new Point(210, chkY),
                Size = new Size(180, 24),
                Text = "Tri-State Filter",
                ThreeState = true,
                CheckState = CheckState.Indeterminate
            };
            chk1.CheckedChanged += (s, e) => ZToastNotification.Info(this, $"Notifications: {chk1.Checked}");
            chk2.CheckStateChanged += (s, e) => ZToastNotification.Info(this, $"Filter state: {chk2.CheckState}");

            leftPanel.Controls.Add(chk1);
            leftPanel.Controls.Add(chk2);

            // Section 10: ZeroDatePicker & ZeroNumericBox (Smart Data Entry)
            int dtY = chkY + 44;
            var lblDtTitle = new Label
            {
                Text = "10. ZDatePicker & ZNumericBox (Smart Data Entry)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, dtY)
            };
            leftPanel.Controls.Add(lblDtTitle);

            dtY += 30;
            var lblDate = new Label { Text = "Direct Keyboard Date Entry (yyyy-MM-dd):", AutoSize = true, Location = new Point(16, dtY), Font = new Font("Segoe UI", 9f), ForeColor = colors.TextSecondary };
            leftPanel.Controls.Add(lblDate);
            dtY += 22;
            var datePicker = new ZDateEdit
            {
                Location = new Point(16, dtY),
                Size = new Size(185, 32),
                Value = DateTime.Today
            };
            var numBox = new ZSpinEdit
            {
                Location = new Point(210, dtY),
                Size = new Size(185, 32),
                Value = 12500,
                DecimalPlaces = 0,
                ThousandsSeparator = true
            };
            leftPanel.Controls.Add(datePicker);
            leftPanel.Controls.Add(numBox);

            // Section 11: ZeroErrorProvider (Vector Badges & Validation)
            int errY = dtY + 44;
            var lblErrTitle = new Label
            {
                Text = "11. ZErrorProvider (Vector Validation)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, errY)
            };
            leftPanel.Controls.Add(lblErrTitle);

            errY += 30;
            var lblInputPrompt = new Label { Text = "Type 'ORD-' prefix to satisfy validation rule:", AutoSize = true, Location = new Point(16, errY), Font = new Font("Segoe UI", 9f), ForeColor = colors.TextSecondary };
            leftPanel.Controls.Add(lblInputPrompt);
            errY += 22;

            var txtValidate = new ZTextBox
            {
                Location = new Point(16, errY),
                Size = new Size(260, 32),
                Text = "TEST-9999",
                PlaceholderText = "Must start with ORD-..."
            };
            var orderCodeValidator = new Validator<string?>()
                .NotEmpty("Order Code is required!")
                .Must(text => text != null && text.StartsWith("ORD-", StringComparison.OrdinalIgnoreCase), "Order code must start with 'ORD-'!", ValidationSeverity.Warning)
                .Length(7, 12, "Order code must be 7 to 12 characters");

            var errorProvider = new ValidationProvider();
            errorProvider.SetResult(txtValidate, orderCodeValidator.Validate(txtValidate.Text));

            txtValidate.TextChanged += (s, e) =>
            {
                var res = orderCodeValidator.Validate(txtValidate.Text);
                errorProvider.SetResult(txtValidate, res);
            };

            var btnCheckValid = new ZButton
            {
                Text = "Validate",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(290, errY),
                Size = new Size(100, 32)
            };
            btnCheckValid.Click += (s, e) =>
            {
                if (errorProvider.HasErrors)
                {
                    ZToastNotification.Warning(this, errorProvider.GetError(txtValidate) ?? "Validation failed");
                }
                else
                {
                    ZToastNotification.Success(this, "All input validation passed successfully!");
                }
            };
            leftPanel.Controls.Add(txtValidate);
            leftPanel.Controls.Add(btnCheckValid);

            // Section 12: ZeroRadioButton & ZeroRadioGroup (Single-Choice Options)
            int radioY = errY + 54;
            var lblRadioTitle = new Label
            {
                Text = "12. ZRadioButton & ZRadioGroup (Choice)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, radioY)
            };
            leftPanel.Controls.Add(lblRadioTitle);

            radioY += 30;
            var radioGroup = new ZRadioGroup
            {
                Location = new Point(16, radioY),
                Size = new Size(390, 32),
                Orientation = Orientation.Horizontal,
                Items = new[] { "Standard", "Express (+10%)", "Priority Rush" },
                ItemWidth = 125,
                SelectedIndex = 0
            };
            radioGroup.SelectedIndexChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Shipping mode: {radioGroup.SelectedItem}");
            };
            leftPanel.Controls.Add(radioGroup);

            // Section 13: ZeroComboBox (Standard Lightweight Dropdown)
            int comboY = radioY + 44;
            var lblComboTitle = new Label
            {
                Text = "13. ZComboBox (Standard Dropdown Select)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, comboY)
            };
            leftPanel.Controls.Add(lblComboTitle);

            comboY += 30;
            var cmbOptions = new ZComboBox
            {
                Location = new Point(16, comboY),
                Size = new Size(390, 34),
                Placeholder = "Select manufacturing plant..."
            };
            cmbOptions.SetItems(new[]
            {
                "Plant Alpha - Line 01 (SMT High-Speed)",
                "Plant Alpha - Line 02 (Through-Hole DIP)",
                "Plant Beta - Line 03 (Automated Optical Inspection)",
                "Plant Beta - Line 04 (Box Build & Packaging)",
                "Plant Gamma - Line 05 (Cleanroom ISO Class 7)"
            });
            cmbOptions.SelectedIndex = 0;
            cmbOptions.SelectedIndexChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Selected Plant: {cmbOptions.SelectedItem}");
            };
            leftPanel.Controls.Add(cmbOptions);

            // Section 14: ZeroMemoEdit (Multi-line Text Editor)
            int memoY = comboY + 44;
            var lblMemoTitle = new Label
            {
                Text = "14. ZMemoEdit (Multi-Line Notes & SQL)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, memoY)
            };
            leftPanel.Controls.Add(lblMemoTitle);

            memoY += 30;
            var memoEdit = new ZMemoEdit
            {
                Location = new Point(16, memoY),
                Size = new Size(390, 80),
                PlaceholderText = "Enter maintenance remarks or operator handover notes...",
                ShowCharacterCount = true,
                MaxLength = 250,
                Text = "Routine preventive maintenance completed on SMT Feeder BOA472. Calibration within ±0.02mm."
            };
            leftPanel.Controls.Add(memoEdit);

            // Section 15: ZeroSlider (Industrial Setpoint Trackbar)
            int sliderY = memoY + 92;
            var lblSliderTitle = new Label
            {
                Text = "15. ZSlider (Industrial Setpoint 0..100%)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, sliderY)
            };
            leftPanel.Controls.Add(lblSliderTitle);

            sliderY += 30;
            var sliderDemo = new ZTrackBar
            {
                Location = new Point(16, sliderY),
                Size = new Size(390, 36),
                Minimum = 0,
                Maximum = 100,
                Value = 75,
                Unit = "% Speed"
            };
            sliderDemo.ValueChanged += (s, e) =>
            {
                // Live visual feedback
            };
            leftPanel.Controls.Add(sliderDemo);

            // Section 16: ZeroTimePicker (Segmented Shift Time Picker)
            int timeY = sliderY + 46;
            var lblTimeTitle = new Label
            {
                Text = "16. ZTimePicker (Shift Hours:Minutes:Seconds)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, timeY)
            };
            leftPanel.Controls.Add(lblTimeTitle);

            timeY += 30;
            var timePicker1 = new ZTimeEdit
            {
                Location = new Point(16, timeY),
                Size = new Size(185, 34),
                Value = new TimeSpan(8, 0, 0),
                ShowSeconds = true
            };
            var timePicker2 = new ZTimeEdit
            {
                Location = new Point(210, timeY),
                Size = new Size(185, 34),
                Value = new TimeSpan(16, 30, 0),
                ShowSeconds = false
            };
            timePicker1.ValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Shift Start: {timePicker1.Value:hh\\:mm\\:ss}");
            };
            timePicker2.ValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Shift End: {timePicker2.Value:hh\\:mm}");
            };
            leftPanel.Controls.Add(timePicker1);
            leftPanel.Controls.Add(timePicker2);

            // Section 17: ZeroMaskedTextBox (IP & MAC Address Input)
            int maskY = timeY + 44;
            var lblMaskTitle = new Label
            {
                Text = "17. ZMaskedTextBox (PLC IP & Lot Code)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, maskY)
            };
            leftPanel.Controls.Add(lblMaskTitle);

            maskY += 30;
            var lblIpPrompt = new Label { Text = "PLC Ethernet IP:", AutoSize = true, Location = new Point(16, maskY), Font = new Font("Segoe UI", 8.5f), ForeColor = colors.TextSecondary };
            leftPanel.Controls.Add(lblIpPrompt);
            maskY += 20;

            var txtIp = new ZMaskBox
            {
                Location = new Point(16, maskY),
                Size = new Size(185, 32),
                Mask = "000.000.000.000",
                Text = "192.168.001.100"
            };
            var txtLot = new ZMaskBox
            {
                Location = new Point(210, maskY),
                Size = new Size(185, 32),
                Mask = "LOT-0000-AAAA",
                Text = "LOT-2026-PROD"
            };
            leftPanel.Controls.Add(txtIp);
            leftPanel.Controls.Add(txtLot);

            // Bottom spacer
            var bottomSpacer = new Label { Location = new Point(16, maskY + 44), Size = new Size(390, 20), Text = "" };
            leftPanel.Controls.Add(bottomSpacer);

            // Right Panel: ZeroListView Log Streamer
            var rightPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                BackColor = colors.Background
            };

            var topLogBar = new Panel { Dock = DockStyle.Top, Height = 46, BackColor = Color.Transparent };
            var lblLogTitle = new Label
            {
                Text = "26. ZListView (High-Throughput Log Viewer 100K+ Rows)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(0, 12)
            };
            topLogBar.Controls.Add(lblLogTitle);

            var btnAdd1000 = new ZButton
            {
                Text = "+1,000 Logs",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Size = new Size(110, 30),
                BorderRadius = 4,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(410, 8),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnAdd1000.Click += (s, e) =>
            {
                var batch = new List<LogEntry>(1000);
                for (int i = 0; i < 1000; i++)
                {
                    batch.Add(new LogEntry(DateTime.Now, (LogSeverity)(i % 4), $"[AUTOMATED EVENT #{i + 1}] Inventory batch sync completed successfully."));
                }
                _showcaseLog.AddLogs(batch);
            };
            topLogBar.Controls.Add(btnAdd1000);

            var btnClearLogs = new ZButton
            {
                Text = "Clear Logs",
                ButtonStyle = ZeroButtonStyle.Ghost,
                Size = new Size(80, 30),
                BorderRadius = 4,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(526, 8),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClearLogs.Click += (s, e) => _showcaseLog.Clear();
            topLogBar.Controls.Add(btnClearLogs);

            _showcaseLog = new ZListView { Dock = DockStyle.Fill };
            _showcaseLog.AddLog(LogSeverity.Info, "ZeroUI system initialized successfully.");
            _showcaseLog.AddLog(LogSeverity.Success, "Connected to Win32 DIBSection Memory DC (32bpp).");
            _showcaseLog.AddLog(LogSeverity.Warning, "High-throughput streaming engine allocated.");
            _showcaseLog.AddLog(LogSeverity.Error, "Default DataGridView load threshold exceeded.");

            rightPanel.Controls.Add(_showcaseLog);
            rightPanel.Controls.Add(topLogBar);

            // Middle Panel: Advanced Enterprise Specialized Editors
            var midPanel = new Panel
            {
                Name = "midShowcasePanel",
                Dock = DockStyle.Left,
                Width = 470,
                Padding = new Padding(20),
                AutoScroll = true,
                BackColor = colors.Surface
            };

            // Section 18: ButtonEdit
            var lblBtnEditTitle = new Label
            {
                Text = "18. ZButtonEdit (Action Buttons: Browse, Copy, Clear)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, 16)
            };
            midPanel.Controls.Add(lblBtnEditTitle);

            int midY = 48;
            var btnEdit = new ZButtonEdit
            {
                Location = new Point(16, midY),
                Size = new Size(410, 34),
                Text = @"C:\ZeroPlatform\Firmware\controller_v2.bin",
                FileFilter = "Binary Files (*.bin)|*.bin|Config Files (*.json;*.xml)|*.json;*.xml|All Files (*.*)|*.*",
                DialogTitle = "Select Firmware Binary File"
            };
            btnEdit.AddButton(EditorButtonKind.Copy, "Copy to clipboard");
            btnEdit.AddButton(EditorButtonKind.Clear, "Clear input");
            btnEdit.ButtonClick += (s, e) =>
            {
                if (e.Kind == EditorButtonKind.Copy)
                {
                    try { Clipboard.SetText(btnEdit.Text); } catch { }
                    ZToastNotification.Success(this, "Copied file path to clipboard!");
                }
                else if (e.Kind == EditorButtonKind.Clear)
                {
                    btnEdit.Text = "";
                    ZToastNotification.Info(this, "Cleared file path.");
                }
            };
            midPanel.Controls.Add(btnEdit);

            // Section 19: CalcEdit (Mini-Calculator Popup & Currency)
            midY += 50;
            var lblCalcTitle = new Label
            {
                Text = "19. ZCalcEdit (Popup Calculator & Currency Format)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblCalcTitle);

            midY += 30;
            var calcEdit = new ZCalcEdit
            {
                Location = new Point(16, midY),
                Size = new Size(195, 34),
                Value = 18450.75m,
                DisplayFormat = "C2"
            };
            calcEdit.ValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Calculator value: {calcEdit.Value:C2}");
            };

            // Section 20: ColorPickEdit (Dropdown Color Swatch & Palette)
            var colorPick = new ZColorPicker
            {
                Location = new Point(225, midY),
                Size = new Size(200, 34),
                SelectedColor = Color.FromArgb(79, 70, 229)
            };
            colorPick.ColorChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Selected color: #{colorPick.SelectedColor.R:X2}{colorPick.SelectedColor.G:X2}{colorPick.SelectedColor.B:X2}");
            };
            midPanel.Controls.Add(calcEdit);
            midPanel.Controls.Add(colorPick);

            // Section 21: RatingControl (Star Quality & Defect Severity)
            midY += 50;
            var lblRatingTitle = new Label
            {
                Text = "20. ZRatingControl (Quality & Defect Rating 0.5 Step)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblRatingTitle);

            midY += 30;
            var ratingCtrl = new ZRating
            {
                Location = new Point(16, midY),
                Size = new Size(195, 34),
                Value = 4.5m
            };
            ratingCtrl.ValueChanged += (s, e) =>
            {
                ZToastNotification.Success(this, $"Quality rating: {ratingCtrl.Value:0.0} / 5.0 Stars");
            };
            midPanel.Controls.Add(ratingCtrl);

            // Section 22: RangeSlider (Dual-Thumb Min/Max Thermal Range)
            midY += 50;
            var lblRangeTitle = new Label
            {
                Text = "21. ZRangeSlider (Dual-Thumb Min/Max Thermal Range)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblRangeTitle);

            midY += 30;
            var rangeSlider = new ZRangeSlider
            {
                Location = new Point(16, midY),
                Size = new Size(410, 38),
                Minimum = 0,
                Maximum = 120,
                LowerValue = 25,
                UpperValue = 85,
                Suffix = " °C"
            };
            midPanel.Controls.Add(rangeSlider);

            // Section 23: TimeSpanEdit & IPAddressEdit
            midY += 50;
            var lblTimeSpanTitle = new Label
            {
                Text = "22. ZTimeSpanEdit & ZIPAddressEdit (Cycle Time & PLC IP)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblTimeSpanTitle);

            midY += 30;
            var timeSpanEdit = new ZTimeSpanEdit
            {
                Location = new Point(16, midY),
                Size = new Size(195, 34),
                Value = TimeSpan.FromHours(7.5)
            };
            timeSpanEdit.ValueChanged += (s, val) =>
            {
                ZToastNotification.Info(this, $"Cycle duration: {val:hh\\:mm\\:ss}");
            };

            var ipEdit = new ZIPAddressEdit
            {
                Location = new Point(225, midY),
                Size = new Size(200, 34),
                Text = "192.168.10.45"
            };
            ipEdit.EditValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"PLC IP Address: {ipEdit.Text}");
            };
            midPanel.Controls.Add(timeSpanEdit);
            midPanel.Controls.Add(ipEdit);

            // Section 24: HyperlinkEdit (Interactive URL & Browser Launch)
            midY += 50;
            var lblLinkTitle = new Label
            {
                Text = "23. ZHyperlinkEdit (Interactive URL & Action Link)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblLinkTitle);

            midY += 30;
            var linkEdit = new ZHyperlinkEdit
            {
                Location = new Point(16, midY),
                Size = new Size(410, 34),
                TargetUrl = "https://github.com/kzxl/ZeroUI",
                DisplayText = "ZeroUI Industrial Framework Repository ↗"
            };
            linkEdit.HyperlinkClick += (s, e) =>
            {
                ZToastNotification.Info(this, $"Navigating to: {linkEdit.TargetUrl}");
            };
            midPanel.Controls.Add(linkEdit);

            // Section 25: BarcodeBox (Pure Vector 1D Barcode & 2D QR Code)
            midY += 50;
            var lblBarcodeTitle = new Label
            {
                Text = "24. ZBarcodeBox (Pure Vector Code 128 & QR Code)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblBarcodeTitle);

            midY += 30;
            var barcode128 = new BarcodeBox
            {
                Location = new Point(16, midY),
                Size = new Size(220, 75),
                Text = "LOT-2026-X9",
                Symbology = BarcodeSymbology.Code128,
                ShowText = true
            };
            var barcodeQr = new BarcodeBox
            {
                Location = new Point(250, midY),
                Size = new Size(75, 75),
                Text = "https://github.com/kzxl/ZeroUI",
                Symbology = BarcodeSymbology.QrCode,
                ShowText = false
            };
            midPanel.Controls.Add(barcode128);
            midPanel.Controls.Add(barcodeQr);

            // Section 26: PictureEdit (Vector Avatar & Image Frame with Lightbox Zoom)
            midY += 88;
            var lblPicTitle = new Label
            {
                Text = "25. ZPictureEdit (Vector Avatar with Lightbox Preview)",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = colors.TextPrimary,
                AutoSize = true,
                Location = new Point(16, midY)
            };
            midPanel.Controls.Add(lblPicTitle);

            midY += 30;
            var pic1 = new ZPictureEdit
            {
                Location = new Point(16, midY),
                Size = new Size(60, 60),
                IsCircle = true,
                FallbackText = "PV",
                Status = AvatarStatus.Online,
                EnableZoomPreview = true
            };
            var pic2 = new ZPictureEdit
            {
                Location = new Point(90, midY),
                Size = new Size(60, 60),
                IsCircle = false,
                FallbackText = "QC",
                Status = AvatarStatus.Busy,
                EnableZoomPreview = true
            };
            var pic3 = new ZPictureEdit
            {
                Location = new Point(164, midY),
                Size = new Size(60, 60),
                IsCircle = true,
                FallbackText = "OP",
                Status = AvatarStatus.Away,
                EnableZoomPreview = true
            };
            midPanel.Controls.Add(pic1);
            midPanel.Controls.Add(pic2);
            midPanel.Controls.Add(pic3);

            var midSpacer = new Label { Location = new Point(16, midY + 70), Size = new Size(410, 20), Text = "" };
            midPanel.Controls.Add(midSpacer);

            _tabControls.Controls.Add(rightPanel);
            _tabControls.Controls.Add(midPanel);
            _tabControls.Controls.Add(leftPanel);

            // Simulation timer: add a log entry every 600ms
            _logGenTimer = new System.Windows.Forms.Timer { Interval = 600 };
            int simCount = 1;
            _logGenTimer.Tick += (s, e) =>
            {
                if (_mainNav != null && _mainNav.SelectedTab == _clusterComponents && _showcaseLog.Entries.Count < 50000)
                {
                    var sev = (LogSeverity)(simCount % 4);
                    _showcaseLog.AddLog(sev, $"[Service #{simCount++}] Processed high-throughput transaction via ZeroUI engine with 0.02ms latency.");
                }
            };
            _logGenTimer.Start();
        }

    }
}
