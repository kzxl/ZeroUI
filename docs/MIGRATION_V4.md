# ZeroUI v3.x to v4.0 Migration Guide

This guide summarizes the breaking changes introduced in **Wave 1** (performance, runtime discipline, and security) and **Wave 1.5** (`v4.0` clean-slate API standardization) on `ZeroUI` `main`.

## 1. Summary of Breaking Changes

- **All `[Obsolete]` compatibility shims removed** from `ZeroUI/src/` (`1,113 -> 0`): 15 Core types + 5 overloads, 522 WinForms types + 5 dedicated `*BackwardCompatibility.cs` files, and 512 WPF types + 13 members.
- **`<NoWarn>CS0618</NoWarn>` removed** from all 13 `.csproj` files so deprecated API usage is surfaced immediately at compile time.
- **Core normalization migration**: `SearchFilterEngine` now uses `ZeroText.Normalization.VietnameseSearchNormalizer` directly instead of the deprecated `ZeroPrimitives.Validation` shim.
- **Historian SQLite security upgrade**: `ZeroUI.Historian.Sqlite` upgrades `Microsoft.Data.Sqlite` to `9.0.11` and pins `SQLitePCLRaw.bundle_e_sqlite3` `3.0.3` to eliminate `NU1903` (`GHSA-2m69-gcr7-jv3q` / `CVE-2025-6965`).
- **WPF `ZeroWpfStyles` canonicalization**: Removed obsolete C# style properties (`TitleBarStyle`, `ChromeWindowStyle`, `InfoBarStyle`, `BadgeStyle`, `FlyoutControlStyle`, `Zero*Style`) and duplicate XAML alias `<Style>` entries. `ButtonEditStyle`, `IPAddressEditStyle`, `RangeSliderStyle`, and `TokenEditStyle` now resolve canonical `Z*` types. Shared styles are now sealed on the creating thread for safe cross-STA-thread application.
- **WPF `ZSevenSegment` properties**: Removed obsolete aliases `ValueText` -> `Value`, `LedColor` -> `SegmentColor`, and `Title` -> `Unit`.
- **Unused event & field cleanup**: Added `protected virtual void On<EventName>(...)` invokers for all 57 `CS0067` events (33 WinForms, 24 WPF) while preserving public event signatures, and removed 2 dead private fields (`CS0414`).

## 2. Quick Replacement Checklist

| Legacy Pattern | v4.0 Canonical Replacement |
| --- | --- |
| `ZeroPrimitives.Validation.VietnameseSearchNormalizer` | `ZeroText.Normalization.VietnameseSearchNormalizer` |
| `ZeroLocalizer` / `ZeroStringId` | `Localizer` / `StringId` |
| `GridControl` / `ZeroGridControl` | `ZGrid` |
| `TextEdit` / `ZeroTextBox` / `ZTextEdit` | `ZTextBox` |
| `SimpleButton` / `ZeroButton` | `ZButton` |
| `ChartControl` / `ZeroChart` | `ZChart` |
| `LinearGauge` / `RadialGauge` / `SevenSegment` | `ZLinearGauge` / `ZRadialGauge` / `ZSevenSegment` |
| `PdfViewerControl` | `ZPdfViewer` |
| `ZSevenSegment.ValueText` / `LedColor` / `Title` | `Value` / `SegmentColor` / `Unit` |
| `ZeroWpfStyles.TitleBarStyle` / `ChromeWindowStyle` / `InfoBarStyle` / `BadgeStyle` / `FlyoutControlStyle` | `ZTitleBarStyle` / `ZWindowStyle` / `ZInfoBarStyle` / `ZBadgeStyle` / `ZFlyoutStyle` |

## 3. Complete Type Replacement Tables

### ZeroUI.Core

#### `ZeroUI.Core` (15 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `ZeroBreadcrumbItem` | class | `BreadcrumbItem` |
| `ZeroClipboardHelper` | class | `ClipboardHelper` |
| `ZeroDataFrameSource` | class | `DataFrameSource` |
| `ZeroDataTableSource` | class | `DataTableSource` |
| `ZeroJsonScanner` | class | `JsonScanner` |
| `ZeroListSource<T>` | class | `ListSource<T>` |
| `ZeroLocalizer` | class | `Localizer` |
| `ZeroLookupItem` | class | `LookUpItem` |
| `ZeroPropertyItem` | class | `PropertyItem` |
| `ZeroPropertyModel` | class | `PropertyModel` |
| `ZeroStringId` | enum | `StringId` |
| `ZeroTagType` | enum | `TagType` |
| `ZeroTreeModel` | class | `TreeModel` |
| `ZeroTreeNode` | class | `TreeNode` |
| `ZeroTrendDirection` | enum | `TrendDirection` |

### WinForms Clusters

#### `WinForms/ZeroUI.WinForms.Charts` (53 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `BarChart` | class | `ZBarChart` |
| `BoxPlotChart` | class | `ZBoxPlotChart` |
| `BulletChart` | class | `ZBulletChart` |
| `CandlestickChart` | class | `ZCandlestickChart` |
| `ChartControl` | class | `ZChart` |
| `FunnelChart` | class | `ZFunnelChart` |
| `Heatmap` | class | `ZHeatmap` |
| `HistogramChart` | class | `ZHistogramChart` |
| `LineChart` | class | `ZLineChart` |
| `LollipopChart` | class | `ZLollipopChart` |
| `ParetoChart` | class | `ZParetoChart` |
| `PieChart` | class | `ZPieChart` |
| `RadarChart` | class | `ZRadarChart` |
| `RangeControl` | class | Removed (use canonical `Z*` equivalent) |
| `RangeControl` | class | `ZRangeControl` |
| `SankeyChart` | class | `ZSankeyChart` |
| `ScatterChart` | class | `ZScatterChart` |
| `Sparkline` | class | `ZSparkline` |
| `SunburstChart` | class | `ZSunburstChart` |
| `TreemapChart` | class | `ZTreemapChart` |
| `TrendPenTable` | class | `ZTrendPenTable` |
| `TrendPlot` | class | `ZTrendPlot` |
| `TrendStudio` | class | `ZTrendStudio` |
| `WaterfallChart` | class | `ZWaterfallChart` |
| `ZeroAnomalyHighlighter` | class | `ZAnomalyHighlighter` |
| `ZeroBarChart` | class | `ZBarChart` |
| `ZeroBoxPlotChart` | class | `ZBoxPlotChart` |
| `ZeroBubbleChart` | class | `ZBubbleChart` |
| `ZeroCandlestickChart` | class | `ZCandlestickChart` |
| `ZeroChart` | class | `ZChart` |
| `ZeroChartControl` | class | `ZChart` |
| `ZeroChartLegendPosition` | enum | `ChartLegendPosition` |
| `ZeroChartPalette` | class | `ChartPalette` |
| `ZeroChartPoint` | class | `ChartPoint` |
| `ZeroChartSeries` | class | `ChartSeries` |
| `ZeroChartType` | enum | `ChartType` |
| `ZeroChoroplethMap` | class | `ZChoroplethMap` |
| `ZeroConfusionMatrix` | class | `ZConfusionMatrix` |
| `ZeroFeatureImportance` | class | `ZFeatureImportance` |
| `ZeroFunnelChart` | class | `ZFunnelChart` |
| `ZeroGanttChart` | class | `ZGanttChart` |
| `ZeroGaugeChart` | class | `ZGaugeChart` |
| `ZeroHeatmap` | class | `ZHeatmap` |
| `ZeroLineChart` | class | `ZLineChart` |
| `ZeroMiniChart` | class | `ZMiniChart` |
| `ZeroModelMetrics` | class | `ZModelMetrics` |
| `ZeroPieChart` | class | `ZPieChart` |
| `ZeroPredictionTimeline` | class | `ZPredictionTimeline` |
| `ZeroRadarChart` | class | `ZRadarChart` |
| `ZeroRangeControl` | class | `ZRangeControl` |
| `ZeroSparkline` | class | `ZSparkline` |
| `ZeroStackedAreaChart` | class | `ZStackedAreaChart` |
| `ZeroWaterfallChart` | class | `ZWaterfallChart` |

#### `WinForms/ZeroUI.WinForms.Common` (129 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AccordionControl` | class | `ZAccordion` |
| `AlertBanner` | class | `ZAlertBanner` |
| `Badge` | class | `ZBadge` |
| `BadgeButton` | class | `ZBadgeButton` |
| `BreadcrumbControl` | class | `ZBreadcrumb` |
| `ButtonGroup` | class | `ZButtonGroup` |
| `Card` | class | `ZCard` |
| `ContextMenuControl` | class | `ZContextMenu` |
| `Descriptions` | class | `ZDescriptions` |
| `DiffViewerControl` | class | `ZDiffViewer` |
| `DockManager` | class | `ZDockManager` |
| `DrawerControl` | class | `ZDrawer` |
| `FileAttachmentBox` | class | `ZFileAttachmentBox` |
| `FlowLayoutControl` | class | `ZFlowLayout` |
| `GridCard` | class | `ZGridCard` |
| `GroupControl` | class | `ZGroupBox` |
| `InfoBar` | class | `ZInfoBar` |
| `LayoutControl` | class | `ZLayoutControl` |
| `MachineCard` | class | `ZMachineCard` |
| `MenuBarControl` | class | `ZMenuBar` |
| `ModalDialog` | class | `ZModalDialog` |
| `NotificationCenterControl` | class | `ZNotificationCenter` |
| `OptimizedPanel` | class | `ZOptimizedPanel` |
| `PaginationControl` | class | `ZPagination` |
| `PanelControl` | class | `ZPanel` |
| `ProgressPanel` | class | `ZProgressPanel` |
| `ProgressPanelControl` | class | `ZProgressPanel` |
| `RibbonControl` | class | `ZRibbon` |
| `ScrollBarControl` | class | `ZScrollBar` |
| `SideNavControl` | class | Removed (use canonical `Z*` equivalent) |
| `SideNavControl` | class | `ZSideNav` |
| `SimpleButton` | class | `ZButton` |
| `SkeletonControl` | class | `ZSkeleton` |
| `SplitButton` | class | `ZSplitButton` |
| `StackPanel` | class | `ZStackPanel` |
| `StatisticCard` | class | `ZStatCard` |
| `TabControlEx` | class | Removed (use canonical `Z*` equivalent) |
| `TabPageEx` | class | Removed (use canonical `Z*` equivalent) |
| `TablePanel` | class | `ZTablePanel` |
| `ToastNotification` | class | `ZToastNotification` |
| `ToolbarControl` | class | Removed (use canonical `Z*` equivalent) |
| `ToolbarControl` | class | `ZToolBar` |
| `WizardControl` | class | `ZWizard` |
| `WizardPage` | class | `ZWizardPage` |
| `WizardPageValidatingEventArgs` | class | `ZWizardPageValidatingEventArgs` |
| `ZeroAccordion` | class | `ZAccordion` |
| `ZeroAccordionGroup` | class | `AccordionGroup` |
| `ZeroAccordionItem` | class | `AccordionItem` |
| `ZeroAlertBanner` | class | `ZAlertBanner` |
| `ZeroAvatar` | class | `ZAvatar` |
| `ZeroBadge` | class | `ZBadge` |
| `ZeroButton` | class | `ZButton` |
| `ZeroCard` | class | `ZCard` |
| `ZeroContextMenu` | class | `ZContextMenu` |
| `ZeroContextMenuRenderer` | class | `ContextMenuRenderer` |
| `ZeroControlBase` | class | `ControlBase` |
| `ZeroDescriptionItem` | class | `DescriptionItem` |
| `ZeroDescriptions` | class | `ZDescriptions` |
| `ZeroDockGuideHUD` | class | `DockGuideHUD` |
| `ZeroDockManager` | class | `ZDockManager` |
| `ZeroDockPanel` | class | `DockPanelControl` |
| `ZeroDockPosition` | enum | `DockPosition` |
| `ZeroDrawer` | class | `ZDrawer` |
| `ZeroDropDownHost` | class | `DropDownHost` |
| `ZeroEditorBase<TValue>` | class | `EditorBase<TValue>` |
| `ZeroEmptyState` | class | `ZEmptyState` |
| `ZeroErrorProvider` | class | `ValidationProvider` |
| `ZeroFloatingWindow` | class | `FloatingWindow` |
| `ZeroForm` | class | `BaseForm` |
| `ZeroGridCard` | class | `ZGridCard` |
| `ZeroGroupBox` | class | `ZGroupBox` |
| `ZeroGroupControl` | class | `ZGroupBox` |
| `ZeroLoadingOverlay` | class | `LoadingOverlay` |
| `ZeroMachineCard` | class | `ZMachineCard` |
| `ZeroMenuBar` | class | `ZMenuBar` |
| `ZeroMenuBarControl` | class | `ZMenuBar` |
| `ZeroMenuItem` | class | `MenuItemControl` |
| `ZeroMenuStrip` | class | `ZMenuBar` |
| `ZeroModal` | class | `ZModalDialog` |
| `ZeroNotificationCenter` | class | `ZNotificationCenter` |
| `ZeroOptimizedPanel` | class | `ZOptimizedPanel` |
| `ZeroPanel` | class | `ZPanel` |
| `ZeroPanelBorderStyle` | enum | `PanelBorderStyle` |
| `ZeroPanelControl` | class | `ZPanel` |
| `ZeroPanelType` | enum | `PanelType` |
| `ZeroPopover` | class | `ZPopover` |
| `ZeroPopupEditorBase<TValue, TPopupContent>` | class | `PopupEditorBase<TValue, TPopupContent>` |
| `ZeroProgressPanel` | class | `ZProgressPanel` |
| `ZeroScrollBar` | class | `ZScrollBar` |
| `ZeroScrollOrientation` | enum | `ScrollBarOrientation` |
| `ZeroSideNav` | class | `ZSideNav` |
| `ZeroSideNav` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroSideNavEventArgs` | class | `SideNavEventArgs` |
| `ZeroSideNavItem` | class | `SideNavItem` |
| `ZeroSkeleton` | class | `ZSkeleton` |
| `ZeroSkeletonControl` | class | `ZSkeleton` |
| `ZeroSplashScreen` | class | `SplashScreen` |
| `ZeroSplitContainer` | class | `ZSplitContainer` |
| `ZeroSplitterPanel` | class | `ZSplitterPanel` |
| `ZeroStackPanel` | class | `ZStackPanel` |
| `ZeroStatistic` | class | `ZStatCard` |
| `ZeroTabControl` | class | `TabControlEx` |
| `ZeroTabControl` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroTabOrientation` | enum | `TabOrientation` |
| `ZeroTabPage` | class | `TabPageEx` |
| `ZeroTabPage` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroTabStyle` | enum | `TabStyle` |
| `ZeroTablePanel` | class | `ZTablePanel` |
| `ZeroToast` | class | `ZToastNotification` |
| `ZeroToastPosition` | enum | `ToastPosition` |
| `ZeroToastStackManager` | class | `ToastStackManager` |
| `ZeroToastType` | enum | `ToastType` |
| `ZeroToolbar` | class | `ZToolBar` |
| `ZeroToolbar` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroToolbarButton` | class | `ToolbarButton` |
| `ZeroToolbarDropdown` | class | `ToolbarDropdown` |
| `ZeroToolbarItem` | class | `ToolbarItem` |
| `ZeroToolbarItemType` | enum | `ToolbarItemType` |
| `ZeroToolbarSeparator` | class | `ToolbarSeparator` |
| `ZeroToolbarSpacer` | class | `ToolbarSpacer` |
| `ZeroTour` | class | `ZTour` |
| `ZeroTransferList` | class | `ZTransferList` |
| `ZeroTreeView` | class | `ZTreeView` |
| `ZeroUserControl` | class | `BaseUserControl` |
| `ZeroValidationProvider` | class | `ValidationProvider` |
| `ZeroVisualControlBase` | class | `VisualControlBase` |
| `ZeroVisualDebugger` | class | `VisualDebugger` |
| `ZeroWizard` | class | `ZWizard` |
| `ZeroWizardPage` | class | `ZWizardPage` |

#### `WinForms/ZeroUI.WinForms.Data` (41 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `CardView` | class | `ZCardView` |
| `FilterControl` | class | `ZFilterControl` |
| `FilterEditorControl` | class | `ZFilterEditor` |
| `GridControl` | class | `ZGrid` |
| `GridLookupEdit` | class | `ZGridLookupEdit` |
| `GridPagination` | class | `ZGridPagination` |
| `GridSearchBar` | class | `ZGridSearchBar` |
| `ListViewControl` | class | `ZListView` |
| `ListViewControlLegacy` | class | `ZListView` |
| `MaintenancePlanner` | class | `ZMaintenancePlanner` |
| `MasterDetail` | class | `ZMasterDetail` |
| `PivotGridControl` | class | `ZPivotGrid` |
| `PropertyGridControl` | class | `ZPropertyGrid` |
| `PropertyGridControlLegacy` | class | `ZPropertyGrid` |
| `ResourceBoard` | class | `ZResourceBoard` |
| `SearchLookUpEdit` | class | `ZSearchLookUpEdit` |
| `ShiftPlanner` | class | `ZShiftPlanner` |
| `TreeList` | class | `ZTreeList` |
| `TreeListLegacy` | class | `ZTreeList` |
| `TreeListLookUpEdit` | class | `ZTreeListLookUpEdit` |
| `VirtualGrid` | class | `ZVirtualGrid` |
| `ZeroCardView` | class | `ZCardView` |
| `ZeroFilterControl` | class | `ZFilterControl` |
| `ZeroGridControl` | class | `ZGrid` |
| `ZeroGridExporter` | class | `GridExporter` |
| `ZeroGridLookup` | class | `ZGridLookupEdit` |
| `ZeroGridPagination` | class | `ZGridPagination` |
| `ZeroGridSearchBar` | class | `ZGridSearchBar` |
| `ZeroListView` | class | `ZListView` |
| `ZeroListViewLegacy` | class | `ZListView` |
| `ZeroMaintenancePlanner` | class | `ZMaintenancePlanner` |
| `ZeroMasterDetail` | class | `ZMasterDetail` |
| `ZeroPivotGrid` | class | `ZPivotGrid` |
| `ZeroPropertyGrid` | class | `ZPropertyGrid` |
| `ZeroResourceBoard` | class | `ZResourceBoard` |
| `ZeroSchedulerControl` | class | `ZScheduler` |
| `ZeroShiftPlanner` | class | `ZShiftPlanner` |
| `ZeroTreeList` | class | `ZTreeList` |
| `ZeroTreeNode` | class | `ZTreeNode` |
| `ZeroTreeNodeLegacy` | class | `ZTreeNode` |
| `ZeroVirtualGrid` | class | `ZVirtualGrid` |

#### `WinForms/ZeroUI.WinForms.Documents` (13 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AiChatBox` | class | `ZAiChatBox` |
| `CodeEditor` | class | `ZCodeEditor` |
| `DocumentPreviewControl` | class | `ZDocumentPreview` |
| `MarkdownViewer` | class | `ZMarkdownViewer` |
| `PdfViewerControl` | class | `ZPdfViewer` |
| `RichTextViewer` | class | `ZRichTextViewer` |
| `SpreadsheetControl` | class | `ZSpreadsheet` |
| `ZCopilotBox` | class | `ZAiChatBox` |
| `ZeroAiChatBox` | class | `ZAiChatBox` |
| `ZeroCodeEditor` | class | `ZCodeEditor` |
| `ZeroMarkdownViewer` | class | `ZMarkdownViewer` |
| `ZeroPrintPreview` | class | `ZDocumentPreview` |
| `ZeroRichTextViewer` | class | `ZRichTextViewer` |

#### `WinForms/ZeroUI.WinForms.Editors` (67 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `BarcodeBox` | class | `ZBarcodeBox` |
| `ButtonEdit` | class | `ZButtonEdit` |
| `CalcEdit` | class | `ZCalcEdit` |
| `CheckEdit` | class | `ZCheckBox` |
| `CheckedComboBoxEdit` | class | `ZCheckedComboBox` |
| `ColorPickEdit` | class | `ZColorPicker` |
| `ColorPickerEdit` | class | `ZColorPicker` |
| `ComboBoxEdit` | class | `ZComboBox` |
| `CronEditor` | class | `ZCronEditor` |
| `DateEdit` | class | `ZDateEdit` |
| `DateRangePicker` | class | `ZDateRangePicker` |
| `HyperlinkEdit` | class | `ZHyperlinkEdit` |
| `IPAddressEdit` | class | `ZIPAddressEdit` |
| `JsonEditor` | class | `ZJsonEditor` |
| `LabelControl` | class | `ZLabel` |
| `LookUpEdit` | class | `ZLookUpEdit` |
| `MaskBox` | class | `ZMaskBox` |
| `MemoEdit` | class | `ZMemoEdit` |
| `MultiSelect` | class | `ZMultiSelect` |
| `PaginationControl` | class | Removed (use canonical `Z*` equivalent) |
| `ProgressBarControl` | class | `ZProgressBar` |
| `RadioButtonControl` | class | `ZRadioButton` |
| `RadioGroup` | class | `ZRadioGroup` |
| `RangeSlider` | class | `ZRangeSlider` |
| `RatingControl` | class | `ZRating` |
| `SearchControl` | class | `ZSearchControl` |
| `SegmentedControl` | class | `ZSegmented` |
| `SignaturePad` | class | `ZSignaturePad` |
| `SpinEdit` | class | `ZSpinEdit` |
| `StatisticCard` | class | Removed (use canonical `Z*` equivalent) |
| `TagControl` | class | `ZTagControl` |
| `TextEdit` | class | `ZTextBox` |
| `TimeEdit` | class | `ZTimeEdit` |
| `TimeSpanEdit` | class | `ZTimeSpanEdit` |
| `ToggleSwitch` | class | `ZToggleSwitch` |
| `TokenEdit` | class | `ZTokenEdit` |
| `TrackBarControl` | class | `ZTrackBar` |
| `ZeroAutoComplete` | class | `ZAutoComplete` |
| `ZeroButtonEdit` | class | `ZButtonEdit` |
| `ZeroCheckBox` | class | `ZCheckBox` |
| `ZeroCheckedComboBox` | class | `ZCheckedComboBox` |
| `ZeroColorPicker` | class | `ZColorPicker` |
| `ZeroComboBox` | class | `ZComboBox` |
| `ZeroCronEditor` | class | `ZCronEditor` |
| `ZeroDatePicker` | class | `ZDateEdit` |
| `ZeroDateRangePicker` | class | `ZDateRangePicker` |
| `ZeroEyedropperOverlay` | class | `EyedropperOverlay` |
| `ZeroJsonEditor` | class | `ZJsonEditor` |
| `ZeroLabel` | class | `ZLabel` |
| `ZeroLookup` | class | `ZLookUpEdit` |
| `ZeroMaskedTextBox` | class | `ZMaskBox` |
| `ZeroMemoEdit` | class | `ZMemoEdit` |
| `ZeroMultiSelect` | class | `ZMultiSelect` |
| `ZeroNumericBox` | class | `ZSpinEdit` |
| `ZeroPasswordBox` | class | `ZPasswordBox` |
| `ZeroProgressBar` | class | `ZProgressBar` |
| `ZeroRadioButton` | class | `ZRadioButton` |
| `ZeroRadioGroup` | class | `ZRadioGroup` |
| `ZeroRichTextEditor` | class | `ZRichTextEditor` |
| `ZeroSearchBox` | class | `ZSearchControl` |
| `ZeroSegmented` | class | `ZSegmented` |
| `ZeroSignaturePad` | class | `ZSignaturePad` |
| `ZeroSlider` | class | `ZTrackBar` |
| `ZeroSwitch` | class | `ZToggleSwitch` |
| `ZeroTag` | class | `ZTagControl` |
| `ZeroTextBox` | class | `ZTextBox` |
| `ZeroTimePicker` | class | `ZTimeEdit` |

#### `WinForms/ZeroUI.WinForms.Industrial` (241 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AgvFleetCanvas` | class | `ZAgvFleetCanvas` |
| `AhuSchematic` | class | `ZAhuSchematic` |
| `AlarmBannerControl` | class | `ZAlarmBanner` |
| `AlarmGrid` | class | `ZAlarmGrid` |
| `AlarmSummary` | class | `ZAlarmSummary` |
| `AlertBanner` | class | Removed (use canonical `Z*` equivalent) |
| `AndonCallPad` | class | `ZAndonCallPad` |
| `AnnunciatorGrid` | class | `ZAnnunciatorGrid` |
| `ApprovalFlowBar` | class | `ZApprovalFlowBar` |
| `AsrsCraneVisualizer` | class | `ZAsrsCraneVisualizer` |
| `AuditTrail` | class | `ZAuditTrail` |
| `BandwidthChart` | class | `ZBandwidthChart` |
| `BarcodeBox` | class | `ZBarcodeScannerBox` |
| `BarcodeScanControl` | class | `ZBarcodeScan` |
| `BarcodeScannerBox` | class | `ZBarcodeScannerBox` |
| `BatchRecord` | class | `ZBatchRecord` |
| `BatchSequenceViewer` | class | `ZBatchSequenceViewer` |
| `BessRackMonitor` | class | `ZBessRackMonitor` |
| `BioreactorVessel` | class | `ZBioreactorVessel` |
| `CalendarView` | class | `ZCalendarView` |
| `Card` | class | Removed (use canonical `Z*` equivalent) |
| `CentrifugeMonitor` | class | `ZCentrifugeMonitor` |
| `ChemicalDosingSkid` | class | `ZChemicalDosingSkid` |
| `ChillerPlant` | class | `ZChillerPlant` |
| `CipValidationMatrix` | class | `ZCipValidationMatrix` |
| `CircularGauge` | class | `ZCircularGauge` |
| `ClarifierBasin` | class | `ZClarifierBasin` |
| `CleanroomEnvHud` | class | `ZCleanroomEnvHud` |
| `ColdChainTracker` | class | `ZColdChainTracker` |
| `ComfortZoneChart` | class | `ZComfortZoneChart` |
| `CommandButton` | class | `ZCommandButton` |
| `ConveyorBelt` | class | `ZConveyorBelt` |
| `ConveyorMergeMatrix` | class | `ZConveyorMergeMatrix` |
| `DataLogger` | class | `ZDataLogger` |
| `DefectMatrix` | class | `ZDefectMatrix` |
| `Descriptions` | class | Removed (use canonical `Z*` equivalent) |
| `DeviceFaceplate` | class | `ZDeviceFaceplate` |
| `DeviceRack` | class | `ZDeviceRack` |
| `DigitalIndicator` | class | `ZDigitalIndicator` |
| `DistillationColumn` | class | `ZDistillationColumn` |
| `EdgewiseMeter` | class | `ZEdgewiseMeter` |
| `ElectronicSignature` | class | `ZElectronicSignature` |
| `EmergencyStopControl` | class | `ZEmergencyStop` |
| `EnergyDashboard` | class | `ZEnergyDashboard` |
| `EnvironmentMonitor` | class | `ZEnvironmentMonitor` |
| `EsdMatrix` | class | `ZEsdMatrix` |
| `EventChronicle` | class | `ZEventChronicle` |
| `FaceplatePalette` | class | `ZFaceplatePalette` |
| `FieldbusMonitor` | class | `ZFieldbusMonitor` |
| `FlareTower` | class | `ZFlareTower` |
| `FloorPlanViewer` | class | `ZFloorPlanViewer` |
| `FlowDesigner` | class | `ZFlowDesigner` |
| `FlowIndicator` | class | `ZFlowIndicator` |
| `GanttControl` | class | Removed (use canonical `Z*` equivalent) |
| `GanttControl` | class | `ZGantt` |
| `GridCard` | class | Removed (use canonical `Z*` equivalent) |
| `HardwareCard` | class | Removed (use canonical `Z*` equivalent) |
| `HardwareCard` | class | `ZHardwareCard` |
| `Heatmap` | class | Removed (use canonical `Z*` equivalent) |
| `HistoricalTrend` | class | `ZHistoricalTrend` |
| `HydraulicGradientChart` | class | `ZHydraulicGradientChart` |
| `IndustrialFan` | class | `ZIndustrialFan` |
| `IndustrialHeater` | class | `ZIndustrialHeater` |
| `IndustrialMotor` | class | `ZIndustrialMotor` |
| `IndustrialPump` | class | `ZIndustrialPump` |
| `IndustrialSensor` | class | `ZIndustrialSensor` |
| `IndustrialValve` | class | `ZIndustrialValve` |
| `InterlockIndicator` | class | `ZInterlockIndicator` |
| `InventoryCard` | class | `ZInventoryCard` |
| `IpMatrix` | class | `ZIpMatrix` |
| `KanbanBoard` | class | Removed (use canonical `Z*` equivalent) |
| `KanbanBoard` | class | `ZKanbanBoard` |
| `LedTower` | class | `ZLedTower` |
| `LightCurtainBar` | class | `ZLightCurtainBar` |
| `LinearGauge` | class | `ZLinearGauge` |
| `LoadProfileChart` | class | `ZLoadProfileChart` |
| `LotSelector` | class | `ZLotSelector` |
| `MachineCard` | class | Removed (use canonical `Z*` equivalent) |
| `MicroplateReader` | class | `ZMicroplateReader` |
| `ModeSelector` | class | `ZModeSelector` |
| `MultiStateLed` | class | `ZMultiStateLed` |
| `NetworkTopology` | class | `ZNetworkTopology` |
| `NumericKeypad` | class | `ZNumericKeypad` |
| `OpcBrowser` | class | `ZOpcBrowser` |
| `OrgChart` | class | `ZOrgChart` |
| `Oscilloscope` | class | `ZOscilloscope` |
| `PacketInspector` | class | `ZPacketInspector` |
| `PfdCanvas` | class | `ZPfdCanvas` |
| `PidFaceplate` | class | `ZPidFaceplate` |
| `PidFlyout` | class | `ZPidFlyout` |
| `PipeFlow` | class | `ZPipeFlow` |
| `PipelinePigMonitor` | class | `ZPipelinePigMonitor` |
| `PlantMimicCanvas` | class | `ZPlantMimicCanvas` |
| `PlcIoMonitor` | class | `ZPlcIoMonitor` |
| `PneumaticCylinder` | class | `ZPneumaticCylinder` |
| `PolylinePipeFlow` | class | `ZPolylinePipeFlow` |
| `PowerQualityMeter` | class | `ZPowerQualityMeter` |
| `ProcessMap` | class | Removed (use canonical `Z*` equivalent) |
| `ProcessMap` | class | `ZProcessMap` |
| `ProductionCounter` | class | `ZProductionCounter` |
| `ProtectionRelay` | class | `ZProtectionRelay` |
| `ProtocolDecoder` | class | `ZProtocolDecoder` |
| `RadialGauge` | class | `ZRadialGauge` |
| `RecipeBrowser` | class | `ZRecipeBrowser` |
| `ResourceTimeline` | class | `ZResourceTimeline` |
| `ScadaMap` | class | `ZScadaMap` |
| `SetpointInput` | class | `ZSetpointInput` |
| `SevenSegment` | class | `ZSevenSegment` |
| `SfcBatchTracker` | class | `ZSfcBatchTracker` |
| `ShiftStatus` | class | `ZShiftStatus` |
| `SingleLineDiagram` | class | `ZSingleLineDiagram` |
| `SolarPvMatrix` | class | `ZSolarPvMatrix` |
| `Sparkline` | class | Removed (use canonical `Z*` equivalent) |
| `SpcChart` | class | `ZSpcChart` |
| `StatusBadge` | class | `ZStatusBadge` |
| `StepBar` | class | `ZStepBar` |
| `StepsControl` | class | Removed (use canonical `Z*` equivalent) |
| `StepsControl` | class | `ZStepsControl` |
| `StockMovementTimeline` | class | `ZStockMovementTimeline` |
| `SwitchFaceplate` | class | `ZSwitchFaceplate` |
| `SwitchgearFaceplate` | class | `ZSwitchgearFaceplate` |
| `TaktTimer` | class | `ZTaktTimer` |
| `Tank3D` | class | `ZTank3D` |
| `Timeline` | class | Removed (use canonical `Z*` equivalent) |
| `Timeline` | class | `ZTimeline` |
| `TrendChart` | class | `ZTrendChart` |
| `WarehouseRack` | class | `ZWarehouseRack` |
| `WaterQualityDashboard` | class | `ZWaterQualityDashboard` |
| `WorkflowCard` | class | Removed (use canonical `Z*` equivalent) |
| `WorkflowCard` | class | `ZWorkflowCard` |
| `ZeroAlarmGrid` | class | `ZAlarmGrid` |
| `ZeroAlarmSummary` | class | `ZAlarmSummary` |
| `ZeroAndonCallPad` | class | `ZAndonCallPad` |
| `ZeroAnnunciatorGrid` | class | `ZAnnunciatorGrid` |
| `ZeroAssetMap` | class | `ZAssetMap` |
| `ZeroAuditTrail` | class | `ZAuditTrail` |
| `ZeroBandwidthChart` | class | `ZBandwidthChart` |
| `ZeroBarcodeBox` | class | `ZBarcodeScannerBox` |
| `ZeroBarcodeScanControl` | class | `ZBarcodeScan` |
| `ZeroBatchRecord` | class | `ZBatchRecord` |
| `ZeroBatchSequenceViewer` | class | `ZBatchSequenceViewer` |
| `ZeroCalendarView` | class | `ZCalendarView` |
| `ZeroCard` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroCircularGauge` | class | `ZCircularGauge` |
| `ZeroComfortZoneChart` | class | `ZComfortZoneChart` |
| `ZeroCommandButton` | class | `ZCommandButton` |
| `ZeroComplianceChecklist` | class | `ZComplianceChecklist` |
| `ZeroConveyorBelt` | class | `ZConveyorBelt` |
| `ZeroDataLogger` | class | `ZDataLogger` |
| `ZeroDefectMatrix` | class | `ZDefectMatrix` |
| `ZeroDescriptionItem` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroDescriptions` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroDeviceBadgeRenderer` | class | `ZDeviceBadgeRenderer` |
| `ZeroDigitalIndicator` | class | `ZDigitalIndicator` |
| `ZeroElectronicSignature` | class | `ZElectronicSignature` |
| `ZeroEnergyDashboard` | class | `ZEnergyDashboard` |
| `ZeroEnvironmentMonitor` | class | `ZEnvironmentMonitor` |
| `ZeroEventChronicle` | class | `ZEventChronicle` |
| `ZeroFaceplatePalette` | class | `ZFaceplatePalette` |
| `ZeroFacetedFilterBar` | class | `ZFacetedFilterBar` |
| `ZeroFlareTower` | class | `ZFlareTower` |
| `ZeroFloorPlanViewer` | class | `ZFloorPlanViewer` |
| `ZeroFlowDesigner` | class | `ZFlowDesigner` |
| `ZeroFlowIndicator` | class | `ZFlowIndicator` |
| `ZeroGanttChart` | class | `ZGantt` |
| `ZeroGanttControl` | class | `ZGantt` |
| `ZeroGauge` | class | `ZCircularGauge` |
| `ZeroGeoFence` | class | `ZGeoFence` |
| `ZeroGridCard` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroHardwareCard` | class | `ZHardwareCard` |
| `ZeroHexInspector` | class | `ZHexInspector` |
| `ZeroHistoricalTrend` | class | `ZHistoricalTrend` |
| `ZeroIndustrialFan` | class | `ZIndustrialFan` |
| `ZeroIndustrialHeater` | class | `ZIndustrialHeater` |
| `ZeroIndustrialMotor` | class | `ZIndustrialMotor` |
| `ZeroIndustrialPump` | class | `ZIndustrialPump` |
| `ZeroIndustrialSensor` | class | `ZIndustrialSensor` |
| `ZeroIndustrialValve` | class | `ZIndustrialValve` |
| `ZeroInterlockIndicator` | class | `ZInterlockIndicator` |
| `ZeroInventoryCard` | class | `ZInventoryCard` |
| `ZeroKanbanBoard` | class | `ZKanbanBoard` |
| `ZeroLedTower` | class | `ZLedTower` |
| `ZeroLinearGauge` | class | `ZLinearGauge` |
| `ZeroLoadProfileChart` | class | `ZLoadProfileChart` |
| `ZeroLotSelector` | class | `ZLotSelector` |
| `ZeroMaintenancePlanner` | class | `ZMaintenancePlanner` |
| `ZeroMapView` | class | `ZMapView` |
| `ZeroModeSelector` | class | `ZModeSelector` |
| `ZeroNumericKeypad` | class | `ZNumericKeypad` |
| `ZeroOpcBrowser` | class | `ZOpcBrowser` |
| `ZeroOrgChart` | class | `ZOrgChart` |
| `ZeroOscilloscope` | class | `ZOscilloscope` |
| `ZeroPacketInspector` | class | `ZPacketInspector` |
| `ZeroPfdCanvas` | class | `ZPfdCanvas` |
| `ZeroPidFaceplate` | class | `ZPidFaceplate` |
| `ZeroPidFlyout` | class | `ZPidFlyout` |
| `ZeroPipeFlow` | class | `ZPipeFlow` |
| `ZeroPivotMatrix` | class | `ZPivotMatrix` |
| `ZeroPlantMimicCanvas` | class | `ZPlantMimicCanvas` |
| `ZeroPlcIoMonitor` | class | `ZPlcIoMonitor` |
| `ZeroPneumaticCylinder` | class | `ZPneumaticCylinder` |
| `ZeroPolylinePipeFlow` | class | `ZPolylinePipeFlow` |
| `ZeroPowerQualityMeter` | class | `ZPowerQualityMeter` |
| `ZeroProcessMap` | class | `ZProcessMap` |
| `ZeroProductionCounter` | class | `ZProductionCounter` |
| `ZeroProtectionRelay` | class | `ZProtectionRelay` |
| `ZeroProtocolDecoder` | class | `ZProtocolDecoder` |
| `ZeroRadialGauge` | class | `ZRadialGauge` |
| `ZeroRecipeBrowser` | class | `ZRecipeBrowser` |
| `ZeroResourceTimeline` | class | `ZResourceTimeline` |
| `ZeroRouteTracker` | class | `ZRouteTracker` |
| `ZeroScadaMap` | class | `ZScadaMap` |
| `ZeroSetpointInput` | class | `ZSetpointInput` |
| `ZeroSevenSegment` | class | `ZSevenSegment` |
| `ZeroShiftStatus` | class | `ZShiftStatus` |
| `ZeroSpcChart` | class | `ZSpcChart` |
| `ZeroStatusBadge` | class | `ZStatusBadge` |
| `ZeroStepBar` | class | `ZStepBar` |
| `ZeroStepClickedEventArgs` | class | `StepsControlClickedEventArgs` |
| `ZeroStepClickedEventArgs` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroStepGlyph` | enum | `StepsControlGlyph` |
| `ZeroStepGlyph` | enum | Removed (use canonical `Z*` equivalent) |
| `ZeroStepItem` | class | `StepsControlItem` |
| `ZeroStepItem` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroStepStatus` | enum | `StepsControlStatus` |
| `ZeroStepStatus` | enum | Removed (use canonical `Z*` equivalent) |
| `ZeroSteps` | class | `ZStepsControl` |
| `ZeroSteps` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroStepsControl` | class | `ZStepsControl` |
| `ZeroStepsControl` | class | Removed (use canonical `Z*` equivalent) |
| `ZeroStockMovementTimeline` | class | `ZStockMovementTimeline` |
| `ZeroTaktTimer` | class | `ZTaktTimer` |
| `ZeroTank3D` | class | `ZTank3D` |
| `ZeroTimeline` | class | `ZTimeline` |
| `ZeroTimelineItem` | class | `TimelineItem` |
| `ZeroTimelineStatus` | enum | `TimelineStatus` |
| `ZeroTrendChart` | class | `ZTrendChart` |
| `ZeroWarehouseRack` | class | `ZWarehouseRack` |
| `ZeroWaterQualityDashboard` | class | `ZWaterQualityDashboard` |
| `ZeroWorkflowCard` | class | `ZWorkflowCard` |
| `ZoneScheduler` | class | `ZZoneScheduler` |

#### `WinForms/ZeroUI.WinForms.Media` (19 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `DocumentDeskew` | class | `ZDocumentDeskew` |
| `ImageGallery` | class | `ZImageGallery` |
| `ImageViewerControl` | class | `ZImageViewer` |
| `LiveCamera` | class | `ZLiveCamera` |
| `OcrRoiBoxControl` | class | `ZOcrViewer` |
| `PdfAnnotator` | class | `ZPdfAnnotator` |
| `PictureEdit` | class | `ZPictureEdit` |
| `ScreenCapture` | class | `ZScreenCapture` |
| `ThreeDModelViewer` | class | `Z3DModelViewer` |
| `Zero3DModelViewer` | class | `Z3DModelViewer` |
| `ZeroDocumentDeskew` | class | `ZDocumentDeskew` |
| `ZeroImage` | class | `ZPictureEdit` |
| `ZeroImageGallery` | class | `ZImageGallery` |
| `ZeroImageViewer` | class | `ZImageViewer` |
| `ZeroLiveCamera` | class | `ZLiveCamera` |
| `ZeroOcrViewer` | class | `ZOcrViewer` |
| `ZeroPdfAnnotator` | class | `ZPdfAnnotator` |
| `ZeroPictureEdit` | class | `ZPictureEdit` |
| `ZeroScreenCapture` | class | `ZScreenCapture` |

### WPF Clusters

#### `Wpf/ZeroUI.Wpf.Charts` (41 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `BoxPlotChart` | class | `ZBoxPlotChart` |
| `BulletChart` | class | `ZBulletChart` |
| `ChartControl` | class | `ZChart` |
| `DiagramCanvas` | class | `ZDiagramCanvas` |
| `FunnelChart` | class | `ZFunnelChart` |
| `HistogramChart` | class | `ZHistogramChart` |
| `LollipopChart` | class | `ZLollipopChart` |
| `ParetoChart` | class | `ZParetoChart` |
| `PyramidChart` | class | `ZPyramidChart` |
| `SankeyChart` | class | `ZSankeyChart` |
| `ScatterChart` | class | `ZScatterChart` |
| `SunburstChart` | class | `ZSunburstChart` |
| `TreemapChart` | class | `ZTreemapChart` |
| `ZeroAnomalyHighlighter` | class | `ZAnomalyHighlighter` |
| `ZeroBoxPlotChart` | class | `ZBoxPlotChart` |
| `ZeroBubbleChart` | class | `ZBubbleChart` |
| `ZeroBulletChart` | class | `ZBulletChart` |
| `ZeroCandlePoint` | class | `CandlePoint` |
| `ZeroChart` | class | `ZChart` |
| `ZeroChartPoint` | class | `ChartPoint` |
| `ZeroChartSeries` | class | `ChartSeries` |
| `ZeroChartType` | enum | `ChartType` |
| `ZeroChoroplethMap` | class | `ZChoroplethMap` |
| `ZeroConfusionMatrix` | class | `ZConfusionMatrix` |
| `ZeroDiagramCanvas` | class | `ZDiagramCanvas` |
| `ZeroFeatureImportance` | class | `ZFeatureImportance` |
| `ZeroFunnelChart` | class | `ZFunnelChart` |
| `ZeroGanttChart` | class | `ZGanttChart` |
| `ZeroGaugeChart` | class | `ZGaugeChart` |
| `ZeroHistogramChart` | class | `ZHistogramChart` |
| `ZeroLollipopChart` | class | `ZLollipopChart` |
| `ZeroMiniChart` | class | `ZMiniChart` |
| `ZeroModelMetrics` | class | `ZModelMetrics` |
| `ZeroParetoChart` | class | `ZParetoChart` |
| `ZeroPredictionTimeline` | class | `ZPredictionTimeline` |
| `ZeroPyramidChart` | class | `ZPyramidChart` |
| `ZeroSankeyChart` | class | `ZSankeyChart` |
| `ZeroScatterChart` | class | `ZScatterChart` |
| `ZeroStackedAreaChart` | class | `ZStackedAreaChart` |
| `ZeroSunburstChart` | class | `ZSunburstChart` |
| `ZeroTreemapChart` | class | `ZTreemapChart` |

#### `Wpf/ZeroUI.Wpf.Common` (73 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AccordionControl` | class | `ZAccordion` |
| `AlertBanner` | class | `ZAlertBanner` |
| `Badge` | class | `ZBadge` |
| `BreadcrumbControl` | class | `ZBreadcrumb` |
| `ButtonGroup` | class | `ZButtonGroup` |
| `ChromeWindow` | class | `ZWindow` |
| `CollapsibleToolCard` | class | `ZCollapsibleToolCard` |
| `DockManager` | class | `ZDockManager` |
| `DockPanelControl` | class | `ZDockPanelControl` |
| `Drawer` | class | `ZDrawer` |
| `DrawerControl` | class | `ZDrawer` |
| `FlowLayoutControl` | class | `ZFlowLayout` |
| `FlyoutControl` | class | `ZFlyout` |
| `HudWindow` | class | `ZHudWindow` |
| `InfoBar` | class | `ZInfoBar` |
| `ModalDialog` | class | `ZModalDialog` |
| `NotificationCenterControl` | class | `ZNotificationCenter` |
| `OptimizedCard` | class | `ZOptimizedCard` |
| `ReticleLoupeControl` | class | `ZReticleLoupe` |
| `SideNav` | class | `ZSideNav` |
| `SideNavControl` | class | `ZSideNav` |
| `SimpleButton` | class | `ZButton` |
| `SkeletonControl` | class | `ZSkeleton` |
| `SplitButton` | class | `ZSplitButton` |
| `TitleBar` | class | `ZTitleBar` |
| `ToastNotification` | class | `ZToastNotification` |
| `WizardControl` | class | `ZWizard` |
| `WizardPage` | class | `ZWizardPage` |
| `WpfSkeletonShape` | enum | `SkeletonShape` |
| `WpfToastType` | enum | `ToastType` |
| `ZeroAccordion` | class | `ZAccordion` |
| `ZeroAccordionGroup` | class | `AccordionGroup` |
| `ZeroAccordionItem` | class | `AccordionItem` |
| `ZeroAlertBanner` | class | `ZAlertBanner` |
| `ZeroAvatar` | class | `ZAvatar` |
| `ZeroBadge` | class | `ZBadge` |
| `ZeroBreadcrumb` | class | `ZBreadcrumb` |
| `ZeroButton` | class | `ZButton` |
| `ZeroButtonGroup` | class | `ZButtonGroup` |
| `ZeroButtonVariant` | enum | `ButtonVariant` |
| `ZeroCollapsibleToolCard` | class | `ZCollapsibleToolCard` |
| `ZeroCommandPalette` | class | `ZCommandPalette` |
| `ZeroDiagramCanvas` | class | `ZDiagramCanvas` |
| `ZeroDockManager` | class | `ZDockManager` |
| `ZeroDockPanel` | class | `ZDockPanelControl` |
| `ZeroDockPosition` | enum | `DockPosition` |
| `ZeroDrawer` | class | `ZDrawer` |
| `ZeroEmptyState` | class | `ZEmptyState` |
| `ZeroFlowLayout` | class | `ZFlowLayout` |
| `ZeroFlyout` | class | `ZFlyout` |
| `ZeroInfoBar` | class | `ZInfoBar` |
| `ZeroModal` | class | `ZModalDialog` |
| `ZeroNotificationCenter` | class | `ZNotificationCenter` |
| `ZeroOptimizedCard` | class | `ZOptimizedCard` |
| `ZeroPopover` | class | `ZPopover` |
| `ZeroRenderOptimizerHUD` | class | `RenderOptimizerHUD` |
| `ZeroReticleLoupe` | class | `ZReticleLoupe` |
| `ZeroSideNav` | class | `ZSideNav` |
| `ZeroSideNavEventArgs` | class | `SideNavEventArgs` |
| `ZeroSideNavItem` | class | `SideNavItem` |
| `ZeroSkeleton` | class | `ZSkeleton` |
| `ZeroSkinStudioDialog` | class | `SkinStudioDialog` |
| `ZeroSplitButton` | class | `ZSplitButton` |
| `ZeroTitleBar` | class | `ZTitleBar` |
| `ZeroToast` | class | `ZToastNotification` |
| `ZeroTour` | class | `ZTour` |
| `ZeroTransferList` | class | `ZTransferList` |
| `ZeroTreeView` | class | `ZTreeView` |
| `ZeroWindow` | class | `ZWindow` |
| `ZeroWizard` | class | `ZWizard` |
| `ZeroWizardPage` | class | `ZWizardPage` |
| `ZeroWpfControlBase` | class | `WpfControlBase` |
| `ZeroWpfVisualBase` | class | `WpfVisualBase` |

#### `Wpf/ZeroUI.Wpf.Data` (33 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `CardView` | class | `ZCardView` |
| `FilterControl` | class | `ZFilterControl` |
| `GridControl` | class | `ZGrid` |
| `GridLookupEdit` | class | `ZSearchLookUpEdit` |
| `GridPagination` | class | `ZGridPagination` |
| `GridSearchBar` | class | `ZGridSearchBar` |
| `MaintenancePlanner` | class | `ZMaintenancePlanner` |
| `MasterDetail` | class | `ZMasterDetail` |
| `PivotGridControl` | class | `ZPivotGrid` |
| `PropertyGridControl` | class | `ZPropertyGrid` |
| `ResourceBoard` | class | `ZResourceBoard` |
| `SearchLookUpEdit` | class | `ZSearchLookUpEdit` |
| `ShiftPlanner` | class | `ZShiftPlanner` |
| `TreeList` | class | `ZTreeList` |
| `VirtualGrid` | class | `ZVirtualGrid` |
| `ZeroCardView` | class | `ZCardView` |
| `ZeroColumnFilterPopup` | class | `ColumnFilterPopup` |
| `ZeroFilterControl` | class | `ZFilterControl` |
| `ZeroGrid` | class | `ZGrid` |
| `ZeroGridControl` | class | `ZGrid` |
| `ZeroGridLookup` | class | `ZSearchLookUpEdit` |
| `ZeroGridPagination` | class | `ZGridPagination` |
| `ZeroGridSearchBar` | class | `ZGridSearchBar` |
| `ZeroMaintenancePlanner` | class | `ZMaintenancePlanner` |
| `ZeroMasterDetail` | class | `ZMasterDetail` |
| `ZeroPivotGrid` | class | `ZPivotGrid` |
| `ZeroPropertyGrid` | class | `ZPropertyGrid` |
| `ZeroResourceBoard` | class | `ZResourceBoard` |
| `ZeroSchedulerControl` | class | `ZScheduler` |
| `ZeroSearchLookUpEdit` | class | `ZSearchLookUpEdit` |
| `ZeroShiftPlanner` | class | `ZShiftPlanner` |
| `ZeroTreeList` | class | `ZTreeList` |
| `ZeroVirtualGrid` | class | `ZVirtualGrid` |

#### `Wpf/ZeroUI.Wpf.Documents` (18 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AiChatBox` | class | `ZAiChatBox` |
| `CodeEditor` | class | `ZCodeEditor` |
| `DocumentPreviewControl` | class | `ZDocumentPreview` |
| `MarkdownViewer` | class | `ZMarkdownViewer` |
| `PdfViewerControl` | class | `ZPdfViewer` |
| `RichTextViewer` | class | `ZRichTextViewer` |
| `SpreadsheetControl` | class | `ZSpreadsheet` |
| `ZCopilotBox` | class | `ZAiChatBox` |
| `ZeroAiChatBox` | class | `ZAiChatBox` |
| `ZeroCodeEditor` | class | `ZCodeEditor` |
| `ZeroDocumentPreview` | class | `ZDocumentPreview` |
| `ZeroMarkdownViewer` | class | `ZMarkdownViewer` |
| `ZeroPdfViewer` | class | `ZPdfViewer` |
| `ZeroPdfViewerControl` | class | `ZPdfViewer` |
| `ZeroPrintPreview` | class | `ZDocumentPreview` |
| `ZeroRichTextViewer` | class | `ZRichTextViewer` |
| `ZeroSpreadsheet` | class | `ZSpreadsheet` |
| `ZeroSpreadsheetControl` | class | `ZSpreadsheet` |

#### `Wpf/ZeroUI.Wpf.Editors` (96 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `BarcodeBox` | class | `ZBarcodeBox` |
| `ButtonEdit` | class | `ZButtonEdit` |
| `CheckEdit` | class | `ZCheckBox` |
| `CheckedComboBoxEdit` | class | `ZCheckedComboBox` |
| `ColorPickEdit` | class | `ZColorPicker` |
| `ColorPickerEdit` | class | `ZColorPicker` |
| `ComboBoxEdit` | class | `ZComboBox` |
| `CronEditor` | class | `ZCronEditor` |
| `DateEdit` | class | `ZDateEdit` |
| `DateRangePicker` | class | `ZDateRangePicker` |
| `FacetedFilterBar` | class | `ZFacetedFilterBar` |
| `HyperlinkEdit` | class | `ZHyperlinkEdit` |
| `IPAddressEdit` | class | `ZIPAddressEdit` |
| `JsonEditor` | class | `ZJsonEditor` |
| `LabelControl` | class | `ZLabel` |
| `LookUpEdit` | class | `ZLookUpEdit` |
| `MaskedTextBox` | class | `ZMaskBox` |
| `MemoEdit` | class | `ZMemoEdit` |
| `MultiSelect` | class | `ZMultiSelect` |
| `NumericSliderEdit` | class | `ZNumericSliderEdit` |
| `PaginationControl` | class | `ZPagination` |
| `ProgressBarControl` | class | `ZProgressBar` |
| `RadioEdit` | class | `ZRadioButton` |
| `RadioGroup` | class | `ZRadioGroup` |
| `RangeControl` | class | `ZRangeControl` |
| `RangeSlider` | class | `ZRangeSlider` |
| `RatingControl` | class | `ZRating` |
| `SearchControl` | class | `ZSearchControl` |
| `SegmentedControl` | class | `ZSegmented` |
| `SignaturePad` | class | `ZSignaturePad` |
| `SliderControl` | class | `ZTrackBar` |
| `SpinEdit` | class | `ZSpinEdit` |
| `StatisticControl` | class | `ZStatisticControl` |
| `TagControl` | class | `ZTagControl` |
| `TextEdit` | class | `ZTextBox` |
| `TimeEdit` | class | `ZTimeEdit` |
| `TimeSpanEdit` | class | `ZTimeSpanEdit` |
| `ToggleSwitch` | class | `ZToggleSwitch` |
| `TokenEdit` | class | `ZTokenEdit` |
| `TrackBarControl` | class | `ZTrackBar` |
| `ZeroAutoComplete` | class | `ZAutoComplete` |
| `ZeroBarcodeBox` | class | `ZBarcodeBox` |
| `ZeroButtonEdit` | class | `ZButtonEdit` |
| `ZeroCheckBox` | class | `ZCheckBox` |
| `ZeroCheckedComboBox` | class | `ZCheckedComboBox` |
| `ZeroColorPickEdit` | class | `ZColorPicker` |
| `ZeroColorPicker` | class | `ZColorPicker` |
| `ZeroComboBox` | class | `ZComboBox` |
| `ZeroCronEditor` | class | `ZCronEditor` |
| `ZeroDateEdit` | class | `ZDateEdit` |
| `ZeroDatePicker` | class | `ZDateEdit` |
| `ZeroDateRangePicker` | class | `ZDateRangePicker` |
| `ZeroFacetedFilterBar` | class | `ZFacetedFilterBar` |
| `ZeroHyperlinkEdit` | class | `ZHyperlinkEdit` |
| `ZeroIPAddressEdit` | class | `ZIPAddressEdit` |
| `ZeroJsonEditor` | class | `ZJsonEditor` |
| `ZeroLabel` | class | `ZLabel` |
| `ZeroLabelControl` | class | `ZLabel` |
| `ZeroLookUpEdit` | class | `ZLookUpEdit` |
| `ZeroLookup` | class | `ZLookUpEdit` |
| `ZeroMaskedTextBox` | class | `ZMaskBox` |
| `ZeroMemoEdit` | class | `ZMemoEdit` |
| `ZeroMultiSelect` | class | `ZMultiSelect` |
| `ZeroNumericBox` | class | `ZSpinEdit` |
| `ZeroNumericSliderEdit` | class | `ZNumericSliderEdit` |
| `ZeroPaginationControl` | class | `ZPagination` |
| `ZeroPasswordBox` | class | `ZPasswordBox` |
| `ZeroProgressBar` | class | `ZProgressBar` |
| `ZeroProgressBarControl` | class | `ZProgressBar` |
| `ZeroRadioButton` | class | `ZRadioButton` |
| `ZeroRadioEdit` | class | `ZRadioButton` |
| `ZeroRadioGroup` | class | `ZRadioGroup` |
| `ZeroRangeControl` | class | `ZRangeControl` |
| `ZeroRangeSlider` | class | `ZRangeSlider` |
| `ZeroRatingControl` | class | `ZRating` |
| `ZeroRichTextEditor` | class | `ZRichTextEditor` |
| `ZeroSearchBox` | class | `ZSearchControl` |
| `ZeroSearchControl` | class | `ZSearchControl` |
| `ZeroSegmented` | class | `ZSegmented` |
| `ZeroSegmentedControl` | class | `ZSegmented` |
| `ZeroSignaturePad` | class | `ZSignaturePad` |
| `ZeroSlider` | class | `ZTrackBar` |
| `ZeroSliderControl` | class | `ZTrackBar` |
| `ZeroSpinEdit` | class | `ZSpinEdit` |
| `ZeroStatistic` | class | `ZStatisticControl` |
| `ZeroStatisticControl` | class | `ZStatisticControl` |
| `ZeroSwitch` | class | `ZToggleSwitch` |
| `ZeroTag` | class | `ZTagControl` |
| `ZeroTagControl` | class | `ZTagControl` |
| `ZeroTextBox` | class | `ZTextBox` |
| `ZeroTextEdit` | class | `ZTextBox` |
| `ZeroTimeEdit` | class | `ZTimeEdit` |
| `ZeroTimePicker` | class | `ZTimeEdit` |
| `ZeroTimeSpanEdit` | class | `ZTimeSpanEdit` |
| `ZeroToggleSwitch` | class | `ZToggleSwitch` |
| `ZeroTokenEdit` | class | `ZTokenEdit` |

#### `Wpf/ZeroUI.Wpf.Industrial` (205 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `AgvFleetCanvas` | class | `ZAgvFleetCanvas` |
| `AhuSchematic` | class | `ZAhuSchematic` |
| `AlarmBannerControl` | class | `ZAlarmBanner` |
| `AlarmGrid` | class | `ZAlarmGrid` |
| `AlarmSummary` | class | `ZAlarmSummary` |
| `AnnunciatorGrid` | class | `ZAnnunciatorGrid` |
| `AsrsCraneVisualizer` | class | `ZAsrsCraneVisualizer` |
| `AuditTrail` | class | `ZAuditTrail` |
| `BandwidthChart` | class | `ZBandwidthChart` |
| `BatchRecord` | class | `ZBatchRecord` |
| `BatchSequenceViewer` | class | `ZBatchSequenceViewer` |
| `BessRackMonitor` | class | `ZBessRackMonitor` |
| `BioreactorVessel` | class | `ZBioreactorVessel` |
| `CalendarView` | class | `ZCalendarView` |
| `CentrifugeMonitor` | class | `ZCentrifugeMonitor` |
| `ChemicalDosingSkid` | class | `ZChemicalDosingSkid` |
| `ChillerPlant` | class | `ZChillerPlant` |
| `CipValidationMatrix` | class | `ZCipValidationMatrix` |
| `CircularGauge` | class | `ZCircularGauge` |
| `ClarifierBasin` | class | `ZClarifierBasin` |
| `CleanroomEnvHud` | class | `ZCleanroomEnvHud` |
| `ColdChainTracker` | class | `ZColdChainTracker` |
| `ComfortZoneChart` | class | `ZComfortZoneChart` |
| `ConveyorMergeMatrix` | class | `ZConveyorMergeMatrix` |
| `D3DCanvas` | class | `ZD3DCanvas` |
| `DataLogger` | class | `ZDataLogger` |
| `DeviceFaceplate` | class | `ZDeviceFaceplate` |
| `DeviceRack` | class | `ZDeviceRack` |
| `DigitalIndicator` | class | `ZDigitalIndicator` |
| `DistillationColumn` | class | `ZDistillationColumn` |
| `EdgewiseMeter` | class | `ZEdgewiseMeter` |
| `ElectronicSignature` | class | `ZElectronicSignature` |
| `EmergencyStopControl` | class | `ZEmergencyStop` |
| `EnergyDashboard` | class | `ZEnergyDashboard` |
| `EnvironmentMonitor` | class | `ZEnvironmentMonitor` |
| `EsdMatrix` | class | `ZEsdMatrix` |
| `EventChronicle` | class | `ZEventChronicle` |
| `FaceplatePalette` | class | `ZFaceplatePalette` |
| `FieldbusMonitor` | class | `ZFieldbusMonitor` |
| `FlareTower` | class | `ZFlareTower` |
| `FloorPlanViewer` | class | `ZFloorPlanViewer` |
| `FlowDesigner` | class | `ZFlowDesigner` |
| `GanttControl` | class | `ZGanttControl` |
| `GridCard` | class | `ZGridCard` |
| `Heatmap` | class | `ZHeatmap` |
| `HexInspector` | class | `ZHexInspector` |
| `HistoricalTrend` | class | `ZHistoricalTrend` |
| `HydraulicGradientChart` | class | `ZHydraulicGradientChart` |
| `IndustrialFan` | class | `ZIndustrialFan` |
| `IndustrialHeater` | class | `ZIndustrialHeater` |
| `IndustrialMotor` | class | `ZIndustrialMotor` |
| `IndustrialPump` | class | `ZIndustrialPump` |
| `IndustrialValve` | class | `ZIndustrialValve` |
| `InventoryCard` | class | `ZInventoryCard` |
| `IpMatrix` | class | `ZIpMatrix` |
| `LedTower` | class | `ZLedTower` |
| `LightCurtainBar` | class | `ZLightCurtainBar` |
| `LinearGauge` | class | `ZLinearGauge` |
| `LoadProfileChart` | class | `ZLoadProfileChart` |
| `MicroplateReader` | class | `ZMicroplateReader` |
| `MultiStateLed` | class | `ZMultiStateLed` |
| `NetworkTopology` | class | `ZNetworkTopology` |
| `OpcBrowser` | class | `ZOpcBrowser` |
| `OrgChart` | class | `ZOrgChart` |
| `PacketInspector` | class | `ZPacketInspector` |
| `PfdCanvas` | class | `ZPfdCanvas` |
| `PidFlyout` | class | `ZPidFlyout` |
| `PipelinePigMonitor` | class | `ZPipelinePigMonitor` |
| `PivotMatrix` | class | `ZPivotMatrix` |
| `PlantMimicCanvas` | class | `ZPlantMimicCanvas` |
| `PlcIoMonitor` | class | `ZPlcIoMonitor` |
| `PneumaticCylinder` | class | `ZPneumaticCylinder` |
| `PolylinePipeFlow` | class | `ZPolylinePipeFlow` |
| `PowerQualityMeter` | class | `ZPowerQualityMeter` |
| `ProcessMap` | class | `ZProcessMap` |
| `ProtectionRelay` | class | `ZProtectionRelay` |
| `ProtocolDecoder` | class | `ZProtocolDecoder` |
| `RadialGauge` | class | `ZRadialGauge` |
| `RecipeBrowser` | class | `ZRecipeBrowser` |
| `ResourceTimeline` | class | `ZResourceTimeline` |
| `ScadaMap` | class | `ZScadaMap` |
| `SevenSegment` | class | `ZSevenSegment` |
| `SfcBatchTracker` | class | `ZSfcBatchTracker` |
| `SignalScope` | class | `ZSignalScope` |
| `SingleLineDiagram` | class | `ZSingleLineDiagram` |
| `SolarPvMatrix` | class | `ZSolarPvMatrix` |
| `StateExecutor` | class | `ZStateExecutor` |
| `StatusBadge` | class | `ZStatusBadge` |
| `StepBar` | class | `ZStepBar` |
| `SwitchFaceplate` | class | `ZSwitchFaceplate` |
| `SwitchgearFaceplate` | class | `ZSwitchgearFaceplate` |
| `Tank3D` | class | `ZTank3D` |
| `Timeline` | class | `ZTimeline` |
| `WaterQualityDashboard` | class | `ZWaterQualityDashboard` |
| `ZeroAgvFleetCanvas` | class | `ZAgvFleetCanvas` |
| `ZeroAhuSchematic` | class | `ZAhuSchematic` |
| `ZeroAlarmBannerControl` | class | `ZAlarmBanner` |
| `ZeroAlarmGrid` | class | `ZAlarmGrid` |
| `ZeroAlarmSummary` | class | `ZAlarmSummary` |
| `ZeroAnnunciatorGrid` | class | `ZAnnunciatorGrid` |
| `ZeroAsrsCraneVisualizer` | class | `ZAsrsCraneVisualizer` |
| `ZeroAssetMap` | class | `ZAssetMap` |
| `ZeroAuditTrail` | class | `ZAuditTrail` |
| `ZeroBandwidthChart` | class | `ZBandwidthChart` |
| `ZeroBatchRecord` | class | `ZBatchRecord` |
| `ZeroBatchSequenceViewer` | class | `ZBatchSequenceViewer` |
| `ZeroBessRackMonitor` | class | `ZBessRackMonitor` |
| `ZeroBioreactorVessel` | class | `ZBioreactorVessel` |
| `ZeroCalendarView` | class | `ZCalendarView` |
| `ZeroCard` | class | `ZGridCard` |
| `ZeroCentrifugeMonitor` | class | `ZCentrifugeMonitor` |
| `ZeroChemicalDosingSkid` | class | `ZChemicalDosingSkid` |
| `ZeroChillerPlant` | class | `ZChillerPlant` |
| `ZeroCipValidationMatrix` | class | `ZCipValidationMatrix` |
| `ZeroCircularGauge` | class | `ZCircularGauge` |
| `ZeroClarifierBasin` | class | `ZClarifierBasin` |
| `ZeroCleanroomEnvHud` | class | `ZCleanroomEnvHud` |
| `ZeroColdChainTracker` | class | `ZColdChainTracker` |
| `ZeroComfortZoneChart` | class | `ZComfortZoneChart` |
| `ZeroComplianceChecklist` | class | `ZComplianceChecklist` |
| `ZeroConveyorMergeMatrix` | class | `ZConveyorMergeMatrix` |
| `ZeroD3DCanvas` | class | `ZD3DCanvas` |
| `ZeroDataLogger` | class | `ZDataLogger` |
| `ZeroDeviceBadgeRenderer` | class | `DeviceBadgeRenderer` |
| `ZeroDeviceFaceplate` | class | `ZDeviceFaceplate` |
| `ZeroDeviceRack` | class | `ZDeviceRack` |
| `ZeroDigitalIndicator` | class | `ZDigitalIndicator` |
| `ZeroDistillationColumn` | class | `ZDistillationColumn` |
| `ZeroEdgewiseMeter` | class | `ZEdgewiseMeter` |
| `ZeroElectronicSignature` | class | `ZElectronicSignature` |
| `ZeroEmergencyStopControl` | class | `ZEmergencyStop` |
| `ZeroEnergyDashboard` | class | `ZEnergyDashboard` |
| `ZeroEnvironmentMonitor` | class | `ZEnvironmentMonitor` |
| `ZeroEsdMatrix` | class | `ZEsdMatrix` |
| `ZeroEventChronicle` | class | `ZEventChronicle` |
| `ZeroFaceplatePalette` | class | `ZFaceplatePalette` |
| `ZeroFacetedFilterBar` | class | `ZFacetedFilterBar` |
| `ZeroFieldbusMonitor` | class | `ZFieldbusMonitor` |
| `ZeroFlareTower` | class | `ZFlareTower` |
| `ZeroFloorPlanViewer` | class | `ZFloorPlanViewer` |
| `ZeroFlowDesigner` | class | `ZFlowDesigner` |
| `ZeroGanttChart` | class | `ZGanttControl` |
| `ZeroGanttControl` | class | `ZGanttControl` |
| `ZeroGauge` | class | `ZRadialGauge` |
| `ZeroGeoFence` | class | `ZGeoFence` |
| `ZeroGridCard` | class | `ZGridCard` |
| `ZeroHeatmap` | class | `ZHeatmap` |
| `ZeroHexInspector` | class | `ZHexInspector` |
| `ZeroHistoricalTrend` | class | `ZHistoricalTrend` |
| `ZeroHydraulicGradientChart` | class | `ZHydraulicGradientChart` |
| `ZeroIndustrialFan` | class | `ZIndustrialFan` |
| `ZeroIndustrialHeater` | class | `ZIndustrialHeater` |
| `ZeroIndustrialMotor` | class | `ZIndustrialMotor` |
| `ZeroIndustrialPump` | class | `ZIndustrialPump` |
| `ZeroIndustrialValve` | class | `ZIndustrialValve` |
| `ZeroInventoryCard` | class | `ZInventoryCard` |
| `ZeroIpMatrix` | class | `ZIpMatrix` |
| `ZeroLedTower` | class | `ZLedTower` |
| `ZeroLightCurtainBar` | class | `ZLightCurtainBar` |
| `ZeroLinearGauge` | class | `ZLinearGauge` |
| `ZeroLoadProfileChart` | class | `ZLoadProfileChart` |
| `ZeroMaintenancePlanner` | class | `ZMaintenancePlanner` |
| `ZeroMapView` | class | `ZMapView` |
| `ZeroMicroplateReader` | class | `ZMicroplateReader` |
| `ZeroMultiStateLed` | class | `ZMultiStateLed` |
| `ZeroNetworkTopology` | class | `ZNetworkTopology` |
| `ZeroOpcBrowser` | class | `ZOpcBrowser` |
| `ZeroOrgChart` | class | `ZOrgChart` |
| `ZeroPacketInspector` | class | `ZPacketInspector` |
| `ZeroPfdCanvas` | class | `ZPfdCanvas` |
| `ZeroPidFlyout` | class | `ZPidFlyout` |
| `ZeroPipelinePigMonitor` | class | `ZPipelinePigMonitor` |
| `ZeroPivotGrid` | class | `ZPivotMatrix` |
| `ZeroPivotMatrix` | class | `ZPivotMatrix` |
| `ZeroPlantMimicCanvas` | class | `ZPlantMimicCanvas` |
| `ZeroPlcIoMonitor` | class | `ZPlcIoMonitor` |
| `ZeroPneumaticCylinder` | class | `ZPneumaticCylinder` |
| `ZeroPolylinePipeFlow` | class | `ZPolylinePipeFlow` |
| `ZeroPowerQualityMeter` | class | `ZPowerQualityMeter` |
| `ZeroProcessMap` | class | `ZProcessMap` |
| `ZeroProtectionRelay` | class | `ZProtectionRelay` |
| `ZeroProtocolDecoder` | class | `ZProtocolDecoder` |
| `ZeroRadialGauge` | class | `ZRadialGauge` |
| `ZeroRecipeBrowser` | class | `ZRecipeBrowser` |
| `ZeroResourceTimeline` | class | `ZResourceTimeline` |
| `ZeroRouteTracker` | class | `ZRouteTracker` |
| `ZeroScadaMap` | class | `ZScadaMap` |
| `ZeroSevenSegment` | class | `ZSevenSegment` |
| `ZeroSfcBatchTracker` | class | `ZSfcBatchTracker` |
| `ZeroSignalScope` | class | `ZSignalScope` |
| `ZeroSingleLineDiagram` | class | `ZSingleLineDiagram` |
| `ZeroSolarPvMatrix` | class | `ZSolarPvMatrix` |
| `ZeroStateExecutor` | class | `ZStateExecutor` |
| `ZeroStatusBadge` | class | `ZStatusBadge` |
| `ZeroStatusLevel` | enum | `StatusLevel` |
| `ZeroStepBar` | class | `ZStepBar` |
| `ZeroSwitchFaceplate` | class | `ZSwitchFaceplate` |
| `ZeroSwitchgearFaceplate` | class | `ZSwitchgearFaceplate` |
| `ZeroTank3D` | class | `ZTank3D` |
| `ZeroTimeline` | class | `ZTimeline` |
| `ZeroTimelineItem` | class | `TimelineItem` |
| `ZeroTimelineStatus` | enum | `TimelineStatus` |
| `ZeroWaterQualityDashboard` | class | `ZWaterQualityDashboard` |
| `ZeroZoneScheduler` | class | `ZZoneScheduler` |
| `ZoneScheduler` | class | `ZZoneScheduler` |

#### `Wpf/ZeroUI.Wpf.Media` (45 types)

| Removed Type | Kind | Canonical Replacement |
| --- | --- | --- |
| `BatchTaskQueueControl` | class | `ZBatchTaskQueue` |
| `ColorWheel` | class | `ZColorWheel` |
| `ColorWheelEdit` | class | `ZColorWheel` |
| `CompareViewerControl` | class | `ZCompareViewer` |
| `CropBoxControl` | class | `ZCropBox` |
| `CurveEditor` | class | `ZCurveEditor` |
| `DominantPaletteControl` | class | `ZDominantPalette` |
| `ExifTelemetryCard` | class | `ZExifTelemetryCard` |
| `FilmstripScrollerControl` | class | `ZFilmstripScroller` |
| `HistogramScopeControl` | class | `ZHistogramScope` |
| `HistoryTimelineControl` | class | `ZHistoryTimeline` |
| `ImageGallery` | class | `ZImageGallery` |
| `ImageViewerControl` | class | `ZImageViewer` |
| `LiveCamera` | class | `ZLiveCamera` |
| `MaskGizmoOverlay` | class | `ZMaskGizmoOverlay` |
| `MiniMapNavigator` | class | `ZMiniMapNavigator` |
| `OcrRoiBoxControl` | class | `ZOcrViewer` |
| `PdfAnnotator` | class | `ZPdfAnnotator` |
| `PictureEdit` | class | `ZPictureEdit` |
| `ScreenCapture` | class | `ZScreenCapture` |
| `ThreeDModelViewer` | class | `Z3DModelViewer` |
| `ThumbnailGridControl` | class | `ZThumbnailGrid` |
| `TokenPatternEditor` | class | `ZTokenPatternEditor` |
| `Zero3DModelViewer` | class | `Z3DModelViewer` |
| `ZeroBatchTaskQueue` | class | `ZBatchTaskQueue` |
| `ZeroColorWheel` | class | `ZColorWheel` |
| `ZeroCompareViewer` | class | `ZCompareViewer` |
| `ZeroCropBox` | class | `ZCropBox` |
| `ZeroCurveEditor` | class | `ZCurveEditor` |
| `ZeroDominantPalette` | class | `ZDominantPalette` |
| `ZeroExifTelemetryCard` | class | `ZExifTelemetryCard` |
| `ZeroFilmstripScroller` | class | `ZFilmstripScroller` |
| `ZeroHistogramScope` | class | `ZHistogramScope` |
| `ZeroHistoryTimeline` | class | `ZHistoryTimeline` |
| `ZeroImageGallery` | class | `ZImageGallery` |
| `ZeroImageViewer` | class | `ZImageViewer` |
| `ZeroLiveCamera` | class | `ZLiveCamera` |
| `ZeroMaskGizmoOverlay` | class | `ZMaskGizmoOverlay` |
| `ZeroMiniMapNavigator` | class | `ZMiniMapNavigator` |
| `ZeroOcrViewer` | class | `ZOcrViewer` |
| `ZeroPdfAnnotator` | class | `ZPdfAnnotator` |
| `ZeroPictureEdit` | class | `ZPictureEdit` |
| `ZeroScreenCapture` | class | `ZScreenCapture` |
| `ZeroThumbnailGrid` | class | `ZThumbnailGrid` |
| `ZeroTokenPatternEditor` | class | `ZTokenPatternEditor` |


---

## Wave 3.6A Addendum — Additional Empty Subclass Aliases Removed

The following empty subclass aliases were pruned after Wave 1.5 (zero runtime behavior change). Replace any references with the canonical `Z*` type name:

| Removed Alias | Canonical Replacement |
| :--- | :--- |
| `BarcodeEdit` | `ZBarcodeBox` |
| `BreadcrumbNavigation` | `ZBreadcrumb` |
| `Drawer` | `ZDrawer` |
| `ErrorProvider`, `ZeroErrorProvider`, `ZeroValidationProvider` | `ValidationProvider` |
| `PyramidChart` | `ZPyramidChart` |
| `SideNav` | `ZSideNav` |
| `StatisticCard` | `ZStatisticControl` |
| `TreeListControl`, `ZTreeListControl` | `ZTreeList` |
| `ZAlarmBannerControl`, `ZeroAlarmBanner` | `ZAlarmBanner` |
| `ZChartControl`, `ZeroChartControl` | `ZChart` |
| `ZCheckEdit` | `ZCheckBox` |
| `ZCheckedComboBoxEdit` | `ZCheckedComboBox` |
| `ZColorPickEdit` | `ZColorPicker` |
| `ZComboBoxEdit` | `ZComboBox` |
| `ZDocumentPreviewControl` | `ZDocumentPreview` |
| `ZEmergencyStopControl`, `ZeroEmergencyStop` | `ZEmergencyStop` |
| `ZGanttControl` (WPF file renamed `ZGanttControl.cs` -> `ZGantt.cs`) | `ZGantt` |
| `ZGridControl` | `ZGrid` |
| `ZGroupControl` | `ZGroupBox` |
| `ZLabelControl` | `ZLabel` |
| `ZMaskedTextBox` | `ZMaskBox` |
| `ZMenuStrip` | `ZMenuBar` |
| `ZPaginationControl` | `ZPagination` |
| `ZPanelControl` | `ZPanel` |
| `ZPdfViewerControl` | `ZPdfViewer` |
| `ZPivotGridControl` | `ZPivotGrid` |
| `ZProgressBarControl` | `ZProgressBar` |
| `ZPropertyGridControl` | `ZPropertyGrid` |
| `ZRadioEdit` | `ZRadioButton` |
| `ZRatingControl` | `ZRating` |
| `ZSegmentedControl` | `ZSegmented` |
| `ZSlider`, `ZSliderControl` | `ZTrackBar` |
| `ZSpreadsheetControl` | `ZSpreadsheet` |
| `ZTextEdit` | `ZTextBox` |
