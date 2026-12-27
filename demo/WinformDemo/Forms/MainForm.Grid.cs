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
        private void InitializeZeroGrid()
        {
            _zeroGrid = new ZGrid
            {
                Dock = DockStyle.Fill,
                HeaderHeight = 32,
                RowHeight = 28
            };

            _zeroGrid.Columns.Add(new ZeroColumn("Active", 60, CellAlignment.Center) { ColumnType = GridColumnType.Boolean });
            _zeroGrid.Columns.Add(new ZeroColumn("Category", 140, CellAlignment.Left) { AllowGrouping = true });
            _zeroGrid.Columns.Add(new ZeroColumn("ID", 70, CellAlignment.Right) { ColumnType = GridColumnType.Numeric, ReadOnly = true, IsPinned = true });
            _zeroGrid.Columns.Add(new ZeroColumn("Item Code", 120, CellAlignment.Left) { ReadOnly = true, IsPinned = true });
            _zeroGrid.Columns.Add(new ZeroColumn("Item Name / Description", 260, CellAlignment.Left));
            _zeroGrid.Columns.Add(new ZeroColumn("Quantity", 90, CellAlignment.Right) { ColumnType = GridColumnType.Numeric, Summary = SummaryType.Sum });
            _zeroGrid.Columns.Add(new ZeroColumn("Unit Price ($)", 115, CellAlignment.Right) { ColumnType = GridColumnType.Numeric, Summary = SummaryType.Average });
            _zeroGrid.Columns.Add(new ZeroColumn("Total Amount ($)", 135, CellAlignment.Right) { ColumnType = GridColumnType.Numeric, Summary = SummaryType.Sum, ReadOnly = true });
            _zeroGrid.Columns.Add(new ZeroColumn("Yield %", 95, CellAlignment.Center) { ColumnType = GridColumnType.Numeric });
            _zeroGrid.Columns.Add(new ZeroColumn("Batch No", 120, CellAlignment.Center));
            _zeroGrid.Columns.Add(new ZeroColumn("Status", 130, CellAlignment.Center));

            _zeroGrid.CellValidating += (s, e) =>
            {
                if (e.ColumnIndex == 5) // Quantity
                {
                    if (int.TryParse(e.NewValue, out int q) && q < 0)
                    {
                        e.Cancel = true;
                        e.ErrorMessage = "Quantity cannot be negative!";
                    }
                }
            };

            _zeroGrid.SortingStarted += (s, e) =>
            {
                _lblStatus.Text = "Data: Sorting rows asynchronously (0ms UI freeze)...";
            };

            _zeroGrid.SortingCompleted += (s, elapsed) =>
            {
                _lblStatus.Text = $"Data: {_zeroGrid.RowCount:N0} rows (Sorted in {elapsed.TotalMilliseconds:F1} ms)";
            };

            _searchBar = new ZGridSearchBar();
            _searchBar.AttachToGrid(_zeroGrid);
            _searchBar.ExportClicked += HandleExportCsv;

            _pagination = new ZGridPagination();
            _pagination.PageChanged += (s, e) =>
            {
                _zeroGrid.ScrollToRow(_pagination.PageStartRow);
            };

            _zeroGrid.SelectionChanged += (s, e) =>
            {
                if (_drawer.IsOpen)
                {
                    UpdateDrawerFromSelection();
                }
            };

            _zeroGrid.DoubleClick += (s, e) =>
            {
                UpdateDrawerFromSelection();
                _drawer.Open();
            };
        }

        private void UpdateDrawerFromSelection()
        {
            if (_zeroGrid == null || _descDrawer == null || _drawer == null) return;
            int visualRow = _zeroGrid.SelectedVisualRow;
            if (visualRow < 0 || _zeroGrid.DataSource == null) return;

            int modelRow = _zeroGrid.GetModelRowIndex(visualRow);
            if (modelRow < 0 || modelRow >= _zeroGrid.DataSource.TotalRowCount) return;

            CellValueBuffer buf = new CellValueBuffer();
            _zeroGrid.DataSource.GetCellValue(modelRow, 1, ref buf);
            string category = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 2, ref buf);
            string id = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 3, ref buf);
            string itemCode = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 4, ref buf);
            string itemName = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 5, ref buf);
            string qty = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 6, ref buf);
            string price = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 7, ref buf);
            string total = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 8, ref buf);
            string yield = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 9, ref buf);
            string batchNo = buf.Text.ToString();

            _zeroGrid.DataSource.GetCellValue(modelRow, 10, ref buf);
            string status = buf.Text.ToString();

            _drawer.Title = string.IsNullOrEmpty(itemCode) ? "Material Specification" : itemCode;
            _drawer.Subtitle = string.IsNullOrEmpty(itemName) ? "Selected Entity Inspection" : itemName;

            _descDrawer.Clear();
            _descDrawer.Add("Record ID", $"#{id}");
            _descDrawer.Add("Category", category);
            _descDrawer.Add("Part Number", itemCode);
            _descDrawer.Add("Description", itemName);
            _descDrawer.Add("Batch / Lot No", batchNo);
            _descDrawer.Add("Stock Quantity", $"{qty} Units");
            _descDrawer.Add("Unit Cost", $"${price}");
            _descDrawer.Add("Total Valuation", $"${total}");
            _descDrawer.Add("Yield Rate", yield);

            Color statusColor = status.IndexOf("Pass", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("Active", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("Good", StringComparison.OrdinalIgnoreCase) >= 0
                ? Color.FromArgb(16, 185, 129)
                : status.IndexOf("Warn", StringComparison.OrdinalIgnoreCase) >= 0 || status.IndexOf("Low", StringComparison.OrdinalIgnoreCase) >= 0
                    ? Color.FromArgb(245, 158, 11)
                    : Color.FromArgb(59, 130, 246);
            _descDrawer.Add("QC / Lot Status", status, statusColor);
        }


        private void InitializeDataGridView()
        {
            _dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                VirtualMode = true,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToOrderColumns = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None
            };

            // Enable double buffering on DataGridView via reflection
            typeof(DataGridView).InvokeMember(
                "DoubleBuffered",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.SetProperty,
                null, _dgv, new object[] { true });

            _dgv.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Active", Width = 55 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Category", Width = 140 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "ID", Width = 70 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item Code", Width = 120 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Item Name / Description", Width = 260 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Quantity", Width = 90 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Unit Price ($)", Width = 115 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Total Amount ($)", Width = 135 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Yield %", Width = 80 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Batch No", Width = 120 });
            _dgv.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", Width = 130 });

            _dgv.CellValueNeeded += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= _dataset.Length) return;
                ref readonly var item = ref _dataset[e.RowIndex];

                switch (e.ColumnIndex)
                {
                    case 0: e.Value = item.IsActive; break;
                    case 1: e.Value = item.Category; break;
                    case 2: e.Value = item.Id; break;
                    case 3: e.Value = item.ItemCode; break;
                    case 4: e.Value = item.ItemName; break;
                    case 5: e.Value = item.Quantity; break;
                    case 6: e.Value = item.UnitPrice.ToString("N2"); break;
                    case 7: e.Value = item.TotalAmount.ToString("N2"); break;
                    case 8: e.Value = item.YieldRate.ToString("P0"); break;
                    case 9: e.Value = item.LotNumber; break;
                    case 10: e.Value = item.Status; break;
                }
            };
        }

        private async void LoadDataset(int count)
        {
            if (_isStressTesting)
            {
                ToggleStressTest();
            }

            _lblStatus.Text = $"Data: Generating {count:N0} rows...";

            Stopwatch sw = Stopwatch.StartNew();

            if (count >= 10_000_000)
            {
                // Extreme Procedural Virtual Source (0 allocation overhead, <45MB RAM!)
                var procSource = new ProceduralSource(count);
                _zeroGrid.DataSource = procSource;

                // For DataGridView: Protect from OutOfMemory crash at 10M rows
                try
                {
                    _dgv.SuspendLayout();
                    _dgv.Rows.Clear();
                    _dgv.RowCount = 1;
                    _dgv.ResumeLayout();
                }
                catch { }

                sw.Stop();
                _pagination.TotalRows = count;
                _searchBar.UpdateCountBadge();
                _baselineGen0 = GC.CollectionCount(0);
                _lblStatus.Text = $"Data: {count:N0} rows (ZeroUI initialized in {sw.ElapsedMilliseconds} ms - DGV OOM Protected)";
                _scrollFrames = 0;
                _scrollStopwatch.Restart();
                return;
            }

            // Show animated LoadingOverlay on _zeroGrid
            var overlay = LoadingOverlay.Show(_zeroGrid, $"Loading {count:N0} Records...", "Generating high-performance dataset in background");

            InventoryItem[] items;
            try
            {
                items = await Task.Run(() => MockDataGenerator.Generate(count));
            }
            finally
            {
                overlay.Close();
            }

            _dataset = items;
            _zeroSource = new InventorySource(_dataset);

            // Bind to ZeroGrid (Executes in <1ms)
            _zeroGrid.DataSource = _zeroSource;

            // Bind to DataGridView only if active to avoid blocking UI thread
            if (_subTabsBenchmark != null && _subTabsBenchmark.SelectedTab == _tabDgv)
            {
                try
                {
                    _dgv.SuspendLayout();
                    _dgv.Rows.Clear();
                    _dgv.RowCount = count;
                    _dgv.ResumeLayout();
                }
                catch { }
            }

            sw.Stop();

            _pagination.TotalRows = count;
            _searchBar.UpdateCountBadge();
            _baselineGen0 = GC.CollectionCount(0);
            _lblStatus.Text = $"Data: {count:N0} rows (Loaded in {sw.ElapsedMilliseconds} ms)";
            _scrollFrames = 0;
            _scrollStopwatch.Restart();
        }


        private void ToggleStressTest()
        {
            if (_isStressTesting)
            {
                _autoScrollTimer.Stop();
                _isStressTesting = false;
                _btnAutoScroll.Text = "🚀 Run Auto-Scroll Stress Test (10s)";
                _btnAutoScroll.BackColor = Color.FromArgb(79, 70, 229);
            }
            else
            {
                _stressTestElapsedTicks = 0;
                _stressTestDirection = 1;
                _scrollFrames = 0;
                _baselineGen0 = GC.CollectionCount(0);
                _scrollStopwatch.Restart();

                _isStressTesting = true;
                _btnAutoScroll.Text = "⏹️ Stress Testing... Click to Stop";
                _btnAutoScroll.BackColor = Color.FromArgb(220, 38, 38);
                _autoScrollTimer.Start();
            }
        }

        private void AutoScrollTick(object? sender, EventArgs e)
        {
            _stressTestElapsedTicks++;

            // Auto stop after 10 seconds (~600 ticks)
            if (_stressTestElapsedTicks > 600)
            {
                ToggleStressTest();
                return;
            }

            int total = (_subTabsBenchmark != null && _subTabsBenchmark.SelectedTab == _tabZero)
                ? (_zeroGrid.DataSource?.TotalRowCount ?? _dataset.Length)
                : _dgv.RowCount;

            if (total <= 0) return;

            int step = total >= 5_000_000 ? 2500 : 250;

            if (_subTabsBenchmark != null && _subTabsBenchmark.SelectedTab == _tabZero)
            {
                int currentY = _zeroGrid.ScrollY;
                int rowH = _zeroGrid.RowHeight;
                int maxY = Math.Max(0, total * rowH - (_zeroGrid.ClientSize.Height - _zeroGrid.HeaderHeight));
                int nextY = currentY + (step * _stressTestDirection * rowH);

                if (nextY >= maxY)
                {
                    nextY = maxY;
                    _stressTestDirection = -1;
                }
                else if (nextY <= 0)
                {
                    nextY = 0;
                    _stressTestDirection = 1;
                }

                _zeroGrid.ScrollY = nextY;
            }
            else
            {
                if (_dgv.RowCount <= 1) return;
                int current = _dgv.FirstDisplayedScrollingRowIndex;
                int next = current + (step * _stressTestDirection);

                if (next >= _dgv.RowCount)
                {
                    next = Math.Max(0, _dgv.RowCount - 1);
                    _stressTestDirection = -1;
                }
                else if (next <= 0)
                {
                    next = 0;
                    _stressTestDirection = 1;
                }

                try
                {
                    _dgv.FirstDisplayedScrollingRowIndex = next;
                }
                catch { }
            }


            _scrollFrames++;
        }

        private void UpdateHud()
        {
            double ramMb = _perfMonitor.ProcessRamMb;
            int gcGen0 = GC.CollectionCount(0) - _baselineGen0;

            double elapsedSec = _scrollStopwatch.Elapsed.TotalSeconds;
            double fps = (elapsedSec > 0 && _scrollFrames > 0) ? (_scrollFrames / elapsedSec) : 0.0;
            double latencyMs = fps > 0 ? (1000.0 / fps) : 0.0;

            _lblFps.Text = $"FPS: {fps:F0}";
            _lblLatency.Text = $"Latency: {latencyMs:F2} ms";
            _lblRam.Text = $"RAM: {ramMb:F1} MB";
            _lblGc.Text = $"GC Gen0 Delta: {gcGen0}";

            // Color coding
            if (fps >= 55)
            {
                _lblFps.ForeColor = Color.FromArgb(166, 227, 161); // Green
            }
            else if (fps >= 30)
            {
                _lblFps.ForeColor = Color.FromArgb(249, 226, 175); // Yellow
            }
            else
            {
                _lblFps.ForeColor = Color.FromArgb(243, 139, 168); // Red
            }
        }

        private async void HandleExportCsv(object? sender, EventArgs e)
        {
            if (_zeroGrid.DataSource == null || _zeroGrid.RowCount == 0)
            {
                MessageBox.Show("No data available to export!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Filter = "CSV Files (*.csv)|*.csv",
                FileName = $"ZeroUI_Export_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };

            if (sfd.ShowDialog(this) == DialogResult.OK)
            {
                Cursor = Cursors.WaitCursor;
                _lblStatus.Text = "Exporting CSV...";
                var sw = Stopwatch.StartNew();

                try
                {
                    int count = await GridExporter.ExportToCsvAsync(_zeroGrid.DataSource, _zeroGrid, sfd.FileName);
                    sw.Stop();

                    double rowsPerSec = count / Math.Max(0.001, sw.Elapsed.TotalSeconds);
                    ZToastNotification.Success(this, $"Exported {count:N0} rows successfully ({sw.ElapsedMilliseconds} ms)");
                    MessageBox.Show(
                        $"✅ Successfully exported {count:N0} rows to file:\n{sfd.FileName}\n\nTime elapsed: {sw.ElapsedMilliseconds} ms ({rowsPerSec:N0} rows/sec)",
                        "Export Successful",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Export error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    Cursor = Cursors.Default;
                    _lblStatus.Text = $"Exported: {sfd.FileName}";
                }
            }
        }

    }
}
